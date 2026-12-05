// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de AutoCompleteBoxCustom.cs:26 le 2026-12-04 — adaptations : verbatim (énumération du mode de filtrage).
// Extrait de AutoCompleteBoxCustom.cs:1183 le 2026-12-04 — adaptations : DP DisplayMemberPath -> paramètre ; la résolution passe par GetPathValue (v57, C8 : chemins pointés, indexeurs, getters gardés), extrait ci-dessous ; le try/catch de repli est dans le corps verbatim.
// Extrait de AutoCompleteBoxCustom.cs:1226 le 2026-12-04 — adaptations : verbatim sauf visibilité (même résolution que ComboBoxCustom).
// Extrait de AutoCompleteBoxCustom.cs:1246 le 2026-12-04 — adaptations : verbatim.
// Extrait de AutoCompleteBoxCustom.cs:1263 le 2026-12-04 — adaptations : verbatim (getter gardé par try/catch dans l'original ; recherche PropertyInfo cachée par (type, nom), v58 W7).
// Extrait de AutoCompleteBoxCustom.cs:1325 le 2026-12-04 — adaptations : verbatim (indexeurs cachés par type, v58 W7).
// Extrait de HelpersInternes.cs:80 le 2026-12-04 — adaptations : SuggestionFilterHelper (v59, Lot 4C) verbatim sauf visibilité (internal -> public) ; caches de matérialisation/textes, filtrage incrémental, plafond effectif 1000. Remplace les anciennes extractions MatchesFilter/Filtrer/MaterialiserSourceSure d'AutoCompleteBoxCustom.cs (déplacées dans le helper partagé).

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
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
    // Wrappers de compatibilité (v59, Lot 4C) : les anciens points
    // d'entrée des tests passent maintenant par le helper partagé
    // extrait ci-dessous — même sémantique (Correspond =
    // l'ancien corps de MatchesFilter, plafond effectif près).
    public static bool MatchesFilter(object item, string filtre, AutoCompleteFilterMode filterMode, string? displayMemberPath)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        return SuggestionFilterHelper.Correspond(GetDisplayText(item, displayMemberPath), filtre, filterMode);
    }
    public static List<object?> Filtrer(IEnumerable<object?>? itemsSource, string filtre, int maxSuggestions, AutoCompleteFilterMode filterMode, string? displayMemberPath)
    {
        var filtreur = new SuggestionFilterHelper();
        filtreur.DefinirSource(itemsSource);
        return filtreur.Filtrer(filtre, filterMode, maxSuggestions,
            item => GetDisplayText(item, displayMemberPath)).Cast<object?>().ToList();
    }
    public static List<object?> MaterialiserSourceSure(System.Collections.IEnumerable? source)
        => SuggestionFilterHelper.MaterialiserSourceSure(source);
}
public sealed class SuggestionFilterHelper
{
    /// <summary>
    /// Plafond effectif de suggestions affichées quand
    /// MaxSuggestions vaut 0 ou moins (avant : illimité).
    /// Cohérent avec les plafonds du Lot 2 (propriété intacte,
    /// borne effective).
    /// </summary>
    public const int PlafondDefaut = 1000;

    private System.Collections.IEnumerable? _source;
    private System.Collections.Specialized.INotifyCollectionChanged? _observable;
    // Matérialisation cachée (null = à (re)faire).
    private List<object?>? _items;
    // Textes affichés cachés, par référence d'élément (null =
    // à (re)faire ; rempli paresseusement pendant les balayages).
    private Dictionary<object, string>? _textes;
    // Toutes les correspondances du dernier filtre, avant
    // plafond, dans l'ordre de la source (null = aucun filtrage
    // réutilisable).
    private List<object>? _candidats;
    private string? _dernierFiltre;
    private AutoCompleteFilterMode _dernierMode;

    /// <summary>
    /// Levée quand la source observable change : le contrôle
    /// refiltre (les caches sont déjà invalidés).
    /// </summary>
    public event Action? SourceChangee;

    /// <summary>
    /// Pose la source (callback d'ItemsSource) : désabonne
    /// l'ancienne collection observable, abonne la nouvelle,
    /// invalide les caches.
    /// </summary>
    public void DefinirSource(System.Collections.IEnumerable? source)
    {
        if (_observable != null) _observable.CollectionChanged -= Source_CollectionChanged;
        _source = source;
        _observable = source as System.Collections.Specialized.INotifyCollectionChanged;
        if (_observable != null) _observable.CollectionChanged += Source_CollectionChanged;
        InvaliderTout();
    }

    private void Source_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        InvaliderTout();
        SourceChangee?.Invoke();
    }

    /// <summary>
    /// Invalide les textes cachés et les candidats (changement de
    /// DisplayMemberPath) : la matérialisation, elle, reste
    /// valable (mêmes éléments, autres textes).
    /// </summary>
    public void InvaliderTextes()
    {
        _textes = null;
        _candidats = null;
        _dernierFiltre = null;
    }

    private void InvaliderTout()
    {
        _items = null;
        InvaliderTextes();
    }

    /// <summary>Limite affichée effective : MaxSuggestions si positif, sinon PlafondDefaut.</summary>
    public static int LimiteEffective(int maxSuggestions)
        => maxSuggestions > 0 ? maxSuggestions : PlafondDefaut;

    /// <summary>
    /// Le texte correspond-il au filtre ? (Contains/StartsWith,
    /// OrdinalIgnoreCase ; filtre vide = tout passe.) Même
    /// comparaison que les anciens MatchesFilter /
    /// MatchesSuggestionFilter des deux contrôles, factorisée ici.
    /// </summary>
    public static bool Correspond(string texte, string filtre, AutoCompleteFilterMode mode)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        return mode == AutoCompleteFilterMode.StartsWith
            ? texte.StartsWith(filtre, StringComparison.OrdinalIgnoreCase)
            : texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Le nouveau filtre prolonge-t-il l'ancien ? (Préfixe
    /// insensible à la casse : « po » prolonge « P » — les
    /// correspondances restent un sous-ensemble, la comparaison
    /// des textes étant elle aussi insensible à la casse.)
    /// </summary>
    public static bool EstProlongement(string nouveau, string? ancien)
        => ancien != null && nouveau.StartsWith(ancien, StringComparison.OrdinalIgnoreCase);

    // Matérialise la source sans planter (v58, W6/RA5.8 ; déplacé
    // des deux contrôles vers ce helper au Lot 4C) : un
    // énumérateur qui lève donne une source vide (aucune
    // suggestion) au lieu de planter la frappe qui a déclenché
    // le filtrage.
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

    /// <summary>
    /// Suggestions affichées pour ce filtre : les premières
    /// correspondances (ordre de la source, éléments null
    /// ignorés), jusqu'à la limite effective. texteDe calcule le
    /// texte affiché d'un élément (GetDisplayText du contrôle) ;
    /// il n'est appelé qu'une fois par élément et par
    /// invalidation, jamais pour un filtre vide.
    /// </summary>
    public List<object> Filtrer(string? filtre, AutoCompleteFilterMode mode, int maxSuggestions, Func<object?, string> texteDe)
    {
        string f = filtre ?? string.Empty;
        _items ??= MaterialiserSourceSure(_source);
        _textes ??= new Dictionary<object, string>(ReferenceEqualityComparer.Instance);

        List<object> candidats;
        if (_candidats != null && _dernierMode == mode && EstProlongement(f, _dernierFiltre))
        {
            // Incrémental : refiltrer les candidats précédents
            // (toutes les correspondances avant plafond).
            candidats = new List<object>(_candidats.Count);
            foreach (object item in _candidats)
            {
                if (f.Length == 0 || Correspond(TexteDe(item, texteDe), f, mode)) candidats.Add(item);
            }
        }
        else
        {
            candidats = new List<object>();
            foreach (object? item in _items)
            {
                if (item == null) continue;
                if (f.Length == 0 || Correspond(TexteDe(item, texteDe), f, mode)) candidats.Add(item);
            }
        }

        _candidats = candidats;
        _dernierFiltre = f;
        _dernierMode = mode;

        int limite = LimiteEffective(maxSuggestions);
        return candidats.Count <= limite ? new List<object>(candidats) : candidats.GetRange(0, limite);
    }

    private string TexteDe(object item, Func<object?, string> texteDe)
    {
        if (_textes!.TryGetValue(item, out string? texte)) return texte;
        texte = texteDe(item) ?? string.Empty;
        _textes[item] = texte;
        return texte;
    }
}
