// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de TextBoxCustom.cs:134 le 2026-12-07 — adaptations : côté de bordure sûr (fuzz équipe 4) : visibilité public ; corps inchangé (non fini/négatif -> 0, fini borné).
// Extrait de Securite.cs:406 le 2026-12-07 — adaptations : rayon sûr central (fuzz équipe 4) : visibilité public ; TailleLayoutMax -> BornesExtrait (Lot2A.g.cs). Les copies locales des contrôles sont harmonisées sur ce plafond (preuve par comptage + scénario FUZZ-02).
// Extrait de Securite.cs:288 le 2026-12-07 — adaptations : verbatim sauf visibilité (pixels DIB, arithmétique long).

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class FuzzExtrait
{
    public static double CoteSur(double cote)
        => double.IsFinite(cote) ? Math.Clamp(cote, 0.0, 10000.0) : 0.0;
    public static double RayonSur(double rayon)
        => double.IsFinite(rayon) ? Math.Clamp(rayon, 0.0, BornesExtrait.TailleLayoutMax) : 0.0;
    public static long DimensionsDibPx(byte[] octets)
    {
        if (octets.Length < 12) return -1;
        long tailleEntete = (long)octets[0] | ((long)octets[1] << 8)
            | ((long)octets[2] << 16) | ((long)octets[3] << 24);
        long largeur, hauteur;
        if (tailleEntete >= 40)
        {
            largeur = (int)((long)octets[4] | ((long)octets[5] << 8)
                | ((long)octets[6] << 16) | ((long)octets[7] << 24));
            hauteur = (int)((long)octets[8] | ((long)octets[9] << 8)
                | ((long)octets[10] << 16) | ((long)octets[11] << 24));
            if (hauteur < 0) hauteur = -hauteur;
        }
        else if (tailleEntete == 12)
        {
            largeur = octets[4] | (octets[5] << 8);
            hauteur = octets[6] | (octets[7] << 8);
        }
        else return -1;
        return largeur > 0 && hauteur > 0 ? largeur * hauteur : -1;
    }
}
