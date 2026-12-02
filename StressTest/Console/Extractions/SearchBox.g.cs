// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de SearchBoxCustom.cs:1746 le 2026-12-02 — adaptations : DP DisplayMemberPath -> paramètre ; résolution par GetPathValue (v57, C18 : chemins pointés, indexeurs, getters gardés), extrait ci-dessous.
// Extrait de SearchBoxCustom.cs:1790 le 2026-12-02 — adaptations : verbatim sauf visibilité (même résolution que ComboBoxCustom).
// Extrait de SearchBoxCustom.cs:1804 le 2026-12-02 — adaptations : verbatim.
// Extrait de SearchBoxCustom.cs:1821 le 2026-12-02 — adaptations : verbatim (getter gardé par try/catch dans l'original ; recherche PropertyInfo cachée par (type, nom), v58 W7).
// Extrait de SearchBoxCustom.cs:1869 le 2026-12-02 — adaptations : verbatim (indexeurs cachés par type, v58 W7).
// Extrait de SearchBoxCustom.cs:1957 le 2026-12-02 — adaptations : DP FilterMode/DisplayMemberPath -> paramètres ; comparaisons OrdinalIgnoreCase inchangées. AutoCompleteFilterMode vient de AutoComplete.g.cs (même assembly d'extractions).

#nullable enable

using System;
using System.Reflection;

namespace StressConsole.Extractions;

public static class SearchBoxExtrait
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> _cacheSegmentsChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo? Chaine, PropertyInfo? Entier, bool ChaineAmbigue)> _cacheIndexeursChemin = new();

    // Compteurs des caches (v58, W7) : surface de test seulement,
    // pour prouver que la recherche PropertyInfo est cachée
    // (le compte ne bouge plus après la première résolution).
    public static int NombreEntreesCacheProprietes => _cacheProprietesChemin.Count;
    public static int NombreEntreesCacheIndexeurs => _cacheIndexeursChemin.Count;
    public static int NombreEntreesCacheSegments => _cacheSegmentsChemin.Count;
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
        foreach (string segment in _cacheSegmentsChemin.GetOrAdd(path, static p => p.Split('.')))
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

        // Recherche cachée par (type, nom) (v58, W7) : GetProperty
        // et le repli AmbiguousMatch ne roulent qu'une fois par
        // couple ; une propriété inutilisable (absente, non
        // lisible, indexeur) est cachée comme null.
        PropertyInfo? property = _cacheProprietesChemin.GetOrAdd(
            (current.GetType(), name),
            static cle =>
            {
                PropertyInfo? candidate;
                try
                {
                    candidate = cle.Type.GetProperty(cle.Nom, BindingFlags.Public | BindingFlags.Instance);
                }
                catch (AmbiguousMatchException)
                {
                    candidate = null;
                    foreach (PropertyInfo autre in cle.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                    {
                        if (autre.Name == cle.Nom && autre.GetIndexParameters().Length == 0)
                        {
                            candidate = autre;
                            break;
                        }
                    }
                }

                if (candidate == null || !candidate.CanRead || candidate.GetIndexParameters().Length != 0)
                    return null;
                return candidate;
            });

        if (property == null) return null;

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

        // Indexeurs cachés par type (v58, W7) : les deux GetProperty
        // ("Item" string / int) ne roulent qu'une fois par type ;
        // un indexeur absent ou ambigu est caché comme null.
        (PropertyInfo? stringIndexer, PropertyInfo? intIndexer, bool chaineAmbigue) = _cacheIndexeursChemin.GetOrAdd(
            current.GetType(),
            static type =>
            {
                PropertyInfo? parChaine;
                bool ambigue = false;
                try
                {
                    parChaine = type.GetProperty("Item", new[] { typeof(string) });
                }
                catch (AmbiguousMatchException)
                {
                    parChaine = null;
                    ambigue = true;
                }

                PropertyInfo? parEntier;
                try
                {
                    parEntier = type.GetProperty("Item", new[] { typeof(int) });
                }
                catch (AmbiguousMatchException)
                {
                    parEntier = null;
                }

                return (parChaine, parEntier, ambigue);
            });

        // Indexeur string ambigu : null sans repli sur l'indexeur
        // int, comme avant le cache (comportement établi).
        if (chaineAmbigue) return null;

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

        if (int.TryParse(key, out int index) && intIndexer != null)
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
