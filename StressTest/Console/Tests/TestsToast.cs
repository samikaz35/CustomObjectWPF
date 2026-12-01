using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// ToastCustom.Show : calcul d'empilement par coin (v57). Chaque
/// toast reçoit le décalage cumulé des toasts ouverts précédents
/// (hauteur + EcartEmpilement chacun) ; un toast fermé ne compte
/// plus, donc les suivants redescendent vers le coin. La logique
/// extraite est celle de Reempiler (le placement visuel Margin /
/// translation est couvert par le scénario harnais VAL-31).
/// </summary>
public static class TestsToast
{
    public static void Test_Toast_EmpilementTroisToasts()
    {
        var toasts = new List<(double, bool)> { (40, true), (60, true), (50, true) };
        double[] decalages = ToastExtrait.CalculerDecalages(toasts);
        Cadre.VerifierEgal(3, decalages.Length, "Trois toasts : trois décalages");
        Cadre.VerifierEgal(0.0, decalages[0], "Premier toast : contre le coin (0)");
        Cadre.VerifierEgal(48.0, decalages[1], "Deuxième : 40 + écart 8");
        Cadre.VerifierEgal(116.0, decalages[2], "Troisième : 40 + 60 + 2 écarts");
    }

    public static void Test_Toast_FermeNeComptePas()
    {
        var toasts = new List<(double, bool)> { (40, true), (60, false), (50, true) };
        double[] decalages = ToastExtrait.CalculerDecalages(toasts);
        Cadre.VerifierEgal(0.0, decalages[0], "Premier ouvert : 0");
        Cadre.VerifierEgal(48.0, decalages[2],
            "Troisième : le fermé du milieu ne compte pas (40 + 8 seulement)");
    }

    public static void Test_Toast_RedescendApresFermeture()
    {
        var avant = new List<(double, bool)> { (40, true), (60, true), (50, true) };
        double[] decalagesAvant = ToastExtrait.CalculerDecalages(avant);
        // Le premier se ferme : il sort de la file (Reempiler roule
        // sur la file restante).
        var apres = new List<(double, bool)> { (60, true), (50, true) };
        double[] decalagesApres = ToastExtrait.CalculerDecalages(apres);
        Cadre.VerifierEgal(0.0, decalagesApres[0], "Après fermeture du premier : le deuxième est contre le coin");
        Cadre.Verifier(decalagesApres[1] < decalagesAvant[2],
            $"Après fermeture : le troisième redescend ({decalagesAvant[2]} -> {decalagesApres[1]})");
        Cadre.VerifierEgal(68.0, decalagesApres[1], "Troisième après : 60 + 8");
    }

    public static void Test_Toast_FileVideEtHauteursNulles()
    {
        Cadre.VerifierEgal(0, ToastExtrait.CalculerDecalages(new List<(double, bool)>()).Length,
            "File vide : aucun décalage");
        var toasts = new List<(double, bool)> { (0, true), (0, true), (30, true) };
        double[] decalages = ToastExtrait.CalculerDecalages(toasts);
        Cadre.VerifierEgal(0.0, decalages[0], "Hauteur 0 : premier à 0");
        Cadre.VerifierEgal(8.0, decalages[1], "Hauteur 0 : deuxième décalé de l'écart seul");
        Cadre.VerifierEgal(16.0, decalages[2], "Deux hauteurs 0 : troisième décalé de 2 écarts");
        Cadre.VerifierEgal(8.0, ToastExtrait.EcartEmpilement, "Écart d'empilement documenté : 8 px");
    }

    public static void Test_Toast_FuzzDecalagesCroissants()
    {
        var rnd = new Random(73);
        for (int i = 0; i < 500; i++)
        {
            int n = rnd.Next(0, 8);
            var toasts = new List<(double, bool)>();
            for (int j = 0; j < n; j++)
                toasts.Add((rnd.Next(0, 120), rnd.Next(2) == 0));
            double[] decalages = ToastExtrait.CalculerDecalages(toasts);
            Cadre.VerifierEgal(n, decalages.Length, $"Fuzz #{i} : un décalage par toast");
            double attendu = 0;
            for (int j = 0; j < n; j++)
            {
                Cadre.VerifierEgal(attendu, decalages[j],
                    $"Fuzz #{i} toast {j} : décalage = somme des ouverts précédents + écarts");
                if (toasts[j].Item2) attendu += toasts[j].Item1 + ToastExtrait.EcartEmpilement;
            }
        }
    }
}
