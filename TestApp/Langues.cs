using System.Windows;

namespace MesFilms;

/// <summary>
/// Mini-mécanisme de langue de l'application (la langue vit côté app,
/// pas dans la librairie) : deux dictionnaires FR/EN, Appliquer() écrit
/// les textes dans Application.Resources pour que les
/// {DynamicResource cle} des fenêtres suivent, puis lève
/// LangueChangee pour le code qui doit réagir (ex. : la propriété
/// Language de la fenêtre pour le correcteur orthographique).
/// </summary>
public static class Langues
{
    /// <summary>Langue active : "Français" ou "English".</summary>
    public static string Actuelle { get; private set; } = "Français";

    /// <summary>Déclenché après chaque changement de langue.</summary>
    public static event Action? LangueChangee;

    /// <summary>
    /// Applique une langue ("Français" ou "English" ; tout autre texte
    /// retombe sur le français) : pose chaque texte dans
    /// Application.Resources, puis lève LangueChangee.
    /// </summary>
    public static void Appliquer(string langue)
    {
        Actuelle = langue == "English" ? "English" : "Français";
        Dictionary<string, string> table = Actuelle == "English" ? English : Francais;

        if (Application.Current != null)
        {
            foreach (KeyValuePair<string, string> paire in table)
                Application.Current.Resources[paire.Key] = paire.Value;
        }

        LangueChangee?.Invoke();
    }

    /// <summary>Le texte d'une clé dans la langue active (repli : la clé elle-même).</summary>
    public static string Get(string cle)
    {
        Dictionary<string, string> table = Actuelle == "English" ? English : Francais;
        return table.TryGetValue(cle, out string? texte) ? texte : cle;
    }

    /// <summary>Le texte d'une clé avec ses {0}, {1}... remplis.</summary>
    public static string Format(string cle, params object[] args)
    {
        return string.Format(Get(cle), args);
    }

    private static readonly Dictionary<string, string> Francais = new()
    {
        ["app_titre"] = "MesFilms",
        ["login_titre"] = "Connexion",
        ["login_utilisateur"] = "Nom d'utilisateur",
        ["login_motdepasse"] = "Mot de passe",
        ["login_souvenir"] = "Se souvenir de moi",
        ["login_connexion"] = "Connexion",
        ["login_champs_vides"] = "Entre ton nom d'utilisateur et ton mot de passe.",
        ["login_bienvenue"] = "Bienvenue, {0} !",
        ["nav_films"] = "Films",
        ["nav_vus"] = "Vus",
        ["nav_statistiques"] = "Statistiques",
        ["nav_parametres"] = "Paramètres",
        ["nav_deconnexion"] = "Déconnexion",
        ["nav_recherche"] = "Rechercher un film...",
        ["nav_connecte"] = "Connecté : {0}",
        ["films_titre"] = "Mes films",
        ["films_recherche"] = "Filtrer les films...",
        ["seg_tous"] = "Tous",
        ["seg_vus"] = "Vus",
        ["seg_a_voir"] = "À voir",
        ["films_filtres"] = "Filtres avancés",
        ["films_genre"] = "Genre",
        ["films_tous_genres"] = "Tous",
        ["films_depuis"] = "Sortis après le",
        ["films_note"] = "Note",
        ["films_vus_seulement"] = "Vus seulement",
        ["films_aucun"] = "Aucun film trouvé.",
        ["films_details"] = "Détails",
        ["films_nouveau"] = "Nouveau film",
        ["films_genre_tous"] = "Tous",
        ["films_resultats"] = "{0} film(s)",
        ["films_vu"] = "Vu",
        ["fiche_nouveau"] = "Nouveau film",
        ["fiche_modifier"] = "Modifier le film",
        ["fiche_titre"] = "Titre",
        ["fiche_genre"] = "Genre",
        ["fiche_realisateur"] = "Réalisateur",
        ["fiche_acteurs"] = "Acteurs",
        ["fiche_critique"] = "Critique",
        ["msg_collage_capacite"] = "Collage refusé : le texte dépasserait la capacité du champ.",
        ["msg_collage_plafond"] = "Collage refusé : le contenu dépasse la taille maximale acceptée.",
        ["msg_collage_format"] = "Collage refusé : ce format n'est pas accepté ici.",
        ["fiche_apercu_public"] = "Aperçu Markdown (renderer public, sans RichTextBox)",
        ["fiche_edition_bloc"] = "Édition par bloc",
        ["fiche_note"] = "Note : {0} / 5",
        ["fiche_vu"] = "Vu",
        ["fiche_date_sortie"] = "Date de sortie",
        ["fiche_duree"] = "Durée (minutes)",
        ["fiche_sauvegarder"] = "Sauvegarder",
        ["fiche_supprimer"] = "Supprimer",
        ["fiche_retour"] = "Retour",
        ["fiche_sauvegarde_en_cours"] = "Sauvegarde en cours...",
        ["msg_titre_requis"] = "Le titre est requis.",
        ["msg_sauvegarde"] = "Film sauvegardé.",
        ["msg_supprime"] = "Film supprimé.",
        ["msg_importe"] = "Fichier importé : {0}",
        ["msg_mdp_requis"] = "Entre un nouveau mot de passe.",
        ["msg_export_echec"] = "L'export a échoué.",
        ["msg_succes"] = "Succès",
        ["msg_erreur"] = "Erreur",
        ["msg_info"] = "Information",
        ["msg_mdp_change"] = "Mot de passe changé.",
        ["msg_reinitialise"] = "Données réinitialisées.",
        ["stats_titre"] = "Statistiques",
        ["stats_vue"] = "Vue d'ensemble",
        ["stats_par_genre"] = "Par genre",
        ["stats_total"] = "Films au total",
        ["stats_vus"] = "Vus",
        ["stats_note_moyenne"] = "Note moyenne",
        ["stats_periode"] = "Période",
        ["per_semaine"] = "Semaine",
        ["per_mois"] = "Mois",
        ["per_tout"] = "Tout",
        ["stats_apercu"] = "Aperçu",
        ["stats_taille_police"] = "Taille de police",
        ["stats_rappel"] = "Heure de séance",
        ["stats_apercu_texte"] = "Exemple de texte pour l'aperçu.",
        ["stats_vus_pct"] = "{0} % de films vus",
        ["stats_nb"] = "{0} film(s)",
        ["param_titre"] = "Paramètres",
        ["param_theme_sombre"] = "Thème sombre",
        ["param_langue"] = "Langue",
        ["param_accent"] = "Couleur d'accent",
        ["param_police"] = "Taille de police",
        ["param_par_page"] = "Films par page",
        ["param_tri"] = "Tri par défaut",
        ["tri_titre"] = "Titre",
        ["tri_annee"] = "Année",
        ["tri_note"] = "Note",
        ["param_notifications"] = "Notifications",
        ["param_motdepasse"] = "Mot de passe",
        ["param_changer_mdp"] = "Changer le mot de passe",
        ["msg_exporte"] = "Exporté : {0}",
        ["param_reinitialiser"] = "Réinitialiser les données",
    };

    private static readonly Dictionary<string, string> English = new()
    {
        ["app_titre"] = "MesFilms",
        ["login_titre"] = "Sign in",
        ["login_utilisateur"] = "User name",
        ["login_motdepasse"] = "Password",
        ["login_souvenir"] = "Remember me",
        ["login_connexion"] = "Sign in",
        ["login_champs_vides"] = "Enter your user name and password.",
        ["login_bienvenue"] = "Welcome, {0}!",
        ["nav_films"] = "Movies",
        ["nav_vus"] = "Watched",
        ["nav_statistiques"] = "Statistics",
        ["nav_parametres"] = "Settings",
        ["nav_deconnexion"] = "Sign out",
        ["nav_recherche"] = "Search a movie...",
        ["nav_connecte"] = "Signed in: {0}",
        ["films_titre"] = "My movies",
        ["films_recherche"] = "Filter movies...",
        ["seg_tous"] = "All",
        ["seg_vus"] = "Watched",
        ["seg_a_voir"] = "To watch",
        ["films_filtres"] = "Advanced filters",
        ["films_genre"] = "Genre",
        ["films_tous_genres"] = "All",
        ["films_depuis"] = "Released after",
        ["films_note"] = "Rating",
        ["films_vus_seulement"] = "Watched only",
        ["films_aucun"] = "No movie found.",
        ["films_details"] = "Details",
        ["films_nouveau"] = "New movie",
        ["films_genre_tous"] = "All",
        ["films_resultats"] = "{0} movie(s)",
        ["films_vu"] = "Watched",
        ["fiche_nouveau"] = "New movie",
        ["fiche_modifier"] = "Edit movie",
        ["fiche_titre"] = "Title",
        ["fiche_genre"] = "Genre",
        ["fiche_realisateur"] = "Director",
        ["fiche_acteurs"] = "Cast",
        ["fiche_critique"] = "Review",
        ["msg_collage_capacite"] = "Paste refused: the text would exceed the field capacity.",
        ["msg_collage_plafond"] = "Paste refused: the content exceeds the maximum accepted size.",
        ["msg_collage_format"] = "Paste refused: this format is not accepted here.",
        ["fiche_apercu_public"] = "Markdown preview (public renderer, no RichTextBox)",
        ["fiche_edition_bloc"] = "Block editing",
        ["fiche_note"] = "Rating: {0} / 5",
        ["fiche_vu"] = "Watched",
        ["fiche_date_sortie"] = "Release date",
        ["fiche_duree"] = "Runtime (minutes)",
        ["fiche_sauvegarder"] = "Save",
        ["fiche_supprimer"] = "Delete",
        ["fiche_retour"] = "Back",
        ["fiche_sauvegarde_en_cours"] = "Saving...",
        ["msg_titre_requis"] = "The title is required.",
        ["msg_sauvegarde"] = "Movie saved.",
        ["msg_supprime"] = "Movie deleted.",
        ["msg_importe"] = "File imported: {0}",
        ["msg_mdp_requis"] = "Enter a new password.",
        ["msg_export_echec"] = "The export failed.",
        ["msg_succes"] = "Success",
        ["msg_erreur"] = "Error",
        ["msg_info"] = "Information",
        ["msg_mdp_change"] = "Password changed.",
        ["msg_reinitialise"] = "Data reset.",
        ["stats_titre"] = "Statistics",
        ["stats_vue"] = "Overview",
        ["stats_par_genre"] = "By genre",
        ["stats_total"] = "Total movies",
        ["stats_vus"] = "Watched",
        ["stats_note_moyenne"] = "Average rating",
        ["stats_periode"] = "Period",
        ["per_semaine"] = "Week",
        ["per_mois"] = "Month",
        ["per_tout"] = "All",
        ["stats_apercu"] = "Preview",
        ["stats_taille_police"] = "Font size",
        ["stats_rappel"] = "Showtime",
        ["stats_apercu_texte"] = "Sample text for the preview.",
        ["stats_vus_pct"] = "{0}% watched",
        ["stats_nb"] = "{0} movie(s)",
        ["param_titre"] = "Settings",
        ["param_theme_sombre"] = "Dark theme",
        ["param_langue"] = "Language",
        ["param_accent"] = "Accent color",
        ["param_police"] = "Font size",
        ["param_par_page"] = "Movies per page",
        ["param_tri"] = "Default sort",
        ["tri_titre"] = "Title",
        ["tri_annee"] = "Year",
        ["tri_note"] = "Rating",
        ["param_notifications"] = "Notifications",
        ["param_motdepasse"] = "Password",
        ["param_changer_mdp"] = "Change password",
        ["msg_exporte"] = "Exported: {0}",
        ["param_reinitialiser"] = "Reset data",
    };
}
