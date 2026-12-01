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
public partial class PageParametres : UserControl
{
    // Vrai pendant qu'on recharge les contrôles depuis les paramètres
    // (Rafraichir) : les handlers ignorent alors les événements, pour
    // ne pas sauvegarder ni appliquer le thème en cascade. Vrai dès
    // le départ : les événements levés pendant InitializeComponent
    // (ex. : le NumericUpDown borné à son Minimum) sont ignorés aussi.
    private bool _chargement = true;

    // Les langues proposées (noms propres : pas de traduction).
    private readonly List<string> _langues = new() { "Français", "English" };

    public PageParametres()
    {
        InitializeComponent();
        cboLangue.ItemsSource = _langues;
        Langues.LangueChangee += Rafraichir;
        Rafraichir();
    }

    /// <summary>Recharge tous les contrôles depuis les paramètres.</summary>
    public void Rafraichir()
    {
        _chargement = true;
        Parametres p = DonneesService.Parametres;

        tglThemeSombre.IsChecked = p.ThemeSombre;
        cboLangue.SelectedItem = p.Langue == "English" ? _langues[1] : _langues[0];
        couleurAccent.SelectedColor = CouleurAffichee(p);
        sldPolice.Value = Math.Clamp(p.TaillePolice, 10, 24);
        txtPoliceValeur.Text = ((int)Math.Round(sldPolice.Value)).ToString();
        numParPage.Value = p.FilmsParPage;
        radioTitre.IsChecked = p.TriParDefaut == "Titre";
        radioAnnee.IsChecked = p.TriParDefaut == "Année";
        radioNote.IsChecked = p.TriParDefaut == "Note";
        tglNotifications.IsChecked = p.Notifications;

        _chargement = false;
    }

    // La couleur à montrer dans le ColorPicker : l'accent choisi, ou
    // (aucun accent choisi = "") l'accent du thème actuel, juste pour
    // l'affichage — sans l'enregistrer (le ColorPicker n'a pas d'état
    // "aucune couleur", il montre toujours une couleur).
    private Color CouleurAffichee(Parametres p)
    {
        if (!string.IsNullOrWhiteSpace(p.CouleurAccent))
        {
            try
            {
                return (Color)ColorConverter.ConvertFromString(p.CouleurAccent);
            }
            catch
            {
                // Couleur illisible : on retombe sur l'accent du thème.
            }
        }

        if (Application.Current?.Resources["ThemeAccent"] is SolidColorBrush pinceau)
            return pinceau.Color;
        return Colors.Black;
    }

    private void ThemeSombre_Change(object sender, RoutedEventArgs e)
    {
        if (_chargement) return;
        DonneesService.Parametres.ThemeSombre = tglThemeSombre.IsChecked == true;
        DonneesService.AppliquerTheme();
        DonneesService.Sauvegarder();

        // L'accent du thème vient peut-être de changer : si aucun
        // accent personnalisé n'est choisi, on repose l'affichage du
        // ColorPicker sur le nouvel accent (sans enregistrer).
        _chargement = true;
        couleurAccent.SelectedColor = CouleurAffichee(DonneesService.Parametres);
        _chargement = false;
    }

    private void Langue_Changee(object sender, SelectionChangedEventArgs e)
    {
        if (_chargement) return;
        if (cboLangue.SelectedItem is string langue)
        {
            DonneesService.Parametres.Langue = langue;
            // La propriété Language de la fenêtre (correcteur) suit via
            // MainWindow, abonnée à LangueChangee : on ne la pose pas ici.
            Langues.Appliquer(langue);
            DonneesService.Sauvegarder();
        }
    }

    private void Accent_Change(object sender, ColorChangedEventArgs e)
    {
        if (_chargement) return;
        DonneesService.Parametres.CouleurAccent = e.NewColor.ToString();
        DonneesService.Sauvegarder();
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
        if (_chargement) return;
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

        txtMotDePasse.Password = "";
        MainWindow.Instance?.AfficherToast(Langues.Get("msg_succes"), Langues.Get("msg_mdp_change"));
    }

    private void Exporter_Choisi(object sender, RoutedEventArgs e)
    {
        string chemin = exporteur.SelectedFilePath;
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
