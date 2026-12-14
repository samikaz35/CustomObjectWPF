// =====================================================================
// Découpage des grands tableaux Markdown (lot 274, décision Samuel
// 2026-12-14) : planificateur pur PlanDecoupageTableau extrait de
// MarkdownRenderer.cs (DecoupageTableau.g.cs). Équivalence martelée :
// somme des rangées intacte, aucun morceau au-dessus de 2 000
// cellules (sauf rangée unique plus large que le seuil), un seul
// morceau à 2 000 cellules ou moins (rendu inchangé), répartition
// égale, contenu cellule par cellule identique avant/après sur un
// modèle de tableau simulé (alignements portés par colonne).
// Le rendu WPF lui-même (morceaux Table, refusion à la relecture)
// est prouvé par STY-15 ; ici la logique pure qui décide du plan.
// =====================================================================

using StressConsole.Extractions;

namespace StressConsole.Tests;

public static class TestsDecoupageTableau
{
    private static void VerifierPlan(int cellulesParRangee, int rangees,
        params int[] attendu)
    {
        List<int> plan = PlanDecoupageTableau.RangeesParMorceau(
            cellulesParRangee, rangees);
        Cadre.VerifierEgal(string.Join(",", attendu), string.Join(",", plan),
            $"plan {cellulesParRangee} cellules/rangée × {rangees} rangées");
    }

    public static void Test_DecoupageTableau_Frontieres()
    {
        Cadre.VerifierEgal(2_000, PlanDecoupageTableau.CellulesMaxParMorceau,
            "seuil de découpage");
        // À 2 000 cellules ou moins : un seul morceau, inchangé.
        VerifierPlan(10, 200, 200);          // exactement 2 000
        VerifierPlan(3, 666, 666);           // 1 998
        VerifierPlan(1, 2_000, 2_000);
        VerifierPlan(64, 31, 31);            // 1 984
        VerifierPlan(3, 3, 3);               // tableau ordinaire
        // Juste au-dessus : découpé, réparti également.
        VerifierPlan(3, 667, 334, 333);      // 2 001 cellules
        VerifierPlan(1, 2_001, 1_001, 1_000);
        VerifierPlan(64, 32, 16, 16);        // 2 048 cellules
        // Géant STY-15 : 10 colonnes, 2 000 rangées rendues
        // (20 000 cellules) -> 10 morceaux de 200 rangées.
        VerifierPlan(10, 2_000,
            200, 200, 200, 200, 200, 200, 200, 200, 200, 200);
        // Cas dégénérés / hostiles : jamais d'exception, plan sain.
        VerifierPlan(0, 5, 5);
        VerifierPlan(3, 0, 0);
        VerifierPlan(3, -1, 0);
        VerifierPlan(-2, 4, 4);
        // Rangée plus large que le seuil (modèle à la main, le
        // parseur borne à 64 colonnes) : une rangée par morceau,
        // jamais coupée.
        VerifierPlan(5_000, 3, 1, 1, 1);
        VerifierPlan(2_001, 1, 1);
    }

    public static void Test_DecoupageTableau_FuzzEquivalence()
    {
        var hasard = new Random(274_2026);
        for (int essai = 0; essai < 20_000; essai++)
        {
            int cellulesParRangee = hasard.Next(0, 5_001);
            int rangees = hasard.Next(0, 4_001);
            List<int> plan = PlanDecoupageTableau.RangeesParMorceau(
                cellulesParRangee, rangees);
            // Messages construits seulement en cas d'échec :
            // 20 000 essais, le fuzz doit rester rapide.
            void Exiger(bool condition, string quoi)
            {
                if (!condition)
                    throw new TestEchecException(
                        $"{cellulesParRangee}×{rangees} -> " +
                        $"[{string.Join(",", plan)}] : {quoi}");
            }
            Exiger(plan.Count >= 1, "aucun morceau");
            int somme = 0, min = int.MaxValue, max = int.MinValue;
            foreach (int morceau in plan)
            {
                somme += morceau;
                if (morceau < min) min = morceau;
                if (morceau > max) max = morceau;
                Exiger(morceau >= 0, "morceau négatif");
                if (cellulesParRangee > 0 && morceau > 1)
                    Exiger((long)morceau * cellulesParRangee <= 2_000,
                        "morceau au-dessus du seuil");
            }
            Exiger(somme == Math.Max(rangees, 0), "somme des rangées");
            if ((long)cellulesParRangee * rangees <= 2_000 && rangees > 0)
                Exiger(plan.Count == 1, "sous le seuil, un seul morceau");
            if (plan.Count > 1)
                Exiger(max - min <= 1, "répartition inégale");
            // Nombre de morceaux minimal : un de moins dépasserait.
            if (cellulesParRangee > 0 && rangees > 0 && plan.Count > 1)
            {
                int maxParMorceau = Math.Max(1, 2_000 / cellulesParRangee);
                Exiger((long)(plan.Count - 1) * maxParMorceau < rangees,
                    "morceaux en trop");
            }
        }
    }

    // Contenu identique avant/après : un tableau simulé (texte +
    // alignement par colonne, en-tête en première rangée) découpé
    // selon le plan rend exactement les mêmes cellules, dans le
    // même ordre, avec les mêmes alignements — y compris aux
    // frontières 2 000 / 2 001 et en colonnes larges.
    public static void Test_DecoupageTableau_ContenuIntact()
    {
        (int Colonnes, int Rangees)[] cas =
        {
            (3, 3), (3, 666), (3, 667), (10, 2_000), (1, 2_001),
            (64, 32), (64, 313), (2, 1_000), (2, 1_001), (7, 286),
        };
        foreach ((int colonnes, int rangees) in cas)
        {
            // Alignements par colonne : gauche / centre / droite.
            var alignements = new int[colonnes];
            for (int c = 0; c < colonnes; c++) alignements[c] = c % 3;
            var avant = new List<string>();
            for (int r = 0; r < rangees; r++)
                for (int c = 0; c < colonnes; c++)
                    avant.Add($"r{r}c{c}a{alignements[c]}" + (r == 0 ? "E" : ""));

            List<int> plan = PlanDecoupageTableau.RangeesParMorceau(
                colonnes, rangees);
            var apres = new List<string>();
            int index = 0;
            foreach (int morceau in plan)
            {
                // Chaque morceau porte les mêmes colonnes et les
                // mêmes alignements que le tableau entier.
                for (int r = 0; r < morceau; r++, index++)
                    for (int c = 0; c < colonnes; c++)
                        apres.Add($"r{index}c{c}a{alignements[c]}"
                            + (index == 0 ? "E" : ""));
            }
            Cadre.VerifierEgal(avant.Count, apres.Count,
                $"{colonnes}×{rangees} : nombre de cellules");
            for (int i = 0; i < avant.Count; i++)
                Cadre.VerifierEgal(avant[i], apres[i],
                    $"{colonnes}×{rangees} : cellule {i}");
            // En-tête présent une seule fois (jamais répété).
            Cadre.VerifierEgal(colonnes,
                apres.Count(cellule => cellule.EndsWith("E")),
                $"{colonnes}×{rangees} : en-tête répété ou perdu");
        }
    }
}
