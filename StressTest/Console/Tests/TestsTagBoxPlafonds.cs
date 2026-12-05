using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// TagBoxCustom — plafonds de sécurité (v59, lot 2C, rapport
/// sécurité §2.8) : longueur de tag 1024, 1000 ajouts et 10000
/// morceaux par lot, total 5000, doublons en O(1) par miroir
/// (même sémantique ordinale qu'avant), découpage paresseux
/// équivalent à Split, texte de pastille plafonné.
/// </summary>
public static class TestsTagBoxPlafonds
{
    public static void Test_TagBox_LongueurMaxTag()
    {
        var t = new TagBoxSim();
        string max = new string('x', 1024);
        Cadre.Verifier(t.TryAddTag(max), "Tag de 1024 caractères accepté (frontière)");
        Cadre.Verifier(!t.TryAddTag(new string('y', 1025)), "Tag de 1025 caractères refusé");
        Cadre.VerifierEgal(1, t.Tags!.Count, "Le tag trop long n'est pas entré (refusé, pas tronqué)");
        Cadre.Verifier(t.TryAddTag("  " + new string('z', 1024) + "  "),
            "1024 caractères après Trim : accepté (la longueur se mesure après rognage)");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag(null), "NormaliserTag(null) -> null");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag("   "), "NormaliserTag(espaces) -> null");
        Cadre.VerifierEgal("WPF", TagBoxSim.NormaliserTag("  WPF  "), "NormaliserTag rogne");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag(new string('a', 5000)),
            "NormaliserTag(5000 caractères) -> null");
        // Audit v59 : séparateurs et caractères hostiles refusés.
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag("a,b"), "NormaliserTag(virgule embarquée) -> null (audit v59)");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag("a;b"), "NormaliserTag(point-virgule embarqué) -> null (audit v59)");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag("a\u0007b"), "NormaliserTag(contrôle C0) -> null (audit v59)");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag("a\u0085b"), "NormaliserTag(contrôle C1) -> null (audit v59)");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag("a\u202Eb"), "NormaliserTag(bidi U+202E) -> null (audit v59)");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag("a\u2066b"), "NormaliserTag(bidi U+2066) -> null (audit v59)");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag("a\uD800b"), "NormaliserTag(substitution orpheline haute) -> null (audit v59)");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag("a\uDC00b"), "NormaliserTag(substitution orpheline basse) -> null (audit v59)");
        Cadre.VerifierEgal("a\uD83C\uDF89b", TagBoxSim.NormaliserTag("a\uD83C\uDF89b"), "NormaliserTag(paire valide) -> inchangé (audit v59)");
        Cadre.VerifierEgal("a b", TagBoxSim.NormaliserTag("a b"), "NormaliserTag(espace intérieur) -> inchangé");
    }

    public static void Test_TagBox_PlafondParLot()
    {
        var t = new TagBoxSim();
        string lot = string.Join(",", Enumerable.Range(0, 5000).Select(i => "tag" + i));
        Cadre.VerifierEgal(1000, t.AddTagsFromText(lot),
            "Collage de 5000 tags distincts : 1000 ajouts (plafond par lot)");
        Cadre.VerifierEgal(1000, t.Tags!.Count, "1000 tags après le premier lot");
        string lot2 = string.Join(",", Enumerable.Range(5000, 5000).Select(i => "tag" + i));
        Cadre.VerifierEgal(1000, t.AddTagsFromText(lot2),
            "Deuxième collage : 1000 ajouts de plus (le plafond est par lot, pas global)");
        Cadre.VerifierEgal(2000, t.Tags.Count, "2000 tags après deux lots");
    }

    public static void Test_TagBox_PlafondMorceaux()
    {
        // 10000 morceaux examinés au plus : le morceau 10001 n'est
        // même pas regardé, même s'il serait un nouveau tag.
        var t = new TagBoxSim();
        string texte = string.Join(",", Enumerable.Repeat("a", 10000)) + ",b";
        Cadre.VerifierEgal(1, t.AddTagsFromText(texte),
            "10000 morceaux « a » puis « b » : seul « a » entre (b est le morceau 10001, ignoré)");
        Cadre.VerifierEgal("a", string.Join("|", t.Tags!), "Tags = [a]");
        var t2 = new TagBoxSim();
        string texte2 = string.Join(",", Enumerable.Repeat("a", 9999)) + ",b";
        Cadre.VerifierEgal(2, t2.AddTagsFromText(texte2),
            "9999 morceaux « a » puis « b » (morceau 10000) : a et b entrent");
        Cadre.VerifierEgal("a|b", string.Join("|", t2.Tags!), "Tags = [a, b]");
    }

    public static void Test_TagBox_PlafondTotal()
    {
        Cadre.VerifierEgal(5000, TagBoxSim.LimiteEffectiveTags(0), "MaxTags 0 (illimité) -> plafond 5000");
        Cadre.VerifierEgal(5000, TagBoxSim.LimiteEffectiveTags(-3), "MaxTags négatif -> plafond 5000");
        Cadre.VerifierEgal(2, TagBoxSim.LimiteEffectiveTags(2), "MaxTags 2 -> 2");
        Cadre.VerifierEgal(5000, TagBoxSim.LimiteEffectiveTags(5000), "MaxTags 5000 -> 5000");
        Cadre.VerifierEgal(5000, TagBoxSim.LimiteEffectiveTags(5001), "MaxTags 5001 -> plafonné à 5000");
        Cadre.VerifierEgal(5000, TagBoxSim.LimiteEffectiveTags(int.MaxValue), "MaxTags int.MaxValue -> 5000");

        var t = new TagBoxSim { MaxTags = 0 };
        for (int lot = 0; lot < 6; lot++)
        {
            t.AddTagsFromText(string.Join(",", Enumerable.Range(lot * 1000, 1000).Select(i => "t" + i)));
        }
        Cadre.VerifierEgal(5000, t.Tags!.Count,
            "6 lots de 1000 avec MaxTags illimité : arrêt à 5000 (plafond total)");
        Cadre.Verifier(!t.TryAddTag("encore"), "TryAddTag au plafond total : refusé");
        var t2 = new TagBoxSim { MaxTags = 10000 };
        for (int lot = 0; lot < 6; lot++)
        {
            t2.AddTagsFromText(string.Join(",", Enumerable.Range(lot * 1000, 1000).Select(i => "t" + i)));
        }
        Cadre.VerifierEgal(5000, t2.Tags!.Count, "MaxTags 10000 : la limite effective reste 5000");
    }

    public static void Test_TagBox_MiroirDoublonsDirects()
    {
        // Ajouts directs dans la collection (contournent TryAddTag) :
        // le miroir se resynchronise et les comptes tolèrent les
        // doublons présents.
        var t = new TagBoxSim();
        t.Tags!.Add("x");
        t.Tags.Add("x");
        Cadre.Verifier(!t.TryAddTag("x"), "« x » présent 2 fois en direct : TryAddTag refuse");
        Cadre.Verifier(t.RemoveTag("x"), "RemoveTag retire une copie");
        Cadre.Verifier(!t.TryAddTag("x"), "Une copie de « x » reste : toujours refusé (comptes du miroir)");
        Cadre.Verifier(t.RemoveTag("x"), "RemoveTag retire la dernière copie");
        Cadre.Verifier(t.TryAddTag("x"), "« x » absent : accepté de nouveau");

        var casse = new TagBoxSim();
        casse.Tags!.Add("C#");
        Cadre.Verifier(!casse.TryAddTag("C#"), "Doublon exact refusé (miroir ordinal)");
        Cadre.Verifier(casse.TryAddTag("c#"), "« c# » accepté : casse distincte (sémantique inchangée)");

        var avecNull = new TagBoxSim();
        avecNull.Tags!.Add(null!);
        Cadre.Verifier(avecNull.TryAddTag("y"), "null direct dans Tags : TryAddTag fonctionne");
        Cadre.Verifier(!avecNull.TryAddTag("y"), "Doublon refusé malgré le null (miroir cohérent)");

        var remplace = new TagBoxSim();
        remplace.TryAddTag("ancien");
        remplace.Tags = new List<string> { "m", "n" };
        Cadre.Verifier(!remplace.TryAddTag("m"), "Collection remplacée : « m » vu présent (resync)");
        Cadre.Verifier(remplace.TryAddTag("ancien"), "« ancien » n'est plus là : accepté");
        remplace.Tags.Clear();
        Cadre.Verifier(remplace.TryAddTag("m"), "Après Clear direct : « m » accepté de nouveau");
    }

    public static void Test_TagBox_DecouperEquivalenceSplit()
    {
        char[] seps = { ',', ';', '\t', '\r', '\n' };
        var rnd = new Random(71);
        string alphabet = "ab,;\t\r\n ";
        for (int i = 0; i < 2000; i++)
        {
            string s = string.Concat(Enumerable.Range(0, rnd.Next(0, 40))
                .Select(_ => alphabet[rnd.Next(alphabet.Length)]));
            var attendu = s.Split(seps);
            var obtenu = TagBoxSim.DecouperEnMorceaux(s, int.MaxValue).ToList();
            Cadre.Verifier(attendu.SequenceEqual(obtenu),
                $"Fuzz #{i} [{s.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t")}] : " +
                $"Split donne {attendu.Length} morceaux, DecouperEnMorceaux {obtenu.Count}");
            var tronque = TagBoxSim.DecouperEnMorceaux(s, 3).ToList();
            Cadre.Verifier(attendu.Take(3).SequenceEqual(tronque),
                $"Fuzz #{i} : plafond 3 morceaux = 3 premiers de Split");
        }
        Cadre.VerifierEgal(0, TagBoxSim.DecouperEnMorceaux("a,b,c", 0).Count(), "Plafond 0 : aucun morceau");
        Cadre.VerifierEgal("a|b||c|d|e",
            string.Join("|", TagBoxSim.DecouperEnMorceaux("a\tb\r\nc;d,e", 100)),
            "Collage Excel mélangé : morceaux de Split (\\r\\n = deux séparateurs, morceau vide entre b et c)");
        var excel = new TagBoxSim();
        Cadre.VerifierEgal(5, excel.AddTagsFromText("a\tb\r\nc;d,e"),
            "Collage Excel mélangé : 5 tags (le morceau vide est ignoré)");
        Cadre.VerifierEgal("a|b|c|d|e", string.Join("|", excel.Tags!), "Tags Excel dans l'ordre");
    }

    public static void Test_TagBox_TextePastille()
    {
        Cadre.VerifierEgal("", TagBoxSim.TextePastille(null), "null -> texte vide");
        Cadre.VerifierEgal("abc", TagBoxSim.TextePastille("abc"), "Tag court inchangé");
        string max = new string('x', 1024);
        Cadre.VerifierEgal(max, TagBoxSim.TextePastille(max), "1024 caractères inchangés");
        Cadre.VerifierEgal("a\uFFFDb", TagBoxSim.TextePastille("a\u202Eb"), "TextePastille bidi -> � (audit v59)");
        Cadre.VerifierEgal("a\uFFFDb", TagBoxSim.TextePastille("a\u0007b"), "TextePastille contrôle -> � (audit v59)");
        Cadre.VerifierEgal("a\uFFFDb", TagBoxSim.TextePastille("a\uD800b"), "TextePastille substitution orpheline -> � (audit v59)");
        string paireBord = new string('x', 1023) + "\uD83C\uDF89";
        Cadre.VerifierEgal(1024, TagBoxSim.TextePastille(paireBord).Length,
            "TextePastille coupe sans casser la paire (1023 + …) (audit v59)");
        string affiche = TagBoxSim.TextePastille(new string('x', 1025));
        Cadre.VerifierEgal(1025, affiche.Length, "1025 caractères : affichés 1024 + « … »");
        Cadre.Verifier(affiche.EndsWith("…"), "Le texte tronqué finit par « … »");
        Cadre.VerifierEgal(1025, TagBoxSim.TextePastille(new string('x', 500000)).Length,
            "Tag de 500000 caractères : affichage borné à 1025");
    }

    public static void Test_TagBox_CollageMassifPerf()
    {
        var t = new TagBoxSim();
        string massif = string.Join(",", Enumerable.Range(0, 50000).Select(i => "tag" + i));
        var (ajoutes, duree) = Cadre.Chronometrer(() => t.AddTagsFromText(massif));
        Cadre.VerifierEgal(1000, ajoutes, "Collage de 50000 tags : 1000 ajouts (plafond)");
        Cadre.Verifier(duree < 2000,
            $"Collage de 50000 tags : attendu < 2000 ms (miroir O(1), balayage borné), obtenu {duree} ms " +
            "(avant : comparaisons quadratiques sur 50000 tags)");

        var t2 = new TagBoxSim();
        string doublons = string.Join(",", Enumerable.Repeat("a", 50000));
        var (ajoutes2, duree2) = Cadre.Chronometrer(() => t2.AddTagsFromText(doublons));
        Cadre.VerifierEgal(1, ajoutes2, "50000 copies de « a » : 1 ajout");
        Cadre.Verifier(duree2 < 2000, $"50000 doublons : attendu < 2000 ms, obtenu {duree2} ms");
    }
}
