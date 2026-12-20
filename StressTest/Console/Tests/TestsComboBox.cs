using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// ComboBoxCustom : machine à états SelectedItem/SelectedIndex/
/// SelectedValue (SyncSelection unique, demandes en attente quand le
/// cache est vide, résolution stricte au remplacement, indulgente à
/// la croissance). Les On*Internal simulent les callbacks DP.
/// </summary>
public static class TestsComboBox
{
    private sealed class Genre
    {
        public int Id { get; set; }
        public string Nom { get; set; } = "";
    }

    private sealed class Film
    {
        public int? Id { get; set; }
        public string Nom { get; set; } = "";
        public Genre? Genre { get; set; }
        public Dictionary<string, string> Extra { get; set; } = new();
        public string Explose => throw new InvalidOperationException("getter qui lève");
        public override string ToString() => Nom;
    }

    private static ComboSyncSim SimAvec(params object?[] items)
    {
        var sim = new ComboSyncSim();
        sim.RemplacerItems(items.ToList());
        return sim;
    }

    public static void Test_Combo_SelectionParIndex()
    {
        var sim = SimAvec("a", "b", "c");
        sim.OnSelectedIndexChangedInternal(1);
        Cadre.VerifierEgal("b", sim.SelectedItem, "Index 1 -> item b");
        Cadre.VerifierEgal(1, sim.SelectedIndex, "Index effectif 1");
        Cadre.VerifierEgal("b", sim.SelectedValue, "SelectedValue sans chemin = l'item");
        Cadre.VerifierEgal(1, sim.NombreEvenementsSelection, "Un SelectionChanged");
        sim.OnSelectedIndexChangedInternal(-2);
        Cadre.VerifierEgal(null, sim.SelectedItem, "Index -2 : sélection effacée");
        Cadre.VerifierEgal(-1, sim.SelectedIndex, "Index -2 : index effectif -1");
        sim.OnSelectedIndexChangedInternal(99999);
        Cadre.VerifierEgal(null, sim.SelectedItem, "Index 99999 hors bornes : effacée (précédent WPF)");
        Cadre.VerifierEgal(-1, sim.SelectedIndex, "Index 99999 : index effectif -1");
        Cadre.VerifierEgal(null, sim.SelectedValue, "Index hors bornes : SelectedValue null");
    }

    // Occurrence des doublons égaux (VAL-08, re-vérification
    // 2026-12-06) : IndexOfItem rendait la première occurrence
    // égale — la 2e occurrence sélectionnée retombait à 0 en
    // silence après un Add ou un remplacement équivalent.
    public static void Test_Combo_OccurrenceDoublons()
    {
        var d1 = new string('x', 1);
        var d2 = new string('x', 1);
        var sim = SimAvec(d1, d2, "b");
        sim.OnSelectedIndexChangedInternal(1);
        Cadre.VerifierEgal(1, sim.SelectedIndex, "Doublons : index 1 posé");
        Cadre.Verifier(ReferenceEquals(d2, sim.SelectedItem), "Doublons : 2e occurrence sélectionnée");
        sim.ChangerCollection(new List<object?> { d1, d2, "b", "c" });
        Cadre.VerifierEgal(1, sim.SelectedIndex, "Doublons après Add : index préservé (pas de dérive à 0)");
        Cadre.Verifier(ReferenceEquals(d2, sim.SelectedItem), "Doublons après Add : même référence");
        sim.RemplacerItems(new List<object?> { new string('x', 1), new string('x', 1), "b" });
        Cadre.VerifierEgal(1, sim.SelectedIndex, "Doublons après remplacement équivalent : rang d'occurrence préservé");
        // Apparition d'un item absent gardé : l'index -1 -> i
        // lève SelectionChanged (avant : pose silencieuse).
        var sim2 = SimAvec("a");
        sim2.OnSelectedItemChangedInternal(null, "absent");
        Cadre.VerifierEgal(-1, sim2.SelectedIndex, "Apparition : index -1 avant ajout");
        int avant = sim2.NombreEvenementsSelection;
        sim2.ChangerCollection(new List<object?> { "a", "absent" });
        Cadre.VerifierEgal(1, sim2.SelectedIndex, "Apparition : index 1 après ajout de l'item gardé");
        Cadre.Verifier(sim2.NombreEvenementsSelection > avant, "Apparition : SelectionChanged levé");
    }

    public static void Test_Combo_SelectionParValeurEtChemin()
    {
        var f1 = new Film { Id = 1, Nom = "Rocky" };
        var f2 = new Film { Id = 2, Nom = "Rambo" };
        var sim = SimAvec(f1, f2);
        sim.ChangerSelectedValuePath("Id");
        sim.OnSelectedValueChangedInternal(2);
        Cadre.VerifierEgal(f2, sim.SelectedItem, "Valeur 2 (chemin Id) -> Rambo");
        Cadre.VerifierEgal(1, sim.SelectedIndex, "Index de Rambo");
        Cadre.VerifierEgal(2, sim.SelectedValue, "SelectedValue = Id");
        sim.ChangerSelectedValuePath("Nom");
        Cadre.VerifierEgal("Rambo", sim.SelectedValue, "Changement de chemin : SelectedValue recalculée, sélection inchangée");
        Cadre.VerifierEgal(f2, sim.SelectedItem, "Changement de chemin : item inchangé");
        sim.OnSelectedValueChangedInternal("Rocky");
        Cadre.VerifierEgal(f1, sim.SelectedItem, "Valeur \"Rocky\" (chemin Nom) -> Rocky");
        sim.OnSelectedValueChangedInternal("Introuvable");
        Cadre.VerifierEgal(null, sim.SelectedItem, "Valeur introuvable : effacée");
        Cadre.VerifierEgal(null, sim.SelectedValue, "Valeur introuvable : SelectedValue null");
    }

    public static void Test_Combo_SelectionParItemAbsent()
    {
        var sim = SimAvec("a", "b");
        sim.OnSelectedItemChangedInternal(null, "zzz");
        Cadre.VerifierEgal("zzz", sim.SelectedItem, "Item absent posé directement : gardé (précédent WPF)");
        Cadre.VerifierEgal(-1, sim.SelectedIndex, "Item absent : SelectedIndex -1");
        Cadre.VerifierEgal("zzz", sim.SelectedValue, "Item absent : SelectedValue = chemin de l'item");
        sim.RemplacerItems(new List<object?> { "a", "b" });
        Cadre.VerifierEgal(null, sim.SelectedItem, "Remplacement d'ItemsSource sans l'item : effacé (résolution stricte)");
        sim.OnSelectedItemChangedInternal(null, "a");
        Cadre.VerifierEgal(0, sim.SelectedIndex, "Item présent : index synchronisé");
        sim.OnSelectedItemChangedInternal("a", null);
        Cadre.VerifierEgal(null, sim.SelectedItem, "Item null : effacée");
        Cadre.VerifierEgal(-1, sim.SelectedIndex, "Item null : index -1");
    }

    public static void Test_Combo_DemandeEnAttente()
    {
        var strict = new ComboSyncSim();
        strict.OnSelectedIndexChangedInternal(2);
        Cadre.VerifierEgal(2, strict.SelectedIndex, "Cache vide : index en attente affiché tel quel");
        Cadre.VerifierEgal("Index", strict.TypeDemandeEnAttente, "Demande Index en attente");
        strict.RemplacerItems(new List<object?> { "a", "b" });
        Cadre.VerifierEgal(null, strict.SelectedItem, "Remplacement strict : index 2 hors bornes -> effacée");
        Cadre.VerifierEgal(-1, strict.SelectedIndex, "Remplacement strict : index -1");

        var indulgent = new ComboSyncSim();
        indulgent.OnSelectedIndexChangedInternal(2);
        indulgent.ChangerCollection(new List<object?> { "a" });
        Cadre.VerifierEgal("Index", indulgent.TypeDemandeEnAttente,
            "Croissance insuffisante : la demande attend (résolution indulgente)");
        indulgent.ChangerCollection(new List<object?> { "a", "b", "c" });
        Cadre.VerifierEgal("c", indulgent.SelectedItem, "Croissance suffisante : index 2 résolu");
        Cadre.VerifierEgal(2, indulgent.SelectedIndex, "Index résolu 2");

        var parValeur = new ComboSyncSim();
        parValeur.OnSelectedValueChangedInternal("b");
        Cadre.VerifierEgal("b", parValeur.SelectedValue, "Cache vide : valeur en attente affichée");
        parValeur.RemplacerItems(new List<object?> { "a", "b" });
        Cadre.VerifierEgal("b", parValeur.SelectedItem, "Valeur en attente résolue au remplacement");
        Cadre.VerifierEgal(1, parValeur.SelectedIndex, "Index de la valeur résolue");
    }

    public static void Test_Combo_RemplacementEtRetrait()
    {
        var sim = SimAvec("a", "b", "c");
        sim.OnSelectedIndexChangedInternal(1);
        sim.ChangerCollection(new List<object?> { "a", "c" });
        Cadre.VerifierEgal(null, sim.SelectedItem, "Item choisi retiré de la collection : effacée");
        sim.OnSelectedItemChangedInternal(null, "a");
        int ev = sim.NombreEvenementsSelection;
        sim.ChangerCollection(new List<object?> { "c", "a" });
        Cadre.VerifierEgal(1, sim.SelectedIndex, "Item déplacé : l'index suit");
        Cadre.VerifierEgal(ev, sim.NombreEvenementsSelection, "Déplacement sans changement d'élément : pas d'événement");
        sim.RemplacerItems(new List<object?>());
        Cadre.VerifierEgal(null, sim.SelectedItem, "ItemsSource remplacé par vide (était prêt) : effacée");
    }

    public static void Test_Combo_DoublonSansEvenement()
    {
        var sim = SimAvec("a", "a", "b");
        sim.OnSelectedIndexChangedInternal(0);
        int avant = sim.NombreEvenementsSelection;
        sim.OnSelectedIndexChangedInternal(1);
        Cadre.Verifier(sim.NombreEvenementsSelection > avant,
            $"Index 0 -> 1 sur deux items Equals (\"a\",\"a\") : attendu un SelectionChanged " +
            $"(l'élément sélectionné a changé d'index), obtenu {sim.NombreEvenementsSelection - avant} événement " +
            $"— SyncSelection compare avec Equals, les doublons égaux ne lèvent rien (SelectedIndex={sim.SelectedIndex})");
    }

    public static void Test_Combo_GetPathValue()
    {
        var film = new Film
        {
            Id = 7,
            Nom = "Rocky",
            Genre = new Genre { Id = 3, Nom = "Action" },
            Extra = new Dictionary<string, string> { ["note"] = "5" },
        };
        Cadre.VerifierEgal(3, ComboSyncSim.GetPathValue(film, "Genre.Id"), "Chemin pointé Genre.Id");
        Cadre.VerifierEgal("5", ComboSyncSim.GetPathValue(film, "Extra[note]"), "Indexeur Extra[note]");
        Cadre.VerifierEgal("5", ComboSyncSim.GetPathValue(film.Extra, "[note]"), "Indexeur seul [note] sur dictionnaire");
        Cadre.VerifierEgal("x", ComboSyncSim.GetPathValue(new List<string> { "x", "y" }, "[0]"), "Indexeur [0] sur liste");
        Cadre.VerifierEgal(film, ComboSyncSim.GetPathValue(film, ""), "Chemin vide : l'élément lui-même");
        Cadre.VerifierEgal(null, ComboSyncSim.GetPathValue(film, "Genre.Absent"), "Maillon introuvable : null sans crash");
        Cadre.VerifierEgal(null, ComboSyncSim.GetPathValue(new Film { Genre = null }, "Genre.Id"), "Maillon null : null");
        Cadre.VerifierEgal(null, ComboSyncSim.GetPathValue(film, "Explose"),
            "Getter qui lève : null sans crash (try/catch, contrairement à AutoComplete)");
        Cadre.VerifierEgal(null, ComboSyncSim.GetPathValue("abc", "Item[0]"),
            "\"Item[0]\" sur string : null (la propriété Item est un indexeur, écartée avant l'indexation ; \"[0]\" marche)");
    }

    public static void Test_Combo_ValeurNullNeMatchePas()
    {
        var sansId = new Film { Id = null, Nom = "SansId" };
        var sim = SimAvec(sansId, new Film { Id = 1, Nom = "AvecId" });
        sim.ChangerSelectedValuePath("Id");
        sim.OnSelectedValueChangedInternal(1);
        Cadre.VerifierEgal("AvecId", (sim.SelectedItem as Film)?.Nom, "Valeur 1 -> AvecId");
        sim.OnSelectedValueChangedInternal(null);
        Cadre.VerifierEgal(null, sim.SelectedItem,
            "Valeur null : efface, ne matche pas l'item dont l'Id est null (précédent WPF documenté)");
    }

    public static void Test_Combo_SilentUpdate()
    {
        var sim = SimAvec("a", "b", "c");
        using (SilentUpdate.Begin())
        {
            sim.OnSelectedIndexChangedInternal(1);
        }
        Cadre.VerifierEgal(0, sim.NombreEvenementsSelection, "Sous SilentUpdate : aucun SelectionChanged");
        Cadre.VerifierEgal("b", sim.SelectedItem, "Sous SilentUpdate : la sélection change quand même");
        sim.OnSelectedIndexChangedInternal(2);
        Cadre.VerifierEgal(1, sim.NombreEvenementsSelection, "Hors SilentUpdate : l'événement repart");
    }

    public static void Test_Combo_FuzzInvariants()
    {
        var rnd = new Random(17);
        string[] pool = { "a", "b", "c", "a", "d" };
        for (int i = 0; i < 300; i++)
        {
            var sim = new ComboSyncSim();
            var items = new List<object?>();
            for (int pas = 0; pas < 20; pas++)
            {
                switch (rnd.Next(6))
                {
                    case 0:
                        items = Enumerable.Range(0, rnd.Next(0, 5))
                            .Select(_ => (object?)pool[rnd.Next(pool.Length)]).ToList();
                        sim.RemplacerItems(items);
                        break;
                    case 1:
                        items.Add(pool[rnd.Next(pool.Length)]);
                        sim.ChangerCollection(items);
                        break;
                    case 2:
                        if (items.Count > 0) items.RemoveAt(rnd.Next(items.Count));
                        sim.ChangerCollection(items);
                        break;
                    case 3: sim.OnSelectedItemChangedInternal(sim.SelectedItem, pool[rnd.Next(pool.Length)]); break;
                    case 4: sim.OnSelectedIndexChangedInternal(rnd.Next(-2, 8)); break;
                    default: sim.OnSelectedValueChangedInternal(pool[rnd.Next(pool.Length)]); break;
                }
                string contexte = $"fuzz #{i} pas {pas} : Item={sim.SelectedItem ?? "null"} Index={sim.SelectedIndex} " +
                                  $"Value={sim.SelectedValue ?? "null"} cache=[{string.Join(",", sim.ItemsCache)}] attente={sim.TypeDemandeEnAttente}";
                int idx = sim.SelectedIndex;
                if (idx >= 0 && sim.TypeDemandeEnAttente != "Index")
                {
                    Cadre.Verifier(idx < sim.ItemsCache.Count && Equals(sim.ItemsCache[idx], sim.SelectedItem),
                        $"Index>=0 hors attente : cache[Index] doit égaler SelectedItem : {contexte}");
                }
                if (sim.SelectedItem != null)
                {
                    Cadre.Verifier(Equals(sim.SelectedValue,
                            ComboSyncSim.GetPathValue(sim.SelectedItem, sim.SelectedValuePath)),
                        $"SelectedValue = chemin(SelectedItem) : {contexte}");
                    Cadre.Verifier(sim.IndexOfItem(sim.SelectedItem) < 0 || idx >= 0,
                        $"Item présent dans le cache : index >= 0 : {contexte}");
                }
                if (sim.SelectedItem == null && sim.TypeDemandeEnAttente != "Value")
                    Cadre.VerifierEgal(null, sim.SelectedValue, $"Pas d'item et pas d'attente Valeur : SelectedValue null : {contexte}");
            }
        }
    }

    // -----------------------------------------------------------------
    // Lot 4B (v59) : application incrémentale des CollectionChanged
    // au cache stable. ChangerCollectionIncrementale rejoue les
    // arguments de l'événement ; passer newSource = null prouve la
    // voie incrémentale (un repli re-matérialiserait depuis null et
    // viderait le cache).
    // -----------------------------------------------------------------

    private static System.Collections.ArrayList Args(params object?[] items)
        => new(items);

    private static void VerifierCache(ComboSyncSim sim, string attendu, string quoi)
    {
        string obtenu = string.Join(",", sim.ItemsCache.Select(i => i?.ToString() ?? "null"));
        Cadre.VerifierEgal(attendu, obtenu, quoi);
    }

    public static void Test_Combo_IncrementalAjoutRetrait()
    {
        var sim = SimAvec("a", "b", "c");
        sim.OnSelectedIndexChangedInternal(1);

        // Ajout avant l'élément choisi : l'index suit l'élément.
        sim.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Add,
            Args("z"), null, 0, -1, null);
        VerifierCache(sim, "z,a,b,c", "Add index 0 : cache incrémental");
        Cadre.VerifierEgal("b", sim.SelectedItem, "Add avant : élément gardé");
        Cadre.VerifierEgal(2, sim.SelectedIndex, "Add avant : SelectedIndex suit l'élément (1 -> 2)");

        // Ajout en fin (append, index == ancien compte).
        sim.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Add,
            Args("d", "e"), null, 4, -1, null);
        VerifierCache(sim, "z,a,b,c,d,e", "Add multi en fin : cache");
        Cadre.VerifierEgal(2, sim.SelectedIndex, "Add après : index inchangé");

        // Retrait de l'élément choisi : sélection effacée.
        sim.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Remove,
            null, Args("b"), -1, 2, null);
        VerifierCache(sim, "z,a,c,d,e", "Remove choisi : cache");
        Cadre.VerifierEgal(null, sim.SelectedItem, "Remove choisi : sélection effacée");
        Cadre.VerifierEgal(-1, sim.SelectedIndex, "Remove choisi : index -1");

        // Retrait multi avant un nouvel élément choisi.
        sim.OnSelectedIndexChangedInternal(3);
        sim.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Remove,
            null, Args("z", "a"), -1, 0, null);
        VerifierCache(sim, "c,d,e", "Remove multi : cache");
        Cadre.VerifierEgal("d", sim.SelectedItem, "Remove multi avant : élément gardé");
        Cadre.VerifierEgal(1, sim.SelectedIndex, "Remove multi avant : index suit (3 -> 1)");
    }

    public static void Test_Combo_IncrementalReplaceMove()
    {
        var sim = SimAvec("a", "b", "c", "d");
        sim.OnSelectedIndexChangedInternal(2);

        // Move de l'élément choisi vers le début : l'index suit.
        sim.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Move,
            Args("c"), Args("c"), 0, 2, null);
        VerifierCache(sim, "c,a,b,d", "Move 2 -> 0 : cache");
        Cadre.VerifierEgal(0, sim.SelectedIndex, "Move choisi : index suit (2 -> 0)");

        // Move vers la fin (index final = Count - 1).
        sim.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Move,
            Args("c"), Args("c"), 3, 0, null);
        VerifierCache(sim, "a,b,d,c", "Move 0 -> 3 : cache");
        Cadre.VerifierEgal(3, sim.SelectedIndex, "Move choisi en fin : index 3");

        // Move sans déplacement (même index) : appliqué, rien ne bouge.
        sim.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Move,
            Args("c"), Args("c"), 3, 3, null);
        VerifierCache(sim, "a,b,d,c", "Move sur place : cache inchangé");
        Cadre.VerifierEgal(3, sim.SelectedIndex, "Move sur place : index inchangé");

        // Replace de l'élément choisi par un autre : effacée
        // (l'ancien élément n'est plus dans la liste).
        sim.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Replace,
            Args("z"), Args("c"), 3, 3, null);
        VerifierCache(sim, "a,b,d,z", "Replace choisi : cache");
        Cadre.VerifierEgal(null, sim.SelectedItem, "Replace choisi : sélection effacée");

        // Replace d'un élément non choisi : sélection intacte.
        sim.OnSelectedIndexChangedInternal(0);
        sim.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Replace,
            Args("y"), Args("z"), 3, 3, null);
        VerifierCache(sim, "a,b,d,y", "Replace autre : cache");
        Cadre.VerifierEgal("a", sim.SelectedItem, "Replace autre : élément gardé");
        Cadre.VerifierEgal(0, sim.SelectedIndex, "Replace autre : index inchangé");
    }

    public static void Test_Combo_IncrementalHostileRepli()
    {
        // Fonction pure : chaque argument hostile donne faux ET
        // laisse le cache intact (validation avant mutation).
        var cache = new List<object?> { "a", "b", "c" };
        string avant = string.Join(",", cache);
        void Hostile(string quoi, System.Collections.Specialized.NotifyCollectionChangedAction action,
            System.Collections.IList? nouveaux, System.Collections.IList? anciens, int idxNouveau, int idxAncien)
        {
            bool applique = ComboSyncSim.AppliquerChangementIncremental(cache, action, nouveaux, anciens, idxNouveau, idxAncien);
            Cadre.Verifier(!applique, $"Hostile {quoi} : appliqué à tort");
            Cadre.VerifierEgal(avant, string.Join(",", cache), $"Hostile {quoi} : cache muté malgré le repli");
        }

        var A = System.Collections.Specialized.NotifyCollectionChangedAction.Add;
        var R = System.Collections.Specialized.NotifyCollectionChangedAction.Remove;
        var P = System.Collections.Specialized.NotifyCollectionChangedAction.Replace;
        var M = System.Collections.Specialized.NotifyCollectionChangedAction.Move;
        Hostile("Add index -1", A, Args("x"), null, -1, -1);
        Hostile("Add index > Count", A, Args("x"), null, 99, -1);
        Hostile("Add items null", A, null, null, 0, -1);
        Hostile("Add items vide", A, Args(), null, 0, -1);
        Hostile("Remove tranche mensongère", R, null, Args("zzz"), -1, 1);
        Hostile("Remove index hors bornes", R, null, Args("a"), -1, 3);
        Hostile("Remove tranche trop longue", R, null, Args("b", "c", "d"), -1, 1);
        Hostile("Replace comptes différents", P, Args("x", "y"), Args("b"), 1, 1);
        Hostile("Replace tranche mensongère", P, Args("x"), Args("zzz"), 1, 1);
        Hostile("Move destination hors bornes", M, Args("a"), Args("a"), 3, 0);
        Hostile("Move source mensongère", M, Args("zzz"), Args("zzz"), 0, 1);
        Hostile("Reset", System.Collections.Specialized.NotifyCollectionChangedAction.Reset, null, null, -1, -1);

        // Liste d'arguments hostile : Count lève -> repli, pas de crash.
        bool appliqueHostile = ComboSyncSim.AppliquerChangementIncremental(
            cache, A, new ListeHostile(), null, 0, -1);
        Cadre.Verifier(!appliqueHostile, "Liste hostile (Count lève) : appliqué à tort");
        Cadre.VerifierEgal(avant, string.Join(",", cache), "Liste hostile : cache muté");

        // Au niveau simulateur : des arguments mensongers retombent
        // sur la re-matérialisation depuis la source réelle et la
        // sélection reste juste.
        var sim = SimAvec("a", "b", "c");
        sim.OnSelectedIndexChangedInternal(1);
        var sourceReelle = new List<object?> { "a", "c" };
        sim.ChangerCollectionIncrementale(R, null, Args("zzz"), -1, 1, sourceReelle);
        VerifierCache(sim, "a,c", "Repli simulateur : cache re-matérialisé depuis la source");
        Cadre.VerifierEgal(null, sim.SelectedItem, "Repli simulateur : b retiré de la source, sélection effacée");

        // Filet de compte : un Add incrémental valide mais une
        // source IList au compte incohérent (événement manqué)
        // force aussi le repli.
        var sim2 = SimAvec("a", "b");
        var sourceDesync = new List<object?> { "a", "b", "c", "d" };
        sim2.ChangerCollectionIncrementale(A, Args("x"), null, 2, -1, sourceDesync);
        VerifierCache(sim2, "a,b,c,d", "Filet de compte : désync détectée, cache re-matérialisé");
    }

    private sealed class ListeHostile : System.Collections.IList
    {
        public int Count => throw new InvalidOperationException("Count hostile");
        public bool IsFixedSize => false;
        public bool IsReadOnly => false;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        public object? this[int index] { get => throw new InvalidOperationException("indexeur hostile"); set => throw new InvalidOperationException(); }
        public int Add(object? value) => throw new InvalidOperationException();
        public void Clear() => throw new InvalidOperationException();
        public bool Contains(object? value) => throw new InvalidOperationException();
        public void CopyTo(Array array, int index) => throw new InvalidOperationException();
        public System.Collections.IEnumerator GetEnumerator() => throw new InvalidOperationException();
        public int IndexOf(object? value) => throw new InvalidOperationException();
        public void Insert(int index, object? value) => throw new InvalidOperationException();
        public void Remove(object? value) => throw new InvalidOperationException();
        public void RemoveAt(int index) => throw new InvalidOperationException();
    }

    public static void Test_Combo_IncrementalFuzz()
    {
        // Fuzz : séquences aléatoires d'opérations (valides et
        // hostiles) appliquées en incrémental à un simulateur,
        // comparées à un témoin nourri par re-matérialisation
        // (Reset) sur la même source de référence. État final
        // (cache, sélection, événements) : 0 divergence attendue.
        var rnd = new Random(59);
        string[] pool = { "a", "b", "c", "a", "d", "e" };
        int divergences = 0;
        int replis = 0;
        int operations = 0;

        for (int sequence = 0; sequence < 120; sequence++)
        {
            var reference = new List<object?>();
            var sim = new ComboSyncSim();
            var temoin = new ComboSyncSim();
            var historique = new List<string>();
            sim.RemplacerItems(reference);
            temoin.RemplacerItems(reference);

            for (int pas = 0; pas < 30; pas++)
            {
                operations++;
                int choix = rnd.Next(10);
                var A = System.Collections.Specialized.NotifyCollectionChangedAction.Add;
                var R = System.Collections.Specialized.NotifyCollectionChangedAction.Remove;
                var P = System.Collections.Specialized.NotifyCollectionChangedAction.Replace;
                var M = System.Collections.Specialized.NotifyCollectionChangedAction.Move;
                string contexte = $"séquence {sequence} pas {pas} choix {choix} ref=[{string.Join(",", reference)}]";

                if (choix <= 2)
                {
                    // Add valide (1 ou 2 items, index quelconque).
                    // Instances distinctes (new string) : l'équivalence
                    // incrémental/Reset est prouvée pour des références
                    // distinctes ; la même référence insérée avant la
                    // sélection diverge par conception (identité
                    // vivante contre rang au remplacement), prouvée
                    // dans Test_Combo_IncrementalMemeReference.
                    int index = rnd.Next(0, reference.Count + 1);
                    var items = Args(new string(pool[rnd.Next(pool.Length)].ToCharArray()));
                    if (rnd.Next(3) == 0) items.Add(new string(pool[rnd.Next(pool.Length)].ToCharArray()));
                    reference.InsertRange(index, items.Cast<object?>());
                    sim.ChangerCollectionIncrementale(A, items, null, index, -1, reference);
                }
                else if (choix == 3 && reference.Count > 0)
                {
                    int index = rnd.Next(reference.Count);
                    int nombre = Math.Min(rnd.Next(1, 3), reference.Count - index);
                    var anciens = Args(reference.Skip(index).Take(nombre).ToArray());
                    reference.RemoveRange(index, nombre);
                    sim.ChangerCollectionIncrementale(R, null, anciens, -1, index, reference);
                }
                else if (choix == 4 && reference.Count > 0)
                {
                    int index = rnd.Next(reference.Count);
                    var anciens = Args(reference[index]);
                    var nouveaux = Args(new string(pool[rnd.Next(pool.Length)].ToCharArray()));
                    reference[index] = nouveaux[0];
                    sim.ChangerCollectionIncrementale(P, nouveaux, anciens, index, index, reference);
                }
                else if (choix == 5 && reference.Count > 1)
                {
                    int ancienIndex = rnd.Next(reference.Count);
                    int nouvelIndex = rnd.Next(reference.Count);
                    var items = Args(reference[ancienIndex]);
                    object? deplace = reference[ancienIndex];
                    reference.RemoveAt(ancienIndex);
                    reference.Insert(nouvelIndex, deplace);
                    sim.ChangerCollectionIncrementale(M, items, items, nouvelIndex, ancienIndex, reference);
                }
                else if (choix == 6)
                {
                    // Hostile : arguments mensongers, source inchangée.
                    // Le repli doit re-matérialiser la référence.
                    replis++;
                    sim.ChangerCollectionIncrementale(R, null, Args("mensonge"), -1, rnd.Next(0, 5), reference);
                }
                else if (choix == 7)
                {
                    // Sélection explicite des deux côtés.
                    int index = rnd.Next(-1, reference.Count + 2);
                    sim.OnSelectedIndexChangedInternal(index);
                    temoin.OnSelectedIndexChangedInternal(index);
                }
                else if (choix == 8)
                {
                    object? item = pool[rnd.Next(pool.Length)];
                    sim.OnSelectedItemChangedInternal(sim.SelectedItem, item);
                    temoin.OnSelectedItemChangedInternal(temoin.SelectedItem, item);
                }
                else
                {
                    // Reset : nouvelle référence aléatoire.
                    reference = Enumerable.Range(0, rnd.Next(0, 6))
                        .Select(_ => (object?)new string(pool[rnd.Next(pool.Length)].ToCharArray())).ToList();
                    sim.ChangerCollectionIncrementale(
                        System.Collections.Specialized.NotifyCollectionChangedAction.Reset,
                        null, null, -1, -1, reference);
                }

                if (choix != 7 && choix != 8)
                    temoin.ChangerCollection(reference);

                historique.Add($"pas{pas} choix{choix} simIdx={sim.SelectedIndex} simPend={sim.TypeDemandeEnAttente} temIdx={temoin.SelectedIndex} temPend={temoin.TypeDemandeEnAttente} refN={reference.Count}");

                bool cacheEgal = sim.ItemsCache.Count == reference.Count
                    && sim.ItemsCache.Zip(reference, (x, y) => Equals(x, y)).All(ok => ok);
                bool etatEgal = Equals(sim.SelectedItem, temoin.SelectedItem)
                    && sim.SelectedIndex == temoin.SelectedIndex
                    && Equals(sim.SelectedValue, temoin.SelectedValue)
                    && sim.NombreEvenementsSelection == temoin.NombreEvenementsSelection
                    && sim.TypeDemandeEnAttente == temoin.TypeDemandeEnAttente;
                if (!cacheEgal || !etatEgal)
                {
                    divergences++;
                    Cadre.Verifier(false,
                        $"Divergence incrémental vs re-matérialisation : {contexte} " +
                        $"cache sim=[{string.Join(",", sim.ItemsCache)}] item {sim.SelectedItem}/{temoin.SelectedItem} " +
                        $"index {sim.SelectedIndex}/{temoin.SelectedIndex} événements {sim.NombreEvenementsSelection}/{temoin.NombreEvenementsSelection} " +
                        $"hash item sim={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(sim.SelectedItem)} temoin={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(temoin.SelectedItem)} " +
                        $"hash cache sim=[{string.Join(",", sim.ItemsCache.Select(i => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(i)))}] " +
                        $"temoin=[{string.Join(",", temoin.ItemsCache.Select(i => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(i)))}] " +
                        $"ref=[{string.Join(",", reference.Select(i => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(i)))}] " +
                        $"historique=[{string.Join(" | ", historique.Skip(Math.Max(0, historique.Count - 8)))}]");
                }
            }
        }

        Cadre.VerifierEgal(0, divergences, "Fuzz incrémental : divergences d'état final");
        Cadre.Verifier(replis > 100, $"Fuzz incrémental : {replis} replis hostiles exercés, attendu > 100 (couverture du repli)");
        Cadre.Verifier(operations == 120 * 30, $"Fuzz incrémental : {operations} opérations, attendu 3600");
    }

    public static void Test_Combo_IncrementalPerf()
    {
        // 50 000 Add un par un en voie incrémentale pure : coût
        // linéaire (InsertRange en fin), très loin du O(n²) de
        // l'ancienne re-matérialisation. Seuil généreux : le but
        // est d'attraper une explosion quadratique, pas de
        // mesurer la machine.
        var cache = new List<object?>();
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 50000; i++)
        {
            bool ok = ComboSyncSim.AppliquerChangementIncremental(
                cache, System.Collections.Specialized.NotifyCollectionChangedAction.Add,
                Args("Item " + i), null, i, -1);
            if (!ok) { Cadre.Verifier(false, $"Add {i} : repli inattendu en voie incrémentale"); break; }
        }
        chrono.Stop();
        Cadre.VerifierEgal(50000, cache.Count, "Perf incrémentale : 50 000 items au cache");
        Cadre.VerifierEgal("Item 49999", cache[49999], "Perf incrémentale : dernier item");
        Cadre.Verifier(chrono.ElapsedMilliseconds < 5000,
            $"Perf incrémentale : {chrono.ElapsedMilliseconds} ms pour 50 000 Add, attendu < 5000 ms (linéaire)");
    }

    // -----------------------------------------------------------------
    // Re-vérification INCC faible : résolution incrémentale O(1) /
    // O(tranche) — l'index suit l'identité d'occurrence (parité du
    // Selector natif), l'absence prouvée et la valeur en attente ne
    // balayent que la tranche touchée. Les deux fonctions pures
    // (AjusterIndexIncremental, CompteApresChangement) sont prouvées
    // par table ; les comportements par les tests suivants.
    // -----------------------------------------------------------------

    public static void Test_Combo_AjustementIndexIncremental()
    {
        var A = System.Collections.Specialized.NotifyCollectionChangedAction.Add;
        var R = System.Collections.Specialized.NotifyCollectionChangedAction.Remove;
        var P = System.Collections.Specialized.NotifyCollectionChangedAction.Replace;
        var M = System.Collections.Specialized.NotifyCollectionChangedAction.Move;
        var Reset = System.Collections.Specialized.NotifyCollectionChangedAction.Reset;

        // Add : avant ou à l'index choisi -> décalage ; après -> stable.
        Cadre.VerifierEgal(2, ComboSyncSim.AjusterIndexIncremental(1, A, 0, -1, 1, 0), "Add avant : 1 -> 2");
        Cadre.VerifierEgal(2, ComboSyncSim.AjusterIndexIncremental(1, A, 1, -1, 1, 0), "Add à l'index choisi : l'occurrence glisse à droite");
        Cadre.VerifierEgal(1, ComboSyncSim.AjusterIndexIncremental(1, A, 2, -1, 1, 0), "Add après : stable");
        Cadre.VerifierEgal(4, ComboSyncSim.AjusterIndexIncremental(1, A, 0, -1, 3, 0), "Add multi avant : +3");
        Cadre.VerifierEgal(-1, ComboSyncSim.AjusterIndexIncremental(-1, A, 0, -1, 1, 0), "Pas de sélection : -1");
        Cadre.VerifierEgal(-2, ComboSyncSim.AjusterIndexIncremental(1, A, -1, -1, 1, 0), "Add sans index : repli");
        Cadre.VerifierEgal(-2, ComboSyncSim.AjusterIndexIncremental(1, A, 0, -1, 0, 0), "Add vide : repli");

        // Remove : avant -> recul ; couvrant l'index -> identité retirée.
        Cadre.VerifierEgal(2, ComboSyncSim.AjusterIndexIncremental(3, R, -1, 0, 0, 1), "Remove avant : 3 -> 2");
        Cadre.VerifierEgal(-2, ComboSyncSim.AjusterIndexIncremental(3, R, -1, 3, 0, 1), "Remove de l'occurrence : -2");
        Cadre.VerifierEgal(-2, ComboSyncSim.AjusterIndexIncremental(3, R, -1, 2, 0, 2), "Remove couvrant : -2");
        Cadre.VerifierEgal(3, ComboSyncSim.AjusterIndexIncremental(3, R, -1, 4, 0, 1), "Remove après : stable");
        Cadre.VerifierEgal(-2, ComboSyncSim.AjusterIndexIncremental(3, R, -1, -1, 0, 1), "Remove sans index : repli");

        // Replace : à l'index -> identité remplacée ; ailleurs, delta net.
        Cadre.VerifierEgal(-2, ComboSyncSim.AjusterIndexIncremental(2, P, 2, 2, 1, 1), "Replace de l'occurrence : -2");
        Cadre.VerifierEgal(2, ComboSyncSim.AjusterIndexIncremental(2, P, 0, 0, 1, 1), "Replace avant à comptes égaux : stable");
        Cadre.VerifierEgal(3, ComboSyncSim.AjusterIndexIncremental(2, P, 0, 0, 2, 1), "Replace avant croissant : +1");
        Cadre.VerifierEgal(2, ComboSyncSim.AjusterIndexIncremental(2, P, 5, 5, 1, 1), "Replace après : stable");

        // Move : l'occurrence déplacée suit ; les autres glissent.
        Cadre.VerifierEgal(3, ComboSyncSim.AjusterIndexIncremental(1, M, 3, 1, 1, 1), "Move de l'occurrence : suit");
        Cadre.VerifierEgal(1, ComboSyncSim.AjusterIndexIncremental(2, M, 3, 0, 1, 1), "Move avant->après : recul");
        Cadre.VerifierEgal(3, ComboSyncSim.AjusterIndexIncremental(2, M, 0, 3, 1, 1), "Move après->avant : avance");
        Cadre.VerifierEgal(1, ComboSyncSim.AjusterIndexIncremental(0, M, 0, 2, 1, 1), "Move vers 0 : l'index 0 glisse à 1");
        Cadre.VerifierEgal(2, ComboSyncSim.AjusterIndexIncremental(2, M, 2, 2, 1, 1), "Move sur place : stable");
        // Move multi : le bloc déplacé suit, les autres glissent.
        Cadre.VerifierEgal(0, ComboSyncSim.AjusterIndexIncremental(2, M, 1, 0, 2, 2), "Move multi avant->milieu : 2 -> 0");
        Cadre.VerifierEgal(2, ComboSyncSim.AjusterIndexIncremental(0, M, 2, 0, 2, 2), "Move multi : début du bloc suit");
        Cadre.VerifierEgal(3, ComboSyncSim.AjusterIndexIncremental(1, M, 2, 0, 2, 2), "Move multi : intérieur du bloc suit");
        Cadre.VerifierEgal(3, ComboSyncSim.AjusterIndexIncremental(3, M, 0, 1, 2, 2), "Move multi vers 0 : après le bloc stable");
        Cadre.VerifierEgal(2, ComboSyncSim.AjusterIndexIncremental(0, M, 0, 1, 2, 2), "Move multi vers 0 : l'index 0 glisse après le bloc");
        Cadre.VerifierEgal(-2, ComboSyncSim.AjusterIndexIncremental(2, M, 1, -1, 1, 1), "Move sans ancien index : repli");

        Cadre.VerifierEgal(-2, ComboSyncSim.AjusterIndexIncremental(2, Reset, -1, -1, 0, 0), "Reset : repli");
        Cadre.VerifierEgal(-2, ComboSyncSim.AjusterIndexIncremental(2, A, 0, -1, -1, 0), "Compte hostile : repli");
    }

    public static void Test_Combo_CompteApresChangement()
    {
        var A = System.Collections.Specialized.NotifyCollectionChangedAction.Add;
        var R = System.Collections.Specialized.NotifyCollectionChangedAction.Remove;
        var P = System.Collections.Specialized.NotifyCollectionChangedAction.Replace;
        var M = System.Collections.Specialized.NotifyCollectionChangedAction.Move;
        var Reset = System.Collections.Specialized.NotifyCollectionChangedAction.Reset;

        Cadre.VerifierEgal(7, ComboSyncSim.CompteApresChangement(5, A, 2, 0), "Add : 5+2");
        Cadre.VerifierEgal(-1, ComboSyncSim.CompteApresChangement(5, A, -1, 0), "Add hostile : -1");
        Cadre.VerifierEgal(3, ComboSyncSim.CompteApresChangement(5, R, 0, 2), "Remove : 5-2");
        Cadre.VerifierEgal(-1, ComboSyncSim.CompteApresChangement(5, R, 0, 6), "Remove impossible : -1");
        Cadre.VerifierEgal(6, ComboSyncSim.CompteApresChangement(5, P, 2, 1), "Replace : 5+2-1");
        Cadre.VerifierEgal(5, ComboSyncSim.CompteApresChangement(5, M, 1, 1), "Move : compte stable");
        Cadre.VerifierEgal(-1, ComboSyncSim.CompteApresChangement(5, M, 2, 1), "Move incohérent : -1");
        Cadre.VerifierEgal(-1, ComboSyncSim.CompteApresChangement(5, Reset, 0, 0), "Reset : inconnu");
        Cadre.VerifierEgal(-1, ComboSyncSim.CompteApresChangement(-1, A, 1, 0), "Ancien compte hostile : -1");
    }

    public static void Test_Combo_IncrementalApparitionEtValeur()
    {
        var A = System.Collections.Specialized.NotifyCollectionChangedAction.Add;
        var R = System.Collections.Specialized.NotifyCollectionChangedAction.Remove;
        var P = System.Collections.Specialized.NotifyCollectionChangedAction.Replace;

        // Item absent gardé : un Add sans rapport ne lève rien et ne
        // déplace rien ; l'Add qui l'apporte résout et lève l'événement.
        var reference = new List<object?> { "a", "b" };
        var sim = new ComboSyncSim();
        sim.RemplacerItems(reference);
        sim.OnSelectedItemChangedInternal(null, "zzz");
        Cadre.VerifierEgal(-1, sim.SelectedIndex, "Absent gardé : index -1");
        int evenements = sim.NombreEvenementsSelection;
        reference.Insert(0, "x");
        sim.ChangerCollectionIncrementale(A, Args("x"), null, 0, -1, reference);
        Cadre.VerifierEgal(-1, sim.SelectedIndex, "Add sans rapport : toujours absent");
        Cadre.VerifierEgal(evenements, sim.NombreEvenementsSelection, "Add sans rapport : aucun événement");
        reference.Insert(2, "zzz");
        sim.ChangerCollectionIncrementale(A, Args("zzz"), null, 2, -1, reference);
        Cadre.VerifierEgal(2, sim.SelectedIndex, "Apparition par Add : index 2");
        Cadre.Verifier(sim.NombreEvenementsSelection > evenements, "Apparition par Add : SelectionChanged levé");
        reference.Insert(0, "q");
        sim.ChangerCollectionIncrementale(A, Args("q"), null, 0, -1, reference);
        Cadre.VerifierEgal(3, sim.SelectedIndex, "Add avant après apparition : index suit");

        // Valeur en attente : résolue par la tranche ajoutée.
        // La demande Value ne naît que sur cache vide (pose
        // avant ItemsSource) ; la croissance la laisse en
        // attente tant que la valeur n'apparaît pas.
        var f1 = new Film { Id = 1, Nom = "Rocky" };
        var f2 = new Film { Id = 2, Nom = "Rambo" };
        var f99 = new Film { Id = 99, Nom = "Zorro" };
        var refFilms = new List<object?> { f1, f2 };
        var simV = new ComboSyncSim();
        simV.ChangerSelectedValuePath("Id");
        simV.OnSelectedValueChangedInternal(99);
        Cadre.VerifierEgal("Value", simV.TypeDemandeEnAttente, "Valeur 99 en attente (cache vide)");
        simV.ChangerCollectionIncrementale(A, Args(f1, f2), null, 0, -1, refFilms);
        Cadre.VerifierEgal("Value", simV.TypeDemandeEnAttente, "Croissance sans la valeur : toujours en attente");
        refFilms.Add(new Film { Id = 3, Nom = "Trois" });
        simV.ChangerCollectionIncrementale(A, Args(refFilms[2]), null, 2, -1, refFilms);
        Cadre.VerifierEgal("Value", simV.TypeDemandeEnAttente, "Add sans la valeur : toujours en attente");
        refFilms.Insert(0, f99);
        simV.ChangerCollectionIncrementale(A, Args(f99), null, 0, -1, refFilms);
        Cadre.VerifierEgal(f99, simV.SelectedItem, "Valeur résolue par la tranche ajoutée");
        Cadre.VerifierEgal(0, simV.SelectedIndex, "Valeur résolue : index 0");
        Cadre.VerifierEgal("None", simV.TypeDemandeEnAttente, "Valeur résolue : plus d'attente");

        // Divergence documentée (re-vérification INCC faible) : une
        // propriété de chemin mutée sans changement de collection
        // n'est découverte qu'au prochain balayage complet (Reset),
        // plus au prochain Add — prix du O(tranche), signalé.
        var g1 = new Film { Id = 1, Nom = "Un" };
        var refG = new List<object?> { g1 };
        var simG = new ComboSyncSim();
        simG.ChangerSelectedValuePath("Id");
        simG.OnSelectedValueChangedInternal(50);
        simG.ChangerCollectionIncrementale(A, Args(g1), null, 0, -1, refG);
        Cadre.VerifierEgal("Value", simG.TypeDemandeEnAttente, "Valeur 50 en attente après croissance");
        g1.Id = 50;
        refG.Add(new Film { Id = 2, Nom = "Deux" });
        simG.ChangerCollectionIncrementale(A, Args(refG[1]), null, 1, -1, refG);
        Cadre.VerifierEgal("Value", simG.TypeDemandeEnAttente,
            "Propriété mutée : pas découverte par un Add sans rapport (divergence documentée)");
        simG.ChangerCollection(refG);
        Cadre.VerifierEgal(g1, simG.SelectedItem, "Propriété mutée : découverte au Reset (balayage complet)");

        // Replace qui apporte la valeur en attente (tranche remplacée).
        var refR = new List<object?> { "a", "c" };
        var simR = new ComboSyncSim();
        simR.OnSelectedValueChangedInternal("b");
        simR.ChangerCollectionIncrementale(A, Args("a", "c"), null, 0, -1, refR);
        Cadre.VerifierEgal("Value", simR.TypeDemandeEnAttente, "Valeur b en attente après croissance");
        refR[1] = "b";
        simR.ChangerCollectionIncrementale(P, Args("b"), Args("c"), 1, 1, refR);
        Cadre.VerifierEgal("b", simR.SelectedItem, "Replace apporte la valeur : résolue");
        Cadre.VerifierEgal(1, simR.SelectedIndex, "Replace apporte la valeur : index 1");

        // Retraits successifs avant la sélection : l'index suit.
        var refS = new List<object?> { "a", "b", "c" };
        var simS = new ComboSyncSim();
        simS.RemplacerItems(refS);
        simS.OnSelectedIndexChangedInternal(2);
        refS.RemoveAt(0);
        simS.ChangerCollectionIncrementale(R, null, Args("a"), -1, 0, refS);
        Cadre.VerifierEgal(1, simS.SelectedIndex, "Remove avant : index 1");
        refS.RemoveAt(0);
        simS.ChangerCollectionIncrementale(R, null, Args("b"), -1, 0, refS);
        Cadre.VerifierEgal(0, simS.SelectedIndex, "Remove avant : index 0");
        refS.RemoveAt(0);
        simS.ChangerCollectionIncrementale(R, null, Args("c"), -1, 0, refS);
        Cadre.VerifierEgal(-1, simS.SelectedIndex, "Remove de la sélection : effacée");
        Cadre.VerifierEgal(null, simS.SelectedItem, "Remove de la sélection : item null");
    }

    public static void Test_Combo_IncrementalMemeReference()
    {
        // Même référence en doublon : le chemin incrémental vivant
        // suit l'identité d'occurrence (parité du Selector natif,
        // qui ajuste l'index sur Add/Remove) ; le remplacement
        // (Reset) ne peut pas connaître l'identité et préserve le
        // rang. Les deux sémantiques sont voulues et prouvées ici.
        var A = System.Collections.Specialized.NotifyCollectionChangedAction.Add;
        string x = "x";
        var reference = new List<object?> { x, x };
        var sim = new ComboSyncSim();
        sim.RemplacerItems(reference);
        sim.OnSelectedIndexChangedInternal(1);
        reference.Insert(0, x);
        sim.ChangerCollectionIncrementale(A, Args(x), null, 0, -1, reference);
        Cadre.VerifierEgal(2, sim.SelectedIndex,
            "Même référence insérée avant : l'index suit l'occurrence (identité, parité native)");

        var temoin = new ComboSyncSim();
        temoin.RemplacerItems(new List<object?> { x, x });
        temoin.OnSelectedIndexChangedInternal(1);
        temoin.ChangerCollection(new List<object?> { x, x, x });
        Cadre.VerifierEgal(1, temoin.SelectedIndex,
            "Remplacement (Reset) : rang préservé (insertion même référence avant/après indiscernable au remplacement)");

        // Insertion d'une référence DISTINCTE égale avant
        // l'occurrence : le remplacement retrouve
        // l'occurrence par rang de référence (le compte de
        // références est préservé, l'insertion est
        // distinguable).
        var temoinDistinct = new ComboSyncSim();
        temoinDistinct.RemplacerItems(new List<object?> { x, x });
        temoinDistinct.OnSelectedIndexChangedInternal(1);
        temoinDistinct.ChangerCollection(new List<object?> { new string('x', 1), x, x });
        Cadre.VerifierEgal(2, temoinDistinct.SelectedIndex,
            "Remplacement après insertion distincte : occurrence retrouvée par rang de référence");

        // Retrait d'une même référence avant l'occurrence
        // choisie : le vivant suit l'identité (delta), le
        // remplacement ne peut pas savoir quelle occurrence
        // a disparu (compte de références en baisse) et
        // retombe sur la première égale — divergence
        // documentée, perte d'information du remplacement.
        var refRetrait = new List<object?> { x, x, x };
        var simRetrait = new ComboSyncSim();
        simRetrait.RemplacerItems(refRetrait);
        simRetrait.OnSelectedIndexChangedInternal(2);
        refRetrait.RemoveAt(0);
        simRetrait.ChangerCollectionIncrementale(
            System.Collections.Specialized.NotifyCollectionChangedAction.Remove,
            null, Args(x), -1, 0, refRetrait);
        Cadre.VerifierEgal(1, simRetrait.SelectedIndex,
            "Retrait même référence avant : l'index suit l'occurrence (identité vivante)");
        var temoinRetrait = new ComboSyncSim();
        temoinRetrait.RemplacerItems(new List<object?> { x, x, x });
        temoinRetrait.OnSelectedIndexChangedInternal(2);
        temoinRetrait.ChangerCollection(new List<object?> { x, x });
        Cadre.VerifierEgal(0, temoinRetrait.SelectedIndex,
            "Remplacement après retrait même référence : première égale (occurrence disparue inconnaissable)");
    }

    // IList hostile : Count énorme, indexeur qui rend des items.
    private sealed class ListeEnorme : System.Collections.IList
    {
        public int Count => int.MaxValue;
        public object? this[int index] { get => "item-" + index; set => throw new NotSupportedException(); }
        public bool IsFixedSize => true;
        public bool IsReadOnly => true;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        public int Add(object? value) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(object? value) => false;
        public void CopyTo(Array array, int index) => throw new NotSupportedException();
        public System.Collections.IEnumerator GetEnumerator() => throw new NotSupportedException();
        public int IndexOf(object? value) => -1;
        public void Insert(int index, object? value) => throw new NotSupportedException();
        public void Remove(object? value) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
    }

    // IList hostile VAL-57 : Count croît à chaque lecture
    // (3, 4, 5…), énumérateur honnête (3 items), indexeur
    // généreux. La matérialisation doit rendre 3 à chaque
    // appel (cohérence sur le premier Count lu).
    private sealed class ListeCountCroissant : System.Collections.IList
    {
        private int _lectures;
        public int Count => 3 + _lectures++;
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
            => new List<object?> { "item-0", "item-1", "item-2" }.GetEnumerator();
        public int IndexOf(object? value) => -1;
        public void Insert(int index, object? value) => throw new NotSupportedException();
        public void Remove(object? value) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
    }

    private sealed class SourceInfinie : System.Collections.IEnumerable
    {
        public System.Collections.IEnumerator GetEnumerator()
        {
            int i = 0;
            while (true) yield return "infini-" + i++;
        }
    }

    // Re-vérification cycle de vie/hostiles 2026-12-06 :
    // MaterializeItems n'avait aucun plafond — une IList à
    // Count énorme ou un énumérateur infini gelait le thread
    // UI (le try/catch n'attrape ni le gel ni l'OOM). Plafond
    // 100 000 (miroir SuggestionFilterHelper) : la
    // matérialisation se termine et la sélection reste
    // cohérente sur les items bornés.
    public static void Test_Combo_MaterialisationPlafond()
    {
        Cadre.VerifierEgal(100_000, ComboSyncSim.MaxItemsMaterialises, "Plafond de matérialisation 100 000");

        var simEnorme = new ComboSyncSim();
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        simEnorme.ChangerCollection(new ListeEnorme());
        chrono.Stop();
        Cadre.Verifier(chrono.ElapsedMilliseconds < 10000,
            $"Source IList Count=int.MaxValue : matérialisation bornée ({chrono.ElapsedMilliseconds} ms)");
        simEnorme.OnSelectedIndexChangedInternal(99999);
        Cadre.VerifierEgal("item-99999", simEnorme.SelectedItem,
            "Source énorme : dernier item borné sélectionnable");
        simEnorme.OnSelectedIndexChangedInternal(100000);
        Cadre.VerifierEgal(-1, simEnorme.SelectedIndex,
            "Source énorme : index au-delà du plafond = aucune sélection (parité native, pas de clamp)");

        var simInfinie = new ComboSyncSim();
        chrono.Restart();
        simInfinie.ChangerCollection(new SourceInfinie());
        chrono.Stop();
        Cadre.Verifier(chrono.ElapsedMilliseconds < 10000,
            $"Source énumérateur infini : matérialisation bornée ({chrono.ElapsedMilliseconds} ms)");
        simInfinie.OnSelectedIndexChangedInternal(0);
        Cadre.VerifierEgal("infini-0", simInfinie.SelectedItem,
            "Source infinie : premier item sélectionnable après bornage");
    }

    // VAL-57 (2026-12-06) : trois matérialisations de la même
    // source à Count croissant rendent toutes 3 items — avant,
    // l'indexeur suivait le Count du moment (3, 4, 5).
    public static void Test_Combo_MaterialisationCountHostile()
    {
        var source = new ListeCountCroissant();
        for (int appel = 1; appel <= 3; appel++)
        {
            var sim = new ComboSyncSim();
            sim.ChangerCollection(source);
            sim.OnSelectedIndexChangedInternal(2);
            Cadre.VerifierEgal("item-2", sim.SelectedItem,
                $"Count hostile appel {appel} : 3 items matérialisés (dernier sélectionnable)");
            sim.OnSelectedIndexChangedInternal(3);
            Cadre.VerifierEgal(-1, sim.SelectedIndex,
                $"Count hostile appel {appel} : index 3 absent (pas de 4e item inventé)");
        }
    }
}
