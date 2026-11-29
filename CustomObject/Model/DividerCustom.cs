// CustomObjectWPF — DividerCustom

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
/// Style du trait du DividerCustom (comme Visibility en WPF : des
/// options prédéfinies, pas du texte libre). Solid = trait plein
/// (défaut), Dashed = tirets, Dotted = pointillés.
/// </summary>
public enum DividerLineStyle
{
    Solid,   // Trait plein (défaut)
    Dashed,  // Tirets
    Dotted   // Pointillés
}

/// <summary>
/// Séparateur stylé : un trait (horizontal ou vertical), avec du
/// texte au milieu si besoin (« ou » entre deux boutons, par
/// exemple). Le trait gris par défaut de WPF ne se customise pas :
/// celui-ci a son épaisseur, sa couleur, son style (plein / tirets /
/// pointillés) et son texte.
///
/// Classe de base (RA4.1 / RA3.5.a) : Separator. WPF a DÉJÀ un
/// contrôle Separator (System.Windows.Controls.Separator : Control) :
/// il dessine un trait, ne réagit à aucune entrée (ni clavier, ni
/// souris, ni molette) et ne peut pas être sélectionné (doc
/// Microsoft). On hérite donc de lui au lieu de repartir de
/// Control : on récupère sa sémantique (un séparateur, c'est un
/// Separator) et son comportement non interactif. Le template par
/// défaut du Separator est remplacé par le nôtre, construit en code
/// ici (BuildTemplate) : une Line + un TextBlock centré dont le
/// fond coupe le trait.
/// CORRECTION (vérifiée à la compilation) : le Separator de WPF
/// n'a PAS de propriété Orientation — essayer d'utiliser
/// OrientationProperty donne CS0103, et le nom Orientation tout
/// seul désigne le type enum, pas une propriété. Orientation est
/// donc définie ICI (Horizontal par défaut), comme n'importe
/// quelle propriété du contrôle.
/// Note : dans un Menu, WPF applique MenuItem.SeparatorStyleKey aux
/// Separator — mais notre Template est posé en code (valeur locale),
/// donc un Style ne peut pas l'écraser : le rendu reste le nôtre.
/// (Non testé dans un menu : cas non prévu pour ce contrôle.)
///
/// Ce que Separator fournit déjà (donc pas de doublon ici, RA4.1) :
/// le comportement non interactif (aucune entrée, non
/// sélectionnable), Background, Foreground, BorderBrush /
/// BorderThickness (hérités de Control — voir la note plus bas),
/// HorizontalAlignment / VerticalAlignment / Margin / Width / Height.
/// Il ne fournit PAS d'Orientation (voir ci-dessus) : c'est la
/// nôtre, définie plus bas.
///
/// Background = le fond de la pastille de texte (ce qui coupe le
/// trait) : il ne se voit QUE quand Text est posé. Par défaut blanc
/// (RA5.7, thème blanc) : sur une fenêtre sombre, pose Background
/// avec la couleur du panneau derrière, sinon la pastille reste
/// blanche. Foreground = la couleur du texte par défaut
/// (TextForeground null = Foreground, RA5.1).
///
/// NOTE — pas de Néon (RA4.5.a, volontaire) : un trait de 1 px n'a
/// pas besoin de lueur, et un DropShadowEffect sur le trait
/// flouterait le texte (RA8.1 / RA8.2). Pas de CornerRadius (RA4.5.a,
/// volontaire) : il n'y a pas de rectangle à arrondir, qu'un trait
/// et une pastille de texte. Pas de Watermark (RA4.5) : il n'y a pas
/// de texte à saisir. Pas de FocusedBorderBrush ni de propriétés de
/// survol : le contrôle ne prend pas le focus et ne réagit à aucune
/// entrée (c'est la base Separator qui le garantit). BorderBrush /
/// BorderThickness (hérités de Control) sont SANS EFFET ici : le
/// trait, c'est LineBrush + Thickness, pas une bordure autour du
/// contrôle — ne pas les utiliser pour colorer le trait.
///
/// Le texte (Text) hérite de FontSize / FontFamily / FontWeight du
/// contrôle (propriétés héritées de WPF, pas besoin de les
/// redéfinir) : FontSize="16" grossit le « ou ».
///
/// Utilisation de base (XAML) :
///   <custom:DividerCustom />
///   <custom:DividerCustom Text="ou" />
///   <custom:DividerCustom LineStyle="Dashed" Thickness="2" LineBrush="Red" />
///   <custom:DividerCustom Orientation="Vertical" Text="ou" />
/// En code : monSeparateur.Text = "ou";
/// </summary>
public class DividerCustom : Separator
{
    #region Dependency Properties

    // Un seul callback pour toutes les propriétés visuelles : elles
    // font toutes la même chose (rafraîchir le trait / le texte).
    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DividerCustom control) control.RefreshVisual();
    }

    // NOTE — même collision de noms que pour Thickness (voir
    // plus bas) : la propriété Orientation masque le type enum
    // System.Windows.Controls.Orientation dans cette classe — le
    // type s'écrit donc Controls.Orientation ici (alias en tête
    // de fichier).
    /// <summary>
    /// L'orientation du trait : Horizontal (défaut, le trait
    /// traverse la largeur) ou Vertical (le trait traverse la
    /// hauteur). Définie ici parce que le Separator de WPF n'en
    /// a pas (vérifié à la compilation : CS0103).
    /// </summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Controls.Orientation),
            typeof(DividerCustom),
            new PropertyMetadata(Controls.Orientation.Horizontal, OnVisualPropertyChanged));

    public Controls.Orientation Orientation
    {
        get => (Controls.Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>
    /// L'épaisseur du trait, en px. Défaut : 1. Un NaN redevient 1,
    /// une valeur négative est ramenée à 0 (trait invisible, pas de
    /// crash). Le trait est centré sur la ligne médiane du contrôle.
    /// </summary>
    public static readonly DependencyProperty ThicknessProperty =
        DependencyProperty.Register(
            nameof(Thickness),
            typeof(double),
            typeof(DividerCustom),
            new PropertyMetadata(1.0, OnVisualPropertyChanged));

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    /// <summary>
    /// La couleur du trait. Défaut : null = gris #FFABADB3 (la
    /// bordure standard de la librairie, RA5.7). null = retombée
    /// neutre, un Style peut toujours la poser (RA5.1).
    /// </summary>
    public static readonly DependencyProperty LineBrushProperty =
        DependencyProperty.Register(
            nameof(LineBrush),
            typeof(Brush),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnVisualPropertyChanged));

    public Brush? LineBrush
    {
        get => (Brush?)GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    /// <summary>
    /// Le style du trait : Solid (plein, défaut), Dashed (tirets)
    /// ou Dotted (pointillés). Voir l'enum DividerLineStyle.
    /// </summary>
    public static readonly DependencyProperty LineStyleProperty =
        DependencyProperty.Register(
            nameof(LineStyle),
            typeof(DividerLineStyle),
            typeof(DividerCustom),
            new PropertyMetadata(DividerLineStyle.Solid, OnVisualPropertyChanged));

    public DividerLineStyle LineStyle
    {
        get => (DividerLineStyle)GetValue(LineStyleProperty);
        set => SetValue(LineStyleProperty, value);
    }

    /// <summary>
    /// Le texte affiché au milieu du trait (ex. : « ou » entre deux
    /// boutons). Défaut : null = pas de texte, juste le trait. Un
    /// texte vide ("") vaut aussi « pas de texte ».
    /// </summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnVisualPropertyChanged));

    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// La couleur du texte. Défaut : null = Foreground (noir par
    /// défaut, posé dans le constructeur). null = retombée neutre,
    /// un Style peut toujours la poser (RA5.1).
    /// </summary>
    public static readonly DependencyProperty TextForegroundProperty =
        DependencyProperty.Register(
            nameof(TextForeground),
            typeof(Brush),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnVisualPropertyChanged));

    public Brush? TextForeground
    {
        get => (Brush?)GetValue(TextForegroundProperty);
        set => SetValue(TextForegroundProperty, value);
    }

    // NOTE — collision de noms (à savoir si on touche à ce fichier) :
    // la propriété Thickness (double, l'épaisseur du trait) masque
    // le type System.Windows.Thickness dans cette classe : le struct
    // s'écrit donc WPF.Thickness ici (alias en tête de fichier).
    // C'est pour ça que Spacing est en WPF.Thickness et pas en
    // Thickness — le type n'a pas changé, que son écriture.
    /// <summary>
    /// La marge autour du séparateur (l'espace vide entre le trait
    /// et ce qui l'entoure). Défaut : 8 partout (Thickness(8)).
    /// Uniforme exprès : la même valeur marche dans les deux
    /// orientations — un défaut « 8,0,8,0 » serait bon en horizontal
    /// et faux en vertical (et inversement pour « 0,8,0,8 »).
    /// Ex. : Spacing="0,24,0,24" pour un grand jour au-dessus et
    /// en dessous d'un trait horizontal.
    /// </summary>
    public static readonly DependencyProperty SpacingProperty =
        DependencyProperty.Register(
            nameof(Spacing),
            typeof(WPF.Thickness),
            typeof(DividerCustom),
            new PropertyMetadata(new WPF.Thickness(8), OnVisualPropertyChanged));

    public WPF.Thickness Spacing
    {
        get => (WPF.Thickness)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public DividerCustom()
    {
        Template = BuildTemplate();

        // Background = le fond de la pastille de texte (RA5.3 +
        // RA5.7) : blanc par défaut, comme le reste de la librairie.
        // SetCurrentValue (pas d'assignation directe) : un Style
        // peut toujours le poser. Background n'est pas hérité, donc
        // SetCurrentValue marche ici (RA5.3).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);

        // Foreground noir posé à la création (RA5.4, SetValue, pas
        // SetCurrentValue) : c'est la couleur du texte par défaut
        // (TextForeground null = Foreground), et SetCurrentValue
        // perdrait contre l'héritage — un Foreground clair hérité
        // de la fenêtre laisserait le « ou » clair sur la pastille
        // blanche. Conséquence (à dire franchement, RA5.4) : un
        // attribut en XAML reprend le dessus, mais un Setter de
        // Style ne peut pas l'écraser.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        // Non focusable, posé explicitement (RA5.5 : c'est un
        // comportement, aucun Style n'est censé le définir) : un
        // séparateur ne s'utilise pas au clavier, et la base
        // Separator ne réagit de toute façon à aucune entrée
        // (RA4.3 : on laisse la base faire, et la base ne fait
        // rien).
        Focusable = false;
        RefreshVisual();
    }

    #endregion

    #region Template et état visuel

    // Pinceau de retombée du trait quand LineBrush est null
    // (gris #FFABADB3, la bordure standard de la librairie, RA5.7).
    // Une seule instance partagée : le trait ne change jamais de
    // couleur tout seul.
    private static readonly Brush DefaultLineBrush =
        new SolidColorBrush(Color.FromRgb(0xAB, 0xAD, 0xB3));

    // Tirets (4 px de trait, 2 px de vide) et pointillés (tiret de
    // longueur 0 + capuchon rond = des points de diamètre égal à
    // l'épaisseur du trait, 2 px de vide). Valeurs fixes, en px
    // écran : les coordonnées de la Line sont posées en code
    // (RefreshVisual), sans Stretch, donc le motif ne s'étire pas
    // avec le contrôle.
    private static readonly DoubleCollection DashedPattern = new() { 4, 2 };
    private static readonly DoubleCollection DottedPattern = new() { 0, 2 };

    private Grid? _rootGrid;
    private Line? _linePart;
    private TextBlock? _textPart;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué — RA6.3, même pattern que NumericUpDownCustom
        // et DatePickerCustom).
        if (_rootGrid != null)
        {
            _rootGrid.SizeChanged -= RootGrid_SizeChanged;
        }

        _rootGrid = Template.FindName("rootGrid", this) as Grid;
        _linePart = Template.FindName("linePart", this) as Line;
        _textPart = Template.FindName("textPart", this) as TextBlock;

        if (_rootGrid != null)
        {
            // Les coordonnées du trait dépendent de la taille réelle
            // de la grille (RefreshVisual) : on rafraîchit à chaque
            // changement de taille (premier layout compris, où
            // ActualWidth / ActualHeight passent de 0 à leur valeur).
            _rootGrid.SizeChanged += RootGrid_SizeChanged;
        }

        // État visuel initial à partir des valeurs actuelles (RA6.2) :
        // Thickness / Text / Orientation ont pu être posés en XAML
        // avant que le template existe.
        RefreshVisual();
    }

    private void RootGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshVisual();
    }

    // Foreground et Background n'ont pas de callback possible
    // (Orientation, elle, a le sien — voir la DP) : on passe par
    // OnPropertyChanged (même pattern que RatingCustom pour
    // BorderBrush / BorderThickness).
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == ForegroundProperty
            || e.Property == BackgroundProperty)
        {
            RefreshVisual();
        }
    }

    // Tout l'état visuel est recalculé ici, à partir des valeurs
    // actuelles des propriétés : OnApplyTemplate, chaque callback de
    // DP (dont Orientation), OnPropertyChanged (Foreground /
    // Background) et chaque changement de taille de la grille. Les
    // parties du
    // template sont null tant qu'il n'est pas appliqué (RA6.4) : on
    // ne touche à rien dans ce cas.
    private void RefreshVisual()
    {
        if (_rootGrid == null || _linePart == null || _textPart == null)
            return;

        // Marge autour du séparateur (Spacing) : sur la grille
        // racine, pour que le Margin du contrôle reste libre pour
        // l'utilisateur.
        _rootGrid.Margin = Spacing;

        // Épaisseur du trait : NaN -> 1 (le défaut), négatif -> 0
        // (trait invisible, pas de crash).
        double epaisseur = double.IsNaN(Thickness) ? 1.0 : Math.Max(0, Thickness);
        bool horizontal = Orientation == Controls.Orientation.Horizontal;

        // --- Le trait ---
        // Coordonnées posées en code, sans Stretch : la Line est
        // dessinée en px écran, donc le motif de tirets /
        // pointillés ne s'étire pas avec le contrôle. Le trait est
        // centré sur la ligne médiane de la grille (ActualHeight /
        // 2 en horizontal, ActualWidth / 2 en vertical) : c'est
        // cette ligne qui passe derrière le texte.
        _linePart.Stroke = LineBrush ?? DefaultLineBrush;
        _linePart.StrokeThickness = epaisseur;
        switch (LineStyle)
        {
            case DividerLineStyle.Dashed:
                _linePart.StrokeDashArray = DashedPattern;
                _linePart.StrokeDashCap = PenLineCap.Flat;
                break;
            case DividerLineStyle.Dotted:
                _linePart.StrokeDashArray = DottedPattern;
                // Capuchon rond + tiret de longueur 0 = des points
                // (diamètre = l'épaisseur du trait).
                _linePart.StrokeDashCap = PenLineCap.Round;
                break;
            default: // Solid
                _linePart.StrokeDashArray = null;
                _linePart.StrokeDashCap = PenLineCap.Flat;
                break;
        }

        if (horizontal)
        {
            double y = _rootGrid.ActualHeight / 2;
            _linePart.X1 = 0;
            _linePart.Y1 = y;
            _linePart.X2 = _rootGrid.ActualWidth;
            _linePart.Y2 = y;
        }
        else
        {
            double x = _rootGrid.ActualWidth / 2;
            _linePart.X1 = x;
            _linePart.Y1 = 0;
            _linePart.X2 = x;
            _linePart.Y2 = _rootGrid.ActualHeight;
        }

        // --- Le texte (pastille qui coupe le trait) ---
        bool hasText = !string.IsNullOrEmpty(Text);
        _textPart.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
        if (hasText)
        {
            _textPart.Text = Text ?? string.Empty;
            // TextForeground null = Foreground (noir par défaut).
            _textPart.Foreground = TextForeground ?? Foreground;
            // Background du contrôle = le fond de la pastille. null
            // = transparent : le trait passerait derrière le texte
            // (par défaut blanc, posé dans le constructeur).
            _textPart.Background = Background;
            // Le jour entre le texte et les bouts du trait : 8 px
            // dans le sens du trait, 2 px dans l'autre. Valeurs
            // internes fixes — si on veut les régler,
            // TextPadding deviendra une propriété (voir les
            // questions ouvertes dans API.md).
            _textPart.Padding = horizontal
                ? new WPF.Thickness(8, 2, 8, 2)
                : new WPF.Thickness(2, 8, 2, 8);
        }
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        // Grille racine : la marge (Spacing) est posée en code
        // (RefreshVisual), pour que le Margin du contrôle reste
        // libre. Pas de fond : un séparateur n'a pas de surface,
        // qu'un trait et (si Text) une pastille — un fond blanc
        // peinturlurerait un rectangle derrière le trait sur une
        // fenêtre sombre.
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "rootGrid";

        // Le trait : ses coordonnées sont posées en code
        // (RefreshVisual, à partir de la taille réelle de la
        // grille), sans Stretch — voir la note dans RefreshVisual.
        FrameworkElementFactory line = new(typeof(Line));
        line.Name = "linePart";
        line.SetValue(Line.X1Property, 0.0);
        line.SetValue(Line.Y1Property, 0.0);
        line.SetValue(Line.X2Property, 0.0);
        line.SetValue(Line.Y2Property, 0.0);
        line.SetValue(Line.StretchProperty, Media.Stretch.None);
        grid.AppendChild(line);

        // La pastille de texte : centrée sur le trait, son fond
        // (Background du contrôle) coupe le trait. Texte, couleurs
        // et visibilité posés en code (RefreshVisual). FontSize /
        // FontFamily / FontWeight sont hérités du contrôle.
        FrameworkElementFactory text = new(typeof(Controls.TextBlock));
        text.Name = "textPart";
        text.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        text.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);
        grid.AppendChild(text);

        Controls.ControlTemplate template = new(typeof(DividerCustom));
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
}
