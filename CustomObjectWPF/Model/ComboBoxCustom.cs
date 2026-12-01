// CustomObjectWPF — ComboBoxCustom

using Microsoft.Win32;
using System.Collections.Generic;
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
/// Liste déroulante dans le style de la librairie : un champ qui montre
/// la valeur choisie (ou le Placeholder si rien n'est choisi), une
/// flèche ▼, et une liste qui se déroule en dessous (Popup).
/// ItemsSource = la liste, SelectedItem = l'élément choisi (bindable),
/// DisplayMemberPath = la propriété à afficher (sinon ToString()).
/// La liste se ferme sur un clic sur un élément, sur Entrée/Échap,
/// ou sur un clic ailleurs (Popup StaysOpen=false).
/// </summary>
public class ComboBoxCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// La liste des éléments à proposer.
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(
            nameof(ItemsSource),
            typeof(System.Collections.IEnumerable),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>
    /// L'élément choisi (null = rien). Bindable dans les deux sens.
    /// </summary>
    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(
            nameof(SelectedItem),
            typeof(object),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnSelectedItemChanged));

    /// <summary>
    /// Couleur de fond de l'élément choisi dans la liste déroulante.
    /// Défaut : cyan (comme ListBoxCustom), lisible sur fond blanc.
    /// </summary>
    public static readonly DependencyProperty SelectedItemBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBackground),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Couleur du texte de l'élément choisi dans la liste déroulante.
    /// Défaut : noir (lisible sur le fond cyan).
    /// </summary>
    public static readonly DependencyProperty SelectedItemForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemForeground),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Couleur de la bordure de l'élément choisi dans la liste déroulante.
    /// Défaut : cyan (comme ListBoxCustom).
    /// </summary>
    public static readonly DependencyProperty SelectedItemBorderBrushProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBorderBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Nom de la propriété à afficher pour chaque élément
    /// (ex. "Nom"). null (défaut) = ToString() de l'élément.
    /// </summary>
    public static readonly DependencyProperty DisplayMemberPathProperty =
        DependencyProperty.Register(
            nameof(DisplayMemberPath),
            typeof(string),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnDisplayMemberPathChanged));

    /// <summary>
    /// La liste est-elle déroulée ? (lecture/écriture en code/XAML).
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(ComboBoxCustom),
            new PropertyMetadata(false, OnIsDropDownOpenChanged));

    /// <summary>
    /// Le champ est-il éditable : on peut taper dedans pour filtrer
    /// la liste (au lieu de juste la dérouler et choisir). Faux par
    /// défaut (comportement actuel : champ en lecture seule).
    /// </summary>
    public static readonly DependencyProperty IsEditableProperty =
        DependencyProperty.Register(
            nameof(IsEditable),
            typeof(bool),
            typeof(ComboBoxCustom),
            new PropertyMetadata(false, OnEditableChanged));

    public bool IsEditable
    {
        get => (bool)GetValue(IsEditableProperty);
        set => SetValue(IsEditableProperty, value);
    }

    private static void OnEditableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom combo) combo.RefreshEditable();
    }

    /// <summary>
    /// Texte affiché quand rien n'est choisi (ex. "Choisir...").
    /// </summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(ComboBoxCustom),
            new PropertyMetadata("Choisir..."));

    /// <summary>
    /// Couleur du Placeholder. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty PlaceholderColorProperty =
        DependencyProperty.Register(
            nameof(PlaceholderColor),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    /// <summary>
    /// Hauteur max de la liste déroulée (au-delà, elle défile).
    /// Défaut : 200.
    /// </summary>
    public static readonly DependencyProperty MaxDropDownHeightProperty =
        DependencyProperty.Register(
            nameof(MaxDropDownHeight),
            typeof(double),
            typeof(ComboBoxCustom),
            new PropertyMetadata(200.0));

    /// <summary>
    /// Coins arrondis du champ (et de la liste). 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ComboBoxCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ComboBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ComboBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ComboBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // --- Scrollbar de la liste déroulée (nouveau v37, 4 de plus
    // en v53, P17/P22/P30) : les 12 propriétés de
    // ScrollViewerCustom, exposées ici pour qu'on
    // puisse customiser la scrollbar de la liste directement depuis
    // le ComboBox. Elles sont envoyées telles quelles au
    // ScrollViewerCustom interne du template de la liste (voir
    // BuildDropDownListTemplate, bindings Source = this : la liste
    // est dans un Popup, un FindAncestor ne traverserait pas sa
    // frontière). Pas de callback ici : les bindings propagent les
    // changements tout seuls, sans rien reconstruire. Mêmes noms,
    // mêmes types, mêmes défauts que sur ScrollViewerCustom
    // (un seul design de scrollbar, RA5.8).

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste
    /// déroulée. Défaut : gris clair #FFC8C8C8 (voir
    /// ScrollViewerCustom.DefaultScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarThumbBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush));

    /// <summary>
    /// Couleur de la piste de la scrollbar de la liste déroulée.
    /// Défaut : gris très clair #FFF0F0F0 (voir
    /// ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste
    /// déroulée au survol. Défaut : gris moyen #FFA8A8A8 (voir
    /// ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste
    /// déroulée pendant le drag. Défaut : gris foncé #FF808080
    /// (voir ScrollViewerCustom.DefaultScrollBarPressedBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarPressedBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarPressedBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush));

    /// <summary>
    /// Largeur de la scrollbar de la liste déroulée, en px.
    /// Défaut : 12 (voir ScrollViewerCustom.DefaultScrollBarWidth).
    /// NaN, négative ou sous 4 px = ramenée à 12 par le
    /// ScrollViewerCustom interne.
    /// </summary>
    public static readonly DependencyProperty ScrollBarWidthProperty =
        DependencyProperty.Register(
            nameof(ScrollBarWidth),
            typeof(double),
            typeof(ComboBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth));

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar de la liste
    /// déroulée. Défaut : 6 (voir
    /// ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(ComboBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Opacité de la scrollbar de la liste déroulée (0 =
    /// invisible, 1 = opaque). Défaut : 1 (voir
    /// ScrollViewerCustom.DefaultScrollBarOpacity).
    /// </summary>
    public static readonly DependencyProperty ScrollBarOpacityProperty =
        DependencyProperty.Register(
            nameof(ScrollBarOpacity),
            typeof(double),
            typeof(ComboBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity));

    /// <summary>
    /// Affiche des flèches aux deux bouts de la scrollbar de la
    /// liste déroulée (haut / bas) pour défiler ligne par ligne.
    /// Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty ShowArrowButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowArrowButtons),
            typeof(bool),
            typeof(ComboBoxCustom),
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
            typeof(ComboBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste déroulée (quand
    /// ShowArrowButtons est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(ComboBoxCustom),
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
            typeof(ComboBoxCustom),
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
            typeof(ComboBoxCustom),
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
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnBadgeTextChanged));

    private static void OnBadgeTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom combo) combo.RefreshBadge();
    }

    /// <summary>
    /// Le coin où se pose la pastille. Défaut : TopRight (en haut à
    /// droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ComboBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePositionChanged));

    private static void OnBadgePositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom combo) combo.RefreshBadge();
    }

    /// <summary>
    /// Fond de la pastille. Défaut : null = rouge vif #FFE53935
    /// (retombée appliquée par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnBadgeBackgroundChanged));

    private static void OnBadgeBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom combo) combo.RefreshBadge();
    }

    /// <summary>
    /// Couleur du texte de la pastille. Défaut : null = blanc
    /// (retombée appliquée par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnBadgeForegroundChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnBadgeBorderBrushChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ComboBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeBorderThicknessChanged));

    private static void OnBadgeBorderBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom control) control.RefreshBadge();
    }

    private static void OnBadgeBorderThicknessChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom control) control.RefreshBadge();
    }


    private static void OnBadgeForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom combo) combo.RefreshBadge();
    }

    #endregion

    #region Événements SelectionChanged / DropDownOpened / DropDownClosed

    /// <summary>
    /// Se déclenche quand SelectedItem change (clic dans la liste,
    /// clavier, code ou Binding), avec l'élément retiré
    /// (RemovedItems) et l'élément ajouté (AddedItems) — même
    /// événement que le ComboBox de WPF (Selector.SelectionChanged)
    /// (nouveau v54).
    /// En XAML : SelectionChanged="MonCombo_SelectionChanged".
    /// En code : monCombo.SelectionChanged += (s, e) => { object? n = monCombo.SelectedItem; };
    /// </summary>
    public event SelectionChangedEventHandler SelectionChanged
    {
        add => AddHandler(Selector.SelectionChangedEvent, value);
        remove => RemoveHandler(Selector.SelectionChangedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand la liste déroulante s'ouvre
    /// (IsDropDownOpen passe à vrai), comme le ComboBox de WPF
    /// (nouveau v54).
    /// En XAML : DropDownOpened="MonCombo_DropDownOpened".
    /// </summary>
    public static readonly RoutedEvent DropDownOpenedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownOpened),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ComboBoxCustom));

    public event RoutedEventHandler DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand la liste déroulante se ferme
    /// (IsDropDownOpen passe à faux), comme le ComboBox de WPF
    /// (nouveau v54).
    /// En XAML : DropDownClosed="MonCombo_DropDownClosed".
    /// </summary>
    public static readonly RoutedEvent DropDownClosedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownClosed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ComboBoxCustom));

    public event RoutedEventHandler DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    #endregion

    #region Propriétés

    public System.Collections.IEnumerable ItemsSource
    {
        get => (System.Collections.IEnumerable)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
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

    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public Brush PlaceholderColor
    {
        get => (Brush)GetValue(PlaceholderColorProperty);
        set => SetValue(PlaceholderColorProperty, value);
    }

    public double MaxDropDownHeight
    {
        get => (double)GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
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

    // Scrollbar de la liste déroulée (nouveau v37) : transmises
    // au ScrollViewerCustom interne du template de la liste
    // (voir BuildDropDownListTemplate).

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

    #endregion

    #region Champs

    private Controls.Button? _fieldButton;
    private Popup? _popup;
    private Controls.ListBox? _listBox;
    private Controls.TextBlock? _displayText;
    private Controls.TextBox? _editBox;
    private Controls.TextBlock? _editWatermark;
    private bool _isUpdatingEditBox;

    // Pastille du badge (nouveau v38) : créée une seule fois par
    // BadgeHelper.CreateBadge, ajoutée à la grille racine du
    // template dans OnApplyTemplate (voir RefreshBadge).
    private Border? _badge;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Dernière position du contrôle à l'écran (pour faire suivre la liste).
    private Point _dernierePosition;

    #endregion

    #region Constructeur

    public ComboBoxCustom()
    {
        // Mêmes défauts classiques que les autres champs (fond blanc,
        // bordure grise, taille de base). Posés avec SetCurrentValue :
        // un Style ou une valeur en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        // Texte noir par défaut : le fond du champ est blanc par défaut,
        // donc le texte (et le curseur, et les points du mot de passe)
        // doit être sombre, sinon il est invisible dans une fenêtre
        // sombre (Foreground clair hérité sur fond blanc). Posé avec
        // SetValue (valeur locale) : SetCurrentValue perd contre
        // l'héritage, il fallait écrire Foreground="Black" en XAML
        // pour le corriger. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        Template = BuildTemplate();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Callbacks

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c)
        {
            c.RefreshDisplayText();
        }
    }

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c)
        {
            c.RefreshDisplayText();
            c.RaiseEvent(new SelectionChangedEventArgs(
                Selector.SelectionChangedEvent,
                e.OldValue == null ? new List<object>() : new List<object> { e.OldValue },
                e.NewValue == null ? new List<object>() : new List<object> { e.NewValue }));
        }
    }

    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c)
        {
            c.RaiseEvent(new RoutedEventArgs(
                (bool)e.NewValue ? DropDownOpenedEvent : DropDownClosedEvent, c));
        }
    }

    private static void OnDisplayMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c)
        {
            c.RefreshDisplayText();
        }
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c)
        {
            c.RefreshNeon();
        }
    }

    #endregion

    #region Affichage

    /// <summary>
    /// Texte à afficher pour un élément : la propriété DisplayMemberPath
    /// si elle est définie, sinon ToString().
    /// </summary>
    private string GetDisplayText(object? item)
    {
        if (item == null) return string.Empty;
        if (!string.IsNullOrEmpty(DisplayMemberPath))
        {
            object? value = item.GetType().GetProperty(DisplayMemberPath)?.GetValue(item);
            return value?.ToString() ?? string.Empty;
        }
        return item.ToString() ?? string.Empty;
    }

    /// <summary>
    /// Met à jour le texte du champ : le Placeholder (en gris) si rien
    /// n'est choisi, sinon le texte de l'élément choisi.
    /// </summary>
    private void RefreshDisplayText()
    {
        if (_displayText == null) return;
        if (SelectedItem == null)
        {
            _displayText.Text = Placeholder;
            _displayText.Foreground = PlaceholderColor;
        }
        else
        {
            _displayText.Text = GetDisplayText(SelectedItem);
            _displayText.Foreground = Foreground;
        }
        // En mode éditable, le champ de frappe suit la sélection — sauf
        // pendant que l'utilisateur tape (IsFocused) : on n'écraserait
        // pas sa frappe en cours. Le drapeau _isUpdatingEditBox évite
        // que cette mise à jour relance le filtre (TextChanged).
        // En mode éditable, le champ de frappe suit la sélection — sauf
        // pendant que l'utilisateur tape (IsFocused). Et quand rien n'est
        // choisi, le champ est VIDE : on n'y recopie pas le Placeholder
        // (c'était le bug — le Placeholder se retrouvait écrit en noir
        // dans le champ, par-dessus le watermark gris). Le Placeholder
        // est le travail du watermark, pas du texte du champ.
        if (IsEditable && _editBox != null && !_editBox.IsFocused && !_isUpdatingEditBox)
        {
            _isUpdatingEditBox = true;
            _editBox.Text = SelectedItem == null ? string.Empty : _displayText.Text;
            _isUpdatingEditBox = false;
        }
        RefreshEditWatermark();
    }

    // Bascule affichage / frappe selon IsEditable. La marge du champ
    // de frappe laisse 22 px à droite pour la flèche (qui reste
    // cliquable pour dérouler la liste).
    // Watermark du mode éditable : visible seulement quand le champ
    // est éditable ET vide (le Placeholder s'affiche en gris, comme le
    // Watermark du TextBoxCustom).
    private void RefreshEditWatermark()
    {
        if (_editWatermark == null || _editBox == null) return;
        _editWatermark.Visibility = IsEditable && string.IsNullOrEmpty(_editBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void RefreshEditable()
    {
        if (_editBox == null || _displayText == null) return;
        _editBox.Margin = new Thickness(Padding.Left, Padding.Top, Padding.Right + 22, Padding.Bottom);
        if (_editWatermark != null)
            _editWatermark.Margin = new Thickness(Padding.Left, Padding.Top, Padding.Right + 22, Padding.Bottom);
        if (IsEditable)
        {
            _displayText.Visibility = Visibility.Collapsed;
            _editBox.Visibility = Visibility.Visible;
            _isUpdatingEditBox = true;
            _editBox.Text = SelectedItem == null ? string.Empty : GetDisplayText(SelectedItem);
            _isUpdatingEditBox = false;
        }
        else
        {
            _editBox.Visibility = Visibility.Collapsed;
            _displayText.Visibility = Visibility.Visible;
            ClearFilter();
        }
        RefreshEditWatermark();
    }

    // Clic dans le champ de frappe : la liste s'ouvre pour voir les choix.
    private void EditBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (IsEditable) SetCurrentValue(IsDropDownOpenProperty, true);
    }

    // Frappe : on filtre la liste (contient le texte, insensible à la
    // casse) et on s'assure que la liste est ouverte.
    private void EditBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
    {
        if (!IsEditable || _isUpdatingEditBox) return;
        SetCurrentValue(IsDropDownOpenProperty, true);
        ApplyFilter();
        RefreshEditWatermark();
    }

    // Entrée = valider le premier élément visible (ou celui qui est
    // surligné), Échap = annuler la frappe et refermer, Bas = aller
    // dans la liste pour naviguer aux flèches.
    private void EditBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (!IsEditable || _editBox == null) return;
        if (e.Key == Key.Enter)
        {
            object? choix = _listBox?.SelectedItem ?? FirstVisibleItem();
            // SetCurrentValue : Entrée met à jour la source du
            // Binding TwoWay au lieu de le détruire (RA2.5).
            if (choix != null) SetCurrentValue(SelectedItemProperty, choix);
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _isUpdatingEditBox = true;
            _editBox.Text = SelectedItem == null ? string.Empty : GetDisplayText(SelectedItem);
            _isUpdatingEditBox = false;
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Down && IsDropDownOpen)
        {
            _listBox?.Focus();
            e.Handled = true;
        }
    }

    // Premier élément visible (après filtre) : celui qu'Entrée valide
    // quand rien n'est surligné.
    private object? FirstVisibleItem()
    {
        if (_listBox == null) return null;
        foreach (object? item in _listBox.Items)
        {
            if (_listBox.ItemContainerGenerator.ContainerFromItem(item) != null) return item;
            // Sans conteneur généré, l'élément est visible si le filtre
            // ne l'a pas exclu : on reteste le filtre ici.
            if (IsItemVisible(item)) return item;
        }
        return null;
    }

    private bool IsItemVisible(object? item)
    {
        string texte = _editBox?.Text ?? string.Empty;
        if (string.IsNullOrEmpty(texte)) return true;
        return GetDisplayText(item).IndexOf(texte, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // Filtre la vue de la liste sur le texte tapé. Le filtre agit sur
    // la vue par défaut de la collection : il est retiré à la fermeture
    // (Popup_Closed) et quand on repasse en non éditable.
    private void ApplyFilter()
    {
        if (_listBox == null) return;
        System.ComponentModel.ICollectionView? vue =
            WPF.Data.CollectionViewSource.GetDefaultView(_listBox.ItemsSource);
        if (vue == null) return;
        string filtre = _editBox?.Text ?? string.Empty;
        if (string.IsNullOrEmpty(filtre)) vue.Filter = null;
        else vue.Filter = item => IsItemVisible(item);
        vue.Refresh();
    }

    private void ClearFilter()
    {
        if (_listBox == null) return;
        System.ComponentModel.ICollectionView? vue =
            WPF.Data.CollectionViewSource.GetDefaultView(_listBox.ItemsSource);
        if (vue == null) return;
        vue.Filter = null;
        vue.Refresh();
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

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

    #region Badge et molette (nouveau v38)

    // Pastille (Badge) : contenu + position pilotés par les 4
    // propriétés Badge*, rendu factorisé dans BadgeHelper. Null
    // guard (RA6.1) : les callbacks des DPs peuvent se déclencher
    // avant OnApplyTemplate, quand _badge n'existe pas encore.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    // Molette de la liste déroulée : la molette doit faire défiler
    // la liste, pas la page derrière. La liste est dans une Popup
    // (arbre visuel séparé) : le handler PreviewMouseWheel du
    // ScrollViewer de la page ne peut pas l'intercepter, mais un
    // handler d'ancêtre (ou de la fenêtre) avec handledEventsToo
    // pourrait l'avaler — on s'abonne donc avec
    // handledEventsToo = true sur la ListBox de la liste, on fait
    // défiler son ScrollViewerCustom interne (3 lignes par cran,
    // comme WPF, via WheelScrollHelper depuis la v53) et on marque
    // l'événement traité. Quand la liste
    // est déjà en haut / en bas, on ne touche a rien. La liste
    // fermée n'est pas concerntee : la Popup fermée ne reçoit pas
    // la molette, la page défile normalement.
    private void DropDownList_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_listBox == null) return;
        ScrollViewer? scroll = WheelScrollHelper.FindInnerScrollViewer(_listBox);
        if (scroll == null) return;
        WheelScrollHelper.ScrollInnerList(scroll, e);
    }

    #endregion

    #region Template et événements

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_fieldButton != null) _fieldButton.Click -= FieldButton_Click;
        if (_popup != null) _popup.Opened -= Popup_Opened;
        if (_popup != null) _popup.Closed -= Popup_Closed;
        if (_listBox != null)
        {
            _listBox.PreviewMouseLeftButtonUp -= ListBox_PreviewMouseLeftButtonUp;
            _listBox.KeyDown -= ListBox_KeyDown;
            _listBox.RemoveHandler(UIElement.PreviewMouseWheelEvent,
                new MouseWheelEventHandler(DropDownList_PreviewMouseWheel));
        }
        if (_editBox != null)
        {
            _editBox.GotFocus -= EditBox_GotFocus;
            _editBox.TextChanged -= EditBox_TextChanged;
            _editBox.KeyDown -= EditBox_KeyDown;
        }

        _fieldButton = Template.FindName("fieldButton", this) as Controls.Button;
        _popup = Template.FindName("popup", this) as Popup;
        _listBox = Template.FindName("listBox", this) as Controls.ListBox;
        _displayText = Template.FindName("displayText", this) as Controls.TextBlock;
        _editBox = Template.FindName("editBox", this) as Controls.TextBox;
        _editWatermark = Template.FindName("editWatermark", this) as Controls.TextBlock;
        _glowBorder = Template.FindName("glowBorder", this) as Border;

        if (_editBox != null)
        {
            _editBox.GotFocus += EditBox_GotFocus;
            _editBox.TextChanged += EditBox_TextChanged;
            _editBox.KeyDown += EditBox_KeyDown;
        }
        RefreshEditable();
        RefreshEditWatermark();

        if (_fieldButton != null) _fieldButton.Click += FieldButton_Click;
        if (_popup != null)
        {
            _popup.PlacementTarget = this;
            _popup.Opened += Popup_Opened;
            _popup.Closed += Popup_Closed;
        }
        if (_listBox != null)
        {
            _listBox.PreviewMouseLeftButtonUp += ListBox_PreviewMouseLeftButtonUp;
            _listBox.KeyDown += ListBox_KeyDown;
            // Molette (nouveau v38) : handledEventsToo = true, voir
            // DropDownList_PreviewMouseWheel.
            _listBox.AddHandler(UIElement.PreviewMouseWheelEvent,
                new MouseWheelEventHandler(DropDownList_PreviewMouseWheel), true);
            // Style des lignes : couleurs de sélection lisibles (voir
            // BuildDropDownItemStyle) — posé ici, pas dans le template,
            // parce que les bindings ont besoin de ce ComboBox-ci.
            _listBox.ItemContainerStyle = BuildDropDownItemStyle();
        }

        RefreshDisplayText();
        RefreshNeon();

        // Badge (nouveau v38) : la pastille est créée une seule fois
        // et ajoutée à la grille racine du template (par-dessus le
        // champ, donc au-dessus en Z). Si le template est réappliqué,
        // la grille est neuve : on y remet la même pastille (WPF la
        // détache de l'ancienne grille tout seul). La Popup de la
        // liste n'est pas concernée : la pastille reste sur le champ.
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        Controls.Grid? grilleRacine = Template.FindName("fieldGrid", this) as Controls.Grid;
        if (grilleRacine != null && !grilleRacine.Children.Contains(_badge))
            grilleRacine.Children.Add(_badge);
        RefreshBadge();
    }

    private void FieldButton_Click(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
    }

    // La liste vient de s'ouvrir : on donne le focus à la ListBox
    // pour que les flèches naviguent tout de suite.
    private void Popup_Opened(object? sender, EventArgs e)
    {
        // En mode éditable, le focus reste sur le champ de frappe (sinon
        // l'utilisateur ne pourrait pas taper) ; sinon, il va à la liste
        // pour naviguer aux flèches tout de suite.
        if (!IsEditable) _listBox?.Focus();

        // La liste doit suivre le champ quand on défile (un Popup ne le
        // fait pas tout seul : c'est une fenêtre à part). On surveille
        // la position tant que la liste est ouverte.
        _dernierePosition = PointToScreen(new Point(0, 0));
        LayoutUpdated += SuivreCible;
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        LayoutUpdated -= SuivreCible;
        // La liste se referme : on retire le filtre pour la prochaine
        // ouverture (tous les éléments reviennent).
        ClearFilter();
    }

    private void SuivreCible(object? sender, EventArgs e)
    {
        if (_popup == null || !_popup.IsOpen) return;

        Point position = PointToScreen(new Point(0, 0));
        if (position != _dernierePosition)
        {
            _dernierePosition = position;
            // Force le Popup à se repositionner sous son champ : on
            // bouge le décalage de 1 px puis on le remet (sans clignotement).
            double decalage = _popup.HorizontalOffset;
            _popup.HorizontalOffset = decalage + 1;
            _popup.HorizontalOffset = decalage;
        }
    }

    // Style des lignes de la liste déroulante : même principe que
    // ListBoxCustom (Border + ContentPresenter + trigger de sélection),
    // mais les couleurs viennent de CE ComboBox-ci (Source = this) :
    // la liste est dans un Popup, un FindAncestor ne traverserait pas
    // sa frontière, et les couleurs par défaut de WPF (bleu clair du
    // système) ne sont pas lisibles sur fond blanc.
    private Style BuildDropDownItemStyle()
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
        style.Setters.Add(new Setter(Controls.ListBoxItem.MarginProperty,
            new Thickness(0, 0, 0, 4)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.HorizontalContentAlignmentProperty,
            WPF.HorizontalAlignment.Stretch));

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
        // Les lignes suivent le CornerRadius du ComboBox (comme le cadre
        // de la liste) : fini le rectangle dans le rectangle.
        itemBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { Source = this });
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
        itemTemplate.VisualTree = itemBorder;

        // Sélectionné : fond + bordure + texte pilotés par les 3
        // propriétés du ComboBox (cyan + texte noir par défaut).
        Trigger selectedTrigger = new()
        {
            Property = Controls.ListBoxItem.IsSelectedProperty,
            Value = true
        };
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = new WPF.Data.Binding(nameof(SelectedItemBackground)) { Source = this }
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "itemBorder",
            Value = new WPF.Data.Binding(nameof(SelectedItemBorderBrush)) { Source = this }
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = new WPF.Data.Binding(nameof(SelectedItemForeground)) { Source = this }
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

    // Clic dans la liste : si c'est sur un élément, on ferme (la
    // sélection est déjà posée par le clic). Un clic dans le vide
    // (sous les éléments) ne ferme pas.
    private void ListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_listBox == null) return;
        DependencyObject? clicked = e.OriginalSource as DependencyObject;
        if (clicked != null && ItemsControl.ContainerFromElement(_listBox, clicked) != null)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
        }
    }

    // Entrée = valider la sélection, Échap = fermer sans changer.
    private void ListBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter || e.Key == Key.Escape)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsDropDownOpen && (e.Key == Key.Down || e.Key == Key.Enter || e.Key == Key.Space))
        {
            SetCurrentValue(IsDropDownOpenProperty, true);
            e.Handled = true;
        }
        else if (IsDropDownOpen && e.Key == Key.Escape)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            e.Handled = true;
        }
    }

    /// <summary>
    /// Largeur désirée : si le conteneur ne donne pas de largeur
    /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
    /// serait celle du texte choisi et le champ grandirait avec.
    /// On plafonne à MinWidth (200 par défaut) : le champ garde sa
    /// taille, comme un ComboBox classique dans une grille.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);

        if (double.IsInfinity(availableSize.Width))
        {
            size.Width = MinWidth;
        }
        return size;
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure du champ (c'est elle
        //   qui porte la lueur néon).
        // - "fieldButton" : le champ cliquable (texte + flèche),
        //   SANS effet -> reste net et lisible.
        // - "popup" : la liste déroulée (fenêtre flottante, ne prend
        //   pas de place dans la mise en page).
        FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
        rootGrid.Name = "fieldGrid";

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "glowBorder";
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

        // Bouton du champ : transparent, il couvre tout le champ.
        // (Le focus reste sur lui : c'est l'arrêt Tab du contrôle.)
        FrameworkElementFactory fieldButton = new(typeof(Controls.Button));
        fieldButton.Name = "fieldButton";
        fieldButton.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        fieldButton.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        fieldButton.SetValue(Controls.Control.TemplateProperty, BuildFieldButtonTemplate());

        // Contenu du bouton : [texte choisi | flèche ▼].
        // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
        FrameworkElementFactory contentGrid = new(typeof(Controls.Grid));
        contentGrid.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory colText = new(typeof(ColumnDefinition));
        colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colArrow = new(typeof(ColumnDefinition));
        colArrow.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        contentGrid.AppendChild(colText);
        contentGrid.AppendChild(colArrow);

        // Le texte affiché est posé en code (RefreshDisplayText) :
        // Placeholder ou texte de l'élément choisi.
        FrameworkElementFactory displayText = new(typeof(Controls.TextBlock));
        displayText.Name = "displayText";
        displayText.SetValue(Controls.Grid.ColumnProperty, 0);
        displayText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        displayText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

        FrameworkElementFactory arrow = new(typeof(Controls.TextBlock));
        arrow.SetValue(Controls.Grid.ColumnProperty, 1);
        arrow.SetValue(Controls.TextBlock.TextProperty, "▼");
        arrow.SetValue(Controls.TextBlock.FontSizeProperty, 10.0);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 2, 0));
        arrow.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

        contentGrid.AppendChild(displayText);
        contentGrid.AppendChild(arrow);
        fieldButton.AppendChild(contentGrid);

        rootGrid.AppendChild(border);
        rootGrid.AppendChild(fieldButton);

        // Champ éditable (IsEditable) : un vrai TextBox posé PAR-DESSUS
        // le bouton du champ, dans la zone du texte (il laisse la flèche
        // visible à droite). Caché par défaut (Collapsed) : c'est
        // RefreshEditable qui l'affiche quand IsEditable est vrai.
        // Il est dans la grille racine (pas dans le bouton) pour que le
        // clic et le clavier aillent vraiment au TextBox. La marge
        // (Padding + 22 px à droite pour la flèche) est posée en code.
        FrameworkElementFactory editBox = new(typeof(Controls.TextBox));
        editBox.Name = "editBox";
        editBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        editBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        editBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
        editBox.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        editBox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        editBox.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
        editBox.SetValue(Controls.Control.VerticalContentAlignmentProperty, VerticalAlignment.Center);
        editBox.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        editBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        editBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        // Watermark du mode éditable : le Placeholder s'affiche en gris
        // dans le champ de frappe tant qu'il est vide (comme le Watermark
        // du TextBoxCustom). Il est DERIÈRE le champ (ajouté avant) pour
        // que le texte tapé passe toujours dessus, et il ne capte pas
        // les clics : on clique « à travers » pour mettre le focus.
        FrameworkElementFactory editWatermark = new(typeof(Controls.TextBlock));
        editWatermark.Name = "editWatermark";
        editWatermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        editWatermark.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
        editWatermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
        editWatermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        editWatermark.SetValue(UIElement.OpacityProperty, 0.6);
        editWatermark.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Placeholder)) { RelativeSource = templatedParent });
        editWatermark.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(PlaceholderColor)) { RelativeSource = templatedParent });
        rootGrid.AppendChild(editWatermark);
        rootGrid.AppendChild(editBox);

        // La liste déroulée : une Popup (fenêtre flottante) avec un
        // ListBox dedans. StaysOpen=false : un clic ailleurs la ferme.
        // (Une Popup peut être enfant de la grille du template : elle
        // ne prend pas de place dans la mise en page, elle s'affiche
        // comme une fenêtre séparée.)
        FrameworkElementFactory popup = new(typeof(Popup));
        popup.Name = "popup";
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Popup.VerticalOffsetProperty, 2.0);
        popup.SetValue(Popup.StaysOpenProperty, false);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetBinding(
            Popup.WidthProperty,
            new WPF.Data.Binding(nameof(ActualWidth)) { RelativeSource = templatedParent });
        popup.SetBinding(
            Popup.IsOpenProperty,
            new WPF.Data.Binding(nameof(IsDropDownOpen))
            {
                RelativeSource = templatedParent,
                Mode = WPF.Data.BindingMode.TwoWay
            });

        FrameworkElementFactory dropBorder = new(typeof(Controls.Border));
        dropBorder.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.White);
        dropBorder.SetValue(Controls.Border.BorderBrushProperty, new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        dropBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
        dropBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        FrameworkElementFactory listBox = new(typeof(Controls.ListBox));
        listBox.Name = "listBox";
        listBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        listBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        listBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        listBox.SetBinding(
            Controls.ItemsControl.ItemsSourceProperty,
            new WPF.Data.Binding(nameof(ItemsSource)) { RelativeSource = templatedParent });
        listBox.SetBinding(
            Controls.ItemsControl.DisplayMemberPathProperty,
            new WPF.Data.Binding(nameof(DisplayMemberPath)) { RelativeSource = templatedParent });
        listBox.SetBinding(
            Selector.SelectedItemProperty,
            new WPF.Data.Binding(nameof(SelectedItem))
            {
                RelativeSource = templatedParent,
                Mode = WPF.Data.BindingMode.TwoWay
            });
        listBox.SetBinding(
            FrameworkElement.MaxHeightProperty,
            new WPF.Data.Binding(nameof(MaxDropDownHeight)) { RelativeSource = templatedParent });
        // Template de la liste (nouveau v37) : la ListBox WPF
        // d'origine, mais avec un ScrollViewerCustom dedans
        // (voir BuildDropDownListTemplate) au lieu de son
        // ScrollViewer par défaut — c'est lui qui porte la
        // scrollbar custom. Le reste (sélection, focus, clavier)
        // ne change pas : le style des lignes est toujours posé
        // en code dans OnApplyTemplate (BuildDropDownItemStyle).
        listBox.SetValue(Controls.Control.TemplateProperty, BuildDropDownListTemplate());

        dropBorder.AppendChild(listBox);
        popup.AppendChild(dropBorder);
        rootGrid.AppendChild(popup);

        Controls.ControlTemplate template = new(typeof(ComboBoxCustom));
        template.VisualTree = rootGrid;

        // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
        Trigger focusTrigger = new()
        {
            Property = UIElement.IsKeyboardFocusWithinProperty,
            Value = true
        };
        MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
        focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
        focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        focusTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = focusBinding
        });
        template.Triggers.Add(focusTrigger);

        // Liste déroulée : on garde la bordure de focus tant qu'elle
        // est ouverte (le focus est dans la Popup, donc
        // IsKeyboardFocusWithin ne le voit plus).
        Trigger openTrigger = new()
        {
            Property = IsDropDownOpenProperty,
            Value = true
        };
        MultiBinding openBinding = new() { Converter = new FirstNonNullBrushConverter() };
        openBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
        openBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        openTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = openBinding
        });
        template.Triggers.Add(openTrigger);

        // Désactivé : champ estompé.
        Trigger disabledTrigger = new()
        {
            Property = UIElement.IsEnabledProperty,
            Value = false
        };
        disabledTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            TargetName = "fieldGrid",
            Value = 0.5
        });
        template.Triggers.Add(disabledTrigger);

        return template;
    }

    /// <summary>
    /// Template de la ListBox de la liste déroulée (nouveau v37) :
    /// reprend le gabarit par défaut de la ListBox WPF (une bordure
    /// + un ScrollViewer + un ItemsPresenter), en remplaçant le
    /// ScrollViewer par un ScrollViewerCustom : c'est lui qui donne
    /// la scrollbar custom à la liste. Les 8 propriétés de
    /// scrollbar viennent de CE ComboBox-ci (Source = this) : la
    /// liste est dans un Popup, un FindAncestor ne traverserait pas
    /// sa frontière (même raison que les couleurs de sélection,
    /// voir BuildDropDownItemStyle). La bordure est invisible (fond
    /// transparent, pas de bordure — posés dans BuildTemplate) :
    /// le cadre visible de la liste reste dropBorder.
    ///
    /// Limites connues (documentées, pas des oublis) : le trigger
    /// IsGrouping du gabarit WPF d'origine n'est pas repris (une
    /// liste groupée s'affiche sans ses en-têtes de groupe) et le
    /// trigger IsEnabled non plus (le ComboBox désactivé est déjà
    /// estompé par son propre trigger, et la liste ne peut pas
    /// s'ouvrir quand le champ est désactivé).
    /// </summary>
    private Controls.ControlTemplate BuildDropDownListTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        // Coins arrondis (nouveau v38) : la bordure interne de la
        // liste suit le CornerRadius du ComboBox, comme le cadre
        // externe (dropBorder) — sinon le rectangle interieur a les
        // coins vifs en bas. Source = this : le TemplatedParent ici
        // est la ListBox, qui n'a pas de CornerRadius.
        border.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { Source = this });
        // Padding 1, comme le gabarit ListBox d'origine.
        border.SetValue(Controls.Border.PaddingProperty, new Thickness(1));
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);

        FrameworkElementFactory scroll = new(typeof(ScrollViewerCustom));
        scroll.SetValue(Controls.ScrollViewer.VerticalScrollBarVisibilityProperty,
            Controls.ScrollBarVisibility.Auto);
        scroll.SetValue(Controls.ScrollViewer.HorizontalScrollBarVisibilityProperty,
            Controls.ScrollBarVisibility.Auto);
        scroll.SetValue(Controls.ScrollViewer.CanContentScrollProperty, true);
        scroll.SetValue(FrameworkElement.FocusableProperty, false);
        scroll.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        scroll.SetBinding(
            Controls.ScrollViewer.PaddingProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarThumbBrushProperty,
            new WPF.Data.Binding(nameof(ScrollBarThumbBrush)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarTrackBrushProperty,
            new WPF.Data.Binding(nameof(ScrollBarTrackBrush)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarHoverBrushProperty,
            new WPF.Data.Binding(nameof(ScrollBarHoverBrush)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarPressedBrushProperty,
            new WPF.Data.Binding(nameof(ScrollBarPressedBrush)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarWidthProperty,
            new WPF.Data.Binding(nameof(ScrollBarWidth)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarCornerRadiusProperty,
            new WPF.Data.Binding(nameof(ScrollBarCornerRadius)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarOpacityProperty,
            new WPF.Data.Binding(nameof(ScrollBarOpacity)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ShowArrowButtonsProperty,
            new WPF.Data.Binding(nameof(ShowArrowButtons)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarTrackCornerRadiusProperty,
            new WPF.Data.Binding(nameof(ScrollBarTrackCornerRadius)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarArrowBackgroundProperty,
            new WPF.Data.Binding(nameof(ScrollBarArrowBackground)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarArrowHoverBackgroundProperty,
            new WPF.Data.Binding(nameof(ScrollBarArrowHoverBackground)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarArrowForegroundProperty,
            new WPF.Data.Binding(nameof(ScrollBarArrowForeground)) { Source = this });

        FrameworkElementFactory presenter = new(typeof(Controls.ItemsPresenter));
        presenter.SetBinding(
            UIElement.SnapsToDevicePixelsProperty,
            new WPF.Data.Binding(nameof(SnapsToDevicePixels)) { RelativeSource = templatedParent });

        scroll.AppendChild(presenter);
        border.AppendChild(scroll);

        Controls.ControlTemplate template = new(typeof(Controls.ListBox));
        template.VisualTree = border;

        return template;
    }

    /// <summary>
    /// Template du bouton du champ : fond transparent, léger voile
    /// blanc au survol (comme le bouton œil). Le contenu (texte +
    /// flèche) est affiché par le ContentPresenter.
    /// </summary>
    private Controls.ControlTemplate BuildFieldButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "fieldButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
        // Coins arrondis (nouveau v38) : la bordure interne du champ
        // suit le CornerRadius du contrôle — sinon le voile de survol
        // (trigger ci-dessous) reste un rectangle aux coins vifs dans
        // un champ arrondi. Source = this : le TemplatedParent de ce
        // template est le Button du champ, qui n'a pas de CornerRadius.
        // (Methode passee en instance pour ce binding.)
        border.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { Source = this });

        // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
        // ComboBoxCustom n'a pas de propriété Content (c'est le Button,
        // le TemplatedParent de ce template, qui l'a).
        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content")
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);

        border.AppendChild(presenter);

        Controls.ControlTemplate template = new(typeof(Controls.Button));
        template.VisualTree = border;

        // Survol : léger voile gris (visible sur fond clair : le champ est blanc par défaut).
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "fieldButtonBorder",
            Value = new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
        });
        template.Triggers.Add(hoverTrigger);

        return template;
    }

    #endregion
}
