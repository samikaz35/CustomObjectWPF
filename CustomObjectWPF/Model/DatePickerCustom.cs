// CustomObjectWPF — DatePickerCustom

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
/// </summary>
public class DatePickerCustom : Control
{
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
    /// Texte affiché quand le champ est vide (ex. "Choisir une date...").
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

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(DatePickerCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(DatePickerCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(DatePickerCustom),
            new PropertyMetadata((Color)ColorConverter.ConvertFromString("#FF00D1FF"), OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. : "3", "Nouveau"). null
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

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(DatePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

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

    public event RoutedEventHandler CalendarClosed
    {
        add => AddHandler(CalendarClosedEvent, value);
        remove => RemoveHandler(CalendarClosedEvent, value);
    }

    #endregion

    #region Propriétés

    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public DateTime DisplayDate
    {
        get => (DateTime)GetValue(DisplayDateProperty);
        set => SetValue(DisplayDateProperty, value);
    }

    public string DateFormat
    {
        get => (string)GetValue(DateFormatProperty);
        set => SetValue(DateFormatProperty, value);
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

    public Brush CalendarIconColor
    {
        get => (Brush)GetValue(CalendarIconColorProperty);
        set => SetValue(CalendarIconColorProperty, value);
    }

    public Brush CalendarBackground
    {
        get => (Brush)GetValue(CalendarBackgroundProperty);
        set => SetValue(CalendarBackgroundProperty, value);
    }

    public DayOfWeek FirstDayOfWeek
    {
        get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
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

    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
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

    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    #endregion

    #region Champs

    private Controls.TextBox? _dateTextBox;
    private Controls.Button? _calendarButton;
    private Popup? _calendarPopup;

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

        Template = BuildTemplate();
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
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedEventArgs(
                    (bool)e.NewValue ? CalendarOpenedEvent : CalendarClosedEvent, c));
            }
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

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_calendarButton != null) _calendarButton.Click -= OnButtonClick;
        if (_calendar != null) _calendar.SelectedDatesChanged -= OnCalendarSelected;
        if (_dropBorder != null) _dropBorder.SizeChanged -= DropBorder_SizeChanged;
        if (_dateTextBox != null)
        {
            _dateTextBox.LostFocus -= OnTextBoxLostFocus;
            _dateTextBox.KeyDown -= OnTextBoxKeyDown;
            _dateTextBox.TextChanged -= OnTextBoxTextChanged;
        }

        _dateTextBox = Template.FindName("dateTextBox", this) as Controls.TextBox;
        _calendarButton = Template.FindName("calendarButton", this) as Controls.Button;
        _calendarPopup = Template.FindName("calendarPopup", this) as Popup;
        _calendar = Template.FindName("calendar", this) as Controls.Calendar;
        _watermark = Template.FindName("watermark", this) as Controls.TextBlock;
        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _dropBorder = Template.FindName("dropBorder", this) as Border;
        Grid? fieldGrid = Template.FindName("fieldGrid", this) as Grid;

        if (_calendarButton != null) _calendarButton.Click += OnButtonClick;
        if (_calendar != null) _calendar.SelectedDatesChanged += OnCalendarSelected;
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
        if (e.Key != Key.Enter) return;
        if (_dateTextBox == null) return;
        CommitText();
        e.Handled = true;
    }

    // Le watermark suit le contenu du champ en direct (il réapparaît
    // dès qu'on efface tout, sans attendre de quitter le champ).
    private void OnTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        RefreshWatermark();
    }

    /// <summary>
    /// Couleur de l'icône calendrier : CalendarIconColor si elle est
    /// définie, sinon Foreground (même mécanisme que FocusedBorderBrush :
    /// FirstNonNullBrushConverter = premier Brush non nul).
    /// </summary>
    private static MultiBinding CalendarIconBrushBinding()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);
        MultiBinding binding = new() { Converter = new FirstNonNullBrushConverter() };
        binding.Bindings.Add(new WPF.Data.Binding(nameof(CalendarIconColor)) { RelativeSource = templatedParent });
        binding.Bindings.Add(new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        return binding;
    }

    /// <summary>
    /// Icône calendrier 16x16, dessinée en code (que des formes, pas
    /// d'image externe) : un cadre aux coins légèrement arrondis, 2
    /// petits anneaux en haut (ils dépassent du cadre), une ligne
    /// horizontale sous les anneaux, et 3 petits carrés pour les jours.
    /// Toutes les parties prennent la couleur de l'icône
    /// (CalendarIconColor, sinon Foreground). Centrée dans le bouton
    /// 28x28 par le ContentPresenter du template du bouton.
    /// </summary>
    private static FrameworkElementFactory BuildCalendarIcon()
    {
        FrameworkElementFactory canvas = new(typeof(Controls.Canvas));
        canvas.SetValue(FrameworkElement.WidthProperty, 16.0);
        canvas.SetValue(FrameworkElement.HeightProperty, 16.0);

        // Les 2 anneaux (2x4, en haut, ils dépassent du cadre).
        FrameworkElementFactory ring1 = new(typeof(WPF.Shapes.Rectangle));
        ring1.SetValue(FrameworkElement.WidthProperty, 2.0);
        ring1.SetValue(FrameworkElement.HeightProperty, 4.0);
        ring1.SetValue(Controls.Canvas.LeftProperty, 4.0);
        ring1.SetValue(Controls.Canvas.TopProperty, 0.0);
        ring1.SetBinding(WPF.Shapes.Shape.FillProperty, CalendarIconBrushBinding());
        canvas.AppendChild(ring1);

        FrameworkElementFactory ring2 = new(typeof(WPF.Shapes.Rectangle));
        ring2.SetValue(FrameworkElement.WidthProperty, 2.0);
        ring2.SetValue(FrameworkElement.HeightProperty, 4.0);
        ring2.SetValue(Controls.Canvas.LeftProperty, 10.0);
        ring2.SetValue(Controls.Canvas.TopProperty, 0.0);
        ring2.SetBinding(WPF.Shapes.Shape.FillProperty, CalendarIconBrushBinding());
        canvas.AppendChild(ring2);

        // Le cadre (16x12, coins légèrement arrondis, bordure fine,
        // fond transparent : on voit le fond du bouton à travers).
        FrameworkElementFactory frame = new(typeof(WPF.Shapes.Rectangle));
        frame.SetValue(FrameworkElement.WidthProperty, 16.0);
        frame.SetValue(FrameworkElement.HeightProperty, 12.0);
        frame.SetValue(Controls.Canvas.LeftProperty, 0.0);
        frame.SetValue(Controls.Canvas.TopProperty, 2.0);
        frame.SetValue(WPF.Shapes.Rectangle.RadiusXProperty, 2.0);
        frame.SetValue(WPF.Shapes.Rectangle.RadiusYProperty, 2.0);
        frame.SetValue(WPF.Shapes.Shape.StrokeThicknessProperty, 1.0);
        frame.SetValue(WPF.Shapes.Shape.FillProperty, Media.Brushes.Transparent);
        frame.SetBinding(WPF.Shapes.Shape.StrokeProperty, CalendarIconBrushBinding());
        canvas.AppendChild(frame);

        // La ligne horizontale sous les anneaux (dans le cadre).
        FrameworkElementFactory line = new(typeof(WPF.Shapes.Rectangle));
        line.SetValue(FrameworkElement.WidthProperty, 14.0);
        line.SetValue(FrameworkElement.HeightProperty, 1.0);
        line.SetValue(Controls.Canvas.LeftProperty, 1.0);
        line.SetValue(Controls.Canvas.TopProperty, 6.0);
        line.SetBinding(WPF.Shapes.Shape.FillProperty, CalendarIconBrushBinding());
        canvas.AppendChild(line);

        // Les 3 jours (petits carrés 2x2 dans le bas du cadre).
        double[] dayLeft = { 3.0, 7.0, 11.0 };
        foreach (double left in dayLeft)
        {
            FrameworkElementFactory day = new(typeof(WPF.Shapes.Rectangle));
            day.SetValue(FrameworkElement.WidthProperty, 2.0);
            day.SetValue(FrameworkElement.HeightProperty, 2.0);
            day.SetValue(Controls.Canvas.LeftProperty, left);
            day.SetValue(Controls.Canvas.TopProperty, 10.0);
            day.SetBinding(WPF.Shapes.Shape.FillProperty, CalendarIconBrushBinding());
            canvas.AppendChild(day);
        }

        return canvas;
    }

    /// <summary>
    /// Template du bouton calendrier : fond transparent, léger voile
    /// gris au survol (comme le bouton œil). Le contenu (l'icône
    /// calendrier, dessinée en code) est affiché par le
    /// ContentPresenter.
    /// </summary>
    private static Controls.ControlTemplate BuildCalendarButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "calendarButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

        // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
        // DatePickerCustom n'a pas de propriété Content (c'est le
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

        // Survol : léger voile gris (visible sur fond clair : le champ est blanc par défaut).
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "calendarButtonBorder",
            Value = PinceauHelper.Gele(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
        });
        template.Triggers.Add(hoverTrigger);

        return template;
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

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure du champ (c'est elle
        //   qui porte la lueur néon).
        // - le contenu (champ de frappe + bouton calendrier), SANS
        //   effet -> reste net et lisible.
        // - "calendarPopup" : le calendrier (fenêtre flottante, ne
        //   prend pas de place dans la mise en page).
        // NOTE — fond avec une image : pour le champ, pas de
        // propriété pour ça, le Background hérité accepte déjà un
        // ImageBrush (la bordure découpe l'image à ses coins arrondis,
        // comme les images de piste du ToggleSwitch). Pour le
        // calendrier (la Popup), c'est CalendarBackground (même
        // principe, voir le dropBorder plus bas).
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

        // Contenu : [champ de frappe | bouton calendrier]. Marge = le Padding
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
        FrameworkElementFactory dateTextBox = new(typeof(Controls.TextBox));
        dateTextBox.Name = "dateTextBox";
        dateTextBox.SetValue(Controls.Grid.ColumnProperty, 0);
        dateTextBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        dateTextBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        dateTextBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
        // Plafond de frappe (v59, Lot 2A) : 64 caractères suffisent
        // à toute date tapée ; un collage géant ne coûte plus un
        // parse et un layout énormes au commit. (MaxLength borne la
        // frappe et le collage, pas les poses programmatiques de
        // SyncText.)
        dateTextBox.SetValue(Controls.TextBox.MaxLengthProperty, 64);
        dateTextBox.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        dateTextBox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        dateTextBox.SetValue(Controls.Control.VerticalContentAlignmentProperty, VerticalAlignment.Center);
        dateTextBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        dateTextBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        // Le bouton calendrier : 28x28, icône calendrier dessinée
        // en code, à droite du champ.
        FrameworkElementFactory calendarButton = new(typeof(Controls.Button));
        calendarButton.Name = "calendarButton";
        calendarButton.SetValue(Controls.Grid.ColumnProperty, 1);
        calendarButton.SetValue(FrameworkElement.WidthProperty, 28.0);
        calendarButton.SetValue(FrameworkElement.HeightProperty, 28.0);
        calendarButton.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Right);
        calendarButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        calendarButton.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 0));
        calendarButton.SetValue(Controls.Button.TemplateProperty, BuildCalendarButtonTemplate());

        calendarButton.AppendChild(BuildCalendarIcon());

        contentGrid.AppendChild(watermark);
        contentGrid.AppendChild(dateTextBox);
        contentGrid.AppendChild(calendarButton);

        rootGrid.AppendChild(border);
        rootGrid.AppendChild(contentGrid);

        // Le calendrier : une Popup (fenêtre flottante) avec un vrai
        // Calendar WPF dedans. StaysOpen=false : un clic ailleurs la
        // ferme. Le calendrier garde sa propre largeur naturelle
        // (~190 px), mais la Popup est au moins aussi large que le
        // champ (MinWidth = ActualWidth, voir plus bas) : avant la
        // v53, la Popup plus étroite que le champ laissait dépasser
        // à droite le champ de la carte en dessous — un rectangle
        // blanc quand CalendarBackground n'est pas blanc (P2,
        // image9 du rapport v52). Le Calendar, lui, s'étire à la
        // largeur de la Popup (son fond CalendarBackground couvre
        // tout) et reste centré : seul le tour du calendrier
        // s'élargit, le calendrier lui-même ne change pas de taille.
        FrameworkElementFactory popup = new(typeof(Popup));
        popup.Name = "calendarPopup";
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
        dropBorder.Name = "dropBorder";
        // Fond du calendrier : CalendarBackground, ou blanc si non
        // définie (TargetNullValue). Accepte un ImageBrush pour une
        // image en fond de la Popup (comme Background pour le champ).
        dropBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(CalendarBackground))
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
        // P2 (v53) : largeur minimale = largeur du champ. Sans ça,
        // la Popup (~190 px, la largeur naturelle du calendrier)
        // était plus étroite que le champ (220 px par défaut) et le
        // champ de la carte en dessous dépassait à droite de la
        // Popup : un rectangle blanc dès que CalendarBackground
        // n'était pas blanc. MinWidth (pas Width) : si le champ est
        // plus étroit que le calendrier, c'est le calendrier qui
        // donne la largeur, comme avant.
        dropBorder.SetBinding(
            FrameworkElement.MinWidthProperty,
            new WPF.Data.Binding(nameof(ActualWidth)) { RelativeSource = templatedParent });

        FrameworkElementFactory calendar = new(typeof(Controls.Calendar));
        calendar.Name = "calendar";
        // Fond du calendrier : il suit CalendarBackground (le fond de la
        // Popup). Sinon, le fond interne blanc du Calendar restait visible
        // comme une bordure blanche autour du calendrier quand on changeait
        // le fond de la Popup. Quand CalendarBackground n'est pas définie,
        // le calendrier reste transparent (et c'est le blanc de la Popup
        // qui se voit, comme avant).
        calendar.SetBinding(
            Controls.Control.BackgroundProperty,
            new WPF.Data.Binding(nameof(CalendarBackground))
            {
                RelativeSource = templatedParent,
                TargetNullValue = Media.Brushes.Transparent
            });
        calendar.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));

        // Lignes blanches sur le fond coloré (précision de Samuel
        // le 2026-12-01 : « dans le background ya des ligne
        // blanche sur le background color » — ce n'étaient pas
        // les coins, le clip arrondi plus haut est gardé quand
        // même). Cause : sans style explicite, les cellules de
        // jour du Calendar WPF peignent avec le style du thème
        // Windows (fond et bordure blancs) : dès que
        // CalendarBackground est une couleur, la grille des
        // jours dessine des lignes blanches par-dessus. On
        // impose donc des cellules transparentes, sans bordure :
        // seul CalendarBackground se voit. Les surlignages
        // (survol, sélection, jour actuel) vivent dans les
        // triggers du template par défaut et ne sont pas
        // touchés (aucun Template dans ces styles).
        Style styleJour = new(typeof(CalendarDayButton));
        styleJour.Setters.Add(new Setter(
            Controls.Control.BackgroundProperty, Media.Brushes.Transparent));
        styleJour.Setters.Add(new Setter(
            Controls.Control.BorderBrushProperty, Media.Brushes.Transparent));
        styleJour.Setters.Add(new Setter(
            Controls.Control.BorderThicknessProperty, new Thickness(0)));
        calendar.SetValue(Controls.Calendar.CalendarDayButtonStyleProperty, styleJour);

        // Même traitement pour les boutons mois/année (vue
        // année) et pour le fond interne du CalendarItem : rien
        // ne doit repeindre du blanc par-dessus
        // CalendarBackground.
        Style styleBouton = new(typeof(CalendarButton));
        styleBouton.Setters.Add(new Setter(
            Controls.Control.BackgroundProperty, Media.Brushes.Transparent));
        styleBouton.Setters.Add(new Setter(
            Controls.Control.BorderBrushProperty, Media.Brushes.Transparent));
        styleBouton.Setters.Add(new Setter(
            Controls.Control.BorderThicknessProperty, new Thickness(0)));
        calendar.SetValue(Controls.Calendar.CalendarButtonStyleProperty, styleBouton);

        Style styleItem = new(typeof(CalendarItem));
        styleItem.Setters.Add(new Setter(
            Controls.Control.BackgroundProperty, Media.Brushes.Transparent));
        calendar.SetValue(Controls.Calendar.CalendarItemStyleProperty, styleItem);

        calendar.SetBinding(
            Controls.Calendar.SelectedDateProperty,
            new WPF.Data.Binding(nameof(SelectedDate))
            {
                RelativeSource = templatedParent,
                Mode = WPF.Data.BindingMode.TwoWay
            });
        calendar.SetBinding(
            Controls.Calendar.DisplayDateProperty,
            new WPF.Data.Binding(nameof(DisplayDate))
            {
                RelativeSource = templatedParent,
                Mode = WPF.Data.BindingMode.TwoWay
            });
        calendar.SetBinding(
            Controls.Calendar.FirstDayOfWeekProperty,
            new WPF.Data.Binding(nameof(FirstDayOfWeek)) { RelativeSource = templatedParent });

        dropBorder.AppendChild(calendar);
        popup.AppendChild(dropBorder);
        rootGrid.AppendChild(popup);

        Controls.ControlTemplate template = new(typeof(DatePickerCustom));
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

        // Calendrier ouvert : on garde la bordure de focus tant qu'il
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
