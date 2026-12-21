using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Animations v0.2.4 — logique pure extraite d'AnimationsAjouts.cs
/// (voir extraire.py) : AnimatedText (découpage/mélange des
/// unités), AnimatedNumber (décimales/format), Magnetic (cible
/// élastique bornée), CursorSpotlight (bornes rayon/opacité,
/// distance au périmètre des bordures illuminées), durée de
/// transition. Le rendu WPF (surcouche, halo, ressort) est
/// prouvé sous Windows par ANIM-49..54. v0.2.5 : bornages
/// Magnetic (distance/proximité) et coins bornés du halo,
/// prouvés sous Windows par ANIM-55..62.
/// </summary>
public static class TestsAnimationsAjouts
{
    public static void Test_AnimatedText_DecoupageUnites()
    {
        var unites = AnimationsAjoutsExtrait.DecouperUnites("128 films");
        Cadre.VerifierEgal(9, unites.Count, "« 128 films » = 9 unités");
        Cadre.VerifierEgal("128 films", string.Concat(unites),
            "reconcaténation exacte");
        Cadre.VerifierEgal(0,
            AnimationsAjoutsExtrait.DecouperUnites("").Count,
            "chaîne vide = 0 unité");
        // Paire de substitution (emoji) jamais cassée.
        var emoji = AnimationsAjoutsExtrait.DecouperUnites("a\U0001F600b");
        Cadre.VerifierEgal(3, emoji.Count, "emoji = 1 unité");
        Cadre.VerifierEgal("\U0001F600", emoji[1], "emoji intact");
        // Marque combinante groupée avec sa base.
        var accent = AnimationsAjoutsExtrait.DecouperUnites("e\u0301t\u00e9");
        Cadre.VerifierEgal(3, accent.Count,
            "e + accent combinant = 1 unité");
        Cadre.VerifierEgal("e\u0301", accent[0], "unité combinante intacte");
    }

    public static void Test_AnimatedText_MelangeResolution()
    {
        var unites = AnimationsAjoutsExtrait.DecouperUnites("256 films");
        string debut = AnimationsAjoutsExtrait.MelangerUnites(
            unites, 0, generation: 1, image: 1);
        Cadre.VerifierEgal(unites.Count, debut.Length,
            "longueur conservée au progrès 0");
        for (int i = 0; i < 3; i++)
            Cadre.Verifier(char.IsDigit(debut[i]),
                $"chiffre -> chiffre (position {i} : « {debut} »)");
        Cadre.VerifierEgal(' ', debut[3],
            "espace déjà final, jamais mangé");
        for (int i = 4; i < debut.Length; i++)
            Cadre.Verifier(debut[i] is >= 'a' and <= 'z',
                $"lettre minuscule -> minuscule (position {i} : « {debut} »)");
        string fin = AnimationsAjoutsExtrait.MelangerUnites(
            unites, 1, generation: 1, image: 2);
        Cadre.VerifierEgal("256 films", fin, "progrès 1 = texte exact");
        string moitie = AnimationsAjoutsExtrait.MelangerUnites(
            unites, 0.5, generation: 1, image: 3);
        Cadre.Verifier(moitie.StartsWith("256 ", StringComparison.Ordinal),
            $"première moitié résolue (« {moitie} »)");
    }

    public static void Test_AnimatedText_MelangeFamillesProtegees()
    {
        // Ponctuation, CJK, emoji : finale immédiate.
        var unites = AnimationsAjoutsExtrait.DecouperUnites("Pr\u00eat ! \u4e2d\U0001F600");
        string melange = AnimationsAjoutsExtrait.MelangerUnites(
            unites, 0, generation: 7, image: 1);
        Cadre.Verifier(melange.Contains(" ! "),
            $"ponctuation/espace intacts (« {melange} »)");
        Cadre.Verifier(melange.Contains("\u4e2d"),
            $"CJK intact (« {melange} »)");
        Cadre.Verifier(melange.Contains("\U0001F600"),
            $"emoji intact (« {melange} »)");
        Cadre.Verifier(char.IsUpper(melange[0]),
            $"majuscule -> majuscule (« {melange} »)");
    }

    public static void Test_AnimatedNumber_Decimales()
    {
        Cadre.VerifierEgal(0, AnimationsAjoutsExtrait.Decimales(0), "0");
        Cadre.VerifierEgal(0, AnimationsAjoutsExtrait.Decimales(1000), "entier");
        Cadre.VerifierEgal(1, AnimationsAjoutsExtrait.Decimales(12.5), "12.5");
        Cadre.VerifierEgal(2, AnimationsAjoutsExtrait.Decimales(12.25), "12.25");
        Cadre.VerifierEgal(3, AnimationsAjoutsExtrait.Decimales(-0.125), "-0.125");
        Cadre.VerifierEgal(4, AnimationsAjoutsExtrait.Decimales(1.0 / 3),
            "1/3 plafonné à 4");
        Cadre.VerifierEgal(0, AnimationsAjoutsExtrait.Decimales(double.NaN), "NaN");
        Cadre.VerifierEgal(0,
            AnimationsAjoutsExtrait.Decimales(double.PositiveInfinity), "infini");
        Cadre.VerifierEgal(0, AnimationsAjoutsExtrait.Decimales(1e15),
            "très grand = entier");
    }

    public static void Test_AnimatedNumber_Format()
    {
        var fr = CultureInfo.GetCultureInfo("fr-FR");
        var inv = CultureInfo.InvariantCulture;
        Cadre.VerifierEgal("12,5",
            AnimationsAjoutsExtrait.FormaterNombre(fr, 12.5, 12.5),
            "fr-FR : virgule décimale");
        Cadre.VerifierEgal("1000",
            AnimationsAjoutsExtrait.FormaterNombre(inv, 1000, 1000),
            "entier sans décimales ni séparateur");
        Cadre.VerifierEgal("12.50",
            AnimationsAjoutsExtrait.FormaterNombre(inv, 12.5, 12.25),
            "décimales de la référence conservées pendant le comptage");
        Cadre.VerifierEgal("0",
            AnimationsAjoutsExtrait.FormaterNombre(inv, -0.0, 0),
            "pas de -0");
        Cadre.VerifierEgal("-50",
            AnimationsAjoutsExtrait.FormaterNombre(inv, -50, -50),
            "négatif exact");
    }

    public static void Test_Magnetic_CibleBornee()
    {
        // Bouton 320x56, distance Normal 14.
        var centre = AnimationsAjoutsExtrait.MagnetiqueCible(
            160, 28, 320, 56, 14);
        Cadre.Verifier(centre.X == 0 && centre.Y == 0,
            $"curseur au centre = aucune attraction ({centre})");
        var droite = AnimationsAjoutsExtrait.MagnetiqueCible(
            320, 28, 320, 56, 14);
        Cadre.VerifierPresque(14, droite.X, 0.001, "bord droit = +14");
        Cadre.VerifierPresque(0, droite.Y, 0.001, "bord droit, Y nul");
        var gauche = AnimationsAjoutsExtrait.MagnetiqueCible(
            0, 28, 320, 56, 14);
        Cadre.VerifierPresque(-14, gauche.X, 0.001, "bord gauche = -14");
        // Coin : magnitude totale bornée à la distance.
        var coin = AnimationsAjoutsExtrait.MagnetiqueCible(
            320, 56, 320, 56, 14);
        double magnitude = Math.Sqrt(coin.X * coin.X + coin.Y * coin.Y);
        Cadre.VerifierPresque(14, magnitude, 0.001,
            "coin : magnitude = distance, pas plus");
        // Hors bornes : direction bornée, jamais au-delà.
        var dehors = AnimationsAjoutsExtrait.MagnetiqueCible(
            5000, -5000, 320, 56, 14);
        double magnitudeDehors =
            Math.Sqrt(dehors.X * dehors.X + dehors.Y * dehors.Y);
        Cadre.Verifier(magnitudeDehors <= 14.001,
            $"curseur très loin : magnitude bornée ({magnitudeDehors:F2})");
        // Distance 0 (intensité 0) : immobile.
        var zero = AnimationsAjoutsExtrait.MagnetiqueCible(
            320, 56, 320, 56, 0);
        Cadre.Verifier(zero.X == 0 && zero.Y == 0, "distance 0 = immobile");
    }

    public static void Test_CursorSpotlight_Bornes()
    {
        Cadre.VerifierPresque(220,
            AnimationsAjoutsExtrait.RayonSpotlight(double.NaN), 0.001,
            "rayon NaN = défaut 220");
        Cadre.VerifierPresque(0,
            AnimationsAjoutsExtrait.RayonSpotlight(-50), 0.001,
            "rayon négatif borné à 0");
        Cadre.VerifierPresque(2000,
            AnimationsAjoutsExtrait.RayonSpotlight(1e9), 0.001,
            "rayon énorme plafonné à 2000");
        Cadre.VerifierPresque(160,
            AnimationsAjoutsExtrait.RayonSpotlight(160), 0.001,
            "rayon normal inchangé");
        Cadre.VerifierPresque(0.18,
            AnimationsAjoutsExtrait.OpaciteSpotlight(double.NaN), 0.001,
            "opacité NaN = défaut 0,18");
        Cadre.VerifierPresque(0,
            AnimationsAjoutsExtrait.OpaciteSpotlight(-1), 0.001,
            "opacité négative bornée à 0");
        Cadre.VerifierPresque(1,
            AnimationsAjoutsExtrait.OpaciteSpotlight(5), 0.001,
            "opacité > 1 plafonnée à 1");
        Cadre.VerifierPresque(0.35,
            AnimationsAjoutsExtrait.OpaciteSpotlight(0.35), 0.001,
            "opacité normale inchangée");
    }

    public static void Test_CursorSpotlight_DistancePerimetre()
    {
        // Rectangle (0,0)-(200,100).
        Cadre.VerifierPresque(0,
            AnimationsAjoutsExtrait.DistancePerimetre(0, 50, 0, 0, 200, 100),
            0.001, "sur le bord = 0");
        Cadre.VerifierPresque(50,
            AnimationsAjoutsExtrait.DistancePerimetre(100, 50, 0, 0, 200, 100),
            0.001, "au centre = distance au bord le plus proche");
        Cadre.VerifierPresque(10,
            AnimationsAjoutsExtrait.DistancePerimetre(100, 10, 0, 0, 200, 100),
            0.001, "près du haut, dedans");
        Cadre.VerifierPresque(30,
            AnimationsAjoutsExtrait.DistancePerimetre(230, 50, 0, 0, 200, 100),
            0.001, "dehors à droite");
        Cadre.VerifierPresque(Math.Sqrt(50),
            AnimationsAjoutsExtrait.DistancePerimetre(-5, -5, 0, 0, 200, 100),
            0.001, "dehors au coin = diagonale");
    }

    public static void Test_AnimatedTextDuration_Bornes()
    {
        Cadre.VerifierPresque(450,
            AnimationsAjoutsExtrait.DureeTexteMs(450, 1.0), 0.001,
            "défaut 450 au niveau Normal");
        Cadre.VerifierPresque(450,
            AnimationsAjoutsExtrait.DureeTexteMs(double.NaN, 1.0), 0.001,
            "NaN = défaut 450");
        Cadre.VerifierPresque(0,
            AnimationsAjoutsExtrait.DureeTexteMs(0, 1.0), 0.001,
            "0 = pose directe");
        Cadre.VerifierPresque(5000,
            AnimationsAjoutsExtrait.DureeTexteMs(10000, 1.0), 0.001,
            "plafond 5000");
        Cadre.VerifierPresque(562.5,
            AnimationsAjoutsExtrait.DureeTexteMs(450, 1.25), 0.001,
            "Marquant x1,25");
        Cadre.VerifierPresque(360,
            AnimationsAjoutsExtrait.DureeTexteMs(450, 0.8), 0.001,
            "Subtil x0,8");
    }

    public static void Test_AnimatedText_FuzzMelange()
    {
        var alea = new Random(20261220);
        const string alphabet = "abcXYZ019 \u00e9\u4e2d!";
        for (int essai = 0; essai < 200; essai++)
        {
            int longueur = alea.Next(0, 40);
            var chars = new char[longueur];
            for (int i = 0; i < longueur; i++)
                chars[i] = alphabet[alea.Next(alphabet.Length)];
            string texte = new string(chars);
            var unites = AnimationsAjoutsExtrait.DecouperUnites(texte);
            Cadre.VerifierEgal(texte, string.Concat(unites),
                $"fuzz {essai} : découpage réversible");
            double progres = alea.NextDouble();
            string melange = AnimationsAjoutsExtrait.MelangerUnites(
                unites, progres, essai, essai + 1);
            Cadre.VerifierEgal(texte.Length, melange.Length,
                $"fuzz {essai} : longueur conservée (« {texte} »)");
            int resolues = (int)Math.Floor(progres * unites.Count);
            string prefixe = string.Concat(unites.Take(resolues));
            Cadre.Verifier(melange.StartsWith(prefixe, StringComparison.Ordinal),
                $"fuzz {essai} : préfixe résolu exact");
        }
    }

    public static void Test_MagneticDistance_BornesV025()
    {
        // Posée absolue : le niveau (base) ne module plus.
        Cadre.VerifierPresque(30,
            AnimationsAjoutsExtrait.DistanceMagnetique(30, 8, 1), 0.001,
            "30 posé en Subtil = 30, pas 8");
        Cadre.VerifierPresque(64,
            AnimationsAjoutsExtrait.DistanceMagnetique(200, 14, 1), 0.001,
            "200 borné à 64");
        Cadre.VerifierPresque(0,
            AnimationsAjoutsExtrait.DistanceMagnetique(-10, 14, 1), 0.001,
            "négatif borné à 0");
        // NaN/infini = automatique base x intensité, plafond 44.
        Cadre.VerifierPresque(14,
            AnimationsAjoutsExtrait.DistanceMagnetique(double.NaN, 14, 1), 0.001,
            "NaN = auto Normal 14");
        Cadre.VerifierPresque(8,
            AnimationsAjoutsExtrait.DistanceMagnetique(
                double.PositiveInfinity, 8, 1), 0.001,
            "infini = auto Subtil 8");
        Cadre.VerifierPresque(44,
            AnimationsAjoutsExtrait.DistanceMagnetique(double.NaN, 22, 4), 0.001,
            "auto Marquant x4 plafonné 44");
        Cadre.VerifierPresque(14,
            AnimationsAjoutsExtrait.DistanceMagnetique(double.NaN, 14, double.NaN), 0.001,
            "intensité NaN = 1");
    }

    public static void Test_MagneticProximity_BornesV025()
    {
        Cadre.VerifierPresque(56,
            AnimationsAjoutsExtrait.ProximiteMagnetique(56), 0.001,
            "défaut 56 inchangé");
        Cadre.VerifierPresque(0,
            AnimationsAjoutsExtrait.ProximiteMagnetique(0), 0.001,
            "0 = survol seul");
        Cadre.VerifierPresque(0,
            AnimationsAjoutsExtrait.ProximiteMagnetique(-5), 0.001,
            "négatif borné à 0");
        Cadre.VerifierPresque(400,
            AnimationsAjoutsExtrait.ProximiteMagnetique(1e9), 0.001,
            "huge borné à 400");
        Cadre.VerifierPresque(56,
            AnimationsAjoutsExtrait.ProximiteMagnetique(double.NaN), 0.001,
            "NaN = défaut 56");
        Cadre.VerifierPresque(56,
            AnimationsAjoutsExtrait.ProximiteMagnetique(
                double.PositiveInfinity), 0.001,
            "infini = défaut 56");
    }

    public static void Test_CoinsBornes_HaloAnneauV025()
    {
        // Halo Glow : +5 sur le CornerRadius réel.
        var halo = AnimationsAjoutsExtrait.CoinsBornes(
            18, 18, 18, 18, 320, 80, delta: 5);
        Cadre.VerifierPresque(23, halo.TL, 0.001, "Glow 18 + 5 = 23");
        // Anneau Ring asymétrique : -1 par coin.
        var anneau = AnimationsAjoutsExtrait.CoinsBornes(
            20, 4, 20, 4, 320, 80, delta: -1);
        Cadre.VerifierPresque(19, anneau.TL, 0.001, "Ring TL 20 - 1");
        Cadre.VerifierPresque(3, anneau.TR, 0.001, "Ring TR 4 - 1");
        Cadre.VerifierPresque(19, anneau.BR, 0.001, "Ring BR 20 - 1");
        Cadre.VerifierPresque(3, anneau.BL, 0.001, "Ring BL 4 - 1");
        // Bornes : moitié du petit côté, jamais négatif, non fini = 0.
        var borne = AnimationsAjoutsExtrait.CoinsBornes(
            500, -3, double.NaN, double.PositiveInfinity, 320, 80, delta: 5);
        Cadre.VerifierPresque(40, borne.TL, 0.001, "plafond moitié hauteur");
        Cadre.VerifierPresque(2, borne.TR, 0.001, "-3 + 5 borné bas");
        Cadre.VerifierPresque(5, borne.BR, 0.001, "NaN = 0 + delta");
        Cadre.VerifierPresque(5, borne.BL, 0.001, "infini = 0 + delta");
    }
}
