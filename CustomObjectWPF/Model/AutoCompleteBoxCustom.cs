// CustomObjectWPF — AutoCompleteBoxCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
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
/// Mode de filtrage des suggestions (voir FilterMode).
/// </summary>
public enum AutoCompleteFilterMode
{
    /// <summary>La suggestion doit commencer par le texte tapé.</summary>
    StartsWith,
    /// <summary>La suggestion doit contenir le texte tapé (défaut).</summary>
    Contains
}

/// <summary>
/// Arguments de l'événement SuggestionSelected (AutoCompleteBoxCustom)
/// et SuggestionChosen (SearchBoxCustom) : la suggestion choisie.
/// (Même forme que ColorChangedEventArgs dans ColorPickerCustom.)
/// </summary>
public class SuggestionSelectedEventArgs : RoutedEventArgs
{
    public SuggestionSelectedEventArgs(RoutedEvent routedEvent, object? suggestion)
        : base(routedEvent)
    {
        Suggestion = suggestion;
    }

    /// <summary>L'élément choisi dans la liste des suggestions (tel quel, pas son texte).</summary>
    public object? Suggestion { get; }
}

public delegate void SuggestionSelectedEventHandler(object sender, SuggestionSelectedEventArgs e);

/// <summary>
/// Champ de saisie avec suggestions pendant qu'on tape : un TextBox
/// classique (il hérite de TextBox, comme SearchBoxCustom) avec une
/// liste de suggestions en Popup en dessous, filtrée à chaque frappe
/// (insensible à la casse). Flèches Haut/Bas pour naviguer, Entrée
/// pour choisir, Échap pour fermer, clic sur une suggestion pour la
/// choisir (Text = la suggestion, Popup fermée, événement
/// SuggestionSelected levé).
///
/// CHOIX DE DESIGN (documenté, voir aussi API.md) : on hérite du
/// TextBox WPF, PAS de TextBoxCustom et PAS d'un wrapper Control
/// autour d'un TextBox interne. Text, curseur, sélection, copier /
/// coller et clavier viennent gratis de la classe de base (RA4.1) ;
/// un wrapper devrait re-synchroniser Text, focus et sélection à la
/// main et dupliquerait le comportement du TextBox. Précédent :
/// SearchBoxCustom hérite aussi du TextBox WPF.
///
/// BINDINGS (audit v56) : Text est héritée de TextBox, donc liée en
/// TwoWay par défaut comme dans WPF — Text="{Binding Ville}" met à
/// jour la source (au LostFocus, le comportement natif du TextBox ;
/// UpdateSourceTrigger=PropertyChanged pour du temps réel). Le choix
/// d'une suggestion pose Text avec SetCurrentValue : le Binding
/// survit et reçoit la valeur choisie. IsDropDownOpen, elle, n'est
/// pas TwoWay par défaut (comme le ComboBox de WPF et
/// ComboBoxCustom) : pour observer les ouvertures / fermetures,
/// lie-la avec Mode=TwoWay explicite — le contrôle la pose toujours
/// avec SetCurrentValue, donc ce Binding survit et voit chaque
/// bascule.
///
/// NOTE (RA4.5.a) — propriétés volontairement ABSENTES :
/// - Pas de SelectedItem : le choix devient le Text du champ ; on
///   récupère la suggestion choisie (l'objet, pas juste son texte)
///   via l'événement SuggestionSelected (e.Suggestion).
/// - Pas de IsEditable : le champ est toujours éditable, c'est un
///   TextBox (un mode lecture seule n'aurait pas de sens ici).
/// - Pas d'événement Search : Entrée CHOISIT une suggestion, elle ne
///   lance pas de recherche. Pour lancer une recherche au choix,
///   attache ton action à SuggestionSelected.
/// - Pas de bouton effacer (X) : la frappe + Échap suffisent ; pour
///   vider, Text = "" en code.
/// - Pas de CornerRadius sur les lignes de suggestions : elles
///   suivent le CornerRadius du champ (comme la liste du ComboBox).
/// </summary>
public class AutoCompleteBoxCustom : Controls.TextBox
{
    #region Dependency Properties

    /// <summary>
    /// La liste des éléments à proposer. Chaque élément est affiché
    /// via DisplayMemberPath (si défini) ou ToString().
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(
            nameof(ItemsSource),
            typeof(System.Collections.IEnumerable),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnItemsSourceChanged));

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box) box.RefreshSuggestions();
    }

    /// <summary>
    /// Chemin de la propriété à afficher pour chaque élément
    /// (ex. "Nom", ou pointé "Genre.Nom", ou avec indexeur
    /// "Extra[note]"). null (défaut) = ToString() de l'élément.
    /// Null-safe comme le ComboBoxCustom : un maillon null,
    /// introuvable ou dont le getter lève donne un texte vide,
    /// sans planter le filtrage (v57, C8/C18).
    /// </summary>
    public static readonly DependencyProperty DisplayMemberPathProperty =
        DependencyProperty.Register(
            nameof(DisplayMemberPath),
            typeof(string),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnDisplayMemberPathChanged));

    private static void OnDisplayMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box) box.RefreshSuggestions();
    }

    /// <summary>
    /// Comment le texte tapé filtre les suggestions : Contains
    /// (défaut : la suggestion contient le texte) ou StartsWith
    /// (la suggestion commence par le texte). Insensible à la casse.
    /// </summary>
    public static readonly DependencyProperty FilterModeProperty =
        DependencyProperty.Register(
            nameof(FilterMode),
            typeof(AutoCompleteFilterMode),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(AutoCompleteFilterMode.Contains, OnFilterChanged));

    private static void OnFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box) box.RefreshSuggestions();
    }

    /// <summary>
    /// Nombre max de suggestions affichées. 0 (défaut) = pas de limite.
    /// Un nombre négatif est traité comme 0 (pas de limite).
    /// </summary>
    public static readonly DependencyProperty MaxSuggestionsProperty =
        DependencyProperty.Register(
            nameof(MaxSuggestions),
            typeof(int),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(0, OnFilterChanged));

    /// <summary>
    /// La liste de suggestions est-elle ouverte ? (lecture/écriture
    /// en code/XAML, comme IsDropDownOpen du ComboBoxCustom.)
    /// La Popup s'ouvre toute seule quand il y a des suggestions
    /// pendant qu'on tape ; la mettre à vrai sans suggestion ne
    /// montre qu'une liste vide. Pas TwoWay par défaut (comme le
    /// ComboBox de WPF) : Mode=TwoWay explicite pour observer les
    /// bascules — le contrôle la pose avec SetCurrentValue, donc ce
    /// Binding survit (audit v56).
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(false, OnIsDropDownOpenChanged));

    // Ouverture / fermeture de la liste (nouveau v58, W16) :
    // même patron que ComboBoxCustom — le callback du DP est
    // le seul endroit qui lève DropDownOpened / DropDownClosed,
    // donc tous les chemins (frappe, code, Binding, clic
    // extérieur qui referme la Popup via le binding TwoWay,
    // retrait du parent) sont couverts, sans doublon.
    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box && !SilentUpdate.IsSilent)
        {
            box.RaiseEvent(new RoutedEventArgs(
                (bool)e.NewValue ? DropDownOpenedEvent : DropDownClosedEvent, box));
        }
    }

    /// <summary>
    /// Hauteur max de la liste de suggestions (au-delà, elle défile).
    /// Défaut : 200. (Comme MaxDropDownHeight du ComboBoxCustom.)
    /// </summary>
    public static readonly DependencyProperty MaxDropDownHeightProperty =
        DependencyProperty.Register(
            nameof(MaxDropDownHeight),
            typeof(double),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(200.0));

    /// <summary>
    /// Coins arrondis du champ (et de la liste). 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide
    /// (ex. "Tape une ville...").
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata("Tape pour chercher..."));

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    /// <summary>
    /// Fond d'une suggestion dans la liste. Défaut : blanc.
    /// </summary>
    public static readonly DependencyProperty SuggestionBackgroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Brushes.White));

    /// <summary>
    /// Couleur du texte d'une suggestion dans la liste. Défaut : noir.
    /// </summary>
    public static readonly DependencyProperty SuggestionForegroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Fond de la suggestion surlignée (flèches / souris) dans la
    /// liste. Défaut : cyan #FF00D1FF (comme la sélection du
    /// ComboBoxCustom, lisible sur fond blanc).
    /// </summary>
    public static readonly DependencyProperty SelectedSuggestionBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedSuggestionBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Couleur du texte de la suggestion surlignée dans la liste.
    /// Défaut : noir (lisible sur le fond cyan).
    /// </summary>
    public static readonly DependencyProperty SelectedSuggestionForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedSuggestionForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    // ---- Dropdown (nouveau v38) : customisation du cadre de la
    // liste de suggestions. Ce qui existait deja (v37) : fond /
    // texte des items (SuggestionBackground / SuggestionForeground),
    // fond / texte de l'item surligne (SelectedSuggestionBackground /
    // SelectedSuggestionForeground), nombre max d'items
    // (MaxSuggestions) et hauteur max du dropdown (MaxDropDownHeight,
    // 200 par defaut — deja la, pas dupliquee ici). Ce qui manquait :
    // le cadre lui-meme (fond, bordure, coins) et les couleurs de
    // survol des items — c'est ce qu'on ajoute ici. ----

    /// <summary>
    /// Fond du cadre du dropdown (la boite autour de la liste).
    /// null (defaut) = SuggestionBackground (blanc par defaut) :
    /// le cadre et les items partagent le meme fond, comme en v37.
    /// </summary>
    public static readonly DependencyProperty DropdownBackgroundProperty =
        DependencyProperty.Register(
            nameof(DropdownBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur de la bordure du cadre du dropdown.
    /// null (defaut) = BorderBrush du champ (gris #FFABADB3 par
    /// defaut) : le cadre suit la bordure du champ, comme en v37.
    /// </summary>
    public static readonly DependencyProperty DropdownBorderBrushProperty =
        DependencyProperty.Register(
            nameof(DropdownBorderBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Epaisseur de la bordure du cadre du dropdown. Defaut : 1
    /// (comme en v37, ou elle etait fixee a 1 dans le template).
    /// </summary>
    public static readonly DependencyProperty DropdownBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(DropdownBorderThickness),
            typeof(Thickness),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(new Thickness(1)));

    /// <summary>
    /// Coins arrondis du cadre du dropdown. null (defaut) = le
    /// CornerRadius du champ (10 par defaut) : le cadre suit les
    /// coins de la barre, comme en v37.
    /// </summary>
    public static readonly DependencyProperty DropdownCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(DropdownCornerRadius),
            typeof(CornerRadius?),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond d'une suggestion quand la souris est dessus.
    /// Defaut : bleu tres clair #FFE5F1FB (comme en v37, ou il
    /// etait fixe dans le style des lignes).
    /// </summary>
    public static readonly DependencyProperty SuggestionHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionHoverBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FFE5F1FB"))));

    /// <summary>
    /// Couleur du texte d'une suggestion quand la souris est dessus.
    /// Defaut : noir (lisible sur le fond clair du survol).
    /// </summary>
    public static readonly DependencyProperty SuggestionHoverForegroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionHoverForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    // ---- Scrollbar du dropdown (nouveau v53, P27/P30) : les 12
    // propriétés de ScrollViewerCustom, exposées ici pour qu'on
    // puisse customiser la scrollbar de la liste de suggestions
    // directement depuis l'AutoCompleteBox. Elles sont envoyées
    // telles quelles au ScrollViewerCustom interne du template de
    // la liste (voir BuildDropDownListTemplate, bindings Source =
    // this : la liste est dans un Popup, un FindAncestor ne
    // traverserait pas sa frontière). Pas de callback ici : les
    // bindings propagent les changements tout seuls, sans rien
    // reconstruire. Mêmes noms, mêmes types, mêmes défauts que sur
    // ScrollViewerCustom (un seul design de scrollbar, RA5.8). ----

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste de
    /// suggestions. Défaut : gris clair #FFC8C8C8 (voir
    /// ScrollViewerCustom.DefaultScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarThumbBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush));

    /// <summary>
    /// Couleur de la piste de la scrollbar de la liste de
    /// suggestions. Défaut : gris très clair #FFF0F0F0 (voir
    /// ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste de
    /// suggestions au survol. Défaut : gris moyen #FFA8A8A8 (voir
    /// ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste de
    /// suggestions pendant le drag. Défaut : gris foncé #FF808080
    /// (voir ScrollViewerCustom.DefaultScrollBarPressedBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarPressedBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarPressedBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush));

    /// <summary>
    /// Largeur de la scrollbar de la liste de suggestions, en px.
    /// Défaut : 12 (voir ScrollViewerCustom.DefaultScrollBarWidth).
    /// NaN, négative ou sous 4 px = ramenée à 12 par le
    /// ScrollViewerCustom interne.
    /// </summary>
    public static readonly DependencyProperty ScrollBarWidthProperty =
        DependencyProperty.Register(
            nameof(ScrollBarWidth),
            typeof(double),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth));

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar de la liste de
    /// suggestions. Défaut : 6 (voir
    /// ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Coins arrondis de la PISTE de la scrollbar de la liste de
    /// suggestions (la barre extérieure, pas la pastille). Défaut :
    /// 6, comme la pastille : la barre forme une pilule (voir P17).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackCornerRadius),
            typeof(CornerRadius),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Opacité de la scrollbar de la liste de suggestions (0 =
    /// invisible, 1 = opaque). Défaut : 1 (voir
    /// ScrollViewerCustom.DefaultScrollBarOpacity).
    /// </summary>
    public static readonly DependencyProperty ScrollBarOpacityProperty =
        DependencyProperty.Register(
            nameof(ScrollBarOpacity),
            typeof(double),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity));

    /// <summary>
    /// Affiche des flèches aux deux bouts de la scrollbar de la
    /// liste de suggestions (haut / bas) pour défiler ligne par
    /// ligne. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty ShowArrowButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowArrowButtons),
            typeof(bool),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste de suggestions
    /// (quand ShowArrowButtons est vrai). null (défaut) =
    /// transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste de suggestions
    /// quand la souris est dessus. null (défaut) = garde
    /// ScrollBarArrowBackground.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowHoverBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur des triangles des flèches de la scrollbar de la liste
    /// de suggestions (quand ShowArrowButtons est vrai). null
    /// (défaut) = la couleur de la pastille (ScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowForegroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null));

    // ---- Badge (nouveau v38) : contrat comme le Neon — 4 DPs,
    // rendu factorise dans BadgeHelper (Common.cs). BadgeText null
    // (defaut) = pas de pastille du tout. ----

    /// <summary>
    /// Texte de la pastille badge (ex. "3", "Nouveau").
    /// null (defaut) = pas de pastille. "" = simple point 12x12
    /// (voir BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Le coin ou se pose la pastille. Defaut : TopRight (en haut
    /// a droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille. null (defaut) = rouge vif #FFE53935
    /// (applique par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille. null (defaut) = blanc
    /// (applique par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box) box.RefreshNeon();
    }

    // Badge (nouveau v38) : les 4 DPs appellent RefreshBadge().
    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box) box.RefreshBadge();
    }
    #endregion

    #region Propriétés

    public System.Collections.IEnumerable ItemsSource
    {
        get => (System.Collections.IEnumerable)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public AutoCompleteFilterMode FilterMode
    {
        get => (AutoCompleteFilterMode)GetValue(FilterModeProperty);
        set => SetValue(FilterModeProperty, value);
    }

    public int MaxSuggestions
    {
        get => (int)GetValue(MaxSuggestionsProperty);
        set => SetValue(MaxSuggestionsProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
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

    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    public Brush SuggestionBackground
    {
        get => (Brush)GetValue(SuggestionBackgroundProperty);
        set => SetValue(SuggestionBackgroundProperty, value);
    }

    public Brush SuggestionForeground
    {
        get => (Brush)GetValue(SuggestionForegroundProperty);
        set => SetValue(SuggestionForegroundProperty, value);
    }

    public Brush SelectedSuggestionBackground
    {
        get => (Brush)GetValue(SelectedSuggestionBackgroundProperty);
        set => SetValue(SelectedSuggestionBackgroundProperty, value);
    }

    public Brush SelectedSuggestionForeground
    {
        get => (Brush)GetValue(SelectedSuggestionForegroundProperty);
        set => SetValue(SelectedSuggestionForegroundProperty, value);
    }

    // ---- Dropdown (nouveau v38) ----

    public Brush? DropdownBackground
    {
        get => (Brush?)GetValue(DropdownBackgroundProperty);
        set => SetValue(DropdownBackgroundProperty, value);
    }

    public Brush? DropdownBorderBrush
    {
        get => (Brush?)GetValue(DropdownBorderBrushProperty);
        set => SetValue(DropdownBorderBrushProperty, value);
    }

    public Thickness DropdownBorderThickness
    {
        get => (Thickness)GetValue(DropdownBorderThicknessProperty);
        set => SetValue(DropdownBorderThicknessProperty, value);
    }

    public CornerRadius? DropdownCornerRadius
    {
        get => (CornerRadius?)GetValue(DropdownCornerRadiusProperty);
        set => SetValue(DropdownCornerRadiusProperty, value);
    }

    public Brush SuggestionHoverBackground
    {
        get => (Brush)GetValue(SuggestionHoverBackgroundProperty);
        set => SetValue(SuggestionHoverBackgroundProperty, value);
    }

    public Brush SuggestionHoverForeground
    {
        get => (Brush)GetValue(SuggestionHoverForegroundProperty);
        set => SetValue(SuggestionHoverForegroundProperty, value);
    }

    // ---- Scrollbar du dropdown (nouveau v53, P27/P30) :
    // transmises au ScrollViewerCustom interne du template de la
    // liste (voir BuildDropDownListTemplate).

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

    public CornerRadius ScrollBarTrackCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarTrackCornerRadiusProperty);
        set => SetValue(ScrollBarTrackCornerRadiusProperty, value);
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

    // ---- Badge (nouveau v38) ----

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

    #region Champs

    private Popup? _popup;
    private Controls.ListBox? _listBox;
    private Border? _glowBorder;

    // Pastille badge (nouveau v38) : créée une seule fois dans
    // OnApplyTemplate, ajoutée à la grille racine.
    private Controls.Border? _badge;

    // Suggestions filtrées (la ListBox est liée à cette collection
    // en code, dans OnApplyTemplate — pas en XAML, parce qu'elle
    // est interne au contrôle).
    private readonly ObservableCollection<object> _suggestions = new();

    // Vrai pendant qu'on pose le Text du choix (ChooseSuggestion) :
    // évite que OnTextChanged relance le filtre et rouvre la Popup.
    private bool _isChoosing;

    // Dernière position du contrôle à l'écran (pour faire suivre la liste).
    // Suivi de la Popup partagé (v59, Lot 2A) : PopupFollowHelper
    // (Common.cs) tient la garde VIE-02, le suivi LayoutUpdated et
    // la fermeture au déchargement — avant, ce mécanisme était
    // recopié dans chaque contrôle à popup.
    private readonly PopupFollowHelper _suiviPopup;

    #endregion

    #region Constructeur

    public AutoCompleteBoxCustom()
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
        // donc le texte doit être sombre, sinon il est invisible dans
        // une fenêtre sombre (Foreground clair hérité sur fond blanc).
        // Posé avec SetValue (valeur locale) : SetCurrentValue perd
        // contre l'héritage. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        // Retrait du parent liste ouverte (v58, VIE-02) : on ferme
        // proprement au déchargement (PopupFollowHelper, Common.cs).
        _suiviPopup = new PopupFollowHelper(this, () => _popup,
            () => { if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false); });
        _suiviPopup.Attacher();

        Template = BuildTemplate();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

    // La lueur est appliquée sur la bordure du champ ("glowBorder"),
    // PAS sur le contrôle entier : le texte reste net (sinon ClearType
    // désactivé + flou).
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

    #region Badge (nouveau v38, contrat comme le Néon)

    // Rendu factorisé dans BadgeHelper (Common.cs) : on ne dessine
    // rien ici, on lui passe les 4 valeurs. Null-guarded (RA6.1) :
    // _badge n'existe qu'après OnApplyTemplate.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #endregion

    #region Suggestions : filtrage et choix

    /// <summary>
    /// Texte à afficher pour un élément : la propriété DisplayMemberPath
    /// si elle est définie, sinon ToString().
    /// Même résolution que le ComboBoxCustom (v57, C8/C18, RA5.8) :
    /// chemins pointés ("Genre.Nom") et indexeurs résolus, et un
    /// getter (ou un ToString) qui lève donne "" au lieu de planter
    /// le filtrage à chaque frappe.
    /// </summary>
    private string GetDisplayText(object? item)
    {
        if (item == null) return string.Empty;
        try
        {
            if (!string.IsNullOrEmpty(DisplayMemberPath))
            {
                object? value = GetPathValue(item, DisplayMemberPath);
                return value?.ToString() ?? string.Empty;
            }
            return item.ToString() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    // Caches de résolution de chemin (nouveau v58, W7) : la
    // recherche PropertyInfo par réflexion (segments du chemin,
    // propriété par (type, nom), indexeurs par type) est faite
    // UNE fois par couple, pas à chaque élément à chaque frappe
    // (GetDisplayText roule sur toute la liste au filtrage).
    // Les absences sont cachées aussi (null) : un chemin
    // introuvable ne relance pas GetProperty à chaque élément.
    // Caches statiques partagés par tous les AutoCompleteBoxCustom :
    // un type ne change pas de propriétés en cours de route.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> _cacheSegmentsChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo? Chaine, PropertyInfo? Entier, bool ChaineAmbigue)> _cacheIndexeursChemin = new();

    /// <summary>
    /// Valeur d'un chemin sur un élément : chemin vide = l'élément
    /// lui-même ; sinon segments pointés ("Genre.Id"), chaque segment
    /// une propriété publique ou un indexeur ("Extra[note]", "[note]").
    /// Null-safe : un maillon null, introuvable ou qui lève donne null.
    /// Sert à DisplayMemberPath (même résolution que le
    /// ComboBoxCustom, RA5.8 ; avant la v57, seul un nom simple
    /// marchait et un getter qui lève plantait le filtrage).
    /// La résolution par segments passe par les caches ci-dessus
    /// (v58, W7) : "Nom.Length" se résout segment par segment
    /// (Nom, puis Length sur la chaîne), comme "Genre.Nom".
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

    // Matérialise ItemsSource sans planter (v58, harmonisation
    // W6/RA5.8 : même garde que MaterializeItems du
    // ComboBoxCustom) : un énumérateur qui lève donne une source
    // vide (aucune suggestion, Popup fermée) au lieu de planter
    // la frappe qui a déclenché le filtrage.
    private static List<object?> MaterialiserSourceSure(System.Collections.IEnumerable? source)
    {
        List<object?> items = new();
        if (source == null) return items;
        try
        {
            foreach (object? item in source) items.Add(item);
        }
        catch
        {
            return new List<object?>();
        }
        return items;
    }

    private bool MatchesFilter(object item, string filtre)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        string texte = GetDisplayText(item);
        return FilterMode == AutoCompleteFilterMode.StartsWith
            ? texte.StartsWith(filtre, StringComparison.OrdinalIgnoreCase)
            : texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Refiltre les suggestions sur le texte courant et ouvre / ferme
    /// la Popup. Champ vide = toutes les suggestions (jusqu'à
    /// MaxSuggestions) : on voit les choix dès le focus, comme la
    /// liste éditable du ComboBoxCustom. La Popup ne s'ouvre que
    /// quand le champ a le focus (sinon, un ItemsSource posé en XAML
    /// l'ouvrirait au chargement de la fenêtre).
    /// </summary>
    private void RefreshSuggestions()
    {
        if (_listBox == null) return;
        // Pendant un choix (ChooseSuggestion) : on ne refiltre pas et
        // on ne rouvre pas — sinon le Focus() du choix relancerait
        // l'ouverture via OnGotFocus (c'était le bug du clic qui ne
        // fermait pas la liste, nouveau v38).
        if (_isChoosing) return;

        _suggestions.Clear();
        if (ItemsSource != null)
        {
            string filtre = Text ?? string.Empty;
            int limite = MaxSuggestions <= 0 ? int.MaxValue : MaxSuggestions;
            foreach (object? item in MaterialiserSourceSure(ItemsSource))
            {
                if (item == null) continue;
                if (_suggestions.Count >= limite) break;
                if (MatchesFilter(item, filtre)) _suggestions.Add(item);
            }
        }

        // Surbrillance : la première suggestion (Entrée la choisit
        // directement, sans flèche).
        _listBox.SelectedIndex = _suggestions.Count > 0 ? 0 : -1;

        if (IsKeyboardFocusWithin || IsFocused)
        {
            SetCurrentValue(IsDropDownOpenProperty, _suggestions.Count > 0);
        }
        else if (_suggestions.Count == 0)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    private object? FirstSuggestion()
    {
        return _suggestions.Count > 0 ? _suggestions[0] : null;
    }

    private void MoveHighlight(int delta)
    {
        if (_listBox == null || _suggestions.Count == 0) return;
        int suivant = _listBox.SelectedIndex + delta;
        if (suivant < 0) suivant = 0;
        if (suivant > _suggestions.Count - 1) suivant = _suggestions.Count - 1;
        _listBox.SelectedIndex = suivant;
        _listBox.ScrollIntoView(_listBox.SelectedItem);
    }

    /// <summary>
    /// Choisit une suggestion : Text = son texte, curseur à la fin,
    /// Popup fermée, événement SuggestionSelected levé avec l'objet
    /// choisi (e.Suggestion). Le focus revient dans le champ (après
    /// un clic dans la Popup, il était dans la liste).
    /// </summary>
    private void ChooseSuggestion(object? suggestion)
    {
        if (suggestion == null) return;
        _isChoosing = true;
        // SetCurrentValue : le choix met à jour la source du
        // Binding TwoWay sur Text au lieu de le détruire (RA2.5).
        SetCurrentValue(TextProperty, GetDisplayText(suggestion));
        CaretIndex = Text.Length;
        SetCurrentValue(IsDropDownOpenProperty, false);
        // Le drapeau reste levé pendant Focus() : OnGotFocus appelle
        // RefreshSuggestions, qui doit IGNORER cet appel (voir le
        // garde en tête de RefreshSuggestions) — sinon la liste se
        // rouvrirait aussitôt (clic / Entrée / Tab). Il ne retombe
        // qu'après, quand le choix est fini.
        Focus();
        _isChoosing = false;
        RaiseEvent(new SuggestionSelectedEventArgs(SuggestionSelectedEvent, suggestion));
    }

    #endregion

    #region Template et événements

    /// <summary>
    /// Se déclenche quand la liste de suggestions s'ouvre
    /// (IsDropDownOpen passe à vrai) (nouveau v58, W16 :
    /// symétrique du DropDownOpened du ComboBoxCustom).
    /// En XAML : DropDownOpened="MonAuto_DropDownOpened".
    /// </summary>
    public static readonly RoutedEvent DropDownOpenedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownOpened),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(AutoCompleteBoxCustom));

    public event RoutedEventHandler DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand la liste de suggestions se ferme
    /// (IsDropDownOpen passe à faux : choix, Échap, clic
    /// extérieur, retrait du parent) (nouveau v58, W16 :
    /// symétrique du DropDownClosed du ComboBoxCustom — avant,
    /// aucun événement public ne signalait la fermeture).
    /// En XAML : DropDownClosed="MonAuto_DropDownClosed".
    /// En code : monAuto.DropDownClosed += (s, e) => Valider(monAuto.Text);
    /// </summary>
    public static readonly RoutedEvent DropDownClosedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownClosed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(AutoCompleteBoxCustom));

    public event RoutedEventHandler DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    /// <summary>
    /// Événement levé quand on choisit une suggestion (clic, ou
    /// Entrée sur la suggestion surlignée). e.Suggestion = l'objet
    /// choisi (tel quel) ; le Text du champ vaut déjà son texte.
    /// </summary>
    public static readonly RoutedEvent SuggestionSelectedEvent = EventManager.RegisterRoutedEvent(
        nameof(SuggestionSelected), RoutingStrategy.Bubble, typeof(SuggestionSelectedEventHandler), typeof(AutoCompleteBoxCustom));

    public event SuggestionSelectedEventHandler SuggestionSelected
    {
        add => AddHandler(SuggestionSelectedEvent, value);
        remove => RemoveHandler(SuggestionSelectedEvent, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_popup != null) { _popup.Opened -= Popup_Opened; _popup.Closed -= Popup_Closed; }
        if (_listBox != null)
        {
            _listBox.PreviewMouseLeftButtonUp -= ListBox_PreviewMouseLeftButtonUp;
            _listBox.KeyDown -= ListBox_KeyDown;
        }

        _popup = Template.FindName("popup", this) as Popup;
        _listBox = Template.FindName("listBox", this) as Controls.ListBox;
        _glowBorder = Template.FindName("glowBorder", this) as Border;

        if (_popup != null)
        {
            _popup.PlacementTarget = this;
            _popup.Opened += Popup_Opened;
            _popup.Closed += Popup_Closed;
        }
        if (_listBox != null)
        {
            _listBox.ItemsSource = _suggestions;
            _listBox.PreviewMouseLeftButtonUp += ListBox_PreviewMouseLeftButtonUp;
            _listBox.KeyDown += ListBox_KeyDown;
            // Style des lignes : couleurs de ce contrôle-ci
            // (Source = this) — la liste est dans un Popup, un
            // FindAncestor ne traverserait pas sa frontière.
            _listBox.ItemContainerStyle = BuildSuggestionItemStyle();
        }

        // Pastille badge (nouveau v38) : créée une seule fois,
        // ajoutée à la grille racine (au-dessus du champ, elle
        // dépasse de 10 px — une Grid ne rogne pas ses enfants).
        // Si le template est réappliqué, on la rattache à la
        // nouvelle grille au lieu d'en ajouter une deuxième.
        Grid? rootGrid = Template.FindName("fieldGrid", this) as Grid;
        if (rootGrid != null)
        {
            if (_badge == null) _badge = BadgeHelper.CreateBadge();
            if (_badge.Parent is Grid oldParent && oldParent != rootGrid) oldParent.Children.Remove(_badge);
            if (_badge.Parent == null) rootGrid.Children.Add(_badge);
        }

        RefreshSuggestions();
        RefreshNeon();
        RefreshBadge();
    }

    // Focus (nouveau v38) : entrer dans le champ ouvre la liste —
    // champ vide = toutes les suggestions (MatchesFilter accepte le
    // filtre vide, RefreshSuggestions n'ouvre que si le champ a le
    // focus). Après un choix, le garde _isChoosing de
    // RefreshSuggestions empêche la réouverture par le Focus() du choix.
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        RefreshSuggestions();
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        if (_isChoosing) return;
        RefreshSuggestions();
    }

    // Clavier (RA4.3 : on passe par PreviewKeyDown pour devancer la
    // base — sinon Entrée / Échap agiraient après elle). La base
    // TextBox ne gère ni Haut/Bas ni Échap ici, mais le Preview
    // garantit que le choix (Entrée) ne tombe pas dans un TextChanged
    // / une validation avant d'avoir fermé la Popup.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled) return;

        if (IsDropDownOpen)
        {
            if (e.Key == Key.Down)
            {
                MoveHighlight(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                MoveHighlight(-1);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                ChooseSuggestion(_listBox?.SelectedItem ?? FirstSuggestion());
                e.Handled = true;
            }
            // Tab (nouveau v38) : comme Entrée — choisit la suggestion
            // surlignée et ne déplace PAS le focus (e.Handled = true).
            // Sans suggestion surlignée, on laisse Tab déplacer le focus.
            else if (e.Key == Key.Tab)
            {
                object? choix = _listBox?.SelectedItem ?? FirstSuggestion();
                if (choix != null)
                {
                    ChooseSuggestion(choix);
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.Escape)
            {
                SetCurrentValue(IsDropDownOpenProperty, false);
                e.Handled = true;
            }
        }
        else if (e.Key == Key.Down)
        {
            // Liste fermée : Bas rouvre les suggestions s'il y en a.
            RefreshSuggestions();
            if (_suggestions.Count > 0)
            {
                SetCurrentValue(IsDropDownOpenProperty, true);
                e.Handled = true;
            }
        }
    }

    // Clic dans la liste : si c'est sur un élément, on le choisit
    // (la sélection est déjà posée par le clic). Un clic dans le vide
    // (sous les éléments) ne choisit rien et ne ferme pas.
    // (ChooseSuggestion ferme la Popup — nouveau v38 : le Focus() du
    // choix ne la rouvre plus, voir le garde de RefreshSuggestions.)
    private void ListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_listBox == null) return;
        DependencyObject? clicked = e.OriginalSource as DependencyObject;
        if (clicked != null && ItemsControl.ContainerFromElement(_listBox, clicked) != null)
        {
            ChooseSuggestion(_listBox.SelectedItem);
        }
    }

    // Entrée = choisir la sélection, Échap = fermer sans changer
    // (quand le focus est dans la liste, après un clic dedans).
    private void ListBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ChooseSuggestion(_listBox?.SelectedItem ?? FirstSuggestion());
            e.Handled = true;
        }
        // Tab (nouveau v38) : comme Entrée (focus dans la liste).
        else if (e.Key == Key.Tab)
        {
            object? choix = _listBox?.SelectedItem ?? FirstSuggestion();
            if (choix != null)
            {
                ChooseSuggestion(choix);
                e.Handled = true;
            }
        }
        else if (e.Key == Key.Escape)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
    }

    // La liste doit suivre le champ quand on défile (un Popup ne le
    // fait pas tout seul : c'est une fenêtre à part). On surveille
    // la position tant que la liste est ouverte.
    // (Mécanisme partagé : PopupFollowHelper, Common.cs.)
    private void Popup_Opened(object? sender, EventArgs e)
    {
        _suiviPopup.DemarrerSuivi();
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        _suiviPopup.ArreterSuivi();
    }

    // Style des lignes de suggestions : même principe que la liste du
    // ComboBoxCustom (Border + ContentPresenter + trigger de
    // sélection), mais les couleurs viennent de CE contrôle-ci
    // (Source = this).
    private Style BuildSuggestionItemStyle()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        Style style = new(typeof(Controls.ListBoxItem));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BackgroundProperty,
            new WPF.Data.Binding(nameof(SuggestionBackground)) { Source = this }));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BorderBrushProperty,
            new WPF.Data.Binding(nameof(SuggestionBackground)) { Source = this }));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BorderThicknessProperty,
            new Thickness(1)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.PaddingProperty,
            new Thickness(8, 6, 8, 6)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.MarginProperty,
            new Thickness(0, 0, 0, 4)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.HorizontalContentAlignmentProperty,
            WPF.HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(SuggestionForeground)) { Source = this }));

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
        // Les lignes suivent le CornerRadius du champ (comme le cadre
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

        // Survolé (nouveau v38) : fond + texte pilotés par
        // SuggestionHoverBackground / SuggestionHoverForeground
        // (bleu très clair #FFE5F1FB + texte noir par défaut, comme
        // en v37 où ils étaient fixés ici). Le texte DOIT devenir
        // noir par défaut : sinon un texte blanc resterait blanc sur
        // le fond clair du survol = illisible. La sélection gagne
        // toujours sur le survol (trigger ajouté après).
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = new WPF.Data.Binding(nameof(SuggestionHoverBackground)) { Source = this }
        });
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = new WPF.Data.Binding(nameof(SuggestionHoverForeground)) { Source = this }
        });
        itemTemplate.Triggers.Add(hoverTrigger);

        // Sélectionné (surligné) : fond + texte pilotés par les
        // propriétés du contrôle (cyan + texte noir par défaut).
        Trigger selectedTrigger = new()
        {
            Property = Controls.ListBoxItem.IsSelectedProperty,
            Value = true
        };
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = new WPF.Data.Binding(nameof(SelectedSuggestionBackground)) { Source = this }
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "itemBorder",
            Value = new WPF.Data.Binding(nameof(SelectedSuggestionBackground)) { Source = this }
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = new WPF.Data.Binding(nameof(SelectedSuggestionForeground)) { Source = this }
        });
        itemTemplate.Triggers.Add(selectedTrigger);

        style.Setters.Add(new Setter(Controls.Control.TemplateProperty, itemTemplate));

        return style;
    }

    /// <summary>
    /// Template de la ListBox de la liste de suggestions (nouveau
    /// v53, P27/P30) : reprend le gabarit par défaut de la ListBox
    /// WPF (une bordure + un ScrollViewer + un ItemsPresenter), en
    /// remplaçant le ScrollViewer par un ScrollViewerCustom : c'est
    /// lui qui donne la scrollbar custom à la liste. Les 12
    /// propriétés de scrollbar viennent de CE contrôle-ci
    /// (Source = this) : la liste est dans un Popup, un FindAncestor
    /// ne traverserait pas sa frontière (même raison que les couleurs
    /// de suggestions, voir BuildSuggestionItemStyle). La bordure est
    /// invisible (fond transparent, pas de bordure — posés dans
    /// BuildTemplate) : le cadre visible de la liste reste dropBorder.
    ///
    /// Limites connues (documentées, pas des oublis) : le trigger
    /// IsGrouping du gabarit WPF d'origine n'est pas repris (une
    /// liste groupée s'affiche sans ses en-têtes de groupe) et le
    /// trigger IsEnabled non plus (l'AutoCompleteBox désactivé est
    /// déjà estompé par son propre trigger, et la liste ne peut pas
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
        // CornerRadius du champ, comme le cadre externe (dropBorder)
        // — sinon le rectangle intérieur a les coins vifs en bas.
        // Source = this : le TemplatedParent ici est la ListBox, qui
        // n'a pas de CornerRadius.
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
            ScrollViewerCustom.ScrollBarTrackCornerRadiusProperty,
            new WPF.Data.Binding(nameof(ScrollBarTrackCornerRadius)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ScrollBarOpacityProperty,
            new WPF.Data.Binding(nameof(ScrollBarOpacity)) { Source = this });
        scroll.SetBinding(
            ScrollViewerCustom.ShowArrowButtonsProperty,
            new WPF.Data.Binding(nameof(ShowArrowButtons)) { Source = this });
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
    /// Largeur désirée fixe (v58, harmonisation RA5.8 — même
    /// principe que PasswordRevealCustom, demande de Samuel :
    /// « même principe pour toutes les zones de texte »). Avant,
    /// le plafond MinWidth ne s'appliquait que si le conteneur
    /// donnait une largeur infinie ; avec une largeur finie
    /// (StackPanel, colonne Auto mesurée finie...), la largeur
    /// désirée suivait le texte tapé et le champ grandissait.
    /// Maintenant, quand Width est Auto, la largeur désirée est
    /// MinWidth (200 par défaut, RA5.7), quelle que soit la
    /// contrainte : le contenu ne pilote plus jamais la
    /// largeur, le texte défile dans le champ interne (PART_ContentHost, défilement natif du TextBox de base). Width explicite : inchangé (le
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

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure du champ (c'est elle
        //   qui porte la lueur néon).
        // - "grid" : le contenu (texte d'aide + texte), SANS effet
        //   -> reste net et lisible.
        // - "popup" : la liste de suggestions (fenêtre flottante, ne
        //   prend pas de place dans la mise en page).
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

        // Grille de contenu : le texte. Marge = le Padding du
        // contrôle (rien ne touche les coins arrondis).
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        // Texte d'aide : visible seulement quand le champ est vide
        // (trigger sur Text = ""). Ne capte pas les clics : on peut
        // cliquer "à travers" pour mettre le focus dans le champ.
        FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
        watermark.Name = "watermark";
        watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
        watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        // Toujours un peu transparente (0,6), comme un vrai placeholder :
        // la couleur se choisit avec WatermarkColor, la transparence est fixe.
        watermark.SetValue(UIElement.OpacityProperty, 0.6);
        watermark.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        // Aligné avec le curseur : le texte est décalé d'un Padding vers
        // la droite (le champ applique son Padding deux fois : une fois
        // par la marge du modèle, une fois en interne), alors que le
        // watermark n'en a qu'un. On lui ajoute donc un Padding à gauche
        // égal au Padding du champ, sinon le curseur tombe au milieu de
        // la première lettre du texte d'aide.
        watermark.SetBinding(
            Controls.TextBlock.PaddingProperty,
            new WPF.Data.Binding("Padding.Left")
            {
                RelativeSource = templatedParent,
                Converter = new DoubleToLeftMarginConverter()
            });

        // PART_ContentHost : partie obligatoire de TextBoxBase.
        // C'est ce ScrollViewer qui affiche et édite le texte.
        FrameworkElementFactory scroll = new(typeof(Controls.ScrollViewer));
        scroll.Name = "PART_ContentHost";
        scroll.SetValue(FrameworkElement.FocusableProperty, false);

        grid.AppendChild(watermark);
        grid.AppendChild(scroll);
        rootGrid.AppendChild(border);
        rootGrid.AppendChild(grid);

        // La liste de suggestions : une Popup (fenêtre flottante) avec
        // un ListBox dedans. StaysOpen=false : un clic ailleurs la ferme.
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
        // Cadre du dropdown (nouveau v38) : fond = DropdownBackground,
        // sinon SuggestionBackground (v37) ; bordure = DropdownBorderBrush,
        // sinon BorderBrush du champ (gris #FFABADB3 par défaut) ;
        // coins = DropdownCornerRadius, sinon CornerRadius du champ.
        MultiBinding dropBackgroundBinding = new() { Converter = new FirstNonNullBrushConverter() };
        dropBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownBackground)) { RelativeSource = templatedParent });
        dropBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(SuggestionBackground)) { RelativeSource = templatedParent });
        dropBorder.SetBinding(
            Controls.Border.BackgroundProperty, dropBackgroundBinding);
        MultiBinding dropBorderBrushBinding = new() { Converter = new FirstNonNullBrushConverter() };
        dropBorderBrushBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownBorderBrush)) { RelativeSource = templatedParent });
        dropBorderBrushBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        dropBorder.SetBinding(
            Controls.Border.BorderBrushProperty, dropBorderBrushBinding);
        dropBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(DropdownBorderThickness)) { RelativeSource = templatedParent });
        MultiBinding dropCornerRadiusBinding = new() { Converter = new FirstNonNullCornerRadiusConverter() };
        dropCornerRadiusBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownCornerRadius)) { RelativeSource = templatedParent });
        dropCornerRadiusBinding.Bindings.Add(new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
        dropBorder.SetBinding(
            Controls.Border.CornerRadiusProperty, dropCornerRadiusBinding);

        FrameworkElementFactory listBox = new(typeof(Controls.ListBox));
        listBox.Name = "listBox";
        listBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        listBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        listBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        listBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        listBox.SetBinding(
            Controls.ItemsControl.DisplayMemberPathProperty,
            new WPF.Data.Binding(nameof(DisplayMemberPath)) { RelativeSource = templatedParent });
        listBox.SetBinding(
            FrameworkElement.MaxHeightProperty,
            new WPF.Data.Binding(nameof(MaxDropDownHeight)) { RelativeSource = templatedParent });
        // Template de la liste (nouveau v53, P27/P30) : la ListBox
        // WPF d'origine, mais avec un ScrollViewerCustom dedans
        // (voir BuildDropDownListTemplate) au lieu de son
        // ScrollViewer par défaut — c'est lui qui porte la
        // scrollbar custom. Le reste (sélection, focus, clavier)
        // ne change pas : le style des lignes est toujours posé
        // en code dans OnApplyTemplate (BuildSuggestionItemStyle).
        // Virtualisation explicite (v59, Lot 2A) : posée ici, pas
        // héritée du style ListBox de l'hôte — un style global sans
        // virtualisation transformait silencieusement une liste de
        // 100 000 items en gel. Recycling : les conteneurs sont
        // réutilisés au défilement (templates de ligne sans état).
        listBox.SetValue(Controls.VirtualizingStackPanel.IsVirtualizingProperty, true);
        listBox.SetValue(Controls.VirtualizingStackPanel.VirtualizationModeProperty, Controls.VirtualizationMode.Recycling);
        listBox.SetValue(Controls.Control.TemplateProperty, BuildDropDownListTemplate());

        dropBorder.AppendChild(listBox);
        popup.AppendChild(dropBorder);
        rootGrid.AppendChild(popup);

        Controls.ControlTemplate template = new(typeof(AutoCompleteBoxCustom));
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

        // Liste ouverte : on garde la bordure de focus tant qu'elle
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

        // Champ vide : le texte d'aide apparaît.
        Trigger emptyTrigger = new()
        {
            Property = TextProperty,
            Value = ""
        };
        emptyTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "watermark",
            Value = Visibility.Visible
        });
        template.Triggers.Add(emptyTrigger);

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

    #endregion

    // Convertisseur multi-valeurs (nouveau v38) : renvoie la première
    // valeur CornerRadius non nulle (DropdownCornerRadius, sinon le
    // CornerRadius du champ). Utilisé par le cadre du dropdown.
    private sealed class FirstNonNullCornerRadiusConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            foreach (object v in values)
            {
                if (v is CornerRadius cornerRadius) return cornerRadius;
            }
            return DependencyProperty.UnsetValue;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
