// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de AutoCompleteBoxCustom.cs:25 le 2026-12-01 — adaptations : verbatim (énumération du mode de filtrage).
// Extrait de AutoCompleteBoxCustom.cs:968 le 2026-12-01 — adaptations : DP DisplayMemberPath -> paramètre ; la réflexion (GetType().GetProperty(...).GetValue) est inchangée, sans try/catch ajouté.
// Extrait de AutoCompleteBoxCustom.cs:979 le 2026-12-01 — adaptations : DP FilterMode/DisplayMemberPath -> paramètres ; comparaisons OrdinalIgnoreCase inchangées.
// Extrait de AutoCompleteBoxCustom.cs:1005 le 2026-12-01 — adaptations : boucle de filtrage de RefreshSuggestions : _suggestions -> liste retournée, Text -> paramètre filtre, DP -> paramètres. Les gardes UI (_listBox == null, _isChoosing) et l'ouverture de la Popup, qui encadrent la boucle dans l'original, sont hors extraction (affichage).

#nullable enable

using System;
using System.Collections.Generic;

namespace StressConsole.Extractions;
public enum AutoCompleteFilterMode
{
    /// <summary>La suggestion doit commencer par le texte tapé.</summary>
    StartsWith,
    /// <summary>La suggestion doit contenir le texte tapé (défaut).</summary>
    Contains
}

public static class AutoCompleteExtrait
{
    public static string GetDisplayText(object? item, string? displayMemberPath)
    {
        if (item == null) return string.Empty;
        if (!string.IsNullOrEmpty(displayMemberPath))
        {
            object? value = item.GetType().GetProperty(displayMemberPath)?.GetValue(item);
            return value?.ToString() ?? string.Empty;
        }
        return item.ToString() ?? string.Empty;
    }
    public static bool MatchesFilter(object item, string filtre, AutoCompleteFilterMode filterMode, string? displayMemberPath)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        string texte = GetDisplayText(item, displayMemberPath);
        return filterMode == AutoCompleteFilterMode.StartsWith
            ? texte.StartsWith(filtre, StringComparison.OrdinalIgnoreCase)
            : texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0;
    }
    public static List<object?> Filtrer(IEnumerable<object?>? itemsSource, string filtre, int maxSuggestions, AutoCompleteFilterMode filterMode, string? displayMemberPath)
    {
        var resultats = new List<object?>();
        if (itemsSource != null)
        {
                        int limite = maxSuggestions <= 0 ? int.MaxValue : maxSuggestions;
            foreach (object? item in itemsSource)
            {
                if (item == null) continue;
                if (resultats.Count >= limite) break;
                if (MatchesFilter(item, filtre, filterMode, displayMemberPath)) resultats.Add(item);
            }
        }
        return resultats;
    }
}
