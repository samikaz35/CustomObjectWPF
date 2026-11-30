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
/// hérité (contenu, molette, clavier, ScrollTo*, CanContentScroll) :
/// rien de tout ça n'est redéfini. VerticalScrollBarVisibility et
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
/// NOTE — pas de CornerRadius sur le contrôle lui-même (RA4.5.a) :
/// ce contrôle est une enveloppe de défilement, pas un cadre — le
/// cadre arrondi appartient au conteneur autour (ex. : une
/// CardCustom ou une Border), sinon il faudrait découper le contenu
/// avec une géométrie de détourage. La pastille de la scrollbar,
/// elle, a son ScrollBarCornerRadius. Pas de Néon non plus (RA4.5.a) :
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
[System.Drawing.ToolboxBitmap(typeof(ScrollViewerCustom))]
public class ScrollViewerCustom : Controls.ScrollViewer
{
    #region Valeurs par défaut partagées (un seul design, RA5.8)

    /// <summary>
    /// Pastille par défaut : gris moyen clair, lisible sur la piste
    /// claire comme sur un fond sombre (RA5.2).
    /// </summary>
    public static readonly Brush DefaultScrollBarThumbBrush = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFC8C8C8"));

    /// <summary>
    /// Piste par défaut : gris très clair.
    /// </summary>
    public static readonly Brush DefaultScrollBarTrackBrush = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFF0F0F0"));

    /// <summary>
    /// Pastille au survol par défaut : gris moyen.
    /// </summary>
    public static readonly Brush DefaultScrollBarHoverBrush = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFA8A8A8"));

    /// <summary>
    /// Pastille appuyée (pendant le drag) par défaut : gris foncé.
    /// </summary>
    public static readonly Brush DefaultScrollBarPressedBrush = new SolidColorBrush(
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
            new PropertyMetadata(DefaultScrollBarWidth, OnScrollBarNumericChanged));

    /// <summary>
    /// Coins arrondis de la pastille. Défaut : 6 (bouts bien ronds
    /// avec une barre de 12 px). 0 = pastille rectangulaire.
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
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
            new PropertyMetadata(DefaultScrollBarOpacity, OnScrollBarNumericChanged));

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
    /// Texte de la pastille badge (ex. : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ScrollViewerCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>
    /// Validation des deux propriétés numériques (même principe que
    /// Value bornée dans RatingCustom) : une largeur NaN / négative /
    /// trop fine est ramenée au défaut, une opacité NaN ou hors de
    /// 0..1 est bornée. Le SetValue relance ce callback une fois,
    /// avec la valeur corrigée. Les autres propriétés de scrollbar
    /// n'ont pas de callback : leurs bindings les propagent tout
    /// seuls (voir BuildScrollBarTemplate), rien à reconstruire.
    /// </summary>
    private static void OnScrollBarNumericChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ScrollViewerCustom scroll) return;

        if (e.Property == ScrollBarWidthProperty)
        {
            double largeur = scroll.ScrollBarWidth;
            if (double.IsNaN(largeur) || largeur < 4.0)
            {
                scroll.SetValue(ScrollBarWidthProperty, DefaultScrollBarWidth);
            }
        }
        else if (e.Property == ScrollBarOpacityProperty)
        {
            double opacite = scroll.ScrollBarOpacity;
            if (double.IsNaN(opacite) || opacite < 0.0 || opacite > 1.0)
            {
                scroll.SetValue(ScrollBarOpacityProperty,
                    Math.Clamp(double.IsNaN(opacite) ? DefaultScrollBarOpacity : opacite, 0.0, 1.0));
            }
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ScrollViewerCustom scroll) scroll.RefreshBadge();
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

    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    #endregion

    #region Champs

    // Les deux barres du template, pour brancher leur événement
    // Loaded (voir OnApplyTemplate / ConfigureScrollBarTrack).
    private ScrollBar? _barreVerticale;
    private ScrollBar? _barreHorizontale;

    #endregion

    #region Constructeur

    public ScrollViewerCustom()
    {
        // Pas de Background imposé ici : une enveloppe de défilement
        // ne doit pas peindre un rectangle blanc sur une fenêtre
        // sombre (RA5.2) — le fond vient du conteneur ou de
        // Background, posé par l'utilisateur.
        Template = BuildTemplate();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est
        // réappliqué : les anciennes barres sont jetées, mais on ne
        // garde pas de handler dessus).
        if (_barreVerticale != null) _barreVerticale.Loaded -= ScrollBar_Loaded;
        if (_barreHorizontale != null) _barreHorizontale.Loaded -= ScrollBar_Loaded;

        _barreVerticale = Template.FindName("PART_VerticalScrollBar", this) as ScrollBar;
        _barreHorizontale = Template.FindName("PART_HorizontalScrollBar", this) as ScrollBar;
        Grid? rootGrid = Template.FindName("rootGrid", this) as Grid;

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
        AttachBadge(rootGrid);
        RefreshBadge();
    }

    private void ScrollBar_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is ScrollBar barre) ConfigureScrollBarTrack(barre);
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
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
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

        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "rootGrid";
        grid.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid.SetBinding(
            Controls.Panel.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });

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

        ControlTemplate template = new(typeof(ScrollViewerCustom));
        template.VisualTree = grid;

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

        // Style commun des flèches : transparent, sans le chrome
        // d'un bouton normal.
        Style styleRepeat = BuildTransparentRepeatButtonStyle();

        ControlTemplate template = new(typeof(ScrollBar));

        FrameworkElementFactory grille = new(typeof(Controls.Grid));
        grille.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        // Le fond de la grille EST la piste (lié, avec retombée
        // sur le gris par défaut si ScrollBarTrackBrush vaut null).
        grille.SetBinding(
            Controls.Panel.BackgroundProperty,
            BrushBinding(nameof(ScrollBarTrackBrush), DefaultScrollBarTrackBrush));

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
            styleRepeat,
            verticale ? ScrollBar.LineUpCommand : ScrollBar.LineLeftCommand,
            verticale ? "M 0,6 L 4,0 L 8,6 Z" : "M 6,0 L 0,4 L 6,8 Z");
        FrameworkElementFactory flecheFin = BuildArrowButton(
            styleRepeat,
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
            AncestorBinding(nameof(ScrollBarCornerRadius)));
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
        fleche.SetBinding(Path.FillProperty,
            BrushBinding(nameof(ScrollBarThumbBrush), DefaultScrollBarThumbBrush));
        fleche.SetValue(FrameworkElement.WidthProperty, 8.0);
        fleche.SetValue(FrameworkElement.HeightProperty, 8.0);
        fleche.SetValue(FrameworkElement.MarginProperty, new Thickness(2));
        bouton.AppendChild(fleche);

        return bouton;
    }

    #endregion
}
