// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ComboBoxCustom.cs:1828 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2028 le 2027-01-01 — adaptations : verbatim sauf visibilité (point d'entrée du callback DP simulé).
// Extrait de ComboBoxCustom.cs:2034 le 2027-01-01 — adaptations : verbatim sauf visibilité.
// Extrait de ComboBoxCustom.cs:2040 le 2027-01-01 — adaptations : verbatim sauf visibilité.
// Extrait de ComboBoxCustom.cs:2046 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2068 le 2027-01-01 — adaptations : verbatim sauf scrutation hors arbre retirée (chemin arbre WPF, couvert par VIE-16).
// Extrait de ComboBoxCustom.cs:2140 le 2027-01-01 — adaptations : verbatim sauf scrutation hors arbre retirée (chemin arbre WPF, couvert par VIE-16) ; le wrapper RequestIndex (diagnostic DiagTicks, v60) délègue à RequestIndexInterne, extrait sous le nom RequestIndex.
// Extrait de ComboBoxCustom.cs:2182 le 2027-01-01 — adaptations : verbatim sauf scrutation hors arbre retirée (chemin arbre WPF, couvert par VIE-16).
// Extrait de ComboBoxCustom.cs:2314 le 2027-01-01 — adaptations : Poses gardées des trois DP (PoserValeurComboGardee R-06 : null-d'abord anti-Equals DP) -> affectations des propriétés du simulateur ; RefreshDisplayText (affichage) et NommerBoutonChampUIA (nom UIA du bouton du champ) retirés ; RaiseEvent SelectionChanged -> compteur NombreEvenementsSelection (même condition v57 : !SilentUpdate.IsSilent && (elementChange || indexChange), où indexChange compare l'index synchronisé précédent — doublons Equals, C19 ; SilentUpdate extrait tel quel). RequestExplicitItem et IndexCacheDepuisListe (chemin clic ListBox interne) ne sont pas extraits : couverts par le scénario harnais VAL-26.
// Extrait de ComboBoxCustom.cs:2597 le 2027-01-01 — adaptations : corps de OnItemsSourceChangedInternal : l'abonnement INotifyCollectionChanged (DesabonnerCollection / référence / AbonnerCollection dès la pose, TPL-10 2026-12-06) est retiré (les tests appellent ChangerCollection explicitement pour simuler CollectionChanged) ; oldSource (inutilisé dans le corps) est retiré de la signature ; reconstruction du cache en place (Clear + AddRange, cache stable lot 4B) ; RafraichirVueDediee retiré (vue WPF hors extraction).
// Extrait de ComboBoxCustom.cs:2683 le 2027-01-01 — adaptations : corps de OnItemsCollectionChanged (v59, lot 4B) : les arguments de l'événement deviennent des paramètres (action, listes, indices) ; la source du repli et du filet de compte devient le paramètre newSource (l'original relit ItemsSource, déjà à jour quand CollectionChanged roule) ; RafraichirVueDediee (vue WPF) est retiré. L'application incrémentale et les décisions de sélection sont verbatim.
// Extrait de ComboBoxCustom.cs:3348 le 2027-01-01 — adaptations : verbatim sauf visibilité (application incrémentale du cache stable, v59 lot 4B : testée directement + fuzz contre re-matérialisation ; ListeSure -> List<object?>).
// Extrait de ComboBoxCustom.cs:3422 le 2027-01-01 — adaptations : verbatim (ListeSure -> List<object?> : même surface Count/indexeur).
// Extrait de ComboBoxCustom.cs:3442 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:2871 le 2027-01-01 — adaptations : verbatim (compte gardé des arguments d'événement, re-vérification INCC faible).
// Extrait de ComboBoxCustom.cs:2882 le 2027-01-01 — adaptations : verbatim sauf visibilité (compte attendu après changement, filet avant application).
// Extrait de ComboBoxCustom.cs:2963 le 2027-01-01 — adaptations : verbatim sauf visibilité (ajustement d'index par identité d'occurrence, -2 = identité retirée/remplacée).
// Extrait de ComboBoxCustom.cs:3649 le 2027-01-01 — adaptations : verbatim (réparation sélection périmée après changement de collection, it.8).
// Extrait de ComboBoxCustom.cs:3015 le 2027-01-01 — adaptations : verbatim (résolution incrémentale O(1)/O(tranche), re-vérification INCC faible).
// Extrait de ComboBoxCustom.cs:3099 le 2027-01-01 — adaptations : verbatim (valeur en attente : tranche ajoutée/remplacée seulement).
// Extrait de ComboBoxCustom.cs:3119 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:3135 le 2027-01-01 — adaptations : verbatim (absence prouvée : tranche seulement).
// Extrait de ComboBoxCustom.cs:3156 le 2027-01-01 — adaptations : verbatim (apparition par balayage complet, rang 0).
// Extrait de ComboBoxCustom.cs:3169 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:3183 le 2027-01-01 — adaptations : verbatim (tranche retirée qui vide le cache).
// Extrait de ComboBoxCustom.cs:3486 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:3548 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:3574 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:3604 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:3440 le 2027-01-01 — adaptations : verbatim sauf visibilité (plafond de matérialisation, re-vérification 2026-12-06).
// Extrait de ComboBoxCustom.cs:3679 le 2027-01-01 — adaptations : verbatim sauf enveloppe AccessCollection retirée (verrou WPF, hors console ; plafond 100 000).
// Extrait de ComboBoxCustom.cs:3768 le 2027-01-01 — adaptations : verbatim sauf visibilité (vérification d'invariants).
// Extrait de ComboBoxCustom.cs:3788 le 2027-01-01 — adaptations : verbatim sauf visibilité (occurrence des doublons égaux, VAL-08 re-vérification 2026-12-06 : même référence, puis même rang parmi les égaux).
// Extrait de ComboBoxCustom.cs:3876 le 2027-01-01 — adaptations : verbatim sauf visibilité (vérification d'invariants).
// Extrait de ComboBoxCustom.cs:3885 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:3917 le 2027-01-01 — adaptations : verbatim sauf visibilité.
// Extrait de ComboBoxCustom.cs:3937 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:3954 le 2027-01-01 — adaptations : verbatim.
// Extrait de ComboBoxCustom.cs:4016 le 2027-01-01 — adaptations : verbatim (indexeurs cachés par type, v58 W7).
// Extrait de ComboBoxCustom.cs:4282 le 2027-01-01 — adaptations : version ComboBox de GetDisplayText (résolution par GetPathValue, chemins pointés et indexeurs) : DP -> paramètre. Extraite pour comparer avec la version AutoCompleteBox.
// Extrait de ComboBoxCustom.cs:4313 le 2027-01-01 — adaptations : verbatim (audit 2026-12-05 : ResoudreTexteAffiche délègue à ResoudreValeurAffiche, valeur brute pour le ItemStringFormat gardé de ListBox/TabControl).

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
    private bool _selectionAbsenteSansEgal;
    private bool _rebalayerValeurEnAttente;

    public object? SelectedItem { get; private set; }
    public int SelectedIndex { get; private set; } = -1;
    public object? SelectedValue { get; private set; }
    public string? SelectedValuePath { get; private set; }
    public string? DisplayMemberPath { get; set; }
    public IReadOnlyList<object?> ItemsCache => _itemsCache;
    public int NombreEvenementsSelection { get; private set; }
    // Stabilisation d'offset VSP (VIE-15) : chemin layout WPF
    // (ScrollViewer/UpdateLayout), hors simulateur — couvert
    // par le scénario VIE-15 du harnais.
    private void StabiliserOffsetApresChangement() { }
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
        // Le chemin change : la preuve « aucune correspondance »
        // d'une valeur en attente ne vaut plus (re-vérification
        // INCC faible) — le prochain changement de collection
        // rebalayera en entier au lieu de la seule tranche.
        if (_pendingKind == SelectionRequestKind.Value) _rebalayerValeurEnAttente = true;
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
        // Même scrutation hors arbre que RequestIndex /
        // RequestValue (triage run 97c6278, famille VIE-16) :
        // un SelectedItem posé détaché sur un item ajouté
        // hors arbre résolvait contre le cache périmé
        // (IndexOccurrence = -1, sélection absente gardée) et
        // ne guérissait qu'au Loaded. Resynchroniser d'abord :
        // la résolution lit le cache frais, et oldItem est
        // relu après la revalidation de la resync.
        if (_itemsCache.Count == 0)
        {
            // Items pas encore là (pose en XAML avant ItemsSource,
            // RA6.1) : demande en attente, affichage optimiste.
            _pendingKind = SelectionRequestKind.Item;
            _pendingItemOrValue = item;
            SyncSelection(item, oldItem, -1, GetPathValue(item, SelectedValuePath));
            _selectionAbsenteSansEgal = true; // cache vide : aucun égal possible
            return;
        }
        _pendingKind = SelectionRequestKind.None;
        // Pose explicite par référence (re-vérification
        // 2026-12-06) : SelectedItem posé sur la 2ᵉ
        // occurrence d'un doublon égal doit sélectionner
        // cette occurrence (parité Selector), pas la
        // première égale.
        int indexPose = IndexOccurrence(item, null);
        SyncSelection(item, oldItem, indexPose, GetPathValue(item, SelectedValuePath), comparerIndex: true);
        // Pose absente : le balayage d'IndexOccurrence prouve
        // l'absence d'égal dans le cache (re-vérification INCC
        // faible) — le chemin incrémental ne testera que les
        // tranches à venir.
        if (indexPose < 0) _selectionAbsenteSansEgal = true;
    }
    public void RequestIndex(int index)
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
            _rebalayerValeurEnAttente = false; // cache vide : preuve fraîche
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
            // Poses individuelles gardées (FUZZ-03, run
            // 87032df) : une pose qui lève (binding
            // consommateur, callback) ne doit pas empêcher
            // les autres — l'état index posé / item null
            // observé au pas 119 venait d'une synchro
            // interrompue entre les poses.
            try { SelectedItem = newItem; } catch { /* réparation ci-dessous */ }
            try { SelectedIndex = newIndex; } catch { /* réparation ci-dessous */ }
            try { SelectedValue = newValue; } catch { /* valeur dérivée, jamais bloquante */ }
            // Réparation de cohérence : l'index et l'item
            // effectifs doivent refléter la résolution,
            // même si une pose a levé en chemin.
            try
            {
                if (SelectedIndex != newIndex) SelectedIndex = newIndex;
                if (!ReferenceEquals(SelectedItem, newItem)
                    && !(SelectedItem == null && newItem == null))
                    SelectedItem = newItem;
            }
            catch { /* état au mieux : la prochaine synchro répare */ }
        }
        finally
        {
            _isSyncingSelection = false;
        }
        _dernierIndexSynchronise = newIndex;
        // Une sélection présente ou effacée n'est plus une
        // absence prouvée (re-vérification INCC faible) : les
        // sites qui prouvent l'absence reposent le drapeau
        // après cet appel.
        if (newItem == null || newIndex >= 0) _selectionAbsenteSansEgal = false;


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
        // Garde de génération (re-vérification 2026-12-06) :
        // un indexeur/énumérateur consommateur qui repose
        // ItemsSource pendant MaterializeItems déclenche un
        // OnItemsSourceChangedInternal imbriqué qui
        // matérialise la nouvelle source ; sans garde, la
        // reprise externe écrasait ensuite le cache avec
        // l'ancienne source pendant que le DP vaut la
        // nouvelle. Matérialiser dans une liste locale,
        // abandonner si la source a changé entre-temps.
        List<object?> materiel = MaterializeItems(newSource, out bool echouee);
        _sourceEchouee = echouee;
        // Reconstruction EN PLACE du cache stable (v59, lot 4B) :
        // la vue dédiée pointe sur cette liste, la remplacer
        // la laisserait sur un cache périmé.
        _itemsCache.Clear();
        _itemsCache.AddRange(materiel);
        // Remplacement de source (L4B-04) : cartes à
        // reconstruire, élagage complet armé.
                        // RafraichirVueDediee : vue WPF dédiée, hors extraction.
        StabiliserOffsetApresChangement();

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
            // l'arrivée d'une source encore vide). Cache vide :
            // une sélection absente gardée est prouvée sans égal
            // (aucun item ne peut lui être égal).
            if (SelectedItem != null) _selectionAbsenteSansEgal = true;
            // RefreshDisplayText : affichage, hors extraction.
        }
        }
    public void ChangerCollectionIncrementale(NotifyCollectionChangedAction action, System.Collections.IList? newItems, System.Collections.IList? oldItems, int newStartingIndex, int oldStartingIndex, System.Collections.IEnumerable? newSource)
    {
        int oldCount = _itemsCache.Count;
        int selIdxAvant = _dernierIndexSynchronise;
        object? currentAvant = SelectedItem;
        int newCount = LireCompte(newItems);
        int oldItemsCount = LireCompte(oldItems);

        // Instantané de l'ancien cache, seulement quand la
        // résolution en a besoin (re-vérification INCC faible) :
        // avant, chaque Add copiait tout le cache (O(n) par
        // ajout, O(n²) sur un chargement) alors que le chemin
        // incrémental n'utilise l'ancien cache que si
        // l'identité de l'élément choisi est retirée ou
        // remplacée (rang d'occurrence et distinction
        // retiré/absent de RevalidateCurrentSelection).
        // AjusterIndexIncremental désigne ce cas avant la
        // mutation.
        List<object?>? oldCache = null;
        if (selIdxAvant >= 0
            && AjusterIndexIncremental(selIdxAvant, action, newStartingIndex, oldStartingIndex, newCount, oldItemsCount) == -2)
            oldCache = new List<object?>(_itemsCache);

        // Filet de compte AVANT application (re-vérification
        // INCC faible) : le compte attendu après le changement
        // est comparé au compte de la source IList avant de
        // muter le cache — un écart (arguments qui mentent,
        // événement manqué) retombe sur la re-matérialisation
        // avec le cache encore intact, donc un instantané
        // d'ancien cache exact. Le filet après application est
        // conservé pour la réentrance hostile pendant la copie
        // des arguments.
        bool applique = CompteCoherentSimulateur(newSource, action, oldCount, newCount, oldItemsCount)
            && AppliquerChangementIncremental(
                _itemsCache, action, newItems, oldItems, newStartingIndex, oldStartingIndex);
        if (applique && !CompteApresCoherentSimulateur(newSource))
            applique = false;
        if (!applique)
        {
            // Re-matérialisation complète (Reset, arguments
            // incohérents ou hostiles, filet de compte) :
            // l'instantané pris ici est l'ancien cache exact,
            // sauf réentrance hostile pendant l'application (le
            // cache a pu bouger : le rang d'occurrence y est
            // approché, le cache re-matérialisé reste exact).
            oldCache ??= new List<object?>(_itemsCache);
            _itemsCache.Clear();
            _itemsCache.AddRange(MaterializeItems(newSource, out _sourceEchouee));
        }
        // Drapeaux cartes/élagage (L4B-04) : append pur =
        // Add appliqué en fin de cache (l'index de départ
        // égale le compte d'avant) — les cartes UIA
        // s'étendront sans reconstruction. Tout le reste
        // (insertion médiane : les rangs d'occurrence
        // bougent ; retrait/remplacement/déplacement ;
        // re-matérialisation) invalide l'extension, et
        // tout sauf un Add appliqué arme l'élagage complet
        // des peers.
        bool appendPur = applique
            && action == NotifyCollectionChangedAction.Add
            && newStartingIndex == oldCount;
                if (!applique || action != NotifyCollectionChangedAction.Add)
        // Re-matérialisation complète = remplacement : Refresh
        // forcé (vue cohérente) ; incrémental liste fermée :
        // différé (voir RafraichirVueDediee).
        // RafraichirVueDediee : vue WPF dédiée, hors extraction.
        StabiliserOffsetApresChangement();

        if (_itemsCache.Count == 0)
        {
            object? current = SelectedItem;
            // Sans instantané (retrait incrémental qui vide le
            // cache sans menacer l'identité choisie), la
            // tranche retirée validée dit si l'élément choisi
            // était présent (même égalité que ContainsItem).
            bool etaitPresent = oldCache != null
                ? ContainsItem(oldCache, current)
                : ContientEgal(oldItems, current);
            if (current != null && etaitPresent)
            {
                // L'élément choisi vient d'être retiré : effacer.
                _pendingKind = SelectionRequestKind.None;
                SyncSelection(null, current, -1, null);
            }
            else if (current != null)
            {
                // Élément absent gardé : il redevient une demande
                // en attente pour le prochain peuplement. Cache
                // vide : absence prouvée sans égal.
                _pendingKind = SelectionRequestKind.Item;
                _pendingItemOrValue = current;
                _selectionAbsenteSansEgal = true;
            }
            ReparerSelectionPerimeeCombo();
            return;
        }

        if (oldCount == 0)
        {
            ResolveOnGrowth();
            ReparerSelectionPerimeeCombo();
            return;
        }

        if (applique)
        {
            ResoudreApresIncremental(action, newStartingIndex, oldStartingIndex,
                newCount, oldItemsCount, currentAvant, selIdxAvant, oldCache);
            ReparerSelectionPerimeeCombo();
            return;
        }

        if (_pendingKind == SelectionRequestKind.Index || _pendingKind == SelectionRequestKind.Value)
        {
            TryResolvePendingLenient();
            ReparerSelectionPerimeeCombo();
            return;
        }

        RevalidateCurrentSelection(oldCache!);
        ReparerSelectionPerimeeCombo();
        }
    // Cohérence de compte du simulateur (re-vérification INCC
    // faible) : mêmes gardes que CompteCoherent /
    // CompteApresCoherent du contrôle, la source devient le
    // paramètre newSource des tests.
    private bool CompteCoherentSimulateur(System.Collections.IEnumerable? newSource, NotifyCollectionChangedAction action, int oldCount, int newCount, int oldItemsCount)
    {
        int attendu = CompteApresChangement(oldCount, action, newCount, oldItemsCount);
        if (attendu < 0) return false;
        try { return newSource is not System.Collections.IList liste || liste.Count == attendu; }
        catch { return false; }
    }

    private bool CompteApresCoherentSimulateur(System.Collections.IEnumerable? newSource)
    {
        try { return newSource is not System.Collections.IList liste || liste.Count == _itemsCache.Count; }
        catch { return false; }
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
                    // Indices New/Old différents (constructeur
                    // public à 5 arguments) : l'application
                    // écrit à OldStartingIndex pendant que la
                    // résolution lit NewStartingIndex — valeur
                    // en attente manquée et preuve d'absence
                    // durablement fausse. Rematérialisation
                    // (re-vérification 2026-12-06).
                    if (newStartingIndex != oldStartingIndex) return false;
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
        // Capacité bornée (re-vérification cycle de vie/hostiles
        // 2026-12-06) : un Count hostile énorme allouait le
        // tableau de la copie d'un coup (OOM avant la première
        // lecture) ; la copie elle-même s'arrête au plafond de
        // matérialisation — au-delà, l'appelant incrémental
        // retombera sur la re-matérialisation bornée (les
        // comptes ne concorderont plus).
        // Une seule lecture de Count borne la copie
        // (VAL-57) : un Count hostile croissant ne change
        // plus la taille copiée d'un appel à l'autre. Repli
        // indexeur (même borne) seulement si l'énumérateur
        // refuse avant tout item ; un énumérateur qui lève
        // après des items partiels propage — l'appelant
        // incrémental retombe sur la re-matérialisation
        // bornée (aucune écriture partielle du cache : la
        // copie précède toute mutation).
        int compte = items.Count;
        if (compte < 0) compte = 0;
        int borne = Math.Min(compte, MaxItemsMaterialises);
        List<object?> copie = new(borne);
        bool enumerationReussie = false;
        try
        {
            foreach (object? item in items)
            {
                if (copie.Count >= borne) break;
                copie.Add(item);
            }
            enumerationReussie = true;
        }
        catch
        {
            if (copie.Count > 0) throw;
        }
        if (!enumerationReussie)
        {
            for (int i = 0; i < borne; i++) copie.Add(items[i]);
        }
        return copie;
    }
    private static int LireCompte(System.Collections.IList? items)
    {
        if (items == null) return -1;
        try { return items.Count; }
        catch { return -1; }
    }
    public static int CompteApresChangement(
        int compteAvant, NotifyCollectionChangedAction action, int newCount, int oldCount)
    {
        if (compteAvant < 0) return -1;
        return action switch
        {
            NotifyCollectionChangedAction.Add => newCount < 0 ? -1 : compteAvant + newCount,
            NotifyCollectionChangedAction.Remove => oldCount < 0 ? -1 : compteAvant - oldCount,
            NotifyCollectionChangedAction.Replace => newCount < 0 || oldCount < 0 ? -1 : compteAvant + newCount - oldCount,
            NotifyCollectionChangedAction.Move => newCount < 0 || oldCount < 0 || newCount != oldCount ? -1 : compteAvant,
            _ => -1,
        };
    }
    public static int AjusterIndexIncremental(
        int indexSelection,
        NotifyCollectionChangedAction action,
        int newStartingIndex,
        int oldStartingIndex,
        int newCount,
        int oldCount)
    {
        switch (action)
        {
            case NotifyCollectionChangedAction.Add:
                if (newStartingIndex < 0 || newCount <= 0) return -2;
                return newStartingIndex <= indexSelection
                    ? indexSelection + newCount
                    : indexSelection;
            case NotifyCollectionChangedAction.Remove:
                if (oldStartingIndex < 0 || oldCount <= 0) return -2;
                if (indexSelection < oldStartingIndex) return indexSelection;
                if (indexSelection >= oldStartingIndex + oldCount) return indexSelection - oldCount;
                return -2;
            case NotifyCollectionChangedAction.Replace:
                if (oldStartingIndex < 0 || oldCount <= 0 || newCount < 0) return -2;
                if (indexSelection >= oldStartingIndex && indexSelection < oldStartingIndex + oldCount)
                    return -2;
                return indexSelection >= oldStartingIndex + oldCount
                    ? indexSelection + newCount - oldCount
                    : indexSelection;
            case NotifyCollectionChangedAction.Move:
            {
                if (oldStartingIndex < 0 || newStartingIndex < 0 || oldCount <= 0 || newCount != oldCount) return -2;
                if (indexSelection >= oldStartingIndex && indexSelection < oldStartingIndex + oldCount)
                    return newStartingIndex + (indexSelection - oldStartingIndex);
                int apresRetrait = indexSelection >= oldStartingIndex + oldCount
                    ? indexSelection - oldCount
                    : indexSelection;
                return apresRetrait >= newStartingIndex ? apresRetrait + oldCount : apresRetrait;
            }
            default:
                return -2;
        }
    }
    private void ReparerSelectionPerimeeCombo()
    {
        try
        {
            object? current = SelectedItem;
            if (current == null || _dernierIndexSynchronise < 0) return;
            // Mémo d'index d'abord (L4B-04) : l'item choisi
            // encore à son index synchronisé, par identité
            // de référence, prouve sa présence en O(1) sans
            // code consommateur (EgalSur rend vrai sur même
            // référence) ; le balayage complet ne part que
            // si le mémo est périmé — même détection de
            // disparition, même réparation.
            int indexMemo = _dernierIndexSynchronise;
            if (indexMemo < _itemsCache.Count
                && ReferenceEquals(_itemsCache[indexMemo], current)) return;
            if (IndexOfItem(current) >= 0) return;
            SyncSelection(null, current, -1, null);
        }
        catch { /* Filet au mieux : la prochaine résolution réessaiera. */ }
    }
    private void ResoudreApresIncremental(
        NotifyCollectionChangedAction action,
        int newStartingIndex,
        int oldStartingIndex,
        int newCount,
        int oldItemsCount,
        object? current,
        int selIdxAvant,
        List<object?>? oldCache)
    {
        if (_pendingKind == SelectionRequestKind.Index)
        {
            TryResolvePendingLenient();
            return;
        }
        if (_pendingKind == SelectionRequestKind.Value)
        {
            ResoudreValeurEnAttenteIncrementale(action, newStartingIndex, newCount, current);
            return;
        }
        if (current == null) return;

        if (selIdxAvant >= 0)
        {
            int ajuste = AjusterIndexIncremental(
                selIdxAvant, action, newStartingIndex, oldStartingIndex, newCount, oldItemsCount);
            if (ajuste == -2)
            {
                // Identité retirée ou remplacée : sémantique
                // complète sur l'instantané pris avant la
                // mutation (rang d'occurrence, distinction
                // retiré/absent).
                if (oldCache != null) RevalidateCurrentSelection(oldCache);
                else ResoudreSelectionAbsente(current);
                return;
            }
            // Vérification par égalité, pas par référence :
            // SelectedItem peut être une instance égale
            // distincte posée par l'application (l'occurrence
            // choisie est celle de l'index, pas de
            // l'instance) — le delta d'index suit
            // l'occurrence, l'égalité à l'index ajusté la
            // confirme (parité Selector : ItemInfo indexé).
            if (ajuste >= 0 && ajuste < _itemsCache.Count
                && BornesExtrait.EgalSur(_itemsCache[ajuste], current))
            {
                // Instance fraîche du cache (re-vérification
                // 2026-12-06) : garder « current » laissait
                // SelectedItem pointer une instance retirée
                // quand l'occurrence choisie était remplacée
                // par une égale distincte (texte affiché de
                // l'ancienne instance). L'instance du cache
                // à l'index ajusté est la vraie occurrence.
                SyncSelection(_itemsCache[ajuste], current, ajuste, GetPathValue(_itemsCache[ajuste], SelectedValuePath));
                return;
            }
            // Arguments désynchronisés (filet de compte passé
            // mais contenu mensonger) : repli par balayages,
            // comme RevalidateCurrentSelection sans ancien
            // cache — la référence d'abord, l'égalité ensuite.
            for (int i = 0; i < _itemsCache.Count; i++)
            {
                if (!ReferenceEquals(_itemsCache[i], current)) continue;
                SyncSelection(current, current, i, GetPathValue(current, SelectedValuePath));
                return;
            }
            ResoudreSelectionAbsente(current);
            return;
        }

        ResoudreSelectionAbsenteIncrementale(action, newStartingIndex, newCount, current);
    }
    private void ResoudreValeurEnAttenteIncrementale(
        NotifyCollectionChangedAction action, int newStartingIndex, int newCount, object? current)
    {
        if (_rebalayerValeurEnAttente)
        {
            TryResolvePendingLenient();
            return;
        }
        if (action != NotifyCollectionChangedAction.Add
            && action != NotifyCollectionChangedAction.Replace)
            return; // retrait/déplacement : aucun item nouveau
        int index = IndexValeurDansTranche(newStartingIndex, newCount, _pendingItemOrValue);
        if (index < 0) return; // toujours en attente
        _pendingKind = SelectionRequestKind.None;
        object? item = _itemsCache[index];
        SyncSelection(item, current, index, GetPathValue(item, SelectedValuePath));
    }
    private int IndexValeurDansTranche(int debut, int nombre, object? valeur)
    {
        if (debut < 0 || nombre <= 0) return -1;
        int fin = (int)Math.Min((long)debut + nombre, _itemsCache.Count);
        for (int i = debut; i < fin; i++)
        {
            if (BornesExtrait.EgalSur(GetPathValue(_itemsCache[i], SelectedValuePath), valeur)) return i;
        }
        return -1;
    }
    private void ResoudreSelectionAbsenteIncrementale(
        NotifyCollectionChangedAction action, int newStartingIndex, int newCount, object? current)
    {
        bool trancheContient = (action == NotifyCollectionChangedAction.Add
                || action == NotifyCollectionChangedAction.Replace)
            && EgalDansTranche(newStartingIndex, newCount, current);
        if (!trancheContient && _selectionAbsenteSansEgal)
        {
            SyncSelection(current, current, -1, GetPathValue(current, SelectedValuePath));
            _selectionAbsenteSansEgal = true;
            return;
        }
        ResoudreSelectionAbsente(current);
    }
    private void ResoudreSelectionAbsente(object? current)
    {
        int index = IndexOccurrence(current, null);
        // Instance fraîche quand l'occurrence est trouvée
        // (voir RevalidateCurrentSelection).
        object? itemFrais = index >= 0 ? _itemsCache[index] : current;
        SyncSelection(itemFrais, current, index, GetPathValue(itemFrais, SelectedValuePath),
            comparerIndex: _dernierIndexSynchronise < 0);
        if (index < 0) _selectionAbsenteSansEgal = true;
    }
    private bool EgalDansTranche(int debut, int nombre, object? item)
    {
        if (debut < 0 || nombre <= 0) return false;
        int fin = (int)Math.Min((long)debut + nombre, _itemsCache.Count);
        for (int i = debut; i < fin; i++)
        {
            if (BornesExtrait.EgalSur(_itemsCache[i], item)) return true;
        }
        return false;
    }
    private static bool ContientEgal(System.Collections.IList? items, object? item)
    {
        if (items == null) return false;
        try
        {
            foreach (object? candidat in items)
            {
                if (BornesExtrait.EgalSur(candidat, item)) return true;
            }
        }
        catch { return false; }
        return false;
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
            int indexCroissance = IndexOccurrence(item, null);
            SyncSelection(item, oldItem, indexCroissance, GetPathValue(item, SelectedValuePath),
                comparerIndex: _dernierIndexSynchronise < 0);
            if (indexCroissance < 0) _selectionAbsenteSansEgal = true;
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
            // Balayage complet : la preuve « aucune
            // correspondance » est rafraîchie au chemin actuel
            // (re-vérification INCC faible).
            _rebalayerValeurEnAttente = false;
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
            // Instance fraîche du cache (re-vérification
            // 2026-12-06) : après retrait/remplacement de
            // l'occurrence choisie parmi des doublons égaux,
            // « current » pointait l'instance retirée
            // (SelectedItem hors source, texte affiché de
            // l'ancienne instance).
            SyncSelection(_itemsCache[index], current, index, GetPathValue(_itemsCache[index], SelectedValuePath),
                comparerIndex: _dernierIndexSynchronise < 0);
        }
        else if (ContainsItem(oldCache, current))
        {
            // Retiré de la collection : effacer.
            SyncSelection(null, current, -1, null);
        }
        else
        {
            // Absent gardé (posé directement) : toujours en
            // attente d'apparition. IndexOccurrence vient de
            // prouver l'absence d'égal (re-vérification INCC
            // faible).
            SyncSelection(current, current, -1, GetPathValue(current, SelectedValuePath));
            _selectionAbsenteSansEgal = true;
        }
    }
    public const int MaxItemsMaterialises = 100_000;
    private static List<object?> MaterializeItems(System.Collections.IEnumerable? source, out bool echouee)
    {
        List<object?> items = new();
        echouee = false;
        if (source == null) return items;
        try
        {
            // Synchronisation de collection honorée
            // (re-vérification 2026-12-06) : une source
            // enregistrée par EnableCollectionSynchronization
            // et mutée en arrière-plan sous son verrou
            // levait « collection modifiée » pendant
            // l'énumération UI sans verrou — le catch
            // marquait la source définitivement échouée.
            // AccessCollection prend le verrou enregistré
            // (no-op sans enregistrement).
            // Plafond de matérialisation (re-vérification cycle
            // de vie/hostiles 2026-12-06, miroir de
            // SuggestionFilterHelper.MaxItemsMaterialises) :
            // sans lui, une IList hostile à Count énorme (ou un
            // énumérateur infini) gelait le thread UI ou épuisait
            // la mémoire — le try/catch n'attrape ni l'un ni
            // l'autre. Au-delà du plafond, les items suivants
            // sont ignorés (sélection bornée aux 100 000
            // premiers, cohérente partout).
            if (source is System.Collections.IList list)
            {
                // Cohérence sur UNE lecture de Count (VAL-57,
                // 2026-12-06) : Count lu une fois borne
                // l'énumération. Avant, l'indexeur relisait le
                // compte implicite à chaque matérialisation —
                // un Count hostile croissant (3, 4, 5…)
                // matérialisait 5 items là où le premier Count
                // en promettait 3. L'énumération bornée rend le
                // même résultat à chaque appel. Repli indexeur
                // (même borne) seulement si l'énumérateur refuse
                // avant tout item (SEC ListeEnorme : Count
                // énorme, GetEnumerator lève, indexeur honnête) ;
                // un énumérateur qui lève après des items partiels
                // reste une source échouée (W6 : aucun partiel).
                int compte = Math.Min(list.Count, MaxItemsMaterialises);
                if (compte < 0) compte = 0;
                // Capacité posée d'avance (optimisation
                // SEC-39, 2026-12-14) : le compte borné est
                // connu, la liste ne recopiera pas son
                // tableau à chaque doublement (100 000
                // items : ~17 recopies évitées).
                if (compte > 0 && items.Capacity < compte) items.Capacity = compte;
                bool enumerationReussie = false;
                try
                {
                    foreach (object? item in list)
                    {
                        if (items.Count >= compte) break;
                        items.Add(item);
                    }
                    enumerationReussie = true;
                }
                catch
                {
                    if (items.Count > 0) throw;
                }
                if (!enumerationReussie)
                {
                    for (int i = 0; i < compte; i++) items.Add(list[i]);
                }
            }
            else
            {
                foreach (object? item in source)
                {
                    if (items.Count >= MaxItemsMaterialises) break;
                    items.Add(item);
                }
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
        // Rangs dans l'ancien cache (re-vérification INCC
        // faible) : rang d'égalité (occurrence égale choisie)
        // et rang de référence (occurrence de la même
        // référence choisie). Avec des doublons de MÊME
        // référence, le premier ReferenceEquals du nouveau
        // cache n'est pas l'occurrence choisie quand une
        // insertion la précède : le chemin incrémental vivant
        // la suit par delta d'index (parité du Selector
        // natif), le remplacement la retrouve par rang de
        // référence tant que le compte de références ne
        // diminue pas (occurrence préservée ou décalée). Si
        // le compte de références diminue (occurrence
        // retirée ou remplacée), le rang d'égalité tranche,
        // comme avant.
        // Ancre d'occurrence : SelectedItem peut être une
        // instance égale distincte posée par l'application
        // (l'occurrence choisie est celle de l'index, pas
        // de l'instance) — l'instance d'occurrence est
        // alors oldCache[actuel], et c'est elle que le
        // remplacement doit retrouver (le vivant la suit
        // par delta d'index ; sans ancre, le rang
        // d'égalité retombait sur une occurrence égale
        // insérée à sa place).
        object? ancre = item;
        if (oldCache != null && actuel >= 0 && actuel < oldCache.Count
            && BornesExtrait.EgalSur(oldCache[actuel], item))
            ancre = oldCache[actuel];
        int rang = 0;
        int rangReference = 0;
        int referencesAvant = 0;
        if (oldCache != null)
        {
            for (int i = 0; i < oldCache.Count; i++)
            {
                if (ReferenceEquals(oldCache[i], ancre))
                {
                    referencesAvant++;
                    if (actuel >= 0 && i < actuel) rangReference++;
                }
                if (actuel >= 0 && i < actuel
                    && BornesExtrait.EgalSur(oldCache[i], item)) rang++;
            }
        }
        // Raccourci position inchangée : même référence à
        // l'index synchronisé ET même rang de référence
        // qu'avant (sans la garde de rang, une référence
        // distincte égale insérée avant l'occurrence
        // choisie faisait retomber la sélection sur
        // l'occurrence précédente de même référence).
        // Sans ancien cache (pose explicite), la référence
        // à l'index actuel est l'occurrence posée.
        if (actuel >= 0 && actuel < _itemsCache.Count
            && ReferenceEquals(_itemsCache[actuel], ancre))
        {
            if (oldCache == null) return actuel;
            int rangReferenceActuel = 0;
            for (int i = 0; i < actuel; i++)
                if (ReferenceEquals(_itemsCache[i], ancre)) rangReferenceActuel++;
            if (rangReferenceActuel == rangReference) return actuel;
        }
        int premierReference = -1;
        int compteReferences = 0;
        int indexRangReference = -1;
        int premier = -1;
        int indexRang = -1;
        int vu = 0;
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (ReferenceEquals(_itemsCache[i], ancre))
            {
                if (premierReference < 0) premierReference = i;
                if (compteReferences == rangReference) indexRangReference = i;
                compteReferences++;
            }
            if (!BornesExtrait.EgalSur(_itemsCache[i], item)) continue;
            if (premier < 0) premier = i;
            if (vu == rang) indexRang = i;
            vu++;
        }
        if (compteReferences == 1) return premierReference;
        if (compteReferences > 1 && compteReferences >= referencesAvant)
            return indexRangReference >= 0 ? indexRangReference : premierReference;
        return indexRang >= 0 ? indexRang : premier;
    }
    public int IndexOfValue(object? value)
    {
        for (int i = 0; i < _itemsCache.Count; i++)
        {
            if (BornesExtrait.EgalSur(GetPathValue(_itemsCache[i], SelectedValuePath), value)) return i;
        }
        return -1;
    }
    private static bool ContainsItem(System.Collections.IList cache, object? item)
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
        if (open >= 0 && segment.EndsWith("]", StringComparison.Ordinal))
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
