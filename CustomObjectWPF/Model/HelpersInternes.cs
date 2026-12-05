// CustomObjectWPF — HelpersInternes — helpers internes partagés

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
using System.Windows.Automation.Provider;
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
/// Filtrage des suggestions partagé (nouveau v59, Lot 4C) : le
/// mécanisme commun d'AutoCompleteBoxCustom et de SearchBoxCustom
/// (RA5.8 : un seul mécanisme, pas deux copies). Avant, chaque
/// frappe re-matérialisait toute la source et recalculait le texte
/// affiché de chaque élément (réflexion + ToString) : une source
/// de 100 000 éléments gelait l'interface à chaque touche
/// (balayage sécurité v59, §2.8). Maintenant :
/// - la source est matérialisée UNE fois, puis cachée ; le cache
///   est invalidé quand la source change (DefinirSource, appelé
///   par le callback d'ItemsSource) et à chaque CollectionChanged
///   si la source est observable (INotifyCollectionChanged) —
///   une source non observable est donc matérialisée une fois
///   par pose, comme avant pour elle. Un énumérateur qui lève
///   donne une source vide (comportement établi, W6) ;
/// - le texte affiché de chaque élément est calculé une fois
///   (par le GetDisplayText/GetSuggestionText du contrôle, passé
///   en délégué) et caché par référence d'élément ; le cache est
///   invalidé avec la matérialisation et sur changement de
///   DisplayMemberPath (InvaliderTextes). Conséquence assumée et
///   signalée (v59) : le texte d'un élément muté sans changement
///   de collection n'est reflété qu'à la prochaine invalidation,
///   pas à la frappe suivante ;
/// - le filtrage est incrémental : si le nouveau filtre prolonge
///   l'ancien (StartsWith, insensible à la casse), les
///   correspondances du nouveau sont un sous-ensemble de celles
///   de l'ancien (vrai pour Contains comme pour StartsWith : un
///   texte qui contient/commence par le nouveau filtre
///   contient/commence par son préfixe), donc on refiltre la
///   liste des candidats précédents — TOUTES les correspondances
///   avant plafond, pas la liste affichée tronquée, sinon un
///   élément au-delà du plafond qui deviendrait le seul match
///   serait perdu. Sinon (retour arrière, mode changé, cache
///   invalidé) : balayage complet du cache. L'équivalence
///   incrémental == balayage complet est prouvée par fuzz en
///   console (TestsAutoComplete) ;
/// - plafond effectif : MaxSuggestions > 0 est respecté tel
///   quel ; MaxSuggestions &lt;= 0 (0 = « pas de limite » avant)
///   donne PlafondDefaut (1000) au lieu d'illimité — changement
///   de comportement signalé (v59) : au-delà de 1000 suggestions
///   affichées, la liste ne montrait de toute façon que les
///   premières lignes défilantes, mais elle payait la
///   construction de toutes les lignes. Le balayage des
///   candidats reste complet (il le faut pour l'incrémental) ;
///   c'est la liste AFFICHÉE qui s'arrête au plafond, et le
///   balayage ne coûte plus que des comparaisons de chaînes
///   cachées, sans réflexion ni énumération de la source.
/// Pas de debounce temporel : les caches + l'incrémental
/// suppriment le gel sans changer le timing visible des
/// suggestions (elles restent synchrones à la frappe).
/// </summary>
internal sealed class SuggestionFilterHelper
{
    /// <summary>
    /// Plafond effectif de suggestions affichées quand
    /// MaxSuggestions vaut 0 ou moins (avant : illimité).
    /// Cohérent avec les plafonds du Lot 2 (propriété intacte,
    /// borne effective).
    /// </summary>
    internal const int PlafondDefaut = 1000;

    private System.Collections.IEnumerable? _source;
    private System.Collections.Specialized.INotifyCollectionChanged? _observable;
    // Matérialisation cachée (null = à (re)faire).
    private List<object?>? _items;
    // Textes affichés cachés, par référence d'élément (null =
    // à (re)faire ; rempli paresseusement pendant les balayages).
    private Dictionary<object, string>? _textes;
    // Toutes les correspondances du dernier filtre, avant
    // plafond, dans l'ordre de la source (null = aucun filtrage
    // réutilisable).
    private List<object>? _candidats;
    private string? _dernierFiltre;
    private AutoCompleteFilterMode _dernierMode;

    /// <summary>
    /// Levée quand la source observable change : le contrôle
    /// refiltre (les caches sont déjà invalidés).
    /// </summary>
    internal event Action? SourceChangee;

    /// <summary>
    /// Pose la source (callback d'ItemsSource) : désabonne
    /// l'ancienne collection observable, abonne la nouvelle,
    /// invalide les caches.
    /// </summary>
    internal void DefinirSource(System.Collections.IEnumerable? source)
    {
        if (_observable != null) _observable.CollectionChanged -= Source_CollectionChanged;
        _source = source;
        _observable = source as System.Collections.Specialized.INotifyCollectionChanged;
        if (_observable != null) _observable.CollectionChanged += Source_CollectionChanged;
        InvaliderTout();
    }

    private void Source_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        InvaliderTout();
        SourceChangee?.Invoke();
    }

    /// <summary>
    /// Invalide les textes cachés et les candidats (changement de
    /// DisplayMemberPath) : la matérialisation, elle, reste
    /// valable (mêmes éléments, autres textes).
    /// </summary>
    internal void InvaliderTextes()
    {
        _textes = null;
        _candidats = null;
        _dernierFiltre = null;
    }

    private void InvaliderTout()
    {
        _items = null;
        InvaliderTextes();
    }

    /// <summary>Limite affichée effective : MaxSuggestions si positif, sinon PlafondDefaut.</summary>
    internal static int LimiteEffective(int maxSuggestions)
        => maxSuggestions > 0 ? maxSuggestions : PlafondDefaut;

    /// <summary>
    /// Le texte correspond-il au filtre ? (Contains/StartsWith,
    /// OrdinalIgnoreCase ; filtre vide = tout passe.) Même
    /// comparaison que les anciens MatchesFilter /
    /// MatchesSuggestionFilter des deux contrôles, factorisée ici.
    /// </summary>
    internal static bool Correspond(string texte, string filtre, AutoCompleteFilterMode mode)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        return mode == AutoCompleteFilterMode.StartsWith
            ? texte.StartsWith(filtre, StringComparison.OrdinalIgnoreCase)
            : texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Le nouveau filtre prolonge-t-il l'ancien ? (Préfixe
    /// insensible à la casse : « po » prolonge « P » — les
    /// correspondances restent un sous-ensemble, la comparaison
    /// des textes étant elle aussi insensible à la casse.)
    /// </summary>
    internal static bool EstProlongement(string nouveau, string? ancien)
        => ancien != null && nouveau.StartsWith(ancien, StringComparison.OrdinalIgnoreCase);

    // Matérialise la source sans planter (v58, W6/RA5.8 ; déplacé
    // des deux contrôles vers ce helper au Lot 4C) : un
    // énumérateur qui lève donne une source vide (aucune
    // suggestion) au lieu de planter la frappe qui a déclenché
    // le filtrage.
    internal static List<object?> MaterialiserSourceSure(System.Collections.IEnumerable? source)
    {
        List<object?> items = new();
        if (source == null) return items;
        try
        {
            foreach (object? item in source) items.Add(item);
        }
        catch
        {
            return new List<object?>();
        }
        return items;
    }

    /// <summary>
    /// Suggestions affichées pour ce filtre : les premières
    /// correspondances (ordre de la source, éléments null
    /// ignorés), jusqu'à la limite effective. texteDe calcule le
    /// texte affiché d'un élément (GetDisplayText du contrôle) ;
    /// il n'est appelé qu'une fois par élément et par
    /// invalidation, jamais pour un filtre vide.
    /// </summary>
    internal List<object> Filtrer(string? filtre, AutoCompleteFilterMode mode, int maxSuggestions, Func<object?, string> texteDe)
    {
        string f = filtre ?? string.Empty;
        _items ??= MaterialiserSourceSure(_source);
        _textes ??= new Dictionary<object, string>(ReferenceEqualityComparer.Instance);

        List<object> candidats;
        if (_candidats != null && _dernierMode == mode && EstProlongement(f, _dernierFiltre))
        {
            // Incrémental : refiltrer les candidats précédents
            // (toutes les correspondances avant plafond).
            candidats = new List<object>(_candidats.Count);
            foreach (object item in _candidats)
            {
                if (f.Length == 0 || Correspond(TexteDe(item, texteDe), f, mode)) candidats.Add(item);
            }
        }
        else
        {
            candidats = new List<object>();
            foreach (object? item in _items)
            {
                if (item == null) continue;
                if (f.Length == 0 || Correspond(TexteDe(item, texteDe), f, mode)) candidats.Add(item);
            }
        }

        _candidats = candidats;
        _dernierFiltre = f;
        _dernierMode = mode;

        int limite = LimiteEffective(maxSuggestions);
        return candidats.Count <= limite ? new List<object>(candidats) : candidats.GetRange(0, limite);
    }

    private string TexteDe(object item, Func<object?, string> texteDe)
    {
        if (_textes!.TryGetValue(item, out string? texte)) return texte;
        texte = texteDe(item) ?? string.Empty;
        _textes[item] = texte;
        return texte;
    }
}
/// <summary>
/// Teinte d'icônes partagée (v59, lot 2C — sécurité) : recolore les
/// pixels opaques d'un bitmap avec une couleur unie, alpha conservé.
/// Remplace les copies identiques qui vivaient dans ButtonCustom,
/// TextBoxCustom, PasswordRevealCustom et SearchBoxCustom (les
/// quatre sites délèguent ici ; helper créé au lot 2C puis replié
/// dans Common.cs à l'intégration du lot 2).
///
/// Durcissement (rapport sécurité lot 1, §2.8) : l'ancien code
/// calculait « int stride = width * 4; new byte[height * stride] »
/// sans garde — un bitmap géant (bombe de décompression : un PNG de
/// quelques Ko peut annoncer 50 000 × 50 000) débordait
/// l'arithmétique int ou allouait des gigaoctets dans un simple
/// rafraîchissement d'icône (changement de propriété, survol). Ici :
/// garde de dimensions avant toute allocation (au-delà de
/// PixelsMax, la source est retournée non teintée), arithmétique
/// long/checked, échec quelconque = source non teintée (un
/// rafraîchissement visuel ne doit jamais planter), et cache borné
/// des teintes déjà calculées (survols et bascules d'état ne
/// re-teintent plus). Pour les images normales, les pixels produits
/// sont identiques à l'ancien code (même conversion Bgra32, même
/// boucle, mêmes DPI).
/// </summary>
internal static class IconTintHelper
{
    /// <summary>
    /// Plafond de pixels teintés (v59, lot 2C) : 4 000 000 de
    /// pixels (environ 4 Mpx, 16 Mio en Bgra32). Très au-dessus de
    /// toute icône réelle (les icônes intégrées font quelques
    /// dizaines de pixels, une icône haute résolution reste sous
    /// 1 Mpx) ; au-delà, l'image est affichée non teintée plutôt
    /// que d'allouer un tampon géant. Changement de comportement
    /// documenté : une image de plus de 4 Mpx n'est plus teintée.
    /// </summary>
    internal const long PixelsMax = 4_000_000;

    // Nombre de couleurs gardées par source dans le cache : un
    // survol alterne 2 couleurs, une sélection 2 ou 3 ; 8 couvre
    // les usages réels. Au-delà, le cache de la source est purgé
    // (repart à zéro) plutôt que de grandir sans borne si une app
    // cycle les couleurs sur la même icône.
    private const int CouleursMaxParSource = 8;

    private sealed class EntreeCache
    {
        public readonly Dictionary<Color, Media.Imaging.BitmapSource> Teintes = new();
        public bool? Monochrome;
    }

    // Cache (source -> teintes par couleur + verdict monochrome).
    // ConditionalWeakTable : l'entrée meurt avec la source, donc
    // aucune fuite même si l'app crée des icônes en boucle. Seules
    // les sources gelées sont cachées : une source mutable
    // (WriteableBitmap) peut changer de pixels entre deux appels et
    // la teinte cachée serait périmée — elle est re-teintée à
    // chaque appel (gardes quand même appliquées). Le verrou ne
    // protège que le dictionnaire (les appels viennent du thread
    // UI en pratique, le cache reste correct hors UI).
    private static readonly ConditionalWeakTable<Media.Imaging.BitmapSource, EntreeCache> Cache = new();
    private static readonly object VerrouCache = new();

    /// <summary>
    /// Garde de dimensions (fonction pure, testée en console) :
    /// vrai si un bitmap de ces dimensions peut être teinté sans
    /// risque — dimensions strictement positives et produit sous
    /// PixelsMax. Le produit est calculé en long : 50 000 × 50 000
    /// ne déborde pas (en int, il déborderait).
    /// </summary>
    internal static bool DimensionsAcceptables(int largeur, int hauteur)
    {
        if (largeur <= 0 || hauteur <= 0) return false;
        return (long)largeur * hauteur <= PixelsMax;
    }

    /// <summary>
    /// Teinte les pixels Bgra32 en place (fonction pure, testée en
    /// console) : chaque pixel dont l'alpha est supérieur à 0 prend
    /// la couleur (B, G, R), l'alpha est conservé ; les pixels
    /// transparents sont inchangés. C'est exactement la boucle des
    /// anciens sites de teinte (la garde n + 3 ne change rien pour
    /// un tampon réel, dont la longueur est un multiple de 4).
    /// </summary>
    internal static void TeinterPixels(byte[] pixels, byte bleu, byte vert, byte rouge)
    {
        for (int n = 0; n + 3 < pixels.Length; n += 4)
        {
            if (pixels[n + 3] > 0)
            {
                pixels[n] = bleu;
                pixels[n + 1] = vert;
                pixels[n + 2] = rouge;
            }
        }
    }

    /// <summary>
    /// Vrai si tous les pixels opaques du tampon Bgra32 ont la même
    /// couleur RVB (fonction pure, testée en console). Les pixels
    /// transparents sont ignorés ; un tampon entièrement transparent
    /// est « monochrome » (le teinter ne change rien de visible) —
    /// même verdict que l'ancien scan de ButtonCustom.
    /// </summary>
    internal static bool EstMonochromePixels(byte[] pixels)
    {
        byte? r0 = null, g0 = null, b0 = null;
        for (int n = 0; n + 3 < pixels.Length; n += 4)
        {
            if (pixels[n + 3] == 0) continue;
            if (r0 == null)
            {
                b0 = pixels[n]; g0 = pixels[n + 1]; r0 = pixels[n + 2];
            }
            else if (pixels[n] != b0 || pixels[n + 1] != g0 || pixels[n + 2] != r0)
            {
                return false;
            }
        }
        return true;
    }

    // Lit les pixels Bgra32 d'un bitmap, gardes appliquées : null
    // si les dimensions dépassent le plafond (vérifiées sur la
    // source avant la conversion, puis sur le converti par
    // prudence). Le tampon fait exactement hauteur * (largeur * 4)
    // octets, sans débordement possible : plafond vérifié en long
    // avant, stride et taille en checked ensuite.
    private static byte[]? LirePixels(
        Media.Imaging.BitmapSource bitmap,
        out int largeur, out int hauteur, out int stride,
        out double dpiX, out double dpiY)
    {
        largeur = 0; hauteur = 0; stride = 0; dpiX = 96; dpiY = 96;
        if (!DimensionsAcceptables(bitmap.PixelWidth, bitmap.PixelHeight)) return null;
        Media.Imaging.FormatConvertedBitmap converted =
            new(bitmap, Media.PixelFormats.Bgra32, null, 0);
        largeur = converted.PixelWidth;
        hauteur = converted.PixelHeight;
        if (!DimensionsAcceptables(largeur, hauteur)) return null;
        stride = checked(largeur * 4);
        int octets = checked(hauteur * stride);
        byte[] pixels = new byte[octets];
        converted.CopyPixels(pixels, stride, 0);
        dpiX = converted.DpiX;
        dpiY = converted.DpiY;
        return pixels;
    }

    /// <summary>
    /// Teinte une image avec une couleur unie. Source non bitmap ou
    /// trop grande (voir PixelsMax) : retournée telle quelle. Tout
    /// échec de conversion ou de lecture : source telle quelle.
    /// Le résultat est gelé et, pour une source gelée, mis en cache
    /// par (source, couleur).
    /// </summary>
    internal static ImageSource Teinter(ImageSource source, Color couleur)
    {
        if (source is not Media.Imaging.BitmapSource bitmap) return source;

        try
        {
            // Garde avant tout le reste (même la lecture des
            // dimensions d'une source exotique est sous try : un
            // échec quelconque retombe sur la source non teintée).
            if (!DimensionsAcceptables(bitmap.PixelWidth, bitmap.PixelHeight)) return source;

            bool cacheable = bitmap.IsFrozen;
            if (cacheable)
            {
                lock (VerrouCache)
                {
                    if (Cache.TryGetValue(bitmap, out EntreeCache? entree)
                        && entree.Teintes.TryGetValue(couleur, out Media.Imaging.BitmapSource? deja))
                        return deja;
                }
            }

            byte[]? pixels = LirePixels(bitmap,
                out int largeur, out int hauteur, out int stride,
                out double dpiX, out double dpiY);
            if (pixels == null) return source;
            TeinterPixels(pixels, couleur.B, couleur.G, couleur.R);
            Media.Imaging.BitmapSource teinte = Media.Imaging.BitmapSource.Create(
                largeur, hauteur, dpiX, dpiY,
                Media.PixelFormats.Bgra32, null, pixels, stride);
            teinte.Freeze();
            if (cacheable)
            {
                lock (VerrouCache)
                {
                    EntreeCache entree = Cache.GetValue(bitmap, static _ => new EntreeCache());
                    if (entree.Teintes.Count >= CouleursMaxParSource
                        && !entree.Teintes.ContainsKey(couleur))
                        entree.Teintes.Clear();
                    entree.Teintes[couleur] = teinte;
                }
            }
            return teinte;
        }
        catch (Exception)
        {
            // Conversion ou lecture impossible (bitmap exotique,
            // mémoire insuffisante...) : on affiche l'originale
            // plutôt que de planter un rafraîchissement d'icône.
            return source;
        }
    }

    /// <summary>
    /// Teinte une image avec un pinceau (sites Button et TextBox) :
    /// null retourne null ; pinceau non uni (dégradé, image...) :
    /// source telle quelle (on ne peut pas teinter avec un
    /// dégradé) ; sinon Teinter(source, couleur).
    /// </summary>
    internal static ImageSource? Teinter(ImageSource? source, Brush? pinceau)
    {
        if (source == null) return null;
        if (pinceau is not SolidColorBrush uni) return source;
        return Teinter(source, uni.Color);
    }

    /// <summary>
    /// Vrai si tous les pixels opaques du bitmap ont la même
    /// couleur (icône monochrome, teintable sans la détruire).
    /// Bitmap trop grand ou illisible : faux (l'image s'affiche
    /// telle quelle, comme une image en couleurs) — jamais de
    /// crash. Le verdict est mis en cache pour les sources gelées
    /// (un bitmap gelé ne change pas de pixels : un échec de
    /// lecture se répéterait, le faux caché est le côté sûr).
    /// </summary>
    internal static bool EstMonochrome(Media.Imaging.BitmapSource bitmap)
    {
        bool cacheable;
        try
        {
            if (!DimensionsAcceptables(bitmap.PixelWidth, bitmap.PixelHeight)) return false;
            cacheable = bitmap.IsFrozen;
        }
        catch (Exception)
        {
            return false;
        }

        if (cacheable)
        {
            lock (VerrouCache)
            {
                if (Cache.TryGetValue(bitmap, out EntreeCache? entree)
                    && entree.Monochrome.HasValue)
                    return entree.Monochrome.Value;
            }
        }

        bool resultat;
        try
        {
            byte[]? pixels = LirePixels(bitmap, out _, out _, out _, out _, out _);
            resultat = pixels != null && EstMonochromePixels(pixels);
        }
        catch (Exception)
        {
            resultat = false;
        }

        if (cacheable)
        {
            lock (VerrouCache)
            {
                Cache.GetValue(bitmap, static _ => new EntreeCache()).Monochrome = resultat;
            }
        }
        return resultat;
    }
}

/// <summary>
/// Fournisseur Selection gardé des peers Selector de la
/// librairie (ListBoxCustom, TabControlCustom) : délègue au
/// peer, qui écarte les items hostiles (GetHashCode/Equals
/// qui lève dans le stockage des peers d'items de WPF) au
/// lieu de lever vers le client UIA (TPL-05). L'implémentation
/// de base (SelectorAutomationPeer) est explicite et non
/// remplaçable : GetPattern(Selection) rend ce fournisseur.
/// </summary>
internal sealed class FournisseurSelectionGarde : ISelectionProvider
{
    private readonly Func<IRawElementProviderSimple[]> _selection;
    private readonly Func<bool> _selectionMultiple;

    internal FournisseurSelectionGarde(
        Func<IRawElementProviderSimple[]> selection,
        Func<bool> selectionMultiple)
    {
        _selection = selection;
        _selectionMultiple = selectionMultiple;
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetSelection() => _selection();

    /// <inheritdoc/>
    public bool CanSelectMultiple => _selectionMultiple();

    /// <inheritdoc/>
    public bool IsSelectionRequired => false;
}
