// CustomObjectWPF — SegmentedControlCustom

using Microsoft.Win32;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Contrôle segmenté : des boutons collés, un seul actif à la fois
/// (ex. : Jour / Semaine / Mois, Tous / Actifs / Archivés, S / M / L).
/// Le segment actif prend SelectedBackground (cyan par défaut), les
/// autres gardent Background (blanc par défaut). Clic = sélection,
/// flèches / Début / Fin au clavier.
/// Les segments se partagent la largeur (ou la hauteur, en vertical)
/// à parts égales — comme le contrôle segmenté d'iOS.
/// Les items viennent de ItemsSource (tableau, List, ObservableCollection…)
/// ou d'enfants écrits directement en XAML (Items) :
///   &lt;custom:SegmentedControlCustom&gt;
///       &lt;sys:String&gt;Jour&lt;/sys:String&gt;
///       &lt;sys:String&gt;Semaine&lt;/sys:String&gt;
///       &lt;sys:String&gt;Mois&lt;/sys:String&gt;
///   &lt;/custom:SegmentedControlCustom&gt;
/// (avec xmlns:sys="clr-namespace:System;assembly=mscorlib" sur la fenêtre).
/// En code : seg.SelectedIndex = 1; object choix = seg.SelectedItem;
/// seg.SelectionChanged += (s, e) => { /* e.AddedItems[0] = le nouveau choix */ };
///
/// Classe de base (RA4.1) : Control. WPF n'a pas de contrôle segmenté
/// (pas de SegmentedControl, et un StackPanel de RadioButton n'a ni le
/// look collé ni les coins extérieurs arrondis) : rien d'hérité ne fait
/// le travail, donc on part de Control et on construit les segments en
/// code, comme RatingCustom construit ses étoiles.
/// Le clavier (flèches, Début, Fin) est géré ici : la base Control ne
/// touche pas aux flèches, donc pas de double déplacement (RA4.3).
///
/// NOTE — sélection posée avant les items (RA6.1) : en XAML, les
/// attributs sont appliqués AVANT les enfants, donc SelectedIndex="1"
/// ou SelectedItem="Semaine" arrive quand la liste est encore vide.
/// La demande n'est pas perdue : elle est gardée dans le DP et appliquée
/// dès que les items arrivent (RebuildItems). De même, SelectedItem
/// posé en code avant ItemsSource est résolu quand ItemsSource arrive.
/// Un SelectedItem qui n'existe pas dans la liste, une fois les items
/// connus, remet SelectedItem à null et SelectedIndex à -1.
///
/// NOTE — ce que le contrôle n'a volontairement PAS (RA4.5.a) :
/// pas de Watermark (rien à saisir, un texte d'aide n'aurait aucun
/// sens) ; pas de IsReadOnly (la sélection n'est pas une saisie —
/// IsEnabled="False" suffit pour figer le contrôle) ; pas de
/// PressedBackground (le clic sélectionne immédiatement, un fond
/// « pressé » ne serait visible qu'un instant — le segment sélectionné
/// montre déjà l'état) ; pas de SegmentPadding propre : le Padding
/// hérité de Control sert de marge intérieure à chaque segment (RA4.1),
/// et FontSize est aussi hérité (il s'applique au texte des segments) ;
/// pas de FocusedBorderBrush : il n'y a pas de champ à entourer au
/// focus (le focus clavier n'a pas de visuel propre pour l'instant —
/// question ouverte, voir API.md).
/// Le Néon, lui, est présent : la lueur entoure le groupe entier, sur
/// la couche de fond derrière les segments (RA8.1 / RA8.2 : jamais sur
/// le contrôle entier, sinon le texte des segments devient flou).
/// </summary>
[ContentProperty(nameof(Items))]
public class SegmentedControlCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// La liste des segments : un tableau, une List, une
    /// ObservableCollection… chaque élément devient un segment (chaîne
    /// ou objet — avec DisplayMemberPath, on choisit la propriété à
    /// afficher). Défaut : null = on utilise Items (les enfants XAML).
    /// Changer la liste reconstruit les segments ; si l'élément choisi
    /// n'y est plus, la sélection tombe à -1 (et l'événement
    /// SelectionChanged est levé).
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(
            nameof(ItemsSource),
            typeof(IEnumerable),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnItemsSourceChanged));

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControlCustom control) control.OnItemsSourceChangedInternal(e.OldValue as IEnumerable, e.NewValue as IEnumerable);
    }

    /// <summary>
    /// L'élément choisi (null = aucun). Bindable dans les deux sens.
    /// Poser un élément qui n'est pas dans la liste remet SelectedItem
    /// à null et SelectedIndex à -1 (une fois les items connus).
    /// </summary>
    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(
            nameof(SelectedItem),
            typeof(object),
            typeof(SegmentedControlCustom),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedItemChanged));

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControlCustom control) control.OnSelectedItemChangedInternal();
    }

    /// <summary>
    /// L'index du segment choisi (0 = le premier). Défaut : -1 = aucun
    /// segment actif. Bindable dans les deux sens. Une valeur hors
    /// bornes est bornée (-1..nombre de segments - 1).
    /// </summary>
    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(
            nameof(SelectedIndex),
            typeof(int),
            typeof(SegmentedControlCustom),
            new FrameworkPropertyMetadata(
                -1,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedIndexChanged));

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControlCustom control) control.OnSelectedIndexChangedInternal((int)e.NewValue);
    }

    /// <summary>
    /// La propriété à afficher pour chaque élément (comme ComboBoxCustom,
    /// RA2.3 : propriété de base de WPF, importante au fonctionnement).
    /// Défaut : null = ToString() de l'élément. Ex. : avec une liste
    /// d'objets Categorie (propriété Nom), DisplayMemberPath="Nom"
    /// affiche « Documents » au lieu de « Vitrine.Categorie ».
    /// </summary>
    public static readonly DependencyProperty DisplayMemberPathProperty =
        DependencyProperty.Register(
            nameof(DisplayMemberPath),
            typeof(string),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnDisplayChanged));

    private static void OnDisplayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControlCustom control) control.RebuildSegments();
    }

    /// <summary>
    /// Fond du segment actif. Défaut : null = cyan #FF00D1FF (RA5.7),
    /// via FirstNonNullBrushConverter (RA5.1 : le défaut reste null,
    /// la retombée vit dans la résolution — un Style peut donc
    /// toujours poser SelectedBackground).
    /// </summary>
    public static readonly DependencyProperty SelectedBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedBackground),
            typeof(Brush),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnBrushChanged));

    /// <summary>
    /// Texte du segment actif. Défaut : null = noir, via
    /// FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty SelectedForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedForeground),
            typeof(Brush),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnBrushChanged));

    /// <summary>
    /// Fond d'un segment au survol (les segments non actifs seulement).
    /// Défaut : null = pas de changement au survol (le segment garde
    /// Background), comme HoverBackground / PressedBackground du
    /// ButtonCustom (RA5.1 : un défaut neutre qui ne force rien).
    /// </summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HoverBackground),
            typeof(Brush),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnBrushChanged));

    private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControlCustom control) control.RefreshSelection();
    }

    /// <summary>
    /// Coins arrondis du groupe (les coins EXTÉRIEURS seulement : les
    /// coins intérieurs des segments restent carrés quand ils sont
    /// collés). Défaut : 10, comme les champs (TextBox / ComboBox).
    /// Avec SegmentSpacing &gt; 0, chaque segment reprend le
    /// CornerRadius complet (ils sont séparés).
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(new CornerRadius(10), OnLayoutChanged));

    /// <summary>
    /// L'espacement entre deux segments, en px. Défaut : 0 = collés
    /// (le look segmenté classique, avec un séparateur fin de 1 px
    /// entre deux segments). Au-dessus de 0, les segments sont
    /// séparés et reprennent chacun le CornerRadius complet.
    /// </summary>
    public static readonly DependencyProperty SegmentSpacingProperty =
        DependencyProperty.Register(
            nameof(SegmentSpacing),
            typeof(double),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(0.0, OnLayoutChanged));

    /// <summary>
    /// Le sens des segments : Horizontal (défaut, côte à côte) ou
    /// Vertical (empilés). En vertical, les flèches Haut / Bas
    /// naviguent (les flèches Gauche / Droite aussi).
    /// </summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(Orientation.Horizontal, OnLayoutChanged));

    private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControlCustom control) control.RebuildSegments();
    }

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(SegmentedControlCustom),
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
            typeof(SegmentedControlCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControlCustom control) control.RefreshNeon();
    }

    #endregion

    #region Événement SelectionChanged

    /// <summary>
    /// Se déclenche quand la sélection change (clic, clavier, ou code),
    /// avec l'ancien et le nouveau choix (e.RemovedItems[0] /
    /// e.AddedItems[0] — une liste vide quand il n'y en a pas, ex. :
    /// la sélection passe de « rien » à « Semaine »).
    /// C'est l'événement standard de WPF (le même que ListBox /
    /// ComboBox), donc la signature du handler est la même :
    ///   SelectionChanged="MonSeg_SelectionChanged"
    ///   private void MonSeg_SelectionChanged(object sender, SelectionChangedEventArgs e)
    ///   {
    ///       if (e.AddedItems.Count == 0) return;
    ///       string choix = (string)e.AddedItems[0];
    ///   }
    /// Attention (RA6.1) : l'événement peut se déclencher pendant le
    /// parsing du XAML (sélection posée en XAML avant que les items
    /// existent) — le handler doit vérifier que les contrôles qu'il
    /// touche existent (null check), comme RatingDemo_ValueChanged.
    /// </summary>
    public event SelectionChangedEventHandler SelectionChanged
    {
        add => AddHandler(Selector.SelectionChangedEvent, value);
        remove => RemoveHandler(Selector.SelectionChangedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>
    /// Les segments écrits directement en XAML (enfants du contrôle).
    /// Ignorés quand ItemsSource est posé (c'est ItemsSource qui gagne).
    /// Chaque enfant devient un segment (chaîne ou objet).
    /// </summary>
    public ObservableCollection<object> Items { get; }

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public string? DisplayMemberPath
    {
        get => (string?)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public Brush? SelectedBackground
    {
        get => (Brush?)GetValue(SelectedBackgroundProperty);
        set => SetValue(SelectedBackgroundProperty, value);
    }

    public Brush? SelectedForeground
    {
        get => (Brush?)GetValue(SelectedForegroundProperty);
        set => SetValue(SelectedForegroundProperty, value);
    }

    public Brush? HoverBackground
    {
        get => (Brush?)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public double SegmentSpacing
    {
        get => (double)GetValue(SegmentSpacingProperty);
        set => SetValue(SegmentSpacingProperty, value);
    }

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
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

    #endregion

    #region Constructeur

    public SegmentedControlCustom()
    {
        Template = BuildTemplate();
        // Clavier : le contrôle doit pouvoir prendre le focus pour que
        // les flèches marchent après un clic (le clic donne aussi le
        // focus, voir le handler). Assignation directe : c'est un
        // comportement, aucun Style n'est censé le définir (RA5.5).
        Focusable = true;
        // Thème blanc par défaut (RA5.7) : fond blanc + texte noir.
        // Posés avec SetValue (valeur locale) : SetCurrentValue perd
        // contre l'héritage pour Foreground (RA5.4). Un attribut en
        // XAML reprend le dessus ; un Setter de Style, non — même
        // compromis que RadioButtonCustom.
        SetValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        // Bordure grise par défaut + épaisseur 1 (RA5.7) : sans ça, le
        // groupe serait invisible (BorderBrush = null et
        // BorderThickness = 0 par défaut sur Control). Posés avec
        // SetCurrentValue pour qu'un Style ou un attribut en XAML
        // reprenne le dessus.
        SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        // Marge intérieure de chaque segment (le Padding hérité sert
        // ici, RA4.1 — pas de SegmentPadding propre) et hauteur de
        // base 32 (RA5.7). SetCurrentValue : un Style peut les poser.
        SetCurrentValue(PaddingProperty, new Thickness(12, 6, 12, 6));
        SetCurrentValue(MinHeightProperty, 32.0);

        Items = new ObservableCollection<object>();
        Items.CollectionChanged += OnItemsCollectionChanged;

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Items : liste effective + sélection

    // La liste effective : ItemsSource si elle est posée, sinon Items
    // (les enfants XAML). Reconstruite à chaque changement de source.
    private readonly List<object?> _items = new();
    private bool _isSyncing;

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Les enfants XAML ne comptent que si ItemsSource n'est pas posée.
        if (ItemsSource == null) RebuildItems();
    }

    private void OnItemsSourceChangedInternal(IEnumerable? oldSource, IEnumerable? newSource)
    {
        if (oldSource is INotifyCollectionChanged oldObservable)
            oldObservable.CollectionChanged -= OnItemsSourceCollectionChanged;
        if (newSource is INotifyCollectionChanged newObservable)
            newObservable.CollectionChanged += OnItemsSourceCollectionChanged;
        RebuildItems();
    }

    private void OnItemsSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildItems();
    }

    private void OnSelectedItemChangedInternal()
    {
        if (_isSyncing) return;
        // Items pas encore là (sélection posée en XAML avant les
        // enfants, RA6.1) : on garde la valeur, RebuildItems la
        // résoudra quand les items arriveront.
        if (_items.Count == 0) return;
        SetSelection(IndexOfItem(SelectedItem));
    }

    private void OnSelectedIndexChangedInternal(int newIndex)
    {
        if (_isSyncing)
        {
            RefreshSelection();
            return;
        }
        SetSelection(newIndex);
    }

    private int IndexOfItem(object? item)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (Equals(_items[i], item)) return i;
        }
        return -1;
    }

    // Reconstruit la liste effective + les segments, puis applique (ou
    // préserve) la sélection. Appelée au OnApplyTemplate, quand
    // ItemsSource / Items change, et quand la collection observable
    // change (ajout / retrait d'un élément).
    private void RebuildItems()
    {
        int ancienNombre = _items.Count;
        _items.Clear();
        if (ItemsSource != null)
        {
            foreach (object? item in ItemsSource) _items.Add(item);
        }
        else
        {
            foreach (object item in Items) _items.Add(item);
        }

        RebuildSegments();

        // La liste vient de se vider (elle avait des items avant) :
        // la sélection ne peut plus exister — on l'efface et on lève
        // l'événement (le choix passe à « rien »). Si la liste n'a
        // jamais eu d'items, on ne touche à rien : une sélection posée
        // en XAML avant les items reste en attente (voir la NOTE en
        // tête de fichier).
        if (_items.Count == 0 && ancienNombre > 0)
        {
            object? ancienChoix = SelectedItem;
            int ancienIndex = SelectedIndex;
            if (ancienChoix != null || ancienIndex != -1)
            {
                _isSyncing = true;
                try
                {
                    SelectedIndex = -1;
                    SelectedItem = null;
                }
                finally
                {
                    _isSyncing = false;
                }
                RefreshSelection();
                RaiseEvent(new SelectionChangedEventArgs(
                    Selector.SelectionChangedEvent,
                    ancienChoix == null ? new List<object>() : new List<object> { ancienChoix },
                    new List<object>()));
            }
            return;
        }

        // Appliquer la sélection demandée : SelectedItem d'abord (il
        // est plus précis qu'un index quand la liste a changé), sinon
        // l'index demandé (qui a pu être posé en XAML avant que les
        // items existent). Un élément introuvable tombe à -1 et remet
        // SelectedItem à null.
        if (SelectedItem != null)
        {
            SetSelection(IndexOfItem(SelectedItem));
        }
        else
        {
            SetSelection(SelectedIndex);
        }
    }

    // Le seul endroit qui change la sélection : borne l'index, met à
    // jour SelectedIndex + SelectedItem ensemble (le drapeau _isSyncing
    // évite que leurs callbacks se relancent en boucle), rafraîchit
    // les segments et lève SelectionChanged une seule fois — sauf si
    // rien n'a vraiment changé (même index ET même élément).
    // Si la liste est vide, on ne touche à rien : la demande reste
    // dans le DP et sera appliquée quand les items arriveront.
    private void SetSelection(int index)
    {
        int count = _items.Count;
        if (count == 0) return;

        int clamped = Math.Clamp(index, -1, count - 1);
        int oldIndex = SelectedIndex;
        object? oldItem = SelectedItem;
        object? newItem = clamped < 0 ? null : _items[clamped];

        if (clamped == oldIndex && Equals(oldItem, newItem))
        {
            RefreshSelection();
            return;
        }

        _isSyncing = true;
        try
        {
            SelectedIndex = clamped;
            SelectedItem = newItem;
        }
        finally
        {
            _isSyncing = false;
        }

        RefreshSelection();

        if (!Equals(oldItem, newItem))
        {
            RaiseEvent(new SelectionChangedEventArgs(
                Selector.SelectionChangedEvent,
                oldItem == null ? new List<object>() : new List<object> { oldItem },
                newItem == null ? new List<object>() : new List<object> { newItem }));
        }
    }

    #endregion

    #region Néon (lueur sur le groupe, texte net)

    // La lueur est appliquée sur la bordure de fond ("groupBorder"),
    // PAS sur le contrôle entier (RA8.1 / RA8.2 : un effet sur le
    // contrôle entier désactive ClearType et floute le texte des
    // segments — la bordure est derrière les segments, le texte reste
    // net).
    private Border? _groupBorder;
    private Grid? _segmentsPanel;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _groupBorder = Template.FindName("groupBorder", this) as Border;
        _segmentsPanel = Template.FindName("segmentsPanel", this) as Grid;

        RefreshNeon();
        // État visuel initial à partir des valeurs actuelles (RA6.2) :
        // Items / SelectedIndex / SelectedItem ont pu être posés en
        // XAML avant que le template existe.
        RebuildItems();
    }

    // FontSize / Padding / BorderBrush / BorderThickness sont hérités
    // de Control (pas de callback possible) : on passe par
    // OnPropertyChanged pour reconstruire les segments quand ils
    // changent (texte, marge intérieure, séparateurs).
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == FontSizeProperty || e.Property == PaddingProperty
            || e.Property == BorderBrushProperty || e.Property == BorderThicknessProperty)
            RebuildSegments();
    }

    private void RefreshNeon()
    {
        if (_groupBorder != null)
        {
            NeonHelper.ApplyEffect(_groupBorder, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : fond Transparent (pas null) pour que toute sa
        // surface reçoive les clics (RA7.1) — une grille sans fond ne
        // capte pas la souris dans ses zones vides (les espacements
        // entre segments, quand SegmentSpacing > 0).
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "rootGrid";
        grid.SetValue(Controls.Grid.BackgroundProperty, Media.Brushes.Transparent);

        // Bordure de fond du groupe : c'est elle qui peint le fond,
        // la bordure extérieure et les coins — et c'est elle qui porte
        // le Néon (derrière les segments, texte net, RA8.1).
        FrameworkElementFactory groupBorder = new(typeof(Controls.Border));
        groupBorder.Name = "groupBorder";
        groupBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        groupBorder.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        groupBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        groupBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        // Panneau des segments : rempli en code (RebuildSegments), pas
        // en XAML — le nombre de segments dépend des items, qui changent.
        FrameworkElementFactory segmentsPanel = new(typeof(Controls.Grid));
        segmentsPanel.Name = "segmentsPanel";

        grid.AppendChild(groupBorder);
        grid.AppendChild(segmentsPanel);

        Controls.ControlTemplate template = new(typeof(SegmentedControlCustom));
        template.VisualTree = grid;

        // Désactivé : contrôle estompé (comme RadioButtonCustom).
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

    #region Segments : construction + sélection

    // Les segments construits en code (un Border + un TextBlock par
    // item). Le Border capte le clic sur toute sa surface (RA7.1 :
    // pas de zone morte entre le texte et le bord du segment).
    private readonly List<Border> _segmentBorders = new();
    private readonly List<TextBlock> _segmentTexts = new();
    private int _hoverIndex = -1;

    // Premier pinceau non nul (RA5.1) : la propriété, sinon la
    // retombée neutre. Le convertisseur est sans état, une seule
    // instance suffit.
    private static readonly FirstNonNullBrushConverter FirstNonNullConverter = new();

    private static Brush ResolveBrush(params object?[] values)
    {
        object result = FirstNonNullConverter.Convert(
            values!, typeof(Brush), null!, CultureInfo.InvariantCulture);
        if (result is Brush brush) return brush;
        return Media.Brushes.Gray; // ne doit pas arriver (chaque chaîne finit par un pinceau)
    }

    private Brush EffectiveBackground() =>
        ResolveBrush(Background, Media.Brushes.White);

    private Brush EffectiveForeground() =>
        ResolveBrush(Foreground, Media.Brushes.Black);

    private Brush EffectiveSelectedBackground() =>
        ResolveBrush(SelectedBackground,
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00D1FF")));

    private Brush EffectiveSelectedForeground() =>
        ResolveBrush(SelectedForeground, Media.Brushes.Black);

    /// <summary>
    /// Texte à afficher pour un élément : la propriété DisplayMemberPath
    /// si elle est définie, sinon ToString() (même pattern que
    /// ComboBoxCustom).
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

    // Les coins d'un segment : les coins EXTÉRIEURS du groupe gardent
    // le CornerRadius, les coins intérieurs restent carrés quand les
    // segments sont collés (SegmentSpacing = 0). Avec un espacement,
    // chaque segment est séparé : il reprend le CornerRadius complet.
    private CornerRadius SegmentCornerRadius(int index, int count)
    {
        CornerRadius rayon = CornerRadius;
        if (SegmentSpacing > 0 || count == 1) return rayon;

        if (Orientation == Orientation.Horizontal)
        {
            if (index == 0) return new CornerRadius(rayon.TopLeft, 0, 0, rayon.BottomLeft);
            if (index == count - 1) return new CornerRadius(0, rayon.TopRight, rayon.BottomRight, 0);
            return new CornerRadius(0);
        }

        if (index == 0) return new CornerRadius(rayon.TopLeft, rayon.TopRight, 0, 0);
        if (index == count - 1) return new CornerRadius(0, 0, rayon.BottomRight, rayon.BottomLeft);
        return new CornerRadius(0);
    }

    // Reconstruit les segments (nombre, texte, coins, séparateurs).
    // Appelée au OnApplyTemplate et quand Items / DisplayMemberPath /
    // CornerRadius / SegmentSpacing / Orientation / FontSize / Padding
    // / BorderBrush / BorderThickness change.
    private void RebuildSegments()
    {
        if (_segmentsPanel == null) return;

        _segmentsPanel.Children.Clear();
        _segmentsPanel.ColumnDefinitions.Clear();
        _segmentsPanel.RowDefinitions.Clear();
        _segmentBorders.Clear();
        _segmentTexts.Clear();
        _hoverIndex = -1;

        int count = _items.Count;
        if (count == 0) return;

        bool horizontal = Orientation == Orientation.Horizontal;
        double espacement = Math.Max(0.0, SegmentSpacing);

        // Les segments se partagent la place à parts égales (colonnes
        // / lignes en étoiles) : « Jour / Semaine / Mois » fait trois
        // segments de même largeur, même si les mots n'ont pas la même
        // longueur.
        for (int i = 0; i < count; i++)
        {
            if (horizontal)
            {
                _segmentsPanel.ColumnDefinitions.Add(new ColumnDefinition
                {
                    Width = new GridLength(1, GridUnitType.Star)
                });
            }
            else
            {
                _segmentsPanel.RowDefinitions.Add(new RowDefinition
                {
                    Height = new GridLength(1, GridUnitType.Star)
                });
            }
        }

        for (int i = 0; i < count; i++)
        {
            Border segment = new()
            {
                CornerRadius = SegmentCornerRadius(i, count),
                // Espacement après le segment, sauf après le dernier.
                Margin = horizontal
                    ? new Thickness(0, 0, i < count - 1 ? espacement : 0, 0)
                    : new Thickness(0, 0, 0, i < count - 1 ? espacement : 0),
                Cursor = Cursors.Hand
            };

            // Séparateur fin (1 px, couleur de la bordure du groupe)
            // entre deux segments collés — sans lui, les segments non
            // sélectionnés (même fond blanc) ne feraient plus qu'un
            // seul bloc. Pas de séparateur quand ils sont espacés.
            if (espacement <= 0 && i < count - 1)
            {
                segment.BorderBrush = BorderBrush;
                segment.BorderThickness = horizontal
                    ? new Thickness(0, 0, 1, 0)
                    : new Thickness(0, 0, 0, 1);
            }

            TextBlock texte = new()
            {
                Text = GetDisplayText(_items[i]),
                HorizontalAlignment = WPF.HorizontalAlignment.Center,
                VerticalAlignment = WPF.VerticalAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
                Padding = Padding,
                FontSize = FontSize
            };
            segment.Child = texte;

            int index = i; // capture pour les handlers
            segment.MouseLeftButtonDown += (s, e) =>
            {
                if (!IsEnabled) return;
                // Le focus au clic (RA7.2) : les flèches marchent tout
                // de suite après, sans Tab d'abord.
                Focus();
                SetSelection(index);
                e.Handled = true;
            };
            segment.MouseEnter += (s, e) =>
            {
                if (!IsEnabled) return;
                _hoverIndex = index;
                RefreshSelection();
            };
            segment.MouseLeave += (s, e) =>
            {
                if (_hoverIndex == index) _hoverIndex = -1;
                RefreshSelection();
            };

            if (horizontal) Grid.SetColumn(segment, i);
            else Grid.SetRow(segment, i);

            _segmentsPanel.Children.Add(segment);
            _segmentBorders.Add(segment);
            _segmentTexts.Add(texte);
        }

        RefreshSelection();
    }

    // Recalcule le fond / texte de chaque segment selon la sélection
    // (et le survol). Appelée à chaque changement de sélection, de
    // couleurs, de survol et de template.
    private void RefreshSelection()
    {
        // Template pas encore appliqué (sélection posée en XAML pendant
        // le parsing, RA6.1 / RA6.4) : rien à peindre pour l'instant,
        // RebuildSegments au OnApplyTemplate s'en occupera.
        if (_segmentBorders.Count == 0) return;

        Brush fond = EffectiveBackground();
        Brush texte = EffectiveForeground();
        Brush fondSelectionne = EffectiveSelectedBackground();
        Brush texteSelectionne = EffectiveSelectedForeground();
        Brush? fondSurvol = HoverBackground; // null = pas de changement au survol

        for (int i = 0; i < _segmentBorders.Count; i++)
        {
            bool selectionne = i == SelectedIndex;
            bool survole = i == _hoverIndex;
            _segmentBorders[i].Background = selectionne
                ? fondSelectionne
                : (survole && fondSurvol != null ? fondSurvol : fond);
            _segmentTexts[i].Foreground = selectionne ? texteSelectionne : texte;
        }
    }

    #endregion

    #region Clavier : flèches, Début, Fin (la base ne les gère pas, RA4.3)

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!IsEnabled || _items.Count == 0)
        {
            base.OnKeyDown(e);
            return;
        }

        int count = _items.Count;
        int courant = SelectedIndex;
        switch (e.Key)
        {
            case Key.Left:
            case Key.Up:
                // Rien de choisi : on part du dernier ; au premier, on reste.
                SetSelection(courant < 0 ? count - 1 : Math.Max(0, courant - 1));
                e.Handled = true;
                break;
            case Key.Right:
            case Key.Down:
                // Rien de choisi : on part du premier ; au dernier, on reste.
                SetSelection(courant < 0 ? 0 : Math.Min(count - 1, courant + 1));
                e.Handled = true;
                break;
            case Key.Home:
                SetSelection(0);
                e.Handled = true;
                break;
            case Key.End:
                SetSelection(count - 1);
                e.Handled = true;
                break;
            default:
                base.OnKeyDown(e);
                break;
        }
    }

    #endregion
}
