// CustomObjectWPF — TextBoxCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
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
/// TextBox classique avec coins arrondis (CornerRadius) et bordure
/// qui change au focus (FocusedBorderBrush).
/// Tout le reste est hérité de TextBox : Text, MaxLength, sélection,
/// clavier, copier/coller, etc.
/// Validation : InputMask (regex) + IsValid, le verdict seul.
/// Quand le texte ne matche pas le masque, IsValid vaut faux et la
/// bordure devient rouge (ErrorBorderBrush, sinon rouge), mais
/// AUCUN message ne s'affiche tout seul (rapport Samuel v0.1.84 :
/// IsValid séparé du message d'erreur, ValidationState fait le
/// lien) : le message sous le champ n'existe que si l'app pose
/// ErrorMessage (message du masque) ou ValidationState +
/// ValidationMessage (son propre verdict). La saisie n'est jamais
/// bloquée : on valide, on n'empêche pas de taper.
/// Template en XAML (Model/TextBoxCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_... sont
/// le contrat du template (voir [TemplatePart] ci-dessous) ;
/// PART_ContentHost est la partie obligatoire de TextBoxBase.
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_ContentHost", Type = typeof(ScrollViewer))]
[TemplatePart(Name = "PART_ClearButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_ClearImage", Type = typeof(Image))]
[TemplatePart(Name = "PART_ErrorText", Type = typeof(ValidationTextBlock))]
public class TextBoxCustom : Controls.TextBox
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new TextBoxCustomAutomationPeer(this);
    // Le template vit en XAML (Model/TextBoxCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur TextBoxCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static TextBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TextBoxCustom),
            new FrameworkPropertyMetadata(typeof(TextBoxCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(TextBoxCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(TextBoxCustom));
    }

    #region Dependency Properties

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(TextBoxCustom),
            new PropertyMetadata(new CornerRadius(10), OnCornerRadiusChanged, CoerceCornerRadius));

    // Le rond de survol du X suit les coins du champ : sans
    // callback, un CornerRadius changé après l'application du
    // template (binding, thème) laissait le survol du X sur
    // l'ancien rayon — la Border du champ suivait par
    // TemplateBinding, pas le bouton.
    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearButtonCornerRadius();
    }

    // Garde géométrique des rayons (audit v59, équipe A —
    // même garde que ScrollViewerCustom.CoerceCornerRadius,
    // RA5.8) : chaque coin non fini ou négatif devient 0.
    // Sans elle, un CornerRadius NaN/négatif venu d'un
    // binding traversait le TemplateBinding (rejeté en
    // silence par la validation de Border.CornerRadius) puis
    // levait ArgumentException dans
    // RefreshClearButtonCornerRadius, qui pose le rayon en
    // code sur la bordure du bouton (survol, changement de
    // propriété).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
        => Compat.EstFini(rayon) ? Compat.Borner(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;

    // Garde géométrique des épaisseurs de bordure : chaque côté
    // non fini ou négatif devient 0. Border.BorderThickness
    // refuse ces valeurs (validation WPF) : sans coercition, un
    // BadgeBorderThickness NaN levait ArgumentException dans
    // BadgeHelper.UpdateBadge (Math.Max(0, NaN) vaut NaN) au
    // callback du DP, et un ErrorBorderThickness invalide
    // échouait en silence dans le binding du trigger (bordure
    // d'erreur figée sur l'ancien rendu).
    private static object CoerceEpaisseurBordure(DependencyObject d, object baseValue)
    {
        if (baseValue is not Thickness e) return baseValue;
        return new Thickness(
            CoteSur(e.Left), CoteSur(e.Top), CoteSur(e.Right), CoteSur(e.Bottom));
    }

    private static object CoerceEpaisseurBordureNullable(DependencyObject d, object baseValue)
    {
        if (baseValue is not Thickness e) return baseValue;
        return new Thickness(
            CoteSur(e.Left), CoteSur(e.Top), CoteSur(e.Right), CoteSur(e.Bottom));
    }

    private static double CoteSur(double cote)
        => Compat.EstFini(cote) ? Compat.Borner(cote, 0.0, 10000.0) : 0.0;

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »). "Mot de passe").
    /// Vide (défaut) = pas de texte d'aide.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(TextBoxCustom),
            new PropertyMetadata("", null, CoerceWatermark));
    // Coercition Watermark (fuzz équipe 4, 2026-12-06) :
    // harmonisée avec PasswordBox/FilePicker/TagBox — un
    // watermark géant (1M de caractères) partait en mesure de
    // TextBlock à chaque layout. Troncature à 256 sans couper
    // une paire de surrogates ; null préservé.
    private static object CoerceWatermark(DependencyObject d, object baseValue)
    {
        if (baseValue is not string texte || texte.Length <= 256) return baseValue;
        return texte.Substring(0, char.IsHighSurrogate(texte[255]) ? 255 : 256);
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
            typeof(TextBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));
    /// <summary>
    /// Affiche le bouton X (effacer) à droite du champ. Faux par défaut
    /// (il faut l'activer explicitement, comme le Néon). Quand il est
    /// vrai, le X apparaît seulement quand le champ n'est pas vide.
    /// </summary>
    public static readonly DependencyProperty ShowClearButtonProperty =
        DependencyProperty.Register(
            nameof(ShowClearButton),
            typeof(bool),
            typeof(TextBoxCustom),
            new PropertyMetadata(false, OnShowClearButtonChanged));

    /// <summary>Affiche le bouton X (effacer) à droite du champ.</summary>
    [Category("Comportement")]
    [Description("Affiche le bouton X (effacer) à droite du champ.")]
    public bool ShowClearButton
    {
        get => (bool)GetValue(ShowClearButtonProperty);
        set => SetValue(ShowClearButtonProperty, value);
    }

    private static void OnShowClearButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearButton();
    }

    /// <summary>
    /// Image du X (effacer). Défaut = le X noir intégré en base64.
    /// Mets ton propre PNG pour le remplacer. Teintée par
    /// ClearIconColor. null = pas de X du tout.
    /// </summary>
    public static readonly DependencyProperty ClearIconProperty =
        DependencyProperty.Register(
            nameof(ClearIcon),
            typeof(Media.ImageSource),
            typeof(TextBoxCustom),
            new PropertyMetadata(EmbeddedClearIcon(ClearIconBase64), OnClearIconChanged, FreezableHelper.CoercerPour(() => ClearIconProperty)));

    /// <summary>Image du X (effacer).</summary>
    [Category("Comportement")]
    [Description("Image du X (effacer).")]
    public Media.ImageSource? ClearIcon
    {
        get => (Media.ImageSource?)GetValue(ClearIconProperty);
        set => SetValue(ClearIconProperty, value);
    }

    private static void OnClearIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control)
        {
            control.RefreshClearIcon();
            // ClearIcon null ↔ image : la visibilité du bouton entier
            // suit.
            control.RefreshClearButton();
        }
    }

    /// <summary>
    /// Couleur du X (teinte). null (défaut) = noire.
    /// </summary>
    public static readonly DependencyProperty ClearIconColorProperty =
        DependencyProperty.Register(
            nameof(ClearIconColor),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnClearIconColorChanged, FreezableHelper.CoercerPour(() => ClearIconColorProperty)));

    /// <summary>Couleur du X (teinte).</summary>
    [Category("Apparence")]
    [Description("Couleur du X (teinte).")]
    public Brush? ClearIconColor
    {
        get => (Brush?)GetValue(ClearIconColorProperty);
        set => SetValue(ClearIconColorProperty, value);
    }

    private static void OnClearIconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearIcon();
    }

    /// <summary>
    /// Couleur du X quand la souris est dessus. null (défaut) =
    /// ClearIconColor.
    /// </summary>
    public static readonly DependencyProperty ClearIconHoverColorProperty =
        DependencyProperty.Register(
            nameof(ClearIconHoverColor),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnClearIconHoverColorChanged, FreezableHelper.CoercerPour(() => ClearIconHoverColorProperty)));

    /// <summary>Couleur du X quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Couleur du X quand la souris est dessus.")]
    public Brush? ClearIconHoverColor
    {
        get => (Brush?)GetValue(ClearIconHoverColorProperty);
        set => SetValue(ClearIconHoverColorProperty, value);
    }

    private static void OnClearIconHoverColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearIcon();
    }

    /// <summary>
    /// Fond du cercle derrière le X quand la souris est dessus.
    /// null (défaut) = le voile gris par défaut (noir à 12 %).
    /// </summary>
    public static readonly DependencyProperty ClearIconHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ClearIconHoverBackground),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnClearIconHoverBackgroundChanged, FreezableHelper.CoercerPour(() => ClearIconHoverBackgroundProperty)));

    /// <summary>Fond du cercle derrière le X quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond du cercle derrière le X quand la souris est dessus.")]
    public Brush? ClearIconHoverBackground
    {
        get => (Brush?)GetValue(ClearIconHoverBackgroundProperty);
        set => SetValue(ClearIconHoverBackgroundProperty, value);
    }

    private static void OnClearIconHoverBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearButtonBackground();
    }

    /// <summary>
    /// Masque de saisie (regex) : le texte doit matcher le pattern EN
    /// ENTIER (le pattern est entouré de ^(?:...)$ en interne, pas besoin
    /// de mettre les ancres). Ex. téléphone : @"\d{3}-\d{3}-\d{4}" ;
    /// code postal canadien : @"[A-Za-z]\d[A-Za-z] \d[A-Za-z]\d".
    /// null ou vide (défaut) = pas de masque, le champ accepte tout et
    /// IsValid reste vrai. Un champ vide est toujours valide (pas d'erreur
    /// avant d'avoir tapé) : IsValid signifie « format correct ou
    /// champ vide », pas « champ requis rempli » — une app qui exige
    /// une valeur doit vérifier la présence séparément. La saisie
    /// n'est jamais bloquée. Plafonds de sécurité :
    /// un pattern de plus de 4096 caractères est traité comme un
    /// masque invalide (jamais compilé) et un texte de plus de
    /// 100 000 caractères est invalide sans lancer le regex.
    /// </summary>
    public static readonly DependencyProperty InputMaskProperty =
        DependencyProperty.Register(
            nameof(InputMask),
            typeof(string),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnInputMaskChanged));

    private static void OnInputMaskChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control)
        {
            control.CompileMask();
            control.ValidateText();
        }
    }

    /// <summary>
    /// Vrai quand le texte matche le masque (ou quand il n'y a pas de
    /// masque). Lecture seule : calculé à chaque changement de texte,
    /// au chargement et quand InputMask / ErrorMessage change. Un
    /// champ vide est toujours valide : IsValid signifie « format
    /// correct ou vide », pas « champ requis rempli ».
    /// IsValid est le VERDICT seul, séparé du message (rapport
    /// Samuel v0.1.84, après celui du 2026-12-16) : poser un
    /// InputMask ne fait apparaître aucun message et ne réserve
    /// aucune rangée. ErrorMessage = message du masque interne,
    /// affiché seulement si l'app le pose (null/vide = aucun
    /// message, plus de « Format invalide » imposé) ;
    /// ValidationMessage = message du verdict de l'app
    /// (ValidationState, le lien d'affichage) ; si les deux sont
    /// posés, ValidationMessage s'affiche en premier et
    /// ErrorMessage reste le repli. ShowErrorMessage=False
    /// garde le verdict et la bordure sans réserver la rangée.
    /// </summary>
    private static readonly DependencyPropertyKey IsValidPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsValid),
            typeof(bool),
            typeof(TextBoxCustom),
            new PropertyMetadata(true));

    /// <summary>Identifie la propriété de dépendance IsValid.</summary>
    public static readonly DependencyProperty IsValidProperty =
        IsValidPropertyKey.DependencyProperty;

    /// <summary>
    /// Message du masque, affiché sous le champ quand le texte est
    /// invalide — seulement si l'app le pose. null ou vide (défaut)
    /// = aucun message et aucune rangée réservée : IsValid reste le
    /// verdict seul (rapport Samuel v0.1.84). Masque mal formé :
    /// IsValid faux, et ce message s'affiche s'il est posé (plus de
    /// « Masque invalide » imposé).
    /// </summary>
    public static readonly DependencyProperty ErrorMessageProperty =
        DependencyProperty.Register(
            nameof(ErrorMessage),
            typeof(string),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnErrorMessageChanged));

    private static void OnErrorMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.ValidateText();
    }

    /// <summary>
    /// Couleur de la bordure quand le texte est invalide.
    /// null (défaut) = rouge.
    /// </summary>
    public static readonly DependencyProperty ErrorBorderBrushProperty =
        DependencyProperty.Register(
            nameof(ErrorBorderBrush),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ErrorBorderBrushProperty)));

    /// <summary>
    /// Épaisseur de la bordure quand le texte est invalide (nouveau
    /// v53, P23 : comme ErrorBorderBrush, mais pour l'épaisseur).
    /// null (défaut) = BorderThickness du champ : la bordure change
    /// de couleur en erreur, pas d'épaisseur. Ex. : 3 = une bordure
    /// d'erreur bien marquée. La taille du champ ne change pas
    /// (la bordure, plus épaisse, mange sur le texte, pas sur
    /// l'extérieur du champ).
    /// </summary>
    public static readonly DependencyProperty ErrorBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(ErrorBorderThickness),
            typeof(Thickness?),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, null, CoerceEpaisseurBordureNullable));

    /// <summary>
    /// Couleur du message d'erreur sous le champ.
    /// null (défaut) = rouge.
    /// </summary>
    public static readonly DependencyProperty ErrorForegroundProperty =
        DependencyProperty.Register(
            nameof(ErrorForeground),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ErrorForegroundProperty)));

    /// <summary>
    /// Affiche ou non le message d'erreur sous le champ. Vrai par défaut.
    /// Faux = la bordure devient quand même rouge quand c'est invalide,
    /// mais aucun message ne s'affiche.
    /// </summary>
    public static readonly DependencyProperty ShowErrorMessageProperty =
        DependencyProperty.Register(
            nameof(ShowErrorMessage),
            typeof(bool),
            typeof(TextBoxCustom),
            new PropertyMetadata(true, OnValidationPropertyChanged));


    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(TextBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(TextBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(TextBoxCustom),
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
            typeof(TextBoxCustom),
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
            typeof(TextBoxCustom),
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
            typeof(TextBoxCustom),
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
            typeof(TextBoxCustom),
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
            typeof(TextBoxCustom),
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
            typeof(TextBoxCustom),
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
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(TextBoxCustom),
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
            typeof(TextBoxCustom),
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
            typeof(TextBoxCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(TextBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(TextBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceEpaisseurBordure));

    #endregion

    #region Propriétés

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

    /// <summary>Masque de saisie (regex) : le texte doit matcher le pattern EN ENTIER (le pattern est entouré de ^(?:...)$ en interne, pas besoin de mettre les ancres).</summary>
    [Category("Comportement")]
    [Description("Masque de saisie (regex) : le texte doit matcher le pattern EN ENTIER (le pattern est entouré de ^(?:...)$ en interne, pas besoin de mettre les ancres).")]
    public string? InputMask
    {
        get => (string?)GetValue(InputMaskProperty);
        set => SetValue(InputMaskProperty, value);
    }

    /// <summary>
    /// Lecture seule : posée en code par ValidateText (via la clé).
    /// </summary>
    [Category("Comportement")]
    [Description("Lecture seule : posée en code par ValidateText (via la clé).")]
    public bool IsValid
    {
        get => (bool)GetValue(IsValidProperty);
    }

    /// <summary>Message affiché sous le champ quand le texte est invalide.</summary>
    [Category("Comportement")]
    [Description("Message affiché sous le champ quand le texte est invalide.")]
    public string? ErrorMessage
    {
        get => (string?)GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    /// <summary>Couleur de la bordure quand le texte est invalide.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure quand le texte est invalide.")]
    public Brush? ErrorBorderBrush
    {
        get => (Brush?)GetValue(ErrorBorderBrushProperty);
        set => SetValue(ErrorBorderBrushProperty, value);
    }

    /// <summary>Épaisseur de la bordure quand le texte est invalide (nouveau v53, P23 : comme ErrorBorderBrush, mais pour l'épaisseur).</summary>
    [Category("Apparence")]
    [Description("Épaisseur de la bordure quand le texte est invalide (nouveau v53, P23 : comme ErrorBorderBrush, mais pour l'épaisseur).")]
    public Thickness? ErrorBorderThickness
    {
        get => (Thickness?)GetValue(ErrorBorderThicknessProperty);
        set => SetValue(ErrorBorderThicknessProperty, value);
    }

    /// <summary>Couleur du message d'erreur sous le champ.</summary>
    [Category("Apparence")]
    [Description("Couleur du message d'erreur sous le champ.")]
    public Brush? ErrorForeground
    {
        get => (Brush?)GetValue(ErrorForegroundProperty);
        set => SetValue(ErrorForegroundProperty, value);
    }

    /// <summary>Affiche ou non le message d'erreur sous le champ.</summary>
    [Category("Comportement")]
    [Description("Affiche ou non le message d'erreur sous le champ.")]
    public bool ShowErrorMessage
    {
        get => (bool)GetValue(ShowErrorMessageProperty);
        set => SetValue(ShowErrorMessageProperty, value);
    }

    #endregion

    #region Constructeur

    /// <summary>TextBoxCustom().</summary>
    public TextBoxCustom()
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
        _ = new ThemeBrushFallback(this, ClearIconHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        // Défauts neutres posés avec SetCurrentValue (pas d'affectation
        // directe) : un Style qui définit Padding ou
        // VerticalContentAlignment reprend le dessus normalement.
        // Padding 8,2 : le texte ne touche pas les coins arrondis.
        // VerticalContentAlignment Center : le texte est centré
        // verticalement dans un champ haut (ex : 42 px, comme ton login).
        // Taille de base 200 x 32 (RA5.7, V5) : comme les autres champs
        // (PasswordBox, SearchBox...), un TextBoxCustom sans Height ne
        // faisait que ~23 px de haut et les exemples de la vitrine
        // sautaient de 26 px à 42 px d'une carte à l'autre. Posés avec
        // SetCurrentValue : un Height / Width en XAML ou un Style
        // reprend le dessus normalement.
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        // Bordure par défaut : gris #FFABADB3, épaisseur 1 (RA5.7) —
        // les mêmes valeurs que le thème WPF du TextBox fournissait
        // déjà : aucun changement visuel, mais le défaut est
        // maintenant posé par la librairie (SetCurrentValue, RA5.3)
        // comme les autres champs (SearchBox, PasswordBox...).
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele("#FFABADB3"));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        // Texte noir par défaut : le fond du champ est blanc par défaut,
        // donc le texte (et le curseur, et les points du mot de passe)
        // doit être sombre, sinon il est invisible dans une fenêtre
        // sombre (Foreground clair hérité sur fond blanc). Posé avec
        // SetValue (valeur locale) : SetCurrentValue perd contre
        // l'héritage, il fallait écrire Foreground="Black" en XAML
        // pour le corriger. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);


        // Garde de collage/dépôt (re-vérification cycle de
        // vie/hostiles 2026-12-06) : refus au-delà du plafond
        // global de texte (CollageTextePlain, Securite.cs).
        CollageTextePlain.Garder(this, this, PasteRefusedEvent);

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Événements

    /// <summary>
    /// Se déclenche quand un collage ou un dépôt est refusé EN
    /// ENTIER par un plafond de la librairie :
    /// plafond global de texte dépassé (e.Reason = GlobalLimit,
    /// e.AttemptedLength = caractères tentés, e.Capacity = le
    /// plafond) ou contenu illisible (FormatRefused). Rien n'est
    /// inséré, le champ est inchangé. La troncature native à
    /// MaxLength (parité TextBox) ne lève pas cet événement :
    /// sous le plafond global, coller trop de texte tronque
    /// comme le TextBox de WPF. Événement de
    /// geste : non retenu pendant un scope SilentUpdate. Remonte
    /// (Bubble) : un ancêtre peut l'observer.
    /// En XAML : PasteRefused="MonChamp_PasteRefused".
    /// En code : monChamp.PasteRefused += (s, e) => Avertir(e.Reason);
    /// </summary>
    public static readonly RoutedEvent PasteRefusedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PasteRefused),
            RoutingStrategy.Bubble,
            typeof(PasteRefusedEventHandler),
            typeof(TextBoxCustom));

    /// <summary>PasteRefused.</summary>
    public event PasteRefusedEventHandler PasteRefused
    {
        add => AddHandler(PasteRefusedEvent, value);
        remove => RemoveHandler(PasteRefusedEvent, value);
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom txt)
        {
            txt.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom txt)
        {
            txt.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(txt, e.OldValue as string, e.NewValue as string);
        }
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

    // La lueur est appliquée sur la bordure du champ ("PART_GlowBorder"),
    // PAS sur le contrôle entier : le texte reste net (sinon ClearType
    // désactivé + flou).
    private Border? _glowBorder;
    private Controls.TextBlock? _errorTextBlock;
    private Regex? _maskRegex;
    private bool _maskInvalid;
    private Controls.Button? _clearButton;
    private Controls.Border? _clearButtonBorder;
    private Controls.Image? _clearImage;
    private bool _isClearHovered;


    #region Images intégrées (base64)

    // X noir (512x512, fond transparent) — la MÊME image que le X de
    // la SearchBox, intégrée dans le .cs pour que le fichier voyage
    // seul, sans dossier d'images.
    private const string ClearIconBase64 =
"iVBORw0KGgoAAAANSUhEUgAAAgAAAAIACAYAAAD0eNT6AAAS7UlEQVR4nO3Y23JjRw4EQHr//59nH2a91sgSRda5NIDOjHDMow67" +
        "G4UKPx4AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA9fxa/QHU8J/VH0A5wgHm+vXpXzamAPCRcIC5Ps+1Od+cAsDf" +
        "hAPM9d08m/ONKQA8HsIBJvtpjs35phQAhAPM9er8mvMNKQB7Ew4w17tza843owDsSzjAXOm8mvONKAB7Eg4w19E5NeebUAD2Ixxg" +
        "rrPm05xvQAHYi3CAuc6eS3M+nAKwD+EAc101j+Z8MAVgD8IB5rp6Ds35UArAfMIB5rpr/sz5QArAbMIB5rp77sz5MArAXMIB5lo1" +
        "b+Z8EAVgJuEAc62es9V/n5MoAPOsHs7Vfx8mqzJfVb6DAxSAWaoMZZXvgEmqzVW17+FNCsAc1Yax2vdAZ1Xnqep38QIFYIaqQ1j1" +
        "u6CT6nNU/fv4hgLQX/Xhq/59UFmX+enynXygAPTWZei6fCdU0m1uun3v9hSAvroNW7fvhZW6zkvX796SAtBT1yHr+t1wp+5z0v37" +
        "t6EA9NN9uLp/P1xpynxM+R2jKQC9TBmqKb8DzjRtLqb9nnEUgD6mDdO03wNHTJ2Hqb9rBAWgh6lDNPV3wTumz8H039eWAlDf9OGZ" +
        "/vvgmV3e/y6/sxUFoLZdhmaX3wkf7fbud/u95SkAde02LLv9Xva263vf9XeXpADUtOuQ7Pq72cvu73z331+GAlDP7sOx++9nNu/7" +
        "N+dQgAJQi6H4zTkwkXf9J+exmAJQh2H4k/NgEu/5a85lIQWgBkPwNefCBN7xc85nEQVgPY//OedDZ97va5zTAgrAWh79a5wTHXm3" +
        "73FeN1MA1vHY3+O86MR7zTi3GykAa3jkGedGB95p7q/VH7ATBWANjzwnXKnM+8zJxZspAOt47DkhS0XeZU4eLqAArOXR54QtlXiP" +
        "OTm4iAKwnsefE7pU4B3m5N9CCkANhiAnfFnJ+8vJvcUUgDoMQ04Is4J3l5N3BSgAtRiKnDDmTt5bTs4VoQDUYzhyQpk7eGc5+VaI" +
        "AlCTIckJZ67kfeXkWjEKQF2GJSekuYJ3lZNnBSkAtRmanLDmTN5TTo4VpQDUZ3hyQpszeEc5+VWYAtCDIcoJb47wfnJyqzgFoA/D" +
        "lBPiJLybnLxqQAHoxVDlhDnv8F5ycqoJBaAfw5UT6rzCO8nJp0YUgJ4MWU6484z3kZNLzSgAfRm2nJDnK95FTh41pAD0Zuhywp6P" +
        "vIecHGpKAejP8OWEPo+Hd3CE/GlMAZjBEOaE/97cf07uNKcAzGEYc5bAntx7Tt4MoADMYihzlsFe3HdOzgyhAMxjOHOWwh7cc06+" +
        "DKIAzGRIc5bDbO43J1eGUQDmMqw5S2Im95qTJwMpALMZ2pxlMYv7zMmRoRSA+QxvztKYwT3m5MdgCsAeDHHO8ujN/eXkxnAKwD4M" +
        "c84S6cm95eTFBhSAvRjqnGXSi/vKyYlNKAD7Mdw5S6UH95STDxtRAPZkyHOWS23uJycXNqMA7Muw5yyZmtxLTh5sSAHYm6HPWTa1" +
        "uI+cHNiUAoDhz1k6NbiHnPnfmALA4yEEjrB81nL+OXO/OQWAvwmDnCW0hnPPmXcUAP4gFHKW0b2cd86c83g8FAD+TTjkLKV7OOec" +
        "+eb/FAC+IiRyltO1nG/OXPMHBYDvCIucJXUN55ozz/yLAsAzQiNnWZ3LeebMMV9SAPiJ8MhZWudwjjnzy7cUAF4hRHKW1zHOL2du" +
        "eUoB4FXCJGeJZZxbzrzyIwWAdwiVnGX2HueVM6e8RAHgXcIlZ6m9xjnlzCcvUwBICJmc5fac88mZS96iAJASNjlL7mvOJWceeZsC" +
        "wBFCJ2fZ/cl55MwhEQWAo4RPztL7zTnkzB8xBYAzCKHc7stv999/hLnjEAWAswij3K5LcNfffQbzxmEKAGcSSrndluFuv/dM5oxT" +
        "KACcTTjldlmKu/zOK5gvTqMAcAUhlZu+HKf/viuZK06lAHAVYZWbuiSn/q47mCdOpwBwJaGVm7Ysp/2eO5kjLqEAcDXhlZuyNKf8" +
        "jhXMD5dRALiDEMt1X57dv38lc8OlFADuIsxyXZdo1++uwLxwOQWAOwm1XLdl2u17KzEn3EIB4G7CLddlqXb5zorMB7dRAFhByOWq" +
        "L9fq31eZueBWCgCrCLtc1SVb9bs6MA/cTgFgJaGXq7Zsq31PJ+aAJRQAVhN+uSpLt8p3dOT9s4wCQAVCMLd6+a7++5159yylAFCF" +
        "MMytWsKWf857ZzkFgEqEYu7uZWz557xzSlAAqEY45u5aypZ/zvumDAWAioRk7urlbPnnvGtKUQCoSljmrlrSln/Oe6YcBYDKhGbu" +
        "7GVt+ee8Y0pSAKhOeObOWtqWf877pSwFgA6EaO7o8rb8c94tpSkAdCFMc+kSt/xz3ivlKQB0IlRz7y5zyz/nndKCAkA3wjX36lK3" +
        "/HPeJ20oAHQkZHM/LXfLP+dd0ooCQFfCNvfdkrf8c94j7SgAdCZ0c5+XveWf8w5pSQGgO+Gb+/XpX97n/dGWx8sUlhh3k5+05v8A" +
        "MIUw5k7eG+0pAEwilLmDd8YICgDTCGeu5H0xhgLAREKaK3hXjKIAMJWw5kzeE+MoAEwmtDmDd8RICgDTCW+O8H4YSwFgB0KchHfD" +
        "aAoAuxDmvMN7YTwFgJ0IdV7hnbAFBYDdCHee8T7YhgLAjoQ8X/Eu2IoCwK6EPR95D2xHAWBnQp/HwztgUwoAuxP+e3P/bEsBAEtg" +
        "V+6drSkA8JtlsBf3zfYUAPiHpbAH9wwPBQA+sxxmc7/wPwoA/JslMZN7hQ8UAPiaZTGL+4RPFAD4nqUxg3uELygA8Jzl0Zv7g28o" +
        "APAzS6Qn9wZPKADwGsukF/cFP1AA4HWWSg/uCV6gAMB7LJfa3A+8SAGA91kyNbkXeIMCABnLphb3AW9SACBn6dTgHiCgAMAxls9a" +
        "zh9CCgAcZwmt4dzhAAUAzmEZ3ct5w0EKAJzHUrqHc4YTKABwLsvpWs4XTqIAwPksqWs4VziRAgDXsKzO5TzhZAoAXMfSOodzhAso" +
        "AHAty+sY5wcXUQDgWr9Wf0Bzzg8uogDAdSyvczhHuIACANewtM7lPOFkCgCcz7K6hnOFEykAcC5L6lrOF06iAMB5LKd7OGc4gQIA" +
        "57CU7uW84SAFAI6zjNZw7nCAAgDHWEJrOX8IKQCQs3xqcA8QUAAgY+nU4j7gTQoAvM+yqcm9wBsUAHiPJVOb+4EXKQDwOsulB/cE" +
        "L1AA4DWWSi/uC36gAMDPLJOe3Bs8oQDAc5ZIb+4PvqEAwPcsjxncI3xBAYCvWRqzuE/4RAGAf7MsZnKv8IECAH+yJGZzv/A/CgD8" +
        "w3LYg3uGhwIAf7MU9uK+2Z4CAJbBrtw7W1MA2J0lsDf3z7YUAHYm/Hk8vAM2pQCwK6HPR94D21EA2JGw5yveBVtRANiNkOcZ74Nt" +
        "KADsRLjzCu+ELSgA7EKo8w7vhfEUAHYgzEl4N4ymADCdEOcI74exFAAmE96cwTtiJAWAqYQ2Z/KeGEcBYCJhzRW8K0ZRAJhGSHMl" +
        "74sxFAAmEc7cwTtjBAWAKYQyd/LeaE8BYAJhnPtr9Qc05t3RmgJAd0I499enf3mf90dbCgCdCd/c56WvBOS8Q1pSAOhK6Oa+W/ZK" +
        "QM57pB0FgI6Ebe6nJa8E5LxLWlEA6EbI5l5d7kpAzvukDQWAToRr7t2lrgTkvFNaUADoQqjm0mWuBOS8V8pTAOhAmOaOLnElIOfd" +
        "UpoCQHVCNHfW8lYCct4vZSkAVCY8c2cvbSUg5x1TkgJAVUIzd9WyVgJy3jPlKABUJCxzVy9pJSDnXVOKAkA1QjJ313JWAnLeN2Uo" +
        "AFQiHHN3L2UlIOedU4ICQBVCMbdqGSsBOe+d5RQAKhCGudVLePXf78y7ZykFgNWEYK7K8q3yHR15/yyjALCS8MtVW7rVvqcTc8AS" +
        "CgCrCL1c1WVb9bs6MA/cTgFgBWGXq75kq39fZeaCWykA3E3I5bos1y7fWZH54DYKAHcSbrluS7Xb91ZiTriFAsBdhFqu6zLt+t0V" +
        "mBcupwBwB2GW675Eu3//SuaGSykAXE2I5aYszym/YwXzw2UUAK4kvHLTlua033Mnc8QlFACuIrRyU5fl1N91B/PE6RQAriCsctOX" +
        "5PTfdyVzxakUAM4mpHK7LMddfucVzBenUQA4k3DK7bYUd/u9ZzJnnEIB4CxCKbfrMtz1d5/BvHGYAsAZhFFu9yW4++8/wtxxiALA" +
        "UUIoZ/n95hxy5o+YAsARwidn6f3JeeTMIREFgJTQyVl2X3MuOfPI2xQAEsImZ8k953xy5pK3KAC8S8jkLLfXOKec+eRlCgDvEC45" +
        "S+09zitnTnmJAsCrhErOMss4t5x55UcKAK8QJjlL7BjnlzO3PKUA8BMhkrO8zuEcc+aXbykAPCM8cpbWuZxnzhzzJQWA7wiNnGV1" +
        "DeeaM8/8iwLAV4RFzpK6lvPNmWv+oADwmZDIWU73cM45883/KQB8JBxyltK9nHfOnPN4PBQA/iEUcpbRGs49Z95RAHg8HsLgCEto" +
        "LeefM/ebUwAQAjnLpwb3kDP/G1MA9mb4c5ZOLe4jJwc2pQDsy9DnLJua3EtOHmxIAdiTYc9ZMrW5n5xc2IwCsB9DnrNcenBPOfmw" +
        "EQVgL4Y7Z6n04r5ycmITCsA+DHXOMunJveXkxQYUgD0Y5pwl0pv7y8mN4RSA+QxxzvKYwT3m5MdgCsBshjdnacziPnNyZCgFYC5D" +
        "m7MsZnKvOXkykAIwk2HNWRKzud+cXBlGAZjHkOYshz2455x8GUQBmMVw5iyFvbjvnJwZQgGYw1DmLIM9ufecvBlAAZjBMOYsgb25" +
        "/5zcaU4B6M8Q5oQ/j4d3cIT8aUwB6M3w5YQ+H3kPOTnUlALQl6HLCXu+4l3k5FFDCkBPhi0n5HnG+8jJpWYUgH4MWU648wrvJCef" +
        "GlEAejFcOaHOO7yXnJxqQgHow1DlhDkJ7yYnrxpQAHowTDkhzhHeT05uFacA1GeIcsKbM3hHOflVmAJQm+HJCW3O5D3l5FhRCkBd" +
        "hiYnrLmCd5WTZwUpADUZlpyQ5kreV06uFaMA1GNIcsKZO3hnOflWiAJQi+HICWXu5L3l5FwRCkAdhiInjFnBu8vJuwIUgBoMQ04I" +
        "s5L3l5N7iykA6xmCnPClAu8wJ/8WUgDW8vhzQpdKvMecHFxEAVjHo88JWyryLnPycAEFYA2PPSdkqcz7zMnFmykAawiJjHOjA+80" +
        "pwTcSAFYR0i8x3nRifeacW43UgDW8thf45zoyLt9j/O6mQKwnkf/nPOhM+/3Nc5pAQWgBo//a86FCbzj55zPIgpAHYbgT86DSbzn" +
        "rzmXhRSAWgzDb86BibzrPzmPxRSAenYfit1/P7N53785hwIUgJp2HY5dfzd72f2d7/77y1AA6tptSHb7vext1/e+6+8uSQGobZdh" +
        "2eV3wke7vfvdfm95CkB904dm+u+DZ3Z5/7v8zlYUgB6mDs/U3wXvmD4H039fWwpAH9OGaNrvgSOmzsPU3zWCAtDLlGGa8jvgTNPm" +
        "YtrvGUcB6Kf7UHX/frjSlPmY8jtGUwB66jpcXb8b7tR9Trp//zYUgL66DVm374WVus5L1+/ekgLQW5dh6/KdUEm3uen2vdtTAPqr" +
        "PnTVvw8q6zI/Xb6TDxSAGaoOX9Xvgk6qz1H17+MbCsAc1Yaw2vdAZ1Xnqep38QIFYJYqw1jlO2CSanNV7Xt4kwIwz+qhXP33YbIq" +
        "81XlOzhAAZhp1XAKBbje6jlb/fc5iQIw191DKhTgPko+hykAs901rEIB7qfkc4gCMN/VQysUYB0ln5gCsIerhlcowHpKPhEFYB9n" +
        "D7FQgDqUfN6mAOzlrGEWClCPks9bFID9HB1qoQB1Kfm8TAHYUzrcQgHqU/J5iQKwr3eHXChAH0o+P1IA9vbqsAsF6EfJ5ykFgJ+G" +
        "XihAX0o+31IAeDy+H36hAP0p+XxJAeBvn0NAKMAcSj7wo1+rPwC4zK8P/wEAG7H8AQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAgM7+C00hSJwYqkBDAAAAAElFTkSuQmCC";

    // Crée une image à partir d'une chaîne base64.
    private static Media.ImageSource EmbeddedClearIcon(string base64)
    {
        byte[] bytes = System.Convert.FromBase64String(base64);
        using System.IO.MemoryStream stream = new(bytes);
        Media.Imaging.BitmapImage image = new();
        image.BeginInit();
        image.CacheOption = Media.Imaging.BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    // Teinte une image : tous les pixels opaques prennent la
    // couleur donnée (l'alpha est conservé). Une image non
    // bitmap s'affiche telle quelle, non teintée. Délégué à
    // IconTintHelper : garde de dimensions, arithmétique sûre,
    // échec = source non teintée, cache borné. Mêmes pixels que
    // l'ancienne copie locale pour les images normales.
    private static Media.ImageSource? TintedClearIcon(Media.ImageSource? source, Brush? brush) =>
        IconTintHelper.Teinter(source, brush);

    // Voile gris par défaut derrière le X au survol (noir à 12 %).
    private static readonly Brush DefaultClearHoverBackground =
        PinceauHelper.Gele(Color.FromArgb(0x1F, 0x00, 0x00, 0x00));

    #endregion

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_clearButton != null)
        {
            _clearButton.Click -= ClearButton_Click;
            _clearButton.MouseEnter -= ClearButton_MouseEnter;
            _clearButton.MouseLeave -= ClearButton_MouseLeave;
        }
        TextChanged -= TextBox_TextChanged;
        if (_glowBorder != null) _glowBorder.SizeChanged -= OnFieldSizeChanged;
        SizeChanged -= OnFieldSizeChanged;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _errorTextBlock = GetTemplateChild("PART_ErrorText") as Controls.TextBlock;
        RefreshValidation();
        _clearButton = GetTemplateChild("PART_ClearButton") as Controls.Button;
        _clearImage = GetTemplateChild("PART_ClearImage") as Controls.Image;
        // Réapplication du template : oublier la bordure de survol
        // de l'ancien template, sinon le ??= de
        // EnsureClearButtonBorder gardait une bordure détachée et le
        // fond/rayon de survol du nouveau bouton n'était plus jamais
        // posé (même correctif que SearchBoxCustom, Lot 4C). Le
        // survol repart aussi à faux : l'ancien bouton a pu
        // disparaître sous la souris sans MouseLeave.
        _clearButtonBorder = null;
        _isClearHovered = false;
        if (_clearButton != null)
        {
            _clearButton.Click += ClearButton_Click;
            _clearButton.MouseEnter += ClearButton_MouseEnter;
            _clearButton.MouseLeave += ClearButton_MouseLeave;
            // Nom UIA du bouton X (audit UIA, équipe B ; déplacé après
            // GetTemplateChild au round 5, UIA-10 : posé avant la
            // réassignation, il visait l'ancien bouton — null à la
            // première application — et le bouton réel restait sans
            // nom). Contenu Image seule : le peer de base rendait un nom
            // vide. Nom localisé, rafraîchi au changement de Language.
            NommerBoutonEffacerUIA();
        }
        TextChanged += TextBox_TextChanged;
        CompileMask();
        ValidateText();
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_FieldGrid") as Controls.Grid);
        // La pastille couvre les DEUX colonnes du champ (texte + X) :
        // sinon, alignee a droite de la colonne texte, elle sauterait
        // de la largeur du bouton quand le X apparait / disparait.
        if (_badge != null) Controls.Grid.SetColumnSpan(_badge, 2);
        RefreshClearButton();
        RefreshClearIcon();
        RefreshClearButtonBackground();
        RefreshClearButtonCornerRadius();
        // Taille responsive du X : elle suit la hauteur du champ
        // (SizeChanged du contrôle + SizeChanged de la bordure du
        // champ, qui change aussi quand le message d'erreur apparaît
        // avec une Height fixée — le champ se tasse alors, le X doit
        // se tasser avec lui).
        SizeChanged -= OnFieldSizeChanged;
        SizeChanged += OnFieldSizeChanged;
        if (_glowBorder != null)
        {
            _glowBorder.SizeChanged -= OnFieldSizeChanged;
            _glowBorder.SizeChanged += OnFieldSizeChanged;
        }
        RefreshClearButtonSize();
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

    #region Largeur fixe (v58)

    /// <summary>
    /// Largeur désirée fixe (v58, harmonisation RA5.8 — même
    /// principe que PasswordRevealCustom, demande de Samuel :
    /// « même principe pour toutes les zones de texte »). Avant,
    /// le plafond MinWidth ne s'appliquait que si le conteneur
    /// donnait une largeur infinie ; avec une largeur finie
    /// (StackPanel, colonne Auto mesurée finie...), la largeur
    /// désirée suivait le texte tapé et le champ grandissait.
    /// Maintenant, quand Width est Auto, la largeur désirée est
    /// MinWidth (200 par défaut, RA5.7), quelle que soit la
    /// contrainte : le contenu ne pilote plus jamais la
    /// largeur, le texte défile dans le champ interne (PART_ContentHost, défilement natif du TextBox de base ; la barre suit HorizontalScrollBarVisibility de l'application, inchangée). En multiligne avec retour à la ligne (TextWrapping Wrap), la largeur reste fixe et c'est la hauteur qui suit les lignes. Width explicite : inchangé (le
    /// système de layout l'applique). Parent qui étire
    /// (Stretch) : inchangé (l'arrangement impose la largeur
    /// du parent, fixe elle aussi). Hauteur : inchangée.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (!double.IsNaN(Width)) return base.MeasureOverride(availableSize);
        // Mesure à la largeur fixe : avant, la base mesurait à la
        // largeur offerte (parfois infinie, ex. StackPanel
        // horizontal) puis seule la largeur retournée était ramenée
        // à MinWidth — la hauteur, elle, restait celle du texte
        // mesuré à l'autre largeur. En multiligne TextWrapping=Wrap,
        // le champ arrangé à MinWidth gardait la hauteur d'une ligne
        // mesurée large et le texte enroulé était rogné/défilant au
        // lieu que la hauteur suive les lignes (contraire au contrat
        // ci-dessus). On mesure donc directement à la largeur qui
        // sera arrangée (bornée par la largeur offerte quand le
        // parent est plus étroit : la hauteur mesurée reste alors
        // celle de la largeur réelle d'arrangement).
        double largeurFixe = LargeurDesireeFixe(Width, MinWidth, 0);
        double largeurMesure = Math.Min(availableSize.Width, largeurFixe);
        Size size = base.MeasureOverride(new Size(largeurMesure, availableSize.Height));
        size.Width = largeurFixe;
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
        if (d is TextBoxCustom control) control.RefreshValidation();
    }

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
            regleInterneActive: _maskRegex != null || _maskInvalid,
            regleInterneInvalide: !IsValid,
            messageInterne: _dernierMessageErreur,
            // IsValid séparé du message (v0.1.84) : la rangée du
            // masque ne s'arme que si l'app a posé un ErrorMessage
            // à afficher ; sans lui, aucun espace, aucun message —
            // ValidationState reste le lien d'affichage de l'app.
            afficherMessageInterne: ShowErrorMessage
                && !string.IsNullOrEmpty(ErrorMessage),
            afficherMessageNormal: ShowNormalValidationMessage);
        ValidationState? ancienEffectif = EffectiveValidationState;
        string ancienUia = _messageValidationUia;
        if (ancienEffectif != effectif) SetValue(EffectiveValidationStatePropertyKey, effectif);
        _messageValidationUia = messageUia == null ? string.Empty : ValidationHelper.TexteUiaValidation(messageUia);
        Brush? pinceau = ValidationHelper.PinceauMessage(
            effectif, ValidationMessageForeground, ValidationErrorBrush, ValidationSuccessBrush,
            legacyErrorForeground: ErrorForeground, legacyErrorBorderBrush: ErrorBorderBrush);
        ValidationHelper.UpdateValidation(
            _errorTextBlock, this, effectif, messageAffiche, espaceArme,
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

    #region Template (état du bouton X, validation)

    // Visibilité du X : seulement si ShowClearButton est vrai ET que
    // le champ n'est pas vide.
    private void RefreshClearButton()
    {
        if (_clearButton == null) return;
        // ClearIcon null = « pas de X du tout » (doc du DP) : sans
        // ce test, le bouton restait Visible avec une image
        // Collapsed — une zone cliquable invisible qui prenait la
        // colonne et effaçait au clic. IsReadOnly : le X ne doit pas
        // effacer un champ en lecture seule (parité avec le bouton
        // effacer du TextBox de base, dont le CanExecute exige
        // !IsReadOnly).
        Visibility souhaitee = ShowClearButton && ClearIcon != null && !IsReadOnly
            && !string.IsNullOrEmpty(Text)
            ? Visibility.Visible : Visibility.Collapsed;
        if (_clearButton.Visibility != souhaitee)
            _clearButton.Visibility = souhaitee;
    }

    // Couleur du X (teinte). Au survol, ClearIconHoverColor gagne.
    private void RefreshClearIcon()
    {
        if (_clearImage == null) return;
        Brush? couleur = _isClearHovered && ClearIconHoverColor != null ? ClearIconHoverColor : ClearIconColor;
        _clearImage.Source = TintedClearIcon(ClearIcon, couleur);
        _clearImage.Visibility = ClearIcon == null ? Visibility.Collapsed : Visibility.Visible;
    }

    // Fond derrière le X au survol (voile gris par défaut).
    private void RefreshClearButtonBackground()
    {
        RefreshClearButtonCornerRadius();
        if (_clearButtonBorder == null) return;
        _clearButtonBorder.Background = _isClearHovered
            ? (ClearIconHoverBackground ?? DefaultClearHoverBackground)
            : Media.Brushes.Transparent;
    }

    // Le survol suit les coins arrondis du champ.
    private void RefreshClearButtonCornerRadius()
    {
        EnsureClearButtonBorder();
        if (_clearButtonBorder != null)
            _clearButtonBorder.CornerRadius = CornerRadius;
    }

    // Taille du bouton X, responsive (P14, v53 — même correctif que
    // RefreshIconButtonSizes de SearchBoxCustom) : un carré de
    // (hauteur du champ − bordure − Padding vertical − 2 px d'air).
    // À 32 px de haut (défaut) : 24 px — le cercle de survol reste
    // DANS le champ (avant, 28 px fixes dépassaient de 2 px et le
    // cercle sortait du champ). La hauteur est celle de la bordure
    // du champ (PART_GlowBorder), pas celle du contrôle : le contrôle
    // grandit aussi quand le message d'erreur apparaît (rangée 1),
    // et le X ne doit pas grandir avec lui. Sur un champ plus haut,
    // le bouton grandit avec lui ; l'icône dedans (14 px) reste
    // fixe et centrée. Appelé au chargement et à chaque
    // redimensionnement (SizeChanged du contrôle et de glowBorder).
    private void RefreshClearButtonSize()
    {
        if (_clearButton == null) return;
        double hauteur = _glowBorder is { ActualHeight: > 0 }
            ? _glowBorder.ActualHeight
            : (ActualHeight > 0 ? ActualHeight : 32.0);
        double reserve = BorderThickness.Top + BorderThickness.Bottom
            + Padding.Top + Padding.Bottom + 2.0;
        double taille = Math.Max(0, hauteur - reserve);
        _clearButton.Width = taille;
        _clearButton.Height = taille;
    }

    private void OnFieldSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshClearButtonSize();
    }

    // La bordure du bouton n'existe que quand son template est appliqué
    // (après OnApplyTemplate) : on la cherche paresseusement.
    private void EnsureClearButtonBorder()
    {
        _clearButtonBorder ??= _clearButton?.Template?.FindName("PART_ClearButtonBorder", _clearButton) as Controls.Border;
    }

    // Clic sur le X : on efface le texte et on remet le focus.
    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        // Lecture seule : le bouton est masqué, mais un clic déjà en
        // vol (bascule IsReadOnly entre MouseDown et Click) ne doit
        // pas effacer.
        if (IsReadOnly) return;
        // SetCurrentValue : le X met à jour la source du Binding
        // TwoWay sur Text au lieu de le détruire (RA2.5).
        SetCurrentValue(TextProperty, string.Empty);
        Focus();
    }

    private void ClearButton_MouseEnter(object sender, WPF.Input.MouseEventArgs e)
    {
        _isClearHovered = true;
        RefreshClearIcon();
        RefreshClearButtonBackground();
    }

    private void ClearButton_MouseLeave(object sender, WPF.Input.MouseEventArgs e)
    {
        _isClearHovered = false;
        RefreshClearIcon();
        RefreshClearButtonBackground();
    }

    // Le texte a changé (tapé, collé, effacé) : le X apparaît/disparaît.
    private void TextBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
    {
        RefreshClearButton();
        ValidateText();
    }

    // Propriétés héritées qui changent le rendu du X sans
    // callback propre : IsReadOnly masque/affiche le X ; Padding
    // et BorderThickness entrent dans le calcul de sa taille
    // responsive, qui ne se recalculait qu'au SizeChanged — un
    // Padding changé à taille constante laissait un X de
    // l'ancienne taille. Nom UIA localisé du bouton X : pose
    // initiale et rafraîchissement au changement de Language,
    // sans écraser un nom du consommateur (variantes connues,
    // voir UiaHelper.PoserNomLocaliseUia).
    private void NommerBoutonEffacerUIA()
        => UiaHelper.PoserNomLocaliseUia(_clearButton, "TextBox_Clear", "Clear text",
            StringTable.Get("TextBox_Clear", "Clear text", null, Language.IetfLanguageTag));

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
        if (e.Property == LanguageProperty) NommerBoutonEffacerUIA();
        if (e.Property == IsReadOnlyProperty) RefreshClearButton();
        else if (e.Property == PaddingProperty || e.Property == BorderThicknessProperty)
            RefreshClearButtonSize();
    }

    // Plafonds regex : le timeout de 100 ms borne UN match, pas
    // la compilation d'un pattern géant ni la somme des
    // validations par frappe. LongueurMaxPatternRegex : au-delà,
    // le pattern est invalide sans compilation (un pattern
    // légitime tient en quelques centaines de caractères).
    // LongueurMaxTexteRegex : au-delà, le texte est invalide
    // sans lancer le regex. RegexCacheMax : nombre de patterns
    // compilés gardés en cache (purge totale au-delà). Plafond
    // texte aligné sur le plafond documenté de 1M caractères
    // (correctif SEC-15, 2026-12-04 : à 100 000, un collage
    // légitime de 1 Mo était déclaré invalide sans validation).
    // La protection anti-DoS tient toujours : le timeout de 100
    // ms borne chaque match, et un pattern catastrophique tombe
    // en timeout (texte invalide), jamais en gel.
    internal const int LongueurMaxPatternRegex = 4096;
    internal const int LongueurMaxTexteRegex = 1000000;
    internal const int RegexCacheMax = 32;

    // Cache de compilation borné (v59, lot 2C) : un Binding qui
    // pousse des patterns en boucle (ou OnApplyTemplate répété) ne
    // recompile plus le même pattern. Les patterns au-delà du
    // plafond n'y entrent jamais (leur clé géante resterait en
    // mémoire). Regex est thread-safe en lecture (IsMatch) ; le
    // verrou ne protège que le dictionnaire.
    private static readonly Dictionary<string, Regex?> CacheMasques = new(StringComparer.Ordinal);
    private static readonly object VerrouCacheMasques = new();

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
    // 100 ms) pour un pattern, ou null si le pattern est mal formé
    // ou trop long. Ne lève jamais. Même ancrage strict et même
    // timeout qu'avant (v57, C9/C1) : le $ de .NET matcherait avant
    // un \n final ("123\n" passerait [0-9]+), \z exige la vraie
    // fin ; un masque catastrophique ((a+)+$...) ne gèle plus le
    // thread UI (au timeout, ValidateText traite le texte comme
    // invalide).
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
    // Audit exhaustif (équipe 1) : l'analyseur de Regex est
    // récursif ; un pattern de 4096 parenthèses ouvrantes peut
    // partir en StackOverflowException à la compilation, non
    // rattrapable. Au-delà de 100 niveaux, pattern invalide sans
    // compilation (même garde que PasswordBoxCustom).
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

    private static Regex? ObtenirRegexMasque(string pattern)
    {
        if (pattern.Length > LongueurMaxPatternRegex) return null;
        if (ProfondeurRegexExcessive(pattern)) return null;
        lock (VerrouCacheMasques)
        {
            if (CacheMasques.TryGetValue(pattern, out Regex? enCache)) return enCache;
        }
        Regex? compile;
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
            compile = new Regex(motifAncre, OptionsNonBacktracking, OptionsNonBacktracking != RegexOptions.None ? TimeSpan.FromSeconds(2) : TimeSpan.FromMilliseconds(100));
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
            // classique lève à son tour (ArgumentException).
            try
            {
                compile = new Regex(motifAncre, RegexOptions.None, TimeSpan.FromMilliseconds(100));
            }
            catch (ArgumentException)
            {
                compile = null;
            }
        }
        catch (ArgumentException)
        {
            compile = null;
        }
        lock (VerrouCacheMasques)
        {
            if (CacheMasques.Count >= RegexCacheMax && !CacheMasques.ContainsKey(pattern))
                CacheMasques.Clear();
            CacheMasques[pattern] = compile;
        }
        return compile;
    }

    // Compile le masque une fois (au lieu de le recompiler à chaque
    // frappe). Un pattern mal formé ou trop long ne plante pas :
    // _maskInvalid est vrai, et ValidateText met IsValid à faux
    // (message seulement si l'app a posé ErrorMessage).
    private void CompileMask()
    {
        _maskInvalid = false;
        _maskRegex = null;
        if (string.IsNullOrEmpty(InputMask)) return;
        _maskRegex = ObtenirRegexMasque(InputMask);
        _maskInvalid = _maskRegex == null;
    }

    // Recalcule IsValid + le message d'erreur. Appelé à chaque
    // TextChanged, au chargement (OnApplyTemplate, RA6.2) et
    // quand InputMask / ErrorMessage change. Ne touche à
    // _errorTextBlock que s'il existe déjà (null guard,
    // RA6.1/6.4 : le callback d'InputMask peut arriver avant que
    // le template soit appliqué). Règles : pas de masque =
    // valide ; champ vide = valide (pas d'erreur avant d'avoir
    // tapé) ; masque mal formé = invalide ; le message est
    // ErrorMessage tel quel, vide si l'app n'en a pas posé
    // (IsValid séparé du message, rapport v0.1.84). Garde de
    // réentrance de
    // ValidateText : poser IsValid peut déclencher un handler
    // consommateur (binding, AddValueChanged) qui repose Text ou
    // InputMask, donc ValidateText en pleine validation. Sans
    // garde, les validations s'empilaient (récursion jusqu'à
    // StackOverflow si le handler repose à chaque fois) et la
    // validation externe, reprenant avec son texte périmé,
    // écrasait le verdict frais. Le garde transforme la
    // réentrance en une revalidation unique, sur l'état courant,
    // après la passe en cours.
    private bool _enValidation;
    private bool _revaliderEnAttente;
    private string _dernierMessageErreur = string.Empty;

    /// <summary>Message d'erreur courant (pour le peer UIA : texte d'aide).</summary>
    internal string MessageErreurActuel => _dernierMessageErreur;

    private void ValidateText()
    {
        if (_enValidation)
        {
            _revaliderEnAttente = true;
            return;
        }
        _enValidation = true;
        try
        {
            do
            {
                _revaliderEnAttente = false;
                ValiderUneFois();
            }
            while (_revaliderEnAttente);
        }
        finally
        {
            _enValidation = false;
        }
    }

    private void ValiderUneFois()
    {
        bool valid;
        string message;
        // Une seule lecture de Text (audit v59, équipe A) :
        // chaque lecture peut matérialiser la chaîne différée
        // du TextContainer (O(n)) ; le verdict ne doit pas
        // mélanger deux lectures si un handler repose Text
        // entre-temps (la revalidation en attente tranchera).
        string texte = Text ?? string.Empty;
        if (_maskInvalid)
        {
            valid = false;
            // Aucun message imposé (v0.1.84) : seul l'ErrorMessage
            // posé par l'app s'affiche, même masque mal formé.
            message = ErrorMessage ?? string.Empty;
        }
        else if (_maskRegex == null)
        {
            valid = true;
            message = string.Empty;
        }
        else if (texte.Length == 0)
        {
            valid = true;
            message = string.Empty;
        }
        else if (texte.Length > LongueurMaxTexteRegex)
        {
            // Texte géant (v59, lot 2C) : invalide sans lancer le
            // regex — 100 ms par frappe sur un texte hostile
            // saturerait le thread UI en agrégat. Même verdict et
            // même message qu'un non-match.
            valid = false;
            message = ErrorMessage ?? string.Empty;
        }
        else
        {
            // Timeout regex (v57, C1) : un masque catastrophique qui
            // dépasse 100 ms lève RegexMatchTimeoutException — le
            // texte est alors invalide, sans gel ni crash (même
            // esprit que le masque mal formé).
            bool matches;
            try
            {
                matches = _maskRegex.IsMatch(texte);
            }
            catch (RegexMatchTimeoutException)
            {
                matches = false;
            }
            if (matches)
            {
                valid = true;
                message = string.Empty;
            }
            else
            {
                valid = false;
                message = ErrorMessage ?? string.Empty;
            }
        }
        // Poses seulement sur changement (optimisation
        // 2026-12-04, MAX-06) : ValidateText part à chaque
        // frappe ; reposer la même valeur IsValid et le même
        // message ne produit aucun effet visible mais coûte la
        // machinerie DP à chaque caractère.
        bool ancienValid = IsValid;
        if (ancienValid != valid) SetValue(IsValidPropertyKey, valid);
        _dernierMessageErreur = message;
        // Rendu + notification UIA par le mécanisme partagé
        // (ValidationHelper, v61) : le message passe par la
        // rangée réservée (fini le saut Collapsed -> Visible)
        // et le HelpText effectif — aide de l'app prioritaire,
        // sinon message de validation — n'est notifié que sur
        // changement réel (ancien canal : WPF n'expose pas
        // IsDataValidForForm aux peers, le HelpText est le
        // canal, audit v59 équipe A).
        RefreshValidation();
    }

    #endregion
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="TextBoxCustom"/> :
/// même contrat que le peer de base (motifs Text et Value), nom et
/// texte d'aide gardés — un peer ne doit jamais lever sur
/// un objet consommateur hostile (TPL-05) : le GetNameCore
/// de base passe par GetPlainText (Content.ToString() sans
/// garde d'un ContentControl) et LabeledBy (GetName du peer
/// étiquette), le GetHelpTextCore de base par le ToolTip
/// FrameworkElement et son GetPlainText. Repli gardé : les
/// valeurs posées par AutomationProperties, lues
/// directement.
/// </summary>
public class TextBoxCustomAutomationPeer : TextBoxAutomationPeer, IValueProvider
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public TextBoxCustomAutomationPeer(TextBoxCustom owner) : base(owner) { }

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
        try { texte = (Owner as TextBoxCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        string aide;
        try { aide = base.GetHelpTextCore(); }
        catch { aide = AutomationProperties.GetHelpText(Owner) ?? string.Empty; }
        // Champ invalide sans aide posée : le message d'erreur EST
        // l'aide utile pour un lecteur d'écran — avant, l'invalidité
        // n'existait qu'en couleur de bordure et en texte visuel
        // sous le champ, invisibles à UIA.
        // Message de validation effectif (masque interne et/ou
        // verdict de l'app) : même canal, priorité inchangée.
        if (string.IsNullOrEmpty(aide) && Owner is TextBoxCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }

    // Motif Scroll gardé : le peer de
    // base rend le peer du ScrollViewer interne tel quel ;
    // son SetScrollPercent laisse passer NaN (voir
    // FournisseurScrollGarde).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        // Motif Value gardé : le SetValue de base pose par le setter
        // CLR Text et détruit un Binding sur Text — voir
        // FournisseurValeurTexteGarde.
        if (patternInterface == PatternInterface.Value)
            return FournisseurValeur();
        if (patternInterface == PatternInterface.Scroll)
        {
            return base.GetPattern(patternInterface) is IScrollProvider interne
                ? new FournisseurScrollGarde(interne)
                : null;
        }
        return base.GetPattern(patternInterface);
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA — un handler qui lève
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


    // IValueProvider ré-implémenté : l'implémentation explicite
    // de TextBoxAutomationPeer pose par le setter CLR Text — un
    // cast direct du peer en IValueProvider (chemin des harnais
    // de test) détruisait donc encore un Binding, même avec
    // GetPattern gardé. Délégation au fournisseur gardé
    // (SetCurrentValue).
    string IValueProvider.Value => FournisseurValeur().Value;

    bool IValueProvider.IsReadOnly => FournisseurValeur().IsReadOnly;

    void IValueProvider.SetValue(string value) => FournisseurValeur().SetValue(value);

    private FournisseurValeurTexteGarde FournisseurValeur()
        => new((Controls.TextBox)Owner);

    // Note (intégration audit équipe 1) : WPF n'expose aucun
    // IsDataValidForFormCore sur AutomationPeer (vérifié dans
    // les sources dotnet/wpf : ni AutomationPeer ni
    // UIElementAutomationPeer ne portent la propriété, et
    // GetPropertyValue(int) est interne) — l'invalidité est
    // donc exposée par le repli GetHelpTextCore ci-dessus,
    // seul canal UIA disponible pour un peer WPF.
}
