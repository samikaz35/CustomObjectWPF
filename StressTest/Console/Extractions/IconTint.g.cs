// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de HelpersInternes.cs:280 le 2026-12-05 — adaptations : plafond de pixels teintés (v59, lot 2C : 4 Mpx), verbatim sauf visibilité.
// Extrait de HelpersInternes.cs:314 le 2026-12-05 — adaptations : verbatim sauf visibilité (garde anti-bombe de décompression).
// Extrait de HelpersInternes.cs:328 le 2026-12-05 — adaptations : verbatim sauf visibilité (même boucle que les anciens sites).
// Extrait de HelpersInternes.cs:348 le 2026-12-05 — adaptations : verbatim sauf visibilité (même verdict que l'ancien scan Button).

#nullable enable

using System;

namespace StressConsole.Extractions;

// Logique pure d'IconTintHelper (teinte d'icônes partagée,
// v59 lot 2C) : garde de dimensions, boucle de teinte Bgra32
// et scan monochrome. Le reste du helper (conversion WPF,
// cache) n'est pas extractible sans WPF : il est prouvé par
// les scénarios SEC du StressTest sous Windows.
public static class TeinteIconesExtrait
{
    public const long PixelsMax = 4_000_000;
    public static bool DimensionsAcceptables(int largeur, int hauteur)
    {
        if (largeur <= 0 || hauteur <= 0) return false;
        return (long)largeur * hauteur <= PixelsMax;
    }
    public static void TeinterPixels(byte[] pixels, byte bleu, byte vert, byte rouge)
    {
        for (int n = 0; n + 3 < pixels.Length; n += 4)
        {
            if (pixels[n + 3] > 0)
            {
                pixels[n] = bleu;
                pixels[n + 1] = vert;
                pixels[n + 2] = rouge;
            }
        }
    }
    public static bool EstMonochromePixels(byte[] pixels)
    {
        byte? r0 = null, g0 = null, b0 = null;
        for (int n = 0; n + 3 < pixels.Length; n += 4)
        {
            if (pixels[n + 3] == 0) continue;
            if (r0 == null)
            {
                b0 = pixels[n]; g0 = pixels[n + 1]; r0 = pixels[n + 2];
            }
            else if (pixels[n] != b0 || pixels[n + 1] != g0 || pixels[n + 2] != r0)
            {
                return false;
            }
        }
        return true;
    }
}
