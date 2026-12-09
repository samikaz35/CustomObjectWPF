// CustomObjectWPF — TabControlCustom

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
/// Position de la barre d'onglets du TabControlCustom
/// (comme Visibility en WPF : des options prédéfinies, pas du texte libre).
/// </summary>
public enum TabPosition
{
    /// <summary>Top.</summary>
    Top,    // Onglets en haut (défaut)
    /// <summary>Bottom.</summary>
    Bottom, // Onglets en bas
    /// <summary>Left.</summary>
    Left,   // Onglets à gauche (verticaux)
    /// <summary>Right.</summary>
    Right   // Onglets à droite (verticaux)
}

// ========================================================================
// COMMENT ÇA MARCHE (lis-moi avant d'utiliser le contrôle)
// ========================================================================
// TabControlCustom, c'est le TabControl de WPF avec juste le style refait :
// TOUT le comportement vient de la classe de base (Controls.TabControl).
// Tu n'as donc rien à apprendre de nouveau pour l'utiliser.
//
// 1) AJOUTER DES ONGLETS (en XAML — exactement comme un TabControl normal) :
//      <custom:TabControlCustom>
//          <TabItem Header="Accueil">
//              <TextBlock Text="Contenu de l'accueil" />
//          </TabItem>
//          <TabItem Header="Paramètres">
//              <StackPanel>
//                  <!-- tes contrôles -->
//              </StackPanel>
//          </TabItem>
//      </custom:TabControlCustom>
//    Chaque <TabItem> = un bouton d'onglet (son Header = le titre affiché)
//    + une page (son Content = ce qui s'affiche quand on clique dessus).
//    Le contenu de chaque TabItem est affiché TEL QUEL, sans transformation :
//    mets-y n'importe quel contrôle (TextBox, ListBox, Grid, tes customs...).
//    Tu peux aussi remplir les onglets en code :
//      monTabControl.Items.Add(new TabItem { Header = "Aide", Content = ... });
//    ou lier une liste : ItemsSource = maListe (avec ItemTemplate /
//    ContentTemplate si tu veux un affichage personnalisé).
//
// 2) CHANGER D'ONGLET EN CODE :
//      monTabControl.SelectedIndex = 1;         // 2e onglet (0 = le 1er)
//      monTabControl.SelectedItem = monTabItem; // l'onglet lui-même
//      int i = monTabControl.SelectedIndex;     // lire l'onglet actif
//    L'événement SelectionChanged (hérité) te prévient quand ça change.
//    Au clavier, les flèches passent d'un onglet à l'autre (hérité aussi).
//
// 3) POSITION DE LA BARRE D'ONGLETS (TabPosition) :
//    Top (défaut) = onglets en haut, Bottom = en bas, Left = à gauche,
//    Right = à droite. Quand tu changes TabPosition, deux choses se
//    passent (RefreshTabPosition) :
//      (a) la propriété de base TabStripPlacement est mise à jour — c'est
//          ELLE que la TabPanel lit pour savoir si les onglets se rangent
//          en ligne (Top/Bottom) ou en colonne (Left/Right) ;
//      (b) la TabPanel est re-dockée dans le DockPanel du template, sans
//          marge côté contenu : les onglets touchent la zone de contenu
//          (avant, 4 px de jour les faisaient "flotter" au-dessus de
//          la carte et ressembler à des boutons).
//    Utilise TabPosition (pas TabStripPlacement directement) : c'est elle
//    qui pilote les deux. Si tu poses TabStripPlacement en XAML, la
//    prochaine mise à jour de TabPosition l'écrasera.
//
// 4) COULEURS DES ONGLETS (comment elles sont appliquées) :
//      - Onglet NON sélectionné : fond = UnselectedTabBackground (gris
//        sombre #FF2D2D2D), texte = UnselectedTabForeground (blanc).
//      - Onglet SÉLECTIONNÉ : fond = SelectedTabBackground (cyan
//        #FF00D1FF), texte = SelectedTabForeground (noir).
//      - Onglet SURVOLÉ (souris dessus, non sélectionné) : fond #FF404040
//        (un peu plus clair que le gris sombre), texte inchangé (blanc
//        sur #FF404040 reste lisible).
//    Technique (comme ListBoxCustom) : le style de l'onglet
//    (ressource XAML TabControlCustomItemStyle) pose les couleurs
//    "non sélectionné" en Setters,
//    et le template de l'onglet a deux triggers — survol PUIS sélection,
//    dans cet ordre : la sélection est ajoutée après, donc elle GAGNE sur
//    le survol. (Si l'ordre était inversé, un onglet choisi survolé
//    reprendrait la couleur de survol.) La bordure de chaque onglet est
//    TabBorderBrush — sauf l'onglet sélectionné, qui prend
//    SelectedTabBorderBrush si elle est définie (sinon TabBorderBrush).
//    Le fond de chaque bouton d'onglet est un Border arrondi
//    (TabCornerRadius, ou CornerRadius si elle est posée — v58),
//    haut de 32 px minimum (TabHeight) pour ne pas
//    être coupé, avec TabSpacing / 2 de marge autour (4 px de jour
//    entre deux onglets par défaut). Le fond de la barre d'onglets,
//    c'est TabBackground (transparent par défaut, v58 : la barre ne
//    peint rien tant que TabBackground n'est pas posée).
//
// 5) ZONE DE CONTENU :
//    C'est une Grille avec deux enfants superposés : un Border vide
//    ("contentBorder") derrière, et un ContentPresenter nommé
//    PART_SelectedContentHost devant — c'est le nom que le TabControl
//    de base cherche pour y afficher le contenu de l'onglet sélectionné
//    (ne pas renommer). Avant la v53, le presenter était ENFANT du
//    Border, donc le néon floutait le texte du contenu (audit RA8.1).
//    Le fond du Border = ContentBackground (blanc), sa bordure
//    = ContentBorderBrush, sinon BorderBrush du contrôle (v58,
//    standard WPF ; épaisseur = BorderThickness), ses coins
//    reprennent TabCornerRadius (ou CornerRadius — v58) (même
//    rayon que les onglets, pour rester cohérent). Le contenu est décalé
//    de Padding (12 par défaut) des bords : change Padding en XAML pour
//    ajuster la marge intérieure.
//
// 6) NÉON :
//    Comme CardCustom : la lueur est appliquée sur le Border de la zone
//    de contenu ("contentBorder"), PAS sur le contrôle entier — sinon le
//    texte des onglets et du contenu deviendrait flou (ClearType
//    désactivé). Le presenter est frère du Border, hors de l'arbre de
//    l'effet, donc le contenu reste net. Neon="True" + NeonColor +
//    NeonRadius (20 par défaut).
// ========================================================================

/// <summary>
/// Onglets (comme un TabControl WPF normal) avec le style refait : boutons
/// d'onglet arrondis, couleurs sélectionné / non sélectionné pilotables,
/// barre d'onglets déplaçable (TabPosition) et néon sur la zone de contenu.
/// Hérite de TabControl : les onglets se définissent en XAML avec des
/// TabItem, SelectedIndex / SelectedItem changent l'onglet actif, le clavier
/// (flèches) fonctionne sans code. Voir le gros commentaire au-dessus de
/// la classe pour le mode d'emploi complet.
/// Template en XAML (Model/TabControlCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59 lot 5C) : les parties nommées PART_...
/// sont le contrat du template (voir [TemplatePart] ci-dessous),
/// dont PART_SelectedContentHost et la TabPanel du contrat natif
/// TabControl. Le style d'onglet est une ressource XAML posée par
/// un setter du style par défaut : un ItemContainerStyle
/// consommateur gagne toujours (voir l'en-tête du fichier XAML).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_TabPanel", Type = typeof(TabPanel))]
[TemplatePart(Name = "PART_ContentBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_SelectedContentHost", Type = typeof(PresentateurContenuGarde))]
public class TabControlCustom : Controls.TabControl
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
        return new TabControlCustomAutomationPeer(this);
    }

    private bool _peerUiaCree;

    // Hôte du contenu sélectionné (UIA, audit équipe B) : le
    // repli gardé de TabItemCustomAutomationPeer.GetChildrenCore
    // s'en sert pour exposer le contenu de l'onglet actif
    // quand la marche de base lève — même rôle que
    // TabControl.SelectedContentPresenter (interne) pour le
    // peer de base.
    internal ContentPresenter? SelectedContentHostUIA =>
        GetTemplateChild("PART_SelectedContentHost") as ContentPresenter;
    // v59 : le template vit en XAML (Model/TabControlCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur TabControlCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie ; ce style
    // est BasedOn le style TabControl de WPF (voir le fichier XAML).
    static TabControlCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TabControlCustom),
            new FrameworkPropertyMetadata(typeof(TabControlCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(TabControlCustom));
        // Sélection gardée (FUZZ-03, T2) : coercitions
        // SelectedItem/Index/Value sans Equals natif.
        SelectionSelectorGarde.AppliquerCoercitions(typeof(TabControlCustom));
        // IsSelected conteneur gardé (R-04).
        SelectionSelectorGarde.EnregistrerHandlersSelection(typeof(TabControlCustom));

        // DisplayMemberPath gardé (audit exhaustif 2026-12-05) :
        // même mécanisme que ListBoxCustom — le sélecteur natif
        // de WPF lie le texte des en-têtes par un Binding
        // PropertyPath qui énumère les items IDictionary sans
        // protection (L2A-02). Le sélecteur gardé couvre aussi
        // les en-têtes : PrepareHeaderedContentControl copie
        // ItemTemplateSelector vers HeaderTemplateSelector du
        // TabItem généré (sources WPF). Voir TexteAfficheGarde
        // (ListBoxCustom.cs).
        DisplayMemberPathProperty.OverrideMetadata(
            typeof(TabControlCustom),
            new FrameworkPropertyMetadata(null, OnDisplayMemberPathChangedGarde));
        ItemStringFormatProperty.OverrideMetadata(
            typeof(TabControlCustom),
            new FrameworkPropertyMetadata(null, OnItemStringFormatChangedGarde));

        // HeaderTemplate dynamique sur TabItem explicite
        // (résiduels 2026-12-06) : coercition pré-commit
        // qui retire notre sélecteur gardé d'en-tête
        // avant que le présentateur ne reçoive le
        // template (le descripteur AddValueChanged
        // arrive après la propagation de liaison, donc
        // après la trace Error 25 — voir
        // TexteAfficheGarde.CoerceHeaderTemplateOnglet).
        // Merge conserve le callback natif de
        // HeaderedContentControl ; la coercition ne
        // touche que notre sélecteur gardé, donc les
        // TabItem d'un TabControl natif (jamais gardés)
        // sont inchangés.
        HeaderedContentControl.HeaderTemplateProperty.OverrideMetadata(
            typeof(Controls.TabItem),
            new FrameworkPropertyMetadata(null, null,
                TexteAfficheGarde.CoerceHeaderTemplateOnglet));
    }

    // Chaînés APRÈS les callbacks natifs (Merge, base
    // d'abord) : voir ListBoxCustom.
    private static void OnDisplayMemberPathChangedGarde(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabControlCustom tabs)
            TexteAfficheGarde.MettreAJourSelecteur(tabs);
    }

    private static void OnItemStringFormatChangedGarde(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabControlCustom tabs)
            TexteAfficheGarde.MettreAJourSelecteur(tabs);
    }

    // Pré-hooks avant UpdateDisplayMemberTemplateSelector
    // natif : échange gardé -> natif (voir ListBoxCustom,
    // crash VAL-60).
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

    // En-tête gardé (TPL-05) : la propagation native
    // ItemTemplateSelector -> HeaderTemplateSelector est
    // sautée quand l'item est le TabItem lui-même
    // (PrepareHeaderedContentControl : item == this,
    // sources WPF) — un Header hostile passait par le
    // DefaultTemplate (ToString sans garde au Measure).
    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        // R-03 : LayoutUpdated natif retiré, refresh gardé armé.
        SelectionSelectorGarde.ApresPreparationConteneur(this);
        if (element is Controls.TabItem onglet)
        {
            TexteAfficheGarde.PoserSelecteurEnTeteGarde(onglet,
                appliquerChemin: !ReferenceEquals(item, element));
            PoserNomUiaSansMarqueur(onglet);
        }
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is Controls.TabItem onglet)
            RetirerNomUiaSansMarqueur(onglet);
        // R-03 : DataContext null avant la pose sentinelle.
        SelectionSelectorGarde.AvantNettoyageConteneur(element);
        base.ClearContainerForItemOverride(element, item);
    }

    // Nom UIA sans marqueur d'accès (AK-01) : le peer
    // d'élément d'un TabItem natif (chemin focus /
    // CreatePeerForElement) est le TabItemAutomationPeer
    // du cadre, qui rend l'en-tête brut (« _Page ») — nos
    // peers d'items retirent le marqueur, mais le chemin
    // élément ne passe pas par eux. Le nom posé
    // AutomationProperties.Name gagne dans GetNameCore de
    // base : on pose le nom sans marqueur quand
    // l'en-tête chaîne en porte un et qu'aucun nom
    // consommateur n'est posé, suivi sur les changements
    // d'en-tête. Un nom consommateur posé ensuite gagne
    // toujours (on ne réécrit que notre propre pose).
    private static readonly DependencyPropertyDescriptor DescripteurEnTete =
        DependencyPropertyDescriptor.FromProperty(
            HeaderedContentControl.HeaderProperty, typeof(Controls.TabItem))!;

    // Rétention du descripteur (même mécanisme que les deux
    // gardes de ListBoxCustom, triage 97c6278) : AddValueChanged
    // range un PropertyChangeTracker à clé FORTE sur le
    // composant dans le dictionnaire statique du descripteur
    // (sources WPF, DependencyObjectPropertyDescriptor) — sans
    // RemoveValueChanged, l'onglet (donc son TabControl, donc
    // sa fenêtre) reste vivant pour toujours. L'ancien
    // appariement PrepareContainer/ClearContainer fuyait :
    // ClearContainerForItemOverride ne roule ni à la fermeture
    // d'une fenêtre ni au retrait du TabControl de son parent,
    // donc chaque onglet préparé retenait son graphe entier
    // (journal 76 : MAX-07 50/50 fenêtres vivantes au plateau,
    // bissection indices 21-30 ; HORM-01 27 éphémères vivants
    // sur 810, soit les 26 TabControl de la rotation + 1
    // transitoire ; VIE-01, sans TabControl, à 0). Le double
    // PrepareContainer sans ClearContainer empilait en plus un
    // second handler que le RemoveValueChanged unique ne
    // retirait pas. L'abonnement vit maintenant entre Loaded
    // et Unloaded de l'onglet, gardé par l'état (aucun double
    // abonnement), et le nom est réappliqué au Loaded : un
    // en-tête changé pendant le détachement est rattrapé au
    // retour, comme les deux autres gardes. ClearContainer
    // garde son rôle : désabonner (idempotent) et retirer le
    // nom posé avant le recyclage du conteneur.
    private sealed class EtatNomUia
    {
        public bool Abonne;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Controls.TabItem, EtatNomUia>
        _ongletsNomUia = new();

    private static void PoserNomUiaSansMarqueur(Controls.TabItem onglet)
    {
        if (!_ongletsNomUia.TryGetValue(onglet, out EtatNomUia? etat))
        {
            etat = new EtatNomUia();
            _ongletsNomUia.Add(onglet, etat);
            onglet.Loaded += SurOngletNomUiaCharge;
            onglet.Unloaded += SurOngletNomUiaDecharge;
        }
        if (onglet.IsLoaded) AbonnerDescripteurEnTete(onglet, etat);
        MettreAJourNomUia(onglet);
    }

    private static void AbonnerDescripteurEnTete(Controls.TabItem onglet, EtatNomUia etat)
    {
        if (etat.Abonne) return;
        etat.Abonne = true;
        DescripteurEnTete.AddValueChanged(onglet, SurEnTeteChangee);
    }

    private static void DesabonnerDescripteurEnTete(Controls.TabItem onglet, EtatNomUia etat)
    {
        if (!etat.Abonne) return;
        etat.Abonne = false;
        DescripteurEnTete.RemoveValueChanged(onglet, SurEnTeteChangee);
    }

    private static void SurOngletNomUiaCharge(object sender, RoutedEventArgs e)
    {
        if (sender is Controls.TabItem onglet
            && _ongletsNomUia.TryGetValue(onglet, out EtatNomUia? etat))
        {
            AbonnerDescripteurEnTete(onglet, etat);
            // Rattrapage : un en-tête changé pendant le
            // détachement n'a pas été vu par le descripteur
            // désabonné — le nom se réapplique au retour.
            MettreAJourNomUia(onglet);
        }
    }

    private static void SurOngletNomUiaDecharge(object sender, RoutedEventArgs e)
    {
        if (sender is Controls.TabItem onglet
            && _ongletsNomUia.TryGetValue(onglet, out EtatNomUia? etat))
            DesabonnerDescripteurEnTete(onglet, etat);
    }

    private static void RetirerNomUiaSansMarqueur(Controls.TabItem onglet)
    {
        if (_ongletsNomUia.TryGetValue(onglet, out EtatNomUia? etat))
            DesabonnerDescripteurEnTete(onglet, etat);
        if (onglet.ReadLocalValue(NomUiaPoseProperty) is string pose
            && AutomationProperties.GetName(onglet) == pose)
            onglet.ClearValue(AutomationProperties.NameProperty);
        onglet.ClearValue(NomUiaPoseProperty);
    }

    private static void SurEnTeteChangee(object? sender, EventArgs e)
    {
        if (sender is Controls.TabItem onglet)
            MettreAJourNomUia(onglet);
    }

    private static void MettreAJourNomUia(Controls.TabItem onglet)
    {
        string? nomActuel = AutomationProperties.GetName(onglet);
        string? notrePose = onglet.ReadLocalValue(NomUiaPoseProperty) as string;
        // Nom consommateur (posé et différent de notre
        // pose) : il gagne, on ne touche à rien.
        if (!string.IsNullOrEmpty(nomActuel) && nomActuel != notrePose) return;
        string? nouveau = onglet.Header is string texte
            ? TabItemCustomAutomationPeer.RetirerMarqueursAcces(texte)
            : null;
        if (nouveau == notrePose) return;
        if (nouveau == null || nouveau == (onglet.Header as string))
        {
            // Plus de marqueur (ou en-tête non chaîne) :
            // retirer notre pose, la base calcule le nom.
            if (notrePose != null)
            {
                onglet.ClearValue(AutomationProperties.NameProperty);
                onglet.ClearValue(NomUiaPoseProperty);
            }
            return;
        }
        AutomationProperties.SetName(onglet, nouveau);
        onglet.SetValue(NomUiaPoseProperty, nouveau);
    }

    private static readonly DependencyProperty NomUiaPoseProperty =
        DependencyProperty.RegisterAttached(
            "NomUiaPose", typeof(string), typeof(TabControlCustom),
            new PropertyMetadata(null));

    /// <inheritdoc/>
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        // FUZZ-03 : voir ListBoxCustom.OnItemsChanged.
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
        // Cache d'enfants UIA : même raison que ListBoxCustom
        // (UIA-15, journal 50) — sans écouteur, le cache
        // gardait les anciens onglets après changement
        // d'items. Réinitialisation si le peer existe déjà.
        if (_peerUiaCree)
        {
            try { FrameworkElementAutomationPeer.FromElement(this)?.ResetChildrenCache(); }
            catch { /* Cache au mieux : GetChildren recalcule. */ }
        }
        SelectionSelectorGarde.MaterialiserIndex(this);
        SelectionSelectorGarde.ReparerValeur(this);
        SelectionSelectorGarde.VerifierSelection(this);
        // Le sélecteur gardé du TabControl est conditionnel
        // (trace Error 26) : un item de données ajouté à
        // des TabItems explicites exige sa pose, le
        // dernier item de données retiré permet son
        // retrait — réévaluer à chaque changement.
        TexteAfficheGarde.MettreAJourSelecteur(this, leverSiInterdit: false);
    }

    /// <inheritdoc/>
    protected override void OnItemTemplateChanged(DataTemplate oldItemTemplate, DataTemplate newItemTemplate)
    {
        // Sélecteur gardé maintenu pour les en-têtes
        // (ItemTemplate template le contenu, pas les
        // en-têtes) ; la trace du contenu sélectionné
        // est nettoyée après la mise à jour de base
        // (NettoyerSelecteurContenuSelectionne).
        TexteAfficheGarde.MettreAJourSelecteur(this, leverSiInterdit: false);
        TexteAfficheGarde.VerifierSourceTemplate(this);
        if (string.IsNullOrEmpty(DisplayMemberPath))
        {
            // Base sûre DMP vide (re-vérification
            // 2026-12-06) : CheckTemplateSource natif ne
            // lève pas et TabControl met à jour
            // SelectedContentTemplate — sans base, le
            // contenu sélectionné gardait l'ancien template
            // jusqu'au prochain changement de sélection.
            // SansSelecteurGarde : la base copie
            // ItemTemplateSelector (gardé) vers
            // SelectedContentTemplateSelector — avec le
            // nouveau template, le présentateur tracerait
            // Error 25 pendant la copie, avant le
            // nettoyage ci-dessous.
            if (newItemTemplate != null && SelectedItem is not Controls.TabItem)
                TexteAfficheGarde.SansSelecteurGarde(this,
                    () => base.OnItemTemplateChanged(oldItemTemplate, newItemTemplate));
            else
                base.OnItemTemplateChanged(oldItemTemplate, newItemTemplate);
        }
        else
        {
            // DMP actif : la base lèverait sur notre sélecteur
            // gardé (pas le type DisplayMember natif) ; on
            // régénère et on réplique
            // UpdateSelectedContentTemplate.
            Items.Refresh();
            MettreAJourTemplateContenuSelectionne();
        }
        NettoyerSelecteurContenuSelectionne();
    }

    // Trace Error 25 sur le contenu sélectionné
    // (2026-12-06) : UpdateSelectedContentTemplate natif
    // copie ItemTemplateSelector (notre gardé) dans
    // SelectedContentTemplateSelector ; avec un
    // ItemTemplate présent, le présentateur de contenu
    // reçoit ContentTemplate + ContentTemplateSelector
    // et trace à chaque sélection. Le template gagne
    // (ChooseTemplate n'appelle jamais le sélecteur) :
    // effacer le sélecteur gardé du contenu sélectionné
    // quand un template de contenu est présent. Les
    // en-têtes gardent le sélecteur via
    // ItemTemplateSelector. SelectedContentTemplate-
    // Selector est en lecture seule : pose par la clé
    // native (réflexion gardée, repli silencieux — la
    // trace subsiste alors, aucun crash).
    private void NettoyerSelecteurContenuSelectionne()
    {
        if (SelectedContentTemplate != null
            && SelectedContentTemplateSelector is SelecteurTexteAfficheGarde)
        {
            PoserValeurLectureSeule(
                SelectedContentTemplateSelectorProperty,
                "SelectedContentTemplateSelectorPropertyKey", null);
        }
    }

    /// <inheritdoc/>
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        try
        {
            OnSelectionChangedInterne(e);
        }
        finally
        {
            SelectionSelectorGarde.MaterialiserIndex(this);
            SelectionSelectorGarde.ReparerValeur(this);
        }
    }

    private void OnSelectionChangedInterne(SelectionChangedEventArgs e)
    {
        // SansSelecteurGarde (re-vérification 2026-12-06) :
        // la base copie ItemTemplateSelector (gardé) vers
        // SelectedContentTemplateSelector à chaque
        // sélection — avec un ItemTemplate présent, le
        // présentateur de contenu traçait Error 25
        // pendant la copie, avant le nettoyage ci-dessous
        // (une trace par changement de sélection).
        if (ItemTemplate != null && SelectedItem is not Controls.TabItem)
            TexteAfficheGarde.SansSelecteurGarde(this,
                () => base.OnSelectionChanged(e));
        else
            base.OnSelectionChanged(e);
        // Un handler SelectionChanged consommateur a pu
        // poser son sélecteur pendant l'échange : le
        // contenu sélectionné le suit tout de suite.
        if (ItemTemplateSelector != null
            && ItemTemplateSelector is not SelecteurTexteAfficheGarde)
            MettreAJourTemplateContenuSelectionne();
        NettoyerSelecteurContenuSelectionne();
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

    private static DependencyPropertyKey? _cleContenuSelectionne;
    private static DependencyPropertyKey? _cleSelecteurContenuSelectionne;
    private static bool _clesContenuCherchees;

    private void PoserValeurLectureSeule(DependencyProperty dp, string nomCle, object? valeur)
    {
        if (!_clesContenuCherchees)
        {
            _clesContenuCherchees = true;
            try
            {
                _cleContenuSelectionne = typeof(Controls.TabControl)
                    .GetField("SelectedContentTemplatePropertyKey",
                        BindingFlags.Static | BindingFlags.NonPublic)
                    ?.GetValue(null) as DependencyPropertyKey;
                _cleSelecteurContenuSelectionne = typeof(Controls.TabControl)
                    .GetField("SelectedContentTemplateSelectorPropertyKey",
                        BindingFlags.Static | BindingFlags.NonPublic)
                    ?.GetValue(null) as DependencyPropertyKey;
            }
            catch
            {
                _cleContenuSelectionne = null;
                _cleSelecteurContenuSelectionne = null;
            }
        }
        DependencyPropertyKey? cle = dp == SelectedContentTemplateProperty
            ? _cleContenuSelectionne
            : _cleSelecteurContenuSelectionne;
        if (cle == null) return;
        try { SetValue(cle, valeur); }
        catch { /* repli : valeur native conservée */ }
    }

    // Réplique TabControl.UpdateSelectedContentTemplate
    // (privé, sources WPF) pour le chemin DMP actif où
    // l'appel base est unsafe : SelectedContentTemplate/
    // Selector suivent le TabItem sélectionné ou
    // ItemTemplate/ItemTemplateSelector.
    private void MettreAJourTemplateContenuSelectionne()
    {
        DataTemplate? template;
        DataTemplateSelector? selecteur;
        if (SelectedItem is Controls.TabItem onglet)
        {
            template = onglet.ContentTemplate;
            selecteur = onglet.ContentTemplateSelector;
        }
        else
        {
            template = ItemTemplate;
            selecteur = ItemTemplateSelector;
        }
        // Template de contenu présent : le sélecteur
        // gardé ne doit pas transiter vers le
        // présentateur (Error 25 pendant la pose
        // ci-dessous, le template gagne de toute façon).
        // Un sélecteur consommateur transite tel quel
        // (parité native, trace du combo consommateur).
        if (template != null && selecteur is SelecteurTexteAfficheGarde)
            selecteur = null;
        // Propriétés en lecture seule : SetCurrentValue
        // lèverait (InvalidOperationException) — pose par
        // les clés natives, comme UpdateSelectedContent-
        // Template de la base.
        PoserValeurLectureSeule(
            SelectedContentTemplateProperty,
            "SelectedContentTemplatePropertyKey", template);
        PoserValeurLectureSeule(
            SelectedContentTemplateSelectorProperty,
            "SelectedContentTemplateSelectorPropertyKey", selecteur);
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
        if (!TexteAfficheGarde.EchangeInternePour(this) && ItemTemplate == null) Items.Refresh();
        // Le sélecteur de contenu sélectionné suit le
        // nouveau sélecteur tout de suite, DMP vide
        // compris (re-vérification 2026-12-06 : la base
        // TabControl met à jour SelectedContentTemplate
        // ici ; l'ancien code ne le faisait que DMP
        // actif — un sélecteur consommateur posé
        // dynamiquement restait ignoré par le contenu
        // sélectionné jusqu'au prochain changement de
        // sélection).
        if (!TexteAfficheGarde.EchangeInternePour(this))
            MettreAJourTemplateContenuSelectionne();
        NettoyerSelecteurContenuSelectionne();
    }

    #region Dependency Properties

    /// <summary>
    /// Coins arrondis des boutons d'onglet (et de la zone de contenu,
    /// qui reprend le même rayon). 0 = rectangles vifs. Si
    /// CornerRadius (v58) est posée, c'est elle qui pilote.
    /// </summary>
    public static readonly DependencyProperty TabCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(TabCornerRadius),
            typeof(CornerRadius),
            typeof(TabControlCustom),
            new PropertyMetadata(new CornerRadius(8), null, CoerceCornerRadius));

    /// <summary>
    /// Coins arrondis du contrôle entier (nouveau v58) : pilote les
    /// onglets ET la zone de contenu d'un coup, comme le
    /// CornerRadius des autres contrôles. Null par défaut (RA5.1,
    /// défaut neutre) = TabCornerRadius pilote, comportement
    /// d'avant la v58 inchangé. Posée, elle PRIME sur
    /// TabCornerRadius (même précédent que
    /// DividerCustom.LinePattern sur LineStyle). La règle 12.9
    /// reste entière : les coins côté contenu restent carrés et
    /// l'onglet sélectionné chevauche toujours de 1 px — le rayon
    /// ne s'applique qu'aux coins extérieurs.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius?),
            typeof(TabControlCustom),
            new PropertyMetadata(null, null, CoerceCornerRadius));

    /// <summary>
    /// Fond de l'onglet sélectionné. Défaut : cyan #FF00D1FF.
    /// </summary>
    public static readonly DependencyProperty SelectedTabBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedTabBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => SelectedTabBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de l'onglet sélectionné. Défaut : noir
    /// (lisible sur le fond cyan).
    /// </summary>
    public static readonly DependencyProperty SelectedTabForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedTabForeground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(Media.Brushes.Black, null, FreezableHelper.CoercerPour(() => SelectedTabForegroundProperty)));

    /// <summary>
    /// Fond des onglets non sélectionnés. Défaut : gris sombre #FF2D2D2D
    /// (la couleur des cartes de la vitrine).
    /// </summary>
    public static readonly DependencyProperty UnselectedTabBackgroundProperty =
        DependencyProperty.Register(
            nameof(UnselectedTabBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF2D2D2D")), null, FreezableHelper.CoercerPour(() => UnselectedTabBackgroundProperty)));

    /// <summary>
    /// Couleur du texte des onglets non sélectionnés. Défaut : blanc
    /// (lisible sur le fond gris sombre).
    /// </summary>
    public static readonly DependencyProperty UnselectedTabForegroundProperty =
        DependencyProperty.Register(
            nameof(UnselectedTabForeground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(Media.Brushes.White, null, FreezableHelper.CoercerPour(() => UnselectedTabForegroundProperty)));

    /// <summary>
    /// Couleur de la bordure des boutons d'onglet. Défaut : #FF404040.
    /// </summary>
    public static readonly DependencyProperty TabBorderBrushProperty =
        DependencyProperty.Register(
            nameof(TabBorderBrush),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF404040")), null, FreezableHelper.CoercerPour(() => TabBorderBrushProperty)));

    /// <summary>
    /// Couleur de la bordure de l'onglet SÉLECTIONNÉ. Null par défaut
    /// = TabBorderBrush (la bordure des onglets non sélectionnés).
    /// </summary>
    public static readonly DependencyProperty SelectedTabBorderBrushProperty =
        DependencyProperty.Register(
            nameof(SelectedTabBorderBrush),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => SelectedTabBorderBrushProperty)));

    /// <summary>
    /// Fond de la zone de contenu (la carte sous les onglets).
    /// Null (défaut, v53) = Background du contrôle (blanc par défaut) :
    /// la barre d'onglets et le contenu partagent un seul fond (V6 —
    /// avant, ContentBackground valait blanc et le DockPanel peignait
    /// Background derrière : deux fonds superposés). Pose une couleur
    /// pour une zone de contenu distincte de la barre.
    /// </summary>
    public static readonly DependencyProperty ContentBackgroundProperty =
        DependencyProperty.Register(
            nameof(ContentBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ContentBackgroundProperty)));

    /// <summary>
    /// Couleur de la bordure de la zone de contenu. Null par défaut
    /// (v58, audit Bordure) = BorderBrush du contrôle, comme le
    /// TabControl WPF standard dont BorderBrush encadre le
    /// contenu. Le contrôle pose BorderBrush = #FF404040 et
    /// BorderThickness = 1 par défaut (SetCurrentValue, RA5.3 :
    /// un Style ou du XAML reprend le dessus) : le visuel par
    /// défaut est donc inchangé, mais BorderBrush /
    /// BorderThickness posées sur le contrôle ont maintenant
    /// l'effet standard. Pose ContentBorderBrush pour une bordure
    /// de contenu distincte de BorderBrush (elle prime).
    /// </summary>
    public static readonly DependencyProperty ContentBorderBrushProperty =
        DependencyProperty.Register(
            nameof(ContentBorderBrush),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ContentBorderBrushProperty)));

    /// <summary>
    /// Marge intérieure de chaque bouton d'onglet (autour du titre).
    /// Défaut : 12 px à gauche/droite, 6 px en haut/bas.
    /// </summary>
    public static readonly DependencyProperty TabPaddingProperty =
        DependencyProperty.Register(
            nameof(TabPadding),
            typeof(Thickness),
            typeof(TabControlCustom),
            new PropertyMetadata(new Thickness(12, 6, 12, 6), null, CoerceTabPadding));
    // Coercition TabPadding (fuzz équipe 4, 2026-12-06) :
    // lié directement au Padding du Border d'onglet — un fini
    // énorme (1e308) donnait un DesiredSize +Infini rejeté par
    // Measure, NaN/négatif un rejet de validation en trace.
    // Même politique que les épaisseurs de bordure.
    private static object CoerceTabPadding(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;

    /// <summary>
    /// Taille du texte des titres d'onglet. Défaut : 14.
    /// </summary>
    public static readonly DependencyProperty TabFontSizeProperty =
        DependencyProperty.Register(
            nameof(TabFontSize),
            typeof(double),
            typeof(TabControlCustom),
            new PropertyMetadata(14.0, null, CoerceTabFontSize));

    /// <summary>
    /// Hauteur des boutons d'onglet, en px. Défaut : 32 (texte 14 +
    /// Padding 6+6 + bordure 1+1 + marge). C'est une hauteur MINIMALE
    /// (MinHeight sur le Border de l'onglet) : un titre très gros peut
    /// la dépasser, mais un onglet ne peut plus être coupé (trop court
    /// / texte serré) par un style ou un thème.
    /// </summary>
    public static readonly DependencyProperty TabHeightProperty =
        DependencyProperty.Register(
            nameof(TabHeight),
            typeof(double),
            typeof(TabControlCustom),
            new PropertyMetadata(32.0, null, CoerceTabHeight));

    /// <summary>
    /// Fond de la barre d'onglets (la TabPanel). Null par défaut =
    /// TRANSPARENT (v58, demande explicite de Samuel : « le tab
    /// background devrait être par défaut invisible ») : la barre
    /// ne peint rien, ce qui est derrière le contrôle se voit
    /// autour des onglets. Avant la v58, la barre retombait sur
    /// Background (blanc) et peignait un rectangle blanc derrière
    /// les onglets. La zone de contenu, elle, garde son fond
    /// (ContentBackground, sinon Background blanc). Pose une
    /// couleur pour une barre visible (ex. : "LightBlue").
    /// </summary>
    public static readonly DependencyProperty TabBackgroundProperty =
        DependencyProperty.Register(
            nameof(TabBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => TabBackgroundProperty)));

    /// <summary>
    /// Graisse du texte des titres d'onglet. Défaut : Normal.
    /// Mets Bold pour des titres bien visibles.
    /// </summary>
    public static readonly DependencyProperty TabFontWeightProperty =
        DependencyProperty.Register(
            nameof(TabFontWeight),
            typeof(FontWeight),
            typeof(TabControlCustom),
            new PropertyMetadata(FontWeights.Normal));

    /// <summary>
    /// Espace ENTRE deux onglets, en px. Défaut : 4 (la Marge de
    /// chaque onglet vaut TabSpacing / 2 de chaque côté, donc 4 px
    /// de jour entre deux onglets par défaut).
    /// </summary>
    public static readonly DependencyProperty TabSpacingProperty =
        DependencyProperty.Register(
            nameof(TabSpacing),
            typeof(double),
            typeof(TabControlCustom),
            new PropertyMetadata(4.0, null, CoerceTabSpacing));

    /// <summary>
    /// Position de la barre d'onglets : Top (défaut), Bottom, Left ou
    /// Right. Changer cette propriété re-docke la barre dans le template
    /// ET met à jour TabStripPlacement (la propriété de base que la
    /// TabPanel lit pour ranger les onglets en ligne ou en colonne).
    /// </summary>
    public static readonly DependencyProperty TabPositionProperty =
        DependencyProperty.Register(
            nameof(TabPosition),
            typeof(TabPosition),
            typeof(TabControlCustom),
            new PropertyMetadata(TabPosition.Top, OnTabPositionChanged));

    /// <summary>
    /// Lueur néon autour de la zone de contenu. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(TabControlCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>
    /// Taille du flou de la lueur néon. Défaut : 12.
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(TabControlCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>
    /// Couleur de la lueur néon. Défaut : cyan #FF00D1FF.
    /// </summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(TabControlCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    #endregion

    #region Propriétés

    /// <summary>Coins arrondis des boutons d'onglet (et de la zone de contenu, qui reprend le même rayon).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis des boutons d'onglet (et de la zone de contenu, qui reprend le même rayon).")]
    public CornerRadius TabCornerRadius
    {
        get => (CornerRadius)GetValue(TabCornerRadiusProperty);
        set => SetValue(TabCornerRadiusProperty, value);
    }

    /// <summary>
    /// Coins du contrôle entier (onglets + contenu). Null (défaut)
    /// = TabCornerRadius pilote. Voir la DP.
    /// </summary>
    [Category("Apparence")]
    [Description("Coins du contrôle entier (onglets + contenu).")]
    public CornerRadius? CornerRadius
    {
        get => (CornerRadius?)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Fond de l'onglet sélectionné.</summary>
    [Category("Apparence")]
    [Description("Fond de l'onglet sélectionné.")]
    public Brush SelectedTabBackground
    {
        get => (Brush)GetValue(SelectedTabBackgroundProperty);
        set => SetValue(SelectedTabBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de l'onglet sélectionné.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte de l'onglet sélectionné.")]
    public Brush SelectedTabForeground
    {
        get => (Brush)GetValue(SelectedTabForegroundProperty);
        set => SetValue(SelectedTabForegroundProperty, value);
    }

    /// <summary>Fond des onglets non sélectionnés.</summary>
    [Category("Apparence")]
    [Description("Fond des onglets non sélectionnés.")]
    public Brush UnselectedTabBackground
    {
        get => (Brush)GetValue(UnselectedTabBackgroundProperty);
        set => SetValue(UnselectedTabBackgroundProperty, value);
    }

    /// <summary>Couleur du texte des onglets non sélectionnés.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte des onglets non sélectionnés.")]
    public Brush UnselectedTabForeground
    {
        get => (Brush)GetValue(UnselectedTabForegroundProperty);
        set => SetValue(UnselectedTabForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure des boutons d'onglet.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure des boutons d'onglet.")]
    public Brush TabBorderBrush
    {
        get => (Brush)GetValue(TabBorderBrushProperty);
        set => SetValue(TabBorderBrushProperty, value);
    }

    /// <summary>Couleur de la bordure de l'onglet SÉLECTIONNÉ.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure de l'onglet SÉLECTIONNÉ.")]
    public Brush SelectedTabBorderBrush
    {
        get => (Brush)GetValue(SelectedTabBorderBrushProperty);
        set => SetValue(SelectedTabBorderBrushProperty, value);
    }

    /// <summary>Fond de la zone de contenu (la carte sous les onglets).</summary>
    [Category("Apparence")]
    [Description("Fond de la zone de contenu (la carte sous les onglets).")]
    public Brush ContentBackground
    {
        get => (Brush)GetValue(ContentBackgroundProperty);
        set => SetValue(ContentBackgroundProperty, value);
    }

    /// <summary>Couleur de la bordure de la zone de contenu.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure de la zone de contenu.")]
    public Brush ContentBorderBrush
    {
        get => (Brush)GetValue(ContentBorderBrushProperty);
        set => SetValue(ContentBorderBrushProperty, value);
    }

    /// <summary>Marge intérieure de chaque bouton d'onglet (autour du titre).</summary>
    [Category("Disposition")]
    [Description("Marge intérieure de chaque bouton d'onglet (autour du titre).")]
    public Thickness TabPadding
    {
        get => (Thickness)GetValue(TabPaddingProperty);
        set => SetValue(TabPaddingProperty, value);
    }

    /// <summary>Taille du texte des titres d'onglet.</summary>
    [Category("Disposition")]
    [Description("Taille du texte des titres d'onglet.")]
    public double TabFontSize
    {
        get => (double)GetValue(TabFontSizeProperty);
        set => SetValue(TabFontSizeProperty, value);
    }

    /// <summary>Hauteur des boutons d'onglet, en px.</summary>
    [Category("Disposition")]
    [Description("Hauteur des boutons d'onglet, en px.")]
    public double TabHeight
    {
        get => (double)GetValue(TabHeightProperty);
        set => SetValue(TabHeightProperty, value);
    }

    /// <summary>Fond de la barre d'onglets (la TabPanel).</summary>
    [Category("Apparence")]
    [Description("Fond de la barre d'onglets (la TabPanel).")]
    public Brush TabBackground
    {
        get => (Brush)GetValue(TabBackgroundProperty);
        set => SetValue(TabBackgroundProperty, value);
    }

    /// <summary>Graisse du texte des titres d'onglet.</summary>
    [Category("Comportement")]
    [Description("Graisse du texte des titres d'onglet.")]
    public FontWeight TabFontWeight
    {
        get => (FontWeight)GetValue(TabFontWeightProperty);
        set => SetValue(TabFontWeightProperty, value);
    }

    /// <summary>Espace ENTRE deux onglets, en px.</summary>
    [Category("Disposition")]
    [Description("Espace ENTRE deux onglets, en px.")]
    public double TabSpacing
    {
        get => (double)GetValue(TabSpacingProperty);
        set => SetValue(TabSpacingProperty, value);
    }

    /// <summary>Position de la barre d'onglets : Top (défaut), Bottom, Left ou Right.</summary>
    [Category("Disposition")]
    [Description("Position de la barre d'onglets : Top (défaut), Bottom, Left ou Right.")]
    public TabPosition TabPosition
    {
        get => (TabPosition)GetValue(TabPositionProperty);
        set => SetValue(TabPositionProperty, value);
    }

    /// <summary>Lueur néon autour de la zone de contenu.</summary>
    [Category("Néon")]
    [Description("Lueur néon autour de la zone de contenu.")]
    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    /// <summary>Taille du flou de la lueur néon.</summary>
    [Category("Néon")]
    [Description("Taille du flou de la lueur néon.")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>Couleur de la lueur néon.</summary>
    [Category("Néon")]
    [Description("Couleur de la lueur néon.")]
    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    private static void OnTabPositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabControlCustom tabs) tabs.RefreshTabPosition();
    }

    // Gardes géométriques (audit exhaustif 2026-12-05, même
    // motif que CheckBoxCustom.CoerceBoxSize, RA5.8) :
    // TabFontSize non fini ou <= 0 faisait échouer le binding
    // FontSize de l'onglet en silence ; TabHeight non fini
    // donnait un MinHeight illisible ; TabSpacing NaN donnait
    // une marge NaN (Thickness refuse NaN). Non fini -> défaut,
    // négatif -> 0 (TabFontSize : <= 0 -> défaut 14, une taille
    // de texte nulle n'a pas de sens).
    private static object CoerceTabFontSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) && v > 0 ? Math.Min(v, 1024.0) : 14.0;
    }

    private static object CoerceTabHeight(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 32.0);
    }

    private static object CoerceTabSpacing(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 4.0);
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabControlCustom tabs) tabs.RefreshNeon();
    }

    #endregion

    #region Constructeur

    // La barre d'onglets (trouvée dans le template) et la bordure de la
    // zone de contenu (qui porte le néon). Null tant que le template
    // n'est pas appliqué : RefreshTabPosition / RefreshNeon le gèrent
    // (elles sortent tôt si la partie est null).
    private TabPanel? _tabPanel;
    private Border? _contentBorder;

    /// <summary>TabControlCustom().</summary>
    public TabControlCustom()
    {
        FreezableHelper.SanitisierGroupes(this);
        // Handlers natifs de génération/devise remplacés
        // par les répliques gardées (FUZZ-03, T2).
        SelectionSelectorGarde.RemplacerHandlersNatifs(this);
        // Fond blanc + texte noir par défaut : sans ça, le contrôle
        // héritait la couleur claire de la fenêtre et les titres
        // d'onglets devenaient illisibles (texte clair sur fond
        // sombre des onglets non sélectionnés).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        // Bordure de la zone de contenu (v58, audit Bordure) : le
        // TabControl WPF standard encadre son contenu avec
        // BorderBrush / BorderThickness du contrôle. Posées en
        // SetCurrentValue (RA5.3) : un Style ou un attribut XAML
        // reprend le dessus normalement, et ContentBorderBrush
        // (null par défaut) prime quand elle est posée. Valeurs
        // = l'ancien visuel par défaut (#FF404040, 1 px).
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FF404040")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        // Marge intérieure de la zone de contenu (le contenu ne touche
        // pas les bords de la carte). C'est le Padding du TabControl :
        // change-le en XAML (Padding="...") pour l'ajuster.
        SetCurrentValue(PaddingProperty, new Thickness(12));
        // Template et style des onglets (v59, lot 5C) : plus rien
        // à poser ici — le style par défaut XAML
        // (TabControlCustom.xaml, via DefaultStyleKey) porte le
        // template et pose le style d'onglet
        // (TabControlCustomItemStyle) par un setter
        // ItemContainerStyle. Si tu définis ton propre
        // ItemContainerStyle en XAML, le tien remplace celui-ci
        // (valeur locale, elle bat le setter de style) ; un
        // setter de Style consommateur gagne aussi (avant le
        // lot 5C, la valeur locale du constructeur le battait :
        // nuance signalée dans l'en-tête du fichier XAML).
        // Cohérent avec TabPosition = Top (défaut) : la TabPanel oriente
        // les onglets d'après cette propriété de base (voir
        // RefreshTabPosition).
        TabStripPlacement = Dock.Top;
    }
    /// <summary>Transfert inter-thread des DP héritées (FUZZ-01 itération 7b).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        // TPL-15 : les pinceaux du bord de contenu suivent les
        // quatre propriétés qui les alimentent (repli inclus).
        if (e.Property == ContentBackgroundProperty
            || e.Property == ContentBorderBrushProperty
            || e.Property == BackgroundProperty
            || e.Property == BorderBrushProperty)
            RefreshContentBorderBrushes();
    }

    // TPL-15 : fond et bordure de PART_ContentBorder.
    // ContentBackground gagne quand il est posé, sinon repli
    // sur Background ; même patron pour la bordure
    // (ContentBorderBrush sinon BorderBrush). Synchronisation
    // en code plutôt qu'en MultiBinding FirstNonNullBrush du
    // template : au journal CI 102, ce MultiBinding tombait
    // en UpdateTargetError et rendait un fond null quand
    // ContentBackground était vide, sans jamais replier sur
    // un Background pourtant posé en local (Yellow), alors
    // que ContentBackground=Blue passait — l'enfant
    // Background du MultiBinding ne contribuait jamais. La
    // route OnPropertyChanged, elle, est prouvée vivante
    // (le transfert FUZZ-01 ci-dessus en dépend). Appelée à
    // l'application du template (design-time inclus : les
    // défauts du constructeur donnent un contenu blanc
    // bordé) et à chaque changement des quatre propriétés,
    // dans les deux ordres de pose et au retour à null.
    // Les valeurs lues sont déjà coercées par le moteur de
    // propriétés (transfert/refus FreezableHelper) : aucun
    // pinceau étranger n'atteint le bord tel quel.
    private void RefreshContentBorderBrushes()
    {
        if (_contentBorder == null)
            return;
        _contentBorder.Background = ContentBackground ?? Background;
        _contentBorder.BorderBrush = ContentBorderBrush ?? BorderBrush;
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
        // Parties du template XAML (v59, lot 5C) : contrat PART_
        // déclaré par les [TemplatePart] de la classe. La grille
        // racine (PART_RootGrid) n'est pas récupérée : aucun
        // badge sur ce contrôle, elle ne sert que de support
        // structurel (l'ancien code la cherchait sans l'utiliser).
        _tabPanel = GetTemplateChild("PART_TabPanel") as TabPanel;
        // (SelectedContentHostUIA ci-dessous relit la partie par
        // GetTemplateChild : aucun champ à synchroniser.)
        _contentBorder = GetTemplateChild("PART_ContentBorder") as Border;
        RefreshContentBorderBrushes();
        RefreshNeon();
        RefreshTabPosition();
    }

    // Repositionne la barre d'onglets quand TabPosition change (ou au
    // chargement, via OnApplyTemplate). Deux actions, les deux
    // nécessaires — voir le gros commentaire en tête de classe :
    // 1) TabStripPlacement (propriété de base) est synchronisée : c'est
    //    elle que la TabPanel lit pour ranger les onglets en ligne
    //    (Top/Bottom) ou en colonne (Left/Right). Sans ça, des onglets
    //    à gauche resteraient en ligne dans une colonne étroite.
    //    On la pose AVANT le test _tabPanel == null : elle est utile
    //    même si le template n'est pas encore appliqué (la TabPanel la
    //    lira à sa première mesure).
    // 2) La TabPanel est re-dockée dans le DockPanel du template, SANS
    //    marge côté contenu : les onglets touchent la zone de contenu
    //    (avant, 4 px de jour les faisaient "flotter" au-dessus de la
    //    carte et ressembler à des boutons). Changer le Dock invalide
    //    aussi la mesure de la TabPanel, donc elle se ré-oriente bien
    //    quand on passe de Top à Left en cours de route.
    private void RefreshTabPosition()
    {
        // SetCurrentValue (audit exhaustif 2026-12-05) : le
        // wrapper posait en SetValue et détruisait un Binding
        // consommateur sur TabStripPlacement. Le contrat reste
        // TabPosition (elle pilote), mais le Binding survit et
        // reçoit la valeur synchronisée.
        SetCurrentValue(TabStripPlacementProperty, TabPosition switch
        {
            TabPosition.Bottom => Dock.Bottom,
            TabPosition.Left => Dock.Left,
            TabPosition.Right => Dock.Right,
            _ => Dock.Top
        });

        if (_tabPanel == null) return;

        DockPanel.SetDock(_tabPanel, TabStripPlacement);
        // Pas de marge côté contenu : les onglets TOUCHENT la zone de
        // contenu (voir le commentaire au-dessus).
        _tabPanel.Margin = new Thickness(0);
    }

    #endregion

    #region Néon (lueur sur la zone de contenu)

    // La lueur est appliquée sur le Border de la zone de contenu
    // (PART_ContentBorder), PAS sur le contrôle entier : les titres des
    // onglets et le contenu restent nets (sinon ClearType désactivé
    // + texte flou). Même pattern que CardCustom. Depuis la v53
    // (audit RA8.1), le ContentPresenter est FRÈRE du Border, pas
    // son enfant : en v52 il était dedans, donc tout le texte de
    // l'onglet sélectionné passait dans l'arbre de l'effet.
    private void RefreshNeon()
    {
        if (_contentBorder != null)
        {
            NeonHelper.ApplyEffect(_contentBorder, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion


    #region Helpers




    // Rayon effectif (v58) : CornerRadius (général, nullable)
    // prime sur TabCornerRadius quand il est posé. Entrées des
    // deux convertisseurs de coins : [0] CornerRadius,
    // [1] TabCornerRadius, [2] TabPosition.
    // Garde géométrique des rayons (v58, W8 — même garde que
    // ScrollViewerCustom.CoerceCornerRadius, RA5.8) : chaque coin
    // non fini ou négatif devient 0, pour que la Border ne
    // reçoive jamais un rayon illisible (NaN = géométrie NaN).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
    {
        return double.IsFinite(rayon) ? Math.Clamp(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;
    }

    internal static CornerRadius RayonEffectif(object[] values)
    {
        if (values.Length > 0 && values[0] is CornerRadius general) return general;
        if (values.Length > 1 && values[1] is CornerRadius fin) return fin;
        return new CornerRadius(0);
    }




    #endregion

}

// Convertit un double (espacement) en Thickness uniforme, divisé
// par 2 de chaque côté : TabSpacing = 4 donne une Marge de 2 px
// autour de chaque onglet, donc 4 px de jour entre deux onglets.
// (Il n'existe pas de converter double -> Thickness uniforme dans
// le fichier : DoubleToLeftMarginConverter / DoubleToRightMargin-
// Converter ne font qu'un seul côté.)
// Convertit TabSpacing (le jour entre deux onglets) en Marge, selon
// le sens dans lequel les onglets se rangent :
//   - Top / Bottom (onglets en ligne) : TabSpacing / 2 à gauche et
//     à droite, RIEN en haut ni en bas (une marge verticale
//     décollerait l'onglet de la zone de contenu) ;
//   - Left / Right (onglets empilés) : TabSpacing / 2 en haut et en
//     bas, RIEN à gauche ni à droite (une marge horizontale laissait
//     un vide entre l'onglet et sa page, et aucun jour entre les
//     onglets).
// La marge est posée sur le tabBorder (dans le template), donc elle
// fait partie de la taille souhaitée de l'onglet : la TabPanel
// réserve toute la place dans les deux sens.
// Entrées : [0] TabSpacing (double), [1] TabPosition.
// (v59, lot 5C : rendu public top-level pour être instanciable
// depuis le template XAML — il était une classe privée imbriquée
// quand le template était construit en code. API additive :
// aucun membre existant n'est modifié.)
/// <summary>TabSpacingMarginConverter.</summary>
public sealed class TabSpacingMarginConverter : IMultiValueConverter
{
    /// <summary>Convert(object[], Type, object, CultureInfo).</summary>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        double d = values.Length > 0 && values[0] is double v ? v : 0;
        TabPosition pos = values.Length > 1 && values[1] is TabPosition tp ? tp : TabPosition.Top;
        // Garde (audit exhaustif 2026-12-05) : Thickness(NaN)
        // fait échouer le binding de marge en silence. Plafond
        // MargeFinie (fuzz équipe 4) : 1e308/2 restait fini
        // énorme et la marge des deux côtés débordait Measure.
        double m = Math.Max(0, BornesSecurite.MargeFinie(d)) / 2;
        return pos is TabPosition.Left or TabPosition.Right
            ? new Thickness(0, m, 0, m)
            : new Thickness(m, 0, m, 0);
    }

    /// <summary>ConvertBack(object, Type[], object, CultureInfo).</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

// Épaisseur de bordure de l'onglet SÉLECTIONNÉ : comme la bordure
// normale (1 px, ou celle posée sur le TabItem), mais SANS bordure
// côté contenu — c'est elle qui séparait l'onglet de sa page et
// l'empêchait d'avoir l'air incrusté dedans. L'onglet sélectionné
// et sa page ne font plus qu'une seule surface.
// Entrées : [0] TabPosition, [1] BorderThickness (du TabItem).
// (v59, lot 5C : rendu public top-level pour être instanciable
// depuis le template XAML — il était une classe privée imbriquée
// quand le template était construit en code. API additive :
// aucun membre existant n'est modifié.)
/// <summary>TabSelectedBorderThicknessConverter.</summary>
public sealed class TabSelectedBorderThicknessConverter : IMultiValueConverter
{
    /// <summary>Convert(object[], Type, object, CultureInfo).</summary>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        TabPosition pos = values.Length > 0 && values[0] is TabPosition tp ? tp : TabPosition.Top;
        Thickness t = values.Length > 1 && values[1] is Thickness th ? th : new Thickness(1);
        return pos switch
        {
            TabPosition.Top => new Thickness(t.Left, t.Top, t.Right, 0),
            TabPosition.Bottom => new Thickness(t.Left, 0, t.Right, t.Bottom),
            TabPosition.Left => new Thickness(t.Left, t.Top, 0, t.Bottom),
            TabPosition.Right => new Thickness(0, t.Top, t.Right, t.Bottom),
            _ => t
        };
    }

    /// <summary>ConvertBack(object, Type[], object, CultureInfo).</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

// Marge de l'onglet SÉLECTIONNÉ : il chevauche la zone de contenu
// de 1 px côté contenu, pour recouvrir la bordure du haut de la
// zone de contenu et fusionner avec sa page (sans ce chevauchement,
// la bordure du contenu resterait visible sous l'onglet et la
// jonction aurait l'air coupée). Les autres côtés restent à 0
// (l'espacement entre onglets est sur le tabBorder, pas ici).
// (v59, lot 5C : rendu public top-level pour être instanciable
// depuis le template XAML — il était une classe privée imbriquée
// quand le template était construit en code. API additive :
// aucun membre existant n'est modifié.)
/// <summary>TabSelectedMarginConverter.</summary>
public sealed class TabSelectedMarginConverter : IValueConverter
{
    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        TabPosition pos = value is TabPosition tp ? tp : TabPosition.Top;
        return pos switch
        {
            TabPosition.Top => new Thickness(0, 0, 0, -1),
            TabPosition.Bottom => new Thickness(0, -1, 0, 0),
            TabPosition.Left => new Thickness(0, 0, -1, 0),
            TabPosition.Right => new Thickness(-1, 0, 0, 0),
            _ => new Thickness(0)
        };
    }

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

// Coins arrondis de l'onglet, avec les coins côté contenu mis à 0.
// Un onglet aux 4 coins arrondis laisse une encoche sombre à chaque
// coin côté contenu (le coin remonte en arrondi au lieu de se poser
// à plat sur la zone de contenu) — l'onglet a l'air d'une pilule
// flottante. Les coins extérieurs gardent le rayon (TabCornerRadius),
// les coins côté contenu sont carrés : le bord de l'onglet devient
// une ligne droite qui se pose à plat sur le contenu.
// Entrées : [0] CornerRadius (CornerRadius?, v58 : prime si
// posée), [1] TabCornerRadius (CornerRadius), [2] TabPosition.
// (v59, lot 5C : rendu public top-level pour être instanciable
// depuis le template XAML — il était une classe privée imbriquée
// quand le template était construit en code. API additive :
// aucun membre existant n'est modifié.)
/// <summary>TabCornerRadiusConverter.</summary>
public sealed class TabCornerRadiusConverter : IMultiValueConverter
{
    /// <summary>Convert(object[], Type, object, CultureInfo).</summary>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        CornerRadius r = TabControlCustom.RayonEffectif(values);
        TabPosition pos = values.Length > 2 && values[2] is TabPosition tp ? tp : TabPosition.Top;
        return pos switch
        {
            TabPosition.Top => new CornerRadius(r.TopLeft, r.TopRight, 0, 0),
            TabPosition.Bottom => new CornerRadius(0, 0, r.BottomRight, r.BottomLeft),
            TabPosition.Left => new CornerRadius(r.TopLeft, 0, 0, r.BottomLeft),
            TabPosition.Right => new CornerRadius(0, r.TopRight, r.BottomRight, 0),
            _ => r
        };
    }

    /// <summary>ConvertBack(object, Type[], object, CultureInfo).</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

// Coins arrondis de la ZONE DE CONTENU, avec les coins côté
// onglets mis à 0 (v45). C'est l'inverse de
// TabCornerRadiusConverter (qui met les coins des ONGLETS à 0
// côté contenu) : ici, c'est la zone de contenu qui se pose à
// plat contre la barre d'onglets. Avant, ses 4 coins étaient
// arrondis (TabCornerRadius partout) : la carte avait l'air
// d'une carte flottante détachée des onglets, et en Left/Right
// le coin arrondi faisait une encoche qui donnait l'impression
// que le contenu recouvrait les onglets. Les coins extérieurs
// gardent le rayon (TabCornerRadius).
// Entrées : [0] CornerRadius (CornerRadius?, v58 : prime si
// posée), [1] TabCornerRadius (CornerRadius), [2] TabPosition.
// (v59, lot 5C : rendu public top-level pour être instanciable
// depuis le template XAML — il était une classe privée imbriquée
// quand le template était construit en code. API additive :
// aucun membre existant n'est modifié.)
/// <summary>TabContentCornerRadiusConverter.</summary>
public sealed class TabContentCornerRadiusConverter : IMultiValueConverter
{
    /// <summary>Convert(object[], Type, object, CultureInfo).</summary>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        CornerRadius r = TabControlCustom.RayonEffectif(values);
        TabPosition pos = values.Length > 2 && values[2] is TabPosition tp ? tp : TabPosition.Top;
        return pos switch
        {
            TabPosition.Top => new CornerRadius(0, 0, r.BottomRight, r.BottomLeft),
            TabPosition.Bottom => new CornerRadius(r.TopLeft, r.TopRight, 0, 0),
            TabPosition.Left => new CornerRadius(0, r.TopRight, r.BottomRight, 0),
            TabPosition.Right => new CornerRadius(r.TopLeft, 0, 0, r.BottomLeft),
            _ => r
        };
    }

    /// <summary>ConvertBack(object, Type[], object, CultureInfo).</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}


/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="TabControlCustom"/> :
/// même contrat que le TabControl de base (motif Selection,
/// peers d'onglets), chemins gardés — un peer ne doit jamais
/// lever sur un objet consommateur hostile (TPL-05) : nom et
/// aide (GetPlainText/LabeledBy/ToolTip de base), nom des
/// onglets (ItemAutomationPeer appelle item.ToString() sans
/// garde ; TabItemAutomationPeer passe par le Header),
/// enfants et sélection (le stockage des peers d'items de
/// WPF hache les items : un GetHashCode/Equals hostile
/// levait dans GetChildrenCore et GetSelection).
/// </summary>
public class TabControlCustomAutomationPeer : TabControlAutomationPeer
{
    /// <summary>Crée le peer pour le contrôle d'onglets donné.</summary>
    public TabControlCustomAutomationPeer(TabControlCustom owner) : base(owner)
        => UiaHelper.NeutraliserStockages(this);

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

    private TabControlCustom Controle => (TabControlCustom)Owner;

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
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item)
    {
        ItemAutomationPeer peer = new TabItemCustomAutomationPeer(item, this);
        // Neutralisation dès la création (UIA-15) : la base
        // appelle GetWrapperPeer dès le retour de
        // CreateItemAutomationPeer (FindOrCreateItemAutomationPeer
        // et GetChildrenCore, sources WPF), avant tout retour
        // de notre FindOrCreateItemAutomationPeer — le wrapper
        // doit déjà être inerte pour un item Equals-hostile.
        // Idempotent avec la neutralisation du constructeur.
        UiaHelper.NeutraliserWrapperHostile(peer, this, ProviderFromPeer);
        // Peer sain créé pendant la marche de base groupée
        // (journal 52) : la base appelle GetWrapperPeer dès
        // le retour de CreateItemAutomationPeer — si le
        // contrôle contient un item hostile, la recherche
        // de wrapper de ce peer sain lèverait sur le
        // conteneur hostile avant tout balayage de retour.
        if (UiaHelper.ContientItemEqualsHostile(this, Controle))
            UiaHelper.NeutraliserWrapperForce(peer, this, ProviderFromPeer);
        return peer;
    }

    // FindOrCreateItemAutomationPeer gardé (audit UIA, équipe
    // B) : la base lit ItemPeers[item] — le stockage hache ou
    // compare l'item (GetHashCode/Equals hostile = exception).
    // RaiseSelectionEvents de base (appelé par
    // TabControl.OnSelectionChanged dès qu'un client UIA
    // écoute) passe par FindOrCreateItemAutomationPeer pour
    // chaque item ajouté/retiré/sélectionné. Harmonisation
    // RA5.8 (triage round 5, même trou que ListBox UIA-11 /
    // TPL-05) : rendre null écartait l'item hostile de
    // FindItemByProperty et de GetChildrenCore. Repli
    // racine : créer le peer directement
    // (CreateItemAutomationPeer ne touche ni hachage ni
    // Equals de l'item) et le mettre en cache PAR RÉFÉRENCE
    // (balayage ReferenceEquals, références faibles comme
    // le stockage natif) — l'item hostile a un peer stable,
    // nom gardé vide, sans jamais appeler son
    // GetHashCode/Equals/ToString. Les items normaux
    // gardent le chemin natif.
    // Références faibles des DEUX côtés (re-vérification
    // 2026-12-05, UIA-11) : ItemAutomationPeer retient son
    // item en référence forte (champ _item des sources WPF),
    // donc une valeur forte rendait la WeakReference de la
    // clé immortelle — chaque item hostile vu restait retenu
    // pour la vie du peer (fuite sous churn). Valeur faible :
    // le peer survit tant qu'un client UIA, le wrapper du
    // conteneur réalisé ou l'appel en cours le tient ; sinon
    // il est recréé à la demande, comme le stockage natif.
    private readonly List<KeyValuePair<WeakReference<object>, WeakReference<ItemAutomationPeer>>> _peersParReference = new();

    /// <inheritdoc/>
    protected override ItemAutomationPeer FindOrCreateItemAutomationPeer(object item)
    {
        // Stockages natifs en identité (UIA-11/15 round 2) :
        // _reusablePeers peut apparaître après le ctor.
        UiaHelper.NeutraliserStockages(this);
        ItemAutomationPeer? parReference = PeerParReference(item);
        if (parReference != null)
        {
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
            // Peer du stockage natif suivi par référence
            // (re-vérification 2026-12-06) :
            // EnfantsItemsGardes ne sondait que ce cache —
            // un peer créé par FindItemByProperty pour un
            // item non réalisé disparaissait de
            // GetChildrenCore.
            if (peerBase != null)
            {
                // Réentrance (UIA-11 local 2026-12-09, même
                // trou que ListBox) : l'appel de base peut
                // réentrer ici (StaticWrap ->
                // ValidateConnected -> GetChildren ->
                // FindOrCreateItemAutomationPeer) et déjà
                // inscrire un peer pour le même item — sans
                // re-vérification, l'ajout doublait l'entrée
                // et le doublon d'un item présent survivait
                // à la purge. Le peer déjà inscrit gagne.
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
                // chemin de base (création neutralisée dès
                // le ctor, StaticWrap inclus).
                ItemAutomationPeer? existant = PeerParReference(item);
                if (existant != null && !ReferenceEquals(existant, peer)) peer = existant;
                else if (existant == null) AjouterPeerReference(item, peer);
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

    // Inscription dédupliquée au cache par référence
    // (UIA-11 local 2026-12-09, miroir ListBox) : retire
    // toute entrée déjà inscrite pour la même instance
    // d'item avant d'ajouter — un doublon né d'une
    // réentrance survivait à la purge par présence quand
    // l'item restait dans la liste. ReferenceEquals
    // seulement : ni GetHashCode ni Equals de l'item.
    private void AjouterPeerReference(object item, ItemAutomationPeer peer)
    {
        for (int i = _peersParReference.Count - 1; i >= 0; i--)
        {
            if (_peersParReference[i].Key.TryGetTarget(out object? cible)
                && ReferenceEquals(cible, item))
                _peersParReference.RemoveAt(i);
        }
        _peersParReference.Add(new KeyValuePair<WeakReference<object>, WeakReference<ItemAutomationPeer>>(
            new WeakReference<object>(item), new WeakReference<ItemAutomationPeer>(peer)));
    }

    // Peer déjà créé hors stockage natif pour cet item
    // (même instance) ; les entrées dont l'item ou le peer
    // a été collecté sont purgées au passage, et — passé un
    // seuil, pour borner le coût — celles dont l'item a
    // quitté la source (un item retiré puis abandonné par
    // le consommateur ne doit pas rester dans le cache :
    // ReferenceEqualityComparer ne touche ni GetHashCode ni
    // Equals des items, l'ensemble est sûr pour les items
    // hostiles ; l'item cherché est exempté, RaiseSelectionEvents
    // demande le peer d'items déjà retirés).
    private ItemAutomationPeer? PeerParReference(object? item)
    {
        if (item == null) return null;
        ItemAutomationPeer? trouve = null;
        for (int i = _peersParReference.Count - 1; i >= 0; i--)
        {
            if (!_peersParReference[i].Key.TryGetTarget(out object? cible)
                || !_peersParReference[i].Value.TryGetTarget(out ItemAutomationPeer? peer))
            {
                _peersParReference.RemoveAt(i);
                continue;
            }
            if (ReferenceEquals(cible, item)) trouve = peer;
        }
        if (_peersParReference.Count > 64)
        {
            var presents = new HashSet<object>(ReferenceEqualityComparer.Instance);
            try
            {
                for (int i = 0; i < Controle.Items.Count; i++)
                {
                    object? present = Controle.Items[i];
                    if (present != null) presents.Add(present);
                }
            }
            catch { return trouve; }
            for (int i = _peersParReference.Count - 1; i >= 0; i--)
            {
                if (_peersParReference[i].Key.TryGetTarget(out object? cible)
                    && !presents.Contains(cible)
                    && !ReferenceEquals(cible, item))
                    _peersParReference.RemoveAt(i);
            }
        }
        return trouve;
    }

    // Branchement wrapper → peer d'item, comme la base mais
    // par index : ContainerFromItem compare les items
    // (EqualsEx) et un Equals hostile y levait ;
    // ContainerFromIndex ne compare rien. Sans conteneur
    // réalisé, rien à brancher.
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
            // sans EventsSource.
        }
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA (audit UIA, équipe B) — un handler qui lève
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
        // Construction par index (renfort round 5) : même
        // trou que ListBox — la base rendait une liste non
        // null mais incomplète sur item hostile.
        List<AutomationPeer>? enfants = UiaHelper.EnfantsItemsGardes(
            Controle,
            item => FindOrCreateItemAutomationPeer(item));
        if (enfants != null)
            return UiaHelper.ReneutraliserEnfants(enfants, this, ProviderFromPeer);
        // Groupement : la marche de base crée les peers de
        // groupe natifs, dont le GetChildrenCore hache les
        // items dans un stockage local (UIA-11/15) —
        // substitution par les peers de groupe gardés.
        // Groupement + hostile (journal 52) : la marche de
        // base réutilise les peers en cache
        // (ReusePeerForItem pose AncestorsInvalid=false ->
        // GetWrapperPeer -> ContainerFromItem) avant notre
        // balayage de retour — neutraliser le cache d'abord.
        if (UiaHelper.ContientItemEqualsHostile(this, Controle))
        {
            foreach (var entree in _peersParReference)
            {
                if (entree.Value.TryGetTarget(out ItemAutomationPeer? peerCache) && peerCache != null)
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
            // retour (miroir ListBox).
            UiaHelper.NeutraliserStockages(this);
            return UiaHelper.ReneutraliserEnfants(
                UiaHelper.SansPastillesBadge(UiaHelper.SubstituerPeersGroupe(Controle,
                    baseEnfants, item => FindOrCreateItemAutomationPeer(item))),
                this, ProviderFromPeer);
        }
        catch { return new List<AutomationPeer>(); }
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        // Selection gardée : l'implémentation de base
        // (SelectorAutomationPeer, explicite et non
        // remplaçable) appelle FindOrCreateItemAutomationPeer
        // par item sélectionné — un GetHashCode hostile y
        // levait à la lecture du client UIA. IsSelectionRequired
        // vrai, comme TabControlAutomationPeer de base (un
        // onglet reste toujours sélectionné).
        if (patternInterface == PatternInterface.Selection)
            return new FournisseurSelectionGarde(SelectionGardee, () => false, () => true);
        // ItemContainer gardé : FindItemByProperty de base
        // compare les items hors garde (audit UIA, équipe B).
        if (patternInterface == PatternInterface.ItemContainer)
            return new FournisseurItemContainerGarde(ChercherItemGarde);
        // Scroll gardé (balayage anomalies latentes
        // 2026-12-05) : la base rend le peer du ScrollViewer
        // interne tel quel — son SetScrollPercent laisse
        // passer NaN (voir FournisseurScrollGarde).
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
        // Parité base : ResetChildrenCache d'abord (UIA-11/15).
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
            // TabControl : sélection unique, SelectedItem public.
            object? selection = Controle.SelectedItem;
            if (selection != null)
            {
                AutomationPeer? peer = FindOrCreateItemAutomationPeer(selection);
                // Fournisseur connecté (UIA-11) : avant
                // toute navigation d'arbre, le peer
                // sélectionné n'est pas connecté et
                // GetSelection rendait une sélection vide.
                if (peer != null && UiaHelper.FournisseurConnecte(peer, this, ProviderFromPeer,
                    () => ResetChildrenCache()) is { } fournisseur)
                    fournisseurs.Add(fournisseur);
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
/// Peer d'accessibilité (UIA) d'un onglet de
/// <see cref="TabControlCustom"/> : même contrat que le
/// TabItem de base (motif SelectionItem), nom gardé —
/// ItemAutomationPeer.GetNameCore appelle item.ToString()
/// sans garde, et le GetNameCore du TabItem passe par le
/// Header (Content.ToString() sans garde via GetPlainText).
/// Repli : le texte de l'en-tête résolu par la résolution
/// gardée du ComboBox (getter/ToString hostiles → chaîne
/// vide), marqueurs d'accès retirés pour un en-tête chaîne
/// comme le fait le peer de base.
/// </summary>
public class TabItemCustomAutomationPeer : TabItemAutomationPeer
{
    private readonly TabControlCustom _controle;
    private readonly TabControlCustomAutomationPeer _peerControle;

    /// <summary>Crée le peer pour l'onglet donné.</summary>
    public TabItemCustomAutomationPeer(object item, TabControlCustomAutomationPeer peerControle)
        : base(item, peerControle)
    {
        // UIA-15 : neutralisation dès la naissance (voir
        // ListBoxItemCustomAutomationPeer).
        UiaHelper.NeutraliserWrapperHostile(this, peerControle, ProviderFromPeer);
        _controle = (TabControlCustom)peerControle.Owner;
        _peerControle = peerControle;
    }
    // Parent UIA (VAL-63/UIA-11) : GetParentCore est interne
    // non remplaçable hors assembly, mais ItemAutomationPeer
    // ne le remplace pas (sources WPF) — le parent vient du
    // champ _parent natif, maintenu sur le peer réel par
    // TrySetParentInfo et UpdateChildrenInternal : la
    // neutralisation du wrapper (_itemsControlAutomationPeer)
    // ne casse ni GetParent ni IsItemInAutomationTree.


    // Nom sans base.GetNameCore() (UIA-11/15, racine, même
    // patron que ListBoxItemCustomAutomationPeer) : la base
    // exécute ContainerFromItem, le conteneur recyclable et
    // Header.ToString()/item.ToString() sans garde pendant
    // la lecture UIA. Onglet XAML : Name posé, sinon
    // en-tête (chaîne marqueurs d'accès retirés comme la
    // base, élément visuel par son texte visible, objet par
    // la résolution gardée). Item brut (ItemsSource) :
    // NomItemGarde (Name posé, texte d'en-tête affiché,
    // DisplayMemberPath/ItemStringFormat gardés).
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        if (Item is Controls.TabItem onglet)
        {
            string? nomPose = null;
            try { nomPose = AutomationProperties.GetName(onglet); }
            catch { /* Nom posé illisible : en-tête ci-dessous. */ }
            // Name posé rendu verbatim (parité native,
            // AK-01) : notre pose interne MettreAJourNomUia
            // est déjà sans marqueur ; un Name consommateur
            // « _X » reste « _X » comme la base.
            if (!string.IsNullOrEmpty(nomPose)) return nomPose;
            object? header = null;
            try { header = onglet.Header; }
            catch { /* En-tête illisible : nom vide ci-dessous. */ }
            if (header == null) return string.Empty;
            if (header is string texte) return RetirerMarqueursAcces(texte);
            if (header is DependencyObject headerVisuel)
            {
                string visuel = UiaHelper.TexteVisuelGarde(headerVisuel);
                if (!string.IsNullOrEmpty(visuel)) return visuel;
            }
            return RetirerMarqueursAcces(ComboBoxCustom.ResoudreTexteAffiche(header, null));
        }
        return UiaHelper.NomItemGarde(_controle, Item, _controle.DisplayMemberPath);
    }

    // Même garde LabeledBy que ListBoxItemCustom-
    // AutomationPeer (UIA-11/15) : la base compare les
    // items (ContainerFromItem) pendant GetName().
    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore()
        => UiaHelper.ConteneurParBalayage(_controle, Item) is UIElement conteneur
            ? UiaHelper.EtiquetteGardee(conteneur)!
            : null!;

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.AideConteneurGardee(_controle, Item);
        try { return base.GetHelpTextCore(); }
        catch { return UiaHelper.AideConteneurGardee(_controle, Item); }
    }

    // GetAutomationIdCore de base passe par le conteneur
    // recyclable quand l'item n'a pas de conteneur réalisé :
    // PrepareItemContainer exécute le sélecteur de template
    // et les convertisseurs du consommateur — hostile =
    // exception vers le client. Repli : l'AutomationId posé
    // sur le conteneur réalisé, sinon vide.
    /// <inheritdoc/>
    protected override string GetAutomationIdCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.AutomationIdConteneurGarde(_controle, Item);
        try { return base.GetAutomationIdCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return UiaHelper.AutomationIdConteneurGarde(_controle, Item); }
        catch { return UiaHelper.AutomationIdConteneurGarde(_controle, Item); }
    }

    // GetPositionInSetCore de base finit sur
    // Items.IndexOf(item) (Equals) : hostile = exception
    // quand le lecteur d'écran annonce « onglet 2 sur 4 ».
    // Repli : balayage par index/référence.
    /// <inheritdoc/>
    protected override int GetPositionInSetCore()
    {
        // Peer sain d'un contrôle contenant un hostile :
        // wrapper neutralisé, la base répond -1 depuis le
        // parent inerte (UIA-11 journal 61) — repli par
        // référence, comme ListBoxItemCustomAutomationPeer.
        if (UiaHelper.ItemEqualsHostile(Item)
            || UiaHelper.ContientItemEqualsHostile(_peerControle, _controle))
            return UiaHelper.PositionItemReference(_controle, Item);
        try { return base.GetPositionInSetCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return UiaHelper.PositionItemReference(_controle, Item); }
        catch { return UiaHelper.PositionItemReference(_controle, Item); }
    }

    /// <inheritdoc/>
    protected override int GetSizeOfSetCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)
            || UiaHelper.ContientItemEqualsHostile(_peerControle, _controle))
            return UiaHelper.TailleEnsembleGardee(_controle);
        try { return base.GetSizeOfSetCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return UiaHelper.TailleEnsembleGardee(_controle); }
        catch { return UiaHelper.TailleEnsembleGardee(_controle); }
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.SelectionItem)
            return FournisseurItemGarde();
        // VirtualizedItem et ScrollItem (balayage anomalies
        // latentes 2026-12-05) : le GetPattern de base passe
        // par GetWrapperPeer() → ContainerFromItem (Equals
        // des items) pour VirtualizedItem, et rend le peer
        // lui-même pour ScrollItem, dont ScrollIntoView
        // appelle parent.ScrollIntoView(Item) — même
        // comparaison hostile. Le fournisseur gardé couvre
        // les trois motifs ; le motif n'est offert que si
        // la base l'offre (item virtualisé).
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
            return UiaHelper.MotifConteneurGarde(_controle, Item, patternInterface);
        try { return base.GetPattern(patternInterface); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return null; }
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
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.AccelerateurConteneurGarde(_controle, Item);
        try { return base.GetAcceleratorKeyCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return string.Empty; }
        catch { return string.Empty; }
    }

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.OrientationConteneurGarde(_controle, Item);
        try { return base.GetOrientationCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return AutomationOrientation.None; }
        catch { return AutomationOrientation.None; }
    }

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.RectangleConteneurGarde(_controle, Item);
        try { return base.GetBoundingRectangleCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return Rect.Empty; }
        catch { return Rect.Empty; }
    }

    /// <inheritdoc/>
    protected override Point GetClickablePointCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.PointCliquableConteneurGarde(_controle, Item);
        try { return base.GetClickablePointCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return new Point(double.NaN, double.NaN); }
        catch { return new Point(double.NaN, double.NaN); }
    }

    /// <inheritdoc/>
    protected override bool IsOffscreenCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.HorsEcranConteneurGarde(_controle, Item);
        try { return base.IsOffscreenCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return true; }
        catch { return true; }
    }

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.FocusClavierConteneurGarde(_controle, Item);
        try { return base.HasKeyboardFocusCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return false; }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.FocusableClavierConteneurGarde(_controle, Item);
        try { return base.IsKeyboardFocusableCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return false; }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool IsEnabledCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.ActiveConteneurGarde(_controle, Item);
        try { return base.IsEnabledCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return _controle.IsEnabled; }
        catch { return _controle.IsEnabled; }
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
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.StatutConteneurGarde(_controle, Item);
        try { return base.GetItemStatusCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return UiaHelper.StatutConteneurGarde(_controle, Item); }
        catch { return UiaHelper.StatutConteneurGarde(_controle, Item); }
    }

    /// <inheritdoc/>
    protected override bool IsRequiredForFormCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.RequisFormulaireConteneurGarde(_controle, Item);
        try { return base.IsRequiredForFormCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return UiaHelper.RequisFormulaireConteneurGarde(_controle, Item); }
        catch { return UiaHelper.RequisFormulaireConteneurGarde(_controle, Item); }
    }

    /// <inheritdoc/>
    protected override bool IsPasswordCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return false;
        try { return base.IsPasswordCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return false; }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool IsContentElementCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.ContenuConteneurGarde(_controle, Item);
        try { return base.IsContentElementCore(); }
        catch { return UiaHelper.ContenuConteneurGarde(_controle, Item); }
    }

    /// <inheritdoc/>
    protected override bool IsControlElementCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.ControleConteneurGarde(_controle, Item);
        try { return base.IsControlElementCore(); }
        catch { return UiaHelper.ControleConteneurGarde(_controle, Item); }
    }

    /// <inheritdoc/>
    protected override void SetFocusCore()
        => UiaHelper.FocaliserItemGarde(_controle, Item, () => FournisseurItemGarde().Realize());

    private FournisseurSelectionItemGarde FournisseurItemGarde() =>
        new(this,
            () => Item,
            () => UiaHelper.EstSelectionneGarde(_controle, Item),
            // Parent réel conservé : ItemsControlAutomationPeer
            // rend le peer inerte après neutralisation du
            // wrapper d'un item hostile.
            () => UiaHelper.FournisseurConnecte(_peerControle, _peerControle, ProviderFromPeer,
                () => _peerControle.GetChildren())!,
            () => UiaHelper.RealiserItemParIndex(_controle, Item),
            mode => UiaHelper.SelectionnerItemParIndex(_controle, Item, mode));

    // Même garde AccessKey que les peers de contrôle
    // (AccessKeyPressed lève le handler du consommateur
    // pendant la lecture UIA) ; item virtualisé hors
    // arbre = ElementNotAvailable, comme les autres Cores.
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.CleAccesConteneurGarde(_controle, Item);
        try { return base.GetAccessKeyCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_controle, Item)) throw; return string.Empty; }
        catch { return string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Pastille Badge strictement Raw-only (UIA-12).
        // Wrapper neutralisé (item Equals-hostile) : la base
        // perdrait les enfants d'en-tête sans lever — repli
        // gardé direct.
        if (UiaHelper.ItemEqualsHostile(Item)) return EnfantsGardesOnglet();
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch
        {
            return EnfantsGardesOnglet();
        }
    }

    // Repli gardé : enfants d'en-tête par marche visuelle
    // gardée + enfants du contenu si l'onglet est actif
    // (miroir de TabItemAutomationPeer.GetChildrenCore de
    // base, qui lève si un enfant du template a un
    // OnCreateAutomationPeer qui lève).
    private List<AutomationPeer> EnfantsGardesOnglet()
    {
        var enfants = UiaHelper.EnfantsConteneurGardes(_controle, Item);
        try
        {
            if (UiaHelper.ConteneurParBalayage(_controle, Item) is Controls.TabItem onglet
                && onglet.IsSelected
                && _controle.SelectedContentHostUIA is { } hote)
                enfants.AddRange(UiaHelper.CollecterPeersVisuels(hote));
        }
        catch
        {
            // Contenu écarté, en-tête conservée.
        }
        return enfants;
    }

    // Équivalent gardé de AccessText.RemoveAccessKeyMarker
    // (interne à WPF, sources relues) : seul le PREMIER
    // marqueur d'accès simple est retiré (un « _ » suivi
    // d'un caractère autre que « _ », jamais en dernière
    // position), puis « __ » devient un « _ » littéral. La
    // version précédente retirait tous les « _ » simples :
    // « a_b_c » devenait « abc » au lieu de « ab_c ».
    internal static string RetirerMarqueursAcces(string texte)
        => UiaHelper.RetirerMarqueursAcces(texte);
}
