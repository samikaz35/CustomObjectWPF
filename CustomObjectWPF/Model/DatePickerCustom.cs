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
public class DatePickerCustom : Control
{
    // v59 : le template vit en XAML (Model/DatePickerCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur DatePickerCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static DatePickerCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DatePickerCustom),
            new FrameworkPropertyMetadata(typeof(DatePickerCustom)));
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
    /// saisie passe à l'analyse libre (v57, C4).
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
            new PropertyMetadata(string.Empty, OnWatermarkChanged));

    /// <summary>
    /// Couleur du Watermark. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    /// <summary>
    /// Coins arrondis du champ (et du cadre du calendrier).
    /// 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(DatePickerCustom),
            new PropertyMetadata(new CornerRadius(10), OnCornerRadiusChanged));

    // Le rayon change : le clip arrondi du cadre du calendrier
    // suit (v58, item 2). Gardé null : le callback peut rouler
    // avant OnApplyTemplate (RA6.1).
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
            new PropertyMetadata(null));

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
            new PropertyMetadata(null));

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
            new PropertyMetadata(null));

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
            new PropertyMetadata(DayOfWeek.Monday));

    /// <summary>
    /// Le calendrier est-il ouvert ? (lecture/écriture en code/XAML).
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(DatePickerCustom),
            new PropertyMetadata(false, OnIsDropDownOpenChanged));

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
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(DatePickerCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));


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
    /// date (null = aucune) (nouveau v54).
    /// En XAML : SelectedDateChanged="MaDate_SelectedDateChanged".
    /// En code : maDate.SelectedDateChanged += (s, e) => { DateTime? n = e.NewValue; };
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
    /// mois affiché (nouveau v54).
    /// En XAML : DisplayDateChanged="MaDate_DisplayDateChanged".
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
    /// passe à vrai), comme le DatePicker de WPF (nouveau v54).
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
    /// passe à faux), comme le DatePicker de WPF (nouveau v54).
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
    // Garde anti-commit fantôme (v59 round 4, VAL-11) : le texte
    // n'est commité que s'il a été modifié par l'utilisateur.
    // _synchronisationTexte distingue les poses de SyncText des
    // frappes ; _texteModifie dit si un commit a lieu d'être.
    private bool _texteModifie;
    private bool _synchronisationTexte;
    private Controls.Button? _calendarButton;
    private Popup? _calendarPopup;
    private bool _rendreFocusALaFermeture;

    // Suivi de la Popup partagé (v59, Lot 2A) : PopupFollowHelper
    // (Common.cs) tient la garde VIE-02, le suivi LayoutUpdated et
    // la fermeture au déchargement — avant, ce mécanisme était
    // recopié dans chaque contrôle à popup.
    private readonly PopupFollowHelper _suiviPopup;
    private Controls.Calendar? _calendar;
    private Controls.TextBlock? _watermark;

    // Cadre de la Popup du calendrier : il porte le clip arrondi
    // qui rogne les coins carrés du Calendar (v58, item 2).
    private Border? _dropBorder;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Suivi DisplayDate -> SelectedDate (v56). _displayDateExplicite :
    // DisplayDate a été déplacée APRÈS le dernier changement de
    // SelectedDate (pose de l'app ou navigation aux flèches) : cette
    // pose gagne à l'ouverture, jusqu'au prochain changement de
    // SelectedDate. _displayDateSuitSelection : vrai seulement
    // pendant la pose interne de suivi, pour ne pas la confondre
    // avec une pose explicite dans OnDisplayDateChanged.
    private bool _displayDateExplicite;
    private bool _displayDateSuitSelection;

    #endregion

    #region Constructeur

    /// <summary>DatePickerCustom().</summary>
    public DatePickerCustom()
    {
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

        // Retrait du parent calendrier ouvert (v58, VIE-02) : on
        // ferme proprement au déchargement (voir
        // PopupFollowHelper, mode fermeture seule).
        _suiviPopup = new PopupFollowHelper(this, () => _calendarPopup,
            () => { if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false); }, suivrePosition: false);
        _suiviPopup.Attacher();

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Callbacks

    private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c)
        {
            // v56 : DisplayDate suit SelectedDate (voir
            // AlignDisplayDateWithSelectedDate). Posé AVANT
            // l'événement : un handler SelectedDateChanged qui pose
            // DisplayDate exprès gagne donc sur le suivi, et il lit
            // un DisplayDate déjà aligné. Le nouveau changement
            // efface la marque « pose explicite » : le suivi reprend.
            c._displayDateExplicite = false;
            c.AlignDisplayDateWithSelectedDate();
            c.SyncText();
            c.RefreshCalendar();
            c.LeverChangementValeurUIA(c.FormaterDateUIA((DateTime?)e.OldValue), c.FormaterDateUIA((DateTime?)e.NewValue));
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedPropertyChangedEventArgs<DateTime?>(
                    (DateTime?)e.OldValue, (DateTime?)e.NewValue, SelectedDateChangedEvent));
            }
        }
    }

    private static void OnDisplayDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c)
        {
            // v56 : un changement qui ne vient pas du suivi interne
            // est une pose explicite (app ou navigation aux flèches
            // via la liaison TwoWay du Calendar) : elle gagne à
            // l'ouverture jusqu'au prochain changement de
            // SelectedDate (P3 v53 conservé).
            if (!c._displayDateSuitSelection) c._displayDateExplicite = true;
            c.RefreshCalendar();
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedPropertyChangedEventArgs<DateTime>(
                    (DateTime)e.OldValue, (DateTime)e.NewValue, DisplayDateChangedEvent));
            }
        }
    }

    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DatePickerCustom c)
        {
            // v56 : à l'ouverture (bouton ou IsDropDownOpen posé en
            // code), garantir que le mois de SelectedDate est
            // affiché — sauf pose explicite de DisplayDate plus
            // récente, qui gagne (P3). Posé avant l'événement :
            // un handler CalendarOpened lit l'état final.
            if ((bool)e.NewValue)
            {
                if (!c._displayDateExplicite) c.AlignDisplayDateWithSelectedDate();
                c.RefreshCalendar();
            }
            // Fermeture (round 2, PERSO-09) : si le focus clavier
            // est dans le calendrier (Popup_Opened l'y met), il
            // faut le rendre au champ quand la Popup se ferme —
            // sinon l'élément focalisé quitte l'arbre et le
            // focus retombe sur la fenêtre ou un voisin.
            if (!(bool)e.NewValue)
                c._rendreFocusALaFermeture = c._calendar?.IsKeyboardFocusWithin == true;
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedEventArgs(
                    (bool)e.NewValue ? CalendarOpenedEvent : CalendarClosedEvent, c));
            }
            c.LeverChangementExpansionUIA((bool)e.OldValue, (bool)e.NewValue);
        }
    }

    // Plafond de longueur du format (v59, Lot 2A) : au-delà de
    // 256 caractères, le format par défaut gagne (coercition :
    // la valeur effective change, un Binding n'est pas détruit).
    // Les formats légitimes sont très loin sous la borne ;
    // null/vide gardent leur sémantique (repli au site d'usage).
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
        // SetCurrentValue (v56) : recaler le Calendar ne doit pas
        // détruire ses liaisons TwoWay vers SelectedDate/DisplayDate.
        if (_calendar.SelectedDate != SelectedDate) _calendar.SetCurrentValue(Controls.Calendar.SelectedDateProperty, SelectedDate);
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
        return DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out date);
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
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template et événements

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new DatePickerCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour les
    // clients d'accessibilité, seulement si un client écoute.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        UIElementAutomationPeer.CreatePeerForElement(this)?.RaisePropertyChangedEvent(
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA) : lève le changement d'état
    // ouvert/fermé pour les clients d'accessibilité.
    private void LeverChangementExpansionUIA(bool etaitOuvert, bool estOuvert)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        UIElementAutomationPeer.CreatePeerForElement(this)?.RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            etaitOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            estOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    // Accessibilité (UIA) : date formatée comme le champ
    // (DateFormat, culture invariante, repli dd/MM/yyyy si le
    // format est invalide) ; vide sans date.
    internal string TexteValeurUIA() => FormaterDateUIA(SelectedDate);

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
        }

        // Parties du template XAML (v59, lot 5A) : contrat
        // PART_ déclaré par les [TemplatePart] de la classe.
        _dateTextBox = GetTemplateChild("PART_DateTextBox") as Controls.TextBox;
        _calendarButton = GetTemplateChild("PART_CalendarButton") as Controls.Button;
        _calendarPopup = GetTemplateChild("PART_CalendarPopup") as Popup;
        _calendar = GetTemplateChild("PART_Calendar") as Controls.Calendar;
        _watermark = GetTemplateChild("PART_Watermark") as Controls.TextBlock;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _dropBorder = GetTemplateChild("PART_DropBorder") as Border;
        Grid? fieldGrid = GetTemplateChild("PART_FieldGrid") as Grid;

        if (_calendarButton != null) _calendarButton.Click += OnButtonClick;
        if (_calendar != null)
        {
            _calendar.SelectedDatesChanged += OnCalendarSelected;
            _calendar.KeyDown += OnCalendarKeyDown;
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
        }
        if (_calendarPopup != null) _calendarPopup.PlacementTarget = this;
        if (_dropBorder != null) _dropBorder.SizeChanged += DropBorder_SizeChanged;

        SyncText();
        RefreshDropBorderClip();
        RefreshCalendar();
        RefreshNeon();
        AttachBadge(fieldGrid);
        RefreshBadge();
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
            return;
        }

        CornerRadius rayon = CornerRadius;
        double max = Math.Min(largeur, hauteur) / 2;
        double tl = Math.Clamp(rayon.TopLeft, 0, max);
        double tr = Math.Clamp(rayon.TopRight, 0, max);
        double br = Math.Clamp(rayon.BottomRight, 0, max);
        double bl = Math.Clamp(rayon.BottomLeft, 0, max);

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
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);

        if (IsDropDownOpen && _calendar != null)
        {
            // Le mois affiché à l'ouverture est réglé par
            // OnIsDropDownOpenChanged (v56) : le mois de
            // SelectedDate est garanti, sauf pose explicite de
            // DisplayDate plus récente (P3 v53 : avant, l'ouverture
            // forçait SelectedDate et la valeur posée par
            // l'utilisateur était perdue). Ici, on ne fait que
            // donner le focus au calendrier.
            // Le focus va au calendrier : les flèches naviguent
            // dedans tout de suite (comme la liste du ComboBox à
            // l'ouverture).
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
        _calendar?.Focus();
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        if (_rendreFocusALaFermeture)
        {
            _rendreFocusALaFermeture = false;
            if (_dateTextBox != null) _dateTextBox.Focus();
            else Focus();
        }
    }

    // Échap dans le calendrier : ferme sans changer la date
    // (parité DatePicker de base). Le KeyDown du Calendar de
    // base ne marque pas Échap traité ; ce handler d'instance
    // le reçoit en bulle depuis l'élément focalisé.
    private void OnCalendarKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        SetCurrentValue(IsDropDownOpenProperty, false);
        e.Handled = true;
    }

    private void OnCalendarSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_calendar == null || _calendarPopup == null) return;
        // Si le calendrier est fermé, le changement vient du code (la
        // liaison a recopié SelectedDate) : rien à faire, surtout pas
        // fermer un calendrier déjà fermé.
        if (!_calendarPopup.IsOpen) return;
        if (_calendar.SelectedDate == null) return;

        DateTime choisie = _calendar.SelectedDate.Value;
        // SetCurrentValue : le choix met à jour la source du
        // Binding TwoWay au lieu de le détruire (RA2.5).
        SetCurrentValue(SelectedDateProperty, choisie);
        // DisplayDate suit via OnSelectedDateChanged (v56, suivi
        // centralisé) : un jour de bordure du mois voisin fait
        // basculer le mois affiché sur le mois de la date choisie ;
        // un jour du mois affiché ne déplace rien. Avant la v56,
        // la pose DisplayDate=choisie vivait ici (et dans
        // CommitText) : les poses en code ou par Binding ne la
        // déclenchaient pas — c'est la friction MesFilms corrigée.
        SetCurrentValue(IsDropDownOpenProperty, false);
        _dateTextBox?.Focus();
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
        if (!_texteModifie)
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

    // Date tapée : validée quand on quitte le champ (voir CommitText).
    private void OnTextBoxLostFocus(object sender, RoutedEventArgs e)
    {
        CommitText();
    }

    // Entrée = valider la date tapée (pareil que quand on quitte le
    // champ, voir CommitText).
    private void OnTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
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
            size.Width = MinWidth;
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
    public DatePickerCustomAutomationPeer(DatePickerCustom owner) : base(owner) { }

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
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => new List<AutomationPeer>();

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => Controle.IsDropDownOpen
        ? ExpandCollapseState.Expanded
        : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public void Expand()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.IsDropDownOpen = true;
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.IsDropDownOpen = false;
    }

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled;

    /// <inheritdoc/>
    public string Value => Controle.TexteValeurUIA();

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        if (string.IsNullOrWhiteSpace(value))
        {
            Controle.SelectedDate = null;
            return;
        }
        string format = string.IsNullOrEmpty(Controle.DateFormat) ? "dd/MM/yyyy" : Controle.DateFormat;
        // Round 5 : TryParseExact leve FormatException si le DateFormat
        // consommateur est invalide ; repli sur l'analyse libre (meme
        // garde que TryParseDate, v57 C4) au lieu de laisser fuir.
        bool analyse = false;
        DateTime date = default;
        try { analyse = DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date); }
        catch (FormatException) { analyse = false; }
        if (analyse || DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            Controle.SelectedDate = date;
            return;
        }
        throw new ArgumentException("Date invalide.", nameof(value));
    }
}
