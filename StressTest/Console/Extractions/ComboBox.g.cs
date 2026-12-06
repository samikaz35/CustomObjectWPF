// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ComboBoxCustom.cs:1196 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:1342 le 2026-12-06 — adaptations : verbatim sauf visibilité (point d'entrée du callback DP simulé).
// Extrait de ComboBoxCustom.cs:1348 le 2026-12-06 — adaptations : verbatim sauf visibilité.
// Extrait de ComboBoxCustom.cs:1354 le 2026-12-06 — adaptations : verbatim sauf visibilité.
// Extrait de ComboBoxCustom.cs:1360 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:1377 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:1403 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:1444 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:1551 le 2026-12-06 — adaptations : SetCurrentValue des trois DP -> affectations des propriétés du simulateur ; RefreshDisplayText (affichage) et NommerBoutonChampUIA (nom UIA du bouton du champ) retirés ; RaiseEvent SelectionChanged -> compteur NombreEvenementsSelection (même condition v57 : !SilentUpdate.IsSilent && (elementChange || indexChange), où indexChange compare l'index synchronisé précédent — doublons Equals, C19 ; SilentUpdate extrait tel quel). RequestExplicitItem et IndexCacheDepuisListe (chemin clic ListBox interne) ne sont pas extraits : couverts par le scénario harnais VAL-26.
// Extrait de ComboBoxCustom.cs:1671 le 2026-12-06 — adaptations : corps de OnItemsSourceChangedInternal : l'abonnement INotifyCollectionChanged lié à l'arbre (DesabonnerCollection / référence / AbonnerCollection si IsLoaded, 2026-12-05) est retiré (les tests appellent ChangerCollection explicitement pour simuler CollectionChanged) ; oldSource (inutilisé dans le corps) est retiré de la signature ; reconstruction du cache en place (Clear + AddRange, cache stable lot 4B) ; RafraichirVueDediee retiré (vue WPF hors extraction).
// Extrait de ComboBoxCustom.cs:1707 le 2026-12-06 — adaptations : corps de OnItemsCollectionChanged (v59, lot 4B) : les arguments de l'événement deviennent des paramètres (action, listes, indices) ; la source du repli et du filet de compte devient le paramètre newSource (l'original relit ItemsSource, déjà à jour quand CollectionChanged roule) ; RafraichirVueDediee (vue WPF) est retiré. L'application incrémentale et les décisions de sélection sont verbatim.
// Extrait de ComboBoxCustom.cs:1916 le 2026-12-06 — adaptations : verbatim sauf visibilité (application incrémentale du cache stable, v59 lot 4B : testée directement + fuzz contre re-matérialisation).
// Extrait de ComboBoxCustom.cs:1982 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:1997 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2005 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2067 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2091 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2117 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2152 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2184 le 2026-12-06 — adaptations : verbatim sauf visibilité (vérification d'invariants).
// Extrait de ComboBoxCustom.cs:2207 le 2026-12-06 — adaptations : verbatim sauf visibilité (occurrence des doublons égaux, VAL-08 re-vérification 2026-12-06 : même référence, puis même rang parmi les égaux).
// Extrait de ComboBoxCustom.cs:2233 le 2026-12-06 — adaptations : verbatim sauf visibilité (vérification d'invariants).
// Extrait de ComboBoxCustom.cs:2242 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2274 le 2026-12-06 — adaptations : verbatim sauf visibilité.
// Extrait de ComboBoxCustom.cs:2294 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2311 le 2026-12-06 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2373 le 2026-12-06 — adaptations : verbatim (indexeurs cachés par type, v58 W7).
// Extrait de ComboBoxCustom.cs:2558 le 2026-12-06 — adaptations : version ComboBox de GetDisplayText (résolution par GetPathValue, chemins pointés et indexeurs) : DP -> paramètre. Extraite pour comparer avec la version AutoCompleteBox.
// Extrait de ComboBoxCustom.cs:2589 le 2026-12-06 — adaptations : verbatim (audit 2026-12-05 : ResoudreTexteAffiche délègue à ResoudreValeurAffiche, valeur brute pour le ItemStringFormat gardé de ListBox/TabControl).

#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Reflection;

namespace StressConsole.Extractions;

// Simulateur de la machine à états de sélection de ComboBoxCustom :
// les trois DP SelectedItem/SelectedIndex/SelectedValue deviennent
// des propriétés posées par SyncSelection, l'événement
// SelectionChanged devient un compteur, RefreshDisplayText
// (affichage) est hors extraction. Les méthodes extraites gardent
// leurs noms et leurs corps. Le cache est stable et
// l'application des CollectionChanged est incrémentale
// (v59, lot 4B) : ChangerCollectionIncrementale rejoue les
// arguments, ChangerCollection (Reset) garde la sémantique
// historique des tests.
public sealed class ComboSyncSim
{
    private bool _isSyncingSelection;
    private int _dernierIndexSynchronise = -1;
    // Cache stable (v59, lot 4B) : jamais remplacé, muté en
    // place — la vue dédiée WPF (hors extraction) pointe
    // dessus dans le contrôle réel.
    private readonly List<object?> _itemsCache = new();
    private bool _sourceEchouee;
    private SelectionRequestKind _pendingKind = SelectionRequestKind.None;
    private object? _pendingItemOrValue;
    private int _pendingIndex;

    public object? SelectedItem { get; private set; }
    public int SelectedIndex { get; private set; } = -1;
    public object? SelectedValue { get; private set; }
    public string? SelectedValuePath { get; private set; }
    public string? DisplayMemberPath { get; set; }
    public IReadOnlyList<object?> ItemsCache => _itemsCache;
    public int NombreEvenementsSelection { get; private set; }
    public string TypeDemandeEnAttente => _pendingKind.ToString();

    // Simule le callback DP de SelectedValuePath (la valeur est
    // déjà posée quand le callback roule).
    public void ChangerSelectedValuePath(string? nouveauChemin)
    {
        SelectedValuePath = nouveauChemin;
        OnSelectedValuePathChangedInternal();
    }
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> _cacheSegmentsChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesChemin = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo? Chaine, PropertyInfo? Entier, bool ChaineAmbigue)> _cacheIndexeursChemin = new();

    // Compteurs des caches (v58, W7) : surface de test seulement,
    // pour prouver que la recherche PropertyInfo est cachée
    // (le compte ne bouge plus après la première résolution).
    public static int NombreEntreesCacheProprietes => _cacheProprietesChemin.Count;
    public static int NombreEntreesCacheIndexeurs => _cacheIndexeursChemin.Count;
    public static int NombreEntreesCacheSegments => _cacheSegmentsChemin.Count;
    private enum SelectionRequestKind { None, Item, Index, Value }
    public void OnSelectedItemChangedInternal(object? oldItem, object? newItem)
    {
        if (_isSyncingSelection) return;
        RequestItem(newItem, oldItem);
    }
    public void OnSelectedIndexChangedInternal(int newIndex)
    {
        if (_isSyncingSelection) return;
        RequestIndex(newIndex);
    }
    public void OnSelectedValueChangedInternal(object? newValue)
    {
        if (_isSyncingSelection) return;
        RequestValue(newValue);
    }
    private void OnSelectedValuePathChangedInternal()
    {
        if (_isSyncingSelection) return;
        // Le chemin change : SelectedValue se recalcule à partir de
        // l'élément choisi, la sélection ne bouge pas. Une valeur en
        // attente est gardée telle quelle : elle se résoudra avec le
        // nouveau chemin quand les items arriveront.
        object? current = SelectedItem;
        if (current != null)
            SyncSelection(current, current, SelectedIndex, GetPathValue(current, SelectedValuePath));
        else if (_pendingKind == SelectionRequestKind.None)
            SyncSelection(null, null, -1, null);
        // Sinon (index ou valeur en attente) : les valeurs en attente
        // sont gardées telles quelles, la résolution utilisera le
        // nouveau chemin.
    }
    private void RequestItem(object? item, object? oldItem)
    {
        if (item == null)
        {
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(null, oldItem, -1, null);
            return;
        }
        if (_itemsCache.Count == 0)
        {
            // Items pas encore là (pose en XAML avant ItemsSource,
            // RA6.1) : demande en attente, affichage optimiste.
            _pendingKind = SelectionRequestKind.Item;
            _pendingItemOrValue = item;
            SyncSelection(item, oldItem, -1, GetPathValue(item, SelectedValuePath));
            return;
        }
        _pendingKind = SelectionRequestKind.None;
        // Pose explicite par référence (re-vérification
        // 2026-12-06) : SelectedItem posé sur la 2ᵉ
        // occurrence d'un doublon égal doit sélectionner
        // cette occurrence (parité Selector), pas la
        // première égale.
        SyncSelection(item, oldItem, IndexOccurrence(item, null), GetPathValue(item, SelectedValuePath), comparerIndex: true);
    }
    private void RequestIndex(int index)
    {
        object? oldItem = SelectedItem;
        if (index < 0)
        {
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(null, oldItem, -1, null);
            return;
        }
        if (_itemsCache.Count == 0)
        {
            if (_sourceEchouee)
            {
                // Source définitivement vide (W6) : pas d'attente,
                // pas d'index optimiste — résolution stricte.
                _pendingKind = SelectionRequestKind.None;
                SyncSelection(null, oldItem, -1, null);
                return;
            }
            _pendingKind = SelectionRequestKind.Index;
            _pendingIndex = index;
            SyncSelection(null, oldItem, index, null);
            return;
        }
        _pendingKind = SelectionRequestKind.None;
        if (index < _itemsCache.Count)
        {
            object? item = _itemsCache[index];
            // Index explicite : avec des doublons Equals, l'index posé
            // reste celui demandé (IndexOf donnerait le premier), et
            // SelectionChanged compare l'index (v57, C19) : passer
            // de 0 à 1 entre deux éléments égaux lève l'événement.
            SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath), comparerIndex: true);
        }
        else
        {
            // Hors limites : effacer, index effectif -1 (précédent WPF).
            SyncSelection(null, oldItem, -1, null);
        }
    }
    private void RequestValue(object? value)
    {
        object? oldItem = SelectedItem;
        if (value == null)
        {
            // Null efface : il ne matche pas un élément dont la valeur
            // de chemin serait null (précédent WPF).
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(null, oldItem, -1, null);
            return;
        }
        if (_itemsCache.Count == 0)
        {
            if (_sourceEchouee)
            {
                _pendingKind = SelectionRequestKind.None;
                SyncSelection(null, oldItem, -1, null);
                return;
            }
            _pendingKind = SelectionRequestKind.Value;
            _pendingItemOrValue = value;
            SyncSelection(null, oldItem, -1, value);
            return;
        }
        _pendingKind = SelectionRequestKind.None;
        int index = IndexOfValue(value);
        if (index >= 0)
        {
            object? item = _itemsCache[index];
            SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath), comparerIndex: true);
        }
        else
        {
            SyncSelection(null, oldItem, -1, null);
        }
    }
    private void SyncSelection(object? newItem, object? oldItem, int newIndex, object? newValue, bool comparerIndex = false)
    {
        int ancienIndex = _dernierIndexSynchronise;
        _isSyncingSelection = true;
        try
        {
            SelectedItem = newItem;
            SelectedIndex = newIndex;
            SelectedValue = newValue;
        }
        finally
        {
            _isSyncingSelection = false;
        }
        _dernierIndexSynchronise = newIndex;

        
        bool elementChange = !BornesExtrait.EgalSur(oldItem, newItem);
        bool indexChange = comparerIndex && ancienIndex != newIndex;
        if (!SilentUpdate.IsSilent && (elementChange || indexChange)) NombreEvenementsSelection++;
        // Événements UIA de sélection (audit UIA 2026-12-05,
        // équipe D) : le motif Selection du peer doit
        // annoncer le changement aux clients d'accessibilité
        // comme le Selector de base le fait depuis son
        // callback de sélection — y compris sous SilentUpdate
        // (l'état effectif a changé, le client relit l'état).
            }
    public void RemplacerItems(System.Collections.IEnumerable? newSource)
    {
        
        bool wasReady = _itemsCache.Count > 0;
        List<object?> oldCache = new(_itemsCache);
        // Reconstruction EN PLACE du cache stable (v59, lot 4B) :
        // la vue dédiée pointe sur cette liste, la remplacer
        // la laisserait sur un cache périmé.
        _itemsCache.Clear();
        _itemsCache.AddRange(MaterializeItems(newSource, out _sourceEchouee));
        // RafraichirVueDediee : vue WPF dédiée, hors extraction.

        if (_itemsCache.Count > 0)
        {
            ResolveOnReplacement(oldCache);
        }
        else if (wasReady)
        {
            // La liste vient de se vider par remplacement : la
            // sélection ne peut plus exister.
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(null, SelectedItem, -1, null);
        }
        else
        {
            // Rien de matérialisé encore : une demande en attente
            // reste en attente (elle ne doit pas être effacée par
            // l'arrivée d'une source encore vide).
            // RefreshDisplayText : affichage, hors extraction.
        }
        }
    public void ChangerCollectionIncrementale(NotifyCollectionChangedAction action, System.Collections.IList? newItems, System.Collections.IList? oldItems, int newStartingIndex, int oldStartingIndex, System.Collections.IEnumerable? newSource)
    {
        // Copie AVANT mutation (v59, lot 4B) : les décisions de
        // sélection ci-dessous (ResolveOnGrowth,
        // RevalidateCurrentSelection, TryResolvePendingLenient)
        // comparent l'ancien et le nouveau cache — avant, la
        // rematérialisation créait une nouvelle liste et
        // l'ancienne référence servait de copie ; le cache
        // stable impose une copie explicite.
        List<object?> oldCache = new(_itemsCache);

        // Application incrémentale (v59, lot 4B) : avant, chaque
        // changement re-matérialisait toute la source — charger
        // 10 000 items par Add un par un coûtait O(n²) copies.
        // Les arguments de l'événement sont appliqués au cache
        // stable après validation stricte (indices et tranche
        // retirée vérifiés) ; tout argument incohérent, un
        // Reset ou une source hostile retombe sur la
        // re-matérialisation complète (comportement d'avant).
        bool applique = AppliquerChangementIncremental(
            _itemsCache, action, newItems, oldItems, newStartingIndex, oldStartingIndex);
        if (applique)
        {
            // Filet anti-désynchronisation : un Add ne porte
            // aucune tranche vérifiable ; si la source est une
            // IList, son compte doit égaler celui du cache après
            // application, sinon les arguments mentaient (ou un
            // événement a été manqué) et on re-matérialise.
            try
            {
                if (newSource is System.Collections.IList listeSource
                    && listeSource.Count != _itemsCache.Count)
                    applique = false;
            }
            catch
            {
                applique = false;
            }
        }
        if (!applique)
        {
            _itemsCache.Clear();
            _itemsCache.AddRange(MaterializeItems(newSource, out _sourceEchouee));
        }
        // RafraichirVueDediee : vue WPF dédiée, hors extraction.

        if (_itemsCache.Count == 0)
        {
            object? current = SelectedItem;
            if (current != null && ContainsItem(oldCache, current))
            {
                // L'élément choisi vient d'être retiré : effacer.
                _pendingKind = SelectionRequestKind.None;
                SyncSelection(null, current, -1, null);
            }
            else if (current != null)
            {
                // Élément absent gardé : il redevient une demande en
                // attente pour le prochain peuplement.
                _pendingKind = SelectionRequestKind.Item;
                _pendingItemOrValue = current;
            }
            return;
        }

        if (oldCache.Count == 0)
        {
            ResolveOnGrowth();
            return;
        }

        if (_pendingKind == SelectionRequestKind.Index || _pendingKind == SelectionRequestKind.Value)
        {
            TryResolvePendingLenient();
            return;
        }

        RevalidateCurrentSelection(oldCache);
        }
    // Compatibilité tests historiques : un changement de
    // collection sans arguments détaillés = Reset, donc
    // re-matérialisation depuis newSource (sémantique
    // d'avant le lot 4B, gardée pour les tests qui
    // simulent « la collection vaut maintenant ceci »).
    public void ChangerCollection(System.Collections.IEnumerable? newSource)
        => ChangerCollectionIncrementale(NotifyCollectionChangedAction.Reset, null, null, -1, -1, newSource);
    public static bool AppliquerChangementIncremental(
        List<object?> cache,
        NotifyCollectionChangedAction action,
        System.Collections.IList? newItems,
        System.Collections.IList? oldItems,
        int newStartingIndex,
        int oldStartingIndex)
    {
        try
        {
            switch (action)
            {
                case NotifyCollectionChangedAction.Add:
                {
                    if (newItems == null || newItems.Count == 0) return false;
                    if (newStartingIndex < 0 || newStartingIndex > cache.Count) return false;
                    cache.InsertRange(newStartingIndex, CopierItems(newItems));
                    return true;
                }
                case NotifyCollectionChangedAction.Remove:
                {
                    if (!TrancheValide(cache, oldItems, oldStartingIndex)) return false;
                    cache.RemoveRange(oldStartingIndex, oldItems!.Count);
                    return true;
                }
                case NotifyCollectionChangedAction.Replace:
                {
                    if (newItems == null || oldItems == null || newItems.Count != oldItems.Count) return false;
                    if (!TrancheValide(cache, oldItems, oldStartingIndex)) return false;
                    List<object?> remplacements = CopierItems(newItems);
                    for (int i = 0; i < remplacements.Count; i++)
                        cache[oldStartingIndex + i] = remplacements[i];
                    return true;
                }
                case NotifyCollectionChangedAction.Move:
                {
                    if (newItems == null || oldItems == null || newItems.Count != oldItems.Count) return false;
                    if (!TrancheValide(cache, oldItems, oldStartingIndex)) return false;
                    int nombre = oldItems.Count;
                    // Après retrait, l'insertion vise l'index final :
                    // borne = Count - nombre (dernier index final
                    // Count - 1 pour un seul élément).
                    if (newStartingIndex < 0 || newStartingIndex > cache.Count - nombre) return false;
                    if (newStartingIndex == oldStartingIndex) return true;
                    List<object?> deplaces = cache.GetRange(oldStartingIndex, nombre);
                    cache.RemoveRange(oldStartingIndex, nombre);
                    cache.InsertRange(newStartingIndex, deplaces);
                    return true;
                }
                default:
                    // Reset et actions inconnues : repli.
                    return false;
            }
        }
        catch
        {
            // Arguments hostiles (une IList d'arguments qui lève) :
            // repli sur la re-matérialisation gardée, comme
            // MaterializeItems absorbe un énumérateur qui lève.
            return false;
        }
    }
    private static bool TrancheValide(List<object?> cache, System.Collections.IList? items, int debut)
    {
        if (items == null || items.Count == 0) return false;
        if (debut < 0 || debut > cache.Count - items.Count) return false;
        for (int i = 0; i < items.Count; i++)
        {
            if (!BornesExtrait.EgalSur(cache[debut + i], items[i])) return false;
        }
        return true;
    }
    private static List<object?> CopierItems(System.Collections.IList items)
    {
        List<object?> copie = new(items.Count);
        foreach (object? item in items) copie.Add(item);
        return copie;
    }
    private void ResolveOnReplacement(List<object?> oldCache)
    {
        object? oldItem = SelectedItem;

        if (_pendingKind == SelectionRequestKind.None)
        {
            if (oldItem == null)
            {
                SyncSelection(null, oldItem, -1, null);
                return;
            }
            int keptIndex = IndexOccurrence(oldItem, oldCache);
            if (keptIndex >= 0)
                SyncSelection(oldItem, oldItem, keptIndex, GetPathValue(oldItem, SelectedValuePath),
                    comparerIndex: _dernierIndexSynchronise < 0);
            else
                SyncSelection(null, oldItem, -1, null);
            return;
        }

        SelectionRequestKind kind = _pendingKind;
        _pendingKind = SelectionRequestKind.None;

        if (kind == SelectionRequestKind.Item)
        {
            object? item = _pendingItemOrValue;
            int index = IndexOfItem(item);
            if (index >= 0)
                SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath));
            else
                SyncSelection(null, oldItem, -1, null);
        }
        else if (kind == SelectionRequestKind.Index)
        {
            if (_pendingIndex < _itemsCache.Count)
            {
                object? item = _itemsCache[_pendingIndex];
                SyncSelection(item, oldItem, _pendingIndex, GetPathValue(item, SelectedValuePath));
            }
            else
            {
                SyncSelection(null, oldItem, -1, null);
            }
        }
        else // Value
        {
            int index = IndexOfValue(_pendingItemOrValue);
            if (index >= 0)
            {
                object? item = _itemsCache[index];
                SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath));
            }
            else
            {
                SyncSelection(null, oldItem, -1, null);
            }
        }
    }
    private void ResolveOnGrowth()
    {
        object? oldItem = SelectedItem;

        if (_pendingKind == SelectionRequestKind.None)
        {
            if (oldItem != null)
                SyncSelection(oldItem, oldItem, IndexOccurrence(oldItem, null), GetPathValue(oldItem, SelectedValuePath),
                    comparerIndex: _dernierIndexSynchronise < 0);
            return;
        }

        if (_pendingKind == SelectionRequestKind.Item)
        {
            object? item = _pendingItemOrValue;
            _pendingKind = SelectionRequestKind.None;
            SyncSelection(item, oldItem, IndexOccurrence(item, null), GetPathValue(item, SelectedValuePath),
                comparerIndex: _dernierIndexSynchronise < 0);
            return;
        }

        TryResolvePendingLenient();
    }
    private void TryResolvePendingLenient()
    {
        object? oldItem = SelectedItem;

        if (_pendingKind == SelectionRequestKind.Index)
        {
            if (_pendingIndex < _itemsCache.Count)
            {
                _pendingKind = SelectionRequestKind.None;
                object? item = _itemsCache[_pendingIndex];
                SyncSelection(item, oldItem, _pendingIndex, GetPathValue(item, SelectedValuePath));
            }
            // Sinon l'attente reste : la liste peut encore grandir.
        }
        else if (_pendingKind == SelectionRequestKind.Value)
        {
            int index = IndexOfValue(_pendingItemOrValue);
            if (index >= 0)
            {
                _pendingKind = SelectionRequestKind.None;
                object? item = _itemsCache[index];
                SyncSelection(item, oldItem, index, GetPathValue(item, SelectedValuePath));
            }
        }
    }
    private void RevalidateCurrentSelection(List<object?> oldCache)
    {
        object? current = SelectedItem;
        if (current == null) return;

        int index = IndexOccurrence(current, oldCache);
        if (index >= 0)
        {
            // Toujours là (peut-être déplacé) : l'index suit
            // l'occurrence, sans événement — sauf apparition
            // (absent gardé qui vient d'entrer : index -1 ->
            // i, événement + UIA, re-vérification 2026-12-06).
            SyncSelection(current, current, index, GetPathValue(current, SelectedValuePath),
                comparerIndex: _dernierIndexSynchronise < 0);
        }
        else if (ContainsItem(oldCache, current))
        {
            // Retiré de la collection : effacer.
            SyncSelection(null, current, -1, null);
        }
        else
        {
            // Absent gardé (posé directement) : toujours en attente d'apparition.
            SyncSelection(current, current, -1, GetPathValue(current, SelectedValuePath));
        }
    }
    private static List<object?> MaterializeItems(System.Collections.IEnumerable? source, out bool echouee)
    {
        List<object?> items = new();
        echouee = false;
        if (source == null) return items;
        try
        {
            if (source is System.Collections.IList list)
            {
                // Count lu UNE fois (audit exhaustif 2026-12-05) :
                // relu à chaque tour, un Count hostile qui grandit
                // à chaque lecture rendait la boucle infinie (gel
                // de l'UI, aucun catch ne l'attrape). Un indexeur
                // qui lève reste absorbé par le catch ci-dessous.
                int compte = list.Count;
                for (int i = 0; i < compte; i++) items.Add(list[i]);
            }
            else
            {
                foreach (object? item in source) items.Add(item);
            }
        }
        catch
        {
            // Énumérateur qui lève (W6) : source vide définitive,
            // aucun item partiel ne survit.
            echouee = true;
            return new List<object?>();
        }
        return items;
    }
    public int IndexOfItem(object? item)
    {
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (BornesExtrait.EgalSur(_itemsCache[i], item)) return i;
        }
        return -1;
    }
    public int IndexOccurrence(object? item, List<object?>? oldCache)
    {
        int actuel = _dernierIndexSynchronise;
        if (actuel >= 0 && actuel < _itemsCache.Count
            && ReferenceEquals(_itemsCache[actuel], item))
            return actuel;
        for (int i = 0; i < _itemsCache.Count; i++)
            if (ReferenceEquals(_itemsCache[i], item)) return i;
        int rang = 0;
        if (oldCache != null && actuel >= 0)
        {
            for (int i = 0; i < Math.Min(actuel, oldCache.Count); i++)
                if (BornesExtrait.EgalSur(oldCache[i], item)) rang++;
        }
        int vu = 0;
        int premier = -1;
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (!BornesExtrait.EgalSur(_itemsCache[i], item)) continue;
            if (premier < 0) premier = i;
            if (vu == rang) return i;
            vu++;
        }
        return premier;
    }
    public int IndexOfValue(object? value)
    {
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (BornesExtrait.EgalSur(GetPathValue(_itemsCache[i], SelectedValuePath), value)) return i;
        }
        return -1;
    }
    private static bool ContainsItem(List<object?> cache, object? item)
    {
        foreach (object? candidate in cache)
        {
            if (BornesExtrait.EgalSur(candidate, item)) return true;
        }
        return false;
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
    public static string GetDisplayText(object? item, string? displayMemberPath) => ResoudreTexteAffiche(item, displayMemberPath);

    // Résolution du texte d'affichage partagée avec le template
    // des items (ComboBoxDisplayTextConverter) : même résolution
    // gardée que SelectedValuePath (chemins pointés, indexeurs,
    // garde dictionnaire, bornes 512/32), ToString qui lève = "".
    // Le template des items passe par ici plutôt que par le
    // displayMemberPath de WPF : le moteur de binding de WPF
    // énumère les items IDictionary (EnumerableCollectionView)
    // sans protection et un dictionnaire hostile crashe le
    // Measure du dropdown (L2A-02).
    internal static string ResoudreTexteAffiche(object? item, string? displayMemberPath)
    {
        if (item == null) return string.Empty;
        try
        {
            return ResoudreValeurAffiche(item, displayMemberPath)?.ToString() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }
    internal static object? ResoudreValeurAffiche(object? item, string? displayMemberPath)
    {
        if (item == null) return null;
        try
        {
            return !string.IsNullOrEmpty(displayMemberPath)
                ? GetPathValue(item, displayMemberPath)
                : item;
        }
        catch
        {
            return null;
        }
    }
}
