using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using CustomObjectWPF.Model;
using MesFilms.Services;

namespace MesFilms;

/// <summary>
/// Fenêtre de connexion : nom d'utilisateur, mot de passe (avec œil),
/// « Se souvenir de moi », bouton Connexion. Succès : ouvre MainWindow.
/// </summary>
public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();

        AppliquerLangueFenetre();
        Langues.LangueChangee += AppliquerLangueFenetre;

        // Préremplir avec le dernier utilisateur mémorisé.
        txtUtilisateur.Text = DonneesService.Parametres.DernierUtilisateur;
        chkSouvenir.IsChecked = !string.IsNullOrEmpty(DonneesService.Parametres.DernierUtilisateur);
        VerifierChamps();
    }

    // Pose la langue de la fenêtre (correcteur orthographique).
    private void AppliquerLangueFenetre()
    {
        Language = XmlLanguage.GetLanguage(Langues.Actuelle == "English" ? "en-US" : "fr-FR");
    }

    // Un champ a changé : le bouton s'active quand les deux sont remplis.
    private void Champ_Change(object sender, RoutedEventArgs e)
    {
        VerifierChamps();
    }

    private void VerifierChamps()
    {
        // Patron mot de passe v59 : Password n'est pas bindable
        // (comme le PasswordBox natif) — on réagit à
        // PasswordChanged (Champ_Change) et on lit la valeur en
        // code, au moment du besoin. SecurePassword donnerait
        // une copie SecureString si un vrai secret devait
        // voyager sans passer par une string.
        btnConnexion.IsEnabled =
            !string.IsNullOrWhiteSpace(txtUtilisateur.Text) &&
            !string.IsNullOrEmpty(txtMotDePasse.Password);
    }

    // Entrée dans un champ = tenter la connexion (le toast
    // « champs vides » reste atteignable même si le bouton est désactivé).
    private void Champ_Entree(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            Connexion_Click(sender, e);
    }

    private void Connexion_Click(object sender, RoutedEventArgs e)
    {
        // Filet de sécurité : champs vides = message d'erreur.
        if (string.IsNullOrWhiteSpace(txtUtilisateur.Text) || string.IsNullOrEmpty(txtMotDePasse.Password))
        {
            // ToastCustom.Show (v56) : durée 0 = le message reste
            // jusqu'au X ou au clic, comme l'ancienne instance.
            // L'hôte est le Grid racine (Show cherche un Panel).
            ToastCustom.Show(racine, Langues.Get("msg_erreur"),
                             Langues.Get("login_champs_vides"), ToastType.Error, 0);
            return;
        }

        DonneesService.Utilisateur = txtUtilisateur.Text.Trim();

        if (chkSouvenir.IsChecked == true)
        {
            DonneesService.Parametres.DernierUtilisateur = DonneesService.Utilisateur;
            DonneesService.Sauvegarder();
        }

        MainWindow fenetre = new MainWindow();
        fenetre.Show();
        Close();
    }
}
