// CustomObjectWPF — Common — helpers et converters partagés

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
        // défaut 20 (RA5.8.1), négatif sur 0 (pas de flou). Plafond
        // 256 (v59, lot 3) : un rayon fini énorme (1e9) ne change
        // plus rien visuellement au-delà de la taille de l'élément
        // mais coûte un tampon de flou démesuré — borné ici, au
        // seul endroit où les 31 contrôles passent (RA5.8).
        double rayon = double.IsFinite(radius) ? Math.Min(256.0, Math.Max(0, radius)) : 20.0;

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
        // Parcours itératif (v59, Lot 2A) : même ordre DFS
        // pré-ordre que l'ancienne récursion (enfants poussés en
        // ordre inverse, premier ScrollViewer rencontré gagné,
        // la racine elle-même jamais retournée), mais pile
        // explicite bornée — un arbre visuel hostile profond ne
        // peut plus partir en StackOverflowException, et 100 000
        // visites bornent le coût (les templates réels sont très
        // loin sous cette borne ; au-delà, null comme « pas
        // trouvé »).
        var pile = new Stack<DependencyObject>();
        int racineEnfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = racineEnfants - 1; i >= 0; i--)
            pile.Push(VisualTreeHelper.GetChild(racine, i));
        int visites = 0;
        while (pile.Count > 0)
        {
            DependencyObject courant = pile.Pop();
            if (++visites > 100_000) return null;
            if (courant is ScrollViewer scroll) return scroll;
            if (courant is not Visual && courant is not Media.Media3D.Visual3D) continue;
            int enfants = VisualTreeHelper.GetChildrenCount(courant);
            for (int i = enfants - 1; i >= 0; i--)
                pile.Push(VisualTreeHelper.GetChild(courant, i));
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
            // Plafond d'affichage (v59, lot 3) : un BadgeText
            // géant (données hostiles) coûterait un layout démesuré
            // pour une pastille de notification. Seul le texte
            // AFFICHÉ est borné à 256 caractères (coupe sans
            // casser une paire de substitution) ; la valeur de la
            // propriété BadgeText de l'hôte n'est jamais touchée.
            textBlock.Text = text.Length <= 256
                ? text
                : text.Substring(0, char.IsHighSurrogate(text[255]) ? 255 : 256);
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
        double d = value is double v ? BornesSecurite.MargeFinie(v) : 0;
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
        double d = value is double v ? BornesSecurite.MargeFinie(v) : 0;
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
        return c.StartsWith("\\\\", StringComparison.Ordinal)
            || c.StartsWith("//", StringComparison.Ordinal);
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
    /// infinis -> 0 (new Thickness(NaN) lève ; le moteur de
    /// binding absorbait, l'API publique ne doit pas lever).
    /// Les valeurs finies, négatives comprises (marges négatives
    /// légitimes en WPF), passent inchangées.
    /// </summary>
    internal static double MargeFinie(double valeur)
    {
        return double.IsFinite(valeur) ? valeur : 0.0;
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
///   quel ; MaxSuggestions <= 0 (0 = « pas de limite » avant)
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
/// Suivi de cible partagé des popups (nouveau v59, Lot 2A) :
/// l'extraction du mécanisme SuivreCible + garde VIE-02 +
/// fermeture au déchargement, recopié dans sept contrôles
/// (AutoComplete, ColorPicker, ComboBox, SearchBox, TimePicker,
/// DatePicker, Toast). Un Popup ne suit pas son champ quand la
/// page défile (c'est une fenêtre à part) : tant qu'il est
/// ouvert, LayoutUpdated surveille la position écran du contrôle
/// et force le repositionnement (décalage +1/-1 px, sans
/// clignotement). Garde VIE-02 (v58) : sans PresentationSource
/// (contrôle déconnecté de l'arbre, retrait du parent en cours),
/// PointToScreen lèverait — on ne démarre pas le suivi et on
/// laisse passer le LayoutUpdated ; au Unloaded, on désabonne et
/// on ferme proprement via le callback du contrôle (IsDropDownOpen
/// à faux : l'événement de fermeture part comme une fermeture
/// normale, pas de popup orphelin).
///
/// Variantes, sans changement de comportement :
/// - Popup suivi (AutoComplete, ColorPicker, ComboBox,
///   SearchBox, TimePicker) : constructeur (owner, getPopup,
///   fermer). Les effets de bord d'ouverture/fermeture propres
///   à chaque contrôle (focus, surlignage, filtre, hex) restent
///   dans leurs handlers Opened/Closed, dans le même ordre
///   qu'avant : DemarrerSuivi/ArreterSuivi remplacent seulement
///   le bloc garde + abonnement.
/// - Fermeture seule (DatePicker) : suivrePosition = false. Ce
///   contrôle n'a jamais eu de suivi LayoutUpdated (voir son
///   commentaire v58) ; le helper ne fait que fermer au Unloaded.
/// - Hôte suivi (Toast) : constructeur (owner, repositionner,
///   suiviAutorise, auDechargement). Pas de Popup : le toast se
///   déplace par RenderTransform vers le coin de son hôte ; le
///   helper tient l'abonnement LayoutUpdated et appelle le
///   repositionnement du contrôle (qui garde ses gardes
///   PresentationSource/try-catch). DemarrerSuivi repositionne
///   tout de suite, comme le faisait DemarrerSuiviHote.
/// </summary>
internal sealed class PopupFollowHelper
{
    private readonly FrameworkElement _owner;
    private readonly Func<Popup?>? _getPopup;
    private readonly Action? _fermerAuDechargement;
    private readonly Action? _repositionner;
    private readonly Func<bool>? _suiviAutorise;
    private readonly bool _suivrePosition;
    private Point _dernierePosition;
    private bool _suiviActif;
    private bool _attache;

    /// <summary>Mode Popup : suivi de position + fermeture au déchargement.</summary>
    internal PopupFollowHelper(
        FrameworkElement owner,
        Func<Popup?> getPopup,
        Action fermerAuDechargement,
        bool suivrePosition = true)
    {
        _owner = owner;
        _getPopup = getPopup;
        _fermerAuDechargement = fermerAuDechargement;
        _suivrePosition = suivrePosition;
    }

    /// <summary>Mode hôte (Toast) : repositionnement personnalisé sur LayoutUpdated.</summary>
    internal PopupFollowHelper(
        FrameworkElement owner,
        Action repositionner,
        Func<bool> suiviAutorise,
        Action auDechargement)
    {
        _owner = owner;
        _repositionner = repositionner;
        _suiviAutorise = suiviAutorise;
        _fermerAuDechargement = auDechargement;
        _suivrePosition = true;
    }

    /// <summary>Le suivi LayoutUpdated est-il actif ?</summary>
    internal bool SuiviActif => _suiviActif;

    /// <summary>
    /// Branche la fermeture au déchargement (une fois, depuis le
    /// constructeur du contrôle). Le helper vit aussi longtemps
    /// que le contrôle : rien à désabonner.
    /// </summary>
    internal void Attacher()
    {
        if (_attache) return;
        _attache = true;
        _owner.Unloaded += OnUnloaded;
    }

    /// <summary>
    /// Démarre le suivi (Popup ouvert / hôte à suivre). Mode
    /// Popup : garde VIE-02, capture de la position, abonnement
    /// unique (ré-ouvert sans fermeture : position recapturée,
    /// comme le -= / += d'avant). Mode hôte : abonnement puis
    /// repositionnement immédiat.
    /// </summary>
    internal void DemarrerSuivi()
    {
        if (!_suivrePosition) return;
        if (_repositionner != null)
        {
            if (_suiviActif) return;
            if (_suiviAutorise != null && !_suiviAutorise()) return;
            _suiviActif = true;
            _owner.LayoutUpdated += SuivreCible;
            _repositionner();
            return;
        }
        if (PresentationSource.FromVisual(_owner) == null) return;
        _dernierePosition = _owner.PointToScreen(new Point(0, 0));
        if (!_suiviActif)
        {
            _suiviActif = true;
            _owner.LayoutUpdated += SuivreCible;
        }
    }

    /// <summary>
    /// Arrête le suivi (Popup fermé / hôte abandonné). Retourne
    /// vrai si le suivi était actif. Idempotent.
    /// </summary>
    internal bool ArreterSuivi()
    {
        if (!_suiviActif) return false;
        _suiviActif = false;
        _owner.LayoutUpdated -= SuivreCible;
        return true;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ArreterSuivi();
        _fermerAuDechargement?.Invoke();
    }

    private void SuivreCible(object? sender, EventArgs e)
    {
        if (_repositionner != null)
        {
            _repositionner();
            return;
        }
        Popup? popup = _getPopup?.Invoke();
        if (popup == null || !popup.IsOpen) return;
        // Garde VIE-02 (v58) : déconnecté de l'arbre (retrait du
        // parent en cours), PointToScreen lèverait — on laisse
        // passer ce LayoutUpdated, la fermeture au Unloaded suit.
        if (PresentationSource.FromVisual(_owner) == null) return;

        Point position = _owner.PointToScreen(new Point(0, 0));
        if (position != _dernierePosition)
        {
            _dernierePosition = position;
            // Force le Popup à se repositionner sous son champ : on
            // bouge le décalage de 1 px puis on le remet (sans clignotement).
            double decalage = popup.HorizontalOffset;
            popup.HorizontalOffset = decalage + 1;
            popup.HorizontalOffset = decalage;
        }
    }
}

/// <summary>
/// Ancrage de popup partagé (nouveau v59, Lot 2A) : la
/// généralisation de CiblePopup du RichTextBox (v57/v58). Le
/// bouton préféré n'est utilisable comme PlacementTarget que
/// s'il vit encore dans son conteneur visible : un bouton
/// relégué dans le menu hamburger (popup de débordement fermée)
/// n'a pas de source de présentation, et une popup ancrée sur
/// lui s'ouvrait hors de portée. Sinon, le premier repli non
/// nul gagne (le hamburger, toujours dans l'arbre principal
/// quand un débordement existe). Les autres popups de la
/// librairie (Combo, AutoComplete, Search, ColorPicker, Time,
/// Date) s'ancrent sur le contrôle lui-même, qui ne déménage
/// jamais dans un autre conteneur : ce helper n'y changerait
/// rien et n'y est pas appliqué (voir le rapport Lot 2A).
/// </summary>
internal static class PopupAnchorHelper
{
    /// <summary>
    /// Cible d'ancrage : preferee si elle est enfant directe de
    /// conteneur (donc dans l'arbre principal visible), sinon le
    /// premier repli non nul, sinon null (l'appelant retombe sur
    /// lui-même).
    /// </summary>
    internal static FrameworkElement? ChoisirCible(
        FrameworkElement? preferee, Panel? conteneur, params FrameworkElement?[] replis)
    {
        if (preferee != null && conteneur != null && conteneur.Children.Contains(preferee))
            return preferee;
        foreach (FrameworkElement? repli in replis)
        {
            if (repli != null) return repli;
        }
        return null;
    }
}

/// <summary>
/// Table de chaînes partagée (nouveau v59, Lot 2A) : les textes
/// embarqués FR/EN/DE/ES de RichTextBoxCustom, ColorPickerCustom
/// et FilePickerCustom, fusionnés en un seul registre clé -> texte
/// (les clés sont déjà préfixées par contrôle : RichTextBox_*,
/// ColorPicker_*, FilePicker_*). Avant, chaque contrôle portait
/// ses quatre dictionnaires et sa copie de TexteLangue ; la
/// résolution (quelle table) vivait déjà dans LanguageResolver.
/// Ici on décide aussi QUEL texte : même table choisie, même
/// repli (clé absente -> le repli anglais du site d'appel, jamais
/// la table anglaise en douce), textes caractère pour caractère
/// identiques aux tables v58 (prouvé par script contre la
/// baseline). Hors fr/de/es, la table anglaise gagne (repli
/// anglais d'office, Samuel 2026-12-01).
/// </summary>
internal static class StringTable
{
    private static readonly Dictionary<string, string> Fr = new()
    {
        { "RichTextBox_Toolbar_Font", "Police" },
        { "RichTextBox_Toolbar_Size", "Taille" },
        { "RichTextBox_Toolbar_Bold", "Gras" },
        { "RichTextBox_Toolbar_Italic", "Italique" },
        { "RichTextBox_Toolbar_Underline", "Souligné" },
        { "RichTextBox_Toolbar_Strikethrough", "Barré" },
        { "RichTextBox_Toolbar_TextColor", "Couleur du texte" },
        { "RichTextBox_Toolbar_Highlight", "Surligneur" },
        { "RichTextBox_Toolbar_HighlightPalette", "Choisir la couleur du surligneur" },
        { "RichTextBox_Toolbar_TextColorPalette", "Choisir la couleur du texte" },
        { "RichTextBox_Toolbar_AlignLeft", "Aligner à gauche" },
        { "RichTextBox_Toolbar_AlignCenter", "Centrer" },
        { "RichTextBox_Toolbar_AlignRight", "Aligner à droite" },
        { "RichTextBox_Toolbar_Justify", "Justifier" },
        { "RichTextBox_Toolbar_Bullets", "Puces" },
        { "RichTextBox_Toolbar_Numbering", "Numérotation" },
        { "RichTextBox_Toolbar_Undo", "Annuler" },
        { "RichTextBox_Toolbar_Redo", "Rétablir" },
        { "RichTextBox_Toolbar_ClearFormatting", "Effacer la mise en forme" },
        { "RichTextBox_Toolbar_MoreTools", "Plus d'outils" },
        { "RichTextBox_Toolbar_Search", "Rechercher" },
        { "RichTextBox_Toolbar_Markdown", "Source ⇄ Aperçu" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Basculer entre la source et l'aperçu" },
        { "RichTextBox_Search_Title", "Rechercher dans le texte" },
        { "RichTextBox_Search_Next", "Suivant" },
        { "RichTextBox_Search_Previous", "Précédent" },
        { "RichTextBox_Search_NotFound", "Introuvable" },
        { "RichTextBox_StatusBar", "{0} mots · {1} caractères" },
        { "RichTextBox_BlockEdit_Tooltip", "Source Markdown — Échap annule, Ctrl+Entrée confirme" },
        { "ColorPicker_NoColor", "Aucune couleur" },
        { "ColorPicker_Copy", "Copier" },
        { "ColorPicker_Copied", "Copié !" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "V" },
        { "ColorPicker_Channel_Blue", "B" },
        { "FilePicker_Button_Browse", "Parcourir…" },
        { "FilePicker_Dialog_Title", "Choisir un fichier" },
        { "FilePicker_Dialog_FilterAllFiles", "Tous les fichiers" },
        { "FilePicker_Watermark_NoFile", "Aucun fichier choisi" },
    };

    private static readonly Dictionary<string, string> En = new()
    {
        { "RichTextBox_Toolbar_Font", "Font" },
        { "RichTextBox_Toolbar_Size", "Size" },
        { "RichTextBox_Toolbar_Bold", "Bold" },
        { "RichTextBox_Toolbar_Italic", "Italic" },
        { "RichTextBox_Toolbar_Underline", "Underline" },
        { "RichTextBox_Toolbar_Strikethrough", "Strikethrough" },
        { "RichTextBox_Toolbar_TextColor", "Text color" },
        { "RichTextBox_Toolbar_Highlight", "Highlight" },
        { "RichTextBox_Toolbar_HighlightPalette", "Choose highlight color" },
        { "RichTextBox_Toolbar_TextColorPalette", "Choose text color" },
        { "RichTextBox_Toolbar_AlignLeft", "Align left" },
        { "RichTextBox_Toolbar_AlignCenter", "Align center" },
        { "RichTextBox_Toolbar_AlignRight", "Align right" },
        { "RichTextBox_Toolbar_Justify", "Justify" },
        { "RichTextBox_Toolbar_Bullets", "Bullets" },
        { "RichTextBox_Toolbar_Numbering", "Numbering" },
        { "RichTextBox_Toolbar_Undo", "Undo" },
        { "RichTextBox_Toolbar_Redo", "Redo" },
        { "RichTextBox_Toolbar_ClearFormatting", "Clear formatting" },
        { "RichTextBox_Toolbar_MoreTools", "More tools" },
        { "RichTextBox_Toolbar_Search", "Search" },
        { "RichTextBox_Toolbar_Markdown", "Source ⇄ Preview" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Switch between source and preview" },
        { "RichTextBox_Search_Title", "Search in the text" },
        { "RichTextBox_Search_Next", "Next" },
        { "RichTextBox_Search_Previous", "Previous" },
        { "RichTextBox_Search_NotFound", "Not found" },
        { "RichTextBox_StatusBar", "{0} words · {1} characters" },
        { "RichTextBox_BlockEdit_Tooltip", "Markdown source — Esc cancels, Ctrl+Enter confirms" },
        { "ColorPicker_NoColor", "No color" },
        { "ColorPicker_Copy", "Copy" },
        { "ColorPicker_Copied", "Copied!" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "G" },
        { "ColorPicker_Channel_Blue", "B" },
        { "FilePicker_Button_Browse", "Browse…" },
        { "FilePicker_Dialog_Title", "Choose a file" },
        { "FilePicker_Dialog_FilterAllFiles", "All files" },
        { "FilePicker_Watermark_NoFile", "No file selected" },
    };

    private static readonly Dictionary<string, string> De = new()
    {
        { "RichTextBox_Toolbar_Font", "Schriftart" },
        { "RichTextBox_Toolbar_Size", "Größe" },
        { "RichTextBox_Toolbar_Bold", "Fett" },
        { "RichTextBox_Toolbar_Italic", "Kursiv" },
        { "RichTextBox_Toolbar_Underline", "Unterstrichen" },
        { "RichTextBox_Toolbar_Strikethrough", "Durchgestrichen" },
        { "RichTextBox_Toolbar_TextColor", "Textfarbe" },
        { "RichTextBox_Toolbar_Highlight", "Hervorheben" },
        { "RichTextBox_Toolbar_HighlightPalette", "Farbe der Markierung wählen" },
        { "RichTextBox_Toolbar_TextColorPalette", "Textfarbe wählen" },
        { "RichTextBox_Toolbar_AlignLeft", "Linksbündig" },
        { "RichTextBox_Toolbar_AlignCenter", "Zentriert" },
        { "RichTextBox_Toolbar_AlignRight", "Rechtsbündig" },
        { "RichTextBox_Toolbar_Justify", "Blocksatz" },
        { "RichTextBox_Toolbar_Bullets", "Aufzählungszeichen" },
        { "RichTextBox_Toolbar_Numbering", "Nummerierung" },
        { "RichTextBox_Toolbar_Undo", "Rückgängig" },
        { "RichTextBox_Toolbar_Redo", "Wiederholen" },
        { "RichTextBox_Toolbar_ClearFormatting", "Formatierung löschen" },
        { "RichTextBox_Toolbar_MoreTools", "Weitere Werkzeuge" },
        { "RichTextBox_Toolbar_Search", "Suchen" },
        { "RichTextBox_Toolbar_Markdown", "Quelle ⇄ Vorschau" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Zwischen Quelle und Vorschau wechseln" },
        { "RichTextBox_Search_Title", "Im Text suchen" },
        { "RichTextBox_Search_Next", "Weiter" },
        { "RichTextBox_Search_Previous", "Zurück" },
        { "RichTextBox_Search_NotFound", "Nicht gefunden" },
        { "RichTextBox_StatusBar", "{0} Wörter · {1} Zeichen" },
        { "RichTextBox_BlockEdit_Tooltip", "Markdown-Quelle — Esc bricht ab, Strg+Eingabe bestätigt" },
        { "ColorPicker_NoColor", "Keine Farbe" },
        { "ColorPicker_Copy", "Kopieren" },
        { "ColorPicker_Copied", "Kopiert!" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "G" },
        { "ColorPicker_Channel_Blue", "B" },
        { "FilePicker_Button_Browse", "Durchsuchen…" },
        { "FilePicker_Dialog_Title", "Datei auswählen" },
        { "FilePicker_Dialog_FilterAllFiles", "Alle Dateien" },
        { "FilePicker_Watermark_NoFile", "Keine Datei ausgewählt" },
    };

    private static readonly Dictionary<string, string> Es = new()
    {
        { "RichTextBox_Toolbar_Font", "Fuente" },
        { "RichTextBox_Toolbar_Size", "Tamaño" },
        { "RichTextBox_Toolbar_Bold", "Negrita" },
        { "RichTextBox_Toolbar_Italic", "Cursiva" },
        { "RichTextBox_Toolbar_Underline", "Subrayado" },
        { "RichTextBox_Toolbar_Strikethrough", "Tachado" },
        { "RichTextBox_Toolbar_TextColor", "Color del texto" },
        { "RichTextBox_Toolbar_Highlight", "Resaltar" },
        { "RichTextBox_Toolbar_HighlightPalette", "Elegir color de resaltado" },
        { "RichTextBox_Toolbar_TextColorPalette", "Elegir color de texto" },
        { "RichTextBox_Toolbar_AlignLeft", "Alinear a la izquierda" },
        { "RichTextBox_Toolbar_AlignCenter", "Centrar" },
        { "RichTextBox_Toolbar_AlignRight", "Alinear a la derecha" },
        { "RichTextBox_Toolbar_Justify", "Justificar" },
        { "RichTextBox_Toolbar_Bullets", "Viñetas" },
        { "RichTextBox_Toolbar_Numbering", "Numeración" },
        { "RichTextBox_Toolbar_Undo", "Deshacer" },
        { "RichTextBox_Toolbar_Redo", "Rehacer" },
        { "RichTextBox_Toolbar_ClearFormatting", "Borrar formato" },
        { "RichTextBox_Toolbar_MoreTools", "Más herramientas" },
        { "RichTextBox_Toolbar_Search", "Buscar" },
        { "RichTextBox_Toolbar_Markdown", "Fuente ⇄ Vista previa" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Cambiar entre fuente y vista previa" },
        { "RichTextBox_Search_Title", "Buscar en el texto" },
        { "RichTextBox_Search_Next", "Siguiente" },
        { "RichTextBox_Search_Previous", "Anterior" },
        { "RichTextBox_Search_NotFound", "No encontrado" },
        { "RichTextBox_StatusBar", "{0} palabras · {1} caracteres" },
        { "RichTextBox_BlockEdit_Tooltip", "Fuente Markdown — Esc cancela, Ctrl+Enter confirma" },
        { "ColorPicker_NoColor", "Sin color" },
        { "ColorPicker_Copy", "Copiar" },
        { "ColorPicker_Copied", "¡Copiado!" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "V" },
        { "ColorPicker_Channel_Blue", "A" },
        { "FilePicker_Button_Browse", "Examinar…" },
        { "FilePicker_Dialog_Title", "Elegir un archivo" },
        { "FilePicker_Dialog_FilterAllFiles", "Todos los archivos" },
        { "FilePicker_Watermark_NoFile", "Ningún archivo seleccionado" },
    };

    /// <summary>
    /// Table des textes pour une clé de table ("fr"/"de"/"es",
    /// tout le reste -> anglais). La table retournée est partagée :
    /// ne pas la modifier.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> Table(string tableKey)
    {
        return tableKey switch
        {
            "fr" => Fr,
            "de" => De,
            "es" => Es,
            _ => En,
        };
    }

    /// <summary>
    /// Texte d'une clé dans la table demandée ; clé absente ->
    /// repliAnglais (le texte anglais du site d'appel, comme
    /// avant la fusion : la table anglaise n'est PAS consultée en
    /// second, un texte manquant dans une langue reste visible
    /// comme repli explicite plutôt que masqué).
    /// </summary>
    internal static string Resolve(string tableKey, string cle, string repliAnglais)
    {
        return Table(tableKey).TryGetValue(cle, out string? valeur) ? valeur : repliAnglais;
    }

    /// <summary>
    /// Texte d'une clé dans la langue effective (UiLanguage,
    /// sinon Language héritée) : LanguageResolver choisit la
    /// table, Resolve choisit le texte.
    /// </summary>
    internal static string Get(string cle, string repliAnglais, string? uiLanguage, string? inheritedTag)
    {
        return Resolve(LanguageResolver.ResolveTableKey(uiLanguage, inheritedTag), cle, repliAnglais);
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
/// Helpers SecureString partagés par PasswordBoxCustom et
/// PasswordRevealCustom (v59, lot 3 — alignement sur le
/// PasswordBox de WPF). Logique pure : création (null = vide),
/// égalité sans matérialiser de chaîne (tampons BSTR effacés),
/// copie défensive, préfixe borné. Aucune valeur n'est jamais
/// journalisée ici.
/// </summary>
internal static class SecurePasswordHelper
{
    // Crée un SecureString depuis une chaîne (null = vide). La
    // chaîne source reste celle de l'appelant : inévitable à
    // cette frontière, documentée sur Password.
    internal static SecureString CreerSecureString(string? valeur)
    {
        SecureString securise = new();
        if (valeur != null)
        {
            foreach (char c in valeur) securise.AppendChar(c);
        }
        return securise;
    }

    // Égalité de deux SecureString sans créer de chaîne : les
    // tampons BSTR sont comparés caractère par caractère puis
    // effacés (ZeroFreeBSTR). Logique pure, extraite en console.
    internal static bool SecureStringsEgaux(SecureString a, SecureString b)
    {
        if (a.Length != b.Length) return false;
        if (a.Length == 0) return true;
        IntPtr tamponA = Marshal.SecureStringToBSTR(a);
        IntPtr tamponB = Marshal.SecureStringToBSTR(b);
        try
        {
            for (int i = 0; i < a.Length; i++)
            {
                if (Marshal.ReadInt16(tamponA, i * 2) != Marshal.ReadInt16(tamponB, i * 2))
                    return false;
            }
            return true;
        }
        finally
        {
            Marshal.ZeroFreeBSTR(tamponA);
            Marshal.ZeroFreeBSTR(tamponB);
        }
    }

    // Copie défensive : nouveau SecureString, mêmes caractères,
    // tampon intermédiaire effacé. Logique pure, extraite.
    internal static SecureString CopierSecureString(SecureString source)
    {
        SecureString copie = new();
        if (source.Length == 0) return copie;
        IntPtr tampon = Marshal.SecureStringToBSTR(source);
        try
        {
            for (int i = 0; i < source.Length; i++)
                copie.AppendChar((char)Marshal.ReadInt16(tampon, i * 2));
            return copie;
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
