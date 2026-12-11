using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// PaginationCustom.ComputeVisiblePages + coercitions. Les tests
/// composent les coercitions comme le contrôle réel (CurrentPage lu
/// par ComputeVisiblePages est la valeur effective bornée).
/// </summary>
public static class TestsPagination
{
    private static string Fenetre(int cur, int total, int max)
        => string.Join(",", PaginationExtrait.ComputeVisiblePages(cur, total, max)
            .Select(p => p?.ToString() ?? "…"));

    public static void Test_Pagination_ExemplesDocumentes()
    {
        Cadre.VerifierEgal("1,…,4,5,6,…,10", Fenetre(5, 10, 5), "Exemple documenté : total=10 max=5 page=5");
        Cadre.VerifierEgal("1,2,3,4,…,10", Fenetre(1, 10, 5), "Exemple documenté : page=1");
        Cadre.VerifierEgal("1,…,7,8,9,10", Fenetre(10, 10, 5), "Exemple documenté : page=10");
    }

    public static void Test_Pagination_FuzzCompose()
    {
        var rnd = new Random(3);
        for (int i = 0; i < 20000; i++)
        {
            int totalBrut = rnd.Next(-2, 60), maxBrut = rnd.Next(-2, 12), curBrut = rnd.Next(-5, 70);
            int total = PaginationExtrait.CoerceTotalPages(totalBrut);
            int max = PaginationExtrait.CoerceMaxVisiblePages(maxBrut);
            int cur = PaginationExtrait.CoerceCurrentPage(curBrut, total);
            var pages = PaginationExtrait.ComputeVisiblePages(cur, total, max);
            string contexte = $"totalBrut={totalBrut} maxBrut={maxBrut} curBrut={curBrut} " +
                              $"-> total={total} max={max} cur={cur} fenêtre=[{string.Join(",", pages.Select(p => p?.ToString() ?? "…"))}]";
            var nums = pages.Where(p => p.HasValue).Select(p => p!.Value).ToList();
            Cadre.Verifier(cur >= 1 && cur <= Math.Max(1, total),
                $"CurrentPage effective dans [1, max(1,total)] (v58 W5) : {contexte}");
            Cadre.Verifier(nums.Count <= max, $"Au plus MaxVisiblePages numéros : {contexte}");
            Cadre.Verifier(total < 1 || max < 1 || nums.Contains(cur), $"La fenêtre contient CurrentPage : {contexte}");
            Cadre.Verifier(nums.All(n => n >= 1 && n <= total), $"Numéros dans [1,total] : {contexte}");
            Cadre.Verifier(nums.Zip(nums.Skip(1), (a, b) => b > a).All(x => x), $"Numéros strictement croissants : {contexte}");
            for (int k = 1; k + 1 < pages.Count; k++)
            {
                if (pages[k] == null && pages[k - 1] is int a && pages[k + 1] is int b)
                    Cadre.Verifier(b - a > 1, $"« … » seulement s'il y a un vrai trou : {contexte}");
            }
            if (max >= 3 && total > max)
                Cadre.Verifier(nums.Count > 0 && nums[0] == 1 && nums[^1] == total,
                    $"Ancres 1 et total présentes (max>=3) : {contexte}");
            if (total >= 1 && total <= max)
                Cadre.VerifierEgal(total, nums.Count, $"total<=max : tous les numéros : {contexte}");
        }
    }

    public static void Test_Pagination_BornesSpeciales()
    {
        Cadre.VerifierEgal("", Fenetre(1, 0, 5), "TotalPages=0 : aucun numéro");
        Cadre.VerifierEgal("1", Fenetre(1, 1, 5), "TotalPages=1");
        Cadre.VerifierEgal("", Fenetre(1, 10, 0), "MaxVisiblePages=0 : aucun numéro (navigation seule)");
        Cadre.VerifierEgal("5", Fenetre(5, 10, 1), "MaxVisiblePages=1 : page courante seule");
        Cadre.VerifierEgal("1,…,3", Fenetre(1, 3, 2), "MaxVisiblePages=2, page 1/3");
        Cadre.VerifierEgal("1,2", Fenetre(2, 3, 2), "MaxVisiblePages=2, page 2/3");
        Cadre.VerifierEgal("2,…,4", Fenetre(2, 4, 2), "MaxVisiblePages=2, page 2/4 (première moitié -> ancre dernière)");
        Cadre.VerifierEgal("1,…,3", Fenetre(3, 4, 2), "MaxVisiblePages=2, page 3/4 (deuxième moitié -> ancre première)");
        Cadre.VerifierEgal("1,2,3", Fenetre(2, 3, 5), "total<=max : tous les numéros sans « … »");
    }

    public static void Test_Pagination_Coercitions()
    {
        Cadre.VerifierEgal(1, PaginationExtrait.CoerceCurrentPage(-5, 10), "CurrentPage=-5 bornée à 1");
        Cadre.VerifierEgal(10, PaginationExtrait.CoerceCurrentPage(999, 10), "CurrentPage=999 bornée à TotalPages");
        // v58 (W5) : TotalPages=0 borne CurrentPage à 1, comme la
        // documentation l'a toujours promis.
        Cadre.VerifierEgal(1, PaginationExtrait.CoerceCurrentPage(5, 0),
            "TotalPages=0 : CurrentPage 5 -> 1 (v58 W5)");
        Cadre.VerifierEgal(1, PaginationExtrait.CoerceCurrentPage(-5, 0),
            "TotalPages=0 : CurrentPage -5 -> 1 (v58 W5)");
        Cadre.VerifierEgal(1, PaginationExtrait.CoerceCurrentPage(99999, 0),
            "TotalPages=0 : CurrentPage 99999 -> 1 (v58 W5)");
        Cadre.VerifierEgal(0, PaginationExtrait.CoerceTotalPages(-3), "TotalPages négatif -> 0");
        Cadre.VerifierEgal(0, PaginationExtrait.CoerceMaxVisiblePages(-1), "MaxVisiblePages négatif -> 0");
        Cadre.VerifierEgal(2, PaginationExtrait.CoerceMaxVisiblePages(2), "MaxVisiblePages=2 respecté tel quel (v54)");
        // Plafond 100 (v59, sécurité §2.8).
        Cadre.VerifierEgal(100, PaginationExtrait.CoerceMaxVisiblePages(100), "MaxVisiblePages=100 : plafond inclus");
        Cadre.VerifierEgal(100, PaginationExtrait.CoerceMaxVisiblePages(1000000), "MaxVisiblePages=1000000 -> 100 (plafond v59)");
        Cadre.VerifierEgal(100, PaginationExtrait.CoerceMaxVisiblePages(int.MaxValue), "MaxVisiblePages=int.MaxValue -> 100 (plafond v59)");
    }

    public static void Test_Pagination_OverflowMax2()
    {
        string obtenu = Fenetre(1500000000, 2000000000, 2);
        Cadre.VerifierEgal("1,…,1500000000", obtenu,
            "MaxVisiblePages=2, page 1500000000/2000000000 (2e moitié -> ancre première page) : " +
            "cur*2 déborde en int et choisit la mauvaise ancre");
    }

    public static void Test_Pagination_PlafondsGeantsBornes()
    {
        // v59 (sécurité §2.8) : même en appel direct (sans passer par
        // la coercition), ComputeVisiblePages reste O(plafond) avec
        // TotalPages et MaxVisiblePages à int.MaxValue — avant, la
        // liste faisait ~2,1 milliards d'entrées.
        var (pages, duree) = Cadre.Chronometrer(
            () => PaginationExtrait.ComputeVisiblePages(int.MaxValue / 2, int.MaxValue, int.MaxValue));
        Cadre.Verifier(pages.Count <= 102,
            $"ComputeVisiblePages(int.MaxValue/2, int.MaxValue, int.MaxValue) : {pages.Count} entrées, attendu <= 102");
        Cadre.Verifier(duree < 100,
            $"ComputeVisiblePages géant plafonné : attendu < 100 ms, obtenu {duree} ms");
        Cadre.VerifierEgal(1, pages[0], "Fenêtre géante : première page = 1");
        Cadre.VerifierEgal(int.MaxValue, pages[^1], "Fenêtre géante : dernière page = TotalPages");
    }

    public static void Test_Pagination_TotalGeantPerf()
    {
        var (pages, duree) = Cadre.Chronometrer(() => PaginationExtrait.ComputeVisiblePages(500000, 1000000, 7));
        Cadre.VerifierEgal(7, pages.Count(p => p.HasValue), "1 000 000 de pages, max=7 : 7 numéros");
        Cadre.Verifier(duree < 100, $"ComputeVisiblePages(500000, 1000000, 7) : attendu < 100 ms, obtenu {duree} ms");
    }
}
