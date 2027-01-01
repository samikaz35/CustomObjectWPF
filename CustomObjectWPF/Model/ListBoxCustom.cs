// CustomObjectWPF — ListBoxCustom

using Microsoft.Win32;
using System.Collections;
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
/// ListBox avec coins arrondis et couleurs de l'item sélectionné
/// pilotables par propriétés (au lieu du bleu système de WPF).
/// Hérite de ListBox : ItemsSource, SelectedItem, SelectionChanged,
/// clavier (flèches) et scroll fonctionnent sans aucun code
/// supplémentaire. Exemple d'usage dans la Vitrine / une Page :
/// ItemsSource = liste, SelectedItem = l'objet choisi directement.
/// Template en XAML (Model/ListBoxCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59 lot 4D) : les parties nommées PART_...
/// sont le contrat du template (voir [TemplatePart] ci-dessous).
/// Le style des lignes (ItemContainerStyle) reste construit en
/// code : ses liaisons visent les propriétés de cette liste par
/// Source directe, pas des TemplateBinding du ListBoxItem.
/// État vide : EmptyText (texte) ou EmptyContent (contenu
/// quelconque, nouveau v61 — texte, élément visuel ou objet
/// rendu par EmptyContentTemplate ; EmptyContent non null
/// gagne sur EmptyText).
/// </summary>
[TemplatePart(Name = "PART_ListBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_Scroll", Type = typeof(ScrollViewerCustom))]
[TemplatePart(Name = "PART_EmptyText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_EmptyContent", Type = typeof(GuardedContentPresenter))]
public class ListBoxCustom : Controls.ListBox
{

    /// <summary>Un conteneur étranger ne devient jamais son propre conteneur (FUZZ-01).</summary>
    // Item inter-thread (FUZZ-01) : un conteneur
    // étranger (ListBoxItem/TabItem créé en arrière-
    // plan) ne devient jamais son propre conteneur —
    // l'ajout à l'arbre visuel lèverait VerifyAccess au
    // Measure. Le générateur crée un conteneur du
    // thread courant et l'item s'affiche en texte gardé.
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        base.IsItemItsOwnContainerOverride(item)
        && !(item is System.Windows.Threading.DispatcherObject objet
            && FreezableHelper.EstEtranger(objet));

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer()
    {
        _peerUiaCree = true;
        return new ListBoxCustomAutomationPeer(this);
    }

    private bool _peerUiaCree;
    // Le template vit en XAML (Model/ListBoxCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ListBoxCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie ; ce style
    // est BasedOn le style ListBox de WPF (voir le fichier
    // XAML).
    static ListBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ListBoxCustom),
            new FrameworkPropertyMetadata(typeof(ListBoxCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(ListBoxCustom));
        // Sélection gardée (FUZZ-03, T2) : coercitions
        // SelectedItem/Index/Value sans Equals natif.
        SelectionSelectorGarde.AppliquerCoercitions(typeof(ListBoxCustom));
        // IsSelected conteneur gardé (R-04) : class handlers
        // Selected/Unselected dérivés avant le handler natif.
        SelectionSelectorGarde.EnregistrerHandlersSelection(typeof(ListBoxCustom));

        // DisplayMemberPath gardé : le mécanisme natif
        // (ItemsControl.UpdateDisplayMember- TemplateSelector,
        // sources WPF) pose un sélecteur qui génère un Binding
        // PropertyPath sur le chemin — le moteur de binding énumère
        // les items IDictionary sans protection et un dictionnaire
        // hostile crashe le Measure (L2A-02, corrigé pour
        // ComboBoxCustom mais pas pour les contrôles qui héritent
        // d'ItemsControl). Même contrat que le natif (sélecteur
        // posé/retiré, mêmes erreurs de combinaison), mais le
        // template résout le texte par la résolution gardée du
        // ComboBox. PropertyMetadata.Merge chaîne les callbacks,
        // base d'abord : le callback natif pose SON sélecteur, le
        // nôtre le remplace par le gardé. À la re-pose
        // (DisplayMemberPath ou ItemStringFormat changés alors que
        // le gardé est en place), le natif lèverait sur le nôtre
        // avant notre callback : les virtuelles
        // OnDisplayMemberPathChanged / OnItemStringFormatChanged
        // ci-dessous, dispatchées par le callback natif AVANT son
        // UpdateDisplayMemberTemplateSelector (sources WPF),
        // échangent le gardé contre un sélecteur natif. Voir
        // TexteAfficheGarde en fin de fichier.
        DisplayMemberPathProperty.OverrideMetadata(
            typeof(ListBoxCustom),
            new FrameworkPropertyMetadata(null, OnDisplayMemberPathChangedGarde));
        ItemStringFormatProperty.OverrideMetadata(
            typeof(ListBoxCustom),
            new FrameworkPropertyMetadata(null, OnItemStringFormatChangedGarde));
    }

    // Chaînés APRÈS les callbacks natifs (Merge, base
    // d'abord) : le natif a déjà dispatché la virtuelle et
    // posé son sélecteur ; on remplace par le gardé.
    private static void OnDisplayMemberPathChangedGarde(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom liste)
            TexteAfficheGarde.MettreAJourSelecteur(liste);
    }

    private static void OnItemStringFormatChangedGarde(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom liste)
            TexteAfficheGarde.MettreAJourSelecteur(liste);
    }

    // Pré-hooks (crash VAL-60, 2026-12-05) : le callback
    // statique natif appelle cette virtuelle AVANT
    // UpdateDisplayMemberTemplateSelector (sources WPF,
    // ItemsControl.OnDisplayMemberPathChanged /
    // OnItemStringFormatChanged). C'est le seul point
    // d'interception avant le natif : on y échange notre
    // sélecteur gardé contre un sélecteur natif, sinon le
    // natif voit un ItemTemplateSelector local non natif
    // et lève InvalidOperationException sur une re-pose
    // pourtant permise. Un sélecteur consommateur n'est
    // pas touché : le natif lève comme le natif.
    /// <inheritdoc/>
    protected override void OnDisplayMemberPathChanged(string oldDisplayMemberPath, string newDisplayMemberPath)
    {
        base.OnDisplayMemberPathChanged(oldDisplayMemberPath, newDisplayMemberPath);
        TexteAfficheGarde.PreparerAvantNatif(this);
    }

    /// <inheritdoc/>
    protected override void OnItemStringFormatChanged(string oldItemStringFormat, string newItemStringFormat)
    {
        base.OnItemStringFormatChanged(oldItemStringFormat, newItemStringFormat);
        TexteAfficheGarde.PreparerAvantNatif(this);
    }

    // Mêmes vérifications que la base (CheckTemplateSource,
    // sources WPF) mais avec NOTRE sélecteur gardé : la base
    // vérifierait le type interne DisplayMemberTemplateSelector
    // et lèverait sur le nôtre. Le rafraîchissement du
    // générateur suit la base : ItemContainerGenerator.Refresh
    // est interne à WPF, Items.Refresh() est l'équivalent
    // public (régénère les conteneurs avec le template courant).
    /// <inheritdoc/>
    protected override void OnItemTemplateChanged(DataTemplate oldItemTemplate, DataTemplate newItemTemplate)
    {
        // Retrait/re-pose du sélecteur gardé selon le
        // nouveau template (trace Error 25, 2026-12-06),
        // avant la vérification : l'état
        // « DisplayMemberPath actif + template retiré »
        // retrouve son sélecteur gardé au lieu de lever
        // sur un sélecteur null, et la base ne trace pas
        // ItemTemplate + ItemTemplateSelector quand le
        // template arrive.
        TexteAfficheGarde.MettreAJourSelecteur(this, leverSiInterdit: false);
        TexteAfficheGarde.VerifierSourceTemplate(this);
        // Base sûre DMP vide : CheckTemplateSource natif ne lève pas
        // sans DisplayMemberPath et le générateur se rafraîchit par
        // le chemin natif ; DMP actif, la base lèverait sur notre
        // sélecteur gardé, Items.Refresh régénère.
        if (string.IsNullOrEmpty(DisplayMemberPath))
            base.OnItemTemplateChanged(oldItemTemplate, newItemTemplate);
        else
            Items.Refresh();
    }

    /// <inheritdoc/>
    protected override void OnItemTemplateSelectorChanged(DataTemplateSelector oldItemTemplateSelector, DataTemplateSelector newItemTemplateSelector)
    {
        TexteAfficheGarde.VerifierSourceTemplate(this);
        // Sélecteur consommateur retiré : reposer le gardé
        // (rendu hostile gardé en permanence, TPL-05).
        // Non levant : le callback natif
        // OnItemTemplateSelectorChanged ne passe que par
        // CheckTemplateSource (VerifierSourceTemplate
        // ci-dessus, parité) — jamais par UpdateDisplay-
        // MemberTemplateSelector. Sans ce false, poser un
        // sélecteur consommateur après ItemStringFormat
        // (DisplayMemberPath vide) levait ici alors que le
        // natif tolère (le sélecteur gagne).
        if (!TexteAfficheGarde.EchangeInternePour(this))
            TexteAfficheGarde.MettreAJourSelecteur(this, leverSiInterdit: false);
        // Échange interne gardé -> natif (PreparerAvantNatif) :
        // le natif repose son sélecteur juste après, inutile
        // de régénérer les conteneurs pour l'intermédiaire.
        if (!TexteAfficheGarde.EchangeInternePour(this) && ItemTemplate == null) Items.Refresh();
    }

    #region Dependency Properties

    /// <summary>
    /// Coins arrondis de la liste elle-même. 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ListBoxCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCornerRadius));

    /// <summary>
    /// Coins arrondis de chaque item (la carte de fond de la ligne).
    /// 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty ItemCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ItemCornerRadius),
            typeof(CornerRadius),
            typeof(ListBoxCustom),
            new PropertyMetadata(new CornerRadius(8), null, CoerceCornerRadius));

    /// <summary>
    /// Fond de l'item sélectionné.
    /// </summary>
    public static readonly DependencyProperty SelectedItemBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBackground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => SelectedItemBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de l'item sélectionné.
    /// </summary>
    public static readonly DependencyProperty SelectedItemForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemForeground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(Media.Brushes.Black, null, FreezableHelper.CoercerPour(() => SelectedItemForegroundProperty)));

    /// <summary>
    /// Couleur de la bordure de l'item sélectionné.
    /// </summary>
    public static readonly DependencyProperty SelectedItemBorderBrushProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBorderBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => SelectedItemBorderBrushProperty)));

    /// <summary>
    /// Texte affiché au centre de la liste quand elle est vide (ex. « Aucun élément »). :
    /// "Aucun élément"). Vide par défaut (rien ne s'affiche) : mets le
    /// texte qui convient à ton contexte.
    /// </summary>
    public static readonly DependencyProperty EmptyTextProperty =
        DependencyProperty.Register(
            nameof(EmptyText),
            typeof(string),
            typeof(ListBoxCustom),
            new PropertyMetadata(string.Empty, OnEmptyTextChanged));

    /// <summary>
    /// Contenu affiché au centre de la liste quand elle est
    /// vide (nouveau v61) : un texte, un élément visuel
    /// (ex. un StackPanel avec icône + texte + bouton
    /// « Ajouter un élément »), ou un objet de données rendu
    /// par EmptyContentTemplate. null (défaut) = rien (le
    /// comportement d'avant, EmptyText seul). Quand
    /// EmptyContent est non null, il gagne sur EmptyText.
    /// Le contenu reçoit les clics et le focus (contrairement
    /// au texte d'EmptyText) : un bouton dans l'état vide est
    /// un vrai arrêt Tab. Rendu gardé : un objet dont le
    /// ToString lève ou traîne ne roule jamais au layout ni
    /// dans l'UIA (texte gardé borné à la place), un élément
    /// créé sur un autre thread est refusé (texte gardé), un
    /// contenu qui créerait un cycle d'arbre (la liste
    /// elle-même, un ancêtre, un élément déjà parenté) est
    /// refusé (rien ne s'affiche). Dès qu'il y a des items,
    /// le présentateur est détaché de l'arbre (parité
    /// VAL-62, comme PART_EmptyText) ; le contenu
    /// consommateur n'est pas détruit, il réapparaît quand
    /// la liste redevient vide.
    /// </summary>
    public static readonly DependencyProperty EmptyContentProperty =
        DependencyProperty.Register(
            nameof(EmptyContent),
            typeof(object),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnEmptyContentChanged));

    /// <summary>
    /// Template d'affichage d'EmptyContent quand c'est un
    /// objet de données (nouveau v61). null (défaut) = rendu
    /// direct : élément visuel tel quel, template implicite
    /// du type s'il existe, sinon texte gardé borné. Un
    /// template consommateur qui lève à l'instanciation
    /// replie sur le texte gardé (présentateur gardé) —
    /// jamais un crash au layout. Pas de sélecteur dans
    /// cette version.
    /// </summary>
    public static readonly DependencyProperty EmptyContentTemplateProperty =
        DependencyProperty.Register(
            nameof(EmptyContentTemplate),
            typeof(DataTemplate),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnEmptyContentChanged));

    private static void OnEmptyContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list)
        {
            list.RefreshEmptyContent();
            // Précédence : EmptyContent non null masque le
            // texte d'EmptyText, son retour à null le réaffiche.
            list.RefreshEmptyText();
        }
    }

    // --- Scrollbar :
    // les 12 propriétés de ScrollViewerCustom, exposées ici pour
    // qu'on puisse customiser
    // la scrollbar de la liste directement depuis la ListBox, sans
    // passer par un ScrollViewerCustom séparé. Elles sont envoyées
    // telles quelles au ScrollViewerCustom interne du template
    // (TemplateBinding, pas de callback ici : les bindings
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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush, null, FreezableHelper.CoercerPour(() => ScrollBarThumbBrushProperty)));

    /// <summary>
    /// Couleur de la piste de la scrollbar. Défaut : gris très clair
    /// #FFF0F0F0 (voir ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush, null, FreezableHelper.CoercerPour(() => ScrollBarTrackBrushProperty)));

    /// <summary>
    /// Couleur de la pastille de la scrollbar au survol. Défaut :
    /// gris moyen #FFA8A8A8 (voir ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush, null, FreezableHelper.CoercerPour(() => ScrollBarHoverBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush, null, FreezableHelper.CoercerPour(() => ScrollBarPressedBrushProperty)));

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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth, null, CoerceScrollBarWidth));

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar. Défaut : 6
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(ListBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

    /// <summary>
    /// Opacité de la scrollbar (0 = invisible, 1 = opaque).
    /// Défaut : 1 (voir ScrollViewerCustom.DefaultScrollBarOpacity).
    /// </summary>
    public static readonly DependencyProperty ScrollBarOpacityProperty =
        DependencyProperty.Register(
            nameof(ScrollBarOpacity),
            typeof(double),
            typeof(ListBoxCustom),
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
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

    /// <summary>
    /// Fond des flèches de la scrollbar de la liste déroulée (quand
    /// ShowArrowButtons est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(ListBoxCustom),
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
            typeof(ListBoxCustom),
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
            typeof(ListBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowForegroundProperty)));

    /// <summary>
    /// L'arbitrage molette maison de la liste est-il actif ?
    /// Vrai par défaut (comportement actuel, nouveau v59) : la
    /// molette défile cette liste en tunnel (WheelScrollHelper :
    /// lignes par cran, Shift+molette horizontal, relais à la
    /// page aux bouts) même si un ancêtre a déjà avalé
    /// l'événement. Faux : notre interception tunnel ne fait
    /// rien et le comportement natif de base s'applique — le
    /// ScrollViewer interne défile en bulle comme une ListBox
    /// WPF plain (molette verticale seulement : Shift+molette ne
    /// défile plus en horizontal) et consomme l'événement aux
    /// bouts ; un ancêtre ScrollViewerCustom peut encore relayer
    /// aux bouts par son propre arbitrage. La valeur est aussi
    /// transmise au ScrollViewerCustom interne (PART_Scroll).
    /// </summary>
    public static readonly DependencyProperty WheelScrollEnabledProperty =
        DependencyProperty.Register(
            nameof(WheelScrollEnabled),
            typeof(bool),
            typeof(ListBoxCustom),
            new PropertyMetadata(true));

    // --- Badge : comme le Neon, les 4 propriétés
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
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnBadgeTextChanged));

    private static void OnBadgeTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list)
        {
            list.RefreshBadge();
            UiaHelper.LeverChangementStatutBadge(list, e.OldValue as string, e.NewValue as string);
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
            new PropertyMetadata(null, OnBadgeBackgroundChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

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
            new PropertyMetadata(null, OnBadgeForegroundChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnBadgeBorderBrushChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ListBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeBorderThicknessChanged, CoerceBadgeBorderThickness));

    // Garde géométrique : Border.BorderThickness refuse les
    // composantes négatives — une épaisseur négative posée sur
    // BadgeBorderThickness est ramenée à 0 par côté, en valeur
    // effective (coercition : un Binding survit, comme Duration
    // du ToastCustom en v54). BadgeHelper.UpdateBadge garde sa
    // propre garde, en ceinture et bretelles.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
    {
        Thickness t = (Thickness)baseValue;
        // IsFinite : Math.Max(0, NaN) rend NaN — la valeur effective
        // gardait un NaN relisible par l'app (BadgeHelper gardait le
        // rendu, pas la valeur). Non fini -> 0, sinon [0, 10000],
        // comme BadgeHelper.
        return new Thickness(
            CoteBordureSur(t.Left), CoteBordureSur(t.Top),
            CoteBordureSur(t.Right), CoteBordureSur(t.Bottom));
    }

    private static double CoteBordureSur(double valeur)
        => Compat.EstFini(valeur) ? Compat.Borner(valeur, 0.0, 10000.0) : 0.0;

    // Garde géométrique des rayons (audit exhaustif 2026-12-05,
    // même garde que SliderCustom.CoerceCornerRadius, RA5.8) :
    // chaque coin non fini ou négatif devient 0.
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

    /// <summary>
    /// Chemin de la propriété de CHAQUE item qui donne le texte
    /// de sa pastille :
    /// chaque ligne affiche alors sa propre pastille
    /// (BadgeHelper, comme celle du contrôle). Le chemin est lu
    /// sur l'ITEM lui-même (comme DisplayMemberPath), pas sur le
    /// DataContext hérité de la ligne : le Binding de la pastille
    /// a l'item pour Source explicite, donc la pastille suit
    /// l'item même au recyclage des conteneurs (virtualisation).
    /// null, vide ou espaces (défaut null) = aucun badge d'item
    /// (la pastille de la liste entière, BadgeText, continue de
    /// fonctionner). Valeur lue null = pas de pastille sur cette
    /// ligne ; "" = point sans texte ; sinon le texte (un nombre
    /// s'affiche tel quel, ex. : un compteur de non-lus).
    /// Pinceaux et coin : BadgeBackground / BadgeForeground /
    /// BadgeBorderBrush / BadgeBorderThickness / BadgePosition
    /// du contrôle — les mêmes que la pastille de la liste.
    /// Exemple (XAML + modèle) :
    ///   &lt;custom:ListBoxCustom ItemsSource="{Binding Conversations}"
    ///       ItemBadgeTextPath="NombreNonLus" /&gt;
    ///   // modèle : public int? NombreNonLus { get; set; } // null = rien, 0... (0 s'affiche « 0 » : mets null pour cacher)
    /// Chemin imbriqué et indexeurs acceptés :
    /// ItemBadgeTextPath="Badge.Texte", "Membres[0].Nom",
    /// "Compteurs[\"nonLus\"]" ; "." = l'item lui-même (son
    /// ToString). Mise à jour : si l'item (ou un objet
    /// intermédiaire du chemin) lève INotifyPropertyChanged, la
    /// pastille suit tout de suite ; sans INotifyPropertyChanged,
    /// la valeur est relue quand le conteneur est (re)préparé
    /// (ajout, remplacement d'item, recyclage au défilement) —
    /// même limite que DisplayMemberPath. Un chemin invalide, une
    /// propriété absente ou un getter qui lève une exception
    /// laisse simplement la pastille cachée (pas de crash, pas de
    /// texte parasite). Limite (documentée) : les pastilles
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

    /// <summary>
    /// Fond d'une ligne survolée par la souris.
    /// null (défaut) = le bleu très clair historique #FFE5F1FB,
    /// via FirstNonNullBrushConverter (RA5.1 : le défaut reste
    /// null, la retombée vit dans le trigger, pas dans le DP —
    /// un Style peut donc toujours poser ItemHoverBackground, et
    /// aucun changement visuel par défaut). Pose une couleur
    /// plus visible pour une navigation (ex. : un fond plus
    /// soutenu en thème clair) ; le texte survolé reste noir
    /// (le trigger force Foreground noir, comme avant, pour
    /// rester lisible sur un fond clair de survol). La sélection
    /// gagne toujours sur le survol. Nom harmonisé avec les
    /// propriétés de ligne existantes (ItemCornerRadius,
    /// SelectedItemBackground...) et le motif HoverBackground
    /// des autres contrôles (RA4.4).
    /// </summary>
    public static readonly DependencyProperty ItemHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ItemHoverBackground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ItemHoverBackgroundProperty)));

    // Retombée du survol (le #E5F1FB codé en dur avant la v58).
    // Gelée : partagée par tous les triggers de ligne.
    private static readonly Brush ItemHoverFallback = CreerPinceauGele("#FFE5F1FB");

    private static Brush CreerPinceauGele(string hex)
    {
        var pinceau = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        pinceau.Freeze();
        return pinceau;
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

    /// <summary>Coins arrondis de la liste elle-même.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la liste elle-même.")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Coins arrondis de chaque item (la carte de fond de la ligne).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de chaque item (la carte de fond de la ligne).")]
    public CornerRadius ItemCornerRadius
    {
        get => (CornerRadius)GetValue(ItemCornerRadiusProperty);
        set => SetValue(ItemCornerRadiusProperty, value);
    }

    /// <summary>Fond de l'item sélectionné.</summary>
    [Category("Apparence")]
    [Description("Fond de l'item sélectionné.")]
    public Brush SelectedItemBackground
    {
        get => (Brush)GetValue(SelectedItemBackgroundProperty);
        set => SetValue(SelectedItemBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de l'item sélectionné.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte de l'item sélectionné.")]
    public Brush SelectedItemForeground
    {
        get => (Brush)GetValue(SelectedItemForegroundProperty);
        set => SetValue(SelectedItemForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure de l'item sélectionné.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure de l'item sélectionné.")]
    public Brush SelectedItemBorderBrush
    {
        get => (Brush)GetValue(SelectedItemBorderBrushProperty);
        set => SetValue(SelectedItemBorderBrushProperty, value);
    }

    /// <summary>Texte affiché au centre de la liste quand elle est vide (ex. « Aucun élément »).</summary>
    [Category("Comportement")]
    [Description("Texte affiché au centre de la liste quand elle est vide (ex. « Aucun élément »).")]
    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>Contenu affiché au centre quand la liste est vide (défaut null = rien ; gagne sur EmptyText quand non null).</summary>
    [Category("Comportement")]
    [Description("Contenu affiché au centre quand la liste est vide (défaut null = rien ; gagne sur EmptyText quand non null).")]
    public object? EmptyContent
    {
        get => GetValue(EmptyContentProperty);
        set => SetValue(EmptyContentProperty, value);
    }

    /// <summary>Template d'affichage d'EmptyContent (objet de données) ; null = rendu direct gardé.</summary>
    [Category("Comportement")]
    [Description("Template d'affichage d'EmptyContent (objet de données) ; null = rendu direct gardé.")]
    public DataTemplate? EmptyContentTemplate
    {
        get => (DataTemplate?)GetValue(EmptyContentTemplateProperty);
        set => SetValue(EmptyContentTemplateProperty, value);
    }

    // Scrollbar : transmises au ScrollViewerCustom interne du
    // template (voir ListBoxCustom.xaml).

    /// <summary>Couleur de la pastille de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar.")]
    public Brush ScrollBarThumbBrush
    {
        get => (Brush)GetValue(ScrollBarThumbBrushProperty);
        set => SetValue(ScrollBarThumbBrushProperty, value);
    }

    /// <summary>Couleur de la piste de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste de la scrollbar.")]
    public Brush ScrollBarTrackBrush
    {
        get => (Brush)GetValue(ScrollBarTrackBrushProperty);
        set => SetValue(ScrollBarTrackBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar au survol.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar au survol.")]
    public Brush ScrollBarHoverBrush
    {
        get => (Brush)GetValue(ScrollBarHoverBrushProperty);
        set => SetValue(ScrollBarHoverBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar pendant le drag.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar pendant le drag.")]
    public Brush ScrollBarPressedBrush
    {
        get => (Brush)GetValue(ScrollBarPressedBrushProperty);
        set => SetValue(ScrollBarPressedBrushProperty, value);
    }

    /// <summary>Largeur de la scrollbar, en px.</summary>
    [Category("Disposition")]
    [Description("Largeur de la scrollbar, en px.")]
    public double ScrollBarWidth
    {
        get => (double)GetValue(ScrollBarWidthProperty);
        set => SetValue(ScrollBarWidthProperty, value);
    }

    /// <summary>Coins arrondis de la pastille de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la pastille de la scrollbar.")]
    public CornerRadius ScrollBarCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarCornerRadiusProperty);
        set => SetValue(ScrollBarCornerRadiusProperty, value);
    }

    /// <summary>Opacité de la scrollbar (0 = invisible, 1 = opaque).</summary>
    [Category("Apparence")]
    [Description("Opacité de la scrollbar (0 = invisible, 1 = opaque).")]
    public double ScrollBarOpacity
    {
        get => (double)GetValue(ScrollBarOpacityProperty);
        set => SetValue(ScrollBarOpacityProperty, value);
    }

    /// <summary>Affiche des flèches aux deux bouts de la scrollbar (haut / bas) pour défiler ligne par ligne.</summary>
    [Category("Comportement")]
    [Description("Affiche des flèches aux deux bouts de la scrollbar (haut / bas) pour défiler ligne par ligne.")]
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

    /// <summary>L'arbitrage molette maison de la liste est-il actif ? Vrai par défaut ; faux = défilement natif WPF de la liste (bulle seule, pas de Shift+molette horizontal).</summary>
    [Category("Comportement")]
    [Description("L'arbitrage molette maison de la liste est-il actif ? Vrai par défaut (nouveau v59) ; faux = défilement natif WPF de la liste (bulle seule, pas de Shift+molette horizontal).")]
    public bool WheelScrollEnabled
    {
        get => (bool)GetValue(WheelScrollEnabledProperty);
        set => SetValue(WheelScrollEnabledProperty, value);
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

    /// <summary>Chemin de la propriété de CHAQUE item qui donne le texte de sa pastille : chaque ligne affiche alors sa propre pastille (BadgeHelper, comme celle du contrôle).</summary>
    [Category("Données")]
    [Description("Chemin de la propriété de CHAQUE item qui donne le texte de sa pastille (nouveau v56, résolution revue en v58) : chaque ligne affiche alors sa propre pastille (BadgeHelper, comme celle du contrôle).")]
    public string? ItemBadgeTextPath
    {
        get => (string?)GetValue(ItemBadgeTextPathProperty);
        set => SetValue(ItemBadgeTextPathProperty, value);
    }

    /// <summary>Fond d'une ligne survolée par la souris.</summary>
    [Category("Apparence")]
    [Description("Fond d'une ligne survolée par la souris (nouveau v58).")]
    public Brush? ItemHoverBackground
    {
        get => (Brush?)GetValue(ItemHoverBackgroundProperty);
        set => SetValue(ItemHoverBackgroundProperty, value);
    }

    private static void OnEmptyTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list) list.RefreshEmptyText();
    }

    #endregion

    #region Constructeur

    private Controls.TextBlock? _emptyText;
    private Controls.Panel? _emptyTextParent;
    private int _emptyTextIndex = -1;

    // Présentateur de l'état vide riche (EmptyContent, v61) :
    // même cycle de vie que PART_EmptyText (détaché dès
    // qu'il y a des items, parité VAL-62).
    private GuardedContentPresenter? _emptyContent;
    private Controls.Panel? _emptyContentParent;
    private int _emptyContentIndex = -1;

    // Présentateur vide actuellement affiché (parenté et
    // visible), pour le peer UIA (enfants de l'état vide).
    internal GuardedContentPresenter? PresentateurVideAffiche
        => _emptyContent != null && _emptyContent.Parent != null
            && _emptyContent.Visibility == Visibility.Visible
            ? _emptyContent : null;

    // Pastille du badge : créée une seule fois par
    // BadgeHelper.CreateBadge, ajoutée à la grille racine du
    // template dans OnApplyTemplate (voir RefreshBadge).
    private Controls.Border? _badge;
    private Controls.Panel? _badgeParent;
    private int _badgeIndex = -1;

    /// <summary>ListBoxCustom().</summary>
    public ListBoxCustom()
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
        _ = new ThemeBrushFallback(this, ItemHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        _ = new ThemeBrushFallback(this, ScrollBarHoverBrushProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFA8A8A8")));
        _ = new ThemeBrushFallback(this, ScrollBarArrowHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        FreezableHelper.SanitisierGroupes(this);
        // Handlers natifs de génération/devise remplacés
        // par les répliques gardées (FUZZ-03, T2).
        SelectionSelectorGarde.RemplacerHandlersNatifs(this);
        SelectionSelectorGarde.RemplacerHandlerSelectedItems(this);
        // Fond blanc + texte noir par défaut : sans ça, la liste héritait
        // la couleur claire de la fenêtre et ses lignes devenaient
        // illisibles sur fond blanc (texte clair sur fond clair).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        // Lot 278 : couleurs reliées au thème par défaut, retombées
        // historiques sans thème ; valeur utilisateur toujours gagnante.
        _ = new ThemeBrushFallback(this, SelectedItemBackgroundProperty, ThemeManager.AccentKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
        _ = new ThemeBrushFallback(this, SelectedItemForegroundProperty, ThemeManager.AccentForegroundKey, Media.Brushes.Black);
        _ = new ThemeBrushFallback(this, SelectedItemBorderBrushProperty, ThemeManager.AccentKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
        // Bordure par défaut : gris #FFABADB3, épaisseur 1 (RA5.7) —
        // les mêmes valeurs que le thème WPF du ListBox fournissait
        // déjà : aucun changement visuel, mais le défaut est
        // maintenant posé par la librairie (SetCurrentValue, RA5.3)
        // comme les autres contrôles, au lieu de dépendre du thème.
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele("#FFABADB3"));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        // Template : plus rien à poser ici — le style par défaut
        // XAML (ListBoxCustom.xaml, via DefaultStyleKey) porte le
        // template, le panneau d'items virtualisant et les setters
        // de virtualisation (IsVirtualizing + Recycling, posés
        // explicitement dans le style : la virtualisation ne dépend
        // plus du style ListBox de l'hôte — un style global sans
        // virtualisation transformait silencieusement une liste de
        // 100 000 items en gel). Nuance assumée : en setters de
        // style, un style consommateur peut surcharger la
        // virtualisation (choix du consommateur, idiomatique WPF) ;
        // en valeur locale de constructeur (avant le lot 4D), seul
        // un attribut XAML explicite le pouvait. Recycling : les
        // conteneurs sont réutilisés au défilement ;
        // Prepare/ClearContainer ci-dessous relient déjà les
        // pastilles d'item au recyclage.
        //
        // Style des lignes : gardé en code (voir
        // BuildItemContainerStyle). Si tu définis ton propre
        // ItemContainerStyle en XAML, le tien remplace celui-ci
        // (posé après le constructeur).
        ItemContainerStyle = BuildItemContainerStyle();

        // Molette : handledEventsToo = true, voir
        // ListBox_PreviewMouseWheel — un ancêtre (le ScrollViewer de
        // la page dans la vitrine) peut déjà avoir avalé l'événement
        // en tunnel avant qu'il arrive ici.
        AddHandler(UIElement.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(ListBox_PreviewMouseWheel), true);

        // Sélection mnémonique : le class handler natif
        // ListBox.OnGotKeyboardFocus ne fait suivre la sélection que
        // si le focus vient de l'intérieur de la liste (sources
        // WPF). Un mnémonique d'item venu de l'extérieur (cible
        // posée par GuardedContentPresenter) focalise sans
        // sélectionner côté natif ; ce handler consomme la cible
        // mnémonique pendante et applique la sélection clavier
        // native. Tout autre focus (souris, Tab, UIA SetFocus,
        // Focus() programmatique) garde le comportement natif exact.
        AddHandler(Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(SurFocusClavierMnemonique));

        // Pastilles d'item : quand le générateur finit de réaliser
        // les conteneurs, on répare les pastilles dont le Binding
        // n'existe pas encore (conteneur réalisé après un changement
        // de chemin, template de ligne réappliqué qui a remplacé la
        // grille itemRoot...). PrepareContainer couvre le cas normal
        // ; ceci couvre les arrivées tardives. Abonnement lié à
        // l'arbre (triage run 0f2d321, VIE-16 : ListBoxCustom
        // plafonnait sur collection partagée vivante pendant que le
        // ListBox natif mourait) : StatusChanged est abonné au
        // Loaded et désabonné au Unloaded, comme les abonnements
        // INCC de la famille — aucun délégué du graphe ItemsControl
        // ne survit au retrait de l'arbre. Au Loaded,
        // RefreshItemBadges répare les pastilles des conteneurs
        // réalisés pendant le détachement (aucun en pratique : pas
        // de génération hors arbre, mais le filet reste idempotent).
        Loaded += OnLoadedAbonnerGenerateur;
        Unloaded += OnUnloadedDesabonnerGenerateur;
    }

    private bool _generateurAbonne;

    private void OnLoadedAbonnerGenerateur(object sender, RoutedEventArgs e)
    {
        if (!_generateurAbonne)
        {
            ItemContainerGenerator.StatusChanged += ItemContainerGenerator_StatusChanged;
            _generateurAbonne = true;
        }
        RefreshItemBadges(relier: true);
    }

    private void OnUnloadedDesabonnerGenerateur(object sender, RoutedEventArgs e)
    {
        if (_generateurAbonne)
        {
            ItemContainerGenerator.StatusChanged -= ItemContainerGenerator_StatusChanged;
            _generateurAbonne = false;
        }
        // SEC lot C+D (F-01) : désabonner aussi les pastilles
        // d'item réalisées. Le handler INPC capturait badge +
        // item + ce ListBox : un item VM longue vie retenait
        // le contrôle retiré (N navigations = N ListBox
        // vivants). Réabonnement au Loaded par
        // RefreshItemBadges(relier: true), déjà en place.
        try
        {
            foreach (ListBoxItem conteneur in ConteneursRealises())
            {
                Border? badge = TrouverBadgeItemSansTemplate(conteneur);
                if (badge != null) DesabonnerBadgeItem(badge);
            }
        }
        catch { /* désabonnement au mieux au détachement */ }
    }

    private void ItemContainerGenerator_StatusChanged(object? sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
        {
            RefreshItemBadges(relier: false);
            // Cache d'enfants UIA : un conteneur réalisé (Realize,
            // défilement) doit rejoindre les enfants au prochain
            // GetChildren — sans écouteur, UpdateSubtree ne rafraîchit
            // pas le cache et la chaîne d'ancêtres du panneau n'atteint
            // pas ce peer. Réinitialisation directe si le peer existe
            // déjà (jamais créé ici).
            if (_peerUiaCree)
            {
                try { FrameworkElementAutomationPeer.FromElement(this)?.ResetChildrenCache(); }
                catch { /* Cache au mieux : GetChildren recalcule. */ }
            }
        }
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // Sélecteur gardé dès le premier template (rendu
        // hostile gardé même sans DisplayMemberPath).
        // Non levant : ApplyTemplate part pendant Measure —
        // une combinaison interdite déjà refusée à la pose
        // ne doit pas relancer l'exception en non gérée
        // pendant le layout (VAL-60).
        TexteAfficheGarde.MettreAJourSelecteur(this, leverSiInterdit: false);
        _emptyText = GetTemplateChild("PART_EmptyText") as Controls.TextBlock;
        _emptyTextParent = _emptyText?.Parent as Controls.Panel;
        _emptyTextIndex = _emptyTextParent != null && _emptyText != null
            ? _emptyTextParent.Children.IndexOf(_emptyText) : -1;
        // Partie optionnelle : un template consommateur sans
        // PART_EmptyContent retombe sur EmptyText seul.
        _emptyContent = GetTemplateChild("PART_EmptyContent") as GuardedContentPresenter;
        _emptyContentParent = _emptyContent?.Parent as Controls.Panel;
        _emptyContentIndex = _emptyContentParent != null && _emptyContent != null
            ? _emptyContentParent.Children.IndexOf(_emptyContent) : -1;
        RefreshEmptyContent();
        RefreshEmptyText();

        // Badge : la pastille est créée une seule fois et ajoutée à
        // la grille racine du template (par-dessus la liste, donc
        // au-dessus en Z). Si le template est réappliqué, la grille
        // est neuve : on y remet la même pastille (WPF la détache de
        // l'ancienne grille tout seul).
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        Controls.Grid? grilleRacine = GetTemplateChild("PART_RootGrid") as Controls.Grid;
        if (grilleRacine != null && !grilleRacine.Children.Contains(_badge))
            grilleRacine.Children.Add(_badge);
        RefreshBadge();
        // Conteneurs déjà réalisés avant l'application du template :
        // leurs pastilles sont (re)liées ici.
        RefreshItemBadges(relier: true);
    }

    // La liste a changé (ajout, suppression, ItemsSource remplacé) :
    // on réévalue si le texte "vide" doit s'afficher.
    /// <summary>OnItemsChanged(NotifyCollectionChangedEventArgs).</summary>
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        // FUZZ-03 : le OnItemsChanged natif (Selector) peut
        // appeler Equals hostile (Contains sur Reset,
        // ItemGetIsSelected sur Add) pendant un changement
        // de collection = chemin Dispatcher. Pré-
        // matérialisation, base gardée, réparation par
        // référence si elle lève (changement de
        // comportement établi signalé : l'exception
        // consommateur est absorbée après réparation).
        SelectionSelectorGarde.PreparerItemsChanged(this);
        if (!SelectionSelectorGarde.TraiterItemsChangedGarde(this, e))
        {
            try
            {
                base.OnItemsChanged(e);
            }
            catch
            {
                SelectionSelectorGarde.ReparerApresSource(this);
            }
        }
        SelectionSelectorGarde.MaterialiserIndex(this);
        SelectionSelectorGarde.ReparerValeur(this);
        SelectionSelectorGarde.VerifierSelection(this);
        RefreshEmptyContent();
        RefreshEmptyText();
    }

    /// <inheritdoc/>
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        try
        {
            base.OnSelectionChanged(e);
        }
        finally
        {
            SelectionSelectorGarde.MaterialiserIndex(this);
            SelectionSelectorGarde.ReparerValeur(this);
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (SelectionSelectorGarde.GererTouche(this, e)) return;
        int avant = SelectionSelectorGarde.CapturerIndex(this);
        try
        {
            base.OnKeyDown(e);
        }
        catch
        {
            SelectionSelectorGarde.ReparerApresTouche(this, e, avant);
        }
    }

    /// <inheritdoc/>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        if (SelectionSelectorGarde.GererTexte(this, e)) return;
        int avant = SelectionSelectorGarde.CapturerIndex(this);
        try
        {
            base.OnTextInput(e);
        }
        catch
        {
            SelectionSelectorGarde.ReparerApresTexte(this, e, avant);
        }
    }

    /// <inheritdoc/>
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (SelectionSelectorGarde.GererSouris(this, e, droit: false)) return;
        base.OnPreviewMouseLeftButtonDown(e);
    }

    /// <inheritdoc/>
    protected override void OnPreviewMouseRightButtonDown(MouseButtonEventArgs e)
    {
        if (SelectionSelectorGarde.GererSouris(this, e, droit: true)) return;
        base.OnPreviewMouseRightButtonDown(e);
    }

    // Pastille d'item : chaque conteneur généré reçoit sa
    // pastille et son Binding dès sa préparation. Au recyclage
    // (virtualisation), ClearContainerForItemOverride retire le
    // Binding pour ne pas laisser la valeur de l'ancien item
    // fuiter sur le nouveau. Sélection clavier d'un item
    // focalisé par mnémonique : réplique de
    // ListBox.MakeKeyboardSelection (sources WPF) — Single :
    // sélection unique sauf Ctrl ; Multiple : aucun changement
    // de sélection (ancre seulement côté natif) ; Extended :
    // Shift = sélection d'ancre, Ctrl seul = focus sans
    // sélection, sinon sélection unique. IsSelected=true en
    // Single passe par la sélection Selector gardée (désélection
    // des autres + ancre via OnSelectionChanged natif).
    private void SurFocusClavierMnemonique(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.NewFocus is not Controls.ListBoxItem item) return;
        if (!GuardedContentPresenter.ConsommerCibleMnemonique(item)) return;
        if (!ReferenceEquals(ItemsControl.ItemsControlFromItemContainer(item), this)) return;
        try
        {
            switch (SelectionMode)
            {
                case SelectionMode.Single:
                    if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
                        item.IsSelected = true;
                    break;
                case SelectionMode.Multiple:
                    break;
                case SelectionMode.Extended:
                    if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
                        SelectionnerPlageMnemonique(item);
                    else if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
                        item.IsSelected = true;
                    break;
            }
        }
        catch { /* Sélection au mieux : le focus mnémonique reste acquis. */ }
    }

    private void SelectionnerPlageMnemonique(Controls.ListBoxItem item)
    {
        int indexItem = ItemContainerGenerator.IndexFromContainer(item);
        if (indexItem < 0) return;
        int indexAncre = SelectedIndex >= 0 ? SelectedIndex : indexItem;
        int debut = Math.Min(indexAncre, indexItem);
        int fin = Math.Max(indexAncre, indexItem);
        bool effacer = (Keyboard.Modifiers & ModifierKeys.Control) == 0;
        for (int i = 0; i < Items.Count; i++)
        {
            object? candidat = Items[i];
            bool dansPlage = i >= debut && i <= fin;
            try
            {
                if (dansPlage)
                {
                    if (ItemContainerGenerator.ContainerFromIndex(i) is Controls.ListBoxItem conteneur)
                        conteneur.IsSelected = true;
                    else if (candidat != null && !SelectedItems.Contains(candidat))
                        SelectedItems.Add(candidat);
                }
                else if (effacer && candidat != null && SelectedItems.Contains(candidat))
                {
                    SelectedItems.Remove(candidat);
                }
            }
            catch { /* Item hostile : plage au mieux, jamais de throw au focus. */ }
        }
    }

    /// <summary>PrepareContainerForItemOverride(DependencyObject, object).</summary>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        // UIA-11 : au Realize, un conteneur est mesuré avec le
        // template ListBoxItem par défaut et un ContentPresenter nu
        // (sélecteur null) alors que PrepareContentControl vient de
        // poser Content=item hostile — ApplyItemContainer- Style n'a
        // pas posé le style librairie sur ce conteneur (compteurs
        // présentateur gardé à zéro défaut, aucune frame Grid dans
        // la pile). La branche exacte n'est pas nommée : le piège
        // ci-dessous enregistre l'état laissé par
        // ApplyItemContainerStyle sur tout item hostile, et la
        // ceinture réapplique le style en vigueur — le présentateur
        // gardé substitue le DefaultTemplate sans condition, donc
        // aucun conteneur préparé ne peut plus mesurer un item
        // hostile en présentateur nu. ItemContainerStyle null
        // (sélecteur consommateur seul) : aucun toucher, parité
        // native.
        if (element is ListBoxItem conteneurDiag
            && item != null && item.GetType().Name.Contains("Hostile"))
        {
            GuardedContentPresenter.DiagPreparationHostile =
                "styleLibrairie=" + ReferenceEquals(conteneurDiag.Style, ItemContainerStyle)
                + " styleLocal=" + (conteneurDiag.ReadLocalValue(FrameworkElement.StyleProperty) != DependencyProperty.UnsetValue)
                + " icsNull=" + (ItemContainerStyle == null)
                + " its=" + (ItemTemplateSelector?.GetType().Name ?? "null")
                + " selecteur=" + (conteneurDiag.ContentTemplateSelector?.GetType().Name ?? "null")
                + " contenu=" + (conteneurDiag.Content?.GetType().Name ?? "null");
        }
        if (element is ListBoxItem conteneurStyle
            && ItemContainerStyle != null
            && !ReferenceEquals(conteneurStyle.Style, ItemContainerStyle))
        {
            try { conteneurStyle.Style = ItemContainerStyle; }
            catch { /* Style au mieux : le template par défaut reste. */ }
        }
        // R-03 : le LayoutUpdated natif (AdjustNewContainers
        // → EqualsEx hostile) est retiré, refresh gardé armé.
        SelectionSelectorGarde.ApresPreparationConteneur(this);
        if (element is ListBoxItem conteneur)
        {
            if (TrouverBadgeItem(conteneur, creer: CheminBadgeNormalise() != null) is Border badge)
            {
                LierBadgeItem(badge, item);
            }
            else if (CheminBadgeNormalise() != null)
            {
                // Filet : le template de ligne n'était pas encore instancié
                // à la préparation (itemRoot introuvable), donc aucune
                // pastille n'a pu naître. Loaded garantit un conteneur
                // connecté et mesuré : on relance alors la création +
                // liaison des pastilles.
                conteneur.Loaded -= ConteneurChargePastilles;
                conteneur.Loaded += ConteneurChargePastilles;
            }
        }
    }

    private void ConteneurChargePastilles(object sender, RoutedEventArgs e)
    {
        if (sender is ListBoxItem conteneur)
            conteneur.Loaded -= ConteneurChargePastilles;
        RefreshItemBadges(relier: true);
    }

    /// <summary>ClearContainerForItemOverride(DependencyObject, object).</summary>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        // Marche visuelle sans ApplyTemplate : au recyclage
        // le conteneur peut déjà être détaché, et la pastille
        // n'existe que si le template a été appliqué.
        if (element is ListBoxItem conteneur &&
            TrouverBadgeItemSansTemplate(conteneur) is Border badge)
        {
            BindingOperations.ClearBinding(badge, ItemBadgeTextInternalProperty);
            DesabonnerBadgeItem(badge);
            AppliquerBadgeItem(badge, null);
        }
        // R-03 : DataContext null en entrée directe avant la
        // pose DisconnectedItem du générateur (Equals hostile).
        SelectionSelectorGarde.AvantNettoyageConteneur(element);
        base.ClearContainerForItemOverride(element, item);
    }

    private void RefreshEmptyText()
    {
        if (_emptyText == null) return;
        // VAL-62 bloc 16 : parité native rompue par un TextBlock
        // vide en trop côté gardé — c'était PART_EmptyText, présent
        // (Collapsed) dans l'arbre même avec des items, compté par
        // les sondes de rendu là où le ListBox natif n'a aucun
        // placeholder. Détaché de l'arbre dès qu'il y a des items,
        // remis à sa place quand la liste redevient vide : la
        // fonctionnalité texte-vide est inchangée.
        if (Items.Count > 0)
        {
            // L4D-01 : détaché mais Visibility restait Visible (état de
            // la liste vide) — le part reste lisible par
            // GetTemplateChild.
            _emptyText.Visibility = Visibility.Collapsed;
            if (_emptyText.Parent is Controls.Panel parent)
            {
                _emptyTextParent = parent;
                _emptyTextIndex = parent.Children.IndexOf(_emptyText);
                parent.Children.Remove(_emptyText);
            }
            return;
        }
        if (_emptyText.Parent == null && _emptyTextParent != null)
        {
            int index = _emptyTextIndex >= 0 && _emptyTextIndex <= _emptyTextParent.Children.Count
                ? _emptyTextIndex : _emptyTextParent.Children.Count;
            _emptyTextParent.Children.Insert(index, _emptyText);
        }
        // Précédence (v61) : EmptyContent non null gagne —
        // le texte ne s'affiche que sans contenu riche.
        _emptyText.Visibility = EmptyContent == null && !string.IsNullOrEmpty(EmptyText)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    // État vide riche (EmptyContent, v61) : même cycle de
    // vie que RefreshEmptyText (présentateur détaché dès
    // qu'il y a des items — parité VAL-62 : aucun
    // placeholder dans l'arbre quand la liste a des items,
    // les sondes de rendu face au ListBox natif comptent
    // les éléments). Le contenu est préparé sous garde
    // (PreparerContenuVide) : aucun code consommateur ne
    // roule au layout ni dans l'UIA.
    private void RefreshEmptyContent()
    {
        if (_emptyContent == null) return;
        bool afficheAvant = PresentateurVideAffiche != null;
        object? contenu = EmptyContent;
        if (contenu == null)
        {
            LibererPresentateurVide();
            InvaliderPeerVideSiChange(afficheAvant);
            return;
        }
        (object? pose, DataTemplate? template, bool accepte) = PreparerContenuVide(contenu);
        if (!accepte)
        {
            LibererPresentateurVide();
            InvaliderPeerVideSiChange(afficheAvant);
            return;
        }
        try
        {
            if (!ReferenceEquals(_emptyContent.Content, pose))
                _emptyContent.Content = pose;
            if (!ReferenceEquals(_emptyContent.ContentTemplate, template))
                _emptyContent.ContentTemplate = template;
        }
        catch
        {
            // Pose refusée par le présentateur (contenu déjà
            // parenté malgré la garde, template qui lève à la
            // pose) : échec fermé, rien ne s'affiche.
            LibererPresentateurVide();
            InvaliderPeerVideSiChange(afficheAvant);
            return;
        }
        if (Items.Count > 0)
        {
            // Détaché, pas libéré : le contenu consommateur
            // reste adopté par le présentateur et réapparaît
            // quand la liste redevient vide.
            DetacherPresentateurVide();
            InvaliderPeerVideSiChange(afficheAvant);
            return;
        }
        if (_emptyContent.Parent == null && _emptyContentParent != null)
        {
            int index = _emptyContentIndex >= 0 && _emptyContentIndex <= _emptyContentParent.Children.Count
                ? _emptyContentIndex : _emptyContentParent.Children.Count;
            _emptyContentParent.Children.Insert(index, _emptyContent);
        }
        _emptyContent.Visibility = Visibility.Visible;
        InvaliderPeerVideSiChange(afficheAvant);
    }

    private void DetacherPresentateurVide()
    {
        if (_emptyContent == null) return;
        _emptyContent.Visibility = Visibility.Collapsed;
        if (_emptyContent.Parent is Controls.Panel parent)
        {
            _emptyContentParent = parent;
            _emptyContentIndex = parent.Children.IndexOf(_emptyContent);
            parent.Children.Remove(_emptyContent);
        }
    }

    private void LibererPresentateurVide()
    {
        if (_emptyContent == null) return;
        // Libère le contenu consommateur (EmptyContent null
        // ou refusé) : l'élément redevient parentable
        // ailleurs par l'app.
        try { _emptyContent.Content = null; } catch { /* libération au mieux */ }
        try { _emptyContent.ContentTemplate = null; } catch { /* idem */ }
        DetacherPresentateurVide();
    }

    // Les enfants UIA de la liste changent quand l'état vide
    // riche apparaît/disparaît (bouton de l'état vide) :
    // invalider le peer existant (jamais créé ici).
    private void InvaliderPeerVideSiChange(bool afficheAvant)
    {
        if ((PresentateurVideAffiche != null) == afficheAvant) return;
        try { FrameworkElementAutomationPeer.FromElement(this)?.InvalidatePeer(); }
        catch { /* invalidation UIA au mieux */ }
    }

    // Prépare le contenu à poser sur le présentateur, sous
    // garde. Rend (contenu à poser, template à poser,
    // accepté). Refusé (cycle d'arbre, déjà parenté) =
    // rien ne s'affiche. Thread étranger = texte gardé à
    // la place. Objet de données sans template = texte
    // gardé borné (aucun ToString consommateur au layout).
    private (object? Pose, DataTemplate? Template, bool Accepte) PreparerContenuVide(object contenu)
    {
        if (contenu is string texte)
            return (BornerTexteVide(texte), null, true);
        if (contenu is FrameworkElement || contenu is FrameworkContentElement)
        {
            var element = (DependencyObject)contenu;
            // Thread étranger : jamais parenté (VerifyAccess
            // au Measure) — texte gardé à la place, comme les
            // conteneurs étrangers des items.
            if (element is System.Windows.Threading.DispatcherObject objet
                && FreezableHelper.EstEtranger(objet))
                return (TexteVideGarde(contenu), null, true);
            if (ContenuVideRefuse(element))
                return (null, null, false);
            return (contenu, EmptyContentTemplate, true);
        }
        if (EmptyContentTemplate != null)
            return (contenu, EmptyContentTemplate, true);
        // Template implicite du type exact (parité
        // ContentPresenter natif) : posé explicitement, le
        // présentateur gardé l'applique sous garde.
        try
        {
            if (TryFindResource(new DataTemplateKey(contenu.GetType())) is DataTemplate implicite)
                return (contenu, implicite, true);
        }
        catch { /* recherche de ressource au mieux : texte gardé ci-dessous */ }
        return (TexteVideGarde(contenu), null, true);
    }

    // Texte gardé borné : résolution gardée partagée
    // (ToString qui lève = texte vide), bornée avant
    // mesure (MaxLongueurTexteVide, troncature sûre pour
    // les paires de substitution).
    private static string TexteVideGarde(object contenu)
        => BornerTexteVide(ComboBoxCustom.ResoudreTexteAffiche(contenu, null));

    private static string BornerTexteVide(string texte)
    {
        if (texte.Length <= BornesSecurite.MaxLongueurTexteVide) return texte;
        int borne = BornesSecurite.MaxLongueurTexteVide;
        if (char.IsHighSurrogate(texte[borne - 1])) borne--;
        return texte.Substring(0, borne);
    }

    // Cycle d'arbre refusé : la liste elle-même, un de ses
    // ancêtres, un élément déjà dans son arbre, ou un
    // élément déjà parenté ailleurs (le présentateur ne
    // vole pas un élément à son parent). Le contenu déjà
    // posé sur notre présentateur (re-rafraîchissement)
    // est accepté tel quel.
    private bool ContenuVideRefuse(DependencyObject contenu)
    {
        if (ReferenceEquals(contenu, this)) return true;
        if (_emptyContent != null && ReferenceEquals(_emptyContent.Content, contenu)) return false;
        if (ReferenceEquals(contenu, _emptyContent)) return true;
        if (EstAncetreDe(contenu, this)) return true;
        if (EstAncetreDe(this, contenu)) return true;
        return ParentDe(contenu) != null;
    }

    private static DependencyObject? ParentDe(DependencyObject noeud)
        => noeud is Visual visuel
            ? VisualTreeHelper.GetParent(visuel) ?? LogicalTreeHelper.GetParent(noeud)
            : LogicalTreeHelper.GetParent(noeud);

    private static bool EstAncetreDe(DependencyObject ancetre, DependencyObject noeud)
    {
        DependencyObject? courant = ParentDe(noeud);
        int profondeur = 0;
        while (courant != null && profondeur++ < 512)
        {
            if (ReferenceEquals(courant, ancetre)) return true;
            courant = ParentDe(courant);
        }
        return false;
    }


    #endregion

    #region Badge et molette (nouveau v38)

    // Pastille (Badge) : contenu + position pilotés par les 4
    // propriétés Badge*, rendu factorisé dans BadgeHelper. Null
    // guard (RA6.1) : les callbacks des DPs peuvent se déclencher
    // avant OnApplyTemplate, quand _badge n'existe pas encore.
    private void RefreshBadge()
    {
        // Les pastilles d'item partagent pinceaux et coin avec celle
        // du contrôle : même rafraîchissement. (Avant le null check
        // : les lignes peuvent exister avant la pastille du
        // contrôle, et RefreshItemBadges sans conteneur réalisé ne
        // fait rien.)
        RefreshItemBadges(relier: false);
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
        // VAL-62 bloc 16 : la pastille du contrôle (Border +
        // TextBlock vide, Collapsed) restait dans l'arbre et
        // comptait comme entrée texte vide face au ListBox natif
        // (aucune pastille). Même traitement que PART_EmptyText :
        // détacher quand aucun texte de pastille, remettre à sa
        // place quand le texte revient.
        if (string.IsNullOrEmpty(BadgeText))
        {
            if (_badge.Parent is Controls.Panel parentBadge)
            {
                _badgeParent = parentBadge;
                _badgeIndex = parentBadge.Children.IndexOf(_badge);
                parentBadge.Children.Remove(_badge);
            }
        }
        else if (_badge.Parent == null && _badgeParent != null)
        {
            int index = _badgeIndex >= 0 && _badgeIndex <= _badgeParent.Children.Count
                ? _badgeIndex : _badgeParent.Children.Count;
            _badgeParent.Children.Insert(index, _badge);
        }
    }

    #endregion

    #region Badge par item (nouveau v56)

    // Marqueur posé dans Tag des pastilles d'item : distingue une
    // pastille d'item (créée par ce contrôle) d'un autre Border
    // qui traînerait dans la grille de la ligne.
    private static readonly object MarqueurBadgeItem = new();

    // Propriété attachée INTERNE : le Binding de l'item y dépose
    // la valeur du chemin ItemBadgeTextPath, et le callback la
    // traduit en pastille via BadgeHelper.UpdateBadge — qui pose
    // lui-même TextBlock.Text, donc on ne peut pas binder
    // TextBlock.Text directement (UpdateBadge écraserait le
    // Binding). Le Binding a l'ITEM pour Source explicite (v58,
    // comme DisplayMemberPath) : avant, il lisait le DataContext
    // hérité de la ligne, et la première évaluation pouvait se
    // perdre (conteneur pas encore connecté à l'arbre, callback
    // incapable de retrouver la liste par remontée visuelle) —
    // pastilles absentes ou figées, « marche vraiment mal ».
    // Avec Source = item, le Binding suit INotifyPropertyChanged
    // de l'item et des objets intermédiaires du chemin, et le
    // recyclage repose un Binding neuf sur le nouvel item.
    private static readonly DependencyProperty ItemBadgeTextInternalProperty =
        DependencyProperty.RegisterAttached(
            "ItemBadgeTextInternal",
            typeof(object),
            typeof(ListBoxCustom),
            new PropertyMetadata(null, OnItemBadgeTextInternalChanged));

    // Propriétaire de la pastille : la ListBoxCustom qui l'a
    // créée, posée à la liaison. Le callback la lit directement
    // au lieu de remonter l'arbre visuel — la remontée échoue
    // tant que le conteneur n'est pas connecté, exactement au
    // moment où la première valeur arrive.
    private static readonly DependencyProperty ItemBadgeOwnerProperty =
        DependencyProperty.RegisterAttached(
            "ItemBadgeOwner",
            typeof(ListBoxCustom),
            typeof(ListBoxCustom),
            new PropertyMetadata(null));

    private static void OnItemBadgeTextInternalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Border badge) return;
        ListBoxCustom? list = badge.GetValue(ItemBadgeOwnerProperty) as ListBoxCustom
            ?? TrouverListBox(badge);
        list?.AppliquerBadgeItem(badge, e.NewValue);
    }

    // Chemin effectif : null quand ItemBadgeTextPath est null,
    // vide ou fait d'espaces (un champ vidé dans le générateur
    // pose "" — avant la v58, "" créait un Binding sur l'item
    // entier et chaque pastille montrait le ToString de l'item).
    private string? CheminBadgeNormalise()
    {
        if (string.IsNullOrWhiteSpace(ItemBadgeTextPath)) return null;
        string chemin = ItemBadgeTextPath.Trim();
        // CheminValide (fuzz équipe 4) : un chemin géant (1M de
        // caractères, 64 segments) était parsé en PropertyPath
        // par conteneur et résolu en O(segments) — même borne
        // que les chemins d'affichage des contrôles frères.
        return BornesSecurite.CheminValide(chemin) ? chemin : null;
    }

    // Résolution directe d'un chemin sur un item : sert de filet
    // quand le Binding n'a pas encore produit de valeur
    // (première évaluation en attente) et de preuve testable en
    // console. Retourne faux (valeur null) pour : source null,
    // chemin vide, propriété absente, index hors bornes, clé
    // absente, intermédiaire null, getter ou indexeur qui lève
    // une exception — jamais de crash, la pastille reste cachée.
    // Chemins : "Nom", "Badge.Texte", "Membres[0].Nom",
    // "Compteurs[\"nonLus\"]", "[0].Nom" (source liste), ".".
    internal static bool EssayerResoudreValeurBadge(object? source, string? chemin, out object? valeur)
    {
        valeur = null;
        if (source == null) return false;
        if (string.IsNullOrWhiteSpace(chemin)) return false;
        string p = chemin.Trim();
        if (!BornesSecurite.CheminValide(p)) return false;
        if (p == ".")
        {
            valeur = source;
            return true;
        }
        object? courant = source;
        int i = 0;
        while (i < p.Length)
        {
            if (courant == null) return false;
            if (p[i] == '.')
            {
                // '.' final ou doublé (audit exhaustif
                // 2026-12-05) : le Binding WPF refuse ces chemins
                // — la résolution directe ne doit pas réussir là
                // où le Binding échoue, sinon la pastille
                // s'affiche par le filet mais ne suit jamais
                // INPC. Après un '.', il faut un nom ou '['.
                if (i + 1 >= p.Length || p[i + 1] == '.') return false;
                i++;
                continue;
            }
            if (p[i] == '[')
            {
                int j = p.IndexOf(']', i);
                if (j < 0) return false;
                object cle = AnalyserCleBadge(p.Substring(i + 1, j - i - 1));
                courant = ResoudreIndexBadge(courant, cle, out bool okIndex);
                if (!okIndex) return false;
                i = j + 1;
                continue;
            }
            int debut = i;
            while (i < p.Length && p[i] != '.' && p[i] != '[') i++;
            string nom = p.Substring(debut, i - debut).Trim();
            if (nom.Length == 0) return false;
            courant = ResoudreProprieteBadge(courant, nom, out bool okProp);
            if (!okProp) return false;
        }
        valeur = courant;
        return true;
    }

    private static object AnalyserCleBadge(string brut)
    {
        string cle = brut.Trim();
        if (cle.Length >= 2
            && ((cle[0] == '\'' && cle[cle.Length - 1] == '\'')
                || (cle[0] == '"' && cle[cle.Length - 1] == '"')))
            return cle.Substring(1, cle.Length - 2);
        if (int.TryParse(cle, out int nombre)) return nombre;
        return cle;
    }

    // Cache des propriétés de badge par (type, nom) :
    // GetProperty à chaque résolution coûtait une recherche par
    // réflexion par pastille et par rafraîchissement. Absences
    // cachées aussi (null). Purge au seuil partagé
    // (BornesSecurite.PurgerSiPlein).
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesBadge = new();

    private static object? ResoudreProprieteBadge(object courant, string nom, out bool ok)
    {
        ok = false;
        try
        {
            Type type = courant.GetType();
            if (!_cacheProprietesBadge.TryGetValue((type, nom), out PropertyInfo? prop))
            {
                prop = ChercherProprieteBadge(type, nom);
                BornesSecurite.PurgerSiPlein(_cacheProprietesBadge, BornesSecurite.SeuilPurgeCacheChemin);
                _cacheProprietesBadge[(type, nom)] = prop;
            }
            if (prop != null)
            {
                ok = true;
                return prop.GetValue(courant);
            }
            // Repli dictionnaire : "Nom" sur un IDictionary lit la clé.
            if (courant is IDictionary dictionnaire && dictionnaire.Contains(nom))
            {
                ok = true;
                return dictionnaire[nom];
            }
            return null;
        }
        catch
        {
            // Getter qui lève : résolution refusée, pastille
            // cachée, pas de crash.
            ok = false;
            return null;
        }
    }

    private static PropertyInfo? ChercherProprieteBadge(Type type, string nom)
    {
        try
        {
            PropertyInfo? prop = type.GetProperty(nom, BindingFlags.Public | BindingFlags.Instance);
            return prop != null && prop.CanRead && prop.GetIndexParameters().Length == 0 ? prop : null;
        }
        catch (AmbiguousMatchException)
        {
            // Masquage (new) : GetProperty lève. Repli (audit
            // exhaustif 2026-12-05, parité ComboBoxCustom) : la
            // propriété lisible non-indexeur du type le plus
            // dérivé, au lieu de refuser la résolution.
            PropertyInfo? meilleure = null;
            foreach (PropertyInfo candidate in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (candidate.Name != nom || !candidate.CanRead || candidate.GetIndexParameters().Length != 0) continue;
                if (meilleure == null
                    || (candidate.DeclaringType != null && meilleure.DeclaringType != null
                        && meilleure.DeclaringType.IsAssignableFrom(candidate.DeclaringType)))
                {
                    meilleure = candidate;
                }
            }
            return meilleure;
        }
    }

    private static object? ResoudreIndexBadge(object courant, object cle, out bool ok)
    {
        ok = false;
        try
        {
            if (courant is IList liste && cle is int index)
            {
                if (index < 0 || index >= liste.Count) return null;
                ok = true;
                return liste[index];
            }
            if (courant is IDictionary dictionnaire)
            {
                if (!dictionnaire.Contains(cle)) return null;
                ok = true;
                return dictionnaire[cle];
            }
            foreach (PropertyInfo prop in courant.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                ParameterInfo[] parametres = prop.GetIndexParameters();
                if (parametres.Length != 1 || !prop.CanRead) continue;
                object? argument = ConvertirCleBadge(cle, parametres[0].ParameterType, out bool convertible);
                if (!convertible) continue;
                try
                {
                    object? resultat = prop.GetValue(courant, new[] { argument });
                    ok = true;
                    return resultat;
                }
                catch
                {
                    // Indexeur qui lève (hors bornes, clé absente) :
                    // on essaie le suivant, sinon résolution refusée.
                }
            }
            return null;
        }
        catch
        {
            ok = false;
            return null;
        }
    }

    private static object? ConvertirCleBadge(object cle, Type typeCible, out bool convertible)
    {
        convertible = false;
        if (typeCible == typeof(object) || typeCible.IsInstanceOfType(cle))
        {
            convertible = true;
            return cle;
        }
        if (typeCible == typeof(string))
        {
            // Garde locale (audit 2026-12-05) : l'appelant
            // (ResoudreIndexBadge) enveloppe déjà tout son corps
            // dans un try/catch et la clé vient d'AnalyserCleBadge
            // (chaîne ou int boxé, ToString sûrs) — la garde rend
            // la fonction sûre par elle-même, sans dépendre de
            // l'appelant.
            try
            {
                string? texteCle = cle.ToString();
                convertible = texteCle != null;
                return texteCle;
            }
            catch
            {
                convertible = false;
                return null;
            }
        }
        if (typeCible == typeof(int) && cle is string texte && int.TryParse(texte, out int nombre))
        {
            convertible = true;
            return nombre;
        }
        if (typeCible == typeof(long) && cle is int petit)
        {
            convertible = true;
            return (long)petit;
        }
        return null;
    }

    // Valeur lue -> texte de pastille : null = pas de pastille,
    // chaîne telle quelle, sinon ToString (un compteur int
    // s'affiche tel quel). Un ToString qui lève donne null
    // (pastille cachée) au lieu de planter dans le callback.
    internal static string? ConvertirValeurBadge(object? valeur)
    {
        try
        {
            return valeur switch
            {
                null => null,
                string s => s,
                _ => valeur.ToString()
            };
        }
        catch
        {
            return null;
        }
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
        string? texte = ReferenceEquals(valeur, DependencyProperty.UnsetValue)
            ? null
            : ConvertirValeurBadge(valeur);
        // Ancien statut annoncé, lu sur la pastille AVANT réécriture
        // : la levée ci-dessous compare l'annonce d'avant et
        // d'après, quelle que soit la voie qui a produit la nouvelle
        // valeur (callback du Binding, résolution directe de
        // LierBadgeItem, RefreshItemBadges).
        string? ancienTexte = TexteAfficheBadgeItem(badge);
        BadgeHelper.UpdateBadge(badge, texte, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(badge, BadgePosition);
        LeverChangementStatutBadgeItem(badge, ancienTexte, texte);
    }

    // Texte actuellement affiché par une pastille d'item :
    // null si masquée, "" en mode point, sinon le texte du
    // TextBlock (déjà plafonné à l'affichage). Lecture
    // gardée : une pastille reconstruite à la main rend
    // null (la levée qui suit peut alors émettre un
    // événement de trop, sans conséquence : le client
    // relit la valeur juste).
    private static string? TexteAfficheBadgeItem(Border badge)
    {
        try
        {
            if (badge.Visibility != Visibility.Visible) return null;
            if (badge.Child is Controls.TextBlock tb && tb.Visibility == Visibility.Visible)
                return tb.Text;
            return "";
        }
        catch { return null; }
    }

    // Lève le PropertyChanged ItemStatus du peer d'item quand sa
    // pastille change : peer déjà matérialisé seulement
    // (PeerParReference, sans hachage ni Equals de l'item) — un
    // item jamais interrogé par un client n'a rien à notifier,
    // sa première lecture donnera le statut courant. Le statut
    // posé sur le conteneur gagne, comme à la lecture
    // (StatutBadge) : badge changé sous un statut posé = aucun
    // événement.
    private void LeverChangementStatutBadgeItem(Border badge, string? ancienTexte, string? nouveauTexte)
    {
        try
        {
            if (TrouverConteneurBadgeItem(badge) is not ListBoxItem conteneur) return;
            object? item = ItemContainerGenerator.ItemFromContainer(conteneur);
            if (item == null || ReferenceEquals(item, DependencyProperty.UnsetValue)) return;
            string? pose = null;
            try { pose = AutomationProperties.GetItemStatus(conteneur); }
            catch { /* pose illisible : le badge décide */ }
            string ancien = UiaHelper.StatutBadge(this, ancienTexte, pose);
            string nouveau = UiaHelper.StatutBadge(this, nouveauTexte, pose);
            if (string.Equals(ancien, nouveau, StringComparison.Ordinal)) return;
            if (FrameworkElementAutomationPeer.FromElement(this) is ListBoxCustomAutomationPeer peerListe)
                peerListe.LeverChangementStatutBadgeItem(item, ancien, nouveau);
        }
        catch
        {
            // Notification au mieux : le statut reste lisible
            // par le peer d'item à la prochaine lecture.
        }
    }

    // Le conteneur ListBoxItem d'une pastille d'item :
    // remontée visuelle gardée (même patron que
    // TrouverListBox — VisualTreeHelper exige un Visual,
    // repli LogicalTreeHelper).
    private static ListBoxItem? TrouverConteneurBadgeItem(DependencyObject depart)
    {
        DependencyObject? courant = depart;
        while (courant != null)
        {
            if (courant is ListBoxItem conteneur) return conteneur;
            courant = courant is Visual
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    /// <summary>
    /// Texte de la pastille d'un item, pour son ItemStatus
    /// UIA : null = pas de pastille (aucun
    /// chemin, valeur null, résolution refusée), "" = point,
    /// sinon le texte. Lit d'abord la valeur déjà déposée
    /// par le Binding sur la pastille du conteneur réalisé
    /// (aucun code consommateur exécuté) ; si le Binding
    /// n'a rien livré, résolution directe gardée — le même
    /// filet que l'affichage (LierBadgeItem), pour annoncer
    /// exactement ce qui est montré, items non réalisés
    /// compris. Jamais de levée.
    /// </summary>
    internal string? TexteBadgeItemUIA(object? item)
    {
        try
        {
            string? chemin = CheminBadgeNormalise();
            if (chemin == null || item == null) return null;
            if (UiaHelper.ConteneurParBalayage(this, item) is ListBoxItem conteneur
                && TrouverBadgeItemSansTemplate(conteneur) is Border badge)
            {
                object? valeur = badge.GetValue(ItemBadgeTextInternalProperty);
                if (valeur != null && !ReferenceEquals(valeur, DependencyProperty.UnsetValue))
                    return ConvertirValeurBadge(valeur);
            }
            return EssayerResoudreValeurBadge(item, chemin, out object? resolue)
                ? ConvertirValeurBadge(resolue)
                : null;
        }
        catch { return null; }
    }

    // Pastille d'item d'un conteneur réalisé, SANS
    // ApplyTemplate (lecture UIA : ne jamais instancier un
    // template consommateur pendant une lecture de peer) :
    // marche visuelle bornée au sous-arbre du conteneur,
    // marqueur Tag comme TrouverBadgeItem. Marche gardée
    // branche par branche (VisualTreeHelper exige des
    // Visual).
    private static Border? TrouverBadgeItemSansTemplate(ListBoxItem conteneur)
    {
        var pile = new Stack<DependencyObject>();
        pile.Push(conteneur);
        while (pile.Count > 0)
        {
            DependencyObject noeud = pile.Pop();
            if (noeud is Border b && ReferenceEquals(b.Tag, MarqueurBadgeItem)) return b;
            try
            {
                int enfants = VisualTreeHelper.GetChildrenCount(noeud);
                for (int i = enfants - 1; i >= 0; i--) pile.Push(VisualTreeHelper.GetChild(noeud, i));
            }
            catch
            {
                // Branche non visuelle : arrêtée, les autres
                // continuent.
            }
        }
        return null;
    }

    // La grille « itemRoot » du template de ligne, retrouvée par
    // marche visuelle : même grille que l'ancien FindName sur le
    // template du conteneur, sans dépendre du namescope du
    // template. Marche protégée : VisualTreeHelper exige des
    // Visual (leçon v54) — un enfant non-Visual arrête sa
    // branche, jamais de crash. Profondeur bornée par celle du
    // template de ligne (quelques niveaux).
    private static Grid? TrouverItemRoot(DependencyObject racine)
    {
        // v59 round 4 (L4D-02/VAL-38) : le template de ligne est
        // construit par FrameworkElementFactory — son Name ne pose
        // que le nom de namescope (_childName, machinery des
        // child-index), jamais la propriété Name de l'élément
        // instancié (sources WPF : InstantiateTree ne pose pas
        // NameProperty). La marche par Name ci-dessous ne trouvait
        // donc jamais itemRoot et les pastilles d'item n'étaient
        // jamais créées. FindName (namescope du template) est le
        // chemin fiable ; la marche reste en repli pour un
        // template consommateur qui nommerait sa racine en XAML.
        if (racine is Controls.ListBoxItem conteneur
            && conteneur.Template?.FindName("itemRoot", conteneur) is Grid nommee)
        {
            return nommee;
        }
        if (racine is not Visual visuel) return null;
        int enfants = VisualTreeHelper.GetChildrenCount(visuel);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(visuel, i);
            if (enfant is Grid grille && grille.Name == "itemRoot") return grille;
            if (TrouverItemRoot(enfant) is Grid trouvee) return trouvee;
        }
        return null;
    }

    // Trouve (et crée au besoin) la pastille d'une ligne : elle
    // vit dans la grille « itemRoot » du template de ligne, en
    // surimpression sur le Border de la ligne. Template absent
    // ou ItemContainerStyle remplacé par l'application (pas de
    // grille itemRoot) : null — pas de pastille d'item, sans
    // planter (documenté sur ItemBadgeTextPath).
    private Border? TrouverBadgeItem(ListBoxItem conteneur, bool creer)
    {
        // Pas d'ApplyTemplate sur un conteneur détaché
        // (Data Error 4, run 97c6278) : PrepareContainerForItem
        // tourne avant l'insertion au panneau (générateur),
        // et le conteneur du RecyclableWrapper natif ne
        // rejoint jamais l'arbre — instancier le template de
        // ligne hors arbre faisait évaluer ses bindings sans
        // ancêtre. Le natif n'applique le template qu'au
        // Measure, dans l'arbre ; on fait pareil : grille
        // introuvable + conteneur non connecté = null, et le
        // filet Loaded de PrepareContainerForItemOverride
        // crée la pastille à la connexion.
        Grid? grille = TrouverItemRoot(conteneur);
        if (grille == null)
        {
            bool connecte = conteneur.IsLoaded;
            if (!connecte)
            {
                try { connecte = VisualTreeHelper.GetParent(conteneur) != null; }
                catch { connecte = false; }
            }
            if (!connecte) return null;
            conteneur.ApplyTemplate();
            grille = TrouverItemRoot(conteneur);
            if (grille == null) return null;
        }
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

    // (Re)pose le Binding de la pastille : Source = l'item de la
    // ligne, chemin normalisé. Chemin null : Binding retiré et
    // pastille masquée (elle reste dans la grille, prête à
    // resservir si un chemin est reposé). Après SetBinding, on
    // applique tout de suite la valeur lue ; si le Binding n'a
    // pas encore évalué (UnsetValue : conteneur pas encore
    // connecté), on résout le chemin directement sur l'item — la
    // pastille est juste dès le premier affichage, et le
    // callback prend le relais dès que le Binding évalue. État
    // d'abonnement INPC d'une pastille d'item (VAL-62, T2) :
    // remplace le Binding PropertyPath sur l'item, dont
    // l'activation énumérait les items IDictionary hostiles
    // pendant le Measure. Résolution directe gardée +
    // re-résolution du chemin entier à chaque PropertyChanged de
    // la racine (un intermédiaire remplacé notifie sa racine ;
    // un intermédiaire muté sans notification racine n'est plus
    // suivi — résidu documenté, le Binding natif le suivait).
    private sealed class EtatBadgeItem
    {
        public INotifyPropertyChanged? Source;
        public object? Item;
        public string? Chemin;
        public EventHandler<System.ComponentModel.PropertyChangedEventArgs>? Handler;
        public int RenvoiEnAttente;
    }

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Border, EtatBadgeItem>
        _etatsBadgeItem = new();

    private void AbonnerBadgeItem(Border badge, object? item, string chemin)
    {
        DesabonnerBadgeItem(badge);
        if (item is not INotifyPropertyChanged source) return;
        if (!_etatsBadgeItem.TryGetValue(badge, out EtatBadgeItem? etat))
        {
            etat = new EtatBadgeItem();
            _etatsBadgeItem.Add(badge, etat);
        }
        etat.Item = item;
        etat.Chemin = chemin;
        etat.Handler = (_, _) =>
        {
            // THR-06 : PropertyChanged émis en arrière-plan
            // appliquait la pastille hors thread (VerifyAccess
            // avalé, pastille périmée en silence). Renvoi
            // coalescé sur le thread UI.
            if (!Dispatcher.CheckAccess())
            {
                if (System.Threading.Interlocked.Exchange(
                        ref etat.RenvoiEnAttente, 1) != 0) return;
                try
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        System.Threading.Interlocked.Exchange(
                            ref etat.RenvoiEnAttente, 0);
                        // Source désabonnée entre-temps (recyclage/
                        // Unloaded) : ne pas réappliquer un item périmé.
                        if (etat.Source == null) return;
                        try
                        {
                            object? v = EssayerResoudreValeurBadge(
                                etat.Item, etat.Chemin, out object? r) ? r : null;
                            AppliquerBadgeItem(badge, v);
                        }
                        catch { /* pastille inchangée */ }
                    }));
                }
                catch
                {
                    System.Threading.Interlocked.Exchange(
                        ref etat.RenvoiEnAttente, 0);
                }
                return;
            }
            try
            {
                object? valeur = EssayerResoudreValeurBadge(
                    etat.Item, etat.Chemin, out object? resolue) ? resolue : null;
                AppliquerBadgeItem(badge, valeur);
            }
            catch { /* Re-résolution gardée : pastille inchangée. */ }
        };
        try
        {
            // F-01 : abonnement FAIBLE (PropertyChangedEventManager,
            // cohérent RA5.8) — l'item longue vie ne retient
            // plus la pastille ni ce ListBox, même si un
            // Unloaded est manqué. Le désabonnement au Unloaded
            // ci-dessus reste en ceinture.
            System.ComponentModel.PropertyChangedEventManager.AddHandler(
                source, etat.Handler, string.Empty);
            etat.Source = source;
        }
        catch
        {
            // add INPC hostile : pas d'abonnement, la valeur
            // initiale ci-dessous reste affichée.
            etat.Source = null;
            try
            {
                System.ComponentModel.PropertyChangedEventManager.RemoveHandler(
                    source, etat.Handler, string.Empty);
            }
            catch { /* nettoyage hostile ignoré */ }
        }
    }

    private void DesabonnerBadgeItem(Border badge)
    {
        try
        {
            if (_etatsBadgeItem.TryGetValue(badge, out EtatBadgeItem? etat)
                && etat.Source != null && etat.Handler != null)
            {
                try
                {
                    System.ComponentModel.PropertyChangedEventManager.RemoveHandler(
                        etat.Source, etat.Handler, string.Empty);
                }
                catch { /* remove hostile : abandonné (faible) */ }
                etat.Source = null;
            }
        }
        catch { /* Désabonnement au mieux. */ }
    }

    private void LierBadgeItem(Border badge, object? item)
    {
        badge.SetValue(ItemBadgeOwnerProperty, this);
        BindingOperations.ClearBinding(badge, ItemBadgeTextInternalProperty);
        string? chemin = CheminBadgeNormalise();
        if (chemin == null)
        {
            DesabonnerBadgeItem(badge);
            AppliquerBadgeItem(badge, null);
            return;
        }
        AbonnerBadgeItem(badge, item, chemin);
        // Transfert forcé : le moteur attache normalement le Binding
        // de façon synchrone (AttachToContext First), mais si
        // l'attache a été différée (conteneur pas encore connecté),
        // GetValue rend le FallbackValue (null) — indistinguable
        // d'une valeur légitimement null. UpdateTarget force le
        // transfert quand le Worker existe ; si la valeur lue reste
        // null ou UnsetValue, on résout le chemin directement sur
        // l'item : une valeur null légitime (NombreNonLus = null)
        // résout null et la pastille reste cachée, une valeur réelle
        // s'affiche tout de suite, et le callback du Binding prend
        // le relais dès que le moteur évalue (INPC à chaud inclus).
        object? valeur = EssayerResoudreValeurBadge(item, chemin, out object? resolue)
            ? resolue
            : null;
        AppliquerBadgeItem(badge, valeur);
    }

    // Borne de réalisation : ContainerFromIndex est une simple
    // lecture du générateur — il retourne null pour un item non
    // réalisé et ne déclenche aucune génération (seuls le
    // panneau virtualisant, via IItemContainerGenerator, et
    // ScrollIntoView réalisent des conteneurs ; aucun des deux
    // n'est appelé ici). La boucle ci-dessous ne travaille donc
    // que sur les conteneurs déjà réalisés (fenêtre visible +
    // cache du panneau) : son coût est un balayage d'index en
    // lecture seule, prouvé borné par le scénario 100 000 items
    // du lot 4D (le nombre de conteneurs réalisés reste celui de
    // la fenêtre, alors que ce rafraîchissement tourne à chaque
    // génération).
    //
    // Rafraîchit les pastilles des lignes réalisées (celles que
    // le générateur a créées ; les autres naîtront avec leur
    // pastille dans PrepareContainerForItemOverride). relier =
    // vrai quand le chemin a changé : on repose les Bindings
    // (désabonnement propre par ClearBinding dans LierBadgeItem).
    // Sinon, on réapplique seulement pinceaux et position
    // (BadgeBackground / BadgePosition & co ont changé).
    // Conteneurs réalisés (dans le panneau hôte), groupes
    // compris : marche bornée au sous-arbre du panneau.
    private IEnumerable<ListBoxItem> ConteneursRealises()
    {
        Panel? panneau = TrouverPanneauHote(this);
        if (panneau == null) yield break;
        var pile = new Stack<DependencyObject>();
        pile.Push(panneau);
        while (pile.Count > 0)
        {
            DependencyObject noeud = pile.Pop();
            if (noeud is ListBoxItem conteneur) yield return conteneur;
            int enfants = VisualTreeHelper.GetChildrenCount(noeud);
            for (int i = enfants - 1; i >= 0; i--) pile.Push(VisualTreeHelper.GetChild(noeud, i));
        }
    }

    private static Panel? TrouverPanneauHote(DependencyObject depart)
    {
        var pile = new Stack<DependencyObject>();
        pile.Push(depart);
        while (pile.Count > 0)
        {
            DependencyObject noeud = pile.Pop();
            if (noeud is Panel panneau && panneau.IsItemsHost) return panneau;
            int enfants = VisualTreeHelper.GetChildrenCount(noeud);
            for (int i = enfants - 1; i >= 0; i--) pile.Push(VisualTreeHelper.GetChild(noeud, i));
        }
        return null;
    }

    private void RefreshItemBadges(bool relier)
    {
        // Conteneurs RÉALISÉS seulement : boucler 0..Items.Count
        // avec ContainerFromIndex coûtait O(Items.Count) à chaque
        // StatusChanged=ContainersGenerated — répété pendant le
        // défilement, 100 000 items donnaient ~100 000 recherches
        // par passe de génération. On marche le panneau hôte (borné
        // par les conteneurs réalisés).
        foreach (ListBoxItem conteneur in ConteneursRealises())
        {
            Border? badge = TrouverBadgeItem(conteneur, creer: CheminBadgeNormalise() != null);
            if (badge == null) continue;
            // Auto-guérison : une pastille sans Binding (créée après un
            // changement de chemin, ou grille itemRoot remplacée par une
            // réapplication du template de ligne) est reliée même sans
            // demande explicite.
            bool liaisonAbsente = CheminBadgeNormalise() != null
                && BindingOperations.GetBindingExpression(badge, ItemBadgeTextInternalProperty) == null;
            if (relier || liaisonAbsente)
            {
                object? item = ItemContainerGenerator.ItemFromContainer(conteneur);
                if (ReferenceEquals(item, DependencyProperty.UnsetValue)) item = null;
                LierBadgeItem(badge, item);
            }
            else
            {
                // Même auto-guérison que LierBadgeItem : si le
                // Binding n'a rien livré (valeur null/UnsetValue
                // alors qu'un chemin est posé), la résolution
                // directe donne la valeur réelle au lieu de
                // recacher une pastille qui devrait s'afficher.
                object? valeur = badge.GetValue(ItemBadgeTextInternalProperty);
                string? chemin = CheminBadgeNormalise();
                if (chemin != null && (valeur == null
                    || ReferenceEquals(valeur, DependencyProperty.UnsetValue)))
                {
                    object? item = ItemContainerGenerator.ItemFromContainer(conteneur);
                    if (ReferenceEquals(item, DependencyProperty.UnsetValue)) item = null;
                    valeur = EssayerResoudreValeurBadge(item, chemin, out object? resolue) ? resolue : null;
                }
                AppliquerBadgeItem(badge, valeur);
            }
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
        // Delta = 0 avalé avant tout, même WheelScrollEnabled =
        // false (doctrine VAL-34, re-vérification adverse
        // 2026-12-06) : le OnMouseWheel natif du ScrollViewer
        // interne ferait MouseWheelUp en bulle (Delta non < 0 =
        // haut, sources WPF) — un Delta 0 ne défile rien,
        // nulle part. Un ComboBox focusé dans une ligne garde
        // son handler bulle (handledEventsToo) : Delta 0 n'y
        // change rien non plus.
        if (e.Delta == 0) { e.Handled = true; return; }
        // WheelScrollEnabled = false : notre interception tunnel ne
        // fait rien, le ScrollViewer interne (PART_Scroll, même
        // valeur transmise) défile en bulle comme une ListBox WPF
        // plain — la bulle donne alors naturellement la priorité aux
        // défilables imbriqués, aucune déférence tunnel à faire.
        if (!WheelScrollEnabled) return;
        ScrollViewer? scroll = WheelScrollHelper.FindInnerScrollViewer(this);
        if (scroll == null) return;
        // Déférence aux défilables imbriqués : un viewer, une liste,
        // un RichTextBox, un NumericUpDown à molette activée ou un
        // ComboBox fermé + focusé hébergé dans une ligne consomme sa
        // molette avant la liste — sans cette déférence, le tunnel
        // de la liste défilait la liste par-dessus (le natif, en
        // bulle, donne la priorité au plus profond capable ;
        // ScrollViewerCustom arbitre déjà ainsi pour la page).
        if (WheelScrollHelper.SourceDansDefilableInterne(
                e.OriginalSource as DependencyObject, this, scroll, e, out bool avale))
        {
            if (avale) e.Handled = true;
            return;
        }
        WheelScrollHelper.ScrollInnerList(scroll, e);
    }

    #endregion

    #region Helpers

    // Binding vers une propriété de CE ListBoxCustom, par Source
    // directe. (Dans le template d'une ligne, TemplatedParent =
    // la ligne elle-même, pas la liste.) L'ancien FindAncestor
    // traçait un Data Error 4 « Cannot find source » chaque fois
    // qu'un conteneur était préparé hors arbre — conteneur du
    // RecyclableWrapper natif (lecture AutomationId d'un item
    // non réalisé) ou PrepareContainerForItem avant insertion au
    // panneau : ApplyTemplate y instancie le template de ligne
    // et le binding ItemCornerRadius évalue sans ancêtre. Source
    // = this évalue proprement détaché comme connecté (même
    // mécanisme que les listes de suggestions dans les Popup,
    // ComboBox/SearchBox) : le style de ligne est construit par
    // instance dans le constructeur et ne sert que les
    // conteneurs de cette liste.
    private WPF.Data.Binding AncestorBinding(string path)
    {
        return new WPF.Data.Binding(path) { Source = this };
    }

    #endregion

    // Le template de la liste vit en XAML (ListBoxCustom.xaml,
    // v59 lot 4D) : bordure PART_ListBorder, grille
    // PART_RootGrid, ScrollViewerCustom PART_Scroll (12
    // TemplateBinding ScrollBar*), ItemsPresenter et texte vide
    // PART_EmptyText — même structure et mêmes valeurs que
    // l'ancien template construit en code.
    //
    // Le style des lignes ci-dessous reste en code, à dessein :
    // ses liaisons ne sont pas des TemplateBinding purs du
    // ListBoxItem — CornerRadius, couleurs de sélection et
    // fond de survol lisent les propriétés du ListBoxCustom
    // par Source directe (AncestorBinding), et le survol combine
    // ItemHoverBackground avec une retombée gelée codée en dur
    // (MultiBinding, Source = pinceau). Le convertir en XAML
    // déplacerait en plus ItemContainerStyle d'une valeur
    // locale (constructeur, précédence actuelle) vers un
    // setter de style — un changement de précédence pour les
    // styles consommateurs, sans bénéfice pour le
    // comportement des pastilles d'item, qui doit rester
    // strictement celui d'avant (précédent : Pagination,
    // lot 2). Le template de ligne garde donc ses noms
    // internes itemRoot / itemBorder, retrouvés en code par
    // marche visuelle (TrouverItemRoot).

    #region Style des lignes (items)

    private Style BuildItemContainerStyle()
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
        // Marge droite de 6 px : les lignes ne touchent plus la
        // scrollbar — avant, elles la collaient (0 px à droite).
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
        // v59 round 4 : Factory.Name ne pose pas NameProperty sur
        // l'élément créé (voir TrouverItemRoot) — on pose les deux,
        // comme le fait BAML pour un x:Name, pour que les marches
        // par Name (consommateurs, diagnostics) voient la racine.
        itemBorder.SetValue(FrameworkElement.NameProperty, "itemBorder");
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

        FrameworkElementFactory presenter = new(typeof(GuardedContentPresenter));
        // Parité template ListBoxItem natif : sans
        // RecognizesAccessKey, le sélecteur gardé rendait le
        // template TextBlock et « _Fichier » s'affichait avec son
        // marqueur.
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

        // Grille de la ligne : le Border de fond + la pastille
        // d'item en surimpression (ajoutée en code par
        // TrouverBadgeItem, BadgeHelper.CreateBadge). La grille ne
        // rogne pas ses enfants : la pastille peut déborder du coin
        // de la ligne, comme celle du contrôle.
        FrameworkElementFactory itemRoot = new(typeof(Controls.Grid));
        itemRoot.Name = "itemRoot";
        itemRoot.SetValue(FrameworkElement.NameProperty, "itemRoot");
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
        // Survolé : fond ItemHoverBackground, ou le bleu très clair
        // historique #FFE5F1FB quand la propriété est null (retombée
        // RA5.1 via FirstNonNullBrushConverter : aucun changement
        // visuel par défaut) + texte noir. Le texte DOIT devenir
        // noir : sinon un texte blanc (ex. : la navigation,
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
        MultiBinding hoverBinding = new() { Converter = new FirstNonNullBrushConverter() };
        hoverBinding.Bindings.Add(AncestorBinding(nameof(ItemHoverBackground)));
        hoverBinding.Bindings.Add(AncestorBinding(nameof(BorderBrush)));
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = hoverBinding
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

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="ListBoxCustom"/> :
/// même contrat que le ListBox de base (motifs Selection et
/// Scroll, peers d'items), chemins gardés — un peer ne doit
/// jamais lever sur un objet consommateur hostile (TPL-05) :
/// nom et aide (GetPlainText/LabeledBy/ToolTip de base), nom
/// des items (ItemAutomationPeer appelle item.ToString()
/// sans garde), enfants et sélection (le stockage des peers
/// d'items de WPF hache les items : un GetHashCode/Equals
/// hostile levait dans GetChildrenCore, donc dans
/// fireAutomationEvents, et dans GetSelection).
/// </summary>
public class ListBoxCustomAutomationPeer : ListBoxAutomationPeer
{
    /// <summary>Crée le peer pour la liste donnée.</summary>
    public ListBoxCustomAutomationPeer(ListBoxCustom owner) : base(owner)
    {
        UiaHelper.NeutraliserStockages(this);
        _peersParReference = new CachePeersParReference(owner, this);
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
        try { texte = (Owner as ListBoxCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private ListBoxCustom Controle => (ListBoxCustom)Owner;

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        string nom;
        try { nom = base.GetNameCore(); }
        catch { nom = AutomationProperties.GetName(Controle) ?? string.Empty; }
        // Liste vide sans nom posé : PART_EmptyText est un
        // TextBlock de template (hors vue Control) et
        // GetChildrenCore ne rend que les items — la liste
        // vide était muette pour le lecteur d'écran. Repli :
        // le texte « aucun élément » affiché à l'écran.
        if (string.IsNullOrEmpty(nom))
        {
            try
            {
                if (Controle.Items.Count == 0)
                {
                    if (!string.IsNullOrEmpty(Controle.EmptyText))
                        return Controle.EmptyText;
                    // EmptyContent chaîne seulement : jamais de
                    // ToString consommateur dans le peer.
                    if (Controle.EmptyContent is string texteVide
                        && !string.IsNullOrEmpty(texteVide))
                        return texteVide;
                }
            }
            catch
            {
                // Compte illisible : nom vide conservé.
            }
        }
        return nom;
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item)
    {
        ItemAutomationPeer peer = new ListBoxItemCustomAutomationPeer(item, this);
        // Neutralisation dès la création (UIA-15) : la base
        // appelle GetWrapperPeer dès le retour de
        // CreateItemAutomationPeer (FindOrCreateItemAutomationPeer
        // et GetChildrenCore, sources WPF), avant tout retour
        // de notre FindOrCreateItemAutomationPeer — le wrapper
        // doit déjà être inerte pour un item Equals-hostile.
        // Idempotent avec la neutralisation du constructeur.
        UiaHelper.NeutraliserWrapperHostile(peer, this, ProviderFromPeer);
        // Peer sain créé pendant la marche de base groupée : la base
        // appelle GetWrapperPeer dès le retour de
        // CreateItemAutomationPeer — si le contrôle contient un item
        // hostile, la recherche de wrapper de ce peer sain lèverait
        // sur le conteneur hostile avant tout balayage de retour.
        if (UiaHelper.ContientItemEqualsHostile(this, Controle))
            UiaHelper.NeutraliserWrapperForce(peer, this, ProviderFromPeer);
        return peer;
    }

    // FindOrCreateItemAutomationPeer gardé : la base lit
    // ItemPeers[item] — le stockage hache ou compare l'item
    // (ItemPeersStorage : WeakDictionary dès le premier item
    // stocké, sources WPF). Un GetHashCode/Equals hostile
    // levait, et l'ancien repli « rendre null » écartait l'item
    // hostile de toute lecture UIA : FindItemByProperty(nom
    // vide) ne le trouvait jamais (UIA-11), et GetChildrenCore
    // perdait l'item sain quand le branchement du wrapper de
    // base comparait l'item hostile (TPL-05). Repli racine :
    // créer le peer directement (CreateItemAutomationPeer ne
    // touche ni hachage ni Equals de l'item) et le mettre en
    // cache PAR RÉFÉRENCE (balayage ReferenceEquals, références
    // faibles comme le stockage natif) — l'item hostile a un
    // peer stable, nom gardé vide, sans jamais appeler son
    // GetHashCode/Equals/ToString. Les items normaux gardent le
    // chemin natif (stockage, réutilisation, doublons égaux
    // partagés) : le cache par référence ne sert qu'aux items
    // que le stockage natif rejette. RaiseSelectionEvents de
    // base passe par ici pour chaque item
    // ajouté/retiré/sélectionné : un peer réel vaut mieux que
    // null, l'événement de sélection de l'item hostile part sur
    // son fournisseur. Cache par référence partagé (UIA-11,
    // réserve 2026-12-09, CachePeersParReference dans
    // HelpersInternes) : épheméron O(1) — le peer survit au
    // balayage FindItemByProperty tant que son item est dans
    // Items, l'entrée meurt avec l'item abandonné, et la purge
    // proactive suit CollectionChanged au lieu d'attendre un
    // appel UIA.
    private readonly CachePeersParReference _peersParReference;

    /// <inheritdoc/>
    protected override ItemAutomationPeer FindOrCreateItemAutomationPeer(object item)
    {
        // Stockages natifs en identité (UIA-11/15 round 2) :
        // _reusablePeers peut apparaître après le ctor.
        UiaHelper.NeutraliserStockages(this);
        ItemAutomationPeer? parReference = PeerParReference(item);
        if (parReference != null)
        {
            // Connexion retentée : à la création, le peer parent
            // pouvait ne pas encore avoir de HWND (TrySetParentInfo
            // rend faux) ; sans _parent/_hwnd, ProviderFromPeer
            // rend null via ValidateConnected (UIA-11/15).
            UiaHelper.ConnecterPeerItem(parReference, this);
            // Pré-insertion avant tout StaticWrap natif
            // (UIA-11/15, run 97c6278) : un peer déjà créé
            // pour un item hostile peut ne pas encore avoir
            // de proxy pré-inséré (créé par la base, qui
            // réussit sans hacher) — le prochain
            // ResetChildrenCache le hacherait.
            UiaHelper.PreinsererProxySiHashHostile(this, parReference, ProviderFromPeer);
            // Neutralisation du wrapper Equals-hostile
            // (VAL-63/UIA-11) : re-sondée à chaque retour (un
            // hostile à état peut le devenir après création) —
            // sans elle, le walk UpdateSubtree du layout lève
            // l'Equals consommateur vers le Dispatcher.
            UiaHelper.NeutraliserWrapperHostile(parReference, this, ProviderFromPeer);
            // Wrapper branché par index à chaque retour
            // (UIA-15) : la base pose EventsSource à chaque
            // FindOrCreateItemAutomationPeer (sources WPF) ;
            // sans branchement, le peer du conteneur réalisé
            // gardait un EventsSource périmé et les lectures
            // client du conteneur ne rejoignaient pas le peer
            // d'item. ContainerFromIndex ne compare aucun item.
            BrancherWrapperParIndex(parReference, item);
            return parReference;
        }
        try
        {
            ItemAutomationPeer peerBase = base.FindOrCreateItemAutomationPeer(item);
            // Peer du stockage natif suivi par référence :
            // EnfantsItemsGardes ne sondait que ce cache — un peer créé
            // par FindItemByProperty pour un item non réalisé
            // disparaissait de GetChildrenCore.
            if (peerBase != null)
            {
                // Réentrance (UIA-11 local 2026-12-09) : entre
                // le PeerParReference d'entrée et cet ajout,
                // l'appel de base peut réentrer ici
                // (GetWrapperPeer -> CreatePeerForElement ->
                // neutralisation du ctor -> StaticWrap ->
                // ValidateConnected -> GetChildren ->
                // FindOrCreateItemAutomationPeer) et déjà
                // inscrire un peer pour le même item — sans
                // re-vérification, l'ajout doublait l'entrée
                // (cache 3 entrées après churn, attendu
                // <= 2 ; le doublon d'un item présent survit
                // à la purge). Le peer déjà inscrit gagne :
                // il a déjà été rendu à l'appelant réentrant.
                ItemAutomationPeer? existant = PeerParReference(item);
                if (existant != null && !ReferenceEquals(existant, peerBase)) peerBase = existant;
                else if (existant == null) AjouterPeerReference(item, peerBase);
                // La base réussit pour un item dont GetHashCode
                // lève (lectures sans hachage à _count == 0,
                // EqualsEx court-circuité par référence) : le
                // catch ne partait jamais et le StaticWrap
                // interne d'UpdateChildrenInternal hachait
                // l'item (UIA-11/15, run 97c6278).
                // Pré-insertion dès la création, avant tout
                // ResetChildrenCache.
                UiaHelper.PreinsererProxySiHashHostile(this, peerBase, ProviderFromPeer);
            }
            // Base : jamais null pour un item non null
            // (contrat ItemsControlAutomationPeer) ; les
            // exceptions partent au catch ci-dessous.
            if (peerBase != null)
            {
                UiaHelper.NeutraliserWrapperHostile(peerBase, this, ProviderFromPeer);
                // Nouvel essai de connexion (UIA-11/15) : la
                // base ne tente TrySetParentInfo qu'à la
                // création ; un peer réutilisé créé avant la
                // connexion du peer de contrôle restait hors
                // arbre et ProviderFromPeer rendait null.
                UiaHelper.ConnecterPeerItem(peerBase, this);
                // Wrapper branché par index (UIA-15, voir
                // branche parReference).
                BrancherWrapperParIndex(peerBase, item);
            }
            return peerBase!;
        }
        catch
        {
            if (item == null) return null!;
            try
            {
                ItemAutomationPeer peer = CreateItemAutomationPeer(item);
                // Réentrance : même re-vérification que le
                // chemin de base (la création neutralise le
                // wrapper dès le ctor, StaticWrap inclus).
                ItemAutomationPeer? existant = PeerParReference(item);
                if (existant != null && !ReferenceEquals(existant, peer)) peer = existant;
                else if (existant == null) AjouterPeerReference(item, peer);
                // Connexion comme la base (TrySetParentInfo,
                // ItemsControlAutomationPeer.FindOrCreateItemAutomationPeer) :
                // sans _parent/_hwnd, ElementProxy.StaticWrap ->
                // ValidateConnected rend null et FindItemByProperty
                // ne trouve jamais l'item hostile non réalisé
                // (UIA-11/15, prouvé par les sources WPF).
                UiaHelper.ConnecterPeerItem(peer, this);
                BrancherWrapperParIndex(peer, item);
                // Pré-insertion du proxy (UIA-11/15 round 2) :
                // StaticWrap ajoute le proxy au stockage
                // natif en hachant l'item — pré-inséré par
                // identité, l'ajout natif est sauté.
                UiaHelper.PreinsererProxy(this, peer, ProviderFromPeer);
                UiaHelper.NeutraliserWrapperHostile(peer, this, ProviderFromPeer);
                return peer;
            }
            catch { return null!; }
        }
    }

    // Inscription au cache par référence (UIA-11) :
    // emplacement unique par identité dans
    // CachePeersParReference (HelpersInternes) — la
    // déduplication réentrance (faute 3, push 128) y est
    // structurelle, et la purge proactive y écoute
    // CollectionChanged.
    private void AjouterPeerReference(object item, ItemAutomationPeer peer)
        => _peersParReference.Inscrire(item, peer);

    // Peer déjà inscrit pour cette instance d'item :
    // recherche O(1) sans code consommateur. L'ancien
    // balayage linéaire avec purge par présence passé 64
    // entrées sur appel UIA est remplacé par la purge
    // proactive du cache ; RaiseSelectionEvents retrouve
    // le peer d'un item retiré avant la purge différée,
    // et un peer purgé est recréé à la demande.
    private ItemAutomationPeer? PeerParReference(object? item)
        => _peersParReference.Trouver(item);

    // Lève le PropertyChanged ItemStatus du peer d'un item déjà
    // matérialisé : PeerParReference seulement — ni hachage ni
    // Equals de l'item, et aucun peer créé pour une
    // notification.
    internal void LeverChangementStatutBadgeItem(object item, string ancien, string nouveau)
    {
        try
        {
            UiaHelper.LeverProprieteConnecteeUia(PeerParReference(item), 
                AutomationElementIdentifiers.ItemStatusProperty, ancien, nouveau);
        }
        catch
        {
            // Notification au mieux.
        }
    }

    // Branchement wrapper → peer d'item, comme la base
    // (FindOrCreateItemAutomationPeer pose
    // wrapperPeer.EventsSource = peer) mais par index :
    // ContainerFromItem compare les items (EqualsEx dans
    // ItemContainerGenerator.DoLinearSearch, sources WPF)
    // et un Equals hostile y levait ; ContainerFromIndex
    // ne compare rien. Sans conteneur réalisé, rien à
    // brancher : le branchement se fera au prochain
    // GetChildrenCore gardé, conteneur présent.
    private void BrancherWrapperParIndex(ItemAutomationPeer peer, object item)
    {
        try
        {
            int index = UiaHelper.IndexReferenceItem(Controle, item);
            if (index < 0) return;
            if (Controle.ItemContainerGenerator.ContainerFromIndex(index) is UIElement conteneur
                && UIElementAutomationPeer.CreatePeerForElement(conteneur) is AutomationPeer wrapper)
                wrapper.EventsSource = peer;
        }
        catch
        {
            // Branchement au mieux : le peer reste utilisable
            // sans EventsSource (les événements du wrapper
            // sont alors attribués au conteneur, pas à l'item).
        }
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

    // Journal-seulement : dernier état de la branche groupement
    // de GetChildrenCore, lu par réflexion par les scénarios
    // (DIAG-UIA11-G).
    internal static string DiagGroupeEnfants = "aucun";

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Construction par index : la base rendait une liste non
        // null mais incomplète sur item hostile (0 enfant alors que
        // l'item sain était réalisé) — l'ancien repli « seulement si
        // la base lève ou rend null » ne se déclenchait jamais.
        List<AutomationPeer>? enfants = UiaHelper.EnfantsItemsGardes(
            Controle,
            item => FindOrCreateItemAutomationPeer(item));
        if (enfants != null)
            return AjouterEnfantsVide(UiaHelper.ReneutraliserEnfants(enfants, this, ProviderFromPeer));
        // Groupement : la marche de base crée les peers de groupe
        // natifs, dont le GetChildrenCore hache les items dans un
        // stockage local (UIA-11/15) — substitution par les peers de
        // groupe gardés. Groupement + hostile : la marche de base
        // réutilise les peers en cache (ReusePeerForItem pose
        // AncestorsInvalid=false -> GetWrapperPeer ->
        // ContainerFromItem) avant notre balayage de retour —
        // neutraliser le cache d'abord.
        if (UiaHelper.ContientItemEqualsHostile(this, Controle))
        {
            foreach (ItemAutomationPeer peerCache in _peersParReference.PeersVivants())
            {
                UiaHelper.NeutraliserWrapperForce(peerCache, this, ProviderFromPeer);
            }
        }
        try
        {
            List<AutomationPeer> baseEnfants = base.GetChildrenCore();
            // La marche de base remplace _dataChildren par
            // un stockage neuf non neutralisé
            // (ItemsControlAutomationPeer.GetChildrenCore,
            // sources WPF) : re-neutraliser avant tout
            // retour, pour qu'aucune lecture de base
            // ultérieure (ItemPeers[item]) ne retombe sur
            // un stockage en mode hachage.
            UiaHelper.NeutraliserStockages(this);
            DiagGroupeEnfants = "base=" + baseEnfants.Count
                + " generateur=" + Controle.ItemContainerGenerator.Status
                + " groupesVue=" + (Controle.Items.Groups?.Count.ToString() ?? "null");
            return AjouterEnfantsVide(UiaHelper.ReneutraliserEnfants(
                UiaHelper.SansPastillesBadge(UiaHelper.SubstituerPeersGroupe(Controle,
                    baseEnfants, item => FindOrCreateItemAutomationPeer(item))),
                this, ProviderFromPeer));
        }
        catch (Exception ex)
        {
            // Journal 68 : 0 enfant sans nom — enregistrer la cause au
            // lieu de l'avaler.
            DiagGroupeEnfants = "exception=" + ex.GetType().Name;
            return AjouterEnfantsVide(new List<AutomationPeer>());
        }
    }

    // État vide riche affiché (EmptyContent, v61) : ses
    // enfants UIA (ex. le bouton « Ajouter un élément »)
    // sont exposés avec ceux de la liste — sans ça, le
    // bouton de l'état vide était invisible pour le lecteur
    // d'écran (GetChildrenCore ne rendait que les items).
    // Gardé : un peer ne lève jamais.
    private List<AutomationPeer> AjouterEnfantsVide(List<AutomationPeer> enfants)
    {
        try
        {
            if (Controle.Items.Count == 0
                && Controle.PresentateurVideAffiche is { } presentateur)
            {
                AutomationPeer? peerPresentateur =
                    FrameworkElementAutomationPeer.CreatePeerForElement(presentateur);
                List<AutomationPeer>? enfantsVide = peerPresentateur?.GetChildren();
                if (enfantsVide != null)
                {
                    enfants.AddRange(enfantsVide);
                }
                else
                {
                    // Présentateur transparent (journal 280,
                    // piège EMP-08 : peerPresentateur=null,
                    // enfantsListe vide alors que le
                    // présentateur visible porte un StackPanel
                    // avec bouton) : un ContentPresenter dont
                    // le contenu est un UIElement ne crée pas
                    // de peer propre (transparence native
                    // WPF) - la marche UIA de base descend
                    // alors dans ses enfants visuels, ce que
                    // notre GetChildrenCore (items seulement)
                    // ne fait jamais. Répliquer la descente
                    // visuelle bornée : chaque enfant visuel
                    // avec peer est exposé, sinon on descend
                    // dans ses propres enfants visuels.
                    int visitesVide = 0;
                    AjouterPeersVisuels(presentateur, enfants, profondeur: 0, ref visitesVide);
                }
            }
        }
        catch { /* enfants items conservés */ }
        return enfants;
    }

    // Descente visuelle bornée pour l'état vide transparent
    // (EMP-08) : gardée par nœud (un OnCreateAutomationPeer
    // consommateur qui lève ne doit ni casser la lecture ni
    // faire perdre les autres enfants), profondeur et
    // visites bornées contre un arbre visuel hostile.
    private static void AjouterPeersVisuels(
        DependencyObject noeud, List<AutomationPeer> enfants, int profondeur, ref int visites)
    {
        if (profondeur > 32 || visites > 512) return;
        int compte;
        try { compte = VisualTreeHelper.GetChildrenCount(noeud); }
        catch { return; }
        for (int i = 0; i < compte; i++)
        {
            DependencyObject enfant;
            try { enfant = VisualTreeHelper.GetChild(noeud, i); }
            catch { continue; }
            visites++;
            AutomationPeer? peer = null;
            if (enfant is UIElement element)
            {
                try { peer = UIElementAutomationPeer.CreatePeerForElement(element); }
                catch { peer = null; }
            }
            if (peer != null)
                enfants.Add(peer);
            else
                AjouterPeersVisuels(enfant, enfants, profondeur + 1, ref visites);
        }
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        // Selection gardée : l'implémentation de base
        // (SelectorAutomationPeer, explicite et non
        // remplaçable) appelle FindOrCreateItemAutomationPeer
        // par item sélectionné — un GetHashCode hostile y
        // levait à la lecture du client UIA.
        if (patternInterface == PatternInterface.Selection)
            return new FournisseurSelectionGarde(SelectionGardee, () => Controle.SelectionMode != SelectionMode.Single, () => false);
        // ItemContainer gardé : FindItemByProperty de base compare
        // les items hors garde.
        if (patternInterface == PatternInterface.ItemContainer)
            return new FournisseurItemContainerGarde(ChercherItemGarde);
        // Scroll gardé : la base rend le peer du ScrollViewer
        // interne tel quel — son SetScrollPercent laisse passer NaN
        // (voir FournisseurScrollGarde).
        if (patternInterface == PatternInterface.Scroll)
        {
            return base.GetPattern(patternInterface) is IScrollProvider interne
                ? new FournisseurScrollGarde(interne)
                : null;
        }
        return base.GetPattern(patternInterface);
    }

    private IRawElementProviderSimple? ChercherItemGarde(
        IRawElementProviderSimple? startAfter, int propertyId, object? value)
    {
        // Parité base : FindItemByProperty commence par
        // ResetChildrenCache (sources WPF) — sans lui, le
        // cache d'enfants calculé avant la création du peer
        // hostile reste « valide » et ValidateConnected ne
        // trouve jamais le peer dans l'arbre (UIA-11/15).
        ResetChildrenCache();
        // Fournisseur connecté au retour (UIA-15) : le peer
        // d'un item virtualisé n'est pas dans le cache
        // d'enfants, la marche des racines ne le trouve pas
        // et TrySetParentInfo a échoué tant que le peer de
        // contrôle n'avait pas de HWND — connexion en
        // escalade (FournisseurConnecte), sinon
        // FindItemByProperty(nom vide) rendait null pour
        // l'item hostile pourtant apparié.
        return UiaHelper.ChercherItem(Controle, FindOrCreateItemAutomationPeer, ProviderFromPeer,
            fournisseur => PeerFromProvider(fournisseur), this, () => ResetChildrenCache(),
            startAfter, propertyId, value);
    }

    private IRawElementProviderSimple[] SelectionGardee()
    {
        var fournisseurs = new List<IRawElementProviderSimple>();
        try
        {
            foreach (object item in Controle.SelectedItems)
            {
                try
                {
                    AutomationPeer? peer = FindOrCreateItemAutomationPeer(item);
                    // Fournisseur connecté (UIA-11) : avant
                    // toute navigation d'arbre, le peer
                    // sélectionné n'est pas connecté et
                    // GetSelection rendait une sélection vide.
                    if (peer != null && UiaHelper.FournisseurConnecte(peer, this, ProviderFromPeer,
                        () => ResetChildrenCache()) is { } fournisseur)
                        fournisseurs.Add(fournisseur);
                }
                catch
                {
                    // Item hostile écarté.
                }
            }
        }
        catch
        {
            // Énumération hostile : sélection vide plutôt
            // qu'une exception vers le client UIA.
        }
        return fournisseurs.ToArray();
    }
}

/// <summary>
/// Peer d'accessibilité (UIA) d'un item de
/// <see cref="ListBoxCustom"/> : même contrat que le
/// ListBoxItem de base (motif SelectionItem), nom gardé —
/// ItemAutomationPeer.GetNameCore appelle item.ToString()
/// sans garde (et le GetNameCore du conteneur passe par
/// GetPlainText, Content.ToString() sans garde). Repli :
/// le texte affiché résolu par la résolution gardée du
/// ComboBox (getter/ToString hostiles → chaîne vide).
/// </summary>
public class ListBoxItemCustomAutomationPeer : ListBoxItemAutomationPeer
{
    private readonly ListBoxCustom _liste;
    private readonly ListBoxCustomAutomationPeer _peerListe;

    /// <summary>Crée le peer pour l'item donné.</summary>
    public ListBoxItemCustomAutomationPeer(object item, ListBoxCustomAutomationPeer peerListe)
        : base(item, peerListe)
    {
        _liste = (ListBoxCustom)peerListe.Owner;
        _peerListe = peerListe;
        // UIA-15 : neutralisation dès la naissance — un peer créé
        // par le stockage natif pendant la génération de conteneur
        // (Realize) atteignait le walk UpdateSubtree du layout avant
        // tout retour de FindOrCreateItemAutomationPeer :
        // AncestorsInvalid -> GetWrapperPeer -> ContainerFromItem
        // levait l'Equals hostile vers le Dispatcher. Né neutralisé,
        // le walk est inoffensif dès le premier layout.
        UiaHelper.NeutraliserWrapperHostile(this, peerListe, ProviderFromPeer);
    }
    // Parent UIA (VAL-63/UIA-11) : GetParentCore est interne
    // non remplaçable hors assembly, mais ItemAutomationPeer
    // ne le remplace pas (sources WPF) — le parent vient du
    // champ _parent natif, maintenu sur le peer réel par
    // TrySetParentInfo et UpdateChildrenInternal : la
    // neutralisation du wrapper (_itemsControlAutomationPeer)
    // ne casse ni GetParent ni IsItemInAutomationTree.


    // Nom sans base.GetNameCore() (UIA-11/15, racine) : la
    // base exécute ContainerFromItem (Equals des items), le
    // conteneur recyclable (PrepareItemContainer : sélecteur
    // et convertisseurs du consommateur) et item.ToString()
    // sans garde pendant la lecture UIA — le nom d'un item
    // hostile n'était pas déterministe et
    // FindItemByProperty(nom vide) ne le trouvait pas.
    // NomItemGarde couvre les mêmes sources que la base
    // (Name posé, texte affiché DisplayMemberPath /
    // ItemTemplate / ItemStringFormat) en gardé seulement ;
    // le repli LabeledBy reste assuré par GetPropertyValue
    // via GetLabeledByCore ci-dessous.
    /// <inheritdoc/>
    protected override string GetNameCore()
        => UiaHelper.NomItemGarde(_liste, Item, _liste.DisplayMemberPath);

    // GetLabeledByCore de base (ItemAutomationPeer) passe
    // par GetWrapper -> ContainerFromItem, dont la
    // recherche compare les items (EqualsEx) : un Equals
    // hostile levait pendant AutomationPeer.GetName()
    // (GetName appelle GetLabeledBy quand le nom est
    // vide), et FindItemByProperty(nom vide) écartait
    // l'item hostile au lieu de le trouver (UIA-11/15).
    // Repli : conteneur par balayage d'index (aucune
    // comparaison d'item) + étiquette gardée.
    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore()
        => UiaHelper.ConteneurParBalayage(_liste, Item) is UIElement conteneur
            ? UiaHelper.EtiquetteGardee(conteneur)!
            : null!;

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.AideConteneurGardee(_liste, Item);
        try { return base.GetHelpTextCore(); }
        catch { return UiaHelper.AideConteneurGardee(_liste, Item); }
    }

    // GetAutomationIdCore de base passe par le conteneur
    // recyclable quand l'item est virtualisé :
    // PrepareItemContainer exécute le sélecteur de template
    // et les convertisseurs du consommateur — hostile =
    // exception vers le client. Repli : l'AutomationId posé
    // sur le conteneur réalisé, sinon vide.
    /// <inheritdoc/>
    protected override string GetAutomationIdCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.AutomationIdConteneurGarde(_liste, Item);
        try { return base.GetAutomationIdCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return UiaHelper.AutomationIdConteneurGarde(_liste, Item); }
        catch { return UiaHelper.AutomationIdConteneurGarde(_liste, Item); }
    }

    // GetPositionInSetCore de base finit sur
    // Items.IndexOf(item) (Equals) : hostile = exception
    // quand le lecteur d'écran annonce « 3 sur 10 ». Repli :
    // balayage par index/référence, sans comparaison d'item.
    // Peer sain d'un contrôle contenant un hostile : son
    // wrapper est neutralisé (parent inerte, journal 52) et
    // la base répond -1 depuis le parent inerte au lieu de
    // lever (UIA-11 journal 61 : Beta attendu 1, obtenu -1)
    // — même repli par référence.
#if !NETFRAMEWORK
    /// <inheritdoc/>
    protected override int GetPositionInSetCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)
            || UiaHelper.ContientItemEqualsHostile(_peerListe, _liste))
            return UiaHelper.PositionItemReference(_liste, Item);
        try { return base.GetPositionInSetCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return UiaHelper.PositionItemReference(_liste, Item); }
        catch { return UiaHelper.PositionItemReference(_liste, Item); }
    }
#endif

#if !NETFRAMEWORK
    /// <inheritdoc/>
    protected override int GetSizeOfSetCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)
            || UiaHelper.ContientItemEqualsHostile(_peerListe, _liste))
            return UiaHelper.TailleEnsembleGardee(_liste);
        try { return base.GetSizeOfSetCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return UiaHelper.TailleEnsembleGardee(_liste); }
        catch { return UiaHelper.TailleEnsembleGardee(_liste); }
    }
#endif

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.SelectionItem)
            return FournisseurItemGarde();
        // VirtualizedItem et ScrollItem : le GetPattern de base
        // passe par GetWrapperPeer() → ContainerFromItem (Equals des
        // items) pour VirtualizedItem, et rend le peer lui-même pour
        // ScrollItem, dont ScrollIntoView appelle
        // parent.ScrollIntoView(Item) — même comparaison hostile. Le
        // fournisseur gardé couvre les trois motifs ; le motif n'est
        // offert que si la base l'offre (item virtualisé).
        if (patternInterface == PatternInterface.VirtualizedItem
            || patternInterface == PatternInterface.ScrollItem)
        {
            // Wrapper neutralisé (item Equals-hostile) : le
            // GetWrapperPeer de base rend null (parent inerte),
            // donc la logique de base (ItemAutomationPeer.
            // GetPattern, sources WPF) offre VirtualizedItem —
            // le motif est offert même conteneur réalisé, et
            // Realize du fournisseur gardé répond par index
            // (ElementNotAvailable honnête après retrait de la
            // source, R UIA-11 journal 73 : le retour null sur
            // conteneur réalisé rendait le motif invisible aux
            // clients UIA). ScrollItem toujours (défilement
            // par index du fournisseur gardé).
            if (UiaHelper.ItemEqualsHostile(Item))
                return FournisseurItemGarde();
            object? motifBase;
            try { motifBase = base.GetPattern(patternInterface); }
            catch { return FournisseurItemGarde(); }
            return motifBase != null ? FournisseurItemGarde() : null;
        }
        // Autres motifs de base (SynchronizedInput passe
        // aussi par le wrapper) : jamais d'exception
        // d'objet hostile vers le client. Wrapper neutralisé :
        // le motif du conteneur réalisé, par index.
        if (UiaHelper.ItemEqualsHostile(Item))
            return UiaHelper.MotifConteneurGarde(_liste, Item, patternInterface);
        try { return base.GetPattern(patternInterface); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return null; }
        catch { return null; }
    }

    // Cores hérités d'ItemAutomationPeer (balayage anomalies
    // latentes 2026-12-05) : GetBoundingRectangleCore,
    // GetClickablePointCore, IsOffscreenCore,
    // HasKeyboardFocusCore, IsKeyboardFocusableCore,
    // IsEnabledCore, GetAcceleratorKeyCore et
    // GetOrientationCore de base passent par GetWrapper()
    // → ContainerFromItem (comparaison Equals linéaire des
    // items) : un Equals hostile levait vers le client
    // UIA. Replis neutres, ElementNotAvailable conservé
    // (item réellement hors arbre).
    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.AccelerateurConteneurGarde(_liste, Item);
        try { return base.GetAcceleratorKeyCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return string.Empty; }
        catch { return string.Empty; }
    }

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.OrientationConteneurGarde(_liste, Item);
        try { return base.GetOrientationCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return AutomationOrientation.None; }
        catch { return AutomationOrientation.None; }
    }

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.RectangleConteneurGarde(_liste, Item);
        try { return base.GetBoundingRectangleCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return Rect.Empty; }
        catch { return Rect.Empty; }
    }

    /// <inheritdoc/>
    protected override Point GetClickablePointCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.PointCliquableConteneurGarde(_liste, Item);
        try { return base.GetClickablePointCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return new Point(double.NaN, double.NaN); }
        catch { return new Point(double.NaN, double.NaN); }
    }

    /// <inheritdoc/>
    protected override bool IsOffscreenCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.HorsEcranConteneurGarde(_liste, Item);
        try { return base.IsOffscreenCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return true; }
        catch { return true; }
    }

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.FocusClavierConteneurGarde(_liste, Item);
        try { return base.HasKeyboardFocusCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return false; }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.FocusableClavierConteneurGarde(_liste, Item);
        try { return base.IsKeyboardFocusableCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return false; }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool IsEnabledCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.ActiveConteneurGarde(_liste, Item);
        try { return base.IsEnabledCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return _liste.IsEnabled; }
        catch { return _liste.IsEnabled; }
    }

    // Cores d'ItemAutomationPeer restants sur le wrapper
    // (re-vérification peers 2026-12-06, sources WPF
    // ItemAutomationPeer.cs) : GetItemStatusCore,
    // IsRequiredForFormCore, IsPasswordCore,
    // IsContentElementCore et IsControlElementCore de
    // base passent aussi par GetWrapper, donc
    // ContainerFromItem (comparaison Equals linéaire des
    // items) — un Equals hostile levait vers le client
    // UIA sur ces cinq lectures, seules non gardées de la
    // famille. Replis gardés par conteneur réalisé par
    // balayage d'index, ElementNotAvailable conservé
    // (item réellement hors arbre). IsPassword : faux —
    // le peer du conteneur d'item n'est jamais un champ
    // de mot de passe.
    /// <inheritdoc/>
    protected override string GetItemStatusCore()
    {
        // Pastille d'item en ItemStatus : le statut posé sur le
        // conteneur (base, via le wrapper) gagne ; sinon la pastille
        // de la ligne est annoncée avec l'item — même sémantique
        // partagée que le badge du contrôle (UiaHelper.StatutBadge).
        string? pose;
        if (UiaHelper.ItemEqualsHostile(Item))
        {
            // Wrapper neutralisé : la base répondrait depuis le
            // parent inerte (statut vide) sans lever.
            pose = UiaHelper.StatutConteneurGarde(_liste, Item);
        }
        else
        {
            try { pose = base.GetItemStatusCore(); }
            catch (ElementNotAvailableException) { throw; }
            catch { pose = UiaHelper.StatutConteneurGarde(_liste, Item); }
        }
        return UiaHelper.StatutBadge(_liste, _liste.TexteBadgeItemUIA(Item), pose);
    }

    /// <inheritdoc/>
    protected override bool IsRequiredForFormCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.RequisFormulaireConteneurGarde(_liste, Item);
        try { return base.IsRequiredForFormCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return UiaHelper.RequisFormulaireConteneurGarde(_liste, Item); }
        catch { return UiaHelper.RequisFormulaireConteneurGarde(_liste, Item); }
    }

    /// <inheritdoc/>
    protected override bool IsPasswordCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return false;
        try { return base.IsPasswordCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return false; }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool IsContentElementCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.ContenuConteneurGarde(_liste, Item);
        try { return base.IsContentElementCore(); }
        catch { return UiaHelper.ContenuConteneurGarde(_liste, Item); }
    }

    /// <inheritdoc/>
    protected override bool IsControlElementCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.ControleConteneurGarde(_liste, Item);
        try { return base.IsControlElementCore(); }
        catch { return UiaHelper.ControleConteneurGarde(_liste, Item); }
    }

    /// <inheritdoc/>
    protected override void SetFocusCore()
        => UiaHelper.FocaliserItemGarde(_liste, Item, () => FournisseurItemGarde().Realize());

    private FournisseurSelectionItemGarde FournisseurItemGarde() =>
        new(this,
            () => Item,
            () => UiaHelper.EstSelectionneGarde(_liste, Item),
            // Parent réel conservé : ItemsControlAutomationPeer
            // rend le peer inerte après neutralisation du
            // wrapper d'un item hostile.
            () => UiaHelper.FournisseurConnecte(_peerListe, _peerListe, ProviderFromPeer,
                () => _peerListe.GetChildren())!,
            () => UiaHelper.RealiserItemParIndex(_liste, Item),
            mode => UiaHelper.SelectionnerItemParIndex(_liste, Item, mode));

    // Même garde AccessKey que les peers de contrôle
    // (AccessKeyPressed lève le handler du consommateur
    // pendant la lecture UIA) ; item virtualisé hors
    // arbre = ElementNotAvailable, comme les autres Cores.
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.CleAccesConteneurGarde(_liste, Item);
        try { return base.GetAccessKeyCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return string.Empty; }
        catch { return string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Pastille d'item (ItemBadgeTextPath) strictement
        // Raw-only (UIA-12) : jamais dans les enfants.
        // Wrapper neutralisé : la base rendrait une liste vide
        // (enfants du conteneur réalisé perdus) sans lever.
        if (UiaHelper.ItemEqualsHostile(Item))
            return UiaHelper.SansPastillesBadge(UiaHelper.EnfantsConteneurGardes(_liste, Item));
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch
        {
            // La marche visuelle de base lève si un enfant du
            // template d'item a un OnCreateAutomationPeer qui
            // lève : repli gardé enfant par enfant.
            return UiaHelper.EnfantsConteneurGardes(_liste, Item);
        }
    }
}

// ========================================================================
// Texte d'affichage gardé (DisplayMemberPath / ItemStringFormat)
// — audit exhaustif 2026-12-05, partagé par ListBoxCustom et
// TabControlCustom (les deux héritent d'ItemsControl).
//
// Le mécanisme natif de WPF (ItemsControl.UpdateDisplayMember-
// TemplateSelector + DisplayMemberTemplateSelector, sources
// dotnet/wpf) génère un DataTemplate dont le TextBlock lie
// Text par un Binding PropertyPath sur DisplayMemberPath. Le
// moteur de binding (PropertyPathWorker) énumère les items
// IDictionary sans protection : un dictionnaire hostile
// (GetEnumerator qui lève) crashe le Measure de la liste —
// c'est L2A-02, corrigé pour ComboBoxCustom par
// ComboBoxDisplayTextConverter. ListBoxCustom et
// TabControlCustom héritaient du mécanisme natif sans
// protection.
//
// Ici : même contrat que le natif (un sélecteur posé quand
// DisplayMemberPath ou ItemStringFormat est actif, retiré
// sinon, mêmes InvalidOperationException sur les
// combinaisons interdites), mais le template résout le texte
// par ComboBoxCustom.ResoudreValeurAffiche (chemins pointés,
// indexeurs, garde dictionnaire, bornes, getter/ToString
// hostiles absorbés), puis applique ItemStringFormat à la
// valeur brute comme le Binding natif.
// ========================================================================
internal static class TexteAfficheGarde
{
    private static readonly SelecteurTexteAfficheGarde Selecteur = new(cheminItemsControl: true);
    private static readonly SelecteurTexteAfficheGarde SelecteurContenu = new(cheminItemsControl: false);

    // Présentateurs de contenu des contrôles ContentControl
    // (Button, Card, Expander, CheckBox, RadioButton,
    // ToggleSwitch — TPL-05) : sans template consommateur,
    // le DefaultTemplate natif appelle ToString() sans
    // garde au Measure — un Content hostile levait une
    // exception Dispatcher à chaque passe de layout. Pose
    // notre sélecteur gardé sur le présentateur (valeur
    // courante : un ContentTemplate/ContentTemplateSelector
    // consommateur posé ensuite par le binding de template
    // ou par l'app gagne, et un contenu élément visuel
    // s'affiche lui-même via SelectTemplate -> null).
    // Surveillance des présentateurs gardés : un
    // ContentTemplate posé APRÈS OnApplyTemplate (binding
    // de template évalué tard, pose dynamique de l'app)
    // coexistait avec notre sélecteur local — trace Data
    // Error 25 par présentateur (ExpanderCustom, sortie
    // VS de Samuel 2026-12-06) et sélecteur ignoré. Le
    // descripteur réapplique la règle à chaque
    // changement : template présent -> sélecteur gardé
    // retiré (le template gagne, comme le natif) ;
    // template retiré -> sélecteur reposé.
    //
    // Rétention du descripteur : AddValueChanged range un
    // PropertyChangeTracker dans le dictionnaire _trackers du
    // descripteur, clé FORTE sur le composant (sources WPF,
    // DependencyObjectPropertyDescriptor) — le handler statique
    // et la ConditionalWeakTable ne changent rien : sans
    // RemoveValueChanged, le présentateur (donc son contrôle,
    // donc sa page) reste vivant pour toujours. L'abonnement vit
    // donc entre Loaded et Unloaded du présentateur, comme les
    // autres abonnements de la librairie ; la règle est
    // réappliquée au Loaded (un template posé hors arbre est
    // rattrapé au retour).
    private sealed class EtatPresentateurGarde
    {
        public bool Abonne;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ContentPresenter, EtatPresentateurGarde>
        _presentateursSurveilles = new();

    private static readonly DependencyPropertyDescriptor? DescripteurTemplateContenu =
        DependencyPropertyDescriptor.FromProperty(
            ContentPresenter.ContentTemplateProperty, typeof(ContentPresenter));

    private static readonly DependencyPropertyDescriptor? DescripteurSelecteurContenu =
        DependencyPropertyDescriptor.FromProperty(
            ContentPresenter.ContentTemplateSelectorProperty, typeof(ContentPresenter));

    internal static void PoserSelecteurContenuGarde(ContentPresenter? presentateur)
    {
        if (presentateur == null) return;
        if (!_presentateursSurveilles.TryGetValue(presentateur, out EtatPresentateurGarde? etat))
        {
            etat = new EtatPresentateurGarde();
            _presentateursSurveilles.Add(presentateur, etat);
            presentateur.Loaded += SurPresentateurCharge;
            presentateur.Unloaded += SurPresentateurDecharge;
        }
        if (presentateur.IsLoaded) AbonnerDescripteursContenu(presentateur, etat);
        AppliquerSelecteurContenu(presentateur);
    }

    private static void AbonnerDescripteursContenu(ContentPresenter presentateur, EtatPresentateurGarde etat)
    {
        if (etat.Abonne) return;
        etat.Abonne = true;
        DescripteurTemplateContenu?.AddValueChanged(presentateur, SurChangementTemplateContenu);
        DescripteurSelecteurContenu?.AddValueChanged(presentateur, SurChangementTemplateContenu);
    }

    private static void DesabonnerDescripteursContenu(ContentPresenter presentateur, EtatPresentateurGarde etat)
    {
        if (!etat.Abonne) return;
        etat.Abonne = false;
        DescripteurTemplateContenu?.RemoveValueChanged(presentateur, SurChangementTemplateContenu);
        DescripteurSelecteurContenu?.RemoveValueChanged(presentateur, SurChangementTemplateContenu);
    }

    private static void SurPresentateurCharge(object sender, RoutedEventArgs e)
    {
        if (sender is ContentPresenter presentateur
            && _presentateursSurveilles.TryGetValue(presentateur, out EtatPresentateurGarde? etat))
        {
            AbonnerDescripteursContenu(presentateur, etat);
            // Rattrapage : un ContentTemplate posé pendant
            // le détachement n'a pas été vu par le
            // descripteur désabonné — la règle se réapplique.
            AppliquerSelecteurContenu(presentateur);
        }
    }

    private static void SurPresentateurDecharge(object sender, RoutedEventArgs e)
    {
        if (sender is ContentPresenter presentateur
            && _presentateursSurveilles.TryGetValue(presentateur, out EtatPresentateurGarde? etat))
            DesabonnerDescripteursContenu(presentateur, etat);
    }

    private static void SurChangementTemplateContenu(object? sender, EventArgs e)
    {
        if (sender is ContentPresenter presentateur)
            AppliquerSelecteurContenu(presentateur);
    }

    // Retrait préventif du gardé avant l'arrivée d'un
    // ContentTemplate consommateur : le descripteur ci-dessus ne
    // retire le gardé qu'APRÈS le callback natif du
    // présentateur, qui trace Error 25 dès que template et
    // sélecteur coexistent — une trace par pose dynamique de
    // ContentTemplate. Les contrôles appellent ce retrait depuis
    // leur OnContentTemplateChanged (callback du contrôle, avant
    // la propagation du TemplateBinding vers le présentateur) :
    // le template arrive sur un présentateur sans sélecteur,
    // zéro trace. La repose au retrait du template reste au
    // descripteur (après propagation, sinon le repose tracerait
    // à son tour).
    internal static void RetirerGardeAvantTemplate(ContentPresenter? presentateur)
    {
        if (presentateur?.ContentTemplateSelector is SelecteurTexteAfficheGarde)
            presentateur.SetCurrentValue(
                ContentPresenter.ContentTemplateSelectorProperty, null);
    }

    private static void AppliquerSelecteurContenu(ContentPresenter presentateur)
    {
        // AK-01 : le repli texte gardé du présentateur
        // (ContentTemplate interne, fenêtre sélecteur null) n'est
        // pas un template consommateur — il ne doit pas bloquer la
        // pose du sélecteur gardé (sa livraison restaure le choix
        // normal, AccessText compris).
        if (presentateur.ContentTemplate != null
            && !(presentateur is GuardedContentPresenter
                && GuardedContentPresenter.EstTemplateRepli(presentateur.ContentTemplate)))
        {
            if (presentateur.ContentTemplateSelector is SelecteurTexteAfficheGarde)
                presentateur.SetCurrentValue(
                    ContentPresenter.ContentTemplateSelectorProperty, null);
            return;
        }
        if (presentateur.ContentTemplateSelector == null)
            presentateur.SetCurrentValue(
                ContentPresenter.ContentTemplateSelectorProperty, SelecteurContenu);
    }

    // En-tête d'onglet (TPL-05) : PrepareHeaderedContent-
    // Control natif saute la propagation ItemTemplate- Selector
    // -> HeaderTemplateSelector quand l'item EST le TabItem
    // (item == this, sources WPF) — un Header hostile passait
    // alors par le DefaultTemplate sans garde. Pose le sélecteur
    // gardé quand l'app n'a posé ni HeaderTemplate ni
    // HeaderTemplateSelector. Surveillance des en-têtes gardés :
    // même logique que les présentateurs de contenu — un
    // HeaderTemplate posé après PrepareContainer coexisterait
    // avec notre sélecteur (Error 25 sur le présentateur
    // d'en-tête) ; le descripteur retire/repose le gardé à
    // chaque changement. Le mode chemin est conservé par onglet
    // (explicite = sans chemin, généré = avec chemin). Même
    // rétention forte du descripteur que pour les présentateurs
    // de contenu : l'abonnement vit entre Loaded et Unloaded de
    // l'onglet, la règle est réappliquée au Loaded.
    private sealed class EtatOngletGarde
    {
        public bool AppliquerChemin;
        public bool Abonne;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TabItem, EtatOngletGarde>
        _ongletsSurveilles = new();

    private static readonly DependencyPropertyDescriptor? DescripteurTemplateEnTete =
        DependencyPropertyDescriptor.FromProperty(
            HeaderedContentControl.HeaderTemplateProperty, typeof(TabItem));

    private static readonly DependencyPropertyDescriptor? DescripteurSelecteurEnTete =
        DependencyPropertyDescriptor.FromProperty(
            HeaderedContentControl.HeaderTemplateSelectorProperty, typeof(TabItem));

    internal static void PoserSelecteurEnTeteGarde(TabItem onglet, bool appliquerChemin)
    {
        if (!_ongletsSurveilles.TryGetValue(onglet, out EtatOngletGarde? etat))
        {
            etat = new EtatOngletGarde { AppliquerChemin = appliquerChemin };
            _ongletsSurveilles.Add(onglet, etat);
            onglet.Loaded += SurOngletCharge;
            onglet.Unloaded += SurOngletDecharge;
        }
        else
        {
            etat.AppliquerChemin = appliquerChemin;
        }
        if (onglet.IsLoaded) AbonnerDescripteursEnTete(onglet, etat);
        AppliquerSelecteurEnTete(onglet, appliquerChemin);
    }

    private static void AbonnerDescripteursEnTete(TabItem onglet, EtatOngletGarde etat)
    {
        if (etat.Abonne) return;
        etat.Abonne = true;
        DescripteurTemplateEnTete?.AddValueChanged(onglet, SurChangementTemplateEnTete);
        DescripteurSelecteurEnTete?.AddValueChanged(onglet, SurChangementTemplateEnTete);
    }

    private static void DesabonnerDescripteursEnTete(TabItem onglet, EtatOngletGarde etat)
    {
        if (!etat.Abonne) return;
        etat.Abonne = false;
        DescripteurTemplateEnTete?.RemoveValueChanged(onglet, SurChangementTemplateEnTete);
        DescripteurSelecteurEnTete?.RemoveValueChanged(onglet, SurChangementTemplateEnTete);
    }

    private static void SurOngletCharge(object sender, RoutedEventArgs e)
    {
        if (sender is TabItem onglet
            && _ongletsSurveilles.TryGetValue(onglet, out EtatOngletGarde? etat))
        {
            AbonnerDescripteursEnTete(onglet, etat);
            AppliquerSelecteurEnTete(onglet, etat.AppliquerChemin);
        }
    }

    private static void SurOngletDecharge(object sender, RoutedEventArgs e)
    {
        if (sender is TabItem onglet
            && _ongletsSurveilles.TryGetValue(onglet, out EtatOngletGarde? etat))
            DesabonnerDescripteursEnTete(onglet, etat);
    }

    private static void SurChangementTemplateEnTete(object? sender, EventArgs e)
    {
        if (sender is TabItem onglet
            && _ongletsSurveilles.TryGetValue(onglet, out EtatOngletGarde? etat))
            AppliquerSelecteurEnTete(onglet, etat.AppliquerChemin);
    }

    // Retrait préventif du gardé avant l'arrivée d'un
    // HeaderTemplate sur un TabItem explicite
    // (résiduels 2026-12-06, résiduel assumé de la
    // re-vérification : « aucun crochet pré-callback sur
    // le TabItem natif », trace Error 25 une fois). Le
    // descripteur ci-dessus arrive trop tard par
    // construction : dans DependencyObject.
    // NotifyPropertyChange, les callbacks puis les
    // liaisons (DependentList.InvalidateDependents —
    // le présentateur d'en-tête reçoit le template et
    // trace Error 25 dès que template et sélecteur
    // coexistent) passent AVANT les gestionnaires
    // AddValueChanged du descripteur. Le crochet
    // pré-commit existe pourtant : la coercition.
    // HeaderTemplateProperty est surchargée pour
    // TabItem (OverrideMetadata dans le constructeur
    // statique de TabControlCustom, Merge : le callback
    // natif est conservé, seule la coercition s'ajoute)
    // avec la coercition ci-dessous, qui tourne pendant
    // UpdateEffectiveValue, AVANT le commit de la
    // nouvelle valeur et avant toute propagation de
    // liaison : si un template arrive et que le
    // sélecteur est le nôtre, le gardé est retiré tout
    // de suite — le présentateur reçoit ensuite le
    // template sur un sélecteur déjà null, zéro trace.
    // Un sélecteur consommateur n'est jamais touché
    // (combo consommateur : trace de parité native).
    // La pose du retrait déclenche le descripteur du
    // sélecteur alors que HeaderTemplate vaut encore
    // l'ancienne valeur (null) : sans garde,
    // AppliquerSelecteurEnTete reposerait le gardé
    // aussitôt. Le retrait est donc marqué en cours
    // (table faible, aucune rétention) et
    // AppliquerSelecteurEnTete s'abstient pendant la
    // fenêtre. Le retrait du template (valeur null) ne
    // passe pas par ici : le présentateur perd son
    // template par liaison d'abord, le descripteur
    // repose le gardé ensuite — déjà sans trace.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TabItem, object>
        _retraitsPreventifsEnTete = new();

    internal static object? CoerceHeaderTemplateOnglet(DependencyObject d, object? baseValue)
    {
        // Template d'en-tête inter-thread (FUZZ-01) :
        // transfert ou refus pré-commit, comme les DP
        // template natives (CoercerTemplate).
        if (baseValue is FrameworkTemplate templateEtranger
            && FreezableHelper.EstEtranger(templateEtranger))
        {
            object? transfere = FreezableHelper.CoercerTemplate(d, baseValue);
            if (transfere == DependencyProperty.UnsetValue)
                return FreezableHelper.RefusSur(
                    HeaderedContentControl.HeaderTemplateProperty, transfere, d);
            baseValue = transfere;
        }
        if (baseValue != null && d is TabItem onglet
            && onglet.HeaderTemplateSelector is SelecteurTexteAfficheGarde)
        {
            _retraitsPreventifsEnTete.Add(onglet, new object());
            try
            {
                onglet.SetCurrentValue(
                    HeaderedContentControl.HeaderTemplateSelectorProperty, null);
            }
            finally
            {
                _retraitsPreventifsEnTete.Remove(onglet);
            }
        }
        return baseValue;
    }

    private static void AppliquerSelecteurEnTete(TabItem onglet, bool appliquerChemin)
    {
        // Retrait préventif en cours (coercition
        // HeaderTemplate) : HeaderTemplate vaut encore
        // l'ancienne valeur dans cette fenêtre — ne pas
        // reposer le gardé que la coercition retire.
        if (_retraitsPreventifsEnTete.TryGetValue(onglet, out _)) return;
        if (onglet.HeaderTemplate != null)
        {
            // Template d'en-tête consommateur : le sélecteur
            // gardé propagé par PrepareHeaderedContentControl
            // ferait tracer « HeaderTemplate/
            // HeaderTemplateSelector » (Error 25) et ne
            // serait jamais appelé (le template gagne) —
            // le retirer, même logique que ItemTemplate.
            if (onglet.HeaderTemplateSelector is SelecteurTexteAfficheGarde)
                onglet.SetCurrentValue(
                    HeaderedContentControl.HeaderTemplateSelectorProperty, null);
            return;
        }
        if (onglet.HeaderTemplateSelector != null)
            return;
        // TabItem explicite : le natif ignore DisplayMemberPath pour
        // les en-têtes d'items TabItem (Header="abc", DMP="Length"
        // affichait « 3 ») — sélecteur contenu sans chemin pour eux,
        // sélecteur item pour les onglets générés depuis des
        // données.
        onglet.SetCurrentValue(
            HeaderedContentControl.HeaderTemplateSelectorProperty,
            appliquerChemin ? Selecteur : SelecteurContenu);
    }

    // Au design-time, ne pas poser notre sélecteur : le
    // designer VS signale XDG0010 dès que DisplayMemberPath
    // et un ItemTemplateSelector non natif coexistent, même
    // posé par la librairie (il n'exempte que le type natif
    // DisplayMemberTemplateSelector). Le rendu design-time
    // passe par le chemin DisplayMemberPath natif ; le
    // runtime garde le mécanisme gardé. Deux signaux : le
    // mode design de l'élément (peut être faux pendant le
    // chargement XAML, avant l'entrée dans l'arbre) et le
    // UsageMode du processus designer ; plus un nettoyage
    // au Loaded si le sélecteur a été posé avant que le
    // mode design soit connu.
    internal static bool EstDesign(DependencyObject objet)
    {
        return System.ComponentModel.DesignerProperties.GetIsInDesignMode(objet)
            || System.ComponentModel.LicenseManager.UsageMode
                == System.ComponentModel.LicenseUsageMode.Designtime;
    }

    private static void NettoyerSelecteurSiDesign(object sender, RoutedEventArgs e)
    {
        if (sender is ItemsControl controle)
        {
            controle.Loaded -= NettoyerSelecteurSiDesign;
            if (EstDesign(controle)
                && controle.ItemTemplateSelector is SelecteurTexteAfficheGarde)
            {
                controle.ClearValue(ItemsControl.ItemTemplateSelectorProperty);
            }
        }
    }

    // Contrôles en échange gardé -> natif (PreparerAvant- Natif)
    // ou en pose différée du gardé : ils sautent alors le
    // Items.Refresh intermédiaire et la vérification
    // silencieuse. Par contrôle, pas global : un handler
    // consommateur synchrone (DependencyPropertyDescriptor)
    // pendant l'échange d'un contrôle ne doit pas faire sauter
    // la vérification d'un autre contrôle.
    private static readonly HashSet<ItemsControl> _echangesInternes = new();

    internal static bool EchangeInternePour(ItemsControl controle)
        => _echangesInternes.Contains(controle);

    // Échange notre sélecteur gardé contre un sélecteur
    // NATIF (DisplayMemberTemplateSelector, type interne
    // WPF, créé par réflexion) juste avant que le natif
    // exécute UpdateDisplayMemberTemplateSelector. Le
    // natif tolère son propre sélecteur (il le repose
    // frais) et lève sur tout autre sélecteur local : sans
    // cet échange, une re-pose de DisplayMemberPath ou
    // d'ItemStringFormat levait sur NOTRE sélecteur
    // (VAL-60). Échanger plutôt qu'effacer : effacer
    // ferait ressurgir un sélecteur de Style, sur lequel
    // VerifierSourceTemplate lèverait avant que le natif
    // applique son exemption Style + local. Un sélecteur
    // consommateur (local ou Style) n'est jamais touché :
    // le natif lève ou tolère exactement comme le natif.
    // Repli si la réflexion échoue (type interne renommé
    // par une future version de WPF) : ClearValue — le
    // cas Style + re-pose redevient alors le seul écart.
    internal static void PreparerAvantNatif(ItemsControl controle)
    {
        if (controle.ItemTemplateSelector is not SelecteurTexteAfficheGarde)
            return;
        DataTemplateSelector? natif = CreerSelecteurNatif(
            controle.DisplayMemberPath, controle.ItemStringFormat);
        _echangesInternes.Add(controle);
        try
        {
            // SetCurrentValue : poser le gardé par le wrapper CLR
            // détruisait un Binding consommateur sur
            // ItemTemplateSelector (Sel=null au départ, le VM posait
            // ensuite son sélecteur sans effet).
            if (natif != null)
                controle.SetCurrentValue(ItemsControl.ItemTemplateSelectorProperty, natif);
            else
                controle.ClearValue(ItemsControl.ItemTemplateSelectorProperty);
        }
        finally
        {
            _echangesInternes.Remove(controle);
        }
    }

    private static ConstructorInfo? _ctorSelecteurNatif;
    private static bool _ctorSelecteurCherche;

    private static DataTemplateSelector? CreerSelecteurNatif(string? chemin, string? format)
    {
        if (!_ctorSelecteurCherche)
        {
            _ctorSelecteurCherche = true;
            // Nom complet réel (sources WPF) d'abord ; le
            // balayage par nom simple reste le repli si une
            // future version de WPF déplace le type.
            Type? type = typeof(ItemsControl).Assembly
                .GetType("MS.Internal.Data.DisplayMemberTemplateSelector");
            if (type == null)
            {
                // GetTypes hors garde levait ReflectionTypeLoadException
                // hors parité.
                try
                {
                    type = typeof(ItemsControl).Assembly.GetTypes()
                        .FirstOrDefault(x => x.Name == "DisplayMemberTemplateSelector");
                }
                catch (ReflectionTypeLoadException ex)
                {
                    type = ex.Types.FirstOrDefault(
                        x => x != null && x.Name == "DisplayMemberTemplateSelector");
                }
                catch
                {
                    type = null;
                }
            }
            _ctorSelecteurNatif = type?.GetConstructor(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { typeof(string), typeof(string) }, null);
        }
        if (_ctorSelecteurNatif == null) return null;
        try
        {
            return (DataTemplateSelector?)_ctorSelecteurNatif.Invoke(
                new object?[] { chemin, format });
        }
        catch
        {
            return null;
        }
    }

    // Équivalent gardé de ItemsControl.UpdateDisplayMember-
    // TemplateSelector (sources WPF, même logique).
    // leverSiInterdit : le natif ne lève que depuis les
    // callbacks DisplayMemberPath/ItemStringFormat (pose
    // synchrone) — jamais pendant ApplyTemplate/Measure.
    // Nos appels différés (OnApplyTemplate, re-pose après
    // OnItemTemplateSelectorChanged, construction) passent
    // false : après le refus synchrone de parité (valeur DP
    // déjà stockée, le throw ne rollback pas), l'état
    // interdit subsiste et le layout ne doit pas relancer
    // l'exception en non gérée (VAL-60, 2026-12-05 : pile
    // OnApplyTemplate -> MettreAJourSelecteur pendant
    // Measure). En mode non levant, le sélecteur
    // consommateur en place gagne — l'état final natif
    // après son propre throw (Update lève avant de poser
    // son sélecteur).
    internal static void MettreAJourSelecteur(ItemsControl controle, bool leverSiInterdit = true)
    {
        if (EstDesign(controle))
            return;
        if (!controle.IsLoaded)
        {
            controle.Loaded -= NettoyerSelecteurSiDesign;
            controle.Loaded += NettoyerSelecteurSiDesign;
        }
        // Le sélecteur gardé est posé par défaut : sans lui, un item
        // dont le ToString lève casse le layout (ContentPresenter nu
        // appelle ToString) et les conteneurs ne se génèrent plus —
        // même sans DisplayMemberPath. Le sélecteur rend null quand
        // un ItemTemplate consommateur ou un item FrameworkElement
        // doit gagner (voir SelectTemplate), et un sélecteur
        // consommateur n'est jamais écrasé. Exception (trace VS
        // Error 25, 2026-12-06) : quand un ItemTemplate consommateur
        // est présent, le sélecteur interne est retiré.
        // ChooseTemplate donne priorité au template et n'appelle
        // jamais le sélecteur, mais Helper.CheckTemplateAnd-
        // TemplateSelector trace dès que les deux DP sont posés en
        // valeurs locales — PrepareContentControl copie ItemTemplate
        // + ItemTemplateSelector sur chaque conteneur, donc une
        // trace par conteneur généré pour tout consommateur avec
        // ItemTemplate. Le template explicite rend le sélecteur
        // inutile : ses bindings évaluent l'item brut par le moteur
        // de liaison — parité native exacte (le ListBox natif avec
        // le même template paie les mêmes traces, et un IDictionary
        // hostile peut y coûter des boucles de layout répétées,
        // L2A-02 : la librairie ne peut pas intercepter les bindings
        // d'un template scellé consommateur, et faire gagner le
        // template gardé serait un écart de parité). Le sélecteur
        // est reposé dès que le template disparaît
        // (OnItemTemplateChanged). TabControl exclu : ItemTemplate y
        // template le contenu sélectionné, mais les en-têtes lisent
        // ItemTemplateSelector (copié en HeaderTemplateSelector) —
        // retirer le sélecteur casserait la garde des en-têtes
        // hostiles ; la trace du contenu sélectionné est traitée
        // dans TabControlCustom. État refusé DisplayMemberPath +
        // ItemTemplate local : le natif laisse son sélecteur
        // DisplayMember en place après son throw ; on garde le nôtre
        // pour le même état final (trace = parité native d'une
        // combinaison déjà interdite). Pose du gardé en mode différé
        // : l'affectation déclenche OnItemTemplateSelectorChanged ->
        // VerifierSourceTemplate, qui lèverait sur un ItemTemplate
        // local déjà présent (état laissé par un refus synchrone
        // attrapé) — pendant ApplyTemplate/Measure, ce serait
        // l'exception non gérée de VAL-60 sous une autre forme. Le
        // natif n'assigne ItemTemplateSelector que dans Update
        // (callbacks DMP/ISF) : en différé, on pose sous
        // EchangeInterne (vérification silencieuse, comme l'échange
        // gardé -> natif) et le rendu continue — SelectTemplate rend
        // null quand un ItemTemplate consommateur doit gagner.
        void PoserGarde()
        {
            // Réentrance pendant l'échange gardé -> natif : un handler
            // consommateur synchrone qui repose DisplayMemberPath
            // pendant la fenêtre faisait poser le gardé par le callback
            // imbriqué, puis l'UpdateDisplayMemberTemplateSelector
            // externe levait sur une re-pose légale. Pendant l'échange,
            // la pose du gardé est reportée après l'Update externe
            // (Background, non levant).
            if (_echangesInternes.Contains(controle))
            {
                controle.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    () => MettreAJourSelecteur(controle, leverSiInterdit: false));
                return;
            }
            // SetCurrentValue : le wrapper CLR détruisait un Binding
            // consommateur sur ItemTemplateSelector.
            if (leverSiInterdit)
            {
                controle.SetCurrentValue(ItemsControl.ItemTemplateSelectorProperty, Selecteur);
                return;
            }
            _echangesInternes.Add(controle);
            try
            {
                controle.SetCurrentValue(ItemsControl.ItemTemplateSelectorProperty, Selecteur);
            }
            finally
            {
                _echangesInternes.Remove(controle);
            }
        }
        void RetirerSelecteurInterne()
        {
            if (_echangesInternes.Contains(controle))
            {
                controle.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    () => MettreAJourSelecteur(controle, leverSiInterdit: false));
                return;
            }
            _echangesInternes.Add(controle);
            try
            {
                // SetCurrentValue : préserve un Binding
                // consommateur sur ItemTemplateSelector
                // (évalué null) comme la pose du gardé.
                controle.SetCurrentValue(ItemsControl.ItemTemplateSelectorProperty, null);
            }
            finally
            {
                _echangesInternes.Remove(controle);
            }
        }
        {
            DataTemplateSelector? selecteurActuel = controle.ItemTemplateSelector;
            bool selecteurInterne = selecteurActuel == null
                || EstSelecteurNatif(selecteurActuel)
                || selecteurActuel is SelecteurTexteAfficheGarde;
            if (selecteurInterne)
            {
                // Sonde du sélecteur de style masqué : le gardé posé par
                // SetCurrentValue occupe la valeur courante — un
                // ItemTemplateSelector venu d'un Style appliqué après le
                // premier OnApplyTemplate (swap de Style, dictionnaire de
                // thème) a une précédence inférieure et ne devenait jamais
                // effectif, sans callback pour le révéler. La sonde efface
                // la valeur locale sous échange : si un sélecteur
                // consommateur de style resurgit, il gagne (branche
                // consommateur) ; sinon le gardé est reposé normalement.
                // Sonde seulement quand le sélecteur sert (pas
                // d'ItemTemplate : avec template, le masquage supprime le
                // spam Error 25 et la sonde aura lieu au retrait du
                // template).
                if (controle.ItemTemplate == null && SelecteurStyleRevele(controle))
                    return;
                bool templatePresent = controle.ItemTemplate != null;
                bool etatRefuseDmp = templatePresent
                    && !string.IsNullOrEmpty(controle.DisplayMemberPath)
                    && EstTemplateDefiniLocal(controle);
                if (templatePresent && !etatRefuseDmp
                    && controle is not Controls.TabControl)
                {
                    if (selecteurActuel != null)
                        RetirerSelecteurInterne();
                    return;
                }
                // Trace Data Error 26 (sortie VS de Samuel,
                // 2026-12-06 : 548 occurrences) : le natif
                // trace « ItemTemplate and
                // ItemTemplateSelector are ignored for items
                // already of the container type TabItem » dès
                // qu'un sélecteur est posé sur un TabControl
                // dont les items sont des TabItem explicites.
                // Notre sélecteur est imposé par la
                // librairie : il ne doit pas imposer ce spam
                // à tout consommateur en TabItems explicites.
                // Il ne sert qu'aux conteneurs générés
                // (données) ; les en-têtes explicites sont
                // gardés par PoserSelecteurEnTeteGarde.
                // DisplayMemberPath/ItemStringFormat posés :
                // le sélecteur reste (le natif pose le sien
                // et trace pareil — parité, et
                // VerifierSourceTemplate exige un sélecteur
                // gardé/natif sous DisplayMemberPath).
                // Réévalué à chaque changement d'items
                // (TabControlCustom.OnItemsChanged).
                if (controle is Controls.TabControl
                    && string.IsNullOrEmpty(controle.DisplayMemberPath)
                    && string.IsNullOrEmpty(controle.ItemStringFormat)
                    && !SertConteneursGeneres(controle))
                {
                    if (selecteurActuel != null)
                        RetirerSelecteurInterne();
                    return;
                }
                PoserGarde();
                return;
            }
        }
        if (!string.IsNullOrEmpty(controle.DisplayMemberPath)
            || !string.IsNullOrEmpty(controle.ItemStringFormat))
        {
            DataTemplateSelector? selecteur = controle.ItemTemplateSelector;
            // Le sélecteur natif (DisplayMemberTemplateSelector,
            // type interne WPF) est posé par le callback natif
            // d'ItemsControl AVANT le nôtre (PropertyMetadata.
            // Merge chaîne les callbacks, base d'abord) : il est
            // remplacé par le nôtre sans lever, comme le natif
            // le remplace par le sien.
            if (selecteur != null && selecteur is not SelecteurTexteAfficheGarde
                && !EstSelecteurNatif(selecteur))
            {
                // Sélecteur consommateur : le natif lève, sauf si
                // le sélecteur vient d'un Style et que
                // DisplayMemberPath est local (même condition).
                if (controle.ReadLocalValue(ItemsControl.ItemTemplateSelectorProperty) != DependencyProperty.UnsetValue
                    || controle.ReadLocalValue(ItemsControl.DisplayMemberPathProperty) == DependencyProperty.UnsetValue)
                {
                    if (leverSiInterdit)
                    {
                        throw new InvalidOperationException(
                            "DisplayMemberPath et ItemTemplateSelector ne peuvent pas être définis en même temps.");
                    }
                    // Appel différé : combinaison interdite déjà
                    // refusée synchroniquement à la pose (parité
                    // native) — le sélecteur consommateur reste
                    // en place et le rendu continue, sans relancer
                    // l'exception pendant le layout.
                    return;
                }
                // Sélecteur venu d'un Style + DisplayMemberPath local :
                // combinaison exemptée par le natif, et le sélecteur gagne
                // le rendu (PrepareContentControl copie ItemTemplateSelector
                // avant le sélecteur DisplayMemberPath interne). Poser le
                // gardé ici écrasait le sélecteur de style en silence : on
                // le laisse gagner, parité native — la garde hostile du
                // rendu DisplayMemberPath ne s'applique plus, le
                // consommateur a choisi ses templates.
                return;
            }
            PoserGarde();
        }
        // DisplayMemberPath/ItemStringFormat vides : le
        // sélecteur gardé reste posé (rendu hostile gardé,
        // voir ci-dessus) — rien à effacer.
    }

    // Helper.IsTemplateDefined natif (sources WPF) : seul un
    // ItemTemplate LOCAL non null compte — un template venu
    // d'un Style, un Binding ou un null local ne lève pas.
    private static bool EstTemplateDefiniLocal(ItemsControl controle)
    {
        object local = controle.ReadLocalValue(ItemsControl.ItemTemplateProperty);
        return local is FrameworkTemplate
            || (local != null && local != DependencyProperty.UnsetValue
                && local.GetType().Name == "ResourceReferenceExpression"
                && local.GetType().Assembly == typeof(ItemsControl).Assembly);
    }

    // Le sélecteur gardé d'un TabControl ne sert qu'aux
    // conteneurs générés depuis des données : au moins
    // un item qui n'est pas déjà un TabItem. TabItems
    // explicites seuls — Items directs ou ItemsSource
    // de TabItems (re-vérification 2026-12-06 :
    // l'ancien raccourci « ItemsSource posé = sert »
    // imposait le sélecteur, donc Error 26, à tout
    // consommateur en ItemsSource de TabItems) :
    // aucun conteneur généré, le sélecteur ne ferait
    // que tracer Error 26 (les en-têtes explicites
    // passent par PoserSelecteurEnTeteGarde). Items
    // reflète l'ItemsSource ; réévalué à chaque
    // OnItemsChanged, un premier item de données
    // repose le sélecteur.
    private static bool SertConteneursGeneres(ItemsControl controle)
    {
        // Énumération gardée : appelé pendant
        // OnApplyTemplate/OnItemsChanged (layout) ; un énumérateur
        // de vue hostile ne doit pas partir vers le Dispatcher.
        // Échec = le sélecteur sert.
        try
        {
            foreach (object item in controle.Items)
                if (item is not Controls.TabItem)
                    return true;
            return false;
        }
        catch
        {
            return true;
        }
    }

    // Exécute une mise à jour native qui copie
    // ItemTemplateSelector vers le contenu sélectionné
    // (TabControl.UpdateSelectedContentTemplate) sans laisser le
    // gardé transiter quand un template de contenu le rendrait
    // traçant : le nettoyage après coup
    // (NettoyerSelecteurContenuSelectionne) arrivait après la
    // propagation du binding vers le présentateur — Error 25 à
    // chaque changement de sélection avec ItemTemplate. Le gardé
    // est retiré le temps de l'appel (échange interne
    // silencieux), puis reposé seulement s'il est toujours
    // absent : un sélecteur consommateur posé par un handler
    // synchrone pendant l'appel gagne et n'est jamais écrasé.
    // Révèle un ItemTemplateSelector consommateur venu d'un
    // Style/Template masqué par notre valeur courante (gardé ou
    // null de retrait). Rend true si un sélecteur consommateur
    // resurgit et doit gagner.
    private static bool SelecteurStyleRevele(ItemsControl controle)
    {
        BaseValueSource source = DependencyPropertyHelper
            .GetValueSource(controle, ItemsControl.ItemTemplateSelectorProperty)
            .BaseValueSource;
        if (source is not (BaseValueSource.Style
            or BaseValueSource.StyleTrigger
            or BaseValueSource.DefaultStyle
            or BaseValueSource.DefaultStyleTrigger
            or BaseValueSource.ParentTemplate
            or BaseValueSource.ParentTemplateTrigger
            or BaseValueSource.ImplicitStyleReference))
            return false;
        _echangesInternes.Add(controle);
        try { controle.ClearValue(ItemsControl.ItemTemplateSelectorProperty); }
        finally { _echangesInternes.Remove(controle); }
        DataTemplateSelector? revele = controle.ItemTemplateSelector;
        return revele != null && !EstSelecteurNatif(revele)
            && revele is not SelecteurTexteAfficheGarde;
    }

    internal static void SansSelecteurGarde(ItemsControl controle, Action action)
    {
        if (controle.ItemTemplateSelector is not SelecteurTexteAfficheGarde)
        {
            action();
            return;
        }
        _echangesInternes.Add(controle);
        try
        {
            controle.SetCurrentValue(
                ItemsControl.ItemTemplateSelectorProperty, null);
            action();
        }
        finally
        {
            // Repose dans le finally : si action() lève (handler
            // SelectionChanged consommateur, génération de conteneur),
            // la repose après action() dans le try ne tournait jamais —
            // le gardé restait retiré et les en-têtes des conteneurs
            // générés perdaient leur garde hostile jusqu'au prochain
            // changement d'items/template. Un sélecteur consommateur
            // posé pendant l'appel gagne toujours (repose seulement si
            // absent).
            try
            {
                if (controle.ItemTemplateSelector == null)
                    controle.SetCurrentValue(
                        ItemsControl.ItemTemplateSelectorProperty, Selecteur);
            }
            finally
            {
                _echangesInternes.Remove(controle);
            }
        }
    }

    // Le sélecteur natif d'ItemsControl (type interne
    // DisplayMemberTemplateSelector) : posé par le callback
    // natif de DisplayMemberPath avant le nôtre. Exempté
    // partout où le natif s'exempte lui-même, puis remplacé
    // par notre sélecteur gardé dans MettreAJourSelecteur.
    internal static bool EstSelecteurNatif(DataTemplateSelector? selecteur)
        => selecteur != null
            && selecteur.GetType().Name == "DisplayMemberTemplateSelector"
            && selecteur.GetType().Assembly == typeof(ItemsControl).Assembly;

    // Équivalent gardé de ItemsControl.CheckTemplateSource
    // (sources WPF, même logique, notre type de sélecteur
    // exempté comme le sélecteur natif).
    internal static void VerifierSourceTemplate(ItemsControl controle)
    {
        // Échange interne gardé -> natif (PreparerAvantNatif) :
        // état intermédiaire, le natif repose son sélecteur
        // juste après et l'état final est revérifié à la pose
        // du gardé. Sans ce silence, le repli ClearValue
        // (réflexion en échec) lèverait sur le sélecteur de
        // Style ressurgi ou sur null, avant que le natif
        // applique sa propre logique.
        if (EchangeInternePour(controle))
            return;
        // Au design-time, ne jamais lever : le designer a son
        // propre diagnostic (XDG0010) et une exception ici
        // casserait la surface de design.
        if (EstDesign(controle))
            return;
        // DisplayMemberPath vide : Helper.CheckTemplateAnd-
        // TemplateSelector natif ne lève jamais (trace
        // seulement, bug 1434271) — ItemTemplate et
        // ItemTemplateSelector coexistent, le template gagne
        // (ContentPresenter). Rien à lever de ce côté.
        if (string.IsNullOrEmpty(controle.DisplayMemberPath))
            return;
        // CheckTemplateSource natif : lève sauf si le
        // sélecteur en place est le sélecteur DisplayMember
        // (natif ou notre gardé) — null lève aussi : poser
        // ItemTemplateSelector=null sous DisplayMemberPath
        // est refusé par le natif (il faut d'abord effacer
        // DisplayMemberPath). Parité corrigée au triage
        // VAL-60 : l'ancien équivalent levait sur
        // ItemTemplate + ItemTemplateSelector et sur un
        // ItemTemplate de Style, et tolérait le null.
        // Cause prouvée des crashs L4D-02/VAL-09/38/60/61/62
        // (runs CI 27/31) : la coercition
        // CoercerSelecteurTemplate emballait le sélecteur
        // natif posé par UpdateDisplayMemberTemplateSelector
        // dans un SelecteurTemplateDelegant — ce vérificateur
        // voyait un sélecteur consommateur sous
        // DisplayMemberPath et levait sur la pose
        // DisplayMemberPath elle-même. La coercition exempte
        // maintenant le sélecteur natif (Common.cs).
        DataTemplateSelector? selecteur = controle.ItemTemplateSelector;
        if (selecteur is not SelecteurTexteAfficheGarde
            && !EstSelecteurNatif(selecteur))
        {
            throw new InvalidOperationException(
                "ItemTemplateSelector ne peut pas être défini quand DisplayMemberPath est défini.");
        }
        // DisplayMemberPath + ItemTemplate local : source
        // native relue (ItemsControl.CheckTemplateSource,
        // .NET 8) — le natif LÈVE
        // DisplayMemberPathAndItemTemplateDefined quand
        // IsTemplateDefined(ItemTemplateProperty) (template
        // local ; un template de Style est toléré), et
        // TabControl n'a aucun override
        // OnItemTemplateChanged : même throw sur TabControl.
        // Verdict Samuel 2026-12-08 : parité native —
        // throw restauré pour ListBoxCustom comme
        // TabControlCustom, au point de pose (callbacks
        // OnItemTemplateChanged / OnDisplayMemberPath-
        // Changed natif), jamais pendant Measure. VAL-62
        // bloc 14 ajusté en conséquence (throw attendu).
        if (EstTemplateDefiniLocal(controle))
        {
            throw new InvalidOperationException(
                "DisplayMemberPath et ItemTemplate ne peuvent pas être définis en même temps.");
        }
    }
}

// Sélecteur du template de texte gardé : retourne toujours le
// même template (le chemin et le format sont lus par binding
// sur l'ItemsControl ancêtre, donc un changement de
// DisplayMemberPath met les textes à jour sans reconstruire
// les conteneurs).
internal sealed class SelecteurTexteAfficheGarde : DataTemplateSelector
{
    // Deux modes : item (le template lit
    // DisplayMemberPath/ItemStringFormat sur l'ItemsControl
    // ancêtre) et contenu (présentateurs de Button/Card/en-têtes
    // TabItem explicites : aucun chemin — avant, un ButtonCustom
    // dans un ItemTemplate de ListBox DisplayMemberPath="Nom"
    // résolvait « Nom » sur son texte et s'affichait vide).
    private readonly bool _cheminItemsControl;

    internal SelecteurTexteAfficheGarde(bool cheminItemsControl)
        => _cheminItemsControl = cheminItemsControl;

    private static readonly DataTemplate TemplateItem = CreerTemplate(acces: false, chemin: true);
    private static readonly DataTemplate TemplateItemAcces = CreerTemplate(acces: true, chemin: true);
    private static readonly DataTemplate TemplateContenu = CreerTemplate(acces: false, chemin: false);
    private static readonly DataTemplate TemplateContenuAcces = CreerTemplate(acces: true, chemin: false);

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        // Contenu null (présentateur vide) : ContentPresenter
        // appelle quand même ChooseTemplate -> SelectTemplate
        // avec item null ; un sélecteur ne lève jamais pendant
        // Measure (NRE run 7d037b0, UIA-09/VIE-01 : item.GetType()
        // sur null dans le test de template implicite). Aucun
        // template pour aucun contenu, comme le natif.
        if (item == null) return null;
        // Item inter-thread (FUZZ-01) : un DispatcherObject
        // étranger (élément visuel surtout) ne doit jamais
        // être parenté par le présentateur — VerifyAccess
        // au Measure. Texte gardé à la place, avant la
        // branche « élément visuel s'affiche lui-même ».
        if (item is System.Windows.Threading.DispatcherObject objetEtranger
            && FreezableHelper.EstEtranger(objetEtranger))
        {
            bool accesEtranger = container is ContentPresenter presentateurEtranger
                && presentateurEtranger.RecognizesAccessKey
                && TexteContientMarqueurAcces(item, container, null, _cheminItemsControl);
            return _cheminItemsControl
                ? (accesEtranger ? TemplateItemAcces : TemplateItem)
                : (accesEtranger ? TemplateContenuAcces : TemplateContenu);
        }
        // Un item élément visuel s'affiche lui-même et un
        // ItemTemplate consommateur gagne sur le texte
        // gardé : rendre null laisse ContentPresenter
        // appliquer ContentTemplate / l'élément, comme le
        // sélecteur natif DisplayMember.
        if (item is FrameworkElement || item is FrameworkContentElement)
            return null;
        FrameworkElement? element = container as FrameworkElement;
        ItemsControl? controle = null;
        if (element != null)
        {
            controle = ItemsControl.ItemsControlFromItemContainer(element)
                ?? (element.TemplatedParent is FrameworkElement parent
                    ? ItemsControl.ItemsControlFromItemContainer(parent)
                    : null);
            if (controle?.ItemTemplate != null)
                return Enveloppe(controle.ItemTemplate);
        }
        bool cheminActif = _cheminItemsControl && controle != null
            && (!string.IsNullOrEmpty(controle.DisplayMemberPath)
                || !string.IsNullOrEmpty(controle.ItemStringFormat));
        // Templates implicites : ContentPresenter ne fait le lookup
        // implicite (DataTemplateKey/DataType) que si le sélecteur
        // rend null — le gardé toujours posé les bloquait
        // (DataTemplate DataType ignoré, ToString affiché). Hors
        // chemin DMP/ISF actif (où le sélecteur natif DisplayMember
        // gagne aussi), un template implicite du type de l'item rend
        // null.
        if (!cheminActif && element != null && TemplateImpliciteExiste(element, item.GetType()))
        {
            DataTemplate? implicite = TrouverTemplateImplicite(element, item.GetType());
            if (implicite != null) return Enveloppe(implicite);
            // Sonde/recherche en désaccord : jamais null ici —
            // un null laisse ContentPresenter choisir son
            // DefaultTemplate natif, dont l'expansion appelle
            // ToString() sur l'item pendant Measure (UIA-11,
            // journal 62 : ToString hostile via Realize).
            // Repli sur le texte gardé ci-dessous.
        }
        // Parité DefaultTemplate natif (sources WPF,
        // ContentPresenter.CreateDefaultTemplate) : un
        // présentateur RecognizesAccessKey (items de liste,
        // libellés de boutons/cases) affiche un AccessText
        // pour garder les mnémoniques (_X) fonctionnels.
        bool acces = container is ContentPresenter presentateur && presentateur.RecognizesAccessKey
            && TexteContientMarqueurAcces(item, container, controle, _cheminItemsControl);
        return _cheminItemsControl
            ? (acces ? TemplateItemAcces : TemplateItem)
            : (acces ? TemplateContenuAcces : TemplateContenu);
    }

    // VAL-62 : AccessText ne sert que si le texte affiché
    // porte un marqueur d'accès — sans marqueur, aucun
    // mnémonique n'est enregistré et le rendu est un texte
    // plain, mais le TextBlock interne d'AccessText garde
    // Text="" (ses inlines portent le texte, journal 58 :
    // tb[Text= inlines=1 plage=texte]). Sans marqueur, le
    // template TextBlock rend le même texte visible et le
    // même nom UIA, avec Text synchronisé. Résolution
    // miroir du convertisseur (ResoudreValeurAffiche +
    // format) ; échec/hostile -> AccessText (défaut sûr,
    // comportement antérieur).
    internal static bool TexteContientMarqueurAcces(
        object? item, DependencyObject container, ItemsControl? controle, bool cheminItemsControl)
    {
        try
        {
            string? chemin = cheminItemsControl ? controle?.DisplayMemberPath : null;
            string? format = cheminItemsControl
                ? controle?.ItemStringFormat
                : (container as ContentPresenter)?.ContentStringFormat;
            object? valeur = ComboBoxCustom.ResoudreValeurAffiche(item, chemin);
            if (valeur == null) return true;
            // F01 : un format amplificateur (« {0,-100000000} »)
            // ne doit pas être appliqué pendant Measure, même
            // pour ce test — AccessText, le défaut sûr.
            if (!string.IsNullOrEmpty(format)
                && !BornesSecurite.FormatCompositeSur(format))
                return true;
            string? texte = !string.IsNullOrEmpty(format)
                ? string.Format(CultureInfo.CurrentCulture, format, valeur)
                : valeur.ToString();
            return texte != null && UiaHelper.CleMnemoniqueAcces(texte) != null;
        }
        catch
        {
            return true;
        }
    }

    private static bool TemplateImpliciteExiste(FrameworkElement element, Type type)
    {
        // TemplateKey rejette Object (ArgumentException :
        // « DataTemplate.DataType ne peut pas être de type
        // Object ») : la remontée des types de base s'arrête
        // avant object — un DataTemplate implicite pour
        // Object est impossible par construction WPF, donc
        // aucun template à trouver à ce niveau. Sans cette
        // borne, tout item sans template implicite levait
        // pendant Measure (démarrage StressTest 106f240 :
        // tempête d'exceptions Dispatcher, fenêtre jamais
        // affichée).
        try
        {
            // Périmètre natif exact (sources WPF,
            // ContentPresenter.DefaultSelector ->
            // FindTemplateResourceInternal) : le type concret
            // puis ses types de base, arrêt avant object —
            // le natif ne sonde jamais les interfaces (un
            // DataTemplate implicite d'interface n'est pas
            // appliqué par le présentateur natif) et sonde
            // ses dictionnaires par indexeur, en silence.
            // L'ancienne marche interfaces + TryFindResource
            // traçait un Warning 9 par clé manquée (x2 380
            // au run 97c6278, items string) sans changer le
            // rendu : sonde Contains sans trace, périmètre
            // aligné sur le natif.
            for (Type? t = type; t != null && t != typeof(object); t = t.BaseType)
                if (CleTemplateImplicite(element, t)) return true;
        }
        catch
        {
            // Type exotique (proxy/dynamique) : BaseType ou
            // GetInterfaces peut lever TypeLoadException si un
            // type de la chaîne ne se charge pas — un sélecteur
            // ne lève jamais pendant Measure.
            return false;
        }
        return false;
    }

    // Enveloppe gardée d'un template consommateur (VAL-62,
    // T2) : le template est hébergé par un
    // GuardedContentPresenter qui attrape l'exception
    // d'activation des bindings (PropertyPathWorker ->
    // énumérateur hostile) pendant ApplyTemplate/Measure
    // et replie sur le texte gardé. Sans enveloppe, le
    // présentateur natif laissait l'exception partir vers
    // le Dispatcher au Measure.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DataTemplate, DataTemplate>
        Enveloppes = new();

    private static DataTemplate Enveloppe(DataTemplate templateConsommateur)
    {
        if (Enveloppes.TryGetValue(templateConsommateur, out DataTemplate? existante))
            return existante;
        var presentateur = new FrameworkElementFactory(typeof(GuardedContentPresenter));
        // AK-01 : RecognizesAccessKey avant le contenu, le
        // choix AccessText/TextBlock se fait à la création
        // de l'enfant du présentateur.
        presentateur.SetBinding(ContentPresenter.RecognizesAccessKeyProperty,
            new Binding("RecognizesAccessKey")
            {
                RelativeSource = new RelativeSource(
                    RelativeSourceMode.FindAncestor, typeof(ContentPresenter), 1)
            });
        // Content par l'ancêtre présentateur, jamais par Binding()
        // sur l'item : activer un binding sur un item énumérable
        // hostile fait créer une EnumerableCollectionView
        // (énumération) par le moteur pendant InstantiateTree.
        presentateur.SetBinding(ContentPresenter.ContentProperty,
            new Binding("Content")
            {
                RelativeSource = new RelativeSource(
                    RelativeSourceMode.FindAncestor, typeof(ContentPresenter), 1)
            });
        presentateur.SetValue(ContentPresenter.ContentTemplateProperty, templateConsommateur);
        var enveloppe = new DataTemplate { VisualTree = presentateur };
        enveloppe.Seal();
        Enveloppes.Add(templateConsommateur, enveloppe);
        return enveloppe;
    }

    private static DataTemplate? TrouverTemplateImplicite(FrameworkElement element, Type type)
    {
        try
        {
            for (Type? t = type; t != null && t != typeof(object); t = t.BaseType)
            {
                DataTemplate? trouve = TrouverDansPortee(element, new DataTemplateKey(t));
                if (trouve != null) return trouve;
            }
        }
        catch { /* Type exotique : aucun template retrouvé. */ }
        return null;
    }

    private static DataTemplate? TrouverDansPortee(FrameworkElement depart, DataTemplateKey cle)
    {
        DependencyObject? noeud = depart;
        for (int pas = 0; noeud != null && pas < 1000; pas++)
        {
            if (noeud is FrameworkElement element)
            {
                if (TemplateDansDictionnaire(element.Resources, cle) is DataTemplate t1) return t1;
                Style? style = element.Style;
                if (style != null && TemplateDansDictionnaire(style.Resources, cle) is DataTemplate t2) return t2;
                if (element is Control controle
                    && TemplateDansDictionnaire(controle.Template?.Resources, cle) is DataTemplate t3) return t3;
                noeud = LogicalTreeHelper.GetParent(element)
                    ?? element.TemplatedParent
                    ?? VisualTreeHelper.GetParent(element);
            }
            else if (noeud is FrameworkContentElement contenu)
            {
                if (TemplateDansDictionnaire(contenu.Resources, cle) is DataTemplate t4) return t4;
                Style? style = contenu.Style;
                if (style != null && TemplateDansDictionnaire(style.Resources, cle) is DataTemplate t5) return t5;
                noeud = LogicalTreeHelper.GetParent(contenu);
            }
            else if (noeud is Visual visuel)
            {
                noeud = VisualTreeHelper.GetParent(visuel);
            }
            else if (noeud is System.Windows.Media.Media3D.Visual3D visuel3d)
            {
                noeud = VisualTreeHelper.GetParent(visuel3d);
            }
            else
            {
                break;
            }
        }
        try
        {
            return SondeDetacheeAppSysteme.TryFindResource(cle) as DataTemplate;
        }
        catch { return null; }
    }

    private static DataTemplate? TemplateDansDictionnaire(ResourceDictionary? dictionnaire, DataTemplateKey cle)
    {
        if (dictionnaire == null) return null;
        try
        {
            return dictionnaire.Contains(cle) ? dictionnaire[cle] as DataTemplate : null;
        }
        catch { return null; }
    }

    private static bool CleTemplateImplicite(FrameworkElement element, Type type)
    {
        // Garde par principe : un sélecteur ne lève jamais
        // pendant Measure, quel que soit le type d'item
        // (interface exotique, type générique ouvert...).
        if (type == typeof(object)) return false;
        try
        {
            return SondeTemplateImpliciteNative(element, new DataTemplateKey(type));
        }
        catch
        {
            return false;
        }
    }

    // Sonde d'implicite alignée sur la portée native
    // (VAL-60, sources WPF FindTemplateResourceInternal /
    // FindTemplateResourceInTree) : par nœud FrameworkParent
    // (logique -> TemplatedParent -> visuel), les
    // dictionnaires sondés par le natif — ressources
    // d'instance, ressources du Style SANS BasedOn
    // (GetStyleResourceDictionary lit Style._resources
    // seulement), ressources du Template du contrôle — puis
    // Application + SystemResources. L'ancienne marche
    // ChercherSansTrace suivait les BasedOn (sur-ensemble :
    // sonde vraie, sélecteur rend null, le natif ne trouve
    // rien et le template par défaut non gardé affiche
    // l'item hostile) et manquait les Template.Resources
    // des ancêtres comme SystemResources. Sondes Contains
    // sans trace ; la portée App/Système passe par un
    // Border détaché (IsLoaded faux = aucun Warning 9,
    // FindResourceInternal ne trace que si IsLoaded).
    // Résidu documenté : un DataTemplateKey niché dans
    // ThemeStyle.Resources n'est pas sondé (aucun patron
    // connu ; les clés au niveau du dictionnaire de thème
    // sont couvertes par la sonde détachée).
    private static readonly Border SondeDetacheeAppSysteme = new Border();

    private static bool SondeTemplateImpliciteNative(FrameworkElement depart, DataTemplateKey cle)
    {
        DependencyObject? noeud = depart;
        for (int pas = 0; noeud != null && pas < 1000; pas++)
        {
            if (noeud is FrameworkElement element)
            {
                if (DictionnaireContientTemplate(element.Resources, cle)) return true;
                Style? style = element.Style;
                if (style != null && DictionnaireContientTemplate(style.Resources, cle)) return true;
                if (element is Control controle
                    && DictionnaireContientTemplate(controle.Template?.Resources, cle)) return true;
                noeud = LogicalTreeHelper.GetParent(element)
                    ?? element.TemplatedParent
                    ?? VisualTreeHelper.GetParent(element);
            }
            else if (noeud is FrameworkContentElement contenu)
            {
                if (DictionnaireContientTemplate(contenu.Resources, cle)) return true;
                Style? style = contenu.Style;
                if (style != null && DictionnaireContientTemplate(style.Resources, cle)) return true;
                noeud = LogicalTreeHelper.GetParent(contenu);
            }
            else if (noeud is Visual visuel)
            {
                noeud = VisualTreeHelper.GetParent(visuel);
            }
            else if (noeud is System.Windows.Media.Media3D.Visual3D visuel3d)
            {
                noeud = VisualTreeHelper.GetParent(visuel3d);
            }
            else
            {
                break;
            }
        }
        try
        {
            return SondeDetacheeAppSysteme.TryFindResource(cle) is DataTemplate;
        }
        catch
        {
            return false;
        }
    }

    private static bool DictionnaireContientTemplate(ResourceDictionary? dictionnaire, DataTemplateKey cle)
    {
        if (dictionnaire == null) return false;
        try
        {
            return dictionnaire.Contains(cle) && dictionnaire[cle] is DataTemplate;
        }
        catch
        {
            return false;
        }
    }

    internal static DataTemplate CreerTemplate(bool acces, bool chemin)
    {
        var texte = new FrameworkElementFactory(acces ? typeof(AccessText) : typeof(TextBlock));
        var liaison = new MultiBinding { Converter = new TexteAfficheGardeConverter() };
        // Item par Content de l'ancêtre présentateur :
        // Binding() activerait le binding sur l'item
        // lui-même (énumération hostile, journal 60).
        liaison.Bindings.Add(new Binding("Content")
        {
            RelativeSource = new RelativeSource(
                RelativeSourceMode.FindAncestor, typeof(ContentPresenter), 1)
        });
        if (chemin)
        {
            liaison.Bindings.Add(new Binding("DisplayMemberPath")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ItemsControl), 1)
            });
            liaison.Bindings.Add(new Binding("ItemStringFormat")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ItemsControl), 1)
            });
        }
        else
        {
            // Positions [1]/[2] gardées pour le convertisseur,
            // valeurs constantes vides (le présentateur n'a
            // ni DisplayMemberPath ni ItemStringFormat).
            // Source constante, pas un Path Self : un Path
            // « DisplayMemberPath » sur TextBlock/AccessText
            // trace Warning 40 à chaque conteneur (sortie
            // VS de Samuel, 2026-12-06).
            liaison.Bindings.Add(new Binding { Source = string.Empty });
            liaison.Bindings.Add(new Binding { Source = string.Empty });
        }
        // Présentateurs de contenu (Button/Card/Expander...) :
        // pas d'ItemsControl ancêtre, le format vient du
        // ContentStringFormat du présentateur (parité
        // DefaultTemplate natif).
        liaison.Bindings.Add(new Binding("ContentStringFormat")
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ContentPresenter), 1)
        });
        texte.SetBinding(acces ? AccessText.TextProperty : TextBlock.TextProperty, liaison);
        var template = new DataTemplate { VisualTree = texte };
        template.Seal();
        return template;
    }
}

// Présentateur de contenu gardé (VAL-62, T2) : un
// template consommateur dont un Binding à chemin nommé
// vise une propriété absente sur un item énumérable
// hostile fait énumérer l'item par le moteur de binding
// (PropertyPathWorker.ReplaceItem ->
// CollectionViewSource.GetDefaultCollectionView ->
// EnumerableCollectionView.LoadSnapshotCore, hors
// try/catch) pendant ApplyTemplate, donc pendant
// Measure : l'exception partait vers le Dispatcher.
// Ce présentateur force l'application du template dans
// OnPropertyChanged (le point où l'héritage et la
// réactivation des bindings se produisent) sous
// try/catch, avec filets Measure/Arrange : en cas
// d'échec, repli sur le template texte gardé (ou
// aucun template si le contenu est un élément visuel,
// qui s'affiche lui-même). Le rendu normal est celui
// du présentateur natif.
/// <summary>Présentateur de contenu gardé : applique le template sous garde et replie sur un texte gardé si l'activation des bindings lève (item hostile).</summary>
public class GuardedContentPresenter : ContentPresenter
{
    internal static bool EstTemplateRepli(DataTemplate? template)
        => ReferenceEquals(template, RepliItem)
            || ReferenceEquals(template, RepliContenu)
            || ReferenceEquals(template, RepliItemAcces)
            || ReferenceEquals(template, RepliContenuAcces);

    private static readonly DataTemplate RepliItem =
        SelecteurTexteAfficheGarde.CreerTemplate(acces: false, chemin: true);
    private static readonly DataTemplate RepliContenu =
        SelecteurTexteAfficheGarde.CreerTemplate(acces: false, chemin: false);
    private static readonly DataTemplate RepliItemAcces =
        SelecteurTexteAfficheGarde.CreerTemplate(acces: true, chemin: true);
    private static readonly DataTemplate RepliContenuAcces =
        SelecteurTexteAfficheGarde.CreerTemplate(acces: true, chemin: false);

    private bool _repliEnCours;
    private bool _rechoixEnCours;
    // Repli par contenu (R-07) : le repli ne doit pas
    // coller au présentateur — un conteneur recyclé vers
    // un contenu sain (ou un DataContext redevenu sain)
    // doit retrouver le template consommateur.
    private bool _repliActif;
    private DataTemplate? _templateSauve;
    private bool _restaurationEnCours;
    /// <summary>GuardedContentPresenter().</summary>
    public GuardedContentPresenter()
    {
        // AK-01 (journaux 62-63) : aucun maillon ne posait
        // AccessKeyPressedEventArgs.Target sur la chaîne
        // AccessText -> présentateur -> ListBoxItem (le
        // ListBoxItem natif n'enregistre aucun handler
        // AccessKeyPressed — source ListBoxItem.cs relue ;
        // TabItem/ButtonBase/ComboBoxItem posent Target par
        // handler de classe, ListBoxItem non). Le
        // présentateur pose Target = ListBoxItem ancêtre,
        // et seulement lui : poser Target avant le handler
        // TabItem casse sa logique de portée (source
        // TabItem.OnAccessKeyPressed : Target déjà posé +
        // onglet non sélectionné -> Scope = TabItem,
        // Handled = true — la touche P sortait de la
        // portée fenêtre au journal 63). Tout autre
        // ancêtre focusable a son handler natif : ne pas
        // préempter.
        AddHandler(AccessKeyManager.AccessKeyPressedEvent,
            new AccessKeyPressedEventHandler(SurAccessKeyPressed));
    }

    // Cible mnémonique en attente : le handler ci-dessous pose
    // Target = ListBoxItem ; AccessKeyManager focalise ensuite
    // la cible. Le ListBox natif ne fait suivre la sélection au
    // focus que si le focus vient de l'intérieur de la liste
    // (ListBox.OnGotKeyboardFocus, sources WPF : OldFocus dans
    // la liste ou la liste elle-même, et clavier dernier
    // périphérique) — un mnémonique venu de l'extérieur focalise
    // sans sélectionner. La cible posée ici est consommée par le
    // handler GotKeyboardFocus de ListBoxCustom, qui applique la
    // sélection clavier native (MakeKeyboardSelection). Effacée
    // au tick Background suivant : une sonde d'enregistrement
    // (GetInfoForElement lève aussi l'événement) sans activation
    // ne laisse aucune cible pendante.
    private static WeakReference<Controls.ListBoxItem>? _cibleMnemonique;

    internal static bool ConsommerCibleMnemonique(Controls.ListBoxItem item)
    {
        if (_cibleMnemonique != null
            && _cibleMnemonique.TryGetTarget(out Controls.ListBoxItem? cible)
            && ReferenceEquals(cible, item))
        {
            _cibleMnemonique = null;
            return true;
        }
        return false;
    }

    private void SurAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        if (e.Handled || e.Scope != null || e.Target != null) return;
        DependencyObject? noeud = ParentVisuel(this) ?? TemplatedParent;
        while (noeud != null)
        {
            if (noeud is Controls.ListBoxItem item && item.Focusable && item.IsEnabled)
            {
                e.Target = item;
                _cibleMnemonique = new WeakReference<Controls.ListBoxItem>(item);
                Controls.ListBoxItem cible = item;
                item.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(() =>
                    {
                        if (_cibleMnemonique != null
                            && _cibleMnemonique.TryGetTarget(out Controls.ListBoxItem? pendante)
                            && ReferenceEquals(pendante, cible))
                            _cibleMnemonique = null;
                    }));
                return;
            }
            if (noeud is UIElement focusable && focusable.Focusable)
                return;
            noeud = ParentVisuel(noeud) ?? (noeud as FrameworkElement)?.TemplatedParent;
        }
    }

    private static DependencyObject? ParentVisuel(DependencyObject noeud)
        => noeud is Visual visuel ? VisualTreeHelper.GetParent(visuel) : null;

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        // Ceinture : OnPreApplyTemplate n'est pas virtuel (interne
        // au cadre, CS0115) — le dernier point avant BuildVisualTree
        // est le changement de Template lui-même : EnsureTemplate
        // pose Template (déclenche ce callback) AVANT
        // ApplyTemplateContent dans le même ApplyTemplate (sources
        // WPF). Si la valeur posée est le DefaultTemplate natif —
        // choix contourné, cycle « current », binding tardif — elle
        // est remplacée ici par le repli gardé, avant toute
        // construction. TemplateProperty est interne au cadre : la
        // propriété est reconnue par son nom, et la pose passe par
        // e.Property lui-même.
        if (e.Property.Name == "Template"
            && e.NewValue is DataTemplate nouveauTemplate
            && EstTemplateDefautNatif(nouveauTemplate)
            && !_ceintureTemplateEnCours)
        {
            DiagPreApplyDefaut++;
            DiagCeintureDernier = "contenu=" + (Content?.GetType().Name ?? "null")
                + " selecteur=" + (ContentTemplateSelector?.GetType().Name ?? "null");
            _ceintureTemplateEnCours = true;
            try
            {
                SetCurrentValue(e.Property,
                    ChoisirRepliTemplate(pariteDefautNatif: SelecteurConsommateurPresent()));
            }
            catch { /* Jamais d'exception dans un callback DP. */ }
            finally { _ceintureTemplateEnCours = false; }
        }
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        if (e.Property == ContentProperty
            || e.Property == ContentTemplateProperty
            || e.Property == ContentTemplateSelectorProperty
            || e.Property == DataContextProperty)
        {
            if (_restaurationEnCours || _repliEnCours || _rechoixEnCours)
            {
                // Pose interne (restauration ou repli) :
                // l'appelant applique le template.
                base.OnPropertyChanged(e);
                return;
            }
            if (e.Property == ContentTemplateProperty)
            {
                // Template consommateur (re)posé : sortie
                // de repli, c'est le nouveau template de
                // référence.
                _repliActif = false;
                _templateSauve = e.NewValue as DataTemplate;
            }
            else if (_repliActif)
            {
                // Contenu/contexte/sélecteur changé en
                // repli : restaurer le template d'origine
                // et retenter l'application gardée.
                _restaurationEnCours = true;
                try { SetCurrentValue(ContentTemplateProperty, _templateSauve); }
                catch { /* Restauration au mieux. */ }
                finally { _restaurationEnCours = false; }
                _repliActif = false;
            }
            // Fenêtre sélecteur null (UIA-11, journal 62 ;
            // mécanisme corrigé au journal 63) : pendant
            // l'activation des bindings du template, Content
            // peut arriver avant ContentTemplateSelector —
            // ChooseTemplate choisirait alors le
            // DefaultTemplate natif, dont l'expansion appelle
            // ToString() sans garde pendant Measure. Repli
            // préemptif sur le template texte gardé via
            // ContentTemplate (mécanisme Replier existant :
            // _repliActif + _templateSauve, restauration dès
            // que le sélecteur ou un template consommateur
            // arrive). Ne jamais écrire ContentTemplate-
            // Selector ici : le SetCurrentValue du push 63
            // pendant l'activation du binding TemplatedParent
            // cassait la livraison du sélecteur (journal 63 :
            // présentateurs figés en mode contenu —
            // DisplayMemberPath/ItemStringFormat/sélecteur
            // consommateur ignorés, UIA-11/VAL-60/61/62,
            // UIA-12). Le binding du sélecteur reste intact ;
            // sa livraison restaure le choix normal.
            if (ContentTemplate == null && ContentTemplateSelector == null
                && Content != null
                && Content is not FrameworkElement && Content is not FrameworkContentElement)
            {
                Replier();
            }
            try
            {
                base.OnPropertyChanged(e);
            }
            catch
            {
                Replier();
                return;
            }
            // VAL-62 : ApplyTemplateContent (instanciation + activation
            // des bindings du template consommateur) court dans
            // FrameworkElement.ApplyTemplate AVANT OnApplyTemplate et
            // MeasureOverride — ni le filet MeasureOverride ni
            // l'override OnApplyTemplate ne voient l'exception quand le
            // présentateur naît non chargé pendant une passe de layout.
            // Forcer l'application ici, sous garde, quel que soit
            // IsLoaded : le choix AccessText/TextBlock figé trop tôt
            // (AK-01) est corrigé par le re-choix sur changement de
            // RecognizesAccessKey ci-dessous.
            try
            {
                ApplyTemplate();
            }
            catch
            {
                Replier();
            }
            // Invariant post-base : le repli préemptif ci-dessus couvre
            // les OnPropertyChanged, mais ChooseTemplate peut aussi être
            // appelé par OnApplyTemplate / MeasureOverride du cadre
            // (cache DefaultTemplate posé sans exception, construit au
            // MeasureCore suivant — pile journal 64). Réimposer
            // l'invariant après chaque base : contenu non visuel sans
            // template ni sélecteur -> repli texte gardé, jamais
            // DefaultTemplate.
            AssurerRepliSiFenetreNull(sonderToujours: true);
        }
        else if (e.Property == RecognizesAccessKeyProperty)
        {
            base.OnPropertyChanged(e);
            // AK-01 : repli posé avant la résolution de
            // RecognizesAccessKey (TextBlock figé, recognizes=True
            // ensuite) — le re-choix sélecteur ci-dessous exige
            // ContentTemplate == null et ne voyait pas le repli.
            // Re-choisir le repli avec la valeur résolue (AccessText si
            // marqueur).
            if (_repliActif && !_repliEnCours)
                Replier();
            // Re-choix AK-01 : le template a pu être
            // appliqué (forcé ci-dessus) avant la
            // résolution de RecognizesAccessKey ; si un
            // enfant de sélecteur existe déjà, basculer le
            // sélecteur pour re-choisir AccessText/TextBlock
            // avec la valeur résolue.
            if (!_repliEnCours && !_rechoixEnCours
                && ContentTemplate == null && ContentTemplateSelector != null
                && VisualTreeHelper.GetChildrenCount(this) > 0)
            {
                DataTemplateSelector selecteur = ContentTemplateSelector;
                _rechoixEnCours = true;
                try
                {
                    SetCurrentValue(ContentTemplateSelectorProperty, null);
                    SetCurrentValue(ContentTemplateSelectorProperty, selecteur);
                    ApplyTemplate();
                }
                catch
                {
                    Replier();
                }
                finally
                {
                    _rechoixEnCours = false;
                }
            }
        }
        else
        {
            base.OnPropertyChanged(e);
        }
    }

    // Choix de template gardé : ChooseTemplate est protected
    // virtual (sources WPF, ContentPresenter.cs) et n'est appelé
    // que par EnsureTemplate, lui-même appelé par
    // OnPreApplyTemplate juste avant la construction de l'arbre
    // dans le même ApplyTemplate. Toutes nos sondes antérieures
    // lisaient l'état à OnPropertyChanged / OnApplyTemplate /
    // MeasureOverride — trop tôt (la boucle EnsureTemplate
    // repose DataContext = Content, ce qui peut changer les
    // bindings ContentTemplate/Selector entre la sonde et le
    // choix) ou trop tard (OnApplyTemplate et MeasureOverride
    // courent après BuildVisualTree). C'est pourquoi DIAG-UIA11
    // rendait « aucun » pendant que le cache DefaultTemplate se
    // posait. Le choix est donc gardé à sa source : résultat du
    // cadre conservé tel quel (template consommateur, sélecteur
    // consommateur, template implicite, templates String/
    // AccessText/XmlNode/UIElement natifs), sauf le
    // DefaultTemplate natif (expansion ToString non gardée
    // pendant Measure) et un résultat null sur contenu non
    // visuel, remplacés par le template texte gardé. Un
    // sélecteur qui lève replie aussi (aucun throw ne doit
    // sortir de Measure). Compteurs journal-seulement (journal
    // 68 : le DefaultTemplate a encore construit malgré
    // l'override — nommer le chemin : choix jamais appelé, base
    // non-défaut, ou Template posé hors choix). Lus par
    // réflexion par les scénarios (DIAG-UIA11), jamais par le
    // produit.
    internal static int DiagChoixTotal;
    internal static int DiagChoixBaseDefaut;
    internal static int DiagChoixSubstitue;
    internal static int DiagPreApplyDefaut;
    internal static string DiagDernierChoix = "aucun";
    internal static string DiagChoixHostile = "aucun";

    // Template et TemplateProperty sont internes au
    // cadre : lecture par le DP retrouvé par nom.
    private static readonly DependencyProperty? ProprieteTemplate =
        typeof(FrameworkElement).GetField("TemplateProperty",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            ?.GetValue(null) as DependencyProperty;

    private DataTemplate? TemplateCourant()
        => ProprieteTemplate != null ? GetValue(ProprieteTemplate) as DataTemplate : null;
    internal static string DiagMesureHostile = "aucun";
    internal static string DiagCeintureDernier = "aucun";
    internal static int DiagMesureDefaut;
    internal static string DiagMesureDefautDernier = "aucun";
    private bool _ceintureTemplateEnCours;

    // Journal-seulement : état du conteneur d'un item hostile
    // juste après PrepareContentControl, avant la ceinture style
    // de PrepareContainerForItemOverride — nomme la branche
    // d'ApplyItemContainerStyle qui a laissé le template par
    // défaut (lu par réflexion par les scénarios).
    internal static string DiagPreparationHostile = "aucun";

    /// <inheritdoc/>
    protected override DataTemplate ChooseTemplate()
    {
        DiagChoixTotal++;
        DataTemplate? choisi;
        try
        {
            choisi = base.ChooseTemplate();
        }
        catch
        {
            DiagChoixSubstitue++;
            DiagDernierChoix = "selecteur-leve";
            return ChoisirRepliTemplate();
        }
        DiagDernierChoix = "base=" + (choisi?.GetType().Name ?? "null")
            + " selecteur=" + (ContentTemplateSelector?.GetType().Name ?? "null")
            + " contenu=" + (Content?.GetType().Name ?? "null");
        if (Content != null && Content.GetType().Name.Contains("Hostile"))
        {
            DiagChoixHostile = "base=" + (choisi?.GetType().Name ?? "null")
                + " selecteur=" + (ContentTemplateSelector?.GetType().Name ?? "null")
                + " templateAvant=" + (TemplateCourant()?.GetType().Name ?? "null")
                + " contenu=" + Content.GetType().Name;
        }
        if (Content is FrameworkElement || Content is FrameworkContentElement)
            return choisi!;
        if (Content == null)
        {
            // Contenu null : la base rend aussi le
            // DefaultTemplate (DefaultSelector retombe
            // dessus) — substitué comme les autres cas
            // (journal 70 : 114 poses Template=
            // DefaultTemplate venaient de ce retour
            // anticipé non compté).
            if (choisi != null && EstTemplateDefautNatif(choisi))
            {
                DiagChoixBaseDefaut++;
                DiagChoixSubstitue++;
                return ChoisirRepliTemplate();
            }
            return choisi!;
        }
        if (choisi == null || EstTemplateDefautNatif(choisi))
        {
            if (choisi != null) DiagChoixBaseDefaut++;
            DiagChoixSubstitue++;
            return ChoisirRepliTemplate(pariteDefautNatif: SelecteurConsommateurPresent());
        }
        return choisi;
    }

    // Un sélecteur consommateur est-il en place (ni le
    // gardé, ni le DisplayMember natif) ? Son null
    // retombe nativement sur le DefaultTemplate :
    // ToString SANS DisplayMemberPath ni
    // ItemStringFormat (VAL-60, journal 68 : le repli
    // formaté rendait « Juliett ! » là où le natif
    // rend « Juliett »).
    private bool SelecteurConsommateurPresent()
    {
        DataTemplateSelector? selecteur = ContentTemplateSelector;
        return selecteur != null
            && selecteur is not SelecteurTexteAfficheGarde
            && !TexteAfficheGarde.EstSelecteurNatif(selecteur);
    }

    private static bool EstTemplateDefautNatif(DataTemplate template)
        => template.GetType().FullName
            == "System.Windows.Controls.ContentPresenter+DefaultTemplate";

    // VAL-62 (journal 59, Crash) : l'application du
    // template consommateur se fait dans
    // FrameworkElement.MeasureCore (ApplyTemplate ->
    // OnApplyTemplate), AVANT MeasureOverride — le
    // filet MeasureOverride ne voyait jamais
    // l'exception d'activation des bindings
    // (PropertyPathWorker -> EnumerableCollectionView
    // sur item énumérable hostile) quand le
    // présentateur naissait non chargé pendant une
    // passe de layout (IsLoaded faux, ApplyTemplate
    // forcé sauté dans OnPropertyChanged). Garde sur
    // le canal que le cadre appelle directement :
    // échec d'application -> repli texte gardé, puis
    // le repli s'applique dans le même MeasureCore.
    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        AssurerRepliSiFenetreNull();
        try
        {
            base.OnApplyTemplate();
        }
        catch
        {
            Replier();
        }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Content != null && Content.GetType().Name.Contains("Hostile"))
        {
            DiagMesureHostile = "template=" + (TemplateCourant()?.GetType().Name ?? "null")
                + " enfants=" + VisualTreeHelper.GetChildrenCount(this)
                + " selecteur=" + (ContentTemplateSelector?.GetType().Name ?? "null")
                + " contenu=" + Content.GetType().Name;
        }
        {
            DataTemplate? templateMesure = TemplateCourant();
            if (templateMesure != null && EstTemplateDefautNatif(templateMesure))
            {
                DiagMesureDefaut++;
                DiagMesureDefautDernier = "contenu=" + (Content?.GetType().Name ?? "null")
                    + " enfants=" + VisualTreeHelper.GetChildrenCount(this)
                    + " selecteur=" + (ContentTemplateSelector?.GetType().Name ?? "null");
            }
        }
        AssurerRepliSiFenetreNull();
        try
        {
            return base.MeasureOverride(constraint);
        }
        catch
        {
            Replier();
            try { return base.MeasureOverride(constraint); }
            catch { return new Size(0, 0); }
        }
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        AssurerRepliSiFenetreNull();
        try
        {
            return base.ArrangeOverride(arrangeBounds);
        }
        catch
        {
            Replier();
            try { return base.ArrangeOverride(arrangeBounds); }
            catch { return arrangeBounds; }
        }
    }

    // Invariant présentateur (UIA-11) : un contenu non visuel ne
    // doit jamais rencontrer ChooseTemplate avec ContentTemplate
    // et ContentTemplateSelector tous deux null — le cadre
    // choisirait son DefaultTemplate, dont l'expansion appelle
    // ToString() sans garde pendant Measure. Repli texte gardé
    // (Replier : restauration automatique dès qu'un sélecteur ou
    // un template consommateur arrive). Appelé à chaque point
    // d'entrée du cadre qui peut appeler ChooseTemplate
    // (OnPropertyChanged, OnApplyTemplate, MeasureOverride,
    // ArrangeOverride). Piège journal-seulement : dernier état
    // d'invariant rompu vu par un point d'entrée du cadre, lu
    // par le scénario après Realize pour nommer la fenêtre
    // exacte où le cache DefaultTemplate a pu se poser.
    // Assertions inchangées.
    internal static string? DiagDernierInvariant;

    private void AssurerRepliSiFenetreNull(bool sonderToujours = false)
    {
        if (_repliEnCours || _restaurationEnCours || _rechoixEnCours) return;
        if (ContentTemplate == null
            && Content != null
            && Content is not FrameworkElement && Content is not FrameworkContentElement)
        {
            // Sonde bornée : post-base (choix de template
            // imminent) toujours ; aux autres points
            // d'entrée, seulement sans enfant construit
            // (cache pas encore choisi) — la sonde relance
            // SelectTemplate (marches de ressources) et ne
            // doit pas coûter à chaque Measure.
            if (!sonderToujours && VisualTreeHelper.GetChildrenCount(this) > 0
                && ContentTemplateSelector != null)
                return;
            // Sonde sélecteur : l'invariant « template et sélecteur null
            // » n'a jamais été vu rompu (DIAG aucun) alors que le cache
            // DefaultTemplate se posait — le sélecteur présent rendait
            // null (ou levait, le cadre retombant sur DefaultTemplate).
            // Sonder le sélecteur : résultat null du sélecteur gardé sur
            // contenu non visuel -> repli (le gardé ne rend null que
            // pour item null/visuel, exclus ici) ; résultat null d'un
            // sélecteur consommateur -> DIAG seulement (parité implicite
            // native préservée).
            DataTemplateSelector? selecteur = ContentTemplateSelector;
            bool selecteurRendNull = selecteur == null;
            if (selecteur != null)
            {
                try { selecteurRendNull = selecteur.SelectTemplate(Content, this) == null; }
                catch { selecteurRendNull = true; }
            }
            if (selecteurRendNull)
            {
                DiagDernierInvariant =
                    $"invariant rompu : content={Content.GetType().Name} selecteur={selecteur?.GetType().Name ?? "null"} parent={TemplatedParent?.GetType().Name ?? "null"} charge={IsLoaded} enfants={VisualTreeHelper.GetChildrenCount(this)} repliActif={_repliActif}";
                if (selecteur == null || selecteur is SelecteurTexteAfficheGarde)
                    Replier();
            }
        }
    }

    // Template texte gardé applicable à l'état courant
    // (mode item/contenu, AccessText si marqueur) :
    // partagé par Replier (pose ContentTemplate) et
    // ChooseTemplate (rend le template sans le poser —
    // EnsureTemplate pose Template lui-même, et
    // l'arrivée ultérieure d'un sélecteur re-choisit par
    // le canal natif _templateIsCurrent).
    private DataTemplate ChoisirRepliTemplate(bool pariteDefautNatif = false)
    {
        // Parité DefaultTemplate : le sélecteur consommateur a rendu
        // null, le cadre retomberait sur son expansion ToString nue
        // — ni DisplayMemberPath ni ItemStringFormat ne s'y
        // appliquent. Le repli contenu (chemin null) rend le même
        // texte, gardé, avec AccessText si marqueur
        // (DoDefaultExpansion crée aussi un AccessText quand
        // RecognizesAccessKey).
        bool item = false;
        try
        {
            FrameworkElement? parent = TemplatedParent as FrameworkElement;
            item = parent is ItemsControl
                || (parent != null
                    && ItemsControl.ItemsControlFromItemContainer(parent) != null);
        }
        catch { /* Détection au mieux : repli contenu. */ }
        if (pariteDefautNatif) item = false;
        bool acces = false;
        try
        {
            acces = RecognizesAccessKey
                && SelecteurTexteAfficheGarde.TexteContientMarqueurAcces(
                    Content, this,
                    item ? ItemsControl.ItemsControlFromItemContainer(TemplatedParent as FrameworkElement) : null,
                    item);
        }
        catch { /* Repli sans accès ci-dessous. */ }
        return item
            ? (acces ? RepliItemAcces : RepliItem)
            : (acces ? RepliContenuAcces : RepliContenu);
    }

    private void Replier()
    {
        if (_repliEnCours) return;
        _repliEnCours = true;
        try
        {
            if (!_repliActif)
            {
                _templateSauve = ContentTemplate;
                _repliActif = true;
            }
            if (Content is FrameworkElement || Content is FrameworkContentElement)
            {
                SetCurrentValue(ContentTemplateProperty, null);
                return;
            }
            DataTemplate repli = ChoisirRepliTemplate();
            if (!ReferenceEquals(ContentTemplate, repli))
                SetCurrentValue(ContentTemplateProperty, repli);
            try { ApplyTemplate(); }
            catch { /* Le repli texte gardé ne lève pas par construction. */ }
        }
        catch { /* Repli au mieux : Measure/Arrange filets bornent la suite. */ }
        finally
        {
            _repliEnCours = false;
        }
    }
}

// Convertisseur du template gardé : [0] item, [1]
// DisplayMemberPath, [2] ItemStringFormat. Résout la valeur
// brute par la résolution gardée du ComboBox, puis applique
// le format à la valeur (comme le Binding natif) avec la
// culture du binding ; format invalide -> texte brut.
internal sealed class TexteAfficheGardeConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        object? item = values.Length > 0 ? values[0] : null;
        string? chemin = values.Length > 1 ? values[1] as string : null;
        string? format = values.Length > 2 ? values[2] as string : null;
        if (string.IsNullOrEmpty(format) && values.Length > 3)
            format = values[3] as string;
        object? valeur = ComboBoxCustom.ResoudreValeurAffiche(item, chemin);
        if (valeur == null) return string.Empty;
        // F01 : format amplificateur refusé avant application
        // (repli texte brut ci-dessous), sortie formatée
        // tronquée au plafond d'affichage.
        if (!string.IsNullOrEmpty(format)
            && BornesSecurite.FormatCompositeSur(format))
        {
            try
            {
                return BornesSecurite.TronquerSortieFormat(
                    string.Format(culture, format, valeur));
            }
            catch
            {
                // Format invalide OU IFormattable hostile dont
                // ToString(format) lève autre chose qu'une
                // FormatException : texte brut, comme un Binding
                // dont le StringFormat échoue retombe sur la
                // valeur convertie.
            }
        }
        try
        {
            return valeur.ToString() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Ancien nom français de GuardedContentPresenter (rapport
/// Samuel 2026-12-16 : noms français interdits dans l'API
/// publique). Alias obsolète, même comportement.
/// </summary>
[Obsolete("Use GuardedContentPresenter instead.")]
public sealed class PresentateurContenuGarde : GuardedContentPresenter
{
}
