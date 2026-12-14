// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de MarkdownRenderer.cs:846 le 2026-12-14 — adaptations : verbatim sauf visibilité (découpage grands tableaux lot 274, seuil 2000 cellules, preuve CHUNKS lot 272).

#nullable enable

using System;
using System.Collections.Generic;

namespace StressConsole.Extractions;
public static class PlanDecoupageTableau
{
    public const int CellulesMaxParMorceau = 2_000;

    // Nombre de rangées de chaque morceau, dans l'ordre :
    // la somme vaut rangees, chaque morceau tient dans le
    // seuil (sauf rangée unique plus large que le seuil),
    // les morceaux diffèrent d'au plus une rangée.
    public static List<int> RangeesParMorceau(int cellulesParRangee, int rangees)
    {
        var morceaux = new List<int>();
        if (rangees <= 0)
        {
            morceaux.Add(0);
            return morceaux;
        }
        if (cellulesParRangee <= 0)
        {
            morceaux.Add(rangees);
            return morceaux;
        }
        int rangeesMaxParMorceau = Math.Max(1,
            CellulesMaxParMorceau / cellulesParRangee);
        int nbMorceaux = (rangees + rangeesMaxParMorceau - 1)
            / rangeesMaxParMorceau;
        int baseMorceau = rangees / nbMorceaux;
        int reste = rangees % nbMorceaux;
        for (int m = 0; m < nbMorceaux; m++)
            morceaux.Add(baseMorceau + (m < reste ? 1 : 0));
        return morceaux;
    }
}
