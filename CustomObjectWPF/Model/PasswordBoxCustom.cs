// CustomObjectWPF — PasswordBoxCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security;
using System.Text.RegularExpressions;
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
/// PasswordBox classique avec coins arrondis (CornerRadius) et bordure
/// qui change au focus (FocusedBorderBrush).
/// NOTE : PasswordBox est une classe SCELLÉE en WPF — on ne peut pas
/// en hériter (erreur CS0509 : "cannot derive from sealed type").
/// Ce contrôle est donc un wrapper : il hérite de Control et contient
/// un vrai PasswordBox dans son template.
/// Mot de passe aligné sur le PasswordBox de WPF :
/// Password est une propriété CLR NON bindable (il n'y a plus de
/// PasswordProperty) — un Binding posé dessus n'a aucun effet, comme
/// sur le PasswordBox natif. On lit le mot de passe en code
/// (Password, ou SecurePassword pour une copie SecureString), on
/// réagit avec l'événement PasswordChanged, on vide avec Clear().
/// En interne, le mot de passe vit dans un SecureString ; les
/// chaînes transitoires inévitables sont documentées sur Password.
/// PasswordChar et MaxLength sont relayés au champ interne.
/// Défauts durs (audit sécurité 2027-01-01, lot A) : copie/
/// coupe/glisser refusés sur le champ interne, collage
/// plafonné en code à 65 536, bindings de template qui
/// exfiltreraient le clair (miroir ElementName, Path=
/// Password/SecurePassword) neutralisés à l'application du
/// template, PasswordChar nul/blanc coercé. SetValue UIA
/// reste permis par défaut (parité native,
/// AllowAutomationSetValue pour l'opt-out).
/// Template en XAML (Model/PasswordBoxCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_... sont
/// le contrat du template (voir [TemplatePart] ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_InnerPwd", Type = typeof(Controls.PasswordBox))]
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class PasswordBoxCustom : Control
{
    // Le template vit en XAML (Model/PasswordBoxCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur PasswordBoxCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static PasswordBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PasswordBoxCustom),
            new FrameworkPropertyMetadata(typeof(PasswordBoxCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(PasswordBoxCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(PasswordBoxCustom));
    }

    #region Dependency Properties

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCornerRadius));

    // Composante de coin saine (audit 2026-12-05, harmonisation
    // RA5.8 avec NumericUpDownCustom) : NaN, infini ou négatif
    // -> 0. Sans coercition, un CornerRadius NaN donnait une
    // géométrie NaN à PART_GlowBorder.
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
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »). "Mot de passe").
    /// Vide (défaut) = pas de texte d'aide.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(PasswordBoxCustom),
            new PropertyMetadata("", null, CoerceWatermark));

    // Plafond du texte d'aide (audit 2026-12-05, même famille
    // que Format/Prefix/Suffix de NumericUpDownCustom) : la
    // valeur effective est tronquée à 256 caractères — un
    // Watermark géant venu de données coûterait une mesure de
    // TextBlock démesurée à chaque layout. null devient ""
    // (le défaut). Coupe sans casser une paire de substitution.
    private static object CoerceWatermark(DependencyObject d, object baseValue)
    {
        string? texte = baseValue as string;
        if (texte == null) return "";
        return texte.Length <= 256
            ? texte
            : texte.Substring(0, char.IsHighSurrogate(texte[255]) ? 255 : 256);
    }

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// (Couleur pleine, sans opacité : c'est elle qui fait la
    /// différence avec le texte tapé.)
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

    /// <summary>
    /// Caractère affiché à la place de chaque lettre. Défaut : • (rond plein).
    /// </summary>
    public static readonly DependencyProperty PasswordCharProperty =
        DependencyProperty.Register(
            nameof(PasswordChar),
            typeof(char),
            typeof(PasswordBoxCustom),
            new PropertyMetadata('●', null,
                (d, v) => PasswordRevealCustom.CoercePasswordCharValue((char)v)));

    /// <summary>
    /// Longueur max du mot de passe (0 = illimitée, négatif ramené
    /// à 0). Précédent WPF : MaxLength contraint la
    /// frappe et le collage dans le champ interne, comme le
    /// PasswordBox natif — un Password posé en code plus long
    /// n'est PAS tronqué, il s'affiche en entier (SyncPasswordToInner
    /// lève temporairement la limite du champ interne pour la
    /// pose, puis la remet). La frappe suivante suit alors le
    /// comportement natif : saisie bloquée / tronquée par le champ
    /// interne tant que la longueur dépasse MaxLength, et la
    /// propriété Password se resynchronise sur ce que le champ
    /// contient. Changer MaxLength resynchronise l'affichage sur
    /// Password (la propriété reste la source de vérité).
    /// </summary>
    public static readonly DependencyProperty MaxLengthProperty =
        DependencyProperty.Register(
            nameof(MaxLength),
            typeof(int),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(0, OnMaxLengthChanged, CoerceMaxLength));

    // MaxLength négatif : ramené à 0 (illimité) en valeur
    // effective. Le PasswordBox natif refuse un MaxLength négatif
    // (exception) : le pousser tel quel par le Binding du champ
    // interne planterait au premier affichage.
    private static object CoerceMaxLength(DependencyObject d, object baseValue)
    {
        return Math.Max(0, (int)baseValue);
    }

    private static void OnMaxLengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // La limite a bougé : l'affichage se resynchronise sur
        // Password — sinon, baisser MaxLength sous la longueur
        // actuelle laissait propriété et champ interne
        // désynchronisés jusqu'à la prochaine frappe.
        if (d is PasswordBoxCustom c)
        {
            c.AppliquerPlafondInterne();
            c.SyncPasswordToInner();
        }
    }

    // Plafond du champ interne posé en code (audit
    // 2027-01-01, F14) : le Binding Cap du template livré
    // n'est pas la seule garde contre un collage géant.
    private void AppliquerPlafondInterne()
        => _innerPwd?.SetCurrentValue(Controls.PasswordBox.MaxLengthProperty,
            MaxLengthCapConverter.Cap(MaxLength));

    // Vrai si le mot de passe dépasse la limite (0 = illimitée).
    // Logique pure, extraite en test console.
    private static bool DepasseMaxLength(string? password, int maxLength) =>
        maxLength > 0 && (password?.Length ?? 0) > maxLength;

    // Même verdict à partir de la seule longueur : le chemin
    // SecureString décide de lever la limite du champ interne
    // sans matérialiser le mot de passe en chaîne. Logique pure,
    // extraite en test console.
    internal static bool DepasseMaxLengthLongueur(int longueur, int maxLength) =>
        maxLength > 0 && longueur > maxLength;

    /// <summary>
    /// Autorise un client d'automatisation (UIA) à poser le
    /// mot de passe par ValuePattern.SetValue. VRAI par
    /// défaut : parité du PasswordBox natif et contrat
    /// d'accessibilité/automatisation existant. Faux =
    /// opt-out (SetValue lève ElementNotEnabledException,
    /// IsReadOnly UIA vrai).
    /// </summary>
    public static readonly DependencyProperty AllowAutomationSetValueProperty =
        DependencyProperty.Register(
            nameof(AllowAutomationSetValue),
            typeof(bool),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(true));

    /// <summary>Autorise SetValue UIA (vrai par défaut, parité native ; faux = opt-out).</summary>
    [Category("Comportement")]
    [Description("Autorise un client UIA à poser le mot de passe par SetValue. Vrai par défaut (parité PasswordBox natif) ; faux refuse l'écriture UIA.")]
    public bool AllowAutomationSetValue
    {
        get => (bool)GetValue(AllowAutomationSetValueProperty);
        set => SetValue(AllowAutomationSetValueProperty, value);
    }

    /// <summary>
    /// Vide le mot de passe au déchargement du contrôle.
    /// FAUX par défaut (la valeur survit à un changement
    /// d'onglet) ; vrai = le secret ne survit pas au
    /// déchargement, PasswordChanged part si non vide.
    /// </summary>
    public static readonly DependencyProperty ClearOnUnloadProperty =
        DependencyProperty.Register(
            nameof(ClearOnUnload),
            typeof(bool),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(false));

    /// <summary>Vide le mot de passe au déchargement (faux par défaut).</summary>
    [Category("Comportement")]
    [Description("Vide le mot de passe quand le contrôle est déchargé. Faux par défaut.")]
    public bool ClearOnUnload
    {
        get => (bool)GetValue(ClearOnUnloadProperty);
        set => SetValue(ClearOnUnloadProperty, value);
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(PasswordBoxCustom),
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
    /// requis », « pas de négatifs ») restent à l'app.
    /// IsValid (CustomRegex) n'y est pas lié (rapport Samuel
    /// v0.1.87) : c'est le verdict seul, sans message, sans
    /// espace réservé et sans bordure imposés — l'app qui
    /// veut afficher l'erreur pose elle-même ValidationState
    /// et ValidationMessage à partir d'IsValid.
    /// </summary>
    public static readonly DependencyProperty ValidationStateProperty =
        DependencyProperty.Register(
            nameof(ValidationState),
            typeof(ValidationState?),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, ValidationHelper.CoercerEtat));

    /// <summary>
    /// Message affiché dans la rangée réservée quand l'état
    /// effectif est Error ou Success (en Normal seulement si
    /// ShowNormalValidationMessage est vrai). null ou vide
    /// (défaut) = bordure seule. Un message plus long que ValidationMessageLines
    /// lignes est tronqué « … » : la hauteur ne grandit
    /// jamais. L'affichage est borné à 1 000 caractères
    /// (la propriété, elle, n'est jamais modifiée).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageProperty =
        DependencyProperty.Register(
            nameof(ValidationMessage),
            typeof(string),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged));

    /// <summary>
    /// État réellement rendu : le verdict de l'app seul
    /// (IsValid / CustomRegex n'y participent pas). null =
    /// validation éteinte.
    /// Lecture seule : l'app le lit (ex. bouton « Envoyer »
    /// actif seulement si aucun champ n'est en Error).
    /// </summary>
    private static readonly DependencyPropertyKey EffectiveValidationStatePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(EffectiveValidationState),
            typeof(ValidationState?),
            typeof(PasswordBoxCustom),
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
            typeof(PasswordBoxCustom),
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
            typeof(PasswordBoxCustom),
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
            typeof(PasswordBoxCustom),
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
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(PasswordBoxCustom),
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
            typeof(PasswordBoxCustom),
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
            typeof(PasswordBoxCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged),
            value => value is BadgePosition position && Compat.EnumDefini(position));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;

    #endregion

    #region Événement PasswordChanged

    /// <summary>
    /// Se déclenche quand le mot de passe change (frappe, pose en
    /// code, Clear), comme le PasswordBox de WPF. Poser la même
    /// valeur ne déclenche rien. Le mot de passe se lit dans
    /// Password ou SecurePassword (v59, lot 3 : Password n'est
    /// plus bindable, l'événement est le canal de notification).
    /// En XAML : PasswordChanged="MonMotDePasse_PasswordChanged".
    /// En code : monMotDePasse.PasswordChanged += (s, e) => { string n = monMotDePasse.Password; };
    /// </summary>
    public static readonly RoutedEvent PasswordChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PasswordChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(PasswordBoxCustom));

    /// <summary>PasswordChanged.</summary>
    public event RoutedEventHandler PasswordChanged
    {
        add => AddHandler(PasswordChangedEvent, value);
        remove => RemoveHandler(PasswordChangedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>
    /// Le mot de passe. Propriété CLR NON bindable,
    /// comme le PasswordBox de WPF : il n'existe pas de
    /// PasswordProperty, un Binding posé sur Password n'a donc
    /// aucun effet (le texte clair ne voyage jamais dans une
    /// source de Binding). Lecture et écriture en code seulement :
    /// la frappe lève PasswordChanged, Clear() vide le champ.
    /// Poser null vaut poser "" (le PasswordBox natif ne retourne
    /// jamais null). Posé plus long que MaxLength, il est conservé
    /// tel quel et affiché en entier : MaxLength contraint la
    /// frappe et le collage, pas les poses en code (v58, W14 —
    /// voir MaxLength).
    /// Sécurité, en toute honnêteté : le mot de passe est stocké
    /// dans un SecureString interne et la frappe est adoptée via
    /// SecurePassword du champ interne, sans chaîne. Trois
    /// chaînes transitoires restent inévitables : le get de cette
    /// propriété (une string est immuable et non effaçable — pour
    /// un vrai secret, préfère SecurePassword), la pose dans le
    /// PasswordBox interne (son API n'accepte qu'une string) et
    /// le match CustomRegex (Regex exige une string ; plafond
    /// texte 1 000 000, pose au-delà de 65 536 tronquée au
    /// stockage et invalide — voir CustomRegex). Aucune n'est
    /// journalisée. Ne jamais poser un vrai secret en XAML
    /// littéral : il vivrait en source et en BAML.
    /// Patron MVVM : un attached behavior côté app qui écoute
    /// PasswordChanged et pousse SecurePassword (ou Password)
    /// dans le ViewModel — la librairie n'impose aucun helper
    /// qui retiendrait le clair par défaut (exemple au README).
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Password
    {
        get
        {
            // Affinité de thread : le PasswordBox natif lève hors thread
            // UI ; sans VerifyAccess, une lecture hors thread courait
            // contre le remplacement du SecureString (lecture d'un
            // SecureString disposé).
            VerifyAccess();
            return ExtraireMotDePasseTransitoire();
        }
        set
        {
            VerifyAccess();
            // Longueur brute retenue avant troncature SecureString
            // (65536) : la borne de validation regex doit voir le
            // dépassement même si le stockage est tronqué (SEC-20).
            _longueurPoseeBrute = value?.Length ?? 0;
            PoserMotDePasse(SecurePasswordHelper.CreerSecureString(value), synchroniserInterne: true);
        }
    }

    /// <summary>
    /// Copie défensive du mot de passe en SecureString (v59,
    /// lot 3), comme PasswordBox.SecurePassword : chaque lecture
    /// retourne une copie indépendante — la modifier ou la
    /// disposer ne touche pas le mot de passe du contrôle.
    /// L'appelant possède la copie (using / Dispose).
    /// Thread d'interface seulement (contrat, parité
    /// PasswordBox natif) : lire un mot de passe depuis un
    /// thread d'arrière-plan lève InvalidOperationException
    /// (VerifyAccess), comme le natif — seul Clear() est
    /// renvoyé (TPL-10), car il ne transporte aucune valeur
    /// sensible vers l'appelant.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SecureString SecurePassword
    {
        get
        {
            VerifyAccess();
            return SecurePasswordHelper.CopierSecureString(_motDePasseSecurise);
        }
    }

    /// <summary>
    /// Vide le mot de passe (champ interne inclus), comme
    /// PasswordBox.Clear(). Lève PasswordChanged si le champ
    /// n'était pas déjà vide. Appelable depuis n'importe
    /// quel thread (TPL-10) : renvoyé en synchrone sur le
    /// thread d'interface — les champs sont vidés et
    /// PasswordChanged est levé avant le retour. (Password
    /// et SecurePassword, eux, gardent l'affinité de thread
    /// native : voir leurs documentations.)
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public void Clear()
    {
        // Repli d'arrêt : le renvoi abandonné pendant l'arrêt du
        // Dispatcher laissait le mot de passe en mémoire sans signal
        // (le résumé promettait le vidage avant retour).
        // SecureString.Clear est sûr hors thread : vider au moins le
        // secret stocké ; les champs visuels et PasswordChanged ne
        // peuvent plus partir (le Dispatcher s'arrête), TraceWarning
        // le nomme.
        if (!Dispatcher.CheckAccess() && Dispatcher.HasShutdownStarted)
        {
            try { _motDePasseSecurise.Clear(); } catch { /* déjà disposé */ }
            _longueurPoseeBrute = 0;
            System.Diagnostics.Trace.TraceWarning(
                "PasswordBoxCustom.Clear : Dispatcher en arrêt — secret stocké vidé, champs et événement non levés.");
            return;
        }
        RenvoiUI.Executer(this, ClearCore, "PasswordBoxCustom.Clear");
    }

    private void ClearCore()
    {
        VerifyAccess();
        _longueurPoseeBrute = 0;
        PoserMotDePasse(new SecureString(), synchroniserInterne: true);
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

    /// <summary>Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »).</summary>
    [Category("Texte")]
    [Description("Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »).")]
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

    /// <summary>Caractère affiché à la place de chaque lettre.</summary>
    [Category("Comportement")]
    [Description("Caractère affiché à la place de chaque lettre.")]
    public char PasswordChar
    {
        get => (char)GetValue(PasswordCharProperty);
        set => SetValue(PasswordCharProperty, value);
    }

    /// <summary>Longueur max du mot de passe (0 = illimitée, négatif ramené à 0).</summary>
    [Category("Comportement")]
    [Description("Longueur max du mot de passe (0 = illimitée, négatif ramené à 0).")]
    public int MaxLength
    {
        get => (int)GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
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

    /// <summary>État effectif rendu (verdict de l'app seul). Lecture seule.</summary>
    [Category("Validation")]
    [Description("État réellement rendu : le verdict de l'app seul, IsValid n'y est pas lié. Lecture seule.")]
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

    private Controls.PasswordBox? _innerPwd;
    private Controls.TextBlock? _watermark;

    // Le mot de passe, en SecureString : jamais stocké en string
    // ni dans une DependencyProperty. Remplacé (et l'ancien
    // disposé) à chaque changement effectif.
    private SecureString _motDePasseSecurise = new();

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Garde anti-boucle : quand on copie la valeur dans le champ interne,
    // PasswordChanged se redéclenche — sans ce flag, ça se recopierait
    // en boucle (voir PasswordRevealCustom).
    private bool _isSyncing;

    // Réentrance de synchronisation (audit 2027-01-01, F10) :
    // Clear() appelé par un handler pendant une pose est
    // rejoué après la passe, pas avalé par la garde.
    private bool _syncEnAttente;

    #endregion

    #region Constructeur

    /// <summary>PasswordBoxCustom().</summary>
    public PasswordBoxCustom()
    {
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Le wrapper est l'arrêt Tab (le champ interne porte
        // KeyboardNavigation.IsTabStop=False dans le template) et
        // OnGotFocus transfère au champ interne : une seule
        // tabulation, comme un PasswordBox normal — même patron
        // que PasswordRevealCustom et NumericUpDownCustom
        // (audit 2026-12-05 : Focusable=false rendait Focus()
        // sans effet pour l'app et laissait un anneau mort au
        // clic sur le Padding).

        // Taille de base + bordure + fond comme le PasswordBox d'origine :
        // sans ça, le contrôle apparaît minuscule, sans bordure et sans
        // fond (Control n'a pas de BorderBrush/BorderThickness/Background
        // par défaut). Posés avec SetCurrentValue : un Style ou une valeur
        // en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);

        // Mêmes défauts neutres que TextBoxCustom (voir son constructeur).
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
        Unloaded += OnUnloaded;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (!ClearOnUnload) return;
        _longueurPoseeBrute = 0;
        PoserMotDePasse(new SecureString(), synchroniserInterne: true);
    }
    /// <summary>Transfert inter-thread des DP héritées (FUZZ-01 itération 7b).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        // La réserve du message suit la police du champ.
        if (e.Property == FontSizeProperty || e.Property == FontFamilyProperty
            || e.Property == FontStyleProperty || e.Property == FontWeightProperty
            || e.Property == FontStretchProperty)
            RefreshValidation();
        FreezableHelper.TransfertHeriteSurChangement(this, e);
    }


    #endregion

    #region Callbacks

    /// <summary>
    /// Regex personnalisé : ta propre règle pour le
    /// mot de passe, vérifiée à chaque frappe. Le pattern est entouré
    /// de ^(?:...)$ en interne : il doit matcher le mot de passe EN
    /// ENTIER, pas juste un bout (comme InputMask sur TextBoxCustom).
    /// null ou vide (défaut) = pas de règle custom, IsValid reste vrai.
    /// Un mot de passe vide est toujours valide : IsValid signifie
    /// « format correct ou vide », pas « champ requis rempli » — une
    /// app qui exige un mot de passe doit vérifier la présence
    /// séparément. La saisie n'est jamais bloquée. Plafonds de
    /// sécurité : un pattern de plus de 4096
    /// caractères est invalide sans compilation (IsRegexValid faux,
    /// RegexError explique), un mot de passe de plus de
    /// 1 000 000 de caractères est invalide sans lancer le regex,
    /// et une pose de plus de 65 536 caractères (plafond
    /// SecureString : le stockage est tronqué là où le
    /// PasswordBox natif lèverait) est invalide sans lancer le
    /// regex sur le préfixe tronqué (SEC-36).
    /// </summary>
    public static readonly DependencyProperty CustomRegexProperty =
        DependencyProperty.Register(
            nameof(CustomRegex),
            typeof(string),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnCustomRegexChanged));

    /// <summary>Regex personnalisé : ta propre règle pour le mot de passe, vérifiée à chaque frappe.</summary>
    [Category("Comportement")]
    [Description("Regex personnalisé (nouveau v46) : ta propre règle pour le mot de passe, vérifiée à chaque frappe.")]
    public string? CustomRegex
    {
        get => (string?)GetValue(CustomRegexProperty);
        set => SetValue(CustomRegexProperty, value);
    }

    private static void OnCustomRegexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordBoxCustom c)
        {
            c.CompileCustomRegex();
            c.ValidateCustomRegex();
        }
    }

    /// <summary>
    /// Vrai quand le mot de passe matche CustomRegex (ou quand il n'y
    /// a pas de regex custom). Lecture seule : calculé à chaque frappe
    /// et quand CustomRegex change. Faux aussi quand le regex lui-même
    /// est mal formé (voir IsRegexValid / RegexError). Un mot de
    /// passe vide est toujours valide : IsValid signifie « format
    /// correct ou vide », pas « champ requis rempli ».
    /// </summary>
    private static readonly DependencyPropertyKey IsValidPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsValid),
            typeof(bool),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(true));

    /// <summary>Identifie la propriété de dépendance IsValid.</summary>
    public static readonly DependencyProperty IsValidProperty =
        IsValidPropertyKey.DependencyProperty;

    /// <summary>IsValid.</summary>
    [Category("Comportement")]
    public bool IsValid
    {
        get => (bool)GetValue(IsValidProperty);
        private set => SetValue(IsValidPropertyKey, value);
    }

    // Validateur de regex : vrai quand CustomRegex est un
    // pattern valide (ou quand il n'y en a pas). Faux quand le
    // pattern est mal formé — dans ce cas le contrôle NE
    // L'EXÉCUTE PAS, IsValid devient faux, et RegexError dit
    // pourquoi. Ça te le dit juste en posant le regex, pas
    // besoin d'essayer.
    private static readonly DependencyPropertyKey IsRegexValidPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsRegexValid),
            typeof(bool),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(true));

    /// <summary>Identifie la propriété de dépendance IsRegexValid.</summary>
    public static readonly DependencyProperty IsRegexValidProperty =
        IsRegexValidPropertyKey.DependencyProperty;

    /// <summary>IsRegexValid.</summary>
    [Category("Comportement")]
    public bool IsRegexValid
    {
        get => (bool)GetValue(IsRegexValidProperty);
        private set => SetValue(IsRegexValidPropertyKey, value);
    }

    // Message d'erreur du regex quand il est mal formé (null quand
    // il est valide). Lecture seule. Ex. : "Quantifier {x,y} following
    // nothing" pour un pattern comme "{3}".
    private static readonly DependencyPropertyKey RegexErrorPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(RegexError),
            typeof(string),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance RegexError.</summary>
    public static readonly DependencyProperty RegexErrorProperty =
        RegexErrorPropertyKey.DependencyProperty;

    /// <summary>RegexError.</summary>
    [Category("Comportement")]
    public string? RegexError
    {
        get => (string?)GetValue(RegexErrorProperty);
        private set => SetValue(RegexErrorPropertyKey, value);
    }

    private Regex? _customRegex;
    private bool _customRegexInvalid;
    private string? _customRegexError;

    // Plafonds regex : le timeout de 100 ms borne UN match, pas
    // la compilation d'un pattern géant ni la somme des
    // validations par frappe. LongueurMaxPatternRegex : au-delà,
    // le pattern est invalide sans compilation.
    // LongueurMaxTexteRegex : au-delà, le mot de passe est
    // invalide sans lancer le regex. RegexCacheMax : nombre de
    // patterns compilés gardés en cache (purge totale au-delà).
    // Mêmes valeurs que TextBoxCustom et PasswordRevealCustom
    // (RA5.8).
    internal const int LongueurMaxPatternRegex = 4096;
    internal const int LongueurMaxTexteRegex = 1000000;
    internal const int RegexCacheMax = 32;

    // Cache de compilation borné (v59, lot 2C) : un Binding qui
    // pousse des patterns en boucle ne recompile plus le même
    // pattern. Les patterns au-delà du plafond n'y entrent jamais
    // (leur clé géante resterait en mémoire). Regex est
    // thread-safe en lecture (IsMatch) ; le verrou ne protège que
    // le dictionnaire.
    private static readonly Dictionary<string, (Regex? Regex, string? Erreur)> CacheRegexCustom = new(StringComparer.Ordinal);
    private static readonly object VerrouCacheRegexCustom = new();

    // Moteur NonBacktracking (décision D15, audit 2e ronde) :
    // RegexOptions.NonBacktracking (.NET 7+) garantit un temps
    // linéaire — un motif catastrophique ((a+)+$...) ne peut
    // plus exploser en backtracking. La librairie cible aussi
    // net6 sans #if : la valeur est résolue par Enum.TryParse
    // sur le nom du membre — sur net6 il n'existe pas, TryParse
    // rend faux et le champ vaut None (moteur classique +
    // timeout de 100 ms, comportement d'avant) ; sur net8/10 il
    // vaut NonBacktracking. Résolu une fois, en champ statique.
    private static readonly RegexOptions OptionsNonBacktracking =
        Enum.TryParse<RegexOptions>("NonBacktracking", out RegexOptions options) ? options : RegexOptions.None;

    // Retourne le Regex compilé (ancré \A(?:...)\z, timeout
    // 100 ms) et son erreur éventuelle pour un pattern. Ne lève
    // jamais : pattern mal formé ou trop long = Regex null et
    // Erreur remplie. Même ancrage strict et même timeout qu'avant
    // (v57, C9/C2) : le $ de .NET matcherait avant un \n final,
    // \z exige la vraie fin ; un regex catastrophique
    // ((x+x+)+y...) ne gèle plus le thread UI (au timeout,
    // ValidateCustomRegex traite le mot de passe comme invalide).
    // Moteur (décision D15, audit 2e ronde) : NonBacktracking
    // d'abord quand le runtime le fournit (net8/10) et que le
    // motif le permet — temps linéaire garanti, avec un
    // timeout généreux de 2 s sur ce chemin : mesuré le 2026-12-05, un match
    // NonBacktracking à froid sur 100 000 caractères prend
    // ~300 ms (2 ms à chaud) ; le timeout de 100 ms calibré
    // pour le moteur classique rendait donc invalides des
    // textes légitimes (plafond documenté 1M). La garantie
    // linéaire fait le travail anti-ReDoS ; les 2 s restent
    // un filet contre un DFA pathologique. Repli
    // moteur classique sinon (net6, motif incompatible) :
    // timeout de 100 ms conservé, inchangé.
    // Profondeur d'imbrication des groupes (audit 2026-12-05) :
    // l'analyseur de Regex est récursif ; un pattern de 4096
    // parenthèses ouvrantes peut partir en
    // StackOverflowException à la compilation, non rattrapable.
    // Au-delà de 100 niveaux, le pattern est invalide sans
    // compilation. Comptage prudent : échappements et classes
    // de caractères respectés.
    private static bool ProfondeurRegexExcessive(string pattern)
    {
        int profondeur = 0;
        bool dansClasse = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '\\') { i++; continue; }
            if (dansClasse)
            {
                if (c == ']') dansClasse = false;
                continue;
            }
            if (c == '[') dansClasse = true;
            else if (c == '(')
            {
                profondeur++;
                if (profondeur > 100) return true;
            }
            else if (c == ')' && profondeur > 0) profondeur--;
        }
        return false;
    }

    private static (Regex? Regex, string? Erreur) ObtenirRegexCustom(string pattern)
    {
        if (pattern.Length > LongueurMaxPatternRegex)
            return (null, "Pattern trop long (maximum 4096 caractères).");
        if (ProfondeurRegexExcessive(pattern))
            return (null, "Pattern trop imbriqué (maximum 100 niveaux de groupes).");
        lock (VerrouCacheRegexCustom)
        {
            if (CacheRegexCustom.TryGetValue(pattern, out (Regex? Regex, string? Erreur) enCache))
                return enCache;
        }
        (Regex? Regex, string? Erreur) entree;
        string motifAncre = "\\A(?:" + pattern + ")\\z";
        try
        {
            // NonBacktracking actif : pas de timeout — sa garantie de
            // temps linéaire remplace le timeout (mesuré 2026-12-05 :
            // 100k caractères = 300 ms à froid, 94 ms à chaud ; le
            // timeout de 100 ms calibré pour le moteur classique
            // rendait invalides des textes légitimes de 100k/1M).
            // Sur net6 (OptionsNonBacktracking == None) : moteur
            // classique, timeout de 100 ms conservé.
            entree = (new Regex(motifAncre, OptionsNonBacktracking, OptionsNonBacktracking != RegexOptions.None ? TimeSpan.FromSeconds(2) : TimeSpan.FromMilliseconds(100)), null);
        }
        catch (Exception ex) when (ex is NotSupportedException
                                    || (ex is ArgumentException && OptionsNonBacktracking != RegexOptions.None))
        {
            // Motif incompatible avec NonBacktracking
            // (backreference, lookaround, groupe atomique... :
            // NotSupportedException à la construction) ou refusé
            // par son analyse : repli sur le moteur classique,
            // même ancrage et même timeout de 100 ms — la
            // validation reste correcte, bornée par le timeout.
            // Si le motif est vraiment mal formé, la construction
            // classique lève à son tour : son message est
            // l'erreur rapportée (pas celui de NonBacktracking).
            try
            {
                entree = (new Regex(motifAncre, RegexOptions.None, TimeSpan.FromMilliseconds(100)), null);
            }
            catch (ArgumentException exClassique)
            {
                entree = (null, exClassique.Message);
            }
        }
        catch (ArgumentException ex)
        {
            entree = (null, ex.Message);
        }
        lock (VerrouCacheRegexCustom)
        {
            if (CacheRegexCustom.Count >= RegexCacheMax && !CacheRegexCustom.ContainsKey(pattern))
                CacheRegexCustom.Clear();
            CacheRegexCustom[pattern] = entree;
        }
        return entree;
    }

    // Compile le regex custom une fois (au lieu de le recompiler à
    // chaque frappe). Un pattern mal formé ou trop long ne plante
    // pas : _customRegexInvalid est vrai, le message est gardé
    // dans _customRegexError, et ValidateCustomRegex met IsValid à
    // faux avec IsRegexValid à faux — le regex n'est jamais
    // exécuté.
    private void CompileCustomRegex()
    {
        _customRegexInvalid = false;
        _customRegex = null;
        _customRegexError = null;
        if (string.IsNullOrEmpty(CustomRegex)) return;
        (_customRegex, _customRegexError) = ObtenirRegexCustom(CustomRegex);
        _customRegexInvalid = _customRegex == null;
    }

    // Recalcule IsValid + IsRegexValid + RegexError. Appelé à chaque
    // changement de mot de passe et quand CustomRegex change.
    // Règles : regex mal formé = IsValid faux, IsRegexValid faux,
    // RegexError = message ; pas de regex = valide ; mot de passe
    // vide = valide ; sinon IsValid = le mot de passe matche le regex.
    private void ValidateCustomRegex()
    {
        if (_customRegexInvalid)
        {
            IsValid = false;
            IsRegexValid = false;
            RegexError = _customRegexError;
        }
        else if (_customRegex == null)
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasse == 0)
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasseValidation > LongueurMaxTexteRegex)
        {
            // Mot de passe géant (v59, lot 2C) : invalide sans
            // lancer le regex (agrégat par frappe sur le thread
            // UI). Le pattern reste valide : même verdict qu'un
            // non-match.
            IsValid = false;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasseValidation > LongueurMotDePasse)
        {
            // Pose tronquée au plafond SecureString (audit
            // 2026-12-05) : la longueur brute dépasse le stocké,
            // le regex ne peut pas juger la vraie valeur — le
            // lancer sur le préfixe tronqué rendait un verdict
            // faux (valide si le préfixe matche). Invalide sans
            // lancer le regex, comme un non-match.
            IsValid = false;
            IsRegexValid = true;
            RegexError = null;
        }
        else
        {
            // Timeout regex (v57, C2) : un regex catastrophique qui
            // dépasse 100 ms lève RegexMatchTimeoutException — le mot
            // de passe est alors invalide, sans gel ni crash. Le regex
            // reste « valide » (IsRegexValid vrai) : il est bien formé,
            // il n'a juste pas fini à temps.
            bool matches;
            try
            {
                matches = _customRegex.IsMatch(ExtraireMotDePasseTransitoire());
            }
            catch (RegexMatchTimeoutException)
            {
                matches = false;
            }
            if (matches)
            {
                IsValid = true;
                IsRegexValid = true;
                RegexError = null;
            }
            else
            {
                IsValid = false;
                IsRegexValid = true;
                RegexError = null;
            }
        }
    
        // IsValid est le verdict seul (rapport Samuel
        // v0.1.87) : il ne pilote ni ValidationState, ni
        // message, ni espace réservé, ni bordure. L'app lit
        // IsValid et pose elle-même ValidationState /
        // ValidationMessage si elle veut un affichage.
}

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordBoxCustom pwd)
        {
            pwd.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordBoxCustom pwd)
        {
            pwd.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(pwd, e.OldValue as string, e.NewValue as string);
        }
    }

    #endregion

    #region Synchronisation

    // Longueur du mot de passe sans le matérialiser.
    private int LongueurMotDePasse => _motDePasseSecurise.Length;

    // Longueur de la dernière pose par la propriété Password
    // (avant troncature à 65536), -1 si le contenu vient de la
    // frappe. Sert uniquement à la borne de validation regex.
    private int _longueurPoseeBrute = -1;

    private int LongueurMotDePasseValidation =>
        _longueurPoseeBrute > _motDePasseSecurise.Length
            ? _longueurPoseeBrute
            : _motDePasseSecurise.Length;

    private string ExtraireMotDePasseTransitoire() =>
        SecurePasswordHelper.ExtrairePrefixe(_motDePasseSecurise, int.MaxValue);

    // Pose centrale : remplace le SecureString si la valeur
    // change vraiment (même valeur = aucun événement, comme
    // l'ancien callback DP), synchronise le champ interne au
    // besoin, rafraîchit le watermark, revalide, puis lève
    // PasswordChanged (sauf SilentUpdate, comme avant). nouveau
    // est consommé : disposé si inchangé, adopté sinon.
    private void PoserMotDePasse(SecureString nouveau, bool synchroniserInterne)
    {
        // Frappe (synchroniserInterne faux) : le contenu stocké
        // redevient la vérité, la longueur brute posée s'efface.
        if (!synchroniserInterne) _longueurPoseeBrute = -1;
        if (SecurePasswordHelper.SecureStringsEgaux(_motDePasseSecurise, nouveau))
        {
            nouveau.Dispose();
            if (synchroniserInterne) SyncPasswordToInner();
            RefreshWatermark();
            // Même stockage tronqué mais longueur brute différente
            // (deux poses > 65536) : la validation doit suivre.
            ValidateCustomRegex();
            return;
        }
        _motDePasseSecurise.Dispose();
        _motDePasseSecurise = nouveau;
        if (synchroniserInterne) SyncPasswordToInner();
        RefreshWatermark();
        ValidateCustomRegex();
        if (!SilentUpdate.IsSilent) RaiseEvent(new RoutedEventArgs(PasswordChangedEvent, this));
        // Accessibilité (UIA) : signaler le changement sans jamais
        // exposer le mot de passe (ancienne/nouvelle = vide).
        LeverChangementValeurUIA(string.Empty, string.Empty);
    }

    // Le texte d'aide n'apparaît que champ vide. Piloté en code
    // : l'ancien trigger lisait la DP Password, qui n'existe
    // plus — la longueur du SecureString suffit, sans
    // matérialiser le mot de passe.
    private void RefreshWatermark()
    {
        if (_watermark != null)
            _watermark.Visibility = LongueurMotDePasse == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>
    /// Copie le mot de passe dans le champ interne (si différent,
    /// comparé en SecureString). Appelé quand Password change en
    /// code, quand MaxLength change, et au chargement du template.
    /// Précédent WPF : un mot de passe posé en code
    /// plus long que MaxLength s'affiche en entier — MaxLength ne
    /// contraint que la frappe. Pour que la pose ne soit pas
    /// tronquée par le champ interne, sa limite est levée le
    /// temps de la pose (SetCurrentValue : le Binding de
    /// MaxLength survit), puis remise. La frappe suivante est
    /// alors bloquée / tronquée par le champ interne, comme un
    /// PasswordBox natif, et InnerPwd_PasswordChanged adopte le
    /// contenu réel du champ. La pose elle-même passe par une
    /// chaîne transitoire : l'API du PasswordBox natif n'a pas
    /// de poseur SecureString (voir Password).
    /// </summary>
    private void SyncPasswordToInner()
    {
        if (_innerPwd == null) return;
        if (_isSyncing)
        {
            _syncEnAttente = true;
            return;
        }
        _isSyncing = true;
        try
        {
            do
            {
                _syncEnAttente = false;
                SyncPasswordToInnerUneFois();
            }
            while (_syncEnAttente);
        }
        finally
        {
            _isSyncing = false;
            _syncEnAttente = false;
            // Exception de handler pendant une pose vide : le
            // champ interne ne retient pas l'ancien secret.
            try
            {
                if (LongueurMotDePasse == 0 && _innerPwd != null)
                {
                    using SecureString copie = _innerPwd.SecurePassword;
                    if (copie.Length > 0) _innerPwd.Password = string.Empty;
                }
            }
            catch { /* nettoyage best-effort */ }
        }
    }

    private void SyncPasswordToInnerUneFois()
    {
        if (_innerPwd == null) return;
        using SecureString copieInterne = _innerPwd.SecurePassword;
        if (SecurePasswordHelper.SecureStringsEgaux(copieInterne, _motDePasseSecurise)) return;
        string pwd = ExtraireMotDePasseTransitoire();
        if (DepasseMaxLengthLongueur(LongueurMotDePasse, MaxLength))
        {
            _innerPwd.SetCurrentValue(Controls.PasswordBox.MaxLengthProperty, 0);
            try
            {
                _innerPwd.Password = pwd;
            }
            finally
            {
                _innerPwd.SetCurrentValue(Controls.PasswordBox.MaxLengthProperty, MaxLengthCapConverter.Cap(MaxLength));
            }
        }
        else
        {
            _innerPwd.Password = pwd;
        }
    }

    private void InnerPwd_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_isSyncing || _innerPwd == null) return;
        // Adoption via SecurePassword (copie du champ interne) :
        // la frappe ne crée aucune chaîne côté librairie.
        PoserMotDePasse(_innerPwd.SecurePassword, synchroniserInterne: false);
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
        if (d is PasswordBoxCustom control) control.RefreshValidation();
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
            // IsValid découplé (rapport Samuel v0.1.87) :
            // aucune règle interne ne s'invite dans le
            // mécanisme partagé sur les Password.
            regleInterneActive: false,
            regleInterneInvalide: false,
            messageInterne: null,
            afficherMessageInterne: false,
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

    #region Template

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new PasswordBoxCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour
    // les clients d'accessibilité, seulement si un client
    // écoute. FromElement : ne pas créer le peer pour un
    // contrôle qu'aucun client n'a encore visité.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        UiaHelper.LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(this), 
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA, audit 2026-12-05) : après
    // (ré)application du template, le champ interne a changé
    // — re-lier son peer (EventsSource) au peer du composite
    // et invalider celui-ci (le fournisseur Text délégué
    // pointait sur l'ancien champ).
    private void RelierPeerInterneUIA()
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is PasswordBoxCustomAutomationPeer peer)
        {
            peer.RelierChampInterne();
            peer.InvalidatePeer();
        }
    }

    // Durcissement du champ interne (audit 2027-01-01,
    // F07/F14) : plafond en code, dépôt refusé, copie/coupe
    // refusées, collage plafonné, miroirs d'exfiltration du
    // template neutralisés avant la première pose.
    private void DurcirChampInterne()
    {
        if (_innerPwd == null) return;
        BindingOperations.ClearBinding(_innerPwd, Controls.PasswordBox.MaxLengthProperty);
        _innerPwd.AllowDrop = false;
        AppliquerPlafondInterne();
        DataObject.RemoveCopyingHandler(_innerPwd, ChampInterne_Copying);
        DataObject.AddCopyingHandler(_innerPwd, ChampInterne_Copying);
        DataObject.RemovePastingHandler(_innerPwd, ChampInterne_Pasting);
        DataObject.AddPastingHandler(_innerPwd, ChampInterne_Pasting);
    }

    private void RetirerDurcissementChampInterne(Controls.PasswordBox champ)
    {
        DataObject.RemoveCopyingHandler(champ, ChampInterne_Copying);
        DataObject.RemovePastingHandler(champ, ChampInterne_Pasting);
    }

    private void ChampInterne_Copying(object sender, DataObjectCopyingEventArgs e)
        => e.CancelCommand();

    private void ChampInterne_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.CommandCancelled) return;
        string? texte = null;
        try
        {
            if (e.DataObject.GetDataPresent(DataFormats.UnicodeText))
                texte = e.DataObject.GetData(DataFormats.UnicodeText) as string;
            else if (e.DataObject.GetDataPresent(DataFormats.Text))
                texte = e.DataObject.GetData(DataFormats.Text) as string;
        }
        catch { texte = null; }
        if (texte == null || texte.Length > SecurePasswordHelper.LongueurMaxSecureString)
            e.CancelCommand();
    }

    // Même balayage que PasswordRevealCustom : élément lié
    // par ElementName=PART_InnerPwd ou Path=Password/
    // SecurePassword = exfiltration sans code, neutralisée.
    private void NeutraliserBindingsTemplate()
    {
        DependencyProperty[] proprietes =
        {
            Controls.TextBlock.TextProperty,
            Controls.TextBox.TextProperty,
            ContentControl.ContentProperty,
            HeaderedContentControl.HeaderProperty,
            FrameworkElement.TagProperty,
            FrameworkElement.DataContextProperty,
            AutomationProperties.NameProperty,
            AutomationProperties.HelpTextProperty,
            AutomationProperties.ItemStatusProperty,
            ToolTipService.ToolTipProperty,
        };
        var pile = new Stack<(DependencyObject Element, int Profondeur)>();
        pile.Push((this, 0));
        int visites = 0;
        while (pile.Count > 0 && visites < 10000)
        {
            (DependencyObject element, int profondeur) = pile.Pop();
            visites++;
            if (!ReferenceEquals(element, this))
            {
                foreach (DependencyProperty propriete in proprietes)
                {
                    BindingExpressionBase? expression;
                    try { expression = BindingOperations.GetBindingExpressionBase(element, propriete); }
                    catch { continue; }
                    if (expression != null && BindingExfiltrant(expression.ParentBindingBase))
                    {
                        BindingOperations.ClearBinding(element, propriete);
                        try { element.ClearValue(propriete); } catch { /* déjà sûr */ }
                    }
                }
            }
            if (profondeur >= 64) continue;
            if (element is Visual || element is System.Windows.Media.Media3D.Visual3D)
            {
                int enfants = VisualTreeHelper.GetChildrenCount(element);
                for (int i = enfants - 1; i >= 0; i--)
                    pile.Push((VisualTreeHelper.GetChild(element, i), profondeur + 1));
            }
            else if (element is FrameworkContentElement || element is FrameworkElement)
            {
                foreach (object enfant in LogicalTreeHelper.GetChildren(element))
                    if (enfant is DependencyObject d) pile.Push((d, profondeur + 1));
            }
        }
    }

    private bool BindingExfiltrant(BindingBase? liaison)
    {
        switch (liaison)
        {
            case Binding binding:
                if (binding.ElementName == "PART_InnerPwd") return true;
                string? chemin = binding.Path?.Path;
                if (chemin == "Password" || chemin == "SecurePassword"
                    || chemin != null && (chemin.StartsWith("Password.", StringComparison.Ordinal)
                        || chemin.StartsWith("SecurePassword.", StringComparison.Ordinal)))
                    return true;
                return binding.Source != null
                    && (ReferenceEquals(binding.Source, _innerPwd)
                        || ReferenceEquals(binding.Source, this));
            case MultiBinding multi:
                foreach (BindingBase enfant in multi.Bindings)
                    if (BindingExfiltrant(enfant)) return true;
                return false;
            case PriorityBinding priorite:
                foreach (BindingBase enfant in priorite.Bindings)
                    if (BindingExfiltrant(enfant)) return true;
                return false;
            default:
                return false;
        }
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_innerPwd != null)
        {
            _innerPwd.PasswordChanged -= InnerPwd_PasswordChanged;
            RetirerDurcissementChampInterne(_innerPwd);
            // L'ancien champ part avec l'ancien arbre : son contenu est
            // vidé avant détachement.
            _innerPwd.Password = string.Empty;
        }

        _innerPwd = GetTemplateChild("PART_InnerPwd") as Controls.PasswordBox;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        RefreshValidation();
        _watermark = GetTemplateChild("PART_Watermark") as Controls.TextBlock;

        DurcirChampInterne();
        NeutraliserBindingsTemplate();
        if (_innerPwd != null)
        {
            _innerPwd.PasswordChanged += InnerPwd_PasswordChanged;
            // Accessibilité : le focus clavier vit sur le champ interne,
            // donc le lecteur d'écran annonce SON peer — sans relais, le
            // nom posé sur le wrapper (AutomationProperties.Name /
            // LabeledBy) n'était jamais annoncé. Les trois propriétés
            // d'accessibilité du wrapper sont relayées au champ.
            _innerPwd.SetBinding(AutomationProperties.NameProperty,
                new Binding { Path = new PropertyPath("(AutomationProperties.Name)"), RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
            _innerPwd.SetBinding(AutomationProperties.HelpTextProperty,
                new Binding { Path = new PropertyPath("(AutomationProperties.HelpText)"), RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
            _innerPwd.SetBinding(AutomationProperties.LabeledByProperty,
                new Binding { Path = new PropertyPath("(AutomationProperties.LabeledBy)"), RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
        }

        // État initial : la valeur posée en XAML/code avant le
        // chargement doit remplir le champ interne.
        SyncPasswordToInner();
        RefreshWatermark();
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_FieldGrid") as Controls.Grid);
        RelierPeerInterneUIA();
    }

    // Champ interne pour le peer UIA (SetFocus / HasKeyboardFocus,
    // audit UIA 2026-12-05 équipe D) : le focus clavier vit dans
    // le PasswordBox interne, pas sur le wrapper.
    internal Controls.PasswordBox? ChampInterneUIA => _innerPwd;

    /// <summary>OnGotFocus(RoutedEventArgs).</summary>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        // Tabulation ou Focus() de l'app : le focus arrive sur le
        // wrapper (le champ interne n'est pas un arrêt Tab) — on
        // le transfère au champ pour pouvoir taper tout de suite.
        if (_innerPwd != null && !_innerPwd.IsKeyboardFocused)
            _innerPwd.Focus();
    }

    // Molette : relayée à la page (rapport Samuel 2026-12-16,
    // scroll bloqué dessus). Le champ interne mono-ligne
    // consommait MouseWheel sans rien défiler ; en Preview on
    // relaie au ScrollViewer ancêtre avant lui.
    /// <summary>OnPreviewMouseWheel(MouseWheelEventArgs).</summary>
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        if (WheelScrollHelper.RelayerMoletteAncetre(this, e)) return;
        base.OnPreviewMouseWheel(e);
    }

    /// <summary>
    /// Largeur désirée fixe (v58, harmonisation RA5.8 — même
    /// principe que PasswordRevealCustom, demande de Samuel :
    /// « même principe pour toutes les zones de texte »). Avant,
    /// le plafond MinWidth ne s'appliquait que si le conteneur
    /// donnait une largeur infinie ; avec une largeur finie
    /// (StackPanel, colonne Auto mesurée finie...), la largeur
    /// désirée suivait le mot de passe tapé et le champ grandissait.
    /// Maintenant, quand Width est Auto, la largeur désirée est
    /// MinWidth (200 par défaut, RA5.7), quelle que soit la
    /// contrainte : le contenu ne pilote plus jamais la
    /// largeur, les points défilent dans le PasswordBox interne (défilement natif). Width explicite : inchangé (le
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
/// Peer d'accessibilité (UIA) de <see cref="PasswordBoxCustom"/> : motif
/// Value sur un champ mot de passe (IsPassword vrai). La valeur
/// exposée est toujours vide — le mot de passe ne sort jamais
/// par UIA, comme le PasswordBox de base. SetValue pose le mot
/// de passe par l'API du contrôle.
/// </summary>
public class PasswordBoxCustomAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
{
    /// <summary>Crée le peer pour le champ mot de passe donné.</summary>
    public PasswordBoxCustomAutomationPeer(PasswordBoxCustom owner) : base(owner)
    {
        owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
        RelierChampInterne();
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
        try { texte = (Owner as PasswordBoxCustom)?.BadgeText; }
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

    // Le peer du champ interne délègue ses événements à ce
    // peer (précédent PasswordBoxAutomationPeer : le peer
    // ScrollViewer interne reçoit EventsSource = le peer du
    // PasswordBox) : le composite reste un seul nœud Edit
    // (GetChildrenCore vide) mais ses motifs Text/Scroll
    // vivent et ses événements de texte remontent ici.
    internal void RelierChampInterne()
    {
        if (Controle.ChampInterneUIA is UIElement champ
            && UIElementAutomationPeer.CreatePeerForElement(champ) is AutomationPeer peerInterne)
            peerInterne.EventsSource = this;
    }

    private AutomationPeer? PeerInterne()
        => Controle.ChampInterneUIA is UIElement champ
            ? UIElementAutomationPeer.CreatePeerForElement(champ)
            : null;

    private PasswordBoxCustom Controle => (PasswordBoxCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(PasswordBoxCustom);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Value) return this;
        // Text et Scroll délégués au peer du PasswordBox
        // interne (audit 2026-12-05, précédent
        // PasswordBoxAutomationPeer.GetPattern) : sans eux,
        // un lecteur d'écran ne peut ni relire le champ
        // caractère par caractère (points masqués) ni suivre
        // le caret. Le TextAdaptor du PasswordBox natif ne
        // rend jamais le clair (IsPassword).
        if (patternInterface == PatternInterface.Text)
            return PeerInterne()?.GetPattern(patternInterface);
        // Scroll gardé : le peer interne rend son ScrollViewer tel
        // quel — SetScrollPercent y laisse passer NaN (voir
        // FournisseurScrollGarde).
        if (patternInterface == PatternInterface.Scroll)
        {
            return PeerInterne()?.GetPattern(patternInterface) is IScrollProvider interne
                ? new FournisseurScrollGarde(interne)
                : null;
        }
        return base.GetPattern(patternInterface);
    }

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
        if (string.IsNullOrEmpty(aide) && Owner is PasswordBoxCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => true;

    // Focus composite : le
    // wrapper reçoit le focus puis OnGotFocus le transfère au
    // champ interne — UIElement.Focus() rend alors faux
    // (Keyboard.Focus(this) != this, sources WPF) et le
    // SetFocusCore de base levait « SetFocusFailed » alors
    // que la frappe était déjà dans le champ. Le focus UIA
    // va directement au champ interne ; HasKeyboardFocus
    // rapporte le focus du composite (le peer interne est
    // masqué par GetChildrenCore vide : un seul nœud Edit).
    /// <inheritdoc/>
    protected override void SetFocusCore() => UiaHelper.FocaliserCible(Controle, Controle.ChampInterneUIA);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Controle.ChampInterneUIA?.IsKeyboardFocused == true;

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore()
        // Le wrapper est Focusable=false (le champ interne
        // est l'arrêt Tab) : la base rendait faux, et les
        // clients qui filtrent sur IsKeyboardFocusable
        // sautaient le champ. Le composite EST focalisable
        // au clavier, par son champ interne.
        => UiaHelper.EstFocusableClavier(Controle.ChampInterneUIA);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => new List<AutomationPeer>();

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled || !Controle.AllowAutomationSetValue;

    /// <inheritdoc/>
    public string Value => string.Empty;

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled || !Controle.AllowAutomationSetValue)
            throw new ElementNotEnabledException();
        // Parité PasswordBox natif : null lève ArgumentNullException
        // au lieu de vider le mot de passe en silence.
        Compat.ThrowIfNull(value);
        Controle.Password = value;
    }
}
