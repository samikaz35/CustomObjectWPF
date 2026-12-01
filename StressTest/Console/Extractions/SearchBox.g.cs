// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de SearchBoxCustom.cs:1727 le 2026-12-01 — adaptations : DP DisplayMemberPath -> paramètre ; résolution par GetPathValue (v57, C18 : chemins pointés, indexeurs, getters gardés), extrait ci-dessous.
// Extrait de SearchBoxCustom.cs:1755 le 2026-12-01 — adaptations : verbatim sauf visibilité (même résolution que ComboBoxCustom).
// Extrait de SearchBoxCustom.cs:1769 le 2026-12-01 — adaptations : verbatim.
// Extrait de SearchBoxCustom.cs:1786 le 2026-12-01 — adaptations : verbatim (getter gardé par try/catch dans l'original).
// Extrait de SearchBoxCustom.cs:1822 le 2026-12-01 — adaptations : verbatim.
// Extrait de SearchBoxCustom.cs:1877 le 2026-12-01 — adaptations : DP FilterMode/DisplayMemberPath -> paramètres ; comparaisons OrdinalIgnoreCase inchangées. AutoCompleteFilterMode vient de AutoComplete.g.cs (même assembly d'extractions).

#nullable enable

using System;
using System.Reflection;

namespace StressConsole.Extractions;

public static class SearchBoxExtrait
{
    public static string GetSuggestionText(object? item, string? displayMemberPath)
    {
        if (item == null) return string.Empty;
        try
        {
            if (!string.IsNullOrEmpty(displayMemberPath))
            {
                object? value = GetPathValue(item, displayMemberPath);
                return value?.ToString() ?? string.Empty;
            }
            return item.ToString() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }
    public static object? GetPathValue(object? item, string? path)
    {
        if (item == null) return null;
        if (string.IsNullOrEmpty(path)) return item;

        object? current = item;
        foreach (string segment in path.Split('.'))
        {
            if (current == null) return null;
            current = ResolvePathSegment(current, segment);
        }
        return current;
    }
    private static object? ResolvePathSegment(object current, string segment)
    {
        string name = segment;
        string? key = null;
        int open = segment.IndexOf('[');
        if (open >= 0 && segment.EndsWith(']'))
        {
            name = segment.Substring(0, open);
            key = segment.Substring(open + 1, segment.Length - open - 2).Trim().Trim('\'', '"');
        }

        object? value = current;
        if (name.Length > 0) value = ResolvePropertyValue(value, name);
        if (key != null) value = value == null ? null : ResolveIndexerValue(value, key);
        return value;
    }
    private static object? ResolvePropertyValue(object current, string name)
    {
        if (current is System.Collections.IDictionary dictionary)
            return dictionary.Contains(name) ? dictionary[name] : null;

        PropertyInfo? property;
        try
        {
            property = current.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        }
        catch (AmbiguousMatchException)
        {
            property = null;
            foreach (PropertyInfo candidate in current.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (candidate.Name == name && candidate.GetIndexParameters().Length == 0)
                {
                    property = candidate;
                    break;
                }
            }
        }

        if (property == null || !property.CanRead || property.GetIndexParameters().Length != 0)
            return null;

        try
        {
            return property.GetValue(current);
        }
        catch
        {
            return null;
        }
    }
    private static object? ResolveIndexerValue(object current, string key)
    {
        if (current is System.Collections.IDictionary dictionary)
            return dictionary.Contains(key) ? dictionary[key] : null;

        Type type = current.GetType();

        PropertyInfo? stringIndexer;
        try
        {
            stringIndexer = type.GetProperty("Item", new[] { typeof(string) });
        }
        catch (AmbiguousMatchException)
        {
            return null;
        }
        if (stringIndexer != null)
        {
            try
            {
                return stringIndexer.GetValue(current, new object[] { key });
            }
            catch
            {
                return null;
            }
        }

        if (int.TryParse(key, out int index))
        {
            PropertyInfo? intIndexer;
            try
            {
                intIndexer = type.GetProperty("Item", new[] { typeof(int) });
            }
            catch (AmbiguousMatchException)
            {
                return null;
            }
            if (intIndexer != null)
            {
                try
                {
                    return intIndexer.GetValue(current, new object[] { index });
                }
                catch
                {
                    return null;
                }
            }
        }

        return null;
    }
    public static bool MatchesSuggestionFilter(object item, string filtre, AutoCompleteFilterMode filterMode, string? displayMemberPath)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        string texte = GetSuggestionText(item, displayMemberPath);
        return filterMode == AutoCompleteFilterMode.StartsWith
            ? texte.StartsWith(filtre, StringComparison.OrdinalIgnoreCase)
            : texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
