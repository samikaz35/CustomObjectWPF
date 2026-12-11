// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de RichTextBoxCustom.cs:2971 le 2026-12-08 — adaptations : verbatim sauf visibilité (fusion linéaire des bords du splice, SEC-40 A2/B).

#nullable enable

using System;
using System.Collections.Generic;

namespace StressConsole.Extractions;

public static class CarteBordsExtrait
{
    public static int FusionnerBordsCarte(
        List<(int Symbole, int Delta)> bords, List<int> prefixe,
        int i0, int i1, int offset, int supprimes, int ajoutes,
        List<(int Symbole, int Delta)> bordsAjoutes, int totalSymboles)
    {
        int decalage = ajoutes - supprimes;
        bords.RemoveRange(i0, i1 - i0);
        prefixe.RemoveRange(i0, i1 - i0);
        for (int i = i0; i < bords.Count; i++)
            bords[i] = (bords[i].Symbole + decalage, bords[i].Delta);
        if (bordsAjoutes.Count > 0)
        {
            var transformes = new List<(int Symbole, int Delta)>(bordsAjoutes.Count);
            foreach ((int symbole, int delta) in bordsAjoutes)
                transformes.Add((offset + symbole, delta));
            bords.InsertRange(i0, transformes);
            prefixe.InsertRange(i0, new int[bordsAjoutes.Count]);
        }
        int somme = i0 > 0 ? prefixe[i0 - 1] : 0;
        for (int i = i0; i < bords.Count; i++)
        {
            somme += bords[i].Delta;
            prefixe[i] = somme;
        }
        return totalSymboles + decalage;
    }
}
