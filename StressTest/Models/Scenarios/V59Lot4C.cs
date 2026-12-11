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
        // --- Piège segmenté L4C-03 (push 135, journal-seul) ---
        // Au journal 133, L4C-03 est passé Lent (2 257 ms, plafond 2 000)
        // après 9 journaux OK, et le segment de 1 803 ms entre les deux
        // lignes journalisées mélange cinq poses : impossible d'attribuer
        // le coût. Chaque pose ci-dessous est donc chronométrée en
        // poseSync (pose synchrone seule) + pompe (pompe seule), avec
        // compteurs de layouts et de conteneurs réalisés. Ajouts purs :
        // aucune pose ni assertion existante n'est déplacée ni réécrite,
        // aucune mesure de segment n'est créée (chronos locaux et lignes
        // de journal seulement), et le temps de l'instrument est exclu
        // de la durée jugée en fin de scénario.
        long instrumentMs = 0;
        var chronoPose = new System.Diagnostics.Stopwatch();
        var chronoPompe = new System.Diagnostics.Stopwatch();
        var chronoAttente = new System.Diagnostics.Stopwatch();
        // Compteurs LayoutUpdated en O(1), attachés une fois par contrôle
        // et remis à zéro avant chaque pose : le delta lu après la pompe
        // nomme les passes de layout déclenchées par la pose sur la liste
        // de suggestions, là où vit le coût suspecté (après le filtrage :
        // Clear + Add en masse dans la liste virtualisée Recycling, puis
        // layout à la pompe Background).
        long layoutsAuto = 0, layoutsListe = 0, layoutsRecherche = 0, layoutsListeR = 0;
        EventHandler surLayoutAuto = (_, _) => layoutsAuto++;
        EventHandler surLayoutListe = (_, _) => layoutsListe++;
        EventHandler surLayoutRecherche = (_, _) => layoutsRecherche++;
        EventHandler surLayoutListeR = (_, _) => layoutsListeR++;

        // Comptage échantillonné des conteneurs réalisés : ContainerFromIndex
        // ne génère aucun conteneur, il lit seulement ceux déjà réalisés par
        // le layout. Pas = max(1, count/50) : au plus ~50 lectures, coût
        // borné et identique des deux côtés (notre liste et témoin). Tout
        // échec d'instrument rend -1 sans jamais faire échouer le scénario.
        (int R, int S) CompterConteneursPiege(Controls.ListBox? listePose)
        {
            try
            {
                if (listePose == null) return (-1, -1);
                int total = listePose.Items.Count;
                if (total <= 0) return (0, 0);
                int pas = Math.Max(1, total / 50);
                int realises = 0, echantillonnes = 0;
                for (int i = 0; i < total; i += pas)
                {
                    echantillonnes++;
                    if (listePose.ItemContainerGenerator.ContainerFromIndex(i) != null) realises++;
                }
                return (realises, echantillonnes);
            }
            catch
            {
                return (-1, -1);
            }
        }

        // Une ligne de journal par pose, dans le format du piège. Le comptage
        // et l'écriture sont de l'instrument : leur durée est accumulée dans
        // instrumentMs et exclue de la durée jugée en fin de scénario (sauf
        // pour le témoin, dont tout le temps est exclu en bloc).
        (int R, int S) JournalPosePiege(string prefixe, string nom, long poseSync, long pompe, long layouts, Controls.ListBox? listePose, long attente = -1, bool compterInstrument = true)
        {
            System.Diagnostics.Stopwatch chronoInstrument = System.Diagnostics.Stopwatch.StartNew();
            (int R, int S) conteneurs = CompterConteneursPiege(listePose);
            int items = -1;
            try { items = listePose?.Items.Count ?? -1; } catch { items = -1; }
            string suffixeAttente = attente >= 0 ? $", attente={attente} ms" : "";
            ctx.Journal($"{prefixe} pose « {nom} » : poseSync={poseSync} ms, pompe={pompe} ms, layouts={layouts}, conteneurs={conteneurs.R}/{conteneurs.S}, items={items}{suffixeAttente}");
            chronoInstrument.Stop();
            if (compterInstrument) instrumentMs += chronoInstrument.ElapsedMilliseconds;
            return conteneurs;
        }

        // Seuils pré-enregistrés avant toute mesure : le journal décidera
        // sur ces critères nommés d'avance, pas sur une lecture ajustée
        // après coup aux chiffres obtenus.
        System.Diagnostics.Stopwatch chronoSeuils = System.Diagnostics.Stopwatch.StartNew();
        ctx.Journal("L4C03-PIEGE seuils pré-enregistrés : coût à nous si (segment notre − segment témoin équivalent) >= 50 % de l'excès de la durée jugée sur le plafond 2000, OU layouts/conteneurs de la pose 6000 anormaux nommés (layouts > 3× témoin ou conteneurs réalisés > 3× témoin) ; parité native si le témoin est dans ±20 % de notre coût par pose (ratio 0,80-1,25) ; l'excès n'est connu qu'au bilan du runner, les ratios ci-dessus décident.");
        chronoSeuils.Stop();
        instrumentMs += chronoSeuils.ElapsedMilliseconds;
        // Totaux par pose (poseSync + pompe) pour le segment et les discriminants.
        long total3 = 0, total6000 = 0, totalFiltre = 0, totalCreationR = 0, totalFocusR = 0, attenteFocusR = 0;
        long layouts6000 = 0;
        (int R, int S) conteneurs6000 = (-1, -1);
        double largeurListe5000 = 0, hauteurListe5000 = 0;

        // Pose création : construction + ajout à la Zone en poseSync, pompe
        // à part, pour séparer le coût de construction du coût de layout.
        chronoPose.Restart();
        var auto = new AutoCompleteBoxCustom { Width = 320, ItemsSource = source };
        auto.LayoutUpdated += surLayoutAuto;
        ctx.Zone.Children.Add(auto);
        chronoPose.Stop();
        long poseCreationSync = chronoPose.ElapsedMilliseconds;
        chronoPompe.Restart();
        await ctx.PomperAsync();
        chronoPompe.Stop();
        long pompeCreation = chronoPompe.ElapsedMilliseconds;
        long layoutsCreation = layoutsAuto;
        Controls.ListBox? liste = L4CAide.Partie<Controls.ListBox>(auto, "PART_SuggestionListBox");
        if (liste != null) liste.LayoutUpdated += surLayoutListe;
        ctx.Verifier(liste != null, "AutoComplete : PART_SuggestionListBox introuvable");
        ctx.Verifier(VirtualizingStackPanel.GetIsVirtualizing(liste!),
            "AutoComplete : IsVirtualizing non posé sur la liste de suggestions");
        ctx.VerifierEgal(VirtualizationMode.Recycling, VirtualizingStackPanel.GetVirtualizationMode(liste!),
            "AutoComplete : mode de virtualisation de la liste de suggestions");
        // Journal de la création seulement ici : la liste de suggestions
        // n'existe qu'après l'application du template (pompe ci-dessus),
        // ses conteneurs et ses items ne sont lisibles qu'à partir d'ici.
        JournalPosePiege("L4C03-PIEGE", "création AutoComplete", poseCreationSync, pompeCreation, layoutsCreation, liste);

        // Pose Focus : l'ouverture du popup et le premier filtrage (1000
        // suggestions) se jouent entre la pose, la pompe et l'attente fixe ;
        // l'attente est chronométrée à part pour ne pas la confondre avec
        // le coût du contrôle.
        layoutsListe = 0;
        layoutsAuto = 0;
        chronoPose.Restart();
        auto.Focus();
        chronoPose.Stop();
        long poseFocusSync = chronoPose.ElapsedMilliseconds;
        chronoPompe.Restart();
        await ctx.PomperAsync();
        chronoPompe.Stop();
        long pompeFocus = chronoPompe.ElapsedMilliseconds;
        long layoutsFocus = layoutsListe;
        chronoAttente.Restart();
        await ctx.AttendreAsync(80);
        chronoAttente.Stop();
        JournalPosePiege("L4C03-PIEGE", "Focus AutoComplete", poseFocusSync, pompeFocus, layoutsFocus, liste, chronoAttente.ElapsedMilliseconds);
        ctx.Journal($"AutoComplete : {liste!.Items.Count} suggestions pour 5000 items, filtre vide, MaxSuggestions=0");
        ctx.VerifierEgal(1000, liste.Items.Count,
            "AutoComplete : plafond effectif 1000 (MaxSuggestions=0)");

        // Pose MaxSuggestions=3 : refiltrage vers 3 suggestions ; le coût
        // suspecté est après le filtrage (Clear + Add, puis layout), d'où
        // poseSync et pompe séparés et compteurs layouts/conteneurs.
        layoutsListe = 0;
        layoutsAuto = 0;
        chronoPose.Restart();
        auto.MaxSuggestions = 3;
        chronoPose.Stop();
        long pose3Sync = chronoPose.ElapsedMilliseconds;
        chronoPompe.Restart();
        await ctx.PomperAsync();
        chronoPompe.Stop();
        total3 = pose3Sync + chronoPompe.ElapsedMilliseconds;
        JournalPosePiege("L4C03-PIEGE", "MaxSuggestions=3", pose3Sync, chronoPompe.ElapsedMilliseconds, layoutsListe, liste);
        ctx.VerifierEgal(3, liste.Items.Count, "AutoComplete : MaxSuggestions=3");

        // Pose MaxSuggestions=6000 : la pose au cœur du soupçon — 5 000
        // suggestions réinjectées par Clear + Add dans la liste virtualisée.
        layoutsListe = 0;
        layoutsAuto = 0;
        chronoPose.Restart();
        auto.MaxSuggestions = 6000;
        chronoPose.Stop();
        long pose6000Sync = chronoPose.ElapsedMilliseconds;
        chronoPompe.Restart();
        await ctx.PomperAsync();
        chronoPompe.Stop();
        total6000 = pose6000Sync + chronoPompe.ElapsedMilliseconds;
        layouts6000 = layoutsListe;
        conteneurs6000 = JournalPosePiege("L4C03-PIEGE", "MaxSuggestions=6000", pose6000Sync, chronoPompe.ElapsedMilliseconds, layouts6000, liste);
        // Géométrie réelle de la liste à 5 000 items, popup ouvert : c'est
        // elle que le témoin natif devra égaler pour mesurer le même travail.
        // liste! : l'assertion ci-dessus lève si la liste est absente,
        // la liste est donc garantie présente à ce point du scénario.
        largeurListe5000 = liste!.ActualWidth;
        hauteurListe5000 = liste!.ActualHeight;
        ctx.VerifierEgal(5000, liste.Items.Count,
            "AutoComplete : MaxSuggestions=6000 -> les 5000 (le plafond ne mord que sur le défaut)");

        // Pose filtre : refiltrage de 5 000 vers 1 suggestion ; même code
        // de refiltrage partagé que SearchBox, coût après filtrage suspecté.
        layoutsListe = 0;
        layoutsAuto = 0;
        chronoPose.Restart();
        auto.Text = "Item4999";
        chronoPose.Stop();
        long poseFiltreSync = chronoPose.ElapsedMilliseconds;
        chronoPompe.Restart();
        await ctx.PomperAsync();
        chronoPompe.Stop();
        totalFiltre = poseFiltreSync + chronoPompe.ElapsedMilliseconds;
        JournalPosePiege("L4C03-PIEGE", "Text Item4999 (filtre)", poseFiltreSync, chronoPompe.ElapsedMilliseconds, layoutsListe, liste);
        ctx.Verifier(liste.Items.Count >= 1, "AutoComplete : filtre « Item4999 » sans match");

        // Pose création SearchBox : même séparation construction/pompe que
        // pour AutoComplete ; elle fait partie du segment de 1 803 ms.
        chronoPose.Restart();
        var recherche = new SearchBoxCustom { Width = 320, ItemsSource = source };
        recherche.LayoutUpdated += surLayoutRecherche;
        ctx.Zone.Children.Add(recherche);
        chronoPose.Stop();
        long poseCreationRSync = chronoPose.ElapsedMilliseconds;
        chronoPompe.Restart();
        await ctx.PomperAsync();
        chronoPompe.Stop();
        long pompeCreationR = chronoPompe.ElapsedMilliseconds;
        long layoutsCreationR = layoutsRecherche;
        Controls.ListBox? listeR = L4CAide.Partie<Controls.ListBox>(recherche, "PART_SuggestionListBox");
        if (listeR != null) listeR.LayoutUpdated += surLayoutListeR;
        ctx.Verifier(listeR != null, "SearchBox : PART_SuggestionListBox introuvable");
        ctx.Verifier(VirtualizingStackPanel.GetIsVirtualizing(listeR!),
            "SearchBox : IsVirtualizing non posé sur la liste de suggestions");
        ctx.VerifierEgal(VirtualizationMode.Recycling, VirtualizingStackPanel.GetVirtualizationMode(listeR!),
            "SearchBox : mode de virtualisation de la liste de suggestions");
        totalCreationR = poseCreationRSync + pompeCreationR;
        JournalPosePiege("L4C03-PIEGE", "création SearchBox", poseCreationRSync, pompeCreationR, layoutsCreationR, listeR);

        // Pose Focus SearchBox : dernier morceau du segment de 1 803 ms ;
        // attente fixe chronométrée à part, comme pour AutoComplete.
        layoutsListeR = 0;
        layoutsRecherche = 0;
        chronoPose.Restart();
        recherche.Focus();
        chronoPose.Stop();
        long poseFocusRSync = chronoPose.ElapsedMilliseconds;
        chronoPompe.Restart();
        await ctx.PomperAsync();
        chronoPompe.Stop();
        long pompeFocusR = chronoPompe.ElapsedMilliseconds;
        long layoutsFocusR = layoutsListeR;
        chronoAttente.Restart();
        await ctx.AttendreAsync(80);
        chronoAttente.Stop();
        attenteFocusR = chronoAttente.ElapsedMilliseconds;
        totalFocusR = poseFocusRSync + pompeFocusR;
        JournalPosePiege("L4C03-PIEGE", "Focus SearchBox", poseFocusRSync, pompeFocusR, layoutsFocusR, listeR, attenteFocusR);
        ctx.Journal($"SearchBox : {listeR!.Items.Count} suggestions pour 5000 items, filtre vide, MaxSuggestions=0");
        ctx.VerifierEgal(1000, listeR.Items.Count,
            "SearchBox : plafond effectif 1000 (MaxSuggestions=0)");
        // Pose MaxSuggestions=2 : refiltrage SearchBox, hors segment de
        // 1 803 ms mais chronométrée pour comparer les deux contrôles.
        layoutsListeR = 0;
        layoutsRecherche = 0;
        chronoPose.Restart();
        recherche.MaxSuggestions = 2;
        chronoPose.Stop();
        long pose2Sync = chronoPose.ElapsedMilliseconds;
        chronoPompe.Restart();
        await ctx.PomperAsync();
        chronoPompe.Stop();
        JournalPosePiege("L4C03-PIEGE", "MaxSuggestions=2", pose2Sync, chronoPompe.ElapsedMilliseconds, layoutsListeR, listeR);
        ctx.VerifierEgal(2, listeR.Items.Count, "SearchBox : MaxSuggestions=2");
        // Segment du journal 133 reconstruit pose par pose : poses 3, 6000,
        // filtre, création et Focus SearchBox. L'attente fixe du Focus
        // SearchBox est incluse (elle tombait entre les deux lignes du
        // journal 133) et nommée, avec le total hors attentes à côté.
        long segmentNotre = total3 + total6000 + totalFiltre + totalCreationR + totalFocusR + attenteFocusR;
        System.Diagnostics.Stopwatch chronoSegment = System.Diagnostics.Stopwatch.StartNew();
        ctx.Journal($"L4C03-PIEGE segment (poses 3+6000+filtre+création/focus SearchBox) : {segmentNotre} ms (attentes fixes {attenteFocusR} ms incluses ; hors attentes {segmentNotre - attenteFocusR} ms)");
        chronoSegment.Stop();
        instrumentMs += chronoSegment.ElapsedMilliseconds;

        // Compteurs détachés avant le témoin : ses layouts ne doivent pas
        // gonfler nos compteurs, et aucun handler ne retient les contrôles.
        auto.LayoutUpdated -= surLayoutAuto;
        if (liste != null) liste.LayoutUpdated -= surLayoutListe;
        recherche.LayoutUpdated -= surLayoutRecherche;
        if (listeR != null) listeR.LayoutUpdated -= surLayoutListeR;

        // --- Témoin natif apparié (journal-seul, après la dernière assertion) ---
        // Sans témoin à géométrie égale, aucun claim de coût dominant ne
        // tient : une ListBox native virtualisée Recycling, même largeur,
        // hauteur réelle mesurée de notre liste à 5 000 items, mêmes chaînes
        // Item{i}, rejoue les mêmes Clear + Add. Tout son temps est exclu
        // de la durée jugée et un filet d'instrument l'empêche de changer
        // le verdict ; seule l'annulation remonte.
        Controls.ListBox? temoin = null;
        bool temoinRetire = false;
        long temoin3 = -1, temoin5000 = -1, temoin1 = -1, temoinLayouts5000 = -1;
        (int R, int S) temoinConteneurs5000 = (-1, -1);
        System.Diagnostics.Stopwatch chronoTemoin = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            double hauteurTemoin = hauteurListe5000 > 0 ? hauteurListe5000 : (liste?.ActualHeight ?? 0);
            if (hauteurTemoin <= 0) hauteurTemoin = 200;
            // Préparation hors pose : la collection témoin est remplie avant
            // d'être liée, pour que la pose ItemsSource mesure la liaison et
            // la réalisation, pas le remplissage.
            var sourceTemoin = new ObservableCollection<object?>();
            for (int i = 0; i < 1000; i++) sourceTemoin.Add($"Item{i}");
            temoin = new Controls.ListBox { Width = 320, Height = hauteurTemoin };
            VirtualizingStackPanel.SetIsVirtualizing(temoin, true);
            VirtualizingStackPanel.SetVirtualizationMode(temoin, VirtualizationMode.Recycling);
            long layoutsTemoin = 0;
            EventHandler surLayoutTemoin = (_, _) => layoutsTemoin++;
            temoin.LayoutUpdated += surLayoutTemoin;
            ctx.Zone.Children.Add(temoin);
            await ctx.PomperAsync();
            // Préconditions de parité journalisées avant les poses : si une
            // géométrie diverge, le journal le dira et le piège restera
            // indécis plutôt que de fonder une conclusion fausse. Limite
            // nommée : notre liste vit dans un Popup, le témoin dans la Zone.
            ctx.Journal($"L4C03-TEMOIN parité : liste de suggestions {largeurListe5000:0}×{hauteurListe5000:0} (mesurée à 5000 items, popup ouvert) ; témoin {temoin.ActualWidth:0}×{temoin.ActualHeight:0} (Width=320, Height={hauteurTemoin:0}) ; virtualisation témoin IsVirtualizing={VirtualizingStackPanel.GetIsVirtualizing(temoin)} mode={VirtualizingStackPanel.GetVirtualizationMode(temoin)} ; mêmes chaînes Item{{i}} ; limite : la liste de suggestions vit dans un Popup, le témoin dans la Zone");

            // Pose témoin : ItemsSource = 1 000 items (liaison + réalisation).
            layoutsTemoin = 0;
            chronoPose.Restart();
            temoin.ItemsSource = sourceTemoin;
            chronoPose.Stop();
            long poseTemoin1000Sync = chronoPose.ElapsedMilliseconds;
            chronoPompe.Restart();
            await ctx.PomperAsync();
            chronoPompe.Stop();
            JournalPosePiege("L4C03-TEMOIN", "ItemsSource 1000 items", poseTemoin1000Sync, chronoPompe.ElapsedMilliseconds, layoutsTemoin, temoin, -1, false);

            // Pose témoin : Clear + Add 3 (équivalent MaxSuggestions=3).
            layoutsTemoin = 0;
            chronoPose.Restart();
            sourceTemoin.Clear();
            for (int i = 0; i < 3; i++) sourceTemoin.Add($"Item{i}");
            chronoPose.Stop();
            long poseTemoin3Sync = chronoPose.ElapsedMilliseconds;
            chronoPompe.Restart();
            await ctx.PomperAsync();
            chronoPompe.Stop();
            temoin3 = poseTemoin3Sync + chronoPompe.ElapsedMilliseconds;
            JournalPosePiege("L4C03-TEMOIN", "Clear+Add 3", poseTemoin3Sync, chronoPompe.ElapsedMilliseconds, layoutsTemoin, temoin, -1, false);

            // Pose témoin : Clear + Add 5 000 (équivalent MaxSuggestions=6000,
            // la pose discriminante : même nombre d'Add, même virtualisation).
            layoutsTemoin = 0;
            chronoPose.Restart();
            sourceTemoin.Clear();
            for (int i = 0; i < 5000; i++) sourceTemoin.Add($"Item{i}");
            chronoPose.Stop();
            long poseTemoin5000Sync = chronoPose.ElapsedMilliseconds;
            chronoPompe.Restart();
            await ctx.PomperAsync();
            chronoPompe.Stop();
            temoin5000 = poseTemoin5000Sync + chronoPompe.ElapsedMilliseconds;
            temoinLayouts5000 = layoutsTemoin;
            temoinConteneurs5000 = JournalPosePiege("L4C03-TEMOIN", "Clear+Add 5000", poseTemoin5000Sync, chronoPompe.ElapsedMilliseconds, temoinLayouts5000, temoin, -1, false);

            // Pose témoin : Clear + Add 1 (équivalent filtre « Item4999 »).
            layoutsTemoin = 0;
            chronoPose.Restart();
            sourceTemoin.Clear();
            sourceTemoin.Add("Item4999");
            chronoPose.Stop();
            long poseTemoin1Sync = chronoPose.ElapsedMilliseconds;
            chronoPompe.Restart();
            await ctx.PomperAsync();
            chronoPompe.Stop();
            temoin1 = poseTemoin1Sync + chronoPompe.ElapsedMilliseconds;
            JournalPosePiege("L4C03-TEMOIN", "Clear+Add 1 (Item4999)", poseTemoin1Sync, chronoPompe.ElapsedMilliseconds, layoutsTemoin, temoin, -1, false);

            temoin.LayoutUpdated -= surLayoutTemoin;
            ctx.Zone.Children.Remove(temoin);
            temoinRetire = true;
            await ctx.PomperAsync();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Filet d'instrument : le témoin ne peut pas changer le verdict.
            ctx.Journal($"L4C03-TEMOIN filet : exception d'instrument {ex.GetType().Name} : {ex.Message} ; verdict inchangé, témoin abandonné");
        }
        finally
        {
            if (temoin != null && !temoinRetire) ctx.Zone.Children.Remove(temoin);
        }
        chronoTemoin.Stop();
        long temoinMs = chronoTemoin.ElapsedMilliseconds;

        // Discriminants : les ratios décident selon les seuils pré-enregistrés
        // en début de piège ; l'excès sur le plafond n'est connu qu'au bilan
        // du runner. Le segment témoin équivalent additionne les trois poses
        // Clear + Add ; il n'a pas d'équivalent création/focus SearchBox, ce
        // que la ligne nomme pour ne pas comparer deux travaux différents
        // sans le dire.
        long temoinSegment = temoin3 >= 0 && temoin5000 >= 0 && temoin1 >= 0 ? temoin3 + temoin5000 + temoin1 : -1;
        string ratioTexte = temoin5000 > 0 ? ((double)total6000 / temoin5000).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "indisponible";
        System.Diagnostics.Stopwatch chronoDiscriminant = System.Diagnostics.Stopwatch.StartNew();
        ctx.Journal($"L4C03-PIEGE discriminants : pose6000 notre={total6000} ms témoin Clear+5000={temoin5000} ms ratio={ratioTexte} ; segment notre={segmentNotre} ms témoin équivalent={temoinSegment} ms (Clear+3+Clear+5000+Clear+1, sans équivalent création/focus SearchBox) ; layouts pose6000 notre={layouts6000} témoin={temoinLayouts5000} ; conteneurs pose6000 notre={conteneurs6000.R}/{conteneurs6000.S} témoin={temoinConteneurs5000.R}/{temoinConteneurs5000.S}");
        chronoDiscriminant.Stop();
        instrumentMs += chronoDiscriminant.ElapsedMilliseconds;

        // Exclusions journal-seul : le témoin entier et l'instrument
        // (comptages et journaux) sortent de la durée jugée ; le coût des
        // poses du scénario, lui, reste entièrement jugé.
        ctx.ExclureTempsJournalSeul(temoinMs, "témoin natif L4C-03 (poses Clear+Add appariées)");
        ctx.ExclureTempsJournalSeul(instrumentMs, "instrument piège L4C-03 (comptages et journaux)");

        // --- Piège itération 2 : témoin Popup équivalent (push 136, journal-seul) ---
        // Le témoin de l'itération 1 ne fait pas le même travail que
        // notre pose MaxSuggestions=6000 : Clear+Add de chaînes
        // préconstruites dans une ListBox de la Zone (18 ms au journal
        // 135), contre re-filtrage de la source de 5 000 et
        // repeuplement de la ListBox du Popup chez nous (poseSync
        // 1 015 ms). Le ratio 57,72× ne prouve donc ni parité ni
        // défaut. L'itération 2 rejoue le même travail visible par le
        // mécanisme natif : un Popup natif WPF contenant une ListBox
        // native virtualisée Recycling, même géométrie que notre
        // liste de suggestions (Popup 320 de large, cadre de 1,
        // MaxHeight 200 : liste mesurée 318×200 au journal 135),
        // mêmes 5 000 chaînes Item{i}, re-filtrage de la source puis
        // remplacement ItemsSource, Popup ouvert pendant les poses.
        // La différence de mécanisme est précisément ce que le ratio
        // juge : notre pose repeuple par Clear + Add un à un sur la
        // ListeSure liée (une notification par ajout), le témoin
        // remplace ItemsSource (un seul Reset) — même résultat
        // affiché, deux mécanismes.
        // Placement après les discriminants et les exclusions de
        // l'itération 1 : aucune mesure de l'itération 1 n'est
        // déplacée, réécrite ni re-mesurée (les segments de notre
        // pose 6000 sont relus des variables de l'itération 1), le
        // témoin de l'itération 1 est déjà retiré de la Zone, et
        // tout le temps de l'itération 2 est exclu de la durée jugée
        // par sa propre exclusion ci-dessous. Aucune assertion du
        // scénario ne suit : le témoin ne peut rien contaminer.
        System.Diagnostics.Stopwatch chronoTemoin2 = System.Diagnostics.Stopwatch.StartNew();
        // Seuils pré-enregistrés avant toute mesure de l'itération 2 :
        // le journal décidera sur ces critères nommés d'avance.
        ctx.Journal("L4C03-PIEGE2 seuils pré-enregistrés : parité si ratio pose6000/témoin5000 ∈ [0,80 ; 1,25] sur la pose équivalente (poseSync + pompe, pose MaxSuggestions=6000 contre pose témoin 5000 Popup ouvert) ; coût à nous si ratio >= 3,00 ; entre 1,25 et 3,00 = indéterminé (zone grise, 2e journal du piège requis) ; ratio < 0,80 = témoin plus lent que nous (coût dominant non à nous) ; ratio poseSync seul et ratio segment journalisés en discriminants secondaires.");
        // Segments de nos poses relus de l'itération 1 (aucune
        // re-mesure) : la pompe de chaque pose est son total moins
        // son poseSync, tous deux conservés par l'itération 1.
        long pompe6000 = total6000 - pose6000Sync;
        long pompe3 = total3 - pose3Sync;
        long pompeFiltre = totalFiltre - poseFiltreSync;

        // Re-filtrage témoin, miroir de SuggestionFilterHelper.Filtrer
        // pour cette source et ce scénario (DisplayMemberPath vide :
        // le texte affiché est l'élément lui-même) : filtre vide =
        // tout passe sans calcul de texte ; sinon Contains
        // insensible à la casse sur le texte affiché ; candidats
        // complets d'abord, plafond effectif ensuite (MaxSuggestions
        // positif tel quel, sinon 1000), comme le helper. Les caches
        // sont chauds des deux côtés : notre source est déjà
        // matérialisée par le helper, la liste source du témoin est
        // déjà construite. Écart nommé : le helper compare en
        // culture (repli ordinal d'abord), le témoin en
        // OrdinalIgnoreCase — mêmes correspondances sur ces chaînes
        // Item{i} ASCII, coût du même ordre.
        List<object?> RefiltrerTemoin2(string filtre, int maxSuggestions)
        {
            var candidats = new List<object?>();
            foreach (object? item in source)
            {
                if (item == null) continue;
                if (filtre.Length == 0) { candidats.Add(item); continue; }
                string texte = item.ToString() ?? string.Empty;
                if (texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0) candidats.Add(item);
            }
            int limite = maxSuggestions > 0 ? Math.Min(maxSuggestions, 100_000) : 1000;
            return candidats.Count <= limite ? candidats : candidats.GetRange(0, limite);
        }

        Popup? popupTemoin2 = null;
        Controls.ListBox? listeTemoin2 = null;
        EventHandler? surLayoutTemoin2 = null;
        bool temoin2Retire = false;
        long layoutsTemoin2 = 0;
        long t2OuvertureSync = -1, t2OuverturePompe = -1, t2OuvertureLayouts = -1;
        long t2Sync3 = -1, t2Pompe3 = -1, t2Total3 = -1;
        long t2Sync5000 = -1, t2Pompe5000 = -1, t2Total5000 = -1, t2Layouts5000 = -1;
        (int R, int S) t2Conteneurs5000 = (-1, -1);
        long t2Sync1 = -1, t2Pompe1 = -1, t2Total1 = -1;
        try
        {
            // Géométrie égale à notre liste de suggestions, lue dans
            // le code : le scénario pose Width=320 sur
            // l'AutoCompleteBoxCustom ; le template lie Popup.Width à
            // l'ActualWidth du champ et pose MaxHeight =
            // MaxDropDownHeight (défaut 200) sur la liste, dans un
            // cadre DropdownBorderThickness (défaut 1) — d'où la
            // liste mesurée 318×200 au journal 135. Le témoin
            // reproduit cette structure : Popup 320, Border 1,
            // ListBox MaxHeight 200, virtualisation Recycling posée
            // comme le template (IsVirtualizing + Recycling) et
            // SelectionMode Single comme le code de la librairie le
            // force sur sa liste. StaysOpen=true (notre Popup est à
            // false) : aucun effet sur le travail items/layout
            // mesuré, il garantit seulement que le Popup témoin
            // reste ouvert pendant les poses sans dépendre du focus.
            listeTemoin2 = new Controls.ListBox { MaxHeight = 200, BorderThickness = new Thickness(0), SelectionMode = Controls.SelectionMode.Single };
            VirtualizingStackPanel.SetIsVirtualizing(listeTemoin2, true);
            VirtualizingStackPanel.SetVirtualizationMode(listeTemoin2, VirtualizationMode.Recycling);
            surLayoutTemoin2 = (_, _) => layoutsTemoin2++;
            listeTemoin2.LayoutUpdated += surLayoutTemoin2;
            var cadreTemoin2 = new Border { BorderThickness = new Thickness(1), Child = listeTemoin2 };
            popupTemoin2 = new Popup
            {
                PlacementTarget = auto,
                Placement = PlacementMode.Bottom,
                VerticalOffset = 2,
                Width = 320,
                StaysOpen = true,
                AllowsTransparency = true,
                Child = cadreTemoin2
            };
            // État d'ouverture égal au nôtre au Focus : 1 000
            // suggestions (plafond effectif, filtre vide) déjà
            // filtrées avant l'ouverture mesurée.
            listeTemoin2.ItemsSource = RefiltrerTemoin2(string.Empty, 0);
            listeTemoin2.SelectedIndex = 0;
            ctx.Zone.Children.Add(popupTemoin2);
            await ctx.PomperAsync();

            // Pose témoin : ouverture du Popup (1 000 items présents).
            layoutsTemoin2 = 0;
            chronoPose.Restart();
            popupTemoin2.IsOpen = true;
            chronoPose.Stop();
            t2OuvertureSync = chronoPose.ElapsedMilliseconds;
            chronoPompe.Restart();
            await ctx.PomperAsync();
            chronoPompe.Stop();
            t2OuverturePompe = chronoPompe.ElapsedMilliseconds;
            t2OuvertureLayouts = layoutsTemoin2;
            JournalPosePiege("L4C03-PIEGE2", "ouverture Popup témoin (1000 items)", t2OuvertureSync, t2OuverturePompe, t2OuvertureLayouts, listeTemoin2, -1, false);
            // Préconditions de parité journalisées avant les poses
            // discriminantes : si la géométrie mesurée diverge de
            // notre liste (318×200 au journal 135), le journal le
            // dira et le piège restera indécis plutôt que de fonder
            // une conclusion fausse. Limites nommées : template de
            // liste et style des lignes natifs contre les nôtres
            // construits en code (le nombre de conteneurs réalisés,
            // journalisé des deux côtés, borne cet écart à la
            // fenêtre visible) ; fond et couleurs du cadre non
            // égalés (rendu seul).
            ctx.Journal($"L4C03-PIEGE2 parité : notre liste de suggestions {largeurListe5000.ToString("0", System.Globalization.CultureInfo.InvariantCulture)}×{hauteurListe5000.ToString("0", System.Globalization.CultureInfo.InvariantCulture)} (mesurée à 5000 items, popup ouvert) ; témoin {listeTemoin2.ActualWidth.ToString("0", System.Globalization.CultureInfo.InvariantCulture)}×{listeTemoin2.ActualHeight.ToString("0", System.Globalization.CultureInfo.InvariantCulture)} (Popup Width=320, Border=1, MaxHeight=200, mesuré Popup ouvert à 1000 items) ; virtualisation témoin IsVirtualizing={VirtualizingStackPanel.GetIsVirtualizing(listeTemoin2)} mode={VirtualizingStackPanel.GetVirtualizationMode(listeTemoin2)} ; mêmes chaînes Item{{i}} re-filtrées de la source du scénario ; Popup ouvert pendant toutes les poses");

            // Pose témoin : re-filtrage plafond 3 + remplacement
            // ItemsSource (équivalent MaxSuggestions=3), Popup ouvert.
            // Le poseSync couvre re-filtrage + remplacement +
            // SelectedIndex=0, comme notre pose couvre le
            // re-filtrage du helper, le repeuplement et la
            // surbrillance de la première suggestion.
            layoutsTemoin2 = 0;
            chronoPose.Restart();
            listeTemoin2.ItemsSource = RefiltrerTemoin2(string.Empty, 3);
            listeTemoin2.SelectedIndex = 0;
            chronoPose.Stop();
            t2Sync3 = chronoPose.ElapsedMilliseconds;
            chronoPompe.Restart();
            await ctx.PomperAsync();
            chronoPompe.Stop();
            t2Pompe3 = chronoPompe.ElapsedMilliseconds;
            t2Total3 = t2Sync3 + t2Pompe3;
            JournalPosePiege("L4C03-PIEGE2", "re-filtrage + ItemsSource 3", t2Sync3, t2Pompe3, layoutsTemoin2, listeTemoin2, -1, false);

            // Pose témoin discriminante : re-filtrage plafond 6000 +
            // remplacement ItemsSource (équivalent
            // MaxSuggestions=6000 : 5 000 suggestions affichées),
            // Popup ouvert.
            layoutsTemoin2 = 0;
            chronoPose.Restart();
            listeTemoin2.ItemsSource = RefiltrerTemoin2(string.Empty, 6000);
            listeTemoin2.SelectedIndex = 0;
            chronoPose.Stop();
            t2Sync5000 = chronoPose.ElapsedMilliseconds;
            chronoPompe.Restart();
            await ctx.PomperAsync();
            chronoPompe.Stop();
            t2Pompe5000 = chronoPompe.ElapsedMilliseconds;
            t2Total5000 = t2Sync5000 + t2Pompe5000;
            t2Layouts5000 = layoutsTemoin2;
            t2Conteneurs5000 = JournalPosePiege("L4C03-PIEGE2", "re-filtrage + ItemsSource 5000", t2Sync5000, t2Pompe5000, t2Layouts5000, listeTemoin2, -1, false);
            ctx.Journal($"L4C03-PIEGE2 géométrie témoin à 5000 items : {listeTemoin2.ActualWidth.ToString("0", System.Globalization.CultureInfo.InvariantCulture)}×{listeTemoin2.ActualHeight.ToString("0", System.Globalization.CultureInfo.InvariantCulture)} (Popup ouvert ; notre liste mesurée {largeurListe5000.ToString("0", System.Globalization.CultureInfo.InvariantCulture)}×{hauteurListe5000.ToString("0", System.Globalization.CultureInfo.InvariantCulture)})");

            // Pose témoin : re-filtrage « Item4999 » + remplacement
            // ItemsSource (équivalent filtre), Popup ouvert.
            layoutsTemoin2 = 0;
            chronoPose.Restart();
            listeTemoin2.ItemsSource = RefiltrerTemoin2("Item4999", 6000);
            listeTemoin2.SelectedIndex = 0;
            chronoPose.Stop();
            t2Sync1 = chronoPose.ElapsedMilliseconds;
            chronoPompe.Restart();
            await ctx.PomperAsync();
            chronoPompe.Stop();
            t2Pompe1 = chronoPompe.ElapsedMilliseconds;
            t2Total1 = t2Sync1 + t2Pompe1;
            JournalPosePiege("L4C03-PIEGE2", "re-filtrage Item4999 + ItemsSource 1", t2Sync1, t2Pompe1, layoutsTemoin2, listeTemoin2, -1, false);

            // Nettoyage : Popup fermé et retiré de la Zone, compteur
            // détaché — aucun état ne fuit vers la suite (le scénario
            // se termine ici, mais le Popup témoin ne doit pas
            // survivre au scénario dans la Zone partagée).
            popupTemoin2.IsOpen = false;
            listeTemoin2.LayoutUpdated -= surLayoutTemoin2;
            ctx.Zone.Children.Remove(popupTemoin2);
            temoin2Retire = true;
            await ctx.PomperAsync();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Filet d'instrument : le témoin ne peut pas changer le
            // verdict ; la branche restera indéterminée.
            ctx.Journal($"L4C03-PIEGE2 filet : exception d'instrument {ex.GetType().Name} : {ex.Message} ; verdict inchangé, témoin abandonné");
        }
        finally
        {
            try { if (popupTemoin2 != null) popupTemoin2.IsOpen = false; } catch { /* nettoyage d'instrument : ne doit pas changer le verdict */ }
            try { if (listeTemoin2 != null && surLayoutTemoin2 != null) listeTemoin2.LayoutUpdated -= surLayoutTemoin2; } catch { /* nettoyage d'instrument : ne doit pas changer le verdict */ }
            try { if (popupTemoin2 != null && !temoin2Retire) ctx.Zone.Children.Remove(popupTemoin2); } catch { /* nettoyage d'instrument : ne doit pas changer le verdict */ }
        }

        // Segments des deux côtés et verdict de branche selon les
        // seuils pré-enregistrés en tête de piège : le ratio
        // principal compare la pose équivalente complète (poseSync
        // + pompe) ; le ratio poseSync seul et le ratio segment
        // (poses 3+6000/5000+filtre) sont journalisés en
        // discriminants secondaires. Un témoin sous la résolution
        // (total 0) ou abandonné par le filet donne une branche
        // indéterminée nommée, jamais un ratio inventé.
        long segmentNotre2 = total3 + total6000 + totalFiltre;
        long segmentTemoin2 = t2Total3 >= 0 && t2Total5000 >= 0 && t2Total1 >= 0 ? t2Total3 + t2Total5000 + t2Total1 : -1;
        double ratio2 = t2Total5000 > 0 ? (double)total6000 / t2Total5000 : -1;
        double ratioSync2 = t2Sync5000 > 0 ? (double)pose6000Sync / t2Sync5000 : -1;
        double ratioSegment2 = segmentTemoin2 > 0 ? (double)segmentNotre2 / segmentTemoin2 : -1;
        string branche2 = ratio2 < 0
            ? "indéterminé (témoin sous résolution ou filet d'instrument)"
            : ratio2 >= 3.0 ? "coût à nous"
            : ratio2 >= 0.80 && ratio2 <= 1.25 ? "parité"
            : ratio2 < 0.80 ? "témoin plus lent que nous (coût dominant non à nous)"
            : "indéterminé (zone grise, 2e journal du piège requis)";
        string RatioTexte2(double r) => r >= 0 ? r.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "indisponible";
        ctx.Journal($"L4C03-PIEGE2 segments : notre pose6000 poseSync={pose6000Sync} ms, pompe={pompe6000} ms, total={total6000} ms, layouts={layouts6000}, conteneurs={conteneurs6000.R}/{conteneurs6000.S} ; témoin pose5000 poseSync={t2Sync5000} ms, pompe={t2Pompe5000} ms, total={t2Total5000} ms, layouts={t2Layouts5000}, conteneurs={t2Conteneurs5000.R}/{t2Conteneurs5000.S} ; ouverture témoin poseSync={t2OuvertureSync} ms, pompe={t2OuverturePompe} ms, layouts={t2OuvertureLayouts} ; poses 3 notre poseSync={pose3Sync} ms, pompe={pompe3} ms, total={total3} ms / témoin poseSync={t2Sync3} ms, pompe={t2Pompe3} ms, total={t2Total3} ms ; filtre notre poseSync={poseFiltreSync} ms, pompe={pompeFiltre} ms, total={totalFiltre} ms / témoin poseSync={t2Sync1} ms, pompe={t2Pompe1} ms, total={t2Total1} ms ; segment (3+6000/5000+filtre) notre={segmentNotre2} ms témoin={segmentTemoin2} ms");
        ctx.Journal($"L4C03-PIEGE2 verdict de branche : ratio pose6000/témoin5000 (poseSync+pompe) = {RatioTexte2(ratio2)} ; ratio poseSync seul = {RatioTexte2(ratioSync2)} ; ratio segment = {RatioTexte2(ratioSegment2)} ; branche = {branche2} (seuils pré-enregistrés en tête de piège)");
        chronoTemoin2.Stop();
        ctx.ExclureTempsJournalSeul(chronoTemoin2.ElapsedMilliseconds, "témoin Popup équivalent L4C-03 itération 2 (journal-seul)");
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
