using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// SEC-40 A2/B (2026-12-06) : fusion pure de la carte des
/// bords du splice du RichTextBoxCustom
/// (FusionnerBordsCarte, extraction CarteBords.g.cs).
/// L'ancienne insertion un-par-un à l'index du changement
/// déplaçait la queue déjà insérée à chaque bord :
/// O(N²/2) déplacements, soit ~2×10^12 pour les
/// 2 000 000 de bords d'un collage de 500 000 paragraphes
/// — le gel A2 était d'abord chez nous, avant le
/// formatage natif. Ces tests prouvent l'équivalence avec
/// une reconstruction naïve et la linéarité à
/// 2 000 000 de bords.
/// </summary>
public static class TestsCarteBords
{
    // Carte synthétique : paragraphes de 19 caractères
    // (bords DébutPara -1, DébutRun -1, FinRun -1,
    // FinPara +1 par paragraphe, comme le document du
    // RTF \par-lourd de SEC-40 A2).
    private static (List<(int Symbole, int Delta)> Bords, List<int> Prefixe, int Total)
        CarteParagraphes(int paragraphes)
    {
        var bords = new List<(int Symbole, int Delta)>(paragraphes * 4);
        var prefixe = new List<int>(paragraphes * 4);
        int somme = 0;
        for (int p = 0; p < paragraphes; p++)
        {
            int debut = p * 23;
            foreach ((int symbole, int delta) in new[]
            {
                (debut, -1), (debut + 1, -1), (debut + 21, -1), (debut + 22, 1)
            })
            {
                somme += delta;
                bords.Add((symbole, delta));
                prefixe.Add(somme);
            }
        }
        return (bords, prefixe, paragraphes * 23);
    }

    private static List<(int Symbole, int Delta)> BordsAjoutesParagraphes(int paragraphes)
    {
        var ajoutes = new List<(int Symbole, int Delta)>(paragraphes * 4);
        for (int p = 0; p < paragraphes; p++)
        {
            int debut = p * 23;
            ajoutes.Add((debut, -1));
            ajoutes.Add((debut + 1, -1));
            ajoutes.Add((debut + 21, -1));
            ajoutes.Add((debut + 22, 1));
        }
        return ajoutes;
    }

    // Oracle naïf : reconstruit la carte attendue par
    // filtrage/décalage direct, sans passer par la fusion.
    private static (List<(int Symbole, int Delta)> Bords, List<int> Prefixe)
        Oracle(
            List<(int Symbole, int Delta)> bordsAvant,
            int offset, int supprimes, int ajoutesSymboles,
            List<(int Symbole, int Delta)> bordsAjoutes)
    {
        int decalage = ajoutesSymboles - supprimes;
        var attendu = new List<(int Symbole, int Delta)>();
        foreach ((int symbole, int delta) in bordsAvant)
            if (symbole < offset) attendu.Add((symbole, delta));
        foreach ((int symbole, int delta) in bordsAjoutes)
            attendu.Add((offset + symbole, delta));
        foreach ((int symbole, int delta) in bordsAvant)
            if (symbole >= offset + supprimes)
                attendu.Add((symbole + decalage, delta));
        var prefixe = new List<int>(attendu.Count);
        int somme = 0;
        foreach ((int _, int delta) in attendu)
        {
            somme += delta;
            prefixe.Add(somme);
        }
        return (attendu, prefixe);
    }

    private static int PremierDepuis(
        List<(int Symbole, int Delta)> bords, int symboles)
    {
        int bas = 0, haut = bords.Count;
        while (bas < haut)
        {
            int milieu = bas + (haut - bas) / 2;
            if (bords[milieu].Symbole < symboles) bas = milieu + 1;
            else haut = milieu;
        }
        return bas;
    }

    private static void VerifierFusion(
        int paragraphesAvant, int offset, int supprimes,
        int paragraphesAjoutes, string quoi)
    {
        (var bords, var prefixe, int total) = CarteParagraphes(paragraphesAvant);
        var ajoutes = BordsAjoutesParagraphes(paragraphesAjoutes);
        int ajoutesSymboles = paragraphesAjoutes * 23;
        (var attenduBords, var attenduPrefixe) = Oracle(
            bords, offset, supprimes, ajoutesSymboles, ajoutes);
        int i0 = PremierDepuis(bords, offset);
        int i1 = PremierDepuis(bords, offset + supprimes);
        int nouveauTotal = CarteBordsExtrait.FusionnerBordsCarte(
            bords, prefixe, i0, i1, offset, supprimes,
            ajoutesSymboles, ajoutes, total);
        Cadre.VerifierEgal(total + ajoutesSymboles - supprimes, nouveauTotal,
            $"{quoi} : total de symboles");
        Cadre.VerifierEgal(attenduBords.Count, bords.Count,
            $"{quoi} : nombre de bords");
        for (int i = 0; i < attenduBords.Count; i++)
        {
            Cadre.VerifierEgal(attenduBords[i], bords[i],
                $"{quoi} : bord {i}");
            Cadre.VerifierEgal(attenduPrefixe[i], prefixe[i],
                $"{quoi} : préfixe {i}");
        }
    }

    public static void Test_FusionCarte_Correctitude()
    {
        VerifierFusion(0, 0, 0, 1, "Insertion dans carte vide");
        VerifierFusion(3, 0, 0, 2, "Insertion au début");
        VerifierFusion(3, 69, 0, 2, "Insertion à la fin");
        VerifierFusion(5, 46, 0, 3, "Insertion au milieu");
        VerifierFusion(5, 23, 46, 2, "Remplacement de deux paragraphes");
        VerifierFusion(5, 0, 115, 1, "Remplacement total");
        VerifierFusion(5, 46, 23, 0, "Suppression sans ajout");
        VerifierFusion(1, 1, 0, 4, "Insertion dans le paragraphe unique");
    }

    public static void Test_FusionCarte_LineaireDeuxMillionsDeBords()
    {
        // Le cas SEC-40 A2 : 500 000 paragraphes collés dans
        // un document vide = 2 000 000 de bords ajoutés à
        // l'index 0. L'ancienne boucle Insert un-par-un
        // déplaçait ~2×10^12 éléments (des minutes) ; la
        // fusion linéaire tient en bien moins d'une seconde.
        // Seuil 5 s : il attrape toute régression
        // quadratique sans dépendre de la machine.
        (var bords, var prefixe, int total) = CarteParagraphes(0);
        var ajoutes = BordsAjoutesParagraphes(500_000);
        (int nouveauTotal, long duree) = Cadre.Chronometrer(() =>
            CarteBordsExtrait.FusionnerBordsCarte(
                bords, prefixe, 0, 0, 0, 0, 500_000 * 23, ajoutes, total));
        Cadre.VerifierEgal(500_000 * 23, nouveauTotal,
            "2M de bords : total de symboles");
        Cadre.VerifierEgal(2_000_000, bords.Count, "2M de bords : compte");
        Cadre.VerifierEgal(-1, prefixe[0], "2M de bords : premier préfixe");
        Cadre.VerifierEgal(500_000 * -2, prefixe[prefixe.Count - 1],
            "2M de bords : somme finale (-2 par paragraphe)");
        Cadre.Verifier(duree < 5000,
            $"2M de bords : fusion en {duree} ms, attendu < 5000 (linéaire ; " +
            "l'ancienne insertion un-par-un prenait des minutes)");

        // Même volume au milieu d'une carte de 2 000 000 de
        // bords : le déplacement de queue unique reste
        // linéaire.
        var ajoutes2 = BordsAjoutesParagraphes(250_000);
        int i0 = PremierDepuis(bords, 250_000 * 23);
        (int total2, long duree2) = Cadre.Chronometrer(() =>
            CarteBordsExtrait.FusionnerBordsCarte(
                bords, prefixe, i0, i0, 250_000 * 23, 0,
                250_000 * 23, ajoutes2, nouveauTotal));
        Cadre.VerifierEgal(750_000 * 23, total2,
            "Milieu : total après insertion médiane");
        Cadre.VerifierEgal(3_000_000, bords.Count, "Milieu : compte de bords");
        Cadre.Verifier(duree2 < 5000,
            $"Milieu : fusion en {duree2} ms, attendu < 5000 (linéaire)");
    }
}
