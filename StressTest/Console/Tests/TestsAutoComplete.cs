using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// AutoCompleteBoxCustom : MatchesFilter (Contains/StartsWith,
/// OrdinalIgnoreCase), GetDisplayText (réflexion sur
/// DisplayMemberPath), boucle de filtrage de RefreshSuggestions.
/// </summary>
public static class TestsAutoComplete
{
    private sealed class Genre
    {
        public string Nom { get; set; } = "";
    }

    private sealed class Film
    {
        public string Nom { get; set; } = "";
        public Genre? Genre { get; set; }
        public string Explose => throw new InvalidOperationException("getter qui lève");
        public override string ToString() => Nom;
    }

    public static void Test_AutoComplete_ModesEtCasse()
    {
        Cadre.Verifier(AutoCompleteExtrait.MatchesFilter("Élise", "lis", AutoCompleteFilterMode.Contains, null),
            "Contains : \"Élise\" contient \"lis\"");
        Cadre.Verifier(!AutoCompleteExtrait.MatchesFilter("Élise", "lis", AutoCompleteFilterMode.StartsWith, null),
            "StartsWith : \"Élise\" ne commence pas par \"lis\"");
        Cadre.Verifier(AutoCompleteExtrait.MatchesFilter("Élise", "ÉL", AutoCompleteFilterMode.StartsWith, null),
            "StartsWith insensible à la casse (É/é)");
        Cadre.Verifier(AutoCompleteExtrait.MatchesFilter("ÉLISE", "éli", AutoCompleteFilterMode.Contains, null),
            "Contains insensible à la casse");
        Cadre.Verifier(AutoCompleteExtrait.MatchesFilter("n'importe", "", AutoCompleteFilterMode.Contains, null),
            "Filtre vide : tout passe (documenté : champ vide = toutes les suggestions)");
        Cadre.Verifier(AutoCompleteExtrait.MatchesFilter("a b", " ", AutoCompleteFilterMode.Contains, null),
            "Filtre \" \" : matche les textes avec espace");
        Cadre.Verifier(!AutoCompleteExtrait.MatchesFilter("abc", "abcd", AutoCompleteFilterMode.Contains, null),
            "Filtre plus long que le texte : pas de match");
    }

    public static void Test_AutoComplete_AccentsNonPlies()
    {
        Cadre.Verifier(!AutoCompleteExtrait.MatchesFilter("Élise", "eli", AutoCompleteFilterMode.Contains, null),
            "OrdinalIgnoreCase ne plie pas les accents : \"eli\" ne trouve pas \"Élise\" " +
            "(comportement actuel documenté ici ; en français, taper sans accents ne trouve rien)");
    }

    public static void Test_AutoComplete_FiltrerLimiteEtNulls()
    {
        var items = new List<object?> { "pomme", null, "poire", "banane", "pêche" };
        var tous = AutoCompleteExtrait.Filtrer(items, "p", 0, AutoCompleteFilterMode.StartsWith, null);
        Cadre.VerifierEgal("pomme,poire,pêche", string.Join(",", tous), "StartsWith \"p\", nulls ignorés, ordre préservé");
        var limite = AutoCompleteExtrait.Filtrer(items, "p", 2, AutoCompleteFilterMode.StartsWith, null);
        Cadre.VerifierEgal(2, limite.Count, "MaxSuggestions=2");
        var negatif = AutoCompleteExtrait.Filtrer(items, "p", -5, AutoCompleteFilterMode.StartsWith, null);
        Cadre.VerifierEgal(3, negatif.Count, "MaxSuggestions négatif = illimité (documenté)");
        Cadre.VerifierEgal(0, AutoCompleteExtrait.Filtrer(null, "p", 0, AutoCompleteFilterMode.Contains, null).Count,
            "ItemsSource null : aucune suggestion");
        var films = new List<object?> { new Film { Nom = "Rocky" }, new Film { Nom = "Rambo" } };
        var parNom = AutoCompleteExtrait.Filtrer(films, "rock", 0, AutoCompleteFilterMode.Contains, "Nom");
        Cadre.VerifierEgal(1, parNom.Count, "Filtrage via DisplayMemberPath=\"Nom\"");
    }

    public static void Test_AutoComplete_DisplayMemberPathPointe()
    {
        var film = new Film { Nom = "X", Genre = new Genre { Nom = "Rock" } };
        string auto = AutoCompleteExtrait.GetDisplayText(film, "Genre.Nom");
        string combo = ComboSyncSim.GetDisplayText(film, "Genre.Nom");
        Cadre.VerifierEgal("Rock", auto,
            $"DisplayMemberPath=\"Genre.Nom\" : AutoComplete donne \"{auto}\", ComboBox donne \"{combo}\" " +
            "(le commentaire d'AutoComplete dit « Comme GetDisplayText du ComboBoxCustom », " +
            "mais sa réflexion ne résout que les propriétés directes)");
    }

    public static void Test_AutoComplete_GetterQuiLeve()
    {
        var films = new List<object?> { new Film { Nom = "Rocky" } };
        string obtenu;
        try
        {
            var r = AutoCompleteExtrait.Filtrer(films, "x", 0, AutoCompleteFilterMode.Contains, "Explose");
            obtenu = $"{r.Count} suggestion(s), pas d'exception";
        }
        catch (Exception ex)
        {
            obtenu = ex.GetType().Name;
        }
        Cadre.Verifier(obtenu.EndsWith("pas d'exception"),
            $"DisplayMemberPath=\"Explose\" (getter qui lève InvalidOperationException) : " +
            $"attendu texte vide sans crash (ComboBox retourne \"\"), obtenu {obtenu} " +
            "— dans le contrôle, RefreshSuggestions roule à chaque frappe");
    }

    public static void Test_AutoComplete_Perf50k()
    {
        var items = Enumerable.Range(0, 50000)
            .Select(i => (object?)new Film { Nom = "Item" + i }).ToList();
        _ = AutoCompleteExtrait.Filtrer(items.Take(100).ToList(), "z", 0, AutoCompleteFilterMode.Contains, "Nom");
        var (sansMatch, duree1) = Cadre.Chronometrer(
            () => AutoCompleteExtrait.Filtrer(items, "zzz", 0, AutoCompleteFilterMode.Contains, "Nom"));
        Cadre.VerifierEgal(0, sansMatch.Count, "50 000 items, filtre \"zzz\" : aucun match");
        Cadre.Verifier(duree1 < 2000,
            $"50 000 items DisplayMemberPath=\"Nom\" (réflexion par item et par frappe) : attendu < 2000 ms, obtenu {duree1} ms");
        var (avecMatch, duree2) = Cadre.Chronometrer(
            () => AutoCompleteExtrait.Filtrer(items, "Item4999", 0, AutoCompleteFilterMode.Contains, "Nom"));
        Cadre.Verifier(avecMatch.Count > 0, "50 000 items, filtre \"Item4999\" : des matchs");
        Cadre.Verifier(duree2 < 2000, $"50 000 items avec matchs : attendu < 2000 ms, obtenu {duree2} ms");
    }

    public static void Test_AutoComplete_Fuzz()
    {
        var rnd = new Random(53);
        string[] morceaux = { "a", "B", "é", " ", "ab", "É", "" };
        for (int i = 0; i < 500; i++)
        {
            var items = Enumerable.Range(0, rnd.Next(0, 20))
                .Select(_ => (object?)string.Concat(Enumerable.Range(0, rnd.Next(0, 4))
                    .Select(_ => morceaux[rnd.Next(morceaux.Length)])))
                .ToList();
            string filtre = string.Concat(Enumerable.Range(0, rnd.Next(0, 3))
                .Select(_ => morceaux[rnd.Next(morceaux.Length)]));
            var mode = rnd.Next(2) == 0 ? AutoCompleteFilterMode.Contains : AutoCompleteFilterMode.StartsWith;
            int limite = rnd.Next(-1, 5);
            var r = AutoCompleteExtrait.Filtrer(items, filtre, limite, mode, null);
            var attendu = items
                .Where(x => x != null)
                .Select(x => (string)x!)
                .Where(t => filtre.Length == 0 ||
                            (mode == AutoCompleteFilterMode.StartsWith
                                ? t.StartsWith(filtre, StringComparison.OrdinalIgnoreCase)
                                : t.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0))
                .Take(limite <= 0 ? int.MaxValue : limite)
                .ToList();
            Cadre.VerifierEgal(string.Join("|", attendu), string.Join("|", r),
                $"Fuzz #{i} mode={mode} filtre=[{filtre}] limite={limite} items=[{string.Join("|", items.Select(x => x?.ToString() ?? "null"))}]");
        }
    }
}
