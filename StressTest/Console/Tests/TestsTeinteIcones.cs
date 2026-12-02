using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// IconTintHelper — logique pure (v59, lot 2C) : garde de
/// dimensions anti-bombe de décompression, boucle de teinte
/// Bgra32 identique aux anciens sites, scan monochrome identique
/// à l'ancien ButtonCustom. La conversion WPF et le cache sont
/// prouvés par les scénarios SEC-19 du StressTest (Windows).
/// </summary>
public static class TestsTeinteIcones
{
    // Ancienne boucle des sites de teinte (copie d'avant le lot 2C,
    // oracle d'équivalence) : tampon réel = multiple de 4 octets.
    private static void AncienneTeinte(byte[] pixels, byte b, byte g, byte r)
    {
        for (int n = 0; n < pixels.Length; n += 4)
        {
            if (pixels[n + 3] > 0)
            {
                pixels[n] = b;
                pixels[n + 1] = g;
                pixels[n + 2] = r;
            }
        }
    }

    private static bool AncienMonochrome(byte[] pixels)
    {
        byte? r0 = null, g0 = null, b0 = null;
        for (int n = 0; n < pixels.Length; n += 4)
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

    public static void Test_Teinte_Dimensions()
    {
        Cadre.VerifierEgal(4_000_000L, TeinteIconesExtrait.PixelsMax, "Plafond = 4 Mpx");
        Cadre.Verifier(TeinteIconesExtrait.DimensionsAcceptables(1, 1), "1x1 accepté");
        Cadre.Verifier(TeinteIconesExtrait.DimensionsAcceptables(2000, 2000), "2000x2000 = 4 Mpx exact accepté");
        Cadre.Verifier(!TeinteIconesExtrait.DimensionsAcceptables(2001, 2000), "2001x2000 refusé");
        Cadre.Verifier(!TeinteIconesExtrait.DimensionsAcceptables(2000, 2001), "2000x2001 refusé");
        Cadre.Verifier(TeinteIconesExtrait.DimensionsAcceptables(4_000_000, 1), "4000000x1 accepté");
        Cadre.Verifier(!TeinteIconesExtrait.DimensionsAcceptables(4_000_001, 1), "4000001x1 refusé");
        Cadre.Verifier(!TeinteIconesExtrait.DimensionsAcceptables(50000, 50000),
            "50000x50000 (bombe de décompression) refusé");
        Cadre.Verifier(!TeinteIconesExtrait.DimensionsAcceptables(int.MaxValue, int.MaxValue),
            "int.MaxValue x int.MaxValue refusé sans débordement (produit en long)");
        Cadre.Verifier(!TeinteIconesExtrait.DimensionsAcceptables(0, 10), "Largeur 0 refusée");
        Cadre.Verifier(!TeinteIconesExtrait.DimensionsAcceptables(10, 0), "Hauteur 0 refusée");
        Cadre.Verifier(!TeinteIconesExtrait.DimensionsAcceptables(-5, 10), "Largeur négative refusée");
    }

    public static void Test_Teinte_Pixels()
    {
        // 4 pixels : opaque noir, transparent coloré, semi-transparent, opaque rouge.
        byte[] pixels = { 0, 0, 0, 255, 10, 20, 30, 0, 1, 2, 3, 128, 0, 0, 255, 255 };
        TeinteIconesExtrait.TeinterPixels(pixels, 40, 50, 60);
        byte[] attendu = { 40, 50, 60, 255, 10, 20, 30, 0, 40, 50, 60, 128, 40, 50, 60, 255 };
        Cadre.Verifier(pixels.SequenceEqual(attendu),
            $"Teinte (B40 G50 R60) : opaque et semi teintés alpha gardé, transparent inchangé ; " +
            $"obtenu [{string.Join(",", pixels)}]");

        var rnd = new Random(73);
        for (int i = 0; i < 1000; i++)
        {
            int nbPixels = rnd.Next(0, 200);
            byte[] a = new byte[nbPixels * 4];
            rnd.NextBytes(a);
            byte[] b = (byte[])a.Clone();
            byte tb = (byte)rnd.Next(256), tg = (byte)rnd.Next(256), tr = (byte)rnd.Next(256);
            TeinteIconesExtrait.TeinterPixels(a, tb, tg, tr);
            AncienneTeinte(b, tb, tg, tr);
            Cadre.Verifier(a.SequenceEqual(b),
                $"Fuzz #{i} ({nbPixels} pixels, teinte {tb},{tg},{tr}) : pixels différents de l'ancienne boucle");
        }

        byte[] impair = { 1, 2, 3, 255, 9, 9 };
        TeinteIconesExtrait.TeinterPixels(impair, 7, 8, 9);
        Cadre.Verifier(impair.SequenceEqual(new byte[] { 7, 8, 9, 255, 9, 9 }),
            "Tampon de longueur impaire : pas de crash, pixel partiel final inchangé");
    }

    public static void Test_Teinte_Monochrome()
    {
        Cadre.Verifier(TeinteIconesExtrait.EstMonochromePixels(Array.Empty<byte>()),
            "Tampon vide : monochrome (ancien verdict)");
        Cadre.Verifier(TeinteIconesExtrait.EstMonochromePixels(new byte[] { 10, 20, 30, 0, 1, 2, 3, 0 }),
            "Entièrement transparent : monochrome (ancien verdict, teinter ne change rien)");
        Cadre.Verifier(TeinteIconesExtrait.EstMonochromePixels(new byte[] { 0, 0, 0, 255, 9, 9, 9, 0, 0, 0, 0, 128 }),
            "Une seule couleur opaque (alphas différents) : monochrome");
        Cadre.Verifier(!TeinteIconesExtrait.EstMonochromePixels(new byte[] { 0, 0, 0, 255, 0, 0, 255, 255 }),
            "Deux couleurs opaques : pas monochrome");

        var rnd = new Random(79);
        for (int i = 0; i < 1000; i++)
        {
            int nbPixels = rnd.Next(0, 100);
            byte[] p = new byte[nbPixels * 4];
            // Palette réduite pour obtenir souvent des monochromes.
            for (int n = 0; n < p.Length; n += 4)
            {
                p[n] = (byte)(rnd.Next(2) * 40);
                p[n + 1] = (byte)(rnd.Next(2) * 40);
                p[n + 2] = (byte)(rnd.Next(2) * 40);
                p[n + 3] = (byte)(rnd.Next(3) * 100);
            }
            Cadre.VerifierEgal(AncienMonochrome(p), TeinteIconesExtrait.EstMonochromePixels(p),
                $"Fuzz #{i} ({nbPixels} pixels) : verdict différent de l'ancien scan");
        }
    }
}
