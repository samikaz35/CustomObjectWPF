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
/// trait) quand TextBackground est null : il ne se voit QUE quand
/// Text est posé. Par défaut blanc (RA5.7, thème blanc) : sur une
/// fenêtre sombre, pose Background avec la couleur du panneau
/// derrière, sinon la pastille reste blanche. Foreground = la
/// couleur du texte par défaut (TextForeground null = Foreground,
/// RA5.1). TextBackground (v38, null par défaut) pose le fond de
/// la pastille directement, sans toucher à Background.
///
/// NOTE — pas de Néon (RA4.5.a, volontaire) : un trait de 1 px n'a
/// pas besoin de lueur, et un DropShadowEffect sur le trait
/// flouterait le texte (RA8.1 / RA8.2). Pas de CornerRadius sur le
/// contrôle (RA4.5.a, volontaire) : il n'y a pas de rectangle à
/// arrondir, qu'un trait et une pastille de texte — les coins de la
/// pastille, eux, se règlent avec TextCornerRadius (v38, 0 par
/// défaut). Pas de Watermark (RA4.5) : il n'y a pas
/// de texte à saisir. Pas de FocusedBorderBrush ni de propriétés de
/// survol : le contrôle ne prend pas le focus et ne réagit à aucune
/// entrée (c'est la base Separator qui le garantit). BorderBrush /
/// BorderThickness (hérités de Control) sont SANS EFFET ici : le
/// trait, c'est LineBrush + Thickness, pas une bordure autour du
/// contrôle — ne pas les utiliser pour colorer le trait.
/// Le Badge, lui, est présent (contrat v38, comme le Néon) :
/// BadgeText / BadgePosition / BadgeBackground / BadgeForeground,
/// rendus par BadgeHelper (Common.cs) sur la grille racine — une
/// pastille « Nouveau » sur un séparateur, par exemple. Le
/// Separator de base n'empêche pas d'ajouter un enfant à sa
/// grille racine : le badge est ajouté en code dans
/// OnApplyTemplate, par-dessus le trait et le texte.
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
[System.Drawing.ToolboxBitmap(typeof(DividerCustom))]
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

    /// <summary>
    /// Espacement entre le texte et les bouts du trait, en px, dans
    /// le sens du trait. Défaut : NaN = automatique, 8 px (la valeur
    /// actuelle — le Padding le long du trait). Prime sur la
    /// composante de TextPadding dans le sens du trait quand il est
    /// posé ; NaN laisse TextPadding décider. Négatif = 0.
    /// </summary>
    public static readonly DependencyProperty TextSpacingProperty =
        DependencyProperty.Register(
            nameof(TextSpacing),
            typeof(double),
            typeof(DividerCustom),
            new PropertyMetadata(double.NaN, OnVisualPropertyChanged));

    public double TextSpacing
    {
        get => (double)GetValue(TextSpacingProperty);
        set => SetValue(TextSpacingProperty, value);
    }

    /// <summary>
    /// Coins arrondis de la pastille de texte. Défaut : 0 (pastille
    /// rectangulaire, comme avant — la pastille n'avait pas de coins
    /// arrondis). 1000 = pilule. Sans effet quand Text est vide
    /// (pas de pastille affichée).
    /// </summary>
    public static readonly DependencyProperty TextCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(TextCornerRadius),
            typeof(CornerRadius),
            typeof(DividerCustom),
            new PropertyMetadata(new CornerRadius(0), OnVisualPropertyChanged));

    public CornerRadius TextCornerRadius
    {
        get => (CornerRadius)GetValue(TextCornerRadiusProperty);
        set => SetValue(TextCornerRadiusProperty, value);
    }

    /// <summary>
    /// Fond de la pastille de texte. Défaut : null = Background du
    /// contrôle (blanc par défaut, RA5.1) — c'était le seul fond de
    /// la pastille avant, il reste la retombée. null + Background
    /// null = transparent : le trait passe derrière le texte.
    /// </summary>
    public static readonly DependencyProperty TextBackgroundProperty =
        DependencyProperty.Register(
            nameof(TextBackground),
            typeof(Brush),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnVisualPropertyChanged));

    public Brush? TextBackground
    {
        get => (Brush?)GetValue(TextBackgroundProperty);
        set => SetValue(TextBackgroundProperty, value);
    }

    /// <summary>
    /// Marge intérieure de la pastille de texte (l'espace entre le
    /// texte et le bord de la pastille). Défaut : NaN partout =
    /// automatique selon l'orientation, 8 px dans le sens du trait
    /// et 2 px dans l'autre — les valeurs fixes d'avant (8,2,8,2)
    /// en horizontal, (2,8,2,8) en vertical. Chaque côté posé
    /// explicitement remplace son défaut ; TextSpacing prime sur
    /// les côtés dans le sens du trait quand il est posé.
    /// </summary>
    public static readonly DependencyProperty TextPaddingProperty =
        DependencyProperty.Register(
            nameof(TextPadding),
            typeof(WPF.Thickness),
            typeof(DividerCustom),
            new PropertyMetadata(new WPF.Thickness(double.NaN), OnVisualPropertyChanged));

    public WPF.Thickness TextPadding
    {
        get => (WPF.Thickness)GetValue(TextPaddingProperty);
        set => SetValue(TextPaddingProperty, value);
    }

    /// <summary>
    /// Espace vide (en px) entre le fond de la pastille de texte et
    /// le trait, de chaque côté. Défaut : 0 = le trait touche le
    /// bord de la pastille (comme avant). Poser 8, par exemple,
    /// laisse un jour transparent de 8 px entre la pastille et
    /// chaque bout du trait. Sans effet quand Text est vide (pas
    /// de pastille : le trait est d'un seul tenant). Négatif = 0.
    /// </summary>
    public static readonly DependencyProperty TextLineGapProperty =
        DependencyProperty.Register(
            nameof(TextLineGap),
            typeof(double),
            typeof(DividerCustom),
            new PropertyMetadata(0.0, OnVisualPropertyChanged));

    public double TextLineGap
    {
        get => (double)GetValue(TextLineGapProperty);
        set => SetValue(TextLineGapProperty, value);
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

    /// <summary>
    /// Badge (contrat v38, comme le Néon) : texte de la pastille
    /// (ex. : "Nouveau"). Défaut : null = pas de badge. "" = simple
    /// point, sans texte (voir BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>
    /// Badge : coin où se pose la pastille. Défaut : TopRight.
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(DividerCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgeChanged));

    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>
    /// Badge : fond de la pastille. Défaut : null = rouge vif
    /// #FFE53935, via BadgeHelper (RA5.1).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>
    /// Badge : couleur du texte de la pastille. Défaut : null =
    /// blanc, via BadgeHelper (RA5.1).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(DividerCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeChanged));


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

    private static void OnBadgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DividerCustom control) control.RefreshBadge();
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
    private Line? _linePart2; // 2e segment (quand TextLineGap > 0)
    private Border? _textBorder;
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
        if (_textBorder != null)
            _textBorder.SizeChanged -= TextBorder_SizeChanged;

        _rootGrid = Template.FindName("rootGrid", this) as Grid;
        _linePart = Template.FindName("linePart", this) as Line;
        _linePart2 = Template.FindName("linePart2", this) as Line;
        _textBorder = Template.FindName("textBorder", this) as Border;
        _textPart = Template.FindName("textPart", this) as TextBlock;

        if (_rootGrid != null)
        {
            // Les coordonnées du trait dépendent de la taille réelle
            // de la grille (RefreshVisual) : on rafraîchit à chaque
            // changement de taille (premier layout compris, où
            // ActualWidth / ActualHeight passent de 0 à leur valeur).
            _rootGrid.SizeChanged += RootGrid_SizeChanged;
        }
        if (_textBorder != null)
            _textBorder.SizeChanged += TextBorder_SizeChanged;

        // État visuel initial à partir des valeurs actuelles (RA6.2) :
        // Thickness / Text / Orientation ont pu être posés en XAML
        // avant que le template existe.
        RefreshVisual();
        EnsureBadge();
    }

    private void RootGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshVisual();
    }

    // La pastille a changé de taille (texte modifié) : les deux
    // segments du trait doivent se recaler sur ses nouveaux bords.
    private void TextBorder_SizeChanged(object sender, SizeChangedEventArgs e)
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
        if (_rootGrid == null || _linePart == null || _linePart2 == null || _textBorder == null || _textPart == null)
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
        // Les deux segments portent le même trait (couleur,
        // épaisseur, tirets) : on les pose d'un coup.
        foreach (Line seg in new[] { _linePart, _linePart2 })
        {
            seg.Stroke = LineBrush ?? DefaultLineBrush;
            seg.StrokeThickness = epaisseur;
            switch (LineStyle)
            {
                case DividerLineStyle.Dashed:
                    seg.StrokeDashArray = DashedPattern;
                    seg.StrokeDashCap = PenLineCap.Flat;
                    break;
                case DividerLineStyle.Dotted:
                    seg.StrokeDashArray = DottedPattern;
                    // Capuchon rond + tiret de longueur 0 = des points
                    // (diamètre = l'épaisseur du trait).
                    seg.StrokeDashCap = PenLineCap.Round;
                    break;
                default: // Solid
                    seg.StrokeDashArray = null;
                    seg.StrokeDashCap = PenLineCap.Flat;
                    break;
            }
        }

        // Jour entre la pastille et le trait (TextLineGap) : 0 par
        // défaut (trait d'un seul tenant, comme avant), négatif = 0.
        double gap = double.IsNaN(TextLineGap) ? 0 : Math.Max(0, TextLineGap);
        bool hasText = !string.IsNullOrEmpty(Text);

        if (horizontal)
        {
            double y = _rootGrid.ActualHeight / 2;
            if (!hasText || gap <= 0)
            {
                // Un seul tenant (pas de texte, ou pas de jour).
                _linePart.X1 = 0;
                _linePart.Y1 = y;
                _linePart.X2 = _rootGrid.ActualWidth;
                _linePart.Y2 = y;
                _linePart2.Visibility = Visibility.Collapsed;
            }
            else
            {
                // Deux segments : la pastille est centrée, ses bords
                // sont à (largeur - largeurPastille) / 2 et symétrique.
                double pastilleW = _textBorder.ActualWidth;
                double left = (_rootGrid.ActualWidth - pastilleW) / 2;
                double right = left + pastilleW;
                _linePart.X1 = 0;
                _linePart.Y1 = y;
                _linePart.X2 = Math.Max(0, left - gap);
                _linePart.Y2 = y;
                _linePart2.X1 = Math.Min(_rootGrid.ActualWidth, right + gap);
                _linePart2.Y1 = y;
                _linePart2.X2 = _rootGrid.ActualWidth;
                _linePart2.Y2 = y;
                _linePart2.Visibility = Visibility.Visible;
            }
        }
        else
        {
            double x = _rootGrid.ActualWidth / 2;
            if (!hasText || gap <= 0)
            {
                _linePart.X1 = x;
                _linePart.Y1 = 0;
                _linePart.X2 = x;
                _linePart.Y2 = _rootGrid.ActualHeight;
                _linePart2.Visibility = Visibility.Collapsed;
            }
            else
            {
                double pastilleH = _textBorder.ActualHeight;
                double top = (_rootGrid.ActualHeight - pastilleH) / 2;
                double bottom = top + pastilleH;
                _linePart.X1 = x;
                _linePart.Y1 = 0;
                _linePart.X2 = x;
                _linePart.Y2 = Math.Max(0, top - gap);
                _linePart2.X1 = x;
                _linePart2.Y1 = Math.Min(_rootGrid.ActualHeight, bottom + gap);
                _linePart2.X2 = x;
                _linePart2.Y2 = _rootGrid.ActualHeight;
                _linePart2.Visibility = Visibility.Visible;
            }
        }

        // --- Le texte (pastille qui coupe le trait) ---
        // La pastille, c'est le Border textBorder autour du
        // TextBlock (v38) : c'est lui qui porte le fond, les coins
        // et la marge intérieure — un TextBlock n'a pas de
        // CornerRadius. Quand il n'y a pas de texte, on masque la
        // pastille entière (bordure + texte), pas juste le texte.
        // (hasText est déjà défini plus haut, pour les segments.)
        _textBorder.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
        if (hasText)
        {
            _textPart.Text = Text ?? string.Empty;
            // TextForeground null = Foreground (noir par défaut).
            _textPart.Foreground = TextForeground ?? Foreground;
            // TextBackground null = Background du contrôle (blanc
            // par défaut, posé dans le constructeur). null + null
            // = transparent : le trait passerait derrière le texte.
            _textBorder.Background = TextBackground ?? Background;
            _textBorder.CornerRadius = TextCornerRadius;
            _textBorder.Padding = EffectiveTextPadding(horizontal);
        }
    }

    // Marge intérieure effective de la pastille : TextPadding, côté
    // par côté (NaN = défaut selon l'orientation : 8 px dans le
    // sens du trait, 2 px dans l'autre — les valeurs fixes d'avant),
    // puis TextSpacing, s'il est posé, qui remplace les côtés dans
    // le sens du trait. Négatif = 0. Par défaut (tout NaN) : on
    // retrouve exactement (8,2,8,2) en horizontal et (2,8,2,8) en
    // vertical, donc rien ne change visuellement.
    private WPF.Thickness EffectiveTextPadding(bool horizontal)
    {
        WPF.Thickness p = TextPadding;
        double left = double.IsNaN(p.Left) ? (horizontal ? 8 : 2) : p.Left;
        double top = double.IsNaN(p.Top) ? (horizontal ? 2 : 8) : p.Top;
        double right = double.IsNaN(p.Right) ? (horizontal ? 8 : 2) : p.Right;
        double bottom = double.IsNaN(p.Bottom) ? (horizontal ? 2 : 8) : p.Bottom;
        if (!double.IsNaN(TextSpacing))
        {
            double spacing = Math.Max(0, TextSpacing);
            if (horizontal)
            {
                left = spacing;
                right = spacing;
            }
            else
            {
                top = spacing;
                bottom = spacing;
            }
        }
        return new WPF.Thickness(
            Math.Max(0, left), Math.Max(0, top), Math.Max(0, right), Math.Max(0, bottom));
    }

    #region Badge (contrat v38, rendu factorisé dans BadgeHelper)

    // Pastille du badge (contrat v38) : créée une seule fois par
    // BadgeHelper.CreateBadge(), ajoutée à la grille racine du
    // template (au-dessus du trait et du texte, donc au-dessus en
    // Z), jamais dupliquée — si le template est réappliqué, on la
    // déplace vers la nouvelle grille au lieu d'en créer une autre.
    // C'est possible ici malgré la base Separator : le template est
    // le nôtre (une Grid), on y ajoute un enfant en code dans
    // OnApplyTemplate — le Separator ne réagit à aucune entrée,
    // et la pastille ne capte pas les clics (IsHitTestVisible =
    // false dans BadgeHelper), donc le comportement non interactif
    // du séparateur est préservé.
    private Border? _badge;

    private void EnsureBadge()
    {
        if (_rootGrid == null) return;
        _badge ??= BadgeHelper.CreateBadge();
        if (_badge.Parent is Panel oldParent && oldParent != _rootGrid)
        {
            oldParent.Children.Remove(_badge);
        }
        if (_badge.Parent == null)
        {
            _rootGrid.Children.Add(_badge);
        }
        RefreshBadge();
    }

    // Null-guarded (RA6.1) : les DPs Badge* peuvent être posés en
    // XAML avant que le template existe — le OnApplyTemplate
    // rappelle RefreshBadge avec les valeurs actuelles (RA6.2).
    // Le rendu est factorisé dans BadgeHelper (Common.cs) : pas de
    // code de pastille ici, juste l'appel.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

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

        // 2e segment du trait (même trait, coupé en deux quand il y
        // a un jour TextLineGap autour du texte). Masqué quand il
        // n'y a pas de texte ou quand le jour vaut 0.
        FrameworkElementFactory line2 = new(typeof(Line));
        line2.Name = "linePart2";
        line2.SetValue(Line.X1Property, 0.0);
        line2.SetValue(Line.Y1Property, 0.0);
        line2.SetValue(Line.X2Property, 0.0);
        line2.SetValue(Line.Y2Property, 0.0);
        line2.SetValue(Line.StretchProperty, Media.Stretch.None);
        line2.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid.AppendChild(line2);

        // La pastille de texte : un Border (textBorder) autour du
        // TextBlock (textPart), centré sur le trait — c'est le
        // Border qui porte le fond (TextBackground, sinon Background
        // du contrôle), les coins (TextCornerRadius) et la marge
        // intérieure (TextPadding / TextSpacing), posés en code
        // (RefreshVisual) : un TextBlock n'a pas de CornerRadius.
        // FontSize / FontFamily / FontWeight sont hérités du
        // contrôle. La pastille est ajoutée après le trait, donc
        // au-dessus de lui.
        FrameworkElementFactory textBorder = new(typeof(Controls.Border));
        textBorder.Name = "textBorder";
        textBorder.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        textBorder.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

        FrameworkElementFactory text = new(typeof(Controls.TextBlock));
        text.Name = "textPart";
        text.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        text.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);
        textBorder.AppendChild(text);
        grid.AppendChild(textBorder);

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
