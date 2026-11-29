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
/// flèches + / − pour les heures et les minutes. L'icône est dessinée
/// en code (formes WPF) : sa couleur se change avec ClockIconColor
/// (null = Foreground).
/// SelectedTime = l'heure choisie (null = rien, bindable dans les
/// deux sens) ; TimeFormat = le format d'affichage (défaut "HH:mm",
/// 24 h) ; Watermark = le texte d'aide quand le champ est vide ;
/// MinuteStep = le pas des flèches des minutes (défaut 1).
/// Le format et l'analyse passent par DateTime (comme le DatePicker
/// passe par DateTime) : c'est ce qui permet d'écrire "HH:mm" —
/// TimeSpan, lui, n'accepte que "hh" en minuscules et planterait
/// sur "HH". Le format est appliqué en InvariantCulture (RA10.8) :
/// le ":" du format reste ":" quelle que soit la culture.
/// Règles de saisie (comme le DatePicker, v31) :
///   - champ vide  -> l'heure est EFFACÉE (SelectedTime = null) ;
///   - heure lisible -> elle devient SelectedTime ;
///   - sinon        -> la frappe invalide est jetée : on remet le
///     texte de l'heure actuellement choisie (celle de SelectedTime,
///     pas 00:00).
/// La Popup ne règle que les heures et les minutes : si le format
/// affiche des secondes ("HH:mm:ss"), elles sont conservées telles
/// quelles quand on utilise les flèches (elles ne sont modifiables
/// qu'en tapant dans le champ). C'est volontaire, pas un oubli.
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
///   - pas de HoverBackground / PressedBackground : le bouton horloge
///     a son voile de survol intégré (comme le bouton calendrier du
///     DatePicker), il n'y a pas de fond de champ à changer au survol ;
///   - pas de DisplayTime (l'équivalent du DisplayDate du DatePicker) :
///     la Popup n'a pas de « mois affiché », elle montre toujours
///     l'heure choisie (ou 00:00 si rien n'est choisi) ;
///   - pas de ShowSeconds : les secondes ne s'affichent que si le
///     TimeFormat les contient ("HH:mm:ss") ; voir les questions
///     ouvertes dans API.md.
/// </summary>
public class TimePickerCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// L'heure choisie (null = rien). Bindable dans les deux sens.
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
            new PropertyMetadata(new SolidColorBrush(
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
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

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

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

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
        SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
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
            c.RaiseEvent(new RoutedPropertyChangedEventArgs<TimeSpan?>(
                (TimeSpan?)e.OldValue, (TimeSpan?)e.NewValue, TimeChangedEvent));
        }
    }

    private static void OnTimeFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePickerCustom c)
        {
            c.SyncText();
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
    /// </summary>
    private void SyncText()
    {
        if (_timeTextBox == null) return;
        string format = string.IsNullOrEmpty(TimeFormat) ? "HH:mm" : TimeFormat;
        if (SelectedTime.HasValue)
        {
            try
            {
                _timeTextBox.Text = DateTime.Today.Add(SelectedTime.Value)
                    .ToString(format, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                _timeTextBox.Text = DateTime.Today.Add(SelectedTime.Value)
                    .ToString("HH:mm", CultureInfo.InvariantCulture);
            }
        }
        else
        {
            _timeTextBox.Text = string.Empty;
        }
        RefreshWatermark();
    }

    /// <summary>
    /// Recale le sélecteur (la Popup) sur l'heure choisie : les deux
    /// nombres affichés (heures / minutes). Quand rien n'est choisi
    /// (null), la Popup montre 00:00 comme point de départ — c'est
    /// juste l'affichage, SelectedTime reste null tant qu'on ne touche
    /// pas à une flèche.
    /// </summary>
    private void RefreshPopup()
    {
        if (_hourText == null || _minuteText == null) return;
        TimeSpan time = SelectedTime ?? TimeSpan.Zero;
        _hourText.Text = time.Hours.ToString("00", CultureInfo.InvariantCulture);
        _minuteText.Text = time.Minutes.ToString("00", CultureInfo.InvariantCulture);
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
    /// une analyse libre en secours (ex. : "14h30").
    /// Le format exact utilise InvariantCulture : le ":" du format
    /// reste ":" quelle que soit la culture (RA10.8).
    /// Un format invalide ne plante pas : TryParseExact retourne
    /// faux, on passe aux secours.
    /// </summary>
    private bool TryParseTime(string text, out TimeSpan time)
    {
        string format = string.IsNullOrEmpty(TimeFormat) ? "HH:mm" : TimeFormat;
        string[] formats = { format, "HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss" };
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
        if (TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out time))
        {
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
    /// Le pas des minutes, borné à 1..60 (une valeur hors bornes est
    /// ramenée dans l'intervalle, sans planter).
    /// </summary>
    private int ClampedMinuteStep => Math.Clamp(MinuteStep, 1, 60);

    /// <summary>
    /// Décale les heures de delta (boucle : 23 + 1 = 00, 00 − 1 = 23).
    /// Les minutes et les secondes sont conservées. Si rien n'est
    /// choisi, on part de 00:00.
    /// </summary>
    private void StepHour(int delta)
    {
        TimeSpan current = SelectedTime ?? TimeSpan.Zero;
        int hours = ((current.Hours + delta) % 24 + 24) % 24;
        SelectedTime = new TimeSpan(hours, current.Minutes, current.Seconds);
    }

    /// <summary>
    /// Décale les minutes de delta pas (boucle sur la journée :
    /// 23:59 + 1 min = 00:00). Les secondes sont conservées. Si rien
    /// n'est choisi, on part de 00:00.
    /// </summary>
    private void StepMinute(int delta)
    {
        TimeSpan current = SelectedTime ?? TimeSpan.Zero;
        int total = current.Hours * 60 + current.Minutes + delta * ClampedMinuteStep;
        total = ((total % 1440) + 1440) % 1440;
        SelectedTime = new TimeSpan(total / 60, total % 60, current.Seconds);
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

        if (_clockButton != null) _clockButton.Click += OnButtonClick;
        if (_hourUpButton != null) _hourUpButton.Click += OnHourUpClick;
        if (_hourDownButton != null) _hourDownButton.Click += OnHourDownClick;
        if (_minuteUpButton != null) _minuteUpButton.Click += OnMinuteUpClick;
        if (_minuteDownButton != null) _minuteDownButton.Click += OnMinuteDownClick;
        if (_timeTextBox != null)
        {
            _timeTextBox.LostFocus += OnTextBoxLostFocus;
            _timeTextBox.KeyDown += OnTextBoxKeyDown;
            _timeTextBox.TextChanged += OnTextBoxTextChanged;
        }
        if (_timePopup != null) _timePopup.PlacementTarget = this;

        SyncText();
        RefreshPopup();
        RefreshNeon();
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        IsDropDownOpen = !IsDropDownOpen;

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

    // Valide le texte tapé dans le champ (Entrée ou perte de focus) :
    //   - champ vide  -> l'heure est EFFACÉE (SelectedTime = null) ;
    //   - heure lisible -> elle devient SelectedTime ;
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
            SelectedTime = null;
        }
        else if (TryParseTime(_timeTextBox.Text, out TimeSpan time))
        {
            SelectedTime = time;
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

    /// <summary>
    /// Template des boutons du contrôle (bouton horloge + flèches
    /// de la Popup) : fond transparent, léger voile gris au survol
    /// (comme le bouton œil). Le contenu (l'icône horloge ou la
    /// flèche ▲ / ▼) est affiché par le ContentPresenter.
    /// </summary>
    private static Controls.ControlTemplate BuildIconButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "iconButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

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

        // Survol : léger voile gris (visible sur fond clair : le champ est blanc par défaut).
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "iconButtonBorder",
            Value = new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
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
        // deux colonnes [heures | minutes], chacune avec ses flèches
        // ▲ / ▼ et son nombre, séparées par « : ».
        // StaysOpen=false : un clic ailleurs la ferme. Sa largeur
        // n'est PAS liée à celle du champ : le sélecteur a sa propre
        // largeur naturelle (~150 px), le champ serait trop étroit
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
        dropBorder.SetValue(Controls.Border.BorderBrushProperty, new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        dropBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
        dropBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        // Grille du sélecteur : [heures | ":" | minutes], avec une
        // marge intérieure de 8 (rien ne touche les coins arrondis).
        FrameworkElementFactory pickerGrid = new(typeof(Controls.Grid));
        pickerGrid.SetValue(FrameworkElement.MarginProperty, new Thickness(8));

        FrameworkElementFactory colHours = new(typeof(ColumnDefinition));
        colHours.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        FrameworkElementFactory colSep = new(typeof(ColumnDefinition));
        colSep.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        FrameworkElementFactory colMinutes = new(typeof(ColumnDefinition));
        colMinutes.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        pickerGrid.AppendChild(colHours);
        pickerGrid.AppendChild(colSep);
        pickerGrid.AppendChild(colMinutes);

        // Colonne des heures : [▲ | 14 | ▼].
        FrameworkElementFactory hoursPanel = new(typeof(Controls.StackPanel));
        hoursPanel.SetValue(Controls.Grid.ColumnProperty, 0);
        hoursPanel.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);

        FrameworkElementFactory hourUp = new(typeof(Controls.Button));
        hourUp.Name = "hourUpButton";
        hourUp.SetValue(Controls.Button.ContentProperty, "▲");
        hourUp.SetValue(FrameworkElement.WidthProperty, 48.0);
        hourUp.SetValue(FrameworkElement.HeightProperty, 22.0);
        hourUp.SetValue(Controls.Control.FontSizeProperty, 10.0);
        hourUp.SetValue(Controls.Button.TemplateProperty, BuildIconButtonTemplate());
        hoursPanel.AppendChild(hourUp);

        FrameworkElementFactory hourText = new(typeof(Controls.TextBlock));
        hourText.Name = "hourText";
        hourText.SetValue(Controls.TextBlock.TextProperty, "00");
        hourText.SetValue(Controls.TextBlock.FontSizeProperty, 20.0);
        hourText.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        hourText.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 2, 0, 2));
        hourText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        hoursPanel.AppendChild(hourText);

        FrameworkElementFactory hourDown = new(typeof(Controls.Button));
        hourDown.Name = "hourDownButton";
        hourDown.SetValue(Controls.Button.ContentProperty, "▼");
        hourDown.SetValue(FrameworkElement.WidthProperty, 48.0);
        hourDown.SetValue(FrameworkElement.HeightProperty, 22.0);
        hourDown.SetValue(Controls.Control.FontSizeProperty, 10.0);
        hourDown.SetValue(Controls.Button.TemplateProperty, BuildIconButtonTemplate());
        hoursPanel.AppendChild(hourDown);

        // Le séparateur « : » entre les heures et les minutes.
        FrameworkElementFactory separator = new(typeof(Controls.TextBlock));
        separator.SetValue(Controls.Grid.ColumnProperty, 1);
        separator.SetValue(Controls.TextBlock.TextProperty, ":");
        separator.SetValue(Controls.TextBlock.FontSizeProperty, 20.0);
        separator.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        separator.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 0, 4, 0));
        separator.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

        // Colonne des minutes : [▲ | 30 | ▼].
        FrameworkElementFactory minutesPanel = new(typeof(Controls.StackPanel));
        minutesPanel.SetValue(Controls.Grid.ColumnProperty, 2);
        minutesPanel.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);

        FrameworkElementFactory minuteUp = new(typeof(Controls.Button));
        minuteUp.Name = "minuteUpButton";
        minuteUp.SetValue(Controls.Button.ContentProperty, "▲");
        minuteUp.SetValue(FrameworkElement.WidthProperty, 48.0);
        minuteUp.SetValue(FrameworkElement.HeightProperty, 22.0);
        minuteUp.SetValue(Controls.Control.FontSizeProperty, 10.0);
        minuteUp.SetValue(Controls.Button.TemplateProperty, BuildIconButtonTemplate());
        minutesPanel.AppendChild(minuteUp);

        FrameworkElementFactory minuteText = new(typeof(Controls.TextBlock));
        minuteText.Name = "minuteText";
        minuteText.SetValue(Controls.TextBlock.TextProperty, "00");
        minuteText.SetValue(Controls.TextBlock.FontSizeProperty, 20.0);
        minuteText.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        minuteText.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 2, 0, 2));
        minuteText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        minutesPanel.AppendChild(minuteText);

        FrameworkElementFactory minuteDown = new(typeof(Controls.Button));
        minuteDown.Name = "minuteDownButton";
        minuteDown.SetValue(Controls.Button.ContentProperty, "▼");
        minuteDown.SetValue(FrameworkElement.WidthProperty, 48.0);
        minuteDown.SetValue(FrameworkElement.HeightProperty, 22.0);
        minuteDown.SetValue(Controls.Control.FontSizeProperty, 10.0);
        minuteDown.SetValue(Controls.Button.TemplateProperty, BuildIconButtonTemplate());
        minutesPanel.AppendChild(minuteDown);

        pickerGrid.AppendChild(hoursPanel);
        pickerGrid.AppendChild(separator);
        pickerGrid.AppendChild(minutesPanel);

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
