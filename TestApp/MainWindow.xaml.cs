using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using CustomObjectWPF.Model;
using MesFilms.Models;
using MesFilms.Services;

namespace MesFilms;

/// <summary>
/// Fenêtre principale : barre latérale de navigation à gauche, la page
/// choisie à droite. Les pages passent par MainWindow.Instance pour
/// naviguer, ouvrir la fiche d'un film et afficher des messages.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>L'instance ouverte (les pages s'en servent pour naviguer).</summary>
    public static MainWindow? Instance { get; private set; }

    // Vrai pendant qu'on synchronise la sélection du menu en code
    // (évite de re-déclencher la navigation en boucle). Cette garde
    // reste nécessaire même avec SilentUpdate (v56) :
    // SelectionChanged d'une ListBox est un événement hérité de WPF
    // (Selector), que la librairie ne peut pas supprimer.
    private bool _synchronisation;

    // Le DataContext de l'item Vus : RafraichirBadges y pose le
    // nombre de films vus, ItemBadgeTextPath l'affiche en pastille.
    private readonly ElementNav _navVus = new();

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;

        // Badge par item (v56) : chaque item de navigation reçoit
        // un ElementNav comme DataContext ; seul Vus affiche un
        // nombre (RafraichirBadges), les autres restent à null.
        itemFilms.DataContext = new ElementNav();
        itemVus.DataContext = _navVus;
        itemStatistiques.DataContext = new ElementNav();
        itemParametres.DataContext = new ElementNav();

        AppliquerLangueFenetre();
        Langues.LangueChangee += SurLangueChangee;

        AfficherPage("films");
        RafraichirBadges();
    }

    private void Fenetre_Loaded(object sender, RoutedEventArgs e)
    {
        AfficherToast(Langues.Get("msg_succes"),
                      Langues.Format("login_bienvenue", DonneesService.Utilisateur));
    }

    // Pose la langue de la fenêtre (correcteur orthographique).
    private void AppliquerLangueFenetre()
    {
        Language = XmlLanguage.GetLanguage(Langues.Actuelle == "English" ? "en-US" : "fr-FR");
    }

    private void SurLangueChangee()
    {
        AppliquerLangueFenetre();
        RafraichirBadges();
    }

    /// <summary>
    /// Montre une page ("films", "vus", "statistiques",
    /// "parametres"), la rafraîchit et synchronise le menu.
    /// "vus" = la page Films en mode vus seulement.
    /// </summary>
    public void AfficherPage(string page)
    {
        MontrerPage(page);

        switch (page)
        {
            case "vus":
            case "films":
                pageFilms.Rafraichir();
                break;
            case "statistiques":
                pageStatistiques.Rafraichir();
                break;
            case "parametres":
                pageParametres.Rafraichir();
                break;
        }
    }

    // Montre une page sans la rafraîchir : la recherche globale
    // rafraîchit elle-même via AppliquerRecherche (une seule fois).
    private void MontrerPage(string page)
    {
        pageFilms.Visibility = Visibility.Collapsed;
        pageFicheFilm.Visibility = Visibility.Collapsed;
        pageStatistiques.Visibility = Visibility.Collapsed;
        pageParametres.Visibility = Visibility.Collapsed;

        switch (page)
        {
            case "vus":
                pageFilms.ModeVus = true;
                pageFilms.Visibility = Visibility.Visible;
                break;
            case "statistiques":
                pageStatistiques.Visibility = Visibility.Visible;
                break;
            case "parametres":
                pageParametres.Visibility = Visibility.Visible;
                break;
            default: // "films"
                pageFilms.ModeVus = false;
                pageFilms.Visibility = Visibility.Visible;
                break;
        }

        SynchroniserMenu(page);
    }

    /// <summary>Ouvre la fiche d'un film (null = nouveau film).</summary>
    public void OuvrirFiche(Film? film)
    {
        pageFilms.Visibility = Visibility.Collapsed;
        pageStatistiques.Visibility = Visibility.Collapsed;
        pageParametres.Visibility = Visibility.Collapsed;

        pageFicheFilm.Visibility = Visibility.Visible;
        pageFicheFilm.Charger(film);

        SynchroniserMenu("films");
    }

    /// <summary>Affiche un message temporaire (succès en vert, erreur en rouge).</summary>
    public void AfficherToast(string titre, string message, bool succes = true)
    {
        // ToastCustom.Show (v56) crée le toast, l'affiche 4 s et le
        // retire tout seul ; Type colore selon le succès ou
        // l'erreur — plus d'instance déclarée à gérer. L'hôte est
        // le Grid racine : Show cherche un Panel ancêtre, et une
        // fenêtre n'en a pas (Show(this, ...) serait un no-op).
        // Empilement (v57) : plusieurs Show rapprochés dans le
        // même coin se décalent au lieu de se recouvrir, et
        // redescendent quand un toast se ferme — rien à brancher
        // ici, Show s'en occupe (voir NOTES-TEST.md, section v57).
        ToastCustom.Show(racine, titre, message, succes ? ToastType.Success : ToastType.Error);
    }

    /// <summary>Met à jour la pastille Vus et le libellé utilisateur.</summary>
    public void RafraichirBadges()
    {
        int nbVus = DonneesService.Films.Count(f => f.Vu);
        _navVus.NbVus = nbVus > 0 ? nbVus : null;

        txtUtilisateur.Text = Langues.Format("nav_connecte", DonneesService.Utilisateur);
    }

    // Sélectionne l'item du menu qui porte data-page = page.
    private void SynchroniserMenu(string page)
    {
        IReadOnlyList<DependencyObject> trouves = DataHelper.FindByData(this, "page", page);
        if (trouves.Count > 0 && trouves[0] is ListBoxItem item && nav.SelectedItem != item)
        {
            _synchronisation = true;
            nav.SelectedItem = item;
            _synchronisation = false;
        }
    }

    private void Nav_SelectionChangee(object sender, SelectionChangedEventArgs e)
    {
        if (_synchronisation) return;
        if (nav.SelectedItem is ListBoxItem item)
        {
            string? page = DataHelper.GetDataValue(item, "page");
            if (!string.IsNullOrEmpty(page))
                AfficherPage(page);
        }
    }

    // Recherche globale : on va à la page Films avec le texte tapé.
    private void RechercheGlobale_Lancee(object sender, RoutedEventArgs e)
    {
        LancerRechercheGlobale();
    }

    private void RechercheGlobale_Changee(object sender, TextChangedEventArgs e)
    {
        LancerRechercheGlobale();
    }

    private void LancerRechercheGlobale()
    {
        MontrerPage("films");
        pageFilms.AppliquerRecherche(rechercheGlobale.Text);
    }

    private void Deconnexion_Click(object sender, RoutedEventArgs e)
    {
        DonneesService.Utilisateur = "";
        LoginWindow login = new LoginWindow();
        login.Show();
        Close();
    }
}
