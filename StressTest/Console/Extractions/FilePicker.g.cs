// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de FilePickerCustom.cs:1231 le 2026-12-02 — adaptations : verbatim sauf visibilité (filtre/titre/extension/nom/dossiers bornés avant pose sur le dialogue, v59 Lot 3C).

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
    /// flux alternatif NTFS, « fichier.txt:hidden »), ou égal à
    /// « . » / « .. ». Un nom réservé (CON, NUL...) reste
    /// proposé : c'est le dialogue Windows qui le refuse à la
    /// confirmation (ValidateNames, défaut intact).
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
        return nom;
    }

    /// <summary>
    /// Dossier de départ dérivé du chemin choisi, ou null =
    /// laisser Windows choisir. Extraction manuelle du dossier
    /// (tout avant le dernier séparateur ; un chemin qui est
    /// déjà un dossier avec séparateur final donne ce dossier).
    /// Aucune sonde disque ou réseau : le dossier local est posé
    /// tel quel, Windows retombe sur son défaut s'il n'existe
    /// plus. Un dossier réseau (UNC) dérivé des données n'est
    /// jamais posé : la librairie ne doit pas initier de
    /// connexion SMB (gel, fuite d'authentification possible).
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
        if (BornesExtrait.EstCheminReseau(dossier)) return null;
        return dossier;
    }

    /// <summary>
    /// Dossier initial explicite à poser, ou null = ne pas poser
    /// (vide/blanc, ou plus long que la limite des chemins longs
    /// Windows). Un dossier réseau explicite reste honoré tel
    /// quel : c'est le choix de l'app hôte, pas une sonde de la
    /// librairie (décision du lot 2, conservée).
    /// </summary>
    public static string? DossierExpliciteAPoser(string? dossier)
        => !string.IsNullOrWhiteSpace(dossier) && dossier.Length <= MaxLongueurChemin
            ? dossier
            : null;

    // Caractères interdits dans un segment de nom de fichier
    // Windows : contrôles (0-31) + < > : " / \ | ? *. Jeu
    // explicite (pas Path.GetInvalidFileNameChars, qui dépend
    // de la plateforme d'exécution) : même verdict sous Windows
    // et dans les tests console sous Linux.
    private static bool EstInterditNomFichier(char c)
        => c < 32 || c == '<' || c == '>' || c == ':' || c == '"'
            || c == '/' || c == '\\' || c == '|' || c == '?' || c == '*';
}
