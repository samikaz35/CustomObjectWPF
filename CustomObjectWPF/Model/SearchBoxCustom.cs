// CustomObjectWPF — SearchBoxCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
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
/// Champ de recherche : un TextBox avec une loupe à gauche, un bouton
/// effacer (X) à droite qui n'apparaît que quand il y a du texte, et
/// un texte d'aide (Watermark, ex. "Rechercher...") quand le champ
/// est vide. La touche Entrée déclenche l'événement Search.
/// La loupe et le X sont des images intégrées en base64 dans le .cs
/// (comme les yeux) : le fichier voyage seul, sans dossier d'images.
/// IconColor / ClearIconColor les teintent, SearchIcon / ClearIcon
/// les remplacent par tes propres images.
/// La scrollbar de la liste de suggestions se customise avec les 12
/// propriétés ScrollBar* : mêmes noms et mêmes
/// défauts que ScrollViewerCustom (RA5.8).
///
/// Template en XAML (Model/SearchBoxCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59 Lot 4C) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous) ; PART_ContentHost est la partie obligatoire de
/// TextBoxBase. Les sous-templates des boutons loupe/X vivent en
/// ressources XAML (liaisons TemplatedParent pures, comme le
/// bouton X de TextBoxCustom) ; leurs bordures de survol gardent
/// leurs noms historiques (searchButtonBorder / clearButtonBorder,
/// retrouvées en code dans le template du bouton). Le template de
/// la liste de suggestions et le style de ses lignes restent
/// construits en code (BuildDropDownListTemplate /
/// BuildSuggestionItemStyle) : leurs liaisons portent Source =
/// this (couleurs de suggestions, CornerRadius, 12 propriétés
/// ScrollBar*), et la liste vit dans un Popup dont la frontière
/// bloque FindAncestor — un TemplatedParent dans ces
/// sous-templates désignerait la ListBox ou la ligne, pas cette
/// barre-ci. Le template XAML pose donc la ListBox (avec
/// virtualisation explicite) et le code lui pose son template et
/// son style de lignes dans OnApplyTemplate.
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_SearchButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_SearchImage", Type = typeof(Image))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_ContentHost", Type = typeof(ScrollViewer))]
[TemplatePart(Name = "PART_ClearButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_ClearImage", Type = typeof(Image))]
[TemplatePart(Name = "PART_SuggestionPopup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_SuggestionListBox", Type = typeof(ListeSuggestions))]
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class SearchBoxCustom : Controls.TextBox
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new SearchBoxCustomAutomationPeer(this);
    // Le template vit en XAML (Model/SearchBoxCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur SearchBoxCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static SearchBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SearchBoxCustom),
            new FrameworkPropertyMetadata(typeof(SearchBoxCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(SearchBoxCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(SearchBoxCustom));
        // Lot 277 : fond blanc / bordure grise par défaut en
        // métadonnées, pas en valeur locale du constructeur :
        // une valeur locale (SetCurrentValue) battait le
        // DynamicResource posé en XAML par l'utilisateur
        // (sélecteur de thème vitrine blanc sur blanc).
        // En métadonnées, XAML/Style gagnent toujours ;
        // sans pose, le défaut blanc/noir reste.
        BackgroundProperty.OverrideMetadata(typeof(SearchBoxCustom),
            new FrameworkPropertyMetadata(Media.Brushes.White));
        BorderBrushProperty.OverrideMetadata(typeof(SearchBoxCustom),
            new FrameworkPropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FFABADB3"))));
    }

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
            new PropertyMetadata(new CornerRadius(10), OnCornerRadiusChanged, CoerceCornerRadius));

    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom control) control.RefreshIconButtonCornerRadius();
    }

    // Gardes géométriques (audit v59, équipe A — mêmes gardes
    // que ScrollViewerCustom/TextBoxCustom, RA5.8) : les
    // valeurs géométriques de la liste (rayons, épaisseurs,
    // largeur/opacité de scrollbar, hauteur max) sont posées
    // en code ou par binding sur des Border/ListBox dont la
    // validation WPF refuse NaN/négatif/infini — sans
    // coercition, un binding hostile ou calculé (NaN) levait
    // ArgumentException dans RefreshIconButtonCornerRadius
    // (pose en code) ou échouait en silence dans les
    // bindings du cadre de la liste (rendu figé, hauteur de
    // liste non bornée).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static object CoerceCornerRadiusNullable(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
        => Compat.EstFini(rayon) ? Compat.Borner(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;

    private static object CoerceEpaisseurBordure(DependencyObject d, object baseValue)
    {
        if (baseValue is not Thickness e) return baseValue;
        return new Thickness(
            CoteSur(e.Left), CoteSur(e.Top), CoteSur(e.Right), CoteSur(e.Bottom));
    }

    private static double CoteSur(double cote)
        => Compat.EstFini(cote) ? Compat.Borner(cote, 0.0, 10000.0) : 0.0;

    // Mêmes règles que ScrollViewerCustom.CoerceScrollBarWidth.
    private static object CoerceScrollBarWidth(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return Compat.EstFini(v) ? Compat.Borner(v, 0.0, 200.0) : ScrollViewerCustom.DefaultScrollBarWidth;
    }

    // Mêmes règles que ScrollViewerCustom.CoerceScrollBarOpacity.
    private static object CoerceScrollBarOpacity(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsNaN(v) ? ScrollViewerCustom.DefaultScrollBarOpacity : Compat.Borner(v, 0.0, 1.0);
    }

    // Hauteur max de la liste : NaN → défaut 200 (un MaxHeight
    // NaN est refusé par FrameworkElement, le binding vers la
    // ListBox échouait en silence et la liste restait non
    // bornée), négatif → 0, +Infini conservé (pas de plafond,
    // valeur légitime pour MaxHeight).
    private static object CoerceMaxDropDownHeight(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 200.0);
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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Couleur de la loupe (teinte de l'image intégrée). null
    /// (défaut) = noire.
    /// </summary>
    public static readonly DependencyProperty IconColorProperty =
        DependencyProperty.Register(
            nameof(IconColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnIconColorChanged, FreezableHelper.CoercerPour(() => IconColorProperty)));

    /// <summary>
    /// Couleur de la loupe quand la souris est dessus. null
    /// (défaut) = IconColor (pas de changement au survol).
    /// </summary>
    public static readonly DependencyProperty IconHoverColorProperty =
        DependencyProperty.Register(
            nameof(IconHoverColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnIconColorChanged, FreezableHelper.CoercerPour(() => IconHoverColorProperty)));

    /// <summary>
    /// Couleur du X (effacer), teinte de l'image intégrée.
    /// null (défaut) = noire.
    /// </summary>
    public static readonly DependencyProperty ClearIconColorProperty =
        DependencyProperty.Register(
            nameof(ClearIconColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnClearIconColorChanged, FreezableHelper.CoercerPour(() => ClearIconColorProperty)));

    /// <summary>
    /// Couleur du X quand la souris est dessus. null
    /// (défaut) = ClearIconColor (pas de changement au survol).
    /// </summary>
    public static readonly DependencyProperty ClearIconHoverColorProperty =
        DependencyProperty.Register(
            nameof(ClearIconHoverColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnClearIconColorChanged, FreezableHelper.CoercerPour(() => ClearIconHoverColorProperty)));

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
            new PropertyMetadata(null, OnSearchIconHoverBackgroundChanged, FreezableHelper.CoercerPour(() => SearchIconHoverBackgroundProperty)));

    /// <summary>Fond du cercle derrière la loupe quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond du cercle derrière la loupe quand la souris est dessus.")]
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
            new PropertyMetadata(null, OnClearIconHoverBackgroundChanged, FreezableHelper.CoercerPour(() => ClearIconHoverBackgroundProperty)));

    /// <summary>Fond du cercle derrière le X quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond du cercle derrière le X quand la souris est dessus.")]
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
            new PropertyMetadata(EmbeddedIcon(SearchIconBase64), OnSearchIconChanged, FreezableHelper.CoercerPour(() => SearchIconProperty)));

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
            new PropertyMetadata(EmbeddedIcon(ClearIconBase64), OnClearIconChanged, FreezableHelper.CoercerPour(() => ClearIconProperty)));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »). "Rechercher...").
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(SearchBoxCustom),
            new PropertyMetadata("Rechercher...", null, CoerceWatermark));
    // Coercition Watermark (fuzz équipe 4, 2026-12-06) :
    // harmonisée avec PasswordBox/FilePicker/TagBox — un
    // watermark géant (1M de caractères) partait en mesure de
    // TextBlock à chaque layout. Troncature à 256 sans couper
    // une paire de surrogates ; null préservé.
    private static object CoerceWatermark(DependencyObject d, object baseValue)
    {
        if (baseValue is not string texte || texte.Length <= 256) return baseValue;
        return texte.Substring(0, char.IsHighSurrogate(texte[255]) ? 255 : 256);
    }

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(SearchBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(SearchBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(SearchBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // ---- Autocomplétion : mêmes suggestions que
    // AutoCompleteBoxCustom, dans la barre de recherche. Voir la
    // région "Autocomplétion " plus bas. ----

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
            new PropertyMetadata(null, OnSuggestionSourceChanged, FreezableHelper.CoercerContenuPour(() => ItemsSourceProperty)));

    private static void OnSuggestionSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom box)
        {
            // Le helper partagé tient les caches — nouvelle source =
            // re-matérialisation + abonnement CollectionChanged ;
            // nouveau DisplayMemberPath = textes cachés invalidés.
            // FilterMode/MaxSuggestions ne touchent pas aux caches (le
            // helper rebalaye ou réutilise ses candidats selon le
            // filtre).
            if (e.Property == ItemsSourceProperty)
                box._filtre.DefinirSource(e.NewValue as System.Collections.IEnumerable);
            else if (e.Property == DisplayMemberPathProperty)
                box._filtre.InvaliderTextes();
                if (box._suggestionListBox is ListeSuggestions listeSuggestions)
                    listeSuggestions.CheminAffichage = box.DisplayMemberPath;
            // Source/DisplayMemberPath/FilterMode/MaxSuggestions :
            // refiltrage immédiat (ce ne sont pas des frappes,
            // SearchDelay ne s'y applique pas) ; l'attente en
            // cours est annulée pour ne pas refiltrer deux fois.
            box._refiltrageDiffere.Annuler();
            box.RefreshSuggestions(preserverSurlignage: true);
        }
    }

    /// <summary>
    /// Chemin de la propriété à afficher pour chaque suggestion
    /// (ex. "Nom", ou pointé "Genre.Nom", ou avec indexeur
    /// "Extra[note]"). null (défaut) = ToString() de l'élément.
    /// Null-safe comme le ComboBoxCustom / AutoCompleteBoxCustom :
    /// un maillon null, introuvable ou dont le getter lève donne
    /// un texte vide, sans planter le filtrage.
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
    /// Nombre max de suggestions affichées. 0 (défaut) ou négatif
    /// = plafond effectif de 1000 (v59, Lot 4C : avant, 0 voulait
    /// dire illimité — une source énorme construisait autant de
    /// lignes ; le plafond borne la liste affichée, la propriété
    /// elle-même est inchangée).
    /// </summary>
    public static readonly DependencyProperty MaxSuggestionsProperty =
        DependencyProperty.Register(
            nameof(MaxSuggestions),
            typeof(int),
            typeof(SearchBoxCustom),
            new PropertyMetadata(0, OnSuggestionSourceChanged));

    /// <summary>
    /// Délai anti-rebond du refiltrage des suggestions, en
    /// millisecondes (nouveau v61) : après la dernière frappe,
    /// on attend ce délai avant de refiltrer — seul le texte
    /// final est filtré, une fois (pratique quand chaque
    /// refiltrage coûte cher, ex. une recherche qui appellerait
    /// un service). Défaut : 0 = refiltrage immédiat à chaque
    /// frappe, comme avant (aucun minuteur créé). Borné
    /// [0, 10 000] par coercition : un délai de recherche
    /// au-delà de 10 s est une erreur de pose, pas un choix
    /// d'app. Le délai ne retarde QUE le refiltrage issu
    /// d'une frappe : TextChanged part toujours tout de
    /// suite, Entrée et la loupe refiltrent immédiatement
    /// avant leur événement, le choix d'une suggestion annule
    /// l'attente, et GotFocus / changements de source,
    /// FilterMode ou MaxSuggestions refiltrent sans délai.
    /// Même contrat sur AutoCompleteBoxCustom (RA5.8).
    /// </summary>
    public static readonly DependencyProperty SearchDelayProperty =
        DependencyProperty.Register(
            nameof(SearchDelay),
            typeof(int),
            typeof(SearchBoxCustom),
            new PropertyMetadata(0, OnSearchDelayChanged, CoerceSearchDelay));

    private static object CoerceSearchDelay(DependencyObject d, object baseValue)
        => baseValue is int delai ? Compat.Borner(delai, 0, 10000) : 0;

    private static void OnSearchDelayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not SearchBoxCustom box) return;
        // Changement pendant une attente : passer à 0 refiltre
        // tout de suite ; un autre délai repart avec le
        // nouveau compte à rebours.
        if (!box._refiltrageDiffere.EnAttente) return;
        if (box.SearchDelay <= 0) box.ViderRefiltrageDiffere();
        else box._refiltrageDiffere.Armer(box.SearchDelay);
    }

    /// <summary>
    /// La liste de suggestions est-elle ouverte ? (lecture/écriture
    /// en code/XAML, comme IsDropDownOpen du ComboBoxCustom.)
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(SearchBoxCustom),
            new PropertyMetadata(false, OnIsDropDownOpenChanged));

    // Ouverture / fermeture de la liste : même patron
    // qu'AutoCompleteBoxCustom — le callback du DP est le seul
    // endroit qui lève DropDownOpened / DropDownClosed, donc
    // tous les chemins (frappe, choix, Échap, code, Binding,
    // clic extérieur qui referme la Popup via le binding TwoWay,
    // retrait du parent, peer UIA Expand/Collapse) sont
    // couverts, sans doublon. Avant, seul le motif UIA
    // ExpandCollapse signalait la bascule : l'asymétrie avec
    // AutoCompleteBoxCustom est fermée.
    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom control && !SilentUpdate.IsSilent)
        {
            control.RaiseEvent(new RoutedEventArgs(
                (bool)e.NewValue ? DropDownOpenedEvent : DropDownClosedEvent, control));
        }
        // Notification UIA du motif ExpandCollapse : sans elle, un
        // lecteur d'écran ne voit pas la liste s'ouvrir/se fermer.
        if (d is SearchBoxCustom champ)
            champ.NotifierEtatExpandCollapse((bool)e.OldValue, (bool)e.NewValue);
        // Surveillance de réarmement armée dès l'ouverture, désarmée
        // à la fermeture : la phase simultanée ouvre la liste par
        // code sans que le champ ait jamais eu le focus — aucun
        // OnLostKeyboardFocus ne part, armer seulement à l'exemption
        // laissait le filet réarmement (frères fermés par code +
        // focus au contenu principal) sans signal et la liste
        // périmée ouverte.
        if (d is SearchBoxCustom champSurveillance)
        {
            if ((bool)e.NewValue)
            {
                // Ouverture explicite (consommateur, UIA Expand)
                // ou ouverture automatique legitime : la
                // suppression apres masquage tombe (v0.2.10).
                // RefreshSuggestions supprime ne pose jamais
                // vrai, donc ce chemin ne la contourne pas.
                champSurveillance._ouvertureAutoSupprimeeApresMasquage = false;
                champSurveillance.ArmerSurveillanceFocus(
                    Keyboard.FocusedElement as DependencyObject);
            }
            else
                champSurveillance.DesarmerSurveillanceFocus();
        }
    }

    private void NotifierEtatExpandCollapse(bool ancien, bool nouveau)
    {
        AutomationPeer? peer = UIElementAutomationPeer.FromElement(this);
        UiaHelper.LeverProprieteConnecteeUia(peer, 
            ExpandCollapsePattern.ExpandCollapseStateProperty,
            ancien ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            nouveau ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    /// <summary>
    /// Hauteur max de la liste de suggestions (au-delà, elle défile).
    /// Défaut : 200. (Comme MaxDropDownHeight du ComboBoxCustom.)
    /// </summary>
    public static readonly DependencyProperty MaxDropDownHeightProperty =
        DependencyProperty.Register(
            nameof(MaxDropDownHeight),
            typeof(double),
            typeof(SearchBoxCustom),
            new PropertyMetadata(200.0, null, CoerceMaxDropDownHeight));

    /// <summary>
    /// Fond d'une suggestion dans la liste. Défaut : blanc.
    /// </summary>
    public static readonly DependencyProperty SuggestionBackgroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionBackground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(Media.Brushes.White, null, FreezableHelper.CoercerPour(() => SuggestionBackgroundProperty)));

    /// <summary>
    /// Couleur du texte d'une suggestion dans la liste. Défaut : noir.
    /// </summary>
    public static readonly DependencyProperty SuggestionForegroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionForeground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(Media.Brushes.Black, null, FreezableHelper.CoercerPour(() => SuggestionForegroundProperty)));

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
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => SelectedSuggestionBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la suggestion surlignée dans la liste.
    /// Défaut : noir (lisible sur le fond cyan).
    /// </summary>
    public static readonly DependencyProperty SelectedSuggestionForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedSuggestionForeground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(Media.Brushes.Black, null, FreezableHelper.CoercerPour(() => SelectedSuggestionForegroundProperty)));

    // ---- Dropdown : customisation du cadre de la
    // liste de suggestions. Ce qui existait deja : fond /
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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => DropdownBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => DropdownBorderBrushProperty)));

    /// <summary>
    /// Epaisseur de la bordure du cadre du dropdown. Defaut : 1
    /// (comme en v37, ou elle etait fixee a 1 dans le template).
    /// </summary>
    public static readonly DependencyProperty DropdownBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(DropdownBorderThickness),
            typeof(Thickness),
            typeof(SearchBoxCustom),
            new PropertyMetadata(new Thickness(1), null, CoerceEpaisseurBordure));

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
            new PropertyMetadata(null, null, CoerceCornerRadiusNullable));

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
                (Color)ColorConverter.ConvertFromString("#FFE5F1FB")), null, FreezableHelper.CoercerPour(() => SuggestionHoverBackgroundProperty)));

    /// <summary>
    /// Couleur du texte d'une suggestion quand la souris est dessus.
    /// Defaut : noir (lisible sur le fond clair du survol).
    /// </summary>
    public static readonly DependencyProperty SuggestionHoverForegroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionHoverForeground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(Media.Brushes.Black, null, FreezableHelper.CoercerPour(() => SuggestionHoverForegroundProperty)));

    // ---- Scrollbar de la liste de suggestions :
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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush, null, FreezableHelper.CoercerPour(() => ScrollBarThumbBrushProperty)));

    /// <summary>
    /// Couleur de la piste de la scrollbar de la liste de suggestions. Défaut : gris très clair
    /// #FFF0F0F0 (voir ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush, null, FreezableHelper.CoercerPour(() => ScrollBarTrackBrushProperty)));

    /// <summary>
    /// Couleur de la pastille de la scrollbar de la liste de suggestions au survol. Défaut :
    /// gris moyen #FFA8A8A8 (voir ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush, null, FreezableHelper.CoercerPour(() => ScrollBarHoverBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush, null, FreezableHelper.CoercerPour(() => ScrollBarPressedBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth, null, CoerceScrollBarWidth));

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar de la liste de suggestions. Défaut : 6
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(SearchBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity, null, CoerceScrollBarOpacity));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste de suggestions (quand
    /// ShowArrowButtons est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowHoverBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowForegroundProperty)));

    /// <summary>
    /// L'arbitrage molette maison de la liste de suggestions
    /// est-il actif ? Vrai par défaut (comportement actuel,
    /// nouveau v59) : transmise au ScrollViewerCustom interne de
    /// la liste (comme les 12 propriétés ScrollBar*), la molette
    /// défile les suggestions en tunnel (lignes par cran,
    /// Shift+molette horizontal, relais aux bouts). Faux : notre
    /// interception tunnel ne fait rien et le comportement natif
    /// de base s'applique — la liste défile en bulle comme une
    /// ListBox WPF plain (molette verticale seulement, événement
    /// consommé aux bouts, la page derrière la Popup ne défile
    /// pas). L'opt-out vise notre arbitrage tunnel, pas le
    /// défilement natif des suggestions. Liste fermée, vrai
    /// (défaut) relaie aussi la molette du champ à la page
    /// (rapport v0.1.84 : page SearchBox impossible à défiler) ;
    /// faux garde le comportement natif du champ, qui consomme.
    /// </summary>
    public static readonly DependencyProperty WheelScrollEnabledProperty =
        DependencyProperty.Register(
            nameof(WheelScrollEnabled),
            typeof(bool),
            typeof(SearchBoxCustom),
            new PropertyMetadata(true));

    // ---- Badge : contrat comme le Neon — 4 DPs,
    // rendu factorise dans BadgeHelper (Common.cs). BadgeText null
    // (defaut) = pas de pastille du tout. ----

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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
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
            typeof(SearchBoxCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). "3", "Nouveau").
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
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille. null (defaut) = blanc
    /// (applique par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(SearchBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(SearchBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceEpaisseurBordure));

    #endregion

    #region Propriétés

    /// <summary>Coins arrondis du champ.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du champ.")]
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

    /// <summary>Couleur de la loupe (teinte de l'image intégrée).</summary>
    [Category("Apparence")]
    [Description("Couleur de la loupe (teinte de l'image intégrée).")]
    public Brush IconColor
    {
        get => (Brush)GetValue(IconColorProperty);
        set => SetValue(IconColorProperty, value);
    }

    /// <summary>Couleur de la loupe quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Couleur de la loupe quand la souris est dessus.")]
    public Brush IconHoverColor
    {
        get => (Brush)GetValue(IconHoverColorProperty);
        set => SetValue(IconHoverColorProperty, value);
    }

    /// <summary>Couleur du X (effacer), teinte de l'image intégrée.</summary>
    [Category("Apparence")]
    [Description("Couleur du X (effacer), teinte de l'image intégrée.")]
    public Brush ClearIconColor
    {
        get => (Brush)GetValue(ClearIconColorProperty);
        set => SetValue(ClearIconColorProperty, value);
    }

    /// <summary>Couleur du X quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Couleur du X quand la souris est dessus.")]
    public Brush ClearIconHoverColor
    {
        get => (Brush)GetValue(ClearIconHoverColorProperty);
        set => SetValue(ClearIconHoverColorProperty, value);
    }

    /// <summary>Image de la loupe.</summary>
    [Category("Comportement")]
    [Description("Image de la loupe.")]
    public Media.ImageSource SearchIcon
    {
        get => (Media.ImageSource)GetValue(SearchIconProperty);
        set => SetValue(SearchIconProperty, value);
    }

    /// <summary>Image du X (effacer).</summary>
    [Category("Comportement")]
    [Description("Image du X (effacer).")]
    public Media.ImageSource ClearIcon
    {
        get => (Media.ImageSource)GetValue(ClearIconProperty);
        set => SetValue(ClearIconProperty, value);
    }

    /// <summary>Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »).</summary>
    [Category("Texte")]
    [Description("Texte d'aide affiché quand le champ est vide (ex. « Rechercher… »).")]
    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    /// <summary>Couleur du texte d'aide.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte d'aide.")]
    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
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

    // ---- Autocomplétion ----

    /// <summary>La liste des éléments à proposer en suggestion pendant qu'on tape.</summary>
    [Category("Données")]
    [Description("La liste des éléments à proposer en suggestion pendant qu'on tape.")]
    public System.Collections.IEnumerable ItemsSource
    {
        get => (System.Collections.IEnumerable)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>Chemin de la propriété à afficher pour chaque suggestion (ex. « Nom »).</summary>
    [Category("Données")]
    [Description("Chemin de la propriété à afficher pour chaque suggestion (ex. « Nom »).")]
    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    /// <summary>Comment le texte tapé filtre les suggestions : Contains (défaut : la suggestion contient le texte) ou StartsWith (la suggestion commence par le texte).</summary>
    [Category("Comportement")]
    [Description("Comment le texte tapé filtre les suggestions : Contains (défaut : la suggestion contient le texte) ou StartsWith (la suggestion commence par le texte).")]
    public AutoCompleteFilterMode FilterMode
    {
        get => (AutoCompleteFilterMode)GetValue(FilterModeProperty);
        set => SetValue(FilterModeProperty, value);
    }

    /// <summary>Nombre max de suggestions affichées.</summary>
    [Category("Comportement")]
    [Description("Nombre max de suggestions affichées.")]
    public int MaxSuggestions
    {
        get => (int)GetValue(MaxSuggestionsProperty);
        set => SetValue(MaxSuggestionsProperty, value);
    }

    /// <summary>Délai anti-rebond du refiltrage des suggestions, en millisecondes (défaut 0 = immédiat, borné [0, 10 000]).</summary>
    [Category("Comportement")]
    [Description("Délai anti-rebond du refiltrage des suggestions, en millisecondes (défaut 0 = immédiat, borné [0, 10 000]).")]
    public int SearchDelay
    {
        get => (int)GetValue(SearchDelayProperty);
        set => SetValue(SearchDelayProperty, value);
    }

    /// <summary>La liste de suggestions est-elle ouverte ? (lecture/écriture en code/XAML, comme IsDropDownOpen du ComboBoxCustom.)</summary>
    [Category("Données")]
    [Description("La liste de suggestions est-elle ouverte ? (lecture/écriture en code/XAML, comme IsDropDownOpen du ComboBoxCustom.)")]
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Hauteur max de la liste de suggestions (au-delà, elle défile).</summary>
    [Category("Disposition")]
    [Description("Hauteur max de la liste de suggestions (au-delà, elle défile).")]
    public double MaxDropDownHeight
    {
        get => (double)GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    /// <summary>Fond d'une suggestion dans la liste.</summary>
    [Category("Apparence")]
    [Description("Fond d'une suggestion dans la liste.")]
    public Brush SuggestionBackground
    {
        get => (Brush)GetValue(SuggestionBackgroundProperty);
        set => SetValue(SuggestionBackgroundProperty, value);
    }

    /// <summary>Couleur du texte d'une suggestion dans la liste.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte d'une suggestion dans la liste.")]
    public Brush SuggestionForeground
    {
        get => (Brush)GetValue(SuggestionForegroundProperty);
        set => SetValue(SuggestionForegroundProperty, value);
    }

    /// <summary>Fond de la suggestion surlignée (flèches / souris) dans la liste.</summary>
    [Category("Apparence")]
    [Description("Fond de la suggestion surlignée (flèches / souris) dans la liste.")]
    public Brush SelectedSuggestionBackground
    {
        get => (Brush)GetValue(SelectedSuggestionBackgroundProperty);
        set => SetValue(SelectedSuggestionBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la suggestion surlignée dans la liste.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte de la suggestion surlignée dans la liste.")]
    public Brush SelectedSuggestionForeground
    {
        get => (Brush)GetValue(SelectedSuggestionForegroundProperty);
        set => SetValue(SelectedSuggestionForegroundProperty, value);
    }

    // ---- Dropdown ----

    /// <summary>Fond du cadre du dropdown (la boite autour de la liste) ET des items (v53, P13 : avant, les items gardaient SuggestionBackground même quand on posait cette couleur).</summary>
    [Category("Apparence")]
    [Description("Fond du cadre du dropdown (la boite autour de la liste) ET des items (v53, P13 : avant, les items gardaient SuggestionBackground même quand on posait cette couleur).")]
    public Brush? DropdownBackground
    {
        get => (Brush?)GetValue(DropdownBackgroundProperty);
        set => SetValue(DropdownBackgroundProperty, value);
    }

    /// <summary>Couleur de la bordure du cadre du dropdown.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure du cadre du dropdown.")]
    public Brush? DropdownBorderBrush
    {
        get => (Brush?)GetValue(DropdownBorderBrushProperty);
        set => SetValue(DropdownBorderBrushProperty, value);
    }

    /// <summary>Epaisseur de la bordure du cadre du dropdown.</summary>
    [Category("Apparence")]
    [Description("Epaisseur de la bordure du cadre du dropdown.")]
    public Thickness DropdownBorderThickness
    {
        get => (Thickness)GetValue(DropdownBorderThicknessProperty);
        set => SetValue(DropdownBorderThicknessProperty, value);
    }

    /// <summary>Coins arrondis du cadre du dropdown.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du cadre du dropdown.")]
    public CornerRadius? DropdownCornerRadius
    {
        get => (CornerRadius?)GetValue(DropdownCornerRadiusProperty);
        set => SetValue(DropdownCornerRadiusProperty, value);
    }

    /// <summary>Fond d'une suggestion quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond d'une suggestion quand la souris est dessus.")]
    public Brush SuggestionHoverBackground
    {
        get => (Brush)GetValue(SuggestionHoverBackgroundProperty);
        set => SetValue(SuggestionHoverBackgroundProperty, value);
    }

    /// <summary>Couleur du texte d'une suggestion quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte d'une suggestion quand la souris est dessus.")]
    public Brush SuggestionHoverForeground
    {
        get => (Brush)GetValue(SuggestionHoverForegroundProperty);
        set => SetValue(SuggestionHoverForegroundProperty, value);
    }

    // ---- Scrollbar de la liste de suggestions :
    // transmises au ScrollViewerCustom interne du template de la
    // liste (voir BuildDropDownListTemplate).

    /// <summary>Couleur de la pastille de la scrollbar de la liste de suggestions.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar de la liste de suggestions.")]
    public Brush ScrollBarThumbBrush
    {
        get => (Brush)GetValue(ScrollBarThumbBrushProperty);
        set => SetValue(ScrollBarThumbBrushProperty, value);
    }

    /// <summary>Couleur de la piste de la scrollbar de la liste de suggestions.</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste de la scrollbar de la liste de suggestions.")]
    public Brush ScrollBarTrackBrush
    {
        get => (Brush)GetValue(ScrollBarTrackBrushProperty);
        set => SetValue(ScrollBarTrackBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar de la liste de suggestions au survol.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar de la liste de suggestions au survol.")]
    public Brush ScrollBarHoverBrush
    {
        get => (Brush)GetValue(ScrollBarHoverBrushProperty);
        set => SetValue(ScrollBarHoverBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar de la liste de suggestions pendant le drag.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar de la liste de suggestions pendant le drag.")]
    public Brush ScrollBarPressedBrush
    {
        get => (Brush)GetValue(ScrollBarPressedBrushProperty);
        set => SetValue(ScrollBarPressedBrushProperty, value);
    }

    /// <summary>Largeur de la scrollbar de la liste de suggestions, en px.</summary>
    [Category("Disposition")]
    [Description("Largeur de la scrollbar de la liste de suggestions, en px.")]
    public double ScrollBarWidth
    {
        get => (double)GetValue(ScrollBarWidthProperty);
        set => SetValue(ScrollBarWidthProperty, value);
    }

    /// <summary>Coins arrondis de la pastille de la scrollbar de la liste de suggestions.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la pastille de la scrollbar de la liste de suggestions.")]
    public CornerRadius ScrollBarCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarCornerRadiusProperty);
        set => SetValue(ScrollBarCornerRadiusProperty, value);
    }

    /// <summary>Opacité de la scrollbar de la liste de suggestions (0 = invisible, 1 = opaque).</summary>
    [Category("Apparence")]
    [Description("Opacité de la scrollbar de la liste de suggestions (0 = invisible, 1 = opaque).")]
    public double ScrollBarOpacity
    {
        get => (double)GetValue(ScrollBarOpacityProperty);
        set => SetValue(ScrollBarOpacityProperty, value);
    }

    /// <summary>Affiche des flèches aux deux bouts de la scrollbar de la liste de suggestions (haut / bas) pour défiler ligne par ligne.</summary>
    [Category("Comportement")]
    [Description("Affiche des flèches aux deux bouts de la scrollbar de la liste de suggestions (haut / bas) pour défiler ligne par ligne.")]
    public bool ShowArrowButtons
    {
        get => (bool)GetValue(ShowArrowButtonsProperty);
        set => SetValue(ShowArrowButtonsProperty, value);
    }

    /// <summary>Coins arrondis de la PISTE de la scrollbar de la liste de suggestions (la barre extérieure, pas la pastille).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la PISTE de la scrollbar de la liste de suggestions (la barre extérieure, pas la pastille).")]
    public CornerRadius ScrollBarTrackCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarTrackCornerRadiusProperty);
        set => SetValue(ScrollBarTrackCornerRadiusProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar de la liste de suggestions (quand ShowArrowButtons est vrai).</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar de la liste de suggestions (quand ShowArrowButtons est vrai).")]
    public Brush? ScrollBarArrowBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowBackgroundProperty);
        set => SetValue(ScrollBarArrowBackgroundProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar de la liste de suggestions quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar de la liste de suggestions quand la souris est dessus.")]
    public Brush? ScrollBarArrowHoverBackground
    {
        get => (Brush?)GetValue(ScrollBarArrowHoverBackgroundProperty);
        set => SetValue(ScrollBarArrowHoverBackgroundProperty, value);
    }

    /// <summary>Couleur des triangles des flèches de la scrollbar de la liste de suggestions (quand ShowArrowButtons est vrai).</summary>
    [Category("Apparence")]
    [Description("Couleur des triangles des flèches de la scrollbar de la liste de suggestions (quand ShowArrowButtons est vrai).")]
    public Brush? ScrollBarArrowForeground
    {
        get => (Brush?)GetValue(ScrollBarArrowForegroundProperty);
        set => SetValue(ScrollBarArrowForegroundProperty, value);
    }

    /// <summary>L'arbitrage molette maison de la liste de suggestions est-il actif ? Vrai par défaut ; faux = défilement natif WPF des suggestions.</summary>
    [Category("Comportement")]
    [Description("L'arbitrage molette maison de la liste de suggestions est-il actif ? Vrai par défaut (nouveau v59) ; faux = défilement natif WPF des suggestions.")]
    public bool WheelScrollEnabled
    {
        get => (bool)GetValue(WheelScrollEnabledProperty);
        set => SetValue(WheelScrollEnabledProperty, value);
    }

    // ---- Badge ----

    /// <summary>Texte de la pastille badge (ex. « 3 »).</summary>
    [Category("Badge")]
    [Description("Texte de la pastille badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Le coin ou se pose la pastille.</summary>
    [Category("Badge")]
    [Description("Le coin ou se pose la pastille.")]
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

    private Controls.Button? _clearButton;
    private Controls.Button? _searchButton;
    private Controls.Border? _searchButtonBorder;
    private Controls.Border? _clearButtonBorder;

    private Controls.Image? _searchImage;
    private Controls.Image? _clearImage;
    private bool _isSearchIconHovered;
    private bool _isClearIconHovered;

    // ---- Autocomplétion ----
    private Popup? _suggestionPopup;
    private PopupFocusHelper.SurveillanceExemption? _surveillanceFocus;
    private Controls.ListBox? _suggestionListBox;

    // Accessibilité (UIA, balayage anomalies latentes
    // 2026-12-05) : la liste de suggestions, exposée
    // comme enfant UIA du champ quand elle est ouverte
    // (elle vit dans un Popup, hors de l'arbre visuel).
    internal UIElement? PartieListeSuggestionsUIA => _suggestionListBox;

    // Pastille badge : créée une seule fois dans
    // OnApplyTemplate, ajoutée à la grille racine.
    private Controls.Border? _badge;

    // Suggestions filtrées (la ListBox est liée à cette collection
    // en code, dans OnApplyTemplate — pas en XAML, parce qu'elle
    // est interne au contrôle).
    private readonly ListeSure _suggestions = new(silencieuse: false);

    // Vrai pendant qu'on pose le Text du choix (ChooseSuggestion) :
    // évite que OnTextChanged relance le filtre et rouvre la Popup.
    private bool _isChoosingSuggestion;

    // Suppression d'ouverture automatique apres masquage
    // (v0.2.10, rapport Samuel v0.2.9 : scroll mort nulle
    // part une fois la page SearchBox ouverte). Page cachee
    // liste ouverte/focus dans le champ, puis reaffichee :
    // la restauration de focus declenchait OnGotFocus ->
    // RefreshSuggestions -> reouverture fantome, Popup
    // StaysOpen=False capture comprise, possiblement hors
    // viewport apres le ScrollToTop differe de la vitrine.
    // Le drapeau tombe sur geste reel seulement : clic
    // gauche dans le champ, frappe (PreviewTextInput,
    // Retour arriere/Suppr), fleche Bas liste fermee, ou
    // IsDropDownOpen=true explicite du consommateur
    // (callback DP). GotFocus, Text pose en code, source
    // changee, minuteur SearchDelay : aucun ne le leve.
    private bool _ouvertureAutoSupprimeeApresMasquage;

    // Masquage (PopupFollowHelper, distinct du
    // dechargement) : armer la suppression si la liste etait
    // ouverte ou le focus dans le champ — un champ jamais
    // focalise garde l'ouverture normale au premier Tab/clic
    // apres affichage. Fermer dans tous les cas.
    private void AuMasquage()
    {
        if (IsDropDownOpen || IsKeyboardFocusWithin || IsFocused)
            _ouvertureAutoSupprimeeApresMasquage = true;
        if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false);
    }

    // Filtrage des suggestions : helper partagé avec
    // AutoCompleteBoxCustom (Common.cs) — matérialisation et
    // textes cachés, filtrage incrémental, plafond effectif.
    private readonly SuggestionFilterHelper _filtre = new();

    // Refiltre différé (SearchDelay, v61) : créé sans
    // minuteur ; le DispatcherTimer paresseux ne naît qu'au
    // premier report demandé (RefiltrageDiffere, partagé
    // avec AutoCompleteBoxCustom, RA5.8).
    // Assigné dans le constructeur (un initialiseur de champ
    // ne peut pas référencer RefreshSuggestions, CS0236) ;
    // les callbacks DP ne partent qu'après construction.
    private readonly RefiltrageDiffere _refiltrageDiffere;

    // Vide l'attente du refiltrage différé en refiltrant tout
    // de suite (Entrée, loupe, SearchDelay ramené à 0) : la
    // liste est à jour avant l'événement qui suit, et le
    // minuteur ne refiltre pas une seconde fois derrière.
    private void ViderRefiltrageDiffere()
    {
        if (!_refiltrageDiffere.EnAttente) return;
        _refiltrageDiffere.Annuler();
        RefreshSuggestions();
    }

    // Dernière position du contrôle à l'écran (pour faire suivre
    // la liste). Suivi de la Popup partagé : PopupFollowHelper
    // (Common.cs) tient la garde VIE-02, le suivi LayoutUpdated
    // et la fermeture au déchargement — avant, ce mécanisme
    // était recopié dans chaque contrôle à popup.
    private readonly PopupFollowHelper _suiviPopup;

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

    /// <summary>SearchBoxCustom().</summary>
    public SearchBoxCustom()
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
        _ = new ThemeBrushFallback(this, SearchIconHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        _ = new ThemeBrushFallback(this, ClearIconHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        _ = new ThemeBrushFallback(this, ScrollBarHoverBrushProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFA8A8A8")));
        _ = new ThemeBrushFallback(this, ScrollBarArrowHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        // Mêmes défauts classiques que les mots de passe (fond blanc,
        // bordure grise, taille de base) : un TextBox n'a pas de
        // Background/BorderBrush par défaut quand on remplace son
        // template. Posés avec SetCurrentValue : un Style ou une
        // valeur en XAML reprend le dessus normalement.
        // Background/BorderBrush : défauts en métadonnées (lot 277), pas en valeur locale.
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
        // Lot 278 : couleurs reliées au thème par défaut, retombées
        // historiques sans thème ; valeur utilisateur toujours gagnante.
        _ = new ThemeBrushFallback(this, WatermarkColorProperty, ThemeManager.ForegroundSecondaryKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF808080")));
        _ = new ThemeBrushFallback(this, SuggestionBackgroundProperty, ThemeManager.SurfaceKey, Media.Brushes.White);
        _ = new ThemeBrushFallback(this, SuggestionForegroundProperty, ThemeManager.ForegroundKey, Media.Brushes.Black);
        _ = new ThemeBrushFallback(this, SelectedSuggestionBackgroundProperty, ThemeManager.AccentKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
        _ = new ThemeBrushFallback(this, SelectedSuggestionForegroundProperty, ThemeManager.AccentForegroundKey, Media.Brushes.Black);
        _ = new ThemeBrushFallback(this, SuggestionHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        _ = new ThemeBrushFallback(this, SuggestionHoverForegroundProperty, ThemeManager.ForegroundKey, Media.Brushes.Black);

        // Retrait du parent liste ouverte : on ferme proprement au
        // déchargement (PopupFollowHelper, Common.cs).
        _suiviPopup = new PopupFollowHelper(this, () => _suggestionPopup,
            () => { if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false); },
            auMasquage: AuMasquage);
        _suiviPopup.Attacher();

        // Refiltre différé (SearchDelay) : le tick du minuteur
        // refiltre par le chemin normal (garde de réentrance
        // de RefreshSuggestions inclus).
        _refiltrageDiffere = new RefiltrageDiffere(() => RefreshSuggestions());

        // Source observable modifiée : le helper a invalidé ses
        // caches, on refiltre (immédiatement : un changement de
        // source n'est pas une frappe, le délai ne s'y applique
        // pas — et l'attente en cours est annulée pour ne pas
        // refiltrer deux fois).
        _filtre.SourceChangee += () =>
        {
            _refiltrageDiffere.Annuler();
            RefreshSuggestions(preserverSurlignage: true);
        };

        // Abonnement INCC lié à l'arbre (2026-12-05, fuite
        // prouvée) : le helper s'abonne directement à la
        // collection consommateur — désabonnement au Unloaded
        // (une collection partagée ne retient plus le contrôle
        // retiré), réabonnement + invalidation au Loaded.
        Loaded += (_, _) => _filtre.Activer();
        Unloaded += (_, _) =>
        {
            _filtre.Desactiver();
            // Aucun refiltrage différé sur un contrôle détaché,
            // et le minuteur actif ne retient plus le contrôle
            // retiré (SearchDelay).
            _refiltrageDiffere.Arreter();
        };


        // Garde de collage/dépôt (re-vérification cycle de
        // vie/hostiles 2026-12-06) : refus au-delà du plafond
        // global de texte (CollageTextePlain, Securite.cs).
        CollageTextePlain.Garder(this, this, PasteRefusedEvent);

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

    // Badge : les 4 DPs appellent RefreshBadge().
    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom box)
        {
            box.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(box, e.OldValue as string, e.NewValue as string);
        }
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
            // ClearIcon null ↔ image : la visibilité du bouton entier
            // suit.
            box.RefreshClearButtonVisibility();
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

    // La lueur est appliquée sur la bordure du champ (PART_GlowBorder),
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

    #region Validation (nouveau v61)

    private static void OnValidationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBoxCustom control) control.RefreshValidation();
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
    /// Délégué à IconTintHelper (Common.cs, v59) : garde de
    /// dimensions (4 Mpx), arithmétique sûre, échec = source non
    /// teintée, cache borné — la même politique que les autres
    /// teintes de la librairie.
    /// </summary>
    private static Media.ImageSource? TintedIconImage(Media.ImageSource? source, Brush? brush) =>
        IconTintHelper.Teinter(source, brush);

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
        // SearchIcon null : le bouton entier disparaît — avant,
        // seule l'image était masquée et le bouton invisible restait
        // cliquable (zone morte qui levait SearchIconClicked) et
        // occupait sa colonne.
        if (_searchButton != null)
            _searchButton.Visibility = SearchIcon == null ? Visibility.Collapsed : Visibility.Visible;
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
        _searchButtonBorder ??= _searchButton?.Template?.FindName("searchButtonBorder", _searchButton) as Controls.Border;
        _clearButtonBorder ??= _clearButton?.Template?.FindName("clearButtonBorder", _clearButton) as Controls.Border;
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

    // Taille des boutons ronds (loupe + X), responsive : un
    // carré de (hauteur du champ − bordure − Padding vertical −
    // 2 px d'air). À 32 px de haut (défaut) : 24 px — le cercle
    // de survol reste DANS le champ (avant, 28 px fixes
    // dépassaient de 2 px et le cercle sortait du champ). Sur un
    // champ plus haut, les boutons grandissent avec lui ; les
    // icônes dedans (16 px / 14 px) restent fixes et centrées.
    // La réserve est calculée sur les valeurs RÉELLES
    // (BorderThickness et Padding peuvent changer en XAML).
    // Appelé au chargement et à chaque redimensionnement
    // (SizeChanged).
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

    /// <summary>Search.</summary>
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

    /// <summary>SearchIconClicked.</summary>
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

    /// <summary>SuggestionChosen.</summary>
    public event SuggestionSelectedEventHandler SuggestionChosen
    {
        add => AddHandler(SuggestionChosenEvent, value);
        remove => RemoveHandler(SuggestionChosenEvent, value);
    }

    /// <summary>
    /// Se déclenche quand la liste de suggestions s'ouvre
    /// (IsDropDownOpen passe à vrai) (nouveau v59, décision
    /// D14 de l'audit 2e ronde : symétrique du DropDownOpened
    /// d'AutoCompleteBoxCustom et du ComboBoxCustom).
    /// En XAML : DropDownOpened="MaRecherche_DropDownOpened".
    /// </summary>
    public static readonly RoutedEvent DropDownOpenedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownOpened),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(SearchBoxCustom));

    /// <summary>DropDownOpened.</summary>
    public event RoutedEventHandler DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand la liste de suggestions se ferme
    /// (IsDropDownOpen passe à faux : choix, Échap, clic
    /// extérieur, retrait du parent) (nouveau v59, décision
    /// D14 de l'audit 2e ronde : symétrique du DropDownClosed
    /// d'AutoCompleteBoxCustom — avant, aucun événement
    /// public ne signalait la fermeture).
    /// En XAML : DropDownClosed="MaRecherche_DropDownClosed".
    /// En code : maRecherche.DropDownClosed += (s, e) => Valider(maRecherche.Text);
    /// </summary>
    public static readonly RoutedEvent DropDownClosedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownClosed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(SearchBoxCustom));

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
    /// inséré, le champ est inchangé. La troncature native à
    /// MaxLength (parité TextBox) ne lève pas cet événement :
    /// sous le plafond global, coller trop de texte tronque
    /// comme le TextBox de WPF. Événement de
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
            typeof(SearchBoxCustom));

    /// <summary>PasteRefused.</summary>
    public event PasteRefusedEventHandler PasteRefused
    {
        add => AddHandler(PasteRefusedEvent, value);
        remove => RemoveHandler(PasteRefusedEvent, value);
    }

    /// <summary>OnApplyTemplate().</summary>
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

        _clearButton = GetTemplateChild("PART_ClearButton") as Controls.Button;
        _searchButton = GetTemplateChild("PART_SearchButton") as Controls.Button;
        // Noms UIA des boutons loupe/X : contenu Image seule, peers
        // de base sans nom — boutons sans libellé au balayage du
        // lecteur d'écran. Noms localisés, posés après
        // GetTemplateChild (piège UIA-10) et rafraîchis au
        // changement de Language.
        NommerBoutonsUIA();
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        RefreshValidation();
        _searchImage = GetTemplateChild("PART_SearchImage") as Controls.Image;
        _clearImage = GetTemplateChild("PART_ClearImage") as Controls.Image;
        _suggestionPopup = GetTemplateChild("PART_SuggestionPopup") as Popup;
        _suggestionListBox = GetTemplateChild("PART_SuggestionListBox") as Controls.ListBox;
        // Les bordures de survol vivent dans le template des boutons
        // : on les retrouve via le Template du bouton, pas celui du
        // contrôle. (Elles ne sont pas encore créées ici : le
        // template du bouton s'applique après celui du champ.
        // EnsureIconButtonBorders les retrouve à la demande, la
        // première fois qu'on en a besoin.) Réapplication du
        // template : on oublie les bordures de l'ancien template,
        // sinon le ??= de EnsureIconButtonBorders garderait des
        // bordures détachées.
        _searchButtonBorder = null;
        _clearButtonBorder = null;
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
            // Contrat forcé : un template consommateur qui omet
            // SelectionMode="Single" ou la virtualisation cassait le
            // choix (sélection multiple, défilement O(n) sans recyclage
            // sur une source géante). Le code ne gère qu'une sélection
            // simple virtualisée : on la pose ici.
            _suggestionListBox.SelectionMode = Controls.SelectionMode.Single;
            VirtualizingStackPanel.SetIsVirtualizing(_suggestionListBox, true);
            VirtualizingStackPanel.SetVirtualizationMode(_suggestionListBox, VirtualizationMode.Recycling);
            // Nom UIA gardé des items : la liste interne est une
            // ListeSuggestions dont le peer replie sur le texte affiché
            // résolu.
            if (_suggestionListBox is ListeSuggestions listeSuggestions)
                listeSuggestions.CheminAffichage = DisplayMemberPath;
            _suggestionListBox.PreviewMouseLeftButtonUp += SuggestionListBox_PreviewMouseLeftButtonUp;
            _suggestionListBox.KeyDown += SuggestionListBox_KeyDown;
            // Template de la liste et style des lignes, construits en
            // code : leurs liaisons portent Source = this (couleurs,
            // CornerRadius, scrollbar) et la liste est dans un Popup, un
            // FindAncestor ne traverserait pas sa frontière (voir la doc
            // de la classe). La virtualisation, elle, est posée en XAML.
            _suggestionListBox.Template = BuildDropDownListTemplate();
            _suggestionListBox.ItemContainerStyle = BuildSuggestionItemStyle();
        }

        // Pastille badge : créée une seule fois, ajoutée à la grille
        // racine (au-dessus du champ, elle dépasse de 10 px — une
        // Grid ne rogne pas ses enfants). Si le template est
        // réappliqué, on la rattache à la nouvelle grille au lieu
        // d'en ajouter une deuxième.
        Grid? rootGrid = GetTemplateChild("PART_FieldGrid") as Grid;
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
        // Template sans liste : un IsDropDownOpen resté vrai (posé
        // en XAML, ou template réappliqué sans
        // PART_SuggestionListBox) ouvrirait un Popup vide que
        // RefreshSuggestions ne ferme plus (retour anticipé sur
        // liste null).
        if (_suggestionListBox == null) SetCurrentValue(IsDropDownOpenProperty, false);
        _refiltrageDiffere.Annuler();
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
    /// <summary>OnTextChanged(TextChangedEventArgs).</summary>
    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        RefreshClearButtonVisibility();
        if (_isChoosingSuggestion) return;
        // SearchDelay (v61) : la frappe (re)arme le compte à
        // rebours au lieu de refiltrer tout de suite — seul le
        // texte final est filtré, une fois. TextChanged, lui,
        // est déjà parti (base ci-dessus) : l'app voit le
        // texte en direct, comme avant. À 0, refiltrage
        // immédiat, aucun minuteur.
        if (SearchDelay > 0) _refiltrageDiffere.Armer(SearchDelay);
        else RefreshSuggestions();
    }

    // Focus : entrer dans le champ (re)ouvre la liste des suggestions
    // (champ vide = toutes, via RefreshSuggestions). Apres un choix,
    // le garde _isChoosingSuggestion de RefreshSuggestions empeche la
    // reouverture par le Focus() du choix.
    /// <summary>OnGotFocus(RoutedEventArgs).</summary>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        // Le GotFocus bulle depuis les enfants du Popup (la route
        // d'événements du contenu d'un Popup remonte à son parent
        // logique, Popup.GetUIParentCore — source WPF) : cliquer la
        // scrollbar ou un item, ou naviguer au clavier dans la
        // liste, relançait RefreshSuggestions, qui remettait
        // SelectedIndex à 0 et le défilement en haut — la navigation
        // clavier dans la liste était impossible au-delà du premier
        // item. Le focus déjà dans la liste ne refiltre pas.
        if (_suggestionListBox != null && _suggestionListBox.IsKeyboardFocusWithin) return;
        // GotFocus : refiltrage immédiat (SearchDelay ne
        // retarde que les frappes) ; l'attente en cours est
        // annulée pour ne pas refiltrer deux fois.
        _refiltrageDiffere.Annuler();
        RefreshSuggestions();
    }

    // Perte du focus clavier : sans
    // elle, quitter le champ au clavier (Shift+Tab, focus
    // programmatique, SetFocus UIA) laissait la liste ouverte
    // — StaysOpen=false ne ferme que sur clic extérieur et
    // désactivation d'app. Deux listes pouvaient même rester
    // ouvertes ensemble. On ferme quand le nouveau focus
    // n'est ni le champ, ni un de ses descendants visuels,
    // ni le contenu du Popup (clic dans la liste, navigation
    // clavier dedans : le focus y reste légitime).
    // Molette liste fermée : relayée à la page (rapport
    // v0.1.84, même mécanisme que PasswordBox/AutoComplete —
    // SearchBox n'avait pas ce relais, et le ScrollViewer
    // interne du champ consommait MouseWheel sans rien
    // défiler : la page de la vitrine ne défilait plus sur les
    // exemples). Liste ouverte, la molette reste aux
    // suggestions ; WheelScrollEnabled faux garde le natif.
    /// <summary>OnPreviewMouseWheel(MouseWheelEventArgs).</summary>
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        // Filet anti-piege (v0.2.10) : liste ouverte, molette
        // capturee par le Popup avec curseur hors Popup +
        // champ = fermer + relayer a la page, jamais scroll
        // mort. Sur la liste : suggestions defilent ; sur le
        // champ : comportement actuel. Voir
        // PopupFollowHelper.TraiterMoletteHorsPopup.
        if (IsDropDownOpen
            && PopupFollowHelper.TraiterMoletteHorsPopup(this, _suggestionPopup, e,
                () => SetCurrentValue(IsDropDownOpenProperty, false)))
            return;
        if (!IsDropDownOpen && WheelScrollEnabled
            && WheelScrollHelper.RelayerMoletteAncetre(this, e)) return;
        base.OnPreviewMouseWheel(e);
    }

    // Geste reel (v0.2.10) : clic gauche dans le champ leve
    // la suppression apres masquage ; deja focalise, la
    // liste rouvre tout de suite (aucun GotFocus ne suivra),
    // sinon le GotFocus du clic l'ouvrira.
    /// <inheritdoc/>
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        if (e.ChangedButton == MouseButton.Left
            && _ouvertureAutoSupprimeeApresMasquage)
        {
            _ouvertureAutoSupprimeeApresMasquage = false;
            if (IsKeyboardFocusWithin || IsFocused)
                RefreshSuggestions();
        }
    }

    // Geste reel (v0.2.10) : la frappe leve la suppression
    // avant le TextChanged qui refiltre (SearchDelay inclus :
    // le minuteur refiltrera drapeau deja tombe). Un Text
    // pose en code ne passe pas par PreviewTextInput.
    /// <inheritdoc/>
    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        _ouvertureAutoSupprimeeApresMasquage = false;
        base.OnPreviewTextInput(e);
    }

    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsDropDownOpen) return;
        if (e.NewFocus is DependencyObject nouveau)
        {
            if (nouveau == this || IsAncestorOf(nouveau)) return;
            if (_suggestionPopup?.Child is DependencyObject contenu
                && (contenu == nouveau || (contenu is Visual visuel && visuel.IsAncestorOf(nouveau))))
                return;
            // Exemption popup frère (HORM-09, balayage famille
            // 2026-12-06) : même parité native qu'AutoComplete
            // — le focus accueilli par le Popup ouvert d'un
            // frère ne ferme pas la liste.
            if (PopupFocusHelper.FocusDansPopupFrere(nouveau, this))
            {
                // Réarmement : même surveillance qu'AutoComplete — la
                // fermeture ultérieure du frère ne doit pas laisser la liste
                // périmée ouverte. Surveillance armée dès l'ouverture :
                // l'exemption réattribue le frère qui accueille le focus.
                ArmerSurveillanceFocus(nouveau);
                return;
            }
        }
        SetCurrentValue(IsDropDownOpenProperty, false);
    }

    // Armement de la surveillance de réarmement : armée dès
    // l'ouverture par le callback du DP, réattribuée à chaque
    // exemption, désarmée à la fermeture — une liste ouverte par
    // code sans focus du champ n'a aucun OnLostKeyboardFocus
    // pour armer à l'exemption.
    private void ArmerSurveillanceFocus(DependencyObject? focusActuel)
    {
        if (_surveillanceFocus != null)
        {
            _surveillanceFocus.Attribuer(focusActuel);
            return;
        }
        _surveillanceFocus = PopupFocusHelper.RearmerApresExemption(this, focusActuel,
            n => n == this || IsAncestorOf(n)
                || (_suggestionPopup?.Child is DependencyObject c
                    && (c == n || (c is Visual v && v.IsAncestorOf(n)))),
            () => IsDropDownOpen,
            () => SetCurrentValue(IsDropDownOpenProperty, false),
            () => _surveillanceFocus = null);
    }

    private void DesarmerSurveillanceFocus()
    {
        _surveillanceFocus?.Desarmer();
        _surveillanceFocus = null;
    }

    // Propriétés héritées qui changent le comportement sans
    // callback propre : désactiver le champ pendant que la liste
    // est ouverte la laissait affichée (Popup.StaysOpen=false ne
    // réagit pas à IsEnabled) ; passer en lecture seule doit
    // fermer la liste (le choix modifierait Text) et masquer le
    // X ; Padding/BorderThickness entrent dans la taille
    // responsive des boutons, recalculée seulement au
    // SizeChanged avant. Noms UIA localisés des boutons loupe/X
    // : pose initiale et rafraîchissement au changement de
    // Language, sans écraser un nom du consommateur (variantes
    // connues, voir UiaHelper.PoserNomLocaliseUia).
    private void NommerBoutonsUIA()
    {
        UiaHelper.PoserNomLocaliseUia(_searchButton, "SearchBox_Search", "Search",
            StringTable.Get("SearchBox_Search", "Search", null, Language.IetfLanguageTag));
        UiaHelper.PoserNomLocaliseUia(_clearButton, "TextBox_Clear", "Clear text",
            StringTable.Get("TextBox_Clear", "Clear text", null, Language.IetfLanguageTag));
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
        if (e.Property == LanguageProperty) NommerBoutonsUIA();
        if (e.Property == IsEnabledProperty)
        {
            if (!IsEnabled) SetCurrentValue(IsDropDownOpenProperty, false);
        }
        else if (e.Property == IsReadOnlyProperty)
        {
            RefreshClearButtonVisibility();
            _refiltrageDiffere.Annuler();
            RefreshSuggestions();
        }
        else if (e.Property == PaddingProperty || e.Property == BorderThicknessProperty)
        {
            RefreshIconButtonSizes();
        }
    }

    // Clavier des suggestions (nouveau v37, RA4.3 : PreviewKeyDown
    // pour devancer la base). Quand la liste est ouverte : Bas/Haut
    // naviguent, Entrée CHOISIT la suggestion (et ne lance PAS
    // Search — voir SuggestionChosen), Échap ferme. Quand elle est
    // fermée, Entrée tombe dans OnKeyDown et lance Search comme avant.
    /// <summary>OnPreviewKeyDown(KeyEventArgs).</summary>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled) return;

        // Modificateurs : Bas/Haut/ Entrée/Tab ne sont interceptés
        // que sans aucun modificateur. Avant, Ctrl+Bas (paragraphe
        // suivant), Shift+Bas (extension de sélection), Shift+Tab
        // (navigation arrière), Ctrl+Tab et Shift+Entrée (saut de
        // ligne) étaient volés par la liste.
        bool sansModificateur = Keyboard.Modifiers == ModifierKeys.None;

        // Gestes reels (v0.2.10) : Bas liste fermee (branche
        // ci-dessous), Retour arriere/Suppr (le TextChanged
        // d'edition suit ce Preview) levent la suppression
        // apres masquage.
        if ((e.Key == Key.Down && sansModificateur)
            || e.Key == Key.Back || e.Key == Key.Delete)
            _ouvertureAutoSupprimeeApresMasquage = false;

        if (IsDropDownOpen)
        {
            if (e.Key == Key.Down && sansModificateur)
            {
                MoveSuggestionHighlight(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Up && sansModificateur)
            {
                MoveSuggestionHighlight(-1);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && sansModificateur)
            {
                // SearchDelay : Entrée n'attend jamais le délai —
                // l'attente est vidée (refiltrage immédiat) pour
                // que le choix porte sur la liste à jour.
                ViderRefiltrageDiffere();
                // Entrée n'est avalée que si un choix existe : liste ouverte
                // sans suggestion (ouverte à la main), Entrée tombait dans
                // le vide et Search ne partait jamais. Sans choix, elle
                // retombe dans OnKeyDown.
                object? choixEntree = _suggestionListBox?.SelectedItem ?? FirstSuggestion();
                if (choixEntree != null)
                {
                    ChooseSuggestion(choixEntree);
                    e.Handled = true;
                }
            }
            // Tab : comme Entrée — choisit la suggestion surlignée et ne
            // déplace PAS le focus (e.Handled = true). Sans suggestion
            // surlignée, on laisse Tab déplacer le focus.
            else if (e.Key == Key.Tab && sansModificateur)
            {
                ViderRefiltrageDiffere();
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
        else if (e.Key == Key.Down && sansModificateur)
        {
            // Liste fermée : Bas rouvre les suggestions s'il y en a.
            // RefreshSuggestions décide de l'ouverture (focus,
            // lecture seule, désactivé) : on ne marque Handled
            // que si la liste s'est réellement ouverte, sinon
            // Bas garde son rôle d'édition (curseur ligne
            // suivante en multiligne). Bas n'attend pas
            // SearchDelay : refiltrage immédiat, attente annulée.
            _refiltrageDiffere.Annuler();
            RefreshSuggestions();
            if (IsDropDownOpen) e.Handled = true;
        }
    }

    private void RefreshClearButtonVisibility()
    {
        if (_clearButton == null) return;
        // ClearIcon null = pas de X du tout : sans ce test, le
        // bouton restait Visible avec une image Collapsed — zone
        // cliquable invisible qui effaçait le texte. IsReadOnly : le
        // X ne doit pas effacer un champ en lecture seule (parité
        // avec le bouton effacer du TextBox de base).
        _clearButton.Visibility = ClearIcon == null || IsReadOnly || string.IsNullOrEmpty(Text)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        // Lecture seule : le bouton est masqué, mais un clic déjà en
        // vol ne doit pas effacer.
        if (IsReadOnly) return;
        SetCurrentValue(TextProperty, string.Empty);
        Focus();
    }

    // Clic sur la loupe : l'utilisateur y attache sa propre action
    // (ex. : lancer la recherche), comme un Click de bouton.
    private void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        // La loupe n'attend jamais SearchDelay : liste à jour
        // avant l'événement.
        ViderRefiltrageDiffere();
        RaiseEvent(new RoutedEventArgs(SearchIconClickedEvent, this));
        Focus();
    }

    /// <summary>OnKeyDown(KeyEventArgs).</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Search seulement pour un Entrée « nu » : avant, Entrée
        // levait Search même déjà traitée (Handled), avec
        // modificateurs (Ctrl+Entrée, Shift+Entrée) et en
        // AcceptsReturn=true, où Entrée doit insérer le saut de
        // ligne — la recherche partait à chaque ligne tapée.
        if (e.Key == Key.Enter && !e.Handled
            && Keyboard.Modifiers == ModifierKeys.None && !AcceptsReturn)
        {
            // SearchDelay : Search part tout de suite, liste à
            // jour avant l'événement, minuteur vidé (aucun
            // second refiltrage après).
            ViderRefiltrageDiffere();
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
        if (!double.IsNaN(Width)) return base.MeasureOverride(availableSize);
        // Mesure à la largeur fixe : avant, la base mesurait à la
        // largeur offerte (parfois infinie) puis seule la largeur
        // retournée était ramenée à MinWidth — la hauteur restait
        // celle du texte mesuré à l'autre largeur. En multiligne
        // TextWrapping=Wrap, le champ arrangé à MinWidth gardait la
        // hauteur d'une ligne mesurée large et le texte enroulé
        // était rogné/défilant. On mesure donc directement à la
        // largeur qui sera arrangée (bornée par la largeur offerte
        // quand le parent est plus étroit).
        double largeurFixe = LargeurDesireeFixe(Width, MinWidth, 0);
        double largeurMesure = Math.Min(availableSize.Width, largeurFixe);
        Size size = base.MeasureOverride(new Size(largeurMesure, availableSize.Height));
        size.Width = largeurFixe;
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
    // Résolution partagée avec le template des suggestions
    // (ComboBoxDisplayTextConverter) : même résolution gardée
    // que ComboBoxCustom (RA5.8, L2A-02) — le template ne passe
    // plus par le DisplayMemberPath de WPF, qui énumère les
    // items IDictionary sans protection.
    private string GetSuggestionText(object? item) =>
        ComboBoxCustom.ResoudreTexteAffiche(item, DisplayMemberPath);

    // Caches de résolution de chemin : la recherche PropertyInfo
    // par réflexion (segments du chemin, propriété par (type,
    // nom), indexeurs par type) est faite UNE fois par couple,
    // pas à chaque élément à chaque frappe (GetSuggestionText
    // roule sur toute la liste au filtrage). Les absences sont
    // cachées aussi (null) : un chemin introuvable ne relance
    // pas GetProperty à chaque élément. Caches statiques
    // partagés par toutes les SearchBoxCustom : un type ne
    // change pas de propriétés en cours de route.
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
    /// passe par les caches ci-dessus : "Nom.Length"
    /// se résout segment par segment (Nom, puis Length sur la
    /// chaîne), comme "Genre.Nom".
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

    // La matérialisation gardée et la comparaison de filtre
    // vivent dans SuggestionFilterHelper (Common.cs, v59 Lot 4C) :
    // matérialisation et textes cachés, filtrage incrémental,
    // plafond effectif — le même mécanisme qu'AutoCompleteBoxCustom
    // (RA5.8). GetSuggestionText ci-dessus reste le calcul du
    // texte affiché, appelé une fois par élément et par
    // invalidation.

    /// <summary>
    /// Refiltre les suggestions sur le texte courant et ouvre / ferme
    /// la Popup. Champ vide = toutes les suggestions (jusqu'à
    /// MaxSuggestions, plafond effectif 1000 si 0). La Popup ne
    /// s'ouvre que quand la barre a le focus (sinon, un ItemsSource
    /// posé en XAML l'ouvrirait au chargement de la fenêtre). Sans
    /// ItemsSource, rien ne s'ouvre : la barre se comporte
    /// exactement comme avant la v37.
    /// </summary>
    // Garde de réentrance du filtrage (audit v59, équipe A) :
    // un getter consommateur (résolution de texte), un
    // handler SelectionChanged/TextChanged ou un callback DP
    // qui repose Text/ItemsSource pendant le Clear/Add
    // relançait RefreshSuggestions en pleine passe — les deux
    // passes s'entremêlaient (suggestions mélangées, doublons,
    // surbrillance posée par la passe externe sur une liste
    // déjà remplacée). Le garde transforme la réentrance en
    // une passe supplémentaire sur l'état courant.
    private bool _refiltrageEnCours;
    private bool _refiltrageEnAttente;
    private bool _preserverSurlignageEnAttente;

    private void RefreshSuggestions() => RefreshSuggestions(preserverSurlignage: false);

    private void RefreshSuggestions(bool preserverSurlignage)
    {
        if (_refiltrageEnCours)
        {
            _refiltrageEnAttente = true;
            _preserverSurlignageEnAttente |= preserverSurlignage;
            return;
        }
        _refiltrageEnCours = true;
        try
        {
            bool preserver = preserverSurlignage;
            do
            {
                _refiltrageEnAttente = false;
                RefiltrerUneFois(preserver);
                preserver = _preserverSurlignageEnAttente;
                _preserverSurlignageEnAttente = false;
            }
            while (_refiltrageEnAttente);
        }
        finally
        {
            _refiltrageEnCours = false;
        }
    }

    private void RefiltrerUneFois(bool preserverSurlignage)
    {
        if (_suggestionListBox == null) return;
        // Pendant un choix (ChooseSuggestion) : on ne refiltre pas et
        // on ne rouvre pas — sinon le Focus() du choix relancerait
        // l'ouverture via OnGotFocus (c'était le bug du clic qui ne
        // fermait pas la liste, nouveau v38).
        if (_isChoosingSuggestion) return;

        // Surbrillance à restaurer : quand la source change en
        // arrière-plan (SourceChangee, callbacks DP) pendant que
        // l'utilisateur a fléché jusqu'à un item, le refiltrage ne
        // doit pas le renvoyer au premier item. Restauration par
        // référence, sinon par égalité gardée.
        object? surligneAvant = preserverSurlignage ? _suggestionListBox.SelectedItem : null;

        var nouvelles = new List<object>();
        if (ItemsSource != null)
        {
            foreach (object item in _filtre.Filtrer(Text, FilterMode, MaxSuggestions, GetSuggestionText))
            {
                nouvelles.Add(item);
            }
        }

        // Séquence identique : ne pas Clear/Add — le Clear
        // détruisait les conteneurs, le défilement et la
        // surbrillance pour rien à chaque SourceChangee sans effet
        // visible.
        bool identique = _suggestions.Count == nouvelles.Count;
        if (identique)
        {
            for (int i = 0; i < nouvelles.Count; i++)
            {
                if (!ReferenceEquals(_suggestions[i], nouvelles[i])) { identique = false; break; }
            }
        }
        if (!identique)
        {
            // Reconstruction en une notification (L4C-03, 2026-12-09) :
            // Clear + Add un par un levait une CollectionChanged par
            // item, et chaque notification repassait les balayages O(n)
            // des gardes de sélection de ListeSuggestions (EstImplique,
            // VerifierSelection : ContainerFromIndex sur tous les index)
            // — coût quadratique mesuré : 561 ms synchrones pour 5 000
            // suggestions contre 5 ms pour le témoin natif en un seul
            // Reset. Reconstruire remplit sans notifier puis lève un
            // seul Reset, comme le Clear le faisait déjà : même état
            // final, surbrillance reposée juste après, aucun état
            // intermédiaire vide observable.
            _suggestions.Reconstruire(nouvelles);
        }

        if (surligneAvant != null && _suggestions.Count > 0)
        {
            int index = -1;
            for (int i = 0; i < _suggestions.Count; i++)
            {
                if (ReferenceEquals(_suggestions[i], surligneAvant)) { index = i; break; }
            }
            if (index < 0)
            {
                for (int i = 0; i < _suggestions.Count; i++)
                {
                    if (BornesSecurite.EgalSur(_suggestions[i], surligneAvant)) { index = i; break; }
                }
            }
            _suggestionListBox.SelectedIndex = index >= 0 ? index : 0;
        }
        else
        {
            // Surbrillance : la première suggestion (Entrée la choisit
            // directement, sans flèche).
            _suggestionListBox.SelectedIndex = _suggestions.Count > 0 ? 0 : -1;
        }

        // Lecture seule / désactivé : la liste ne s'ouvre pas et le
        // choix ne doit pas modifier Text ; avant, IsReadOnly
        // ouvrait la liste et un choix réécrivait le texte d'un
        // champ en lecture seule.
        bool peutOuvrir = !IsReadOnly && IsEnabled;
        // v0.2.10 : jamais d'ouverture automatique champ
        // invisible ou suppression apres masquage armee
        // (restauration de focus, source changee, minuteur).
        // Une ouverture explicite IsDropDownOpen=true leve la
        // suppression dans le callback DP et n'est pas
        // refermee ici tant qu'elle est visible.
        if ((IsKeyboardFocusWithin || IsFocused) && peutOuvrir
            && IsVisible && !_ouvertureAutoSupprimeeApresMasquage)
        {
            SetCurrentValue(IsDropDownOpenProperty, _suggestions.Count > 0);
        }
        else if (_suggestions.Count == 0 || !peutOuvrir
            || _ouvertureAutoSupprimeeApresMasquage)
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
        // ScrollIntoView gardé : ItemsControl.EqualsEx (source WPF)
        // n'attrape que InvalidCastException — un Equals d'item
        // hostile qui lève autre chose traversait ScrollIntoView et
        // plantait la flèche. Le défilement est non fatal : la
        // surbrillance est déjà posée.
        try { _suggestionListBox.ScrollIntoView(_suggestionListBox.SelectedItem); }
        catch { /* item hostile : surbrillance posée, défilement sauté */ }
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
        // SearchDelay : le choix annule l'attente — aucun
        // refiltrage tardif ne rouvre la liste après le choix.
        _refiltrageDiffere.Annuler();
        // Lecture seule : un choix ne réécrit jamais un champ
        // IsReadOnly (la liste ne s'ouvre plus dans ce mode, mais un
        // choix déjà en vol — bascule pendant le clic — est aussi
        // refusé).
        if (IsReadOnly) return;
        _isChoosingSuggestion = true;
        try
        {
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
        }
        finally
        {
            // Drapeau toujours reposé : avant, toute exception entre la
            // pose et la remise (handler consommateur
            // TextChanged/GotFocus qui lève, converter de binding)
            // laissait le drapeau levé pour toujours —
            // RefreshSuggestions retournait à vie et le contrôle ne
            // proposait plus rien.
            _isChoosingSuggestion = false;
        }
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
        // Item du conteneur relâché, pas SelectedItem : la sélection
        // se pose au MouseDown ; glisser de A vers B et relâcher sur
        // B choisissait A (SelectedItem) alors que le relâchement
        // visait B.
        if (clicked != null
            && ItemsControl.ContainerFromElement(_suggestionListBox, clicked) is DependencyObject conteneur)
        {
            object? item = _suggestionListBox.ItemContainerGenerator.ItemFromContainer(conteneur);
            if (item != null && item != DependencyProperty.UnsetValue)
                ChooseSuggestion(item);
        }
    }

    // Entrée = choisir la sélection, Échap = fermer sans changer
    // (quand le focus est dans la liste, après un clic dedans).
    private void SuggestionListBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ViderRefiltrageDiffere();
            ChooseSuggestion(_suggestionListBox?.SelectedItem ?? FirstSuggestion());
            e.Handled = true;
        }
        // Tab : comme Entrée (focus dans la liste).
        else if (e.Key == Key.Tab)
        {
            ViderRefiltrageDiffere();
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
    // (Mécanisme partagé : PopupFollowHelper, Common.cs.)
    private void SuggestionPopup_Opened(object? sender, EventArgs e)
    {
        _suiviPopup.DemarrerSuivi();
        // Armement de réarmement à l'ouverture réelle : couvre la
        // liste ouverte avant chargement, dont le callback DP
        // n'avait pas encore de fenêtre hôte.
        ArmerSurveillanceFocus(Keyboard.FocusedElement as DependencyObject);
    }

    private void SuggestionPopup_Closed(object? sender, EventArgs e)
    {
        _suiviPopup.ArreterSuivi();
        // Round 5 (VAL-25, RA5.8) : si le focus clavier etait dans la
        // popup fermee, il devient orphelin (FocusedElement null) et
        // RefreshSuggestions n'ouvre plus. On rend le focus au champ
        // dans ce seul cas (parite ComboBox de base) ; aucun vol si
        // le focus est parti vers un vrai element.
        if (!_isChoosingSuggestion && Keyboard.FocusedElement == null && IsEnabled && IsLoaded && IsVisible)
            Focus();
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
    /// invisible (fond transparent, pas de bordure — posés dans le
    /// template XAML) : le cadre visible de la liste reste le
    /// Border du Popup. Ce sous-template reste en code (v59,
    /// Lot 4C) à cause de ses liaisons Source = this.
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
        // MinWidth/MinHeight à 0 : le style de ScrollViewerCustom
        // pose MinWidth=200 / MinHeight=120 (taille de dépôt
        // designer) — hérités ici, ils forçaient la liste à ~120 px
        // de haut même pour une seule suggestion et à 200 px de
        // large même pour un champ plus étroit.
        scroll.SetValue(FrameworkElement.MinWidthProperty, 0.0);
        scroll.SetValue(FrameworkElement.MinHeightProperty, 0.0);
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
        // WheelScrollEnabled : transmise au ScrollViewerCustom de la
        // liste, comme les 12 propriétés ScrollBar*.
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

    private Style BuildSuggestionItemStyle()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        Style style = new(typeof(Controls.ListBoxItem));
        // P13 : le fond des items suit DropdownBackground (la
        // couleur du cadre), sinon SuggestionBackground — comme le
        // cadre lui-même (voir le template XAML). Avant, les items
        // restaient sur SuggestionBackground (blanc) même quand on
        // posait DropdownBackground : le cadre changeait de couleur,
        // pas la liste.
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
        // Parité ListBoxCustom : marqueur d'accès reconnu dans les
        // suggestions (affichage sans souligné, Alt+touche
        // sélectionne).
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

        // Survolé : fond + texte pilotés par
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

}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="SearchBoxCustom"/> :
/// même contrat que le peer de base (motifs Text et Value), nom et
/// texte d'aide gardés — un peer ne doit jamais lever sur
/// un objet consommateur hostile (TPL-05) : le GetNameCore
/// de base passe par GetPlainText (Content.ToString() sans
/// garde d'un ContentControl) et LabeledBy (GetName du peer
/// étiquette), le GetHelpTextCore de base par le ToolTip
/// FrameworkElement et son GetPlainText. Repli gardé : les
/// valeurs posées par AutomationProperties, lues
/// directement.
/// </summary>
public class SearchBoxCustomAutomationPeer : TextBoxAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public SearchBoxCustomAutomationPeer(SearchBoxCustom owner) : base(owner) { }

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
        try { texte = (Owner as SearchBoxCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    // Motif ExpandCollapse : le peer
    // héritait seulement Value/Text du TextBox — un client
    // UIA ne voyait ni l'état ouvert/fermé de la liste, ni ne
    // pouvait l'ouvrir/fermer. Expand/Collapse passent par
    // SetCurrentValue (RA2.5 : le binding TwoWay éventuel sur
    // IsDropDownOpen est mis à jour, pas détruit).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.ExpandCollapse) return this;
        // Motif Value gardé : le SetValue de base pose par le setter
        // CLR Text et détruit un Binding sur Text — voir
        // FournisseurValeurTexteGarde.
        if (patternInterface == PatternInterface.Value)
            return FournisseurValeur();
        // Motif Scroll gardé : voir FournisseurScrollGarde (NaN de
        // SetScrollPercent).
        if (patternInterface == PatternInterface.Scroll)
        {
            return base.GetPattern(patternInterface) is IScrollProvider interne
                ? new FournisseurScrollGarde(interne)
                : null;
        }
        return base.GetPattern(patternInterface);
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
        List<AutomationPeer> enfants;
        try { enfants = base.GetChildrenCore(); }
        catch { enfants = UiaHelper.CollecterPeersVisuels(Owner); }
        // Liste de suggestions ouverte : la liste vit dans un Popup,
        // hors de l'arbre visuel du champ — la marche de base ne
        // l'atteignait jamais, donc ni ses items ni son motif
        // Selection n'existaient pour un lecteur d'écran (précédent
        // ComboBoxCustom : la liste ouverte est enfant du peer).
        if (Owner is SearchBoxCustom champ && champ.IsDropDownOpen)
            UiaHelper.AjouterEnfantGarde(enfants, champ.PartieListeSuggestionsUIA);
        return UiaHelper.SansPastillesBadge(enfants);
    }

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState =>
        Owner is SearchBoxCustom champ && champ.IsDropDownOpen
            ? ExpandCollapseState.Expanded
            : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public void Expand()
    {
        // Désactivé = ElementNotEnabledException : Expand posait
        // IsDropDownOpen sans garde et ouvrait la liste d'un champ
        // désactivé — contrat des autres peers ExpandCollapse de la
        // librairie (ComboBox, ColorPicker, DatePicker, TimePicker).
        if (Owner is SearchBoxCustom champ)
        {
            if (!champ.IsEnabled) throw new ElementNotEnabledException();
            // SEC lot C+D (UIA-05) : lecture seule = Expand
            // refusé. L'ouverture interne était gardée
            // (!IsReadOnly) mais le peer posait IsDropDownOpen
            // directement et exposait les suggestions d'un
            // champ verrouillé.
            if (champ.IsReadOnly)
                throw new InvalidOperationException(
                    "Expand refusé : champ en lecture seule.");
            champ.SetCurrentValue(SearchBoxCustom.IsDropDownOpenProperty, true);
        }
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (Owner is SearchBoxCustom champ)
        {
            if (!champ.IsEnabled) throw new ElementNotEnabledException();
            champ.SetCurrentValue(SearchBoxCustom.IsDropDownOpenProperty, false);
        }
    }


    // IValueProvider ré-implémenté : l'implémentation explicite
    // de TextBoxAutomationPeer pose par le setter CLR Text — un
    // cast direct du peer en IValueProvider (chemin des harnais
    // de test) détruisait donc encore un Binding, même avec
    // GetPattern gardé. Délégation au fournisseur gardé
    // (SetCurrentValue).
    string IValueProvider.Value => FournisseurValeur().Value;

    bool IValueProvider.IsReadOnly => FournisseurValeur().IsReadOnly;

    void IValueProvider.SetValue(string value) => FournisseurValeur().SetValue(value);

    private FournisseurValeurTexteGarde FournisseurValeur()
        => new((Controls.TextBox)Owner);

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        string aide;
        try { aide = base.GetHelpTextCore(); }
        catch { aide = AutomationProperties.GetHelpText(Owner) ?? string.Empty; }
        // Message de validation (ValidationState) : sans aide
        // posée par l'app, le message effectif est l'aide utile
        // pour un lecteur d'écran (canal HelpText, ItemStatus
        // reste au badge). Lecture gardée : un peer ne lève
        // jamais (TPL-05).
        if (string.IsNullOrEmpty(aide) && Owner is SearchBoxCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }
}
