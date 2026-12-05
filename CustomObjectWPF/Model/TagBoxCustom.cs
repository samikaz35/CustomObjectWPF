// CustomObjectWPF — TagBoxCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Text;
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
using System.Windows.Threading;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Arguments des événements TagAdded / TagRemoved : le tag qui vient
/// d'être ajouté ou enlevé. Le contenu complet est aussi lisible via
/// Tags (ObservableCollection&lt;string&gt;).
/// </summary>
public class TagEventArgs : RoutedEventArgs
{
    /// <summary>TagEventArgs(RoutedEvent, string).</summary>
    public TagEventArgs(RoutedEvent routedEvent, string tag)
        : base(routedEvent)
    {
        Tag = tag;
    }

    /// <summary>Tag.</summary>
    public string Tag { get; }
}

/// <summary>TagEventHandler.</summary>
public delegate void TagEventHandler(object sender, TagEventArgs e);

/// <summary>
/// Arguments de l'événement TagsChanged (nouveau v56) : ce qui a
/// changé dans la collection Tags, en une seule fois.
/// AddedTags = les tags ajoutés, RemovedTags = les tags enlevés,
/// Action = le genre de changement (Add, Remove, Replace, Move,
/// Reset — Reset couvre Tags.Clear() et le remplacement complet
/// de la collection). Le contenu complet est aussi lisible via
/// Tags sur le contrôle.
/// </summary>
public class TagsChangedEventArgs : RoutedEventArgs
{
    /// <summary>TagsChangedEventArgs(RoutedEvent, NotifyCollectionChangedAction, IReadOnlyList&lt;string&gt;, IReadOnlyList&lt;string&gt;).</summary>
    public TagsChangedEventArgs(
        RoutedEvent routedEvent,
        NotifyCollectionChangedAction action,
        IReadOnlyList<string> tagsAjoutes,
        IReadOnlyList<string> tagsEnleves)
        : base(routedEvent)
    {
        Action = action;
        AddedTags = tagsAjoutes;
        RemovedTags = tagsEnleves;
    }

    /// <summary>Action.</summary>
    public NotifyCollectionChangedAction Action { get; }

    /// <summary>AddedTags.</summary>
    public IReadOnlyList<string> AddedTags { get; }

    /// <summary>RemovedTags.</summary>
    public IReadOnlyList<string> RemovedTags { get; }
}

/// <summary>TagsChangedEventHandler.</summary>
public delegate void TagsChangedEventHandler(object sender, TagsChangedEventArgs e);

/// <summary>
/// Champ de tags (pastilles) : on tape un mot, Entrée ou virgule, et
/// le mot devient une pastille avec un X pour l'enlever. Backspace
/// sur le champ vide enlève le dernier tag. Le champ se vide après
/// chaque ajout (seulement si au moins un tag a été ajouté : si le
/// mot est refusé — doublon ou limite atteinte — le texte reste pour
/// qu'on puisse le corriger).
///
/// Classe de base (RA4.1) : Control. WPF n'a pas de contrôle de tags
/// (pas de TagBox, pas de ListBox qui fasse ça) : rien d'hérité ne
/// fait le travail, donc on part de Control et on dessine tout.
/// Le champ de saisie interne est un vrai TextBox WPF
/// (PART_InputBox du template XAML, dernier enfant du WrapPanel,
/// remis à la fin par RebuildTags après les pastilles) : il
/// apporte la saisie, le curseur, la sélection et le
/// copier/coller.
/// Le clavier (Entrée, virgule, Backspace sur champ vide) est géré
/// en PreviewKeyDown sur ce champ interne (RA4.3) : on devance la
/// base avant qu'elle insère la virgule ou le retour, sinon le
/// caractère apparaîtrait dans le champ.
///
/// NOTE — pas de ShowClearButton (RA4.5.a, volontaire) : chaque
/// pastille a déjà son propre X ; un X global effacerait tous les
/// tags d'un coup, ce qui est trop dangereux pour un champ de saisie.
/// Pour tout effacer en code : monTagBox.Tags.Clear().
/// NOTE — pas de propriété Text / InputText (RA4.5.a, volontaire) :
/// le texte en cours de frappe est transitoire, il devient un tag à
/// Entrée ou à la virgule ; Tags est la seule source de vérité.
/// NOTE — pas de IsReadOnly (RA4.5.a, volontaire) : ce n'est pas
/// demandé pour la v37. Pour un affichage seul, IsEnabled = False
/// grise le contrôle (comme les autres contrôles).
/// NOTE — pas de HoverBackground / PressedBackground (RA4.5.a,
/// volontaire) : le champ n'a pas d'état survol / clic distinct qui
/// ait du sens — le focus (FocusedBorderBrush) suffit.
/// NOTE — pas de TagFontSize (RA4.5.a, volontaire) : les pastilles
/// et le champ suivent FontSize du contrôle (hérité, déjà dans WPF).
/// La scrollbar verticale du champ (nouveau v53, P30) se customise
/// avec les 12 propriétés ScrollBar* : mêmes noms et mêmes défauts
/// que ScrollViewerCustom (RA5.8).
///
/// Utilisation de base (XAML) :
///   &lt;custom:TagBoxCustom Watermark="Ajoute un tag..." /&gt;
///   &lt;custom:TagBoxCustom Watermark="Catégories..." TagAdded="MesTags_TagAdded"&gt;
///     &lt;custom:TagBoxCustom.Tags&gt;
///       &lt;sys:String&gt;C#&lt;/sys:String&gt;
///       &lt;sys:String&gt;WPF&lt;/sys:String&gt;
///     &lt;/custom:TagBoxCustom.Tags&gt;
///   &lt;/custom:TagBoxCustom&gt;
/// (Il faut xmlns:sys="clr-namespace:System;assembly=System.Runtime"
/// dans la fenêtre pour la syntaxe par élément ci-dessus.)
/// En code : monTagBox.TryAddTag("C#"); monTagBox.Tags.Remove("WPF");
///   foreach (string tag in monTagBox.Tags) { ... }
/// Événements : TagAdded / TagRemoved (un tag à la fois) et
/// TagsChanged (nouveau v56 : un seul événement par changement de
/// la collection, y compris Tags.Clear() et le remplacement de la
/// collection par Binding ou code — c'est lui qu'on écoute pour
/// écoute TagsChanged pour sauvegarder sans rater un cas).
/// Template en XAML (Model/TagBoxCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_...
/// sont le contrat du template (voir [TemplatePart]
/// ci-dessous) ; les pastilles restent générées en code dans
/// PART_TagsPanel (leur nombre change tout le temps), avec un
/// sous-template de bouton X partagé (RemoveButtonTemplate).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_TagsScroll", Type = typeof(ScrollViewerCustom))]
[TemplatePart(Name = "PART_TagsPanel", Type = typeof(WrapPanel))]
[TemplatePart(Name = "PART_InputBox", Type = typeof(TextBox))]
public class TagBoxCustom : Control
{
    // v59 : le template vit en XAML (Model/TagBoxCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur TagBoxCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static TagBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TagBoxCustom),
            new FrameworkPropertyMetadata(typeof(TagBoxCustom)));
    }

    #region Dependency Properties

    /// <summary>
    /// La liste des tags. ObservableCollection : on peut ajouter /
    /// retirer des tags en code, les pastilles se reconstruisent
    /// toutes seules. Bindable dans les deux sens (TwoWay par
    /// défaut). Défaut : une collection vide (chaque contrôle a SA
    /// propre collection, créée dans le constructeur : modifier les
    /// tags d'un TagBox ne touche pas ceux des autres — même pattern
    /// que PresetColors du ColorPickerCustom).
    /// En XAML, on la remplit par élément (voir l'exemple en tête de
    /// ce fichier) ou on la laisse vide et l'utilisateur tape.
    /// Rendu borné (v59, lot 2C) : au plus 5000 pastilles sont
    /// dessinées ; une collection plus grande (Binding ou
    /// Tags.Add direct) garde toutes ses données, seuls les tags
    /// au-delà de 5000 ne sont pas dessinés.
    /// </summary>
    public static readonly DependencyProperty TagsProperty =
        DependencyProperty.Register(
            nameof(Tags),
            typeof(ObservableCollection<string>),
            typeof(TagBoxCustom),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnTagsChanged));

    private static void OnTagsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TagBoxCustom control)
        {
            control.OnTagsChangedInternal(
                e.OldValue as ObservableCollection<string>,
                e.NewValue as ObservableCollection<string>);
            control.LeverChangementValeurUIA(
                JoindreTagsUIA(e.OldValue as ObservableCollection<string>),
                JoindreTagsUIA(e.NewValue as ObservableCollection<string>));
        }
    }

    /// <summary>
    /// Texte d'aide affiché quand il n'y a aucun tag et que le champ
    /// est vide (ex. "Ajoute un tag..."). Vide (défaut) = pas de
    /// texte d'aide. Plafond de sécurité (v59, lot 3B) : la valeur
    /// effective est tronquée à 256 caractères (la source d'un
    /// Binding garde sa valeur) ; un texte d'aide légitime tient
    /// en quelques dizaines de caractères.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(TagBoxCustom),
            new PropertyMetadata("", null, CoerceWatermark));

    // Plafond du texte d'aide (v59, lot 3B) : 256 caractères. Un
    // watermark géant venu de données (Binding, JSON) serait
    // mesuré par le TextBlock à chaque layout du champ vide ; la
    // troncature garde le début du texte. Même plafond que les
    // formats (256, lot 2) et les affixes du NumericUpDown.
    internal const int LongueurMaxWatermark = 256;

    // Plafonne le texte d'aide (fonction pure, testée en
    // console) : null reste null, un texte de 256 caractères ou
    // moins est inchangé.
    internal static string? PlafonnerWatermark(string? texte) =>
        texte == null || texte.Length <= LongueurMaxWatermark
            ? texte
            : texte.Substring(0, LongueurMaxWatermark);

    private static object CoerceWatermark(DependencyObject d, object baseValue) =>
        PlafonnerWatermark(baseValue as string)!;

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// (Couleur pleine, sans opacité : c'est elle qui fait la
    /// différence avec le texte tapé. Le watermark est toujours un
    /// peu transparent, opacité fixe 0,6, comme un vrai placeholder.)
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif. Défaut : 10.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(TagBoxCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCoins));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond d'une pastille (tag). Défaut : null = gris clair
    /// (Brushes.LightGray), via FirstNonNullBrushConverter (RA5.1 :
    /// le défaut reste null, la retombée vit dans la résolution,
    /// pas dans le DP — un Style peut donc toujours poser
    /// TagBackground).
    /// </summary>
    public static readonly DependencyProperty TagBackgroundProperty =
        DependencyProperty.Register(
            nameof(TagBackground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnTagVisualChanged));

    /// <summary>
    /// Couleur du texte d'une pastille (et de son X). Défaut :
    /// null = Foreground du contrôle (noir par défaut), via
    /// FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty TagForegroundProperty =
        DependencyProperty.Register(
            nameof(TagForeground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnTagVisualChanged));

    /// <summary>
    /// Coins arrondis d'une pastille. Défaut : 6 (v38 — avant,
    /// 1000 = pilule ; Samuel trouvait les pastilles trop rondes).
    /// 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty TagCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(TagCornerRadius),
            typeof(CornerRadius),
            typeof(TagBoxCustom),
            new PropertyMetadata(new CornerRadius(6), OnTagVisualChanged, CoerceCoins));

    /// <summary>
    /// Espacement horizontal entre deux pastilles (en px), et entre
    /// la dernière pastille et le champ de saisie. Défaut : 6.
    /// (Pas d'espacement avant la première pastille.) Une valeur
    /// invalide (NaN, infinie ou négative) est coercée à 0 (v58) :
    /// une marge NaN ou infinie invalide la mesure du WrapPanel
    /// (DesiredSize NaN, layout qui ne converge plus).
    /// </summary>
    public static readonly DependencyProperty TagSpacingProperty =
        DependencyProperty.Register(
            nameof(TagSpacing),
            typeof(double),
            typeof(TagBoxCustom),
            new PropertyMetadata(6.0, OnTagVisualChanged, CoerceTagSpacing));

    private static object CoerceTagSpacing(DependencyObject d, object baseValue) =>
        AssainirEspacement((double)baseValue);

    // Espacement sain : NaN, infini ou négatif -> 0. Math.Max(0, x)
    // ne suffit pas : Math.Max(0, NaN) vaut NaN.
    internal static double AssainirEspacement(double valeur)
    {
        return double.IsNaN(valeur) || double.IsInfinity(valeur) || valeur < 0 ? 0.0 : valeur;
    }

    // Coins sains (v58) : chaque composante NaN, infinie ou
    // négative devient 0 (un CornerRadius NaN donne une géométrie
    // NaN à la bordure).
    private static object CoerceCoins(DependencyObject d, object baseValue)
    {
        CornerRadius coins = (CornerRadius)baseValue;
        return new CornerRadius(
            AssainirEspacement(coins.TopLeft), AssainirEspacement(coins.TopRight),
            AssainirEspacement(coins.BottomRight), AssainirEspacement(coins.BottomLeft));
    }

    /// <summary>
    /// Autorise deux fois le même tag (faux par défaut). Faux : un
    /// mot déjà présent est refusé (TryAddTag retourne faux et le
    /// texte reste dans le champ). La comparaison est exacte
    /// (sensible à la casse : "C#" et "c#" sont deux tags
    /// différents) — c'est le choix le plus simple, voir API.md.
    /// Le test de présence est en O(1) (v59, lot 2C : miroir
    /// interne synchronisé avec la collection, même sémantique
    /// ordinale qu'avant).
    /// </summary>
    public static readonly DependencyProperty AllowDuplicatesProperty =
        DependencyProperty.Register(
            nameof(AllowDuplicates),
            typeof(bool),
            typeof(TagBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Nombre maximum de tags. 0 (défaut) = illimité. Au-delà, un
    /// nouveau tag est refusé (TryAddTag retourne faux et le texte
    /// reste dans le champ). La limite n'est appliquée que par
    /// TryAddTag (clavier) : un Tags.Add direct en code la contourne
    /// — on ne peut pas intercepter l'ajout dans la collection.
    /// Plafond de sécurité (v59, lot 2C) : la limite effective de
    /// TryAddTag ne dépasse jamais 5000 tags, même avec MaxTags = 0
    /// ou un MaxTags plus grand — un collage ou un Binding hostile
    /// ne peut plus créer des dizaines de milliers de pastilles.
    /// </summary>
    public static readonly DependencyProperty MaxTagsProperty =
        DependencyProperty.Register(
            nameof(MaxTags),
            typeof(int),
            typeof(TagBoxCustom),
            new PropertyMetadata(0));

    private static void OnTagVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TagBoxCustom control) control.RebuildTags();
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(TagBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(TagBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    /// <summary>
    /// Rayon de flou du néon. Défaut : 20 (RA5.8.1 — harmonisé,
    /// comme les autres contrôles ; jamais 12).
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(TagBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TagBoxCustom control) control.RefreshNeon();
    }

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3", "Nouveau"). null
    /// (défaut) = pas de badge. Vide = simple point 12 x 12,
    /// sans texte. Le rendu est factorisé dans BadgeHelper
    /// (Common.cs), comme le Néon : ce contrôle ne dessine rien
    /// lui-même, il appelle juste RefreshBadge().
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    /// <summary>
    /// Le coin où se pose la pastille badge. Défaut : TopRight
    /// (en haut à droite, le coin classique d'un badge).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(TagBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgeChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif
    /// #FFE53935 (résolu par BadgeHelper).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) =
    /// blanc (résolu par BadgeHelper).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(TagBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeChanged));


    private static void OnBadgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TagBoxCustom control) control.RefreshBadge();
    }

    // ---- Scrollbar du champ (nouveau v53, P30) : les 12
    // propriétés de ScrollViewerCustom, exposées ici pour qu'on
    // puisse customiser la scrollbar verticale du champ (les
    // pastilles s'enroulent sur plusieurs lignes, le champ grandit
    // et la barre apparaît quand il y a trop de lignes). Elles
    // sont envoyées telles quelles au ScrollViewerCustom interne
    // du template (bindings TemplatedParent, pas de callback ici :
    // les bindings propagent les changements tout seuls, sans
    // rien reconstruire). Mêmes noms, mêmes types, mêmes défauts
    // que sur ScrollViewerCustom (un seul design de scrollbar,
    // RA5.8). ----

    /// <summary>
    /// Couleur de la pastille de la scrollbar du champ de tags. Défaut : gris clair
    /// #FFC8C8C8 (voir ScrollViewerCustom.DefaultScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarThumbBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush));

    /// <summary>
    /// Couleur de la piste de la scrollbar du champ de tags. Défaut : gris très clair
    /// #FFF0F0F0 (voir ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar du champ de tags au survol. Défaut :
    /// gris moyen #FFA8A8A8 (voir ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar du champ de tags pendant le drag.
    /// Défaut : gris foncé #FF808080 (voir
    /// ScrollViewerCustom.DefaultScrollBarPressedBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarPressedBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarPressedBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush));

    /// <summary>
    /// Largeur de la scrollbar du champ de tags, en px.
    /// Défaut : 12 (voir ScrollViewerCustom.DefaultScrollBarWidth).
    /// NaN, négative ou sous 4 px = ramenée à 12 par le
    /// ScrollViewerCustom interne.
    /// </summary>
    public static readonly DependencyProperty ScrollBarWidthProperty =
        DependencyProperty.Register(
            nameof(ScrollBarWidth),
            typeof(double),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth));

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar du champ de tags. Défaut : 6
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Opacité de la scrollbar du champ de tags (0 =
    /// invisible, 1 = opaque). Défaut : 1 (voir
    /// ScrollViewerCustom.DefaultScrollBarOpacity).
    /// </summary>
    public static readonly DependencyProperty ScrollBarOpacityProperty =
        DependencyProperty.Register(
            nameof(ScrollBarOpacity),
            typeof(double),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity));

    /// <summary>
    /// Affiche des flèches aux deux bouts de la scrollbar du champ de tags (haut /
    /// bas) pour défiler ligne par ligne. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty ShowArrowButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowArrowButtons),
            typeof(bool),
            typeof(TagBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Coins arrondis de la PISTE de la scrollbar du champ de tags
    /// (la barre extérieure, pas la pastille). Défaut : 6,
    /// comme la pastille (voir
    /// ScrollViewerCustom.DefaultScrollBarCornerRadius) : la barre
    /// forme une pilule.
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackCornerRadius),
            typeof(CornerRadius),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Fond des flèches de la scrollbar du champ de tags (quand
    /// ShowArrowButtons est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond des flèches de la scrollbar du champ de tags quand
    /// la souris est dessus. null (défaut) = garde
    /// ScrollBarArrowBackground.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowHoverBackground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur des triangles des flèches de la scrollbar du champ de tags
    /// (quand ShowArrowButtons est vrai). null (défaut) =
    /// la couleur de la pastille (ScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowForegroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowForeground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null));


    #endregion

    #region Événements TagAdded / TagRemoved / TagsChanged

    /// <summary>
    /// Se déclenche quand un tag est ajouté (Entrée / virgule dans
    /// le champ, TryAddTag en code, ou Tags.Add direct). e.Tag =
    /// le tag ajouté. En XAML : TagAdded="MesTags_TagAdded".
    /// En code : monTagBox.TagAdded += (s, e) => { string t = e.Tag; };
    /// </summary>
    public static readonly RoutedEvent TagAddedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(TagAdded),
            RoutingStrategy.Bubble,
            typeof(TagEventHandler),
            typeof(TagBoxCustom));

    /// <summary>TagAdded.</summary>
    public event TagEventHandler TagAdded
    {
        add => AddHandler(TagAddedEvent, value);
        remove => RemoveHandler(TagAddedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand un tag est enlevé (X sur la pastille,
    /// Backspace sur le champ vide, ou Tags.Remove en code).
    /// e.Tag = le tag enlevé. Attention : Tags.Clear() ne lève PAS
    /// TagRemoved un par un (la collection lève un seul événement
    /// Reset, sans la liste des tags enlevés) — TagsChanged, lui,
    /// donne la liste complète des tags enlevés (nouveau v56).
    /// </summary>
    public static readonly RoutedEvent TagRemovedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(TagRemoved),
            RoutingStrategy.Bubble,
            typeof(TagEventHandler),
            typeof(TagBoxCustom));

    /// <summary>TagRemoved.</summary>
    public event TagEventHandler TagRemoved
    {
        add => AddHandler(TagRemovedEvent, value);
        remove => RemoveHandler(TagRemovedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand la collection Tags change, en une seule
    /// fois par changement (nouveau v56) : ajout, retrait,
    /// Tags.Clear(), ou remplacement complet de la collection
    /// (Binding, code, XAML). e.AddedTags / e.RemovedTags donnent
    /// les tags ajoutés et enlevés (pour Clear, RemovedTags
    /// contient tous les tags qui étaient là) ; e.Action donne le
    /// genre de changement. Ordre : TagAdded / TagRemoved (un par
    /// tag) se déclenchent d'abord, puis TagsChanged une fois —
    /// écoute TagsChanged pour sauvegarder sans rater le cas
    /// Clear, que TagRemoved ne couvre pas.
    /// En XAML : TagsChanged="MesTags_TagsChanged".
    /// En code : monTagBox.TagsChanged += (s, e) => Sauver(monTagBox.Tags);
    /// </summary>
    public static readonly RoutedEvent TagsChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(TagsChanged),
            RoutingStrategy.Bubble,
            typeof(TagsChangedEventHandler),
            typeof(TagBoxCustom));

    /// <summary>TagsChanged.</summary>
    public event TagsChangedEventHandler TagsChanged
    {
        add => AddHandler(TagsChangedEvent, value);
        remove => RemoveHandler(TagsChangedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>La liste des tags.</summary>
    [Category("Données")]
    [Description("La liste des tags.")]
    public ObservableCollection<string>? Tags
    {
        get => (ObservableCollection<string>?)GetValue(TagsProperty);
        set => SetValue(TagsProperty, value);
    }

    /// <summary>Texte d'aide affiché quand il n'y a aucun tag et que le champ est vide (ex. « Ajouter un tag… »).</summary>
    [Category("Texte")]
    [Description("Texte d'aide affiché quand il n'y a aucun tag et que le champ est vide (ex. « Ajouter un tag… »).")]
    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    /// <summary>Couleur du texte d'aide.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte d'aide.")]
    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    /// <summary>Coins arrondis du champ.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du champ.")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Couleur de la bordure quand le champ a le focus (clavier).</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure quand le champ a le focus (clavier).")]
    public Brush? FocusedBorderBrush
    {
        get => (Brush?)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Fond d'une pastille (tag).</summary>
    [Category("Apparence")]
    [Description("Fond d'une pastille (tag).")]
    public Brush? TagBackground
    {
        get => (Brush?)GetValue(TagBackgroundProperty);
        set => SetValue(TagBackgroundProperty, value);
    }

    /// <summary>Couleur du texte d'une pastille (et de son X).</summary>
    [Category("Apparence")]
    [Description("Couleur du texte d'une pastille (et de son X).")]
    public Brush? TagForeground
    {
        get => (Brush?)GetValue(TagForegroundProperty);
        set => SetValue(TagForegroundProperty, value);
    }

    /// <summary>Coins arrondis d'une pastille.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis d'une pastille.")]
    public CornerRadius TagCornerRadius
    {
        get => (CornerRadius)GetValue(TagCornerRadiusProperty);
        set => SetValue(TagCornerRadiusProperty, value);
    }

    /// <summary>Espacement horizontal entre deux pastilles (en px), et entre la dernière pastille et le champ de saisie.</summary>
    [Category("Disposition")]
    [Description("Espacement horizontal entre deux pastilles (en px), et entre la dernière pastille et le champ de saisie.")]
    public double TagSpacing
    {
        get => (double)GetValue(TagSpacingProperty);
        set => SetValue(TagSpacingProperty, value);
    }

    /// <summary>Autorise deux fois le même tag (faux par défaut).</summary>
    [Category("Comportement")]
    [Description("Autorise deux fois le même tag (faux par défaut).")]
    public bool AllowDuplicates
    {
        get => (bool)GetValue(AllowDuplicatesProperty);
        set => SetValue(AllowDuplicatesProperty, value);
    }

    /// <summary>Nombre maximum de tags.</summary>
    [Category("Comportement")]
    [Description("Nombre maximum de tags.")]
    public int MaxTags
    {
        get => (int)GetValue(MaxTagsProperty);
        set => SetValue(MaxTagsProperty, value);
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

    // ---- Scrollbar du champ (nouveau v53, P30) : transmises au
    // ScrollViewerCustom interne du template.

    /// <summary>Couleur de la pastille de la scrollbar du champ de tags.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar du champ de tags.")]
    public Brush ScrollBarThumbBrush
    {
        get => (Brush)GetValue(ScrollBarThumbBrushProperty);
        set => SetValue(ScrollBarThumbBrushProperty, value);
    }

    /// <summary>Couleur de la piste de la scrollbar du champ de tags.</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste de la scrollbar du champ de tags.")]
    public Brush ScrollBarTrackBrush
    {
        get => (Brush)GetValue(ScrollBarTrackBrushProperty);
        set => SetValue(ScrollBarTrackBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar du champ de tags au survol.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar du champ de tags au survol.")]
    public Brush ScrollBarHoverBrush
    {
        get => (Brush)GetValue(ScrollBarHoverBrushProperty);
        set => SetValue(ScrollBarHoverBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar du champ de tags pendant le drag.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar du champ de tags pendant le drag.")]
    public Brush ScrollBarPressedBrush
    {
        get => (Brush)GetValue(ScrollBarPressedBrushProperty);
        set => SetValue(ScrollBarPressedBrushProperty, value);
    }

    /// <summary>Largeur de la scrollbar du champ de tags, en px.</summary>
    [Category("Disposition")]
    [Description("Largeur de la scrollbar du champ de tags, en px.")]
    public double ScrollBarWidth
    {
        get => (double)GetValue(ScrollBarWidthProperty);
        set => SetValue(ScrollBarWidthProperty, value);
    }

    /// <summary>Coins arrondis de la pastille de la scrollbar du champ de tags.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la pastille de la scrollbar du champ de tags.")]
    public CornerRadius ScrollBarCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarCornerRadiusProperty);
        set => SetValue(ScrollBarCornerRadiusProperty, value);
    }

    /// <summary>Opacité de la scrollbar du champ de tags (0 = invisible, 1 = opaque).</summary>
    [Category("Apparence")]
    [Description("Opacité de la scrollbar du champ de tags (0 = invisible, 1 = opaque).")]
    public double ScrollBarOpacity
    {
        get => (double)GetValue(ScrollBarOpacityProperty);
        set => SetValue(ScrollBarOpacityProperty, value);
    }

    /// <summary>Affiche des flèches aux deux bouts de la scrollbar du champ de tags (haut / bas) pour défiler ligne par ligne.</summary>
    [Category("Comportement")]
    [Description("Affiche des flèches aux deux bouts de la scrollbar du champ de tags (haut / bas) pour défiler ligne par ligne.")]
    public bool ShowArrowButtons
    {
        get => (bool)GetValue(ShowArrowButtonsProperty);
        set => SetValue(ShowArrowButtonsProperty, value);
    }

    /// <summary>Coins arrondis de la PISTE de la scrollbar du champ de tags (la barre extérieure, pas la pastille).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la PISTE de la scrollbar du champ de tags (la barre extérieure, pas la pastille).")]
    public CornerRadius ScrollBarTrackCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarTrackCornerRadiusProperty);
        set => SetValue(ScrollBarTrackCornerRadiusProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar du champ de tags (quand ShowArrowButtons est vrai).</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar du champ de tags (quand ShowArrowButtons est vrai).")]
    public Brush? ScrollBarArrowBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowBackgroundProperty);
        set => SetValue(ScrollBarArrowBackgroundProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar du champ de tags quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar du champ de tags quand la souris est dessus.")]
    public Brush? ScrollBarArrowHoverBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowHoverBackgroundProperty);
        set => SetValue(ScrollBarArrowHoverBackgroundProperty, value);
    }

    /// <summary>Couleur des triangles des flèches de la scrollbar du champ de tags (quand ShowArrowButtons est vrai).</summary>
    [Category("Apparence")]
    [Description("Couleur des triangles des flèches de la scrollbar du champ de tags (quand ShowArrowButtons est vrai).")]
    public Brush? ScrollBarArrowForeground
    {
        get => (Brush?)GetValue(ScrollBarArrowForegroundProperty);
        set => SetValue(ScrollBarArrowForegroundProperty, value);
    }

    #endregion

    #region Constructeur

    /// <summary>TagBoxCustom().</summary>
    public TagBoxCustom()
    {
        // Chaque contrôle a SA propre collection de tags (créée ici,
        // pas en défaut partagé du DP — un défaut partagé ferait que
        // tous les TagBox partageraient les mêmes tags).
        // Posée avec SetValue (valeur locale) : un binding ou une
        // syntaxe par élément en XAML la remplace normalement, et le
        // callback OnTagsChanged se désabonne de l'ancienne.
        Tags = new ObservableCollection<string>();

        // Défauts neutres posés avec SetCurrentValue (pas d'affectation
        // directe) : un Style qui définit Padding ou Background
        // reprend le dessus normalement (RA5.3).
        // Fond blanc + bordure #FFABADB3 (RA5.7 : thème blanc).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(MinHeightProperty, 32.0);
        // Texte noir par défaut : le fond du champ est blanc par
        // défaut, donc le texte doit être sombre, sinon il est
        // invisible dans une fenêtre sombre (Foreground clair hérité
        // sur fond blanc). Posé avec SetValue (valeur locale) :
        // SetCurrentValue perd contre l'héritage (RA5.4). Un attribut
        // en XAML reprend le dessus (posé après le constructeur) ;
        // un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        // Le contrôle doit pouvoir prendre le focus au clavier (Tab)
        // pour le redonner aussitôt au champ interne (voir
        // OnGotKeyboardFocus). Assignation directe : c'est un
        // comportement, aucun Style n'est censé le définir (RA5.5).
        Focusable = true;

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Tags : ajout / retrait / collection

    // Photo du contenu de Tags après le dernier changement
    // (nouveau v56) : un Reset de la collection (Tags.Clear()) ne
    // dit pas quels tags ont disparu, donc on garde la copie
    // d'avant pour remplir RemovedTags de TagsChanged.
    private List<string> _contenuPrecedent = new();

    // Plafonds de sécurité (v59, lot 2C — rapport sécurité §2.8) :
    // un collage ou un Binding hostile ne doit ni geler l'UI
    // (comparaisons quadratiques, milliers de pastilles) ni
    // allouer sans borne. Ce sont des changements de comportement
    // documentés : au-delà des plafonds, TryAddTag refuse (retourne
    // faux, le texte reste dans le champ) comme pour un doublon.
    // Un Tags.Add direct en code contourne toujours les plafonds
    // d'ajout (on ne peut pas intercepter l'ajout dans la
    // collection, comme MaxTags) — mais le rendu reste borné
    // (RebuildTags) et le texte des pastilles plafonné
    // (TextePastille), donc même une collection hostile remplie
    // par Binding ne gèle plus le contrôle.
    // LongueurMaxTag : un tag est un mot ou une courte expression ;
    // 1024 caractères est très au-delà de tout usage réel et borne
    // la mesure de la pastille et de son info-bulle.
    // PlafondAjoutsParLot : borne le travail d'un seul collage (le
    // scénario VAL-36 colle 1000 tags : il reste entier) ; un
    // deuxième collage peut ajouter les 1000 suivants.
    // PlafondMorceauxParLot : borne le balayage d'un lot même si
    // presque tout est doublon ou vide (100 x 100 cellules Excel).
    // PlafondTotalTags : borne le nombre de pastilles (layout du
    // WrapPanel) à 5 fois le plus gros collage testé.
    internal const int LongueurMaxTag = 1024;
    internal const int PlafondAjoutsParLot = 1000;
    internal const int PlafondMorceauxParLot = 10000;
    // PlafondCaracteresRefuses : borne le texte des morceaux
    // refusés remis dans le champ après un collage — le champ ne
    // devient pas un dépôt de texte géant (constante du lot 3B ;
    // le littéral 100000 du lot 2C, valeur inchangée).
    internal const int PlafondCaracteresRefuses = 100000;
    internal const int PlafondTotalTags = 5000;

    // Miroir de présence des tags (v59, lot 2C) : comptes par tag,
    // comparaison ordinale (sensible à la casse) — exactement la
    // sémantique du Tags.Contains d'avant (List.Contains utilise
    // l'égalité ordinale par défaut : « C# » et « c# » restent
    // deux tags différents, comme documenté sur AllowDuplicates).
    // Le test de doublon passe de O(n) à O(1) : un collage de n
    // tags coûtait O(n²) comparaisons. Les comptes (et pas un
    // simple ensemble) tolèrent les doublons présents dans la
    // collection (AllowDuplicates, Tags.Add direct) : retirer une
    // copie ne fait pas « disparaître » l'autre. _miroirTotal
    // compte toutes les entrées (null inclus, possible par
    // Tags.Add(null) en code hostile) et doit toujours égaler
    // Tags.Count ; sinon le miroir est reconstruit avant de
    // répondre (filet anti-désync, une comparaison en régime
    // normal). Le miroir est tenu à jour aux deux seuls points de
    // passage des changements : OnTagsChangedInternal
    // (remplacement de collection) et Tags_CollectionChanged.
    private readonly Dictionary<string, int> _miroirTags = new(StringComparer.Ordinal);
    private int _miroirTotal;

    private void ReconstruireMiroir()
    {
        _miroirTags.Clear();
        _miroirTotal = 0;
        if (Tags == null) return;
        foreach (string? tag in Tags)
        {
            _miroirTotal++;
            if (tag == null) continue;
            _miroirTags[tag] = _miroirTags.TryGetValue(tag, out int n) ? n + 1 : 1;
        }
    }

    private void MiroirAjouter(object? item)
    {
        _miroirTotal++;
        if (item is string tag)
            _miroirTags[tag] = _miroirTags.TryGetValue(tag, out int n) ? n + 1 : 1;
    }

    private void MiroirRetirer(object? item)
    {
        _miroirTotal--;
        if (item is string tag && _miroirTags.TryGetValue(tag, out int n))
        {
            if (n <= 1) _miroirTags.Remove(tag);
            else _miroirTags[tag] = n - 1;
        }
    }

    // Présence en O(1), avec le filet de resynchronisation décrit
    // sur _miroirTags.
    private bool ContientTag(string tag)
    {
        if (Tags == null) return false;
        if (_miroirTotal != Tags.Count) ReconstruireMiroir();
        return _miroirTags.ContainsKey(tag);
    }

    // Normalise un candidat tag (fonction pure, testée en
    // console) : rogné (même rognage que string.Trim), puis null
    // si vide ou plus long que LongueurMaxTag (refusé, jamais
    // tronqué : tronquer changerait le tag en silence et pourrait
    // créer un doublon). La plage rognée est calculée par indices
    // (v59, lot 3B) : seul un candidat acceptable est matérialisé
    // — un candidat géant (collage, Binding) ne coûte que le
    // balayage de ses espaces de bord, pas une copie complète
    // avant le verdict. Verdicts identiques à l'ancienne forme.
    internal static string? NormaliserTag(string? texte)
    {
        if (texte == null) return null;
        int debut = 0;
        int fin = texte.Length;
        while (debut < fin && char.IsWhiteSpace(texte[debut])) debut++;
        while (fin > debut && char.IsWhiteSpace(texte[fin - 1])) fin--;
        int longueur = fin - debut;
        if (longueur == 0 || longueur > LongueurMaxTag) return null;
        return texte.Substring(debut, longueur);
    }

    // Limite effective du nombre de tags (fonction pure, testée en
    // console) : MaxTags quand il est positif, jamais au-dessus du
    // plafond de sécurité ; MaxTags négatif ou 0 (illimité
    // documenté) donne le plafond.
    internal static int LimiteEffectiveTags(int maxTags) =>
        maxTags > 0 ? Math.Min(maxTags, PlafondTotalTags) : PlafondTotalTags;

    // Plages des morceaux d'un texte (fonction pure, testée en
    // console) : mêmes frontières et même plafond que
    // DecouperEnMorceaux, mais sans matérialiser les morceaux —
    // l'appelant calcule la plage rognée par indices et ne
    // construit que les candidats acceptables (v59, lot 3B :
    // bornage avant allocation, sémantique inchangée).
    internal static IEnumerable<(int Debut, int Longueur)> DecouperEnPlages(string texte, int maxMorceaux)
    {
        int debut = 0;
        int produits = 0;
        while (produits < maxMorceaux)
        {
            int sep = texte.IndexOfAny(SeparateursTags, debut);
            if (sep < 0)
            {
                yield return (debut, texte.Length - debut);
                yield break;
            }
            yield return (debut, sep - debut);
            produits++;
            debut = sep + 1;
        }
    }

    // Découpe un texte en morceaux sur les séparateurs,
    // paresseusement (fonction pure, testée en console) : même
    // découpage que string.Split(SeparateursTags) — mêmes
    // morceaux, même ordre, morceaux vides inclus — mais sans
    // allouer le tableau complet : au plus maxMorceaux morceaux
    // sont produits et le reste du texte n'est même pas balayé. Un
    // collage de plusieurs mégaoctets ne coûte donc que le
    // balayage des premiers morceaux. Réimplémenté sur
    // DecouperEnPlages (lot 3B) : contrat inchangé.
    internal static IEnumerable<string> DecouperEnMorceaux(string texte, int maxMorceaux)
    {
        foreach ((int debut, int longueur) in DecouperEnPlages(texte, maxMorceaux))
            yield return texte.Substring(debut, longueur);
    }

    // Le texte qui résulterait d'un collage contient-il un
    // séparateur de tags ? (fonction pure, testée en console)
    // Le candidat virtuel est actuel[0..debut) + colle +
    // actuel[debut+longueurSelection..] : le séparateur est
    // cherché segment par segment, sans matérialiser le candidat
    // (v59, lot 3B — avant, la concaténation allouait une copie
    // complète du texte collé avant tout bornage).
    internal static bool ContientSeparateurCollage(string actuel, string colle, int debut, int longueurSelection)
    {
        if (actuel.IndexOfAny(SeparateursTags, 0, debut) >= 0) return true;
        if (colle.IndexOfAny(SeparateursTags) >= 0) return true;
        int reprise = debut + longueurSelection;
        return actuel.IndexOfAny(SeparateursTags, reprise, actuel.Length - reprise) >= 0;
    }

    // Morceaux du candidat de collage, bornés avant allocation
    // (fonction pure, testée en console) : même découpage que
    // DecouperEnMorceaux(candidat) — mêmes morceaux, même ordre,
    // même plafond de morceaux examinés — mais le candidat
    // virtuel (actuel[0..debut) + colle +
    // actuel[debut+longueurSelection..]) n'est jamais
    // matérialisé : les frontières sont cherchées segment par
    // segment (IndexOfAny), la longueur rognée de chaque morceau
    // est calculée par indices, et le texte rogné n'est construit
    // que s'il tient dans PlafondCaracteresRefuses caractères
    // (au-delà, Texte est null et LongueurRognee suffit à
    // l'appelant pour refuser sans allouer). Un collage de
    // plusieurs mégaoctets ne coûte donc que des balayages
    // linéaires et des allocations bornées par les plafonds du
    // lot 2C (1000 ajouts / 10000 morceaux / 1024 caractères /
    // 100 000 caractères de refusés) — sémantique inchangée.
    internal static IEnumerable<(string? Texte, int LongueurRognee)> MorceauxCollage(
        string actuel, string colle, int debut, int longueurSelection, int maxMorceaux)
    {
        int finPrefixe = debut;
        int finColle = debut + colle.Length;
        int reprise = debut + longueurSelection;
        int longueur = finColle + (actuel.Length - reprise);

        char Caractere(int i) =>
            i < finPrefixe ? actuel[i]
            : i < finColle ? colle[i - finPrefixe]
            : actuel[reprise + (i - finColle)];

        int SeparateurSuivant(int depuis)
        {
            if (depuis < finPrefixe)
            {
                int i = actuel.IndexOfAny(SeparateursTags, depuis, finPrefixe - depuis);
                if (i >= 0) return i;
            }
            if (depuis < finColle)
            {
                int i = colle.IndexOfAny(SeparateursTags, Math.Max(depuis, finPrefixe) - finPrefixe);
                if (i >= 0) return finPrefixe + i;
            }
            int j = actuel.IndexOfAny(SeparateursTags, reprise + Math.Max(0, depuis - finColle));
            return j >= 0 ? finColle + (j - reprise) : -1;
        }

        string Materialiser(int debutRogne, int finRognee)
        {
            var sb = new StringBuilder(finRognee - debutRogne);
            if (debutRogne < finPrefixe)
                sb.Append(actuel, debutRogne, Math.Min(finRognee, finPrefixe) - debutRogne);
            int debutColle = Math.Max(debutRogne, finPrefixe);
            if (debutColle < Math.Min(finRognee, finColle))
                sb.Append(colle, debutColle - finPrefixe, Math.Min(finRognee, finColle) - debutColle);
            int debutSuffixe = Math.Max(debutRogne, finColle);
            if (debutSuffixe < finRognee)
                sb.Append(actuel, reprise + (debutSuffixe - finColle), finRognee - debutSuffixe);
            return sb.ToString();
        }

        int debutMorceau = 0;
        int produits = 0;
        while (produits < maxMorceaux)
        {
            int sep = SeparateurSuivant(debutMorceau);
            int finMorceau = sep < 0 ? longueur : sep;
            int debutRogne = debutMorceau;
            int finRognee = finMorceau;
            while (debutRogne < finRognee && char.IsWhiteSpace(Caractere(debutRogne))) debutRogne++;
            while (finRognee > debutRogne && char.IsWhiteSpace(Caractere(finRognee - 1))) finRognee--;
            int longueurRognee = finRognee - debutRogne;
            yield return (
                longueurRognee <= PlafondCaracteresRefuses ? Materialiser(debutRogne, finRognee) : null,
                longueurRognee);
            if (sep < 0) yield break;
            produits++;
            debutMorceau = sep + 1;
        }
    }

    // Texte affiché sur une pastille (fonction pure, testée en
    // console) : le tag tel quel jusqu'à LongueurMaxTag ; au-delà
    // (possible seulement par Tags.Add direct, TryAddTag refuse),
    // les premiers LongueurMaxTag caractères suivis de « … » : la
    // mesure d'un TextBlock de plusieurs mégaoctets gèlerait le
    // layout. Le tag complet reste dans Tags et dans le Tag du
    // bouton X (le retrait enlève le vrai tag). null (Tags.Add
    // hostile) donne un texte vide, comme avant.
    internal static string TextePastille(string? tag) =>
        tag == null ? string.Empty
        : tag.Length <= LongueurMaxTag ? tag
        : tag.Substring(0, LongueurMaxTag) + "…";

    private void OnTagsChangedInternal(
        ObservableCollection<string>? ancienne,
        ObservableCollection<string>? nouvelle)
    {
        if (ancienne != null)
            ancienne.CollectionChanged -= Tags_CollectionChanged;
        if (nouvelle != null)
            nouvelle.CollectionChanged += Tags_CollectionChanged;
        ReconstruireMiroir();
        RebuildTags();
        RefreshWatermark();

        // Remplacement complet de la collection (nouveau v56) :
        // TagsChanged avec l'ancien contenu en RemovedTags et le
        // nouveau en AddedTags. Rien si le contenu est le même
        // (ex. la collection vide posée par le constructeur) : pas
        // d'événement pendant le chargement interne du contrôle.
        List<string> avant = ancienne == null ? new List<string>() : new List<string>(ancienne);
        List<string> apres = nouvelle == null ? new List<string>() : new List<string>(nouvelle);
        _contenuPrecedent = apres;
        if (!SilentUpdate.IsSilent && !avant.SequenceEqual(apres))
        {
            RaiseEvent(new TagsChangedEventArgs(
                TagsChangedEvent,
                NotifyCollectionChangedAction.Reset,
                apres,
                avant));
        }
    }

    // La collection a changé (ajout / retrait en code ou via
    // TryAddTag) : on lève l'événement qui va avec, puis on
    // reconstruit les pastilles. C'est le SEUL endroit qui lève
    // TagAdded / TagRemoved : un ajout par le clavier passe par
    // TryAddTag -> Tags.Add -> ici, donc un seul événement par tag.
    private void Tags_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Accessibilité (UIA) : la valeur exposée (tags joints)
        // vient de changer ; l'ancienne valeur jointe n'est pas
        // reconstituée, les clients relisent la valeur.
        // Jointure seulement si un client UIA écoute : joindre
        // 1000 tags à chaque changement coûtait O(n) par frappe
        // même sans aucun client (VAL-14).
        if (AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged))
            LeverChangementValeurUIA(null, TexteValeurUIA());
        // Miroir de présence (v59, lot 2C), mis à jour AVANT de
        // lever les événements : un handler TagAdded qui appelle
        // TryAddTag en réentrance voit déjà le tag ajouté (comme
        // avec l'ancien Tags.Contains). Move ne change pas le
        // contenu (retrait + ajout du même item = net zéro) ;
        // Reset (Clear) ne dit pas ce qui part : reconstruction.
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            ReconstruireMiroir();
        }
        else
        {
            if (e.OldItems != null)
                foreach (object? item in e.OldItems) MiroirRetirer(item);
            if (e.NewItems != null)
                foreach (object? item in e.NewItems) MiroirAjouter(item);
        }

        if (e.NewItems != null)
        {
            foreach (object? item in e.NewItems)
            {
                if (item is string ajoute && !SilentUpdate.IsSilent)
                    RaiseEvent(new TagEventArgs(TagAddedEvent, ajoute));
            }
        }
        if (e.OldItems != null)
        {
            foreach (object? item in e.OldItems)
            {
                if (item is string enleve && !SilentUpdate.IsSilent)
                    RaiseEvent(new TagEventArgs(TagRemovedEvent, enleve));
            }
        }

        // TagsChanged (nouveau v56) : un seul événement pour tout
        // le changement, après les TagAdded / TagRemoved un par un.
        // Pour un Reset (Tags.Clear()), la collection ne dit pas ce
        // qui a disparu : on le déduit de la photo d'avant.
        List<string> ajoutes = new();
        List<string> enleves = new();
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            List<string> apres = Tags == null ? new List<string>() : new List<string>(Tags);
            enleves.AddRange(_contenuPrecedent);
            ajoutes.AddRange(apres);
        }
        else
        {
            if (e.NewItems != null)
                foreach (object? item in e.NewItems)
                    if (item is string ajoute) ajoutes.Add(ajoute);
            if (e.OldItems != null)
                foreach (object? item in e.OldItems)
                    if (item is string enleve) enleves.Add(enleve);
        }
        _contenuPrecedent = Tags == null ? new List<string>() : new List<string>(Tags);
        if (!SilentUpdate.IsSilent)
        {
            RaiseEvent(new TagsChangedEventArgs(
                TagsChangedEvent, e.Action, ajoutes, enleves));
        }

        SynchroniserPastilles(e);
        RefreshWatermark();
    }

    // Synchronisation incrémentale des pastilles (VAL-14) : un
    // ajout/retrait unitaire ne reconstruit plus les 1000
    // pastilles (O(n²) + bindings jetés retenus par le moteur de
    // binding = 30 s et +3 Go sur 1000 retraits). Ajout : insertion
    // à NewStartingIndex ; retrait : suppression à
    // OldStartingIndex ; remplacement : substitution ; Reset et
    // tout cas incohérent (réentrance d'un handler, plafond de
    // rendu franchi) : RebuildTags complet. Les événements sont
    // déjà levés avant cet appel, comme avant.
    private void SynchroniserPastilles(NotifyCollectionChangedEventArgs e)
    {
        if (_suspensionsRebuild > 0)
        {
            _rebuildEnAttente = true;
            return;
        }
        if (_tagsPanel == null) return;
        int compte = Tags?.Count ?? 0;
        // Plafond de rendu franchi (avant ou après) : le mapping
        // index -> pastille n'est plus 1:1, rebuild complet.
        if (compte > PlafondTotalTags || _tagsPanel.Children.Count - 1 > PlafondTotalTags)
        {
            RebuildTags();
            return;
        }
        try
        {
            Brush fond = EffectiveTagBackground();
            Brush texte = EffectiveTagForeground();
            double espacement = AssainirEspacement(TagSpacing);
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add when e.NewItems != null && e.NewStartingIndex >= 0:
                    for (int i = 0; i < e.NewItems.Count; i++)
                    {
                        if (e.NewItems[i] is string ajoute)
                            _tagsPanel.Children.Insert(e.NewStartingIndex + i,
                                BuildTagPill(ajoute, fond, texte, espacement));
                    }
                    break;
                case NotifyCollectionChangedAction.Remove when e.OldItems != null && e.OldStartingIndex >= 0:
                    for (int i = 0; i < e.OldItems.Count; i++)
                        _tagsPanel.Children.RemoveAt(e.OldStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Replace when e.NewItems != null && e.OldItems != null && e.NewStartingIndex >= 0:
                    for (int i = 0; i < e.NewItems.Count; i++)
                    {
                        if (e.NewItems[i] is string remplace)
                            _tagsPanel.Children[e.NewStartingIndex + i] =
                                BuildTagPill(remplace, fond, texte, espacement);
                    }
                    break;
                case NotifyCollectionChangedAction.Move when e.OldItems != null && e.OldStartingIndex >= 0 && e.NewStartingIndex >= 0:
                    UIElement deplacee = _tagsPanel.Children[e.OldStartingIndex];
                    _tagsPanel.Children.RemoveAt(e.OldStartingIndex);
                    _tagsPanel.Children.Insert(e.NewStartingIndex, deplacee);
                    break;
                default:
                    RebuildTags();
                    return;
            }
            // Cohérence finale : pastilles + champ de saisie.
            if (_tagsPanel.Children.Count != compte + 1)
            {
                RebuildTags();
                return;
            }
            _gelPanneau = -1;
            PlanifierRefreshInputWidth();
        }
        catch
        {
            // Réentrance (un handler a modifié Tags pendant les
            // événements) ou index incohérent : le rebuild complet
            // rétablit l'état exact.
            RebuildTags();
        }
    }

    /// <summary>
    /// Essaie d'ajouter un tag. Retourne vrai si le tag a été ajouté,
    /// faux s'il est refusé : texte vide (après Trim), tag de plus
    /// de 1024 caractères (v59, lot 2C), doublon quand
    /// AllowDuplicates est faux, ou limite atteinte (MaxTags, jamais
    /// au-dessus du plafond de sécurité de 5000 tags — v59,
    /// lot 2C). Le tag est rogné (espaces aux bouts enlevés).
    /// </summary>
    public bool TryAddTag(string? texte)
    {
        if (Tags == null) return false;
        string? tag = NormaliserTag(texte);
        if (tag == null) return false;
        if (!AllowDuplicates && ContientTag(tag)) return false;
        if (Tags.Count >= LimiteEffectiveTags(MaxTags)) return false;
        Tags.Add(tag);
        return true;
    }

    // Séparateurs de tags (v58, W8) : virgule (historique),
    // point-virgule, tabulation et retours de ligne — un collage
    // Excel (cellules séparées par des tabulations, lignes par
    // des retours) ou une liste « a; b; c » donne un tag par
    // morceau. Les morceaux sont rognés par TryAddTag.
    private static readonly char[] SeparateursTags = { ',', ';', '\t', '\r', '\n' };

    // Suspension de la reconstruction des pastilles (v58) :
    // pendant un ajout en lot (collage), chaque Tags.Add levait
    // CollectionChanged -> RebuildTags complet, soit O(n²)
    // constructions de pastilles pour n tags collés. Le compteur
    // regroupe le lot : un seul RebuildTags à la fin. Les
    // événements TagAdded / TagsChanged partent toujours un par
    // un (ils sont levés avant RebuildTags dans le handler).
    private int _suspensionsRebuild;
    private bool _rebuildEnAttente;

    /// <summary>
    /// Ajoute chaque morceau d'un texte séparé par des virgules,
    /// des points-virgules, des tabulations ou des retours de
    /// ligne (v58 : un collage Excel multi-cellules donne un tag
    /// par cellule). Ex. : "C#, WPF, XAML" donne 3 tags.
    /// Retourne le nombre de tags vraiment ajoutés (les doublons
    /// et les refusés ne comptent pas). L'ajout en lot reconstruit
    /// les pastilles une seule fois, à la fin.
    /// Plafonds de sécurité (v59, lot 2C) : au plus 1000 ajouts et
    /// 10000 morceaux examinés par appel — au-delà, les morceaux
    /// restants sont ignorés (un deuxième appel peut continuer).
    /// </summary>
    public int AddTagsFromText(string? texte)
    {
        if (string.IsNullOrEmpty(texte)) return 0;
        int ajoutes = 0;
        _suspensionsRebuild++;
        try
        {
            foreach ((int debutMorceau, int longueurMorceau) in DecouperEnPlages(texte, PlafondMorceauxParLot))
            {
                if (ajoutes >= PlafondAjoutsParLot) break;
                // Bornage avant allocation (v59, lot 3B) : la plage
                // rognée est calculée par indices ; seul un candidat
                // de longueur acceptable est matérialisé. TryAddTag
                // refuserait les autres de toute façon (NormaliserTag),
                // sans effet de bord : comptes inchangés.
                int debutRogne = debutMorceau;
                int finRognee = debutMorceau + longueurMorceau;
                while (debutRogne < finRognee && char.IsWhiteSpace(texte[debutRogne])) debutRogne++;
                while (finRognee > debutRogne && char.IsWhiteSpace(texte[finRognee - 1])) finRognee--;
                int longueurRognee = finRognee - debutRogne;
                if (longueurRognee == 0 || longueurRognee > LongueurMaxTag) continue;
                if (TryAddTag(texte.Substring(debutRogne, longueurRognee))) ajoutes++;
            }
        }
        finally
        {
            _suspensionsRebuild--;
            if (_suspensionsRebuild == 0 && _rebuildEnAttente)
            {
                _rebuildEnAttente = false;
                RebuildTags();
            }
        }
        return ajoutes;
    }

    /// <summary>
    /// Enlève un tag. Retourne vrai si le tag était présent.
    /// (Tags.Remove direct en code fait la même chose.)
    /// </summary>
    public bool RemoveTag(string tag)
    {
        if (Tags == null) return false;
        return Tags.Remove(tag);
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

    // La lueur est appliquée sur la bordure du champ (PART_GlowBorder),
    // PAS sur le contrôle entier : le texte reste net (sinon ClearType
    // désactivé + flou, RA8.1 / RA8.2).
    private Grid? _rootGrid;
    private Border? _glowBorder;
    private WrapPanel? _tagsPanel;
    private Controls.TextBlock? _watermark;
    private Controls.TextBox? _inputBox;

    // Pastille badge (contrat Badge, comme le Néon) : créée une
    // seule fois dans OnApplyTemplate et ajoutée à la grille
    // racine ; RefreshBadge() la met à jour.
    private Border? _badge;

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new TagBoxCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour les
    // clients d'accessibilité, seulement si un client écoute.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        UIElementAutomationPeer.CreatePeerForElement(this)?.RaisePropertyChangedEvent(
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA) : valeur exposée = tags joints par
    // « , » (vide sans tag).
    internal string TexteValeurUIA() => JoindreTagsUIA(Tags);

    private static string JoindreTagsUIA(ObservableCollection<string>? tags)
        => tags == null ? string.Empty : string.Join(", ", tags);

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué — RA6.3, même pattern que NumericUpDownCustom et
        // DatePickerCustom).
        if (_rootGrid != null)
            _rootGrid.PreviewMouseLeftButtonDown -= RootGrid_PreviewMouseLeftButtonDown;
        if (_tagsPanel != null)
            _tagsPanel.SizeChanged -= TagsPanel_SizeChanged;
        if (_inputBox != null)
        {
            _inputBox.PreviewKeyDown -= InputBox_PreviewKeyDown;
            _inputBox.PreviewTextInput -= InputBox_PreviewTextInput;
            _inputBox.TextChanged -= InputBox_TextChanged;
            DataObject.RemovePastingHandler(_inputBox, InputBox_Pasting);
        }

        _rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _tagsPanel = GetTemplateChild("PART_TagsPanel") as WrapPanel;
        _watermark = GetTemplateChild("PART_Watermark") as Controls.TextBlock;
        _inputBox = GetTemplateChild("PART_InputBox") as Controls.TextBox;

        if (_rootGrid != null)
        {
            // Clic n'importe où sur le champ (RA7.1) : le focus va au
            // champ de saisie interne, pour taper tout de suite.
            // En Preview (tunnel) : le clic arrive ici avant tout
            // enfant, donc même si un enfant marque le clic comme
            // géré, le focus est donné quand même.
            _rootGrid.PreviewMouseLeftButtonDown += RootGrid_PreviewMouseLeftButtonDown;
        }
        if (_tagsPanel != null)
            _tagsPanel.SizeChanged += TagsPanel_SizeChanged;

        // Le champ de saisie interne (PART_InputBox du template) :
        // un vrai TextBox WPF, dernier enfant du WrapPanel
        // (RebuildTags le remet à la fin après les pastilles).
        // Sans bordure, fond transparent : on ne voit que le champ
        // du TagBox autour. Ses propriétés de présentation
        // (MinWidth 80, marge haute 7, MaxLength 8192, liaisons
        // Foreground/FontSize) vivent dans le template XAML ; ici
        // on branche seulement les événements (l'ancienne instance
        // a été désabonnée en tête de méthode si le template est
        // réappliqué — elle part avec l'ancien arbre visuel).
        if (_inputBox != null)
        {
            _inputBox.PreviewKeyDown += InputBox_PreviewKeyDown;
            _inputBox.PreviewTextInput += InputBox_PreviewTextInput;
            _inputBox.TextChanged += InputBox_TextChanged;
            // Collage multi-séparateurs (v58, W8) : intercepté avant
            // que le TextBox mono-ligne ne détruise les retours de
            // ligne et les tabulations du texte collé.
            DataObject.AddPastingHandler(_inputBox, InputBox_Pasting);
        }

        // Si Tags a été remplie en XAML avant que le template existe,
        // la collection n'était pas encore abonnée au visuel : on
        // (ré)abonne ici. OnTagsChangedInternal s'est déjà occupé du
        // cas normal, mais un Tags posé en XAML pendant le parsing
        // arrive avant OnApplyTemplate — l'abonnement, lui, a eu lieu
        // dans le callback, donc rien à refaire ici sauf reconstruire.
        // Pastille badge (contrat Badge, comme le Néon) : créée une
        // seule fois, ajoutée en dernier sur la grille racine (donc
        // au-dessus du champ, et pas rognée par la bordure). Si le
        // template est réappliqué, on la rattache à la nouvelle
        // grille au lieu d'en créer une deuxième.
        if (_badge == null)
            _badge = BadgeHelper.CreateBadge();
        if (_rootGrid != null && _badge.Parent != _rootGrid)
        {
            (_badge.Parent as Panel)?.Children.Remove(_badge);
            _rootGrid.Children.Add(_badge);
        }
        RefreshBadge();

        RebuildTags();
        RefreshNeon();
        RefreshWatermark();
    }

    // Tab (ou clic) sur le contrôle : le focus va au champ interne,
    // pour taper tout de suite sans deuxième clic.
    /// <summary>OnGotKeyboardFocus(KeyboardFocusChangedEventArgs).</summary>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (_inputBox != null && !_inputBox.IsKeyboardFocused)
            _inputBox.Focus();
    }

    // Clic (tunnel) n'importe où sur le champ : le focus va au
    // champ de saisie interne, pour taper tout de suite.
    private void RootGrid_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_inputBox != null && !_inputBox.IsKeyboardFocused)
            _inputBox.Focus();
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

    // Pastille badge : le rendu est factorisé dans BadgeHelper
    // (Common.cs) — ce contrôle ne dessine rien lui-même, il
    // transmet juste ses 4 propriétés. Null-guarded (RA6.1) : les
    // callbacks des DPs peuvent arriver avant OnApplyTemplate.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template

    // Template du X d'une pastille : ressource XAML
    // TagRemoveButtonTemplate du dictionnaire TagBoxCustom.xaml
    // (bordure transparente + contenu « × »), partagée par tous
    // les boutons X. Résolue une fois par instance via
    // TryFindResource (la ressource vit dans le dictionnaire du
    // contrôle, fusionné par Generic.xaml). Repli : si un style
    // consommateur remplace le dictionnaire sans fournir la
    // ressource, le même template est construit en code — jamais
    // de crash, rendu identique.
    private Controls.ControlTemplate? _removeButtonTemplate;

    private Controls.ControlTemplate RemoveButtonTemplate()
    {
        if (_removeButtonTemplate != null) return _removeButtonTemplate;

        if (TryFindResource("TagRemoveButtonTemplate") is Controls.ControlTemplate ressource)
        {
            _removeButtonTemplate = ressource;
            return ressource;
        }

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "removeButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
        border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(1000));

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content")
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        border.AppendChild(presenter);
        Controls.ControlTemplate template = new(typeof(Controls.Button));
        template.VisualTree = border;

        _removeButtonTemplate = template;
        return template;
    }

    #endregion

    #region Pastilles : construction

    // Premier pinceau non nul (RA5.1) : TagBackground, sinon gris
    // clair ; TagForeground, sinon Foreground, sinon noir.
    // Le convertisseur est sans état, une seule instance suffit.
    private static readonly FirstNonNullBrushConverter FirstNonNullConverter = new();

    private static Brush ResolveBrush(params object?[] values)
    {
        object result = FirstNonNullConverter.Convert(
            values!, typeof(Brush), null!, CultureInfo.InvariantCulture);
        if (result is Brush brush) return brush;
        return Media.Brushes.Gray; // ne doit pas arriver (chaque chaîne finit par un pinceau)
    }

    private Brush EffectiveTagBackground() =>
        ResolveBrush(TagBackground, Media.Brushes.LightGray);

    private Brush EffectiveTagForeground() =>
        ResolveBrush(TagForeground, Foreground, Media.Brushes.Black);

    // Reconstruit les pastilles à partir de Tags. Appelée au
    // OnApplyTemplate et à chaque changement de Tags ou de
    // TagBackground / TagForeground / TagCornerRadius / TagSpacing.
    // Le champ de saisie interne est remis à la fin, après les
    // pastilles, pour que le texte tapé suive le dernier tag.
    private void RebuildTags()
    {
        // Ajout en lot en cours (v58) : on note qu'un rebuild est
        // dû et on laisse AddTagsFromText / le collage le faire
        // une seule fois à la fin du lot.
        if (_suspensionsRebuild > 0)
        {
            _rebuildEnAttente = true;
            return;
        }
        // Template pas encore appliqué (Tags posée en XAML pendant le
        // parsing, RA6.1 / RA6.4) : rien à dessiner pour l'instant,
        // RebuildTags au OnApplyTemplate s'en occupera.
        if (_tagsPanel == null) return;

        // Nouvelles pastilles = nouvelle occupation de ligne : le
        // gel anti-oscillation de la largeur repart à zéro.
        _gelPanneau = -1;
        _tagsPanel.Children.Clear();

        Brush fond = EffectiveTagBackground();
        Brush texte = EffectiveTagForeground();
        double espacement = AssainirEspacement(TagSpacing);

        if (Tags != null)
        {
            // Plafond de rendu (v59, lot 2C) : au plus
            // PlafondTotalTags pastilles sont construites.
            // TryAddTag refuse déjà au-delà, mais une collection
            // remplie par Binding ou Tags.Add direct peut dépasser :
            // les tags excédentaires restent dans Tags (données
            // intactes, événements inchangés) sans être dessinés —
            // construire 50 000 pastilles gèlerait le layout.
            int aDessiner = Math.Min(Tags.Count, PlafondTotalTags);
            for (int i = 0; i < aDessiner; i++)
            {
                _tagsPanel.Children.Add(BuildTagPill(Tags[i], fond, texte, espacement));
            }
        }

        if (_inputBox != null)
            _tagsPanel.Children.Add(_inputBox);

        // Le champ prend la place qui reste sur sa ligne (voir
        // RefreshInputWidth) : les pastilles viennent d'être
        // reconstruites, leurs tailles ne sont valables qu'après
        // le layout — on planifie après celui-ci.
        PlanifierRefreshInputWidth();
    }

    // Une pastille = une bordure (fond + coins) avec un texte et un
    // petit bouton X à droite. Le X est un vrai Button (clavier :
    // Tab + Espace marche aussi), pas juste un TextBlock cliquable.
    private Border BuildTagPill(string tag, Brush fond, Brush texte, double espacement)
    {
        Border pill = new()
        {
            Background = fond,
            CornerRadius = TagCornerRadius,
            Padding = new Thickness(8, 2, 4, 2),
            Margin = new Thickness(0, 2, espacement, 2),
            VerticalAlignment = VerticalAlignment.Center
        };

        StackPanel ligne = new()
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        Controls.TextBlock libelle = new()
        {
            // Texte plafonné (v59, lot 2C, voir TextePastille) : un
            // tag géant ajouté en direct ne doit pas geler la
            // mesure de la pastille. Le bouton X garde le vrai tag.
            Text = TextePastille(tag),
            Foreground = texte,
            VerticalAlignment = VerticalAlignment.Center
        };
        // FontSize par héritage (la pastille vit dans l'arbre du
        // TagBox) : un Binding par pastille retenait les pastilles
        // jetées dans le moteur de binding (fuite mémoire VAL-14).
        ligne.Children.Add(libelle);

        Controls.TextBlock croix = new()
        {
            Text = "×",
            Foreground = texte,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = WPF.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Controls.Button boutonX = new()
        {
            Width = 18,
            Height = 18,
            Margin = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Focusable = false,
            Cursor = Cursors.Hand,
            Tag = tag,
            ToolTip = "Enlever « " + TextePastille(tag) + " »",
            Template = RemoveButtonTemplate(),
            Content = croix
        };
        boutonX.Click += RemoveButton_Click;
        ligne.Children.Add(boutonX);

        pill.Child = ligne;
        return pill;
    }

    private void RemoveButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Controls.Button bouton && bouton.Tag is string tag)
        {
            RemoveTag(tag);
            // Le focus revient au champ de saisie, pour enchaîner
            // avec un autre tag sans re-cliquer.
            _inputBox?.Focus();
        }
    }

    #endregion

    #region Champ de saisie : clavier + watermark

    // Entrée ou virgule : le texte devient un (ou plusieurs) tag(s).
    // Géré en PreviewKeyDown (RA4.3) : on devance le TextBox interne
    // avant qu'il insère la virgule ou le retour — sinon le caractère
    // apparaîtrait dans le champ. Le champ se vide seulement si au
    // moins un tag a été ajouté (sinon le texte reste, pour corriger
    // un doublon ou attendre de la place sous MaxTags).
    // Backspace sur champ vide : enlève le dernier tag (le TextBox
    // de base ne fait rien sur un champ vide, donc pas de double
    // action — mais on reste en Preview pour être sûr de passer avant).
    private void InputBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_inputBox == null) return;

        if (e.Key == Key.Return || e.Key == Key.OemComma)
        {
            int ajoutes = AddTagsFromText(_inputBox.Text);
            if (ajoutes > 0)
                _inputBox.Text = string.Empty;
            e.Handled = true;
        }
        else if (e.Key == Key.Back
            && string.IsNullOrEmpty(_inputBox.Text)
            && Tags != null && Tags.Count > 0)
        {
            RemoveTag(Tags[Tags.Count - 1]);
            e.Handled = true;
        }
    }

    // Point-virgule tapé (v58, W8) : valide le tag en cours,
    // comme la virgule. Branché sur le caractère réellement tapé
    // (PreviewTextInput), pas sur la touche physique : sur un
    // clavier AZERTY, la touche OemSemicolon produit « m » et le
    // point-virgule vient d'une autre touche — devancer par le
    // caractère marche sur toutes les dispositions.
    private void InputBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (_inputBox == null) return;
        if (e.Text != ";") return;
        int ajoutes = AddTagsFromText(_inputBox.Text);
        if (ajoutes > 0)
            _inputBox.Text = string.Empty;
        e.Handled = true;
    }

    // Le texte a changé (tapé, collé, effacé) : le watermark
    // apparaît / disparaît.
    private void InputBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
    {
        RefreshWatermark();
    }

    // Collage (v58, W8 ; borné v59, lots 2C et 3B) : si le texte qui résulterait du collage
    // contient un séparateur (virgule, point-virgule, tabulation,
    // retour de ligne — le cas Excel), on le convertit tout de
    // suite en tags au lieu de le laisser entrer tel quel : un
    // TextBox mono-ligne détruirait les retours et les
    // tabulations, et les morceaux fusionneraient. Les morceaux
    // refusés (doublons, MaxTags) restent dans le champ, joints
    // par « , », pour être corrigés — même philosophie que le
    // texte qui reste quand Entrée refuse un tag. Sans
    // séparateur, le collage ordinaire suit son cours.
    // CHANGEMENT DE COMPORTEMENT (v58) : coller « a, b » crée
    // les tags immédiatement (avant : le texte entrait dans le
    // champ et Entrée le découpait).
    private void InputBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (_inputBox == null) return;
        if (!e.SourceDataObject.GetDataPresent(DataFormats.UnicodeText)) return;
        string colle = e.SourceDataObject.GetData(DataFormats.UnicodeText) as string ?? string.Empty;
        string actuel = _inputBox.Text ?? string.Empty;
        int debut = Math.Clamp(_inputBox.SelectionStart, 0, actuel.Length);
        int longueurSelection = Math.Clamp(_inputBox.SelectionLength, 0, actuel.Length - debut);
        // Bornage avant allocation (v59, lot 3B) : le candidat
        // (actuel[0..debut) + colle + actuel[debut+longueurSelection..])
        // n'est jamais matérialisé — séparateur cherché segment par
        // segment, morceaux bornés par MorceauxCollage. Sémantique
        // du lot 2C inchangée (1000 ajouts / 10000 morceaux /
        // 5000 total / 1024 caractères / refusés bornés).
        if (!ContientSeparateurCollage(actuel, colle, debut, longueurSelection)) return;

        var refuses = new List<string>();
        _suspensionsRebuild++;
        try
        {
            // Plafonds du lot (v59, lot 2C ; bornage avant
            // allocation au lot 3B) : au plus PlafondAjoutsParLot
            // ajouts, PlafondMorceauxParLot morceaux examinés, et
            // les refusés remis dans le champ sont bornés eux aussi
            // (1000 morceaux, PlafondCaracteresRefuses caractères au
            // total) — au-delà, le reste du collage est ignoré plutôt
            // que de remplir le champ d'un texte géant ou de
            // construire des milliers de pastilles. Un morceau de
            // plus de LongueurMaxTag caractères serait refusé par
            // TryAddTag de toute façon : il n'est matérialisé que
            // s'il peut entrer dans les refusés bornés (Texte est
            // null au-delà de PlafondCaracteresRefuses, et le garde
            // ci-dessous casse avant de l'ajouter).
            int ajoutes = 0;
            int caracteresRefuses = 0;
            foreach ((string? texteMorceau, int longueurRognee) in MorceauxCollage(actuel, colle, debut, longueurSelection, PlafondMorceauxParLot))
            {
                if (ajoutes >= PlafondAjoutsParLot || refuses.Count >= PlafondAjoutsParLot) break;
                if (longueurRognee == 0) continue;
                if (longueurRognee <= LongueurMaxTag && TryAddTag(texteMorceau))
                {
                    ajoutes++;
                }
                else
                {
                    if (caracteresRefuses + longueurRognee > PlafondCaracteresRefuses) break;
                    refuses.Add(texteMorceau!);
                    caracteresRefuses += longueurRognee;
                }
            }
        }
        finally
        {
            _suspensionsRebuild--;
            if (_suspensionsRebuild == 0 && _rebuildEnAttente)
            {
                _rebuildEnAttente = false;
                RebuildTags();
            }
        }
        e.CancelCommand();
        _inputBox.Text = string.Join(", ", refuses);
        _inputBox.CaretIndex = _inputBox.Text.Length;
        RefreshWatermark();
    }

    // Watermark visible seulement quand il n'y a aucun tag ET que le
    // champ est vide. Géré en code (pas de trigger XAML possible sur
    // Tags.Count).
    private void RefreshWatermark()
    {
        if (_watermark == null) return;
        bool vide = (Tags == null || Tags.Count == 0)
            && (_inputBox == null || string.IsNullOrEmpty(_inputBox.Text));
        _watermark.Visibility = vide ? Visibility.Visible : Visibility.Collapsed;
    }

    // Le panneau a changé de largeur (fenêtre redimensionnée,
    // colonne élargie, scrollbar verticale apparue...) : le
    // champ reprend la place qui reste sur sa ligne. Deux gardes
    // anti-oscillation (v58, rapport v57 : le champ oscillait
    // entre large et court dans l'aperçu du générateur, puis
    // l'application ne répondait plus) :
    // 1. Seul un changement de LARGEUR compte : un changement de
    //    hauteur seul (enroulement des pastilles) ne change pas
    //    la place restante — réagir à la hauteur refermait la
    //    boucle largeur -> enroulement -> hauteur -> largeur.
    // 2. Le recalcul est différé après le layout (planification
    //    coalescée), jamais synchrone pendant le passage de
    //    layout qui vient de changer la taille : poser Width
    //    pendant SizeChanged relançait mesure et arrangement en
    //    chaîne, jusqu'à saturer le Dispatcher.
    private void TagsPanel_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!e.WidthChanged) return;
        PlanifierRefreshInputWidth();
    }

    private bool _refreshInputWidthPlanifie;

    // Planifie RefreshInputWidth après le layout (priorité
    // Loaded) : juste après RebuildTags, les pastilles n'ont pas
    // encore de DesiredSize valable. Une seule planification à
    // la fois : les appels répétés (ajout de plusieurs tags) ne
    // remplissent pas la file.
    private void PlanifierRefreshInputWidth()
    {
        if (_refreshInputWidthPlanifie) return;
        _refreshInputWidthPlanifie = true;
        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() =>
            {
                _refreshInputWidthPlanifie = false;
                RefreshInputWidth();
            }));
    }

    // Le champ de saisie prend la place qui reste sur sa ligne :
    // quand il n'y a aucun tag, il prend toute la largeur du champ
    // (au lieu d'une île de 80 px à gauche) ; avec des pastilles,
    // il prend ce qui reste après la dernière. Sans ça, cliquer
    // au milieu d'un champ vide ne mettait pas le focus dans le
    // champ : le clic tombait sur le ScrollViewer et seul le
    // gestionnaire de la grille pouvait le redonner (voir
    // RootGrid_PreviewMouseLeftButtonDown).
    // Largeur cible du champ de saisie (v58, fonction pure
    // testée en console) : la place qui reste sur la dernière
    // ligne, moins 1 px de jeu. Le jeu est la clé de la
    // stabilité : l'ajustement exact (largeur = reste) se
    // faisait refuser par l'arrondi de layout (la somme des
    // DesiredSize arrondies dépassait le panneau d'une fraction
    // de pixel), le champ passait à la ligne, la hauteur
    // changeait, la scrollbar verticale apparaissait ou
    // disparaissait, la largeur du panneau bougeait de sa
    // largeur, et le calcul repartait dans l'autre sens —
    // oscillation large/court sans point fixe. Avec 1 px de
    // jeu, la cible tient sur sa ligne dans les deux états de
    // la scrollbar et le calcul converge. Pas assez de place
    // (reste < 80) : le champ prend sa propre ligne, pleine
    // largeur moins le même jeu. Retourne -1 quand la largeur
    // du panneau est inutilisable (0, NaN, infinie) : aucun
    // changement.
    internal static double CalculerLargeurSaisie(double largeurPanneau, double ligneOccupee)
    {
        if (double.IsNaN(largeurPanneau) || double.IsInfinity(largeurPanneau) || largeurPanneau <= 0)
            return -1;
        double ligne = double.IsNaN(ligneOccupee) || ligneOccupee < 0 ? 0 : ligneOccupee;
        double reste = largeurPanneau - ligne;
        return reste >= 80
            ? Math.Max(80, reste - 1)
            : Math.Max(80, largeurPanneau - 1);
    }

    // Gel anti-oscillation (v58, filet) : si, à largeur de
    // panneau égale, la cible alterne A/B/A (deux mesures qui se
    // renvoient la balle, ex. : scrollbar qui clignote), on fige
    // la plus petite des deux — celle qui tient sur la ligne —
    // jusqu'à ce que le panneau change vraiment de largeur ou
    // que les pastilles soient reconstruites. Le Dispatcher ne
    // peut plus être saturé par une boucle de layout.
    private double _dernierPanneau = -1;
    private double _derniereCible = -1;
    private double _avantDerniereCible = -1;
    private double _gelPanneau = -1;
    private double _gelCible = -1;

    private void RefreshInputWidth()
    {
        if (_tagsPanel == null || _inputBox == null) return;
        double largeurPanneau = _tagsPanel.ActualWidth;
        if (largeurPanneau <= 0) return;

        // On rejoue l'enroulement du WrapPanel sur les pastilles
        // (largeur + marges) pour savoir ce qui est pris sur la
        // dernière ligne — le champ est toujours le dernier enfant.
        double ligne = 0;
        foreach (UIElement enfant in _tagsPanel.Children)
        {
            if (enfant == _inputBox) break;
            double largeurEnfant = enfant.DesiredSize.Width;
            if (double.IsNaN(largeurEnfant)) largeurEnfant = 0;
            if (enfant is FrameworkElement cadre)
                largeurEnfant += AssainirEspacement(cadre.Margin.Left) + AssainirEspacement(cadre.Margin.Right);
            if (ligne > 0 && ligne + largeurEnfant > largeurPanneau)
                ligne = 0; // retour à la ligne
            ligne += largeurEnfant;
        }

        double cible = CalculerLargeurSaisie(largeurPanneau, ligne);
        if (cible < 0) return;

        if (_gelPanneau >= 0 && Math.Abs(largeurPanneau - _gelPanneau) > 0.5)
            _gelPanneau = -1;
        if (_gelPanneau >= 0)
        {
            cible = Math.Min(cible, _gelCible);
        }
        else if (Math.Abs(largeurPanneau - _dernierPanneau) <= 0.5
            && _avantDerniereCible >= 0
            && Math.Abs(cible - _avantDerniereCible) <= 0.5
            && Math.Abs(cible - _derniereCible) > 0.5)
        {
            _gelPanneau = largeurPanneau;
            _gelCible = Math.Min(cible, _derniereCible);
            cible = _gelCible;
        }
        _avantDerniereCible = _derniereCible;
        _derniereCible = cible;
        _dernierPanneau = largeurPanneau;

        if (double.IsNaN(_inputBox.Width)
            || Math.Abs(_inputBox.Width - cible) > 0.5)
        {
            _inputBox.Width = cible;
        }
    }

    #endregion
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="TagBoxCustom"/> :
/// motif Value sur les tags joints par « , ». SetValue remplace
/// les tags par ceux de la valeur (séparateurs « , » et « ; »),
/// en passant par TryAddTag : les règles du contrôle (doublons,
/// MaxTags) s'appliquent comme à la frappe.
/// </summary>
public class TagBoxCustomAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
{
    /// <summary>Crée le peer pour le TagBox donné.</summary>
    public TagBoxCustomAutomationPeer(TagBoxCustom owner) : base(owner) { }

    private TagBoxCustom Controle => (TagBoxCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TagBoxCustom);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Value ? this : base.GetPattern(patternInterface);

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetNameCore de base passe par
    // LabeledBy (GetName du peer étiquette) et GetPlainText
    // (Content.ToString d'un ContentControl), le
    // GetHelpTextCore de base par le ToolTip FrameworkElement
    // et son GetPlainText. Repli gardé : les valeurs posées
    // par AutomationProperties, lues directement.
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => new List<AutomationPeer>();

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled;

    /// <inheritdoc/>
    public string Value => Controle.TexteValeurUIA();

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        if (Controle.Tags == null) Controle.Tags = new ObservableCollection<string>();
        else Controle.Tags.Clear();
        foreach (string morceau in (value ?? string.Empty).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string tag = morceau.Trim();
            if (tag.Length > 0) Controle.TryAddTag(tag);
        }
    }
}
