// CustomObjectWPF — NumericUpDownCustom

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
/// Symboles des boutons +/− du NumericUpDownCustom. Comme Visibility
/// en WPF : des options prédéfinies, pas du texte libre.
/// Triangles (défaut), PlusMinus, Chevrons, Arrows. Les symboles sont
/// DESSINÉS (géométrie Path, 10 x 10 — nouveau v53, V3), pas des
/// caractères de police : avant, les glyphes de police ne rendaient
/// pas pareil d'une option à l'autre (le « - » ressemblait à un point,
/// les chevrons « ˄ » / « ˅ » étaient minuscules), le visuel ne
/// concordait pas d'un exemple à l'autre. Dessinés, les 4 options ont
/// exactement la même taille et la même épaisseur, quelle que soit la
/// police du système.
/// </summary>
public enum StepSymbols
{
    /// <summary>Triangles.</summary>
    Triangles,
    /// <summary>PlusMinus.</summary>
    PlusMinus,
    /// <summary>Chevrons.</summary>
    Chevrons,
    /// <summary>Arrows.</summary>
    Arrows
}

/// <summary>
/// Champ nombre avec boutons + / − (maintenir le bouton = répétition)
/// et molette de la souris. Value est un double (avec Increment = 1
/// par défaut, il se comporte comme un entier). Le texte est validé
/// à la sortie du champ ou sur Entrée : un texte non numérique
/// restaure la dernière valeur. Les flèches Haut/Bas du clavier
/// incrémentent / décrémentent aussi.
/// Template en XAML (Model/NumericUpDownCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_... sont
/// le contrat du template (voir [TemplatePart] ci-dessous) ; le
/// sous-template des boutons + / − y vit aussi en ressource
/// (NumericStepButtonTemplate).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_PrefixText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_ValueBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_SuffixText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_UpButton", Type = typeof(RepeatButton))]
[TemplatePart(Name = "PART_DownButton", Type = typeof(RepeatButton))]
[TemplatePart(Name = "PART_StepButtonBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_UpSymbol", Type = typeof(Path))]
[TemplatePart(Name = "PART_DownSymbol", Type = typeof(Path))]
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class NumericUpDownCustom : Control
{
    // Le template vit en XAML (Model/NumericUpDownCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur NumericUpDownCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static NumericUpDownCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(NumericUpDownCustom),
            new FrameworkPropertyMetadata(typeof(NumericUpDownCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(NumericUpDownCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(NumericUpDownCustom));
    }

    #region Dependency Properties

    // Validation des propriétés numériques : parité
    // RangeBase.IsValidDoubleValue — seuls les doubles finis
    // sont acceptés pour Value, Minimum et Maximum. Le moteur DP
    // lève ArgumentException quand ce callback rend faux, et la
    // valeur précédente est gardée (pose en code,
    // SetCurrentValue, XAML). Un Binding qui pousse NaN suit le
    // moteur natif (BindingExpression.TransferValue :
    // IsValidValue faux -> UnsetValue -> UseFallbackValue ->
    // valeur par défaut de la propriété, coercée à Minimum —
    // parité Slider de base, sources WPF ; VAL-49). Les
    // coercitions (CoerceValue, CoerceMinimum, CoerceMaximum)
    // restent le filet pour l'ordre des bornes finies ; leurs
    // branches NaN/infini deviennent inatteignables par les
    // poses normales.
    private static bool EstNombreFini(object value) =>
        value is double d && Compat.EstFini(d);

    /// <summary>
    /// Valeur courante. Bornée entre Minimum et Maximum, bindable
    /// dans les deux sens par défaut (nouveau v56 : avant, il
    /// fallait écrire Mode=TwoWay, sinon les boutons, la molette
    /// et la saisie ne mettaient pas la source à jour — même
    /// défaut que Rating.Value, harmonisé RA5.8). Le bornage est
    /// fait par coercition : un Binding TwoWay survit aux
    /// dépassements (les poses internes utilisent SetCurrentValue).
    /// NaN et ±Infini sont refusés (validation DP, parité
    /// RangeBase, audit 2e ronde D13) : ArgumentException, la
    /// valeur précédente est gardée.
    /// En XAML : Value="{Binding Quantite}".
    /// En code : monNombre.Value = 42; double n = monNombre.Value;
    /// </summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(NumericUpDownCustom),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnValueChanged,
                CoerceValue),
            EstNombreFini);

    /// <summary>
    /// Valeur minimale. Défaut : 0. NaN et ±Infini sont refusés
    /// (validation DP, parité RangeBase, audit 2e ronde D13) :
    /// ArgumentException, la valeur précédente est gardée — il
    /// n'y a plus de borne ouverte ±Infini. Un Minimum fini
    /// au-dessus de Maximum remonte Maximum à Minimum (voir
    /// Maximum).
    /// </summary>
    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(
            nameof(Minimum),
            typeof(double),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(0.0, OnRangeChanged, CoerceMinimum),
            EstNombreFini);

    /// <summary>
    /// Valeur maximale. Défaut : 100. NaN et ±Infini sont refusés
    /// (validation DP, parité RangeBase, audit 2e ronde D13) :
    /// ArgumentException, la valeur précédente est gardée. Sous
    /// Minimum : remonté à Minimum (v58, W4 — avant, des bornes
    /// inversées faisaient renoncer le bornage et Value passait
    /// telle quelle).
    /// </summary>
    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum),
            typeof(double),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(100.0, OnRangeChanged, CoerceMaximum),
            EstNombreFini);

    /// <summary>
    /// Pas des boutons + / −, de la molette et des flèches. Défaut : 1.
    /// NaN / infini : ramené au défaut 1 en valeur effective
    /// (v58, W4 — avant, Increment NaN + flèche haut téléportait
    /// Value à 0 borné). Négatif et 0 sont respectés tels quels
    /// (sens inversé / immobile : le pas est la propriété de
    /// l'app, comme les pas du RangeSliderCustom).
    /// </summary>
    public static readonly DependencyProperty IncrementProperty =
        DependencyProperty.Register(
            nameof(Increment),
            typeof(double),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(1.0, OnIncrementChanged, CoerceIncrement));

    /// <summary>
    /// Format d'affichage de la valeur (ex. « 0.00 »). : "0.00" pour 2 décimales,
    /// "C2" pour un prix, "0' %'" pour un pourcentage). Null = nombre brut.
    /// C'est de l'affichage seulement : quand on tape, on tape le nombre
    /// brut (ex. : 9,99, pas 9,99 €). Un format invalide ne plante
    /// pas : le champ retombe sur le nombre brut. Plafond
    /// de sécurité : la valeur effective est tronquée
    /// à 256 caractères (la source d'un Binding garde sa valeur) ;
    /// un format légitime tient en quelques dizaines de caractères.
    /// </summary>
    public static readonly DependencyProperty FormatProperty =
        DependencyProperty.Register(
            nameof(Format),
            typeof(string),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnFormatChanged, CoerceFormat));

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom control) control.SyncTextFromValue();
    }

    // Plafond du format : 256 caractères. Un format venu de
    // données (Binding, JSON) de plusieurs mégaoctets serait
    // évalué par double.ToString à chaque synchronisation du
    // champ. La troncature garde le début du format (les formats
    // légitimes sont courts) ; un format tronqué reste un format
    // custom valide en pratique (.NET tolère même un littéral
    // coupé : il l'émet tel quel, borné), et si un format
    // invalide arrivait quand même, SyncTextFromValue retombe
    // sur le nombre brut — jamais de crash.
    internal const int LongueurMaxFormat = 256;

    // Plafonne un format (fonction pure, testée en console) : null
    // reste null, un format de 256 caractères ou moins est inchangé.
    internal static string? PlafonnerFormat(string? format) =>
        format == null || format.Length <= LongueurMaxFormat
            ? format
            : format.Substring(0, LongueurMaxFormat);

    private static object CoerceFormat(DependencyObject d, object baseValue) =>
        PlafonnerFormat(baseValue as string)!;

    /// <summary>
    /// Texte affiché AVANT le nombre (ex. « $ »). : "$", "≈"). Null (défaut) =
    /// rien. C'est de l'affichage seulement : quand on tape, on tape
    /// juste le nombre, le préfixe n'est pas dans le champ. Plafond
    /// de sécurité (v59, lot 3B) : la valeur effective est tronquée
    /// à 256 caractères, comme Format (la source d'un Binding garde
    /// sa valeur) ; un préfixe légitime tient en quelques caractères.
    /// </summary>
    public static readonly DependencyProperty PrefixProperty =
        DependencyProperty.Register(
            nameof(Prefix),
            typeof(string),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnAffixChanged, CoerceAffixe));

    /// <summary>Texte affiché AVANT le nombre (ex. « $ »).</summary>
    [Category("Comportement")]
    [Description("Texte affiché AVANT le nombre (ex. « $ »).")]
    public string? Prefix
    {
        get => (string?)GetValue(PrefixProperty);
        set => SetValue(PrefixProperty, value);
    }

    /// <summary>
    /// Texte affiché APRÈS le nombre (ex. « kg »). : "kg", " %", " €"). Null
    /// (défaut) = rien. Affichage seulement : quand on tape, on tape
    /// juste le nombre, le suffixe n'est pas dans le champ. Même
    /// plafond de sécurité que Prefix : 256 caractères
    /// en valeur effective.
    /// </summary>
    public static readonly DependencyProperty SuffixProperty =
        DependencyProperty.Register(
            nameof(Suffix),
            typeof(string),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnAffixChanged, CoerceAffixe));

    /// <summary>Texte affiché APRÈS le nombre (ex. « kg »).</summary>
    [Category("Comportement")]
    [Description("Texte affiché APRÈS le nombre (ex. « kg »).")]
    public string? Suffix
    {
        get => (string?)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    private static void OnAffixChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom control) control.RefreshAffixes();
    }

    // Plafond des affixes : même plafond et même fonction pure
    // que Format (PlafonnerFormat, 256 caractères). Un préfixe
    // ou un suffixe géant venu de données (Binding, JSON) serait
    // mesuré par le TextBlock à chaque layout ; la troncature
    // garde le début du texte, la source d'un Binding garde sa
    // valeur, et aucun affixe légitime n'approche 256
    // caractères.
    private static object CoerceAffixe(DependencyObject d, object baseValue) =>
        PlafonnerFormat(baseValue as string)!;

    // Cache le préfixe / le suffixe quand il est vide (sinon il prend
    // de la place, même vide, à cause de sa marge).
    private void RefreshAffixes()
    {
        if (_prefixText != null)
            _prefixText.Visibility = string.IsNullOrEmpty(Prefix)
                ? Visibility.Collapsed : Visibility.Visible;
        if (_suffixText != null)
            _suffixText.Visibility = string.IsNullOrEmpty(Suffix)
                ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Symboles des boutons +/− (dessinés, 10 x 10 — voir
    /// StepSymbols). Défaut : Triangles.
    /// </summary>
    public static readonly DependencyProperty SymbolsProperty =
        DependencyProperty.Register(
            nameof(Symbols),
            typeof(StepSymbols),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(StepSymbols.Triangles, OnSymbolsChanged),
            value => value is StepSymbols symboles && Compat.EnumDefini(symboles));

    /// <summary>Symboles des boutons +/− (dessinés, 10 x 10 — voir StepSymbols).</summary>
    [Category("Comportement")]
    [Description("Symboles des boutons +/− (dessinés, 10 x 10 — voir StepSymbols).")]
    public StepSymbols Symbols
    {
        get => (StepSymbols)GetValue(SymbolsProperty);
        set => SetValue(SymbolsProperty, value);
    }

    private static void OnSymbolsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom control) control.SyncSymbols();
    }

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif. Une composante
    /// NaN, infinie ou négative est coercée à 0 en valeur effective
    /// (v59, lot 3B — harmonisation RA5.8 avec TagBoxCustom, v58 :
    /// un CornerRadius NaN donne une géométrie NaN à la bordure).
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCornerRadius));

    // Composante de coin saine (fonction pure, testée en console,
    // miroir de TagBoxCustom.AssainirEspacement, RA5.8) : NaN,
    // infini ou négatif -> 0. Math.Max(0, x) ne suffit pas :
    // Math.Max(0, NaN) vaut NaN.
    internal static double AssainirEspacement(double valeur)
    {
        return double.IsNaN(valeur) || double.IsInfinity(valeur) || valeur < 0 ? 0.0 : Math.Min(valeur, 10000);
    }

    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        CornerRadius coins = (CornerRadius)baseValue;
        return new CornerRadius(
            AssainirEspacement(coins.TopLeft), AssainirEspacement(coins.TopRight),
            AssainirEspacement(coins.BottomRight), AssainirEspacement(coins.BottomLeft));
    }

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Les boutons + / − sont-ils visibles ? Vrai par défaut (comportement
    /// actuel). Faux = juste le champ (molette et clavier seulement).
    /// </summary>
    public static readonly DependencyProperty ShowUpDownButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowUpDownButtons),
            typeof(bool),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(true, OnStepButtonsChanged));

    /// <summary>Les boutons + / − sont-ils visibles ? Vrai par défaut (comportement actuel).</summary>
    [Category("Comportement")]
    [Description("Les boutons + / − sont-ils visibles ? Vrai par défaut (comportement actuel).")]
    public bool ShowUpDownButtons
    {
        get => (bool)GetValue(ShowUpDownButtonsProperty);
        set => SetValue(ShowUpDownButtonsProperty, value);
    }

    /// <summary>
    /// La molette de la souris change-t-elle la valeur ? Vrai par défaut.
    /// Faux = la molette est ignorée ici (elle défile la page au lieu de
    /// changer le nombre) — "équitable" quand on cache les boutons.
    /// </summary>
    public static readonly DependencyProperty IsMouseWheelEnabledProperty =
        DependencyProperty.Register(
            nameof(IsMouseWheelEnabled),
            typeof(bool),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(true));

    /// <summary>La molette de la souris change-t-elle la valeur ? Vrai par défaut.</summary>
    [Category("Comportement")]
    [Description("La molette de la souris change-t-elle la valeur ? Vrai par défaut.")]
    public bool IsMouseWheelEnabled
    {
        get => (bool)GetValue(IsMouseWheelEnabledProperty);
        set => SetValue(IsMouseWheelEnabledProperty, value);
    }

    /// <summary>
    /// Les boutons + / − n'apparaissent que quand la souris survole le
    /// champ ou quand le champ a le focus clavier (et disparaissent
    /// sinon). Faux par défaut (les boutons sont toujours visibles
    /// si ShowUpDownButtons est vrai). Masqués, ils sont Hidden, pas
    /// Collapsed : leur place reste réservée,
    /// le champ ne bouge pas quand ils apparaissent.
    /// </summary>
    public static readonly DependencyProperty ShowButtonsOnHoverProperty =
        DependencyProperty.Register(
            nameof(ShowButtonsOnHover),
            typeof(bool),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(false, OnStepButtonsChanged));

    /// <summary>Les boutons + / − n'apparaissent qu'au survol ou au focus clavier (masqués en Hidden : place gardée).</summary>
    [Category("Comportement")]
    [Description("Les boutons + / − n'apparaissent que quand la souris survole le champ (et disparaissent quand elle part).")]
    public bool ShowButtonsOnHover
    {
        get => (bool)GetValue(ShowButtonsOnHoverProperty);
        set => SetValue(ShowButtonsOnHoverProperty, value);
    }

    private static void OnStepButtonsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom control) control.RefreshStepButtons();
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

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
            typeof(NumericUpDownCustom),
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
            typeof(NumericUpDownCustom),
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
            typeof(NumericUpDownCustom),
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
            typeof(NumericUpDownCustom),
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
            typeof(NumericUpDownCustom),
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
            typeof(NumericUpDownCustom),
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
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(NumericUpDownCustom),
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
            typeof(NumericUpDownCustom),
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
            typeof(NumericUpDownCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged),
            value => value is BadgePosition position && Compat.EnumDefini(position));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;

    #endregion

    #region Événement ValueChanged

    /// <summary>
    /// Se déclenche quand Value change (boutons, molette, clavier,
    /// code ou Binding), avec l'ancienne et la nouvelle valeur
    /// (déjà bornée entre Minimum et Maximum).
    /// En XAML : ValueChanged="MonNombre_ValueChanged".
    /// En code : monNombre.ValueChanged += (s, e) => { double n = e.NewValue; };
    /// </summary>
    public static readonly RoutedEvent ValueChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ValueChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<double>),
            typeof(NumericUpDownCustom));

    /// <summary>ValueChanged.</summary>
    public event RoutedPropertyChangedEventHandler<double> ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>Valeur courante.</summary>
    [Category("Données")]
    [Description("Valeur courante.")]
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Valeur minimale.</summary>
    [Category("Données")]
    [Description("Valeur minimale.")]
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>Valeur maximale.</summary>
    [Category("Données")]
    [Description("Valeur maximale.")]
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Pas des boutons + / −, de la molette et des flèches.</summary>
    [Category("Comportement")]
    [Description("Pas des boutons + / −, de la molette et des flèches.")]
    public double Increment
    {
        get => (double)GetValue(IncrementProperty);
        set => SetValue(IncrementProperty, value);
    }

    /// <summary>Format d'affichage de la valeur (ex. « 0.00 »).</summary>
    [Category("Comportement")]
    [Description("Format d'affichage de la valeur (ex. « 0.00 »).")]
    public string? Format
    {
        get => (string?)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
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
    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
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

    /// <summary>
    /// Texte de la pastille de badge (ex. « 3 »). : "3"). null par defaut
    /// (pas de pastille) ; chaine vide = pastille sans texte (point).
    /// </summary>
    [Category("Badge")]
    [Description("Texte de la pastille de badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>
    /// Coin ou se pose la pastille. Defaut : TopRight.
    /// </summary>
    [Category("Badge")]
    [Description("Coin ou se pose la pastille.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>
    /// Fond de la pastille. null par defaut = rouge vif #FFE53935
    /// (le look attendu d'un badge de notification).
    /// </summary>
    [Category("Badge")]
    [Description("Fond de la pastille.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>
    /// Couleur du texte de la pastille. null par defaut = blanc.
    /// </summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille.")]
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

    /// <summary>NeonRadius.</summary>
    [Category("Néon")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    #endregion

    #region Champs

    private Controls.TextBox? _valueBox;
    private Controls.TextBlock? _prefixText;
    private Controls.TextBlock? _suffixText;
    private RepeatButton? _upButton;
    private RepeatButton? _downButton;
    // Symboles dessinés (Path 10 x 10, nouveau v53, V3 — la
    // géométrie est posée en code par SyncSymbols).
    private Path? _upSymbol;
    private Path? _downSymbol;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    #endregion

    #region Constructeur

    /// <summary>NumericUpDownCustom().</summary>
    public NumericUpDownCustom()
    {
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Mêmes défauts classiques que les mots de passe (fond blanc,
        // bordure grise, taille de base). Posés avec SetCurrentValue :
        // un Style ou une valeur en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        // Texte noir par défaut : le fond du champ est blanc par défaut,
        // donc le texte (et le curseur, et les points du mot de passe)
        // doit être sombre, sinon il est invisible dans une fenêtre
        // sombre (Foreground clair hérité sur fond blanc). Posé avec
        // SetValue (valeur locale) : SetCurrentValue perd contre
        // l'héritage, il fallait écrire Foreground="Black" en XAML
        // pour le corriger. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué

        // Boutons au survol (D12) : le focus clavier les montre
        // aussi — RefreshStepButtons lit IsKeyboardFocusWithin,
        // il faut donc le relancer quand le focus entre ou sort
        // (le survol, lui, passe par MouseEnter/MouseLeave dans
        // OnApplyTemplate). Abonné une fois ici : aucun doublon
        // à la réapplication du template, et RefreshStepButtons
        // ne fait rien tant que les boutons n'existent pas.
        IsKeyboardFocusWithinChanged += (_, _) => RefreshStepButtons();
    }

    #endregion

    #region Callbacks

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom c)
        {
            double oldValue = (double)e.OldValue;
            double newValue = (double)e.NewValue;

            // La valeur reçue est déjà bornée : le bornage vit dans
            // CoerceValue, pas dans une réécriture ici. Avant, ce
            // callback reposait Value = clamped via SetValue, ce qui
            // DÉTRUISAIT un Binding TwoWay posé par l'app (SetValue
            // remplace l'expression de Binding par une valeur locale) :
            // après le premier dépassement, la source ne pilotait plus
            // le contrôle. La coercition, elle, borne la valeur
            // effective sans toucher au Binding — c'est le mécanisme de
            // RangeBase (Slider).
            c.SyncTextFromValue();
            c.LeverEvenementsValeurUia(oldValue, newValue);
            if (!SilentUpdate.IsSilent && oldValue != newValue)
            {
                c.RaiseEvent(new RoutedPropertyChangedEventArgs<double>(
                    oldValue, newValue, ValueChangedEvent));
            }
        }
    }

    // Borne la valeur effective entre Minimum et Maximum, sans
    // détruire un éventuel Binding (voir OnValueChanged).
    private static object CoerceValue(DependencyObject d, object baseValue)
    {
        if (d is not NumericUpDownCustom c) return baseValue;
        double coercee = c.Clamp((double)baseValue);
        // Réécriture différée de la source TwoWay (audit round 5,
        // même patron que ProgressBarCustom/TimePickerCustom) :
        // poser 150 quand la valeur effective est déjà 100 ne
        // change pas l'effective, aucun callback ne part et la
        // source du Binding garderait 150.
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

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom c)
        {
            // Minimum / Maximum ont bougé (v58, W4, même chaîne que
            // RangeSliderCustom) : Maximum se re-borne d'abord (il
            // remonte à Minimum), puis Minimum, puis Value. CoerceValue
            // ne touche pas aux Bindings ; si une valeur effective
            // change, son callback suit.
            c.CoerceValue(MaximumProperty);
            c.CoerceValue(MinimumProperty);
            // Accessibilité (UIA, audit 2026-12-05) : la borne
            // est annoncée AVANT la re-coercition de Value
            // (précédent RangeBase.OnMinimumChanged, sources
            // WPF) — sinon un client reçoit la nouvelle
            // valeur bornée par l'ancienne borne encore
            // annoncée et peut la juger hors plage.
            c.LeverEvenementBorneUia(
                e.Property == MinimumProperty
                    ? RangeValuePatternIdentifiers.MinimumProperty
                    : RangeValuePatternIdentifiers.MaximumProperty,
                (double)e.OldValue, (double)e.NewValue);
            c.CoerceValue(ValueProperty);
        }
    }

    // Filet de coercition. Depuis D13, la validation DP
    // (EstNombreFini) refuse NaN/±Infini avant la coercition :
    // les branches NaN -> 0 et +infini -> Maximum sont
    // inatteignables par les poses normales, gardées en défense
    // en profondeur (même rôle que les gardes de Clamp). Un
    // Minimum fini au-dessus de Maximum ne change pas : Maximum
    // remonte à Minimum (CoerceMaximum).
    private static object CoerceMinimum(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        if (double.IsNaN(v)) return 0.0;
        if (d is NumericUpDownCustom c && double.IsPositiveInfinity(v) && v > c.Maximum)
            return c.Maximum;
        return v;
    }

    // Maximum sous Minimum : remonté à Minimum, en valeur
    // effective (la source d'un Binding garde sa valeur). La
    // branche NaN -> 100 et la garde IsFinite sont le filet
    // inatteignable depuis D13 (validation DP en amont), gardées
    // en défense en profondeur comme CoerceMinimum.
    private static object CoerceMaximum(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        if (double.IsNaN(v)) v = 100.0;
        return d is NumericUpDownCustom c && Compat.EstFini(c.Minimum) && v < c.Minimum
            ? c.Minimum
            : v;
    }

    // Pas NaN / infini -> défaut 1 : un pas NaN donnait une
    // cible NaN, que Clamp transformait en saut à 0 borné.
    // Négatif et 0 respectés (miroir de
    // RangeSliderCustom.CoerceSmallChange).
    private static object CoerceIncrement(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return Compat.EstFini(v) ? v : 1.0;
    }

    // Accessibilité (UIA, audit 2026-12-05) : le pas effectif
    // exposé par RangeValue (SmallChange / LargeChange) suit
    // Increment — son changement lève les événements de pas,
    // sinon un client qui a lu SmallChange garde l'ancien pas.
    private static void OnIncrementChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom c)
            c.LeverEvenementsPasUia(
                NumericUpDownCustomAutomationPeer.PasEffectifPour((double)e.OldValue),
                NumericUpDownCustomAutomationPeer.PasEffectifPour((double)e.NewValue));
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom c)
        {
            c.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom c)
        {
            c.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(c, e.OldValue as string, e.NewValue as string);
        }
    }

    #endregion

    #region Synchronisation

    // Borne une valeur entre les bornes EFFECTIVES.
    // Les bornes effectives sont finies et ordonnées : la
    // validation DP refuse les non finis (D13) et
    // CoerceMaximum remonte Maximum à Minimum. Les gardes
    // ci-dessous sont le filet qui tient même si une borne non
    // finie arrivait jusqu'ici avant sa re-coercition (même
    // rôle que RangeSliderCustom.EffectiveMinimum) : NaN
    // retombe sur le défaut de la borne, une inversion est
    // ramenée à Maximum. Les négatifs restent possibles dès
    // que Minimum < 0 : rien ici ne connaît le 0 (audit v54,
    // lot G).
    private double Clamp(double value)
    {
        double min = double.IsNaN(Minimum) ? 0.0 : Minimum;
        double max = double.IsNaN(Maximum) ? 100.0 : Maximum;
        if (min > max) min = max;
        // NaN (Binding erroné...) : Compat.Borner(NaN) vaut NaN, la
        // valeur resterait NaN et le champ afficherait « NaN ».
        // On ramène à 0 borné (0, ou la borne la plus proche si
        // 0 est hors de [min, max]).
        if (double.IsNaN(value)) value = 0.0;
        return Compat.Borner(value, min, max);
    }

    // Un format à guillemet non fermé (« 0' % ») ne lève pas de
    // FormatException en.NET : il produit un littéral tronqué («
    // 3 % ») au lieu du repli nombre brut. On le détecte donc
    // nous-mêmes : sections '...' et "..." équilibrées,
    // antislash = échappement du caractère suivant.
    private static bool FormatValide(string format)
    {
        char guillemet = '\0';
        for (int i = 0; i < format.Length; i++)
        {
            char c = format[i];
            if (guillemet != '\0')
            {
                if (c == guillemet) guillemet = '\0';
            }
            else if (c == '\\') i++;
            else if (c == '\'' || c == '"') guillemet = c;
        }
        return guillemet == '\0';
    }

    // Dernier texte posé par SyncTextFromValue : distingue une
    // frappe en cours (texte différent) d'un affichage à jour.
    private string _texteSynchronise = string.Empty;

    private void SyncTextFromValue() => SyncTextFromValue(force: false);

    private void SyncTextFromValue(bool force)
    {
        if (_valueBox == null) return;
        // Frappe en cours (audit 2026-12-05) : un changement de
        // Value externe (Binding, code) pendant que l'utilisateur
        // tape un nombre non validé écrasait sa saisie et
        // repositionnait le caret. Tant que le champ a le focus
        // et que son texte diffère du dernier texte synchronisé,
        // la synchronisation est différée au commit
        // (CommitText force). Même garde que le reformatage de
        // culture (OnPropertyChanged).
        if (!force && _valueBox.IsKeyboardFocusWithin && _valueBox.Text != _texteSynchronise)
            return;
        // Format invalide (ex. : Format="x" en XAML) : repli sur le
        // nombre brut au lieu de planter au premier affichage
        // (v57, C5 — même garde que TimePickerCustom, RA5.8).
        string texte;
        try
        {
            // F01 : la longueur du format (256) ne borne pas
            // la sortie (« F100000000 » = 100 M de caractères) :
            // précision bornée par FormatNumeriqueSur, sortie
            // tronquée au plafond d'affichage en défense en
            // profondeur. Format refusé = nombre brut, comme un
            // format invalide.
            texte = Format != null && FormatValide(Format)
                && BornesSecurite.FormatNumeriqueSur(Format)
                ? BornesSecurite.TronquerSortieFormat(
                    Value.ToString(Format, CultureInfo.CurrentCulture))
                : Value.ToString(CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            texte = Value.ToString(CultureInfo.CurrentCulture);
        }
        // Pose seulement sur changement (optimisation
        // 2026-12-04, MAX-06) : en rafale de bindings, la même
        // valeur formatée re-posée invalidait la mise en page
        // du champ interne sans rien changer à l'écran.
        _texteSynchronise = texte;
        if (_valueBox.Text != texte) _valueBox.Text = texte;
    }

    // Bascule de culture :
    // le nombre suit CurrentCulture, mais rien ne reformattait
    // l'affichage quand la culture changeait — le texte restait
    // dans l'ancienne culture (« 1234,5 » fr-CA illisible sous
    // ar-EG) et un commit le rejetait. WPF ne notifie pas les
    // changements de Thread.CurrentCulture ; le signal observable
    // est FrameworkElement.Language, posé par l'application (ou
    // hérité) lors d'une bascule de culture. On reformate alors,
    // sauf pendant une frappe en cours (le texte tapé ne doit pas
    // être écrasé ; le commit suivant lira dans la nouvelle
    // culture).
    /// <summary>OnPropertyChanged().</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        // La réserve du message suit la police du champ.
        if (e.Property == FontSizeProperty || e.Property == FontFamilyProperty
            || e.Property == FontStyleProperty || e.Property == FontWeightProperty
            || e.Property == FontStretchProperty)
            RefreshValidation();
        if (e.Property == LanguageProperty)
        {
            NommerBoutonsPasUIA();
            if (_valueBox == null || !_valueBox.IsKeyboardFocusWithin)
                SyncTextFromValue();
        }
    }

    // Noms UIA localisés des boutons ± : pose initiale et
    // rafraîchissement au changement de Language, sans écraser
    // un nom du consommateur (variantes connues, voir
    // UiaHelper.PoserNomLocaliseUia).
    private void NommerBoutonsPasUIA()
    {
        UiaHelper.PoserNomLocaliseUia(_upButton, "NumericUpDown_Up", "Increase value",
            StringTable.Get("NumericUpDown_Up", "Increase value", null, Language.IetfLanguageTag));
        UiaHelper.PoserNomLocaliseUia(_downButton, "NumericUpDown_Down", "Decrease value",
            StringTable.Get("NumericUpDown_Down", "Decrease value", null, Language.IetfLanguageTag));
    }

    // Plafond de saisie du champ interne : 256 caractères,
    // aligné sur le plafond du Format
    // (BornesSecurite.MaxLongueurFormat). Toute saisie légitime
    // tient dedans (un nombre fini en notation scientifique ≈ 25
    // caractères ; en forme groupée, 256 caractères couvrent
    // environ 10^190) ; au-delà, la saisie est refusée par
    // CommitText au lieu d'être parsée. Le même plafond borne la
    // frappe et le collage (MaxLength de PART_ValueBox dans le
    // template XAML) ; l'affichage formaté n'est pas touché
    // (poses programmatiques de SyncTextFromValue).
    internal const int LongueurMaxSaisie = 256;

    /// <summary>
    /// Valide le texte tapé : nombre accepté (borné), texte invalide
    /// = retour à la dernière valeur. Les séparateurs de milliers
    /// de la culture sont acceptés (« 1,000 » en-US, « 1 000 »
    /// fr-FR, v57 C17) : on tape le nombre brut, mais groupé si on
    /// veut. Si la culture courante échoue, repli InvariantCulture
    /// (audit 2e ronde, D11) : en fr-CA, « 1.5 » collé d'un fichier
    /// vaut 1,5 ; la culture courante gagne toujours en premier
    /// (en fr-CA, « 1,000 » vaut 1,0, pas 1000).
    /// </summary>
    private void CommitText()
    {
        if (_valueBox == null) return;
        // Plafond de saisie (v59, lot 3B — rapport sécurité §3.10,
        // même famille que les champs date/heure du lot 2) : le
        // MaxLength du template borne la frappe et le collage ;
        // ce garde couvre les poses programmatiques du texte du
        // champ interne (template consommateur, FindName) : au-delà
        // du plafond, la saisie est invalide sans lancer le parse
        // (restauration de la valeur), jamais tronquée puis parsée
        // en silence.
        if (_valueBox.Text.Length > LongueurMaxSaisie)
        {
            SyncTextFromValue(force: true);
            return;
        }
        // Repli invariant (audit 2e ronde, D11) : la culture
        // courante gagne toujours en premier (ambiguïté
        // « 1,000 » : 1,0 en fr-CA, 1000 en invariant) ; si elle
        // échoue, on réessaie en InvariantCulture (en fr-CA,
        // « 1.5 » au point vaut 1,5 au lieu d'être rejeté). Un
        // parse réussi mais non fini (« 1e999 ») ne déclenche
        // pas le repli : non fini aussi en invariant, le garde
        // IsFinite le refuse.
        // Chiffres natifs (équipe 3, 2026-12-06) : un nombre
        // tapé en chiffres arabo-indiens (ar-EG) ou persans
        // (fa-IR) était rejeté par les deux parseurs.
        string texteAnalyse = BornesSecurite.NormaliserChiffresNatifs(
            _valueBox.Text, CultureInfo.CurrentCulture);
        bool analyse = double.TryParse(texteAnalyse, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out double parsed);
        if (!analyse)
            analyse = double.TryParse(texteAnalyse, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out parsed);
        if (analyse && Compat.EstFini(parsed))
        {
            // SetCurrentValue : la saisie met à jour la source d'un
            // Binding TwoWay au lieu de le détruire (SetValue le
            // remplacerait par une valeur locale). Le bornage est
            // fait par CoerceValue.
            SetCurrentValue(ValueProperty, parsed);
        }
        SyncTextFromValue(force: true);
    }

    // Pas des boutons, des flèches et de la molette : valider
    // d'abord le texte tapé, sinon un nombre tapé mais non
    // validé (« 50 » avec Value encore à 10) était
    // silencieusement jeté et le pas partait de l'ancienne
    // valeur. Un texte invalide restaure la valeur, puis le pas
    // s'applique à la valeur restaurée.
    private void Pas(double delta)
    {
        CommitText();
        // Cible bornée AVANT la pose : la validation DP refuse
        // maintenant NaN/±Infini, et un pas peut déborder (PageUp =
        // Increment × 10 : Increment 1e308 donne un delta +infini,
        // Value + delta aussi). Sans ce bornage, la flèche lèverait
        // ArgumentException au lieu de s'arrêter à la borne.
        // CoerceValue reste le filet (la cible est déjà dans
        // [Minimum, Maximum] finis). delta NaN est inatteignable
        // (Increment est coercé fini), le garde NaN couvre le calcul
        // lui-même.
        double cible = Value + delta;
        if (double.IsNaN(cible)) cible = Value;
        else if (cible > Maximum) cible = Maximum;
        else if (cible < Minimum) cible = Minimum;
        SetCurrentValue(ValueProperty, cible);
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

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

    #region Validation (nouveau v61)

    private static void OnValidationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom control) control.RefreshValidation();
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
    // Applique le texte, les couleurs et la position (RA6.1 : rien
    // si la pastille n'existe pas encore — le template n'est pas
    // applique, ex. : BadgeText pose avant le chargement ; la pose
    // est rattrapee par AttachBadge dans OnApplyTemplate).
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template et focus

    // --- Accessibilité (UIA, v59 durcissement) ---
    // Peer dédié : le contrôle dérive de Control, sans peer
    // propre — sans cette surcharge, les lecteurs d'écran voient
    // un élément muet. Voir NumericUpDownCustomAutomationPeer
    // en fin de fichier.
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new NumericUpDownCustomAutomationPeer(this);

    // Lève les événements de changement de propriété UIA de la
    // valeur (RangeValue + Value texte). Gardé par
    // ListenerExists : sans client UIA, aucun coût et aucun
    // peer créé. Les événements UIA se lèvent même sous
    // SilentUpdate (ils décrivent l'état, pas l'interaction).
    private void LeverEvenementsValeurUia(double oldValue, double newValue)
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is NumericUpDownCustomAutomationPeer peer)
        {
            UiaHelper.LeverProprieteConnecteeUia(peer, RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
            UiaHelper.LeverProprieteConnecteeUia(peer, 
                ValuePatternIdentifiers.ValueProperty,
                oldValue.ToString(CultureInfo.InvariantCulture),
                newValue.ToString(CultureInfo.InvariantCulture));
            // Accessibilité (UIA, audit 2026-12-05) : sans
            // nom posé par l'app (Name / LabeledBy), le nom
            // par défaut du peer EST la valeur — il change
            // donc avec elle et doit être annoncé, sinon un
            // client qui a mis le nom en cache garde
            // l'ancienne valeur comme nom.
            peer.LeverChangementNomParDefautUia(oldValue, newValue);
        }
    }

    private void LeverEvenementsPasUia(double ancienPas, double nouveauPas)
    {
        if (ancienPas.Equals(nouveauPas)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is NumericUpDownCustomAutomationPeer peer)
        {
            UiaHelper.LeverProprieteConnecteeUia(peer, 
                RangeValuePatternIdentifiers.SmallChangeProperty, ancienPas, nouveauPas);
            UiaHelper.LeverProprieteConnecteeUia(peer, 
                RangeValuePatternIdentifiers.LargeChangeProperty, ancienPas * 10, nouveauPas * 10);
        }
    }

    private void LeverEvenementBorneUia(AutomationProperty propriete, double oldValue, double newValue)
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is NumericUpDownCustomAutomationPeer peer)
            UiaHelper.LeverProprieteConnecteeUia(peer, propriete, oldValue, newValue);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_valueBox != null)
        {
            _valueBox.LostFocus -= ValueBox_LostFocus;
            _valueBox.RemoveHandler(Keyboard.KeyDownEvent, new KeyEventHandler(ValueBox_KeyDown));
            CollageTextePlain.Retirer(_valueBox);
        }
        if (_upButton != null) _upButton.Click -= UpButton_Click;
        if (_downButton != null) _downButton.Click -= DownButton_Click;
        MouseEnter -= Control_MouseEnter;
        MouseLeave -= Control_MouseLeave;

        _valueBox = GetTemplateChild("PART_ValueBox") as Controls.TextBox;
        _prefixText = GetTemplateChild("PART_PrefixText") as Controls.TextBlock;
        _suffixText = GetTemplateChild("PART_SuffixText") as Controls.TextBlock;
        _upButton = GetTemplateChild("PART_UpButton") as RepeatButton;
        _downButton = GetTemplateChild("PART_DownButton") as RepeatButton;
        _upSymbol = GetTemplateChild("PART_UpSymbol") as Path;
        _downSymbol = GetTemplateChild("PART_DownSymbol") as Path;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        RefreshValidation();

        if (_valueBox != null)
        {
            _valueBox.LostFocus += ValueBox_LostFocus;
            // handledEventsToo : le handler de classe de
            // TextBoxBase marque Up/Down comme traités (curseur)
            // avant les handlers d'instance — un abonnement
            // KeyDown simple ne les voit jamais, les flèches
            // étaient mortes au clavier réel comme au harnais
            // (VAL-03). On reçoit donc aussi les événements déjà
            // traités ; le déplacement de curseur d'un champ
            // monoligne est sans effet visible.
            _valueBox.AddHandler(Keyboard.KeyDownEvent, new KeyEventHandler(ValueBox_KeyDown), true);
            // Dépôt hostile : sonde PreviewDrop partagée
            // (CollageTextePlain).
            CollageTextePlain.ProtegerDepot(_valueBox);
            // Accessibilité : le focus clavier vit sur le champ interne,
            // donc le lecteur d'écran annonce SON peer — sans relais, le
            // nom posé sur le wrapper (AutomationProperties.Name /
            // LabeledBy) n'était jamais annoncé.
            _valueBox.SetBinding(AutomationProperties.NameProperty,
                new Binding { Path = new PropertyPath("(AutomationProperties.Name)"), RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
            _valueBox.SetBinding(AutomationProperties.HelpTextProperty,
                new Binding { Path = new PropertyPath("(AutomationProperties.HelpText)"), RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
            _valueBox.SetBinding(AutomationProperties.LabeledByProperty,
                new Binding { Path = new PropertyPath("(AutomationProperties.LabeledBy)"), RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
        }
        if (_upButton != null) _upButton.Click += UpButton_Click;
        if (_downButton != null) _downButton.Click += DownButton_Click;
        // Noms UIA des boutons ± : contenu Path seul, aucun nom — le
        // lecteur d'écran annonçait « bouton » sans dire l'action.
        // Posés après GetTemplateChild (piège UIA-10).
        NommerBoutonsPasUIA();
        // Survol du champ (ShowButtonsOnHover) : branché une fois ici,
        // le gardien est dans RefreshStepButtons.
        MouseEnter += Control_MouseEnter;
        MouseLeave += Control_MouseLeave;

        // État initial : la valeur posée en XAML/code avant le
        // chargement doit remplir le champ.
        SyncTextFromValue();
        SyncSymbols();
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_RootGrid") as Controls.Grid);
        RefreshStepButtons();
        RefreshAffixes();
    }

    // Met à jour les symboles des boutons selon Symbols. Les
    // symboles sont des géométries Path (boîte 10 x 10, nouveau v53,
    // V3), pas des caractères de police : les 4 options ont
    // exactement la même taille et la même épaisseur, quelle que
    // soit la police du système. Toutes les géométries tiennent
    // dans la même boîte 10 x 10 (marge de 1 px tout autour).
    private void SyncSymbols()
    {
        if (_upSymbol == null || _downSymbol == null) return;
        switch (Symbols)
        {
            case StepSymbols.PlusMinus:
                _upSymbol.Data = Geometry.Parse("M 4,1 L 6,1 L 6,4 L 9,4 L 9,6 L 6,6 L 6,9 L 4,9 L 4,6 L 1,6 L 1,4 L 4,4 Z");
                _downSymbol.Data = Geometry.Parse("M 1,4 L 9,4 L 9,6 L 1,6 Z");
                break;
            case StepSymbols.Chevrons:
                _upSymbol.Data = Geometry.Parse("M 1,8 L 5,2 L 9,8 L 7,8 L 5,5 L 3,8 Z");
                _downSymbol.Data = Geometry.Parse("M 1,2 L 5,8 L 9,2 L 7,2 L 5,5 L 3,2 Z");
                break;
            case StepSymbols.Arrows:
                _upSymbol.Data = Geometry.Parse("M 5,1 L 9,5 L 7,5 L 7,9 L 3,9 L 3,5 L 1,5 Z");
                _downSymbol.Data = Geometry.Parse("M 5,9 L 1,5 L 3,5 L 3,1 L 7,1 L 7,5 L 9,5 Z");
                break;
            default: // Triangles
                _upSymbol.Data = Geometry.Parse("M 1,8 L 5,1 L 9,8 Z");
                _downSymbol.Data = Geometry.Parse("M 1,2 L 5,9 L 9,2 Z");
                break;
        }
    }

    // Visibilité des boutons + / − selon les 3 propriétés :
    // - ShowUpDownButtons faux = toujours cachés (Collapsed :
    //   les boutons sont retirés, pas seulement masqués) ;
    // - ShowButtonsOnHover vrai = visibles au survol
    //   (IsMouseOver) ou au focus clavier
    //   (IsKeyboardFocusWithin), masqués en Hidden sinon
    //   (audit 2e ronde, D12 : la place reste réservée, le
    //   champ ne bouge pas quand les boutons apparaissent ;
    //   avant, Collapsed — pixels identiques au repos ici,
    //   la colonne des boutons fait 28 px fixes, mais Hidden
    //   garde aussi la place si un template consommateur
    //   dimensionne la colonne en Auto) ;
    // - sinon (défaut) = toujours visibles.
    private void RefreshStepButtons()
    {
        if (_upButton == null || _downButton == null) return;
        Visibility vis;
        if (!ShowUpDownButtons) vis = Visibility.Collapsed;
        else if (ShowButtonsOnHover)
            vis = IsMouseOver || IsKeyboardFocusWithin ? Visibility.Visible : Visibility.Hidden;
        else vis = Visibility.Visible;
        _upButton.Visibility = vis;
        _downButton.Visibility = vis;
    }

    private void Control_MouseEnter(object sender, MouseEventArgs e)
    {
        RefreshStepButtons();
    }

    private void Control_MouseLeave(object sender, MouseEventArgs e)
    {
        RefreshStepButtons();
    }

    private void UpButton_Click(object sender, RoutedEventArgs e)
    {
        // Pas valide d'abord le texte tapé (voir Pas) ;
        // SetCurrentValue met à jour la source d'un Binding
        // TwoWay au lieu de le détruire ; CoerceValue borne.
        Pas(Increment);
        FocusValueBox();
    }

    private void DownButton_Click(object sender, RoutedEventArgs e)
    {
        Pas(-Increment);
        FocusValueBox();
    }

    private void ValueBox_LostFocus(object sender, RoutedEventArgs e)
    {
        CommitText();
    }

    private void ValueBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitText();
            e.Handled = true;
            return;
        }
        // Flèches et pages sans modificateur seulement :
        // Shift+Haut/Bas étend la sélection et Ctrl+Haut/Bas déplace
        // le caret dans le champ — les avaler cassait la sélection
        // au clavier. Alt arrive en Key.System, déjà hors de ces
        // branches.
        bool sansModificateur =
            (Keyboard.Modifiers & (ModifierKeys.Shift | ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) == 0;
        if (!sansModificateur) return;
        if (e.Key == Key.Up)
        {
            Pas(Increment);
            e.Handled = true;
        }
        else if (e.Key == Key.Down)
        {
            Pas(-Increment);
            e.Handled = true;
        }
        else if (e.Key == Key.PageUp)
        {
            // Grand pas = 10 x Increment, comme le LargeChange annoncé
            // par le peer UIA.
            Pas(Increment * 10);
            e.Handled = true;
        }
        else if (e.Key == Key.PageDown)
        {
            Pas(-Increment * 10);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            // Échap annule la saisie en cours : retour au texte
            // de la valeur, sans commit.
            SyncTextFromValue(force: true);
            e.Handled = true;
        }
    }

    // Molette en Preview (tunnel) : le ScrollViewer interne
    // du champ de valeur consommait MouseWheel en bulle avant
    // le contrôle — la molette ne changeait jamais la valeur
    // quand le curseur était sur le champ (rapport Samuel
    // 2026-12-16). En tunnel, le contrôle décide d'abord ;
    // désactivée, rien n'est marqué traité et la page défile.
    /// <summary>OnPreviewMouseWheel(MouseWheelEventArgs).</summary>
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        base.OnPreviewMouseWheel(e);
        // Molette désactivée : on ne change pas la valeur et on ne
        // marque pas l'événement comme traité, pour que la molette
        // défile la page (le ScrollViewer parent) au lieu du nombre.
        if (!IsMouseWheelEnabled) return;
        // Delta = 0 (molette sans cran) : avalé sans changement —
        // le ScrollViewer de base défile d'un cran vers le haut
        // sur Delta=0, et la pose ci-dessous décrémenterait
        // (constat round 2, famille VAL-34/VIE-06).
        if (e.Delta == 0) { e.Handled = true; return; }
        Pas(e.Delta > 0 ? Increment : -Increment);
        e.Handled = true;
    }

    /// <summary>OnGotFocus(RoutedEventArgs).</summary>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        // Tabulation : le focus arrive sur le contrôle lui-même
        // (le champ interne n'est pas un arrêt Tab) — on le
        // transfère au champ pour pouvoir taper tout de suite.
        FocusValueBox();
    }

    // Champ interne pour le peer UIA (SetFocus, audit UIA
    // 2026-12-05 équipe D).
    internal Controls.TextBox? ChampValeurUIA => _valueBox;

    private void FocusValueBox()
    {
        if (_valueBox != null && !_valueBox.IsKeyboardFocused)
        {
            _valueBox.Focus();
        }
    }

    /// <summary>
    /// Largeur désirée fixe (v58, harmonisation RA5.8 — même
    /// principe que PasswordRevealCustom, demande de Samuel :
    /// « même principe pour toutes les zones de texte »). Avant,
    /// le plafond MinWidth ne s'appliquait que si le conteneur
    /// donnait une largeur infinie ; avec une largeur finie
    /// (StackPanel, colonne Auto mesurée finie...), la largeur
    /// désirée suivait le nombre tapé et le champ grandissait.
    /// Maintenant, quand Width est Auto, la largeur désirée est
    /// MinWidth (200 par défaut, RA5.7), quelle que soit la
    /// contrainte : le contenu ne pilote plus jamais la
    /// largeur, le nombre défile dans le champ interne (PART_ValueBox, NoWrap + défilement sans barre, posé dans le template). Width explicite : inchangé (le
    /// système de layout l'applique). Parent qui étire
    /// (Stretch) : inchangé (l'arrangement impose la largeur
    /// du parent, fixe elle aussi). Hauteur : inchangée.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);
        size.Width = LargeurDesireeFixe(Width, MinWidth, size.Width);
        return size;
    }

    // Largeur désirée quand Width est Auto : MinWidth sain,
    // sinon la taille de base 200 (RA5.7). Width explicite :
    // largeur de base inchangée (le layout applique Width).
    // Même mécanisme que PasswordRevealCustom (RA5.8).
    // Factorisé dans BornesSecurite (F07) : MinWidth plafonné
    // à TailleLayoutMax, une seule implémentation pour les
    // 7 champs.
    internal static double LargeurDesireeFixe(double width, double minWidth, double largeurBase)
        => BornesSecurite.LargeurDesireeFixe(width, minWidth, largeurBase);

    #endregion
}

/// <summary>
/// Peer UIA de <see cref="NumericUpDownCustom"/> (v59,
/// durcissement) : RangeValue + Value (texte invariant).
/// Type UIA : Spinner (famille des champs numériques natifs).
/// SetValue passe par SetCurrentValue : la coercition borne
/// la valeur effective sans détruire un Binding TwoWay (même
/// choix que le reste du contrôle). IsReadOnly suit IsEnabled
/// (le contrôle n'a pas de propriété IsReadOnly propre).
/// SmallChange = |Increment| (0 respecté : flèches
/// immobiles, pas UIA nul aussi ; repli 1 si non fini,
/// inatteignable après coercition), LargeChange =
/// SmallChange × 10 (le contrôle n'a pas de
/// propriété LargeChange). Nom par défaut : la valeur
/// invariant (un AutomationProperties.Name posé par l'app
/// a toujours priorité).
/// </summary>
public class NumericUpDownCustomAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider, IValueProvider
{
    private readonly NumericUpDownCustom _owner;

    /// <summary>Crée le peer UIA du contrôle.</summary>
    public NumericUpDownCustomAutomationPeer(NumericUpDownCustom owner) : base(owner)
    {
        _owner = owner;
        _owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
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
        try { texte = (Owner as NumericUpDownCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        // Ancienne valeur réelle : la déduire de la nouvelle
        // (!readOnly) suppose que IsReadOnly ne dépend que de
        // IsEnabled — vrai ici, mais le même patron fabriquait un
        // faux « avant » sur RatingCustom (IsReadOnly propre). On
        // lit l'ancien IsEnabled dans l'événement.
        bool ancienReadOnly = !(bool)e.OldValue;
        bool readOnly = IsReadOnly;
        if (ancienReadOnly == readOnly) return;
        UiaHelper.LeverProprieteConnecteeUia(this, RangeValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
        UiaHelper.LeverProprieteConnecteeUia(this, ValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(NumericUpDownCustom);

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
        string aide;
        try { aide = base.GetHelpTextCore(); }
        catch { aide = AutomationProperties.GetHelpText(_owner) ?? string.Empty; }
        // Message de validation (ValidationState) : sans aide
        // posée par l'app, le message effectif est l'aide utile
        // pour un lecteur d'écran (canal HelpText, ItemStatus
        // reste au badge). Lecture gardée : un peer ne lève
        // jamais (TPL-05).
        if (string.IsNullOrEmpty(aide) && Owner is NumericUpDownCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Spinner;

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        // Chaîne de nom de la base : AutomationProperties.Name, puis
        // l'étiquette LabeledBy (le mécanisme d'étiquetage standard
        // de WPF, Label.Target) — l'ancienne forme ne lisait que
        // Name et annonçait la valeur comme nom même quand l'app
        // avait posé une étiquette. Le GetName de l'étiquette est
        // gardé (objet consommateur hostile, TPL-05) ; sans nom ni
        // étiquette, repli sur la valeur (choix documenté du peer).
        // GetPlainText de la base n'est pas repris : il lirait le
        // texte du champ interne.
        string name = AutomationProperties.GetName(_owner);
        if (!string.IsNullOrEmpty(name)) return name;
        string etiquette = NomEtiquette();
        return string.IsNullOrEmpty(etiquette) ? TexteValeur(_owner.Value) : etiquette;
    }

    private string NomEtiquette()
    {
        try { return GetLabeledByCore()?.GetName() ?? string.Empty; }
        catch { return string.Empty; }
    }

    // Vrai quand le nom annoncé est le repli « valeur »
    // (ni Name ni étiquette) : seul ce nom change avec la
    // valeur et doit lever l'événement Name.
    private bool NomParDefautActif()
        => string.IsNullOrEmpty(AutomationProperties.GetName(_owner))
           && string.IsNullOrEmpty(NomEtiquette());

    internal void LeverChangementNomParDefautUia(double oldValue, double newValue)
    {
        if (!NomParDefautActif()) return;
        string ancienNom = TexteValeur(oldValue);
        string nouveauNom = TexteValeur(newValue);
        if (ancienNom == nouveauNom) return;
        UiaHelper.LeverProprieteConnecteeUia(this, AutomationElementIdentifiers.NameProperty, ancienNom, nouveauNom);
    }

    // Focus composite :
    // OnGotFocus transfère le focus au champ interne, donc
    // UIElement.Focus() rend faux et le SetFocusCore de base
    // levait « SetFocusFailed » après un focus réussi. Le
    // focus UIA va directement au champ de valeur.
    /// <inheritdoc/>
    protected override void SetFocusCore() => UiaHelper.FocaliserCible(_owner, _owner.ChampValeurUIA);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore()
        // Le focus clavier vit dans le champ interne (OnGotFocus y
        // transfère le focus) : IsKeyboardFocused du wrapper vaut
        // faux pendant la frappe, UIA doit rapporter le focus du
        // composite.
        => _owner.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // La marche visuelle de base crée le peer de chaque enfant
        // visuel sans garde : un enfant d'un template consommateur
        // dont OnCreateAutomationPeer lève faisait échouer
        // GetChildrenCore, donc UpdateSubtree à chaque layout. Repli
        // gardé enfant par enfant. Pastille Badge strictement
        // Raw-only (UIA-12, run 97c6278) : la marche de base la
        // promeut en enfant direct (les Grid/Border du template
        // n'ont aucun peer) — écartée des enfants, ItemStatus la
        // porte.
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch { return UiaHelper.CollecterPeersVisuels(Owner); }
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.RangeValue || patternInterface == PatternInterface.Value)
            return this;
        return base.GetPattern(patternInterface);
    }

    // IRangeValueProvider
    /// <summary>Borne minimale de la plage (RangeValue).</summary>
    public double Minimum => _owner.Minimum;
    /// <summary>Borne maximale de la plage (RangeValue).</summary>
    public double Maximum => _owner.Maximum;
    /// <summary>Valeur courante de la plage (RangeValue).</summary>
    public double Value => _owner.Value;
    /// <summary>Petit pas de la plage (RangeValue).</summary>
    public double SmallChange => PasEffectif();
    /// <summary>Grand pas de la plage (RangeValue).</summary>
    public double LargeChange
    {
        get
        {
            // Plafond fini : PasEffectif() * 10 débordait en +infini
            // pour un Increment énorme.
            double pas = PasEffectif();
            return pas > double.MaxValue / 10 ? double.MaxValue : pas * 10;
        }
    }
    /// <summary>Vrai si la valeur ne peut pas être réglée par UIA (RangeValue / Value).</summary>
    public bool IsReadOnly => !_owner.IsEnabled;

    /// <summary>Règle la valeur par UIA (bornée par la coercition du contrôle).</summary>
    public void SetValue(double value)
    {
        // Contrat des peers de base : désactivé =
        // ElementNotEnabledException
        // (RangeBaseAutomationPeer.SetValue), valeur non finie =
        // ArgumentException. Depuis D13, la validation du DP refuse
        // aussi NaN/±Infini ; le garde explicite garde
        // l'ArgumentException du contrat UIA (avec le nom du
        // paramètre) au lieu de celle du moteur DP. Hors bornes fini
        // : coercition, choix documenté du contrôle (la base lève
        // ArgumentOutOfRange).
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        if (!Compat.EstFini(value)) throw new ArgumentException("Invalid numeric value.", nameof(value));
        _owner.SetCurrentValue(NumericUpDownCustom.ValueProperty, value);
    }

    // IValueProvider
    string IValueProvider.Value => TexteValeur(_owner.Value);
    bool IValueProvider.IsReadOnly => IsReadOnly;

    void IValueProvider.SetValue(string value)
    {
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        if (value == null) throw new ArgumentNullException(nameof(value));
        // Plafond d'analyse : un texte géant venu d'un client UIA ne
        // lance pas un parse coûteux.
        if (value.Length > 256) throw new ArgumentException("Invalid numeric value.", nameof(value));
        // Invariant d'abord (aller-retour avec le getter invariant),
        // puis culture courante comme la frappe du champ (CommitText
        // : « 1,5 » en fr-CA doit marcher par UIA comme au clavier).
        // « NaN » / « Infinity » se parsent mais sont refusés : non
        // finis. Chiffres natifs : même normalisation que la frappe
        // (CommitText).
        value = BornesSecurite.NormaliserChiffresNatifs(value, CultureInfo.CurrentCulture);
        if ((!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
             && !double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out parsed))
            || !Compat.EstFini(parsed))
            throw new ArgumentException("Invalid numeric value.", nameof(value));
        _owner.SetCurrentValue(NumericUpDownCustom.ValueProperty, parsed);
    }

    private double PasEffectif() => PasEffectifPour(_owner.Increment);

    // Pas UIA effectif : |Increment| (le pas UIA est une
    // amplitude, toujours positive — RangeBase refuse un
    // pas négatif) ; 0 respecté (flèches immobiles =
    // pas UIA nul, audit 2026-12-05 : l'ancien repli à 1
    // inventait un pas que le clavier n'a pas) ; non
    // fini = repli 1 (inatteignable : CoerceIncrement
    // ramène déjà les non finis à 1).
    internal static double PasEffectifPour(double increment)
    {
        double pas = Math.Abs(increment);
        return Compat.EstFini(pas) ? pas : 1.0;
    }

    private static string TexteValeur(double value) => value.ToString(CultureInfo.InvariantCulture);
}
