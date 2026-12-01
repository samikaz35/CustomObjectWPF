// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PaginationCustom.cs:948 le 2026-12-01 — adaptations : DP CurrentPage/TotalPages/MaxVisiblePages -> paramètres ; corps inchangé. Dans l'original, CurrentPage lu ici est la valeur EFFECTIVE (déjà bornée par CoerceCurrentPage) : les tests composent les deux.
// Extrait de PaginationCustom.cs:597 le 2026-12-01 — adaptations : callback DP -> fonction pure ; le garde 'd is not PaginationCustom' (toujours faux quand le callback roule) est retiré.
// Extrait de PaginationCustom.cs:607 le 2026-12-01 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de PaginationCustom.cs:616 le 2026-12-01 — adaptations : callback DP -> fonction pure ; corps inchangé.

#nullable enable

using System;
using System.Collections.Generic;

namespace StressConsole.Extractions;

public static class PaginationExtrait
{
    public static List<int?> ComputeVisiblePages(int currentPage, int totalPages, int maxVisiblePages)
    {
        List<int?> pages = new();
        int total = totalPages;
        if (total < 1) return pages;

        int max = maxVisiblePages;
        // 0 : aucun numéro (les boutons de navigation restent).
        if (max <= 0) return pages;
        if (total <= max)
        {
            for (int p = 1; p <= total; p++) pages.Add(p);
            return pages;
        }

        // 1 : la page courante seule.
        if (max == 1)
        {
            pages.Add(currentPage);
            return pages;
        }

        // 2 : la page courante + l'ancre la plus utile (la dernière
        // si on est dans la première moitié, la première sinon),
        // avec « … » seulement s'il y a un vrai trou.
        if (max == 2)
        {
            int cur = currentPage;
            if (cur <= 1 || cur >= total)
            {
                pages.Add(1);
                if (total > 2) pages.Add(null);
                pages.Add(total);
            }
            else if (cur * 2 <= total)
            {
                pages.Add(cur);
                if (total - cur > 1) pages.Add(null);
                pages.Add(total);
            }
            else
            {
                pages.Add(1);
                if (cur > 2) pages.Add(null);
                pages.Add(cur);
            }
            return pages;
        }

        int middle = max - 2; // numéros entre le premier et le dernier
        int start = currentPage - middle / 2;
        int end = start + middle - 1;
        if (start < 2)
        {
            start = 2;
            end = start + middle - 1;
        }
        if (end > total - 1)
        {
            end = total - 1;
            start = end - middle + 1;
        }

        pages.Add(1);
        if (start > 2) pages.Add(null); // « … » après le 1
        for (int p = start; p <= end; p++) pages.Add(p);
        if (end < total - 1) pages.Add(null); // « … » avant le dernier
        pages.Add(total);
        return pages;
    }
    public static int CoerceCurrentPage(int page, int totalPages)
    {
        return totalPages < 1 ? page : Math.Max(1, Math.Min(totalPages, page));
    }
    public static int CoerceTotalPages(int baseValue)
    {
        return Math.Max(0, baseValue);
    }
    public static int CoerceMaxVisiblePages(int baseValue)
    {
        return Math.Max(0, baseValue);
    }
}
