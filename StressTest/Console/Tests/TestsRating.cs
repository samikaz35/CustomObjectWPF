using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// RatingCustom.ClampAndSnap / CoerceMaximum : bornage [0, Maximum],
/// arrondi au pas (1 ou 0,5) en AwayFromZero, NaN -> 0.
/// </summary>
public static class TestsRating
{
    private static string N(double v) => v.ToString("R", CultureInfo.InvariantCulture);

    public static void Test_Rating_BornesEtPas_Fuzz()
    {
        foreach (int maximum in new[] { 1, 2, 5, 10 })
        {
            foreach (bool demi in new[] { false, true })
            {
                double pas = demi ? 0.5 : 1.0;
                foreach (double v in Cadre.FuzzDoubles(7, 4000))
                {
                    double r = RatingExtrait.ClampAndSnap(v, maximum, demi);
                    Cadre.Verifier(!double.IsNaN(r) && r >= 0 && r <= maximum,
                        $"ClampAndSnap({N(v)}, Maximum={maximum}, demi={demi}) : attendu dans [0,{maximum}], obtenu {N(r)}");
                    double k = r / pas;
                    Cadre.Verifier(Math.Abs(k - Math.Round(k)) < 1e-9,
                        $"ClampAndSnap({N(v)}, Maximum={maximum}, demi={demi}) : attendu multiple de {N(pas)}, obtenu {N(r)}");
                    Cadre.VerifierEgal(r, RatingExtrait.ClampAndSnap(r, maximum, demi),
                        $"Idempotence ClampAndSnap({N(v)}, Maximum={maximum}, demi={demi})");
                }
            }
        }
    }

    public static void Test_Rating_ArrondiAwayFromZero()
    {
        Cadre.VerifierEgal(3.0, RatingExtrait.ClampAndSnap(2.5, 5, false), "2.5 entier -> 3 (AwayFromZero, pas bancaire)");
        Cadre.VerifierEgal(2.0, RatingExtrait.ClampAndSnap(2.4, 5, false), "2.4 entier");
        Cadre.VerifierEgal(3.0, RatingExtrait.ClampAndSnap(2.6, 5, false), "2.6 entier");
        Cadre.VerifierEgal(4.5, RatingExtrait.ClampAndSnap(4.25, 5, true), "4.25 demi -> 4.5 (exemple documenté)");
        Cadre.VerifierEgal(4.0, RatingExtrait.ClampAndSnap(4.24, 5, true), "4.24 demi");
        Cadre.VerifierEgal(0.5, RatingExtrait.ClampAndSnap(0.25, 5, true), "0.25 demi -> 0.5");
        Cadre.VerifierEgal(0.0, RatingExtrait.ClampAndSnap(0.24, 5, true), "0.24 demi");
        Cadre.VerifierEgal(5.0, RatingExtrait.ClampAndSnap(4.9, 5, false), "4.9 entier -> 5");
    }

    public static void Test_Rating_NaNEtInfinis()
    {
        Cadre.VerifierEgal(0.0, RatingExtrait.ClampAndSnap(double.NaN, 5, false), "NaN -> 0");
        Cadre.VerifierEgal(0.0, RatingExtrait.ClampAndSnap(double.NaN, 5, true), "NaN demi -> 0");
        Cadre.VerifierEgal(5.0, RatingExtrait.ClampAndSnap(double.PositiveInfinity, 5, false), "+Infini -> Maximum");
        Cadre.VerifierEgal(0.0, RatingExtrait.ClampAndSnap(double.NegativeInfinity, 5, false), "-Infini -> 0");
        Cadre.VerifierEgal(5.0, RatingExtrait.ClampAndSnap(double.MaxValue, 5, true), "MaxValue -> Maximum");
        Cadre.VerifierEgal(0.0, RatingExtrait.ClampAndSnap(double.MinValue, 5, true), "MinValue -> 0");
        Cadre.VerifierEgal(0.0, RatingExtrait.ClampAndSnap(-0.0, 5, false), "-0.0 -> 0");
    }

    public static void Test_Rating_MaximumCoerce()
    {
        Cadre.VerifierEgal(1, RatingExtrait.CoerceMaximum(0), "CoerceMaximum(0)");
        Cadre.VerifierEgal(1, RatingExtrait.CoerceMaximum(-3), "CoerceMaximum(-3)");
        Cadre.VerifierEgal(5, RatingExtrait.CoerceMaximum(5), "CoerceMaximum(5)");
        // Plafond 100 (v59, sécurité §2.8) : RebuildIcons crée une
        // cellule + 2 Path par icône ; un Maximum venu de données
        // ne doit plus geler l'UI.
        Cadre.VerifierEgal(100, RatingExtrait.CoerceMaximum(100), "CoerceMaximum(100) : plafond inclus");
        Cadre.VerifierEgal(100, RatingExtrait.CoerceMaximum(101), "CoerceMaximum(101) -> 100 (plafond v59)");
        Cadre.VerifierEgal(100, RatingExtrait.CoerceMaximum(1000000), "CoerceMaximum(1000000) -> 100 (plafond v59)");
        Cadre.VerifierEgal(100, RatingExtrait.CoerceMaximum(int.MaxValue), "CoerceMaximum(int.MaxValue) -> 100 (plafond v59)");
        Cadre.VerifierEgal(1.0,
            RatingExtrait.ClampAndSnap(7, RatingExtrait.CoerceMaximum(0), false),
            "Maximum brut 0 (effectif 1), valeur 7 -> 1");
        Cadre.VerifierEgal(0.0, RatingExtrait.ClampAndSnap(3, 0, false),
            "ClampAndSnap direct Maximum=0 -> 0 (Math.Max(0, Maximum))");
    }

    public static void Test_Rating_IconColorResolution()
    {
        // Chaînes d'EffectiveFilledBrush / EffectiveHoverBrush /
        // EffectiveEmptyBrush (v58) : le spécifique prime sur le
        // général, IconColor teinte le rempli, pas le vide.
        Cadre.VerifierEgal("Or", RatingExtrait.ResolveBrush(null, null, "Or"),
            "Rempli : FilledBrush null, IconColor null -> or (défaut inchangé)");
        Cadre.VerifierEgal("Rouge", RatingExtrait.ResolveBrush(null, "Rouge", "Or"),
            "Rempli : IconColor Rouge -> rouge");
        Cadre.VerifierEgal("Bleu", RatingExtrait.ResolveBrush("Bleu", "Rouge", "Or"),
            "Rempli : FilledBrush Bleu prime sur IconColor Rouge (spécifique > général)");
        Cadre.VerifierEgal("Rouge", RatingExtrait.ResolveBrush(null, null, "Rouge", "Or"),
            "Survol : HoverBrush/FilledBrush null, IconColor Rouge -> rouge");
        Cadre.VerifierEgal("Vert", RatingExtrait.ResolveBrush("Vert", "Bleu", "Rouge", "Or"),
            "Survol : HoverBrush Vert prime sur tout");
        Cadre.VerifierEgal("Bleu", RatingExtrait.ResolveBrush(null, "Bleu", "Rouge", "Or"),
            "Survol : FilledBrush Bleu prime sur IconColor");
        Cadre.VerifierEgal("GrisClair", RatingExtrait.ResolveBrush(null, "GrisClair"),
            "Vide : EmptyBrush null -> gris clair (IconColor ne teinte pas les vides)");
        Cadre.VerifierEgal("Noir", RatingExtrait.ResolveBrush("Noir", "GrisClair"),
            "Vide : EmptyBrush Noir -> noir");
    }

    public static void Test_Rating_IconSizeSpacingCoercions()
    {
        // v58 (W8) : NaN / infini -> défaut, sinon borné.
        Cadre.VerifierEgal(24.0, RatingExtrait.CoerceIconSize(double.NaN), "IconSize NaN -> 24");
        Cadre.VerifierEgal(24.0, RatingExtrait.CoerceIconSize(double.PositiveInfinity), "IconSize +Infini -> 24");
        Cadre.VerifierEgal(1.0, RatingExtrait.CoerceIconSize(0), "IconSize 0 -> 1");
        Cadre.VerifierEgal(1.0, RatingExtrait.CoerceIconSize(-5), "IconSize -5 -> 1");
        Cadre.VerifierEgal(32.0, RatingExtrait.CoerceIconSize(32), "IconSize 32 respecté");
        Cadre.VerifierEgal(4.0, RatingExtrait.CoerceIconSpacing(double.NaN), "IconSpacing NaN -> 4 (plus de marge NaN)");
        Cadre.VerifierEgal(4.0, RatingExtrait.CoerceIconSpacing(double.PositiveInfinity), "IconSpacing +Infini -> 4");
        Cadre.VerifierEgal(0.0, RatingExtrait.CoerceIconSpacing(-3), "IconSpacing -3 -> 0");
        Cadre.VerifierEgal(0.0, RatingExtrait.CoerceIconSpacing(0), "IconSpacing 0 respecté");
        Cadre.VerifierEgal(8.0, RatingExtrait.CoerceIconSpacing(8), "IconSpacing 8 respecté");
        foreach (double v in Cadre.FuzzDoubles(58, 2000))
        {
            double s = RatingExtrait.CoerceIconSize(v);
            Cadre.Verifier(double.IsFinite(s) && s >= 1, $"CoerceIconSize({N(v)}) -> {N(s)} : fini >= 1 attendu");
            double e = RatingExtrait.CoerceIconSpacing(v);
            Cadre.Verifier(double.IsFinite(e) && e >= 0, $"CoerceIconSpacing({N(v)}) -> {N(e)} : fini >= 0 attendu");
        }
    }

    public static void Test_Rating_Monotone()
    {
        var valeurs = Cadre.FuzzDoubles(21, 3000).Where(v => !double.IsNaN(v)).OrderBy(v => v).ToList();
        foreach (bool demi in new[] { false, true })
        {
            double precedent = double.NegativeInfinity;
            double precedentEntree = double.NegativeInfinity;
            foreach (double v in valeurs)
            {
                double r = RatingExtrait.ClampAndSnap(v, 5, demi);
                Cadre.Verifier(r >= precedent,
                    $"Monotonie demi={demi} : f({N(precedentEntree)})={N(precedent)} mais f({N(v)})={N(r)} avec {N(precedentEntree)} <= {N(v)}");
                precedent = r;
                precedentEntree = v;
            }
        }
    }
}
