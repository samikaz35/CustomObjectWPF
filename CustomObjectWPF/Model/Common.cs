// CustomObjectWPF — Common — helpers et converters partagés

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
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

        target.Effect = new DropShadowEffect
        {
            BlurRadius = radius,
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
        if (racine == null) return null;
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
    /// Fait défiler scroll de 3 lignes par cran de molette (le pas
    /// standard de WPF, WheelScrollLines), sans dépasser les bouts.
    /// Met e.Handled = true quand on a défilé. Delta = 0 ou scroll
    /// déjà en haut / en bas : ne fait rien (la page derrière peut
    /// défiler). Molette haute résolution : un cran minimum.
    /// </summary>
    public static void ScrollInnerList(ScrollViewer scroll, MouseWheelEventArgs e)
    {
        if (e.Delta == 0) return;
        if (e.Delta > 0 && scroll.VerticalOffset <= 0) return;
        if (e.Delta < 0 && scroll.VerticalOffset >= scroll.ScrollableHeight) return;

        int crans = Math.Abs(e.Delta) / 120;
        if (crans == 0) crans = 1; // molette haute résolution : un cran minimum
        int lignes = crans * SystemParameters.WheelScrollLines;
        if (lignes <= 0) lignes = 3;
        for (int i = 0; i < lignes; i++)
        {
            if (e.Delta > 0) scroll.LineUp();
            else scroll.LineDown();
        }
        e.Handled = true;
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
/// NOTE : les pinceaux par défaut ne sont pas gelés (Freeze),
/// comme partout ailleurs dans ce fichier (cf. §14 du cahier).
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
            Background = new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35)),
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
        badge.Background = background ?? new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35));
        badge.BorderBrush = borderBrush ?? Media.Brushes.White;
        badge.BorderThickness = borderThickness;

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
    /// Place la pastille sur le coin choisi. La pastille est
    /// centrée sur le coin : elle dépasse de 10 px (la moitié
    /// d'une pastille standard d'environ 20 px de haut), via une
    /// marge négative — une Grid ne rogne pas ses enfants, donc
    /// rien n'est coupé. extraOffset (défaut 0) éloigne la pastille
    /// du coin de quelques px de plus (ex. : Rating). badge null :
    /// ne fait rien.
    /// </summary>
    public static void PositionBadge(Controls.Border badge, BadgePosition position, double extraOffset = 0)
    {
        if (badge == null) return;

        switch (position)
        {
            case BadgePosition.TopLeft:
                badge.HorizontalAlignment = HorizontalAlignment.Left;
                badge.VerticalAlignment = VerticalAlignment.Top;
                badge.Margin = new Thickness(-10 - extraOffset, -10 - extraOffset, 0, 0);
                break;
            case BadgePosition.BottomRight:
                badge.HorizontalAlignment = HorizontalAlignment.Right;
                badge.VerticalAlignment = VerticalAlignment.Bottom;
                badge.Margin = new Thickness(0, 0, -10 - extraOffset, -10 - extraOffset);
                break;
            case BadgePosition.BottomLeft:
                badge.HorizontalAlignment = HorizontalAlignment.Left;
                badge.VerticalAlignment = VerticalAlignment.Bottom;
                badge.Margin = new Thickness(-10 - extraOffset, 0, 0, -10 - extraOffset);
                break;
            default: // TopRight
                badge.HorizontalAlignment = HorizontalAlignment.Right;
                badge.VerticalAlignment = VerticalAlignment.Top;
                badge.Margin = new Thickness(0, -10 - extraOffset, -10 - extraOffset, 0);
                break;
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
