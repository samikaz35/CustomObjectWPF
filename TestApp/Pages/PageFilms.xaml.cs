using System.Windows;
using System.Windows.Controls;
using CustomObjectWPF.Model;
using MesFilms.Models;
using MesFilms.Services;

namespace MesFilms.Pages;

/// <summary>
/// Page Films : la liste des films avec recherche vivante, segments
/// Tous / Vus / À voir, chips genre, filtres avancés (genre, date de
/// sortie, note, vus seulement), cartes et pagination.
/// Un seul état de genre (_genreChoisi) : les chips et le ComboBox le
/// posent tous les deux, Rafraichir() synchronise l'affichage.
/// </summary>
[System.ComponentModel.ToolboxItem(false)]
public partial class PageFilms : UserControl
{
    // Segment choisi : 0 = Tous, 1 = Vus, 2 = À voir.
    private int _segmentChoisi = 0;

    // Genre choisi : "Tous" ou un genre (Fantastique, Crime...).
    private string _genreChoisi = "Tous";

    // Page courante de la pagination (commence à 1).
    private int _pageActuelle = 1;

    // Valeurs du ComboBox genre, parallèles aux textes affichés :
    // index 0 = "Tous" (le texte, lui, est traduit), puis les genres.
    private List<string> _valeursGenres = new();
    private List<string> _textesGenres = new();

    // Titres déjà posés dans les suggestions de la recherche.
    private List<string> _titresSuggestions = new();

    // Garde anti-cascade, réduite à un seul cas : poser le texte de
    // la recherche en code (AppliquerRecherche) lève TextChanged,
    // un événement hérité de WPF que SilentUpdate (v56) ne peut pas
    // supprimer. Tous les autres événements de la page sont des
    // événements librairie, silencieux pendant les poses en code
    // grâce à SilentUpdate.
    private bool _enMiseAJour = false;

    private bool _modeVus = false;

    public PageFilms()
    {
        // SilentUpdate (v56) pendant le chargement XAML : les poses
        // de valeurs du XAML (RangeSlider borné à son Maximum,
        // Pagination) ne lèvent pas leurs événements librairie,
        // donc aucun handler ne part avant que les champs existent.
        using (SilentUpdate.Begin())
        {
            InitializeComponent();
        }
        Langues.LangueChangee += SurLangueChangee;
    }

    /// <summary>
    /// Vrai quand on arrive par le menu Vus : le segment Vus est
    /// sélectionné à l'entrée (l'utilisateur peut ensuite changer de
    /// segment librement). Faux = retour au segment Tous.
    /// </summary>
    public bool ModeVus
    {
        get => _modeVus;
        set
        {
            _modeVus = value;
            _segmentChoisi = value ? 1 : 0;
            if (segments != null)
            {
                using (SilentUpdate.Begin())
                {
                    segments.SelectedIndex = _segmentChoisi;
                }
            }
        }
    }

    /// <summary>
    /// Refiltre et réaffiche la liste : reconstruit le ComboBox genre
    /// (en gardant le genre choisi), synchronise segments et chips,
    /// applique les filtres, trie, pagine et met le compteur à jour.
    /// </summary>
    public void Rafraichir()
    {
        // ComboBox genre : "Tous" + les genres des films. On compare
        // par index (les valeurs), jamais par le texte traduit.
        _valeursGenres = new List<string> { "Tous" };
        _valeursGenres.AddRange(DonneesService.GenresFixes);
        _textesGenres = new List<string> { Langues.Get("films_genre_tous") };
        _textesGenres.AddRange(DonneesService.GenresFixes);

        int indexGenre = _valeursGenres.IndexOf(_genreChoisi);
        if (indexGenre < 0)
        {
            // Le genre choisi n'existe plus (film modifié ou supprimé).
            _genreChoisi = "Tous";
            indexGenre = 0;
        }

        // SilentUpdate (v56) : poser ItemsSource, SelectedIndex et
        // le segment en code ne lève pas SelectionChanged — les
        // handlers ne partent que sur un vrai choix de
        // l'utilisateur. SelectedIndex (v56) remplace la pose par
        // SelectedItem + IndexOf.
        using (SilentUpdate.Begin())
        {
            comboGenre.ItemsSource = _textesGenres;
            comboGenre.SelectedIndex = indexGenre;
            segments.SelectedIndex = _segmentChoisi;
        }

        SurlignerChipGenre();
        MettreAJourSuggestions();

        // Filtres + tri selon les paramètres.
        string texte = (recherche.Text ?? "").Trim();
        List<Film> filtres = DonneesService.Films
            .Where(f => Correspond(f, texte))
            .ToList();
        filtres = Trier(filtres);

        // Pagination : on borne la page courante au nombre de pages.
        int parPage = Math.Max(1, DonneesService.Parametres.FilmsParPage);
        int totalPages = (int)Math.Ceiling(filtres.Count / (double)parPage);
        if (_pageActuelle > Math.Max(1, totalPages)) _pageActuelle = Math.Max(1, totalPages);
        if (_pageActuelle < 1) _pageActuelle = 1;

        using (SilentUpdate.Begin())
        {
            pagination.TotalPages = totalPages;
            pagination.CurrentPage = _pageActuelle;
        }

        listeFilms.ItemsSource = filtres
            .Skip((_pageActuelle - 1) * parPage)
            .Take(parPage)
            .ToList();

        txtResultats.Text = Langues.Format("films_resultats", filtres.Count);
        txtAucun.Visibility = filtres.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        txtNote.Text = $"{noteSlider.LowerValue:0.0} – {noteSlider.UpperValue:0.0}";
    }

    /// <summary>
    /// Applique le texte de la recherche globale : on le pose dans la
    /// SearchBox (sans re-déclencher TextChanged) puis on rafraîchit.
    /// </summary>
    public void AppliquerRecherche(string texte)
    {
        _enMiseAJour = true;
        recherche.Text = texte ?? "";
        _enMiseAJour = false;

        _pageActuelle = 1;
        Rafraichir();
    }

    // Vrai si le film passe tous les filtres courants.
    private bool Correspond(Film film, string texte)
    {
        // Segment (ModeVus positionne le segment à l'entrée).
        if (_segmentChoisi == 1 && !film.Vu) return false;
        if (_segmentChoisi == 2 && film.Vu) return false;

        // Genre (chips et ComboBox partagent _genreChoisi).
        if (_genreChoisi != "Tous" && film.Genre != _genreChoisi) return false;

        // Sortis après le (aucune date = pas de filtre).
        if (dateDepuis.SelectedDate.HasValue && film.DateSortie < dateDepuis.SelectedDate.Value)
            return false;

        // Note entre les deux pastilles du RangeSlider.
        if (film.Note < noteSlider.LowerValue || film.Note > noteSlider.UpperValue) return false;

        // Vus seulement.
        if (chkVusSeulement.IsChecked == true && !film.Vu) return false;

        // Texte : titre, réalisateur, genre ou tags (acteurs).
        if (texte.Length > 0 && !ContientTexte(film, texte)) return false;

        return true;
    }

    private bool ContientTexte(Film film, string texte)
    {
        if (film.Titre.Contains(texte, StringComparison.OrdinalIgnoreCase)) return true;
        if (film.Realisateur.Contains(texte, StringComparison.OrdinalIgnoreCase)) return true;
        if (film.Genre.Contains(texte, StringComparison.OrdinalIgnoreCase)) return true;
        return film.Tags.Any(t => t.Contains(texte, StringComparison.OrdinalIgnoreCase));
    }

    // Tri selon Parametres.TriParDefaut : Titre croissant,
    // Année décroissante ou Note décroissante.
    private List<Film> Trier(List<Film> films)
    {
        switch (DonneesService.Parametres.TriParDefaut)
        {
            case "Titre":
                return films.OrderBy(f => f.Titre).ToList();
            case "Note":
                return films.OrderByDescending(f => f.Note).ThenBy(f => f.Titre).ToList();
            default: // "Année"
                return films.OrderByDescending(f => f.Annee).ThenBy(f => f.Titre).ToList();
        }
    }

    // Les segments suivent la langue tout seuls ({DynamicResource}
    // sur SegmentedItem.Text, v56) : il ne reste que le
    // rafraîchissement (textes du ComboBox, compteur).
    private void SurLangueChangee()
    {
        Rafraichir();
    }

    // Marque le chip du genre choisi comme sélectionné : IsSelected
    // (v56) fait peindre SelectedBackground/SelectedForeground par
    // le contrôle — plus de SetResourceReference à la main.
    private void SurlignerChipGenre()
    {
        foreach (DependencyObject objet in DataHelper.FindByDataName(this, "genre"))
        {
            if (objet is ButtonCustom chip)
                chip.IsSelected = DataHelper.GetDataValue(chip, "genre") == _genreChoisi;
        }
    }

    // Suggestions de la SearchBox : les titres des films. On ne
    // repose la liste que si les titres ont changé (sinon le menu
    // de suggestions se refermerait à chaque frappe).
    private void MettreAJourSuggestions()
    {
        List<string> titres = DonneesService.Films.Select(f => f.Titre).ToList();
        if (!titres.SequenceEqual(_titresSuggestions))
        {
            _titresSuggestions = titres;
            recherche.ItemsSource = titres;
        }
    }

    // ---- Recherche ----

    private void Recherche_Changee(object sender, TextChangedEventArgs e)
    {
        // TextChanged est un événement hérité de WPF : SilentUpdate
        // ne le supprime pas, la garde _enMiseAJour reste pour lui.
        if (_enMiseAJour) return;
        _pageActuelle = 1;
        Rafraichir();
    }

    private void Recherche_Lancee(object sender, RoutedEventArgs e)
    {
        _pageActuelle = 1;
        Rafraichir();
    }

    private void Recherche_SuggestionChoisie(object sender, SuggestionSelectedEventArgs e)
    {
        // Le Text de la SearchBox vaut déjà la suggestion choisie :
        // il ne reste qu'à refiltrer.
        _pageActuelle = 1;
        Rafraichir();
    }

    // ---- Segments, chips et filtres avancés ----

    private void Segments_SelectionChangee(object sender, SelectionChangedEventArgs e)
    {
        if (segments.SelectedIndex < 0) return;
        _segmentChoisi = segments.SelectedIndex;
        _pageActuelle = 1;
        Rafraichir();
    }

    private void ChipGenre_Click(object sender, RoutedEventArgs e)
    {
        if (sender is ButtonCustom chip)
        {
            string? genre = DataHelper.GetDataValue(chip, "genre");
            if (!string.IsNullOrEmpty(genre))
            {
                _genreChoisi = genre;
                _pageActuelle = 1;
                Rafraichir();
            }
        }
    }

    private void ComboGenre_SelectionChangee(object sender, SelectionChangedEventArgs e)
    {
        // SelectedIndex (v56) donne directement la position : on
        // retrouve la valeur dans la liste parallèle, sans comparer
        // le texte traduit.
        int index = comboGenre.SelectedIndex;
        if (index >= 0 && index < _valeursGenres.Count)
        {
            _genreChoisi = _valeursGenres[index];
            _pageActuelle = 1;
            Rafraichir();
        }
    }

    private void DateDepuis_Changee(object sender, RoutedPropertyChangedEventArgs<DateTime?> e)
    {
        _pageActuelle = 1;
        Rafraichir();
    }

    private void Note_Changee(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _pageActuelle = 1;
        Rafraichir();
    }

    // Fin de glissement d'une pastille (DragCompleted, v56) :
    // dernier rafraîchissement une fois le geste terminé. Le filtre
    // en direct reste sur Lower/UpperValueChanged (le clavier ne
    // lève pas DragCompleted) ; aucune écriture ne dépend de ce
    // chemin, donc rien à différer ici.
    private void Note_DragTermine(object sender, RangeDragCompletedEventArgs e)
    {
        _pageActuelle = 1;
        Rafraichir();
    }

    private void VusSeulement_Change(object sender, RoutedEventArgs e)
    {
        _pageActuelle = 1;
        Rafraichir();
    }

    // ---- Pagination ----

    private void Pagination_PageChangee(object sender, RoutedPropertyChangedEventArgs<int> e)
    {
        _pageActuelle = e.NewValue;
        Rafraichir();
    }

    // ---- Cartes ----

    // Le ToggleSwitch « Vu » d'une carte : on pose la valeur du film
    // puis on sauvegarde. Garde IsLoaded : à l'affichage des cartes,
    // la liaison pose IsChecked et Checked part tout seul — sans la
    // garde, chaque carte affichée déclencherait une sauvegarde.
    // SilentUpdate ne peut pas couvrir ce cas : c'est WPF qui pose
    // la valeur (Binding), hors de tout scope, et Checked est un
    // événement routé de WPF.
    private void ToggleVu_Change(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element && !element.IsLoaded) return;
        if (sender is ToggleSwitchCustom interrupteur && interrupteur.DataContext is Film film)
        {
            film.Vu = interrupteur.IsChecked == true;
            DonneesService.Sauvegarder();
            MainWindow.Instance?.RafraichirBadges();
        }
    }

    // La note d'une carte : même garde IsLoaded (la pose par
    // Binding à l'affichage n'est pas dans un scope SilentUpdate),
    // on sauvegarde le changement (sans refiltrer : la carte ne
    // doit pas bouger pendant qu'on clique les étoiles).
    private void NoteFilm_Changee(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (sender is FrameworkElement element && !element.IsLoaded) return;
        if (sender is RatingCustom note && note.DataContext is Film film)
        {
            film.Note = note.Value;
            DonneesService.Sauvegarder();
        }
    }

    private void Details_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element && element.DataContext is Film film)
            MainWindow.Instance?.OuvrirFiche(film);
    }

    private void Nouveau_Click(object sender, RoutedEventArgs e)
    {
        MainWindow.Instance?.OuvrirFiche(null);
    }
}
