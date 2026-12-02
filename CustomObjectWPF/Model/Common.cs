// CustomObjectWPF — Common — helpers et converters partagés

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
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
/// Factorise l'effet néon partagé par tous les contrôles customs.
/// Les DPs restent déclarés sur chaque contrôle (pour garder la syntaxe
/// Neon="True" dans le XAML), mais le corps de l'effet n'est écrit qu'ici.
/// NOTE : la cible doit être la couche visuelle de fond (pas le contrôle
/// entier), sinon le texte devient flou (ClearType désactivé).
/// </summary>
public static class NeonHelper
{
    public static void ApplyEffect(UIElement target, bool neon, Color color, double radius)
    {
        if (target == null) return;

        if (!neon)
        {
            target.Effect = null;
            return;
        }

        // Garde géométrique (audit v54, lot G) : un rayon NaN ou
        // négatif n'a pas de sens pour un flou — NaN retombe sur le
        // défaut 20 (RA5.8.1), négatif sur 0 (pas de flou). Un seul
        // endroit à protéger : les 31 contrôles passent par ici.
        double rayon = double.IsFinite(radius) ? Math.Max(0, radius) : 20.0;

        target.Effect = new DropShadowEffect
        {
            BlurRadius = rayon,
            ShadowDepth = 0,
            Opacity = 1,
            Color = color
        };
    }
}

/// <summary>
/// Molette partagée (nouveau v53) : fait défiler le ScrollViewer
/// interne d'une liste (ListBoxCustom, ComboBoxCustom) ou un
/// ScrollViewerCustom lui-même, de 3 lignes par cran (le pas
/// standard de WPF, WheelScrollLines), sans dépasser les bouts.
/// Factorisé ici (v53, audit architecture A1) : le même code
/// existait en deux copies identiques, une dans ListBoxCustom
/// (v38) et une dans ComboBoxCustom (v38). Les contrôles qui
/// s'en servent s'abonnent à PreviewMouseWheel avec
/// handledEventsToo = true : leur handler tourne même si un
/// ancêtre (le ScrollViewer de la page) a déjà avalé
/// l'événement en tunnel. Quand le ScrollViewer est déjà en
/// haut / en bas, on ne touche à rien : l'ancêtre peut défiler.
/// </summary>
public static class WheelScrollHelper
{
    /// <summary>
    /// Cherche le premier ScrollViewer dans l'arbre visuel sous
    /// racine (le ScrollViewer interne d'un template n'a pas de
    /// nom : on descend depuis la racine). racine null : null.
    /// </summary>
    public static ScrollViewer? FindInnerScrollViewer(DependencyObject? racine)
    {
        // Garde non-Visual (v58, lot B1 ; harmonisation RA5.8 avec
        // RichTextBoxCustom.TrouverScrollViewerInterne) :
        // VisualTreeHelper.GetChildrenCount lève
        // InvalidOperationException sur un élément de texte
        // (FlowDocument, Run...) — une racine non visuelle n'a
        // aucun ScrollViewer visuel sous elle.
        if (racine is not Visual && racine is not Media.Media3D.Visual3D) return null;
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is ScrollViewer scroll) return scroll;
            ScrollViewer? trouve = FindInnerScrollViewer(enfant);
            if (trouve != null) return trouve;
        }
        return null;
    }

    /// <summary>
    /// Lignes à défiler pour un Delta de molette (fonction pure,
    /// extraite pour les tests console — v58, lot B1) : un cran
    /// vaut 120, une molette haute résolution (Delta sous 120)
    /// vaut un cran minimum, et un réglage Windows lignesParCran
    /// &lt;= 0 (réglage « une page à la fois », -1) retombe sur 3
    /// lignes — même règle que RichTextBoxCustom.LignesPourMolette
    /// (RA5.8). Delta = 0 : 0 ligne (les appelants retournent
    /// avant ; la fonction reste honnête). Delta = int.MinValue :
    /// même garde que v57 W1 (Math.Abs lèverait
    /// OverflowException). Calcul en long : aucun débordement,
    /// même avec un Delta ou un réglage Windows extrêmes.
    /// </summary>
    internal static long LignesPourDelta(int delta, int lignesParCran)
    {
        if (delta == 0) return 0;
        int abs = delta == int.MinValue ? int.MaxValue : Math.Abs(delta);
        long crans = abs / 120;
        if (crans == 0) crans = 1; // molette haute résolution : un cran minimum
        long lignes = crans * lignesParCran;
        return lignes <= 0 ? 3 : lignes;
    }

    /// <summary>
    /// Un défilement peut-il avancer dans le sens de la molette ?
    /// (fonction pure, extraite pour les tests console — v58,
    /// lot B1). Delta &gt; 0 (molette vers le haut) : il faut
    /// offset &gt; 0 ; Delta &lt; 0 (vers le bas) : il faut
    /// offset &lt; scrollableHeight. Delta = 0, offset ou
    /// scrollableHeight non finis (NaN, infinis) : faux — on ne
    /// défile pas sur des bornes illisibles, le relais reste
    /// ouvert. C'est LE test d'arbitrage du relais : un contrôle
    /// imbriqué qui répond faux laisse la molette à son ancêtre
    /// (leçon durable : jamais de retour systématique).
    /// </summary>
    internal static bool PeutDefiler(double offset, double scrollableHeight, int delta)
    {
        if (delta == 0) return false;
        if (!double.IsFinite(offset) || !double.IsFinite(scrollableHeight)) return false;
        if (delta > 0) return offset > 0;
        return offset < scrollableHeight;
    }

    /// <summary>
    /// Même test que PeutDefiler(double, double, int), lu sur un
    /// ScrollViewer vivant. scroll null : faux.
    /// </summary>
    internal static bool PeutDefiler(ScrollViewer scroll, int delta)
    {
        if (scroll == null) return false;
        return PeutDefiler(scroll.VerticalOffset, scroll.ScrollableHeight, delta);
    }

    /// <summary>
    /// Offset cible après un cran de molette défilé par lignes
    /// (fonction pure, extraite pour les tests console — v58,
    /// lot B1) : le modèle exact de la boucle LineUp/LineDown de
    /// ScrollInnerList. pasLigne = déplacement d'une ligne (1 en
    /// défilement logique par item ; en physique, le pas de
    /// ligne que WPF applique dans LineDown). L'offset de départ
    /// et la cible sont bornés à [0, scrollableHeight] ; des
    /// entrées non finies retombent sur des bornes sûres (offset
    /// illisible -> 0, hauteur illisible ou négative -> 0, pas
    /// illisible ou &lt;= 0 -> 1). Quand PeutDefiler répond
    /// faux (au bout, Delta = 0, bornes illisibles), la cible
    /// est l'offset de départ borné, sans déplacement.
    /// La production roule la boucle LineUp/LineDown
    /// (WPF définit le pas réel, IScrollInfo compris) ; cette
    /// fonction prouve l'arbitrage et les magnitudes en console.
    /// </summary>
    internal static double OffsetCible(double offset, double scrollableHeight, int delta, int lignesParCran, double pasLigne)
    {
        double max = double.IsFinite(scrollableHeight) ? Math.Max(0, scrollableHeight) : 0;
        double depart = double.IsFinite(offset) ? Math.Clamp(offset, 0, max) : 0;
        // Même garde que la boucle de production : si le
        // défilement ne peut pas avancer dans ce sens (au bout,
        // Delta 0, bornes illisibles), la cible est le départ
        // borné — aucun déplacement fantôme.
        if (!PeutDefiler(offset, scrollableHeight, delta)) return depart;
        double pas = double.IsFinite(pasLigne) && pasLigne > 0 ? pasLigne : 1;
        double deplacement = LignesPourDelta(delta, lignesParCran) * pas;
        double cible = delta < 0 ? depart + deplacement : depart - deplacement;
        return Math.Clamp(cible, 0, max);
    }

    /// <summary>
    /// Fait défiler scroll de 3 lignes par cran de molette (le pas
    /// standard de WPF, WheelScrollLines), sans dépasser les bouts.
    /// Met e.Handled = true seulement quand le défilement a
    /// vraiment bougé : au bout, l'événement reste libre pour le
    /// ScrollViewer ancêtre (relais). Delta = 0 ou scroll déjà en
    /// haut / en bas : ne fait rien (la page derrière peut
    /// défiler). Molette haute résolution : un cran minimum.
    /// Gardes v57 (W1/W2) : Delta = int.MinValue ne lève plus
    /// OverflowException (même garde que RichTextBoxCustom,
    /// RA5.8), et la boucle s'arrête dès que l'offset ne bouge
    /// plus — un Delta énorme ne lance plus des centaines de
    /// milliers de LineDown() à vide. v58 (lot B1) : le calcul
    /// des lignes et le test de direction vivent dans les
    /// fonctions pures LignesPourDelta / PeutDefiler ci-dessus
    /// (même comportement, prouvé en console) ; scroll ou e null
    /// : ne fait rien.
    /// </summary>
    public static void ScrollInnerList(ScrollViewer scroll, MouseWheelEventArgs e)
    {
        if (scroll == null || e == null) return;
        if (!PeutDefiler(scroll.VerticalOffset, scroll.ScrollableHeight, e.Delta)) return;

        long lignes = LignesPourDelta(e.Delta, SystemParameters.WheelScrollLines);
        double offsetInitial = scroll.VerticalOffset;
        for (long i = 0; i < lignes; i++)
        {
            double avant = scroll.VerticalOffset;
            if (e.Delta > 0) scroll.LineUp();
            else scroll.LineDown();
            // Bout atteint : l'offset ne bouge plus, on arrête au
            // lieu d'itérer à vide jusqu'à lignes (v57, W2).
            // VerticalOffset est à jour dès LineUp/LineDown
            // retourne (défilement physique et logique).
            if (scroll.VerticalOffset == avant) break;
        }
        // Handled seulement si on a vraiment défilé : sinon le
        // relais vers la page reste ouvert.
        if (scroll.VerticalOffset != offsetInitial) e.Handled = true;
    }
}

/// <summary>
/// Fabrique de pinceaux gelés (Freeze, §14 du cahier, v58).
/// Un SolidColorBrush gelé est immuable : il peut être partagé
/// par tous les contrôles et tous les threads sans risque, et
/// WPF le rend plus vite (pas de surveillance de changements).
/// À utiliser pour tout pinceau créé par la librairie qui ne
/// sera jamais modifié après sa création (défauts de DP,
/// retombées, valeurs de template) : la librairie remplace
/// toujours un pinceau au lieu de changer sa couleur en place.
/// Exception documentée : les pinceaux des thèmes
/// (ThemeManager) restent non gelés, parce que Theme.Clone()
/// promet qu'on peut changer la couleur d'un pinceau de la
/// copie en place sans toucher à l'original.
/// </summary>
internal static class PinceauHelper
{
    internal static SolidColorBrush Gele(Color couleur)
    {
        SolidColorBrush pinceau = new(couleur);
        pinceau.Freeze();
        return pinceau;
    }

    internal static SolidColorBrush Gele(string hex)
    {
        return Gele((Color)ColorConverter.ConvertFromString(hex));
    }
}

/// <summary>
/// Coin de la pastille (comme Visibility en WPF : des options
/// prédéfinies, pas du texte libre). TopRight = en haut à droite
/// (défaut, le coin classique d'un badge de notification).
/// Déplacé ici depuis l'ancien contrôle de badge (v38) : ce contrôle est
/// supprimé, le badge devient une propriété partout, mais l'enum
/// doit survivre pour BadgeHelper et les contrôles hôtes.
/// </summary>
public enum BadgePosition
{
    TopRight,    // En haut à droite (défaut)
    TopLeft,     // En haut à gauche
    BottomRight, // En bas à droite (ex. : le point « en ligne » d'un avatar)
    BottomLeft   // En bas à gauche
}

/// <summary>
/// Fabrique et entretient la pastille de badge partagée par tous
/// les contrôles qui exposent BadgeText / BadgeBackground /
/// BadgeForeground / BadgePosition (depuis la v38, l'ancien contrôle
/// de badge est supprimé : le badge devient une propriété partout, comme
/// le Néon). Pourquoi un helper statique : la pastille est le
/// même petit Border + TextBlock partout (mêmes défauts, même
/// rendu), on ne réécrit pas le code dans chaque contrôle — comme
/// NeonHelper pour l'effet néon. Le contrôle hôte crée la
/// pastille une fois (CreateBadge), la place dans son template,
/// puis appelle UpdateBadge et PositionBadge quand ses
/// propriétés changent.
/// NOTE : les pinceaux par défaut sont gelés (PinceauHelper,
/// §14 du cahier réglé en v58) : ils sont partagés et ne sont
/// jamais modifiés en place, UpdateBadge les remplace.
/// </summary>
public static class BadgeHelper
{
    // Pastille standard en mode texte : environ 20 px de haut
    // (MinWidth / MinHeight 20, comme le template de l'ancien contrôle de badge).
    private const double TextModeMinSize = 20.0;

    // Pastille en mode point (texte vide) : rond de 12 x 12 px.
    private const double DotModeSize = 12.0;

    /// <summary>
    /// Crée la pastille (un Border avec un TextBlock enfant), avec
    /// les défauts de l'ancien contrôle de badge : coins pilule
    /// (CornerRadius 1000), Padding 6,2, texte 11 px Bold,
    /// bordure blanche de 2 px. La pastille ne capte pas les
    /// clics (IsHitTestVisible = false) : un clic sur son coin
    /// clique l'élément en dessous. Elle est masquée au départ
    /// (Visibility = Collapsed) : c'est UpdateBadge qui l'affiche
    /// quand il y a un texte (ou un point) à montrer.
    /// </summary>
    public static Controls.Border CreateBadge()
    {
        var textBlock = new Controls.TextBlock
        {
            FontSize = 11.0,
            FontWeight = FontWeights.Bold,
            Foreground = Media.Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Text = string.Empty
        };

        return new Controls.Border
        {
            Child = textBlock,
            CornerRadius = new CornerRadius(1000),
            Padding = new Thickness(6, 2, 6, 2),
            Background = PinceauHelper.Gele(Color.FromRgb(0xE5, 0x39, 0x35)),
            BorderBrush = Media.Brushes.White,
            BorderThickness = new Thickness(2),
            MinWidth = TextModeMinSize,
            MinHeight = TextModeMinSize,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed
        };
    }

    /// <summary>
    /// Met à jour le contenu et les couleurs de la pastille.
    /// text == null : pas de badge du tout, la pastille est
    /// masquée (Collapsed). text == "" : mode point, un rond de
    /// 12 x 12 px sans Padding et sans texte (ex. : le point
    /// « en ligne » sur un avatar). Sinon : le texte est affiché,
    /// avec le Padding 6,2 et la taille minimum 20 x 20.
    /// background null = rouge vif #FFE53935, foreground null =
    /// blanc, borderBrush null = blanc (les défauts de l'ancien
    /// contrôle de badge, volontaires : c'est LE look attendu d'un
    /// badge de notification, lisible sur fond clair comme sur
    /// fond sombre). borderThickness = épaisseur de la bordure
    /// (défaut 2, posé par le DP BadgeBorderThickness). badge null :
    /// ne fait rien (RA6.1 : null check au début du handler).
    /// </summary>
    public static void UpdateBadge(Controls.Border badge, string? text, Brush? background, Brush? foreground, Brush? borderBrush, Thickness borderThickness)
    {
        if (badge == null) return;

        // Pas de badge : on masque la pastille, sans toucher au
        // reste (le prochain appel avec du texte la réaffichera).
        if (text == null)
        {
            badge.Visibility = Visibility.Collapsed;
            return;
        }

        badge.Visibility = Visibility.Visible;
        badge.Background = background ?? PinceauHelper.Gele(Color.FromRgb(0xE5, 0x39, 0x35));
        badge.BorderBrush = borderBrush ?? Media.Brushes.White;
        // Garde géométrique (audit v54, lot G) : Border.BorderThickness
        // refuse les composantes négatives (ArgumentException) — une
        // épaisseur négative posée sur BadgeBorderThickness planterait
        // ici, dans le callback du DP. Chaque côté négatif devient 0.
        badge.BorderThickness = new Thickness(
            Math.Max(0, borderThickness.Left), Math.Max(0, borderThickness.Top),
            Math.Max(0, borderThickness.Right), Math.Max(0, borderThickness.Bottom));

        // Le TextBlock est l'enfant posé par CreateBadge. S'il a
        // disparu (pastille reconstruite à la main), on le recrée
        // avec les mêmes défauts au lieu de planter.
        var textBlock = badge.Child as Controls.TextBlock;
        if (textBlock == null)
        {
            textBlock = new Controls.TextBlock
            {
                FontSize = 11.0,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            badge.Child = textBlock;
        }

        textBlock.Foreground = foreground ?? Media.Brushes.White;

        if (text.Length == 0)
        {
            // Mode point : rond 12 x 12, sans Padding ni texte.
            textBlock.Visibility = Visibility.Collapsed;
            textBlock.Text = string.Empty;
            badge.MinWidth = DotModeSize;
            badge.MinHeight = DotModeSize;
            badge.Padding = new Thickness(0);
        }
        else
        {
            // Mode texte : on remet le Padding et la taille
            // minimum du mode texte (ils ont pu être écrasés par
            // un passage en mode point juste avant).
            textBlock.Visibility = Visibility.Visible;
            textBlock.Text = text;
            badge.MinWidth = TextModeMinSize;
            badge.MinHeight = TextModeMinSize;
            badge.Padding = new Thickness(6, 2, 6, 2);
        }
    }

    /// <summary>
    /// Place la pastille juste après le contenu (dans le flux),
    /// pour les contrôles à libellé (CheckBox, ToggleSwitch,
    /// RadioButton) : en surimpression sur un coin, elle se
    /// retrouverait à l'autre bout du contrôle, loin du texte.
    /// Ici elle se range après le ContentPresenter, centrée
    /// verticalement, avec 6 px d'espace après le texte. badge
    /// null : ne fait rien.
    /// </summary>
    public static void PositionBadgeInline(Controls.Border badge)
    {
        if (badge == null) return;
        badge.HorizontalAlignment = HorizontalAlignment.Left;
        badge.VerticalAlignment = VerticalAlignment.Center;
        badge.Margin = new Thickness(6, 0, 0, 0);
    }

    /// <summary>
    /// Placement d'un coin, en valeurs pures (fonction extraite
    /// pour les tests console — v58, lot B1) : côté horizontal
    /// (ADroite), côté vertical (EnBas) et les quatre marges. La
    /// pastille est centrée sur le coin : elle dépasse de 10 px
    /// (la moitié d'une pastille standard d'environ 20 px de
    /// haut), via une marge négative du côté du coin — une Grid
    /// ne rogne pas ses enfants, donc rien n'est coupé.
    /// extraOffset éloigne la pastille du coin de quelques px de
    /// plus (ex. : Rating, 4) ; un extraOffset non fini (NaN,
    /// infini) retombe sur 0 au lieu de produire une marge NaN.
    /// Position inconnue (valeur d'enum hors des 4 coins) :
    /// TopRight, comme avant.
    /// </summary>
    internal static (bool ADroite, bool EnBas, double MargeGauche, double MargeHaut, double MargeDroite, double MargeBas) PlacementCoin(BadgePosition position, double extraOffset)
    {
        double extra = double.IsFinite(extraOffset) ? extraOffset : 0;
        double depasse = 10 + extra;
        return position switch
        {
            BadgePosition.TopLeft => (false, false, -depasse, -depasse, 0, 0),
            BadgePosition.BottomRight => (true, true, 0, 0, -depasse, -depasse),
            BadgePosition.BottomLeft => (false, true, -depasse, 0, 0, -depasse),
            _ => (true, false, 0, -depasse, -depasse, 0),
        };
    }

    /// <summary>
    /// Coin haut-gauche de la pastille dans sa cellule (fonction
    /// pure, extraite pour les tests console — v58, lot B1) :
    /// l'arrangement que la Grid fait du PlacementCoin — côté
    /// gauche/haut : la marge ; côté droite/bas : la taille de
    /// la cellule moins celle de la pastille moins la marge.
    /// La CELLULE est le point du correctif v58 : avec le span
    /// complet posé par PositionBadge, la cellule = toute la
    /// grille racine (donc tout le contrôle) et Bottom* tombe
    /// sur le vrai bas ; sans span, la cellule = la seule
    /// rangée 0 et Bottom* tombait au bas de cette rangée (en
    /// haut du contrôle). Tailles non finies ou négatives :
    /// bornées à 0.
    /// </summary>
    internal static (double X, double Y) PositionCoin(double celluleLargeur, double celluleHauteur, double badgeLargeur, double badgeHauteur, BadgePosition position, double extraOffset)
    {
        double celluleL = double.IsFinite(celluleLargeur) ? Math.Max(0, celluleLargeur) : 0;
        double celluleH = double.IsFinite(celluleHauteur) ? Math.Max(0, celluleHauteur) : 0;
        double badgeL = double.IsFinite(badgeLargeur) ? Math.Max(0, badgeLargeur) : 0;
        double badgeH = double.IsFinite(badgeHauteur) ? Math.Max(0, badgeHauteur) : 0;
        var (aDroite, enBas, margeGauche, margeHaut, margeDroite, margeBas) = PlacementCoin(position, extraOffset);
        double x = aDroite ? celluleL - badgeL - margeDroite : margeGauche;
        double y = enBas ? celluleH - badgeH - margeBas : margeHaut;
        return (x, y);
    }

    /// <summary>
    /// Place la pastille sur le coin choisi (alignements et
    /// marges de PlacementCoin). Correctif v58 (lot B1) : la
    /// pastille couvre TOUTE la grille racine (rangée 0,
    /// colonne 0, span complet) avant d'être alignée. Sans ce
    /// span, la pastille restait dans la rangée 0 / colonne 0 de
    /// la grille du template : sur les contrôles à grille
    /// multi-rangées (ex. : RichTextBoxCustom — barre d'outils,
    /// éditeur, statut), BottomRight s'alignait au bas de la
    /// rangée 0, donc en haut du contrôle (rapport v57 :
    /// « Position=BottomRight, badge affiché en haut »). Les
    /// hôtes qui posaient déjà le span eux-mêmes (Expander,
    /// DatePicker, ColorPicker, FilePicker, Rating,
    /// CircularProgressBar) gardent le même rendu : le span est
    /// reposé à l'identique, un seul endroit le décide (RA5.8).
    /// Pastille pas encore parentée (ou parent non-Grid) : span
    /// 99, sans effet hors Grid, correct dès l'ajout à une
    /// grille. badge null : ne fait rien.
    /// </summary>
    public static void PositionBadge(Controls.Border badge, BadgePosition position, double extraOffset = 0)
    {
        if (badge == null) return;

        var (aDroite, enBas, margeGauche, margeHaut, margeDroite, margeBas) = PlacementCoin(position, extraOffset);
        badge.HorizontalAlignment = aDroite ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        badge.VerticalAlignment = enBas ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        badge.Margin = new Thickness(margeGauche, margeHaut, margeDroite, margeBas);

        // La cellule de la pastille = toute la grille racine :
        // Bottom* doit viser le bas du contrôle, pas le bas de
        // sa première rangée (v58, lot B1).
        if (badge.Parent is Controls.Grid grille)
        {
            Controls.Grid.SetRow(badge, 0);
            Controls.Grid.SetColumn(badge, 0);
            Controls.Grid.SetRowSpan(badge, Math.Max(1, grille.RowDefinitions.Count));
            Controls.Grid.SetColumnSpan(badge, Math.Max(1, grille.ColumnDefinitions.Count));
        }
        else
        {
            Controls.Grid.SetRow(badge, 0);
            Controls.Grid.SetColumn(badge, 0);
            Controls.Grid.SetRowSpan(badge, 99);
            Controls.Grid.SetColumnSpan(badge, 99);
        }
    }
}

/// <summary>
/// Foreground qui suit le thème, avec retombée lisible sans thème
/// (audit v54, lot G — « librairie seule »).
///
/// Le problème : CheckBoxCustom / ToggleSwitchCustom (et
/// RadioButtonCustom) héritent du style implicite WPF du CheckBox,
/// dont un Setter pose Foreground = ControlTextBrush (noir). Un
/// Setter de Style bat l'héritage : sans rien, le libellé reste
/// noir même dans une fenêtre sombre au Foreground blanc.
///
/// Le mécanisme, en deux temps :
///   1. Thème appliqué (la clé ThemeForeground existe, via
///      ThemeManager.ApplyTheme ou un App.xaml qui la définit) :
///      SetResourceReference — une référence DynamicResource au
///      niveau « valeur locale », qui bat le Setter du style
///      implicite et suit les changements de thème.
///   2. Aucun thème (projet externe qui n'appelle jamais
///      ApplyTheme) : la référence tomberait en UnsetValue et le
///      Setter noir reprendrait — noir sur fond sombre illisible.
///      On pose alors un Binding sur le Foreground de l'ancêtre
///      Control le plus proche : sa valeur effective EST la valeur
///      héritée que le contrôle aurait reçue sans le Setter du
///      style (les panneaux entre les deux ne posent pas de
///      Foreground), donc le libellé suit la fenêtre, claire ou
///      sombre. Repli noir s'il n'y a aucun ancêtre Control.
///
/// Si l'utilisateur pose son propre Foreground (attribut XAML ou
/// Binding), le helper se retire pour de bon : sa valeur gagne,
/// comme avec le SetResourceReference d'origine (compromis RA5.4 :
/// un Setter de Style, lui, ne peut toujours pas écraser).
/// L'abonnement à ThemeChanged vit entre Loaded et Unloaded :
/// aucun contrôle ne fuit dans l'événement statique.
/// </summary>
internal sealed class ThemeForegroundFallback
{
    private readonly Controls.Control _control;
    private bool _managed = true;       // faux dès que l'utilisateur pose son Foreground
    private bool _fallbackActive;       // vrai quand le Binding ancêtre est posé
    private bool _subscribed;

    public ThemeForegroundFallback(Controls.Control control)
    {
        _control = control;
        _control.SetResourceReference(Controls.Control.ForegroundProperty, ThemeManager.ForegroundKey);
        _control.Loaded += OnLoaded;
        _control.Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_subscribed)
        {
            ThemeManager.ThemeChanged += OnThemeChanged;
            _subscribed = true;
        }
        Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_subscribed)
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            _subscribed = false;
        }
    }

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e) => Refresh();

    /// <summary>
    /// Repose la bonne source de Foreground : la référence au thème
    /// si la clé existe, sinon le Binding sur l'ancêtre. À appeler
    /// dans OnApplyTemplate (le XAML a déjà posé ses attributs :
    /// un Foreground d'utilisateur y est détecté et respecté).
    /// </summary>
    public void Refresh()
    {
        if (!_managed) return;

        // L'utilisateur a posé son propre Foreground après le
        // constructeur : valeur locale sans expression (attribut
        // XAML, code) ou Binding qui n'est pas notre retombée.
        // On se retire : sa valeur gagne pour toujours.
        ValueSource source = DependencyPropertyHelper.GetValueSource(
            _control, Controls.Control.ForegroundProperty);
        bool userBinding = BindingOperations.GetBindingExpressionBase(
            _control, Controls.Control.ForegroundProperty) != null && !_fallbackActive;
        if ((source.BaseValueSource == BaseValueSource.Local && !source.IsExpression) || userBinding)
        {
            _managed = false;
            return;
        }

        if (_control.TryFindResource(ThemeManager.ForegroundKey) is Brush)
        {
            if (_fallbackActive)
            {
                _control.SetResourceReference(Controls.Control.ForegroundProperty, ThemeManager.ForegroundKey);
                _fallbackActive = false;
            }
        }
        else if (!_fallbackActive)
        {
            _control.SetBinding(Controls.Control.ForegroundProperty, new Binding(nameof(Controls.Control.Foreground))
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Controls.Control), 1),
                FallbackValue = Media.Brushes.Black,
                TargetNullValue = Media.Brushes.Black
            });
            _fallbackActive = true;
        }
    }
}

/// <summary>
/// Convertit un double (espacement) en Thickness avec marge à gauche.
/// Utilisé pour l'espacement case/label du CheckBoxCustom.
/// </summary>
public class DoubleToLeftMarginConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double d = value is double v ? v : 0;
        return new Thickness(d, 0, 0, 0);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Convertit un double (espacement) en Thickness avec marge à droite.
/// Utilisé pour l'espacement icône/texte du ButtonCustom.
/// </summary>
public class DoubleToRightMarginConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double d = value is double v ? v : 0;
        return new Thickness(0, 0, d, 0);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Renvoie le premier Brush non nul parmi les valeurs liées
/// (ex : HoverBackground, sinon Background).
/// Sert aux triggers survol/clic du ButtonCustom : si l'utilisateur n'a
/// pas défini HoverBackground/PressedBackground, le bouton garde son
/// Background au lieu de passer à une couleur par défaut imposée.
/// </summary>
public class FirstNonNullBrushConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        foreach (object v in values)
        {
            if (v is Brush b) return b;
        }
        return DependencyProperty.UnsetValue;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Renvoie la première valeur Thickness non nulle parmi les valeurs
/// liées (ex : ErrorBorderThickness, sinon BorderThickness du
/// champ). Déplacé de TextBoxCustom vers Common.cs en v59 : le
/// template XAML du champ le référence en ressource, un convertisseur
/// privé imbriqué n'est pas accessible au XAML. Même pattern que
/// FirstNonNullBrushConverter ci-dessus.
/// </summary>
public class FirstNonNullThicknessConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        foreach (object v in values)
        {
            if (v is Thickness epaisseur) return epaisseur;
        }
        return DependencyProperty.UnsetValue;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Coin effectif (v58) : le CornerRadius général (nullable) prime
/// sur le réglage fin quand il est posé. Entrées : [0] CornerRadius
/// général (CornerRadius?), [1] réglage fin (CornerRadius).
/// Déplacé de SliderCustom vers Common.cs en v59 : le template
/// XAML le référence en ressource, un convertisseur privé imbriqué
/// n'est pas accessible au XAML.
/// </summary>
public class EffectiveCornerRadiusConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length > 0 && values[0] is CornerRadius general) return general;
        if (values.Length > 1 && values[1] is CornerRadius fin) return fin;
        return new CornerRadius(1000);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Pose silencieuse de valeurs (nouveau v56) : charge des valeurs
/// dans des contrôles sans lever les événements CLR que la
/// librairie lève depuis ses callbacks de DependencyProperty.
/// C'est la réponse aux gardes « _chargement » que chaque projet
/// externe devait écrire à la main (constat MesFilms) : poser une
/// valeur en code levait les mêmes événements qu'un geste, et
/// recharger une page déclenchait sauvegardes et cascades.
///
/// Ce qui continue de marcher pendant le scope : les valeurs des
/// DependencyProperty changent (coercition comprise), les Bindings
/// circulent — une source TwoWay reçoit la nouvelle valeur et son
/// setter est appelé — et la synchronisation interne des contrôles
/// suit (compteurs, aperçu, pastilles, rendu). Seuls les
/// événements CLR gardés par <see cref="IsSilent"/> sont retenus.
///
/// Limites honnêtes :
/// - Un événement n'est supprimé que si le contrôle le garde par
///   IsSilent au point où il le lève. Depuis la v56, tous les
///   événements levés depuis les callbacks de DependencyProperty
///   sont gardés : ValueChanged (NumericUpDown, Rating,
///   ProgressBar, CircularProgressBar, RangeSlider),
///   SelectionChanged (ComboBox, SegmentedControl),
///   SelectedDateChanged / DisplayDateChanged / CalendarOpened /
///   CalendarClosed (DatePicker), TimeChanged et DropDownOpened /
///   DropDownClosed (TimePicker, ComboBox, ColorPicker),
///   ColorChanged, TagsChanged / TagAdded / TagRemoved,
///   PageChanged, Expanded / Collapsed, PasswordChanged,
///   IsPasswordRevealedChanged, SelectedFilePathChanged,
///   Opened / Closed (Toast), DataChanged (DataHelper) et
///   TextChanged / SelectionChanged (RichTextBox).
/// - Les gestes terminés ne sont PAS supprimés : Click,
///   DragCompleted, ColorConfirmed, FilePicked, Search,
///   SearchIconClicked, SuggestionChosen / SuggestionSelected.
///   Ils partent d'un geste, pas d'une pose de valeur — et un
///   geste ne peut pas survenir pendant le scope (synchrone,
///   thread UI). ThemeManager.ThemeChanged (action de l'app)
///   n'est pas supprimé non plus. Cas limite documenté
///   (décision v57, point 5.13) : ColorConfirmed du
///   ColorPickerCustom n'est volontairement PAS gardé par
///   IsSilent — confirmer une couleur est un geste terminé,
///   comme Click, pas une pose de valeur. Poser Color pendant
///   un scope retient ColorChanged (gardé), mais une
///   confirmation déclenchée par code pendant le scope lève
///   quand même ColorConfirmed : c'est voulu, l'app qui
///   confirme demande explicitement l'action.
/// - Les événements hérités de WPF ne sont PAS supprimables :
///   RangeBase.ValueChanged (Slider, ProgressBar de base),
///   TextBox.TextChanged routé, Checked / Unchecked routés,
///   Selector.SelectionChanged... WPF les lève lui-même, la
///   librairie ne peut pas les intercepter. Les notifications de
///   changement de DependencyProperty (AddValueChanged, Bindings,
///   INotifyPropertyChanged de la source) continuent aussi.
/// - Les gestes de l'utilisateur ne sont pas touchés : le scope
///   est synchrone sur le thread UI, aucun geste ne peut survenir
///   pendant le bloc ; hors du scope, tout repart normalement.
///   Ne pas garder le scope ouvert pendant un await, un
///   Dispatcher.BeginInvoke ou un timer : il doit couvrir
///   seulement les poses synchrones, sur le thread de Begin
///   (le thread UI). Si Dispose roule quand même sur un autre
///   thread (continuation d'await sans contexte), le scope se
///   ferme là où il s'est ouvert : le compteur du thread
///   créateur est décrémenté, donc ce thread ne reste pas
///   silencieux pour toujours (v57, C20) — et un Debug.Assert
///   signale l'usage hors contrat en débogage.
/// </summary>
/// <example>
/// Charger une fiche sans déclencher les sauvegardes :
/// <code>
/// using (SilentUpdate.Begin())
/// {
///     note.Value = film.Note;
///     editeur.Text = film.Critique;
/// }
/// // Ici, les événements repartent normalement : la prochaine
/// // frappe de l'utilisateur lèvera TextChanged comme d'habitude.
/// </code>
/// </example>
public static class SilentUpdate
{
    // Compteur par thread : les scopes s'imbriquent (un Begin dans
    // un Begin reste silencieux jusqu'au Dispose le plus externe)
    // et un scope ouvert sur un thread d'arrière-plan ne rend pas
    // le thread UI silencieux. Le thread UI est le cas normal :
    // toutes les poses de valeurs WPF y roulent.
    // Le compteur est un objet (pas un int [ThreadStatic]) pour
    // que Dispose puisse fermer le compteur du thread CRÉATEUR
    // même s'il roule sur un autre thread (v57, C20) : Portee
    // capture la référence du compteur au Begin, et le décrémente
    // à la fermeture, là où le scope s'est ouvert.
    [ThreadStatic]
    private static Compteur? _compteur;

    private sealed class Compteur
    {
        public int Profondeur;
    }

    /// <summary>
    /// Vrai pendant un scope ouvert par <see cref="Begin"/> sur ce
    /// thread. Les callbacks de la librairie testent cette
    /// propriété avant de lever leur événement CLR :
    /// <c>if (!SilentUpdate.IsSilent) MonEvenement?.Invoke(...);</c>
    /// </summary>
    public static bool IsSilent => _compteur != null && Volatile.Read(ref _compteur.Profondeur) > 0;

    /// <summary>
    /// Ouvre un scope silencieux. À utiliser avec using : Dispose
    /// roule même si le bloc lance une exception, donc le compteur
    /// ne reste jamais coincé à silencieux. Les scopes s'imbriquent
    /// sans danger (compteur), et un Dispose double est sans effet.
    /// Dispose ferme le compteur du thread de Begin même s'il
    /// roule sur un autre thread (v57, C20) ; en débogage, un
    /// Debug.Assert signale ce Dispose hors contrat — le scope
    /// doit rester synchrone, sans await entre Begin et Dispose.
    /// </summary>
    public static IDisposable Begin()
    {
        Compteur compteur = _compteur ??= new Compteur();
        Interlocked.Increment(ref compteur.Profondeur);
        return new Portee(compteur, Environment.CurrentManagedThreadId);
    }

    private sealed class Portee : IDisposable
    {
        private readonly Compteur _compteurCreateur;
        private readonly int _threadCreateur;
        private int _terminee;

        public Portee(Compteur compteurCreateur, int threadCreateur)
        {
            _compteurCreateur = compteurCreateur;
            _threadCreateur = threadCreateur;
        }

        public void Dispose()
        {
            // Idempotent, même entre threads : un second Dispose
            // (ex. : Dispose manuel plus celui du using) ne
            // décrémente pas le scope d'un autre Begin.
            if (Interlocked.Exchange(ref _terminee, 1) != 0) return;
            // Ferme là où le scope s'est ouvert : le compteur du
            // thread créateur, pas celui du thread courant. Fermé
            // AVANT l'assert : la correction ne dépend pas du
            // diagnostic.
            Interlocked.Decrement(ref _compteurCreateur.Profondeur);
            // Garde Debug (v57, C20) : le contrat reste « Dispose
            // sur le thread de Begin » ; hors contrat, le compteur
            // est déjà fermé (ci-dessus), mais on signale l'usage
            // en débogage.
            Debug.Assert(
                Environment.CurrentManagedThreadId == _threadCreateur,
                "SilentUpdate.Dispose roule sur un autre thread que Begin : le scope doit rester synchrone (pas d'await entre Begin et Dispose). Le compteur du thread créateur est fermé quand même.");
        }
    }
}

/// <summary>
/// Résolution de langue partagée (nouveau v56) : l'extraction,
/// fidèle, de la logique v55 de RichTextBoxCustom, pour que les
/// contrôles qui auront leurs propres textes (FilePicker en
/// premier) résolvent la langue de la même façon au lieu de
/// recopier le code. Fonctions pures, sans état : une étiquette
/// explicite (UiLanguage) gagne, sinon la Language héritée,
/// sinon en-US. Les tables de textes restent dans chaque
/// contrôle ; ici on ne décide que QUELLE langue.
/// </summary>
internal static class LanguageResolver
{
    /// <summary>Étiquette de repli quand rien n'est renseigné.</summary>
    internal const string FallbackTag = "en-US";

    /// <summary>
    /// Étiquette de langue effective (BCP 47) : uiLanguage si
    /// renseignée (espaces ignorés), sinon l'étiquette héritée
    /// (la Language de la fenêtre), sinon en-US.
    /// </summary>
    internal static string EffectiveTag(string? uiLanguage, string? inheritedTag)
    {
        string etiquette = (uiLanguage ?? "").Trim();
        if (etiquette.Length == 0) etiquette = (inheritedTag ?? "").Trim();
        if (etiquette.Length == 0) etiquette = FallbackTag;
        return etiquette;
    }

    /// <summary>
    /// Sous-étiquette principale normalisée ("fr-CA" -> "fr",
    /// "FR_fr" -> "fr"). Étiquette vide ou null : "".
    /// </summary>
    internal static string PrimarySubtag(string? tag)
    {
        string t = (tag ?? "").Trim().Replace('_', '-').ToLowerInvariant();
        int tiret = t.IndexOf('-');
        return tiret >= 0 ? t.Substring(0, tiret) : t;
    }

    /// <summary>
    /// Clé de table des textes embarqués pour une étiquette :
    /// fr / de / es explicites, tout le reste -> en (repli
    /// anglais d'office, Samuel 2026-12-01).
    /// </summary>
    internal static string TableKey(string? tag)
    {
        string code = PrimarySubtag(tag);
        return code is "fr" or "de" or "es" ? code : "en";
    }

    /// <summary>
    /// Clé de table pour le couple (UiLanguage, Language
    /// héritée) : EffectiveTag puis TableKey, en un appel.
    /// </summary>
    internal static string ResolveTableKey(string? uiLanguage, string? inheritedTag)
        => TableKey(EffectiveTag(uiLanguage, inheritedTag));

    /// <summary>
    /// Étiquette du correcteur orthographique : culture
    /// canonique de la langue effective pour les 4 langues du
    /// correcteur WPF (fr-FR / en-US / de-DE / es-ES). Hors des
    /// 4, l'étiquette effective telle quelle (v57, C12) : une
    /// UiLanguage posée gagne (UiLanguage="it-IT" donne un
    /// correcteur italien même si la Language héritée est
    /// fr-FR) ; sans UiLanguage, l'héritée est gardée (pas de
    /// forçage en anglais : un correcteur italien hérité reste
    /// italien même si les textes retombent en anglais).
    /// </summary>
    internal static string SpellCheckTag(string? uiLanguage, string? inheritedTag)
    {
        return PrimarySubtag(EffectiveTag(uiLanguage, inheritedTag)) switch
        {
            "fr" => "fr-FR",
            "de" => "de-DE",
            "es" => "es-ES",
            "en" => "en-US",
            _ => EffectiveTag(uiLanguage, inheritedTag),
        };
    }

    /// <summary>
    /// Langue du correcteur, prête à poser sur
    /// FrameworkElement.Language : même règle que SpellCheckTag.
    /// Hors des 4 langues, une UiLanguage posée gagne (v57,
    /// C12) ; sans UiLanguage, on renvoie la XmlLanguage
    /// héritée telle quelle (la même instance, rien de
    /// reconstruit). Une étiquette UiLanguage illisible
    /// retombe sur l'héritée, jamais de plantage.
    /// </summary>
    internal static XmlLanguage SpellCheckLanguage(string? uiLanguage, XmlLanguage? inherited)
    {
        switch (PrimarySubtag(EffectiveTag(uiLanguage, inherited?.IetfLanguageTag)))
        {
            case "fr": return XmlLanguage.GetLanguage("fr-FR");
            case "de": return XmlLanguage.GetLanguage("de-DE");
            case "es": return XmlLanguage.GetLanguage("es-ES");
            case "en": return XmlLanguage.GetLanguage("en-US");
        }
        // Hors des 4 : l'étiquette effective gagne (UiLanguage
        // posée, sinon héritée — EffectiveTag). Sans UiLanguage,
        // l'héritée telle quelle, sans rien reconstruire.
        if (string.IsNullOrWhiteSpace(uiLanguage))
            return inherited ?? XmlLanguage.GetLanguage(FallbackTag);
        try
        {
            return XmlLanguage.GetLanguage(EffectiveTag(uiLanguage, inherited?.IetfLanguageTag));
        }
        catch (ArgumentException)
        {
            // Étiquette illisible : on retombe sur l'héritée,
            // jamais de plantage (même garde que le site
            // d'appel RichTextBoxCustom, v57 lot D).
            return inherited ?? XmlLanguage.GetLanguage(FallbackTag);
        }
    }
}
