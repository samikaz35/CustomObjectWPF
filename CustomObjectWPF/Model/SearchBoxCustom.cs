// CustomObjectWPF — SearchBoxCustom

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
/// Champ de recherche : un TextBox avec une loupe à gauche, un bouton
/// effacer (X) à droite qui n'apparaît que quand il y a du texte, et
/// un texte d'aide (Watermark, ex. "Rechercher...") quand le champ
/// est vide. La touche Entrée déclenche l'événement Search.
/// La loupe et le X sont des images intégrées en base64 dans le .cs
/// (comme les yeux) : le fichier voyage seul, sans dossier d'images.
/// IconColor / ClearIconColor les teintent, SearchIcon / ClearIcon
/// les remplacent par tes propres images.
/// La scrollbar de la liste de suggestions se customise avec les 12
/// propriétés ScrollBar* (nouveau v53, P30) : mêmes noms et mêmes
/// défauts que ScrollViewerCustom (RA5.8).
/// </summary>
public class SearchBoxCustom : Controls.TextBox
{
    #region Dependency Properties

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif.
    /// Les ronds de survol derrière la loupe / le X suivent ce rayon.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(SearchBoxCustom),
            new PropertyMetadata(new CornerRadius(10), OnCornerRadiusChanged));

    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom control) control.RefreshIconButtonCornerRadius();
    }

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur de la loupe (teinte de l'image intégrée). null
    /// (défaut) = noire.
    /// </summary>
    public static readonly DependencyProperty IconColorProperty =
        DependencyProperty.Register(
            nameof(IconColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnIconColorChanged));

    /// <summary>
    /// Couleur de la loupe quand la souris est dessus. null
    /// (défaut) = IconColor (pas de changement au survol).
    /// </summary>
    public static readonly DependencyProperty IconHoverColorProperty =
        DependencyProperty.Register(
            nameof(IconHoverColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnIconColorChanged));

    /// <summary>
    /// Couleur du X (effacer), teinte de l'image intégrée.
    /// null (défaut) = noire.
    /// </summary>
    public static readonly DependencyProperty ClearIconColorProperty =
        DependencyProperty.Register(
            nameof(ClearIconColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnClearIconColorChanged));

    /// <summary>
    /// Couleur du X quand la souris est dessus. null
    /// (défaut) = ClearIconColor (pas de changement au survol).
    /// </summary>
    public static readonly DependencyProperty ClearIconHoverColorProperty =
        DependencyProperty.Register(
            nameof(ClearIconHoverColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnClearIconColorChanged));

    /// <summary>
    /// Fond du cercle derrière la loupe quand la souris est dessus.
    /// null (défaut) = le voile gris par défaut (noir à 12 %).
    /// Mets une couleur (ex. : "LightBlue") pour changer le survol,
    /// Transparent pour l'enlever. Comme HoverBackground du ButtonCustom.
    /// </summary>
    public static readonly DependencyProperty SearchIconHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(SearchIconHoverBackground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnSearchIconHoverBackgroundChanged));

    public Brush? SearchIconHoverBackground
    {
        get => (Brush?)GetValue(SearchIconHoverBackgroundProperty);
        set => SetValue(SearchIconHoverBackgroundProperty, value);
    }

    private static void OnSearchIconHoverBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom control) control.RefreshSearchButtonBackground();
    }

    /// <summary>
    /// Fond du cercle derrière le X quand la souris est dessus.
    /// null (défaut) = le voile gris par défaut (noir à 12 %).
    /// Comme SearchIconHoverBackground, mais pour le bouton effacer.
    /// </summary>
    public static readonly DependencyProperty ClearIconHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ClearIconHoverBackground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnClearIconHoverBackgroundChanged));

    public Brush? ClearIconHoverBackground
    {
        get => (Brush?)GetValue(ClearIconHoverBackgroundProperty);
        set => SetValue(ClearIconHoverBackgroundProperty, value);
    }

    private static void OnClearIconHoverBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom control) control.RefreshClearButtonBackground();
    }

    /// <summary>
    /// Image de la loupe. Défaut = la loupe noire intégrée en base64
    /// (voir la région "Images intégrées"). Mets ton propre PNG pour
    /// la remplacer. Teintée par IconColor (couleur pleine seulement ;
    /// une image non bitmap s'affiche telle quelle, non teintée).
    /// null = pas de loupe du tout.
    /// </summary>
    public static readonly DependencyProperty SearchIconProperty =
        DependencyProperty.Register(
            nameof(SearchIcon),
            typeof(Media.ImageSource),
            typeof(SearchBoxCustom),
            new PropertyMetadata(EmbeddedIcon(SearchIconBase64), OnSearchIconChanged));

    /// <summary>
    /// Image du X (effacer). Défaut = le X noir intégré en base64
    /// (voir la région "Images intégrées"). Mets ton propre PNG pour
    /// le remplacer. Teinté par ClearIconColor (couleur pleine
    /// seulement ; une image non bitmap s'affiche telle quelle).
    /// null = pas de X du tout.
    /// </summary>
    public static readonly DependencyProperty ClearIconProperty =
        DependencyProperty.Register(
            nameof(ClearIcon),
            typeof(Media.ImageSource),
            typeof(SearchBoxCustom),
            new PropertyMetadata(EmbeddedIcon(ClearIconBase64), OnClearIconChanged));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide (ex. "Rechercher...").
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(SearchBoxCustom),
            new PropertyMetadata("Rechercher..."));

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(SearchBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(SearchBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(SearchBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // ---- Autocomplétion (nouveau v37) : mêmes suggestions que
    // AutoCompleteBoxCustom, dans la barre de recherche. Voir la
    // région "Autocomplétion (nouveau v37)" plus bas. ----

    /// <summary>
    /// La liste des éléments à proposer en suggestion pendant qu'on
    /// tape. Chaque élément est affiché via DisplayMemberPath
    /// (si défini) ou ToString(). null (défaut) = pas de suggestions.
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(
            nameof(ItemsSource),
            typeof(System.Collections.IEnumerable),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnSuggestionSourceChanged));

    private static void OnSuggestionSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom box) box.RefreshSuggestions();
    }

    /// <summary>
    /// Chemin de la propriété à afficher pour chaque suggestion
    /// (ex. "Nom", ou pointé "Genre.Nom", ou avec indexeur
    /// "Extra[note]"). null (défaut) = ToString() de l'élément.
    /// Null-safe comme le ComboBoxCustom / AutoCompleteBoxCustom :
    /// un maillon null, introuvable ou dont le getter lève donne
    /// un texte vide, sans planter le filtrage (v57, C8/C18).
    /// </summary>
    public static readonly DependencyProperty DisplayMemberPathProperty =
        DependencyProperty.Register(
            nameof(DisplayMemberPath),
            typeof(string),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnSuggestionSourceChanged));

    /// <summary>
    /// Comment le texte tapé filtre les suggestions : Contains
    /// (défaut : la suggestion contient le texte) ou StartsWith
    /// (la suggestion commence par le texte). Insensible à la casse.
    /// (Enum AutoCompleteFilterMode, dans AutoCompleteBoxCustom.cs.)
    /// </summary>
    public static readonly DependencyProperty FilterModeProperty =
        DependencyProperty.Register(
            nameof(FilterMode),
            typeof(AutoCompleteFilterMode),
            typeof(SearchBoxCustom),
            new PropertyMetadata(AutoCompleteFilterMode.Contains, OnSuggestionSourceChanged));

    /// <summary>
    /// Nombre max de suggestions affichées. 0 (défaut) = pas de limite.
    /// Un nombre négatif est traité comme 0 (pas de limite).
    /// </summary>
    public static readonly DependencyProperty MaxSuggestionsProperty =
        DependencyProperty.Register(
            nameof(MaxSuggestions),
            typeof(int),
            typeof(SearchBoxCustom),
            new PropertyMetadata(0, OnSuggestionSourceChanged));

    /// <summary>
    /// La liste de suggestions est-elle ouverte ? (lecture/écriture
    /// en code/XAML, comme IsDropDownOpen du ComboBoxCustom.)
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(SearchBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Hauteur max de la liste de suggestions (au-delà, elle défile).
    /// Défaut : 200. (Comme MaxDropDownHeight du ComboBoxCustom.)
    /// </summary>
    public static readonly DependencyProperty MaxDropDownHeightProperty =
        DependencyProperty.Register(
            nameof(MaxDropDownHeight),
            typeof(double),
            typeof(SearchBoxCustom),
            new PropertyMetadata(200.0));

    /// <summary>
    /// Fond d'une suggestion dans la liste. Défaut : blanc.
    /// </summary>
    public static readonly DependencyProperty SuggestionBackgroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionBackground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(Media.Brushes.White));

    /// <summary>
    /// Couleur du texte d'une suggestion dans la liste. Défaut : noir.
    /// </summary>
    public static readonly DependencyProperty SuggestionForegroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionForeground),
            typeof(Brush),
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
    /// Fond du cadre du dropdown (la boite autour de la liste) ET
    /// des items (v53, P13 : avant, les items gardaient
    /// SuggestionBackground même quand on posait cette couleur).
    /// null (defaut) = SuggestionBackground (blanc par defaut) :
    /// le cadre et les items partagent le meme fond, comme en v37.
    /// </summary>
    public static readonly DependencyProperty DropdownBackgroundProperty =
        DependencyProperty.Register(
            nameof(DropdownBackground),
            typeof(Brush),
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Epaisseur de la bordure du cadre du dropdown. Defaut : 1
    /// (comme en v37, ou elle etait fixee a 1 dans le template).
    /// </summary>
    public static readonly DependencyProperty DropdownBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(DropdownBorderThickness),
            typeof(Thickness),
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    // ---- Scrollbar de la liste de suggestions (nouveau v53, P30) :
    // les 12 propriétés de ScrollViewerCustom, exposées ici pour
    // qu'on puisse customiser la scrollbar de la liste directement
    // depuis la SearchBox. Elles sont envoyées telles quelles au
    // ScrollViewerCustom interne du template de la liste (voir
    // BuildDropDownListTemplate, bindings Source = this : la liste
    // est dans un Popup, un FindAncestor ne traverserait pas sa
    // frontière). Pas de callback ici : les bindings propagent les
    // changements tout seuls, sans rien reconstruire. Mêmes noms,
    // mêmes types, mêmes défauts que sur ScrollViewerCustom
    // (un seul design de scrollbar, RA5.8). ----

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste de suggestions. Défaut : gris clair
    /// #FFC8C8C8 (voir ScrollViewerCustom.DefaultScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarThumbBrush),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush));

    /// <summary>
    /// Couleur de la piste de la scrollbar de la liste de suggestions. Défaut : gris très clair
    /// #FFF0F0F0 (voir ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste de suggestions au survol. Défaut :
    /// gris moyen #FFA8A8A8 (voir ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste de suggestions pendant le drag.
    /// Défaut : gris foncé #FF808080 (voir
    /// ScrollViewerCustom.DefaultScrollBarPressedBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarPressedBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarPressedBrush),
            typeof(Brush),
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth));

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar de la liste de suggestions. Défaut : 6
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity));

    /// <summary>
    /// Affiche des flèches aux deux bouts de la scrollbar de la liste de suggestions (haut /
    /// bas) pour défiler ligne par ligne. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty ShowArrowButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowArrowButtons),
            typeof(bool),
            typeof(SearchBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Coins arrondis de la PISTE de la scrollbar de la liste de suggestions
    /// (la barre extérieure, pas la pastille). Défaut : 6,
    /// comme la pastille (voir
    /// ScrollViewerCustom.DefaultScrollBarCornerRadius) : la barre
    /// forme une pilule — c'est le correctif de P17 (la scrollbar
    /// du dropdown paraissait « mal arrondie »).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackCornerRadius),
            typeof(CornerRadius),
            typeof(SearchBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste de suggestions (quand
    /// ShowArrowButtons est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste de suggestions quand
    /// la souris est dessus. null (défaut) = garde
    /// ScrollBarArrowBackground.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowHoverBackground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur des triangles des flèches de la scrollbar de la liste de suggestions
    /// (quand ShowArrowButtons est vrai). null (défaut) =
    /// la couleur de la pastille (ScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowForegroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowForeground),
            typeof(Brush),
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Le coin ou se pose la pastille. Defaut : TopRight (en haut
    /// a droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(SearchBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille. null (defaut) = rouge vif #FFE53935
    /// (applique par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille. null (defaut) = blanc
    /// (applique par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(SearchBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    #endregion

    #region Propriétés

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

    public Brush IconColor
    {
        get => (Brush)GetValue(IconColorProperty);
        set => SetValue(IconColorProperty, value);
    }

    public Brush IconHoverColor
    {
        get => (Brush)GetValue(IconHoverColorProperty);
        set => SetValue(IconHoverColorProperty, value);
    }

    public Brush ClearIconColor
    {
        get => (Brush)GetValue(ClearIconColorProperty);
        set => SetValue(ClearIconColorProperty, value);
    }

    public Brush ClearIconHoverColor
    {
        get => (Brush)GetValue(ClearIconHoverColorProperty);
        set => SetValue(ClearIconHoverColorProperty, value);
    }

    public Media.ImageSource SearchIcon
    {
        get => (Media.ImageSource)GetValue(SearchIconProperty);
        set => SetValue(SearchIconProperty, value);
    }

    public Media.ImageSource ClearIcon
    {
        get => (Media.ImageSource)GetValue(ClearIconProperty);
        set => SetValue(ClearIconProperty, value);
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

    // ---- Autocomplétion (nouveau v37) ----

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

    // ---- Scrollbar de la liste de suggestions (nouveau v53, P30) :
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

    #endregion

    #region Champs

    private Controls.Button? _clearButton;
    private Controls.Button? _searchButton;
    private Controls.Border? _searchButtonBorder;
    private Controls.Border? _clearButtonBorder;

    private Controls.Image? _searchImage;
    private Controls.Image? _clearImage;
    private bool _isSearchIconHovered;
    private bool _isClearIconHovered;

    // ---- Autocomplétion (nouveau v37) ----
    private Popup? _suggestionPopup;
    private Controls.ListBox? _suggestionListBox;

    // Pastille badge (nouveau v38) : créée une seule fois dans
    // OnApplyTemplate, ajoutée à la grille racine.
    private Controls.Border? _badge;

    // Suggestions filtrées (la ListBox est liée à cette collection
    // en code, dans OnApplyTemplate — pas en XAML, parce qu'elle
    // est interne au contrôle).
    private readonly ObservableCollection<object> _suggestions = new();

    // Vrai pendant qu'on pose le Text du choix (ChooseSuggestion) :
    // évite que OnTextChanged relance le filtre et rouvre la Popup.
    private bool _isChoosingSuggestion;

    // Dernière position du contrôle à l'écran (pour faire suivre la liste).
    private Point _dernierePositionSuggestion;

    #endregion


    #region Images intégrées (base64)

    // Loupe + X noirs (512x512, fond transparent), intégrés dans le
    // .cs pour que le fichier voyage seul, sans dossier d'images —
    // exactement comme les yeux dans PasswordRevealCustom.
    // Pour régénérer une icône (après l'avoir redessinée en noir
    // sur fond transparent) :
    //   [Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\...\loupe.png"))
    // puis remplacer le contenu de la constante (découpé en
    // morceaux de 100 caractères).
    private const string SearchIconBase64 =
        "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";

    private const string ClearIconBase64 =
        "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" +
        "AAAAgM7+C00hSJwYqkBDAAAAAElFTkSuQmCC";

    /// <summary>
    /// Construit une ImageSource à partir d'une image en base64.
    /// (Même principe que EmbeddedEyeImage dans PasswordRevealCustom.)
    /// </summary>
    private static Media.ImageSource EmbeddedIcon(string base64)
    {
        byte[] bytes = System.Convert.FromBase64String(base64);
        using System.IO.MemoryStream stream = new(bytes);
        Media.Imaging.BitmapImage image = new();
        image.BeginInit();
        image.CacheOption = Media.Imaging.BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    #endregion

    #region Constructeur

    public SearchBoxCustom()
    {
        // Mêmes défauts classiques que les mots de passe (fond blanc,
        // bordure grise, taille de base) : un TextBox n'a pas de
        // Background/BorderBrush par défaut quand on remplace son
        // template. Posés avec SetCurrentValue : un Style ou une
        // valeur en XAML reprend le dessus normalement.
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

        // Retrait du parent liste ouverte (v58, VIE-02) : on ferme
        // proprement au déchargement (voir OnUnloadedFermerPopup).
        Unloaded += OnUnloadedFermerPopup;

        Template = BuildTemplate();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom box)
        {
            box.RefreshNeon();
        }
    }

    // Badge (nouveau v38) : les 4 DPs appellent RefreshBadge().
    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom box) box.RefreshBadge();
    }

    private static void OnSearchIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom box)
        {
            box.RefreshSearchIcon();
        }
    }

    private static void OnClearIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom box)
        {
            box.RefreshClearIcon();
        }
    }

    private static void OnIconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom box)
        {
            box.RefreshSearchIcon();
        }
    }

    private static void OnClearIconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom box)
        {
            box.RefreshClearIcon();
        }
    }

    private void SearchButton_MouseEnter(object sender, MouseEventArgs e)
    {
        _isSearchIconHovered = true;
        RefreshSearchIcon();
        RefreshSearchButtonBackground();
    }

    private void SearchButton_MouseLeave(object sender, MouseEventArgs e)
    {
        _isSearchIconHovered = false;
        RefreshSearchIcon();
        RefreshSearchButtonBackground();
    }

    private void ClearButton_MouseEnter(object sender, MouseEventArgs e)
    {
        _isClearIconHovered = true;
        RefreshClearIcon();
        RefreshClearButtonBackground();
    }

    private void ClearButton_MouseLeave(object sender, MouseEventArgs e)
    {
        _isClearIconHovered = false;
        RefreshClearIcon();
        RefreshClearButtonBackground();
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

    // La lueur est appliquée sur la bordure du champ ("glowBorder"),
    // PAS sur le contrôle entier : le texte reste net (sinon ClearType
    // désactivé + flou).
    private Border? _glowBorder;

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

    #region Icônes intégrées (comme les yeux)

    /// <summary>
    /// Recolore une icône : les pixels opaques prennent la couleur,
    /// l'alpha est gardé (la forme et les bords adoucis restent
    /// identiques). Ne marche qu'avec une couleur pleine
    /// (SolidColorBrush) ; sinon l'image d'origine est gardée.
    /// Une image qui n'est pas un bitmap (ex. DrawingImage) est
    /// affichée telle quelle (non teintée).
    /// (Même principe que l'œil teinté dans PasswordRevealCustom.)
    /// </summary>
    private static Media.ImageSource? TintedIconImage(Media.ImageSource? source, Brush? brush)
    {
        if (source == null) return null;
        if (source is not Media.Imaging.BitmapSource bitmap) return source;
        if (brush is not SolidColorBrush solid) return bitmap;

        Media.Imaging.FormatConvertedBitmap converted =
            new(bitmap, Media.PixelFormats.Bgra32, null, 0);
        int width = converted.PixelWidth;
        int height = converted.PixelHeight;
        int stride = width * 4;
        byte[] pixels = new byte[height * stride];
        converted.CopyPixels(pixels, stride, 0);

        Media.Color tint = solid.Color;
        for (int n = 0; n < pixels.Length; n += 4)
        {
            if (pixels[n + 3] > 0)
            {
                pixels[n] = tint.B;
                pixels[n + 1] = tint.G;
                pixels[n + 2] = tint.R;
            }
        }

        Media.Imaging.BitmapSource tinted = Media.Imaging.BitmapSource.Create(
            width, height, converted.DpiX, converted.DpiY,
            Media.PixelFormats.Bgra32, null, pixels, stride);
        tinted.Freeze();
        return tinted;
    }

    /// <summary>
    /// Loupe : l'image (intégrée par défaut, ou ton image via
    /// SearchIcon), teintée par IconColor (noire si non définie).
    /// </summary>
    private void RefreshSearchIcon()
    {
        if (_searchImage == null) return;
        // Au survol, IconHoverColor gagne sur IconColor (comme EyeHoverColor).
        Brush? couleur = _isSearchIconHovered && IconHoverColor != null ? IconHoverColor : IconColor;
        _searchImage.Source = TintedIconImage(SearchIcon, couleur);
        _searchImage.Visibility = SearchIcon == null ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// X : l'image (intégrée par défaut, ou ton image via ClearIcon),
    /// teintée par ClearIconColor (noire si non définie).
    /// </summary>
    private void RefreshClearIcon()
    {
        if (_clearImage == null) return;
        // Au survol, ClearIconHoverColor gagne sur ClearIconColor.
        Brush? couleur = _isClearIconHovered && ClearIconHoverColor != null ? ClearIconHoverColor : ClearIconColor;
        _clearImage.Source = TintedIconImage(ClearIcon, couleur);
        _clearImage.Visibility = ClearIcon == null ? Visibility.Collapsed : Visibility.Visible;
    }

    // Voile gris par défaut derrière la loupe / le X au survol
    // (noir à 12 % — visible sur fond clair, le champ est blanc
    // par défaut). Utilisé quand SearchIconHoverBackground ou
    // ClearIconHoverBackground vaut null.
    private static readonly Brush DefaultIconHoverBackground =
        PinceauHelper.Gele(Color.FromArgb(0x1F, 0x00, 0x00, 0x00));

    // Les bordures de survol vivent dans le template des boutons :
    // elles ne sont pas encore créées quand OnApplyTemplate du champ
    // tourne (le template du bouton s'applique après). On les retrouve
    // à la demande — c'est pour ça que le survol ne s'affichait pas :
    // la recherche au OnApplyTemplate rendait null, et les Refresh
    // s'arrêtaient sur le test null sans jamais rien poser.
    private void EnsureIconButtonBorders()
    {
        _searchButtonBorder ??= _searchButton?.Template.FindName("searchButtonBorder", _searchButton) as Controls.Border;
        _clearButtonBorder ??= _clearButton?.Template.FindName("clearButtonBorder", _clearButton) as Controls.Border;
    }

    // Les ronds derrière la loupe / le X suivent les coins arrondis de
    // la barre (CornerRadius), au lieu d'être des cercles parfaits.
    private void RefreshIconButtonCornerRadius()
    {
        EnsureIconButtonBorders();
        if (_searchButtonBorder != null) _searchButtonBorder.CornerRadius = CornerRadius;
        if (_clearButtonBorder != null) _clearButtonBorder.CornerRadius = CornerRadius;
    }

    // Fond du cercle derrière la loupe : le survol, ou transparent.
    private void RefreshSearchButtonBackground()
    {
        RefreshIconButtonCornerRadius();
        if (_searchButtonBorder == null) return;
        _searchButtonBorder.Background = _isSearchIconHovered
            ? (SearchIconHoverBackground ?? DefaultIconHoverBackground)
            : Media.Brushes.Transparent;
    }

    // Fond du cercle derrière le X : le survol, ou transparent.
    private void RefreshClearButtonBackground()
    {
        RefreshIconButtonCornerRadius();
        if (_clearButtonBorder == null) return;
        _clearButtonBorder.Background = _isClearIconHovered
            ? (ClearIconHoverBackground ?? DefaultIconHoverBackground)
            : Media.Brushes.Transparent;
    }

    // Taille des boutons ronds (loupe + X), responsive (P14, v53) :
    // un carré de (hauteur du champ − bordure − Padding vertical − 2 px
    // d'air). À 32 px de haut (défaut) : 24 px — le cercle de survol
    // reste DANS le champ (avant, 28 px fixes dépassaient de 2 px et
    // le cercle sortait du champ). Sur un champ plus haut, les boutons
    // grandissent avec lui ; les icônes dedans (16 px / 14 px) restent
    // fixes et centrées. La réserve est calculée sur les valeurs
    // RÉELLES (BorderThickness et Padding peuvent changer en XAML).
    // Appelé au chargement et à chaque redimensionnement (SizeChanged).
    private void RefreshIconButtonSizes()
    {
        double hauteur = ActualHeight > 0 ? ActualHeight : 32.0;
        double reserve = BorderThickness.Top + BorderThickness.Bottom
            + Padding.Top + Padding.Bottom + 2.0;
        double taille = Math.Max(0, hauteur - reserve);
        if (_searchButton != null)
        {
            _searchButton.Width = taille;
            _searchButton.Height = taille;
        }
        if (_clearButton != null)
        {
            _clearButton.Width = taille;
            _clearButton.Height = taille;
        }
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshIconButtonSizes();
    }

    #endregion

    #region Template et événements

    /// <summary>
    /// Recherche lancée (touche Entrée). Le texte courant est dans Text.
    /// </summary>
    public static readonly RoutedEvent SearchEvent = EventManager.RegisterRoutedEvent(
        nameof(Search), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(SearchBoxCustom));

    public event RoutedEventHandler Search
    {
        add => AddHandler(SearchEvent, value);
        remove => RemoveHandler(SearchEvent, value);
    }

    /// <summary>
    /// Événement levé quand on clique sur la loupe (à gauche).
    /// Sa propre action, séparée de Search (Entrée) : l'utilisateur
    /// y attache ce qu'il veut (ex. : lancer la recherche).
    /// </summary>
    public static readonly RoutedEvent SearchIconClickedEvent = EventManager.RegisterRoutedEvent(
        nameof(SearchIconClicked), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(SearchBoxCustom));

    public event RoutedEventHandler SearchIconClicked
    {
        add => AddHandler(SearchIconClickedEvent, value);
        remove => RemoveHandler(SearchIconClickedEvent, value);
    }

    /// <summary>
    /// Événement levé quand on choisit une suggestion (clic, ou
    /// Entrée sur la suggestion surlignée). e.Suggestion = l'objet
    /// choisi (tel quel) ; le Text de la barre vaut déjà son texte.
    /// Il ne lance PAS la recherche (Search) tout seul : si tu veux
    /// lancer la recherche au choix, attache la même action ici
    /// (ou appelle-la depuis ce handler). Les arguments sont
    /// SuggestionSelectedEventArgs (définis dans
    /// AutoCompleteBoxCustom.cs, même namespace — réutilisés ici
    /// pour ne pas dupliquer une classe identique).
    /// </summary>
    public static readonly RoutedEvent SuggestionChosenEvent = EventManager.RegisterRoutedEvent(
        nameof(SuggestionChosen), RoutingStrategy.Bubble, typeof(SuggestionSelectedEventHandler), typeof(SearchBoxCustom));

    public event SuggestionSelectedEventHandler SuggestionChosen
    {
        add => AddHandler(SuggestionChosenEvent, value);
        remove => RemoveHandler(SuggestionChosenEvent, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_clearButton != null) _clearButton.Click -= ClearButton_Click;
        if (_suggestionPopup != null) { _suggestionPopup.Opened -= SuggestionPopup_Opened; _suggestionPopup.Closed -= SuggestionPopup_Closed; }
        if (_suggestionListBox != null)
        {
            _suggestionListBox.PreviewMouseLeftButtonUp -= SuggestionListBox_PreviewMouseLeftButtonUp;
            _suggestionListBox.KeyDown -= SuggestionListBox_KeyDown;
        }
        if (_searchButton != null) _searchButton.Click -= SearchButton_Click;
        if (_searchButton != null) { _searchButton.MouseEnter -= SearchButton_MouseEnter; _searchButton.MouseLeave -= SearchButton_MouseLeave; }
        if (_clearButton != null) { _clearButton.MouseEnter -= ClearButton_MouseEnter; _clearButton.MouseLeave -= ClearButton_MouseLeave; }

        _clearButton = Template.FindName("clearButton", this) as Controls.Button;
        _searchButton = Template.FindName("searchButton", this) as Controls.Button;
        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _searchImage = Template.FindName("searchImage", this) as Controls.Image;
        _clearImage = Template.FindName("clearImage", this) as Controls.Image;
        _suggestionPopup = Template.FindName("suggestionPopup", this) as Popup;
        _suggestionListBox = Template.FindName("suggestionListBox", this) as Controls.ListBox;
        // Les bordures de survol vivent dans le template des boutons :
        // on les retrouve via le Template du bouton, pas celui du contrôle.
        // (Elles ne sont pas encore créées ici : le template du bouton
        // s'applique après celui du champ. EnsureIconButtonBorders les
        // retrouve à la demande, la première fois qu'on en a besoin.)
        EnsureIconButtonBorders();

        if (_clearButton != null) _clearButton.Click += ClearButton_Click;
        if (_searchButton != null) _searchButton.Click += SearchButton_Click;
        if (_searchButton != null) { _searchButton.MouseEnter += SearchButton_MouseEnter; _searchButton.MouseLeave += SearchButton_MouseLeave; }
        if (_clearButton != null) { _clearButton.MouseEnter += ClearButton_MouseEnter; _clearButton.MouseLeave += ClearButton_MouseLeave; }

        if (_suggestionPopup != null)
        {
            _suggestionPopup.PlacementTarget = this;
            _suggestionPopup.Opened += SuggestionPopup_Opened;
            _suggestionPopup.Closed += SuggestionPopup_Closed;
        }
        if (_suggestionListBox != null)
        {
            _suggestionListBox.ItemsSource = _suggestions;
            _suggestionListBox.PreviewMouseLeftButtonUp += SuggestionListBox_PreviewMouseLeftButtonUp;
            _suggestionListBox.KeyDown += SuggestionListBox_KeyDown;
            // Style des lignes : couleurs de cette barre-ci
            // (Source = this) — la liste est dans un Popup, un
            // FindAncestor ne traverserait pas sa frontière.
            _suggestionListBox.ItemContainerStyle = BuildSuggestionItemStyle();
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

        RefreshSearchIcon();
        RefreshClearIcon();
        RefreshSearchButtonBackground();
        RefreshClearButtonBackground();
        RefreshClearButtonVisibility();
        RefreshSuggestions();
        RefreshNeon();
        RefreshBadge();
        // Boutons ronds responsives (P14) : leur taille suit la
        // hauteur du champ (SizeChanged à chaque redimensionnement).
        SizeChanged -= OnSizeChanged;
        SizeChanged += OnSizeChanged;
        RefreshIconButtonSizes();
    }

    // Le X : géré en code (pas seulement par le trigger du template),
    // pour être sûr qu'il apparaît dès qu'on tape — le trigger seul
    // ne le faisait pas remonter dans la barre latérale.
    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        RefreshClearButtonVisibility();
        if (_isChoosingSuggestion) return;
        RefreshSuggestions();
    }

    // Focus : entrer dans le champ (re)ouvre la liste des suggestions
    // (champ vide = toutes, via RefreshSuggestions). Apres un choix,
    // le garde _isChoosingSuggestion de RefreshSuggestions empeche la
    // reouverture par le Focus() du choix (nouveau v38).
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        RefreshSuggestions();
    }

    // Clavier des suggestions (nouveau v37, RA4.3 : PreviewKeyDown
    // pour devancer la base). Quand la liste est ouverte : Bas/Haut
    // naviguent, Entrée CHOISIT la suggestion (et ne lance PAS
    // Search — voir SuggestionChosen), Échap ferme. Quand elle est
    // fermée, Entrée tombe dans OnKeyDown et lance Search comme avant.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled) return;

        if (IsDropDownOpen)
        {
            if (e.Key == Key.Down)
            {
                MoveSuggestionHighlight(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                MoveSuggestionHighlight(-1);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                ChooseSuggestion(_suggestionListBox?.SelectedItem ?? FirstSuggestion());
                e.Handled = true;
            }
            // Tab (nouveau v38) : comme Entrée — choisit la suggestion
            // surlignée et ne déplace PAS le focus (e.Handled = true).
            // Sans suggestion surlignée, on laisse Tab déplacer le focus.
            else if (e.Key == Key.Tab)
            {
                object? choix = _suggestionListBox?.SelectedItem ?? FirstSuggestion();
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

    private void RefreshClearButtonVisibility()
    {
        if (_clearButton == null) return;
        _clearButton.Visibility = string.IsNullOrEmpty(Text)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(TextProperty, string.Empty);
        Focus();
    }

    // Clic sur la loupe : l'utilisateur y attache sa propre action
    // (ex. : lancer la recherche), comme un Click de bouton.
    private void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(SearchIconClickedEvent, this));
        Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.Enter)
        {
            RaiseEvent(new RoutedEventArgs(SearchEvent, this));
        }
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

    #region Autocomplétion (nouveau v37)

    // Mêmes suggestions que AutoCompleteBoxCustom, dans la barre de
    // recherche : la liste est filtrée à chaque frappe et s'affiche
    // en Popup sous la barre. Choisir une suggestion pose le Text
    // et lève SuggestionChosen — ça ne lance PAS Search (Entrée
    // hors liste) ni SearchIconClicked (loupe) : ces deux événements
    // restent exactement comme avant.

    /// <summary>
    /// Texte à afficher pour un élément : la propriété DisplayMemberPath
    /// si elle est définie, sinon ToString().
    /// Même résolution que le ComboBoxCustom / AutoCompleteBoxCustom
    /// (v57, C8/C18, RA5.8) : chemins pointés ("Genre.Nom") et
    /// indexeurs résolus, et un getter (ou un ToString) qui lève
    /// donne "" au lieu de planter le filtrage à chaque frappe.
    /// </summary>
    private string GetSuggestionText(object? item)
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
    // (GetSuggestionText roule sur toute la liste au filtrage).
    // Les absences sont cachées aussi (null) : un chemin
    // introuvable ne relance pas GetProperty à chaque élément.
    // Caches statiques partagés par toutes les SearchBoxCustom :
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
    /// ComboBoxCustom / AutoCompleteBoxCustom, RA5.8 ; avant
    /// la v57, seul un nom simple marchait et un getter qui
    /// lève plantait le filtrage). La résolution par segments
    /// passe par les caches ci-dessus (v58, W7) : "Nom.Length"
    /// se résout segment par segment (Nom, puis Length sur la
    /// chaîne), comme "Genre.Nom".
    /// </summary>
    private static object? GetPathValue(object? item, string? path)
    {
        if (item == null) return null;
        if (string.IsNullOrEmpty(path)) return item;

        object? current = item;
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
            return dictionary.Contains(name) ? dictionary[name] : null;

        // Recherche cachée par (type, nom) (v58, W7) : GetProperty
        // et le repli AmbiguousMatch ne roulent qu'une fois par
        // couple ; une propriété inutilisable (absente, non
        // lisible, indexeur) est cachée comme null.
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
            return dictionary.Contains(key) ? dictionary[key] : null;

        // Indexeurs cachés par type (v58, W7) : les deux GetProperty
        // ("Item" string / int) ne roulent qu'une fois par type ;
        // un indexeur absent ou ambigu est caché comme null.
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

    private bool MatchesSuggestionFilter(object item, string filtre)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        string texte = GetSuggestionText(item);
        return FilterMode == AutoCompleteFilterMode.StartsWith
            ? texte.StartsWith(filtre, StringComparison.OrdinalIgnoreCase)
            : texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Refiltre les suggestions sur le texte courant et ouvre / ferme
    /// la Popup. Champ vide = toutes les suggestions (jusqu'à
    /// MaxSuggestions). La Popup ne s'ouvre que quand la barre a le
    /// focus (sinon, un ItemsSource posé en XAML l'ouvrirait au
    /// chargement de la fenêtre). Sans ItemsSource, rien ne s'ouvre :
    /// la barre se comporte exactement comme avant la v37.
    /// </summary>
    private void RefreshSuggestions()
    {
        if (_suggestionListBox == null) return;
        // Pendant un choix (ChooseSuggestion) : on ne refiltre pas et
        // on ne rouvre pas — sinon le Focus() du choix relancerait
        // l'ouverture via OnGotFocus (c'était le bug du clic qui ne
        // fermait pas la liste, nouveau v38).
        if (_isChoosingSuggestion) return;

        _suggestions.Clear();
        if (ItemsSource != null)
        {
            string filtre = Text ?? string.Empty;
            int limite = MaxSuggestions <= 0 ? int.MaxValue : MaxSuggestions;
            foreach (object? item in MaterialiserSourceSure(ItemsSource))
            {
                if (item == null) continue;
                if (_suggestions.Count >= limite) break;
                if (MatchesSuggestionFilter(item, filtre)) _suggestions.Add(item);
            }
        }

        // Surbrillance : la première suggestion (Entrée la choisit
        // directement, sans flèche).
        _suggestionListBox.SelectedIndex = _suggestions.Count > 0 ? 0 : -1;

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

    private void MoveSuggestionHighlight(int delta)
    {
        if (_suggestionListBox == null || _suggestions.Count == 0) return;
        int suivant = _suggestionListBox.SelectedIndex + delta;
        if (suivant < 0) suivant = 0;
        if (suivant > _suggestions.Count - 1) suivant = _suggestions.Count - 1;
        _suggestionListBox.SelectedIndex = suivant;
        _suggestionListBox.ScrollIntoView(_suggestionListBox.SelectedItem);
    }

    /// <summary>
    /// Choisit une suggestion : Text = son texte, curseur à la fin,
    /// Popup fermée, événement SuggestionChosen levé avec l'objet
    /// choisi (e.Suggestion). Le focus revient dans la barre (après
    /// un clic dans la Popup, il était dans la liste). Search n'est
    /// PAS levé ici : c'est à toi de lancer la recherche depuis
    /// SuggestionChosen si tu la veux au choix (voir la vitrine).
    /// </summary>
    private void ChooseSuggestion(object? suggestion)
    {
        if (suggestion == null) return;
        _isChoosingSuggestion = true;
        // SetCurrentValue : le choix met à jour la source du
        // Binding TwoWay sur Text au lieu de le détruire (RA2.5).
        SetCurrentValue(TextProperty, GetSuggestionText(suggestion));
        CaretIndex = Text.Length;
        SetCurrentValue(IsDropDownOpenProperty, false);
        // Le drapeau reste levé pendant Focus() : OnGotFocus appelle
        // RefreshSuggestions, qui doit IGNORER cet appel (voir le
        // garde en tête de RefreshSuggestions) — sinon la liste se
        // rouvrirait aussitôt (clic / Entrée / Tab). Il ne retombe
        // qu'après, quand le choix est fini.
        Focus();
        _isChoosingSuggestion = false;
        RaiseEvent(new SuggestionSelectedEventArgs(SuggestionChosenEvent, suggestion));
    }

    // Clic dans la liste : si c'est sur un élément, on le choisit
    // (la sélection est déjà posée par le clic). Un clic dans le vide
    // (sous les éléments) ne choisit rien et ne ferme pas.
    // (ChooseSuggestion ferme la Popup — nouveau v38 : le Focus() du
    // choix ne la rouvre plus, voir le garde de RefreshSuggestions.)
    private void SuggestionListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_suggestionListBox == null) return;
        DependencyObject? clicked = e.OriginalSource as DependencyObject;
        if (clicked != null && ItemsControl.ContainerFromElement(_suggestionListBox, clicked) != null)
        {
            ChooseSuggestion(_suggestionListBox.SelectedItem);
        }
    }

    // Entrée = choisir la sélection, Échap = fermer sans changer
    // (quand le focus est dans la liste, après un clic dedans).
    private void SuggestionListBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ChooseSuggestion(_suggestionListBox?.SelectedItem ?? FirstSuggestion());
            e.Handled = true;
        }
        // Tab (nouveau v38) : comme Entrée (focus dans la liste).
        else if (e.Key == Key.Tab)
        {
            object? choix = _suggestionListBox?.SelectedItem ?? FirstSuggestion();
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

    // La liste doit suivre la barre quand on défile (un Popup ne le
    // fait pas tout seul : c'est une fenêtre à part). On surveille
    // la position tant que la liste est ouverte.
    // (Même principe que SuivreCible du ComboBoxCustom.)
    private void SuggestionPopup_Opened(object? sender, EventArgs e)
    {
        // Garde VIE-02 (v58) : sans PresentationSource (contrôle
        // déconnecté de l'arbre), PointToScreen lèverait
        // InvalidOperationException — on ne démarre pas le suivi.
        if (PresentationSource.FromVisual(this) == null) return;
        _dernierePositionSuggestion = PointToScreen(new Point(0, 0));
        LayoutUpdated -= SuivreCibleSuggestion;
        LayoutUpdated += SuivreCibleSuggestion;
    }

    private void SuggestionPopup_Closed(object? sender, EventArgs e)
    {
        LayoutUpdated -= SuivreCibleSuggestion;
    }

    // Retrait du parent pendant que la liste est ouverte (v58,
    // VIE-02) : on ferme proprement — IsDropDownOpen à faux
    // ferme la Popup (binding TwoWay), qui se désabonne de
    // LayoutUpdated dans SuggestionPopup_Closed. Sans ça, le
    // suivi appelait PointToScreen sur un visuel déconnecté et
    // plantait, et la Popup restait orpheline. Ré-ajoutée au
    // parent, la barre rouvre normalement.
    private void OnUnloadedFermerPopup(object sender, RoutedEventArgs e)
    {
        LayoutUpdated -= SuivreCibleSuggestion;
        if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private void SuivreCibleSuggestion(object? sender, EventArgs e)
    {
        if (_suggestionPopup == null || !_suggestionPopup.IsOpen) return;
        // Garde VIE-02 (v58) : déconnectée de l'arbre (retrait du
        // parent en cours), PointToScreen lèverait — on laisse
        // passer ce LayoutUpdated, la fermeture au Unloaded suit.
        if (PresentationSource.FromVisual(this) == null) return;

        Point position = PointToScreen(new Point(0, 0));
        if (position != _dernierePositionSuggestion)
        {
            _dernierePositionSuggestion = position;
            // Force le Popup à se repositionner sous la barre : on
            // bouge le décalage de 1 px puis on le remet (sans clignotement).
            double decalage = _suggestionPopup.HorizontalOffset;
            _suggestionPopup.HorizontalOffset = decalage + 1;
            _suggestionPopup.HorizontalOffset = decalage;
        }
    }

    // Style des lignes de suggestions : même principe que la liste du
    // ComboBoxCustom (Border + ContentPresenter + trigger de
    // sélection), mais les couleurs viennent de CETTE barre-ci
    // (Source = this).
    /// <summary>
    /// Template de la ListBox de la liste de suggestions (nouveau
    /// v53, P30) : reprend le gabarit par défaut de la ListBox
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
    /// trigger IsEnabled non plus (la SearchBox désactivée est
    /// déjà estompée par son propre trigger, et la liste ne peut pas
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

    private Style BuildSuggestionItemStyle()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        Style style = new(typeof(Controls.ListBoxItem));
        // P13 (v53) : le fond des items suit DropdownBackground (la
        // couleur du cadre), sinon SuggestionBackground — comme le cadre
        // lui-même (voir BuildTemplate). Avant, les items restaient sur
        // SuggestionBackground (blanc) même quand on posait
        // DropdownBackground : le cadre changeait de couleur, pas la liste.
        MultiBinding itemBackgroundBinding = new() { Converter = new FirstNonNullBrushConverter() };
        itemBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownBackground)) { Source = this });
        itemBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(SuggestionBackground)) { Source = this });
        style.Setters.Add(new Setter(Controls.ListBoxItem.BackgroundProperty,
            itemBackgroundBinding));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BorderBrushProperty,
            itemBackgroundBinding));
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
        // Les lignes suivent le CornerRadius de la barre (comme le cadre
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
        // propriétés de la barre (cyan + texte noir par défaut).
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

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure du champ (c'est elle
        //   qui porte la lueur néon).
        // - "grid" : le contenu (loupe + texte + X), SANS effet
        //   -> reste net et lisible.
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

        // Grille de contenu : [loupe | texte | X].
        // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory colIcon = new(typeof(ColumnDefinition));
        colIcon.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        FrameworkElementFactory colText = new(typeof(ColumnDefinition));
        colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colClear = new(typeof(ColumnDefinition));
        colClear.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        grid.AppendChild(colIcon);
        grid.AppendChild(colText);
        grid.AppendChild(colClear);

        // Bouton loupe : comme le bouton effacer — un vrai bouton
        // (28x28, rond), cliquable, avec un fond de survol. L'image
        // intégrée en base64 (noire, 512x512, teintée en code par
        // IconColor — voir RefreshSearchIcon) est son Contenu.
        // Rendu net : HighQuality, comme l'œil.
        FrameworkElementFactory searchButton = new(typeof(Controls.Button));
        searchButton.Name = "searchButton";
        searchButton.SetValue(Controls.Grid.ColumnProperty, 0);
        searchButton.SetValue(FrameworkElement.FocusableProperty, false);
        // Taille responsive (P14, v53) : posée en code par
        // RefreshIconButtonSizes (hauteur du champ moins la bordure
        // et le Padding), pas fixée ici — 28 px fixes dépassaient de
        // 2 px du champ de 32 px et le cercle de survol sortait du champ.
        searchButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        searchButton.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 0, 6, 0));
        searchButton.SetValue(FrameworkElement.CursorProperty, System.Windows.Input.Cursors.Hand);
        searchButton.SetValue(Controls.Control.TemplateProperty, BuildSearchButtonTemplate());
        FrameworkElementFactory searchImage = new(typeof(Controls.Image));
        searchImage.Name = "searchImage";
        searchImage.SetValue(FrameworkElement.WidthProperty, 16.0);
        searchImage.SetValue(FrameworkElement.HeightProperty, 16.0);
        searchImage.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        searchImage.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        searchImage.SetValue(Controls.Image.StretchProperty, Stretch.Uniform);
        searchImage.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
        searchButton.AppendChild(searchImage);

        // Texte d'aide : visible seulement quand le champ est vide
        // (trigger sur Text = ""). Ne capte pas les clics : on peut
        // cliquer "à travers" pour mettre le focus dans le champ.
        FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
        watermark.Name = "watermark";
        watermark.SetValue(Controls.Grid.ColumnProperty, 1);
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
        scroll.SetValue(Controls.Grid.ColumnProperty, 1);
        scroll.SetValue(FrameworkElement.FocusableProperty, false);

        // Bouton effacer : un X, sans focus (le focus reste dans le champ).
        FrameworkElementFactory clearButton = new(typeof(Controls.Button));
        clearButton.Name = "clearButton";
        clearButton.SetValue(Controls.Grid.ColumnProperty, 2);
        clearButton.SetValue(FrameworkElement.FocusableProperty, false);
        // Taille responsive (P14, v53) : comme le bouton loupe,
        // posée en code par RefreshIconButtonSizes.
        clearButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        clearButton.SetValue(Controls.Control.TemplateProperty, BuildClearButtonTemplate());
        // Contenu du bouton : l'image du X intégrée en base64 (noire,
        // 512x512, teintée en code par ClearIconColor — voir
        // RefreshClearIcon). Rendu net : HighQuality, comme l'œil.
        FrameworkElementFactory clearImage = new(typeof(Controls.Image));
        clearImage.Name = "clearImage";
        clearImage.SetValue(FrameworkElement.WidthProperty, 14.0);
        clearImage.SetValue(FrameworkElement.HeightProperty, 14.0);
        clearImage.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        clearImage.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        clearImage.SetValue(Controls.Image.StretchProperty, Stretch.Uniform);
        clearImage.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
        clearButton.AppendChild(clearImage);

        grid.AppendChild(searchButton);
        grid.AppendChild(watermark);
        grid.AppendChild(scroll);
        grid.AppendChild(clearButton);
        rootGrid.AppendChild(border);
        rootGrid.AppendChild(grid);

        // La liste de suggestions (nouveau v37) : une Popup (fenêtre
        // flottante) avec un ListBox dedans. StaysOpen=false : un clic
        // ailleurs la ferme. Sans ItemsSource, elle ne s'ouvre jamais.
        FrameworkElementFactory suggestionPopup = new(typeof(Popup));
        suggestionPopup.Name = "suggestionPopup";
        suggestionPopup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        suggestionPopup.SetValue(Popup.VerticalOffsetProperty, 2.0);
        suggestionPopup.SetValue(Popup.StaysOpenProperty, false);
        suggestionPopup.SetValue(Popup.AllowsTransparencyProperty, true);
        suggestionPopup.SetBinding(
            Popup.WidthProperty,
            new WPF.Data.Binding(nameof(ActualWidth)) { RelativeSource = templatedParent });
        suggestionPopup.SetBinding(
            Popup.IsOpenProperty,
            new WPF.Data.Binding(nameof(IsDropDownOpen))
            {
                RelativeSource = templatedParent,
                Mode = WPF.Data.BindingMode.TwoWay
            });

        FrameworkElementFactory suggestionDropBorder = new(typeof(Controls.Border));
        // Cadre du dropdown (nouveau v38) : fond = DropdownBackground,
        // sinon SuggestionBackground (v37) ; bordure = DropdownBorderBrush,
        // sinon BorderBrush du champ (gris #FFABADB3 par défaut) ;
        // coins = DropdownCornerRadius, sinon CornerRadius du champ.
        MultiBinding dropBackgroundBinding = new() { Converter = new FirstNonNullBrushConverter() };
        dropBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownBackground)) { RelativeSource = templatedParent });
        dropBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(SuggestionBackground)) { RelativeSource = templatedParent });
        suggestionDropBorder.SetBinding(
            Controls.Border.BackgroundProperty, dropBackgroundBinding);
        MultiBinding dropBorderBrushBinding = new() { Converter = new FirstNonNullBrushConverter() };
        dropBorderBrushBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownBorderBrush)) { RelativeSource = templatedParent });
        dropBorderBrushBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        suggestionDropBorder.SetBinding(
            Controls.Border.BorderBrushProperty, dropBorderBrushBinding);
        suggestionDropBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(DropdownBorderThickness)) { RelativeSource = templatedParent });
        MultiBinding dropCornerRadiusBinding = new() { Converter = new FirstNonNullCornerRadiusConverter() };
        dropCornerRadiusBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownCornerRadius)) { RelativeSource = templatedParent });
        dropCornerRadiusBinding.Bindings.Add(new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
        suggestionDropBorder.SetBinding(
            Controls.Border.CornerRadiusProperty, dropCornerRadiusBinding);

        FrameworkElementFactory suggestionListBox = new(typeof(Controls.ListBox));
        suggestionListBox.Name = "suggestionListBox";
        suggestionListBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        suggestionListBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        suggestionListBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        suggestionListBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        suggestionListBox.SetBinding(
            Controls.ItemsControl.DisplayMemberPathProperty,
            new WPF.Data.Binding(nameof(DisplayMemberPath)) { RelativeSource = templatedParent });
        suggestionListBox.SetBinding(
            FrameworkElement.MaxHeightProperty,
            new WPF.Data.Binding(nameof(MaxDropDownHeight)) { RelativeSource = templatedParent });
        // Template de la liste (nouveau v53, P30) : la ListBox
        // WPF d'origine, mais avec un ScrollViewerCustom dedans
        // (voir BuildDropDownListTemplate) au lieu de son
        // ScrollViewer par défaut — c'est lui qui porte la
        // scrollbar custom. Le reste (sélection, focus, clavier)
        // ne change pas : le style des lignes est toujours posé
        // en code dans OnApplyTemplate (BuildSuggestionItemStyle).
        suggestionListBox.SetValue(Controls.Control.TemplateProperty, BuildDropDownListTemplate());

        suggestionDropBorder.AppendChild(suggestionListBox);
        suggestionPopup.AppendChild(suggestionDropBorder);
        rootGrid.AppendChild(suggestionPopup);

        Controls.ControlTemplate template = new(typeof(SearchBoxCustom));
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

        // Liste de suggestions ouverte (nouveau v37) : on garde la
        // bordure de focus tant qu'elle est ouverte (le focus est dans
        // la Popup, donc IsKeyboardFocusWithin ne le voit plus).
        Trigger suggestionsOpenTrigger = new()
        {
            Property = IsDropDownOpenProperty,
            Value = true
        };
        MultiBinding suggestionsOpenBinding = new() { Converter = new FirstNonNullBrushConverter() };
        suggestionsOpenBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
        suggestionsOpenBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        suggestionsOpenTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = suggestionsOpenBinding
        });
        template.Triggers.Add(suggestionsOpenTrigger);

        // Champ vide : le texte d'aide apparaît. (Le X, lui, est géré
        // en code par RefreshClearButtonVisibility — voir OnTextChanged :
        // le trigger seul ne le faisait pas remonter quand on tapait.)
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

    /// <summary>
    /// Template du bouton effacer : fond transparent, léger voile
    /// blanc au survol (comme le bouton œil). Le X est le Contenu
    /// du bouton, affiché par le ContentPresenter.
    /// </summary>
    private static Controls.ControlTemplate BuildClearButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "clearButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
        // Ronde (cercle) : le bouton fait 28x28, CornerRadius 1000 =
        // complètement arrondi. Le fond de survol est posé en code
        // (RefreshClearButtonBackground), pas par un trigger, pour
        // qu'on puisse le changer avec ClearIconHoverBackground.
        border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(1000));

        // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
        // SearchBoxCustom n'a pas de propriété Content (c'est le Button,
        // le TemplatedParent de ce template, qui l'a).
        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content")
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        border.AppendChild(presenter);

        Controls.ControlTemplate template = new(typeof(Controls.Button));
        template.VisualTree = border;

        return template;
    }

    /// <summary>
    /// Template du bouton loupe : comme le bouton effacer — fond
    /// transparent, bordure ronde (cercle, 28x28). La loupe est le
    /// Contenu du bouton, affiché par le ContentPresenter. Le fond
    /// de survol est posé en code (RefreshSearchButtonBackground)
    /// pour qu'on puisse le changer avec SearchIconHoverBackground.
    /// </summary>
    private static Controls.ControlTemplate BuildSearchButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "searchButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
        border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(1000));

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content")
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        border.AppendChild(presenter);

        Controls.ControlTemplate template = new(typeof(Controls.Button));
        template.VisualTree = border;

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
