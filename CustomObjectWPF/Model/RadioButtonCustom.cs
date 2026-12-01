// CustomObjectWPF — RadioButtonCustom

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

// Bouton radio : un cercle + un libellé à droite. Un seul choix
// possible dans un groupe : les RadioButtonCustom qui partagent le
// même GroupName (propriété héritée de RadioButton) se décochent
// entre eux automatiquement, sans code.
public class RadioButtonCustom : Controls.RadioButton
{
    #region Dependency Properties

    public static readonly DependencyProperty BorderHoverProperty =
        DependencyProperty.Register(
            nameof(BorderHover),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF2997DE"))));

    public static readonly DependencyProperty CheckColorProperty =
        DependencyProperty.Register(
            nameof(CheckColor),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Fond du cercle au survol (v53, rapport v52). Défaut : null =
    /// le cercle garde son Background (retombée via
    /// FirstNonNullBrushConverter, RA5.1 — comme HoverBackground du
    /// ButtonCustom). Vérifié RA4.1 : ni RadioButton ni Control ne
    /// fournissent de fond au survol, la propriété n'existe pas en
    /// héritage (Background est le fond permanent, pas celui du survol).
    /// </summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HoverBackground),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Diamètre (en px) du cercle. Le point intérieur garde sa taille
    /// fixe de 8 px.
    /// </summary>
    public static readonly DependencyProperty BoxSizeProperty =
        DependencyProperty.Register(
            nameof(BoxSize),
            typeof(double),
            typeof(RadioButtonCustom),
            new PropertyMetadata(16.0, OnBoxSizeChanged));

    /// <summary>
    /// Espacement horizontal (en px) entre le cercle et le libellé.
    /// </summary>
    public static readonly DependencyProperty BoxSpacingProperty =
        DependencyProperty.Register(
            nameof(BoxSpacing),
            typeof(double),
            typeof(RadioButtonCustom),
            new PropertyMetadata(5.0));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(RadioButtonCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(RadioButtonCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(RadioButtonCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(RadioButtonCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));


    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(RadioButtonCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    #endregion

    #region Propriétés

    public Brush BorderHover
    {
        get => (Brush)GetValue(BorderHoverProperty);
        set => SetValue(BorderHoverProperty, value);
    }

    public Brush CheckColor
    {
        get => (Brush)GetValue(CheckColorProperty);
        set => SetValue(CheckColorProperty, value);
    }

    /// <summary>
    /// Fond du cercle au survol. null (défaut) = garde Background.
    /// </summary>
    public Brush? HoverBackground
    {
        get => (Brush?)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    public double BoxSize
    {
        get => (double)GetValue(BoxSizeProperty);
        set => SetValue(BoxSizeProperty, value);
    }

    public double BoxSpacing
    {
        get => (double)GetValue(BoxSpacingProperty);
        set => SetValue(BoxSpacingProperty, value);
    }

    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure de la pastille. null par defaut = blanc.
    /// </summary>
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>
    /// Épaisseur de la bordure de la pastille. Defaut : 2.
    /// </summary>
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    #endregion

    #region Constructeur

    // Foreground suit le thème, avec retombée lisible sans thème
    // (v54, lot H : ThemeForegroundFallback, Common.cs — créé par
    // le lot G pour CheckBoxCustom / ToggleSwitchCustom).
    private readonly ThemeForegroundFallback _themeForeground;

    public RadioButtonCustom()
    {
        Template = BuildTemplate();
        // V1 (v54, rapport v52 B6) : le libellé suit le thème (blanc
        // en sombre, noir en clair) — même correctif que
        // CheckBoxCustom (v53). Cause : le style implicite WPF du
        // RadioButton pose Foreground = ControlTextBrush (noir) par
        // un Setter, et un Setter de Style bat l'héritage — le
        // libellé restait donc noir sur fond sombre, même avec le
        // Foreground du thème sur la fenêtre. SetResourceReference
        // pose une référence DynamicResource (niveau « valeur
        // locale ») : elle bat le Setter du style implicite et suit
        // ThemeManager.ApplyTheme. Compromis (RA5.4, dit franchement) :
        // un attribut Foreground en XAML reprend toujours le dessus
        // (posé après le constructeur), mais un Setter de Style ne
        // le peut pas. Sans ThemeManager (projet externe sans
        // ApplyTheme), la clé manque : la référence tomberait en
        // UnsetValue et le Setter noir reprendrait — noir sur fond
        // sombre, illisible. Depuis la v54 (lot H, mécanisme du
        // lot G), ThemeForegroundFallback pose alors un Binding sur
        // le Foreground de l'ancêtre Control le plus proche (la
        // valeur héritée effective) : le libellé suit la fenêtre,
        // claire ou sombre, et la référence au thème revient toute
        // seule dès qu'ApplyTheme est appelé. (La v44 comptait sur
        // l'héritage : il ne suffit pas, voir ci-dessus.)
        _themeForeground = new ThemeForegroundFallback(this);
        // Fond blanc par défaut, en valeur locale (même compromis :
        // un Setter de Style ne reprend pas le dessus, un attribut
        // en XAML oui).
        SetValue(BackgroundProperty, Media.Brushes.White);
        // Bordure grise par défaut + épaisseur 1 : sans ça, le cercle
        // serait invisible (BorderBrush = null et BorderThickness = 0
        // par défaut sur Control). Posés avec SetCurrentValue pour
        // qu'un Style ou un attribut en XAML reprenne le dessus.
        SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FF808080")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        RefreshNeon();
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RadioButtonCustom radio)
        {
            radio.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RadioButtonCustom radio)
        {
            radio.RefreshBadge();
        }
    }

    private static void OnBoxSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RadioButtonCustom c) c.RefreshDotSize();
    }

    // La pastille suit la taille du cercle : diamètre = la moitié de
    // BoxSize (8 px pour un cercle de 16, 12 px pour 24). Posée en code
    // (valeur locale) : rien d'autre ne touche à la taille du point.
    private void RefreshDotSize()
    {
        if (_dot == null) return;
        double taille = BoxSize / 2.0;
        _dot.Width = taille;
        _dot.Height = taille;
    }

    // Note : CheckColor et BorderHover n'ont pas besoin de reconstruire
    // le template à chaque changement : ce sont des bindings dynamiques
    // (voir BuildTemplate).

    #endregion

    #region Néon (lueur sur le cercle, libellé net)

    // La lueur est appliquée sur le cercle ("radioBorder"), pas sur le
    // contrôle entier : le libellé à côté reste net et lisible.
    private Border _glowCircle;
    private WPF.Shapes.Ellipse? _dot;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // Le XAML a posé ses attributs : si un Foreground
        // d'utilisateur est là, le helper se retire ; sinon il pose
        // la référence au thème ou la retombée ancêtre (lot G/H).
        _themeForeground.Refresh();
        _glowCircle = Template.FindName("radioBorder", this) as Border;
        _dot = Template.FindName("optionDot", this) as WPF.Shapes.Ellipse;
        Grid? rootGrid = Template.FindName("rootGrid", this) as Grid;
        // La visibilité du point est gérée par le trigger IsChecked
        // (Opacité, comme CheckBoxCustom) : on ne la pose PAS ici en
        // code, sinon la valeur locale bloquerait le trigger et le
        // point ne s'afficherait jamais (c'était le bug : le bouton
        // ne se « cochait » pas).
        RefreshDotSize();
        RefreshNeon();
        AttachBadge(rootGrid);
        RefreshBadge();
    }

    private void RefreshNeon()
    {
        if (_glowCircle != null)
        {
            NeonHelper.ApplyEffect(_glowCircle, Neon, NeonColor, NeonRadius);
            Effect = null;
        }
        else
        {
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille à côté du libellé)

    // Pastille badge (v38), créée une seule fois (voir AttachBadge)
    // et ajoutée à la grille racine du template, au-dessus du reste
    // (en Z). Null tant que le template n'est pas appliqué (RA6.4).
    // Le rendu est factorisé dans BadgeHelper (Common.cs) : ici, on
    // ne fait que l'attacher et la rafraîchir.
    private Controls.Border? _badge;

    // Attache la pastille (créée une seule fois) à la grille racine
    // du template. Si le template est réappliqué, on la rattache à
    // la nouvelle grille : Children.Add la détache de l'ancienne.
    // La pastille se range en colonne 2, juste après le libellé
    // (elle est à côté du texte, pas à l'autre bout du contrôle —
    // voir PositionBadgeInline).
    private void AttachBadge(Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        if (_badge.Parent == rootGrid) return;
        rootGrid.Children.Add(_badge);
        Controls.Grid.SetColumn(_badge, 2);
    }

    // Texte, fond et coin pilotés par les DPs BadgeText /
    // BadgeBackground / BadgeForeground / BadgePosition. null =
    // pas de pastille (BadgeText null). Protégée (RA6.1) : les
    // callbacks des DPs peuvent arriver avant OnApplyTemplate.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadgeInline(_badge);
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : 3 colonnes, le cercle (Auto) + le libellé
        // (Auto) + la pastille badge (Auto). Le libellé est en Auto
        // (pas Star) pour que la pastille colle au texte : en Star,
        // la colonne prendrait tout l'espace restant et pousserait
        // la pastille à l'autre bout du contrôle.
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "rootGrid";
        grid.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        FrameworkElementFactory colCircle = new(typeof(ColumnDefinition));
        colCircle.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        FrameworkElementFactory colContent = new(typeof(ColumnDefinition));
        colContent.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        FrameworkElementFactory colBadge = new(typeof(ColumnDefinition));
        colBadge.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        grid.AppendChild(colCircle);
        grid.AppendChild(colContent);
        grid.AppendChild(colBadge);

        // Cercle : toujours rond (CornerRadius 1000), taille pilotée
        // par BoxSize (binding dynamique).
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "radioBorder";

        border.SetBinding(
            Controls.Border.WidthProperty,
            new WPF.Data.Binding(nameof(BoxSize)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.HeightProperty,
            new WPF.Data.Binding(nameof(BoxSize)) { RelativeSource = templatedParent });

        border.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });

        border.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });

        border.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });

        border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(1000));
        border.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        // Point intérieur : couleur CheckColor (binding dynamique),
        // taille = BoxSize / 2 (RefreshDotSize), caché tant que le bouton
        // n'est pas coché (trigger IsChecked -> Opacité 1).
        FrameworkElementFactory dot = new(typeof(WPF.Shapes.Ellipse));
        dot.Name = "optionDot";
        // Taille de départ (8 px pour BoxSize 16) : RefreshDotSize
        // la recalcule (BoxSize / 2) au chargement et à chaque changement.
        dot.SetValue(FrameworkElement.WidthProperty, 8.0);
        dot.SetValue(FrameworkElement.HeightProperty, 8.0);
        dot.SetBinding(
            WPF.Shapes.Shape.FillProperty,
            new WPF.Data.Binding(nameof(CheckColor)) { RelativeSource = templatedParent });
        dot.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        dot.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        // Caché par défaut (Opacité 0, comme la coche de CheckBox) :
        // le trigger IsChecked le rend visible (Opacité 1). Pas de
        // Visibility ici : une valeur locale bloquerait le trigger.
        dot.SetValue(UIElement.OpacityProperty, 0.0);

        border.AppendChild(dot);

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetValue(Controls.Grid.ColumnProperty, 1);

        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding(nameof(Content)) { RelativeSource = templatedParent });

        // Espacement cercle/libellé piloté par BoxSpacing (via converter)
        presenter.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(BoxSpacing))
            {
                RelativeSource = templatedParent,
                Converter = new DoubleToLeftMarginConverter()
            });

        presenter.SetValue(
            Controls.ContentPresenter.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        grid.AppendChild(border);
        grid.AppendChild(presenter);

        Controls.ControlTemplate template = new(typeof(RadioButtonCustom));
        template.VisualTree = grid;

        // Coché : affiche le point intérieur.
        Trigger checkedTrigger = new()
        {
            Property = ToggleButton.IsCheckedProperty,
            Value = true
        };
        checkedTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            Value = 1.0,
            TargetName = "optionDot"
        });
        template.Triggers.Add(checkedTrigger);

        // Survol : bordure BorderHover (binding dynamique, pas de snapshot)
        // + fond HoverBackground, ou Background si non défini
        // (FirstNonNullBrushConverter : premier Brush non nul — même
        // pattern que le survol du ButtonCustom).
        Trigger mouseTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        mouseTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "radioBorder",
            Value = new WPF.Data.Binding(nameof(BorderHover))
            {
                RelativeSource = templatedParent
            }
        });
        MultiBinding hoverBinding = new() { Converter = new FirstNonNullBrushConverter() };
        hoverBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBackground))
        {
            RelativeSource = templatedParent
        });
        hoverBinding.Bindings.Add(new WPF.Data.Binding(nameof(Background))
        {
            RelativeSource = templatedParent
        });
        mouseTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "radioBorder",
            Value = hoverBinding
        });
        template.Triggers.Add(mouseTrigger);

        // Désactivé : contrôle estompé.
        Trigger disabledTrigger = new()
        {
            Property = UIElement.IsEnabledProperty,
            Value = false
        };
        disabledTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            TargetName = "rootGrid",
            Value = 0.5
        });
        template.Triggers.Add(disabledTrigger);

        return template;
    }

    #endregion
}
