// CustomObjectWPF — RatingCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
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
/// Forme des icônes du RatingCustom (comme Visibility en WPF : des
/// options prédéfinies, pas du texte libre). Star = étoile (défaut),
/// Heart = cœur, Circle = rond, Diamond = losange, Chili = piment,
/// Flame = flamme, Lightning = éclair. Utile pour autre chose que
/// du ranking (ex. : des cœurs pour des favoris, des piments pour
/// le niveau d'épice d'un plat).
/// </summary>
public enum RatingShape
{
    /// <summary>Star.</summary>
    Star,      // Étoile (défaut)
    /// <summary>Heart.</summary>
    Heart,     // Cœur
    /// <summary>Circle.</summary>
    Circle,    // Rond
    /// <summary>Diamond.</summary>
    Diamond,   // Losange
    /// <summary>Chili.</summary>
    Chili,     // Piment
    /// <summary>Flame.</summary>
    Flame,     // Flamme
    /// <summary>Lightning.</summary>
    Lightning  // Éclair
}

/// <summary>
/// Note par étoiles : des étoiles dessinées en code (Path + géométrie
/// d'étoile, pas d'image externe), cliquables pour choisir la note.
/// Survol = prévisualisation (HoverBrush), clic = Value, demi-icône
/// si AllowHalfIcons (clic sur la moitié gauche).
///
/// Classe de base (RA4.1) : Control. WPF n'a pas de contrôle de note
/// (pas de Rating, pas de Slider qui fasse ça) : rien d'hérité ne
/// fait le travail, donc on part de Control et on dessine tout.
/// Le clavier (flèches, Début, Fin) est géré ici : la base Control
/// ne touche pas aux flèches, donc pas de double déplacement (RA4.3).
///
/// Couleur des icônes : IconColor (v58) teinte la partie remplie
/// (FilledBrush, plus spécifique, prime si elle est posée) ;
/// EmptyBrush colore les icônes vides. BorderBrush /
/// BorderThickness (héritées de Control) dessinent le CONTOUR des
/// icônes, comme le WPF standard : null / 0 = pas de contour,
/// épaisseur = BorderThickness.Left (le contour d'une forme est
/// uniforme, les autres côtés ne s'appliquent pas).
///
/// NOTE — pas de CornerRadius (RA4.5.a) : ce contrôle n'a pas de
/// rectangle à arrondir (que des étoiles), c'est volontaire, pas un
/// oubli. Pas de Watermark non plus (RA4.5) : il n'y a pas de texte
/// à saisir, un texte d'aide n'aurait aucun sens ici.
/// Le Néon, lui, est présent : la lueur autour des icônes a du sens
/// visuellement (elle est appliquée sur chaque icône, pas sur le
/// contrôle entier, RA8.1 / RA8.2).
///
/// Utilisation de base (XAML) :
///   &lt;custom:RatingCustom Value="3" Maximum="5" /&gt;
///   &lt;custom:RatingCustom Value="3.5" Maximum="5" AllowHalfIcons="True" /&gt;
///   &lt;custom:RatingCustom Value="4" IsReadOnly="True" /&gt;
/// En code : maNote.Value = 4; double note = maNote.Value;
/// </summary>
/// <summary>
/// Note par icônes (étoiles, cœurs...) : Value bornée et
/// arrondie par coercition, demi-icônes, survol, clavier. Les
/// icônes sont générées en code dans PART_StarsPanel
/// (RebuildIcons : leur nombre dépend de Maximum) — patron
/// panneau hôte, comme le RichTextBox du lot 1.
/// Template en XAML (Model/RatingCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_...
/// sont le contrat du template (voir [TemplatePart]
/// ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_StarsPanel", Type = typeof(StackPanel))]
public class RatingCustom : Control
{

    // v59 : le template vit en XAML (Model/RatingCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur RatingCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static RatingCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RatingCustom),
            new FrameworkPropertyMetadata(typeof(RatingCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(RatingCustom));
    }
    #region Dependency Properties

    /// <summary>
    /// La note actuelle (0 par défaut, entre 0 et Maximum, bindable
    /// dans les deux sens : on récupère la valeur ET on met la nôtre).
    /// Une valeur hors bornes est bornée (0..Maximum) ; un NaN devient
    /// 0 (comme NumericUpDown en v31, Math.Clamp ne borne pas NaN).
    /// Sans AllowHalfIcons, Value est arrondie à l'entier le plus
    /// proche (0,5 monte : 4,5 devient 5 ; 4,24 devient 4) ; avec
    /// AllowHalfIcons, au 0,5 le plus proche (4,25 devient 4,5).
    /// L'arrondi fait partie de la valeur EFFECTIVE (coercition) :
    /// un Binding TwoWay reçoit la valeur arrondie — la source liée
    /// est mise à jour avec la valeur arrondie, pas la valeur brute
    /// (v56, lot F : vérifié par test console de ClampAndSnap).
    /// Le changement lève l'événement ValueChanged (ancien /
    /// nouveau, valeurs effectives).
    /// Bornage par coercition (v54, lot H — même correctif que le
    /// lot G partout) : la valeur EFFECTIVE est bornée et arrondie,
    /// un Binding TwoWay posé par l'app survit (avant, le callback
    /// reposait la valeur corrigée via SetValue, ce qui détruisait
    /// le Binding dès le premier clic ou dépassement).
    /// </summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(RatingCustom),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnValueChanged,
                CoerceValueCallback));

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RatingCustom control)
        {
            control.OnValueChangedInternal((double)e.OldValue, (double)e.NewValue);
        }
    }

    /// <summary>
    /// Le nombre d'étoiles. Défaut : 5. Minimum 1 (une valeur plus
    /// petite est ramenée à 1, en valeur effective — coercition,
    /// v54 lot H : un Binding sur Maximum n'est plus réécrit).
    /// Si Maximum descend sous Value, Value est bornée à Maximum.
    /// </summary>
    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum),
            typeof(int),
            typeof(RatingCustom),
            new PropertyMetadata(5, OnMaximumChanged, CoerceMaximum));

    private static void OnMaximumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RatingCustom control)
        {
            // Accessibilité (UIA, audit 2026-12-05) : borne
            // annoncée avant la re-coercition de Value
            // (précédent RangeBase), et nom par défaut
            // (« valeur / Maximum ») annoncé une fois avec
            // l'ancien Maximum — la suspension évite le
            // doublon avec l'événement Name du changement
            // de valeur déclenché par la re-coercition.
            double ancienneValeur = control.Value;
            control.LeverEvenementBorneUia(
                RangeValuePatternIdentifiers.MaximumProperty,
                (double)(int)e.OldValue, (double)(int)e.NewValue);
            control._suspensionNomUia = true;
            try { control.OnMaximumChangedInternal(); }
            finally { control._suspensionNomUia = false; }
            control.LeverChangementNomMaximumUia(ancienneValeur, (int)e.OldValue, (int)e.NewValue);
        }
    }

    /// <summary>
    /// Autorise les demi-icônes (faux par défaut). Vrai : un clic
    /// sur la moitié gauche d'une icône vaut +0,5, et Value est
    /// arrondie au 0,5 le plus proche (4,25 devient 4,5). Faux :
    /// que des icônes entières (clic n'importe où sur l'icône =
    /// +1), et Value est arrondie à l'entier le plus proche
    /// (0,5 monte : 4,5 devient 5). Dans les deux cas, la valeur
    /// arrondie est la valeur effective : une source liée en
    /// TwoWay reçoit la valeur arrondie. Passer de Vrai à Faux
    /// re-borne la valeur (3,5 devient 4) et lève ValueChanged
    /// si la valeur effective change.
    /// </summary>
    public static readonly DependencyProperty AllowHalfIconsProperty =
        DependencyProperty.Register(
            nameof(AllowHalfIcons),
            typeof(bool),
            typeof(RatingCustom),
            new PropertyMetadata(false, OnDisplayChanged));

    /// <summary>
    /// Affichage seul (faux par défaut). Vrai : pas de clic, pas de
    /// prévisualisation au survol, pas de clavier — juste l'affichage
    /// de Value. (IsEnabled = False grise en plus le contrôle.)
    /// </summary>
    public static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.Register(
            nameof(IsReadOnly),
            typeof(bool),
            typeof(RatingCustom),
            new PropertyMetadata(false, OnIsReadOnlyChanged));

    private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RatingCustom control)
        {
            if (control.IsReadOnly) control.ClearHover();
            control.LeverEvenementLectureSeuleUia(
                (bool)e.OldValue || !control.IsEnabled,
                (bool)e.NewValue || !control.IsEnabled);
        }
    }

    /// <summary>
    /// La taille d'une icône, en px (largeur = hauteur). Défaut : 24.
    /// NaN / infini : ramené au défaut 24 en valeur effective
    /// (v58, W8 — Math.Max(1, NaN) vaut NaN : la géométrie et les
    /// marges devenaient NaN) ; sous 1 : ramené à 1.
    /// </summary>
    public static readonly DependencyProperty IconSizeProperty =
        DependencyProperty.Register(
            nameof(IconSize),
            typeof(double),
            typeof(RatingCustom),
            new PropertyMetadata(24.0, OnLayoutChanged, CoerceIconSize));

    /// <summary>
    /// L'espacement horizontal entre deux icônes, en px. Défaut : 4.
    /// (Pas d'espacement après la dernière icône.) NaN / infini :
    /// ramené au défaut 4 en valeur effective (v58, W8 — avant,
    /// Math.Max(0, NaN) valait NaN et la marge de la cellule
    /// devenait NaN) ; négatif : ramené à 0.
    /// </summary>
    public static readonly DependencyProperty IconSpacingProperty =
        DependencyProperty.Register(
            nameof(IconSpacing),
            typeof(double),
            typeof(RatingCustom),
            new PropertyMetadata(4.0, OnLayoutChanged, CoerceIconSpacing));

    /// <summary>
    /// Forme des icônes (Star par défaut). Changer la forme reconstruit
    /// les icônes (RebuildIcons).
    /// </summary>
    public static readonly DependencyProperty IconShapeProperty =
        DependencyProperty.Register(
            nameof(IconShape),
            typeof(RatingShape),
            typeof(RatingCustom),
            new PropertyMetadata(RatingShape.Star, OnLayoutChanged));

    /// <summary>
    /// Couleur des icônes (nouveau v58, demande de Samuel : « une
    /// propriété d'ajout de couleur sur les icônes »). Même
    /// convention que ButtonCustom.IconColor (RA4.4 / RA5.8) :
    /// un Brush, null par défaut = comportement actuel préservé
    /// (RA5.1, défaut neutre — un Style peut toujours la poser).
    /// Les icônes du Rating sont dessinées (Path), pas des images :
    /// IconColor teinte la partie REMPLIE des icônes. La partie
    /// vide garde EmptyBrush (gris clair par défaut) : une icône
    /// partielle montre donc IconColor sur sa fraction remplie et
    /// EmptyBrush sur le reste, comme avec FilledBrush. Précédence
    /// (le spécifique prime sur le général, comme
    /// DropdownCornerRadius / CornerRadius) : FilledBrush, sinon
    /// IconColor, sinon or. Au survol : HoverBrush, sinon
    /// FilledBrush, sinon IconColor, sinon or. Pour colorer aussi
    /// les icônes vides, pose EmptyBrush.
    /// </summary>
    public static readonly DependencyProperty IconColorProperty =
        DependencyProperty.Register(
            nameof(IconColor),
            typeof(Brush),
            typeof(RatingCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => IconColorProperty)));

    // Gardes géométriques (v58, W8, même patron que
    // SliderCustom.CoerceThumbSize) : une taille / un espacement
    // NaN ou infini donnait une géométrie et des marges NaN
    // (Math.Max ne borne pas NaN). NaN / infini retombe sur le
    // défaut de la propriété, en valeur effective : un Binding
    // sur IconSize / IconSpacing survit.
    private static object CoerceIconSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) ? Math.Clamp(v, 1.0, BornesSecurite.TailleLayoutMax) : 24.0;
    }

    private static object CoerceIconSpacing(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 4.0);
    }

    private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RatingCustom control) control.RebuildIcons();
    }

    private static void OnDisplayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RatingCustom control)
        {
            // Accessibilité (UIA, audit 2026-12-05) : le pas
            // RangeValue (SmallChange) suit AllowHalfIcons —
            // annoncer le nouveau pas.
            if (e.Property == AllowHalfIconsProperty)
                control.LeverEvenementPasUia((bool)e.OldValue ? 0.5 : 1.0, (bool)e.NewValue ? 0.5 : 1.0);
            // AllowHalfIcons a changé : le pas d'arrondi change, la
            // valeur effective se re-borne (ex. : 3,5 sans demi-icônes
            // devient 4 — l'affichage montrait déjà 4, la propriété
            // suit maintenant, et ValueChanged suit si ça change).
            control.CoerceValue(ValueProperty);
            control.RefreshIcons();
        }
    }

    /// <summary>
    /// Couleur des étoiles remplies. Défaut : null = or (Brushes.Gold),
    /// via FirstNonNullBrushConverter (RA5.1 : le défaut reste null,
    /// la retombée vit dans la résolution, pas dans le DP — un Style
    /// peut donc toujours poser FilledBrush).
    /// </summary>
    public static readonly DependencyProperty FilledBrushProperty =
        DependencyProperty.Register(
            nameof(FilledBrush),
            typeof(Brush),
            typeof(RatingCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => FilledBrushProperty)));

    /// <summary>
    /// Couleur des étoiles vides. Défaut : null = gris clair
    /// (Brushes.LightGray), via FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty EmptyBrushProperty =
        DependencyProperty.Register(
            nameof(EmptyBrush),
            typeof(Brush),
            typeof(RatingCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => EmptyBrushProperty)));

    /// <summary>
    /// Couleur de la prévisualisation au survol. Défaut : null =
    /// FilledBrush, sinon or (via FirstNonNullBrushConverter, RA5.1).
    /// Sans survol, les étoiles gardent FilledBrush.
    /// </summary>
    public static readonly DependencyProperty HoverBrushProperty =
        DependencyProperty.Register(
            nameof(HoverBrush),
            typeof(Brush),
            typeof(RatingCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => HoverBrushProperty)));

    private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RatingCustom control) control.RefreshIcons();
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(RatingCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(RatingCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    /// <summary>
    /// Rayon de flou du néon. Défaut : 20 (RA5.8.1 — harmonisé, comme
    /// les 12 premiers contrôles ; jamais 12).
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(RatingCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(RatingCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(RatingCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(RatingCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(RatingCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(RatingCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));


    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(RatingCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RatingCustom control) control.RefreshNeon();
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RatingCustom control)
        {
            control.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(control, e.OldValue as string, e.NewValue as string);
        }
    }

    // Garde géométrique (audit exhaustif 2026-12-05, même garde
    // que ListBoxCustom, RA5.8) : Border.BorderThickness refuse
    // les composantes négatives, NaN et infinies ; la valeur
    // effective est bornée par côté (non fini -> 0, sinon
    // [0, 10000]) au lieu de laisser un NaN relisible par l'app.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
    {
        Thickness t = (Thickness)baseValue;
        return new Thickness(
            CoteBordureSur(t.Left), CoteBordureSur(t.Top),
            CoteBordureSur(t.Right), CoteBordureSur(t.Bottom));
    }

    private static double CoteBordureSur(double valeur)
        => double.IsFinite(valeur) ? Math.Clamp(valeur, 0.0, 10000.0) : 0.0;

    #endregion

    #region Événement ValueChanged

    /// <summary>
    /// Se déclenche quand Value change (clic, clavier, ou code),
    /// avec l'ancienne et la nouvelle valeur (bornée et arrondie).
    /// En XAML : ValueChanged="MaNote_ValueChanged".
    /// En code : maNote.ValueChanged += (s, e) => { double n = e.NewValue; };
    /// </summary>
    public static readonly RoutedEvent ValueChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ValueChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<double>),
            typeof(RatingCustom));

    /// <summary>ValueChanged.</summary>
    public event RoutedPropertyChangedEventHandler<double> ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>La note actuelle (0 par défaut, entre 0 et Maximum, bindable dans les deux sens : on récupère la valeur ET on met la nôtre).</summary>
    [Category("Données")]
    [Description("La note actuelle (0 par défaut, entre 0 et Maximum, bindable dans les deux sens : on récupère la valeur ET on met la nôtre).")]
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Le nombre d'étoiles.</summary>
    [Category("Données")]
    [Description("Le nombre d'étoiles.")]
    public int Maximum
    {
        get => (int)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Autorise les demi-icônes (faux par défaut).</summary>
    [Category("Comportement")]
    [Description("Autorise les demi-icônes (faux par défaut).")]
    public bool AllowHalfIcons
    {
        get => (bool)GetValue(AllowHalfIconsProperty);
        set => SetValue(AllowHalfIconsProperty, value);
    }

    /// <summary>Affichage seul (faux par défaut).</summary>
    [Category("Comportement")]
    [Description("Affichage seul (faux par défaut).")]
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>La taille d'une icône, en px (largeur = hauteur).</summary>
    [Category("Disposition")]
    [Description("La taille d'une icône, en px (largeur = hauteur).")]
    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    /// <summary>L'espacement horizontal entre deux icônes, en px.</summary>
    [Category("Disposition")]
    [Description("L'espacement horizontal entre deux icônes, en px.")]
    public double IconSpacing
    {
        get => (double)GetValue(IconSpacingProperty);
        set => SetValue(IconSpacingProperty, value);
    }

    /// <summary>
    /// Forme des icônes : Star (étoile, défaut), Heart (cœur),
    /// Circle (rond), Diamond (losange), Chili (piment),
    /// Flame (flamme), Lightning (éclair).
    /// </summary>
    [Category("Comportement")]
    [Description("Forme des icônes : Star (étoile, défaut), Heart (cœur), Circle (rond), Diamond (losange), Chili (piment), Flame (flamme), Lightning (éclair).")]
    public RatingShape IconShape
    {
        get => (RatingShape)GetValue(IconShapeProperty);
        set => SetValue(IconShapeProperty, value);
    }

    /// <summary>
    /// Couleur des icônes (partie remplie). null (défaut) = or,
    /// sauf si FilledBrush est posée (elle prime). Voir la DP.
    /// </summary>
    [Category("Apparence")]
    [Description("Couleur des icônes (partie remplie).")]
    public Brush? IconColor
    {
        get => (Brush?)GetValue(IconColorProperty);
        set => SetValue(IconColorProperty, value);
    }

    /// <summary>Couleur des étoiles remplies.</summary>
    [Category("Apparence")]
    [Description("Couleur des étoiles remplies.")]
    public Brush? FilledBrush
    {
        get => (Brush?)GetValue(FilledBrushProperty);
        set => SetValue(FilledBrushProperty, value);
    }

    /// <summary>Couleur des étoiles vides.</summary>
    [Category("Apparence")]
    [Description("Couleur des étoiles vides.")]
    public Brush? EmptyBrush
    {
        get => (Brush?)GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    /// <summary>Couleur de la prévisualisation au survol.</summary>
    [Category("Apparence")]
    [Description("Couleur de la prévisualisation au survol.")]
    public Brush? HoverBrush
    {
        get => (Brush?)GetValue(HoverBrushProperty);
        set => SetValue(HoverBrushProperty, value);
    }

    /// <summary>Neon.</summary>
    [Category("Néon")]
    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    /// <summary>NeonColor.</summary>
    [Category("Néon")]
    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    /// <summary>Rayon de flou du néon.</summary>
    [Category("Néon")]
    [Description("Rayon de flou du néon.")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>Texte de la pastille badge (ex. « 3 »).</summary>
    [Category("Badge")]
    [Description("Texte de la pastille badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Fond de la pastille badge.</summary>
    [Category("Badge")]
    [Description("Fond de la pastille badge.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la pastille badge.</summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille badge.")]
    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure de la pastille. null par defaut = blanc.
    /// </summary>
    [Category("Badge")]
    [Description("Couleur de la bordure de la pastille.")]
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>
    /// Épaisseur de la bordure de la pastille. Defaut : 2.
    /// </summary>
    [Category("Badge")]
    [Description("Épaisseur de la bordure de la pastille.")]
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    /// <summary>Coin où se pose la pastille badge.</summary>
    [Category("Badge")]
    [Description("Coin où se pose la pastille badge.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    #endregion

    #region Constructeur

    /// <summary>RatingCustom().</summary>
    public RatingCustom()
    {
        // Clavier : le contrôle doit pouvoir prendre le focus pour que
        // les flèches marchent après un clic (le clic donne aussi le
        // focus, voir le handler). Assignation directe : c'est un
        // comportement, aucun Style n'est censé le définir (RA5.5).
        Focusable = true;
        // NOTE (RA5.4, volontairement non appliqué) : on ne pose PAS
        // Foreground / Background par défaut ici. Les étoiles ont leurs
        // propres retombées neutres (or / gris clair) et le fond doit
        // rester transparent : la grille racine doit recevoir les
        // clics partout (RA7.1), et un fond blanc peinturlurerait un
        // rectangle derrière les étoiles sur une fenêtre sombre.
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Valeur : bornage + arrondi + événement

    // Borne à [0, Maximum], refuse NaN (il devient 0), puis arrondit
    // au pas (1 sans demi-icônes, 0,5 avec). L'arrondi utilise
    // AwayFromZero : 2,5 -> 3 (pas 2, comme le ferait l'arrondi
    // bancaire par défaut) — une note de 2,5 tapée en code donne 3
    // étoiles, pas 2.
    private double ClampAndSnap(double value)
    {
        double max = Math.Max(0, Maximum);
        double clamped = double.IsNaN(value) ? 0 : Math.Max(0, Math.Min(max, value));
        double step = AllowHalfIcons ? 0.5 : 1.0;
        double snapped = Math.Round(clamped / step, MidpointRounding.AwayFromZero) * step;
        return Math.Max(0, Math.Min(max, snapped));
    }

    // Bornage par coercition (v54, lot H — mécanisme du lot G,
    // comme NumericUpDownCustom / RangeSliderCustom) : la valeur
    // reçue par OnValueChangedInternal est déjà bornée et arrondie.
    // Avant, le callback reposait Value = corrigée via SetValue,
    // ce qui DÉTRUISAIT un Binding TwoWay posé par l'app (SetValue
    // remplace l'expression de Binding par une valeur locale) :
    // après le premier clic, la source ne recevait rien et ne
    // pilotait plus le contrôle. La coercition borne la valeur
    // effective sans toucher au Binding — c'est le mécanisme de
    // RangeBase (Slider). Effet de bord positif : XAML
    // Value="7" avant Maximum="10" donne 7 (la valeur de base
    // survit à la coercition temporaire à 5).
    private static object CoerceValueCallback(DependencyObject d, object baseValue)
    {
        if (d is not RatingCustom c) return baseValue;
        double coercee = c.ClampAndSnap((double)baseValue);
        // Réécriture différée de la source TwoWay (audit round 5,
        // même patron que ProgressBarCustom) : une pose bornée/
        // snappée qui ne change pas la valeur effective ne lève
        // aucun callback, la source garderait la valeur brute.
        if (!coercee.Equals((double)baseValue)) c.PlanifierCorrectionValeur();
        return coercee;
    }

    private bool _correctionValeurPlanifiee;

    private void PlanifierCorrectionValeur()
    {
        if (_correctionValeurPlanifiee) return;
        _correctionValeurPlanifiee = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.DataBind, () =>
        {
            _correctionValeurPlanifiee = false;
            SetCurrentValue(ValueProperty, Value);
        });
    }

    // Maximum < 1 : ramené à 1 en valeur effective (avant : réécrit
    // via SetValue, même destruction de Binding que Value).
    // Plafond 100 (v59, sécurité §2.8) : RebuildIcons crée une
    // cellule + 2 Path + un clip par icône ; un Maximum venu de
    // données (binding JSON, base) à 1 000 000 000 gelait l'UI.
    // CHANGEMENT DE COMPORTEMENT (v59) : Maximum effectif borné à
    // [1, 100] ; au-delà de 100 icônes, une note n'est plus lisible
    // de toute façon (même plafond que Pagination, RA5.8).
    private static object CoerceMaximum(DependencyObject d, object baseValue)
    {
        int v = (int)baseValue;
        return Math.Clamp(v, 1, 100);
    }

    private void OnValueChangedInternal(double oldValue, double newValue)
    {
        // La valeur reçue est déjà bornée et arrondie (coercition) :
        // oldValue / newValue sont les valeurs EFFECTIVES, donc
        // ValueChanged se lève une fois par changement effectif.
        // Rafraîchissement visuel coalescé (PERF-09, 2026-12-05) :
        // en rafale de bindings (10 000 poses), RefreshIcons
        // reposait les découpes des icônes à chaque pose alors
        // que seul l'état final de la trame compte — le travail
        // visuel est différé à priorité Render, fusionné par
        // drapeau (même patron que RefreshBarreOutils du
        // RichTextBox). L'événement ValueChanged et les levées
        // UIA restent synchrones ; les chemins structurels
        // (RebuildIcons, pinceaux, template) gardent le
        // rafraîchissement immédiat.
        PlanifierRefreshIcons();
        LeverEvenementsValeurUia(oldValue, newValue);
        if (!SilentUpdate.IsSilent && oldValue != newValue)
        {
            RaiseEvent(new RoutedPropertyChangedEventArgs<double>(
                oldValue, newValue, ValueChangedEvent));
        }
    }

    private void OnMaximumChangedInternal()
    {
        // Maximum a bougé : re-borner la valeur effective (si
        // Maximum descend sous Value, Value suit — CoerceValue ne
        // touche pas aux Bindings), puis reconstruire les étoiles
        // (leur nombre dépend de Maximum).
        CoerceValue(ValueProperty);
        RebuildIcons();
    }

    #endregion

    #region Néon (lueur par icône, pas de texte à flouter)

    // La lueur est appliquée sur la cellule de CHAQUE icône (la
    // couche interne de l'icône, qui contient ses deux Path : vide +
    // rempli), PAS sur le panneau entier ni sur le contrôle (RA8.1 /
    // RA8.2, v54 : avant, l'effet était sur le panneau "PART_StarsPanel"
    // au complet — la lueur suit maintenant chaque icône). Les Path
    // sont des formes, pas du texte : rien à flouter, pas de
    // ClearType à protéger. La lueur d'une cellule suit l'union de
    // ses deux Path : le Path vide est toujours entier, donc une
    // demi-icône luit comme une icône entière (comme avant).
    private Grid? _rootGrid;
    private StackPanel? _starsPanel;

    // --- Accessibilité (UIA, v59 durcissement) ---
    // Peer dédié : le contrôle dérive de Control, sans peer
    // propre — sans cette surcharge, les lecteurs d'écran voient
    // un élément muet. Voir RatingCustomAutomationPeer en fin
    // de fichier.
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RatingCustomAutomationPeer(this);

    // Lève les événements de changement de propriété UIA de la
    // valeur (RangeValue + Value texte). Gardé par
    // ListenerExists : sans client UIA, aucun coût et aucun
    // peer créé. Les événements UIA se lèvent même sous
    // SilentUpdate (ils décrivent l'état, pas l'interaction).
    // Suspension de l'événement Name pendant un
    // changement de Maximum (audit 2026-12-05) : le nom
    // par défaut (« valeur / Maximum ») est alors annoncé
    // une fois par OnMaximumChanged, avec l'ancien
    // Maximum, au lieu d'un nom intermédiaire faux.
    private bool _suspensionNomUia;

    private void LeverEvenementsValeurUia(double oldValue, double newValue)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RatingCustomAutomationPeer peer)
        {
            peer.RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
            peer.RaisePropertyChangedEvent(
                ValuePatternIdentifiers.ValueProperty,
                oldValue.ToString(CultureInfo.InvariantCulture),
                newValue.ToString(CultureInfo.InvariantCulture));
            if (!_suspensionNomUia)
                peer.LeverChangementNomParDefautUia(oldValue, Maximum, newValue, Maximum);
        }
    }

    private void LeverChangementNomMaximumUia(double ancienneValeur, int ancienMaximum, int nouveauMaximum)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RatingCustomAutomationPeer peer)
            peer.LeverChangementNomParDefautUia(ancienneValeur, ancienMaximum, Value, nouveauMaximum);
    }

    private void LeverEvenementPasUia(double ancienPas, double nouveauPas)
    {
        if (ancienPas.Equals(nouveauPas)) return;
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RatingCustomAutomationPeer peer)
            peer.RaisePropertyChangedEvent(
                RangeValuePatternIdentifiers.SmallChangeProperty, ancienPas, nouveauPas);
    }

    private void LeverEvenementBorneUia(AutomationProperty propriete, double oldValue, double newValue)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RatingCustomAutomationPeer peer)
            peer.RaisePropertyChangedEvent(propriete, oldValue, newValue);
    }

    private void LeverEvenementLectureSeuleUia(bool oldValue, bool newValue)
    {
        if (oldValue == newValue) return;
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RatingCustomAutomationPeer peer)
        {
            peer.RaisePropertyChangedEvent(RangeValuePatternIdentifiers.IsReadOnlyProperty, oldValue, newValue);
            peer.RaisePropertyChangedEvent(ValuePatternIdentifiers.IsReadOnlyProperty, oldValue, newValue);
        }
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué — RA6.3, même pattern que NumericUpDownCustom et
        // DatePickerCustom).
        if (_rootGrid != null)
        {
            _rootGrid.MouseLeftButtonDown -= RootGrid_MouseLeftButtonDown;
            _rootGrid.MouseMove -= RootGrid_MouseMove;
            _rootGrid.MouseLeave -= RootGrid_MouseLeave;
        }

        _rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        _starsPanel = GetTemplateChild("PART_StarsPanel") as StackPanel;

        if (_rootGrid != null)
        {
            // Handlers souris sur la grille RACINE (RA7.1) : toute la
            // surface du contrôle réagit, pas juste les étoiles (les
            // espacements entre étoiles comptent aussi — un clic dans
            // l'espacement vaut l'étoile entière à gauche).
            _rootGrid.MouseLeftButtonDown += RootGrid_MouseLeftButtonDown;
            _rootGrid.MouseMove += RootGrid_MouseMove;
            _rootGrid.MouseLeave += RootGrid_MouseLeave;
        }

        RefreshNeon();
        // État visuel initial à partir de la valeur actuelle (RA6.2) :
        // Value a pu être posée en XAML avant que le template existe.
        RebuildIcons();
        AttachBadge(_rootGrid);
        RefreshBadge();
    }

    // BorderBrush / BorderThickness sont héritées de Control (pas de
    // callback possible) : on passe par OnPropertyChanged pour
    // rafraîchir le contour des icônes quand elles changent.
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        if (e.Property == BorderBrushProperty || e.Property == BorderThicknessProperty)
            RefreshIcons();
    }

    private void RefreshNeon()
    {
        if (_starsPanel != null)
        {
            // RA8.1 (v54) : un effet par icône, sur sa cellule — le
            // panneau et la racine restent sans effet (pas de double
            // lueur, RA8.2). Neon = faux : ApplyEffect met Effect à
            // null sur chaque cellule, aucun effet, comme avant.
            _starsPanel.Effect = null;
            Effect = null;
            foreach (Grid cell in _cells)
                NeonHelper.ApplyEffect(cell, Neon, NeonColor, NeonRadius);
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille en surimpression)

    // Pastille badge (v38), créée une seule fois (voir AttachBadge)
    // et ajoutée à la grille racine du template, au-dessus du reste
    // (en Z). Null tant que le template n'est pas appliqué (RA6.4).
    // Le rendu est factorisé dans BadgeHelper (Common.cs) : ici, on
    // ne fait que l'attacher et la rafraîchir.
    private Controls.Border? _badge;

    // Attache la pastille (créée une seule fois) à la grille racine
    // du template. Si le template est réappliqué, on la rattache à
    // la nouvelle grille : Children.Add la détache de l'ancienne.
    private void AttachBadge(Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        if (_badge.Parent == rootGrid) return;
        rootGrid.Children.Add(_badge);
        // La pastille couvre toute la grille (pas juste la cellule
        // 0,0) : son coin est celui du contrôle entier.
        Controls.Grid.SetRowSpan(_badge, Math.Max(1, rootGrid.RowDefinitions.Count));
        Controls.Grid.SetColumnSpan(_badge, Math.Max(1, rootGrid.ColumnDefinitions.Count));
    }

    // Texte, fond et coin pilotés par les DPs BadgeText /
    // BadgeBackground / BadgeForeground / BadgePosition. null =
    // pas de pastille (BadgeText null). Protégée (RA6.1) : les
    // callbacks des DPs peuvent arriver avant OnApplyTemplate.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        // Pastille un peu plus loin du coin (4 px de plus que
        // les autres contrôles) : elle était trop collée aux étoiles.
        BadgeHelper.PositionBadge(_badge, BadgePosition, 4);
    }

    #endregion

    #region Template

    // Le template vit en XAML (Model/RatingCustom.xaml, v59) :
    // grille PART_RootGrid (fond Transparent pour capter les clics
    // partout, RA7.1) + panneau hôte PART_StarsPanel rempli en
    // code (RebuildIcons), désactivé estompé (trigger IsEnabled).

    #endregion

    #region Étoiles : construction + remplissage

    // Une icône = une cellule (Grid) avec deux Path superposés qui
    // partagent la même géométrie : l'icône vide en dessous (toujours
    // entière) et l'icône remplie par-dessus, découpée par un Clip
    // rectangulaire (largeur = fraction remplie × IconSize). Ça donne
    // les icônes pleines, les demi-icônes (Clip à 50 %) et même
    // n'importe quelle fraction — sans image externe. La cellule
    // porte aussi l'effet néon de son icône (RA8.1, voir
    // RefreshNeon) : _cells les garde pour le réappliquer.
    private readonly List<Grid> _cells = new();
    // Dernière fraction posée par icône (optimisation
    // 2026-12-04, MAX-06/HORM-11) : à contexte égal, une icône
    // dont la fraction ne change pas ne reçoit aucune pose —
    // avant, chaque icône de la plage recevait 7 poses DP
    // (Fill×2, Clip, Stroke×2, StrokeThickness×2) par cycle,
    // soit ~230 poses/cycle à Maximum=100 pour ~34 fractions
    // réellement changées.
    private double[]? _fractionsIcones;

    // Dernier contexte de RefreshIcons (optimisation incrémentale).
    private (Brush Rempli, Brush Vide, Brush Survol, Brush? Contour, double Epaisseur, double Taille, bool Apercu, double Affiche, int Nombre)? _dernierContexteIcones;

    private readonly List<Path> _emptyPaths = new();
    private readonly List<Path> _filledPaths = new();
    private readonly List<RectangleGeometry> _filledClips = new();

    // Survol en cours : la valeur prévisualisée (null = pas de survol).
    private double? _hoverValue;
    private bool _isHovering;

    // Premier pinceau non nul (RA5.1) : FilledBrush, sinon or ; etc.
    // Le convertisseur est sans état, une seule instance suffit.
    private static readonly FirstNonNullBrushConverter FirstNonNullConverter = new();

    private static Brush ResolveBrush(params object?[] values)
    {
        object result = FirstNonNullConverter.Convert(
            values!, typeof(Brush), null!, CultureInfo.InvariantCulture);
        if (result is Brush brush) return brush;
        return Media.Brushes.Gray; // ne doit pas arriver (chaque chaîne finit par un pinceau)
    }

    // Précédence des couleurs (v58) : le spécifique prime sur le
    // général. Rempli : FilledBrush, sinon IconColor, sinon or.
    // Survol : HoverBrush, sinon FilledBrush, sinon IconColor,
    // sinon or. Vide : EmptyBrush, sinon gris clair (IconColor ne
    // teinte pas les vides — voir la DP IconColor).
    // Cache (2026-12-04, round 4, MAX-06/HORM-11) : les trois
    // résolutions passaient par le convertisseur (tableau
    // params alloué + Convert) à chaque RefreshIcons, soit
    // 3 appels par cycle de binding. Les pinceaux effectifs
    // ne dépendent que des quatre entrées : on les recalcule
    // seulement quand une entrée change de référence (les
    // callbacks DP des pinceaux appellent RefreshIcons, qui
    // repasse ici et voit la nouvelle entrée).
    private (Brush? Filled, Brush? Icon, Brush? Empty, Brush? Hover,
        Brush Rempli, Brush Vide, Brush Survol)? _pinceauxCache;

    private (Brush Rempli, Brush Vide, Brush Survol) PinceauxEffectifs()
    {
        if (_pinceauxCache is { } c
            && ReferenceEquals(c.Filled, FilledBrush)
            && ReferenceEquals(c.Icon, IconColor)
            && ReferenceEquals(c.Empty, EmptyBrush)
            && ReferenceEquals(c.Hover, HoverBrush))
        {
            return (c.Rempli, c.Vide, c.Survol);
        }
        Brush rempli = ResolveBrush(FilledBrush, IconColor, Media.Brushes.Gold);
        Brush vide = ResolveBrush(EmptyBrush, Media.Brushes.LightGray);
        Brush survol = ResolveBrush(HoverBrush, FilledBrush, IconColor, Media.Brushes.Gold);
        _pinceauxCache = (FilledBrush, IconColor, EmptyBrush, HoverBrush,
            rempli, vide, survol);
        return (rempli, vide, survol);
    }

    // Géométrie d'une étoile à 5 branches dans un carré size × size :
    // 10 sommets, angles tous les 36° en partant du haut (-90°),
    // rayon extérieur = size / 2, rayon intérieur = 0,382 × extérieur
    // (le rapport classique d'une étoile régulière).
    // Géométrie d'une icône selon IconShape (Star = étoile à 10 sommets,
    // Heart = cœur en courbes de Bézier, Circle = rond, Diamond = losange).
    // Toutes les formes tiennent dans un carré de `size` px.
    private static Geometry BuildShapeGeometry(RatingShape shape, double size)
    {
        double centerX = size / 2.0;
        double centerY = size / 2.0;

        if (shape == RatingShape.Circle)
        {
            EllipseGeometry circle = new(new Point(centerX, centerY), size / 2.0, size / 2.0);
            if (circle.CanFreeze) circle.Freeze();
            return circle;
        }

        if (shape == RatingShape.Diamond)
        {
            StreamGeometry diamond = new();
            using (StreamGeometryContext context = diamond.Open())
            {
                context.BeginFigure(new Point(centerX, 0), true, true);
                context.LineTo(new Point(size, centerY), true, false);
                context.LineTo(new Point(centerX, size), true, false);
                context.LineTo(new Point(0, centerY), true, false);
            }
            if (diamond.CanFreeze) diamond.Freeze();
            return diamond;
        }

        if (shape == RatingShape.Heart)
        {
            // Cœur : deux lobes en haut (Bézier), pointe en bas.
            StreamGeometry heart = new();
            using (StreamGeometryContext context = heart.Open())
            {
                context.BeginFigure(new Point(0.50 * size, 0.35 * size), true, true);
                // Lobe gauche : du creux jusqu'à la pointe, par le côté gauche.
                context.BezierTo(new Point(0.28 * size, 0.12 * size), new Point(0.02 * size, 0.22 * size), new Point(0.02 * size, 0.45 * size), true, false);
                context.BezierTo(new Point(0.02 * size, 0.68 * size), new Point(0.28 * size, 0.85 * size), new Point(0.50 * size, 0.95 * size), true, false);
                // Lobe droit : miroir.
                context.BezierTo(new Point(0.72 * size, 0.85 * size), new Point(0.98 * size, 0.68 * size), new Point(0.98 * size, 0.45 * size), true, false);
                context.BezierTo(new Point(0.98 * size, 0.22 * size), new Point(0.72 * size, 0.12 * size), new Point(0.50 * size, 0.35 * size), true, false);
            }
            if (heart.CanFreeze) heart.Freeze();
            return heart;
        }

        if (shape == RatingShape.Flame)
        {
            // Flamme : base large et arrondie, pointe en haut qui
            // penche légèrement (Bézier), avec un TROU en bas : une
            // petite flamme intérieure, creuse (v53, rapport v52 :
            // sans trou, on dirait une feuille — le jaune d'une vraie
            // flamme est vide). Le groupe utilise FillRule EvenOdd :
            // la figure intérieure découpe un vide dans la figure
            // extérieure, le fond transparaît au travers (remplie
            // comme vide, les deux Path partagent cette géométrie).
            StreamGeometry exterieur = new();
            using (StreamGeometryContext context = exterieur.Open())
            {
                context.BeginFigure(new Point(0.50 * size, 0.98 * size), true, true);
                // Côté gauche : de la base jusqu'à la pointe.
                context.BezierTo(new Point(0.20 * size, 0.85 * size), new Point(0.08 * size, 0.55 * size), new Point(0.22 * size, 0.32 * size), true, false);
                context.BezierTo(new Point(0.30 * size, 0.20 * size), new Point(0.42 * size, 0.12 * size), new Point(0.55 * size, 0.02 * size), true, false);
                // Côté droit : de la pointe jusqu'à la base.
                context.BezierTo(new Point(0.62 * size, 0.15 * size), new Point(0.68 * size, 0.28 * size), new Point(0.72 * size, 0.42 * size), true, false);
                context.BezierTo(new Point(0.85 * size, 0.62 * size), new Point(0.82 * size, 0.85 * size), new Point(0.50 * size, 0.98 * size), true, false);
            }
            // Flamme intérieure (le vide) : même allure, plus petite,
            // dans le bas de la flamme (base à 0,90, pointe à 0,42),
            // entièrement DANS la figure extérieure (sinon EvenOdd ne
            // découpe pas proprement).
            StreamGeometry interieur = new();
            using (StreamGeometryContext context = interieur.Open())
            {
                context.BeginFigure(new Point(0.50 * size, 0.90 * size), true, true);
                // Côté gauche : de la base jusqu'à la pointe.
                context.BezierTo(new Point(0.36 * size, 0.82 * size), new Point(0.34 * size, 0.64 * size), new Point(0.44 * size, 0.50 * size), true, false);
                context.BezierTo(new Point(0.48 * size, 0.44 * size), new Point(0.52 * size, 0.42 * size), new Point(0.56 * size, 0.46 * size), true, false);
                // Côté droit : de la pointe jusqu'à la base.
                context.BezierTo(new Point(0.66 * size, 0.58 * size), new Point(0.66 * size, 0.78 * size), new Point(0.50 * size, 0.90 * size), true, false);
            }
            if (exterieur.CanFreeze) exterieur.Freeze();
            if (interieur.CanFreeze) interieur.Freeze();
            GeometryGroup flamme = new() { FillRule = FillRule.EvenOdd };
            flamme.Children.Add(exterieur);
            flamme.Children.Add(interieur);
            if (flamme.CanFreeze) flamme.Freeze();
            return flamme;
        }

        if (shape == RatingShape.Chili)
        {
            // Piment : cosse courbée + petite tige, en deux figures
            // groupées (GeometryGroup).
            StreamGeometry pod = new();
            using (StreamGeometryContext context = pod.Open())
            {
                context.BeginFigure(new Point(0.30 * size, 0.18 * size), true, true);
                // Côté extérieur (gauche) : jusqu'à la pointe, en bas à droite.
                context.BezierTo(new Point(0.15 * size, 0.32 * size), new Point(0.10 * size, 0.58 * size), new Point(0.28 * size, 0.76 * size), true, false);
                context.BezierTo(new Point(0.40 * size, 0.90 * size), new Point(0.60 * size, 0.96 * size), new Point(0.78 * size, 0.88 * size), true, false);
                // Côté intérieur (droite) : on remonte vers le haut.
                context.BezierTo(new Point(0.62 * size, 0.78 * size), new Point(0.45 * size, 0.72 * size), new Point(0.38 * size, 0.55 * size), true, false);
                context.BezierTo(new Point(0.32 * size, 0.40 * size), new Point(0.35 * size, 0.26 * size), new Point(0.42 * size, 0.18 * size), true, false);
            }
            // Tige : petit trait courbé en haut de la cosse.
            StreamGeometry stem = new();
            using (StreamGeometryContext context = stem.Open())
            {
                context.BeginFigure(new Point(0.32 * size, 0.16 * size), true, true);
                context.BezierTo(new Point(0.34 * size, 0.08 * size), new Point(0.38 * size, 0.04 * size), new Point(0.44 * size, 0.02 * size), true, false);
                context.BezierTo(new Point(0.46 * size, 0.06 * size), new Point(0.44 * size, 0.10 * size), new Point(0.40 * size, 0.14 * size), true, false);
            }
            if (pod.CanFreeze) pod.Freeze();
            if (stem.CanFreeze) stem.Freeze();
            GeometryGroup chili = new();
            chili.Children.Add(pod);
            chili.Children.Add(stem);
            if (chili.CanFreeze) chili.Freeze();
            return chili;
        }

        if (shape == RatingShape.Lightning)
        {
            // Éclair : polygone en zigzag (6 sommets).
            StreamGeometry bolt = new();
            using (StreamGeometryContext context = bolt.Open())
            {
                context.BeginFigure(new Point(0.58 * size, 0.00 * size), true, true);
                context.LineTo(new Point(0.25 * size, 0.55 * size), true, false);
                context.LineTo(new Point(0.42 * size, 0.55 * size), true, false);
                context.LineTo(new Point(0.35 * size, 1.00 * size), true, false);
                context.LineTo(new Point(0.78 * size, 0.40 * size), true, false);
                context.LineTo(new Point(0.58 * size, 0.40 * size), true, false);
            }
            if (bolt.CanFreeze) bolt.Freeze();
            return bolt;
        }

        // Star (défaut) : étoile à 10 sommets (5 pointes).
        double outer = size / 2.0;
        double inner = outer * 0.382;

        StreamGeometry geometry = new();
        using (StreamGeometryContext context = geometry.Open())
        {
            for (int i = 0; i < 10; i++)
            {
                double angle = (-90.0 + i * 36.0) * Math.PI / 180.0;
                double radius = i % 2 == 0 ? outer : inner;
                Point point = new(
                    centerX + radius * Math.Cos(angle),
                    centerY + radius * Math.Sin(angle));
                if (i == 0) context.BeginFigure(point, true, true);
                else context.LineTo(point, true, false);
            }
        }
        if (geometry.CanFreeze) geometry.Freeze();
        return geometry;
    }

    // Dernière forme construite (reconstruction incrémentale).
    private (RatingShape Forme, double Taille, double Espacement)? _derniereFormeIcones;

    private void AjouterCellule(int i, int count, double size, double spacing, Geometry iconGeometry)
    {
        Grid cell = new()
        {
            Width = size,
            Height = size,
            // Espacement à droite, sauf après la dernière étoile.
            Margin = new Thickness(0, 0, i < count - 1 ? spacing : 0, 0)
        };

        Path empty = new()
        {
            Data = iconGeometry,
            Width = size,
            Height = size,
            Stretch = Stretch.None
        };
        Path filled = new()
        {
            Data = iconGeometry,
            Width = size,
            Height = size,
            Stretch = Stretch.None
        };
        RectangleGeometry clip = new();
        filled.Clip = clip;

        cell.Children.Add(empty);
        cell.Children.Add(filled);
        _starsPanel!.Children.Add(cell);

        _cells.Add(cell);
        _emptyPaths.Add(empty);
        _filledPaths.Add(filled);
        _filledClips.Add(clip);
    }

    // Reconstruit les icônes (nombre, taille, espacement, forme). Appelée au
    // OnApplyTemplate et quand Maximum / IconSize / IconSpacing / IconShape change.
    private void RebuildIcons()
    {
        if (_starsPanel == null) return;

        int count = Math.Max(0, Maximum);
        double size = Math.Max(1.0, IconSize);
        double spacing = Math.Max(0.0, IconSpacing);

        // Reconstruction incrémentale (optimisation 2026-12-04,
        // VAL-04) : si forme/taille/espacement sont inchangés,
        // on ajoute ou retire seulement les cellules en trop au
        // lieu de tout recréer (Maximum 1000 = 1000 cellules).
        bool memeForme = _derniereFormeIcones is { } forme
            && forme.Forme == IconShape && forme.Taille == size && forme.Espacement == spacing
            && _cells.Count > 0;
        if (memeForme)
        {
            _dernierContexteIcones = null;
            _fractionsIcones = null;
            Geometry geometrie = BuildShapeGeometry(IconShape, size);
            while (_cells.Count > count)
            {
                int dernier = _cells.Count - 1;
                _starsPanel.Children.RemoveAt(dernier);
                _cells.RemoveAt(dernier);
                _emptyPaths.RemoveAt(dernier);
                _filledPaths.RemoveAt(dernier);
                _filledClips.RemoveAt(dernier);
            }
            for (int i = _cells.Count; i < count; i++)
                AjouterCellule(i, count, size, spacing, geometrie);
            // L'espacement de l'ancienne dernière cellule peut
            // devoir réapparaître (ou disparaître) selon le nouveau
            // compte.
            for (int i = 0; i < _cells.Count; i++)
                _cells[i].Margin = new Thickness(0, 0, i < count - 1 ? spacing : 0, 0);
            _derniereFormeIcones = (IconShape, size, spacing);
            RefreshIcons();
            RefreshNeon();
            return;
        }

        _starsPanel.Children.Clear();
        _cells.Clear();
        _dernierContexteIcones = null;
        _fractionsIcones = null;
        _emptyPaths.Clear();
        _filledPaths.Clear();
        _filledClips.Clear();
        _derniereFormeIcones = (IconShape, size, spacing);

        Geometry iconGeometry = BuildShapeGeometry(IconShape, size);

        for (int i = 0; i < count; i++)
        {
            AjouterCellule(i, count, size, spacing, iconGeometry);
        }

        RefreshIcons();
        // Les cellules viennent d'être recréées : réappliquer
        // l'effet néon par icône (RA8.1), sinon les nouvelles
        // cellules n'auraient aucun effet.
        RefreshNeon();
    }

    // Recalcule les couleurs et les découpes selon la valeur affichée
    // (Value, ou la prévisualisation au survol). Appelée à chaque
    // changement de Value / couleurs / survol / template.
    // Coalescence du rafraîchissement visuel des icônes
    // (PERF-09, 2026-12-05) : un seul RefreshIcons par trame
    // au plus sur les chemins valeur/survol.
    private bool _refreshIconesPlanifie;

    private void PlanifierRefreshIcons()
    {
        if (_refreshIconesPlanifie) return;
        _refreshIconesPlanifie = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render, () =>
        {
            _refreshIconesPlanifie = false;
            RefreshIcons();
        });
    }

    private void RefreshIcons()
    {
        // Template pas encore appliqué (Value posée en XAML pendant le
        // parsing, RA6.1 / RA6.4) : rien à dessiner pour l'instant,
        // RebuildIcons au OnApplyTemplate s'en occupera.
        if (_filledPaths.Count == 0) return;

        double display = _isHovering && _hoverValue.HasValue
            ? _hoverValue.Value
            : Value;
        display = ClampAndSnap(display);

        (Brush filledBrush, Brush emptyBrush, Brush hoverBrush) = PinceauxEffectifs();
        double size = Math.Max(1.0, IconSize);
        bool preview = _isHovering && _hoverValue.HasValue;
        // Contour des icônes : BorderBrush / BorderThickness
        // héritées de Control, comme le WPF standard (audit Bordure
        // v58) : BorderBrush null (défaut) = pas de contour, et
        // l'épaisseur est BorderThickness.Left TELLE QUELLE —
        // 0 = pas de contour même si BorderBrush est posée, comme
        // un Border WPF (avant v58, une épaisseur à 0 était
        // remplacée par 1 en silence). Le contour d'un Path est
        // uniforme : seul Left compte, les autres côtés sont
        // ignorés (documenté dans le résumé de classe). Une
        // épaisseur non finie ou négative vaut 0.
        Brush? contour = BorderBrush;
        double epaisseurContour = contour == null
            || !double.IsFinite(BorderThickness.Left)
            ? 0
            : Math.Max(0, BorderThickness.Left);

        // Rafraîchissement incrémental (optimisation 2026-12-04,
        // PERF-09/MAX-06) : quand seuls la valeur affichée change
        // (mêmes pinceaux, contour, taille, mode aperçu), seules
        // les icônes entre l'ancienne et la nouvelle valeur
        // changent de fraction — les autres gardent leurs
        // propriétés (aucun set, aucune invalidation de rendu).
        // Avec Maximum = 100 et 10 000 poses, l'ancien balayage
        // complet coûtait ~6 M de poses de propriétés.
        bool memeContexte = _dernierContexteIcones is { } ctx
            && ReferenceEquals(ctx.Rempli, filledBrush)
            && ReferenceEquals(ctx.Vide, emptyBrush)
            && ReferenceEquals(ctx.Survol, hoverBrush)
            && ReferenceEquals(ctx.Contour, contour)
            && ctx.Epaisseur == epaisseurContour
            && ctx.Taille == size
            && ctx.Apercu == preview
            && ctx.Nombre == _filledPaths.Count;
        int debut = 0;
        int fin = _filledPaths.Count - 1;
        if (memeContexte)
        {
            double ancien = _dernierContexteIcones!.Value.Affiche;
            debut = Math.Max(0, (int)Math.Floor(Math.Min(ancien, display)));
            fin = Math.Min(_filledPaths.Count - 1, (int)Math.Ceiling(Math.Max(ancien, display)));
        }
        double ancienAffiche = memeContexte ? _dernierContexteIcones!.Value.Affiche : double.NaN;
        _dernierContexteIcones = (filledBrush, emptyBrush, hoverBrush, contour, epaisseurContour, size, preview, display, _filledPaths.Count);

        // Rien à redessiner : même contexte, même valeur affichée.
        if (memeContexte && display == ancienAffiche) return;

        if (_fractionsIcones == null || _fractionsIcones.Length != _filledPaths.Count)
        {
            _fractionsIcones = new double[_filledPaths.Count];
            Array.Fill(_fractionsIcones, double.NaN);
        }

        for (int i = debut; i <= fin; i++)
        {
            // Fraction remplie de cette icône : 1 = pleine, 0,5 =
            // moitié, 0 = vide. (Value = 3,5 : icônes 0-2 pleines,
            // icône 3 à moitié, icône 4 vide.)
            double fraction = Math.Max(0, Math.Min(1, display - i));
            if (memeContexte)
            {
                // Contexte égal : pinceaux et contour sont déjà
                // posés ; seule la découpe suit la fraction, et
                // seulement si elle change (1 pose au lieu de 7).
                if (_fractionsIcones[i] == fraction) continue;
                _filledClips[i].Rect = new Rect(0, 0, size * fraction, size);
            }
            else
            {
                _emptyPaths[i].Fill = emptyBrush;
                _filledPaths[i].Fill = preview ? hoverBrush : filledBrush;
                _filledClips[i].Rect = new Rect(0, 0, size * fraction, size);
                _emptyPaths[i].Stroke = contour;
                _emptyPaths[i].StrokeThickness = epaisseurContour;
                _filledPaths[i].Stroke = contour;
                _filledPaths[i].StrokeThickness = epaisseurContour;
            }
            _fractionsIcones[i] = fraction;
        }
    }

    #endregion

    #region Souris : survol + clic (sur la grille racine, RA7.1)

    // Convertit une position (relative au panneau des étoiles) en
    // valeur : chaque icône occupe IconSize + IconSpacing de large.
    // Un clic dans l'espacement après une étoile vaut l'étoile entière
    // (on ne laisse pas de « trou » incliquable entre deux étoiles).
    // À gauche de la première étoile : 0 (désélection).
    private double ValueFromPosition(Point position)
    {
        if (Maximum <= 0) return 0;

        double size = Math.Max(1.0, IconSize);
        double spacing = Math.Max(0.0, IconSpacing);
        double cell = size + spacing;

        // RTL (audit exhaustif 2026-12-05) : le StackPanel
        // horizontal miroir les cellules (la première étoile
        // est à droite) mais GetPosition rend un X physique
        // depuis la gauche — sans conversion, cliquer
        // l'étoile visuellement première donnait Maximum. On
        // convertit en distance depuis le bord de départ.
        double x = position.X;
        if (FlowDirection == FlowDirection.RightToLeft && _starsPanel != null)
            x = _starsPanel.ActualWidth - x;

        if (x <= 0) return 0;

        int index = (int)Math.Floor(x / cell);
        if (index >= Maximum) return Maximum;

        double localX = x - index * cell;
        if (localX >= size) return index + 1;
        if (AllowHalfIcons) return index + (localX < size / 2.0 ? 0.5 : 1.0);
        return index + 1.0;
    }

    private void RootGrid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_starsPanel == null) return;
        if (IsReadOnly || !IsEnabled) return;

        // Le focus au clic (RA7.2) : les flèches marchent tout de
        // suite après, sans Tab d'abord.
        Focus();

        // La position est prise ici (pas besoin d'avoir bougé la
        // souris avant : MouseMove n'a pas forcément eu lieu).
        double value = ValueFromPosition(e.GetPosition(_starsPanel));
        // SetCurrentValue : le clic met à jour la source d'un
        // Binding TwoWay sans le détruire (v54, lot H).
        if (value != Value) SetCurrentValue(ValueProperty, value);
        else PlanifierRefreshIcons();
        e.Handled = true;
    }

    private void RootGrid_MouseMove(object sender, MouseEventArgs e)
    {
        if (_starsPanel == null) return;
        if (IsReadOnly || !IsEnabled)
        {
            ClearHover();
            return;
        }

        double value = ValueFromPosition(e.GetPosition(_starsPanel));
        if (!_hoverValue.HasValue || _hoverValue.Value != value)
        {
            _hoverValue = value;
            _isHovering = true;
            PlanifierRefreshIcons();
        }
    }

    private void RootGrid_MouseLeave(object sender, MouseEventArgs e)
    {
        ClearHover();
    }

    private void ClearHover()
    {
        if (_isHovering || _hoverValue.HasValue)
        {
            _isHovering = false;
            _hoverValue = null;
            PlanifierRefreshIcons();
        }
    }

    #endregion

    #region Clavier : flèches, Début, Fin (la base ne les gère pas, RA4.3)

    /// <summary>OnKeyDown(KeyEventArgs).</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (IsReadOnly || !IsEnabled)
        {
            base.OnKeyDown(e);
            return;
        }

        double step = AllowHalfIcons ? 0.5 : 1.0;
        // RTL (audit exhaustif 2026-12-05) : Left augmente,
        // Right diminue (parité Slider natif).
        Key touche = e.Key;
        if (FlowDirection == FlowDirection.RightToLeft)
        {
            if (touche == Key.Left) touche = Key.Right;
            else if (touche == Key.Right) touche = Key.Left;
        }
        switch (touche)
        {
            // SetCurrentValue partout (v54, lot H) : le clavier met
            // à jour la source d'un Binding TwoWay sans le détruire.
            // Le bornage / arrondi est fait par la coercition.
            case Key.Right:
            case Key.Up:
                SetCurrentValue(ValueProperty, Value + step);
                e.Handled = true;
                break;
            case Key.Left:
            case Key.Down:
                SetCurrentValue(ValueProperty, Value - step);
                e.Handled = true;
                break;
            case Key.Home:
                SetCurrentValue(ValueProperty, 0.0);
                e.Handled = true;
                break;
            case Key.End:
                SetCurrentValue(ValueProperty, (double)Maximum);
                e.Handled = true;
                break;
            default:
                base.OnKeyDown(e);
                break;
        }
    }

    #endregion
}

/// <summary>
/// Peer UIA de <see cref="RatingCustom"/> (v59,
/// durcissement) : RangeValue + Value (texte invariant).
/// Type UIA : Slider (valeur réglable au clavier comme un
/// curseur ; WPF n'a pas de type Rating). Plage : 0..
/// Maximum (nombre d'icônes). SmallChange = pas
/// d'arrondissement du contrôle (0,5 si AllowHalfIcons,
/// sinon 1), LargeChange = 1 (une icône pleine).
/// IsReadOnly = IsReadOnly du contrôle ou contrôle
/// désactivé. SetValue passe par SetCurrentValue : la
/// coercition borne et arrondit sans détruire un Binding
/// TwoWay. Nom par défaut : « valeur / Maximum » en
/// invariant (ex. « 3.5 / 5 ») ; un AutomationProperties.Name
/// posé par l'app a toujours priorité.
/// </summary>
public class RatingCustomAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider, IValueProvider
{
    private readonly RatingCustom _owner;

    /// <summary>Crée le peer UIA du contrôle.</summary>
    public RatingCustomAutomationPeer(RatingCustom owner) : base(owner)
    {
        _owner = owner;
        _owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA (audit UIA, équipe B) — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    // (Balayage anomalies latentes 2026-12-05 : garde
    // étendue aux peers que l'audit n'avait pas couverts.)
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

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

    // Badge en ItemStatus (décision 19, Samuel 2026-12-06) :
    // la pastille reste Raw-only, son texte est annoncé
    // avec le contrôle — sémantique partagée
    // UiaHelper.StatutBadge (texte affiché, point =
    // « notification » localisé, null = aucun statut,
    // ItemStatus posé par l'app prioritaire).
    /// <inheritdoc/>
    protected override string GetItemStatusCore()
    {
        string? pose = null;
        string? texte = null;
        try { pose = base.GetItemStatusCore(); }
        catch { /* repli badge ci-dessous */ }
        // Lecture DP gardée : un peer ne lève jamais
        // (appel hors thread d'interface = repli, pas
        // de renvoi synchrone pendant une lecture UIA).
        try { texte = (Owner as RatingCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        // Ancienne valeur réelle (audit 2026-12-05) :
        // IsReadOnly dépend aussi du IsReadOnly propre du
        // contrôle — l'ancien « !readOnly » fabriquait une
        // transition fausse quand le contrôle était déjà
        // en lecture seule (événement parasite, ancien
        // faux). On recompose l'ancien état.
        bool ancienReadOnly = _owner.IsReadOnly || !(bool)e.OldValue;
        bool readOnly = IsReadOnly;
        if (ancienReadOnly == readOnly) return;
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
        RaisePropertyChangedEvent(ValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(RatingCustom);

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetHelpTextCore de base passe par
    // le ToolTip FrameworkElement et son GetPlainText
    // (Content.ToString d'un ContentControl). Repli gardé :
    // la valeur posée par AutomationProperties, lue
    // directement. (GetNameCore ci-dessus ne touche aucun
    // objet consommateur : nom posé ou valeur numérique.)
    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(_owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        // Chaîne de nom de la base (audit 2026-12-05) :
        // Name, puis étiquette LabeledBy gardée, puis
        // repli « valeur / Maximum » documenté.
        string name = AutomationProperties.GetName(_owner);
        if (!string.IsNullOrEmpty(name)) return name;
        string etiquette = NomEtiquette();
        return string.IsNullOrEmpty(etiquette) ? TexteNom(_owner.Value, _owner.Maximum) : etiquette;
    }

    private string NomEtiquette()
    {
        try { return GetLabeledByCore()?.GetName() ?? string.Empty; }
        catch { return string.Empty; }
    }

    private bool NomParDefautActif()
        => string.IsNullOrEmpty(AutomationProperties.GetName(_owner))
           && string.IsNullOrEmpty(NomEtiquette());

    internal void LeverChangementNomParDefautUia(double ancienneValeur, int ancienMaximum, double nouvelleValeur, int nouveauMaximum)
    {
        if (!NomParDefautActif()) return;
        string ancienNom = TexteNom(ancienneValeur, ancienMaximum);
        string nouveauNom = TexteNom(nouvelleValeur, nouveauMaximum);
        if (ancienNom == nouveauNom) return;
        RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, ancienNom, nouveauNom);
    }

    private static string TexteNom(double valeur, int maximum)
        => TexteValeur(valeur) + " / " + maximum.ToString(CultureInfo.InvariantCulture);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
        // Les étoiles sont décoratives (la valeur voyage
        // par RangeValue) : sans cette surcharge, la
        // marche visuelle de la base expose chaque
        // cellule et chaque Path comme éléments Custom
        // (audit 2026-12-05 — jusqu'à ~300 peers de bruit
        // à Maximum = 100 dans l'arbre UIA).
        => new List<AutomationPeer>();

    /// <inheritdoc/>
    protected override System.Windows.Point GetClickablePointCore()
        // Comme SliderAutomationPeer de base : pas de
        // point cliquable — un clic au centre choisirait
        // une étoile du milieu (effet de bord).
        => new System.Windows.Point(double.NaN, double.NaN);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => _owner.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.RangeValue || patternInterface == PatternInterface.Value)
            return this;
        return base.GetPattern(patternInterface);
    }

    // IRangeValueProvider
    /// <summary>Borne minimale de la plage (RangeValue).</summary>
    public double Minimum => 0.0;
    /// <summary>Borne maximale de la plage (RangeValue).</summary>
    public double Maximum => _owner.Maximum;
    /// <summary>Valeur courante de la plage (RangeValue).</summary>
    public double Value => _owner.Value;
    /// <summary>Petit pas de la plage (RangeValue).</summary>
    public double SmallChange => _owner.AllowHalfIcons ? 0.5 : 1.0;
    /// <summary>Grand pas de la plage (RangeValue).</summary>
    public double LargeChange => 1.0;
    /// <summary>Vrai si la valeur ne peut pas être réglée par UIA (RangeValue / Value).</summary>
    public bool IsReadOnly => _owner.IsReadOnly || !_owner.IsEnabled;

    /// <summary>Règle la valeur par UIA (bornée par la coercition du contrôle).</summary>
    public void SetValue(double value)
    {
        // Désactivé = ElementNotEnabledException (peers
        // de base), lecture seule propre =
        // InvalidOperationException, non fini =
        // ArgumentException (audit 2026-12-05). Hors
        // bornes fini : coercition + arrondi, choix
        // documenté du contrôle.
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        if (_owner.IsReadOnly) throw new InvalidOperationException("RatingCustom is read-only.");
        if (!double.IsFinite(value)) throw new ArgumentException("Invalid numeric value.", nameof(value));
        _owner.SetCurrentValue(RatingCustom.ValueProperty, value);
    }

    // IValueProvider
    string IValueProvider.Value => TexteValeur(_owner.Value);
    bool IValueProvider.IsReadOnly => IsReadOnly;

    void IValueProvider.SetValue(string value)
    {
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        if (_owner.IsReadOnly) throw new InvalidOperationException("RatingCustom is read-only.");
        if (value == null) throw new ArgumentNullException(nameof(value));
        if (value.Length > 256) throw new ArgumentException("Invalid numeric value.", nameof(value));
        // Invariant d'abord (aller-retour du getter),
        // culture courante en secours (« 3,5 » fr-CA),
        // non finis refusés (audit 2026-12-05).
        if ((!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
             && !double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out parsed))
            || !double.IsFinite(parsed))
            throw new ArgumentException("Invalid numeric value.", nameof(value));
        _owner.SetCurrentValue(RatingCustom.ValueProperty, parsed);
    }

    private static string TexteValeur(double value) => value.ToString(CultureInfo.InvariantCulture);
}
