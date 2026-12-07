// CustomObjectWPF — DividerCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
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
    /// <summary>Solid.</summary>
    Solid,   // Trait plein (défaut)
    /// <summary>Dashed.</summary>
    Dashed,  // Tirets
    /// <summary>Dotted.</summary>
    Dotted   // Pointillés
}

/// <summary>
/// Séparateur stylé : un trait (horizontal ou vertical), avec du
/// texte au milieu si besoin (« ou » entre deux boutons, par
/// exemple). Le trait gris par défaut de WPF ne se customise pas :
/// celui-ci a son épaisseur, sa couleur, son style (plein / tirets /
/// pointillés), son motif personnalisé (LinePattern, ex. « 4,2 »)
/// et son texte.
///
/// Classe de base (RA4.1 / RA3.5.a) : Separator. WPF a DÉJÀ un
/// contrôle Separator (System.Windows.Controls.Separator : Control) :
/// il dessine un trait, ne réagit à aucune entrée (ni clavier, ni
/// souris, ni molette) et ne peut pas être sélectionné (doc
/// Microsoft). On hérite donc de lui au lieu de repartir de
/// Control : on récupère sa sémantique (un séparateur, c'est un
/// Separator) et son comportement non interactif. Le template par
/// défaut du Separator est remplacé par le nôtre, en XAML
/// (Model/DividerCustom.xaml, fusionné par Themes/Generic.xaml,
/// v59) : deux Line + un TextBlock centré dont le fond coupe le
/// trait. Les parties nommées PART_... sont le contrat du
/// template (voir [TemplatePart] ci-dessous) ; tout l'état visuel
/// reste piloté en code (RefreshVisual).
/// CORRECTION (vérifiée à la compilation) : le Separator de WPF
/// n'a PAS de propriété Orientation — essayer d'utiliser
/// OrientationProperty donne CS0103, et le nom Orientation tout
/// seul désigne le type enum, pas une propriété. Orientation est
/// donc définie ICI (Horizontal par défaut), comme n'importe
/// quelle propriété du contrôle.
/// Note : dans un Menu, WPF applique MenuItem.SeparatorStyleKey aux
/// Separator. Avant la v59, notre Template était posé en code
/// (valeur locale) et résistait à ce Style ; depuis la v59, le
/// template vient du style par défaut (Generic.xaml), donc dans un
/// Menu c'est le style séparateur du menu qui s'appliquerait —
/// comportement standard WPF pour tout Separator dérivé.
/// (Non testé dans un menu : cas non prévu pour ce contrôle ;
/// changement de comportement signalé au rapport du lot 1 v59.)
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
/// flouterait le texte (RA8.1 / RA8.2). CornerRadius (v58)
/// arrondit la pastille de texte, comme TextCornerRadius (v38,
/// 0 par défaut) : CornerRadius posée prime sur TextCornerRadius
/// — il n'y a pas d'autre rectangle à arrondir sur un séparateur.
/// Pas de Watermark (RA4.5) : il n'y a pas
/// de texte à saisir. Pas de FocusedBorderBrush ni de propriétés de
/// survol : le contrôle ne prend pas le focus et ne réagit à aucune
/// entrée (c'est la base Separator qui le garantit). BorderBrush /
/// BorderThickness (hérités de Control) suivent le WPF standard
/// (v58, audit Bordure) : ce sont les retombées du trait — couleur
/// = LineBrush, sinon BorderBrush, sinon gris #FFABADB3 ;
/// épaisseur = Thickness quand elle est posée, sinon
/// BorderThickness (côté du trait), sinon 1. Comme le Separator
/// WPF, dont la bordure EST le trait.
/// Pas de Badge ici (v53, P5, rapport v52 : « ne sert à rien »
/// sur un séparateur) : les 6 DPs Badge* ont été retirés, il n'y a
/// plus de pastille sur ce contrôle. Les autres contrôles gardent
/// la leur (BadgeHelper, Common.cs).
///
/// Le texte (Text) hérite de FontSize / FontFamily / FontWeight du
/// contrôle (propriétés héritées de WPF, pas besoin de les
/// redéfinir) : FontSize="16" grossit le « ou ».
///
/// Utilisation de base (XAML) :
///   &lt;custom:DividerCustom /&gt;
///   &lt;custom:DividerCustom Text="ou" /&gt;
///   &lt;custom:DividerCustom LineStyle="Dashed" Thickness="2" LineBrush="Red" /&gt;
///   &lt;custom:DividerCustom Orientation="Vertical" Text="ou" /&gt;
/// En code : monSeparateur.Text = "ou";
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_Line", Type = typeof(Line))]
[TemplatePart(Name = "PART_Line2", Type = typeof(Line))]
[TemplatePart(Name = "PART_TextBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_Text", Type = typeof(TextBlock))]
public class DividerCustom : Separator
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new DividerCustomAutomationPeer(this);
    // v59 : le template vit en XAML (Model/DividerCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur DividerCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static DividerCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DividerCustom),
            new FrameworkPropertyMetadata(typeof(DividerCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(DividerCustom));
    }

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

    /// <summary>L'orientation du trait : Horizontal (défaut, le trait traverse la largeur) ou Vertical (le trait traverse la hauteur).</summary>
    [Category("Disposition")]
    [Description("L'orientation du trait : Horizontal (défaut, le trait traverse la largeur) ou Vertical (le trait traverse la hauteur).")]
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
            new PropertyMetadata(1.0, OnVisualPropertyChanged, CoerceThickness));

    // D5 (audit 2026-12-05) : Thickness non fini retombe
    // sur 1, fini borné à [0, 10000] — la coercition
    // remplace les gardes refaites à chaque RefreshVisual.
    private static object CoerceThickness(DependencyObject d, object baseValue)
    {
        double v = baseValue is double valeur ? valeur : 1.0;
        return double.IsFinite(v) ? Math.Clamp(v, 0, 10000) : 1.0;
    }

    /// <summary>L'épaisseur du trait, en px.</summary>
    [Category("Disposition")]
    [Description("L'épaisseur du trait, en px.")]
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
            new PropertyMetadata(null, OnVisualPropertyChanged, FreezableHelper.CoercerPour(() => LineBrushProperty)));

    /// <summary>La couleur du trait.</summary>
    [Category("Apparence")]
    [Description("La couleur du trait.")]
    public Brush? LineBrush
    {
        get => (Brush?)GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    /// <summary>
    /// Le style du trait : Solid (plein, défaut), Dashed (tirets)
    /// ou Dotted (pointillés). Voir l'enum DividerLineStyle.
    /// LinePattern (motif en texte, ex. "4,2") prime sur LineStyle
    /// quand il est renseigné.
    /// </summary>
    public static readonly DependencyProperty LineStyleProperty =
        DependencyProperty.Register(
            nameof(LineStyle),
            typeof(DividerLineStyle),
            typeof(DividerCustom),
            new PropertyMetadata(DividerLineStyle.Solid, OnVisualPropertyChanged));

    /// <summary>Le style du trait : Solid (plein, défaut), Dashed (tirets) ou Dotted (pointillés).</summary>
    [Category("Données")]
    [Description("Le style du trait : Solid (plein, défaut), Dashed (tirets) ou Dotted (pointillés).")]
    public DividerLineStyle LineStyle
    {
        get => (DividerLineStyle)GetValue(LineStyleProperty);
        set => SetValue(LineStyleProperty, value);
    }

    /// <summary>
    /// Motif de ligne personnalisé, en texte (ex. « 4,2 »). : "4,2" = 4 px de
    /// trait, 2 px de vide ; "10,4,2,4" = longs tirets et petits
    /// tirets en alternance). Les nombres sont séparés par une
    /// virgule, un espace ou un point-virgule, et lus en
    /// InvariantCulture : la virgule est un séparateur, pas une
    /// décimale — pour une décimale, écris un point ("4.5,2").
    /// Défaut : null = pas de motif personnalisé, c'est LineStyle
    /// qui s'applique (Solid / Dashed / Dotted). Quand LinePattern
    /// est renseigné et lisible, il PRIME sur LineStyle. Un motif
    /// illisible (que des lettres, par exemple) est ignoré sans
    /// planter : LineStyle s'applique. Négatif = 0. Le capuchon
    /// est plat : "0,2" ne donne pas des points (pour des points,
    /// garde LineStyle="Dotted").
    /// </summary>
    public static readonly DependencyProperty LinePatternProperty =
        DependencyProperty.Register(
            nameof(LinePattern),
            typeof(string),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnLinePatternChanged));

    // D3 (audit 2026-12-05) : le motif est parsé seulement
    // quand LinePattern change et gardé en cache — avant,
    // RefreshVisual (chaque SizeChanged, chaque callback)
    // re-parsait la chaîne et allouait un tableau de
    // segments à chaque appel.
    private DoubleCollection? _motifPerso;

    private static void OnLinePatternChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DividerCustom control)
        {
            control._motifPerso = TryParseLinePattern(control.LinePattern);
            control.RefreshVisual();
        }
    }

    /// <summary>Motif de ligne personnalisé, en texte (ex. « 4,2 »).</summary>
    [Category("Comportement")]
    [Description("Motif de ligne personnalisé, en texte (ex. « 4,2 »).")]
    public string? LinePattern
    {
        get => (string?)GetValue(LinePatternProperty);
        set => SetValue(LinePatternProperty, value);
    }

    /// <summary>
    /// Le texte affiché au milieu du trait (ex. « OU »). : « ou » entre deux
    /// boutons). Défaut : null = pas de texte, juste le trait —
    /// un DividerCustom neuf est une simple ligne (v58, demande
    /// de Samuel, vérifié : le défaut librairie a toujours été
    /// null ; le texte vu dans les démos venait des exemples de
    /// la vitrine, pas du contrôle). Un texte vide ("") vaut
    /// aussi « pas de texte ».
    /// </summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnVisualPropertyChanged));

    /// <summary>Le texte affiché au milieu du trait (ex. « OU »).</summary>
    [Category("Données")]
    [Description("Le texte affiché au milieu du trait (ex. « OU »).")]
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
            new PropertyMetadata(null, OnVisualPropertyChanged, FreezableHelper.CoercerPour(() => TextForegroundProperty)));

    /// <summary>La couleur du texte.</summary>
    [Category("Apparence")]
    [Description("La couleur du texte.")]
    public Brush? TextForeground
    {
        get => (Brush?)GetValue(TextForegroundProperty);
        set => SetValue(TextForegroundProperty, value);
    }

    /// <summary>
    /// Espacement entre le texte et les bouts du trait, en px, dans
    /// le sens du trait. Défaut : NaN = automatique, 8 px (la valeur
    /// actuelle — le Padding le long du trait). Quand il est posé,
    /// il remplace la marge intérieure automatique dans le sens du
    /// trait ; NaN laisse le défaut automatique (8 px). Négatif = 0.
    /// </summary>
    public static readonly DependencyProperty TextSpacingProperty =
        DependencyProperty.Register(
            nameof(TextSpacing),
            typeof(double),
            typeof(DividerCustom),
            new PropertyMetadata(double.NaN, OnVisualPropertyChanged, CoerceTextSpacing));

    // D5 (audit 2026-12-05) : TextSpacing — NaN reste la
    // sentinelle « automatique », ±infini devient NaN
    // (automatique aussi, pas un Padding infini), négatif
    // devient 0. Plafond layout (re-vérification cycle de
    // vie/hostiles 2026-12-06) : un espacement fini extrême
    // (1e308) des deux côtés donnait un Padding +Infini
    // rejeté par Measure.
    private static object CoerceTextSpacing(DependencyObject d, object baseValue)
    {
        double v = baseValue is double valeur ? valeur : double.NaN;
        if (double.IsNaN(v) || double.IsInfinity(v)) return double.NaN;
        return Math.Clamp(v, 0.0, BornesSecurite.TailleLayoutMax);
    }

    /// <summary>Espacement entre le texte et les bouts du trait, en px, dans le sens du trait.</summary>
    [Category("Disposition")]
    [Description("Espacement entre le texte et les bouts du trait, en px, dans le sens du trait.")]
    public double TextSpacing
    {
        get => (double)GetValue(TextSpacingProperty);
        set => SetValue(TextSpacingProperty, value);
    }

    /// <summary>
    /// Coins arrondis de la pastille de texte. Défaut : 0 (pastille
    /// rectangulaire, comme avant — la pastille n'avait pas de coins
    /// arrondis). 1000 = pilule. Sans effet quand Text est vide
    /// (pas de pastille affichée). Si CornerRadius (v58) est
    /// posée, c'est elle qui pilote la pastille.
    /// </summary>
    public static readonly DependencyProperty TextCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(TextCornerRadius),
            typeof(CornerRadius),
            typeof(DividerCustom),
            new PropertyMetadata(new CornerRadius(0), OnVisualPropertyChanged, CoerceCornerRadius));

    /// <summary>Coins arrondis de la pastille de texte.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la pastille de texte.")]
    public CornerRadius TextCornerRadius
    {
        get => (CornerRadius)GetValue(TextCornerRadiusProperty);
        set => SetValue(TextCornerRadiusProperty, value);
    }

    /// <summary>
    /// Coins arrondis de la zone de texte (nouveau v58, demande de
    /// Samuel : « ça devrait arrondir la zone de texte ») : pilote
    /// la pastille de texte, comme le CornerRadius des autres
    /// contrôles. Null par défaut (RA5.1, défaut neutre) =
    /// TextCornerRadius pilote, comportement d'avant la v58
    /// inchangé. Posée, elle PRIME sur TextCornerRadius (même
    /// précédent que LinePattern sur LineStyle). Sans effet quand
    /// Text est vide (pas de pastille : juste le trait).
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius?),
            typeof(DividerCustom),
            new PropertyMetadata(null, OnVisualPropertyChanged, CoerceCornerRadius));

    /// <summary>Coins arrondis de la zone de texte (nouveau v58, demande de Samuel : « ça devrait arrondir la zone de texte ») : pilote la pastille de texte, comme le CornerRadius des autres contrôles.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la zone de texte (nouveau v58, demande de Samuel : « ça devrait arrondir la zone de texte ») : pilote la pastille de texte, comme le CornerRadius des autres contrôles.")]
    public CornerRadius? CornerRadius
    {
        get => (CornerRadius?)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    // Coin effectif de la pastille (v58) : CornerRadius posée
    // prime sur TextCornerRadius.
    // Garde géométrique des rayons (v58, W8 — même garde que
    // ScrollViewerCustom.CoerceCornerRadius, RA5.8) : chaque coin
    // non fini ou négatif devient 0, pour que la Border ne
    // reçoive jamais un rayon illisible (NaN = géométrie NaN).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
    {
        return double.IsFinite(rayon) ? Math.Clamp(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;
    }

    private CornerRadius EffectiveTextCornerRadius() =>
        CornerRadius ?? TextCornerRadius;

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
            new PropertyMetadata(null, OnVisualPropertyChanged, FreezableHelper.CoercerPour(() => TextBackgroundProperty)));

    /// <summary>Fond de la pastille de texte.</summary>
    [Category("Apparence")]
    [Description("Fond de la pastille de texte.")]
    public Brush? TextBackground
    {
        get => (Brush?)GetValue(TextBackgroundProperty);
        set => SetValue(TextBackgroundProperty, value);
    }

    // TextPadding SUPPRIMÉ en v53 (P4, rapport v52 : « inutile ») :
    // la marge intérieure de la pastille est maintenant toujours
    // automatique (8 px dans le sens du trait, 2 px dans l'autre),
    // sauf TextSpacing qui remplace les côtés dans le sens du trait
    // quand il est posé (voir EffectiveTextPadding).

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
            new PropertyMetadata(0.0, OnVisualPropertyChanged, CoerceTextLineGap));

    // D5 (audit 2026-12-05) : TextLineGap non fini retombe
    // sur 0, fini borné à [0, 10000].
    private static object CoerceTextLineGap(DependencyObject d, object baseValue)
    {
        double v = baseValue is double valeur ? valeur : 0.0;
        return double.IsFinite(v) ? Math.Clamp(v, 0, 10000) : 0.0;
    }

    /// <summary>Espace vide (en px) entre le fond de la pastille de texte et le trait, de chaque côté.</summary>
    [Category("Comportement")]
    [Description("Espace vide (en px) entre le fond de la pastille de texte et le trait, de chaque côté.")]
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
            new PropertyMetadata(new WPF.Thickness(8), OnVisualPropertyChanged, CoerceSpacing));

    /// <summary>La marge autour du séparateur (l'espace vide entre le trait et ce qui l'entoure).</summary>
    [Category("Disposition")]
    [Description("La marge autour du séparateur (l'espace vide entre le trait et ce qui l'entoure).")]
    public WPF.Thickness Spacing
    {
        get => (WPF.Thickness)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    // Badge SUPPRIMÉ en v53 (P5, rapport v52 : « ne sert à rien ») :
    // les 6 DPs Badge* (BadgeText, BadgePosition, BadgeBackground,
    // BadgeForeground, BadgeBorderBrush, BadgeBorderThickness) et le
    // rendu (EnsureBadge / RefreshBadge) ont été retirés.

    // Foreground suit le thème, avec retombée lisible sans
    // thème (X2, audit 2026-12-05 : ThemeForegroundFallback,
    // Common.cs — même patron que CheckBoxCustom). Remplace
    // l'ancien SetValue(Foreground, Black) local : le texte
    // de la pastille (TextForeground null = Foreground) suit
    // la fenêtre. Sur fond sombre, pose Background /
    // TextBackground avec la couleur du panneau (la pastille
    // reste blanche par défaut, voir la doc de la classe).
    private readonly ThemeForegroundFallback _themeForeground;

    /// <summary>DividerCustom().</summary>
    public DividerCustom()
    {
        // Background = le fond de la pastille de texte (RA5.3 +
        // RA5.7) : blanc par défaut, comme le reste de la librairie.
        // SetCurrentValue (pas d'assignation directe) : un Style
        // peut toujours le poser. Background n'est pas hérité, donc
        // SetCurrentValue marche ici (RA5.3).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);

        // Foreground suit le thème (X2) : le helper pose une
        // référence DynamicResource au niveau local (elle bat
        // les Setters de Style comme l'ancien SetValue noir,
        // compromis RA5.4 inchangé) et, sans thème, un
        // Binding sur l'ancêtre Control (la valeur héritée
        // effective, repli noir sans ancêtre). Un attribut
        // Foreground en XAML reprend le dessus.
        _themeForeground = new ThemeForegroundFallback(this);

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
        PinceauHelper.Gele(Color.FromRgb(0xAB, 0xAD, 0xB3));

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

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _themeForeground.Refresh();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué — RA6.3, même pattern que NumericUpDownCustom
        // et DatePickerCustom).
        if (_rootGrid != null)
        {
            _rootGrid.SizeChanged -= RootGrid_SizeChanged;
        }
        if (_textBorder != null)
            _textBorder.SizeChanged -= TextBorder_SizeChanged;

        _rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        _linePart = GetTemplateChild("PART_Line") as Line;
        _linePart2 = GetTemplateChild("PART_Line2") as Line;
        _textBorder = GetTemplateChild("PART_TextBorder") as Border;
        _textPart = GetTemplateChild("PART_Text") as TextBlock;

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
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        if (e.Property == ForegroundProperty
            || e.Property == BackgroundProperty
            || e.Property == BorderBrushProperty
            || e.Property == BorderThicknessProperty)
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
        bool horizontal = Orientation == Controls.Orientation.Horizontal;

        // D2 (audit 2026-12-05) : gardes par partie — un
        // template consommateur sans PART_Line2 (ou sans
        // pastille) rend quand même le trait, au lieu de
        // laisser le contrôle inerte. Avant, une seule
        // partie manquante faisait sortir RefreshVisual
        // avant tout rendu.

        // Marge autour du séparateur (Spacing) : sur la grille
        // racine, pour que le Margin du contrôle reste libre
        // pour l'utilisateur. Une composante non finie (NaN /
        // infini, v58 W8) retombe sur 8, le défaut : une marge
        // NaN casse la mesure. Les marges négatives finies
        // restent permises, comme en WPF.
        if (_rootGrid != null)
        {
            _rootGrid.Margin = new WPF.Thickness(
                ComposanteMarge(Spacing.Left), ComposanteMarge(Spacing.Top),
                ComposanteMarge(Spacing.Right), ComposanteMarge(Spacing.Bottom));
        }

        // Épaisseur du trait (v58, audit Bordure + D4/D5
        // audit 2026-12-05) : Thickness quand elle est posée
        // (source non par défaut ; coercée [0, 10000], non
        // fini = 1), sinon BorderThickness côté trait quand
        // elle est posée — y compris 0 explicite, qui donne
        // un trait invisible (avant, 0 retombait sur 1) —,
        // sinon 1.
        double epaisseur;
        if (DependencyPropertyHelper.GetValueSource(this, ThicknessProperty).BaseValueSource
            != BaseValueSource.Default)
        {
            epaisseur = Thickness;
        }
        else if (DependencyPropertyHelper.GetValueSource(this, BorderThicknessProperty).BaseValueSource
            != BaseValueSource.Default)
        {
            double bordure = horizontal ? BorderThickness.Top : BorderThickness.Left;
            epaisseur = double.IsFinite(bordure) ? Math.Max(0, bordure) : 1.0;
        }
        else
        {
            epaisseur = 1.0;
        }

        // Style du trait sur chaque segment présent (D3 :
        // motif parsé en cache, plus d'allocation new[]
        // par appel).
        AppliquerStyleTrait(_linePart, epaisseur);
        AppliquerStyleTrait(_linePart2, epaisseur);

        // Jour entre la pastille et le trait (TextLineGap,
        // coercé [0, 10000]) : 0 = trait d'un seul tenant.
        double gap = TextLineGap;
        bool hasText = !string.IsNullOrEmpty(Text);
        // Deux segments seulement si le 2e segment et la
        // pastille existent (D2) ; sinon trait plein largeur.
        bool deuxSegments = hasText && gap > 0 && _linePart2 != null && _textBorder != null;

        // Balayage gels 2026-12-05 : taille explicite sur les
        // segments dans le sens du trait. Sans elle, la
        // DesiredSize d'une Line vient de ses bornes de rendu
        // (géométrie + épaisseur du trait) : X2 posé à
        // ActualWidth rendait la taille désirée égale à la
        // largeur arrangée — point fixe fragile (un capuchon
        // non plat ou une inflation de bornes ferait croître
        // le contrôle de l'épaisseur à chaque passe dans un
        // hôte à largeur automatique). Une Width/Height
        // explicite gagne la mesure : la taille désirée vaut
        // exactement la taille arrangée, sans rétroaction.
        if (_rootGrid != null)
        {
            if (horizontal)
            {
                if (_linePart != null && _linePart.Width != _rootGrid.ActualWidth)
                    _linePart.Width = _rootGrid.ActualWidth;
                if (_linePart2 != null && _linePart2.Width != _rootGrid.ActualWidth)
                    _linePart2.Width = _rootGrid.ActualWidth;
            }
            else
            {
                if (_linePart != null && _linePart.Height != _rootGrid.ActualHeight)
                    _linePart.Height = _rootGrid.ActualHeight;
                if (_linePart2 != null && _linePart2.Height != _rootGrid.ActualHeight)
                    _linePart2.Height = _rootGrid.ActualHeight;
            }
        }

        if (_rootGrid != null && _linePart != null)
        {
            if (horizontal)
            {
                double y = _rootGrid.ActualHeight / 2;
                if (!deuxSegments)
                {
                    _linePart.X1 = 0;
                    _linePart.Y1 = y;
                    _linePart.X2 = _rootGrid.ActualWidth;
                    _linePart.Y2 = y;
                    if (_linePart2 != null) _linePart2.Visibility = Visibility.Collapsed;
                }
                else
                {
                    // D8 : bords mesurés de la pastille
                    // (TranslatePoint gardé), pas l'hypothèse
                    // « pastille centrée » — un template qui
                    // décentre la pastille recalait mal les
                    // segments.
                    Point coin = MesurerCoinPastille();
                    double left = coin.X;
                    double right = coin.X + _textBorder!.ActualWidth;
                    _linePart.X1 = 0;
                    _linePart.Y1 = y;
                    _linePart.X2 = Math.Max(0, left - gap);
                    _linePart.Y2 = y;
                    _linePart2!.X1 = Math.Min(_rootGrid.ActualWidth, right + gap);
                    _linePart2.Y1 = y;
                    _linePart2.X2 = _rootGrid.ActualWidth;
                    _linePart2.Y2 = y;
                    _linePart2.Visibility = Visibility.Visible;
                }
            }
            else
            {
                double x = _rootGrid.ActualWidth / 2;
                if (!deuxSegments)
                {
                    _linePart.X1 = x;
                    _linePart.Y1 = 0;
                    _linePart.X2 = x;
                    _linePart.Y2 = _rootGrid.ActualHeight;
                    if (_linePart2 != null) _linePart2.Visibility = Visibility.Collapsed;
                }
                else
                {
                    Point coin = MesurerCoinPastille();
                    double top = coin.Y;
                    double bottom = coin.Y + _textBorder!.ActualHeight;
                    _linePart.X1 = x;
                    _linePart.Y1 = 0;
                    _linePart.X2 = x;
                    _linePart.Y2 = Math.Max(0, top - gap);
                    _linePart2!.X1 = x;
                    _linePart2.Y1 = Math.Min(_rootGrid.ActualHeight, bottom + gap);
                    _linePart2.X2 = x;
                    _linePart2.Y2 = _rootGrid.ActualHeight;
                    _linePart2.Visibility = Visibility.Visible;
                }
            }
        }

        // --- Le texte (pastille qui coupe le trait) ---
        // Quand il n'y a pas de texte, on masque la pastille
        // entière (bordure + texte), pas juste le texte.
        if (_textBorder != null)
        {
            _textBorder.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
            if (hasText)
            {
                // TextBackground null = Background du contrôle
                // (blanc par défaut). null + null = transparent.
                _textBorder.Background = TextBackground ?? Background;
                _textBorder.CornerRadius = EffectiveTextCornerRadius();
                _textBorder.Padding = EffectiveTextPadding(horizontal);
            }
        }
        if (_textPart != null && hasText)
        {
            _textPart.Text = Text ?? string.Empty;
            // TextForeground null = Foreground (suit le thème, X2).
            _textPart.Foreground = TextForeground ?? Foreground;
        }
    }

    // Couleur, épaisseur et motif d'un segment du trait
    // (D2/D3) : segment absent = rien à poser.
    private void AppliquerStyleTrait(Line? seg, double epaisseur)
    {
        if (seg == null) return;
        // Couleur du trait (v58, audit Bordure) : LineBrush,
        // sinon BorderBrush héritée, sinon le gris standard.
        seg.Stroke = LineBrush ?? BorderBrush ?? DefaultLineBrush;
        seg.StrokeThickness = epaisseur;
        if (_motifPerso != null)
        {
            seg.StrokeDashArray = _motifPerso;
            seg.StrokeDashCap = PenLineCap.Flat;
        }
        else
        {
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
    }

    // Coin haut-gauche mesuré de la pastille dans la grille
    // racine (D8) : TranslatePoint quand les deux parties
    // sont dans le même arbre et la mesure est finie, repli
    // sur l'hypothèse centrée sinon (avant le premier
    // layout, ActualWidth vaut 0 et TranslatePoint peut
    // lever si l'arbre est transitoire).
    private Point MesurerCoinPastille()
    {
        double largeur = _rootGrid!.ActualWidth;
        double hauteur = _rootGrid.ActualHeight;
        double pastilleW = _textBorder!.ActualWidth;
        double pastilleH = _textBorder.ActualHeight;
        Point repli = new((largeur - pastilleW) / 2, (hauteur - pastilleH) / 2);
        try
        {
            Point mesure = _textBorder.TranslatePoint(new Point(0, 0), _rootGrid);
            if (double.IsFinite(mesure.X) && double.IsFinite(mesure.Y)) return mesure;
        }
        catch (InvalidOperationException)
        {
            // Arbre transitoire : repli centré ci-dessous.
        }
        return repli;
    }

    // Composante de marge assainie (v58, W8) : non finie -> 8,
    // le défaut de Spacing. Une marge NaN / infinie casse la
    // mesure WPF. Fini borné à ±1 000 000 (fuzz équipe 4,
    // 2026-12-06 : 1e308 des deux côtés donnait un DesiredSize
    // +Infini rejeté par Measure — même politique que
    // BornesSecurite.MargeFinie, repli 8 conservé).
    private static double ComposanteMarge(double valeur) =>
        double.IsFinite(valeur) ? Math.Clamp(valeur, -1000000.0, 1000000.0) : 8.0;

    // Coercition Spacing (fuzz équipe 4) : la valeur EFFECTIVE
    // est bornée par ComposanteMarge, comme la marge rendue —
    // avant, Spacing relu valait 1e308 pendant que le rendu
    // bornait en silence.
    private static object CoerceSpacing(DependencyObject d, object baseValue)
    {
        if (baseValue is not WPF.Thickness marge) return baseValue;
        return new WPF.Thickness(
            ComposanteMarge(marge.Left), ComposanteMarge(marge.Top),
            ComposanteMarge(marge.Right), ComposanteMarge(marge.Bottom));
    }

    // Marge intérieure effective de la pastille (v53, P4 :
    // TextPadding supprimé, la marge est maintenant toujours
    // automatique) : 8 px dans le sens du trait, 2 px dans
    // l'autre — les valeurs fixes d'avant —, puis TextSpacing,
    // s'il est posé, qui remplace les côtés dans le sens du trait.
    // Négatif = 0. On retrouve exactement (8,2,8,2) en horizontal
    // et (2,8,2,8) en vertical, donc rien ne change visuellement
    // pour qui n'utilisait pas TextPadding.
    private WPF.Thickness EffectiveTextPadding(bool horizontal)
    {
        double left = horizontal ? 8 : 2;
        double top = horizontal ? 2 : 8;
        double right = horizontal ? 8 : 2;
        double bottom = horizontal ? 2 : 8;
        // TextSpacing non fini (NaN = automatique par conception,
        // ±infini = garde v58 W8) : marge automatique 8/2. Avant,
        // +infini passait Math.Max et donnait un Padding infini.
        if (double.IsFinite(TextSpacing))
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

    // Lit LinePattern (« 4,2 » = 4 px de trait, 2 px de vide) : les
    // nombres sont séparés par une virgule, un espace ou un
    // point-virgule, lus en InvariantCulture (la virgule est un
    // séparateur ici, pas une décimale : « 4,2 » = deux nombres, pas
    // 4,2 — pour une décimale, écris un point, ex. « 4.5,2 »).
    // Retourne null quand rien n'est renseigné ou que rien n'est
    // lisible : c'est LineStyle qui s'applique alors. Les valeurs
    // négatives sont ramenées à 0 (un DashArray négatif planterait)
    // et les non-finies ignorées (v58, W8 : « 1e999 » se lit
    // +infini en .NET et donnait un DashArray infini).
    private static DoubleCollection? TryParseLinePattern(string? pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern)) return null;
        // D3 (audit 2026-12-05) : entrée bornée — au plus
        // 4096 caractères lus et 64 valeurs gardées, chacune
        // bornée à [0, 10000]. Un motif hostile (« 1,1,1,... »
        // sur 1 Mo) ne peut plus allouer un DashArray géant.
        string source = pattern.Length > 4096 ? pattern[..4096] : pattern;
        string[] morceaux = source.Split(
            new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
        DoubleCollection motif = new();
        foreach (string morceau in morceaux)
        {
            if (double.TryParse(morceau, NumberStyles.Float, CultureInfo.InvariantCulture, out double valeur)
                && double.IsFinite(valeur))
            {
                motif.Add(Math.Clamp(valeur, 0, 10000));
                if (motif.Count >= 64) break;
            }
        }
        return motif.Count > 0 ? motif : null;
    }

    #endregion

}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="DividerCustom"/> :
/// même contrat que le peer de base (type Separator), nom et
/// texte d'aide gardés — un peer ne doit jamais lever sur
/// un objet consommateur hostile (TPL-05) : le GetNameCore
/// de base passe par GetPlainText (Content.ToString() sans
/// garde d'un ContentControl) et LabeledBy (GetName du peer
/// étiquette), le GetHelpTextCore de base par le ToolTip
/// FrameworkElement et son GetPlainText. Repli gardé : les
/// valeurs posées par AutomationProperties, lues
/// directement.
/// </summary>
public class DividerCustomAutomationPeer : SeparatorAutomationPeer
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public DividerCustomAutomationPeer(DividerCustom owner) : base(owner) { }

    // GetLabeledByCore de base crée le peer de l'élément
    // étiquette (CreatePeerForElement) : un
    // OnCreateAutomationPeer consommateur qui lève cassait
    // la lecture directe de LabeledBy (balayage anomalies
    // latentes 2026-12-05 — les replis NomEtiquette ne
    // gardaient que le chemin du nom). Repli : aucune
    // étiquette.
    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore()
        => UiaHelper.EtiquetteGardee(Owner)!;

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        string nom;
        try { nom = base.GetNameCore(); }
        catch { nom = AutomationProperties.GetName(Owner) ?? string.Empty; }
        // Texte du séparateur (audit UIA, équipe B) : un
        // Divider Text="OU" entre deux boutons s'annonçait
        // « séparateur » sans le OU — le TextBlock du
        // template est hors vue Control (TextBlock de
        // template). Le texte devient le nom quand aucun nom
        // ni étiquette n'est posé.
        if (string.IsNullOrEmpty(nom) && Owner is DividerCustom diviseur)
            return diviseur.Text ?? string.Empty;
        return nom;
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Owner) ?? string.Empty; }
    }

    // Orientation (audit UIA, équipe B) : le peer de base
    // rend None (le Separator de base n'a pas
    // d'orientation) — un Divider vertical était
    // indiscernable d'un horizontal pour les clients UIA.
    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() =>
        Owner is DividerCustom diviseur && diviseur.Orientation == Controls.Orientation.Vertical
            ? AutomationOrientation.Vertical
            : AutomationOrientation.Horizontal;

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA (audit UIA, équipe B) — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Pastille Badge strictement Raw-only (UIA-12, run
        // 97c6278) : la marche de base la promeut en enfant
        // direct (les Grid/Border du template n'ont aucun
        // peer) — écartée des enfants, ItemStatus la porte.
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch { return UiaHelper.CollecterPeersVisuels(Owner); }
    }
}
