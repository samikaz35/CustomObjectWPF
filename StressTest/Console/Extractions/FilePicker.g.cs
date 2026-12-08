// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de FilePickerCustom.cs:1668 le 2026-12-08 — adaptations : verbatim sauf visibilité (filtre/titre/extension/nom/dossiers bornés avant pose sur le dialogue, v59 Lot 3C).

#nullable enable

using System;

namespace StressConsole.Extractions;
public static class FilePickerDialogue
{
    /// <summary>Longueur maximale d'un filtre posé (au-delà : repli localisé).</summary>
    public const int MaxLongueurFiltre = 4096;

    /// <summary>Longueur maximale d'un titre posé (au-delà : titre par défaut du dialogue).</summary>
    public const int MaxLongueurTitre = 1024;

    /// <summary>Longueur maximale d'une extension DefaultExt posée.</summary>
    public const int MaxLongueurExtension = 64;

    /// <summary>Longueur maximale d'un nom de fichier proposé (limite NTFS d'un segment).</summary>
    public const int MaxLongueurNomFichier = 255;

    /// <summary>Longueur maximale d'un chemin posé (limite des chemins longs Windows).</summary>
    public const int MaxLongueurChemin = 32767;

    // Séparateurs de chemin Windows acceptés par les extractions
    // manuelles (Windows accepte les deux).
    private static readonly char[] Separateurs = { '\\', '/' };

    /// <summary>
    /// Filtre à poser : le filtre explicite s'il tient dans la
    /// borne, sinon le repli localisé « tous les fichiers ».
    /// null explicite = repli (sémantique v56). Un filtre mal
    /// formé mais court passe ici et retombe au setter (catch
    /// dans BrowseButton_Click, v57 W12).
    /// </summary>
    public static string FiltreAPoser(string? filtreExplicite, string filtreLocalise)
        => filtreExplicite != null && filtreExplicite.Length <= MaxLongueurFiltre
            ? filtreExplicite
            : filtreLocalise;

    /// <summary>
    /// Titre à poser, ou null = ne pas poser (titre absurde : le
    /// dialogue garde son titre par défaut). "" reste posé
    /// (dialogue sans titre, sémantique établie de DialogTitle).
    /// </summary>
    public static string? TitreAPoser(string titreEffectif)
        => titreEffectif.Length <= MaxLongueurTitre ? titreEffectif : null;

    /// <summary>
    /// Extension DefaultExt assainie, ou null = ne pas poser.
    /// Espaces de bord retirés, points de tête retirés (« .json »
    /// et « json » marchent, comme avant) ; refusée si vide, trop
    /// longue, à caractères interdits dans un nom de fichier, à
    /// espaces intérieurs, ou terminée/doublée de points
    /// (« gz. », « tar..gz » donneraient des noms bizarres). Un
    /// point intérieur simple (« tar.gz ») reste permis.
    /// </summary>
    public static string? ExtensionSure(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension)) return null;
        string ext = extension.Trim().TrimStart('.');
        if (ext.Length == 0 || ext.Length > MaxLongueurExtension) return null;
        foreach (char c in ext)
        {
            if (EstInterditNomFichier(c) || char.IsWhiteSpace(c)) return null;
        }
        if (ext.EndsWith(".", StringComparison.Ordinal)
            || ext.Contains("..", StringComparison.Ordinal)) return null;
        return ext;
    }

    /// <summary>
    /// Nom de fichier à proposer (dialog.FileName), ou null = ne
    /// pas poser. Dernier segment du chemin (extraction
    /// manuelle) ; refusé si vide, plus long que la limite NTFS
    /// d'un segment, à caractères interdits (dont le « : » d'un
    /// flux alternatif NTFS, « fichier.txt:hidden »), égal à
    /// « . » / « .. », terminé par un point ou un espace
    /// (Windows les rogne : le nom confirmé différerait du nom
    /// proposé, audit v59), ou nom réservé Windows (CON, PRN,
    /// AUX, NUL, COM1-9, LPT1-9, avec ou sans extension — le
    /// dialogue le refuserait à la confirmation ; ne pas le
    /// proposer évite un aller-retour d'erreur).
    /// </summary>
    public static string? NomFichierPropose(string? chemin)
    {
        if (string.IsNullOrEmpty(chemin)) return null;
        int sep = chemin.LastIndexOfAny(Separateurs);
        string nom = sep >= 0 ? chemin.Substring(sep + 1) : chemin;
        if (nom.Length == 0 || nom.Length > MaxLongueurNomFichier) return null;
        if (nom == "." || nom == "..") return null;
        foreach (char c in nom)
        {
            if (EstInterditNomFichier(c)) return null;
        }
        if (nom.EndsWith(".", StringComparison.Ordinal)
            || nom.EndsWith(" ", StringComparison.Ordinal)) return null;
        if (EstNomReserve(nom)) return null;
        return nom;
    }

    /// <summary>
    /// Dossier de départ dérivé du chemin choisi, ou null =
    /// laisser Windows choisir. Extraction manuelle du dossier
    /// (tout avant le dernier séparateur ; un chemin qui est
    /// déjà un dossier avec séparateur final donne ce dossier).
    /// La librairie ne sonde rien elle-même : le dossier local
    /// est posé tel quel et sa résolution par le shell
    /// (SHCreateItemFromParsingName dans PrepareDialog) rend
    /// un item null si le dossier n'existe plus — Windows
    /// retombe alors sur son défaut. Un dossier réseau (UNC,
    /// séparateurs mixtes compris) dérivé des données n'est
    /// jamais posé : la librairie ne doit pas initier de
    /// connexion SMB (gel, fuite d'authentification possible).
    /// Un dossier à caractères interdits dans un chemin
    /// Windows n'est pas posé non plus (audit v59 : le shell
    /// peut lever dessus au lieu de rendre un item null).
    /// </summary>
    public static string? DossierDerive(string? chemin)
    {
        if (string.IsNullOrEmpty(chemin) || chemin.Length > MaxLongueurChemin) return null;
        int sep = chemin.LastIndexOfAny(Separateurs);
        if (sep < 0) return null;
        string dossier = chemin.Substring(0, sep + 1);
        // Racine lecteur (« C:\ », « \ ») : garder le séparateur
        // final, il fait partie de la racine ; sinon le retirer
        // (« C:\a\ » -> « C:\a »).
        if (dossier.Length > 3) dossier = dossier.TrimEnd(Separateurs);
        if (dossier.Length == 0) return null;
        // Racine lecteur après rognage (« C:\\f.txt » ->
        // « C: ») : restaurer le séparateur, sinon « C: »
        // désigne le dossier courant du lecteur C: (relatif
        // lecteur), pas sa racine (audit v59).
        if (dossier.Length == 2 && dossier[1] == ':') dossier += "\\";
        if (BornesExtrait.EstCheminReseau(dossier)) return null;
        if (!DossierPosable(dossier)) return null;
        return dossier;
    }

    /// <summary>
    /// Dossier initial explicite à poser, ou null = ne pas poser
    /// (vide/blanc, plus long que la limite des chemins longs
    /// Windows, ou à caractères interdits dans un chemin
    /// Windows — audit v59 : PrepareDialog laisse remonter
    /// les refus du shell autres que « introuvable », un
    /// dossier absurde rendait le bouton muet ; le repli sans
    /// dossier de BrowseButton_Click reste en second filet).
    /// Un dossier réseau explicite reste honoré tel quel :
    /// c'est le choix de l'app hôte, pas une sonde de la
    /// librairie (décision du lot 2, conservée).
    /// </summary>
    public static string? DossierExpliciteAPoser(string? dossier)
        => !string.IsNullOrWhiteSpace(dossier) && dossier.Length <= MaxLongueurChemin && DossierPosable(dossier)
            ? dossier
            : null;

    // Un dossier est-il posable sur le dialogue ? Refuse les
    // caractères interdits dans un chemin Windows (contrôles
    // 0-31, < > " | ? *) : SHCreateItemFromParsingName peut
    // lever dessus (HRESULT autre que FILE_NOT_FOUND /
    // PATH_NOT_FOUND, que PrepareDialog laisse remonter).
    // Le « ? » du préfixe de chemin long \\?\ reste permis,
    // et le « : » n'est pas refusé (lettre de lecteur,
    // « shell:Downloads », GUID shell « ::{...} » légitimes).
    private static bool DossierPosable(string dossier)
    {
        int debut = 0;
        if (dossier.Length >= 4
            && (dossier[0] == '\\' || dossier[0] == '/')
            && (dossier[1] == '\\' || dossier[1] == '/')
            && dossier[2] == '?'
            && (dossier[3] == '\\' || dossier[3] == '/'))
        {
            debut = 4;
        }
        for (int i = debut; i < dossier.Length; i++)
        {
            char c = dossier[i];
            if (c < 32 || c == '<' || c == '>' || c == '"' || c == '|' || c == '?' || c == '*')
                return false;
        }
        return true;
    }

    // Nom de fichier réservé Windows (CON, PRN, AUX, NUL,
    // COM1-9, LPT1-9 et variantes en exposant ¹²³ que Windows
    // réserve aussi) : la réservation porte sur le nom de
    // base, avant le premier point (« CON.txt » est réservé),
    // insensible à la casse, points et espaces finaux du nom
    // de base rognés comme Windows le fait.
    private static bool EstNomReserve(string nom)
    {
        int point = nom.IndexOf('.');
        string baseNom = (point >= 0 ? nom.Substring(0, point) : nom).TrimEnd('.', ' ');
        switch (baseNom.ToUpperInvariant())
        {
            case "CON":
            case "PRN":
            case "AUX":
            case "NUL":
            case "COM1":
            case "COM2":
            case "COM3":
            case "COM4":
            case "COM5":
            case "COM6":
            case "COM7":
            case "COM8":
            case "COM9":
            case "COM\u00B9":
            case "COM\u00B2":
            case "COM\u00B3":
            case "LPT1":
            case "LPT2":
            case "LPT3":
            case "LPT4":
            case "LPT5":
            case "LPT6":
            case "LPT7":
            case "LPT8":
            case "LPT9":
            case "LPT\u00B9":
            case "LPT\u00B2":
            case "LPT\u00B3":
                return true;
            default:
                return false;
        }
    }

    // Caractères interdits dans un segment de nom de fichier
    // Windows : contrôles (0-31) + < > : " / \ | ? *. Jeu
    // explicite (pas Path.GetInvalidFileNameChars, qui dépend
    // de la plateforme d'exécution) : même verdict sous Windows
    // et dans les tests console sous Linux.
    private static bool EstInterditNomFichier(char c)
        => c < 32 || c == '<' || c == '>' || c == ':' || c == '"'
            || c == '/' || c == '\\' || c == '|' || c == '?' || c == '*';
}
