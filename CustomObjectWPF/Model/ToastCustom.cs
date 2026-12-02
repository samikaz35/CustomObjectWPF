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
/// Genre de message du toast (nouveau v56) : il pilote les
/// couleurs PAR DÉFAUT (fond, texte, bordure) quand
/// l'application n'a pas posé ses propres pinceaux.
/// Info = neutre sombre (défaut), Success = vert (ça a marché),
/// Warning = orange (attention), Error = rouge (ça a échoué).
/// Un pinceau posé par l'application (Background, Foreground,
/// BorderBrush) gagne toujours sur le Type — voir Type.
/// </summary>
public enum ToastType
{
    Info,    // Neutre sombre (défaut)
    Success, // Vert : confirmation, réussite
    Warning, // Orange : avertissement
    Error    // Rouge : erreur, échec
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
/// Type (nouveau v56) : le genre de message (Info / Success /
/// Warning / Error) colore le toast par défaut — un succès et
/// une erreur se distinguent enfin au premier coup d'œil. Les
/// pinceaux posés par l'application gagnent toujours :
///   &lt;custom:ToastCustom Title="Enregistré" Message="C'est fait." Type="Success" IsOpen="True" /&gt;
///   &lt;custom:ToastCustom Title="Oups" Message="Échec de la sauvegarde." Type="Error" Duration="6" IsOpen="True" /&gt;
/// En code, sans rien déclarer en XAML (Show crée le toast,
/// l'affiche par-dessus host, puis le retire tout seul) :
///   ToastCustom.Show(this, "Fichier enregistré.", ToastType.Success);
///   ToastCustom.Show(maCarte, "Attention", "Vérifie le champ Nom.", ToastType.Warning, 6);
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
    /// TwoWay par défaut (v56) : un Binding IsOpen="{Binding ...}"
    /// reçoit la fermeture (X, clic, fin de Duration) sans avoir
    /// à écrire Mode=TwoWay — la fermeture passe par
    /// SetCurrentValue, qui met à jour la source au lieu de
    /// détruire le Binding.
    /// </summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(ToastCustom),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsOpenChanged));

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
    /// Le genre de message (nouveau v56) : Info (défaut, neutre
    /// sombre), Success (vert), Warning (orange), Error (rouge).
    /// Type pilote les couleurs PAR DÉFAUT — fond (Background),
    /// texte (Foreground, donc aussi titre, message, X et barre
    /// de progression) et bordure (BorderBrush) — seulement tant
    /// que l'application n'a pas posé ses propres pinceaux :
    /// un Background / Foreground / BorderBrush posé en XAML, en
    /// code, par Binding ou par Style gagne toujours, et changer
    /// Type ne l'écrase jamais (voir RefreshTypeBrushes).
    /// Exemple :
    ///   &lt;custom:ToastCustom Title="Enregistré" Message="C'est fait."
    ///       Type="Success" Duration="4" IsOpen="True" /&gt;
    ///   &lt;custom:ToastCustom Title="Personnalisé" Message="Mes couleurs."
    ///       Type="Error" Background="#FF3B0764" Foreground="White" IsOpen="True" /&gt;
    /// (dans le 2e exemple, Type est sans effet visible : les
    /// pinceaux de l'application ont priorité, c'est voulu).
    /// Contrastes texte/fond calculés (WCAG) : Info 9,65:1,
    /// Success 5,13:1, Warning 8,85:1, Error 5,62:1 — tous
    /// lisibles sur fenêtre claire comme sombre (RA5.2).
    /// </summary>
    public static readonly DependencyProperty TypeProperty =
        DependencyProperty.Register(
            nameof(Type),
            typeof(ToastType),
            typeof(ToastCustom),
            new PropertyMetadata(ToastType.Info, OnTypeChanged));

    private static void OnTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control) control.RefreshTypeBrushes();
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

    public ToastType Type
    {
        get => (ToastType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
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
        // Couleurs par défaut : celles du Type (Info = neutre
        // sombre, nouveau v56 — avant, fond blanc / texte noir
        // RA5.7 pour tous les toasts, succès et erreurs
        // indiscernables). RefreshTypeBrushes pose fond, texte et
        // bordure tant que l'application n'a pas posé les siens
        // (RA5.3 / RA5.4 : voir la région Type).
        RefreshTypeBrushes();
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
        // Cycle de vie du suivi d'hôte (v58) : retiré de l'arbre,
        // le toast arrête de suivre (translation rendue) ; ré-ajouté
        // encore ouvert, le suivi repart. Sans ça, un toast retiré
        // puis ré-ajouté gardait une translation calculée pour son
        // ancienne place jusqu'au prochain LayoutUpdated.
        Loaded += (_, _) => { if (IsOpen) DemarrerSuiviHote(); };
        // Suivi d'hôte partagé (v59, Lot 2A) : PopupFollowHelper
        // (Common.cs, mode hôte) tient l'abonnement LayoutUpdated
        // et l'arrêt au déchargement ; le repositionnement
        // (translation vers le coin de l'hôte) reste ici.
        _suiviHote = new PopupFollowHelper(this, MettreAJourPositionHote,
            () => Host != null && !ReferenceEquals(Host, this), ArreterSuiviHote);
        _suiviHote.Attacher();
        ApplyPosition();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Type (couleurs par défaut selon le genre de message, nouveau v56)

    // Pinceaux par défaut de chaque Type (nouveau v56) : ils ne
    // s'appliquent QUE si l'application n'a pas posé ses propres
    // pinceaux (Background / Foreground / BorderBrush). Un pinceau
    // posé par l'application (attribut XAML, code, Binding, Style)
    // gagne toujours, et changer Type ne l'écrase jamais.
    //
    // Contrastes texte/fond calculés (WCAG, luminance relative —
    // pas au jugé) :
    //   Info    : blanc sur #FF37474F = 9,65:1
    //   Success : blanc sur #FF2E7D32 = 5,13:1
    //   Warning : noir  sur #FFFB8C00 = 8,85:1
    //   Error   : blanc sur #FFC62828 = 5,62:1
    // Tous au-dessus du 4,5:1 (AA, texte normal), sur fenêtre
    // claire comme sombre (RA5.2) : le fond du toast est opaque,
    // la fenêtre derrière ne change rien à la lisibilité.
    private static readonly Brush TypeInfoBackground = PinceauType("#FF37474F");
    private static readonly Brush TypeInfoBorder = PinceauType("#FF78909C");
    private static readonly Brush TypeSuccessBackground = PinceauType("#FF2E7D32");
    private static readonly Brush TypeSuccessBorder = PinceauType("#FF1B5E20");
    private static readonly Brush TypeWarningBackground = PinceauType("#FFFB8C00");
    private static readonly Brush TypeWarningBorder = PinceauType("#FFE65100");
    private static readonly Brush TypeErrorBackground = PinceauType("#FFC62828");
    private static readonly Brush TypeErrorBorder = PinceauType("#FFB71C1C");

    private static Brush PinceauType(string hex)
    {
        SolidColorBrush pinceau = new((Color)ColorConverter.ConvertFromString(hex));
        pinceau.Freeze();
        return pinceau;
    }

    // Vrai pendant que RefreshTypeBrushes (ou le retrait d'une de
    // nos valeurs) pose ses changements : ils ne doivent pas être
    // pris pour des poses de l'application (voir OnPropertyChanged).
    private bool _applicationTypeEnCours;

    // Chaque pinceau est-il encore géré par Type ? Il l'est tant
    // que l'application n'a pas posé le sien. Background et
    // BorderBrush sont posés en SetCurrentValue (RA5.3 : la
    // source reste Default, un Style peut toujours gagner).
    // Foreground est posé en SetValue (RA5.4 : SetCurrentValue
    // perdrait contre le Foreground hérité d'une fenêtre sombre
    // — texte clair sur fond clair, illisible) ; dit franchement
    // (RA5.4) : un attribut XAML ou un Binding Foreground
    // reprend le dessus, et un Setter de Style aussi (détecté
    // dans OnPropertyChanged, qui retire alors notre valeur
    // locale pour laisser le Style gagner — RA5.6).
    private bool _fondGereParType = true;
    private bool _texteGereParType = true;
    private bool _bordureGereeParType = true;

    private void RefreshTypeBrushes()
    {
        (Brush fond, Brush texte, Brush bordure) = Type switch
        {
            ToastType.Success => (TypeSuccessBackground, Media.Brushes.White, TypeSuccessBorder),
            ToastType.Warning => (TypeWarningBackground, Media.Brushes.Black, TypeWarningBorder),
            ToastType.Error => (TypeErrorBackground, Media.Brushes.White, TypeErrorBorder),
            _ => (TypeInfoBackground, Media.Brushes.White, TypeInfoBorder)
        };

        _applicationTypeEnCours = true;
        try
        {
            // Test de source (GetValueSource == Default) en plus
            // des drapeaux : on ne pose le défaut du Type que si
            // l'application n'a rien posé (ni attribut, ni
            // Binding, ni Style). Les drapeaux couvrent le cas
            // Foreground, dont notre SetValue fait passer la
            // source à Local : sans eux, le 2e changement de Type
            // croirait à un pinceau de l'application.
            if (_fondGereParType &&
                DependencyPropertyHelper.GetValueSource(this, BackgroundProperty).BaseValueSource == BaseValueSource.Default)
                SetCurrentValue(BackgroundProperty, fond);
            if (_bordureGereeParType &&
                DependencyPropertyHelper.GetValueSource(this, BorderBrushProperty).BaseValueSource == BaseValueSource.Default)
                SetCurrentValue(BorderBrushProperty, bordure);
            if (_texteGereParType)
                SetValue(ForegroundProperty, texte);
        }
        finally
        {
            _applicationTypeEnCours = false;
        }
    }

    // Détecte les pinceaux posés par l'application (voir
    // RefreshTypeBrushes) : dès qu'elle pose le sien, Type cesse
    // de gérer ce pinceau. Un Style qui le pose fait retirer
    // notre valeur (sinon notre SetValue de Foreground battrait
    // le Style, RA5.4) ; si l'application retire ensuite sa
    // valeur (ClearValue, Style retiré), Type reprend la main.
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (_applicationTypeEnCours) return;

        if (e.Property == BackgroundProperty)
            SuivrePinceau(BackgroundProperty, () => _fondGereParType, v => _fondGereParType = v);
        else if (e.Property == ForegroundProperty)
            SuivrePinceau(ForegroundProperty, () => _texteGereParType, v => _texteGereParType = v);
        else if (e.Property == BorderBrushProperty)
            SuivrePinceau(BorderBrushProperty, () => _bordureGereeParType, v => _bordureGereeParType = v);
    }

    private void SuivrePinceau(DependencyProperty propriete, Func<bool> gereParType, Action<bool> poserGereParType)
    {
        BaseValueSource source =
            DependencyPropertyHelper.GetValueSource(this, propriete).BaseValueSource;
        if (source == BaseValueSource.Style || source == BaseValueSource.StyleTrigger)
        {
            // Un Style pose ce pinceau : on retire notre valeur
            // pour le laisser gagner (RA5.6). Pour Background /
            // BorderBrush posés en SetCurrentValue, il n'y a
            // souvent rien à retirer : ClearValue est alors sans
            // effet, mais sans danger.
            _applicationTypeEnCours = true;
            try { ClearValue(propriete); }
            finally { _applicationTypeEnCours = false; }
            poserGereParType(false);
        }
        else if (source == BaseValueSource.Local)
        {
            // Attribut XAML, code ou Binding de l'application.
            poserGereParType(false);
        }
        else if (!gereParType())
        {
            // L'application a retiré son pinceau (source redevenue
            // Default / Inherited) : Type reprend la main et
            // repose sa couleur tout de suite.
            poserGereParType(true);
            RefreshTypeBrushes();
        }
    }

    #endregion

    #region Show (afficher un toast en une ligne, nouveau v56)

    /// <summary>
    /// Affiche un toast par-dessus host, sans déclarer de
    /// ToastCustom en XAML : le toast est créé, ajouté au Panel
    /// le plus proche (host lui-même s'il est un Panel, sinon son
    /// ancêtre Panel le plus proche — idéalement le Grid racine
    /// de la fenêtre, pour un vrai effet « par-dessus »), ouvert,
    /// puis retiré de l'arbre visuel quand il se ferme (fin de
    /// Duration, clic ou X). Durée par défaut : 4 secondes.
    /// Exemples (code, dans un handler de bouton) :
    ///   ToastCustom.Show(this, "Fichier enregistré.", ToastType.Success);
    ///   ToastCustom.Show(maCarte, "Attention", "Vérifie le champ Nom.", ToastType.Warning, 6);
    /// Le toast se place dans le coin BottomLeft de host (comme
    /// s'il était déclaré avec Host="..." — voir la propriété
    /// Host) ; avec host = le Grid racine, c'est le coin de la
    /// fenêtre. Plusieurs Show de suite s'empilent dans le même
    /// coin (nouveau v57) : chaque nouveau toast se décale de la
    /// hauteur cumulée des toasts déjà affichés dans ce coin
    /// (plus un écart de 8 px), et quand un toast se ferme, les
    /// suivants redescendent vers le coin. L'empilement ne
    /// concerne que les toasts créés par Show, regroupés par
    /// Panel hôte et par coin (Position) ; un ToastCustom déclaré
    /// en XAML garde sa place, sans empilement. Une pile compte au
    /// plus 10 toasts simultanés (v59) : au-delà, les plus anciens
    /// sont fermés (événement Closed levé) pour borner le coût
    /// d'une rafale de Show.
    /// Si aucun Panel n'est trouvé au-dessus de host (host pas
    /// encore dans l'arbre visuel, ou null), Show ne fait RIEN —
    /// pas d'exception : un message de confirmation ne doit pas
    /// planter l'application. Appelable depuis n'importe quel
    /// thread : l'appel est ramené sur le thread d'interface.
    /// </summary>
    public static void Show(FrameworkElement host, string message, ToastType type = ToastType.Info)
    {
        Show(host, string.Empty, message, type, null);
    }

    /// <summary>
    /// Comme Show(host, message, type), avec un titre et une
    /// durée au choix. duration null (défaut) = 4 secondes ;
    /// duration 0 = le toast reste jusqu'au X ou au clic (il est
    /// quand même retiré de l'arbre visuel à la fermeture).
    /// </summary>
    public static void Show(FrameworkElement host, string title, string message, ToastType type = ToastType.Info, double? duration = null)
    {
        if (host == null) return;
        if (!host.Dispatcher.CheckAccess())
        {
            host.Dispatcher.Invoke(() => Show(host, title, message, type, duration));
            return;
        }

        Panel? panneau = TrouverPanneau(host);
        if (panneau == null) return; // aucun Panel : no-op documenté, pas de crash

        ToastCustom toast = new()
        {
            Title = title ?? string.Empty,
            Message = message ?? string.Empty,
            Type = type,
            Duration = duration ?? 4.0
        };
        // host est le Panel lui-même : l'alignement normal suffit
        // (le toast est son enfant direct). Sinon, Host fait
        // spawn le toast dans le coin de host (P24).
        if (!ReferenceEquals(panneau, host)) toast.Host = host;
        Panel.SetZIndex(toast, int.MaxValue);
        panneau.Children.Add(toast);

        // Empilement (v57) : le toast entre dans la file de son
        // coin avant l'ouverture, pour que le premier layout le
        // place déjà décalé au-dessus des toasts actifs.
        AjouterALaPile(toast, panneau);

        // Retrait de l'arbre visuel à la fermeture (durée écoulée,
        // clic ou X) : un toast de Show ne laisse pas de trace.
        // La sortie de file se fait dans OnIsOpenChangedInternal
        // (elle couvre aussi une fermeture sous SilentUpdate, où
        // Closed n'est pas levé) ; l'appel ici est un filet.
        RoutedEventHandler retrait = null!;
        retrait = (s, e) =>
        {
            toast.Closed -= retrait;
            toast.RetirerDeLaPile();
            panneau.Children.Remove(toast);
        };
        toast.Closed += retrait;

        toast.IsOpen = true;
    }

    // Le Panel le plus proche : host lui-même s'il est un Panel,
    // sinon le premier ancêtre Panel (Grid, StackPanel...). Un
    // Grid donne le vrai effet « par-dessus » ; dans un
    // StackPanel, le toast prend une place dans le flux (mais le
    // suivi Host déplace quand même son rendu vers le coin de
    // host). Remontée protégée : VisualTreeHelper.GetParent
    // exige un Visual (leçon v54) — repli sur LogicalTreeHelper
    // pour les non-Visual.
    private static Panel? TrouverPanneau(FrameworkElement host)
    {
        DependencyObject? courant = host;
        while (courant != null)
        {
            if (courant is Panel panneau) return panneau;
            courant = courant is Visual
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    // --- Empilement des Show (nouveau v57) ---
    // Files par (Panel hôte, coin) : les toasts de Show encore
    // ouverts, dans l'ordre d'arrivée. Le premier de la file est
    // contre le coin ; chaque suivant est décalé de la hauteur
    // cumulée des précédents + EcartEmpilement. Une file vide
    // est retirée du dictionnaire (aucune fuite : un Panel fermé
    // ne reste pas référencé). Tous les accès se font sur le
    // thread d'interface (Show y est ramené) ; le verrou couvre
    // le cas rare de plusieurs threads d'interface. La Position
    // d'un toast de Show ne change pas (Show ne rend pas de
    // référence) : la clé de file reste donc stable.
    private const double EcartEmpilement = 8.0;
    private static readonly object VerrouPiles = new();
    private static readonly Dictionary<(Panel, ToastPosition), List<ToastCustom>> PilesShow = new();

    // Décalage d'empilement de CE toast (0 = contre le coin).
    // Posé par Reempiler ; lu par ApplyPosition (placement par
    // alignement + Margin, sans hôte suivi) et par
    // MettreAJourPositionHote (placement par translation vers
    // l'hôte). Un toast déclaré en XAML n'est jamais dans une
    // file : son décalage reste 0.
    private double _decalageEmpilement;
    private bool _dansPileShow;
    private Panel? _panneauPile;
    private ToastPosition _coinPile;

    private static void AjouterALaPile(ToastCustom toast, Panel panneau)
    {
        List<ToastCustom>? expulses = null;
        lock (VerrouPiles)
        {
            var cle = (panneau, toast.Position);
            if (!PilesShow.TryGetValue(cle, out List<ToastCustom>? file))
            {
                file = new List<ToastCustom>();
                PilesShow[cle] = file;
            }
            file.Add(toast);
            toast._dansPileShow = true;
            toast._panneauPile = panneau;
            toast._coinPile = toast.Position;
            // Plafond de pile (v59, Lot 2A) : au plus 10 toasts
            // Show simultanés par (Panel, coin). Au-delà, les plus
            // anciens sont fermés (voir ci-dessous, hors verrou) —
            // avant, une app pilotée par les données qui appelait
            // Show en boucle saturait l'interface (un minuteur à
            // 16 ms et un ré-empilement O(n) par toast).
            int aExpulser = BornesSecurite.NombreAExpulser(
                file.Count, BornesSecurite.MaxToastsParPile);
            for (int i = 0; i < aExpulser; i++)
            {
                (expulses ??= new List<ToastCustom>()).Add(file[0]);
                file.RemoveAt(0);
            }
        }
        toast.SizeChanged += toast.ToastPile_SizeChanged;
        toast.Unloaded += toast.ToastPile_Unloaded;
        if (expulses != null)
        {
            // Fermeture hors verrou : IsOpen à faux lève Closed
            // (fermeture normale, le handler de Show retire le
            // toast de l'arbre) et sort le toast de la file via
            // OnIsOpenChangedInternal — la sortie de file déjà
            // faite ci-dessus y est idempotente.
            foreach (ToastCustom vieux in expulses)
                vieux.SetCurrentValue(IsOpenProperty, false);
        }
        Reempiler(panneau, toast.Position);
    }

    // Sortie de file (fermeture, retrait de l'arbre, déchargement) :
    // idempotente. Les toasts suivants redescendent vers le coin.
    private void RetirerDeLaPile()
    {
        if (!_dansPileShow) return;
        _dansPileShow = false;
        _decalageEmpilement = 0;
        SizeChanged -= ToastPile_SizeChanged;
        Unloaded -= ToastPile_Unloaded;
        Panel? panneau = _panneauPile;
        ToastPosition coin = _coinPile;
        _panneauPile = null;
        if (panneau == null) return;
        lock (VerrouPiles)
        {
            if (PilesShow.TryGetValue((panneau, coin), out List<ToastCustom>? file))
            {
                file.Remove(this);
                if (file.Count == 0) PilesShow.Remove((panneau, coin));
            }
        }
        Reempiler(panneau, coin);
    }

    private void ToastPile_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Hauteur changée (premier layout, message qui se replie,
        // redimensionnement) : les décalages des suivants suivent.
        // Un changement de largeur seul ne déplace aucun toast de
        // la pile (v58 : avant, il relançait un ré-empilement
        // complet pour rien, une source de repositionnements).
        if (!e.HeightChanged) return;
        if (_panneauPile != null) Reempiler(_panneauPile, _coinPile);
    }

    private void ToastPile_Unloaded(object sender, RoutedEventArgs e)
    {
        // Filet de sécurité : fenêtre fermée sans fermeture du
        // toast (Closed jamais levé) — la file ne garde pas de
        // référence morte.
        RetirerDeLaPile();
    }

    // Recalcule le décalage de chaque toast de la file : cumul
    // des hauteurs des toasts ouverts précédents + écart. Un
    // toast fermé encore dans la file (fermeture en cours) ne
    // compte pas. Chaque toast réapplique son placement
    // (ApplyPosition pour la marge, MettreAJourPositionHote
    // pour la translation — chacun ne fait rien hors de son cas).
    private static void Reempiler(Panel panneau, ToastPosition coin)
    {
        List<ToastCustom> file;
        lock (VerrouPiles)
        {
            if (!PilesShow.TryGetValue((panneau, coin), out List<ToastCustom>? trouvee)) return;
            file = new List<ToastCustom>(trouvee);
        }
        double cumul = 0;
        foreach (ToastCustom toast in file)
        {
            toast._decalageEmpilement = cumul;
            toast.ApplyPosition();
            toast.MettreAJourPositionHote();
            if (toast.IsOpen) cumul += HauteurToast(toast) + EcartEmpilement;
        }
    }

    private static double HauteurToast(ToastCustom toast)
    {
        if (toast.ActualHeight > 0) return toast.ActualHeight;
        // Pas encore arrangé (premier empilement) : mesurer avec
        // la largeur du panneau, pas l'infini (v58) — à largeur
        // infinie, un message qui se replie sur plusieurs lignes
        // donnait une hauteur d'une ligne, le cumul était trop
        // petit, puis le premier vrai layout corrigeait d'un coup
        // (saut visible). La largeur du panneau borne le repli
        // comme le fera l'arrangement ; MaxWidth du toast borne
        // encore par-dessus (le système de layout l'applique).
        double largeur = toast._panneauPile != null && toast._panneauPile.ActualWidth > 0
            ? toast._panneauPile.ActualWidth
            : double.PositiveInfinity;
        toast.Measure(new Size(largeur, double.PositiveInfinity));
        double h = toast.DesiredSize.Height;
        return double.IsFinite(h) && h > 0 ? h : 0;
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
            // Empilement Show (v57) : le toast vient de s'ouvrir,
            // sa hauteur compte maintenant pour les suivants.
            if (_dansPileShow && _panneauPile != null) Reempiler(_panneauPile, _coinPile);
        }
        else
        {
            StopTimer();
            // Fermé : on arrête de suivre l'hôte et on rend sa
            // transformation (le toast reprend sa place normale).
            ArreterSuiviHote();
            // Empilement Show (v57) : sortie de file dès la
            // fermeture (même sous SilentUpdate, où Closed n'est
            // pas levé) — les suivants redescendent.
            RetirerDeLaPile();
        }

        RefreshProgressBar();

        // Closed seulement sur la transition vrai -> faux (pas à la
        // construction, IsOpen y est déjà faux).
        if (!SilentUpdate.IsSilent && oldValue && !newValue)
        {
            RaiseEvent(new RoutedEventArgs(ClosedEvent, this));
        }

        // Opened seulement sur la transition faux -> vrai.
        if (!SilentUpdate.IsSilent && !oldValue && newValue)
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
        HorizontalAlignment alignementH;
        VerticalAlignment alignementV;
        switch (Position)
        {
            case ToastPosition.BottomLeft:
                alignementH = HorizontalAlignment.Left;
                alignementV = VerticalAlignment.Bottom;
                break;
            case ToastPosition.BottomRight:
                alignementH = HorizontalAlignment.Right;
                alignementV = VerticalAlignment.Bottom;
                break;
            case ToastPosition.TopLeft:
                alignementH = HorizontalAlignment.Left;
                alignementV = VerticalAlignment.Top;
                break;
            default: // TopRight
                alignementH = HorizontalAlignment.Right;
                alignementV = VerticalAlignment.Top;
                break;
        }
        // Empilement Show (v57) : sans hôte suivi, le décalage
        // s'ajoute à la marge du côté du coin (le toast monte
        // au-dessus des précédents en bas, descend sous eux en
        // haut). Avec un hôte, c'est la translation de
        // MettreAJourPositionHote qui porte le décalage (la
        // marge serait compensée par le suivi, donc ignorée ici).
        double decalage = _dansPileShow && Host == null ? _decalageEmpilement : 0;
        Thickness marge = Position is ToastPosition.BottomLeft or ToastPosition.BottomRight
            ? new Thickness(16, 16, 16, 16 + decalage)
            : new Thickness(16, 16 + decalage, 16, 16);

        // N'assigner que ce qui change (v58) : Reempiler appelle
        // ApplyPosition à chaque recalcul de pile ; réassigner
        // alignements et marge identiques relançait des passes
        // de layout (et des SizeChanged en cascade) pour rien —
        // une des sources du « glitch » de l'hôte empilé.
        if (HorizontalAlignment != alignementH) HorizontalAlignment = alignementH;
        if (VerticalAlignment != alignementV) VerticalAlignment = alignementV;
        if (Margin != marge) Margin = marge;
    }

    #endregion

    #region Hôte (le toast comme enfant d'un conteneur, nouveau v53, P24)

    // Translation qui déplace le RENDU du toast vers le coin choisi
    // de l'hôte (la mise en page, elle, ne bouge pas : le toast
    // garde sa place d'origine — voir la limite dans le doc de la
    // classe). Une seule instance, créée une fois, posée sur
    // RenderTransform tant que le suivi est actif.
    private readonly TranslateTransform _hoteTransform = new();

    // Suivi d'hôte partagé (v59, Lot 2A) : PopupFollowHelper tient
    // l'état actif et l'abonnement LayoutUpdated (avant : le
    // booléen _suiviHoteActif + SuivreHote recopiés ici). Évite de
    // brancher LayoutUpdated deux fois et de rendre une
    // transformation qu'on n'a pas posée.
    private readonly PopupFollowHelper _suiviHote;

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
        if (_suiviHote.SuiviActif) return;
        RenderTransform = _hoteTransform;
        // Le helper abonne LayoutUpdated puis repositionne tout de
        // suite (même ordre qu'avant : abonnement, puis premier
        // calcul — SuiviActif est vrai quand le calcul roule).
        _suiviHote.DemarrerSuivi();
    }

    // Arrête le suivi : on se désabonne et on rend la transformation
    // (le toast reprend sa place normale — sauf si quelqu'un d'autre
    // a posé son propre RenderTransform entre-temps, on ne touche
    // alors à rien).
    private void ArreterSuiviHote()
    {
        _suiviHote.ArreterSuivi();
        // Rendre la transformation seulement si c'est encore la
        // nôtre (quelqu'un d'autre a pu poser la sienne entre-temps).
        // Sans garde « actif » : si le suivi était déjà arrêté, la
        // transformation a déjà été rendue, le test ReferenceEquals
        // suffit (au Unloaded, le helper arrête le suivi avant
        // d'appeler cette méthode).
        if (ReferenceEquals(RenderTransform, _hoteTransform)) RenderTransform = null;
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
        if (Host == null || !IsOpen || !_suiviHote.SuiviActif) return;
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
            // Empilement Show (v57) : décalé vers l'intérieur de
            // l'hôte de la hauteur cumulée des toasts précédents
            // du même coin (0 pour un toast hors file).
            y += Position is ToastPosition.BottomLeft or ToastPosition.BottomRight
                ? -_decalageEmpilement
                : _decalageEmpilement;

            Point coinHoteEcran = Host.PointToScreen(new Point(x, y));
            Point coinToastEcran = PointToScreen(new Point(0, 0));
            // Cause du « glitch » (v58, item 3) : PointToScreen
            // inclut la RenderTransform courante du toast. L'ancien
            // calcul posait donc T = Hôte - (Base + T) : à chaque
            // recalcul (LayoutUpdated, ré-empilement Show v57),
            // la translation basculait entre la bonne valeur et
            // son inverse — le toast sautait entre le coin de
            // l'hôte et sa place naturelle, et sa position finale
            // dépendait du nombre de recalculs. On retire la
            // translation courante (convertie en pixels d'écran)
            // pour retrouver la position de BASE du toast, puis
            // la translation visée est Hôte - Base : stable, le
            // même calcul donne toujours le même résultat.
            Vector translationEcran = source.CompositionTarget.TransformToDevice.Transform(
                new Vector(_hoteTransform.X, _hoteTransform.Y));
            Vector decalageEcran = coinHoteEcran - (coinToastEcran - translationEcran);
            Vector decalage = source.CompositionTarget.TransformFromDevice.Transform(decalageEcran);
            // Seuil : ne pas réassigner une translation déjà bonne
            // (évite les re-rendus et les LayoutUpdated en cascade).
            if (Math.Abs(decalage.X - _hoteTransform.X) > 0.01
                || Math.Abs(decalage.Y - _hoteTransform.Y) > 0.01)
            {
                _hoteTransform.X = decalage.X;
                _hoteTransform.Y = decalage.Y;
            }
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
            ?? PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5E5E5"));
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
            Value = PinceauHelper.Gele(Color.FromArgb(0x1F, 0, 0, 0))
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
            Value = PinceauHelper.Gele(Color.FromArgb(0x33, 0, 0, 0))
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
            PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5E5E5")));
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
