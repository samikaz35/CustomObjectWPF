using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// IconTintHelper — logique pure (v59, lot 2C) : garde de
/// dimensions anti-bombe de décompression, boucle de teinte
/// Bgra32 identique aux anciens sites, scan monochrome identique
/// à l'ancien ButtonCustom. Décision 20 (une passe) : boucle à
/// stride du backbuffer prouvée différentiellement contre
/// l'ancien enchaînement (byte[] intermédiaire + recopie), et
/// allocations mesurées (GC.GetAllocatedBytesForCurrentThread).
/// La conversion WPF, le backbuffer réel et le cache sont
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
    // ------------------------------------------------------------------
    // Décision 20 — une passe : différentiel ancien/nouveau + allocations.
    // Les deux pipelines simulés consomment les mêmes pixels Bgra32
    // « convertis » (dans la librairie, la conversion est celle de
    // FormatConvertedBitmap, inchangée ; les oracles ci-dessous la
    // simulent pour Rgb24/Pbgra32) : seul le nombre de copies change.
    // Ancien : byte[] intermédiaire (CopyPixels), teinte, recopie
    // (BitmapSource.Create). Nouveau : copie directe dans le tampon
    // final à stride (backbuffer), teinte en place par TeinterLignes.
    // ------------------------------------------------------------------

    private static byte[] ConvertirRgb24VersBgra32(byte[] rgb24)
    {
        byte[] bgra = new byte[rgb24.Length / 3 * 4];
        for (int s = 0, d = 0; s + 2 < rgb24.Length; s += 3, d += 4)
        {
            bgra[d] = rgb24[s + 2]; bgra[d + 1] = rgb24[s + 1]; bgra[d + 2] = rgb24[s];
            bgra[d + 3] = 255;
        }
        return bgra;
    }

    private static byte[] ConvertirPbgra32VersBgra32(byte[] pbgra)
    {
        // Dé-prémultiplication : alpha 0 -> pixel nul, sinon
        // canal * 255 / alpha borné à 255 (arrondi au plus proche).
        byte[] bgra = new byte[pbgra.Length];
        for (int n = 0; n + 3 < pbgra.Length; n += 4)
        {
            int a = pbgra[n + 3];
            bgra[n + 3] = (byte)a;
            if (a == 0) continue;
            for (int c = 0; c < 3; c++)
                bgra[n + c] = (byte)Math.Min(255, (pbgra[n + c] * 255 + a / 2) / a);
        }
        return bgra;
    }

    private static byte[] AncienPipeline(byte[] convertis, byte b, byte g, byte r)
    {
        byte[] intermediaire = (byte[])convertis.Clone();
        TeinteIconesExtrait.TeinterPixels(intermediaire, b, g, r);
        return (byte[])intermediaire.Clone();
    }

    private static (byte[] Tampon, int Stride) NouveauPipeline(
        byte[] convertis, int largeur, int hauteur, int remplissage, byte b, byte g, byte r)
    {
        int stride = largeur * 4 + remplissage;
        byte[] tampon = new byte[stride * hauteur];
        for (int y = 0; y < hauteur; y++)
            Array.Copy(convertis, y * largeur * 4, tampon, y * stride, largeur * 4);
        TeinteIconesExtrait.TeinterLignes(tampon, stride, largeur, hauteur, b, g, r);
        return (tampon, stride);
    }

    private static byte[] LireSerre(byte[] tampon, int stride, int largeur, int hauteur)
    {
        byte[] serre = new byte[largeur * 4 * hauteur];
        for (int y = 0; y < hauteur; y++)
            Array.Copy(tampon, y * stride, serre, y * largeur * 4, largeur * 4);
        return serre;
    }

    public static void Test_Teinte_UnePasse_Differentiel()
    {
        (string Nom, int Largeur, int Hauteur, byte[] Convertis)[] fixtures =
        {
            ("Bgra32 alpha partiel 4x2", 4, 2, new byte[]
            {
                0, 0, 0, 255, 10, 20, 30, 128, 200, 100, 50, 1, 9, 9, 9, 0,
                255, 255, 255, 254, 1, 2, 3, 64, 0, 0, 255, 255, 40, 40, 40, 0,
            }),
            ("Rgb24 3x2", 3, 2, ConvertirRgb24VersBgra32(new byte[]
            {
                255, 0, 0, 0, 255, 0, 0, 0, 255,
                10, 20, 30, 200, 150, 100, 0, 0, 0,
            })),
            ("Pbgra32 alpha partiel 3x2", 3, 2, ConvertirPbgra32VersBgra32(new byte[]
            {
                0, 0, 128, 128, 64, 64, 64, 128, 255, 255, 255, 255,
                10, 20, 30, 0, 1, 1, 1, 64, 0, 0, 0, 255,
            })),
            ("Tout transparent 4x3", 4, 3, new byte[]
            {
                10, 20, 30, 0, 200, 100, 50, 0, 1, 2, 3, 0, 255, 255, 255, 0,
                9, 8, 7, 0, 6, 5, 4, 0, 3, 2, 1, 0, 0, 0, 0, 0,
                111, 222, 33, 0, 44, 55, 66, 0, 77, 88, 99, 0, 12, 34, 56, 0,
            }),
            ("1x1 opaque", 1, 1, new byte[] { 5, 6, 7, 255 }),
            ("1x1 transparent", 1, 1, new byte[] { 5, 6, 7, 0 }),
            ("1x1 alpha 1", 1, 1, new byte[] { 250, 251, 252, 1 }),
        };

        foreach ((string nom, int largeur, int hauteur, byte[] convertis) in fixtures)
        {
            byte[] attendu = AncienPipeline(convertis, 40, 50, 60);
            foreach (int remplissage in new[] { 0, 16, 4 })
            {
                (byte[] tampon, int stride) = NouveauPipeline(
                    convertis, largeur, hauteur, remplissage, 40, 50, 60);
                byte[] obtenu = LireSerre(tampon, stride, largeur, hauteur);
                Cadre.Verifier(obtenu.SequenceEqual(attendu),
                    $"{nom} (remplissage {remplissage}) : pixels une-passe différents de l'ancien pipeline ; " +
                    $"attendu [{string.Join(",", attendu)}], obtenu [{string.Join(",", obtenu)}]");
            }
            // Verdict monochrome : stride et serré concordent
            // (copie rembourrée NON teintée : teinter rendrait
            // tout monochrome).
            int strideMono = largeur * 4 + 16;
            byte[] tamponMono = new byte[strideMono * hauteur];
            for (int y = 0; y < hauteur; y++)
                Array.Copy(convertis, y * largeur * 4, tamponMono, y * strideMono, largeur * 4);
            Cadre.VerifierEgal(
                TeinteIconesExtrait.EstMonochromePixels(convertis),
                TeinteIconesExtrait.EstMonochromeLignes(tamponMono, strideMono, largeur, hauteur),
                $"{nom} : verdict monochrome à stride différent du serré");
        }

        // Le remplissage de fin de ligne n'est jamais touché.
        byte[] convertis2x2 = { 0, 0, 0, 255, 0, 0, 0, 255, 0, 0, 0, 255, 0, 0, 0, 255 };
        (byte[] tamponRempli, int strideRempli) = NouveauPipeline(convertis2x2, 2, 2, 16, 1, 2, 3);
        for (int y = 0; y < 2; y++)
            for (int k = 8; k < strideRempli; k++)
                Cadre.VerifierEgal((byte)0, tamponRempli[y * strideRempli + k],
                    $"Remplissage ligne {y} octet {k} modifié par la teinte");

        // Bornes incohérentes : aucun crash, rien touché (teinte) ;
        // verdict faux, côté sûr (monochrome).
        byte[] petit = { 1, 2, 3, 255 };
        TeinteIconesExtrait.TeinterLignes(petit, 2, 1, 1, 9, 9, 9);
        Cadre.Verifier(petit.SequenceEqual(new byte[] { 1, 2, 3, 255 }),
            "Stride trop court : la teinte a touché le tampon");
        TeinteIconesExtrait.TeinterLignes(petit, 4, 4, 4, 9, 9, 9);
        Cadre.Verifier(petit.SequenceEqual(new byte[] { 1, 2, 3, 255 }),
            "Tampon trop petit : la teinte a touché le tampon");
        Cadre.Verifier(!TeinteIconesExtrait.EstMonochromeLignes(petit, 2, 1, 1),
            "Stride trop court : verdict monochrome vrai, attendu faux (côté sûr)");
        Cadre.Verifier(TeinteIconesExtrait.EstMonochromeLignes(ReadOnlySpan<byte>.Empty, 0, 0, 0),
            "Dimensions nulles : verdict monochrome faux, attendu vrai (tampon vide)");

        // Cas limites de stride (re-vérification adverse
        // 2026-12-06) : tampon exactement requis (dernière ligne
        // sans remplissage), remplissage non multiple de 4, et
        // remplissage « hostile » (octets qui ressemblent à un
        // pixel opaque d'une autre couleur : ignorés par la
        // teinte et par le scan monochrome).
        {
            int largeur = 3, hauteur = 2, stride = largeur * 4 + 6;
            int requis = (hauteur - 1) * stride + largeur * 4;
            byte[] exact = new byte[requis];
            new Random(103).NextBytes(exact);
            // Remplissage hostile entre les lignes.
            for (int k = largeur * 4; k < stride; k++) exact[k] = 0xEE;
            byte[] attenduExact = AncienPipeline(LireSerre(exact, stride, largeur, hauteur), 40, 50, 60);
            byte[] copieExact = (byte[])exact.Clone();
            TeinteIconesExtrait.TeinterLignes(copieExact, stride, largeur, hauteur, 40, 50, 60);
            Cadre.Verifier(LireSerre(copieExact, stride, largeur, hauteur).SequenceEqual(attenduExact),
                "Tampon exact (stride +6, dernière ligne sans remplissage) : pixels différents");
            for (int k = largeur * 4; k < stride; k++)
                Cadre.VerifierEgal((byte)0xEE, copieExact[k], $"Remplissage hostile octet {k} modifié");
            Cadre.VerifierEgal(
                TeinteIconesExtrait.EstMonochromePixels(LireSerre(exact, stride, largeur, hauteur)),
                TeinteIconesExtrait.EstMonochromeLignes(exact, stride, largeur, hauteur),
                "Remplissage hostile : verdict monochrome différent du serré (remplissage lu ?)");
        }

        // Fuzz différentiel à stride aléatoire.
        var rnd = new Random(97);
        for (int i = 0; i < 500; i++)
        {
            int largeur = rnd.Next(1, 40);
            int hauteur = rnd.Next(1, 40);
            byte[] convertis = new byte[largeur * hauteur * 4];
            rnd.NextBytes(convertis);
            byte tb = (byte)rnd.Next(256), tg = (byte)rnd.Next(256), tr = (byte)rnd.Next(256);
            byte[] attendu = AncienPipeline(convertis, tb, tg, tr);
            (byte[] tampon, int stride) = NouveauPipeline(
                convertis, largeur, hauteur, rnd.Next(0, 5) * 4, tb, tg, tr);
            Cadre.Verifier(LireSerre(tampon, stride, largeur, hauteur).SequenceEqual(attendu),
                $"Fuzz #{i} ({largeur}x{hauteur}) : pixels une-passe différents de l'ancien pipeline");
            Cadre.VerifierEgal(
                TeinteIconesExtrait.EstMonochromePixels(convertis),
                TeinteIconesExtrait.EstMonochromeLignes(convertis, largeur * 4, largeur, hauteur),
                $"Fuzz #{i} ({largeur}x{hauteur}) : verdict monochrome à stride différent du serré");
        }
    }

    public static void Test_Teinte_UnePasse_Allocations()
    {
        const int largeur = 256, hauteur = 256;
        int octets = largeur * hauteur * 4;
        byte[] convertis = new byte[octets];
        new Random(101).NextBytes(convertis);

        // Échauffement JIT des deux pipelines.
        _ = AncienPipeline(convertis, 10, 20, 30);
        _ = NouveauPipeline(convertis, largeur, hauteur, 16, 10, 20, 30);

        long avantAncien = GC.GetAllocatedBytesForCurrentThread();
        byte[] resultatAncien = AncienPipeline(convertis, 10, 20, 30);
        long allocationsAncien = GC.GetAllocatedBytesForCurrentThread() - avantAncien;

        long avantNouveau = GC.GetAllocatedBytesForCurrentThread();
        (byte[] tamponNouveau, int strideNouveau) = NouveauPipeline(convertis, largeur, hauteur, 16, 10, 20, 30);
        long allocationsNouveau = GC.GetAllocatedBytesForCurrentThread() - avantNouveau;

        Console.WriteLine(
            $"  [mesure] Teinte 256x256 (tampon final {octets} octets) : " +
            $"ancien pipeline {allocationsAncien} octets alloués, une passe {allocationsNouveau} octets alloués");

        Cadre.Verifier(LireSerre(tamponNouveau, strideNouveau, largeur, hauteur).SequenceEqual(resultatAncien),
            "256x256 : pixels une-passe différents de l'ancien pipeline");
        Cadre.Verifier(allocationsNouveau < 2L * octets,
            $"Une passe : {allocationsNouveau} octets alloués, borne < {2L * octets} (2x le tampon final)");
        Cadre.Verifier(allocationsNouveau < allocationsAncien,
            $"Une passe : {allocationsNouveau} octets alloués, pas moins que l'ancien pipeline ({allocationsAncien})");
    }

}
