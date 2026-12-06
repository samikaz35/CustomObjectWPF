using System.Collections.ObjectModel;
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
    // ==================================================================
    // SuggestionFilterHelper (v59, Lot 4C) : caches, incrémental,
    // plafond effectif — le mécanisme partagé AutoComplete/SearchBox.
    // ==================================================================

    private static List<object?> ReferenceComplete(
        IEnumerable<object?> source, string filtre, int maxSuggestions,
        AutoCompleteFilterMode mode, string? displayMemberPath)
    {
        // Référence indépendante : balayage complet sans cache ni
        // incrémental, plafond effectif appliqué à la fin.
        int limite = maxSuggestions > 0 ? maxSuggestions : 1000;
        return source
            .Where(x => x != null)
            .Where(x => AutoCompleteExtrait.MatchesFilter(x!, filtre, mode, displayMemberPath))
            .Take(limite)
            .ToList();
    }

    public static void Test_Suggestions_PlafondEffectif()
    {
        Cadre.VerifierEgal(1000, SuggestionFilterHelper.LimiteEffective(0),
            "MaxSuggestions=0 -> plafond effectif 1000 (v59 : avant, illimité)");
        Cadre.VerifierEgal(1000, SuggestionFilterHelper.LimiteEffective(-5),
            "MaxSuggestions négatif -> plafond effectif 1000");
        Cadre.VerifierEgal(7, SuggestionFilterHelper.LimiteEffective(7),
            "MaxSuggestions positif respecté tel quel");
        Cadre.VerifierEgal(5000, SuggestionFilterHelper.LimiteEffective(5000),
            "MaxSuggestions au-delà du plafond par défaut respecté (borne = le défaut seulement)");

        var source = Enumerable.Range(0, 5000).Select(i => (object?)$"Item{i}").ToList();
        var filtreur = new SuggestionFilterHelper();
        filtreur.DefinirSource(source);
        var vide = filtreur.Filtrer("", AutoCompleteFilterMode.Contains, 0,
            item => AutoCompleteExtrait.GetDisplayText(item, null));
        Cadre.VerifierEgal(1000, vide.Count,
            "Source de 5000 items, filtre vide, MaxSuggestions=0 : 1000 suggestions affichées");
        var trois = filtreur.Filtrer("", AutoCompleteFilterMode.Contains, 3,
            item => AutoCompleteExtrait.GetDisplayText(item, null));
        Cadre.VerifierEgal(3, trois.Count, "MaxSuggestions=3 : 3 suggestions");
        var toutes = filtreur.Filtrer("", AutoCompleteFilterMode.Contains, 6000,
            item => AutoCompleteExtrait.GetDisplayText(item, null));
        Cadre.VerifierEgal(5000, toutes.Count,
            "MaxSuggestions=6000 : les 5000 items (le plafond 1000 ne mord que sur le défaut)");
    }

    public static void Test_Suggestions_CandidatsAvantPlafond()
    {
        // Le piège de l'incrémental naïf : filtrer depuis la liste
        // AFFICHÉE (tronquée au plafond) perdrait « pêche », 3e
        // match de « p » mais seul match de « pê ».
        var filtreur = new SuggestionFilterHelper();
        filtreur.DefinirSource(new List<object?> { "pomme", "poire", "pêche", "banane" });
        Func<object?, string> texte = item => AutoCompleteExtrait.GetDisplayText(item, null);
        var p = filtreur.Filtrer("p", AutoCompleteFilterMode.Contains, 2, texte);
        Cadre.VerifierEgal("pomme,poire", string.Join(",", p),
            "Filtre « p », plafond 2 : affichage tronqué à pomme,poire");
        var pe = filtreur.Filtrer("pê", AutoCompleteFilterMode.Contains, 2, texte);
        Cadre.VerifierEgal("pêche", string.Join(",", pe),
            "Filtre « pê » (prolonge « p ») : pêche retrouvée — les candidats avant plafond sont conservés");
    }

    public static void Test_Suggestions_IncrementalEquivautCompletFuzz()
    {
        // Fuzz seedé : séquences de frappe (ajouts, retours arrière,
        // remplacements, changements de casse et de mode) ; à chaque
        // pas, le résultat incrémental doit égaler la référence en
        // balayage complet, dans les deux modes.
        var rnd = new Random(20261202);
        string[] morceaux = { "a", "B", "é", " ", "ab", "É", "po", "P", "" };
        int pas = 0;
        for (int scenario = 0; scenario < 300; scenario++)
        {
            var items = Enumerable.Range(0, rnd.Next(0, 30))
                .Select(_ => (object?)string.Concat(Enumerable.Range(0, rnd.Next(0, 4))
                    .Select(_ => morceaux[rnd.Next(morceaux.Length)])))
                .ToList();
            if (rnd.Next(3) == 0) items.Insert(rnd.Next(items.Count + 1), null);
            var mode = rnd.Next(2) == 0 ? AutoCompleteFilterMode.Contains : AutoCompleteFilterMode.StartsWith;
            int max = rnd.Next(-1, 6);
            var filtreur = new SuggestionFilterHelper();
            filtreur.DefinirSource(items);
            Func<object?, string> texte = item => AutoCompleteExtrait.GetDisplayText(item, null);

            string filtre = "";
            for (int frappe = 0; frappe < 12; frappe++)
            {
                int geste = rnd.Next(4);
                if (geste == 0) filtre += morceaux[rnd.Next(morceaux.Length)];           // taper
                else if (geste == 1 && filtre.Length > 0) filtre = filtre[..^1];        // retour arrière
                else if (geste == 2) filtre = morceaux[rnd.Next(morceaux.Length)];      // remplacer
                else mode = mode == AutoCompleteFilterMode.Contains                      // changer de mode
                    ? AutoCompleteFilterMode.StartsWith : AutoCompleteFilterMode.Contains;
                if (rnd.Next(5) == 0) max = rnd.Next(-1, 6);                            // changer le plafond

                var obtenu = filtreur.Filtrer(filtre, mode, max, texte);
                var attendu = ReferenceComplete(items, filtre, max, mode, null);
                pas++;
                Cadre.VerifierEgal(string.Join("|", attendu), string.Join("|", obtenu),
                    $"Fuzz incrémental scénario {scenario} frappe {frappe} mode={mode} filtre=[{filtre}] max={max} items=[{string.Join("|", items.Select(x => x?.ToString() ?? "null"))}]");
            }
        }
        Cadre.Verifier(pas == 3600, $"Fuzz incrémental : {pas} pas comparés (attendu 3600)");
    }

    public static void Test_Suggestions_ProlongementCasse()
    {
        Cadre.Verifier(SuggestionFilterHelper.EstProlongement("po", "P"),
            "« po » prolonge « P » (insensible à la casse, comme la comparaison des textes)");
        Cadre.Verifier(SuggestionFilterHelper.EstProlongement("abc", ""),
            "Tout filtre prolonge le filtre vide");
        Cadre.Verifier(!SuggestionFilterHelper.EstProlongement("P", "po"),
            "« P » ne prolonge pas « po » (retour arrière -> balayage complet)");
        Cadre.Verifier(!SuggestionFilterHelper.EstProlongement("ab", null),
            "Aucun filtre précédent -> pas de prolongement");
    }

    public static void Test_Suggestions_CacheSourceNonObservable()
    {
        var film = new Film { Nom = "Rocky" };
        var items = new List<object?> { film, "Rambo" };
        var filtreur = new SuggestionFilterHelper();
        filtreur.DefinirSource(items);
        Func<object?, string> texte = item => AutoCompleteExtrait.GetDisplayText(item, "Nom");

        var avant = filtreur.Filtrer("rock", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(1, avant.Count, "Avant mutation : « rock » trouve Rocky");

        // Mutation sans CollectionChanged (liste non observable,
        // propriété mutée) : candidats inchangés jusqu'à invalidation
        // — changement de comportement signalé du Lot 4C.
        film.Nom = "Zorro";
        items.Add(new Film { Nom = "Rockland" });
        var apres = filtreur.Filtrer("rock", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(1, apres.Count,
            "Source mutée sans CollectionChanged : toujours 1 (cache de matérialisation + textes)");
        Cadre.Verifier(ReferenceEquals(avant[0], apres[0]),
            "Le même élément est retourné (texte « Rocky » encore caché)");

        filtreur.InvaliderTextes();
        var textes = filtreur.Filtrer("zorro", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(1, textes.Count,
            "Après InvaliderTextes : le nouveau texte « Zorro » est vu (matérialisation conservée)");
        var rockland = filtreur.Filtrer("rock", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(0, rockland.Count,
            "Après InvaliderTextes seule : l'ajout non observable reste invisible (matérialisation cachée)");

        filtreur.DefinirSource(items);
        var repose = filtreur.Filtrer("rock", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(1, repose.Count,
            "Après DefinirSource (repose) : Rockland est vu, Rocky devenu Zorro ne matche plus");
    }

    public static void Test_Suggestions_SourceObservable()
    {
        var items = new ObservableCollection<object?> { "pomme" };
        var filtreur = new SuggestionFilterHelper();
        filtreur.DefinirSource(items);
        // Abonnement INCC lié à l'arbre (2026-12-05) : le test
        // simule un contrôle chargé (Loaded -> Activer).
        filtreur.Activer();
        int notifications = 0;
        filtreur.SourceChangee += () => notifications++;
        Func<object?, string> texte = item => AutoCompleteExtrait.GetDisplayText(item, null);

        Cadre.VerifierEgal(1, filtreur.Filtrer("po", AutoCompleteFilterMode.Contains, 0, texte).Count,
            "Observable : 1 match au départ");
        items.Add("poire");
        Cadre.VerifierEgal(1, notifications, "CollectionChanged -> SourceChangee levée une fois");
        Cadre.VerifierEgal(2, filtreur.Filtrer("po", AutoCompleteFilterMode.Contains, 0, texte).Count,
            "Après Add observable : le nouvel élément est suggéré sans repose");
        items.Remove("pomme");
        Cadre.VerifierEgal(1, filtreur.Filtrer("po", AutoCompleteFilterMode.Contains, 0, texte).Count,
            "Après Remove observable : pomme ne revient plus");
        items.Clear();
        Cadre.VerifierEgal(0, filtreur.Filtrer("po", AutoCompleteFilterMode.Contains, 0, texte).Count,
            "Après Clear observable : aucune suggestion");
        // Hors arbre (Unloaded -> Desactiver) : aucun abonnement,
        // le changement n'est pas vu ; au retour (Activer), les
        // caches sont invalidés et la source est relue
        // (resynchronisation, fuite INCC fermée 2026-12-05).
        filtreur.Desactiver();
        int notificationsAvant = notifications;
        items.Add("pomme");
        Cadre.VerifierEgal(notificationsAvant, notifications,
            "Hors arbre : CollectionChanged non reçu (désabonné au Unloaded)");
        Cadre.VerifierEgal(0, filtreur.Filtrer("po", AutoCompleteFilterMode.Contains, 0, texte).Count,
            "Hors arbre : cache non invalidé, ajout invisible");
        filtreur.Activer();
        Cadre.VerifierEgal(1, filtreur.Filtrer("po", AutoCompleteFilterMode.Contains, 0, texte).Count,
            "Retour dans l'arbre : resynchronisation, l'ajout hors arbre est suggéré");
    }

    public static void Test_Suggestions_EnumerateurQuiLeve()
    {
        static IEnumerable<object?> Explose()
        {
            yield return "pomme";
            throw new InvalidOperationException("énumérateur piégé");
        }
        var filtreur = new SuggestionFilterHelper();
        filtreur.DefinirSource(Explose());
        var r = filtreur.Filtrer("po", AutoCompleteFilterMode.Contains, 0,
            item => AutoCompleteExtrait.GetDisplayText(item, null));
        Cadre.VerifierEgal(0, r.Count,
            "Énumérateur qui lève en cours de route : source vide (comportement établi W6, pas de partiel)");
        Cadre.VerifierEgal(0, SuggestionFilterHelper.MaterialiserSourceSure(Explose()).Count,
            "MaterialiserSourceSure : énumérateur qui lève -> liste vide, pas d'exception");
    }

    public static void Test_Suggestions_TexteCalculeUneFois()
    {
        var items = new List<object?> { "pomme", "poire", "banane" };
        var filtreur = new SuggestionFilterHelper();
        filtreur.DefinirSource(items);
        int appels = 0;
        Func<object?, string> texte = item => { appels++; return AutoCompleteExtrait.GetDisplayText(item, null); };

        filtreur.Filtrer("p", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(3, appels, "Premier balayage : un calcul de texte par élément");
        filtreur.Filtrer("po", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(3, appels, "Frappe suivante (incrémental) : aucun recalcul, textes cachés");
        filtreur.Filtrer("b", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(3, appels, "Retour arrière (balayage complet) : textes toujours cachés, aucun recalcul");
        filtreur.InvaliderTextes();
        filtreur.Filtrer("b", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(6, appels, "Après InvaliderTextes : recalcul (une fois par élément)");
        filtreur.Filtrer("", AutoCompleteFilterMode.Contains, 0, texte);
        Cadre.VerifierEgal(6, appels, "Filtre vide : aucun calcul de texte (tout passe)");
    }
}
