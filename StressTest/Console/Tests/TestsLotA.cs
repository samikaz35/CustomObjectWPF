using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Lot A v58 : W6 (énumérateur d'ItemsSource qui lève -> cache
/// vidé, ComboBoxCustom + harmonisation AutoComplete/SearchBox),
/// W7 (cache PropertyInfo par (type, chemin) + chemins imbriqués
/// par segments, "Nom.Length"), W9 (alpha hex, couvert en détail
/// par TestsHex — ici le pendant curseurs n'est pas extractible,
/// il est signalé au harnais Windows). Les types FilmLotA /
/// GenreLotA sont propres à ce fichier : les compteurs de cache
/// partent donc de clés neuves.
/// </summary>
public static class TestsLotA
{
    private sealed class GenreLotA
    {
        public string Nom { get; set; } = "";
    }

    private sealed class FilmLotA
    {
        public string Nom { get; set; } = "";
        public GenreLotA? Genre { get; set; }
        public Dictionary<string, string> Notes { get; set; } = new();
        public string Explose => throw new InvalidOperationException("getter piégé (Lot A)");
        public override string ToString() => Nom;
    }

    // Énumérateur qui donne un élément puis lève.
    private sealed class SourceQuiLeve : System.Collections.IEnumerable
    {
        public System.Collections.IEnumerator GetEnumerator()
        {
            yield return "a";
            throw new InvalidOperationException("énumérateur piégé (Lot A)");
        }
    }

    // IList dont l'indexeur lève au deuxième élément.
    private sealed class ListeQuiLeve : System.Collections.IList
    {
        public object? this[int index]
        {
            get => index == 0 ? "a" : throw new InvalidOperationException("indexeur piégé (Lot A)");
            set => throw new NotSupportedException();
        }
        public int Count => 2;
        public bool IsFixedSize => true;
        public bool IsReadOnly => true;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        public int Add(object? value) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(object? value) => false;
        public void CopyTo(Array array, int index) => throw new NotSupportedException();
        public System.Collections.IEnumerator GetEnumerator() => throw new InvalidOperationException("énumérateur piégé (Lot A)");
        public int IndexOf(object? value) => -1;
        public void Insert(int index, object? value) => throw new NotSupportedException();
        public void Remove(object? value) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
    }

    public static void Test_LotA_W6_EnumerateurQuiLeveVideLeCache()
    {
        var sim = new ComboSyncSim();
        sim.RemplacerItems(new List<object?> { "a", "b", "c" });
        sim.OnSelectedIndexChangedInternal(1);
        Cadre.VerifierEgal("b", sim.SelectedItem, "Préparation : b choisi");
        Cadre.VerifierEgal(3, sim.ItemsCache.Count, "Préparation : cache de 3");

        // Avant v58 : l'exception empêchait l'affectation du cache,
        // "b" restait sélectionnable alors qu'absent de la source.
        sim.RemplacerItems(new SourceQuiLeve());
        Cadre.VerifierEgal(0, sim.ItemsCache.Count,
            "Énumérateur qui lève : cache vidé (pas l'ancien cache périmé)");
        Cadre.VerifierEgal(null, sim.SelectedItem,
            "Énumérateur qui lève : sélection effacée, b n'est plus sélectionnable");
        Cadre.VerifierEgal(-1, sim.SelectedIndex, "Énumérateur qui lève : index effectif -1");

        sim.OnSelectedIndexChangedInternal(0);
        Cadre.VerifierEgal(null, sim.SelectedItem,
            "Après échec d'énumération : poser l'index 0 ne ressuscite pas l'ancien cache");
    }

    public static void Test_LotA_W6_IndexeurQuiLeveVideLeCache()
    {
        var sim = new ComboSyncSim();
        sim.RemplacerItems(new List<object?> { "a", "b" });
        sim.OnSelectedItemChangedInternal(null, "a");
        Cadre.VerifierEgal(0, sim.SelectedIndex, "Préparation : a choisi");

        sim.RemplacerItems(new ListeQuiLeve());
        Cadre.VerifierEgal(0, sim.ItemsCache.Count,
            "IList dont l'indexeur lève : cache vidé, énumération partielle jetée");
        Cadre.VerifierEgal(null, sim.SelectedItem, "IList piégée : sélection effacée");
    }

    public static void Test_LotA_W6_CollectionChangedQuiLeve()
    {
        var sim = new ComboSyncSim();
        sim.RemplacerItems(new List<object?> { "a", "b" });
        sim.OnSelectedIndexChangedInternal(1);
        Cadre.VerifierEgal("b", sim.SelectedItem, "Préparation : b choisi");

        // CollectionChanged : la rematérialisation lève -> même
        // règle (cache vidé, sélection retirée effacée, pas de crash).
        sim.ChangerCollection(new SourceQuiLeve());
        Cadre.VerifierEgal(0, sim.ItemsCache.Count, "CollectionChanged piégé : cache vidé");
        Cadre.VerifierEgal(null, sim.SelectedItem, "CollectionChanged piégé : sélection effacée");
    }

    public static void Test_LotA_W6_MaterialiserSourceSure()
    {
        Cadre.VerifierEgal(0, AutoCompleteExtrait.MaterialiserSourceSure(new SourceQuiLeve()).Count,
            "AutoComplete : énumérateur qui lève -> source vide (harmonisation W6)");
        Cadre.VerifierEgal(0, AutoCompleteExtrait.MaterialiserSourceSure(new ListeQuiLeve()).Count,
            "AutoComplete : IList piégée -> source vide");
        Cadre.VerifierEgal(0, AutoCompleteExtrait.MaterialiserSourceSure(null).Count,
            "AutoComplete : source null -> vide");
        var normale = AutoCompleteExtrait.MaterialiserSourceSure(new List<object?> { "x", null, "y" });
        Cadre.VerifierEgal(3, normale.Count, "AutoComplete : source normale matérialisée au complet (nulls gardés, le filtre les ignore)");
        Cadre.VerifierEgal("x", normale[0], "AutoComplete : ordre préservé");
    }

    // IList à Count croissant (VAL-57 famille, T5) :
    // l'énumérateur est sans fin, seul le premier Count
    // borne la matérialisation.
    private sealed class ListeCountCroissantLotA : System.Collections.IList
    {
        public int Lectures;
        public int Count => 3 + Lectures++;
        public object? this[int index] { get => "item-" + index; set => throw new NotSupportedException(); }
        public bool IsFixedSize => true;
        public bool IsReadOnly => true;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        public int Add(object? value) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(object? value) => false;
        public void CopyTo(Array array, int index) => throw new NotSupportedException();
        public System.Collections.IEnumerator GetEnumerator()
        {
            int i = 0;
            while (true) yield return "item-" + i++;
        }
        public int IndexOf(object? value) => -1;
        public void Insert(int index, object? value) => throw new NotSupportedException();
        public void Remove(object? value) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
    }

    // IList dont l'énumérateur refuse avant tout item mais
    // dont l'indexeur est honnête : repli indexeur borné
    // par le premier Count.
    private sealed class ListeEnumerateurRefuse : System.Collections.IList
    {
        public int Count => 3;
        public object? this[int index]
        {
            get => index is >= 0 and < 3 ? "item-" + index : throw new ArgumentOutOfRangeException(nameof(index));
            set => throw new NotSupportedException();
        }
        public bool IsFixedSize => true;
        public bool IsReadOnly => true;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        public int Add(object? value) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(object? value) => false;
        public void CopyTo(Array array, int index) => throw new NotSupportedException();
        public System.Collections.IEnumerator GetEnumerator() => throw new InvalidOperationException("énumérateur refusé (Lot A)");
        public int IndexOf(object? value) => -1;
        public void Insert(int index, object? value) => throw new NotSupportedException();
        public void Remove(object? value) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
    }

    // VAL-57 famille (T5) : MaterialiserSourceSure lit
    // Count une seule fois et borne l'énumération par ce
    // premier compte ; énumérateur refusé avant tout item
    // = repli indexeur ; échec partiel = source vide (W6).
    public static void Test_LotA_VAL57_MaterialiserCountHostile()
    {
        var croissante = new ListeCountCroissantLotA();
        var borne = AutoCompleteExtrait.MaterialiserSourceSure(croissante);
        Cadre.VerifierEgal(3, borne.Count,
            "VAL-57 : énumérateur sans fin borné par le premier Count (3)");
        Cadre.VerifierEgal(1, croissante.Lectures,
            "VAL-57 : Count lu une seule fois par matérialisation");
        Cadre.VerifierEgal("item-2", borne[2], "VAL-57 : dernier item = premier Count - 1");

        var repli = AutoCompleteExtrait.MaterialiserSourceSure(new ListeEnumerateurRefuse());
        Cadre.VerifierEgal(3, repli.Count,
            "VAL-57 : énumérateur refusé avant tout item -> repli indexeur (3 items)");
        Cadre.VerifierEgal("item-1", repli[1], "VAL-57 : repli indexeur, ordre préservé");

        Cadre.VerifierEgal(0, AutoCompleteExtrait.MaterialiserSourceSure(new ListeQuiLeve()).Count,
            "VAL-57 : repli indexeur partiel (lève au 2e) -> source vide (W6, pas de partiel)");
    }

    public static void Test_LotA_W7_CheminImbriqueNomLength()
    {
        var film = new FilmLotA { Nom = "Rocky", Genre = new GenreLotA { Nom = "Action" } };
        // "Nom.Length" : Nom (string) puis Length sur la chaîne.
        Cadre.VerifierEgal("5", AutoCompleteExtrait.GetDisplayText(film, "Nom.Length"),
            "AutoComplete : « Nom.Length » résolu par segments (Rocky -> 5)");
        Cadre.VerifierEgal("5", SearchBoxExtrait.GetSuggestionText(film, "Nom.Length"),
            "SearchBox : « Nom.Length » résolu par segments");
        Cadre.VerifierEgal("5", ComboSyncSim.GetDisplayText(film, "Nom.Length"),
            "ComboBox : « Nom.Length » résolu par segments (RA5.8)");
        Cadre.VerifierEgal("Action", AutoCompleteExtrait.GetDisplayText(film, "Genre.Nom"),
            "AutoComplete : « Genre.Nom » toujours résolu");
        Cadre.VerifierEgal("6", AutoCompleteExtrait.GetDisplayText(film, "Genre.Nom.Length"),
            "AutoComplete : trois segments « Genre.Nom.Length » (Action -> 6)");
        Cadre.VerifierEgal(5, ComboSyncSim.GetPathValue(film, "Nom.Length"),
            "ComboBox GetPathValue : « Nom.Length » = 5 (int, pas texte)");
    }

    public static void Test_LotA_W7_CacheProprietes()
    {
        var film = new FilmLotA { Nom = "Rocky", Genre = new GenreLotA { Nom = "Action" } };

        int proprietesAvant = AutoCompleteExtrait.NombreEntreesCacheProprietes;
        int segmentsAvant = AutoCompleteExtrait.NombreEntreesCacheSegments;

        for (int i = 0; i < 100; i++)
            Cadre.VerifierEgal("Action", AutoCompleteExtrait.GetDisplayText(film, "Genre.Nom"),
                $"Résolution #{i} « Genre.Nom »");

        int proprietesApres = AutoCompleteExtrait.NombreEntreesCacheProprietes;
        int segmentsApres = AutoCompleteExtrait.NombreEntreesCacheSegments;
        // Deux propriétés nouvelles : (FilmLotA, Genre) et
        // (GenreLotA, Nom) — exactement 2, les types sont propres
        // à ce fichier. Les segments sont cachés par chaîne de
        // chemin seule : « Genre.Nom » a pu être découpé par un
        // autre test avant celui-ci, donc 0 ou 1 entrée nouvelle ;
        // la preuve du cache est la stabilité ci-dessous.
        Cadre.VerifierEgal(proprietesAvant + 2, proprietesApres,
            "Cache propriétés : 100 résolutions « Genre.Nom » = 2 entrées (Genre + Nom), pas 200 GetProperty");
        Cadre.Verifier(segmentsApres == segmentsAvant || segmentsApres == segmentsAvant + 1,
            $"Cache segments : « Genre.Nom » découpé au plus une fois (avant {segmentsAvant}, après {segmentsApres})");

        for (int i = 0; i < 100; i++)
            _ = AutoCompleteExtrait.GetDisplayText(film, "Genre.Nom");
        Cadre.VerifierEgal(proprietesApres, AutoCompleteExtrait.NombreEntreesCacheProprietes,
            "Cache propriétés : 100 résolutions de plus = 0 entrée nouvelle (hits)");
        Cadre.VerifierEgal(segmentsApres, AutoCompleteExtrait.NombreEntreesCacheSegments,
            "Cache segments : stable après la première résolution");
    }

    public static void Test_LotA_W7_CacheAbsencesEtGetter()
    {
        var film = new FilmLotA { Nom = "Rocky" };

        int avant = AutoCompleteExtrait.NombreEntreesCacheProprietes;
        for (int i = 0; i < 50; i++)
            Cadre.VerifierEgal("", AutoCompleteExtrait.GetDisplayText(film, "CheminAbsentLotA"),
                $"Chemin absent #{i} : texte vide, pas de crash");
        Cadre.VerifierEgal(avant + 1, AutoCompleteExtrait.NombreEntreesCacheProprietes,
            "Cache négatif : l'absence est cachée (1 entrée pour 50 appels, pas 50 GetProperty)");

        int avantGetter = AutoCompleteExtrait.NombreEntreesCacheProprietes;
        for (int i = 0; i < 50; i++)
            Cadre.VerifierEgal("", AutoCompleteExtrait.GetDisplayText(film, "Explose"),
                $"Getter qui lève #{i} : texte vide, pas de crash (C8)");
        Cadre.VerifierEgal(avantGetter + 1, AutoCompleteExtrait.NombreEntreesCacheProprietes,
            "Getter qui lève : la PropertyInfo est cachée, seul GetValue lève (attrapé) à chaque appel");
    }

    public static void Test_LotA_W7_CacheIndexeurs()
    {
        // List<int> : type propre à ce test — les caches de
        // chemin sont partagés entre les trois contrôles depuis
        // la résolution commune (round 2) ; List<string> a pu
        // être cachée par un test précédent.
        var liste = new List<int> { 10, 20 };
        int avant = SearchBoxExtrait.NombreEntreesCacheIndexeurs;
        for (int i = 0; i < 50; i++)
            Cadre.VerifierEgal("20", SearchBoxExtrait.GetSuggestionText(liste, "[1]"),
                $"Indexeur [1] #{i} sur liste");
        Cadre.VerifierEgal(avant + 1, SearchBoxExtrait.NombreEntreesCacheIndexeurs,
            "Cache indexeurs : 1 entrée pour List<int> (50 appels, 1 recherche)");

        var film = new FilmLotA { Notes = new Dictionary<string, string> { ["public"] = "chef-d'oeuvre" } };
        Cadre.VerifierEgal("chef-d'oeuvre", SearchBoxExtrait.GetSuggestionText(film, "Notes[public]"),
            "Indexeur dictionnaire toujours résolu (branche IDictionary, hors cache)");
        Cadre.VerifierEgal("", SearchBoxExtrait.GetSuggestionText(film, "Notes[absent]"),
            "Clé absente : texte vide");
    }

    public static void Test_LotA_W7_PariteTroisControles()
    {
        var film = new FilmLotA
        {
            Nom = "Dune",
            Genre = new GenreLotA { Nom = "Science-fiction" },
            Notes = new Dictionary<string, string> { ["note"] = "5" },
        };
        string[] chemins = { "Nom", "Genre.Nom", "Nom.Length", "Genre.Nom.Length", "Notes[note]", "Explose", "Absent.Profond" };
        foreach (string chemin in chemins)
        {
            string auto = AutoCompleteExtrait.GetDisplayText(film, chemin);
            string search = SearchBoxExtrait.GetSuggestionText(film, chemin);
            string combo = ComboSyncSim.GetDisplayText(film, chemin);
            Cadre.Verifier(auto == search && search == combo,
                $"Parité RA5.8 pour « {chemin} » : AutoComplete=[{auto}], SearchBox=[{search}], ComboBox=[{combo}]");
        }
    }
}
