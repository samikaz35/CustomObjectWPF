using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Lot 3B v59 — durcissements NumericUpDownCustom / TagBoxCustom :
/// plafond de saisie du champ nombre (256 caractères, garde de
/// CommitText), assainissement des composantes de CornerRadius
/// (miroir TagBox, RA5.8), plafond du texte d'aide TagBox (256),
/// bornage avant split au collage TagBox (candidat virtuel,
/// sémantique du lot 2C prouvée par équivalence).
/// Les affixes Prefix/Suffix réutilisent PlafonnerFormat (déjà
/// prouvé par TestsNumericFormatPlafond) : leur câblage en
/// coercition est prouvé par le scénario TPL-08 du harnais.
/// </summary>
public static class TestsLot3B
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ----------------------------------------------------------
    // Numeric : saisie bornée à 256 caractères (CommitText)
    // ----------------------------------------------------------

    public static void Test_Numeric_SaisiePlafond()
    {
        Cadre.VerifierEgal(256, NumericExtrait.LongueurMaxSaisie, "Plafond de saisie (aligné Format)");

        // Saisie légitime : inchangée par le garde.
        Cadre.Verifier(NumericExtrait.EssayerCommit("42.5", Inv, out double v1), "« 42.5 » acceptée");
        Cadre.VerifierEgal(42.5, v1, "« 42.5 » parsée");
        Cadre.Verifier(NumericExtrait.EssayerCommit("1e308", Inv, out double v2), "« 1e308 » acceptée");
        Cadre.VerifierEgal(1e308, v2, "« 1e308 » parsée");

        // Frontière : exactement 256 caractères -> le parse a lieu
        // (256 chiffres « 9 » ≈ 1e256, fini : acceptée, comme
        // avant le garde ; le garde ne change pas le verdict).
        string frontiere = new string('9', 256);
        Cadre.Verifier(NumericExtrait.EssayerCommit(frontiere, Inv, out double vFrontiere),
            "256 chiffres : parsée (frontière incluse)");
        Cadre.Verifier(double.IsFinite(vFrontiere) && vFrontiere > 1e255,
            "256 chiffres : valeur finie ≈ 1e256");

        // 256 caractères valides : zéros de tête + chiffre -> parsée.
        string valide256 = new string('0', 255) + "7";
        Cadre.VerifierEgal(256, valide256.Length, "Saisie valide de 256 caractères");
        Cadre.Verifier(NumericExtrait.EssayerCommit(valide256, Inv, out double v3),
            "256 caractères valides : acceptée (frontière incluse)");
        Cadre.VerifierEgal(7.0, v3, "256 caractères valides : valeur 7");

        // 257 caractères valides : refusée par le garde, sans parse
        // (avant le lot 3B, elle donnait 7 : changement signalé —
        // la saisie est restaurée, jamais tronquée puis parsée).
        string valide257 = new string('0', 256) + "7";
        Cadre.Verifier(!NumericExtrait.EssayerCommit(valide257, Inv, out _),
            "257 caractères : refusée par le plafond, sans parse");

        // Saisie géante : refusée immédiatement (pas de parse d'un
        // texte de 100 000 caractères).
        string geante = new string('9', 100000);
        var resultat = Cadre.ExecuterAvecTimeout(
            () => NumericExtrait.EssayerCommit(geante, Inv, out _), 2000);
        Cadre.Verifier(resultat.Termine && resultat.Erreur == null,
            "Saisie de 100 000 caractères : refus borné, sans gel ni crash");
        Cadre.VerifierEgal(false, (bool)resultat.Valeur!, "Saisie géante : refusée");

        // null / vide : verdicts inchangés.
        Cadre.Verifier(!NumericExtrait.EssayerCommit(null, Inv, out _), "null refusée");
        Cadre.Verifier(!NumericExtrait.EssayerCommit("", Inv, out _), "Vide refusée");
        Cadre.Verifier(!NumericExtrait.EssayerCommit("abc", Inv, out _), "« abc » refusée");
    }

    // ----------------------------------------------------------
    // Numeric : composantes de coin assainies (CornerRadius)
    // ----------------------------------------------------------

    public static void Test_Numeric_AssainirEspacement()
    {
        Cadre.VerifierEgal(0.0, NumericExtrait.AssainirEspacement(double.NaN), "NaN -> 0");
        Cadre.VerifierEgal(0.0, NumericExtrait.AssainirEspacement(double.PositiveInfinity), "+Infini -> 0");
        Cadre.VerifierEgal(0.0, NumericExtrait.AssainirEspacement(double.NegativeInfinity), "-Infini -> 0");
        Cadre.VerifierEgal(0.0, NumericExtrait.AssainirEspacement(-5), "Négatif -> 0");
        Cadre.VerifierEgal(0.0, NumericExtrait.AssainirEspacement(-0.0), "-0 -> 0");
        Cadre.VerifierEgal(0.0, NumericExtrait.AssainirEspacement(0), "0 inchangé");
        Cadre.VerifierEgal(10.0, NumericExtrait.AssainirEspacement(10), "10 inchangé (défaut CornerRadius)");
        Cadre.VerifierEgal(1000.0, NumericExtrait.AssainirEspacement(1000), "1000 inchangé (pilule légitime)");
        Cadre.VerifierEgal(0.5, NumericExtrait.AssainirEspacement(0.5), "Fraction inchangée");
        Cadre.VerifierEgal(10000.0, NumericExtrait.AssainirEspacement(10000), "10000 inchangé (plafond géométrie)");
        Cadre.VerifierEgal(10000.0, NumericExtrait.AssainirEspacement(10001), "10001 -> 10000 (plafond géométrie)");
        Cadre.VerifierEgal(10000.0, NumericExtrait.AssainirEspacement(double.MaxValue),
            "MaxValue fini -> 10000 (plafond géométrie fuzz : une composante 1e308 casse la mesure)");
    }

    // ----------------------------------------------------------
    // TagBox : texte d'aide plafonné à 256 caractères
    // ----------------------------------------------------------

    public static void Test_TagBox_PlafonnerWatermark()
    {
        Cadre.VerifierEgal(256, TagBoxSim.LongueurMaxWatermark, "Plafond watermark");
        Cadre.VerifierEgal(null, TagBoxSim.PlafonnerWatermark(null), "null -> null");
        Cadre.VerifierEgal("", TagBoxSim.PlafonnerWatermark(""), "Vide -> vide");
        Cadre.VerifierEgal("Ajoute un tag...", TagBoxSim.PlafonnerWatermark("Ajoute un tag..."),
            "Texte d'aide légitime inchangé");
        string exact = new string('a', 256);
        Cadre.VerifierEgal(exact, TagBoxSim.PlafonnerWatermark(exact), "256 caractères : inchangé (frontière)");
        string tronque = TagBoxSim.PlafonnerWatermark(new string('a', 257))!;
        Cadre.VerifierEgal(256, tronque.Length, "257 caractères : tronqué à 256");
        Cadre.VerifierEgal(exact, tronque, "La troncature garde le début du texte");
        Cadre.VerifierEgal(256, TagBoxSim.PlafonnerWatermark(new string('b', 100000))!.Length,
            "100 000 caractères : tronqué à 256");
    }

    // ----------------------------------------------------------
    // TagBox : bornage avant split au collage (lot 3B, équipe D)
    // ----------------------------------------------------------

    public static void Test_TagBox_NormaliserTagBornes()
    {
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag(null), "null -> null");
        Cadre.VerifierEgal("WPF", TagBoxSim.NormaliserTag("  WPF  "), "Rognage ordinaire");
        Cadre.VerifierEgal("a b", TagBoxSim.NormaliserTag("\t a b \r\n"), "Rognage tab/retours");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag(new string(' ', 100000)),
            "100 000 espaces -> null");
        Cadre.VerifierEgal("ab",
            TagBoxSim.NormaliserTag(new string(' ', 100000) + "ab" + new string('\t', 50000)),
            "Espaces géants autour d'un tag valide");
        string max = new string('x', TagBoxSim.LongueurMaxTag);
        Cadre.VerifierEgal(max, TagBoxSim.NormaliserTag(" " + max + " "), "1024 rognés : accepté");
        Cadre.VerifierEgal(null, TagBoxSim.NormaliserTag(new string('x', TagBoxSim.LongueurMaxTag + 1)),
            "1025 : refusé");

        // Équivalence avec Trim (verdicts identiques à l'ancienne forme).
        string[] echantillons = { "", " ", "a", " a b ", "\u00A0x\u2003", "x\u2028", "  x  y  " };
        foreach (string s in echantillons)
        {
            string rogne = s.Trim();
            string? attendu = rogne.Length == 0 || rogne.Length > TagBoxSim.LongueurMaxTag ? null : rogne;
            Cadre.VerifierEgal(attendu, TagBoxSim.NormaliserTag(s), $"Équivalence Trim (longueur {s.Length})");
        }
    }

    public static void Test_TagBox_PlagagesEquivalence()
    {
        string[] textes = { "", ",", "a", "a,b", "a,,b;", ",a,", "a\tb\rc\nd", ";;;", "abc", "a,b," };
        foreach (string texte in textes)
        {
            foreach (int max in new[] { 1, 2, 3, 10000 })
            {
                var viaMorceaux = TagBoxSim.DecouperEnMorceaux(texte, max).ToList();
                var viaPlages = TagBoxSim.DecouperEnPlages(texte, max)
                    .Select(p => texte.Substring(p.Debut, p.Longueur)).ToList();
                Cadre.Verifier(viaMorceaux.SequenceEqual(viaPlages),
                    $"Plages == morceaux (max {max}, texte de {texte.Length} caractères)");
            }
        }

        // Fuzz déterministe.
        var rnd = new Random(12345);
        char[] alphabet = { 'a', 'b', ',', ';', '\t', ' ', 'x' };
        for (int essai = 0; essai < 300; essai++)
        {
            int n = rnd.Next(0, 40);
            var chars = new char[n];
            for (int i = 0; i < n; i++) chars[i] = alphabet[rnd.Next(alphabet.Length)];
            string texte = new string(chars);
            int max = rnd.Next(1, 12);
            var viaMorceaux = TagBoxSim.DecouperEnMorceaux(texte, max).ToList();
            var viaPlages = TagBoxSim.DecouperEnPlages(texte, max)
                .Select(p => texte.Substring(p.Debut, p.Longueur)).ToList();
            Cadre.Verifier(viaMorceaux.SequenceEqual(viaPlages), $"Plages == morceaux (fuzz {essai})");
        }
    }

    // Référence « avant lot 3B » : candidat matérialisé +
    // DecouperEnMorceaux + Trim (ancienne boucle du handler).
    // Sans séparateur, le handler laissait le collage ordinaire
    // suivre son cours : le champ garderait le candidat.
    private static (List<string> Tags, string Refuses) SimulerCollageReference(
        string actuel, string colle, int debut, int longueurSelection, int maxTags, bool allowDuplicates)
    {
        var sim = new TagBoxSim { MaxTags = maxTags, AllowDuplicates = allowDuplicates };
        string candidat = actuel.Substring(0, debut) + colle + actuel.Substring(debut + longueurSelection);
        if (candidat.IndexOfAny(new[] { ',', ';', '\t', '\r', '\n' }) < 0)
            return (new List<string>(), candidat);
        var refuses = new List<string>();
        int ajoutes = 0, caracteresRefuses = 0;
        foreach (string morceau in TagBoxSim.DecouperEnMorceaux(candidat, TagBoxSim.PlafondMorceauxParLot))
        {
            if (ajoutes >= TagBoxSim.PlafondAjoutsParLot || refuses.Count >= TagBoxSim.PlafondAjoutsParLot) break;
            string propre = morceau.Trim();
            if (propre.Length == 0) continue;
            if (sim.TryAddTag(propre)) ajoutes++;
            else
            {
                if (caracteresRefuses + propre.Length > 100000) break;
                refuses.Add(propre);
                caracteresRefuses += propre.Length;
            }
        }
        return (sim.Tags!, string.Join(", ", refuses));
    }

    // Nouvelle boucle (lot 3B) : candidat virtuel borné avant
    // allocation, même sémantique que la référence.
    private static (List<string> Tags, string Refuses) SimulerCollageBorne(
        string actuel, string colle, int debut, int longueurSelection, int maxTags, bool allowDuplicates)
    {
        var sim = new TagBoxSim { MaxTags = maxTags, AllowDuplicates = allowDuplicates };
        if (!TagBoxSim.ContientSeparateurCollage(actuel, colle, debut, longueurSelection))
        {
            string candidat = actuel.Substring(0, debut) + colle + actuel.Substring(debut + longueurSelection);
            return (new List<string>(), candidat);
        }
        var refuses = new List<string>();
        int ajoutes = 0, caracteresRefuses = 0;
        foreach ((string? texteMorceau, int longueurRognee) in
            TagBoxSim.MorceauxCollage(actuel, colle, debut, longueurSelection, TagBoxSim.PlafondMorceauxParLot))
        {
            if (ajoutes >= TagBoxSim.PlafondAjoutsParLot || refuses.Count >= TagBoxSim.PlafondAjoutsParLot) break;
            if (longueurRognee == 0) continue;
            if (longueurRognee <= TagBoxSim.LongueurMaxTag && sim.TryAddTag(texteMorceau)) ajoutes++;
            else
            {
                if (caracteresRefuses + longueurRognee > TagBoxSim.PlafondCaracteresRefuses) break;
                refuses.Add(texteMorceau!);
                caracteresRefuses += longueurRognee;
            }
        }
        return (sim.Tags!, string.Join(", ", refuses));
    }

    private static void VerifierCollageEquivalent(
        string actuel, string colle, int debut, int longueurSelection, int maxTags, bool allowDuplicates, string quoi)
    {
        var reference = SimulerCollageReference(actuel, colle, debut, longueurSelection, maxTags, allowDuplicates);
        var borne = SimulerCollageBorne(actuel, colle, debut, longueurSelection, maxTags, allowDuplicates);
        Cadre.Verifier(reference.Tags.SequenceEqual(borne.Tags), $"{quoi} : mêmes tags");
        Cadre.VerifierEgal(reference.Refuses, borne.Refuses, $"{quoi} : mêmes refusés");
    }

    public static void Test_TagBox_CollageBornesEquivalence()
    {
        // Cas Excel et frontières de segments.
        VerifierCollageEquivalent("", "a\tb\r\nc", 0, 0, 0, false, "Excel 3 cellules");
        VerifierCollageEquivalent("abXYcd", ",ef,", 2, 2, 0, false, "Sélection remplacée au milieu");
        VerifierCollageEquivalent("W", "PF,X", 1, 0, 0, false, "Morceau à cheval préfixe/collé");
        VerifierCollageEquivalent("a,b", ";c", 3, 0, 0, false, "Collage en fin de champ");
        VerifierCollageEquivalent("ab", "cd", 1, 0, 0, false, "Sans séparateur : pas de conversion");
        VerifierCollageEquivalent("a,b", "x", 1, 1, 0, false, "Séparateur dans la sélection : exclu");
        VerifierCollageEquivalent("", ",,a,,;", 0, 0, 0, false, "Morceaux vides ignorés");
        VerifierCollageEquivalent("", "a,a,a", 0, 0, 0, false, "Doublons refusés");
        VerifierCollageEquivalent("", "a,a", 0, 0, 0, true, "Doublons permis");
        VerifierCollageEquivalent("", "a,b,c,d", 0, 0, 2, false, "MaxTags atteint");

        // Morceaux géants : le bornage précède l'allocation, le
        // verdict reste celui du lot 2C.
        VerifierCollageEquivalent("", new string('x', 200000) + ",ok", 0, 0, 0, false,
            "Morceau de 200 000 : casse avant « ok » (plafond refusés)");
        VerifierCollageEquivalent("", new string('y', 5000) + ",ok", 0, 0, 0, false,
            "Morceau de 5 000 : refusé gardé, « ok » ajouté");
        VerifierCollageEquivalent("", new string(' ', 50000) + "tag" + new string(' ', 50000) + ",x",
            0, 0, 0, false, "Espaces géants autour d'un tag");
        VerifierCollageEquivalent("", new string('x', 300000), 0, 0, 0, false,
            "Collage géant sans séparateur");

        // Plafonds du lot.
        var milleCinqCents = string.Join(",", Enumerable.Range(0, 1500).Select(i => "t" + i));
        VerifierCollageEquivalent("", milleCinqCents, 0, 0, 0, false, "1500 tags collés : plafond 1000");
        var doublons = string.Join(",", Enumerable.Repeat("a", 20000));
        VerifierCollageEquivalent("", doublons, 0, 0, 0, false, "20 000 doublons : plafonds morceaux/refusés");

        // Fuzz déterministe : positions de collage et sélections variées.
        var rnd = new Random(777);
        char[] alphabet = { 'a', 'b', ',', ';', '\t', '\n', ' ', 'x' };
        string TexteAleatoire(int n)
        {
            var chars = new char[n];
            for (int i = 0; i < n; i++) chars[i] = alphabet[rnd.Next(alphabet.Length)];
            return new string(chars);
        }
        for (int essai = 0; essai < 200; essai++)
        {
            string actuel = TexteAleatoire(rnd.Next(0, 15));
            string colle = TexteAleatoire(rnd.Next(0, 25));
            int debut = actuel.Length == 0 ? 0 : rnd.Next(0, actuel.Length + 1);
            int sel = actuel.Length - debut == 0 ? 0 : rnd.Next(0, actuel.Length - debut + 1);
            int maxTags = rnd.Next(0, 4);
            bool doublonsPermis = rnd.Next(0, 2) == 0;
            VerifierCollageEquivalent(actuel, colle, debut, sel, maxTags, doublonsPermis, $"Fuzz collage {essai}");
        }
    }

    public static void Test_TagBox_MorceauxCollageBornes()
    {
        // Un morceau géant n'est pas matérialisé : longueur seule.
        var geant = TagBoxSim.MorceauxCollage("", new string('x', 300000), 0, 0, 10000).ToList();
        Cadre.VerifierEgal(1, geant.Count, "Un seul morceau géant");
        Cadre.VerifierEgal(300000, geant[0].LongueurRognee, "Longueur rognée du morceau géant");
        Cadre.VerifierEgal(null, geant[0].Texte, "Morceau géant non matérialisé");

        // Frontière de matérialisation : 100 000 oui, 100 001 non.
        var frontiere = TagBoxSim.MorceauxCollage("", new string('x', 100000), 0, 0, 10000).ToList();
        Cadre.VerifierEgal(100000, frontiere[0].Texte!.Length, "100 000 caractères : matérialisé");
        var auDela = TagBoxSim.MorceauxCollage("", new string('x', 100001), 0, 0, 10000).ToList();
        Cadre.VerifierEgal(null, auDela[0].Texte, "100 001 caractères : non matérialisé");

        // Le plafond de morceaux examinés borne le balayage.
        string beaucoup = string.Join(",", Enumerable.Repeat("a", 50000));
        var borne = TagBoxSim.MorceauxCollage("", beaucoup, 0, 0, TagBoxSim.PlafondMorceauxParLot).ToList();
        Cadre.VerifierEgal(TagBoxSim.PlafondMorceauxParLot, borne.Count, "Morceaux examinés bornés à 10 000");

        // Séparateur cherché segment par segment.
        Cadre.Verifier(TagBoxSim.ContientSeparateurCollage("a,b", "", 0, 0), "Séparateur dans le suffixe");
        Cadre.Verifier(TagBoxSim.ContientSeparateurCollage("", "x,y", 0, 0), "Séparateur dans le collé");
        Cadre.Verifier(TagBoxSim.ContientSeparateurCollage("a,b", "x", 3, 0), "Séparateur dans le préfixe");
        Cadre.Verifier(!TagBoxSim.ContientSeparateurCollage("ab", "cd", 1, 0), "Aucun séparateur");
        Cadre.Verifier(!TagBoxSim.ContientSeparateurCollage("a,b", "x", 1, 1),
            "Séparateur remplacé par la sélection : absent du candidat");

        // Collage de 5 mégaoctets sans séparateur : balayage seul,
        // sans gel (le candidat n'est jamais construit).
        var resultat = Cadre.ExecuterAvecTimeout(
            () => TagBoxSim.MorceauxCollage("", new string('x', 5000000), 0, 0, 10000).ToList().Count, 2000);
        Cadre.Verifier(resultat.Termine && resultat.Erreur == null,
            "Collage de 5 000 000 de caractères : borné, sans gel ni crash");
    }
}
