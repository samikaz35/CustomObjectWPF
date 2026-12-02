using System.Windows;
using System.Windows.Controls;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 lot 4A — DataHelper JSON (écriture JSON v1, lecture
// double format, borne 1 000 000 caractères, échec propre).
// DAT-01 : ancien format XAML (échappements v57 compris) relu.
// DAT-02 : SetDataValue écrit du JSON, relu exactement.
// DAT-03 : réécriture mêmes paires ancien -> JSON = aucun événement.
// DAT-04 : JSON corrompu / chaîne > borne = vide, aucun crash, reprise.
// DAT-05 : FindByData / FindByDataName sur groupes mixtes (pré-ordre).
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution. La logique pure est prouvée en console
// (TestsDataHelperJson : différentiel, fuzz, hostiles).
// =====================================================================

// =====================================================================
// DAT-01 — Ancien format relu exactement comme avant
// =====================================================================
public sealed class Dat01AncienFormat : ScenarioBase
{
    public override string Id => "DAT-01";
    public override string Groupe => "Lot 4A v59";
    public override string Titre => "Ancien format XAML relu (échappements v57 compris)";
    public override string Controle => "DataHelper";
    public override string Description =>
        "SetData avec une chaîne ancien format (comme en XAML) : GetDataValue relit " +
        "groupe/priorite, et l'échappement \\; de « Drame; comédie » (cas MesFilms) " +
        "reste décodé par l'ancien parseur inchangé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var bouton = new ButtonCustom { Width = 220, Content = "DAT-01" };
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();

        DataHelper.SetData(bouton, "groupe=menu;priorite=1;genre=Drame\\; comédie");
        await ctx.PomperAsync();
        Exiger(DataHelper.GetDataValue(bouton, "groupe") == "menu",
            $"groupe relu [{DataHelper.GetDataValue(bouton, "groupe")}], attendu [menu]");
        Exiger(DataHelper.GetDataValue(bouton, "PRIORITE") == "1",
            $"priorite relue (casse ignorée) [{DataHelper.GetDataValue(bouton, "PRIORITE")}], attendu [1]");
        Exiger(DataHelper.GetDataValue(bouton, "genre") == "Drame; comédie",
            $"genre échappé relu [{DataHelper.GetDataValue(bouton, "genre")}], attendu [Drame; comédie]");
        Exiger(DataHelper.GetAllData(bouton).Count == 3,
            $"GetAllData : {DataHelper.GetAllData(bouton).Count} paires, attendu 3");
        ctx.Journal($"DAT-01 : Data brut inchangé [{DataHelper.GetData(bouton)}].");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// DAT-02 — Écriture JSON : marqueur, valeurs exactes
// =====================================================================
public sealed class Dat02EcritureJson : ScenarioBase
{
    public override string Id => "DAT-02";
    public override string Groupe => "Lot 4A v59";
    public override string Titre => "SetDataValue écrit du JSON relu exactement";
    public override string Controle => "DataHelper";
    public override string Description =>
        "SetDataValue avec des valeurs à ; / = et espaces de bord : GetData commence " +
        "par le marqueur JSON v1, GetDataValue relit les valeurs au caractère près, " +
        "y compris la clé « a=b ».";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var bouton = new ButtonCustom { Width = 220, Content = "DAT-02" };
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();

        DataHelper.SetDataValue(bouton, "note", "a;b=c");
        DataHelper.SetDataValue(bouton, "a=b", "x;y");
        DataHelper.SetDataValue(bouton, "ville", "  Québec  ");
        await ctx.PomperAsync();

        string? brut = DataHelper.GetData(bouton);
        Exiger(brut != null && brut.StartsWith("{\"format\":\"CustomObjectWPF.Data;v1\"", StringComparison.Ordinal),
            $"GetData doit commencer par le marqueur JSON : [{brut}]");
        Exiger(brut != null && brut.Contains("\"note\":\"a;b=c\""),
            $"JSON brut doit contenir la note littérale : [{brut}]");
        Exiger(DataHelper.GetDataValue(bouton, "note") == "a;b=c",
            $"note relue [{DataHelper.GetDataValue(bouton, "note")}], attendu [a;b=c]");
        Exiger(DataHelper.GetDataValue(bouton, "a=b") == "x;y",
            $"clé a=b relue [{DataHelper.GetDataValue(bouton, "a=b")}], attendu [x;y]");
        Exiger(DataHelper.GetDataValue(bouton, "ville") == "  Québec  ",
            $"ville relue [{DataHelper.GetDataValue(bouton, "ville")}], attendu [  Québec  ] (espaces exacts)");
        Exiger(DataHelper.GetAllData(bouton).Count == 3,
            $"GetAllData : {DataHelper.GetAllData(bouton).Count} paires, attendu 3");
        ctx.Journal($"DAT-02 : Data brut JSON [{brut}].");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// DAT-03 — Réécriture mêmes paires : aucun DataChanged
// =====================================================================
public sealed class Dat03ReecritureSansEvenement : ScenarioBase
{
    public override string Id => "DAT-03";
    public override string Groupe => "Lot 4A v59";
    public override string Titre => "Réécriture ancien -> JSON, mêmes paires : aucun événement";
    public override string Controle => "DataHelper";
    public override string Description =>
        "Pose ancien format (événement), puis SetDataValue de la même valeur : la " +
        "chaîne devient du JSON mais le dictionnaire ne change pas, donc aucun " +
        "DataChanged. Un vrai changement ensuite = 1 événement précis.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var bouton = new ButtonCustom { Width = 220, Content = "DAT-03" };
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();

        int evenements = 0;
        string? derniereCle = "<aucune>";
        void SurChangement(object? s, DataChangedEventArgs e)
        {
            if (!ReferenceEquals(e.Element, bouton)) return;
            evenements++;
            derniereCle = e.Name;
        }
        DataHelper.DataChanged += SurChangement;
        try
        {
            DataHelper.SetData(bouton, "groupe=menu;priorite=1");
            await ctx.PomperAsync();
            Exiger(evenements == 1, $"Pose ancien format : {evenements} événements, attendu 1");
            Exiger(derniereCle == null, $"Pose de 2 clés : événement global (Name null), obtenu [{derniereCle}]");

            evenements = 0;
            DataHelper.SetDataValue(bouton, "priorite", "1");
            await ctx.PomperAsync();
            string? brut = DataHelper.GetData(bouton);
            Exiger(brut != null && brut.StartsWith("{\"format\":\"CustomObjectWPF.Data;v1\"", StringComparison.Ordinal),
                $"Après SetDataValue, la chaîne est du JSON : [{brut}]");
            Exiger(evenements == 0,
                $"Réécriture mêmes paires ancien -> JSON : {evenements} événements, attendu 0");

            DataHelper.SetDataValue(bouton, "priorite", "2");
            await ctx.PomperAsync();
            Exiger(evenements == 1 && derniereCle == "priorite",
                $"Vrai changement : {evenements} événements, clé [{derniereCle}], attendu 1/[priorite]");
            ctx.Journal($"DAT-03 : réécriture silencieuse prouvée, changement précis ensuite (clé [{derniereCle}]).");
        }
        finally
        {
            DataHelper.DataChanged -= SurChangement;
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// DAT-04 — JSON corrompu et borne : vide, aucun crash, reprise
// =====================================================================
public sealed class Dat04CorrompuEtBorne : ScenarioBase
{
    public override string Id => "DAT-04";
    public override string Groupe => "Lot 4A v59";
    public override string Titre => "JSON corrompu / chaîne > borne : vide, aucun crash, reprise";
    public override string Controle => "DataHelper";
    public override string Description =>
        "SetData avec JSON tronqué, version v99, déchets après le JSON, puis une " +
        "chaîne ancien format de plus de 1 000 000 caractères : GetAllData vide et " +
        "GetDataValue null à chaque fois (échec propre), puis SetDataValue repart.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var bouton = new ButtonCustom { Width = 220, Content = "DAT-04" };
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();

        string[] corrompus =
        {
            "{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}",
            "{\"format\":\"CustomObjectWPF.Data;v99\",\"data\":{\"a\":\"b\"}}",
            "{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}xyz",
            " {\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}",
        };
        foreach (string c in corrompus)
        {
            DataHelper.SetData(bouton, c);
            await ctx.PomperAsync();
            Exiger(DataHelper.GetAllData(bouton).Count == 0,
                $"Corrompu [{c}] : GetAllData {DataHelper.GetAllData(bouton).Count} paires, attendu 0");
            Exiger(DataHelper.GetDataValue(bouton, "a") == null,
                $"Corrompu [{c}] : GetDataValue(a) doit être null");
        }

        string tropGrand = "k=" + new string('a', 1000001);
        long duree = ctx.Chronometrer("Parse > borne (GetAllData)", () =>
        {
            DataHelper.SetData(bouton, tropGrand);
            _ = DataHelper.GetAllData(bouton);
        });
        await ctx.PomperAsync();
        Exiger(DataHelper.GetAllData(bouton).Count == 0,
            $"Chaîne > 1 000 000 caractères : GetAllData {DataHelper.GetAllData(bouton).Count} paires, attendu 0");
        Exiger(duree < 2000, $"Rejet > borne rapide : {duree} ms, attendu < 2000");

        DataHelper.SetDataValue(bouton, "reprise", "oui");
        await ctx.PomperAsync();
        Exiger(DataHelper.GetDataValue(bouton, "reprise") == "oui",
            $"Reprise après corruption : [{DataHelper.GetDataValue(bouton, "reprise")}], attendu [oui]");
        Exiger(DataHelper.GetAllData(bouton).Count == 1,
            $"Reprise : {DataHelper.GetAllData(bouton).Count} paires, attendu 1 (l'ancien contenu illisible ne revient pas)");
        ctx.Journal("DAT-04 : 4 corrompus + borne rejetés proprement, reprise OK.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// DAT-05 — FindByData / FindByDataName sur groupes mixtes
// =====================================================================
public sealed class Dat05FindByDataGroupes : ScenarioBase
{
    public override string Id => "DAT-05";
    public override string Groupe => "Lot 4A v59";
    public override string Titre => "FindByData retrouve les groupes (ancien + JSON mélangés)";
    public override string Controle => "DataHelper";
    public override string Description =>
        "Trois boutons sous un panneau : deux du groupe menu (un en ancien format, " +
        "un en JSON), un du groupe autre. FindByData(menu) = 2 en pré-ordre, " +
        "FindByDataName(groupe) = 3, valeur sensible à la casse (Menu = 0).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var panneau = new Controls.StackPanel();
        var b1 = new ButtonCustom { Width = 200, Content = "DAT-05 menu ancien" };
        var b2 = new ButtonCustom { Width = 200, Content = "DAT-05 menu JSON" };
        var b3 = new ButtonCustom { Width = 200, Content = "DAT-05 autre" };
        panneau.Children.Add(b1);
        panneau.Children.Add(b2);
        panneau.Children.Add(b3);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        DataHelper.SetData(b1, "groupe=menu");
        DataHelper.SetDataValue(b2, "groupe", "menu");
        DataHelper.SetDataValue(b3, "groupe", "autre");
        await ctx.PomperAsync();

        var menu = DataHelper.FindByData(panneau, "groupe", "menu");
        Exiger(menu.Count == 2, $"FindByData(menu) : {menu.Count} trouvés, attendu 2");
        Exiger(menu.Count == 2 && ReferenceEquals(menu[0], b1) && ReferenceEquals(menu[1], b2),
            "FindByData(menu) : pré-ordre attendu [b1 ancien, b2 JSON]");
        var avecGroupe = DataHelper.FindByDataName(panneau, "groupe");
        Exiger(avecGroupe.Count == 3, $"FindByDataName(groupe) : {avecGroupe.Count} trouvés, attendu 3");
        Exiger(DataHelper.FindByData(panneau, "groupe", "Menu").Count == 0,
            "FindByData(Menu) : valeur sensible à la casse, attendu 0");
        Exiger(DataHelper.FindByData(panneau, "GROUPE", "menu").Count == 2,
            "FindByData(GROUPE, menu) : nom insensible à la casse, attendu 2");
        ctx.Journal($"DAT-05 : menu={menu.Count} (ancien+JSON), avecGroupe={avecGroupe.Count}.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
