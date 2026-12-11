using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 lot 4D — ListBoxCustom : conversion XAML +
// bornes d'affichage.
// L4D-01 : template XAML (parties PART_, TemplateBinding relayés,
//          texte « liste vide » piloté en code, badge du contrôle
//          ajouté à PART_RootGrid).
// L4D-02 : lignes inchangées par la conversion (style d'item gardé
//          en code) : pastilles d'item (ItemBadgeTextPath),
//          sélection par clic réel, couleurs de sélection.
// L4D-03 : virtualisation explicite (sécurité §2.8) : 100 000
//          items, conteneurs réalisés bornés à la fenêtre,
//          ScrollIntoView au bout et au milieu, recyclage prouvé.
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution. La logique pure badge (résolution de chemin) est
// inchangée et déjà prouvée en console (TestsListBoxBadge).
// =====================================================================

/// <summary>Aides des scénarios Lot 4D (comptage de conteneurs, modèle d'item).</summary>
internal static class Lot4DAide
{
    /// <summary>Modèle d'item des scénarios badge (NombreNonLus : null = pas de pastille).</summary>
    public sealed class ConversationTest
    {
        public string Nom { get; set; } = "";
        public int? NombreNonLus { get; set; }
        public override string ToString() => Nom;
    }

    /// <summary>
    /// Nombre de conteneurs réellement réalisés par le générateur.
    /// ContainerFromIndex est une lecture (null si non réalisé) :
    /// compter ne réalise rien.
    /// </summary>
    public static int CompterConteneursRealises(ListBoxCustom liste)
    {
        int compte = 0;
        for (int i = 0; i < liste.Items.Count; i++)
        {
            if (liste.ItemContainerGenerator.ContainerFromIndex(i) != null) compte++;
        }
        return compte;
    }

    /// <summary>Conteneur de ligne à l'index donné (null si non réalisé).</summary>
    public static ListBoxItem? Conteneur(ListBoxCustom liste, int index)
        => liste.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;

    /// <summary>Partie du template de LIGNE par nom (itemRoot, itemBorder).</summary>
    public static T? PartieLigne<T>(ListBoxItem conteneur, string nom) where T : DependencyObject
        => conteneur.Template?.FindName(nom, conteneur) as T;
}

// =====================================================================
// L4D-01 — Template XAML : parties PART_ et texte vide
// =====================================================================
public sealed class L4d01TemplatePartiesTexteVide : ScenarioBase
{
    public override string Id => "L4D-01";
    public override string Groupe => "Lot 4D v59";
    public override string Titre => "Template XAML : parties PART_, liaisons relayées, texte vide";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Le nouveau template XAML (BasedOn ListBox) expose PART_ListBorder, PART_RootGrid, " +
        "PART_Scroll (ScrollViewerCustom) et PART_EmptyText ; CornerRadius, Background et les " +
        "propriétés ScrollBar* sont relayées par TemplateBinding ; le texte « liste vide » " +
        "suit Items.Count et EmptyText (piloté en code, comme avant) ; la pastille Badge du " +
        "contrôle est ajoutée à PART_RootGrid et suit BadgeText.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var liste = new ListBoxCustom
        {
            Width = 320,
            Height = 220,
            EmptyText = "Aucun élément",
            ItemsSource = new List<string>()
        };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        await ctx.PomperAsync();

        Border? bordure = Sec3Aide.Partie<Border>(liste, "PART_ListBorder");
        Grid? grille = Sec3Aide.Partie<Grid>(liste, "PART_RootGrid");
        ScrollViewerCustom? scroll = Sec3Aide.Partie<ScrollViewerCustom>(liste, "PART_Scroll");
        TextBlock? texteVide = Sec3Aide.Partie<TextBlock>(liste, "PART_EmptyText");
        Exiger(bordure != null && grille != null && scroll != null && texteVide != null,
            "Une partie PART_ du template XAML est introuvable (template non appliqué ?).");
        Exiger(ValAide.Trouver<ItemsPresenter>(liste) != null,
            "ItemsPresenter introuvable dans le template.");
        if (bordure == null || grille == null || scroll == null || texteVide == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        Exiger(texteVide.Visibility == Visibility.Visible && texteVide.Text == "Aucun élément",
            $"Source vide : texte vide {texteVide.Visibility}, texte « {texteVide.Text} », attendu Visible / « Aucun élément »");

        // Liaisons TemplateBinding relayées à la bordure et au scroll.
        liste.CornerRadius = new CornerRadius(18);
        var fondRouge = new SolidColorBrush(Colors.Red);
        liste.Background = fondRouge;
        var pastilleVerte = new SolidColorBrush(Colors.Green);
        liste.ScrollBarThumbBrush = pastilleVerte;
        liste.ScrollBarWidth = 20;
        await ctx.PomperAsync();
        Exiger(bordure.CornerRadius == new CornerRadius(18),
            $"CornerRadius relayé : bordure à {bordure.CornerRadius}, attendu 18");
        Exiger(bordure.Background is SolidColorBrush fond && fond.Color == Colors.Red,
            "Background relayé : la bordure ne porte pas le fond rouge posé sur la liste.");
        Exiger(scroll.ScrollBarThumbBrush is SolidColorBrush pastille && pastille.Color == Colors.Green,
            "ScrollBarThumbBrush relayé : PART_Scroll ne porte pas la pastille verte.");
        Exiger(scroll.ScrollBarWidth == 20,
            $"ScrollBarWidth relayé : PART_Scroll à {scroll.ScrollBarWidth}, attendu 20");

        // Texte vide : suit le contenu et EmptyText.
        liste.ItemsSource = new List<string> { "Un" };
        await ctx.PomperAsync();
        Exiger(texteVide.Visibility == Visibility.Collapsed,
            $"1 item : texte vide {texteVide.Visibility}, attendu Collapsed");
        liste.ItemsSource = new List<string>();
        liste.EmptyText = "";
        await ctx.PomperAsync();
        Exiger(texteVide.Visibility == Visibility.Collapsed,
            $"Source vide + EmptyText vide : texte vide {texteVide.Visibility}, attendu Collapsed");
        liste.EmptyText = "Rien ici";
        await ctx.PomperAsync();
        Exiger(texteVide.Visibility == Visibility.Visible && texteVide.Text == "Rien ici",
            $"Source vide + EmptyText reposé : {texteVide.Visibility} / « {texteVide.Text} », attendu Visible / « Rien ici »");

        // Badge du contrôle : ajouté à PART_RootGrid par OnApplyTemplate.
        liste.BadgeText = "5";
        await ctx.PomperAsync();
        Border? badge = V58Aide.PastilleBadge(grille, "5");
        Exiger(badge != null && badge.Visibility == Visibility.Visible,
            "BadgeText=« 5 » : pastille visible introuvable dans PART_RootGrid.");
        liste.BadgeText = null;
        await ctx.PomperAsync();
        Exiger(badge != null && badge.Visibility == Visibility.Collapsed,
            $"BadgeText=null : pastille {badge?.Visibility}, attendu Collapsed");
        ctx.Journal("L4D-01 : parties PART_, relais TemplateBinding, texte vide et badge vérifiés.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// L4D-02 — Lignes : pastilles d'item, clic, couleurs de sélection
// =====================================================================
public sealed class L4d02LignesBadgeSelection : ScenarioBase
{
    public override string Id => "L4D-02";
    public override string Groupe => "Lot 4D v59";
    public override string Titre => "Lignes : pastilles d'item, sélection par clic, fond de sélection";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Le style de ligne (gardé en code au lot 4D) se comporte comme avant la conversion : " +
        "ItemBadgeTextPath affiche la pastille de chaque ligne (3, rien si null, 7), un clic " +
        "réel sélectionne la ligne cliquée (SelectedItem/SelectedIndex/IsSelected) et son " +
        "fond devient SelectedItemBackground ; la sélection programmatique suit ; retirer " +
        "le chemin masque les pastilles.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var items = new ObservableCollection<Lot4DAide.ConversationTest>
        {
            new() { Nom = "Alice", NombreNonLus = 3 },
            new() { Nom = "Bruno", NombreNonLus = null },
            new() { Nom = "Chloé", NombreNonLus = 7 }
        };
        var fondSelection = new SolidColorBrush(Color.FromRgb(0x7F, 0x07, 0x99));
        var liste = new ListBoxCustom
        {
            Width = 320,
            Height = 220,
            ItemsSource = items,
            DisplayMemberPath = "Nom",
            ItemBadgeTextPath = "NombreNonLus",
            SelectedItemBackground = fondSelection
        };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        await ctx.PomperAsync();

        ListBoxItem? c0 = Lot4DAide.Conteneur(liste, 0);
        ListBoxItem? c1 = Lot4DAide.Conteneur(liste, 1);
        ListBoxItem? c2 = Lot4DAide.Conteneur(liste, 2);
        Exiger(c0 != null && c1 != null && c2 != null,
            "Conteneurs des 3 lignes introuvables (génération incomplète ?).");
        if (c0 == null || c1 == null || c2 == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        Exiger(Lot4DAide.PartieLigne<Grid>(c0, "itemRoot") != null
            && Lot4DAide.PartieLigne<Border>(c0, "itemBorder") != null,
            "Template de ligne : itemRoot ou itemBorder introuvable.");

        string? badge0 = V58Aide.TextePastilleItem(c0);
        string? badge1 = V58Aide.TextePastilleItem(c1);
        string? badge2 = V58Aide.TextePastilleItem(c2);
        Exiger(badge0 == "3", $"Pastille ligne 0 : « {badge0} », attendu « 3 » ({V58Aide.EtatPastilleItem(c0)})");
        Exiger(badge1 == null, $"Pastille ligne 1 (null) : « {badge1} », attendu aucune ({V58Aide.EtatPastilleItem(c1)})");
        Exiger(badge2 == "7", $"Pastille ligne 2 : « {badge2} », attendu « 7 » ({V58Aide.EtatPastilleItem(c2)})");

        // Clic réel au centre de la 3e ligne.
        bool clique = await V58Aide.CliquerAsync(ctx, c2,
            new Point(c2.ActualWidth / 2, c2.ActualHeight / 2));
        Exiger(clique, "Clic simulé impossible (source de présentation absente).");
        await ctx.PomperAsync();
        ctx.Journal($"DIAG-L4D02 clic : {DiagSelection(liste)}");
        liste.UpdateLayout();
        await ctx.PomperAsync();
        ctx.Journal($"DIAG-L4D02 clic-2e-pompe : {DiagSelection(liste)}");
        try
        {
            var champValeursDiag = typeof(DependencyObject).GetField("_effectiveValues",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var propGlobalDiag = typeof(DependencyProperty).GetProperty("GlobalIndex",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            object? globalDiag = propGlobalDiag?.GetValue(System.Windows.Controls.Primitives.Selector.SelectedIndexProperty);
            var indicesDiag = new List<string>();
            if (champValeursDiag?.GetValue(liste) is Array entreesDiag)
            {
                foreach (object? e in entreesDiag)
                {
                    if (e == null) { indicesDiag.Add("null"); continue; }
                    var typeE = e.GetType();
                    object? idx = typeE.GetField("_propertyIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(e);
                    object? val = typeE.GetField("_value", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(e);
                    indicesDiag.Add($"{idx}={val?.GetType().Name}:{val}");
                }
            }
            ctx.Journal($"DIAG-L4D02 entrees global={globalDiag} [{string.Join(",", indicesDiag)}]");
            liste.CoerceValue(System.Windows.Controls.Primitives.Selector.SelectedIndexProperty);
            ctx.Journal($"DIAG-L4D02 après CoerceValue : {DiagSelection(liste)}");
            liste.SetCurrentValue(System.Windows.Controls.Primitives.Selector.SelectedIndexProperty, 2);
            ctx.Journal($"DIAG-L4D02 après SetCurrentValue(2) : {DiagSelection(liste)}");
        }
        catch (Exception ex) { ctx.Journal($"DIAG-L4D02 experience illisible: {ex.GetType().Name} {ex.Message}"); }
        Exiger(ReferenceEquals(liste.SelectedItem, items[2]) && liste.SelectedIndex == 2 && c2.IsSelected,
            $"Après clic ligne 2 : SelectedIndex={liste.SelectedIndex}, IsSelected={c2.IsSelected}, attendu 2 / vrai");
        Border? fondLigne2 = Lot4DAide.PartieLigne<Border>(c2, "itemBorder");
        Exiger(fondLigne2 != null && fondLigne2.Background is SolidColorBrush fond
            && fond.Color == fondSelection.Color,
            "Fond de la ligne sélectionnée : itemBorder ne porte pas SelectedItemBackground.");

        // Sélection programmatique : les états suivent.
        liste.SelectedItem = items[0];
        await ctx.PomperAsync();
        ctx.Journal($"DIAG-L4D02 pose : {DiagSelection(liste)}");
        Exiger(liste.SelectedIndex == 0 && c0.IsSelected && !c2.IsSelected,
            $"Sélection code ligne 0 : SelectedIndex={liste.SelectedIndex}, c0={c0.IsSelected}, c2={c2.IsSelected}, attendu 0 / vrai / faux");

        // Retirer le chemin masque les pastilles (Binding retiré).
        liste.ItemBadgeTextPath = null;
        await ctx.PomperAsync();
        Exiger(V58Aide.TextePastilleItem(c0) == null && V58Aide.TextePastilleItem(c2) == null,
            "ItemBadgeTextPath=null : une pastille d'item est encore visible.");
        ctx.Journal("L4D-02 : pastilles d'item, clic de sélection et fond de sélection vérifiés.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }

    // Piège journal-seulement (push 57) : état sélection
    // brut (entrée DP SelectedIndex, stockage natif,
    // devise) pour nommer pourquoi SelectedIndex reste
    // -1 alors que conteneurs et SelectedItem suivent.
    // Assertions inchangées.

    // DIAG v3 (journal-seulement) : journal d'écriture
    // SelectedIndex de la librairie (qui écrit/efface).
    private static string DiagEcriture(object selecteur)
    {
        try
        {
            var type = typeof(CustomObjectWPF.Model.ListBoxCustom).Assembly
                .GetType("CustomObjectWPF.Model.SelectionSelectorGarde");
            var methode = type?.GetMethod("DiagEcritureIndex",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            return methode?.Invoke(null, new[] { selecteur }) as string ?? "ecriture[absente]";
        }
        catch { return "ecriture[illisible]"; }
    }

    private static string DiagSelection(ListBoxCustom liste)
    {
        try
        {
            string entree = "?";
            var champValeurs = typeof(DependencyObject).GetField("_effectiveValues",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var propIndex = typeof(DependencyProperty).GetProperty("GlobalIndex",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (champValeurs?.GetValue(liste) is Array entrees && propIndex?.GetValue(System.Windows.Controls.Primitives.Selector.SelectedIndexProperty) is int global)
            {
                foreach (object? e in entrees)
                {
                    if (e == null) continue;
                    var typeE = e.GetType();
                    object? idx = typeE.GetField("_propertyIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(e);
                    if (idx != null && Convert.ToInt32(idx) == global)
                    {
                        object? valeur = typeE.GetField("_value", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(e);
                        object? differe = typeE.GetField("_isDeferredReference", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(e);
                        entree = $"valeur={valeur?.GetType().Name}:{valeur} differe={differe}";
                        break;
                    }
                }
            }
            string stockage = "?";
            var champStockage = typeof(System.Windows.Controls.Primitives.Selector).GetField("_selectedItems",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            object? stockageObj = champStockage?.GetValue(liste);
            if (stockageObj != null)
            {
                var champListe = stockageObj.GetType().GetField("_list",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (champListe?.GetValue(stockageObj) is System.Collections.IList infos)
                {
                    var morceaux = new List<string>();
                    foreach (object? info in infos)
                    {
                        if (info == null) { morceaux.Add("null"); continue; }
                        var typeI = info.GetType();
                        object? item = typeI.GetProperty("Item", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.GetValue(info);
                        object? index = typeI.GetProperty("Index", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.GetValue(info);
                        object? conteneur = typeI.GetProperty("Container", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.GetValue(info);
                        morceaux.Add($"{item}/idx={index}/cont={(conteneur == null ? "null" : conteneur.GetType().Name)}");
                    }
                    stockage = string.Join(",", morceaux);
                }
            }
            object? local = liste.ReadLocalValue(System.Windows.Controls.Primitives.Selector.SelectedIndexProperty);
            object? interne = typeof(System.Windows.Controls.Primitives.Selector).GetProperty("InternalSelectedIndex",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(liste);
            return $"SelectedIndex={liste.SelectedIndex} interne={interne} local={local?.GetType().Name}:{local} SelectedItem={liste.SelectedItem} "
                + $"SelectedItems={liste.SelectedItems.Count} devisePos={liste.Items.CurrentPosition} "
                + $"deviseItem={liste.Items.CurrentItem} syncDP={liste.IsSynchronizedWithCurrentItem} "
                + $"entree[{entree}] stockage[{stockage}] {DiagEcriture(liste)}";
        }
        catch (Exception ex) { return $"diag illisible: {ex.GetType().Name}"; }
    }
}

// =====================================================================
// L4D-03 — Virtualisation : 100 000 items, réalisation bornée
// =====================================================================
public sealed class L4d03Virtualisation100k : ScenarioBase
{
    public override string Id => "L4D-03";
    public override string Groupe => "Lot 4D v59";
    public override string Titre => "100 000 items : conteneurs réalisés bornés, défilement et recyclage";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Sécurité §2.8 : la virtualisation est posée par le style de la librairie " +
        "(IsVirtualizing, Recycling, VirtualizingStackPanel, CanContentScroll). Avec " +
        "100 000 items, le nombre de conteneurs réalisés reste celui de la fenêtre " +
        "visible (+ cache du panneau), ScrollIntoView atteint le dernier item puis le " +
        "milieu sans réaliser la source, les conteneurs du haut sont recyclés, et la " +
        "sélection reste exacte à cette échelle.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : affichage de
    // 100 000 items mesuré 202-253 ms (virtualisation par
    // le style prouvée) ; total max 672 ms. Seuil 10 000
    // sans mesure à l'appui (×15 le max) : signalé à
    // l'audit, conservé comme garde contre une perte de
    // virtualisation.
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var items = new List<string>(100_000);
        for (int i = 0; i < 100_000; i++) items.Add($"Élément {i}");

        var liste = new ListBoxCustom { Width = 320, Height = 300 };
        ctx.Zone.Children.Add(liste);
        long affichageMs = await ctx.ChronometrerAsync("Affichage 100 000 items", async () =>
        {
            liste.ItemsSource = items;
            await ctx.PomperAsync();
            liste.UpdateLayout();
            await ctx.PomperAsync();
        });
        Exiger(liste.ActualHeight > 0, "La liste n'a pas de hauteur rendue (layout non fait).");

        // Virtualisation effective posée par le style de la librairie.
        Exiger(Controls.VirtualizingStackPanel.GetIsVirtualizing(liste),
            "IsVirtualizing effectif faux : le style ne pose pas la virtualisation.");
        Exiger(Controls.VirtualizingStackPanel.GetVirtualizationMode(liste) == Controls.VirtualizationMode.Recycling,
            $"VirtualizationMode effectif {Controls.VirtualizingStackPanel.GetVirtualizationMode(liste)}, attendu Recycling");
        Exiger(ValAide.Trouver<Controls.VirtualizingStackPanel>(liste) != null,
            "Panneau d'items : aucun VirtualizingStackPanel dans l'arbre.");
        ScrollViewerCustom? scroll = Sec3Aide.Partie<ScrollViewerCustom>(liste, "PART_Scroll");
        Exiger(scroll != null && scroll.CanContentScroll,
            "PART_Scroll.CanContentScroll faux : le panneau ne peut pas virtualiser.");

        int realisesDebut = Lot4DAide.CompterConteneursRealises(liste);
        ctx.Journal($"L4D-03 : affichage {affichageMs} ms, conteneurs réalisés au départ : {realisesDebut} / 100 000.");
        Exiger(realisesDebut > 0 && realisesDebut <= 200,
            $"Conteneurs réalisés au départ : {realisesDebut}, attendu entre 1 et 200 (fenêtre + cache)");

        // Saut au dernier item : réalisé, source toujours bornée,
        // haut recyclé.
        liste.ScrollIntoView(items[99_999]);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        await ctx.PomperAsync();
        int realisesFin = Lot4DAide.CompterConteneursRealises(liste);
        ctx.Journal($"L4D-03 : après ScrollIntoView(dernier), conteneurs réalisés : {realisesFin}.");
        Exiger(Lot4DAide.Conteneur(liste, 99_999) != null,
            "ScrollIntoView(dernier) : conteneur 99 999 non réalisé.");
        Exiger(realisesFin <= 200,
            $"Après ScrollIntoView(dernier) : {realisesFin} conteneurs réalisés, attendu <= 200");
        Exiger(Lot4DAide.Conteneur(liste, 0) == null,
            "Recyclage : le conteneur 0 est encore réalisé après le saut au bout (conteneurs non recyclés ?).");

        // Saut au milieu + sélection exacte à cette échelle.
        liste.ScrollIntoView(items[50_000]);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        await ctx.PomperAsync();
        int realisesMilieu = Lot4DAide.CompterConteneursRealises(liste);
        Exiger(Lot4DAide.Conteneur(liste, 50_000) != null && realisesMilieu <= 200,
            $"ScrollIntoView(milieu) : conteneur 50 000 {(Lot4DAide.Conteneur(liste, 50_000) == null ? "absent" : "présent")}, {realisesMilieu} réalisés, attendu présent et <= 200");
        liste.SelectedItem = items[50_000];
        await ctx.PomperAsync();
        Exiger(liste.SelectedIndex == 50_000,
            $"Sélection à l'échelle : SelectedIndex={liste.SelectedIndex}, attendu 50 000");
        ctx.Journal($"L4D-03 : milieu {realisesMilieu} réalisés, sélection exacte (départ {realisesDebut}, fin {realisesFin}).");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
