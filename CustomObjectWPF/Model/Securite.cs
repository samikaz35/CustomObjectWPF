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
    /// <summary>
    /// Normalise les chiffres natifs d'une culture en chiffres
    /// ASCII 0-9 (équipe 3, 2026-12-06) : les parseurs .NET
    /// refusent les chiffres arabo-indiens (٠-٩, ar-EG) et
    /// étendus (۰-۹, fa-IR) alors que l'utilisateur les tape
    /// avec son clavier — le champ affichait le nombre dans sa
    /// culture mais rejetait sa propre frappe au commit
    /// (prouvé en console : double.TryParse("١٢٣٤٫٥", ar-EG)
    /// échoue, idem DateTime/int/TimeSpan). On mappe les
    /// NativeDigits de la culture et les deux blocs arabes
    /// avant analyse ; tout autre caractère passe inchangé.
    /// Chaîne sans chiffre natif : rendue telle quelle (aucune
    /// allocation). Logique pure, extraite en console.
    ///
    /// Séparateurs et signes (triage run 97c6278, CUL-01 —
    /// prouvé en console sous ar-EG) : mapper les seuls
    /// chiffres laissait le parse dépendre de la culture
    /// courante. « -١٢٣٤٫٥ » (moins ASCII) était rejeté
    /// partout (le NegativeSign ar-EG est « ؜- », U+061C +
    /// trait) et le minus final (collage en ordre visuel)
    /// aussi. On mappe donc en plus : ٫ (U+066B, séparateur
    /// décimal arabe/persan) vers le séparateur décimal de
    /// la culture cible — ou vers '.' quand ce séparateur
    /// est ٫ lui-même (ar/fa) : « -1234٫5 » ne se parse
    /// alors ni en ar-EG (NegativeSign « ؜- ») ni en
    /// invariant, alors que « -1234.5 » passe par le repli
    /// invariant présent dans toutes nos chaînes d'analyse
    /// (prouvé en console), ٬ (U+066C, séparateur de milliers)
    /// retiré (il ne porte aucune valeur), − (U+2212, signe
    /// moins persan) vers '-', les marques bidi U+061C/
    /// U+200E/U+200F retirées (le séparateur de date ar-EG
    /// est « ‏/ » : sans retrait, le format exact invariant
    /// échoue), et un '-' final ramené en tête.
    /// </summary>
    internal static string NormaliserChiffresNatifs(string? texte, CultureInfo culture)
    {
        if (string.IsNullOrEmpty(texte)) return texte ?? string.Empty;
        string[] natifs = culture.NumberFormat.NativeDigits;
        bool aNatif = false;
        foreach (char c in texte)
        {
            if ((c >= '\u0660' && c <= '\u0669') || (c >= '\u06F0' && c <= '\u06F9')
                || c is '\u066B' or '\u066C' or '\u061C' or '\u200E' or '\u200F' or '\u2212')
            {
                aNatif = true;
                break;
            }
            for (int d = 0; d < natifs.Length; d++)
            {
                if (natifs[d].Length == 1 && c == natifs[d][0] && c != (char)('0' + d))
                {
                    aNatif = true;
                    break;
                }
            }
            if (aNatif) break;
        }
        if (!aNatif) return texte;
        string separateurDecimal = culture.NumberFormat.NumberDecimalSeparator;
        char decimalCible = separateurDecimal.Length == 1 && separateurDecimal[0] != '\u066B'
            ? separateurDecimal[0]
            : '.';
        var resultat = new System.Text.StringBuilder(texte.Length);
        foreach (char c in texte)
        {
            if (c >= '\u0660' && c <= '\u0669') resultat.Append((char)('0' + (c - '\u0660')));
            else if (c >= '\u06F0' && c <= '\u06F9') resultat.Append((char)('0' + (c - '\u06F0')));
            else if (c == '\u066B') resultat.Append(decimalCible);
            else if (c == '\u2212') resultat.Append('-');
            else if (c is '\u066C' or '\u061C' or '\u200E' or '\u200F') { /* retiré */ }
            else
            {
                char remplace = c;
                for (int d = 0; d < natifs.Length; d++)
                {
                    if (natifs[d].Length == 1 && c == natifs[d][0])
                    {
                        remplace = (char)('0' + d);
                        break;
                    }
                }
                resultat.Append(remplace);
            }
        }
        string normalise = resultat.ToString();
        // Minus final (collage en ordre visuel RTL) : ramené
        // en tête si aucun signe ne précède déjà le nombre.
        string rogne = normalise.Trim();
        if (rogne.Length > 1 && rogne[^1] == '-'
            && (char.IsDigit(rogne[0]) || rogne[0] == decimalCible || rogne[0] == '.'))
            normalise = "-" + rogne[..^1];
        return normalise;
    }

    /// <summary>
    /// Égalité insensible à la casse selon la culture (équipe 3,
    /// 2026-12-06) : parité TextSearch de WPF (CompareInfo de
    /// CurrentCulture, sources WPF TextSearch.cs:311) —
    /// OrdinalIgnoreCase refusait « I » pour « ıspanak » en
    /// tr-TR (prouvé en console). Repli ordinal d'abord
    /// (rapide, cas courant), comparaison culture ensuite.
    /// Logique pure, extraite en console.
    /// </summary>
    internal static bool EgauxCulture(string? a, string? b, CultureInfo culture)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;
        if (a == null || b == null) return false;
        return culture.CompareInfo.Compare(a, b, CompareOptions.IgnoreCase) == 0;
    }

    /// <summary>
    /// Contient insensible à la casse selon la culture (même
    /// parité TextSearch que EgauxCulture) : ordinal d'abord,
    /// CompareInfo.IndexOf ensuite. Logique pure, extraite.
    /// </summary>
    internal static bool ContientCulture(string texte, string filtre, CultureInfo culture)
    {
        if (filtre.Length == 0) return true;
        if (texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return culture.CompareInfo.IndexOf(texte, filtre, CompareOptions.IgnoreCase) >= 0;
    }

    /// <summary>
    /// Commence-par insensible à la casse selon la culture
    /// (même parité TextSearch). Logique pure, extraite.
    /// </summary>
    internal static bool CommenceParCulture(string texte, string prefixe, CultureInfo culture)
    {
        if (prefixe.Length == 0) return true;
        if (texte.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase)) return true;
        return culture.CompareInfo.IsPrefix(texte, prefixe, CompareOptions.IgnoreCase);
    }

    /// <summary>
    /// Pixels d'un DIB depuis son en-tête (équipe 3,
    /// 2026-12-06) : BITMAPINFOHEADER (largeur/hauteur int32
    /// aux octets 4/8, hauteur négative = top-down) ou
    /// BITMAPCOREHEADER (uint16 aux octets 4/6), sans
    /// décodage. Arithmétique long : l'ancien Math.Abs(int)
    /// levait OverflowException sur une hauteur int.MinValue
    /// hostile (absorbée par les catch des appelants, mais
    /// une sonde ne doit pas dépendre de son appelant pour
    /// ne pas lever). -1 = en-tête illisible ou dégénéré.
    /// Logique pure, extraite en console.
    /// </summary>
    internal static long DimensionsDibPx(byte[] octets)
    {
        if (octets.Length < 12) return -1;
        long tailleEntete = (long)octets[0] | ((long)octets[1] << 8)
            | ((long)octets[2] << 16) | ((long)octets[3] << 24);
        long largeur, hauteur;
        if (tailleEntete >= 40)
        {
            largeur = (int)((long)octets[4] | ((long)octets[5] << 8)
                | ((long)octets[6] << 16) | ((long)octets[7] << 24));
            hauteur = (int)((long)octets[8] | ((long)octets[9] << 8)
                | ((long)octets[10] << 16) | ((long)octets[11] << 24));
            if (hauteur < 0) hauteur = -hauteur;
        }
        else if (tailleEntete == 12)
        {
            largeur = octets[4] | (octets[5] << 8);
            hauteur = octets[6] | (octets[7] << 8);
        }
        else return -1;
        return largeur > 0 && hauteur > 0 ? largeur * hauteur : -1;
    }

    /// <summary>
    /// Écart popup capturé en DIP depuis un écart en pixels
    /// physiques (équipe 3, 2026-12-06) : l'écart capturé en
    /// pixels physiques devenait faux après un changement
    /// d'échelle DPI (fenêtre déplacée vers un écran à DPI
    /// différent, popup ouverte) — la correction ramenait le
    /// popup à l'ancien écart physique, décalé de la
    /// différence d'échelle. En DIP, l'attendu se recalcule
    /// à l'échelle courante. Échelle non finie ou &lt;= 0 :
    /// repli 1 (même garde que CorrigerPosition). Logique
    /// pure, extraite en console.
    /// </summary>
    internal static double EcartDip(double ecartPx, double echelle)
        => ecartPx / (double.IsFinite(echelle) && echelle > 0 ? echelle : 1.0);

    /// <summary>
    /// Coordonnée attendue (pixels physiques) d'un popup :
    /// position du propriétaire + écart DIP converti à
    /// l'échelle courante (voir EcartDip). Logique pure,
    /// extraite en console.
    /// </summary>
    internal static double AttenduPopupPx(double positionPx, double ecartDip, double echelle)
        => positionPx + ecartDip * (double.IsFinite(echelle) && echelle > 0 ? echelle : 1.0);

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
    /// Plafond des tailles de layout issues des DP de taille
    /// (re-vérification cycle de vie/hostiles 2026-12-06) :
    /// 100 000 DIP. Les coercitions de taille bornaient le bas
    /// (Math.Max(0, v)) mais pas le haut : une taille finie
    /// extrême (double.MaxValue) additionnée à un voisin ou à
    /// une marge donne +Infini au layout, que UIElement.Measure
    /// rejette (InvalidOperationException, UIElement.cs:671 —
    /// même famille que MargeFinie). 100 000 DIP (~26 m) est
    /// très loin au-delà de tout élément légitime, et la somme
    /// de quelques tailles plafonnées reste finie.
    /// </summary>
    internal const double TailleLayoutMax = 100000.0;

    /// <summary>
    /// Taille de layout sûre : finie bornée à [0, TailleLayoutMax],
    /// non finie (NaN, infinis) -> le défaut du contrôle. Même
    /// forme que les coercitions existantes (Math.Max(0, v) ou
    /// défaut), plafond haut en plus.
    /// </summary>
    internal static double TailleLayout(double valeur, double defaut)
    {
        return double.IsFinite(valeur) ? Math.Clamp(valeur, 0.0, TailleLayoutMax) : defaut;
    }

    /// <summary>
    /// Plafond de texte d'un collage/dépôt dans un champ plain
    /// (caractères) : même borne que PastePolicy.MaxTextChars du
    /// RichTextBox (10 M). Au-delà, le collage est refusé en
    /// entier (CollageTextePlain) : le TextBox natif acceptait
    /// un texte géant et son layout gelait le thread UI.
    /// </summary>
    internal const int MaxCaracteresCollage = 10_000_000;

    /// <summary>
    /// Coins sûrs (re-vérification cycle de vie/hostiles
    /// 2026-12-06) : chaque rayon non fini ou négatif -> 0,
    /// fini borné à TailleLayoutMax. Même politique que les
    /// RayonSur locaux des contrôles déjà coercés (RA5.8) :
    /// un CornerRadius NaN posé en code traversait les DP
    /// non coercées jusqu'aux géométries (ProgressBar :
    /// RadiusX NaN) ou restait en valeur effective hostile.
    /// </summary>
    internal static CornerRadius CoinsSurs(CornerRadius coins)
    {
        return new CornerRadius(
            RayonSur(coins.TopLeft), RayonSur(coins.TopRight),
            RayonSur(coins.BottomRight), RayonSur(coins.BottomLeft));
    }

    private static double RayonSur(double rayon)
        => double.IsFinite(rayon) ? Math.Clamp(rayon, 0.0, TailleLayoutMax) : 0.0;

    /// <summary>
    /// Épaisseur de bordure sûre : chaque côté non fini ou
    /// négatif -> 0, fini borné à 10000 (même borne que
    /// BadgeHelper.CoteBordureSur : une bordure légitime fait
    /// quelques px ; 1e308 additionné des deux côtés donne
    /// +Infini au layout, que Measure rejette).
    /// </summary>
    internal static Thickness EpaisseurBordureSure(Thickness epaisseur)
    {
        return new Thickness(
            CoteBordureSur(epaisseur.Left), CoteBordureSur(epaisseur.Top),
            CoteBordureSur(epaisseur.Right), CoteBordureSur(epaisseur.Bottom));
    }

    private static double CoteBordureSur(double cote)
        => double.IsFinite(cote) ? Math.Clamp(cote, 0.0, 10000.0) : 0.0;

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
/// Garde de collage/dépôt des champs texte plain (re-vérification
/// cycle de vie/hostiles 2026-12-06) : un collage ou un dépôt
/// (le TextEditor lève Pasting pour les deux, IsDragDrop pour le
/// dépôt) dont le texte dépasse BornesSecurite.MaxCaracteresCollage
/// est refusé en entier. Avant, seuls les champs descendants du
/// RichTextBox avaient cette garde (CollagePlainRefuse) : un
/// texte géant collé dans TextBoxCustom / SearchBoxCustom /
/// AutoCompleteBoxCustom / le champ d'édition du ComboBox partait
/// en layout complet et gelait le thread UI. La troncature native
/// à MaxLength reste inchangée sous le plafond (parité TextBox) :
/// seule la borne globale refuse. Lecture du presse-papiers
/// gardée comme RichTextBoxCustom.LireTexteBrut : un IDataObject
/// hostile (autre processus, glisser-déposer) qui lève vaut
/// refus, jamais un crash du champ.
/// </summary>
/// <summary>
/// Raison d'un refus de collage/dépôt (événement PasteRefused des
/// champs de saisie) : le collage a été refusé EN ENTIER par un
/// plafond de la librairie — rien n'a été inséré, le champ est
/// inchangé.
/// </summary>
public enum PasteRefusedReason
{
    /// <summary>
    /// Le texte résultant dépasserait la capacité du champ
    /// (MaxLength, sélection remplacée déduite) : refusé en entier
    /// plutôt que tronqué en silence.
    /// </summary>
    FieldCapacity,

    /// <summary>
    /// Le contenu dépasse un plafond de taille de la librairie
    /// (plafond global de texte, ou plafond du format collé).
    /// </summary>
    GlobalLimit,

    /// <summary>
    /// Le format collé n'est pas accepté (XAML bloqué par
    /// AllowXamlPaste, RTF dangereux ou illisible, contenu
    /// illisible) et aucun format sûr ne reste à insérer.
    /// </summary>
    FormatRefused
}

/// <summary>
/// Arguments de l'événement PasteRefused (nouveau v59) : un
/// collage ou un dépôt (glisser-déposer) vient d'être refusé en
/// entier par un plafond de la librairie. Événement de geste :
/// non retenu pendant un scope SilentUpdate.
/// </summary>
public class PasteRefusedEventArgs : RoutedEventArgs
{
    /// <summary>Crée les arguments du refus.</summary>
    public PasteRefusedEventArgs(RoutedEvent routedEvent, PasteRefusedReason reason,
        long attemptedLength, long capacity, bool isDragDrop)
        : base(routedEvent)
    {
        Reason = reason;
        AttemptedLength = attemptedLength;
        Capacity = capacity;
        IsDragDrop = isDragDrop;
    }

    /// <summary>Pourquoi le collage a été refusé.</summary>
    public PasteRefusedReason Reason { get; }

    /// <summary>
    /// Taille tentée : pour FieldCapacity, la longueur résultante
    /// qu'aurait eue le champ (retours de ligne retirés si le
    /// champ est mono-ligne, comme le natif) ; pour GlobalLimit
    /// et FormatRefused, la taille du contenu refusé (caractères,
    /// ou pixels pour une image). -1 quand la taille est inconnue
    /// (contenu illisible).
    /// </summary>
    public long AttemptedLength { get; }

    /// <summary>
    /// Capacité ou plafond dépassé (MaxLength du champ, plafond
    /// global ou plafond du format). -1 quand aucun plafond
    /// chiffré ne s'applique (format bloqué par politique).
    /// </summary>
    public long Capacity { get; }

    /// <summary>Vrai si le refus vient d'un dépôt (glisser-déposer), faux pour un collage.</summary>
    public bool IsDragDrop { get; }

    /// <summary>
    /// Appelle le handler typé directement (jamais DynamicInvoke :
    /// une exception du handler reste l'exception d'origine, pas
    /// emballée en TargetInvocationException — leçon VAL-13).
    /// </summary>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is PasteRefusedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>Handler de l'événement PasteRefused.</summary>
public delegate void PasteRefusedEventHandler(object sender, PasteRefusedEventArgs e);

/// <summary>
/// Détail interne d'un refus de collage (raison + tailles),
/// partagé entre CollageTextePlain et les surfaces du
/// RichTextBox.
/// </summary>
internal readonly struct RefusCollage
{
    internal RefusCollage(PasteRefusedReason reason, long attemptedLength, long capacity)
    {
        Reason = reason;
        AttemptedLength = attemptedLength;
        Capacity = capacity;
    }

    internal PasteRefusedReason Reason { get; }
    internal long AttemptedLength { get; }
    internal long Capacity { get; }
}

internal static class CollageTextePlain
{
    // Cible de l'événement PasteRefused par champ gardé : le
    // handler Pasting reçoit le champ interne, mais l'événement
    // doit partir du contrôle propriétaire (le SearchBox, le
    // ComboBox…) avec SON RoutedEvent. Table faible : un champ
    // détaché sans Retirer ne retient rien.
    private sealed class CibleRefus
    {
        internal CibleRefus(UIElement proprietaire, RoutedEvent evenement)
        {
            Proprietaire = proprietaire;
            Evenement = evenement;
        }

        internal UIElement Proprietaire { get; }
        internal RoutedEvent Evenement { get; }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Controls.TextBox, CibleRefus> CiblesRefus =
        new System.Runtime.CompilerServices.ConditionalWeakTable<Controls.TextBox, CibleRefus>();

    /// <summary>
    /// Branche la garde sur un champ (une fois, à sa création).
    /// Un refus lève l'événement PasteRefused du propriétaire.
    /// </summary>
    internal static void Garder(Controls.TextBox champ, UIElement proprietaire, RoutedEvent evenementRefus)
    {
        // Retrait avant ajout (re-vérification adverse
        // 2026-12-06) : Garder deux fois le même champ (template
        // réappliqué sur la même instance) empilait le handler —
        // Champ_Pasting tournait deux fois et PasteRefused
        // partait en double pour une seule tentative.
        DataObject.RemovePastingHandler(champ, Champ_Pasting);
        DataObject.AddPastingHandler(champ, Champ_Pasting);
        ProtegerDepot(champ);
        CiblesRefus.Remove(champ);
        CiblesRefus.Add(champ, new CibleRefus(proprietaire, evenementRefus));
    }

    /// <summary>
    /// Branche la seule garde de dépôt hostile sur un champ
    /// (équipe 3, 2026-12-06) : les champs sans événement
    /// PasteRefused (Numeric, Date, Time, FilePicker,
    /// ColorPicker, TagBox) reçoivent la sonde PreviewDrop
    /// sans la garde de collage. Idempotent par champ :
    /// RemoveHandler avant AddHandler (RA6.3).
    /// </summary>
    internal static void ProtegerDepot(Controls.TextBox champ)
    {
        champ.RemoveHandler(DragDrop.PreviewDropEvent,
            new DragEventHandler(Champ_PreviewDrop));
        champ.AddHandler(DragDrop.PreviewDropEvent,
            new DragEventHandler(Champ_PreviewDrop));
    }

    /// <summary>Retire la garde (détachement d'une partie de template, RA6.3).</summary>
    internal static void Retirer(Controls.TextBox champ)
    {
        DataObject.RemovePastingHandler(champ, Champ_Pasting);
        champ.RemoveHandler(DragDrop.PreviewDropEvent,
            new DragEventHandler(Champ_PreviewDrop));
        CiblesRefus.Remove(champ);
    }

    /// <summary>
    /// Lève l'événement PasteRefused sur le contrôle propriétaire
    /// du champ gardé. Points d'appel : gestes de collage/dépôt
    /// seulement, jamais pendant Measure/layout.
    /// </summary>
    internal static void LeverRefus(Controls.TextBox champ, RefusCollage refus, bool isDragDrop)
    {
        if (!CiblesRefus.TryGetValue(champ, out CibleRefus? cible)) return;
        try
        {
            cible.Proprietaire.RaiseEvent(new PasteRefusedEventArgs(
                cible.Evenement, refus.Reason, refus.AttemptedLength, refus.Capacity, isDragDrop));
        }
        catch (Exception ex)
        {
            // Un handler consommateur qui lève ne doit pas casser
            // le geste de collage en cours (re-vérification
            // adverse 2026-12-06) : le refus est déjà appliqué
            // (CancelCommand posé avant la levée sur tous les
            // chemins), l'exception du handler est tracée, pas
            // propagée dans la pile du TextEditor.
            Trace.TraceWarning(
                "CollageTextePlain : handler PasteRefused en exception ({0} : {1}) — refus déjà appliqué, geste terminé proprement.",
                ex.GetType().Name, ex.Message);
        }
    }

    private static void Champ_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        // Déjà annulé en amont (handler de classe consommateur,
        // ou garde d'un ancêtre) : ne pas re-refuser —
        // PasteRefused doit partir exactement une fois par
        // tentative (re-vérification adverse 2026-12-06, même
        // garde que DescendantTexte_Pasting du RichTextBox).
        if (e.CommandCancelled) return;
        string? texte = LireTexteBrut(e.DataObject);
        if (texte == null || texte.Length > BornesSecurite.MaxCaracteresCollage)
        {
            Trace.TraceWarning(
                "CollageTextePlain : collage refusé ({0} caractères > plafond global {1}).",
                texte?.Length ?? -1, BornesSecurite.MaxCaracteresCollage);
            e.CancelCommand();
            if (sender is Controls.TextBox champ)
            {
                LeverRefus(champ,
                    texte == null
                        ? new RefusCollage(PasteRefusedReason.FormatRefused, -1, -1)
                        : new RefusCollage(PasteRefusedReason.GlobalLimit, texte.Length, BornesSecurite.MaxCaracteresCollage),
                    e.IsDragDrop);
            }
        }
    }

    // Sonde de dépôt hostile (équipe 3, 2026-12-06) : le
    // Drop natif du TextEditor appelle GetPasteApplyFormat,
    // qui lit GetDataPresent SANS garde avant de lever
    // Pasting (sources WPF TextEditorCopyPaste.cs:185/232) —
    // un IDataObject hostile (source de glisser du
    // consommateur dont GetDataPresent/GetData lève)
    // plantait l'hôte avant que notre garde Pasting puisse
    // refuser. PreviewDrop (tunnel) passe avant le Drop
    // natif : on sonde les lectures que le natif fera ;
    // si elles lèvent, dépôt refusé proprement (curseur
    // interdit, PasteRefused si le champ est gardé). Si la
    // sonde passe, on ne touche à rien : le dépôt natif et
    // la garde Pasting appliquent leurs plafonds comme
    // avant. Le DragOver natif, lui, ne lit aucune donnée
    // (TextEditorDragDrop.AllowDragDrop, sources WPF) : pas
    // de sonde au survol.
    private static void Champ_PreviewDrop(object sender, DragEventArgs e)
    {
        if (e.Data == null) return;
        try
        {
            bool unicode = e.Data.GetDataPresent(DataFormats.UnicodeText);
            bool texte = e.Data.GetDataPresent(DataFormats.Text);
            if (unicode) _ = e.Data.GetData(DataFormats.UnicodeText);
            else if (texte) _ = e.Data.GetData(DataFormats.Text);
        }
        catch (Exception)
        {
            Trace.TraceWarning(
                "CollageTextePlain : dépôt refusé, l'objet de données a levé pendant la sonde.");
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            if (sender is Controls.TextBox champ)
                LeverRefus(champ,
                    new RefusCollage(PasteRefusedReason.FormatRefused, -1, -1),
                    isDragDrop: true);
        }
    }

    // Refus complet des surfaces plain du RichTextBox
    // (SEC-25) : plafond global + capacité MaxLength
    // refusée en entier. Les champs plain autonomes
    // (TextBoxCustom et famille) gardent la troncature
    // native sous le plafond global (parité TextBox,
    // voir Garder) ; les surfaces du RichTextBox
    // refusent en entier (contrat SEC-25 du run
    // 0f2d321). Refus tracé : sans trace, le
    // consommateur ne distingue pas « refusé par
    // plafond » de « presse-papiers vide ».
    internal static bool Refuse(
        Controls.TextBox champ, string? texte, bool remplaceSelection,
        out RefusCollage refus)
    {
        refus = default;
        if (texte == null)
        {
            refus = new RefusCollage(PasteRefusedReason.FormatRefused, -1, -1);
            return true;
        }
        if (texte.Length > BornesSecurite.MaxCaracteresCollage)
        {
            Trace.TraceWarning(
                "CollageTextePlain : collage refusé, {0} caractères > plafond global {1}.",
                texte.Length, BornesSecurite.MaxCaracteresCollage);
            refus = new RefusCollage(PasteRefusedReason.GlobalLimit, texte.Length, BornesSecurite.MaxCaracteresCollage);
            return true;
        }
        int max = champ.MaxLength;
        if (max <= 0) return false;
        // Filtrage natif avant mesure (re-vérification
        // 2026-12-06) : un champ mono-ligne retire les
        // retours de ligne avant d'appliquer MaxLength —
        // mesurer le texte brut refusait « ab\r\ncd »
        // (6) dans un champ de capacité 4 alors que le
        // natif insère « abcd ».
        long longueurEfficace = texte.Length;
        if (!champ.AcceptsReturn)
        {
            longueurEfficace = 0;
            foreach (char c in texte)
                if (c != '\r' && c != '\n') longueurEfficace++;
        }
        long resultat = (long)champ.Text.Length + longueurEfficace
            - (remplaceSelection ? champ.SelectionLength : 0);
        if (resultat > max)
        {
            Trace.TraceWarning(
                "CollageTextePlain : collage refusé, résultat {0} caractères > MaxLength {1} (refus entier, pas de troncature).",
                resultat, max);
            refus = new RefusCollage(PasteRefusedReason.FieldCapacity, resultat, max);
            return true;
        }
        return false;
    }

    // Déplacement interne (re-vérification 2026-12-06) :
    // glisser la sélection du champ dans le même champ
    // déduit la sélection source (longueur nette
    // inchangée) — sans déduction, un déplacement que
    // le natif accepte était refusé dès que texte +
    // sélection dépassait MaxLength. Signature : texte
    // déposé == sélection courante et Move permis. Un
    // dépôt externe au texte identique par coïncidence
    // déduit à tort : le natif tronquerait alors
    // l'insertion à MaxLength au lieu du refus — écart
    // borné à cette coïncidence.
    internal static bool EstDeplacementInterne(
        Controls.TextBox champ, DragEventArgs e, string? texte)
        => texte != null
            && champ.SelectionLength > 0
            && string.Equals(texte, champ.SelectedText, StringComparison.Ordinal)
            && (e.AllowedEffects & DragDropEffects.Move) != 0;

    private static string? LireTexteBrut(IDataObject? source)
    {
        if (source == null) return null;
        try
        {
            if (source.GetDataPresent(DataFormats.UnicodeText)
                && source.GetData(DataFormats.UnicodeText) is string unicode)
            {
                return unicode;
            }
            if (source.GetDataPresent(DataFormats.Text)
                && source.GetData(DataFormats.Text) is string texte)
            {
                return texte;
            }
        }
        catch (Exception)
        {
            return null;
        }
        return null;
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
