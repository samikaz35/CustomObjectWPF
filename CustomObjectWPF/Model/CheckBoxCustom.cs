// CustomObjectWPF — CheckBoxCustom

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

public class CheckBoxCustom : Controls.CheckBox
{
    #region Dependency Properties

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(CheckBoxCustom),
            new PropertyMetadata(new CornerRadius(0)));

    public static readonly DependencyProperty BorderHoverProperty =
        DependencyProperty.Register(
            nameof(BorderHover),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF2997DE"))));

    public static readonly DependencyProperty CheckColorProperty =
        DependencyProperty.Register(
            nameof(CheckColor),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Taille (côté, en px) de la case. Le crochet s'adapte automatiquement.
    /// </summary>
    public static readonly DependencyProperty BoxSizeProperty =
        DependencyProperty.Register(
            nameof(BoxSize),
            typeof(double),
            typeof(CheckBoxCustom),
            new PropertyMetadata(14.0));

    /// <summary>
    /// Espacement horizontal (en px) entre la case et le libellé.
    /// </summary>
    public static readonly DependencyProperty BoxSpacingProperty =
        DependencyProperty.Register(
            nameof(BoxSpacing),
            typeof(double),
            typeof(CheckBoxCustom),
            new PropertyMetadata(5.0));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(CheckBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(CheckBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(CheckBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(CheckBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(CheckBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(CheckBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    #endregion

    #region Propriétés

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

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

    /// <summary>
    /// Texte de la pastille de badge (ex. : "3"). null par defaut
    /// (pas de pastille) ; chaine vide = pastille sans texte (point).
    /// </summary>
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>
    /// Coin ou se pose la pastille. Defaut : TopRight.
    /// </summary>
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>
    /// Fond de la pastille. null par defaut = rouge vif #FFE53935
    /// (le look attendu d'un badge de notification).
    /// </summary>
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>
    /// Couleur du texte de la pastille. null par defaut = blanc.
    /// </summary>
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

    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    #endregion

    #region Constructeur

    // Foreground suit le thème, avec retombée lisible sans thème
    // (v54, lot G : ThemeForegroundFallback, Common.cs).
    private readonly ThemeForegroundFallback _themeForeground;

    public CheckBoxCustom()
    {
        Template = BuildTemplate();
        // V1 (v53) : le libellé suit le thème (blanc en sombre, noir
        // en clair). Cause trouvée : le style implicite WPF du CheckBox
        // pose Foreground = ControlTextBrush (noir) par un Setter, et
        // un Setter de Style bat l'héritage — le libellé restait donc
        // noir sur fond sombre, même avec Foreground="ThemeForeground"
        // sur la fenêtre. SetResourceReference pose une référence
        // DynamicResource (niveau « valeur locale ») : elle bat le
        // Setter du style implicite et suit ThemeManager.ApplyTheme.
        // Compromis (RA5.4, dit franchement) : un attribut Foreground
        // en XAML reprend toujours le dessus (posé après le
        // constructeur), mais un Setter de Style ne le peut pas.
        // Sans ThemeManager (projet externe sans ApplyTheme), la clé
        // manque : la référence tomberait en UnsetValue et le Setter
        // noir reprendrait — noir sur fond sombre, illisible. Depuis
        // la v54 (lot G), ThemeForegroundFallback pose alors un
        // Binding sur le Foreground de l'ancêtre Control le plus
        // proche (la valeur héritée effective) : le libellé suit la
        // fenêtre, claire ou sombre, et la référence au thème
        // revient toute seule dès qu'ApplyTheme est appelé. (La v44
        // avait retiré le SetValue noir en pensant que l'héritage
        // suffirait : il ne suffit pas, voir ci-dessus.)
        _themeForeground = new ThemeForegroundFallback(this);
        // Bordure de la case par défaut (audit Bordure v58) : gris
        // #FFABADB3, épaisseur 1 (RA5.7, harmonisation RA5.8 avec
        // les autres contrôles). Avant, aucun défaut n'était posé :
        // c'est le thème WPF du CheckBox qui fournissait la
        // bordure de la case (gris plus foncé, même épaisseur).
        // Posés en SetCurrentValue (RA5.3) : un Style ou un
        // attribut XAML reprend le dessus.
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele("#FFABADB3"));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        RefreshNeon();
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CheckBoxCustom chk)
        {
            chk.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CheckBoxCustom chk)
        {
            chk.RefreshBadge();
        }
    }

    // Note : contrairement à l'ancienne version, CheckColor et BorderHover
    // n'ont plus besoin de reconstruire le template à chaque changement :
    // ce sont maintenant des bindings dynamiques (voir BuildTemplate).

    #endregion

    #region Néon (lueur sur la case, libellé net)

    // La lueur est appliquée sur la case ("checkBoxBorder"), pas sur le contrôle
    // entier : le libellé à côté reste net et lisible.
    private Border _glowBox;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // Le XAML a posé ses attributs : si un Foreground
        // d'utilisateur est là, le helper se retire ; sinon il pose
        // la référence au thème ou la retombée ancêtre (lot G).
        _themeForeground.Refresh();
        _glowBox = Template.FindName("checkBoxBorder", this) as Border;
        RefreshNeon();
        AttachBadge(Template.FindName("contentPanel", this) as Controls.StackPanel);
    }

    private void RefreshNeon()
    {
        if (_glowBox != null)
        {
            NeonHelper.ApplyEffect(_glowBox, Neon, NeonColor, NeonRadius);
            Effect = null;
        }
        else
        {
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille à côté du libellé)

    // Pastille du badge : creee une seule fois par grille racine et
    // reutilisee tant que le template ne change pas. Si le template
    // est reapplique, la grille est une nouvelle instance : on recree
    // la pastille pour la nouvelle grille (l'ancienne part avec
    // l'ancien arbre visuel). IsHitTestVisible = false (pose par
    // BadgeHelper.CreateBadge) : la pastille ne bloque jamais les clics.
    private Border? _badge;

    // La pastille se range dans le panneau horizontal, après le
    // libellé (elle est à côté du texte, pas à l'autre bout du
    // contrôle — voir PositionBadgeInline).
    private void AttachBadge(Controls.StackPanel? panel)
    {
        if (panel == null) return;
        if (_badge == null || _badge.Parent != panel)
        {
            _badge = BadgeHelper.CreateBadge();
            panel.Children.Add(_badge);
        }
        RefreshBadge();
    }

    // Applique le texte, les couleurs et la position (RA6.1 : rien
    // si la pastille n'existe pas encore — le template n'est pas
    // applique, ex. : BadgeText pose avant le chargement ; la pose
    // est rattrapee par AttachBadge dans OnApplyTemplate).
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
        // Grille racine (v38, badge) : la pastille doit se poser EN
        // SURIMPRESSION sur un coin du controle — impossible dans le
        // StackPanel horizontal (elle se rangerait apres le libelle).
        // La grille ne change rien au layout : le panneau garde sa
        // place, centre verticalement comme avant.
        FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
        rootGrid.Name = "rootGrid";

        FrameworkElementFactory panel = new(typeof(Controls.StackPanel));
        panel.Name = "contentPanel";

        panel.SetValue(Controls.StackPanel.OrientationProperty, Controls.Orientation.Horizontal);
        panel.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "checkBoxBorder";

        // Taille de la case pilotée par BoxSize (binding dynamique)
        border.SetBinding(
            Controls.Border.WidthProperty,
            new WPF.Data.Binding(nameof(BoxSize))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        border.SetBinding(
            Controls.Border.HeightProperty,
            new WPF.Data.Binding(nameof(BoxSize))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        border.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        border.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        border.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        border.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        // Crochet : binding dynamique sur CheckColor (pas de snapshot),
        // et pas de taille fixe -> il grandit avec BoxSize (Stretch Uniform).
        FrameworkElementFactory path = new(typeof(WPF.Shapes.Path));
        path.Name = "optionMark";

        path.SetValue(
            WPF.Shapes.Path.DataProperty,
            Geometry.Parse(
                "F1 M 9.97498,1.22334L 4.6983,9.09834L 4.52164,9.09834L 0,5.19331L 1.27664,3.52165L 4.255,6.08833L 8.33331,1.52588e-005L 9.97498,1.22334 Z"));

        path.SetBinding(
            WPF.Shapes.Shape.FillProperty,
            new WPF.Data.Binding(nameof(CheckColor))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        path.SetValue(FrameworkElement.MarginProperty, new Thickness(2));
        path.SetValue(WPF.Shapes.Shape.StretchProperty, Stretch.Uniform);
        path.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        path.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path.SetValue(UIElement.OpacityProperty, 0.0);

        border.AppendChild(path);

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));

        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding(nameof(Content))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        // Espacement case/libellé piloté par BoxSpacing (via converter)
        presenter.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(BoxSpacing))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent),
                Converter = new DoubleToLeftMarginConverter()
            });

        presenter.SetValue(
            Controls.ContentPresenter.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        panel.AppendChild(border);
        panel.AppendChild(presenter);

        rootGrid.AppendChild(panel);

        Controls.ControlTemplate template = new(typeof(CheckBoxCustom));
        template.VisualTree = rootGrid;

        // Coché : affiche le crochet.
        // (Le fond reste celui de Background, déjà implémenté par défaut sur CheckBox.)
        Trigger checkedTrigger = new()
        {
            Property = ToggleButton.IsCheckedProperty,
            Value = true
        };
        checkedTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            Value = 1.0,
            TargetName = "optionMark"
        });
        template.Triggers.Add(checkedTrigger);

        // Survol : bordure BorderHover (binding dynamique, pas de snapshot)
        Trigger mouseTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        mouseTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "checkBoxBorder",
            Value = new WPF.Data.Binding(nameof(BorderHover))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            }
        });
        template.Triggers.Add(mouseTrigger);

        return template;
    }

    #endregion
}
