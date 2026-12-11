using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// ProgressBarCustom / CircularProgressBarCustom : coercition de
/// Value (v57, W3). Avant la v57, Value n'était pas coercée :
/// 150, NaN ou +infini restaient relus tels quels pendant que
/// l'affichage bornait le ratio en silence. La coercition v57
/// borne dans [lo, hi] où lo = Minimum (NaN -> 0) et hi = Maximum
/// (NaN -> lo), hi ramené à lo s'il passe en dessous. Une borne
/// infinie est ouverte (VAL-05) : elle ne borne pas de son côté,
/// et une pose non finie garde la valeur effective précédente.
/// Minimum et
/// Maximum eux-mêmes ne sont pas réécrits (la source d'un Binding
/// garde sa valeur).
/// </summary>
public static class TestsProgressBar
{
    public static void Test_Progress_CoercitionBornes()
    {
        Cadre.VerifierEgal(100.0, ProgressBarExtrait.CoerceBarre(150, 0, 100), "150 -> Maximum 100");
        Cadre.VerifierEgal(0.0, ProgressBarExtrait.CoerceBarre(-20, 0, 100), "-20 -> Minimum 0");
        Cadre.VerifierEgal(50.0, ProgressBarExtrait.CoerceBarre(50, 0, 100), "50 inchangée");
        Cadre.VerifierEgal(0.0, ProgressBarExtrait.CoerceBarre(double.NaN, 0, 100), "NaN -> Minimum");
        Cadre.VerifierEgal(100.0, ProgressBarExtrait.CoerceBarre(double.PositiveInfinity, 0, 100), "+Infini -> Maximum");
        Cadre.VerifierEgal(0.0, ProgressBarExtrait.CoerceBarre(double.NegativeInfinity, 0, 100), "-Infini -> Minimum");
        Cadre.VerifierEgal(10.0, ProgressBarExtrait.CoerceBarre(double.NaN, 10, 20), "NaN -> Minimum 10");
        Cadre.VerifierEgal(10.0, ProgressBarExtrait.CoerceBarre(5, 10, 20), "5 sous [10,20] -> 10");
        Cadre.VerifierEgal(20.0, ProgressBarExtrait.CoerceBarre(25, 10, 20), "25 au-dessus de [10,20] -> 20");
    }

    public static void Test_Progress_BornesDegeneratees()
    {
        // Minimum NaN : lo retombe sur le défaut 0.
        Cadre.VerifierEgal(0.0, ProgressBarExtrait.CoerceBarre(-5, double.NaN, 100), "Minimum NaN : lo = 0");
        Cadre.VerifierEgal(50.0, ProgressBarExtrait.CoerceBarre(50, double.NaN, 100), "Minimum NaN : 50 gardée");
        // Maximum NaN : hi = lo (intervalle réduit à un point).
        Cadre.VerifierEgal(30.0, ProgressBarExtrait.CoerceBarre(80, 30, double.NaN), "Maximum NaN : hi = lo = 30");
        Cadre.VerifierEgal(30.0, ProgressBarExtrait.CoerceBarre(10, 30, double.NaN), "Maximum NaN : 10 -> 30");
        // Bornes inversées : hi ramené à lo, Value = Minimum.
        Cadre.VerifierEgal(80.0, ProgressBarExtrait.CoerceBarre(50, 80, 20), "Minimum 80 > Maximum 20 : Value = 80");
        Cadre.VerifierEgal(80.0, ProgressBarExtrait.CoerceBarre(200, 80, 20), "Bornes inversées : 200 -> 80");
        // Bornes infinies (VAL-05, round 5) : une borne infinie
        // est « ouverte » — elle ne borne pas de son côté (avant,
        // l'assainissement ramenait Maximum=+Infini à Minimum et
        // écrasait Value à 0). NaN reste assaini (lo -> 0, hi ->
        // lo). Une pose non finie contre une borne ouverte garde
        // la valeur effective précédente : jamais de Value
        // infinie relisible.
        Cadre.VerifierEgal(50.0, ProgressBarExtrait.CoerceBarre(50, double.NegativeInfinity, double.PositiveInfinity),
            "Bornes ±Infini ouvertes : 50 gardée");
        Cadre.VerifierEgal(-50.0, ProgressBarExtrait.CoerceBarre(-50, double.NegativeInfinity, 100),
            "Minimum -Infini ouvert : -50 gardée");
        Cadre.VerifierEgal(500.0, ProgressBarExtrait.CoerceBarre(500, 0, double.PositiveInfinity),
            "Maximum +Infini ouvert : 500 gardée");
        Cadre.VerifierEgal(50.0,
            ProgressBarExtrait.CoerceBarre(double.PositiveInfinity, 0, double.PositiveInfinity, 50),
            "Pose +Infini contre Maximum +Infini : précédente 50 gardée");
        Cadre.VerifierEgal(50.0,
            ProgressBarExtrait.CoerceBarre(double.NegativeInfinity, double.NegativeInfinity, 100, 50),
            "Pose -Infini contre Minimum -Infini : précédente 50 gardée");
        Cadre.VerifierEgal(0.0,
            ProgressBarExtrait.CoerceBarre(double.PositiveInfinity, 0, double.PositiveInfinity),
            "Pose +Infini sans précédente finie connue : repli 0 (fini)");
        Cadre.VerifierEgal(0.0, ProgressBarExtrait.CoerceBarre(double.NaN, double.NegativeInfinity, 100),
            "NaN avec lo ouvert : repli 0 (lo non fini)");
        Cadre.VerifierEgal(50.0, ProgressBarExtrait.CoerceBarre(50, double.PositiveInfinity, 100, 50),
            "Minimum +Infini : hi ramené à lo, pose finie sous lo -> précédente gardée");
        // Barre = anneau sur les bornes ouvertes aussi (RA5.8).
        Cadre.VerifierEgal(
            ProgressBarExtrait.CoerceBarre(double.PositiveInfinity, 0, double.PositiveInfinity, 50),
            ProgressBarExtrait.CoerceAnneau(double.PositiveInfinity, 0, double.PositiveInfinity, 50),
            "Bornes ouvertes : barre = anneau");
    }

    public static void Test_Progress_RatioAntiDebordement()
    {
        // Audit 2026-12-05 : Minimum=-1e308, Maximum=1e308 donnait
        // range=+Infini puis ratio NaN (« -2147483648 % »).
        Cadre.VerifierEgal(1.0, ProgressBarExtrait.RatioProgressionBarre(1e308, -1e308, 1e308),
            "Ratio(1e308, -1e308, 1e308) = 1");
        Cadre.VerifierEgal(0.5, ProgressBarExtrait.RatioProgressionBarre(0, -1e308, 1e308),
            "Ratio(0, -1e308, 1e308) = 0.5");
        Cadre.VerifierEgal(0.0, ProgressBarExtrait.RatioProgressionBarre(-1e308, -1e308, 1e308),
            "Ratio(-1e308, -1e308, 1e308) = 0");
        // Plage nulle : barre pleine (parité ProgressBar de base).
        Cadre.VerifierEgal(1.0, ProgressBarExtrait.RatioProgressionBarre(50, 50, 50),
            "Maximum == Minimum : ratio 1 (pleine)");
        // Arrondi AwayFromZero : 42.5 % -> 43 %.
        Cadre.VerifierEgal("43%", ProgressBarExtrait.TextePourcentageBarre(42.5, 0, 100),
            "42.5 % arrondi AwayFromZero -> 43 %");
        Cadre.VerifierEgal("100%", ProgressBarExtrait.TextePourcentageBarre(1e308, -1e308, 1e308),
            "Débordement fini : 100 %, jamais -2147483648 %");
        // Barre = anneau sur le ratio aussi (RA5.8).
        Cadre.VerifierEgal(
            ProgressBarExtrait.RatioProgressionBarre(1e308, -1e308, 1e308),
            ProgressBarExtrait.RatioProgressionAnneau(1e308, -1e308, 1e308),
            "Ratio barre = anneau sur débordement");
    }

    public static void Test_Progress_BarreEgaleAnneauFuzz()
    {
        // RA5.8 : un même défaut partout — barre et anneau partagent
        // la même coercition, vérifiée sur fuzz borné.
        foreach (double v in Cadre.FuzzDoubles(71, 5000))
        {
            double barre = ProgressBarExtrait.CoerceBarre(v, 0, 100);
            double anneau = ProgressBarExtrait.CoerceAnneau(v, 0, 100);
            Cadre.Verifier(barre == anneau && barre >= 0 && barre <= 100 && !double.IsNaN(barre),
                $"Coerce({v}) : barre={barre}, anneau={anneau}, attendu égaux dans [0,100]");
        }
        var rnd = new Random(72);
        for (int i = 0; i < 2000; i++)
        {
            double min = (rnd.NextDouble() - 0.5) * 400;
            double max = (rnd.NextDouble() - 0.5) * 400;
            double v = (rnd.NextDouble() - 0.5) * 800;
            double lo = min;
            double hi = max < lo ? lo : max;
            double r = ProgressBarExtrait.CoerceBarre(v, min, max);
            Cadre.Verifier(r >= lo && r <= hi && !double.IsNaN(r),
                $"Bornes [{min},{max}], v={v} : attendu dans [{lo},{hi}], obtenu {r}");
            Cadre.VerifierEgal(r, ProgressBarExtrait.CoerceAnneau(v, min, max),
                $"Barre = anneau pour bornes [{min},{max}], v={v}");
        }
    }
}
