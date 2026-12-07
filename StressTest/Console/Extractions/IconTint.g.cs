// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de HelpersInternes.cs:577 le 2026-12-07 — adaptations : plafond de pixels teintés (v59, lot 2C : 4 Mpx), verbatim sauf visibilité.
// Extrait de HelpersInternes.cs:611 le 2026-12-07 — adaptations : verbatim sauf visibilité (garde anti-bombe de décompression).
// Extrait de HelpersInternes.cs:628 le 2026-12-07 — adaptations : verbatim sauf visibilité (teinte en place à stride, décision 20 : remplit le backbuffer sans copie intermédiaire).
// Extrait de HelpersInternes.cs:655 le 2026-12-07 — adaptations : verbatim sauf visibilité (enveloppe serrée de TeinterLignes, même boucle que les anciens sites).
// Extrait de HelpersInternes.cs:668 le 2026-12-07 — adaptations : verbatim sauf visibilité (scan monochrome à stride, décision 20).
// Extrait de HelpersInternes.cs:700 le 2026-12-07 — adaptations : verbatim sauf visibilité (enveloppe serrée de EstMonochromeLignes, même verdict que l'ancien scan Button).

#nullable enable

using System;

namespace StressConsole.Extractions;

// Logique pure d'IconTintHelper (teinte d'icônes partagée,
// v59 lot 2C ; une passe décision 20) : garde de
// dimensions, boucle de teinte Bgra32 à stride
// (backbuffer) et scan monochrome à stride, plus les
// enveloppes byte[] serrées historiques. Le reste du
// helper (conversion WPF, backbuffer, cache) n'est pas
// extractible sans WPF : il est prouvé par les
// scénarios SEC du StressTest sous Windows.
public static class TeinteIconesExtrait
{
    public const long PixelsMax = 4_000_000;
    public static bool DimensionsAcceptables(int largeur, int hauteur)
    {
        if (largeur <= 0 || hauteur <= 0) return false;
        return (long)largeur * hauteur <= PixelsMax;
    }
    public static void TeinterLignes(Span<byte> tampon, int stride, int largeur, int hauteur, byte bleu, byte vert, byte rouge)
    {
        if (largeur <= 0 || hauteur <= 0 || stride < largeur * 4) return;
        long requis = (long)(hauteur - 1) * stride + (long)largeur * 4;
        if (requis > tampon.Length) return;
        for (int y = 0; y < hauteur; y++)
        {
            Span<byte> ligne = tampon.Slice((int)((long)y * stride), largeur * 4);
            for (int n = 0; n < ligne.Length; n += 4)
            {
                if (ligne[n + 3] > 0)
                {
                    ligne[n] = bleu;
                    ligne[n + 1] = vert;
                    ligne[n + 2] = rouge;
                }
            }
        }
    }
    public static void TeinterPixels(byte[] pixels, byte bleu, byte vert, byte rouge)
        => TeinterLignes(pixels, pixels.Length, pixels.Length / 4, 1, bleu, vert, rouge);
    public static bool EstMonochromeLignes(ReadOnlySpan<byte> tampon, int stride, int largeur, int hauteur)
    {
        if (largeur <= 0 || hauteur <= 0) return true;
        if (stride < largeur * 4) return false;
        long requis = (long)(hauteur - 1) * stride + (long)largeur * 4;
        if (requis > tampon.Length) return false;
        byte? r0 = null, g0 = null, b0 = null;
        for (int y = 0; y < hauteur; y++)
        {
            ReadOnlySpan<byte> ligne = tampon.Slice((int)((long)y * stride), largeur * 4);
            for (int n = 0; n < ligne.Length; n += 4)
            {
                if (ligne[n + 3] == 0) continue;
                if (r0 == null)
                {
                    b0 = ligne[n]; g0 = ligne[n + 1]; r0 = ligne[n + 2];
                }
                else if (ligne[n] != b0 || ligne[n + 1] != g0 || ligne[n + 2] != r0)
                {
                    return false;
                }
            }
        }
        return true;
    }
    public static bool EstMonochromePixels(byte[] pixels)
        => EstMonochromeLignes(pixels, pixels.Length, pixels.Length / 4, 1);
}
