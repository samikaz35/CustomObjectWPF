using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// TagBoxCustom.TryAddTag / AddTagsFromText / RemoveTag :
/// Trim, doublons (comparaison exacte documentée), MaxTags,
/// découpage sur les virgules.
/// </summary>
public static class TestsTagBox
{
    public static void Test_TagBox_AjoutEtTrim()
    {
        var t = new TagBoxSim();
        Cadre.Verifier(t.TryAddTag("  WPF  "), "\"  WPF  \" accepté");
        Cadre.VerifierEgal("WPF", t.Tags![0], "Tag rogné (Trim)");
        Cadre.Verifier(!t.TryAddTag(""), "Texte vide refusé");
        Cadre.Verifier(!t.TryAddTag(null), "null refusé");
        Cadre.Verifier(!t.TryAddTag("   "), "Espaces seuls refusés");
        Cadre.Verifier(t.TryAddTag("a b"), "Espace interne conservé : \"a b\" est un tag");
        Cadre.VerifierEgal(2, t.Tags.Count, "2 tags");
        var sansCollection = new TagBoxSim { Tags = null };
        Cadre.Verifier(!sansCollection.TryAddTag("x"), "Tags null : refusé sans crash");
    }

    public static void Test_TagBox_DoublonsCasseDocumentee()
    {
        var t = new TagBoxSim();
        Cadre.Verifier(t.TryAddTag("C#"), "\"C#\" ajouté");
        Cadre.Verifier(!t.TryAddTag("C#"), "Doublon exact refusé (AllowDuplicates=false)");
        Cadre.Verifier(t.TryAddTag("c#"),
            "\"c#\" ajouté : comparaison exacte sensible à la casse (documentée : « C# » et « c# » sont deux tags différents)");
        var t2 = new TagBoxSim { AllowDuplicates = true };
        Cadre.Verifier(t2.TryAddTag("C#") && t2.TryAddTag("C#"), "AllowDuplicates=true : doublon accepté");
        Cadre.VerifierEgal(2, t2.Tags!.Count, "2 tags identiques");
    }

    public static void Test_TagBox_MaxTags()
    {
        var t = new TagBoxSim { MaxTags = 2 };
        Cadre.Verifier(t.TryAddTag("a") && t.TryAddTag("b"), "2 tags sous la limite");
        Cadre.Verifier(!t.TryAddTag("c"), "3e tag refusé (MaxTags=2)");
        var illimite = new TagBoxSim { MaxTags = 0 };
        for (int i = 0; i < 100; i++) illimite.TryAddTag("tag" + i);
        Cadre.VerifierEgal(100, illimite.Tags!.Count, "MaxTags=0 : illimité (documenté)");
        var negatif = new TagBoxSim { MaxTags = -5 };
        for (int i = 0; i < 10; i++) negatif.TryAddTag("tag" + i);
        Cadre.VerifierEgal(10, negatif.Tags!.Count, "MaxTags négatif : traité comme illimité (garde MaxTags>0)");
    }

    public static void Test_TagBox_AddTagsFromText()
    {
        var t = new TagBoxSim();
        Cadre.VerifierEgal(3, t.AddTagsFromText("C#, WPF, XAML"), "Collage \"C#, WPF, XAML\" -> 3 tags");
        Cadre.VerifierEgal("C#|WPF|XAML", string.Join("|", t.Tags!), "Tags rognés, ordre préservé");
        var t2 = new TagBoxSim();
        Cadre.VerifierEgal(2, t2.AddTagsFromText("a,,b,"), "\"a,,b,\" -> 2 tags (morceaux vides ignorés)");
        Cadre.VerifierEgal(0, t2.AddTagsFromText(null), "null -> 0");
        Cadre.VerifierEgal(0, t2.AddTagsFromText(" , ,"), "\" , ,\" -> 0");
        var t3 = new TagBoxSim();
        Cadre.VerifierEgal(2, t3.AddTagsFromText("a;b"), "\"a;b\" -> 2 tags (v58 W8 : le point-virgule sépare, collages Excel)");
        Cadre.VerifierEgal("a|b", string.Join("|", t3.Tags!), "Tags a et b séparés par le point-virgule");
        var t4 = new TagBoxSim { MaxTags = 2 };
        Cadre.VerifierEgal(2, t4.AddTagsFromText("a,b,c,d"), "AddTagsFromText compte seulement les ajoutés (MaxTags=2)");
    }

    public static void Test_TagBox_RemoveTag()
    {
        var t = new TagBoxSim();
        t.TryAddTag("WPF");
        Cadre.Verifier(!t.RemoveTag("wpf"), "RemoveTag(\"wpf\") : faux (comparaison exacte)");
        Cadre.Verifier(!t.RemoveTag(" WPF "), "RemoveTag(\" WPF \") : faux (pas de Trim dans RemoveTag)");
        Cadre.Verifier(t.RemoveTag("WPF"), "RemoveTag(\"WPF\") : vrai");
        Cadre.VerifierEgal(0, t.Tags!.Count, "Tag retiré");
    }

    public static void Test_TagBox_Fuzz()
    {
        var rnd = new Random(61);
        for (int i = 0; i < 1000; i++)
        {
            var t = new TagBoxSim { MaxTags = rnd.Next(0, 6) };
            string texte = string.Concat(Enumerable.Range(0, rnd.Next(0, 30))
                .Select(_ => "ab, "[rnd.Next(4)]));
            t.AddTagsFromText(texte);
            foreach (string tag in t.Tags!)
            {
                Cadre.Verifier(tag.Length > 0 && tag == tag.Trim(),
                    $"Fuzz #{i} texte=[{texte}] : tag vide ou non rogné [{tag}]");
            }
            Cadre.VerifierEgal(t.Tags.Count, t.Tags.Distinct().Count(),
                $"Fuzz #{i} texte=[{texte}] : doublons exacts présents");
            Cadre.Verifier(t.MaxTags <= 0 || t.Tags.Count <= t.MaxTags,
                $"Fuzz #{i} texte=[{texte}] : MaxTags={t.MaxTags} dépassé ({t.Tags.Count} tags)");
        }
        var gros = new TagBoxSim();
        string mille = string.Join(",", Enumerable.Range(0, 1000).Select(i => "tag" + i));
        var (ajoutes, duree) = Cadre.Chronometrer(() => gros.AddTagsFromText(mille));
        Cadre.VerifierEgal(1000, ajoutes, "1000 tags d'un collage");
        Cadre.Verifier(duree < 2000, $"1000 tags : attendu < 2000 ms, obtenu {duree} ms");
    }
}
