using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// DataHelper : format "nom=valeur;nom=valeur" (ParseData /
/// SerializeData / Get / Set / Remove). Clés insensibles à la casse,
/// coupe sur le premier « = », espaces rognés à la lecture.
/// </summary>
public static class TestsDataHelper
{
    public static void Test_Data_ParseCasLimites()
    {
        Cadre.VerifierEgal(0, DataHelperExtrait.ParseData("=x").Count, "\"=x\" : clé vide ignorée");
        Cadre.VerifierEgal("", DataHelperExtrait.ParseData("k")["k"], "\"k\" sans « = » : valeur vide (documenté)");
        Cadre.VerifierEgal("=v", DataHelperExtrait.ParseData("k==v")["k"], "\"k==v\" : coupe sur le premier « = »");
        Cadre.VerifierEgal(0, DataHelperExtrait.ParseData(";;").Count, "\";;\" : morceaux vides ignorés");
        Cadre.VerifierEgal("v", DataHelperExtrait.ParseData(" k = v ")["k"], "\" k = v \" : espaces rognés");
        Cadre.VerifierEgal(0, DataHelperExtrait.ParseData("").Count, "Chaîne vide");
        Cadre.VerifierEgal(0, DataHelperExtrait.ParseData(null).Count, "null");
        var doublon = DataHelperExtrait.ParseData("a=1;A=2");
        Cadre.VerifierEgal(1, doublon.Count, "\"a=1;A=2\" : une seule clé (casse ignorée)");
        Cadre.VerifierEgal("2", doublon["A"], "\"a=1;A=2\" : le dernier gagne");
    }

    public static void Test_Data_AllerRetourSetGet()
    {
        string? data = DataHelperExtrait.SetDataValue(null, "Groupe", "menu");
        Cadre.VerifierEgal("menu", DataHelperExtrait.GetDataValue(data, "groupe"), "Get insensible à la casse");
        Cadre.VerifierEgal("menu", DataHelperExtrait.GetDataValue(data, " GROUPE "), "Get rogne le nom");
        data = DataHelperExtrait.SetDataValue(data, "priorite", "1");
        data = DataHelperExtrait.SetDataValue(data, "GROUPE", "admin");
        Cadre.VerifierEgal("admin", DataHelperExtrait.GetDataValue(data, "groupe"), "Set écrase (casse ignorée)");
        Cadre.VerifierEgal("1", DataHelperExtrait.GetDataValue(data, "priorite"), "Les autres paires sont gardées");
        Cadre.Verifier(DataHelperExtrait.HasDataValue(data, "Priorite"), "HasDataValue insensible à la casse");
        Cadre.Verifier(DataHelperExtrait.RemoveDataValue(data, "groupe", out string? apres),
            "RemoveDataValue existant -> vrai");
        Cadre.VerifierEgal(null, DataHelperExtrait.GetDataValue(apres, "groupe"), "Après Remove : absent");
        Cadre.Verifier(!DataHelperExtrait.RemoveDataValue(apres, "groupe", out string? inchange),
            "RemoveDataValue absent -> faux");
        Cadre.VerifierEgal(apres, inchange, "Remove absent : data inchangée");
        Cadre.Verifier(DataHelperExtrait.RemoveDataValue(apres, "priorite", out string? vide),
            "Remove de la dernière clé -> vrai");
        Cadre.VerifierEgal(null, vide, "Dernière clé retirée : data null (SerializeData vide)");
        Cadre.VerifierEgal(data, DataHelperExtrait.SetDataValue(data, "  ", "x"),
            "SetDataValue nom vide : rien ne change");
        Cadre.VerifierEgal("", DataHelperExtrait.GetDataValue(
            DataHelperExtrait.SetDataValue(null, "k", null), "k"), "SetDataValue valeur null -> \"\"");
    }

    public static void Test_Data_ValeurPointVirguleCorrompue()
    {
        string? data = DataHelperExtrait.SetDataValue(null, "k", "a;b");
        string? relu = DataHelperExtrait.GetDataValue(data, "k");
        Cadre.VerifierEgal("a;b", relu,
            $"Aller-retour Set->Get valeur \"a;b\" : data sérialisée=[{data}], " +
            $"clé parasite \"b\" présente={DataHelperExtrait.HasDataValue(data, "b")} (aucun échappement dans le format)");
    }

    public static void Test_Data_CleEgalCorrompue()
    {
        string? data = DataHelperExtrait.SetDataValue(null, "a=b", "1");
        string? relu = DataHelperExtrait.GetDataValue(data, "a=b");
        Cadre.Verifier(relu == "1",
            $"Aller-retour Set->Get clé \"a=b\" : attendu \"1\", obtenu {(relu == null ? "null" : "\"" + relu + "\"")} " +
            $"(data sérialisée=[{data}], relu comme a=\"{DataHelperExtrait.GetDataValue(data, "a")}\")");
    }

    public static void Test_Data_ValeurEspacesRognes()
    {
        string? data = DataHelperExtrait.SetDataValue(null, "k", " v ");
        Cadre.VerifierEgal(" v ", DataHelperExtrait.GetDataValue(data, "k"),
            $"Aller-retour Set->Get valeur \" v \" : data sérialisée=[{data}] (ParseData rogne les valeurs)");
    }

    public static void Test_Data_EchappementAllerRetour()
    {
        // v57 (C7/C16/C27) : les séparateurs, retours et espaces de
        // bord survivent à l'aller-retour Set -> Get.
        (string cle, string valeur)[] cas =
        {
            ("k", "a;b"), ("k", "a=b"), ("k", "x;admin=oui"),
            ("k", "C:\\path"), ("k", "ligne1\nligne2"), ("k", "\ttab"),
            ("k", " v "), ("k", "  "), ("k", "a\\;b"), ("k", "\\s"),
            ("a;b", "1"), ("a=b", "2"), ("=", "3"), (";", "4"),
            ("genre", "Drame; comédie"),
        };
        foreach (var (cle, valeur) in cas)
        {
            string? data = DataHelperExtrait.SetDataValue(null, cle, valeur);
            Cadre.VerifierEgal(valeur, DataHelperExtrait.GetDataValue(data, cle),
                $"Aller-retour clé=[{cle}] valeur=[{valeur}] : data sérialisée=[{data}]");
            Cadre.VerifierEgal(1, DataHelperExtrait.ParseData(data).Count,
                $"Clé=[{cle}] valeur=[{valeur}] : exactement une paire relue (aucune clé parasite)");
        }
        // Injection : la valeur ne doit pas créer de clé « admin ».
        string? injection = DataHelperExtrait.SetDataValue(null, "k", "x;admin=oui");
        Cadre.VerifierEgal(null, DataHelperExtrait.GetDataValue(injection, "admin"),
            $"Valeur « x;admin=oui » : aucune clé admin injectée (data=[{injection}])");
        // La forme sérialisée porte les échappements attendus.
        string? ser = DataHelperExtrait.SetDataValue(null, "k", "a;b=c");
        Cadre.Verifier(ser != null && ser.Contains("\\;") && ser.Contains("\\="),
            $"Sérialisation de « a;b=c » : échappements \\; et \\= attendus, obtenu [{ser}]");
        string? serEspaces = DataHelperExtrait.SetDataValue(null, "k", " v ");
        Cadre.Verifier(serEspaces != null && serEspaces.Contains("\\s"),
            $"Sérialisation de «  v  » : espaces de bord en \\s attendus, obtenu [{serEspaces}]");
        // Espaces internes : littéraux, pas d'échappement inutile.
        Cadre.VerifierEgal("k=a b", DataHelperExtrait.SetDataValue(null, "k", "a b"),
            "Espace interne : sérialisé littéral « k=a b »");
    }

    public static void Test_Data_Retrocompatibilite()
    {
        // Anciennes chaînes (écrites avant la v57, sans échappement
        // ou avec un antislash littéral) : relues pareil quand
        // aucune séquence reconnue n'est présente.
        Cadre.VerifierEgal("a\\path", DataHelperExtrait.ParseData("k=a\\path")["k"],
            "« k=a\\path » : antislash non reconnu gardé littéral");
        Cadre.VerifierEgal("C:\temp\\x", DataHelperExtrait.ParseData("k=C:\\temp\\x")["k"],
            "Chemin Windows ancien : \\t de « \\temp » est reconnu comme tabulation (séquence reconnue, documenté) ; \\x reste littéral");
        Cadre.VerifierEgal("1", DataHelperExtrait.ParseData("a=1;b=2")["a"], "Ancien format « a=1;b=2 » : a");
        Cadre.VerifierEgal("2", DataHelperExtrait.ParseData("a=1;b=2")["b"], "Ancien format « a=1;b=2 » : b");
        Cadre.VerifierEgal("=v", DataHelperExtrait.ParseData("k==v")["k"], "« k==v » : coupe sur le premier « = »");
        Cadre.VerifierEgal("v", DataHelperExtrait.ParseData("k = v")["k"],
            "« k = v » : espaces de mise en forme rognés à la lecture");
        Cadre.VerifierEgal("a b", DataHelperExtrait.ParseData("k=a b")["k"], "Espace interne ancien : gardé");
        // Une séquence reconnue dans une ancienne chaîne se décode :
        // c'est le prix documenté de l'échappement (les données
        // écrites par SetDataValue sont toujours échappées).
        Cadre.VerifierEgal("a\nb", DataHelperExtrait.ParseData("k=a\\nb")["k"],
            "« k=a\\nb » : \\n reconnu -> vrai retour de ligne (documenté)");
        Cadre.VerifierEgal("é", DataHelperExtrait.ParseData("k=\\u00E9")["k"],
            "« k=\\u00E9 » : \\uXXXX décodé");
        Cadre.VerifierEgal("\\u00ZZ", DataHelperExtrait.ParseData("k=\\u00ZZ")["k"],
            "« k=\\u00ZZ » : hex invalide -> antislash littéral");
    }

    public static void Test_Data_FuzzAllerRetourEchappe()
    {
        // Aller-retour Set -> Get sur valeurs/clés hostiles seedées.
        foreach (string valeur in Cadre.FuzzChaines(97, 3000, 30, "ab\\;= \n\té"))
        {
            string? data = DataHelperExtrait.SetDataValue(null, "k", valeur);
            Cadre.VerifierEgal(valeur, DataHelperExtrait.GetDataValue(data, "k"),
                $"Fuzz valeur=[{valeur}] : data=[{data}]");
        }
        foreach (string cle in Cadre.FuzzChaines(98, 3000, 12, "ab\\;="))
        {
            if (cle.Trim().Length == 0) continue;
            string? data = DataHelperExtrait.SetDataValue(null, cle, "v");
            Cadre.VerifierEgal("v", DataHelperExtrait.GetDataValue(data, cle),
                $"Fuzz clé=[{cle}] : data=[{data}]");
            Cadre.VerifierEgal(1, DataHelperExtrait.ParseData(data).Count,
                $"Fuzz clé=[{cle}] : exactement une paire (data=[{data}])");
        }
    }

    public static void Test_Data_FuzzIdempotence()
    {
        foreach (string s in Cadre.FuzzChaines(9, 5000, 40, "abAB=; "))
        {
            var d1 = DataHelperExtrait.ParseData(s);
            string? ser = DataHelperExtrait.SerializeData(d1);
            var d2 = DataHelperExtrait.ParseData(ser);
            Cadre.Verifier(d1.Count == d2.Count &&
                           d1.All(kv => d2.TryGetValue(kv.Key, out string? v2) && v2 == kv.Value),
                $"Idempotence Parse->Serialize->Parse pour s=[{s}] sérialisée=[{ser}]");
        }
        var rnd = new Random(41);
        for (int i = 0; i < 2000; i++)
        {
            var dico = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int nb = rnd.Next(0, 8);
            for (int j = 0; j < nb; j++)
                dico["cle" + rnd.Next(0, 20)] = "val" + rnd.Next(0, 100);
            string? ser = DataHelperExtrait.SerializeData(dico);
            var relu = DataHelperExtrait.ParseData(ser);
            Cadre.Verifier(dico.Count == relu.Count &&
                           dico.All(kv => relu.TryGetValue(kv.Key, out string? v2) && v2 == kv.Value),
                $"Aller-retour dictionnaire sûr #{i} : sérialisée=[{ser}]");
        }
    }

    public static void Test_Data_ClesChangees()
    {
        Cadre.VerifierEgal("b", string.Join(",", DataHelperExtrait.ClesChangees("a=1", "a=1;b=2")),
            "Ajout de b : une clé changée");
        Cadre.VerifierEgal(0, DataHelperExtrait.ClesChangees("a=1", "A=1").Count,
            "Changement de casse de clé seul : aucun changement (pas d'événement)");
        Cadre.VerifierEgal(0, DataHelperExtrait.ClesChangees("a=1;b=2", "b=2;a=1").Count,
            "Réordonnancement : aucun changement");
        Cadre.VerifierEgal("a", string.Join(",", DataHelperExtrait.ClesChangees("a=x", "a=X")),
            "Valeur sensible à la casse : x -> X est un changement");
        Cadre.VerifierEgal(2, DataHelperExtrait.ClesChangees("a=1", "b=2").Count,
            "Remplacement complet : 2 clés (événement global)");
        Cadre.VerifierEgal("a", string.Join(",", DataHelperExtrait.ClesChangees("a=1", "")),
            "Retrait de a");
    }

    public static void Test_Data_GeantPerf()
    {
        string geant = string.Join(";", Enumerable.Range(0, 100000).Select(i => $"cle{i}=val{i}"));
        var (dico, dureeParse) = Cadre.Chronometrer(() => DataHelperExtrait.ParseData(geant));
        Cadre.VerifierEgal(100000, dico.Count, "Parse de 100000 paires");
        Cadre.Verifier(dureeParse < 2000, $"ParseData 100000 paires : attendu < 2000 ms, obtenu {dureeParse} ms");
        var (apres, dureeSet) = Cadre.Chronometrer(() => DataHelperExtrait.SetDataValue(geant, "nouvelle", "x"));
        Cadre.VerifierEgal("x", DataHelperExtrait.GetDataValue(apres, "nouvelle"), "Set sur 100000 paires");
        Cadre.Verifier(dureeSet < 2000, $"SetDataValue sur 100000 paires : attendu < 2000 ms, obtenu {dureeSet} ms");
    }
}
