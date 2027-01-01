// CustomObjectWPF — DatePickerCustom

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
/// Champ de date dans le style de la librairie : un TextBox (la date
/// tapée ou affichée, au format DateFormat) + un bouton avec une
/// icône calendrier qui ouvre un calendrier (Popup) pour choisir
/// la date à la souris. L'icône est dessinée en code (formes WPF) :
/// sa couleur se change avec CalendarIconColor (null = Foreground).
/// SelectedDate = la date choisie (null = rien, liée TwoWay par
/// défaut : un Binding sans Mode remonte les choix dans la
/// source) ; DisplayDate = le mois affiché quand le calendrier
/// s'ouvre (ça ne remplit pas le champ : le champ montre
/// SelectedDate ; liée TwoWay par défaut, nouveau v57 ;
/// DisplayDate suit SelectedDate quand elle change, sauf pose
/// explicite plus récente — voir DisplayDate) ;
/// DateFormat = le format d'affichage (défaut
/// "dd/MM/yyyy") ; Watermark = le texte d'aide quand le champ est
/// vide ; FirstDayOfWeek = le premier jour du calendrier (lundi).
/// Le calendrier est un vrai Calendar WPF (pas un calendrier
/// redessiné) : navigation par mois, flèches clavier, date du jour
/// mise en évidence.
/// NOTE — fond avec une image : pas besoin d'une propriété pour le
/// champ, le Background hérité accepte déjà un ImageBrush (la bordure
/// découpe l'image à ses coins arrondis, comme les images de piste
/// du ToggleSwitch) :
///   Background = new ImageBrush(new BitmapImage(
///       new Uri("pack://application:,,,/Images/fond.png")));
/// Pour le calendrier (la Popup), c'est CalendarBackground : la même
/// chose, mais pour le fond derrière le calendrier :
///   CalendarBackground = new ImageBrush(new BitmapImage(
///       new Uri("pack://application:,,,/Images/fond.png")));
///
/// Template en XAML (Model/DatePickerCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59 lot 5A) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous). Les styles de cellules du calendrier
/// (transparents, sans bordure — correctif v58 des lignes
/// blanches, VAL-43) vivent en ressources du dictionnaire et
/// s'appliquent au Calendar du template. Le clip arrondi du
/// cadre du calendrier reste posé en code (RefreshDropBorderClip).
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_DateTextBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_CalendarButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_CalendarButtonBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_CalendarPopup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_DropBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_Calendar", Type = typeof(Controls.Calendar))]
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class DatePickerCustom : Control
{
    // Le template vit en XAML (Model/DatePickerCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur DatePickerCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static DatePickerCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DatePickerCustom),
            new FrameworkPropertyMetadata(typeof(DatePickerCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(DatePickerCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(DatePickerCustom));
    }

    #region Dependency Properties

    /// <summary>
    /// La date choisie (null = rien). Liée TwoWay par défaut
    /// (BindsTwoWayByDefault, v56 — RA12.8 disait déjà « SelectedDate
    /// TwoWay », le code ne le faisait pas) : un Binding sans Mode
    /// explicite remonte les choix (clic dans le calendrier, date
    /// tapée) dans la source, comme le DatePicker de WPF.
    ///   &lt;custom:DatePickerCustom SelectedDate="{Binding DateSortie}" /&gt;
    /// Quand SelectedDate change et a une valeur, DisplayDate la
    /// suit si le mois affiché diffère (voir DisplayDate).
    /// SelectedDate effacée (null) ne déplace pas DisplayDate.
    /// </summary>
    public static readonly DependencyProperty SelectedDateProperty =
        DependencyProperty.Register(
            nameof(SelectedDate),
            typeof(DateTime?),
            typeof(DatePickerCustom),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedDateChanged));

    /// <summary>
    /// Le mois affiché dans le calendrier quand il s'ouvre (la date
    /// choisie, elle, est SelectedDate). Ça ne remplit PAS le champ :
    /// le champ montre SelectedDate, DisplayDate choisit juste le
    /// mois visible à l'ouverture. Défaut : aujourd'hui (évalué une
    /// fois, au premier chargement de la classe — comme le DatePicker
    /// de WPF). Pour bien voir l'effet, pose un mois loin
    /// d'aujourd'hui (ex. : DisplayDate="2027-06-01" ouvre sur
    /// juin 2027). Règle de suivi (v56, comme le DatePicker de
    /// WPF) : quand SelectedDate change et a une valeur — clic,
    /// date tapée, code ou Binding — si le mois affiché diffère
    /// du mois de SelectedDate, DisplayDate devient SelectedDate
    /// (posée avec SetCurrentValue : un Binding sur DisplayDate
    /// survit). Poser SelectedDate=1972 ouvre donc le calendrier
    /// sur 1972, plus sur le mois courant. Une pose explicite de
    /// DisplayDate plus récente (code, XAML, Binding ou flèches
    /// du calendrier via la liaison TwoWay) gagne ensuite,
    /// jusqu'au prochain changement de SelectedDate : ouvrir le
    /// calendrier n'écrase pas cette pose (P3, rapport v52,
    /// corrigé en v53 et conservé). SelectedDate effacée (null)
    /// ne déplace pas DisplayDate. À l'ouverture, le mois de
    /// SelectedDate est garanti sauf pose explicite plus récente
    /// (voir OnIsDropDownOpenChanged). Liée TwoWay par défaut
    /// (BindsTwoWayByDefault, nouveau v57, comme le DatePicker de
    /// WPF) : un Binding sans Mode explicite remonte aussi les
    /// navigations du calendrier dans la source ; le suivi de
    /// SelectedDate pose avec SetCurrentValue, donc il met la
    /// source à jour au lieu de détruire le Binding.
    /// </summary>
    public static readonly DependencyProperty DisplayDateProperty =
        DependencyProperty.Register(
            nameof(DisplayDate),
            typeof(DateTime),
            typeof(DatePickerCustom),
            new FrameworkPropertyMetadata(
                DateTime.Today,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnDisplayDateChanged));

    /// <summary>
    /// Format d'affichage de la date dans le champ (et format
    /// reconnu en priorité quand on tape une date). Défaut :
    /// "dd/MM/yyyy" (ex. : 18/11/2026). Un format invalide ne
    /// plante pas : l'affichage retombe sur "dd/MM/yyyy" et la
    /// saisie passe à l'analyse libre.
    /// </summary>
    public static readonly DependencyProperty DateFormatProperty =
        DependencyProperty.Register(
            nameof(DateFormat),
            typeof(string),
            typeof(DatePickerCustom),
            new PropertyMetadata("dd/MM/yyyy", OnDateFormatChanged, CoerceDateFormat));

    /// <summary>
    /// Texte affiché quand le champ est vide (ex. « Nom… »). "Choisir une date...").
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(DatePickerCustom),
            new PropertyMetadata(string.Empty, OnWatermarkChanged, CoerceWatermark));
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
    /// Couleur du Watermark. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

    /// <summary>
    /// Coins arrondis du champ (et du cadre du calendrier).
    /// 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(DatePickerCustom),
            new PropertyMetadata(new CornerRadius(10), OnCornerRadiusChanged, CoerceCornerRadius));
    // Coercition des coins (re-vérification cycle de
    // vie/hostiles 2026-12-06, harmonisation RA5.8 avec les
    // contrôles déjà coercés) : rayons NaN/infinis/négatifs
    // assainis par BornesSecurite.CoinsSurs.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        return baseValue is CornerRadius coins ? BornesSecurite.CoinsSurs(coins) : baseValue;
    }


    // Le rayon change : le clip arrondi du cadre du calendrier
    // suit. Gardé null : le callback peut rouler avant
    // OnApplyTemplate (RA6.1).
    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c) c.RefreshDropBorderClip();
    }

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Couleur de l'icône calendrier du bouton (dessinée en code).
    /// null (défaut) = la couleur du Foreground. Une image n'est pas
    /// concernée : l'icône est un dessin, pas une image externe.
    /// </summary>
    public static readonly DependencyProperty CalendarIconColorProperty =
        DependencyProperty.Register(
            nameof(CalendarIconColor),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => CalendarIconColorProperty)));

    /// <summary>
    /// Fond du calendrier (la Popup qui s'ouvre). null (défaut) =
    /// blanc. Accepte un ImageBrush pour mettre une image en fond
    /// du calendrier, comme Background le fait pour le champ :
    ///   CalendarBackground = new ImageBrush(new BitmapImage(
    ///       new Uri("pack://application:,,,/Images/fond.png")));
    /// </summary>
    public static readonly DependencyProperty CalendarBackgroundProperty =
        DependencyProperty.Register(
            nameof(CalendarBackground),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => CalendarBackgroundProperty)));

    /// <summary>
    /// Premier jour de la semaine dans le calendrier = la PREMIÈRE
    /// COLONNE (à gauche). Monday (défaut) = la semaine commence
    /// lundi : lun. mar. mer. jeu. ven. sam. dim. Sunday = elle
    /// commence dimanche : dim. lun. mar. mer. jeu. ven. sam.
    /// En français, lundi est déjà le premier jour par défaut, donc
    /// avec le défaut on ne voit pas de différence — c'est pour ça
    /// qu'on a l'impression que ça ne fait rien. Pour voir l'effet,
    /// essaie Sunday.
    /// </summary>
    public static readonly DependencyProperty FirstDayOfWeekProperty =
        DependencyProperty.Register(
            nameof(FirstDayOfWeek),
            typeof(DayOfWeek),
            typeof(DatePickerCustom),
            new PropertyMetadata(DayOfWeek.Monday),
            IsValidFirstDayOfWeek);

    // Même validation que Calendar.FirstDayOfWeek (sources
    // WPF, Calendar.IsValidFirstDayOfWeek) : sans elle, un
    // (DayOfWeek)99 posé en code était accepté ici puis
    // rejeté en silence par la liaison du template vers le
    // Calendar — la propriété relisait 99, le calendrier
    // gardait l'ancien premier jour.
    private static bool IsValidFirstDayOfWeek(object value)
        => value is DayOfWeek jour && jour >= DayOfWeek.Sunday && jour <= DayOfWeek.Saturday;

    /// <summary>
    /// Le calendrier est-il ouvert ? (lecture/écriture en code/XAML).
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(DatePickerCustom),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsDropDownOpenChanged,
                CoerceIsDropDownOpen));

    // Coercition désactivé (parité DatePicker de base,
    // OnCoerceIsDropDownOpen) : un contrôle désactivé ne
    // peut pas ouvrir son calendrier, et se désactiver
    // calendrier ouvert le referme (re-coercition dans
    // OnPropertyChanged).
    private static object CoerceIsDropDownOpen(DependencyObject d, object baseValue)
    {
        if (baseValue is true && d is DatePickerCustom c && !c.IsEnabled) return false;
        return baseValue;
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(DatePickerCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(DatePickerCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(DatePickerCustom),
            new PropertyMetadata((Color)ColorConverter.ConvertFromString("#FF00D1FF"), OnNeonPropertyChanged));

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
            typeof(DatePickerCustom),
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
            typeof(DatePickerCustom),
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
            typeof(DatePickerCustom),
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
            typeof(DatePickerCustom),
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
            typeof(DatePickerCustom),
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
            typeof(DatePickerCustom),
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
            typeof(DatePickerCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(DatePickerCustom),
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
            typeof(DatePickerCustom),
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
            typeof(DatePickerCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(DatePickerCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;


    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(DatePickerCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));
    #endregion

    #region Événements SelectedDateChanged / DisplayDateChanged / CalendarOpened / CalendarClosed

    /// <summary>
    /// Se déclenche quand SelectedDate change (calendrier, date
    /// tapée, code ou Binding), avec l'ancienne et la nouvelle
    /// date (null = aucune).
    /// En XAML : SelectedDateChanged="MaDate_SelectedDateChanged".
    /// En code : maDate.SelectedDateChanged += (s, e) => { DateTime? n = e.NewValue; };
    /// Réentrance : un handler qui repose SelectedDate
    /// (ou DisplayDate) pendant l'événement ne boucle pas et ne
    /// reçoit aucun événement périmé : la repose est mise en
    /// attente (la dernière valeur gagne) et annoncée après la
    /// fin de la levée courante, avec un ancien cohérent (la
    /// dernière valeur annoncée). Une repose identique à la
    /// valeur finale ne lève aucun événement supplémentaire.
    /// Borne de sécurité : au plus 10 levées enchaînées par
    /// changement initial ; au-delà, la dernière valeur est
    /// gardée sans événement (voir LeverEvenementsDatesEnAttente).
    /// </summary>
    public static readonly RoutedEvent SelectedDateChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectedDateChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<DateTime?>),
            typeof(DatePickerCustom));

    /// <summary>SelectedDateChanged.</summary>
    public event RoutedPropertyChangedEventHandler<DateTime?> SelectedDateChanged
    {
        add => AddHandler(SelectedDateChangedEvent, value);
        remove => RemoveHandler(SelectedDateChangedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand DisplayDate change (navigation dans le
    /// calendrier, code ou Binding), avec l'ancien et le nouveau
    /// mois affiché.
    /// En XAML : DisplayDateChanged="MaDate_DisplayDateChanged".
    /// Même garde anti-réentrance que SelectedDateChanged
    /// repose pendant la levée mise en attente,
    /// dernière valeur gagnante, aucun événement périmé.
    /// </summary>
    public static readonly RoutedEvent DisplayDateChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DisplayDateChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<DateTime>),
            typeof(DatePickerCustom));

    /// <summary>DisplayDateChanged.</summary>
    public event RoutedPropertyChangedEventHandler<DateTime> DisplayDateChanged
    {
        add => AddHandler(DisplayDateChangedEvent, value);
        remove => RemoveHandler(DisplayDateChangedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le calendrier s'ouvre (IsDropDownOpen
    /// passe à vrai), comme le DatePicker de WPF.
    /// En XAML : CalendarOpened="MaDate_CalendarOpened".
    /// </summary>
    public static readonly RoutedEvent CalendarOpenedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(CalendarOpened),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(DatePickerCustom));

    /// <summary>CalendarOpened.</summary>
    public event RoutedEventHandler CalendarOpened
    {
        add => AddHandler(CalendarOpenedEvent, value);
        remove => RemoveHandler(CalendarOpenedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le calendrier se ferme (IsDropDownOpen
    /// passe à faux), comme le DatePicker de WPF.
    /// En XAML : CalendarClosed="MaDate_CalendarClosed".
    /// </summary>
    public static readonly RoutedEvent CalendarClosedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(CalendarClosed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(DatePickerCustom));

    /// <summary>CalendarClosed.</summary>
    public event RoutedEventHandler CalendarClosed
    {
        add => AddHandler(CalendarClosedEvent, value);
        remove => RemoveHandler(CalendarClosedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>La date choisie (null = rien).</summary>
    [Category("Données")]
    [Description("La date choisie (null = rien).")]
    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    /// <summary>Le mois affiché dans le calendrier quand il s'ouvre (la date choisie, elle, est SelectedDate).</summary>
    [Category("Données")]
    [Description("Le mois affiché dans le calendrier quand il s'ouvre (la date choisie, elle, est SelectedDate).")]
    public DateTime DisplayDate
    {
        get => (DateTime)GetValue(DisplayDateProperty);
        set => SetValue(DisplayDateProperty, value);
    }

    /// <summary>Format d'affichage de la date dans le champ (et format reconnu en priorité quand on tape une date).</summary>
    [Category("Comportement")]
    [Description("Format d'affichage de la date dans le champ (et format reconnu en priorité quand on tape une date).")]
    public string DateFormat
    {
        get => (string)GetValue(DateFormatProperty);
        set => SetValue(DateFormatProperty, value);
    }

    /// <summary>Texte affiché quand le champ est vide (ex. « Nom… »).</summary>
    [Category("Texte")]
    [Description("Texte affiché quand le champ est vide (ex. « Nom… »).")]
    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    /// <summary>Couleur du Watermark.</summary>
    [Category("Apparence")]
    [Description("Couleur du Watermark.")]
    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    /// <summary>Coins arrondis du champ (et du cadre du calendrier).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du champ (et du cadre du calendrier).")]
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

    /// <summary>Couleur de l'icône calendrier du bouton (dessinée en code).</summary>
    [Category("Apparence")]
    [Description("Couleur de l'icône calendrier du bouton (dessinée en code).")]
    public Brush CalendarIconColor
    {
        get => (Brush)GetValue(CalendarIconColorProperty);
        set => SetValue(CalendarIconColorProperty, value);
    }

    /// <summary>Fond du calendrier (la Popup qui s'ouvre).</summary>
    [Category("Apparence")]
    [Description("Fond du calendrier (la Popup qui s'ouvre).")]
    public Brush CalendarBackground
    {
        get => (Brush)GetValue(CalendarBackgroundProperty);
        set => SetValue(CalendarBackgroundProperty, value);
    }

    /// <summary>Premier jour de la semaine dans le calendrier = la PREMIÈRE COLONNE (à gauche).</summary>
    [Category("Comportement")]
    [Description("Premier jour de la semaine dans le calendrier = la PREMIÈRE COLONNE (à gauche).")]
    public DayOfWeek FirstDayOfWeek
    {
        get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    /// <summary>Le calendrier est-il ouvert ? (lecture/écriture en code/XAML).</summary>
    [Category("Données")]
    [Description("Le calendrier est-il ouvert ? (lecture/écriture en code/XAML).")]
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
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

    /// <summary>NeonRadius.</summary>
    [Category("Néon")]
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

    /// <summary>Coin où se pose la pastille badge.</summary>
    [Category("Badge")]
    [Description("Coin où se pose la pastille badge.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    #endregion

    #region Champs

    private Controls.TextBox? _dateTextBox;
    // Garde anti-commit fantôme : le texte n'est commité que
    // s'il a été modifié par l'utilisateur.
    // _synchronisationTexte distingue les poses de SyncText des
    // frappes ; _texteModifie dit si un commit a lieu d'être.
    private bool _texteModifie;
    private bool _synchronisationTexte;
    // Dernier texte posé par SyncText : un texte revenu à
    // l'identique (frappe puis effacement) n'est pas un
    // choix — CommitText le compare au lieu de commiter
    // (reste du bug VAL-11 : l'heure d'un SelectedDate
    // posé en code survivait au passage sans frappe, mais
    // pas à un aller-retour frappe/effacement).
    private string _dernierTexteSynchronise = string.Empty;
    private Controls.Button? _calendarButton;
    private Popup? _calendarPopup;
    private bool _rendreFocusALaFermeture;

    // Patron capture (HORM-02, harmonisation RA5.8) : le
    // DatePicker gardait StaysOpen=false — le PopupRoot
    // tenait la capture et la perdait dès qu'un autre
    // Popup capturait (autre fenêtre comprise) : trois
    // popups simultanés dans trois fenêtres étaient
    // impossibles, et la fermeture arrivait sans passer
    // par notre discrimination. Même patron que
    // ComboBoxCustom/ColorPickerCustom/TimePickerCustom :
    // StaysOpen=true, capture SubTree tenue par le
    // contrôle, exemption Popup frère (toute fenêtre),
    // réarmement sur fermeture du frère.
    private bool _captureExemptee;
    private UIElement? _racineCapture;
    private MouseEventHandler? _surCaptureChangee;
    private KeyboardFocusChangedEventHandler? _surFocusCapture;
    private Popup? _popupFrereSurveille;
    private EventHandler? _surFermetureFrere;
    private UIElement? _contenuPopupCrochet;
    // Photo de SelectedDate à l'ouverture (parité
    // DatePicker de base, _originalSelectedDate) : Échap
    // dans le calendrier la restaure, car les flèches du
    // Calendar changent la sélection en direct.
    private DateTime? _dateOuverture;

    // Suivi de la Popup partagé : PopupFollowHelper (Common.cs)
    // tient la garde VIE-02, le suivi LayoutUpdated et la
    // fermeture au déchargement — avant, ce mécanisme était
    // recopié dans chaque contrôle à popup.
    private readonly PopupFollowHelper _suiviPopup;
    private Controls.Calendar? _calendar;
    private Controls.TextBlock? _watermark;

    // Cadre de la Popup du calendrier : il porte le clip arrondi
    // qui rogne les coins carrés du Calendar.
    private Border? _dropBorder;
    // Cache du clip arrondi : RefreshDropBorderClip ne
    // reconstruit la géométrie que si taille ou rayon ont
    // changé (SizeChanged + callback CornerRadius).
    private bool _clipPose;
    private double _clipLargeur;
    private double _clipHauteur;
    private CornerRadius _clipRayon;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Suivi DisplayDate -> SelectedDate. _displayDateExplicite :
    // DisplayDate a été déplacée APRÈS le dernier changement de
    // SelectedDate (pose de l'app ou navigation aux flèches) :
    // cette pose gagne à l'ouverture, jusqu'au prochain
    // changement de SelectedDate. _displayDateSuitSelection :
    // vrai seulement pendant la pose interne de suivi, pour ne
    // pas la confondre avec une pose explicite dans
    // OnDisplayDateChanged.
    private bool _displayDateExplicite;
    private bool _displayDateSuitSelection;

    // Garde anti-réentrance des événements de dates : sans elle,
    // un handler SelectedDateChanged qui repose SelectedDate
    // relançait le callback DP en pleine levée : les handlers
    // suivants recevaient un ancien -> nouveau déjà dépassé, et
    // un handler qui repose toujours une autre date bouclait
    // sans fin. Mécanisme (filet le moins intrusif, contrat
    // inchangé) : pendant une levée (_leveEvenementsDates), un
    // callback DP fait quand même sa synchronisation interne
    // (alignement DisplayDate, champ, calendrier) mais ne lève
    // rien : il marque sa propriété « en attente ». Le pilote
    // (LeverEvenementsDatesEnAttente, déjà sur la pile) draine
    // ensuite les attentes : chaque événement annonce dernière
    // valeur notifiée -> valeur effective, donc la chaîne reste
    // cohérente (l'ancien d'un événement est le nouveau du
    // précédent), la dernière repose gagne (les valeurs
    // intermédiaires reposées pendant la même levée ne sont
    // jamais annoncées), et une repose revenue à la valeur
    // notifiée ne lève rien. DisplayDate est drainée avant
    // SelectedDate : l'alignement du mois précède l'annonce du
    // choix, comme hors réentrance. Borne de sécurité :
    // MaxLeveesDates levées par changement initial ; au-delà,
    // les dernières valeurs sont gardées sans événement et les
    // ancres resynchronisées en silence (le prochain changement
    // annonce alors depuis la valeur gardée). Une exception de
    // handler se propage comme avant ; l'ancre n'avance pas et
    // l'attente reste marquée, donc le prochain changement
    // rattrape en un seul événement cohérent au lieu de perdre
    // le changement.
    private bool _leveEvenementsDates;
    private bool _selectedEnAttente;
    private bool _displayEnAttente;
    private DateTime? _selectedNotifiee;
    private bool _selectedNotifieeInit;
    private DateTime _displayNotifiee;
    private bool _displayNotifieeInit;
    private const int MaxLeveesDates = 10;

    #endregion

    #region Constructeur

    /// <summary>DatePickerCustom().</summary>
    public DatePickerCustom()
    {
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Mêmes défauts classiques que les autres champs (fond blanc,
        // bordure grise, taille de base). Posés avec SetCurrentValue :
        // un Style ou une valeur en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 160.0);
        SetCurrentValue(MinHeightProperty, 32.0);
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        // Texte noir par défaut : le fond du champ est blanc par défaut,
        // donc le texte doit être sombre, sinon il est invisible dans
        // une fenêtre sombre (Foreground clair hérité sur fond blanc).
        // Posé avec SetValue (valeur locale) : SetCurrentValue perd
        // contre l'héritage, il fallait écrire Foreground="Black" en
        // XAML pour le corriger. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        // Retrait du parent calendrier ouvert : on ferme proprement
        // au déchargement (voir PopupFollowHelper, mode fermeture
        // seule).
        _suiviPopup = new PopupFollowHelper(this, () => _calendarPopup,
            () => { if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false); });
        _suiviPopup.Attacher();

        // DisplayDate par instance (parité Calendar /
        // DatePicker de base, qui posent DateTime.Today
        // dans leur constructeur) : le défaut de métadonnée
        // DateTime.Today est figé au premier chargement de
        // la classe — une instance créée un autre jour
        // ouvrirait sur un mois périmé. SetCurrentValue :
        // un attribut XAML ou un Setter de Style posé
        // ensuite gagne. La garde SuitSelection évite de
        // marquer cette pose comme explicite.
        _displayDateSuitSelection = true;
        try
        {
            SetCurrentValue(DisplayDateProperty, DateTime.Today);
        }
        finally
        {
            _displayDateSuitSelection = false;
        }
        _displayDateExplicite = false;

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Callbacks

    private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c)
        {
            // DisplayDate suit SelectedDate (voir
            // AlignDisplayDateWithSelectedDate). Posé AVANT l'événement
            // : un handler SelectedDateChanged qui pose DisplayDate
            // exprès gagne donc sur le suivi, et il lit un DisplayDate
            // déjà aligné. Le nouveau changement efface la marque « pose
            // explicite » : le suivi reprend.
            c._displayDateExplicite = false;
            c.AlignDisplayDateWithSelectedDate();
            c.SyncText();
            c.RefreshCalendar();
            // Levée via le pilote anti-réentrance : l'événement UIA part
            // avec l'événement routé, dans le pilote, avec le même
            // ancien -> nouveau cohérent (avant, une repose pendant la
            // levée UIA/routed pouvait annoncer les valeurs dans le
            // désordre).
            c.SignalerChangementSelectedDate((DateTime?)e.OldValue);
        }
    }

    private static void OnDisplayDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c)
        {
            // Un changement qui ne vient pas du suivi interne est une
            // pose explicite (app ou navigation aux flèches via la
            // liaison TwoWay du Calendar) : elle gagne à l'ouverture
            // jusqu'au prochain changement de SelectedDate (P3 v53
            // conservé).
            if (!c._displayDateSuitSelection) c._displayDateExplicite = true;
            c.RefreshCalendar();
            // Levée via le pilote anti-réentrance, comme
            // SelectedDateChanged.
            c.SignalerChangementDisplayDate((DateTime)e.OldValue);
        }
    }

    // Signale un changement de SelectedDate au pilote
    // anti-réentrance : l'ancre (dernière valeur notifiée) est
    // amorcée avec l'ancien du premier callback venu ; ensuite
    // seuls les événements levés la font avancer, jamais les
    // callbacks imbriqués.
    private void SignalerChangementSelectedDate(DateTime? ancienne)
    {
        if (!_selectedNotifieeInit)
        {
            _selectedNotifiee = ancienne;
            _selectedNotifieeInit = true;
        }
        _selectedEnAttente = true;
        LeverEvenementsDatesEnAttente();
    }

    // Même signalement pour DisplayDate.
    private void SignalerChangementDisplayDate(DateTime ancienne)
    {
        if (!_displayNotifieeInit)
        {
            _displayNotifiee = ancienne;
            _displayNotifieeInit = true;
        }
        _displayEnAttente = true;
        LeverEvenementsDatesEnAttente();
    }

    // Pilote des levées SelectedDateChanged /
    // DisplayDateChanged. Règle de drain : DisplayDate d'abord
    // (l'alignement du mois précède l'annonce du choix, comme
    // hors réentrance), puis SelectedDate, en boucle tant qu'une
    // repose pendant une levée a laissé une attente dont la
    // valeur effective diffère de l'ancre. Chaque levée annonce
    // ancre -> valeur effective au moment de la levée : la
    // dernière repose gagne, aucune valeur intermédiaire reposée
    // pendant la même levée n'est annoncée, et une repose
    // revenue à l'ancre ne lève rien. L'événement UIA de valeur
    // part juste avant l'événement routé, avec le même couple
    // ancien -> nouveau. Scope SilentUpdate : aucun événement
    // routé (contrat inchangé), l'UIA part une fois si la valeur
    // a changé, et les ancres sont resynchronisées pour que le
    // prochain changement non silencieux annonce depuis la
    // valeur silencieuse.
    private void LeverEvenementsDatesEnAttente()
    {
        // Pilote déjà sur la pile (callback imbriqué pendant
        // une levée) : il drainera l'attente en revenant.
        if (_leveEvenementsDates) return;
        int levees = 0;
        while (true)
        {
            if (SilentUpdate.IsSilent)
            {
                if (_selectedNotifieeInit && _selectedNotifiee != SelectedDate)
                    LeverChangementValeurUIA(FormaterDateUIA(_selectedNotifiee), FormaterDateUIA(SelectedDate));
                _selectedNotifiee = SelectedDate;
                _selectedNotifieeInit = true;
                _displayNotifiee = DisplayDate;
                _displayNotifieeInit = true;
                _selectedEnAttente = false;
                _displayEnAttente = false;
                return;
            }
            bool displayDue = _displayEnAttente && _displayNotifieeInit
                && _displayNotifiee != DisplayDate;
            bool selectedDue = _selectedEnAttente && _selectedNotifieeInit
                && _selectedNotifiee != SelectedDate;
            if (!displayDue && !selectedDue)
            {
                _displayEnAttente = false;
                _selectedEnAttente = false;
                return;
            }
            if (levees >= MaxLeveesDates)
            {
                // Borne de sécurité : un handler qui repose une autre date à
                // chaque événement ne boucle plus sans fin. Les dernières
                // valeurs sont gardées (champ et calendrier déjà
                // synchronisés par les callbacks) sans événement
                // supplémentaire ; les ancres resynchronisées font annoncer
                // le prochain changement depuis la valeur gardée.
                _selectedNotifiee = SelectedDate;
                _displayNotifiee = DisplayDate;
                _selectedEnAttente = false;
                _displayEnAttente = false;
                return;
            }
            levees++;
            if (displayDue)
            {
                _displayEnAttente = false;
                DateTime ancien = _displayNotifiee;
                DateTime nouveau = DisplayDate;
                _leveEvenementsDates = true;
                try
                {
                    RaiseEvent(new RoutedPropertyChangedEventArgs<DateTime>(
                        ancien, nouveau, DisplayDateChangedEvent));
                }
                catch
                {
                    // Handler en exception : l'ancre n'avance
                    // pas et l'attente reste marquée, le
                    // prochain changement rattrape en un seul
                    // événement cohérent (ancien = dernière
                    // valeur notifiée).
                    _displayEnAttente = true;
                    throw;
                }
                finally
                {
                    _leveEvenementsDates = false;
                }
                _displayNotifiee = nouveau;
            }
            else
            {
                _selectedEnAttente = false;
                DateTime? ancien = _selectedNotifiee;
                DateTime? nouveau = SelectedDate;
                LeverChangementValeurUIA(FormaterDateUIA(ancien), FormaterDateUIA(nouveau));
                _leveEvenementsDates = true;
                try
                {
                    RaiseEvent(new RoutedPropertyChangedEventArgs<DateTime?>(
                        ancien, nouveau, SelectedDateChangedEvent));
                }
                catch
                {
                    _selectedEnAttente = true;
                    throw;
                }
                finally
                {
                    _leveEvenementsDates = false;
                }
                _selectedNotifiee = nouveau;
            }
        }
    }

    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Animations v0.2.0 : signature d'état (muette éteinte).
        Animations.SurOuvertureInterne(d as FrameworkElement, e.NewValue is true);
        if (d is DatePickerCustom c)
        {
            // À l'ouverture (bouton ou IsDropDownOpen posé en code),
            // garantir que le mois de SelectedDate est affiché — sauf
            // pose explicite de DisplayDate plus récente, qui gagne
            // (P3). Posé avant l'événement : un handler CalendarOpened
            // lit l'état final.
            if ((bool)e.NewValue)
            {
                // Commit avant ouverture (parité DatePicker
                // de base, TogglePopUp -> SetSelectedDate) :
                // une frappe non validée devient la date
                // choisie avant la photo d'ouverture, sinon
                // Échap restaurerait par-dessus le commit
                // déclenché par la perte de focus.
                c.CommitText();
                c._dateOuverture = c.SelectedDate;
                if (!c._displayDateExplicite) c.AlignDisplayDateWithSelectedDate();
                c.RefreshCalendar();
                // Resynchronisation popup (HORM-09 round 5) :
                // revérifier après la pompe que la Popup est
                // réellement ouverte et connectée.
                c.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,
                    new Action(c.ResynchroniserPopup));
                // Échap racine armé dès l'ouverture : voir ArmerEchapRacine.
                c.ArmerEchapRacine();
            }
            // Fermeture : si le focus clavier est dans le calendrier
            // (Popup_Opened l'y met), il faut le rendre au champ quand
            // la Popup se ferme — sinon l'élément focalisé quitte
            // l'arbre et le focus retombe sur la fenêtre ou un voisin.
            if (!(bool)e.NewValue)
                // Focus orphelin (PERSO-09 round 5, même
                // garde que ComboBoxCustom) : focus null à
                // la fermeture -> rendre quand même.
                c._rendreFocusALaFermeture = c._calendar?.IsKeyboardFocusWithin == true
                    || Keyboard.FocusedElement == null;
                // Restaurer le focus AVANT que le binding
                // ferme la Popup (parité native, renfort
                // round 5) : après destruction du HWND, le
                // focus orphelin rend Focus() fragile.
                // Popup_Closed garde le filet via le drapeau.
                if (c._rendreFocusALaFermeture && c.IsEnabled)
                {
                    if (c._dateTextBox != null) c._dateTextBox.Focus();
                    else c.Focus();
                }
            if (!(bool)e.NewValue) c.DesarmerEchapRacine();
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedEventArgs(
                    (bool)e.NewValue ? CalendarOpenedEvent : CalendarClosedEvent, c));
            }
            c.LeverChangementExpansionUIA((bool)e.OldValue, (bool)e.NewValue);
            c.InvaliderPeerUIA();
        }
    }

    // Plafond de longueur du format : au-delà de 256 caractères,
    // le format par défaut gagne (coercition : la valeur
    // effective change, un Binding n'est pas détruit). Les
    // formats légitimes sont très loin sous la borne ; null/vide
    // gardent leur sémantique (repli au site d'usage).
    private static object CoerceDateFormat(DependencyObject d, object baseValue)
    {
        string? borne = BornesSecurite.FormatBorne(baseValue as string, "dd/MM/yyyy");
        return borne ?? baseValue;
    }

    private static void OnDateFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c)
        {
            c.SyncText();
        }
    }

    private static void OnWatermarkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c)
        {
            c.RefreshWatermark();
        }
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c)
        {
            c.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c)
        {
            c.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(c, e.OldValue as string, e.NewValue as string);
        }
    }

    #endregion

    #region Synchronisation

    /// <summary>
    /// Écrit la date dans le champ, au format DateFormat ("18/11/2026").
    /// Le texte est posé en code, pas bindé : c'est ce qui permet de le
    /// réécrire proprement quand la frappe est invalide (retour à la
    /// date actuelle) ou quand le format change.
    /// Un format invalide ne plante pas : on retombe sur "dd/MM/yyyy"
    /// (v57, C4 — même garde que TimePickerCustom, RA5.8 ; un
    /// DateFormat="x" en XAML ne doit pas empêcher la fenêtre de
    /// démarrer, leçon v52).
    /// </summary>
    private void SyncText()
    {
        if (_dateTextBox == null) return;
        string format = string.IsNullOrEmpty(DateFormat) ? "dd/MM/yyyy" : DateFormat;
        _synchronisationTexte = true;
        try
        {
            if (!SelectedDate.HasValue)
            {
                _dateTextBox.Text = string.Empty;
            }
            else
            {
                try
                {
                    _dateTextBox.Text = SelectedDate.Value.ToString(format, CultureInfo.InvariantCulture);
                }
                catch (FormatException)
                {
                    _dateTextBox.Text = SelectedDate.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                }
            }
        }
        finally
        {
            _synchronisationTexte = false;
        }
        _dernierTexteSynchronise = _dateTextBox.Text;
        _texteModifie = false;
        RefreshWatermark();
    }

    /// <summary>
    /// Recale le calendrier sur les propriétés : la date choisie et le
    /// mois affiché. Les gardes évitent de reposer une valeur identique
    /// (reposer SelectedDate relancerait SelectedDatesChanged).
    /// </summary>
    private void RefreshCalendar()
    {
        if (_calendar == null) return;
        // Garde anti-exception du Calendar de base :
        // Calendar.OnSelectedDateChanged lève
        // ArgumentOutOfRangeException si la date est bloquée
        // (BlackoutDates) et InvalidOperationException si
        // SelectionMode vaut None (sources WPF, Calendar.cs). Un
        // template consommateur peut poser ces réglages sur
        // PART_Calendar : on ne pousse alors pas la sélection (le
        // Calendar garde la sienne) au lieu de laisser l'exception
        // traverser notre callback — l'événement SelectedDateChanged
        // part quand même, l'affichage du champ est déjà
        // synchronisé.
        bool selectionPoussable = !SelectedDate.HasValue
            || (_calendar.SelectionMode != Controls.CalendarSelectionMode.None
                && !_calendar.BlackoutDates.Contains(SelectedDate.Value));
        // SetCurrentValue : recaler le Calendar ne doit pas détruire
        // ses liaisons TwoWay vers SelectedDate/DisplayDate.
        if (selectionPoussable && _calendar.SelectedDate != SelectedDate) _calendar.SetCurrentValue(Controls.Calendar.SelectedDateProperty, SelectedDate);
        if (_calendar.DisplayDate != DisplayDate) _calendar.SetCurrentValue(Controls.Calendar.DisplayDateProperty, DisplayDate);
    }

    /// <summary>
    /// Fait suivre DisplayDate sur SelectedDate (v56, comme le
    /// DatePicker de WPF) : si SelectedDate a une valeur et que le
    /// mois affiché diffère de son mois, DisplayDate devient
    /// SelectedDate. Même mois = rien ne bouge (le jour de
    /// DisplayDate ne change pas l'affichage). SelectedDate null =
    /// rien ne bouge. SetCurrentValue : un Binding sur DisplayDate
    /// survit au suivi (RA2.5). Appelée par OnSelectedDateChanged
    /// (tout changement de SelectedDate : clic, saisie, code,
    /// Binding) et à l'ouverture du calendrier.
    /// </summary>
    private void AlignDisplayDateWithSelectedDate()
    {
        if (!SelectedDate.HasValue) return;
        DateTime choisie = SelectedDate.Value;
        if (DisplayDate.Year == choisie.Year && DisplayDate.Month == choisie.Month) return;
        _displayDateSuitSelection = true;
        try
        {
            SetCurrentValue(DisplayDateProperty, choisie);
        }
        finally
        {
            _displayDateSuitSelection = false;
        }
    }

    /// <summary>
    /// Le watermark (texte d'aide) s'affiche seulement quand le champ
    /// est vide et qu'un texte d'aide est défini.
    /// </summary>
    private void RefreshWatermark()
    {
        if (_watermark == null || _dateTextBox == null) return;
        _watermark.Visibility = string.IsNullOrEmpty(_dateTextBox.Text) && !string.IsNullOrEmpty(Watermark)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>
    /// Lit une date tapée : d'abord le format exact (DateFormat), puis
    /// une analyse libre en secours (ex. : "18 novembre 2026").
    /// Le format exact utilise InvariantCulture : avec la culture
    /// fr-CA, le "/" du format serait remplacé par "-" (le séparateur
    /// de la culture) et "18/11/2026" ne serait plus reconnu.
    /// Un DateFormat invalide ne plante pas : TryParseExact lève
    /// FormatException sur un format mal formé, on passe alors
    /// directement à l'analyse libre (v57, C4 — même garde que
    /// TimePickerCustom.TryParseTime, RA5.8).
    /// </summary>
    private bool TryParseDate(string text, out DateTime date)
    {
        // Plafond de saisie analysée (v59, Lot 5A) : au-delà de
        // 256 caractères, refus sans analyse (le commit traite
        // la frappe comme invalide et réaffiche la date
        // actuelle). Le plafond de frappe du champ (64) borne
        // déjà la saisie et le collage ; cette garde ferme le
        // chemin d'un texte géant posé en code, qui lançait
        // une analyse libre coûteuse. Toute date légitime est
        // très loin sous la borne.
        if (text == null || text.Length > 256)
        {
            date = default;
            return false;
        }
        // Chiffres natifs (équipe 3, 2026-12-06) : une date
        // tapée en chiffres arabo-indiens (ar-EG) ou persans
        // (fa-IR) était rejetée par tous les parseurs .NET.
        text = BornesSecurite.NormaliserChiffresNatifs(text, CultureAnalyse());
        string format = string.IsNullOrEmpty(DateFormat) ? "dd/MM/yyyy" : DateFormat;
        try
        {
            if (DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return true;
            }
        }
        catch (FormatException)
        {
            // Format invalide : on essaie l'analyse libre, sans planter.
        }
        return DateTime.TryParse(text, FormatAnalyse(), DateTimeStyles.None, out date);
    }

    // Culture de l'analyse libre (parité DatePicker de
    // base, DateTimeHelper.GetCulture) : la Language
    // héritée quand elle est posée (xml:lang de la
    // fenêtre), sinon la culture du thread. Le format
    // exact, lui, reste invariant (le "/" de DateFormat
    // ne doit pas devenir le séparateur de la culture).
    private CultureInfo CultureAnalyse()
    {
        if (DependencyPropertyHelper.GetValueSource(this, LanguageProperty).BaseValueSource
            == BaseValueSource.Default)
            return CultureInfo.CurrentCulture;
        try
        {
            return Language.GetSpecificCulture();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return CultureInfo.CurrentCulture;
        }
    }

    // Format d'analyse libre : calendrier grégorien forcé
    // (parité DateTimeHelper.GetDateFormat) — une culture
    // à calendrier non grégorien (th-TH bouddhiste, ar-SA
    // hégirien) analyse quand même les années comme le
    // calendrier les affiche, avec ses noms de mois.
    private IFormatProvider FormatAnalyse()
    {
        CultureInfo culture = CultureAnalyse();
        if (culture.Calendar is GregorianCalendar) return culture;
        CultureInfo clone = (CultureInfo)culture.Clone();
        GregorianCalendar? gregorien = null;
        foreach (System.Globalization.Calendar calendrier in culture.OptionalCalendars)
        {
            if (calendrier is GregorianCalendar g)
            {
                gregorien = g;
                if (g.CalendarType == GregorianCalendarTypes.Localized) break;
            }
        }
        clone.DateTimeFormat.Calendar = gregorien ?? new GregorianCalendar();
        return clone.DateTimeFormat;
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

    #region Badge (pastille en surimpression)

    // Pastille badge, créée une seule fois (voir AttachBadge) et
    // ajoutée à la grille racine du template, au-dessus du reste
    // (en Z). Null tant que le template n'est pas appliqué
    // (RA6.4). Le rendu est factorisé dans BadgeHelper
    // (Common.cs) : ici, on ne fait que l'attacher et la
    // rafraîchir.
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

    #region Validation (nouveau v61)

    private static void OnValidationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom control) control.RefreshValidation();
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
    // Texte, fond et coin pilotés par les DPs BadgeText /
    // BadgeBackground / BadgeForeground / BadgePosition. null =
    // pas de pastille (BadgeText null). Protégée (RA6.1) : les
    // callbacks des DPs peuvent arriver avant OnApplyTemplate.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template et événements

    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        // La réserve du message suit la police du champ.
        if (e.Property == FontSizeProperty || e.Property == FontFamilyProperty
            || e.Property == FontStyleProperty || e.Property == FontWeightProperty
            || e.Property == FontStretchProperty)
            RefreshValidation();
        if (e.Property == LanguageProperty) NommerBoutonCalendrierUIA();
        // Se désactiver calendrier ouvert le referme
        // (re-coercition, parité DatePicker de base).
        if (e.Property == IsEnabledProperty) CoerceValue(IsDropDownOpenProperty);
        // Ancêtre Collapsed : fermer (voir ColorPickerCustom).
        if (e.Property == IsVisibleProperty && !(bool)e.NewValue && IsDropDownOpen)
            SetCurrentValue(IsDropDownOpenProperty, false);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new DatePickerCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour
    // les clients d'accessibilité, seulement si un client
    // écoute. FromElement : ne pas créer le peer pour un
    // contrôle qu'aucun client n'a encore visité.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        UiaHelper.LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(this), 
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA) : lève le changement d'état
    // ouvert/fermé pour les clients d'accessibilité.
    private void LeverChangementExpansionUIA(bool etaitOuvert, bool estOuvert)
    {
        UiaHelper.LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(this), 
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            etaitOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            estOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    // Accessibilité (UIA, audit 2026-12-05) : les enfants du
    // peer changent à l'ouverture/fermeture et à la
    // (ré)application du template — invalider le peer.
    private void InvaliderPeerUIA()
        => FrameworkElementAutomationPeer.FromElement(this)?.InvalidatePeer();

    // Accessibilité (UIA) : parties exposées comme enfants
    // du peer (champ, bouton calendrier, calendrier ouvert).
    internal UIElement? PartieChampUIA => _dateTextBox;
    internal UIElement? PartieBoutonUIA => _calendarButton;
    internal UIElement? PartieCalendrierUIA => _calendar;

    // Nom UIA du bouton calendrier : bouton icône sans contenu
    // texte — sans Name, le lecteur d'écran annonce « bouton »
    // sans dire ce qu'il ouvre. Nom localisé, posé seulement
    // s'il est vide ou une de nos variantes (changement de
    // Language).
    private void NommerBoutonCalendrierUIA()
    {
        if (_calendarButton == null) return;
        string actuel = AutomationProperties.GetName(_calendarButton);
        bool connu = false;
        foreach (string table in new[] { "fr", "en", "de", "es" })
            if (StringTable.Resolve(table, "DatePicker_CalendarButton", "Calendar") == actuel) connu = true;
        if (!string.IsNullOrEmpty(actuel) && !connu) return;
        AutomationProperties.SetName(_calendarButton,
            StringTable.Get("DatePicker_CalendarButton", "Calendar", null, Language.IetfLanguageTag));
    }

    // Accessibilité (UIA) : date formatée comme le champ
    // (DateFormat, culture invariante, repli dd/MM/yyyy si le
    // format est invalide) ; vide sans date.
    internal string TexteValeurUIA() => FormaterDateUIA(SelectedDate);

    // Accessibilité (UIA) : même analyse que la frappe (TryParseDate).
    internal bool EssayerAnalyserDateUIA(string texte, out DateTime date) => TryParseDate(texte, out date);

    private string FormaterDateUIA(DateTime? date)
    {
        if (!date.HasValue) return string.Empty;
        string format = string.IsNullOrEmpty(DateFormat) ? "dd/MM/yyyy" : DateFormat;
        try
        {
            return date.Value.ToString(format, CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            return date.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_calendarButton != null) _calendarButton.Click -= OnButtonClick;
        if (_calendar != null)
        {
            _calendar.SelectedDatesChanged -= OnCalendarSelected;
            _calendar.KeyDown -= OnCalendarKeyDown;
            _calendar.PreviewKeyDown -= OnCalendarPreviewKeyDown;
            _calendar.RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnDayButtonClick));
        }
        if (_calendarPopup != null)
        {
            _calendarPopup.Opened -= Popup_Opened;
            _calendarPopup.Closed -= Popup_Closed;
        }
        if (_dropBorder != null) _dropBorder.SizeChanged -= DropBorder_SizeChanged;
        if (_dateTextBox != null)
        {
            _dateTextBox.LostFocus -= OnTextBoxLostFocus;
            _dateTextBox.KeyDown -= OnTextBoxKeyDown;
            _dateTextBox.TextChanged -= OnTextBoxTextChanged;
            CollageTextePlain.Retirer(_dateTextBox);
        }

        // Parties du template XAML : contrat PART_ déclaré par les
        // [TemplatePart] de la classe.
        _dateTextBox = GetTemplateChild("PART_DateTextBox") as Controls.TextBox;
        UiaHelper.TransmettreNomUia(_dateTextBox);
        _calendarButton = GetTemplateChild("PART_CalendarButton") as Controls.Button;
        _calendarPopup = GetTemplateChild("PART_CalendarPopup") as Popup;
        _calendar = GetTemplateChild("PART_Calendar") as Controls.Calendar;
        _watermark = GetTemplateChild("PART_Watermark") as Controls.TextBlock;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        RefreshValidation();
        _dropBorder = GetTemplateChild("PART_DropBorder") as Border;
        Grid? fieldGrid = GetTemplateChild("PART_FieldGrid") as Grid;

        if (_calendarButton != null) _calendarButton.Click += OnButtonClick;
        NommerBoutonCalendrierUIA();
        if (_calendar != null)
        {
            _calendar.SelectedDatesChanged += OnCalendarSelected;
            _calendar.KeyDown += OnCalendarKeyDown;
            _calendar.PreviewKeyDown += OnCalendarPreviewKeyDown;
            // handledEventsToo : le Click d'un jour doit
            // fermer même si un handler consommateur l'a
            // marqué traité plus bas dans la route.
            _calendar.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnDayButtonClick), true);
        }
        if (_calendarPopup != null)
        {
            _calendarPopup.Opened += Popup_Opened;
            _calendarPopup.Closed += Popup_Closed;
        }
        if (_dateTextBox != null)
        {
            _dateTextBox.LostFocus += OnTextBoxLostFocus;
            _dateTextBox.KeyDown += OnTextBoxKeyDown;
            _dateTextBox.TextChanged += OnTextBoxTextChanged;
            // Dépôt hostile : sonde PreviewDrop partagée
            // (CollageTextePlain).
            CollageTextePlain.ProtegerDepot(_dateTextBox);
        }
        if (_calendarPopup != null) _calendarPopup.PlacementTarget = this;
        if (_dropBorder != null) _dropBorder.SizeChanged += DropBorder_SizeChanged;

        SyncText();
        RefreshDropBorderClip();
        RefreshCalendar();
        RefreshNeon();
        AttachBadge(fieldGrid);
        RefreshBadge();
        InvaliderPeerUIA();
    }

    private void DropBorder_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshDropBorderClip();
    }

    // Clip arrondi du cadre du calendrier (v58, item 2 : « le
    // carré de la v52 est toujours là »). Cause racine : le
    // Calendar peint son fond (CalendarBackground) en rectangle
    // plein, coins vifs, PAR-DESSUS le cadre arrondi — un Border
    // WPF ne rogne pas ses enfants à son CornerRadius. Dès que
    // CalendarBackground n'est pas transparent, les coins carrés
    // du Calendar dépassaient donc la courbe du cadre. Le clip
    // ci-dessous rogne tout le contenu du cadre (fond du
    // Calendar compris) au rectangle arrondi du CornerRadius,
    // coin par coin. Recalculé à chaque SizeChanged et à chaque
    // changement de CornerRadius ; taille nulle = pas de clip
    // (le prochain SizeChanged le posera).
    private void RefreshDropBorderClip()
    {
        if (_dropBorder == null) return;
        double largeur = _dropBorder.ActualWidth;
        double hauteur = _dropBorder.ActualHeight;
        if (largeur <= 0 || hauteur <= 0)
        {
            _dropBorder.Clip = null;
            _clipPose = false;
            return;
        }
        if (_clipPose && _clipLargeur == largeur && _clipHauteur == hauteur && _clipRayon == CornerRadius)
            return;

        CornerRadius rayon = CornerRadius;
        double max = Math.Min(largeur, hauteur) / 2;
        double tl = Compat.Borner(rayon.TopLeft, 0, max);
        double tr = Compat.Borner(rayon.TopRight, 0, max);
        double br = Compat.Borner(rayon.BottomRight, 0, max);
        double bl = Compat.Borner(rayon.BottomLeft, 0, max);

        StreamGeometry geometrie = new();
        using (StreamGeometryContext ctx = geometrie.Open())
        {
            ctx.BeginFigure(new Point(tl, 0), true, true);
            ctx.LineTo(new Point(largeur - tr, 0), true, false);
            if (tr > 0) ctx.ArcTo(new Point(largeur, tr), new Size(tr, tr), 0, false, SweepDirection.Clockwise, true, false);
            else ctx.LineTo(new Point(largeur, 0), true, false);
            ctx.LineTo(new Point(largeur, hauteur - br), true, false);
            if (br > 0) ctx.ArcTo(new Point(largeur - br, hauteur), new Size(br, br), 0, false, SweepDirection.Clockwise, true, false);
            else ctx.LineTo(new Point(largeur, hauteur), true, false);
            ctx.LineTo(new Point(bl, hauteur), true, false);
            if (bl > 0) ctx.ArcTo(new Point(0, hauteur - bl), new Size(bl, bl), 0, false, SweepDirection.Clockwise, true, false);
            else ctx.LineTo(new Point(0, hauteur), true, false);
            ctx.LineTo(new Point(0, tl), true, false);
            if (tl > 0) ctx.ArcTo(new Point(tl, 0), new Size(tl, tl), 0, false, SweepDirection.Clockwise, true, false);
            else ctx.LineTo(new Point(0, 0), true, false);
        }
        geometrie.Freeze();
        _dropBorder.Clip = geometrie;
        _clipPose = true;
        _clipLargeur = largeur;
        _clipHauteur = hauteur;
        _clipRayon = rayon;
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);

        if (IsDropDownOpen && _calendar != null)
        {
            // Le mois affiché à l'ouverture est réglé par
            // OnIsDropDownOpenChanged : le mois de SelectedDate est
            // garanti, sauf pose explicite de DisplayDate plus récente
            // (P3 v53 : avant, l'ouverture forçait SelectedDate et la
            // valeur posée par l'utilisateur était perdue). Ici, on ne
            // fait que donner le focus au calendrier. Le focus va au
            // calendrier : les flèches naviguent dedans tout de suite
            // (comme la liste du ComboBox à l'ouverture).
            _calendar.Focus();
        }
    }

    // Date choisie à la souris dans le calendrier : on la prend, on
    // ferme, et le focus revient dans le champ.
    // Focus des popups (round 2, PERSO-09 ; patron ComboBox) :
    // à l'ouverture, le focus clavier entre dans le calendrier
    // (flèches et Échap y travaillent tout de suite) ; à la
    // fermeture, il revient au champ de date si c'est le
    // calendrier qui le détenait.
    private void Popup_Opened(object? sender, EventArgs e)
    {
        if (_resyncPopupEnCours) return;
        // Capture SubTree (patron capture, HORM-02) :
        // posée à l'ouverture réelle de la Popup, vol
        // compris (parité ComboBoxCustom) — le frère qui
        // perd la capture passe en exemption et le
        // réarmement la lui rend à notre fermeture.
        if (IsDropDownOpen)
            Mouse.Capture(this, CaptureMode.SubTree);
        // Échap racine : réessayer l'armement à
        // l'ouverture réelle (fenêtre hôte absente au
        // callback DP d'une liste ouverte en XAML).
        ArmerEchapRacine();
        RecrocheterContenuPopup();
        _suiviPopup.DemarrerSuivi();
        // Focus différé façon native : synchrone, il échouait quand
        // la fenêtre n'était pas au premier plan.
        UiaHelper.FocaliserPopupDiffere(
            Dispatcher, () => _calendar, () => IsDropDownOpen && _calendarPopup?.IsOpen == true);
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        if (_resyncPopupEnCours) return;
        DesarmerExemptionCapture();
        RelacherCaptureNotre();
        _suiviPopup.ArreterSuivi();
        // Revérification : le focus peut s'orpheliner
        // pendant la fermeture même (HWND détruit).
        if (_rendreFocusALaFermeture || Keyboard.FocusedElement == null)
        {
            _rendreFocusALaFermeture = false;
            if (_dateTextBox != null) _dateTextBox.Focus();
            else Focus();
        }
    }

    // Capture perdue ou déplacée pendant l'ouverture
    // (patron ComboBoxCustom, RA5.8) : discrimination sur
    // l'état courant — capture null + souris sur fenêtre
    // active = recapture ; capture dans notre sous-arbre
    // (clic tenu dans le calendrier) = on reste ouvert ;
    // capture prise par un Popup frère ouvert (toute
    // fenêtre, HORM-02) = exemption + réarmement ;
    // sinon fermeture.

    // Échap à la racine de la fenêtre hôte (itération
    // popup #3, déviation bornée du push 78, même
    // patron que ComboBoxCustom) : liste ouverte par
    // exemption frère, frère fermé, focus revenu à
    // son champ — l'Échap part du champ frère et
    // n'atteint aucun de nos gestionnaires. Le signal
    // racine ferme notre liste sans marquer
    // l'événement traité : le frère focalisé traite
    // aussi son Échap (annulation préservée). Focus
    // chez nous = nos propres gestionnaires gardent
    // la main ; focus dans un Popup frère = la route
    // part de son PopupRoot, son Échap ferme le
    // frère et le réarmement tranche ensuite.
    private UIElement? _racineEchap;
    private KeyEventHandler? _surEchapRacine;

    private bool FocusChezNousEchap()
        => IsKeyboardFocusWithin
            || (_calendarPopup?.Child is UIElement contenuEchap && contenuEchap.IsKeyboardFocusWithin);

    private void ArmerEchapRacine()
    {
        if (_surEchapRacine != null) return;
        _racineEchap = FenetreHote(this) as UIElement
            ?? PresentationSource.FromVisual(this)?.RootVisual as UIElement;
        if (_racineEchap == null) return;
        _surEchapRacine = (_, e) =>
        {
            if (!IsDropDownOpen) return;
            Key touche = e.Key == Key.System ? e.SystemKey : e.Key;
            if (touche != Key.Escape) return;
            if (FocusChezNousEchap()) return;
            SetCurrentValue(IsDropDownOpenProperty, false);
        };
        _racineEchap.AddHandler(Keyboard.PreviewKeyDownEvent, _surEchapRacine, true);
    }

    private void DesarmerEchapRacine()
    {
        if (_racineEchap != null && _surEchapRacine != null)
            _racineEchap.RemoveHandler(Keyboard.PreviewKeyDownEvent, _surEchapRacine);
        _racineEchap = null;
        _surEchapRacine = null;
    }
    // Piège journal-seulement : dernière branche de
    // TraiterCapturePerdue, relue par réflexion si un réarmement
    // retombe.
    internal static string DiagCapture = "aucune";

    private void DiagCaptureBranche(string branche)
    {
        DiagCapture =
            $"DatePickerCustom : {branche} ; capture={Mouse.Captured?.GetType().Name ?? "null"}"
            + $", focus={Keyboard.FocusedElement?.GetType().Name ?? "null"}"
            + $", exemptee={_captureExemptee}";
        System.Diagnostics.Trace.WriteLine("[POPUP83] " + DiagCapture);
    }

    private void TraiterCapturePerdue()
    {
        if (!IsDropDownOpen)
        {
            DiagCaptureBranche("ferme: desarmement");
            DesarmerExemptionCapture();
            return;
        }
        IInputElement? capture = Mouse.Captured;
        if (capture == null)
        {
            // Capture tombée à null pendant que le focus
            // clavier vit dans un Popup frère (HORM-02) :
            // le focus différé du frère active sa fenêtre,
            // la nôtre se désactive et la capture Win32
            // tombe — fermer ici punissait l'ouverture
            // simultanée entre fenêtres. Exemption +
            // réarmement : le frère fermé, la réévaluation
            // recapture ou ferme sur l'état courant. Un
            // focus en contenu principal (modale, Alt+Tab)
            // ne passe pas ce test et ferme comme avant.
            if (Keyboard.FocusedElement is DependencyObject focusFrere
                && !(_calendarPopup?.Child is UIElement contenuPropre && contenuPropre.IsKeyboardFocusWithin)
                && PopupFocusHelper.FocusDansPopupFrere(focusFrere, this))
            {
                DiagCaptureBranche("capture null: exemption focus frere");
                ArmerExemptionCapture(focusFrere);
            }
            else if (Mouse.PrimaryDevice.DirectlyOver != null
                && PresentationSource.FromVisual(this) != null
                && Window.GetWindow(this)?.IsActive != false)
            {
                DiagCaptureBranche("capture null: recapture");
                DesarmerExemptionCapture();
                // Échec de recapture : rester ouvert sans capture laisserait
                // le clic extérieur inopérant indéfiniment — fermeture,
                // comme le natif sans capture.
                if (!Mouse.Capture(this, CaptureMode.SubTree))
                    SetCurrentValue(IsDropDownOpenProperty, false);
            }
            else
            {
                DiagCaptureBranche("capture null: fermeture");
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
        }
        else if (EstDescendantCapture(capture as DependencyObject))
        {
            DiagCaptureBranche("capture chez nous: desarmement");
            DesarmerExemptionCapture();
        }
        else if (CaptureFrerePopup(capture as DependencyObject))
        {
            DiagCaptureBranche("capture frere: exemption");
            ArmerExemptionCapture(capture as DependencyObject);
        }
        else
        {
            DiagCaptureBranche("capture exterieure: fermeture");
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    /// <inheritdoc/>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        TraiterCapturePerdue();
    }

    // Capture relâchée ou volée dans le contenu du Popup
    // (relâche après clic tenu dans le calendrier, vol
    // par un frère) : même discrimination, branchée sur
    // le contenu (le LostMouseCapture y bulle sans
    // atteindre le contrôle).
    private void PopupChild_LostMouseCapture(object sender, MouseEventArgs e)
        => TraiterCapturePerdue();

    // Focus revenu dans notre propre contenu pendant une
    // exemption capture : la restauration de focus scope à la
    // fermeture du frère peut atterrir dans notre Popup — ce
    // GotKeyboardFocus bulle à notre PopupRoot, pas à la fenêtre
    // hôte ; il relance la discrimination (recapture sur l'état
    // courant).
    private void PopupChild_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_captureExemptee) TraiterCapturePerdue();
    }

    private void RecrocheterContenuPopup()
    {
        UIElement? enfant = _calendarPopup?.Child as UIElement;
        if (ReferenceEquals(enfant, _contenuPopupCrochet)) return;
        _contenuPopupCrochet?.RemoveHandler(Mouse.LostMouseCaptureEvent,
            new MouseEventHandler(PopupChild_LostMouseCapture));
        _contenuPopupCrochet?.RemoveHandler(Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(PopupChild_GotKeyboardFocus));
        _contenuPopupCrochet = enfant;
        enfant?.AddHandler(Mouse.LostMouseCaptureEvent,
            new MouseEventHandler(PopupChild_LostMouseCapture), true);
        enfant?.AddHandler(Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(PopupChild_GotKeyboardFocus), true);
    }

    // Capture restaurée par la pile WPF sur un contrôle
    // déjà fermé : relâcher tout de suite.
    /// <inheritdoc/>
    protected override void OnGotMouseCapture(MouseEventArgs e)
    {
        base.OnGotMouseCapture(e);
        if (!IsDropDownOpen && ALaCapture()) Mouse.Capture(null);
    }

    private void RelacherCaptureNotre()
    {
        IInputElement? capture = Mouse.Captured;
        if (capture != null && EstDescendantCapture(capture as DependencyObject))
            Mouse.Capture(null);
    }

    private void ArmerExemptionCapture(DependencyObject? capture)
    {
        MettreAJourPopupFrereSurveille(capture);
        if (_captureExemptee) return;
        _captureExemptee = true;
        _racineCapture = FenetreHote(this) as UIElement
            ?? PresentationSource.FromVisual(this)?.RootVisual as UIElement;
        _surCaptureChangee = (_, _) => TraiterCapturePerdue();
        // Signal focus de réarmement : la fermeture du frère se
        // termine par une retombée de focus (champ du frère, fenêtre
        // principale, null) qui n'est ni un événement de capture ni
        // le Closed déjà consommé — sans ce signal, la réévaluation
        // unique se consommait avant la retombée et la capture
        // restait à null, popup ouverte. Chaque transition de focus
        // du contenu principal relance la discrimination sur l'état
        // courant.
        _surFocusCapture = (_, _) => TraiterCapturePerdue();
        if (_racineCapture != null)
        {
            _racineCapture.AddHandler(Mouse.LostMouseCaptureEvent, _surCaptureChangee, true);
            _racineCapture.AddHandler(Mouse.GotMouseCaptureEvent, _surCaptureChangee, true);
            _racineCapture.AddHandler(Keyboard.GotKeyboardFocusEvent, _surFocusCapture, true);
            _racineCapture.AddHandler(Keyboard.LostKeyboardFocusEvent, _surFocusCapture, true);
        }
    }

    private void DesarmerExemptionCapture()
    {
        if (!_captureExemptee) return;
        _captureExemptee = false;
        if (_racineCapture != null && _surCaptureChangee != null)
        {
            _racineCapture.RemoveHandler(Mouse.LostMouseCaptureEvent, _surCaptureChangee);
            _racineCapture.RemoveHandler(Mouse.GotMouseCaptureEvent, _surCaptureChangee);
        }
        if (_racineCapture != null && _surFocusCapture != null)
        {
            _racineCapture.RemoveHandler(Keyboard.GotKeyboardFocusEvent, _surFocusCapture);
            _racineCapture.RemoveHandler(Keyboard.LostKeyboardFocusEvent, _surFocusCapture);
        }
        _racineCapture = null;
        _surCaptureChangee = null;
        _surFocusCapture = null;
        if (_popupFrereSurveille != null && _surFermetureFrere != null)
            _popupFrereSurveille.Closed -= _surFermetureFrere;
        _popupFrereSurveille = null;
        _surFermetureFrere = null;
    }

    private void MettreAJourPopupFrereSurveille(DependencyObject? capture)
    {
        Popup? frere = capture != null
            ? TrouverPopup(capture) ?? PopupFrereDuProprietaire(capture)
            : null;
        if (ReferenceEquals(frere, _popupFrereSurveille)) return;
        if (_popupFrereSurveille != null && _surFermetureFrere != null)
            _popupFrereSurveille.Closed -= _surFermetureFrere;
        _popupFrereSurveille = frere;
        _surFermetureFrere = null;
        if (frere != null)
        {
            _surFermetureFrere = (_, _) => Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(() => { if (_captureExemptee) TraiterCapturePerdue(); }));
            frere.Closed += _surFermetureFrere;
            // Frère encore en ouverture (IsOpen pas encore
            // transféré) : s'il se referme avant d'avoir
            // ouvert, Closed ne partira jamais et une
            // relâche de capture dans une autre fenêtre
            // ne bulle pas à notre racine — une
            // réévaluation Background tranche alors sur
            // l'état courant (le transfert de liaison a
            // eu lieu, ou le frère est refermé).
            if (!frere.IsOpen)
                Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(() => { if (_captureExemptee) TraiterCapturePerdue(); }));
        }
    }

    // La capture est-elle tenue par un Popup frère ouvert
    // (toute fenêtre hôte, HORM-02) ? Contenu d'un Popup
    // frère (racine PopupRoot) ou propriétaire d'un Popup
    // frère ouvert. Un Popup non attribuable garde
    // l'exemption (parité PopupFocusHelper).
    private bool CaptureFrerePopup(DependencyObject? noeud)
    {
        if (noeud == null) return false;
        Visual? visuel = VersVisuel(noeud);
        if (visuel != null)
        {
            Visual? racine = PresentationSource.FromVisual(visuel)?.RootVisual;
            if (racine != null && racine.GetType().Name == "PopupRoot")
            {
                Popup? frere = TrouverPopup(noeud);
                if (frere == null) return true;
                // Épisode vivant exigé : le contenu d'un frère déjà fermé
                // par son DP n'exempte plus.
                return !ReferenceEquals(frere, _calendarPopup)
                    && PopupFocusHelper.EpisodeFrereVivant(frere, this);
            }
        }
        return PopupFrereDuProprietaire(noeud) != null;
    }

    private Popup? PopupFrereDuProprietaire(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        for (int i = 0; i < 10000 && courant != null; i++)
        {
            if (courant is Window) return null;
            if (courant is FrameworkElement element
                && PresentationSource.FromVisual(element)?.RootVisual is Visual racine
                && racine.GetType().Name == "PopupRoot")
                return null;
            if (courant is Visual visuel)
            {
                Popup? trouve = ChercherPopupFrereOuvert(visuel);
                if (trouve != null) return trouve;
            }
            courant = VisualTreeHelper.GetParent(courant)
                ?? LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    private Popup? ChercherPopupFrereOuvert(Visual proprietaire)
    {
        var pile = new Stack<DependencyObject>();
        pile.Push(proprietaire);
        int visites = 0;
        while (pile.Count > 0 && visites < 100000)
        {
            DependencyObject courant = pile.Pop();
            visites++;
            if (courant is Popup popup && (popup.IsOpen || ProprietaireEnOuverture(proprietaire))
                && !ReferenceEquals(popup, _calendarPopup)
                && (ReferenceEquals(popup.TemplatedParent, proprietaire)
                    || (popup.TemplatedParent == null
                        && ReferenceEquals(popup.PlacementTarget, proprietaire))))
                return popup;
            int enfants = VisualTreeHelper.GetChildrenCount(courant);
            for (int i = 0; i < enfants; i++)
                pile.Push(VisualTreeHelper.GetChild(courant, i));
        }
        return null;
    }

    private bool ALaCapture() => ReferenceEquals(Mouse.Captured, this);

    private bool EstDescendantCapture(DependencyObject? noeud)
    {
        if (noeud == null) return false;
        if (_calendarPopup?.Child is Visual contenu && noeud is Visual visuel
            && (ReferenceEquals(visuel, contenu) || contenu.IsAncestorOf(visuel)))
            return true;
        while (noeud != null)
        {
            if (ReferenceEquals(noeud, this)) return true;
            noeud = VisualTreeHelper.GetParent(noeud)
                ?? LogicalTreeHelper.GetParent(noeud);
        }
        return false;
    }

    // Clic extérieur capturé : capturé par nous et
    // OriginalSource == le contrôle (clic redirigé hors
    // calendrier et hors champ) -> fermeture.
    /// <inheritdoc/>
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (IsDropDownOpen && ALaCapture()
            && ReferenceEquals(e.OriginalSource, this))
            SetCurrentValue(IsDropDownOpenProperty, false);
    }

    // Frère en cours d'ouverture (HORM-19, MAX-03,
    // HORM-02 ; sources WPF ComboBox.
    // OnIsDropDownOpenChanged) : le frère pose sa capture
    // SubTree dans son callback IsDropDownOpen, avant
    // que le binding TwoWay transfère IsOpen à sa Popup
    // (« Popup.IsOpen is databound to IsDropDownOpen.
    // We can't know if IsDropDownOpen will be
    // invalidated before Popup.IsOpen »). Exiger IsOpen
    // classait cette capture « extérieure » et fermait
    // le premier popup. Un propriétaire dont
    // IsDropDownOpen est vrai est en ouverture : même
    // exemption, le réarmement (Closed du frère +
    // réévaluation Background) tranche ensuite.
    private static bool ProprietaireEnOuverture(Visual proprietaire) => proprietaire switch
    {
        ComboBoxCustom c => c.IsDropDownOpen,
        DatePickerCustom d => d.IsDropDownOpen,
        ColorPickerCustom cp => cp.IsDropDownOpen,
        TimePickerCustom t => t.IsDropDownOpen,
        AutoCompleteBoxCustom a => a.IsDropDownOpen,
        SearchBoxCustom s => s.IsDropDownOpen,
        _ => false
    };

    private static Visual? VersVisuel(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        while (courant != null)
        {
            if (courant is Visual visuel) return visuel;
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    private static Popup? TrouverPopup(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        while (courant != null)
        {
            if (courant is Popup popup) return popup;
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    private static Window? FenetreHote(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        for (int i = 0; i < 16 && courant != null; i++)
        {
            if (courant is Window fenetre) return fenetre;
            if (courant is Popup popup)
            {
                courant = popup.PlacementTarget ?? LogicalTreeHelper.GetParent(popup);
                continue;
            }
            if (courant is Visual visuel)
            {
                Visual? racine = PresentationSource.FromVisual(visuel)?.RootVisual;
                if (racine is Window fenetreRacine) return fenetreRacine;
                if (racine != null && racine.GetType().Name == "PopupRoot")
                {
                    courant = TrouverPopup(courant);
                    continue;
                }
                return null;
            }
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    // Resynchronise la Popup réelle sur IsDropDownOpen
    // (HORM-09 round 5) : DP ouverte mais Popup fermée ou
    // déconnectée de sa source de présentation = état
    // résiduel — on repose IsOpen pour recréer la fenêtre,
    // la pose IsDropDownOpen=true rouvre donc toujours.
    // DP fermée (fermeture normale, ou fermeture propre du
    // Popup par désactivation/clic extérieur recopiée par
    // la liaison TwoWay) : rien à faire.
    // Resync en cours : Popup_Closed/Opened ignorent la
    // bascule technique (voir ColorPickerCustom).
    private bool _resyncPopupEnCours;

    private void ResynchroniserPopup()
    {
        if (!IsDropDownOpen || _calendarPopup == null) return;
        bool connectee = _calendarPopup.Child != null
            && PresentationSource.FromVisual(_calendarPopup.Child) != null;
        if (_calendarPopup.IsOpen && connectee) return;
        // Bascule sans battement DP : délier, basculer IsOpen,
        // relier — IsDropDownOpen ne bouge pas (pas de fermeture/
        // réouverture parasite, pas de restauration de date
        // déclenchée par la bascule).
        _resyncPopupEnCours = true;
        try
        {
            System.Windows.Data.BindingBase? liaison =
                System.Windows.Data.BindingOperations.GetBinding(_calendarPopup, Popup.IsOpenProperty);
            if (liaison != null)
                System.Windows.Data.BindingOperations.ClearBinding(_calendarPopup, Popup.IsOpenProperty);
            _calendarPopup.IsOpen = false;
            _calendarPopup.IsOpen = true;
            if (liaison != null)
                System.Windows.Data.BindingOperations.SetBinding(_calendarPopup, Popup.IsOpenProperty, liaison);
        }
        finally { _resyncPopupEnCours = false; }
    }

    // Échap dans le calendrier : ferme sans changer la date
    // (parité DatePicker de base). Le KeyDown du Calendar de
    // base ne marque pas Échap traité ; ce handler d'instance
    // le reçoit en bulle depuis l'élément focalisé.
    private void OnCalendarKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        // Restauration (parité DatePicker de base) : les
        // flèches du Calendar changent la sélection en
        // direct (ProcessSelection, mode SingleDate) —
        // Échap remet la date d'ouverture, sinon
        // « Échap sans changement » serait faux dès la
        // première flèche.
        SetCurrentValue(SelectedDateProperty, _dateOuverture);
        SetCurrentValue(IsDropDownOpenProperty, false);
        e.Handled = true;
    }

    // Tab dans le calendrier : fermer et sortir du
    // contrôle (parité ComboBox). Sans ce handler, Tab
    // déplace le focus hors de la Popup mais la laisse
    // ouverte, capture souris engagée (StaysOpen=false
    // ne ferme qu'au clic extérieur). PreviewKeyDown :
    // marquer Handled empêche la navigation par défaut,
    // on déplace le focus nous-mêmes après fermeture.
    private void OnCalendarPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Tab) return;
        e.Handled = true;
        if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
        {
            _dateTextBox?.Focus();
            SetCurrentValue(IsDropDownOpenProperty, false);
            _dateTextBox?.MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous));
        }
        else
        {
            _calendarButton?.Focus();
            SetCurrentValue(IsDropDownOpenProperty, false);
            _calendarButton?.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        }
    }

    // Clic (souris, Entrée ou Espace) sur un jour du
    // calendrier : fermer et rendre le focus au champ
    // (parité DatePicker de base, DayButtonMouseUp +
    // PreviewKeyDown Entrée/Espace). La fermeture ne
    // peut pas vivre dans OnCalendarSelected : les
    // flèches changent aussi la sélection (fermer à la
    // première flèche rendrait la navigation clavier
    // impossible), et re-cliquer le jour déjà choisi ne
    // change pas la sélection (aucun
    // SelectedDatesChanged, la Popup resterait ouverte).
    // Le Click remonte après Cell_Clicked du CalendarItem
    // (handler d'instance du bouton, plus bas dans la
    // route) : la sélection est déjà appliquée.
    private void OnDayButtonClick(object sender, RoutedEventArgs e)
    {
        if (_calendar == null || _calendarPopup == null || !_calendarPopup.IsOpen) return;
        if (!EstBoutonJour(e.OriginalSource)) return;
        SetCurrentValue(SelectedDateProperty, _calendar.SelectedDate);
        SetCurrentValue(IsDropDownOpenProperty, false);
        _dateTextBox?.Focus();
    }

    // L'événement vient-il d'un CalendarDayButton du
    // calendrier (pas des boutons d'en-tête mois/année ni
    // des flèches de navigation) ?
    private bool EstBoutonJour(object? source)
    {
        DependencyObject? courant = source as DependencyObject;
        for (int i = 0; i < 16 && courant != null; i++)
        {
            if (courant is CalendarDayButton) return true;
            if (ReferenceEquals(courant, _calendar)) return false;
            courant = VisualTreeHelper.GetParent(courant);
        }
        return false;
    }

    private void OnCalendarSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_calendar == null || _calendarPopup == null) return;
        // Si le calendrier est fermé, le changement vient du code (la
        // liaison a recopié SelectedDate) : rien à faire.
        if (!_calendarPopup.IsOpen) return;
        // Synchronisation seulement, sans fermer : en mode
        // SingleDate, les flèches du Calendar changent SelectedDates
        // en direct (ProcessSelection) — fermer ici fermait la Popup
        // à la première flèche et rendait la navigation clavier
        // (flèches, PageUp/Down, Home/End) impossible. La fermeture
        // vit dans OnDayButtonClick (clic, Entrée, Espace), comme le
        // DatePicker de base. La liaison TwoWay recopie déjà la
        // sélection ; cette pose couvre un template consommateur
        // sans la liaison. SetCurrentValue : le choix met à jour la
        // source du Binding TwoWay au lieu de le détruire (RA2.5).
        // DisplayDate suit via OnSelectedDateChanged.
        SetCurrentValue(SelectedDateProperty, _calendar.SelectedDate);
    }

    // Valide le texte tapé dans le champ (Entrée ou perte de focus) :
    //   - champ vide  -> la date est EFFACÉE (SelectedDate = null) ;
    //   - date lisible -> elle devient SelectedDate, ramenée à
    //     minuit (.Date, v57 C15 : « 18/11/2026 14:30 » ne garde
    //     pas 14:30, une date n'a pas d'heure) ;
    //   - sinon        -> la frappe invalide est jetée : on remet le
    //     texte de la date actuellement choisie (celle de
    //     SelectedDate, pas celle d'aujourd'hui).
    // SyncText() à la fin reformate le champ avec DateFormat même quand
    // la date n'a pas changé (ex. : « 5/1/2026 » -> « 05/01/2026 »).
    private void CommitText()
    {
        if (_dateTextBox == null) return;
        // Texte non modifié : aucun commit (v59 round 4, VAL-11).
        // Ouvrir le calendrier déplace le focus dans le calendrier
        // (PERSO-09) ; le LostFocus du champ commitait alors le
        // texte affiché, relu à minuit (.Date) : un SelectedDate
        // posé avec une heure (DateTime.MaxValue) perdait son
        // heure sans aucun choix de l'utilisateur, avec un
        // SelectedDateChanged parasite. Un texte intact se
        // reformate, il ne se commite pas ; le contrat C15 (.Date)
        // ne s'applique qu'à une frappe réelle.
        if (!_texteModifie || _dateTextBox.Text == _dernierTexteSynchronise)
        {
            SyncText();
            return;
        }
        // DisplayDate suit via OnSelectedDateChanged (v56, suivi
        // centralisé) : taper une date d'un autre mois déplace le
        // mois affiché ; un simple passage dans le champ sans
        // changement ne déclenche aucun callback (valeur identique)
        // et ne touche donc pas à un DisplayDate posé exprès.
        // Effacer le champ (SelectedDate = null) ne déplace pas
        // DisplayDate non plus.
        if (string.IsNullOrWhiteSpace(_dateTextBox.Text))
        {
            SetCurrentValue(SelectedDateProperty, null);
        }
        else if (TryParseDate(_dateTextBox.Text, out DateTime date))
        {
            SetCurrentValue(SelectedDateProperty, date.Date);
        }
        SyncText();
    }

    // Arrêt Tab unique : le contrôle
    // est le seul arrêt (champ IsTabStop faux, bouton
    // calendrier non focalisable dans le template) ; le
    // focus est transféré au champ pour taper tout de suite
    // (même patron que NumericUpDownCustom). Avant : trois
    // arrêts et la frappe au premier ne faisait rien.
    /// <summary>OnGotFocus(RoutedEventArgs).</summary>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        if (e.OriginalSource == this
            && _dateTextBox != null && !_dateTextBox.IsKeyboardFocused)
            _dateTextBox.Focus();
    }

    // Date tapée : validée quand on quitte le champ (voir CommitText).
    private void OnTextBoxLostFocus(object sender, RoutedEventArgs e)
    {
        CommitText();
    }

    // Entrée = valider la date tapée (pareil que quand on quitte le
    // champ, voir CommitText).
    private void OnTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        // Alt+Bas : ouvrir/fermer le calendrier (parité
        // DatePicker de base, TextBox_KeyDown). Alt+Bas
        // arrive en Key.System / SystemKey=Down.
        if (e.Key == Key.System && e.SystemKey == Key.Down
            && (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Escape && IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            e.Handled = true;
            return;
        }
        // F4 : bascule le calendrier (équipe 3, 2026-12-06,
        // parité de base) — le bouton calendrier n'est plus
        // un arrêt Tab, F4 et Alt+Bas sont les ouvertures
        // clavier.
        if (e.Key == Key.F4
            && (Keyboard.Modifiers & ModifierKeys.Alt) == 0)
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
            return;
        }
        if (e.Key != Key.Enter) return;
        if (_dateTextBox == null) return;
        CommitText();
        e.Handled = true;
    }

    // Le watermark suit le contenu du champ en direct (il réapparaît
    // dès qu'on efface tout, sans attendre de quitter le champ).
    private void OnTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_synchronisationTexte) _texteModifie = true;
        RefreshWatermark();
    }

    /// <summary>
    /// Largeur désirée : si le conteneur ne donne pas de largeur (Canvas,
    /// colonne Auto, StackPanel...), la largeur désirée serait celle du
    /// texte tapé et le champ grandirait avec. On plafonne à MinWidth
    /// (160 par défaut) : le champ garde sa taille, comme un champ
    /// classique dans une grille.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);

        if (double.IsInfinity(availableSize.Width))
        {
            // F07 : MinWidth plafonné (NaN/infini -> défaut du
            // champ, fini énorme -> TailleLayoutMax) — jamais
            // un DesiredSize que le parent additionne jusqu'à
            // +Infini.
            size.Width = BornesSecurite.TailleLayout(MinWidth, 160.0);
        }
        return size;
    }

    #endregion
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="DatePickerCustom"/> :
/// motif ExpandCollapse (ouverture du calendrier) et motif Value
/// (date au format DateFormat, culture invariante). SetValue
/// accepte le format DateFormat puis tout format invariant
/// reconnu ; une valeur vide efface la date.
/// </summary>
public class DatePickerCustomAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>Crée le peer pour le DatePicker donné.</summary>
    public DatePickerCustomAutomationPeer(DatePickerCustom owner) : base(owner)
    {
        owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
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
        try { texte = (Owner as DatePickerCustom)?.BadgeText; }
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

    private DatePickerCustom Controle => (DatePickerCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(DatePickerCustom);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.ExpandCollapse || patternInterface == PatternInterface.Value)
            return this;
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
        if (string.IsNullOrEmpty(aide) && Owner is DatePickerCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Enfants réels : le champ de frappe et le bouton calendrier
        // toujours, le calendrier quand il est ouvert (précédent
        // DatePickerAutomationPeer.GetChildrenCore : son peer porte
        // Grid/Selection et les jours sont navigables). Sans eux, le
        // focus clavier atterrissait sur des peers orphelins sans
        // étiquette et les jours du calendrier étaient
        // inaccessibles.
        var enfants = new List<AutomationPeer>();
        AjouterEnfant(enfants, Controle.PartieChampUIA);
        AjouterEnfant(enfants, Controle.PartieBoutonUIA);
        if (Controle.IsDropDownOpen)
            AjouterEnfant(enfants, Controle.PartieCalendrierUIA);
        return UiaHelper.SansPastillesBadge(enfants);
    }

    // Ajout gardé : voir UiaHelper.AjouterEnfantGarde — une
    // partie de template consommateur dont
    // OnCreateAutomationPeer lève ne doit pas casser
    // GetChildrenCore pendant UpdateSubtree.
    private static void AjouterEnfant(List<AutomationPeer> enfants, UIElement? element)
        => UiaHelper.AjouterEnfantGarde(enfants, element);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Controle.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    protected override void SetFocusCore()
    {
        // Précédent DatePickerAutomationPeer.SetFocusCore :
        // le focus va au champ de frappe.
        FrameworkElement cible = Controle.PartieChampUIA is FrameworkElement champ ? champ : Controle;
        UiaHelper.FocaliserCible(Controle, cible);
    }

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => Controle.IsDropDownOpen
        ? ExpandCollapseState.Expanded
        : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public void Expand()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        // SetCurrentValue : un Binding sur IsDropDownOpen
        // survit à l'ouverture UIA (RA2.5).
        Controle.SetCurrentValue(DatePickerCustom.IsDropDownOpenProperty, true);
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.SetCurrentValue(DatePickerCustom.IsDropDownOpenProperty, false);
    }

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled;

    /// <inheritdoc/>
    public string Value => Controle.TexteValeurUIA();

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        // ArgumentNullException : null suivait le chemin « vide » et
        // effaçait la date en silence (parité
        // TextBoxAutomationPeer.SetValue).
        Compat.ThrowIfNull(value);
        if (string.IsNullOrWhiteSpace(value))
        {
            Controle.SetCurrentValue(DatePickerCustom.SelectedDateProperty, null);
            return;
        }
        // Même analyse que la frappe (TryParseDate :
        // format exact invariant gardé contre les formats
        // invalides, puis analyse libre dans la culture
        // de la Language) et même contrat .Date (C15) :
        // avant, le peer analysait en invariant seul —
        // une date que le champ accepte (« 18 novembre
        // 2026 » en fr-CA) était refusée en UIA, et une
        // heure analysée survivait au lieu d'être ramenée
        // à minuit. SetCurrentValue : un Binding TwoWay
        // sur SelectedDate survit à l'écriture UIA.
        if (Controle.EssayerAnalyserDateUIA(value, out DateTime date))
        {
            Controle.SetCurrentValue(DatePickerCustom.SelectedDateProperty, date.Date);
            return;
        }
        throw new ArgumentException("Date invalide.", nameof(value));
    }
}
