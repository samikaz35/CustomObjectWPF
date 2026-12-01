// CustomObjectWPF — ToastCustom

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
using System.Windows.Threading;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Coin où le toast se place dans la fenêtre (quand il est posé dans
/// un Grid). BottomLeft = bas-gauche (défaut, la demande),
/// BottomRight = bas-droite, TopLeft = haut-gauche,
/// TopRight = haut-droite. Le contrôle s'aligne tout seul
/// (HorizontalAlignment / VerticalAlignment + Margin 16) selon
/// Position : pas besoin de le positionner à la main.
/// Quand Host est défini (nouveau v53, P24), c'est le coin de
/// L'HÔTE qui est utilisé, comme si l'hôte était la fenêtre.
/// </summary>
public enum ToastPosition
{
    BottomLeft,  // Bas-gauche (défaut)
    BottomRight, // Bas-droite
    TopLeft,     // Haut-gauche
    TopRight     // Haut-droite
}

/// <summary>
/// Petit message qui apparaît dans un coin de la fenêtre : un titre,
/// un texte, un X pour le fermer. Il reste affiché jusqu'au X, ou il
/// disparaît tout seul après un temps (Duration) — avec une barre qui
/// se vide en option. Un clic dessus le ferme (événement Click).
///
/// Classe de base (RA4.1) : Control. WPF n'a pas de toast (pas de
/// notification intégrée) : rien d'hérité ne fait le travail, donc on
/// part de Control et on dessine tout.
///
/// Utilisation de base (XAML — le placer dans le Grid RACINE de la
/// fenêtre, sinon il se place dans le coin de son parent) :
///   &lt;custom:ToastCustom Title="Fichier enregistré" Message="Ton document est sauvegardé." IsOpen="True" /&gt;
///   &lt;custom:ToastCustom Title="Rappel" Message="Ça disparaît dans 5 secondes." Duration="5" IsOpen="True" /&gt;
/// En code : monToast.IsOpen = true; // l'ouvrir
///            monToast.IsOpen = false; // le fermer
///
/// Par défaut, le toast spawn sur les bords (le coin Position de son
/// parent, marge 16 — BottomLeft par défaut). Pour le mettre comme
/// « enfant » d'un conteneur (nouveau v53, P24) : Host pointe vers
/// ce conteneur, et le toast spawn dans le coin Position DE L'HÔTE,
/// comme si l'hôte était la fenêtre :
///   &lt;custom:ToastCustom Title="Bienvenue" Message="Salut !"
///       Host="{Binding ElementName=maCarte}" Position="BottomRight"
///       IsOpen="True" /&gt;
/// Limite (documentée, pas un oubli) : le toast garde sa place dans
/// la mise en page (son emplacement d'origine reste réservé) — le
/// déclarer comme enfant direct d'une Grid (racine, ou celle de
/// l'hôte) pour ne pas laisser de trou visible. Host prend le
/// dessus sur RenderTransform tant que le toast est ouvert.
///
/// NOTE — Opacité (RA4.1) : pas de propriété Opacity ajoutée, c'est
/// la propriété héritée Opacity de UIElement (0 = invisible, 1 =
/// opaque) — elle marche déjà, inutile d'en refaire une.
/// NOTE — pas de Watermark (RA4.5.a) : il n'y a pas de texte à saisir,
/// un texte d'aide n'aurait aucun sens ici. Pas de FocusedBorderBrush
/// non plus : ce n'est pas un champ de saisie, il ne prend pas le
/// focus. Pas de HoverBackground / PressedBackground : le clic ferme
/// le toast, il n'y a pas d'état survol / pressé à colorer — c'est
/// volontaire, pas un oubli.
/// NOTE — Badge (v38) : BadgeText / BadgePosition /
/// BadgeBackground / BadgeForeground posent une pastille dans un
/// coin du toast (même contrat que le Néon, rendu factorisé dans
/// BadgeHelper). BadgeText null = pas de pastille.
/// </summary>
public class ToastCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// Le titre du toast (en gras, en haut). Défaut : "" (vide — la
    /// ligne du titre est masquée tant qu'il n'y a pas de titre).
    /// </summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(ToastCustom),
            new PropertyMetadata(string.Empty, OnTextChanged));

    /// <summary>
    /// Le texte du toast (sous le titre, retour à la ligne
    /// automatique). Défaut : "" (vide — la ligne du texte est
    /// masquée tant qu'il n'y a pas de texte).
    /// </summary>
    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(
            nameof(Message),
            typeof(string),
            typeof(ToastCustom),
            new PropertyMetadata(string.Empty, OnTextChanged));

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control) control.RefreshTextVisibility();
    }

    /// <summary>
    /// Vrai = le toast est affiché, faux = il est caché. Faux par
    /// défaut : il faut mettre IsOpen à vrai (en XAML ou en code)
    /// pour l'ouvrir. Le mettre à faux le ferme (et lève Closed).
    /// La visibilité est gérée par un trigger du template sur IsOpen
    /// (pas une valeur locale en code, pour ne pas bloquer un Style).
    /// </summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(ToastCustom),
            new PropertyMetadata(false, OnIsOpenChanged));

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control)
            control.OnIsOpenChangedInternal((bool)e.OldValue, (bool)e.NewValue);
    }

    /// <summary>
    /// Durée d'affichage en secondes (0 par défaut = reste affiché
    /// jusqu'au X, pas de disparition automatique). Une valeur
    /// négative est ramenée à 0. Quand le temps est écoulé, le toast
    /// se ferme tout seul (IsOpen = false, Closed est levé). Changer
    /// Duration pendant que le toast est ouvert relance le compte
    /// à rebours depuis le début.
    /// </summary>
    public static readonly DependencyProperty DurationProperty =
        DependencyProperty.Register(
            nameof(Duration),
            typeof(double),
            typeof(ToastCustom),
            new PropertyMetadata(0.0, OnDurationChanged, CoerceDuration));

    private static void OnDurationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control) control.OnDurationChangedInternal();
    }

    /// <summary>
    /// Affiche la barre qui se vide pendant Duration (vrai par
    /// défaut). Elle n'apparaît que si une durée est posée
    /// (Duration &gt; 0) ET que le toast est ouvert : sans durée, il
    /// n'y a rien à vider. Une fois vide, le toast disparaît.
    /// </summary>
    public static readonly DependencyProperty ShowProgressBarProperty =
        DependencyProperty.Register(
            nameof(ShowProgressBar),
            typeof(bool),
            typeof(ToastCustom),
            new PropertyMetadata(true, OnShowProgressBarChanged));

    private static void OnShowProgressBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control) control.RefreshProgressBar();
    }

    /// <summary>
    /// Le coin de la fenêtre où le toast se place. Défaut :
    /// BottomLeft (bas-gauche). Le contrôle s'aligne tout seul
    /// (HorizontalAlignment / VerticalAlignment + Margin 16, l'écart
    /// au bord de la fenêtre) — pour un autre écart, pose Margin
    /// APRÈS Position dans le XAML (le dernier attribut posé gagne).
    /// </summary>
    public static readonly DependencyProperty PositionProperty =
        DependencyProperty.Register(
            nameof(Position),
            typeof(ToastPosition),
            typeof(ToastCustom),
            new PropertyMetadata(ToastPosition.BottomLeft, OnPositionChanged));

    private static void OnPositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control)
        {
            control.ApplyPosition();
            // Coin changé pendant que le toast est ancré à un hôte :
            // on le repositionne tout de suite.
            control.MettreAJourPositionHote();
        }
    }

    /// <summary>
    /// Le conteneur dont le toast devient « l'enfant » (nouveau v53,
    /// P24) : quand Host est défini, le toast s'affiche dans le coin
    /// Position DE L'HÔTE (marge 16, comme dans une fenêtre), comme
    /// si l'hôte était la fenêtre — peu importe où le toast est
    /// déclaré dans le XAML. null (défaut) = le comportement
    /// d'avant : le toast s'aligne dans le coin de son parent direct
    /// (à placer dans le Grid racine de la fenêtre pour qu'il spawn
    /// sur les bords de l'écran). L'hôte peut être n'importe quel
    /// FrameworkElement (une carte, un panneau, la fenêtre elle-même).
    /// Le suivi est actif tant que le toast est ouvert (LayoutUpdated)
    /// : si l'hôte bouge ou change de taille, le toast suit.
    /// </summary>
    public static readonly DependencyProperty HostProperty =
        DependencyProperty.Register(
            nameof(Host),
            typeof(FrameworkElement),
            typeof(ToastCustom),
            new PropertyMetadata(null, OnHostChanged));

    private static void OnHostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control) control.OnHostChangedInternal();
    }

    /// <summary>
    /// Affiche le bouton X pour fermer le toast (vrai par défaut).
    /// Faux : pas de X, le toast ne se ferme que par un clic dessus,
    /// par la fin de Duration, ou en code (IsOpen = false).
    /// </summary>
    public static readonly DependencyProperty ShowCloseButtonProperty =
        DependencyProperty.Register(
            nameof(ShowCloseButton),
            typeof(bool),
            typeof(ToastCustom),
            new PropertyMetadata(true));

    /// <summary>
    /// Couleur du titre. Défaut : null = Foreground (noir par
    /// défaut), via FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty TitleForegroundProperty =
        DependencyProperty.Register(
            nameof(TitleForeground),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur du texte. Défaut : null = Foreground (noir par
    /// défaut), via FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty MessageForegroundProperty =
        DependencyProperty.Register(
            nameof(MessageForeground),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur de la barre qui se vide. Défaut : null = Foreground
    /// (noir par défaut), via FirstNonNullBrushConverter (RA5.1).
    /// Le fond de la piste se règle avec ProgressTrackBrush
    /// (gris clair #FFE5E5E5 par défaut).
    /// </summary>
    public static readonly DependencyProperty ProgressBarBrushProperty =
        DependencyProperty.Register(
            nameof(ProgressBarBrush),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Hauteur de la barre qui se vide, en px. Défaut : 4.
    /// </summary>
    public static readonly DependencyProperty ProgressBarHeightProperty =
        DependencyProperty.Register(
            nameof(ProgressBarHeight),
            typeof(double),
            typeof(ToastCustom),
            new PropertyMetadata(4.0));

    /// <summary>
    /// Fond de la piste de la barre qui se vide (le fond derrière
    /// le remplissage). Défaut : null = gris clair #FFE5E5E5
    /// (posé en code par RefreshProgressTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ProgressTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ProgressTrackBrush),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null, OnProgressTrackBrushChanged));

    private static void OnProgressTrackBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control) control.RefreshProgressTrackBrush();
    }

    /// <summary>
    /// Coins arrondis de la barre qui se vide (piste + remplissage).
    /// Défaut : 2 (coins légèrement arrondis). 0 = coins vifs.
    /// </summary>
    public static readonly DependencyProperty ProgressBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ProgressBarCornerRadius),
            typeof(CornerRadius),
            typeof(ToastCustom),
            new PropertyMetadata(new CornerRadius(2)));

    /// <summary>
    /// Arrondit les coins du toast. Défaut : 8 (coins légèrement
    /// arrondis). 0 = coins vifs.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ToastCustom),
            new PropertyMetadata(new CornerRadius(8)));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ToastCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ToastCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    /// <summary>
    /// Rayon de flou du néon. Défaut : 20 (RA5.8.1 — harmonisé, comme
    /// tous les autres contrôles ; jamais 12).
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ToastCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control) control.RefreshNeon();
    }

    /// <summary>
    /// Texte de la pastille de badge (v38, comme le Néon : même
    /// contrat sur tous les contrôles). Défaut : null = pas de
    /// pastille. "" = un point sans texte (12 x 12).
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ToastCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    /// <summary>
    /// Coin où se place la pastille de badge. Défaut : TopRight
    /// (la pastille déborde de 10 px hors du coin).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ToastCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgeChanged));

    /// <summary>
    /// Fond de la pastille de badge. Défaut : null = #FFE53935
    /// (rouge, posé par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    /// <summary>
    /// Couleur du texte de la pastille de badge. Défaut : null =
    /// White (blanc, posé par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ToastCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeChanged));


    private static void OnBadgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control) control.RefreshBadge();
    }

    #endregion

    #region Événements Click / Closed / Opened

    /// <summary>
    /// Se déclenche quand on clique sur le toast (n'importe où sauf
    /// sur le X — le X ferme sans lever Click). Le clic ferme le
    /// toast juste après (IsOpen = false, Closed est levé ensuite).
    /// En XAML : Click="MonToast_Click".
    /// En code : monToast.Click += (s, e) => { /* faire quelque chose */ };
    /// </summary>
    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Click),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ToastCustom));

    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le toast disparaît (clic dessus, clic sur
    /// le X, fin de Duration, ou IsOpen mis à faux en code).
    /// En XAML : Closed="MonToast_Closed".
    /// </summary>
    public static readonly RoutedEvent ClosedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Closed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ToastCustom));

    public event RoutedEventHandler Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le toast apparaît (IsOpen passe à vrai :
    /// code ou Binding), le pendant de Closed (nouveau v54).
    /// En XAML : Opened="MonToast_Opened".
    /// </summary>
    public static readonly RoutedEvent OpenedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Opened),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ToastCustom));

    public event RoutedEventHandler Opened
    {
        add => AddHandler(OpenedEvent, value);
        remove => RemoveHandler(OpenedEvent, value);
    }

    #endregion

    #region Propriétés

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public double Duration
    {
        get => (double)GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    public bool ShowProgressBar
    {
        get => (bool)GetValue(ShowProgressBarProperty);
        set => SetValue(ShowProgressBarProperty, value);
    }

    public ToastPosition Position
    {
        get => (ToastPosition)GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    public FrameworkElement? Host
    {
        get => (FrameworkElement?)GetValue(HostProperty);
        set => SetValue(HostProperty, value);
    }

    public bool ShowCloseButton
    {
        get => (bool)GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, value);
    }

    public Brush? TitleForeground
    {
        get => (Brush?)GetValue(TitleForegroundProperty);
        set => SetValue(TitleForegroundProperty, value);
    }

    public Brush? MessageForeground
    {
        get => (Brush?)GetValue(MessageForegroundProperty);
        set => SetValue(MessageForegroundProperty, value);
    }

    public Brush? ProgressBarBrush
    {
        get => (Brush?)GetValue(ProgressBarBrushProperty);
        set => SetValue(ProgressBarBrushProperty, value);
    }

    public double ProgressBarHeight
    {
        get => (double)GetValue(ProgressBarHeightProperty);
        set => SetValue(ProgressBarHeightProperty, value);
    }

    public Brush? ProgressTrackBrush
    {
        get => (Brush?)GetValue(ProgressTrackBrushProperty);
        set => SetValue(ProgressTrackBrushProperty, value);
    }

    public CornerRadius ProgressBarCornerRadius
    {
        get => (CornerRadius)GetValue(ProgressBarCornerRadiusProperty);
        set => SetValue(ProgressBarCornerRadiusProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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

    #endregion

    #region Constructeur

    public ToastCustom()
    {
        Template = BuildTemplate();
        // Thème blanc par défaut (RA5.7) : fond blanc, texte noir,
        // bordure gris clair #FFABADB3.
        // Background : SetCurrentValue (pas hérité, un Style peut
        // toujours le poser — RA5.3). Foreground : SetValue, parce que
        // SetCurrentValue perd contre l'héritage (RA5.4) — dit
        // franchement ici : un attribut XAML reprend le dessus, mais
        // un Setter de Style ne peut pas écraser ce noir par défaut.
        // BorderBrush / BorderThickness : SetCurrentValue (RA5.3).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        SetCurrentValue(BorderBrushProperty,
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        // Largeur raisonnable pour un toast : pas trop étroit, pas
        // toute la fenêtre — SetCurrentValue, un Width en XAML reprend
        // le dessus (RA5.3).
        SetCurrentValue(MinWidthProperty, 240.0);
        SetCurrentValue(MaxWidthProperty, 400.0);
        // Le minuteur est créé une fois ici, son Tick est branché une
        // fois pour toutes (pas de réabonnement à chaque ouverture).
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += Timer_Tick;
        ApplyPosition();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Ouverture / fermeture / minuteur

    // Minuteur de la disparition automatique : un DispatcherTimer
    // à 16 ms (~60 images/s), qui recalcule le temps restant à
    // chaque tick. Le remplissage est animé par ScaleX (un
    // RenderTransform créé en code, RA6.6 — celui du template
    // serait gelé), pas par Width : modifier Width à chaque tick
    // relancerait un layout complet, ScaleX ne touche qu'au rendu.
    // À 50 ms + Width, c'était 20 images/s avec un layout à chaque
    // tick : saccadé à l'œil.
    private readonly DispatcherTimer _timer;
    private DateTime _openedAt;

    private void OnIsOpenChangedInternal(bool oldValue, bool newValue)
    {
        if (newValue)
        {
            StartTimer();
            UpdateProgressFill(1.0);
            // Ouvert avec un hôte : on commence à le suivre (P24).
            DemarrerSuiviHote();
        }
        else
        {
            StopTimer();
            // Fermé : on arrête de suivre l'hôte et on rend sa
            // transformation (le toast reprend sa place normale).
            ArreterSuiviHote();
        }

        RefreshProgressBar();

        // Closed seulement sur la transition vrai -> faux (pas à la
        // construction, IsOpen y est déjà faux).
        if (oldValue && !newValue)
        {
            RaiseEvent(new RoutedEventArgs(ClosedEvent, this));
        }

        // Opened seulement sur la transition faux -> vrai.
        if (!oldValue && newValue)
        {
            RaiseEvent(new RoutedEventArgs(OpenedEvent, this));
        }
    }

    // Durée négative, NaN ou infinie : ramenée à 0 en valeur
    // effective (coercition, v54 lot G — avant, le callback
    // réécrivait Duration via SetValue, ce qui détruisait un
    // Binding). Une durée négative n'a pas de sens ; 0 = reste
    // affiché jusqu'au X, et l'infini veut dire la même chose.
    private static object CoerceDuration(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) && v > 0 ? v : 0.0;
    }

    private void OnDurationChangedInternal()
    {
        // Changer la durée pendant que le toast est ouvert relance
        // le compte à rebours depuis le début.
        if (IsOpen) StartTimer();
        RefreshProgressBar();
    }

    private void StartTimer()
    {
        // Pas de durée = pas de minuteur (le toast reste jusqu'au X).
        if (Duration <= 0 || !IsOpen)
        {
            StopTimer();
            return;
        }

        _openedAt = DateTime.Now;
        _timer.Start();
    }

    private void StopTimer()
    {
        _timer.Stop();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        // Temps restant = durée − temps écoulé depuis l'ouverture.
        double remaining = Duration - (DateTime.Now - _openedAt).TotalSeconds;
        if (remaining <= 0)
        {
            // Temps écoulé : le toast se ferme tout seul (IsOpen =
            // false lève Closed via son propre callback).
            // SetCurrentValue : la fermeture met à jour la source
            // d'un Binding TwoWay sur IsOpen au lieu de le détruire.
            SetCurrentValue(IsOpenProperty, false);
            return;
        }

        UpdateProgressFill(remaining / Duration);
    }

    #endregion

    #region Position (le toast s'aligne tout seul)

    // Position = l'alignement + une marge de 16 px (l'écart au bord
    // de la fenêtre). Posé ici en code à chaque changement de
    // Position : pour un autre écart, mettre Margin APRÈS Position
    // dans le XAML (le dernier attribut posé gagne).
    private void ApplyPosition()
    {
        switch (Position)
        {
            case ToastPosition.BottomLeft:
                HorizontalAlignment = HorizontalAlignment.Left;
                VerticalAlignment = VerticalAlignment.Bottom;
                break;
            case ToastPosition.BottomRight:
                HorizontalAlignment = HorizontalAlignment.Right;
                VerticalAlignment = VerticalAlignment.Bottom;
                break;
            case ToastPosition.TopLeft:
                HorizontalAlignment = HorizontalAlignment.Left;
                VerticalAlignment = VerticalAlignment.Top;
                break;
            case ToastPosition.TopRight:
                HorizontalAlignment = HorizontalAlignment.Right;
                VerticalAlignment = VerticalAlignment.Top;
                break;
        }
        Margin = new Thickness(16);
    }

    #endregion

    #region Hôte (le toast comme enfant d'un conteneur, nouveau v53, P24)

    // Translation qui déplace le RENDU du toast vers le coin choisi
    // de l'hôte (la mise en page, elle, ne bouge pas : le toast
    // garde sa place d'origine — voir la limite dans le doc de la
    // classe). Une seule instance, créée une fois, posée sur
    // RenderTransform tant que le suivi est actif.
    private readonly TranslateTransform _hoteTransform = new();

    // Le suivi est-il actif (toast ouvert ET hôte défini) ? Évite
    // de brancher LayoutUpdated deux fois et de rendre une
    // transformation qu'on n'a pas posée.
    private bool _suiviHoteActif;

    // L'hôte a changé : si le toast est ouvert, on (re)démarre le
    // suivi vers le nouvel hôte ; sinon, rien ne se passe pour
    // l'instant (le suivi démarrera à l'ouverture, voir
    // OnIsOpenChangedInternal). Si le nouvel hôte est null, on
    // arrête le suivi et le toast reprend sa place normale.
    private void OnHostChangedInternal()
    {
        if (IsOpen && Host != null) DemarrerSuiviHote();
        else ArreterSuiviHote();
    }

    // Démarre le suivi de l'hôte : la translation est posée sur le
    // contrôle et recalculée à chaque LayoutUpdated (l'hôte peut
    // bouger, changer de taille, ou la fenêtre peut défiler — même
    // principe que SuivreCible du ComboBoxCustom pour sa Popup).
    private void DemarrerSuiviHote()
    {
        if (Host == null || ReferenceEquals(Host, this)) return;
        if (_suiviHoteActif) return;
        _suiviHoteActif = true;
        RenderTransform = _hoteTransform;
        LayoutUpdated += SuivreHote;
        MettreAJourPositionHote();
    }

    // Arrête le suivi : on se désabonne et on rend la transformation
    // (le toast reprend sa place normale — sauf si quelqu'un d'autre
    // a posé son propre RenderTransform entre-temps, on ne touche
    // alors à rien).
    private void ArreterSuiviHote()
    {
        if (!_suiviHoteActif) return;
        _suiviHoteActif = false;
        LayoutUpdated -= SuivreHote;
        if (ReferenceEquals(RenderTransform, _hoteTransform)) RenderTransform = null;
    }

    private void SuivreHote(object? sender, EventArgs e)
    {
        MettreAJourPositionHote();
    }

    /// <summary>
    /// Recalcule la translation vers le coin choisi (Position) de
    /// l'hôte, avec la même marge de 16 px que le placement normal.
    /// Les positions à l'écran (PointToScreen, en pixels d'écran)
    /// sont comparées puis reconverties en DIPs pour la translation.
    /// Ne fait rien si le toast n'est pas ouvert, pas chargé, pas
    /// raccordé à une fenêtre, ou si l'hôte n'a pas de taille —
    /// le prochain LayoutUpdated réessaiera, sans planter
    /// (PointToScreen exige une PresentationSource : on attrape
    /// l'exception au lieu de planter le chargement).
    /// </summary>
    private void MettreAJourPositionHote()
    {
        if (Host == null || !IsOpen || !_suiviHoteActif) return;
        if (ReferenceEquals(Host, this)) return;
        try
        {
            PresentationSource? source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget == null) return;
            if (PresentationSource.FromVisual(Host) == null) return;
            double largeurToast = ActualWidth > 0 ? ActualWidth : DesiredSize.Width;
            double hauteurToast = ActualHeight > 0 ? ActualHeight : DesiredSize.Height;
            if (largeurToast <= 0 || hauteurToast <= 0) return;
            double largeurHote = Host.RenderSize.Width;
            double hauteurHote = Host.RenderSize.Height;
            if (largeurHote <= 0 || hauteurHote <= 0) return;

            const double marge = 16.0;
            double x = Position switch
            {
                ToastPosition.BottomRight or ToastPosition.TopRight => largeurHote - largeurToast - marge,
                _ => marge
            };
            double y = Position switch
            {
                ToastPosition.BottomLeft or ToastPosition.BottomRight => hauteurHote - hauteurToast - marge,
                _ => marge
            };

            Point coinHoteEcran = Host.PointToScreen(new Point(x, y));
            Point coinToastEcran = PointToScreen(new Point(0, 0));
            Vector decalageEcran = coinHoteEcran - coinToastEcran;
            Vector decalage = source.CompositionTarget.TransformFromDevice.Transform(decalageEcran);
            _hoteTransform.X = decalage.X;
            _hoteTransform.Y = decalage.Y;
        }
        catch (InvalidOperationException)
        {
            // Pas encore raccordé à une fenêtre : on réessaiera au
            // prochain LayoutUpdated, sans planter.
        }
    }

    #endregion

    #region Néon (lueur sur le fond, pas de texte à flouter)

    // La lueur est appliquée sur le Border de fond ("glowBorder"),
    // PAS sur le contrôle entier (RA8.1 / RA8.2 : un effet sur le
    // contrôle entier désactive ClearType et floute le texte).
    // CAUSE DU FLOU (v38) : en v37 le contenu (titre + texte + X
    // + barre) était ENFANT de "glowBorder", donc le
    // DropShadowEffect posé sur ce Border rasterisait tout le
    // sous-arbre — le texte y passait aussi. Depuis v38,
    // "glowBorder" est une couche VIDE, sœur du contenu (même
    // pattern que ButtonCustom / CardCustom) : l'effet ne touche
    // que le fond, le contenu au-dessus reste net.
    private Grid? _rootGrid;
    private Controls.Border? _glowBorder;
    private Controls.TextBlock? _titleText;
    private Controls.TextBlock? _messageText;
    private Controls.Button? _closeButton;
    private Controls.Border? _progressTrack;
    private Controls.Border? _progressFill;
    private Controls.Border? _badge; // pastille de badge (v38 — créée dans OnApplyTemplate, rendu par BadgeHelper)

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué — RA6.3, même pattern que NumericUpDownCustom et
        // DatePickerCustom).
        if (_rootGrid != null)
        {
            _rootGrid.MouseLeftButtonDown -= RootGrid_MouseLeftButtonDown;
        }
        if (_closeButton != null)
        {
            _closeButton.Click -= CloseButton_Click;
        }
        if (_progressTrack != null)
        {
            _progressTrack.SizeChanged -= ProgressTrack_SizeChanged;
        }

        _rootGrid = Template.FindName("rootGrid", this) as Grid;
        _glowBorder = Template.FindName("glowBorder", this) as Controls.Border;
        _titleText = Template.FindName("titleText", this) as Controls.TextBlock;
        _messageText = Template.FindName("messageText", this) as Controls.TextBlock;
        _closeButton = Template.FindName("closeButton", this) as Controls.Button;
        _progressTrack = Template.FindName("progressTrack", this) as Controls.Border;
        _progressFill = Template.FindName("progressFill", this) as Controls.Border;

        if (_rootGrid != null)
        {
            // Handler souris sur la grille RACINE (RA7.1) : toute la
            // surface du toast réagit au clic, pas juste le texte.
            _rootGrid.MouseLeftButtonDown += RootGrid_MouseLeftButtonDown;
        }
        if (_closeButton != null)
        {
            _closeButton.Click += CloseButton_Click;
        }
        if (_progressTrack != null)
        {
            _progressTrack.SizeChanged += ProgressTrack_SizeChanged;
        }
        if (_progressFill != null)
        {
            // Transform créé en code (RA6.6) : celui du template
            // serait gelé, on ne pourrait pas animer son ScaleX.
            // Origine à gauche : la barre se vide de droite à gauche.
            _progressFill.RenderTransformOrigin = new Point(0, 0.5);
            _progressFill.RenderTransform = new ScaleTransform(1, 1);
        }

        // Pastille de badge (v38, contrat BadgeHelper) : créée une
        // fois ici, ajoutée en dernier enfant de la grille racine
        // (au-dessus du contenu), positionnée par RefreshBadge().
        // Élément séparé de _glowBorder (le fond néon) — ne pas
        // confondre. Le template est réappliqué avec un nouvel
        // arbre visuel, donc la pastille est recréée à chaque fois.
        _badge = BadgeHelper.CreateBadge();
        if (_rootGrid != null && !_rootGrid.Children.Contains(_badge))
        {
            _rootGrid.Children.Add(_badge);
        }

        RefreshNeon();
        // État visuel initial à partir des valeurs actuelles (RA6.2) :
        // IsOpen / Title / Message ont pu être posés en XAML avant
        // que le template existe.
        ApplyPosition();
        RefreshTextVisibility();
        RefreshProgressBar();
        RefreshProgressTrackBrush();
        RefreshBadge();
        if (IsOpen) StartTimer();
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

    #region Badge (pastille dans un coin, comme le Néon)

    // Pastille de badge (v38) : 4 DPs (BadgeText / BadgePosition /
    // BadgeBackground / BadgeForeground), rendu factorisé dans
    // BadgeHelper (Common.cs) — ce contrôle ne fait que créer la
    // pastille une fois (OnApplyTemplate) et la rafraîchir ici.
    // BadgeText null = pas de pastille ; "" = point 12 x 12.
    private void RefreshBadge()
    {
        // Template pas encore appliqué (DPs posés en XAML pendant
        // le parsing, RA6.1 / RA6.4) : OnApplyTemplate s'en occupera.
        if (_badge == null) return;

        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Texte : masquer les lignes vides

    // Titre ou texte vide : la ligne est masquée (sinon un TextBlock
    // vide laisse quand même un blanc d'une ligne de haut).
    private void RefreshTextVisibility()
    {
        // Template pas encore appliqué (Title / Message posés en XAML
        // pendant le parsing, RA6.1 / RA6.4) : rien à masquer pour
        // l'instant, OnApplyTemplate s'en occupera.
        if (_titleText == null || _messageText == null) return;

        _titleText.Visibility = string.IsNullOrEmpty(Title)
            ? Visibility.Collapsed : Visibility.Visible;
        _messageText.Visibility = string.IsNullOrEmpty(Message)
            ? Visibility.Collapsed : Visibility.Visible;
    }

    #endregion

    #region Barre de progression : se vide, puis le toast disparaît

    // Visible seulement si une durée est posée (Duration > 0) ET que
    // la barre est demandée (ShowProgressBar) ET que le toast est
    // ouvert. Sans durée, il n'y a rien à vider.
    private void RefreshProgressBar()
    {
        if (_progressTrack == null) return;

        bool visible = IsOpen && ShowProgressBar && Duration > 0;
        _progressTrack.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (!visible) return;

        // Fraction restante : 1 à l'ouverture, 0 à la fermeture.
        double fraction = 1.0;
        if (_timer.IsEnabled && Duration > 0)
        {
            fraction = 1.0 - (DateTime.Now - _openedAt).TotalSeconds / Duration;
        }
        UpdateProgressFill(fraction);
    }

    private void UpdateProgressFill(double fraction)
    {
        if (_progressTrack == null || _progressFill == null) return;

        // Borne à [0, 1] (RA7.4 : pas de division par zéro — Duration
        // est > 0 ici, le minuteur ne tourne que dans ce cas).
        fraction = double.IsNaN(fraction) ? 0 : Math.Max(0, Math.Min(1, fraction));

        // La largeur de la piste n'est connue qu'une fois le toast
        // mesuré : si elle vaut 0, on attend le SizeChanged de la
        // piste (qui rappelle RefreshProgressBar).
        double trackWidth = _progressTrack.ActualWidth;
        if (trackWidth <= 0) return;

        // Le remplissage fait toujours la largeur pleine de la piste
        // (posé ici : une seule fois par taille de piste, le test
        // évite de retoucher Width à chaque tick) et c'est son
        // ScaleX qui montre la fraction restante : pas de layout à
        // chaque tick, juste du rendu — la barre est fluide.
        if (_progressFill.Width != trackWidth)
        {
            _progressFill.Width = trackWidth;
        }

        if (_progressFill.RenderTransform is ScaleTransform scale)
        {
            scale.ScaleX = fraction;
        }
    }

    // Fond de la piste : ProgressTrackBrush, ou gris clair #FFE5E5E5
    // si null. Posé en code (pas en binding) : le repli n'est pas
    // une propriété du contrôle, c'est une couleur fixe — un
    // FirstNonNullBinding renverrait UnsetValue et laisserait la
    // piste transparente.
    private void RefreshProgressTrackBrush()
    {
        if (_progressTrack == null) return;

        _progressTrack.Background = ProgressTrackBrush
            ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE5E5E5"));
    }

    private void ProgressTrack_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshProgressBar();
    }

    #endregion

    #region Template

    // Premier pinceau non nul (RA5.1) : TitleForeground, sinon
    // Foreground ; etc. Le convertisseur est sans état, une seule
    // instance suffit.
    private static readonly FirstNonNullBrushConverter FirstNonNullConverter = new();

    private static WPF.Data.Binding TemplatedParentBinding(string propertyName)
    {
        return new WPF.Data.Binding(propertyName)
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        };
    }

    private static MultiBinding FirstNonNullBinding(params string[] propertyNames)
    {
        MultiBinding binding = new() { Converter = FirstNonNullConverter };
        foreach (string name in propertyNames)
        {
            binding.Bindings.Add(TemplatedParentBinding(name));
        }
        return binding;
    }

    // Template minimal du X : un Border 24 x 24 (fond transparent)
    // + le « ✕ » centré. Le survol et l'appui colorent le Border,
    // donc la zone colorée = exactement le bouton (RA7.1 : la zone
    // cliquable / de survol couvre le contrôle, ni plus ni moins).
    private static Controls.ControlTemplate BuildCloseButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "closeBg";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
        border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(4));

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);
        border.AppendChild(presenter);

        Controls.ControlTemplate template = new(typeof(Controls.Button));
        template.VisualTree = border;

        // Survol : léger voile sombre (12 % noir) sur tout le bouton.
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "closeBg",
            Value = new SolidColorBrush(Color.FromArgb(0x1F, 0, 0, 0))
        });
        template.Triggers.Add(hoverTrigger);

        // Appui : voile un peu plus marqué (20 % noir).
        Trigger pressedTrigger = new()
        {
            Property = Controls.Primitives.ButtonBase.IsPressedProperty,
            Value = true
        };
        pressedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "closeBg",
            Value = new SolidColorBrush(Color.FromArgb(0x33, 0, 0, 0))
        });
        template.Triggers.Add(pressedTrigger);

        return template;
    }

    private static Controls.ControlTemplate BuildTemplate()
    {
        // Grille racine : fond Transparent (pas null) pour que toute
        // sa surface reçoive les clics (RA7.1) — une grille sans fond
        // ne capte pas la souris dans ses zones vides.
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "rootGrid";
        grid.SetValue(Controls.Grid.BackgroundProperty, Media.Brushes.Transparent);

        // Border de fond : porte le fond, les coins, la bordure et le
        // néon. C'est une couche VIDE, sœur du contenu (RA8.1 —
        // jamais d'effet sur le contrôle entier, sinon le texte
        // floute, RA8.2) : en v37 le contenu était son enfant, donc
        // l'effet rasterisait aussi le texte. Voir la région Néon.
        FrameworkElementFactory glowBorder = new(typeof(Controls.Border));
        glowBorder.Name = "glowBorder";
        glowBorder.SetBinding(
            Controls.Border.BackgroundProperty, TemplatedParentBinding(nameof(Background)));
        glowBorder.SetBinding(
            Controls.Border.CornerRadiusProperty, TemplatedParentBinding(nameof(CornerRadius)));
        glowBorder.SetBinding(
            Controls.Border.BorderBrushProperty, TemplatedParentBinding(nameof(BorderBrush)));
        glowBorder.SetBinding(
            Controls.Border.BorderThicknessProperty, TemplatedParentBinding(nameof(BorderThickness)));

        // Contenu : marge de 12 px pour que le texte ne touche pas
        // les bords, titre + texte + barre de progression.
        FrameworkElementFactory panel = new(typeof(Controls.StackPanel));
        panel.SetValue(FrameworkElement.MarginProperty, new Thickness(12));

        // Rangée titre / texte + X : un DockPanel (le X à droite,
        // le texte remplit le reste — pas de ColumnDefinitions à
        // construire en code, un DockPanel suffit).
        FrameworkElementFactory contentDock = new(typeof(Controls.DockPanel));
        contentDock.SetValue(Controls.DockPanel.LastChildFillProperty, true);

        // Bouton X : ferme le toast sans lever Click (voir
        // RootGrid_MouseLeftButtonDown, qui ignore les clics venant
        // du X). Fond transparent, pas de bordure : juste le « ✕ ».
        // Zone de hover EXACTEMENT le bouton (v38) : taille fixe
        // 24 x 24, Padding 0, et un template minimal maison — le
        // template par défaut du Button ajoute son propre chrome
        // (bordure + Padding), et l'ancien Padding (6, 0, 0, 0)
        // décalait le « ✕ » de 6 px vers la droite : le survol
        // paraissait décalé par rapport au glyphe.
        FrameworkElementFactory closeButton = new(typeof(Controls.Button));
        closeButton.Name = "closeButton";
        closeButton.SetValue(Controls.Button.ContentProperty, "✕");
        closeButton.SetValue(Controls.Button.BackgroundProperty, Media.Brushes.Transparent);
        closeButton.SetValue(Controls.Button.BorderThicknessProperty, new Thickness(0));
        closeButton.SetValue(Controls.Button.PaddingProperty, new Thickness(0));
        closeButton.SetValue(FrameworkElement.WidthProperty, 24.0);
        closeButton.SetValue(FrameworkElement.HeightProperty, 24.0);
        closeButton.SetValue(Controls.Control.FontSizeProperty, 16.0);
        closeButton.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Top);
        closeButton.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        closeButton.SetValue(Controls.DockPanel.DockProperty, Controls.Dock.Right);
        closeButton.SetValue(Controls.Button.TemplateProperty, BuildCloseButtonTemplate());
        closeButton.SetBinding(
            Controls.Control.ForegroundProperty, TemplatedParentBinding(nameof(Foreground)));
        closeButton.SetBinding(
            UIElement.VisibilityProperty,
            new WPF.Data.Binding(nameof(ShowCloseButton))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent),
                Converter = new BooleanToVisibilityConverter()
            });

        // Titre + texte : un StackPanel qui remplit le reste.
        FrameworkElementFactory textPanel = new(typeof(Controls.StackPanel));

        FrameworkElementFactory title = new(typeof(Controls.TextBlock));
        title.Name = "titleText";
        title.SetValue(Controls.TextBlock.FontWeightProperty, FontWeights.Bold);
        title.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 2));
        title.SetBinding(
            Controls.TextBlock.TextProperty, TemplatedParentBinding(nameof(Title)));
        title.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            FirstNonNullBinding(nameof(TitleForeground), nameof(Foreground)));

        FrameworkElementFactory message = new(typeof(Controls.TextBlock));
        message.Name = "messageText";
        message.SetValue(Controls.TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        message.SetBinding(
            Controls.TextBlock.TextProperty, TemplatedParentBinding(nameof(Message)));
        message.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            FirstNonNullBinding(nameof(MessageForeground), nameof(Foreground)));

        textPanel.AppendChild(title);
        textPanel.AppendChild(message);

        contentDock.AppendChild(closeButton);
        contentDock.AppendChild(textPanel);
        panel.AppendChild(contentDock);

        // Barre de progression : la piste (fond = ProgressTrackBrush,
        // gris clair #FFE5E5E5 par défaut, posé en code par
        // RefreshProgressTrackBrush) + le remplissage (animé par
        // ScaleX à chaque tick du minuteur, voir UpdateProgressFill).
        // En retrait du bord (dans le StackPanel à 12 px), donc pas
        // de conflit avec les coins arrondis du Border.
        FrameworkElementFactory progressTrack = new(typeof(Controls.Border));
        progressTrack.Name = "progressTrack";
        progressTrack.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 8, 0, 0));
        progressTrack.SetValue(Controls.Border.BackgroundProperty,
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE5E5E5")));
        progressTrack.SetBinding(
            Controls.Border.CornerRadiusProperty, TemplatedParentBinding(nameof(ProgressBarCornerRadius)));
        progressTrack.SetBinding(
            FrameworkElement.HeightProperty, TemplatedParentBinding(nameof(ProgressBarHeight)));

        FrameworkElementFactory progressFill = new(typeof(Controls.Border));
        progressFill.Name = "progressFill";
        progressFill.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
        progressFill.SetBinding(
            Controls.Border.CornerRadiusProperty, TemplatedParentBinding(nameof(ProgressBarCornerRadius)));
        progressFill.SetBinding(
            FrameworkElement.HeightProperty, TemplatedParentBinding(nameof(ProgressBarHeight)));
        progressFill.SetBinding(
            Controls.Border.BackgroundProperty,
            FirstNonNullBinding(nameof(ProgressBarBrush), nameof(Foreground)));

        progressTrack.AppendChild(progressFill);
        panel.AppendChild(progressTrack);

        // Le fond (avec la lueur) DERRIÈRE, le contenu DEVANT : deux
        // enfants de la grille, pas un parent et son enfant — sinon
        // l'effet du fond floute le contenu (voir la région Néon).
        grid.AppendChild(glowBorder);
        grid.AppendChild(panel);

        Controls.ControlTemplate template = new(typeof(ToastCustom));
        template.VisualTree = grid;

        // Fermé = caché (IsOpen faux -> la grille racine disparaît ;
        // le contrôle ne prend plus de place). Géré par trigger, pas
        // par une valeur locale en code (RA6.5 : une valeur locale
        // bloquerait ce trigger).
        Trigger closedTrigger = new()
        {
            Property = IsOpenProperty,
            Value = false
        };
        closedTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "rootGrid",
            Value = Visibility.Collapsed
        });
        template.Triggers.Add(closedTrigger);

        // Désactivé : contrôle estompé (comme RatingCustom).
        Trigger disabledTrigger = new()
        {
            Property = UIElement.IsEnabledProperty,
            Value = false
        };
        disabledTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            TargetName = "rootGrid",
            Value = 0.5
        });
        template.Triggers.Add(disabledTrigger);

        return template;
    }

    #endregion

    #region Clic : sur le toast (ferme + Click) / sur le X (ferme seulement)

    private void RootGrid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsOpen) return;

        // Le clic sur le X ne doit PAS lever Click : le X ferme
        // seulement. Le MouseLeftButtonDown du X remonte jusqu'ici
        // (bubble) avant le Click du bouton, donc on vérifie si le
        // clic vient du X en remontant l'arbre visuel.
        DependencyObject? source = e.OriginalSource as DependencyObject;
        while (source != null)
        {
            if (ReferenceEquals(source, _closeButton)) return;
            source = VisualTreeHelper.GetParent(source);
        }

        // D'abord l'événement (les handlers peuvent encore lire
        // IsOpen = vrai), puis la fermeture (IsOpen = false lève
        // Closed via son propre callback).
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        SetCurrentValue(IsOpenProperty, false);
        e.Handled = true;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        // Le X ferme seulement, sans lever Click (le MouseLeftButtonDown
        // qui a précédé a déjà été ignoré ci-dessus).
        SetCurrentValue(IsOpenProperty, false);
        e.Handled = true;
    }

    #endregion
}
