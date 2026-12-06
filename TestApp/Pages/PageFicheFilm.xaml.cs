using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CustomObjectWPF.Model;
using MesFilms.Models;
using MesFilms.Services;

namespace MesFilms.Pages;

/// <summary>
/// Fiche d'un film : titre, genre, réalisateur, acteurs, critique en
/// Markdown, note, vu ou non, date de sortie et durée. On travaille
/// sur une copie du film (acteurs clonés) : les champs y sont liés
/// par bindings TwoWay (DataContext posé dans Charger), rien n'est
/// appliqué au vrai film avant la sauvegarde, et Retour abandonne
/// tout.
/// La langue du RichTextBox de la critique vient de la propriété
/// UiLanguage de la librairie (v55), posée dans Rafraichir() depuis
/// la langue de l'app ; ses textes viennent des tables embarquées.
/// </summary>
[System.ComponentModel.ToolboxItem(false)]
public partial class PageFicheFilm : UserControl
{
    // Le film ouvert dans la liste (null = nouveau film pas encore
    // sauvegardé).
    private Film? _film;

    // La copie de travail : les champs lisent et écrivent ici, et la
    // copie n'est appliquée au vrai film qu'à la sauvegarde.
    private Film _copie = new();

    // Vrai pendant Charger() : les champs se remplissent par les
    // bindings, ce ne sont pas des modifications de l'utilisateur.
    // La garde ne sert plus qu'aux événements hérités de WPF
    // (TextChanged des champs texte, Checked/Unchecked) :
    // SilentUpdate (v56) rend déjà les événements librairie
    // silencieux pendant le remplissage.
    private bool _chargement;

    public PageFicheFilm()
    {
        InitializeComponent();

        Langues.LangueChangee += Rafraichir;

        genre.ItemsSource = DonneesService.GenresFixes;

        // Toute modification pose le badge « * » sur Sauvegarder.
        // Les événements de la librairie (SelectionChanged,
        // ValueChanged, TagsChanged, TextChanged du RichTextBox...)
        // sont silencieux pendant Charger grâce à SilentUpdate
        // (v56) : ils marquent directement. TextChanged des champs
        // texte et Checked/Unchecked, eux, sont des événements
        // hérités de WPF que SilentUpdate ne peut pas supprimer :
        // la garde _chargement reste pour eux seuls.
        titre.TextChanged += (sender, e) => { if (!_chargement) MarquerModifie(); };
        genre.SelectionChanged += (sender, e) => MarquerModifie();
        // Text (v58) : taper un genre (éditable) modifie la fiche
        // sans passer par SelectionChanged — on écoute la DP Text.
        System.ComponentModel.DependencyPropertyDescriptor
            .FromProperty(ComboBoxCustom.TextProperty, typeof(ComboBoxCustom))
            .AddValueChanged(genre, (sender, e) => { if (!_chargement) MarquerModifie(); });
        realisateur.TextChanged += (sender, e) => { if (!_chargement) MarquerModifie(); };
        acteurs.TagsChanged += (sender, e) => MarquerModifie();
        critique.TextChanged += (sender, e) => { MarquerModifie(); RafraichirApercuPublic(); };
        vu.Checked += (sender, e) => { if (!_chargement) MarquerModifie(); };
        vu.Unchecked += (sender, e) => { if (!_chargement) MarquerModifie(); };
        dateSortie.SelectedDateChanged += (sender, e) => MarquerModifie();
        duree.ValueChanged += (sender, e) => MarquerModifie();
        note.ValueChanged += Note_ValueChanged;
    }

    /// <summary>Ouvre la fiche sur un film (null = nouveau film).</summary>
    public void Charger(Film? film)
    {
        _chargement = true;
        btnSauvegarder.IsEnabled = true;
        btnSupprimer.IsEnabled = true;
        btnRetour.IsEnabled = true;

        _film = film;
        _copie = film == null ? NouveauFilm() : Copier(film);

        // Genre hors liste : conservé tel quel depuis la v58 —
        // le ComboBox éditable (Text) accepte un genre tapé hors
        // liste, le repli sur Drame n'a plus lieu d'être.

        // Les champs sont liés à la copie (DataContext + bindings
        // TwoWay par défaut, v56) : poser le DataContext remplit
        // tout — y compris le calendrier, qui suit SelectedDate
        // tout seul (DisplayDate n'a plus à être posée à la main).
        // SilentUpdate rend les événements librairie silencieux
        // pendant ce remplissage ; _chargement couvre les
        // événements WPF (TextChanged, Checked). Dans les deux
        // cas, ce ne sont pas des modifications : le badge « * »
        // ne part jamais au chargement.
        using (SilentUpdate.Begin())
        {
            DataContext = _copie;
        }

        // On repart sans fichier importé et sans barre de sauvegarde.
        importeur.SelectedFilePath = "";
        zoneSauvegarde.Visibility = Visibility.Collapsed;

        // Supprimer n'existe que pour un film déjà enregistré.
        btnSupprimer.Visibility = _film == null ? Visibility.Collapsed : Visibility.Visible;

        Rafraichir();
        RafraichirApercuPublic();

        // Fiche fraîchement chargée : aucune modification en attente.
        btnSauvegarder.BadgeText = null;
        _chargement = false;
    }

    /// <summary>
    /// Réaffiche ce qui dépend de l'extérieur : le titre de la page
    /// (nouveau ou modifier), la taille de police de la critique, les
    /// suggestions de réalisateurs et l'étiquette de la note.
    /// </summary>
    /// <summary>
    /// Rend la critique avec le Markdown PUBLIC de la librairie
    /// (MarkdownParser + MarkdownRenderer, v59) dans le
    /// FlowDocumentScrollViewer de base : aucun RichTextBoxCustom
    /// dans ce chemin, c'est la preuve d'usage externe de l'API.
    /// </summary>
    private void RafraichirApercuPublic()
    {
        apercuPublic.Document = MarkdownRenderer.Render(critique.Text);
    }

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

    // DropDownClosed (v58, W16) : les suggestions du réalisateur
    // se ferment — on normalise le nom tapé (espaces de bord et
    // doubles espaces) ; le binding TwoWay recopie dans la copie.
    private void Realisateur_Ferme(object sender, RoutedEventArgs e)
    {
        if (_chargement) return;
        string brut = realisateur.Text ?? string.Empty;
        string normalise = string.Join(" ", brut.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (normalise != brut) realisateur.Text = normalise;
    }

    // Pose le badge « * » sur Sauvegarder. Pendant Charger, les
    // événements librairie sont silencieux (SilentUpdate) et les
    // événements WPF sont filtrés par _chargement : ce handler
    // n'est donc appelé que pour de vraies modifications.
    private void MarquerModifie()
    {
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
    private void Importer_FilePicked(object sender, FilePickedEventArgs e)
    {
        // e.FilePath (v56) : le chemin choisi voyage avec
        // l'événement, plus besoin de relire SelectedFilePath.
        string chemin = e.FilePath;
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

    // PasteRefused (nouveau v59) : un collage refusé en entier
    // par un plafond de la librairie prévient l'utilisateur par
    // toast au lieu de rester silencieux.
    private void Critique_PasteRefused(object sender, PasteRefusedEventArgs e)
    {
        string cle = e.Reason switch
        {
            PasteRefusedReason.FieldCapacity => "msg_collage_capacite",
            PasteRefusedReason.GlobalLimit => "msg_collage_plafond",
            _ => "msg_collage_format"
        };
        MainWindow.Instance?.AfficherToast(
            Langues.Get("msg_erreur"), Langues.Get(cle), succes: false);
    }

    private void Sauvegarder_Click(object sender, RoutedEventArgs e)
    {
        if (!btnSauvegarder.IsEnabled) return; // sauvegarde déjà en cours

        if (string.IsNullOrWhiteSpace(titre.Text))
        {
            MainWindow.Instance?.AfficherToast(
                Langues.Get("msg_erreur"), Langues.Get("msg_titre_requis"), succes: false);
            titre.Focus();
            return;
        }

        LireChampsDansCopie();
        AppliquerCopie();

        // Barre indéterminée (v56) pendant l'écriture : on
        // l'affiche, puis BeginInvoke laisse l'interface la
        // dessiner avant d'écrire le fichier JSON — l'écriture
        // elle-même est trop rapide pour être vue autrement.
        zoneSauvegarde.Visibility = Visibility.Visible;
        btnSauvegarder.IsEnabled = false;
        btnSupprimer.IsEnabled = false;
        btnRetour.IsEnabled = false;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, TerminerSauvegarde);
    }

    // Fin de la sauvegarde : écriture JSON, badge retiré, retour à la
    // liste des films.
    private void TerminerSauvegarde()
    {
        DonneesService.Sauvegarder();
        btnSauvegarder.BadgeText = null;
        zoneSauvegarde.Visibility = Visibility.Collapsed;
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

    // Les champs sont liés à la copie (bindings TwoWay) : il ne
    // reste que les finitions — espaces en trop retirés, date
    // effacée remplacée par aujourd'hui, année synchronisée.
    private void LireChampsDansCopie()
    {
        _copie.Titre = titre.Text.Trim();
        _copie.Realisateur = realisateur.Text.Trim();
        _copie.DateSortie = dateSortie.SelectedDate ?? DateTime.Today;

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
