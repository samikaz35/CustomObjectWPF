// CustomObjectWPF — TimePickerCustom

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
using System.Windows.Threading;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Champ d'heure dans le style de la librairie : un TextBox (l'heure
/// tapée ou affichée, au format TimeFormat) + un bouton avec une
/// icône horloge qui ouvre un sélecteur d'heure (Popup) avec des
/// flèches + / − pour les heures et les minutes — et pour les secondes
/// et les millisecondes quand le format les contient ("ss", "fff").
/// L'icône est dessinée
/// en code (formes WPF) : sa couleur se change avec ClockIconColor
/// (null = Foreground).
/// SelectedTime = l'heure choisie (null = rien, bindable dans les
/// deux sens) ; DropDownOpened / DropDownClosed
/// signalent l'ouverture et la fermeture du sélecteur, comme le
/// ComboBox de WPF ; TimeFormat = le format d'affichage (défaut "HH:mm",
/// 24 h) ; Watermark = le texte d'aide quand le champ est vide ;
/// HourStep / MinuteStep / SecondStep / MillisecondStep = les
/// pas des flèches de chaque section (respectés tels quels).
/// Le format et l'analyse passent par DateTime (comme le DatePicker
/// passe par DateTime) : c'est ce qui permet d'écrire "HH:mm" —
/// TimeSpan, lui, n'accepte que "hh" en minuscules et planterait
/// sur "HH". Le format est appliqué en InvariantCulture (RA10.8) :
/// le ":" du format reste ":" quelle que soit la culture.
/// Règles de saisie (comme le DatePicker, v31) :
///   - champ vide  -> l'heure est EFFACÉE (SelectedTime = null) ;
///   - heure lisible -> elle devient SelectedTime (« 14h30 » est
///     accepté, v57 C14) ;
///   - heure hors journée (« 25:00 », « -01:00 », « 1.14:30 ») ->
///     rejetée comme une frappe invalide : SelectedTime reste
/// dans [00:00, 24:00) ;
///   - sinon        -> la frappe invalide est jetée : on remet le
///     texte de l'heure actuellement choisie (celle de SelectedTime,
///     pas 00:00).
/// La Popup suit le format : "HH:mm" n'offre que heures et minutes,
/// "HH:mm:ss" ajoute une colonne secondes, "HH:mm:ss.fff" ajoute
/// aussi une colonne millisecondes (pas de 100 ms par défaut, voir
/// MillisecondStep). Les sections secondes / millisecondes suivent
/// le format par triggers du template XAML, sans
/// reconstruction du template. Le texte du sélecteur prend
/// PopupForeground (null = Foreground).
/// NOTE — fond avec une image : pas besoin d'une propriété pour le
/// champ, le Background hérité accepte déjà un ImageBrush (la bordure
/// découpe l'image à ses coins arrondis, comme les images de piste
/// du ToggleSwitch) :
///   Background = new ImageBrush(new BitmapImage(
///       new Uri("pack://application:,,,/Images/fond.png")));
/// Pour la Popup, c'est PopupBackground : la même chose, mais pour
/// le fond derrière le sélecteur d'heure :
///   PopupBackground = new ImageBrush(new BitmapImage(
///       new Uri("pack://application:,,,/Images/fond.png")));
/// NOTES (RA4.5.a) — volontairement absents :
///   - pas de IsReadOnly : comme le DatePicker, le champ se verrouille
///     avec IsEnabled = false (le contrôle est estompé) ; à ajouter
///     si on le demande ;
///   - pas de PressedBackground : le champ n'a pas d'état « pressé »
///     (comme FilePickerCustom) ; le champ a HoverBackground /
///     HoverBorderBrush et le bouton horloge a
///     ClockButtonHoverBackground + ButtonCornerRadius (nouveau v53,
///     P21 — avant, le bouton horloge n'avait que son voile de survol
///     intégré, sans propriété pour le changer) ;
///   - pas de DisplayTime (l'équivalent du DisplayDate du DatePicker) :
///     la Popup n'a pas de « mois affiché », elle montre toujours
///     l'heure choisie (ou 00:00 si rien n'est choisi) ;
///   - pas de ShowSeconds : les secondes et les millisecondes
///     s'affichent (champ ET Popup) dès que TimeFormat les contient
///     ("ss" / "fff") ; "ff" seul (centièmes) n'est pas détecté.
///
/// Template en XAML (Model/TimePickerCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59 lot 5A) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous). Un seul template pour tous les formats : les
/// sections secondes / millisecondes existent toujours et sont
/// montrées par DataTrigger sur TimeFormat (convertisseur
/// TimeFormatContainsConverter, en fin de fichier). Seul le
/// template des boutons (horloge + flèches) reste en code
/// (BuildIconButtonTemplate) : les flèches vivent dans un
/// Popup, dont la frontière bloque AncestorType (précédent
/// Pagination / ComboBox).
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_TimeTextBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_ClockButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_TimePopup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_HourUpButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_HourText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_HourDownButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_MinuteUpButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_MinuteText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_MinuteDownButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_SecondSeparator", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_SecondColumn", Type = typeof(StackPanel))]
[TemplatePart(Name = "PART_SecondUpButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_SecondText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_SecondDownButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_MillisecondSeparator", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_MillisecondColumn", Type = typeof(StackPanel))]
[TemplatePart(Name = "PART_MillisecondUpButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_MillisecondText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_MillisecondDownButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class TimePickerCustom : Control
{
    // Le template vit en XAML (Model/TimePickerCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur TimePickerCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static TimePickerCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TimePickerCustom),
            new FrameworkPropertyMetadata(typeof(TimePickerCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(TimePickerCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(TimePickerCustom));
    }

    #region Dependency Properties

    /// <summary>
    /// L'heure choisie (null = rien). Bindable dans les deux sens.
    /// Heure du jour, toujours dans [00:00, 24:00) : une saisie
    /// tapée hors journée est rejetée (voir TryParseTime), et
    /// une valeur hors journée posée en code ou par Binding est
    /// coercée modulo 24 h (25:30 devient 01:30, -1 h devient
    /// 23:00, 24:00 devient 00:00, TimeSpan.MaxValue devient
    /// son heure du jour). Décision de Samuel du 2026-12-04 :
    /// la valeur elle-même est coercée, pas seulement
    /// l'affichage (remplace le contrat v57 C10/C11b « valeur
    /// jamais réécrite »).
    /// </summary>
    public static readonly DependencyProperty SelectedTimeProperty =
        DependencyProperty.Register(
            nameof(SelectedTime),
            typeof(TimeSpan?),
            typeof(TimePickerCustom),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedTimeChanged,
                CoerceSelectedTime));

    // Coercition [00:00, 24:00) : null reste null, toute durée
    // est ramenée dans la journée modulo 24 h (DansJournee,
    // arithmétique en ticks : aucun débordement sur
    // TimeSpan.MinValue/MaxValue). Une pose déjà dans la
    // journée passe telle quelle (même valeur, aucun événement
    // parasite).
    private static object? CoerceSelectedTime(DependencyObject d, object? baseValue)
    {
        if (baseValue is not TimeSpan valeur) return baseValue;
        TimeSpan coercee = EstDansJournee(valeur) ? valeur : DansJournee(valeur);
        // Réécriture différée de la source TwoWay (audit round 5,
        // même famille que ProgressBarCustom.PlanifierCorrectionValeur) :
        // poser 24:00 quand la valeur effective est déjà 00:00
        // ne change pas la valeur effective, donc aucun callback
        // ne part et la source du Binding garderait 24:00 —
        // divergence silencieuse source/affichage. La réécriture
        // différée (SetCurrentValue à la valeur effective, hors
        // du callback de coercition) pousse la valeur coercée
        // dans la source.
        if (coercee != valeur && d is TimePickerCustom control)
            control.PlanifierCorrectionHeure();
        return coercee;
    }

    private bool _correctionHeurePlanifiee;

    private void PlanifierCorrectionHeure()
    {
        if (_correctionHeurePlanifiee) return;
        _correctionHeurePlanifiee = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.DataBind, () =>
        {
            _correctionHeurePlanifiee = false;
            SetCurrentValue(SelectedTimeProperty, SelectedTime);
        });
    }

    /// <summary>
    /// Format d'affichage de l'heure dans le champ (et format
    /// reconnu en priorité quand on tape une heure). Défaut :
    /// "HH:mm" (ex. : 14:30). Format 24 h ; "HH:mm:ss" affiche
    /// aussi les secondes, "hh:mm tt" passe en 12 h (02:30 PM).
    /// </summary>
    public static readonly DependencyProperty TimeFormatProperty =
        DependencyProperty.Register(
            nameof(TimeFormat),
            typeof(string),
            typeof(TimePickerCustom),
            new PropertyMetadata("HH:mm", OnTimeFormatChanged, CoerceTimeFormat));

    /// <summary>
    /// Texte affiché quand le champ est vide (ex. « Nom… »). "Choisir une heure...").
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(TimePickerCustom),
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
            typeof(TimePickerCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

    /// <summary>
    /// Coins arrondis du champ (et du cadre de la Popup).
    /// 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(TimePickerCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCornerRadius));
    // Coercition des coins (re-vérification cycle de
    // vie/hostiles 2026-12-06, harmonisation RA5.8 avec les
    // contrôles déjà coercés) : rayons NaN/infinis/négatifs
    // assainis par BornesSecurite.CoinsSurs.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        return baseValue is CornerRadius coins ? BornesSecurite.CoinsSurs(coins) : baseValue;
    }


    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Fond du champ quand la souris est dessus.
    /// null (défaut) = garde Background (RA5.1 : défaut neutre, le
    /// champ garde son fond tant qu'on n'a rien demandé d'autre —
    /// comme HoverBackground du ButtonCustom / FilePickerCustom).
    /// </summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HoverBackground),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HoverBackgroundProperty)));

    /// <summary>
    /// Bordure du champ quand la souris est dessus (nouveau v53,
    /// P21). null (défaut) = garde BorderBrush (comme
    /// HoverBorderBrush du FilePickerCustom).
    /// </summary>
    public static readonly DependencyProperty HoverBorderBrushProperty =
        DependencyProperty.Register(
            nameof(HoverBorderBrush),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HoverBorderBrushProperty)));

    /// <summary>
    /// Fond du bouton horloge quand la souris est dessus (nouveau
    /// v53, P21). null (défaut) = le voile gris d'avant (12 % noir,
    /// visible sur fond clair) : pas de changement de look par
    /// défaut. Mets Transparent pour enlever le survol du bouton.
    /// S'applique aussi aux flèches ▲ / ▼ de la Popup (même
    /// template de bouton d'icône).
    /// </summary>
    public static readonly DependencyProperty ClockButtonHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ClockButtonHoverBackground),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ClockButtonHoverBackgroundProperty)));

    /// <summary>
    /// Coins arrondis du bouton horloge (nouveau v53, P21 : « un peu
    /// de corner radius sur le bouton » — il était carré, 0). Défaut :
    /// 6 (le champ est à 10, le bouton fait 28 x 28 : 6 lui donne
    /// juste un peu de rondeur, sans le rendre rond). S'applique
    /// aussi aux flèches ▲ / ▼ de la Popup (même template).
    /// </summary>
    public static readonly DependencyProperty ButtonCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ButtonCornerRadius),
            typeof(CornerRadius),
            typeof(TimePickerCustom),
            new PropertyMetadata(new CornerRadius(6), null, CoerceCornerRadius));

    /// <summary>
    /// Couleur de l'icône horloge du bouton (dessinée en code).
    /// null (défaut) = la couleur du Foreground. Une image n'est pas
    /// concernée : l'icône est un dessin, pas une image externe.
    /// </summary>
    public static readonly DependencyProperty ClockIconColorProperty =
        DependencyProperty.Register(
            nameof(ClockIconColor),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ClockIconColorProperty)));

    /// <summary>
    /// Fond du sélecteur d'heure (la Popup qui s'ouvre). null
    /// (défaut) = blanc. Accepte un ImageBrush pour mettre une image
    /// en fond de la Popup, comme Background le fait pour le champ :
    ///   PopupBackground = new ImageBrush(new BitmapImage(
    ///       new Uri("pack://application:,,,/Images/fond.png")));
    /// </summary>
    public static readonly DependencyProperty PopupBackgroundProperty =
        DependencyProperty.Register(
            nameof(PopupBackground),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => PopupBackgroundProperty)));

    /// <summary>
    /// Le sélecteur d'heure est-il ouvert ? (lecture/écriture en
    /// code/XAML, bindable dans les deux sens).
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(TimePickerCustom),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsDropDownOpenChanged,
                CoerceIsDropDownOpen));

    // Coercition désactivé (parité ComboBox / DatePicker
    // de base) : un contrôle désactivé ne peut pas ouvrir
    // son sélecteur, et se désactiver sélecteur ouvert le
    // referme (re-coercition dans OnPropertyChanged).
    private static object CoerceIsDropDownOpen(DependencyObject d, object baseValue)
    {
        if (baseValue is true && d is TimePickerCustom c && !c.IsEnabled) return false;
        return baseValue;
    }

    /// <summary>
    /// Le pas des flèches des heures, en heures (1 = une heure à
    /// la fois, 3 = par blocs de 3 h — pratique pour un quart de
    /// travail). Défaut : 1. Respecté tel quel, comme
    /// MinuteStep : 0 laisse les flèches immobiles, un pas
    /// négatif inverse le sens, un pas de 25 équivaut à +1 h
    /// (modulo 24 sur les heures seules : les minutes, les
    /// secondes et les millisecondes sont conservées, voir
    /// StepHour). (nouveau v61)
    /// </summary>
    public static readonly DependencyProperty HourStepProperty =
        DependencyProperty.Register(
            nameof(HourStep),
            typeof(int),
            typeof(TimePickerCustom),
            new PropertyMetadata(1));

    /// <summary>
    /// Le pas des flèches des minutes, en minutes (1 = une minute à
    /// la fois, 15 = par quarts d'heure — pratique pour un
    /// rendez-vous). Défaut : 1. Respecté tel quel :
    /// 0 laisse les flèches immobiles, un pas négatif
    /// inverse le sens, un pas de 90 avance d'1 h 30
    /// (boucle sur la journée, voir StepMinute).
    /// </summary>
    public static readonly DependencyProperty MinuteStepProperty =
        DependencyProperty.Register(
            nameof(MinuteStep),
            typeof(int),
            typeof(TimePickerCustom),
            new PropertyMetadata(1));

    /// <summary>
    /// Le pas des flèches des secondes, en secondes (1 = une
    /// seconde à la fois, 15 = par quarts de minute, 30 = par
    /// demi-minutes — pratique pour un entraînement par
    /// intervalles). Défaut : 1. Respecté tel quel, comme
    /// MinuteStep : 0 laisse les flèches immobiles, un pas
    /// négatif inverse le sens, un pas de 90 traverse les
    /// minutes (boucle sur la journée, voir StepSecond).
    /// Ne sert que si le format contient les secondes
    /// ("ss"). (nouveau v61)
    /// </summary>
    public static readonly DependencyProperty SecondStepProperty =
        DependencyProperty.Register(
            nameof(SecondStep),
            typeof(int),
            typeof(TimePickerCustom),
            new PropertyMetadata(1));

    /// <summary>
    /// Le pas des flèches des millisecondes, en millisecondes
    /// (100 = un dixième de seconde à la fois). Défaut : 100.
    /// Respecté tel quel, comme MinuteStep. Ne sert que si
    /// le format contient les millisecondes ("fff").
    /// </summary>
    public static readonly DependencyProperty MillisecondStepProperty =
        DependencyProperty.Register(
            nameof(MillisecondStep),
            typeof(int),
            typeof(TimePickerCustom),
            new PropertyMetadata(100));

    /// <summary>
    /// Couleur du texte dans le sélecteur d'heure (la Popup :
    /// nombres et séparateurs « : » / « . », flèches ▲ / ▼ comprises).
    /// null (défaut) = la couleur du Foreground.
    /// </summary>
    public static readonly DependencyProperty PopupForegroundProperty =
        DependencyProperty.Register(
            nameof(PopupForeground),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => PopupForegroundProperty)));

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
            typeof(TimePickerCustom),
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
            typeof(TimePickerCustom),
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
            typeof(TimePickerCustom),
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
            typeof(TimePickerCustom),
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
            typeof(TimePickerCustom),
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
            typeof(TimePickerCustom),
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
            typeof(TimePickerCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(TimePickerCustom),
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
            typeof(TimePickerCustom),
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
            typeof(TimePickerCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3"). null (défaut) = pas
    /// de badge. Vide = simple point, sans texte (voir BadgeHelper).
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight.
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(TimePickerCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(TimePickerCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;


    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(TimePickerCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(TimePickerCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(TimePickerCustom),
            new PropertyMetadata((Color)ColorConverter.ConvertFromString("#FF00D1FF"), OnNeonPropertyChanged));

    /// <summary>
    /// Se déclenche quand l'heure choisie change (flèches de la
    /// Popup, saisie au clavier, ou code), avec l'ancienne et la
    /// nouvelle heure (null = pas d'heure).
    /// </summary>
    public static readonly RoutedEvent TimeChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(TimeChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<TimeSpan?>),
            typeof(TimePickerCustom));

    /// <summary>TimeChanged.</summary>
    public event RoutedPropertyChangedEventHandler<TimeSpan?> TimeChanged
    {
        add => AddHandler(TimeChangedEvent, value);
        remove => RemoveHandler(TimeChangedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le sélecteur d'heure s'ouvre
    /// (IsDropDownOpen passe à vrai), comme le ComboBox de WPF
    /// .
    /// En XAML : DropDownOpened="MonHeure_DropDownOpened".
    /// </summary>
    public static readonly RoutedEvent DropDownOpenedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownOpened),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(TimePickerCustom));

    /// <summary>DropDownOpened.</summary>
    public event RoutedEventHandler DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le sélecteur d'heure se ferme
    /// (IsDropDownOpen passe à faux : bouton horloge, clic
    /// extérieur, code ou Binding), comme le ComboBox de WPF
    /// . C'est le bon moment pour sauvegarder
    /// l'heure choisie une seule fois, là où TimeChanged se
    /// déclenche à chaque flèche.
    /// En XAML : DropDownClosed="MonHeure_DropDownClosed".
    /// En code : monHeure.DropDownClosed += (s, e) => Sauver(monHeure.SelectedTime);
    /// </summary>
    public static readonly RoutedEvent DropDownClosedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownClosed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(TimePickerCustom));

    /// <summary>DropDownClosed.</summary>
    public event RoutedEventHandler DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>L'heure choisie (null = rien).</summary>
    [Category("Données")]
    [Description("L'heure choisie (null = rien).")]
    public TimeSpan? SelectedTime
    {
        get => (TimeSpan?)GetValue(SelectedTimeProperty);
        set => SetValue(SelectedTimeProperty, value);
    }

    /// <summary>Format d'affichage de l'heure dans le champ (et format reconnu en priorité quand on tape une heure).</summary>
    [Category("Comportement")]
    [Description("Format d'affichage de l'heure dans le champ (et format reconnu en priorité quand on tape une heure).")]
    public string TimeFormat
    {
        get => (string)GetValue(TimeFormatProperty);
        set => SetValue(TimeFormatProperty, value);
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

    /// <summary>Coins arrondis du champ (et du cadre de la Popup).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du champ (et du cadre de la Popup).")]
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

    /// <summary>Fond du champ quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond du champ quand la souris est dessus (nouveau v53, P21).")]
    public Brush? HoverBackground
    {
        get => (Brush?)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>Bordure du champ quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Bordure du champ quand la souris est dessus (nouveau v53, P21).")]
    public Brush? HoverBorderBrush
    {
        get => (Brush?)GetValue(HoverBorderBrushProperty);
        set => SetValue(HoverBorderBrushProperty, value);
    }

    /// <summary>Fond du bouton horloge quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond du bouton horloge quand la souris est dessus (nouveau v53, P21).")]
    public Brush? ClockButtonHoverBackground
    {
        get => (Brush?)GetValue(ClockButtonHoverBackgroundProperty);
        set => SetValue(ClockButtonHoverBackgroundProperty, value);
    }

    /// <summary>Coins arrondis du bouton horloge.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du bouton horloge (nouveau v53, P21 : « un peu de corner radius sur le bouton » — il était carré, 0).")]
    public CornerRadius ButtonCornerRadius
    {
        get => (CornerRadius)GetValue(ButtonCornerRadiusProperty);
        set => SetValue(ButtonCornerRadiusProperty, value);
    }

    /// <summary>Couleur de l'icône horloge du bouton (dessinée en code).</summary>
    [Category("Apparence")]
    [Description("Couleur de l'icône horloge du bouton (dessinée en code).")]
    public Brush ClockIconColor
    {
        get => (Brush)GetValue(ClockIconColorProperty);
        set => SetValue(ClockIconColorProperty, value);
    }

    /// <summary>Fond du sélecteur d'heure (la Popup qui s'ouvre).</summary>
    [Category("Apparence")]
    [Description("Fond du sélecteur d'heure (la Popup qui s'ouvre).")]
    public Brush PopupBackground
    {
        get => (Brush)GetValue(PopupBackgroundProperty);
        set => SetValue(PopupBackgroundProperty, value);
    }

    /// <summary>Le sélecteur d'heure est-il ouvert ? (lecture/écriture en code/XAML, bindable dans les deux sens).</summary>
    [Category("Données")]
    [Description("Le sélecteur d'heure est-il ouvert ? (lecture/écriture en code/XAML, bindable dans les deux sens).")]
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Le pas des flèches des heures, en heures (défaut 1, respecté tel quel, modulo 24).</summary>
    [Category("Comportement")]
    [Description("Le pas des flèches des heures, en heures (défaut 1, respecté tel quel, modulo 24).")]
    public int HourStep
    {
        get => (int)GetValue(HourStepProperty);
        set => SetValue(HourStepProperty, value);
    }

    /// <summary>Le pas des flèches des minutes, en minutes (1 = une minute à la fois, 15 = par quarts d'heure — pratique pour un rendez-vous).</summary>
    [Category("Comportement")]
    [Description("Le pas des flèches des minutes, en minutes (1 = une minute à la fois, 15 = par quarts d'heure — pratique pour un rendez-vous).")]
    public int MinuteStep
    {
        get => (int)GetValue(MinuteStepProperty);
        set => SetValue(MinuteStepProperty, value);
    }

    /// <summary>Le pas des flèches des secondes, en secondes (défaut 1, respecté tel quel, modulo 86 400).</summary>
    [Category("Comportement")]
    [Description("Le pas des flèches des secondes, en secondes (défaut 1, respecté tel quel, modulo 86 400).")]
    public int SecondStep
    {
        get => (int)GetValue(SecondStepProperty);
        set => SetValue(SecondStepProperty, value);
    }

    /// <summary>Le pas des flèches des millisecondes, en millisecondes (100 = un dixième de seconde à la fois).</summary>
    [Category("Comportement")]
    [Description("Le pas des flèches des millisecondes, en millisecondes (100 = un dixième de seconde à la fois).")]
    public int MillisecondStep
    {
        get => (int)GetValue(MillisecondStepProperty);
        set => SetValue(MillisecondStepProperty, value);
    }

    /// <summary>Couleur du texte dans le sélecteur d'heure (la Popup : nombres et séparateurs « : » / « .</summary>
    [Category("Apparence")]
    [Description("Couleur du texte dans le sélecteur d'heure (la Popup : nombres et séparateurs « : » / « .")]
    public Brush PopupForeground
    {
        get => (Brush)GetValue(PopupForegroundProperty);
        set => SetValue(PopupForegroundProperty, value);
    }

    /// <summary>Texte de la pastille badge (ex. « 3 »).</summary>
    [Category("Badge")]
    [Description("Texte de la pastille badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Coin où se pose la pastille badge.</summary>
    [Category("Badge")]
    [Description("Coin où se pose la pastille badge.")]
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

    #endregion

    #region Champs

    private Controls.TextBox? _timeTextBox;
    // Garde anti-commit fantôme (v59 round 4, RA5.8 avec
    // DatePickerCustom VAL-11) : sans elle, quitter le champ
    // commitait le texte affiché — un SelectedTime 23:59:59
    // affiché « 23:59 » revenait 23:59:00 sans frappe.
    private bool _texteModifie;
    private bool _synchronisationTexte;
    // Dernier texte posé par SyncText : un texte revenu à
    // l'identique (frappe puis effacement) n'est pas un
    // choix — CommitText le compare au lieu de commiter
    // (reste du bug VAL-11 : les secondes d'un
    // SelectedTime posé en code survivaient au passage
    // sans frappe, mais pas à un aller-retour
    // frappe/effacement).
    private string _dernierTexteSynchronise = string.Empty;
    private Controls.Button? _clockButton;
    private Popup? _timePopup;
    private Controls.TextBlock? _watermark;
    private Controls.TextBlock? _hourText;
    private Controls.TextBlock? _minuteText;
    private Controls.Button? _hourUpButton;
    private Controls.Button? _hourDownButton;
    private Controls.Button? _minuteUpButton;
    private Controls.Button? _minuteDownButton;
    private Controls.TextBlock? _secondText;
    private Controls.TextBlock? _millisecondText;
    private Controls.Button? _secondUpButton;
    private Controls.Button? _secondDownButton;
    private Controls.Button? _millisecondUpButton;
    private Controls.Button? _millisecondDownButton;

    // Pastille badge (contrat BadgeHelper, comme le Néon) : créée
    // une fois dans OnApplyTemplate, posée sur la grille racine.
    private Border? _badge;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Dernière position du contrôle à l'écran (pour faire suivre
    // la Popup quand on défile, nouveau v53, P21 — même principe
    // que ComboBoxCustom). Suivi de la Popup partagé :
    // PopupFollowHelper (Common.cs) tient la garde VIE-02, le
    // suivi LayoutUpdated et la fermeture au déchargement —
    // avant, ce mécanisme était recopié dans chaque contrôle à
    // popup.
    private readonly PopupFollowHelper _suiviPopup;

    // Exemption capture Popup frère : quand un Popup frère de la
    // même fenêtre prend la capture (ouverture programmatique
    // simultanée), on reste ouvert et on surveille la suite —
    // capture rendue à null ou revenue chez nous : recapture ;
    // capture partie hors de tout Popup : fermeture. Même
    // philosophie que l'exemption clavier PopupFocusHelper
    // (Popups.cs), côté souris.
    private bool _captureExemptee;
    private UIElement? _racineCapture;
    private MouseEventHandler? _surCaptureChangee;
    private KeyboardFocusChangedEventHandler? _surFocusCapture;
    private Popup? _popupFrereSurveille;
    private EventHandler? _surFermetureFrere;

    #endregion

    #region Constructeur

    /// <summary>TimePickerCustom().</summary>
    public TimePickerCustom()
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
        _ = new ThemeBrushFallback(this, HoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        _ = new ThemeBrushFallback(this, ClockButtonHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        _ = new ThemeBrushFallback(this, HoverBorderBrushProperty, ThemeManager.AccentKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
        // Mêmes défauts classiques que les autres champs (fond blanc,
        // bordure grise, taille de base). Posés avec SetCurrentValue :
        // un Style ou une valeur en XAML reprend le dessus normalement.
        // MinWidth 120 (et non 160 comme le DatePicker) : une heure
        // ("14:30") est plus courte qu'une date ("18/11/2026").
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 120.0);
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

        // Retrait du parent sélecteur ouvert : on ferme proprement
        // au déchargement (voir PopupFollowHelper). Branché ici, une
        // fois pour toutes.
        _suiviPopup = new PopupFollowHelper(this, () => _timePopup,
            () => { if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false); });
        _suiviPopup.Attacher();

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Callbacks

    private static void OnSelectedTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom c)
        {
            c.SyncText();
            c.RefreshPopup();
            c.LeverChangementValeurUIA(c.FormaterHeureUIA((TimeSpan?)e.OldValue), c.FormaterHeureUIA((TimeSpan?)e.NewValue));
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedPropertyChangedEventArgs<TimeSpan?>(
                    (TimeSpan?)e.OldValue, (TimeSpan?)e.NewValue, TimeChangedEvent));
            }
        }
    }

    // Ouverture / fermeture du sélecteur : même patron que
    // ComboBoxCustom / DatePickerCustom — le callback du DP est
    // le seul endroit qui lève DropDownOpened / DropDownClosed,
    // donc tous les chemins (bouton horloge, code, Binding, clic
    // extérieur qui referme le Popup via le binding TwoWay) sont
    // couverts, sans doublon.
    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Animations v0.2.0 : signature d'état (muette éteinte).
        Animations.SurOuvertureInterne(d as FrameworkElement, e.NewValue is true);
        if (d is TimePickerCustom c)
        {
            // Commit avant ouverture : une frappe non
            // validée devient l'heure choisie avant que le
            // sélecteur ne parte d'elle (sinon le premier
            // pas de flèche écrasait la frappe, et une
            // ouverture en code la perdait sans commit).
            if ((bool)e.NewValue) c.CommitText();
            if ((bool)e.NewValue)
            {
                // Capture souris sur le contrôle (triage run
                // 0f2d321, parité ComboBox.OnIsDropDownOpen-
                // Changed, sources WPF, même correctif que
                // ComboBoxCustom UIA-07 et ColorPickerCustom
                // MAX-03/HORM-09) : avec StaysOpen vrai, le
                // Popup ne capture plus le PopupRoot — le
                // contrôle tient la capture SubTree,
                // recapture si elle tombe à null pendant les
                // pompes et ferme si elle part hors
                // sous-arbre (OnLostMouseCapture). Avant :
                // StaysOpen faux, capture PopupRoot perdue
                // par intermittence en rafale
                // d'ouvertures/fermetures = Popup refermé
                // tout seul, IsDropDownOpen recopié faux
                // par la liaison TwoWay.
                Mouse.Capture(c, CaptureMode.SubTree);
                // Resynchronisation popup (même filet que
                // DatePickerCustom, HORM-09 round 5) :
                // revérifier après la pompe que la Popup
                // est réellement ouverte et connectée.
                c.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(c.ResynchroniserPopup));
                // Échap racine armé dès l'ouverture : voir ArmerEchapRacine.
                c.ArmerEchapRacine();
            }
            else
            {
                c.DesarmerEchapRacine();
                // Relâche de capture à la fermeture : toute capture de notre
                // sous-arbre (contrôle ou appui tenu sur une flèche), pas
                // seulement celle du contrôle — une fermeture programmatique
                // pendant l'appui laissait sinon la capture à la flèche
                // d'une Popup fermée. Une capture frère exemptée n'est
                // jamais touchée (hors sous-arbre).
                c.DesarmerExemptionCapture();
                c.RelacherCaptureNotre();
            }
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedEventArgs(
                    (bool)e.NewValue ? DropDownOpenedEvent : DropDownClosedEvent, c));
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
    private static object CoerceTimeFormat(DependencyObject d, object baseValue)
    {
        string? borne = BornesSecurite.FormatBorne(baseValue as string, "HH:mm");
        return borne ?? baseValue;
    }

    private static void OnTimeFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom c)
        {
            c.SyncText();
            // Lot 5A : plus de reconstruction du template — les
            // sections secondes / millisecondes suivent le
            // format par DataTrigger (template XAML). On
            // rafraîchit leurs textes pour qu'ils soient justes
            // dès qu'une section réapparaît.
            c.RefreshPopup();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom c)
        {
            c.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(c, e.OldValue as string, e.NewValue as string);
        }
    }

    private static void OnWatermarkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom c)
        {
            c.RefreshWatermark();
        }
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom c)
        {
            c.RefreshNeon();
        }
    }

    #endregion

    #region Synchronisation

    /// <summary>
    /// Écrit l'heure dans le champ, au format TimeFormat ("14:30").
    /// Le texte est posé en code, pas bindé : c'est ce qui permet de le
    /// réécrire proprement quand la frappe est invalide (retour à
    /// l'heure actuelle) ou quand le format change.
    /// Le format passe par DateTime (voir le commentaire de la classe) :
    /// "HH:mm" n'existe pas pour TimeSpan, qui n'accepte que "hh".
    /// Un format invalide ne plante pas : on retombe sur "HH:mm".
    /// Une heure hors journée posée en code est d'abord ramenée
    /// dans la journée (DansJournee, modulo 24 h) : DateTime.Today
    /// + TimeSpan.MaxValue levait ArgumentOutOfRangeException, que
    /// le catch FormatException ne couvrait pas.
    /// </summary>
    private void SyncText()
    {
        if (_timeTextBox == null) return;
        string format = string.IsNullOrEmpty(TimeFormat) ? "HH:mm" : TimeFormat;
        _synchronisationTexte = true;
        try
        {
            if (SelectedTime.HasValue)
            {
                DateTime affichage = DateTime.Today.Add(DansJournee(SelectedTime.Value));
                try
                {
                    _timeTextBox.Text = affichage.ToString(format, CultureInfo.InvariantCulture);
                }
                catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
                {
                    _timeTextBox.Text = affichage.ToString("HH:mm", CultureInfo.InvariantCulture);
                }
            }
            else
            {
                _timeTextBox.Text = string.Empty;
            }
        }
        finally
        {
            _synchronisationTexte = false;
        }
        _dernierTexteSynchronise = _timeTextBox.Text;
        _texteModifie = false;
        RefreshWatermark();
    }

    /// <summary>
    /// Ramène une durée dans la journée, modulo 24 h (25 h -> 01:00,
    /// -5 h -> 19:00, TimeSpan.MaxValue -> son heure du jour).
    /// Sert à la coercition de SelectedTime (CoerceSelectedTime),
    /// à l'affichage et aux pas des flèches. Arithmétique en
    /// ticks (long) : aucun débordement, même sur
    /// TimeSpan.MinValue/MaxValue.
    /// </summary>
    private static TimeSpan DansJournee(TimeSpan valeur)
    {
        long ticks = valeur.Ticks % TimeSpan.TicksPerDay;
        if (ticks < 0) ticks += TimeSpan.TicksPerDay;
        return TimeSpan.FromTicks(ticks);
    }

    // Vrai si la durée est une heure du jour : [00:00, 24:00).
    // 24:00 pile est dehors (c'est 00:00 du lendemain).
    private static readonly TimeSpan UnJour = TimeSpan.FromHours(24);

    private static bool EstDansJournee(TimeSpan valeur)
        => valeur >= TimeSpan.Zero && valeur < UnJour;

    /// <summary>
    /// Recale le sélecteur (la Popup) sur l'heure choisie : les
    /// nombres affichés (heures / minutes, et secondes /
    /// millisecondes si le format les contient). Quand rien n'est choisi
    /// (null), la Popup montre 00:00 comme point de départ — c'est
    /// juste l'affichage, SelectedTime reste null tant qu'on ne touche
    /// pas à une flèche. Une heure hors journée est ramenée dans
    /// la journée (DansJournee), comme dans le champ.
    /// </summary>
    private void RefreshPopup()
    {
        if (_hourText == null || _minuteText == null) return;
        // DansJournee : les composantes Hours/Minutes d'une durée
        // négative sont négatives (« -05 » dans la Popup) ; on
        // affiche l'heure du jour, comme le champ.
        TimeSpan time = DansJournee(SelectedTime ?? TimeSpan.Zero);
        _hourText.Text = time.Hours.ToString("00", CultureInfo.InvariantCulture);
        _minuteText.Text = time.Minutes.ToString("00", CultureInfo.InvariantCulture);
        // Secondes / millisecondes : les sections existent toujours
        // dans le template (masquées par trigger quand le format ne
        // les contient pas) : on met leurs textes à jour quand même,
        // ils sont justes dès que la section réapparaît.
        if (_secondText != null)
        {
            _secondText.Text = time.Seconds.ToString("00", CultureInfo.InvariantCulture);
        }
        if (_millisecondText != null)
        {
            _millisecondText.Text = time.Milliseconds.ToString("000", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// Le watermark (texte d'aide) s'affiche seulement quand le champ
    /// est vide et qu'un texte d'aide est défini.
    /// </summary>
    private void RefreshWatermark()
    {
        if (_watermark == null || _timeTextBox == null) return;
        _watermark.Visibility = string.IsNullOrEmpty(_timeTextBox.Text) && !string.IsNullOrEmpty(Watermark)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>
    /// Lit une heure tapée : d'abord le format exact (TimeFormat),
    /// puis quelques formats courants ("H:mm", "HH:mm:ss"...), puis
    /// la forme française "HhMM" ("14h30", v57 C14), puis une
    /// analyse libre en secours.
    /// Le format exact utilise InvariantCulture : le ":" du format
    /// reste ":" quelle que soit la culture (RA10.8).
    /// Un format invalide ne plante pas : TryParseExact retourne
    /// faux, on passe aux secours.
    /// Contrat : vrai seulement pour une heure du jour,
    /// dans [00:00, 24:00). TimeSpan.TryParse accepte « -01:00 » et
    /// « 1.14:30 » (durées hors journée) : un tel résultat est
    /// rejeté ici, sans essayer l'analyse libre ensuite — le
    /// commit le traite comme une frappe invalide (pas de commit,
    /// le champ réaffiche l'heure actuelle, précédent DatePicker).
    /// </summary>
    private bool TryParseTime(string text, out TimeSpan time)
    {
        // Plafond de saisie analysée (v59, Lot 5A) : au-delà de
        // 256 caractères, refus sans analyse (le commit traite
        // la frappe comme invalide et réaffiche l'heure
        // actuelle). Le plafond de frappe du champ (64) borne
        // déjà la saisie et le collage ; cette garde ferme le
        // chemin d'un texte géant posé en code, qui lançait
        // les analyses de secours sur une chaîne énorme. Toute
        // heure légitime est très loin sous la borne.
        if (text == null || text.Length > 256)
        {
            time = TimeSpan.Zero;
            return false;
        }
        // Chiffres natifs (équipe 3, 2026-12-06) : une heure
        // tapée en chiffres arabo-indiens (ar-EG) ou persans
        // (fa-IR) était rejetée par tous les parseurs .NET.
        text = BornesSecurite.NormaliserChiffresNatifs(text, CultureAnalyse());
        string format = string.IsNullOrEmpty(TimeFormat) ? "HH:mm" : TimeFormat;
        string[] formats = { format, "HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss", "HH:mm:ss.fff", "H:mm:ss.fff" };
        foreach (string f in formats)
        {
            try
            {
                if (DateTime.TryParseExact(text, f, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                {
                    time = dt.TimeOfDay;
                    return true;
                }
            }
            catch (FormatException)
            {
                // Format invalide : on essaie le suivant, sans planter.
            }
        }
        if (TryParseHeureFrancaise(text, out time))
        {
            return true;
        }
        if (TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out time))
        {
            // Durée lue, mais hors journée (« -01:00 », « 25:00 »,
            // « 1.14:30 ») : rejetée, pas de secours libre ensuite.
            if (!EstDansJournee(time))
            {
                time = TimeSpan.Zero;
                return false;
            }
            return true;
        }
        if (DateTime.TryParse(text, FormatAnalyse(), DateTimeStyles.None, out DateTime libre))
        {
            time = libre.TimeOfDay;
            return true;
        }
        time = TimeSpan.Zero;
        return false;
    }

    /// <summary>
    /// Lit la forme française « HhMM » : « 14h30 », « 9h05 »,
    /// « 14H30 », « 14h » (minutes à 0), « 14h30s05 » (secondes).
    /// Analyse manuelle plutôt qu'un format TryParseExact : les
    /// bornes (heure 0-23, minutes/secondes 0-59) sont vérifiées
    /// explicitement, donc « 25h00 » et « 14h60 » sont rejetés
    /// . Espaces autour des nombres tolérés
    /// (« 14 h 30 ») ; tout autre texte retourne faux et laisse
    /// les secours de TryParseTime décider.
    /// </summary>
    private static bool TryParseHeureFrancaise(string text, out TimeSpan time)
    {
        time = TimeSpan.Zero;
        string t = text.Trim();
        int hPos = t.IndexOfAny(new[] { 'h', 'H' });
        if (hPos <= 0) return false;
        if (t.IndexOfAny(new[] { 'h', 'H' }, hPos + 1) >= 0) return false;
        if (!int.TryParse(t.Substring(0, hPos).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int heures))
            return false;
        string reste = t.Substring(hPos + 1).Trim();
        int minutes = 0;
        int secondes = 0;
        if (reste.Length > 0)
        {
            int sPos = reste.IndexOfAny(new[] { 's', 'S' });
            string minPart = sPos >= 0 ? reste.Substring(0, sPos).Trim() : reste;
            if (!int.TryParse(minPart, NumberStyles.None, CultureInfo.InvariantCulture, out minutes))
                return false;
            if (sPos >= 0)
            {
                string secPart = reste.Substring(sPos + 1).Trim();
                if (secPart.Length > 0
                    && !int.TryParse(secPart, NumberStyles.None, CultureInfo.InvariantCulture, out secondes))
                    return false;
            }
        }
        if (heures > 23 || minutes > 59 || secondes > 59) return false;
        time = new TimeSpan(heures, minutes, secondes);
        return true;
    }

    // Culture de l'analyse libre (parité DatePicker de
    // base, DateTimeHelper.GetCulture) : la Language
    // héritée quand elle est posée (xml:lang de la
    // fenêtre), sinon la culture du thread. Le format
    // exact, lui, reste invariant (RA10.8).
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
    // à calendrier non grégorien analyse quand même
    // l'heure comme elle s'affiche.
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

    // Le pas des minutes est respecté tel quel : aucun plafond
    // codé en dur. StepMinute travaille modulo la journée, donc
    // un pas de 90 (rendez-vous d'1 h 30) fonctionne ; un pas de
    // 0 laisse les flèches immobiles (choix de l'app) et un pas
    // négatif inverse le sens. Avant la v54, le pas était borné
    // à 1..60 : la propriété n'était pas respectée au-delà.

    /// <summary>
    /// Décale les heures de delta pas (HourStep ; boucle :
    /// 23 + 1 = 00, 00 − 1 = 23). Les minutes, les secondes et
    /// les millisecondes sont conservées : le pas d'heures ne
    /// déborde jamais sur les minutes (modulo 24 sur les
    /// heures seules, asymétrie assumée — seuls les pas des
    /// minutes, des secondes et des millisecondes portent le
    /// report sur l'unité supérieure). Si rien n'est choisi,
    /// on part de 00:00.
    /// </summary>
    private void StepHour(int delta)
    {
        // DansJournee (v57) : un pas depuis une valeur hors
        // journée part de son heure du jour, comme l'affichage.
        TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);
        // long : un pas extrême (int.MaxValue) ne déborde pas.
        long hours = ((current.Hours + (long)delta * HourStep) % 24 + 24) % 24;
        // SetCurrentValue : le pas met à jour la source du Binding
        // TwoWay au lieu de le détruire (RA2.5). Pas de 0 (ou
        // multiple de 24) : la valeur reposée est identique, le
        // DP ne change pas et aucun TimeChanged parasite ne part.
        SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, (int)hours, current.Minutes, current.Seconds, current.Milliseconds));
    }

    /// <summary>
    /// Décale les minutes de delta pas (boucle sur la journée :
    /// 23:59 + 1 min = 00:00). Les secondes et les millisecondes
    /// sont conservées. Si rien n'est choisi, on part de 00:00.
    /// </summary>
    private void StepMinute(int delta)
    {
        TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);
        // long : un pas extrême (int.MaxValue) ne déborde pas.
        long total = current.Hours * 60L + current.Minutes + (long)delta * MinuteStep;
        total = ((total % 1440) + 1440) % 1440;
        SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, (int)(total / 60), (int)(total % 60), current.Seconds, current.Milliseconds));
    }

    // Le pas des millisecondes est respecté tel quel, comme
    // celui des minutes.

    /// <summary>
    /// Décale les secondes de delta pas (SecondStep ; boucle
    /// sur la journée : un pas de 90 traverse les minutes,
    /// comme MinuteStep traverse les heures). Les
    /// millisecondes sont conservées. Si rien n'est choisi,
    /// on part de 00:00.
    /// </summary>
    private void StepSecond(int delta)
    {
        TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);
        // long : un pas extrême (int.MaxValue) ne déborde pas.
        // Composantes entières plutôt que TotalSeconds (double) :
        // aucun arrondi flottant sur les secondes.
        long totalSeconds = current.Hours * 3600L + current.Minutes * 60L + current.Seconds
            + (long)delta * SecondStep;
        totalSeconds = ((totalSeconds % 86400) + 86400) % 86400;
        SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, (int)(totalSeconds / 3600), (int)((totalSeconds / 60) % 60), (int)(totalSeconds % 60), current.Milliseconds));
    }

    /// <summary>
    /// Décale les millisecondes de delta pas (MillisecondStep,
    /// boucle sur la journée). Si rien n'est choisi, on part de 00:00.
    /// </summary>
    private void StepMillisecond(int delta)
    {
        TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);
        long totalMs = current.Ticks / TimeSpan.TicksPerMillisecond + (long)delta * MillisecondStep;
        totalMs = ((totalMs % 86400000) + 86400000) % 86400000;
        SetCurrentValue(SelectedTimeProperty, TimeSpan.FromTicks(totalMs * TimeSpan.TicksPerMillisecond));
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

    #region Badge (pastille, contrat BadgeHelper)

    #region Validation (nouveau v61)

    private static void OnValidationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom control) control.RefreshValidation();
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
    /// <summary>
    /// (Re)pose la pastille badge : texte, couleurs et coin.
    /// Null-guarded (RA6.1) : le badge n'existe qu'une fois le
    /// template appliqué. BadgeText null = pas de badge, vide =
    /// simple point (voir BadgeHelper.UpdateBadge).
    /// </summary>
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
        if (e.Property == LanguageProperty) NommerBoutonsUIA();
        // Se désactiver sélecteur ouvert le referme
        // (re-coercition, parité ComboBox de base).
        if (e.Property == IsEnabledProperty) CoerceValue(IsDropDownOpenProperty);
        // Ancêtre Collapsed : fermer (voir ColorPickerCustom).
        if (e.Property == IsVisibleProperty && !(bool)e.NewValue && IsDropDownOpen)
            SetCurrentValue(IsDropDownOpenProperty, false);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new TimePickerCustomAutomationPeer(this);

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
    // du peer (champ, bouton horloge, boutons pas du
    // sélecteur ouvert).
    internal UIElement? PartieChampUIA => _timeTextBox;
    internal UIElement? PartieBoutonUIA => _clockButton;
    internal UIElement?[] PartiesPasUIA => new UIElement?[]
    {
        _hourUpButton, _hourDownButton, _minuteUpButton, _minuteDownButton,
        _secondUpButton, _secondDownButton, _millisecondUpButton, _millisecondDownButton
    };

    // Accessibilité (UIA, audit 2026-12-05) : les boutons
    // pas et le bouton horloge sont des boutons icône sans
    // contenu texte — sans Name, un lecteur d'écran annonce
    // « bouton » sans dire ce qu'il fait. Nom posé seulement
    // si le template consommateur n'en a pas posé un.
    private void NommerBoutonsUIA()
    {
        // Noms localisés : les libellés français codés en dur
        // partaient tels quels chez un lecteur d'écran anglophone.
        // Le nom est (re)posé seulement s'il est vide ou s'il est
        // une de nos variantes (changement de Language) — un nom
        // posé par le template consommateur gagne.
        Nommer(_clockButton, "TimePicker_ClockButton", "Time picker");
        Nommer(_hourUpButton, "TimePicker_HourUp", "Increase hour");
        Nommer(_hourDownButton, "TimePicker_HourDown", "Decrease hour");
        Nommer(_minuteUpButton, "TimePicker_MinuteUp", "Increase minutes");
        Nommer(_minuteDownButton, "TimePicker_MinuteDown", "Decrease minutes");
        Nommer(_secondUpButton, "TimePicker_SecondUp", "Increase seconds");
        Nommer(_secondDownButton, "TimePicker_SecondDown", "Decrease seconds");
        Nommer(_millisecondUpButton, "TimePicker_MillisecondUp", "Increase milliseconds");
        Nommer(_millisecondDownButton, "TimePicker_MillisecondDown", "Decrease milliseconds");

        void Nommer(Controls.Button? bouton, string cle, string repliAnglais)
        {
            if (bouton == null) return;
            string actuel = AutomationProperties.GetName(bouton);
            if (!string.IsNullOrEmpty(actuel) && !EstNomConnu(cle, repliAnglais, actuel)) return;
            AutomationProperties.SetName(bouton,
                StringTable.Get(cle, repliAnglais, null, Language.IetfLanguageTag));
        }

        static bool EstNomConnu(string cle, string repliAnglais, string nom)
        {
            foreach (string table in new[] { "fr", "en", "de", "es" })
                if (StringTable.Resolve(table, cle, repliAnglais) == nom) return true;
            return false;
        }
    }

    // Accessibilité (UIA) : heure formatée comme le champ
    // (TimeFormat, culture invariante, repli HH:mm) ; vide sans
    // heure. Même chemin que SyncText.
    internal string TexteValeurUIA() => FormaterHeureUIA(SelectedTime);

    private string FormaterHeureUIA(TimeSpan? heure)
    {
        if (!heure.HasValue) return string.Empty;
        string format = string.IsNullOrEmpty(TimeFormat) ? "HH:mm" : TimeFormat;
        DateTime affichage = DateTime.Today.Add(DansJournee(heure.Value));
        try
        {
            return affichage.ToString(format, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
        {
            return affichage.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }

    // Accessibilité (UIA) : même analyse que la frappe (TryParseTime).
    internal bool EssayerAnalyserHeureUIA(string texte, out TimeSpan heure) => TryParseTime(texte, out heure);

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_clockButton != null) _clockButton.Click -= OnButtonClick;
        if (_hourUpButton != null) _hourUpButton.Click -= OnHourUpClick;
        if (_hourDownButton != null) _hourDownButton.Click -= OnHourDownClick;
        if (_minuteUpButton != null) _minuteUpButton.Click -= OnMinuteUpClick;
        if (_minuteDownButton != null) _minuteDownButton.Click -= OnMinuteDownClick;
        if (_secondUpButton != null) _secondUpButton.Click -= OnSecondUpClick;
        if (_secondDownButton != null) _secondDownButton.Click -= OnSecondDownClick;
        if (_millisecondUpButton != null) _millisecondUpButton.Click -= OnMillisecondUpClick;
        if (_millisecondDownButton != null) _millisecondDownButton.Click -= OnMillisecondDownClick;
        if (_timePopup?.Child is UIElement ancienContenuPopup)
        {
            ancienContenuPopup.PreviewKeyDown -= OnPopupPreviewKeyDown;
            ancienContenuPopup.RemoveHandler(Mouse.LostMouseCaptureEvent,
                new MouseEventHandler(PopupChild_LostMouseCapture));
        }
        if (_timeTextBox != null)
        {
            _timeTextBox.LostFocus -= OnTextBoxLostFocus;
            _timeTextBox.RemoveHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(OnTextBoxKeyDown));
            _timeTextBox.RemoveHandler(Keyboard.KeyDownEvent, new KeyEventHandler(OnTextBoxKeyDown));
            _timeTextBox.TextChanged -= OnTextBoxTextChanged;
            CollageTextePlain.Retirer(_timeTextBox);
        }

        // Parties du template XAML : contrat PART_ déclaré par les
        // [TemplatePart] de la classe. Les sections secondes /
        // millisecondes existent toujours (masquées par trigger
        // selon TimeFormat) : leurs parties sont donc toujours
        // retrouvées.
        _timeTextBox = GetTemplateChild("PART_TimeTextBox") as Controls.TextBox;
        UiaHelper.TransmettreNomUia(_timeTextBox);
        _clockButton = GetTemplateChild("PART_ClockButton") as Controls.Button;
        _timePopup = GetTemplateChild("PART_TimePopup") as Popup;
        _watermark = GetTemplateChild("PART_Watermark") as Controls.TextBlock;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        RefreshValidation();
        _hourText = GetTemplateChild("PART_HourText") as Controls.TextBlock;
        _minuteText = GetTemplateChild("PART_MinuteText") as Controls.TextBlock;
        _hourUpButton = GetTemplateChild("PART_HourUpButton") as Controls.Button;
        _hourDownButton = GetTemplateChild("PART_HourDownButton") as Controls.Button;
        _minuteUpButton = GetTemplateChild("PART_MinuteUpButton") as Controls.Button;
        _minuteDownButton = GetTemplateChild("PART_MinuteDownButton") as Controls.Button;
        _secondText = GetTemplateChild("PART_SecondText") as Controls.TextBlock;
        _millisecondText = GetTemplateChild("PART_MillisecondText") as Controls.TextBlock;
        _secondUpButton = GetTemplateChild("PART_SecondUpButton") as Controls.Button;
        _secondDownButton = GetTemplateChild("PART_SecondDownButton") as Controls.Button;
        _millisecondUpButton = GetTemplateChild("PART_MillisecondUpButton") as Controls.Button;
        _millisecondDownButton = GetTemplateChild("PART_MillisecondDownButton") as Controls.Button;

        if (_clockButton != null) _clockButton.Click += OnButtonClick;
        if (_hourUpButton != null) _hourUpButton.Click += OnHourUpClick;
        if (_hourDownButton != null) _hourDownButton.Click += OnHourDownClick;
        if (_minuteUpButton != null) _minuteUpButton.Click += OnMinuteUpClick;
        if (_minuteDownButton != null) _minuteDownButton.Click += OnMinuteDownClick;
        if (_secondUpButton != null) _secondUpButton.Click += OnSecondUpClick;
        if (_secondDownButton != null) _secondDownButton.Click += OnSecondDownClick;
        if (_millisecondUpButton != null) _millisecondUpButton.Click += OnMillisecondUpClick;
        if (_millisecondDownButton != null) _millisecondDownButton.Click += OnMillisecondDownClick;
        if (_timeTextBox != null)
        {
            _timeTextBox.LostFocus += OnTextBoxLostFocus;
            // handledEventsToo : TextBoxBase marque Up/Down comme
            // traités (curseur) avant les handlers d'instance ;
            // un abonnement KeyDown simple ne les reçoit jamais
            // (VAL-12).
            // PreviewKeyDown en plus (correctif 2026-12-04, TPL-12) :
            // la phase tunnel arrive avant la consommation Up/Down de
            // TextBoxBase ; le handler marque Handled, donc le KeyDown
            // jumelé n'est pas levé ensuite (pas de double pas). Le
            // KeyDown direct reste branché pour les levées sans preview.
            _timeTextBox.AddHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(OnTextBoxKeyDown), true);
            _timeTextBox.AddHandler(Keyboard.KeyDownEvent, new KeyEventHandler(OnTextBoxKeyDown), true);
            _timeTextBox.TextChanged += OnTextBoxTextChanged;
            // Dépôt hostile : sonde PreviewDrop partagée
            // (CollageTextePlain).
            CollageTextePlain.ProtegerDepot(_timeTextBox);
        }
        if (_timePopup != null)
        {
            _timePopup.PlacementTarget = this;
            // On se désabonne d'abord (sécurité si le template est
            // réappliqué, RA6.3).
            _timePopup.Opened -= Popup_Opened;
            _timePopup.Closed -= Popup_Closed;
            _timePopup.Opened += Popup_Opened;
            _timePopup.Closed += Popup_Closed;
            if (_timePopup.Child is UIElement contenuPopup)
            {
                contenuPopup.PreviewKeyDown += OnPopupPreviewKeyDown;
                // Recapture après appui tenu : une flèche du sélecteur
                // capture en Element pendant l'appui ; à la relâche, la
                // capture tombe à null et le LostMouseCapture bulle dans
                // l'arbre du Popup, pas jusqu'au contrôle (arbre séparé) —
                // sans ce crochet, le clic extérieur suivant ne fermerait
                // plus. handledEventsToo : la relâche marque l'événement
                // traité.
                contenuPopup.AddHandler(Mouse.LostMouseCaptureEvent,
                    new MouseEventHandler(PopupChild_LostMouseCapture), true);
                _contenuPopupCrochet = contenuPopup;
            }
        }

        AppliquerTemplateBoutonsIcone();

        SyncText();
        RefreshPopup();
        RefreshNeon();

        // Pastille badge : une seule instance, créée une fois puis
        // déplacée sur la grille racine à chaque (ré)application du
        // template.
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        if (_badge.Parent is Controls.Panel previousParent)
        {
            previousParent.Children.Remove(_badge);
        }
        if (GetTemplateChild("PART_FieldGrid") is Controls.Grid rootGrid)
        {
            rootGrid.Children.Add(_badge);
        }
        RefreshBadge();
        NommerBoutonsUIA();
        InvaliderPeerUIA();
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);

        if (IsDropDownOpen)
        {
            // Le sélecteur s'ouvre sur l'heure choisie (ou 00:00 si
            // rien n'est choisi, voir RefreshPopup).
            RefreshPopup();
            // Le focus va à la première flèche : les flèches du clavier
            // et Entrée marchent tout de suite dans la Popup.
            _hourUpButton?.Focus();
        }
    }

    // La Popup doit suivre le TimePicker quand on défile (nouveau
    // v53, P21 : un Popup ne le fait pas tout seul, c'est une fenêtre
    // à part — mécanisme partagé : PopupFollowHelper, Common.cs).
    // On surveille la position tant que le sélecteur est ouvert.
    private void Popup_Opened(object? sender, EventArgs e)
    {
        if (_resyncPopupEnCours) return;
        // Capture posée avant chargement : réessayer à
        // l'ouverture (voir ColorPickerCustom).
        if (IsDropDownOpen && Mouse.Captured == null)
            Mouse.Capture(this, CaptureMode.SubTree);
        // Échap racine : réessayer l'armement à
        // l'ouverture réelle (fenêtre hôte absente au
        // callback DP d'une liste ouverte en XAML).
        ArmerEchapRacine();
        RecrocheterContenuPopup();
        _suiviPopup.DemarrerSuivi();
        // Focus dans le sélecteur à toute ouverture (bouton, code,
        // Binding, UIA) : avant, seule l'ouverture au bouton horloge
        // focalisait la première flèche — une ouverture en code
        // laissait le focus hors de la Popup, flèches et Échap
        // inaccessibles au clavier. Focus différé façon native :
        // synchrone, il échouait fenêtre inactive.
        UiaHelper.FocaliserPopupDiffere(
            Dispatcher, () => _hourUpButton, () => _timePopup?.IsOpen == true);
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        if (_resyncPopupEnCours) return;
        _suiviPopup.ArreterSuivi();
        // Focus orphelin : les boutons de pas vivent dans la Popup
        // (le chemin clavier y pose le focus) ; fermée avec le focus
        // dedans, il retombe à null et la frappe dans le champ
        // devient impossible sans clic. On rend le focus au contrôle
        // dans ce seul cas.
        if (Keyboard.FocusedElement == null && IsEnabled)
        {
            // Le champ d'abord : la frappe et les flèches
            // haut/bas y travaillent tout de suite (le
            // contrôle seul ne reçoit ni l'une ni les
            // autres).
            if (_timeTextBox != null) _timeTextBox.Focus();
            else Focus();
        }
    }

    // Resynchronise la Popup réelle sur IsDropDownOpen
    // (même filet que DatePickerCustom, HORM-09 round 5) :
    // DP ouverte mais Popup fermée ou déconnectée de sa
    // source de présentation = état résiduel — on repose
    // IsOpen pour recréer la fenêtre, la pose
    // IsDropDownOpen=true rouvre donc toujours. DP fermée
    // (fermeture normale, ou fermeture par capture perdue
    // hors sous-arbre) : rien à faire.
    // Resync en cours : Popup_Closed/Opened ne doivent
    // pas appliquer leurs effets pendant la bascule.
    private bool _resyncPopupEnCours;

    private void ResynchroniserPopup()
    {
        if (!IsDropDownOpen || _timePopup == null) return;
        bool connectee = _timePopup.Child != null
            && PresentationSource.FromVisual(_timePopup.Child) != null;
        if (_timePopup.IsOpen && connectee) return;
        // Bascule sans battement DP : voir ColorPickerCustom —
        // délier, basculer IsOpen, relier ; IsDropDownOpen ne bouge
        // pas, aucun événement parasite.
        _resyncPopupEnCours = true;
        try
        {
            System.Windows.Data.BindingBase? liaison =
                System.Windows.Data.BindingOperations.GetBinding(_timePopup, Popup.IsOpenProperty);
            if (liaison != null)
                System.Windows.Data.BindingOperations.ClearBinding(_timePopup, Popup.IsOpenProperty);
            _timePopup.IsOpen = false;
            _timePopup.IsOpen = true;
            if (liaison != null)
                System.Windows.Data.BindingOperations.SetBinding(_timePopup, Popup.IsOpenProperty, liaison);
        }
        finally { _resyncPopupEnCours = false; }
    }

    // Capture perdue ou déplacée pendant l'ouverture
    // (parité ComboBox.OnLostMouseCapture, sources WPF ;
    // triage run 0f2d321 ; re-vérification 2026-12-06) :
    // discrimination sur l'état courant de la capture,
    // idempotente, partagée par le contrôle et le
    // contenu du Popup :
    // - capture tombée à null, souris encore sur notre
    //   fenêtre et contrôle connecté -> recapture (le
    //   natif teste GetCapture()==0 ; DirectlyOver non
    //   null est l'équivalent public) ; sinon fermeture
    //   (déconnexion comprise : recapturer un contrôle
    //   retiré de l'arbre échouait en silence et
    //   laissait la DP ouverte jusqu'au Unloaded) ;
    // - capture dans notre sous-arbre (flèches du
    //   sélecteur, champ en sélection)
    //   -> on reste ouvert ;
    // - capture prise par un Popup frère ouvert de la
    //   même fenêtre (ouverture programmatique
    //   simultanée, HORM-09) -> exemption + réarmement
    //   (ArmerExemptionCapture) : fermer ici rendait la
    //   phase simultanée impossible dès que le frère
    //   capturait après nous, et le vol pendant un drag
    //   (capture au Thumb) ne fermait pas du tout —
    //   Popup orphelin sans capture (l'ancien
    //   PopupChild_LostMouseCapture ignorait toute
    //   capture non nulle) ;
    // - capture hors de tout Popup -> fermeture.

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
            || (_timePopup?.Child is UIElement contenuEchap && contenuEchap.IsKeyboardFocusWithin);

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
            $"TimePickerCustom : {branche} ; capture={Mouse.Captured?.GetType().Name ?? "null"}"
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
                && !(_timePopup?.Child is UIElement contenuPropre && contenuPropre.IsKeyboardFocusWithin)
                && PopupFocusHelper.FocusDansPopupFrere(focusFrere, this))
            {
                DiagCaptureBranche("capture null: exemption focus frere");
                ArmerExemptionCapture(focusFrere);
            }
            // Fenêtre active exigée : DirectlyOver non nul vaut aussi
            // souris sur une boîte modale ou fenêtre inactive (Alt+Tab)
            // — recapturer là gardait la Popup ouverte derrière la
            // modale.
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

    // Capture relâchée ou volée dans le contenu du Popup (fin de
    // drag, relâche, vol par un frère pendant le drag) : même
    // discrimination que le contrôle, branchée sur le contenu
    // parce que le LostMouseCapture du Thumb bulle dans l'arbre
    // du Popup sans atteindre le contrôle.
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
    // Rebranchement du crochet capture sur le contenu courant :
    // le crochet n'était branché qu'à OnApplyTemplate — un
    // remplacement runtime de Popup.Child (template
    // consommateur) laissait la relâche de drag sans recapture,
    // Popup coincée ouverte.
    private UIElement? _contenuPopupCrochet;

    private void RecrocheterContenuPopup()
    {
        UIElement? enfant = _timePopup?.Child as UIElement;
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
    // déjà fermé (un Popup frère empilé au-dessus de
    // nous s'est fermé après notre fermeture
    // programmatique) : relâcher tout de suite, sinon
    // le prochain clic extérieur est avalé par un
    // contrôle fermé qui tient la capture.
    /// <inheritdoc/>
    protected override void OnGotMouseCapture(MouseEventArgs e)
    {
        base.OnGotMouseCapture(e);
        if (!IsDropDownOpen && ALaCapture()) Mouse.Capture(null);
    }

    // Relâche la capture si elle est tenue par notre
    // sous-arbre (contrôle, champ, contenu du Popup).
    private void RelacherCaptureNotre()
    {
        IInputElement? capture = Mouse.Captured;
        if (capture != null && EstDescendantCapture(capture as DependencyObject))
            Mouse.Capture(null);
    }

    // Réarmement après exemption capture (miroir souris
    // de PopupFocusHelper.RearmerApresExemption) : on
    // surveille Got/LostMouseCapture à la racine de la
    // fenêtre hôte (les changements de capture du
    // contenu principal y bullent) et la fermeture du
    // Popup frère attribué (une relâche dans son
    // contenu ne bulle qu'à son PopupRoot). Chaque
    // signal relance TraiterCapturePerdue, qui tranche
    // sur l'état courant : recapture, maintien de
    // l'exemption ou fermeture.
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
                DispatcherPriority.Background,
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
                    DispatcherPriority.Background,
                    new Action(() => { if (_captureExemptee) TraiterCapturePerdue(); }));
        }
    }

    // La capture est-elle tenue par un Popup frère
    // ouvert de la même fenêtre hôte ? Deux formes :
    // contenu d'un Popup frère (racine PopupRoot), ou
    // propriétaire d'un Popup frère ouvert (contrôle
    // dropdown frère tenant sa capture SubTree, ou son
    // champ en drag de sélection). Un Popup non
    // attribuable garde l'exemption (parité
    // PopupFocusHelper).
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
                if (ReferenceEquals(frere, _timePopup)) return false;
                // Exemption entre fenêtres (HORM-02) : la capture souris est
                // globale au thread — exiger la même fenêtre fermait le
                // premier popup dès qu'un frère d'une autre fenêtre
                // capturait. Épisode vivant exigé : le contenu d'un frère
                // déjà fermé par son DP n'exempte plus — le réarmement
                // tranche alors sur l'état courant.
                return PopupFocusHelper.EpisodeFrereVivant(frere, this);
            }
        }
        return PopupFrereDuProprietaire(noeud) != null;
    }

    // Popup frère ouvert du propriétaire de la capture :
    // remontée des ancêtres du nœud capturé (arrêt avant
    // la fenêtre) ; un ancêtre ne compte comme
    // propriétaire que s'il contient un Popup ouvert
    // dont il est le parent de template (TemplatedParent)
    // ou la cible de placement. Sans cette attribution,
    // un conteneur commun (le panneau qui héberge les
    // deux frères) « trouvait » le Popup frère pour une
    // capture posée sur un témoin extérieur — les deux
    // frères restaient ouverts capture hors Popup.
    private Popup? PopupFrereDuProprietaire(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        // Remontée jusqu'à la racine : la borne 32 classait une
        // capture frère en « extérieur » dans un template
        // consommateur profond (fermeture pendant une ouverture
        // simultanée). Arbre acyclique : borne de sécurité large
        // seulement.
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
                && !ReferenceEquals(popup, _timePopup)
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

    // Fenêtre hôte par remontée PlacementTarget (même
    // logique que PopupFocusHelper, Popups.cs :
    // Window.GetWindow s'arrête à PopupRoot).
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

    // Clic extérieur capturé (parité ComboBox.OnMouse-
    // ButtonDown, sources WPF) : capturé par nous et
    // OriginalSource == le contrôle lui-même (clic hors
    // bouton horloge et hors sélecteur, redirigé vers le
    // contrôle par la capture) -> ferme. Le clic sur le
    // bouton horloge bascule par OnButtonClick.
    /// <inheritdoc/>
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (IsDropDownOpen && ALaCapture()
            && ReferenceEquals(e.OriginalSource, this))
            SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private bool ALaCapture() => ReferenceEquals(Mouse.Captured, this);

    // Descendant au sens capture (parité MenuBase.
    // IsDescendant, sources WPF) : contenu du Popup
    // (arbre visuel séparé, PopupRoot est interne à WPF)
    // ou remontée visuelle/logique jusqu'au contrôle.
    private bool EstDescendantCapture(DependencyObject? noeud)
    {
        if (noeud == null) return false;
        if (_timePopup?.Child is Visual contenu && noeud is Visual visuel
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

    // Échap et Tab dans le sélecteur : les touches dans un Popup
    // ne remontent pas jusqu'au contrôle (fenêtre séparée), on
    // écoute en PreviewKeyDown sur le contenu. Échap ferme et
    // rend le focus au champ (avant : Échap ne faisait rien, le
    // clavier seul ne pouvait pas refermer). Tab ferme et sort
    // du contrôle (parité ComboBox) : sans lui, Tab déplace le
    // focus hors de la Popup mais la laisse ouverte, capture
    // souris engagée.
    private void OnPopupPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _timeTextBox?.Focus();
            SetCurrentValue(IsDropDownOpenProperty, false);
            _timeTextBox?.Focus();
        }
        else if (e.Key == Key.Tab)
        {
            e.Handled = true;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
            {
                _timeTextBox?.Focus();
                SetCurrentValue(IsDropDownOpenProperty, false);
                _timeTextBox?.MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous));
            }
            else
            {
                _clockButton?.Focus();
                SetCurrentValue(IsDropDownOpenProperty, false);
                _clockButton?.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            }
        }
    }

    private void OnHourUpClick(object sender, RoutedEventArgs e)
    {
        StepHour(1);
    }

    private void OnHourDownClick(object sender, RoutedEventArgs e)
    {
        StepHour(-1);
    }

    private void OnMinuteUpClick(object sender, RoutedEventArgs e)
    {
        StepMinute(1);
    }

    private void OnMinuteDownClick(object sender, RoutedEventArgs e)
    {
        StepMinute(-1);
    }

    private void OnSecondUpClick(object sender, RoutedEventArgs e)
    {
        StepSecond(1);
    }

    private void OnSecondDownClick(object sender, RoutedEventArgs e)
    {
        StepSecond(-1);
    }

    private void OnMillisecondUpClick(object sender, RoutedEventArgs e)
    {
        StepMillisecond(1);
    }

    private void OnMillisecondDownClick(object sender, RoutedEventArgs e)
    {
        StepMillisecond(-1);
    }

    // Valide le texte tapé dans le champ (Entrée ou perte de focus) :
    //   - champ vide  -> l'heure est EFFACÉE (SelectedTime = null) ;
    //   - heure lisible -> elle devient SelectedTime (TryParseTime
    //     garantit [00:00, 24:00) : « 25:00 » est rejeté ici,
    //     v57 C10) ;
    //   - sinon        -> la frappe invalide est jetée : on remet le
    //     texte de l'heure actuellement choisie (celle de
    //     SelectedTime, pas 00:00).
    // SyncText() à la fin reformate le champ avec TimeFormat même quand
    // l'heure n'a pas changé (ex. : « 9:05 » -> « 09:05 »).
    private void CommitText()
    {
        if (_timeTextBox == null) return;
        // Texte non modifié : aucun commit (v59 round 4, RA5.8
        // avec DatePickerCustom VAL-11) — le texte intact se
        // reformate, il ne réécrit pas SelectedTime.
        if (!_texteModifie || _timeTextBox.Text == _dernierTexteSynchronise)
        {
            SyncText();
            return;
        }
        if (string.IsNullOrWhiteSpace(_timeTextBox.Text))
        {
            SetCurrentValue(SelectedTimeProperty, null);
        }
        else if (TryParseTime(_timeTextBox.Text, out TimeSpan time))
        {
            SetCurrentValue(SelectedTimeProperty, time);
        }
        SyncText();
    }

    // Heure tapée : validée quand on quitte le champ (voir CommitText).
    private void OnTextBoxLostFocus(object sender, RoutedEventArgs e)
    {
        CommitText();
    }

    // Entrée = valider l'heure tapée (pareil que quand on quitte le
    // champ, voir CommitText). Flèche haut / bas = + / − un pas de
    // minutes (MinuteStep). Branché avec handledEventsToo : en
    // KeyDown simple, le handler de classe de TextBoxBase consomme
    // Up/Down pour le curseur et marque l'événement traité avant
    // les handlers d'instance (VAL-12) ; le curseur d'un champ
    // monoligne ne bouge pas visiblement (pas de double pas, RA4.3).
    // Arrêt Tab unique : le contrôle
    // est le seul arrêt (champ IsTabStop faux, bouton
    // horloge non focalisable dans le template) ; le focus
    // est transféré au champ (même patron que
    // NumericUpDownCustom). Avant : trois arrêts.
    /// <summary>OnGotFocus(RoutedEventArgs).</summary>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        if (e.OriginalSource == this
            && _timeTextBox != null && !_timeTextBox.IsKeyboardFocused)
            _timeTextBox.Focus();
    }

    private void OnTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (_timeTextBox == null) return;
        // Échap sélecteur ouvert : le focus peut revenir au champ
        // pendant l'ouverture (clic dans le champ, la capture
        // SubTree laisse le sous-arbre cliquable) — sans ce
        // branchement, Échap ne fermait plus rien depuis le champ
        // (seul le contenu du Popup écoutait Échap). Ferme sans
        // valider la frappe (Entrée/perte de focus valident, comme
        // avant).
        if (e.Key == Key.Escape && IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            e.Handled = true;
            return;
        }
        // Alt+Bas : ouvrir/fermer le sélecteur (parité
        // ComboBox / DatePicker de base). Alt+Bas arrive
        // en Key.System / SystemKey=Down.
        if (e.Key == Key.System && e.SystemKey == Key.Down
            && (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
        }
        // F4 : bascule le sélecteur (équipe 3, 2026-12-06,
        // parité de base) — le bouton horloge n'est plus un
        // arrêt Tab.
        else if (e.Key == Key.F4
            && (Keyboard.Modifiers & ModifierKeys.Alt) == 0)
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            CommitText();
            e.Handled = true;
        }
        else if (e.Key == Key.Up)
        {
            StepMinute(1);
            e.Handled = true;
        }
        else if (e.Key == Key.Down)
        {
            StepMinute(-1);
            e.Handled = true;
        }
    }

    // Clavier sur le contrôle hors champ texte (bouton
    // horloge focalisé, contrôle focalisé par code) —
    // re-vérification 2026-12-06 : aucun OnKeyDown
    // n'existait, Échap sélecteur ouvert ne fermait
    // rien depuis le bouton horloge. Le champ texte
    // garde son chemin (OnTextBoxKeyDown en Preview,
    // Handled : ce OnKeyDown ne le rejoue pas). Espace
    // et Entrée ne ouvrent que depuis le contrôle
    // lui-même : depuis le champ, Espace tape et Entrée
    // valide (jamais d'ouverture parasite).
    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.System && e.SystemKey == Key.Down
            && (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
        }
        else if (IsDropDownOpen && e.Key == Key.Escape)
        {
            e.Handled = true;
            _timeTextBox?.Focus();
            SetCurrentValue(IsDropDownOpenProperty, false);
            _timeTextBox?.Focus();
        }
        else if (!IsDropDownOpen && e.Key == Key.Down
            && !EstDansChampTexte(e.OriginalSource as DependencyObject))
        {
            SetCurrentValue(IsDropDownOpenProperty, true);
            e.Handled = true;
        }
        else if (!IsDropDownOpen && (e.Key == Key.Enter || e.Key == Key.Space)
            && ReferenceEquals(e.OriginalSource, this))
        {
            SetCurrentValue(IsDropDownOpenProperty, true);
            e.Handled = true;
        }
    }

    private bool EstDansChampTexte(DependencyObject? noeud)
    {
        while (noeud != null)
        {
            if (ReferenceEquals(noeud, _timeTextBox)) return true;
            noeud = VisualTreeHelper.GetParent(noeud)
                ?? LogicalTreeHelper.GetParent(noeud);
        }
        return false;
    }

    // Le watermark suit le contenu du champ en direct (il réapparaît
    // dès qu'on efface tout, sans attendre de quitter le champ).
    private void OnTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_synchronisationTexte) _texteModifie = true;
        RefreshWatermark();
    }

    // Voile de survol du bouton horloge quand
    // ClockButtonHoverBackground vaut null : le même voile gris
    // qu'avant (12 % noir), pour ne pas changer le look par
    // défaut (RA5.1 / RA3.6.c).
    private static readonly Brush DefaultClockButtonHoverBackground =
        PinceauHelper.Gele(Color.FromArgb(0x1F, 0x00, 0x00, 0x00));

    /// <summary>
    /// Template des boutons du contrôle (bouton horloge + flèches
    /// de la Popup) : fond transparent, léger voile gris au survol
    /// (comme le bouton œil). Le contenu (l'icône horloge ou la
    /// flèche ▲ / ▼) est affiché par le ContentPresenter.
    /// Coins arrondis : ButtonCornerRadius (nouveau v53, P21 — le
    /// bouton était carré) ; fond de survol : ClockButtonHoverBackground
    /// , ou le voile gris d'avant si non défini.
    /// Méthode d'instance (comme le template du bouton du champ du
    /// ComboBoxCustom) : les bindings ont besoin de CE contrôle-ci
    /// (Source = this — le TemplatedParent de ce template est le
    /// Button, qui n'a ni ButtonCornerRadius ni
    /// ClockButtonHoverBackground).
    /// Gardé en code au lot 5A (précédent Pagination / ComboBox) :
    /// les flèches vivent dans un Popup, dont la frontière bloque
    /// AncestorType — un template XAML en ressource ne pourrait
    /// pas atteindre ButtonCornerRadius / ClockButtonHoverBackground
    /// depuis la Popup. Posé dans OnApplyTemplate
    /// (AppliquerTemplateBoutonsIcone), seulement si le template
    /// consommateur n'a pas posé le sien.
    /// </summary>
    /// <summary>
    /// Pose le template des boutons (horloge + flèches) sur les
    /// boutons du template appliqué. Un seul
    /// template partagé, construit à la demande. Garde sur la
    /// source de valeur (patron ComboBox lot 4B) : un template
    /// posé par le template consommateur (valeur locale ou du
    /// template parent) n'est pas écrasé — avant la conversion,
    /// seul le template par défaut imposait le nôtre.
    /// </summary>
    private void AppliquerTemplateBoutonsIcone()
    {
        Controls.ControlTemplate? templateIcone = null;
        foreach (Controls.Button? bouton in new[]
        {
            _clockButton, _hourUpButton, _hourDownButton,
            _minuteUpButton, _minuteDownButton,
            _secondUpButton, _secondDownButton,
            _millisecondUpButton, _millisecondDownButton
        })
        {
            if (bouton == null) continue;
            BaseValueSource source = DependencyPropertyHelper
                .GetValueSource(bouton, Controls.Control.TemplateProperty).BaseValueSource;
            if (source == BaseValueSource.Local
                || source == BaseValueSource.ParentTemplate)
                continue;
            templateIcone ??= BuildIconButtonTemplate();
            bouton.Template = templateIcone;
        }
    }

    private Controls.ControlTemplate BuildIconButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "PART_IconButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
        border.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(ButtonCornerRadius)) { Source = this });

        // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
        // TimePickerCustom n'a pas de propriété Content (c'est le
        // Button, le TemplatedParent de ce template, qui l'a).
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

        // Survol : fond ClockButtonHoverBackground, ou le voile gris
        // d'avant si non défini (nouveau v53, P21 — FirstNonNullBrushConverter
        // = premier Brush non nul, comme FocusedBorderBrush).
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        MultiBinding hoverBinding = new() { Converter = new FirstNonNullBrushConverter() };
        hoverBinding.Bindings.Add(new WPF.Data.Binding(nameof(ClockButtonHoverBackground)) { Source = this });
        hoverBinding.Bindings.Add(new WPF.Data.Binding { Source = DefaultClockButtonHoverBackground });
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "PART_IconButtonBorder",
            Value = hoverBinding
        });
        template.Triggers.Add(hoverTrigger);

        return template;
    }

    /// <summary>
    /// Largeur désirée : si le conteneur ne donne pas de largeur (Canvas,
    /// colonne Auto, StackPanel...), la largeur désirée serait celle du
    /// texte tapé et le champ grandirait avec. On plafonne à MinWidth
    /// (120 par défaut) : le champ garde sa taille, comme un champ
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
            size.Width = BornesSecurite.TailleLayout(MinWidth, 120.0);
        }
        return size;
    }

    #endregion
}

/// <summary>
/// Vrai si le format d'heure contient le fragment demandé
/// (paramètre : "ss" pour les secondes, "fff" pour les
/// millisecondes). Sert aux DataTrigger du template XAML qui
/// montrent les sections secondes / millisecondes du sélecteur
/// selon TimeFormat (v59, lot 5A : remplace la reconstruction
/// du template à chaque changement de format).
/// Détection Contains ordinale, exactement comme l'ancien
/// code : un format contenant le fragment dans un littéral
/// entre apostrophes montre aussi la section, et "ff" seul
/// (centièmes) ne montre pas les millisecondes. Format null
/// ou paramètre absent = faux (sections masquées).
/// </summary>
public sealed class TimeFormatContainsConverter : IValueConverter
{
    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is string format && parameter is string fragment
           && fragment.Length > 0
           && Compat.Contient(format, fragment, StringComparison.Ordinal);

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="TimePickerCustom"/> :
/// motif ExpandCollapse (ouverture du sélecteur) et motif Value
/// (heure au format TimeFormat, culture invariante). SetValue
/// passe par la même analyse que la frappe ; une valeur vide
/// efface l'heure.
/// </summary>
public class TimePickerCustomAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>Crée le peer pour le TimePicker donné.</summary>
    public TimePickerCustomAutomationPeer(TimePickerCustom owner) : base(owner)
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
        try { texte = (Owner as TimePickerCustom)?.BadgeText; }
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

    private TimePickerCustom Controle => (TimePickerCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TimePickerCustom);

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
        if (string.IsNullOrEmpty(aide) && Owner is TimePickerCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Enfants réels : le champ de frappe et le bouton horloge
        // toujours, les boutons pas visibles quand le sélecteur est
        // ouvert (leurs peers portent Invoke et leur Name dit
        // l'action). Sans eux, le focus clavier atterrissait sur des
        // peers orphelins sans étiquette.
        var enfants = new List<AutomationPeer>();
        AjouterEnfant(enfants, Controle.PartieChampUIA);
        AjouterEnfant(enfants, Controle.PartieBoutonUIA);
        if (Controle.IsDropDownOpen)
            foreach (UIElement? pas in Controle.PartiesPasUIA)
                if (pas is FrameworkElement visible && visible.Visibility == Visibility.Visible)
                    AjouterEnfant(enfants, pas);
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
        Controle.SetCurrentValue(TimePickerCustom.IsDropDownOpenProperty, true);
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.SetCurrentValue(TimePickerCustom.IsDropDownOpenProperty, false);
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
        // effaçait l'heure en silence (parité
        // TextBoxAutomationPeer.SetValue).
        Compat.ThrowIfNull(value);
        if (string.IsNullOrWhiteSpace(value))
        {
            Controle.SetCurrentValue(TimePickerCustom.SelectedTimeProperty, null);
            return;
        }
        if (Controle.EssayerAnalyserHeureUIA(value, out TimeSpan heure))
        {
            // SetCurrentValue : un Binding TwoWay sur
            // SelectedTime survit à l'écriture UIA.
            Controle.SetCurrentValue(TimePickerCustom.SelectedTimeProperty, heure);
            return;
        }
        throw new ArgumentException("Heure invalide.", nameof(value));
    }
}
