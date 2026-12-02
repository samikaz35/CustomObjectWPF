// CustomObjectWPF — TimePickerCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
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
/// Champ d'heure dans le style de la librairie : un TextBox (l'heure
/// tapée ou affichée, au format TimeFormat) + un bouton avec une
/// icône horloge qui ouvre un sélecteur d'heure (Popup) avec des
/// flèches + / − pour les heures et les minutes — et pour les secondes
/// et les millisecondes quand le format les contient ("ss", "fff").
/// L'icône est dessinée
/// en code (formes WPF) : sa couleur se change avec ClockIconColor
/// (null = Foreground).
/// SelectedTime = l'heure choisie (null = rien, bindable dans les
/// deux sens) ; DropDownOpened / DropDownClosed (nouveau v56)
/// signalent l'ouverture et la fermeture du sélecteur, comme le
/// ComboBox de WPF ; TimeFormat = le format d'affichage (défaut "HH:mm",
/// 24 h) ; Watermark = le texte d'aide quand le champ est vide ;
/// MinuteStep = le pas des flèches des minutes (défaut 1).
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
///     dans [00:00, 24:00) (v57, C10) ;
///   - sinon        -> la frappe invalide est jetée : on remet le
///     texte de l'heure actuellement choisie (celle de SelectedTime,
///     pas 00:00).
/// La Popup suit le format : "HH:mm" n'offre que heures et minutes,
/// "HH:mm:ss" ajoute une colonne secondes, "HH:mm:ss.fff" ajoute
/// aussi une colonne millisecondes (pas de 100 ms par défaut, voir
/// MillisecondStep). Le format est re-détecté à chaque changement de
/// TimeFormat et le sélecteur est reconstruit. Le texte du sélecteur
/// prend PopupForeground (null = Foreground).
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
/// </summary>
public class TimePickerCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// L'heure choisie (null = rien). Bindable dans les deux sens.
    /// Heure du jour, dans [00:00, 24:00) : une saisie tapée hors
    /// journée est rejetée (voir TryParseTime). Une valeur hors
    /// journée posée en code ou par Binding n'est pas réécrite,
    /// mais l'affichage la ramène dans la journée (modulo 24 h :
    /// 25 h s'affiche 01:00, TimeSpan.MaxValue ne plante plus,
    /// v57 C10/C11b).
    /// </summary>
    public static readonly DependencyProperty SelectedTimeProperty =
        DependencyProperty.Register(
            nameof(SelectedTime),
            typeof(TimeSpan?),
            typeof(TimePickerCustom),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedTimeChanged));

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
            new PropertyMetadata("HH:mm", OnTimeFormatChanged));

    /// <summary>
    /// Texte affiché quand le champ est vide (ex. "Choisir une heure...").
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(TimePickerCustom),
            new PropertyMetadata(string.Empty, OnWatermarkChanged));

    /// <summary>
    /// Couleur du Watermark. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    /// <summary>
    /// Coins arrondis du champ (et du cadre de la Popup).
    /// 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(TimePickerCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond du champ quand la souris est dessus (nouveau v53, P21).
    /// null (défaut) = garde Background (RA5.1 : défaut neutre, le
    /// champ garde son fond tant qu'on n'a rien demandé d'autre —
    /// comme HoverBackground du ButtonCustom / FilePickerCustom).
    /// </summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HoverBackground),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null));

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
            new PropertyMetadata(null));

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
            new PropertyMetadata(null));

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
            new PropertyMetadata(new CornerRadius(6)));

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
            new PropertyMetadata(null));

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
            new PropertyMetadata(null));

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
                OnIsDropDownOpenChanged));

    /// <summary>
    /// Le pas des flèches des minutes, en minutes (1 = une minute à
    /// la fois, 15 = par quarts d'heure — pratique pour un
    /// rendez-vous). Défaut : 1. Borné à 1..60 au moment de
    /// l'utilisation (une valeur hors bornes est ramenée dans
    /// l'intervalle, sans planter).
    /// </summary>
    public static readonly DependencyProperty MinuteStepProperty =
        DependencyProperty.Register(
            nameof(MinuteStep),
            typeof(int),
            typeof(TimePickerCustom),
            new PropertyMetadata(1));

    /// <summary>
    /// Le pas des flèches des millisecondes, en millisecondes
    /// (100 = un dixième de seconde à la fois). Défaut : 100.
    /// Borné à 1..1000 au moment de l'utilisation. Ne sert que si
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
            new PropertyMetadata(null));

    /// <summary>
    /// Texte de la pastille badge (ex. : "3"). null (défaut) = pas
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
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(TimePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(TimePickerCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));


    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(TimePickerCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(TimePickerCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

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

    public event RoutedPropertyChangedEventHandler<TimeSpan?> TimeChanged
    {
        add => AddHandler(TimeChangedEvent, value);
        remove => RemoveHandler(TimeChangedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le sélecteur d'heure s'ouvre
    /// (IsDropDownOpen passe à vrai), comme le ComboBox de WPF
    /// (nouveau v56).
    /// En XAML : DropDownOpened="MonHeure_DropDownOpened".
    /// </summary>
    public static readonly RoutedEvent DropDownOpenedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownOpened),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(TimePickerCustom));

    public event RoutedEventHandler DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le sélecteur d'heure se ferme
    /// (IsDropDownOpen passe à faux : bouton horloge, clic
    /// extérieur, code ou Binding), comme le ComboBox de WPF
    /// (nouveau v56). C'est le bon moment pour sauvegarder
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

    public event RoutedEventHandler DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    #endregion

    #region Propriétés

    public TimeSpan? SelectedTime
    {
        get => (TimeSpan?)GetValue(SelectedTimeProperty);
        set => SetValue(SelectedTimeProperty, value);
    }

    public string TimeFormat
    {
        get => (string)GetValue(TimeFormatProperty);
        set => SetValue(TimeFormatProperty, value);
    }

    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    public Brush? HoverBackground
    {
        get => (Brush?)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    public Brush? HoverBorderBrush
    {
        get => (Brush?)GetValue(HoverBorderBrushProperty);
        set => SetValue(HoverBorderBrushProperty, value);
    }

    public Brush? ClockButtonHoverBackground
    {
        get => (Brush?)GetValue(ClockButtonHoverBackgroundProperty);
        set => SetValue(ClockButtonHoverBackgroundProperty, value);
    }

    public CornerRadius ButtonCornerRadius
    {
        get => (CornerRadius)GetValue(ButtonCornerRadiusProperty);
        set => SetValue(ButtonCornerRadiusProperty, value);
    }

    public Brush ClockIconColor
    {
        get => (Brush)GetValue(ClockIconColorProperty);
        set => SetValue(ClockIconColorProperty, value);
    }

    public Brush PopupBackground
    {
        get => (Brush)GetValue(PopupBackgroundProperty);
        set => SetValue(PopupBackgroundProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public int MinuteStep
    {
        get => (int)GetValue(MinuteStepProperty);
        set => SetValue(MinuteStepProperty, value);
    }

    public int MillisecondStep
    {
        get => (int)GetValue(MillisecondStepProperty);
        set => SetValue(MillisecondStepProperty, value);
    }

    public Brush PopupForeground
    {
        get => (Brush)GetValue(PopupForegroundProperty);
        set => SetValue(PopupForegroundProperty, value);
    }

    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure de la pastille. null par defaut = blanc.
    /// </summary>
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>
    /// Épaisseur de la bordure de la pastille. Defaut : 2.
    /// </summary>
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    #endregion

    #region Champs

    private Controls.TextBox? _timeTextBox;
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

    // Dernière position du contrôle à l'écran (pour faire suivre la
    // Popup quand on défile, nouveau v53, P21 — même principe que
    // ComboBoxCustom).
    private Point _dernierePosition;

    #endregion

    #region Constructeur

    public TimePickerCustom()
    {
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

        // Retrait du parent sélecteur ouvert (v58, VIE-02) : on
        // ferme proprement au déchargement (voir
        // OnUnloadedFermerPopup). Branché ici, une fois : le
        // template reconstruit (TimeFormat) ne le débranche pas.
        Unloaded += OnUnloadedFermerPopup;

        Template = BuildTemplate();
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
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedPropertyChangedEventArgs<TimeSpan?>(
                    (TimeSpan?)e.OldValue, (TimeSpan?)e.NewValue, TimeChangedEvent));
            }
        }
    }

    // Ouverture / fermeture du sélecteur (nouveau v56) : même
    // patron que ComboBoxCustom / DatePickerCustom — le callback
    // du DP est le seul endroit qui lève DropDownOpened /
    // DropDownClosed, donc tous les chemins (bouton horloge, code,
    // Binding, clic extérieur qui referme le Popup via le binding
    // TwoWay) sont couverts, sans doublon.
    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom c)
        {
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedEventArgs(
                    (bool)e.NewValue ? DropDownOpenedEvent : DropDownClosedEvent, c));
            }
        }
    }

    private static void OnTimeFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom c)
        {
            c.SyncText();
            c.RebuildTemplate();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom c)
        {
            c.RefreshBadge();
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

    /// <summary>
    /// Reconstruit le template (donc le sélecteur) quand le format
    /// change : les colonnes secondes / millisecondes apparaissent
    /// ou disparaissent selon que TimeFormat contient "ss" / "fff".
    /// Le nouveau template est appliqué par OnApplyTemplate, qui
    /// retrouve les parties et ré-abonne les événements (RA6.3) ;
    /// la pastille badge est reposée sur la nouvelle grille racine.
    /// </summary>
    private void RebuildTemplate()
    {
        Template = BuildTemplate();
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
    /// le catch FormatException ne couvrait pas (v57, C11b).
    /// </summary>
    private void SyncText()
    {
        if (_timeTextBox == null) return;
        string format = string.IsNullOrEmpty(TimeFormat) ? "HH:mm" : TimeFormat;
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
        RefreshWatermark();
    }

    /// <summary>
    /// Ramène une durée dans la journée, modulo 24 h (25 h -> 01:00,
    /// -5 h -> 19:00, TimeSpan.MaxValue -> son heure du jour).
    /// Sert à l'affichage et aux pas des flèches : SelectedTime
    /// lui-même n'est pas réécrit, seul le rendu est borné
    /// (v57, C10/C11b). Arithmétique en ticks (long) : aucun
    /// débordement, même sur TimeSpan.MinValue/MaxValue.
    /// </summary>
    private static TimeSpan DansJournee(TimeSpan valeur)
    {
        long ticks = valeur.Ticks % TimeSpan.TicksPerDay;
        if (ticks < 0) ticks += TimeSpan.TicksPerDay;
        return TimeSpan.FromTicks(ticks);
    }

    // Vrai si la durée est une heure du jour : [00:00, 24:00).
    // 24:00 pile est dehors (c'est 00:00 du lendemain).
    private static bool EstDansJournee(TimeSpan valeur)
        => valeur >= TimeSpan.Zero && valeur < TimeSpan.FromHours(24);

    /// <summary>
    /// Recale le sélecteur (la Popup) sur l'heure choisie : les
    /// nombres affichés (heures / minutes, et secondes /
    /// millisecondes si le format les contient). Quand rien n'est choisi
    /// (null), la Popup montre 00:00 comme point de départ — c'est
    /// juste l'affichage, SelectedTime reste null tant qu'on ne touche
    /// pas à une flèche. Une heure hors journée est ramenée dans
    /// la journée (DansJournee), comme dans le champ (v57).
    /// </summary>
    private void RefreshPopup()
    {
        if (_hourText == null || _minuteText == null) return;
        // DansJournee (v57) : les composantes Hours/Minutes d'une
        // durée négative sont négatives (« -05 » dans la Popup) ;
        // on affiche l'heure du jour, comme le champ.
        TimeSpan time = DansJournee(SelectedTime ?? TimeSpan.Zero);
        _hourText.Text = time.Hours.ToString("00", CultureInfo.InvariantCulture);
        _minuteText.Text = time.Minutes.ToString("00", CultureInfo.InvariantCulture);
        // Secondes / millisecondes : les champs sont null quand le
        // format ne les contient pas (la colonne n'existe pas).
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
    /// Contrat (v57, C10) : vrai seulement pour une heure du jour,
    /// dans [00:00, 24:00). TimeSpan.TryParse accepte « -01:00 » et
    /// « 1.14:30 » (durées hors journée) : un tel résultat est
    /// rejeté ici, sans essayer l'analyse libre ensuite — le
    /// commit le traite comme une frappe invalide (pas de commit,
    /// le champ réaffiche l'heure actuelle, précédent DatePicker).
    /// </summary>
    private bool TryParseTime(string text, out TimeSpan time)
    {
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
        if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out DateTime libre))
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
    /// (v57, C14/C10). Espaces autour des nombres tolérés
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

    // Le pas des minutes est respecté tel quel (v54, lot G) :
    // aucun plafond codé en dur. StepMinute travaille modulo la
    // journée, donc un pas de 90 (rendez-vous d'1 h 30) fonctionne ;
    // un pas de 0 laisse les flèches immobiles (choix de l'app) et
    // un pas négatif inverse le sens. Avant la v54, le pas était
    // borné à 1..60 : la propriété n'était pas respectée au-delà.

    /// <summary>
    /// Le format contient-il les secondes ("ss") ? Ex. : "HH:mm:ss".
    /// </summary>
    private bool FormatHasSeconds => !string.IsNullOrEmpty(TimeFormat) && TimeFormat.Contains("ss", StringComparison.Ordinal);

    /// <summary>
    /// Le format contient-il les millisecondes ("fff") ?
    /// Ex. : "HH:mm:ss.fff". "ff" seul (centièmes) n'est pas détecté.
    /// </summary>
    private bool FormatHasMilliseconds => !string.IsNullOrEmpty(TimeFormat) && TimeFormat.Contains("fff", StringComparison.Ordinal);

    /// <summary>
    /// Décale les heures de delta (boucle : 23 + 1 = 00, 00 − 1 = 23).
    /// Les minutes, les secondes et les millisecondes sont conservées.
    /// Si rien n'est choisi, on part de 00:00.
    /// </summary>
    private void StepHour(int delta)
    {
        // DansJournee (v57) : un pas depuis une valeur hors
        // journée part de son heure du jour, comme l'affichage.
        TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);
        int hours = ((current.Hours + delta) % 24 + 24) % 24;
        // SetCurrentValue : le pas met à jour la source du Binding
        // TwoWay au lieu de le détruire (RA2.5).
        SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, hours, current.Minutes, current.Seconds, current.Milliseconds));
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

    // Le pas des millisecondes est respecté tel quel, comme celui
    // des minutes (v54, lot G ; avant : borné à 1..1000).

    /// <summary>
    /// Décale les secondes de delta (boucle sur la journée).
    /// Les millisecondes sont conservées. Si rien n'est choisi,
    /// on part de 00:00.
    /// </summary>
    private void StepSecond(int delta)
    {
        TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);
        int totalSeconds = (int)current.TotalSeconds + delta;
        totalSeconds = ((totalSeconds % 86400) + 86400) % 86400;
        SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, totalSeconds / 3600, (totalSeconds / 60) % 60, totalSeconds % 60, current.Milliseconds));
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
        if (_timeTextBox != null)
        {
            _timeTextBox.LostFocus -= OnTextBoxLostFocus;
            _timeTextBox.KeyDown -= OnTextBoxKeyDown;
            _timeTextBox.TextChanged -= OnTextBoxTextChanged;
        }

        _timeTextBox = Template.FindName("timeTextBox", this) as Controls.TextBox;
        _clockButton = Template.FindName("clockButton", this) as Controls.Button;
        _timePopup = Template.FindName("timePopup", this) as Popup;
        _watermark = Template.FindName("watermark", this) as Controls.TextBlock;
        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _hourText = Template.FindName("hourText", this) as Controls.TextBlock;
        _minuteText = Template.FindName("minuteText", this) as Controls.TextBlock;
        _hourUpButton = Template.FindName("hourUpButton", this) as Controls.Button;
        _hourDownButton = Template.FindName("hourDownButton", this) as Controls.Button;
        _minuteUpButton = Template.FindName("minuteUpButton", this) as Controls.Button;
        _minuteDownButton = Template.FindName("minuteDownButton", this) as Controls.Button;
        _secondText = Template.FindName("secondText", this) as Controls.TextBlock;
        _millisecondText = Template.FindName("millisecondText", this) as Controls.TextBlock;
        _secondUpButton = Template.FindName("secondUpButton", this) as Controls.Button;
        _secondDownButton = Template.FindName("secondDownButton", this) as Controls.Button;
        _millisecondUpButton = Template.FindName("millisecondUpButton", this) as Controls.Button;
        _millisecondDownButton = Template.FindName("millisecondDownButton", this) as Controls.Button;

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
            _timeTextBox.KeyDown += OnTextBoxKeyDown;
            _timeTextBox.TextChanged += OnTextBoxTextChanged;
        }
        if (_timePopup != null)
        {
            _timePopup.PlacementTarget = this;
            // On se désabonne d'abord (sécurité si le template est
            // réappliqué, RA6.3 — le template est reconstruit quand
            // TimeFormat change, voir RebuildTemplate).
            _timePopup.Opened -= Popup_Opened;
            _timePopup.Closed -= Popup_Closed;
            _timePopup.Opened += Popup_Opened;
            _timePopup.Closed += Popup_Closed;
        }

        SyncText();
        RefreshPopup();
        RefreshNeon();

        // Pastille badge : une seule instance, créée une fois puis
        // déplacée sur la grille racine à chaque (ré)application du
        // template (le template est reconstruit quand TimeFormat
        // change, voir RebuildTemplate).
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        if (_badge.Parent is Controls.Panel previousParent)
        {
            previousParent.Children.Remove(_badge);
        }
        if (Template.FindName("fieldGrid", this) is Controls.Grid rootGrid)
        {
            rootGrid.Children.Add(_badge);
        }
        RefreshBadge();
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
    // à part — même principe que SuivreCible du ComboBoxCustom).
    // On surveille la position tant que le sélecteur est ouvert.
    private void Popup_Opened(object? sender, EventArgs e)
    {
        // Garde VIE-02 (v58) : sans PresentationSource (contrôle
        // déconnecté de l'arbre), PointToScreen lèverait
        // InvalidOperationException — on ne démarre pas le suivi.
        if (PresentationSource.FromVisual(this) == null) return;
        _dernierePosition = PointToScreen(new Point(0, 0));
        LayoutUpdated -= SuivreCible;
        LayoutUpdated += SuivreCible;
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        LayoutUpdated -= SuivreCible;
    }

    // Retrait du parent pendant que le sélecteur est ouvert
    // (v58, VIE-02) : on ferme proprement — IsDropDownOpen à
    // faux lève DropDownClosed comme une fermeture normale
    // (callback du DP) et ferme la Popup (binding TwoWay), qui
    // se désabonne de LayoutUpdated dans Popup_Closed. Sans ça,
    // le suivi appelait PointToScreen sur un visuel déconnecté
    // et plantait, et la Popup restait orpheline. Ré-ajouté au
    // parent, le contrôle rouvre normalement.
    private void OnUnloadedFermerPopup(object sender, RoutedEventArgs e)
    {
        LayoutUpdated -= SuivreCible;
        if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private void SuivreCible(object? sender, EventArgs e)
    {
        if (_timePopup == null || !_timePopup.IsOpen) return;
        // Garde VIE-02 (v58) : déconnecté de l'arbre (retrait du
        // parent en cours), PointToScreen lèverait — on laisse
        // passer ce LayoutUpdated, la fermeture au Unloaded suit.
        if (PresentationSource.FromVisual(this) == null) return;

        Point position = PointToScreen(new Point(0, 0));
        if (position != _dernierePosition)
        {
            _dernierePosition = position;
            // Force le Popup à se repositionner sous son champ : on
            // bouge le décalage de 1 px puis on le remet (sans clignotement).
            double decalage = _timePopup.HorizontalOffset;
            _timePopup.HorizontalOffset = decalage + 1;
            _timePopup.HorizontalOffset = decalage;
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
    // minutes (MinuteStep) : le TextBox de base ne touche pas à ces
    // touches (pas de double déplacement, RA4.3).
    private void OnTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (_timeTextBox == null) return;
        if (e.Key == Key.Enter)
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

    // Le watermark suit le contenu du champ en direct (il réapparaît
    // dès qu'on efface tout, sans attendre de quitter le champ).
    private void OnTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        RefreshWatermark();
    }

    /// <summary>
    /// Couleur de l'icône horloge : ClockIconColor si elle est
    /// définie, sinon Foreground (même mécanisme que FocusedBorderBrush :
    /// FirstNonNullBrushConverter = premier Brush non nul).
    /// </summary>
    private static MultiBinding ClockIconBrushBinding()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);
        MultiBinding binding = new() { Converter = new FirstNonNullBrushConverter() };
        binding.Bindings.Add(new WPF.Data.Binding(nameof(ClockIconColor)) { RelativeSource = templatedParent });
        binding.Bindings.Add(new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        return binding;
    }

    /// <summary>
    /// Couleur du texte du sélecteur : PopupForeground si elle est
    /// définie, sinon Foreground (même mécanisme que
    /// FocusedBorderBrush : FirstNonNullBrushConverter = premier
    /// Brush non nul). S'applique aux nombres, aux séparateurs et
    /// aux flèches ▲ / ▼ de la Popup.
    /// </summary>
    private static MultiBinding PopupTextBrushBinding()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);
        MultiBinding binding = new() { Converter = new FirstNonNullBrushConverter() };
        binding.Bindings.Add(new WPF.Data.Binding(nameof(PopupForeground)) { RelativeSource = templatedParent });
        binding.Bindings.Add(new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        return binding;
    }

    /// <summary>
    /// Une colonne du sélecteur : [▲ | nombre | ▼]. Les noms servent
    /// à retrouver le nombre et les flèches dans OnApplyTemplate
    /// (FindName). Même taille que les anciennes colonnes heures /
    /// minutes : flèches 48x22, nombre 20 pt.
    /// </summary>
    private FrameworkElementFactory BuildPopupColumn(string upButtonName, string textName, string downButtonName, string initialText)
    {
        FrameworkElementFactory panel = new(typeof(Controls.StackPanel));
        panel.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);

        FrameworkElementFactory up = new(typeof(Controls.Button));
        up.Name = upButtonName;
        up.SetValue(Controls.Button.ContentProperty, "▲");
        up.SetValue(FrameworkElement.WidthProperty, 48.0);
        up.SetValue(FrameworkElement.HeightProperty, 22.0);
        up.SetValue(Controls.Control.FontSizeProperty, 10.0);
        up.SetValue(Controls.Button.TemplateProperty, BuildIconButtonTemplate());
        up.SetBinding(Controls.Control.ForegroundProperty, PopupTextBrushBinding());
        panel.AppendChild(up);

        FrameworkElementFactory text = new(typeof(Controls.TextBlock));
        text.Name = textName;
        text.SetValue(Controls.TextBlock.TextProperty, initialText);
        text.SetValue(Controls.TextBlock.FontSizeProperty, 20.0);
        text.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        text.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 2, 0, 2));
        text.SetBinding(Controls.TextBlock.ForegroundProperty, PopupTextBrushBinding());
        panel.AppendChild(text);

        FrameworkElementFactory down = new(typeof(Controls.Button));
        down.Name = downButtonName;
        down.SetValue(Controls.Button.ContentProperty, "▼");
        down.SetValue(FrameworkElement.WidthProperty, 48.0);
        down.SetValue(FrameworkElement.HeightProperty, 22.0);
        down.SetValue(Controls.Control.FontSizeProperty, 10.0);
        down.SetValue(Controls.Button.TemplateProperty, BuildIconButtonTemplate());
        down.SetBinding(Controls.Control.ForegroundProperty, PopupTextBrushBinding());
        panel.AppendChild(down);

        return panel;
    }

    /// <summary>
    /// Un séparateur entre deux colonnes du sélecteur : « : » entre
    /// heures / minutes / secondes, « . » avant les millisecondes.
    /// </summary>
    private static FrameworkElementFactory BuildPopupSeparator(string symbol)
    {
        FrameworkElementFactory separator = new(typeof(Controls.TextBlock));
        separator.SetValue(Controls.TextBlock.TextProperty, symbol);
        separator.SetValue(Controls.TextBlock.FontSizeProperty, 20.0);
        separator.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        separator.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 0, 4, 0));
        separator.SetBinding(Controls.TextBlock.ForegroundProperty, PopupTextBrushBinding());
        return separator;
    }

    /// <summary>
    /// Icône horloge 16x16, dessinée en code (que des formes, pas
    /// d'image externe) : un cercle (le cadran), une aiguille vers le
    /// haut (les heures) et une aiguille vers la droite (les minutes,
    /// 3 h pile). Toutes les parties prennent la couleur de l'icône
    /// (ClockIconColor, sinon Foreground). Centrée dans le bouton
    /// 28x28 par le ContentPresenter du template du bouton.
    /// </summary>
    private static FrameworkElementFactory BuildClockIcon()
    {
        FrameworkElementFactory canvas = new(typeof(Controls.Canvas));
        canvas.SetValue(FrameworkElement.WidthProperty, 16.0);
        canvas.SetValue(FrameworkElement.HeightProperty, 16.0);

        // Le cadran (cercle 14x14, bordure fine, fond transparent :
        // on voit le fond du bouton à travers).
        FrameworkElementFactory dial = new(typeof(WPF.Shapes.Ellipse));
        dial.SetValue(FrameworkElement.WidthProperty, 14.0);
        dial.SetValue(FrameworkElement.HeightProperty, 14.0);
        dial.SetValue(Controls.Canvas.LeftProperty, 1.0);
        dial.SetValue(Controls.Canvas.TopProperty, 1.0);
        dial.SetValue(WPF.Shapes.Shape.StrokeThicknessProperty, 1.5);
        dial.SetValue(WPF.Shapes.Shape.FillProperty, Media.Brushes.Transparent);
        dial.SetBinding(WPF.Shapes.Shape.StrokeProperty, ClockIconBrushBinding());
        canvas.AppendChild(dial);

        // L'aiguille des heures (vers le haut : 1,5 de large, 5 de haut).
        FrameworkElementFactory hourHand = new(typeof(WPF.Shapes.Rectangle));
        hourHand.SetValue(FrameworkElement.WidthProperty, 1.5);
        hourHand.SetValue(FrameworkElement.HeightProperty, 5.0);
        hourHand.SetValue(Controls.Canvas.LeftProperty, 7.25);
        hourHand.SetValue(Controls.Canvas.TopProperty, 3.0);
        hourHand.SetBinding(WPF.Shapes.Shape.FillProperty, ClockIconBrushBinding());
        canvas.AppendChild(hourHand);

        // L'aiguille des minutes (vers la droite : 5 de large, 1,5 de haut).
        FrameworkElementFactory minuteHand = new(typeof(WPF.Shapes.Rectangle));
        minuteHand.SetValue(FrameworkElement.WidthProperty, 5.0);
        minuteHand.SetValue(FrameworkElement.HeightProperty, 1.5);
        minuteHand.SetValue(Controls.Canvas.LeftProperty, 8.0);
        minuteHand.SetValue(Controls.Canvas.TopProperty, 7.25);
        minuteHand.SetBinding(WPF.Shapes.Shape.FillProperty, ClockIconBrushBinding());
        canvas.AppendChild(minuteHand);

        return canvas;
    }

    // Voile de survol du bouton horloge quand
    // ClockButtonHoverBackground vaut null (nouveau v53, P21) : le
    // même voile gris qu'avant (12 % noir), pour ne pas changer le
    // look par défaut (RA5.1 / RA3.6.c).
    private static readonly Brush DefaultClockButtonHoverBackground =
        PinceauHelper.Gele(Color.FromArgb(0x1F, 0x00, 0x00, 0x00));

    /// <summary>
    /// Template des boutons du contrôle (bouton horloge + flèches
    /// de la Popup) : fond transparent, léger voile gris au survol
    /// (comme le bouton œil). Le contenu (l'icône horloge ou la
    /// flèche ▲ / ▼) est affiché par le ContentPresenter.
    /// Coins arrondis : ButtonCornerRadius (nouveau v53, P21 — le
    /// bouton était carré) ; fond de survol : ClockButtonHoverBackground
    /// (nouveau v53, P21), ou le voile gris d'avant si non défini.
    /// Méthode d'instance (comme le template du bouton du champ du
    /// ComboBoxCustom) : les bindings ont besoin de CE contrôle-ci
    /// (Source = this — le TemplatedParent de ce template est le
    /// Button, qui n'a ni ButtonCornerRadius ni
    /// ClockButtonHoverBackground).
    /// </summary>
    private Controls.ControlTemplate BuildIconButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "iconButtonBorder";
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
            TargetName = "iconButtonBorder",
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
            size.Width = MinWidth;
        }
        return size;
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure du champ (c'est elle
        //   qui porte la lueur néon).
        // - le contenu (champ de frappe + bouton horloge), SANS
        //   effet -> reste net et lisible.
        // - "timePopup" : le sélecteur d'heure (fenêtre flottante, ne
        //   prend pas de place dans la mise en page).
        // NOTE — fond avec une image : pour le champ, pas de
        // propriété pour ça, le Background hérité accepte déjà un
        // ImageBrush (la bordure découpe l'image à ses coins arrondis,
        // comme les images de piste du ToggleSwitch). Pour le
        // sélecteur (la Popup), c'est PopupBackground (même principe,
        // voir le dropBorder plus bas).
        FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
        rootGrid.Name = "fieldGrid";

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "glowBorder";
        border.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        // Contenu : [champ de frappe | bouton horloge]. Marge = le Padding
        // du contrôle (rien ne touche les coins arrondis).
        FrameworkElementFactory contentGrid = new(typeof(Controls.Grid));
        contentGrid.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory colText = new(typeof(ColumnDefinition));
        colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colButton = new(typeof(ColumnDefinition));
        colButton.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        contentGrid.AppendChild(colText);
        contentGrid.AppendChild(colButton);

        // Texte d'aide : visible seulement quand le champ est vide
        // (RefreshWatermark). DERIÈRE le champ (ajouté avant) pour que
        // le texte tapé passe toujours dessus, et il ne capte pas les
        // clics : on clique « à travers » pour mettre le focus dans
        // le champ.
        FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
        watermark.Name = "watermark";
        watermark.SetValue(Controls.Grid.ColumnProperty, 0);
        watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
        watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        // Toujours un peu transparente (0,6), comme un vrai placeholder :
        // la couleur se choisit avec WatermarkColor, la transparence est fixe.
        watermark.SetValue(UIElement.OpacityProperty, 0.6);
        watermark.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        // Le champ de frappe : le texte est posé en code (SyncText),
        // pas bindé. Fond transparent, sans bordure : c'est la
        // glowBorder qui fait le cadre. La marge du contenu (Padding)
        // le cale déjà : pas de marge en plus ici (sinon le texte
        // serait décalé deux fois, comme le watermark du PasswordBox
        // en v16).
        FrameworkElementFactory timeTextBox = new(typeof(Controls.TextBox));
        timeTextBox.Name = "timeTextBox";
        timeTextBox.SetValue(Controls.Grid.ColumnProperty, 0);
        timeTextBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        timeTextBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        timeTextBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
        timeTextBox.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        timeTextBox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        timeTextBox.SetValue(Controls.Control.VerticalContentAlignmentProperty, VerticalAlignment.Center);
        timeTextBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        timeTextBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        // Le bouton horloge : 28x28, icône horloge dessinée
        // en code, à droite du champ.
        FrameworkElementFactory clockButton = new(typeof(Controls.Button));
        clockButton.Name = "clockButton";
        clockButton.SetValue(Controls.Grid.ColumnProperty, 1);
        clockButton.SetValue(FrameworkElement.WidthProperty, 28.0);
        clockButton.SetValue(FrameworkElement.HeightProperty, 28.0);
        clockButton.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Right);
        clockButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        clockButton.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 0));
        clockButton.SetValue(Controls.Button.TemplateProperty, BuildIconButtonTemplate());

        clockButton.AppendChild(BuildClockIcon());

        contentGrid.AppendChild(watermark);
        contentGrid.AppendChild(timeTextBox);
        contentGrid.AppendChild(clockButton);

        rootGrid.AppendChild(border);
        rootGrid.AppendChild(contentGrid);

        // Le sélecteur d'heure : une Popup (fenêtre flottante) avec
        // une colonne par unité (heures, minutes, et secondes /
        // millisecondes si le format les contient), chacune avec ses
        // flèches ▲ / ▼ et son nombre, séparées par « : » (« . »
        // avant les millisecondes).
        // StaysOpen=false : un clic ailleurs la ferme. Sa largeur
        // n'est PAS liée à celle du champ : le sélecteur a sa propre
        // largeur naturelle (~150 px avec heures + minutes, plus avec
        // les secondes / millisecondes), le champ serait trop étroit
        // pour lui.
        FrameworkElementFactory popup = new(typeof(Popup));
        popup.Name = "timePopup";
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Popup.VerticalOffsetProperty, 2.0);
        popup.SetValue(Popup.StaysOpenProperty, false);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetBinding(
            Popup.IsOpenProperty,
            new WPF.Data.Binding(nameof(IsDropDownOpen))
            {
                RelativeSource = templatedParent,
                Mode = WPF.Data.BindingMode.TwoWay
            });

        FrameworkElementFactory dropBorder = new(typeof(Controls.Border));
        // Fond du sélecteur : PopupBackground, ou blanc si non
        // définie (TargetNullValue). Accepte un ImageBrush pour une
        // image en fond de la Popup (comme Background pour le champ).
        dropBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(PopupBackground))
            {
                RelativeSource = templatedParent,
                TargetNullValue = Media.Brushes.White
            });
        dropBorder.SetValue(Controls.Border.BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        dropBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
        dropBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        // Grille du sélecteur, avec une marge intérieure de 8 (rien
        // ne touche les coins arrondis). Colonnes selon le format :
        // [heures | ":" | minutes] + [":" | secondes] si TimeFormat
        // contient "ss" + ["." | millisecondes] si TimeFormat
        // contient "fff" (voir FormatHasSeconds /
        // FormatHasMilliseconds ; le template est reconstruit quand
        // le format change, voir RebuildTemplate).
        FrameworkElementFactory pickerGrid = new(typeof(Controls.Grid));
        pickerGrid.SetValue(FrameworkElement.MarginProperty, new Thickness(8));

        int pickerColumn = 0;
        void AddPickerColumn(FrameworkElementFactory element)
        {
            FrameworkElementFactory column = new(typeof(ColumnDefinition));
            column.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            pickerGrid.AppendChild(column);
            element.SetValue(Controls.Grid.ColumnProperty, pickerColumn++);
            pickerGrid.AppendChild(element);
        }

        AddPickerColumn(BuildPopupColumn("hourUpButton", "hourText", "hourDownButton", "00"));
        AddPickerColumn(BuildPopupSeparator(":"));
        AddPickerColumn(BuildPopupColumn("minuteUpButton", "minuteText", "minuteDownButton", "00"));
        if (FormatHasSeconds)
        {
            AddPickerColumn(BuildPopupSeparator(":"));
            AddPickerColumn(BuildPopupColumn("secondUpButton", "secondText", "secondDownButton", "00"));
        }
        if (FormatHasMilliseconds)
        {
            AddPickerColumn(BuildPopupSeparator("."));
            AddPickerColumn(BuildPopupColumn("millisecondUpButton", "millisecondText", "millisecondDownButton", "000"));
        }

        dropBorder.AppendChild(pickerGrid);
        popup.AppendChild(dropBorder);
        rootGrid.AppendChild(popup);

        Controls.ControlTemplate template = new(typeof(TimePickerCustom));
        template.VisualTree = rootGrid;

        // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
        Trigger focusTrigger = new()
        {
            Property = UIElement.IsKeyboardFocusWithinProperty,
            Value = true
        };
        MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
        focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
        focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        focusTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = focusBinding
        });
        template.Triggers.Add(focusTrigger);

        // Survol du champ (nouveau v53, P21) : fond HoverBackground,
        // ou Background si non défini ; bordure HoverBorderBrush, ou
        // BorderBrush si non définie (FirstNonNullBrushConverter =
        // premier Brush non nul, comme FocusedBorderBrush). Ajoutés
        // AVANT le focus : quand le champ a le focus ET la souris
        // dessus, c'est le focus qui gagne (comme sur FilePickerCustom).
        Trigger hoverBackgroundTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        MultiBinding hoverBackgroundBinding = new() { Converter = new FirstNonNullBrushConverter() };
        hoverBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBackground)) { RelativeSource = templatedParent });
        hoverBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        hoverBackgroundTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "glowBorder",
            Value = hoverBackgroundBinding
        });
        template.Triggers.Add(hoverBackgroundTrigger);

        Trigger hoverBorderTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        MultiBinding hoverBorderBinding = new() { Converter = new FirstNonNullBrushConverter() };
        hoverBorderBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBorderBrush)) { RelativeSource = templatedParent });
        hoverBorderBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        hoverBorderTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = hoverBorderBinding
        });
        template.Triggers.Add(hoverBorderTrigger);

        // Sélecteur ouvert : on garde la bordure de focus tant qu'il
        // est ouvert (le focus est dans la Popup, donc
        // IsKeyboardFocusWithin ne le voit plus).
        Trigger openTrigger = new()
        {
            Property = IsDropDownOpenProperty,
            Value = true
        };
        MultiBinding openBinding = new() { Converter = new FirstNonNullBrushConverter() };
        openBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
        openBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        openTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = openBinding
        });
        template.Triggers.Add(openTrigger);

        // Désactivé : champ estompé.
        Trigger disabledTrigger = new()
        {
            Property = UIElement.IsEnabledProperty,
            Value = false
        };
        disabledTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            TargetName = "fieldGrid",
            Value = 0.5
        });
        template.Triggers.Add(disabledTrigger);

        return template;
    }

    #endregion
}
