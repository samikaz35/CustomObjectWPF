// CustomObjectWPF — ListBoxCustom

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
/// ListBox avec coins arrondis et couleurs de l'item sélectionné
/// pilotables par propriétés (au lieu du bleu système de WPF).
/// Hérite de ListBox : ItemsSource, SelectedItem, SelectionChanged,
/// clavier (flèches) et scroll fonctionnent sans aucun code
/// supplémentaire. Exemple d'usage dans la Vitrine / une Page :
/// ItemsSource = liste, SelectedItem = l'objet choisi directement.
/// </summary>
public class ListBoxCustom : Controls.ListBox
{
    #region Dependency Properties

    /// <summary>
    /// Coins arrondis de la liste elle-même. 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ListBoxCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Coins arrondis de chaque item (la carte de fond de la ligne).
    /// 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty ItemCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ItemCornerRadius),
            typeof(CornerRadius),
            typeof(ListBoxCustom),
            new PropertyMetadata(new CornerRadius(8)));

    /// <summary>
    /// Fond de l'item sélectionné.
    /// </summary>
    public static readonly DependencyProperty SelectedItemBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBackground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Couleur du texte de l'item sélectionné.
    /// </summary>
    public static readonly DependencyProperty SelectedItemForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemForeground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Couleur de la bordure de l'item sélectionné.
    /// </summary>
    public static readonly DependencyProperty SelectedItemBorderBrushProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBorderBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Texte affiché au centre de la liste quand elle est vide (ex. :
    /// "Aucun élément"). Vide par défaut (rien ne s'affiche) : mets le
    /// texte qui convient à ton contexte.
    /// </summary>
    public static readonly DependencyProperty EmptyTextProperty =
        DependencyProperty.Register(
            nameof(EmptyText),
            typeof(string),
            typeof(ListBoxCustom),
            new PropertyMetadata(string.Empty, OnEmptyTextChanged));

    // --- Scrollbar (nouveau v37, 4 de plus en v53, P22/P30) :
    // les 12 propriétés de ScrollViewerCustom, exposées ici pour
    // qu'on puisse customiser
    // la scrollbar de la liste directement depuis la ListBox, sans
    // passer par un ScrollViewerCustom séparé. Elles sont envoyées
    // telles quelles au ScrollViewerCustom interne du template
    // (bindings TemplatedParent, pas de callback ici : les bindings
    // propagent les changements tout seuls, sans rien
    // reconstruire). Mêmes noms, mêmes types, mêmes défauts que sur
    // ScrollViewerCustom (un seul design de scrollbar, RA5.8).
    // NOTE : pas de Néon sur ce contrôle (RA4.5, voulu) — la
    // scrollbar n'a rien à voir avec le Néon, aucune propriété
    // Néon n'est ajoutée ici.

    /// <summary>
    /// Couleur de la pastille de la scrollbar. Défaut : gris clair
    /// #FFC8C8C8 (voir ScrollViewerCustom.DefaultScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarThumbBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush));

    /// <summary>
    /// Couleur de la piste de la scrollbar. Défaut : gris très clair
    /// #FFF0F0F0 (voir ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar au survol. Défaut :
    /// gris moyen #FFA8A8A8 (voir ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar pendant le drag.
    /// Défaut : gris foncé #FF808080 (voir
    /// ScrollViewerCustom.DefaultScrollBarPressedBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarPressedBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarPressedBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush));

    /// <summary>
    /// Largeur de la scrollbar, en px. Défaut : 12 (voir
    /// ScrollViewerCustom.DefaultScrollBarWidth). NaN, négative ou
    /// sous 4 px = ramenée à 12 par le ScrollViewerCustom interne.
    /// </summary>
    public static readonly DependencyProperty ScrollBarWidthProperty =
        DependencyProperty.Register(
            nameof(ScrollBarWidth),
            typeof(double),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth));

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar. Défaut : 6
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Opacité de la scrollbar (0 = invisible, 1 = opaque).
    /// Défaut : 1 (voir ScrollViewerCustom.DefaultScrollBarOpacity).
    /// </summary>
    public static readonly DependencyProperty ScrollBarOpacityProperty =
        DependencyProperty.Register(
            nameof(ScrollBarOpacity),
            typeof(double),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity));

    /// <summary>
    /// Affiche des flèches aux deux bouts de la scrollbar (haut /
    /// bas) pour défiler ligne par ligne. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty ShowArrowButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowArrowButtons),
            typeof(bool),
            typeof(ListBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Coins arrondis de la PISTE de la scrollbar de la liste
    /// déroulée (la barre extérieure, pas la pastille). Défaut : 6,
    /// comme la pastille (voir
    /// ScrollViewerCustom.DefaultScrollBarCornerRadius) : la barre
    /// forme une pilule — c'est le correctif de P17 (la scrollbar
    /// du dropdown paraissait « mal arrondie »).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackCornerRadius),
            typeof(CornerRadius),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste déroulée (quand
    /// ShowArrowButtons est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste déroulée quand
    /// la souris est dessus. null (défaut) = garde
    /// ScrollBarArrowBackground.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowHoverBackground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur des triangles des flèches de la scrollbar de la liste
    /// déroulée (quand ShowArrowButtons est vrai). null (défaut) =
    /// la couleur de la pastille (ScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowForegroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowForeground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(null));

    // --- Badge (nouveau v38) : comme le Neon, les 4 propriétés
    // sont déclarées sur chaque contrôle, mais le rendu est
    // factorisé dans BadgeHelper (Common.cs). BadgeText null
    // (défaut) = pas de pastille du tout ; BadgeText vide = simple
    // point 12 x 12 ; sinon le texte s'affiche dans la pastille.
    // BadgeBackground null = rouge vif #FFE53935, BadgeForeground
    // null = blanc (les retombées sont appliquées par UpdateBadge).

    /// <summary>
    /// Texte de la pastille (ex. : "3", "99+", "Nouveau"). null
    /// (défaut) = pas de pastille ; vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnBadgeTextChanged));

    private static void OnBadgeTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list) list.RefreshBadge();
    }

    /// <summary>
    /// Le coin où se pose la pastille. Défaut : TopRight (en haut à
    /// droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ListBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePositionChanged));

    private static void OnBadgePositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list) list.RefreshBadge();
    }

    /// <summary>
    /// Fond de la pastille. Défaut : null = rouge vif #FFE53935
    /// (retombée appliquée par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnBadgeBackgroundChanged));

    private static void OnBadgeBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list) list.RefreshBadge();
    }

    /// <summary>
    /// Couleur du texte de la pastille. Défaut : null = blanc
    /// (retombée appliquée par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnBadgeForegroundChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnBadgeBorderBrushChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ListBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeBorderThicknessChanged, CoerceBadgeBorderThickness));

    // Garde géométrique (v56) : Border.BorderThickness refuse
    // les composantes négatives — une épaisseur négative posée
    // sur BadgeBorderThickness est ramenée à 0 par côté, en
    // valeur effective (coercition : un Binding survit, comme
    // Duration du ToastCustom en v54). BadgeHelper.UpdateBadge
    // garde sa propre garde, en ceinture et bretelles.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
    {
        Thickness t = (Thickness)baseValue;
        return new Thickness(
            Math.Max(0, t.Left), Math.Max(0, t.Top),
            Math.Max(0, t.Right), Math.Max(0, t.Bottom));
    }

    /// <summary>
    /// Chemin de la propriété de CHAQUE item qui donne le texte
    /// de sa pastille (nouveau v56) : chaque ligne affiche alors
    /// sa propre pastille (BadgeHelper, comme celle du contrôle),
    /// liée par Binding à ce chemin sur le DataContext de la
    /// ligne. null (défaut) = aucun badge d'item (la pastille de
    /// la liste entière, BadgeText, continue de fonctionner).
    /// Valeur liée null = pas de pastille sur cette ligne ;
    /// "" = point sans texte ; sinon le texte (un nombre
    /// s'affiche tel quel, ex. : un compteur de non-lus).
    /// Pinceaux et coin : BadgeBackground / BadgeForeground /
    /// BadgeBorderBrush / BadgeBorderThickness / BadgePosition
    /// du contrôle — les mêmes que la pastille de la liste.
    /// Exemple (XAML + modèle) :
    ///   &lt;custom:ListBoxCustom ItemsSource="{Binding Conversations}"
    ///       ItemBadgeTextPath="NombreNonLus" /&gt;
    ///   // modèle : public int? NombreNonLus { get; set; } // null = rien, 0... (0 s'affiche « 0 » : mets null pour cacher)
    /// Chemin imbriqué accepté : ItemBadgeTextPath="Badge.Texte".
    /// Un chemin invalide laisse simplement les pastilles
    /// cachées (erreur de Binding dans la sortie de débogage,
    /// pas de crash). Limite (documentée) : les pastilles
    /// d'item vivent dans le template de ligne par défaut — si
    /// tu remplaces ItemContainerStyle par le tien, elles
    /// n'apparaissent pas.
    /// </summary>
    public static readonly DependencyProperty ItemBadgeTextPathProperty =
        DependencyProperty.Register(
            nameof(ItemBadgeTextPath),
            typeof(string),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnItemBadgeTextPathChanged));

    private static void OnItemBadgeTextPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list) list.RefreshItemBadges(relier: true);
    }

    private static void OnBadgeBorderBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom control) control.RefreshBadge();
    }

    private static void OnBadgeBorderThicknessChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom control) control.RefreshBadge();
    }


    private static void OnBadgeForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list) list.RefreshBadge();
    }

    #endregion

    #region Propriétés

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public CornerRadius ItemCornerRadius
    {
        get => (CornerRadius)GetValue(ItemCornerRadiusProperty);
        set => SetValue(ItemCornerRadiusProperty, value);
    }

    public Brush SelectedItemBackground
    {
        get => (Brush)GetValue(SelectedItemBackgroundProperty);
        set => SetValue(SelectedItemBackgroundProperty, value);
    }

    public Brush SelectedItemForeground
    {
        get => (Brush)GetValue(SelectedItemForegroundProperty);
        set => SetValue(SelectedItemForegroundProperty, value);
    }

    public Brush SelectedItemBorderBrush
    {
        get => (Brush)GetValue(SelectedItemBorderBrushProperty);
        set => SetValue(SelectedItemBorderBrushProperty, value);
    }

    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    // Scrollbar (nouveau v37) : transmises au ScrollViewerCustom
    // interne du template (voir BuildTemplate).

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

    // Badge (nouveau v38) : rendu factorisé dans BadgeHelper.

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

    public string? ItemBadgeTextPath
    {
        get => (string?)GetValue(ItemBadgeTextPathProperty);
        set => SetValue(ItemBadgeTextPathProperty, value);
    }

    private static void OnEmptyTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list) list.RefreshEmptyText();
    }

    #endregion

    #region Constructeur

    private Controls.TextBlock? _emptyText;

    // Pastille du badge (nouveau v38) : créée une seule fois par
    // BadgeHelper.CreateBadge, ajoutée à la grille racine du
    // template dans OnApplyTemplate (voir RefreshBadge).
    private Controls.Border? _badge;

    public ListBoxCustom()
    {
        // Fond blanc + texte noir par défaut : sans ça, la liste héritait
        // la couleur claire de la fenêtre et ses lignes devenaient
        // illisibles sur fond blanc (texte clair sur fond clair).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        Template = BuildTemplate();
        // Style des lignes : si tu définis ton propre ItemContainerStyle
        // en XAML, le tien remplace celui-ci (posé après le constructeur).
        ItemContainerStyle = BuildItemContainerStyle();

        // Molette (nouveau v38) : handledEventsToo = true, voir
        // ListBox_PreviewMouseWheel — un ancêtre (le ScrollViewer
        // de la page dans la vitrine) peut déjà avoir avalé
        // l'événement en tunnel avant qu'il arrive ici.
        AddHandler(UIElement.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(ListBox_PreviewMouseWheel), true);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _emptyText = Template.FindName("emptyText", this) as Controls.TextBlock;
        RefreshEmptyText();

        // Badge (nouveau v38) : la pastille est créée une seule fois
        // et ajoutée à la grille racine du template (par-dessus la
        // liste, donc au-dessus en Z). Si le template est réappliqué,
        // la grille est neuve : on y remet la même pastille (WPF la
        // détache de l'ancienne grille tout seul).
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        Controls.Grid? grilleRacine =
            (Template.FindName("listBorder", this) as Border)?.Child as Controls.Grid;
        if (grilleRacine != null && !grilleRacine.Children.Contains(_badge))
            grilleRacine.Children.Add(_badge);
        RefreshBadge();
    }

    // La liste a changé (ajout, suppression, ItemsSource remplacé) :
    // on réévalue si le texte "vide" doit s'afficher.
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        RefreshEmptyText();
    }

    // Pastille d'item (nouveau v56) : chaque conteneur généré
    // reçoit sa pastille et son Binding dès sa préparation.
    // Au recyclage (virtualisation), ClearContainerForItemOverride
    // retire le Binding pour ne pas laisser la valeur de l'ancien
    // item fuiter sur le nouveau.
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ListBoxItem conteneur &&
            TrouverBadgeItem(conteneur, creer: ItemBadgeTextPath != null) is Border badge)
            LierBadgeItem(badge);
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ListBoxItem conteneur &&
            TrouverBadgeItem(conteneur, creer: false) is Border badge)
        {
            BindingOperations.ClearBinding(badge, ItemBadgeTextInternalProperty);
            AppliquerBadgeItem(badge, null);
        }
        base.ClearContainerForItemOverride(element, item);
    }

    private void RefreshEmptyText()
    {
        if (_emptyText == null) return;
        _emptyText.Visibility = (Items.Count == 0 && !string.IsNullOrEmpty(EmptyText))
            ? Visibility.Visible
            : Visibility.Collapsed;
    }


    #endregion

    #region Badge et molette (nouveau v38)

    // Pastille (Badge) : contenu + position pilotés par les 4
    // propriétés Badge*, rendu factorisé dans BadgeHelper. Null
    // guard (RA6.1) : les callbacks des DPs peuvent se déclencher
    // avant OnApplyTemplate, quand _badge n'existe pas encore.
    private void RefreshBadge()
    {
        // Les pastilles d'item (v56) partagent pinceaux et coin
        // avec celle du contrôle : même rafraîchissement. (Avant
        // le null check : les lignes peuvent exister avant la
        // pastille du contrôle, et RefreshItemBadges sans
        // conteneur réalisé ne fait rien.)
        RefreshItemBadges(relier: false);
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Badge par item (nouveau v56)

    // Marqueur posé dans Tag des pastilles d'item : distingue une
    // pastille d'item (créée par ce contrôle) d'un autre Border
    // qui traînerait dans la grille de la ligne.
    private static readonly object MarqueurBadgeItem = new();

    // Propriété attachée INTERNE : le Binding de l'item y dépose
    // la valeur du chemin ItemBadgeTextPath (lue sur le
    // DataContext de la ligne), et le callback la traduit en
    // pastille via BadgeHelper.UpdateBadge — qui pose lui-même
    // TextBlock.Text, donc on ne peut pas binder TextBlock.Text
    // directement (UpdateBadge écraserait le Binding). Le Binding
    // n'a pas de Source : il lit le DataContext hérité de la
    // ligne, donc il suit tout seul les changements de valeur
    // (INotifyPropertyChanged) et le recyclage des conteneurs.
    private static readonly DependencyProperty ItemBadgeTextInternalProperty =
        DependencyProperty.RegisterAttached(
            "ItemBadgeTextInternal",
            typeof(object),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnItemBadgeTextInternalChanged));

    private static void OnItemBadgeTextInternalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Border badge && TrouverListBox(badge) is ListBoxCustom list)
            list.AppliquerBadgeItem(badge, e.NewValue);
    }

    // La ListBoxCustom qui contient cette pastille (remontée
    // protégée : VisualTreeHelper.GetParent exige un Visual —
    // leçon v54, repli sur LogicalTreeHelper pour les non-Visual).
    private static ListBoxCustom? TrouverListBox(DependencyObject depart)
    {
        DependencyObject? courant = depart;
        while (courant != null)
        {
            if (courant is ListBoxCustom list) return list;
            courant = courant is Visual
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    // Traduit la valeur liée en pastille : null = pas de
    // pastille, "" = point, sinon le texte (ToString pour les
    // nombres : un compteur int s'affiche tel quel). Pinceaux et
    // coin : ceux du contrôle (BadgeBackground & co,
    // BadgePosition) — les mêmes que la pastille de la liste.
    private void AppliquerBadgeItem(Border badge, object? valeur)
    {
        // UnsetValue = chemin invalide ou source absente : pas
        // de pastille (sans ce garde, ToString afficherait
        // « DependencyProperty.UnsetValue » dans la pastille).
        string? texte = valeur switch
        {
            null => null,
            string s => s,
            _ when ReferenceEquals(valeur, DependencyProperty.UnsetValue) => null,
            _ => valeur.ToString()
        };
        BadgeHelper.UpdateBadge(badge, texte, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(badge, BadgePosition);
    }

    // Trouve (et crée au besoin) la pastille d'une ligne : elle
    // vit dans la grille « itemRoot » du template de ligne, en
    // surimpression sur le Border de la ligne. Template absent
    // ou ItemContainerStyle remplacé par l'application (pas de
    // grille itemRoot) : null — pas de pastille d'item, sans
    // planter (documenté sur ItemBadgeTextPath).
    private Border? TrouverBadgeItem(ListBoxItem conteneur, bool creer)
    {
        conteneur.ApplyTemplate();
        if (conteneur.Template.FindName("itemRoot", conteneur) is not Grid grille) return null;
        foreach (UIElement enfant in grille.Children)
        {
            if (enfant is Border b && ReferenceEquals(b.Tag, MarqueurBadgeItem)) return b;
        }
        if (!creer) return null;
        Border badge = BadgeHelper.CreateBadge();
        badge.Tag = MarqueurBadgeItem;
        grille.Children.Add(badge);
        return badge;
    }

    // (Re)pose le Binding de la pastille sur le chemin actuel.
    // Chemin null : Binding retiré et pastille masquée (elle
    // reste dans la grille, prête à resservir si un chemin est
    // reposé). Après SetBinding, on applique tout de suite la
    // valeur lue : si le DataContext de la ligne n'est pas
    // encore posé, le Binding mettra la pastille à jour dès
    // qu'il le sera (callback).
    private void LierBadgeItem(Border badge)
    {
        BindingOperations.ClearBinding(badge, ItemBadgeTextInternalProperty);
        if (ItemBadgeTextPath == null)
        {
            AppliquerBadgeItem(badge, null);
            return;
        }
        BindingOperations.SetBinding(badge, ItemBadgeTextInternalProperty,
            new Binding(ItemBadgeTextPath) { Mode = BindingMode.OneWay, FallbackValue = null });
        AppliquerBadgeItem(badge, badge.GetValue(ItemBadgeTextInternalProperty));
    }

    // Rafraîchit les pastilles des lignes réalisées (celles que
    // le générateur a créées ; les autres naîtront avec leur
    // pastille dans PrepareContainerForItemOverride). relier =
    // vrai quand le chemin a changé : on repose les Bindings
    // (désabonnement propre par ClearBinding dans LierBadgeItem).
    // Sinon, on réapplique seulement pinceaux et position
    // (BadgeBackground / BadgePosition & co ont changé).
    private void RefreshItemBadges(bool relier)
    {
        for (int i = 0; i < Items.Count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is not ListBoxItem conteneur) continue;
            Border? badge = TrouverBadgeItem(conteneur, creer: ItemBadgeTextPath != null);
            if (badge == null) continue;
            if (relier) LierBadgeItem(badge);
            else AppliquerBadgeItem(badge, badge.GetValue(ItemBadgeTextInternalProperty));
        }
    }

    // Molette (nouveau v38, P31 ; rebranchée sur WheelScrollHelper
    // en v53, A1) : la molette doit faire défiler CETTE liste, pas
    // la page derrière. La vitrine exempte ListBoxCustom (comme
    // NumericUpDownCustom et ComboBoxCustom) : son handler de page
    // laisse passer l'événement quand la souris est sur une liste
    // (la vitrine exempte aussi ScrollViewerCustom depuis le lot E).
    // On s'abonne ici avec handledEventsToo = true (sécurité : ce
    // handler tourne même si un ancêtre a déjà avalé l'événement),
    // on fait défiler le ScrollViewer interne (3 lignes par cran,
    // comme WPF) et on marque l'événement traité pour ne pas le
    // laisser redescendre vers la page. Quand la liste est déjà en
    // haut / en bas, on ne touche a rien : la page peut défiler.
    // Le mécanisme est PARTAGÉ avec ComboBoxCustom (sa liste
    // déroulée) : la molette scrolle toujours la zone de la
    // scrollbar, pas le reste.
    private void ListBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        ScrollViewer? scroll = WheelScrollHelper.FindInnerScrollViewer(this);
        if (scroll == null) return;
        WheelScrollHelper.ScrollInnerList(scroll, e);
    }

    #endregion

    #region Helpers

    // Binding vers une propriété du ListBoxCustom qui contient la ligne.
    // (Dans le template d'une ligne, TemplatedParent = la ligne elle-même,
    // pas la liste : il faut remonter d'un cran avec FindAncestor.)
    private static WPF.Data.Binding AncestorBinding(string path)
    {
        return new WPF.Data.Binding(path)
        {
            RelativeSource = new WPF.Data.RelativeSource(
                WPF.Data.RelativeSourceMode.FindAncestor, typeof(ListBoxCustom), 1)
        };
    }

    #endregion

    #region Template de la liste

    private static Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Bordure externe : c'est elle qui porte le CornerRadius de la
        // liste, plus Background / BorderBrush / BorderThickness.
        // Le Padding de 4 garde les items à l'intérieur des coins arrondis.
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "listBorder";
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
        border.SetValue(Controls.Border.PaddingProperty, new Thickness(4));

        // ScrollViewerCustom (nouveau v37) au lieu du ScrollViewer
        // WPF : même défilement, mais la scrollbar est customisable
        // (les 8 propriétés ci-dessous, liées au ListBoxCustom).
        // Visibilités et CanContentScroll inchangés : verticale en
        // Auto, horizontale désactivée, défilement par item.
        FrameworkElementFactory scroll = new(typeof(ScrollViewerCustom));
        scroll.SetValue(Controls.ScrollViewer.VerticalScrollBarVisibilityProperty,
            Controls.ScrollBarVisibility.Auto);
        scroll.SetValue(Controls.ScrollViewer.HorizontalScrollBarVisibilityProperty,
            Controls.ScrollBarVisibility.Disabled);
        scroll.SetValue(Controls.ScrollViewer.CanContentScrollProperty, true);
        scroll.SetValue(FrameworkElement.FocusableProperty, false);
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarThumbBrushProperty,
            new WPF.Data.Binding(nameof(ScrollBarThumbBrush)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarTrackBrushProperty,
            new WPF.Data.Binding(nameof(ScrollBarTrackBrush)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarHoverBrushProperty,
            new WPF.Data.Binding(nameof(ScrollBarHoverBrush)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarPressedBrushProperty,
            new WPF.Data.Binding(nameof(ScrollBarPressedBrush)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarWidthProperty,
            new WPF.Data.Binding(nameof(ScrollBarWidth)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarCornerRadiusProperty,
            new WPF.Data.Binding(nameof(ScrollBarCornerRadius)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarOpacityProperty,
            new WPF.Data.Binding(nameof(ScrollBarOpacity)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ShowArrowButtonsProperty,
            new WPF.Data.Binding(nameof(ShowArrowButtons)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarTrackCornerRadiusProperty,
            new WPF.Data.Binding(nameof(ScrollBarTrackCornerRadius)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarArrowBackgroundProperty,
            new WPF.Data.Binding(nameof(ScrollBarArrowBackground)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarArrowHoverBackgroundProperty,
            new WPF.Data.Binding(nameof(ScrollBarArrowHoverBackground)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarArrowForegroundProperty,
            new WPF.Data.Binding(nameof(ScrollBarArrowForeground)) { RelativeSource = templatedParent });

        FrameworkElementFactory presenter = new(typeof(Controls.ItemsPresenter));

        scroll.AppendChild(presenter);

        // Texte quand la liste est vide (EmptyText) : un TextBlock centré
        // par-dessus la liste, visible seulement quand il n'y a aucun
        // élément et que le texte n'est pas vide. IsHitTestVisible=false
        // pour ne pas bloquer les clics sur la liste.
        FrameworkElementFactory emptyText = new(typeof(Controls.TextBlock));
        emptyText.Name = "emptyText";
        emptyText.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        emptyText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        emptyText.SetValue(UIElement.IsHitTestVisibleProperty, false);
        emptyText.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        emptyText.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(EmptyText)) { RelativeSource = templatedParent });
        emptyText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.AppendChild(scroll);
        grid.AppendChild(emptyText);
        border.AppendChild(grid);

        Controls.ControlTemplate template = new(typeof(ListBoxCustom));
        template.VisualTree = border;

        return template;
    }

    #endregion

    #region Style des lignes (items)

    private static Style BuildItemContainerStyle()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        Style style = new(typeof(Controls.ListBoxItem));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BackgroundProperty,
            Media.Brushes.Transparent));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BorderThicknessProperty,
            new Thickness(1)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.PaddingProperty,
            new Thickness(8, 6, 8, 6)));
        // Marge droite de 6 px (v44) : les lignes ne touchent plus
        // la scrollbar — avant, elles la collaient (0 px à droite).
        style.Setters.Add(new Setter(Controls.ListBoxItem.MarginProperty,
            new Thickness(0, 0, 6, 4)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.HorizontalContentAlignmentProperty,
            WPF.HorizontalAlignment.Stretch));

        // Template d'une ligne : un Border (le fond de la ligne) +
        // un ContentPresenter. ContentTemplate est bindé aussi, sinon
        // un ItemTemplate / DataTemplate défini sur la liste serait ignoré.
        Controls.ControlTemplate itemTemplate = new(typeof(Controls.ListBoxItem));

        FrameworkElementFactory itemBorder = new(typeof(Controls.Border));
        itemBorder.Name = "itemBorder";
        itemBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        itemBorder.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        itemBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        itemBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            AncestorBinding(nameof(ItemCornerRadius)));
        itemBorder.SetBinding(
            Controls.Border.PaddingProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.ContentTemplateProperty,
            new WPF.Data.Binding("ContentTemplate") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.ContentTemplateSelectorProperty,
            new WPF.Data.Binding("ContentTemplateSelector") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.HorizontalAlignmentProperty,
            new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
        presenter.SetValue(
            Controls.ContentPresenter.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        itemBorder.AppendChild(presenter);

        // Grille de la ligne (nouveau v56) : le Border de fond +
        // la pastille d'item en surimpression (ajoutée en code
        // par TrouverBadgeItem, BadgeHelper.CreateBadge). La
        // grille ne rogne pas ses enfants : la pastille peut
        // déborder du coin de la ligne, comme celle du contrôle.
        FrameworkElementFactory itemRoot = new(typeof(Controls.Grid));
        itemRoot.Name = "itemRoot";
        itemRoot.AppendChild(itemBorder);
        itemTemplate.VisualTree = itemRoot;

        // Sélectionné : fond + bordure + texte pilotés par les 3
        // propriétés du ListBoxCustom. Sans TargetName, le setter de
        // Foreground s'applique à la ligne elle-même (ListBoxItem) et
        // le texte hérite de sa couleur, sauf s'il définit la sienne.
        Trigger selectedTrigger = new()
        {
            Property = Controls.ListBoxItem.IsSelectedProperty,
            Value = true
        };
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = AncestorBinding(nameof(SelectedItemBackground))
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "itemBorder",
            Value = AncestorBinding(nameof(SelectedItemBorderBrush))
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = AncestorBinding(nameof(SelectedItemForeground))
        });
        // Survolé : fond bleu très clair + texte noir. Le texte DOIT
        // devenir noir : sinon un texte blanc (ex. : la navigation,
        // Foreground="White" sur fond sombre) resterait blanc sur le
        // fond clair du survol = illisible. Quand la souris part, le
        // texte reprend sa couleur normale (le setter se retire tout
        // seul). La sélection gagne toujours sur le survol (v16) : un
        // élément choisi survolé garde son fond et son texte.
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFE5F1FB"))
        });
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = Media.Brushes.Black
        });
        itemTemplate.Triggers.Add(hoverTrigger);

        // La sélection gagne sur le survol : quand on survole un élément
        // choisi, c'est son fond (et son texte) qui restent — sinon un
        // texte blanc deviendrait illisible sur le fond clair du survol.
        itemTemplate.Triggers.Add(selectedTrigger);

        style.Setters.Add(new Setter(Controls.Control.TemplateProperty, itemTemplate));

        return style;
    }

    #endregion
}
