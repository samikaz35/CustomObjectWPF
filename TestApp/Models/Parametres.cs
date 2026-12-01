namespace MesFilms.Models;

/// <summary>
/// Les réglages de l'application, sauvegardés dans donnees.json.
/// Classe simple : propriétés automatiques, valeurs par défaut.
/// </summary>
public class Parametres
{
    /// <summary>Thème sombre (vrai) ou clair (faux).</summary>
    public bool ThemeSombre { get; set; } = false;

    /// <summary>Langue de l'interface : "Français" ou "English".</summary>
    public string Langue { get; set; } = "Français";

    /// <summary>Couleur d'accent personnalisée ("" = aucun, celle du thème).</summary>
    public string CouleurAccent { get; set; } = "";

    /// <summary>Taille de police de la critique.</summary>
    public double TaillePolice { get; set; } = 14;

    /// <summary>Nombre de films affichés par page.</summary>
    public int FilmsParPage { get; set; } = 6;

    /// <summary>Notifications activées ou non.</summary>
    public bool Notifications { get; set; } = true;

    /// <summary>Heure de séance (rappel quotidien).</summary>
    public TimeSpan HeureRappel { get; set; } = new TimeSpan(9, 0, 0);

    /// <summary>Tri par défaut de la liste : "Titre", "Année" ou "Note".</summary>
    public string TriParDefaut { get; set; } = "Année";

    /// <summary>Dernier nom d'utilisateur connecté ("" = aucun).</summary>
    public string DernierUtilisateur { get; set; } = "";
}
