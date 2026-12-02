using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Passe librairie 2 v58 — largeur fixe harmonisée (RA5.8) :
/// le mécanisme LargeurDesireeFixe du PasswordRevealCustom
/// (lot B3) répliqué dans SearchBox, PasswordBox,
/// AutoComplete, NumericUpDown, ComboBox et TextBox. Chaque
/// copie est extraite verbatim de son fichier ; les tests
/// vérifient les cas communs et l'égalité des 7 copies
/// (PasswordReveal inclus) sur une grille de valeurs.
/// Plus la marge droite de la pastille du ToggleSwitch, qui
/// tient compte de la bordure de piste (audit Bordure).
/// </summary>
public static class TestsLotLib2
{
    private static readonly (string Nom, Func<double, double, double, double> F)[] Copies =
    {
        ("PasswordReveal", PasswordRevealExtrait.LargeurDesireeFixe),
        ("SearchBox", LargeurFixeExtrait.SearchBoxLargeurDesireeFixe),
        ("PasswordBox", LargeurFixeExtrait.PasswordBoxLargeurDesireeFixe),
        ("AutoComplete", LargeurFixeExtrait.AutoCompleteLargeurDesireeFixe),
        ("NumericUpDown", LargeurFixeExtrait.NumericLargeurDesireeFixe),
        ("ComboBox", LargeurFixeExtrait.ComboBoxLargeurDesireeFixe),
        ("TextBox", LargeurFixeExtrait.TextBoxLargeurDesireeFixe),
    };

    public static void Test_Lib2_LargeurFixe_CasCommuns()
    {
        foreach (var (nom, f) in Copies)
        {
            Cadre.VerifierPresque(200, f(double.NaN, 200, 9999), 0,
                nom + " : Width Auto, MinWidth 200 -> 200 (le contenu ne pilote pas)");
            Cadre.VerifierPresque(320, f(double.NaN, 320, 50), 0,
                nom + " : Width Auto, MinWidth 320 -> 320");
            Cadre.VerifierPresque(450, f(450, 200, 450), 0,
                nom + " : Width explicite 450 -> largeur de base inchangée");
            Cadre.VerifierPresque(777, f(0, 200, 777), 0,
                nom + " : Width explicite 0 -> largeur de base inchangée (le layout applique 0)");
            Cadre.VerifierPresque(200, f(double.NaN, 0, 9999), 0,
                nom + " : MinWidth 0 -> base saine 200");
            Cadre.VerifierPresque(200, f(double.NaN, -50, 9999), 0,
                nom + " : MinWidth négatif -> base saine 200");
            Cadre.VerifierPresque(200, f(double.NaN, double.NaN, 9999), 0,
                nom + " : MinWidth NaN -> base saine 200");
            Cadre.VerifierPresque(200, f(double.NaN, double.PositiveInfinity, 9999), 0,
                nom + " : MinWidth +infini -> base saine 200");
            Cadre.VerifierPresque(200, f(double.NaN, double.NegativeInfinity, 9999), 0,
                nom + " : MinWidth -infini -> base saine 200");
        }
    }

    public static void Test_Lib2_LargeurFixe_Harmonisation()
    {
        double[] widths = { double.NaN, 0, 100, 450, -10, double.PositiveInfinity };
        double[] minWidths = { 200, 0, 320, double.NaN, double.PositiveInfinity, double.NegativeInfinity, -5, 1 };
        double[] bases = { 0, 50, 9999 };
        var reference = Copies[0].F;
        foreach (double w in widths)
        foreach (double mw in minWidths)
        foreach (double b in bases)
        {
            double attendu = reference(w, mw, b);
            foreach (var (nom, f) in Copies)
            {
                Cadre.VerifierPresque(attendu, f(w, mw, b), 0,
                    nom + " aligné sur PasswordReveal (w=" + w + ", min=" + mw + ", base=" + b + ")");
            }
        }
    }

    public static void Test_Lib2_Toggle_MargeDroitePastille()
    {
        Cadre.VerifierPresque(23, ToggleMargeExtrait.MargeDroitePastille(0, 0), 0,
            "sans bordure -> 23 (comme avant v58)");
        Cadre.VerifierPresque(21, ToggleMargeExtrait.MargeDroitePastille(1, 1), 0,
            "bordure thème 1+1 -> 21 (pastille centrée dans la zone de contenu)");
        Cadre.VerifierPresque(18, ToggleMargeExtrait.MargeDroitePastille(0, 5), 0,
            "bordure 0+5 -> 18");
        Cadre.VerifierPresque(18, ToggleMargeExtrait.MargeDroitePastille(2.5, 2.5), 0,
            "bordure 2,5+2,5 -> 18");
        Cadre.VerifierPresque(0, ToggleMargeExtrait.MargeDroitePastille(10, 20), 0,
            "bordure extrême 10+20 -> 0 (bornée, jamais négative)");
        Cadre.VerifierPresque(23, ToggleMargeExtrait.MargeDroitePastille(-3, -2), 0,
            "bordure négative -> 23 (bornée à l'ancienne marge)");
        Cadre.VerifierPresque(23, ToggleMargeExtrait.MargeDroitePastille(double.NaN, 1), 0,
            "bordure NaN -> 23 (repli sans bordure)");
        Cadre.VerifierPresque(23, ToggleMargeExtrait.MargeDroitePastille(double.PositiveInfinity, 0), 0,
            "bordure +infini -> 23 (repli sans bordure)");
    }
}
