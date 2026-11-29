// CustomObjectWPF — BadgeCustom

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
/// Coin de la pastille (comme Visibility en WPF : des options
/// prédéfinies, pas du texte libre). TopRight = en haut à droite
/// (défaut, le coin classique d'un badge de notification).
/// </summary>
public enum BadgePosition
{
    TopRight,    // En haut à droite (défaut)
    TopLeft,     // En haut à gauche
    BottomRight, // En bas à droite (ex. : le point « en ligne » d'un avatar)
    BottomLeft   // En bas à gauche
}

/// <summary>
/// Petite pastille en surimpression sur un autre élément : un chiffre
/// sur une cloche (3 notifications non lues), un point vert sur un
/// avatar (en ligne), une étiquette « Nouveau » sur une carte, un
/// nombre sur un panier. BadgeText vide = simple point (sans texte).
/// La pastille est centrée sur le coin choisi : elle dépasse de 10 px
/// (la moitié d'une pastille standard d'environ 20 px).
///
/// Classe de base (RA4.1) : ContentControl. Content est HÉRITÉ :
/// c'est l'élément enveloppé (bouton, carte, image...), pas besoin
/// d'une nouvelle propriété — comme CardCustom qui hérite aussi
/// son Content. WPF n'a pas de contrôle de badge, donc on part de
/// ContentControl et on dessine la pastille en surimpression.
///
/// DÉFAUTS NON NEUTRES, VOLONTAIRES (exception à RA5.1, tranchée
/// pour la v37) : BadgeBackground = rouge vif (#FFE53935) et
/// BadgeForeground = blanc. C'est LE look attendu d'un badge de
/// notification — un défaut neutre (transparent / gris) rendrait
/// la pastille invisible, donc le contrôle ne servirait à rien
/// tel quel. Rouge vif + blanc reste lisible sur fond clair ET
/// sur fond sombre. Un Style ou une valeur en XAML reprend le
/// dessus normalement (c'est un défaut de métadonnées, pas une
/// valeur locale).
///
/// NOTE — pas de Néon (RA4.5.a) : une pastille n'a pas besoin de
/// lueur, c'est volontaire, pas un oubli. Pas de CornerRadius sur
/// le contrôle lui-même (RA4.5.a) : le contrôle n'a pas de
/// rectangle visible (il est transparent, il enveloppe juste son
/// contenu) — les coins, c'est BadgeCornerRadius, sur la pastille.
/// Pas de Watermark (RA4.5) : il n'y a pas de texte à saisir.
/// Background / BorderBrush / BorderThickness DU CONTRÔLE ne sont
/// pas utilisés (pas de bordure autour du contenu) : c'est la
/// pastille qui a ses propres BadgeBackground / BadgeBorderBrush /
/// BadgeBorderThickness.
/// La pastille ne capte pas les clics (IsHitTestVisible = false) :
/// un clic sur le coin de la pastille clique l'élément enveloppé.
///
/// Utilisation de base (XAML) :
///   <custom:BadgeCustom BadgeText="3">
///       <Button Content="Messages" Width="120" Height="40" />
///   </custom:BadgeCustom>
///   <custom:BadgeCustom BadgeText="">
///       <Ellipse Width="48" Height="48" Fill="SteelBlue" />
///   </custom:BadgeCustom> <!-- point seul, sans texte -->
/// En code : monBadge.BadgeText = "7";
/// </summary>
public class BadgeCustom : ContentControl
{
    #region Dependency Properties

    /// <summary>
    /// Le texte de la pastille (ex. : "3", "99+", "Nouveau").
    /// Vide (défaut) = simple point, sans texte (ex. : le point
    /// vert « en ligne » sur un avatar). Un BadgeText vide met la
    /// pastille en mode point : 12 x 12 px, sans Padding.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(BadgeCustom),
            new PropertyMetadata(string.Empty, OnBadgeTextChanged));

    private static void OnBadgeTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is BadgeCustom control) control.RefreshBadgeMode();
    }

    /// <summary>
    /// Fond de la pastille. Défaut : rouge vif (#FFE53935, gelé).
    /// Volontairement non neutre (voir le commentaire de la classe) :
    /// c'est le look attendu d'un badge, lisible sur fond clair et
    /// sur fond sombre. null = transparent (pastille invisible,
    /// sauf son texte et sa bordure).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(BadgeCustom),
            new PropertyMetadata(CreateDefaultBadgeBackground()));

    // Le pinceau du défaut est gelé (Freeze) : il est partagé par
    // toutes les pastilles, on ne veut pas qu'un code le modifie
    // pour tout le monde (cf. section 14 du cahier : les Freeze()
    // manquants sont repoussés ailleurs, mais ici on le fait).
    private static Brush CreateDefaultBadgeBackground()
    {
        var brush = new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Couleur du texte de la pastille. Défaut : blanc (lisible sur
    /// le rouge vif par défaut, sur fond clair comme sur fond sombre).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(BadgeCustom),
            new PropertyMetadata(Media.Brushes.White));

    /// <summary>
    /// Le coin où se pose la pastille. Défaut : TopRight (en haut à
    /// droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(BadgeCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePositionChanged));

    private static void OnBadgePositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is BadgeCustom control) control.RefreshBadgePosition();
    }

    /// <summary>
    /// Coins de la pastille. Défaut : 1000 partout = pilule (ronde
    /// pour un chiffre, ovale pour un mot comme « Nouveau »). 0 =
    /// pastille carrée, 6 = coins légèrement arrondis.
    /// </summary>
    public static readonly DependencyProperty BadgeCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(BadgeCornerRadius),
            typeof(CornerRadius),
            typeof(BadgeCustom),
            new PropertyMetadata(new CornerRadius(1000)));

    /// <summary>
    /// Taille du texte de la pastille, en px. Défaut : 11 (petit,
    /// comme une pastille de notification).
    /// </summary>
    public static readonly DependencyProperty BadgeFontSizeProperty =
        DependencyProperty.Register(
            nameof(BadgeFontSize),
            typeof(double),
            typeof(BadgeCustom),
            new PropertyMetadata(11.0));

    /// <summary>
    /// Graisse du texte de la pastille. Défaut : Bold (en petit,
    /// le gras reste lisible — un chiffre fin de 11 px se lit mal).
    /// </summary>
    public static readonly DependencyProperty BadgeFontWeightProperty =
        DependencyProperty.Register(
            nameof(BadgeFontWeight),
            typeof(FontWeight),
            typeof(BadgeCustom),
            new PropertyMetadata(FontWeights.Bold));

    /// <summary>
    /// Marge intérieure de la pastille (l'espace entre le texte et
    /// le bord). Défaut : 6 à gauche / droite, 2 en haut / bas
    /// (une pastille « 3 » fait environ 20 px de haut). En mode
    /// point (BadgeText vide), le Padding est forcé à 0, le temps
    /// du mode point — la valeur revient dès qu'on remet du texte
    /// (la valeur locale est effacée, le binding reprend).
    /// </summary>
    public static readonly DependencyProperty BadgePaddingProperty =
        DependencyProperty.Register(
            nameof(BadgePadding),
            typeof(Thickness),
            typeof(BadgeCustom),
            new PropertyMetadata(new Thickness(6, 2, 6, 2), OnBadgePaddingChanged));

    private static void OnBadgePaddingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is BadgeCustom control) control.RefreshBadgeMode();
    }

    /// <summary>
    /// Couleur de la bordure de la pastille. Défaut : null = pas de
    /// bordure. Ex. : blanc, pour détacher une pastille rouge d'un
    /// fond rouge (ou d'une photo).
    /// </summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(BadgeCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Épaisseur de la bordure de la pastille. Défaut : 0 = pas de
    /// bordure (même si BadgeBorderBrush est posée, une épaisseur
    /// à 0 ne dessine rien — comme RatingCustom en v33).
    /// </summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(BadgeCustom),
            new PropertyMetadata(new Thickness(0)));

    #endregion

    #region Propriétés

    public string BadgeText
    {
        get => (string)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public Brush BadgeBackground
    {
        get => (Brush)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    public Brush BadgeForeground
    {
        get => (Brush)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    public CornerRadius BadgeCornerRadius
    {
        get => (CornerRadius)GetValue(BadgeCornerRadiusProperty);
        set => SetValue(BadgeCornerRadiusProperty, value);
    }

    public double BadgeFontSize
    {
        get => (double)GetValue(BadgeFontSizeProperty);
        set => SetValue(BadgeFontSizeProperty, value);
    }

    public FontWeight BadgeFontWeight
    {
        get => (FontWeight)GetValue(BadgeFontWeightProperty);
        set => SetValue(BadgeFontWeightProperty, value);
    }

    public Thickness BadgePadding
    {
        get => (Thickness)GetValue(BadgePaddingProperty);
        set => SetValue(BadgePaddingProperty, value);
    }

    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    #endregion

    #region Constructeur

    public BadgeCustom()
    {
        Template = BuildTemplate();
        // Pas de Background posé : le contrôle est transparent, il
        // enveloppe juste son contenu. Le fond, c'est celui de la
        // pastille (BadgeBackground), pas celui du contrôle.
        // Pas de Foreground posé non plus : le contenu enveloppé
        // hérite la couleur de la fenêtre comme avant, et le texte
        // de la pastille a son propre BadgeForeground.
    }

    #endregion

    #region Template

    // Les deux parties nommées du template. Null tant que le
    // template n'est pas appliqué (RA6.4) : les Refresh* se
    // protègent avec un null check et OnApplyTemplate les rappelle
    // avec les valeurs actuelles (RA6.2).
    private Border? _badgeBorder;
    private TextBlock? _badgeTextBlock;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _badgeBorder = Template.FindName("badgeBorder", this) as Border;
        _badgeTextBlock = Template.FindName("badgeText", this) as TextBlock;
        RefreshBadgePosition();
        RefreshBadgeMode();
    }

    // La pastille est centrée sur le coin choisi : elle dépasse de
    // 10 px de chaque côté du coin (la moitié d'une pastille
    // standard d'environ 20 px de haut). La marge négative ne
    // coupe rien : une Grid ne rogne pas ses enfants.
    private void RefreshBadgePosition()
    {
        if (_badgeBorder == null) return;

        switch (BadgePosition)
        {
            case BadgePosition.TopLeft:
                _badgeBorder.HorizontalAlignment = HorizontalAlignment.Left;
                _badgeBorder.VerticalAlignment = VerticalAlignment.Top;
                _badgeBorder.Margin = new Thickness(-10, -10, 0, 0);
                break;
            case BadgePosition.BottomRight:
                _badgeBorder.HorizontalAlignment = HorizontalAlignment.Right;
                _badgeBorder.VerticalAlignment = VerticalAlignment.Bottom;
                _badgeBorder.Margin = new Thickness(0, 0, -10, -10);
                break;
            case BadgePosition.BottomLeft:
                _badgeBorder.HorizontalAlignment = HorizontalAlignment.Left;
                _badgeBorder.VerticalAlignment = VerticalAlignment.Bottom;
                _badgeBorder.Margin = new Thickness(-10, 0, 0, -10);
                break;
            default: // TopRight
                _badgeBorder.HorizontalAlignment = HorizontalAlignment.Right;
                _badgeBorder.VerticalAlignment = VerticalAlignment.Top;
                _badgeBorder.Margin = new Thickness(0, -10, -10, 0);
                break;
        }
    }

    // Mode point (BadgeText vide) ou mode texte. En mode point, la
    // pastille devient un rond de 12 x 12 px sans Padding ; en mode
    // texte, on efface les valeurs locales (ClearValue) pour que le
    // template reprenne : MinWidth / MinHeight 20 (valeurs du
    // template) et Padding = BadgePadding (binding du template).
    // Sans le ClearValue, la valeur locale posée en mode point
    // bloquerait le binding — même piège que le point du
    // RadioButton en v27 (valeur locale qui bat le trigger, RA6.5).
    private void RefreshBadgeMode()
    {
        if (_badgeBorder == null || _badgeTextBlock == null) return;

        bool pointSeul = string.IsNullOrEmpty(BadgeText);
        _badgeTextBlock.Visibility = pointSeul ? Visibility.Collapsed : Visibility.Visible;

        if (pointSeul)
        {
            _badgeBorder.MinWidth = 12;
            _badgeBorder.MinHeight = 12;
            _badgeBorder.Padding = new Thickness(0);
        }
        else
        {
            _badgeBorder.ClearValue(Border.MinWidthProperty);
            _badgeBorder.ClearValue(Border.MinHeightProperty);
            _badgeBorder.ClearValue(Border.PaddingProperty);
        }
    }

    private Controls.ControlTemplate BuildTemplate()
    {
        FrameworkElementFactory grid = new(typeof(Controls.Grid));

        // Le contenu enveloppé : Content est hérité de ContentControl,
        // comme dans CardCustom (même binding, même présentateur).
        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding(nameof(Content))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        // La pastille, par-dessus le contenu (ajoutée après, donc
        // au-dessus en Z). Elle ne capte pas les clics : un clic sur
        // son coin clique l'élément enveloppé (RA7.1 : la zone
        // cliquable, c'est tout le contenu, pas la pastille).
        FrameworkElementFactory badge = new(typeof(Controls.Border));
        badge.Name = "badgeBorder";
        badge.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(BadgeBackground))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        badge.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BadgeBorderBrush))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        badge.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BadgeBorderThickness))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        badge.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(BadgeCornerRadius))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        badge.SetBinding(
            Controls.Border.PaddingProperty,
            new WPF.Data.Binding(nameof(BadgePadding))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        // Taille minimum en mode texte : une pastille « 3 » fait au
        // moins 20 x 20 px (un rond propre). En mode point, le code
        // passe à 12 x 12 (voir RefreshBadgeMode).
        badge.SetValue(FrameworkElement.MinWidthProperty, 20.0);
        badge.SetValue(FrameworkElement.MinHeightProperty, 20.0);
        badge.SetValue(UIElement.IsHitTestVisibleProperty, false);

        FrameworkElementFactory badgeText = new(typeof(Controls.TextBlock));
        badgeText.Name = "badgeText";
        badgeText.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(BadgeText))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        badgeText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(BadgeForeground))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        badgeText.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(BadgeFontSize))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        badgeText.SetBinding(
            Controls.TextBlock.FontWeightProperty,
            new WPF.Data.Binding(nameof(BadgeFontWeight))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        badgeText.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        badgeText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        badgeText.SetValue(Controls.TextBlock.TextAlignmentProperty, TextAlignment.Center);

        badge.AppendChild(badgeText);
        grid.AppendChild(presenter);
        grid.AppendChild(badge);

        Controls.ControlTemplate template = new(typeof(BadgeCustom));
        template.VisualTree = grid;
        return template;
    }

    #endregion
}
