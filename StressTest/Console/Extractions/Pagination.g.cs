// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PaginationCustom.cs:1216 le 2026-12-20 — adaptations : DP CurrentPage/TotalPages/MaxVisiblePages -> paramètres ; corps inchangé. Dans l'original, CurrentPage lu ici est la valeur EFFECTIVE (déjà bornée par CoerceCurrentPage) : les tests composent les deux.
// Extrait de PaginationCustom.cs:762 le 2026-12-20 — adaptations : callback DP -> fonction pure ; le garde 'd is not PaginationCustom' (toujours faux quand le callback roule) est retiré.
// Extrait de PaginationCustom.cs:793 le 2026-12-20 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de PaginationCustom.cs:808 le 2026-12-20 — adaptations : callback DP -> fonction pure ; corps inchangé (plafond 100 v59).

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

        // Ceinture (v59) : la coercition borne déjà maxVisiblePages
        // à 100, mais le calcul reste O(plafond) même si la valeur
        // effective contournait la coercition — avec le plafond,
        // la branche total <= max ne remplit jamais plus de 100
        // entrées et la fenêtre reste bornée.
        int max = Math.Min(maxVisiblePages, 100);
        // 0 : aucun numéro (les boutons de navigation restent).
        if (max <= 0) return pages;
        if (total <= max)
        {
            // long : avec total = int.MaxValue, p++ déborderait
            // en int et la boucle ne terminerait jamais
            // (correctif v57, C26).
            for (long p = 1; p <= total; p++) pages.Add((int)p);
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
            // (long) : cur * 2 déborde en int vers 1,5 milliard
            // de pages (correctif v57, C26).
            else if ((long)cur * 2 <= total)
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

        // long : start + middle déborde en int quand totalPages
        // et maxVisiblePages approchent int.MaxValue (correctif
        // v57, C26). Après les deux bornages, start et end sont
        // dans [2, total - 1] : la conversion en int est sûre.
        long middle = (long)max - 2; // numéros entre le premier et le dernier
        long start = currentPage - middle / 2;
        long end = start + middle - 1;
        if (start < 2)
        {
            start = 2;
            end = start + middle - 1;
        }
        if (end > (long)total - 1)
        {
            end = (long)total - 1;
            start = end - middle + 1;
        }

        pages.Add(1);
        if (start > 2) pages.Add(null); // « … » après le 1
        for (long p = start; p <= end; p++) pages.Add((int)p);
        if (end < (long)total - 1) pages.Add(null); // « … » avant le dernier
        pages.Add(total);
        return pages;
    }
    public static int CoerceCurrentPage(int page, int totalPages)
    {
        return Math.Max(1, Math.Min(Math.Max(1, totalPages), page));
    }
    public static int CoerceTotalPages(int baseValue)
    {
        return Math.Max(0, baseValue);
    }
    public static int CoerceMaxVisiblePages(int baseValue)
    {
        return Compat.Borner(baseValue, 0, 100);
    }
}
