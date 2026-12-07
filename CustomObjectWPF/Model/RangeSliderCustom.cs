// CustomObjectWPF — RangeSliderCustom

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
/// Quelle pastille du RangeSliderCustom a été glissée : la basse
/// (Lower, LowerValue) ou la haute (Upper, UpperValue). Comme
/// Visibility en WPF : des options prédéfinies, pas du texte libre.
/// Sert dans RangeDragCompletedEventArgs (événement DragCompleted,
/// nouveau v56) pour savoir quelle borne vient d'être relâchée.
/// </summary>
public enum RangeThumb
{
    /// <summary>La pastille basse (LowerValue).</summary>
    Lower,

    /// <summary>La pastille haute (UpperValue).</summary>
    Upper
}

/// <summary>
/// Arguments de l'événement DragCompleted du RangeSliderCustom
/// (nouveau v56) : quelle pastille vient d'être relâchée, si le
/// glissement a été annulé, et le déplacement total du geste.
/// Les valeurs finales sont dans LowerValue / UpperValue du
/// contrôle (sender) : elles sont déjà bornées au relâchement.
/// (Même forme que SuggestionSelectedEventArgs dans
/// AutoCompleteBoxCustom : constructeur avec l'événement routé,
/// propriétés en lecture seule.)
/// </summary>
public class RangeDragCompletedEventArgs : RoutedEventArgs
{
    /// <summary>RangeDragCompletedEventArgs(RoutedEvent, RangeThumb, bool, double, double).</summary>
    public RangeDragCompletedEventArgs(
        RoutedEvent routedEvent,
        RangeThumb draggedThumb,
        bool canceled,
        double horizontalChange,
        double verticalChange)
        : base(routedEvent)
    {
        DraggedThumb = draggedThumb;
        Canceled = canceled;
        HorizontalChange = horizontalChange;
        VerticalChange = verticalChange;
    }

    /// <summary>La pastille relâchée : Lower (borne basse) ou Upper (borne haute).</summary>
    public RangeThumb DraggedThumb { get; }

    /// <summary>Vrai si le glissement a été annulé (ex. : Échap pendant le drag), comme DragCompletedEventArgs.Canceled du Thumb de WPF.</summary>
    public bool Canceled { get; }

    /// <summary>Déplacement horizontal total du geste, en pixels (0 si la pastille n'a pas bougé).</summary>
    public double HorizontalChange { get; }

    /// <summary>Déplacement vertical total du geste, en pixels (utile en Orientation Vertical).</summary>
    public double VerticalChange { get; }
    // Invocation typée (VAL-13) : sans cette surcharge, WPF
    // appelle le handler par DynamicInvoke et emballe son
    // exception dans TargetInvocationException ; l'appel
    // direct la laisse remonter telle quelle (parité WPF :
    // ses EventArgs typés font pareil). Repli sur la base
    // pour un handler d'un autre type de délégué (ex. :
    // RoutedEventHandler posé par AddHandler).
    /// <summary>InvokeEventHandler : appel direct du handler typé, exception du handler remontée telle quelle (VAL-13).</summary>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is RangeDragCompletedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>
/// Handler de l'événement DragCompleted du RangeSliderCustom.
/// </summary>
public delegate void RangeDragCompletedEventHandler(object sender, RangeDragCompletedEventArgs e);

/// <summary>
/// Slider à deux pastilles pour choisir une PLAGE (min / max) :
/// glisser de chaque pastille, clic sur la piste = la pastille la
/// plus proche saute là, flèches du clavier sur la pastille active.
/// Pour un prix (20 € – 80 €), un âge min / max, une plage de
/// température… Le SliderCustom (une seule valeur) ne fait pas ça.
///
/// Classe de base (RA4.1) : Control. WPF n'a pas de slider à deux
/// pastilles (Slider n'a qu'une seule Value, on ne peut pas en
/// ajouter une deuxième par héritage proprement) : rien d'hérité ne
/// fait le travail, donc on part de Control et on dessine tout.
/// Orientation est déclarée ici : Control n'en a pas (contrairement
/// à Slider, qui l'hérite de sa base).
/// Le clavier (flèches, Début, Fin, PgHaut, PgBas) est géré ici :
/// la base Control ne touche pas aux flèches, donc pas de double
/// déplacement (RA4.3). Les pas du clavier sont réglables
/// (SmallChange / LargeChange, nouveau v54 — mêmes noms et mêmes
/// défauts 1 / 10 que RangeBase / SliderCustom).
/// DragCompleted (nouveau v56) signale le relâchement d'une
/// pastille, une seule fois à la fin du geste (e.DraggedThumb
/// dit laquelle : RangeThumb.Lower ou RangeThumb.Upper).
///
/// Règle d'ordre (documentée, pas devinée) : LowerValue est TOUJOURS
/// &lt;= UpperValue. Quand on glisse une pastille sur l'autre, elle
/// est BLOQUÉE à l'autre pastille (elle ne la dépasse pas, elle ne
/// l'échange pas) : la pastille de gauche reste la borne basse, celle
/// de droite reste la borne haute — sinon on ne saurait plus laquelle
/// est laquelle au clavier et dans le binding. Poser LowerValue au-
/// dessus de UpperValue en code / XAML la ramène à UpperValue (et
/// l'inverse pour UpperValue).
/// Quand les deux pastilles sont superposées, c'est la pastille haute
/// (Upper) qui est au-dessus à la souris ; la pastille basse reste
/// déplaçable au clavier (c'est la pastille active par défaut) ou par
/// un clic sur la piste (à égalité de distance, c'est la plus proche
/// qui bouge, donc la basse en cas d'égalité).
///
/// NOTE — pas de Watermark (RA4.5.a) : il n'y a pas de texte à saisir,
/// un texte d'aide n'aurait aucun sens ici. Pas de TrackHeight :
/// la piste garde 6 px comme le SliderCustom (volontaire, pour
/// garder la même silhouette ; une propriété TrackHeight pourra
/// s'ajouter plus tard si on la demande). ValueTooltip (bulle de
/// valeur) : comme le SliderCustom, une bulle par pastille (v45) ou
/// une seule bulle « 20 – 80 » avec ValueTooltipCombined (v46).
/// ShowValuesLabel (v53) : le même « 20 – 80 », mais en label permanent sous le slider.
/// Pas de Background blanc posé (comme SliderCustom) : le fond reste
/// transparent, la partie visible c'est la piste — un fond blanc
/// peindrait un rectangle derrière le slider sur une fenêtre sombre.
/// Foreground noir par défaut (SetValue, RA5.4, comme SliderCustom).
/// Badge (v38, comme le Néon) : BadgeText / BadgePosition /
/// BadgeBackground / BadgeForeground — pastille factorisée via
/// BadgeHelper (Common.cs), une seule instance rattachée à la grille
/// racine du template. BadgeText null = pas de badge.
///
/// RENDU v38 : la v37 n'affichait presque rien. Causes trouvées
/// (les maths de PositionThumbs sont bonnes, le bug est ailleurs) :
/// 1) PositionThumbs() figeait des zéros — appelée dans
/// OnApplyTemplate alors que la piste n'est pas encore mise en page
/// (ActualWidth = 0), elle posait les pastilles à 0 et la plage à 0,
/// et rien ne la rappelait ensuite avec la vraie taille ;
/// 2) sans Width explicite le contrôle ne mesurait que 18 px (la
/// pastille) — piste de longueur 0, pastilles empilées, plage
/// invisible (l'exemple du README n'a pas de Width) ;
/// 3) les deux pastilles partageaient UNE seule instance de template
/// et leur taille ne venait que des bindings internes du template.
/// Correctifs : PositionThumbs() ne touche plus rien tant que la
/// piste vaut 0 + rappel sur SizeChanged de la piste, taille de base
/// 200 px dans le sens du slider (RA5.7) quand le parent laisse le
/// contrôle se dimensionner, Width/Height explicites sur les
/// pastilles, une instance de template par pastille.
///
/// Utilisation de base (XAML) :
///   &lt;custom:RangeSliderCustom LowerValue="20" UpperValue="80" /&gt;
///   &lt;custom:RangeSliderCustom Minimum="0" Maximum="200" LowerValue="20" UpperValue="80" /&gt;
/// En code : double bas = monSlider.LowerValue; monSlider.UpperValue = 90;
///
/// Template en XAML (Model/RangeSliderCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59 lot 5B) : l'orientation est gérée
/// par un trigger du template (avant la v59, le template était
/// reconstruit en code quand Orientation changeait). Les
/// parties nommées PART_... sont le contrat du template (voir
/// [TemplatePart] ci-dessous). Le sous-template des pastilles
/// est une ressource XAML partagée : WPF instancie un arbre
/// visuel par pastille et la taille explicite de chaque
/// pastille (fix v38) est posée sur les Thumb eux-mêmes, donc
/// le partage de l'objet template ne réintroduit pas le
/// défaut v38 (taille lue seulement dans le template). Le
/// positionnement piste / plage / pastilles reste en code
/// (PositionThumbs).
/// </summary>
[TemplatePart(Name = "PART_RangeGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_TrackBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_FillBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_FrameBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_LowerThumb", Type = typeof(Thumb))]
[TemplatePart(Name = "PART_UpperThumb", Type = typeof(Thumb))]
[TemplatePart(Name = "PART_ValuesLabel", Type = typeof(TextBlock))]
public class RangeSliderCustom : Control
{
    // v59 : le template vit en XAML (Model/RangeSliderCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur RangeSliderCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static RangeSliderCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RangeSliderCustom),
            new FrameworkPropertyMetadata(typeof(RangeSliderCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(RangeSliderCustom));
    }

    #region Dependency Properties

    /// <summary>
    /// La plus petite valeur possible. Défaut : 0. Si Minimum monte
    /// au-dessus de Maximum, Maximum est remonté à Minimum. Les
    /// bornes effectives sont toujours finies : Minimum NaN ou
    /// -infini est ramené au défaut 0, Minimum +infini est borné à
    /// Maximum (correctif v57, C6 ; -infini corrigé après le
    /// journal StressTest du 2026-12-04, VAL-02) — LowerValue et
    /// UpperValue restent donc finis en tout temps.
    /// </summary>
    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(
            nameof(Minimum),
            typeof(double),
            typeof(RangeSliderCustom),
            new PropertyMetadata(0.0, OnMinimumChanged, CoerceMinimum));

    private static void OnMinimumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RangeSliderCustom control)
        {
            // Borne annoncée avant la re-coercition des
            // valeurs (précédent RangeBase, audit 2026-12-05).
            control.LeverEvenementBorneUia(
                RangeValuePatternIdentifiers.MinimumProperty,
                (double)e.OldValue, (double)e.NewValue);
            control.OnMinimumChangedInternal();
        }
    }

    // Accessibilité (UIA, audit 2026-12-05) : les pas
    // RangeValue suivent SmallChange / LargeChange —
    // annoncer le nouveau pas (amplitude positive,
    // comme le peer l'expose).
    private static void OnPasChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RangeSliderCustom control)
            control.LeverEvenementPasUia(
                e.Property == SmallChangeProperty
                    ? RangeValuePatternIdentifiers.SmallChangeProperty
                    : RangeValuePatternIdentifiers.LargeChangeProperty,
                Math.Abs((double)e.OldValue), Math.Abs((double)e.NewValue));
    }

    /// <summary>
    /// La plus grande valeur possible. Défaut : 100. Si Maximum
    /// descend sous Minimum, il est remonté à Minimum. Les bornes
    /// effectives sont toujours finies : Maximum NaN ou +infini est
    /// ramené au défaut 100, Maximum -infini est remonté à
    /// Minimum — LowerValue et UpperValue restent donc finis en
    /// tout temps.
    /// </summary>
    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum),
            typeof(double),
            typeof(RangeSliderCustom),
            new PropertyMetadata(100.0, OnMaximumChanged, CoerceMaximum));

    private static void OnMaximumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RangeSliderCustom control)
        {
            // Pas d'événement Maximum ici (audit
            // 2026-12-05) : le Maximum RangeValue du peer
            // est UpperValue (la borne atteignable par
            // LowerValue), pas le Maximum du contrôle —
            // son événement part quand UpperValue bouge
            // (LeverEvenementTexteUia). Le Maximum du
            // contrôle reste visible dans le texte Value.
            control.OnMaximumChangedInternal();
        }
    }

    /// <summary>
    /// La borne basse de la plage (bindable dans les deux sens).
    /// Défaut : 0. Toujours &lt;= UpperValue : une valeur au-dessus
    /// de UpperValue est ramenée à UpperValue ; un NaN devient
    /// Minimum. Le changement lève LowerValueChanged (ancien /
    /// nouveau).
    /// </summary>
    public static readonly DependencyProperty LowerValueProperty =
        DependencyProperty.Register(
            nameof(LowerValue),
            typeof(double),
            typeof(RangeSliderCustom),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnLowerValueChanged,
                CoerceLowerValue));

    private static void OnLowerValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RangeSliderCustom control)
        {
            control.OnLowerValueChangedInternal((double)e.OldValue, (double)e.NewValue);
        }
    }

    /// <summary>
    /// La borne haute de la plage (bindable dans les deux sens).
    /// Défaut : 100. Toujours &gt;= LowerValue : une valeur sous
    /// LowerValue est ramenée à LowerValue ; un NaN devient Maximum.
    /// Le changement lève UpperValueChanged (ancien / nouveau).
    /// </summary>
    public static readonly DependencyProperty UpperValueProperty =
        DependencyProperty.Register(
            nameof(UpperValue),
            typeof(double),
            typeof(RangeSliderCustom),
            new FrameworkPropertyMetadata(
                100.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnUpperValueChanged,
                CoerceUpperValue));

    private static void OnUpperValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RangeSliderCustom control)
        {
            control.OnUpperValueChangedInternal((double)e.OldValue, (double)e.NewValue);
        }
    }

    /// <summary>
    /// Pas des flèches du clavier (nouveau v54). Défaut : 1 — la
    /// valeur codée en dur avant, donc aucun changement de
    /// comportement par défaut. Mêmes nom et défaut que
    /// RangeBase.SmallChange (SliderCustom l'hérite ; ce contrôle
    /// part de Control, RA4.1, il le déclare donc ici — RA4.4 /
    /// RA4.5.a). Un pas négatif inverse le sens des flèches, 0 les
    /// rend immobiles (respectés tels quels, comme les pas du
    /// TimePicker) ; NaN / infini retombe sur le défaut 1
    /// (coercition, style lot G).
    /// </summary>
    public static readonly DependencyProperty SmallChangeProperty =
        DependencyProperty.Register(
            nameof(SmallChange),
            typeof(double),
            typeof(RangeSliderCustom),
            new PropertyMetadata(1.0, OnPasChanged, CoerceSmallChange));

    /// <summary>
    /// Pas de PgHaut / PgBas au clavier (nouveau v54). Défaut : 10
    /// — la valeur codée en dur avant. Mêmes nom et défaut que
    /// RangeBase.LargeChange. Négatif / 0 respectés, NaN / infini
    /// retombe sur le défaut 10 (coercition, style lot G).
    /// </summary>
    public static readonly DependencyProperty LargeChangeProperty =
        DependencyProperty.Register(
            nameof(LargeChange),
            typeof(double),
            typeof(RangeSliderCustom),
            new PropertyMetadata(10.0, OnPasChanged, CoerceLargeChange));

    /// <summary>
    /// Couleur de la plage entre les deux pastilles. Défaut : cyan
    /// #FF00D1FF (posé directement dans le DP, comme le SliderCustom
    /// — la retombée par MultiBinding + convertisseur ne produisait
    /// rien, la plage restait invisible quand FillBrush était null).
    /// Un Style peut toujours poser FillBrush (priorité sur le défaut).
    /// </summary>
    public static readonly DependencyProperty FillBrushProperty =
        DependencyProperty.Register(
            nameof(FillBrush),
            typeof(Brush),
            typeof(RangeSliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => FillBrushProperty)));

    /// <summary>
    /// Couleur de la piste (toute la barre). Défaut : gris #FF555555
    /// (posé directement dans le DP, comme le SliderCustom — voir
    /// FillBrush pour la raison).
    /// </summary>
    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(
            nameof(TrackBrush),
            typeof(Brush),
            typeof(RangeSliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF555555")), null, FreezableHelper.CoercerPour(() => TrackBrushProperty)));

    /// <summary>
    /// Couleur des deux pastilles. Défaut : cyan #FF00D1FF (posé
    /// directement dans le DP, comme le SliderCustom — voir
    /// FillBrush pour la raison). Les deux pastilles ont la même
    /// couleur (une seule propriété, comme le SliderCustom n'a
    /// qu'un seul ThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ThumbBrush),
            typeof(Brush),
            typeof(RangeSliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => ThumbBrushProperty)));

    /// <summary>
    /// Diamètre (en px) des pastilles. Défaut : 18 (comme le
    /// SliderCustom).
    /// </summary>
    public static readonly DependencyProperty ThumbSizeProperty =
        DependencyProperty.Register(
            nameof(ThumbSize),
            typeof(double),
            typeof(RangeSliderCustom),
            new PropertyMetadata(18.0, null, CoerceThumbSize));

    /// <summary>
    /// Sens du slider : Horizontal (défaut) ou Vertical.
    /// Control n'a pas d'Orientation (contrairement à Slider) :
    /// elle est déclarée ici. Changer l'Orientation échange
    /// les alignements par trigger du template XAML (comme le
    /// SliderCustom, v59).
    /// </summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(RangeSliderCustom),
            new PropertyMetadata(Orientation.Horizontal));

    /// <summary>
    /// Coins arrondis de la piste, de la plage et des pastilles.
    /// Défaut : 1000 = pilule (comme la piste du SliderCustom).
    /// 0 = coins vifs. Un coin non fini ou négatif est ramené
    /// à 0 par coercition (v59, lot 5B — même garde que le
    /// SliderCustom, W8 : la Border ne reçoit jamais un rayon
    /// illisible) ; les valeurs finies >= 0 passent inchangées.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(RangeSliderCustom),
            new PropertyMetadata(new CornerRadius(1000), null, CoerceCornerRadius));

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(RangeSliderCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(RangeSliderCustom),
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
            typeof(RangeSliderCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RangeSliderCustom control) control.RefreshNeon();
    }

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3", "Nouveau"). Défaut :
    /// null = pas de badge. Vide ("") = simple point, sans texte
    /// (c'est BadgeHelper qui tranche).
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(RangeSliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Le coin où se pose la pastille badge. Défaut : TopRight
    /// (en haut à droite, le coin classique d'un badge).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(RangeSliderCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. Défaut : null = rouge vif
    /// #FFE53935, via BadgeHelper (RA5.1 : le défaut reste null,
    /// la retombée vit dans le rendu, pas dans le DP).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(RangeSliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. Défaut : null =
    /// blanc, via BadgeHelper (RA5.1).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(RangeSliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(RangeSliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(RangeSliderCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));


    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RangeSliderCustom control)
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

    /// <summary>
    /// Affiche une bulle avec la valeur pendant qu'on glisse une
    /// pastille. Faux par défaut (pas de bulle). Une bulle par
    /// pastille par défaut : celle qu'on glisse montre sa valeur
    /// (LowerValue pour la basse, UpperValue pour la haute) ; avec
    /// ValueTooltipCombined, une seule bulle « 20 – 80 ». Même
    /// pattern que le SliderCustom (v45).
    /// </summary>
    public static readonly DependencyProperty ValueTooltipProperty =
        DependencyProperty.Register(
            nameof(ValueTooltip),
            typeof(bool),
            typeof(RangeSliderCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Format des valeurs dans les bulles (ex. « 0 % »). : "0.0", "0 %").
    /// « 0.## » par défaut : 2 décimales max, pour ne pas afficher
    /// un méga-float quand on glisse. Null = la valeur telle quelle.
    /// Un format invalide est ignoré.
    /// </summary>
    public static readonly DependencyProperty ValueTooltipFormatProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipFormat),
            typeof(string),
            typeof(RangeSliderCustom),
            new PropertyMetadata("0.##"));

    /// <summary>
    /// Fond des bulles de valeur. Défaut : gris très sombre #FF333333.
    /// </summary>
    public static readonly DependencyProperty ValueTooltipBackgroundProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipBackground),
            typeof(Brush),
            typeof(RangeSliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF333333")), null, FreezableHelper.CoercerPour(() => ValueTooltipBackgroundProperty)));

    /// <summary>
    /// Couleur du texte des bulles de valeur. Défaut : blanc.
    /// </summary>
    public static readonly DependencyProperty ValueTooltipForegroundProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipForeground),
            typeof(Brush),
            typeof(RangeSliderCustom),
            new PropertyMetadata(Media.Brushes.White, null, FreezableHelper.CoercerPour(() => ValueTooltipForegroundProperty)));

    #endregion

    #region Événements

    /// <summary>
    /// Se déclenche quand LowerValue change (drag, clic sur la
    /// piste, clavier, ou code), avec l'ancienne et la nouvelle
    /// valeur (bornée : entre Minimum et UpperValue).
    /// En XAML : LowerValueChanged="MonSlider_LowerValueChanged".
    /// </summary>
    public static readonly RoutedEvent LowerValueChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(LowerValueChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<double>),
            typeof(RangeSliderCustom));

    /// <summary>LowerValueChanged.</summary>
    public event RoutedPropertyChangedEventHandler<double> LowerValueChanged
    {
        add => AddHandler(LowerValueChangedEvent, value);
        remove => RemoveHandler(LowerValueChangedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand UpperValue change (drag, clic sur la
    /// piste, clavier, ou code), avec l'ancienne et la nouvelle
    /// valeur (bornée : entre LowerValue et Maximum).
    /// En XAML : UpperValueChanged="MonSlider_UpperValueChanged".
    /// </summary>
    public static readonly RoutedEvent UpperValueChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(UpperValueChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<double>),
            typeof(RangeSliderCustom));

    /// <summary>UpperValueChanged.</summary>
    public event RoutedPropertyChangedEventHandler<double> UpperValueChanged
    {
        add => AddHandler(UpperValueChangedEvent, value);
        remove => RemoveHandler(UpperValueChangedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand on RELÂCHE une pastille après un
    /// glissement (nouveau v56) : une seule fois, à la fin du
    /// geste — pas à chaque pas comme LowerValueChanged /
    /// UpperValueChanged. C'est l'événement à écouter pour
    /// sauvegarder ou filtrer une seule fois, au relâchement,
    /// au lieu de réagir à chaque valeur intermédiaire du drag.
    /// e.DraggedThumb dit quelle pastille vient d'être relâchée
    /// (RangeThumb.Lower ou RangeThumb.Upper) ; les valeurs
    /// finales sont dans LowerValue / UpperValue (déjà bornées).
    /// e.Canceled dit si le glissement a été annulé (ex. : Échap).
    /// Un simple clic sur une pastille sans bouger lève aussi
    /// l'événement (déplacement 0), comme le Thumb de WPF.
    /// Un clic sur la piste et les flèches du clavier ne le
    /// lèvent PAS (ce ne sont pas des glissements) : pour eux,
    /// écouter LowerValueChanged / UpperValueChanged. Événement
    /// de geste : il part seulement sur un vrai relâchement,
    /// jamais sur une pose en code ou un Binding.
    /// En XAML : DragCompleted="MonSlider_DragCompleted".
    /// En code : monSlider.DragCompleted += (s, e) => { bool haute = e.DraggedThumb == RangeThumb.Upper; };
    /// </summary>
    public static readonly RoutedEvent DragCompletedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DragCompleted),
            RoutingStrategy.Bubble,
            typeof(RangeDragCompletedEventHandler),
            typeof(RangeSliderCustom));

    /// <summary>DragCompleted.</summary>
    public event RangeDragCompletedEventHandler DragCompleted
    {
        add => AddHandler(DragCompletedEvent, value);
        remove => RemoveHandler(DragCompletedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>La plus petite valeur possible.</summary>
    [Category("Données")]
    [Description("La plus petite valeur possible.")]
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>La plus grande valeur possible.</summary>
    [Category("Données")]
    [Description("La plus grande valeur possible.")]
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>La borne basse de la plage (bindable dans les deux sens).</summary>
    [Category("Données")]
    [Description("La borne basse de la plage (bindable dans les deux sens).")]
    public double LowerValue
    {
        get => (double)GetValue(LowerValueProperty);
        set => SetValue(LowerValueProperty, value);
    }

    /// <summary>La borne haute de la plage (bindable dans les deux sens).</summary>
    [Category("Données")]
    [Description("La borne haute de la plage (bindable dans les deux sens).")]
    public double UpperValue
    {
        get => (double)GetValue(UpperValueProperty);
        set => SetValue(UpperValueProperty, value);
    }

    /// <summary>
    /// Pas des flèches du clavier (nouveau v54). Défaut : 1.
    /// </summary>
    [Category("Données")]
    [Description("Pas des flèches du clavier (nouveau v54).")]
    public double SmallChange
    {
        get => (double)GetValue(SmallChangeProperty);
        set => SetValue(SmallChangeProperty, value);
    }

    /// <summary>
    /// Pas de PgHaut / PgBas au clavier (nouveau v54). Défaut : 10.
    /// </summary>
    [Category("Données")]
    [Description("Pas de PgHaut / PgBas au clavier (nouveau v54).")]
    public double LargeChange
    {
        get => (double)GetValue(LargeChangeProperty);
        set => SetValue(LargeChangeProperty, value);
    }

    /// <summary>Couleur de la plage entre les deux pastilles.</summary>
    [Category("Apparence")]
    [Description("Couleur de la plage entre les deux pastilles.")]
    public Brush? FillBrush
    {
        get => (Brush?)GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    /// <summary>Couleur de la piste (toute la barre).</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste (toute la barre).")]
    public Brush? TrackBrush
    {
        get => (Brush?)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    /// <summary>Couleur des deux pastilles.</summary>
    [Category("Apparence")]
    [Description("Couleur des deux pastilles.")]
    public Brush? ThumbBrush
    {
        get => (Brush?)GetValue(ThumbBrushProperty);
        set => SetValue(ThumbBrushProperty, value);
    }

    /// <summary>Diamètre (en px) des pastilles.</summary>
    [Category("Disposition")]
    [Description("Diamètre (en px) des pastilles.")]
    public double ThumbSize
    {
        get => (double)GetValue(ThumbSizeProperty);
        set => SetValue(ThumbSizeProperty, value);
    }

    /// <summary>
    /// Affiche une bulle avec la valeur pendant qu'on glisse une
    /// pastille. Faux par défaut.
    /// </summary>
    [Category("Comportement")]
    [Description("Affiche une bulle avec la valeur pendant qu'on glisse une pastille.")]
    public bool ValueTooltip
    {
        get => (bool)GetValue(ValueTooltipProperty);
        set => SetValue(ValueTooltipProperty, value);
    }

    /// <summary>Format des valeurs dans les bulles (ex. « 0 % »).</summary>
    [Category("Comportement")]
    [Description("Format des valeurs dans les bulles (ex. « 0 % »).")]
    public string? ValueTooltipFormat
    {
        get => (string?)GetValue(ValueTooltipFormatProperty);
        set => SetValue(ValueTooltipFormatProperty, value);
    }

    /// <summary>Fond des bulles de valeur.</summary>
    [Category("Apparence")]
    [Description("Fond des bulles de valeur.")]
    public Brush ValueTooltipBackground
    {
        get => (Brush)GetValue(ValueTooltipBackgroundProperty);
        set => SetValue(ValueTooltipBackgroundProperty, value);
    }

    /// <summary>Couleur du texte des bulles de valeur.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte des bulles de valeur.")]
    public Brush ValueTooltipForeground
    {
        get => (Brush)GetValue(ValueTooltipForegroundProperty);
        set => SetValue(ValueTooltipForegroundProperty, value);
    }

    /// <summary>
    /// Une seule bulle pour la plage entière (« 20 – 80 ») au lieu
    /// d'une bulle par pastille. Faux par défaut. Ne fait rien si
    /// ValueTooltip est faux (pas de bulle du tout). La bulle est
    /// centrée entre les deux pastilles.
    /// </summary>
    public static readonly DependencyProperty ValueTooltipCombinedProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipCombined),
            typeof(bool),
            typeof(RangeSliderCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Affiche en permanence, sous le slider, un label avec les deux
    /// valeurs (« 20 – 80 », v53, rapport v52). Faux par défaut (pas
    /// de label). Le texte suit les valeurs (même format que les
    /// bulles, ValueTooltipFormat) et le Foreground du contrôle (qui
    /// suit le thème). En vertical, le label est sous le slider aussi.
    /// </summary>
    public static readonly DependencyProperty ShowValuesLabelProperty =
        DependencyProperty.Register(
            nameof(ShowValuesLabel),
            typeof(bool),
            typeof(RangeSliderCustom),
            new PropertyMetadata(false, OnShowValuesLabelChanged));

    private static void OnShowValuesLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RangeSliderCustom control) control.RefreshValuesLabel();
    }

    /// <summary>Une seule bulle pour la plage entière (« 20 – 80 ») au lieu d'une bulle par pastille.</summary>
    [Category("Comportement")]
    [Description("Une seule bulle pour la plage entière (« 20 – 80 ») au lieu d'une bulle par pastille.")]
    public bool ValueTooltipCombined
    {
        get => (bool)GetValue(ValueTooltipCombinedProperty);
        set => SetValue(ValueTooltipCombinedProperty, value);
    }

    /// <summary>
    /// Affiche en permanence un label « basse – haute » sous le slider.
    /// Faux par défaut.
    /// </summary>
    [Category("Comportement")]
    [Description("Affiche en permanence un label « basse – haute » sous le slider.")]
    public bool ShowValuesLabel
    {
        get => (bool)GetValue(ShowValuesLabelProperty);
        set => SetValue(ShowValuesLabelProperty, value);
    }

    /// <summary>
    /// Sens du slider : Horizontal (défaut) ou Vertical.
    /// </summary>
    [Category("Disposition")]
    [Description("Sens du slider : Horizontal (défaut) ou Vertical.")]
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Coins arrondis de la piste, de la plage et des pastilles.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la piste, de la plage et des pastilles.")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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

    /// <summary>Le coin où se pose la pastille badge.</summary>
    [Category("Badge")]
    [Description("Le coin où se pose la pastille badge.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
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

    #endregion

    #region Champs

    private Border? _track;
    private Border? _fill;
    private Thumb? _lowerThumb;
    private Thumb? _upperThumb;
    private Grid? _grid;
    private TextBlock? _valuesLabel;
    private Border? _badge; // pastille badge (v38), créée une seule fois

    // Épaisseur de la piste et de la plage : 6 px, posée dans
    // le template XAML (comme le TrackHeight par défaut du
    // SliderCustom ; avant la v59, constante TrackThickness
    // lue par BuildTemplate).

    // Pas du clavier : propriétés SmallChange (flèches, défaut 1)
    // et LargeChange (PgHaut / PgBas, défaut 10) depuis la v54
    // (lot H) — avant, des constantes codées en dur 1 / 10, les
    // défauts sont donc inchangés.

    // La pastille que le clavier déplace : la dernière
    // focalisée, glissée ou cliquée (par défaut la basse).
    // Depuis la décision du 2026-12-05, les deux pastilles
    // sont des arrêts de tabulation (Focusable + IsTabStop) :
    // GotKeyboardFocus sur une pastille la rend active, et
    // les flèches (OnKeyDown du contrôle, événement qui
    // bulle depuis la pastille focalisée) la déplacent. Le
    // contrôle lui-même n'est plus un arrêt de tabulation
    // (IsTabStop = false au constructeur) : Tab va
    // directement pastille basse -> pastille haute.
    private bool _activeIsUpper;

    #endregion

    #region Constructeur

    /// <summary>RangeSliderCustom().</summary>
    public RangeSliderCustom()
    {
        // Le contrôle doit pouvoir prendre le focus pour que les
        // flèches marchent après un clic (le clic focalise la
        // pastille déplacée, voir le handler). Assignation
        // directe : c'est un comportement, aucun Style n'est
        // censé le définir (RA5.5). IsTabStop = false
        // (décision 2026-12-05) : les arrêts de tabulation
        // sont les deux pastilles, pas le contrôle — sinon Tab
        // s'arrêterait d'abord sur un contrôle sans visuel de
        // focus propre. Focus() programmatique reste possible.
        Focusable = true;
        IsTabStop = false;
        // V13 (v53) : Foreground suit le thème (blanc en sombre, noir en
        // clair) via la clé ThemeForeground — le label des valeurs en
        // hérite, sinon il resterait noir sur fond sombre (même cause
        // que V1 du CheckBoxCustom). Même mécanisme et même compromis
        // RA5.4 que le CheckBoxCustom (v53) : un attribut Foreground en
        // XAML reprend le dessus, un Setter de Style non ; sans
        // ThemeManager, le Setter du style implicite (noir) reprend.
        SetResourceReference(ForegroundProperty, ThemeManager.ForegroundKey);
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Valeurs : bornage + événements

    // Bornage par coercition (v54, lot G) : les valeurs EFFECTIVES
    // sont bornées, les Bindings TwoWay de l'app survivent. Avant,
    // les callbacks reposaient la valeur corrigée via SetValue, ce
    // qui détruisait le Binding dès le premier dépassement (même
    // défaut que NumericUpDown, corrigé de la même façon : c'est le
    // mécanisme de RangeBase). Les négatifs restent possibles dès
    // que Minimum < 0 : rien ici ne connaît le 0.
    //
    // Bornes effectives pour les bornages ci-dessous. Les
    // coercitions des bornes garantissent déjà des bornes finies
    // et Minimum <= Maximum (CoerceMinimum / CoerceMaximum :
    // NaN et infinis « ouverts » ramenés aux défauts 0 / 100,
    // +infini de Minimum borné à Maximum, -infini de Maximum
    // remonté à Minimum). Ces deux helpers sont le filet de
    // sécurité qui garantit des bornes effectives FINIES et
    // LowerValue <= UpperValue même si une borne non finie
    // arrivait jusqu'ici (ex. : borne lue pendant une
    // re-coercition) : une inversion est ramenée à Maximum, les
    // deux pastilles se rejoignent là au lieu de se croiser.
    private double EffectiveMinimum()
    {
        double max = EffectiveMaximum();
        // Filet fini : +infini lu ici vaut Maximum (les pastilles
        // se rejoignent), NaN / -infini valent le défaut 0 — les
        // mêmes replis que CoerceMinimum.
        double min = double.IsFinite(Minimum)
            ? Minimum
            : double.IsPositiveInfinity(Minimum) ? max : 0.0;
        return min > max ? max : min;
    }

    private double EffectiveMaximum()
    {
        // Filet fini : -infini lu ici vaut Minimum (ou 0 si
        // Minimum n'est pas fini non plus), NaN / +infini valent
        // le défaut 100 — les mêmes replis que CoerceMaximum.
        if (double.IsFinite(Maximum)) return Maximum;
        if (double.IsNegativeInfinity(Maximum))
            return double.IsFinite(Minimum) ? Minimum : 0.0;
        return 100.0;
    }

    // Borne à [Minimum, min(UpperValue, Maximum)], refuse NaN (il
    // devient Minimum). Le min(..., Maximum) compte quand Maximum
    // vient de descendre sous les deux valeurs : la basse se borne
    // alors à Maximum, pas à l'ancienne UpperValue.
    private double ClampLower(double value)
    {
        double min = EffectiveMinimum();
        if (double.IsNaN(value)) return min;
        double haut = Math.Min(UpperValue, EffectiveMaximum());
        if (double.IsNaN(haut) || haut < min) haut = min;
        return Math.Clamp(value, min, haut);
    }

    // Borne à [max(LowerValue, Minimum), Maximum], refuse NaN (il
    // devient Maximum).
    private double ClampUpper(double value)
    {
        double max = EffectiveMaximum();
        if (double.IsNaN(value)) return max;
        double bas = Math.Max(LowerValue, EffectiveMinimum());
        if (double.IsNaN(bas) || bas > max) bas = max;
        return Math.Clamp(value, bas, max);
    }

    private static object CoerceLowerValue(DependencyObject d, object baseValue)
    {
        if (d is not RangeSliderCustom c) return baseValue;
        double coercee = c.ClampLower((double)baseValue);
        // Réécriture différée des sources TwoWay (audit round 5,
        // même patron que ProgressBarCustom) : une pose bornée
        // qui ne change pas la valeur effective ne lève aucun
        // callback, la source garderait la valeur hors bornes.
        if (!coercee.Equals((double)baseValue)) c.PlanifierCorrectionValeurs();
        return coercee;
    }

    private static object CoerceUpperValue(DependencyObject d, object baseValue)
    {
        if (d is not RangeSliderCustom c) return baseValue;
        double coercee = c.ClampUpper((double)baseValue);
        if (!coercee.Equals((double)baseValue)) c.PlanifierCorrectionValeurs();
        return coercee;
    }

    private bool _correctionValeursPlanifiee;

    private void PlanifierCorrectionValeurs()
    {
        if (_correctionValeursPlanifiee) return;
        _correctionValeursPlanifiee = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.DataBind, () =>
        {
            _correctionValeursPlanifiee = false;
            SetCurrentValue(LowerValueProperty, LowerValue);
            SetCurrentValue(UpperValueProperty, UpperValue);
        });
    }

    // Bornes toujours finies (contrat VAL-02 / VAL-28). Minimum
    // NaN (Binding erroné) : ramené au défaut 0, sinon toutes les
    // comparaisons tombent à faux et plus rien n'est borné.
    // Minimum -infini : ramené au défaut 0 aussi. Avant (journal
    // StressTest du 2026-12-04, VAL-02), -infini restait tel quel
    // et LowerValue = -infini donnait LowerValue = -∞ : l'invariant
    // « valeurs finies » était cassé. Minimum +infini (correctif
    // v57, C6) : borné à Maximum. Avant, CoerceMaximum ne
    // remontait Maximum que pour un Minimum fini, donc Minimum =
    // +∞ laissait Maximum à 100 et le bornage donnait LowerValue =
    // +∞, UpperValue = 100 : l'invariant LowerValue <= UpperValue
    // était cassé. Un Minimum fini au-dessus de Maximum ne change
    // pas : Maximum remonte à Minimum, comme documenté.
    private static object CoerceMinimum(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        if (double.IsNaN(v) || double.IsNegativeInfinity(v)) return 0.0;
        if (d is RangeSliderCustom c && double.IsPositiveInfinity(v))
            return double.IsFinite(c.Maximum) ? c.Maximum : 100.0;
        return v;
    }

    // Maximum NaN ou +infini : ramené au défaut 100 (bornes
    // toujours finies, contrat VAL-02 / VAL-28 : avant, +infini
    // restait tel quel et UpperValue = +infini donnait +∞).
    // Maximum sous Minimum — -infini compris — : remonté à
    // Minimum (le comportement documenté depuis toujours, mais en
    // valeur effective : la source du Binding garde sa valeur,
    // elle n'est plus réécrite). Un Minimum +infini ne remonte pas
    // Maximum à l'infini (garde IsFinite ci-dessous) : c'est
    // Minimum qui est borné à Maximum (CoerceMinimum), et
    // OnMaximumChangedInternal re-borne Minimum quand Maximum
    // bouge.
    private static object CoerceMaximum(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        if (double.IsNaN(v) || double.IsPositiveInfinity(v)) v = 100.0;
        if (d is RangeSliderCustom c && double.IsFinite(c.Minimum) && v < c.Minimum)
            return c.Minimum;
        // Filet : -infini sans Minimum fini (inatteignable une fois
        // CoerceMinimum passé) retombe sur 0 plutôt que de laisser
        // une borne non finie.
        return double.IsFinite(v) ? v : 0.0;
    }

    // Garde géométrique : taille NaN = course NaN = marge NaN
    // (Thickness refuse NaN). NaN -> défaut 18, négatif -> 0.
    private static object CoerceThumbSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 18.0);
    }

    // Garde géométrique des rayons (v59, lot 5B — même garde
    // que SliderCustom.CoerceCornerRadius, v58 W8, RA5.8 :
    // les deux sliders se comportent pareil) : chaque coin non
    // fini ou négatif devient 0, pour que les Border de la
    // piste, de la plage et des pastilles ne reçoivent jamais
    // un rayon illisible (géométrie non finie). Un CornerRadius
    // ne peut pas contenir de NaN (son constructeur le
    // refuse) ; l'infini, lui, passait jusqu'ici sans garde.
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

    // Pas du clavier (nouveau v54, lot H) : NaN / infini -> défaut
    // (un pas NaN donnerait une cible NaN, que la coercition des
    // valeurs transformerait en saut à la borne). Négatif et 0
    // sont respectés tels quels (sens inversé / immobile, comme
    // les pas du TimePicker corrigés au lot G) : le pas est la
    // propriété de l'app, la librairie ne le « corrige » pas.
    private static object CoerceSmallChange(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) ? v : 1.0;
    }

    private static object CoerceLargeChange(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) ? v : 10.0;
    }

    private bool _recoercitionCroisee;

    private void OnLowerValueChangedInternal(double oldValue, double newValue)
    {
        // La valeur reçue est déjà bornée par CoerceLowerValue.
        // VAL-28 (round 5) : la haute se re-borne depuis sa
        // valeur de base — une base haute écrasée par l'ancienne
        // basse (ou l'inverse) doit revivre quand l'autre
        // pastille bouge, sinon poser Lower=20 puis Upper=80
        // depuis 0/0 laissait Lower à 0 (bornée par l'ancien
        // Upper=0, jamais re-coercée).
        if (!_recoercitionCroisee)
        {
            _recoercitionCroisee = true;
            try { CoerceValue(UpperValueProperty); }
            finally { _recoercitionCroisee = false; }
        }
        PositionThumbs();
        RefreshValuesLabel();
        LeverEvenementsBasseUia(oldValue, newValue);
        if (!SilentUpdate.IsSilent && oldValue != newValue)
        {
            RaiseEvent(new RoutedPropertyChangedEventArgs<double>(
                oldValue, newValue, LowerValueChangedEvent));
        }
    }

    private void OnUpperValueChangedInternal(double oldValue, double newValue)
    {
        // VAL-28 (round 5) : symétrique — la basse se re-borne
        // depuis sa base quand la haute bouge.
        if (!_recoercitionCroisee)
        {
            _recoercitionCroisee = true;
            try { CoerceValue(LowerValueProperty); }
            finally { _recoercitionCroisee = false; }
        }
        PositionThumbs();
        RefreshValuesLabel();
        LeverEvenementTexteUia(oldValue, newValue);
        if (!SilentUpdate.IsSilent && oldValue != newValue)
        {
            RaiseEvent(new RoutedPropertyChangedEventArgs<double>(
                oldValue, newValue, UpperValueChangedEvent));
        }
    }

    private void OnMinimumChangedInternal()
    {
        // Minimum a bougé : Maximum se re-borne d'abord (il remonte
        // à Minimum s'il était dessous), puis la basse, puis la
        // haute (l'ordre compte : voir ClampLower / ClampUpper).
        // CoerceValue ne touche pas aux Bindings.
        CoerceValue(MaximumProperty);
        CoerceValue(LowerValueProperty);
        CoerceValue(UpperValueProperty);
        PositionThumbs();
        RefreshValuesLabel();
    }

    private void OnMaximumChangedInternal()
    {
        // Minimum d'abord (correctif v57, C6) : si sa valeur de
        // base est +∞, elle suit le nouveau Maximum (bornée à
        // lui) au lieu de rester à l'ancien. Sans changement
        // effectif, CoerceValue ne lève aucun callback.
        CoerceValue(MinimumProperty);
        CoerceValue(LowerValueProperty);
        CoerceValue(UpperValueProperty);
        PositionThumbs();
        RefreshValuesLabel();
    }

    #endregion

    #region Néon (lueur sur la piste, pas de texte à flouter)

    // La lueur est appliquée sur la piste ("PART_TrackBorder"), PAS sur
    // le contrôle entier (RA8.1 / RA8.2 : un effet sur le contrôle
    // entier désactive ClearType — ici il n'y a pas de texte, mais
    // la règle reste la même et ça évite une double lueur).
    private void RefreshNeon()
    {
        if (_track != null)
        {
            NeonHelper.ApplyEffect(_track, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille, comme le Néon : rendu factorisé dans BadgeHelper)

    // Null-guarded (RA6.1) : les callbacks des DPs Badge* peuvent se
    // déclencher pendant le parsing XAML, avant OnApplyTemplate
    // (la pastille n'existe pas encore). OnApplyTemplate rappelle
    // RefreshBadge() avec les valeurs actuelles (RA6.2).
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Label des valeurs (ShowValuesLabel)

    // Label permanent sous le slider (« 20 – 80 », v53). Texte mis à
    // jour en code à chaque changement de valeur (même format que les
    // bulles : FormatTooltipValue, « 0.## » par défaut) ; visible
    // seulement si ShowValuesLabel est vrai (sinon Collapsed : la
    // rangée du label vaut 0, le layout ne change pas). Null-guarded
    // (RA6.1) : le callback ShowValuesLabel peut arriver avant
    // OnApplyTemplate. La couleur vient de Foreground (héritage) :
    // elle suit le thème via le constructeur.
    private void RefreshValuesLabel()
    {
        if (_valuesLabel == null) return;
        _valuesLabel.Text = FormatTooltipValue(LowerValue) + " – " + FormatTooltipValue(UpperValue);
        _valuesLabel.Visibility = ShowValuesLabel
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    #endregion

    #region Template + état initial

    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);

        // Le layout dépend de l'orientation : le trigger du
        // template XAML échange les alignements et les liaisons
        // (v59 ; avant, le template était reconstruit en code).
        // Les pastilles se replacent tout de suite ; le
        // SizeChanged de la piste les recale après le layout si
        // la taille de la piste a changé dans l'échange.
        if (e.Property == OrientationProperty)
        {
            PositionThumbs();
        }

        // ThumbSize influence la course des pastilles : on les
        // repositionne (sinon elles restent décalées jusqu'au
        // prochain changement de valeur).
        if (e.Property == ThumbSizeProperty)
        {
            PositionThumbs();
        }

        if (e.Property == LanguageProperty)
        {
            NommerPoucesUIA();
        }
    }

    // Noms UIA localisés des pastilles (balayage anomalies
    // latentes 2026-12-05) : pose initiale et
    // rafraîchissement au changement de Language, sans
    // écraser un nom du consommateur (variantes connues,
    // voir UiaHelper.PoserNomLocaliseUia).
    private void NommerPoucesUIA()
    {
        UiaHelper.PoserNomLocaliseUia(_lowerThumb, "RangeSlider_LowerThumb", "Lower bound",
            StringTable.Get("RangeSlider_LowerThumb", "Lower bound", null, Language.IetfLanguageTag));
        UiaHelper.PoserNomLocaliseUia(_upperThumb, "RangeSlider_UpperThumb", "Upper bound",
            StringTable.Get("RangeSlider_UpperThumb", "Upper bound", null, Language.IetfLanguageTag));
    }

    // --- Accessibilité (UIA, v59 durcissement) ---
    // Peer dédié : le contrôle dérive de Control, sans peer
    // propre — sans cette surcharge, les lecteurs d'écran voient
    // un élément muet. Voir RangeSliderCustomAutomationPeer en
    // fin de fichier.
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RangeSliderCustomAutomationPeer(this);

    // Lève les événements de changement de propriété UIA.
    // RangeValue ne porte qu'une valeur : c'est la borne basse
    // (LowerValue) ; la borne haute voyage dans le texte Value
    // (« bas - haut »). Gardé par ListenerExists : sans client
    // UIA, aucun coût et aucun peer créé. Les événements UIA
    // se lèvent même sous SilentUpdate (ils décrivent l'état,
    // pas l'interaction).
    // Suspension des événements de valeur pendant une
    // pose de plage en paire par UIA (audit 2026-12-05) :
    // poser la haute puis la basse levait deux
    // événements Value (texte intermédiaire annoncé par
    // les lecteurs d'écran) pour un seul SetValue. Le
    // peer suspend, pose, puis annonce une fois.
    internal bool SuspensionEvenementsValeurUia { get; set; }

    private void LeverEvenementsBasseUia(double oldValue, double newValue)
    {
        if (SuspensionEvenementsValeurUia) return;
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RangeSliderCustomAutomationPeer peer)
        {
            peer.RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
            peer.RaisePropertyChangedEvent(
                ValuePatternIdentifiers.ValueProperty,
                TextePlageUia(oldValue, UpperValue),
                TextePlageUia(newValue, UpperValue));
            peer.LeverChangementNomParDefautUia(oldValue, UpperValue, newValue, UpperValue);
        }
    }

    private void LeverEvenementTexteUia(double oldUpperValue, double newUpperValue)
    {
        if (SuspensionEvenementsValeurUia) return;
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RangeSliderCustomAutomationPeer peer)
        {
            // Le Maximum RangeValue est UpperValue (audit
            // 2026-12-05) : sa borne bouge avec la haute.
            peer.RaisePropertyChangedEvent(
                RangeValuePatternIdentifiers.MaximumProperty, oldUpperValue, newUpperValue);
            peer.RaisePropertyChangedEvent(
                ValuePatternIdentifiers.ValueProperty,
                TextePlageUia(LowerValue, oldUpperValue),
                TextePlageUia(LowerValue, newUpperValue));
            peer.LeverChangementNomParDefautUia(LowerValue, oldUpperValue, LowerValue, newUpperValue);
        }
    }

    // Annonce groupée d'une pose de plage en paire
    // (audit 2026-12-05) : un seul événement par
    // propriété, anciennes valeurs d'avant la paire.
    internal void LeverEvenementsPlageUia(double ancienneBasse, double ancienneHaute)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RangeSliderCustomAutomationPeer peer)
        {
            if (!ancienneHaute.Equals(UpperValue))
                peer.RaisePropertyChangedEvent(
                    RangeValuePatternIdentifiers.MaximumProperty, ancienneHaute, UpperValue);
            if (!ancienneBasse.Equals(LowerValue))
                peer.RaisePropertyChangedEvent(
                    RangeValuePatternIdentifiers.ValueProperty, ancienneBasse, LowerValue);
            string ancienTexte = TextePlageUia(ancienneBasse, ancienneHaute);
            string nouveauTexte = TextePlageUia(LowerValue, UpperValue);
            if (ancienTexte != nouveauTexte)
                peer.RaisePropertyChangedEvent(
                    ValuePatternIdentifiers.ValueProperty, ancienTexte, nouveauTexte);
            peer.LeverChangementNomParDefautUia(ancienneBasse, ancienneHaute, LowerValue, UpperValue);
        }
    }

    private void LeverEvenementPasUia(AutomationProperty propriete, double ancienPas, double nouveauPas)
    {
        if (ancienPas.Equals(nouveauPas)) return;
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RangeSliderCustomAutomationPeer peer)
            peer.RaisePropertyChangedEvent(propriete, ancienPas, nouveauPas);
    }

    private void LeverEvenementBorneUia(AutomationProperty propriete, double oldValue, double newValue)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is RangeSliderCustomAutomationPeer peer)
            peer.RaisePropertyChangedEvent(propriete, oldValue, newValue);
    }

    private static string TextePlageUia(double bas, double haut) =>
        bas.ToString(CultureInfo.InvariantCulture) + " - " + haut.ToString(CultureInfo.InvariantCulture);

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué — RA6.3, même pattern que NumericUpDownCustom
        // et DatePickerCustom).
        if (_lowerThumb != null)
        {
            _lowerThumb.DragDelta -= Thumb_DragDelta;
            _lowerThumb.DragStarted -= Thumb_DragStarted;
            _lowerThumb.DragCompleted -= Thumb_DragCompleted;
            _lowerThumb.GotKeyboardFocus -= Thumb_GotKeyboardFocus;
        }
        if (_upperThumb != null)
        {
            _upperThumb.DragDelta -= Thumb_DragDelta;
            _upperThumb.DragStarted -= Thumb_DragStarted;
            _upperThumb.DragCompleted -= Thumb_DragCompleted;
            _upperThumb.GotKeyboardFocus -= Thumb_GotKeyboardFocus;
        }
        if (_grid != null) _grid.MouseLeftButtonDown -= Track_MouseDown;
        if (_track != null) _track.SizeChanged -= Track_SizeChanged;

        // Parties du template XAML (v59, lot 5B) : contrat
        // PART_ déclaré par les [TemplatePart] de la classe.
        _track = GetTemplateChild("PART_TrackBorder") as Border;
        _fill = GetTemplateChild("PART_FillBorder") as Border;
        _lowerThumb = GetTemplateChild("PART_LowerThumb") as Thumb;
        _upperThumb = GetTemplateChild("PART_UpperThumb") as Thumb;
        _valuesLabel = GetTemplateChild("PART_ValuesLabel") as TextBlock;
        // (Repli : si GetTemplateChild ne retrouvait pas la grille
        // racine, on la prend comme premier enfant visuel — c'est elle.)
        _grid = GetTemplateChild("PART_RangeGrid") as Grid
            ?? (VisualTreeHelper.GetChildrenCount(this) > 0
                ? VisualTreeHelper.GetChild(this, 0) as Grid
                : null);

        if (_lowerThumb != null)
        {
            _lowerThumb.DragDelta += Thumb_DragDelta;
            _lowerThumb.DragStarted += Thumb_DragStarted;
            _lowerThumb.DragCompleted += Thumb_DragCompleted;
            _lowerThumb.GotKeyboardFocus += Thumb_GotKeyboardFocus;
            // Accessibilité clavier (décision 2026-12-05) :
            // les pastilles sont les arrêts de tabulation,
            // même avec un template consommateur qui les
            // déclarerait non focusables (comportement, pas
            // un réglage de style — même raison que
            // Focusable = true au constructeur).
            _lowerThumb.Focusable = true;
            _lowerThumb.IsTabStop = true;
        }
        if (_upperThumb != null)
        {
            _upperThumb.DragDelta += Thumb_DragDelta;
            _upperThumb.DragStarted += Thumb_DragStarted;
            _upperThumb.DragCompleted += Thumb_DragCompleted;
            _upperThumb.GotKeyboardFocus += Thumb_GotKeyboardFocus;
            _upperThumb.Focusable = true;
            _upperThumb.IsTabStop = true;
        }
        // Noms UIA des pastilles (balayage anomalies
        // latentes 2026-12-05, famille « noms UIA vides ») :
        // « Borne basse/haute » en dur, en français, jamais
        // rafraîchis — noms localisés par la table de
        // chaînes, posés après GetTemplateChild (piège
        // UIA-10).
        NommerPoucesUIA();
        // Le clic est écouté sur la grille entière, pas juste sur
        // la piste de 6 px (RA7.1, même fix que le SliderCustom).
        if (_grid != null) _grid.MouseLeftButtonDown += Track_MouseDown;
        // La piste change de taille à la mise en page : c'est LE
        // moment où sa longueur devient réelle — on repositionne
        // alors (voir Track_SizeChanged / PositionThumbs).
        if (_track != null) _track.SizeChanged += Track_SizeChanged;

        // Badge : une seule pastille, créée une fois, rattachée à
        // la grille racine du template courant (si le template
        // est réappliqué, la grille change — on détache de
        // l'ancienne avant de rattacher). Ajoutée en dernier :
        // elle est au-dessus
        // des pastilles. IsHitTestVisible = false (côté
        // BadgeHelper) : elle ne bloque pas le clic sur la piste.
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        if (_badge.Parent is Panel oldParent) oldParent.Children.Remove(_badge);
        if (_grid != null) _grid.Children.Add(_badge);

        RefreshBadge();
        RefreshNeon();
        // État visuel initial à partir des valeurs actuelles (RA6.2) :
        // LowerValue / UpperValue ont pu être posées en XAML avant
        // que le template existe.
        PositionThumbs();
        RefreshValuesLabel();
    }

    /// <summary>OnRenderSizeChanged(SizeChangedInfo).</summary>
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        PositionThumbs();
    }

    // Taille de base 200 px dans le sens du slider (RA5.7) quand le
    // parent laisse le contrôle se dimensionner (StackPanel
    // horizontal, Canvas, exemple du README sans Width) : sans ça
    // la grille ne mesure que 18 px (la pastille) — piste de
    // longueur 0, pastilles empilées, plage invisible (fix v38).
    // Ne s'applique que quand l'espace offert est infini (taille
    // au contenu) : une Width / Height explicite ou un parent qui
    // impose la taille ne sont jamais contredits (MeasureCore
    // applique Width / Height / Min / Max après cet override).
    /// <summary>MeasureOverride(Size).</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size desired = base.MeasureOverride(availableSize);
        if (Orientation == Orientation.Horizontal)
        {
            if (double.IsInfinity(availableSize.Width) && desired.Width < 200)
                desired = new Size(200, desired.Height);
        }
        else
        {
            if (double.IsInfinity(availableSize.Height) && desired.Height < 200)
                desired = new Size(desired.Width, 200);
        }
        return desired;
    }

    #endregion

    #region Positionnement

    private double TrackLength()
    {
        if (_track == null) return 0;
        return Orientation == Orientation.Horizontal ? _track.ActualWidth : _track.ActualHeight;
    }

    // La piste vient de prendre sa taille réelle (mise en page) :
    // c'est le seul moment fiable pour placer pastilles + plage —
    // OnApplyTemplate et OnRenderSizeChanged peuvent arriver avant
    // que la piste soit arrangée (ActualWidth = 0, fix v38).
    // Pas de boucle : PositionThumbs ne change jamais la taille
    // de la piste (les pastilles restent dans [0, piste]).
    private void Track_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        PositionThumbs();
    }

    /// <summary>
    /// Place les deux pastilles et la plage selon LowerValue /
    /// UpperValue. Appelé à chaque changement de valeur, de taille
    /// ou de template. La plage va du CENTRE de la pastille basse
    /// au CENTRE de la pastille haute.
    /// </summary>
    private void PositionThumbs()
    {
        if (_track == null || _fill == null || _lowerThumb == null || _upperThumb == null) return;

        // Piste pas encore mise en page (ActualWidth / ActualHeight
        // = 0, ex. : appel depuis OnApplyTemplate) : on ne touche
        // à rien — figer des zéros ici (pastilles à 0, plage à 0)
        // collerait le rendu tant qu'aucune valeur ne change.
        // Le rappel vient de Track_SizeChanged, quand la piste a
        // sa taille réelle (fix v38 : cause principale du
        // « presque rien ne s'affiche »).
        double trackLength = TrackLength();
        if (trackLength <= 0) return;

        double range = Maximum - Minimum;
        // Maximum = Minimum (RA7.4) : pas de division par zéro —
        // les deux ratios valent 0, les deux pastilles vont au
        // début (Minimum) et la plage vaut 0. Bornes infinies
        // (correctif v57, C6) : range peut valoir +∞ ou NaN
        // (∞ - ∞) et un ratio peut sortir NaN (∞ / ∞) — un ratio
        // NaN donnerait une marge NaN. RatioOf ramène ces cas
        // dans [0, 1] sans changer les cas finis.
        double ratioLower = RatioOf(LowerValue, range);
        double ratioUpper = RatioOf(UpperValue, range);

        // Les pastilles voyagent sur (piste - leur propre taille)
        double travel = Math.Max(0, trackLength - ThumbSize);
        double posLower = ratioLower * travel;
        double posUpper = ratioUpper * travel;
        double halfThumb = ThumbSize / 2.0;

        // La dimension transversale de la plage est libérée
        // dans chaque orientation (v59, lot 5B) : l'orientation
        // est un trigger du template XAML, et une valeur locale
        // (Width/Height posées ici) gagne sur le setter du
        // trigger — sans ce ClearValue, la dimension de
        // l'orientation précédente survivrait à la bascule
        // (l'ancien template reconstruit repartait d'éléments
        // neufs, sans valeur locale). ClearValue rend la main
        // au template (6 px par défaut, ou la valeur d'un
        // template consommateur) au lieu d'imposer 6 en code.
        if (Orientation == Orientation.Horizontal)
        {
            _lowerThumb.Margin = new Thickness(posLower, 0, 0, 0);
            _upperThumb.Margin = new Thickness(posUpper, 0, 0, 0);
            // Plage : du centre de la basse au centre de la haute.
            _fill.Margin = new Thickness(posLower + halfThumb, 0, 0, 0);
            _fill.Width = Math.Max(0, posUpper - posLower);
            _fill.ClearValue(FrameworkElement.HeightProperty);
        }
        else
        {
            // Vertical : 0 en bas. Avec VerticalAlignment=Bottom,
            // une marge basse = pos place la pastille en haut quand
            // la valeur = max (même sens que le SliderCustom).
            _lowerThumb.Margin = new Thickness(0, 0, 0, posLower);
            _upperThumb.Margin = new Thickness(0, 0, 0, posUpper);
            _fill.Margin = new Thickness(0, 0, 0, posLower + halfThumb);
            _fill.ClearValue(FrameworkElement.WidthProperty);
            _fill.Height = Math.Max(0, posUpper - posLower);
        }
    }

    // Ratio d'une valeur dans [Minimum, Maximum], toujours dans
    // [0, 1] : range nul, négatif ou NaN -> 0 (début) ; ratio NaN
    // (∞ / ∞ avec des bornes infinies) -> 1 si la valeur est à
    // Maximum, sinon 0. Les cas finis sont le calcul d'origine.
    private double RatioOf(double value, double range)
    {
        if (!(range > 0)) return 0;
        double ratio = (value - Minimum) / range;
        if (double.IsNaN(ratio)) return value >= Maximum ? 1 : 0;
        return Math.Max(0, Math.Min(1, ratio)); // clamp 0..1
    }

    // Focus clavier sur une pastille (Tab, clic, code) : elle
    // devient la pastille active — les flèches la déplacent
    // (décision 2026-12-05 ; avant, la borne haute était
    // inaccessible au clavier seul, audit 2.36).
    private void Thumb_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        _activeIsUpper = sender == _upperThumb;
    }

    private void Thumb_DragStarted(object sender, DragStartedEventArgs e)
    {
        // La pastille qu'on vient d'attraper devient la pastille
        // active pour le clavier (flèches = elle qui bouge) et
        // prend le focus clavier : après le drag, les flèches
        // continuent sur elle sans Tab.
        _activeIsUpper = sender == _upperThumb;
        (sender as Thumb)?.Focus();
        ShowValuePopup(sender as Thumb);
    }

    private void Thumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        double travel = Math.Max(0, TrackLength() - ThumbSize);
        if (travel <= 0) return;

        double range = Maximum - Minimum;
        bool isUpper = sender == _upperThumb;

        // RTL horizontal : tirer vers la droite diminue
        // (minimum à droite, rendu miroir par le layout) —
        // même inversion que le SliderCustom (PERSO-06) ;
        // sans elle, le drag partait en sens contraire du
        // clavier déjà inversé (audit 2.37).
        double changement = Orientation == Orientation.Horizontal
            ? (FlowDirection == FlowDirection.RightToLeft ? -e.HorizontalChange : e.HorizontalChange)
            : e.VerticalChange;
        double? delta = DeltaGlissement(
            changement,
            travel, range, Orientation == Orientation.Vertical);
        // Delta NaN ignoré (v59, lot 5B) : plage infinie et
        // changement nul sur l'axe du slider (0 × ∞ = NaN)
        // envoyaient la pastille à la borne par coercition.
        if (delta.HasValue)
        {
            // SetCurrentValue : le drag met à jour la source du
            // Binding TwoWay au lieu de le détruire (RA2.5) ; le
            // bornage à l'autre pastille est fait par la coercition.
            if (isUpper) SetCurrentValue(UpperValueProperty, UpperValue + delta.Value);
            else SetCurrentValue(LowerValueProperty, LowerValue + delta.Value);
        }
        PositionValuePopup();
    }

    // Delta de valeur d'un glissement (v59, lot 5B) :
    // changement / course × plage, signe inversé en vertical
    // (vers le haut = augmenter). Null quand le delta vaut
    // NaN (plage infinie × changement nul) : l'appelant ignore
    // le pas au lieu de poser NaN, que la coercition
    // transformerait en saut à la borne. Un delta infini
    // (plage infinie, changement non nul) passe : la
    // coercition le borne à l'autre pastille / à la borne,
    // dans le bon sens. Course <= 0 filtrée par l'appelant.
    private static double? DeltaGlissement(double changement, double course, double plage, bool vertical)
    {
        double delta = (vertical ? -changement : changement) / course * plage;
        return double.IsNaN(delta) ? null : delta;
    }

    private void Track_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_track == null) return;

        // Le handler est sur la grille entière, donc un clic sur une
        // pastille arrive aussi ici — on l'ignore, sinon la valeur
        // sauterait avant même que le drag commence (RA7.2, même
        // fix que le SliderCustom).
        if ((_lowerThumb != null && _lowerThumb.IsMouseOver)
            || (_upperThumb != null && _upperThumb.IsMouseOver)) return;

        double travel = Math.Max(0, TrackLength() - ThumbSize);
        if (travel <= 0) return;

        Point p = e.GetPosition(_track);
        double ratio;

        if (Orientation == Orientation.Horizontal)
        {
            ratio = (p.X - ThumbSize / 2) / travel;
            // RTL : le minimum est à droite (rendu miroir par
            // le layout) — le ratio s'inverse, comme le
            // SliderCustom (PERSO-06) ; sans inversion, un
            // clic à droite envoyait la pastille au Maximum.
            if (FlowDirection == FlowDirection.RightToLeft) ratio = 1 - ratio;
        }
        else
        {
            ratio = 1 - (p.Y - ThumbSize / 2) / travel;
        }

        ratio = Math.Max(0, Math.Min(1, ratio));
        double clickedValue = Minimum + ratio * (Maximum - Minimum);

        // La pastille la PLUS PROCHE bouge ; à égalité, c'est la
        // basse (ça permet de la décoller quand les deux sont
        // superposées, puisque la haute est au-dessus à la souris).
        bool moveUpper = Math.Abs(clickedValue - UpperValue) < Math.Abs(clickedValue - LowerValue);
        _activeIsUpper = moveUpper;
        if (moveUpper) SetCurrentValue(UpperValueProperty, clickedValue);
        else SetCurrentValue(LowerValueProperty, clickedValue);

        // Le clic focalise la pastille déplacée : les flèches
        // marchent juste après, sans Tab d'abord (RA7.2), et
        // le halo montre quelle borne est active. Template
        // sans pastilles : repli sur le contrôle.
        Thumb? pastilleCible = moveUpper ? _upperThumb : _lowerThumb;
        if (pastilleCible != null) pastilleCible.Focus();
        else Focus();
    }

    #endregion

    #region Clavier : flèches, Début, Fin, PgHaut, PgBas (la base ne les gère pas, RA4.3)

    /// <summary>OnKeyDown(KeyEventArgs).</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!IsEnabled)
        {
            base.OnKeyDown(e);
            return;
        }

        // Pas réglables (nouveau v54) : flèches = SmallChange,
        // PgHaut / PgBas = LargeChange (défauts 1 / 10 = avant).
        double step = SmallChange;
        double? target = null;

        // RTL (audit exhaustif 2026-12-05) : en horizontal
        // droite-à-gauche, Left augmente et Right diminue
        // (parité Slider natif : SliderGesture inverse
        // Left/Right en RTL, sources WPF). Rendu, clic et
        // drag suivent la même convention depuis le
        // 2026-12-05 (miroir du layout + ratio et sens de
        // drag inversés, comme le SliderCustom).
        Key touche = e.Key;
        if (Orientation == Orientation.Horizontal
            && FlowDirection == FlowDirection.RightToLeft)
        {
            if (touche == Key.Left) touche = Key.Right;
            else if (touche == Key.Right) touche = Key.Left;
        }

        switch (touche)
        {
            case Key.Right:
            case Key.Up:
                target = _activeIsUpper ? UpperValue + step : LowerValue + step;
                break;
            case Key.Left:
            case Key.Down:
                target = _activeIsUpper ? UpperValue - step : LowerValue - step;
                break;
            case Key.PageUp:
                target = _activeIsUpper ? UpperValue + LargeChange : LowerValue + LargeChange;
                break;
            case Key.PageDown:
                target = _activeIsUpper ? UpperValue - LargeChange : LowerValue - LargeChange;
                break;
            case Key.Home:
                // Début : la borne basse va au Minimum, la borne haute
                // va à la borne basse (elle ne peut pas passer sous elle).
                target = _activeIsUpper ? LowerValue : Minimum;
                break;
            case Key.End:
                // Fin : la borne haute va au Maximum, la borne basse
                // va à la borne haute (elle ne peut pas passer au-dessus).
                target = _activeIsUpper ? Maximum : UpperValue;
                break;
            default:
                base.OnKeyDown(e);
                return;
        }

        if (target.HasValue)
        {
            // Le bornage (coercition) bloque à l'autre pastille,
            // comme au drag.
            if (_activeIsUpper) SetCurrentValue(UpperValueProperty, target.Value);
            else SetCurrentValue(LowerValueProperty, target.Value);
            e.Handled = true;
        }
    }


    #endregion

    #region Bulle de valeur (ValueTooltip)

    // Une seule Popup, qui suit la pastille en cours de drag (c'est
    // la seule qu'on peut glisser à la fois). Même pattern que le
    // SliderCustom : Popup à part (pas dans le template), placée en
    // coordonnées écran (PlacementMode.Absolute) et repositionnée à
    // chaque DragDelta — une Popup WPF ne se repositionne pas quand
    // sa cible bouge. Montrée seulement pendant le drag
    // (DragStarted -> DragCompleted) ; un clic sur la piste ou les
    // flèches du clavier ne l'ouvrent pas. Le texte est la valeur
    // de la pastille qu'on glisse (LowerValue / UpperValue).
    private Popup? _valuePopup;
    private TextBlock? _valuePopupText;
    private Thumb? _tooltipThumb;

    private void EnsureValuePopup()
    {
        if (_valuePopup != null) return;

        _valuePopupText = new TextBlock
        {
            FontSize = 12,
            Margin = new Thickness(6, 3, 6, 3)
        };
        _valuePopupText.SetBinding(
            TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(ValueTooltipForeground)) { Source = this });

        Border bulle = new()
        {
            CornerRadius = new CornerRadius(4),
            Child = _valuePopupText
        };
        bulle.SetBinding(
            Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(ValueTooltipBackground)) { Source = this });

        _valuePopup = new Popup
        {
            Child = bulle,
            AllowsTransparency = true,
            StaysOpen = false
        };
    }

    private string FormatTooltipValue(double valeur)
    {
        if (!string.IsNullOrEmpty(ValueTooltipFormat))
        {
            try
            {
                return valeur.ToString(ValueTooltipFormat, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                // Format invalide : on affiche la valeur telle quelle.
            }
        }
        return valeur.ToString(CultureInfo.InvariantCulture);
    }

    // Texte de la bulle : une valeur par défaut (celle de la pastille
    // qu'on glisse), ou la plage entière « 20 – 80 » quand
    // ValueTooltipCombined est vrai.
    private string TooltipText()
    {
        if (ValueTooltipCombined)
            return FormatTooltipValue(LowerValue) + " – " + FormatTooltipValue(UpperValue);
        return FormatTooltipValue(
            _tooltipThumb == _upperThumb ? UpperValue : LowerValue);
    }

    private void ShowValuePopup(Thumb? thumb)
    {
        if (!ValueTooltip) return;
        EnsureValuePopup();
        if (_valuePopup == null || _valuePopupText == null || thumb == null) return;

        _tooltipThumb = thumb;
        _valuePopupText.Text = TooltipText();
        // Placement ABSOLU (coordonnées écran) : la position est
        // calculée par PositionValuePopup, juste après l'ouverture.
        _valuePopup.Placement = PlacementMode.Absolute;
        _valuePopup.IsOpen = true;
        PositionValuePopup();
    }

    // Repositionne la bulle sur la pastille en cours de drag
    // (coordonnées écran), centrée au-dessus (horizontal) ou à
    // gauche (vertical). Appelée à l'ouverture et à chaque
    // DragDelta : la bulle suit la pastille, pas la souris. Le
    // texte suit la valeur de cette pastille — ou la plage entière
    // (« 20 – 80 ») quand ValueTooltipCombined est vrai, auquel cas
    // la bulle est centrée entre les deux pastilles.
    private void PositionValuePopup()
    {
        if (_valuePopup == null || _valuePopupText == null) return;
        if (!_valuePopup.IsOpen || !IsLoaded) return;
        if (_valuePopup.Child == null || _tooltipThumb == null) return;

        Thumb thumb = _tooltipThumb;
        _valuePopupText.Text = TooltipText();

        // Point d'ancrage de la bulle, en coordonnées écran : le
        // centre de la pastille qu'on glisse, ou le milieu entre les
        // deux pastilles quand la bulle est combinée (« 20 – 80 »).
        Point centre;
        double largeurPastille;
        double hauteurPastille;
        if (ValueTooltipCombined && _lowerThumb != null && _upperThumb != null)
        {
            Point centreBas = _lowerThumb.TranslatePoint(
                new Point(_lowerThumb.ActualWidth / 2, _lowerThumb.ActualHeight / 2), this);
            Point centreHaut = _upperThumb.TranslatePoint(
                new Point(_upperThumb.ActualWidth / 2, _upperThumb.ActualHeight / 2), this);
            centre = new Point((centreBas.X + centreHaut.X) / 2, (centreBas.Y + centreHaut.Y) / 2);
            largeurPastille = _lowerThumb.ActualWidth;
            hauteurPastille = _lowerThumb.ActualHeight;
        }
        else
        {
            centre = thumb.TranslatePoint(
                new Point(thumb.ActualWidth / 2, thumb.ActualHeight / 2), this);
            largeurPastille = thumb.ActualWidth;
            hauteurPastille = thumb.ActualHeight;
        }
        Point ecran = PointToScreen(centre);
        // Taille réelle de la bulle (mesurée à la volée, sinon
        // DesiredSize serait 0 avant le premier affichage).
        _valuePopup.Child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Size taille = _valuePopup.Child.DesiredSize;

        if (Orientation == Orientation.Vertical)
        {
            // À gauche de la pastille, centrée verticalement sur elle.
            double gauche = ecran.X - largeurPastille / 2;
            _valuePopup.HorizontalOffset = gauche - taille.Width - 10;
            _valuePopup.VerticalOffset = ecran.Y - taille.Height / 2;
        }
        else
        {
            // Au-dessus de la pastille, centrée horizontalement sur elle.
            double haut = ecran.Y - hauteurPastille / 2;
            _valuePopup.HorizontalOffset = ecran.X - taille.Width / 2;
            _valuePopup.VerticalOffset = haut - taille.Height - 10;
        }
    }

    private void HideValuePopup()
    {
        if (_valuePopup != null) _valuePopup.IsOpen = false;
        _tooltipThumb = null;
    }

    private void Thumb_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        HideValuePopup();

        // On relaye la fin du glissement comme événement du
        // RangeSliderCustom (nouveau v56), en disant quelle
        // pastille vient d'être relâchée : les deux pastilles
        // partagent ce handler (branchées dans OnApplyTemplate
        // avec désabonnement préalable, RA6.3), sender dit
        // laquelle — même test que Thumb_DragStarted /
        // Thumb_DragDelta. La source de l'événement levé est
        // le contrôle : en XAML, DragCompleted="..." marche
        // directement sur le RangeSliderCustom.
        RaiseEvent(new RangeDragCompletedEventArgs(
            DragCompletedEvent,
            sender == _upperThumb ? RangeThumb.Upper : RangeThumb.Lower,
            e.Canceled,
            e.HorizontalChange,
            e.VerticalChange));
    }

    #endregion

    #region Template

    // Le template vit en XAML (Model/RangeSliderCustom.xaml,
    // v59 lot 5B) : grille PART_RangeGrid, piste
    // PART_TrackBorder, plage PART_FillBorder, cadre
    // PART_FrameBorder, pastilles PART_LowerThumb /
    // PART_UpperThumb (sous-template RangeSliderThumbTemplate
    // en ressource XAML), label PART_ValuesLabel.
    // L'orientation est gérée par un trigger du template
    // (avant la v59, le template était reconstruit en code
    // quand Orientation changeait) ; le positionnement
    // piste / plage / pastilles reste en code
    // (PositionThumbs).

    #endregion
}

/// <summary>
/// Peer UIA de <see cref="RangeSliderCustom"/> (v59,
/// durcissement) : RangeValue + Value. RangeValue ne porte
/// qu'une valeur : c'est la borne BASSE (LowerValue) ;
/// SetValue(double) règle donc la borne basse, et le
/// Maximum RangeValue est UpperValue — la borne
/// réellement atteignable par la basse (audit
/// 2026-12-05 : exposer le Maximum du contrôle
/// promettait SetValue(Maximum) = Maximum, impossible
/// dès que la haute est dessous). SetValue(double)
/// hors [Minimum, UpperValue] lève
/// ArgumentOutOfRangeException (précédent RangeBase).
/// La borne haute est exposée par le texte Value, au format
/// invariant « bas - haut » (ex. « 20 - 80 ») ; son
/// SetValue(string) accepte ce format (deux nombres
/// invariants séparés par « - », négatifs compris) ou un
/// nombre seul (borne basse). Les deux bornes passent par
/// SetCurrentValue : la coercition du contrôle les borne
/// (basse ≤ haute) sans détruire un Binding TwoWay.
/// SmallChange / LargeChange : les propriétés du contrôle.
/// IsReadOnly suit IsEnabled. Nom par défaut : le texte
/// « bas - haut » ; un AutomationProperties.Name posé par
/// l'app a toujours priorité.
/// </summary>
public class RangeSliderCustomAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider, IValueProvider
{
    private readonly RangeSliderCustom _owner;

    /// <summary>Crée le peer UIA du contrôle.</summary>
    public RangeSliderCustomAutomationPeer(RangeSliderCustom owner) : base(owner)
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
        try { texte = (Owner as RangeSliderCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        bool ancienReadOnly = !(bool)e.OldValue;
        bool readOnly = IsReadOnly;
        if (ancienReadOnly == readOnly) return;
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
        RaisePropertyChangedEvent(ValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(RangeSliderCustom);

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
        // repli texte de plage documenté.
        string name = AutomationProperties.GetName(_owner);
        if (!string.IsNullOrEmpty(name)) return name;
        string etiquette = NomEtiquette();
        return string.IsNullOrEmpty(etiquette) ? TextePlage(_owner.LowerValue, _owner.UpperValue) : etiquette;
    }

    private string NomEtiquette()
    {
        try { return GetLabeledByCore()?.GetName() ?? string.Empty; }
        catch { return string.Empty; }
    }

    private bool NomParDefautActif()
        => string.IsNullOrEmpty(AutomationProperties.GetName(_owner))
           && string.IsNullOrEmpty(NomEtiquette());

    internal void LeverChangementNomParDefautUia(double ancienneBasse, double ancienneHaute, double nouvelleBasse, double nouvelleHaute)
    {
        if (!NomParDefautActif()) return;
        string ancienNom = TextePlage(ancienneBasse, ancienneHaute);
        string nouveauNom = TextePlage(nouvelleBasse, nouvelleHaute);
        if (ancienNom == nouveauNom) return;
        RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, ancienNom, nouveauNom);
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
        // Feuille UIA (audit 2026-12-05) : les Thumb
        // internes n'apportent rien aux clients — la plage
        // voyage par RangeValue + Value sur ce peer. Ils
        // sont focusables au clavier depuis le 2026-12-05
        // (arrêts de tabulation) ; le focus UIA qui y
        // atterrit lit leur AutomationProperties.Name
        // (« Borne basse » / « Borne haute », posés dans
        // OnApplyTemplate si l'app n'en pose pas).
        => new List<AutomationPeer>();

    /// <inheritdoc/>
    protected override System.Windows.Point GetClickablePointCore()
        // Comme SliderAutomationPeer de base : pas de
        // point cliquable (un clic au centre déplacerait
        // une pastille).
        => new System.Windows.Point(double.NaN, double.NaN);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore()
        => _owner.Orientation == System.Windows.Controls.Orientation.Horizontal
            ? AutomationOrientation.Horizontal
            : AutomationOrientation.Vertical;

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => _owner.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.RangeValue || patternInterface == PatternInterface.Value)
            return this;
        return base.GetPattern(patternInterface);
    }

    // IRangeValueProvider (borne basse)
    /// <summary>Borne minimale de la plage (RangeValue).</summary>
    public double Minimum => _owner.Minimum;
    /// <summary>Borne maximale atteignable par la basse : UpperValue (RangeValue).</summary>
    public double Maximum => _owner.UpperValue;
    /// <summary>Valeur courante de la plage (RangeValue).</summary>
    public double Value => _owner.LowerValue;
    /// <summary>Petit pas de la plage (RangeValue) : amplitude positive.</summary>
    public double SmallChange => Math.Abs(_owner.SmallChange);
    /// <summary>Grand pas de la plage (RangeValue) : amplitude positive.</summary>
    public double LargeChange => Math.Abs(_owner.LargeChange);
    /// <summary>Vrai si la valeur ne peut pas être réglée par UIA (RangeValue / Value).</summary>
    public bool IsReadOnly => !_owner.IsEnabled;

    /// <summary>Règle la borne basse par UIA, dans [Minimum, UpperValue].</summary>
    public void SetValue(double value)
    {
        // Contrat RangeBase (audit 2026-12-05) :
        // désactivé = ElementNotEnabledException, hors
        // [Minimum, Maximum] = ArgumentOutOfRangeException
        // (ici Maximum = UpperValue), non fini =
        // ArgumentException. Avant : coercition silencieuse
        // vers UpperValue, le client relisait une autre
        // valeur sans erreur.
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        if (!double.IsFinite(value)) throw new ArgumentException("Invalid numeric value.", nameof(value));
        if (value < _owner.Minimum || value > _owner.UpperValue)
            throw new ArgumentOutOfRangeException(nameof(value), value, "RangeSliderCustom lower value is outside [Minimum, UpperValue].");
        _owner.SetCurrentValue(RangeSliderCustom.LowerValueProperty, value);
    }

    // IValueProvider (texte « bas - haut »)
    string IValueProvider.Value => TextePlage(_owner.LowerValue, _owner.UpperValue);
    bool IValueProvider.IsReadOnly => IsReadOnly;

    void IValueProvider.SetValue(string value)
    {
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        if (value == null) throw new ArgumentNullException(nameof(value));
        if (value.Length > 256) throw new ArgumentException("Invalid range value.", nameof(value));
        if (!EssayerLirePlage(value, out double bas, out double haut, out bool paire)
            || !double.IsFinite(bas) || (paire && !double.IsFinite(haut)))
            throw new ArgumentException("Invalid range value.", nameof(value));
        if (paire)
        {
            // Paire inversée refusée (audit 2026-12-05) :
            // avant, la coercition la réduisait en silence
            // à un point (50,50) sans erreur.
            if (bas > haut) throw new ArgumentException("Invalid range value.", nameof(value));
            // Haute d'abord : la coercition borne ensuite la
            // basse contre la nouvelle haute. Événements
            // UIA suspendus pendant la paire puis annoncés
            // une fois (pas de texte intermédiaire).
            double ancienneBasse = _owner.LowerValue;
            double ancienneHaute = _owner.UpperValue;
            _owner.SuspensionEvenementsValeurUia = true;
            try
            {
                _owner.SetCurrentValue(RangeSliderCustom.UpperValueProperty, haut);
                _owner.SetCurrentValue(RangeSliderCustom.LowerValueProperty, bas);
            }
            finally { _owner.SuspensionEvenementsValeurUia = false; }
            _owner.LeverEvenementsPlageUia(ancienneBasse, ancienneHaute);
        }
        else
        {
            _owner.SetCurrentValue(RangeSliderCustom.LowerValueProperty, bas);
        }
    }

    // Lit « bas - haut » ou un nombre seul, en invariant. Le
    // séparateur est un '-' dont le côté gauche se parse en
    // nombre et le côté droit aussi (les négatifs contiennent
    // eux-mêmes un '-' : on essaie chaque candidat).
    private static bool EssayerLirePlage(string? texte, out double bas, out double haut, out bool paire)
    {
        bas = 0;
        haut = 0;
        paire = false;
        if (string.IsNullOrWhiteSpace(texte)) return false;
        // Borne de longueur (audit exhaustif 2026-12-05) : la
        // boucle ci-dessous essaie chaque '-' avec deux
        // TryParse sur des sous-chaînes croissantes — un texte
        // UIA hostile d'un million de '-' coûtait O(n²). Une
        // plage « bas - haut » légitime tient en quelques
        // dizaines de caractères.
        if (texte.Length > 128) return false;
        string valeur = texte.Trim();
        for (int i = 1; i < valeur.Length; i++)
        {
            if (valeur[i] != '-') continue;
            if (double.TryParse(valeur[..i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double gauche)
                && double.TryParse(valeur[(i + 1)..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double droite))
            {
                bas = gauche;
                haut = droite;
                paire = true;
                return true;
            }
        }
        return double.TryParse(valeur, NumberStyles.Float, CultureInfo.InvariantCulture, out bas);
    }

    private static string TextePlage(double bas, double haut) =>
        bas.ToString(CultureInfo.InvariantCulture) + " - " + haut.ToString(CultureInfo.InvariantCulture);
}
