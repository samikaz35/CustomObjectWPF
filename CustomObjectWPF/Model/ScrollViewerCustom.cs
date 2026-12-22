// CustomObjectWPF — ScrollViewerCustom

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
/// Zone de défilement dont la scrollbar est full customisable : on
/// enveloppe n'importe quel contenu, et la barre de défilement (la
/// pastille, la piste, le survol, l'appui, la largeur, les coins,
/// l'opacité, les flèches) se pilote par propriétés.
///
/// Classe de base (RA4.1) : ScrollViewer. Tout le défilement est
/// hérité (contenu, clavier, ScrollTo*, CanContentScroll) : rien de
/// tout ça n'est redéfini — sauf la molette :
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
/// Comment ça marche : le template (en XAML depuis la v59,
/// Model/ScrollViewerCustom.xaml, fusionné par
/// Themes/Generic.xaml) reprend celui du ScrollViewer WPF
/// (grille + ScrollContentPresenter + PART_VerticalScrollBar /
/// PART_HorizontalScrollBar — noms et types du contrat natif),
/// avec un template custom posé sur les deux barres. Les parties
/// nommées PART_... sont le contrat du template (voir
/// [TemplatePart] ci-dessous). L'apparence est pilotée par des
/// bindings (pas de reconstruction du template quand une
/// propriété change) : les couleurs de la pastille / piste /
/// survol / appui et les flèches sont liées au
/// ScrollViewerCustom par AncestorType, la largeur et l'opacité
/// par TemplatedParent — donc tout se met à jour tout seul, sans
/// perdre la position de défilement.
///
/// Les trois parties du Track (DecreaseRepeatButton,
/// IncreaseRepeatButton, Thumb) sont des propriétés CLR, pas des
/// DependencyProperties : l'ancien template construit en code ne
/// pouvait pas les poser (le FrameworkElementFactory ne connaît
/// que les DPs), elles étaient branchées en code au Loaded de
/// chaque barre. En XAML, elles se posent déclarativement dans
/// le Track (comme le template natif de ScrollBar) : c'est fait
/// dans ScrollViewerCustom.xaml. ConfigureScrollBarTrack reste
/// en code comme filet pour un template consommateur dont le
/// PART_Track n'aurait pas de pastille.
///
/// CornerRadius : la classe de base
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
/// et ScrollBarArrowForeground.
/// Pas de Néon non plus (RA4.5.a) :
/// une lueur posée sur la zone de défilement flouterait le contenu
/// (RA8.1 : l'effet va sur une couche de fond, jamais sur le
/// contenu). Pas de Watermark (RA4.5) : il n'y a pas de texte à
/// saisir, un texte d'aide n'aurait aucun sens ici. Pas de fond
/// imposé : Background reste transparent par défaut (le fond vient
/// du conteneur ou de Background), sinon une enveloppe sur une
/// fenêtre sombre deviendrait un rectangle blanc.
///
/// Molette : deux chemins, un seul
/// arbitre (WheelScrollHelper). Le tunnel
/// (ScrollViewer_PreviewMouseWheel, handledEventsToo) arbitre
/// entre ce viewer et les zones défilables imbriquées : la
/// zone la plus proche qui peut défiler dans le sens voulu
/// (Shift = horizontal) défile, sinon ce viewer, sinon
/// l'ancêtre. La bulle (OnMouseWheel) remplace le natif de
/// ScrollViewer, qui pose Handled inconditionnellement : au
/// bout, ce viewer laisse l'événement libre et un ancêtre
/// ScrollViewer WPF plain défile (relais). Delta = 0 est
/// avalé sans défiler. Limite connue (préemption tunnel) :
/// le tunnel descend des ancêtres vers la source, donc
/// l'arbitrage de ce viewer roule AVANT les handlers
/// PreviewMouseWheel des descendants. Un consommateur de
/// molette non-défilant imbriqué (ex. : zoom sur Ctrl+molette
/// dans le contenu) ne peut pas préempter ce viewer par un
/// simple handler Preview sur lui-même : si ce viewer peut
/// défiler dans le sens, il consomme. Le consommateur doit
/// s'abonner en handledEventsToo sur un ancêtre du contenu
/// ou poser Handled depuis un handler de classe ; aucune
/// propriété d'opt-out n'est offerte pour l'instant
/// .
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
[TemplatePart(Name = "PART_RootBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_Corner", Type = typeof(Rectangle))]
[TemplatePart(Name = "PART_ScrollContentPresenter", Type = typeof(ScrollContentPresenter))]
[TemplatePart(Name = "PART_VerticalScrollBar", Type = typeof(ScrollBar))]
[TemplatePart(Name = "PART_HorizontalScrollBar", Type = typeof(ScrollBar))]
public class ScrollViewerCustom : Controls.ScrollViewer
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ScrollViewerCustomAutomationPeer(this);
    // Le template vit en XAML (Model/ScrollViewerCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ScrollViewerCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie ; ce
    // style est BasedOn le style ScrollViewer de WPF (voir le
    // XAML).
    static ScrollViewerCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ScrollViewerCustom),
            new FrameworkPropertyMetadata(typeof(ScrollViewerCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(ScrollViewerCustom));
    }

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
            new PropertyMetadata(DefaultScrollBarThumbBrush, null, FreezableHelper.CoercerPour(() => ScrollBarThumbBrushProperty)));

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
            new PropertyMetadata(DefaultScrollBarTrackBrush, null, FreezableHelper.CoercerPour(() => ScrollBarTrackBrushProperty)));

    /// <summary>
    /// Couleur de la pastille quand la souris la survole. Défaut :
    /// gris moyen #FFA8A8A8. null = ce même gris.
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarHoverBrush, null, FreezableHelper.CoercerPour(() => ScrollBarHoverBrushProperty)));

    /// <summary>
    /// Couleur de la pastille quand on l'attrape (pendant le drag).
    /// Défaut : gris foncé #FF808080. null = ce même gris.
    /// </summary>
    public static readonly DependencyProperty ScrollBarPressedBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarPressedBrush),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarPressedBrush, null, FreezableHelper.CoercerPour(() => ScrollBarPressedBrushProperty)));

    /// <summary>
    /// Largeur de la barre verticale (et hauteur de la barre
    /// horizontale), en px. Défaut : 12. Bornée à [0, 200] par
    /// coercition (une barre de 2 px reste permise, un usage
    /// légitime ; au-delà de 200 px, la barre mangerait le
    /// contenu) ; une valeur non finie (NaN, infinis) retombe
    /// sur 12.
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
    /// .
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

    /// <summary>
    /// Coins arrondis de la PISTE (la barre extérieure qui contient
    /// la scrollbar, pas la pastille). Défaut : 6, comme la pastille
    /// (voir DefaultScrollBarCornerRadius) : la barre forme une
    /// pilule, la pastille ne dépasse plus d'un rectangle aux coins
    /// vifs — c'est le correctif de P17 (la scrollbar du dropdown
    /// du ComboBox paraissait « mal arrondie »). 0 = piste
    /// rectangulaire (l'ancien look). Posée explicitement, elle
    /// gagne toujours ; non posée, elle suit CornerRadius du
    /// viewer quand celui-ci est posé.
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackCornerRadius),
            typeof(CornerRadius),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowHoverBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowForegroundProperty)));

    /// <summary>
    /// Coins arrondis du cadre du viewer.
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

    /// <summary>
    /// L'arbitrage molette maison est-il actif ? Vrai par défaut
    /// (comportement actuel, nouveau v59) : le tunnel
    /// (ScrollViewer_PreviewMouseWheel) arbitre entre ce viewer,
    /// les contrôles défilables imbriqués et l'ancêtre (la zone la
    /// plus proche défile, relais aux bouts, Shift+molette
    /// horizontal), et la bulle remplace le OnMouseWheel natif
    /// par le même pas en lignes sans consommer aux bouts. Faux :
    /// notre interception tunnel ne fait rien et le comportement
    /// natif de base s'applique tel quel — le OnMouseWheel de
    /// ScrollViewer défile en bulle, marque l'événement traité
    /// même aux bouts (pas de relais vers un ancêtre plain),
    /// ignore Shift (pas de défilement horizontal à la molette)
    /// et retrouve son cran haut sur Delta = 0 synthétique.
    /// L'opt-out vise notre arbitrage tunnel, pas le défilement
    /// natif : la molette continue de défiler ce viewer.
    /// </summary>
    public static readonly DependencyProperty WheelScrollEnabledProperty =
        DependencyProperty.Register(
            nameof(WheelScrollEnabled),
            typeof(bool),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(true));

    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Le détourage suit le rayon tout de suite (la Border
        // suit par binding) ; avant le template, UpdateClip ne
        // fait rien et OnApplyTemplate le rappellera.
        if (d is ScrollViewerCustom viewer) viewer.UpdateClip();
    }

    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        // Garde géométrique : chaque rayon non fini ou négatif
        // devient 0, pour que ni la Border ni le détourage ne
        // reçoivent un rayon illisible.
        CornerRadius r = (CornerRadius)baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
        => Compat.EstFini(rayon) ? Compat.Borner(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;

    /// <summary>
    /// Gardes des deux propriétés numériques, par coercition (v54,
    /// lot G) : la valeur effective est bornée, un Binding survit
    /// (avant, un callback réécrivait la propriété via SetValue,
    /// ce qui détruisait le Binding). Les autres propriétés de
    /// scrollbar n'ont pas de callback : leurs bindings les
    /// propagent tout seuls (voir ScrollViewerCustom.xaml).
    /// </summary>
    private static object CoerceScrollBarWidth(DependencyObject d, object baseValue)
    {
        // Largeur : bornée à [0, 200], non finie -> défaut
        // (garde géométrique ; plafond audit v59 équipe 3 C25 :
        // une largeur finie énorme — 1e9 — passait et donnait
        // une barre plus large que la fenêtre). Avant la v54,
        // toute largeur sous 4 px était RESETÉE au défaut (12) :
        // un minimum codé en dur qui empêchait une scrollbar
        // fine de 2 px, un usage légitime. La propriété reste
        // respectée dès 0.
        double v = (double)baseValue;
        return Compat.EstFini(v) ? Compat.Borner(v, 0.0, 200.0) : DefaultScrollBarWidth;
    }

    private static object CoerceScrollBarOpacity(DependencyObject d, object baseValue)
    {
        // Opacité : domaine 0..1 (hors de là, WPF la borne de toute
        // façon au rendu) ; NaN -> défaut.
        double v = (double)baseValue;
        return double.IsNaN(v) ? DefaultScrollBarOpacity : Compat.Borner(v, 0.0, 1.0);
    }

    #endregion

    #region Propriétés

    /// <summary>Couleur de la pastille (la partie qu'on attrape pour défiler).</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille (la partie qu'on attrape pour défiler).")]
    public Brush ScrollBarThumbBrush
    {
        get => (Brush)GetValue(ScrollBarThumbBrushProperty);
        set => SetValue(ScrollBarThumbBrushProperty, value);
    }

    /// <summary>Couleur de la piste (le fond de la barre, là où la pastille glisse).</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste (le fond de la barre, là où la pastille glisse).")]
    public Brush ScrollBarTrackBrush
    {
        get => (Brush)GetValue(ScrollBarTrackBrushProperty);
        set => SetValue(ScrollBarTrackBrushProperty, value);
    }

    /// <summary>Couleur de la pastille quand la souris la survole.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille quand la souris la survole.")]
    public Brush ScrollBarHoverBrush
    {
        get => (Brush)GetValue(ScrollBarHoverBrushProperty);
        set => SetValue(ScrollBarHoverBrushProperty, value);
    }

    /// <summary>Couleur de la pastille quand on l'attrape (pendant le drag).</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille quand on l'attrape (pendant le drag).")]
    public Brush ScrollBarPressedBrush
    {
        get => (Brush)GetValue(ScrollBarPressedBrushProperty);
        set => SetValue(ScrollBarPressedBrushProperty, value);
    }

    /// <summary>Largeur de la barre verticale (et hauteur de la barre horizontale), en px.</summary>
    [Category("Disposition")]
    [Description("Largeur de la barre verticale (et hauteur de la barre horizontale), en px.")]
    public double ScrollBarWidth
    {
        get => (double)GetValue(ScrollBarWidthProperty);
        set => SetValue(ScrollBarWidthProperty, value);
    }

    /// <summary>Coins arrondis de la pastille.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la pastille.")]
    public CornerRadius ScrollBarCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarCornerRadiusProperty);
        set => SetValue(ScrollBarCornerRadiusProperty, value);
    }

    /// <summary>Opacité de la barre (0 = invisible, 1 = opaque, défaut 1).</summary>
    [Category("Apparence")]
    [Description("Opacité de la barre (0 = invisible, 1 = opaque, défaut 1).")]
    public double ScrollBarOpacity
    {
        get => (double)GetValue(ScrollBarOpacityProperty);
        set => SetValue(ScrollBarOpacityProperty, value);
    }

    /// <summary>Affiche des flèches aux deux bouts de la barre (haut / bas, gauche / droite) pour défiler ligne par ligne, comme la scrollbar WPF classique.</summary>
    [Category("Comportement")]
    [Description("Affiche des flèches aux deux bouts de la barre (haut / bas, gauche / droite) pour défiler ligne par ligne, comme la scrollbar WPF classique.")]
    public bool ShowArrowButtons
    {
        get => (bool)GetValue(ShowArrowButtonsProperty);
        set => SetValue(ShowArrowButtonsProperty, value);
    }

    /// <summary>Coins arrondis de la PISTE (la barre extérieure qui contient la scrollbar, pas la pastille).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la PISTE (la barre extérieure qui contient la scrollbar, pas la pastille).")]
    public CornerRadius ScrollBarTrackCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarTrackCornerRadiusProperty);
        set => SetValue(ScrollBarTrackCornerRadiusProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar (quand ShowArrowButtons est vrai).</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar (quand ShowArrowButtons est vrai).")]
    public Brush? ScrollBarArrowBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowBackgroundProperty);
        set => SetValue(ScrollBarArrowBackgroundProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar quand la souris est dessus.")]
    public Brush? ScrollBarArrowHoverBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowHoverBackgroundProperty);
        set => SetValue(ScrollBarArrowHoverBackgroundProperty, value);
    }

    /// <summary>Couleur des triangles des flèches de la scrollbar (quand ShowArrowButtons est vrai).</summary>
    [Category("Apparence")]
    [Description("Couleur des triangles des flèches de la scrollbar (quand ShowArrowButtons est vrai).")]
    public Brush? ScrollBarArrowForeground
    {
        get => (Brush?)GetValue(ScrollBarArrowForegroundProperty);
        set => SetValue(ScrollBarArrowForegroundProperty, value);
    }

    /// <summary>Coins arrondis du cadre du viewer.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du cadre du viewer (nouveau v58, lot B1).")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>L'arbitrage molette maison est-il actif ? Vrai par défaut ; faux = comportement natif WPF exact (bulle seule, pas de relais aux bouts, Shift+molette ignoré).</summary>
    [Category("Comportement")]
    [Description("L'arbitrage molette maison est-il actif ? Vrai par défaut (nouveau v59) ; faux = comportement natif WPF exact (bulle seule, pas de relais aux bouts, Shift+molette ignoré).")]
    public bool WheelScrollEnabled
    {
        get => (bool)GetValue(WheelScrollEnabledProperty);
        set => SetValue(WheelScrollEnabledProperty, value);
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

    /// <summary>ScrollViewerCustom().</summary>
    public ScrollViewerCustom()
    {
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Survol relie au theme par defaut (v0.2.6, remarque
        // Samuel : HoverBackground sans couleur / pas relie au
        // theme sur la majorite des controles). ThemeBorder
        // (Accent pour les bordures), retombee historique sans
        // theme ; valeur posee (XAML/code/Binding, Transparent
        // ou null explicite compris) toujours gagnante.
        _ = new ThemeBrushFallback(this, ScrollBarHoverBrushProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFA8A8A8")));
        _ = new ThemeBrushFallback(this, ScrollBarArrowHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        // Pas de Background imposé ici : une enveloppe de défilement
        // ne doit pas peindre un rectangle blanc sur une fenêtre
        // sombre (RA5.2) — le fond vient du conteneur ou de
        // Background, posé par l'utilisateur. Template : plus rien à
        // poser ici — le style par défaut XAML
        // (ScrollViewerCustom.xaml, via DefaultStyleKey) porte le
        // template, les templates des barres et les parties du
        // Track.

        // Molette : handledEventsToo = true, même patron que
        // ListBoxCustom — un ancêtre peut déjà avoir avalé
        // l'événement en tunnel avant qu'il arrive ici. Voir
        // ScrollViewer_PreviewMouseWheel.
        AddHandler(UIElement.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(ScrollViewer_PreviewMouseWheel), true);
    }
    /// <summary>Transfert inter-thread des DP héritées (FUZZ-01 itération 7b).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        FreezableHelper.TransfertHeriteSurChangement(this, e);
    }


    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        // Réapplication de template : les offsets sont capturés
        // AVANT base.OnApplyTemplate (le nouveau
        // ScrollContentPresenter repart à 0 tant que le ScrollViewer
        // n'a pas réappliqué sa position) et restaurés après le
        // branchement des parties.
        double offsetVerticalAvant = VerticalOffset;
        double offsetHorizontalAvant = HorizontalOffset;

        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué : les anciennes barres sont jetées, mais on ne
        // garde pas de handler dessus).
        if (_barreVerticale != null) _barreVerticale.Loaded -= ScrollBar_Loaded;
        if (_barreHorizontale != null) _barreHorizontale.Loaded -= ScrollBar_Loaded;
        if (_rootBorder != null) _rootBorder.SizeChanged -= RootBorder_SizeChanged;

        // Parties du template XAML : contrat PART_ déclaré par les
        // [TemplatePart] de la classe. La grille racine
        // (PART_RootGrid) n'est pas récupérée : partie visuelle, les
        // liaisons suffisent (l'ancien code la cherchait sans
        // l'utiliser).
        _barreVerticale = GetTemplateChild("PART_VerticalScrollBar") as ScrollBar;
        _barreHorizontale = GetTemplateChild("PART_HorizontalScrollBar") as ScrollBar;

        // Cadre arrondi : le détourage suit la taille de la Border
        // racine (SizeChanged) et le rayon (OnCornerRadiusChanged).
        // Premier détourage tout de suite : ActualWidth/Height
        // peuvent déjà être connus si le template est réappliqué.
        _rootBorder = GetTemplateChild("PART_RootBorder") as Controls.Border;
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

        // Restauration C23 : immédiate, puis une seconde fois au
        // prochain tour Loaded si l'offset est retombé à 0 —
        // avant la première passe de layout du nouveau
        // template, ScrollableHeight vaut 0 et
        // ScrollToVerticalOffset est borné à 0 par le nouveau
        // présentateur ; la reprise Loaded (avant toute entrée
        // utilisateur réaliste) repose la vraie position. On
        // ne repose que si l'offset est encore 0 : un
        // défilement déjà effectif n'est jamais écrasé.
        if (offsetVerticalAvant > 0) ScrollToVerticalOffset(offsetVerticalAvant);
        if (offsetHorizontalAvant > 0) ScrollToHorizontalOffset(offsetHorizontalAvant);
        if ((offsetVerticalAvant > 0 && VerticalOffset == 0)
            || (offsetHorizontalAvant > 0 && HorizontalOffset == 0))
        {
            Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Loaded,
                new Action(() =>
                {
                    if (offsetVerticalAvant > 0 && VerticalOffset == 0)
                        ScrollToVerticalOffset(offsetVerticalAvant);
                    if (offsetHorizontalAvant > 0 && HorizontalOffset == 0)
                        ScrollToHorizontalOffset(offsetHorizontalAvant);
                }));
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
        // Détourage inset par BorderThickness : le clip épouse le
        // bord INTÉRIEUR du cadre — rectangle réduit de l'épaisseur
        // de chaque côté, rayons réduits d'autant par coin (max des
        // deux côtés du coin, borné à 0). Sans l'inset, le clip
        // suivait le bord extérieur : le contenu défilant pouvait
        // peindre sous la bordure semi-transparente aux coins et le
        // rayon de clip dépassait le rayon intérieur dessiné par la
        // Border.
        Thickness epaisseur = BorderThickness;
        double x = Math.Max(0, epaisseur.Left);
        double y = Math.Max(0, epaisseur.Top);
        double largeurInterieure = largeur - x - Math.Max(0, epaisseur.Right);
        double hauteurInterieure = hauteur - y - Math.Max(0, epaisseur.Bottom);
        if (largeurInterieure <= 0 || hauteurInterieure <= 0)
        {
            // Bordure plus épaisse que le cadre : rien à
            // montrer, clip vide (pas null, qui laisserait le
            // contenu dépasser).
            var vide = new PathGeometry();
            vide.Freeze();
            _rootBorder.Clip = vide;
            return;
        }
        var rayonsInterieurs = new CornerRadius(
            Math.Max(0, rayons.TopLeft - Math.Max(x, y)),
            Math.Max(0, rayons.TopRight - Math.Max(Math.Max(0, epaisseur.Right), y)),
            Math.Max(0, rayons.BottomRight - Math.Max(Math.Max(0, epaisseur.Right), Math.Max(0, epaisseur.Bottom))),
            Math.Max(0, rayons.BottomLeft - Math.Max(x, Math.Max(0, epaisseur.Bottom))));
        _rootBorder.Clip = ConstruireGeometrieArrondie(x, y, largeurInterieure, hauteurInterieure, rayonsInterieurs);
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
        double hg = Compat.EstFini(hautGauche) ? Math.Max(0, hautGauche) : 0;
        double hd = Compat.EstFini(hautDroite) ? Math.Max(0, hautDroite) : 0;
        double bd = Compat.EstFini(basDroite) ? Math.Max(0, basDroite) : 0;
        double bg = Compat.EstFini(basGauche) ? Math.Max(0, basGauche) : 0;
        double l = Compat.EstFini(largeur) ? Math.Max(0, largeur) : 0;
        double h = Compat.EstFini(hauteur) ? Math.Max(0, hauteur) : 0;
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

    // Rectangle arrondi (x,y,largeur,hauteur) aux rayons bornés
    // (x/y = inset BorderThickness, C17), parcouru dans le
    // sens horaire : bord haut, coin haut-droite, bord droit,
    // coin bas-droite, bord bas, coin bas-gauche, bord gauche,
    // coin haut-gauche. Un rayon à 0 devient un coin vif (une
    // ligne jusqu'au coin, pas d'arc). Géométrie gelée : elle
    // est reconstruite à chaque changement, jamais mutée.
    private static Geometry ConstruireGeometrieArrondie(double x, double y, double largeur, double hauteur, CornerRadius rayons)
    {
        var (hg, hd, bd, bg) = RayonsBornes(
            rayons.TopLeft, rayons.TopRight, rayons.BottomRight, rayons.BottomLeft,
            largeur, hauteur);
        double droite = x + largeur;
        double bas = y + hauteur;
        var figure = new PathFigure { StartPoint = new Point(x + hg, y), IsClosed = true };
        figure.Segments.Add(new LineSegment(new Point(droite - hd, y), true));
        if (hd > 0) figure.Segments.Add(new ArcSegment(new Point(droite, y + hd), new Size(hd, hd), 0, false, SweepDirection.Clockwise, true));
        else figure.Segments.Add(new LineSegment(new Point(droite, y), true));
        figure.Segments.Add(new LineSegment(new Point(droite, bas - bd), true));
        if (bd > 0) figure.Segments.Add(new ArcSegment(new Point(droite - bd, bas), new Size(bd, bd), 0, false, SweepDirection.Clockwise, true));
        else figure.Segments.Add(new LineSegment(new Point(droite, bas), true));
        figure.Segments.Add(new LineSegment(new Point(x + bg, bas), true));
        if (bg > 0) figure.Segments.Add(new ArcSegment(new Point(x, bas - bg), new Size(bg, bg), 0, false, SweepDirection.Clockwise, true));
        else figure.Segments.Add(new LineSegment(new Point(x, bas), true));
        figure.Segments.Add(new LineSegment(new Point(x, y + hg), true));
        if (hg > 0) figure.Segments.Add(new ArcSegment(new Point(x + hg, y), new Size(hg, hg), 0, false, SweepDirection.Clockwise, true));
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
    // - ComboBoxCustom fermé + focusé (nouveau v59, décision
    //   17) : sa molette change la sélection en bulle (parité
    //   ComboBox WPF) et la page ne défile pas — la branche
    //   ci-dessous défère à son handler bulle, comme pour
    //   NumericUpDownCustom. Non focusé : la page défile (le
    //   natif fait pareil). Liste ouverte : l'événement vit
    //   dans l'arbre du Popup, la frontière Popup ci-dessous
    //   casse la remontée avant ce viewer. Même déférence pour
    //   un ComboBox WPF natif focusé : son class handler bulle
    //   change la sélection et avale l'événement — sans la
    //   branche, ce tunnel défilerait la page en plus.
    // - NumericUpDownCustom : la molette change sa valeur quand
    //   IsMouseWheelEnabled est vrai (son OnMouseWheel en bulle
    //   marque l'événement traité) ; désactivée, la molette
    //   revient à ce viewer (v58, lot B1 : avant, le retour
    //   systématique laissait le défilement natif en bulle s'en
    //   charger — même résultat, pas unifié).
    // - RichTextBoxCustom et RichTextBox WPF plain : branche
    //   dédiée (VAL-64 D — remplace le « pas de branche
    //   spéciale » C6, réfuté : le ScrollViewer interne d'un
    //   RichTextBox est un DESCENDANT de la boîte, la remontée
    //   depuis la boîte ne le rencontre jamais et ce viewer
    //   défilait la page avant le handler de l'éditeur). Si le
    //   ScrollViewer de la boîte visible peut défiler dans le
    //   sens voulu, on défère (handler tunnel de l'éditeur à
    //   vrai, bulle native à faux) ; au bout, ce viewer défile
    //   ici et le Handled posé saute le handler de l'éditeur
    //   (abonné sans handledEventsToo : pas de relais en
    //   double). La branche ScrollViewer ci-dessous continue
    //   d'arbitrer les sources réellement sous un ScrollViewer
    //   (hit-test réel dans le texte, défilables de bloc).
    // - ScrollViewer (custom ou WPF, ex. PART_ContentHost d'un
    //   TextBox / RichTextBox, ou ScrollViewerCustom imbriqué) :
    //   test de direction — s'il peut défiler dans le sens voulu,
    //   on le laisse faire ; sinon (déjà au bout), c'est ce viewer
    //   qui défile.
    // Un champ de texte simple (une ligne) n'a rien de défilable :
    // on arrive jusqu'ici et la page défile — c'est le comportement
    // que la vitrine obtenait avec son handler contentScroll.
    //
    // Pas : 3 lignes par cran via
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
    // Shift + molette = défilement horizontal arbitré comme
    // le vertical (audit v59 équipe 3 C5 : le ScrollViewer
    // natif de WPF ne gère pas Shift+molette — son
    // OnMouseWheel ignore les modificateurs — l'ancien
    // commentaire « le natif s'en occupe » était faux, la
    // molette Shift ne défilait rien). Quand ce viewer est
    // déjà au bout dans le sens voulu, on ne touche à rien :
    // l'ancêtre peut défiler (ScrollInnerList ne consomme que
    // si le viewer peut défiler dans ce sens).
    private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Delta = 0 : avalé ici (Handled) pour que le OnMouseWheel
        // natif de ScrollViewer ne le voie jamais en bulle — le
        // natif fait MouseWheelUp quand Delta n'est pas < 0
        // (sources WPF, ScrollViewer.OnMouseWheel), donc un
        // Delta 0 défilait d'un cran vers le haut (VAL-34/VIE-06,
        // round 2). Un Delta 0 ne doit rien défiler, nulle part —
        // y compris WheelScrollEnabled = false (re-vérification
        // adverse 2026-12-06 : l'opt-out éteint l'arbitrage, il ne
        // ressuscite pas le défaut natif sur événement
        // synthétique ; VAL-64 corrigé en conséquence).
        if (e.Delta == 0) { e.Handled = true; return; }
        // WheelScrollEnabled = false : notre interception tunnel ne
        // fait rien. Le comportement natif de base s'applique en
        // bulle (OnMouseWheel ci-dessous délègue alors à base).
        if (!WheelScrollEnabled) return;
        // Shift n'est plus un laissez-passer (C5) : l'arbitrage
        // ci-dessous et ScrollInnerList lisent Shift via
        // PeutDefilerSens / la branche horizontale du helper.

        // Propriétaire unique : un Handled déjà posé dans ce tunnel
        // veut dire qu'un handler plus profond a déjà défilé pour
        // CET événement (la liste via WheelScrollHelper, l'éditeur
        // RichTextBox, le viewer ancêtre en relais). Redéfiler ici
        // doublait le pas — avec l'ancien pas en Delta brut, la
        // liste partait directement à la fin. L'abonnement reste en
        // handledEventsToo = true (le handler tourne et constate le
        // Handled), mais il ne redéfile plus jamais par-dessus un
        // défilement déjà fait.
        if (e.Handled) return;

        DependencyObject? source = e.OriginalSource as DependencyObject;
        // C7 : ce viewer ne défile que si la remontée le
        // rencontre. Une source hors de son arbre (popup d'un
        // autre arbre, élément détaché, événement relevé avec
        // une Source étrangère) ne doit pas faire défiler la
        // page derrière. Plafond de remontée (C25) : 10 000
        // pas bornent le coût sur un arbre hostile profond.
        bool vuCeViewer = false;
        int pasRemontee = 0;
        while (source != null && ++pasRemontee <= 10_000)
        {
            // Frontière Popup (VIE-15, round 5) : la remontée
            // visuelle depuis un contenu de popup s'arrête à
            // PopupRoot (parent visuel null) ; on casse
            // explicitement sur Popup/PopupRoot pour ne jamais
            // relayer la molette d'une popup au bout vers la
            // page derrière (parité native : le ScrollViewer
            // natif consomme dans la popup).
            if (source is System.Windows.Controls.Primitives.Popup
                || source.GetType().Name == "PopupRoot")
                break;
            if (source is NumericUpDownCustom numeric)
            {
                // Molette activée : elle change la valeur (bulle),
                // la page ne défile pas. Désactivée : on continue
                // vers ce viewer, qui défile comme ailleurs.
                if (numeric.IsMouseWheelEnabled) return;
            }
            if (source is ComboBoxCustom combo)
            {
                // Fermé + focusé : la molette change la sélection (bulle,
                // parité native) et avale l'événement, bornes incluses — ce
                // viewer ne défile pas. Non focusé ou désactivé : on
                // continue vers ce viewer (la page défile, comme le natif).
                // Ouvert : la frontière Popup a déjà cassé la remontée.
                // WheelScrollEnabled ne change rien ici : le changement de
                // sélection est le comportement bulle natif, pas un
                // arbitrage tunnel.
                if (combo.IsEnabled && combo.IsKeyboardFocusWithin) return;
            }
            if (source is Controls.ComboBox comboNatif)
            {
                // ComboBox WPF natif focusé : son class handler
                // bulle change la sélection et avale l'événement
                // (sources dotnet/wpf) — même déférence que
                // ComboBoxCustom, sinon ce tunnel défilerait la
                // page en plus de la sélection.
                if (comboNatif.IsKeyboardFocusWithin) return;
            }
            // Suggestions SearchBox/AutoComplete (rapport
            // v0.1.84 : page SearchBox impossible à défiler,
            // AutoComplete liste fermée bloquée malgré
            // WheelScrollEnabled) : liste fermée + molette
            // activée, on continue la remontée — ce viewer
            // défile, comme sur le reste de la page. Liste
            // ouverte (molette sur le champ, pas sur la liste
            // en Popup) ou molette désactivée : avaler, le
            // natif/opt-out consomme et la page ne défile pas
            // à la place.
            if (source is SearchBoxCustom recherche
                && (recherche.IsDropDownOpen || !recherche.WheelScrollEnabled))
            {
                e.Handled = true;
                return;
            }
            if (source is AutoCompleteBoxCustom autoComplete
                && (autoComplete.IsDropDownOpen || !autoComplete.WheelScrollEnabled))
            {
                e.Handled = true;
                return;
            }
            if (source is ListBoxCustom liste)
            {
                // La liste défile elle-même (son handler, via
                // WheelScrollHelper) SEULEMENT si elle peut
                // défiler dans le sens voulu (Shift compris :
                // PeutDefilerSens arbitre sur le bon axe, C5).
                // Sinon — liste de navigation dimensionnée au
                // contenu, ou déjà au bout — on continue vers ce
                // viewer : avant, le retour systématique tuait
                // le défilement de la navigation (il fallait
                // tirer la barre).
                ScrollViewer? interieur = WheelScrollHelper.FindInnerScrollViewer(liste);
                if (interieur != null && WheelScrollHelper.PeutDefilerSens(interieur, e)) return;
                // Liste fausse au bout : avaler seulement si son
                // viewer interne est PLAIN natif (VAL-64 B —
                // l'avalement « faux-natif » ne vaut que pour la
                // consommation bulle native inconditionnelle
                // d'un ScrollViewer plain ; un PART_Scroll
                // ScrollViewerCustom faux au bout relaie à la
                // page, doctrine décision 18, comme un viewer
                // vrai). VAL-65 A reste tenu par l'avale de
                // SourceDansDefilableInterne au niveau liste
                // (Common.cs inchangé) : la page défère d'abord
                // à la liste qui peut défiler, puis la liste
                // avale pour son viewer interne faux au bout.
                if (!liste.WheelScrollEnabled && interieur != null
                    && interieur is not ScrollViewerCustom
                    && WheelScrollHelper.PeutConsommerSens(interieur, e))
                {
                    e.Handled = true;
                    return;
                }
            }
            if (source is RichTextBoxCustom rtbCustom)
            {
                // VAL-64 D : le ScrollViewer interne de la boîte
                // visible est un descendant de la boîte — la
                // remontée ne le rencontre pas quand la source
                // est la boîte elle-même (levée synthétique sur
                // la boîte, bord de la boîte). Sans cette
                // déférence, ce viewer défilait la page et posait
                // Handled avant le handler tunnel de l'éditeur
                // (abonné sans handledEventsToo, sauté). Au bout,
                // PeutDefilerSensInterne répond faux et la
                // remontée continue : ce viewer relaie.
                if (rtbCustom.PeutDefilerSensInterne(e)) return;
            }
            if (source is Controls.RichTextBox rtbNatif)
            {
                // Même mécanisme pour un RichTextBox WPF plain
                // consommateur (et pour les boîtes internes de
                // RichTextBoxCustom, rencontrées avant lui dans
                // la remontée) : déférer si son ScrollViewer
                // interne peut défiler dans le sens voulu — le
                // handler de l'éditeur (vrai) ou la bulle native
                // (faux / plain) défile, pas la page. Au bout :
                // pas de déférence, ce viewer relaie.
                ScrollViewer? interieurRtb = WheelScrollHelper.FindInnerScrollViewer(rtbNatif);
                if (interieurRtb != null && WheelScrollHelper.PeutDefilerSens(interieurRtb, e)) return;
            }
            if (source is ScrollViewer scroll)
            {
                // Ce viewer lui-même : c'est lui qui doit défiler.
                if (scroll == this) { vuCeViewer = true; break; }
                // Imbriqué : s'il peut défiler dans le sens voulu
                // (Shift compris), on le laisse faire (son
                // handler / le natif).
                if (WheelScrollHelper.PeutDefilerSens(scroll, e)) return;
                // Hôte de texte interne mono-ligne sans étendue
                // dans l'axe (PART_ContentHost d'un champ :
                // PasswordBox/Reveal, SearchBox, AutoComplete,
                // champ de valeur du NumericUpDown...) : la
                // remontée le rencontre AVANT le contrôle.
                // L'avaler ici comme un viewer plain au bout
                // marquait l'événement traité en tunnel avant le
                // relais du champ / le pas du NumericUpDown /
                // la sélection du ComboBox focusé — molette
                // bloquée sur les champs, incrément seulement
                // sur les boutons +/- (rapport v0.1.84). On
                // continue la remontée : les branches contrôle
                // ci-dessus arbitrent, sinon ce viewer défile.
                // Texte multiligne avec étendue : arbitrage
                // ordinaire ci-dessous (avaler au bout, VAL-65).
                if (WheelScrollHelper.HoteTexteSansExtentSens(scroll, e))
                {
                    // remonter vers le contrôle puis ce viewer
                }
                else
                // Plain natif au bout : son OnMouseWheel natif
                // consomme en bulle sans condition d'étendue —
                // avaler au lieu de défiler ce viewer (le natif
                // n'aurait jamais laissé la page défiler). Un
                // ScrollViewerCustom au bout relaie à la page,
                // vrai ou faux (VAL-64 A, décision 18 : faux
                // éteint le tunnel du viewer imbriqué, le relais
                // aux bouts reste l'arbitrage de la page ; le
                // natif de bulle du viewer faux ne voit pas
                // l'événement, ce viewer pose Handled en
                // défilant). VAL-65 A n'est pas touché : au
                // niveau liste, SourceDansDefilableInterne avale
                // toujours pour un viewer interne faux au bout
                // (même arbitrage hôte-texte des deux côtés).
                if (scroll is not ScrollViewerCustom
                    && WheelScrollHelper.PeutConsommerSens(scroll, e))
                {
                    e.Handled = true;
                    return;
                }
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

        // C7 : la remontée n'a jamais rencontré ce viewer
        // (source hors arbre, popup étrangère, plafond de
        // remontée atteint) : on ne défile pas la page
        // derrière, l'événement suit son chemin.
        if (!vuCeViewer) return;

        // Ce viewer défile : lignes par cran via LineUp/LineDown
        // (WheelScrollHelper, gardes v57 W1/W2 ; pas réel de
        // l'IScrollInfo, page si WheelScrollLines = -1,
        // horizontal si Shift — audit v59 équipe 3).
        WheelScrollHelper.ScrollInnerList(this, e);
    }

    /// <summary>
    /// Bulle molette : remplace le
    /// OnMouseWheel natif de ScrollViewer, qui pose
    /// e.Handled = true inconditionnellement (sources WPF) —
    /// au bout, ce viewer avalait la molette et un ancêtre
    /// ScrollViewer WPF plain ne défilait jamais. Ici,
    /// ScrollInnerList ne consomme que si ce viewer peut
    /// défiler dans le sens voulu (Shift = horizontal) : au
    /// bout, l'événement reste libre et l'ancêtre plain
    /// défile (relais). Delta = 0 : avalé sans défiler (le
    /// natif ferait MouseWheelUp). Un Handled déjà posé (le
    /// tunnel a déjà défilé, ou un viewer interne a consommé)
    /// est respecté : pas de double défilement. Ne pas appeler
    /// base.OnMouseWheel : c'est lui le comportement remplacé.
    /// </summary>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        // Delta = 0 avalé avant tout, même WheelScrollEnabled =
        // false (doctrine VAL-34, re-vérification adverse
        // 2026-12-06) : le natif ferait MouseWheelUp. Couvre
        // aussi un MouseWheel levé en bulle seule (sans tunnel).
        if (e.Delta == 0) { e.Handled = true; return; }
        // WheelScrollEnabled = false : repli sur le OnMouseWheel
        // natif de ScrollViewer, tel quel — défilement en bulle,
        // Handled posé même aux bouts (pas de relais), Shift ignoré.
        // Un Handled déjà posé reste respecté (un viewer interne a
        // déjà défilé pour cet événement).
        if (!WheelScrollEnabled)
        {
            if (!e.Handled) base.OnMouseWheel(e);
            return;
        }
        if (e.Handled) return;
        // Frontière Popup (VIE-15, round 5) : la bulle depuis
        // un contenu de popup traverse le Popup (route
        // logique) et atteignait ce viewer, qui défilait la
        // page derrière quand la liste de la popup était au
        // bout. Le natif consomme dans la popup. On ne défile
        // que si la remontée visuelle depuis la source atteint
        // ce viewer avant toute frontière Popup/PopupRoot.
        if (!RemonteeAtteintCeViewer(e.OriginalSource as DependencyObject)) return;
        WheelScrollHelper.ScrollInnerList(this, e);
    }

    // Remontée bornée depuis la source : vrai si ce viewer
    // est rencontré avant une frontière Popup/PopupRoot.
    // Même remontée protégée que le tunnel (non-Visual par
    // l'arbre logique).
    private bool RemonteeAtteintCeViewer(DependencyObject? source)
    {
        int pas = 0;
        while (source != null && ++pas <= 10_000)
        {
            if (source == this) return true;
            if (source is System.Windows.Controls.Primitives.Popup
                || source.GetType().Name == "PopupRoot")
                return false;
            source = source is Visual || source is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }
        return false;
    }

    #endregion


    #region Track des scrollbars (pastille + zones de page)

    /// <summary>
    /// Filet : branche les trois parties du Track
    /// d'une barre dont le template n'en a pas — la pastille
    /// (Thumb), la zone de page avant (clic = une page en
    /// arrière) et la zone de page après (clic = une page en
    /// avant). Avec le template XAML de la librairie, le Track
    /// porte déjà ses parties (posées déclarativement) et cette
    /// méthode ne fait rien. Elle couvre le template
    /// consommateur qui remplace celui du ScrollViewerCustom
    /// avec un PART_Track sans pastille : avant la conversion,
    /// le code branchait les parties de toute barre chargée, on
    /// ne casse pas cette liberté en silence. Les parties posées
    /// ici utilisent les mêmes ressources XAML que le template
    /// (ScrollBarThumbTemplate / ScrollBarPageButtonStyle,
    /// retrouvées par TryFindResource dans le dictionnaire
    /// générique) ; ressource introuvable : le Thumb garde son
    /// template de thème. Si le Track n'existe pas encore
    /// (template de la barre pas appliqué), on réessaie au
    /// prochain tour de message.
    /// </summary>
    // Résolution des ressources de barre (correctif 2026-12-04,
    // TPL-16) : TryFindResource depuis le contrôle seul peut
    // échouer pour une clé de dictionnaire de thème (constaté au
    // harnais : pastille du filet sans template). On cherche
    // d'abord depuis la barre elle-même — élément du template,
    // sa recherche traverse les ressources du template (copies
    // locales) puis le thème — ensuite depuis le contrôle, puis
    // les ressources du template directement.
    private object? ResoudreRessourceBarre(ScrollBar barre, string cle)
    {
        // Garde : une ressource différée consommatrice qui lève à sa
        // réalisation ne doit pas remonter pendant OnApplyTemplate —
        // null = le Thumb garde son template de thème. Marche
        // Contains sans trace d'abord : les TryFindResource
        // traçaient « Resource not found » avant les sondes Contains
        // du template/style ci-dessous (clé string de thème
        // invisible à TryFindResource, voir cause racine plus bas).
        // Même priorité arbre/application ; le TryFindResource final
        // (avant le retour) ne sert que les portées exotiques.
        object? trouvee = RessourceTraceHelper.ChercherSansTrace(barre, cle)
            ?? RessourceTraceHelper.ChercherSansTrace(this, cle);
        if (trouvee == null && Template?.Resources is ResourceDictionary ressources
            && ressources.Contains(cle))
        {
            trouvee = ressources[cle];
        }
        // Cause racine prouvée : SystemResources ne sert que les
        // clés Type/ResourceKey — une clé string d'un dictionnaire
        // de thème (Generic.xaml) est INVISIBLE à TryFindResource
        // (source WPF SystemResources.FindResourceInternal). Avec un
        // template consommateur (sans les copies locales du template
        // de thème), la recherche ci-dessus échoue donc partout et
        // la pastille du filet restait sans template. Le style de
        // thème se résout par clé Type ; ses ressources et celles de
        // son template portent les clés string du dictionnaire.
        if (trouvee == null)
        {
            Style? style;
            try
            {
                style = TryFindResource(typeof(ScrollViewerCustom)) as Style;
            }
            catch
            {
                return null;
            }
            while (style != null && trouvee == null)
            {
                if (style.Resources.Contains(cle))
                {
                    trouvee = style.Resources[cle];
                    break;
                }
                foreach (SetterBase sb in style.Setters)
                {
                    if (sb is Setter setter
                        && setter.Property == Control.TemplateProperty
                        && setter.Value is ControlTemplate tpl
                        && tpl.Resources.Contains(cle))
                    {
                        trouvee = tpl.Resources[cle];
                        break;
                    }
                }
                style = style.BasedOn;
            }
        }
        // Portées exotiques restantes : TryFindResource en dernier
        // recours — ne trace qu'en vrai échec (le Thumb garde alors
        // son template de thème, comme avant).
        if (trouvee == null)
        {
            try { trouvee = barre.TryFindResource(cle) ?? TryFindResource(cle); }
            catch { return null; }
        }
        return trouvee;
    }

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
        bool verticale = barre.Orientation == Controls.Orientation.Vertical;

        // Filet partiel : chaque partie manquante est configurée
        // indépendamment. Avant, un Track avec boutons de page mais
        // sans Thumb recevait les trois parties (les boutons
        // consommateur étaient écrasés), et un Track avec Thumb mais
        // sans boutons ne recevait rien (retour immédiat). Les
        // parties présentes ne sont jamais touchées.
        if (track.Thumb == null)
        {
            // La pastille : un Thumb avec le template XAML
            // partagé (les couleurs viennent des bindings
            // AncestorType, donc il se met à jour tout seul
            // quand les propriétés changent).
            track.Thumb = new Thumb
            {
                Focusable = false,
                Template = ResoudreRessourceBarre(barre, "ScrollBarThumbTemplate") as ControlTemplate
            };
        }

        // Pastille minimale saisissable 20 px (TPL-16,
        // restaurée round 5) : posée seulement si le
        // consommateur n'a rien posé (source Default) — un
        // MinHeight/MinWidth de style ou local est respecté.
        DependencyProperty proprieteMin = verticale
            ? FrameworkElement.MinHeightProperty
            : FrameworkElement.MinWidthProperty;
        if (track.Thumb != null
            && DependencyPropertyHelper.GetValueSource(track.Thumb, proprieteMin).BaseValueSource
                == BaseValueSource.Default)
        {
            track.Thumb.SetValue(proprieteMin, 20.0);
        }

        // Zones de page manquantes : des RepeatButtons
        // transparents (style XAML partagé), commande = une
        // page dans la direction.
        Style? styleRepeat = null;
        if (track.DecreaseRepeatButton == null)
        {
            styleRepeat ??= ResoudreRessourceBarre(barre, "ScrollBarPageButtonStyle") as Style;
            track.DecreaseRepeatButton = new RepeatButton
            {
                Style = styleRepeat,
                Focusable = false,
                Command = verticale ? ScrollBar.PageUpCommand : ScrollBar.PageLeftCommand
            };
        }
        if (track.IncreaseRepeatButton == null)
        {
            styleRepeat ??= ResoudreRessourceBarre(barre, "ScrollBarPageButtonStyle") as Style;
            track.IncreaseRepeatButton = new RepeatButton
            {
                Style = styleRepeat,
                Focusable = false,
                Command = verticale ? ScrollBar.PageDownCommand : ScrollBar.PageRightCommand
            };
        }
    }

    #endregion


}

/// <summary>
/// Taille du glyphe des flèches de scrollbar (audit v59
/// équipe 3 C14) : la moitié de ScrollBarWidth, bornée à
/// [0, 100]. Avant, le Path des flèches faisait 8x8 fixe :
/// sur une barre de 24 px le triangle restait minuscule, sur
/// une barre de 6 px il débordait. Entrée illisible (pas un
/// double fini) : 4 (la moitié d'une barre de 8, repli
/// neutre). Public top-level pour être instanciable depuis
/// le template XAML, comme ScrollBarCornerRadiusConverter.
/// </summary>
public sealed class ScrollBarGlyphSizeConverter : IValueConverter
{
    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is double largeur && Compat.EstFini(largeur)
            ? Compat.Borner(largeur * 0.5, 0.0, 100.0)
            : 4.0;
    }

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Départage ScrollBarCornerRadius / ScrollBarTrackCornerRadius
/// et CornerRadius : « posée » = source de
/// valeur autre que le défaut de la DP
/// (DependencyPropertyHelper.GetValueSource) — le
/// convertisseur reçoit le viewer en troisième valeur pour
/// lire ces sources, ce qu'une valeur seule ne dit pas.
/// Entrées illisibles (template pas encore résolu) : la
/// valeur spécifique telle quelle.
/// </summary>
// (v59, lot 5C : rendu public top-level pour être instanciable
// depuis le template XAML — il était une classe privée imbriquée
// quand le template était construit en code. API additive :
// aucun membre existant n'est modifié. La propriété IsTrack
// remplace le ConverterParameter booléen du code : en XAML,
// ConverterParameter="True" donnerait une chaîne, pas un bool.)
public sealed class ScrollBarCornerRadiusConverter : IMultiValueConverter
{
    /// <summary>
    /// Vrai = rayon de la piste (ScrollBarTrackCornerRadius),
    /// faux = rayon de la pastille (ScrollBarCornerRadius).
    /// Posée par l'instance XAML ; un ConverterParameter booléen
    /// vrai (ancien code) est aussi honoré.
    /// </summary>
    public bool IsTrack { get; set; }

    /// <summary>Ancien nom français de IsTrack (obsolète).</summary>
    [Obsolete("Use IsTrack instead.")]
    public bool Piste
    {
        get => IsTrack;
        set => IsTrack = value;
    }

    /// <summary>Convert(object[], Type, object, CultureInfo).</summary>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 3 || values[0] is not CornerRadius specifique
            || values[1] is not CornerRadius cadre
            || values[2] is not ScrollViewerCustom viewer)
            return values.Length > 0 ? values[0] : new CornerRadius(0);
        DependencyProperty dpSpecifique = parameter is true || IsTrack
            ? ScrollViewerCustom.ScrollBarTrackCornerRadiusProperty
            : ScrollViewerCustom.ScrollBarCornerRadiusProperty;
        bool specifiquePosee = DependencyPropertyHelper.GetValueSource(viewer, dpSpecifique)
            .BaseValueSource != BaseValueSource.Default;
        bool cadrePose = DependencyPropertyHelper.GetValueSource(viewer, ScrollViewerCustom.CornerRadiusProperty)
            .BaseValueSource != BaseValueSource.Default;
        var (hg, hd, bd, bg) = ScrollViewerCustom.RayonBarreEffectif(
            specifiquePosee,
            (specifique.TopLeft, specifique.TopRight, specifique.BottomRight, specifique.BottomLeft),
            cadrePose,
            (cadre.TopLeft, cadre.TopRight, cadre.BottomRight, cadre.BottomLeft));
        return new CornerRadius(hg, hd, bd, bg);
    }

    /// <summary>ConvertBack(object, Type[], object, CultureInfo).</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="ScrollViewerCustom"/> :
/// même contrat que le peer de base (motif Scroll), nom et
/// texte d'aide gardés — un peer ne doit jamais lever sur
/// un objet consommateur hostile (TPL-05) : le GetNameCore
/// de base passe par GetPlainText (Content.ToString() sans
/// garde d'un ContentControl) et LabeledBy (GetName du peer
/// étiquette), le GetHelpTextCore de base par le ToolTip
/// FrameworkElement et son GetPlainText. Repli gardé : les
/// valeurs posées par AutomationProperties, lues
/// directement.
/// </summary>
public class ScrollViewerCustomAutomationPeer : ScrollViewerAutomationPeer, IScrollProvider
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public ScrollViewerCustomAutomationPeer(ScrollViewerCustom owner) : base(owner) { }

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

    private ScrollViewerCustom Controle => (ScrollViewerCustom)Owner;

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
        // Pastille Badge strictement Raw-only (UIA-12, run
        // 97c6278) : la marche de base la promeut en enfant
        // direct (les Grid/Border du template n'ont aucun
        // peer) — écartée des enfants, ItemStatus la porte.
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch { return UiaHelper.CollecterPeersVisuels(Owner); }
    }

    // Motif Scroll ré-implémenté :
    // ScrollViewerAutomationPeer.SetScrollPercent de base
    // laisse passer NaN — ses bornes sont
    // « scrollHorizontally && (p < 0) || (p > 100) » : NaN
    // rend les deux comparaisons fausses, puis
    // ScrollToHorizontalOffset(NaN) lève
    // ArgumentOutOfRangeException("offset") depuis
    // ValidateInputOffset au lieu du contrat du motif
    // (« horizontalPercent », 0-100). Le chemin ScrollBar
    // (RangeValue.SetValue → SetScrollPercent calculé par
    // ScrollBarAutomationPeer) produit NaN quand
    // Extent == Viewport. Ré-implémenter l'interface dans
    // ce peer (et pas seulement envelopper GetPattern)
    // couvre ce cast direct du peer ScrollBar de base
    // (svAP as IScrollProvider). Logique miroir des sources
    // WPF, validation des pourcentages en plus.
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Scroll ? this : base.GetPattern(patternInterface);

    // ScrollInfo est interne à WPF : Extent vaut 0 sans
    // ScrollContentPresenter, Extent > Viewport suffit
    // (miroir du AutomationIsScrollable de base).
    private bool DefilableHorizontal => Controle.ExtentWidth > Controle.ViewportWidth;

    private bool DefilableVertical => Controle.ExtentHeight > Controle.ViewportHeight;

    /// <inheritdoc/>
    void IScrollProvider.Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount)
    {
        if (!IsEnabled()) throw new ElementNotEnabledException();

        bool scrollHorizontally = horizontalAmount != ScrollAmount.NoAmount;
        bool scrollVertically = verticalAmount != ScrollAmount.NoAmount;

        if (scrollHorizontally && !DefilableHorizontal || scrollVertically && !DefilableVertical)
            throw new InvalidOperationException("Scroll operation cannot be performed.");

        switch (horizontalAmount)
        {
            case ScrollAmount.LargeDecrement: Controle.PageLeft(); break;
            case ScrollAmount.SmallDecrement: Controle.LineLeft(); break;
            case ScrollAmount.SmallIncrement: Controle.LineRight(); break;
            case ScrollAmount.LargeIncrement: Controle.PageRight(); break;
            case ScrollAmount.NoAmount: break;
            default: throw new InvalidOperationException("Scroll operation cannot be performed.");
        }

        switch (verticalAmount)
        {
            case ScrollAmount.LargeDecrement: Controle.PageUp(); break;
            case ScrollAmount.SmallDecrement: Controle.LineUp(); break;
            case ScrollAmount.SmallIncrement: Controle.LineDown(); break;
            case ScrollAmount.LargeIncrement: Controle.PageDown(); break;
            case ScrollAmount.NoAmount: break;
            default: throw new InvalidOperationException("Scroll operation cannot be performed.");
        }
    }

    /// <inheritdoc/>
    void IScrollProvider.SetScrollPercent(double horizontalPercent, double verticalPercent)
    {
        if (!IsEnabled()) throw new ElementNotEnabledException();

        // Ordre natif (ScrollViewerAutomationPeer) : les
        // pourcentages sont validés AVANT le test défilable —
        // NaN/150 lèvent ArgumentOutOfRange (ParamName du
        // motif) même sur un axe non défilable ; l'ancien
        // ordre levait InvalidOperation pour NaN (NaN !=
        // NoScroll rendait l'axe « à défiler »).
        FournisseurScrollGarde.ValiderPourcentage(horizontalPercent, nameof(horizontalPercent));
        FournisseurScrollGarde.ValiderPourcentage(verticalPercent, nameof(verticalPercent));

        bool scrollHorizontally = horizontalPercent != ScrollPatternIdentifiers.NoScroll;
        bool scrollVertically = verticalPercent != ScrollPatternIdentifiers.NoScroll;

        if (scrollHorizontally && !DefilableHorizontal || scrollVertically && !DefilableVertical)
            throw new InvalidOperationException("Scroll operation cannot be performed.");

        if (scrollHorizontally)
            Controle.ScrollToHorizontalOffset((Controle.ExtentWidth - Controle.ViewportWidth) * horizontalPercent * 0.01);
        if (scrollVertically)
            Controle.ScrollToVerticalOffset((Controle.ExtentHeight - Controle.ViewportHeight) * verticalPercent * 0.01);
    }

    /// <inheritdoc/>
    double IScrollProvider.HorizontalScrollPercent => DefilableHorizontal
        ? Controle.HorizontalOffset * 100.0 / (Controle.ExtentWidth - Controle.ViewportWidth)
        : ScrollPatternIdentifiers.NoScroll;

    /// <inheritdoc/>
    double IScrollProvider.VerticalScrollPercent => DefilableVertical
        ? Controle.VerticalOffset * 100.0 / (Controle.ExtentHeight - Controle.ViewportHeight)
        : ScrollPatternIdentifiers.NoScroll;

    /// <inheritdoc/>
    double IScrollProvider.HorizontalViewSize =>
        Controle.ExtentWidth == 0.0
            ? 100.0
            : Math.Min(100.0, Controle.ViewportWidth * 100.0 / Controle.ExtentWidth);

    /// <inheritdoc/>
    double IScrollProvider.VerticalViewSize =>
        Controle.ExtentHeight == 0.0
            ? 100.0
            : Math.Min(100.0, Controle.ViewportHeight * 100.0 / Controle.ExtentHeight);

    /// <inheritdoc/>
    bool IScrollProvider.HorizontallyScrollable => DefilableHorizontal;

    /// <inheritdoc/>
    bool IScrollProvider.VerticallyScrollable => DefilableVertical;
}
