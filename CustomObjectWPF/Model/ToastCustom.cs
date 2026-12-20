// CustomObjectWPF — ToastCustom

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
/// Coin où le toast se place dans la fenêtre (quand il est posé dans
/// un Grid). BottomLeft = bas-gauche (défaut, la demande),
/// BottomRight = bas-droite, TopLeft = haut-gauche,
/// TopRight = haut-droite. Le contrôle s'aligne tout seul
/// (HorizontalAlignment / VerticalAlignment + Margin 16) selon
/// Position : pas besoin de le positionner à la main.
/// Quand Host est défini, c'est le coin de
/// L'HÔTE qui est utilisé, comme si l'hôte était la fenêtre.
/// </summary>
public enum ToastPosition
{
    /// <summary>BottomLeft.</summary>
    BottomLeft,  // Bas-gauche (défaut)
    /// <summary>BottomRight.</summary>
    BottomRight, // Bas-droite
    /// <summary>TopLeft.</summary>
    TopLeft,     // Haut-gauche
    /// <summary>TopRight.</summary>
    TopRight     // Haut-droite
}

/// <summary>
/// Genre de message du toast : il pilote les
/// couleurs PAR DÉFAUT (fond, texte, bordure) quand
/// l'application n'a pas posé ses propres pinceaux.
/// Info = neutre sombre (défaut), Success = vert (ça a marché),
/// Warning = orange (attention), Error = rouge (ça a échoué).
/// Un pinceau posé par l'application (Background, Foreground,
/// BorderBrush) gagne toujours sur le Type — voir Type.
/// </summary>
public enum ToastType
{
    /// <summary>Info.</summary>
    Info,    // Neutre sombre (défaut)
    /// <summary>Success.</summary>
    Success, // Vert : confirmation, réussite
    /// <summary>Warning.</summary>
    Warning, // Orange : avertissement
    /// <summary>Error.</summary>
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
/// « enfant » d'un conteneur : Host pointe vers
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
/// Type : le genre de message (Info / Success /
/// Warning / Error) colore le toast par défaut — un succès et
/// une erreur se distinguent enfin au premier coup d'œil. Les
/// pinceaux posés par l'application gagnent toujours :
///   &lt;custom:ToastCustom Title="Enregistré" Message="C'est fait." Type="Success" IsOpen="True" /&gt;
///   &lt;custom:ToastCustom Title="Oups" Message="Échec de la sauvegarde." Type="Error" Duration="6" IsOpen="True" /&gt;
/// En code, sans rien déclarer en XAML (Show crée le toast,
/// l'affiche par-dessus host, puis le retire tout seul) :
///   ToastCustom.Show(this, "Fichier enregistré.", ToastType.Success);
///   ToastCustom.Show(maCarte, "Attention", "Vérifie le champ Nom.", ToastType.Warning, 6);
/// NOTE — Badge : BadgeText / BadgePosition /
/// BadgeBackground / BadgeForeground posent une pastille dans un
/// coin du toast (même contrat que le Néon, rendu factorisé dans
/// BadgeHelper). BadgeText null = pas de pastille.
/// Template en XAML (Model/ToastCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59 lot 5C) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous). La pastille Badge et le ScaleTransform de la
/// barre de progression restent posés en code dans
/// OnApplyTemplate (voir l'en-tête du fichier XAML) ; la logique
/// hôte/empilement est inchangée.
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_TitleText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_MessageText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_CloseButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_ProgressTrack", Type = typeof(Border))]
[TemplatePart(Name = "PART_ProgressFill", Type = typeof(Border))]
public class ToastCustom : Control
{
    // Le template vit en XAML (Model/ToastCustom.xaml, fusionné
    // par Themes/Generic.xaml). DefaultStyleKey pointe sur
    // ToastCustom pour que WPF trouve le style par défaut dans
    // le dictionnaire générique de la librairie.
    static ToastCustom()
    {
        // Audit 2026-12-05 : pas d'arrêt de tabulation invisible
        // (le X reste le seul tab-stop du toast).
        FocusableProperty.OverrideMetadata(typeof(ToastCustom),
            new FrameworkPropertyMetadata(false));
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ToastCustom),
            new FrameworkPropertyMetadata(typeof(ToastCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(ToastCustom));
        // VIE-14 : adoption de la Margin consommateur par
        // coercition. Une pose consommateur égale à la valeur
        // effective (Margin = 0 pendant que le toast est fermé,
        // marge effective déjà 0) ne déclenche aucun callback de
        // changement : l'adoption par OnPropertyChanged ratait la
        // pose et l'ouverture restaurait l'ancienne marge de coin.
        // La coercition, elle, part à chaque pose de source
        // (SetValue, Binding, style) ; les poses internes passent
        // par SetCurrentValue, qui la contourne — aucune fausse
        // adoption. Fermé, la coercition rend 0 (marge effective)
        // après adoption de la valeur de base.
        MarginProperty.OverrideMetadata(typeof(ToastCustom),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure
                    | FrameworkPropertyMetadataOptions.AffectsArrange,
                null,
                CoerceMarginToast));
    }

    private static object CoerceMarginToast(DependencyObject d, object baseValue)
    {
        var toast = (ToastCustom)d;
        if (!toast._poseMargeInterne && baseValue is Thickness marge)
            toast._margeBase = marge;
        return toast.IsOpen ? baseValue : new Thickness(0);
    }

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
        if (d is ToastCustom control)
        {
            control.RefreshTextVisibility();
            control.LeverChangementsTexteUIA(e);
        }
    }

    // Changements Name/Value pour les clients UIA :
    // UpdateSubtree de base ne suit que
    // Name/ItemStatus/IsOffscreen/IsEnabled — un Message changé
    // seul (Title inchangé, toast déjà ouvert) ne levait aucun
    // événement, et le lecteur d'écran restait muet malgré
    // LiveSetting. LeverAnnonceLive (LiveRegionChanged) couvre
    // l'annonce ; ces PropertyChanged couvrent les clients qui
    // suivent la valeur. FromElement : aucun peer créé sans
    // client.
    private void LeverChangementsTexteUIA(DependencyPropertyChangedEventArgs e)
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is not ToastCustomAutomationPeer peer)
            return;
        if (e.Property == MessageProperty)
        {
            UiaHelper.LeverProprieteConnecteeUia(peer, 
                ValuePatternIdentifiers.ValueProperty,
                (string?)e.OldValue ?? string.Empty,
                (string?)e.NewValue ?? string.Empty);
        }
        else if (e.Property == TitleProperty)
        {
            string nomPose = AutomationProperties.GetName(this);
            if (string.IsNullOrEmpty(nomPose))
            {
                UiaHelper.LeverProprieteConnecteeUia(peer, 
                    AutomationElementIdentifiers.NameProperty,
                    (string?)e.OldValue ?? string.Empty,
                    (string?)e.NewValue ?? string.Empty);
            }
        }
    }

    /// <summary>
    /// Vrai = le toast est affiché, faux = il est caché. Faux par
    /// défaut : il faut mettre IsOpen à vrai (en XAML ou en code)
    /// pour l'ouvrir. Le mettre à faux le ferme (et lève Closed).
    /// La visibilité est gérée par un trigger du template sur IsOpen
    /// (pas une valeur locale en code, pour ne pas bloquer un Style).
    /// TwoWay par défaut : un Binding IsOpen="{Binding...}"
    /// reçoit la fermeture (X, clic, fin de Duration) sans avoir
    /// à écrire Mode=TwoWay — la fermeture passe par
    /// SetCurrentValue, qui met à jour la source au lieu de
    /// détruire le Binding.
    /// Fermé, le toast ne réserve aucune place : sa Margin
    /// EFFECTIVE vaut 0 tant qu'il est fermé (lire Margin
    /// après fermeture rend donc 0, pas la marge de coin) ;
    /// la marge du consommateur (ou 16 par défaut) est
    /// conservée et repose à l'ouverture, dans tous les
    /// chemins (IsOpen direct, Show, réouverture après la
    /// fin de Duration). Une Margin posée pendant que le
    /// toast est fermé — y compris 0, ou par Binding — est
    /// adoptée comme nouvelle marge de coin.
    /// </summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(ToastCustom),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault
                    | FrameworkPropertyMetadataOptions.AffectsMeasure,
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
    /// La Margin posée devient la marge de coin : elle est
    /// reposée à chaque ouverture (avec le décalage
    /// d'empilement des Show du même coin, quand il y en a
    /// un), et la Margin effective vaut 0 tant que le toast
    /// est fermé (voir IsOpen).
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
    /// Le genre de message : Info (défaut, neutre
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
            new PropertyMetadata(null, OnHostChanged, FreezableHelper.CoercerContenuPour(() => HostProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => TitleForegroundProperty)));

    /// <summary>
    /// Couleur du texte. Défaut : null = Foreground (noir par
    /// défaut), via FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty MessageForegroundProperty =
        DependencyProperty.Register(
            nameof(MessageForeground),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => MessageForegroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ProgressBarBrushProperty)));

    /// <summary>
    /// Hauteur de la barre qui se vide, en px. Défaut : 4.
    /// </summary>
    public static readonly DependencyProperty ProgressBarHeightProperty =
        DependencyProperty.Register(
            nameof(ProgressBarHeight),
            typeof(double),
            typeof(ToastCustom),
            new PropertyMetadata(4.0, null, CoerceProgressBarHeight));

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
            new PropertyMetadata(null, OnProgressTrackBrushChanged, FreezableHelper.CoercerPour(() => ProgressTrackBrushProperty)));

    // Audit 2026-12-05 (T12) : hauteur de barre toujours finie
    // >= 0 (NaN effondrait la piste en Auto, négatif échouait
    // en silence dans le binding).
    private static object CoerceProgressBarHeight(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return Compat.EstFini(v) ? Math.Min(256, Math.Max(0, v)) : 4.0;
    }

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
            new PropertyMetadata(new CornerRadius(2), null, CoerceCornerRadius));

    /// <summary>
    /// Arrondit les coins du toast. Défaut : 8 (coins légèrement
    /// arrondis). 0 = coins vifs.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ToastCustom),
            new PropertyMetadata(new CornerRadius(8), null, CoerceCornerRadius));
    // Coercition des coins (re-vérification cycle de
    // vie/hostiles 2026-12-06, harmonisation RA5.8 avec les
    // contrôles déjà coercés) : rayons NaN/infinis/négatifs
    // assainis par BornesSecurite.CoinsSurs.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        return baseValue is CornerRadius coins ? BornesSecurite.CoinsSurs(coins) : baseValue;
    }


    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ToastCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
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
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille de badge. Défaut : null =
    /// White (blanc, posé par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ToastCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ToastCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;


    private static void OnBadgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCustom control)
        {
            control.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(control, e.OldValue as string, e.NewValue as string);
        }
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

    /// <summary>Click.</summary>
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

    /// <summary>Closed.</summary>
    public event RoutedEventHandler Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le toast apparaît (IsOpen passe à vrai :
    /// code ou Binding), le pendant de Closed.
    /// En XAML : Opened="MonToast_Opened".
    /// </summary>
    public static readonly RoutedEvent OpenedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Opened),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ToastCustom));

    /// <summary>Opened.</summary>
    public event RoutedEventHandler Opened
    {
        add => AddHandler(OpenedEvent, value);
        remove => RemoveHandler(OpenedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>Le titre du toast (en gras, en haut).</summary>
    [Category("Données")]
    [Description("Le titre du toast (en gras, en haut).")]
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Le texte du toast (sous le titre, retour à la ligne automatique).</summary>
    [Category("Données")]
    [Description("Le texte du toast (sous le titre, retour à la ligne automatique).")]
    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    /// <summary>Vrai = le toast est affiché, faux = il est caché.</summary>
    [Category("Données")]
    [Description("Vrai = le toast est affiché, faux = il est caché.")]
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Durée d'affichage en secondes (0 par défaut = reste affiché jusqu'au X, pas de disparition automatique).</summary>
    [Category("Comportement")]
    [Description("Durée d'affichage en secondes (0 par défaut = reste affiché jusqu'au X, pas de disparition automatique).")]
    public double Duration
    {
        get => (double)GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    /// <summary>Affiche la barre qui se vide pendant Duration (vrai par défaut).</summary>
    [Category("Comportement")]
    [Description("Affiche la barre qui se vide pendant Duration (vrai par défaut).")]
    public bool ShowProgressBar
    {
        get => (bool)GetValue(ShowProgressBarProperty);
        set => SetValue(ShowProgressBarProperty, value);
    }

    /// <summary>Le coin de la fenêtre où le toast se place.</summary>
    [Category("Disposition")]
    [Description("Le coin de la fenêtre où le toast se place.")]
    public ToastPosition Position
    {
        get => (ToastPosition)GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    /// <summary>Le genre de message : Info (défaut, neutre sombre), Success (vert), Warning (orange), Error (rouge).</summary>
    [Category("Comportement")]
    [Description("Le genre de message (nouveau v56) : Info (défaut, neutre sombre), Success (vert), Warning (orange), Error (rouge).")]
    public ToastType Type
    {
        get => (ToastType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>Le conteneur dont le toast devient « l'enfant » : quand Host est défini, le toast s'affiche dans le coin Position DE L'HÔTE (marge 16, comme dans une fenêtre), comme si l'hôte était la fenêtre — peu importe où le toast est déclaré dans le XAML.</summary>
    [Category("Comportement")]
    [Description("Le conteneur dont le toast devient « l'enfant » (nouveau v53, P24) : quand Host est défini, le toast s'affiche dans le coin Position DE L'HÔTE (marge 16, comme dans une fenêtre), comme si l'hôte était la fenêtre — peu importe où le toast est déclaré dans le XAML.")]
    public FrameworkElement? Host
    {
        get => (FrameworkElement?)GetValue(HostProperty);
        set => SetValue(HostProperty, value);
    }

    /// <summary>Affiche le bouton X pour fermer le toast (vrai par défaut).</summary>
    [Category("Comportement")]
    [Description("Affiche le bouton X pour fermer le toast (vrai par défaut).")]
    public bool ShowCloseButton
    {
        get => (bool)GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, value);
    }

    /// <summary>Couleur du titre.</summary>
    [Category("Apparence")]
    [Description("Couleur du titre.")]
    public Brush? TitleForeground
    {
        get => (Brush?)GetValue(TitleForegroundProperty);
        set => SetValue(TitleForegroundProperty, value);
    }

    /// <summary>Couleur du texte.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte.")]
    public Brush? MessageForeground
    {
        get => (Brush?)GetValue(MessageForegroundProperty);
        set => SetValue(MessageForegroundProperty, value);
    }

    /// <summary>Couleur de la barre qui se vide.</summary>
    [Category("Apparence")]
    [Description("Couleur de la barre qui se vide.")]
    public Brush? ProgressBarBrush
    {
        get => (Brush?)GetValue(ProgressBarBrushProperty);
        set => SetValue(ProgressBarBrushProperty, value);
    }

    /// <summary>Hauteur de la barre qui se vide, en px.</summary>
    [Category("Disposition")]
    [Description("Hauteur de la barre qui se vide, en px.")]
    public double ProgressBarHeight
    {
        get => (double)GetValue(ProgressBarHeightProperty);
        set => SetValue(ProgressBarHeightProperty, value);
    }

    /// <summary>Fond de la piste de la barre qui se vide (le fond derrière le remplissage).</summary>
    [Category("Apparence")]
    [Description("Fond de la piste de la barre qui se vide (le fond derrière le remplissage).")]
    public Brush? ProgressTrackBrush
    {
        get => (Brush?)GetValue(ProgressTrackBrushProperty);
        set => SetValue(ProgressTrackBrushProperty, value);
    }

    /// <summary>Coins arrondis de la barre qui se vide (piste + remplissage).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la barre qui se vide (piste + remplissage).")]
    public CornerRadius ProgressBarCornerRadius
    {
        get => (CornerRadius)GetValue(ProgressBarCornerRadiusProperty);
        set => SetValue(ProgressBarCornerRadiusProperty, value);
    }

    /// <summary>Arrondit les coins du toast.</summary>
    [Category("Apparence")]
    [Description("Arrondit les coins du toast.")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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

    /// <summary>Rayon de flou du néon.</summary>
    [Category("Néon")]
    [Description("Rayon de flou du néon.")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>Texte de la pastille de badge.</summary>
    [Category("Badge")]
    [Description("Texte de la pastille de badge (v38, comme le Néon : même contrat sur tous les contrôles).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Coin où se place la pastille de badge.</summary>
    [Category("Badge")]
    [Description("Coin où se place la pastille de badge.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>Fond de la pastille de badge.</summary>
    [Category("Badge")]
    [Description("Fond de la pastille de badge.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la pastille de badge.</summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille de badge.")]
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

    #endregion

    #region Constructeur

    /// <summary>ToastCustom().</summary>
    public ToastCustom()
    {
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Template : plus rien à poser ici — le style par défaut
        // XAML (ToastCustom.xaml, via DefaultStyleKey) porte le
        // template. Il ne pose aucun pinceau : RefreshTypeBrushes
        // ci-dessous garde ses tests de source (Default) comme
        // avant. Couleurs par défaut : celles du Type (Info = neutre
        // sombre, nouveau v56 — avant, fond blanc / texte noir RA5.7
        // pour tous les toasts, succès et erreurs indiscernables).
        // RefreshTypeBrushes pose fond, texte et bordure tant que
        // l'application n'a pas posé les siens (RA5.3 / RA5.4 : voir
        // la région Type).
        RefreshTypeBrushes();
        // v0.1.82 (Samuel, MesFilms) : un toast est une
        // surimpression — par défaut au-dessus de tout élément
        // frère (ZIndex maximal). Valeur posée au constructeur :
        // un Panel.ZIndex posé ensuite en XAML ou en code par
        // l'utilisateur gagne toujours. À ZIndex égal, le
        // dernier enfant ajouté est sur le dessus (toast sur
        // toast permis) et le hit-test ne livre le clic qu'à
        // celui du dessus, qui pose Handled.
        Panel.SetZIndex(this, int.MaxValue);
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        // Largeur raisonnable : MinWidth=240 en setter de style
        // (XAML), retiré à la fermeture par le trigger IsOpen — un
        // SetCurrentValue ici battait le trigger et un toast fermé
        // réservait 240x64 dans un StackPanel.
        SetCurrentValue(MaxWidthProperty, 400.0);
        // Le minuteur est créé une fois ici, son Tick est branché une
        // fois pour toutes (pas de réabonnement à chaque ouverture).
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += Timer_Tick;
        // Cycle de vie du suivi d'hôte : retiré de l'arbre, le toast
        // arrête de suivre (translation rendue) ; ré-ajouté encore
        // ouvert, le suivi repart. Sans ça, un toast retiré puis
        // ré-ajouté gardait une translation calculée pour son
        // ancienne place jusqu'au prochain LayoutUpdated.
        Loaded += (_, _) =>
        {
            // Ré-ajouté à l'arbre : le cache d'enfants UIA a
            // pu être calculé hors arbre (X non visible) —
            // recalcul différé, comme à l'ouverture.
            PlanifierReinitialisationEnfantsUia();
            if (!IsOpen) return;
            DemarrerSuiviHote();
            ReprendreTimer(); // audit 2026-12-05 : reprise après pause au déchargement
        };
        // Audit 2026-12-05 (T1) : déchargé, le minuteur se met en
        // pause — avant, il tickait à vie et le Dispatcher
        // retenait le toast détaché jusqu'à expiration.
        Unloaded += (_, _) =>
        {
            AnnulerReinitialisationEnfantsUia();
            MettreTimerEnPause();
        };
        // Suivi d'hôte partagé : PopupFollowHelper (Common.cs, mode
        // hôte) tient l'abonnement LayoutUpdated et l'arrêt au
        // déchargement ; le repositionnement (translation vers le
        // coin de l'hôte) reste ici.
        _suiviHote = new PopupFollowHelper(this, MettreAJourPositionHote,
            () => Host != null && !ReferenceEquals(Host, this) && !Host.IsDescendantOf(this), ArreterSuiviHote);
        _suiviHote.Attacher();
        ApplyPosition();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Accessibilité (peer UIA, round 5 — HORM-05)

    /// <summary>
    /// Peer UIA du toast (voir <see cref="ToastCustomAutomationPeer"/>).
    /// Sans cet override, UIElement.OnCreateAutomationPeer rend
    /// null (défaut WPF) et le toast est invisible pour les
    /// lecteurs d'écran.
    /// </summary>
    protected override AutomationPeer OnCreateAutomationPeer()
    {
        _peerUiaCree = true;
        return new ToastCustomAutomationPeer(this);
    }

    private bool _peerUiaCree;

    // Cache d'enfants UIA (HORM-05, journaux 262-264) :
    // AutomationPeer.GetChildren sert le cache calculé au
    // premier appel (_childrenValid, sources WPF) ; le
    // parcours complet le calcule toast fermé, où
    // GetChildrenCore rend une liste vide (X non visible),
    // et rien ne le réinitialisait à l'ouverture : le X,
    // présent et visible dans l'arbre visuel, restait
    // absent des enfants UIA. Réinitialisation gardée
    // (peer jamais créé ici — précédent HelpersInternes /
    // ListBoxCustom) aux transitions IsOpen, à
    // OnApplyTemplate (nouveau _closeButton), au
    // rechargement et au changement de ShowCloseButton.
    // Différée d'un tick Background coalescé :
    // ResetChildrenCache recalcule immédiatement
    // (UpdateChildrenInternal, sources WPF) en lisant
    // IsVisible du X — le trigger IsOpen et le layout
    // doivent avoir rendu le X visible avant le recalcul,
    // sinon le cache vide est recalculé tel quel. Le
    // recalcul lève lui-même le StructureChanged
    // (ChildAdded/ChildRemoved, ChildrenInvalidated au
    // delà du seuil) quand un écouteur existe.
    private bool _reinitialisationEnfantsPlanifiee;
    private System.Windows.Threading.DispatcherOperation? _operationReinitialisationEnfants;

    private void PlanifierReinitialisationEnfantsUia()
    {
        if (!_peerUiaCree || _reinitialisationEnfantsPlanifiee) return;
        try
        {
            System.Windows.Threading.Dispatcher? dispatcher = Dispatcher;
            if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
            {
                ReinitialiserEnfantsUia();
                return;
            }
            _reinitialisationEnfantsPlanifiee = true;
            // Capture faible : la file du Dispatcher ne
            // racine pas le toast retiré jusqu'au tick
            // (précédent ComboBoxCustom, élagage différé).
            var faible = new WeakReference<ToastCustom>(this);
            _operationReinitialisationEnfants = dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Background, new Action(() =>
            {
                if (faible.TryGetTarget(out ToastCustom? toast))
                {
                    toast._reinitialisationEnfantsPlanifiee = false;
                    toast._operationReinitialisationEnfants = null;
                    toast.ReinitialiserEnfantsUia();
                }
            }));
        }
        catch
        {
            _reinitialisationEnfantsPlanifiee = false;
            _operationReinitialisationEnfants = null;
            ReinitialiserEnfantsUia();
        }
    }

    private void ReinitialiserEnfantsUia()
    {
        if (!_peerUiaCree) return;
        try { FrameworkElementAutomationPeer.FromElement(this)?.ResetChildrenCache(); }
        catch { /* Cache au mieux : GetChildren recalcule. */ }
    }

    private void AnnulerReinitialisationEnfantsUia()
    {
        _operationReinitialisationEnfants?.Abort();
        _operationReinitialisationEnfants = null;
        _reinitialisationEnfantsPlanifiee = false;
    }

    // Bouton X pour le peer (enfant UIA unique du toast).
    internal Controls.Button? BoutonFermetureUIA => _closeButton;

    // Nom UIA du bouton X : son contenu « ✕ » seul s'annonçait «
    // ✕, bouton ». Nom localisé posé seulement si le template
    // consommateur n'en a pas posé un (ou si le nom actuel est
    // une de nos variantes : changement de Language).
    private void NommerBoutonFermetureUIA()
    {
        if (_closeButton == null) return;
        string nom = StringTable.Get("Toast_Close", "Close", null, Language.IetfLanguageTag);
        string actuel = AutomationProperties.GetName(_closeButton);
        if (string.IsNullOrEmpty(actuel) || EstNomFermetureConnu(actuel))
            AutomationProperties.SetName(_closeButton, nom);
    }

    private static bool EstNomFermetureConnu(string nom)
    {
        foreach (string table in new[] { "fr", "en", "de", "es" })
            if (StringTable.Resolve(table, "Toast_Close", "Close") == nom) return true;
        return false;
    }

    #endregion

    #region Type (couleurs par défaut selon le genre de message, nouveau v56)

    // Pinceaux par défaut de chaque Type : ils ne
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
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        if (_applicationTypeEnCours) return;

        if (e.Property == BackgroundProperty)
            SuivrePinceau(BackgroundProperty, () => _fondGereParType, v => _fondGereParType = v);
        else if (e.Property == ForegroundProperty)
            SuivrePinceau(ForegroundProperty, () => _texteGereParType, v => _texteGereParType = v);
        else if (e.Property == BorderBrushProperty)
            SuivrePinceau(BorderBrushProperty, () => _bordureGereeParType, v => _bordureGereeParType = v);
        else if (e.Property == LanguageProperty)
            NommerBoutonFermetureUIA();
        else if (e.Property == ShowCloseButtonProperty)
            // La visibilité du X gouverne sa présence dans
            // les enfants UIA (GetChildrenCore) : même
            // réinitialisation qu'aux transitions IsOpen.
            PlanifierReinitialisationEnfantsUia();
        else if (e.Property == MarginProperty && !_poseMargeInterne)
        {
            // Adoption immédiate d'une Margin consommateur.
            _margeBase = Margin;
            if (!IsOpen && Margin != new Thickness(0)) ApplyPosition();
        }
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
    /// coin : chaque nouveau toast se décale de la
    /// hauteur cumulée des toasts déjà affichés dans ce coin
    /// (plus un écart de 8 px), et quand un toast se ferme, les
    /// suivants redescendent vers le coin. L'empilement ne
    /// concerne que les toasts créés par Show, regroupés par
    /// Panel hôte et par coin (Position) ; un ToastCustom déclaré
    /// en XAML garde sa place, sans empilement. Une pile compte au
    /// plus 10 toasts simultanés : au-delà, les plus anciens
    /// sont fermés (événement Closed levé) pour borner le coût
    /// d'une rafale de Show.
    /// Le toast est une surimpression : ZIndex maximal et, dans
    /// un Grid, span sur toutes les lignes/colonnes — aucun
    /// élément du panneau ne passe par-dessus ni ne l'écrase
    /// dans une cellule (v0.1.82). Toast sur toast permis :
    /// le dernier ajouté est sur le dessus et le clic ne va
    /// qu'à lui.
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
            // Audit 2026-12-05 (T9) : BeginInvoke (fire-and-forget,
            // sémantique d'un toast) — Invoke synchrone pouvait
            // deadlocker si le thread UI attendait ce travail.
            if (!host.Dispatcher.HasShutdownStarted)
                host.Dispatcher.BeginInvoke(() => Show(host, title, message, type, duration));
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
        // Audit 2026-12-05 (T3) : le retrait de l'arbre se fait
        // dans le chemin de fermeture (OnIsOpenChangedInternal),
        // pas seulement dans le handler Closed — sous
        // SilentUpdate, Closed n'est pas levé et le toast fermé
        // restait dans le panneau pour toujours.
        toast._panneauShow = panneau;
        // host est le Panel lui-même : l'alignement normal suffit
        // (le toast est son enfant direct). Sinon, Host fait
        // spawn le toast dans le coin de host (P24).
        if (!ReferenceEquals(panneau, host)) toast.Host = host;
        Panel.SetZIndex(toast, int.MaxValue);
        // v0.1.82 (Samuel, MesFilms : « le toast est écrasé
        // par quelque chose d'autre ») : ajouté à un Grid, le
        // toast héritait de la cellule par défaut (ligne 0,
        // colonne 0) — dans MesFilms, la colonne de la barre
        // latérale (240 px) : écrasé dedans, et un élément
        // d'une autre cellule pouvait le recouvrir. Le toast
        // Show couvre maintenant TOUT le Grid hôte (span
        // complet, ligne/colonne 0) : surimpression sur tout
        // le panneau, aligné au coin par ApplyPosition (ou
        // translaté vers le coin de Host). Les définitions
        // ajoutées après coup ne sont pas couvertes : le span
        // est celui du Grid au moment du Show.
        if (panneau is Grid grilleHote)
        {
            Grid.SetRow(toast, 0);
            Grid.SetColumn(toast, 0);
            Grid.SetRowSpan(toast, Math.Max(1, grilleHote.RowDefinitions.Count));
            Grid.SetColumnSpan(toast, Math.Max(1, grilleHote.ColumnDefinitions.Count));
        }
        panneau.Children.Add(toast);

        // Empilement : le toast entre dans la file de son coin avant
        // l'ouverture, pour que le premier layout le place déjà
        // décalé au-dessus des toasts actifs.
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
        // L'hôte EST le panneau (VIE-14, round 5) : le toast
        // va dans ce panneau, pas dans un Grid ancêtre —
        // Show(hostPanel) doit placer le toast dans le panneau
        // nommé par l'appelant.
        if (host is Panel panneauHote) return panneauHote;
        // Audit 2026-12-05 (T10) : préférer le premier Grid
        // ancêtre (vrai effet « par-dessus ») ; repli premier
        // Panel (Canvas positionné par ApplyPosition, StackPanel
        // en flux documenté).
        Panel? premierPanel = null;
        DependencyObject? courant = host;
        while (courant != null)
        {
            if (courant is Grid grille) return grille;
            if (courant is Panel panneau) premierPanel ??= panneau;
            courant = courant is Visual
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return premierPanel;
    }

    // --- Empilement des Show ---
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
    private Panel? _panneauShow;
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
        // Un changement de largeur seul ne déplace aucun toast de la
        // pile.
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
        // Pas encore arrangé (premier empilement) : mesurer avec la
        // largeur du panneau, pas l'infini — à largeur infinie, un
        // message qui se replie sur plusieurs lignes donnait une
        // hauteur d'une ligne, le cumul était trop petit, puis le
        // premier vrai layout corrigeait d'un coup (saut visible).
        // La largeur du panneau borne le repli comme le fera
        // l'arrangement ; MaxWidth du toast borne encore par-dessus
        // (le système de layout l'applique). Audit 2026-12-05 (T13)
        // : retirer les marges 16x2 — mesurer à pleine largeur
        // sous-estimait la hauteur d'une frame (chevauchement
        // transitoire).
        double largeur = toast._panneauPile != null && toast._panneauPile.ActualWidth > 32
            ? toast._panneauPile.ActualWidth - 32
            : double.PositiveInfinity;
        toast.Measure(new Size(largeur, double.PositiveInfinity));
        double h = toast.DesiredSize.Height;
        return Compat.EstFini(h) && h > 0 ? h : 0;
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
    // Audit 2026-12-05 (T1/T5) : horloge monotone Stopwatch
    // (un ajustement d'horloge système ne prolonge/tue plus le
    // toast) + pause au déchargement (le Dispatcher ne retient
    // plus un toast détaché qui ticke à vie).
    private long _ouvertureTimestamp;
    private double _ecouleAvantPause;
    private bool _timerEnPause;

    private double TempsEcouleSecondes =>
        _ecouleAvantPause + (_timer.IsEnabled
            ? (System.Diagnostics.Stopwatch.GetTimestamp() - _ouvertureTimestamp)
                / (double)System.Diagnostics.Stopwatch.Frequency
            : 0);

    // Fermé = aucune place (VIE-14, round 5) : le contrat ne
    // dépend plus du template (un template consommateur sans
    // le trigger IsOpen réservait la taille du contenu).
    // MeasureCore coerce ensuite par MinWidth/MinHeight et
    // Width/Height explicites du consommateur, comme le
    // natif : un MinWidth explicite continue de gouverner.
    // Les marges, elles, sont neutralisées par ApplyPosition
    // (marge effective 0 tant que fermé) : MeasureCore les
    // ajoute après MeasureOverride, un (0,0) ici ne suffit
    // pas — c'était le 32x32 du triage round 5.
    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
        => IsOpen ? base.MeasureOverride(availableSize) : new Size(0, 0);

    private void OnIsOpenChangedInternal(bool oldValue, bool newValue)
    {
        if (newValue)
        {
            // Restaure la marge de coin effective (0 tant que
            // fermé, voir ApplyPosition — VIE-14).
            ApplyPosition();
            StartTimer();
            UpdateProgressFill(1.0);
            // Ouvert avec un hôte : on commence à le suivre (P24).
            DemarrerSuiviHote();
            // Empilement Show : le toast vient de s'ouvrir, sa hauteur
            // compte maintenant pour les suivants.
            if (_dansPileShow && _panneauPile != null) Reempiler(_panneauPile, _coinPile);
        }
        else
        {
            // Marge effective à 0 dès la fermeture : le toast
            // fermé ne réserve plus ses marges (VIE-14).
            ApplyPosition();
            StopTimer();
            // Fermé : on arrête de suivre l'hôte et on rend sa
            // transformation (le toast reprend sa place normale).
            ArreterSuiviHote();
            // Empilement Show : sortie de file dès la fermeture (même
            // sous SilentUpdate, où Closed n'est pas levé) — les
            // suivants redescendent.
            RetirerDeLaPile();
            // Audit 2026-12-05 (T3) : retrait de l'arbre ici
            // (non gardé par SilentUpdate) ; le handler Closed de
            // Show reste un filet idempotent.
            if (_panneauShow != null)
            {
                _panneauShow.Children.Remove(this);
                _panneauShow = null;
            }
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

        // Audit 2026-12-05 (T11) : annonce live à l'ouverture
        // (LiveSetting Polite ne sert à rien sans événement).
        if (!oldValue && newValue) LeverAnnonceLive();

        // Cache d'enfants UIA : l'ouverture rend le X visible,
        // la fermeture le masque — dans les deux sens, le
        // cache calculé dans l'autre état est périmé
        // (HORM-05). Recalcul différé (voir
        // PlanifierReinitialisationEnfantsUia).
        PlanifierReinitialisationEnfantsUia();
    }

    // Durée négative, NaN ou infinie : ramenée à 0 en valeur
    // effective (coercition, v54 lot G — avant, le callback
    // réécrivait Duration via SetValue, ce qui détruisait un
    // Binding). Une durée négative n'a pas de sens ; 0 = reste
    // affiché jusqu'au X, et l'infini veut dire la même chose.
    private static object CoerceDuration(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return Compat.EstFini(v) && v > 0 ? v : 0.0;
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

        _ecouleAvantPause = 0;
        _timerEnPause = false;
        _ouvertureTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
        // Audit 2026-12-05 (T5) : 16 ms seulement si la barre de
        // progression est visible ; sinon un tick d'expiration
        // par seconde suffit.
        _timer.Interval = ShowProgressBar
            ? TimeSpan.FromMilliseconds(16)
            : TimeSpan.FromSeconds(Math.Min(Duration, 1.0));
        _timer.Start();
    }

    private void StopTimer()
    {
        _timer.Stop();
        _timerEnPause = false;
        _ecouleAvantPause = 0;
    }

    // Pause au déchargement (T1) : l'écoulé est conservé, la
    // reprise ne redémarre pas le compte à zéro.
    private void MettreTimerEnPause()
    {
        if (!_timer.IsEnabled) return;
        _ecouleAvantPause = TempsEcouleSecondes;
        _timer.Stop();
        _timerEnPause = true;
    }

    private void ReprendreTimer()
    {
        if (!_timerEnPause || !IsOpen || Duration <= 0) return;
        _timerEnPause = false;
        _ouvertureTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
        _timer.Start();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        double remaining = Duration - TempsEcouleSecondes;
        if (remaining <= 0)
        {
            SetCurrentValue(IsOpenProperty, false);
            return;
        }

        // Audit 2026-12-05 (T5) : pas de travail de rendu quand
        // le toast est invisible (ancêtre Collapsed).
        if (IsVisible) UpdateProgressFill(remaining / Duration);
    }

    #endregion

    #region Position (le toast s'aligne tout seul)

    // Position = l'alignement + une marge de 16 px (l'écart au bord
    // de la fenêtre). Posé ici en code à chaque changement de
    // Position : pour un autre écart, mettre Margin APRÈS Position
    // dans le XAML (le dernier attribut posé gagne).
    // Audit 2026-12-05 (T2) : la Margin/alignements posés par
    // le consommateur sont respectés. On mémorise ce que le
    // contrôle a posé ; si la valeur courante diffère, c'est un
    // pose consommateur, adoptée comme base (le décalage
    // d'empilement s'y ajoute du côté du coin). Avant :
    // OnApplyTemplate réécrivait Margin=16 après le parsing
    // XAML, le contournement documenté était cassé.
    private Thickness _margePosee = new(16, 16, 16, 16);
    private Thickness _margeBase = new(16, 16, 16, 16);
    // Vrai pendant les poses de Margin d'ApplyPosition :
    // le watcher ci-dessous ne doit pas les prendre pour
    // des poses consommateur.
    private bool _poseMargeInterne;

    // Adoption immédiate d'une Margin consommateur : l'adoption
    // par comparaison dans ApplyPosition ratait deux cas — une
    // Margin de 0 posée pendant que le toast est fermé (égale à
    // la marge effective posée par le contrôle, l'ouverture
    // restaurait 16) et une Margin poussée par un Binding
    // pendant la fermeture (la marge effective ne revenait à 0
    // qu'à la prochaine transition). Toute pose externe est
    // adoptée comme marge de coin dès qu'elle arrive ; fermé,
    // ApplyPosition repose 0. (branche Margin dans
    // OnPropertyChanged ci-dessus, région Type : un seul
    // override par classe.)
    private HorizontalAlignment _alignementHPose = HorizontalAlignment.Right;
    private VerticalAlignment _alignementVPose = VerticalAlignment.Top;
    private bool _positionPosee;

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
        double decalage = _dansPileShow && Host == null ? _decalageEmpilement : 0;

        // Adoption d'une Margin consommateur : la valeur courante
        // n'est pas celle que le contrôle a posée.
        if (_positionPosee && Margin != _margePosee)
            _margeBase = Margin;

        // MargeFinie (fuzz équipe 4) : _margeBase reste la marge
        // consommateur brute adoptée, mais la marge COMPOSÉE
        // posée est bornée — 1e308 des deux côtés débordait
        // Measure à l'ouverture. Le décalage s'ajoute après le
        // bornage (jamais 1e308 + décalage = +Infini).
        Thickness marge = Position is ToastPosition.BottomLeft or ToastPosition.BottomRight
            ? new Thickness(BornesSecurite.MargeFinie(_margeBase.Left), BornesSecurite.MargeFinie(_margeBase.Top), BornesSecurite.MargeFinie(_margeBase.Right), BornesSecurite.MargeFinie(_margeBase.Bottom) + decalage)
            : new Thickness(BornesSecurite.MargeFinie(_margeBase.Left), BornesSecurite.MargeFinie(_margeBase.Top) + decalage, BornesSecurite.MargeFinie(_margeBase.Right), BornesSecurite.MargeFinie(_margeBase.Bottom));

        // Fermé = aucune place, marges comprises (VIE-14,
        // triage round 5 : « Toast fermé réserve 32x32 »).
        // MeasureOverride fermé rend (0,0), mais MeasureCore
        // ajoute ensuite la Margin au DesiredSize : la marge
        // de coin posée ici (16 par défaut) réservait 32x32
        // dans un StackPanel alors que le contenu mesurait 0.
        // La marge EFFECTIVE vaut donc 0 tant que le toast
        // est fermé ; _margeBase (marge consommateur adoptée
        // ou défaut 16) est conservée et repose à
        // l'ouverture par le ApplyPosition de la transition.
        // Un MinWidth/Width explicite du consommateur
        // continue de gouverner via la coercition MeasureCore
        // (parité native, voir MeasureOverride).
        if (!IsOpen) marge = new Thickness(0);

        // Alignements : ne réécrire que si le consommateur n'a
        // pas posé les siens depuis notre dernière pose.
        if (!_positionPosee || HorizontalAlignment == _alignementHPose)
        {
            if (HorizontalAlignment != alignementH)
                SetCurrentValue(HorizontalAlignmentProperty, alignementH);
            _alignementHPose = alignementH;
        }
        if (!_positionPosee || VerticalAlignment == _alignementVPose)
        {
            if (VerticalAlignment != alignementV)
                SetCurrentValue(VerticalAlignmentProperty, alignementV);
            _alignementVPose = alignementV;
        }
        if (Margin != marge)
        {
            // SetCurrentValue : un Binding consommateur sur
            // Margin survit aux poses du contrôle (avant, le
            // SetValue du setter CLR le détruisait à la
            // première fermeture).
            _poseMargeInterne = true;
            try { SetCurrentValue(MarginProperty, marge); }
            finally { _poseMargeInterne = false; }
        }
        _margePosee = marge;
        _positionPosee = true;

        // Audit 2026-12-05 (T10) : dans un Canvas, alignements et
        // marges sont ignorés — positionner par les propriétés
        // attachées du coin.
        if (Parent is Canvas)
        {
            if (alignementH == HorizontalAlignment.Left)
            {
                Canvas.SetLeft(this, BornesSecurite.MargeFinie(_margeBase.Left));
                Canvas.SetRight(this, double.NaN);
            }
            else
            {
                Canvas.SetRight(this, BornesSecurite.MargeFinie(_margeBase.Right));
                Canvas.SetLeft(this, double.NaN);
            }
            if (alignementV == VerticalAlignment.Top)
            {
                Canvas.SetTop(this, BornesSecurite.MargeFinie(_margeBase.Top) + decalage);
                Canvas.SetBottom(this, double.NaN);
            }
            else
            {
                Canvas.SetBottom(this, BornesSecurite.MargeFinie(_margeBase.Bottom) + decalage);
                Canvas.SetTop(this, double.NaN);
            }
        }
    }

    #endregion

    #region Hôte (le toast comme enfant d'un conteneur, nouveau v53, P24)

    // Translation qui déplace le RENDU du toast vers le coin choisi
    // de l'hôte (la mise en page, elle, ne bouge pas : le toast
    // garde sa place d'origine — voir la limite dans le doc de la
    // classe). Une seule instance, créée une fois, posée sur
    // RenderTransform tant que le suivi est actif.
    private readonly TranslateTransform _hoteTransform = new();

    // Suivi d'hôte partagé : PopupFollowHelper tient l'état
    // actif et l'abonnement LayoutUpdated (avant : le booléen
    // _suiviHoteActif + SuivreHote recopiés ici). Évite de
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
        // Audit 2026-12-05 (T6) : changement d'hôte à suivi actif
        // -> repositionnement immédiat ; retour à Host=null ->
        // placement normal + ré-empilement (avant : toast figé
        // au coin de l'ancien hôte ou chevauchant la pile).
        if (IsOpen && Host != null)
        {
            if (_suiviHote.SuiviActif) MettreAJourPositionHote();
            else DemarrerSuiviHote();
        }
        else
        {
            ArreterSuiviHote();
            ApplyPosition();
            if (_dansPileShow && _panneauPile != null) Reempiler(_panneauPile, _coinPile);
        }
    }

    // Démarre le suivi de l'hôte : la translation est posée sur le
    // contrôle et recalculée à chaque LayoutUpdated (l'hôte peut
    // bouger, changer de taille, ou la fenêtre peut défiler — même
    // principe que SuivreCible du ComboBoxCustom pour sa Popup).
    private void DemarrerSuiviHote()
    {
        if (Host == null || ReferenceEquals(Host, this)) return;
        // Audit 2026-12-05 (T15) : un hôte descendant du toast
        // rendrait le calcul auto-référent.
        if (Host.IsDescendantOf(this)) return;
        if (_suiviHote.SuiviActif) return;
        // Audit 2026-12-05 (T7) : sauvegarder le RenderTransform
        // du consommateur, restauré à l'arrêt du suivi.
        _transformPrecedent = RenderTransform;
        RenderTransform = _hoteTransform;
        // Audit 2026-12-05 (T8) : hôte retiré de l'arbre pendant
        // l'affichage -> suivi arrêté, retour au coin du panneau.
        Host.Unloaded -= Hote_Unloaded;
        Host.Unloaded += Hote_Unloaded;
        // Le helper abonne LayoutUpdated puis repositionne tout de
        // suite (même ordre qu'avant : abonnement, puis premier
        // calcul — SuiviActif est vrai quand le calcul roule).
        _suiviHote.DemarrerSuivi();
    }

    // Arrête le suivi : on se désabonne et on rend la transformation
    // (le toast reprend sa place normale — sauf si quelqu'un d'autre
    // a posé son propre RenderTransform entre-temps, on ne touche
    // alors à rien).
    private Transform? _transformPrecedent;

    private void Hote_Unloaded(object sender, RoutedEventArgs e)
    {
        ArreterSuiviHote();
        ApplyPosition();
    }

    private void ArreterSuiviHote()
    {
        _suiviHote.ArreterSuivi();
        if (Host != null) Host.Unloaded -= Hote_Unloaded;
        // Rendre la transformation seulement si c'est encore la
        // nôtre (quelqu'un d'autre a pu poser la sienne entre-temps).
        // Sans garde « actif » : si le suivi était déjà arrêté, la
        // transformation a déjà été rendue, le test ReferenceEquals
        // suffit (au Unloaded, le helper arrête le suivi avant
        // d'appeler cette méthode).
        if (ReferenceEquals(RenderTransform, _hoteTransform))
            // L2A-05 : le défaut Identity restauré tel quel laissait un
            // RenderTransform non null (« suivi orphelin ») ; rendre la
            // translation = aucune translation : null quand le
            // consommateur n'avait rien posé, sa valeur sinon.
            RenderTransform = ReferenceEquals(_transformPrecedent, Transform.Identity)
                ? null
                : _transformPrecedent;
        _transformPrecedent = null;
        _cacheSuiviHote = null;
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
    // Cache du dernier calcul de suivi (audit 2026-12-05, T13) :
    // positions/tailles inchangées -> aucun recalcul.
    private (Point Hote, Point Toast, double LargeurToast, double HauteurToast, double Decalage)? _cacheSuiviHote;

    private void MettreAJourPositionHote()
    {
        if (Host == null || !IsOpen || !_suiviHote.SuiviActif) return;
        if (ReferenceEquals(Host, this) || Host.IsDescendantOf(this)) return;
        try
        {
            PresentationSource? source = PresentationSource.FromVisual(this);
            if (source?.RootVisual == null) return;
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
            y += Position is ToastPosition.BottomLeft or ToastPosition.BottomRight
                ? -_decalageEmpilement
                : _decalageEmpilement;

            // Audit 2026-12-05 (T8) : calcul dans l'espace de la
            // racine via TransformToAncestor (tient compte des
            // transforms d'ancêtres Viewbox/rotation), puis
            // conversion du delta racine -> local par la matrice
            // inverse. Avant : PointToScreen + CompositionTarget
            // seuls, faux sous ancêtre transformé.
            Visual racine = source.RootVisual;
            Point coinHoteRacine = Host.TransformToAncestor(racine).Transform(new Point(x, y));
            Point coinToastRacine = TransformToAncestor(racine).Transform(new Point(0, 0));

            var cle = (coinHoteRacine, coinToastRacine, largeurToast, hauteurToast, _decalageEmpilement);
            if (_cacheSuiviHote.HasValue && _cacheSuiviHote.Value.Equals(cle)) return;
            _cacheSuiviHote = cle;

            // Retirer la translation courante (mappée en racine)
            // pour retrouver la position de BASE (stabilité v58).
            GeneralTransform versRacine = TransformToAncestor(racine);
            // Transform ne prend que des Point : le vecteur
            // mappé = différence des points mappés (partie
            // linéaire de la transformation).
            Vector translationRacine =
                versRacine.Transform(new Point(_hoteTransform.X, _hoteTransform.Y))
                - versRacine.Transform(new Point(0, 0));
            Vector decalageRacine = coinHoteRacine - (coinToastRacine - translationRacine);

            Vector decalage;
            if (versRacine is MatrixTransform mt && mt.Matrix.HasInverse)
            {
                Matrix inverse = mt.Matrix;
                inverse.Invert();
                decalage = inverse.Transform(decalageRacine);
            }
            else
            {
                // Repli DPI seul (transform non inversible).
                decalage = source.CompositionTarget != null
                    ? source.CompositionTarget.TransformFromDevice.Transform(
                        source.CompositionTarget.TransformToDevice.Transform(decalageRacine))
                    : decalageRacine;
            }
            if (!Compat.EstFini(decalage.X) || !Compat.EstFini(decalage.Y)) return;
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

    // La lueur est appliquée sur le Border de fond
    // (PART_GlowBorder), PAS sur le contrôle entier (RA8.1 /
    // RA8.2 : un effet sur le contrôle entier désactive
    // ClearType et floute le texte). CAUSE DU FLOU : en v37 le
    // contenu (titre + texte + X + barre) était ENFANT de
    // PART_GlowBorder, donc le DropShadowEffect posé sur ce
    // Border rasterisait tout le sous-arbre — le texte y passait
    // aussi. Depuis v38, PART_GlowBorder est une couche VIDE,
    // sœur du contenu (même pattern que ButtonCustom /
    // CardCustom) : l'effet ne touche que le fond, le contenu
    // au-dessus reste net.
    private Grid? _rootGrid;
    private Controls.Border? _glowBorder;
    private Controls.TextBlock? _titleText;
    private Controls.TextBlock? _messageText;
    private Controls.Button? _closeButton;
    private Controls.Border? _progressTrack;
    private Controls.Border? _progressFill;
    private Controls.Border? _badge; // pastille de badge (v38 — créée dans OnApplyTemplate, rendu par BadgeHelper)

    /// <summary>OnApplyTemplate().</summary>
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

        // Parties du template XAML : contrat PART_ déclaré par les
        // [TemplatePart] de la classe.
        _rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Controls.Border;
        _titleText = GetTemplateChild("PART_TitleText") as Controls.TextBlock;
        _messageText = GetTemplateChild("PART_MessageText") as Controls.TextBlock;
        _closeButton = GetTemplateChild("PART_CloseButton") as Controls.Button;
        // Nom UIA du X : le contenu est le glyphe « ✕ », annoncé tel
        // quel par les lecteurs d'écran. Nom localisé par la table
        // de chaînes (même patron que TagBox), sauf si le template
        // pose déjà un nom.
        if (_closeButton != null && string.IsNullOrEmpty(AutomationProperties.GetName(_closeButton)))
        {
            AutomationProperties.SetName(_closeButton,
                StringTable.Get("Toast_Close", "Close", null, Language.IetfLanguageTag));
        }
        _progressTrack = GetTemplateChild("PART_ProgressTrack") as Controls.Border;
        _progressFill = GetTemplateChild("PART_ProgressFill") as Controls.Border;

        if (_rootGrid != null)
        {
            // Handler souris sur la grille RACINE (RA7.1) : toute la
            // surface du toast réagit au clic, pas juste le texte.
            _rootGrid.MouseLeftButtonDown += RootGrid_MouseLeftButtonDown;
        }
        if (_closeButton != null)
        {
            _closeButton.Click += CloseButton_Click;
            NommerBoutonFermetureUIA();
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
        // Audit 2026-12-05 (T4) : ne pas redémarrer le compte à
        // rebours à la réapplication de template (le premier
        // démarrage est fait par OnIsOpenChangedInternal ; la
        // fraction est restaurée depuis l'écoulé).
        if (IsOpen && !_timer.IsEnabled && !_timerEnPause) StartTimer();
        // Cache d'enfants UIA : le nouveau _closeButton doit
        // rejoindre les enfants au prochain GetChildren —
        // sans réinitialisation, un cache calculé avant
        // l'application du template (ou sur l'ancien arbre)
        // reste servi tel quel (HORM-05).
        PlanifierReinitialisationEnfantsUia();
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

    // Pastille de badge : 4 DPs (BadgeText / BadgePosition /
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

    // Titre ou texte vide : la ligne est masquée (sinon un
    // TextBlock vide laisse quand même un blanc d'une ligne de
    // haut). Audit 2026-12-05 (T11) : annonce live du peer
    // (ouverture et changement de texte pendant l'affichage).
    // Audit UIA 2026-12-05 : LiveRegionChanged seul ne suffit
    // pas — (1) FromElement rend null tant que le peer n'a pas
    // été créé (toast fraîchement ajouté : l'annonce partait
    // dans le vide) ; (2) les clients relisent Name/Value, dont
    // aucun changement n'était signalé ; (3) le canal moderne
    // des annonces transitoires est l'événement Notification
    // (RaiseNotificationEvent, sources WPF AutomationPeer). On
    // lève donc : Notification (texte titre + message) quand un
    // client l'écoute, sinon LiveRegionChanged (anciens
    // clients), plus les PropertyChanged Name/Value avec
    // anciennes valeurs réelles suivies ici.
    private string _dernierNomUia = string.Empty;
    private string _dernierMessageUia = string.Empty;

    private void LeverAnnonceLive()
    {
        AutomationPeer? peer = FrameworkElementAutomationPeer.FromElement(this)
            ?? UIElementAutomationPeer.CreatePeerForElement(this);
        if (peer == null) return;

        string nom = peer.GetName();
        string message = Message ?? string.Empty;
        if (nom != _dernierNomUia)
        {
            UiaHelper.LeverProprieteConnecteeUia(peer, 
                AutomationElementIdentifiers.NameProperty, _dernierNomUia, nom);
            _dernierNomUia = nom;
        }
        if (message != _dernierMessageUia)
        {
            UiaHelper.LeverProprieteConnecteeUia(peer, 
                ValuePatternIdentifiers.ValueProperty, _dernierMessageUia, message);
            _dernierMessageUia = message;
        }

        string texte = string.IsNullOrEmpty(nom) ? message
            : string.IsNullOrEmpty(message) ? nom
            : nom + ". " + message;
        if (texte.Length == 0) return;
#if !NETFRAMEWORK && !NETCOREAPP3_1
        if (AutomationPeer.ListenerExists(AutomationEvents.Notification))
        {
            UiaHelper.LeverNotificationConnecteeUia(peer,
                GenreNotificationUia.Other,
                TraitementNotificationUia.ImportantMostRecent,
                texte, "ToastCustom");
        }
        else
#endif
        if (AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
        {
            UiaHelper.LeverEvenementConnecteUia(peer, AutomationEvents.LiveRegionChanged);
        }
    }

    private void RefreshTextVisibility()
    {
        // Template pas encore appliqué (Title / Message posés en XAML
        // pendant le parsing, RA6.1 / RA6.4) : rien à masquer pour
        // l'instant, OnApplyTemplate s'en occupera.
        // Audit 2026-12-05 (T12) : gardes par partie — un
        // template à un seul texte masque quand même sa ligne.
        if (_titleText != null)
            _titleText.Visibility = string.IsNullOrEmpty(Title)
                ? Visibility.Collapsed : Visibility.Visible;
        if (_messageText != null)
            _messageText.Visibility = string.IsNullOrEmpty(Message)
                ? Visibility.Collapsed : Visibility.Visible;
        // Texte changé pendant l'affichage : ré-annoncer (T11).
        if (IsOpen) LeverAnnonceLive();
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
        if ((_timer.IsEnabled || _timerEnPause) && Duration > 0)
        {
            fraction = 1.0 - TempsEcouleSecondes / Duration;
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
    // Audit 2026-12-05 (T16) : pinceau de repli gelé partagé
    // (avant : une allocation gelée par appel).
    private static readonly Brush PinceauPisteDefaut =
        PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5E5E5"));

    private void RefreshProgressTrackBrush()
    {
        if (_progressTrack == null) return;

        _progressTrack.Background = ProgressTrackBrush ?? PinceauPisteDefaut;
    }

    private void ProgressTrack_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshProgressBar();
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
        // Audit 2026-12-05 (T14) : VisualTreeHelper.GetParent
        // exige un Visual/Visual3D — un OriginalSource
        // TextElement (événement synthétique, inline) lèverait.
        DependencyObject? source = e.OriginalSource as DependencyObject;
        while (source != null)
        {
            if (ReferenceEquals(source, _closeButton)) return;
            source = source is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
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

/// <summary>
/// Peer UIA de <see cref="ToastCustom"/> (round 5, HORM-05 :
/// ToastCustom dérive de Control, aucun peer par défaut).
/// Rôle StatusBar : AutomationControlType n'a pas de valeur
/// Notification en WPF (vérifié dans les sources) ; StatusBar
/// est le rôle des messages d'état transitoires. Nom =
/// AutomationProperties.Name si l'application l'a posé, sinon
/// Title ; valeur en lecture seule = Message. LiveSetting
/// Polite par défaut (un toast est une notification : le
/// lecteur d'écran l'annonce) sauf si l'application pose
/// AutomationProperties.LiveSetting elle-même.
/// </summary>
public sealed class ToastCustomAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
{
    /// <summary>Crée le peer UIA du toast.</summary>
    public ToastCustomAutomationPeer(ToastCustom owner) : base(owner) { }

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
        try { texte = (Owner as ToastCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private ToastCustom Controle => (ToastCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.StatusBar;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ToastCustom);

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetNameCore de base passe par
    // LabeledBy (GetName du peer étiquette, qui peut lever).
    // Repli gardé : Title.
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try
        {
            string? nom = base.GetNameCore();
            if (!string.IsNullOrEmpty(nom)) return nom;
        }
        catch
        {
            // Repli Title ci-dessous.
        }
        return Controle.Title ?? string.Empty;
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    // Audit 2026-12-05 (T11) : fermé, le toast est hors écran
    // pour UIA (avant : peer présent avec Name/Value, annonce
    // fantôme possible).
    protected override bool IsOffscreenCore() => !Controle.IsOpen;

    // Fermé, le toast sort aussi de la vue Control (audit
    // UIA, équipe B) : IsOffscreen seul le laissait
    // découvrable au balayage des lecteurs d'écran avec son
    // ancien Title/Message — la fermeture replie le
    // PART_RootGrid du template, pas le contrôle, donc
    // IsVisible restait vrai. La vue Raw le garde (clients
    // de test), les vues Control/Content l'excluent, comme
    // un élément Collapsed de base.
    /// <inheritdoc/>
    protected override bool IsControlElementCore() =>
        Controle.IsOpen && base.IsControlElementCore();

    /// <inheritdoc/>
    protected override AutomationLiveSetting GetLiveSettingCore()
    {
        // Polite par défaut, mais un Off posé explicitement par
        // l'application (attribut, style ou binding) est respecté :
        // GetLiveSetting seul ne distingue pas « non posé » de
        // « posé à Off » (défaut de la DP), la source de valeur si.
        var source = DependencyPropertyHelper.GetValueSource(Owner, AutomationProperties.LiveSettingProperty);
        if (source.BaseValueSource != BaseValueSource.Default)
            return AutomationProperties.GetLiveSetting(Owner);
        return AutomationLiveSetting.Polite;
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
    protected override List<AutomationPeer>? GetChildrenCore()
    {
        // Le bouton X est le seul enfant interactif du toast : il
        // doit rester atteignable au lecteur d'écran (Invoke ferme).
        // Les textes titre/message sont déjà portés par Name/Value
        // du peer — les exposer aussi en enfants les ferait
        // annoncer deux fois.
        var enfants = new List<AutomationPeer>();
        if (Controle.BoutonFermetureUIA is { IsVisible: true } bouton)
            UiaHelper.AjouterEnfantGarde(enfants, bouton);
        return enfants;
    }

    /// <inheritdoc/>
    public bool IsReadOnly => true;

    /// <inheritdoc/>
    public string Value => Controle.Message ?? string.Empty;

    /// <inheritdoc/>
    public void SetValue(string value) =>
        throw new InvalidOperationException(
            "ToastCustom is read-only.");

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Value ? this : base.GetPattern(patternInterface);
}
