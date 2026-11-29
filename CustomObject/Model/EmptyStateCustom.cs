// CustomObjectWPF — EmptyStateCustom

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
/// Icône dessinée de l'EmptyStateCustom (comme StarShape du
/// RatingCustom : des options prédéfinies, pas du texte libre).
/// None = pas d'icône, Search = loupe (défaut), Document = page,
/// Folder = dossier. Les icônes sont dessinées en code (Path +
/// géométrie, pas d'image externe) et suivent IconSize.
/// Pour une icône à toi (un Grid, un TextBlock avec un glyphe…),
/// pose la propriété Icon : elle remplace l'icône dessinée.
/// </summary>
public enum EmptyStateIconKind
{
    None,     // Pas d'icône
    Search,   // Loupe (défaut)
    Document, // Page avec des lignes
    Folder    // Dossier
}

/// <summary>
/// État vide : une icône, un titre, un texte et un bouton d'action,
/// pour quand une liste n'a rien à afficher (recherche sans
/// résultat, dossier vide, répertoire sans document…). Une liste
/// vide sans explication, c'est un cul-de-sac : l'état vide guide
/// l'utilisateur vers l'action (ex. : « Ajouter un document »).
/// Les parties vides sont masquées (titre, description, bouton) :
/// un contrôle sans titre n'affiche pas de ligne vide, et sans
/// ButtonContent il n'affiche pas de bouton du tout.
///
/// Classe de base (RA4.1) : Control. WPF n'a pas d'état vide (pas
/// de EmptyState, pas de ContentControl qui fasse ça) : rien
/// d'hérité ne fait le travail, donc on part de Control et on
/// dessine tout. Le bouton d'action est un vrai Button WPF dans
/// le template : son survol et son clic sont gérés par lui, et
/// son clic lève l'événement ButtonClicked.
/// Pas de clavier ici (RA4.3) : rien à saisir, rien à déplacer —
/// le bouton prend le focus à Tab comme n'importe quel bouton.
///
/// NOTE — pas de Watermark (RA4.5.a) : il n'y a pas de texte à
/// saisir, un texte d'aide n'aurait aucun sens ici. Pas de
/// FocusedBorderBrush non plus (RA4.5.a) : ce n'est pas un champ
/// de saisie, il n'y a pas de bordure qui prend le focus. Pas de
/// HoverBackground / PressedBackground (RA4.5.a) : ce n'est pas
/// un bouton, le bouton d'action gère son propre survol. Pas de
/// Value / Minimum / Maximum, pas de IsReadOnly : il n'y a pas
/// de valeur à choisir ou à afficher en lecture seule.
/// Le Néon, lui, est présent : la lueur autour du panneau a du
/// sens visuellement (appliquée sur le Border interne, pas sur
/// le contrôle entier, RA8.1 / RA8.2).
///
/// Utilisation de base (XAML) :
///   <custom:EmptyStateCustom Title="Aucun résultat"
///       Description="Essaie un autre mot-clé."
///       ButtonContent="Effacer la recherche"
///       ButtonClicked="MonEtatVide_ButtonClicked" />
///   <custom:EmptyStateCustom IconKind="Folder" Title="Dossier vide"
///       Description="Ce dossier ne contient encore aucun fichier." />
/// En code : monEtatVide.ButtonContent = "Ajouter un document";
/// </summary>
public class EmptyStateCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// L'icône dessinée : None (pas d'icône), Search (loupe,
    /// défaut), Document (page), Folder (dossier). Ignorée quand
    /// Icon est posée (l'icône libre gagne).
    /// </summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(EmptyStateIconKind),
            typeof(EmptyStateCustom),
            new PropertyMetadata(EmptyStateIconKind.Search, OnIconChanged));

    /// <summary>
    /// Icône libre : n'importe quel élément visuel (un Grid dessiné
    /// en XAML, un TextBlock avec un glyphe…). Null par défaut =
    /// l'icône dessinée (IconKind) est utilisée. Quand Icon est
    /// posée, c'est elle qui s'affiche, IconKind est ignoré.
    /// IconSize / IconForeground ne s'appliquent pas à Icon :
    /// l'élément libre se style lui-même (sa propre taille et
    /// ses propres couleurs).
    /// </summary>
    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(
            nameof(Icon),
            typeof(object),
            typeof(EmptyStateCustom),
            new PropertyMetadata(null, OnIconChanged));

    /// <summary>
    /// La taille de l'icône dessinée, en px (largeur = hauteur).
    /// Défaut : 48. Ne s'applique qu'à l'icône dessinée (IconKind),
    /// pas à Icon (l'élément libre a sa propre taille).
    /// </summary>
    public static readonly DependencyProperty IconSizeProperty =
        DependencyProperty.Register(
            nameof(IconSize),
            typeof(double),
            typeof(EmptyStateCustom),
            new PropertyMetadata(48.0, OnIconChanged));

    /// <summary>
    /// La couleur de l'icône dessinée. Défaut : null = gris
    /// (Brushes.Gray) — une icône grise, discrète, comme le texte
    /// secondaire. Ne s'applique qu'à l'icône dessinée (IconKind),
    /// pas à Icon (l'élément libre a ses propres couleurs).
    /// </summary>
    public static readonly DependencyProperty IconForegroundProperty =
        DependencyProperty.Register(
            nameof(IconForeground),
            typeof(Brush),
            typeof(EmptyStateCustom),
            new PropertyMetadata(null, OnIconChanged));

    private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is EmptyStateCustom control) control.RebuildIcon();
    }

    /// <summary>
    /// Le titre, en gros et en gras. Vide par défaut = masqué
    /// (Collapsed, pas de ligne vide).
    /// </summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(EmptyStateCustom),
            new PropertyMetadata(string.Empty, OnTextChanged));

    /// <summary>
    /// Le texte sous le titre. Vide par défaut = masqué
    /// (Collapsed, pas de ligne vide).
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(string),
            typeof(EmptyStateCustom),
            new PropertyMetadata(string.Empty, OnTextChanged));

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is EmptyStateCustom control) control.RefreshVisibility();
    }

    /// <summary>
    /// Le contenu du bouton d'action (souvent une chaîne, ex. :
    /// « Ajouter un document »). Null par défaut = pas de bouton
    /// du tout (masqué, Collapsed).
    /// </summary>
    public static readonly DependencyProperty ButtonContentProperty =
        DependencyProperty.Register(
            nameof(ButtonContent),
            typeof(object),
            typeof(EmptyStateCustom),
            new PropertyMetadata(null, OnTextChanged));

    /// <summary>
    /// La couleur du titre. Défaut : null = noir (Brushes.Black),
    /// via FirstNonNullBrushConverter (RA5.1 : le défaut reste
    /// null, la retombée vit dans la résolution, pas dans le DP
    /// — un Style peut donc toujours poser TitleForeground).
    /// </summary>
    public static readonly DependencyProperty TitleForegroundProperty =
        DependencyProperty.Register(
            nameof(TitleForeground),
            typeof(Brush),
            typeof(EmptyStateCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// La couleur du texte de description. Défaut : null = gris
    /// (Brushes.Gray), via FirstNonNullBrushConverter (RA5.1).
    /// Gris, pas noir : c'est un texte secondaire, il doit rester
    /// en retrait du titre (choix volontaire, pas un oubli).
    /// </summary>
    public static readonly DependencyProperty DescriptionForegroundProperty =
        DependencyProperty.Register(
            nameof(DescriptionForeground),
            typeof(Brush),
            typeof(EmptyStateCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// La couleur du texte du bouton d'action. Défaut : null =
    /// noir (Brushes.Black), via FirstNonNullBrushConverter
    /// (RA5.1). Attention : noir sur le fond cyan par défaut du
    /// bouton, c'est lisible ; si tu mets un ButtonBrush sombre,
    /// pose aussi ButtonForeground en clair.
    /// </summary>
    public static readonly DependencyProperty ButtonForegroundProperty =
        DependencyProperty.Register(
            nameof(ButtonForeground),
            typeof(Brush),
            typeof(EmptyStateCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Le fond du bouton d'action. Défaut : null = cyan
    /// (#FF00D1FF, la couleur de la librairie, comme la sélection),
    /// via FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty ButtonBrushProperty =
        DependencyProperty.Register(
            nameof(ButtonBrush),
            typeof(Brush),
            typeof(EmptyStateCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// La taille du titre, en px. Défaut : 18.
    /// </summary>
    public static readonly DependencyProperty TitleFontSizeProperty =
        DependencyProperty.Register(
            nameof(TitleFontSize),
            typeof(double),
            typeof(EmptyStateCustom),
            new PropertyMetadata(18.0));

    /// <summary>
    /// La taille du texte de description, en px. Défaut : 14.
    /// </summary>
    public static readonly DependencyProperty DescriptionFontSizeProperty =
        DependencyProperty.Register(
            nameof(DescriptionFontSize),
            typeof(double),
            typeof(EmptyStateCustom),
            new PropertyMetadata(14.0));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(EmptyStateCustom),
            new PropertyMetadata(new CornerRadius(0)));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(EmptyStateCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(EmptyStateCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    /// <summary>
    /// Rayon de flou du néon. Défaut : 20 (RA5.8.1 — harmonisé,
    /// comme tous les contrôles ; jamais 12).
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(EmptyStateCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is EmptyStateCustom control) control.RefreshNeon();
    }

    #endregion

    #region Événement ButtonClicked

    /// <summary>
    /// Se déclenche quand on clique sur le bouton d'action.
    /// En XAML : ButtonClicked="MonEtatVide_ButtonClicked".
    /// En code : monEtatVide.ButtonClicked += (s, e) => { … };
    /// Pas levé quand il n'y a pas de bouton (ButtonContent null).
    /// </summary>
    public static readonly RoutedEvent ButtonClickedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ButtonClicked),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(EmptyStateCustom));

    public event RoutedEventHandler ButtonClicked
    {
        add => AddHandler(ButtonClickedEvent, value);
        remove => RemoveHandler(ButtonClickedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>
    /// L'icône dessinée : None, Search (loupe, défaut),
    /// Document (page), Folder (dossier). Ignorée quand Icon
    /// est posée.
    /// </summary>
    public EmptyStateIconKind IconKind
    {
        get => (EmptyStateIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public Brush? IconForeground
    {
        get => (Brush?)GetValue(IconForegroundProperty);
        set => SetValue(IconForegroundProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public object? ButtonContent
    {
        get => GetValue(ButtonContentProperty);
        set => SetValue(ButtonContentProperty, value);
    }

    public Brush? TitleForeground
    {
        get => (Brush?)GetValue(TitleForegroundProperty);
        set => SetValue(TitleForegroundProperty, value);
    }

    public Brush? DescriptionForeground
    {
        get => (Brush?)GetValue(DescriptionForegroundProperty);
        set => SetValue(DescriptionForegroundProperty, value);
    }

    public Brush? ButtonForeground
    {
        get => (Brush?)GetValue(ButtonForegroundProperty);
        set => SetValue(ButtonForegroundProperty, value);
    }

    public Brush? ButtonBrush
    {
        get => (Brush?)GetValue(ButtonBrushProperty);
        set => SetValue(ButtonBrushProperty, value);
    }

    public double TitleFontSize
    {
        get => (double)GetValue(TitleFontSizeProperty);
        set => SetValue(TitleFontSizeProperty, value);
    }

    public double DescriptionFontSize
    {
        get => (double)GetValue(DescriptionFontSizeProperty);
        set => SetValue(DescriptionFontSizeProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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

    #endregion

    #region Constructeur

    public EmptyStateCustom()
    {
        Template = BuildTemplate();
        // Fond blanc + texte noir par défaut : sans ça, le panneau
        // était transparent (il prenait la couleur du fond derrière)
        // et son contenu héritait la couleur claire de la fenêtre —
        // illisible sur fond blanc. Posés comme CardCustom :
        // SetCurrentValue pour Background (un Style ou une valeur
        // en XAML reprend le dessus normalement), SetValue pour
        // Foreground (RA5.4 : SetCurrentValue perd contre
        // l'héritage pour une propriété héritée — un attribut XAML
        // reprend le dessus, mais un Setter de Style ne peut pas
        // l'écraser ; dit franchement ici et dans le README).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Néon (lueur derrière le contenu)

    // La lueur est appliquée sur le Border interne ("glowBorder"),
    // PAS sur le contrôle entier : le titre et le texte restent
    // nets (sinon ClearType désactivé + flou, RA8.1 / RA8.2).
    private Border? _glowBorder;
    private ContentPresenter? _iconPresenter;
    private TextBlock? _titleBlock;
    private TextBlock? _descriptionBlock;
    private Button? _actionButton;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué — RA6.3, même pattern que NumericUpDownCustom
        // et DatePickerCustom).
        if (_actionButton != null)
        {
            _actionButton.Click -= ActionButton_Click;
        }

        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _iconPresenter = Template.FindName("iconPresenter", this) as ContentPresenter;
        _titleBlock = Template.FindName("titleBlock", this) as TextBlock;
        _descriptionBlock = Template.FindName("descriptionBlock", this) as TextBlock;
        _actionButton = Template.FindName("actionButton", this) as Button;

        if (_actionButton != null)
        {
            _actionButton.Click += ActionButton_Click;
        }

        RefreshNeon();
        // État visuel initial à partir des valeurs actuelles (RA6.2) :
        // Title / Description / ButtonContent / Icon ont pu être
        // posés en XAML avant que le template existe.
        RebuildIcon();
        RefreshVisibility();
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

    #region Template

    // Premier pinceau non nul (RA5.1) : la propriété, sinon la
    // retombée neutre. Le convertisseur est sans état, une seule
    // instance suffit (même pattern que RatingCustom).
    private static readonly FirstNonNullBrushConverter FirstNonNullConverter = new();

    // MultiBinding « propriété, sinon retombée » pour un pinceau
    // du template : le DP reste null par défaut (un Style peut
    // donc toujours le poser), et la couleur de repli ne vit que
    // dans la résolution, pas dans le DP.
    private static BindingBase FallbackBrushBinding(string propertyName, Brush fallback)
    {
        MultiBinding multi = new() { Converter = FirstNonNullConverter };
        multi.Bindings.Add(new WPF.Data.Binding(propertyName)
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        multi.Bindings.Add(new WPF.Data.Binding { Source = fallback });
        return multi;
    }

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

        // Panneau centré : icône, titre, texte, bouton, empilés.
        // Marges internes fixes (icône → titre : 12, titre → texte :
        // 6, texte → bouton : 16) : ce sont des espacements de mise
        // en page, pas des propriétés (comme les 12 px de CardCustom).
        FrameworkElementFactory panel = new(typeof(Controls.StackPanel));
        panel.SetValue(FrameworkElement.MarginProperty, new Thickness(24));
        panel.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        panel.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

        // Icône : le contenu est posé en code (RebuildIcon) — soit
        // l'Icon libre de l'utilisateur, soit le Path dessiné
        // selon IconKind. Le ContentPresenter ne fait qu'accueillir.
        FrameworkElementFactory iconPresenter = new(typeof(Controls.ContentPresenter));
        iconPresenter.Name = "iconPresenter";
        iconPresenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        iconPresenter.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 12));

        FrameworkElementFactory title = new(typeof(Controls.TextBlock));
        title.Name = "titleBlock";
        title.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Title))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        title.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            FallbackBrushBinding(nameof(TitleForeground), Media.Brushes.Black));
        title.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(TitleFontSize))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        title.SetValue(Controls.TextBlock.FontWeightProperty, FontWeights.SemiBold);
        title.SetValue(Controls.TextBlock.TextAlignmentProperty, TextAlignment.Center);
        title.SetValue(Controls.TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        title.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        title.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 6));

        FrameworkElementFactory description = new(typeof(Controls.TextBlock));
        description.Name = "descriptionBlock";
        description.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Description))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        description.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            FallbackBrushBinding(nameof(DescriptionForeground), Media.Brushes.Gray));
        description.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(DescriptionFontSize))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        description.SetValue(Controls.TextBlock.TextAlignmentProperty, TextAlignment.Center);
        description.SetValue(Controls.TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        description.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        description.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 16));

        // Bouton d'action : un vrai Button WPF (son survol et son
        // clic sont gérés par lui). Son fond par défaut est le cyan
        // de la librairie (#FF00D1FF), son texte noir par défaut.
        FrameworkElementFactory button = new(typeof(Controls.Button));
        button.Name = "actionButton";
        button.SetBinding(
            Controls.Button.ContentProperty,
            new WPF.Data.Binding(nameof(ButtonContent))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        button.SetBinding(
            Controls.Button.BackgroundProperty,
            FallbackBrushBinding(
                nameof(ButtonBrush),
                new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00D1FF"))));
        button.SetBinding(
            Controls.Button.ForegroundProperty,
            FallbackBrushBinding(nameof(ButtonForeground), Media.Brushes.Black));
        button.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        button.SetValue(FrameworkElement.MinWidthProperty, 120.0);
        button.SetValue(Controls.Button.PaddingProperty, new Thickness(20, 8, 20, 8));

        panel.AppendChild(iconPresenter);
        panel.AppendChild(title);
        panel.AppendChild(description);
        panel.AppendChild(button);
        grid.AppendChild(border);
        grid.AppendChild(panel);

        Controls.ControlTemplate template = new(typeof(EmptyStateCustom));
        template.VisualTree = grid;

        // Désactivé : contrôle estompé (comme RatingCustom).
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

    #region Icône : construction + visibilité des parties

    // Géométrie de l'icône dessinée selon IconKind, dans un carré
    // de `size` px (même pattern que RatingCustom.BuildShapeGeometry :
    // Path + géométrie, pas d'image externe).
    // Search = loupe au trait (cercle + manche, Stroke en code) ;
    // Document = page avec coin plié et 3 lignes découpées
    // (FillRule EvenOdd : les lignes laissent voir le fond) ;
    // Folder = silhouette de dossier avec onglet.
    private static Geometry? BuildIconGeometry(EmptyStateIconKind kind, double size)
    {
        if (kind == EmptyStateIconKind.Search)
        {
            GeometryGroup group = new();
            EllipseGeometry circle = new(
                new Point(0.38 * size, 0.38 * size), 0.26 * size, 0.26 * size);
            LineGeometry handle = new(
                new Point(0.58 * size, 0.58 * size),
                new Point(0.90 * size, 0.90 * size));
            if (circle.CanFreeze) circle.Freeze();
            if (handle.CanFreeze) handle.Freeze();
            group.Children.Add(circle);
            group.Children.Add(handle);
            if (group.CanFreeze) group.Freeze();
            return group;
        }

        if (kind == EmptyStateIconKind.Document)
        {
            GeometryGroup group = new() { FillRule = FillRule.EvenOdd };
            StreamGeometry page = new();
            using (StreamGeometryContext context = page.Open())
            {
                context.BeginFigure(new Point(0.28 * size, 0.02 * size), true, true);
                context.LineTo(new Point(0.68 * size, 0.02 * size), true, false);
                context.LineTo(new Point(0.86 * size, 0.20 * size), true, false);
                context.LineTo(new Point(0.86 * size, 0.98 * size), true, false);
                context.LineTo(new Point(0.28 * size, 0.98 * size), true, false);
            }
            RectangleGeometry line1 = new(new Rect(0.38 * size, 0.34 * size, 0.38 * size, 0.06 * size));
            RectangleGeometry line2 = new(new Rect(0.38 * size, 0.51 * size, 0.38 * size, 0.06 * size));
            RectangleGeometry line3 = new(new Rect(0.38 * size, 0.68 * size, 0.26 * size, 0.06 * size));
            if (page.CanFreeze) page.Freeze();
            if (line1.CanFreeze) line1.Freeze();
            if (line2.CanFreeze) line2.Freeze();
            if (line3.CanFreeze) line3.Freeze();
            group.Children.Add(page);
            group.Children.Add(line1);
            group.Children.Add(line2);
            group.Children.Add(line3);
            if (group.CanFreeze) group.Freeze();
            return group;
        }

        if (kind == EmptyStateIconKind.Folder)
        {
            StreamGeometry folder = new();
            using (StreamGeometryContext context = folder.Open())
            {
                context.BeginFigure(new Point(0.06 * size, 0.30 * size), true, true);
                context.LineTo(new Point(0.06 * size, 0.16 * size), true, false);
                context.LineTo(new Point(0.34 * size, 0.16 * size), true, false);
                context.LineTo(new Point(0.42 * size, 0.30 * size), true, false);
                context.LineTo(new Point(0.94 * size, 0.30 * size), true, false);
                context.LineTo(new Point(0.94 * size, 0.86 * size), true, false);
                context.LineTo(new Point(0.06 * size, 0.86 * size), true, false);
            }
            if (folder.CanFreeze) folder.Freeze();
            return folder;
        }

        return null; // None : pas d'icône
    }

    // (Re)construit l'icône : Icon libre si elle est posée (elle
    // gagne sur IconKind), sinon le Path dessiné selon IconKind,
    // sinon rien. Appelée au OnApplyTemplate et quand Icon /
    // IconKind / IconSize / IconForeground change.
    private void RebuildIcon()
    {
        // Template pas encore appliqué (propriété posée en XAML
        // pendant le parsing, RA6.1 / RA6.4) : rien à dessiner pour
        // l'instant, le OnApplyTemplate s'en occupera.
        if (_iconPresenter == null) return;

        if (Icon != null)
        {
            _iconPresenter.Content = Icon;
        }
        else
        {
            double size = Math.Max(1.0, IconSize);
            Geometry? geometry = BuildIconGeometry(IconKind, size);
            if (geometry == null)
            {
                _iconPresenter.Content = null;
            }
            else
            {
                // Icône grise par défaut (null = Brushes.Gray) :
                // discrète, comme le texte secondaire.
                Brush fill = IconForeground ?? Media.Brushes.Gray;
                if (IconKind == EmptyStateIconKind.Search)
                {
                    // Loupe au trait : le cercle et le manche sont
                    // des contours (Stroke), pas un remplissage.
                    _iconPresenter.Content = new Path
                    {
                        Data = geometry,
                        Stroke = fill,
                        StrokeThickness = Math.Max(1.0, size / 10.0),
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round,
                        Width = size,
                        Height = size,
                        Stretch = Stretch.None
                    };
                }
                else
                {
                    _iconPresenter.Content = new Path
                    {
                        Data = geometry,
                        Fill = fill,
                        Width = size,
                        Height = size,
                        Stretch = Stretch.None
                    };
                }
            }
        }

        RefreshVisibility();
    }

    // Les parties vides sont masquées (Collapsed) : pas de ligne
    // vide pour un titre ou un texte absent, pas de bouton sans
    // ButtonContent, pas d'icône quand Icon est null et IconKind
    // vaut None. Un blanc (espaces) compte comme vide, comme un
    // titre vide. Appelée au OnApplyTemplate et à chaque
    // changement de Title / Description / ButtonContent / icône.
    private void RefreshVisibility()
    {
        if (_titleBlock != null)
        {
            _titleBlock.Visibility = string.IsNullOrWhiteSpace(Title)
                ? Visibility.Collapsed : Visibility.Visible;
        }
        if (_descriptionBlock != null)
        {
            _descriptionBlock.Visibility = string.IsNullOrWhiteSpace(Description)
                ? Visibility.Collapsed : Visibility.Visible;
        }
        if (_actionButton != null)
        {
            _actionButton.Visibility = ButtonContent == null
                ? Visibility.Collapsed : Visibility.Visible;
        }
        if (_iconPresenter != null)
        {
            _iconPresenter.Visibility = (Icon == null && IconKind == EmptyStateIconKind.None)
                ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    #endregion

    #region Clic sur le bouton d'action

    // Pas de null guard ici (RA6.1) : ce handler ne se déclenche
    // que sur un clic utilisateur, après le chargement.
    private void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(ButtonClickedEvent));
    }

    #endregion
}
