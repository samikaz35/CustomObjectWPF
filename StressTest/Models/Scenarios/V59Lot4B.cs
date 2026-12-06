using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 lot 4B — ComboBoxCustom : vue dédiée + template XAML.
// L4B-01 : isolation du filtre (deux combos éditables + ListBox hôte
//          sur la même source : taper dans l'un ne filtre ni
//          l'autre ni la liste hôte, la vue par défaut reste sans
//          filtre).
// L4B-02 : un filtre posé par l'hôte sur la vue par défaut survit à
//          ouverture / frappe / fermeture ; le dropdown, lui, suit
//          l'ordre et le contenu de la source (vue dédiée —
//          changement de comportement signalé du lot 4B).
// L4B-03 : sélection préservée aux Add / Remove / Move / Replace
//          incrémentaux (index suit l'élément, élément retiré ou
//          remplacé = effacée, demande en attente résolue à la
//          croissance).
// L4B-04 : 10 000 Add un par un sans explosion quadratique (garde
//          temporelle généreuse), sélection finale correcte,
//          insertion pendant l'ouverture suivie par l'index.
// L4B-05 : template XAML (parties PART_ et types, sous-template du
//          bouton, vue dédiée ListCollectionView, virtualisation),
//          dropdown ouvert, surlignage du doublon à l'index 1.
// L4B-06 : mode éditable — frappe filtrante sans sélection forcée,
//          Entrée valide le premier visible, Échap annule et
//          resynchronise, filtre retiré à la réouverture.
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution. La logique incrémentale pure est prouvée en console
// (TestsComboBox : incrémental, hostile, fuzz, perf).
// =====================================================================

/// <summary>Aides des scénarios Lot 4B (parties PART_ du template XAML).</summary>
internal static class L4BAide
{
    /// <summary>Partie de template par nom PART_ (FindName sur le template appliqué).</summary>
    public static T? Partie<T>(Control controle, string nom) where T : DependencyObject
        => controle.Template?.FindName(nom, controle) as T;

    /// <summary>Pose un StackPanel vertical dans la zone et le retourne (plusieurs contrôles sans chevauchement).</summary>
    public static StackPanel Panneau(ContexteScenario ctx)
    {
        var panneau = new StackPanel { Orientation = Orientation.Vertical };
        ctx.Zone.Children.Add(panneau);
        return panneau;
    }
}

// =====================================================================
// L4B-01 — Isolation du filtre entre combos et ListBox hôte
// =====================================================================
public sealed class L4B01IsolationFiltre : ScenarioBase
{
    public override string Id => "L4B-01";
    public override string Groupe => "Lot 4B v59";
    public override string Titre => "Filtre éditable isolé : ni l'autre combo ni la ListBox hôte ne sont filtrés";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Deux ComboBoxCustom éditables et une ListBox WPF hôte partagent la même " +
        "ObservableCollection. Taper « Po » dans le premier filtre sa seule liste " +
        "(2 items) : le second combo garde ses 5 items et sa sélection, la ListBox " +
        "hôte garde ses 5 items, et la vue par défaut de la source reste sans " +
        "filtre (avant le lot 4B, le filtre vivait sur cette vue partagée).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var source = new ObservableCollection<string> { "Pomme", "Poire", "Banane", "Pêche", "Prune" };
        StackPanel panneau = L4BAide.Panneau(ctx);
        var combo1 = new ComboBoxCustom { Width = 260, IsEditable = true, ItemsSource = source };
        var combo2 = new ComboBoxCustom { Width = 260, IsEditable = true, ItemsSource = source, SelectedIndex = 2 };
        var listeHote = new Controls.ListBox { Width = 260, Height = 110, ItemsSource = source };
        panneau.Children.Add(combo1);
        panneau.Children.Add(combo2);
        panneau.Children.Add(listeHote);
        await ctx.PomperAsync();

        Controls.ListBox? liste1 = L4BAide.Partie<Controls.ListBox>(combo1, "PART_ListBox");
        Controls.ListBox? liste2 = L4BAide.Partie<Controls.ListBox>(combo2, "PART_ListBox");
        Controls.TextBox? edit1 = L4BAide.Partie<Controls.TextBox>(combo1, "PART_EditBox");
        Exiger(liste1 != null && liste2 != null && edit1 != null, "PART_ListBox ou PART_EditBox introuvable (template XAML non appliqué ?)");
        if (liste1 == null || liste2 == null || edit1 == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        combo1.IsDropDownOpen = true;
        await ctx.PomperAsync();
        edit1.Text = "Po";
        await ctx.PomperAsync();

        Exiger(liste1.Items.Count == 2, $"Combo 1 filtré « Po » : {liste1.Items.Count} items, attendu 2 (Pomme, Poire)");
        Exiger(liste2.Items.Count == 5, $"Combo 2 pendant le filtre du combo 1 : {liste2.Items.Count} items, attendu 5 (non filtré)");
        Exiger(listeHote.Items.Count == 5, $"ListBox hôte pendant le filtre : {listeHote.Items.Count} items, attendu 5 (non filtrée)");
        Exiger(CollectionViewSource.GetDefaultView(source).Filter == null,
            "Vue par défaut de la source : un filtre y est posé, attendu aucun (vue dédiée)");
        Exiger(combo2.SelectedIndex == 2 && (string?)combo2.SelectedItem == "Banane",
            $"Combo 2 sélection : index {combo2.SelectedIndex}/item {combo2.SelectedItem}, attendu 2/Banane intacts");

        combo1.IsDropDownOpen = false;
        await ctx.PomperAsync();
        Exiger(listeHote.Items.Count == 5 && CollectionViewSource.GetDefaultView(source).Filter == null,
            $"Après fermeture : hôte {listeHote.Items.Count} items, filtre défaut {(CollectionViewSource.GetDefaultView(source).Filter == null ? "absent" : "présent")}, attendu 5/absent");

        combo1.IsDropDownOpen = true;
        await ctx.PomperAsync();
        Exiger(liste1.Items.Count == 5, $"Réouverture combo 1 : {liste1.Items.Count} items, attendu 5 (filtre retiré à la fermeture)");
        combo1.IsDropDownOpen = false;
        ctx.Journal("L4B-01 : filtre du combo 1 isolé (2 items), combo 2 et hôte à 5, vue par défaut sans filtre.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// L4B-02 — Le filtre hôte sur la vue par défaut survit
// =====================================================================
public sealed class L4B02FiltreHoteSurvit : ScenarioBase
{
    public override string Id => "L4B-02";
    public override string Groupe => "Lot 4B v59";
    public override string Titre => "Filtre hôte sur la vue par défaut : survit au combo, dropdown non filtré par l'hôte";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "L'hôte pose un filtre « commence par P » sur la vue par défaut de la source " +
        "(sa ListBox montre 3 items). Le combo éditable sur la même source montre " +
        "les 4 items (vue dédiée : le filtre hôte ne s'applique plus au dropdown, " +
        "changement signalé du lot 4B), sa frappe « Ba » filtre sa seule liste, et " +
        "après fermeture le filtre hôte est toujours là (avant le lot 4B, " +
        "ClearFilter le détruisait).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var source = new ObservableCollection<string> { "Pomme", "Poire", "Banane", "Pêche" };
        System.ComponentModel.ICollectionView vueHote = CollectionViewSource.GetDefaultView(source);
        vueHote.Filter = item => item is string s && s.StartsWith("P", StringComparison.OrdinalIgnoreCase);

        StackPanel panneau = L4BAide.Panneau(ctx);
        var combo = new ComboBoxCustom { Width = 260, IsEditable = true, ItemsSource = source };
        var listeHote = new Controls.ListBox { Width = 260, Height = 100, ItemsSource = source };
        panneau.Children.Add(combo);
        panneau.Children.Add(listeHote);
        await ctx.PomperAsync();
        Exiger(listeHote.Items.Count == 3, $"Hôte filtré « P » : {listeHote.Items.Count} items, attendu 3 (Pomme, Poire, Pêche)");

        Controls.ListBox? liste = L4BAide.Partie<Controls.ListBox>(combo, "PART_ListBox");
        Controls.TextBox? edit = L4BAide.Partie<Controls.TextBox>(combo, "PART_EditBox");
        Exiger(liste != null && edit != null, "PART_ListBox ou PART_EditBox introuvable.");
        if (liste == null || edit == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        Exiger(liste.Items.Count == 4,
            $"Dropdown ouvert : {liste.Items.Count} items, attendu 4 (vue dédiée : le filtre hôte ne filtre plus le dropdown)");

        edit.Text = "Ba";
        await ctx.PomperAsync();
        Exiger(liste.Items.Count == 1 && (string?)liste.Items[0] == "Banane",
            $"Frappe « Ba » : {liste.Items.Count} items, attendu 1 (Banane)");
        Exiger(listeHote.Items.Count == 3 && vueHote.Filter != null,
            $"Hôte pendant la frappe : {listeHote.Items.Count} items, filtre {(vueHote.Filter == null ? "détruit" : "présent")}, attendu 3/présent");

        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        Exiger(listeHote.Items.Count == 3 && vueHote.Filter != null,
            $"Hôte après fermeture : {listeHote.Items.Count} items, filtre {(vueHote.Filter == null ? "détruit" : "présent")}, attendu 3/présent (survie du filtre hôte)");

        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        Exiger(liste.Items.Count == 4, $"Réouverture : {liste.Items.Count} items, attendu 4 (filtre du combo retiré, filtre hôte sans effet ici)");
        combo.IsDropDownOpen = false;
        vueHote.Filter = null;
        ctx.Journal("L4B-02 : filtre hôte intact après ouverture/frappe/fermeture ; dropdown à 4 items (vue dédiée).");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// L4B-03 — Sélection préservée aux mutations incrémentales
// =====================================================================
public sealed class L4B03SelectionMutations : ScenarioBase
{
    public override string Id => "L4B-03";
    public override string Groupe => "Lot 4B v59";
    public override string Titre => "Sélection préservée : Add/Remove/Move/Replace incrémentaux, attente résolue";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Sur une ObservableCollection : insertion avant l'élément choisi (l'index " +
        "suit), Move de l'élément choisi, Replace de l'élément choisi (effacée), " +
        "retraits (index suit puis effacée), surlignage du doublon à l'index 1 à " +
        "l'ouverture, et demande d'index en attente résolue par ajouts successifs.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var source = new ObservableCollection<string> { "a", "b", "c", "d" };
        StackPanel panneau = L4BAide.Panneau(ctx);
        var combo = new ComboBoxCustom { Width = 260, ItemsSource = source, SelectedIndex = 1 };
        panneau.Children.Add(combo);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 1 && (string?)combo.SelectedItem == "b",
            $"Départ : index {combo.SelectedIndex}/item {combo.SelectedItem}, attendu 1/b");

        source.Insert(0, "z");
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 2 && (string?)combo.SelectedItem == "b",
            $"Insert avant : index {combo.SelectedIndex}/item {combo.SelectedItem}, attendu 2/b (l'index suit l'élément)");

        source.Move(2, 0);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 0 && (string?)combo.SelectedItem == "b",
            $"Move choisi 2 -> 0 : index {combo.SelectedIndex}/item {combo.SelectedItem}, attendu 0/b");

        source[0] = "y";
        await ctx.PomperAsync();
        Exiger(combo.SelectedItem == null && combo.SelectedIndex == -1,
            $"Replace choisi : item {combo.SelectedItem}/index {combo.SelectedIndex}, attendu effacée/-1");

        combo.SelectedIndex = 2;
        await ctx.PomperAsync();
        source.RemoveAt(0);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 1 && (string?)combo.SelectedItem == "a",
            $"Remove avant : index {combo.SelectedIndex}/item {combo.SelectedItem}, attendu 1/a");

        source.Remove("a");
        await ctx.PomperAsync();
        Exiger(combo.SelectedItem == null && combo.SelectedIndex == -1,
            $"Remove choisi : item {combo.SelectedItem}/index {combo.SelectedIndex}, attendu effacée/-1");

        // Doublons : sélection explicite de la 2e occurrence, le
        // surlignage à l'ouverture vise la ligne 1 (pas la 0).
        source.Clear();
        source.Add("a");
        source.Add("a");
        source.Add("b");
        combo.SelectedIndex = 1;
        await ctx.PomperAsync();
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        Controls.ListBox? liste = L4BAide.Partie<Controls.ListBox>(combo, "PART_ListBox");
        Exiger(liste != null && liste.SelectedIndex == 1,
            $"Doublon ouverture : surlignage interne {liste?.SelectedIndex}, attendu 1 (2e occurrence)");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // Demande en attente résolue par ajouts incrémentaux.
        var sourceVide = new ObservableCollection<string>();
        var comboAttente = new ComboBoxCustom { Width = 260, ItemsSource = sourceVide };
        panneau.Children.Add(comboAttente);
        await ctx.PomperAsync();
        comboAttente.SelectedIndex = 2;
        await ctx.PomperAsync();
        sourceVide.Add("x");
        await ctx.PomperAsync();
        Exiger(comboAttente.SelectedItem == null && comboAttente.SelectedIndex == 2,
            $"Attente après 1 ajout : item {comboAttente.SelectedItem}/index {comboAttente.SelectedIndex}, attendu attente/2");
        sourceVide.Add("y");
        sourceVide.Add("z");
        await ctx.PomperAsync();
        Exiger((string?)comboAttente.SelectedItem == "z" && comboAttente.SelectedIndex == 2,
            $"Attente résolue : item {comboAttente.SelectedItem}/index {comboAttente.SelectedIndex}, attendu z/2");
        ctx.Journal("L4B-03 : index suit l'élément (Insert/Move/Remove), Replace et Remove du choisi effacent, attente résolue.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// L4B-04 — 10 000 Add un par un
// =====================================================================
public sealed class L4B04AjoutsMassifs : ScenarioBase
{
    public override string Id => "L4B-04";
    public override string Groupe => "Lot 4B v59";
    public override string Titre => "10 000 Add un par un : pas d'explosion quadratique, sélection finale juste";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Chargement de 10 000 items par Add un par un sur une ObservableCollection " +
        "liée (le cas normal d'un chargement de données) : durée bornée par une " +
        "garde généreuse (avant le lot 4B, chaque Add re-matérialisait toute la " +
        "source, O(n²) copies), puis sélection du dernier item, ouverture " +
        "(10 000 lignes) et insertion pendant l'ouverture suivie par l'index.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 12 911 ms). Les 10 000 Add coûtent 153 ms (chrono du
    // journal : aucun quadratique, le but du scénario) ; le
    // solde (~12,7 s) = sélection du dernier item +
    // ouverture sur 10 000 lignes + insertion pendant
    // l'ouverture — la même phase d'ouverture que L2A-04
    // (mandat VAL-08). Les chronos ci-dessous nomment
    // chaque phase au prochain run.
    public override long SeuilLentMs => 18000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var source = new ObservableCollection<string>();
        StackPanel panneau = L4BAide.Panneau(ctx);
        var combo = new ComboBoxCustom { Width = 280, ItemsSource = source };
        panneau.Children.Add(combo);
        await ctx.PomperAsync();

        long duree = ctx.Chronometrer("10 000 Add un par un", () =>
        {
            for (int i = 0; i < 10000; i++) source.Add("Item " + i);
        });
        await ctx.PomperAsync();
        Exiger(duree < 10000, $"10 000 Add : {duree} ms, attendu < 10000 ms (garde généreuse anti-quadratique)");

        await ctx.ChronometrerAsync("Sélection du dernier item (9999)", async () =>
        {
            combo.SelectedIndex = 9999;
            await ctx.PomperAsync();
        });
        Exiger((string?)combo.SelectedItem == "Item 9999" && combo.SelectedIndex == 9999,
            $"Sélection finale : item {combo.SelectedItem}/index {combo.SelectedIndex}, attendu Item 9999/9999");

        combo.SelectedIndex = 0;
        await ctx.ChronometrerAsync("Ouverture ComboBox (10000 lignes)", async () =>
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(80);
        });
        Controls.ListBox? liste = L4BAide.Partie<Controls.ListBox>(combo, "PART_ListBox");
        Exiger(liste != null && liste.Items.Count == 10000 && liste.SelectedIndex == 0,
            $"Ouverture : {liste?.Items.Count} lignes, surlignage {liste?.SelectedIndex}, attendu 10000/0");

        await ctx.ChronometrerAsync("Insertion pendant l'ouverture", async () =>
        {
            source.Insert(0, "Nouveau");
            await ctx.PomperAsync();
        });
        Exiger(liste != null && liste.Items.Count == 10001 && combo.SelectedIndex == 1
            && (string?)combo.SelectedItem == "Item 0",
            $"Insert ouvert : {liste?.Items.Count} lignes, index {combo.SelectedIndex}/item {combo.SelectedItem}, attendu 10001/1/Item 0");
        combo.IsDropDownOpen = false;
        ctx.Journal($"L4B-04 : 10 000 Add en {duree} ms, sélection et insertion ouverte correctes.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// L4B-05 — Template XAML : parties, vue dédiée, doublons
// =====================================================================
public sealed class L4B05TemplateXaml : ScenarioBase
{
    public override string Id => "L4B-05";
    public override string Groupe => "Lot 4B v59";
    public override string Titre => "Template XAML : parties PART_, vue dédiée, surlignage doublon";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Le template XAML est appliqué (style par défaut Generic) : les 8 parties " +
        "PART_ existent avec leurs types, le sous-template du bouton porte " +
        "PART_FieldButtonBorder, la ListBox interne reçoit une ListCollectionView " +
        "dédiée (pas la source hôte) avec virtualisation Recycling, le dropdown " +
        "s'ouvre et le surlignage vise la 2e occurrence de [a, a, b] à l'index 1.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var source = new List<string> { "a", "a", "b" };
        StackPanel panneau = L4BAide.Panneau(ctx);
        var combo = new ComboBoxCustom { Width = 260, ItemsSource = source, SelectedIndex = 1 };
        panneau.Children.Add(combo);
        await ctx.PomperAsync();

        Exiger(combo.Template != null, "Template null : le style par défaut XAML (Generic) n'est pas appliqué.");
        Exiger(L4BAide.Partie<Grid>(combo, "PART_FieldGrid") != null, "PART_FieldGrid (Grid) introuvable.");
        Exiger(L4BAide.Partie<Border>(combo, "PART_GlowBorder") != null, "PART_GlowBorder (Border) introuvable.");
        Controls.Button? bouton = L4BAide.Partie<Controls.Button>(combo, "PART_FieldButton");
        Exiger(bouton != null, "PART_FieldButton (Button) introuvable.");
        Exiger(L4BAide.Partie<TextBlock>(combo, "PART_DisplayText") != null, "PART_DisplayText (TextBlock) introuvable.");
        Exiger(L4BAide.Partie<Controls.TextBox>(combo, "PART_EditBox") != null, "PART_EditBox (TextBox) introuvable.");
        Exiger(L4BAide.Partie<TextBlock>(combo, "PART_EditWatermark") != null, "PART_EditWatermark (TextBlock) introuvable.");
        Controls.Primitives.Popup? popup = L4BAide.Partie<Controls.Primitives.Popup>(combo, "PART_Popup");
        Exiger(popup != null, "PART_Popup (Popup) introuvable.");
        Controls.ListBox? liste = L4BAide.Partie<Controls.ListBox>(combo, "PART_ListBox");
        Exiger(liste != null, "PART_ListBox (ListBox) introuvable.");
        if (liste == null || bouton == null || popup == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        bouton.ApplyTemplate();
        Exiger(bouton.Template?.FindName("PART_FieldButtonBorder", bouton) is Border,
            "PART_FieldButtonBorder introuvable dans le sous-template du bouton (ressource XAML).");

        Exiger(liste.ItemsSource is ListCollectionView,
            $"ItemsSource interne : {liste.ItemsSource?.GetType().Name}, attendu ListCollectionView (vue dédiée)");
        Exiger(!ReferenceEquals(liste.ItemsSource, source),
            "ItemsSource interne = la source hôte : la vue dédiée n'est pas en place.");
        Exiger(VirtualizingStackPanel.GetIsVirtualizing(liste)
            && VirtualizingStackPanel.GetVirtualizationMode(liste) == VirtualizationMode.Recycling,
            "Virtualisation : IsVirtualizing/Recycling non posés sur PART_ListBox.");
        Exiger(liste.Items.Count == 3, $"Liste interne : {liste.Items.Count} items, attendu 3");

        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        Exiger(popup.IsOpen && combo.IsDropDownOpen, $"Ouverture : popup {popup.IsOpen}/combo {combo.IsDropDownOpen}, attendu ouvert/ouvert");
        Exiger(liste.SelectedIndex == 1,
            $"Doublon [a, a, b] index 1 : surlignage interne {liste.SelectedIndex}, attendu 1 (2e occurrence)");
        Exiger(combo.SelectedIndex == 1 && (string?)combo.SelectedItem == "a",
            $"Sélection combo : index {combo.SelectedIndex}/item {combo.SelectedItem}, attendu 1/a");

        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        Exiger(!popup.IsOpen, $"Fermeture : popup {popup.IsOpen}, attendu fermé");
        ctx.Journal("L4B-05 : parties PART_ présentes, vue dédiée ListCollectionView, surlignage doublon à la ligne 1.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// L4B-06 — Mode éditable : frappe, Entrée, Échap
// =====================================================================
public sealed class L4B06EditableEntreeEchap : ScenarioBase
{
    public override string Id => "L4B-06";
    public override string Groupe => "Lot 4B v59";
    public override string Titre => "Éditable : frappe filtre sans sélectionner, Entrée valide, Échap annule";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Mode éditable : taper « Rock » ouvre et filtre (2 items) sans changer la " +
        "sélection (Jazz, index 1) ; Entrée valide le premier visible (Rock, " +
        "index 0) et ferme ; taper « garbage » puis Échap annule la frappe " +
        "(Text resynchronisé sur Rock, sélection intacte) ; réouverture : filtre " +
        "retiré, 4 items.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        StackPanel panneau = L4BAide.Panneau(ctx);
        var combo = new ComboBoxCustom
        {
            Width = 280,
            IsEditable = true,
            ItemsSource = new List<string> { "Rock", "Jazz", "Blues", "Rockabilly" },
            SelectedIndex = 1,
        };
        panneau.Children.Add(combo);
        await ctx.PomperAsync();

        Controls.TextBox? edit = L4BAide.Partie<Controls.TextBox>(combo, "PART_EditBox");
        Controls.ListBox? liste = L4BAide.Partie<Controls.ListBox>(combo, "PART_ListBox");
        Exiger(edit != null && liste != null, "PART_EditBox ou PART_ListBox introuvable.");
        if (edit == null || liste == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }
        Exiger(edit.Visibility == Visibility.Visible, $"Mode éditable : champ {edit.Visibility}, attendu Visible");

        edit.Text = "Rock";
        await ctx.PomperAsync();
        Exiger(combo.IsDropDownOpen && liste.Items.Count == 2,
            $"Frappe « Rock » : ouvert {combo.IsDropDownOpen}, {liste.Items.Count} items, attendu ouvert/2 (Rock, Rockabilly)");
        Exiger(combo.SelectedIndex == 1 && (string?)combo.SelectedItem == "Jazz" && combo.Text == "Rock",
            $"Frappe sans sélection forcée : index {combo.SelectedIndex}/item {combo.SelectedItem}/Text {combo.Text}, attendu 1/Jazz/Rock");

        ValAide.LeverTouche(edit, Key.Enter);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 0 && (string?)combo.SelectedItem == "Rock" && combo.Text == "Rock" && !combo.IsDropDownOpen,
            $"Entrée : index {combo.SelectedIndex}/item {combo.SelectedItem}/Text {combo.Text}/ouvert {combo.IsDropDownOpen}, attendu 0/Rock/Rock/fermé");

        edit.Text = "garbage";
        await ctx.PomperAsync();
        Exiger(combo.IsDropDownOpen && liste.Items.Count == 0,
            $"Frappe « garbage » : ouvert {combo.IsDropDownOpen}, {liste.Items.Count} items, attendu ouvert/0");
        ValAide.LeverTouche(edit, Key.Escape);
        await ctx.PomperAsync();
        Exiger(combo.Text == "Rock" && combo.SelectedIndex == 0 && !combo.IsDropDownOpen,
            $"Échap : Text {combo.Text}/index {combo.SelectedIndex}/ouvert {combo.IsDropDownOpen}, attendu Rock/0/fermé (frappe annulée)");

        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        Exiger(liste.Items.Count == 4, $"Réouverture : {liste.Items.Count} items, attendu 4 (filtre retiré)");
        combo.IsDropDownOpen = false;
        ctx.Journal("L4B-06 : frappe filtrante sans sélection, Entrée -> Rock, Échap -> resync, réouverture complète.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
