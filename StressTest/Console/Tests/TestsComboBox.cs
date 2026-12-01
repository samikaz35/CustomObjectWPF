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
}
