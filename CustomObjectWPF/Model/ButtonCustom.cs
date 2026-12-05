// CustomObjectWPF — ButtonCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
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
/// Position de l'icône du ButtonCustom par rapport au texte
/// (comme Visibility en WPF : des options prédéfinies).
/// </summary>
public enum IconPosition
{
    /// <summary>Left.</summary>
    Left,
    /// <summary>Right.</summary>
    Right
}

/// <summary>ButtonCustom.</summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_ContentPanel", Type = typeof(StackPanel))]
[TemplatePart(Name = "PART_IconImage", Type = typeof(Image))]
[TemplatePart(Name = "PART_ContentPresenter", Type = typeof(ContentPresenter))]
[TemplatePart(Name = "PART_LoadingSpinner", Type = typeof(Ellipse))]
public class ButtonCustom : Controls.Button
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ButtonCustomAutomationPeer(this);
    // v59 : le template vit en XAML (Model/ButtonCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ButtonCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static ButtonCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ButtonCustom),
            new FrameworkPropertyMetadata(typeof(ButtonCustom)));
    }

    #region Dependency Properties

    /// <summary>
    /// Position de l'icône par rapport au texte : Left (défaut, le
    /// comportement actuel) ou Right (icône à droite du texte).
    /// </summary>
    public static readonly DependencyProperty IconPositionProperty =
        DependencyProperty.Register(
            nameof(IconPosition),
            typeof(IconPosition),
            typeof(ButtonCustom),
            new PropertyMetadata(IconPosition.Left, OnIconLayoutChanged));

    /// <summary>Position de l'icône par rapport au texte : Left (défaut, le comportement actuel) ou Right (icône à droite du texte).</summary>
    [Category("Disposition")]
    [Description("Position de l'icône par rapport au texte : Left (défaut, le comportement actuel) ou Right (icône à droite du texte).")]
    public IconPosition IconPosition
    {
        get => (IconPosition)GetValue(IconPositionProperty);
        set => SetValue(IconPositionProperty, value);
    }

    private static void OnIconLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonCustom button)
        {
            button.RefreshIconPosition();
            button.RefreshIconColor();
        }
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ButtonCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ButtonCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ButtonCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ButtonCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ButtonCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance CornerRadius.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ButtonCustom),
            new PropertyMetadata(new CornerRadius(15)));

    // FIX (2026-11-05) : défaut null, pas gris clair imposé.
    // Avant, HoverBackground valait #E4E4E4 et PressedBackground #A8A8A8
    // par défaut : dès qu'on survolait un bouton SANS avoir défini ces
    // propriétés, le trigger mettait ce gris clair — sur les boutons
    // sombres de Samuel (Background #FF272727, texte blanc), le texte
    // devenait illisible. Avec null, le MultiBinding du template
    // retombe sur Background : le bouton garde son fond au survol/clic
    // tant qu'on n'a rien demandé d'autre (c'est aussi ce que dit la
    // Vitrine : « Si tu ne le mets pas, le bouton garde son Background »).
    /// <summary>Identifie la propriété de dépendance HoverBackground.</summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HoverBackground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance PressedBackground.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty =
        DependencyProperty.Register(
            nameof(PressedBackground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// État « sélectionné » du bouton (nouveau v56) : pour les
    /// chips / filtres / onglets maison. Faux par défaut.
    /// Contrôlé par l'APPLICATION : le bouton ne bascule jamais
    /// tout seul au clic — c'est ton code (ou ton Binding, la
    /// propriété est TwoWay par défaut) qui pose IsSelected sur
    /// le chip actif et le retire des autres. Exemple (chips) :
    ///   &lt;custom:ButtonCustom Content="Tous" IsSelected="{Binding FiltreTous}" /&gt;
    ///   &lt;custom:ButtonCustom Content="Actifs" IsSelected="{Binding FiltreActifs}" /&gt;
    /// En code, dans le Click d'un chip : chip1.IsSelected = true;
    /// chip2.IsSelected = false; Le clic lui-même passe par
    /// l'événement Click habituel (aucun événement nouveau :
    /// IsSelected est une DependencyProperty, un Binding ou un
    /// trigger suffit pour réagir).
    /// </summary>
    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(
            nameof(IsSelected),
            typeof(bool),
            typeof(ButtonCustom),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsSelectedChanged));

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Le fond / le texte / la bordure sont gérés par les
        // triggers du template ; en code, seule la teinte de
        // l'icône suit l'état sélectionné (voir RefreshIconColor).
        if (d is ButtonCustom button) button.RefreshIconColor();
    }

    /// <summary>
    /// Fond du bouton quand IsSelected est vrai. null (défaut) =
    /// le cyan de sélection RA5.7 (#FF00D1FF, comme l'item
    /// sélectionné de ListBoxCustom — RA5.8).
    /// </summary>
    public static readonly DependencyProperty SelectedBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedBackground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur du texte quand IsSelected est vrai. null (défaut)
    /// = noir (lisible sur le cyan par défaut : 11,56:1 calculé,
    /// fenêtre sombre OK — RA5.2). Si tu poses un
    /// SelectedBackground foncé, pose aussi SelectedForeground.
    /// </summary>
    public static readonly DependencyProperty SelectedForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedForeground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnSelectedForegroundChanged));

    private static void OnSelectedForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonCustom button) button.RefreshIconColor();
    }

    /// <summary>
    /// Couleur de la bordure quand IsSelected est vrai. null
    /// (défaut) = BorderBrush (la bordure normale du bouton).
    /// </summary>
    public static readonly DependencyProperty SelectedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(SelectedBorderBrush),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null));

    // FIX (2026-11-08) : « bouton toujours pressé » suivi par nous-mêmes.
    // ButtonBase.IsPressed n'est PAS « bouton de souris enfoncé » : WPF le
    // met à false dès que la souris sort du bouton, même si on tient
    // toujours le clic (c'est le comportement normal d'un Button : le
    // Click ne se déclenche que si on relâche AU-DESSUS du bouton).
    // Donc le trigger sur IsPressed se désactivait quand on glissait
    // hors du bouton, et le fond retombait sur Background. IsPressedHeld,
    // lui, passe à true au PreviewMouseLeftButtonDown et ne retombe à
    // false qu'au relâché (ou perte de capture) : il reste vrai tant
    // qu'on tient le clic, souris dessus ou non. DP en lecture seule :
    // seul le contrôle lui-même peut le changer.
    private static readonly DependencyPropertyKey IsPressedHeldPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsPressedHeld),
            typeof(bool),
            typeof(ButtonCustom),
            new PropertyMetadata(false));

    /// <summary>Identifie la propriété de dépendance IsPressedHeld.</summary>
    public static readonly DependencyProperty IsPressedHeldProperty =
        IsPressedHeldPropertyKey.DependencyProperty;

    #endregion

    /// <summary>
    /// Image affichée à gauche du texte (null = pas d'icône).
    /// </summary>
    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(
            nameof(Icon),
            typeof(Media.ImageSource),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnIconLayoutChanged));

    /// <summary>
    /// Taille (en px) de l'icône, en largeur et en hauteur (carrée). Défaut : 20.
    /// </summary>
    public static readonly DependencyProperty IconWidthProperty =
        DependencyProperty.Register(
            nameof(IconWidth),
            typeof(double),
            typeof(ButtonCustom),
            new PropertyMetadata(20.0, OnIconLayoutChanged));

    /// <summary>
    /// Espacement (en px) entre l'icône et le texte. Le texte reste
    /// centré dans le bouton (la rangée est décalée en code). Défaut : 16.
    /// </summary>
    public static readonly DependencyProperty IconSpacingProperty =
        DependencyProperty.Register(
            nameof(IconSpacing),
            typeof(double),
            typeof(ButtonCustom),
            new PropertyMetadata(16.0, OnIconLayoutChanged));

    /// <summary>
    /// Couleur de l'icône (teinte). null (défaut) = l'image telle quelle.
    /// La teinte ne s'applique QUE si l'icône est monochrome (une seule
    /// couleur, comme la loupe noire) : une image personnalisée en
    /// couleurs (photo, logo multicolore) est affichée telle quelle,
    /// sans teinte, pour ne pas la détruire.
    /// </summary>
    public static readonly DependencyProperty IconColorProperty =
        DependencyProperty.Register(
            nameof(IconColor),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnIconColorChanged));

    /// <summary>Couleur de l'icône (teinte).</summary>
    [Category("Apparence")]
    [Description("Couleur de l'icône (teinte).")]
    public Brush? IconColor
    {
        get => (Brush?)GetValue(IconColorProperty);
        set => SetValue(IconColorProperty, value);
    }

    private static void OnIconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonCustom button) button.RefreshIconColor();
    }

    /// <summary>
    /// Chargement en cours : le contenu (icône + texte) est remplacé par
    /// un arc qui tourne, et le clic est ignoré tant que c'est vrai.
    /// À remettre à False quand l'action est finie. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(
            nameof(IsLoading),
            typeof(bool),
            typeof(ButtonCustom),
            new PropertyMetadata(false, OnIsLoadingChanged));

    /// <summary>Chargement en cours : le contenu (icône + texte) est remplacé par un arc qui tourne, et le clic est ignoré tant que c'est vrai.</summary>
    [Category("Comportement")]
    [Description("Chargement en cours : le contenu (icône + texte) est remplacé par un arc qui tourne, et le clic est ignoré tant que c'est vrai.")]
    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    private static void OnIsLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonCustom button) button.RefreshLoading();
    }

    /// <summary>
    /// Couleur de l'arc de chargement (le « logo » qui tourne quand
    /// IsLoading est vrai). Null par défaut = la couleur du texte
    /// (Foreground). Mets une couleur (ex. : "Red") pour un arc d'une
    /// autre couleur que le texte.
    /// </summary>
    public static readonly DependencyProperty LoadingColorProperty =
        DependencyProperty.Register(
            nameof(LoadingColor),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null));

    /// <summary>Couleur de l'arc de chargement (le « logo » qui tourne quand IsLoading est vrai).</summary>
    [Category("Apparence")]
    [Description("Couleur de l'arc de chargement (le « logo » qui tourne quand IsLoading est vrai).")]
    public Brush? LoadingColor
    {
        get => (Brush?)GetValue(LoadingColorProperty);
        set => SetValue(LoadingColorProperty, value);
    }

    #region Propriétés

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

    /// <summary>NeonRadius.</summary>
    [Category("Néon")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>CornerRadius.</summary>
    [Category("Apparence")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// Fond affiché au survol de la souris.
    /// null (défaut) = garde le Background actuel.
    /// </summary>
    [Category("Apparence")]
    [Description("Fond affiché au survol de la souris.")]
    public Brush HoverBackground
    {
        get => (Brush)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>
    /// Fond affiché pendant le clic.
    /// null (défaut) = garde HoverBackground si défini, sinon Background.
    /// </summary>
    [Category("Apparence")]
    [Description("Fond affiché pendant le clic.")]
    public Brush PressedBackground
    {
        get => (Brush)GetValue(PressedBackgroundProperty);
        set => SetValue(PressedBackgroundProperty, value);
    }

    /// <summary>
    /// Vrai = le bouton est le chip / filtre actif (fond
    /// SelectedBackground ou cyan RA5.7, texte SelectedForeground
    /// ou noir). Contrôlé par l'application : jamais basculé
    /// tout seul au clic. Faux par défaut, TwoWay par défaut.
    /// </summary>
    [Category("Données")]
    [Description("Vrai = le bouton est le chip / filtre actif (fond SelectedBackground ou cyan RA5.7, texte SelectedForeground ou noir).")]
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// Fond quand IsSelected est vrai. null (défaut) = cyan
    /// #FF00D1FF (RA5.7).
    /// </summary>
    [Category("Apparence")]
    [Description("Fond quand IsSelected est vrai.")]
    public Brush? SelectedBackground
    {
        get => (Brush?)GetValue(SelectedBackgroundProperty);
        set => SetValue(SelectedBackgroundProperty, value);
    }

    /// <summary>
    /// Couleur du texte quand IsSelected est vrai. null (défaut)
    /// = noir.
    /// </summary>
    [Category("Apparence")]
    [Description("Couleur du texte quand IsSelected est vrai.")]
    public Brush? SelectedForeground
    {
        get => (Brush?)GetValue(SelectedForegroundProperty);
        set => SetValue(SelectedForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure quand IsSelected est vrai. null
    /// (défaut) = BorderBrush.
    /// </summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure quand IsSelected est vrai.")]
    public Brush? SelectedBorderBrush
    {
        get => (Brush?)GetValue(SelectedBorderBrushProperty);
        set => SetValue(SelectedBorderBrushProperty, value);
    }

    /// <summary>
    /// Vrai tant que le bouton gauche de la souris est tenu enfoncé
    /// après un clic sur ce bouton, même si la souris a glissé hors
    /// du bouton. Faux au relâché ou à la perte de capture.
    /// </summary>
    [Category("Comportement")]
    [Description("Vrai tant que le bouton gauche de la souris est tenu enfoncé après un clic sur ce bouton, même si la souris a glissé hors du bouton.")]
    public bool IsPressedHeld
    {
        get => (bool)GetValue(IsPressedHeldProperty);
    }

    #endregion

    /// <summary>Image affichée à gauche du texte (null = pas d'icône).</summary>
    [Category("Comportement")]
    [Description("Image affichée à gauche du texte (null = pas d'icône).")]
    public Media.ImageSource? Icon
    {
        get => (Media.ImageSource?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Taille (en px) de l'icône, en largeur et en hauteur (carrée).</summary>
    [Category("Disposition")]
    [Description("Taille (en px) de l'icône, en largeur et en hauteur (carrée).")]
    public double IconWidth
    {
        get => (double)GetValue(IconWidthProperty);
        set => SetValue(IconWidthProperty, value);
    }

    /// <summary>Espacement (en px) entre l'icône et le texte.</summary>
    [Category("Disposition")]
    [Description("Espacement (en px) entre l'icône et le texte.")]
    public double IconSpacing
    {
        get => (double)GetValue(IconSpacingProperty);
        set => SetValue(IconSpacingProperty, value);
    }

    #region Constructeur

    /// <summary>ButtonCustom().</summary>
    public ButtonCustom()
    {
        // FIX (2026-11-07) : défauts posés avec SetCurrentValue, pas avec
        // une affectation directe. Une affectation (Background = ...) crée
        // une VALEUR LOCALE, qui a priorité sur les setters d'un Style
        // (doc Microsoft : « Dependency property value precedence » —
        // valeur locale = rang 3, setter de Style = rang 8). Conséquence :
        // un Style implicite ou explicite qui définissait Background,
        // Foreground, BorderThickness ou FontWeight était silencieusement
        // ignoré — le bouton restait gris clair / texte noir, et ça ne se
        // voyait pas dans InfiniteMouse ni dans la Vitrine parce que les
        // deux mettent Background en attribut direct (valeur locale aussi,
        // posée après le constructeur, donc elle gagne pareil). Avec
        // SetCurrentValue, les défauts ci-dessous s'appliquent quand rien
        // d'autre ne les définit, mais un Style, un trigger ou un binding
        // reprend le dessus normalement. Les 4 autres contrôles ne posent
        // pas de défauts dans leur constructeur, rien à changer pour eux.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);

        SetCurrentValue(BorderThicknessProperty, new Thickness(1));

        // FIX (2026-12-01, rapport v52 image 4 / V9) : hauteur minimale
        // 32 (RA5.7 : taille de base 200 x 32 ; RA5.8 : MinHeight 32
        // partout, comme les champs). Avant, le bouton n'avait ni
        // MinHeight ni Padding appliqué (voir le template) : sa hauteur
        // désirée valait le texte + la bordure (~18 px). Un usage
        // normal sans Height (ex. : Width=240 dans le playground Néon)
        // donnait donc un bouton écrasé, large et plat. SetCurrentValue :
        // un Style ou un attribut MinHeight="0" reprend le dessus.
        SetCurrentValue(MinHeightProperty, 32.0);

        // Padding par défaut : de l'air autour du contenu, comme un
        // Button WPF. Le template l'applique maintenant (avant, la
        // propriété Padding était ignorée : la poser ne changeait rien).
        SetCurrentValue(PaddingProperty, new Thickness(12, 4, 12, 4));

        SetCurrentValue(FontWeightProperty, FontWeights.SemiBold);

        // FIX : le scale du clic pivote autour de ce point. (0.5, 0.5) = centre.
        // Sans ça, le défaut (0,0) = coin haut-gauche et le bouton "saute" à chaque pression.
        RenderTransformOrigin = new Point(0.5, 0.5);

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué

        // Note : l'ancien fondu au survol (Opacity 0.85) est remplacé par
        // HoverBackground, plus propre. Le scale au clic est conservé.
        MouseLeave += ButtonCustom_MouseLeave;
        PreviewMouseLeftButtonDown += ButtonCustom_Down;
        PreviewMouseLeftButtonUp += ButtonCustom_Up;
        LostMouseCapture += ButtonCustom_LostMouseCapture;
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonCustom button)
        {
            button.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonCustom button)
        {
            button.RefreshBadge();
        }
    }

    #endregion

    #region Néon (lueur derrière le texte)

    // La lueur est appliquée sur le Border interne ("PART_GlowBorder"), PAS sur le
    // contrôle entier : le texte reste net (sinon ClearType désactivé + flou).
    private Border? _glowBorder;
    private Controls.StackPanel? _contentPanel;
    private WPF.Shapes.Ellipse? _spinner;
    private Controls.Image? _iconImage;
    private Controls.ContentPresenter? _contentPresenter;

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _contentPanel = GetTemplateChild("PART_ContentPanel") as Controls.StackPanel;
        _iconImage = GetTemplateChild("PART_IconImage") as Controls.Image;
        _contentPresenter = GetTemplateChild("PART_ContentPresenter") as Controls.ContentPresenter;
        _spinner = GetTemplateChild("PART_LoadingSpinner") as WPF.Shapes.Ellipse;
        // Arrêt du spinner au déchargement (audit round 5) :
        // l'animation de rotation est RepeatBehavior.Forever ;
        // sans arrêt, son horloge retient le bouton retiré de
        // l'arbre pour toujours (fuite + CPU). Même patron que
        // CircularProgressBarCustom/ProgressBarCustom : arrêt au
        // Unloaded, reprise au Loaded si IsLoading est toujours
        // vrai (RefreshLoading relit l'état).
        Unloaded -= OnUnloadedLoading;
        Unloaded += OnUnloadedLoading;
        Loaded -= OnLoadedLoading;
        Loaded += OnLoadedLoading;
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_RootGrid") as Controls.Grid);
        RefreshIconPosition();
        RefreshIconColor();
        RefreshLoading();
    }

    // Position de l'icône : l'« entre-deux » entre la v23 (icône
    // collée au texte, mais texte décentré parce que la rangée
    // icône+texte était centrée) et la v24 (icône collée au bord,
    // texte centré mais trop espacé de l'icône). Ici l'icône est à
    // IconSpacing du texte, ET le texte reste centré : la rangée
    // (StackPanel centré) est décalée de la moitié de la place prise
    // par l'icône + l'espacement, du côté opposé à l'icône. Sans
    // icône, pas de décalage (le texte est déjà centré).
    // La marge de l'icône et celle de la rangée sont posées ici en
    // code ; elles sont reposées à chaque changement d'IconPosition,
    // d'IconSpacing, d'IconWidth ou d'Icon (callback OnIconLayoutChanged).
    private void RefreshIconPosition()
    {
        if (_contentPanel == null || _iconImage == null) return;
        // Le Padding du bouton est la marge de base de la rangée :
        // la rangée se centre dans la zone bouton moins Padding,
        // comme le ContentPresenter d'un Button WPF (qui est dans
        // un Border avec Padding={TemplateBinding Padding}). Ici la
        // rangée est SŒUR du glowBorder (RA8.1 : le texte hors de
        // l'effet), donc le Padding passe par sa marge. Le spinner
        // prend la même marge : il reste centré dans la même zone.
        if (_spinner != null) _spinner.Margin = Padding;
        _contentPanel.Children.Remove(_iconImage);
        if (Icon == null)
        {
            _contentPanel.Margin = Padding;
            return;
        }
        // Garde NaN (audit v54, lot G) : un Thickness refuse NaN
        // (ArgumentException) — IconSpacing ou IconWidth à NaN
        // plantait donc le bouton. On retombe sur les défauts
        // (16 / 20), comme les autres gardes NaN de la librairie
        // (NumericUpDown, RangeSlider). L'infini est gardé pareil :
        // une marge infinie casserait la mise en page.
        double spacing = double.IsNaN(IconSpacing) || double.IsInfinity(IconSpacing)
            ? 16.0 : IconSpacing;
        double iconWidth = double.IsNaN(IconWidth) || double.IsInfinity(IconWidth)
            ? 20.0 : IconWidth;
        double decalage = (iconWidth + spacing) / 2.0;
        if (IconPosition == IconPosition.Right)
        {
            _contentPanel.Children.Add(_iconImage);
            _iconImage.Margin = new Thickness(spacing, 0, 0, 0);
            _contentPanel.Margin = new Thickness(
                Padding.Left + decalage, Padding.Top,
                Padding.Right - decalage, Padding.Bottom);
        }
        else
        {
            _contentPanel.Children.Insert(0, _iconImage);
            _iconImage.Margin = new Thickness(0, 0, spacing, 0);
            _contentPanel.Margin = new Thickness(
                Padding.Left - decalage, Padding.Top,
                Padding.Right + decalage, Padding.Bottom);
        }
    }

    // Padding est héritée de Control (pas de callback possible à la
    // déclaration) : on passe par OnPropertyChanged pour reposer la
    // marge de la rangée quand elle change (même patron que
    // PaginationCustom pour BorderBrush/BorderThickness).
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == PaddingProperty) RefreshIconPosition();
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

    // Couleur de l'icône : on teinte seulement si l'image est
    // monochrome (une seule couleur opaque, comme la loupe noire ou
    // une icône de police). Une image en couleurs (photo, logo) est
    // affichée telle quelle : la teinte la détruirait (elle deviendrait
    // un aplat de couleur). Sans IconColor, l'image est telle quelle.
    private void RefreshIconColor()
    {
        if (_iconImage == null) return;
        // Teinte effective : IconColor si posé ; sinon, chip
        // sélectionné (v56) = la couleur du texte sélectionné
        // (SelectedForeground, ou noir sur cyan) — une icône
        // monochrome blanche resterait illisible sur le fond
        // cyan. Sans sélection ni IconColor : image telle quelle.
        Brush? teinte = IconColor ?? (IsSelected ? SelectedForeground ?? Media.Brushes.Black : null);
        if (teinte == null || Icon == null)
        {
            _iconImage.Source = Icon;
            return;
        }
        if (Icon is Media.Imaging.BitmapSource bitmap && IsMonochromeImage(bitmap))
            _iconImage.Source = TintedButtonIcon(Icon, teinte);
        else
            _iconImage.Source = Icon;
    }

    // Vrai si tous les pixels opaques ont la même couleur (RVB).
    // Les pixels transparents sont ignorés. Délégué à
    // IconTintHelper (v59, lot 2C) : garde de dimensions (un bitmap
    // géant n'est plus lu en entier pour répondre) et verdict mis
    // en cache pour les sources gelées.
    private static bool IsMonochromeImage(Media.Imaging.BitmapSource bitmap) =>
        IconTintHelper.EstMonochrome(bitmap);

    // Teinte une image : tous les pixels opaques prennent la couleur
    // donnée (l'alpha est conservé). Délégué à IconTintHelper
    // (v59, lot 2C) : garde de dimensions, arithmétique sûre,
    // échec = source non teintée, cache borné. Mêmes pixels que
    // l'ancienne copie locale pour les images normales.
    private static Media.ImageSource? TintedButtonIcon(Media.ImageSource? source, Brush? brush) =>
        IconTintHelper.Teinter(source, brush);

    // Chargement : le contenu (icône + texte) est caché, l'arc tourne
    // au centre. Quand c'est fini, on remet le contenu et on arrête
    // l'animation.
    private void OnUnloadedLoading(object sender, RoutedEventArgs e)
    {
        if (_spinner?.RenderTransform is Media.RotateTransform rotate && !rotate.IsFrozen)
            rotate.BeginAnimation(Media.RotateTransform.AngleProperty, null);
    }

    private void OnLoadedLoading(object sender, RoutedEventArgs e) => RefreshLoading();

    private void RefreshLoading()
    {
        if (_spinner == null || _contentPanel == null) return;
        if (IsLoading)
        {
            _contentPanel.Visibility = Visibility.Collapsed;
            _spinner.Visibility = Visibility.Visible;
            // La rotation est créée en code (pas dans le template) : un
            // RotateTransform de template est gelé et ne peut pas être
            // animé (InvalidOperationException). On remplace aussi une
            // rotation gelée si jamais il y en a une.
            Media.RotateTransform rotate;
            if (_spinner.RenderTransform is Media.RotateTransform r && !r.IsFrozen)
            {
                rotate = r;
            }
            else
            {
                rotate = new Media.RotateTransform();
                _spinner.RenderTransform = rotate;
                _spinner.RenderTransformOrigin = new Point(0.5, 0.5);
            }
            var anim = new Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(1))
            {
                RepeatBehavior = Media.Animation.RepeatBehavior.Forever
            };
            rotate.BeginAnimation(Media.RotateTransform.AngleProperty, anim);
        }
        else
        {
            _spinner.Visibility = Visibility.Collapsed;
            _contentPanel.Visibility = Visibility.Visible;
            if (_spinner.RenderTransform is Media.RotateTransform rotate && !rotate.IsFrozen)
                rotate.BeginAnimation(Media.RotateTransform.AngleProperty, null);
        }
    }

    // Pas de clic pendant le chargement : le bouton est « occupé ».
    // (On ne touche pas à IsEnabled : si l'utilisateur l'avait mis à
    // False, on ne voudrait pas le remettre à True à la fin.)
    /// <summary>OnClick().</summary>
    protected override void OnClick()
    {
        if (IsLoading) return;
        base.OnClick();
    }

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

    #region Événements Souris

    private void ButtonCustom_MouseLeave(object sender, MouseEventArgs e)
    {
        // FIX : si le clic est relâché hors du bouton, PreviewMouseLeftButtonUp
        // ne passe jamais par lui. Sans cette ligne, le scale resterait à 0.97
        // ("écrasé") jusqu'au prochain clic.
        // MAIS : tant qu'on tient le clic (IsPressedHeld), on ne touche à
        // rien — le bouton est toujours pressé, juste la souris est sortie,
        // le scale 0.97 et le fond PressedBackground doivent rester.
        if (!IsPressedHeld)
        {
            RenderTransform = null;
        }
    }

    private void ButtonCustom_Down(object sender, MouseButtonEventArgs e)
    {
        // Le bouton reste « tenu » même si la souris glisse hors du
        // bouton ensuite (voir IsPressedHeld) : c'est ce flag, et non
        // IsPressed de WPF, qui pilote le fond pressé hors du bouton.
        SetValue(IsPressedHeldPropertyKey, true);
        RenderTransform = new ScaleTransform(0.97, 0.97);
    }

    private void ButtonCustom_Up(object sender, MouseButtonEventArgs e)
    {
        SetValue(IsPressedHeldPropertyKey, false);
        RenderTransform = null;
    }

    private void ButtonCustom_LostMouseCapture(object sender, MouseEventArgs e)
    {
        // Sécurité : si la capture est perdue sans relâché propre
        // (fenêtre désactivée, autre contrôle qui capture...), on ne
        // reste jamais coincé en état pressé.
        SetValue(IsPressedHeldPropertyKey, false);
        RenderTransform = null;
    }

    #endregion

}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="ButtonCustom"/> :
/// même contrat que le peer de base (motif Invoke), nom et
/// texte d'aide gardés — un peer ne doit jamais lever sur
/// un objet consommateur hostile (TPL-05) : le GetNameCore
/// de base passe par GetPlainText (Content.ToString() sans
/// garde d'un ContentControl) et LabeledBy (GetName du peer
/// étiquette), le GetHelpTextCore de base par le ToolTip
/// FrameworkElement et son GetPlainText. Repli gardé : les
/// valeurs posées par AutomationProperties, lues
/// directement.
/// </summary>
public class ButtonCustomAutomationPeer : ButtonAutomationPeer
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public ButtonCustomAutomationPeer(ButtonCustom owner) : base(owner) { }

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Owner) ?? string.Empty; }
    }
}
