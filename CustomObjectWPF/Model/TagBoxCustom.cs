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
        if (genericHandler is TagEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>TagEventHandler.</summary>
public delegate void TagEventHandler(object sender, TagEventArgs e);

/// <summary>
/// Arguments de l'événement TagsChanged : ce qui a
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
        if (genericHandler is TagsChangedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>TagsChangedEventHandler.</summary>
public delegate void TagsChangedEventHandler(object sender, TagsChangedEventArgs e);

/// <summary>
/// Champ de tags (pastilles) : on tape un mot, Entrée ou virgule, et
/// le mot devient une pastille avec un X pour l'enlever. Backspace
/// sur le champ vide enlève le dernier tag.
/// Navigation clavier des pastilles (v59, D18 — roving
/// tabindex) : les pastilles sont focalisables ; une seule est
/// un arrêt Tab à la fois (la dernière focalisée, sinon la
/// première). Depuis le champ, flèche gauche avec le curseur
/// en début de champ (ou champ vide) focalise la dernière
/// pastille ; flèches gauche/droite déplacent le focus entre
/// pastilles, flèche droite depuis la dernière revient au
/// champ (curseur en début) ; Suppr/Backspace sur une
/// pastille focalisée retire son tag et focalise la voisine
/// (suivante, sinon précédente, sinon le champ) ; Entrée, F2,
/// Échap ou une frappe imprimable reviennent au champ (la
/// frappe tape son caractère). En RightToLeft, gauche et
/// droite sont inversées. Le X reste cliquable à la souris
/// et invocable en UIA ; le focus par défaut reste le champ. Le champ se vide après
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
/// Le clavier (Entrée, Backspace sur champ vide) est géré
/// en PreviewKeyDown sur ce champ interne (RA4.3) : on devance la
/// base avant qu'elle insère le retour, sinon le
/// caractère apparaîtrait dans le champ. La virgule et le
/// point-virgule sont gérés en PreviewTextInput, sur le
/// caractère tapé (toutes dispositions de clavier, audit v59),
/// et aucun des deux chemins n'intercepte une composition IME
/// en cours.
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
/// La scrollbar verticale du champ se customise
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
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class TagBoxCustom : Control
{
    // Le template vit en XAML (Model/TagBoxCustom.xaml, fusionné
    // par Themes/Generic.xaml). DefaultStyleKey pointe sur
    // TagBoxCustom pour que WPF trouve le style par défaut dans
    // le dictionnaire générique de la librairie.
    static TagBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TagBoxCustom),
            new FrameworkPropertyMetadata(typeof(TagBoxCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(TagBoxCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(TagBoxCustom));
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
    /// Rendu borné : au plus 5000 pastilles sont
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
    /// texte d'aide. Plafond de sécurité : la valeur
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

    // Plafond du texte d'aide : 256 caractères. Un watermark
    // géant venu de données (Binding, JSON) serait mesuré par le
    // TextBlock à chaque layout du champ vide ; la troncature
    // garde le début du texte. Même plafond que les formats et
    // les affixes du NumericUpDown.
    internal const int LongueurMaxWatermark = 256;

    // Plafonne le texte d'aide (fonction pure, testée en
    // console) : null reste null, un texte de 256 caractères ou
    // moins est inchangé ; au-delà, coupe sans casser une
    // paire de substitution (audit v59).
    internal static string? PlafonnerWatermark(string? texte) =>
        texte == null || texte.Length <= LongueurMaxWatermark
            ? texte
            : texte.Substring(0, char.IsHighSurrogate(texte[LongueurMaxWatermark - 1])
                ? LongueurMaxWatermark - 1
                : LongueurMaxWatermark);

    // null -> "" (audit v59) : Watermark est typée string
    // (défaut ""), une pose null ne doit pas rendre la
    // propriété null (l'appelant qui lit Watermark.Length
    // planterait) — même coercition que SelectedFilePath.
    private static object CoerceWatermark(DependencyObject d, object baseValue) =>
        PlafonnerWatermark(baseValue as string) ?? string.Empty;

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
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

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
            new PropertyMetadata(null, OnTagVisualChanged, FreezableHelper.CoercerPour(() => TagBackgroundProperty)));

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
            new PropertyMetadata(null, OnTagVisualChanged, FreezableHelper.CoercerPour(() => TagForegroundProperty)));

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
    // ne suffit pas : Math.Max(0, NaN) vaut NaN. Plafond 10000
    // (audit v59) : un espacement ou un rayon fini énorme
    // (1e9) ne change plus rien visuellement mais donne des
    // DesiredSize démesurés au WrapPanel ; 10000 laisse
    // largement passer les pastilles « pilule » (rayon 1000).
    internal static double AssainirEspacement(double valeur)
    {
        return double.IsNaN(valeur) || double.IsInfinity(valeur) || valeur < 0 ? 0.0 : Math.Min(valeur, 10000);
    }

    // Coins sains : chaque composante NaN, infinie ou négative
    // devient 0 (un CornerRadius NaN donne une géométrie NaN à
    // la bordure).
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
    /// Plafond de sécurité : la limite effective de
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
        if (d is TagBoxCustom control) control.RefreshTagVisuals();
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

    // Validation (nouveau v61) : verdict de l'app + message,
    // mécanisme partagé ValidationHelper (Common.cs), miroir
    // du Badge. ValidationState null = éteint (aucun espace) ;
    // état non null = espace du message alloué immédiatement,
    // hauteur constante ensuite (aucun saut de layout).
    /// <summary>
    /// Verdict de validation posé par l'application : Normal,
    /// Error ou Success. null (défaut) = validation éteinte :
    /// aucun espace réservé, aucune bordure spéciale. Dès
    /// qu'un état non null est posé, l'espace du message est
    /// alloué immédiatement et ne change plus de hauteur
    /// entre Normal, Error et Success. La librairie ne
    /// produit jamais ce verdict : les règles (« champ
    /// requis », « pas de négatifs ») restent à l'app ; elle
    /// combine seulement ce verdict avec ses règles internes
    /// opt-in existantes dans EffectiveValidationState.
    /// </summary>
    public static readonly DependencyProperty ValidationStateProperty =
        DependencyProperty.Register(
            nameof(ValidationState),
            typeof(ValidationState?),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, ValidationHelper.CoercerEtat));

    /// <summary>
    /// Message affiché dans la rangée réservée quand l'état
    /// effectif est Error ou Success. null ou vide (défaut) =
    /// bordure seule (sauf message interne du masque/regex en
    /// Error). Un message plus long que ValidationMessageLines
    /// lignes est tronqué « … » : la hauteur ne grandit
    /// jamais. L'affichage est borné à 1 000 caractères
    /// (la propriété, elle, n'est jamais modifiée).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageProperty =
        DependencyProperty.Register(
            nameof(ValidationMessage),
            typeof(string),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged));

    /// <summary>
    /// État réellement rendu : verdict de l'app combiné aux
    /// règles internes existantes (Error interne gagne sur
    /// Success de l'app ; un Succès ne vient jamais d'une
    /// règle interne seule). null = validation éteinte.
    /// Lecture seule : l'app le lit (ex. bouton « Envoyer »
    /// actif seulement si aucun champ n'est en Error).
    /// </summary>
    private static readonly DependencyPropertyKey EffectiveValidationStatePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(EffectiveValidationState),
            typeof(ValidationState?),
            typeof(TagBoxCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance EffectiveValidationState.</summary>
    public static readonly DependencyProperty EffectiveValidationStateProperty =
        EffectiveValidationStatePropertyKey.DependencyProperty;

    /// <summary>
    /// Position du message par rapport au champ : Below
    /// (défaut, sous le champ) ou Above (au-dessus). La
    /// hauteur réservée est la même dans les deux cas.
    /// </summary>
    public static readonly DependencyProperty ValidationMessagePositionProperty =
        DependencyProperty.Register(
            nameof(ValidationMessagePosition),
            typeof(ValidationMessagePosition),
            typeof(TagBoxCustom),
            new PropertyMetadata(ValidationMessagePosition.Below, OnValidationPropertyChanged, ValidationHelper.CoercerPosition));

    /// <summary>
    /// Hauteur réservée du message, en lignes de la police du
    /// champ. Défaut 1, borné [1, 5] : au-delà, le message
    /// est tronqué « … », jamais de croissance.
    /// </summary>
    public static readonly DependencyProperty ValidationMessageLinesProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageLines),
            typeof(int),
            typeof(TagBoxCustom),
            new PropertyMetadata(1, OnValidationPropertyChanged, ValidationHelper.CoercerLignes));

    /// <summary>
    /// Couleur d'erreur (bordure + message). null (défaut) =
    /// rouge classique gelé #FFE53935. Aucun câblage
    /// automatique au thème : pour suivre le thème, lier
    /// soi-même {DynamicResource ThemeError}.
    /// </summary>
    public static readonly DependencyProperty ValidationErrorBrushProperty =
        DependencyProperty.Register(
            nameof(ValidationErrorBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationErrorBrushProperty)));

    /// <summary>
    /// Couleur de succès (bordure + message). null (défaut) =
    /// vert classique gelé #FF43A047. Pour suivre le thème,
    /// lier soi-même {DynamicResource ThemeSuccess}.
    /// </summary>
    public static readonly DependencyProperty ValidationSuccessBrushProperty =
        DependencyProperty.Register(
            nameof(ValidationSuccessBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationMessageForegroundProperty)));

    /// <summary>
    /// Affiche le glyphe d'état (« ⚠ » en Error, « ✓ » en
    /// Success) devant le message. Vrai par défaut : la
    /// couleur seule ne doit pas porter l'information.
    /// </summary>
    public static readonly DependencyProperty ShowValidationIconProperty =
        DependencyProperty.Register(
            nameof(ShowValidationIcon),
            typeof(bool),
            typeof(TagBoxCustom),
            new PropertyMetadata(true, OnValidationPropertyChanged));

    /// <summary>
    /// Affiche ValidationMessage aussi en état Normal. Faux
    /// par défaut (rapport Samuel v0.1.87) : en Normal, aucun
    /// message ne s'affiche — la rangée reste réservée
    /// (Hidden, aucun saut de layout entre Normal, Error et
    /// Success), seul le texte est masqué. Vrai = l'app qui
    /// veut un message en Normal l'affiche, sans glyphe.
    /// </summary>
    public static readonly DependencyProperty ShowNormalValidationMessageProperty =
        DependencyProperty.Register(
            nameof(ShowNormalValidationMessage),
            typeof(bool),
            typeof(TagBoxCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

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
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) =
    /// blanc (résolu par BadgeHelper).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(TagBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeChanged, CoerceBadgeBorderThickness));


    // Épaisseur de bordure de pastille saine : chaque côté passe
    // par AssainirEspacement (non fini ou négatif -> 0, plafond
    // 10000) — BadgeHelper bornait déjà les négatifs, mais une
    // épaisseur infinie traversait jusqu'à la mesure.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
    {
        Thickness epaisseur = (Thickness)baseValue;
        return new Thickness(
            AssainirEspacement(epaisseur.Left), AssainirEspacement(epaisseur.Top),
            AssainirEspacement(epaisseur.Right), AssainirEspacement(epaisseur.Bottom));
    }

    private static void OnBadgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TagBoxCustom control)
        {
            control.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(control, e.OldValue as string, e.NewValue as string);
        }
    }

    // ---- Scrollbar du champ : les 12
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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush, null, FreezableHelper.CoercerPour(() => ScrollBarThumbBrushProperty)));

    /// <summary>
    /// Couleur de la piste de la scrollbar du champ de tags. Défaut : gris très clair
    /// #FFF0F0F0 (voir ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush, null, FreezableHelper.CoercerPour(() => ScrollBarTrackBrushProperty)));

    /// <summary>
    /// Couleur de la pastille de la scrollbar du champ de tags au survol. Défaut :
    /// gris moyen #FFA8A8A8 (voir ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush, null, FreezableHelper.CoercerPour(() => ScrollBarHoverBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush, null, FreezableHelper.CoercerPour(() => ScrollBarPressedBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth, null, CoerceScrollBarWidth));

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar du champ de tags. Défaut : 6
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(TagBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCoins));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity, null, CoerceScrollBarOpacity));

    // Coercitions de taille/opacité (re-vérification cycle de
    // vie/hostiles 2026-12-06, harmonisation RA5.8 avec
    // ScrollViewerCustom/AutoCompleteBoxCustom/SearchBoxCustom) :
    // sans elles, NaN/infini/extrêmes restaient en valeur
    // effective et ne retombaient que par la coercition du
    // ScrollViewer interne du template.
    private static object CoerceScrollBarWidth(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return Compat.EstFini(v) ? Compat.Borner(v, 0.0, 200.0) : ScrollViewerCustom.DefaultScrollBarWidth;
    }

    private static object CoerceScrollBarOpacity(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsNaN(v) ? ScrollViewerCustom.DefaultScrollBarOpacity : Compat.Borner(v, 0.0, 1.0);
    }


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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCoins));

    /// <summary>
    /// Fond des flèches de la scrollbar du champ de tags (quand
    /// ShowArrowButtons est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(TagBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowHoverBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowForegroundProperty)));

    /// <summary>
    /// L'arbitrage molette maison de la zone des pastilles
    /// est-il actif ? Vrai par défaut (comportement actuel,
    /// nouveau v59) : transmise au ScrollViewerCustom interne
    /// (PART_TagsScroll, comme les 12 propriétés ScrollBar*), la
    /// molette défile les pastilles en tunnel (lignes par cran,
    /// Shift+molette horizontal, relais à la page aux bouts).
    /// Faux : notre interception tunnel ne fait rien et le
    /// comportement natif de base s'applique — la zone défile en
    /// bulle comme un ScrollViewer WPF plain (molette verticale
    /// seulement, événement consommé aux bouts). L'opt-out vise
    /// notre arbitrage tunnel, pas le défilement natif des
    /// pastilles.
    /// </summary>
    public static readonly DependencyProperty WheelScrollEnabledProperty =
        DependencyProperty.Register(
            nameof(WheelScrollEnabled),
            typeof(bool),
            typeof(TagBoxCustom),
            new PropertyMetadata(true));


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
    /// donne la liste complète des tags enlevés.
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
    /// fois par changement : ajout, retrait,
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

    /// <summary>
    /// La liste des tags. Muter la collection directement
    /// (Tags.Add / Tags.Remove / Tags.Clear en code) garde le
    /// contrat natif : thread d'interface (le handler de
    /// collection renvoie quand même la synchronisation des
    /// pastilles sur le thread d'interface, mais la collection
    /// elle-même n'est pas protégée contre les mutations
    /// concurrentes). Les points d'entrée sûrs depuis un
    /// thread d'arrière-plan sont TryAddTag, AddTagsFromText
    /// et RemoveTag (renvoi synchrone, TPL-10).
    /// </summary>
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

    /// <summary>Verdict de validation de l'app (null = éteint).</summary>
    [Category("Validation")]
    [Description("Verdict de validation posé par l'application : Normal, Error ou Success. null = validation éteinte, aucun espace réservé.")]
    public ValidationState? ValidationState
    {
        get => (ValidationState?)GetValue(ValidationStateProperty);
        set => SetValue(ValidationStateProperty, value);
    }

    /// <summary>Message affiché quand l'état effectif est Error ou Success.</summary>
    [Category("Validation")]
    [Description("Message affiché dans la rangée réservée quand l'état effectif est Error ou Success. null = bordure seule.")]
    public string? ValidationMessage
    {
        get => (string?)GetValue(ValidationMessageProperty);
        set => SetValue(ValidationMessageProperty, value);
    }

    /// <summary>État effectif rendu (app + règles internes). Lecture seule.</summary>
    [Category("Validation")]
    [Description("État réellement rendu : verdict de l'app combiné aux règles internes. Lecture seule.")]
    public ValidationState? EffectiveValidationState
        => (ValidationState?)GetValue(EffectiveValidationStateProperty);

    /// <summary>Position du message (Below par défaut, ou Above).</summary>
    [Category("Validation")]
    [Description("Position du message par rapport au champ : Below (défaut) ou Above.")]
    public ValidationMessagePosition ValidationMessagePosition
    {
        get => (ValidationMessagePosition)GetValue(ValidationMessagePositionProperty);
        set => SetValue(ValidationMessagePositionProperty, value);
    }

    /// <summary>Hauteur réservée du message, en lignes (1 par défaut, borné [1, 5]).</summary>
    [Category("Validation")]
    [Description("Hauteur réservée du message, en lignes de la police du champ. Borné [1, 5], troncature au-delà.")]
    public int ValidationMessageLines
    {
        get => (int)GetValue(ValidationMessageLinesProperty);
        set => SetValue(ValidationMessageLinesProperty, value);
    }

    /// <summary>Couleur d'erreur (null = rouge classique #FFE53935).</summary>
    [Category("Validation")]
    [Description("Couleur d'erreur (bordure + message). null = rouge classique gelé #FFE53935.")]
    public Brush? ValidationErrorBrush
    {
        get => (Brush?)GetValue(ValidationErrorBrushProperty);
        set => SetValue(ValidationErrorBrushProperty, value);
    }

    /// <summary>Couleur de succès (null = vert classique #FF43A047).</summary>
    [Category("Validation")]
    [Description("Couleur de succès (bordure + message). null = vert classique gelé #FF43A047.")]
    public Brush? ValidationSuccessBrush
    {
        get => (Brush?)GetValue(ValidationSuccessBrushProperty);
        set => SetValue(ValidationSuccessBrushProperty, value);
    }

    /// <summary>Couleur du texte du message (null = pinceau de l'état).</summary>
    [Category("Validation")]
    [Description("Couleur du texte du message. null = le pinceau de l'état effectif.")]
    public Brush? ValidationMessageForeground
    {
        get => (Brush?)GetValue(ValidationMessageForegroundProperty);
        set => SetValue(ValidationMessageForegroundProperty, value);
    }

    /// <summary>Affiche le glyphe « ⚠ »/« ✓ » devant le message (vrai par défaut).</summary>
    [Category("Validation")]
    [Description("Affiche le glyphe d'état devant le message. Vrai par défaut.")]
    public bool ShowValidationIcon
    {
        get => (bool)GetValue(ShowValidationIconProperty);
        set => SetValue(ShowValidationIconProperty, value);
    }

    /// <summary>Affiche ValidationMessage aussi en état Normal (faux par défaut : aucun message en Normal, rangée réservée gardée).</summary>
    [Category("Validation")]
    [Description("Affiche ValidationMessage aussi en état Normal. Faux par défaut : aucun message en Normal, la rangée réservée reste allouée.")]
    public bool ShowNormalValidationMessage
    {
        get => (bool)GetValue(ShowNormalValidationMessageProperty);
        set => SetValue(ShowNormalValidationMessageProperty, value);
    }

    // ---- Scrollbar du champ : transmises au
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

    /// <summary>L'arbitrage molette maison de la zone des pastilles est-il actif ? Vrai par défaut ; faux = défilement natif WPF des pastilles.</summary>
    [Category("Comportement")]
    [Description("L'arbitrage molette maison de la zone des pastilles est-il actif ? Vrai par défaut (nouveau v59) ; faux = défilement natif WPF des pastilles.")]
    public bool WheelScrollEnabled
    {
        get => (bool)GetValue(WheelScrollEnabledProperty);
        set => SetValue(WheelScrollEnabledProperty, value);
    }

    #endregion

    #region Constructeur

    /// <summary>TagBoxCustom().</summary>
    public TagBoxCustom()
    {
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Survol relie au theme par defaut (v0.2.6, remarque
        // Samuel : HoverBackground sans couleur / pas relie au
        // theme sur la majorite des controles). ThemeBorder
        // (Accent pour les bordures), retombee historique sans
        // theme ; valeur posee (XAML/code/Binding, Transparent
        // ou null explicite compris) toujours gagnante.
        _ = new ThemeBrushFallback(this, ScrollBarHoverBrushProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFA8A8A8")));
        _ = new ThemeBrushFallback(this, ScrollBarArrowHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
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

        // Le contrôle doit pouvoir prendre le focus au clavier
        // pour le redonner aussitôt au champ interne (voir
        // OnGotKeyboardFocus). Assignation directe : c'est un
        // comportement, aucun Style n'est censé le définir (RA5.5).
        // Abonnement INCC lié à l'arbre (2026-12-05, fuite
        // prouvée) : l'abonnement direct à la collection Tags
        // consommateur n'était retiré qu'au remplacement de la
        // collection — une ObservableCollection partagée (VM)
        // retenait le TagBox retiré. Désabonnement au
        // Unloaded, réabonnement + resynchronisation au Loaded.
        Loaded += OnLoadedReabonnerTags;
        Unloaded += OnUnloadedDesabonnerTags;

        Focusable = true;
        // Mais il n'est pas un arrêt Tab : avec IsTabStop vrai,
        // Shift+Tab depuis le champ interne ramenait le focus sur le
        // contrôle, aussitôt redirigé vers le champ — l'utilisateur
        // clavier ne pouvait plus sortir du TagBox vers l'arrière.
        // Tab va à la pastille arrêt Tab (D18) puis au champ, ou
        // droit au champ sans pastille ; Focus() programmatique
        // continue de marcher (Focusable vrai) et est redirigé.
        IsTabStop = false;

        // Ctrl+V quand le focus est sur le contrôle/pastille
        // (pas le champ interne) : coller quand même, en
        // redonnant le focus au champ puis en exécutant le
        // collage natif dessus (handler Pasting ci-dessus).
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Paste,
            (_, e) =>
            {
                if (_inputBox == null) return;
                FocaliserSaisieVisible();
                ApplicationCommands.Paste.Execute(null, _inputBox);
                e.Handled = true;
            },
            (_, e) => { e.CanExecute = _inputBox != null && IsEnabled; e.Handled = true; }));

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Tags : ajout / retrait / collection

    // Photo du contenu de Tags après le dernier changement : un
    // Reset de la collection (Tags.Clear()) ne dit pas quels
    // tags ont disparu, donc on garde la copie d'avant pour
    // remplir RemovedTags de TagsChanged.
    private List<string> _contenuPrecedent = new();

    // Génération des changements de collection (re-
    // vérification RenvoiUI 2026-12-06) : incrémentée à
    // chaque Tags_CollectionChanged sur le thread
    // d'interface. SynchroniserPastilles compare la
    // génération de SON événement à la génération
    // courante : un handler TagAdded/TagsChanged qui a
    // modifié Tags en réentrance pendant les événements
    // (TryAddTag/RemoveTag imbriqué, direct ou renvoyé)
    // rend les indices de l'événement extérieur périmés —
    // le delta est alors abandonné au profit du rebuild
    // complet, qui rétablit l'ordre exact des pastilles.
    private int _generationChangements;

    // Plafonds de sécurité : un collage ou un Binding hostile ne
    // doit ni geler l'UI (comparaisons quadratiques, milliers de
    // pastilles) ni allouer sans borne. Ce sont des changements
    // de comportement documentés : au-delà des plafonds,
    // TryAddTag refuse (retourne faux, le texte reste dans le
    // champ) comme pour un doublon. Un Tags.Add direct en code
    // contourne toujours les plafonds d'ajout (on ne peut pas
    // intercepter l'ajout dans la collection, comme MaxTags) —
    // mais le rendu reste borné (RebuildTags) et le texte des
    // pastilles plafonné (TextePastille), donc même une
    // collection hostile remplie par Binding ne gèle plus le
    // contrôle. LongueurMaxTag : un tag est un mot ou une courte
    // expression ; 1024 caractères est très au-delà de tout
    // usage réel et borne la mesure de la pastille et de son
    // info-bulle. PlafondAjoutsParLot : borne le travail d'un
    // seul collage (le scénario VAL-36 colle 1000 tags : il
    // reste entier) ; un deuxième collage peut ajouter les 1000
    // suivants. PlafondMorceauxParLot : borne le balayage d'un
    // lot même si presque tout est doublon ou vide (100 x 100
    // cellules Excel). PlafondTotalTags : borne le nombre de
    // pastilles (layout du WrapPanel) à 5 fois le plus gros
    // collage testé.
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
        // Hors arbre (re-vérification INCC faible) : désabonné,
        // le miroir n'est plus tenu à jour et le filet de compte
        // ne suffit pas — des mutations directes à compte net
        // nul (Replace, Add + Remove) le laissent périmé à
        // compte égal (doublon accepté, tag disparu refusé).
        // Reconstruction avant de répondre tant que
        // l'abonnement ne tient pas le miroir ; coût O(n) par
        // appel détaché, borné au plafond de tags.
        if (!_tagsAbonnee || _miroirTotal != Tags.Count) ReconstruireMiroir();
        return _miroirTags.ContainsKey(tag);
    }

    // Normalise un candidat tag (fonction pure, testée en
    // console) : rogné (même rognage que string.Trim), puis null
    // si vide ou plus long que LongueurMaxTag (refusé, jamais
    // tronqué : tronquer changerait le tag en silence et
    // pourrait créer un doublon). La plage rognée est calculée
    // par indices : seul un candidat acceptable est matérialisé
    // — un candidat géant (collage, Binding) ne coûte que le
    // balayage de ses espaces de bord, pas une copie complète
    // avant le verdict. Refusés aussi : un séparateur de tags
    // embarqué (« a,b » — structurel, il rendrait la valeur UIA
    // ambiguë et le round-trip SetValue destructeur), un
    // caractère de contrôle C0/C1, un contrôle bidi
    // d'incorporation/surcharge/isolement (U+202A-202E,
    // U+2066-2069 : usurpation d'affichage de la pastille) et
    // une paire de substitution orpheline (Unicode invalide, les
    // stockages hôtes le mangent ou le refusent). Les lettres
    // RTL et les jointures (U+200D, émojis) restent permises. Le
    // balayage ne couvre que la plage rognée déjà bornée à 1024.
    internal static string? NormaliserTag(string? texte)
    {
        if (texte == null) return null;
        int debut = 0;
        int fin = texte.Length;
        while (debut < fin && char.IsWhiteSpace(texte[debut])) debut++;
        while (fin > debut && char.IsWhiteSpace(texte[fin - 1])) fin--;
        int longueur = fin - debut;
        if (longueur == 0 || longueur > LongueurMaxTag) return null;
        for (int i = debut; i < fin; i++)
        {
            char c = texte[i];
            if (c == ',' || c == ';' || c < 32
                || (c >= '\u007F' && c <= '\u009F')
                || (c >= '\u202A' && c <= '\u202E')
                || (c >= '\u2066' && c <= '\u2069'))
                return null;
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= fin || !char.IsLowSurrogate(texte[i + 1])) return null;
                i++;
            }
            else if (char.IsLowSurrogate(c))
            {
                return null;
            }
        }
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
    // construit que les candidats acceptables.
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
    // sont produits et le reste du texte n'est même pas balayé.
    // Un collage de plusieurs mégaoctets ne coûte donc que le
    // balayage des premiers morceaux. Réimplémenté sur
    // DecouperEnPlages : contrat inchangé.
    internal static IEnumerable<string> DecouperEnMorceaux(string texte, int maxMorceaux)
    {
        foreach ((int debut, int longueur) in DecouperEnPlages(texte, maxMorceaux))
            yield return texte.Substring(debut, longueur);
    }

    // Le texte qui résulterait d'un collage contient-il un
    // séparateur de tags ? (fonction pure, testée en console) Le
    // candidat virtuel est actuel[0..debut) + colle +
    // actuel[debut+longueurSelection..] : le séparateur est
    // cherché segment par segment, sans matérialiser le
    // candidat.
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
    // console) : le tag tel quel jusqu'à LongueurMaxTag ;
    // au-delà (possible seulement par Tags.Add direct, TryAddTag
    // refuse), les premiers LongueurMaxTag caractères suivis de
    // « … » : la mesure d'un TextBlock de plusieurs mégaoctets
    // gèlerait le layout. Le tag complet reste dans Tags et dans
    // le Tag du bouton X (le retrait enlève le vrai tag). null
    // (Tags.Add hostile) donne un texte vide, comme avant.
    // Assainissement d'affichage : les caractères de contrôle
    // C0/C1, les contrôles bidi d'incorporation/surcharge/
    // isolement et les paires de substitution orphelines —
    // possibles seulement par Tags.Add direct, NormaliserTag les
    // refuse — sont affichés « � » : la pastille ne peut ni
    // usurper son texte ni casser la mesure, la donnée dans Tags
    // n'est jamais touchée. La coupe à 1024 ne casse pas une
    // paire de substitution.
    internal static string TextePastille(string? tag)
    {
        if (tag == null) return string.Empty;
        int longueur = Math.Min(tag.Length, LongueurMaxTag);
        bool tronque = tag.Length > LongueurMaxTag;
        if (tronque && longueur > 0 && char.IsHighSurrogate(tag[longueur - 1])) longueur--;
        StringBuilder? propre = null;
        for (int i = 0; i < longueur; i++)
        {
            char c = tag[i];
            bool paireValide = char.IsHighSurrogate(c)
                && i + 1 < longueur && char.IsLowSurrogate(tag[i + 1]);
            bool hostile = c < 32
                || (c >= '\u007F' && c <= '\u009F')
                || (c >= '\u202A' && c <= '\u202E')
                || (c >= '\u2066' && c <= '\u2069')
                || (char.IsSurrogate(c) && !paireValide);
            if (hostile)
            {
                propre ??= new StringBuilder(longueur + 1).Append(tag, 0, i);
                propre.Append('\uFFFD');
            }
            else
            {
                propre?.Append(c);
                if (paireValide)
                {
                    propre?.Append(tag[i + 1]);
                    i++;
                }
            }
        }
        string affiche = propre?.ToString() ?? tag.Substring(0, longueur);
        return tronque ? affiche + "…" : affiche;
    }

    // Abonnement INCC lié à l'arbre : la référence suit toujours
    // Tags, l'abonnement direct (délégué fort collection →
    // contrôle) n'existe que pendant que le contrôle est dans
    // l'arbre.
    private ObservableCollection<string>? _collectionTags;
    private bool _tagsAbonnee;
    // Dernier événement CollectionChanged traité (re-vérification
    // INCC faible, harmonisation RA5.8 avec ComboBoxCustom) :
    // référence faible aux arguments — la double livraison du
    // manager (accesseur remove hostile) lèverait TagAdded /
    // TagsChanged deux fois pour un seul changement.
    private WeakReference<NotifyCollectionChangedEventArgs>? _dernierEvenementTraite;

    // Abonnement FAIBLE (triage run 0f2d321, VIE-16,
    // harmonisation RA5.8) : CollectionChangedEventManager
    // tient l'écouteur en référence faible — la collection
    // de tags partagée ne retient plus le contrôle même si
    // un Unloaded est manqué. Désabonnement au Unloaded
    // conservé (resynchronisation au Loaded inchangée).
    // Accesseurs hostiles gardés (repli : source non
    // observable, comme SuggestionFilterHelper).
    private void AbonnerTags()
    {
        if (_collectionTags != null && !_tagsAbonnee)
        {
            try
            {
                System.Collections.Specialized.CollectionChangedEventManager.AddHandler(
                    _collectionTags, Tags_CollectionChanged);
                _tagsAbonnee = true;
            }
            catch
            {
                // Nettoyage de l'entrée du manager (re-vérification
                // INCC faible, harmonisation RA5.8) : une entrée
                // vide empoisonnée rendrait la source muette pour
                // tout abonné ultérieur (voir ComboBoxCustom).
                try
                {
                    System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(
                        _collectionTags, Tags_CollectionChanged);
                }
                catch { /* nettoyage hostile ignoré */ }
                _collectionTags = null;
            }
        }
    }

    // Remove hostile du manager : abonnement faible
    // persistant (voir ComboBoxCustom).
    private bool _desabonnementEchoue;

    private void DesabonnerTags()
    {
        if (_collectionTags != null && _tagsAbonnee)
        {
            try
            {
                System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(
                    _collectionTags, Tags_CollectionChanged);
                _tagsAbonnee = false;
                _desabonnementEchoue = false;
            }
            catch { _desabonnementEchoue = true; }
        }
    }

    private void OnUnloadedDesabonnerTags(object sender, RoutedEventArgs e)
        => DesabonnerTags();

    private void OnLoadedReabonnerTags(object sender, RoutedEventArgs e)
    {
        // Le message de validation (texte + pinceau, dont
        // ValidationMessageForeground) est rejoué à l'entrée
        // dans l'arbre : un template appliqué tardivement ou un
        // thème posé entre-temps ne laisse pas un message périmé.
        RefreshValidation();
        if (_tagsAbonnee && !_desabonnementEchoue) return;
        // Re-dérivation (re-vérification INCC faible,
        // harmonisation RA5.8) : si la référence a été perdue
        // (abonnement raté), la resynchronisation ci-dessous
        // doit quand même avoir lieu.
        _collectionTags ??= Tags;
        if (_collectionTags == null) return;
        AbonnerTags();
        // Resynchronisation : la collection a pu changer hors
        // arbre (ajouts/retraits directs, TryAddTag détaché).
        // Mêmes gestes que le remplacement : miroir, pastilles,
        // watermark, et TagsChanged Reset si le contenu a
        // bougé depuis la photo _contenuPrecedent.
        ReconstruireMiroir();
        RebuildTags();
        RefreshWatermark();
        List<string> apres = new(_collectionTags);
        if (!SilentUpdate.IsSilent && !_contenuPrecedent.SequenceEqual(apres))
        {
            List<string> avant = _contenuPrecedent;
            _contenuPrecedent = apres;
            RaiseEvent(new TagsChangedEventArgs(
                TagsChangedEvent,
                NotifyCollectionChangedAction.Reset,
                apres,
                avant));
        }
        else
        {
            _contenuPrecedent = apres;
        }
    }

    private void OnTagsChangedInternal(
        ObservableCollection<string>? ancienne,
        ObservableCollection<string>? nouvelle)
    {
        // Même collection reposée : garder l'abonnement tel quel au
        // lieu du cycle désabonner/réabonner (double livraison du
        // manager si un accesseur remove hostile lève). La
        // reconstruction et le TagsChanged Reset ci-dessous gardent
        // la sémantique de reposée (contenu égal : aucun événement).
        if (nouvelle == null || !ReferenceEquals(nouvelle, _collectionTags))
        {
            DesabonnerTags();
            // R-12 : remove hostile sur l'ancienne source —
            // drapeaux remis à zéro pour la nouvelle (le
            // délégué coincé est ignoré par la garde
            // d'émetteur), sinon elle n'est jamais abonnée.
            if (_desabonnementEchoue)
            {
                _tagsAbonnee = false;
                _desabonnementEchoue = false;
            }
            _collectionTags = nouvelle;
        }
        // Abonnement dès la pose, chargé ou non : un TagBox jamais
        // chargé (ApplyTemplate détaché, TryAddTag avant tout
        // Loaded) n'était pas abonné — les mutations directes de
        // Tags ne reconstruisaient jamais les pastilles.
        // L'abonnement faible (CollectionChangedEventManager) ne
        // retient pas le contrôle ; Unloaded désabonne toujours, et
        // la sémantique VIE-16 (mutations absorbées hors arbre,
        // resync au Loaded) est préservée par la garde
        // _desabonnementEchoue du handler.
        AbonnerTags();
        ReconstruireMiroir();
        RebuildTags();
        RefreshWatermark();

        // Remplacement complet de la collection : TagsChanged avec
        // l'ancien contenu en RemovedTags et le nouveau en
        // AddedTags. Rien si le contenu est le même (ex. la
        // collection vide posée par le constructeur) : pas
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
    // TryAddTag -> Tags.Add -> ici, donc un seul événement par
    // tag. Lecture gardée des listes d'un événement INCC :
    // OldItems/NewItems viennent de la collection du
    // consommateur ; un énumérateur hostile ne doit pas lever
    // dans le handler. Lecture par index bornée, Count lu une
    // fois.
    private static List<object?> LireItemsEvenement(System.Collections.IList? liste)
    {
        var resultat = new List<object?>();
        if (liste == null) return resultat;
        int compte;
        try { compte = Math.Min(liste.Count, 100000); }
        catch { return resultat; }
        for (int i = 0; i < compte; i++)
        {
            try { resultat.Add(liste[i]); }
            catch { /* Entrée illisible : ignorée. */ }
        }
        return resultat;
    }

    private void Tags_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Mutation depuis un autre thread : ObservableCollection ne
        // vérifie pas le thread, mais tout ce handler touche
        // l'interface — sans ce renvoi, un Tags.Add d'arrière-plan
        // (même avec EnableCollectionSynchronization côté hôte, qui
        // ne protège que le moteur de Binding, pas notre abonnement
        // direct) levait InvalidOperationException (accès
        // inter-thread) dans le handler. Le traitement est renvoyé
        // sur le thread d'interface ; les charges utiles de
        // l'événement sont des instantanés, et tout désordre
        // d'indices éventuel retombe sur le filet RebuildTags de
        // SynchroniserPastilles.
        if (!Dispatcher.CheckAccess())
        {
            try { Dispatcher.BeginInvoke(new Action(() => Tags_CollectionChanged(sender, e))); }
            catch (Exception) { /* Dispatcher en arrêt : rien à synchroniser */ }
            return;
        }
        // Garde d'émetteur + déduplication : un événement d'une
        // ancienne collection (livraison fantôme du manager)
        // lèverait TagAdded pour des tags absents de la collection
        // actuelle, et la double livraison du même événement
        // (accesseur remove hostile) lèverait chaque événement deux
        // fois. Émetteur null toléré.
        if (sender != null && !ReferenceEquals(sender, Tags)) return;
        // Abonnement persistant (Remove hostile) : hors
        // arbre, absorber (resync au Loaded).
        if (_desabonnementEchoue && !IsLoaded) return;
        // Garde de cohérence (re-vérification 2026-12-06, même
        // patron que ComboBoxCustom) : une source qui réutilise la
        // même instance d'arguments pour deux changements réels ne
        // doit pas voir le second avalé par la déduplication — si le
        // miroir ne compte plus comme la collection, ce n'est pas
        // une double livraison, on traite. Cohérence par séquence,
        // pas seulement par compte : une instance d'arguments
        // réutilisée pour un changement à compte net nul
        // (remplacement même nombre) passait la garde de compte et
        // le second changement était avalé, miroir périmé en
        // silence.
        if (_dernierEvenementTraite != null
            && _dernierEvenementTraite.TryGetTarget(out NotifyCollectionChangedEventArgs? dernierEvenement)
            && ReferenceEquals(dernierEvenement, e)
            && (Tags == null || _contenuPrecedent.SequenceEqual(Tags)))
            return;
        _dernierEvenementTraite = new WeakReference<NotifyCollectionChangedEventArgs>(e);
        int generation = ++_generationChangements;
        // Accessibilité (UIA, audit 2026-12-05) : ancien joint
        // capturé de la photo _contenuPrecedent AVANT sa mise
        // à jour (avant : oldValue null, les clients ne
        // pouvaient pas comparer) ; l'événement part après la
        // synchronisation, une seule fois, et seulement si le
        // joint a réellement changé (un Move ne change rien).
        // Jointure seulement si un peer existe (un client a
        // navigué jusqu'ici ; VAL-14 : aucun coût sans
        // client). Plus de condition ListenerExists : une
        // porte fermée à la capture perdait l'événement
        // entier — le helper diffère la levée, la capture
        // doit donc avoir lieu (divergence UIA 2026-12-10).
        string? ancienJointUia = _suspensionsUia == 0
            && FrameworkElementAutomationPeer.FromElement(this) != null
            ? JoindreTagsUIA(_contenuPrecedent) : null;
        // Miroir de présence, mis à jour AVANT de lever les
        // événements : un handler TagAdded qui appelle TryAddTag en
        // réentrance voit déjà le tag ajouté (comme avec l'ancien
        // Tags.Contains). Move ne change pas le contenu (retrait +
        // ajout du même item = net zéro) ; Reset (Clear) ne dit pas
        // ce qui part : reconstruction.
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            ReconstruireMiroir();
        }
        else
        {
            foreach (object? item in LireItemsEvenement(e.OldItems)) MiroirRetirer(item);
            foreach (object? item in LireItemsEvenement(e.NewItems)) MiroirAjouter(item);
        }

        // Charges utiles de TagsChanged et photo du contenu,
        // calculées AVANT de lever les événements : la photo est
        // maintenue par delta (MajContenuPrecedent) au lieu d'une
        // copie complète O(n) à chaque changement, et elle est à
        // jour même si un handler consommateur lève ou modifie Tags
        // en réentrance pendant les événements ci-dessous. Pour un
        // Reset (Tags.Clear()), la collection ne dit pas ce qui a
        // disparu : on le déduit de la photo d'avant.
        List<string> ajoutes = new();
        List<string> enleves = new();
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            List<string> apres = Tags == null ? new List<string>() : new List<string>(Tags);
            enleves.AddRange(_contenuPrecedent);
            ajoutes.AddRange(apres);
            _contenuPrecedent = apres;
        }
        else
        {
            foreach (object? item in LireItemsEvenement(e.NewItems))
                if (item is string ajoute) ajoutes.Add(ajoute);
            foreach (object? item in LireItemsEvenement(e.OldItems))
                if (item is string enleve) enleves.Add(enleve);
            MajContenuPrecedent(e);
        }

        try
        {
            foreach (object? item in LireItemsEvenement(e.NewItems))
            {
                if (item is string ajoute && !SilentUpdate.IsSilent)
                    RaiseEvent(new TagEventArgs(TagAddedEvent, ajoute));
            }
            foreach (object? item in LireItemsEvenement(e.OldItems))
            {
                if (item is string enleve && !SilentUpdate.IsSilent)
                    RaiseEvent(new TagEventArgs(TagRemovedEvent, enleve));
            }

            // TagsChanged : un seul événement pour tout le changement,
            // après les TagAdded / TagRemoved un par un.
            if (!SilentUpdate.IsSilent)
            {
                RaiseEvent(new TagsChangedEventArgs(
                    TagsChangedEvent, e.Action, ajoutes, enleves));
            }
        }
        finally
        {
            // Synchronisation garantie : un handler consommateur qui
            // lève ne doit pas laisser les pastilles désynchronisées de
            // Tags — l'exception continue de se propager à l'appelant
            // (c'est la sienne), mais l'état du contrôle reste exact.
            SynchroniserPastilles(e, generation);
            RefreshWatermark();
            if (ancienJointUia != null)
                LeverChangementValeurUIA(ancienJointUia, TexteValeurUIA());
            InvaliderPeerUIA();
        }
    }

    // Photo du contenu maintenue par delta : applique le
    // changement à _contenuPrecedent au lieu de recopier toute
    // la collection à chaque ajout (O(n) par frappe, O(n²) sur
    // un remplissage par Binding). Tout delta incohérent
    // (indices hors bornes, compte final différent de
    // Tags.Count, exception) retombe sur la copie complète : la
    // photo reste exacte, c'est elle qui remplit RemovedTags au
    // prochain Reset.
    private void MajContenuPrecedent(NotifyCollectionChangedEventArgs e)
    {
        try
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add
                    when e.NewItems != null && e.NewStartingIndex >= 0
                        && e.NewStartingIndex <= _contenuPrecedent.Count:
                    for (int i = 0; i < e.NewItems.Count; i++)
                        _contenuPrecedent.Insert(e.NewStartingIndex + i, (string)e.NewItems[i]!);
                    break;
                case NotifyCollectionChangedAction.Remove
                    when e.OldItems != null && e.OldStartingIndex >= 0
                        && e.OldStartingIndex + e.OldItems.Count <= _contenuPrecedent.Count:
                    _contenuPrecedent.RemoveRange(e.OldStartingIndex, e.OldItems.Count);
                    break;
                case NotifyCollectionChangedAction.Replace
                    when e.NewItems != null && e.OldItems != null && e.NewStartingIndex >= 0
                        && e.NewStartingIndex + e.NewItems.Count <= _contenuPrecedent.Count:
                    for (int i = 0; i < e.NewItems.Count; i++)
                        _contenuPrecedent[e.NewStartingIndex + i] = (string)e.NewItems[i]!;
                    break;
                case NotifyCollectionChangedAction.Move
                    when e.OldItems != null && e.OldItems.Count == 1
                        && e.OldStartingIndex >= 0 && e.OldStartingIndex < _contenuPrecedent.Count
                        && e.NewStartingIndex >= 0 && e.NewStartingIndex < _contenuPrecedent.Count:
                    string deplace = _contenuPrecedent[e.OldStartingIndex];
                    _contenuPrecedent.RemoveAt(e.OldStartingIndex);
                    _contenuPrecedent.Insert(e.NewStartingIndex, deplace);
                    break;
                default:
                    _contenuPrecedent = Tags == null ? new List<string>() : new List<string>(Tags);
                    return;
            }
            if (_contenuPrecedent.Count != (Tags?.Count ?? 0))
                _contenuPrecedent = Tags == null ? new List<string>() : new List<string>(Tags);
        }
        catch (Exception)
        {
            _contenuPrecedent = Tags == null ? new List<string>() : new List<string>(Tags);
        }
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
    private void SynchroniserPastilles(NotifyCollectionChangedEventArgs e, int generation)
    {
        if (_suspensionsRebuild > 0)
        {
            _rebuildEnAttente = true;
            // Suivi du lot (SEC-18) : premier événement du lot,
            // on photographie le nombre de pastilles ; ensuite
            // seuls des ajouts exactement en fin de collection
            // gardent la sync incrémentale possible.
            if (!_lotSuivi)
            {
                _lotSuivi = true;
                _lotIndexDepart = _tagsPanel == null
                    ? -1
                    : _tagsPanel.Children.Count - (_inputBox == null ? 0 : 1);
                _lotCompteAttendu = _lotIndexDepart;
                _lotIncrementalPossible = _lotIndexDepart >= 0;
            }
            if (_lotIncrementalPossible)
            {
                if (e.Action == NotifyCollectionChangedAction.Add
                    && e.NewItems != null
                    && e.NewStartingIndex == _lotCompteAttendu
                    && (Tags?.Count ?? 0) <= PlafondTotalTags)
                {
                    _lotCompteAttendu += e.NewItems.Count;
                }
                else
                {
                    _lotIncrementalPossible = false;
                }
            }
            return;
        }
        if (_tagsPanel == null) return;
        // Réentrance : les événements ont été levés AVANT cette
        // synchronisation (finally de Tags_CollectionChanged) ; un
        // handler qui a modifié Tags entre-temps a fait passer une
        // génération plus récente, et les indices de cet
        // événement-ci ne décrivent plus le panneau (un retrait
        // avant l'indice d'ajout insérait la pastille après le champ
        // de saisie, compte final pourtant juste — le filet de
        // compte ne voyait rien). Delta suspect : rebuild complet.
        if (generation != _generationChangements)
        {
            RebuildTags();
            return;
        }
        // Focus pastille avant synchronisation : un
        // retrait/remplacement de la pastille focalisée (Suppr au
        // clavier, Remove en code) refocalise la voisine au lieu de
        // perdre le focus sur la fenêtre.
        int focusPastilleAvant = IndexPastilleFocalisee();
        int compte = Tags?.Count ?? 0;
        // Plafond de rendu franchi (avant ou après) : le mapping
        // index -> pastille n'est plus 1:1. Au-delà du plafond, un
        // changement qui ne touche que des indices >= plafond ne
        // change rien à l'écran (les pastilles dessinées sont les
        // premières PlafondTotalTags) : reconstruire les 5 000
        // pastilles à chaque ajout direct au-delà du plafond coûtait
        // O(n × plafond) sur une pose directe de 50 000 tags. Tout
        // changement qui touche la zone dessinée, franchit le
        // plafond ou réinitialise retombe sur le rebuild complet.
        int pastilles = _tagsPanel.Children.Count - (_inputBox == null ? 0 : 1);
        if (compte > PlafondTotalTags || pastilles > PlafondTotalTags)
        {
            bool horsZoneDessinee = pastilles == PlafondTotalTags && e.Action switch
            {
                NotifyCollectionChangedAction.Add => e.NewStartingIndex >= PlafondTotalTags,
                NotifyCollectionChangedAction.Remove => e.OldStartingIndex >= PlafondTotalTags,
                NotifyCollectionChangedAction.Replace => e.NewStartingIndex >= PlafondTotalTags,
                NotifyCollectionChangedAction.Move => e.OldStartingIndex >= PlafondTotalTags
                    && e.NewStartingIndex >= PlafondTotalTags,
                _ => false
            };
            if (!horsZoneDessinee) RebuildTags();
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
                        // null compris (Tags.Add hostile) : une
                        // pastille vide est construite, comme au
                        // rebuild complet — sinon le compte final
                        // forçait un rebuild à chaque null.
                        _tagsPanel.Children.Insert(e.NewStartingIndex + i,
                            BuildTagPill(e.NewItems[i] as string, fond, texte, espacement));
                    }
                    break;
                case NotifyCollectionChangedAction.Remove when e.OldItems != null && e.OldStartingIndex >= 0:
                    for (int i = 0; i < e.OldItems.Count; i++)
                        _tagsPanel.Children.RemoveAt(e.OldStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Replace when e.NewItems != null && e.OldItems != null && e.NewStartingIndex >= 0:
                    for (int i = 0; i < e.NewItems.Count; i++)
                    {
                        // null compris : sans cette substitution, un Replace par
                        // null laissait l'ancienne pastille affichée (compte
                        // inchangé, le filet de compte ne voyait rien) et son X
                        // visait un tag absent.
                        _tagsPanel.Children[e.NewStartingIndex + i] =
                            BuildTagPill(e.NewItems[i] as string, fond, texte, espacement);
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
            ActualiserTabStopsPastilles();
            RestaurerFocusPastille(focusPastilleAvant);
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
    /// de 1024 caractères, séparateur de tags ou
    /// caractère de contrôle / bidi embarqué (audit v59, voir
    /// NormaliserTag), doublon quand AllowDuplicates est faux, ou
    /// limite atteinte (MaxTags, jamais au-dessus du plafond de
    /// sécurité de 5000 tags — v59, lot 2C). Le tag est rogné
    /// (espaces aux bouts enlevés). Pour découper un texte en
    /// plusieurs tags, voir AddTagsFromText.
    /// Appelable depuis n'importe quel thread (TPL-10) :
    /// hors thread d'interface, l'ajout est renvoyé en
    /// synchrone sur le Dispatcher du contrôle et le retour
    /// est celui du vrai ajout ; Dispatcher en arrêt =
    /// faux (TraceWarning), jamais d'exception inter-thread.
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public bool TryAddTag(string? texte)
        => RenvoiUI.Executer(this, () => TryAddTagCore(texte), false, "TagBoxCustom.TryAddTag");

    // Corps UI de TryAddTag : thread d'interface garanti par
    // le renvoi ci-dessus. Les appelants internes déjà sur
    // le thread d'interface (clavier, collage, lots) passent
    // ici directement.
    private bool TryAddTagCore(string? texte)
    {
        if (Tags == null) return false;
        string? tag = NormaliserTag(texte);
        if (tag == null) return false;
        if (!AllowDuplicates && ContientTag(tag)) return false;
        if (Tags.Count >= LimiteEffectiveTags(MaxTags)) return false;
        Tags.Add(tag);
        return true;
    }

    // Séparateurs de tags : virgule (historique), point-virgule,
    // tabulation et retours de ligne — un collage Excel
    // (cellules séparées par des tabulations, lignes par des
    // retours) ou une liste « a; b; c » donne un tag par
    // morceau. Les morceaux sont rognés par TryAddTag.
    private static readonly char[] SeparateursTags = { ',', ';', '\t', '\r', '\n' };

    // Suspension de la reconstruction des pastilles : pendant un
    // ajout en lot (collage), chaque Tags.Add levait
    // CollectionChanged -> RebuildTags complet, soit O(n²)
    // constructions de pastilles pour n tags collés. Le compteur
    // regroupe le lot : un seul RebuildTags à la fin. Les
    // événements TagAdded / TagsChanged partent toujours un par
    // un (ils sont levés avant RebuildTags dans le handler).
    private int _suspensionsRebuild;
    private bool _rebuildEnAttente;

    // Synchronisation incrémentale de fin de lot (mandat
    // lents 2026-12-05, SEC-18) : quand tous les changements
    // d'un lot suspendu sont des ajouts en fin de collection
    // (cas AddTagsFromText / collage), la fin du lot insère
    // seulement les nouvelles pastilles au lieu de
    // reconstruire tout le panneau (6 lots de 1 000 : 20 000
    // constructions + déconnexions d'arbres complets avant).
    // _lotIndexDepart = nombre de pastilles au premier
    // événement du lot (-1 : pas de lot suivi) ;
    // _lotCompteAttendu = compte Tags attendu si chaque
    // événement est un ajout en fin ; tout autre événement
    // (Remove/Replace/Move/Reset, plafond de rendu franchi,
    // changement visuel ou rebuild demandé pendant le lot)
    // éteint _lotIncrementalPossible et la fin de lot
    // retombe sur RebuildTags complet.
    private int _lotIndexDepart = -1;
    private int _lotCompteAttendu;
    private bool _lotIncrementalPossible;
    private bool _lotSuivi; // époque de lot commencée (même si le panneau était absent)

    // Fin de lot suspendu : sync incrémentale si le lot le
    // permet, sinon rebuild complet. Appelé par les trois
    // sites de suspension quand le compteur retombe à 0.
    private void TerminerLotPastilles()
    {
        // Renvoi UI (re-vérification 2026-12-06 ; depuis
        // TPL-10, AddTagsFromText est renvoyé en bloc sur le
        // thread d'interface et ce renvoi-ci reste un filet
        // pour tout chemin interne hors thread) :
        // AddTagsFromText d'arrière-plan décrémente
        // _suspensionsRebuild sur son thread, mais le suivi
        // de lot (_lot*) vit sur le thread UI (les
        // CollectionChanged y sont renvoyés). Terminer le
        // lot depuis l'arrière-plan lisait
        // _tagsPanel.Children hors du try de
        // EssayerSyncIncrementaleLot — exception
        // inter-thread traversant le finally de
        // AddTagsFromText, champs de lot non réinitialisés.
        // Même renvoi que RebuildTags.
        if (!Dispatcher.CheckAccess())
        {
            try { Dispatcher.BeginInvoke(new Action(TerminerLotPastilles)); }
            catch (Exception) { /* Dispatcher en arrêt */ }
            return;
        }
        bool incremental = EssayerSyncIncrementaleLot();
        _lotIndexDepart = -1;
        _lotCompteAttendu = 0;
        _lotIncrementalPossible = false;
        _lotSuivi = false;
        if (!incremental) RebuildTags();
    }

    private bool EssayerSyncIncrementaleLot()
    {
        if (!_lotIncrementalPossible || _tagsPanel == null || Tags == null) return false;
        // Lectures du panneau sous le même try que les insertions :
        // tout écart ou exception retombe sur RebuildTags.
        try
        {
        int compte = Tags.Count;
        if (compte > PlafondTotalTags || _lotCompteAttendu != compte) return false;
        int pastilles = _tagsPanel.Children.Count - (_inputBox == null ? 0 : 1);
        if (pastilles != _lotIndexDepart || _lotIndexDepart > compte) return false;
        int focusPastilleAvant = IndexPastilleFocalisee();
            Brush fond = EffectiveTagBackground();
            Brush texte = EffectiveTagForeground();
            double espacement = AssainirEspacement(TagSpacing);
            for (int i = _lotIndexDepart; i < compte; i++)
                _tagsPanel.Children.Insert(i, BuildTagPill(Tags[i], fond, texte, espacement));
            if (_tagsPanel.Children.Count != compte + (_inputBox == null ? 0 : 1)) return false;
            _gelPanneau = -1;
            PlanifierRefreshInputWidth();
            ActualiserTabStopsPastilles();
            RestaurerFocusPastille(focusPastilleAvant);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Ajoute chaque morceau d'un texte séparé par des virgules,
    /// des points-virgules, des tabulations ou des retours de
    /// ligne (v58 : un collage Excel multi-cellules donne un tag
    /// par cellule). Ex. : "C#, WPF, XAML" donne 3 tags.
    /// Retourne le nombre de tags vraiment ajoutés (les doublons
    /// et les refusés ne comptent pas). L'ajout en lot reconstruit
    /// les pastilles une seule fois, à la fin.
    /// Plafonds de sécurité : au plus 1000 ajouts et
    /// 10000 morceaux examinés par appel — au-delà, les morceaux
    /// restants sont ignorés (un deuxième appel peut continuer).
    /// Appelable depuis n'importe quel thread (TPL-10) : le
    /// lot entier est renvoyé en synchrone sur le Dispatcher
    /// du contrôle (le compte rendu est celui du vrai lot,
    /// pastilles reconstruites une fois, sur le thread
    /// d'interface) ; Dispatcher en arrêt = 0 (TraceWarning).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public int AddTagsFromText(string? texte)
        => RenvoiUI.Executer(this, () => AddTagsFromTextCore(texte), 0, "TagBoxCustom.AddTagsFromText");

    // Corps UI de AddTagsFromText (thread d'interface garanti
    // par le renvoi ci-dessus) : le compteur de suspension
    // et le suivi de lot vivent sur le thread d'interface.
    private int AddTagsFromTextCore(string? texte)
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
                if (TryAddTagCore(texte.Substring(debutRogne, longueurRognee))) ajoutes++;
            }
        }
        finally
        {
            _suspensionsRebuild--;
            if (_suspensionsRebuild == 0 && _rebuildEnAttente)
            {
                _rebuildEnAttente = false;
                TerminerLotPastilles();
            }
        }
        return ajoutes;
    }

    // Remplacement complet des tags depuis la valeur UIA (peer
    // SetValue) : mêmes séparateurs et mêmes plafonds que le
    // collage (DecouperEnPlages borné avant allocation,
    // PlafondMorceauxParLot morceaux examinés), pastilles
    // reconstruites une seule fois. Avant, le peer découpait par
    // string.Split (tableau complet alloué pour une valeur
    // géante) et reconstruisait les pastilles à chaque ajout.
    internal void RemplacerTagsUIA(string? valeur)
        => RenvoiUI.Executer(this, () => RemplacerTagsUIACore(valeur), "TagBoxCustom.RemplacerTagsUIA");

    // Corps UI de RemplacerTagsUIA (thread d'interface garanti
    // par le renvoi ci-dessus) : le peer UIA appelle normalement
    // sur le thread d'interface, mais un SetValue UIA
    // d'arrière-plan ne doit pas lever VerifyAccess sur
    // SetCurrentValue — même renvoi synchrone que les points
    // d'entrée publics.
    private void RemplacerTagsUIACore(string? valeur)
    {
        // Pose Binding-safe : le wrapper CLR détruisait un Binding
        // TwoWay sur Tags quand la collection était null. Suspension
        // UIA : un seul événement Value pour tout le remplacement
        // (les événements routés TagAdded/TagRemoved par tag restent
        // levés, eux).
        string ancienJoint = TexteValeurUIA();
        _suspensionsUia++;
        try
        {
            if (Tags == null)
                SetCurrentValue(TagsProperty, new ObservableCollection<string>());
            RemplacerTagsUIAInterne(valeur);
        }
        finally
        {
            _suspensionsUia--;
            LeverChangementValeurUIA(ancienJoint, TexteValeurUIA());
            InvaliderPeerUIA();
        }
    }

    private void RemplacerTagsUIAInterne(string? valeur)
    {
        // Tags non null ici : RemplacerTagsUIACore crée la
        // collection (SetCurrentValue) avant d'appeler.
        if (Tags == null) return;
        _suspensionsRebuild++;
        try
        {
            Tags.Clear();
            if (string.IsNullOrEmpty(valeur)) return;
            foreach ((int debut, int longueur) in DecouperEnPlages(valeur, PlafondMorceauxParLot))
            {
                int debutRogne = debut;
                int finRognee = debut + longueur;
                while (debutRogne < finRognee && char.IsWhiteSpace(valeur[debutRogne])) debutRogne++;
                while (finRognee > debutRogne && char.IsWhiteSpace(valeur[finRognee - 1])) finRognee--;
                int longueurRognee = finRognee - debutRogne;
                if (longueurRognee == 0 || longueurRognee > LongueurMaxTag) continue;
                TryAddTagCore(valeur.Substring(debutRogne, longueurRognee));
            }
        }
        finally
        {
            _suspensionsRebuild--;
            if (_suspensionsRebuild == 0 && _rebuildEnAttente)
            {
                _rebuildEnAttente = false;
                TerminerLotPastilles();
            }
        }
    }

    /// <summary>
    /// Enlève un tag. Retourne vrai si le tag était présent.
    /// (Tags.Remove direct en code fait la même chose, sur le
    /// thread d'interface.) Appelable depuis n'importe quel
    /// thread (TPL-10) : renvoi synchrone, retour du vrai
    /// retrait ; Dispatcher en arrêt = faux (TraceWarning).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public bool RemoveTag(string tag)
        => RenvoiUI.Executer(this, () => RemoveTagCore(tag), false, "TagBoxCustom.RemoveTag");

    // Corps UI de RemoveTag (thread d'interface garanti par
    // le renvoi ci-dessus).
    private bool RemoveTagCore(string tag)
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

    // Roving tabindex des pastilles : index de la pastille arrêt
    // Tab (IsTabStop vrai) ; -1 = aucune désignée
    // (ActualiserTabStopsPastilles retombe sur la première).
    // Suit la dernière pastille focalisée.
    private int _indexPastilleTabStop = -1;

    // Pastille badge (contrat Badge, comme le Néon) : créée une
    // seule fois dans OnApplyTemplate et ajoutée à la grille
    // racine ; RefreshBadge() la met à jour.
    private Border? _badge;

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new TagBoxCustomAutomationPeer(this);

    // Suspension des événements UIA pendant un remplacement
    // en lot (RemplacerTagsUIA, audit 2026-12-05) : sans
    // elle, Clear + N ajouts levaient N+1 événements Value
    // (chacun avec oldValue null) — un lecteur d'écran
    // annonçait chaque état intermédiaire. Le remplacement
    // lève un seul événement, ancien joint → nouveau joint.
    private int _suspensionsUia;

    // Accessibilité (UIA) : lève le changement de valeur pour les
    // clients d'accessibilité, seulement si un client écoute.
    // FromElement : ne pas créer le peer pour un contrôle
    // qu'aucun client n'a encore visité.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        if (_suspensionsUia > 0) return;
        if (Equals(ancienneValeur, nouvelleValeur)) return;
        UiaHelper.LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(this), 
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA, audit 2026-12-05) : les enfants du
    // peer (pastilles) changent avec la collection et le
    // template — invalider le peer.
    private void InvaliderPeerUIA()
    {
        // Coalescence des marches client (push 259, même
        // garde que ComboBoxCustom) : sans auditeur
        // StructureChanged, marquer seulement les enfants
        // invalides (ChildrenValid=false) au lieu de
        // poster une marche UpdateSubtree que personne ne
        // lira ; avec auditeur, chemin d'origine
        // InvalidatePeer() (levier A grand volume du
        // lot 261 retiré au lot 262, réfuté par la
        // mesure : SEC-39 43 291 -> 89 689 ms, VAL-57
        // neutre — voir le peer).
        AutomationPeer? peer = FrameworkElementAutomationPeer.FromElement(this);
        if (peer == null) return;
        if (peer is TagBoxCustomAutomationPeer peerTags)
            peerTags.InvaliderPeerSelonAuditeurUIA(
                AutomationPeer.ListenerExists(AutomationEvents.StructureChanged));
        else
            peer.InvalidatePeer();
    }

    // Accessibilité (UIA) : valeur exposée = tags joints par
    // « , » (vide sans tag).
    internal string TexteValeurUIA() => JoindreTagsUIA(Tags);

    // Jointure bornée : au plus PlafondTotalTags
    // tags (le plafond de rendu), chacun assaini et plafonné
    // comme sur sa pastille (TextePastille) — une collection
    // hostile d'un million de tags ne produit plus une valeur
    // UIA de dizaines de mégaoctets à chaque lecture.
    // IReadOnlyList : la photo
    // _contenuPrecedent (List<string>) sert d'ancien joint
    // pour l'événement UIA de Tags_CollectionChanged.
    private static string JoindreTagsUIA(IReadOnlyList<string>? tags)
    {
        if (tags == null || tags.Count == 0) return string.Empty;
        int nombre = Math.Min(tags.Count, PlafondTotalTags);
        string[] morceaux = new string[nombre];
        for (int i = 0; i < nombre; i++) morceaux[i] = TextePastille(tags[i]);
        return string.Join(", ", morceaux);
    }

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
            RemoveHandler(TextCompositionManager.PreviewTextInputEvent, new TextCompositionEventHandler(InputBox_PreviewTextInput));
            _inputBox.TextChanged -= InputBox_TextChanged;
            _inputBox.RemoveHandler(TextCompositionManager.TextInputEvent, new TextCompositionEventHandler(InputBox_TextInput));
            _inputBox.LostKeyboardFocus -= InputBox_LostKeyboardFocus;
            TextCompositionManager.RemovePreviewTextInputStartHandler(_inputBox, InputBox_PreviewTextInputStart);
            DataObject.RemovePastingHandler(_inputBox, InputBox_Pasting);
        }

        // Restauration de focus : si le champ (ou le contrôle, focus
        // posé avant l'application du template) avait le focus
        // clavier, le nouveau champ le reprend après la
        // reconstruction.
        bool focusSaisie = _inputBox?.IsKeyboardFocused == true || IsKeyboardFocused;
        // Focus pastille : si une pastille de l'ancien template
        // avait le focus, la pastille du même index du nouveau
        // template le reprend.
        int focusPastilleAvant = IndexPastilleFocalisee();

        // Le template du bouton X est re-résolu à la prochaine
        // pastille : un style consommateur qui remplace la ressource
        // TagRemoveButtonTemplate ne doit pas rester sur l'ancienne
        // instance cachée.
        _removeButtonTemplate = null;
        _pillStyle = null;

        _rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        // Validation posée en XAML avant le template (état,
        // message, ValidationMessageForeground...) : rejouée ici
        // sur la partie fraîche, pinceau du message inclus
        // (rapport v0.1.84, ValidationMessageForeground Ko).
        RefreshValidation();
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
            // Nom UIA du composite transmis au champ focalisé :
            // l'événement de focus part du peer du champ interne.
            UiaHelper.TransmettreNomUia(_inputBox);
            _inputBox.PreviewKeyDown += InputBox_PreviewKeyDown;
            // PreviewTextInput branché sur le TagBox, pas
            // sur le champ (TPL-10, round 5) : en tunnel,
            // le TagBox reçoit l'événement AVANT le nœud
            // TextBox, donc avant les handlers de classe du
            // TextEditor — ceux-ci marquent gérées les
            // compositions non-framework (frappe
            // synthétique/automatisée) et un abonnement
            // ordinaire sur le champ ne recevait jamais la
            // virgule (la même frappe sur une pastille,
            // sans TextEditor, fonctionnait). Le handler
            // ne traite que les frappes dont la source est
            // le champ (les pastilles ont leur handler).
            // Pas de handledEventsToo, délibérément
            // (résiduels 2026-12-06) : un ancêtre
            // consommateur qui marque PreviewTextInput
            // comme traité bloque la validation virgule —
            // c'est la parité native, pas un trou. Marquer
            // PreviewTextInput Handled est le veto
            // d'entrée canonique de WPF : sur un TextBox
            // natif, le même ancêtre empêche le caractère
            // d'entrer (TextCompositionManager ne lève pas
            // TextInput, le TextEditor n'insère rien).
            // Respecter le veto donne le même résultat
            // ici : ni caractère ni tag. Passer en
            // handledEventsToo ferait valider un tag
            // contre le veto explicite de l'hôte — une
            // divergence du natif, pas un correctif.
            // (Filet TPL-10 : veto ancêtre -> aucun tag,
            // texte intact ; veto retiré -> la virgule
            // valide.)
            AddHandler(TextCompositionManager.PreviewTextInputEvent, new TextCompositionEventHandler(InputBox_PreviewTextInput));
            _inputBox.TextChanged += InputBox_TextChanged;
            // Suivi de composition IME : début de composition,
            // validation (TextInput) et perte de focus. TextInput en
            // handledEventsToo : le TextEditor marque l'événement géré
            // en insérant le texte, la remise à faux du suivi doit quand
            // même arriver.
            _inputBox.AddHandler(TextCompositionManager.TextInputEvent, new TextCompositionEventHandler(InputBox_TextInput), true);
            _inputBox.LostKeyboardFocus += InputBox_LostKeyboardFocus;
            TextCompositionManager.AddPreviewTextInputStartHandler(_inputBox, InputBox_PreviewTextInputStart);
            // Collage multi-séparateurs : intercepté avant que le
            // TextBox mono-ligne ne détruise les retours de ligne et les
            // tabulations du texte collé.
            DataObject.AddPastingHandler(_inputBox, InputBox_Pasting);
            // Dépôt hostile : la sonde PreviewDrop partagée refuse avant
            // le Drop natif (GetPasteApplyFormat lit GetDataPresent sans
            // garde, sources WPF) ; le dépôt légitime suit son chemin
            // Pasting inchangé.
            CollageTextePlain.ProtegerDepot(_inputBox);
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

        if (focusPastilleAvant >= 0 && NombrePastilles() > 0)
            FocaliserPastille(Compat.Borner(focusPastilleAvant, 0, NombrePastilles() - 1));
        else if (focusSaisie && _inputBox != null && !_inputBox.IsKeyboardFocused)
            _inputBox.Focus();
    }

    // Champ de saisie pour le peer UIA (SetFocus, audit UIA
    // 2026-12-05 équipe D).
    internal Controls.TextBox? ChampSaisieUIA => _inputBox;

    // Tab (ou clic) sur le contrôle : le focus va au champ interne,
    // pour taper tout de suite sans deuxième clic.
    /// <summary>OnGotKeyboardFocus(KeyboardFocusChangedEventArgs).</summary>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        // Redirection seulement quand le focus arrive sur le
        // contrôle lui-même (Focus() programmatique, v59 D18) :
        // quand il arrive sur une pastille ou sur le champ,
        // il y reste — sans cette garde, le GotKeyboardFocus
        // remonté d'une pastille focalisée renvoyait aussitôt
        // le focus au champ et la navigation des pastilles
        // était impossible.
        if (ReferenceEquals(e.NewFocus, this)
            && _inputBox != null && !_inputBox.IsKeyboardFocused)
            _inputBox.Focus();
    }

    // Focus de saisie + champ ramené dans la zone visible :
    // avec assez de pastilles pour enrouler sur plusieurs
    // lignes dans un TagBox à hauteur fixe, le champ de saisie
    // (dernier enfant du WrapPanel) peut vivre sous le pli du
    // défilement — cliquer le champ donnait le focus à un
    // curseur invisible, « même pas editable » (rapport
    // v0.1.84, collage Excel). Le BringIntoView est différé
    // après le layout du clic/collage (pastilles reconstruites).
    private void FocaliserSaisieVisible()
    {
        if (_inputBox == null) return;
        if (!_inputBox.IsKeyboardFocused) _inputBox.Focus();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            try { _inputBox?.BringIntoView(); }
            catch (Exception) { /* partie détachée : rien à montrer */ }
        }));
    }

    // Clic (tunnel) n'importe où sur le champ : le focus va au
    // champ de saisie interne, pour taper tout de suite, et le
    // champ est ramené en vue s'il était sous le pli.
    private void RootGrid_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Clic sur une pastille ou son X : ne pas voler le geste
        // (le X doit recevoir son clic sans que le défilement
        // déplace la pastille sous la souris, la pastille doit
        // pouvoir prendre le focus clavier). Tout le reste du
        // champ (fond, zone vide, watermark) va à la saisie.
        DependencyObject? noeud = e.OriginalSource as DependencyObject;
        while (noeud != null && !ReferenceEquals(noeud, _rootGrid))
        {
            if (noeud is Controls.Button) return;
            if (noeud is Border { Focusable: true }) return;
            noeud = noeud is Visual || noeud is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(noeud)
                : LogicalTreeHelper.GetParent(noeud);
        }
        FocaliserSaisieVisible();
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

    #region Validation (nouveau v61)

    private static void OnValidationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TagBoxCustom control) control.RefreshValidation();
    }

    // TextBlock du message (PART_ValidationText), retrouvé à
    // OnApplyTemplate ; null tant que le template n'est pas
    // appliqué ou si un template consommateur ne fournit pas
    // la partie (dégradation gracieuse RA6.1 : bordure et
    // HelpText fonctionnent quand même).
    private Controls.TextBlock? _validationText;

    // Message de validation effectif servi en HelpText UIA
    // (borné, sans glyphe), recalculé par RefreshValidation.
    // Le peer le rend quand l'app n'a pas posé d'aide
    // (priorité : aide de l'app > message).
    private string _messageValidationUia = string.Empty;

    /// <summary>Message de validation effectif (pour le peer UIA : HelpText).</summary>
    internal string MessageValidationUia => _messageValidationUia;

    // Garde de réentrance (même patron que ValidateText de
    // TextBoxCustom) : poser EffectiveValidationState peut
    // déclencher un handler consommateur qui repose un état
    // ou un texte, donc RefreshValidation en pleine passe.
    // La réentrance devient une passe unique sur l'état
    // courant, après la passe en cours.
    private bool _enRefreshValidation;
    private bool _refreshValidationEnAttente;

    private void RefreshValidation()
    {
        if (_enRefreshValidation)
        {
            _refreshValidationEnAttente = true;
            return;
        }
        _enRefreshValidation = true;
        try
        {
            do
            {
                _refreshValidationEnAttente = false;
                RefreshValidationUneFois();
            }
            while (_refreshValidationEnAttente);
        }
        finally
        {
            _enRefreshValidation = false;
        }
    }

    private void RefreshValidationUneFois()
    {
        var (effectif, messageAffiche, messageUia, espaceArme) = ValidationHelper.Calculer(
            ValidationState, ValidationMessage,
            regleInterneActive: false,
            regleInterneInvalide: false,
            messageInterne: null,
            afficherMessageInterne: true,
            afficherMessageNormal: ShowNormalValidationMessage);
        ValidationState? ancienEffectif = EffectiveValidationState;
        string ancienUia = _messageValidationUia;
        if (ancienEffectif != effectif) SetValue(EffectiveValidationStatePropertyKey, effectif);
        _messageValidationUia = messageUia == null ? string.Empty : ValidationHelper.TexteUiaValidation(messageUia);
        Brush? pinceau = ValidationHelper.PinceauMessage(
            effectif, ValidationMessageForeground, ValidationErrorBrush, ValidationSuccessBrush);
        ValidationHelper.UpdateValidation(
            _validationText, this, effectif, messageAffiche, espaceArme,
            ValidationMessagePosition, ValidationMessageLines, pinceau, ShowValidationIcon);
        // Notification UIA seulement sur changement du HelpText
        // effectif (aide de l'app prioritaire) : revalider à
        // chaque frappe ne spamme pas le lecteur d'écran.
        if (ancienEffectif != effectif || !string.Equals(ancienUia, _messageValidationUia, StringComparison.Ordinal))
            ValidationHelper.NotifierUia(this, ancienUia, _messageValidationUia);
    }

    #endregion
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
    // les boutons X. Résolue une fois par instance en
    // multi-source (ResoudreRessourcePastille : arbre, template,
    // style de thème par clé Type ; copie identique dans les
    // ControlTemplate.Resources). Repli : si un style
    // consommateur remplace le dictionnaire sans fournir la
    // ressource, le même template est construit en code — jamais
    // de crash, rendu identique.
    private Controls.ControlTemplate? _removeButtonTemplate;

    // Style des pastilles : ressource XAML TagPillStyle (bordure
    // de focus par trigger IsKeyboardFocused), résolue comme le
    // template du X, avec repli code identique. Re-résolue à
    // chaque OnApplyTemplate.
    private Style? _pillStyle;

    private Controls.ControlTemplate RemoveButtonTemplate()
    {
        if (_removeButtonTemplate != null) return _removeButtonTemplate;

        Controls.ControlTemplate? ressourceTrouvee =
            ResoudreRessourcePastille("TagRemoveButtonTemplate") as Controls.ControlTemplate;
        if (ressourceTrouvee != null)
        {
            _removeButtonTemplate = ressourceTrouvee;
            return ressourceTrouvee;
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

    // Rafraîchit l'apparence des pastilles existantes sans les
    // reconstruire : un changement de TagBackground /
    // TagForeground / TagCornerRadius / TagSpacing ne change ni
    // le nombre ni le texte des pastilles — les reconstruire
    // toutes (5000 pastilles = ~25 000 éléments) à chaque
    // changement, par exemple un TagSpacing lié à un curseur,
    // coûtait un rebuild complet par valeur. Mise à jour en
    // place, structure vérifiée pastille par pastille ; tout
    // écart (structure inattendue, compte désynchronisé) retombe
    // sur RebuildTags complet.
    private void RefreshTagVisuals()
    {
        if (_suspensionsRebuild > 0)
        {
            _rebuildEnAttente = true;
            _lotSuivi = true;
            _lotIncrementalPossible = false;
            return;
        }
        if (_tagsPanel == null) return;
        int attendues = Tags == null ? 0 : Math.Min(Tags.Count, PlafondTotalTags);
        if (_tagsPanel.Children.Count != attendues + (_inputBox == null ? 0 : 1))
        {
            RebuildTags();
            return;
        }
        Brush fond = EffectiveTagBackground();
        Brush texte = EffectiveTagForeground();
        double espacement = AssainirEspacement(TagSpacing);
        foreach (UIElement enfant in _tagsPanel.Children)
        {
            if (enfant == _inputBox) continue;
            if (enfant is Border pill
                && pill.Child is StackPanel ligne
                && ligne.Children.Count == 2
                && ligne.Children[0] is Controls.TextBlock libelle
                && ligne.Children[1] is Controls.Button bouton
                && bouton.Content is Controls.TextBlock croix)
            {
                pill.Background = fond;
                pill.CornerRadius = TagCornerRadius;
                pill.Margin = new Thickness(0, 2, espacement, 2);
                libelle.Foreground = texte;
                croix.Foreground = texte;
            }
            else
            {
                RebuildTags();
                return;
            }
        }
        // Nouvelle occupation de ligne : le gel
        // anti-oscillation repart à zéro, comme au rebuild.
        _gelPanneau = -1;
        PlanifierRefreshInputWidth();
        ActualiserTabStopsPastilles();
    }

    // Reconstruit les pastilles à partir de Tags. Appelée au
    // OnApplyTemplate et à chaque changement de Tags (les
    // changements purement visuels passent par
    // RefreshTagVisuals, audit v59).
    // Le champ de saisie interne est remis à la fin, après les
    // pastilles, pour que le texte tapé suive le dernier tag.
    private void RebuildTags()
    {
        // Renvoi sur le thread d'interface : les appels publics
        // (AddTagsFromText d'arrière-plan...) aboutissent ici après
        // les renvois de Tags_CollectionChanged ; toucher _tagsPanel
        // depuis un autre thread lèverait.
        if (!Dispatcher.CheckAccess())
        {
            try { Dispatcher.BeginInvoke(new Action(RebuildTags)); }
            catch (Exception) { /* Dispatcher en arrêt */ }
            return;
        }
        // Ajout en lot en cours : on note qu'un rebuild est dû et on
        // laisse AddTagsFromText / le collage le faire une seule
        // fois à la fin du lot.
        if (_suspensionsRebuild > 0)
        {
            _rebuildEnAttente = true;
            _lotSuivi = true;
            _lotIncrementalPossible = false;
            return;
        }
        // Template pas encore appliqué (Tags posée en XAML pendant le
        // parsing, RA6.1 / RA6.4) : rien à dessiner pour l'instant,
        // RebuildTags au OnApplyTemplate s'en occupera.
        if (_tagsPanel == null) return;

        // Restauration de focus : Children.Clear détache le champ de
        // saisie ; s'il avait le focus clavier (changement visuel ou
        // Reset pendant la frappe), le focus et la sélection sont
        // restaurés après le rebuild au lieu d'être perdus.
        bool avaitFocus = _inputBox?.IsKeyboardFocused == true;
        // Focus pastille : Children.Clear détache aussi la pastille
        // focalisée ; son index est repris après le rebuild (voisine
        // bornée, champ si vide).
        int focusPastilleAvant = IndexPastilleFocalisee();
        int debutSelection = avaitFocus ? _inputBox!.SelectionStart : 0;
        int longueurSelection = avaitFocus ? _inputBox!.SelectionLength : 0;

        // Nouvelles pastilles = nouvelle occupation de ligne : le
        // gel anti-oscillation de la largeur repart à zéro.
        _gelPanneau = -1;
        _tagsPanel.Children.Clear();

        Brush fond = EffectiveTagBackground();
        Brush texte = EffectiveTagForeground();
        double espacement = AssainirEspacement(TagSpacing);

        if (Tags != null)
        {
            // Plafond de rendu : au plus PlafondTotalTags pastilles sont
            // construites. TryAddTag refuse déjà au-delà, mais une
            // collection remplie par Binding ou Tags.Add direct peut
            // dépasser : les tags excédentaires restent dans Tags
            // (données intactes, événements inchangés) sans être
            // dessinés — construire 50 000 pastilles gèlerait le layout.
            int aDessiner = Math.Min(Tags.Count, PlafondTotalTags);
            for (int i = 0; i < aDessiner; i++)
            {
                _tagsPanel.Children.Add(BuildTagPill(Tags[i], fond, texte, espacement));
            }
        }

        if (_inputBox != null)
            _tagsPanel.Children.Add(_inputBox);

        ActualiserTabStopsPastilles();
        if (focusPastilleAvant >= 0)
        {
            RestaurerFocusPastille(focusPastilleAvant);
        }
        else if (avaitFocus && _inputBox != null)
        {
            _inputBox.Focus();
            _inputBox.SelectionStart = Compat.Borner(debutSelection, 0, _inputBox.Text.Length);
            _inputBox.SelectionLength = Compat.Borner(longueurSelection, 0,
                _inputBox.Text.Length - _inputBox.SelectionStart);
        }

        // Le champ prend la place qui reste sur sa ligne (voir
        // RefreshInputWidth) : les pastilles viennent d'être
        // reconstruites, leurs tailles ne sont valables qu'après
        // le layout — on planifie après celui-ci.
        PlanifierRefreshInputWidth();
    }

    // Une pastille = une bordure (fond + coins) avec un texte et un
    // petit bouton X à droite. Le X est un vrai Button (souris et
    // UIA Invoke), pas juste un TextBlock cliquable. La pastille
    // elle-même est focalisable au clavier (v59, D18, roving
    // tabindex : voir Pastille_PreviewKeyDown) ; le X reste hors
    // tabulation (Focusable faux) pour ne pas doubler les arrêts.
    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        // La réserve du message suit la police du champ.
        if (e.Property == FontSizeProperty || e.Property == FontFamilyProperty
            || e.Property == FontStyleProperty || e.Property == FontWeightProperty
            || e.Property == FontStretchProperty)
            RefreshValidation();
        if (e.Property == LanguageProperty) RafraichirNomsPastillesUIA();
    }

    // Noms UIA des boutons × rafraîchis au changement de
    // Language : posés à la construction des pastilles, ils
    // restaient dans l'ancienne langue jusqu'à la prochaine
    // reconstruction. Mise à jour en place (pas de
    // reconstruction : le focus clavier d'une pastille survit),
    // tag relu sur le Tag du bouton.
    private void RafraichirNomsPastillesUIA()
    {
        if (_tagsPanel == null) return;
        foreach (UIElement enfant in _tagsPanel.Children)
        {
            if (enfant is Border { Child: Panel ligne })
            {
                foreach (UIElement element in ligne.Children)
                {
                    if (element is Controls.Button bouton)
                    {
                        string libelle = TexteRetirerTag(bouton.Tag as string);
                        bouton.ToolTip = libelle;
                        AutomationProperties.SetName(bouton, libelle);
                    }
                }
            }
        }
    }

    // Libellé « retirer ce tag » localisé (infobulle + nom
    // UIA du bouton X) : langue héritée, repli anglais
    // (StringTable, Langues.cs).
    private string TexteRetirerTag(string? tag)
        => string.Format(CultureInfo.InvariantCulture,
            StringTable.Get("TagBox_RemoveTag", "Remove \u201c{0}\u201d", null, Language.IetfLanguageTag),
            TextePastille(tag));

    private Border BuildTagPill(string? tag, Brush fond, Brush texte, double espacement)
    {
        Border pill = new()
        {
            Background = fond,
            CornerRadius = TagCornerRadius,
            Padding = new Thickness(8, 2, 4, 2),
            Margin = new Thickness(0, 2, espacement, 2),
            VerticalAlignment = VerticalAlignment.Center,
            // Focalisable au clavier ; le style porte la bordure de
            // focus (trigger IsKeyboardFocused, ressource TagPillStyle).
            // IsTabStop démarre faux : ActualiserTabStopsPastilles
            // désigne l'unique arrêt Tab après construction.
            Focusable = true,
            Style = PillStyle()
        };
        KeyboardNavigation.SetIsTabStop(pill, false);

        StackPanel ligne = new()
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        string texteAffiche = TextePastille(tag);
        Controls.TextBlock libelle = new()
        {
            // Texte plafonné (v59, lot 2C, voir TextePastille) : un tag
            // géant ajouté en direct ne doit pas geler la mesure de la
            // pastille. Le bouton X garde le vrai tag. Largeur bornée +
            // ellipse : sans borne, un tag de 1024 caractères donne une
            // pastille plus large que le panneau, rognée par le
            // défilement horizontal désactivé — son X devenait
            // inatteignable à la souris. Le texte complet reste lisible
            // en info-bulle (texte assaini, comme l'affichage).
            Text = texteAffiche,
            Foreground = texte,
            VerticalAlignment = VerticalAlignment.Center,
            MaxWidth = 320,
            TextTrimming = TextTrimming.CharacterEllipsis,
            ToolTip = texteAffiche.Length > 0 ? texteAffiche : null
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
        // Libellé « retirer » calculé une seule fois par
        // pastille (lot 261, B2) : StringTable.Get +
        // string.Format à chaque appel, doublés pour
        // l'info-bulle et le nom UIA — 5 000 pastilles au
        // plafond de rendu.
        string texteRetirer = TexteRetirerTag(tag);
        Controls.Button boutonX = new()
        {
            Width = 18,
            Height = 18,
            Margin = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Focusable = false,
            Cursor = Cursors.Hand,
            Tag = tag,
            ToolTip = texteRetirer,
            Template = RemoveButtonTemplate(),
            Content = croix
        };
        // Nom UIA du X : le contenu « × » seul s'annonçait « ×,
        // bouton » sans dire quel tag part ; le libellé nomme le
        // tag.
        AutomationProperties.SetName(boutonX, texteRetirer);
        boutonX.Click += RemoveButton_Click;
        ligne.Children.Add(boutonX);

        // Nom UIA de la pastille : focalisée au clavier, elle
        // s'annonce par son tag (le X garde son propre libellé «
        // retirer »).
        AutomationProperties.SetName(pill, texteAffiche);
        pill.PreviewKeyDown += Pastille_PreviewKeyDown;
        pill.PreviewTextInput += Pastille_PreviewTextInput;
        pill.GotKeyboardFocus += Pastille_GotKeyboardFocus;

        pill.Child = ligne;
        return pill;
    }

    private void RemoveButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Controls.Button bouton)
        {
            // Tag null (Tags.Add hostile) : le X retire la première
            // entrée null — sans ce cas, la pastille vide était
            // impossible à enlever à la souris.
            object? tagBrut = bouton.Tag;
            var collection = Tags;

            // Retrait différé d'un tick Dispatcher (UIA-13, L1) :
            // ButtonBase lève l'événement d'automatisation Invoked
            // APRÈS les handlers Click ; un retrait synchrone
            // déconnectait le peer du bouton avant cette levée, et
            // le cœur UIA re-marchait l'arbre des providers pour
            // situer un provider disparu (coût Invoke-spécifique
            // prouvé aux journaux 193-194 : pompe1 520 ms contre
            // 21 ms retrait par code et 42 ms Invoke non
            // focalisé). Différé à priorité Normal — avant Render,
            // donc retrait visible dans la même frame que le
            // clic ; avant Input, donc un second clic ne peut pas
            // viser une pastille périmée — le retrait part après
            // la levée Invoked, sur un peer encore connecté.
            // Changements observables (signalés à Samuel le
            // 2026-12-10) : retrait un tick après le clic (même
            // frame) ; une exception d'un handler consommateur
            // TagRemoved/TagsChanged part vers le Dispatcher au
            // lieu de l'appelant Invoke (au clic souris, c'est
            // déjà le Dispatcher) ; ordre Invoked avant Value.
            // Gardes : collection remplacée entre le clic et le
            // tick = retrait abandonné (la pastille cliquée
            // n'existe plus ; ne pas retirer un homonyme de la
            // nouvelle collection) ; tag déjà retiré = Remove
            // sans effet (idempotent, double clic) ; contrôle
            // déchargé = retrait quand même (intention du clic,
            // resynchronisation au Loaded comme toute mutation
            // hors arbre) mais aucun focus sur un contrôle
            // détaché.
            void Retirer()
            {
                if (!ReferenceEquals(Tags, collection)) return;
                if (tagBrut is string tag) RemoveTagCore(tag);
                else Tags?.Remove(null!);
                // Le focus revient au champ de saisie, pour
                // enchaîner avec un autre tag sans re-cliquer.
                if (IsLoaded) _inputBox?.Focus();
            }

            // Dispatcher en arrêt (fermeture en cours) : repli
            // synchrone, le comportement d'avant L1.
            try { Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(Retirer)); }
            catch (Exception) { Retirer(); }
        }
    }

    // ---- Navigation clavier des pastilles ----

    // Style d'une pastille : ressource XAML TagPillStyle du
    // dictionnaire TagBoxCustom.xaml (bordure 1 px réservée,
    // transparente au repos ; trigger IsKeyboardFocused ->
    // FocusedBorderBrush, repli BorderBrush, comme le bouton
    // du FilePicker). Résolu une fois par instance en
    // multi-source (ResoudreRessourcePastille) ; repli code
    // identique si un style consommateur retire la ressource
    // (même patron que RemoveButtonTemplate).
    private Style PillStyle()
    {
        if (_pillStyle != null) return _pillStyle;
        Style? styleTrouve = ResoudreRessourcePastille("TagPillStyle") as Style;
        if (styleTrouve != null)
        {
            _pillStyle = styleTrouve;
            return styleTrouve;
        }
        Style style = new(typeof(Border));
        style.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Border.BorderBrushProperty, Media.Brushes.Transparent));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        Trigger trigger = new() { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        MultiBinding multi = new() { Converter = FirstNonNullConverter };
        multi.Bindings.Add(new Binding(nameof(FocusedBorderBrush))
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(TagBoxCustom), 1)
        });
        multi.Bindings.Add(new Binding(nameof(BorderBrush))
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(TagBoxCustom), 1)
        });
        trigger.Setters.Add(new Setter(Border.BorderBrushProperty, multi));
        style.Triggers.Add(trigger);
        _pillStyle = style;
        return style;
    }

    // Résolution multi-source des ressources pastille :
    // TryFindResource depuis le contrôle seul ne voit pas une
    // clé string d'un dictionnaire de thème (Generic.xaml) hors
    // arbre logique ou sans fusion Generic dans Application —
    // SystemResources ne sert que les clés Type/ResourceKey
    // (cause racine prouvée TPL-13/16, voir ColorPickerCustom).
    // Sans les sources suivantes, le repli code était pris en
    // silence chez tout consommateur ThemeInfo seul. Ordre :
    // arbre (priorité aux surcharges consommateur Application /
    // fenêtre), panneau des pastilles (dans le template),
    // ressources du template appliqué, puis style de thème par
    // clé Type (ressources du style et de son template, en
    // suivant BasedOn) — y compris avec un template
    // consommateur. Garde : une ressource différée consommatrice
    // qui lève à sa réalisation = source suivante, jamais une
    // exception pendant OnApplyTemplate/RebuildTags.
    private object? ResoudreRessourcePastille(string cle)
    {
        // Marche Contains sans trace d'abord : TryFindResource
        // traçait « Resource not found » à chaque instance (clé
        // string de thème invisible à TryFindResource) avant les
        // sondes Contains ci-dessous. La marche garde la priorité
        // arbre/application du consommateur ; le TryFindResource
        // final ne sert que les portées exotiques et ne trace qu'en
        // vrai échec (repli code).
        object? trouvee = RessourceTraceHelper.ChercherSansTrace(this, cle)
            ?? (_tagsPanel != null
                ? RessourceTraceHelper.ChercherSansTrace(_tagsPanel, cle)
                : null);
        if (trouvee == null && Template?.Resources is ResourceDictionary ressources
            && ressources.Contains(cle))
        {
            trouvee = ressources[cle];
        }
        trouvee ??= RessourceStyleTheme(cle);
        if (trouvee == null)
        {
            try { trouvee = TryFindResource(cle); }
            catch { trouvee = null; }
        }
        return trouvee;
    }

    private object? RessourceStyleTheme(string cle)
    {
        Style? style;
        try
        {
            style = TryFindResource(typeof(TagBoxCustom)) as Style;
        }
        catch
        {
            return null;
        }
        while (style != null)
        {
            if (style.Resources.Contains(cle)) return style.Resources[cle];
            foreach (SetterBase sb in style.Setters)
            {
                if (sb is Setter setter
                    && setter.Property == Controls.Control.TemplateProperty
                    && setter.Value is Controls.ControlTemplate tpl
                    && tpl.Resources.Contains(cle))
                {
                    return tpl.Resources[cle];
                }
            }
            style = style.BasedOn;
        }
        return null;
    }

    // Nombre de pastilles rendues (enfants du panneau hors
    // champ de saisie, toujours dernier).
    private int NombrePastilles()
    {
        if (_tagsPanel == null) return 0;
        int nombre = 0;
        foreach (UIElement enfant in _tagsPanel.Children)
            if (enfant != _inputBox) nombre++;
        return nombre;
    }

    // Roving tabindex : exactement une pastille IsTabStop vrai
    // quand il y a des pastilles — la dernière focalisée
    // (_indexPastilleTabStop), bornée, sinon la première. Les
    // autres restent focalisables par flèches (Focusable vrai,
    // IsTabStop faux).
    private void ActualiserTabStopsPastilles()
    {
        if (_tagsPanel == null) return;
        int nombre = NombrePastilles();
        int cible = nombre == 0 ? -1 : Compat.Borner(_indexPastilleTabStop, 0, nombre - 1);
        _indexPastilleTabStop = cible;
        int i = 0;
        foreach (UIElement enfant in _tagsPanel.Children)
        {
            if (enfant == _inputBox) continue;
            if (enfant is Border pill)
                KeyboardNavigation.SetIsTabStop(pill, i == cible);
            i++;
        }
    }

    // Index de la pastille qui a le focus clavier, -1 si le
    // focus est au champ, au contrôle ou ailleurs.
    private int IndexPastilleFocalisee()
    {
        if (_tagsPanel == null) return -1;
        int i = 0;
        foreach (UIElement enfant in _tagsPanel.Children)
        {
            if (enfant == _inputBox) continue;
            if (enfant is Border pill && pill.IsKeyboardFocused) return i;
            i++;
        }
        return -1;
    }

    // Focalise la pastille d'index donné (roving : elle
    // devient l'arrêt Tab) et la ramène dans la zone visible.
    private void FocaliserPastille(int index)
    {
        if (_tagsPanel == null) return;
        int i = 0;
        foreach (UIElement enfant in _tagsPanel.Children)
        {
            if (enfant == _inputBox) continue;
            if (i == index && enfant is Border pill)
            {
                _indexPastilleTabStop = index;
                ActualiserTabStopsPastilles();
                pill.Focus();
                pill.BringIntoView();
                return;
            }
            i++;
        }
    }

    // Focalise le champ de saisie avec le curseur à la
    // position donnée (0 = début, pour revenir aux pastilles
    // d'une flèche ; fin = continuer la frappe).
    private void FocaliserSaisie(int curseur)
    {
        if (_inputBox == null) return;
        _inputBox.Focus();
        _inputBox.CaretIndex = Compat.Borner(curseur, 0, _inputBox.Text.Length);
    }

    // Après un changement de collection ou un rebuild : si une
    // pastille avait le focus avant (focusAvant >= 0), le focus
    // y revient — même pastille si elle a survécu (ajout,
    // déplacement), voisine bornée si elle a été retirée ou
    // remplacée (suivante, sinon précédente), champ de saisie
    // s'il ne reste aucun tag. Sans focus pastille avant, rien
    // ne bouge : la frappe en cours dans le champ n'est jamais
    // interrompue.
    private void RestaurerFocusPastille(int focusAvant)
    {
        if (focusAvant < 0) return;
        int nombre = NombrePastilles();
        if (nombre == 0)
        {
            FocaliserSaisie(_inputBox?.Text.Length ?? 0);
            return;
        }
        int focalisee = IndexPastilleFocalisee();
        if (focalisee >= 0)
        {
            _indexPastilleTabStop = focalisee;
            ActualiserTabStopsPastilles();
            return;
        }
        FocaliserPastille(Compat.Borner(focusAvant, 0, nombre - 1));
    }

    // Retire le tag de la pastille focalisée (Suppr /
    // Backspace, v59 D18). RemoveAt, pas RemoveTag par
    // valeur : avec des doublons, c'est la pastille
    // focalisée qui part, pas la première occurrence. Le
    // refocus (voisine ou champ) est fait par
    // SynchroniserPastilles / RebuildTags via
    // RestaurerFocusPastille.
    private void RetirerPastilleAuClavier(int index)
    {
        if (Tags == null || index < 0 || index >= Tags.Count) return;
        Tags.RemoveAt(index);
    }

    // La pastille focalisée devient l'arrêt Tab (roving).
    private void Pastille_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is Border pill && _tagsPanel != null)
        {
            // Index compté comme NombrePastilles (enfants hors
            // champ), pas l'index brut du panneau.
            int index = -1;
            int i = 0;
            foreach (UIElement enfant in _tagsPanel.Children)
            {
                if (enfant == _inputBox) continue;
                if (ReferenceEquals(enfant, pill)) { index = i; break; }
                i++;
            }
            if (index >= 0)
            {
                _indexPastilleTabStop = index;
                ActualiserTabStopsPastilles();
            }
        }
    }

    // Clavier sur une pastille focalisée : flèches = pastille
    // précédente / suivante (suivante depuis la dernière =
    // retour au champ, curseur en début) ; Suppr / Backspace =
    // retirer le tag ; Entrée / F2 / Échap = retour au champ
    // (curseur en fin). En RightToLeft, gauche et droite sont
    // inversées (le sens visuel suit l'ordre des pastilles).
    private void Pastille_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not Border pill || _tagsPanel == null) return;
        int index = _tagsPanel.Children.IndexOf(pill);
        if (index < 0) return;
        bool rtl = FlowDirection == FlowDirection.RightToLeft;
        Key precedent = rtl ? Key.Right : Key.Left;
        Key suivant = rtl ? Key.Left : Key.Right;
        if (e.Key == precedent)
        {
            if (index > 0) FocaliserPastille(index - 1);
            e.Handled = true;
        }
        else if (e.Key == suivant)
        {
            if (index < NombrePastilles() - 1) FocaliserPastille(index + 1);
            else FocaliserSaisie(0);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete || e.Key == Key.Back)
        {
            e.Handled = true;
            RetirerPastilleAuClavier(index);
        }
        else if (e.Key == Key.Return || e.Key == Key.F2 || e.Key == Key.Escape)
        {
            e.Handled = true;
            FocaliserSaisie(_inputBox?.Text.Length ?? 0);
        }
    }

    // Frappe imprimable sur une pastille focalisée : retour au
    // champ et le caractère est tapé (à la sélection courante du
    // champ, comme une vraie frappe) ; virgule / point-virgule
    // valident le tag en cours, comme tapés dans le champ. Un
    // caractère de contrôle ou un dépassement de MaxLength ne
    // fait que redonner le focus au champ.
    private void Pastille_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (_inputBox == null) return;
        string texte = e.Text ?? string.Empty;
        if (texte.Length == 0) return;
        e.Handled = true;
        string actuel = _inputBox.Text ?? string.Empty;
        int debut = Compat.Borner(_inputBox.SelectionStart, 0, actuel.Length);
        int longueur = Compat.Borner(_inputBox.SelectionLength, 0, actuel.Length - debut);
        _inputBox.Focus();
        foreach (char ch in texte)
            if (char.IsControl(ch)) return;
        if (texte == "," || texte == ";")
        {
            int ajoutes = AddTagsFromTextCore(actuel);
            if (ajoutes > 0)
                _inputBox.Text = string.Empty;
            return;
        }
        int max = _inputBox.MaxLength > 0 ? _inputBox.MaxLength : int.MaxValue;
        if (actuel.Length - longueur + texte.Length > max) return;
        // Composition multi-caractères avec séparateur : même
        // découpage que dans le champ.
        if (texte.Length > 1 && (texte.IndexOf(',') >= 0 || texte.IndexOf(';') >= 0))
        {
            string complet = actuel.Substring(0, debut) + texte + actuel.Substring(debut + longueur);
            ValiderSegmentsSaisie(complet, actuel.Length - (debut + longueur));
            return;
        }
        _inputBox.Text = actuel.Substring(0, debut) + texte + actuel.Substring(debut + longueur);
        _inputBox.CaretIndex = debut + texte.Length;
    }

    #endregion

    #region Champ de saisie : clavier + watermark

    // Entrée : le texte devient un (ou plusieurs) tag(s) ; la
    // virgule et le point-virgule sont gérés en PreviewTextInput
    // (caractère tapé, voir plus bas). Géré en PreviewKeyDown
    // (RA4.3) : on devance le TextBox interne avant qu'il insère
    // le retour — sinon le caractère apparaîtrait dans le champ.
    // Le champ se vide seulement si au moins un tag a été ajouté
    // (sinon le texte reste, pour corriger un doublon ou
    // attendre de la place sous MaxTags). Backspace sur champ
    // vide : enlève le dernier tag (le TextBox de base ne fait
    // rien sur un champ vide, donc pas de double action — mais
    // on reste en Preview pour être sûr de passer avant).
    // Composition IME en cours : pendant une composition
    // (japonais, chinois, coréen, touches mortes), Entrée
    // confirme la conversion et Backspace édite la composition —
    // nos validations ne doivent pas les intercepter, sinon le
    // texte composé est perdu et un tag prématuré part. Suivi
    // par les événements de composition du champ (début :
    // PreviewTextInputStart ; validation ou annulation :
    // TextInput ; perte de focus : remise à faux en
    // ceinture-bretelles).
    private bool _compositionEnCours;
    private bool _traitementSeparateurs;

    private void InputBox_PreviewTextInputStart(object sender, TextCompositionEventArgs e)
        => _compositionEnCours = true;

    private void InputBox_TextInput(object sender, TextCompositionEventArgs e)
        => _compositionEnCours = false;

    private void InputBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        => _compositionEnCours = false;

    private void InputBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_inputBox == null) return;
        if (_compositionEnCours) return;

        if (e.Key == Key.Return)
        {
            int ajoutes = AddTagsFromTextCore(_inputBox.Text);
            if (ajoutes > 0)
                _inputBox.Text = string.Empty;
            // La nouvelle pastille peut pousser le champ sous le
            // pli (hauteur fixe) : le ramener en vue.
            FocaliserSaisieVisible();
            e.Handled = true;
        }
        else if (e.Key == Key.Back
            && string.IsNullOrEmpty(_inputBox.Text)
            && Tags != null && Tags.Count > 0)
        {
            RemoveTagCore(Tags[Tags.Count - 1]);
            e.Handled = true;
        }
        else if (e.Key == (FlowDirection == FlowDirection.RightToLeft ? Key.Right : Key.Left)
            && _inputBox.SelectionLength == 0 && _inputBox.CaretIndex == 0
            && NombrePastilles() > 0)
        {
            // Vers les pastilles : curseur en début de champ (champ vide
            // compris) et pas de sélection à replier — la flèche «
            // précédent » focalise la dernière pastille au lieu de ne
            // rien faire. En RightToLeft, c'est la flèche droite.
            FocaliserPastille(NombrePastilles() - 1);
            e.Handled = true;
        }
    }

    // Virgule et point-virgule tapés : valident le tag en
    // cours. Branché sur le caractère réellement tapé
    // (PreviewTextInput), pas sur la touche physique : sur un
    // clavier AZERTY, la touche OemSemicolon produit « m » et
    // le point-virgule vient d'une autre touche — devancer
    // par le caractère marche sur toutes les dispositions
    // (v58, W8, pour le point-virgule ; audit v59 pour la
    // virgule, auparavant sur Key.OemComma : Maj+virgule
    // produit « < » (QWERTY) ou « ? » (AZERTY), que l'ancien
    // handler avalait en créant un tag au lieu de taper le
    // caractère).
    private void InputBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (_inputBox == null) return;
        // Branché sur le TagBox (tunnel, voir OnApplyTemplate) :
        // seules les frappes destinées au champ valident un tag ici
        // — celles des pastilles passent par
        // Pastille_PreviewTextInput. La garde lit OriginalSource,
        // jamais Source : FrameworkElement.AdjustEventSource
        // remplace Source par l'élément courant quand la source
        // n'est pas son descendant LOGIQUE — le champ vit dans le
        // template (descendant visuel seulement), donc au nœud
        // TagBox Source vaut le TagBox et la garde sur Source
        // rejetait toutes les frappes. OriginalSource n'est jamais
        // ajusté.
        if (!ReferenceEquals(e.OriginalSource, _inputBox)) return;
        // Composition IME encore en cours : laisser passer.
        // TextComposition.Stage est interne à WPF ; le signal
        // public équivalent est CompositionText non vide
        // (CompleteComposition déplace le texte composé vers
        // Text avant de lever PreviewTextInput, sources WPF) :
        // un séparateur validé par un IME qui compose chaque
        // frappe valide donc le tag comme une frappe ordinaire.
        if (e.TextComposition is { CompositionText.Length: > 0 }) return;
        if (e.Text == ";" || e.Text == ",")
        {
            int ajoutes = AddTagsFromTextCore(_inputBox.Text);
            if (ajoutes > 0)
                _inputBox.Text = string.Empty;
            e.Handled = true;
            return;
        }
        // Composition multi-caractères contenant un séparateur : un
        // IME qui valide une phrase, la dictée ou un clavier virtuel
        // livrent « abc, » en une seule composition — l'égalité
        // stricte ci-dessus laissait la virgule entrer dans le champ
        // sans créer de tag, alors que le collage du même texte
        // découpait immédiatement. Même découpage ici : segments
        // complets validés, reste après le dernier séparateur gardé
        // dans le champ.
        if (e.Text.Length > 1 && (e.Text.IndexOf(',') >= 0 || e.Text.IndexOf(';') >= 0))
        {
            string actuel = _inputBox.Text ?? string.Empty;
            int debut = Compat.Borner(_inputBox.SelectionStart, 0, actuel.Length);
            int longueur = Compat.Borner(_inputBox.SelectionLength, 0, actuel.Length - debut);
            string complet = actuel.Substring(0, debut) + e.Text + actuel.Substring(debut + longueur);
            ValiderSegmentsSaisie(complet, actuel.Length - (debut + longueur));
            e.Handled = true;
        }
    }

    // Découpe un texte de saisie complet sur le dernier
    // séparateur : tout ce qui précède est validé segment
    // par segment (refusés conservés dans le champ, joints
    // par « , », comme le collage), le reste après le
    // dernier séparateur devient le nouveau texte du
    // champ. longueurApres = caractères après le point
    // d'insertion, pour replacer le curseur à la fin du
    // reste inséré.
    private void ValiderSegmentsSaisie(string texteComplet, int longueurApres)
    {
        if (_inputBox == null) return;
        int dernier = Math.Max(texteComplet.LastIndexOf(','), texteComplet.LastIndexOf(';'));
        if (dernier < 0) return;
        string aValider = texteComplet.Substring(0, dernier);
        string reste = texteComplet.Substring(dernier + 1);
        var refuses = new List<string>();
        _suspensionsRebuild++;
        try
        {
            foreach (string morceau in aValider.Split(',', ';'))
            {
                string candidat = morceau.Trim();
                if (candidat.Length == 0) continue;
                if (candidat.Length > LongueurMaxTag || !TryAddTagCore(candidat))
                    refuses.Add(candidat);
            }
        }
        finally
        {
            _suspensionsRebuild--;
            if (_suspensionsRebuild == 0 && _rebuildEnAttente)
            {
                _rebuildEnAttente = false;
                TerminerLotPastilles();
            }
        }
        string nouveauTexte = refuses.Count > 0
            ? string.Join(", ", refuses) + ", " + reste
            : reste;
        _traitementSeparateurs = true;
        try
        {
            _inputBox.Text = nouveauTexte;
            _inputBox.CaretIndex = Compat.Borner(nouveauTexte.Length - longueurApres, 0, nouveauTexte.Length);
        }
        finally
        {
            _traitementSeparateurs = false;
        }
        RefreshWatermark();
    }

    // Le texte a changé (tapé, collé, effacé) : le watermark
    // apparaît / disparaît. Pose directe introduisant un
    // séparateur (re-vérification 2026-12-06, TPL-10 :
    // ValuePattern.SetValue UIA sur le champ interne ne
    // lève ni PreviewTextInput ni Pasting) : même
    // découpage. Le changement doit avoir INTRODUIT le
    // séparateur — taper après des refusés conservés dans
    // le champ ne revalide pas leurs segments.
    private void InputBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
    {
        RefreshWatermark();
        if (_traitementSeparateurs || _compositionEnCours || _inputBox == null) return;
        string texte = _inputBox.Text ?? string.Empty;
        if (texte.IndexOf(',') < 0 && texte.IndexOf(';') < 0) return;
        foreach (Controls.TextChange changement in e.Changes)
        {
            if (changement.AddedLength <= 0) continue;
            int debut = Compat.Borner(changement.Offset, 0, texte.Length);
            int longueur = Compat.Borner(changement.AddedLength, 0, texte.Length - debut);
            string ajoute = texte.Substring(debut, longueur);
            if (ajoute.IndexOf(',') >= 0 || ajoute.IndexOf(';') >= 0)
            {
                ValiderSegmentsSaisie(texte, 0);
                return;
            }
        }
    }

    // Collage : si le texte qui résulterait du collage contient
    // un séparateur (virgule, point-virgule, tabulation, retour
    // de ligne — le cas Excel), on le convertit tout de suite en
    // tags au lieu de le laisser entrer tel quel : un TextBox
    // mono-ligne détruirait les retours et les tabulations, et
    // les morceaux fusionneraient. Les morceaux refusés
    // (doublons, MaxTags) restent dans le champ, joints par «,
    // », pour être corrigés — même philosophie que le texte qui
    // reste quand Entrée refuse un tag. Sans séparateur, le
    // collage ordinaire suit son cours. CHANGEMENT DE
    // COMPORTEMENT : coller « a, b » crée les tags immédiatement
    // (avant : le texte entrait dans le champ et Entrée le
    // découpait).
    private void InputBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (_inputBox == null) return;
        // Presse-papiers hostile ou occupé : GetDataPresent/GetData
        // peuvent lever (COM CLIPBRD_E_CANT_OPEN, rendu différé qui
        // échoue, DataObject consommateur qui lève) — sans garde,
        // l'exception remonte de la commande Coller et plante
        // l'hôte. Collage refusé proprement à la place.
        bool present;
        string colle;
        try
        {
            // Excel ne propose pas toujours UnicodeText en
            // premier format : repli sur Text (rapport Samuel
            // 2026-12-16, collage Excel sans effet).
            present = e.SourceDataObject.GetDataPresent(DataFormats.UnicodeText);
            colle = present
                ? e.SourceDataObject.GetData(DataFormats.UnicodeText) as string ?? string.Empty
                : string.Empty;
            if (!present || colle.Length == 0)
            {
                present = e.SourceDataObject.GetDataPresent(DataFormats.Text);
                colle = present
                    ? e.SourceDataObject.GetData(DataFormats.Text) as string ?? string.Empty
                    : string.Empty;
            }
        }
        catch (Exception)
        {
            e.CancelCommand();
            return;
        }
        if (!present) return;
        string actuel = _inputBox.Text ?? string.Empty;
        int debut = Compat.Borner(_inputBox.SelectionStart, 0, actuel.Length);
        int longueurSelection = Compat.Borner(_inputBox.SelectionLength, 0, actuel.Length - debut);
        // Bornage avant allocation : le candidat (actuel[0..debut) +
        // colle + actuel[debut+longueurSelection..]) n'est jamais
        // matérialisé — séparateur cherché segment par segment,
        // morceaux bornés par MorceauxCollage. Sémantique du lot 2C
        // inchangée (1000 ajouts / 10000 morceaux / 5000 total /
        // 1024 caractères / refusés bornés).
        if (!ContientSeparateurCollage(actuel, colle, debut, longueurSelection)) return;

        var refuses = new List<string>();
        _suspensionsRebuild++;
        try
        {
            // Plafonds du lot : au plus PlafondAjoutsParLot ajouts,
            // PlafondMorceauxParLot morceaux examinés, et les refusés
            // remis dans le champ sont bornés eux aussi (1000 morceaux,
            // PlafondCaracteresRefuses caractères au total) — au-delà,
            // le reste du collage est ignoré plutôt que de remplir le
            // champ d'un texte géant ou de construire des milliers de
            // pastilles. Un morceau de plus de LongueurMaxTag caractères
            // serait refusé par TryAddTag de toute façon : il n'est
            // matérialisé que s'il peut entrer dans les refusés bornés
            // (Texte est null au-delà de PlafondCaracteresRefuses, et le
            // garde ci-dessous casse avant de l'ajouter).
            int ajoutes = 0;
            int caracteresRefuses = 0;
            foreach ((string? texteMorceau, int longueurRognee) in MorceauxCollage(actuel, colle, debut, longueurSelection, PlafondMorceauxParLot))
            {
                if (ajoutes >= PlafondAjoutsParLot || refuses.Count >= PlafondAjoutsParLot) break;
                if (longueurRognee == 0) continue;
                if (longueurRognee <= LongueurMaxTag && TryAddTagCore(texteMorceau))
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
                TerminerLotPastilles();
            }
        }
        e.CancelCommand();
        _traitementSeparateurs = true;
        try
        {
            _inputBox.Text = string.Join(", ", refuses);
            _inputBox.CaretIndex = _inputBox.Text.Length;
        }
        finally
        {
            _traitementSeparateurs = false;
        }
        RefreshWatermark();
        // Collage Excel : les pastilles ajoutées peuvent pousser
        // le champ sous le pli — focus gardé, champ ramené en
        // vue, prêt pour le collage ou la frappe suivante.
        FocaliserSaisieVisible();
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

    // Gel anti-oscillation : si, à largeur de panneau égale, la
    // cible alterne A/B/A (deux mesures qui se renvoient la
    // balle, ex. : scrollbar qui clignote), on fige la plus
    // petite des deux — celle qui tient sur la ligne — jusqu'à
    // ce que le panneau change vraiment de largeur ou que les
    // pastilles soient reconstruites. Le Dispatcher ne peut plus
    // être saturé par une boucle de layout.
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
/// motif Value sur les tags joints par « , » (au plus 5000
/// tags, chacun plafonné et assaini comme sur sa pastille —
/// audit v59). SetValue remplace les tags par ceux de la
/// valeur (séparateurs « , », « ; », tabulations et retours
/// de ligne, plafonds du collage), en passant par TryAddTag :
/// les règles du contrôle (doublons, MaxTags) s'appliquent
/// comme à la frappe.
/// </summary>
public class TagBoxCustomAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
{
    /// <summary>Crée le peer pour le TagBox donné.</summary>
    public TagBoxCustomAutomationPeer(TagBoxCustom owner) : base(owner)
    {
        owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
    }

    // Retour arrière du levier A (lot 262, rapport coûts
    // anomalies) : le seuil grand volume du lot 261
    // (un seul ChildrenInvalidated au lieu d'InvalidatePeer
    // au-delà de 1 000 enfants) est RÉFUTÉ par la mesure
    // sous auditeur réel (journal local Samuel 2026-12-12
    // 21 h 16, Release) : SEC-39 43 291 -> 89 689 ms
    // jugées (+107 %, segments ~22,2 s contre ~10,7 s),
    // VAL-08 5 257 -> 5 913 ms, VAL-57 neutre à facteur
    // égal. Mécanisme : la marche UpdateSubtree part du
    // layout (fireAutomationEvents) indépendamment
    // d'InvalidatePeer — retirer l'invalidation ne retire
    // aucune marche — et le ChildrenInvalidated ajoute une
    // relecture client complète par-dessus (+100 001
    // enfants matérialisés par segment). Aucun segment ne
    // gagne, aucun seuil ne rend le levier bénéfique
    // (coût linéaire en n). Régime restauré : sans
    // auditeur, marquage paresseux ChildrenValid=false
    // seul (push 259, CI inchangé) ; avec auditeur,
    // InvalidatePeer() d'origine. Le prix restant sous
    // auditeur (~107 µs/item/mutation) est celui du
    // contrat d'exposition liste fermée (VAL-65 B),
    // décision Samuel — pas un levier librairie.

    private static readonly System.Reflection.PropertyInfo? ProprieteEnfantsValides =
        typeof(AutomationPeer).GetProperty("ChildrenValid",
            System.Reflection.BindingFlags.NonPublic
            | System.Reflection.BindingFlags.Instance);

    // Marque les enfants invalides sans poster de marche ;
    // vrai si le marquage a réussi (la prochaine lecture
    // synchrone reconstruit, fraîche dans tous les cas).
    private bool EssayerMarquerEnfantsInvalides()
    {
        try
        {
            if (ProprieteEnfantsValides?.CanWrite == true)
            {
                ProprieteEnfantsValides.SetValue(this, false);
                return true;
            }
        }
        catch { /* Propriété illisible : repli appelant. */ }
        return false;
    }

    // Invalidation paresseuse sans marche client (push
    // 259, coalescence SEC-39/VAL-08) : ChildrenValid
    // =false seulement ; la prochaine lecture client
    // reconstruit les pastilles. Repli InvalidatePeer si
    // la propriété interne est illisible.
    internal void MarquerEnfantsInvalidesSansMarche()
    {
        if (EssayerMarquerEnfantsInvalides()) return;
        try { InvalidatePeer(); }
        catch { /* Au mieux : la prochaine lecture relit. */ }
    }

    // Point d'entrée d'InvaliderPeerUIA du contrôle
    // (changement de collection, remplacement UIA) :
    // sans auditeur, marquage paresseux (push 259) ;
    // avec auditeur, InvalidatePeer() d'origine, quel
    // que soit le volume (retour arrière lot 262
    // ci-dessus).
    internal void InvaliderPeerSelonAuditeurUIA(bool auditeurStructure)
    {
        if (!auditeurStructure)
        {
            MarquerEnfantsInvalidesSansMarche();
            return;
        }
        InvalidatePeer();
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA — un handler qui lève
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

    // Badge en ItemStatus :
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
        try { texte = (Owner as TagBoxCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        bool ancienReadOnly = !(bool)e.OldValue;
        bool readOnly = IsReadOnly;
        if (ancienReadOnly == readOnly) return;
        UiaHelper.LeverProprieteConnecteeUia(this, ValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
    }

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
        string aide;
        try { aide = base.GetHelpTextCore(); }
        catch { aide = AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
        // Message de validation (ValidationState) : sans aide
        // posée par l'app, le message effectif est l'aide utile
        // pour un lecteur d'écran (canal HelpText, ItemStatus
        // reste au badge). Lecture gardée : un peer ne lève
        // jamais (TPL-05).
        if (string.IsNullOrEmpty(aide) && Owner is TagBoxCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }

    // Enfants visuels (audit UIA 2026-12-05, équipe D ;
    // UIA-13, round 5) : le champ de saisie (Edit + Text)
    // et les boutons × des pastilles (Invoke retire le
    // tag) doivent être atteignables au lecteur d'écran —
    // avec GetChildrenCore vide, retirer UN tag précis
    // était impossible en UIA (seule la réécriture
    // complète par Value restait). La marche visuelle
    // (CollecterPeersVisuels, miroir de
    // UIElementAutomationPeer.iterate des sources WPF)
    // s'arrête au premier peer de chaque branche : le
    // ScrollViewerCustom des pastilles (PART_TagsScroll) a
    // un peer, donc le champ et les pastilles sous lui
    // n'étaient jamais collectés comme enfants directs
    // (« champ de saisie absent des enfants UIA »).
    // Promotion : les enfants du peer ScrollViewer sont
    // splicés à sa place (même patron que la promotion
    // des enfants texte du RichTextBoxCustom) — champ,
    // pastilles et barres de défilement deviennent des
    // enfants directs du composite, dans l'ordre visuel.
    // Le champ est en plus ajouté explicitement s'il
    // manque (template consommateur sans ScrollViewer ou
    // promotion en échec) : un seul Edit de saisie, jamais
    // en double (dédupliqué par référence). GetChildrenCore
    // part pendant le layout (fireAutomationEvents, sans
    // filet) : il ne doit jamais lever.
    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var resultat = new List<AutomationPeer>();
        var vus = new HashSet<AutomationPeer>();
        try
        {
            foreach (AutomationPeer enfant in UiaHelper.CollecterPeersVisuels(Controle))
            {
                if (enfant is ScrollViewerAutomationPeer)
                {
                    try
                    {
                        List<AutomationPeer>? promus = enfant.GetChildren();
                        if (promus != null && promus.Count > 0)
                        {
                            foreach (AutomationPeer promu in promus)
                                if (vus.Add(promu)) resultat.Add(promu);
                            continue;
                        }
                    }
                    catch
                    {
                        // Promotion en échec : garder le peer
                        // ScrollViewer (ses enfants restent
                        // atteignables en descendant).
                    }
                }
                if (vus.Add(enfant)) resultat.Add(enfant);
            }
        }
        catch
        {
            // Filet layout : on rend ce qui a été collecté.
        }
        try
        {
            if (Controle.ChampSaisieUIA is UIElement champ
                && UIElementAutomationPeer.CreatePeerForElement(champ) is AutomationPeer peerChamp
                && vus.Add(peerChamp))
                resultat.Add(peerChamp);
        }
        catch
        {
            // Champ illisible : les enfants collectés restent.
        }
        List<AutomationPeer> enfants = UiaHelper.SansPastillesBadge(resultat);
        return enfants;
    }

    // Focus composite : OnGotKeyboardFocus transfère le
    // focus au champ de saisie, donc UIElement.Focus() rend
    // faux et le SetFocusCore de base levait « SetFocusFailed »
    // après un focus réussi. Le focus UIA va directement au
    // champ de saisie ; HasKeyboardFocus rapporte le focus
    // du composite (même convention que NumericUpDown).
    /// <inheritdoc/>
    protected override void SetFocusCore() => UiaHelper.FocaliserCible(Controle, Controle.ChampSaisieUIA);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Controle.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled;

    /// <inheritdoc/>
    public string Value => Controle.TexteValeurUIA();

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        // ArgumentNullException : null vidait tous les tags en
        // silence (parité TextBoxAutomationPeer.SetValue).
        Compat.ThrowIfNull(value);
        Controle.RemplacerTagsUIA(value);
    }
}
