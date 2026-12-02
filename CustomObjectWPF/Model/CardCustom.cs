// CustomObjectWPF — CardCustom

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
/// Panneau "carte" : conteneur arrondi avec titre optionnel.
/// Utile pour structurer des sections (ex: panneau d'options).
/// Néon disponible comme sur les autres contrôles.
/// </summary>
public class CardCustom : ContentControl
{
    #region Dependency Properties

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(CardCustom),
            new PropertyMetadata(new CornerRadius(0)));

    /// <summary>
    /// Lueur autour de la carte. Défaut : false (pas de lueur).
    /// </summary>
    /// <summary>
    /// Couleur du bandeau derrière le titre (ex. : une couleur vive
    /// pour un en-tête). null par défaut (pas de bandeau : le titre est
    /// sur le fond de la carte, comportement actuel). Le titre est
    /// décollé des bords du bandeau (12 px à gauche et à droite,
    /// v53, P18) : il ne touche plus la limite du fond d'en-tête.
    /// </summary>
    public static readonly DependencyProperty HeaderBackgroundProperty =
        DependencyProperty.Register(
            nameof(HeaderBackground),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(null));

    public Brush? HeaderBackground
    {
        get => (Brush?)GetValue(HeaderBackgroundProperty);
        set => SetValue(HeaderBackgroundProperty, value);
    }

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(CardCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>
    /// Portée de la lueur (flou, en px). Défaut : 20.
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(CardCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>
    /// Couleur de la lueur. Défaut : Cyan.
    /// </summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(CardCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(CardCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(CardCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(CardCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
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

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CardCustom card)
        {
            card.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CardCustom card)
        {
            card.RefreshBadge();
        }
    }

    /// <summary>
    /// Titre affiché en haut de la carte. Vide = pas de titre.
    /// </summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(CardCustom),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TitleForegroundProperty =
        DependencyProperty.Register(
            nameof(TitleForeground),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(Media.Brushes.Black));

    public static readonly DependencyProperty TitleFontSizeProperty =
        DependencyProperty.Register(
            nameof(TitleFontSize),
            typeof(double),
            typeof(CardCustom),
            new PropertyMetadata(14.0));

    /// <summary>
    /// Graisse du titre. Défaut : SemiBold.
    /// </summary>
    public static readonly DependencyProperty TitleFontWeightProperty =
        DependencyProperty.Register(
            nameof(TitleFontWeight),
            typeof(FontWeight),
            typeof(CardCustom),
            new PropertyMetadata(FontWeights.SemiBold));

    #endregion

    #region Propriétés

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public Brush TitleForeground
    {
        get => (Brush)GetValue(TitleForegroundProperty);
        set => SetValue(TitleForegroundProperty, value);
    }

    public double TitleFontSize
    {
        get => (double)GetValue(TitleFontSizeProperty);
        set => SetValue(TitleFontSizeProperty, value);
    }

    public FontWeight TitleFontWeight
    {
        get => (FontWeight)GetValue(TitleFontWeightProperty);
        set => SetValue(TitleFontWeightProperty, value);
    }

    #endregion

    #region Constructeur

    public CardCustom()
    {
        Template = BuildTemplate();
        // Fond blanc + texte noir par défaut : sans ça, la carte était
        // transparente (elle prenait la couleur du fond derrière) et son
        // contenu héritait la couleur claire de la fenêtre — illisible
        // sur fond blanc. Posés avec SetCurrentValue : un Style ou une
        // valeur en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        // Bordure par défaut (audit Bordure v58) : gris #FFABADB3,
        // épaisseur 1 (RA5.7, comme les autres contrôles). Avant,
        // aucun défaut n'était posé (BorderBrush null, épaisseur
        // 0) : la carte n'avait aucun contour visible tant que
        // l'application n'en posait pas un. Posés en
        // SetCurrentValue (RA5.3) : un Style ou un attribut XAML
        // reprend le dessus (BorderThickness="0" retire le contour).
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele("#FFABADB3"));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Néon (lueur derrière le contenu)

    // La lueur est appliquée sur le Border interne ("glowBorder"), PAS sur le
    // contrôle entier : le titre et le contenu restent nets (sinon ClearType
    // désactivé + flou).
    private Border? _glowBorder;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _glowBorder = Template.FindName("glowBorder", this) as Border;
        RefreshNeon();
        AttachBadge(Template.FindName("rootGrid", this) as Controls.Grid);
    }

    private void RefreshNeon()
    {
        if (_glowBorder != null)
        {
            NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille sur un coin)

    // Pastille du badge : creee une seule fois par grille racine et
    // reutilisee tant que le template ne change pas. Si le template
    // est reapplique, la grille est une nouvelle instance : on recree
    // la pastille pour la nouvelle grille (l'ancienne part avec
    // l'ancien arbre visuel). IsHitTestVisible = false (pose par
    // BadgeHelper.CreateBadge) : la pastille ne bloque jamais les clics.
    private Border? _badge;

    private void AttachBadge(Controls.Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null || _badge.Parent != rootGrid)
        {
            _badge = BadgeHelper.CreateBadge();
            rootGrid.Children.Add(_badge);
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
        // La pastille est une pilule indépendante (CornerRadius
        // 1000) : elle ne reprend jamais le CornerRadius de la
        // carte, ni aucun autre effet de la carte.
        _badge.CornerRadius = new CornerRadius(1000);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "rootGrid";

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "glowBorder";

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
        FrameworkElementFactory panel = new(typeof(Controls.StackPanel));
        // Même retrait que l'ancien Padding (12) du Border : le contenu
        // ne touche pas les bords, mais le Border reste la couche de
        // fond (c'est elle qui porte le néon, pas le contenu).
        panel.SetValue(FrameworkElement.MarginProperty, new Thickness(12));

        // Bandeau derrière le titre : sa couleur est HeaderBackground
        // (null = transparent, invisible). Le titre est dedans.
        FrameworkElementFactory headerBand = new(typeof(Controls.Border));
        headerBand.Name = "headerBand";
        headerBand.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(HeaderBackground))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        // Le bandeau suit les coins arrondis de la carte : même rayon,
        // sinon un bandeau carré dépasse d'une carte arrondie.
        headerBand.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        // P18 (v53) : le titre touchait les bords du bandeau (pas
        // de marge horizontale) — 12 px à gauche et à droite, comme
        // le retrait du contenu sous le titre (le panneau a une
        // marge de 12) : le titre s'aligne avec le contenu et ne
        // touche plus la limite du fond d'en-tête. La hauteur du
        // bandeau ne change pas (6 px en haut et en bas, comme avant).
        headerBand.SetValue(Controls.Border.PaddingProperty, new Thickness(12, 6, 12, 6));
        headerBand.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 8));

        FrameworkElementFactory title = new(typeof(Controls.TextBlock));
        title.Name = "cardTitle";
        title.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Title))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        title.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(TitleForeground))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        title.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(TitleFontSize))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        title.SetBinding(
            Controls.TextBlock.FontWeightProperty,
            new WPF.Data.Binding(nameof(TitleFontWeight))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        title.SetValue(FrameworkElement.MarginProperty, new Thickness(0));

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding(nameof(Content))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        headerBand.AppendChild(title);
        panel.AppendChild(headerBand);
        panel.AppendChild(presenter);
        grid.AppendChild(border);
        grid.AppendChild(panel);

        Controls.ControlTemplate template = new(typeof(CardCustom));
        template.VisualTree = grid;

        // Pas de titre -> on cache la zone de titre
        Trigger noTitleTrigger = new()
        {
            Property = TitleProperty,
            Value = string.Empty
        };
        noTitleTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            Value = Visibility.Collapsed,
            TargetName = "cardTitle"
        });
        template.Triggers.Add(noTitleTrigger);

        return template;
    }

    #endregion
}
