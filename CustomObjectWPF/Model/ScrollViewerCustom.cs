// CustomObjectWPF — ScrollViewerCustom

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
/// Zone de défilement dont la scrollbar est full customisable : on
/// enveloppe n'importe quel contenu, et la barre de défilement (la
/// pastille, la piste, le survol, l'appui, la largeur, les coins,
/// l'opacité, les flèches) se pilote par propriétés.
///
/// Classe de base (RA4.1) : ScrollViewer. Tout le défilement est
/// hérité (contenu, clavier, ScrollTo*, CanContentScroll) : rien de
/// tout ça n'est redéfini — sauf la molette (nouveau v53, A1/P31) :
/// un handler PreviewMouseWheel (handledEventsToo) fait défiler CE
/// viewer même au-dessus d'un champ de texte, en laissant les
/// contrôles défilables imbriqués gérer leur propre molette (voir
/// ScrollViewer_PreviewMouseWheel). VerticalScrollBarVisibility et
/// HorizontalScrollBarVisibility sont HÉRITÉES elles aussi (Auto,
/// Visible, Hidden, Disabled) : ne pas les redéfinir, elles
/// pilotent déjà quand la barre apparaît ou non. Seule l'APPARENCE
/// de la barre est ajoutée ici (un seul design de scrollbar,
/// vertical comme horizontal, réutilisé tel quel par ListBoxCustom
/// et ComboBoxCustom pour leurs listes internes).
///
/// Comment ça marche : le template reprend celui du ScrollViewer
/// WPF (grille + ScrollContentPresenter + PART_VerticalScrollBar /
/// PART_HorizontalScrollBar), avec un template custom posé sur les
/// deux barres. L'apparence est pilotée par des bindings (pas de
/// reconstruction du template quand une propriété change) : les
/// couleurs de la pastille / piste / survol / appui et les flèches
/// sont liées au ScrollViewerCustom par FindAncestor, la largeur et
/// l'opacité par TemplatedParent — donc tout se met à jour tout
/// seul, sans perdre la position de défilement.
///
/// Piège connu (documenté, pas un oubli) : les trois parties du
/// Track (DecreaseRepeatButton, IncreaseRepeatButton, Thumb) sont
/// des propriétés CLR, pas des DependencyProperties — on ne peut
/// pas les poser dans un template construit en code (le
/// FrameworkElementFactory ne connaît que les DPs). Elles sont
/// donc créées et branchées en code quand la barre se charge
/// (ConfigureScrollBarTrack, sur l'événement Loaded de chaque
/// barre) : la pastille et les zones de page sont l'API prévue par
/// WPF pour ça (le Track les accroche tout seul quand on les pose).
///
/// CornerRadius (nouveau v58, lot B1) : la classe de base
/// ScrollViewer (via ContentControl/Control) n'a aucun
/// CornerRadius (RA4.1 vérifié : CornerRadius vit sur Border,
/// hors de cette lignée) — la propriété est donc propre à ce
/// contrôle, au nom harmonisé (RA4.4). Elle arrondit le cadre
/// du viewer : le template enveloppe la grille dans une Border
/// (CornerRadius + Background + BorderBrush/BorderThickness
/// hérités, enfin honorés) et le contenu est détouré par une
/// géométrie arrondie (UpdateClip), pour que le contenu qui
/// défile ne dépasse pas des coins. Défaut 0 : le look
/// historique (coins vifs) est inchangé tant qu'on ne demande
/// rien (RA5.1). Avant la v58, il n'y avait pas de
/// CornerRadius du tout : la page partagée « Coins arrondis »
/// le posait par réflexion et il ne se passait rien (rapport
/// v57). Les coins des barres suivent CornerRadius quand
/// ScrollBarCornerRadius / ScrollBarTrackCornerRadius ne sont
/// pas posés eux-mêmes (le spécifique explicite gagne toujours,
/// voir RayonBarreEffectif) : un cadre arrondi ne garde pas une
/// pastille carrée par accident. La pastille de la scrollbar a
/// son ScrollBarCornerRadius, et la piste (la barre extérieure qui
/// contient la scrollbar) a son ScrollBarTrackCornerRadius (nouveau
/// v53 : avant, la piste restait un rectangle aux coins vifs alors
/// que la pastille était ronde — la scrollbar paraissait « mal
/// arrondie » dans le dropdown du ComboBox, voir P17).
/// Les flèches (quand ShowArrowButtons est vrai) ont aussi leurs
/// propriétés : ScrollBarArrowBackground, ScrollBarArrowHoverBackground
/// et ScrollBarArrowForeground (nouveau v53, P22).
/// Pas de Néon non plus (RA4.5.a) :
/// une lueur posée sur la zone de défilement flouterait le contenu
/// (RA8.1 : l'effet va sur une couche de fond, jamais sur le
/// contenu). Pas de Watermark (RA4.5) : il n'y a pas de texte à
/// saisir, un texte d'aide n'aurait aucun sens ici. Pas de fond
/// imposé : Background reste transparent par défaut (le fond vient
/// du conteneur ou de Background), sinon une enveloppe sur une
/// fenêtre sombre deviendrait un rectangle blanc.
///
/// Utilisation de base (XAML) :
///   &lt;custom:ScrollViewerCustom Height="150"&gt;
///       &lt;StackPanel&gt;...contenu long...&lt;/StackPanel&gt;
///   &lt;/custom:ScrollViewerCustom&gt;
///   &lt;custom:ScrollViewerCustom Height="150" ScrollBarThumbBrush="Cyan"
///       ScrollBarTrackBrush="#FFE8E8E8" ScrollBarWidth="10"
///       ScrollBarCornerRadius="5" /&gt;
/// En code : maZone.ScrollBarThumbBrush = Brushes.Orange;
/// </summary>
public class ScrollViewerCustom : Controls.ScrollViewer
{
    #region Valeurs par défaut partagées (un seul design, RA5.8)

    /// <summary>
    /// Pastille par défaut : gris moyen clair, lisible sur la piste
    /// claire comme sur un fond sombre (RA5.2).
    /// </summary>
    public static readonly Brush DefaultScrollBarThumbBrush = PinceauHelper.Gele(
        (Color)ColorConverter.ConvertFromString("#FFC8C8C8"));

    /// <summary>
    /// Piste par défaut : gris très clair.
    /// </summary>
    public static readonly Brush DefaultScrollBarTrackBrush = PinceauHelper.Gele(
        (Color)ColorConverter.ConvertFromString("#FFF0F0F0"));

    /// <summary>
    /// Pastille au survol par défaut : gris moyen.
    /// </summary>
    public static readonly Brush DefaultScrollBarHoverBrush = PinceauHelper.Gele(
        (Color)ColorConverter.ConvertFromString("#FFA8A8A8"));

    /// <summary>
    /// Pastille appuyée (pendant le drag) par défaut : gris foncé.
    /// </summary>
    public static readonly Brush DefaultScrollBarPressedBrush = PinceauHelper.Gele(
        (Color)ColorConverter.ConvertFromString("#FF808080"));

    /// <summary>
    /// Largeur de la barre par défaut : 12 px (barre fine moderne ;
    /// la barre WPF native fait environ 17 px).
    /// </summary>
    public const double DefaultScrollBarWidth = 12.0;

    /// <summary>
    /// Coins de la pastille par défaut : 6 (avec une barre de 12 px,
    /// la pastille a les bouts bien ronds).
    /// </summary>
    public static readonly CornerRadius DefaultScrollBarCornerRadius = new(6);

    /// <summary>
    /// Opacité de la barre par défaut : 1 (opaque).
    /// </summary>
    public const double DefaultScrollBarOpacity = 1.0;

    /// <summary>
    /// Convertisseur bool → Visibility (ShowArrowButtons → flèches
    /// visibles ou non). Sans état, partagé.
    /// </summary>
    private static readonly BooleanToVisibilityConverter BoolToVisibility = new();

    /// <summary>
    /// Template de la pastille, partagé par toutes les barres
    /// (les bindings FindAncestor se résolvent par pastille,
    /// chacune vers son propre ScrollViewerCustom).
    /// </summary>
    private static readonly ControlTemplate ThumbTemplateShared = BuildThumbTemplate();

    #endregion

    #region Dependency Properties

    /// <summary>
    /// Couleur de la pastille (la partie qu'on attrape pour défiler).
    /// Défaut : gris clair #FFC8C8C8. null = ce même gris (retombée).
    /// </summary>
    public static readonly DependencyProperty ScrollBarThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarThumbBrush),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarThumbBrush));

    /// <summary>
    /// Couleur de la piste (le fond de la barre, là où la pastille
    /// glisse). Défaut : gris très clair #FFF0F0F0. null = ce même gris.
    /// C'est aussi la couleur du petit carré du coin bas-droit quand
    /// les deux barres sont visibles en même temps.
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarTrackBrush));

    /// <summary>
    /// Couleur de la pastille quand la souris la survole. Défaut :
    /// gris moyen #FFA8A8A8. null = ce même gris.
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarHoverBrush));

    /// <summary>
    /// Couleur de la pastille quand on l'attrape (pendant le drag).
    /// Défaut : gris foncé #FF808080. null = ce même gris.
    /// </summary>
    public static readonly DependencyProperty ScrollBarPressedBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarPressedBrush),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarPressedBrush));

    /// <summary>
    /// Largeur de la barre verticale (et hauteur de la barre
    /// horizontale), en px. Défaut : 12. Une valeur NaN, négative ou
    /// sous 4 px est ramenée à 12 (une barre trop fine n'est plus
    /// attrapable à la souris).
    /// </summary>
    public static readonly DependencyProperty ScrollBarWidthProperty =
        DependencyProperty.Register(
            nameof(ScrollBarWidth),
            typeof(double),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarWidth, null, CoerceScrollBarWidth));

    /// <summary>
    /// Coins arrondis de la pastille. Défaut : 6 (bouts bien ronds
    /// avec une barre de 12 px). 0 = pastille rectangulaire.
    /// Posée explicitement, elle gagne toujours ; non posée, elle
    /// suit CornerRadius du viewer quand celui-ci est posé
    /// (v58, lot B1).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarCornerRadius));

    /// <summary>
    /// Coins arrondis de la PISTE (la barre extérieure qui contient
    /// la scrollbar, pas la pastille). Défaut : 6, comme la pastille
    /// (voir DefaultScrollBarCornerRadius) : la barre forme une
    /// pilule, la pastille ne dépasse plus d'un rectangle aux coins
    /// vifs — c'est le correctif de P17 (la scrollbar du dropdown
    /// du ComboBox paraissait « mal arrondie »). 0 = piste
    /// rectangulaire (l'ancien look). Posée explicitement, elle
    /// gagne toujours ; non posée, elle suit CornerRadius du
    /// viewer quand celui-ci est posé (v58, lot B1).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackCornerRadius),
            typeof(CornerRadius),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarCornerRadius));

    /// <summary>
    /// Opacité de la barre (0 = invisible, 1 = opaque, défaut 1).
    /// À 0, la barre est invisible mais reste cliquable : pour la
    /// masquer complètement, utiliser VerticalScrollBarVisibility
    /// ou HorizontalScrollBarVisibility = Hidden (héritées de WPF).
    /// Une valeur NaN ou hors de 0..1 est bornée.
    /// </summary>
    public static readonly DependencyProperty ScrollBarOpacityProperty =
        DependencyProperty.Register(
            nameof(ScrollBarOpacity),
            typeof(double),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarOpacity, null, CoerceScrollBarOpacity));

    /// <summary>
    /// Affiche des flèches aux deux bouts de la barre (haut / bas,
    /// gauche / droite) pour défiler ligne par ligne, comme la
    /// scrollbar WPF classique. Faux par défaut (look moderne, sans
    /// flèches). Les flèches utilisent la couleur de la pastille.
    /// </summary>
    public static readonly DependencyProperty ShowArrowButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowArrowButtons),
            typeof(bool),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Fond des flèches de la scrollbar (quand ShowArrowButtons est
    /// vrai). null (défaut) = transparent : la flèche se voit sur
    /// la piste, sans fond propre (RA5.1 : défaut neutre).
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond des flèches de la scrollbar quand la souris est dessus.
    /// null (défaut) = garde ScrollBarArrowBackground (transparent
    /// par défaut) : pas de changement au survol tant qu'on n'a
    /// rien demandé d'autre (RA5.1).
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowHoverBackground),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur des triangles des flèches de la scrollbar (quand
    /// ShowArrowButtons est vrai). null (défaut) = la couleur de la
    /// pastille (ScrollBarThumbBrush) : les flèches suivent la
    /// pastille, comme avant (RA5.1 : défaut neutre, pas de
    /// changement de look par défaut).
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowForegroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowForeground),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Coins arrondis du cadre du viewer (nouveau v58, lot B1).
    /// Défaut : 0 (coins vifs, le look historique). Posé sur la
    /// Border racine du template, avec un détourage du contenu
    /// aux mêmes rayons (voir UpdateClip) : le contenu qui
    /// défile et les coins des scrollbars suivent l'arrondi au
    /// lieu de dépasser en carré. BorderBrush et
    /// BorderThickness (hérités de Control, RA4.1) dessinent le
    /// cadre lui-même. Une composante NaN ou négative est
    /// ramenée à 0 par coercition (garde géométrique, comme les
    /// autres gardes v54).
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(new CornerRadius(0), OnCornerRadiusChanged, CoerceCornerRadius));

    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Le détourage suit le rayon tout de suite (la Border
        // suit par binding) ; avant le template, UpdateClip ne
        // fait rien et OnApplyTemplate le rappellera.
        if (d is ScrollViewerCustom viewer) viewer.UpdateClip();
    }

    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        // Garde géométrique (v58, lot B1) : chaque rayon non fini
        // ou négatif devient 0, pour que ni la Border ni le
        // détourage ne reçoivent un rayon illisible.
        CornerRadius r = (CornerRadius)baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
        => double.IsFinite(rayon) ? Math.Max(0, rayon) : 0;

    /// <summary>
    /// Gardes des deux propriétés numériques, par coercition (v54,
    /// lot G) : la valeur effective est bornée, un Binding survit
    /// (avant, un callback réécrivait la propriété via SetValue,
    /// ce qui détruisait le Binding). Les autres propriétés de
    /// scrollbar n'ont pas de callback : leurs bindings les
    /// propagent tout seuls (voir BuildScrollBarTemplate).
    /// </summary>
    private static object CoerceScrollBarWidth(DependencyObject d, object baseValue)
    {
        // Largeur : NaN -> défaut, négative -> 0 (garde géométrique).
        // Avant la v54, toute largeur sous 4 px était RESETÉE au
        // défaut (12) : un minimum codé en dur qui empêchait une
        // scrollbar fine de 2 px, un usage légitime. La propriété
        // est maintenant respectée dès 0.
        double v = (double)baseValue;
        return double.IsFinite(v) ? Math.Max(0, v) : DefaultScrollBarWidth;
    }

    private static object CoerceScrollBarOpacity(DependencyObject d, object baseValue)
    {
        // Opacité : domaine 0..1 (hors de là, WPF la borne de toute
        // façon au rendu) ; NaN -> défaut.
        double v = (double)baseValue;
        return double.IsNaN(v) ? DefaultScrollBarOpacity : Math.Clamp(v, 0.0, 1.0);
    }

    #endregion

    #region Propriétés

    public Brush ScrollBarThumbBrush
    {
        get => (Brush)GetValue(ScrollBarThumbBrushProperty);
        set => SetValue(ScrollBarThumbBrushProperty, value);
    }

    public Brush ScrollBarTrackBrush
    {
        get => (Brush)GetValue(ScrollBarTrackBrushProperty);
        set => SetValue(ScrollBarTrackBrushProperty, value);
    }

    public Brush ScrollBarHoverBrush
    {
        get => (Brush)GetValue(ScrollBarHoverBrushProperty);
        set => SetValue(ScrollBarHoverBrushProperty, value);
    }

    public Brush ScrollBarPressedBrush
    {
        get => (Brush)GetValue(ScrollBarPressedBrushProperty);
        set => SetValue(ScrollBarPressedBrushProperty, value);
    }

    public double ScrollBarWidth
    {
        get => (double)GetValue(ScrollBarWidthProperty);
        set => SetValue(ScrollBarWidthProperty, value);
    }

    public CornerRadius ScrollBarCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarCornerRadiusProperty);
        set => SetValue(ScrollBarCornerRadiusProperty, value);
    }

    public double ScrollBarOpacity
    {
        get => (double)GetValue(ScrollBarOpacityProperty);
        set => SetValue(ScrollBarOpacityProperty, value);
    }

    public bool ShowArrowButtons
    {
        get => (bool)GetValue(ShowArrowButtonsProperty);
        set => SetValue(ShowArrowButtonsProperty, value);
    }

    public CornerRadius ScrollBarTrackCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarTrackCornerRadiusProperty);
        set => SetValue(ScrollBarTrackCornerRadiusProperty, value);
    }

    public Brush? ScrollBarArrowBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowBackgroundProperty);
        set => SetValue(ScrollBarArrowBackgroundProperty, value);
    }

    public Brush? ScrollBarArrowHoverBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowHoverBackgroundProperty);
        set => SetValue(ScrollBarArrowHoverBackgroundProperty, value);
    }

    public Brush? ScrollBarArrowForeground
    {
        get => (Brush?)GetValue(ScrollBarArrowForegroundProperty);
        set => SetValue(ScrollBarArrowForegroundProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    #endregion

    #region Champs

    // Les deux barres du template, pour brancher leur événement
    // Loaded (voir OnApplyTemplate / ConfigureScrollBarTrack).
    private ScrollBar? _barreVerticale;
    private ScrollBar? _barreHorizontale;

    // La Border racine du template (cadre CornerRadius, v58 lot
    // B1) : son SizeChanged relance le détourage du contenu.
    private Controls.Border? _rootBorder;

    #endregion

    #region Constructeur

    public ScrollViewerCustom()
    {
        // Pas de Background imposé ici : une enveloppe de défilement
        // ne doit pas peindre un rectangle blanc sur une fenêtre
        // sombre (RA5.2) — le fond vient du conteneur ou de
        // Background, posé par l'utilisateur.
        Template = BuildTemplate();

        // Molette (nouveau v53, A1/P31) : handledEventsToo = true,
        // même patron que ListBoxCustom (v38) — un ancêtre peut
        // déjà avoir avalé l'événement en tunnel avant qu'il
        // arrive ici. Voir ScrollViewer_PreviewMouseWheel.
        AddHandler(UIElement.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(ScrollViewer_PreviewMouseWheel), true);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué : les anciennes barres sont jetées, mais on ne
        // garde pas de handler dessus).
        if (_barreVerticale != null) _barreVerticale.Loaded -= ScrollBar_Loaded;
        if (_barreHorizontale != null) _barreHorizontale.Loaded -= ScrollBar_Loaded;
        if (_rootBorder != null) _rootBorder.SizeChanged -= RootBorder_SizeChanged;

        _barreVerticale = Template.FindName("PART_VerticalScrollBar", this) as ScrollBar;
        _barreHorizontale = Template.FindName("PART_HorizontalScrollBar", this) as ScrollBar;
        Grid? rootGrid = Template.FindName("rootGrid", this) as Grid;

        // Cadre arrondi (v58, lot B1) : le détourage suit la
        // taille de la Border racine (SizeChanged) et le rayon
        // (OnCornerRadiusChanged). Premier détourage tout de
        // suite : ActualWidth/Height peuvent déjà être connus si
        // le template est réappliqué.
        _rootBorder = Template.FindName("rootBorder", this) as Controls.Border;
        if (_rootBorder != null)
        {
            _rootBorder.SizeChanged += RootBorder_SizeChanged;
            UpdateClip();
        }

        // Le Track de chaque barre est configuré à son Loaded (voir
        // ConfigureScrollBarTrack). Si la barre est déjà chargée
        // (template réappliqué), on configure tout de suite : le
        // Loaded ne se redéclenchera pas.
        if (_barreVerticale != null)
        {
            if (_barreVerticale.IsLoaded) ConfigureScrollBarTrack(_barreVerticale);
            else _barreVerticale.Loaded += ScrollBar_Loaded;
        }
        if (_barreHorizontale != null)
        {
            if (_barreHorizontale.IsLoaded) ConfigureScrollBarTrack(_barreHorizontale);
            else _barreHorizontale.Loaded += ScrollBar_Loaded;
        }
    }

    private void ScrollBar_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is ScrollBar barre) ConfigureScrollBarTrack(barre);
    }

    #endregion

    #region Cadre arrondi (CornerRadius, nouveau v58 lot B1)

    private void RootBorder_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateClip();

    /// <summary>
    /// Détourage du contenu aux coins CornerRadius : une Border
    /// dessine son fond et sa bordure arrondis, mais ne détoure
    /// pas son enfant — le contenu qui défile (et les coins des
    /// scrollbars) dépasserait en carré. On pose donc un Clip
    /// arrondi sur la Border racine, reconstruit quand la
    /// taille ou le rayon change. Rayons tous à 0 ou taille pas
    /// encore connue : Clip = null (aucun détourage, le rendu
    /// historique). Template pas encore appliqué : rien.
    /// </summary>
    private void UpdateClip()
    {
        if (_rootBorder == null) return;
        CornerRadius rayons = CornerRadius;
        double largeur = _rootBorder.ActualWidth;
        double hauteur = _rootBorder.ActualHeight;
        bool arrondi = rayons.TopLeft > 0 || rayons.TopRight > 0
            || rayons.BottomRight > 0 || rayons.BottomLeft > 0;
        if (!arrondi || largeur <= 0 || hauteur <= 0)
        {
            _rootBorder.Clip = null;
            return;
        }
        _rootBorder.Clip = ConstruireGeometrieArrondie(largeur, hauteur, rayons);
    }

    /// <summary>
    /// Rayons bornés pour un rectangle donné (fonction pure,
    /// extraite pour les tests console — v58, lot B1) : chaque
    /// rayon non fini ou négatif devient 0, puis les quatre
    /// rayons sont réduits par un même facteur quand la somme
    /// de deux rayons voisins dépasse le côté (la règle des
    /// rectangles arrondis : haut-gauche + haut-droite &lt;=
    /// largeur, etc.) — le même bornage que le dessin de la
    /// Border, pour que le détourage épouse le cadre dessiné.
    /// Ordre : haut-gauche, haut-droite, bas-droite, bas-gauche
    /// (celui du struct CornerRadius).
    /// </summary>
    internal static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonsBornes(double hautGauche, double hautDroite, double basDroite, double basGauche, double largeur, double hauteur)
    {
        double hg = double.IsFinite(hautGauche) ? Math.Max(0, hautGauche) : 0;
        double hd = double.IsFinite(hautDroite) ? Math.Max(0, hautDroite) : 0;
        double bd = double.IsFinite(basDroite) ? Math.Max(0, basDroite) : 0;
        double bg = double.IsFinite(basGauche) ? Math.Max(0, basGauche) : 0;
        double l = double.IsFinite(largeur) ? Math.Max(0, largeur) : 0;
        double h = double.IsFinite(hauteur) ? Math.Max(0, hauteur) : 0;
        double facteur = 1;
        if (hg + hd > 0) facteur = Math.Min(facteur, l / (hg + hd));
        if (bg + bd > 0) facteur = Math.Min(facteur, l / (bg + bd));
        if (hg + bg > 0) facteur = Math.Min(facteur, h / (hg + bg));
        if (hd + bd > 0) facteur = Math.Min(facteur, h / (hd + bd));
        return (hg * facteur, hd * facteur, bd * facteur, bg * facteur);
    }

    /// <summary>
    /// Rayon effectif d'un coin de scrollbar (fonction pure,
    /// extraite pour les tests console — v58, lot B1) : la
    /// propriété spécifique (ScrollBarCornerRadius pour la
    /// pastille, ScrollBarTrackCornerRadius pour la piste)
    /// gagne dès qu'elle est posée (toute source autre que le
    /// défaut de la DP : XAML, code, Binding, Style) ; sinon,
    /// si CornerRadius du viewer est posé, la barre suit le
    /// cadre ; sinon, la valeur spécifique (son défaut 6).
    /// CornerRadius posé à 0 explicitement : la barre devient
    /// carrée, comme le cadre — c'est un choix posé, pas un
    /// oubli. Ordre des rayons : haut-gauche, haut-droite,
    /// bas-droite, bas-gauche.
    /// </summary>
    internal static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonBarreEffectif(bool specifiquePosee, (double HautGauche, double HautDroite, double BasDroite, double BasGauche) specifique, bool cadrePose, (double HautGauche, double HautDroite, double BasDroite, double BasGauche) cadre)
    {
        return specifiquePosee || !cadrePose ? specifique : cadre;
    }

    // Rectangle arrondi (0,0,largeur,hauteur) aux rayons bornés,
    // parcouru dans le sens horaire : bord haut, coin
    // haut-droite, bord droit, coin bas-droite, bord bas, coin
    // bas-gauche, bord gauche, coin haut-gauche. Un rayon à 0
    // devient un coin vif (une ligne jusqu'au coin, pas d'arc).
    // Géométrie gelée : elle est reconstruite à chaque
    // changement, jamais mutée.
    private static Geometry ConstruireGeometrieArrondie(double largeur, double hauteur, CornerRadius rayons)
    {
        var (hg, hd, bd, bg) = RayonsBornes(
            rayons.TopLeft, rayons.TopRight, rayons.BottomRight, rayons.BottomLeft,
            largeur, hauteur);
        var figure = new PathFigure { StartPoint = new Point(hg, 0), IsClosed = true };
        figure.Segments.Add(new LineSegment(new Point(largeur - hd, 0), true));
        if (hd > 0) figure.Segments.Add(new ArcSegment(new Point(largeur, hd), new Size(hd, hd), 0, false, SweepDirection.Clockwise, true));
        else figure.Segments.Add(new LineSegment(new Point(largeur, 0), true));
        figure.Segments.Add(new LineSegment(new Point(largeur, hauteur - bd), true));
        if (bd > 0) figure.Segments.Add(new ArcSegment(new Point(largeur - bd, hauteur), new Size(bd, bd), 0, false, SweepDirection.Clockwise, true));
        else figure.Segments.Add(new LineSegment(new Point(largeur, hauteur), true));
        figure.Segments.Add(new LineSegment(new Point(bg, hauteur), true));
        if (bg > 0) figure.Segments.Add(new ArcSegment(new Point(0, hauteur - bg), new Size(bg, bg), 0, false, SweepDirection.Clockwise, true));
        else figure.Segments.Add(new LineSegment(new Point(0, hauteur), true));
        figure.Segments.Add(new LineSegment(new Point(0, hg), true));
        if (hg > 0) figure.Segments.Add(new ArcSegment(new Point(hg, 0), new Size(hg, hg), 0, false, SweepDirection.Clockwise, true));
        var geometrie = new PathGeometry();
        geometrie.Figures.Add(figure);
        geometrie.Freeze();
        return geometrie;
    }

    #endregion

    #region Molette (nouveau v53, A1/P31)

    // Molette : ce viewer défile LUI-MÊME quand la souris est
    // dessus, même au-dessus d'un champ de texte (un TextBox /
    // PasswordBox avale la molette en bulle, la page ne défilait
    // plus — la vitrine compensait avec un handler PreviewMouseWheel
    // sur contentScroll / sidebarScroll, voir la fiche lotG).
    // handledEventsToo = true : ce handler tourne même si un
    // ancêtre a déjà avalé l'événement en tunnel.
    //
    // On NE défile pas quand la source est dans un contrôle
    // défilable imbriqué qui peut défiler dans le sens voulu :
    // son propre handler (ou le défilement natif) s'en charge, et
    // la molette scrolle toujours la zone la plus proche.
    // - ListBoxCustom : son handler molette (3 lignes par cran,
    //   via WheelScrollHelper) défile sa liste si elle peut
    //   défiler dans le sens voulu ; sinon (liste de navigation
    //   dimensionnée au contenu, ou déjà au bout), c'est ce
    //   viewer qui défile — le retour systématique d'avant
    //   tuait le défilement de la navigation.
    // - ComboBoxCustom : aucun handler sur sa face (sa liste
    //   déroulante vit dans l'arbre visuel du Popup, cet
    //   événement n'y arrive pas) : la page défile.
    // - NumericUpDownCustom : la molette change sa valeur quand
    //   IsMouseWheelEnabled est vrai (son OnMouseWheel en bulle
    //   marque l'événement traité) ; désactivée, la molette
    //   revient à ce viewer (v58, lot B1 : avant, le retour
    //   systématique laissait le défilement natif en bulle s'en
    //   charger — même résultat, pas unifié).
    // - RichTextBoxCustom : test de direction comme les listes
    //   (v58, lot B1) — son handler molette (3 lignes par cran)
    //   défile son éditeur s'il peut défiler dans le sens voulu ;
    //   au bout, c'est ce viewer qui défile (et le Handled posé
    //   ici saute le handler de l'éditeur, abonné sans
    //   handledEventsToo : pas de relais en double).
    // - ScrollViewer (custom ou WPF, ex. PART_ContentHost d'un
    //   TextBox / RichTextBox, ou ScrollViewerCustom imbriqué) :
    //   test de direction — s'il peut défiler dans le sens voulu,
    //   on le laisse faire ; sinon (déjà au bout), c'est ce viewer
    //   qui défile.
    // Un champ de texte simple (une ligne) n'a rien de défilable :
    // on arrive jusqu'ici et la page défile — c'est le comportement
    // que la vitrine obtenait avec son handler contentScroll.
    //
    // Pas (v58, lot B1) : 3 lignes par cran via
    // WheelScrollHelper.ScrollInnerList, comme les listes et
    // RichTextBoxCustom (RA5.8) — le même code, pas une copie.
    // Avant, ce viewer défilait du Delta brut
    // (ScrollToVerticalOffset(VerticalOffset - e.Delta), choix
    // du lot F) : 120 unités par cran. En défilement logique
    // (CanContentScroll, ex. : le viewer interne des listes),
    // ces 120 unités sont 120 ITEMS : un cran envoyait la liste
    // directement à la fin (rapport v57, 8 signalements) — et le
    // handler de la liste avait déjà défilé ses 3 lignes dans le
    // même tunnel, sans que rien n'empêche ce second défilement
    // (handledEventsToo). Deux correctifs : propriétaire unique
    // (e.Handled respecté, ci-dessous) et pas en lignes (le
    // Delta brut ne touche plus jamais un offset logique).
    // Shift + molette = on laisse passer (le défilement
    // horizontal natif de WPF s'en occupe). Quand ce viewer est
    // déjà en haut / en bas, on ne touche à rien : l'ancêtre
    // peut défiler (ScrollInnerList ne pose Handled que si
    // l'offset a vraiment bougé).
    private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Delta == 0) return;
        if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift) return;

        // Propriétaire unique (v58, lot B1) : un Handled déjà
        // posé dans ce tunnel veut dire qu'un handler plus
        // profond a déjà défilé pour CET événement (la liste via
        // WheelScrollHelper, l'éditeur RichTextBox, le viewer
        // ancêtre en relais). Redéfiler ici doublait le pas —
        // avec l'ancien pas en Delta brut, la liste partait
        // directement à la fin. L'abonnement reste en
        // handledEventsToo = true (le handler tourne et constate
        // le Handled), mais il ne redéfile plus jamais par-dessus
        // un défilement déjà fait.
        if (e.Handled) return;

        DependencyObject? source = e.OriginalSource as DependencyObject;
        while (source != null)
        {
            if (source is NumericUpDownCustom numeric)
            {
                // Molette activée : elle change la valeur (bulle),
                // la page ne défile pas. Désactivée : on continue
                // vers ce viewer, qui défile comme ailleurs.
                if (numeric.IsMouseWheelEnabled) return;
            }
            if (source is ListBoxCustom liste)
            {
                // La liste défile elle-même (son handler, 3 lignes
                // par cran) SEULEMENT si elle peut défiler dans le
                // sens voulu. Sinon — liste de navigation
                // dimensionnée au contenu, ou déjà au bout — on
                // continue vers ce viewer : avant, le retour
                // systématique tuait le défilement de la
                // navigation (il fallait tirer la barre).
                ScrollViewer? interieur = WheelScrollHelper.FindInnerScrollViewer(liste);
                if (interieur != null && WheelScrollHelper.PeutDefiler(interieur, e.Delta)) return;
            }
            if (source is RichTextBoxCustom riche)
            {
                // Même test de direction que les listes (v58, lot
                // B1) : avant, le retour systématique laissait le
                // relais au seul ré-événement en bulle de
                // l'éditeur. Si l'éditeur peut défiler, son
                // handler s'en charge ; au bout, ce viewer défile
                // ici et le Handled posé saute le handler de
                // l'éditeur (pas de relais en double). Le
                // ScrollViewer trouvé est le premier de l'arbre
                // (l'éditeur) : si la souris est sur l'aperçu,
                // c'est le relais en bulle de l'aperçu qui
                // défile la page — un seul défilement dans les
                // deux cas.
                ScrollViewer? interieur = WheelScrollHelper.FindInnerScrollViewer(riche);
                if (interieur != null && WheelScrollHelper.PeutDefiler(interieur, e.Delta)) return;
            }
            if (source is ScrollViewer scroll)
            {
                // Ce viewer lui-même : c'est lui qui doit défiler.
                if (scroll == this) break;
                // Imbriqué : s'il peut défiler dans le sens voulu,
                // on le laisse faire (son handler / le natif).
                if (WheelScrollHelper.PeutDefiler(scroll, e.Delta)) return;
                // Déjà au bout dans ce sens : on remonte vers ce viewer.
            }
            // Remontée protégée : la source peut être un élément de
            // texte (Run, Paragraph, FlowDocument du RichTextBox),
            // qui n'est pas un Visual — VisualTreeHelper.GetParent
            // lève alors InvalidOperationException (crash molette
            // rapporté par Samuel le 2026-12-01). Les non-Visual
            // remontent par l'arbre logique (texte -> document ->
            // RichTextBox), puis l'arbre visuel reprend.
            source = source is Visual || source is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        // Ce viewer défile : 3 lignes par cran, bornes et Handled
        // seulement si l'offset a bougé (WheelScrollHelper,
        // gardes v57 W1/W2 — v58, lot B1).
        WheelScrollHelper.ScrollInnerList(this, e);
    }

    #endregion

    #region Helpers

    // Binding vers une propriété de ce ScrollViewerCustom, depuis
    // un élément de son template (pastille, flèche, piste) : on
    // remonte l'arbre visuel jusqu'au premier ScrollViewerCustom.
    // (Dans le template d'une barre, TemplatedParent = la barre
    // elle-même, pas le ScrollViewer : il faut remonter d'un cran
    // avec FindAncestor — même principe que AncestorBinding dans
    // ListBoxCustom.)
    private static WPF.Data.Binding AncestorBinding(string path)
    {
        return new WPF.Data.Binding(path)
        {
            RelativeSource = new WPF.Data.RelativeSource(
                WPF.Data.RelativeSourceMode.FindAncestor, typeof(ScrollViewerCustom), 1)
        };
    }

    /// <summary>
    /// Binding vers une propriété PINCEAU de ce ScrollViewerCustom,
    /// avec retombée sur le pinceau par défaut quand elle vaut null
    /// (MultiBinding + FirstNonNullBrushConverter, comme les
    /// triggers de survol du ButtonCustom) : un null explicite ne
    /// rend jamais la barre invisible, il redonne le gris neutre.
    /// </summary>
    private static WPF.Data.BindingBase BrushBinding(string path, Brush defaut)
    {
        MultiBinding multi = new() { Converter = new FirstNonNullBrushConverter() };
        multi.Bindings.Add(AncestorBinding(path));
        multi.Bindings.Add(new WPF.Data.Binding { Source = defaut });
        return multi;
    }

    /// <summary>
    /// Même retombée null que BrushBinding, mais avec une CHAÎNE de
    /// propriétés (ex. : ScrollBarArrowForeground, sinon
    /// ScrollBarThumbBrush, sinon le gris par défaut) : le premier
    /// pinceau non nul gagne (FirstNonNullBrushConverter).
    /// </summary>
    private static WPF.Data.BindingBase BrushBindingMulti(Brush defaut, params string[] chemins)
    {
        MultiBinding multi = new() { Converter = new FirstNonNullBrushConverter() };
        foreach (string chemin in chemins) multi.Bindings.Add(AncestorBinding(chemin));
        multi.Bindings.Add(new WPF.Data.Binding { Source = defaut });
        return multi;
    }

    /// <summary>
    /// Binding du rayon d'un coin de scrollbar (pastille ou
    /// piste) : la valeur spécifique, le CornerRadius du viewer
    /// et le viewer lui-même (pour lire les sources de valeur),
    /// départagés par RayonBarreEffectif via
    /// ScrollBarCornerRadiusConverter (v58, lot B1).
    /// </summary>
    private static WPF.Data.BindingBase ScrollBarRadiusBinding(string specifique, bool piste)
    {
        MultiBinding multi = new()
        {
            Converter = new ScrollBarCornerRadiusConverter(),
            ConverterParameter = piste
        };
        multi.Bindings.Add(AncestorBinding(specifique));
        multi.Bindings.Add(AncestorBinding(nameof(CornerRadius)));
        multi.Bindings.Add(new WPF.Data.Binding
        {
            RelativeSource = new WPF.Data.RelativeSource(
                WPF.Data.RelativeSourceMode.FindAncestor, typeof(ScrollViewerCustom), 1)
        });
        return multi;
    }

    /// <summary>
    /// Départage ScrollBarCornerRadius / ScrollBarTrackCornerRadius
    /// et CornerRadius (v58, lot B1) : « posée » = source de
    /// valeur autre que le défaut de la DP
    /// (DependencyPropertyHelper.GetValueSource) — le
    /// convertisseur reçoit le viewer en troisième valeur pour
    /// lire ces sources, ce qu'une valeur seule ne dit pas.
    /// Entrées illisibles (template pas encore résolu) : la
    /// valeur spécifique telle quelle.
    /// </summary>
    private sealed class ScrollBarCornerRadiusConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 3 || values[0] is not CornerRadius specifique
                || values[1] is not CornerRadius cadre
                || values[2] is not ScrollViewerCustom viewer)
                return values.Length > 0 ? values[0] : new CornerRadius(0);
            DependencyProperty dpSpecifique = parameter is true
                ? ScrollBarTrackCornerRadiusProperty
                : ScrollBarCornerRadiusProperty;
            bool specifiquePosee = DependencyPropertyHelper.GetValueSource(viewer, dpSpecifique)
                .BaseValueSource != BaseValueSource.Default;
            bool cadrePose = DependencyPropertyHelper.GetValueSource(viewer, CornerRadiusProperty)
                .BaseValueSource != BaseValueSource.Default;
            var (hg, hd, bd, bg) = RayonBarreEffectif(
                specifiquePosee,
                (specifique.TopLeft, specifique.TopRight, specifique.BottomRight, specifique.BottomLeft),
                cadrePose,
                (cadre.TopLeft, cadre.TopRight, cadre.BottomRight, cadre.BottomLeft));
            return new CornerRadius(hg, hd, bd, bg);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Même retombée null que BrushBinding, mais depuis le
    /// TemplatedParent (pour le carré du coin, dans le template du
    /// ScrollViewer lui-même).
    /// </summary>
    private static WPF.Data.BindingBase TemplatedBrushBinding(string path, Brush defaut)
    {
        MultiBinding multi = new() { Converter = new FirstNonNullBrushConverter() };
        multi.Bindings.Add(new WPF.Data.Binding(path)
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        multi.Bindings.Add(new WPF.Data.Binding { Source = defaut });
        return multi;
    }

    #endregion

    #region Track des scrollbars (pastille + zones de page)

    /// <summary>
    /// Branche les trois parties du Track d'une barre : la pastille
    /// (Thumb), la zone de page avant (clic = une page en arrière)
    /// et la zone de page après (clic = une page en avant). Les
    /// propriétés DecreaseRepeatButton / IncreaseRepeatButton /
    /// Thumb du Track sont des propriétés CLR, pas des DPs : on ne
    /// peut pas les poser dans le template construit en code, on les
    /// pose ici, en code, quand la barre se charge. Le Track les
    /// accroche tout seul (clic de page, drag de la pastille).
    /// Si le Track n'existe pas encore (template de la barre pas
    /// appliqué), on réessaie au prochain tour de message.
    /// </summary>
    private void ConfigureScrollBarTrack(ScrollBar barre, bool reessai = false)
    {
        if (barre.Template?.FindName("PART_Track", barre) is not Track track)
        {
            // Template de la barre pas encore appliqué : on réessaie
            // une seule fois après la mise en page (le Loaded a déjà
            // eu lieu). Pas de boucle : si le Track n'existe toujours
            // pas (template remplacé sans PART_Track), on abandonne.
            if (!reessai)
            {
                Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Loaded,
                    new Action(() => ConfigureScrollBarTrack(barre, true)));
            }
            return;
        }
        if (track.Thumb != null) return; // Déjà configuré (Loaded redéclenché).

        bool verticale = barre.Orientation == Controls.Orientation.Vertical;

        // La pastille : un Thumb dont le template est partagé (les
        // couleurs viennent des bindings FindAncestor, donc il se
        // met à jour tout seul quand les propriétés changent).
        // Taille mini 20 px pour rester attrapable quand le contenu
        // est très long (la pastille devient minuscule sinon).
        Thumb pouce = new()
        {
            Focusable = false,
            Template = ThumbTemplateShared
        };
        if (verticale) pouce.MinHeight = 20.0;
        else pouce.MinWidth = 20.0;
        track.Thumb = pouce;

        // Zones de page : des RepeatButtons transparents (même Style
        // que les flèches), commande = une page dans la direction.
        Style styleRepeat = BuildTransparentRepeatButtonStyle();
        RepeatButton pageAvant = new()
        {
            Style = styleRepeat,
            Focusable = false,
            Command = verticale ? ScrollBar.PageUpCommand : ScrollBar.PageLeftCommand
        };
        RepeatButton pageApres = new()
        {
            Style = styleRepeat,
            Focusable = false,
            Command = verticale ? ScrollBar.PageDownCommand : ScrollBar.PageRightCommand
        };
        track.DecreaseRepeatButton = pageAvant;
        track.IncreaseRepeatButton = pageApres;
    }

    #endregion

    #region Template du ScrollViewer

    /// <summary>
    /// Template du ScrollViewer WPF, repris tel quel (grille 2x2,
    /// ScrollContentPresenter + les deux PART_ ScrollBar + le petit
    /// carré du coin), avec un template custom posé sur chaque barre.
    /// Les bindings Value sont en OneWay explicite : VerticalOffset
    /// / HorizontalOffset sont en lecture seule, un TwoWay (le
    /// défaut de RangeBase.Value) essaierait de les écrire.
    /// CanHorizontallyScroll / CanVerticallyScroll du présentateur
    /// ne sont pas posés : ce sont des propriétés CLR (pas des DPs)
    /// et leur défaut (faux) est déjà celui du template WPF.
    /// </summary>
    private ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Border racine (v58, lot B1) : elle porte le cadre
        // arrondi (CornerRadius) et le fond — avant, le fond
        // était sur la grille, sans aucun arrondi possible. La
        // grille garde la mise en page (contenu + barres) ; le
        // détourage du contenu est posé sur cette Border par
        // UpdateClip. BorderBrush/BorderThickness sont les DPs
        // hérités de Control (RA4.1) : enfin honorés par le
        // template (défaut 0 : aucun cadre tant qu'on n'en
        // demande pas).
        FrameworkElementFactory bordure = new(typeof(Controls.Border));
        bordure.Name = "rootBorder";
        bordure.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
        bordure.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        bordure.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        bordure.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });

        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "rootGrid";
        grid.SetValue(UIElement.SnapsToDevicePixelsProperty, true);

        FrameworkElementFactory colContenu = new(typeof(ColumnDefinition));
        colContenu.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colBarre = new(typeof(ColumnDefinition));
        colBarre.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        grid.AppendChild(colContenu);
        grid.AppendChild(colBarre);

        FrameworkElementFactory ligContenu = new(typeof(RowDefinition));
        ligContenu.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory ligBarre = new(typeof(RowDefinition));
        ligBarre.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        grid.AppendChild(ligContenu);
        grid.AppendChild(ligBarre);

        // Coin bas-droit (visible quand les deux barres sont là) :
        // même fond que la piste, pour ne pas avoir un carré blanc.
        FrameworkElementFactory coin = new(typeof(Rectangle));
        coin.Name = "corner";
        coin.SetValue(Controls.Grid.ColumnProperty, 1);
        coin.SetValue(Controls.Grid.RowProperty, 1);
        coin.SetBinding(
            Rectangle.FillProperty,
            TemplatedBrushBinding(nameof(ScrollBarTrackBrush), DefaultScrollBarTrackBrush));
        grid.AppendChild(coin);

        // Le présentateur du contenu : c'est lui que le ScrollViewer
        // pilote (PART_ScrollContentPresenter, nom imposé par WPF).
        FrameworkElementFactory presentateur = new(typeof(Controls.ScrollContentPresenter));
        presentateur.Name = "PART_ScrollContentPresenter";
        presentateur.SetValue(Controls.Grid.ColumnProperty, 0);
        presentateur.SetValue(Controls.Grid.RowProperty, 0);
        presentateur.SetBinding(
            Controls.ScrollContentPresenter.ContentProperty,
            new WPF.Data.Binding(nameof(Content)) { RelativeSource = templatedParent });
        presentateur.SetBinding(
            Controls.ScrollContentPresenter.ContentTemplateProperty,
            new WPF.Data.Binding(nameof(ContentTemplate)) { RelativeSource = templatedParent });
        presentateur.SetBinding(
            Controls.ScrollContentPresenter.CanContentScrollProperty,
            new WPF.Data.Binding(nameof(CanContentScroll)) { RelativeSource = templatedParent });
        presentateur.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
        grid.AppendChild(presentateur);

        // Barre verticale (PART_VerticalScrollBar, nom imposé par WPF).
        // Sa largeur vient de ScrollBarWidth (binding : elle suit les
        // changements sans reconstruire le template), son opacité de
        // ScrollBarOpacity, son template est le template custom.
        FrameworkElementFactory verticale = new(typeof(ScrollBar));
        verticale.Name = "PART_VerticalScrollBar";
        verticale.SetValue(Controls.Grid.ColumnProperty, 1);
        verticale.SetValue(Controls.Grid.RowProperty, 0);
        verticale.SetValue(ScrollBar.OrientationProperty, Controls.Orientation.Vertical);
        verticale.SetBinding(
            ScrollBar.ValueProperty,
            new WPF.Data.Binding(nameof(VerticalOffset)) { RelativeSource = templatedParent, Mode = WPF.Data.BindingMode.OneWay });
        verticale.SetBinding(
            ScrollBar.MaximumProperty,
            new WPF.Data.Binding(nameof(ScrollableHeight)) { RelativeSource = templatedParent });
        verticale.SetBinding(
            ScrollBar.ViewportSizeProperty,
            new WPF.Data.Binding(nameof(ViewportHeight)) { RelativeSource = templatedParent });
        verticale.SetBinding(
            UIElement.VisibilityProperty,
            new WPF.Data.Binding(nameof(ComputedVerticalScrollBarVisibility)) { RelativeSource = templatedParent });
        verticale.SetBinding(
            FrameworkElement.WidthProperty,
            new WPF.Data.Binding(nameof(ScrollBarWidth)) { RelativeSource = templatedParent });
        verticale.SetBinding(
            UIElement.OpacityProperty,
            new WPF.Data.Binding(nameof(ScrollBarOpacity)) { RelativeSource = templatedParent });
        verticale.SetValue(Controls.Control.TemplateProperty,
            BuildScrollBarTemplate(Controls.Orientation.Vertical));
        grid.AppendChild(verticale);

        // Barre horizontale (PART_HorizontalScrollBar) : miroir de la
        // verticale — ScrollBarWidth pilote ici sa HAUTEUR.
        FrameworkElementFactory horizontale = new(typeof(ScrollBar));
        horizontale.Name = "PART_HorizontalScrollBar";
        horizontale.SetValue(Controls.Grid.ColumnProperty, 0);
        horizontale.SetValue(Controls.Grid.RowProperty, 1);
        horizontale.SetValue(ScrollBar.OrientationProperty, Controls.Orientation.Horizontal);
        horizontale.SetBinding(
            ScrollBar.ValueProperty,
            new WPF.Data.Binding(nameof(HorizontalOffset)) { RelativeSource = templatedParent, Mode = WPF.Data.BindingMode.OneWay });
        horizontale.SetBinding(
            ScrollBar.MaximumProperty,
            new WPF.Data.Binding(nameof(ScrollableWidth)) { RelativeSource = templatedParent });
        horizontale.SetBinding(
            ScrollBar.ViewportSizeProperty,
            new WPF.Data.Binding(nameof(ViewportWidth)) { RelativeSource = templatedParent });
        horizontale.SetBinding(
            UIElement.VisibilityProperty,
            new WPF.Data.Binding(nameof(ComputedHorizontalScrollBarVisibility)) { RelativeSource = templatedParent });
        horizontale.SetBinding(
            FrameworkElement.HeightProperty,
            new WPF.Data.Binding(nameof(ScrollBarWidth)) { RelativeSource = templatedParent });
        horizontale.SetBinding(
            UIElement.OpacityProperty,
            new WPF.Data.Binding(nameof(ScrollBarOpacity)) { RelativeSource = templatedParent });
        horizontale.SetValue(Controls.Control.TemplateProperty,
            BuildScrollBarTemplate(Controls.Orientation.Horizontal));
        grid.AppendChild(horizontale);

        bordure.AppendChild(grid);

        ControlTemplate template = new(typeof(ScrollViewerCustom));
        template.VisualTree = bordure;

        return template;
    }

    #endregion

    #region Template des ScrollBars

    /// <summary>
    /// Template d'une barre (verticale ou horizontale) : une grille
    /// dont le fond est la piste, avec un Track (PART_Track) au
    /// milieu et une flèche à chaque bout. Les flèches sont toujours
    /// dans le template, mais masquées (Collapsed, donc 0 px) quand
    /// ShowArrowButtons est faux : pas besoin de reconstruire le
    /// template pour les afficher ou les cacher. La pastille et les
    /// zones de page du Track sont branchées en code au Loaded de
    /// la barre (voir ConfigureScrollBarTrack) : ce sont des
    /// propriétés CLR du Track, pas des DPs.
    /// </summary>
    private ControlTemplate BuildScrollBarTemplate(Controls.Orientation orientation)
    {
        bool verticale = orientation == Controls.Orientation.Vertical;
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Style des flèches : fond + survol pilotés par
        // ScrollBarArrowBackground / ScrollBarArrowHoverBackground
        // (nouveau v53, P22). Les zones de page du Track gardent,
        // elles, le style transparent générique (voir
        // ConfigureScrollBarTrack).
        Style styleFleche = BuildArrowRepeatButtonStyle();

        ControlTemplate template = new(typeof(ScrollBar));

        FrameworkElementFactory grille = new(typeof(Controls.Grid));
        grille.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        // La grille elle-même est transparente : le fond de la piste
        // est porté par la Border ci-dessous (nouveau v53, P17/P22) —
        // une Grid n'a pas de CornerRadius, alors que la Border, si :
        // avant, le fond de la piste était un rectangle aux coins
        // vifs qui dépassait des coins arrondis de la pastille et du
        // cadre du dropdown (la scrollbar paraissait « mal arrondie »).
        grille.SetValue(Controls.Panel.BackgroundProperty, Media.Brushes.Transparent);

        // Fond de la piste : une Border aux coins
        // ScrollBarTrackCornerRadius (6 par défaut, comme la
        // pastille), derrière le Track et les flèches (ajoutée en
        // premier = en dessous en Z). Elle couvre toute la grille
        // (RowSpan / ColumnSpan 3, selon l'orientation).
        FrameworkElementFactory piste = new(typeof(Controls.Border));
        piste.SetBinding(
            Controls.Border.BackgroundProperty,
            BrushBinding(nameof(ScrollBarTrackBrush), DefaultScrollBarTrackBrush));
        piste.SetBinding(
            Controls.Border.CornerRadiusProperty,
            ScrollBarRadiusBinding(nameof(ScrollBarTrackCornerRadius), piste: true));
        if (verticale) piste.SetValue(Controls.Grid.RowSpanProperty, 3);
        else piste.SetValue(Controls.Grid.ColumnSpanProperty, 3);
        grille.AppendChild(piste);

        if (verticale)
        {
            FrameworkElementFactory ligHaut = new(typeof(RowDefinition));
            ligHaut.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
            FrameworkElementFactory ligMilieu = new(typeof(RowDefinition));
            ligMilieu.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory ligBas = new(typeof(RowDefinition));
            ligBas.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
            grille.AppendChild(ligHaut);
            grille.AppendChild(ligMilieu);
            grille.AppendChild(ligBas);
        }
        else
        {
            FrameworkElementFactory colGauche = new(typeof(ColumnDefinition));
            colGauche.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            FrameworkElementFactory colMilieu = new(typeof(ColumnDefinition));
            colMilieu.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colDroite = new(typeof(ColumnDefinition));
            colDroite.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            grille.AppendChild(colGauche);
            grille.AppendChild(colMilieu);
            grille.AppendChild(colDroite);
        }

        // Le Track : il connaît la position et la taille de la
        // pastille grâce à ses bindings vers la barre (Minimum /
        // Maximum / Value / ViewportSize). IsDirectionReversed =
        // vrai en vertical (le haut = le début), faux en horizontal.
        // Les noms Minimum / Maximum / Value / ViewportSize sont en
        // littéral : nameof ne les trouve pas ici (ce sont des
        // propriétés de RangeBase / Track, pas de ce contrôle).
        FrameworkElementFactory track = new(typeof(Track));
        track.Name = "PART_Track";
        track.SetValue(Track.IsDirectionReversedProperty, verticale);
        track.SetValue(Track.OrientationProperty, orientation);
        track.SetBinding(
            Track.MinimumProperty,
            new WPF.Data.Binding("Minimum") { RelativeSource = templatedParent });
        track.SetBinding(
            Track.MaximumProperty,
            new WPF.Data.Binding("Maximum") { RelativeSource = templatedParent });
        // Value en TwoWay explicite : le drag de la pastille doit
        // remonter vers la ScrollBar (sinon le ScrollViewer ne
        // défile pas), et le défilement doit redescendre vers
        // la pastille. Le mode par défaut du binding ne suffit
        // pas à garantir ça : on le pose explicitement.
        track.SetBinding(
            Track.ValueProperty,
            new WPF.Data.Binding("Value") { RelativeSource = templatedParent, Mode = WPF.Data.BindingMode.TwoWay });
        track.SetBinding(
            Track.ViewportSizeProperty,
            new WPF.Data.Binding("ViewportSize") { RelativeSource = templatedParent });
        if (verticale) track.SetValue(Controls.Grid.RowProperty, 1);
        else track.SetValue(Controls.Grid.ColumnProperty, 1);
        grille.AppendChild(track);

        // Flèches : un triangle de 8 px, couleur de la pastille
        // (lié, donc il suit ScrollBarThumbBrush), commande = une
        // ligne dans la direction voulue. Visibles seulement si
        // ShowArrowButtons est vrai (Collapsed sinon : 0 px).
        FrameworkElementFactory flecheDebut = BuildArrowButton(
            styleFleche,
            verticale ? ScrollBar.LineUpCommand : ScrollBar.LineLeftCommand,
            verticale ? "M 0,6 L 4,0 L 8,6 Z" : "M 6,0 L 0,4 L 6,8 Z");
        FrameworkElementFactory flecheFin = BuildArrowButton(
            styleFleche,
            verticale ? ScrollBar.LineDownCommand : ScrollBar.LineRightCommand,
            verticale ? "M 0,0 L 4,6 L 8,0 Z" : "M 0,0 L 6,4 L 0,8 Z");
        if (verticale)
        {
            flecheDebut.SetValue(Controls.Grid.RowProperty, 0);
            flecheFin.SetValue(Controls.Grid.RowProperty, 2);
        }
        else
        {
            flecheDebut.SetValue(Controls.Grid.ColumnProperty, 0);
            flecheFin.SetValue(Controls.Grid.ColumnProperty, 2);
        }
        grille.AppendChild(flecheDebut);
        grille.AppendChild(flecheFin);

        template.VisualTree = grille;

        return template;
    }

    /// <summary>
    /// Template de la pastille : un Border aux coins arrondis, dont
    /// la couleur vient de ScrollBarThumbBrush (lié : elle suit les
    /// changements tout seul, avec retombée sur le gris par défaut
    /// si la propriété vaut null). Au survol, la couleur de
    /// ScrollBarHoverBrush ; pendant le drag, celle de
    /// ScrollBarPressedBrush (le trigger IsDragging est ajouté après
    /// IsMouseOver, donc il gagne quand les deux sont vrais).
    /// Template partagé (une seule instance pour toutes les
    /// pastilles) : les bindings FindAncestor se résolvent par
    /// pastille, chacune vers son propre ScrollViewerCustom.
    /// </summary>
    private static ControlTemplate BuildThumbTemplate()
    {
        ControlTemplate template = new(typeof(Thumb));

        FrameworkElementFactory bordure = new(typeof(Controls.Border));
        bordure.Name = "thumbBorder";
        bordure.SetBinding(
            Controls.Border.BackgroundProperty,
            BrushBinding(nameof(ScrollBarThumbBrush), DefaultScrollBarThumbBrush));
        bordure.SetBinding(
            Controls.Border.CornerRadiusProperty,
            ScrollBarRadiusBinding(nameof(ScrollBarCornerRadius), piste: false));
        template.VisualTree = bordure;

        Trigger survolTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        survolTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "thumbBorder",
            Value = BrushBinding(nameof(ScrollBarHoverBrush), DefaultScrollBarHoverBrush)
        });
        template.Triggers.Add(survolTrigger);

        Trigger dragTrigger = new()
        {
            Property = Thumb.IsDraggingProperty,
            Value = true
        };
        dragTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "thumbBorder",
            Value = BrushBinding(nameof(ScrollBarPressedBrush), DefaultScrollBarPressedBrush)
        });
        template.Triggers.Add(dragTrigger);

        return template;
    }

    /// <summary>
    /// Style d'un RepeatButton transparent (flèches du template) :
    /// juste une bordure transparente avec le contenu centré, aucun
    /// chrome de bouton.
    /// </summary>
    private static Style BuildTransparentRepeatButtonStyle()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        Style style = new(typeof(RepeatButton));

        ControlTemplate template = new(typeof(RepeatButton));
        FrameworkElementFactory bordure = new(typeof(Controls.Border));
        bordure.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
        FrameworkElementFactory presentateur = new(typeof(Controls.ContentPresenter));
        // "Content" en littéral : nameof(Content) ne compile pas ici
        // (le TemplatedParent de ce template est le RepeatButton,
        // pas ce contrôle).
        presentateur.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content") { RelativeSource = templatedParent });
        presentateur.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        presentateur.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        bordure.AppendChild(presentateur);
        template.VisualTree = bordure;

        style.Setters.Add(new Setter(Controls.Control.TemplateProperty, template));

        return style;
    }

    /// <summary>
    /// Style des flèches de la scrollbar (nouveau v53, P22) : comme
    /// le style transparent générique (bordure + contenu centré,
    /// aucun chrome de bouton), mais le fond est piloté par
    /// ScrollBarArrowBackground (transparent par défaut) et le survol
    /// par ScrollBarArrowHoverBackground (qui retombe sur le fond de
    /// la flèche, donc pas de changement visible par défaut — RA5.1).
    /// Les bindings remontent jusqu'au ScrollViewerCustom (FindAncestor),
    /// comme ceux de la pastille.
    /// </summary>
    private static Style BuildArrowRepeatButtonStyle()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        Style style = new(typeof(RepeatButton));

        ControlTemplate template = new(typeof(RepeatButton));
        FrameworkElementFactory bordure = new(typeof(Controls.Border));
        bordure.Name = "arrowBorder";
        bordure.SetBinding(
            Controls.Border.BackgroundProperty,
            BrushBindingMulti(Media.Brushes.Transparent, nameof(ScrollBarArrowBackground)));
        FrameworkElementFactory presentateur = new(typeof(Controls.ContentPresenter));
        // "Content" en littéral : nameof(Content) ne compile pas ici
        // (le TemplatedParent de ce template est le RepeatButton,
        // pas ce contrôle).
        presentateur.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content") { RelativeSource = templatedParent });
        presentateur.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        presentateur.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        bordure.AppendChild(presentateur);
        template.VisualTree = bordure;

        // Survol : fond ScrollBarArrowHoverBackground, sinon le fond
        // de la flèche (donc transparent par défaut : pas de
        // changement visible tant qu'on n'a rien défini).
        Trigger survolTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        survolTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "arrowBorder",
            Value = BrushBindingMulti(Media.Brushes.Transparent,
                nameof(ScrollBarArrowHoverBackground), nameof(ScrollBarArrowBackground))
        });
        template.Triggers.Add(survolTrigger);

        style.Setters.Add(new Setter(Controls.Control.TemplateProperty, template));

        return style;
    }

    /// <summary>
    /// Une flèche de scrollbar : un RepeatButton transparent dont
    /// le contenu est un triangle (Path, 8 px) à la couleur de la
    /// pastille (lié : il suit ScrollBarThumbBrush). Commande = une
    /// ligne dans la direction voulue. Visible seulement si
    /// ShowArrowButtons est vrai (binding + convertisseur).
    /// </summary>
    private static FrameworkElementFactory BuildArrowButton(Style styleRepeat, ICommand commande, string triangle)
    {
        FrameworkElementFactory bouton = new(typeof(RepeatButton));
        bouton.SetValue(RepeatButton.StyleProperty, styleRepeat);
        bouton.SetValue(RepeatButton.CommandProperty, commande);
        bouton.SetValue(FrameworkElement.FocusableProperty, false);
        bouton.SetBinding(
            UIElement.VisibilityProperty,
            new WPF.Data.Binding(nameof(ShowArrowButtons))
            {
                RelativeSource = new WPF.Data.RelativeSource(
                    WPF.Data.RelativeSourceMode.FindAncestor, typeof(ScrollViewerCustom), 1),
                Converter = BoolToVisibility
            });

        FrameworkElementFactory fleche = new(typeof(Path));
        fleche.SetValue(Path.DataProperty, Geometry.Parse(triangle));
        // Couleur du triangle : ScrollBarArrowForeground, sinon la
        // couleur de la pastille (comme avant), sinon le gris par
        // défaut (nouveau v53, P22).
        fleche.SetBinding(Path.FillProperty,
            BrushBindingMulti(DefaultScrollBarThumbBrush,
                nameof(ScrollBarArrowForeground), nameof(ScrollBarThumbBrush)));
        fleche.SetValue(FrameworkElement.WidthProperty, 8.0);
        fleche.SetValue(FrameworkElement.HeightProperty, 8.0);
        fleche.SetValue(FrameworkElement.MarginProperty, new Thickness(2));
        bouton.AppendChild(fleche);

        return bouton;
    }

    #endregion
}
