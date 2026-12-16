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
[TemplatePart(Name = "PART_ContentPanel", Type = typeof(Grid))]
[TemplatePart(Name = "PART_IconImage", Type = typeof(Image))]
[TemplatePart(Name = "PART_ContentPresenter", Type = typeof(GuardedContentPresenter))]
[TemplatePart(Name = "PART_LoadingSpinner", Type = typeof(Ellipse))]
public class ButtonCustom : Controls.Button
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ButtonCustomAutomationPeer(this);
    // Le template vit en XAML (Model/ButtonCustom.xaml, fusionné
    // par Themes/Generic.xaml). DefaultStyleKey pointe sur
    // ButtonCustom pour que WPF trouve le style par défaut dans
    // le dictionnaire générique de la librairie.
    static ButtonCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ButtonCustom),
            new FrameworkPropertyMetadata(typeof(ButtonCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(ButtonCustom));
        // B4 : IsLoading désactive réellement le bouton (coercition
        // IsEnabled ci-dessous), pas seulement OnClick — un Invoke
        // UIA ou un raccourci clavier contournait l'ancien garde. La
        // métadonnée fusionne avec celle d'UIElement : seul le
        // callback de coercition est remplacé (le callback de
        // changement d'UIElement, qui propage l'état aux enfants et
        // lève IsEnabledChanged, est conservé par la fusion), donc
        // CoerceIsEnabled doit reproduire la règle de la base
        // (parent désactivé ou IsEnabledCore faux = désactivé).
        IsEnabledProperty.OverrideMetadata(
            typeof(ButtonCustom),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.None, null, CoerceIsEnabled));
    }

    // IsEnabled effectif = valeur posée ET pas de chargement
    // ET base activée (IsEnabledCore + parent activé, la
    // règle d'UIElement.CoerceIsEnabled que cette surcharge
    // remplace). Changement de comportement signalé : pendant
    // IsLoading, IsEnabled lit faux et le trigger « désactivé »
    // du template estompe le bouton (avant, seul OnClick
    // était bloqué, le bouton gardait l'air actif).
    private static object CoerceIsEnabled(DependencyObject d, object baseValue)
    {
        if (d is not ButtonCustom bouton) return baseValue;
        if (baseValue is not bool valeur || !valeur) return false;
        if (bouton.IsLoading) return false;
        if (!bouton.IsEnabledCore) return false;
        DependencyObject? parent = VisualTreeHelper.GetParent(bouton)
            ?? LogicalTreeHelper.GetParent(bouton);
        if (parent is UIElement parentUi && !parentUi.IsEnabled) return false;
        return true;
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
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ButtonCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;

    /// <summary>Identifie la propriété de dépendance CornerRadius.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ButtonCustom),
            new PropertyMetadata(new CornerRadius(15), null, CoerceCornerRadius));

    // Garde géométrique des rayons (X3, audit 2026-12-05 —
    // même garde que DividerCustom.CoerceCornerRadius, RA5.8) :
    // chaque coin non fini ou négatif devient 0, pour que la
    // Border du template ne reçoive jamais un rayon illisible
    // (NaN = géométrie NaN).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon) =>
        double.IsFinite(rayon) ? Math.Clamp(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;

    // FIX : défaut null, pas gris clair imposé.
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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HoverBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance PressedBackground.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty =
        DependencyProperty.Register(
            nameof(PressedBackground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => PressedBackgroundProperty)));

    /// <summary>
    /// État « sélectionné » du bouton : pour les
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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => SelectedBackgroundProperty)));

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
            new PropertyMetadata(null, OnSelectedForegroundChanged, FreezableHelper.CoercerPour(() => SelectedForegroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => SelectedBorderBrushProperty)));

    // FIX : « bouton toujours pressé » suivi par nous-mêmes.
    // ButtonBase.IsPressed n'est PAS « bouton de souris enfoncé
    // » : WPF le met à false dès que la souris sort du bouton,
    // même si on tient toujours le clic (c'est le comportement
    // normal d'un Button : le Click ne se déclenche que si on
    // relâche AU-DESSUS du bouton). Donc le trigger sur
    // IsPressed se désactivait quand on glissait hors du bouton,
    // et le fond retombait sur Background. IsPressedHeld, lui,
    // passe à true au PreviewMouseLeftButtonDown et ne retombe à
    // false qu'au relâché (ou perte de capture) : il reste vrai
    // tant qu'on tient le clic, souris dessus ou non. DP en
    // lecture seule : seul le contrôle lui-même peut le changer.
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
            new PropertyMetadata(null, OnIconLayoutChanged, FreezableHelper.CoercerPour(() => IconProperty)));

    /// <summary>
    /// Taille (en px) de l'icône, en largeur et en hauteur (carrée). Défaut : 20.
    /// </summary>
    public static readonly DependencyProperty IconWidthProperty =
        DependencyProperty.Register(
            nameof(IconWidth),
            typeof(double),
            typeof(ButtonCustom),
            new PropertyMetadata(20.0, OnIconLayoutChanged, CoerceIconWidth));

    // B7 : IconWidth non fini retombe sur le défaut 20, fini
    // borné à [0, 512] — une icône de 1e9 px ou NaN cassait la
    // mesure du template.
    private static object CoerceIconWidth(DependencyObject d, object baseValue)
    {
        double v = baseValue is double valeur ? valeur : 20.0;
        return double.IsFinite(v) ? Math.Clamp(v, 0, 512) : 20.0;
    }

    /// <summary>
    /// Espacement (en px) entre l'icône et le texte. Le texte reste
    /// centré dans le bouton (la rangée est décalée en code). Défaut : 16.
    /// </summary>
    public static readonly DependencyProperty IconSpacingProperty =
        DependencyProperty.Register(
            nameof(IconSpacing),
            typeof(double),
            typeof(ButtonCustom),
            new PropertyMetadata(8.0, OnIconLayoutChanged, CoerceIconSpacing));

    // B7 : IconSpacing non fini retombe sur le défaut 8, fini
    // borné à [0, 256].
    private static object CoerceIconSpacing(DependencyObject d, object baseValue)
    {
        double v = baseValue is double valeur ? valeur : 16.0;
        return double.IsFinite(v) ? Math.Clamp(v, 0, 256) : 16.0;
    }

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
            new PropertyMetadata(null, OnIconColorChanged, FreezableHelper.CoercerPour(() => IconColorProperty)));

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
        if (d is ButtonCustom button)
        {
            // B4 : IsEnabled suit IsLoading (coercition).
            button.CoerceValue(IsEnabledProperty);
            // Un chargement qui démarre pendant un clic tenu
            // annule l'état pressé visuel (le bouton devient
            // désactivé : pas d'échelle 0.97 coincée).
            if (button.IsLoading) button.ResetPressed();
            button.RefreshLoading();
        }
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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => LoadingColorProperty)));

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

    // Foreground suit le thème, avec retombée lisible sans
    // thème (X2, audit 2026-12-05 : ThemeForegroundFallback,
    // Common.cs — même patron que CheckBoxCustom). Remplace
    // l'ancien SetValue(Foreground, Black) local, qui battait
    // le trigger SelectedForeground (B2) et restait noir dans
    // une fenêtre sombre. Un Foreground posé par le
    // consommateur (attribut XAML ou Binding) reprend le
    // dessus : le helper se retire (voir Common.cs).
    private readonly ThemeForegroundFallback _themeForeground;

    /// <summary>ButtonCustom().</summary>
    public ButtonCustom()
    {
        // FIX : défauts posés avec SetCurrentValue, pas avec une
        // affectation directe. Une affectation (Background =...)
        // crée une VALEUR LOCALE, qui a priorité sur les setters
        // d'un Style (doc Microsoft : « Dependency property value
        // precedence » — valeur locale = rang 3, setter de Style =
        // rang 8). Conséquence : un Style implicite ou explicite qui
        // définissait Background, Foreground, BorderThickness ou
        // FontWeight était silencieusement ignoré — le bouton
        // restait gris clair / texte noir, et ça ne se voyait pas
        // dans InfiniteMouse ni dans la Vitrine parce que les deux
        // mettent Background en attribut direct (valeur locale
        // aussi, posée après le constructeur, donc elle gagne
        // pareil). Avec SetCurrentValue, les défauts ci-dessous
        // s'appliquent quand rien d'autre ne les définit, mais un
        // Style, un trigger ou un binding reprend le dessus
        // normalement. Les 4 autres contrôles ne posent pas de
        // défauts dans leur constructeur, rien à changer pour eux.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        _themeForeground = new ThemeForegroundFallback(this);

        SetCurrentValue(BorderThicknessProperty, new Thickness(1));

        // FIX : hauteur minimale 32 (RA5.7 : taille de base 200 x 32
        // ; RA5.8 : MinHeight 32 partout, comme les champs). Avant,
        // le bouton n'avait ni MinHeight ni Padding appliqué (voir
        // le template) : sa hauteur désirée valait le texte + la
        // bordure (~18 px). Un usage normal sans Height (ex. :
        // Width=240 dans le playground Néon) donnait donc un bouton
        // écrasé, large et plat. SetCurrentValue : un Style ou un
        // attribut MinHeight="0" reprend le dessus.
        SetCurrentValue(MinHeightProperty, 32.0);

        // Padding par défaut : de l'air autour du contenu, comme un
        // Button WPF. Le template l'applique maintenant (avant, la
        // propriété Padding était ignorée : la poser ne changeait rien).
        SetCurrentValue(PaddingProperty, new Thickness(12, 4, 12, 4));

        SetCurrentValue(FontWeightProperty, FontWeights.SemiBold);

        // B1 : plus de RenderTransformOrigin posé ici — l'échelle du
        // clic vit sur PART_RootGrid (origine 0.5,0.5 déclarée dans
        // le template), le RenderTransform du contrôle reste au
        // consommateur.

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
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(button, e.OldValue as string, e.NewValue as string);
        }
    }

    #endregion

    #region Néon (lueur derrière le texte)

    // La lueur est appliquée sur le Border interne ("PART_GlowBorder"), PAS sur le
    // contrôle entier : le texte reste net (sinon ClearType désactivé + flou).
    private Border? _glowBorder;
    private Controls.Grid? _rootGrid;
    private Controls.Grid? _contentPanel;
    // Même partie vue comme FrameworkElement : la visibilité du
    // chargement se pilote sur la partie présente, même si un
    // template consommateur pose le panneau dans un autre type
    // que le Grid du contrat (RefreshIconPosition, lui, exige le
    // Grid).
    private FrameworkElement? _contentPanelElement;
    private WPF.Shapes.Ellipse? _spinner;
    // Suivi du spinner : transform effectivement animé (l'arrêt
    // vise celui-ci, un échange de RenderTransform pendant le
    // chargement laissait l'horloge Forever orpheline),
    // transform consommateur remplacé à restaurer à l'arrêt, et
    // activité (pas de relance à angle 0 à chaque Loaded).
    private Media.RotateTransform? _spinnerRotate;
    private Media.Transform? _spinnerTransformRemplace;
    private bool _spinnerTransformRemplacePose;
    private Point _spinnerOrigineRemplacee;
    private bool _spinnerActif;
    private Controls.Image? _iconImage;
    // _contentPresenter sert à RefreshIconPosition (colonne
    // du présentateur selon IconPosition, B6) — avant, le
    // champ était assigné mais jamais lu (B15).
    private Controls.ContentPresenter? _contentPresenter;
    // B11 : vrai quand le fallback pré-template a posé
    // l'effet Néon sur le contrôle lui-même (RefreshNeon ne
    // retire alors que cet effet-là, par ClearValue).
    private bool _effectFallbackPose;
    // B1 : transform de PART_RootGrid avant l'échelle du
    // clic (restauré par ResetPressed) et drapeau d'activité.
    private Transform? _transformAvantPresse;
    private bool _presseVisuelleActive;


    // Retrait préventif du sélecteur gardé avant
    // l'arrivée d'un ContentTemplate consommateur
    // ce
    // callback part avant la propagation du
    // TemplateBinding vers le présentateur — le
    // template arrive sans sélecteur coexistant, zéro
    // Error 25 (le descripteur de TexteAfficheGarde
    // repose le gardé au retrait du template).
    /// <inheritdoc/>
    protected override void OnContentTemplateChanged(
        DataTemplate oldContentTemplate, DataTemplate newContentTemplate)
    {
        if (newContentTemplate != null)
            TexteAfficheGarde.RetirerGardeAvantTemplate(_contentPresenter);
        base.OnContentTemplateChanged(oldContentTemplate, newContentTemplate);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // B3/B13 : l'ancien spinner et l'état pressé de l'ancien
        // arbre sont arrêtés AVANT la réassignation des parties —
        // sinon l'animation Forever de l'ancien spinner reste
        // orpheline (horloge qui retient l'ancien arbre) et
        // l'échelle du clic survit à la réapplication.
        StopSpinner();
        ResetPressed();
        _themeForeground.Refresh();
        _rootGrid = GetTemplateChild("PART_RootGrid") as Controls.Grid;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _contentPanel = GetTemplateChild("PART_ContentPanel") as Controls.Grid;
        _contentPanelElement = GetTemplateChild("PART_ContentPanel") as FrameworkElement;
        _iconImage = GetTemplateChild("PART_IconImage") as Controls.Image;
        _contentPresenter = GetTemplateChild("PART_ContentPresenter") as Controls.ContentPresenter;
        // Contenu hostile gardé (TPL-05) : sans template
        // consommateur, le DefaultTemplate appelle
        // ToString() sans garde au Measure.
        TexteAfficheGarde.PoserSelecteurContenuGarde(_contentPresenter);
        _spinner = GetTemplateChild("PART_LoadingSpinner") as WPF.Shapes.Ellipse;
        // Arrêt du spinner au déchargement : l'animation de rotation
        // est RepeatBehavior.Forever ; sans arrêt, son horloge
        // retient le bouton retiré de l'arbre pour toujours (fuite +
        // CPU). Même patron que
        // CircularProgressBarCustom/ProgressBarCustom : arrêt au
        // Unloaded, reprise au Loaded si IsLoading est toujours vrai
        // (RefreshLoading relit l'état).
        Unloaded -= OnUnloadedLoading;
        Unloaded += OnUnloadedLoading;
        Loaded -= OnLoadedLoading;
        Loaded += OnLoadedLoading;
        IsVisibleChanged -= OnIsVisibleChangedLoading;
        IsVisibleChanged += OnIsVisibleChangedLoading;
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_RootGrid") as Controls.Grid);
        RefreshIconPosition();
        RefreshIconColor();
        RefreshLoading();
    }

    // Position de l'icône : la rangée est une Grid à 2 colonnes
    // (Auto pour l'icône, * pour le présentateur) au lieu d'un
    // StackPanel horizontal — le StackPanel mesurait le contenu
    // en largeur infinie et ignorait HorizontalContentAlignment
    // / VerticalContentAlignment. L'icône est à IconSpacing du
    // texte (marge de l'icône), ET le texte reste centré par
    // défaut : la rangée est décalée de la moitié de la place
    // prise par l'icône + l'espacement, du côté opposé à l'icône
    // (rendu par défaut identique à l'ancien StackPanel). Sans
    // icône, pas de décalage. Marges et colonnes sont reposées à
    // chaque changement d'IconPosition, d'IconSpacing,
    // d'IconWidth ou d'Icon (callback OnIconLayoutChanged), et à
    // chaque changement de Padding, BorderThickness ou
    // HorizontalContentAlignment (OnPropertyChanged).
    private void RefreshIconPosition()
    {
        if (_contentPanel == null) return;
        // B9 : la marge de base inclut BorderThickness — la rangée
        // se centre dans la zone bouton moins bordure moins Padding,
        // comme le ContentPresenter d'un Button WPF (dans un Border
        // bordé + paddé). Le spinner prend la même marge. MargeFinie
        // par terme (fuzz équipe 4) : Padding et BorderThickness
        // finis énormes (1e308 chacun) additionnés donnaient
        // +Infini, rejeté par Measure.
        Thickness baseMarge = new Thickness(
            BornesSecurite.MargeFinie(Padding.Left) + BornesSecurite.MargeFinie(BorderThickness.Left),
            BornesSecurite.MargeFinie(Padding.Top) + BornesSecurite.MargeFinie(BorderThickness.Top),
            BornesSecurite.MargeFinie(Padding.Right) + BornesSecurite.MargeFinie(BorderThickness.Right),
            BornesSecurite.MargeFinie(Padding.Bottom) + BornesSecurite.MargeFinie(BorderThickness.Bottom));
        if (_spinner != null) _spinner.Margin = baseMarge;
        // B8 : sans icône, ou icône qui n'est pas enfant de
        // la rangée (template consommateur différent), on ne
        // déplace rien — seule la marge de base s'applique.
        if (_iconImage == null || _contentPresenter == null || Icon == null
            || !ReferenceEquals(_iconImage.Parent, _contentPanel)
            || _contentPanel.ColumnDefinitions.Count < 2)
        {
            _contentPanel.Margin = baseMarge;
            return;
        }
        // IconWidth/IconSpacing sont coercées (B7) : finies
        // et bornées, plus de garde NaN à refaire ici.
        double spacing = IconSpacing;
        double iconWidth = IconWidth;
        // Centrage du texte (comportement d'avant, conservé) :
        // la rangée est décalée de la moitié de la place de
        // l'icône, du côté opposé, pour que le TEXTE reste
        // centré dans le bouton. Le décalage ne vaut que
        // pour l'alignement centré (défaut du Button) : avec
        // HorizontalContentAlignment Left/Right, l'alignement
        // demandé prime et le décalage disparaît (B6).
        // Plus de décalage de centrage du texte seul : il
        // poussait l'icône hors de la bordure (marge négative,
        // rapport Samuel 2026-12-16). Le groupe icône+texte
        // se centre comme un tout, comme les boutons natifs.
        double decalage = 0;
        if (IconPosition == IconPosition.Right)
        {
            Controls.Grid.SetColumn(_contentPresenter, 0);
            Controls.Grid.SetColumn(_iconImage, 1);
            _contentPanel.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            _contentPanel.ColumnDefinitions[1].Width = GridLength.Auto;
            _iconImage.Margin = new Thickness(spacing, 0, 0, 0);
            _contentPanel.Margin = new Thickness(
                baseMarge.Left + decalage, baseMarge.Top,
                baseMarge.Right - decalage, baseMarge.Bottom);
        }
        else
        {
            Controls.Grid.SetColumn(_iconImage, 0);
            Controls.Grid.SetColumn(_contentPresenter, 1);
            _contentPanel.ColumnDefinitions[0].Width = GridLength.Auto;
            _contentPanel.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
            _iconImage.Margin = new Thickness(0, 0, spacing, 0);
            _contentPanel.Margin = new Thickness(
                baseMarge.Left - decalage, baseMarge.Top,
                baseMarge.Right + decalage, baseMarge.Bottom);
        }
    }

    // Padding est héritée de Control (pas de callback possible à la
    // déclaration) : on passe par OnPropertyChanged pour reposer la
    // marge de la rangée quand elle change (même patron que
    // PaginationCustom pour BorderBrush/BorderThickness).
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        if (e.Property == PaddingProperty
            || e.Property == BorderThicknessProperty
            || e.Property == HorizontalContentAlignmentProperty)
        {
            RefreshIconPosition();
        }
    }

    private void RefreshNeon()
    {
        if (_glowBorder != null)
        {
            NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
            // B11 : on ne retire l'effet du contrôle que si le fallback
            // l'y a posé — avant, Effect = null effaçait aussi un Effect
            // posé par le consommateur sur le bouton. ClearValue
            // restaure la valeur de Style/défaut au lieu d'imposer null
            // en valeur locale.
            if (_effectFallbackPose)
            {
                ClearValue(EffectProperty);
                _effectFallbackPose = false;
            }
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            _effectFallbackPose = Neon;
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
        // sélectionné = la couleur du texte sélectionné
        // (SelectedForeground, ou noir sur cyan) — une icône
        // monochrome blanche resterait illisible sur le fond cyan.
        // Sans sélection ni IconColor : image telle quelle.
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
    // IconTintHelper : garde de dimensions (un bitmap géant
    // n'est plus lu en entier pour répondre) et verdict mis en
    // cache pour les sources gelées.
    private static bool IsMonochromeImage(Media.Imaging.BitmapSource bitmap) =>
        IconTintHelper.EstMonochrome(bitmap);

    // Teinte une image : tous les pixels opaques prennent la
    // couleur donnée (l'alpha est conservé). Délégué à
    // IconTintHelper : garde de dimensions, arithmétique sûre,
    // échec = source non teintée, cache borné. Mêmes pixels que
    // l'ancienne copie locale pour les images normales.
    private static Media.ImageSource? TintedButtonIcon(Media.ImageSource? source, Brush? brush) =>
        IconTintHelper.Teinter(source, brush);

    // Chargement : le contenu (icône + texte) est caché, l'arc
    // tourne au centre. Quand c'est fini, on remet le contenu et
    // on arrête l'animation. B3 : arrêt factorisé du spinner —
    // même corps à l'Unloaded, à la réapplication du template et
    // à la fin du chargement.
    private void StopSpinner()
    {
        _spinnerActif = false;
        if (_spinnerRotate != null && !_spinnerRotate.IsFrozen)
            _spinnerRotate.BeginAnimation(Media.RotateTransform.AngleProperty, null);
        if (_spinner != null && ReferenceEquals(_spinner.RenderTransform, _spinnerRotate))
        {
            if (_spinnerTransformRemplacePose)
            {
                _spinner.RenderTransform =
                    _spinnerTransformRemplace != null
                    && !ReferenceEquals(_spinnerTransformRemplace, Media.Transform.Identity)
                        ? _spinnerTransformRemplace
                        : null;
                _spinner.RenderTransformOrigin = _spinnerOrigineRemplacee;
            }
            // Sinon : rotation consommateur réutilisée —
            // horloge retirée, angle de base conservé.
        }
        _spinnerRotate = null;
        _spinnerTransformRemplace = null;
        _spinnerTransformRemplacePose = false;
    }

    private void OnUnloadedLoading(object sender, RoutedEventArgs e)
    {
        StopSpinner();
        // B13 : un bouton retiré de l'arbre pendant un clic
        // tenu ne garde pas son échelle au retour.
        ResetPressed();
    }

    private void OnLoadedLoading(object sender, RoutedEventArgs e) => RefreshLoading();

    // Ancêtre Collapsed (onglet masqué) : pas d'horloge
    // invisible (re-vérification 2026-12-05, TPL-02 — même
    // garde que CircularProgressBarCustom/ProgressBarCustom,
    // RA5.8 ; avant, le spinner tournait sous un ancêtre
    // masqué jusqu'au Unloaded).
    private void OnIsVisibleChangedLoading(object sender, DependencyPropertyChangedEventArgs e)
        => RefreshLoading();

    private void RefreshLoading()
    {
        // Gardes par partie : sans spinner, le contenu reste visible
        // (un template sans la partie ne peut pas montrer le
        // chargement ; masquer le contenu laisserait un bouton
        // vide). Avec spinner, chaque partie présente est pilotée
        // indépendamment — avant, le retour anticipé « spinner OU
        // panneau Grid absent » laissait le spinner Collapsed d'un
        // template consommateur dont le panneau n'est pas un Grid.
        if (_spinner == null) return;
        if (IsLoading)
        {
            if (_contentPanelElement != null) _contentPanelElement.Visibility = Visibility.Collapsed;
            _spinner.Visibility = Visibility.Visible;
            // Pas d'horloge invisible ou détachée : l'état
            // visuel est posé, la rotation repart au
            // Loaded/IsVisibleChanged (RefreshLoading relit
            // l'état).
            if (!IsVisible || !IsLoaded)
            {
                StopSpinner();
                return;
            }
            if (_spinnerActif && ReferenceEquals(_spinner.RenderTransform, _spinnerRotate)) return;
            if (_spinnerActif) StopSpinner();
            // La rotation est créée en code (pas dans le template) : un
            // RotateTransform de template est gelé et ne peut pas être
            // animé (InvalidOperationException). On remplace aussi une
            // rotation gelée si jamais il y en a une — le transform
            // remplacé est restauré à l'arrêt (StopSpinner).
            Media.RotateTransform rotate;
            if (_spinner.RenderTransform is Media.RotateTransform r && !r.IsFrozen)
            {
                rotate = r;
                _spinnerTransformRemplace = null;
                _spinnerTransformRemplacePose = false;
            }
            else
            {
                _spinnerTransformRemplace = _spinner.RenderTransform;
                _spinnerTransformRemplacePose = true;
                _spinnerOrigineRemplacee = _spinner.RenderTransformOrigin;
                rotate = new Media.RotateTransform();
                _spinner.RenderTransform = rotate;
                _spinner.RenderTransformOrigin = new Point(0.5, 0.5);
            }
            var anim = new Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(1))
            {
                RepeatBehavior = Media.Animation.RepeatBehavior.Forever
            };
            rotate.BeginAnimation(Media.RotateTransform.AngleProperty, anim);
            _spinnerRotate = rotate;
            _spinnerActif = true;
        }
        else
        {
            _spinner.Visibility = Visibility.Collapsed;
            if (_contentPanelElement != null) _contentPanelElement.Visibility = Visibility.Visible;
            StopSpinner();
        }
    }

    // Pas de clic pendant le chargement : le bouton est
    // « occupé ». IsEnabled est coercé à faux pendant le
    // chargement (B4), donc OnClick n'est en principe plus
    // atteint ; le garde reste en ceinture-bretelles. La
    // coercition préserve un IsEnabled=false posé par le
    // consommateur (elle ne fait que ETer, jamais forcer
    // à vrai).
    // IsLoading : aucun geste ne passe (rapport Samuel
    // 2026-12-16, bouton quand même cliquable). IsEnabled est
    // déjà coercé à faux, mais un clic déjà en vol ou un
    // handler d'ancêtre en Preview pouvait encore réagir :
    // on avale souris et clavier (Espace/Entrée) en tunnel.
    /// <summary>OnPreviewMouseLeftButtonDown(MouseButtonEventArgs).</summary>
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (IsLoading) { e.Handled = true; return; }
        base.OnPreviewMouseLeftButtonDown(e);
    }

    /// <summary>OnPreviewKeyDown(KeyEventArgs).</summary>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (IsLoading && (e.Key == Key.Space || e.Key == Key.Enter))
        {
            e.Handled = true;
            return;
        }
        base.OnPreviewKeyDown(e);
    }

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

    // B1 : l'échelle du clic vit sur PART_RootGrid (origine
    // 0.5,0.5 dans le template), jamais sur le contrôle — avant,
    // MouseLeave/Up/ LostMouseCapture posaient RenderTransform =
    // null sur le bouton et détruisaient un transform posé par
    // le consommateur (un ScaleTransform 1.2 d'agrandissement
    // disparaissait au premier survol). ResetPressed restaure le
    // transform que la grille racine avait avant le clic ; il
    // est aussi appelé à l'Unloaded et à la réapplication du
    // template (B13/B14).
    private void AppliquerEchellePresse()
    {
        if (_rootGrid == null || _presseVisuelleActive) return;
        _transformAvantPresse = _rootGrid.RenderTransform;
        _rootGrid.RenderTransform = new ScaleTransform(0.97, 0.97);
        _presseVisuelleActive = true;
    }

    private void ResetPressed()
    {
        SetValue(IsPressedHeldPropertyKey, false);
        if (_presseVisuelleActive && _rootGrid != null)
            _rootGrid.RenderTransform = _transformAvantPresse;
        _presseVisuelleActive = false;
        _transformAvantPresse = null;
    }

    private void ButtonCustom_MouseLeave(object sender, MouseEventArgs e)
    {
        // Tant qu'on tient le clic (IsPressedHeld), on ne
        // touche à rien : le bouton est toujours pressé, la
        // souris est juste sortie — l'échelle et le fond
        // PressedBackground restent. Sans clic tenu, il n'y
        // a rien à réinitialiser.
        if (!IsPressedHeld) return;
        // Clic tenu mais souris sortie : l'état pressé reste
        // (le relâché ou la perte de capture le terminera).
    }

    private void ButtonCustom_Down(object sender, MouseButtonEventArgs e)
    {
        // B14 : un clic déjà traité, un bouton désactivé ou
        // en chargement ne démarre pas l'état pressé.
        if (!IsEnabled || IsLoading || e.Handled) return;
        // Le bouton reste « tenu » même si la souris glisse
        // hors du bouton ensuite (voir IsPressedHeld).
        SetValue(IsPressedHeldPropertyKey, true);
        AppliquerEchellePresse();
    }

    private void ButtonCustom_Up(object sender, MouseButtonEventArgs e)
    {
        if (!IsPressedHeld) return;
        ResetPressed();
    }

    private void ButtonCustom_LostMouseCapture(object sender, MouseEventArgs e)
    {
        // Sécurité : si la capture est perdue sans relâché
        // propre (fenêtre désactivée, autre contrôle qui
        // capture...), on ne reste jamais coincé en état
        // pressé.
        ResetPressed();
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
        try { texte = (Owner as ButtonCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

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

    // IsLoading : le bouton occupé
    // avale les clics (OnClick retourne sans Click) mais
    // restait « activé » pour UIA — Invoke réussissait en
    // silence, sans aucun retour pour le lecteur d'écran.
    // IsEnabledCore faux pendant le chargement : Invoke
    // lève ElementNotEnabled (contrat de base), le bouton
    // s'annonce désactivé, et UpdateSubtree lève le
    // PropertyChanged IsEnabled aux transitions. Le visuel
    // et le clic souris sont inchangés (IsEnabled du
    // contrôle n'est pas touché).
    /// <inheritdoc/>
    protected override bool IsEnabledCore() =>
        base.IsEnabledCore()
        && !(Owner is ButtonCustom bouton && bouton.IsLoading);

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
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // La marche visuelle de base
        // (UIElementAutomationPeer.iterate) crée le peer de chaque
        // enfant visuel sans garde : un enfant du contenu
        // consommateur dont OnCreateAutomationPeer lève faisait
        // échouer GetChildrenCore, donc UpdateSubtree à chaque
        // layout. Repli gardé enfant par enfant. Pastille Badge
        // strictement Raw-only (UIA-12, run 97c6278) : la marche de
        // base la promeut en enfant direct (les Grid/Border du
        // template n'ont aucun peer) — écartée des enfants,
        // ItemStatus la porte.
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch { return UiaHelper.CollecterPeersVisuels(Owner); }
    }
}
