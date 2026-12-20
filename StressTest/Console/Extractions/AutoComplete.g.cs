// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de AutoCompleteBoxCustom.cs:29 le 2026-12-20 — adaptations : verbatim (énumération du mode de filtrage).
// Extrait de AutoCompleteBoxCustom.cs:1840 le 2026-12-20 — adaptations : verbatim sauf visibilité (même résolution que ComboBoxCustom).
// Extrait de AutoCompleteBoxCustom.cs:1860 le 2026-12-20 — adaptations : verbatim.
// Extrait de AutoCompleteBoxCustom.cs:1877 le 2026-12-20 — adaptations : verbatim (getter gardé par try/catch dans l'original ; recherche PropertyInfo cachée par (type, nom), v58 W7).
// Extrait de AutoCompleteBoxCustom.cs:1939 le 2026-12-20 — adaptations : verbatim (indexeurs cachés par type, v58 W7).
// Extrait de HelpersInternes.cs:89 le 2026-12-20 — adaptations : SuggestionFilterHelper (v59, Lot 4C) verbatim sauf visibilité (internal -> public) ; caches de matérialisation/textes, filtrage incrémental, plafond effectif 1000. Remplace les anciennes extractions MatchesFilter/Filtrer/MaterialiserSourceSure d'AutoCompleteBoxCustom.cs (déplacées dans le helper partagé).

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
    public static int NombreEntreesCacheProprietes => ComboSyncSim.NombreEntreesCacheProprietes;
    public static int NombreEntreesCacheIndexeurs => ComboSyncSim.NombreEntreesCacheIndexeurs;
    public static int NombreEntreesCacheSegments => ComboSyncSim.NombreEntreesCacheSegments;
    // GetDisplayText délègue à ComboBoxCustom.ResoudreTexteAffiche (round 2, L2A-02) : wrapper vers l'extrait ComboBox, même résolution gardée.
    public static string GetDisplayText(object? item, string? displayMemberPath) =>
        ComboSyncSim.ResoudreTexteAffiche(item, displayMemberPath);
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

    /// <summary>
    /// Plafond de matérialisation de la source (audit v59,
    /// équipe A) : au-delà, les éléments supplémentaires sont
    /// ignorés. Sans plafond, un énumérateur infini (ou une
    /// source de dizaines de millions d'éléments venue de
    /// données) gelait le thread UI pour toujours dans
    /// MaterialiserSourceSure, et le premier filtrage
    /// calculait le texte de chaque élément. 100 000 est très
    /// au-dessus de toute liste de suggestions réelle ; le
    /// plafond ne mord que sur des sources hostiles ou
    /// absurdes, dont les éléments au-delà ne sont simplement
    /// jamais proposés.
    /// </summary>
    internal const int MaxItemsMaterialises = 100_000;

    private System.Collections.IEnumerable? _source;
    private System.Collections.Specialized.INotifyCollectionChanged? _observable;
    // Abonnement INCC lié à l'arbre (2026-12-05, fuite
    // prouvée) : l'abonnement direct à la collection
    // consommateur n'existe que pendant que le contrôle hôte
    // est chargé (Activer/Desactiver, branchés sur
    // Loaded/Unloaded par SearchBox/AutoCompleteBox). Hors
    // arbre, aucun délégué fort collection → helper →
    // contrôle ne retient le contrôle retiré ; les caches
    // sont invalidés à la réactivation (la source a pu
    // changer hors arbre, re-matérialisation paresseuse).
    private bool _actif;
    private bool _abonne;
    // Dispatcher du contrôle hôte (re-vérification INCC faible) :
    // capturé à l'activation (Loaded, thread d'interface) pour
    // renvoyer les livraisons du manager faible reçues hors
    // thread — les caches ci-dessous sont des champs simples
    // lus par Filtrer sur le thread d'interface, une
    // invalidation d'arrière-plan les corrompait en course.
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
        // Gardes INotifyCollectionChanged (audit v59, équipe
        // A) : les accesseurs add/remove d'un événement
        // CollectionChanged consommateur peuvent lever (type
        // hostile venu de données). Sans garde, l'exception
        // traversait le callback d'ItemsSource et plantait la
        // pose de la propriété. Un désabonnement qui lève est
        // ignoré (l'ancienne source peut garder notre handler :
        // Source_CollectionChanged invalide des caches déjà
        // remplacés, sans effet visible) ; un abonnement qui
        // lève retombe sur une source non observable
        // (matérialisée une fois par pose, comme les sources
        // non observables).
        // Même source reposée (re-vérification INCC faible) :
        // garder l'abonnement tel quel au lieu du cycle
        // désabonner/réabonner (double livraison du manager si
        // un accesseur remove hostile lève). L'invalidation
        // ci-dessous garde la sémantique de reposée.
        bool memeSource = ReferenceEquals(source, _source);
        if (!memeSource)
        {
            Desabonner();
            // R-12 : _abonne encore vrai après Desabonner =
            // remove hostile sur l'ancienne source (le
            // délégué coincé y est ignoré par la garde
            // d'émetteur) — repartir à faux, sinon la
            // nouvelle source n'est jamais abonnée.
            if (_abonne) _abonne = false;
            _observable = source as System.Collections.Specialized.INotifyCollectionChanged;
        }
        _source = source;
        // Abonnement dès la pose (famille TPL-10, 2026-12-06) :
        // un SearchBox/AutoComplete jamais chargé gardait des
        // caches périmés après mutation détachée (le handler
        // invalide déjà hors arbre, le refiltrage visible
        // attend le Loaded). Desactiver désabonne toujours à
        // l'Unloaded : VIE-16 inchangé.
        Abonner();
        InvaliderTout();
    }

    /// <summary>
    /// Le contrôle hôte entre dans l'arbre (Loaded) : abonne
    /// la source observable et invalide les caches (la source
    /// a pu changer hors arbre ; re-matérialisation
    /// paresseuse au prochain filtrage).
    /// </summary>
    internal void Activer()
    {
        _actif = true;
        Abonner();
        InvaliderTout();
        // Resynchronisation visible (re-vérification INCC
        // faible) : invalider les caches ne suffit pas — la
        // liste de suggestions affichée gardait le contenu
        // d'avant le détachement jusqu'au prochain filtrage
        // (frappe, focus), et une ouverture programmatique
        // (IsDropDownOpen, Expand UIA) montrait les suggestions
        // périmées. SourceChangee refiltre tout de suite
        // (surbrillance préservée côté contrôle, aucune
        // ouverture forcée sans focus).
        SourceChangee?.Invoke();
    }

    /// <summary>
    /// Le contrôle hôte sort de l'arbre (Unloaded) :
    /// désabonne la source observable — aucun délégué fort
    /// ne retient le contrôle retiré depuis une collection
    /// partagée/longue-vie.
    /// </summary>
    internal void Desactiver()
    {
        _actif = false;
        Desabonner();
    }

    // Abonnement FAIBLE (triage run 0f2d321, VIE-16,
    // harmonisation RA5.8) : CollectionChangedEventManager
    // tient l'écouteur en référence faible — la collection
    // partagée ne retient plus le helper (donc le contrôle
    // hôte) même si un Unloaded est manqué. Activer/
    // Desactiver (Loaded/Unloaded) conservés : caches
    // invalidés à la réactivation, comportement inchangé.
    private void Abonner()
    {
        // Re-dérivation (re-vérification 2026-12-06) : un
        // abonnement hostile « une fois » mettait _observable
        // à null et n'était jamais réessayé — la source
        // restait muette en direct pour SearchBox/
        // AutoCompleteBox après le retour dans l'arbre,
        // alors que ComboBox re-dérive au Loaded. Réessayer
        // à chaque activation (un add qui lève toujours
        // retombe dans le catch, borné aux cycles Loaded).
        _observable ??= _source as System.Collections.Specialized.INotifyCollectionChanged;
        if (_observable == null || _abonne) return;
        try
        {
            _observable.CollectionChanged += Source_CollectionChanged;
            _abonne = true;
        }
        catch
        {
            // Nettoyage de l'entrée du manager (re-vérification
            // INCC faible, harmonisation RA5.8) : une entrée
            // vide empoisonnée rendrait la source muette pour
            // tout abonné ultérieur (voir ComboBoxCustom).
            try
            {
                _observable.CollectionChanged -= Source_CollectionChanged;
            }
            catch { /* nettoyage hostile ignoré */ }
            _observable = null;
        }
    }

    private void Desabonner()
    {
        if (_observable == null || !_abonne) return;
        try
        {
            _observable.CollectionChanged -= Source_CollectionChanged;
            _abonne = false;
        }
        catch
        {
            // Remove hostile (re-vérification 2026-12-06) :
            // le délégué du manager reste sur la source —
            // marquer désabonné ferait ajouter un second
            // délégué au prochain Abonner (N livraisons par
            // mutation après N cycles). Garder _abonne vrai :
            // l'abonnement faible persiste, les livraisons
            // hors arbre sont absorbées par la garde _actif
            // du handler, et la resync Loaded couvre le
            // contenu.
        }
    }

    private void Source_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        // Renvoi sur le thread d'interface (re-vérification INCC
        // faible) : le manager faible livre sur le thread
        // émetteur ; une collection synchronisée mutée en
        // arrière-plan invalidait les caches en course avec
        // Filtrer et levait SourceChangee hors thread (le
        // refiltrage touche l'interface).
        // Garde d'émetteur : un événement d'une ancienne source
        // (livraison fantôme du manager) ne refiltre pas sur la
        // source actuelle. Émetteur null toléré. La double
        // livraison éventuelle est sans effet : invalider et
        // refiltrer sont idempotents.
        if (sender != null && !ReferenceEquals(sender, _source)) return;
        InvaliderTout();
        // Hors arbre (abonnement faible persistant après un
        // Remove hostile) : invalider suffit, le refiltrage
        // visible attend le Loaded (Activer invoque
        // SourceChangee).
        if (!_actif) return;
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

    /// <summary>
    /// Limite affichée effective : MaxSuggestions si positif,
    /// sinon PlafondDefaut, jamais au-delà de
    /// MaxItemsMaterialises (audit v59, équipe A : un
    /// MaxSuggestions géant venu d'un binding ne peut pas
    /// afficher plus d'éléments qu'il n'en existe dans la
    /// matérialisation bornée).
    /// </summary>
    public static int LimiteEffective(int maxSuggestions)
        => maxSuggestions > 0 ? Math.Min(maxSuggestions, MaxItemsMaterialises) : PlafondDefaut;

    /// <summary>
    /// Le texte correspond-il au filtre ? (Contains/StartsWith,
    /// insensible à la casse selon la culture ; filtre vide =
    /// tout passe.) Parité TextSearch de WPF (CompareInfo de
    /// CurrentCulture, sources WPF TextSearch.cs:311) depuis
    /// l'équipe 3 (2026-12-06) : OrdinalIgnoreCase refusait
    /// « I » pour « ıspanak » en tr-TR. Repli ordinal d'abord
    /// (rapide), comparaison culture ensuite
    /// (BornesExtrait.ContientCulture / CommenceParCulture).
    /// Même comparaison que les anciens MatchesFilter /
    /// MatchesSuggestionFilter des deux contrôles, factorisée ici.
    /// </summary>
    public static bool Correspond(string texte, string filtre, AutoCompleteFilterMode mode)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        return mode == AutoCompleteFilterMode.StartsWith
            ? BornesExtrait.CommenceParCulture(texte, filtre, System.Globalization.CultureInfo.CurrentCulture)
            : BornesExtrait.ContientCulture(texte, filtre, System.Globalization.CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Le nouveau filtre prolonge-t-il l'ancien ? (Préfixe
    /// insensible à la casse : « po » prolonge « P » — les
    /// correspondances restent un sous-ensemble, la comparaison
    /// des textes étant elle aussi insensible à la casse.)
    /// Garde équipe 3 (2026-12-06) : un filtre contenant une
    /// marque combinante (ex. « e » + U+0301) n'est jamais un
    /// prolongement — la comparaison culture reconnaît
    /// l'équivalence canonique (« é » précomposé correspond à
    /// « e » + marque) alors que le filtre précédent « e » ne
    /// la reconnaissait pas : réutiliser le sous-ensemble
    /// précédent perdrait ces correspondances. Repli : filtrage
    /// complet, toujours correct.
    /// </summary>
    public static bool EstProlongement(string nouveau, string? ancien)
        => ancien != null
            && nouveau.StartsWith(ancien, StringComparison.OrdinalIgnoreCase)
            && !ContientMarqueCombinante(nouveau)
            && !ContientMarqueCombinante(ancien);

    private static bool ContientMarqueCombinante(string texte)
    {
        foreach (char c in texte)
        {
            System.Globalization.UnicodeCategory categorie =
                System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
            if (categorie == System.Globalization.UnicodeCategory.NonSpacingMark
                || categorie == System.Globalization.UnicodeCategory.SpacingCombiningMark
                || categorie == System.Globalization.UnicodeCategory.EnclosingMark)
                return true;
        }
        return false;
    }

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
            // Verrou de synchronisation honoré (voir
            // ComboBoxCustom.MaterializeItems).
                if (source is System.Collections.IList liste)
                {
                    // Cohérence sur UNE lecture de Count (VAL-57,
                    // famille SearchBox/AutoComplete) : le premier
                    // Count borne l'énumération — un Count hostile
                    // croissant (3, 4, 5…) ne matérialise plus un
                    // nombre différent à chaque filtrage. Repli
                    // indexeur (même borne) seulement si
                    // l'énumérateur refuse avant tout item ; un
                    // énumérateur qui lève après des items partiels
                    // reste une source échouée (W6 : aucun partiel).
                    int compte = liste.Count;
                    if (compte < 0) compte = 0;
                    int borne = Math.Min(compte, MaxItemsMaterialises);
                    bool enumerationReussie = false;
                    try
                    {
                        foreach (object? item in liste)
                        {
                            if (items.Count >= borne) break;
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
                        for (int i = 0; i < borne; i++) items.Add(liste[i]);
                    }
                }
                else
                {
                    foreach (object? item in source)
                    {
                        // Plafond de matérialisation (audit v59, équipe
                        // A) : un énumérateur infini termine ici au lieu
                        // de geler le thread UI pour toujours.
                        if (items.Count >= MaxItemsMaterialises) break;
                        items.Add(item);
                    }
                }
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
        _textes ??= new Dictionary<object, string>(Compat.ComparateurReference);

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
