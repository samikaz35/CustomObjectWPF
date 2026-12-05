// CustomObjectWPF — ComboBoxCustom

using Microsoft.Win32;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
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
/// Liste déroulante dans le style de la librairie : un champ qui montre
/// la valeur choisie (ou le Placeholder si rien n'est choisi), une
/// flèche ▼, et une liste qui se déroule en dessous (Popup).
/// ItemsSource = la liste, DisplayMemberPath = la propriété à afficher
/// (sinon ToString()). La sélection se pilote de trois façons
/// synchronisées (nouveau v56, comme le Selector de WPF) :
/// SelectedItem (l'élément), SelectedIndex (sa position, -1 = rien)
/// et SelectedValue + SelectedValuePath (une valeur extraite de
/// l'élément, ex. son Id). Les trois sont bindables dans les deux sens
/// par défaut (BindsTwoWayByDefault) et restent toujours d'accord :
/// poser l'une met les deux autres à jour, et SelectionChanged est
/// levé une seule fois par changement effectif de sélection —
/// y compris quand seul l'index change entre deux éléments
/// égaux (doublons, v57 C19, comme le Selector de WPF).
/// La liste se ferme sur un clic sur un élément, sur Entrée/Échap,
/// ou sur un clic ailleurs (Popup StaysOpen=false).
///
/// Classe de base (RA4.1) : Control, pas Selector — le ComboBox de WPF
/// hérite de Selector, mais ici la liste est un vrai ListBox WPF caché
/// dans le Popup du template, et la sélection vit dans ce contrôle-ci
/// (synchronisation centrale unique, voir SyncSelection). Le ListBox
/// interne ne fait qu'afficher et capter le clic / les flèches.
///
/// NOTE — sélection posée avant les items (RA6.1) : SelectedItem,
/// SelectedIndex ou SelectedValue posés en XAML (ou par Binding) avant
/// que ItemsSource arrive ne sont pas perdus : la demande est gardée
/// en attente et appliquée dès que les items sont matérialisés. Si la
/// demande ne correspond à rien dans la liste arrivée, la sélection
/// est effacée (précédent WPF).
///
/// Hors limites : effacer, pas borner (décision v57, point 5.9).
/// Un SelectedIndex hors limites ou un SelectedValue sans
/// correspondance EFFACE la sélection (SelectedIndex = -1),
/// comme le Selector de WPF. SegmentedControlCustom fait le
/// contraire : il BORNE (clamp) l'index au segment le plus
/// proche, parce qu'un segmented a toujours un segment actif
/// quand il a des items. Les deux gardent leur précédent WPF ;
/// la différence est voulue, pas un oubli d'harmonisation.
///
/// Template en XAML (Model/ComboBoxCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59 lot 4B) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous). Deux sous-templates restent en code, posés
/// dans OnApplyTemplate et documentés dans le XAML : le
/// template de la liste déroulée (BuildDropDownListTemplate,
/// bindings Source = ce contrôle pour CornerRadius et les 12
/// propriétés ScrollBar*, la liste vivant dans un Popup) et
/// le style des lignes (BuildDropDownItemStyle, couleurs de
/// sélection).
///
/// Vue dédiée (v59, lot 4B) : la liste déroulée affiche une
/// ListCollectionView propre au contrôle, posée sur le cache
/// stable des items — jamais la vue par défaut de la source
/// de l'hôte. Le filtre du mode éditable ne touche donc ni
/// les autres contrôles bindés sur la même collection ni un
/// filtre posé par l'hôte sur sa vue par défaut. Conséquence
/// assumée : l'ordre du dropdown suit l'ordre de la source ;
/// le tri ou le filtre de la vue par défaut de l'hôte ne
/// s'applique plus au dropdown (SelectedIndex reste un index
/// dans la source, inchangé).
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_FieldButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_FieldButtonBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_DisplayText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_EditBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_EditWatermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_Popup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_ListBox", Type = typeof(ListBox))]
public class ComboBoxCustom : Control
{
    // v59 : le template vit en XAML (Model/ComboBoxCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ComboBoxCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static ComboBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ComboBoxCustom),
            new FrameworkPropertyMetadata(typeof(ComboBoxCustom)));
    }

    #region Dependency Properties

    /// <summary>
    /// La liste des éléments à proposer (tableau, List,
    /// ObservableCollection…). Remplacer la liste garde la sélection
    /// si l'élément choisi y est encore (SelectedIndex est recalculé),
    /// sinon la sélection est effacée et SelectionChanged est levé.
    /// Une ObservableCollection est suivie : ajouter l'élément choisi
    /// synchronise son index, le retirer efface la sélection.
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(
            nameof(ItemsSource),
            typeof(System.Collections.IEnumerable),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>
    /// L'élément choisi (null = rien). Bindable dans les deux sens par
    /// défaut (BindsTwoWayByDefault, v56 — avant, la doc le promettait
    /// mais le Binding restait OneWay en silence). Poser un élément
    /// absent de la liste le garde comme choix avec SelectedIndex = -1
    /// (précédent WPF) : si l'élément arrive plus tard dans la liste,
    /// l'index se synchronise tout seul. Remplacer ItemsSource par une
    /// liste qui ne contient pas l'élément, par contre, efface la
    /// sélection.
    /// En XAML : SelectedItem="{Binding GenreChoisi}".
    /// En code : combo.SelectedItem = genres[1];
    /// </summary>
    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(
            nameof(SelectedItem),
            typeof(object),
            typeof(ComboBoxCustom),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedItemChanged));

    /// <summary>
    /// La position de l'élément choisi dans ItemsSource (0 = le
    /// premier), -1 = rien de choisi (défaut). Bindable dans les deux
    /// sens par défaut (nouveau v56). Poser un index valide choisit
    /// l'élément à cette position ; poser -1 ou un index hors limites
    /// efface la sélection et l'index effectif redevient -1 (précédent
    /// WPF Selector). Quand SelectedItem change (clic, code, Binding),
    /// l'index est recalculé (-1 si l'élément n'est pas dans la liste).
    /// L'index compte les éléments de ItemsSource au complet (le filtre
    /// du mode éditable ne le décale pas). Hors limites = sélection
    /// effacée (pas bornée au plus proche comme SegmentedControlCustom :
    /// voir le résumé de la classe, décision v57 point 5.9).
    /// En XAML : SelectedIndex="{Binding GenreIndex}".
    /// En code : combo.SelectedIndex = 0; // premier élément
    /// </summary>
    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(
            nameof(SelectedIndex),
            typeof(int),
            typeof(ComboBoxCustom),
            new FrameworkPropertyMetadata(
                -1,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedIndexChanged));

    /// <summary>
    /// La valeur de l'élément choisi, extraite par SelectedValuePath
    /// (ex. l'Id d'une catégorie). Bindable dans les deux sens par
    /// défaut (nouveau v56). Lecture : la valeur du chemin sur
    /// SelectedItem (l'élément lui-même si SelectedValuePath est vide,
    /// null si rien n'est choisi). Écriture : le premier élément dont
    /// la valeur de chemin égale la valeur posée (Equals) devient le
    /// choix ; si aucun élément ne correspond, la sélection est
    /// effacée (précédent WPF Selector). Poser null efface aussi.
    /// Attention aux types : la comparaison est un Equals strict, donc
    /// un Id int ne matche pas la chaîne "3" — lier un int à un int.
    /// En XAML : SelectedValuePath="Id" SelectedValue="{Binding GenreId}".
    /// En code : combo.SelectedValue = 20;
    /// </summary>
    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(
            nameof(SelectedValue),
            typeof(object),
            typeof(ComboBoxCustom),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedValueChanged));

    /// <summary>
    /// Le chemin de la propriété qui donne SelectedValue pour chaque
    /// élément (nouveau v56). Défaut : "" (vide) = SelectedValue est
    /// l'élément lui-même. Chemin simple ("Id"), pointé ("Genre.Id")
    /// ou avec indexeur ("Extra[note]") : propriétés publiques et
    /// indexeurs string/int, null-safe (un maillon null ou introuvable
    /// donne null, sans erreur). Changer le chemin recalcule
    /// SelectedValue à partir de l'élément choisi, sans changer la
    /// sélection.
    /// En XAML : SelectedValuePath="Genre.Id".
    /// </summary>
    public static readonly DependencyProperty SelectedValuePathProperty =
        DependencyProperty.Register(
            nameof(SelectedValuePath),
            typeof(string),
            typeof(ComboBoxCustom),
            new PropertyMetadata(string.Empty, OnSelectedValuePathChanged));

    /// <summary>
    /// Le texte du champ (nouveau v58, W16 : symétrie avec le
    /// ComboBox de WPF, qui expose Text). Bindable dans les deux
    /// sens par défaut (comme SelectedItem / SelectedIndex /
    /// SelectedValue, précédent v56). Lecture : en mode éditable,
    /// le texte tapé dans le champ (ou celui de l'élément choisi
    /// quand on ne tape pas) ; en mode non éditable, le texte
    /// affiché de l'élément choisi ("" si rien n'est choisi — le
    /// Placeholder n'en fait pas partie). Écriture : en mode
    /// éditable, le texte est écrit dans le champ comme une
    /// frappe (le filtre suit si la liste est ouverte, la liste
    /// ne s'ouvre pas toute seule et la sélection ne change pas
    /// avant Entrée / clic, comme la frappe) ; en mode non
    /// éditable, le premier élément dont le texte affiché égale
    /// le texte posé (insensible à la casse) devient le choix,
    /// "" efface la sélection, et sans correspondance la
    /// sélection ne bouge pas (Text reprend alors le texte de
    /// l'élément choisi). Poser null donne "" (coercition).
    /// En XAML : IsEditable="True" Text="{Binding Recherche}".
    /// En code : combo.Text = "Rock"; // filtre / choix selon le mode
    /// </summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(ComboBoxCustom),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnTextChanged,
                CoerceText));

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c)
        {
            c.OnTextChangedInternal((string?)e.NewValue ?? string.Empty);
            c.LeverChangementValeurUIA((string?)e.OldValue ?? string.Empty, (string?)e.NewValue ?? string.Empty);
        }
    }

    // Null devient "" : Text ne vaut jamais null (comme le Text
    // du ComboBox de WPF), le champ affiche alors rien (ou le
    // Placeholder, qui est un autre texte).
    private static object CoerceText(DependencyObject d, object baseValue)
    {
        return baseValue as string ?? string.Empty;
    }

    /// <summary>
    /// Couleur de fond de l'élément choisi dans la liste déroulante.
    /// Défaut : cyan (comme ListBoxCustom), lisible sur fond blanc.
    /// </summary>
    public static readonly DependencyProperty SelectedItemBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBackground),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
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
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Nom de la propriété à afficher pour chaque élément
    /// (ex. "Nom", ou un chemin pointé "Genre.Nom" — même résolution
    /// que SelectedValuePath depuis la v56). null (défaut) =
    /// ToString() de l'élément.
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

    /// <summary>Le champ est-il éditable : on peut taper dedans pour filtrer la liste (au lieu de juste la dérouler et choisir).</summary>
    [Category("Comportement")]
    [Description("Le champ est-il éditable : on peut taper dedans pour filtrer la liste (au lieu de juste la dérouler et choisir).")]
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
    /// Texte affiché quand rien n'est choisi (ex. « Choisir… »). "Choisir...").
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
            new PropertyMetadata(PinceauHelper.Gele(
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

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ComboBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ComboBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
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
    /// Texte de la pastille (ex. « Nouveau »). : "3", "99+", "Nouveau"). null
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

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnBadgeBorderBrushChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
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
    /// Se déclenche quand la sélection change vraiment (clic dans la
    /// liste, flèches, SelectedItem / SelectedIndex / SelectedValue
    /// posés en code ou par Binding, ItemsSource remplacé), avec
    /// l'élément retiré (RemovedItems) et l'élément ajouté
    /// (AddedItems) — même événement que le ComboBox de WPF
    /// (Selector.SelectionChanged) (nouveau v54). Levée une seule fois
    /// par changement effectif de sélection : reposer la même
    /// sélection (même élément au même index), ou un remplacement
    /// de liste qui garde le même élément, ne lève rien. Passer
    /// d'un élément à un autre élément égal — doublons, ex.
    /// ["a", "a", "b"] de l'index 0 à l'index 1 — lève, comme le
    /// Selector de WPF : la comparaison tient compte de l'index,
    /// pas seulement de l'égalité des éléments (v57, C19).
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

    /// <summary>DropDownOpened.</summary>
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

    /// <summary>DropDownClosed.</summary>
    public event RoutedEventHandler DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>La liste des éléments à proposer (tableau, List, ObservableCollection…).</summary>
    [Category("Données")]
    [Description("La liste des éléments à proposer (tableau, List, ObservableCollection…).")]
    public System.Collections.IEnumerable ItemsSource
    {
        get => (System.Collections.IEnumerable)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// L'élément choisi (null = rien). Bindable dans les deux sens par
    /// défaut : un clic dans la liste met à jour la source du Binding.
    /// Exemple XAML :
    /// &lt;custom:ComboBoxCustom ItemsSource="{Binding Genres}"
    ///     DisplayMemberPath="Nom" SelectedItem="{Binding GenreChoisi}" /&gt;
    /// </summary>
    [Category("Données")]
    [Description("L'élément choisi (null = rien).")]
    public object SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>
    /// La position de l'élément choisi (0 = premier), -1 = rien
    /// (défaut). Bindable dans les deux sens par défaut (nouveau v56).
    /// Poser un index hors limites efface la sélection (index effectif
    /// -1). Exemple XAML :
    /// &lt;custom:ComboBoxCustom ItemsSource="{Binding Genres}"
    ///     SelectedIndex="{Binding GenreIndex}" /&gt;
    /// En code : combo.SelectedIndex = 0;
    /// </summary>
    [Category("Données")]
    [Description("La position de l'élément choisi (0 = premier), -1 = rien (défaut).")]
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <summary>
    /// La valeur de l'élément choisi selon SelectedValuePath (l'élément
    /// lui-même si le chemin est vide, null si rien n'est choisi).
    /// Bindable dans les deux sens par défaut (nouveau v56). Poser une
    /// valeur choisit le premier élément qui la porte ; sans
    /// correspondance, la sélection est effacée. Exemple XAML :
    /// &lt;custom:ComboBoxCustom ItemsSource="{Binding Genres}"
    ///     DisplayMemberPath="Nom" SelectedValuePath="Id"
    ///     SelectedValue="{Binding GenreId}" /&gt;
    /// </summary>
    [Category("Données")]
    [Description("La valeur de l'élément choisi selon SelectedValuePath (l'élément lui-même si le chemin est vide, null si rien n'est choisi).")]
    public object SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>
    /// Le chemin qui extrait SelectedValue de chaque élément : "Id",
    /// "Genre.Id", "Extra[note]"… Défaut : "" = l'élément lui-même
    /// (nouveau v56). Null-safe : un maillon manquant donne null.
    /// </summary>
    [Category("Données")]
    [Description("Le chemin qui extrait SelectedValue de chaque élément : \"Id\", \"Genre.Id\", \"Extra[note]\"… Défaut : \"\" = l'élément lui-même (nouveau v56).")]
    public string SelectedValuePath
    {
        get => (string)GetValue(SelectedValuePathProperty);
        set => SetValue(SelectedValuePathProperty, value);
    }

    /// <summary>
    /// Le texte du champ (nouveau v58) : le texte tapé en mode
    /// éditable, le texte de l'élément choisi sinon ("" si rien
    /// n'est choisi). Bindable dans les deux sens par défaut.
    /// Exemple XAML :
    /// &lt;custom:ComboBoxCustom IsEditable="True"
    ///     Text="{Binding Recherche}" /&gt;
    /// </summary>
    [Category("Données")]
    [Description("Le texte du champ (nouveau v58) : le texte tapé en mode éditable, le texte de l'élément choisi sinon (\"\" si rien n'est choisi).")]
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Couleur de fond de l'élément choisi dans la liste déroulante.</summary>
    [Category("Apparence")]
    [Description("Couleur de fond de l'élément choisi dans la liste déroulante.")]
    public Brush SelectedItemBackground
    {
        get => (Brush)GetValue(SelectedItemBackgroundProperty);
        set => SetValue(SelectedItemBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de l'élément choisi dans la liste déroulante.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte de l'élément choisi dans la liste déroulante.")]
    public Brush SelectedItemForeground
    {
        get => (Brush)GetValue(SelectedItemForegroundProperty);
        set => SetValue(SelectedItemForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure de l'élément choisi dans la liste déroulante.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure de l'élément choisi dans la liste déroulante.")]
    public Brush SelectedItemBorderBrush
    {
        get => (Brush)GetValue(SelectedItemBorderBrushProperty);
        set => SetValue(SelectedItemBorderBrushProperty, value);
    }

    /// <summary>Nom de la propriété à afficher pour chaque élément (ex. « Nom »).</summary>
    [Category("Données")]
    [Description("Nom de la propriété à afficher pour chaque élément (ex. « Nom »).")]
    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    /// <summary>La liste est-elle déroulée ? (lecture/écriture en code/XAML).</summary>
    [Category("Données")]
    [Description("La liste est-elle déroulée ? (lecture/écriture en code/XAML).")]
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Texte affiché quand rien n'est choisi (ex. « Choisir… »).</summary>
    [Category("Texte")]
    [Description("Texte affiché quand rien n'est choisi (ex. « Choisir… »).")]
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Couleur du Placeholder.</summary>
    [Category("Apparence")]
    [Description("Couleur du Placeholder.")]
    public Brush PlaceholderColor
    {
        get => (Brush)GetValue(PlaceholderColorProperty);
        set => SetValue(PlaceholderColorProperty, value);
    }

    /// <summary>Hauteur max de la liste déroulée (au-delà, elle défile).</summary>
    [Category("Disposition")]
    [Description("Hauteur max de la liste déroulée (au-delà, elle défile).")]
    public double MaxDropDownHeight
    {
        get => (double)GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    /// <summary>Coins arrondis du champ (et de la liste).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du champ (et de la liste).")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Couleur de la bordure quand le champ a le focus (clavier).</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure quand le champ a le focus (clavier).")]
    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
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

    /// <summary>NeonRadius.</summary>
    [Category("Néon")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    // Scrollbar de la liste déroulée (nouveau v37) : transmises
    // au ScrollViewerCustom interne du template de la liste
    // (voir BuildDropDownListTemplate).

    /// <summary>Couleur de la pastille de la scrollbar de la liste déroulée.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar de la liste déroulée.")]
    public Brush ScrollBarThumbBrush
    {
        get => (Brush)GetValue(ScrollBarThumbBrushProperty);
        set => SetValue(ScrollBarThumbBrushProperty, value);
    }

    /// <summary>Couleur de la piste de la scrollbar de la liste déroulée.</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste de la scrollbar de la liste déroulée.")]
    public Brush ScrollBarTrackBrush
    {
        get => (Brush)GetValue(ScrollBarTrackBrushProperty);
        set => SetValue(ScrollBarTrackBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar de la liste déroulée au survol.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar de la liste déroulée au survol.")]
    public Brush ScrollBarHoverBrush
    {
        get => (Brush)GetValue(ScrollBarHoverBrushProperty);
        set => SetValue(ScrollBarHoverBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar de la liste déroulée pendant le drag.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar de la liste déroulée pendant le drag.")]
    public Brush ScrollBarPressedBrush
    {
        get => (Brush)GetValue(ScrollBarPressedBrushProperty);
        set => SetValue(ScrollBarPressedBrushProperty, value);
    }

    /// <summary>Largeur de la scrollbar de la liste déroulée, en px.</summary>
    [Category("Disposition")]
    [Description("Largeur de la scrollbar de la liste déroulée, en px.")]
    public double ScrollBarWidth
    {
        get => (double)GetValue(ScrollBarWidthProperty);
        set => SetValue(ScrollBarWidthProperty, value);
    }

    /// <summary>Coins arrondis de la pastille de la scrollbar de la liste déroulée.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la pastille de la scrollbar de la liste déroulée.")]
    public CornerRadius ScrollBarCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarCornerRadiusProperty);
        set => SetValue(ScrollBarCornerRadiusProperty, value);
    }

    /// <summary>Opacité de la scrollbar de la liste déroulée (0 = invisible, 1 = opaque).</summary>
    [Category("Apparence")]
    [Description("Opacité de la scrollbar de la liste déroulée (0 = invisible, 1 = opaque).")]
    public double ScrollBarOpacity
    {
        get => (double)GetValue(ScrollBarOpacityProperty);
        set => SetValue(ScrollBarOpacityProperty, value);
    }

    /// <summary>Affiche des flèches aux deux bouts de la scrollbar de la liste déroulée (haut / bas) pour défiler ligne par ligne.</summary>
    [Category("Comportement")]
    [Description("Affiche des flèches aux deux bouts de la scrollbar de la liste déroulée (haut / bas) pour défiler ligne par ligne.")]
    public bool ShowArrowButtons
    {
        get => (bool)GetValue(ShowArrowButtonsProperty);
        set => SetValue(ShowArrowButtonsProperty, value);
    }

    /// <summary>Coins arrondis de la PISTE de la scrollbar de la liste déroulée (la barre extérieure, pas la pastille).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la PISTE de la scrollbar de la liste déroulée (la barre extérieure, pas la pastille).")]
    public CornerRadius ScrollBarTrackCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarTrackCornerRadiusProperty);
        set => SetValue(ScrollBarTrackCornerRadiusProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar de la liste déroulée (quand ShowArrowButtons est vrai).</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar de la liste déroulée (quand ShowArrowButtons est vrai).")]
    public Brush? ScrollBarArrowBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowBackgroundProperty);
        set => SetValue(ScrollBarArrowBackgroundProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar de la liste déroulée quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar de la liste déroulée quand la souris est dessus.")]
    public Brush? ScrollBarArrowHoverBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowHoverBackgroundProperty);
        set => SetValue(ScrollBarArrowHoverBackgroundProperty, value);
    }

    /// <summary>Couleur des triangles des flèches de la scrollbar de la liste déroulée (quand ShowArrowButtons est vrai).</summary>
    [Category("Apparence")]
    [Description("Couleur des triangles des flèches de la scrollbar de la liste déroulée (quand ShowArrowButtons est vrai).")]
    public Brush? ScrollBarArrowForeground
    {
        get => (Brush?)GetValue(ScrollBarArrowForegroundProperty);
        set => SetValue(ScrollBarArrowForegroundProperty, value);
    }

    // Badge (nouveau v38) : rendu factorisé dans BadgeHelper.

    /// <summary>Texte de la pastille (ex. « Nouveau »).</summary>
    [Category("Badge")]
    [Description("Texte de la pastille (ex. « Nouveau »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Le coin où se pose la pastille.</summary>
    [Category("Badge")]
    [Description("Le coin où se pose la pastille.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>Fond de la pastille.</summary>
    [Category("Badge")]
    [Description("Fond de la pastille.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la pastille.</summary>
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

    #endregion

    #region Champs

    private Controls.Button? _fieldButton;
    private Popup? _popup;
    private Controls.ListBox? _listBox;
    private Controls.TextBlock? _displayText;
    private Controls.TextBox? _editBox;
    private Controls.TextBlock? _editWatermark;
    private bool _isUpdatingEditBox;

    // Vrai pendant que le contrôle pose lui-même Text (nouveau
    // v58) : le callback de Text ne doit pas relire cette pose
    // comme une demande de l'application (boucle).
    private bool _isSyncingText;

    // Synchronisation de la sélection (nouveau v56) : un seul cœur
    // (SyncSelection) met à jour SelectedItem / SelectedIndex /
    // SelectedValue ensemble. _isSyncingSelection empêche les
    // callbacks des trois DPs de se relancer en boucle pendant que le
    // cœur pose les valeurs. _itemsCache est la copie matérialisée de
    // ItemsSource (les index et les recherches se font dedans, jamais
    // dans la ListBox interne). Tant que le cache est vide, une
    // demande de sélection est gardée en attente (_pendingKind) et
    // appliquée quand les items arrivent (piège load-order, RA6.1) :
    // la dernière demande gagnante écrase les précédentes.
    private bool _isSyncingSelection;
    // Dernier index posé par SyncSelection (v57, C19) : la
    // comparaison d'index de SelectionChanged se fait contre
    // lui, pas contre le DP SelectedIndex — quand l'app pose
    // SelectedIndex, le DP vaut déjà la nouvelle valeur quand
    // le callback roule, l'ancien index y est perdu.
    private int _dernierIndexSynchronise = -1;

    // Cache STABLE (v59, lot 4B) : la liste n'est jamais
    // remplacée, seulement mutée en place (reconstruction au
    // remplacement de source, application incrémentale sur
    // CollectionChanged) — la vue dédiée ci-dessous, créée une
    // fois sur ce cache, reste valide toute la vie du contrôle.
    private readonly List<object?> _itemsCache = new();

    // Vue dédiée de la liste déroulée (v59, lot 4B) : posée sur
    // le cache stable, reçue par la ListBox interne comme
    // ItemsSource en code (OnApplyTemplate). Le filtre du mode
    // éditable ne vit que sur cette vue : avant, il était posé
    // sur la vue par défaut PARTAGÉE de la source hôte, ce qui
    // filtrait les autres contrôles bindés sur la même
    // collection et détruisait un filtre posé par l'hôte à la
    // fermeture (corruption d'état hôte).
    private readonly ListCollectionView _vueDediee;

    private INotifyCollectionChanged? _observedCollection;

    private enum SelectionRequestKind { None, Item, Index, Value }
    // Matérialisation de la source échouée (énumérateur qui
    // lève, W6) : le cache vide est alors définitif, pas « pas
    // encore matérialisé » — les demandes Index/Value se
    // résolvent strictement (effacées) au lieu de rester en
    // attente avec un SelectedIndex optimiste (VAL-08).
    private bool _sourceEchouee;
    private SelectionRequestKind _pendingKind = SelectionRequestKind.None;
    private object? _pendingItemOrValue;
    private int _pendingIndex;

    // Pastille du badge (nouveau v38) : créée une seule fois par
    // BadgeHelper.CreateBadge, ajoutée à la grille racine du
    // template dans OnApplyTemplate (voir RefreshBadge).
    private Border? _badge;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Dernière position du contrôle à l'écran (pour faire suivre la liste).
    // Suivi de la Popup partagé (v59, Lot 2A) : PopupFollowHelper
    // (Common.cs) tient la garde VIE-02, le suivi LayoutUpdated et
    // la fermeture au déchargement — avant, ce mécanisme était
    // recopié dans chaque contrôle à popup.
    private readonly PopupFollowHelper _suiviPopup;
    private bool _rendreFocusALaFermeture;

    #endregion

    #region Constructeur

    /// <summary>ComboBoxCustom().</summary>
    public ComboBoxCustom()
    {
        // Mêmes défauts classiques que les autres champs (fond blanc,
        // bordure grise, taille de base). Posés avec SetCurrentValue :
        // un Style ou une valeur en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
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

        // Retrait du parent popup ouvert (v58, VIE-02) : on ferme
        // proprement au déchargement (PopupFollowHelper, Common.cs).
        _suiviPopup = new PopupFollowHelper(this, () => _popup,
            () => { if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false); });
        _suiviPopup.Attacher();

        // Vue dédiée sur le cache stable (v59, lot 4B) : créée
        // une fois ; la ListBox interne la reçoit en code dans
        // OnApplyTemplate (le template XAML ne lie plus
        // ItemsSource directement à la source hôte).
        _vueDediee = new ListCollectionView(_itemsCache);

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Callbacks

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c)
        {
            c.OnItemsSourceChangedInternal(
                e.OldValue as System.Collections.IEnumerable,
                e.NewValue as System.Collections.IEnumerable);
        }
    }

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c) c.OnSelectedItemChangedInternal(e.OldValue, e.NewValue);
    }

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c) c.OnSelectedIndexChangedInternal((int)e.NewValue);
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c) c.OnSelectedValueChangedInternal(e.NewValue);
    }

    private static void OnSelectedValuePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c) c.OnSelectedValuePathChangedInternal();
    }

    #endregion

    #region Sélection (SelectedItem / SelectedIndex / SelectedValue, nouveau v56)

    // Machine à états (testée par test_combobox.py, lot W3) :
    // - SyncSelection est le SEUL endroit qui pose les trois DPs de
    //   sélection (SetCurrentValue : les Bindings TwoWay survivent,
    //   RA2.5) et qui lève SelectionChanged, une fois par changement
    //   effectif de sélection. Sur une demande explicite (poser
    //   SelectedItem / SelectedIndex / SelectedValue, clic,
    //   Entrée), un changement d'index lève aussi, même entre
    //   éléments égaux (doublons, v57 C19, précédent Selector) ;
    //   les resynchronisations internes (élément gardé déplacé,
    //   résolution d'une demande en attente) ne lèvent que sur
    //   changement d'élément, sans doublon.
    // - RequestItem / RequestIndex / RequestValue traduisent une
    //   demande externe (callback DP, clic dans la ListBox interne)
    //   en appel à SyncSelection.
    // - Cache vide = items pas encore matérialisés : la demande est
    //   gardée en attente (dernière gagnante) au lieu d'être effacée.
    //   Un remplacement d'ItemsSource la résout strictement (absent /
    //   hors bornes / sans correspondance = effacé, précédent WPF) ;
    //   une croissance par ajouts (ObservableCollection) la résout
    //   avec indulgence (un index en attente attend que la liste
    //   grandisse, un item absent est gardé et se synchronise quand
    //   il apparaît).
    // - Item absent posé directement (liste matérialisée) : gardé,
    //   SelectedIndex = -1 (précédent WPF). Retiré de la collection :
    //   effacé. ItemsSource remplacé sans lui : effacé.

    private void OnSelectedItemChangedInternal(object? oldItem, object? newItem)
    {
        if (_isSyncingSelection) return;
        RequestItem(newItem, oldItem);
    }

    private void OnSelectedIndexChangedInternal(int newIndex)
    {
        if (_isSyncingSelection) return;
        RequestIndex(newIndex);
    }

    private void OnSelectedValueChangedInternal(object? newValue)
    {
        if (_isSyncingSelection) return;
        RequestValue(newValue);
    }

    private void OnSelectedValuePathChangedInternal()
    {
        if (_isSyncingSelection) return;
        // Le chemin change : SelectedValue se recalcule à partir de
        // l'élément choisi, la sélection ne bouge pas. Une valeur en
        // attente est gardée telle quelle : elle se résoudra avec le
        // nouveau chemin quand les items arriveront.
        object? current = SelectedItem;
        if (current != null)
            SyncSelection(current, current, SelectedIndex, GetPathValue(current, SelectedValuePath));
        else if (_pendingKind == SelectionRequestKind.None)
            SyncSelection(null, null, -1, null);
        // Sinon (index ou valeur en attente) : les valeurs en attente
        // sont gardées telles quelles, la résolution utilisera le
        // nouveau chemin.
    }

    private void RequestItem(object? item, object? oldItem)
    {
        if (item == null)
        {
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(null, oldItem, -1, null);
            return;
        }
        if (_itemsCache.Count == 0)
        {
            // Items pas encore là (pose en XAML avant ItemsSource,
            // RA6.1) : demande en attente, affichage optimiste.
            _pendingKind = SelectionRequestKind.Item;
            _pendingItemOrValue = item;
            SyncSelection(item, oldItem, -1, GetPathValue(item, SelectedValuePath));
            return;
        }
        _pendingKind = SelectionRequestKind.None;
        SyncSelection(item, oldItem, IndexOfItem(item), GetPathValue(item, SelectedValuePath), comparerIndex: true);
    }

    private void RequestIndex(int index)
    {
        object? oldItem = SelectedItem;
        if (index < 0)
        {
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(null, oldItem, -1, null);
            return;
        }
        if (_itemsCache.Count == 0)
        {
            if (_sourceEchouee)
            {
                // Source définitivement vide (W6) : pas d'attente,
                // pas d'index optimiste — résolution stricte.
                _pendingKind = SelectionRequestKind.None;
                SyncSelection(null, oldItem, -1, null);
                return;
            }
            _pendingKind = SelectionRequestKind.Index;
            _pendingIndex = index;
            SyncSelection(null, oldItem, index, null);
            return;
        }
        _pendingKind = SelectionRequestKind.None;
        if (index < _itemsCache.Count)
        {
            object? item = _itemsCache[index];
            // Index explicite : avec des doublons Equals, l'index posé
            // reste celui demandé (IndexOf donnerait le premier), et
            // SelectionChanged compare l'index (v57, C19) : passer
            // de 0 à 1 entre deux éléments égaux lève l'événement.
            SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath), comparerIndex: true);
        }
        else
        {
            // Hors limites : effacer, index effectif -1 (précédent WPF).
            SyncSelection(null, oldItem, -1, null);
        }
    }

    private void RequestValue(object? value)
    {
        object? oldItem = SelectedItem;
        if (value == null)
        {
            // Null efface : il ne matche pas un élément dont la valeur
            // de chemin serait null (précédent WPF).
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(null, oldItem, -1, null);
            return;
        }
        if (_itemsCache.Count == 0)
        {
            if (_sourceEchouee)
            {
                _pendingKind = SelectionRequestKind.None;
                SyncSelection(null, oldItem, -1, null);
                return;
            }
            _pendingKind = SelectionRequestKind.Value;
            _pendingItemOrValue = value;
            SyncSelection(null, oldItem, -1, value);
            return;
        }
        _pendingKind = SelectionRequestKind.None;
        int index = IndexOfValue(value);
        if (index >= 0)
        {
            object? item = _itemsCache[index];
            SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath), comparerIndex: true);
        }
        else
        {
            SyncSelection(null, oldItem, -1, null);
        }
    }

    // Demande explicite venant de la ListBox interne (clic,
    // flèches, Entrée en mode éditable) : l'index visé est celui
    // de la ligne choisie dans la liste, pas le premier élément
    // égal (doublons, v57 C19). Sans ListBox utilisable ou sans
    // cache, repli sur RequestItem (premier égal, comportement
    // v56).
    private void RequestExplicitItem(object? item)
    {
        if (item == null || _listBox == null || _itemsCache.Count == 0)
        {
            RequestItem(item, SelectedItem);
            return;
        }
        _pendingKind = SelectionRequestKind.None;
        SyncSelection(item, SelectedItem, IndexCacheDepuisListe(item), GetPathValue(item, SelectedValuePath), comparerIndex: true);
    }

    // Index dans _itemsCache de la ligne choisie dans la ListBox
    // interne : on compte l'occurrence de l'élément égal jusqu'à
    // la ligne choisie dans la vue (filtrée en mode éditable),
    // puis on retrouve la même occurrence dans le cache complet.
    // Sans ligne choisie lisible (Entrée sur le premier visible),
    // on cherche la première ligne visible égale ; à défaut,
    // repli sur le premier égal du cache.
    private int IndexCacheDepuisListe(object? item)
    {
        if (_listBox == null) return IndexOfItem(item);
        int positionVue = _listBox.SelectedIndex;
        if (positionVue < 0 || positionVue >= _listBox.Items.Count)
        {
            positionVue = -1;
            for (int i = 0; i < _listBox.Items.Count; i++)
            {
                if (BornesSecurite.EgalSur(_listBox.Items[i], item) && IsItemVisible(_listBox.Items[i]))
                {
                    positionVue = i;
                    break;
                }
            }
            if (positionVue < 0) return IndexOfItem(item);
        }
        int occurrence = 0;
        for (int i = 0; i <= positionVue; i++)
        {
            if (BornesSecurite.EgalSur(_listBox.Items[i], item)) occurrence++;
        }
        int compte = 0;
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (BornesSecurite.EgalSur(_itemsCache[i], item))
            {
                compte++;
                if (compte == occurrence) return i;
            }
        }
        return IndexOfItem(item);
    }

    // Le cœur unique : pose les trois DPs ensemble (SetCurrentValue,
    // donc les sources des Bindings TwoWay sont mises à jour au lieu
    // d'être détruites), rafraîchit le champ et lève SelectionChanged
    // une seule fois — seulement si la sélection a vraiment changé.
    // comparerIndex (v57, C19) : vrai sur les demandes explicites
    // (RequestItem / RequestIndex / RequestValue matérialisés, clic,
    // Entrée) — un changement d'index lève alors aussi, même entre
    // éléments égaux (doublons ["a", "a"] : 0 -> 1 lève, précédent
    // Selector). Faux sur les resynchronisations internes
    // (élément gardé déplacé par la collection, résolution d'une
    // demande en attente déjà annoncée) : seul un changement
    // d'élément lève, sans événement en double.
    private void SyncSelection(object? newItem, object? oldItem, int newIndex, object? newValue, bool comparerIndex = false)
    {
        int ancienIndex = _dernierIndexSynchronise;
        _isSyncingSelection = true;
        try
        {
            SetCurrentValue(SelectedItemProperty, newItem);
            SetCurrentValue(SelectedIndexProperty, newIndex);
            SetCurrentValue(SelectedValueProperty, newValue);
        }
        finally
        {
            _isSyncingSelection = false;
        }
        _dernierIndexSynchronise = newIndex;

        RefreshDisplayText();

        bool elementChange = !BornesSecurite.EgalSur(oldItem, newItem);
        bool indexChange = comparerIndex && ancienIndex != newIndex;
        if (!SilentUpdate.IsSilent && (elementChange || indexChange))
        {
            RaiseEvent(new SelectionChangedEventArgs(
                Selector.SelectionChangedEvent,
                oldItem == null ? new List<object>() : new List<object> { oldItem },
                newItem == null ? new List<object>() : new List<object> { newItem }));
        }
    }

    private void OnItemsSourceChangedInternal(
        System.Collections.IEnumerable? oldSource, System.Collections.IEnumerable? newSource)
    {
        if (_observedCollection != null)
        {
            _observedCollection.CollectionChanged -= OnItemsCollectionChanged;
            _observedCollection = null;
        }
        if (newSource is INotifyCollectionChanged observable)
        {
            _observedCollection = observable;
            observable.CollectionChanged += OnItemsCollectionChanged;
        }

        bool wasReady = _itemsCache.Count > 0;
        // Reconstruction EN PLACE du cache stable (v59, lot 4B) :
        // la vue dédiée pointe sur cette liste, la remplacer
        // la laisserait sur un cache périmé.
        _itemsCache.Clear();
        _itemsCache.AddRange(MaterializeItems(newSource, out _sourceEchouee));
        RafraichirVueDediee();

        if (_itemsCache.Count > 0)
        {
            ResolveOnReplacement();
        }
        else if (wasReady)
        {
            // La liste vient de se vider par remplacement : la
            // sélection ne peut plus exister.
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(null, SelectedItem, -1, null);
        }
        else
        {
            // Rien de matérialisé encore : une demande en attente
            // reste en attente (elle ne doit pas être effacée par
            // l'arrivée d'une source encore vide).
            RefreshDisplayText();
        }
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Copie AVANT mutation (v59, lot 4B) : les décisions de
        // sélection ci-dessous (ResolveOnGrowth,
        // RevalidateCurrentSelection, TryResolvePendingLenient)
        // comparent l'ancien et le nouveau cache — avant, la
        // rematérialisation créait une nouvelle liste et
        // l'ancienne référence servait de copie ; le cache
        // stable impose une copie explicite.
        List<object?> oldCache = new(_itemsCache);

        // Application incrémentale (v59, lot 4B) : avant, chaque
        // changement re-matérialisait toute la source — charger
        // 10 000 items par Add un par un coûtait O(n²) copies.
        // Les arguments de l'événement sont appliqués au cache
        // stable après validation stricte (indices et tranche
        // retirée vérifiés) ; tout argument incohérent, un
        // Reset ou une source hostile retombe sur la
        // re-matérialisation complète (comportement d'avant).
        bool applique = AppliquerChangementIncremental(
            _itemsCache, e.Action, e.NewItems, e.OldItems, e.NewStartingIndex, e.OldStartingIndex);
        if (applique)
        {
            // Filet anti-désynchronisation : un Add ne porte
            // aucune tranche vérifiable ; si la source est une
            // IList, son compte doit égaler celui du cache après
            // application, sinon les arguments mentaient (ou un
            // événement a été manqué) et on re-matérialise.
            try
            {
                if (ItemsSource is System.Collections.IList listeSource
                    && listeSource.Count != _itemsCache.Count)
                    applique = false;
            }
            catch
            {
                applique = false;
            }
        }
        if (!applique)
        {
            _itemsCache.Clear();
            _itemsCache.AddRange(MaterializeItems(ItemsSource, out _sourceEchouee));
        }
        RafraichirVueDediee();

        if (_itemsCache.Count == 0)
        {
            object? current = SelectedItem;
            if (current != null && ContainsItem(oldCache, current))
            {
                // L'élément choisi vient d'être retiré : effacer.
                _pendingKind = SelectionRequestKind.None;
                SyncSelection(null, current, -1, null);
            }
            else if (current != null)
            {
                // Élément absent gardé : il redevient une demande en
                // attente pour le prochain peuplement.
                _pendingKind = SelectionRequestKind.Item;
                _pendingItemOrValue = current;
            }
            return;
        }

        if (oldCache.Count == 0)
        {
            ResolveOnGrowth();
            return;
        }

        if (_pendingKind == SelectionRequestKind.Index || _pendingKind == SelectionRequestKind.Value)
        {
            TryResolvePendingLenient();
            return;
        }

        RevalidateCurrentSelection(oldCache);
    }

    // Rafraîchit la vue dédiée après une mutation du cache ou
    // un changement de filtre (v59, lot 4B). Le Refresh est
    // synchrone : la ListBox interne met sa sélection à jour
    // pendant l'appel, et son SelectionChanged remonterait
    // dans ListBox_SelectionChanged -> RequestExplicitItem
    // avant que la résolution de sélection ait décidé (avec
    // des doublons égaux, la ListBox retombe sur la première
    // occurrence : l'index choisi serait écrasé). On rafraîchit
    // donc sous garde _isSyncingSelection, comme
    // SyncListBoxHighlight pose son surlignage : la résolution
    // décide ensuite, puis RefreshDisplayText ->
    // SyncListBoxHighlight recale le surlignage sur la vue
    // fraîche. Aucune sélection d'utilisateur ne peut arriver
    // pendant un Refresh synchrone : la garde ne supprime
    // rien de légitime.
    private void RafraichirVueDediee()
    {
        bool etaitEnSynchro = _isSyncingSelection;
        _isSyncingSelection = true;
        try
        {
            _vueDediee.Refresh();
        }
        finally
        {
            _isSyncingSelection = etaitEnSynchro;
        }
    }

    // Application incrémentale d'un CollectionChanged au cache
    // stable (v59, lot 4B) : vrai si les arguments ont été
    // appliqués tels quels, faux si l'appelant doit retomber
    // sur la re-matérialisation complète. Validation stricte
    // avant toute mutation : indices dans les bornes, tranche
    // retirée égale à celle du cache (EgalSur, élément par
    // élément), comptes cohérents. Un Reset, une action
    // inconnue, des arguments incohérents ou une liste
    // d'arguments hostile (Count ou indexeur qui lève) donnent
    // faux, sans mutation partielle : les copies sont faites
    // avant d'écrire. La voie incrémentale fait confiance aux
    // arguments validés, comme la CollectionView de WPF fait
    // confiance à ceux qu'elle reçoit ; le filet de compte
    // dans OnItemsCollectionChanged attrape une désync sur
    // les sources IList.
    private static bool AppliquerChangementIncremental(
        List<object?> cache,
        NotifyCollectionChangedAction action,
        System.Collections.IList? newItems,
        System.Collections.IList? oldItems,
        int newStartingIndex,
        int oldStartingIndex)
    {
        try
        {
            switch (action)
            {
                case NotifyCollectionChangedAction.Add:
                {
                    if (newItems == null || newItems.Count == 0) return false;
                    if (newStartingIndex < 0 || newStartingIndex > cache.Count) return false;
                    cache.InsertRange(newStartingIndex, CopierItems(newItems));
                    return true;
                }
                case NotifyCollectionChangedAction.Remove:
                {
                    if (!TrancheValide(cache, oldItems, oldStartingIndex)) return false;
                    cache.RemoveRange(oldStartingIndex, oldItems!.Count);
                    return true;
                }
                case NotifyCollectionChangedAction.Replace:
                {
                    if (newItems == null || oldItems == null || newItems.Count != oldItems.Count) return false;
                    if (!TrancheValide(cache, oldItems, oldStartingIndex)) return false;
                    List<object?> remplacements = CopierItems(newItems);
                    for (int i = 0; i < remplacements.Count; i++)
                        cache[oldStartingIndex + i] = remplacements[i];
                    return true;
                }
                case NotifyCollectionChangedAction.Move:
                {
                    if (newItems == null || oldItems == null || newItems.Count != oldItems.Count) return false;
                    if (!TrancheValide(cache, oldItems, oldStartingIndex)) return false;
                    int nombre = oldItems.Count;
                    // Après retrait, l'insertion vise l'index final :
                    // borne = Count - nombre (dernier index final
                    // Count - 1 pour un seul élément).
                    if (newStartingIndex < 0 || newStartingIndex > cache.Count - nombre) return false;
                    if (newStartingIndex == oldStartingIndex) return true;
                    List<object?> deplaces = cache.GetRange(oldStartingIndex, nombre);
                    cache.RemoveRange(oldStartingIndex, nombre);
                    cache.InsertRange(newStartingIndex, deplaces);
                    return true;
                }
                default:
                    // Reset et actions inconnues : repli.
                    return false;
            }
        }
        catch
        {
            // Arguments hostiles (une IList d'arguments qui lève) :
            // repli sur la re-matérialisation gardée, comme
            // MaterializeItems absorbe un énumérateur qui lève.
            return false;
        }
    }

    // La tranche [debut, debut + items.Count) du cache égale-t-elle
    // items, élément par élément ? Faux si items est null/vide,
    // si la tranche sort du cache ou si un élément diffère.
    private static bool TrancheValide(List<object?> cache, System.Collections.IList? items, int debut)
    {
        if (items == null || items.Count == 0) return false;
        if (debut < 0 || debut > cache.Count - items.Count) return false;
        for (int i = 0; i < items.Count; i++)
        {
            if (!BornesSecurite.EgalSur(cache[debut + i], items[i])) return false;
        }
        return true;
    }

    // Copie défensive d'une liste d'arguments : l'application
    // incrémentale ne doit pas énumérer une liste hôte pendant
    // qu'elle mute le cache (une énumération qui lève doit
    // arriver avant la première écriture).
    private static List<object?> CopierItems(System.Collections.IList items)
    {
        List<object?> copie = new(items.Count);
        foreach (object? item in items) copie.Add(item);
        return copie;
    }

    // Arrivée d'une nouvelle source non vide : résolution stricte.
    private void ResolveOnReplacement()
    {
        object? oldItem = SelectedItem;

        if (_pendingKind == SelectionRequestKind.None)
        {
            if (oldItem == null)
            {
                SyncSelection(null, oldItem, -1, null);
                return;
            }
            int keptIndex = IndexOfItem(oldItem);
            if (keptIndex >= 0)
                SyncSelection(oldItem, oldItem, keptIndex, GetPathValue(oldItem, SelectedValuePath));
            else
                SyncSelection(null, oldItem, -1, null);
            return;
        }

        SelectionRequestKind kind = _pendingKind;
        _pendingKind = SelectionRequestKind.None;

        if (kind == SelectionRequestKind.Item)
        {
            object? item = _pendingItemOrValue;
            int index = IndexOfItem(item);
            if (index >= 0)
                SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath));
            else
                SyncSelection(null, oldItem, -1, null);
        }
        else if (kind == SelectionRequestKind.Index)
        {
            if (_pendingIndex < _itemsCache.Count)
            {
                object? item = _itemsCache[_pendingIndex];
                SyncSelection(item, oldItem, _pendingIndex, GetPathValue(item, SelectedValuePath));
            }
            else
            {
                SyncSelection(null, oldItem, -1, null);
            }
        }
        else // Value
        {
            int index = IndexOfValue(_pendingItemOrValue);
            if (index >= 0)
            {
                object? item = _itemsCache[index];
                SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath));
            }
            else
            {
                SyncSelection(null, oldItem, -1, null);
            }
        }
    }

    // Premier peuplement par ajouts (collection liée vide, remplie
    // ensuite) : résolution indulgente — un item absent est gardé,
    // un index / une valeur en attente attendent la croissance.
    private void ResolveOnGrowth()
    {
        object? oldItem = SelectedItem;

        if (_pendingKind == SelectionRequestKind.None)
        {
            if (oldItem != null)
                SyncSelection(oldItem, oldItem, IndexOfItem(oldItem), GetPathValue(oldItem, SelectedValuePath));
            return;
        }

        if (_pendingKind == SelectionRequestKind.Item)
        {
            object? item = _pendingItemOrValue;
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(item, oldItem, IndexOfItem(item), GetPathValue(item, SelectedValuePath));
            return;
        }

        TryResolvePendingLenient();
    }

    private void TryResolvePendingLenient()
    {
        object? oldItem = SelectedItem;

        if (_pendingKind == SelectionRequestKind.Index)
        {
            if (_pendingIndex < _itemsCache.Count)
            {
                _pendingKind = SelectionRequestKind.None;
                object? item = _itemsCache[_pendingIndex];
                SyncSelection(item, oldItem, _pendingIndex, GetPathValue(item, SelectedValuePath));
            }
            // Sinon l'attente reste : la liste peut encore grandir.
        }
        else if (_pendingKind == SelectionRequestKind.Value)
        {
            int index = IndexOfValue(_pendingItemOrValue);
            if (index >= 0)
            {
                _pendingKind = SelectionRequestKind.None;
                object? item = _itemsCache[index];
                SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath));
            }
        }
    }

    private void RevalidateCurrentSelection(List<object?> oldCache)
    {
        object? current = SelectedItem;
        if (current == null) return;

        int index = IndexOfItem(current);
        if (index >= 0)
        {
            // Toujours là (peut-être déplacé) : l'index suit, sans événement.
            SyncSelection(current, current, index, GetPathValue(current, SelectedValuePath));
        }
        else if (ContainsItem(oldCache, current))
        {
            // Retiré de la collection : effacer.
            SyncSelection(null, current, -1, null);
        }
        else
        {
            // Absent gardé (posé directement) : toujours en attente d'apparition.
            SyncSelection(current, current, -1, GetPathValue(current, SelectedValuePath));
        }
    }

    // Matérialise ItemsSource dans le cache. Une énumération qui
    // lève (énumérateur ou indexeur hostile, nouveau v58 W6)
    // donne une liste VIDE, pas l'ancien cache : avant, l'exception
    // empêchait l'affectation de _itemsCache et un élément absent
    // de ItemsSource restait sélectionnable (cache périmé). La
    // source est alors traitée comme vide (la sélection suit les
    // règles d'une liste vidée), sans planter le chargement ni le
    // CollectionChanged qui a déclenché la rematérialisation.
    private static List<object?> MaterializeItems(System.Collections.IEnumerable? source, out bool echouee)
    {
        List<object?> items = new();
        echouee = false;
        if (source == null) return items;
        try
        {
            if (source is System.Collections.IList list)
            {
                for (int i = 0; i < list.Count; i++) items.Add(list[i]);
            }
            else
            {
                foreach (object? item in source) items.Add(item);
            }
        }
        catch
        {
            // Énumérateur qui lève (W6) : source vide définitive,
            // aucun item partiel ne survit.
            echouee = true;
            return new List<object?>();
        }
        return items;
    }

    private int IndexOfItem(object? item)
    {
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (BornesSecurite.EgalSur(_itemsCache[i], item)) return i;
        }
        return -1;
    }

    private int IndexOfValue(object? value)
    {
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (BornesSecurite.EgalSur(GetPathValue(_itemsCache[i], SelectedValuePath), value)) return i;
        }
        return -1;
    }

    private static bool ContainsItem(List<object?> cache, object? item)
    {
        foreach (object? candidate in cache)
        {
            if (BornesSecurite.EgalSur(candidate, item)) return true;
        }
        return false;
    }

    // Caches de résolution de chemin (nouveau v58, W7) : la
    // recherche PropertyInfo par réflexion (segments du chemin,
    // propriété par (type, nom), indexeurs par type) est faite
    // UNE fois par couple, pas à chaque élément à chaque frappe
    // (GetDisplayText roule sur toute la liste au filtrage).
    // Les absences sont cachées aussi (null) : un chemin
    // introuvable ne relance pas GetProperty à chaque élément.
    // Caches statiques partagés par tous les ComboBoxCustom :
    // un type ne change pas de propriétés en cours de route.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> _cacheSegmentsChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo? Chaine, PropertyInfo? Entier, bool ChaineAmbigue)> _cacheIndexeursChemin = new();

    /// <summary>
    /// Valeur d'un chemin sur un élément : chemin vide = l'élément
    /// lui-même ; sinon segments pointés ("Genre.Id"), chaque segment
    /// une propriété publique ou un indexeur ("Extra[note]", "[note]").
    /// Null-safe : un maillon null, introuvable ou qui lève donne null.
    /// Sert à SelectedValue et à DisplayMemberPath. La résolution
    /// par segments passe par les caches ci-dessus (v58, W7) :
    /// "Nom.Length" se résout segment par segment (Nom, puis
    /// Length sur la chaîne), comme "Genre.Nom".
    /// </summary>
    private static object? GetPathValue(object? item, string? path)
    {
        if (item == null) return null;
        if (string.IsNullOrEmpty(path)) return item;
        // Bornes de chemin (v59, Lot 2A) : au-delà de 512
        // caractères ou 32 segments, le chemin est invalide et la
        // résolution rend null — un chemin géant venu de données
        // ne doit pas coûter un split + une réflexion par élément.
        if (!BornesSecurite.CheminValide(path)) return null;

        object? current = item;
        BornesSecurite.PurgerSiPlein(_cacheSegmentsChemin, BornesSecurite.SeuilPurgeCacheChemin);
        foreach (string segment in _cacheSegmentsChemin.GetOrAdd(path, static p => p.Split('.')))
        {
            if (current == null) return null;
            current = ResolvePathSegment(current, segment);
        }
        return current;
    }

    private static object? ResolvePathSegment(object current, string segment)
    {
        string name = segment;
        string? key = null;
        int open = segment.IndexOf('[');
        if (open >= 0 && segment.EndsWith(']'))
        {
            name = segment.Substring(0, open);
            key = segment.Substring(open + 1, segment.Length - open - 2).Trim().Trim('\'', '"');
        }

        object? value = current;
        if (name.Length > 0) value = ResolvePropertyValue(value, name);
        if (key != null) value = value == null ? null : ResolveIndexerValue(value, key);
        return value;
    }

    private static object? ResolvePropertyValue(object current, string name)
    {
        if (current is System.Collections.IDictionary dictionary)
        {
            // Garde dictionnaire (v59, Lot 2A) : un IDictionary
            // hôte qui lève (Contains/indexeur) donne null, comme
            // les getters déjà gardés — avant, l'exception
            // traversait les chemins SelectedValue et plantait.
            try
            {
                return dictionary.Contains(name) ? dictionary[name] : null;
            }
            catch
            {
                return null;
            }
        }

        // Recherche cachée par (type, nom) (v58, W7) : GetProperty
        // et le repli AmbiguousMatch ne roulent qu'une fois par
        // couple ; une propriété inutilisable (absente, non
        // lisible, indexeur) est cachée comme null.
        BornesSecurite.PurgerSiPlein(_cacheProprietesChemin, BornesSecurite.SeuilPurgeCacheChemin);
        PropertyInfo? property = _cacheProprietesChemin.GetOrAdd(
            (current.GetType(), name),
            static cle =>
            {
                PropertyInfo? candidate;
                try
                {
                    candidate = cle.Type.GetProperty(cle.Nom, BindingFlags.Public | BindingFlags.Instance);
                }
                catch (AmbiguousMatchException)
                {
                    candidate = null;
                    foreach (PropertyInfo autre in cle.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                    {
                        if (autre.Name == cle.Nom && autre.GetIndexParameters().Length == 0)
                        {
                            candidate = autre;
                            break;
                        }
                    }
                }

                if (candidate == null || !candidate.CanRead || candidate.GetIndexParameters().Length != 0)
                    return null;
                return candidate;
            });

        if (property == null) return null;

        try
        {
            return property.GetValue(current);
        }
        catch
        {
            return null;
        }
    }

    private static object? ResolveIndexerValue(object current, string key)
    {
        if (current is System.Collections.IDictionary dictionary)
        {
            // Garde dictionnaire (v59, Lot 2A) : même garde que
            // ResolvePropertyValue.
            try
            {
                return dictionary.Contains(key) ? dictionary[key] : null;
            }
            catch
            {
                return null;
            }
        }

        // Indexeurs cachés par type (v58, W7) : les deux GetProperty
        // ("Item" string / int) ne roulent qu'une fois par type ;
        // un indexeur absent ou ambigu est caché comme null.
        BornesSecurite.PurgerSiPlein(_cacheIndexeursChemin, BornesSecurite.SeuilPurgeCacheChemin);
        (PropertyInfo? stringIndexer, PropertyInfo? intIndexer, bool chaineAmbigue) = _cacheIndexeursChemin.GetOrAdd(
            current.GetType(),
            static type =>
            {
                PropertyInfo? parChaine;
                bool ambigue = false;
                try
                {
                    parChaine = type.GetProperty("Item", new[] { typeof(string) });
                }
                catch (AmbiguousMatchException)
                {
                    parChaine = null;
                    ambigue = true;
                }

                PropertyInfo? parEntier;
                try
                {
                    parEntier = type.GetProperty("Item", new[] { typeof(int) });
                }
                catch (AmbiguousMatchException)
                {
                    parEntier = null;
                }

                return (parChaine, parEntier, ambigue);
            });

        // Indexeur string ambigu : null sans repli sur l'indexeur
        // int, comme avant le cache (comportement établi).
        if (chaineAmbigue) return null;

        if (stringIndexer != null)
        {
            try
            {
                return stringIndexer.GetValue(current, new object[] { key });
            }
            catch
            {
                return null;
            }
        }

        if (int.TryParse(key, out int index) && intIndexer != null)
        {
            try
            {
                return intIndexer.GetValue(current, new object[] { index });
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    #endregion

    #region Callbacks (IsDropDownOpen / DisplayMemberPath / Néon)


    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c)
        {
            // Fermeture : si le focus clavier est dans la liste
            // (cas normal, Popup_Opened l'y met), il faut le
            // rendre au contrôle quand la Popup se ferme —
            // sinon l'élément focalisé quitte l'arbre visuel et
            // le focus retombe sur la fenêtre (PERSO-09 : la
            // fermeture programmatique après confirmation
            // perdait le focus ; les chemins Échap/Entrée/clic
            // appelaient Focus() à la main, pas celui-ci).
            if (!(bool)e.NewValue)
                c._rendreFocusALaFermeture = c._listBox?.IsKeyboardFocusWithin == true;
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedEventArgs(
                    (bool)e.NewValue ? DropDownOpenedEvent : DropDownClosedEvent, c));
            }
            c.LeverChangementExpansionUIA((bool)e.OldValue, (bool)e.NewValue);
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
    /// si elle est définie, sinon ToString(). Un ToString qui lève
    /// donne "" au lieu de planter l'affichage ou le filtre
    /// (v57, RA5.8 — même garde que AutoCompleteBoxCustom ; le
    /// getter, lui, est déjà gardé par GetPathValue).
    /// </summary>
    private string GetDisplayText(object? item) => ResoudreTexteAffiche(item, DisplayMemberPath);

    // Résolution du texte d'affichage partagée avec le template
    // des items (ComboBoxDisplayTextConverter) : même résolution
    // gardée que SelectedValuePath (chemins pointés, indexeurs,
    // garde dictionnaire, bornes 512/32), ToString qui lève = "".
    // Le template des items passe par ici plutôt que par le
    // DisplayMemberPath de WPF : le moteur de binding de WPF
    // énumère les items IDictionary (EnumerableCollectionView)
    // sans protection et un dictionnaire hostile crashe le
    // Measure du dropdown (L2A-02).
    internal static string ResoudreTexteAffiche(object? item, string? displayMemberPath)
    {
        if (item == null) return string.Empty;
        try
        {
            if (!string.IsNullOrEmpty(displayMemberPath))
            {
                object? value = GetPathValue(item, displayMemberPath);
                return value?.ToString() ?? string.Empty;
            }
            return item.ToString() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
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
        // Text (nouveau v58) suit la sélection, sauf pendant la
        // frappe : pendant qu'on tape, Text vaut le texte tapé
        // (posé par EditBox_TextChanged), pas celui de la
        // sélection. Rien de choisi = "" (le Placeholder est un
        // affichage, pas le texte du champ).
        if (!(IsEditable && _editBox != null && _editBox.IsFocused))
            SetTextInternal(SelectedItem == null ? string.Empty : _displayText.Text);
        RefreshEditWatermark();
        SyncListBoxHighlight();
    }

    // Pose Text depuis le contrôle (sélection, frappe) sans que
    // le callback le relise comme une demande de l'application.
    // SetCurrentValue : la source d'un Binding TwoWay sur Text
    // est mise à jour au lieu d'être détruite (RA2.5).
    private void SetTextInternal(string texte)
    {
        if (Text == texte) return;
        _isSyncingText = true;
        try
        {
            SetCurrentValue(TextProperty, texte);
        }
        finally
        {
            _isSyncingText = false;
        }
    }

    // Text posé par l'application (code ou Binding, nouveau
    // v58) : en mode éditable, il s'écrit dans le champ comme
    // une frappe (filtre si la liste est ouverte, pas
    // d'ouverture forcée, pas de changement de sélection avant
    // Entrée / clic) ; en mode non éditable, le premier élément
    // dont le texte affiché égale le texte posé (insensible à
    // la casse) devient le choix, "" efface, et sans
    // correspondance la sélection ne bouge pas (Text reprend
    // le texte de l'élément choisi via RefreshDisplayText).
    private void OnTextChangedInternal(string nouveauTexte)
    {
        if (_isSyncingText) return;

        if (IsEditable)
        {
            if (_editBox != null)
            {
                _isUpdatingEditBox = true;
                _editBox.Text = nouveauTexte;
                _isUpdatingEditBox = false;
            }
            if (IsDropDownOpen) ApplyFilter();
            RefreshEditWatermark();
            return;
        }

        if (string.IsNullOrEmpty(nouveauTexte))
        {
            RequestIndex(-1);
            return;
        }

        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (string.Equals(GetDisplayText(_itemsCache[i]), nouveauTexte, StringComparison.OrdinalIgnoreCase))
            {
                RequestIndex(i);
                return;
            }
        }

        RefreshDisplayText();
    }

    // Surlignage de la liste sur la BONNE occurrence de
    // l'élément choisi (v58, item 5) : la liste lue est la vue
    // dédiée (_listBox.Items, v59 lot 4B) — le comptage
    // d'occurrences est inchangé. Le Binding OneWay
    // SelectedItem de la ListBox interne choisit le premier
    // élément égal (doublons ["a", "a", "b"] : choisir l'index
    // 1 surlignait la ligne 0). Ici, on pose l'index de la vue
    // qui correspond à SelectedIndex (même occurrence comptée
    // dans la vue filtrée), sous garde _isSyncingSelection pour
    // ne pas relancer SelectionChanged : la sélection ne change
    // pas, seul le surlignage se corrige. Élément filtré hors
    // de la vue : on ne touche à rien (la ListBox gère son
    // effacement, ignoré par ListBox_SelectionChanged).
    private void SyncListBoxHighlight(bool defiler = false)
    {
        if (_listBox == null) return;
        object? item = SelectedItem;
        int index = SelectedIndex;
        if (item == null || index < 0 || index >= _itemsCache.Count) return;

        int occurrence = 0;
        for (int i = 0; i <= index; i++)
        {
            if (BornesSecurite.EgalSur(_itemsCache[i], item)) occurrence++;
        }
        if (occurrence == 0) return;

        int compte = 0;
        int positionVue = -1;
        for (int i = 0; i < _listBox.Items.Count; i++)
        {
            if (BornesSecurite.EgalSur(_listBox.Items[i], item))
            {
                compte++;
                if (compte == occurrence)
                {
                    positionVue = i;
                    break;
                }
            }
        }
        if (positionVue < 0) return;

        if (_listBox.SelectedIndex != positionVue)
        {
            bool etaitEnSynchro = _isSyncingSelection;
            _isSyncingSelection = true;
            try
            {
                _listBox.SelectedIndex = positionVue;
            }
            finally
            {
                _isSyncingSelection = etaitEnSynchro;
            }
        }

        if (defiler) _listBox.ScrollIntoView(_listBox.Items[positionVue]);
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
            // Rien de choisi : le champ garde le Text posé par
            // l'application (nouveau v58, ex. Text="abc" en XAML
            // avant le chargement) au lieu d'être vidé.
            _editBox.Text = SelectedItem == null ? Text : GetDisplayText(SelectedItem);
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
        // Text (nouveau v58) vaut le texte tapé pendant la frappe.
        SetTextInternal(_editBox?.Text ?? string.Empty);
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
            // Synchro centrale (v57, C19) plutôt que poser
            // SelectedItem seul : avec des doublons égaux, poser
            // l'élément ne changerait pas le DP (valeur égale) et
            // l'index surligné serait perdu. SyncSelection pose
            // avec SetCurrentValue (RA2.5) et compare l'index.
            if (choix != null) RequestExplicitItem(choix);
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _isUpdatingEditBox = true;
            _editBox.Text = SelectedItem == null ? string.Empty : GetDisplayText(SelectedItem);
            _isUpdatingEditBox = false;
            SetTextInternal(_editBox.Text);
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

    // Premier élément visible (après filtre, dans la vue
    // dédiée) : celui qu'Entrée valide quand rien n'est surligné.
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

    // Filtre la vue dédiée sur le texte tapé (v59, lot 4B :
    // avant, le filtre était posé sur la vue par défaut
    // partagée de la source hôte — voir _vueDediee). Le filtre
    // est retiré à la fermeture (Popup_Closed) et quand on
    // repasse en non éditable. Le Refresh passe par
    // RafraichirVueDediee (garde de synchro) : taper ne doit
    // jamais changer la sélection avant Entrée / clic.
    private void ApplyFilter()
    {
        if (_listBox == null) return;
        string filtre = _editBox?.Text ?? string.Empty;
        if (string.IsNullOrEmpty(filtre)) _vueDediee.Filter = null;
        else _vueDediee.Filter = item => IsItemVisible(item);
        RafraichirVueDediee();
        // La vue vient de changer : le surlignage doit viser la
        // bonne occurrence dans la vue filtrée (v58, item 5).
        SyncListBoxHighlight();
    }

    private void ClearFilter()
    {
        if (_listBox == null) return;
        _vueDediee.Filter = null;
        RafraichirVueDediee();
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
        // Delta = 0 avalé : le OnMouseWheel natif du ScrollViewer
        // de la liste ferait MouseWheelUp en bulle (VAL-34/VIE-06).
        if (e.Delta == 0) { e.Handled = true; return; }
        if (_listBox == null) return;
        ScrollViewer? scroll = WheelScrollHelper.FindInnerScrollViewer(_listBox);
        if (scroll == null) return;
        WheelScrollHelper.ScrollInnerList(scroll, e);
    }

    #endregion

    #region Template et événements

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ComboBoxCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour les
    // clients d'accessibilité, seulement si un client écoute.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        UIElementAutomationPeer.CreatePeerForElement(this)?.RaisePropertyChangedEvent(
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA) : lève le changement d'état
    // ouvert/fermé pour les clients d'accessibilité.
    private void LeverChangementExpansionUIA(bool etaitOuvert, bool estOuvert)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        UIElementAutomationPeer.CreatePeerForElement(this)?.RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            etaitOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            estOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    // Accessibilité (UIA) : texte exposé par le motif Value — le
    // texte tapé en mode éditable, sinon le texte affiché de
    // l'élément choisi (DisplayMemberPath appliqué).
    internal string TexteValeurUIA() => IsEditable ? (Text ?? string.Empty) : GetDisplayText(SelectedItem);

    // Accessibilité (UIA) : sélectionne l'élément dont le texte
    // affiché égale la valeur demandée ; en mode éditable, un
    // texte sans élément correspondant devient le texte tapé.
    internal bool EssayerSelectionnerTexteUIA(string texte)
    {
        // Itère la copie matérialisée gardée (_itemsCache), pas
        // ItemsSource brut (audit round 5) : un énumérateur
        // hostile levait dans l'appel UIA SetValue, alors que
        // tout le reste du contrôle passe par la matérialisation
        // gardée (MaterializeItems absorbe l'échec en source
        // vide). Même sémantique : premier item dont le texte
        // affiché égale la valeur demandée.
        foreach (object? item in _itemsCache)
        {
            if (item != null && GetDisplayText(item) == texte)
            {
                SelectedItem = item;
                return true;
            }
        }
        if (IsEditable)
        {
            Text = texte;
            return true;
        }
        return false;
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_fieldButton != null) _fieldButton.Click -= FieldButton_Click;
        if (_popup != null) _popup.Opened -= Popup_Opened;
        if (_popup != null) _popup.Closed -= Popup_Closed;
        if (_listBox != null)
        {
            _listBox.SelectionChanged -= ListBox_SelectionChanged;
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

        // Parties du template XAML (v59, lot 4B) : contrat
        // PART_ déclaré par les [TemplatePart] de la classe.
        _fieldButton = GetTemplateChild("PART_FieldButton") as Controls.Button;
        _popup = GetTemplateChild("PART_Popup") as Popup;
        _listBox = GetTemplateChild("PART_ListBox") as Controls.ListBox;
        _displayText = GetTemplateChild("PART_DisplayText") as Controls.TextBlock;
        _editBox = GetTemplateChild("PART_EditBox") as Controls.TextBox;
        _editWatermark = GetTemplateChild("PART_EditWatermark") as Controls.TextBlock;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;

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
            // Vue dédiée (v59, lot 4B) : posée en code, le
            // template XAML ne lie plus ItemsSource à la source
            // hôte (sa vue par défaut partagée ne doit jamais
            // porter notre filtre). Posée avant l'abonnement
            // SelectionChanged : l'attache de la vue ne doit pas
            // router un changement de sélection fabriqué.
            // Pas de synchronisation avec l'élément courant de la
            // vue : par défaut (null), un Selector lié à une
            // CollectionView suit sa monnaie — au Refresh du
            // filtre, la monnaie saute au premier item visible et
            // la ListBox « sélectionne » sans geste, ce que
            // ListBox_SelectionChanged routait en choix explicite
            // (L4B-06 : taper forçait la sélection). La sélection
            // est pilotée par SyncSelection/SyncListBoxHighlight.
            _listBox.IsSynchronizedWithCurrentItem = false;
            _listBox.ItemsSource = _vueDediee;
            // Template de la liste (scrollbar custom) : gardé en
            // code (BuildDropDownListTemplate, bindings
            // Source = ce contrôle — voir son résumé). Posé
            // seulement si le template consommateur n'en a pas
            // posé un lui-même (valeur locale ou du template
            // parent) : avant la conversion, un template
            // consommateur gardait son template de liste, seul
            // le template par défaut imposait le nôtre — on ne
            // casse pas cette liberté en silence.
            BaseValueSource sourceTemplate = DependencyPropertyHelper
                .GetValueSource(_listBox, Controls.Control.TemplateProperty).BaseValueSource;
            if (sourceTemplate != BaseValueSource.Local
                && sourceTemplate != BaseValueSource.ParentTemplate)
                _listBox.Template = BuildDropDownListTemplate();
            // Style des lignes : couleurs de sélection lisibles (voir
            // BuildDropDownItemStyle) — posé ici, pas dans le template,
            // parce que les bindings ont besoin de ce ComboBox-ci.
            _listBox.ItemContainerStyle = BuildDropDownItemStyle();
            // La sélection de la ListBox interne (clic, flèches) est
            // routée vers la synchronisation centrale (v56) : voir
            // ListBox_SelectionChanged.
            _listBox.SelectionChanged += ListBox_SelectionChanged;
            _listBox.PreviewMouseLeftButtonUp += ListBox_PreviewMouseLeftButtonUp;
            _listBox.KeyDown += ListBox_KeyDown;
            // Molette (nouveau v38) : handledEventsToo = true, voir
            // DropDownList_PreviewMouseWheel.
            _listBox.AddHandler(UIElement.PreviewMouseWheelEvent,
                new MouseWheelEventHandler(DropDownList_PreviewMouseWheel), true);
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
        Controls.Grid? grilleRacine = GetTemplateChild("PART_FieldGrid") as Controls.Grid;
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

        // Surlignage sur la bonne occurrence + défilement jusqu'à
        // elle (v58, item 5 : les doublons égaux surlignaient la
        // première ligne au lieu de celle de SelectedIndex).
        SyncListBoxHighlight(defiler: true);

        // La liste doit suivre le champ quand on défile :
        // PopupFollowHelper (Common.cs) tient le suivi et la
        // garde VIE-02.
        _suiviPopup.DemarrerSuivi();
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        _suiviPopup.ArreterSuivi();
        if (_rendreFocusALaFermeture)
        {
            _rendreFocusALaFermeture = false;
            Focus();
        }
        // La liste se referme : on retire le filtre pour la prochaine
        // ouverture (tous les éléments reviennent).
        ClearFilter();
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
            Value = PinceauHelper.Gele(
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

    // Sélection dans la ListBox interne (clic ou flèches) : on la
    // route vers la synchronisation centrale, qui met à jour
    // SelectedIndex / SelectedValue et lève NOTRE SelectionChanged.
    // L'événement de la ListBox est marqué Handled pour qu'il ne
    // remonte pas jusqu'à l'application en double. Un effacement
    // automatique de la ListBox (AddedItems vide, ex. items retirés)
    // est ignoré : c'est la synchro centrale qui décide des
    // effacements, à partir d'ItemsSource.
    private void ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        e.Handled = true;
        if (_isSyncingSelection) return;
        if (e.AddedItems.Count == 0) return;
        // Index de la ligne cliquée, pas premier égal (v57, C19) :
        // cliquer le deuxième « a » de ["a", "a", "b"] choisit
        // l'index 1 et lève SelectionChanged, comme le Selector.
        RequestExplicitItem(e.AddedItems[0]);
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

    /// <summary>OnKeyDown(KeyEventArgs).</summary>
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
    /// Largeur désirée fixe (v58, harmonisation RA5.8 — même
    /// principe que PasswordRevealCustom, demande de Samuel :
    /// « même principe pour toutes les zones de texte »). Avant,
    /// le plafond MinWidth ne s'appliquait que si le conteneur
    /// donnait une largeur infinie ; avec une largeur finie
    /// (StackPanel, colonne Auto mesurée finie...), la largeur
    /// désirée suivait le texte choisi ou tapé et le champ grandissait.
    /// Maintenant, quand Width est Auto, la largeur désirée est
    /// MinWidth (200 par défaut, RA5.7), quelle que soit la
    /// contrainte : le contenu ne pilote plus jamais la
    /// largeur, en mode éditable le texte défile dans le champ interne (editBox, NoWrap + défilement sans barre, posé dans le template) ; en mode fermé le texte affiché est tronqué par sa colonne, comme avant à largeur égale. Width explicite : inchangé (le
    /// système de layout l'applique). Parent qui étire
    /// (Stretch) : inchangé (l'arrangement impose la largeur
    /// du parent, fixe elle aussi). Hauteur : inchangée.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);
        size.Width = LargeurDesireeFixe(Width, MinWidth, size.Width);
        return size;
    }

    // Largeur désirée quand Width est Auto : MinWidth sain,
    // sinon la taille de base 200 (RA5.7). Width explicite :
    // largeur de base inchangée (le layout applique Width).
    // Même mécanisme que PasswordRevealCustom (RA5.8).
    internal static double LargeurDesireeFixe(double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0) return 200.0;
        return minWidth;
    }

    #endregion

    #region Template

    // Template principal : en XAML (Model/ComboBoxCustom.xaml,
    // v59 lot 4B) — grille PART_FieldGrid, bordure
    // PART_GlowBorder, bouton PART_FieldButton (sous-template
    // ressource ComboBoxFieldButtonTemplate), textes
    // PART_DisplayText / PART_EditWatermark, champ
    // PART_EditBox, PART_Popup + PART_ListBox. Restent en
    // code, posés dans OnApplyTemplate : le template de la
    // liste ci-dessous et le style des lignes
    // (BuildDropDownItemStyle) — bindings Source = ce
    // contrôle, intransposables en AncestorType à travers le
    // Popup (précédent Pagination, lot 2).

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
    /// transparent, pas de bordure — posés sur PART_ListBox dans
    /// le template XAML) : le cadre visible de la liste reste la
    /// bordure du Popup (dropBorder du XAML).
    ///
    /// Gardé en code à la conversion XAML (v59, lot 4B,
    /// précédent Pagination) : ses bindings mélangent deux
    /// TemplatedParent — la ListBox (Background, BorderBrush,
    /// BorderThickness, Padding, SnapsToDevicePixels) et ce
    /// ComboBox-ci (CornerRadius + les 12 propriétés ScrollBar*,
    /// Source = this). Une ressource XAML devrait relier le
    /// second groupe par AncestorType, qui ne traverse pas la
    /// frontière du Popup : la conversion fidèle est impossible
    /// en déclaratif, le code reste la source. Posé sur
    /// PART_ListBox dans OnApplyTemplate.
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

    #endregion
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="ComboBoxCustom"/> :
/// motif ExpandCollapse (ouverture du menu) et motif Value (texte
/// de l'élément choisi, ou texte tapé en mode éditable). Les
/// éléments du menu sont des données sans élément visuel propre :
/// aucun peer d'élément n'est exposé, le motif Selection n'est
/// donc pas offert.
/// </summary>
public class ComboBoxCustomAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>Crée le peer pour le ComboBox donné.</summary>
    public ComboBoxCustomAutomationPeer(ComboBoxCustom owner) : base(owner) { }

    private ComboBoxCustom Controle => (ComboBoxCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ComboBoxCustom);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.ExpandCollapse || patternInterface == PatternInterface.Value)
            return this;
        return base.GetPattern(patternInterface);
    }

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetNameCore de base passe par
    // LabeledBy (GetName du peer étiquette) et GetPlainText
    // (Content.ToString d'un ContentControl), le
    // GetHelpTextCore de base par le ToolTip FrameworkElement
    // et son GetPlainText. Repli gardé : les valeurs posées
    // par AutomationProperties, lues directement.
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => new List<AutomationPeer>();

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => Controle.IsDropDownOpen
        ? ExpandCollapseState.Expanded
        : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public void Expand()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.IsDropDownOpen = true;
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.IsDropDownOpen = false;
    }

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled;

    /// <inheritdoc/>
    public string Value => Controle.TexteValeurUIA();

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        if (!Controle.EssayerSelectionnerTexteUIA(value ?? string.Empty))
            throw new ArgumentException("Aucun élément ne porte ce texte.", nameof(value));
    }
}

/// <summary>
/// Convertisseur du template des items de
/// <see cref="ComboBoxCustom"/> : valeurs = (item,
/// DisplayMemberPath), retour = texte d'affichage résolu par la
/// résolution gardée de la librairie (même que le champ fermé).
/// Remplace le DisplayMemberPath de WPF sur la liste interne :
/// le moteur de binding de WPF énumère les items
/// <see cref="System.Collections.IDictionary"/> sans protection
/// (un dictionnaire hostile crashait l'ouverture du dropdown,
/// scénario L2A-02).
/// </summary>
public class ComboBoxDisplayTextConverter : IMultiValueConverter
{
    /// <inheritdoc/>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        object? item = values.Length > 0 ? values[0] : null;
        string? chemin = values.Length > 1 ? values[1] as string : null;
        return ComboBoxCustom.ResoudreTexteAffiche(item, chemin);
    }

    /// <inheritdoc/>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
