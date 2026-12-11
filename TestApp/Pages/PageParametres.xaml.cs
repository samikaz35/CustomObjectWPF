using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CustomObjectWPF.Model;
using MesFilms.Models;
using MesFilms.Services;

namespace MesFilms.Pages;

/// <summary>
/// Page Paramètres : thème sombre, langue, couleur d'accent, taille
/// de police, films par page, tri par défaut, notifications, mot de
/// passe, export JSON des films et réinitialisation des données.
/// Chaque changement écrit dans DonneesService.Parametres puis
/// sauvegarde tout de suite.
/// </summary>
[System.ComponentModel.ToolboxItem(false)]
public partial class PageParametres : UserControl
{
    // Vrai pendant qu'on recharge les contrôles depuis les paramètres
    // (Rafraichir) : les handlers des événements hérités de WPF
    // (Checked/Unchecked des interrupteurs et radios, ValueChanged
    // du Slider) ignorent alors les événements, pour ne pas
    // sauvegarder ni appliquer le thème en cascade — SilentUpdate
    // (v56) ne peut pas supprimer ces événements-là, il couvre les
    // événements librairie (ComboBox, NumericUpDown, ColorPicker).
    // Vrai dès le départ : le ValueChanged WPF du Slider levé
    // pendant InitializeComponent est absorbé aussi.
    private bool _chargement = true;

    // Les langues proposées (noms propres : pas de traduction).
    private readonly List<string> _langues = new() { "Français", "English" };

    public PageParametres()
    {
        // SilentUpdate (v56) pendant le chargement XAML : le
        // NumericUpDown borné à son Minimum ne lève pas
        // ValueChanged. Le Slider, lui, lève son ValueChanged WPF
        // quand même : _chargement (vrai au départ) l'absorbe.
        using (SilentUpdate.Begin())
        {
            InitializeComponent();
        }
        cboLangue.ItemsSource = _langues;
        Langues.LangueChangee += Rafraichir;
        Rafraichir();

        // Démo W14 (v58) : MaxLength=8 en XAML, mot de passe de
        // 20 caractères posé en code — précédent WPF : la valeur
        // est conservée et affichée en entier (20 points), la
        // frappe ne peut plus ajouter, l'effacement reste
        // possible. Voir NOTES-TEST.md section 9.
        txtMotDePasse.Password = "mot-de-passe-20-car!";
    }

    /// <summary>Recharge tous les contrôles depuis les paramètres.</summary>
    public void Rafraichir()
    {
        _chargement = true;
        Parametres p = DonneesService.Parametres;

        // SilentUpdate (v56) rend les événements librairie
        // silencieux pendant ces poses ; _chargement couvre en
        // plus les événements hérités de WPF (Checked/Unchecked,
        // Slider.ValueChanged).
        using (SilentUpdate.Begin())
        {
            tglThemeSombre.IsChecked = p.ThemeSombre;
            cboLangue.SelectedIndex = p.Langue == "English" ? 1 : 0;
            PoserAccent(p);
            sldPolice.Value = Math.Clamp(p.TaillePolice, 10, 24);
            numParPage.Value = p.FilmsParPage;
            radioTitre.IsChecked = p.TriParDefaut == "Titre";
            radioAnnee.IsChecked = p.TriParDefaut == "Année";
            radioNote.IsChecked = p.TriParDefaut == "Note";
            tglNotifications.IsChecked = p.Notifications;
        }
        // UiLanguage (v57) : les textes du ColorPicker (« Aucune
        // couleur », bouton Copier, lettres des curseurs) suivent
        // la langue de l'app, comme ceux du RichTextBox de la
        // critique (PageFicheFilm.Rafraichir). Hors FR/EN, la
        // librairie retombe sur l'anglais d'office.
        couleurAccent.UiLanguage = Langues.Actuelle == "English" ? "en" : "fr";
        txtPoliceValeur.Text = ((int)Math.Round(sldPolice.Value)).ToString();

        _chargement = false;
    }

    // Pose la couleur d'accent dans le ColorPicker : aucun accent
    // choisi ("") = l'état vide natif (IsEmpty, v56 — le contrôle
    // montre « aucune couleur » au lieu d'une couleur inventée
    // lue dans les ressources).
    private void PoserAccent(Parametres p)
    {
        if (!string.IsNullOrWhiteSpace(p.CouleurAccent))
        {
            try
            {
                couleurAccent.SelectedColor = (Color)ColorConverter.ConvertFromString(p.CouleurAccent);
                return;
            }
            catch
            {
                // Couleur illisible : on retombe sur l'état vide.
            }
        }
        couleurAccent.IsEmpty = true;
    }

    private void ThemeSombre_Change(object sender, RoutedEventArgs e)
    {
        if (_chargement) return;
        DonneesService.Parametres.ThemeSombre = tglThemeSombre.IsChecked == true;
        DonneesService.AppliquerTheme();
        DonneesService.Sauvegarder();

        // Rien à reposer dans le ColorPicker : sans accent
        // personnalisé, il est à l'état vide (IsEmpty) et suit le
        // thème tout seul ; avec un accent, la couleur choisie ne
        // change pas quand le thème bascule.
    }

    private void Langue_Changee(object sender, SelectionChangedEventArgs e)
    {
        // SelectedIndex (v56) : les poses en code sont silencieuses
        // (SilentUpdate dans Rafraichir), donc ce handler ne part
        // que sur un vrai choix de l'utilisateur.
        int index = cboLangue.SelectedIndex;
        if (index < 0 || index >= _langues.Count) return;
        string langue = _langues[index];
        DonneesService.Parametres.Langue = langue;
        // La propriété Language de la fenêtre (correcteur) suit via
        // MainWindow, abonnée à LangueChangee : on ne la pose pas ici.
        Langues.Appliquer(langue);
        DonneesService.Sauvegarder();
    }

    // Aperçu en direct pendant le choix (ColorChanged part à
    // chaque pas des curseurs) : le thème suit la couleur en
    // cours, sans rien enregistrer — l'enregistrement attend
    // ColorConfirmed.
    private void Accent_Apercu(object sender, ColorChangedEventArgs e)
    {
        string sauvegarde = DonneesService.Parametres.CouleurAccent;
        DonneesService.Parametres.CouleurAccent = couleurAccent.IsEmpty ? "" : e.NewColor.ToString();
        DonneesService.AppliquerTheme();
        DonneesService.Parametres.CouleurAccent = sauvegarde;
    }

    // Choix terminé (ColorConfirmed, v56 : la liste se referme
    // avec un choix, effacer inclus) : on enregistre et on
    // applique pour vrai.
    private void Accent_Confirme(object sender, ColorConfirmedEventArgs e)
    {
        DonneesService.Parametres.CouleurAccent = e.IsEmpty ? "" : e.NewColor.ToString();
        DonneesService.Sauvegarder();
        DonneesService.AppliquerTheme();
    }

    // Liste refermée : réappliquer le thème enregistré. Après un
    // choix confirmé, ça ne change rien ; après une annulation
    // (Échap), ça efface l'aperçu en direct.
    private void Accent_Ferme(object sender, RoutedEventArgs e)
    {
        DonneesService.AppliquerTheme();
    }

    private void Police_Changee(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_chargement) return;
        txtPoliceValeur.Text = ((int)Math.Round(e.NewValue)).ToString();
        DonneesService.Parametres.TaillePolice = e.NewValue;
        DonneesService.Sauvegarder();
    }

    private void ParPage_Change(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        // ValueChanged est silencieux pendant les poses en code
        // (SilentUpdate) : pas de garde nécessaire ici.
        DonneesService.Parametres.FilmsParPage = (int)e.NewValue;
        DonneesService.Sauvegarder();
    }

    private void Tri_Change(object sender, RoutedEventArgs e)
    {
        if (_chargement) return;
        if (sender == radioTitre) DonneesService.Parametres.TriParDefaut = "Titre";
        else if (sender == radioAnnee) DonneesService.Parametres.TriParDefaut = "Année";
        else if (sender == radioNote) DonneesService.Parametres.TriParDefaut = "Note";
        else return;
        DonneesService.Sauvegarder();
    }

    private void Notifications_Change(object sender, RoutedEventArgs e)
    {
        if (_chargement) return;
        DonneesService.Parametres.Notifications = tglNotifications.IsChecked == true;
        DonneesService.Sauvegarder();
    }

    private void ChangerMdp_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtMotDePasse.Password))
        {
            MainWindow.Instance?.AfficherToast(Langues.Get("msg_erreur"), Langues.Get("msg_mdp_requis"), false);
            txtMotDePasse.Focus();
            return;
        }

        // Clear() (v59) : vide le champ et son historique,
        // comme PasswordBox.Clear() — le mot de passe n'est
        // ni conservé ni journalisé.
        txtMotDePasse.Clear();
        MainWindow.Instance?.AfficherToast(Langues.Get("msg_succes"), Langues.Get("msg_mdp_change"));
    }

    private void Exporter_Choisi(object sender, FilePickedEventArgs e)
    {
        // e.FilePath (v56) : le chemin choisi voyage avec
        // l'événement, plus besoin de relire SelectedFilePath.
        string chemin = e.FilePath;
        if (string.IsNullOrWhiteSpace(chemin)) return;

        try
        {
            string json = JsonSerializer.Serialize(DonneesService.Films, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(chemin, json);
            MainWindow.Instance?.AfficherToast(Langues.Get("msg_succes"), Langues.Format("msg_exporte", chemin));
        }
        catch
        {
            MainWindow.Instance?.AfficherToast(Langues.Get("msg_erreur"), Langues.Get("msg_export_echec"), false);
        }
    }

    private void Reinitialiser_Click(object sender, RoutedEventArgs e)
    {
        DonneesService.SemerExemples();
        Langues.Appliquer(DonneesService.Parametres.Langue);
        DonneesService.AppliquerTheme();
        Rafraichir();
        MainWindow.Instance?.RafraichirBadges();
        MainWindow.Instance?.AfficherToast(Langues.Get("msg_succes"), Langues.Get("msg_reinitialise"));
    }
}
