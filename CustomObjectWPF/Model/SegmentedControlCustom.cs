// CustomObjectWPF — SegmentedControlCustom

using Microsoft.Win32;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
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
/// IMAGES : un segment peut afficher une image au lieu du
/// texte (ou les deux) — comme un bouton classique, ex. : les
/// icônes d'un Répertoire. Deux façons, au choix : (1) un item qui
/// EST une ImageSource (ex. : un BitmapImage) s'affiche en image ;
/// (2) un SegmentedItem { Text, Image } affiche l'image et/ou le
/// texte côte à côte (image à gauche, texte à droite). Les chaînes
/// restent du texte (pas de breaking change : « Jour » affiche
/// toujours « Jour »). La taille des images se règle avec ImageSize
/// (20 par défaut, boîte carrée, proportions gardées), l'écart
/// image/texte avec ImageSpacing (8 par défaut).
/// SEGMENTS TRADUISIBLES : SegmentedItem est un
/// DependencyObject, Text et Image sont des DependencyProperty :
/// Text="{DynamicResource cle}" suit la langue en direct (le visuel
/// du segment est lié à la DP de l'item, aucun rebuild à la bascule),
/// et un Binding sur Text/Image marche aussi. Un contrôle segmenté
/// a toujours un segment actif quand il a des items (SelectedIndex
/// vaut 0 par défaut, borné à [0, nombre - 1] ; -1 seulement quand
/// la liste est vide) — comme un TabControl.
/// BADGE : BadgeText / BadgePosition / BadgeBackground /
/// BadgeForeground posent une pastille sur le coin du groupe
/// (contrat v38, comme le Néon — rendu factorisé dans BadgeHelper).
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
/// La demande n'est pas perdue : SelectedIndex est borné par
/// coercition (CoerceSelectedIndex) — tant que la liste est vide, la
/// valeur effective vaut -1 mais la valeur de base demandée (1) est
/// retenue par le moteur de propriétés, et RebuildItems re-coerce dès
/// que les items arrivent : la demande s'applique alors. De même,
/// SelectedItem posé en code avant ItemsSource est résolu quand
/// ItemsSource arrive (RebuildItems le résout en premier, avant
/// l'index). Un SelectedItem qui n'existe pas dans la liste, une fois
/// les items connus, ne change pas la sélection : l'index borné
/// décide (le segment à la même position reste actif) — avec des
/// items, il y a toujours un segment actif (v56, comme un
/// TabControl). SelectedItem ne vaut null (et SelectedIndex -1) que
/// quand la liste est vide.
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
/// Le badge suit le même contrat que le Néon : DPs sur le contrôle,
/// rendu factorisé dans BadgeHelper (Common.cs).
/// </summary>

/// <summary>
/// Un segment avec image et/ou texte : la façon la plus simple de
/// mettre une image dans un SegmentedControlCustom.
///   &lt;custom:SegmentedItem Text="Jour" Image="Images/jour.png" /&gt;
///   &lt;custom:SegmentedItem Image="Images/mois.png" /&gt;  (image seule)
///   &lt;custom:SegmentedItem Text="Mois" /&gt;              (texte seul)
/// En code : new SegmentedItem("Jour", new BitmapImage(new Uri(...))).
/// Image est une ImageSource : en XAML, un chemin se convertit tout
/// seul (le convertisseur intégré d'ImageSource) ; en code, un
/// BitmapImage, un DrawingImage… Text vide ou null = pas de texte.
///
/// TRADUISIBLE : SegmentedItem est un DependencyObject et Text
/// / Image sont des DependencyProperty — {DynamicResource} et
/// {Binding} marchent donc dessus, ce qui était impossible avant
/// (DynamicResource exige une DP d'un DependencyObject) :
///   &lt;custom:SegmentedItem Text="{DynamicResource seg_jour}" /&gt;
/// Le visuel du segment est lié (Binding) à la DP de l'item : quand
/// la ressource bascule (changement de langue) ou que le Binding
/// change, le texte / l'image du segment suit en direct, sans
/// reconstruire les segments ni toucher à la sélection. Le contrôle
/// pose chaque SegmentedItem comme enfant logique : la recherche de
/// ressource remonte alors par le contrôle (dictionnaires de la
/// fenêtre, pas seulement ceux de l'Application).
/// C'est une donnée, pas un Control : chaque reconstruction des
/// segments recrée un nouvel élément Image lié à la DP Image, donc
/// aucun problème de parent visuel. DisplayMemberPath ne s'applique
/// pas à SegmentedItem (son Text est direct) ni aux ImageSource —
/// il ne sert que pour les autres objets.
/// </summary>
public class SegmentedItem : DependencyObject
{
    /// <summary>
    /// Le texte du segment. Défaut : null = pas de texte (vide = pas
    /// de texte non plus). DependencyProperty : traduisible par
    /// ressource — Text="{DynamicResource cle}" suit la bascule de
    /// langue en direct — et bindable.
    /// </summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(SegmentedItem),
            new PropertyMetadata(null));

    /// <summary>
    /// L'image du segment. Défaut : null = pas d'image.
    /// DependencyProperty : Image="{DynamicResource cle}" ou un
    /// Binding suit en direct (ex. : une icône par langue).
    /// </summary>
    public static readonly DependencyProperty ImageProperty =
        DependencyProperty.Register(
            nameof(Image),
            typeof(ImageSource),
            typeof(SegmentedItem),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ImageProperty)));

    /// <summary>SegmentedItem().</summary>
    public SegmentedItem()
    {
    }

    /// <summary>SegmentedItem(string?, ImageSource?).</summary>
    public SegmentedItem(string? text, ImageSource? image)
    {
        Text = text;
        Image = image;
    }

    /// <summary>Le texte du segment (null ou vide = pas de texte).</summary>
    [Category("Données")]
    [Description("Le texte du segment (null ou vide = pas de texte).")]
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>L'image du segment (null = pas d'image).</summary>
    [Category("Comportement")]
    [Description("L'image du segment (null = pas d'image).")]
    public ImageSource? Image
    {
        get => (ImageSource?)GetValue(ImageProperty);
        set => SetValue(ImageProperty, value);
    }

    /// <summary>ToString().</summary>
    public override string ToString() => Text ?? string.Empty;
}

/// <summary>
/// Contrôle segmenté (choix exclusif parmi des segments). Les
/// segments sont générés en code dans PART_SegmentsPanel
/// (RebuildSegments : leur nombre dépend des items) — patron
/// panneau hôte, comme le RichTextBox du lot 1.
/// Template en XAML (Model/SegmentedControlCustom.xaml,
/// fusionné par Themes/Generic.xaml, v59) : les parties
/// nommées PART_... sont le contrat du template (voir
/// [TemplatePart] ci-dessous).
/// </summary>
[ContentProperty(nameof(Items))]
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GroupBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_SegmentsPanel", Type = typeof(Grid))]
public class SegmentedControlCustom : Control
{

    // Le template vit en XAML
    // (Model/SegmentedControlCustom.xaml, fusionné par
    // Themes/Generic.xaml). DefaultStyleKey pointe sur
    // SegmentedControlCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static SegmentedControlCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SegmentedControlCustom),
            new FrameworkPropertyMetadata(typeof(SegmentedControlCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(SegmentedControlCustom));
    }
    #region Dependency Properties

    /// <summary>
    /// La liste des segments : un tableau, une List, une
    /// ObservableCollection… chaque élément devient un segment (chaîne
    /// ou objet — avec DisplayMemberPath, on choisit la propriété à
    /// afficher). Défaut : null = on utilise Items (les enfants XAML).
    /// Changer la liste reconstruit les segments ; si l'élément choisi
    /// n'y est plus, l'index borné décide (SelectedIndex borné à
    /// [0, nombre - 1], v56 : le segment à la même position devient
    /// actif) et l'événement SelectionChanged est levé. Vider la
    /// liste remet SelectedItem à null et SelectedIndex à -1 (avec
    /// l'événement).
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
    /// L'élément choisi (null seulement quand la liste est vide, v56 :
    /// avec des items, un segment est toujours actif). Bindable dans
    /// les deux sens. Poser un élément qui n'est pas dans la liste ne
    /// change pas la sélection (une fois les items connus) :
    /// SelectedItem revient sur l'item actif, sans événement. Posé
    /// avant les items (XAML, RA6.1), il est résolu quand ils
    /// arrivent.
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
    /// L'index du segment choisi (0 = le premier). Défaut : 0 = le
    /// premier segment est actif dès le démarrage (v56 — avant, -1 :
    /// aucun segment actif tant que le code ne posait pas l'index).
    /// Bindable dans les deux sens. Borné par coercition
    /// (CoerceSelectedIndex) : [0, nombre de segments - 1] quand il y
    /// a des items — poser -1 ou un index trop grand donne le segment
    /// borné, jamais « aucun » — et -1 seulement quand la liste est
    /// vide. La coercition retient la valeur demandée pendant que la
    /// liste est vide (SelectedIndex="1" en XAML, lu avant les
    /// enfants, RA6.1) et l'applique quand les items arrivent.
    /// </summary>
    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(
            nameof(SelectedIndex),
            typeof(int),
            typeof(SegmentedControlCustom),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedIndexChanged,
                CoerceSelectedIndex));

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControlCustom control) control.OnSelectedIndexChangedInternal((int)e.NewValue);
    }

    // Borne l'index (v56, même patron que PaginationCustom /
    // NumericUpDownCustom : la coercition borne la valeur effective
    // sans détruire le Binding TwoWay). Liste vide : -1 effectif,
    // mais la valeur de base demandée est retenue par le moteur de
    // propriétés — RebuildItems rappelle CoerceValue quand les items
    // arrivent et la demande (ex. SelectedIndex="1" en XAML) prend
    // effet. Avec des items : [0, nombre - 1], donc toujours un
    // segment actif, comme un TabControl.
    private static object CoerceSelectedIndex(DependencyObject d, object baseValue)
    {
        if (d is not SegmentedControlCustom control) return baseValue;
        int index = (int)baseValue;
        int count = control._items.Count;
        if (count == 0) return -1;
        return Compat.Borner(index, 0, count - 1);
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
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => SelectedBackgroundProperty)));

    /// <summary>
    /// Texte du segment actif. Défaut : null = noir, via
    /// FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty SelectedForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedForeground),
            typeof(Brush),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => SelectedForegroundProperty)));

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
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => HoverBackgroundProperty)));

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
            new PropertyMetadata(new CornerRadius(10), OnLayoutChanged, CoerceCornerRadius));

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
            new PropertyMetadata(0.0, OnLayoutChanged, CoerceSegmentSpacing));

    // Coercition (re-vérification cycle de vie/hostiles
    // 2026-12-06) : même repli que la consommation
    // (RebuildSegments : non fini -> 0, négatif -> 0),
    // plafond layout en plus.
    private static object CoerceSegmentSpacing(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 0.0);
    }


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

    // Gardes géométriques (audit exhaustif 2026-12-05, même motif
    // que SliderCustom/RangeSliderCustom, RA5.8) : un rayon non
    // fini donnait une géométrie NaN sur les Border des segments ;
    // ImageSize / ImageSpacing non finis ou négatifs (binding
    // depuis des données) donnaient une taille d'image illisible
    // et une marge NaN (Thickness refuse NaN : le binding de
    // marge échouait en silence). Non fini -> défaut, négatif -> 0.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
    {
        return Compat.EstFini(rayon) ? Compat.Borner(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;
    }

    private static object CoerceImageSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 20.0);
    }

    private static object CoerceImageSpacing(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 8.0);
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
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

    /// <summary>
    /// Taille (largeur et hauteur, en px) des images des segments.
    /// Défaut : 20 — tient dans la hauteur de base (32) avec le
    /// Padding vertical (6 + 6). L'image est affichée en Stretch
    /// Uniform dans cette boîte carrée : ses proportions sont
    /// gardées. 0 ou moins = image invisible (borné à 0, pas
    /// d'exception). Ne touche que les segments avec une image.
    /// </summary>
    public static readonly DependencyProperty ImageSizeProperty =
        DependencyProperty.Register(
            nameof(ImageSize),
            typeof(double),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(20.0, OnLayoutChanged, CoerceImageSize));

    /// <summary>
    /// Écart horizontal entre l'image et le texte, en px, quand un
    /// segment a les deux. Défaut : 8 (les segments sont compacts —
    /// Padding 12 — donc moins que l'IconSpacing 16 du ButtonCustom,
    /// c'est voulu, RA5.8). Sans effet sur les segments image seule
    /// ou texte seul.
    /// </summary>
    public static readonly DependencyProperty ImageSpacingProperty =
        DependencyProperty.Register(
            nameof(ImageSpacing),
            typeof(double),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(8.0, OnLayoutChanged, CoerceImageSpacing));

    /// <summary>
    /// Texte de la pastille (contrat badge v38, comme le Néon).
    /// Défaut : null = pas de pastille. "" = point seul, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    /// <summary>
    /// Coin où se pose la pastille. Défaut : TopRight.
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgeChanged));

    /// <summary>
    /// Fond de la pastille. Défaut : null = rouge vif #FFE53935
    /// (retombée dans BadgeHelper, comme le badge de notification
    /// classique — lisible sur fond clair et sombre).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille. Défaut : null = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(SegmentedControlCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeChanged, CoerceBadgeBorderThickness));


    private static void OnBadgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControlCustom control)
        {
            control.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(control, e.OldValue as string, e.NewValue as string);
        }
    }

    // Garde géométrique (audit exhaustif 2026-12-05, même garde
    // que ListBoxCustom, RA5.8) : Border.BorderThickness refuse
    // les composantes négatives, NaN et infinies ; la valeur
    // effective est bornée par côté (non fini -> 0, sinon
    // [0, 10000]) au lieu de laisser un NaN relisible par l'app.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
    {
        Thickness t = (Thickness)baseValue;
        return new Thickness(
            CoteBordureSur(t.Left), CoteBordureSur(t.Top),
            CoteBordureSur(t.Right), CoteBordureSur(t.Bottom));
    }

    private static double CoteBordureSur(double valeur)
        => Compat.EstFini(valeur) ? Compat.Borner(valeur, 0.0, 10000.0) : 0.0;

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
    /// Depuis la v56, il se déclenche aussi une fois au chargement
    /// quand les items arrivent et que la sélection par défaut (le
    /// premier segment) prend effet : e.AddedItems[0] = le premier
    /// item. Une seule fois — la synchronisation index/élément passe
    /// par SetSelection, qui ne lève rien si rien n'a changé.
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

    /// <summary>La liste des segments : un tableau, une List, une ObservableCollection… chaque élément devient un segment (chaîne ou objet — avec DisplayMemberPath, on choisit la propriété à afficher).</summary>
    [Category("Données")]
    [Description("La liste des segments : un tableau, une List, une ObservableCollection… chaque élément devient un segment (chaîne ou objet — avec DisplayMemberPath, on choisit la propriété à afficher).")]
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>L'élément choisi (null seulement quand la liste est vide, v56 : avec des items, un segment est toujours actif).</summary>
    [Category("Données")]
    [Description("L'élément choisi (null seulement quand la liste est vide, v56 : avec des items, un segment est toujours actif).")]
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>L'index du segment choisi (0 = le premier).</summary>
    [Category("Données")]
    [Description("L'index du segment choisi (0 = le premier).")]
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <summary>La propriété à afficher pour chaque élément (comme ComboBoxCustom, RA2.3 : propriété de base de WPF, importante au fonctionnement).</summary>
    [Category("Données")]
    [Description("La propriété à afficher pour chaque élément (comme ComboBoxCustom, RA2.3 : propriété de base de WPF, importante au fonctionnement).")]
    public string? DisplayMemberPath
    {
        get => (string?)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    /// <summary>Fond du segment actif.</summary>
    [Category("Apparence")]
    [Description("Fond du segment actif.")]
    public Brush? SelectedBackground
    {
        get => (Brush?)GetValue(SelectedBackgroundProperty);
        set => SetValue(SelectedBackgroundProperty, value);
    }

    /// <summary>Texte du segment actif.</summary>
    [Category("Apparence")]
    [Description("Texte du segment actif.")]
    public Brush? SelectedForeground
    {
        get => (Brush?)GetValue(SelectedForegroundProperty);
        set => SetValue(SelectedForegroundProperty, value);
    }

    /// <summary>Fond d'un segment au survol (les segments non actifs seulement).</summary>
    [Category("Apparence")]
    [Description("Fond d'un segment au survol (les segments non actifs seulement).")]
    public Brush? HoverBackground
    {
        get => (Brush?)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>Coins arrondis du groupe (les coins EXTÉRIEURS seulement : les coins intérieurs des segments restent carrés quand ils sont collés).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du groupe (les coins EXTÉRIEURS seulement : les coins intérieurs des segments restent carrés quand ils sont collés).")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>L'espacement entre deux segments, en px.</summary>
    [Category("Disposition")]
    [Description("L'espacement entre deux segments, en px.")]
    public double SegmentSpacing
    {
        get => (double)GetValue(SegmentSpacingProperty);
        set => SetValue(SegmentSpacingProperty, value);
    }

    /// <summary>Le sens des segments : Horizontal (défaut, côte à côte) ou Vertical (empilés).</summary>
    [Category("Disposition")]
    [Description("Le sens des segments : Horizontal (défaut, côte à côte) ou Vertical (empilés).")]
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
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

    /// <summary>Rayon de flou du néon.</summary>
    [Category("Néon")]
    [Description("Rayon de flou du néon.")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>Taille (largeur et hauteur, en px) des images des segments.</summary>
    [Category("Disposition")]
    [Description("Taille (largeur et hauteur, en px) des images des segments.")]
    public double ImageSize
    {
        get => (double)GetValue(ImageSizeProperty);
        set => SetValue(ImageSizeProperty, value);
    }

    /// <summary>Écart horizontal entre l'image et le texte, en px, quand un segment a les deux.</summary>
    [Category("Disposition")]
    [Description("Écart horizontal entre l'image et le texte, en px, quand un segment a les deux.")]
    public double ImageSpacing
    {
        get => (double)GetValue(ImageSpacingProperty);
        set => SetValue(ImageSpacingProperty, value);
    }

    /// <summary>Texte de la pastille (contrat badge v38, comme le Néon).</summary>
    [Category("Badge")]
    [Description("Texte de la pastille (contrat badge v38, comme le Néon).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Coin où se pose la pastille.</summary>
    [Category("Badge")]
    [Description("Coin où se pose la pastille.")]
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

    #region Constructeur

    /// <summary>SegmentedControlCustom().</summary>
    public SegmentedControlCustom()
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
        _ = new ThemeBrushFallback(this, HoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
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
        // Lot 278 : couleurs reliées au thème par défaut, retombées
        // historiques sans thème ; valeur utilisateur toujours gagnante.
        _ = new ThemeBrushFallback(this, SelectedBackgroundProperty, ThemeManager.AccentKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
        _ = new ThemeBrushFallback(this, SelectedForegroundProperty, ThemeManager.AccentForegroundKey, Media.Brushes.Black);
        // Bordure grise par défaut + épaisseur 1 (RA5.7) : sans ça, le
        // groupe serait invisible (BorderBrush = null et
        // BorderThickness = 0 par défaut sur Control). Posés avec
        // SetCurrentValue pour qu'un Style ou un attribut en XAML
        // reprenne le dessus.
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        // Marge intérieure de chaque segment (le Padding hérité sert
        // ici, RA4.1 — pas de SegmentPadding propre) et hauteur de
        // base 32 (RA5.7). SetCurrentValue : un Style peut les poser.
        SetCurrentValue(PaddingProperty, new Thickness(12, 6, 12, 6));
        SetCurrentValue(MinHeightProperty, 32.0);

        Items = new ObservableCollection<object>();
        Items.CollectionChanged += OnItemsCollectionChanged;

        // Abonnement INCC lié à l'arbre (2026-12-05, fuite
        // prouvée) : l'abonnement direct à ItemsSource
        // observable n'était retiré qu'au changement de source
        // — une collection partagée retenait le contrôle
        // retiré. Désabonnement au Unloaded, réabonnement +
        // reconstruction au Loaded. (Items ci-dessus est notre
        // propre collection : abonnement interne, sans fuite.)
        Loaded += OnLoadedReabonnerSource;
        Unloaded += OnUnloadedDesabonnerSource;

        // SelectedIndex effectif à -1 tant qu'il n'y a aucun item
        // (la base 0 est retenue : dès que les items arrivent,
        // RebuildItems re-coerce et le premier segment s'active, v56).
        CoerceValue(SelectedIndexProperty);

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Items : liste effective + sélection

    // La liste effective : ItemsSource si elle est posée, sinon Items
    // (les enfants XAML). Reconstruite à chaque changement de source.
    private readonly List<object?> _items = new();

    // Les SegmentedItem posés comme enfants logiques du contrôle
    // : un enfant logique hérite du contexte du contrôle, donc
    // {DynamicResource} sur son Text / Image remonte par la
    // fenêtre (dictionnaires de langue au niveau fenêtre
    // compris) et suit les bascules. Sans ça, un item orphelin
    // ne verrait que les ressources de l'Application.
    // Synchronisés dans RebuildItems (retrait avant ajout,
    // RA6.3).
    private readonly HashSet<SegmentedItem> _itemsLogiques = new();

    private bool _isSyncing;

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // SEC lot C+D (THR-06) : Items est publique et
        // mutable par l'hôte ; une collection synchronisée
        // mutée en arrière-plan livrait ce handler hors
        // thread (DP + arbre touchés hors UI). Même renvoi
        // que le chemin ItemsSource.
        if (!Dispatcher.CheckAccess())
        {
            try { Dispatcher.BeginInvoke(new Action(() => OnItemsCollectionChanged(sender, e))); }
            catch (Exception) { /* Dispatcher en arrêt */ }
            return;
        }
        // Les enfants XAML ne comptent que si ItemsSource n'est pas posée.
        if (ItemsSource == null) RebuildItems();
    }

    // Abonnement INCC lié à l'arbre : la référence suit toujours
    // ItemsSource, l'abonnement direct (délégué fort collection
    // → contrôle) n'existe que pendant que le contrôle est dans
    // l'arbre.
    private INotifyCollectionChanged? _sourceObservable;
    private bool _sourceAbonnee;

    // Abonnement FAIBLE (triage run 0f2d321, VIE-16,
    // harmonisation RA5.8) : CollectionChangedEventManager
    // tient l'écouteur en référence faible — la collection
    // partagée ne retient plus le contrôle même si un
    // Unloaded est manqué. Désabonnement au Unloaded
    // conservé (reconstruction au Loaded inchangée).
    // Accesseurs hostiles gardés (repli : source non
    // observable, comme SuggestionFilterHelper).
    private void AbonnerSource()
    {
        if (_sourceObservable != null && !_sourceAbonnee)
        {
            try
            {
                System.Collections.Specialized.CollectionChangedEventManager.AddHandler(
                    _sourceObservable, OnItemsSourceCollectionChanged);
                _sourceAbonnee = true;
            }
            catch
            {
                // Nettoyage de l'entrée du manager (re-vérification
                // INCC faible, harmonisation RA5.8 avec
                // ComboBoxCustom) : StartListening lève avant
                // l'ajout de l'écouteur et laisse une entrée vide
                // empoisonnée dans la table du manager — sans
                // RemoveHandler, la source resterait muette pour
                // tout abonné ultérieur.
                try
                {
                    System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(
                        _sourceObservable, OnItemsSourceCollectionChanged);
                }
                catch { /* nettoyage hostile ignoré */ }
                _sourceObservable = null;
            }
        }
    }

    // Remove hostile du manager : abonnement faible
    // persistant (voir ComboBoxCustom) — ne pas empiler
    // un délégué par cycle, livraisons hors arbre
    // absorbées, reconstruction au Loaded.
    private bool _desabonnementEchoue;

    private void DesabonnerSource()
    {
        if (_sourceObservable != null && _sourceAbonnee)
        {
            try
            {
                System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(
                    _sourceObservable, OnItemsSourceCollectionChanged);
                _sourceAbonnee = false;
                _desabonnementEchoue = false;
            }
            catch { _desabonnementEchoue = true; }
        }
    }

    private void OnUnloadedDesabonnerSource(object sender, RoutedEventArgs e)
        => DesabonnerSource();

    private void OnLoadedReabonnerSource(object sender, RoutedEventArgs e)
    {
        if (_sourceAbonnee && !_desabonnementEchoue) return;
        // Re-dérivation (re-vérification INCC faible,
        // harmonisation RA5.8) : un abonnement hostile raté a
        // mis _sourceObservable à null — sans re-dérivation, la
        // reconstruction au Loaded était sautée. La
        // reconstruction a lieu pour toute source posée
        // (observable ou non : une List mutée hors arbre est
        // relue, coût borné au plafond de 100 segments) ; la
        // voie Items (enfants XAML) est déjà tenue à jour par
        // son abonnement interne permanent.
        _sourceObservable ??= ItemsSource as INotifyCollectionChanged;
        if (_sourceObservable != null) AbonnerSource();
        if (ItemsSource != null) RebuildItems();
    }

    private void OnItemsSourceChangedInternal(IEnumerable? oldSource, IEnumerable? newSource)
    {
        // Même collection reposée : garder l'abonnement tel quel au
        // lieu du cycle désabonner/réabonner (double livraison du
        // manager si un accesseur remove hostile lève). La
        // reconstruction ci-dessous garde la sémantique de reposée.
        INotifyCollectionChanged? nouvelleObservable = newSource as INotifyCollectionChanged;
        if (nouvelleObservable == null || !ReferenceEquals(nouvelleObservable, _sourceObservable))
        {
            DesabonnerSource();
            // R-12 : remove hostile sur l'ancienne source —
            // drapeaux remis à zéro pour la nouvelle (le
            // délégué coincé est ignoré par la garde
            // d'émetteur), sinon elle n'est jamais abonnée.
            if (_desabonnementEchoue)
            {
                _sourceAbonnee = false;
                _desabonnementEchoue = false;
            }
            _sourceObservable = nouvelleObservable;
        }
        // Abonnement dès la pose (famille TPL-10, 2026-12-06) :
        // même raison que ComboBox/TagBox — les mutations
        // détachées d'un contrôle jamais chargé doivent
        // reconstruire les segments. Unloaded désabonne
        // toujours (VIE-16 inchangé).
        AbonnerSource();
        RebuildItems();
    }

    private void OnItemsSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Renvoi sur le thread d'interface (re-vérification INCC
        // faible, harmonisation RA5.8 avec TagBoxCustom) : le
        // manager faible livre sur le thread émetteur ; une
        // collection synchronisée mutée en arrière-plan
        // reconstruisait les segments hors thread.
        if (!Dispatcher.CheckAccess())
        {
            try { Dispatcher.BeginInvoke(new Action(() => OnItemsSourceCollectionChanged(sender, e))); }
            catch (Exception) { /* Dispatcher en arrêt : rien à synchroniser */ }
            return;
        }
        // Abonnement persistant (Remove hostile) : hors
        // arbre, absorber (reconstruction au Loaded).
        if (_desabonnementEchoue && !IsLoaded) return;
        // Garde d'émetteur : un événement d'une ancienne source
        // (livraison fantôme du manager) ne reconstruit pas sur
        // la source actuelle. Émetteur null toléré. La double
        // livraison éventuelle (accesseur remove hostile) est
        // sans effet ici : RebuildItems reconstruit depuis la
        // source actuelle, de façon idempotente.
        if (sender != null && !ReferenceEquals(sender, ItemsSource)) return;
        RebuildItems();
    }

    // Scrutation hors arbre : désabonné hors arbre, _items ne
    // reflète pas les mutations de la source — une sélection
    // posée détachée sur un item ajouté hors arbre était rejetée
    // contre la liste périmée (repli sur l'ancien segment actif)
    // et perdue avant le Loaded. Reconstruction immédiate :
    // RebuildItems résout la sélection depuis les DP déjà posés,
    // un seul SelectionChanged, et le Loaded ultérieur ne
    // relèvera rien de plus.
    //
    // Pose d'index avalée par la coercition : SelectedIndex posé
    // détaché au-delà du compte périmé est borné par
    // CoerceSelectedIndex contre _items périmé — si la valeur
    // effective ne change pas, aucun callback ne part, la resync
    // ne roule pas, et au Loaded la résolution « SelectedItem
    // d'abord » écrasait la demande d'index pourtant retenue
    // dans la valeur de base du DP (CoerceValue venait de
    // l'appliquer). La dernière pose explicite gagne, comme un
    // Selector natif : _poseEnCours dit à RebuildItems quelle
    // pose vient d'arriver (index -> l'item suit l'index ; item
    // -> l'index suit l'item) ; sans pose en cours (Loaded,
    // mutation de collection), une demande d'index en attente se
    // reconnaît à l'augmentation de l'index effectif pendant le
    // CoerceValue de RebuildItems (la valeur de base dépassait
    // le compte périmé, le compte frais la laisse passer) — une
    // diminution (compte qui rétrécit) reste une mutation :
    // l'item gardé décide.
    private enum PoseSelection { Aucune, Index, Item }

    private PoseSelection _poseEnCours = PoseSelection.Aucune;

    // Vrai quand _items peut être périmé : désabonné hors
    // arbre, ou abonnement persistant hostile dont les
    // livraisons hors arbre sont absorbées. Chargé, la
    // source n'est jamais « possiblement périmée » : une
    // source non observable (tableau, List) ne notifie pas
    // ses mutations — parité Selector natif, qui ne
    // relit pas non plus sans notification — et une source
    // observable livre ses changements (abonnement
    // persistant hostile inclus : les livraisons hors
    // arbre sont absorbées, pas celles dans l'arbre).
    // Sans la borne IsLoaded, _sourceAbonnee restait faux
    // pour toujours sur une source tableau et CHAQUE pose
    // de sélection reconstruisait tous les segments :
    // les peers UIA remis au client devenaient périmés à
    // tort (ElementNotAvailable sur IsSelected alors que
    // mêmes items, même index, contrôle chargé — crash
    // UIA-06, run 97c6278). La scrutation hors arbre
    // (sélection posée détachée) est inchangée.
    private bool SourcePossiblementPerimee =>
        ItemsSource != null && !IsLoaded && (!_sourceAbonnee || _desabonnementEchoue);

    private bool ResynchroniserSiDetache(PoseSelection pose)
    {
        if (!SourcePossiblementPerimee) return false;
        _poseEnCours = pose;
        RebuildItems();
        return true;
    }

    private void OnSelectedItemChangedInternal()
    {
        if (_isSyncing) return;
        if (ResynchroniserSiDetache(PoseSelection.Item)) return;
        // Items pas encore là (sélection posée en XAML avant les
        // enfants, RA6.1) : on garde la valeur, RebuildItems la
        // résoudra quand les items arriveront.
        if (_items.Count == 0) return;
        int index = IndexOfItem(SelectedItem);
        if (index >= 0)
        {
            SetSelection(index);
            return;
        }
        // Élément introuvable : la sélection ne change pas — avec
        // des items, un segment reste toujours actif (bornage [0,
        // nombre - 1]). SelectedItem revient sur l'item actif, sans
        // SelectionChanged : pour l'utilisateur, rien n'a bougé.
        // (SelectedIndex effectif est déjà borné, donc >= 0 ici.)
        _isSyncing = true;
        try
        {
            SetCurrentValue(SelectedItemProperty, _items[SelectedIndex]);
        }
        finally
        {
            _isSyncing = false;
        }
        RefreshSelection();
    }

    private void OnSelectedIndexChangedInternal(int newIndex)
    {
        if (_isSyncing)
        {
            RefreshSelection();
            return;
        }
        // Reconstruction d'abord (liste fraîche) : avec la pose
        // d'index signalée, RebuildItems applique l'index demandé
        // (valeur de base re-bornée contre le compte frais) au lieu
        // de garder l'ancien segment.
        if (ResynchroniserSiDetache(PoseSelection.Index)) return;
        SetSelection(newIndex);
    }

    private int IndexOfItem(object? item)
    {
        // EgalSur : Equals statique non gardé — un item dont Equals
        // lève (données hostiles) plantait
        // OnSelectedItemChangedInternal / RebuildItems, la même
        // famille que TPL-05. ComboBoxCustom passe déjà par
        // BornesSecurite.EgalSur (RA5.8).
        for (int i = 0; i < _items.Count; i++)
        {
            if (BornesSecurite.EgalSur(_items[i], item)) return i;
        }
        return -1;
    }

    // Pose les SegmentedItem actuels comme enfants logiques du
    // contrôle et retire ceux qui n'y sont plus (v56, RA6.3 :
    // retrait avant ajout, aucun double abonnement). Un item déjà
    // enfant logique d'un autre contrôle (partagé entre deux
    // contrôles) garde son premier parent : son DynamicResource
    // résout par là, et le Binding du visuel suit quand même.
    private void SynchroniserEnfantsLogiques()
    {
        HashSet<SegmentedItem> actuels = new();
        foreach (object? item in _items)
        {
            if (item is SegmentedItem segmentItem) actuels.Add(segmentItem);
        }

        List<SegmentedItem> aRetirer = new();
        foreach (SegmentedItem ancien in _itemsLogiques)
        {
            if (!actuels.Contains(ancien)) aRetirer.Add(ancien);
        }
        foreach (SegmentedItem ancien in aRetirer)
        {
            RemoveLogicalChild(ancien);
            _itemsLogiques.Remove(ancien);
        }

        foreach (SegmentedItem nouveau in actuels)
        {
            if (_itemsLogiques.Contains(nouveau)) continue;
            if (LogicalTreeHelper.GetParent(nouveau) != null) continue;
            AddLogicalChild(nouveau);
            _itemsLogiques.Add(nouveau);
        }
    }

    // Reconstruit la liste effective + les segments, puis applique (ou
    // préserve) la sélection. Appelée au OnApplyTemplate, quand
    // ItemsSource / Items change, et quand la collection observable
    // change (ajout / retrait d'un élément).
    private void RebuildItems()
    {
        // Pose explicite en cours (consommée ici, une seule
        // fois) : voir ResynchroniserSiDetache.
        PoseSelection poseEnCours = _poseEnCours;
        _poseEnCours = PoseSelection.Aucune;
        int ancienNombre = _items.Count;
        // Sélection effective AVANT la reconstruction : sert au cas
        // « liste vidée » (l'index effectif passera à -1 par
        // coercition, on doit savoir s'il y avait un choix).
        object? choixAvant = SelectedItem;
        int indexAvant = SelectedIndex;

        _items.Clear();
        if (ItemsSource != null)
        {
            // Matérialisation gardée (v59, sécurité §2.8/§2.9, alignée
            // RA5.8 sur Combo/AutoComplete/Search) : un énumérateur qui
            // lève est absorbé (source vide, comme
            // MaterialiserSourceSure) au lieu de planter RebuildItems.
            // Plafond 100 items affichés : un bouton par item sans
            // plafond gelait l'UI sur une source venue de données ;
            // l'énumération s'arrête au plafond (un énumérateur infini
            // ne bloque plus le thread UI). CHANGEMENT DE COMPORTEMENT :
            // au-delà de 100 items, les suivants sont ignorés (sélection
            // bornée aux 100 premiers, cohérente partout).
            try
            {
                if (ItemsSource is System.Collections.IList liste)
                {
                    // Une seule lecture de Count borne
                    // l'énumération (VAL-57, famille) : un Count
                    // hostile croissant ne change plus le nombre
                    // de segments d'une reconstruction à l'autre.
                    // Repli indexeur (même borne) seulement si
                    // l'énumérateur refuse avant tout item ; un
                    // énumérateur qui lève après des items
                    // partiels vide la source (W6).
                    int compte = liste.Count;
                    if (compte < 0) compte = 0;
                    int borne = Math.Min(compte, 100);
                    bool enumerationReussie = false;
                    try
                    {
                        foreach (object? item in liste)
                        {
                            if (_items.Count >= borne) break;
                            _items.Add(item);
                        }
                        enumerationReussie = true;
                    }
                    catch
                    {
                        if (_items.Count > 0) throw;
                    }
                    if (!enumerationReussie)
                    {
                        for (int i = 0; i < borne; i++) _items.Add(liste[i]);
                    }
                }
                else
                {
                    foreach (object? item in ItemsSource)
                    {
                        if (_items.Count >= 100) break;
                        _items.Add(item);
                    }
                }
            }
            catch
            {
                _items.Clear();
            }
        }
        else
        {
            foreach (object item in Items)
            {
                if (_items.Count >= 100) break;
                _items.Add(item);
            }
        }

        SynchroniserEnfantsLogiques();
        RebuildSegments();

        // Re-borner l'index contre le nouveau nombre d'items : la
        // demande retenue pendant l'attente (SelectedIndex="1" en
        // XAML, liste encore vide) prend effet ici. _isSyncing
        // pendant la coercition : son callback ne fait que
        // repeindre, la résolution complète (SelectedItem d'abord)
        // se fait juste après, en un seul SetSelection — donc un
        // seul SelectionChanged au chargement.
        int indexAvantCoercition = SelectedIndex;
        _isSyncing = true;
        try
        {
            CoerceValue(SelectedIndexProperty);
        }
        finally
        {
            _isSyncing = false;
        }
        // Demande d'index en attente : l'index effectif a augmenté
        // pendant la coercition — la valeur de base (pose détachée
        // avalée contre le compte périmé, ou demande XAML) dépasse
        // l'ancien effectif et le compte frais la laisse passer.
        // ancienNombre > 0 : au premier remplissage (liste vide ->
        // items), la résolution historique « SelectedItem d'abord »
        // garde la main (une pose XAML SelectedItem sans pose
        // d'index ne doit pas être écrasée par l'index par défaut
        // 0).
        bool demandeIndexEnAttente = ancienNombre > 0 && SelectedIndex > indexAvantCoercition;

        // La liste vient de se vider (elle avait des items avant) :
        // la sélection ne peut plus exister — on l'efface et on lève
        // l'événement (le choix passe à « rien »). Si la liste n'a
        // jamais eu d'items, on ne touche à rien : une sélection posée
        // en XAML avant les items reste en attente (voir la NOTE en
        // tête de fichier).
        if (_items.Count == 0 && ancienNombre > 0)
        {
            if (choixAvant != null || indexAvant != -1)
            {
                _isSyncing = true;
                try
                {
                    // SetCurrentValue : l'effacement met à jour les
                    // sources des Bindings TwoWay au lieu de les
                    // détruire (RA2.5). La base -1 remplace la
                    // demande retenue : si des items reviennent, la
                    // coercition donne le premier segment (0).
                    SetCurrentValue(SelectedIndexProperty, -1);
                    SetCurrentValue(SelectedItemProperty, null);
                }
                finally
                {
                    _isSyncing = false;
                }
                RefreshSelection();
                if (!SilentUpdate.IsSilent)
                {
                    RaiseEvent(new SelectionChangedEventArgs(
                        Selector.SelectionChangedEvent,
                        choixAvant == null ? new List<object>() : new List<object> { choixAvant },
                        new List<object>()));
                }
            }
            return;
        }

        // Appliquer la sélection demandée : la dernière pose
        // explicite gagne (triage run 97c6278, parité Selector).
        // Pose d'index en cours ou demande d'index en attente :
        // l'item suit l'index. Sinon SelectedItem d'abord (il est
        // plus précis qu'un index quand la liste a changé : mutation
        // seule, l'index suit l'item gardé), sinon l'index demandé
        // (qui a pu être posé en XAML avant que les items existent,
        // et que la coercition vient d'appliquer). Élément disparu
        // de la liste : l'index borné décide — le segment à la même
        // position devient actif.
        if (poseEnCours == PoseSelection.Index
            || (poseEnCours == PoseSelection.Aucune && demandeIndexEnAttente))
        {
            SetSelection(SelectedIndex);
            return;
        }
        int indexItem = SelectedItem != null ? IndexOfItem(SelectedItem) : -1;
        SetSelection(indexItem >= 0 ? indexItem : SelectedIndex);
    }

    // Le seul endroit qui change la sélection : borne l'index, met à
    // jour SelectedIndex + SelectedItem ensemble (le drapeau _isSyncing
    // évite que leurs callbacks se relancent en boucle), rafraîchit
    // les segments et lève SelectionChanged une seule fois — sauf si
    // rien n'a vraiment changé (même index ET même élément).
    // Si la liste est vide, on ne touche à rien : la demande reste
    // dans la valeur de base du DP (la coercition la retient) et sera
    // appliquée quand les items arriveront.
    private void SetSelection(int index)
    {
        int count = _items.Count;
        if (count == 0) return;

        // Bornage [0, nombre - 1] (v56, comme CoerceSelectedIndex) :
        // avec des items, il y a toujours un segment actif — un index
        // hors bornes donne le segment borné le plus proche.
        int clamped = Compat.Borner(index, 0, count - 1);
        int oldIndex = SelectedIndex;
        object? oldItem = SelectedItem;
        object? newItem = _items[clamped];

        if (clamped == oldIndex && BornesSecurite.EgalSur(oldItem, newItem))
        {
            RefreshSelection();
            return;
        }

        _isSyncing = true;
        try
        {
            SetCurrentValue(SelectedIndexProperty, clamped);
            SetCurrentValue(SelectedItemProperty, newItem);
        }
        finally
        {
            _isSyncing = false;
        }

        RefreshSelection();
        LeverEvenementsSelectionUia(oldIndex, clamped);

        if (!SilentUpdate.IsSilent && !BornesSecurite.EgalSur(oldItem, newItem))
        {
            RaiseEvent(new SelectionChangedEventArgs(
                Selector.SelectionChangedEvent,
                oldItem == null ? new List<object>() : new List<object> { oldItem },
                newItem == null ? new List<object>() : new List<object> { newItem }));
        }
    }

    #endregion

    #region Néon (lueur sur le groupe, texte net)

    // La lueur est appliquée sur la bordure de fond ("PART_GroupBorder"),
    // PAS sur le contrôle entier (RA8.1 / RA8.2 : un effet sur le
    // contrôle entier désactive ClearType et floute le texte des
    // segments — la bordure est derrière les segments, le texte reste
    // net).
    private Border? _groupBorder;
    private Grid? _segmentsPanel;

    // La pastille du badge (contrat v38) : créée une seule fois,
    // ajoutée à la grille racine (pas au panneau des segments, que
    // RebuildSegments vide à chaque reconstruction). Voir
    // OnApplyTemplate.
    private Border? _badge;

    // --- Accessibilité (UIA, v59 durcissement) ---
    // Peer dédié : le contrôle dérive de Control, sans peer
    // propre — sans cette surcharge, les lecteurs d'écran voient
    // un élément muet. Voir SegmentedControlCustomAutomationPeer
    // et SegmentedItemAutomationPeer en fin de fichier.
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer()
    {
        _peerUiaCree = true;
        return new SegmentedControlCustomAutomationPeer(this);
    }

    private bool _peerUiaCree;

    // Segment visuel : Border dédiée pour porter le peer d'item
    // (SelectionItem + Invoke). Aucun changement visuel : Border
    // n'a pas de style de thème et toutes les propriétés du
    // segment sont posées en code comme avant.
    private sealed class SegmentBorder : Border
    {
        private readonly SegmentedControlCustom _owner;
        private readonly int _index;

        public SegmentBorder(SegmentedControlCustom owner, int index)
        {
            _owner = owner;
            _index = index;
            // Sonde mnemonic (AK-01) : désigne ce segment
            // comme cible sans rien activer (voir
            // OnAccessKeyPressedSonde).
            AddHandler(AccessKeyManager.AccessKeyPressedEvent,
                new AccessKeyPressedEventHandler(OnAccessKeyPressedSonde));
        }

        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() =>
            new SegmentedItemAutomationPeer(this, _owner, _index);

        // Sonde mnemonic (AK-01) : AccessKeyManager lève
        // AccessKeyPressed pour découvrir la cible (ProcessKey
        // et lecture UIA GetAccessKeyCharacter) — la sonde ne
        // doit rien activer. Elle désigne seulement ce segment
        // comme cible ; l'activation arrive ensuite par
        // OnAccessKey (InvokeAccessKey), comme ButtonBase.
        // UIElement.OnAccessKeyPressed n'est pas virtuelle :
        // handler d'instance sur l'événement routé.
        private void OnAccessKeyPressedSonde(object sender, AccessKeyPressedEventArgs e)
        {
            e.Target = this;
        }

        /// <inheritdoc/>
        protected override void OnAccessKey(AccessKeyEventArgs e)
        {
            // AccessKeyEventArgs ne porte pas Handled :
            // l'activation est la consommation.
            _owner.ActiverSegmentMnemonique(_index);
        }
    }

    // Activation mnemonic d'un segment (AK-01) : même geste
    // qu'au clic (focus + sélection), seulement sur
    // l'activation réelle (OnAccessKey du SegmentBorder),
    // jamais pendant la sonde AccessKeyPressed.
    private void ActiverSegmentMnemonique(int index)
    {
        if (!IsEnabled) return;
        Focus();
        SetSelection(index);
    }

    // Nom UIA d'un segment (round 4, HORM-05 ; durci round 5,
    // TPL-05 GEL) : le texte du segment (AccessText du bouton ;
    // le peer retire le marqueur d'accès), repli sur la
    // résolution gardée de l'item quand le segment n'a pas de
    // texte (image seule). JAMAIS de ToString()/getter brut sur
    // l'item : un item hostile levait dans GetNameCore pendant
    // fireAutomationEvents et gelait le Dispatcher. Un peer ne
    // doit jamais lever sur un item consommateur.
    internal string NomSegmentUia(int index)
    {
        if (index < 0 || index >= _items.Count) return string.Empty;
        string? texte = index < _segmentTexts.Count ? _segmentTexts[index]?.Text : null;
        if (!string.IsNullOrEmpty(texte)) return UiaHelper.RetirerMarqueursAcces(texte);
        // Segment image sans texte : aucun nom à annoncer (le
        // ToString d'une ImageSource ne rend qu'un nom de type).
        if (_items[index] is ImageSource) return string.Empty;
        return UiaHelper.RetirerMarqueursAcces(GetDisplayText(_items[index]));
    }

    // Peer du segment visuel d'un index, null si l'index est
    // hors des segments construits. Avant l'application du
    // template (client UIA qui interroge un contrôle détaché ou
    // pas encore mesuré), les segments n'existent pas :
    // GetSelection rendait vide alors que SelectedIndex vaut 0.
    // Un ApplyTemplate gardé matérialise les segments — les
    // peers de base font de même (le peer RichTextBox résout son
    // style à la demande, UIA-08).
    internal AutomationPeer? PeerSegmentUia(int index)
    {
        if (_segmentBorders.Count == 0 && _items.Count > 0)
        {
            try { ApplyTemplate(); }
            catch
            {
                // Template absent ou fautif : repli null.
            }
        }
        if (index < 0 || index >= _segmentBorders.Count) return null;
        return UIElementAutomationPeer.CreatePeerForElement(_segmentBorders[index]);
    }

    // Peer de segment déjà créé (FromElement), sans
    // création : repli des levées quand aucun auditeur
    // n'est encore enregistré (divergence UIA 2026-12-10).
    internal AutomationPeer? PeerSegmentExistantUia(int index)
    {
        if (index < 0 || index >= _segmentBorders.Count) return null;
        return FrameworkElementAutomationPeer.FromElement(_segmentBorders[index]);
    }

    // Le segment visuel est-il encore celui de l'index ?
    // RebuildSegments recrée les SegmentBorder à chaque
    // reconstruction : un peer gardé par un client UIA pointe
    // une Border détachée dont l'index désigne maintenant un
    // autre item. Sans cette garde, Select() sur le peer périmé
    // sélectionnait le nouvel item à cet index, et
    // IsSelected/GetName lisaient l'état du nouvel item.
    internal bool SegmentEstActuel(int index, Border segment) =>
        index >= 0 && index < _segmentBorders.Count
        && ReferenceEquals(_segmentBorders[index], segment)
        && segment.Parent != null;

    // Nombre de segments pour SizeOfSet (UIA).
    internal int NombreSegmentsUIA =>
        _segmentBorders.Count > 0 ? _segmentBorders.Count : _items.Count;

    // Lève les événements de sélection UIA (Selection du
    // conteneur + IsSelected des deux segments touchés). Gardé
    // par ListenerExists : sans client UIA, aucun coût et
    // aucun peer créé. Les événements UIA se lèvent même sous
    // SilentUpdate (ils décrivent l'état, pas l'interaction).
    private void LeverEvenementsSelectionUia(int oldIndex, int newIndex)
    {
        bool propriete = AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged);
        bool elementChoisi = AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected);
        // Peers existants seulement sans auditeur : créer
        // les peers de segment pour une notification sans
        // client coûterait pour rien ; mais un peer existant
        // (client navigué, enregistrement en retard) doit
        // recevoir la re-levée différée du helper.
        AutomationPeer? ancien = PeerSegmentExistantUia(oldIndex);
        AutomationPeer? nouveau = PeerSegmentExistantUia(newIndex);
        if (!propriete && !elementChoisi && ancien == null && nouveau == null
            && FrameworkElementAutomationPeer.FromElement(this) == null) return;
        if (propriete || elementChoisi)
        {
            ancien ??= PeerSegmentUia(oldIndex);
            nouveau ??= PeerSegmentUia(newIndex);
        }
        {
            if (FrameworkElementAutomationPeer.FromElement(this) is SegmentedControlCustomAutomationPeer peer)
            {
                // Tableaux jamais [null] (UIA-06) : fournisseur
                // connecté, repli tableau vide.
                UiaHelper.LeverProprieteConnecteeUia(peer, 
                    SelectionPatternIdentifiers.SelectionProperty,
                    ancien != null && peer.FournisseurDe(ancien) is { } ancienFournisseur
                        ? new IRawElementProviderSimple[] { ancienFournisseur } : Array.Empty<IRawElementProviderSimple>(),
                    nouveau != null && peer.FournisseurDe(nouveau) is { } nouveauFournisseur
                        ? new IRawElementProviderSimple[] { nouveauFournisseur } : Array.Empty<IRawElementProviderSimple>());
            }
            UiaHelper.LeverProprieteConnecteeUia(ancien, SelectionItemPatternIdentifiers.IsSelectedProperty, true, false);
            UiaHelper.LeverProprieteConnecteeUia(nouveau, SelectionItemPatternIdentifiers.IsSelectedProperty, false, true);
        }
        // SelectionItemPatternOnElementSelected : l'événement que
        // RaiseSelectionEvents de base lève pour le nouvel élément
        // sélectionné — les lecteurs d'écran s'en servent pour
        // annoncer le changement sans relire IsSelected partout.
        UiaHelper.LeverEvenementConnecteUia(nouveau, AutomationEvents.SelectionItemPatternOnElementSelected);
    }

    // Signale aux clients UIA que l'arbre des segments a été
    // reconstruit (items ajoutés/retirés). InvalidatePeer
    // plutôt que RaiseAutomationEvent(StructureChanged) :
    // RaiseAutomationEvent crée un AutomationEventArgs
    // générique, alors que StructureChanged exige un
    // StructureChangedEventArgs (type de changement +
    // RuntimeId) — l'événement partait mal formé.
    // InvalidatePeer poste UpdatePeer, et UpdateSubtree
    // lève les StructureChanged corrects par diff d'enfants
    // (même chemin que la base).
    private void LeverStructureUia()
    {
        // Cache d'enfants du peer : sans écouteur UIA,
        // InvalidatePeer ne part pas et UpdateSubtree ne rafraîchit
        // pas les enfants — le cache gardait les anciens segments
        // après remplacement d'ItemsSource. Réinitialisation directe
        // si le peer existe déjà (jamais créé ici).
        if (_peerUiaCree)
        {
            try { FrameworkElementAutomationPeer.FromElement(this)?.ResetChildrenCache(); }
            catch { /* Cache au mieux : GetChildren recalcule. */ }
        }
        if (!AutomationPeer.ListenerExists(AutomationEvents.StructureChanged)
            && !AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        FrameworkElementAutomationPeer.FromElement(this)?.InvalidatePeer();
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _groupBorder = GetTemplateChild("PART_GroupBorder") as Border;
        _segmentsPanel = GetTemplateChild("PART_SegmentsPanel") as Grid;

        RefreshNeon();
        // Badge (contrat v38) : la pastille est créée une seule fois
        // et ajoutée à la grille racine (au-dessus des segments, donc
        // en dernier = au-dessus en Z). Si le template est réappliqué,
        // la grille est neuve : on détache la pastille de l'ancienne
        // grille avant de l'ajouter à la nouvelle (un visuel n'a
        // qu'un seul parent). RebuildSegments ne touche pas à la
        // grille racine, donc la pastille survit aux reconstructions.
        Grid? rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        if (rootGrid != null)
        {
            if (_badge == null) _badge = BadgeHelper.CreateBadge();
            if (_badge.Parent is Panel ancienParent && !ReferenceEquals(ancienParent, rootGrid))
                ancienParent.Children.Remove(_badge);
            if (_badge.Parent == null)
                rootGrid.Children.Add(_badge);
        }
        RefreshBadge();
        // État visuel initial à partir des valeurs actuelles (RA6.2) :
        // Items / SelectedIndex / SelectedItem ont pu être posés en
        // XAML avant que le template existe.
        RebuildItems();
    }

    // FontSize / Padding / BorderBrush / BorderThickness sont hérités
    // de Control (pas de callback possible) : on passe par
    // OnPropertyChanged pour reconstruire les segments quand ils
    // changent (texte, marge intérieure, séparateurs).
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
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

    // Badge (contrat v38, comme le Néon : les DPs sont ici, le rendu
    // est factorisé dans BadgeHelper). Null-guarded (RA6.1 / RA6.4) :
    // les callbacks des DPs peuvent arriver avant OnApplyTemplate,
    // quand _badge n'existe pas encore — OnApplyTemplate rappelle
    // RefreshBadge avec les valeurs actuelles (RA6.2).
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template

    // Le template vit en XAML (Model/SegmentedControlCustom.xaml,
    // v59) : grille PART_RootGrid (fond Transparent pour capter
    // les clics dans les espacements, RA7.1), bordure de groupe
    // PART_GroupBorder (porte le Néon), panneau hôte
    // PART_SegmentsPanel rempli en code (RebuildSegments),
    // désactivé estompé (trigger IsEnabled).

    #endregion

    #region Segments : construction + sélection

    // Les segments construits en code (un Border + un AccessText par
    // item). Le Border capte le clic sur toute sa surface (RA7.1 :
    // pas de zone morte entre le texte et le bord du segment).
    private readonly List<Border> _segmentBorders = new();
    // Textes des segments en AccessText : le marqueur « _ » d'un
    // libellé (« _Jour ») devient un mnemonic (Alt+J sélectionne
    // le segment, parité groupe de RadioButton) et l'affichage
    // retire le souligné ; sans marqueur, rendu identique au
    // TextBlock d'avant. Text/Foreground lus/posés comme avant
    // (NomSegmentUia, RefreshSelection).
    private readonly List<AccessText?> _segmentTexts = new();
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
            PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));

    private Brush EffectiveSelectedForeground() =>
        ResolveBrush(SelectedForeground, Media.Brushes.Black);

    /// <summary>
    /// Texte affiché pour un item (DisplayMemberPath ou ToString),
    /// par la résolution gardée partagée de la librairie
    /// (ComboBoxCustom.ResoudreTexteAffiche : try/catch, bornes,
    /// chemins pointés/indexeurs/dictionnaires, repli chaîne
    /// vide). Délégation round 5 (TPL-05 GEL) : l'ancienne
    /// résolution locale retombait sur ToString() brut quand la
    /// propriété était absente ou indexée — un item hostile
    /// levait alors dans le peer UIA. Pour une propriété simple,
    /// le résultat est identique ; les chemins pointés et
    /// indexeurs (déjà supportés par ComboBox/ListBox) le sont
    /// maintenant ici aussi.
    /// </summary>
    private string GetDisplayText(object? item) =>
        ComboBoxCustom.ResoudreTexteAffiche(item, DisplayMemberPath);

    // Contenu d'un segment : image, texte, ou les deux. (1)
    // L'item EST une ImageSource (BitmapImage, DrawingImage…) :
    // il s'affiche en image. (2) SegmentedItem : image et/ou
    // texte côte à côte (image à gauche, texte à droite — même
    // en vertical : comme une icône de menu). (3) Tout le reste
    // : texte comme avant (DisplayMemberPath / ToString()), donc
    // aucun breaking change sur les items texte existants. Les
    // chaînes restent du texte : un chemin de fichier en string
    // ne devient pas une image tout seul (ambigu avec un vrai
    // libellé) — pour une image, passer une ImageSource ou un
    // SegmentedItem. L'AccessText du segment (null si image
    // seule) sort par le paramètre de sortie : RefreshSelection
    // lui applique la couleur du texte (sélection / survol) sans
    // toucher aux images.
    private FrameworkElement BuildSegmentContent(object? item, out AccessText? texte)
    {
        texte = null;

        // Item inter-thread (FUZZ-01) : un DispatcherObject
        // étranger (SegmentedItem ou ImageSource d'un autre
        // thread non transférable) s'affiche en texte gardé
        // — jamais lié ni parenté tel quel.
        if (item is System.Windows.Threading.DispatcherObject objetEtranger
            && FreezableHelper.EstEtranger(objetEtranger)
            && item is not ImageSource)
        {
            texte = BuildSegmentText(GetDisplayText(item));
            return texte;
        }

        if (item is ImageSource sourceImage)
            return BuildSegmentImage(sourceImage);

        if (item is SegmentedItem segmentItem)
        {
            // Visuel lié aux DPs de l'item : le panneau contient
            // toujours l'image et le texte, chacun visible seulement
            // quand sa DP le demande (convertisseurs de visibilité).
            // Quand Text/Image change (DynamicResource basculé,
            // Binding), le segment suit en direct — apparition et
            // disparition comprises — sans reconstruction ni perte de
            // sélection. L'écart image/texte suit Image via le
            // convertisseur de marge (paramètre : ImageSpacing, posé à
            // la construction ; ImageSpacing changé = reconstruction,
            // comme avant).
            StackPanel panneau = new()
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = WPF.HorizontalAlignment.Center,
                VerticalAlignment = WPF.VerticalAlignment.Center
            };
            panneau.Children.Add(BuildSegmentImage(segmentItem));
            texte = BuildSegmentText(segmentItem);
            panneau.Children.Add(texte);
            return panneau;
        }

        texte = BuildSegmentText(GetDisplayText(item));
        return texte;
    }

    private Controls.Image BuildSegmentImage(ImageSource source)
    {
        double taille = Compat.EstFini(ImageSize) ? Math.Max(0.0, ImageSize) : 20.0; // +Infini levait sur Width (sécurité §2.8) ; non fini -> défaut 20
        return new Controls.Image
        {
            // Image inter-thread (FUZZ-01) : transfert en
            // copie gelée, null si refus (segment sans
            // image plutôt qu'un crash au rendu).
            Source = (ImageSource?)FreezableHelper.Transfere(source),
            Width = taille,
            Height = taille,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = WPF.HorizontalAlignment.Center,
            VerticalAlignment = WPF.VerticalAlignment.Center
        };
    }

    private AccessText BuildSegmentText(string text)
    {
        return new AccessText
        {
            Text = text,
            HorizontalAlignment = WPF.HorizontalAlignment.Center,
            VerticalAlignment = WPF.VerticalAlignment.Center,
            FontSize = FontSize
        };
    }

    // Image d'un SegmentedItem, liée à sa DP Image : Source et
    // visibilité suivent l'item en direct (null = image cachée).
    private Controls.Image BuildSegmentImage(SegmentedItem item)
    {
        double taille = Compat.EstFini(ImageSize) ? Math.Max(0.0, ImageSize) : 20.0; // +Infini levait sur Width (sécurité §2.8) ; non fini -> défaut 20
        Controls.Image image = new()
        {
            Width = taille,
            Height = taille,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = WPF.HorizontalAlignment.Center,
            VerticalAlignment = WPF.VerticalAlignment.Center
        };
        image.SetBinding(
            Controls.Image.SourceProperty,
            new Binding(nameof(SegmentedItem.Image)) { Source = item });
        image.SetBinding(
            UIElement.VisibilityProperty,
            new Binding(nameof(SegmentedItem.Image))
            {
                Source = item,
                Converter = ImageToVisibilityConverter
            });
        return image;
    }

    // Texte d'un SegmentedItem, lié à sa DP Text : le texte, sa
    // visibilité (null/vide = caché) et sa marge de gauche
    // (ImageSpacing quand une image est là, sinon 0) suivent
    // l'item en direct. RefreshSelection pose le Foreground
    // dessus comme avant (caché ou non, sans effet visible quand
    // il est caché).
    private AccessText BuildSegmentText(SegmentedItem item)
    {
        AccessText texte = new()
        {
            HorizontalAlignment = WPF.HorizontalAlignment.Center,
            VerticalAlignment = WPF.VerticalAlignment.Center,
            FontSize = FontSize
        };
        texte.SetBinding(
            AccessText.TextProperty,
            new Binding(nameof(SegmentedItem.Text)) { Source = item });
        texte.SetBinding(
            UIElement.VisibilityProperty,
            new Binding(nameof(SegmentedItem.Text))
            {
                Source = item,
                Converter = TextToVisibilityConverter
            });
        texte.SetBinding(
            FrameworkElement.MarginProperty,
            new Binding(nameof(SegmentedItem.Image))
            {
                Source = item,
                Converter = ImageMarginConverter,
                ConverterParameter = ImageSpacing
            });
        return texte;
    }

    // Convertisseurs du visuel lié : sans état, une instance
    // chacun suffit. Ils vivent dans ce fichier (RA2.4 : la
    // classe d'un contrôle vit dans son fichier) et ne servent
    // qu'ici.
    private static readonly NullImageToVisibilityConverter ImageToVisibilityConverter = new();
    private static readonly EmptyTextToVisibilityConverter TextToVisibilityConverter = new();
    private static readonly ImageToMarginConverter ImageMarginConverter = new();

    // ImageSource non nulle = Visible, null = Collapsed.
    private sealed class NullImageToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is ImageSource ? Visibility.Visible : Visibility.Collapsed;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => Binding.DoNothing;
    }

    // Texte non vide = Visible, null ou vide = Collapsed.
    private sealed class EmptyTextToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is string texte && texte.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => Binding.DoNothing;
    }

    // Marge de gauche du texte : l'écart (paramètre, ImageSpacing)
    // quand une image est présente, sinon 0.
    private sealed class ImageToMarginConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // IsFinite : Math.Max(0, NaN) rend NaN, et Thickness(NaN)
            // fait échouer le binding.
            double ecart = parameter is double nombre && Compat.EstFini(nombre) ? Math.Max(0.0, nombre) : 0.0;
            return value is ImageSource ? new Thickness(ecart, 0, 0, 0) : new Thickness(0);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => Binding.DoNothing;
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
            // RTL : le Grid miroir les colonnes — le segment 0 est à
            // DROITE, ses coins extérieurs sont ses coins droits.
            if (FlowDirection == FlowDirection.RightToLeft)
            {
                if (index == 0) return new CornerRadius(0, rayon.TopRight, rayon.BottomRight, 0);
                if (index == count - 1) return new CornerRadius(rayon.TopLeft, 0, 0, rayon.BottomLeft);
                return new CornerRadius(0);
            }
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
        if (count == 0)
        {
            LeverStructureUia();
            return;
        }

        bool horizontal = Orientation == Orientation.Horizontal;
        double espacement = Compat.EstFini(SegmentSpacing) ? Math.Max(0.0, SegmentSpacing) : 0.0; // NaN propagé levait sur les marges (même famille, §2.8)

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
            Border segment = new SegmentBorder(this, i)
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

            // Contenu du segment : image, texte, ou les deux (voir
            // BuildSegmentContent). Le Padding hérité est posé sur le
            // Border — il entoure le contenu quel qu'il soit — plutôt
            // que sur le TextBlock : même rendu pour le texte seul,
            // et l'image profite de la même marge intérieure.
            segment.Padding = Padding;
            FrameworkElement contenu = BuildSegmentContent(_items[i], out AccessText? texte);
            segment.Child = contenu;

            int index = i; // capture pour les handlers
            // Mnemonic du segment (AK-01) : l'AccessText du
            // libellé enregistre la touche ; la sonde
            // AccessKeyPressed désigne le SegmentBorder comme
            // cible sans rien activer, et OnAccessKey du
            // segment fait le geste du clic (focus + sélection).
            // L'ancien handler AccessKeyPressed sélectionnait
            // pendant la sonde — une simple lecture UIA
            // GetAccessKeyCharacter changeait la sélection.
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
        LeverStructureUia();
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
            // Image seule : pas de texte pour ce segment (null).
            AccessText? texteSegment = _segmentTexts[i];
            if (texteSegment != null)
                texteSegment.Foreground = selectionne ? texteSelectionne : texte;
        }
    }

    #endregion

    #region Clavier : flèches, Début, Fin (la base ne les gère pas, RA4.3)

    /// <summary>OnKeyDown(KeyEventArgs).</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!IsEnabled || _items.Count == 0)
        {
            base.OnKeyDown(e);
            return;
        }

        int count = _items.Count;
        int courant = SelectedIndex;
        // RTL : en horizontal droite-à-gauche, les colonnes du Grid
        // se miroirent (segment 0 à droite) — Left doit donc AVANCER
        // et Right RECULER, comme le Slider de base (SliderGesture
        // inverse Left/Right en RTL, sources WPF). Up/Down gardent
        // leur sens dans les deux orientations.
        bool rtlHorizontal = Orientation == Orientation.Horizontal
            && FlowDirection == FlowDirection.RightToLeft;
        Key touche = e.Key;
        if (rtlHorizontal && touche == Key.Left) touche = Key.Right;
        else if (rtlHorizontal && touche == Key.Right) touche = Key.Left;
        switch (touche)
        {
            case Key.Left:
            case Key.Up:
                // Au premier, on reste. (courant < 0 ne peut plus
                // arriver avec des items depuis la v56 — la coercition
                // borne à [0, nombre - 1] — la garde reste par défense.)
                SetSelection(courant < 0 ? count - 1 : Math.Max(0, courant - 1));
                e.Handled = true;
                break;
            case Key.Right:
            case Key.Down:
                // Au dernier, on reste (même garde défensive).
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

/// <summary>
/// Peer UIA de <see cref="SegmentedControlCustom"/> (v59,
/// durcissement) : ISelectionProvider (sélection unique,
/// toujours requise dès qu'il y a des items — le contrôle
/// borne la sélection à [0, nombre - 1]). Type UIA :
/// Custom (WPF n'a pas de type « segmented ») ; les
/// segments sont des éléments réels (Border dédiée) dont
/// les peers <see cref="SegmentedItemAutomationPeer"/>
/// portent SelectionItem + Invoke, découverts par l'arbre
/// visuel comme les enfants de n'importe quel conteneur.
/// Nom par défaut : le texte du segment sélectionné ; un
/// AutomationProperties.Name posé par l'app a toujours
/// priorité.
/// </summary>
public class SegmentedControlCustomAutomationPeer : FrameworkElementAutomationPeer, ISelectionProvider
{
    private readonly SegmentedControlCustom _owner;

    /// <summary>Crée le peer UIA du contrôle.</summary>
    public SegmentedControlCustomAutomationPeer(SegmentedControlCustom owner) : base(owner)
    {
        _owner = owner;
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
        try { texte = (Owner as SegmentedControlCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(SegmentedControlCustom);

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetHelpTextCore de base passe par
    // le ToolTip FrameworkElement et son GetPlainText
    // (Content.ToString d'un ContentControl). Repli gardé :
    // la valeur posée par AutomationProperties, lue
    // directement. (GetNameCore ci-dessus ne touche aucun
    // objet consommateur : nom posé ou valeur numérique.)
    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(_owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override string GetLocalizedControlTypeCore()
        // Type Custom sans ceci = « custom » annoncé ; libellé
        // localisé par la Language héritée.
        => StringTable.Get("Segmented_Type", "segmented control", null, _owner.Language.IetfLanguageTag);

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        // Chaîne de nom de la base gardée : Name, puis étiquette
        // LabeledBy — l'ancienne forme ne lisait que Name et
        // annonçait le segment choisi comme nom même quand l'app
        // avait posé une étiquette.
        try
        {
            string nom = base.GetNameCore();
            if (!string.IsNullOrEmpty(nom)) return nom;
        }
        catch
        {
            // Repli segment ci-dessous.
        }
        return _owner.NomSegmentUia(_owner.SelectedIndex);
    }

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() =>
        _owner.Orientation == Orientation.Horizontal
            ? AutomationOrientation.Horizontal
            : AutomationOrientation.Vertical;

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
        // Les segments sont les seuls enfants interactifs :
        // la marche visuelle de base exposait aussi le
        // TextBlock de la pastille de badge (créée en code,
        // donc élément de contrôle UIA) comme un texte
        // orphelin sous le groupe. Même patron que le peer
        // Toast (seul le bouton X est exposé).
        var enfants = new List<AutomationPeer>();
        for (int i = 0; i < _owner.NombreSegmentsUIA; i++)
        {
            AutomationPeer? peer = _owner.PeerSegmentUia(i);
            if (peer != null) enfants.Add(peer);
        }
        return enfants;
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Selection)
            return this;
        return base.GetPattern(patternInterface);
    }

    // ISelectionProvider
    /// <summary>Faux : sélection unique (Selection).</summary>
    public bool CanSelectMultiple => false;
    /// <summary>Vrai dès qu'il y a des items : un segment reste toujours actif (Selection).</summary>
    public bool IsSelectionRequired => _owner.SelectedIndex >= 0;

    // ProviderFromPeer est protégé : ce relais interne donne au
    // contrôle le IRawElementProviderSimple d'un peer d'item sans
    // cast direct (un AutomationPeer ne se caste pas en provider).
    // Fournisseur connecté (UIA-06) : ProviderFromPeer rend null
    // tant que le peer de segment n'est pas connecté à l'arbre
    // d'automatisation (ValidateConnected, sources WPF) —
    // GetSelection rendait [null] et le client plantait sur
    // GetPatternProvider. Connexion en escalade
    // (FournisseurConnecte : TrySetParentInfo, puis GetChildren
    // qui pose _parent/_hwnd) ; null seulement hors arbre.
    internal IRawElementProviderSimple? FournisseurDe(AutomationPeer peer) =>
        UiaHelper.FournisseurConnecte(peer, this, ProviderFromPeer, () => GetChildren());

    /// <summary>Retourne le peer du segment sélectionné (Selection).</summary>
    public IRawElementProviderSimple[] GetSelection()
    {
        AutomationPeer? peer = _owner.PeerSegmentUia(_owner.SelectedIndex);
        // ProviderFromPeer : un AutomationPeer n'implémente pas
        // IRawElementProviderSimple lui-même ; c'est le provider
        // enveloppé qu'attendent les clients UIA (cast direct =
        // InvalidCastException, crashs UIA-06/VIE-09/VAL-19).
        // Jamais [null] (UIA-06) : fournisseur connecté, repli
        // sélection vide si le segment reste hors arbre.
        if (peer == null) return Array.Empty<IRawElementProviderSimple>();
        IRawElementProviderSimple? fournisseur = FournisseurDe(peer);
        return fournisseur != null
            ? new IRawElementProviderSimple[] { fournisseur }
            : Array.Empty<IRawElementProviderSimple>();
    }
}

/// <summary>
/// Peer UIA d'un segment de
/// <see cref="SegmentedControlCustom"/> :
/// SelectionItem + Invoke, type RadioButton (options
/// mutuellement exclusives, même contrat que le
/// RadioButton de base). Select/Invoke règlent la sélection
/// par SetCurrentValue(SelectedIndex) — le bornage et la
/// synchronisation SelectedItem du contrôle s'appliquent,
/// sans détruire un Binding TwoWay — et donnent le focus au
/// contrôle, comme le clic souris (RA7.2).
/// RemoveFromSelection lève InvalidOperationException :
/// avec des items, un segment reste toujours actif.
/// </summary>
public class SegmentedItemAutomationPeer : FrameworkElementAutomationPeer, ISelectionItemProvider, IInvokeProvider
{
    private readonly SegmentedControlCustom _owner;
    private readonly int _index;

    internal SegmentedItemAutomationPeer(Border segment, SegmentedControlCustom owner, int index) : base(segment)
    {
        _owner = owner;
        _index = index;
    }

    // GetLabeledByCore de base crée le peer de l'élément
    // étiquette (CreatePeerForElement) : un
    // OnCreateAutomationPeer consommateur qui lève cassait
    // la lecture directe de LabeledBy (balayage anomalies
    // latentes 2026-12-05). Peer périmé =
    // ElementNotAvailable, comme les autres lectures de ce
    // peer ; sinon repli : aucune étiquette.
    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore()
    {
        ExigerActuel();
        return UiaHelper.EtiquetteGardee(Owner)!;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "SegmentedItem";

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetHelpTextCore de base passe par
    // le ToolTip FrameworkElement et son GetPlainText
    // (Content.ToString d'un ContentControl). Repli gardé :
    // la valeur posée par AutomationProperties, lue
    // directement. (GetNameCore ci-dessus ne touche aucun
    // objet consommateur : nom posé ou valeur numérique.)
    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.RadioButton;

    // Peer périmé : après RebuildSegments, ce peer pointe une
    // Border détachée. Les lectures et actions rendent
    // ElementNotAvailable — le client re-interroge l'arbre — au
    // lieu de lire ou sélectionner le nouvel item à cet index.
    // Miroir des peers d'items de base, dont les Cores lèvent
    // ElementNotAvailable hors arbre d'automatisation.
    private bool EstActuel => Owner is Border segment && _owner.SegmentEstActuel(_index, segment);

    private void ExigerActuel()
    {
        if (!EstActuel) throw new ElementNotAvailableException();
    }

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        ExigerActuel();
        // Chaîne de nom de la base gardée (Name, LabeledBy, texte du
        // segment) ; repli sur le nom résolu du segment.
        try
        {
            string nom = base.GetNameCore();
            if (!string.IsNullOrEmpty(nom)) return nom;
        }
        catch
        {
            // Repli segment ci-dessous.
        }
        return _owner.NomSegmentUia(_index);
    }

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore()
    {
        ExigerActuel();
        return _owner.Orientation == Orientation.Horizontal
            ? AutomationOrientation.Horizontal
            : AutomationOrientation.Vertical;
    }

    // PositionInSet/SizeOfSet : les
    // lecteurs d'écran annoncent « 2 sur 3 » pour un groupe
    // radio — ce peer (FrameworkElement, pas Item) rendait
    // -1/-1, l'annonce de position manquait.
#if !NETFRAMEWORK
    /// <inheritdoc/>
    protected override int GetPositionInSetCore()
    {
        ExigerActuel();
        return _index + 1;
    }
#endif

#if !NETFRAMEWORK
    /// <inheritdoc/>
    protected override int GetSizeOfSetCore()
    {
        ExigerActuel();
        return _owner.NombreSegmentsUIA;
    }
#endif

    // Même garde AccessKey que les peers de contrôle
    // (AccessKeyPressed lève le handler du consommateur
    // pendant la lecture UIA) ; item virtualisé hors
    // arbre = ElementNotAvailable, comme les autres Cores.
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch (ElementNotAvailableException) { throw; }
        catch { return string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() =>
        // Contenu purement présentationnel (texte déjà porté
        // par le nom du segment, image décorative ou portée
        // par SegmentedItem.Text) : les TextBlock/Image
        // créés en code exposaient un Text enfant doublant le
        // nom du RadioButton.
        new List<AutomationPeer>();

    // Focus virtuel du segment (audit UIA 2026-12-05,
    // équipe D) : le segment (Border) n'est pas focusable —
    // le contrôle est l'unique arrêt Tab et les flèches
    // changent la sélection. Sans ces surcharges, le
    // SetFocusCore de base levait « SetFocusFailed » sur un
    // RadioButton annoncé focalisable par son type, et
    // HasKeyboardFocus restait faux pendant la navigation
    // aux flèches. Convention groupe radio : SetFocus
    // sélectionne et focalise le contrôle ; le segment
    // choisi porte le focus virtuel.
    /// <inheritdoc/>
    protected override void SetFocusCore() => Select();

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => IsSelected && _owner.IsKeyboardFocused;

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore()
    {
        ExigerActuel();
        return _owner.IsEnabled && _owner.IsVisible && _owner.Focusable;
    }

    // Peer périmé, lectures d'état et de géométrie
    // IsEnabledCore,
    // GetBoundingRectangleCore, IsOffscreenCore et
    // GetClickablePointCore hérités de
    // FrameworkElementAutomationPeer lisaient la Border
    // détachée sans ExigerActuel — le peer périmé se
    // disait activé et hors écran au lieu de rendre
    // ElementNotAvailable comme ses autres lectures
    // (miroir d'ItemAutomationPeer, dont les cores
    // lèvent ElementNotAvailable hors arbre). Le client
    // re-interroge l'arbre et obtient le peer actuel.
    /// <inheritdoc/>
    protected override bool IsEnabledCore()
    {
        ExigerActuel();
        return _owner.IsEnabled;
    }

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore()
    {
        ExigerActuel();
        return base.GetBoundingRectangleCore();
    }

    /// <inheritdoc/>
    protected override bool IsOffscreenCore()
    {
        ExigerActuel();
        return base.IsOffscreenCore();
    }

    /// <inheritdoc/>
    protected override Point GetClickablePointCore()
    {
        ExigerActuel();
        return base.GetClickablePointCore();
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.SelectionItem || patternInterface == PatternInterface.Invoke)
            return this;
        return base.GetPattern(patternInterface);
    }

    // ISelectionItemProvider
    /// <summary>Vrai si ce segment est le segment actif (SelectionItem).</summary>
    public bool IsSelected
    {
        get
        {
            ExigerActuel();
            return _owner.SelectedIndex == _index;
        }
    }

    /// <summary>Peer du contrôle conteneur (SelectionItem).</summary>
    public IRawElementProviderSimple SelectionContainer
    {
        get
        {
            // ProviderFromPeer : un AutomationPeer n'implémente PAS
            // IRawElementProviderSimple (sources WPF : AutomationPeer ne
            // dérive que de DispatcherObject) ; le cast direct levait
            // InvalidCastException. Le fournisseur valide est
            // l'enveloppe ElementProxy rendue par ProviderFromPeer.
            AutomationPeer peer = FrameworkElementAutomationPeer.FromElement(_owner)
                ?? UIElementAutomationPeer.CreatePeerForElement(_owner);
            // Conteneur connecté (UIA-06) : ProviderFromPeer
            // rend null tant que le peer du contrôle n'est pas
            // connecté à l'arbre ; hors arbre,
            // ElementNotAvailable plutôt qu'un null qui casse
            // le client.
            return UiaHelper.FournisseurConnecte(peer, peer, ProviderFromPeer, () => peer.GetChildren())
                ?? throw new ElementNotAvailableException();
        }
    }

    /// <summary>Sélectionne ce segment (SelectionItem).</summary>
    public void Select()
    {
        ExigerActuel();
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        _owner.Focus();
        _owner.SetCurrentValue(SegmentedControlCustom.SelectedIndexProperty, _index);
    }

    /// <summary>Sélectionne ce segment (sélection unique : équivaut à Select).</summary>
    public void AddToSelection() => Select();

    /// <summary>Refusé : un segment reste toujours actif (SelectionItem).</summary>
    public void RemoveFromSelection()
    {
        ExigerActuel();
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        throw new InvalidOperationException("SegmentedControlCustom always has a selected segment.");
    }

    // IInvokeProvider
    /// <summary>Active ce segment : le sélectionne (Invoke).</summary>
    public void Invoke() => Select();
}
