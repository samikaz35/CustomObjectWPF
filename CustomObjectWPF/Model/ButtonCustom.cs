// CustomObjectWPF — ButtonCustom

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
/// Position de l'icône du ButtonCustom par rapport au texte
/// (comme Visibility en WPF : des options prédéfinies).
/// </summary>
public enum IconPosition
{
    Left,
    Right
}

public class ButtonCustom : Controls.Button
{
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

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ButtonCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ButtonCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ButtonCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ButtonCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ButtonCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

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
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HoverBackground),
            typeof(Brush),
            typeof(ButtonCustom),
            new PropertyMetadata(null));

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

    public Brush? LoadingColor
    {
        get => (Brush?)GetValue(LoadingColorProperty);
        set => SetValue(LoadingColorProperty, value);
    }

    #region Propriétés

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

    /// <summary>
    /// Texte de la pastille de badge (ex. : "3"). null par defaut
    /// (pas de pastille) ; chaine vide = pastille sans texte (point).
    /// </summary>
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>
    /// Coin ou se pose la pastille. Defaut : TopRight.
    /// </summary>
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>
    /// Fond de la pastille. null par defaut = rouge vif #FFE53935
    /// (le look attendu d'un badge de notification).
    /// </summary>
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>
    /// Couleur du texte de la pastille. null par defaut = blanc.
    /// </summary>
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

    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// Fond affiché au survol de la souris.
    /// null (défaut) = garde le Background actuel.
    /// </summary>
    public Brush HoverBackground
    {
        get => (Brush)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>
    /// Fond affiché pendant le clic.
    /// null (défaut) = garde HoverBackground si défini, sinon Background.
    /// </summary>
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
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// Fond quand IsSelected est vrai. null (défaut) = cyan
    /// #FF00D1FF (RA5.7).
    /// </summary>
    public Brush? SelectedBackground
    {
        get => (Brush?)GetValue(SelectedBackgroundProperty);
        set => SetValue(SelectedBackgroundProperty, value);
    }

    /// <summary>
    /// Couleur du texte quand IsSelected est vrai. null (défaut)
    /// = noir.
    /// </summary>
    public Brush? SelectedForeground
    {
        get => (Brush?)GetValue(SelectedForegroundProperty);
        set => SetValue(SelectedForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure quand IsSelected est vrai. null
    /// (défaut) = BorderBrush.
    /// </summary>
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
    public bool IsPressedHeld
    {
        get => (bool)GetValue(IsPressedHeldProperty);
    }

    #endregion

    public Media.ImageSource? Icon
    {
        get => (Media.ImageSource?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public double IconWidth
    {
        get => (double)GetValue(IconWidthProperty);
        set => SetValue(IconWidthProperty, value);
    }

    public double IconSpacing
    {
        get => (double)GetValue(IconSpacingProperty);
        set => SetValue(IconSpacingProperty, value);
    }

    #region Constructeur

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

        Template = BuildTemplate();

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

    // La lueur est appliquée sur le Border interne ("glowBorder"), PAS sur le
    // contrôle entier : le texte reste net (sinon ClearType désactivé + flou).
    private Border _glowBorder;
    private Controls.StackPanel? _contentPanel;
    private WPF.Shapes.Ellipse? _spinner;
    private Controls.Image? _iconImage;
    private Controls.ContentPresenter? _contentPresenter;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _contentPanel = Template.FindName("contentPanel", this) as Controls.StackPanel;
        _iconImage = Template.FindName("iconImage", this) as Controls.Image;
        _contentPresenter = Template.FindName("contentPresenter", this) as Controls.ContentPresenter;
        _spinner = Template.FindName("loadingSpinner", this) as WPF.Shapes.Ellipse;
        RefreshNeon();
        AttachBadge(Template.FindName("rootGrid", this) as Controls.Grid);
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
    // Les pixels transparents sont ignorés.
    private static bool IsMonochromeImage(Media.Imaging.BitmapSource bitmap)
    {
        Media.Imaging.FormatConvertedBitmap converted =
            new(bitmap, Media.PixelFormats.Bgra32, null, 0);
        int width = converted.PixelWidth;
        int height = converted.PixelHeight;
        int stride = width * 4;
        byte[] pixels = new byte[height * stride];
        converted.CopyPixels(pixels, stride, 0);
        byte? r0 = null, g0 = null, b0 = null;
        for (int n = 0; n < pixels.Length; n += 4)
        {
            if (pixels[n + 3] == 0) continue;
            if (r0 == null)
            {
                b0 = pixels[n]; g0 = pixels[n + 1]; r0 = pixels[n + 2];
            }
            else if (pixels[n] != b0 || pixels[n + 1] != g0 || pixels[n + 2] != r0)
            {
                return false;
            }
        }
        return true;
    }

    // Teinte une image : tous les pixels opaques prennent la couleur
    // donnée (l'alpha est conservé). Même logique que la teinte de
    // l'œil / de la loupe dans les autres contrôles.
    private static Media.ImageSource? TintedButtonIcon(Media.ImageSource? source, Brush? brush)
    {
        if (source == null) return null;
        if (source is not Media.Imaging.BitmapSource bitmap) return source;
        if (brush is not SolidColorBrush solid) return bitmap;
        Media.Imaging.FormatConvertedBitmap converted =
            new(bitmap, Media.PixelFormats.Bgra32, null, 0);
        int width = converted.PixelWidth;
        int height = converted.PixelHeight;
        int stride = width * 4;
        byte[] pixels = new byte[height * stride];
        converted.CopyPixels(pixels, stride, 0);
        Media.Color tint = solid.Color;
        for (int n = 0; n < pixels.Length; n += 4)
        {
            if (pixels[n + 3] > 0)
            {
                pixels[n] = tint.B;
                pixels[n + 1] = tint.G;
                pixels[n + 2] = tint.R;
            }
        }
        Media.Imaging.BitmapSource tinted = Media.Imaging.BitmapSource.Create(
            width, height, converted.DpiX, converted.DpiY,
            Media.PixelFormats.Bgra32, null, pixels, stride);
        tinted.Freeze();
        return tinted;
    }

    // Chargement : le contenu (icône + texte) est caché, l'arc tourne
    // au centre. Quand c'est fini, on remet le contenu et on arrête
    // l'animation.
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

    #region Template

    // Fond de sélection par défaut (RA5.7 : cyan #FF00D1FF +
    // texte noir, comme l'item sélectionné de ListBoxCustom —
    // RA5.8, un même défaut partout).
    private static readonly Brush SelectedDefaultBackground = CreateSelectedDefaultBackground();

    private static Brush CreateSelectedDefaultBackground()
    {
        SolidColorBrush brush = new((Color)ColorConverter.ConvertFromString("#FF00D1FF"));
        brush.Freeze();
        return brush;
    }

    // Premier pinceau non nul parmi les sources : un string =
    // propriété du bouton (binding TemplatedParent), un Brush =
    // constante de retombée (binding sur Source). Même principe
    // que les MultiBindings écrits à la main plus bas (survol /
    // pressé), factorisé pour les triggers de sélection (v56).
    private static MultiBinding FirstNonNullBinding(params object[] sources)
    {
        MultiBinding binding = new() { Converter = new FirstNonNullBrushConverter() };
        foreach (object source in sources)
        {
            binding.Bindings.Add(source is string propertyName
                ? new WPF.Data.Binding(propertyName)
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                }
                : new WPF.Data.Binding { Source = source });
        }
        return binding;
    }

    private static Controls.ControlTemplate BuildTemplate()
    {
        // Structure : un Grid avec DEUX couches superposées.
        // - "glowBorder" : le fond du bouton, qui porte la lueur néon.
        // - le ContentPresenter : le texte, SANS effet -> reste net et lisible.
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "rootGrid";

        FrameworkElementFactory glowBorder = new(typeof(Controls.Border));
        glowBorder.Name = "glowBorder";

        glowBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        glowBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        glowBorder.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        glowBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });

        // Contenu : une rangée horizontale (icône + texte), centrée.
        // Le centrage du texte est corrigé en code par RefreshIconPosition
        // (décalage de la rangée), sinon l'icône décentrerait le texte.
        FrameworkElementFactory contentPanel = new(typeof(Controls.StackPanel));
        contentPanel.Name = "contentPanel";
        contentPanel.SetValue(Controls.StackPanel.OrientationProperty, Controls.Orientation.Horizontal);
        contentPanel.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        contentPanel.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        FrameworkElementFactory iconImage = new(typeof(Controls.Image));
        iconImage.Name = "iconImage";
        // La Source est posée en code par RefreshIconColor (pas de binding) :
        // c'est elle qui décide si l'icône est teintée (monochrome) ou
        // affichée telle quelle (image en couleurs).
        iconImage.SetBinding(
            FrameworkElement.WidthProperty,
            new WPF.Data.Binding(nameof(IconWidth))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        iconImage.SetBinding(
            FrameworkElement.HeightProperty,
            new WPF.Data.Binding(nameof(IconWidth))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        iconImage.SetValue(Controls.Image.StretchProperty, Media.Stretch.Uniform);
        iconImage.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        // La marge (espacement avec le texte) est posée en code par
        // RefreshIconPosition, pas ici.

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.Name = "contentPresenter";

        presenter.SetValue(
            Controls.ContentPresenter.HorizontalAlignmentProperty,
            WPF.HorizontalAlignment.Center);

        presenter.SetValue(
            Controls.ContentPresenter.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        contentPanel.AppendChild(iconImage);
        contentPanel.AppendChild(presenter);

        // Spinner de chargement : un arc qui tourne, centré dans le
        // bouton. Caché par défaut ; RefreshLoading l'affiche (et cache
        // le contenu) quand IsLoading est vrai.
        FrameworkElementFactory spinner = new(typeof(WPF.Shapes.Ellipse));
        spinner.Name = "loadingSpinner";
        spinner.SetValue(FrameworkElement.WidthProperty, 16.0);
        spinner.SetValue(FrameworkElement.HeightProperty, 16.0);
        spinner.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        spinner.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        spinner.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        // Couleur de l'arc : LoadingColor, ou Foreground si non définie
        // (FirstNonNullBrushConverter : premier Brush non nul).
        MultiBinding strokeBinding = new() { Converter = new FirstNonNullBrushConverter() };
        strokeBinding.Bindings.Add(new WPF.Data.Binding(nameof(LoadingColor))
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        strokeBinding.Bindings.Add(new WPF.Data.Binding(nameof(Foreground))
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        spinner.SetBinding(WPF.Shapes.Shape.StrokeProperty, strokeBinding);
        spinner.SetValue(WPF.Shapes.Shape.StrokeThicknessProperty, 2.0);
        spinner.SetValue(WPF.Shapes.Shape.StrokeDashArrayProperty, new Media.DoubleCollection { 12, 38 });
        // PAS de RenderTransform ici : un RotateTransform créé dans le
        // template est GELÉ quand le template est scellé, et animer son
        // Angle lève InvalidOperationException (« objet sealed ou gelé »).
        // La rotation est créée en code dans RefreshLoading (non gelée).
        spinner.SetValue(UIElement.RenderTransformOriginProperty, new Point(0.5, 0.5));

        grid.AppendChild(glowBorder);
        grid.AppendChild(contentPanel);
        grid.AppendChild(spinner);

        Controls.ControlTemplate template = new(typeof(ButtonCustom));
        template.VisualTree = grid;

        // Pas d'icône : on cache l'image (sinon elle prend de la place).
        Trigger noIconTrigger = new()
        {
            Property = IconProperty,
            Value = null
        };
        noIconTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "iconImage",
            Value = Visibility.Collapsed
        });
        template.Triggers.Add(noIconTrigger);

        // Survol : fond HoverBackground, ou Background si non défini
        // (FirstNonNullBrushConverter : premier Brush non nul).
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        MultiBinding hoverBinding = new() { Converter = new FirstNonNullBrushConverter() };
        hoverBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBackground))
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        hoverBinding.Bindings.Add(new WPF.Data.Binding(nameof(Background))
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "glowBorder",
            Value = hoverBinding
        });
        template.Triggers.Add(hoverTrigger);

        // Sélectionné (nouveau v56) : l'état « chip actif », piloté
        // par l'application (IsSelected) — jamais basculé tout
        // seul au clic. Fond = SelectedBackground, ou le cyan de
        // sélection RA5.7 (#FF00D1FF) ; texte = SelectedForeground,
        // ou noir (lisible sur cyan : 11,56:1 calculé, fenêtre
        // sombre OK — RA5.2) ; bordure = SelectedBorderBrush, ou
        // BorderBrush. Posé APRÈS le survol : la sélection gagne
        // sur le survol (voir l'ordre complet au trigger Désactivé).
        Trigger selectedTrigger = new()
        {
            Property = IsSelectedProperty,
            Value = true
        };
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "glowBorder",
            Value = FirstNonNullBinding(nameof(SelectedBackground), SelectedDefaultBackground)
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = FirstNonNullBinding(nameof(SelectedForeground), Media.Brushes.Black)
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = FirstNonNullBinding(nameof(SelectedBorderBrush), nameof(BorderBrush))
        });
        template.Triggers.Add(selectedTrigger);

        // Sélectionné + survolé : le retour de survol reste
        // possible sur un chip actif SI HoverBackground est posé ;
        // sinon le fond sélectionné ne bouge pas (la sélection
        // gagne sur le survol, HoverBackground absent = rien à
        // montrer). Sans ce MultiTrigger, le trigger de sélection
        // écraserait le survol dans tous les cas.
        MultiTrigger selectedHoverTrigger = new();
        selectedHoverTrigger.Conditions.Add(new Condition(IsSelectedProperty, true));
        selectedHoverTrigger.Conditions.Add(new Condition(UIElement.IsMouseOverProperty, true));
        selectedHoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "glowBorder",
            Value = FirstNonNullBinding(nameof(HoverBackground), nameof(SelectedBackground), SelectedDefaultBackground)
        });
        template.Triggers.Add(selectedHoverTrigger);

        // Clic : fond PressedBackground (ajouté après = prioritaire sur le survol),
        // ou HoverBackground si défini, sinon Background.
        Trigger pressedTrigger = new()
        {
            Property = Controls.Primitives.ButtonBase.IsPressedProperty,
            Value = true
        };
        MultiBinding pressedBinding = new() { Converter = new FirstNonNullBrushConverter() };
        pressedBinding.Bindings.Add(new WPF.Data.Binding(nameof(PressedBackground))
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        pressedBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBackground))
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        pressedBinding.Bindings.Add(new WPF.Data.Binding(nameof(Background))
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        pressedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "glowBorder",
            Value = pressedBinding
        });
        template.Triggers.Add(pressedTrigger);

        // Clic tenu hors du bouton : IsPressed (WPF) retombe à false dès
        // que la souris sort, mais IsPressedHeld reste vrai tant qu'on
        // tient le clic. Ajouté après = prioritaire, même fond pressé.
        // Le trigger IsPressed ci-dessus est gardé : c'est lui qui couvre
        // le clic au clavier (Espace), où la souris n'est pas enfoncée.
        Trigger pressedHeldTrigger = new()
        {
            Property = IsPressedHeldProperty,
            Value = true
        };
        pressedHeldTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "glowBorder",
            Value = pressedBinding
        });
        template.Triggers.Add(pressedHeldTrigger);

        // Sélectionné + pressé (clavier, ou souris tenue hors du
        // bouton) : le fond pressé gagne sur le fond sélectionné,
        // mais la retombée est le fond SÉLECTIONNÉ, pas le fond
        // normal — sinon un chip actif « clignoterait » en fond
        // normal pendant le clic quand PressedBackground et
        // HoverBackground sont absents.
        MultiBinding selectedPressedBinding = FirstNonNullBinding(
            nameof(PressedBackground), nameof(HoverBackground),
            nameof(SelectedBackground), SelectedDefaultBackground);
        MultiTrigger selectedPressedTrigger = new();
        selectedPressedTrigger.Conditions.Add(new Condition(IsSelectedProperty, true));
        selectedPressedTrigger.Conditions.Add(new Condition(Controls.Primitives.ButtonBase.IsPressedProperty, true));
        selectedPressedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "glowBorder",
            Value = selectedPressedBinding
        });
        template.Triggers.Add(selectedPressedTrigger);

        MultiTrigger selectedPressedHeldTrigger = new();
        selectedPressedHeldTrigger.Conditions.Add(new Condition(IsSelectedProperty, true));
        selectedPressedHeldTrigger.Conditions.Add(new Condition(IsPressedHeldProperty, true));
        selectedPressedHeldTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "glowBorder",
            Value = selectedPressedBinding
        });
        template.Triggers.Add(selectedPressedHeldTrigger);

        // Désactivé : contrôle estompé (opacité 0,5 sur la grille
        // racine, comme ToastCustom — RA5.8 ; avant v56, un
        // ButtonCustom désactivé avait l'air actif). Posé EN
        // DERNIER : prioritaire sur tout le reste. Il ne touche
        // qu'à l'opacité : un chip sélectionné désactivé garde
        // ses couleurs de sélection, estompées. (IsMouseOver et
        // IsPressed retombent à faux quand le bouton est
        // désactivé : survol et pression ne se déclenchent pas.)
        //
        // ORDRE DE PRIORITÉ DES TRIGGERS (v56, du plus faible au
        // plus fort — dans un template WPF, le dernier trigger
        // actif qui pose une propriété gagne) :
        //   Survol < Sélectionné < Sélectionné+Survol < Pressé
        //   < Pressé tenu < Sélectionné+Pressé(+tenu) < Désactivé
        // IsLoading ne pose aucun fond (il échange le contenu
        // contre l'arc) : il compose avec tous les états sans
        // conflit, et l'arc suit Foreground (donc la couleur de
        // sélection quand le chip est actif).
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
}
