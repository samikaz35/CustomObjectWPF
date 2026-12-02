using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 lot 4C — AutoCompleteBoxCustom + SearchBoxCustom :
// conversions XAML (templates PART_, sous-templates boutons en
// ressources, liste de suggestions en code Source = this) et
// durcissement des suggestions (SuggestionFilterHelper partagé :
// caches de matérialisation/textes, filtrage incrémental, plafond
// effectif 1000 quand MaxSuggestions = 0).
// L4C-01 : parties du template XAML + ouverture au focus et à la
//          frappe (les deux contrôles).
// L4C-02 : Entrée choisit la première suggestion (sans réouverture),
//          Échap ferme ; SearchBox : Entrée liste fermée = Search,
//          liste ouverte = choix sans Search.
// L4C-03 : MaxSuggestions respecté ; plafond effectif 1000 sur une
//          source de 5000 items (filtre vide) ; virtualisation posée.
// L4C-04 : source ObservableCollection mutée -> suggestions à jour
//          sans repose ; changement de DisplayMemberPath -> refiltrage
//          sur les nouveaux textes.
// La logique pure du helper (équivalence incrémental == balayage
// complet, caches, énumérateur qui lève) est prouvée en console
// (TestsAutoComplete.Test_Suggestions_*, TestsSearchBox.Test_SearchBox_Helper*).
// =====================================================================

/// <summary>Aides des scénarios Lot 4C (parties PART_, touches simulées).</summary>
internal static class L4CAide
{
    /// <summary>Partie de template par nom PART_ (FindName sur le template appliqué).</summary>
    public static T? Partie<T>(Control controle, string nom) where T : DependencyObject
        => controle.Template?.FindName(nom, controle) as T;

    /// <summary>Envoie un PreviewKeyDown routé (le chemin clavier des deux contrôles).</summary>
    public static void TouchePreview(UIElement element, Key touche)
    {
        PresentationSource? source = PresentationSource.FromVisual(element);
        if (source == null) return;
        element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        });
    }

    /// <summary>Envoie un KeyDown routé (SearchBox : Entrée liste fermée lève Search).</summary>
    public static void Touche(UIElement element, Key touche)
    {
        PresentationSource? source = PresentationSource.FromVisual(element);
        if (source == null) return;
        element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.KeyDownEvent
        });
    }

    /// <summary>Textes des suggestions affichées (Items de la ListBox interne).</summary>
    public static List<string> Suggestions(Controls.ListBox liste)
        => liste.Items.Cast<object?>().Select(i => i?.ToString() ?? "").ToList();
}

// =====================================================================
// L4C-01 — Parties du template XAML + ouverture au focus / à la frappe
// =====================================================================
public sealed class L4C01PartiesEtOuverture : ScenarioBase
{
    public override string Id => "L4C-01";
    public override string Groupe => "Lot 4C v59";
    public override string Titre => "Parties PART_ présentes ; focus ouvre la liste, frappe filtre, aucun match ferme";
    public override string Controle => "AutoCompleteBoxCustom + SearchBoxCustom";
    public override string Description =>
        "Templates XAML du Lot 4C : toutes les parties PART_ des deux contrôles sont trouvées " +
        "(dont PART_ContentHost, obligatoire pour TextBoxBase). Le focus ouvre la liste (champ " +
        "vide = toutes les suggestions), la frappe filtre, un filtre sans match ferme la Popup.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fruits = new List<object?> { "pomme", "poire", "banane", "pêche" };

        // --- AutoCompleteBox ---
        var auto = new AutoCompleteBoxCustom { Width = 320, ItemsSource = fruits };
        ctx.Zone.Children.Add(auto);
        await ctx.PomperAsync();

        ctx.Verifier(L4CAide.Partie<Grid>(auto, "PART_FieldGrid") != null, "AutoComplete : PART_FieldGrid introuvable");
        ctx.Verifier(L4CAide.Partie<Border>(auto, "PART_GlowBorder") != null, "AutoComplete : PART_GlowBorder introuvable");
        ctx.Verifier(L4CAide.Partie<TextBlock>(auto, "PART_Watermark") != null, "AutoComplete : PART_Watermark introuvable");
        ctx.Verifier(L4CAide.Partie<ScrollViewer>(auto, "PART_ContentHost") != null, "AutoComplete : PART_ContentHost introuvable (le champ serait vide)");
        ctx.Verifier(L4CAide.Partie<Popup>(auto, "PART_Popup") != null, "AutoComplete : PART_Popup introuvable");
        Controls.ListBox? listeAuto = L4CAide.Partie<Controls.ListBox>(auto, "PART_SuggestionListBox");
        ctx.Verifier(listeAuto != null, "AutoComplete : PART_SuggestionListBox introuvable");

        auto.Focus();
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Verifier(auto.IsDropDownOpen, "AutoComplete : le focus n'a pas ouvert la liste");
        ctx.VerifierEgal(4, listeAuto!.Items.Count, "AutoComplete : champ vide = toutes les suggestions");

        auto.Text = "po";
        await ctx.PomperAsync();
        ctx.VerifierEgal("pomme,poire", string.Join(",", L4CAide.Suggestions(listeAuto)),
            "AutoComplete : frappe « po » filtre (Contains)");
        ctx.Verifier(auto.IsDropDownOpen, "AutoComplete : liste fermée malgré des matchs");

        auto.Text = "zzz";
        await ctx.PomperAsync();
        ctx.Verifier(!auto.IsDropDownOpen, "AutoComplete : aucun match mais liste ouverte");
        ctx.VerifierEgal(0, listeAuto.Items.Count, "AutoComplete : aucun match mais items présents");

        // --- SearchBox ---
        var recherche = new SearchBoxCustom { Width = 320, ItemsSource = fruits };
        ctx.Zone.Children.Add(recherche);
        await ctx.PomperAsync();

        ctx.Verifier(L4CAide.Partie<Grid>(recherche, "PART_FieldGrid") != null, "SearchBox : PART_FieldGrid introuvable");
        ctx.Verifier(L4CAide.Partie<Border>(recherche, "PART_GlowBorder") != null, "SearchBox : PART_GlowBorder introuvable");
        ctx.Verifier(L4CAide.Partie<Controls.Button>(recherche, "PART_SearchButton") != null, "SearchBox : PART_SearchButton introuvable");
        ctx.Verifier(L4CAide.Partie<Controls.Image>(recherche, "PART_SearchImage") != null, "SearchBox : PART_SearchImage introuvable");
        ctx.Verifier(L4CAide.Partie<TextBlock>(recherche, "PART_Watermark") != null, "SearchBox : PART_Watermark introuvable");
        ctx.Verifier(L4CAide.Partie<ScrollViewer>(recherche, "PART_ContentHost") != null, "SearchBox : PART_ContentHost introuvable");
        ctx.Verifier(L4CAide.Partie<Controls.Button>(recherche, "PART_ClearButton") != null, "SearchBox : PART_ClearButton introuvable");
        ctx.Verifier(L4CAide.Partie<Controls.Image>(recherche, "PART_ClearImage") != null, "SearchBox : PART_ClearImage introuvable");
        ctx.Verifier(L4CAide.Partie<Popup>(recherche, "PART_SuggestionPopup") != null, "SearchBox : PART_SuggestionPopup introuvable");
        Controls.ListBox? listeRecherche = L4CAide.Partie<Controls.ListBox>(recherche, "PART_SuggestionListBox");
        ctx.Verifier(listeRecherche != null, "SearchBox : PART_SuggestionListBox introuvable");

        recherche.Focus();
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Verifier(recherche.IsDropDownOpen, "SearchBox : le focus n'a pas ouvert la liste");
        recherche.Text = "pê";
        await ctx.PomperAsync();
        ctx.VerifierEgal("pêche", string.Join(",", L4CAide.Suggestions(listeRecherche!)),
            "SearchBox : frappe « pê » filtre");
        recherche.Text = "zzz";
        await ctx.PomperAsync();
        ctx.Verifier(!recherche.IsDropDownOpen, "SearchBox : aucun match mais liste ouverte");
    }
}

// =====================================================================
// L4C-02 — Entrée choisit, Échap ferme, pas de réouverture
// =====================================================================
public sealed class L4C02EntreeEchap : ScenarioBase
{
    public override string Id => "L4C-02";
    public override string Groupe => "Lot 4C v59";
    public override string Titre => "Entrée choisit la première suggestion sans réouverture ; Échap ferme ; Search distinct du choix";
    public override string Controle => "AutoCompleteBoxCustom + SearchBoxCustom";
    public override string Description =>
        "Entrée sur liste ouverte choisit la suggestion surlignée (la première), pose Text, lève " +
        "SuggestionSelected/SuggestionChosen et ferme — et la liste reste fermée après pompage " +
        "(garde anti-réouverture du Focus du choix). Bas rouvre, Échap ferme sans changer Text. " +
        "SearchBox : Entrée liste fermée lève Search ; le choix, lui, ne lève pas Search.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fruits = new List<object?> { "pomme", "poire", "banane" };

        // --- AutoCompleteBox ---
        var auto = new AutoCompleteBoxCustom { Width = 320, ItemsSource = fruits };
        ctx.Zone.Children.Add(auto);
        await ctx.PomperAsync();
        object? choisie = null;
        int selections = 0;
        auto.SuggestionSelected += (s, e) => { selections++; choisie = e.Suggestion; };

        auto.Focus();
        auto.Text = "po";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Verifier(auto.IsDropDownOpen, "AutoComplete : liste fermée avant Entrée");

        L4CAide.TouchePreview(auto, Key.Enter);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.VerifierEgal("pomme", auto.Text, "AutoComplete : Entrée a choisi la première suggestion");
        ctx.VerifierEgal(1, selections, "AutoComplete : SuggestionSelected levé une fois");
        ctx.VerifierEgal("pomme", choisie?.ToString() ?? "", "AutoComplete : e.Suggestion = l'objet choisi");
        ctx.Verifier(!auto.IsDropDownOpen,
            "AutoComplete : liste rouverte après le choix (garde anti-réouverture cassée)");

        // Bas rouvre (filtre « pomme » : pomme matche), Échap ferme sans changer Text.
        L4CAide.TouchePreview(auto, Key.Down);
        await ctx.PomperAsync();
        ctx.Verifier(auto.IsDropDownOpen, "AutoComplete : Bas n'a pas rouvert la liste");
        L4CAide.TouchePreview(auto, Key.Escape);
        await ctx.PomperAsync();
        ctx.Verifier(!auto.IsDropDownOpen, "AutoComplete : Échap n'a pas fermé la liste");
        ctx.VerifierEgal("pomme", auto.Text, "AutoComplete : Échap a changé le texte");
        ctx.VerifierEgal(1, selections, "AutoComplete : Échap a levé SuggestionSelected");

        // --- SearchBox ---
        var recherche = new SearchBoxCustom { Width = 320, ItemsSource = fruits };
        ctx.Zone.Children.Add(recherche);
        await ctx.PomperAsync();
        int recherches = 0, choix = 0;
        recherche.Search += (s, e) => recherches++;
        recherche.SuggestionChosen += (s, e) => choix++;

        recherche.Focus();
        recherche.Text = "ba";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Verifier(recherche.IsDropDownOpen, "SearchBox : liste fermée avant Entrée");

        L4CAide.TouchePreview(recherche, Key.Enter);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.VerifierEgal("banane", recherche.Text, "SearchBox : Entrée a choisi la suggestion");
        ctx.VerifierEgal(1, choix, "SearchBox : SuggestionChosen levé une fois");
        ctx.VerifierEgal(0, recherches, "SearchBox : le choix a levé Search (il ne doit pas)");
        ctx.Verifier(!recherche.IsDropDownOpen, "SearchBox : liste rouverte après le choix");

        // Liste fermée : Entrée (KeyDown) lève Search.
        L4CAide.Touche(recherche, Key.Enter);
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, recherches, "SearchBox : Entrée liste fermée n'a pas levé Search");

        // Échap sur liste rouverte.
        L4CAide.TouchePreview(recherche, Key.Down);
        await ctx.PomperAsync();
        ctx.Verifier(recherche.IsDropDownOpen, "SearchBox : Bas n'a pas rouvert la liste");
        L4CAide.TouchePreview(recherche, Key.Escape);
        await ctx.PomperAsync();
        ctx.Verifier(!recherche.IsDropDownOpen, "SearchBox : Échap n'a pas fermé la liste");
        ctx.VerifierEgal("banane", recherche.Text, "SearchBox : Échap a changé le texte");
    }
}

// =====================================================================
// L4C-03 — MaxSuggestions + plafond effectif 1000 + virtualisation
// =====================================================================
public sealed class L4C03Plafonds : ScenarioBase
{
    public override string Id => "L4C-03";
    public override string Groupe => "Lot 4C v59";
    public override string Titre => "Source de 5000 items : plafond effectif 1000 (MaxSuggestions=0), MaxSuggestions=3 respecté, virtualisation posée";
    public override string Controle => "AutoCompleteBoxCustom + SearchBoxCustom";
    public override string Description =>
        "Changement de comportement du Lot 4C, prouvé ici : MaxSuggestions = 0 ne veut plus dire " +
        "illimité — la liste affichée plafonne à 1000 (source de 5000, filtre vide). Un " +
        "MaxSuggestions positif reste respecté tel quel. La ListBox de suggestions porte la " +
        "virtualisation explicite (IsVirtualizing + Recycling, posée en XAML).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        List<object?> source = Enumerable.Range(0, 5000).Select(i => (object?)$"Item{i}").ToList();

        var auto = new AutoCompleteBoxCustom { Width = 320, ItemsSource = source };
        ctx.Zone.Children.Add(auto);
        await ctx.PomperAsync();
        Controls.ListBox? liste = L4CAide.Partie<Controls.ListBox>(auto, "PART_SuggestionListBox");
        ctx.Verifier(liste != null, "AutoComplete : PART_SuggestionListBox introuvable");
        ctx.Verifier(VirtualizingStackPanel.GetIsVirtualizing(liste!),
            "AutoComplete : IsVirtualizing non posé sur la liste de suggestions");
        ctx.VerifierEgal(VirtualizationMode.Recycling, VirtualizingStackPanel.GetVirtualizationMode(liste!),
            "AutoComplete : mode de virtualisation de la liste de suggestions");

        auto.Focus();
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"AutoComplete : {liste!.Items.Count} suggestions pour 5000 items, filtre vide, MaxSuggestions=0");
        ctx.VerifierEgal(1000, liste.Items.Count,
            "AutoComplete : plafond effectif 1000 (MaxSuggestions=0)");

        auto.MaxSuggestions = 3;
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, liste.Items.Count, "AutoComplete : MaxSuggestions=3");

        auto.MaxSuggestions = 6000;
        await ctx.PomperAsync();
        ctx.VerifierEgal(5000, liste.Items.Count,
            "AutoComplete : MaxSuggestions=6000 -> les 5000 (le plafond ne mord que sur le défaut)");

        auto.Text = "Item4999";
        await ctx.PomperAsync();
        ctx.Verifier(liste.Items.Count >= 1, "AutoComplete : filtre « Item4999 » sans match");

        var recherche = new SearchBoxCustom { Width = 320, ItemsSource = source };
        ctx.Zone.Children.Add(recherche);
        await ctx.PomperAsync();
        Controls.ListBox? listeR = L4CAide.Partie<Controls.ListBox>(recherche, "PART_SuggestionListBox");
        ctx.Verifier(listeR != null, "SearchBox : PART_SuggestionListBox introuvable");
        ctx.Verifier(VirtualizingStackPanel.GetIsVirtualizing(listeR!),
            "SearchBox : IsVirtualizing non posé sur la liste de suggestions");
        ctx.VerifierEgal(VirtualizationMode.Recycling, VirtualizingStackPanel.GetVirtualizationMode(listeR!),
            "SearchBox : mode de virtualisation de la liste de suggestions");

        recherche.Focus();
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"SearchBox : {listeR!.Items.Count} suggestions pour 5000 items, filtre vide, MaxSuggestions=0");
        ctx.VerifierEgal(1000, listeR.Items.Count,
            "SearchBox : plafond effectif 1000 (MaxSuggestions=0)");
        recherche.MaxSuggestions = 2;
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, listeR.Items.Count, "SearchBox : MaxSuggestions=2");
    }
}

// =====================================================================
// L4C-04 — Source observable mutée + changement de DisplayMemberPath
// =====================================================================
public sealed class L4C04SourceObservable : ScenarioBase
{
    public override string Id => "L4C-04";
    public override string Groupe => "Lot 4C v59";
    public override string Titre => "ObservableCollection mutée : suggestions à jour sans repose ; DisplayMemberPath refiltre sur les nouveaux textes";
    public override string Controle => "AutoCompleteBoxCustom + SearchBoxCustom";
    public override string Description =>
        "Le helper partagé observe INotifyCollectionChanged : ajouter/retirer un élément d'une " +
        "ObservableCollection met les suggestions à jour sans reposer ItemsSource. Changer " +
        "DisplayMemberPath invalide les textes cachés : le filtrage suit le nouveau chemin.";

    private sealed class Film
    {
        public string Titre { get; set; } = "";
        public string Genre { get; set; } = "";
        public override string ToString() => Titre;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var films = new ObservableCollection<object?>
        {
            new Film { Titre = "Dune", Genre = "Science-fiction" },
            new Film { Titre = "Rocky", Genre = "Drame" },
        };

        var auto = new AutoCompleteBoxCustom
        {
            Width = 320,
            ItemsSource = films,
            DisplayMemberPath = "Genre"
        };
        ctx.Zone.Children.Add(auto);
        await ctx.PomperAsync();
        Controls.ListBox? liste = L4CAide.Partie<Controls.ListBox>(auto, "PART_SuggestionListBox");
        ctx.Verifier(liste != null, "AutoComplete : PART_SuggestionListBox introuvable");

        auto.Focus();
        auto.Text = "dra";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.VerifierEgal(1, liste!.Items.Count, "AutoComplete : « dra » trouve Drame (via Genre)");

        films.Add(new Film { Titre = "Rambo", Genre = "Drame" });
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, liste.Items.Count,
            "AutoComplete : ajout observable non reflété (CollectionChanged non observé ?)");

        films.RemoveAt(1);
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, liste.Items.Count,
            "AutoComplete : retrait observable non reflété");

        // Nouveau chemin : les textes cachés (Genre) sont invalidés,
        // le filtrage suit Titre.
        auto.DisplayMemberPath = "Titre";
        auto.Text = "ram";
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, liste.Items.Count,
            "AutoComplete : après DisplayMemberPath=Titre, « ram » trouve Rambo");
        auto.Text = "dra";
        await ctx.PomperAsync();
        ctx.VerifierEgal(0, liste.Items.Count,
            "AutoComplete : après DisplayMemberPath=Titre, « dra » ne trouve plus Drame (textes invalidés)");

        // SearchBox : même observation de collection.
        var recherche = new SearchBoxCustom { Width = 320, ItemsSource = films, DisplayMemberPath = "Titre" };
        ctx.Zone.Children.Add(recherche);
        await ctx.PomperAsync();
        Controls.ListBox? listeR = L4CAide.Partie<Controls.ListBox>(recherche, "PART_SuggestionListBox");
        ctx.Verifier(listeR != null, "SearchBox : PART_SuggestionListBox introuvable");
        recherche.Focus();
        recherche.Text = "du";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.VerifierEgal(1, listeR!.Items.Count, "SearchBox : « du » trouve Dune");
        films.Add(new Film { Titre = "Dunkerque", Genre = "Guerre" });
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, listeR.Items.Count,
            "SearchBox : ajout observable non reflété");
    }
}
