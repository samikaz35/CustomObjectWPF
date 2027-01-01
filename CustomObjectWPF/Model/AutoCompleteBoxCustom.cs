// CustomObjectWPF — AutoCompleteBoxCustom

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
    /// <summary>SuggestionSelectedEventArgs(RoutedEvent, object?).</summary>
    public SuggestionSelectedEventArgs(RoutedEvent routedEvent, object? suggestion)
        : base(routedEvent)
    {
        Suggestion = suggestion;
    }

    /// <summary>L'élément choisi dans la liste des suggestions (tel quel, pas son texte).</summary>
    public object? Suggestion { get; }
    // Invocation typée (VAL-13) : sans cette surcharge, WPF
    // appelle le handler par DynamicInvoke et emballe son
    // exception dans TargetInvocationException ; l'appel
    // direct la laisse remonter telle quelle (parité WPF :
    // ses EventArgs typés font pareil). Repli sur la base
    // pour un handler d'un autre type de délégué (ex. :
    // RoutedEventHandler posé par AddHandler).
    /// <summary>InvokeEventHandler : appel direct du handler typé, exception du handler remontée telle quelle (VAL-13).</summary>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is SuggestionSelectedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>SuggestionSelectedEventHandler.</summary>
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
/// BINDINGS : Text est héritée de TextBox, donc liée en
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
///
/// Template en XAML (Model/AutoCompleteBoxCustom.xaml, fusionné
/// par Themes/Generic.xaml, v59 Lot 4C) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous) ; PART_ContentHost est la partie obligatoire de
/// TextBoxBase. Le template de la liste de suggestions et le
/// style de ses lignes restent construits en code
/// (BuildDropDownListTemplate / BuildSuggestionItemStyle) : leurs
/// liaisons portent Source = this (couleurs de suggestions,
/// CornerRadius, 12 propriétés ScrollBar*), et la liste vit dans
/// un Popup dont la frontière bloque FindAncestor — un
/// TemplatedParent dans ces sous-templates désignerait la ListBox
/// ou la ligne, pas ce contrôle-ci. Le template XAML pose donc la
/// ListBox (avec virtualisation explicite) et le code lui pose
/// son template et son style de lignes dans OnApplyTemplate.
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_ContentHost", Type = typeof(ScrollViewer))]
[TemplatePart(Name = "PART_Popup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_SuggestionListBox", Type = typeof(ListeSuggestions))]
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class AutoCompleteBoxCustom : Controls.TextBox
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new AutoCompleteBoxCustomAutomationPeer(this);
    // Le template vit en XAML (Model/AutoCompleteBoxCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur AutoCompleteBoxCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static AutoCompleteBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(AutoCompleteBoxCustom),
            new FrameworkPropertyMetadata(typeof(AutoCompleteBoxCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(AutoCompleteBoxCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(AutoCompleteBoxCustom));
    }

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
            new PropertyMetadata(null, OnItemsSourceChanged, FreezableHelper.CoercerContenuPour(() => ItemsSourceProperty)));

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box)
        {
            // Nouvelle source : le helper partagé la matérialise une
            // fois et s'abonne à son CollectionChanged si elle est
            // observable.
            box._filtre.DefinirSource(e.NewValue as System.Collections.IEnumerable);
            // Changement de source : refiltrage immédiat
            // (SearchDelay ne retarde que les frappes) ;
            // l'attente en cours est annulée.
            box._refiltrageDiffere.Annuler();
            box.RefreshSuggestions(preserverSurlignage: true);
        }
    }

    /// <summary>
    /// Chemin de la propriété à afficher pour chaque élément
    /// (ex. "Nom", ou pointé "Genre.Nom", ou avec indexeur
    /// "Extra[note]"). null (défaut) = ToString() de l'élément.
    /// Null-safe comme le ComboBoxCustom : un maillon null,
    /// introuvable ou dont le getter lève donne un texte vide,
    /// sans planter le filtrage.
    /// </summary>
    public static readonly DependencyProperty DisplayMemberPathProperty =
        DependencyProperty.Register(
            nameof(DisplayMemberPath),
            typeof(string),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnDisplayMemberPathChanged));

    private static void OnDisplayMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box)
        {
            // Autre chemin : les textes affichés cachés ne valent plus
            // rien.
            box._filtre.InvaliderTextes();
            if (box._listBox is ListeSuggestions listeSuggestions)
                listeSuggestions.CheminAffichage = box.DisplayMemberPath;
            box._refiltrageDiffere.Annuler();
            box.RefreshSuggestions(preserverSurlignage: true);
        }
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
        if (d is AutoCompleteBoxCustom box)
        {
            // FilterMode/MaxSuggestions : refiltrage immédiat
            // (SearchDelay ne retarde que les frappes).
            box._refiltrageDiffere.Annuler();
            box.RefreshSuggestions(preserverSurlignage: true);
        }
    }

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
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(0, OnFilterChanged));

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
    /// suite, Entrée refiltre immédiatement avant de choisir,
    /// le choix d'une suggestion annule l'attente, et
    /// GotFocus / changements de source, DisplayMemberPath,
    /// FilterMode ou MaxSuggestions refiltrent sans délai.
    /// Même contrat sur SearchBoxCustom (RA5.8).
    /// </summary>
    public static readonly DependencyProperty SearchDelayProperty =
        DependencyProperty.Register(
            nameof(SearchDelay),
            typeof(int),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(0, OnSearchDelayChanged, CoerceSearchDelay));

    private static object CoerceSearchDelay(DependencyObject d, object baseValue)
        => baseValue is int delai ? Compat.Borner(delai, 0, 10000) : 0;

    private static void OnSearchDelayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not AutoCompleteBoxCustom box) return;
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
    /// La Popup s'ouvre toute seule quand il y a des suggestions
    /// pendant qu'on tape ; la mettre à vrai sans suggestion ne
    /// montre qu'une liste vide. Pas TwoWay par défaut (comme le
    /// ComboBox de WPF) : Mode=TwoWay explicite pour observer les
    /// bascules — le contrôle la pose avec SetCurrentValue, donc ce
    /// Binding survit.
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(false, OnIsDropDownOpenChanged));

    // Ouverture / fermeture de la liste : même patron que
    // ComboBoxCustom — le callback du DP est le seul endroit qui
    // lève DropDownOpened / DropDownClosed, donc tous les
    // chemins (frappe, code, Binding, clic extérieur qui referme
    // la Popup via le binding TwoWay, retrait du parent) sont
    // couverts, sans doublon.
    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Animations v0.2.0 : signature d'état (muette éteinte).
        Animations.SurOuvertureInterne(d as FrameworkElement, e.NewValue is true);
        if (d is AutoCompleteBoxCustom box && !SilentUpdate.IsSilent)
        {
            box.RaiseEvent(new RoutedEventArgs(
                (bool)e.NewValue ? DropDownOpenedEvent : DropDownClosedEvent, box));
        }
        // Notification UIA du motif ExpandCollapse : sans elle, un
        // lecteur d'écran ne voit pas la liste s'ouvrir/se fermer.
        if (d is AutoCompleteBoxCustom champ)
            champ.NotifierEtatExpandCollapse((bool)e.OldValue, (bool)e.NewValue);
        // Surveillance de réarmement armée dès l'ouverture, désarmée
        // à la fermeture : une liste ouverte par code sans focus du
        // champ ne reçoit aucun OnLostKeyboardFocus — armer
        // seulement à l'exemption laissait le filet réarmement sans
        // signal (SearchBox de la phase simultanée, même trou ici).
        if (d is AutoCompleteBoxCustom champSurveillance)
        {
            // Piège journal-seulement : état de la liste à chaque
            // bascule, relu par réflexion si le filet réarmement
            // retombe.
            DiagEtat =
                $"AutoComplete : IsDropDownOpen={(bool)e.NewValue}"
                + $", focus={Keyboard.FocusedElement?.GetType().Name ?? "null"}"
                + $", surveillance={(champSurveillance._surveillanceFocus != null ? "armee" : "desarmee")}"
                + $", capture={Mouse.Captured?.GetType().Name ?? "null"}";
            System.Diagnostics.Trace.WriteLine("[POPUP83] " + DiagEtat);
            if ((bool)e.NewValue)
            {
                // Ouverture explicite ou automatique legitime :
                // suppression apres masquage tombee (v0.2.10).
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

    // Gardes géométriques (audit v59, équipe A — mêmes gardes
    // que ScrollViewerCustom/TextBoxCustom, RA5.8) : les
    // valeurs géométriques de la liste (rayons, épaisseurs,
    // largeur/opacité de scrollbar, hauteur max) sont posées
    // par binding sur des Border/ListBox dont la validation
    // WPF refuse NaN/négatif/infini — sans coercition, un
    // binding hostile ou calculé (NaN) échouait en silence
    // dans les bindings du cadre de la liste (rendu figé,
    // hauteur de liste non bornée).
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
    /// Hauteur max de la liste de suggestions (au-delà, elle défile).
    /// Défaut : 200. (Comme MaxDropDownHeight du ComboBoxCustom.)
    /// </summary>
    public static readonly DependencyProperty MaxDropDownHeightProperty =
        DependencyProperty.Register(
            nameof(MaxDropDownHeight),
            typeof(double),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(200.0, null, CoerceMaxDropDownHeight));

    /// <summary>
    /// Coins arrondis du champ (et de la liste). 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCornerRadius));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide
    /// (ex. "Tape une ville...").
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata("Tape pour chercher...", null, CoerceWatermark));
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
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

    /// <summary>
    /// Fond d'une suggestion dans la liste. Défaut : blanc.
    /// </summary>
    public static readonly DependencyProperty SuggestionBackgroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Brushes.White, null, FreezableHelper.CoercerPour(() => SuggestionBackgroundProperty)));

    /// <summary>
    /// Couleur du texte d'une suggestion dans la liste. Défaut : noir.
    /// </summary>
    public static readonly DependencyProperty SuggestionForegroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
    /// Fond du cadre du dropdown (la boite autour de la liste).
    /// null (defaut) = SuggestionBackground (blanc par defaut) :
    /// le cadre et les items partagent le meme fond, comme en v37.
    /// </summary>
    public static readonly DependencyProperty DropdownBackgroundProperty =
        DependencyProperty.Register(
            nameof(DropdownBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => DropdownBorderBrushProperty)));

    /// <summary>
    /// Epaisseur de la bordure du cadre du dropdown. Defaut : 1
    /// (comme en v37, ou elle etait fixee a 1 dans le template).
    /// </summary>
    public static readonly DependencyProperty DropdownBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(DropdownBorderThickness),
            typeof(Thickness),
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Brushes.Black, null, FreezableHelper.CoercerPour(() => SuggestionHoverForegroundProperty)));

    // ---- Scrollbar du dropdown : les 12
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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush, null, FreezableHelper.CoercerPour(() => ScrollBarThumbBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush, null, FreezableHelper.CoercerPour(() => ScrollBarTrackBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush, null, FreezableHelper.CoercerPour(() => ScrollBarHoverBrushProperty)));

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
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth, null, CoerceScrollBarWidth));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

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
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity, null, CoerceScrollBarOpacity));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowHoverBackgroundProperty)));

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
    /// (rapport v0.1.84 : bloquée liste fermée, basculer la
    /// propriété ne changeait rien) ; faux garde le natif.
    /// </summary>
    public static readonly DependencyProperty WheelScrollEnabledProperty =
        DependencyProperty.Register(
            nameof(WheelScrollEnabled),
            typeof(bool),
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            typeof(AutoCompleteBoxCustom),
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
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille. null (defaut) = blanc
    /// (applique par BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceEpaisseurBordure));

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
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

    // Badge : les 4 DPs appellent RefreshBadge().
    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box)
        {
            box.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(box, e.OldValue as string, e.NewValue as string);
        }
    }
    #endregion

    #region Propriétés

    /// <summary>La liste des éléments à proposer.</summary>
    [Category("Données")]
    [Description("La liste des éléments à proposer.")]
    public System.Collections.IEnumerable ItemsSource
    {
        get => (System.Collections.IEnumerable)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>Chemin de la propriété à afficher pour chaque élément (ex. « Nom »).</summary>
    [Category("Données")]
    [Description("Chemin de la propriété à afficher pour chaque élément (ex. « Nom »).")]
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

    /// <summary>La liste de suggestions est-elle ouverte ? (lecture/écriture en code/XAML, comme IsDropDownOpen du ComboBoxCustom.) La Popup s'ouvre toute seule quand il y a des suggestions pendant qu'on tape ; la mettre à vrai sans suggestion ne montre qu'une liste vide.</summary>
    [Category("Données")]
    [Description("La liste de suggestions est-elle ouverte ? (lecture/écriture en code/XAML, comme IsDropDownOpen du ComboBoxCustom.) La Popup s'ouvre toute seule quand il y a des suggestions pendant qu'on tape ; la mettre à vrai sans suggestion ne montre qu'une liste vide.")]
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

    /// <summary>Fond du cadre du dropdown (la boite autour de la liste).</summary>
    [Category("Apparence")]
    [Description("Fond du cadre du dropdown (la boite autour de la liste).")]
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

    // ---- Scrollbar du dropdown :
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

    /// <summary>Coins arrondis de la PISTE de la scrollbar de la liste de suggestions (la barre extérieure, pas la pastille).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la PISTE de la scrollbar de la liste de suggestions (la barre extérieure, pas la pastille).")]
    public CornerRadius ScrollBarTrackCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarTrackCornerRadiusProperty);
        set => SetValue(ScrollBarTrackCornerRadiusProperty, value);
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

    #endregion

    #region Champs

    private Popup? _popup;
    private PopupFocusHelper.SurveillanceExemption? _surveillanceFocus;
    private Controls.ListBox? _listBox;

    // Accessibilité (UIA, balayage anomalies latentes
    // 2026-12-05) : la liste de suggestions, exposée
    // comme enfant UIA du champ quand elle est ouverte
    // (elle vit dans un Popup, hors de l'arbre visuel).
    internal UIElement? PartieListeSuggestionsUIA => _listBox;
    private Border? _glowBorder;

    // Pastille badge : créée une seule fois dans
    // OnApplyTemplate, ajoutée à la grille racine.
    private Controls.Border? _badge;

    // Suggestions filtrées (la ListBox est liée à cette collection
    // en code, dans OnApplyTemplate — pas en XAML, parce qu'elle
    // est interne au contrôle).
    private readonly ListeSure _suggestions = new(silencieuse: false);

    // Vrai pendant qu'on pose le Text du choix (ChooseSuggestion) :
    // évite que OnTextChanged relance le filtre et rouvre la Popup.
    private bool _isChoosing;

    // Suppression d'ouverture automatique apres masquage
    // (v0.2.10, meme mecanisme que SearchBoxCustom, rapport
    // Samuel v0.2.9) : page cachee liste ouverte/focus dans
    // le champ, puis reaffichee, la restauration de focus
    // (logique compris) rouvrait la liste en fantome, Popup
    // StaysOpen=False capture comprise. Le drapeau tombe sur
    // geste reel seulement : clic gauche, frappe
    // (PreviewTextInput, Retour arriere/Suppr), fleche Bas
    // liste fermee, IsDropDownOpen=true explicite.
    private bool _ouvertureAutoSupprimeeApresMasquage;

    // Masquage (PopupFollowHelper, distinct du
    // dechargement) : armer si liste ouverte ou focus dans
    // le champ, fermer dans tous les cas.
    private void AuMasquage()
    {
        if (IsDropDownOpen || IsKeyboardFocusWithin || IsFocused)
            _ouvertureAutoSupprimeeApresMasquage = true;
        if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false);
    }

    // Filtrage des suggestions : helper partagé avec
    // SearchBoxCustom (Common.cs) — matérialisation et textes
    // cachés, filtrage incrémental, plafond effectif.
    private readonly SuggestionFilterHelper _filtre = new();

    // Refiltre différé (SearchDelay, v61) : créé sans
    // minuteur ; le DispatcherTimer paresseux ne naît qu'au
    // premier report demandé (RefiltrageDiffere, partagé
    // avec SearchBoxCustom, RA5.8). Assigné dans le
    // constructeur (un initialiseur de champ ne peut pas
    // référencer RefreshSuggestions, CS0236).
    private readonly RefiltrageDiffere _refiltrageDiffere;

    // Vide l'attente du refiltrage différé en refiltrant tout
    // de suite (Entrée/Tab avant de choisir, SearchDelay
    // ramené à 0) : le choix porte sur la liste à jour, et le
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

    #region Constructeur

    /// <summary>AutoCompleteBoxCustom().</summary>
    public AutoCompleteBoxCustom()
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
        _suiviPopup = new PopupFollowHelper(this, () => _popup,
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

    #region Néon (lueur sur la bordure, texte net)

    // La lueur est appliquée sur la bordure du champ (PART_GlowBorder),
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

    #region Validation (nouveau v61)

    private static void OnValidationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom control) control.RefreshValidation();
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

    #region Suggestions : filtrage et choix

    /// <summary>
    /// Texte à afficher pour un élément : la propriété DisplayMemberPath
    /// si elle est définie, sinon ToString().
    /// Même résolution que le ComboBoxCustom (v57, C8/C18, RA5.8) :
    /// chemins pointés ("Genre.Nom") et indexeurs résolus, et un
    /// getter (ou un ToString) qui lève donne "" au lieu de planter
    /// le filtrage à chaque frappe.
    /// </summary>
    // Résolution partagée avec le template des suggestions
    // (ComboBoxDisplayTextConverter) : même résolution gardée
    // que ComboBoxCustom (RA5.8, L2A-02) — le template ne passe
    // plus par le DisplayMemberPath de WPF, qui énumère les
    // items IDictionary sans protection.
    private string GetDisplayText(object? item) =>
        ComboBoxCustom.ResoudreTexteAffiche(item, DisplayMemberPath);

    // Caches de résolution de chemin : la recherche PropertyInfo
    // par réflexion (segments du chemin, propriété par (type,
    // nom), indexeurs par type) est faite UNE fois par couple,
    // pas à chaque élément à chaque frappe (GetDisplayText roule
    // sur toute la liste au filtrage). Les absences sont cachées
    // aussi (null) : un chemin introuvable ne relance pas
    // GetProperty à chaque élément. Caches statiques partagés
    // par tous les AutoCompleteBoxCustom : un type ne change pas
    // de propriétés en cours de route.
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
    /// "Nom.Length" se résout segment par segment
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
    // plafond effectif — le même mécanisme que SearchBoxCustom
    // (RA5.8). GetDisplayText ci-dessus reste le calcul du texte
    // affiché, appelé une fois par élément et par invalidation.

    /// <summary>
    /// Refiltre les suggestions sur le texte courant et ouvre / ferme
    /// la Popup. Champ vide = toutes les suggestions (jusqu'à
    /// MaxSuggestions, plafond effectif 1000 si 0) : on voit les
    /// choix dès le focus, comme la liste éditable du
    /// ComboBoxCustom. La Popup ne s'ouvre que quand le champ a le
    /// focus (sinon, un ItemsSource posé en XAML l'ouvrirait au
    /// chargement de la fenêtre).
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
        if (_listBox == null) return;
        // Pendant un choix (ChooseSuggestion) : on ne refiltre pas et
        // on ne rouvre pas — sinon le Focus() du choix relancerait
        // l'ouverture via OnGotFocus (c'était le bug du clic qui ne
        // fermait pas la liste, nouveau v38).
        if (_isChoosing) return;

        // Surbrillance à restaurer : quand la source change en
        // arrière-plan (SourceChangee, callbacks DP) pendant que
        // l'utilisateur a fléché jusqu'à un item, le refiltrage ne
        // doit pas le renvoyer au premier item. Restauration par
        // référence, sinon par égalité gardée.
        object? surligneAvant = preserverSurlignage ? _listBox.SelectedItem : null;

        var nouvelles = new List<object>();
        if (ItemsSource != null)
        {
            foreach (object item in _filtre.Filtrer(Text, FilterMode, MaxSuggestions, GetDisplayText))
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
            _listBox.SelectedIndex = index >= 0 ? index : 0;
        }
        else
        {
            // Surbrillance : la première suggestion (Entrée la choisit
            // directement, sans flèche).
            _listBox.SelectedIndex = _suggestions.Count > 0 ? 0 : -1;
        }

        // Lecture seule / désactivé : la liste ne s'ouvre pas et le
        // choix ne doit pas modifier Text ; avant, IsReadOnly
        // ouvrait la liste et un choix réécrivait le texte d'un
        // champ en lecture seule.
        bool peutOuvrir = !IsReadOnly && IsEnabled;
        // Focus logique (MAX-03 ronde 0, run 87032df) :
        // fenêtre inactive, Focus() pose le focus logique
        // (FocusManager) sans IsKeyboardFocusWithin — le
        // Text posé juste après ne rouvrait pas la liste
        // et rien ne la rouvrait ensuite. Le focus logique
        // dans notre sous-arbre vaut intention d'édition
        // (parité ouverture programmatique ComboBox).
        bool focusLogique = false;
        if (!IsKeyboardFocusWithin && !IsFocused
            && Window.GetWindow(this) is Window fenetre
            && FocusManager.GetFocusedElement(fenetre) is DependencyObject focalise)
        {
            focusLogique = ReferenceEquals(focalise, this)
                || (focalise is Visual visuel && IsAncestorOf(visuel));
        }
        // v0.2.10 : jamais d'ouverture automatique champ
        // invisible ou suppression apres masquage armee
        // (focus logique restaure inclus).
        if ((IsKeyboardFocusWithin || IsFocused || focusLogique) && peutOuvrir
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

    private void MoveHighlight(int delta)
    {
        if (_listBox == null || _suggestions.Count == 0) return;
        int suivant = _listBox.SelectedIndex + delta;
        if (suivant < 0) suivant = 0;
        if (suivant > _suggestions.Count - 1) suivant = _suggestions.Count - 1;
        _listBox.SelectedIndex = suivant;
        // ScrollIntoView gardé : ItemsControl.EqualsEx (source WPF)
        // n'attrape que InvalidCastException — un Equals d'item
        // hostile qui lève autre chose traversait ScrollIntoView et
        // plantait la flèche. Le défilement est non fatal : la
        // surbrillance est déjà posée.
        try { _listBox.ScrollIntoView(_listBox.SelectedItem); }
        catch { /* item hostile : surbrillance posée, défilement sauté */ }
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
        // SearchDelay : le choix annule l'attente — aucun
        // refiltrage tardif ne rouvre la liste après le choix.
        _refiltrageDiffere.Annuler();
        // Lecture seule : un choix ne réécrit jamais un champ
        // IsReadOnly (la liste ne s'ouvre plus dans ce mode, mais un
        // choix déjà en vol — bascule pendant le clic — est aussi
        // refusé).
        if (IsReadOnly) return;
        _isChoosing = true;
        try
        {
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
        }
        finally
        {
            // Drapeau toujours reposé : avant, toute exception entre la
            // pose et la remise (handler consommateur
            // TextChanged/GotFocus qui lève, converter de binding)
            // laissait le drapeau levé pour toujours —
            // RefreshSuggestions retournait à vie et le contrôle ne
            // proposait plus rien.
            _isChoosing = false;
        }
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

    /// <summary>DropDownOpened.</summary>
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

    /// <summary>DropDownClosed.</summary>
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

    /// <summary>SuggestionSelected.</summary>
    public event SuggestionSelectedEventHandler SuggestionSelected
    {
        add => AddHandler(SuggestionSelectedEvent, value);
        remove => RemoveHandler(SuggestionSelectedEvent, value);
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
            typeof(AutoCompleteBoxCustom));

    /// <summary>PasteRefused.</summary>
    public event PasteRefusedEventHandler PasteRefused
    {
        add => AddHandler(PasteRefusedEvent, value);
        remove => RemoveHandler(PasteRefusedEvent, value);
    }

    // Molette liste fermée : relayée à la page (rapport
    // Samuel 2026-12-16, toujours bloquée au rapport v0.1.84 —
    // le tunnel de la page avalait l'événement sur l'hôte de
    // texte interne avant ce relais, voir
    // WheelScrollHelper.HoteTexteSansExtentSens). Le
    // ScrollViewer interne du champ consommait MouseWheel même
    // liste fermée ; liste ouverte, la molette reste aux
    // suggestions ; WheelScrollEnabled faux garde le natif.
    /// <summary>OnPreviewMouseWheel(MouseWheelEventArgs).</summary>
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        // Filet anti-piege (v0.2.10) : liste ouverte, molette
        // capturee par le Popup avec curseur hors Popup +
        // champ = fermer + relayer a la page, jamais scroll
        // mort. Voir PopupFollowHelper.TraiterMoletteHorsPopup.
        if (IsDropDownOpen
            && PopupFollowHelper.TraiterMoletteHorsPopup(this, _popup, e,
                () => SetCurrentValue(IsDropDownOpenProperty, false)))
            return;
        if (!IsDropDownOpen && WheelScrollEnabled
            && WheelScrollHelper.RelayerMoletteAncetre(this, e)) return;
        base.OnPreviewMouseWheel(e);
    }

    // Geste reel (v0.2.10) : clic gauche leve la
    // suppression apres masquage ; deja focalise, rouvrir
    // tout de suite, sinon le GotFocus du clic ouvre.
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

    // Geste reel (v0.2.10) : frappe leve la suppression
    // avant TextChanged/SearchDelay ; Text en code non.
    /// <inheritdoc/>
    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        _ouvertureAutoSupprimeeApresMasquage = false;
        base.OnPreviewTextInput(e);
    }

    /// <summary>OnApplyTemplate().</summary>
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

        _popup = GetTemplateChild("PART_Popup") as Popup;
        _listBox = GetTemplateChild("PART_SuggestionListBox") as Controls.ListBox;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        RefreshValidation();

        if (_popup != null)
        {
            _popup.PlacementTarget = this;
            _popup.Opened += Popup_Opened;
            _popup.Closed += Popup_Closed;
        }
        if (_listBox != null)
        {
            _listBox.ItemsSource = _suggestions;
            // Contrat forcé : un template consommateur qui omet
            // SelectionMode="Single" ou la virtualisation cassait le
            // choix (sélection multiple, défilement O(n) sans recyclage
            // sur une source géante). Le code ne gère qu'une sélection
            // simple virtualisée : on la pose ici.
            _listBox.SelectionMode = Controls.SelectionMode.Single;
            VirtualizingStackPanel.SetIsVirtualizing(_listBox, true);
            VirtualizingStackPanel.SetVirtualizationMode(_listBox, VirtualizationMode.Recycling);
            // Nom UIA gardé des items : la liste interne est une
            // ListeSuggestions dont le peer replie sur le texte affiché
            // résolu.
            if (_listBox is ListeSuggestions listeSuggestions)
                listeSuggestions.CheminAffichage = DisplayMemberPath;
            _listBox.PreviewMouseLeftButtonUp += ListBox_PreviewMouseLeftButtonUp;
            _listBox.KeyDown += ListBox_KeyDown;
            // Template de la liste et style des lignes, construits en
            // code : leurs liaisons portent Source = this (couleurs,
            // CornerRadius, scrollbar) et la liste est dans un Popup, un
            // FindAncestor ne traverserait pas sa frontière (voir la doc
            // de la classe). La virtualisation, elle, est posée en XAML.
            _listBox.Template = BuildDropDownListTemplate();
            _listBox.ItemContainerStyle = BuildSuggestionItemStyle();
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

        // Template sans liste : un IsDropDownOpen resté vrai (posé
        // en XAML, ou template réappliqué sans
        // PART_SuggestionListBox) ouvrirait un Popup vide que
        // RefreshSuggestions ne ferme plus (retour anticipé sur
        // liste null).
        if (_listBox == null) SetCurrentValue(IsDropDownOpenProperty, false);
        _refiltrageDiffere.Annuler();
        RefreshSuggestions();
        RefreshNeon();
        RefreshBadge();
    }

    // Focus : entrer dans le champ ouvre la liste —
    // champ vide = toutes les suggestions (le filtre vide accepte
    // tout, RefreshSuggestions n'ouvre que si le champ a le
    // focus). Après un choix, le garde _isChoosing de
    // RefreshSuggestions empêche la réouverture par le Focus() du choix.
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
        if (_listBox != null && _listBox.IsKeyboardFocusWithin) return;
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
    //
    // Exception Popup frère :
    // le ComboBox natif n'a AUCUN OnLostKeyboardFocus
    // (ComboBox.cs, sources WPF : fermeture par capture
    // souris — OnLostMouseCapture —, Échap/Entrée et clic
    // extérieur capturé) et il focalise sa Popup en différé
    // à l'ouverture (BeginInvoke Send → NavigateToItem),
    // comme nos ComboBox/Date/Time/Color
    // (FocaliserPopupDiffere). Fermer ici quand le focus
    // part dans le Popup ouvert d'un contrôle frère de la
    // même fenêtre rendait l'ouverture programmatique
    // simultanée impossible : les focalisations différées
    // des frères volaient le focus pendant la pompe et la
    // liste se refermait aussitôt (HORM-09 phase
    // simultanée, les 200 rondes séquentielles passaient).
    // Le départ clavier vers le contenu principal
    // (Shift+Tab, Focus() sur un champ ordinaire) ferme
    // toujours, comme le veut l'équipe A ; seul le focus
    // accueilli par un autre Popup ouvert est exempté, en
    // parité native.
    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsDropDownOpen) return;
        if (e.NewFocus is DependencyObject nouveau)
        {
            if (nouveau == this || IsAncestorOf(nouveau)) return;
            if (_popup?.Child is DependencyObject contenu
                && (contenu == nouveau || (contenu is Visual visuel && visuel.IsAncestorOf(nouveau))))
                return;
            if (PopupFocusHelper.FocusDansPopupFrere(nouveau, this))
            {
                // Réarmement : sans surveillance, la fermeture ultérieure du
                // Popup frère rendait le focus au contenu principal sans
                // aucun événement chez nous — liste périmée ouverte
                // indéfiniment. Surveillance armée dès l'ouverture :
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
                || (_popup?.Child is DependencyObject c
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
    // callback propre : désactiver le
    // champ pendant que la liste est ouverte la laissait
    // affichée (Popup.StaysOpen=false ne réagit pas à
    // IsEnabled) ; passer en lecture seule doit fermer la
    // liste (le choix modifierait Text).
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
        if (e.Property == IsEnabledProperty)
        {
            if (!IsEnabled) SetCurrentValue(IsDropDownOpenProperty, false);
        }
        else if (e.Property == IsReadOnlyProperty)
        {
            _refiltrageDiffere.Annuler();
            RefreshSuggestions();
        }
    }

    /// <summary>OnTextChanged(TextChangedEventArgs).</summary>
    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        if (_isChoosing) return;
        // SearchDelay (v61) : la frappe (re)arme le compte à
        // rebours au lieu de refiltrer tout de suite — seul le
        // texte final est filtré, une fois. TextChanged, lui,
        // est déjà parti (base ci-dessus) : l'app voit le
        // texte en direct, comme avant. À 0, refiltrage
        // immédiat, aucun minuteur.
        if (SearchDelay > 0) _refiltrageDiffere.Armer(SearchDelay);
        else RefreshSuggestions();
    }

    // Clavier (RA4.3 : on passe par PreviewKeyDown pour devancer la
    // base — sinon Entrée / Échap agiraient après elle). La base
    // TextBox ne gère ni Haut/Bas ni Échap ici, mais le Preview
    // garantit que le choix (Entrée) ne tombe pas dans un TextChanged
    // / une validation avant d'avoir fermé la Popup.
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

        // Gestes reels (v0.2.10) : Bas, Retour arriere/Suppr
        // levent la suppression apres masquage.
        if ((e.Key == Key.Down && sansModificateur)
            || e.Key == Key.Back || e.Key == Key.Delete)
            _ouvertureAutoSupprimeeApresMasquage = false;

        if (IsDropDownOpen)
        {
            if (e.Key == Key.Down && sansModificateur)
            {
                MoveHighlight(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Up && sansModificateur)
            {
                MoveHighlight(-1);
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
                // le vide. Sans choix, elle garde son rôle d'édition (saut
                // de ligne en AcceptsReturn).
                object? choixEntree = _listBox?.SelectedItem ?? FirstSuggestion();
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

    // Clic dans la liste : si c'est sur un élément, on le choisit
    // (la sélection est déjà posée par le clic). Un clic dans le vide
    // (sous les éléments) ne choisit rien et ne ferme pas.
    // (ChooseSuggestion ferme la Popup — nouveau v38 : le Focus() du
    // choix ne la rouvre plus, voir le garde de RefreshSuggestions.)
    private void ListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_listBox == null) return;
        DependencyObject? clicked = e.OriginalSource as DependencyObject;
        // Item du conteneur relâché, pas SelectedItem : la sélection
        // se pose au MouseDown ; glisser de A vers B et relâcher sur
        // B choisissait A (SelectedItem) alors que le relâchement
        // visait B.
        if (clicked != null
            && ItemsControl.ContainerFromElement(_listBox, clicked) is DependencyObject conteneur)
        {
            object? item = _listBox.ItemContainerGenerator.ItemFromContainer(conteneur);
            if (item != null && item != DependencyProperty.UnsetValue)
                ChooseSuggestion(item);
        }
    }

    // Entrée = choisir la sélection, Échap = fermer sans changer
    // (quand le focus est dans la liste, après un clic dedans).
    private void ListBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ViderRefiltrageDiffere();
            ChooseSuggestion(_listBox?.SelectedItem ?? FirstSuggestion());
            e.Handled = true;
        }
        // Tab : comme Entrée (focus dans la liste).
        else if (e.Key == Key.Tab)
        {
            ViderRefiltrageDiffere();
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
        // Armement de réarmement à l'ouverture réelle : couvre la
        // liste ouverte avant chargement, dont le callback DP
        // n'avait pas encore de fenêtre hôte.
        ArmerSurveillanceFocus(Keyboard.FocusedElement as DependencyObject);
    }

    // Piège journal-seulement : dernier état journalisé de la
    // liste.
    internal static string DiagEtat = "aucun";

    private void Popup_Closed(object? sender, EventArgs e)
    {
        _suiviPopup.ArreterSuivi();
        DiagEtat =
            $"AutoComplete Popup_Closed : focus={Keyboard.FocusedElement?.GetType().Name ?? "null"}"
            + $", choixEnCours={_isChoosing}, capture={Mouse.Captured?.GetType().Name ?? "null"}";
        System.Diagnostics.Trace.WriteLine("[POPUP83] " + DiagEtat);
        // Focus orphelin : si le focus clavier était dans la Popup
        // (item sélectionné) quand elle se ferme, l'élément focalisé
        // est déconnecté et Keyboard.FocusedElement retombe à null —
        // l'utilisateur ne peut plus taper, et RefreshSuggestions
        // refuse ensuite de rouvrir (porte focus). On rend le focus
        // au champ, comme le ComboBox de base rend le focus à sa
        // partie éditable. Si le focus est parti vers un vrai
        // élément (clic ailleurs), FocusedElement n'est pas null :
        // on ne vole rien. Pendant un choix (_isChoosing),
        // RefreshSuggestions ignore l'appel de OnGotFocus : aucun
        // risque de réouverture. Gardes IsEnabled/IsLoaded : rendre
        // le focus à un champ désactivé ou détaché (fermeture par
        // retrait du parent) n'a aucun sens et pouvait voler le
        // focus pendant un déchargement.
        if (Keyboard.FocusedElement == null && IsEnabled && IsLoaded && IsVisible)
        {
            Focus();
        }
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
    /// invisible (fond transparent, pas de bordure — posés dans le
    /// template XAML) : le cadre visible de la liste reste le
    /// Border du Popup. Ce sous-template reste en code (v59,
    /// Lot 4C) à cause de ses liaisons Source = this.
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

}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="AutoCompleteBoxCustom"/> :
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
public class AutoCompleteBoxCustomAutomationPeer : TextBoxAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public AutoCompleteBoxCustomAutomationPeer(AutoCompleteBoxCustom owner) : base(owner) { }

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
        try { texte = (Owner as AutoCompleteBoxCustom)?.BadgeText; }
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
        if (Owner is AutoCompleteBoxCustom champ && champ.IsDropDownOpen)
            UiaHelper.AjouterEnfantGarde(enfants, champ.PartieListeSuggestionsUIA);
        return UiaHelper.SansPastillesBadge(enfants);
    }

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState =>
        Owner is AutoCompleteBoxCustom champ && champ.IsDropDownOpen
            ? ExpandCollapseState.Expanded
            : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public void Expand()
    {
        // Désactivé = ElementNotEnabledException : Expand posait
        // IsDropDownOpen sans garde et ouvrait la liste d'un champ
        // désactivé — contrat des autres peers ExpandCollapse de la
        // librairie (ComboBox, ColorPicker, DatePicker, TimePicker).
        if (Owner is AutoCompleteBoxCustom champ)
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
            champ.SetCurrentValue(AutoCompleteBoxCustom.IsDropDownOpenProperty, true);
        }
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (Owner is AutoCompleteBoxCustom champ)
        {
            if (!champ.IsEnabled) throw new ElementNotEnabledException();
            champ.SetCurrentValue(AutoCompleteBoxCustom.IsDropDownOpenProperty, false);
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
        if (string.IsNullOrEmpty(aide) && Owner is AutoCompleteBoxCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }
}
