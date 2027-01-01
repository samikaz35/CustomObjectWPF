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
/// synchronisées :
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
/// Hors limites : effacer, pas borner.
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
/// Vue dédiée : la liste déroulée affiche une
/// vue sûre propre au contrôle (VueSure, R-08), posée sur le cache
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
[TemplatePart(Name = "PART_DisplayAccess", Type = typeof(AccessText))]
[TemplatePart(Name = "PART_EditBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_EditWatermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_Popup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_ListBox", Type = typeof(ListeSuggestions))]
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class ComboBoxCustom : Control
{
    // Le template vit en XAML (Model/ComboBoxCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ComboBoxCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static ComboBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ComboBoxCustom),
            new FrameworkPropertyMetadata(typeof(ComboBoxCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(ComboBoxCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(ComboBoxCustom));
        // Lot 277 : fond blanc / bordure grise par défaut en
        // métadonnées, pas en valeur locale du constructeur :
        // une valeur locale (SetCurrentValue) battait le
        // DynamicResource posé en XAML par l'utilisateur
        // (sélecteur de thème vitrine blanc sur blanc).
        // En métadonnées, XAML/Style gagnent toujours ;
        // sans pose, le défaut blanc/noir reste.
        BackgroundProperty.OverrideMetadata(typeof(ComboBoxCustom),
            new FrameworkPropertyMetadata(Media.Brushes.White));
        BorderBrushProperty.OverrideMetadata(typeof(ComboBoxCustom),
            new FrameworkPropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FFABADB3"))));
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
            new PropertyMetadata(null, OnItemsSourceChanged, FreezableHelper.CoercerContenuPour(() => ItemsSourceProperty)));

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
    /// sens par défaut. Poser un index valide choisit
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
    /// défaut. Lecture : la valeur du chemin sur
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
    /// élément. Défaut : "" (vide) = SelectedValue est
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
    /// Défaut : ThemeAccent du thème actif (cyan #FF00D1FF sans thème, comme ListBoxCustom).
    /// </summary>
    public static readonly DependencyProperty SelectedItemBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBackground),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => SelectedItemBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de l'élément choisi dans la liste déroulante.
    /// Défaut : ThemeAccentForeground du thème actif (noir sans thème).
    /// </summary>
    public static readonly DependencyProperty SelectedItemForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemForeground),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(Media.Brushes.Black, null, FreezableHelper.CoercerPour(() => SelectedItemForegroundProperty)));

    /// <summary>
    /// Couleur de la bordure de l'élément choisi dans la liste déroulante.
    /// Défaut : ThemeAccent du thème actif (cyan sans thème, comme ListBoxCustom).
    /// </summary>
    public static readonly DependencyProperty SelectedItemBorderBrushProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBorderBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => SelectedItemBorderBrushProperty)));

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
        if (d is ComboBoxCustom combo)
        {
            combo.RefreshEditable();
            // Opt-in exposition fermée actif liste fermée : le
            // champ d'édition apparaît/disparaît dans un
            // ensemble d'enfants sans items ; même invalidation
            // dédiée que la bascule d'exposition. Sinon chemin
            // d'origine inchangé.
            if (!combo.ExposeItemsToAutomationWhenClosed && !combo.IsDropDownOpen)
                combo.InvaliderEnfantsExpositionUIA();
            else
                combo.InvaliderPeerUIA();
        }
    }

    /// <summary>
    /// Texte affiché quand rien n'est choisi (ex. « Choisir… »). "Choisir...").
    /// </summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(ComboBoxCustom),
            new PropertyMetadata("Choisir...", OnPlaceholderAliasChanged, CoercePlaceholder));
    // Coercition Placeholder (fuzz équipe 4, 2026-12-06) :
    // même plafond 256 que les watermarks frères (mesure du
    // texte d'aide bornée) ; null préservé.
    private static object CoercePlaceholder(DependencyObject d, object baseValue)
    {
        if (baseValue is not string texte || texte.Length <= 256) return baseValue;
        return texte.Substring(0, char.IsHighSurrogate(texte[255]) ? 255 : 256);
    }

    /// <summary>
    /// Couleur du Placeholder. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty PlaceholderColorProperty =
        DependencyProperty.Register(
            nameof(PlaceholderColor),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), OnPlaceholderColorAliasChanged, FreezableHelper.CoercerPour(() => PlaceholderColorProperty)));

    /// <summary>
    /// Watermark, le nom principal (rapport Samuel
    /// 2026-12-16 : uniformiser sur Watermark, le nom des
    /// autres champs). Même valeur, synchronisée dans les
    /// deux sens ; Placeholder reste supporté (aucune casse).
    /// Poser l'un pose l'autre.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(ComboBoxCustom),
            new PropertyMetadata("Choisir...", OnWatermarkAliasChanged, CoercePlaceholder));

    /// <summary>WatermarkColor, le nom principal (même valeur que PlaceholderColor, synchronisée).</summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), OnWatermarkColorAliasChanged, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

    private bool _syncAliasWatermark;

    private static void OnPlaceholderAliasChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ComboBoxCustom combo) return;
        if (!combo._syncAliasWatermark)
        {
            combo._syncAliasWatermark = true;
            try { combo.SetCurrentValue(WatermarkProperty, e.NewValue); }
            finally { combo._syncAliasWatermark = false; }
        }
        combo.RefreshDisplayText();
    }

    private static void OnWatermarkAliasChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ComboBoxCustom combo || combo._syncAliasWatermark) return;
        combo._syncAliasWatermark = true;
        try { combo.SetCurrentValue(PlaceholderProperty, e.NewValue); }
        finally { combo._syncAliasWatermark = false; }
        combo.RefreshDisplayText();
    }

    private static void OnPlaceholderColorAliasChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ComboBoxCustom combo || combo._syncAliasWatermark) return;
        combo._syncAliasWatermark = true;
        try { combo.SetCurrentValue(WatermarkColorProperty, e.NewValue); }
        finally { combo._syncAliasWatermark = false; }
    }

    private static void OnWatermarkColorAliasChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ComboBoxCustom combo || combo._syncAliasWatermark) return;
        combo._syncAliasWatermark = true;
        try { combo.SetCurrentValue(PlaceholderColorProperty, e.NewValue); }
        finally { combo._syncAliasWatermark = false; }
    }

    /// <summary>
    /// Hauteur max de la liste déroulée (au-delà, elle défile).
    /// Défaut : 200.
    /// </summary>
    public static readonly DependencyProperty MaxDropDownHeightProperty =
        DependencyProperty.Register(
            nameof(MaxDropDownHeight),
            typeof(double),
            typeof(ComboBoxCustom),
            new PropertyMetadata(200.0, null, CoerceMaxDropDownHeight));

    /// <summary>
    /// Coins arrondis du champ (et de la liste). 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ComboBoxCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCornerRadius));
    // Coercition des coins (re-vérification cycle de
    // vie/hostiles 2026-12-06, harmonisation RA5.8 avec les
    // contrôles déjà coercés) : rayons NaN/infinis/négatifs
    // assainis par BornesSecurite.CoinsSurs.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        return baseValue is CornerRadius coins ? BornesSecurite.CoinsSurs(coins) : baseValue;
    }


    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush, null, FreezableHelper.CoercerPour(() => ScrollBarThumbBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush, null, FreezableHelper.CoercerPour(() => ScrollBarTrackBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush, null, FreezableHelper.CoercerPour(() => ScrollBarHoverBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush, null, FreezableHelper.CoercerPour(() => ScrollBarPressedBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth, null, CoerceScrollBarWidth));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity, null, CoerceScrollBarOpacity));

    // Coercitions de taille/opacité (re-vérification cycle de
    // vie/hostiles 2026-12-06, harmonisation RA5.8 avec
    // ScrollViewerCustom/AutoCompleteBoxCustom/SearchBoxCustom) :
    // sans elles, NaN/infini/extrêmes restaient en valeur
    // effective et ne retombaient que par la coercition du
    // ScrollViewer interne du template.
    private static object CoerceScrollBarWidth(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return Compat.EstFini(v) ? Compat.Borner(v, 0.0, 200.0) : ScrollViewerCustom.DefaultScrollBarWidth;
    }

    private static object CoerceScrollBarOpacity(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsNaN(v) ? ScrollViewerCustom.DefaultScrollBarOpacity : Compat.Borner(v, 0.0, 1.0);
    }

    private static object CoerceMaxDropDownHeight(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 200.0);
    }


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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste déroulée (quand
    /// ShowArrowButtons est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowHoverBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowForegroundProperty)));

    /// <summary>
    /// L'arbitrage molette maison de la liste déroulée est-il actif ?
    /// Vrai par défaut (comportement actuel, nouveau v59) : la
    /// molette sur la liste ouverte défile la liste en tunnel
    /// (WheelScrollHelper : lignes par cran, Shift+molette
    /// horizontal, relais aux bouts) avant tout ancêtre. Faux :
    /// notre interception tunnel ne fait rien et le comportement
    /// natif de base s'applique — le ScrollViewer de la liste
    /// défile en bulle (molette verticale seulement : Shift+molette
    /// ne défile plus en horizontal) et consomme l'événement aux
    /// bouts, comme un ComboBox WPF plain. La molette fermé +
    /// focusé qui change la sélection (parité ComboBox WPF,
    /// nouveau v59) n'est PAS touchée par cette propriété : c'est
    /// un comportement bulle natif, pas notre arbitrage tunnel.
    /// </summary>
    public static readonly DependencyProperty WheelScrollEnabledProperty =
        DependencyProperty.Register(
            nameof(WheelScrollEnabled),
            typeof(bool),
            typeof(ComboBoxCustom),
            new PropertyMetadata(true));

    /// <summary>
    /// Les items sont-ils exposés aux clients d'accessibilité
    /// (UIA) quand la liste est FERMÉE ? Vrai par défaut
    /// (comportement actuel) : un peer virtuel par item visible,
    /// liste fermée comme ouverte, comme le Selector de WPF — un
    /// lecteur d'écran navigue et choisit sans ouvrir la liste.
    /// Faux (opt-in, pensé pour les très grosses listes) : liste
    /// fermée, le peer du ComboBox n'expose aucun item (seul le
    /// champ d'édition reste, en mode éditable) ; l'ouverture
    /// expose tous les items comme d'habitude, la fermeture les
    /// retire. Pourquoi : sous un vrai client d'accessibilité,
    /// chaque changement de source ou de sélection liste fermée
    /// fait relire tous les peers d'items par le client
    /// (~0,11 ms par item mesuré : 100 000 items = ~11 s par
    /// changement) ; sans exposition fermée, ce coût tombe à
    /// presque rien et ne se paie qu'à l'ouverture. Rien d'autre
    /// ne change, dans les deux cas : sélection (clavier,
    /// molette fermé + focusé, code, Binding), motifs Value
    /// (texte choisi), Selection (GetSelection rend toujours le
    /// peer de l'item choisi), ExpandCollapse et ItemContainer
    /// restent fonctionnels liste fermée, sauf
    /// FindItemByProperty qui respecte l'opt-out (SEC
    /// UIA-06 : fermé + opt-out = aucune recherche) ;
    /// un peer d'item déjà détenu par un client reste utilisable
    /// (Select/Invoke). Basculer la propriété liste fermée
    /// notifie les clients (l'arbre est relu) ; la basculer
    /// liste ouverte prend effet à la fermeture. Poser faux
    /// AVANT une grosse ItemsSource évite la première marche ;
    /// revenir à vrai liste fermée ré-expose tout d'un coup (la
    /// relecture du client se paie alors une fois).
    /// </summary>
    public static readonly DependencyProperty ExposeItemsToAutomationWhenClosedProperty =
        DependencyProperty.Register(
            nameof(ExposeItemsToAutomationWhenClosed),
            typeof(bool),
            typeof(ComboBoxCustom),
            new PropertyMetadata(true, OnExposeItemsToAutomationWhenClosedChanged));

    private static void OnExposeItemsToAutomationWhenClosedChanged(
        DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Liste ouverte, les enfants UIA ne changent pas (items
        // exposés dans les deux cas) : aucune invalidation, l'effet
        // prend à la fermeture (OnIsDropDownOpenChanged invalide).
        // Liste fermée, l'ensemble d'enfants change sans aucun
        // changement visuel : invalidation dédiée (enfants marqués
        // invalides + InvalidatePeer si un client écoute la
        // structure), sinon le cache d'enfants du peer servirait
        // l'ancien ensemble.
        if (d is ComboBoxCustom combo && !combo.IsDropDownOpen)
            combo.InvaliderEnfantsExpositionUIA();
    }

    // --- Badge : comme le Neon, les 4 propriétés
    // sont déclarées sur chaque contrôle, mais le rendu est
    // factorisé dans BadgeHelper (Common.cs). BadgeText null
    // (défaut) = pas de pastille du tout ; BadgeText vide = simple
    // point 12 x 12 ; sinon le texte s'affiche dans la pastille.
    // BadgeBackground null = rouge vif #FFE53935, BadgeForeground
    // null = blanc (les retombées sont appliquées par UpdateBadge).

    // Validation (nouveau v61) : verdict de l'app + message,
    // mécanisme partagé ValidationHelper (Common.cs), miroir
    // du Badge. ValidationState null = éteint (aucun espace) ;
    // état non null = espace du message alloué immédiatement,
    // hauteur constante ensuite (aucun saut de layout).
    /// <summary>
    /// Verdict de validation posé par l'application : Normal,
    /// Error ou Success. null (défaut) = validation éteinte :
    /// aucun espace réservé, aucune bordure spéciale. Dès
    /// qu'un état non null est posé, l'espace du message est
    /// alloué immédiatement et ne change plus de hauteur
    /// entre Normal, Error et Success. La librairie ne
    /// produit jamais ce verdict : les règles (« champ
    /// requis », « pas de négatifs ») restent à l'app ; elle
    /// combine seulement ce verdict avec ses règles internes
    /// opt-in existantes dans EffectiveValidationState.
    /// </summary>
    public static readonly DependencyProperty ValidationStateProperty =
        DependencyProperty.Register(
            nameof(ValidationState),
            typeof(ValidationState?),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, ValidationHelper.CoercerEtat));

    /// <summary>
    /// Message affiché dans la rangée réservée quand l'état
    /// effectif est Error ou Success. null ou vide (défaut) =
    /// bordure seule (sauf message interne du masque/regex en
    /// Error). Un message plus long que ValidationMessageLines
    /// lignes est tronqué « … » : la hauteur ne grandit
    /// jamais. L'affichage est borné à 1 000 caractères
    /// (la propriété, elle, n'est jamais modifiée).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageProperty =
        DependencyProperty.Register(
            nameof(ValidationMessage),
            typeof(string),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged));

    /// <summary>
    /// État réellement rendu : verdict de l'app combiné aux
    /// règles internes existantes (Error interne gagne sur
    /// Success de l'app ; un Succès ne vient jamais d'une
    /// règle interne seule). null = validation éteinte.
    /// Lecture seule : l'app le lit (ex. bouton « Envoyer »
    /// actif seulement si aucun champ n'est en Error).
    /// </summary>
    private static readonly DependencyPropertyKey EffectiveValidationStatePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(EffectiveValidationState),
            typeof(ValidationState?),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance EffectiveValidationState.</summary>
    public static readonly DependencyProperty EffectiveValidationStateProperty =
        EffectiveValidationStatePropertyKey.DependencyProperty;

    /// <summary>
    /// Position du message par rapport au champ : Below
    /// (défaut, sous le champ) ou Above (au-dessus). La
    /// hauteur réservée est la même dans les deux cas.
    /// </summary>
    public static readonly DependencyProperty ValidationMessagePositionProperty =
        DependencyProperty.Register(
            nameof(ValidationMessagePosition),
            typeof(ValidationMessagePosition),
            typeof(ComboBoxCustom),
            new PropertyMetadata(ValidationMessagePosition.Below, OnValidationPropertyChanged, ValidationHelper.CoercerPosition));

    /// <summary>
    /// Hauteur réservée du message, en lignes de la police du
    /// champ. Défaut 1, borné [1, 5] : au-delà, le message
    /// est tronqué « … », jamais de croissance.
    /// </summary>
    public static readonly DependencyProperty ValidationMessageLinesProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageLines),
            typeof(int),
            typeof(ComboBoxCustom),
            new PropertyMetadata(1, OnValidationPropertyChanged, ValidationHelper.CoercerLignes));

    /// <summary>
    /// Couleur d'erreur (bordure + message). null (défaut) =
    /// rouge classique gelé #FFE53935. Aucun câblage
    /// automatique au thème : pour suivre le thème, lier
    /// soi-même {DynamicResource ThemeError}.
    /// </summary>
    public static readonly DependencyProperty ValidationErrorBrushProperty =
        DependencyProperty.Register(
            nameof(ValidationErrorBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationErrorBrushProperty)));

    /// <summary>
    /// Couleur de succès (bordure + message). null (défaut) =
    /// vert classique gelé #FF43A047. Pour suivre le thème,
    /// lier soi-même {DynamicResource ThemeSuccess}.
    /// </summary>
    public static readonly DependencyProperty ValidationSuccessBrushProperty =
        DependencyProperty.Register(
            nameof(ValidationSuccessBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationMessageForegroundProperty)));

    /// <summary>
    /// Affiche le glyphe d'état (« ⚠ » en Error, « ✓ » en
    /// Success) devant le message. Vrai par défaut : la
    /// couleur seule ne doit pas porter l'information.
    /// </summary>
    public static readonly DependencyProperty ShowValidationIconProperty =
        DependencyProperty.Register(
            nameof(ShowValidationIcon),
            typeof(bool),
            typeof(ComboBoxCustom),
            new PropertyMetadata(true, OnValidationPropertyChanged));

    /// <summary>
    /// Affiche ValidationMessage aussi en état Normal. Faux
    /// par défaut (rapport Samuel v0.1.87) : en Normal, aucun
    /// message ne s'affiche — la rangée reste réservée
    /// (Hidden, aucun saut de layout entre Normal, Error et
    /// Success), seul le texte est masqué. Vrai = l'app qui
    /// veut un message en Normal l'affiche, sans glyphe.
    /// </summary>
    public static readonly DependencyProperty ShowNormalValidationMessageProperty =
        DependencyProperty.Register(
            nameof(ShowNormalValidationMessage),
            typeof(bool),
            typeof(ComboBoxCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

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
        if (d is ComboBoxCustom combo)
        {
            combo.RefreshBadge();
            UiaHelper.LeverChangementStatutBadge(combo, e.OldValue as string, e.NewValue as string);
        }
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
            new PropertyMetadata(null, OnBadgeBackgroundChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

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
            new PropertyMetadata(null, OnBadgeForegroundChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ComboBoxCustom),
            new PropertyMetadata(null, OnBadgeBorderBrushChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ComboBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeBorderThicknessChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;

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
    /// (Selector.SelectionChanged). Levée une seule fois
    /// par changement effectif de sélection : reposer la même
    /// sélection (même élément au même index), ou un remplacement
    /// de liste qui garde le même élément, ne lève rien. Passer
    /// d'un élément à un autre élément égal — doublons, ex.
    /// ["a", "a", "b"] de l'index 0 à l'index 1 — lève, comme le
    /// Selector de WPF : la comparaison tient compte de l'index,
    /// pas seulement de l'égalité des éléments.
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
    /// .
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
    /// .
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

    /// <summary>
    /// Se déclenche quand un collage ou un dépôt est refusé EN
    /// ENTIER par un plafond de la librairie :
    /// plafond global de texte dépassé (e.Reason = GlobalLimit,
    /// e.AttemptedLength = caractères tentés, e.Capacity = le
    /// plafond) ou contenu illisible (FormatRefused). Rien n'est
    /// inséré, le champ est inchangé. Vaut pour le champ
    /// d'édition (mode éditable) : c'est lui qui reçoit le
    /// collage, l'événement part du ComboBox. Événement de
    /// geste : non retenu pendant un scope SilentUpdate. Remonte
    /// (Bubble) : un ancêtre peut l'observer.
    /// En XAML : PasteRefused="MonChamp_PasteRefused".
    /// En code : monChamp.PasteRefused += (s, e) => Avertir(e.Reason);
    /// </summary>
    public static readonly RoutedEvent PasteRefusedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PasteRefused),
            RoutingStrategy.Bubble,
            typeof(PasteRefusedEventHandler),
            typeof(ComboBoxCustom));

    /// <summary>PasteRefused.</summary>
    public event PasteRefusedEventHandler PasteRefused
    {
        add => AddHandler(PasteRefusedEvent, value);
        remove => RemoveHandler(PasteRefusedEvent, value);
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
    /// (défaut). Bindable dans les deux sens par défaut.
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
    /// Bindable dans les deux sens par défaut. Poser une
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
    /// . Null-safe : un maillon manquant donne null.
    /// </summary>
    [Category("Données")]
    [Description("Le chemin qui extrait SelectedValue de chaque élément : \"Id\", \"Genre.Id\", \"Extra[note]\"… Défaut : \"\" = l'élément lui-même (nouveau v56).")]
    public string SelectedValuePath
    {
        get => (string)GetValue(SelectedValuePathProperty);
        set => SetValue(SelectedValuePathProperty, value);
    }

    /// <summary>
    /// Le texte du champ : le texte tapé en mode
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

    /// <summary>Alias de WatermarkColor (gardé, synchronisé).</summary>
    [Category("Apparence")]
    [Description("Alias de WatermarkColor.")]
    public Brush PlaceholderColor
    {
        get => (Brush)GetValue(PlaceholderColorProperty);
        set => SetValue(PlaceholderColorProperty, value);
    }

    /// <summary>Texte affiché quand rien n'est choisi (Placeholder : alias synchronisé, gardé).</summary>
    [Category("Texte")]
    [Description("Texte affiché quand rien n'est choisi.")]
    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    /// <summary>Couleur du Watermark (PlaceholderColor : alias synchronisé, gardé).</summary>
    [Category("Apparence")]
    [Description("Couleur du Watermark.")]
    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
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

    // Scrollbar de la liste déroulée : transmises au
    // ScrollViewerCustom interne du template de la liste (voir
    // BuildDropDownListTemplate).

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

    /// <summary>L'arbitrage molette maison de la liste déroulée est-il actif ? Vrai par défaut ; faux = défilement natif WPF de la liste. Le changement de sélection à la molette fermé + focusé reste actif dans les deux cas (parité native).</summary>
    [Category("Comportement")]
    [Description("L'arbitrage molette maison de la liste déroulée est-il actif ? Vrai par défaut (nouveau v59) ; faux = défilement natif WPF de la liste. Le changement de sélection à la molette fermé + focusé reste actif dans les deux cas (parité native).")]
    public bool WheelScrollEnabled
    {
        get => (bool)GetValue(WheelScrollEnabledProperty);
        set => SetValue(WheelScrollEnabledProperty, value);
    }

    /// <summary>
    /// Les items sont-ils exposés aux clients d'accessibilité
    /// (UIA) quand la liste est fermée ? Vrai par défaut
    /// (navigation lecteur d'écran sans ouvrir). Faux : aucun
    /// item exposé liste fermée (grosses listes : pas de
    /// relecture de tous les items par le client à chaque
    /// changement), exposition complète dès l'ouverture ;
    /// sélection, clavier et motifs Value/Selection inchangés.
    /// </summary>
    [Category("Comportement")]
    [Description("Les items sont-ils exposés aux clients d'accessibilité (UIA) quand la liste est fermée ? Vrai par défaut. Faux : aucun item exposé liste fermée (grosses listes), exposition complète dès l'ouverture.")]
    public bool ExposeItemsToAutomationWhenClosed
    {
        get => (bool)GetValue(ExposeItemsToAutomationWhenClosedProperty);
        set => SetValue(ExposeItemsToAutomationWhenClosedProperty, value);
    }

    // Badge : rendu factorisé dans BadgeHelper.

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

    /// <summary>Verdict de validation de l'app (null = éteint).</summary>
    [Category("Validation")]
    [Description("Verdict de validation posé par l'application : Normal, Error ou Success. null = validation éteinte, aucun espace réservé.")]
    public ValidationState? ValidationState
    {
        get => (ValidationState?)GetValue(ValidationStateProperty);
        set => SetValue(ValidationStateProperty, value);
    }

    /// <summary>Message affiché quand l'état effectif est Error ou Success.</summary>
    [Category("Validation")]
    [Description("Message affiché dans la rangée réservée quand l'état effectif est Error ou Success. null = bordure seule.")]
    public string? ValidationMessage
    {
        get => (string?)GetValue(ValidationMessageProperty);
        set => SetValue(ValidationMessageProperty, value);
    }

    /// <summary>État effectif rendu (app + règles internes). Lecture seule.</summary>
    [Category("Validation")]
    [Description("État réellement rendu : verdict de l'app combiné aux règles internes. Lecture seule.")]
    public ValidationState? EffectiveValidationState
        => (ValidationState?)GetValue(EffectiveValidationStateProperty);

    /// <summary>Position du message (Below par défaut, ou Above).</summary>
    [Category("Validation")]
    [Description("Position du message par rapport au champ : Below (défaut) ou Above.")]
    public ValidationMessagePosition ValidationMessagePosition
    {
        get => (ValidationMessagePosition)GetValue(ValidationMessagePositionProperty);
        set => SetValue(ValidationMessagePositionProperty, value);
    }

    /// <summary>Hauteur réservée du message, en lignes (1 par défaut, borné [1, 5]).</summary>
    [Category("Validation")]
    [Description("Hauteur réservée du message, en lignes de la police du champ. Borné [1, 5], troncature au-delà.")]
    public int ValidationMessageLines
    {
        get => (int)GetValue(ValidationMessageLinesProperty);
        set => SetValue(ValidationMessageLinesProperty, value);
    }

    /// <summary>Couleur d'erreur (null = rouge classique #FFE53935).</summary>
    [Category("Validation")]
    [Description("Couleur d'erreur (bordure + message). null = rouge classique gelé #FFE53935.")]
    public Brush? ValidationErrorBrush
    {
        get => (Brush?)GetValue(ValidationErrorBrushProperty);
        set => SetValue(ValidationErrorBrushProperty, value);
    }

    /// <summary>Couleur de succès (null = vert classique #FF43A047).</summary>
    [Category("Validation")]
    [Description("Couleur de succès (bordure + message). null = vert classique gelé #FF43A047.")]
    public Brush? ValidationSuccessBrush
    {
        get => (Brush?)GetValue(ValidationSuccessBrushProperty);
        set => SetValue(ValidationSuccessBrushProperty, value);
    }

    /// <summary>Couleur du texte du message (null = pinceau de l'état).</summary>
    [Category("Validation")]
    [Description("Couleur du texte du message. null = le pinceau de l'état effectif.")]
    public Brush? ValidationMessageForeground
    {
        get => (Brush?)GetValue(ValidationMessageForegroundProperty);
        set => SetValue(ValidationMessageForegroundProperty, value);
    }

    /// <summary>Affiche le glyphe « ⚠ »/« ✓ » devant le message (vrai par défaut).</summary>
    [Category("Validation")]
    [Description("Affiche le glyphe d'état devant le message. Vrai par défaut.")]
    public bool ShowValidationIcon
    {
        get => (bool)GetValue(ShowValidationIconProperty);
        set => SetValue(ShowValidationIconProperty, value);
    }

    /// <summary>Affiche ValidationMessage aussi en état Normal (faux par défaut : aucun message en Normal, rangée réservée gardée).</summary>
    [Category("Validation")]
    [Description("Affiche ValidationMessage aussi en état Normal. Faux par défaut : aucun message en Normal, la rangée réservée reste allouée.")]
    public bool ShowNormalValidationMessage
    {
        get => (bool)GetValue(ShowNormalValidationMessageProperty);
        set => SetValue(ShowNormalValidationMessageProperty, value);
    }

    #endregion

    #region Champs

    private Controls.Button? _fieldButton;
    private Popup? _popup;
    // Exemption capture frère (patron ColorPickerCustom/
    // TimePickerCustom, harmonisation RA5.8) : pendant
    // qu'un Popup frère ouvert tient la capture, on reste
    // ouvert et on surveille la suite — capture rendue à
    // null ou revenue chez nous : recapture ; capture
    // partie hors de tout Popup : fermeture. Même
    // philosophie que l'exemption clavier
    // PopupFocusHelper (Popups.cs), côté souris.
    private bool _captureExemptee;
    private UIElement? _racineCapture;
    private MouseEventHandler? _surCaptureChangee;
    private KeyboardFocusChangedEventHandler? _surFocusCapture;
    private Popup? _popupFrereSurveille;
    private EventHandler? _surFermetureFrere;
    // Exemption focus frère (MAX-03, HORM-09, HORM-02) :
    // le focus accueilli par l'épisode d'un dropdown
    // frère ouvert (son Popup ou son champ) ne ferme pas
    // la liste — le natif ferme, mais le contrat
    // simultané de la librairie (exemption capture
    // ci-dessus, exemption focus AutoComplete/SearchBox)
    // exige la même tolérance côté clavier, sinon le
    // focus différé du frère fermait la liste que la
    // capture venait d'exempter. Surveillance de la
    // suite : focus revenu chez nous = désarmement ;
    // focus dans un autre épisode frère = on reste armé ;
    // frère fermé et focus rendu à son champ = retour
    // consommé une fois (la capture nous est rendue par
    // le réarmement souris, HORM-19) ; tout autre focus
    // en contenu principal = fermeture (VAL-63).
    private bool _surveillanceFocusArmee;
    private UIElement? _racineFocus;
    private KeyboardFocusChangedEventHandler? _surFocusFrere;
    private Popup? _popupFrereFocus;
    private EventHandler? _surFermetureFrereFocus;
    private DependencyObject? _proprietaireFrereFocus;
    private bool _retourFrereEnAttente;
    private Controls.ListBox? _listBox;
    private Controls.TextBlock? _displayText;
    // AccessText superposé : porte le marqueur et enregistre le
    // mnemonic ; le TextBlock d'affichage garde le contrat de
    // lecture TextBlock.Text (VAL-07 : la lecture sur AccessText
    // levait NRE aux journaux 69-71).
    private Controls.AccessText? _displayAccess;
    // Mnemonic du champ fermé (AK-01) : touche parsée du
    // texte affiché de l'item choisi (mode non éditable),
    // enregistrée auprès d'AccessKeyManager pendant que le
    // contrôle est chargé — le champ est un TextBlock dans
    // un Button (un AccessText y ouvrirait la liste au
    // lieu de focaliser, parité ComboBox natif rompue).
    private Controls.TextBox? _editBox;
    private Controls.TextBlock? _editWatermark;
    private bool _isUpdatingEditBox;

    // Vrai pendant que le contrôle pose lui-même Text : le
    // callback de Text ne doit pas relire cette pose comme une
    // demande de l'application (boucle).
    private bool _isSyncingText;

    // Synchronisation de la sélection : un seul cœur
    // (SyncSelection) met à jour SelectedItem / SelectedIndex /
    // SelectedValue ensemble. _isSyncingSelection empêche les
    // callbacks des trois DPs de se relancer en boucle pendant
    // que le cœur pose les valeurs. _itemsCache est la copie
    // matérialisée de ItemsSource (les index et les recherches
    // se font dedans, jamais dans la ListBox interne). Tant que
    // le cache est vide, une demande de sélection est gardée en
    // attente (_pendingKind) et appliquée quand les items
    // arrivent (piège load-order, RA6.1) : la dernière demande
    // gagnante écrase les précédentes.
    private bool _isSyncingSelection;
    // Dernier index posé par SyncSelection : la comparaison
    // d'index de SelectionChanged se fait contre lui, pas contre
    // le DP SelectedIndex — quand l'app pose SelectedIndex, le
    // DP vaut déjà la nouvelle valeur quand le callback roule,
    // l'ancien index y est perdu.
    private int _dernierIndexSynchronise = -1;

    // Cache STABLE : la liste n'est jamais remplacée, seulement
    // mutée en place (reconstruction au remplacement de source,
    // application incrémentale sur CollectionChanged) — la vue
    // dédiée ci-dessous, créée une fois sur ce cache, reste
    // valide toute la vie du contrôle.
    private readonly ListeSure _itemsCache = new(silencieuse: true);

    // Vue dédiée de la liste déroulée : posée sur le cache
    // stable, reçue par la ListBox interne comme ItemsSource en
    // code (OnApplyTemplate). Le filtre du mode éditable ne vit
    // que sur cette vue : avant, il était posé sur la vue par
    // défaut PARTAGÉE de la source hôte, ce qui filtrait les
    // autres contrôles bindés sur la même collection et
    // détruisait un filtre posé par l'hôte à la fermeture
    // (corruption d'état hôte). VueSure : la ListCollectionView
    // native hachait l'item hostile retiré pendant Refresh
    // (carte de hachage activée par le premier item bénin
    // restant) et levait avant le Reset — VueSure ne hache
    // jamais.
    private readonly CollectionView _vueDediee;
    // Vue dédiée à rafraîchir à la prochaine ouverture
    // (rafraîchissement différé liste fermée, VAL-08).
    private bool _vueSale;
    // Pièges it.8 : opérande du raccourci SyncListBoxHighlight
    // qui a levé ou valu null de façon inattendue (NRE 3979 :
    // GroupDescriptions de la CollectionView de base vaut null,
    // VueSure ne la redéfinit pas) et nombre de Refresh contenus
    // (EqualsEx hostile pendant la dé-liaison d'un conteneur,
    // R-08). Lus par le DIAG-R du harnais, journal seulement.
    private string? _diagOperandeRaccourciVue;
    private int _diagRefreshContenus;
    // Texte posé par l'application liste fermée (Text DP ou
    // Binding) : le filtre s'applique à l'ouverture. Le texte
    // restant après une fermeture (frappe filtrante) ne doit
    // PAS ré-appliquer le filtre retiré par Popup_Closed
    // (L4B-01/02/06 : réouverture filtrée à tort).
    private bool _textePoseFerme;
    // Dernier texte posé dans le champ par le code (poses sous
    // _isUpdatingEditBox) : un TextChanged du champ livré après
    // la pose (écho différé) compare égal et est ignoré — sans
    // ce garde, l'écho relisait la pose comme une frappe,
    // rouvrait la liste et consommait _textePoseFerme avant un
    // remplacement de source fermé (L4B-01).
    private string _texteEditBoxProgramme = string.Empty;
    // Frappe utilisateur en cours dans le champ : vrai de la
    // première frappe réelle (EditBox_TextChanged hors écho
    // programme) jusqu'à un geste de validation (Entrée, Échap,
    // clic/flèches liste, molette) ou une pose programme
    // (sélection, Text, bascule, nouveau focus).
    // RefreshDisplayText ne saute l'écriture du texte de
    // sélection que pendant une frappe en cours : un focus
    // restauré (transfert de bascule it.1, Tab, retour de
    // fermeture) n'est pas une frappe — la pose programme y
    // écrit le texte et sélectionne tout (R-09).
    private bool _frappeEnCours;

    private INotifyCollectionChanged? _observedCollection;
    private bool _collectionAbonnee;
    // Dernier événement CollectionChanged traité : référence
    // FAIBLE aux arguments — un accesseur remove hostile qui
    // lève laisse le délégué du manager sur la source, et le
    // réabonnement en ajoute un second : le même événement (même
    // instance d'arguments, vivante sur la pile de l'émission)
    // serait livré deux fois. La référence faible déduplique la
    // double livraison sans retenir les arguments (et leurs
    // items retirés) après l'émission.
    private WeakReference<NotifyCollectionChangedEventArgs>? _dernierEvenementTraite;
    // Sélection absente gardée prouvée sans égal dans le cache :
    // vrai seulement après un balayage complet qui n'a trouvé
    // aucun égal (pose, Revalidate, croissance). Permet au
    // chemin incrémental de ne tester que la tranche
    // ajoutée/remplacée au lieu de rebalayer tout le cache à
    // chaque Add (quadratique sur chargement avec sélection
    // absente). Remis à faux par SyncSelection dès qu'une
    // sélection présente ou effacée est posée.
    private bool _selectionAbsenteSansEgal;
    // Valeur en attente à rebalayer en entier : le chemin
    // incrémental ne teste que la tranche ajoutée/remplacée (les
    // items déjà présents ont déjà été balayés sans
    // correspondance) ; un changement de SelectedValuePath
    // invalide cette preuve (la correspondance se juge au
    // nouveau chemin) et force un balayage complet au prochain
    // changement de collection.
    private bool _rebalayerValeurEnAttente;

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

    // Pastille du badge : créée une seule fois par
    // BadgeHelper.CreateBadge, ajoutée à la grille racine du
    // template dans OnApplyTemplate (voir RefreshBadge).
    private Border? _badge;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Dernière position du contrôle à l'écran (pour faire suivre
    // la liste). Suivi de la Popup partagé : PopupFollowHelper
    // (Common.cs) tient la garde VIE-02, le suivi LayoutUpdated
    // et la fermeture au déchargement — avant, ce mécanisme
    // était recopié dans chaque contrôle à popup.
    private readonly PopupFollowHelper _suiviPopup;
    // Lot 278 : couleurs de sélection/placeholder reliées au thème
    // par défaut (ThemeAccent/ThemeAccentForeground/
    // ThemeForegroundSecondary), retombées historiques sans thème ;
    // une valeur posée par l'utilisateur gagne toujours.
    private readonly ThemeBrushFallback _themeSelectedBg;
    private readonly ThemeBrushFallback _themeSelectedFg;
    private readonly ThemeBrushFallback _themeSelectedBorder;
    private readonly ThemeBrushFallback _themePlaceholder;
    private bool _rendreFocusALaFermeture;
    // Suppression de la réouverture par GotFocus pendant une
    // restauration de focus de fermeture : EditBox_GotFocus
    // rouvrait immédiatement la liste que la fermeture venait de
    // fermer (Échap/Entrée/clic depuis la liste en mode éditable
    // : focus restauré sur l'EditBox -> GotFocus synchrone ->
    // IsDropDownOpen vrai).
    private int _restaurationFocusEnCours;

    #endregion

    #region Constructeur

    /// <summary>ComboBoxCustom().</summary>
    public ComboBoxCustom()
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
        // Mêmes défauts classiques que les autres champs (fond blanc,
        // bordure grise, taille de base). Posés avec SetCurrentValue :
        // un Style ou une valeur en XAML reprend le dessus normalement.
        // Background/BorderBrush : défauts en métadonnées (lot 277), pas en valeur locale.
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);
        // Padding 8,2,8,2 : même Padding que TextBoxCustom.
        // Le retrait bordure -> texte affiché est aligné en
        // code sur celui du TextBoxCustom (RefreshMargesTexte :
        // son Padding y est appliqué deux fois + inset natif
        // 2 px, soit 18 px au défaut, pas 8).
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

        // Retrait du parent popup ouvert : on ferme proprement au
        // déchargement (PopupFollowHelper, Common.cs).
        _themeSelectedBg = new ThemeBrushFallback(this, SelectedItemBackgroundProperty,
            ThemeManager.AccentKey,
            PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
        _themeSelectedFg = new ThemeBrushFallback(this, SelectedItemForegroundProperty,
            ThemeManager.AccentForegroundKey, Media.Brushes.Black);
        _themeSelectedBorder = new ThemeBrushFallback(this, SelectedItemBorderBrushProperty,
            ThemeManager.AccentKey,
            PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
        _themePlaceholder = new ThemeBrushFallback(this, PlaceholderColorProperty,
            ThemeManager.ForegroundSecondaryKey,
            PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF808080")));
        _suiviPopup = new PopupFollowHelper(this, () => _popup,
            () => { if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false); });
        _suiviPopup.Attacher();

        // Vue dédiée sur le cache stable : créée une fois ; la
        // ListBox interne la reçoit en code dans OnApplyTemplate (le
        // template XAML ne lie plus ItemsSource directement à la
        // source hôte).
        _vueDediee = SelectionSelectorGarde.CreerVueSure(_itemsCache);

        // Abonnement INCC lié à l'arbre (2026-12-05, fuite
        // prouvée) : l'abonnement direct à la collection
        // consommateur (OnItemsSourceChangedInternal) n'était
        // retiré qu'au changement d'ItemsSource — une
        // ObservableCollection partagée/longue-vie retenait le
        // ComboBox retiré indéfiniment (délégué fort
        // collection → contrôle). Désabonnement au Unloaded,
        // réabonnement + resynchronisation du cache au Loaded
        // (la collection a pu changer hors arbre).
        AddHandler(AccessKeyManager.AccessKeyPressedEvent,
            new AccessKeyPressedEventHandler(SurAccessKeyPressedChamp), true);
        Loaded += OnLoadedReabonnerCollection;
        Unloaded += OnUnloadedDesabonnerCollection;
        // Mnemonic du champ : porté par l'AccessText d'affichage,
        // plus d'enregistrement manuel.

        // Molette fermé + focusé : handler bulle avec
        // handledEventsToo = true, même patron que le class handler
        // du ComboBox WPF (sources dotnet/wpf,
        // ComboBox.OnMouseWheel) — il tourne même si le ScrollViewer
        // du champ éditable a déjà consommé l'événement en bulle.
        // Voir ComboBox_MouseWheel.
        AddHandler(UIElement.MouseWheelEvent,
            new MouseWheelEventHandler(ComboBox_MouseWheel), true);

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
        // Le chemin change : la preuve « aucune correspondance »
        // d'une valeur en attente ne vaut plus (re-vérification
        // INCC faible) — le prochain changement de collection
        // rebalayera en entier au lieu de la seule tranche.
        if (_pendingKind == SelectionRequestKind.Value) _rebalayerValeurEnAttente = true;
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
        // Même scrutation hors arbre que RequestIndex /
        // RequestValue (triage run 97c6278, famille VIE-16) :
        // un SelectedItem posé détaché sur un item ajouté
        // hors arbre résolvait contre le cache périmé
        // (IndexOccurrence = -1, sélection absente gardée) et
        // ne guérissait qu'au Loaded. Resynchroniser d'abord :
        // la résolution lit le cache frais, et oldItem est
        // relu après la revalidation de la resync.
        if (ResynchroniserSiDetache()) oldItem = SelectedItem;
        if (_itemsCache.Count == 0)
        {
            // Items pas encore là (pose en XAML avant ItemsSource,
            // RA6.1) : demande en attente, affichage optimiste.
            _pendingKind = SelectionRequestKind.Item;
            _pendingItemOrValue = item;
            SyncSelection(item, oldItem, -1, GetPathValue(item, SelectedValuePath));
            _selectionAbsenteSansEgal = true; // cache vide : aucun égal possible
            return;
        }
        _pendingKind = SelectionRequestKind.None;
        // Pose explicite par référence (re-vérification
        // 2026-12-06) : SelectedItem posé sur la 2ᵉ
        // occurrence d'un doublon égal doit sélectionner
        // cette occurrence (parité Selector), pas la
        // première égale.
        int indexPose = IndexOccurrence(item, null);
        SyncSelection(item, oldItem, indexPose, GetPathValue(item, SelectedValuePath), comparerIndex: true);
        // Pose absente : le balayage d'IndexOccurrence prouve
        // l'absence d'égal dans le cache (re-vérification INCC
        // faible) — le chemin incrémental ne testera que les
        // tranches à venir.
        if (indexPose < 0) _selectionAbsenteSansEgal = true;
    }

    // Scrutation hors arbre avant résolution de sélection : Text
    // scrutait déjà (OnTextChangedInternal) et Segmented aussi,
    // mais SelectedIndex/SelectedValue posés détachés
    // résolvaient contre le cache périmé — index hors bornes
    // périmées effacé, attente annulée, le Loaded ne guérissait
    // pas. Même resynchronisation complète que Text, avant la
    // résolution ; garde de réentrance (la resync revalide la
    // sélection, elle ne doit pas re-scruter).
    private bool _resyncDetacheEnCours;
    private bool ResynchroniserSiDetache()
    {
        if (_resyncDetacheEnCours) return false;
        if ((_collectionAbonnee && !_desabonnementEchoue) || ItemsSource == null) return false;
        _resyncDetacheEnCours = true;
        try
        {
            OnItemsCollectionChanged(ItemsSource,
                new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
        finally { _resyncDetacheEnCours = false; }
        return true;
    }

    private void RequestIndex(int index)
    {
        long diagT0 = System.Diagnostics.Stopwatch.GetTimestamp();
        try { RequestIndexInterne(index); }
        finally { DiagTicksRequeteIndex += System.Diagnostics.Stopwatch.GetTimestamp() - diagT0; }
    }

    private void RequestIndexInterne(int index)
    {
        if (index >= 0) ResynchroniserSiDetache();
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
        if (value != null) ResynchroniserSiDetache();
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
            _rebalayerValeurEnAttente = false; // cache vide : preuve fraîche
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
        // Lecture gardée (VAL-63) : référence différée native possible
        // (Items.IndexOf à la première lecture, Equals consommateur) —
        // échec = repli sur le balayage ci-dessous (positionVue -1).
        int positionVue;
        try { positionVue = _listBox.SelectedIndex; }
        catch { positionVue = -1; }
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

    // Le cœur unique : pose les trois DPs ensemble
    // (SetCurrentValue, donc les sources des Bindings TwoWay
    // sont mises à jour au lieu d'être détruites), rafraîchit le
    // champ et lève SelectionChanged une seule fois — seulement
    // si la sélection a vraiment changé. comparerIndex : vrai
    // sur les demandes explicites (RequestItem / RequestIndex /
    // RequestValue matérialisés, clic, Entrée) — un changement
    // d'index lève alors aussi, même entre éléments égaux
    // (doublons ["a", "a"] : 0 -> 1 lève, précédent Selector).
    // Faux sur les resynchronisations internes (élément gardé
    // déplacé par la collection, résolution d'une demande en
    // attente déjà annoncée) : seul un changement d'élément
    // lève, sans événement en double. Pose DP gardée contre
    // l'ancien hostile (R-06) : le DP compare
    // Object.Equals(ancien, nouveau) ; ancien hostile → la pose
    // directe lève et la réparation repose la même valeur (lève
    // encore). Null-d'abord : Object.Equals(hostile, null) est
    // sûr (garde null), puis null→valeur est sûr.
    private void PoserValeurComboGardee(DependencyProperty dp, object? valeur)
    {
        object? actuel = GetValue(dp);
        if (ReferenceEquals(actuel, valeur)) return;
        if (actuel != null)
        {
            try { SetCurrentValue(dp, null); }
            catch { /* Pose directe ci-dessous. */ }
        }
        SetCurrentValue(dp, valeur);
    }

    private void SyncSelection(object? newItem, object? oldItem, int newIndex, object? newValue, bool comparerIndex = false)
    {
        DiagPosesSyncSelection++;
        long diagT0 = System.Diagnostics.Stopwatch.GetTimestamp();
        int ancienIndex = _dernierIndexSynchronise;
        _isSyncingSelection = true;
        try
        {
            // Poses individuelles gardées (FUZZ-03, run
            // 87032df) : une pose qui lève (binding
            // consommateur, callback) ne doit pas empêcher
            // les autres — l'état index posé / item null
            // observé au pas 119 venait d'une synchro
            // interrompue entre les poses.
            try { PoserValeurComboGardee(SelectedItemProperty, newItem); } catch { /* réparation ci-dessous */ }
            try { SetCurrentValue(SelectedIndexProperty, newIndex); } catch { /* réparation ci-dessous */ }
            try { PoserValeurComboGardee(SelectedValueProperty, newValue); } catch { /* valeur dérivée, jamais bloquante */ }
            // Réparation de cohérence : l'index et l'item
            // effectifs doivent refléter la résolution,
            // même si une pose a levé en chemin.
            try
            {
                if (SelectedIndex != newIndex) SetCurrentValue(SelectedIndexProperty, newIndex);
                if (!ReferenceEquals(SelectedItem, newItem)
                    && !(SelectedItem == null && newItem == null))
                    PoserValeurComboGardee(SelectedItemProperty, newItem);
            }
            catch { /* état au mieux : la prochaine synchro répare */ }
        }
        finally
        {
            _isSyncingSelection = false;
        }
        DiagTicksPoseDp += System.Diagnostics.Stopwatch.GetTimestamp() - diagT0;
        _dernierIndexSynchronise = newIndex;
        // Une sélection présente ou effacée n'est plus une
        // absence prouvée (re-vérification INCC faible) : les
        // sites qui prouvent l'absence reposent le drapeau
        // après cet appel.
        if (newItem == null || newIndex >= 0) _selectionAbsenteSansEgal = false;

        long diagT1 = System.Diagnostics.Stopwatch.GetTimestamp();
        RefreshDisplayText();
        DiagTicksPoseAffichage += System.Diagnostics.Stopwatch.GetTimestamp() - diagT1;

        bool elementChange = !BornesSecurite.EgalSur(oldItem, newItem);
        bool indexChange = comparerIndex && ancienIndex != newIndex;
        if (!SilentUpdate.IsSilent && (elementChange || indexChange))
        {
            // Apparition (re-vérification 2026-12-06) : un
            // item absent gardé (index -1) qui apparaît
            // dans la collection devient sélectionné —
            // l'événement annonce un ajout, pas un
            // remplacement de l'item par lui-même.
            bool apparition = !elementChange && ancienIndex < 0 && newIndex >= 0;
            long diagT2 = System.Diagnostics.Stopwatch.GetTimestamp();
            RaiseEvent(new SelectionChangedEventArgs(
                Selector.SelectionChangedEvent,
                apparition || oldItem == null ? new List<object>() : new List<object> { oldItem },
                newItem == null ? new List<object>() : new List<object> { newItem }));
            DiagTicksPoseEvenement += System.Diagnostics.Stopwatch.GetTimestamp() - diagT2;
        }
        // Événements UIA de sélection (audit UIA 2026-12-05,
        // équipe D) : le motif Selection du peer doit
        // annoncer le changement aux clients d'accessibilité
        // comme le Selector de base le fait depuis son
        // callback de sélection — y compris sous SilentUpdate
        // (l'état effectif a changé, le client relit l'état).
        if (elementChange || indexChange)
        {
            long diagT3 = System.Diagnostics.Stopwatch.GetTimestamp();
            (FrameworkElementAutomationPeer.FromElement(this) as ComboBoxCustomAutomationPeer)
                ?.LeverChangementSelectionUIA(ancienIndex, newIndex);
            DiagTicksPoseUiaSelection += System.Diagnostics.Stopwatch.GetTimestamp() - diagT3;
        }
        // Le nom de repli du bouton du champ suit la
        // sélection (balayage anomalies latentes 2026-12-05).
        long diagT4 = System.Diagnostics.Stopwatch.GetTimestamp();
        NommerBoutonChampUIA();
        DiagTicksPoseNomBouton += System.Diagnostics.Stopwatch.GetTimestamp() - diagT4;
    }

    // Nom du bouton du champ focalisé : TransmettreNomUia ne
    // transmet que le Name posé sur le ComboBox — sans Name, le
    // bouton (arrêt Tab, contenu Grid sans texte) s'annonçait «
    // bouton » anonyme alors que la valeur choisie est visible.
    // Repli : le texte de la sélection, comme le nom de repli
    // d'un ComboBox natif sans étiquette. SetCurrentValue
    // par-dessus le Binding de TransmettreNomUia (même patron
    // que NommerBoutonEnTete de l'Expander) : un Name posé ou
    // retiré après coup re-déclenche ce nommage via
    // OnPropertyChanged, et le Binding continue de transmettre
    // HelpText/LabeledBy.
    private void NommerBoutonChampUIA()
    {
        if (_fieldButton == null) return;
        string nom = AutomationProperties.GetName(this);
        if (string.IsNullOrEmpty(nom)) nom = TexteValeurUIA();
        _fieldButton.SetCurrentValue(AutomationProperties.NameProperty, nom);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        // La réserve du message suit la police du champ.
        if (e.Property == FontSizeProperty || e.Property == FontFamilyProperty
            || e.Property == FontStyleProperty || e.Property == FontWeightProperty
            || e.Property == FontStretchProperty)
            RefreshValidation();
        if (e.Property == AutomationProperties.NameProperty
            || e.Property == LanguageProperty)
            NommerBoutonChampUIA();
        // Les marges du texte affiché/éditable dérivent du
        // Padding (RefreshMargesTexte) : les suivre quand il
        // change après l'application du template.
        if (e.Property == PaddingProperty)
            RefreshMargesTexte();
        // Ancêtre Collapsed : fermer (voir ColorPickerCustom).
        if (e.Property == IsVisibleProperty && !(bool)e.NewValue && IsDropDownOpen)
            SetCurrentValue(IsDropDownOpenProperty, false);
    }

    // Abonnement INCC lié à l'arbre : la référence à la
    // collection (_observedCollection) suit toujours
    // ItemsSource, mais l'abonnement direct — le délégué fort
    // qui retient le contrôle depuis une collection partagée —
    // n'existe que pendant que le contrôle est dans l'arbre.
    // Hors arbre, le cache est resynchronisé au Loaded
    // (OnLoadedReabonnerCollection). Abonnement FAIBLE (triage
    // run 0f2d321, VIE-16 : ComboBoxCustom plafonnait après
    // stabilisation pendant que le ListBox natif témoin mourait
    // sur la même collection partagée vivante) : le délégué
    // direct collection -> contrôle est remplacé par
    // CollectionChangedEventManager, dont la table tient
    // l'écouteur en référence faible (même mécanisme que
    // ItemCollection face à sa vue, sources WPF). Le
    // désabonnement au Unloaded reste (cache gelé hors arbre,
    // resynchronisation au Loaded — comportement établi
    // inchangé), mais la collection ne peut plus retenir le
    // contrôle même si un Unloaded est manqué. Accesseurs
    // add/remove hostiles gardés (même repli que
    // SuggestionFilterHelper : source traitée comme non
    // observable).
    private void AbonnerCollection()
    {
        if (_observedCollection != null && !_collectionAbonnee)
        {
            try
            {
                System.Collections.Specialized.CollectionChangedEventManager.AddHandler(
                    _observedCollection, OnItemsCollectionChanged);
                _collectionAbonnee = true;
            }
            catch
            {
                // Nettoyage de l'entrée du manager (re-vérification
                // INCC faible, sources WeakEventManager) :
                // ProtectedAddHandler crée l'entrée de table puis
                // appelle StartListening AVANT d'ajouter
                // l'écouteur — un accesseur add hostile qui lève
                // laisse une entrée vide empoisonnée : le prochain
                // abonné de la même source verrait une entrée
                // existante, StartListening ne serait jamais
                // rappelé et la source resterait muette pour tous.
                // RemoveHandler retire l'entrée (Table.Remove
                // précède StopListening dans la base, donc même
                // un StopListening qui lève laisse la table
                // propre) ; la source retombe sur le repli non
                // observable, resynchronisée au Loaded.
                try
                {
                    System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(
                        _observedCollection, OnItemsCollectionChanged);
                }
                catch { /* nettoyage hostile ignoré */ }
                _observedCollection = null;
            }
        }
    }

    // Remove hostile du manager : le délégué reste sur la
    // source. _collectionAbonnee reste vrai (abonnement faible
    // persistant) pour ne pas empiler un délégué par cycle
    // Loaded/Unloaded ; les livraisons hors arbre sont absorbées
    // par la garde du handler et la resync Loaded couvre le
    // contenu.
    private bool _desabonnementEchoue;

    private void DesabonnerCollection()
    {
        if (_observedCollection != null && _collectionAbonnee)
        {
            try
            {
                System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(
                    _observedCollection, OnItemsCollectionChanged);
                _collectionAbonnee = false;
                _desabonnementEchoue = false;
            }
            catch { _desabonnementEchoue = true; }
        }
    }

    private void OnUnloadedDesabonnerCollection(object sender, RoutedEventArgs e)
    {
        // Les crochets d'exemption capture vivent à la
        // racine de la fenêtre : les retirer au retrait de
        // l'arbre (la fermeture Popup au Unloaded par
        // PopupFollowHelper désarme aussi, filet double).
        DesarmerExemptionCapture();
        DesabonnerCollection();
        // Peers d'items libérés au détachement : la table épheméron
        // _peersParItem garde sa valeur (les peers, qui retiennent
        // ce contrôle par _owner/_peerParent) vivante tant que la
        // clé (l'item) vit — un item raciné par le consommateur
        // (collection du view-model, tableau du scénario) retenait
        // donc le ComboBox retiré indéfiniment, là où l'ancien
        // dictionnaire (interne au cluster contrôle/peer) ne
        // racinait rien. Vider les tables au Unloaded casse la
        // chaîne item -> valeur -> contrôle ; les peers se recréent
        // à la demande après un retour dans l'arbre, et un peer
        // détenu par un vrai client reste fonctionnel par sa
        // résolution propre (il détient lui-même le contrôle :
        // racine légitime du client, parité native).
        try
        {
            if (FrameworkElementAutomationPeer.FromElement(this) is ComboBoxCustomAutomationPeer peerCombo)
                peerCombo.LibererPeersItemsAuDechargement();
        }
        catch { /* Libération au mieux : l'épheméron borne la rétention aux items vivants. */ }
    }

    private void OnLoadedReabonnerCollection(object sender, RoutedEventArgs e)
    {
        if (_collectionAbonnee && !_desabonnementEchoue) return;
        if (_desabonnementEchoue)
        {
            // Abonnement faible persistant : les livraisons
            // hors arbre ont été absorbées, resync complète
            // comme un réabonnement normal.
            OnItemsCollectionChanged(ItemsSource,
                new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            return;
        }
        // Re-dérivation : un abonnement hostile raté a mis
        // _observedCollection à null — sans re-dérivation, la
        // resynchronisation au Loaded était sautée et les mutations
        // hors arbre d'une source observable hostile restaient
        // perdues. La source non observable (pas INCC) ne
        // resynchronise pas : elle ne peut changer que par
        // remplacement, déjà matérialisé à la pose (parité native).
        _observedCollection ??= ItemsSource as INotifyCollectionChanged;
        if (_observedCollection == null)
        {
            // Source non observable mutée hors arbre : une List mutable
            // modifiée pendant le détachement restait invisible après
            // retour (« ne peut changer que par remplacement » est faux
            // pour une List ; la vue native lit la liste en direct).
            // Comparaison de séquence par référence (IList) : inchangée
            // = aucun coût de rematérialisation ; changée =
            // resynchronisation complète comme le Reset INCC.
            if (ItemsSource != null && !SequenceCacheCoherente())
                OnItemsCollectionChanged(ItemsSource,
                    new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            return;
        }
        AbonnerCollection();
        // Resynchronisation : la collection a pu changer hors arbre.
        // Reset = re-matérialisation complète + revalidation de la
        // sélection (même chemin qu'un Reset reçu en direct).
        // L'émetteur est ItemsSource (la garde d'émetteur du handler
        // compare à lui ; _observedCollection peut être retombé à
        // null si l'abonnement hostile a encore levé, la
        // resynchronisation par scrutation a quand même lieu).
        // Séquence inchangée : pas de rematérialisation O(n) à
        // chaque retour d'onglet quand rien n'a bougé hors arbre.
        if (_sourceEchouee || !SequenceCacheCoherente())
            OnItemsCollectionChanged(ItemsSource,
                new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    private void OnItemsSourceChangedInternal(
        System.Collections.IEnumerable? oldSource, System.Collections.IEnumerable? newSource)
    {
        // Même collection reposée (re-vérification INCC faible :
        // Binding qui re-pousse la même instance, pose XAML
        // répétée) : garder l'abonnement tel quel au lieu du
        // cycle désabonner/réabonner — le cycle exposait la
        // double livraison du manager quand un accesseur remove
        // hostile lève (le délégué du manager reste sur la
        // source et le réabonnement en ajoute un second). La
        // re-matérialisation ci-dessous garde la sémantique de
        // reposée (rafraîchissement complet).
        INotifyCollectionChanged? nouvelleObservable = newSource as INotifyCollectionChanged;
        if (nouvelleObservable == null || !ReferenceEquals(nouvelleObservable, _observedCollection))
        {
            DesabonnerCollection();
            // R-12 : remove hostile sur l'ANCIENNE source —
            // le délégué coincé y reste (garde d'émetteur du
            // handler l'ignore), mais les drapeaux doivent
            // repartir à zéro pour la nouvelle source,
            // sinon AbonnerCollection la croit déjà abonnée
            // et ses mutations restent invisibles.
            if (_desabonnementEchoue)
            {
                _collectionAbonnee = false;
                _desabonnementEchoue = false;
            }
            _observedCollection = nouvelleObservable;
        }
        // Abonnement dès la pose (famille TPL-10, 2026-12-06) :
        // un ComboBox jamais chargé gardait un cache périmé
        // après mutation détachée de la source (le natif suit
        // sa source dès la pose). Abonnement faible, Unloaded
        // désabonne toujours : la sémantique VIE-16 est
        // inchangée.
        AbonnerCollection();

        bool wasReady = _itemsCache.Count > 0;
        List<object?> oldCache = new(_itemsCache);
        // Garde de génération (re-vérification 2026-12-06) :
        // un indexeur/énumérateur consommateur qui repose
        // ItemsSource pendant MaterializeItems déclenche un
        // OnItemsSourceChangedInternal imbriqué qui
        // matérialise la nouvelle source ; sans garde, la
        // reprise externe écrasait ensuite le cache avec
        // l'ancienne source pendant que le DP vaut la
        // nouvelle. Matérialiser dans une liste locale,
        // abandonner si la source a changé entre-temps.
        List<object?> materiel = MaterializeItems(newSource, out bool echouee);
        if (!ReferenceEquals(ItemsSource, newSource)) return;
        _sourceEchouee = echouee;
        // Reconstruction EN PLACE du cache stable (v59, lot 4B) :
        // la vue dédiée pointe sur cette liste, la remplacer
        // la laisserait sur un cache périmé.
        _itemsCache.Clear();
        _itemsCache.AddRange(materiel);
        // Remplacement de source (L4B-04) : cartes à
        // reconstruire, élagage complet armé.
        InvaliderCartesUIA();
        _retraitsDepuisElagageUIA = true;
        RafraichirVueDediee(forcer: true);
        StabiliserOffsetApresChangement();

        if (_itemsCache.Count > 0)
        {
            ResolveOnReplacement(oldCache);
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
            // l'arrivée d'une source encore vide). Cache vide :
            // une sélection absente gardée est prouvée sans égal
            // (aucun item ne peut lui être égal).
            if (SelectedItem != null) _selectionAbsenteSansEgal = true;
            RefreshDisplayText();
        }
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Renvoi sur le thread d'interface (re-vérification INCC
        // faible, harmonisation RA5.8 avec TagBoxCustom) : le
        // manager faible livre sur le thread qui lève
        // l'événement ; une collection synchronisée
        // (EnableCollectionSynchronization) mutée en
        // arrière-plan livrait ici hors thread — le cache (List
        // simple), la vue et les DP y levaient ou se
        // corrompaient. Le traitement est renvoyé en file
        // (l'ordre d'émission est préservé par la file du
        // Dispatcher).
        if (!Dispatcher.CheckAccess())
        {
            try { Dispatcher.BeginInvoke(new Action(() => OnItemsCollectionChanged(sender, e))); }
            catch (Exception) { /* Dispatcher en arrêt : rien à synchroniser */ }
            return;
        }
        // Garde d'émetteur (re-vérification INCC faible) : un
        // événement d'une ancienne source (entrée orpheline du
        // manager après un accesseur hostile, livraison
        // fantôme) ne doit pas appliquer ses arguments au cache
        // de la source actuelle. Émetteur null toléré (INCC
        // négligent qui lève avec sender null : les arguments
        // restent la seule information, comme la
        // CollectionView de WPF).
        if (sender != null && !ReferenceEquals(sender, ItemsSource)) return;
        // Abonnement persistant (Remove hostile) : hors
        // arbre, absorber (la resync Loaded couvre).
        if (_desabonnementEchoue && !IsLoaded) return;
        // Déduplication de la double livraison (voir
        // _dernierEvenementTraite). Garde de cohérence
        // (re-vérification 2026-12-06) : la déduplication par
        // identité d'arguments suppose qu'une instance
        // d'arguments = un changement logique. Une source
        // INCC qui réutilise la même instance pour deux
        // changements réels voyait le second avalé — cache
        // périmé en silence, la vue rafraîchie à l'ouverture
        // relisant le cache faux. Si le compte du cache ne
        // correspond plus au compte de la source, ce n'est
        // pas une double livraison : on traite (le filet de
        // compte ci-dessous re-matérialise si les arguments
        // ne collent pas, donc une vraie double livraison
        // incohérente reste sûre).
        if (EvenementDejaTraite(e) && SequenceCacheCoherente()) return;

        int oldCount = _itemsCache.Count;
        int selIdxAvant = _dernierIndexSynchronise;
        object? currentAvant = SelectedItem;
        int newCount = LireCompte(e.NewItems);
        int oldItemsCount = LireCompte(e.OldItems);

        // Instantané de l'ancien cache, seulement quand la
        // résolution en a besoin (re-vérification INCC faible) :
        // avant, chaque Add copiait tout le cache (O(n) par
        // ajout, O(n²) sur un chargement) alors que le chemin
        // incrémental n'utilise l'ancien cache que si
        // l'identité de l'élément choisi est retirée ou
        // remplacée (rang d'occurrence et distinction
        // retiré/absent de RevalidateCurrentSelection).
        // AjusterIndexIncremental désigne ce cas avant la
        // mutation.
        List<object?>? oldCache = null;
        if (selIdxAvant >= 0
            && AjusterIndexIncremental(selIdxAvant, e.Action, e.NewStartingIndex, e.OldStartingIndex, newCount, oldItemsCount) == -2)
            oldCache = new List<object?>(_itemsCache);

        // Filet de compte AVANT application (re-vérification
        // INCC faible) : le compte attendu après le changement
        // est comparé au compte de la source IList avant de
        // muter le cache — un écart (arguments qui mentent,
        // événement manqué) retombe sur la re-matérialisation
        // avec le cache encore intact, donc un instantané
        // d'ancien cache exact. Le filet après application est
        // conservé pour la réentrance hostile pendant la copie
        // des arguments.
        bool applique = CompteCoherent(e.Action, oldCount, newCount, oldItemsCount)
            && AppliquerChangementIncremental(
                _itemsCache, e.Action, e.NewItems, e.OldItems, e.NewStartingIndex, e.OldStartingIndex);
        if (applique && !CompteApresCoherent())
            applique = false;
        if (!applique)
        {
            // Re-matérialisation complète (Reset, arguments
            // incohérents ou hostiles, filet de compte) :
            // l'instantané pris ici est l'ancien cache exact,
            // sauf réentrance hostile pendant l'application (le
            // cache a pu bouger : le rang d'occurrence y est
            // approché, le cache re-matérialisé reste exact).
            oldCache ??= new List<object?>(_itemsCache);
            _itemsCache.Clear();
            _itemsCache.AddRange(MaterializeItems(ItemsSource, out _sourceEchouee));
        }
        // Drapeaux cartes/élagage (L4B-04) : append pur =
        // Add appliqué en fin de cache (l'index de départ
        // égale le compte d'avant) — les cartes UIA
        // s'étendront sans reconstruction. Tout le reste
        // (insertion médiane : les rangs d'occurrence
        // bougent ; retrait/remplacement/déplacement ;
        // re-matérialisation) invalide l'extension, et
        // tout sauf un Add appliqué arme l'élagage complet
        // des peers.
        bool appendPur = applique
            && e.Action == NotifyCollectionChangedAction.Add
            && e.NewStartingIndex == oldCount;
        if (!appendPur) InvaliderCartesUIA();
        if (!applique || e.Action != NotifyCollectionChangedAction.Add)
            _retraitsDepuisElagageUIA = true;
        // Re-matérialisation complète = remplacement : Refresh
        // forcé (vue cohérente) ; incrémental liste fermée :
        // différé (voir RafraichirVueDediee).
        RafraichirVueDediee(forcer: !applique);
        StabiliserOffsetApresChangement();

        if (_itemsCache.Count == 0)
        {
            object? current = SelectedItem;
            // Sans instantané (retrait incrémental qui vide le
            // cache sans menacer l'identité choisie), la
            // tranche retirée validée dit si l'élément choisi
            // était présent (même égalité que ContainsItem).
            bool etaitPresent = oldCache != null
                ? ContainsItem(oldCache, current)
                : ContientEgal(e.OldItems, current);
            if (current != null && etaitPresent)
            {
                // L'élément choisi vient d'être retiré : effacer.
                _pendingKind = SelectionRequestKind.None;
                SyncSelection(null, current, -1, null);
            }
            else if (current != null)
            {
                // Élément absent gardé : il redevient une demande
                // en attente pour le prochain peuplement. Cache
                // vide : absence prouvée sans égal.
                _pendingKind = SelectionRequestKind.Item;
                _pendingItemOrValue = current;
                _selectionAbsenteSansEgal = true;
            }
            ReparerSelectionPerimeeCombo();
            return;
        }

        if (oldCount == 0)
        {
            ResolveOnGrowth();
            ReparerSelectionPerimeeCombo();
            return;
        }

        if (applique)
        {
            ResoudreApresIncremental(e.Action, e.NewStartingIndex, e.OldStartingIndex,
                newCount, oldItemsCount, currentAvant, selIdxAvant, oldCache);
            ReparerSelectionPerimeeCombo();
            return;
        }

        if (_pendingKind == SelectionRequestKind.Index || _pendingKind == SelectionRequestKind.Value)
        {
            TryResolvePendingLenient();
            ReparerSelectionPerimeeCombo();
            return;
        }

        RevalidateCurrentSelection(oldCache!);
        ReparerSelectionPerimeeCombo();
    }

    // Déduplication de la double livraison du manager faible
    // (voir _dernierEvenementTraite) : vrai si cette instance
    // d'arguments vient d'être traitée. Les Reset synthétiques
    // du Loaded créent une instance neuve à chaque fois : ils
    // ne sont jamais dédupliqués.
    private bool EvenementDejaTraite(NotifyCollectionChangedEventArgs e)
    {
        if (_dernierEvenementTraite != null
            && _dernierEvenementTraite.TryGetTarget(out NotifyCollectionChangedEventArgs? dernier)
            && ReferenceEquals(dernier, e))
            return true;
        _dernierEvenementTraite = new WeakReference<NotifyCollectionChangedEventArgs>(e);
        return false;
    }

    // Compte d'une liste d'arguments d'événement, gardé : -1 si
    // la liste est null ou si son Count lève (arguments
    // hostiles — le filet de compte retombe alors sur la
    // re-matérialisation).
    private static int LireCompte(System.Collections.IList? items)
    {
        if (items == null) return -1;
        try { return items.Count; }
        catch { return -1; }
    }

    // Compte attendu du cache après un changement (fonction
    // pure, testée en console) : -1 si le compte ne peut pas
    // être déduit (Reset, comptes illisibles) — le filet de
    // compte refuse alors l'application incrémentale.
    internal static int CompteApresChangement(
        int compteAvant, NotifyCollectionChangedAction action, int newCount, int oldCount)
    {
        if (compteAvant < 0) return -1;
        return action switch
        {
            NotifyCollectionChangedAction.Add => newCount < 0 ? -1 : compteAvant + newCount,
            NotifyCollectionChangedAction.Remove => oldCount < 0 ? -1 : compteAvant - oldCount,
            NotifyCollectionChangedAction.Replace => newCount < 0 || oldCount < 0 ? -1 : compteAvant + newCount - oldCount,
            NotifyCollectionChangedAction.Move => newCount < 0 || oldCount < 0 || newCount != oldCount ? -1 : compteAvant,
            _ => -1,
        };
    }

    // Le compte attendu égale-t-il le compte de la source IList
    // (avant application) ? Source non IList : aucun filet de
    // compte possible, l'application validée fait foi (comme
    // la CollectionView de WPF).
    private bool CompteCoherent(
        NotifyCollectionChangedAction action, int oldCount, int newCount, int oldItemsCount)
    {
        int attendu = CompteApresChangement(oldCount, action, newCount, oldItemsCount);
        if (attendu < 0) return false;
        try
        {
            return ItemsSource is not System.Collections.IList listeSource
                || listeSource.Count == attendu;
        }
        catch { return false; }
    }

    // Filet de compte après application (réentrance hostile
    // pendant la copie des arguments : la source a pu bouger
    // entre le filet avant et l'application).
    private bool CompteApresCoherent()
    {
        try
        {
            return ItemsSource is not System.Collections.IList listeSource
                || listeSource.Count == _itemsCache.Count;
        }
        catch { return false; }
    }

    // Séquence du cache == séquence de la source (par référence,
    // IList seulement ; source non-IList : incohérente par
    // prudence, la rematérialisation tranche). Sert à la resync
    // Loaded non-INCC et à la garde de déduplication : un compte
    // égal ne suffit pas quand une source réutilise une instance
    // d'arguments pour un changement à compte net nul.
    private bool SequenceCacheCoherente()
    {
        if (ItemsSource is not System.Collections.IList liste) return false;
        bool coherente = false;
        try
        {
            System.Windows.Data.BindingOperations.AccessCollection(liste, () =>
            {
                if (liste.Count != _itemsCache.Count) return;
                for (int i = 0; i < liste.Count; i++)
                    if (!ReferenceEquals(liste[i], _itemsCache[i])) return;
                coherente = true;
            }, writeAccess: false);
            return coherente;
        }
        catch { return false; }
    }

    // Index de l'élément choisi après un changement
    // incrémental (fonction pure, testée en console) :
    // l'identité de l'occurrence choisie est suivie par
    // l'arithmétique des indices (parité Selector natif :
    // ItemInfo est ajusté, l'occurrence choisie reste la
    // même) — l'ancien IndexOccurrence rendait l'index
    // périmé quand la même référence occupait l'ancien index
    // après une insertion avant elle (doublon de même
    // référence : l'index pointait une autre occurrence).
    // -2 : l'identité choisie est retirée ou remplacée, ou
    // les arguments ne permettent pas l'ajustement — la
    // résolution complète (rang d'occurrence sur l'ancien
    // cache) décide.
    internal static int AjusterIndexIncremental(
        int indexSelection,
        NotifyCollectionChangedAction action,
        int newStartingIndex,
        int oldStartingIndex,
        int newCount,
        int oldCount)
    {
        switch (action)
        {
            case NotifyCollectionChangedAction.Add:
                if (newStartingIndex < 0 || newCount <= 0) return -2;
                return newStartingIndex <= indexSelection
                    ? indexSelection + newCount
                    : indexSelection;
            case NotifyCollectionChangedAction.Remove:
                if (oldStartingIndex < 0 || oldCount <= 0) return -2;
                if (indexSelection < oldStartingIndex) return indexSelection;
                if (indexSelection >= oldStartingIndex + oldCount) return indexSelection - oldCount;
                return -2;
            case NotifyCollectionChangedAction.Replace:
                if (oldStartingIndex < 0 || oldCount <= 0 || newCount < 0) return -2;
                if (indexSelection >= oldStartingIndex && indexSelection < oldStartingIndex + oldCount)
                    return -2;
                return indexSelection >= oldStartingIndex + oldCount
                    ? indexSelection + newCount - oldCount
                    : indexSelection;
            case NotifyCollectionChangedAction.Move:
            {
                if (oldStartingIndex < 0 || newStartingIndex < 0 || oldCount <= 0 || newCount != oldCount) return -2;
                if (indexSelection >= oldStartingIndex && indexSelection < oldStartingIndex + oldCount)
                    return newStartingIndex + (indexSelection - oldStartingIndex);
                int apresRetrait = indexSelection >= oldStartingIndex + oldCount
                    ? indexSelection - oldCount
                    : indexSelection;
                return apresRetrait >= newStartingIndex ? apresRetrait + oldCount : apresRetrait;
            }
            default:
                return -2;
        }
    }

    // Résolution de la sélection après un changement incrémental
    // appliqué : chaque cas coûte O(1) ou O(tranche) au lieu des
    // balayages complets de RevalidateCurrentSelection /
    // TryResolvePendingLenient à chaque Add (quadratique sur
    // chargement : copie d'ancien cache + balayages EgalSur +
    // réflexions GetPathValue par ajout). Les sémantiques
    // (apparition avec événement, effacement sur retrait, index
    // qui suit sans événement, attente indulgente) sont celles
    // des chemins complets, prouvées par les filets
    // L4B-03/L4B-04 et les tests console.
    private void ResoudreApresIncremental(
        NotifyCollectionChangedAction action,
        int newStartingIndex,
        int oldStartingIndex,
        int newCount,
        int oldItemsCount,
        object? current,
        int selIdxAvant,
        List<object?>? oldCache)
    {
        if (_pendingKind == SelectionRequestKind.Index)
        {
            TryResolvePendingLenient();
            return;
        }
        if (_pendingKind == SelectionRequestKind.Value)
        {
            ResoudreValeurEnAttenteIncrementale(action, newStartingIndex, newCount, current);
            return;
        }
        if (current == null) return;

        if (selIdxAvant >= 0)
        {
            int ajuste = AjusterIndexIncremental(
                selIdxAvant, action, newStartingIndex, oldStartingIndex, newCount, oldItemsCount);
            if (ajuste == -2)
            {
                // Identité retirée ou remplacée : sémantique
                // complète sur l'instantané pris avant la
                // mutation (rang d'occurrence, distinction
                // retiré/absent).
                if (oldCache != null) RevalidateCurrentSelection(oldCache);
                else ResoudreSelectionAbsente(current);
                return;
            }
            // Vérification par égalité, pas par référence :
            // SelectedItem peut être une instance égale
            // distincte posée par l'application (l'occurrence
            // choisie est celle de l'index, pas de
            // l'instance) — le delta d'index suit
            // l'occurrence, l'égalité à l'index ajusté la
            // confirme (parité Selector : ItemInfo indexé).
            if (ajuste >= 0 && ajuste < _itemsCache.Count
                && BornesSecurite.EgalSur(_itemsCache[ajuste], current))
            {
                // Instance fraîche du cache (re-vérification
                // 2026-12-06) : garder « current » laissait
                // SelectedItem pointer une instance retirée
                // quand l'occurrence choisie était remplacée
                // par une égale distincte (texte affiché de
                // l'ancienne instance). L'instance du cache
                // à l'index ajusté est la vraie occurrence.
                SyncSelection(_itemsCache[ajuste], current, ajuste, GetPathValue(_itemsCache[ajuste], SelectedValuePath));
                return;
            }
            // Arguments désynchronisés (filet de compte passé
            // mais contenu mensonger) : repli par balayages,
            // comme RevalidateCurrentSelection sans ancien
            // cache — la référence d'abord, l'égalité ensuite.
            for (int i = 0; i < _itemsCache.Count; i++)
            {
                if (!ReferenceEquals(_itemsCache[i], current)) continue;
                SyncSelection(current, current, i, GetPathValue(current, SelectedValuePath));
                return;
            }
            ResoudreSelectionAbsente(current);
            return;
        }

        ResoudreSelectionAbsenteIncrementale(action, newStartingIndex, newCount, current);
    }

    // Valeur en attente après un changement incrémental :
    // seuls les items de la tranche ajoutée/remplacée peuvent
    // nouvellement correspondre (les items déjà présents ont
    // été balayés sans correspondance quand l'attente s'est
    // installée). Changement signalé : un item dont la
    // propriété de chemin mute sans changement de collection
    // n'est découvert qu'au prochain balayage complet (Reset,
    // remplacement de source, Loaded, changement de chemin)
    // au lieu du prochain Add — l'ancien balayage complet à
    // chaque Add le découvrait par accident, au prix de
    // O(n²) réflexions sur un chargement.
    private void ResoudreValeurEnAttenteIncrementale(
        NotifyCollectionChangedAction action, int newStartingIndex, int newCount, object? current)
    {
        if (_rebalayerValeurEnAttente)
        {
            TryResolvePendingLenient();
            return;
        }
        if (action != NotifyCollectionChangedAction.Add
            && action != NotifyCollectionChangedAction.Replace)
            return; // retrait/déplacement : aucun item nouveau
        int index = IndexValeurDansTranche(newStartingIndex, newCount, _pendingItemOrValue);
        if (index < 0) return; // toujours en attente
        _pendingKind = SelectionRequestKind.None;
        object? item = _itemsCache[index];
        SyncSelection(item, current, index, GetPathValue(item, SelectedValuePath));
    }

    // Index du premier item de la tranche [debut, debut +
    // nombre) dont la valeur de chemin égale valeur, -1 sinon.
    private int IndexValeurDansTranche(int debut, int nombre, object? valeur)
    {
        if (debut < 0 || nombre <= 0) return -1;
        int fin = (int)Math.Min((long)debut + nombre, _itemsCache.Count);
        for (int i = debut; i < fin; i++)
        {
            if (BornesSecurite.EgalSur(GetPathValue(_itemsCache[i], SelectedValuePath), valeur)) return i;
        }
        return -1;
    }

    // Sélection absente gardée après un changement
    // incrémental : si l'absence est prouvée sans égal et que
    // la tranche n'apporte pas d'égal, l'absence tient sans
    // balayage ; sinon le balayage complet décide (apparition
    // au premier égal, rang 0).
    private void ResoudreSelectionAbsenteIncrementale(
        NotifyCollectionChangedAction action, int newStartingIndex, int newCount, object? current)
    {
        bool trancheContient = (action == NotifyCollectionChangedAction.Add
                || action == NotifyCollectionChangedAction.Replace)
            && EgalDansTranche(newStartingIndex, newCount, current);
        if (!trancheContient && _selectionAbsenteSansEgal)
        {
            SyncSelection(current, current, -1, GetPathValue(current, SelectedValuePath));
            _selectionAbsenteSansEgal = true;
            return;
        }
        ResoudreSelectionAbsente(current);
    }

    // Apparition ou absence confirmée par balayage complet :
    // IndexOccurrence sans ancien cache rend le premier égal
    // (le rang de RevalidateCurrentSelection vaut 0 quand
    // l'index synchronisé vaut -1) ; l'événement d'apparition
    // suit la règle de RevalidateCurrentSelection
    // (comparerIndex quand l'ancien index vaut -1).
    private void ResoudreSelectionAbsente(object? current)
    {
        int index = IndexOccurrence(current, null);
        // Instance fraîche quand l'occurrence est trouvée
        // (voir RevalidateCurrentSelection).
        object? itemFrais = index >= 0 ? _itemsCache[index] : current;
        SyncSelection(itemFrais, current, index, GetPathValue(itemFrais, SelectedValuePath),
            comparerIndex: _dernierIndexSynchronise < 0);
        if (index < 0) _selectionAbsenteSansEgal = true;
    }

    // La tranche [debut, debut + nombre) du cache contient-elle
    // un égal de item ?
    private bool EgalDansTranche(int debut, int nombre, object? item)
    {
        if (debut < 0 || nombre <= 0) return false;
        int fin = (int)Math.Min((long)debut + nombre, _itemsCache.Count);
        for (int i = debut; i < fin; i++)
        {
            if (BornesSecurite.EgalSur(_itemsCache[i], item)) return true;
        }
        return false;
    }

    // La liste d'arguments contient-elle un égal de item ?
    // (Tranche retirée d'un Remove incrémental qui vide le
    // cache : même égalité gardée que ContainsItem.)
    private static bool ContientEgal(System.Collections.IList? items, object? item)
    {
        if (items == null) return false;
        try
        {
            foreach (object? candidat in items)
            {
                if (BornesSecurite.EgalSur(candidat, item)) return true;
            }
        }
        catch { return false; }
        return false;
    }

    // Rafraîchit la vue dédiée après une mutation du cache ou un
    // changement de filtre. Le Refresh est synchrone : la
    // ListBox interne met sa sélection à jour pendant l'appel,
    // et son SelectionChanged remonterait dans
    // ListBox_SelectionChanged -> RequestExplicitItem avant que
    // la résolution de sélection ait décidé (avec des doublons
    // égaux, la ListBox retombe sur la première occurrence :
    // l'index choisi serait écrasé). On rafraîchit donc sous
    // garde _isSyncingSelection, comme SyncListBoxHighlight pose
    // son surlignage : la résolution décide ensuite, puis
    // RefreshDisplayText -> SyncListBoxHighlight recale le
    // surlignage sur la vue fraîche. Aucune sélection
    // d'utilisateur ne peut arriver pendant un Refresh synchrone
    // : la garde ne supprime rien de légitime.
    private void RafraichirVueDediee(bool forcer = false)
    {
        // Vue cohérente (VAL-08, run 0f2d321) : le détachement
        // liste fermée laissait la vue exposer un compte muté
        // en silence (le cache est muté en place, InternalList
        // le voit sans notification) : générateur et
        // ItemCollection travaillaient sur un état périmé, la
        // pompe après pose payait 57 s et le rattachement à
        // l'ouverture levait ArgumentOutOfRange dans
        // VirtualizingStackPanel.InsertContainer. Le Refresh
        // synchrone au remplacement de source coûte quelques
        // ms (VueSure reconstruit son instantané du cache,
        // R-08) et ne génère
        // aucun conteneur liste fermée : la liste interne vit
        // dans un Popup fermé, jamais mesurée
        // (Popup.MeasureOverride rend zéro, PopupRoot n'existe
        // qu'ouvert). Les changements incrémentaux liste
        // fermée restent différés (L4B-04 : un Refresh par Add
        // re-paierait la monnaie et la reconstruction
        // ItemCollection en O(n) par ajout) : le compte de la
        // vue attachée est vivant (InternalList = le cache),
        // la sélection se résout sur le cache, et le Refresh
        // à l'ouverture (OnIsDropDownOpenChanged, avant la
        // première mesure du PopupRoot) réinitialise le
        // générateur. La vue reste attachée : PART_ListBox
        // compte ses items liste fermée, comme le natif
        // (L4B-01).
        _versionCacheUIA++;
        InvaliderEnfantsUIA();
        if (!forcer && !IsDropDownOpen)
        {
            _vueSale = true;
            return;
        }
        _vueSale = false;
        bool etaitEnSynchro = _isSyncingSelection;
        _isSyncingSelection = true;
        try
        {
            if (_listBox != null && _listBox.ItemsSource == null)
                _listBox.ItemsSource = _vueDediee;
            // Le Reset de Refresh fait passer le Selector
            // natif interne par son stockage ItemInfo :
            // comparateur sûr installé avant (un item
            // hostile sélectionné ferait lever son End
            // pendant le Refresh, R-08 dropdown ouvert).
            if (_listBox != null)
                SelectionSelectorGarde.InstallerStockagesSurs(_listBox);
            RafraichirVueContenue();
        }
        finally
        {
            _isSyncingSelection = etaitEnSynchro;
        }
        // Version des cartes re-posée APRÈS le Refresh
        // (VAL-65 it.2) : le bump d'entrée précède le
        // Reset, une carte construite pendant l'état
        // transitoire du Reset héritait de la version
        // courante avec une vue vide — la prochaine
        // lecture reconstruit sur la vue stabilisée.
        _versionCacheUIA++;
        // Une carte étendue pendant l'état transitoire du
        // Refresh ne doit pas survivre (L4B-04) : la
        // re-pose invalide l'extension comme elle
        // invalidait la carte par version.
        InvaliderCartesUIA();
        // Sélection interne périmée après Refresh (R-08) :
        // le Reset laisse un changement natif pendant
        // (Deselect de nettoyage de conteneur) dont l'End
        // re-poserait l'index stocké de l'item retiré —
        // réparation explicite par référence avant toute
        // lecture ultérieure.
        ReparerInterneApresRefresh();
    }

    // Réparation interne après Refresh (R-08) : changement
    // natif pendant jeté, sélection ré-appliquée par
    // référence, index matérialisé (le Reset fait passer
    // le Selector natif par OnItemsChanged →
    // SelectionChanger.End, qui peut poser la référence
    // d'index différée VAL-63). Partagée par le chemin
    // normal, le containment et les setters Filter.
    private void ReparerInterneApresRefresh()
    {
        if (_listBox != null)
            SelectionSelectorGarde.ReparerSelectionPerimeeApresRefresh(_listBox);
        MaterialiserIndexListeInterne();
    }

    // Refresh contenu : le Reset de VueSure passe et le stockage
    // interne est réparé, mais la dé-liaison du conteneur
    // hostile pendant RemoveAll change son DataContext héritable
    // et l'invalidation de binding compare l'ancien item par
    // ItemsControl.EqualsEx — l'Equals hostile lève, le throw
    // sortait de Refresh et la résolution externe
    // (OnItemsCollectionChanged) n'était jamais atteinte :
    // sélection ComboBox périmée index 0/hostileR, stockage
    // interne déjà à 0. Containment : réparation interne, rejeu
    // unique du Refresh (la carte du générateur est déjà
    // réinitialisée par le finally de RemoveAll ; le rejeu lève
    // ItemsChanged et le panneau retire les conteneurs
    // restants), réparation, retour normal — la résolution
    // externe décide ensuite (exception hostile absorbée après
    // réparation, décision en attente n°4).
    private void RafraichirVueContenue()
    {
        try
        {
            _vueDediee.Refresh();
        }
        catch
        {
            _diagRefreshContenus++;
            ReparerInterneApresRefresh();
            try { _vueDediee.Refresh(); }
            catch
            {
                _diagRefreshContenus++;
                ReparerInterneApresRefresh();
            }
        }
    }

    // Application incrémentale d'un CollectionChanged au cache
    // stable : vrai si les arguments ont été appliqués tels
    // quels, faux si l'appelant doit retomber sur la
    // re-matérialisation complète. Validation stricte avant
    // toute mutation : indices dans les bornes, tranche retirée
    // égale à celle du cache (EgalSur, élément par élément),
    // comptes cohérents. Un Reset, une action inconnue, des
    // arguments incohérents ou une liste d'arguments hostile
    // (Count ou indexeur qui lève) donnent faux, sans mutation
    // partielle : les copies sont faites avant d'écrire. La voie
    // incrémentale fait confiance aux arguments validés, comme
    // la CollectionView de WPF fait confiance à ceux qu'elle
    // reçoit ; le filet de compte dans OnItemsCollectionChanged
    // attrape une désync sur les sources IList.
    private static bool AppliquerChangementIncremental(
        ListeSure cache,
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
                    // Indices New/Old différents (constructeur
                    // public à 5 arguments) : l'application
                    // écrit à OldStartingIndex pendant que la
                    // résolution lit NewStartingIndex — valeur
                    // en attente manquée et preuve d'absence
                    // durablement fausse. Rematérialisation
                    // (re-vérification 2026-12-06).
                    if (newStartingIndex != oldStartingIndex) return false;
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
    private static bool TrancheValide(ListeSure cache, System.Collections.IList? items, int debut)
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
    // Plafond de matérialisation du cache d'items (voir
    // MaterializeItems) : même borne que
    // SuggestionFilterHelper.MaxItemsMaterialises (RA5.8).
    private const int MaxItemsMaterialises = 100_000;

    private static List<object?> CopierItems(System.Collections.IList items)
    {
        // Capacité bornée (re-vérification cycle de vie/hostiles
        // 2026-12-06) : un Count hostile énorme allouait le
        // tableau de la copie d'un coup (OOM avant la première
        // lecture) ; la copie elle-même s'arrête au plafond de
        // matérialisation — au-delà, l'appelant incrémental
        // retombera sur la re-matérialisation bornée (les
        // comptes ne concorderont plus).
        // Une seule lecture de Count borne la copie
        // (VAL-57) : un Count hostile croissant ne change
        // plus la taille copiée d'un appel à l'autre. Repli
        // indexeur (même borne) seulement si l'énumérateur
        // refuse avant tout item ; un énumérateur qui lève
        // après des items partiels propage — l'appelant
        // incrémental retombe sur la re-matérialisation
        // bornée (aucune écriture partielle du cache : la
        // copie précède toute mutation).
        int compte = items.Count;
        if (compte < 0) compte = 0;
        int borne = Math.Min(compte, MaxItemsMaterialises);
        List<object?> copie = new(borne);
        bool enumerationReussie = false;
        try
        {
            foreach (object? item in items)
            {
                if (copie.Count >= borne) break;
                copie.Add(item);
            }
            enumerationReussie = true;
        }
        catch
        {
            if (copie.Count > 0) throw;
        }
        if (!enumerationReussie)
        {
            for (int i = 0; i < borne; i++) copie.Add(items[i]);
        }
        return copie;
    }

    // Arrivée d'une nouvelle source non vide : résolution stricte.
    private void ResolveOnReplacement(List<object?> oldCache)
    {
        object? oldItem = SelectedItem;

        if (_pendingKind == SelectionRequestKind.None)
        {
            if (oldItem == null)
            {
                SyncSelection(null, oldItem, -1, null);
                return;
            }
            int keptIndex = IndexOccurrence(oldItem, oldCache);
            if (keptIndex >= 0)
                SyncSelection(oldItem, oldItem, keptIndex, GetPathValue(oldItem, SelectedValuePath),
                    comparerIndex: _dernierIndexSynchronise < 0);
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
                SyncSelection(oldItem, oldItem, IndexOccurrence(oldItem, null), GetPathValue(oldItem, SelectedValuePath),
                    comparerIndex: _dernierIndexSynchronise < 0);
            return;
        }

        if (_pendingKind == SelectionRequestKind.Item)
        {
            object? item = _pendingItemOrValue;
            _pendingKind = SelectionRequestKind.None;
            int indexCroissance = IndexOccurrence(item, null);
            SyncSelection(item, oldItem, indexCroissance, GetPathValue(item, SelectedValuePath),
                comparerIndex: _dernierIndexSynchronise < 0);
            if (indexCroissance < 0) _selectionAbsenteSansEgal = true;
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
            // Balayage complet : la preuve « aucune
            // correspondance » est rafraîchie au chemin actuel
            // (re-vérification INCC faible).
            _rebalayerValeurEnAttente = false;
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

        int index = IndexOccurrence(current, oldCache);
        if (index >= 0)
        {
            // Toujours là (peut-être déplacé) : l'index suit
            // l'occurrence, sans événement — sauf apparition
            // (absent gardé qui vient d'entrer : index -1 ->
            // i, événement + UIA, re-vérification 2026-12-06).
            // Instance fraîche du cache (re-vérification
            // 2026-12-06) : après retrait/remplacement de
            // l'occurrence choisie parmi des doublons égaux,
            // « current » pointait l'instance retirée
            // (SelectedItem hors source, texte affiché de
            // l'ancienne instance).
            SyncSelection(_itemsCache[index], current, index, GetPathValue(_itemsCache[index], SelectedValuePath),
                comparerIndex: _dernierIndexSynchronise < 0);
        }
        else if (ContainsItem(oldCache, current))
        {
            // Retiré de la collection : effacer.
            SyncSelection(null, current, -1, null);
        }
        else
        {
            // Absent gardé (posé directement) : toujours en
            // attente d'apparition. IndexOccurrence vient de
            // prouver l'absence d'égal (re-vérification INCC
            // faible).
            SyncSelection(current, current, -1, GetPathValue(current, SelectedValuePath));
            _selectionAbsenteSansEgal = true;
        }
    }

    // Filet R-08 : après toute résolution de collection, une
    // sélection qui était dans le cache (index synchronisé >= 0)
    // et dont l'item n'y est plus (ni référence ni égal bénin,
    // EgalSur) est un retrait — effacée, jamais transférée.
    // Couvre les chemins où le Refresh de la vue (dropdown
    // ouvert) court-circuite la résolution : le journal 35
    // montrait combo et liste interne périmés sur l'hostile
    // retiré, avant et après pompe.
    private void ReparerSelectionPerimeeCombo()
    {
        try
        {
            object? current = SelectedItem;
            if (current == null || _dernierIndexSynchronise < 0) return;
            // Mémo d'index d'abord (L4B-04) : l'item choisi
            // encore à son index synchronisé, par identité
            // de référence, prouve sa présence en O(1) sans
            // code consommateur (EgalSur rend vrai sur même
            // référence) ; le balayage complet ne part que
            // si le mémo est périmé — même détection de
            // disparition, même réparation.
            int indexMemo = _dernierIndexSynchronise;
            if (indexMemo < _itemsCache.Count
                && ReferenceEquals(_itemsCache[indexMemo], current)) return;
            if (IndexOfItem(current) >= 0) return;
            SyncSelection(null, current, -1, null);
        }
        catch { /* Filet au mieux : la prochaine résolution réessaiera. */ }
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
            // Synchronisation de collection honorée
            // (re-vérification 2026-12-06) : une source
            // enregistrée par EnableCollectionSynchronization
            // et mutée en arrière-plan sous son verrou
            // levait « collection modifiée » pendant
            // l'énumération UI sans verrou — le catch
            // marquait la source définitivement échouée.
            // AccessCollection prend le verrou enregistré
            // (no-op sans enregistrement).
            System.Windows.Data.BindingOperations.AccessCollection(source, () =>
            {
            // Plafond de matérialisation (re-vérification cycle
            // de vie/hostiles 2026-12-06, miroir de
            // SuggestionFilterHelper.MaxItemsMaterialises) :
            // sans lui, une IList hostile à Count énorme (ou un
            // énumérateur infini) gelait le thread UI ou épuisait
            // la mémoire — le try/catch n'attrape ni l'un ni
            // l'autre. Au-delà du plafond, les items suivants
            // sont ignorés (sélection bornée aux 100 000
            // premiers, cohérente partout).
            if (source is System.Collections.IList list)
            {
                // Cohérence sur UNE lecture de Count (VAL-57,
                // 2026-12-06) : Count lu une fois borne
                // l'énumération. Avant, l'indexeur relisait le
                // compte implicite à chaque matérialisation —
                // un Count hostile croissant (3, 4, 5…)
                // matérialisait 5 items là où le premier Count
                // en promettait 3. L'énumération bornée rend le
                // même résultat à chaque appel. Repli indexeur
                // (même borne) seulement si l'énumérateur refuse
                // avant tout item (SEC ListeEnorme : Count
                // énorme, GetEnumerator lève, indexeur honnête) ;
                // un énumérateur qui lève après des items partiels
                // reste une source échouée (W6 : aucun partiel).
                int compte = Math.Min(list.Count, MaxItemsMaterialises);
                if (compte < 0) compte = 0;
                // Capacité posée d'avance (optimisation
                // SEC-39, 2026-12-14) : le compte borné est
                // connu, la liste ne recopiera pas son
                // tableau à chaque doublement (100 000
                // items : ~17 recopies évitées).
                if (compte > 0 && items.Capacity < compte) items.Capacity = compte;
                bool enumerationReussie = false;
                try
                {
                    foreach (object? item in list)
                    {
                        if (items.Count >= compte) break;
                        items.Add(item);
                    }
                    enumerationReussie = true;
                }
                catch
                {
                    if (items.Count > 0) throw;
                }
                if (!enumerationReussie)
                {
                    for (int i = 0; i < compte; i++) items.Add(list[i]);
                }
            }
            else
            {
                foreach (object? item in source)
                {
                    if (items.Count >= MaxItemsMaterialises) break;
                    items.Add(item);
                }
            }
            }, writeAccess: false);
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

    // Index de l'occurrence sélectionnée : IndexOfItem rend la
    // première occurrence égale — avec des doublons égaux de
    // références distinctes, Revalidate/Resolve faisaient
    // retomber SelectedIndex silencieusement sur la première
    // occurrence après un Add ou un remplacement de source (2ᵉ
    // occurrence cliquée, Add("c") -> index 0 sans événement).
    // Le Selector natif préserve l'occurrence (ItemInfo indexé).
    // Résolution : même référence à l'index synchronisé, puis
    // même référence déplacée, puis même rang d'occurrence parmi
    // les égaux (remplacement par une liste équivalente de
    // nouvelles références), puis première occurrence égale.
    private int IndexOccurrence(object? item, List<object?>? oldCache)
    {
        int actuel = _dernierIndexSynchronise;
        // Rangs dans l'ancien cache (re-vérification INCC
        // faible) : rang d'égalité (occurrence égale choisie)
        // et rang de référence (occurrence de la même
        // référence choisie). Avec des doublons de MÊME
        // référence, le premier ReferenceEquals du nouveau
        // cache n'est pas l'occurrence choisie quand une
        // insertion la précède : le chemin incrémental vivant
        // la suit par delta d'index (parité du Selector
        // natif), le remplacement la retrouve par rang de
        // référence tant que le compte de références ne
        // diminue pas (occurrence préservée ou décalée). Si
        // le compte de références diminue (occurrence
        // retirée ou remplacée), le rang d'égalité tranche,
        // comme avant.
        // Ancre d'occurrence : SelectedItem peut être une
        // instance égale distincte posée par l'application
        // (l'occurrence choisie est celle de l'index, pas
        // de l'instance) — l'instance d'occurrence est
        // alors oldCache[actuel], et c'est elle que le
        // remplacement doit retrouver (le vivant la suit
        // par delta d'index ; sans ancre, le rang
        // d'égalité retombait sur une occurrence égale
        // insérée à sa place).
        object? ancre = item;
        if (oldCache != null && actuel >= 0 && actuel < oldCache.Count
            && BornesSecurite.EgalSur(oldCache[actuel], item))
            ancre = oldCache[actuel];
        int rang = 0;
        int rangReference = 0;
        int referencesAvant = 0;
        if (oldCache != null)
        {
            for (int i = 0; i < oldCache.Count; i++)
            {
                if (ReferenceEquals(oldCache[i], ancre))
                {
                    referencesAvant++;
                    if (actuel >= 0 && i < actuel) rangReference++;
                }
                if (actuel >= 0 && i < actuel
                    && BornesSecurite.EgalSur(oldCache[i], item)) rang++;
            }
        }
        // Raccourci position inchangée : même référence à
        // l'index synchronisé ET même rang de référence
        // qu'avant (sans la garde de rang, une référence
        // distincte égale insérée avant l'occurrence
        // choisie faisait retomber la sélection sur
        // l'occurrence précédente de même référence).
        // Sans ancien cache (pose explicite), la référence
        // à l'index actuel est l'occurrence posée.
        if (actuel >= 0 && actuel < _itemsCache.Count
            && ReferenceEquals(_itemsCache[actuel], ancre))
        {
            if (oldCache == null) return actuel;
            int rangReferenceActuel = 0;
            for (int i = 0; i < actuel; i++)
                if (ReferenceEquals(_itemsCache[i], ancre)) rangReferenceActuel++;
            if (rangReferenceActuel == rangReference) return actuel;
        }
        int premierReference = -1;
        int compteReferences = 0;
        int indexRangReference = -1;
        int premier = -1;
        int indexRang = -1;
        int vu = 0;
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (ReferenceEquals(_itemsCache[i], ancre))
            {
                if (premierReference < 0) premierReference = i;
                if (compteReferences == rangReference) indexRangReference = i;
                compteReferences++;
            }
            if (!BornesSecurite.EgalSur(_itemsCache[i], item)) continue;
            if (premier < 0) premier = i;
            if (vu == rang) indexRang = i;
            vu++;
        }
        if (compteReferences == 1) return premierReference;
        if (compteReferences > 1 && compteReferences >= referencesAvant)
            return indexRangReference >= 0 ? indexRangReference : premierReference;
        return indexRang >= 0 ? indexRang : premier;
    }

    private int IndexOfValue(object? value)
    {
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (BornesSecurite.EgalSur(GetPathValue(_itemsCache[i], SelectedValuePath), value)) return i;
        }
        return -1;
    }

    private static bool ContainsItem(System.Collections.IList cache, object? item)
    {
        foreach (object? candidate in cache)
        {
            if (BornesSecurite.EgalSur(candidate, item)) return true;
        }
        return false;
    }

    // Caches de résolution de chemin : la recherche PropertyInfo
    // par réflexion (segments du chemin, propriété par (type,
    // nom), indexeurs par type) est faite UNE fois par couple,
    // pas à chaque élément à chaque frappe (GetDisplayText roule
    // sur toute la liste au filtrage). Les absences sont cachées
    // aussi (null) : un chemin introuvable ne relance pas
    // GetProperty à chaque élément. Caches statiques partagés
    // par tous les ComboBoxCustom : un type ne change pas de
    // propriétés en cours de route.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> _cacheSegmentsChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo? Chaine, PropertyInfo? Entier, bool ChaineAmbigue)> _cacheIndexeursChemin = new();

    /// <summary>
    /// Valeur d'un chemin sur un élément : chemin vide = l'élément
    /// lui-même ; sinon segments pointés ("Genre.Id"), chaque segment
    /// une propriété publique ou un indexeur ("Extra[note]", "[note]").
    /// Null-safe : un maillon null, introuvable ou qui lève donne null.
    /// Sert à SelectedValue et à DisplayMemberPath. La résolution
    /// par segments passe par les caches ci-dessus :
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
        if (open >= 0 && segment.EndsWith("]", StringComparison.Ordinal))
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
        // Animations v0.2.0 : signature d'état (muette éteinte).
        Animations.SurOuvertureInterne(d as FrameworkElement, e.NewValue is true);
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
            if ((bool)e.NewValue)
            {
                // Vue à jour dès l'ouverture : fenêtre IsDropDownOpen vrai
                // avant Opened où GetSelection lirait une vue périmée ; un
                // template consommateur sans PART_Popup lié ne passerait
                // jamais par Popup_Opened. RafraichirVueDediee est
                // idempotent (Popup_Opened le rejoue sans effet quand la vue
                // est propre).
                if (c._vueSale)
                    c.RafraichirVueDediee();
                // Filtre du texte posé fermé dès l'ouverture DP :
                // l'application ne vivait que dans Popup_Opened — un
                // template consommateur sans PART_Popup lié (liste inline)
                // ouvrait non filtré et le drapeau n'était jamais consommé.
                // Popup_Opened reste le filet idempotent (drapeau déjà
                // consommé).
                if (c.IsEditable && c._textePoseFerme)
                {
                    c._textePoseFerme = false;
                    c.ApplyFilter();
                }
                // Capture souris sur le ComboBox (parité
                // ComboBox.OnIsDropDownOpenChanged, sources
                // WPF) : avec StaysOpen vrai, le Popup ne
                // capture plus le PopupRoot — le ComboBox tient
                // la capture SubTree, ferme sur LostMouseCapture
                // hors sous-arbre et sur clic extérieur capturé
                // (UIA-07 : Expand() posait IsDropDownOpen mais
                // le menu se refermait pendant les pompes, la
                // capture PopupRoot perdue sans recapture).
                Mouse.Capture(c, CaptureMode.SubTree);
                // Surveillance focus armée dès l'ouverture si le focus vit
                // déjà dans l'épisode d'un frère :
                // OnIsKeyboardFocusWithinChanged ne part que sur transition
                // — ouvert par code pendant l'épisode frère, le retour au
                // champ du frère à sa fermeture fermait la liste au lieu
                // d'être consommé une fois (HORM-19, ordre d'ouverture
                // inversé).
                if (Keyboard.FocusedElement is DependencyObject focusEpisode
                    && c.FocusDansEpisodeFrere(focusEpisode, out Popup? popupEpisode, out DependencyObject? proprietaireEpisode))
                    c.ArmerSurveillanceFocus(popupEpisode, proprietaireEpisode);
                // Échap à la racine armé dès l'ouverture : après le retour
                // au champ d'un frère fermé (retour consommé une fois par la
                // surveillance focus), le focus vit hors de notre sous-arbre
                // et notre Échap ne partait plus — la liste restait ouverte
                // sans aucun chemin Échap. Le signal racine ferme sans
                // marquer l'événement traité : le frère focalisé traite
                // aussi son Échap (annulation préservée).
                c.ArmerEchapRacine();
                // Resync Popup différée (même filet que
                // Color/Time) : DP ouverte mais Popup
                // déconnectée = état résiduel recréé.
                c.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(c.ResynchroniserPopup));
            }
            if (!(bool)e.NewValue)
            {
                // Fin du filtre dès le signal DP synchrone
                // (L4B-01) : le drapeau de texte posé fermé et
                // le filtre vivaient jusqu'à Popup_Closed,
                // événement de démontage de la Popup dont la
                // livraison peut suivre une pose de Text
                // postérieure à la demande de fermeture — la
                // pose survivait alors moins longtemps que la
                // fermeture (drapeau effacé après coup, texte
                // perdu au remplacement de source). Le
                // callback DP part pendant SetValue, avant
                // toute pose suivante : l'ordre est
                // déterministe. Popup_Closed garde un filet
                // ClearFilter idempotent, sans toucher au
                // drapeau.
                c._textePoseFerme = false;
                // Instantané des verdicts conteneurs avant le
                // retrait du filtre (VAL-65 it.4) : le Refresh
                // et le démontage dé-réalisent le panneau
                // virtualisant, les verdicts IsEnabled lus
                // réalisés doivent survivre liste fermée (le
                // re-tampon en fin de ClearFilter les garde
                // lisibles après ses bumps, UIA-13 durci).
                c.SnapshotConteneursRealises();
                c.ClearFilter();
                // Relâche de capture à la fermeture : toute
                // capture de notre sous-arbre (contrôle ou
                // drag de scrollbar en cours dans la liste),
                // pas seulement celle du contrôle — une
                // fermeture programmatique ou Échap pendant
                // un drag laissait sinon la capture au Thumb
                // d'une Popup fermée (patron
                // ColorPickerCustom, RA5.8). Une capture
                // frère exemptée n'est jamais touchée (hors
                // sous-arbre).
                c.DesarmerExemptionCapture();
                c.DesarmerSurveillanceFocus();
                c.DesarmerEchapRacine();
                c.RelacherCaptureNotre();
                // Focus orphelin (PERSO-09 round 5) : focus
                // clavier null à la fermeture (tentative
                // d'entrée échouée) -> rendre quand même ;
                // un focus chez un autre contrôle n'est
                // jamais volé.
                c._rendreFocusALaFermeture = c._listBox?.IsKeyboardFocusWithin == true
                    || Keyboard.FocusedElement == null;
                // Restaurer le focus MAINTENANT, avant que le binding ferme
                // la Popup (parité ComboBox natif) : après destruction du
                // HWND, le focus orphelin rend Focus() fragile. Popup_Closed
                // garde le filet via le drapeau.
                if (c._rendreFocusALaFermeture && c.IsEnabled)
                {
                    if (c.IsEditable && c._editBox != null) c.RestaurerFocusSansRouvrir(c._editBox);
                    else c.Focus();
                }
            }
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedEventArgs(
                    (bool)e.NewValue ? DropDownOpenedEvent : DropDownClosedEvent, c));
            }
            c.LeverChangementExpansionUIA((bool)e.OldValue, (bool)e.NewValue);
            // Opt-in exposition fermée actif : l'ensemble
            // d'enfants change à l'ouverture (aucun item ->
            // tous) comme à la fermeture (tous -> aucun item) ;
            // invalidation dédiée qui marque les enfants
            // invalides, le cache ne doit pas servir l'ancien
            // ensemble. Défaut (exposition fermée) : chemin
            // d'origine inchangé, les enfants sont les mêmes
            // dans les deux états.
            if (!c.ExposeItemsToAutomationWhenClosed)
                c.InvaliderEnfantsExpositionUIA();
            else
                c.InvaliderPeerUIA();
        }
    }

    private static void OnDisplayMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom c)
        {
            if (c._listBox is ListeSuggestions listeSuggestions)
                listeSuggestions.CheminAffichage = c.DisplayMemberPath;
            c.RefreshDisplayText();
            // Noms UIA des items : peers recréés + enfants
            // réinitialisés si matérialisés (UIA-13).
            if (FrameworkElementAutomationPeer.FromElement(c) is ComboBoxCustomAutomationPeer peerCombo)
                peerCombo.OublierPeersItems();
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
            return ResoudreValeurAffiche(item, displayMemberPath)?.ToString() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    // Valeur brute d'affichage : la même résolution gardée que
    // ResoudreTexteAffiche, mais l'objet résolu plutôt que son
    // texte — le template gardé de ListBoxCustom /
    // TabControlCustom applique ItemStringFormat à la VALEUR
    // (comme le Binding natif de DisplayMemberPath), pas à sa
    // chaîne déjà convertie (un format « {0:0.00} » doit
    // arrondir le nombre).
    internal static object? ResoudreValeurAffiche(object? item, string? displayMemberPath)
    {
        if (item == null) return null;
        try
        {
            return !string.IsNullOrEmpty(displayMemberPath)
                ? GetPathValue(item, displayMemberPath)
                : item;
        }
        catch
        {
            return null;
        }
    }

    // Mnemonic du champ fermé (AK-01, parité ComboBox natif) :
    // la touche du texte affiché de l'item choisi focalise le
    // contrôle (le champ éditable en mode éditable) sans ouvrir
    // la liste. Enregistrement manuel : le champ est un
    // TextBlock dans un Button — un AccessText y déclencherait
    // le clic du bouton (ouverture) au lieu du focus. Mode
    // éditable : aucun mnemonic de champ (le texte tapé n'en
    // porte pas, comme le natif). L'enregistrement suit le
    // Loaded ; hors arbre, la portée PresentationSource filtre
    // de toute façon, le désenregistrement au Unloaded garde la
    // table propre. AK-01 : l'AccessText d'affichage vit dans le
    // contenu du bouton du champ ; le handler AccessKeyPressed
    // de ButtonBase (plus proche dans le bubbling) pose
    // Target=bouton et Handled, le clic ouvrait la liste au lieu
    // de focaliser le champ. Le natif met la boîte de sélection
    // HORS du ToggleButton (frère dans la grille) : aucun
    // handler bouton ne réclame la cible. Ici, handler
    // handledEventsToo qui reprend la cible pour le ComboBox
    // quand la source est notre AccessText.
    private void SurAccessKeyPressedChamp(object sender, AccessKeyPressedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, _displayAccess))
            e.Target = this;
    }

    /// <inheritdoc/>
    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        // AccessKeyEventArgs ne porte pas Handled : la
        // consommation est l'activation elle-même
        // (InvokeAccessKey), comme ButtonBase.OnAccessKey.
        if (!IsEnabled) return;
        if (IsEditable && _editBox != null) _editBox.Focus();
        else Focus();
    }

    // Première touche mnemonic d'un texte (« _Alpha » ->
    // « A » ; « __ » est un souligné littéral, sauté ;
    // souligné final ou suivi d'un blanc : aucune touche).
    private static string? CleMnemoniqueDepuisTexte(string? texte)
        => UiaHelper.CleMnemoniqueAcces(texte);

    // Texte affiché sans marqueur d'accès (même algorithme
    // qu'AccessText.RemoveAccessKeyMarker : le premier
    // « _ » simple est retiré, « __ » devient « _ »).
    private static string TexteSansMarqueurAcces(string? texte)
        => string.IsNullOrEmpty(texte)
            ? string.Empty
            : UiaHelper.RetirerMarqueursAcces(texte);

    /// <summary>
    /// Met à jour le texte du champ : le Placeholder (en gris) si rien
    /// n'est choisi, sinon le texte de l'élément choisi.
    /// </summary>
    private void RefreshDisplayText()
    {
        string? texteChoisi = SelectedItem == null ? null : GetDisplayText(SelectedItem);
        if (_displayText == null) return;
        if (SelectedItem == null)
        {
            _displayText.Text = Placeholder;
            // Binding, jamais un snapshot : poser le pinceau en
            // valeur locale figeait l'ancien thème (texte
            // noir/noir ou blanc/blanc au changement de thème,
            // rapport Samuel 2026-12-16). Le Binding suit
            // PlaceholderColor/Foreground en direct, y compris
            // un DynamicResource Theme* posé par l'app.
            _displayText.SetBinding(TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(PlaceholderColor)) { Source = this });
            if (_displayAccess != null) _displayAccess.Text = string.Empty;
        }
        else if (IsEditable)
        {
            // Mode éditable : le champ de frappe porte le
            // focus, aucun mnemonic de sélection (parité
            // native : la boîte de sélection est masquée).
            _displayText.Text = TexteSansMarqueurAcces(texteChoisi);
            _displayText.SetBinding(TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { Source = this });
            if (_displayAccess != null) _displayAccess.Text = string.Empty;
        }
        else
        {
            // Marqueur conservé sur l'AccessText superposé
            // (AK-01) : il enregistre la touche comme la
            // boîte de sélection native ; le TextBlock
            // affiche sans marqueur.
            _displayText.Text = TexteSansMarqueurAcces(texteChoisi);
            _displayText.SetBinding(TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { Source = this });
            if (_displayAccess != null) _displayAccess.Text = texteChoisi ?? string.Empty;
        }
        // En mode éditable, le champ de frappe suit la sélection —
        // sauf pendant que l'utilisateur tape (IsFocused) : on
        // n'écraserait pas sa frappe en cours. Le drapeau
        // _isUpdatingEditBox évite que cette mise à jour relance le
        // filtre (TextChanged). En mode éditable, le champ de frappe
        // suit la sélection — sauf pendant que l'utilisateur tape
        // (IsFocused). Et quand rien n'est choisi, le champ est VIDE
        // : on n'y recopie pas le Placeholder (c'était le bug — le
        // Placeholder se retrouvait écrit en noir dans le champ,
        // par-dessus le watermark gris). Le Placeholder est le
        // travail du watermark, pas du texte du champ. Texte posé
        // liste fermée en attente de filtre : sans sélection, le
        // rafraîchissement d'affichage (remplacement de source,
        // synchronisation null->null) effaçait le Text posé par
        // l'application et le champ avec — Text="Po" puis
        // ItemsSource remplacé fermé perdait la frappe posée au lieu
        // de filtrer la nouvelle source à l'ouverture (contrat v58 :
        // le texte posé survit jusqu'à la sélection ou l'ouverture).
        // Le drapeau ne survit qu'à l'absence de sélection : toute
        // synchronisation de sélection le lève (SetTextInternal),
        // donc ce cas est exactement « texte posé, rien de choisi ».
        bool textePoseEnAttente = IsEditable && SelectedItem == null && _textePoseFerme;
        // VAL-63 it.2 : la garde « champ focalisé » sautait
        // l'écriture dès que le champ détenait le focus — or le
        // transfert de bascule met le focus dans le champ AVANT la
        // pose SelectedIndex du scénario : la synchro trouvait le
        // champ focalisé, sautait l'écriture et le champ restait
        // vide (0/0 ; au journal 99, champ non focalisé, écriture
        // faite, 0/7). On ne saute que pendant une frappe réelle en
        // cours (_frappeEnCours) : une pose programme pendant un
        // focus restauré écrit le texte et laisse la sélection
        // totale (R-09, parité OnGotFocus natif).
        bool frappeProtegee = _editBox != null && _editBox.IsFocused && _frappeEnCours;
        if (IsEditable && _editBox != null && !frappeProtegee && !_isUpdatingEditBox
            && !textePoseEnAttente)
        {
            _isUpdatingEditBox = true;
            _texteEditBoxProgramme = SelectedItem == null ? string.Empty : _displayText.Text;
            _editBox.Text = _texteEditBoxProgramme;
            // La pose TextBox.Text remet la sélection à 0 :
            // focus restauré = tout sélectionné (R-09).
            if (_editBox.IsFocused) _editBox.SelectAll();
            _isUpdatingEditBox = false;
        }
        // Text suit la sélection, sauf pendant la frappe : pendant
        // qu'on tape, Text vaut le texte tapé (posé par
        // EditBox_TextChanged), pas celui de la sélection. Rien de
        // choisi = "" (le Placeholder est un affichage, pas le texte
        // du champ) — sauf texte posé en attente ci-dessus, qui
        // reste le Text.
        if (!frappeProtegee && !textePoseEnAttente)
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
        // Le texte devient celui de la sélection (ou de la frappe,
        // déjà filtrée en direct) : une demande de filtre posée
        // liste fermée ne doit plus s'appliquer à l'ouverture sur le
        // texte de sélection. Effacé AVANT le retour anticipé : Text
        // posé fermé égal au texte de la sélection posée ensuite («
        // Pomme » puis sélection « Pomme ») sortait par le retour
        // anticipé avec le drapeau encore levé — l'ouverture
        // filtrait sur l'élément choisi au lieu de montrer la liste
        // complète avec la sélection surlignée.
        _textePoseFerme = false;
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
                _texteEditBoxProgramme = nouveauTexte;
                _editBox.Text = nouveauTexte;
                _isUpdatingEditBox = false;
                // Pose programme : le contenu du champ n'est
                // plus une frappe en cours (VAL-63 it.2).
                _frappeEnCours = false;
            }
            if (IsDropDownOpen) ApplyFilter();
            else _textePoseFerme = true;
            RefreshEditWatermark();
            return;
        }

        if (string.IsNullOrEmpty(nouveauTexte))
        {
            RequestIndex(-1);
            return;
        }

        // Scrutation hors arbre : désabonné hors arbre, le cache ne
        // reflète pas les mutations de la collection — un Text posé
        // détaché cherchait dans le cache périmé, ne trouvait rien
        // et RefreshDisplayText écrasait le Text posé (perte de la
        // demande, Binding TwoWay inclus). Resynchronisation
        // complète avant la recherche, comme au Loaded.
        if (!_collectionAbonnee && ItemsSource is INotifyCollectionChanged)
            OnItemsCollectionChanged(ItemsSource,
                new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));

        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (BornesSecurite.EgauxCulture(TexteSansMarqueurAcces(GetDisplayText(_itemsCache[i])), nouveauTexte, CultureInfo.CurrentCulture))
            {
                RequestIndex(i);
                return;
            }
        }

        RefreshDisplayText();
    }

    // Surlignage de la liste sur la BONNE occurrence de
    // l'élément choisi : la liste lue est la vue dédiée
    // (_listBox.Items, v59 lot 4B) — le comptage d'occurrences
    // est inchangé. Sans Binding SelectedItem (retiré, FUZZ-03
    // run 87032df : il faisait lever le Selector natif sur item
    // hostile et choisissait le premier élément égal — doublons
    // ["a", "a", "b"] : choisir l'index 1 surlignait la ligne
    // 0), on pose ici l'index de la vue qui correspond à
    // SelectedIndex (même occurrence comptée dans la vue
    // filtrée), sous garde _isSyncingSelection pour ne pas
    // relancer SelectionChanged : la sélection ne change pas,
    // seul le surlignage se corrige. Élément filtré hors de la
    // vue : on ne touche à rien (la ListBox gère son effacement,
    // ignoré par ListBox_SelectionChanged).
    private void SyncListBoxHighlight(bool defiler = false)
    {
        long diagT0 = System.Diagnostics.Stopwatch.GetTimestamp();
        try { SyncListBoxHighlightInterne(defiler); }
        finally { DiagTicksPoseSurlignage += System.Diagnostics.Stopwatch.GetTimestamp() - diagT0; }
    }

    private void SyncListBoxHighlightInterne(bool defiler)
    {
        DiagSurlignageAppels++;
        if (_listBox == null) return;
        // Liste fermée (L4B-04, run 87032df) : le
        // surlignage est invisible et l'ouverture le
        // repose après Refresh (Popup_Opened) — le poser
        // à chaque synchronisation fermée coûtait les
        // balayages O(n) dès que le compte de la vue
        // retardait sur le cache (Refresh différé), soit
        // O(n²) sur 10 000 Add avec sélection suivante
        // (GEL 60 s). Un template sans PART_Popup (liste
        // inline toujours visible) garde la pose.
        if (_popup != null && !IsDropDownOpen) { DiagSurlignageRetoursFerme++; return; }
        // Liste sans source (template consommateur sans
        // PART_ListBox lié) : aucun surlignage à poser.
        if (_listBox.ItemsSource == null) return;
        // Pose d'index interne : stockage natif sûr avant
        // (End natif sur item hostile, R-05/R-08).
        SelectionSelectorGarde.InstallerStockagesSurs(_listBox);
        object? item = SelectedItem;
        int index = SelectedIndex;
        if (item == null || index < 0)
        {
            // Sélection combo vide : le surlignage interne
            // doit l'être aussi (R-08 : l'ancien retour
            // laissait l'index stocké périmé de la liste
            // interne après retrait de l'item choisi,
            // dropdown ouvert).
            SelectionSelectorGarde.EffacerSelectionInterne(_listBox);
            return;
        }
        if (index >= _itemsCache.Count) return;

        // Vue sans mise en forme : sans filtre, tri ni groupe,
        // VueSure sert son instantané dans l'ordre du cache —
        // l'ordre de la vue est celui du cache et la position visée
        // est l'index du cache. Les deux balayages d'occurrences
        // ci-dessous coûtaient O(n) par synchronisation, soit O(n²)
        // sur un chargement avec sélection présente (10 000 Add +
        // sélection du dernier item : balayages EgalSur et indexeur
        // ItemCollection par ajout). Le raccourci vérifie le compte
        // et l'élément à l'index ; tout écart retombe sur les
        // balayages. Piège par opérande + garde avec repli : la
        // condition monolithique levait NullReferenceException —
        // GroupDescriptions de la CollectionView de base vaut null
        // (groupement non supporté ; ListCollectionView la
        // redéfinit, VueSure non) et.Count levait dès que Filter
        // était null. Chaque opérande est évalué sous garde : un
        // opérande qui lève est nommé dans _diagOperandeRaccourciVue
        // (DIAG-R harnais) et le raccourci retombe sur les balayages
        // d'occurrences ci-dessous, qui donnent le même surlignage.
        // SortDescriptions/GroupDescriptions null = aucune mise en
        // forme (VueSure ne groupe jamais) : l'opérande est nommé et
        // le raccourci reste valide.
        string? operandeFautif = null;
        bool Operande(Func<bool> evaluation, string nom)
        {
            try { return evaluation(); }
            catch { operandeFautif ??= nom; return false; }
        }
        bool raccourciVueSansForme =
            Operande(() => ReferenceEquals(_listBox.ItemsSource, _vueDediee), "ItemsSource")
            && Operande(() => _vueDediee.Filter == null, "Filter")
            && Operande(() =>
            {
                var tris = _vueDediee.SortDescriptions;
                if (tris == null) { operandeFautif ??= "SortDescriptions(null)"; return true; }
                return tris.Count == 0;
            }, "SortDescriptions")
            && Operande(() =>
            {
                var groupes = _vueDediee.GroupDescriptions;
                if (groupes == null) { operandeFautif ??= "GroupDescriptions(null)"; return true; }
                return groupes.Count == 0;
            }, "GroupDescriptions")
            && Operande(() => _listBox.Items.Count == _itemsCache.Count, "Items.Count")
            && Operande(() => BornesSecurite.EgalSur(_itemsCache[index], item), "EgalSur");
        if (operandeFautif != null) _diagOperandeRaccourciVue = operandeFautif;
        if (raccourciVueSansForme)
        {
            PoserSurlignageListe(index, defiler);
            return;
        }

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

        PoserSurlignageListe(positionVue, defiler);
    }

    // Pose le surlignage de la liste interne à la position de
    // vue visée, sous garde de synchro (le SelectionChanged de
    // la liste ne doit pas relancer une demande explicite).
    private void PoserSurlignageListe(int positionVue, bool defiler)
    {
        if (_listBox == null) return;
        // Lecture gardée (VAL-63) : SelectedIndex natif peut porter une
        // référence différée (DeferredSelectedIndexReference) dont la
        // première lecture évalue Items.IndexOf — un Equals hostile y
        // levait hors de tout garde. Lecture impossible = index inconnu,
        // la pose ci-dessous remplace la référence par un index concret.
        int indexActuel;
        try { indexActuel = _listBox.SelectedIndex; }
        catch { indexActuel = -2; }
        if (indexActuel != positionVue)
        {
            DiagSurlignagePosesListe++;
            bool etaitEnSynchro = _isSyncingSelection;
            _isSyncingSelection = true;
            long diagT0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                _listBox.SelectedIndex = positionVue;
            }
            catch
            {
                // Surlignage au mieux (FUZZ-03, run 87032df) :
                // le Selector natif compare les items
                // (ItemInfo.Refresh -> IndexOf/Equals,
                // hachage ItemInfo) — un item hostile levait
                // hors de SyncSelection et laissait la
                // sélection incohérente (index posé, item
                // null). Le surlignage est cosmétique : la
                // sélection du ComboBox est déjà posée par
                // SyncSelection, l'échec du surlignage ne
                // doit ni lever ni la défaire. VAL-63 : deux
                // points de levée dans le Selector natif
                // (sources dotnet/wpf) — ItemSetIsSelected
                // pendant CreateDeltaSelectionChange
                // (sélection NON appliquée : SelectedItem
                // encore l'ancien) ou Object.Equals(
                // SelectedValue, …) dans
                // UpdatePublicSelectionProperties (sélection
                // appliquée, SelectedIndex déjà concret : le
                // DP stocke la valeur avant le callback).
                // Appliquée = on garde le surlignage ; sinon
                // pose -1 propre (le finally de
                // SelectionChanger.End a déjà refermé le
                // changement natif).
                object? cible = null;
                try { cible = _listBox.Items[positionVue]; } catch { /* indexeur hostile : repli -1 */ }
                object? selectionne = null;
                try { selectionne = _listBox.SelectedItem; } catch { /* repli -1 */ }
                if (cible == null || !ReferenceEquals(selectionne, cible))
                {
                    try { _listBox.SelectedIndex = -1; } catch { /* au mieux */ }
                }
            }
            finally
            {
                DiagTicksPoseListeNative += System.Diagnostics.Stopwatch.GetTimestamp() - diagT0;
                _isSyncingSelection = etaitEnSynchro;
            }
            MaterialiserIndexListeInterne();
        }

        // Défilement par conteneur d'index : ScrollIntoView(item)
        // passe par IndexOf/Equals natif non gardé — un Equals
        // hostile levait une exception Dispatcher non gérée dans
        // l'action différée d'ouverture. Réalisation par index
        // (RealiserConteneur, gardée) + BringIntoView : aucun appel
        // natif de recherche par valeur.
        if (defiler)
        {
            try
            {
                UIElement? conteneur = _listBox.ItemContainerGenerator.ContainerFromIndex(positionVue) as UIElement;
                conteneur ??= RealiserConteneur(positionVue);
                (conteneur as FrameworkElement)?.BringIntoView();
            }
            catch
            {
                // Défilement au mieux : la liste est ouverte,
                // l'item reste atteignable au clavier.
            }
        }
    }

    // Matérialise l'index différé de la liste interne (VAL-63) : le
    // Selector natif pose une DeferredSelectedIndexReference quand
    // l'index est périmé (UpdatePublicSelectionProperties, sources
    // dotnet/wpf) ; sa première lecture évalue Items.IndexOf (Equals
    // consommateur) — un item hostile levait alors hors de tout garde
    // (lecture de surlignage, énumération des valeurs locales au
    // détachement). Lecture gardée ; en cas d'échec, pose de l'index
    // concret calculé par balayage de référence puis EgalSur gardé.
    private void MaterialiserIndexListeInterne()
    {
        if (_listBox == null) return;
        try { _ = _listBox.SelectedIndex; return; }
        catch { /* référence différée hostile : matérialiser ci-dessous */ }

        object? item = null;
        try { item = _listBox.SelectedItem; } catch { /* sélection illisible : repli -1 */ }
        int index = -1;
        if (item != null)
        {
            try
            {
                int compte = _listBox.Items.Count;
                for (int i = 0; i < compte && index < 0; i++)
                {
                    object? candidat;
                    try { candidat = _listBox.Items[i]; } catch { continue; }
                    if (ReferenceEquals(candidat, item)) index = i;
                }
                for (int i = 0; i < compte && index < 0; i++)
                {
                    object? candidat;
                    try { candidat = _listBox.Items[i]; } catch { continue; }
                    if (BornesSecurite.EgalSur(candidat, item)) index = i;
                }
            }
            catch { index = -1; }
        }

        bool etaitEnSynchro = _isSyncingSelection;
        _isSyncingSelection = true;
        try
        {
            _listBox.SelectedIndex = index;
        }
        catch
        {
            // Pose refusée par le natif (Equals hostile dans son
            // changement de sélection) : l'index concret est déjà
            // stocké par le DP avant le callback — ne poser -1 que si
            // la lecture lève encore (référence différée survivante),
            // pour ne pas effacer une sélection appliquée.
            bool concret = false;
            try { _ = _listBox.SelectedIndex; concret = true; } catch { /* toujours différée */ }
            if (!concret)
            {
                try { _listBox.SelectedIndex = -1; } catch { /* au mieux */ }
            }
        }
        finally
        {
            _isSyncingSelection = etaitEnSynchro;
        }
    }

    // Bornage de l'offset de la liste déroulée : un offset
    // au-delà de l'étendue (molette au bout via le OnMouseWheel
    // natif, PageDown, offset périmé après un Refresh qui
    // rétrécit la vue) fait mesurer le VirtualizingStackPanel
    // sur le chemin « dernière page » avec un état
    // générateur/enfants désynchronisé par le Reset —
    // InsertContainer levait ArgumentOutOfRange dans le
    // UpdateLayout différé d'InitializeViewport. L'offset ne
    // persiste jamais au-delà de l'étendue : borné à l'ouverture
    // (après UpdateLayout) et à chaque ScrollChanged de la liste
    // ouverte. Le bornage pose l'offset maximal exact, le chemin
    // mesuré normal.
    private ScrollViewer? _scrollListeSurveille;

    private void BornerOffsetListe()
    {
        if (_listBox == null) return;
        ScrollViewer? scroll = WheelScrollHelper.FindInnerScrollViewer(_listBox);
        if (scroll == null) return;
        if (!ReferenceEquals(_scrollListeSurveille, scroll))
        {
            if (_scrollListeSurveille != null)
                _scrollListeSurveille.ScrollChanged -= SurScrollListeChange;
            _scrollListeSurveille = scroll;
            scroll.ScrollChanged += SurScrollListeChange;
        }
        BornerOffset(scroll);
    }

    private void SurScrollListeChange(object sender, ScrollChangedEventArgs e)
    {
        if (!IsDropDownOpen) return;
        if (sender is ScrollViewer scroll) BornerOffset(scroll);
    }

    private static void BornerOffset(ScrollViewer scroll)
    {
        double max = scroll.ScrollableHeight;
        if (Compat.EstFini(max) && scroll.VerticalOffset > max)
            scroll.ScrollToVerticalOffset(max);
    }

    // Stabilisation d'offset après changement de
    // collection, liste ouverte (VIE-15, run 87032df) :
    // le Refresh Reset de la vue désynchronise le
    // générateur et la liste réalisée du VSP quand
    // l'offset logique pointe au-delà de la nouvelle
    // étendue (retrait en fin pendant qu'on est au
    // bout) — la passe de mesure suivante (pompe ou
    // callback measureCaches Background
    // d'InitializeViewport) calcule un childIndex hors
    // bornes et _realizedChildren.Insert lève
    // ArgumentOutOfRange (sources VSP : le garde
    // ItemsChangedDuringMeasure ne couvre que les
    // changements PENDANT la mesure). BornerOffset sur
    // ScrollChanged arrive après cette mesure. Ici :
    // borner par le compte d'items AVANT la mesure
    // (offset logique = items, CanContentScroll), puis
    // layout synchrone pour resynchroniser
    // générateur/enfants dans notre pile d'appel.
    private void StabiliserOffsetApresChangement()
    {
        if (!IsDropDownOpen || _listBox == null) return;
        try
        {
            ScrollViewer? scroll = WheelScrollHelper.FindInnerScrollViewer(_listBox);
            if (scroll == null) return;
            int compte;
            try { compte = _listBox.Items.Count; }
            catch { return; }
            double maxLogique = Math.Max(0, compte - 1);
            if (scroll.VerticalOffset > maxLogique)
                scroll.ScrollToVerticalOffset(maxLogique);
            _listBox.UpdateLayout();
            BornerOffsetListe();
        }
        catch
        {
            // Stabilisation au mieux : le bornage
            // ScrollChanged reste le filet suivant.
        }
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

    // Marges du texte (affiché, éditable, watermark
    // éditable), alignées sur TextBoxCustom côte à côte
    // (rapport v0.1.87 : « Il ne sont toujours pas cote a
    // cote »). Mesure des deux templates, même Padding P :
    // TextBoxCustom applique P DEUX fois — PART_ContentHost
    // a Margin = P dans son template, et TextBoxBase
    // transmet Padding au ScrollViewer PART_ContentHost
    // (OnScrollViewerPropertyChanged, sources WPF), dont le
    // ScrollContentPresenter a Margin = Padding — plus
    // l'inset natif de TextBoxView (2 px, marge du curseur
    // bidi) : le texte part à 2P + 2 de la bordure, soit
    // 18 px au défaut (P = 8). Ici le texte affiché ne
    // recevait que la marge P de sa grille (8 px) : 10 px
    // d'écart avec le voisin. On pose donc, pour le même
    // point de départ 2P + 2 : texte affiché et AccessText
    // superposé, marge gauche P + 2 dans la grille déjà à
    // P ; champ éditable (TextBox interne Padding = 0,
    // donc glyphes à marge + inset 2), marge gauche 2P ;
    // watermark éditable, marge gauche 2P + 2.
    // MargeFinie (fuzz équipe 4) : Padding fini énorme
    // (1e308) débordait Measure via ces marges dérivées.
    private void RefreshMargesTexte()
    {
        double gauche = BornesSecurite.MargeFinie(Padding.Left);
        if (_displayText != null)
            _displayText.Margin = new Thickness(gauche + 2, 0, 0, 0);
        if (_displayAccess != null)
            _displayAccess.Margin = new Thickness(gauche + 2, 0, 0, 0);
        if (_editBox != null)
            _editBox.Margin = new Thickness(
                2 * gauche, BornesSecurite.MargeFinie(Padding.Top),
                BornesSecurite.MargeFinie(Padding.Right) + 22, BornesSecurite.MargeFinie(Padding.Bottom));
        if (_editWatermark != null)
            _editWatermark.Margin = new Thickness(
                2 * gauche + 2, BornesSecurite.MargeFinie(Padding.Top),
                BornesSecurite.MargeFinie(Padding.Right) + 22, BornesSecurite.MargeFinie(Padding.Bottom));
    }

    private void RefreshEditable()
    {
        if (_editBox == null || _displayText == null) return;
        RefreshMargesTexte();
        if (IsEditable)
        {
            _displayText.Visibility = Visibility.Collapsed;
            _editBox.Visibility = Visibility.Visible;
            _isUpdatingEditBox = true;
            // Rien de choisi : le champ garde le Text posé par
            // l'application au lieu d'être vidé.
            _texteEditBoxProgramme = SelectedItem == null ? Text : TexteSansMarqueurAcces(GetDisplayText(SelectedItem));
            _editBox.Text = _texteEditBoxProgramme;
            _isUpdatingEditBox = false;
            // Bascule : contenu programme, aucune frappe en
            // cours — la pose de sélection suivante écrit le
            // texte même champ focalisé (VAL-63 it.2).
            _frappeEnCours = false;
            // Bascule pendant focus (VAL-63, R-09) : si le
            // contrôle lui-même a déjà le focus clavier
            // (mode non éditable, seul arrêt Tab), Focus()
            // ultérieur est un no-op WPF (aucun GotFocus
            // relancé) et OnGotFocus ne transférerait
            // jamais au champ — transférer ici, sans
            // rouvrir (EditBox_GotFocus sélectionne tout).
            // Garde stricte IsKeyboardFocused : un focus
            // dans la liste de la popup n'est pas volé.
            if (IsKeyboardFocused) RestaurerFocusSansRouvrir(_editBox);
        }
        else
        {
            // Relais inverse (VAL-63, re-vérification
            // adverse) : masquer le champ qui a le focus
            // clavier l'orphelinerait (IsKeyboardFocusWithin
            // retomberait et fermerait une liste ouverte) —
            // le contrôle prend le relais avant le masquage,
            // comme FilePickerCustom.RefreshTextBoxVisibility.
            // IsEditable est déjà faux : OnGotFocus ne
            // renvoie pas le focus au champ.
            if (_editBox.IsKeyboardFocused) Focus();
            _frappeEnCours = false;
            _editBox.Visibility = Visibility.Collapsed;
            _displayText.Visibility = Visibility.Visible;
            // Le mode non éditable consomme le texte par la sélection :
            // une demande de filtre posée en mode éditable ne survit pas
            // au basculement.
            _textePoseFerme = false;
            ClearFilter();
        }
        RefreshEditWatermark();
    }

    // Clic dans le champ de frappe : la liste s'ouvre pour voir
    // les choix. VAL-63 : GotFocus seul ne distingue pas un clic
    // d'un focus clavier ou programmatique — editBox.Focus()
    // ouvrait la liste et la molette fermé+focusé (décision 17,
    // parité native) était avalée par la branche « liste ouverte
    // » (index resté 5, attendu 6 ; la popup restée ouverte
    // avalait ensuite les molettes des blocs suivants, hostiles
    // inclus). Parité ComboBox natif (OnGotFocus, sources
    // dotnet/wpf) : le focus sélectionne le texte, il n'ouvre
    // jamais ; l'ouverture au clic direct est conservée en
    // exigeant le bouton gauche enfoncé au moment du focus (un
    // clic réel pose le focus bouton enfoncé ; Tab, Focus() et
    // le focus UIA non). La frappe ouvre toujours
    // (EditBox_TextChanged), F4/Alt+flèches aussi.
    private void EditBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (!IsEditable || _editBox == null) return;
        // Nouvel épisode de focus : aucune frappe n'a encore
        // eu lieu — une pose programme avant la première
        // frappe écrit le texte (VAL-63 it.2).
        _frappeEnCours = false;
        // SelectAll toujours (R-09, parité native
        // OnGotFocus) : la restauration de focus (Tab via
        // OnGotFocus, retour après fermeture) sautait la
        // sélection du texte — taper après Tab ajoutait au
        // texte au lieu de le remplacer.
        _editBox.SelectAll();
        if (_restaurationFocusEnCours > 0) return;
        if (Mouse.LeftButton == MouseButtonState.Pressed)
            SetCurrentValue(IsDropDownOpenProperty, true);
    }

    // Restaure le focus sans rouvrir la liste (voir
    // _restaurationFocusEnCours) : Focus() lève GotFocus
    // en synchrone, le compteur couvre la fenêtre.
    private void RestaurerFocusSansRouvrir(UIElement cible)
    {
        _restaurationFocusEnCours++;
        try { cible.Focus(); }
        finally { _restaurationFocusEnCours--; }
    }

    // Frappe : on filtre la liste (contient le texte, insensible à la
    // casse) et on s'assure que la liste est ouverte.
    private void EditBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
    {
        if (!IsEditable || _isUpdatingEditBox) return;
        // Écho différé d'une pose programmee (L4B-01) : le
        // TextChanged livré après la fin de la pose relisait
        // le texte posé comme une frappe (réouverture +
        // consommation du drapeau de filtre fermé). Une vraie
        // frappe change le texte par rapport à la dernière
        // valeur programmee ou tapée : elle passe toujours.
        string texteChamp = _editBox?.Text ?? string.Empty;
        if (texteChamp == _texteEditBoxProgramme) return;
        // Frappe réelle (VAL-63 it.2) : la synchro de
        // sélection ne doit pas écraser ce texte tant
        // qu'aucun geste de validation n'a clos l'épisode.
        _frappeEnCours = true;
        _texteEditBoxProgramme = texteChamp;
        // Text vaut le texte tapé pendant la frappe.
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
            // Synchro centrale plutôt que poser SelectedItem seul : avec
            // des doublons égaux, poser l'élément ne changerait pas le
            // DP (valeur égale) et l'index surligné serait perdu.
            // SyncSelection pose avec SetCurrentValue (RA2.5) et compare
            // l'index. Validation (VAL-63 it.2) : la frappe se clôt, la
            // synchro écrit le texte choisi et sélectionne tout avant le
            // transfert de focus ci-dessous.
            _frappeEnCours = false;
            if (choix != null) RequestExplicitItem(choix);
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _frappeEnCours = false;
            _isUpdatingEditBox = true;
            _texteEditBoxProgramme = SelectedItem == null ? string.Empty : TexteSansMarqueurAcces(GetDisplayText(SelectedItem));
            _editBox.Text = _texteEditBoxProgramme;
            _isUpdatingEditBox = false;
            SetTextInternal(_editBox.Text);
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Down && IsDropDownOpen)
        {
            // Bas depuis le champ (VAL-65 it.2, R-11) :
            // le focus va à la liste ET le surlignage
            // avance au premier sélectionnable visible
            // (ou au suivant du surligné) — Focus() seul
            // ne déplaçait rien, Entrée fermait à -1.
            _listBox?.Focus();
            DeplacerSurlignageListe(1);
            e.Handled = true;
        }
        else if (e.Key == Key.Down && !IsDropDownOpen)
        {
            // Bas liste fermée : ouvre la liste (le champ de frappe
            // garde le focus, Popup_Opened ne le déplace pas en
            // éditable) — avant, Bas ne faisait rien liste fermée et
            // seul le clic ou la frappe ouvrait.
            SetCurrentValue(IsDropDownOpenProperty, true);
            e.Handled = true;
        }
    }

    // Premier élément visible (après filtre, dans la vue
    // dédiée) : celui qu'Entrée valide quand rien n'est surligné.
    private object? FirstVisibleItem()
    {
        if (_listBox == null) return null;
        // Par index (VAL-63) : ContainerFromItem compare par EqualsEx
        // natif (item cherché hostile = levée) et l'énumération de la
        // vue n'apporte rien sur un balayage indexé gardé. Même
        // sémantique : premier item réalisé, sinon premier visible au
        // filtre (sans conteneur généré, l'élément est visible si le
        // filtre ne l'a pas exclu). Saut des non-sélectionnables
        // (VAL-65 it.2, R-11) : Entrée sans surlignage validait
        // Alpha désactivée, premier réalisé de la vue filtrée —
        // le verdict est celui d'EstSelectionnable, par
        // occurrence (CarteCacheParVue).
        int compte;
        try { compte = _listBox.Items.Count; }
        catch { return null; }
        _budgetRealisation = PlafondRealisationsParGeste;
        int[] carte = CarteCacheParVue();
        for (int v = 0; v < compte; v++)
        {
            int cache = v < carte.Length ? carte[v] : -1;
            bool selectionnable = cache >= 0
                ? EstSelectionnable(cache)
                : ConteneurVueSelectionnable(v);
            if (!selectionnable) continue;
            object? item;
            try { item = _listBox.Items[v]; }
            catch { continue; }
            bool realise;
            try { realise = _listBox.ItemContainerGenerator.ContainerFromIndex(v) != null; }
            catch { realise = false; }
            if (realise || IsItemVisible(item)) return item;
        }
        return null;
    }

    // Verdict conteneur seul pour un index de vue sans
    // correspondance cache (VAL-65 it.2) : conteneur
    // réalisé désactivé = non sélectionnable, absent =
    // sélectionnable (parité FindFocusable natif, qui ne
    // peut rien conclure sans conteneur).
    private bool ConteneurVueSelectionnable(int indexVue)
    {
        try
        {
            UIElement? conteneur = _listBox?.ItemContainerGenerator.ContainerFromIndex(indexVue) as UIElement;
            if (conteneur != null) return conteneur.IsEnabled;
            // VAL-65 it.4 : conteneur absent (dé-réalisé liste
            // fermée) — même verdict complet qu'EstSelectionnable
            // (sonde de style, puis cache d'occurrence), jamais
            // le repli « null = sélectionnable » qui choisissait
            // la ligne désactivée par ItemContainerStyle.
            object? item = _listBox != null && indexVue >= 0 && indexVue < _listBox.Items.Count
                ? _listBox.Items[indexVue]
                : null;
            if (item is UIElement element && !element.IsEnabled) return false;
            bool? sonde = SondeStyleConteneur(item);
            if (sonde.HasValue) return sonde.Value;
            int[] carte = CarteCacheParVue();
            int indexCache = indexVue >= 0 && indexVue < carte.Length ? carte[indexVue] : -1;
            return LireVerdictCache(indexCache) ?? true;
        }
        catch { return true; }
    }

    private bool IsItemVisible(object? item)
    {
        string texte = _editBox?.Text ?? string.Empty;
        if (string.IsNullOrEmpty(texte)) return true;
        // Culture : même comparaison que les suggestions
        // (SuggestionFilterHelper. Correspond, parité TextSearch) —
        // OrdinalIgnoreCase refusait « I » pour « ıspanak » en
        // tr-TR.
        return SuggestionFilterHelper.Correspond(
            GetDisplayText(item), texte, AutoCompleteFilterMode.Contains);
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
        _versionCacheUIA++;
        InvaliderCartesUIA();
        InvaliderEnfantsUIA();
        // Le setter Filter rafraîchit déjà la vue
        // (CollectionView.Filter appelle Refresh) : le
        // RafraichirVueDediee qui suivait doublait le Refresh à
        // chaque frappe. L'assignation se fait maintenant sous la
        // même garde de synchro que RafraichirVueDediee, pour que le
        // Refresh du setter ne route aucun SelectionChanged fabriqué
        // avant la résolution de sélection.
        if (string.IsNullOrEmpty(filtre) && _vueDediee.Filter == null)
        {
            if (_vueSale) RafraichirVueDediee();
        }
        else
        {
            bool etaitEnSynchro = _isSyncingSelection;
            _isSyncingSelection = true;
            try
            {
                try
                {
                    if (string.IsNullOrEmpty(filtre)) _vueDediee.Filter = null;
                    else _vueDediee.Filter = item => IsItemVisible(item);
                }
                catch
                {
                    // Même containment que RafraichirVueDediee
                    // (R-08) : le Refresh du setter Filter
                    // dé-lie les conteneurs filtrés ; un
                    // Equals hostile (EqualsEx) y lève. La
                    // valeur Filter est assignée avant le
                    // Refresh du setter : réparation + rejeu
                    // contenu, la frappe continue.
                    _diagRefreshContenus++;
                    ReparerInterneApresRefresh();
                    RafraichirVueContenue();
                }
            }
            finally
            {
                _isSyncingSelection = etaitEnSynchro;
            }
            _vueSale = false; // le setter Filter a rafraîchi la vue
            // Même re-pose de version après Refresh que
            // RafraichirVueDediee (VAL-65 it.2).
            _versionCacheUIA++;
            InvaliderCartesUIA();
            // Réparation interne après le Refresh du setter
            // (même filet que RafraichirVueDediee) : un
            // changement natif pendant (Deselect de
            // nettoyage de conteneur) ne doit pas re-poser
            // un index périmé à la prochaine lecture.
            ReparerInterneApresRefresh();
        }
        // La vue vient de changer : le surlignage doit viser la
        // bonne occurrence dans la vue filtrée.
        SyncListBoxHighlight();
    }

    private void ClearFilter()
    {
        if (_listBox == null) return;
        // Filtre déjà retiré : rien à faire, et surtout ne
        // pas toucher _vueSale (des items ont pu changer
        // liste fermée ; Popup_Opened rafraîchira). Avant :
        // Filter=null inconditionnel + RafraichirVueDediee
        // re-salissait la vue à chaque fermeture.
        if (_vueDediee.Filter == null) return;
        _versionCacheUIA++;
        InvaliderCartesUIA();
        InvaliderEnfantsUIA();
        bool etaitEnSynchro = _isSyncingSelection;
        _isSyncingSelection = true;
        try
        {
            try
            {
                _vueDediee.Filter = null;
            }
            catch
            {
                // Même containment que RafraichirVueDediee
                // (R-08) : dé-liaison de conteneur hostile
                // pendant le Refresh du setter (EqualsEx).
                _diagRefreshContenus++;
                ReparerInterneApresRefresh();
                RafraichirVueContenue();
            }
        }
        finally
        {
            _isSyncingSelection = etaitEnSynchro;
        }
        _vueSale = false; // le setter Filter a rafraîchi la vue
        _versionCacheUIA++; // re-pose après Refresh (VAL-65 it.2)
        InvaliderCartesUIA();
        ReparerInterneApresRefresh();
        // Aucun re-tampon de verdicts à faire (VAL-65
        // it.5) : la validité du cache de verdicts est
        // par références (item à l'index, style,
        // sélecteur), jamais par _versionCacheUIA — les
        // deux bumps ci-dessus ne l'invalident pas, et
        // retirer le filtre ne change aucun de ses
        // intrants (ni items, ni style/sélecteur, ni
        // IsEnabled) : l'instantané de fermeture pris
        // juste avant l'appel (VAL-65 it.4) reste
        // lisible tel quel.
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

    #region Validation (nouveau v61)

    private static void OnValidationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboBoxCustom control) control.RefreshValidation();
    }

    // TextBlock du message (PART_ValidationText), retrouvé à
    // OnApplyTemplate ; null tant que le template n'est pas
    // appliqué ou si un template consommateur ne fournit pas
    // la partie (dégradation gracieuse RA6.1 : bordure et
    // HelpText fonctionnent quand même).
    private Controls.TextBlock? _validationText;

    // Message de validation effectif servi en HelpText UIA
    // (borné, sans glyphe), recalculé par RefreshValidation.
    // Le peer le rend quand l'app n'a pas posé d'aide
    // (priorité : aide de l'app > message).
    private string _messageValidationUia = string.Empty;

    /// <summary>Message de validation effectif (pour le peer UIA : HelpText).</summary>
    internal string MessageValidationUia => _messageValidationUia;

    // Garde de réentrance (même patron que ValidateText de
    // TextBoxCustom) : poser EffectiveValidationState peut
    // déclencher un handler consommateur qui repose un état
    // ou un texte, donc RefreshValidation en pleine passe.
    // La réentrance devient une passe unique sur l'état
    // courant, après la passe en cours.
    private bool _enRefreshValidation;
    private bool _refreshValidationEnAttente;

    private void RefreshValidation()
    {
        if (_enRefreshValidation)
        {
            _refreshValidationEnAttente = true;
            return;
        }
        _enRefreshValidation = true;
        try
        {
            do
            {
                _refreshValidationEnAttente = false;
                RefreshValidationUneFois();
            }
            while (_refreshValidationEnAttente);
        }
        finally
        {
            _enRefreshValidation = false;
        }
    }

    private void RefreshValidationUneFois()
    {
        var (effectif, messageAffiche, messageUia, espaceArme) = ValidationHelper.Calculer(
            ValidationState, ValidationMessage,
            regleInterneActive: false,
            regleInterneInvalide: false,
            messageInterne: null,
            afficherMessageInterne: true,
            afficherMessageNormal: ShowNormalValidationMessage);
        ValidationState? ancienEffectif = EffectiveValidationState;
        string ancienUia = _messageValidationUia;
        if (ancienEffectif != effectif) SetValue(EffectiveValidationStatePropertyKey, effectif);
        _messageValidationUia = messageUia == null ? string.Empty : ValidationHelper.TexteUiaValidation(messageUia);
        Brush? pinceau = ValidationHelper.PinceauMessage(
            effectif, ValidationMessageForeground, ValidationErrorBrush, ValidationSuccessBrush);
        ValidationHelper.UpdateValidation(
            _validationText, this, effectif, messageAffiche, espaceArme,
            ValidationMessagePosition, ValidationMessageLines, pinceau, ShowValidationIcon);
        // Notification UIA seulement sur changement du HelpText
        // effectif (aide de l'app prioritaire) : revalider à
        // chaque frappe ne spamme pas le lecteur d'écran.
        if (ancienEffectif != effectif || !string.Equals(ancienUia, _messageValidationUia, StringComparison.Ordinal))
            ValidationHelper.NotifierUia(this, ancienUia, _messageValidationUia);
    }

    #endregion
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
        // Delta = 0 avalé avant tout, même WheelScrollEnabled =
        // false (doctrine VAL-34, re-vérification adverse
        // 2026-12-06) : le OnMouseWheel natif du ScrollViewer de
        // la liste ferait MouseWheelUp en bulle.
        if (e.Delta == 0) { e.Handled = true; return; }
        // WheelScrollEnabled = false : notre interception tunnel ne
        // fait rien, le ScrollViewer de la liste défile en bulle
        // comme un ComboBox WPF plain (son OnMouseWheel natif
        // consomme aux bouts).
        if (!WheelScrollEnabled) return;
        if (_listBox == null) return;
        ScrollViewer? scroll = WheelScrollHelper.FindInnerScrollViewer(_listBox);
        if (scroll == null) return;
        // Déférence aux défilables imbriqués : un contenu de ligne
        // défilable ou un ComboBox focusé dans la liste consomme sa
        // molette avant la liste déroulée (même arbitrage que
        // ListBoxCustom).
        if (WheelScrollHelper.SourceDansDefilableInterne(
                e.OriginalSource as DependencyObject, _listBox, scroll, e, out bool avale))
        {
            if (avale) e.Handled = true;
            return;
        }
        WheelScrollHelper.ScrollInnerList(scroll, e);
        // Au bout, consommer quand même : ScrollInnerList laisse
        // l'événement libre au bout (relais aux ancêtres, doctrine
        // des listes de page) — dans la Popup modale, le
        // OnMouseWheel natif en bulle posait alors un offset au-delà
        // de l'étendue (SetVerticalOffset sans bornage), le chemin
        // de mesure fragile du VSP après Reset. Consommer ici : la
        // page derrière ne défile pas (arbre Popup séparé) et
        // l'offset ne dépasse jamais l'étendue par la molette.
        if (!e.Handled && !WheelScrollHelper.PeutDefilerSens(scroll, e))
            e.Handled = true;
    }

    // Molette fermé + focusé : parité
    // ComboBox WPF prouvée dans les sources dotnet/wpf
    // (ComboBox.cs, OnMouseWheel, class handler bulle
    // handledEventsToo = true) :
    // - focus clavier dans le contrôle, liste fermée : Delta < 0
    //   (molette bas) choisit l'élément suivant, Delta > 0
    //   (molette haut) le précédent, borné aux extrémités sans
    //   rebouclage (SelectNext/SelectPrev) ; sans sélection, un
    //   cran bas choisit le premier élément, un cran haut ne
    //   choisit rien (asymétrie native) ; l'événement est marqué
    //   traité dans tous les cas, bornes incluses — la page
    //   derrière ne défile pas ;
    // - liste ouverte : l'événement est avalé (la liste a déjà
    //   défilé en tunnel ou en bulle avant d'arriver ici ; aux
    //   bouts, la page derrière la Popup ne défile pas) ;
    // - focus hors du contrôle, liste fermée : on ne touche à
    //   rien, la page défile (le natif fait pareil).
    // Déviation documentée : Delta = 0 ne change pas la
    // sélection ici, alors que le natif tombe dans sa branche
    // « sinon » et choisit le précédent — un Delta 0 est
    // synthétique seulement (aucune molette réelle n'en émet),
    // et la doctrine de la librairie (VAL-34) veut qu'un Delta 0
    // ne change rien, nulle part. L'événement reste marqué
    // traité quand le focus est dans le contrôle, comme le
    // natif. Sélection par index seulement
    // (IndexCibleMoletteSelectable + SelectedIndex, saut des
    // non-sélectionnables comme SelectItemHelper) : aucun
    // Equals/GetHashCode d'élément n'est appelé par ce chemin,
    // les éléments hostiles sont sûrs.
    // WheelScrollEnabled ne gate pas ce handler : c'est le
    // comportement bulle natif, pas notre arbitrage tunnel.
    private void ComboBox_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Ordre natif (sources dotnet/wpf, ComboBox.OnMouseWheel,
        // re-vérification adverse 2026-12-06) : liste ouverte =
        // événement avalé dans tous les cas, focus ou non — le
        // natif ne teste pas IsEnabled avant ce point. Avant, un
        // ComboBox désactivé liste ouverte (IsEnabled posé à faux
        // par l'hôte pendant l'ouverture) laissait la molette
        // remonter aux ancêtres au lieu de l'avaler.
        if (IsDropDownOpen) { e.Handled = true; return; }
        if (!IsEnabled) return;
        if (!IsKeyboardFocusWithin) return;
        _budgetRealisation = PlafondRealisationsParGeste;
        int cible = IndexCibleMoletteSelectable(
            SelectedIndex, _itemsCache.Count, e.Delta, EstSelectionnable);
        // Molette fermée = validation (VAL-63 it.2) : la
        // pose écrit le texte du nouvel index dans le champ
        // focalisé, comme une pose programme.
        if (cible >= 0)
        {
            _frappeEnCours = false;
            SetCurrentValue(SelectedIndexProperty, cible);
        }
        e.Handled = true;
    }

    // Sélectionnable au sens de SelectItemHelper du ComboBox WPF
    // (sources dotnet/wpf) : le natif saute les éléments non
    // sélectionnables — élément UIElement désactivé, ou
    // conteneur désactivé (ligne grisée par ItemContainerStyle :
    // le clic ne peut pas la choisir, la molette et le clavier
    // ne doivent pas la choisir non plus). Conteneur non
    // réalisé (virtualisation, recyclage, liste fermée) : le
    // natif le GÉNÈRE pour décider (SelectItemHelper.GetContainer
    // passe par le générateur) — VAL-65 E : ContainerFromIndex
    // rendait null pour le conteneur désactivé dé-réalisé et la
    // molette choisissait l'index désactivé. Réalisation bornée
    // (PlafondRealisationsParGeste par geste d'entrée) : au-delà,
    // sélectionnable (repli d'avant, jamais de gel sur une liste
    // géante de désactivés). Lecture par index seulement ;
    // tout échec = sélectionnable (jamais de levée dans un
    // handler d'entrée).
    private const int PlafondRealisationsParGeste = 32;
    private int _budgetRealisation;

    // Carte index cache -> index vue sous filtre (R-11) :
    // le générateur de la liste interne indexe la VUE
    // filtrée, pas le cache — lire ContainerFromIndex
    // (indexCache) sous filtre rendait le conteneur d'un
    // autre item (verdict IsEnabled faux). Carte par
    // référence reconstruite à chaque version du cache
    // UIA (filtre et items bumpent _versionCacheUIA),
    // bornée à un balayage de la vue par version.
    private System.Collections.Generic.Dictionary<object, int>? _carteVueFiltre;
    // Carte index cache -> index vue par occurrence
    // (VAL-65, option B) : résolution O(1) du conteneur
    // d'un item pour la délégation d'enfants du peer
    // virtuel, doublons internés distingués (la carte
    // référence -> première vue ci-dessus les confond).
    // Construite avec _carteVueFiltre, même version.
    private int[]? _indexVueParCache;
    private int _versionCarteVue = -1;
    // Comptes figés à la construction des cartes : une carte
    // construite pendant un état transitoire (Reset de Refresh,
    // attache ItemsSource pas encore faite) gardait la version
    // courante avec une vue vide ou partielle — tout écart de
    // compte force la reconstruction.
    private int _compteVueCarte = -1;
    private int _compteCacheCarte = -1;
    // Extension append de la carte vue (L4B-04, push 218) :
    // même patron que les cartes occurrences/indices du
    // push 216 — quand toutes les mutations depuis la
    // construction sont des ajouts en fin de cache (drapeau
    // posé par le handler qui applique la mutation, jamais
    // déduit par comparaison de préfixe) et que la vue est
    // sans mise en forme (ni filtre, ni tri, ni groupe : la
    // vue passthrough sert le cache dans son ordre, donc
    // l'index vue d'un item existant ne bouge pas et celui
    // d'un item ajouté est son index cache), la carte
    // s'étend sur la seule tranche ajoutée en O(delta)
    // au lieu de se reconstruire en O(n) à chaque pose de
    // sélection pendant une rafale d'Add. Toute autre
    // mutation, changement de filtre, re-matérialisation ou
    // re-pose de version après Refresh invalide l'extension
    // (InvaliderCartesUIA) : reconstruction complète comme
    // avant. La tranche ajoutée est vérifiée par référence
    // contre la vue (O(delta)) : tout écart retombe sur la
    // reconstruction, jamais d'index deviné.
    private bool _carteVueInvalidee = true;
    private bool _carteSansForme;

    private int IndexVueFiltre(int indexCache)
    {
        if (_listBox == null) return -1;
        if (_carteVueFiltre == null || _versionCarteVue != _versionCacheUIA
            || _compteVueCarte != _listBox.Items.Count
            || _compteCacheCarte != _itemsCache.Count)
        {
            long diagT0 = System.Diagnostics.Stopwatch.GetTimestamp();
            // Extension append (L4B-04, push 218) : voir
            // _carteVueInvalidee. Conditions toutes requises :
            // append pur depuis la construction, vue sans
            // forme à la construction et à la lecture,
            // croissance égale des deux côtés, tranche
            // ajoutée alignée par référence dans la vue.
            if (!_carteVueInvalidee && _carteVueFiltre != null && _indexVueParCache != null
                && _carteSansForme && VueSansForme()
                && _compteCacheCarte >= 0 && _compteVueCarte == _compteCacheCarte
                && _indexVueParCache.Length == _compteCacheCarte
                && _itemsCache.Count >= _compteCacheCarte
                && _listBox.Items.Count - _compteVueCarte == _itemsCache.Count - _compteCacheCarte
                && TrancheVueAlignee(_compteCacheCarte))
            {
                int ancienCompte = _compteCacheCarte;
                System.Array.Resize(ref _indexVueParCache, _itemsCache.Count);
                for (int i = ancienCompte; i < _itemsCache.Count; i++)
                {
                    object? item = _itemsCache[i];
                    // Sans forme, l'index vue est l'index
                    // cache ; un item nul reste hors carte
                    // (même sémantique que la reconstruction).
                    _indexVueParCache[i] = item == null ? -1 : i;
                    if (item != null && !_carteVueFiltre.ContainsKey(item))
                        _carteVueFiltre[item] = i;
                }
                _versionCarteVue = _versionCacheUIA;
                _compteVueCarte = _listBox.Items.Count;
                _compteCacheCarte = _itemsCache.Count;
                DiagExtensionsCarteVue++;
                DiagTicksCarteVue += System.Diagnostics.Stopwatch.GetTimestamp() - diagT0;
            }
            else
            {
            DiagCarteVueReconstructions++;
            _carteVueFiltre = new System.Collections.Generic.Dictionary<object, int>(
                Compat.ComparateurReference);
            var filesVue = new System.Collections.Generic.Dictionary<object, System.Collections.Generic.Queue<int>>(
                Compat.ComparateurReference);
            for (int i = 0; i < _listBox.Items.Count; i++)
            {
                object? item = _listBox.Items[i];
                if (item == null) continue;
                if (!_carteVueFiltre.ContainsKey(item))
                    _carteVueFiltre[item] = i;
                if (!filesVue.TryGetValue(item, out System.Collections.Generic.Queue<int>? file))
                {
                    file = new System.Collections.Generic.Queue<int>();
                    filesVue[item] = file;
                }
                file.Enqueue(i);
            }
            _indexVueParCache = new int[_itemsCache.Count];
            for (int i = 0; i < _itemsCache.Count; i++)
            {
                _indexVueParCache[i] = -1;
                object? item = _itemsCache[i];
                if (item != null && filesVue.TryGetValue(item, out System.Collections.Generic.Queue<int>? file)
                    && file.Count > 0)
                    _indexVueParCache[i] = file.Dequeue();
            }
            _versionCarteVue = _versionCacheUIA;
            _compteVueCarte = _listBox.Items.Count;
            _compteCacheCarte = _itemsCache.Count;
            _carteSansForme = VueSansForme();
            _carteVueInvalidee = false;
            DiagTicksCarteVue += System.Diagnostics.Stopwatch.GetTimestamp() - diagT0;
            }
        }
        object? cible = _itemsCache[indexCache];
        return cible != null && _carteVueFiltre.TryGetValue(cible, out int vue) ? vue : -1;
    }

    // Tranche ajoutée alignée (L4B-04, push 218) : chaque
    // item cache ajouté depuis la construction occupe, par
    // référence, la position vue de même rang (vue sans
    // forme). O(delta) ; tout écart refuse l'extension.
    // Références seulement : aucun Equals/GetHashCode
    // d'item n'est exécuté.
    private bool TrancheVueAlignee(int ancienCompteCache)
    {
        if (_listBox == null) return false;
        for (int i = ancienCompteCache; i < _itemsCache.Count; i++)
        {
            if (i >= _listBox.Items.Count) return false;
            if (!ReferenceEquals(_listBox.Items[i], _itemsCache[i])) return false;
        }
        return true;
    }

    // Index vue d'un index cache, par occurrence (VAL-65,
    // option B) : -1 si l'item est filtré hors vue ou si
    // la liste est absente. O(1) amorti (cartes cachées
    // par version, voir IndexVueFiltre).
    private int IndexVueParCache(int indexCache)
    {
        if (_listBox == null || indexCache < 0 || indexCache >= _itemsCache.Count) return -1;
        _ = IndexVueFiltre(indexCache);
        return _indexVueParCache != null && indexCache < _indexVueParCache.Length
            ? _indexVueParCache[indexCache]
            : -1;
    }

    // Vue sans mise en forme (VAL-65 it.2) : sans filtre,
    // tri ni groupe, et comptes égaux, la vue dédiée sert
    // le cache dans son ordre (VueSure passthrough /
    // instantané d'ordre cache) — l'index vue EST l'index
    // cache, par construction. Même garde que le
    // raccourci de SyncListBoxHighlight.
    private bool VueSansForme()
    {
        try
        {
            if (_listBox == null || !ReferenceEquals(_listBox.ItemsSource, _vueDediee)) return false;
            if (_vueDediee.Filter != null) return false;
            var tris = _vueDediee.SortDescriptions;
            if (tris != null && tris.Count != 0) return false;
            var groupes = _vueDediee.GroupDescriptions;
            if (groupes != null && groupes.Count != 0) return false;
            return _listBox.Items.Count == _itemsCache.Count;
        }
        catch { return false; }
    }

    // Index vue d'un index cache par balayage d'occurrence
    // par référence (VAL-65 it.2) : repli autoritaire
    // quand la carte par version rend -1 ou un index dont
    // la référence ne correspond pas — un item présent
    // dans la vue actuelle est retrouvé à sa vraie
    // occurrence, un item filtré hors vue rend -1.
    private int IndexVueParOccurrenceBalayage(int indexCache)
    {
        if (_listBox == null || indexCache < 0 || indexCache >= _itemsCache.Count) return -1;
        object? cible = _itemsCache[indexCache];
        int occurrence = 0;
        for (int i = 0; i <= indexCache; i++)
            if (ReferenceEquals(_itemsCache[i], cible)) occurrence++;
        int compte = 0;
        for (int v = 0; v < _listBox.Items.Count; v++)
        {
            if (!ReferenceEquals(_listBox.Items[v], cible)) continue;
            compte++;
            if (compte == occurrence) return v;
        }
        return -1;
    }

    // Carte index vue -> index cache par occurrence de
    // référence (VAL-65 it.2), construite en O(vue+cache)
    // pour la navigation ouverte et le premier visible :
    // doublons internés distingués, items nuls comptés
    // par leur file propre.
    private int[] CarteCacheParVue()
    {
        int compteVue = _listBox?.Items.Count ?? 0;
        var carte = new int[compteVue];
        var files = new System.Collections.Generic.Dictionary<object, System.Collections.Generic.Queue<int>>(
            Compat.ComparateurReference);
        var fileNuls = new System.Collections.Generic.Queue<int>();
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            object? item = _itemsCache[i];
            if (item == null) { fileNuls.Enqueue(i); continue; }
            if (!files.TryGetValue(item, out System.Collections.Generic.Queue<int>? file))
            {
                file = new System.Collections.Generic.Queue<int>();
                files[item] = file;
            }
            file.Enqueue(i);
        }
        for (int v = 0; v < compteVue; v++)
        {
            carte[v] = -1;
            object? item = _listBox!.Items[v];
            if (item == null)
            {
                if (fileNuls.Count > 0) carte[v] = fileNuls.Dequeue();
            }
            else if (files.TryGetValue(item, out System.Collections.Generic.Queue<int>? file) && file.Count > 0)
            {
                carte[v] = file.Dequeue();
            }
        }
        return carte;
    }

    // Verdict de navigation (molette, clavier, frappe,
    // surlignage, premier visible) : ordre autoritaire
    // VAL-65 it.4 — conteneur vivant, réalisation bornée,
    // sonde de style, cache d'occurrence, repli vrai. Le
    // cache ne décide jamais avant la sonde sur ce chemin :
    // un verdict enregistré avant l'évaluation du
    // DataTrigger d'ItemContainerStyle (pose du style sur
    // la liste interne sans bump de version, ou lecture
    // d'un conteneur fraîchement généré) choisissait la
    // ligne désactivée liste fermée (régression VAL-65 E
    // du push UIA-13 9021ced, journal 117).
    private bool EstSelectionnable(int index)
        => EstSelectionnable(index, cacheDAbord: false);

    private bool EstSelectionnable(int index, bool cacheDAbord)
    {
        try
        {
            if (index < 0 || index >= _itemsCache.Count) return false;
            if (_itemsCache[index] is UIElement element && !element.IsEnabled)
                return false;
            // Fast-path style librairie anticipé
            // (optimisation SEC-39, 2026-12-14) : quand le
            // générateur n'a jamais démarré, le conteneur
            // brut ci-dessous est nécessairement null et
            // le fast-path L2 plus bas rend « vrai » sous
            // ses conditions (style librairie, aucun
            // sélecteur, item non nul non-UIElement) —
            // les mêmes, évaluées avant la résolution
            // cache -> vue (VueSansForme, indexeur de vue,
            // ContainerFromIndex) qu'une marche client
            // paie par item liste fermée. Verdict et
            // enregistrement identiques au fast-path L2 ;
            // toute autre configuration retombe sur le
            // chemin complet inchangé.
            if (cacheDAbord
                && _itemsCache[index] != null
                && _itemsCache[index] is not UIElement
                && _styleItemLibrairie != null
                && _listBox != null
                && _listBox.ItemContainerGenerator.Status
                    == System.Windows.Controls.Primitives.GeneratorStatus.NotStarted
                && ReferenceEquals(_listBox.ItemContainerStyle, _styleItemLibrairie)
                && _listBox.ItemContainerStyleSelector == null)
            {
                DiagFastPathStyleLibrairie++;
                EnregistrerVerdictConteneur(index, true);
                return true;
            }
            // Résolution cache -> vue : sans mise en forme, l'index vue
            // est l'index cache (VueSansForme) — le chemin direct
            // d'avant B, qui lisait le conteneur désactivé et sautait.
            // Sinon, carte par occurrence (option B : la carte
            // première-occurrence lisait le conteneur du premier doublon
            // égal pour les suivants), vérifiée par référence : un -1 ou
            // un index dont la référence ne correspond pas retombe sur
            // le balayage d'occurrence de la vue actuelle — une carte
            // figée sur un état transitoire ne peut plus convertir un
            // conteneur désactivé en sélectionnable.
            int indexVue = VueSansForme() ? index : IndexVueParCache(index);
            if (indexVue >= 0 && _listBox != null
                && (indexVue >= _listBox.Items.Count
                    || !ReferenceEquals(_listBox.Items[indexVue], _itemsCache[index])))
                indexVue = IndexVueParOccurrenceBalayage(index);
            if (indexVue < 0) indexVue = IndexVueParOccurrenceBalayage(index);
            // Item filtré hors de la vue : pas de conteneur
            // à interroger (le verdict item ci-dessus tient,
            // repli sélectionnable comme avant).
            if (indexVue < 0) return true;
            UIElement? conteneurBrut = _listBox?.ItemContainerGenerator.ContainerFromIndex(indexVue) as UIElement;
            // Cache de verdicts avant réalisation : chemin UIA seulement
            // (cacheDAbord, posé par EstSelectionnableUIA). Une marche
            // d'arbre UIA lit IsEnabled sur chaque peer d'item ;
            // réaliser un conteneur par lecture (budget reposé à 1 par
            // EstSelectionnableUIA) créait 5 000 conteneurs pour des
            // lectures. Le cache (validité : références style/sélecteur
            // + item à l'index, jamais la version du cache UIA — VAL-65
            // it.5) rend le même verdict sans réalisation. Item
            // INotifyPropertyChanged exclu : sa propriété peut changer
            // et ré-évaluer un DataTrigger de style — le chemin
            // réalisation/sonde reste autoritaire. En navigation
            // (cacheDAbord faux), ce bloc est sauté : réalisation puis
            // sonde décident avant toute lecture du cache (ordre it.4
            // restauré, régression VAL-65 E du journal 117) — un verdict
            // périmé ne peut plus court-circuiter la sonde, qui
            // ré-évalue le DataTrigger sur un conteneur frais mesuré.
            if (cacheDAbord
                && conteneurBrut == null
                && _itemsCache[index] is not System.ComponentModel.INotifyPropertyChanged
                && LireVerdictCache(index) is bool verdictCache)
                return verdictCache;
            // Fast-path style librairie (UIA-13, L2) : quand le
            // style de conteneur effectif est le style librairie
            // (BuildDropDownItemStyle : setters couleurs/marges
            // et template à triggers couleurs seulement, aucun
            // setter IsEnabled, aucun DataTrigger — vérifié
            // dans les sources) et qu'aucun sélecteur n'est posé,
            // le verdict de la sonde est prouvé « vrai » sans
            // génération : un conteneur généré sous ce style
            // lit IsEnabled vrai (défaut, aucune influence du
            // style ; un style implicite d'application ne
            // s'applique pas, le style explicite le remplace).
            // Item INotifyPropertyChanged inclus : sans
            // DataTrigger, ses propriétés ne peuvent pas changer
            // le verdict. Item UIElement et item null exclus
            // (même exclusion que la sonde : l'UIElement
            // désactivé est déjà rendu faux plus haut, le null
            // garde le chemin réalisation/sonde/repli). Style
            // ou sélecteur consommateur : fast-path éteint, la
            // sonde reste autoritaire (VAL-65 intact). Le
            // verdict enregistré est celui que la sonde aurait
            // rendu ; le cache le sert ensuite sans tentative.
            if (cacheDAbord
                && conteneurBrut == null
                && _itemsCache[index] != null
                && _itemsCache[index] is not UIElement
                && _styleItemLibrairie != null
                && _listBox != null
                && ReferenceEquals(_listBox.ItemContainerStyle, _styleItemLibrairie)
                && _listBox.ItemContainerStyleSelector == null)
            {
                DiagFastPathStyleLibrairie++;
                EnregistrerVerdictConteneur(index, true);
                return true;
            }
            UIElement? conteneur = conteneurBrut ?? RealiserConteneur(indexVue);
            if (conteneur != null)
            {
                EnregistrerVerdictConteneur(index, conteneur.IsEnabled);
                return conteneur.IsEnabled;
            }
            // VAL-65 it.4 : liste fermée, le panneau virtualisant
            // dé-réalise les conteneurs et GenerateNext rend null
            // (générateur sans panneau) — le repli « null = vrai »
            // choisissait l'index désactivé par le DataTrigger
            // d'ItemContainerStyle, pourtant lu IsEnabled=False réalisé
            // après fermeture. Parité native : le ComboBox WPF garde ses
            // conteneurs (panneau non virtualisant) et SelectItemHelper
            // lit leur IsEnabled ; sans conteneur il rend vrai (bug
            // natif connu, conteneurs jamais générés). Ici le verdict
            // sans conteneur vient de la sonde de style (génération
            // réelle sur hôte détaché, PrepareItemContainer : style +
            // DataContext + DataTriggers évalués), puis du cache
            // d'occurrence pris à la fermeture ; repli vrai seulement si
            // les deux échouent.
            bool? sonde = SondeStyleConteneur(_itemsCache[index]);
            if (sonde.HasValue)
            {
                EnregistrerVerdictConteneur(index, sonde.Value);
                return sonde.Value;
            }
            bool? cache = LireVerdictCache(index);
            if (cache.HasValue)
            {
                return cache.Value;
            }
            return true;
        }
        catch { return true; }
    }

    // Cache de verdicts IsEnabled par occurrence (VAL-65
    // it.4) : verdicts lus sur conteneurs réalisés (lecture
    // live, instantané à la fermeture, sonde), par index
    // cache. Validité par référence d'item à l'index +
    // références de style/sélecteur de la liste : un
    // remplacement de source, un décalage ou un changement
    // d'ItemContainerStyle invalide l'entrée sans balayage.
    // Les doublons égaux gardent des entrées distinctes
    // (index cache), la sélection d'occurrence survit.
    private bool?[]? _verdictsConteneur;
    private object?[]? _itemsVerdicts;
    private Style? _styleVerdicts;
    private StyleSelector? _selecteurVerdicts;
    // Validité par références seulement : un verdict est
    // fonction de (item à l'index, ItemContainerStyle,
    // ItemContainerStyleSelector) — LireVerdictCache vérifie ces
    // trois références, Enregistrer efface le tableau quand le
    // style/sélecteur a changé (anti-blanchiment).
    // _versionCacheUIA ne fait PAS partie de la validité : il
    // suit les enfants/cartes UIA et bumpe à chaque Refresh, y
    // compris la re-synchronisation d'une source non-INCC à
    // chaque pose de sélection (ResynchroniserSiDetache ->
    // RafraichirVueDediee) — la porte version de l'UIA-13 durci
    // (9021ced) rendait l'instantané de fermeture illisible dès
    // la pose SelectedIndex=5 du scénario E, et le premier
    // enregistrement post-bump effaçait le tableau : sonde et
    // réalisation rendant null liste fermée, le repli vrai
    // choisissait la ligne désactivée. Un bump sans changement
    // d'item/style/sélecteur ne change aucun verdict ; un item
    // remplacé ou décalé échoue la référence à son index.

    private void EnregistrerVerdictConteneur(int indexCache, bool verdict)
    {
        try
        {
            if (indexCache < 0 || indexCache >= _itemsCache.Count) return;
            // ItemContainerStyle/sélecteur remplacé depuis le dernier
            // enregistrement : effacer le tableau avant d'enregistrer
            // (régression VAL-65 E, journal 117) — la pose directe du
            // style sur la liste interne ne bumpe aucune version, et le
            // re-tampon de _styleVerdicts en fin de méthode blanchissait
            // des verdicts enregistrés avant l'évaluation du DataTrigger
            // du nouveau style. Le premier enregistrement sous le
            // nouveau style repart d'un tableau vide ; l'instantané
            // ré-enregistre ensuite les conteneurs réalisés, frais.
            // Aucun effacement sur bump de _versionCacheUIA (VAL-65
            // it.5) : un bump (Refresh, re-synchronisation de source
            // non-INCC à chaque pose) ne change ni les items ni le
            // style/sélecteur, et l'effacement sur bump détruisait
            // l'instantané de fermeture avant la navigation liste fermée
            // ; un item remplacé/décalé est invalidé par sa référence à
            // l'index dans LireVerdictCache.
            if (!ReferenceEquals(_styleVerdicts, _listBox?.ItemContainerStyle)
                || !ReferenceEquals(_selecteurVerdicts, _listBox?.ItemContainerStyleSelector))
            {
                _verdictsConteneur = null;
                _itemsVerdicts = null;
            }
            if (_verdictsConteneur == null || _itemsVerdicts == null
                || _verdictsConteneur.Length != _itemsCache.Count)
            {
                var verdicts = new bool?[_itemsCache.Count];
                var items = new object?[_itemsCache.Count];
                if (_verdictsConteneur != null && _itemsVerdicts != null)
                    for (int i = 0; i < verdicts.Length && i < _verdictsConteneur.Length; i++)
                        if (ReferenceEquals(_itemsVerdicts[i], _itemsCache[i]))
                        {
                            verdicts[i] = _verdictsConteneur[i];
                            items[i] = _itemsVerdicts[i];
                        }
                _verdictsConteneur = verdicts;
                _itemsVerdicts = items;
            }
            _verdictsConteneur[indexCache] = verdict;
            _itemsVerdicts[indexCache] = _itemsCache[indexCache];
            _styleVerdicts = _listBox?.ItemContainerStyle;
            _selecteurVerdicts = _listBox?.ItemContainerStyleSelector;
        }
        catch { /* Un cache ne doit jamais lever. */ }
    }

    private bool? LireVerdictCache(int indexCache)
    {
        try
        {
            if (_verdictsConteneur == null || _itemsVerdicts == null) return null;
            if (indexCache < 0 || indexCache >= _verdictsConteneur.Length
                || indexCache >= _itemsCache.Count) return null;
            if (!ReferenceEquals(_styleVerdicts, _listBox?.ItemContainerStyle)) return null;
            if (!ReferenceEquals(_selecteurVerdicts, _listBox?.ItemContainerStyleSelector)) return null;
            if (!ReferenceEquals(_itemsVerdicts[indexCache], _itemsCache[indexCache])) return null;
            return _verdictsConteneur[indexCache];
        }
        catch { return null; }
    }

    // Instantané des conteneurs réalisés (VAL-65 it.4) :
    // appelé à la fermeture, avant le retrait du filtre et
    // le démontage qui dé-réalisent le panneau virtualisant.
    // Ne pose que des verdicts de conteneurs présents ;
    // un conteneur absent n'efface rien.
    private void SnapshotConteneursRealises()
    {
        try
        {
            if (_listBox == null) return;
            int[] carte = CarteCacheParVue();
            int compte = _listBox.Items.Count;
            for (int v = 0; v < compte; v++)
            {
                int indexCache = v < carte.Length ? carte[v] : -1;
                if (indexCache < 0) continue;
                UIElement? conteneur;
                try { conteneur = _listBox.ItemContainerGenerator.ContainerFromIndex(v) as UIElement; }
                catch { continue; }
                if (conteneur != null)
                    EnregistrerVerdictConteneur(indexCache, conteneur.IsEnabled);
            }
        }
        catch { /* Un instantané ne doit jamais lever. */ }
    }

    // Sonde de style de conteneur (VAL-65 it.4) : génère
    // le conteneur de l'item sur un hôte ListBox détaché
    // portant le style et le sélecteur effectifs de la
    // liste interne — PrepareItemContainer applique style
    // et DataContext, les DataTriggers évaluent IsEnabled
    // comme sur le conteneur réel (parité SelectItemHelper,
    // qui lit le conteneur généré). Bornée par le budget
    // de réalisation du geste ; tout échec (item hostile,
    // sélecteur qui lève, budget épuisé) rend null et le
    // verdict retombe sur le cache puis sur vrai, sans
    // levée vers le Dispatcher. Jamais d'item UIElement :
    // l'hôte l'adopterait comme son propre conteneur et le
    // volerait à la liste — son IsEnabled est déjà lu
    // directement, le cache couvre le style sur soi-même.
    private Controls.ListBox? _hoteSonde;
    private bool _sondeEnCours;

    // Style de conteneur librairie posé par OnApplyTemplate
    // (référence exacte de l'instance BuildDropDownItemStyle
    // posée sur la liste interne) : le fast-path verdict
    // IsEnabled (L2) ne s'applique que si le style effectif
    // est cette instance et qu'aucun sélecteur n'est posé.
    private Style? _styleItemLibrairie;

    // Compteurs diagnostic UIA-13 (journal-seul, lus par
    // réflexion par le StressTest ; incréments sans effet
    // observable) : appels EstSelectionnableUIA, tentatives
    // StartAt/GenerateNext, réalisations nouvelles, sondes
    // de style exécutées, verdicts fast-path style
    // librairie. Bornent la part IsEnabled des marches UIA
    // (pompe1, traversées client) au journal.
    internal static long DiagAppelsEstSelectionnableUIA;

    // Compteurs diag journal-seul (piège L4B-04 passes,
    // 2026-12-10) : reconstructions/extensions des cartes
    // UIA, élagages complets/sautés, marches GetChildrenCore.
    // Lus par réflexion par le piège harnais ; aucun effet
    // de bord sur les chemins jugés.
    internal static long DiagReconstructionsOccurrencesUIA;
    internal static long DiagExtensionsOccurrencesUIA;
    internal static long DiagReconstructionsIndicesUIA;
    internal static long DiagExtensionsIndicesUIA;
    internal static long DiagElagagesCompletsUIA;
    internal static long DiagElagagesSautesUIA;
    internal static long DiagMarchesGetChildrenUIA;
    internal static long DiagEnfantsMaterialisesUIA;
    internal static long DiagTentativesRealisation;
    internal static long DiagRealisationsNouvelles;
    internal static long DiagSondesStyle;
    internal static long DiagFastPathStyleLibrairie;

    // Compteurs diag journal-seul (piège L4B-04 v2 segmenté,
    // 2026-12-10) : décomposition du temps de pose
    // SelectedIndex par segment (ticks Stopwatch accumulés,
    // lus par réflexion par le piège harnais ; aucun effet
    // observable hors le temps de lecture d'horloge).
    // Segments : requête (RequestIndex total), poses DP de
    // SyncSelection, affichage (RefreshDisplayText hors
    // surlignage, texte DP inclus), surlignage
    // (SyncListBoxHighlight total), pose native liste
    // interne (_listBox.SelectedIndex), événement
    // SelectionChanged, levée UIA sélection, nom bouton
    // champ, carte vue filtre (reconstructions + ticks).
    // Le résidu (pose harnais - requête) borne le moteur
    // DP natif et le harnais.
    internal static long DiagTicksRequeteIndex;
    internal static long DiagTicksPoseDp;
    internal static long DiagTicksPoseAffichage;
    internal static long DiagTicksPoseSurlignage;
    internal static long DiagTicksPoseListeNative;
    internal static long DiagTicksPoseEvenement;
    internal static long DiagTicksPoseUiaSelection;
    internal static long DiagTicksPoseNomBouton;
    internal static long DiagTicksCarteVue;
    internal static long DiagCarteVueReconstructions;
    internal static long DiagExtensionsCarteVue;
    internal static long DiagSurlignageAppels;
    internal static long DiagSurlignageRetoursFerme;
    internal static long DiagSurlignagePosesListe;
    internal static long DiagPosesSyncSelection;

    private bool? SondeStyleConteneur(object? item)
    {
        if (item == null || item is UIElement) return null;
        if (_sondeEnCours || _listBox == null) return null;
        if (_budgetRealisation <= 0) return null;
        _budgetRealisation--;
        DiagSondesStyle++;
        _sondeEnCours = true;
        try
        {
            _hoteSonde ??= new Controls.ListBox();
            _hoteSonde.ItemContainerStyle = _listBox.ItemContainerStyle;
            _hoteSonde.ItemContainerStyleSelector = _listBox.ItemContainerStyleSelector;
            _hoteSonde.ItemsSource = new object?[] { item };
            _hoteSonde.Measure(new Size(100, 100));
            UIElement? conteneur = _hoteSonde.ItemContainerGenerator.ContainerFromIndex(0) as UIElement;
            return conteneur?.IsEnabled;
        }
        catch { return null; }
        finally
        {
            _sondeEnCours = false;
            try { if (_hoteSonde != null) _hoteSonde.ItemsSource = null; }
            catch { /* relâche au mieux */ }
        }
    }

    // Réalise le conteneur d'un index par le générateur de la
    // liste interne : StartAt + GenerateNext + PrepareItemContainer
    // (style et DataContext appliqués, les DataTriggers
    // d'ItemContainerStyle évaluent IsEnabled). Le conteneur
    // généré reste connu du générateur : le panneau le
    // retrouvera à sa prochaine génération. Budget épuisé ou
    // échec : null (sélectionnable par repli).
    private UIElement? RealiserConteneur(int index)
    {
        if (_listBox == null || _budgetRealisation <= 0) return null;
        try
        {
            // StartAt/GenerateNext/PrepareItemContainer sont
            // des implémentations explicites de
            // IItemContainerGenerator (même cast que
            // SelectItemHelper natif).
            IItemContainerGenerator generateur = _listBox.ItemContainerGenerator;
            using (generateur.StartAt(new GeneratorPosition(index, 0),
                GeneratorDirection.Forward, allowStartAtRealizedItem: true))
            {
                DiagTentativesRealisation++;
                DependencyObject? conteneur = generateur.GenerateNext(out bool nouvellementRealise);
                // Budget de réalisation (UIA-13, L2) : décrémenté
                // seulement quand un conteneur a été nouvellement
                // réalisé. Avant, la tentative vouée à null liste
                // fermée (générateur sans panneau) consommait le
                // budget reposé à 1 par EstSelectionnableUIA, la
                // sonde de style rendait null budget épuisé et
                // aucun verdict n'était jamais enregistré : chaque
                // lecture IsEnabled d'une marche UIA repayait une
                // tentative StartAt/GenerateNext (159-215 ms par
                // balayage de 5 000, journaux 146-193). Le budget
                // borne toujours les réalisations réelles par
                // geste ; un conteneur existant rendu sans
                // réalisation ne coûte aucun budget.
                if (conteneur != null && nouvellementRealise)
                {
                    _budgetRealisation--;
                    DiagRealisationsNouvelles++;
                    generateur.PrepareItemContainer(conteneur);
                }
                return conteneur as UIElement;
            }
        }
        catch { return null; }
    }

    // Premier index sélectionnable depuis un départ dans un sens
    // (+1 / -1), borné sans rebouclage ; -1 si aucun. Sert le
    // clavier (flèches, Début, Fin) avec le même saut des
    // désactivés que la molette (parité SelectItemHelper).
    private int PremierSelectionnable(int depart, int sens)
    {
        for (int i = depart; i >= 0 && i < _itemsCache.Count; i += sens)
            if (EstSelectionnable(i)) return i;
        return -1;
    }

    // Index cible d'un cran de molette fermé + focusé (parité
    // SelectNext/SelectPrev du ComboBox WPF) : Delta < 0 =
    // suivant (sans sélection : le premier), Delta > 0 =
    // précédent (sans sélection : rien), borné sans rebouclage.
    // Retourne -1 = aucun changement (borne atteinte, source
    // vide, Delta = 0). Fonction pure, extraite en console.
    // Les items sont-ils exposés aux clients UIA dans l'état
    // courant (ExposeItemsToAutomationWhenClosed) ? Liste
    // ouverte : toujours (navigation lecteur d'écran dans la
    // liste déroulée, quel que soit le réglage). Liste fermée :
    // selon la propriété (vrai par défaut = exposition actuelle
    // VAL-65 B ; faux = opt-in grosses listes, aucun peer
    // d'item fermé). Fonction pure, extraite en console.
    internal static bool ItemsExposesUIA(bool exposeWhenClosed, bool isDropDownOpen)
        => isDropDownOpen || exposeWhenClosed;

    internal static int IndexCibleMolette(int indexActuel, int nombre, int delta)
    {
        if (nombre <= 0 || delta == 0) return -1;
        if (delta < 0) return indexActuel < nombre - 1 ? indexActuel + 1 : -1;
        return indexActuel > 0 ? indexActuel - 1 : -1;
    }

    // Index cible d'un cran de molette en sautant les éléments
    // non sélectionnables (parité SelectItemHelper du ComboBox
    // WPF, sources dotnet/wpf : marche depuis l'index voisin
    // dans le sens du cran jusqu'au premier sélectionnable,
    // bornée sans rebouclage). Fonction pure, extraite en
    // console. Retourne -1 = aucun changement (borne atteinte,
    // aucun sélectionnable dans le sens, source vide, Delta 0).
    internal static int IndexCibleMoletteSelectable(
        int indexActuel, int nombre, int delta, Func<int, bool> selectable)
    {
        if (nombre <= 0 || delta == 0 || selectable == null) return -1;
        if (delta < 0)
        {
            for (int i = indexActuel + 1; i < nombre; i++)
                if (selectable(i)) return i;
            return -1;
        }
        for (int i = indexActuel - 1; i >= 0; i--)
            if (selectable(i)) return i;
        return -1;
    }

    #endregion

    #region Template et événements

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ComboBoxCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour
    // les clients d'accessibilité, seulement si un client
    // écoute. FromElement : ne pas créer le peer pour un
    // contrôle qu'aucun client n'a encore visité (parité
    // RangeBaseAutomationPeer).
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        UiaHelper.LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(this), 
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA) : lève le changement d'état
    // ouvert/fermé pour les clients d'accessibilité.
    private void LeverChangementExpansionUIA(bool etaitOuvert, bool estOuvert)
    {
        UiaHelper.LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(this), 
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            etaitOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            estOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    // Accessibilité (UIA, audit 2026-12-05) : les enfants du
    // peer changent quand la liste s'ouvre/ferme, quand
    // IsEditable bascule et quand le template est (ré)appliqué
    // — invalider le peer pour que les clients relisent
    // l'arbre (précédent ProgressBar.OnIsIndeterminateChanged).
    private void InvaliderPeerUIA()
    {
        // Coalescence des marches client (push 259,
        // SEC-39/VAL-08 : marche UIA ~0,11 ms/item sur
        // peers exposés, marches doublées prouvées) :
        // InvalidatePeer poste une marche UpdateSubtree
        // complète ; sans auditeur StructureChanged,
        // personne ne la lira — on marque seulement les
        // enfants invalides (ChildrenValid=false), la
        // prochaine lecture client reconstruit. Avec
        // auditeur, chemin d'origine InvalidatePeer()
        // (levier A grand volume du lot 261 retiré au
        // lot 262, réfuté par la mesure : SEC-39
        // 43 291 -> 89 689 ms — voir le peer).
        AutomationPeer? peer = FrameworkElementAutomationPeer.FromElement(this);
        if (peer == null) return;
        if (peer is ComboBoxCustomAutomationPeer peerCombo)
            peerCombo.InvaliderPeerSelonAuditeurUIA(
                AutomationPeer.ListenerExists(AutomationEvents.StructureChanged));
        else
            peer.InvalidatePeer();
    }

    // Exposition des items basculée sans changement visuel
    // (ExposeItemsToAutomationWhenClosed posé liste fermée,
    // ouverture/fermeture et IsEditable quand l'opt-in est
    // actif) : l'ensemble d'enfants du peer change, mais
    // InvalidatePeer seul ne rafraîchit pas les enfants valides
    // d'un peer de type ComboBox (UpdateSubtree, sources WPF —
    // voir ReinitialiserEnfantsSiMaterialises) et aucun
    // changement visuel ne déclenche l'invalidation d'ancêtres
    // native. Marquer les enfants invalides d'abord (la
    // prochaine lecture reconstruit le bon ensemble), puis
    // InvalidatePeer si un client écoute la structure (la
    // marche relit alors un ensemble petit quand l'opt-in
    // vient d'être activé ; le retour au défaut ré-expose et
    // se paie une fois, comme documenté sur la propriété).
    // Sans auditeur : marquage paresseux seul, comme
    // InvaliderPeerUIA (push 259), aucune marche postée.
    private void InvaliderEnfantsExpositionUIA()
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is ComboBoxCustomAutomationPeer peerCombo)
            peerCombo.InvaliderEnfantsExpositionUIA(
                AutomationPeer.ListenerExists(AutomationEvents.StructureChanged));
    }

    // Enfants UIA périmés (UIA-13, run 97c6278) : tout
    // changement de la vue visible (collection, source,
    // filtre) doit réinitialiser le cache d'enfants du
    // peer si un client l'a déjà matérialisé — liste
    // fermée, aucun invalidation d'ancêtres native ne le
    // fait. Appelé aux mêmes points que _versionCacheUIA++.
    private void InvaliderEnfantsUIA()
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is ComboBoxCustomAutomationPeer peer)
        {
            peer.ReinitialiserEnfantsSiMaterialises();
            // Élagage proactif des peers d'items retirés
            // (réserve ComboBox 2026-12-09) : borné au
            // premier tick Background après le
            // changement, sans attendre une demande UIA.
            peer.PlanifierElagagePeersItems();
        }
    }

    // Accessibilité (UIA) : partie exposée comme enfant
    // du peer (champ d'édition en mode éditable) — voir
    // GetChildrenCore du peer. La liste interne n'est plus
    // un enfant UIA (VAL-65, option B) : ses items sont
    // exposés par les peers virtuels directs du ComboBox,
    // liste fermée comme ouverte.
    internal UIElement? PartieEditionUIA => _editBox;
    // Bouton du champ : le peer y rattache son EventsSource — en
    // mode non éditable, c'est l'arrêt Tab et ses événements de
    // focus doivent porter le peer du ComboBox (nom + Value),
    // pas un bouton anonyme.
    internal UIElement? PartieBoutonChampUIA => _fieldButton;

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
        // ItemsSource brut : un énumérateur hostile levait dans
        // l'appel UIA SetValue, alors que tout le reste du contrôle
        // passe par la matérialisation gardée (MaterializeItems
        // absorbe l'échec en source vide). Même sémantique : premier
        // item dont le texte affiché égale la valeur demandée.
        foreach (object? item in _itemsCache)
        {
            // Insensible à la casse selon la culture : le filtre de
            // frappe compare sans casse ; l'égalité ordinale refusait en
            // UIA un texte que le champ accepte (« pomme » pour « Pomme
            // », « I » pour « ı » en tr-TR).
            if (item != null && BornesSecurite.EgauxCulture(
                    GetDisplayText(item), texte, CultureInfo.CurrentCulture))
            {
                // SetCurrentValue : les wrappers CLR posent en SetValue, ce
                // qui DÉTRUISAIT un Binding TwoWay sur SelectedItem / Text
                // dès qu'un client UIA réglait la valeur — tout le reste du
                // contrôle pose en SetCurrentValue (RA2.5).
                try { PoserValeurComboGardee(SelectedItemProperty, item); }
                catch { return false; }
                return true;
            }
        }
        if (IsEditable)
        {
            SetCurrentValue(TextProperty, texte);
            return true;
        }
        return false;
    }

    // --- Accessibilité (UIA) : items du motif Selection
    // . Les items sont des
    // données : leurs peers sont virtuels (un par index du
    // cache matérialisé gardé), comme les ItemAutomationPeer
    // du Selector de base. Toutes les lectures passent par
    // _itemsCache (jamais ItemsSource brut) et la résolution
    // gardée ResoudreTexteAffiche : un item hostile
    // (getter/ToString/GetHashCode qui lève) ne peut pas
    // faire échouer un appel UIA.

    /// <summary>Nombre d'items matérialisés (UIA).</summary>
    internal int NombreItemsUIA => _itemsCache.Count;

    /// <summary>Item du cache à l'index donné, ou null (UIA).</summary>
    internal object? ItemUIA(int index)
        => index >= 0 && index < _itemsCache.Count ? _itemsCache[index] : null;

    /// <summary>
    /// Index de l'occurrence de référence de l'item dans
    /// le cache, résolu par référence (l'index connu est
    /// validé référence + occurrence, sinon balayage par
    /// référence comptant les occurrences) ; -1 si cette
    /// occurrence a disparu (UIA). Correction push 140 :
    /// le balayage rendait la première occurrence, donc
    /// un peer d'occurrence supérieure détenu par un
    /// client rapportait l'index (et la sélection) de la
    /// première après un décalage — et l'index mémoïsé
    /// du peer figeait cette confusion. L'identité d'un
    /// peer est (item, occurrence) : occurrence disparue
    /// = peer périmé, comme un item disparu.
    /// </summary>
    internal int IndexItemUIA(object? item, int occurrence, int indiceConnu)
    {
        if (item == null) return -1;
        if (indiceConnu >= 0 && indiceConnu < _itemsCache.Count
            && ReferenceEquals(_itemsCache[indiceConnu], item)
            && OccurrenceReferenceUIA(indiceConnu) == occurrence)
            return indiceConnu;
        int vue = 0;
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (!ReferenceEquals(_itemsCache[i], item)) continue;
            if (vue == occurrence) return i;
            vue++;
        }
        return -1;
    }

    // Cache des indices visibles : GetChildrenCore liste fermée
    // énumère les peers virtuels (choix accessibilité équipe D)
    // — PassesFilter par item à chaque lecture d'arbre coûtait
    // 50 000 résolutions de texte sur un gros ComboBox fermé. Le
    // cache est invalidé par _versionCacheUIA
    // (RafraichirVueDediee, ApplyFilter, ClearFilter : mutations
    // du cache et du filtre). Coût restant après ce cache
    // (résiduels 2026-12-06) : l'énumération elle-même est en
    // O(n) — inhérente, le SelectorAutomationPeer natif énumère
    // aussi un peer par item — mais deux coûts évitables
    // subsistaient : une copie de la liste d'indices à chaque
    // lecture (50 000 entiers alloués par GetChildrenCore) et
    // PositionInSet/SizeOfSet en O(n) par item lu (copie +
    // IndexOf), soit O(n²) quand un client lit les positions de
    // tous les items. Corrigé : la liste cachée est rendue en
    // lecture seule sans copie (appelants internes audités,
    // aucun ne la mute) et un tableau de positions par index
    // (construit avec les indices) rend PositionInSet/SizeOfSet
    // en O(1).
    private List<int>? _indicesVisiblesCache;
    private int[]? _positionsVisiblesCache;
    private int _versionCacheUIA;
    private int _versionIndicesVisibles = -1;

    // Cartes UIA incrémentales en append (L4B-04,
    // 2026-12-10) : chaque Add bumpait _versionCacheUIA et
    // la pose de sélection reconstruisait occurrences et
    // indices visibles en O(n) — 4 passes linéaires par
    // pose sous auditeurs réels. Quand toutes les
    // mutations depuis la construction sont des ajouts en
    // fin de cache (posé par le handler qui applique la
    // mutation, jamais déduit par comparaison de préfixe),
    // les cartes s'étendent sur la seule tranche ajoutée :
    // les rangs d'occurrence et les positions des items
    // existants ne bougent pas en append. Toute autre
    // mutation, re-matérialisation, changement de filtre
    // ou re-pose de version après Refresh invalide
    // l'extension (reconstruction complète, comme avant).
    // L'extension des indices exige en plus un filtre nul
    // à la construction et à la lecture : avec filtre,
    // un verdict PassesFilter périmé (texte d'item muté
    // par INPC) ne doit pas survivre à une extension —
    // reconstruction complète comme avant.
    private int _compteIndicesVisiblesUIA;
    private bool _indicesSansFiltreUIA;
    private bool _indicesInvalidees = true;
    private int _compteOccurrencesUIA;
    private Dictionary<object, int>? _comptesOccurrencesUIA;
    private int _compteNulsOccurrencesUIA;
    private bool _occurrencesInvalidees = true;

    // Retraits depuis le dernier élagage complet des peers
    // d'items (L4B-04) : l'élagage ne balaye que si un
    // retrait/remplacement/déplacement/re-matérialisation
    // a eu lieu ; en croissance seule, aucun peer ne peut
    // être disparu ni tronqué (les comptes ne font que
    // croître) et seul le nettoyage hors-plage court.
    private bool _retraitsDepuisElagageUIA;

    internal bool RetraitsDepuisElagageUIA => _retraitsDepuisElagageUIA;

    internal void MarquerElagageFaitUIA() => _retraitsDepuisElagageUIA = false;

    // Invalide l'extension append des cartes UIA (toute
    // mutation non-append, filtre, Refresh stabilisé).
    private void InvaliderCartesUIA()
    {
        _indicesInvalidees = true;
        _occurrencesInvalidees = true;
        _carteVueInvalidee = true;
    }

    private void AssurerIndicesVisiblesUIA()
    {
        if (_indicesVisiblesCache != null && _versionIndicesVisibles == _versionCacheUIA) return;
        // Extension append (L4B-04) : filtre nul des deux
        // côtés => tout est visible, les positions
        // existantes sont inchangées, seule la tranche
        // ajoutée s'écrit. La liste est remplacée, pas
        // mutée : un foreach client (FindItemByProperty)
        // peut tenir l'ancienne référence pendant du code
        // consommateur réentrant — l'ancien code
        // remplaçait aussi l'objet à chaque reconstruction,
        // jamais de throw d'énumération.
        if (!_indicesInvalidees && _indicesVisiblesCache != null && _positionsVisiblesCache != null
            && _indicesSansFiltreUIA && _vueDediee.Filter == null
            && _positionsVisiblesCache.Length == _compteIndicesVisiblesUIA
            && _compteIndicesVisiblesUIA <= _itemsCache.Count)
        {
            int ancienCompte = _compteIndicesVisiblesUIA;
            var indicesEtendus = new List<int>(_indicesVisiblesCache);
            Array.Resize(ref _positionsVisiblesCache, _itemsCache.Count);
            for (int i = ancienCompte; i < _itemsCache.Count; i++)
            {
                _positionsVisiblesCache[i] = indicesEtendus.Count + 1;
                indicesEtendus.Add(i);
            }
            _indicesVisiblesCache = indicesEtendus;
            _compteIndicesVisiblesUIA = _itemsCache.Count;
            _versionIndicesVisibles = _versionCacheUIA;
            DiagExtensionsIndicesUIA++;
            return;
        }
        DiagReconstructionsIndicesUIA++;
        var indices = new List<int>();
        var positions = new int[_itemsCache.Count];
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            positions[i] = -1;
            try
            {
                if (_vueDediee.PassesFilter(_itemsCache[i]))
                {
                    positions[i] = indices.Count + 1;
                    indices.Add(i);
                }
            }
            catch
            {
                // Filtre sur item hostile : l'item est écarté
                // de l'arbre UIA plutôt que de faire échouer
                // GetChildrenCore.
            }
        }
        _indicesVisiblesCache = indices;
        _positionsVisiblesCache = positions;
        _versionIndicesVisibles = _versionCacheUIA;
        _compteIndicesVisiblesUIA = _itemsCache.Count;
        _indicesSansFiltreUIA = _vueDediee.Filter == null;
        _indicesInvalidees = false;
    }

    /// <summary>Indices des items visibles (filtre de la vue dédiée appliqué) (UIA). Liste cachée en lecture seule : ne pas muter.</summary>
    internal IReadOnlyList<int> IndicesVisiblesUIA()
    {
        AssurerIndicesVisiblesUIA();
        return _indicesVisiblesCache!;
    }

    /// <summary>Position (1-based) de l'item dans l'ensemble visible, -1 si filtré ou disparu (UIA, O(1)).</summary>
    internal int PositionVisibleUIA(int index)
    {
        AssurerIndicesVisiblesUIA();
        return _positionsVisiblesCache != null && index >= 0 && index < _positionsVisiblesCache.Length
            ? _positionsVisiblesCache[index]
            : -1;
    }

    /// <summary>Nombre d'items visibles (UIA, O(1)).</summary>
    internal int NombreVisiblesUIA()
    {
        AssurerIndicesVisiblesUIA();
        return _indicesVisiblesCache!.Count;
    }

    /// <summary>Première occurrence égale de l'item à l'index donné (UIA, parité IndexOf).</summary>
    internal int IndexEgaliteUIA(int index)
    {
        object? item = ItemUIA(index);
        if (item == null) return index;
        for (int i = 0; i < _itemsCache.Count; i++)
            if (BornesSecurite.EgalSur(_itemsCache[i], item)) return i;
        return index;
    }

    // (Optimisation 151 : la carte des premières
    // occurrences de tout le cache est retirée —
    // FindItemByProperty contrôle la première
    // occurrence au match par IndexEgaliteUIA, comme
    // la base paie IndexOf sur match seulement ; le
    // pré-calcul payait un balayage d'égalité par
    // représentant sur chaque recherche sans résultat.)

    // Occurrence de référence par index (UIA-13,
    // préparation 2026-12-09) : rang (0-based) de la
    // référence de l'item parmi les références égales
    // du cache — l'identité d'un peer d'item est
    // (item, occurrence), comme le stockage natif par
    // item, pas le slot d'index. Carte cachée par
    // version du cache UIA, lectures O(1). Les items
    // nuls comptent dans leur propre file.
    private int[]? _occurrencesReferenceCache;
    private int _versionOccurrencesReference = -1;

    /// <summary>Version du cache UIA (invalidation des cartes par version).</summary>
    internal int VersionCacheUIA => _versionCacheUIA;

    internal int OccurrenceReferenceUIA(int index)
    {
        if (_occurrencesReferenceCache == null
            || _versionOccurrencesReference != _versionCacheUIA
            || _occurrencesReferenceCache.Length != _itemsCache.Count)
        {
            // Extension append (L4B-04) : les rangs des
            // items existants ne bougent pas en append ; la
            // tranche ajoutée continue les comptes par
            // référence persistés à la construction.
            if (!_occurrencesInvalidees && _occurrencesReferenceCache != null
                && _comptesOccurrencesUIA != null
                && _occurrencesReferenceCache.Length == _compteOccurrencesUIA
                && _compteOccurrencesUIA <= _itemsCache.Count)
            {
                var occurrencesEtendues = _occurrencesReferenceCache;
                Array.Resize(ref occurrencesEtendues, _itemsCache.Count);
                for (int i = _compteOccurrencesUIA; i < _itemsCache.Count; i++)
                {
                    object? item = _itemsCache[i];
                    if (item == null) { occurrencesEtendues[i] = _compteNulsOccurrencesUIA++; continue; }
                    _comptesOccurrencesUIA.TryGetValue(item, out int compte);
                    occurrencesEtendues[i] = compte;
                    _comptesOccurrencesUIA[item] = compte + 1;
                }
                _occurrencesReferenceCache = occurrencesEtendues;
                _compteOccurrencesUIA = _itemsCache.Count;
                _versionOccurrencesReference = _versionCacheUIA;
                DiagExtensionsOccurrencesUIA++;
            }
            else
            {
                DiagReconstructionsOccurrencesUIA++;
                var occurrences = new int[_itemsCache.Count];
                var comptes = new System.Collections.Generic.Dictionary<object, int>(
                    Compat.ComparateurReference);
                int compteNuls = 0;
                for (int i = 0; i < _itemsCache.Count; i++)
                {
                    object? item = _itemsCache[i];
                    if (item == null) { occurrences[i] = compteNuls++; continue; }
                    comptes.TryGetValue(item, out int compte);
                    occurrences[i] = compte;
                    comptes[item] = compte + 1;
                }
                _occurrencesReferenceCache = occurrences;
                _comptesOccurrencesUIA = comptes;
                _compteNulsOccurrencesUIA = compteNuls;
                _compteOccurrencesUIA = _itemsCache.Count;
                _versionOccurrencesReference = _versionCacheUIA;
                _occurrencesInvalidees = false;
            }
        }
        return index >= 0 && index < _occurrencesReferenceCache.Length
            ? _occurrencesReferenceCache[index]
            : 0;
    }

    /// <summary>Texte affiché gardé de l'item à l'index donné (UIA).</summary>
    internal string TexteItemUIA(int index)
    {
        object? item = ItemUIA(index);
        if (item == null) return string.Empty;
        try { return GetDisplayText(item); }
        catch { return string.Empty; }
    }

    // Item sélectionnable pour UIA (VAL-65) : même verdict
    // que la molette et le clavier (conteneur désactivé =
    // non sélectionnable), budget de réalisation d'un
    // conteneur par appel UIA. Un peer ne lève jamais :
    // EstSelectionnable absorbe déjà tout échec en
    // « sélectionnable » (repli d'entrée).
    internal bool EstSelectionnableUIA(int index)
    {
        DiagAppelsEstSelectionnableUIA++;
        if (index < 0) return false;
        if (_budgetRealisation <= 0) _budgetRealisation = 1;
        // Lecture UIA : cache de verdicts avant réalisation
        // (UIA-13) — une marche d'arbre ne doit pas réaliser
        // un conteneur par peer. La navigation garde l'ordre
        // autoritaire it.4 (sonde avant cache, VAL-65 E).
        return EstSelectionnable(index, cacheDAbord: true);
    }

    // Touche mnemonic de l'item (UIA GetAccessKey, AK-01) :
    // parsée du texte affiché gardé, jamais d'exécution de
    // code consommateur au-delà de la résolution gardée.
    internal string CleAccesItemUIA(int index)
        => CleMnemoniqueDepuisTexte(TexteItemUIA(index)) ?? string.Empty;

    // Nom UIA de l'item (AK-01) : texte affiché sans
    // marqueur d'accès — la touche mnemonic est exposée
    // séparément par GetAccessKey, comme le peer natif.
    internal string NomItemUIA(int index)
        => TexteSansMarqueurAcces(TexteItemUIA(index));

    /// <summary>
    /// Sélectionne l'item à l'index donné par la
    /// synchronisation centrale (UIA Select/Invoke) ;
    /// <paramref name="fermer"/> ferme la liste et rend le
    /// focus au champ, comme le clic souris (Invoke).
    /// </summary>
    internal void SelectionnerIndexUIA(int index, bool fermer)
    {
        RequestIndex(index);
        if (fermer)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            if (IsEditable) _editBox?.Focus();
            else Focus();
        }
        else if (IsDropDownOpen)
        {
            SyncListBoxHighlight(defiler: true);
        }
    }

    /// <summary>
    /// Fait défiler la liste jusqu'à l'item (UIA
    /// ScrollIntoView) : ouvre la liste si besoin, puis
    /// défile après le layout (même patron différé Loaded
    /// que ComboBoxAutomationPeer.ScrollItemIntoView des
    /// sources WPF).
    /// </summary>
    internal void DefilerVersIndexUIA(int index)
    {
        if (ItemUIA(index) == null) return;
        if (!IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, true);
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
        {
            // Défilement par index : ScrollIntoView(item) passe par
            // ContainerFromItem (Equals des items) — un Equals hostile
            // levait une exception Dispatcher non gérée dans cette
            // action différée. ConteneurItemUIA résout par
            // référence/occurrence, sans comparaison.
            try { (ConteneurItemUIA(index) as FrameworkElement)?.BringIntoView(); }
            catch
            {
                // Défilement au mieux : la liste est ouverte,
                // l'item reste atteignable au clavier.
            }
        }));
    }

    /// <summary>Conteneur réalisé de l'item, ou null (UIA : rectangle/point cliquable).</summary>
    internal UIElement? ConteneurItemUIA(int index)
    {
        if (_listBox == null) return null;
        // Générateur jamais démarré (optimisation SEC-39,
        // 2026-12-14) : aucun conteneur n'a pu être
        // réalisé (liste jamais ouverte, panneau absent),
        // la résolution par cartes + ContainerFromIndex
        // rendrait null à coup sûr — une marche client
        // UIA la paie par item (100 000 fois sur la
        // source énorme). Dès que la génération a
        // démarré, le chemin complet inchangé décide.
        if (_listBox.ItemContainerGenerator.Status
            == System.Windows.Controls.Primitives.GeneratorStatus.NotStarted)
            return null;
        object? item = ItemUIA(index);
        if (item == null) return null;
        // Résolution O(1) par les cartes par version
        // (UIA-13, préparation 2026-12-09) : même
        // sémantique référence + occurrence que le
        // balayage ci-dessous (cartes construites par
        // files d'occurrence, IndexVueFiltre) et même
        // chemin que EnfantsConteneurUIA. Le balayage
        // O(n) par appel rendait quadratique toute
        // lecture de rectangle sur un gros ComboBox
        // (5 000 lectures × ~5 000 comparaisons).
        // Référence vérifiée : un écart (état
        // transitoire de la vue) retombe sur le
        // balayage autoritaire, verdict identique.
        int indexVue = IndexVueParCache(index);
        if (indexVue >= 0 && indexVue < _listBox.Items.Count
            && ReferenceEquals(_listBox.Items[indexVue], item))
            return _listBox.ItemContainerGenerator.ContainerFromIndex(indexVue) as UIElement;
        // Position dans la vue : comptage par référence
        // (les doublons égaux gardent leur occurrence).
        int occurrenceCible = 0;
        for (int i = 0; i <= index; i++)
            if (ReferenceEquals(_itemsCache[i], item)) occurrenceCible++;
        int occurrence = 0;
        for (int v = 0; v < _listBox.Items.Count; v++)
        {
            if (!ReferenceEquals(_listBox.Items[v], item)) continue;
            occurrence++;
            if (occurrence == occurrenceCible)
                return _listBox.ItemContainerGenerator.ContainerFromIndex(v) as UIElement;
        }
        return null;
    }

    /// <summary>Peer de la liste interne (UIA : motif Scroll délégué).</summary>
    internal AutomationPeer? PeerListeUIA()
        => _listBox == null ? null : UIElementAutomationPeer.CreatePeerForElement(_listBox);

    // Peer du ScrollViewer de la liste (VAL-65, option B) :
    // le motif Scroll du ComboBox délègue au ScrollViewer
    // interne dans les deux états, EventsSource rattaché au
    // peer du ComboBox (précédent ItemsControlAutomationPeer :
    // scrollPeer.EventsSource = this) — la liste interne
    // n'étant plus un enfant UIA, ses événements de
    // défilement doivent partir du peer visible.
    internal AutomationPeer? PeerDefilementUIA()
    {
        if (_listBox == null) return null;
        try
        {
            ScrollViewer? defilement = WheelScrollHelper.FindInnerScrollViewer(_listBox);
            return defilement == null ? null : UIElementAutomationPeer.CreatePeerForElement(defilement);
        }
        catch { return null; }
    }

    // Enfants UIA du conteneur réalisé d'un item (VAL-65,
    // option B) : le peer virtuel délègue au peer du
    // conteneur réalisé, comme ItemAutomationPeer de base
    // délègue à son wrapper — le contenu d'un ItemTemplate
    // riche (contrôles dans la ligne) reste atteignable
    // liste ouverte. Conteneur non réalisé : aucun enfant
    // (parité liste fermée). Marche gardée enfant par
    // enfant en repli (un OnCreateAutomationPeer
    // consommateur qui lève dans le template ne casse pas
    // la lecture d'arbre).
    internal List<AutomationPeer> EnfantsConteneurUIA(int index)
    {
        // Même garde que ConteneurItemUIA (optimisation
        // SEC-39, 2026-12-14) : générateur jamais démarré
        // = aucun conteneur réalisé, donc aucun enfant
        // délégué ; la marche client descend dans chaque
        // peer d'item liste fermée, elle ne paie plus la
        // carte d'index vue ni ContainerFromIndex par
        // item. Liste ouverte ou déjà ouverte une fois :
        // chemin complet inchangé.
        if (_listBox == null
            || _listBox.ItemContainerGenerator.Status
                == System.Windows.Controls.Primitives.GeneratorStatus.NotStarted)
            return new List<AutomationPeer>();
        // Conteneur par index vue O(1) (cartes par version)
        // plutôt que le balayage d'occurrence de
        // ConteneurItemUIA : la marche d'arbre d'un client
        // descend dans chaque peer d'item, un balayage O(n)
        // par item rendrait la marche quadratique sur un
        // gros ComboBox ouvert.
        int indexVue = IndexVueParCache(index);
        UIElement? conteneur = indexVue < 0 || _listBox == null
            ? null
            : _listBox.ItemContainerGenerator.ContainerFromIndex(indexVue) as UIElement;
        if (conteneur == null) return new List<AutomationPeer>();
        try
        {
            if (UIElementAutomationPeer.CreatePeerForElement(conteneur) is AutomationPeer wrapper)
                return UiaHelper.SansPastillesBadge(wrapper.GetChildren());
        }
        catch
        {
            // Repli gardé ci-dessous.
        }
        return _listBox == null
            ? new List<AutomationPeer>()
            : UiaHelper.EnfantsConteneurGardes(_listBox, ItemUIA(index));
    }

    // Branchement des wrappers réalisés sur les peers
    // virtuels (VAL-65, option B) : miroir du branchement
    // natif d'ItemsControlAutomationPeer.GetChildrenCore
    // (wrapperPeer.EventsSource = peer d'item), par index
    // de vue sans comparaison d'items. Couvre les
    // conteneurs réalisés par le layout sans passer par
    // FindOrCreateItemAutomationPeer de la liste (le
    // branchement hôte de BrancherWrapperParIndex couvre
    // les chemins de sélection) : sans lui, un événement
    // de focus du conteneur partirait d'un peer hors
    // arbre. Correspondance vue → cache par référence et
    // occurrence (doublons internés distingués, comme
    // ConteneurItemUIA), files construites en O(n) par
    // appel (même ordre que l'énumération des enfants) ;
    // chaque branchement est gardé.
    internal void BrancherWrappersItemsUIA(ComboBoxCustomAutomationPeer peerCombo)
    {
        if (_listBox == null || !IsDropDownOpen) return;
        try
        {
            var files = new System.Collections.Generic.Dictionary<object, System.Collections.Generic.Queue<int>>(
                Compat.ComparateurReference);
            for (int i = 0; i < _itemsCache.Count; i++)
            {
                object? item = _itemsCache[i];
                if (item == null) continue;
                if (!files.TryGetValue(item, out System.Collections.Generic.Queue<int>? file))
                {
                    file = new System.Collections.Generic.Queue<int>();
                    files[item] = file;
                }
                file.Enqueue(i);
            }
            for (int v = 0; v < _listBox.Items.Count; v++)
            {
                try
                {
                    object? item = _listBox.Items[v];
                    if (item == null || !files.TryGetValue(item, out System.Collections.Generic.Queue<int>? file)
                        || file.Count == 0) continue;
                    int indexCache = file.Dequeue();
                    if (_listBox.ItemContainerGenerator.ContainerFromIndex(v) is UIElement conteneur
                        && UIElementAutomationPeer.CreatePeerForElement(conteneur) is AutomationPeer wrapper)
                    {
                        ComboBoxItemCustomAutomationPeer peerVirtuel = peerCombo.PeerItemUIA(indexCache);
                        wrapper.EventsSource = peerVirtuel;
                        // Enfants délégués frais (VAL-65,
                        // option B) : le cache d'enfants du
                        // peer virtuel ne voit ni la
                        // réalisation ni le recyclage du
                        // conteneur (aucune invalidation
                        // d'ancêtre ne le traverse depuis le
                        // wrapper hors arbre) — réinitialisé
                        // à chaque branchement, la prochaine
                        // lecture relit le conteneur réalisé.
                        peerVirtuel.ResetChildrenCache();
                    }
                }
                catch
                {
                    // Branchement au mieux, item par item.
                }
            }
        }
        catch
        {
            // Un branchement ne doit jamais faire échouer
            // GetChildrenCore (UpdateSubtree sans filet).
        }
    }

    // Peer virtuel d'un item pour le branchement hôte de
    // la liste interne (VAL-65, option B) : résolution par
    // référence et occurrence (1-based, doublons internés
    // distingués comme ConteneurItemUIA), null si le peer
    // du ComboBox n'existe pas encore ou si l'occurrence a
    // disparu — la liste retombe alors sur son peer réel.
    internal AutomationPeer? PeerVirtuelItemUIA(object item, int occurrence)
    {
        int vue = 0;
        int index = -1;
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (!ReferenceEquals(_itemsCache[i], item)) continue;
            vue++;
            if (vue == occurrence) { index = i; break; }
        }
        if (index < 0) return null;
        return FrameworkElementAutomationPeer.FromElement(this) is ComboBoxCustomAutomationPeer peerCombo
            ? peerCombo.PeerItemUIA(index)
            : null;
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_fieldButton != null) _fieldButton.Click -= FieldButton_Click;
        if (_popup != null) _popup.Opened -= Popup_Opened;
        if (_popup != null) _popup.Closed -= Popup_Closed;
        if (_popup?.Child is UIElement ancienContenuPopup)
            ancienContenuPopup.RemoveHandler(Mouse.LostMouseCaptureEvent,
                new MouseEventHandler(PopupChild_LostMouseCapture));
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
            CollageTextePlain.Retirer(_editBox);
            _editBox.GotFocus -= EditBox_GotFocus;
            _editBox.TextChanged -= EditBox_TextChanged;
            _editBox.KeyDown -= EditBox_KeyDown;
        }

        // Parties du template XAML : contrat PART_ déclaré par les
        // [TemplatePart] de la classe.
        _fieldButton = GetTemplateChild("PART_FieldButton") as Controls.Button;
        // Nom UIA du composite transmis au bouton du champ : c'est
        // l'arrêt Tab, l'événement de focus part de son peer.
        UiaHelper.TransmettreNomUia(_fieldButton);
        NommerBoutonChampUIA();
        _popup = GetTemplateChild("PART_Popup") as Popup;
        _listBox = GetTemplateChild("PART_ListBox") as Controls.ListBox;
        _displayText = GetTemplateChild("PART_DisplayText") as Controls.TextBlock;
        _displayAccess = GetTemplateChild("PART_DisplayAccess") as Controls.AccessText;
        _editBox = GetTemplateChild("PART_EditBox") as Controls.TextBox;
        // Le nom UIA du composite suit le champ de frappe :
        // à la prise de focus, c'est son peer qui annonce.
        UiaHelper.TransmettreNomUia(_editBox);
        _editWatermark = GetTemplateChild("PART_EditWatermark") as Controls.TextBlock;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        RefreshValidation();

        if (_editBox != null)
        {
            // Garde de collage/dépôt (re-vérification cycle de
            // vie/hostiles 2026-12-06) : le champ d'édition n'a
            // pas de MaxLength — même refus global que les
            // champs plain (CollageTextePlain).
            CollageTextePlain.Garder(_editBox, this, PasteRefusedEvent);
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
            if (_popup.Child is UIElement contenuPopup)
            {
                // Recapture après drag (patron
                // ColorPickerCustom, RA5.8) : le Thumb de la
                // scrollbar capture en Element pendant le
                // drag ; à la relâche, la capture tombe à
                // null et le LostMouseCapture bulle dans
                // l'arbre du Popup, pas jusqu'au contrôle
                // (arbre séparé) — sans ce crochet, le clic
                // extérieur suivant ne fermerait plus.
                // handledEventsToo : la relâche du Thumb
                // marque l'événement traité.
                contenuPopup.AddHandler(Mouse.LostMouseCaptureEvent,
                    new MouseEventHandler(PopupChild_LostMouseCapture), true);
                _contenuPopupCrochet = contenuPopup;
            }
        }
        if (_listBox != null)
        {
            // Vue dédiée : posée en code, le template XAML ne lie plus
            // ItemsSource à la source hôte (sa vue par défaut partagée
            // ne doit jamais porter notre filtre). Posée avant
            // l'abonnement SelectionChanged : l'attache de la vue ne
            // doit pas router un changement de sélection fabriqué. Pas
            // de synchronisation avec l'élément courant de la vue : par
            // défaut (null), un Selector lié à une CollectionView suit
            // sa monnaie — au Refresh du filtre, la monnaie saute au
            // premier item visible et la ListBox « sélectionne » sans
            // geste, ce que ListBox_SelectionChanged routait en choix
            // explicite (L4B-06 : taper forçait la sélection). La
            // sélection est pilotée par
            // SyncSelection/SyncListBoxHighlight.
            _listBox.IsSynchronizedWithCurrentItem = false;
            // Vue dédiée toujours attachée (VAL-08) : liste
            // fermée, la liste interne n'est jamais mesurée
            // (Popup fermé), l'attache ne génère rien et
            // PART_ListBox compte ses items comme le natif.
            _listBox.ItemsSource = _vueDediee;
            // Attache = nouveau peuplement de la vue
            // (VAL-65 it.2) : sans bump, une carte
            // construite avant l'attache (vue vide)
            // restait figée à la version courante.
            _versionCacheUIA++;
            InvaliderCartesUIA();
            // Nom UIA gardé des items : la liste interne est une
            // ListeSuggestions dont le peer replie sur le texte affiché
            // résolu.
            if (_listBox is ListeSuggestions listeSuggestions)
            {
                listeSuggestions.CheminAffichage = DisplayMemberPath;
                // Branchement hôte des wrappers (VAL-65,
                // option B) : les événements des conteneurs
                // réalisés partent des peers virtuels du
                // ComboBox, seuls peers d'items dans l'arbre.
                listeSuggestions.EventsSourceItemUIA = PeerVirtuelItemUIA;
                // Navigation clavier ouverte pilotée par
                // l'hôte (VAL-65 it.2, R-11) : le saut des
                // conteneurs désactivés et la pose du
                // surlignage passent par EstSelectionnable,
                // pas par la sélection-qui-suit-le-focus
                // native (qui exige un vrai dispositif
                // clavier récent et ne pose rien sur un
                // KeyDown synthétique).
                listeSuggestions.NavigationClavierHote = GererToucheListeHote;
            }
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
            // parce que les bindings ont besoin de ce ComboBox-ci. Même
            // garde que le Template ci-dessus : un ItemContainerStyle
            // posé par le template consommateur sur PART_ListBox (Local
            // ou ParentTemplate) n'est plus écrasé en silence.
            BaseValueSource sourceStyleLignes = DependencyPropertyHelper
                .GetValueSource(_listBox, ItemsControl.ItemContainerStyleProperty).BaseValueSource;
            if (sourceStyleLignes != BaseValueSource.Local
                && sourceStyleLignes != BaseValueSource.ParentTemplate)
            {
                _styleItemLibrairie = BuildDropDownItemStyle();
                _listBox.ItemContainerStyle = _styleItemLibrairie;
            }
            else if (!ReferenceEquals(_listBox.ItemContainerStyle, _styleItemLibrairie))
            {
                // Style consommateur (ou réapplication de
                // template où notre pose précédente lit Local
                // mais n'est plus la valeur effective) : la
                // référence librairie ne désigne plus le style
                // effectif, le fast-path verdict (L2) s'éteint.
                _styleItemLibrairie = null;
            }
            // La sélection de la ListBox interne (clic, flèches) est
            // routée vers la synchronisation centrale : voir
            // ListBox_SelectionChanged.
            _listBox.SelectionChanged += ListBox_SelectionChanged;
            _listBox.PreviewMouseLeftButtonUp += ListBox_PreviewMouseLeftButtonUp;
            _listBox.KeyDown += ListBox_KeyDown;
            // Molette : handledEventsToo = true, voir
            // DropDownList_PreviewMouseWheel.
            _listBox.AddHandler(UIElement.PreviewMouseWheelEvent,
                new MouseWheelEventHandler(DropDownList_PreviewMouseWheel), true);
        }

        RefreshDisplayText();
        RefreshNeon();

        // Badge : la pastille est créée une seule fois et ajoutée à
        // la grille racine du template (par-dessus le champ, donc
        // au-dessus en Z). Si le template est réappliqué, la grille
        // est neuve : on y remet la même pastille (WPF la détache de
        // l'ancienne grille tout seul). La Popup de la liste n'est
        // pas concernée : la pastille reste sur le champ.
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        Controls.Grid? grilleRacine = GetTemplateChild("PART_FieldGrid") as Controls.Grid;
        if (grilleRacine != null && !grilleRacine.Children.Contains(_badge))
            grilleRacine.Children.Add(_badge);
        RefreshBadge();
        // Parties neuves : les enfants UIA du peer pointent sur les
        // nouvelles parties.
        InvaliderPeerUIA();
    }

    private void FieldButton_Click(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
    }

    // La liste vient de s'ouvrir : on donne le focus à la
    // ListBox pour que les flèches naviguent tout de suite.
    // Resync Popup : le Combo n'avait aucune resynchronisation
    // (Color/Time oui) — une Popup déconnectée laissait
    // IsDropDownOpen vrai invisible jusqu'à Échap/clic. Même
    // bascule sans battement DP que ColorPickerCustom ;
    // Popup_Closed/Opened ignorent la bascule technique (le
    // filtre et le focus ne doivent pas être touchés).
    private bool _resyncPopupEnCours;

    private void ResynchroniserPopup()
    {
        if (!IsDropDownOpen || _popup == null) return;
        bool connectee = _popup.Child != null
            && PresentationSource.FromVisual(_popup.Child) != null;
        if (_popup.IsOpen && connectee) return;
        _resyncPopupEnCours = true;
        try
        {
            System.Windows.Data.BindingBase? liaison =
                System.Windows.Data.BindingOperations.GetBinding(_popup, Popup.IsOpenProperty);
            if (liaison != null)
                System.Windows.Data.BindingOperations.ClearBinding(_popup, Popup.IsOpenProperty);
            _popup.IsOpen = false;
            _popup.IsOpen = true;
            if (liaison != null)
                System.Windows.Data.BindingOperations.SetBinding(_popup, Popup.IsOpenProperty, liaison);
        }
        finally { _resyncPopupEnCours = false; }
    }

    private void Popup_Opened(object? sender, EventArgs e)
    {
        if (_resyncPopupEnCours) return;
        // Capture posée avant chargement : réessayer à
        // l'ouverture (voir ColorPickerCustom).
        if (IsDropDownOpen && Mouse.Captured == null)
            Mouse.Capture(this, CaptureMode.SubTree);
        // Échap racine : réessayer l'armement à
        // l'ouverture réelle (fenêtre hôte absente au
        // callback DP d'une liste ouverte en XAML).
        ArmerEchapRacine();
        RecrocheterContenuPopup();
        // En mode éditable, le focus reste sur le champ de frappe
        // (sinon l'utilisateur ne pourrait pas taper) ; sinon, il va
        // à la liste pour naviguer aux flèches tout de suite. Focus
        // différé façon native : synchrone dans Popup.Opened, il
        // échouait quand la fenêtre n'était pas au premier plan
        // (AcquireFocus refusé, focus retombé à null, Échap
        // inopérant).
        if (!IsEditable)
            UiaHelper.FocaliserPopupDiffere(
                Dispatcher, () => _listBox, () => IsDropDownOpen && _popup?.IsOpen == true);

        // Vue rafraîchie avant le surlignage (VAL-08), pour
        // que la liste et le comptage d'occurrences lisent
        // la vue à jour. La vue est rafraîchie à chaque
        // mutation du cache ; ce filet couvre un
        // ItemsSource nul (template consommateur).
        if (_vueSale || (_listBox != null && _listBox.ItemsSource == null))
            RafraichirVueDediee();

        // Filtre programmatique liste fermée : Text posé par code
        // liste fermée ne filtrait pas (OnTextChangedInternal ne
        // filtre qu'ouvert) et l'ouverture par la flèche montrait la
        // liste non filtrée sous le texte. Le drapeau
        // _textePoseFerme distingue ce cas du texte restant après
        // une fermeture filtrante, qui ne doit pas ré-appliquer le
        // filtre retiré.
        if (IsEditable && _textePoseFerme)
        {
            _textePoseFerme = false;
            ApplyFilter();
        }

        // Surlignage sur la bonne occurrence + défilement jusqu'à
        // elle (v58, item 5 : les doublons égaux surlignaient la
        // première ligne au lieu de celle de SelectedIndex). Différé
        // à Loaded (VAL-08, run 0f2d321) : synchrone dans Opened,
        // ScrollIntoView(49999) forçait le générateur avant que le
        // VirtualizingStackPanel ait un viewport — InsertContainer
        // levait ArgumentOutOfRange pendant la première mesure. À
        // Loaded, le premier layout du PopupRoot est fait et le
        // défilement vise un panneau mesuré. Layout forcé + bornage
        // d'offset : le VSP poste son InitializeViewport
        // (UpdateLayout différé) à la première mesure ; un saut
        // d'offset (ScrollToEnd, molette au bout) entre cette mesure
        // et le UpdateLayout différé fait mesurer le panneau avec un
        // état générateur/enfants désynchronisé —
        // InsertContainer(childIndex > Children.Count) levait
        // ArgumentOutOfRange dans le callback InitializeViewport.
        // UpdateLayout synchrone ici termine l'initialisation du
        // viewport à offset courant, puis l'offset est borné à
        // l'étendue fraîche (une session précédente défilée au bout
        // puis une source rétrécie laissaient un offset au-delà de
        // l'étendue après le Refresh Reset).
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
        {
            if (!IsDropDownOpen || _listBox == null) return;
            StabiliserOffsetApresChangement();
            SyncListBoxHighlight(defiler: true);
            // Filet VAL-63 : aucune référence d'index différée ne doit
            // survivre à l'ouverture (sa première lecture ultérieure
            // évaluerait un Equals consommateur hors garde).
            MaterialiserIndexListeInterne();
        }));

        // La liste doit suivre le champ quand on défile :
        // PopupFollowHelper (Common.cs) tient le suivi et la
        // garde VIE-02.
        _suiviPopup.DemarrerSuivi();
    }

    // Capture perdue ou déplacée pendant l'ouverture
    // (parité ComboBox.OnLostMouseCapture, sources WPF ;
    // patron ColorPickerCustom/TimePickerCustom,
    // harmonisation RA5.8) : discrimination sur l'état
    // courant de la capture, idempotente, partagée par le
    // contrôle et le contenu du Popup :
    // - capture tombée à null, souris encore sur notre
    //   fenêtre et contrôle connecté -> recapture (le
    //   natif teste GetCapture()==0 ; DirectlyOver non
    //   null est l'équivalent public) ; sinon fermeture
    //   (déconnexion comprise : recapturer un contrôle
    //   retiré de l'arbre échouait en silence et
    //   laissait la DP ouverte jusqu'au Unloaded) ;
    // - capture dans notre sous-arbre (drag de scrollbar,
    //   clic tenu dans la liste) -> on reste ouvert ;
    // - capture prise par un Popup frère ouvert de la
    //   même fenêtre (ouverture programmatique
    //   simultanée, HORM-09) -> exemption + réarmement
    //   (ArmerExemptionCapture) : fermer ici rendait la
    //   phase simultanée impossible dès que le frère
    //   capturait après nous, et le vol pendant un drag
    //   (capture au Thumb) ne fermait pas du tout —
    //   Popup orphelin sans capture (l'ancien
    //   OnLostMouseCapture fermait sur tout vol, sans
    //   crochet contenu pour la relâche de drag) ;
    // - capture hors de tout Popup -> fermeture.
    // Piège journal-seulement :
    // dernière branche de TraiterCapturePerdue, relue
    // par réflexion si un réarmement retombe.
    internal static string DiagCapture = "aucune";

    private void DiagCaptureBranche(string branche)
    {
        DiagCapture =
            $"ComboBoxCustom : {branche} ; capture={Mouse.Captured?.GetType().Name ?? "null"}"
            + $", focus={Keyboard.FocusedElement?.GetType().Name ?? "null"}"
            + $", exemptee={_captureExemptee}";
        System.Diagnostics.Trace.WriteLine("[POPUP83] " + DiagCapture);
    }

    private void TraiterCapturePerdue()
    {
        if (!IsDropDownOpen)
        {
            DiagCaptureBranche("ferme: desarmement");
            DesarmerExemptionCapture();
            return;
        }
        IInputElement? capture = Mouse.Captured;
        if (capture == null)
        {
            // Capture tombée à null pendant que le focus
            // clavier vit dans un Popup frère (HORM-02) :
            // le focus différé du frère active sa fenêtre,
            // la nôtre se désactive et la capture Win32
            // tombe — fermer ici punissait l'ouverture
            // simultanée entre fenêtres. Exemption +
            // réarmement : le frère fermé, la réévaluation
            // recapture ou ferme sur l'état courant. Un
            // focus en contenu principal (modale, Alt+Tab)
            // ne passe pas ce test et ferme comme avant.
            if (Keyboard.FocusedElement is DependencyObject focusFrere
                && !(_popup?.Child is UIElement contenuPropre && contenuPropre.IsKeyboardFocusWithin)
                && PopupFocusHelper.FocusDansPopupFrere(focusFrere, this))
            {
                DiagCaptureBranche("capture null: exemption focus frere");
                ArmerExemptionCapture(focusFrere);
            }
            // Fenêtre active exigée : DirectlyOver non nul vaut aussi
            // souris sur une boîte modale ou fenêtre inactive (Alt+Tab)
            // — recapturer là gardait la Popup ouverte derrière la
            // modale.
            else if (Mouse.PrimaryDevice.DirectlyOver != null
                && PresentationSource.FromVisual(this) != null
                && Window.GetWindow(this)?.IsActive != false)
            {
                DiagCaptureBranche("capture null: recapture");
                DesarmerExemptionCapture();
                // Échec de recapture : rester ouvert sans capture laisserait
                // le clic extérieur inopérant indéfiniment — fermeture,
                // comme le natif sans capture.
                if (!Mouse.Capture(this, CaptureMode.SubTree))
                    SetCurrentValue(IsDropDownOpenProperty, false);
            }
            else
            {
                DiagCaptureBranche("capture null: fermeture");
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
        }
        else if (EstDescendantCapture(capture as DependencyObject))
        {
            DiagCaptureBranche("capture chez nous: desarmement");
            DesarmerExemptionCapture();
        }
        else if (CaptureFrerePopup(capture as DependencyObject))
        {
            DiagCaptureBranche("capture frere: exemption");
            ArmerExemptionCapture(capture as DependencyObject);
        }
        else
        {
            DiagCaptureBranche("capture exterieure: fermeture");
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    /// <inheritdoc/>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        TraiterCapturePerdue();
    }

    // Capture relâchée ou volée dans le contenu du
    // Popup (fin de drag de scrollbar, relâche, vol par
    // un frère pendant le drag) : même discrimination que
    // le contrôle, branchée sur le contenu parce que le
    // LostMouseCapture du Thumb bulle dans l'arbre du
    // Popup sans atteindre le contrôle (patron
    // ColorPickerCustom, RA5.8).
    private void PopupChild_LostMouseCapture(object sender, MouseEventArgs e)
        => TraiterCapturePerdue();

    // Focus revenu dans notre propre contenu pendant une
    // exemption capture : la restauration de focus scope à la
    // fermeture du frère peut atterrir dans notre Popup — ce
    // GotKeyboardFocus bulle à notre PopupRoot, pas à la fenêtre
    // hôte ; il relance la discrimination (recapture sur l'état
    // courant).
    private void PopupChild_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_captureExemptee) TraiterCapturePerdue();
    }
    // Rebranchement du crochet capture sur le contenu courant :
    // le crochet n'était branché qu'à OnApplyTemplate — un
    // remplacement runtime de Popup.Child (template
    // consommateur) laissait la relâche de drag sans recapture,
    // Popup coincée ouverte.
    private UIElement? _contenuPopupCrochet;

    private void RecrocheterContenuPopup()
    {
        UIElement? enfant = _popup?.Child as UIElement;
        if (ReferenceEquals(enfant, _contenuPopupCrochet)) return;
        _contenuPopupCrochet?.RemoveHandler(Mouse.LostMouseCaptureEvent,
            new MouseEventHandler(PopupChild_LostMouseCapture));
        _contenuPopupCrochet?.RemoveHandler(Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(PopupChild_GotKeyboardFocus));
        _contenuPopupCrochet = enfant;
        enfant?.AddHandler(Mouse.LostMouseCaptureEvent,
            new MouseEventHandler(PopupChild_LostMouseCapture), true);
        enfant?.AddHandler(Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(PopupChild_GotKeyboardFocus), true);
    }


    // Capture restaurée par la pile WPF sur un contrôle
    // déjà fermé (un Popup frère empilé au-dessus de
    // nous s'est fermé après notre fermeture
    // programmatique) : relâcher tout de suite, sinon
    // le prochain clic extérieur est avalé par un
    // contrôle fermé qui tient la capture.
    /// <inheritdoc/>
    protected override void OnGotMouseCapture(MouseEventArgs e)
    {
        base.OnGotMouseCapture(e);
        if (!IsDropDownOpen && ALaCapture()) Mouse.Capture(null);
    }

    // Relâche la capture si elle est tenue par notre
    // sous-arbre (contrôle, champ, contenu du Popup).
    private void RelacherCaptureNotre()
    {
        IInputElement? capture = Mouse.Captured;
        if (capture != null && EstDescendantCapture(capture as DependencyObject))
            Mouse.Capture(null);
    }

    // Réarmement après exemption capture (miroir souris
    // de PopupFocusHelper.RearmerApresExemption) : on
    // surveille Got/LostMouseCapture à la racine de la
    // fenêtre hôte (les changements de capture du
    // contenu principal y bullent) et la fermeture du
    // Popup frère attribué (une relâche dans son
    // contenu ne bulle qu'à son PopupRoot). Chaque
    // signal relance TraiterCapturePerdue, qui tranche
    // sur l'état courant : recapture, maintien de
    // l'exemption ou fermeture.
    private void ArmerExemptionCapture(DependencyObject? capture)
    {
        MettreAJourPopupFrereSurveille(capture);
        if (_captureExemptee) return;
        _captureExemptee = true;
        _racineCapture = FenetreHote(this) as UIElement
            ?? PresentationSource.FromVisual(this)?.RootVisual as UIElement;
        _surCaptureChangee = (_, _) => TraiterCapturePerdue();
        // Signal focus de réarmement : la fermeture du frère se
        // termine par une retombée de focus (champ du frère, fenêtre
        // principale, null) qui n'est ni un événement de capture ni
        // le Closed déjà consommé — sans ce signal, la réévaluation
        // unique se consommait avant la retombée et la capture
        // restait à null, popup ouverte. Chaque transition de focus
        // du contenu principal relance la discrimination sur l'état
        // courant.
        _surFocusCapture = (_, _) => TraiterCapturePerdue();
        if (_racineCapture != null)
        {
            _racineCapture.AddHandler(Mouse.LostMouseCaptureEvent, _surCaptureChangee, true);
            _racineCapture.AddHandler(Mouse.GotMouseCaptureEvent, _surCaptureChangee, true);
            _racineCapture.AddHandler(Keyboard.GotKeyboardFocusEvent, _surFocusCapture, true);
            _racineCapture.AddHandler(Keyboard.LostKeyboardFocusEvent, _surFocusCapture, true);
        }
    }

    private void DesarmerExemptionCapture()
    {
        if (!_captureExemptee) return;
        _captureExemptee = false;
        if (_racineCapture != null && _surCaptureChangee != null)
        {
            _racineCapture.RemoveHandler(Mouse.LostMouseCaptureEvent, _surCaptureChangee);
            _racineCapture.RemoveHandler(Mouse.GotMouseCaptureEvent, _surCaptureChangee);
        }
        if (_racineCapture != null && _surFocusCapture != null)
        {
            _racineCapture.RemoveHandler(Keyboard.GotKeyboardFocusEvent, _surFocusCapture);
            _racineCapture.RemoveHandler(Keyboard.LostKeyboardFocusEvent, _surFocusCapture);
        }
        _racineCapture = null;
        _surCaptureChangee = null;
        _surFocusCapture = null;
        if (_popupFrereSurveille != null && _surFermetureFrere != null)
            _popupFrereSurveille.Closed -= _surFermetureFrere;
        _popupFrereSurveille = null;
        _surFermetureFrere = null;
    }

    private void MettreAJourPopupFrereSurveille(DependencyObject? capture)
    {
        Popup? frere = capture != null
            ? TrouverPopup(capture) ?? PopupFrereDuProprietaire(capture)
            : null;
        if (ReferenceEquals(frere, _popupFrereSurveille)) return;
        if (_popupFrereSurveille != null && _surFermetureFrere != null)
            _popupFrereSurveille.Closed -= _surFermetureFrere;
        _popupFrereSurveille = frere;
        _surFermetureFrere = null;
        if (frere != null)
        {
            _surFermetureFrere = (_, _) => Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(() => { if (_captureExemptee) TraiterCapturePerdue(); }));
            frere.Closed += _surFermetureFrere;
            // Frère encore en ouverture (IsOpen pas encore
            // transféré) : s'il se referme avant d'avoir
            // ouvert, Closed ne partira jamais et une
            // relâche de capture dans une autre fenêtre
            // ne bulle pas à notre racine — une
            // réévaluation Background tranche alors sur
            // l'état courant (le transfert de liaison a
            // eu lieu, ou le frère est refermé).
            if (!frere.IsOpen)
                Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(() => { if (_captureExemptee) TraiterCapturePerdue(); }));
        }
    }

    // La capture est-elle tenue par un Popup frère
    // ouvert de la même fenêtre hôte ? Deux formes :
    // contenu d'un Popup frère (racine PopupRoot), ou
    // propriétaire d'un Popup frère ouvert (contrôle
    // dropdown frère tenant sa capture SubTree, ou son
    // champ en drag de sélection). Un Popup non
    // attribuable garde l'exemption (parité
    // PopupFocusHelper).
    private bool CaptureFrerePopup(DependencyObject? noeud)
    {
        if (noeud == null) return false;
        Visual? visuel = VersVisuel(noeud);
        if (visuel != null)
        {
            Visual? racine = PresentationSource.FromVisual(visuel)?.RootVisual;
            if (racine != null && racine.GetType().Name == "PopupRoot")
            {
                Popup? frere = TrouverPopup(noeud);
                if (frere == null) return true;
                if (ReferenceEquals(frere, _popup)) return false;
                // Exemption entre fenêtres (HORM-02) : la capture souris est
                // globale au thread — exiger la même fenêtre fermait le
                // premier popup dès qu'un frère d'une autre fenêtre
                // capturait. Épisode vivant exigé : le contenu d'un frère
                // déjà fermé par son DP n'exempte plus — le réarmement
                // tranche alors sur l'état courant.
                return PopupFocusHelper.EpisodeFrereVivant(frere, this);
            }
        }
        return PopupFrereDuProprietaire(noeud) != null;
    }

    // Popup frère ouvert du propriétaire de la capture :
    // remontée des ancêtres du nœud capturé (arrêt avant
    // la fenêtre) ; un ancêtre ne compte comme
    // propriétaire que s'il contient un Popup ouvert
    // dont il est le parent de template (TemplatedParent)
    // ou la cible de placement. Sans cette attribution,
    // un conteneur commun (le panneau qui héberge les
    // deux frères) « trouvait » le Popup frère pour une
    // capture posée sur un témoin extérieur — les deux
    // frères restaient ouverts capture hors Popup.
    private Popup? PopupFrereDuProprietaire(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        // Remontée jusqu'à la racine : la borne 32 classait une
        // capture frère en « extérieur » dans un template
        // consommateur profond (fermeture pendant une ouverture
        // simultanée). Arbre acyclique : borne de sécurité large
        // seulement.
        for (int i = 0; i < 10000 && courant != null; i++)
        {
            if (courant is Window) return null;
            if (courant is FrameworkElement element
                && PresentationSource.FromVisual(element)?.RootVisual is Visual racine
                && racine.GetType().Name == "PopupRoot")
                return null;
            if (courant is Visual visuel)
            {
                Popup? trouve = ChercherPopupFrereOuvert(visuel);
                if (trouve != null) return trouve;
            }
            courant = VisualTreeHelper.GetParent(courant)
                ?? LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    private Popup? ChercherPopupFrereOuvert(Visual proprietaire)
    {
        var pile = new Stack<DependencyObject>();
        pile.Push(proprietaire);
        int visites = 0;
        while (pile.Count > 0 && visites < 100000)
        {
            DependencyObject courant = pile.Pop();
            visites++;
            if (courant is Popup popup && (popup.IsOpen || ProprietaireEnOuverture(proprietaire))
                && !ReferenceEquals(popup, _popup)
                && (ReferenceEquals(popup.TemplatedParent, proprietaire)
                    || (popup.TemplatedParent == null
                        && ReferenceEquals(popup.PlacementTarget, proprietaire))))
                return popup;
            int enfants = VisualTreeHelper.GetChildrenCount(courant);
            for (int i = 0; i < enfants; i++)
                pile.Push(VisualTreeHelper.GetChild(courant, i));
        }
        return null;
    }

    // Frère en cours d'ouverture (HORM-19, MAX-03,
    // HORM-02 ; sources WPF ComboBox.
    // OnIsDropDownOpenChanged) : le frère pose sa capture
    // SubTree dans son callback IsDropDownOpen, avant
    // que le binding TwoWay transfère IsOpen à sa Popup
    // (« Popup.IsOpen is databound to IsDropDownOpen.
    // We can't know if IsDropDownOpen will be
    // invalidated before Popup.IsOpen »). Exiger IsOpen
    // classait cette capture « extérieure » et fermait
    // le premier popup. Un propriétaire dont
    // IsDropDownOpen est vrai est en ouverture : même
    // exemption, le réarmement (Closed du frère +
    // réévaluation Background) tranche ensuite.
    private static bool ProprietaireEnOuverture(Visual proprietaire) => proprietaire switch
    {
        ComboBoxCustom c => c.IsDropDownOpen,
        DatePickerCustom d => d.IsDropDownOpen,
        ColorPickerCustom cp => cp.IsDropDownOpen,
        TimePickerCustom t => t.IsDropDownOpen,
        AutoCompleteBoxCustom a => a.IsDropDownOpen,
        SearchBoxCustom s => s.IsDropDownOpen,
        _ => false
    };

    private static Visual? VersVisuel(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        while (courant != null)
        {
            if (courant is Visual visuel) return visuel;
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    private static Popup? TrouverPopup(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        while (courant != null)
        {
            if (courant is Popup popup) return popup;
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    // Fenêtre hôte par remontée PlacementTarget (même
    // logique que PopupFocusHelper, Popups.cs :
    // Window.GetWindow s'arrête à PopupRoot).
    private static Window? FenetreHote(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        for (int i = 0; i < 16 && courant != null; i++)
        {
            if (courant is Window fenetre) return fenetre;
            if (courant is Popup popup)
            {
                courant = popup.PlacementTarget ?? LogicalTreeHelper.GetParent(popup);
                continue;
            }
            if (courant is Visual visuel)
            {
                Visual? racine = PresentationSource.FromVisual(visuel)?.RootVisual;
                if (racine is Window fenetreRacine) return fenetreRacine;
                if (racine != null && racine.GetType().Name == "PopupRoot")
                {
                    courant = TrouverPopup(courant);
                    continue;
                }
                return null;
            }
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    // Clic extérieur capturé (parité ComboBox.OnMouse-
    // ButtonDown, sources WPF) : capturé par nous et
    // OriginalSource == le ComboBox lui-même (clic sur le
    // chrome hors bouton bascule et hors liste) -> ferme.
    /// <inheritdoc/>
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (IsDropDownOpen && ALaCapture()
            && ReferenceEquals(e.OriginalSource, this))
            SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private bool ALaCapture() => ReferenceEquals(Mouse.Captured, this);

    // Descendant au sens capture (parité MenuBase.
    // IsDescendant, sources WPF) : contenu du Popup (arbre
    // visuel séparé, PopupRoot est interne à WPF) ou
    // remontée visuelle/logique jusqu'au ComboBox.
    private bool EstDescendantCapture(DependencyObject? noeud)
    {
        if (noeud == null) return false;
        if (_popup?.Child is Visual contenu && noeud is Visual visuel
            && (ReferenceEquals(visuel, contenu) || contenu.IsAncestorOf(visuel)))
            return true;
        while (noeud != null)
        {
            if (ReferenceEquals(noeud, this)) return true;
            noeud = VisualTreeHelper.GetParent(noeud)
                ?? LogicalTreeHelper.GetParent(noeud);
        }
        return false;
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        if (_resyncPopupEnCours) return;
        _suiviPopup.ArreterSuivi();
        // Revérification : le focus peut s'orpheliner
        // pendant la fermeture même (HWND détruit).
        if (_rendreFocusALaFermeture || Keyboard.FocusedElement == null)
        {
            _rendreFocusALaFermeture = false;
            if (IsEditable && _editBox != null) RestaurerFocusSansRouvrir(_editBox);
            else Focus();
        }
        // Filet seulement (L4B-01) : le drapeau de texte posé
        // fermé et le filtre sont retirés dès le callback DP
        // de fermeture (synchrone) — toucher au drapeau ici,
        // événement de démontage livrable après une pose de
        // Text postérieure à la fermeture, effaçait une pose
        // légitime. ClearFilter reste en filet idempotent,
        // sauf si la liste est déjà rouverte (un démontage
        // tardif ne doit pas retirer un filtre réappliqué).
        if (!IsDropDownOpen)
        {
            SnapshotConteneursRealises();
            ClearFilter();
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
        // Parité ListBoxCustom / ListBoxItem natif : sans
        // RecognizesAccessKey, « _Fichier » s'affichait avec son
        // marqueur dans la liste ; avec, l'AccessText retire le
        // souligné et Alt+touche sélectionne la ligne (ListBoxItem
        // natif gère AccessKeyPressed).
        presenter.SetValue(
            Controls.ContentPresenter.RecognizesAccessKeyProperty,
            true);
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
        // seul). La sélection gagne toujours sur le survol : un
        // élément choisi survolé garde son fond et son texte.
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        // Lot 278 : survol relié au thème — fond = BorderBrush du
        // contrôle (ThemeBorder quand l'utilisateur le relie, gris
        // #FFABADB3 par défaut), texte hérité du champ (lisible sur
        // ce fond dans les deux cas). Avant : bleu très clair +
        // texte noir codés en dur, étrangers au thème.
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = new WPF.Data.Binding(nameof(BorderBrush)) { Source = this }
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
        // Choix dans la liste = validation (VAL-63 it.2) :
        // la frappe éventuelle se clôt, le texte choisi
        // s'écrit dans le champ.
        _frappeEnCours = false;
        // Index de la ligne cliquée, pas premier égal : cliquer le
        // deuxième « a » de ["a", "a", "b"] choisit l'index 1 et
        // lève SelectionChanged, comme le Selector.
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
        if (e.Key == Key.Enter)
        {
            // Validation explicite (VAL-65 it.2, R-11) :
            // Entrée fermait sans rien poser quand le
            // surlignage n'avait pas déjà synchronisé la
            // sélection — le choix est la ligne
            // surlignée, sinon le premier visible
            // sélectionnable (FirstVisibleItem saute les
            // conteneurs désactivés).
            object? choix = ItemVueSelectionne() ?? FirstVisibleItem();
            _frappeEnCours = false;
            if (choix != null) RequestExplicitItem(choix);
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
    }

    // Item de la ligne surlignée de la liste, lu par
    // index gardé (VAL-65 it.2) : SelectedItem natif
    // peut porter une référence différée dont la
    // première lecture compare les items (Equals
    // consommateur) — l'index + l'indexeur de la vue
    // ne comparent rien.
    private object? ItemVueSelectionne()
    {
        if (_listBox == null) return null;
        try
        {
            int index = _listBox.SelectedIndex;
            return index >= 0 && index < _listBox.Items.Count ? _listBox.Items[index] : null;
        }
        catch { return null; }
    }

    // Arrêt Tab unique : le contrôle
    // est le seul arrêt (bouton de champ et champ éditable
    // IsTabStop faux dans le template) ; en éditable, le
    // focus est transféré au champ de frappe sans rouvrir
    // la liste (RestaurerFocusSansRouvrir) — Tab traverse
    // le champ sans ouvrir, comme le ComboBox de base.
    // Avant : trois arrêts (contrôle, bouton, champ) et la
    // frappe au premier arrêt ne faisait rien. Un clic
    // direct dans le champ garde son ouverture
    // (EditBox_GotFocus, OriginalSource différent).
    /// <summary>OnGotFocus(RoutedEventArgs).</summary>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        if (e.OriginalSource == this && IsEditable
            && _editBox != null && !_editBox.IsKeyboardFocused)
            RestaurerFocusSansRouvrir(_editBox);
    }

    // Fermeture sur perte de focus (VAL-63, parité ComboBox natif
    // OnIsKeyboardFocusWithinChanged, sources dotnet/wpf) : sans elle,
    // une liste ouverte par un clic restait ouverte après un Focus()
    // programmatique ailleurs (les blocs suivants du scénario la
    // voyaient encore ouverte et la molette y était avalée). Garde
    // anti-flicker native : le focus dans la liste de la popup (arbre
    // séparé) fait retomber IsKeyboardFocusWithin à faux alors que la
    // liste doit rester ouverte ; même garde pour un menu contextuel
    // ancré au contrôle. Focus null = fermeture, comme le natif.
    /// <summary>OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        if (!IsDropDownOpen || IsKeyboardFocusWithin) return;
        if (_listBox != null && _listBox.IsKeyboardFocusWithin) return;
        if (_popup?.Child is UIElement contenuPopup && contenuPopup.IsKeyboardFocusWithin) return;
        if (Keyboard.FocusedElement is DependencyObject focus
            && EstDansMenuContextuelDuControle(focus)) return;
        // Focus accueilli par l'épisode d'un dropdown
        // frère ouvert (MAX-03, HORM-09) : le focus
        // différé du frère (Popup_Opened) faisait retomber
        // IsKeyboardFocusWithin et fermait la liste que
        // l'exemption capture venait de garder ouverte.
        // Exemption + surveillance de la suite, comme
        // AutoCompleteBoxCustom.OnLostKeyboardFocus —
        // avec le retour au champ du frère consommé une
        // fois à sa fermeture (HORM-19 : la capture nous
        // est rendue, la liste reste ouverte).
        if (Keyboard.FocusedElement is DependencyObject focusFrere
            && FocusDansEpisodeFrere(focusFrere, out Popup? popupFrere, out DependencyObject? proprietaireFrere))
        {
            ArmerSurveillanceFocus(popupFrere, proprietaireFrere);
            return;
        }
        SetCurrentValue(IsDropDownOpenProperty, false);
    }

    // Le focus est-il accueilli par l'épisode d'un
    // dropdown frère ouvert ? Deux formes : contenu de
    // son Popup (PopupFocusHelper), ou son champ
    // principal pendant que son dropdown est ouvert
    // (HORM-09 : le focus différé d'AutoComplete/
    // SearchBox vit dans leur TextBox, pas dans leur
    // Popup). Un frère fermé ne compte pas : un Focus()
    // programmatique sur son champ ferme comme le natif
    // (VAL-63).
    private bool FocusDansEpisodeFrere(DependencyObject focus,
        out Popup? popupFrere, out DependencyObject? proprietaireFrere)
    {
        popupFrere = null;
        proprietaireFrere = null;
        if (PopupFocusHelper.FocusDansPopupFrere(focus, this))
        {
            popupFrere = TrouverPopup(focus);
            proprietaireFrere = popupFrere?.TemplatedParent ?? popupFrere?.PlacementTarget;
            return true;
        }
        DependencyObject? courant = focus;
        for (int i = 0; i < 10000 && courant != null; i++)
        {
            if (courant is Window) return false;
            if (!ReferenceEquals(courant, this) && courant is Visual visuel
                && ProprietaireEnOuverture(visuel))
            {
                proprietaireFrere = courant;
                popupFrere = ChercherPopupFrereOuvert(visuel);
                return true;
            }
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    private bool FocusChezNous(DependencyObject cible)
    {
        if (ReferenceEquals(cible, this) || IsAncestorOf(cible)) return true;
        if (_listBox != null && (ReferenceEquals(_listBox, cible) || _listBox.IsAncestorOf(cible))) return true;
        if (_popup?.Child is DependencyObject contenu
            && (ReferenceEquals(contenu, cible)
                || (contenu is Visual visuel && visuel.IsAncestorOf(cible)))) return true;
        return EstDansMenuContextuelDuControle(cible);
    }

    private static bool EstDansSousArbre(DependencyObject racine, DependencyObject cible)
    {
        DependencyObject? courant = cible;
        for (int i = 0; i < 10000 && courant != null; i++)
        {
            if (ReferenceEquals(courant, racine)) return true;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    private void ArmerSurveillanceFocus(Popup? popupFrere, DependencyObject? proprietaireFrere)
    {
        MettreAJourFrereFocus(popupFrere, proprietaireFrere);
        if (_surveillanceFocusArmee) return;
        _surveillanceFocusArmee = true;
        _racineFocus = FenetreHote(this) as UIElement
            ?? PresentationSource.FromVisual(this)?.RootVisual as UIElement;
        _surFocusFrere = (_, e) => EvaluerFocusFrere(e.NewFocus as DependencyObject);
        if (_racineFocus != null)
            _racineFocus.AddHandler(Keyboard.GotKeyboardFocusEvent, _surFocusFrere, true);
    }

    private void MettreAJourFrereFocus(Popup? popupFrere, DependencyObject? proprietaireFrere)
    {
        if (proprietaireFrere != null) _proprietaireFrereFocus = proprietaireFrere;
        if (ReferenceEquals(popupFrere, _popupFrereFocus)) return;
        if (_popupFrereFocus != null && _surFermetureFrereFocus != null)
            _popupFrereFocus.Closed -= _surFermetureFrereFocus;
        _popupFrereFocus = popupFrere;
        _surFermetureFrereFocus = null;
        if (popupFrere != null)
        {
            _surFermetureFrereFocus = (_, _) => Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(() =>
                {
                    if (_surveillanceFocusArmee)
                        EvaluerFocusFrere(Keyboard.FocusedElement as DependencyObject);
                }));
            popupFrere.Closed += _surFermetureFrereFocus;
        }
    }

    private void DesarmerSurveillanceFocus()
    {
        if (!_surveillanceFocusArmee) return;
        _surveillanceFocusArmee = false;
        if (_racineFocus != null && _surFocusFrere != null)
            _racineFocus.RemoveHandler(Keyboard.GotKeyboardFocusEvent, _surFocusFrere);
        _racineFocus = null;
        _surFocusFrere = null;
        if (_popupFrereFocus != null && _surFermetureFrereFocus != null)
            _popupFrereFocus.Closed -= _surFermetureFrereFocus;
        _popupFrereFocus = null;
        _surFermetureFrereFocus = null;
        _proprietaireFrereFocus = null;
        _retourFrereEnAttente = false;
    }

    // Tranche sur le focus courant pendant une exemption
    // focus frère : chez nous = désarmement ; autre
    // épisode frère = on reste armé ; retour au champ du
    // frère qui se ferme = consommé une fois (sa
    // fermeture nous rend la capture, HORM-19) ; tout
    // autre focus en contenu principal, ou focus null
    // persistant = fermeture (VAL-63, parité native).
    private void EvaluerFocusFrere(DependencyObject? focus)
    {
        if (!IsDropDownOpen)
        {
            DesarmerSurveillanceFocus();
            return;
        }
        if (focus != null && FocusChezNous(focus))
        {
            DesarmerSurveillanceFocus();
            return;
        }
        if (focus != null
            && FocusDansEpisodeFrere(focus, out Popup? popupFrere, out DependencyObject? proprietaireFrere))
        {
            MettreAJourFrereFocus(popupFrere, proprietaireFrere);
            _retourFrereEnAttente = false;
            return;
        }
        if (focus != null && _proprietaireFrereFocus != null
            && EstDansSousArbre(_proprietaireFrereFocus, focus))
        {
            // Retour au champ du frère : pendant sa
            // fermeture (Popup encore IsOpen, callback de
            // restauration déjà passé) on arme le retour ;
            // à la réévaluation Background qui suit Closed,
            // on le consomme et on reste ouvert — le
            // prochain départ de focus fermera.
            if (_popupFrereFocus?.IsOpen == true)
            {
                _retourFrereEnAttente = true;
                return;
            }
            if (_retourFrereEnAttente)
            {
                _retourFrereEnAttente = false;
                return;
            }
        }
        DesarmerSurveillanceFocus();
        SetCurrentValue(IsDropDownOpenProperty, false);
    }

    // Le focus est-il dans un menu contextuel ancré à ce contrôle (ou à
    // un de ses descendants) ? Remontée bornée, même patron que
    // l'arbitrage molette de ScrollViewerCustom (source possiblement
    // non-Visual : repli arbre logique).
    private bool EstDansMenuContextuelDuControle(DependencyObject focus)
    {
        DependencyObject? courant = focus;
        int pas = 0;
        while (courant != null && ++pas <= 10_000)
        {
            if (courant is ContextMenu menu
                && menu.PlacementTarget is DependencyObject cible
                && (ReferenceEquals(cible, this) || EstDescendantDuControle(cible)))
                return true;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    private bool EstDescendantDuControle(DependencyObject element)
    {
        DependencyObject? courant = element;
        int pas = 0;
        while (courant != null && ++pas <= 10_000)
        {
            if (ReferenceEquals(courant, this)) return true;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    // Clavier parité ComboBox de base (équipe 3, 2026-12-06,
    // sources WPF ComboBox.cs KeyDownHandler) : liste fermée,
    // Bas/Haut/Droite/Gauche changent la sélection (avant :
    // Bas ouvrait, Haut ne faisait rien), Début/Fin vont aux
    // extrémités, Alt+Haut/Bas et F4 basculent la liste.
    // Entrée/Espace ouvrent (comportement établi du bouton
    // de champ, conservé). En éditable, les flèches du champ
    // de frappe restent au TextBox (il les marque traitées,
    // elles n'arrivent pas ici) ; Bas liste fermée y est
    // géré par EditBox_KeyDown.
    // Échap en PreviewKeyDown (itération popup #3,
    // HORM-19 journal 82) : l'Échap de la liste ne
    // vivait qu'en KeyDown (ListBox_KeyDown,
    // OnKeyDown) — un Échap routé en Preview seul
    // (événement synthétique des filets, certains
    // chemins d'automatisation) ne fermait jamais la
    // liste éditable, alors que les cinq contrôles
    // frères traitent Échap en Preview sur leur
    // contenu (RA5.8). Depuis la liste ou le contrôle,
    // Échap ferme en Preview et marque l'événement
    // traité (le KeyDown ne le rejoue pas). Depuis le
    // champ de frappe éditable, on laisse passer :
    // EditBox_KeyDown annule la frappe (restaure le
    // texte sélectionné) avant de fermer — fermer en
    // Preview court-circuiterait l'annulation.
    /// <summary>OnPreviewKeyDown(KeyEventArgs).</summary>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (!IsEnabled || e.Handled || !IsDropDownOpen) return;
        Key touche = e.Key == Key.System ? e.SystemKey : e.Key;
        if (touche != Key.Escape) return;
        if (IsEditable && _editBox != null && _editBox.IsKeyboardFocusWithin) return;
        if (Keyboard.FocusedElement is DependencyObject focusMenu
            && EstDansMenuContextuelDuControle(focusMenu)) return;
        SetCurrentValue(IsDropDownOpenProperty, false);
        e.Handled = true;
    }

    // Échap à la racine de la fenêtre hôte : liste ouverte par
    // exemption frère, frère fermé, focus revenu à son champ
    // (retour consommé une fois) — l'Échap de l'utilisateur part
    // du champ frère et n'atteint aucun de nos gestionnaires. Le
    // signal racine ferme notre liste sans marquer l'événement
    // traité : le frère focalisé traite aussi son Échap. Focus
    // chez nous = nos propres gestionnaires (Preview ci-dessus,
    // champ éditable) gardent la main ; focus dans un Popup
    // frère = la route part de son PopupRoot et ne passe pas par
    // la fenêtre, son Échap ferme le frère et le réarmement
    // tranche ensuite.
    private UIElement? _racineEchap;
    private KeyEventHandler? _surEchapRacine;

    private void ArmerEchapRacine()
    {
        if (_surEchapRacine != null) return;
        _racineEchap = FenetreHote(this) as UIElement
            ?? PresentationSource.FromVisual(this)?.RootVisual as UIElement;
        if (_racineEchap == null) return;
        _surEchapRacine = (_, e) =>
        {
            if (!IsDropDownOpen) return;
            Key touche = e.Key == Key.System ? e.SystemKey : e.Key;
            if (touche != Key.Escape) return;
            if (Keyboard.FocusedElement is DependencyObject focus && FocusChezNous(focus)) return;
            SetCurrentValue(IsDropDownOpenProperty, false);
        };
        _racineEchap.AddHandler(Keyboard.PreviewKeyDownEvent, _surEchapRacine, true);
    }

    private void DesarmerEchapRacine()
    {
        if (_racineEchap != null && _surEchapRacine != null)
            _racineEchap.RemoveHandler(Keyboard.PreviewKeyDownEvent, _surEchapRacine);
        _racineEchap = null;
        _surEchapRacine = null;
    }

    /// <summary>OnKeyDown(KeyEventArgs).</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // R-08 : OnKeyDown est invoqué même si le champ ou
        // la liste a déjà traité la touche (thunk
        // handledEventsToo) — sans ce garde, Entrée
        // validée par EditBox_KeyDown/ListBox_KeyDown
        // (fermeture + Handled) rouvrait aussitôt la liste
        // par la branche Entrée/Espace ci-dessous.
        if (!IsEnabled || e.Handled) return;

        Key touche = e.Key == Key.System ? e.SystemKey : e.Key;
        bool alt = (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt;

        if (alt && (touche == Key.Down || touche == Key.Up))
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
            return;
        }
        if (touche == Key.F4 && !alt)
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
            return;
        }
        if (IsDropDownOpen && touche == Key.Escape)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            e.Handled = true;
            return;
        }
        if (!IsDropDownOpen && (touche == Key.Enter || touche == Key.Space))
        {
            SetCurrentValue(IsDropDownOpenProperty, true);
            e.Handled = true;
            return;
        }
        if (IsEditable) return;

        bool rtl = FlowDirection == FlowDirection.RightToLeft;
        switch (touche)
        {
            case Key.Down:
                DeplacerSelectionClavier(1);
                e.Handled = true;
                break;
            case Key.Up:
                DeplacerSelectionClavier(-1);
                e.Handled = true;
                break;
            case Key.Right:
                DeplacerSelectionClavier(rtl ? -1 : 1);
                e.Handled = true;
                break;
            case Key.Left:
                DeplacerSelectionClavier(rtl ? 1 : -1);
                e.Handled = true;
                break;
            case Key.Home:
                DeplacerSelectionClavier(int.MinValue);
                e.Handled = true;
                break;
            case Key.End:
                DeplacerSelectionClavier(int.MaxValue);
                e.Handled = true;
                break;
        }
    }

    // Déplacement de sélection au clavier : liste fermée,
    // SelectedIndex bouge (synchro centrale) ; liste ouverte
    // avec le focus resté sur le contrôle (focus différé
    // refusé), la sélection de la liste bouge et se synchronise
    // comme un clic. int.MinValue/MaxValue = Début/Fin. Borné
    // aux éléments du cache.
    private void DeplacerSelectionClavier(int delta)
    {
        if (_itemsCache.Count == 0) return;
        int courant = SelectedIndex;
        // Saut des désactivés (VAL-65 E, parité SelectItemHelper
        // comme la molette) : flèche = premier sélectionnable
        // dans le sens, Début/Fin = premier/dernier
        // sélectionnable. Aucun sélectionnable dans le sens :
        // pas de déplacement.
        _budgetRealisation = PlafondRealisationsParGeste;
        int cible = delta == int.MinValue ? PremierSelectionnable(0, 1)
            : delta == int.MaxValue ? PremierSelectionnable(_itemsCache.Count - 1, -1)
            : courant < 0 ? (delta > 0 ? PremierSelectionnable(0, 1) : PremierSelectionnable(_itemsCache.Count - 1, -1))
            : PremierSelectionnable(courant + delta, delta > 0 ? 1 : -1);
        if (cible < 0) return;
        if (IsDropDownOpen && _listBox != null)
        {
            int vue = IndexVueParCache(cible);
            if (vue >= 0)
            {
                _listBox.SelectedIndex = vue;
                // Défilement par index (R-06) : ScrollIntoView
                // (item) passe par IndexOf natif hostile.
                UIElement? conteneurClavier =
                    _listBox.ItemContainerGenerator.ContainerFromIndex(vue) as UIElement;
                conteneurClavier ??= RealiserConteneur(vue);
                (conteneurClavier as FrameworkElement)?.BringIntoView();
            }
        }
        else if (cible != courant)
        {
            SetCurrentValue(SelectedIndexProperty, cible);
        }
    }

    // Navigation clavier de la liste ouverte, pilotée
    // par l'hôte (VAL-65 it.2, R-11) : le déplacement du
    // surlignage passe par EstSelectionnable (saut des
    // conteneurs désactivés, réalisation bornée,
    // occurrence exacte) et pose la sélection de la
    // liste, que ListBox_SelectionChanged synchronise
    // comme un clic. La voie native déléguée avant
    // (ListBox.OnKeyDown -> NavigateToStart/ByLine ->
    // FocusItem -> sélection-qui-suit-le-focus) exige
    // un dispositif clavier « le plus récent »
    // (ListBox.OnGotKeyboardFocus) : un KeyDown
    // synthétique déplaçait le focus sans poser aucune
    // sélection, Entrée fermait à -1. Ctrl/Alt laissés
    // au natif (Ctrl+flèche = focus sans sélection,
    // Alt+flèche = bascule d'ouverture du ComboBox).
    private bool GererToucheListeHote(KeyEventArgs e)
    {
        if (!IsDropDownOpen || _listBox == null) return false;
        if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) != 0) return false;
        Key touche = e.Key == Key.System ? e.SystemKey : e.Key;
        bool rtl = FlowDirection == FlowDirection.RightToLeft;
        bool traite = touche switch
        {
            Key.Down => DeplacerSurlignageListe(1),
            Key.Up => DeplacerSurlignageListe(-1),
            Key.Right => DeplacerSurlignageListe(rtl ? -1 : 1),
            Key.Left => DeplacerSurlignageListe(rtl ? 1 : -1),
            Key.Home => DeplacerSurlignageListe(int.MinValue),
            Key.End => DeplacerSurlignageListe(int.MaxValue),
            Key.PageDown => DeplacerSurlignageListe(TaillePageListe()),
            Key.PageUp => DeplacerSurlignageListe(-TaillePageListe()),
            _ => false,
        };
        if (traite) e.Handled = true;
        return traite;
    }

    // Taille de page de la liste ouverte : nombre de
    // conteneurs réalisés, borné à la vue (même patron
    // que TaillePage de la garde Selector).
    private int TaillePageListe()
    {
        if (_listBox == null) return 1;
        int compte;
        try { compte = _listBox.Items.Count; }
        catch { return 1; }
        if (compte <= 0) return 1;
        int realises = 0;
        for (int i = 0; i < compte; i++)
        {
            try
            {
                if (_listBox.ItemContainerGenerator.ContainerFromIndex(i) != null) realises++;
            }
            catch { /* Conteneur illisible : non compté. */ }
        }
        return Compat.Borner(realises, 1, compte);
    }

    // Déplace le surlignage de la liste ouverte de
    // delta lignes de vue (int.MinValue/MaxValue =
    // Début/Fin), en sautant les non-sélectionnables
    // dans le sens du déplacement. Vrai = touche
    // consommée (même sans cible, comme le natif aux
    // extrémités). Sans surlignage courant, Bas part
    // du premier sélectionnable, Haut du dernier.
    private bool DeplacerSurlignageListe(int delta)
    {
        if (_listBox == null) return false;
        int compte;
        try { compte = _listBox.Items.Count; }
        catch { return false; }
        if (compte <= 0) return true;
        _budgetRealisation = PlafondRealisationsParGeste;
        int courant;
        try { courant = _listBox.SelectedIndex; }
        catch { courant = -1; }
        int sens = delta < 0 ? -1 : 1;
        int depart = delta == int.MinValue ? 0
            : delta == int.MaxValue ? compte - 1
            : courant < 0 ? (sens > 0 ? 0 : compte - 1)
            : Compat.Borner(courant + delta, 0, compte - 1);
        if (delta == int.MinValue) sens = 1;
        if (delta == int.MaxValue) sens = -1;
        int cible = PremierVueSelectionnable(depart, sens);
        if (cible < 0) return true;
        PoserSurlignageNavigation(cible);
        return true;
    }

    // Premier index de vue sélectionnable depuis un
    // départ dans un sens : verdict EstSelectionnable
    // sur l'index cache de l'occurrence visée
    // (CarteCacheParVue), repli conteneur seul sans
    // correspondance cache.
    private int PremierVueSelectionnable(int depart, int sens)
    {
        if (_listBox == null) return -1;
        int compte = _listBox.Items.Count;
        int[] carte = CarteCacheParVue();
        for (int v = depart; v >= 0 && v < compte; v += sens)
        {
            int cache = v < carte.Length ? carte[v] : -1;
            bool selectionnable = cache >= 0
                ? EstSelectionnable(cache)
                : ConteneurVueSelectionnable(v);
            if (selectionnable) return v;
        }
        return -1;
    }

    // Pose le surlignage de navigation : sélection de
    // la liste (synchronisée par
    // ListBox_SelectionChanged comme un clic), puis
    // conteneur amené en vue et focalisé — le focus
    // suit le surlignage, comme la navigation native.
    private void PoserSurlignageNavigation(int indexVue)
    {
        if (_listBox == null) return;
        // Stockage natif sûr avant la pose (même garde
        // que PoserSurlignageListe) : le End natif du
        // Selector compare les items, un item hostile
        // y lèverait hors garde.
        SelectionSelectorGarde.InstallerStockagesSurs(_listBox);
        try { _listBox.SelectedIndex = indexVue; }
        catch { /* Surlignage au mieux : la pose du focus ci-dessous vise quand même la ligne. */ }
        UIElement? conteneur = null;
        try { conteneur = _listBox.ItemContainerGenerator.ContainerFromIndex(indexVue) as UIElement; }
        catch { /* Réalisation bornée ci-dessous. */ }
        conteneur ??= RealiserConteneur(indexVue);
        if (conteneur is FrameworkElement element)
        {
            try { element.BringIntoView(); }
            catch { /* Défilement au mieux. */ }
            try { element.Focus(); }
            catch { /* Focus au mieux : la sélection est posée. */ }
        }
    }

    // Recherche par frappe : parité TextSearch du ComboBox de
    // base (IsTextSearchEnabled vrai par défaut, sources WPF
    // ComboBox.cs:45) — avant, taper une lettre liste fermée ne
    // faisait rien. Préfixe accumulé (réinitialisé après 1 s
    // sans frappe, comme TextSearch), comparaison culture
    // (CommenceParCulture), recherche depuis l'élément suivant
    // avec retour au début ; un préfixe de plus d'un caractère
    // qui correspond déjà à l'élément courant le garde. Liste
    // fermée : la sélection change sans ouvrir. Liste ouverte :
    // le surlignage bouge (la synchro suit, comme les flèches de
    // la liste). Mode éditable : la frappe va au champ (filtre),
    // pas ici.
    private string _prefixeRecherche = string.Empty;
    private long _derniereFrappeRechercheMs;

    /// <summary>OnTextInput(TextCompositionEventArgs).</summary>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        if (IsEditable || !IsEnabled || _itemsCache.Count == 0) return;
        if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) != 0) return;
        string texte = e.Text ?? string.Empty;
        if (texte.Length == 0) return;
        foreach (char c in texte)
        {
            if (char.IsControl(c)) return;
        }

        long maintenant = Compat.TickCount64;
        if (maintenant - _derniereFrappeRechercheMs > 1000)
            _prefixeRecherche = string.Empty;
        _derniereFrappeRechercheMs = maintenant;
        _prefixeRecherche += texte;

        int courant = SelectedIndex;
        // Préfixe multi-caractères déjà satisfait par
        // l'élément courant : on y reste (parité TextSearch).
        if (_prefixeRecherche.Length > 1 && courant >= 0
            && BornesSecurite.CommenceParCulture(
                TexteSansMarqueurAcces(GetDisplayText(_itemsCache[courant])), _prefixeRecherche,
                CultureInfo.CurrentCulture))
        {
            e.Handled = true;
            return;
        }
        _budgetRealisation = PlafondRealisationsParGeste;
        for (int pas = 1; pas <= _itemsCache.Count; pas++)
        {
            int i = (courant + pas) % _itemsCache.Count;
            if (i < 0) i += _itemsCache.Count;
            // Saut des désactivés (VAL-65 E) : contrat de
            // la librairie — le TextSearch natif ne teste
            // aucun sélectionnable (FindMatchingPrefix),
            // le ComboBox fermé natif commet même un
            // conteneur désactivé (FocusItem) ; ici le
            // préfixe d'un désactivé ne le choisit pas.
            if (EstSelectionnable(i) && BornesSecurite.CommenceParCulture(
                    TexteSansMarqueurAcces(GetDisplayText(_itemsCache[i])), _prefixeRecherche,
                    CultureInfo.CurrentCulture))
            {
                if (IsDropDownOpen && _listBox != null)
                {
                    int vue = IndexVueParCache(i);
                    if (vue >= 0)
                    {
                        _listBox.SelectedIndex = vue;
                        // Défilement par index (R-06) :
                        // ScrollIntoView(item) passe par
                        // IndexOf natif (Equals hostile).
                        UIElement? conteneurVue =
                            _listBox.ItemContainerGenerator.ContainerFromIndex(vue) as UIElement;
                        conteneurVue ??= RealiserConteneur(vue);
                        (conteneurVue as FrameworkElement)?.BringIntoView();
                    }
                }
                else
                {
                    SetCurrentValue(SelectedIndexProperty, i);
                }
                e.Handled = true;
                break;
            }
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
    // Factorisé dans BornesSecurite (F07) : MinWidth plafonné
    // à TailleLayoutMax, une seule implémentation pour les
    // 7 champs.
    internal static double LargeurDesireeFixe(double width, double minWidth, double largeurBase)
        => BornesSecurite.LargeurDesireeFixe(width, minWidth, largeurBase);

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
    /// Template de la ListBox de la liste déroulée :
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
        // Coins arrondis : la bordure interne de la liste suit le
        // CornerRadius du ComboBox, comme le cadre externe
        // (dropBorder) — sinon le rectangle interieur a les coins
        // vifs en bas. Source = this : le TemplatedParent ici est la
        // ListBox, qui n'a pas de CornerRadius.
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
        // WheelScrollEnabled : transmis au ScrollViewerCustom de la
        // liste, comme les 12 propriétés ScrollBar* — faux désactive
        // aussi son arbitrage tunnel (le natif de base s'applique).
        scroll.SetBinding(
            ScrollViewerCustom.WheelScrollEnabledProperty,
            new WPF.Data.Binding(nameof(WheelScrollEnabled)) { Source = this });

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
public class ComboBoxCustomAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider, ISelectionProvider, IItemContainerProvider
{
    /// <summary>Crée le peer pour le ComboBox donné.</summary>
    public ComboBoxCustomAutomationPeer(ComboBoxCustom owner) : base(owner)
    {
        // IsReadOnly Value suit IsEnabled : annoncer son changement
        // quand IsEnabled bascule.
        owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
        // Retour dans l'arbre : les enfants reconstruits hors arbre
        // (marche UpdateSubtree d'un InvalidatePeer posté avant le
        // détachement, auditeurs actifs) portent des peers non
        // inscrits (garde IsLoaded de PeerItemUIA) — les marquer
        // invalides force une reconstruction cohérente avec la table
        // au premier accès.
        owner.Loaded += OnOwnerLoadedRevaliderEnfants;
    }

    private void OnOwnerLoadedRevaliderEnfants(object sender, RoutedEventArgs e)
    {
        if (!_enfantsMaterialises) return;
        try { ProprieteEnfantsValides?.SetValue(this, false); }
        catch { /* Au mieux : la relecture client reconstruit. */ }
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    // (Balayage anomalies latentes 2026-12-05 : garde
    // étendue aux peers que l'audit n'avait pas couverts.)
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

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
        try { texte = (Owner as ComboBoxCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        bool ancienReadOnly = !(bool)e.OldValue;
        bool readOnly = IsReadOnly;
        if (ancienReadOnly == readOnly) return;
        UiaHelper.LeverProprieteConnecteeUia(this, ValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
    }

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
        if (patternInterface == PatternInterface.ExpandCollapse
            || patternInterface == PatternInterface.Value
            || patternInterface == PatternInterface.Selection
            || patternInterface == PatternInterface.ItemContainer)
            return this;
        if (patternInterface == PatternInterface.Scroll)
        {
            // Scroll délégué au ScrollViewer de la liste interne, liste
            // fermée comme ouverte (VAL-65, option B : la liste n'est
            // plus un enfant UIA, le ComboBox porte Scroll dans les deux
            // états, précédent ItemsControlAutomationPeer — le peer du
            // ScrollViewer reçoit EventsSource = ce peer pour que ses
            // événements partent du peer visible). Scroll gardé : le
            // peer du ScrollViewer rend son fournisseur tel quel —
            // SetScrollPercent y laisse passer NaN (voir
            // FournisseurScrollGarde).
            try
            {
                AutomationPeer? peerDefilement = Controle.PeerDefilementUIA();
                if (peerDefilement != null)
                {
                    peerDefilement.EventsSource = this;
                    if (peerDefilement.GetPattern(PatternInterface.Scroll) is IScrollProvider interne)
                        return new FournisseurScrollGarde(interne);
                }
                return Controle.PeerListeUIA()?.GetPattern(PatternInterface.Scroll) is IScrollProvider repli
                    ? new FournisseurScrollGarde(repli)
                    : null;
            }
            catch { return null; }
        }
        return base.GetPattern(patternInterface);
    }

    // --- Motif Selection :
    // le ComboBox de base est un SelectorAutomationPeer —
    // Selection sur le contrôle et un peer par item. Sans
    // ce motif, un client UIA ne pouvait ni lire la
    // sélection par le chemin standard ni choisir entre
    // doublons de même texte (Value.SetValue prend le
    // premier). Les peers d'items sont virtuels (données
    // sans élément visuel propre), cachés par
    // (item, occurrence de référence) — identité
    // stable aux décalages de collection.

    // Identité des peers d'items (UIA-13, préparation
    // 2026-12-09) : un peer par (item, occurrence de
    // référence), comme le stockage natif par item —
    // le cache par index créait un nouveau peer à
    // chaque index décalé après un retrait/insertion
    // (4 999 créations et rupture d'identité de
    // fournisseur après RemoveAt(0) sur 5 000), et les
    // peers orphelins détenus par un client
    // re-résolvaient leur index par balayage à chaque
    // lecture. La carte par item survit aux
    // décalages : le peer suit son item, son index
    // connu est rafraîchi à la réutilisation. Élagage
    // par version du cache UIA : les peers d'items
    // disparus du cache sont retirés de la carte (un
    // peer orphelin détenu par un client reste
    // fonctionnel par sa propre résolution d'index).
    // Aucun hachage d'objet consommateur : clé par
    // identité de référence seulement.
    // Table épheméron (réserve ComboBox 2026-12-09,
    // même patron que CachePeersParReference du
    // correctif UIA-11) : la clé est l'item (faible,
    // identité), la valeur est le tableau des peers
    // par occurrence de référence — l'épheméron ne
    // distingue pas les occurrences, le tableau les
    // porte, comme l'ancien dictionnaire : le slot
    // (item, occurrence) et l'identité par
    // occurrence sont inchangés. Le tableau (donc les
    // peers, qui retiennent leur item par ItemRef)
    // vit tant que l'item vit — un item présent est
    // tenu par _itemsCache, ses peers survivent donc
    // aux lectures UIA ; un item retiré puis
    // abandonné par le consommateur meurt et son
    // entrée disparaît, là où la clé forte du
    // dictionnaire le retenait jusqu'à la prochaine
    // demande UIA. Aucun code consommateur :
    // hachage d'identité interne seulement.
    private readonly TableFaible<object, ComboBoxItemCustomAutomationPeer?[]> _peersParItem = new();
    private readonly Dictionary<int, ComboBoxItemCustomAutomationPeer> _peersItemsNuls = new();
    // Peers demandés hors plage : un index périmé (ancien index
    // de sélection après un rétrécissement) ne doit ni emprunter
    // le peer du premier item nul (occurrence 0 par défaut hors
    // plage) ni polluer sa file — il reçoit un peer dédié par
    // index, comme l'ancien cache par index, élagué dès que
    // l'index redevient valide.
    private readonly Dictionary<int, ComboBoxItemCustomAutomationPeer> _peersHorsPlage = new();
    private int _versionPeersItems = -1;

    // Borne du raccourci d'élagage (L4B-04) : au-delà de
    // ce compte de peers hors plage, l'élagage complet
    // court quand même — le raccourci ne doit jamais
    // laisser un dictionnaire croître sans borne.
    private const int BornePeersHorsPlage = 256;

    // Rend vrai si l'élagage a retiré ou tronqué au
    // moins une entrée (l'élagage proactif s'en sert
    // pour décider de lâcher le cache d'enfants).
    private bool ElaguerPeersItemsSiVersionChangee()
    {
        int version = Controle.VersionCacheUIA;
        if (_versionPeersItems == version) return false;
        _versionPeersItems = version;
        // Raccourci croissance seule (L4B-04) : sans
        // retrait depuis le dernier élagage complet, les
        // comptes d'occurrences ne font que croître —
        // aucun peer disparu, aucune troncature possible,
        // aucun nul périmé. Seul le nettoyage hors-plage
        // (petit dictionnaire, borné) peut retirer. Le
        // balayage complet repart dès qu'un retrait arme
        // le drapeau, à la première demande UIA ou au
        // tick proactif déjà planifié aux mêmes points :
        // la rétention reste bornée sans dépendre d'un
        // prochain appel UIA.
        if (!Controle.RetraitsDepuisElagageUIA && _peersHorsPlage.Count <= BornePeersHorsPlage)
        {
            ComboBoxCustom.DiagElagagesSautesUIA++;
            var horsPlageValidesSeuls = new List<int>();
            foreach (int index in _peersHorsPlage.Keys)
                if (index >= 0 && index < Controle.NombreItemsUIA) horsPlageValidesSeuls.Add(index);
            foreach (int index in horsPlageValidesSeuls) _peersHorsPlage.Remove(index);
            return horsPlageValidesSeuls.Count > 0;
        }
        ComboBoxCustom.DiagElagagesCompletsUIA++;
        // Instantané de l'épheméron (les clés mortes n'y
        // figurent déjà plus) : l'énumération ne doit
        // pas courir pendant les Remove/Add ci-dessous.
        var entrees = new List<KeyValuePair<object, ComboBoxItemCustomAutomationPeer?[]>>(_peersParItem);
        if (entrees.Count == 0 && _peersItemsNuls.Count == 0 && _peersHorsPlage.Count == 0)
        {
            Controle.MarquerElagageFaitUIA();
            return false;
        }
        // Items encore présents (références) et compte
        // d'occurrences par item, en un balayage.
        var comptes = new Dictionary<object, int>(
            Compat.ComparateurReference);
        int compteNuls = 0;
        for (int i = 0; i < Controle.NombreItemsUIA; i++)
        {
            object? item = Controle.ItemUIA(i);
            if (item == null) { compteNuls++; continue; }
            comptes.TryGetValue(item, out int compte);
            comptes[item] = compte + 1;
        }
        var disparus = new List<object>();
        var tronques = new List<KeyValuePair<object, ComboBoxItemCustomAutomationPeer?[]>>();
        foreach (KeyValuePair<object, ComboBoxItemCustomAutomationPeer?[]> entree in entrees)
        {
            if (!comptes.TryGetValue(entree.Key, out int compte))
            {
                disparus.Add(entree.Key);
                continue;
            }
            ComboBoxItemCustomAutomationPeer?[] peers = entree.Value;
            if (peers.Length > compte)
            {
                Array.Resize(ref peers, compte);
                tronques.Add(new KeyValuePair<object, ComboBoxItemCustomAutomationPeer?[]>(entree.Key, peers));
            }
        }
        foreach (object item in disparus) _peersParItem.Remove(item);
        foreach (KeyValuePair<object, ComboBoxItemCustomAutomationPeer?[]> tronque in tronques)
        {
            // Remplacement d'emplacement épheméron :
            // Remove+Add sans rappel entre les deux
            // (aucun code consommateur), atomique face
            // à la réentrance.
            _peersParItem.AddOrUpdate(tronque.Key, tronque.Value);
        }
        var nulsDisparus = new List<int>();
        foreach (int occurrence in _peersItemsNuls.Keys)
            if (occurrence >= compteNuls) nulsDisparus.Add(occurrence);
        foreach (int occurrence in nulsDisparus) _peersItemsNuls.Remove(occurrence);
        var horsPlageValides = new List<int>();
        foreach (int index in _peersHorsPlage.Keys)
            if (index >= 0 && index < Controle.NombreItemsUIA) horsPlageValides.Add(index);
        foreach (int index in horsPlageValides) _peersHorsPlage.Remove(index);
        Controle.MarquerElagageFaitUIA();
        return disparus.Count > 0 || tronques.Count > 0
            || nulsDisparus.Count > 0 || horsPlageValides.Count > 0;
    }

    // Élagage proactif (réserve ComboBox 2026-12-09) :
    // l'élagage par version ne partait qu'au premier
    // PeerItemUIA suivant un changement — sans demande
    // UIA après un retrait, les peers d'items retirés
    // (et leurs items, par la clé forte puis par
    // ItemRef) restaient retenus sans borne. Planifié
    // aux points d'Invalidation des enfants (mêmes
    // points que les bumps de _versionCacheUIA des
    // mutations ; les re-poses de version après
    // Refresh suivent une invalidation dans la même
    // opération et le tick lit la version finale),
    // différé d'un tick Dispatcher Background coalescé :
    // LeverChangementSelectionUIA, synchrone pendant la
    // dispatch du retrait, passe avant le tick et garde
    // son comportement actuel (son PeerItemUIA élague à
    // la demande comme avant). Au tick, si l'élagage a
    // retiré quelque chose et qu'un client a matérialisé
    // les enfants, ResetChildrenCache lâche la liste
    // d'enfants cachée qui tenait encore les peers
    // retirés — sans lui, l'item retiré restait
    // incollectable jusqu'à la prochaine relecture
    // client (même découverte que le correctif UIA-11).
    // Aucun handler ne lève vers le Dispatcher : un
    // échec d'élagage réarme la version pour un réessai
    // à la prochaine demande ou au prochain tick, et
    // l'épheméron borne la rétention entre-temps.
    private bool _elagagePlanifie;
    private System.Windows.Threading.DispatcherOperation? _operationElagage;

    internal void PlanifierElagagePeersItems()
    {
        if (_elagagePlanifie) return;
        try
        {
            System.Windows.Threading.Dispatcher? dispatcher = Controle.Dispatcher;
            if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
            {
                ElaguerProactivement();
                return;
            }
            _elagagePlanifie = true;
            // Capture faible : la lambda ne retient plus le peer — la
            // file du Dispatcher ne racine plus le contrôle retiré
            // jusqu'au tick. L'opération est conservée pour l'annuler au
            // Unloaded (LibererPeersItemsAuDechargement).
            var faible = new WeakReference<ComboBoxCustomAutomationPeer>(this);
            _operationElagage = dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() =>
            {
                if (faible.TryGetTarget(out ComboBoxCustomAutomationPeer? peer))
                {
                    peer._elagagePlanifie = false;
                    peer._operationElagage = null;
                    peer.ElaguerProactivement();
                }
            }));
        }
        catch
        {
            _elagagePlanifie = false;
            _operationElagage = null;
            ElaguerProactivement();
        }
    }

    private void ElaguerProactivement()
    {
        try
        {
            // Reset seulement si le cache est encore valide
            // (push 259) : ChildrenValid déjà faux = une
            // invalidation paresseuse est en attente, la
            // prochaine lecture reconstruit sans les peers
            // élagués — un Reset synchrone ici paierait une
            // marche client doublée pour rien.
            if (ElaguerPeersItemsSiVersionChangee() && _enfantsMaterialises
                && EnfantsCacheValide())
            {
                try { ResetChildrenCache(); }
                catch { /* Au mieux : la relecture client reconstruit. */ }
            }
        }
        catch
        {
            // Réessai à la prochaine demande UIA ou au
            // prochain tick planifié.
            _versionPeersItems = -1;
        }
    }

    // Enfants déjà matérialisés par un client UIA
    // (UIA-13, run 97c6278) : le cache d'enfants du peer
    // (AutomationPeer._children) n'était jamais invalidé
    // sur changement de collection liste fermée — aucun
    // changement visuel ne déclenche l'invalidation
    // d'ancêtres native, et InvalidatePeer seul ne
    // rafraîchit pas les enfants valides d'un peer de type
    // ComboBox (UpdateSubtree, sources WPF). Après un
    // retrait, GetChildren rendait le compte périmé
    // (5000 au lieu de 4999). Le drapeau borne le coût :
    // ResetChildrenCache seulement si un client a déjà lu
    // les enfants (un chargement en masse sans client ne
    // paie pas un reset par ajout).
    private bool _enfantsMaterialises;

    // Retour arrière du levier A (lot 262, rapport coûts
    // anomalies) : le seuil grand volume du lot 261
    // (un seul ChildrenInvalidated au lieu d'InvalidatePeer
    // au-delà de 1 000 enfants) est RÉFUTÉ par la mesure
    // sous auditeur réel (journal local Samuel 2026-12-12
    // 21 h 16, Release) : SEC-39 43 291 -> 89 689 ms
    // jugées (+107 %, segments ~22,2 s contre ~10,7 s),
    // VAL-08 5 257 -> 5 913 ms, VAL-57 neutre à facteur
    // égal. Mécanisme : la marche UpdateSubtree part du
    // layout (fireAutomationEvents) indépendamment
    // d'InvalidatePeer — retirer l'invalidation ne retire
    // aucune marche — et le ChildrenInvalidated ajoute une
    // relecture client complète par-dessus (+100 001
    // enfants matérialisés par segment). Aucun segment ne
    // gagne, aucun seuil ne rend le levier bénéfique
    // (coût linéaire en n). Régime restauré : sans
    // auditeur, marquage paresseux ChildrenValid=false
    // seul (push 259, CI inchangé) ; avec auditeur,
    // InvalidatePeer() d'origine. Le prix restant sous
    // auditeur (~107 µs/item/mutation) est celui du
    // contrat d'exposition liste fermée (VAL-65 B),
    // décision Samuel — pas un levier librairie.

    private static readonly System.Reflection.PropertyInfo? ProprieteEnfantsValides =
        typeof(AutomationPeer).GetProperty("ChildrenValid",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    // État du cache d'enfants natif : vrai si les enfants
    // matérialisés sont encore servis tels quels, faux si
    // une invalidation paresseuse attend la prochaine
    // lecture. Illisible (autre version WPF) : vrai, le
    // chemin d'origine s'applique.
    private bool EnfantsCacheValide()
    {
        try
        {
            return ProprieteEnfantsValides?.GetValue(this) is not false;
        }
        catch { return true; }
    }

    // Marque les enfants invalides sans poster de marche ;
    // vrai si le marquage a réussi (la prochaine lecture
    // synchrone reconstruit, fraîche dans tous les cas).
    private bool EssayerMarquerEnfantsInvalides()
    {
        try
        {
            if (ProprieteEnfantsValides?.CanWrite == true)
            {
                ProprieteEnfantsValides.SetValue(this, false);
                return true;
            }
        }
        catch { /* Propriété illisible : repli appelant. */ }
        return false;
    }

    // Invalidation paresseuse sans marche client (push
    // 259) : ChildrenValid=false seulement, aucun
    // InvalidatePeer posté. Repli InvalidatePeer si la
    // propriété est illisible/non inscriptible.
    internal void MarquerEnfantsInvalidesSansMarche()
    {
        if (EssayerMarquerEnfantsInvalides()) return;
        try { InvalidatePeer(); }
        catch { /* Au mieux : la prochaine lecture relit. */ }
    }

    // Point d'entrée d'InvaliderPeerUIA du contrôle
    // (ouverture/fermeture, IsEditable, template) :
    // sans auditeur, marquage paresseux (push 259) ;
    // avec auditeur, InvalidatePeer() d'origine, quel
    // que soit le volume (retour arrière lot 262
    // ci-dessus).
    internal void InvaliderPeerSelonAuditeurUIA(bool auditeurStructure)
    {
        if (!auditeurStructure)
        {
            MarquerEnfantsInvalidesSansMarche();
            return;
        }
        InvalidatePeer();
    }

    // Bascule d'exposition des items (opt-in
    // ExposeItemsToAutomationWhenClosed) : marquer les
    // enfants invalides AVANT InvalidatePeer, sinon la marche
    // UpdateSubtree sert le cache d'enfants valide (ancien
    // ensemble) — aucun changement visuel ne l'invalide à
    // notre place. Sans auditeur de structure : marquage
    // paresseux seul (push 259), la prochaine lecture
    // reconstruit. Marquage impossible (propriété illisible) :
    // ResetChildrenCache, même repli que
    // ReinitialiserEnfantsSiMaterialises. Contrairement à
    // celui-ci, aucun raccourci _enfantsMaterialises /
    // cache déjà invalide : la bascule doit notifier même si
    // une invalidation paresseuse attendait déjà (un client
    // qui vient de s'abonner doit relire le nouvel ensemble).
    internal void InvaliderEnfantsExpositionUIA(bool auditeurStructure)
    {
        try
        {
            if (!EssayerMarquerEnfantsInvalides())
            {
                ResetChildrenCache();
                return;
            }
            if (auditeurStructure)
                InvalidatePeer();
        }
        catch
        {
            try { ResetChildrenCache(); }
            catch { /* Au mieux : la prochaine lecture relit. */ }
        }
    }

    internal void ReinitialiserEnfantsSiMaterialises()
    {
        if (!_enfantsMaterialises) return;
        // Coalescence (push 259) : ChildrenValid déjà faux
        // = invalidation déjà en attente ; re-marquer +
        // re-poster InvalidatePeer doublait la marche
        // client à chaque mutation d'un chargement en
        // masse. La lecture suivante reconstruit une fois.
        if (!EnfantsCacheValide()) return;
        try
        {
            // Invalidation paresseuse : marquer les enfants
            // invalides + InvalidatePeer (UpdateSubtree
            // reconstruit et lève le diff de structure).
            // ResetChildrenCache synchrone à chaque mutation
            // coûterait un diff O(n) par ajout pendant un
            // chargement en masse client attaché ; le marquage
            // coalesce les mutations entre deux lectures.
            // Sans auditeur, InvalidatePeer reste sans
            // lecteur (marche non consommée) ; avec
            // auditeur, c'est le chemin d'origine restauré
            // au lot 262 (levier A ChildrenInvalidated
            // grand volume réfuté : SEC-39 doublé).
            if (ProprieteEnfantsValides?.CanWrite == true)
            {
                ProprieteEnfantsValides.SetValue(this, false);
                InvalidatePeer();
            }
            else
            {
                ResetChildrenCache();
            }
        }
        catch
        {
            try { ResetChildrenCache(); }
            catch { /* Au mieux : le prochain passage relit. */ }
        }
    }

    // DisplayMemberPath changé : les noms des peers d'items
    // changent sans que la liste d'enfants change — peers
    // recréés pour que le diff d'enfants lève l'événement
    // de structure et que le client relise les noms.
    internal void OublierPeersItems()
    {
        _peersParItem.Clear();
        _peersItemsNuls.Clear();
        _peersHorsPlage.Clear();
        _versionPeersItems = -1;
        ReinitialiserEnfantsSiMaterialises();
    }

    // Libération au détachement : annule le tick d'élagage
    // planifié et vide les trois tables de peers. Ordre : le
    // ResetChildrenCache (si un client a matérialisé les
    // enfants) lâche d'abord la liste d'enfants native — sa
    // reconstruction repasse par PeerItemUIA et réinscrit
    // transitoirement les items présents, d'où le vidage APRÈS
    // le reset ; ChildrenValid repassé à faux ensuite pour que
    // la prochaine lecture (après un éventuel retour dans
    // l'arbre) reconstruise des enfants cohérents avec les
    // tables vidées au lieu de rendre les peers orphelins du
    // reset. La version est réarmée (-1) : le premier
    // PeerItemUIA suivant réélague et réinscrit à la demande,
    // identité par (item, occurrence) inchangée. Aucun handler
    // ne lève vers le Dispatcher : chaque étape est gardée.
    internal void LibererPeersItemsAuDechargement()
    {
        try { _operationElagage?.Abort(); }
        catch { /* Tick déjà parti ou terminé : rien à annuler. */ }
        _operationElagage = null;
        _elagagePlanifie = false;
        if (_enfantsMaterialises)
        {
            try { ResetChildrenCache(); }
            catch { /* Au mieux : le vidage ci-dessous casse quand même la chaîne épheméron. */ }
        }
        _peersParItem.Clear();
        _peersItemsNuls.Clear();
        _peersHorsPlage.Clear();
        _versionPeersItems = -1;
        if (_enfantsMaterialises)
        {
            try { ProprieteEnfantsValides?.SetValue(this, false); }
            catch { /* Au mieux : la relecture client reconstruit. */ }
        }
    }

    internal ComboBoxItemCustomAutomationPeer PeerItemUIA(int index)
    {
        ElaguerPeersItemsSiVersionChangee();
        if (index < 0 || index >= Controle.NombreItemsUIA)
        {
            // Index périmé (ancien index de sélection
            // après rétrécissement) : peer dédié hors
            // plage, jamais celui d'un item nul réel.
            if (_peersHorsPlage.TryGetValue(index, out ComboBoxItemCustomAutomationPeer? peerHorsPlage))
                return peerHorsPlage;
            peerHorsPlage = new ComboBoxItemCustomAutomationPeer(Controle, this, null, index, 0);
            // Connexion à la création (L4B-04, parité native
            // ItemsControlAutomationPeer : TrySetParentInfo dès
            // la création) : ProviderFromPeer immédiat O(1),
            // ValidateConnected ne marche plus l'arbre.
            UiaHelper.ConnecterPeer(peerHorsPlage, this);
            _peersHorsPlage[index] = peerHorsPlage;
            return peerHorsPlage;
        }
        object? item = Controle.ItemUIA(index);
        int occurrence = Controle.OccurrenceReferenceUIA(index);
        if (item == null)
        {
            if (_peersItemsNuls.TryGetValue(occurrence, out ComboBoxItemCustomAutomationPeer? peerNul))
            {
                peerNul.MajIndexConnu(index);
                return peerNul;
            }
            peerNul = new ComboBoxItemCustomAutomationPeer(Controle, this, null, index, occurrence);
            UiaHelper.ConnecterPeer(peerNul, this);
            _peersItemsNuls[occurrence] = peerNul;
            return peerNul;
        }
        if (_peersParItem.TryGetValue(item, out ComboBoxItemCustomAutomationPeer?[]? peers)
            && peers != null && occurrence < peers.Length && peers[occurrence] != null)
        {
            ComboBoxItemCustomAutomationPeer peer = peers[occurrence]!;
            peer.MajIndexConnu(index);
            return peer;
        }
        var nouveau = new ComboBoxItemCustomAutomationPeer(Controle, this, item, index, occurrence);
        // Connexion à la création (L4B-04, parité native) :
        // TrySetParentInfo pose _parent/_hwnd tout de suite
        // quand le parent est connecté ; ProviderFromPeer
        // rend alors le fournisseur en O(1) au lieu de
        // déclencher la marche des racines de
        // ValidateConnected (re-matérialisation des n peers
        // par pose de sélection sous auditeurs). Hors arbre,
        // TrySetParentInfo rend faux sans effet : la garde
        // détachement ci-dessous reste seule maîtresse de
        // l'inscription épheméron.
        UiaHelper.ConnecterPeer(nouveau, this);
        // Garde détachement : hors arbre, le peer est rendu sans
        // inscription — une marche UpdateSubtree postée avant le
        // détachement (InvalidatePeer Background, sources WPF)
        // reconstruit les enfants du peer détaché sous auditeurs
        // actifs et réinscrivait les items présents après le vidage
        // du Unloaded, restaurant la chaîne épheméron item -> peer
        // -> contrôle. Le peer rendu reste détenu par le cache
        // d'enfants natif (cluster interne, collectable) ou par le
        // client qui l'a demandé ; l'identité par (item, occurrence)
        // reprend à la recharge (enfants marqués invalides au
        // Loaded).
        if (!Controle.IsLoaded) return nouveau;
        if (peers == null)
        {
            peers = new ComboBoxItemCustomAutomationPeer?[occurrence + 1];
            _peersParItem.AddOrUpdate(item, peers);
        }
        else if (occurrence >= peers.Length)
        {
            Array.Resize(ref peers, occurrence + 1);
            _peersParItem.AddOrUpdate(item, peers);
        }
        peers[occurrence] = nouveau;
        return nouveau;
    }

    // Fournisseur connecté d'un peer d'item virtuel
    // (UIA-06, même trou que Segmented) : ProviderFromPeer
    // rendait null avant toute navigation d'arbre —
    // GetSelection rendait [null] et les événements de
    // sélection portaient [null]. Connexion en escalade
    // (FournisseurConnecte : TrySetParentInfo, puis
    // GetChildren qui pose _parent/_hwnd), repli tableau
    // vide — jamais [null].
    private IRawElementProviderSimple[] FournisseurItemUIA(int index)
    {
        IRawElementProviderSimple? fournisseur = UiaHelper.FournisseurConnecte(
            PeerItemUIA(index), this, ProviderFromPeer, () => GetChildren());
        return fournisseur != null
            ? new IRawElementProviderSimple[] { fournisseur }
            : Array.Empty<IRawElementProviderSimple>();
    }

    internal void LeverChangementSelectionUIA(int ancienIndex, int nouvelIndex)
    {
        try
        {
            IRawElementProviderSimple[] anciens = ancienIndex >= 0
                ? FournisseurItemUIA(ancienIndex)
                : Array.Empty<IRawElementProviderSimple>();
            IRawElementProviderSimple[] nouveaux = nouvelIndex >= 0
                ? FournisseurItemUIA(nouvelIndex)
                : Array.Empty<IRawElementProviderSimple>();
            UiaHelper.LeverProprieteConnecteeUia(this, SelectionPatternIdentifiers.SelectionProperty, anciens, nouveaux);
            if (ancienIndex >= 0 && ancienIndex != nouvelIndex)
                PeerItemUIA(ancienIndex).LeverIsSelectedUIA(false);
            if (nouvelIndex >= 0 && ancienIndex != nouvelIndex)
                PeerItemUIA(nouvelIndex).LeverIsSelectedUIA(true);
            // Enfants délégués frais après navigation
            // (VAL-65, option B) : la sélection déplace la
            // réalisation (défilement) ; les caches
            // d'enfants des deux peers reliront leurs
            // conteneurs à la prochaine lecture d'arbre.
            // Garde conteneur réalisé (lot 262, P3 rapport
            // coûts) : liste fermée / conteneur non
            // réalisé, le peer d'item n'a aucun enfant
            // délégué à rafraîchir — le Reset inconditionnel
            // levait un ChildrenInvalidated par item (les
            // 2 signaux de structure des segments sélection
            // SEC-39), relecture client en pure perte.
            // Conteneur réalisé (liste ouverte) :
            // comportement inchangé.
            if (ancienIndex >= 0 && Controle.ConteneurItemUIA(ancienIndex) != null)
                PeerItemUIA(ancienIndex).ResetChildrenCache();
            if (nouvelIndex >= 0 && nouvelIndex != ancienIndex
                && Controle.ConteneurItemUIA(nouvelIndex) != null)
                PeerItemUIA(nouvelIndex).ResetChildrenCache();
        }
        catch
        {
            // Un événement UIA ne doit jamais faire échouer
            // la synchronisation de sélection (TPL-05).
        }
    }

    /// <inheritdoc/>
    public bool CanSelectMultiple => false;

    /// <inheritdoc/>
    public bool IsSelectionRequired => false;

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetSelection()
    {
        // Un seul fournisseur Selection visible, liste
        // fermée comme ouverte (VAL-65, option B) : le peer
        // virtuel par index, même identité que les enfants
        // directs de l'arbre et que les événements de
        // sélection (LeverChangementSelectionUIA).
        int index = Controle.SelectedIndex;
        if (index < 0 || Controle.ItemUIA(index) == null)
            return Array.Empty<IRawElementProviderSimple>();
        // Jamais [null] (UIA-06) : fournisseur connecté.
        return FournisseurItemUIA(index);
    }

    // Motif ItemContainer :
    // le ComboBox natif (SelectorAutomationPeer) l'offre
    // liste fermée — sans lui, FindItemByProperty était
    // impossible fermé et les clients devaient énumérer
    // l'arbre. Même sémantique que ChercherItem (parité
    // base : propriétés Name/AutomationId/ControlType/
    // IsSelected, doublons égaux sautés, pagination par
    // première occurrence égale), sur les indices
    // visibles du cache gardé.
    /// <inheritdoc/>
    public IRawElementProviderSimple? FindItemByProperty(
        IRawElementProviderSimple? startAfter, int propertyId, object? value)
    {
        if (propertyId != 0
            && propertyId != AutomationElementIdentifiers.NameProperty.Id
            && propertyId != AutomationElementIdentifiers.AutomationIdProperty.Id
            && propertyId != AutomationElementIdentifiers.ControlTypeProperty.Id
            && propertyId != SelectionItemPatternIdentifiers.IsSelectedProperty.Id)
            throw new ArgumentException(
                "Propriété non prise en charge par FindItemByProperty.", nameof(propertyId));

        // SEC lot C+D (UIA-06) : ExposeItemsToAutomationWhenClosed
        // = false + liste fermée = FindItemByProperty ne
        // cherche plus (avant : l'opt-out ne fermait que
        // GetChildren, la recherche énumérait tous les items
        // non affichés). GetSelection reste : l'item choisi
        // est affiché dans le champ. CASSE nommée : un client
        // UIA doit ouvrir la liste pour chercher quand
        // l'opt-out est posé.
        if (!ComboBoxCustom.ItemsExposesUIA(
                Controle.ExposeItemsToAutomationWhenClosed,
                Controle.IsDropDownOpen))
            return null;

        IReadOnlyList<int> visibles = Controle.IndicesVisiblesUIA();
        int depart = 0;
        if (startAfter != null)
        {
            if (PeerFromProvider(startAfter) is not ComboBoxItemCustomAutomationPeer apres)
                return null;
            int indexApres = apres.IndexUIA;
            if (indexApres < 0) return null;
            // Première occurrence de l'item de départ,
            // calculée à la demande (optimisation 151 :
            // même différé-au-match que ChercherItem).
            int seuil = Controle.IndexEgaliteUIA(indexApres);
            depart = -1;
            for (int v = 0; v < visibles.Count; v++)
            {
                if (visibles[v] > seuil) { depart = v; break; }
            }
            if (depart < 0) return null;
        }

        // Doublons égaux : première occurrence exigée au
        // match seulement (optimisation 151, parité base :
        // IndexOf payé sur match, jamais sur recherche
        // sans résultat ; peer créé par candidat avant le
        // contrôle, comme la base).
        for (int v = depart; v < visibles.Count; v++)
        {
            int index = visibles[v];
            ComboBoxItemCustomAutomationPeer peer = PeerItemUIA(index);
            if (propertyId == 0)
            {
                if (Controle.IndexEgaliteUIA(index) == index)
                    return UiaHelper.FournisseurConnecte(peer, this, ProviderFromPeer, () => GetChildren());
                continue;
            }
            object? valeurActuelle;
            try
            {
                valeurActuelle =
                    propertyId == AutomationElementIdentifiers.NameProperty.Id ? peer.GetName()
                    : propertyId == AutomationElementIdentifiers.AutomationIdProperty.Id ? peer.GetAutomationId()
                    : propertyId == AutomationElementIdentifiers.ControlTypeProperty.Id ? (int)peer.GetAutomationControlType()
                    : (peer.GetPattern(PatternInterface.SelectionItem) as ISelectionItemProvider)?.IsSelected;
            }
            catch
            {
                if (propertyId != AutomationElementIdentifiers.NameProperty.Id
                    && propertyId != AutomationElementIdentifiers.AutomationIdProperty.Id)
                    continue;
                valeurActuelle = string.Empty;
            }
            if (propertyId == AutomationElementIdentifiers.NameProperty.Id
                || propertyId == AutomationElementIdentifiers.AutomationIdProperty.Id)
            {
                if (value is not string cherche) continue;
                string actuel = valeurActuelle as string ?? string.Empty;
                if (string.Equals(actuel, cherche, StringComparison.Ordinal)
                    && Controle.IndexEgaliteUIA(index) == index)
                    return UiaHelper.FournisseurConnecte(peer, this, ProviderFromPeer, () => GetChildren());
                continue;
            }
            if (value == null || valeurActuelle == null)
            {
                if (value == null && valeurActuelle == null
                    && Controle.IndexEgaliteUIA(index) == index)
                    return UiaHelper.FournisseurConnecte(peer, this, ProviderFromPeer, () => GetChildren());
                continue;
            }
            bool egal;
            try { egal = value.Equals(valeurActuelle); }
            catch { egal = false; }
            if (egal && Controle.IndexEgaliteUIA(index) == index)
                return UiaHelper.FournisseurConnecte(peer, this, ProviderFromPeer, () => GetChildren());
        }
        return null;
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
        string aide;
        try { aide = base.GetHelpTextCore(); }
        catch { aide = AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
        // Message de validation (ValidationState) : sans aide
        // posée par l'app, le message effectif est l'aide utile
        // pour un lecteur d'écran (canal HelpText, ItemStatus
        // reste au badge). Lecture gardée : un peer ne lève
        // jamais (TPL-05).
        if (string.IsNullOrEmpty(aide) && Owner is ComboBoxCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        ComboBoxCustom.DiagMarchesGetChildrenUIA++;
        // Enfants : le champ d'édition en mode éditable (précédent
        // ComboBoxAutomationPeer.GetChildrenCore, qui insère le
        // TextBox avant les items de base), puis les peers d'items
        // virtuels directs — liste fermée comme ouverte, comme les
        // ItemAutomationPeer du Selector de base (le ComboBox natif
        // n'expose aucun nœud List : ses items sont les enfants
        // directs du peer ComboBox). Un seul fournisseur Selection
        // visible (ce peer), une seule identité par item dans les
        // deux états : GetSelection, FindItemByProperty et les
        // événements de sélection rendent ces mêmes peers. La liste
        // interne reste hors arbre ; ses conteneurs réalisés
        // délèguent leurs enfants et leurs événements aux peers
        // virtuels (EnfantsConteneurUIA, BrancherWrappersItemsUIA).
        // Opt-in ExposeItemsToAutomationWhenClosed = faux,
        // liste fermée : aucun peer d'item exposé (le champ
        // d'édition reste en mode éditable — c'est l'arrêt de
        // frappe, pas un item). Sortie avant
        // IndicesVisiblesUIA : même la carte des indices
        // visibles (O(n) au changement de version) ne doit pas
        // se payer à chaque marche client, c'est tout le but
        // de l'opt-in sur une grosse liste. Les peers d'items
        // déjà créés (sélection, FindItemByProperty, client qui
        // en détient un) restent fonctionnels hors arbre :
        // GetSelection et les événements de sélection rendent
        // toujours le peer de l'item choisi, connecté par
        // TrySetParentInfo à sa création. Liste ouverte ou
        // défaut : chemin complet ci-dessous, inchangé.
        if (!ComboBoxCustom.ItemsExposesUIA(
                Controle.ExposeItemsToAutomationWhenClosed,
                Controle.IsDropDownOpen))
        {
            var enfantsFerme = new List<AutomationPeer>(1);
            if (Controle.IsEditable)
                UiaHelper.AjouterEnfantGarde(enfantsFerme, Controle.PartieEditionUIA);
            _enfantsMaterialises = true;
            BrancherBoutonChampUIA();
            ComboBoxCustom.DiagEnfantsMaterialisesUIA += enfantsFerme.Count;
            return enfantsFerme;
        }
        // Capacité posée d'avance (optimisation SEC-39,
        // 2026-12-14) : le compte visible est connu par
        // le cache d'indices, la liste d'enfants ne
        // recopiera pas son tableau à chaque doublement
        // pendant la marche client (100 001 enfants).
        IReadOnlyList<int> indicesVisibles = Controle.IndicesVisiblesUIA();
        var enfants = new List<AutomationPeer>(indicesVisibles.Count + 1);
        // Créations de peers gardées : GetChildrenCore tourne
        // pendant UpdateSubtree sans filet d'exception.
        if (Controle.IsEditable)
            UiaHelper.AjouterEnfantGarde(enfants, Controle.PartieEditionUIA);
        foreach (int index in indicesVisibles)
            enfants.Add(PeerItemUIA(index));
        // Branchement des wrappers réalisés sur les peers
        // virtuels (VAL-65, option B) : les événements de
        // focus des conteneurs ouverts partent des peers
        // présents dans l'arbre.
        Controle.BrancherWrappersItemsUIA(this);
        // Bouton du champ : en mode non éditable, c'est l'arrêt Tab
        // — ses événements de focus partaient de son peer propre,
        // anonyme et sans valeur, au lieu de ce peer (nom + Value +
        // Selection). EventsSource le rattache ici, comme le bouton
        // d'en-tête de l'Expander ; le bouton n'est pas ajouté aux
        // enfants (les items virtuels portent déjà la navigation,
        // précédent ComboBoxAutomationPeer).
        _enfantsMaterialises = true;
        BrancherBoutonChampUIA();
        ComboBoxCustom.DiagEnfantsMaterialisesUIA += enfants.Count;
        return enfants;
    }

    // Bouton du champ rattaché à ce peer (EventsSource) :
    // partagé par le chemin complet et le chemin opt-in
    // liste fermée de GetChildrenCore — en mode non
    // éditable, c'est l'arrêt Tab et ses événements de focus
    // doivent porter ce peer (nom + Value + Selection), que
    // les items soient exposés ou non.
    private void BrancherBoutonChampUIA()
    {
        if (Controle.PartieBoutonChampUIA is UIElement boutonChamp)
        {
            try
            {
                if (UIElementAutomationPeer.CreatePeerForElement(boutonChamp) is AutomationPeer peerBouton)
                    peerBouton.EventsSource = this;
            }
            catch
            {
                // Branchement au mieux : le focus reste
                // lisible sur le bouton lui-même.
            }
        }
    }

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore()
        // Le focus vit dans le champ d'édition ou la liste :
        // le composite est focalisé quand une partie l'est.
        => Controle.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    protected override void SetFocusCore()
    {
        // Précédent ComboBoxAutomationPeer.SetFocusCore :
        // en mode éditable, le focus va au champ d'édition
        // (c'est lui qui reçoit la frappe) ; sinon au
        // contrôle. UiaHelper.FocaliserCible : désactivé =
        // ElementNotEnabledException, échec réel =
        // InvalidOperationException.
        FrameworkElement cible = Controle.IsEditable && Controle.PartieEditionUIA is FrameworkElement edition
            ? edition : Controle;
        UiaHelper.FocaliserCible(Controle, cible);
    }

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => Controle.IsDropDownOpen
        ? ExpandCollapseState.Expanded
        : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public void Expand()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        // SetCurrentValue (audit 2026-12-05, précédent
        // ComboBoxAutomationPeer) : le wrapper CLR pose en
        // SetValue et détruisait un Binding sur
        // IsDropDownOpen dès qu'un client UIA ouvrait la
        // liste (RA2.5).
        Controle.SetCurrentValue(ComboBoxCustom.IsDropDownOpenProperty, true);
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.SetCurrentValue(ComboBoxCustom.IsDropDownOpenProperty, false);
    }

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled;

    /// <inheritdoc/>
    public string Value => Controle.TexteValeurUIA();

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        // ArgumentNullException (audit 2026-12-05, précédent
        // ComboBoxAutomationPeer.SetValue) : null vidait la
        // sélection en silence au lieu de signaler l'erreur
        // d'appel du client.
        Compat.ThrowIfNull(value);
        if (!Controle.EssayerSelectionnerTexteUIA(value))
            throw new ArgumentException("Aucun élément ne porte ce texte.", nameof(value));
    }
}

/// <summary>
/// Peer UIA d'un item de <see cref="ComboBoxCustom"/>
/// (audit UIA 2026-12-05, équipe D ; enfant direct liste
/// fermée comme ouverte, VAL-65 option B) : SelectionItem +
/// Invoke + ScrollItem sur un item de données (même rôle
/// que ListBoxItemAutomationPeer pour le ComboBox de
/// base ; les enfants du conteneur réalisé sont délégués,
/// comme le wrapper natif). Le peer est virtuel : il
/// retient la référence de l'item et son index connu, et
/// re-résout l'index par référence à chaque appel — un
/// item retiré de la source rend le peer périmé
/// (IsSelected faux, Select/Invoke refusés) au lieu de
/// sélectionner un autre item par accident. Le nom vient
/// de la résolution gardée ResoudreTexteAffiche (via
/// TexteItemUIA) : aucun getter/ToString d'hôte ne peut
/// faire lever le peer (TPL-05). Select sélectionne sans
/// fermer ; Invoke sélectionne, ferme et rend le focus au
/// champ, comme le clic souris.
/// </summary>
public class ComboBoxItemCustomAutomationPeer : AutomationPeer, ISelectionItemProvider, IInvokeProvider, IScrollItemProvider
{
    private readonly ComboBoxCustom _owner;
    private readonly ComboBoxCustomAutomationPeer _peerParent;
    private int _indexConnu;
    // Occurrence de référence de l'item : constante pour ce peer
    // (il occupe le slot (item, occurrence) de la carte du
    // parent) ; la résolution d'index la valide au lieu de
    // retomber sur la première occurrence.
    private readonly int _occurrence;

    internal ComboBoxItemCustomAutomationPeer(ComboBoxCustom owner, ComboBoxCustomAutomationPeer peerParent, object? item, int index, int occurrence)
    {
        _owner = owner;
        _peerParent = peerParent;
        ItemRef = item;
        _indexConnu = index;
        _occurrence = occurrence;
    }

    internal object? ItemRef { get; }

    // Index mémoïsé (UIA-13, préparation 2026-12-09) :
    // après un décalage de collection, le balayage de
    // repli de IndexItemUIA rendait le même index à
    // chaque lecture du peer — le résultat est
    // mémorisé et les lectures suivantes repassent
    // par la voie rapide O(1). Sémantique inchangée :
    // même index rendu, un item disparu rend
    // toujours -1 sans toucher au mémo.
    private int Index
    {
        get
        {
            int index = _owner.IndexItemUIA(ItemRef, _occurrence, _indexConnu);
            if (index >= 0) _indexConnu = index;
            return index;
        }
    }

    internal void MajIndexConnu(int index) => _indexConnu = index;

    internal int IndexUIA => Index;

    internal void LeverIsSelectedUIA(bool selectionne)
        => UiaHelper.LeverProprieteConnecteeUia(this, 
            SelectionItemPatternIdentifiers.IsSelectedProperty, !selectionne, selectionne);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "ComboBoxItemCustom";

    /// <inheritdoc/>
    protected override string GetLocalizedControlTypeCore() => "list item";

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        int index = Index;
        return index < 0 ? string.Empty : _owner.NomItemUIA(index);
    }

    // Position/taille dans l'ensemble (UIA-13, round 5) :
    // AutomationPeer rend -1 par défaut ; le peer virtuel
    // connaît son index — position parmi les items visibles
    // (même énumération que GetChildrenCore du parent),
    // -1 si l'item a disparu ou est filtré.
#if !NETFRAMEWORK
    /// <inheritdoc/>
    protected override int GetPositionInSetCore()
    {
        int index = Index;
        if (index < 0) return -1;
        // O(1) par le tableau de positions caché
        // (résiduels 2026-12-06) : avant, copie de la
        // liste + IndexOf en O(n) par item lu.
        return _owner.PositionVisibleUIA(index);
    }
#endif

#if !NETFRAMEWORK
    /// <inheritdoc/>
    protected override int GetSizeOfSetCore()
    {
        int index = Index;
        if (index < 0) return -1;
        return _owner.PositionVisibleUIA(index) < 0 ? -1 : _owner.NombreVisiblesUIA();
    }
#endif

    /// <inheritdoc/>
    protected override string GetHelpTextCore() => string.Empty;

    /// <inheritdoc/>
    protected override string GetItemTypeCore() => string.Empty;

    /// <inheritdoc/>
    protected override string GetItemStatusCore() => string.Empty;

    /// <inheritdoc/>
    protected override string GetAutomationIdCore() => string.Empty;

    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore() => string.Empty;

    /// <inheritdoc/>
    protected override string GetAccessKeyCore() => _owner.CleAccesItemUIA(Index);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() => AutomationOrientation.None;

    /// <inheritdoc/>
    protected override bool IsEnabledCore() => _owner.IsEnabled && _owner.EstSelectionnableUIA(Index);

    /// <inheritdoc/>
    protected override bool IsRequiredForFormCore() => false;

    // Enfants du conteneur réalisé (VAL-65, option B) :
    // délégation au peer du conteneur, comme
    // ItemAutomationPeer de base délègue à son wrapper —
    // le contenu d'un ItemTemplate riche reste atteignable
    // liste ouverte. Non réalisé : aucun enfant.
    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        int index = Index;
        return index < 0 ? new List<AutomationPeer>() : _owner.EnfantsConteneurUIA(index);
    }

    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore() => null!;

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore()
    {
        int index = Index;
        UIElement? conteneur = index < 0 ? null : _owner.ConteneurItemUIA(index);
        if (conteneur == null) return Rect.Empty;
        try
        {
            return UIElementAutomationPeer.CreatePeerForElement(conteneur)?.GetBoundingRectangle()
                   ?? Rect.Empty;
        }
        catch { return Rect.Empty; }
    }

    /// <inheritdoc/>
    protected override Point GetClickablePointCore()
    {
        Rect rect = GetBoundingRectangleCore();
        return rect.IsEmpty
            ? new Point(double.NaN, double.NaN)
            : new Point(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
    }

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => true;

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore() => IsEnabledCore() && _owner.IsVisible;

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => IsSelected && _owner.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    protected override bool IsOffscreenCore()
    {
        int index = Index;
        return !_owner.IsDropDownOpen || index < 0 || _owner.ConteneurItemUIA(index) == null;
    }

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => false;

    /// <inheritdoc/>
    protected override void SetFocusCore() => Select();

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.SelectionItem
            || patternInterface == PatternInterface.Invoke
            || patternInterface == PatternInterface.ScrollItem)
            return this;
        // AutomationPeer.GetPattern est abstrait (pas d'implémentation
        // de base à déléguer) : motif non géré -> null.
        return null;
    }

    // ISelectionItemProvider
    /// <inheritdoc/>
    public bool IsSelected
    {
        get
        {
            int index = Index;
            return index >= 0 && _owner.SelectedIndex == index;
        }
    }

    /// <inheritdoc/>
    // Conteneur connecté (UIA-06) : ProviderFromPeer rend
    // null tant que le peer du ComboBox n'est pas connecté
    // à l'arbre ; hors arbre, ElementNotAvailable plutôt
    // qu'un null qui casse le client.
    public IRawElementProviderSimple SelectionContainer =>
        UiaHelper.FournisseurConnecte(_peerParent, _peerParent, ProviderFromPeer, () => _peerParent.GetChildren())
        ?? throw new ElementNotAvailableException();

    /// <inheritdoc/>
    public void Select()
    {
        int index = Index;
        if (index < 0) throw new InvalidOperationException("ComboBoxCustom item no longer exists.");
        // Item non sélectionnable (VAL-65) : UIA refuse
        // comme le clic et la molette (ElementNotEnabled).
        if (!_owner.IsEnabled || !_owner.EstSelectionnableUIA(index))
            throw new ElementNotEnabledException();
        _owner.Focus();
        _owner.SelectionnerIndexUIA(index, fermer: false);
    }

    /// <inheritdoc/>
    public void AddToSelection() => Select();

    /// <inheritdoc/>
    public void RemoveFromSelection()
    {
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        if (IsSelected) _owner.SelectionnerIndexUIA(-1, fermer: false);
    }

    // IInvokeProvider
    /// <inheritdoc/>
    public void Invoke()
    {
        int index = Index;
        if (index < 0) throw new InvalidOperationException("ComboBoxCustom item no longer exists.");
        if (!_owner.IsEnabled || !_owner.EstSelectionnableUIA(index))
            throw new ElementNotEnabledException();
        _owner.SelectionnerIndexUIA(index, fermer: true);
    }

    // IScrollItemProvider
    /// <inheritdoc/>
    public void ScrollIntoView()
    {
        int index = Index;
        if (index < 0) throw new InvalidOperationException("ComboBoxCustom item no longer exists.");
        _owner.DefilerVersIndexUIA(index);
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
