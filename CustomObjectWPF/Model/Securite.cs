// CustomObjectWPF — Securite — bornes de sécurité et mot de passe sécurisé

using Microsoft.Win32;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Bornes de sécurité partagées (nouveau v59, Lot 2A) : les
/// plafonds et gardes pures des surfaces durcies du Lot 2A
/// (presets ColorPicker, chemins Combo/AutoComplete/Search,
/// formats Date/Time, chemins réseau FilePicker, pile Toast,
/// marges des convertisseurs ; la teinte d'icônes SearchBox est
/// déléguée à IconTintHelper, même politique 4 Mpx). Fonctions
/// pures sans état, extraites pour les tests console : les
/// contrôles les appellent, la console les prouve. Chaque borne
/// est large devant tout usage légitime ; elle ne mord que sur
/// des valeurs venues de données hostiles ou d'un binding fou
/// (modèle de menace v59 : la librairie sera publique).
/// </summary>
internal static class BornesSecurite
{
    /// <summary>Pastilles de preset affichées au maximum (ColorPicker).</summary>
    internal const int MaxPastillesAffichees = 512;

    /// <summary>Toasts Show simultanés au maximum par pile (Panel + coin).</summary>
    internal const int MaxToastsParPile = 10;

    /// <summary>Longueur maximale d'un chemin de propriété (DisplayMemberPath/SelectedValuePath).</summary>
    internal const int MaxLongueurChemin = 512;

    /// <summary>Segments pointés maximaux d'un chemin de propriété.</summary>
    internal const int MaxSegmentsChemin = 32;

    /// <summary>Longueur maximale d'un format de date/heure (DateFormat/TimeFormat).</summary>
    internal const int MaxLongueurFormat = 256;

    /// <summary>Seuil de purge des caches de chemins (entrées).</summary>
    internal const int SeuilPurgeCacheChemin = 1024;

    /// <summary>
    /// Taille de pastille sûre : finie bornée à [8, 256], non
    /// finie (NaN, infinis) -> 24 (le défaut). Avant le Lot 2A,
    /// +Infini traversait Math.Max jusqu'à Width = +Infini et
    /// levait dans RefreshPresets.
    /// </summary>
    internal static double TaillePastille(double valeur)
    {
        return double.IsFinite(valeur) ? Math.Clamp(valeur, 8.0, 256.0) : 24.0;
    }

    /// <summary>
    /// Espacement de pastille sûr : fini borné à [0, 64], non
    /// fini -> 2 (le défaut). Même famille que TaillePastille.
    /// </summary>
    internal static double EspacementPastille(double valeur)
    {
        return double.IsFinite(valeur) ? Math.Clamp(valeur, 0.0, 64.0) : 2.0;
    }

    /// <summary>
    /// Un chemin de propriété est-il dans les bornes ? Vide/null
    /// = l'élément lui-même (valide, sémantique établie). Au-delà
    /// de 512 caractères ou 32 segments pointés : invalide, la
    /// résolution rend null au lieu de splitter et réfléchir sur
    /// un chemin géant par élément. Comptage prudent par points :
    /// un point dans une clé d'indexeur compte comme segment.
    /// </summary>
    internal static bool CheminValide(string? chemin)
    {
        if (string.IsNullOrEmpty(chemin)) return true;
        if (chemin.Length > MaxLongueurChemin) return false;
        int segments = 1;
        foreach (char c in chemin)
        {
            if (c == '.') segments++;
        }
        return segments <= MaxSegmentsChemin;
    }

    /// <summary>
    /// Format de date/heure borné : au-delà de 256 caractères,
    /// le format par défaut du contrôle gagne (coercition) ;
    /// null et les formats légitimes passent inchangés. Un format
    /// d'un mégaoctet venu de données produisait des sorties
    /// géantes à chaque synchronisation.
    /// </summary>
    internal static string? FormatBorne(string? format, string defaut)
    {
        return format != null && format.Length > MaxLongueurFormat ? defaut : format;
    }

    /// <summary>
    /// Chemin réseau (UNC \\serveur\partage ou //serveur) ?
    /// Un Directory.Exists synchrone sur un tel chemin déclenche
    /// une connexion SMB sur le thread d'interface (gel, fuite
    /// d'authentification possible) : on ne sonde jamais un
    /// chemin réseau dérivé des données. Les formes \\?\...
    /// comptent comme réseau (prudence : le dialogue retombe sur
    /// le dossier sûr choisi par Windows).
    /// </summary>
    internal static bool EstCheminReseau(string? chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin)) return false;
        string c = chemin.TrimStart();
        // Séparateurs mixtes compris (audit v59) : Windows
        // normalise « / » en « \ », un préfixe de deux
        // séparateurs quelconques (« \/serveur », « /\serveur »)
        // est un UNC — ne tester que « \\ » et « // » le
        // laissait passer.
        return c.Length >= 2
            && (c[0] == '\\' || c[0] == '/')
            && (c[1] == '\\' || c[1] == '/');
    }

    /// <summary>
    /// Nombre d'éléments à expulser d'une pile plafonnée :
    /// compte - plafond, jamais négatif. Plafond négatif = aucun
    /// plafond (0 expulsion) — les appelants passent un plafond
    /// positif ; la fonction reste honnête sur ses entrées.
    /// </summary>
    internal static int NombreAExpulser(int compte, int plafond)
    {
        if (plafond < 0) return 0;
        return Math.Max(0, compte - plafond);
    }

    /// <summary>
    /// Marge finie pour les convertisseurs Thickness : NaN et
    /// infinis -> 0 ; les valeurs finies sont bornées à
    /// ±1 000 000 (audit profond 2026-12-05 : une marge finie
    /// extrême, ex. 1e308, additionnée à la taille de l'enfant
    /// donne +Infini au layout, que UIElement.Measure rejette
    /// par InvalidOperationException — sources WPF
    /// UIElement.cs:671). Les marges légitimes, négatives
    /// comprises, sont très loin sous cette borne.
    /// </summary>
    internal static double MargeFinie(double valeur)
    {
        return double.IsFinite(valeur) ? Math.Clamp(valeur, -1000000.0, 1000000.0) : 0.0;
    }

    /// <summary>
    /// Égalité gardée pour les boucles de recherche d'index : un
    /// Equals hôte qui lève (item venu de données) vaut « pas
    /// égal » au lieu de planter la recherche. La sémantique
    /// normale (Equals statique, nulls gérés) est inchangée.
    /// </summary>
    internal static bool EgalSur(object? a, object? b)
    {
        try
        {
            return Equals(a, b);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Purge un cache de chemins quand il atteint le seuil : les
    /// caches statiques de résolution (segments, propriétés,
    /// indexeurs) retenaient chaque chaîne distincte pour la vie
    /// du processus. Purger ne change aucun résultat (un cache
    /// vide se reconstruit), seulement la mémoire.
    /// </summary>
    internal static void PurgerSiPlein<TKey, TValue>(
        ConcurrentDictionary<TKey, TValue> cache, int seuil)
        where TKey : notnull
    {
        if (cache.Count >= seuil) cache.Clear();
    }
}
/// <summary>
/// Helpers SecureString partagés par PasswordBoxCustom et
/// PasswordRevealCustom (v59, lot 3 — alignement sur le
/// PasswordBox de WPF). Logique pure : création (null = vide),
/// égalité sans matérialiser de chaîne (tampons BSTR effacés),
/// copie défensive, préfixe borné. Aucune valeur n'est jamais
/// journalisée ici.
/// </summary>
internal static class SecurePasswordHelper
{
    // Plafond dur de SecureString : AppendChar lève
    // ArgumentOutOfRangeException au-delà (crash SEC-20 sur un
    // mot de passe de 100001 caractères). Le PasswordBox de base
    // lève aussi dans ce cas ; la librairie tronque plutôt que
    // de planter (durcissement : aucune entrée ne doit crasher
    // l'hôte). Les contrôles retiennent la longueur posée pour
    // que la borne de validation regex (100000) voie toujours
    // le dépassement.
    internal const int LongueurMaxSecureString = 65536;

    // Crée un SecureString depuis une chaîne (null = vide),
    // tronquée à LongueurMaxSecureString. La chaîne source reste
    // celle de l'appelant : inévitable à cette frontière,
    // documentée sur Password.
    internal static SecureString CreerSecureString(string? valeur)
    {
        if (string.IsNullOrEmpty(valeur)) return new SecureString();
        int limite = Math.Min(valeur.Length, LongueurMaxSecureString);
        // Construction en une passe (mandat lents 2026-12-05,
        // SEC-20/SEC-36) : AppendChar en boucle re-chiffre le
        // tampon DPAPI entier à chaque caractère sous Windows
        // (O(n²) : ~2 G opérations pour 65 536 caractères — le
        // coût dominant des poses géantes). Le constructeur
        // (char*, longueur) copie et chiffre en une passe :
        // même SecureString résultant, tronqué pareil.
        unsafe
        {
            fixed (char* caracteres = valeur)
            {
                return new SecureString(caracteres, limite);
            }
        }
    }

    // Égalité de deux SecureString sans créer de chaîne : les
    // tampons BSTR sont comparés caractère par caractère puis
    // effacés (ZeroFreeBSTR). Logique pure, extraite en console.
    // Audit 2026-12-05 : comparaison à temps constant à longueur
    // égale (accumulation XOR sans sortie anticipée : l'ancien
    // retour au premier caractère différent fuyait la longueur
    // du préfixe commun par le temps de réponse) et tampons
    // imbriqués (si le second SecureStringToBSTR levait, le
    // premier tampon en clair n'était jamais effacé).
    internal static bool SecureStringsEgaux(SecureString a, SecureString b)
    {
        if (a.Length != b.Length) return false;
        if (a.Length == 0) return true;
        IntPtr tamponA = Marshal.SecureStringToBSTR(a);
        try
        {
            IntPtr tamponB = Marshal.SecureStringToBSTR(b);
            try
            {
                int difference = 0;
                for (int i = 0; i < a.Length; i++)
                    difference |= Marshal.ReadInt16(tamponA, i * 2) ^ Marshal.ReadInt16(tamponB, i * 2);
                return difference == 0;
            }
            finally
            {
                Marshal.ZeroFreeBSTR(tamponB);
            }
        }
        finally
        {
            Marshal.ZeroFreeBSTR(tamponA);
        }
    }

    // Copie défensive : nouveau SecureString, mêmes caractères,
    // tampon intermédiaire effacé. Logique pure, extraite.
    internal static SecureString CopierSecureString(SecureString source)
    {
        // Copie en une passe (mandat lents 2026-12-05) :
        // SecureString.Copy copie le tampon chiffré en O(n),
        // là où la boucle AppendChar re-chiffrait tout à
        // chaque caractère sous Windows (O(n²)). Copy
        // préserve l'état lecture seule : repli boucle si la
        // source est en lecture seule (la copie doit rester
        // modifiable, comme avant).
        if (!source.IsReadOnly()) return source.Copy();
        if (source.Length == 0) return new SecureString();
        IntPtr tampon = Marshal.SecureStringToBSTR(source);
        try
        {
            // Copie RO en une passe (re-vérification
            // 2026-12-06) : le SecurePassword du PasswordBox
            // natif est lecture seule, donc chaque lecture
            // après frappe retombait sur la boucle
            // AppendChar O(n²) — le coût que la passe unique
            // avait retiré des poses. Le constructeur
            // (char*, longueur) copie le BSTR en une passe
            // (source.Length ≤ 65 536 par construction de
            // SecureString) et rend une copie modifiable.
            unsafe
            {
                return new SecureString((char*)tampon, source.Length);
            }
        }
        finally
        {
            Marshal.ZeroFreeBSTR(tampon);
        }
    }

    // Les maxCaracteres premiers caractères en chaîne transitoire
    // (bornée : la validation regex ne matérialise jamais un mot
    // de passe géant). Le tampon BSTR est effacé ; la chaîne
    // retournée, elle, ne peut pas l'être (voir Password).
    internal static string ExtrairePrefixe(SecureString source, int maxCaracteres)
    {
        int nombre = Math.Min(source.Length, Math.Max(0, maxCaracteres));
        if (nombre == 0) return string.Empty;
        IntPtr tampon = Marshal.SecureStringToBSTR(source);
        try
        {
            return Marshal.PtrToStringUni(tampon, nombre) ?? string.Empty;
        }
        finally
        {
            Marshal.ZeroFreeBSTR(tampon);
        }
    }
}
