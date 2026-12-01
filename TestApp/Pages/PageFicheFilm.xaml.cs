using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MesFilms.Models;
using MesFilms.Services;

namespace MesFilms.Pages;

/// <summary>
/// Fiche d'un film : titre, genre, réalisateur, acteurs, critique en
/// Markdown, note, vu ou non, date de sortie et durée. On travaille
/// sur une copie du film (chargée et relue en code, acteurs clonés) :
/// rien n'est appliqué avant la sauvegarde, et Retour abandonne tout.
/// La langue du RichTextBox de la critique vient de la propriété
/// UiLanguage de la librairie (v55), posée dans Rafraichir() depuis
/// la langue de l'app ; ses textes viennent des tables embarquées.
/// </summary>
public partial class PageFicheFilm : UserControl
{
    // Le film ouvert dans la liste (null = nouveau film pas encore
    // sauvegardé).
    private Film? _film;

    // La copie de travail : les champs lisent et écrivent ici, et la
    // copie n'est appliquée au vrai film qu'à la sauvegarde.
    private Film _copie = new();

    // Vrai pendant Charger() : les champs se remplissent en code, ce
    // ne sont pas des modifications de l'utilisateur.
    private bool _chargement;

    // Le minuteur qui fait monter la barre de sauvegarde (60 ms par
    // pas, de 0 à 100 par pas de 10 : environ 600 ms).
    private readonly DispatcherTimer _minuteurSauvegarde;

    public PageFicheFilm()
    {
        InitializeComponent();

        Langues.LangueChangee += Rafraichir;

        genre.ItemsSource = DonneesService.GenresFixes;

        // Toute modification pose le badge « * » sur Sauvegarder.
        titre.TextChanged += (sender, e) => MarquerModifie();
        genre.SelectionChanged += (sender, e) => MarquerModifie();
        realisateur.TextChanged += (sender, e) => MarquerModifie();
        acteurs.TagAdded += (sender, e) => MarquerModifie();
        acteurs.TagRemoved += (sender, e) => MarquerModifie();
        critique.TextChanged += (sender, e) => MarquerModifie();
        vu.Checked += (sender, e) => MarquerModifie();
        vu.Unchecked += (sender, e) => MarquerModifie();
        dateSortie.SelectedDateChanged += (sender, e) => MarquerModifie();
        duree.ValueChanged += (sender, e) => MarquerModifie();
        note.ValueChanged += Note_ValueChanged;

        _minuteurSauvegarde = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(60)
        };
        _minuteurSauvegarde.Tick += MinuteurSauvegarde_Tick;
    }

    /// <summary>Ouvre la fiche sur un film (null = nouveau film).</summary>
    public void Charger(Film? film)
    {
        _chargement = true;
        _minuteurSauvegarde.Stop();
        btnSauvegarder.IsEnabled = true;
        btnSupprimer.IsEnabled = true;
        btnRetour.IsEnabled = true;

        _film = film;
        _copie = film == null ? NouveauFilm() : Copier(film);

        // Les champs sont remplis en code depuis la copie.
        titre.Text = _copie.Titre;
        genre.SelectedItem = DonneesService.GenresFixes.Contains(_copie.Genre) ? _copie.Genre : "Drame";
        realisateur.Text = _copie.Realisateur;
        acteurs.Tags = _copie.Tags;
        critique.Text = _copie.Critique;
        note.Value = _copie.Note;
        vu.IsChecked = _copie.Vu;
        dateSortie.SelectedDate = _copie.DateSortie;
        // DisplayDate aussi : sinon le calendrier s'ouvre sur le mois
        // courant, loin d'une sortie de 1972 par exemple.
        dateSortie.DisplayDate = _copie.DateSortie;
        duree.Value = _copie.DureeMinutes;

        // On repart sans fichier importé et sans barre de sauvegarde.
        importeur.SelectedFilePath = "";
        barreSauvegarde.Value = 0;
        zoneSauvegarde.Visibility = Visibility.Collapsed;

        // Supprimer n'existe que pour un film déjà enregistré.
        btnSupprimer.Visibility = _film == null ? Visibility.Collapsed : Visibility.Visible;

        Rafraichir();

        // Fiche fraîchement chargée : aucune modification en attente.
        btnSauvegarder.BadgeText = null;
        _chargement = false;
    }

    /// <summary>
    /// Réaffiche ce qui dépend de l'extérieur : le titre de la page
    /// (nouveau ou modifier), la taille de police de la critique, les
    /// suggestions de réalisateurs et l'étiquette de la note.
    /// </summary>
    public void Rafraichir()
    {
        txtTitrePage.Text = Langues.Get(_film == null ? "fiche_nouveau" : "fiche_modifier");
        critique.FontSize = DonneesService.Parametres.TaillePolice;

        // UiLanguage (v55) : la langue des infobulles et du statut
        // du RichTextBox suit la langue de l'app, explicitement.
        critique.UiLanguage = Langues.Actuelle == "English" ? "en" : "fr";
        realisateur.ItemsSource = DonneesService.Realisateurs();
        txtNote.Text = Langues.Format("fiche_note", note.Value);
    }

    // Pose le badge « * » sur Sauvegarder (sauf pendant le chargement,
    // où les champs se remplissent en code).
    private void MarquerModifie()
    {
        if (_chargement) return;
        btnSauvegarder.BadgeText = "*";
    }

    // La note a changé : on réécrit son étiquette et on marque la
    // fiche comme modifiée.
    private void Note_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        txtNote.Text = Langues.Format("fiche_note", e.NewValue);
        MarquerModifie();
    }

    // Un synopsis .txt a été choisi : son texte va dans la critique,
    // et si le titre est vide, il prend le nom du fichier.
    private void Importer_FilePicked(object sender, RoutedEventArgs e)
    {
        string chemin = importeur.SelectedFilePath;
        if (string.IsNullOrWhiteSpace(chemin)) return;

        try
        {
            critique.Text = File.ReadAllText(chemin);

            if (string.IsNullOrWhiteSpace(titre.Text))
                titre.Text = Path.GetFileNameWithoutExtension(chemin);

            MainWindow.Instance?.AfficherToast(
                Langues.Get("msg_succes"),
                Langues.Format("msg_importe", Path.GetFileName(chemin)));
        }
        catch (Exception ex)
        {
            MainWindow.Instance?.AfficherToast(
                Langues.Get("msg_erreur"), ex.Message, succes: false);
        }
    }

    private void Sauvegarder_Click(object sender, RoutedEventArgs e)
    {
        if (_minuteurSauvegarde.IsEnabled) return;

        if (string.IsNullOrWhiteSpace(titre.Text))
        {
            MainWindow.Instance?.AfficherToast(
                Langues.Get("msg_erreur"), Langues.Get("msg_titre_requis"), succes: false);
            titre.Focus();
            return;
        }

        LireChampsDansCopie();
        AppliquerCopie();

        // La barre monte pendant environ 600 ms, puis on écrit le
        // fichier JSON (voir MinuteurSauvegarde_Tick).
        barreSauvegarde.Value = 0;
        zoneSauvegarde.Visibility = Visibility.Visible;
        btnSauvegarder.IsEnabled = false;
        btnSupprimer.IsEnabled = false;
        btnRetour.IsEnabled = false;
        _minuteurSauvegarde.Start();
    }

    // Un pas de la barre de sauvegarde : +10 toutes les 60 ms.
    private void MinuteurSauvegarde_Tick(object? sender, EventArgs e)
    {
        barreSauvegarde.Value += 10;

        if (barreSauvegarde.Value >= 100)
        {
            _minuteurSauvegarde.Stop();
            TerminerSauvegarde();
        }
    }

    // Fin de la sauvegarde : écriture JSON, badge retiré, retour à la
    // liste des films.
    private void TerminerSauvegarde()
    {
        DonneesService.Sauvegarder();
        btnSauvegarder.BadgeText = null;
        zoneSauvegarde.Visibility = Visibility.Collapsed;
        barreSauvegarde.Value = 0;
        btnSauvegarder.IsEnabled = true;
        btnSupprimer.IsEnabled = true;
        btnRetour.IsEnabled = true;

        MainWindow.Instance?.RafraichirBadges();
        MainWindow.Instance?.AfficherToast(
            Langues.Get("msg_succes"), Langues.Get("msg_sauvegarde"));
        MainWindow.Instance?.AfficherPage("films");
    }

    private void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        if (_film == null) return;

        DonneesService.Films.Remove(_film);
        DonneesService.Sauvegarder();

        MainWindow.Instance?.RafraichirBadges();
        MainWindow.Instance?.AfficherToast(
            Langues.Get("msg_succes"), Langues.Get("msg_supprime"));
        MainWindow.Instance?.AfficherPage("films");
    }

    private void Retour_Click(object sender, RoutedEventArgs e)
    {
        // Sans sauvegarder : la copie de travail est abandonnée.
        MainWindow.Instance?.AfficherPage("films");
    }

    // Relit tous les champs dans la copie de travail. Les acteurs y
    // sont déjà : le TagBox écrit directement dans la collection de
    // la copie (posée dans Charger).
    private void LireChampsDansCopie()
    {
        _copie.Titre = titre.Text.Trim();
        _copie.Genre = genre.SelectedItem as string ?? "Drame";
        _copie.Realisateur = realisateur.Text.Trim();
        _copie.Critique = critique.Text;
        _copie.Note = note.Value;
        _copie.Vu = vu.IsChecked == true;
        _copie.DateSortie = dateSortie.SelectedDate ?? DateTime.Today;
        _copie.DureeMinutes = (int)Math.Round(duree.Value);

        // L'année suit toujours la date de sortie.
        _copie.Annee = _copie.DateSortie.Year;
    }

    // Applique la copie : nouveau film ajouté à la liste (Id =
    // max + 1), ou valeurs recopiées sur le film existant.
    private void AppliquerCopie()
    {
        if (_film == null)
        {
            _copie.Id = DonneesService.Films.Count == 0
                ? 1
                : DonneesService.Films.Max(f => f.Id) + 1;
            DonneesService.Films.Add(_copie);
            _film = _copie;
            return;
        }

        _film.Titre = _copie.Titre;
        _film.Genre = _copie.Genre;
        _film.Realisateur = _copie.Realisateur;
        _film.Annee = _copie.Annee;
        _film.DureeMinutes = _copie.DureeMinutes;
        _film.Note = _copie.Note;
        _film.Vu = _copie.Vu;
        _film.DateSortie = _copie.DateSortie;
        _film.Tags = new ObservableCollection<string>(_copie.Tags);
        _film.Critique = _copie.Critique;
    }

    // Un film vide pour la fiche « Nouveau film ».
    private static Film NouveauFilm()
    {
        return new Film
        {
            Titre = "",
            Genre = "Drame",
            Realisateur = "",
            Annee = DateTime.Today.Year,
            DureeMinutes = 90,
            Note = 0,
            Vu = false,
            DateSortie = DateTime.Today,
            Tags = new ObservableCollection<string>(),
            Critique = ""
        };
    }

    // La copie de travail d'un film existant (acteurs clonés, pour ne
    // pas toucher au vrai film avant la sauvegarde).
    private static Film Copier(Film film)
    {
        return new Film
        {
            Id = film.Id,
            Titre = film.Titre,
            Genre = film.Genre,
            Realisateur = film.Realisateur,
            Annee = film.Annee,
            DureeMinutes = film.DureeMinutes,
            Note = film.Note,
            Vu = film.Vu,
            DateSortie = film.DateSortie,
            Tags = new ObservableCollection<string>(film.Tags),
            Critique = film.Critique
        };
    }
}
