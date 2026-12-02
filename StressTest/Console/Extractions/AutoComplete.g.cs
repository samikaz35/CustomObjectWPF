// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de AutoCompleteBoxCustom.cs:26 le 2026-12-02 — adaptations : verbatim (énumération du mode de filtrage).
// Extrait de AutoCompleteBoxCustom.cs:1000 le 2026-12-02 — adaptations : DP DisplayMemberPath -> paramètre ; la résolution passe par GetPathValue (v57, C8 : chemins pointés, indexeurs, getters gardés), extrait ci-dessous ; le try/catch de repli est dans le corps verbatim.
// Extrait de AutoCompleteBoxCustom.cs:1043 le 2026-12-02 — adaptations : verbatim sauf visibilité (même résolution que ComboBoxCustom).
// Extrait de AutoCompleteBoxCustom.cs:1063 le 2026-12-02 — adaptations : verbatim.
// Extrait de AutoCompleteBoxCustom.cs:1080 le 2026-12-02 — adaptations : verbatim (getter gardé par try/catch dans l'original ; recherche PropertyInfo cachée par (type, nom), v58 W7).
// Extrait de AutoCompleteBoxCustom.cs:1142 le 2026-12-02 — adaptations : verbatim (indexeurs cachés par type, v58 W7).
// Extrait de AutoCompleteBoxCustom.cs:1242 le 2026-12-02 — adaptations : DP FilterMode/DisplayMemberPath -> paramètres ; comparaisons OrdinalIgnoreCase inchangées.
// Extrait de AutoCompleteBoxCustom.cs:1268 le 2026-12-02 — adaptations : boucle de filtrage de RefreshSuggestions : _suggestions -> liste retournée, Text -> paramètre filtre, DP -> paramètres. Les gardes UI (_listBox == null, _isChoosing) et l'ouverture de la Popup, qui encadrent la boucle dans l'original, sont hors extraction (affichage).
// Extrait de AutoCompleteBoxCustom.cs:1227 le 2026-12-02 — adaptations : verbatim sauf visibilité (v58 : énumérateur qui lève -> source vide, harmonisation W6/RA5.8).

#nullable enable

using System;
using System.Collections.Generic;
using System.Reflection;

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
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> _cacheSegmentsChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo? Chaine, PropertyInfo? Entier, bool ChaineAmbigue)> _cacheIndexeursChemin = new();

    // Compteurs des caches (v58, W7) : surface de test seulement,
    // pour prouver que la recherche PropertyInfo est cachée
    // (le compte ne bouge plus après la première résolution).
    public static int NombreEntreesCacheProprietes => _cacheProprietesChemin.Count;
    public static int NombreEntreesCacheIndexeurs => _cacheIndexeursChemin.Count;
    public static int NombreEntreesCacheSegments => _cacheSegmentsChemin.Count;
    public static string GetDisplayText(object? item, string? displayMemberPath)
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
        // Bornes de chemin (v59, Lot 2A) : au-delà de 512
        // caractères ou 32 segments, le chemin est invalide et la
        // résolution rend null — un chemin géant venu de données
        // ne doit pas coûter un split + une réflexion par élément.
        if (!BornesExtrait.CheminValide(path)) return null;

        object? current = item;
        BornesExtrait.PurgerSiPlein(_cacheSegmentsChemin, BornesExtrait.SeuilPurgeCacheChemin);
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
        {
            // Garde dictionnaire (v59, Lot 2A) : un IDictionary
            // hôte qui lève (Contains/indexeur) donne null, comme
            // les getters déjà gardés — avant, l'exception
            // traversait les chemins SelectedValue et plantait.
            try
            {
                return dictionary.Contains(name) ? dictionary[name] : null;
            }
            catch
            {
                return null;
            }
        }

        // Recherche cachée par (type, nom) (v58, W7) : GetProperty
        // et le repli AmbiguousMatch ne roulent qu'une fois par
        // couple ; une propriété inutilisable (absente, non
        // lisible, indexeur) est cachée comme null.
        BornesExtrait.PurgerSiPlein(_cacheProprietesChemin, BornesExtrait.SeuilPurgeCacheChemin);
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
        {
            // Garde dictionnaire (v59, Lot 2A) : même garde que
            // ResolvePropertyValue.
            try
            {
                return dictionary.Contains(key) ? dictionary[key] : null;
            }
            catch
            {
                return null;
            }
        }

        // Indexeurs cachés par type (v58, W7) : les deux GetProperty
        // ("Item" string / int) ne roulent qu'une fois par type ;
        // un indexeur absent ou ambigu est caché comme null.
        BornesExtrait.PurgerSiPlein(_cacheIndexeursChemin, BornesExtrait.SeuilPurgeCacheChemin);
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
            foreach (object? item in MaterialiserSourceSure(itemsSource))
            {
                if (item == null) continue;
                if (resultats.Count >= limite) break;
                if (MatchesFilter(item, filtre, filterMode, displayMemberPath)) resultats.Add(item);
            }
        }
        return resultats;
    }
    public static List<object?> MaterialiserSourceSure(System.Collections.IEnumerable? source)
    {
        List<object?> items = new();
        if (source == null) return items;
        try
        {
            foreach (object? item in source) items.Add(item);
        }
        catch
        {
            return new List<object?>();
        }
        return items;
    }
}
