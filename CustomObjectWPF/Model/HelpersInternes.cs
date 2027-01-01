// CustomObjectWPF — HelpersInternes — helpers internes partagés

using Microsoft.Win32;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Filtrage des suggestions partagé : le
/// mécanisme commun d'AutoCompleteBoxCustom et de SearchBoxCustom
/// (RA5.8 : un seul mécanisme, pas deux copies). Avant, chaque
/// frappe re-matérialisait toute la source et recalculait le texte
/// affiché de chaque élément (réflexion + ToString) : une source
/// de 100 000 éléments gelait l'interface à chaque touche
/// . Maintenant :
/// - la source est matérialisée UNE fois, puis cachée ; le cache
///   est invalidé quand la source change (DefinirSource, appelé
///   par le callback d'ItemsSource) et à chaque CollectionChanged
///   si la source est observable (INotifyCollectionChanged) —
///   une source non observable est donc matérialisée une fois
///   par pose, comme avant pour elle. Un énumérateur qui lève
///   donne une source vide (comportement établi, W6) ;
/// - le texte affiché de chaque élément est calculé une fois
///   (par le GetDisplayText/GetSuggestionText du contrôle, passé
///   en délégué) et caché par référence d'élément ; le cache est
///   invalidé avec la matérialisation et sur changement de
///   DisplayMemberPath (InvaliderTextes). Conséquence assumée et
/// signalée : le texte d'un élément muté sans changement
///   de collection n'est reflété qu'à la prochaine invalidation,
///   pas à la frappe suivante ;
/// - le filtrage est incrémental : si le nouveau filtre prolonge
///   l'ancien (StartsWith, insensible à la casse), les
///   correspondances du nouveau sont un sous-ensemble de celles
///   de l'ancien (vrai pour Contains comme pour StartsWith : un
///   texte qui contient/commence par le nouveau filtre
///   contient/commence par son préfixe), donc on refiltre la
///   liste des candidats précédents — TOUTES les correspondances
///   avant plafond, pas la liste affichée tronquée, sinon un
///   élément au-delà du plafond qui deviendrait le seul match
///   serait perdu. Sinon (retour arrière, mode changé, cache
///   invalidé) : balayage complet du cache. L'équivalence
///   incrémental == balayage complet est prouvée par fuzz en
///   console (TestsAutoComplete) ;
/// - plafond effectif : MaxSuggestions > 0 est respecté tel
///   quel ; MaxSuggestions &lt;= 0 (0 = « pas de limite » avant)
///   donne PlafondDefaut (1000) au lieu d'illimité — changement
/// de comportement signalé : au-delà de 1000 suggestions
///   affichées, la liste ne montrait de toute façon que les
///   premières lignes défilantes, mais elle payait la
///   construction de toutes les lignes. Le balayage des
///   candidats reste complet (il le faut pour l'incrémental) ;
///   c'est la liste AFFICHÉE qui s'arrête au plafond, et le
///   balayage ne coûte plus que des comparaisons de chaînes
///   cachées, sans réflexion ni énumération de la source.
/// Le helper lui-même reste synchrone : les caches +
/// l'incrémental suppriment le gel sans changer le timing
/// visible des suggestions. Le report temporel optionnel
/// (SearchDelay, v61, défaut 0 = synchrone comme avant)
/// vit dans les contrôles, via RefiltrageDiffere
/// ci-dessous — il retarde l'appel à Filtrer, jamais le
/// mécanisme de filtrage.
/// </summary>
internal sealed class SuggestionFilterHelper
{
    /// <summary>
    /// Plafond effectif de suggestions affichées quand
    /// MaxSuggestions vaut 0 ou moins (avant : illimité).
    /// Cohérent avec les plafonds du Lot 2 (propriété intacte,
    /// borne effective).
    /// </summary>
    internal const int PlafondDefaut = 1000;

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
    private Dispatcher? _dispatcher;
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
    internal event Action? SourceChangee;

    /// <summary>
    /// Pose la source (callback d'ItemsSource) : désabonne
    /// l'ancienne collection observable, abonne la nouvelle,
    /// invalide les caches.
    /// </summary>
    internal void DefinirSource(System.Collections.IEnumerable? source)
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
        _dispatcher ??= Dispatcher.CurrentDispatcher;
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
            System.Collections.Specialized.CollectionChangedEventManager.AddHandler(
                _observable, Source_CollectionChanged);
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
                System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(
                    _observable, Source_CollectionChanged);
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
            System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(
                _observable, Source_CollectionChanged);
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
        if (_dispatcher != null && !_dispatcher.CheckAccess())
        {
            try { _dispatcher.BeginInvoke(new Action(() => Source_CollectionChanged(sender, e))); }
            catch (Exception) { /* Dispatcher en arrêt : rien à synchroniser */ }
            return;
        }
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
    internal void InvaliderTextes()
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
    internal static int LimiteEffective(int maxSuggestions)
        => maxSuggestions > 0 ? Math.Min(maxSuggestions, MaxItemsMaterialises) : PlafondDefaut;

    /// <summary>
    /// Le texte correspond-il au filtre ? (Contains/StartsWith,
    /// insensible à la casse selon la culture ; filtre vide =
    /// tout passe.) Parité TextSearch de WPF (CompareInfo de
    /// CurrentCulture, sources WPF TextSearch.cs:311) depuis
    /// l'équipe 3 (2026-12-06) : OrdinalIgnoreCase refusait
    /// « I » pour « ıspanak » en tr-TR. Repli ordinal d'abord
    /// (rapide), comparaison culture ensuite
    /// (BornesSecurite.ContientCulture / CommenceParCulture).
    /// Même comparaison que les anciens MatchesFilter /
    /// MatchesSuggestionFilter des deux contrôles, factorisée ici.
    /// </summary>
    internal static bool Correspond(string texte, string filtre, AutoCompleteFilterMode mode)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        return mode == AutoCompleteFilterMode.StartsWith
            ? BornesSecurite.CommenceParCulture(texte, filtre, System.Globalization.CultureInfo.CurrentCulture)
            : BornesSecurite.ContientCulture(texte, filtre, System.Globalization.CultureInfo.CurrentCulture);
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
    internal static bool EstProlongement(string nouveau, string? ancien)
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
    internal static List<object?> MaterialiserSourceSure(System.Collections.IEnumerable? source)
    {
        List<object?> items = new();
        if (source == null) return items;
        try
        {
            // Verrou de synchronisation honoré (voir
            // ComboBoxCustom.MaterializeItems).
            System.Windows.Data.BindingOperations.AccessCollection(source, () =>
            {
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
            }, writeAccess: false);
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
    internal List<object> Filtrer(string? filtre, AutoCompleteFilterMode mode, int maxSuggestions, Func<object?, string> texteDe)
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

/// <summary>
/// Refiltre différé partagé (SearchDelay, v61) : le
/// mécanisme commun d'AutoCompleteBoxCustom et de
/// SearchBoxCustom (RA5.8 : un seul mécanisme, pas deux
/// copies). Chaque frappe (re)arme un DispatcherTimer
/// paresseux en priorité Background ; seul le texte final
/// est refiltré, une fois, après le délai. Le minuteur
/// n'existe pas tant qu'aucun report n'est demandé
/// (SearchDelay = 0, le défaut, ne crée rien et le
/// refiltrage reste synchrone comme avant). Un minuteur
/// actif retient son contrôle par la file du Dispatcher
/// (précédent ColorPicker) : Arreter est appelé au
/// Unloaded du contrôle hôte, et le tick s'arrête avant
/// de refiltrer. Le refiltrage lui-même reste celui du
/// contrôle (garde de réentrance inclus) : ce helper ne
/// fait que décider QUAND il part.
/// </summary>
internal sealed class RefiltrageDiffere
{
    private readonly Action _refiltrer;
    private DispatcherTimer? _minuteur;

    internal RefiltrageDiffere(Action refiltrer) => _refiltrer = refiltrer;

    /// <summary>Vrai tant qu'un refiltrage différé est en attente.</summary>
    internal bool EnAttente => _minuteur?.IsEnabled == true;

    /// <summary>
    /// (Re)arme le compte à rebours : chaque frappe le
    /// redémarre, seul le texte final est refiltré.
    /// L'intervalle est relu à chaque armement (un
    /// changement de SearchDelay pendant l'attente repart
    /// avec le nouveau délai). delaiMs est déjà coercé
    /// [1, 10 000] par le contrôle appelant.
    /// </summary>
    internal void Armer(int delaiMs)
    {
        if (_minuteur == null)
        {
            _minuteur = new DispatcherTimer(DispatcherPriority.Background);
            _minuteur.Tick += SurTick;
        }
        _minuteur.Stop();
        _minuteur.Interval = TimeSpan.FromMilliseconds(delaiMs);
        _minuteur.Start();
    }

    /// <summary>
    /// Annule le refiltrage en attente sans refiltrer
    /// (choix d'une suggestion, refiltrage immédiat par
    /// un autre chemin : le minuteur ne doit pas refiltrer
    /// une seconde fois derrière).
    /// </summary>
    internal void Annuler() => _minuteur?.Stop();

    /// <summary>
    /// Arrête le minuteur (Unloaded du contrôle hôte) :
    /// aucun refiltrage sur un contrôle détaché, et la
    /// file du Dispatcher ne retient plus le contrôle
    /// retiré. Le minuteur reste réutilisable au retour
    /// dans l'arbre.
    /// </summary>
    internal void Arreter() => _minuteur?.Stop();

    private void SurTick(object? sender, EventArgs e)
    {
        _minuteur?.Stop();
        _refiltrer();
    }
}

/// <summary>
/// Teinte d'icônes partagée : recolore les
/// pixels opaques d'un bitmap avec une couleur unie, alpha conservé.
/// Remplace les copies identiques qui vivaient dans ButtonCustom,
/// TextBoxCustom, PasswordRevealCustom et SearchBoxCustom (les
/// quatre sites délèguent ici ; helper créé au lot 2C puis replié
/// dans Common.cs à l'intégration du lot 2).
///
/// Durcissement (rapport sécurité lot 1, §2.8) : l'ancien code
/// calculait « int stride = width * 4; new byte[height * stride] »
/// sans garde — un bitmap géant (bombe de décompression : un PNG de
/// quelques Ko peut annoncer 50 000 × 50 000) débordait
/// l'arithmétique int ou allouait des gigaoctets dans un simple
/// rafraîchissement d'icône (changement de propriété, survol). Ici :
/// garde de dimensions avant toute allocation (au-delà de
/// PixelsMax, la source est retournée non teintée), arithmétique
/// long/checked, échec quelconque = source non teintée (un
/// rafraîchissement visuel ne doit jamais planter), et cache borné
/// des teintes déjà calculées (survols et bascules d'état ne
/// re-teintent plus). Pour les images normales, les pixels produits
/// sont identiques à l'ancien code (même conversion Bgra32, même
/// boucle, mêmes DPI).
///
/// Une passe : la teinte s'écrit
/// directement dans le backbuffer du WriteableBitmap résultat
/// (CopyPixels vers le backbuffer, teinte en place ligne par
/// ligne, AddDirtyRect, Unlock, Freeze) au lieu de l'ancien
/// enchaînement conversion -> byte[] intermédiaire -> teinte ->
/// BitmapSource.Create (qui recopiait le tableau) : un seul
/// tampon, celui du bitmap final. Une source déjà Bgra32 saute
/// le FormatConvertedBitmap (conversion identité). Le scan
/// monochrome, lui, lit dans un tampon loué (ArrayPool) rendu
/// aussitôt : aucune allocation par appel pour les icônes
/// réelles une fois le pool chaud, et même saut de conversion
/// si la source est Bgra32.
/// Les boucles pures vivent dans TeinterLignes /
/// EstMonochromeLignes (stride explicite : le backbuffer peut
/// porter du remplissage de fin de ligne) ; les formes byte[]
/// historiques restent comme enveloppes serrées.
/// </summary>
internal static class IconTintHelper
{
    /// <summary>
    /// Plafond de pixels teintés : 4 000 000 de
    /// pixels (environ 4 Mpx, 16 Mio en Bgra32). Très au-dessus de
    /// toute icône réelle (les icônes intégrées font quelques
    /// dizaines de pixels, une icône haute résolution reste sous
    /// 1 Mpx) ; au-delà, l'image est affichée non teintée plutôt
    /// que d'allouer un tampon géant. Changement de comportement
    /// documenté : une image de plus de 4 Mpx n'est plus teintée.
    /// </summary>
    internal const long PixelsMax = 4_000_000;

    // Nombre de couleurs gardées par source dans le cache : un
    // survol alterne 2 couleurs, une sélection 2 ou 3 ; 8 couvre
    // les usages réels. Au-delà, le cache de la source est purgé
    // (repart à zéro) plutôt que de grandir sans borne si une app
    // cycle les couleurs sur la même icône.
    private const int CouleursMaxParSource = 8;

    private sealed class EntreeCache
    {
        public readonly Dictionary<Color, Media.Imaging.BitmapSource> Teintes = new();
        public bool? Monochrome;
    }

    // Cache (source -> teintes par couleur + verdict monochrome).
    // ConditionalWeakTable : l'entrée meurt avec la source, donc
    // aucune fuite même si l'app crée des icônes en boucle. Seules
    // les sources gelées sont cachées : une source mutable
    // (WriteableBitmap) peut changer de pixels entre deux appels et
    // la teinte cachée serait périmée — elle est re-teintée à
    // chaque appel (gardes quand même appliquées). Le verrou ne
    // protège que le dictionnaire (les appels viennent du thread
    // UI en pratique, le cache reste correct hors UI).
    private static readonly ConditionalWeakTable<Media.Imaging.BitmapSource, EntreeCache> Cache = new();
    private static readonly object VerrouCache = new();

    /// <summary>
    /// Garde de dimensions (fonction pure, testée en console) :
    /// vrai si un bitmap de ces dimensions peut être teinté sans
    /// risque — dimensions strictement positives et produit sous
    /// PixelsMax. Le produit est calculé en long : 50 000 × 50 000
    /// ne déborde pas (en int, il déborderait).
    /// </summary>
    internal static bool DimensionsAcceptables(int largeur, int hauteur)
    {
        if (largeur <= 0 || hauteur <= 0) return false;
        return (long)largeur * hauteur <= PixelsMax;
    }

    /// <summary>
    /// Teinte les pixels Bgra32 en place, ligne par ligne
    /// (fonction pure, testée en console) : chaque pixel dont
    /// l'alpha est supérieur à 0 prend la couleur (B, G, R),
    /// l'alpha est conservé ; les pixels transparents et le
    /// remplissage de fin de ligne (stride au-delà de
    /// largeur * 4, cas du backbuffer) sont inchangés. Bornes
    /// incohérentes (stride trop court, tampon trop petit) :
    /// rien n'est touché plutôt que de lever — l'appelant réel
    /// vérifie ses bornes avant et retombe sur la source.
    /// </summary>
    internal static void TeinterLignes(Span<byte> tampon, int stride, int largeur, int hauteur, byte bleu, byte vert, byte rouge)
    {
        if (largeur <= 0 || hauteur <= 0 || stride < largeur * 4) return;
        long requis = (long)(hauteur - 1) * stride + (long)largeur * 4;
        if (requis > tampon.Length) return;
        for (int y = 0; y < hauteur; y++)
        {
            Span<byte> ligne = tampon.Slice((int)((long)y * stride), largeur * 4);
            for (int n = 0; n < ligne.Length; n += 4)
            {
                if (ligne[n + 3] > 0)
                {
                    ligne[n] = bleu;
                    ligne[n + 1] = vert;
                    ligne[n + 2] = rouge;
                }
            }
        }
    }

    /// <summary>
    /// Teinte un tampon Bgra32 serré (fonction pure, testée en
    /// console) : enveloppe de TeinterLignes pour les tampons
    /// sans remplissage — exactement la boucle des anciens
    /// sites de teinte (un pixel partiel en fin de tampon est
    /// ignoré, comme la garde n + 3 historique).
    /// </summary>
    internal static void TeinterPixels(byte[] pixels, byte bleu, byte vert, byte rouge)
        => TeinterLignes(pixels, pixels.Length, pixels.Length / 4, 1, bleu, vert, rouge);

    /// <summary>
    /// Vrai si tous les pixels opaques du tampon Bgra32 ont la
    /// même couleur RVB, ligne par ligne (fonction pure, testée
    /// en console). Les pixels transparents et le remplissage
    /// de fin de ligne sont ignorés ; un tampon sans pixel
    /// opaque est « monochrome » (le teinter ne change rien de
    /// visible) — même verdict que l'ancien scan de
    /// ButtonCustom. Bornes incohérentes : faux, le côté sûr
    /// (l'image s'affiche telle quelle, jamais teintée à tort).
    /// </summary>
    internal static bool EstMonochromeLignes(ReadOnlySpan<byte> tampon, int stride, int largeur, int hauteur)
    {
        if (largeur <= 0 || hauteur <= 0) return true;
        if (stride < largeur * 4) return false;
        long requis = (long)(hauteur - 1) * stride + (long)largeur * 4;
        if (requis > tampon.Length) return false;
        byte? r0 = null, g0 = null, b0 = null;
        for (int y = 0; y < hauteur; y++)
        {
            ReadOnlySpan<byte> ligne = tampon.Slice((int)((long)y * stride), largeur * 4);
            for (int n = 0; n < ligne.Length; n += 4)
            {
                if (ligne[n + 3] == 0) continue;
                if (r0 == null)
                {
                    b0 = ligne[n]; g0 = ligne[n + 1]; r0 = ligne[n + 2];
                }
                else if (ligne[n] != b0 || ligne[n + 1] != g0 || ligne[n + 2] != r0)
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Vrai si tous les pixels opaques du tampon Bgra32 serré
    /// ont la même couleur RVB (fonction pure, testée en
    /// console) : enveloppe de EstMonochromeLignes, même
    /// verdict que l'ancien scan de ButtonCustom.
    /// </summary>
    internal static bool EstMonochromePixels(byte[] pixels)
        => EstMonochromeLignes(pixels, pixels.Length, pixels.Length / 4, 1);

    // Prépare la lecture Bgra32 d'un bitmap, gardes appliquées :
    // faux si les dimensions dépassent le plafond (vérifiées sur
    // la source avant la conversion, puis sur le converti par
    // prudence). Une source déjà Bgra32 est lue directement (la
    // conversion Bgra32 -> Bgra32 est l'identité) ; sinon
    // FormatConvertedBitmap convertit pendant CopyPixels, comme
    // avant. Stride serré et taille en checked : aucun
    // débordement possible, plafond vérifié en long avant.
    private static bool PreparerLectureBgra32(
        Media.Imaging.BitmapSource bitmap,
        out Media.Imaging.BitmapSource sourceBgra,
        out int largeur, out int hauteur, out int stride, out int octets,
        out double dpiX, out double dpiY)
    {
        sourceBgra = bitmap;
        largeur = 0; hauteur = 0; stride = 0; octets = 0; dpiX = 96; dpiY = 96;
        if (!DimensionsAcceptables(bitmap.PixelWidth, bitmap.PixelHeight)) return false;
        if (bitmap.Format != Media.PixelFormats.Bgra32)
        {
            sourceBgra = new Media.Imaging.FormatConvertedBitmap(
                bitmap, Media.PixelFormats.Bgra32, null, 0);
        }
        largeur = sourceBgra.PixelWidth;
        hauteur = sourceBgra.PixelHeight;
        if (!DimensionsAcceptables(largeur, hauteur)) return false;
        stride = checked(largeur * 4);
        octets = checked(hauteur * stride);
        dpiX = sourceBgra.DpiX;
        dpiY = sourceBgra.DpiY;
        return true;
    }

    // Teinte en une passe : les pixels convertis sont copiés
    // directement dans le backbuffer du WriteableBitmap
    // résultat, teintés en place, puis le bitmap est gelé —
    // aucun byte[] intermédiaire, aucune recopie par
    // BitmapSource.Create. Le seul tampon est celui du bitmap
    // final (borné par PixelsMax, vérifié avant sa création).
    // Null si les dimensions dépassent le plafond ou si le
    // stride du backbuffer est incohérent (l'appelant retombe
    // sur la source non teintée) ; toute autre erreur lève vers
    // le catch de Teinter, même repli. Les pixels produits sont
    // ceux de l'ancien enchaînement : même conversion Bgra32,
    // même boucle, mêmes DPI, alpha conservé, transparents
    // inchangés.
    private static Media.Imaging.BitmapSource? TeinterUnePasse(
        Media.Imaging.BitmapSource bitmap, Color couleur)
    {
        if (!PreparerLectureBgra32(bitmap,
                out Media.Imaging.BitmapSource sourceBgra,
                out int largeur, out int hauteur, out _, out _,
                out double dpiX, out double dpiY))
            return null;
        var resultat = new Media.Imaging.WriteableBitmap(
            largeur, hauteur, dpiX, dpiY, Media.PixelFormats.Bgra32, null);
        resultat.Lock();
        try
        {
            int stride = resultat.BackBufferStride;
            if (stride < checked(largeur * 4)) return null;
            int octets = checked(stride * hauteur);
            sourceBgra.CopyPixels(
                new Int32Rect(0, 0, largeur, hauteur),
                resultat.BackBuffer, octets, stride);
            unsafe
            {
                var tampon = new Span<byte>((void*)resultat.BackBuffer, octets);
                TeinterLignes(tampon, stride, largeur, hauteur,
                    couleur.B, couleur.G, couleur.R);
            }
            resultat.AddDirtyRect(new Int32Rect(0, 0, largeur, hauteur));
        }
        finally
        {
            resultat.Unlock();
        }
        resultat.Freeze();
        return resultat;
    }

    // Scan monochrome sur tampon loué : lecture seule, donc pas
    // de backbuffer à écrire — CopyPixels remplit un byte[]
    // loué à ArrayPool (rendu aussitôt ; le pool partagé couvre
    // jusqu'à 1 Mio, donc aucune allocation par appel pour les
    // icônes réelles une fois le pool chaud — au-delà, Rent
    // alloue un tableau exact non retenu, même coût qu'avant)
    // et le scan lit le span exact. Une source déjà Bgra32
    // saute la conversion (voir
    // PreparerLectureBgra32). Faux si les dimensions dépassent
    // le plafond ; toute erreur lève vers le catch de
    // EstMonochrome, même repli.
    private static bool LireMonochrome(Media.Imaging.BitmapSource bitmap)
    {
        if (!PreparerLectureBgra32(bitmap,
                out Media.Imaging.BitmapSource sourceBgra,
                out int largeur, out int hauteur, out int stride, out int octets,
                out _, out _))
            return false;
        byte[] tampon = ArrayPool<byte>.Shared.Rent(octets);
        try
        {
            sourceBgra.CopyPixels(
                new Int32Rect(0, 0, largeur, hauteur), tampon, stride, 0);
            return EstMonochromeLignes(
                tampon.AsSpan(0, octets), stride, largeur, hauteur);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(tampon);
        }
    }

    /// <summary>
    /// Teinte une image avec une couleur unie. Source non bitmap ou
    /// trop grande (voir PixelsMax) : retournée telle quelle. Tout
    /// échec de conversion ou de lecture : source telle quelle.
    /// Le résultat est gelé et, pour une source gelée, mis en cache
    /// par (source, couleur).
    /// </summary>
    internal static ImageSource Teinter(ImageSource source, Color couleur)
    {
        if (source is not Media.Imaging.BitmapSource bitmap) return source;

        try
        {
            // Garde avant tout le reste (même la lecture des
            // dimensions d'une source exotique est sous try : un
            // échec quelconque retombe sur la source non teintée).
            if (!DimensionsAcceptables(bitmap.PixelWidth, bitmap.PixelHeight)) return source;

            // Monochrome seulement (SEC-19, harmonisation
            // RA5.8 avec ButtonCustom.RefreshIconColor) : la
            // teinte recolore tous les pixels opaques — sur
            // une image consommateur en couleurs (photo,
            // logo, faux bitmap du scénario), elle la
            // détruit en aplat. TextBox (X) et PasswordReveal
            // (œil) teintaient sans cette garde ; le point
            // partagé la porte maintenant pour tous les
            // sites. Verdict en cache pour les sources
            // gelées ; bornes incohérentes = non monochrome
            // = source telle quelle, le côté sûr.
            if (!EstMonochrome(bitmap)) return source;

            bool cacheable = bitmap.IsFrozen;
            if (cacheable)
            {
                lock (VerrouCache)
                {
                    if (Cache.TryGetValue(bitmap, out EntreeCache? entree)
                        && entree.Teintes.TryGetValue(couleur, out Media.Imaging.BitmapSource? deja))
                        return deja;
                }
            }

            Media.Imaging.BitmapSource? teinte = TeinterUnePasse(bitmap, couleur);
            if (teinte == null) return source;
            if (cacheable)
            {
                lock (VerrouCache)
                {
                    EntreeCache entree = Cache.GetValue(bitmap, static _ => new EntreeCache());
                    if (entree.Teintes.Count >= CouleursMaxParSource
                        && !entree.Teintes.ContainsKey(couleur))
                        entree.Teintes.Clear();
                    entree.Teintes[couleur] = teinte;
                }
            }
            return teinte;
        }
        catch (Exception)
        {
            // Conversion ou lecture impossible (bitmap exotique,
            // mémoire insuffisante...) : on affiche l'originale
            // plutôt que de planter un rafraîchissement d'icône.
            return source;
        }
    }

    /// <summary>
    /// Teinte une image avec un pinceau (sites Button et TextBox) :
    /// null retourne null ; pinceau non uni (dégradé, image...) :
    /// source telle quelle (on ne peut pas teinter avec un
    /// dégradé) ; sinon Teinter(source, couleur).
    /// </summary>
    internal static ImageSource? Teinter(ImageSource? source, Brush? pinceau)
    {
        if (source == null) return null;
        if (pinceau is not SolidColorBrush uni) return source;
        return Teinter(source, uni.Color);
    }

    /// <summary>
    /// Vrai si tous les pixels opaques du bitmap ont la même
    /// couleur (icône monochrome, teintable sans la détruire).
    /// Bitmap trop grand ou illisible : faux (l'image s'affiche
    /// telle quelle, comme une image en couleurs) — jamais de
    /// crash. Le verdict est mis en cache pour les sources gelées
    /// (un bitmap gelé ne change pas de pixels : un échec de
    /// lecture se répéterait, le faux caché est le côté sûr).
    /// </summary>
    internal static bool EstMonochrome(Media.Imaging.BitmapSource bitmap)
    {
        bool cacheable;
        try
        {
            if (!DimensionsAcceptables(bitmap.PixelWidth, bitmap.PixelHeight)) return false;
            cacheable = bitmap.IsFrozen;
        }
        catch (Exception)
        {
            return false;
        }

        if (cacheable)
        {
            lock (VerrouCache)
            {
                if (Cache.TryGetValue(bitmap, out EntreeCache? entree)
                    && entree.Monochrome.HasValue)
                    return entree.Monochrome.Value;
            }
        }

        bool resultat;
        try
        {
            resultat = LireMonochrome(bitmap);
        }
        catch (Exception)
        {
            resultat = false;
        }

        if (cacheable)
        {
            lock (VerrouCache)
            {
                Cache.GetValue(bitmap, static _ => new EntreeCache()).Monochrome = resultat;
            }
        }
        return resultat;
    }
}

/// <summary>
/// Fournisseur Selection gardé des peers Selector de la
/// librairie (ListBoxCustom, TabControlCustom) : délègue au
/// peer, qui écarte les items hostiles (GetHashCode/Equals
/// qui lève dans le stockage des peers d'items de WPF) au
/// lieu de lever vers le client UIA (TPL-05). L'implémentation
/// de base (SelectorAutomationPeer) est explicite et non
/// remplaçable : GetPattern(Selection) rend ce fournisseur.
/// </summary>
internal sealed class FournisseurSelectionGarde : ISelectionProvider
{
    private readonly Func<IRawElementProviderSimple[]> _selection;
    private readonly Func<bool> _selectionMultiple;
    private readonly Func<bool> _selectionRequise;

    internal FournisseurSelectionGarde(
        Func<IRawElementProviderSimple[]> selection,
        Func<bool> selectionMultiple,
        Func<bool> selectionRequise)
    {
        _selection = selection;
        _selectionMultiple = selectionMultiple;
        _selectionRequise = selectionRequise;
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetSelection() => _selection();

    /// <inheritdoc/>
    public bool CanSelectMultiple => _selectionMultiple();

    // Audit UIA : IsSelectionRequired était codé
    // « false » en dur — vrai pour ListBox (Selector de base),
    // faux pour TabControl : TabControlAutomationPeer de base
    // rend true (un onglet reste toujours sélectionné) et les
    // lecteurs d'écran s'en servent pour annoncer qu'on ne
    // peut pas tout désélectionner. Le peer décide.
    /// <inheritdoc/>
    public bool IsSelectionRequired => _selectionRequise();
}

/// <summary>
/// Fournisseur SelectionItem (+ VirtualizedItem) gardé des
/// peers d'items Selector de la librairie (audit UIA, équipe
/// B). L'implémentation de base (SelectorItemAutomationPeer,
/// explicite et non remplaçable) lit et écrit la sélection
/// par le stockage interne du Selector : IsSelected fait
/// _selectedItems.Contains(NewItemInfo(Item)), Select/Add/
/// Remove construisent NewItemInfo(Item) — ItemInfo.Refresh
/// et le stockage hachent/comparent l'item. Un item hostile
/// (GetHashCode/Equals qui lève) faisait donc lever
/// IsSelected et Select vers le client UIA, alors même que
/// GetSelection et GetChildrenCore étaient déjà gardés.
/// Realize (ItemAutomationPeer.RealizeCore) passe par
/// OnBringItemIntoView → ContainerFromItem (Equals linéaire)
/// : même trou. Ce fournisseur enveloppe le peer de base :
/// les exceptions UIA légitimes (ElementNotEnabled,
/// ElementNotAvailable, InvalidOperation des Add/Remove de
/// base) passent telles quelles ; toute autre exception
/// (hostile) devient ElementNotAvailable — le client
/// re-interroge l'arbre au lieu de recevoir l'exception de
/// l'objet consommateur. IsSelected en repli lit le DP
/// IsSelected du conteneur réalisé (balayage par index,
/// aucune comparaison d'item).
/// </summary>
internal sealed class FournisseurSelectionItemGarde : ISelectionItemProvider, IVirtualizedItemProvider, IScrollItemProvider
{
    private readonly SelectorItemAutomationPeer _peer;
    private readonly Func<object?> _item;
    private readonly Func<bool> _estSelectionneSecours;
    private readonly Func<IRawElementProviderSimple> _conteneur;
    private readonly Func<bool>? _realiserParIndex;
    private readonly Func<int, bool>? _selectionnerParIndex;

    internal FournisseurSelectionItemGarde(
        SelectorItemAutomationPeer peer,
        Func<object?> item,
        Func<bool> estSelectionneSecours,
        Func<IRawElementProviderSimple> conteneur,
        Func<bool>? realiserParIndex = null,
        Func<int, bool>? selectionnerParIndex = null)
    {
        _peer = peer;
        _item = item;
        _estSelectionneSecours = estSelectionneSecours;
        _conteneur = conteneur;
        _realiserParIndex = realiserParIndex;
        _selectionnerParIndex = selectionnerParIndex;
    }

    private ISelectionItemProvider Base => _peer;

    // Item Equals-hostile (VAL-63/UIA-11) : le wrapper du peer
    // est neutralisé (parent inerte) — les lectures de base
    // répondraient depuis l'inerte (IsSelected faux,
    // SelectionContainer = peer inerte) sans lever. Les
    // chemins hostiles lisent et sélectionnent par index.
    private bool ItemHostile()
    {
        try
        {
            if (UiaHelper.ItemEqualsHostile(_item())) return true;
            // Contrôle contenant un item hostile : le wrapper de ce peer
            // sain est aussi inerte (sa recherche lèverait sur le
            // conteneur hostile) — les lectures de base répondraient
            // depuis l'inerte sans lever ; repli par index.
            if (_peer.GetParent() is ItemsControlAutomationPeer parentPeer
                && parentPeer.Owner is ItemsControl controle)
                return UiaHelper.ContientItemEqualsHostile(parentPeer, controle);
            return false;
        }
        catch { return true; }
    }

    /// <inheritdoc/>
    public bool IsSelected
    {
        get
        {
            if (ItemHostile()) return _estSelectionneSecours();
            try { return Base.IsSelected; }
            catch (ElementNotAvailableException) { throw; }
            catch { return _estSelectionneSecours(); }
        }
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple SelectionContainer
    {
        get
        {
            if (ItemHostile()) return ConteneurConnecte();
            try { return Base.SelectionContainer; }
            catch { return ConteneurConnecte(); }
        }
    }

    // Conteneur connecté (UIA-06) : ProviderFromPeer du
    // peer de contrôle rend null tant qu'il n'est pas
    // connecté à l'arbre ; un SelectionContainer null
    // casse le client. Peer hors arbre (contrôle détaché) :
    // ElementNotAvailable, la réponse UIA légitime.
    private IRawElementProviderSimple ConteneurConnecte()
    {
        IRawElementProviderSimple? conteneur = _conteneur();
        return conteneur ?? throw new ElementNotAvailableException();
    }

    /// <inheritdoc/>
    public void Select()
    {
        if (ItemHostile()) { SelectionnerHostile(0); return; }
        SondeItem();
        ExecuterGarde(() => Base.Select());
    }

    /// <inheritdoc/>
    public void AddToSelection()
    {
        if (ItemHostile()) { SelectionnerHostile(1); return; }
        SondeItem();
        ExecuterGarde(() => Base.AddToSelection());
    }

    /// <inheritdoc/>
    public void RemoveFromSelection()
    {
        if (ItemHostile()) { SelectionnerHostile(2); return; }
        SondeItem();
        ExecuterGarde(() => Base.RemoveFromSelection());
    }

    // Sélection d'un item hostile par index (voir
    // UiaHelper.SelectionnerItemParIndex) : contrôle désactivé
    // = ElementNotEnabled comme la base, échec d'application
    // = ElementNotAvailable — jamais l'exception du
    // consommateur.
    private void SelectionnerHostile(int mode)
    {
        bool active;
        try { active = _peer.IsEnabled(); }
        catch { active = false; }
        if (!active) throw new ElementNotEnabledException();
        if (_selectionnerParIndex == null || !_selectionnerParIndex(mode))
            throw new ElementNotAvailableException();
    }

    // Sonde préalable : Add/Remove de base font
    // SelectionChange.Begin() PUIS NewItemInfo(Item) — si la
    // construction ou le stockage lève sur l'item hostile
    // (GetHashCode/Equals), End() n'est jamais appelé et le
    // SelectionChanger reste actif (les changements suivants
    // sont différés). La sonde détecte l'item hostile AVANT
    // Begin : elle exerce GetHashCode et Equals (soi + objet
    // neutre) sous garde, et rend ElementNotAvailable sans
    // toucher l'état de sélection.
    private void SondeItem()
    {
        object? item = _item();
        if (item == null) throw new ElementNotAvailableException();
        try
        {
            _ = item.GetHashCode();
            _ = item.Equals(item);
            _ = item.Equals(new object());
        }
        catch
        {
            throw new ElementNotAvailableException();
        }
    }

    // Réalisation par index d'abord (UIA-11/15, run
    // 87032df) : aucun code consommateur exécuté, l'item
    // hostile se réalise comme un item sain. Repli base
    // gardée (groupement, panneau introuvable) :
    // l'exception hostile y devient ElementNotAvailable.
    /// <inheritdoc/>
    public void Realize()
    {
        if (_realiserParIndex != null)
        {
            bool realise;
            try { realise = _realiserParIndex(); }
            catch { realise = false; }
            if (realise) return;
            // Repli base seulement si l'item n'est pas hostile :
            // wrapper neutralisé, le Realize de base
            // (OnBringItemIntoView sur le parent inerte)
            // rendrait un succès silencieux sans rien réaliser.
            // Item hostile non réalisé par index (groupement) :
            // ElementNotAvailable honnête, jamais un faux succès
            // ni l'exception du consommateur.
            if (ItemHostile()) throw new ElementNotAvailableException();
        }
        ExecuterGarde(() => ((IVirtualizedItemProvider)_peer).Realize());
    }

    // ScrollIntoView de base (ListBoxItemAutomationPeer /
    // TabItemAutomationPeer) appelle parent.ScrollIntoView
    // (Item) → ContainerFromItem (comparaison Equals
    // linéaire des items) : un Equals hostile levait vers
    // le client UIA (balayage anomalies latentes
    // 2026-12-05 — le motif ScrollItem tombait sur la base
    // sans garde). Même sonde + garde que Select : l'item
    // hostile rend ElementNotAvailable, jamais son
    // exception.
    /// <inheritdoc/>
    public void ScrollIntoView()
    {
        // Défilement par index (UIA-11/15, run 87032df) :
        // BringIndexIntoView réalise et défile sans
        // comparer les items — la sonde hostile n'est plus
        // nécessaire sur ce chemin. Repli base gardée
        // quand la réalisation par index ne s'applique pas.
        if (_realiserParIndex != null)
        {
            bool realise;
            try { realise = _realiserParIndex(); }
            catch { realise = false; }
            if (realise) return;
            if (ItemHostile()) throw new ElementNotAvailableException();
        }
        SondeItem();
        if (_peer is IScrollItemProvider defilement)
            ExecuterGarde(() => defilement.ScrollIntoView());
        else
            throw new ElementNotAvailableException();
    }

    private void ExecuterGarde(Action action)
    {
        try { action(); }
        catch (ElementNotEnabledException) { throw; }
        catch (ElementNotAvailableException) { throw; }
        catch (InvalidOperationException)
        {
            // Re-sonde (VAL-63/UIA-11) : les Equals hostiles des
            // scénarios sont des InvalidOperationException — le
            // passthrough aveugle les laissait atteindre le
            // client UIA (un hostile à état peut passer la sonde
            // préalable puis lever dans le natif). Item hostile
            // à la re-sonde = ElementNotAvailable ; item sain =
            // l'InvalidOperationException native légitime (ex.
            // AddToSelection en sélection simple) relancée
            // telle quelle.
            SondeItem();
            throw;
        }
        catch { throw new ElementNotAvailableException(); }
    }
}

/// <summary>
/// Fournisseur ItemContainer gardé :
/// FindItemByProperty de base
/// (ItemsControlAutomationPeer) appelle
/// FindOrCreateItemAutomationPeer HORS de son try (le try ne
/// couvre que GetSupportedPropertyValue, et une exception
/// non-ElementNotAvailable y retombe sur la valeur périmée
/// de l'item précédent), puis items.IndexOf(items[i]) à
/// chaque candidat — GetHashCode/Equals hostile = exception
/// vers le client, ou pire, mauvais item rendu. La
/// recherche gardée (UiaHelper.ChercherItem) refait la boucle
/// par index, item par item, sans jamais comparer un item
/// hostile.
/// </summary>
internal sealed class FournisseurItemContainerGarde : IItemContainerProvider
{
    private readonly Func<IRawElementProviderSimple?, int, object?, IRawElementProviderSimple?> _recherche;

    internal FournisseurItemContainerGarde(
        Func<IRawElementProviderSimple?, int, object?, IRawElementProviderSimple?> recherche)
        => _recherche = recherche;

    /// <inheritdoc/>
    public IRawElementProviderSimple? FindItemByProperty(
        IRawElementProviderSimple? startAfter, int propertyId, object? value)
        => _recherche(startAfter, propertyId, value);
}

/// <summary>
/// Fournisseur Scroll gardé :
/// ScrollViewerAutomationPeer.SetScrollPercent de base laisse
/// passer NaN — ses bornes sont
/// « scrollHorizontally &amp;&amp; (p &lt; 0) || (p &gt; 100) » :
/// NaN rend les deux comparaisons fausses, puis
/// ScrollToHorizontalOffset(NaN) lève
/// ArgumentOutOfRangeException("offset") depuis
/// ValidateInputOffset au lieu du contrat du motif
/// (« horizontalPercent », 0-100). Le chemin ScrollBar
/// (RangeValue.SetValue → SetScrollPercent calculé) produit
/// NaN quand Extent == Viewport (division par zéro). Ce
/// fournisseur valide les pourcentages (fini ou NoScroll)
/// avant de déléguer ; le reste délègue tel quel (la base
/// lève déjà ElementNotEnabled / InvalidOperation comme il
/// faut). Sert aux peers TextBox (motif Scroll du
/// ScrollViewer interne, rendu tel quel par le peer de
/// base) ; ScrollViewerCustom ré-implémente le motif dans
/// son peer pour couvrir aussi le cast direct du peer
/// ScrollBar de base.
/// </summary>
internal sealed class FournisseurScrollGarde : IScrollProvider
{
    private readonly IScrollProvider _interne;

    internal FournisseurScrollGarde(IScrollProvider interne) => _interne = interne;

    /// <inheritdoc/>
    public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount)
        => _interne.Scroll(horizontalAmount, verticalAmount);

    /// <inheritdoc/>
    public void SetScrollPercent(double horizontalPercent, double verticalPercent)
    {
        ValiderPourcentage(horizontalPercent, nameof(horizontalPercent));
        ValiderPourcentage(verticalPercent, nameof(verticalPercent));
        _interne.SetScrollPercent(horizontalPercent, verticalPercent);
    }

    internal static void ValiderPourcentage(double pourcentage, string parametre)
    {
        if (pourcentage == ScrollPatternIdentifiers.NoScroll) return;
        if (double.IsNaN(pourcentage) || pourcentage < 0.0 || pourcentage > 100.0)
            throw new ArgumentOutOfRangeException(parametre, pourcentage,
                "Pourcentage de défilement hors bornes (0-100, ou NoScroll).");
    }

    /// <inheritdoc/>
    public double HorizontalScrollPercent => _interne.HorizontalScrollPercent;

    /// <inheritdoc/>
    public double VerticalScrollPercent => _interne.VerticalScrollPercent;

    /// <inheritdoc/>
    public double HorizontalViewSize => _interne.HorizontalViewSize;

    /// <inheritdoc/>
    public double VerticalViewSize => _interne.VerticalViewSize;

    /// <inheritdoc/>
    public bool HorizontallyScrollable => _interne.HorizontallyScrollable;

    /// <inheritdoc/>
    public bool VerticallyScrollable => _interne.VerticallyScrollable;
}

/// <summary>
/// Fournisseur Value gardé des champs texte (balayage
/// anomalies latentes 2026-12-05, famille « SetValue UIA
/// qui détruit un binding ») : TextBoxAutomationPeer.
/// SetValue de base finit sur « owner.Text = value » —
/// le setter CLR, donc SetValue(TextProperty), qui
/// détruit un Binding TwoWay/OneWay posé sur Text dès
/// qu'un lecteur d'écran pose la valeur (sources WPF
/// relues, .NET 8 compris). Ce fournisseur garde le
/// contrat de base (désactivé ou lecture seule =
/// ElementNotEnabledException, null =
/// ArgumentNullException("value")) mais pose par
/// SetCurrentValue : le binding est mis à jour, pas
/// détruit (même patron que les peers de valeur propres
/// de la librairie, RA2.5). Les trois peers de champ
/// texte ré-implémentent IValueProvider vers ce
/// fournisseur : même un cast direct du peer (chemin des
/// harnais de test) ne retombe plus sur la pose CLR.
/// </summary>
internal sealed class FournisseurValeurTexteGarde : IValueProvider
{
    private readonly Controls.TextBox _champ;

    internal FournisseurValeurTexteGarde(Controls.TextBox champ) => _champ = champ;

    // Lectures identiques à la base (owner.Text /
    // owner.IsReadOnly des sources WPF).
    /// <inheritdoc/>
    public string Value => _champ.Text;

    /// <inheritdoc/>
    public bool IsReadOnly => _champ.IsReadOnly;

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!_champ.IsEnabled) throw new ElementNotEnabledException();
        if (_champ.IsReadOnly) throw new ElementNotEnabledException();
        Compat.ThrowIfNull(value);
        _champ.SetCurrentValue(Controls.TextBox.TextProperty, value);
    }
}

/// <summary>
/// Fournisseur RangeValue gardé du Slider (balayage
/// anomalies latentes 2026-12-05) :
/// RangeBaseAutomationPeer.SetValueCore de base finit
/// sur « owner.Value = val » (setter CLR) et
/// SliderAutomationPeer ne le remplace pas — un
/// RangeValue.SetValue UIA détruisait un Binding sur
/// Value. Même contrat que la base (désactivé =
/// ElementNotEnabledException, hors [Minimum, Maximum]
/// = ArgumentOutOfRangeException), pose par
/// SetCurrentValue (la coercition RangeBase s'applique
/// comme en SetValue). Lectures déléguées au peer de
/// base.
/// </summary>
internal sealed class FournisseurPlageGarde : IRangeValueProvider
{
    private readonly RangeBase _plage;
    private readonly IRangeValueProvider _base;

    internal FournisseurPlageGarde(RangeBase plage, IRangeValueProvider fournisseurBase)
    {
        _plage = plage;
        _base = fournisseurBase;
    }

    /// <inheritdoc/>
    public double Value => _base.Value;

    /// <inheritdoc/>
    public double Minimum => _base.Minimum;

    /// <inheritdoc/>
    public double Maximum => _base.Maximum;

    /// <inheritdoc/>
    public double SmallChange => _base.SmallChange;

    /// <inheritdoc/>
    public double LargeChange => _base.LargeChange;

    /// <inheritdoc/>
    public bool IsReadOnly => _base.IsReadOnly;

    /// <inheritdoc/>
    public void SetValue(double value)
    {
        if (!_plage.IsEnabled) throw new ElementNotEnabledException();
        if (value < Minimum || value > Maximum)
            throw new ArgumentOutOfRangeException(nameof(value));
        _plage.SetCurrentValue(RangeBase.ValueProperty, value);
    }
}

/// <summary>
/// ListBox interne des suggestions :
/// même ListBox que le template posait en XAML, mais son peer
/// d'accessibilité est gardé comme celui de ListBoxCustom
/// (TPL-05). Avant, la liste de suggestions utilisait les
/// peers WPF de base : ItemAutomationPeer.GetNameCore
/// appelle item.ToString() sans garde et le stockage des
/// peers d'items hache les items (GetHashCode/Equals) — un
/// item hostile (ToString/GetHashCode qui lève, venu de
/// données) plantait la lecture du client UIA (lecteur
/// d'écran) à l'ouverture des suggestions, alors même que
/// le filtrage et l'affichage, eux, étaient gardés
/// (ResoudreTexteAffiche). CheminAffichage est posé par le
/// contrôle hôte (SearchBoxCustom / AutoCompleteBoxCustom)
/// pour le repli de nom du peer d'item.
/// </summary>
internal sealed class ListeSuggestions : Controls.ListBox
{

    /// <summary>Un conteneur étranger ne devient jamais son propre conteneur (FUZZ-01).</summary>
    // Item inter-thread (FUZZ-01) : un conteneur
    // étranger (ListBoxItem/TabItem créé en arrière-
    // plan) ne devient jamais son propre conteneur —
    // l'ajout à l'arbre visuel lèverait VerifyAccess au
    // Measure. Le générateur crée un conteneur du
    // thread courant et l'item s'affiche en texte gardé.
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        base.IsItemItsOwnContainerOverride(item)
        && !(item is System.Windows.Threading.DispatcherObject objet
            && FreezableHelper.EstEtranger(objet));
    static ListeSuggestions()
    {
        // Sélection gardée (R-05, re-vérification adverse
        // 2026-12-07) : la liste interne des dropdowns
        // (ComboBox/SearchBox/AutoComplete) était un Selector
        // natif — clic/flèches sur un item hostile partaient
        // en End natif (Equals/hash) vers le Dispatcher.
        // Mêmes coercitions et class handlers que
        // ListBoxCustom (type interne, aucune API publique).
        SelectionSelectorGarde.AppliquerCoercitions(typeof(ListeSuggestions));
        SelectionSelectorGarde.EnregistrerHandlersSelection(typeof(ListeSuggestions));

        // DisplayMemberPath gardé (famille
        // ItemTemplateSelector/DisplayMemberPath,
        // 2026-12-07) : même mécanisme que ListBoxCustom.
        // Les hôtes ne posent jamais DisplayMemberPath sur
        // cette liste (CheminAffichage ci-dessous), mais un
        // template consommateur d'hôte pourrait le poser
        // sur PART_ListBox : sans ces crochets, le callback
        // natif lèverait sur notre sélecteur gardé (ou
        // reposerait le sélecteur natif non gardé, retour
        // du crash dictionnaire hostile L2A-02).
        DisplayMemberPathProperty.OverrideMetadata(
            typeof(ListeSuggestions),
            new FrameworkPropertyMetadata(null, OnDisplayMemberPathChangedGarde));
        ItemStringFormatProperty.OverrideMetadata(
            typeof(ListeSuggestions),
            new FrameworkPropertyMetadata(null, OnItemStringFormatChangedGarde));
    }

    private static void OnDisplayMemberPathChangedGarde(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListeSuggestions liste)
            TexteAfficheGarde.MettreAJourSelecteur(liste);
    }

    private static void OnItemStringFormatChangedGarde(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListeSuggestions liste)
            TexteAfficheGarde.MettreAJourSelecteur(liste);
    }

    /// <inheritdoc/>
    protected override void OnDisplayMemberPathChanged(string oldDisplayMemberPath, string newDisplayMemberPath)
    {
        base.OnDisplayMemberPathChanged(oldDisplayMemberPath, newDisplayMemberPath);
        TexteAfficheGarde.PreparerAvantNatif(this);
    }

    /// <inheritdoc/>
    protected override void OnItemStringFormatChanged(string oldItemStringFormat, string newItemStringFormat)
    {
        base.OnItemStringFormatChanged(oldItemStringFormat, newItemStringFormat);
        TexteAfficheGarde.PreparerAvantNatif(this);
    }

    /// <inheritdoc/>
    protected override void OnItemTemplateSelectorChanged(DataTemplateSelector oldItemTemplateSelector, DataTemplateSelector newItemTemplateSelector)
    {
        TexteAfficheGarde.VerifierSourceTemplate(this);
        if (!TexteAfficheGarde.EchangeInternePour(this))
            TexteAfficheGarde.MettreAJourSelecteur(this, leverSiInterdit: false);
        if (!TexteAfficheGarde.EchangeInternePour(this) && ItemTemplate == null) Items.Refresh();
    }

    /// <summary>DisplayMemberPath de l'hôte, pour le repli de nom UIA des items.</summary>
    internal string? CheminAffichage;

    // Cible EventsSource des wrappers d'items (VAL-65,
    // option B) : quand l'hôte expose ses propres peers
    // d'items dans l'arbre UIA (ComboBoxCustom : peers
    // virtuels directs, liste fermée comme ouverte), les
    // événements du conteneur réalisé (focus clavier)
    // doivent partir du peer hôte présent dans l'arbre,
    // pas du peer réel de cette liste (hors arbre). Posé
    // par l'hôte (ComboBoxCustom.OnApplyTemplate) ; null
    // pour SearchBox/AutoCompleteBox, dont le peer de
    // liste reste l'enfant UIA visible — branchement
    // inchangé. Le fournisseur reçoit l'item et son
    // occurrence (1-based) parmi les références égales de
    // la vue (doublons internés : la référence seule
    // confondrait les occurrences) et rend le peer cible,
    // ou null pour le branchement par défaut.
    internal System.Func<object, int, AutomationPeer?>? EventsSourceItemUIA;

    // Navigation clavier pilotée par l'hôte (VAL-65
    // it.2) : quand l'hôte pose ce fournisseur
    // (ComboBoxCustom), il décide du déplacement du
    // surlignage (saut des conteneurs désactivés par
    // son verdict d'occurrence) avant la garde hostile
    // et le natif — la sélection-qui-suit-le-focus
    // native ne pose rien sans dispositif clavier
    // récent. Null pour SearchBox/AutoCompleteBox :
    // chemins inchangés. Vrai = touche consommée.
    internal System.Func<KeyEventArgs, bool>? NavigationClavierHote;

    // Constructeur public : le compilateur XAML exige un
    // constructeur sans parametre public pour un element
    // nomme (MC3054), meme pour un type interne.
    public ListeSuggestions()
    {
        FreezableHelper.SanitisierGroupes(this);
        // Sélecteur gardé dès la construction : une
        // suggestion hostile (ToString qui lève) ne doit
        // pas casser le layout de la liste déroulante.
        // Non levant : un constructeur ne lève jamais sur
        // une combinaison (aucune n'est posée ici, mais le
        // contrat différé vaut partout).
        TexteAfficheGarde.MettreAJourSelecteur(this, leverSiInterdit: false);
        // Handlers natifs de génération/devise remplacés
        // par les répliques par index (R-05).
        SelectionSelectorGarde.RemplacerHandlersNatifs(this);
        SelectionSelectorGarde.RemplacerHandlerSelectedItems(this);
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        SelectionSelectorGarde.PreparerItemsChanged(this);
        if (!SelectionSelectorGarde.TraiterItemsChangedGarde(this, e))
        {
            try
            {
                base.OnItemsChanged(e);
            }
            catch
            {
                SelectionSelectorGarde.ReparerApresSource(this);
            }
        }
        // Cache d'enfants UIA : même raison que ListBoxCustom —
        // réinitialisation si le peer existe déjà (jamais créé ici).
        if (_peerUiaCree)
        {
            try { FrameworkElementAutomationPeer.FromElement(this)?.ResetChildrenCache(); }
            catch { /* Cache au mieux : GetChildren recalcule. */ }
        }
        SelectionSelectorGarde.MaterialiserIndex(this);
        SelectionSelectorGarde.ReparerValeur(this);
        SelectionSelectorGarde.VerifierSelection(this);
    }

    /// <inheritdoc/>
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        try
        {
            base.OnSelectionChanged(e);
        }
        finally
        {
            SelectionSelectorGarde.MaterialiserIndex(this);
            SelectionSelectorGarde.ReparerValeur(this);
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        try { if (NavigationClavierHote?.Invoke(e) == true) return; }
        catch { /* Navigation hôte en échec : garde et natif ci-dessous. */ }
        if (SelectionSelectorGarde.GererTouche(this, e)) return;
        int avant = SelectionSelectorGarde.CapturerIndex(this);
        try
        {
            base.OnKeyDown(e);
        }
        catch
        {
            SelectionSelectorGarde.ReparerApresTouche(this, e, avant);
        }
    }

    /// <inheritdoc/>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        if (SelectionSelectorGarde.GererTexte(this, e)) return;
        int avant = SelectionSelectorGarde.CapturerIndex(this);
        try
        {
            base.OnTextInput(e);
        }
        catch
        {
            SelectionSelectorGarde.ReparerApresTexte(this, e, avant);
        }
    }

    /// <inheritdoc/>
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (SelectionSelectorGarde.GererSouris(this, e, droit: false)) return;
        base.OnPreviewMouseLeftButtonDown(e);
    }

    /// <inheritdoc/>
    protected override void OnPreviewMouseRightButtonDown(MouseButtonEventArgs e)
    {
        if (SelectionSelectorGarde.GererSouris(this, e, droit: true)) return;
        base.OnPreviewMouseRightButtonDown(e);
    }

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        SelectionSelectorGarde.ApresPreparationConteneur(this);
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        SelectionSelectorGarde.AvantNettoyageConteneur(element);
        base.ClearContainerForItemOverride(element, item);
    }

    // ItemTemplate posé en XAML par les hôtes
    // (ComboBox/SearchBox/AutoCompleteBox) : retirer le
    // sélecteur gardé du constructeur avant que la base
    // trace ItemTemplate + ItemTemplateSelector
    // (Error 25, 2026-12-06) ; reposé si le template
    // disparaît. Même logique que ListBoxCustom.
    /// <inheritdoc/>
    protected override void OnItemTemplateChanged(DataTemplate oldItemTemplate, DataTemplate newItemTemplate)
    {
        TexteAfficheGarde.MettreAJourSelecteur(this, leverSiInterdit: false);
        TexteAfficheGarde.VerifierSourceTemplate(this);
        // Base sûre DisplayMemberPath vide seulement :
        // sous DisplayMemberPath, CheckTemplateSource
        // natif lèverait sur notre sélecteur gardé —
        // Items.Refresh régénère (même logique que
        // ListBoxCustom).
        if (string.IsNullOrEmpty(DisplayMemberPath))
            base.OnItemTemplateChanged(oldItemTemplate, newItemTemplate);
        else
            Items.Refresh();
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer()
    {
        _peerUiaCree = true;
        return new ListeSuggestionsAutomationPeer(this);
    }

    private bool _peerUiaCree;
}

/// <summary>
/// Peer gardé de <see cref="ListeSuggestions"/> : même
/// patron que ListBoxCustomAutomationPeer (nom/aide
/// gardés, enfants un par un en repli, sélection gardée
/// par FournisseurSelectionGarde).
/// </summary>
internal sealed class ListeSuggestionsAutomationPeer : ListBoxAutomationPeer
{
    internal ListeSuggestionsAutomationPeer(ListeSuggestions owner) : base(owner)
    {
        UiaHelper.NeutraliserStockages(this);
        _peersParReference = new CachePeersParReference(owner, this);
    }

    private ListeSuggestions Liste => (ListeSuggestions)Owner;

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Liste) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Liste) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item)
    {
        ItemAutomationPeer peer = new ItemListeSuggestionsAutomationPeer(item, this);
        // Neutralisation dès la création (UIA-15) : la base
        // appelle GetWrapperPeer dès le retour de
        // CreateItemAutomationPeer (FindOrCreateItemAutomationPeer
        // et GetChildrenCore, sources WPF), avant tout retour
        // de notre FindOrCreateItemAutomationPeer — le wrapper
        // doit déjà être inerte pour un item Equals-hostile.
        // Idempotent avec la neutralisation du constructeur.
        UiaHelper.NeutraliserWrapperHostile(peer, this, ProviderFromPeer);
        // Peer sain créé pendant la marche de base groupée : la base
        // appelle GetWrapperPeer dès le retour de
        // CreateItemAutomationPeer — si le contrôle contient un item
        // hostile, la recherche de wrapper de ce peer sain lèverait
        // sur le conteneur hostile avant tout balayage de retour.
        if (UiaHelper.ContientItemEqualsHostile(this, Liste))
            UiaHelper.NeutraliserWrapperForce(peer, this, ProviderFromPeer);
        return peer;
    }

    // FindOrCreateItemAutomationPeer gardé : la base lit
    // ItemPeers[item] — le stockage hache ou compare l'item
    // (GetHashCode/Equals hostile = exception).
    // RaiseSelectionEvents de base (appelé par
    // ListBox.OnSelectionChanged dès qu'un client UIA écoute)
    // passe par FindOrCreateItemAutomationPeer pour chaque item
    // ajouté/retiré/sélectionné. Harmonisation RA5.8 (triage
    // round 5, même trou que ListBox UIA-11 / TPL-05) : rendre
    // null écartait l'item hostile de FindItemByProperty et de
    // GetChildrenCore. Repli racine : créer le peer directement
    // (CreateItemAutomationPeer ne touche ni hachage ni Equals
    // de l'item) et le mettre en cache PAR RÉFÉRENCE (balayage
    // ReferenceEquals, références faibles comme le stockage
    // natif). Les items normaux gardent le chemin natif. Même
    // garde sur ListBoxCustom et TabControlCustom. Cache par
    // référence partagé (UIA-11, réserve 2026-12-09,
    // CachePeersParReference dans HelpersInternes) : épheméron
    // O(1) — le peer survit au balayage FindItemByProperty tant
    // que son item est dans Items, l'entrée meurt avec l'item
    // abandonné, et la purge proactive suit CollectionChanged au
    // lieu d'attendre un appel UIA.
    private readonly CachePeersParReference _peersParReference;

    /// <inheritdoc/>
    protected override ItemAutomationPeer FindOrCreateItemAutomationPeer(object item)
    {
        // Stockages natifs en identité (UIA-11/15 round 2) :
        // _reusablePeers peut apparaître après le ctor.
        UiaHelper.NeutraliserStockages(this);
        ItemAutomationPeer? parReference = PeerParReference(item);
        if (parReference != null)
        {
            UiaHelper.ConnecterPeerItem(parReference, this);
            // Pré-insertion avant tout StaticWrap natif
            // (UIA-11/15, run 97c6278) : un peer déjà créé
            // pour un item hostile peut ne pas encore avoir
            // de proxy pré-inséré (créé par la base, qui
            // réussit sans hacher) — le prochain
            // ResetChildrenCache le hacherait.
            UiaHelper.PreinsererProxySiHashHostile(this, parReference, ProviderFromPeer);
            // Neutralisation du wrapper Equals-hostile
            // (VAL-63/UIA-11) : re-sondée à chaque retour (un
            // hostile à état peut le devenir après création) —
            // sans elle, le walk UpdateSubtree du layout lève
            // l'Equals consommateur vers le Dispatcher.
            UiaHelper.NeutraliserWrapperHostile(parReference, this, ProviderFromPeer);
            // Wrapper branché par index à chaque retour
            // (UIA-15) : la base pose EventsSource à chaque
            // FindOrCreateItemAutomationPeer (sources WPF) ;
            // sans branchement, le peer du conteneur réalisé
            // gardait un EventsSource périmé et les lectures
            // client du conteneur ne rejoignaient pas le peer
            // d'item. ContainerFromIndex ne compare aucun item.
            BrancherWrapperParIndex(parReference, item);
            return parReference;
        }
        try
        {
            ItemAutomationPeer peerBase = base.FindOrCreateItemAutomationPeer(item);
            // Peer du stockage natif suivi par référence :
            // EnfantsItemsGardes ne sondait que ce cache — un peer créé
            // par FindItemByProperty pour un item non réalisé
            // disparaissait de GetChildrenCore.
            if (peerBase != null)
            {
                // Réentrance (UIA-11 local 2026-12-09, même
                // trou que ListBox) : l'appel de base peut
                // réentrer ici (StaticWrap ->
                // ValidateConnected -> GetChildren ->
                // FindOrCreateItemAutomationPeer) et déjà
                // inscrire un peer pour le même item — sans
                // re-vérification, l'ajout doublait l'entrée
                // et le doublon d'un item présent survivait
                // à la purge. Le peer déjà inscrit gagne.
                ItemAutomationPeer? existant = PeerParReference(item);
                if (existant != null && !ReferenceEquals(existant, peerBase)) peerBase = existant;
                else if (existant == null) AjouterPeerReference(item, peerBase);
                // La base réussit pour un item dont GetHashCode
                // lève (lectures sans hachage à _count == 0,
                // EqualsEx court-circuité par référence) : le
                // catch ne partait jamais et le StaticWrap
                // interne d'UpdateChildrenInternal hachait
                // l'item (UIA-11/15, run 97c6278).
                // Pré-insertion dès la création, avant tout
                // ResetChildrenCache.
                UiaHelper.PreinsererProxySiHashHostile(this, peerBase, ProviderFromPeer);
            }
            // Base : jamais null pour un item non null
            // (contrat ItemsControlAutomationPeer) ; les
            // exceptions partent au catch ci-dessous.
            if (peerBase != null)
            {
                UiaHelper.NeutraliserWrapperHostile(peerBase, this, ProviderFromPeer);
                // Nouvel essai de connexion (UIA-11/15) : la
                // base ne tente TrySetParentInfo qu'à la
                // création ; un peer réutilisé créé avant la
                // connexion du peer de contrôle restait hors
                // arbre et ProviderFromPeer rendait null.
                UiaHelper.ConnecterPeerItem(peerBase, this);
                // Wrapper branché par index (UIA-15, voir
                // branche parReference).
                BrancherWrapperParIndex(peerBase, item);
            }
            return peerBase!;
        }
        catch
        {
            if (item == null) return null!;
            try
            {
                ItemAutomationPeer peer = CreateItemAutomationPeer(item);
                // Réentrance : même re-vérification que le
                // chemin de base (création neutralisée dès
                // le ctor, StaticWrap inclus).
                ItemAutomationPeer? existant = PeerParReference(item);
                if (existant != null && !ReferenceEquals(existant, peer)) peer = existant;
                else if (existant == null) AjouterPeerReference(item, peer);
                UiaHelper.ConnecterPeerItem(peer, this);
                BrancherWrapperParIndex(peer, item);
                // Pré-insertion du proxy (UIA-11/15 round 2) :
                // StaticWrap ajoute le proxy au stockage
                // natif en hachant l'item — pré-inséré par
                // identité, l'ajout natif est sauté.
                UiaHelper.PreinsererProxy(this, peer, ProviderFromPeer);
                UiaHelper.NeutraliserWrapperHostile(peer, this, ProviderFromPeer);
                return peer;
            }
            catch { return null!; }
        }
    }

    // Inscription au cache par référence (UIA-11) :
    // emplacement unique par identité dans
    // CachePeersParReference (HelpersInternes) — la
    // déduplication réentrance (faute 3, push 128) y est
    // structurelle, et la purge proactive y écoute
    // CollectionChanged.
    private void AjouterPeerReference(object item, ItemAutomationPeer peer)
        => _peersParReference.Inscrire(item, peer);

    // Peer déjà inscrit pour cette instance d'item :
    // recherche O(1) sans code consommateur. L'ancien
    // balayage linéaire avec purge par présence passé 64
    // entrées sur appel UIA est remplacé par la purge
    // proactive du cache ; RaiseSelectionEvents retrouve
    // le peer d'un item retiré avant la purge différée,
    // et un peer purgé est recréé à la demande.
    private ItemAutomationPeer? PeerParReference(object? item)
        => _peersParReference.Trouver(item);

    // Branchement wrapper → peer d'item, comme la base mais
    // par index : ContainerFromItem compare les items
    // (EqualsEx) et un Equals hostile y levait ;
    // ContainerFromIndex ne compare rien. Sans conteneur
    // réalisé, rien à brancher.
    // Hôte ComboBoxCustom (VAL-65, option B) : le peer
    // d'item visible dans l'arbre est le peer virtuel du
    // ComboBox, pas ce peer réel — le fournisseur hôte
    // (Liste.EventsSourceItemUIA) donne la cible pour que
    // les événements de focus du conteneur réalisé
    // partent du peer présent dans l'arbre. Sans
    // fournisseur (SearchBox/AutoCompleteBox), branchement
    // inchangé sur ce peer.
    private void BrancherWrapperParIndex(ItemAutomationPeer peer, object item)
    {
        try
        {
            int index = UiaHelper.IndexReferenceItem(Liste, item);
            if (index < 0) return;
            if (Liste.ItemContainerGenerator.ContainerFromIndex(index) is UIElement conteneur
                && UIElementAutomationPeer.CreatePeerForElement(conteneur) is AutomationPeer wrapper)
            {
                AutomationPeer source = peer;
                try
                {
                    // Occurrence (1-based) de la référence
                    // dans la vue jusqu'à l'index branché :
                    // les doublons égaux (chaînes internées)
                    // gardent chacun leur peer hôte.
                    int occurrence = 0;
                    for (int v = 0; v <= index; v++)
                        if (ReferenceEquals(Liste.Items[v], item)) occurrence++;
                    if (Liste.EventsSourceItemUIA?.Invoke(item, occurrence) is AutomationPeer cible)
                        source = cible;
                }
                catch
                {
                    // Fournisseur hôte en échec : repli sur ce
                    // peer, comme sans fournisseur.
                }
                wrapper.EventsSource = source;
            }
        }
        catch
        {
            // Branchement au mieux : le peer reste utilisable
            // sans EventsSource.
        }
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Construction par index : la base rendait une liste non
        // null mais incomplète sur item hostile (même trou que
        // ListBox, UIA-11/15).
        List<AutomationPeer>? enfants = UiaHelper.EnfantsItemsGardes(
            Liste,
            item => FindOrCreateItemAutomationPeer(item));
        if (enfants != null)
            return UiaHelper.ReneutraliserEnfants(enfants, this, ProviderFromPeer);
        // Groupement : la marche de base crée les peers de groupe
        // natifs, dont le GetChildrenCore hache les items dans un
        // stockage local (UIA-11/15) — substitution par les peers de
        // groupe gardés. Groupement + hostile : la marche de base
        // réutilise les peers en cache (ReusePeerForItem pose
        // AncestorsInvalid=false -> GetWrapperPeer ->
        // ContainerFromItem) avant notre balayage de retour —
        // neutraliser le cache d'abord.
        if (UiaHelper.ContientItemEqualsHostile(this, Liste))
        {
            foreach (ItemAutomationPeer peerCache in _peersParReference.PeersVivants())
            {
                UiaHelper.NeutraliserWrapperForce(peerCache, this, ProviderFromPeer);
            }
        }
        try
        {
            List<AutomationPeer> baseEnfants = base.GetChildrenCore();
            // La marche de base remplace _dataChildren par
            // un stockage neuf non neutralisé
            // (ItemsControlAutomationPeer.GetChildrenCore,
            // sources WPF) : re-neutraliser avant tout
            // retour (miroir ListBox).
            UiaHelper.NeutraliserStockages(this);
            return UiaHelper.ReneutraliserEnfants(
                UiaHelper.SansPastillesBadge(UiaHelper.SubstituerPeersGroupe(Liste,
                    baseEnfants, item => FindOrCreateItemAutomationPeer(item))),
                this, ProviderFromPeer);
        }
        catch { return new List<AutomationPeer>(); }
    }

    // GetLabeledByCore de base crée le peer de l'élément
    // étiquette (CreatePeerForElement) : un
    // OnCreateAutomationPeer consommateur qui lève cassait
    // la lecture directe de LabeledBy (balayage anomalies
    // latentes 2026-12-05). Repli : aucune étiquette.
    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore()
        => UiaHelper.EtiquetteGardee(Owner)!;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Selection)
            return new FournisseurSelectionGarde(SelectionGardee, () => Liste.SelectionMode != SelectionMode.Single, () => false);
        if (patternInterface == PatternInterface.ItemContainer)
            return new FournisseurItemContainerGarde(ChercherItemGarde);
        // Scroll gardé : la base rend le peer du ScrollViewer
        // interne tel quel — son SetScrollPercent laisse passer NaN
        // (voir FournisseurScrollGarde).
        if (patternInterface == PatternInterface.Scroll)
        {
            return base.GetPattern(patternInterface) is IScrollProvider interne
                ? new FournisseurScrollGarde(interne)
                : null;
        }
        return base.GetPattern(patternInterface);
    }

    private IRawElementProviderSimple? ChercherItemGarde(
        IRawElementProviderSimple? startAfter, int propertyId, object? value)
    {
        // Parité base : ResetChildrenCache d'abord (UIA-11/15).
        ResetChildrenCache();
        // Fournisseur connecté au retour (UIA-15) : le peer
        // d'un item virtualisé n'est pas dans le cache
        // d'enfants, la marche des racines ne le trouve pas
        // et TrySetParentInfo a échoué tant que le peer de
        // contrôle n'avait pas de HWND — connexion en
        // escalade (FournisseurConnecte), sinon
        // FindItemByProperty(nom vide) rendait null pour
        // l'item hostile pourtant apparié.
        return UiaHelper.ChercherItem(Liste, FindOrCreateItemAutomationPeer, ProviderFromPeer,
            fournisseur => PeerFromProvider(fournisseur), this, () => ResetChildrenCache(),
            startAfter, propertyId, value);
    }

    private IRawElementProviderSimple[] SelectionGardee()
    {
        var fournisseurs = new List<IRawElementProviderSimple>();
        try
        {
            foreach (object item in Liste.SelectedItems)
            {
                try
                {
                    AutomationPeer? peer = FindOrCreateItemAutomationPeer(item);
                    // Fournisseur connecté (UIA-11) : avant
                    // toute navigation d'arbre, le peer
                    // sélectionné n'est pas connecté et
                    // GetSelection rendait une sélection vide.
                    if (peer != null && UiaHelper.FournisseurConnecte(peer, this, ProviderFromPeer,
                        () => ResetChildrenCache()) is { } fournisseur)
                        fournisseurs.Add(fournisseur);
                }
                catch
                {
                    // Item hostile écarté.
                }
            }
        }
        catch
        {
            // Énumération hostile : sélection vide plutôt
            // qu'une exception vers le client UIA.
        }
        return fournisseurs.ToArray();
    }
}

/// <summary>
/// Peer gardé d'un item de <see cref="ListeSuggestions"/> :
/// nom gardé, repli sur le texte affiché résolu par la
/// résolution gardée du ComboBox (getter/ToString hostiles
/// → chaîne vide), comme ListBoxItemCustomAutomationPeer.
/// </summary>
internal sealed class ItemListeSuggestionsAutomationPeer : ListBoxItemAutomationPeer
{
    private readonly ListeSuggestions _liste;
    private readonly ListeSuggestionsAutomationPeer _peerListe;

    internal ItemListeSuggestionsAutomationPeer(object item, ListeSuggestionsAutomationPeer peerListe)
        : base(item, peerListe)
    {
        _liste = (ListeSuggestions)peerListe.Owner;
        _peerListe = peerListe;
        // UIA-15 : neutralisation dès la naissance (voir
        // ListBoxItemCustomAutomationPeer).
        UiaHelper.NeutraliserWrapperHostile(this, peerListe, ProviderFromPeer);
    }
    // Parent UIA (VAL-63/UIA-11) : GetParentCore est interne
    // non remplaçable hors assembly, mais ItemAutomationPeer
    // ne le remplace pas (sources WPF) — le parent vient du
    // champ _parent natif, maintenu sur le peer réel par
    // TrySetParentInfo et UpdateChildrenInternal : la
    // neutralisation du wrapper (_itemsControlAutomationPeer)
    // ne casse ni GetParent ni IsItemInAutomationTree.


    // Même racine que ListBoxItemCustomAutomationPeer
    // (UIA-11/15) : nom sans base.GetNameCore().
    /// <inheritdoc/>
    protected override string GetNameCore()
        => UiaHelper.NomItemGarde(_liste, Item, _liste.CheminAffichage);

    // Même garde LabeledBy que ListBoxItemCustom-
    // AutomationPeer (UIA-11/15) : la base compare les
    // items (ContainerFromItem) pendant GetName().
    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore()
        => UiaHelper.ConteneurParBalayage(_liste, Item) is UIElement conteneur
            ? UiaHelper.EtiquetteGardee(conteneur)!
            : null!;

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.AideConteneurGardee(_liste, Item);
        try { return base.GetHelpTextCore(); }
        catch { return UiaHelper.AideConteneurGardee(_liste, Item); }
    }

    // GetAutomationIdCore de base passe par le conteneur
    // recyclable quand l'item est virtualisé :
    // PrepareItemContainer exécute le sélecteur de template
    // et les convertisseurs du consommateur — hostile =
    // exception vers le client. Repli : l'AutomationId posé
    // sur le conteneur réalisé, sinon vide.
    /// <inheritdoc/>
    protected override string GetAutomationIdCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.AutomationIdConteneurGarde(_liste, Item);
        try { return base.GetAutomationIdCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return UiaHelper.AutomationIdConteneurGarde(_liste, Item); }
        catch { return UiaHelper.AutomationIdConteneurGarde(_liste, Item); }
    }

    // GetPositionInSetCore de base finit sur
    // Items.IndexOf(item) (Equals) : hostile = exception
    // quand le lecteur d'écran annonce « 3 sur 10 ». Repli :
    // balayage par index/référence, sans comparaison d'item.
#if !NETFRAMEWORK
    /// <inheritdoc/>
    protected override int GetPositionInSetCore()
    {
        // Peer sain d'un contrôle contenant un hostile : wrapper
        // neutralisé, la base répond -1 depuis le parent inerte —
        // repli par référence, comme
        // ListBoxItemCustomAutomationPeer.
        if (UiaHelper.ItemEqualsHostile(Item)
            || UiaHelper.ContientItemEqualsHostile(_peerListe, _liste))
            return UiaHelper.PositionItemReference(_liste, Item);
        try { return base.GetPositionInSetCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return UiaHelper.PositionItemReference(_liste, Item); }
        catch { return UiaHelper.PositionItemReference(_liste, Item); }
    }
#endif

#if !NETFRAMEWORK
    /// <inheritdoc/>
    protected override int GetSizeOfSetCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)
            || UiaHelper.ContientItemEqualsHostile(_peerListe, _liste))
            return UiaHelper.TailleEnsembleGardee(_liste);
        try { return base.GetSizeOfSetCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return UiaHelper.TailleEnsembleGardee(_liste); }
        catch { return UiaHelper.TailleEnsembleGardee(_liste); }
    }
#endif

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.SelectionItem)
            return FournisseurItemGarde();
        // VirtualizedItem et ScrollItem : le GetPattern de base
        // passe par GetWrapperPeer() → ContainerFromItem (Equals des
        // items) pour VirtualizedItem, et rend le peer lui-même pour
        // ScrollItem, dont ScrollIntoView appelle
        // parent.ScrollIntoView(Item) — même comparaison hostile. Le
        // fournisseur gardé couvre les trois motifs ; le motif n'est
        // offert que si la base l'offre (item virtualisé).
        if (patternInterface == PatternInterface.VirtualizedItem
            || patternInterface == PatternInterface.ScrollItem)
        {
            // Wrapper neutralisé (item Equals-hostile) : le
            // GetWrapperPeer de base rend null (parent inerte),
            // donc la logique de base (ItemAutomationPeer.
            // GetPattern, sources WPF) offre VirtualizedItem —
            // le motif est offert même conteneur réalisé, et
            // Realize du fournisseur gardé répond par index
            // (ElementNotAvailable honnête après retrait de la
            // source, R UIA-11 journal 73 : le retour null sur
            // conteneur réalisé rendait le motif invisible aux
            // clients UIA). ScrollItem toujours (défilement
            // par index du fournisseur gardé).
            if (UiaHelper.ItemEqualsHostile(Item))
                return FournisseurItemGarde();
            object? motifBase;
            try { motifBase = base.GetPattern(patternInterface); }
            catch { return FournisseurItemGarde(); }
            return motifBase != null ? FournisseurItemGarde() : null;
        }
        // Autres motifs de base (SynchronizedInput passe
        // aussi par le wrapper) : jamais d'exception
        // d'objet hostile vers le client. Wrapper neutralisé :
        // le motif du conteneur réalisé, par index.
        if (UiaHelper.ItemEqualsHostile(Item))
            return UiaHelper.MotifConteneurGarde(_liste, Item, patternInterface);
        try { return base.GetPattern(patternInterface); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return null; }
        catch { return null; }
    }

    // Cores hérités d'ItemAutomationPeer (balayage anomalies
    // latentes 2026-12-05) : GetBoundingRectangleCore,
    // GetClickablePointCore, IsOffscreenCore,
    // HasKeyboardFocusCore, IsKeyboardFocusableCore,
    // IsEnabledCore, GetAcceleratorKeyCore et
    // GetOrientationCore de base passent par GetWrapper()
    // → ContainerFromItem (comparaison Equals linéaire des
    // items) : un Equals hostile levait vers le client
    // UIA. Replis neutres, ElementNotAvailable conservé
    // (item réellement hors arbre).
    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.AccelerateurConteneurGarde(_liste, Item);
        try { return base.GetAcceleratorKeyCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return string.Empty; }
        catch { return string.Empty; }
    }

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.OrientationConteneurGarde(_liste, Item);
        try { return base.GetOrientationCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return AutomationOrientation.None; }
        catch { return AutomationOrientation.None; }
    }

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.RectangleConteneurGarde(_liste, Item);
        try { return base.GetBoundingRectangleCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return Rect.Empty; }
        catch { return Rect.Empty; }
    }

    /// <inheritdoc/>
    protected override Point GetClickablePointCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.PointCliquableConteneurGarde(_liste, Item);
        try { return base.GetClickablePointCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return new Point(double.NaN, double.NaN); }
        catch { return new Point(double.NaN, double.NaN); }
    }

    /// <inheritdoc/>
    protected override bool IsOffscreenCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.HorsEcranConteneurGarde(_liste, Item);
        try { return base.IsOffscreenCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return true; }
        catch { return true; }
    }

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.FocusClavierConteneurGarde(_liste, Item);
        try { return base.HasKeyboardFocusCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return false; }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.FocusableClavierConteneurGarde(_liste, Item);
        try { return base.IsKeyboardFocusableCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return false; }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool IsEnabledCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.ActiveConteneurGarde(_liste, Item);
        try { return base.IsEnabledCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return _liste.IsEnabled; }
        catch { return _liste.IsEnabled; }
    }

    // Cores d'ItemAutomationPeer restants sur le wrapper
    // (re-vérification peers 2026-12-06, sources WPF
    // ItemAutomationPeer.cs) : GetItemStatusCore,
    // IsRequiredForFormCore, IsPasswordCore,
    // IsContentElementCore et IsControlElementCore de
    // base passent aussi par GetWrapper, donc
    // ContainerFromItem (comparaison Equals linéaire des
    // items) — un Equals hostile levait vers le client
    // UIA sur ces cinq lectures, seules non gardées de la
    // famille. Replis gardés par conteneur réalisé par
    // balayage d'index, ElementNotAvailable conservé
    // (item réellement hors arbre). IsPassword : faux —
    // le peer du conteneur d'item n'est jamais un champ
    // de mot de passe.
    /// <inheritdoc/>
    protected override string GetItemStatusCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.StatutConteneurGarde(_liste, Item);
        try { return base.GetItemStatusCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return UiaHelper.StatutConteneurGarde(_liste, Item); }
        catch { return UiaHelper.StatutConteneurGarde(_liste, Item); }
    }

    /// <inheritdoc/>
    protected override bool IsRequiredForFormCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.RequisFormulaireConteneurGarde(_liste, Item);
        try { return base.IsRequiredForFormCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return UiaHelper.RequisFormulaireConteneurGarde(_liste, Item); }
        catch { return UiaHelper.RequisFormulaireConteneurGarde(_liste, Item); }
    }

    /// <inheritdoc/>
    protected override bool IsPasswordCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return false;
        try { return base.IsPasswordCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return false; }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool IsContentElementCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.ContenuConteneurGarde(_liste, Item);
        try { return base.IsContentElementCore(); }
        catch { return UiaHelper.ContenuConteneurGarde(_liste, Item); }
    }

    /// <inheritdoc/>
    protected override bool IsControlElementCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.ControleConteneurGarde(_liste, Item);
        try { return base.IsControlElementCore(); }
        catch { return UiaHelper.ControleConteneurGarde(_liste, Item); }
    }

    /// <inheritdoc/>
    protected override void SetFocusCore()
        => UiaHelper.FocaliserItemGarde(_liste, Item, () => FournisseurItemGarde().Realize());

    private FournisseurSelectionItemGarde FournisseurItemGarde() =>
        new(this,
            () => Item,
            () => UiaHelper.EstSelectionneGarde(_liste, Item),
            // Parent réel conservé : ItemsControlAutomationPeer
            // rend le peer inerte après neutralisation du
            // wrapper d'un item hostile.
            () => UiaHelper.FournisseurConnecte(_peerListe, _peerListe, ProviderFromPeer,
                () => _peerListe.GetChildren())!,
            () => UiaHelper.RealiserItemParIndex(_liste, Item),
            mode => UiaHelper.SelectionnerItemParIndex(_liste, Item, mode));

    // Même garde AccessKey que les peers de contrôle
    // (AccessKeyPressed lève le handler du consommateur
    // pendant la lecture UIA) ; item virtualisé hors
    // arbre = ElementNotAvailable, comme les autres Cores.
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        if (UiaHelper.ItemEqualsHostile(Item)) return UiaHelper.CleAccesConteneurGarde(_liste, Item);
        try { return base.GetAccessKeyCore(); }
        catch (ElementNotAvailableException) { if (!UiaHelper.ConteneurRealiseParIndex(_liste, Item)) throw; return string.Empty; }
        catch { return string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Pastille Badge strictement Raw-only (UIA-12).
        // Wrapper neutralisé : la base rendrait une liste vide
        // (enfants du conteneur réalisé perdus) sans lever.
        if (UiaHelper.ItemEqualsHostile(Item))
            return UiaHelper.SansPastillesBadge(UiaHelper.EnfantsConteneurGardes(_liste, Item));
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch
        {
            // La marche visuelle de base lève si un enfant du
            // template d'item a un OnCreateAutomationPeer qui
            // lève : repli gardé enfant par enfant.
            return UiaHelper.EnfantsConteneurGardes(_liste, Item);
        }
    }
}

/// <summary>
/// Peer de groupe gardé (UIA-11/15, run 97c6278) :
/// GroupItemAutomationPeer.GetChildrenCore (sources WPF)
/// construit un ItemPeersStorage LOCAL (inaccessible) et y
/// pose chaque item (addedChildren[item] = peer, puis
/// ItemPeers[item] = peer) — SetWeak hache l'item, donc un
/// item hostile levait vers le client dès que le client
/// descendait dans un groupe, malgré nos stockages
/// neutralisés. Ce peer remplace le peer natif caché sur
/// chaque élément GroupItem de nos contrôles (substitution
/// par UiaHelper.SubstituerPeersGroupe) et reconstruit les
/// enfants par conteneur réalisé, sans aucun hachage
/// d'item : peer d'item par le FindOrCreate gardé du
/// contrôle (qui branche déjà le wrapper par index),
/// déduplication par référence de peer. Le reste (motif
/// ExpandCollapse, SetFocus, PositionInSet...) est hérité
/// tel quel. Résidu assumé : un CreatePeerForElement
/// direct sur un GroupItem, avant toute descente UIA dans
/// l'arbre, rend encore le peer natif (parité native) ;
/// la substitution a lieu au premier GetChildrenCore du
/// contrôle.
/// </summary>
internal sealed class GroupeItemGardeAutomationPeer : GroupItemAutomationPeer
{
    private readonly Func<object, ItemAutomationPeer?> _trouverPeer;
    private AutomationPeer? _expanderPeer;

    internal GroupeItemGardeAutomationPeer(GroupItem owner, Func<object, ItemAutomationPeer?> trouverPeer)
        : base(owner) => _trouverPeer = trouverPeer;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        try
        {
            List<AutomationPeer>? enfants = EnfantsGardes();
            if (enfants != null) return enfants;
        }
        catch
        {
            // Jamais le repli de base : il hache les items.
        }
        return _expanderPeer != null
            ? new List<AutomationPeer> { _expanderPeer }
            : new List<AutomationPeer>();
    }

    private List<AutomationPeer>? EnfantsGardes()
    {
        var owner = (GroupItem)Owner;
        ItemsControl? itemsControl = ItemsControl.ItemsControlFromItemContainer(Owner);
        if (itemsControl == null) return null;
        var enfants = new List<AutomationPeer>();
        // Miroir du peer natif : peer de l'Expander du
        // groupe, EventsSource sur ce peer, GetChildren
        // appelé pour que son bouton bascule hérite aussi.
        // Expander et ItemsHost sont internes à
        // PresentationFramework (le peer natif les lit en
        // direct) : réflexion gardée ici.
        UIElement? expander = LireMembreGroupe<UIElement>(owner, "Expander");
        if (expander != null)
        {
            try { _expanderPeer = UIElementAutomationPeer.CreatePeerForElement(expander); }
            catch { _expanderPeer = null; }
            if (_expanderPeer != null)
            {
                _expanderPeer.EventsSource = this;
                try { _expanderPeer.GetChildren(); } catch { /* Au mieux. */ }
            }
        }
        Panel? itemsHost = LireMembreGroupe<Panel>(owner, "ItemsHost");
        if (itemsHost == null)
        {
            if (_expanderPeer == null) return null;
            enfants.Add(_expanderPeer);
            return enfants;
        }
        bool ancetresInvalides = UiaHelper.AncetresInvalides(this);
        var vus = new HashSet<AutomationPeer>();
        foreach (UIElement child in itemsHost.Children)
        {
            try
            {
                if (child is GroupItem groupeEnfant)
                {
                    AutomationPeer? peerGroupe = UiaHelper.SubstituerPeerGroupeElement(groupeEnfant, _trouverPeer);
                    if (peerGroupe != null)
                    {
                        // Miroir natif : pendant un UpdateSubtree,
                        // les groupes imbriqués sont marqués pour
                        // que leurs enfants soient repeuplés.
                        if (ancetresInvalides) UiaHelper.MarquerGroupeARepeupler(peerGroupe);
                        if (vus.Add(peerGroupe)) enfants.Add(peerGroupe);
                    }
                    continue;
                }
                object? item = itemsControl.ItemContainerGenerator.ItemFromContainer(child);
                if (item == null || ReferenceEquals(item, DependencyProperty.UnsetValue)) continue;
                if (ReferenceEquals(item, child))
                {
                    // Item qui est son propre conteneur : peer
                    // de l'élément, comme la base.
                    AutomationPeer? peerElement = null;
                    try { peerElement = UIElementAutomationPeer.CreatePeerForElement(child); }
                    catch { /* Enfant écarté. */ }
                    if (peerElement != null && vus.Add(peerElement)) enfants.Add(peerElement);
                    continue;
                }
                ItemAutomationPeer? peerItem = _trouverPeer(item);
                if (peerItem != null && vus.Add(peerItem)) enfants.Add(peerItem);
            }
            catch
            {
                // Enfant écarté sans casser la liste.
            }
        }
        return enfants;
    }

    private static T? LireMembreGroupe<T>(GroupItem groupe, string nom) where T : class
    {
        try
        {
            return typeof(GroupItem).GetProperty(nom,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(groupe) as T;
        }
        catch { return null; }
    }

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore()
    {
        try { return _expanderPeer?.IsKeyboardFocusable() ?? base.IsKeyboardFocusableCore(); }
        catch { return false; }
    }

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore()
    {
        try { return _expanderPeer?.HasKeyboardFocus() ?? base.HasKeyboardFocusCore(); }
        catch { return false; }
    }
}

// Cache de peers d'items par référence (UIA-11, réserve
// 2026-12-09) : mécanisme partagé des trois peers de liste
// (ListBoxCustom, TabControlCustom, ListeSuggestions,
// RA5.8). Remplace les listes balayées linéairement dont
// la purge ne partait que sur un appel UIA ultérieur passé
// 64 entrées — sans appel UIA après un retrait, les peers
// d'items retirés (et, valeur forte ListBox, les items
// eux-mêmes via ItemAutomationPeer._item) restaient
// retenus sans borne proactive.
//
// Table épheméron (ConditionalWeakTable) : clé faible par
// identité (hachage d'identité interne, ni GetHashCode ni
// Equals de l'item), valeur tenue tant que la clé vit.
// Pendant un balayage FindItemByProperty, les items
// balayés sont dans Items donc vivants : leurs peers
// survivent au balayage (intention du journal 64, où une
// valeur faible laissait le GC collecter les peers en
// plein balayage et le cache retombait à 60). Après
// retrait et abandon par le consommateur, la clé meurt et
// l'entrée disparaît (le peer retient son item, mais
// l'épheméron ne racine pas la clé par la valeur).
// Recherche et inscription en O(1) amorti, emplacement
// unique par identité : la déduplication de la faute 3
// (réentrance StaticWrap, push 128) est structurelle.
//
// Borne proactive : le cache écoute CollectionChanged de
// Items (retraits, remplacements, reset) et Unloaded du
// contrôle. La purge est différée d'un tick Dispatcher
// Background : RaiseSelectionEvents, synchrone pendant la
// dispatch du retrait, retrouve le peer d'origine de
// l'item retiré ; la purge passe ensuite. Le balayage de
// présence par index ne compare aucun item
// (ReferenceEqualityComparer) ; s'il lève (énumération
// hostile), repli borné : purge des retraits nommés par
// l'événement (OldItems, sans énumération), un réessai
// différé, puis nouvel essai au prochain accès passé 64
// entrées — la croissance reste bornée par les items
// présents plus les orphelins d'une génération Reset
// illisible. La purge évince aussi l'item des stockages
// natifs neutralisés et réinitialise le cache d'enfants :
// sans cela, le stockage natif retenait le peer purgé
// (donc l'item) indéfiniment. Aucun handler ne lève : un
// CollectionChanged qui lève casserait l'ajout du
// consommateur.
internal sealed class CachePeersParReference : System.Collections.ICollection,
    IEnumerable<KeyValuePair<object, ItemAutomationPeer>>
{
    private readonly TableFaible<object, ItemAutomationPeer> _table = new();
    private readonly ItemsControl _controle;
    private readonly ItemsControlAutomationPeer _peerControle;
    private readonly HashSet<object> _retraitsEnAttente = new(Compat.ComparateurReference);
    private bool _resetEnAttente;
    private bool _resetIllisible;
    private bool _reessaiResetFait;
    private bool _purgePlanifiee;
    private bool _purgeEnCours;
    private DispatcherOperation? _operationPurge;

    internal CachePeersParReference(ItemsControl controle, ItemsControlAutomationPeer peerControle)
    {
        _controle = controle;
        _peerControle = peerControle;
        try
        {
            if (controle.Items is System.Collections.Specialized.INotifyCollectionChanged notifiable)
                notifiable.CollectionChanged += SurChangementCollection;
            controle.Unloaded += SurDechargement;
            controle.Loaded += SurChargement;
        }
        catch { /* Abonnement au mieux : les replis d'accès restent. */ }
    }

    // Peer déjà inscrit pour cette instance d'item, ou
    // null. O(1), aucun code consommateur. Repli Reset
    // illisible : un essai de purge de présence passé 64
    // entrées (borne du coût quand l'énumération lève en
    // permanence).
    internal ItemAutomationPeer? Trouver(object? item)
    {
        if (item == null) return null;
        if (_resetIllisible && !_purgeEnCours && Count > 64)
        {
            _resetEnAttente = true;
            Purger();
        }
        return _table.TryGetValue(item, out ItemAutomationPeer? peer) ? peer : null;
    }

    // Inscription à emplacement unique par identité :
    // Remove+Add sans aucun rappel entre les deux (les
    // opérations de la table n'exécutent aucun code
    // consommateur), donc atomique face à la réentrance
    // de la faute 3 — l'appelant a déjà re-vérifié
    // Trouver après l'appel de base et laisse le peer
    // déjà inscrit gagner.
    internal void Inscrire(object item, ItemAutomationPeer peer)
    {
        // Item null : la table épheméron refuse une clé
        // null ; l'ancien cache inscrivait une référence
        // faible morte, jamais retrouvée — l'identité du
        // peer d'un item null reste au stockage natif.
        if (item == null) return;
        // Garde détachement : hors arbre, aucune inscription — une
        // marche UpdateSubtree postée avant le détachement
        // reconstruit les enfants du peer détaché sous auditeurs
        // actifs et réinscrivait les items présents après le vidage
        // du Unloaded (chaîne épheméron restaurée). Le peer reste
        // retrouvable par le stockage natif faible et le cache
        // d'enfants (cluster interne) ; l'inscription reprend à la
        // recharge.
        if (!_controle.IsLoaded) return;
        _table.AddOrUpdate(item, peer);
    }

    // Retour dans l'arbre : les enfants reconstruits hors arbre
    // portent des peers non inscrits — les marquer invalides
    // force une reconstruction cohérente avec la table au
    // premier accès (même patron que le peer ComboBox).
    private void SurChargement(object sender, RoutedEventArgs e)
    {
        try { ProprieteEnfantsValidesCache?.SetValue(_peerControle, false); }
        catch { /* Au mieux : la relecture client reconstruit. */ }
    }

    // Instantané des peers vivants (neutralisation des
    // wrappers avant la marche de base groupée).
    internal List<ItemAutomationPeer> PeersVivants()
    {
        var peers = new List<ItemAutomationPeer>();
        foreach (KeyValuePair<object, ItemAutomationPeer> entree in _table)
            peers.Add(entree.Value);
        return peers;
    }

    private void SurChangementCollection(object? sender,
        System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        // SEC lot C+D (THR-06) : mutation du HashSet et des
        // drapeaux sur le seul thread UI. Livré hors thread
        // (collection synchronisée), le handler courait
        // contre Purger() sur _retraitsEnAttente non
        // synchronisé (corruption/boucle possibles).
        if (!_controle.Dispatcher.CheckAccess())
        {
            try
            {
                _controle.Dispatcher.BeginInvoke(
                    new Action(() => SurChangementCollection(sender, e)));
            }
            catch { /* Dispatcher en arrêt : purge au Unloaded */ }
            return;
        }
        try
        {
            switch (e.Action)
            {
                case System.Collections.Specialized.NotifyCollectionChangedAction.Add:
                    if (e.NewItems != null)
                        foreach (object item in e.NewItems)
                            if (item != null) _retraitsEnAttente.Remove(item);
                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Remove:
                    if (e.OldItems != null)
                        foreach (object item in e.OldItems)
                            if (item != null) _retraitsEnAttente.Add(item);
                    PlanifierPurge();
                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Replace:
                    if (e.OldItems != null)
                        foreach (object item in e.OldItems)
                            if (item != null) _retraitsEnAttente.Add(item);
                    if (e.NewItems != null)
                        foreach (object item in e.NewItems)
                            if (item != null) _retraitsEnAttente.Remove(item);
                    PlanifierPurge();
                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Move:
                    // Toujours présent : identité conservée.
                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Reset:
                    _resetEnAttente = true;
                    _reessaiResetFait = false;
                    PlanifierPurge();
                    break;
            }
        }
        catch { /* Jamais lever vers le consommateur. */ }
    }

    private void SurDechargement(object sender, RoutedEventArgs e)
    {
        try
        {
            ViderAuDechargement();
        }
        catch { /* Jamais lever vers le consommateur. */ }
    }

    // Vidage complet au détachement (push 144, même
    // cycle épheméron que ComboBoxCustom, FUZZ-03
    // journal 143) : la valeur de l'épheméron
    // (ItemAutomationPeer) retient le peer de
    // contrôle (_itemsControlAutomationPeer, sources
    // WPF), donc le contrôle — un item raciné par le
    // consommateur gardait le contrôle retiré
    // vivant. L'ancien SurDechargement ne purgeait
    // que les items absents de Items : au Unloaded,
    // les items sont encore présents (le
    // détachement ne vide pas Items), rien n'était
    // retiré et la chaîne item -> valeur -> contrôle
    // survivait (VIE-01 restait vert parce que ses
    // items, locaux aux pages, mouraient avec elles
    // et leurs entrées disparaissaient). Ici : tick
    // annulé, enfants natifs réinitialisés d'abord
    // (leur reconstruction réinscrit transitoirement
    // les items présents), puis table vidée en
    // entier, stockages natifs évincés pour chaque
    // clé relevée après le reset, enfants marqués
    // invalides pour une reconstruction cohérente
    // au retour dans l'arbre. Les peers se recréent
    // à la demande (FindOrCreateItemAutomationPeer) ;
    // un peer détenu par un vrai client reste
    // fonctionnel par sa résolution propre (il
    // détient le contrôle lui-même : racine légitime
    // du client, parité native).
    private static readonly System.Reflection.PropertyInfo? ProprieteEnfantsValidesCache =
        typeof(AutomationPeer).GetProperty("ChildrenValid",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    private void ViderAuDechargement()
    {
        try { _operationPurge?.Abort(); }
        catch { /* Tick déjà parti ou terminé : rien à annuler. */ }
        _operationPurge = null;
        _purgePlanifiee = false;
        _resetEnAttente = false;
        _resetIllisible = false;
        _reessaiResetFait = false;
        _retraitsEnAttente.Clear();
        try { _peerControle.ResetChildrenCache(); } catch { /* Au mieux. */ }
        var cles = new List<object>();
        foreach (KeyValuePair<object, ItemAutomationPeer> entree in _table)
            cles.Add(entree.Key);
        _table.Clear();
        UiaHelper.RetirerItemsStockagesNatifs(_peerControle, cles);
        try { ProprieteEnfantsValidesCache?.SetValue(_peerControle, false); }
        catch { /* Au mieux : la relecture client reconstruit. */ }
    }

    // Purge différée d'un tick Background (coalescée) :
    // RaiseSelectionEvents du retrait en cours est
    // synchrone et précède le tick ; sans Dispatcher
    // utilisable, purge synchrone (notre abonnement suit
    // celui d'ItemsControl, donc RaiseSelectionEvents a
    // déjà eu lieu dans la même dispatch).
    private void PlanifierPurge()
    {
        if (_purgePlanifiee) return;
        try
        {
            Dispatcher? dispatcher = _controle.Dispatcher;
            if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
            {
                Purger();
                return;
            }
            _purgePlanifiee = true;
            // Capture faible : la file du Dispatcher ne racine plus le
            // cache (donc le contrôle) jusqu'au tick ; l'opération est
            // annulée au Unloaded (ViderAuDechargement).
            var faible = new WeakReference<CachePeersParReference>(this);
            _operationPurge = dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                if (faible.TryGetTarget(out CachePeersParReference? cache))
                {
                    cache._purgePlanifiee = false;
                    cache._operationPurge = null;
                    cache.Purger();
                }
            }));
        }
        catch
        {
            _purgePlanifiee = false;
            _operationPurge = null;
            Purger();
        }
    }

    private void Purger()
    {
        if (_purgeEnCours) return;
        if (!_resetEnAttente && _retraitsEnAttente.Count == 0) return;
        _purgeEnCours = true;
        try
        {
            bool resetEtaitEnAttente = _resetEnAttente;
            _resetEnAttente = false;
            var aRetirer = new List<object>();
            if (EssayerPresents(out HashSet<object>? presents) && presents != null)
            {
                foreach (KeyValuePair<object, ItemAutomationPeer> entree in _table)
                    if (!presents.Contains(entree.Key)) aRetirer.Add(entree.Key);
                _resetIllisible = false;
                _reessaiResetFait = false;
            }
            else
            {
                // Énumération illisible : seuls les retraits
                // nommés par l'événement sont prouvés absents.
                aRetirer.AddRange(_retraitsEnAttente);
                if (resetEtaitEnAttente)
                {
                    _resetIllisible = true;
                    if (!_reessaiResetFait)
                    {
                        _reessaiResetFait = true;
                        _resetEnAttente = true;
                        PlanifierPurge();
                    }
                }
            }
            _retraitsEnAttente.Clear();
            if (aRetirer.Count == 0) return;
            foreach (object item in aRetirer) _table.Remove(item);
            // Enfants natifs reconstruits sans les absents,
            // puis éviction des stockages natifs : sans
            // elle, _dataChildren/_reusablePeers retenaient
            // le peer purgé (donc son item) indéfiniment.
            // Coût O(n) par tick coalescé, seulement quand
            // des peers existaient (session UIA active).
            try { _peerControle.ResetChildrenCache(); } catch { /* Au mieux. */ }
            UiaHelper.RetirerItemsStockagesNatifs(_peerControle, aRetirer);
        }
        catch { /* Purge au mieux : l'épheméron borne la rétention. */ }
        finally { _purgeEnCours = false; }
    }

    // Présence par index, identité seulement. Faux si la
    // lecture lève (compte ou index hostile).
    private bool EssayerPresents(out HashSet<object>? presents)
    {
        presents = null;
        try
        {
            var ensemble = new HashSet<object>(Compat.ComparateurReference);
            int compte = _controle.Items.Count;
            for (int i = 0; i < compte; i++)
            {
                object? item = _controle.Items[i];
                if (item != null) ensemble.Add(item);
            }
            presents = ensemble;
            return true;
        }
        catch { return false; }
    }

    // Nombre d'entrées vivantes. Lu par réflexion par les
    // scénarios (UIA-11) comme l'ancien ICollection de la
    // liste remplacée.
    public int Count
    {
        get
        {
            int compte = 0;
            foreach (KeyValuePair<object, ItemAutomationPeer> _ in _table) compte++;
            return compte;
        }
    }

    public bool IsSynchronized => false;
    public object SyncRoot => this;

    public void CopyTo(Array array, int index)
    {
        foreach (KeyValuePair<object, ItemAutomationPeer> entree in _table)
            array.SetValue(entree, index++);
    }

    public IEnumerator<KeyValuePair<object, ItemAutomationPeer>> GetEnumerator()
        => ((IEnumerable<KeyValuePair<object, ItemAutomationPeer>>)_table).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        => GetEnumerator();
}

/// <summary>
/// Mécanismes UIA transverses partagés par les peers de la
/// librairie (audit UIA 2026-12-05, équipe D : mécanismes WPF
/// de base transverses). Un seul endroit pour : la marche
/// visuelle des enfants (miroir de
/// UIElementAutomationPeer.GetChildrenCore des sources WPF),
/// le focus tolérant des contrôles composites (le SetFocusCore
/// de base lève dès que UIElement.Focus() rend faux — or
/// Focus() rend faux quand un handler GotFocus transfère le
/// focus au champ interne, UIElement.Focus des sources WPF :
/// Keyboard.Focus(this) == this), et la transmission du nom
/// UIA du contrôle composite à son champ interne focalisé.
/// </summary>
internal static class UiaHelper
{
    /// <summary>
    /// Peers des enfants visuels de <paramref name="racine"/> :
    /// même marche que UIElementAutomationPeer.iterate (sources
    /// WPF) — on descend l'arbre visuel et on s'arrête au
    /// premier peer de chaque branche. Chaque création de peer
    /// est gardée : un OnCreateAutomationPeer d'hôte qui lève
    /// ne doit pas faire échouer GetChildrenCore (TPL-05).
    /// </summary>
    internal static List<AutomationPeer> CollecterPeersVisuels(DependencyObject racine)
    {
        var peers = new List<AutomationPeer>();
        Collecter(racine, peers);
        return peers;
    }

    private static void Collecter(DependencyObject parent, List<AutomationPeer> peers)
    {
        int nombre;
        try { nombre = VisualTreeHelper.GetChildrenCount(parent); }
        catch { return; }
        for (int i = 0; i < nombre; i++)
        {
            DependencyObject enfant;
            try { enfant = VisualTreeHelper.GetChild(parent, i); }
            catch { continue; }
            AutomationPeer? peer = null;
            if (enfant is UIElement element)
            {
                try { peer = UIElementAutomationPeer.CreatePeerForElement(element); }
                catch { peer = null; }
            }
            // Pastille Badge strictement Raw-only (UIA-12,
            // run 97c6278) : le peer de pastille (et son
            // texte) ne doit jamais apparaître dans les
            // enfants d'un peer hôte — ni en vue Control ni
            // en vue Content. La marche de base
            // (UIElementAutomationPeer.iterate) promeut le
            // peer de pastille en enfant direct du bouton
            // parce que les Grid/Border du template n'ont
            // aucun peer : on écarte la branche entière,
            // sans descendre (le texte de pastille est
            // dans son sous-arbre).
            if (peer is BadgeBorderAutomationPeer or BadgeTextAutomationPeer or ValidationTextAutomationPeer) continue;
            if (peer != null) peers.Add(peer);
            else Collecter(enfant, peers);
        }
    }

    /// <summary>
    /// Retire les peers de pastille Badge d'une liste
    /// d'enfants (UIA-12, run 97c6278) : la pastille est
    /// strictement Raw-only (IsControlElementCore et
    /// IsContentElementCore à faux sur ses peers, badge
    /// porté par ItemStatus du peer hôte) — mais la marche
    /// de base (UIElementAutomationPeer.iterate) la promeut
    /// en enfant direct du peer hôte parce que les
    /// Grid/Border du template n'ont aucun peer
    /// (FrameworkElement ne surcharge pas
    /// OnCreateAutomationPeer, sources WPF). Le client UIA
    /// voyait donc la pastille dans GetChildren du bouton.
    /// Appliqué aux retours de marche de base des peers
    /// hôtes à badge ; CollecterPeersVisuels écarte déjà la
    /// branche. Ne lève jamais.
    /// </summary>
    internal static List<AutomationPeer> SansPastillesBadge(List<AutomationPeer>? enfants)
    {
        if (enfants == null) return new List<AutomationPeer>();
        try
        {
            enfants.RemoveAll(peer => peer is BadgeBorderAutomationPeer or BadgeTextAutomationPeer or ValidationTextAutomationPeer);
        }
        catch
        {
            // Liste au mieux : les flags Raw-only des peers
            // de pastille restent la première ligne.
        }
        return enfants;
    }

    /// <summary>
    /// Vrai si l'élément peut recevoir le focus clavier :
    /// réplique publique de Keyboard.IsFocusable (interne aux
    /// sources WPF : visible + activé + Focusable ; les
    /// exceptions « focus scope » et « racine de
    /// PresentationSource » ne concernent pas les champs et
    /// boutons internes de la librairie).
    /// </summary>
    internal static bool EstFocusableClavier(FrameworkElement? element)
        => element != null && element.Focusable && element.IsEnabled && element.IsVisible;

    /// <summary>
    /// SetFocus d'un contrôle composite : donne le focus
    /// clavier à <paramref name="cible"/> (le champ interne
    /// qui porte la frappe) et ne lève que si le focus n'a
    /// réellement pas abouti. Le SetFocusCore de base
    /// (UIElementAutomationPeer, sources WPF) lève dès que
    /// Focus() rend faux ; or Focus() rend faux quand le
    /// focus est transféré au champ interne pendant
    /// GotFocus/GotKeyboardFocus — le focus a réussi, le
    /// client UIA recevait quand même « SetFocusFailed ».
    /// Désactivé = ElementNotEnabledException (contrat des
    /// peers de base pour les motifs d'action).
    /// </summary>
    internal static void FocaliserCible(FrameworkElement proprietaire, FrameworkElement? cible)
    {
        if (!proprietaire.IsEnabled) throw new ElementNotEnabledException();
        if (cible == null) throw new InvalidOperationException("SetFocus failed.");
        cible.Focus();
        if (!cible.IsKeyboardFocused && !proprietaire.IsKeyboardFocusWithin)
            throw new InvalidOperationException("SetFocus failed.");
    }

    // ----- Items Selector gardés -----
    // Balayages par index et par référence : aucun
    // GetHashCode/Equals d'item n'est jamais appelé sans
    // garde, donc un item hostile (TPL-05) ne peut pas
    // faire lever ces replis. ContainerFromIndex et
    // ItemFromContainer ne comparent pas les items
    // (ItemContainerGenerator : accès par index, lecture du
    // DP ItemForItemContainer).

    /// <summary>
    /// Conteneur réalisé de l'item, trouvé par balayage
    /// d'index (référence d'abord, Equals gardé ensuite) —
    /// jamais ContainerFromItem, qui compare les items en
    /// linéaire sans garde.
    /// </summary>
    internal static DependencyObject? ConteneurParBalayage(ItemsControl controle, object? item)
    {
        if (item == null) return null;
        int index = IndexReferenceItem(controle, item);
        if (index < 0) return null;
        try { return controle.ItemContainerGenerator.ContainerFromIndex(index); }
        catch { return null; }
    }

    // Réalisation d'un item virtualisé par index
    // (UIA-11/15, run 87032df) : VirtualizedItem.Realize
    // de base passe par OnBringItemIntoView ->
    // ContainerFromItem (Equals linéaire des items
    // réalisés, sources WPF) — un Equals hostile levait
    // vers le client, et l'ancien repli rendait
    // ElementNotAvailable pour un item pourtant présent.
    // Ici : index par référence, BringIndexIntoView du
    // panneau virtualisant (protected internal :
    // réflexion gardée), layout synchrone, conteneur
    // vérifié par index. Aucun code consommateur
    // (Equals/GetHashCode/ToString) n'est exécuté.
    // Groupement : faux (le panneau d'items est par
    // groupe ; l'appelant retombe sur la réalisation de
    // base gardée).
    private static readonly System.Reflection.MethodInfo? MethodeBringIndexIntoView =
        typeof(VirtualizingPanel).GetMethod("BringIndexIntoView",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
            null, new[] { typeof(int) }, null);

    internal static bool RealiserItemParIndex(ItemsControl controle, object? item)
    {
        int index;
        try
        {
            if (item == null) return false;
            index = IndexReferenceItem(controle, item);
            if (index < 0) return false;
            if (controle.ItemContainerGenerator.ContainerFromIndex(index) != null) return true;
            // GroupDescriptions null = aucun groupement
            // (CollectionView de base / VueSure, it.8) :
            // sans garde, le catch rendait faux et la
            // réalisation UIA par index était refusée.
            if ((controle.Items.GroupDescriptions?.Count ?? 0) > 0) return false;
        }
        catch { return false; }
        VirtualizingPanel? panneau = PanneauVirtualisant(controle);
        if (panneau == null || MethodeBringIndexIntoView == null) return false;
        // Étapes séparées : UpdateLayout déclenche
        // fireAutomationEvents -> UpdateSubtree, qui levait sur
        // l'Equals hostile voisin (AncestorsInvalid -> GetWrapper ->
        // ContainerFromItem) AVANT la vérification du conteneur — le
        // catch global rendait faux et Realize levait
        // ElementNotAvailable alors que le conteneur 36 venait
        // d'être généré par la mesure. Chaque étape est gardée et la
        // vérification par index a toujours lieu : Realize ne lève
        // que si le conteneur est réellement absent après la
        // tentative.
        try { MethodeBringIndexIntoView.Invoke(panneau, new object[] { index }); }
        catch { /* Vérification par index ci-dessous. */ }
        try { controle.UpdateLayout(); }
        catch { /* Layout avorté : le conteneur a pu être généré. */ }
        try { return controle.ItemContainerGenerator.ContainerFromIndex(index) != null; }
        catch { return false; }
    }

    private static VirtualizingPanel? PanneauVirtualisant(DependencyObject racine)
    {
        try
        {
            int enfants = VisualTreeHelper.GetChildrenCount(racine);
            for (int i = 0; i < enfants; i++)
            {
                DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
                if (enfant is VirtualizingPanel panneau) return panneau;
                if (PanneauVirtualisant(enfant) is VirtualizingPanel trouve) return trouve;
            }
        }
        catch { /* Arbre illisible : pas de panneau. */ }
        return null;
    }

    /// <summary>
    /// Index de l'item par balayage : ReferenceEquals
    /// d'abord sur tout le balayage, puis Equals gardé item
    /// par item (un Equals hostile écarte cet item, pas tout
    /// le balayage). -1 si introuvable.
    /// </summary>
    internal static int IndexReferenceItem(ItemsControl controle, object? item)
    {
        if (item == null) return -1;
        int compte;
        try { compte = controle.Items.Count; }
        catch { return -1; }
        for (int i = 0; i < compte; i++)
        {
            object? candidat;
            try { candidat = controle.Items[i]; }
            catch { continue; }
            if (ReferenceEquals(candidat, item)) return i;
        }
        for (int i = 0; i < compte; i++)
        {
            object? candidat;
            try { candidat = controle.Items[i]; }
            catch { continue; }
            try
            {
                if (candidat != null && candidat.Equals(item)) return i;
            }
            catch
            {
                // Equals hostile : item écarté du balayage.
            }
        }
        return -1;
    }

    /// <summary>
    /// Première occurrence ÉGALE de l'item (parité
    /// items.IndexOf de la base) : ReferenceEquals ou
    /// Equals gardé, premier index. Distinct de
    /// IndexReferenceItem (référence d'abord) : la
    /// pagination FindItemByProperty saute les doublons
    /// égaux comme la base — avec l'index par référence,
    /// un doublon de référence distincte n'était jamais
    /// sauté et le même provider revenait en boucle
    /// .
    /// </summary>
    internal static int IndexEgaliteItem(ItemsControl controle, object? item)
    {
        if (item == null) return -1;
        int compte;
        try { compte = controle.Items.Count; }
        catch { return -1; }
        for (int i = 0; i < compte; i++)
        {
            object? candidat;
            try { candidat = controle.Items[i]; }
            catch { continue; }
            if (ReferenceEquals(candidat, item)) return i;
            try
            {
                if (candidat != null && candidat.Equals(item)) return i;
            }
            catch
            {
                // Equals hostile : item écarté du balayage.
            }
        }
        return -1;
    }

    // (Optimisation 151 : PremieresOccurrences retiré —
    // plus aucun appelant après le différé-au-match de
    // ChercherItem et du FindItem ComboBox ; le contrôle
    // de première occurrence vit dans IndexEgaliteItem /
    // IndexEgaliteUIA, payé au match comme la base.)
    /// <summary>
    /// Position (1-based) de l'item pour PositionInSet,
    /// repli gardé du IndexOf de base. -1 si introuvable
    /// (valeur « inconnu » du contrat UIA).
    /// </summary>
    internal static int PositionItemReference(ItemsControl controle, object? item)
    {
        int index = IndexReferenceItem(controle, item);
        return index >= 0 ? index + 1 : -1;
    }

    /// <summary>Taille de l'ensemble pour SizeOfSet, repli gardé.</summary>
    internal static int TailleEnsembleGardee(ItemsControl controle)
    {
        try { return controle.Items.Count; }
        catch { return -1; }
    }

    /// <summary>
    /// HelpText de repli d'un item : celui posé sur son
    /// conteneur réalisé, sinon vide. (Le repli précédent
    /// rendait le HelpText du contrôle conteneur : chaque
    /// item annonçait l'aide de la liste entière.)
    /// </summary>
    internal static string AideConteneurGardee(ItemsControl controle, object? item)
    {
        try
        {
            if (ConteneurParBalayage(controle, item) is UIElement conteneur)
                return AutomationProperties.GetHelpText(conteneur) ?? string.Empty;
        }
        catch
        {
            // Repli vide ci-dessous.
        }
        return string.Empty;
    }

    /// <summary>
    /// AutomationId de repli d'un item : celui posé sur son
    /// conteneur réalisé, sinon vide.
    /// </summary>
    internal static string AutomationIdConteneurGarde(ItemsControl controle, object? item)
    {
        try
        {
            if (ConteneurParBalayage(controle, item) is UIElement conteneur)
                return AutomationProperties.GetAutomationId(conteneur) ?? string.Empty;
        }
        catch
        {
            // Repli vide ci-dessous.
        }
        return string.Empty;
    }

    /// <summary>
    /// ItemStatus de repli d'un item : celui posé sur son
    /// conteneur réalisé, sinon vide (re-vérification peers
    /// 2026-12-06 : GetItemStatusCore d'ItemAutomationPeer
    /// passe par GetWrapper, donc ContainerFromItem, dont
    /// la recherche linéaire compare les items — un Equals
    /// hostile levait vers le client UIA).
    /// </summary>
    internal static string StatutConteneurGarde(ItemsControl controle, object? item)
    {
        try
        {
            if (ConteneurParBalayage(controle, item) is UIElement conteneur)
                return AutomationProperties.GetItemStatus(conteneur) ?? string.Empty;
        }
        catch
        {
            // Repli vide ci-dessous.
        }
        return string.Empty;
    }

    /// <summary>
    /// ItemStatus d'un badge :
    /// la pastille reste Raw-only (BadgeBorder/BadgeTextBlock,
    /// Common.cs), son texte est annoncé avec son propriétaire
    /// par le GetItemStatusCore du peer hôte (ou du peer
    /// d'item pour les pastilles d'item de ListBoxCustom).
    /// Sémantique, dans l'ordre :
    /// 1) un ItemStatus posé par l'app (AutomationProperties,
    ///    lu par le GetItemStatusCore de base et passé en
    ///    <paramref name="statutPose"/>) gagne — même
    ///    préséance que Name sur le nom dérivé : l'app peut
    ///    donner son sens au point (« en ligne ») ou au texte
    ///    (« 3 non lus ») ;
    /// 2) badge masqué (<paramref name="texteBadge"/> null) :
    ///    aucun statut (chaîne vide, comme la base) ;
    /// 3) mode point ("") : le marqueur neutre localisé
    ///    « notification » (clé Badge_Dot, 4 tables) — un
    ///    point seul n'a pas de sens propre (non-lu, en
    ///    ligne, modifié...) : la librairie annonce sa
    ///    présence, pas un sens inventé, et un glyphe « • »
    ///    ne serait pas annoncé proprement ;
    /// 4) mode texte : le texte AFFICHÉ, plafond 256 partagé
    ///    avec le rendu (BadgeHelper.TexteAfficheBadge) —
    ///    l'annonce dit ce que l'écran montre.
    /// Langue du point : UiLanguage de l'hôte quand il en a
    /// une (RichTextBox/ColorPicker/FilePicker), sinon la
    /// Language héritée — même résolution que les autres
    /// textes UIA localisés. Jamais de levée : un peer ne
    /// lève pas sur un propriétaire hostile (repli vide).
    /// </summary>
    internal static string StatutBadge(UIElement? proprietaire, string? texteBadge, string? statutPose = null, string? uiLanguage = null, string? etiquetteForcee = null)
    {
        try
        {
            if (!string.IsNullOrEmpty(statutPose)) return statutPose;
            if (texteBadge == null) return string.Empty;
            if (texteBadge.Length == 0)
            {
                string? etiquette = etiquetteForcee
                    ?? (proprietaire as FrameworkElement)?.Language?.IetfLanguageTag;
                return StringTable.Get("Badge_Dot", "notification", uiLanguage, etiquette);
            }
            return BadgeHelper.TexteAfficheBadge(texteBadge);
        }
        catch
        {
            // Repli vide : aucun statut plutôt qu'une exception
            // vers le client UIA.
            return string.Empty;
        }
    }

    /// <summary>
    /// Lève le PropertyChanged ItemStatus quand BadgeText
    /// change : sans lui, un client UIA déjà
    /// attaché garderait l'ancien statut en cache. Ancien et
    /// nouveau statuts passent par StatutBadge (l'ItemStatus
    /// posé par l'app, prioritaire, rend le changement de
    /// badge sans effet annoncé : aucun événement). Peer
    /// obtenu par FromElement, jamais créé ici (parité
    /// Expander : matérialiser le peer à chaque changement
    /// de badge coûterait pour rien). Jamais de levée : un
    /// callback de DP ne doit pas faire échouer le SetValue
    /// du consommateur.
    /// </summary>
    internal static void LeverChangementStatutBadge(FrameworkElement hote, string? ancienTexte, string? nouveauTexte, string? uiLanguage = null)
    {
        try
        {
            string? pose = null;
            try { pose = AutomationProperties.GetItemStatus(hote); }
            catch { /* pose illisible : le badge décide */ }
            string ancien = StatutBadge(hote, ancienTexte, pose, uiLanguage);
            string nouveau = StatutBadge(hote, nouveauTexte, pose, uiLanguage);
            if (string.Equals(ancien, nouveau, StringComparison.Ordinal)) return;
            LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(hote),
                AutomationElementIdentifiers.ItemStatusProperty, ancien, nouveau);
        }
        catch
        {
            // Notification au mieux : l'état reste lisible par
            // GetItemStatusCore à la prochaine lecture.
        }
    }

    /// <summary>
    /// Lève le PropertyChanged ItemStatus quand la langue
    /// change : en mode
    /// point, le mot annoncé (« notification » /
    /// « Benachrichtigung »...) dépend de la langue — sans
    /// événement, un client UIA attaché garde l'ancien mot en
    /// cache jusqu'à sa prochaine lecture. Ancien et nouveau
    /// statuts passent par StatutBadge avec les langues
    /// d'avant/après (hors mode point, ils sont égaux et aucun
    /// événement ne part). Points d'appel : UiLanguage des
    /// trois contrôles qui en portent une (RichTextBox,
    /// ColorPicker, FilePicker) et Language héritée du
    /// RichTextBox, qui a déjà le crochet OnPropertyChanged.
    /// Les autres hôtes suivent la Language héritée sans
    /// événement, comme les noms UIA localisés (WPF ne lève
    /// aucun événement de changement de Language : la lecture
    /// au focus donne le mot juste, prouvé UIA-12). Jamais de
    /// levée, même contrat que LeverChangementStatutBadge.
    /// </summary>
    internal static void LeverChangementStatutBadgeLangue(
        FrameworkElement hote, string? texteBadge,
        string? ancienneUiLanguage, string? nouvelleUiLanguage,
        string? ancienneEtiquette = null, string? nouvelleEtiquette = null)
    {
        try
        {
            string? pose = null;
            try { pose = AutomationProperties.GetItemStatus(hote); }
            catch { /* pose illisible : le badge décide */ }
            string ancien = StatutBadge(hote, texteBadge, pose, ancienneUiLanguage, ancienneEtiquette);
            string nouveau = StatutBadge(hote, texteBadge, pose, nouvelleUiLanguage, nouvelleEtiquette);
            if (string.Equals(ancien, nouveau, StringComparison.Ordinal)) return;
            LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(hote),
                AutomationElementIdentifiers.ItemStatusProperty, ancien, nouveau);
        }
        catch
        {
            // Notification au mieux : l'état reste lisible par
            // GetItemStatusCore à la prochaine lecture.
        }
    }

    /// <summary>
    /// Levée connectée (push 259, journal local Samuel
    /// 2026-12-12 : UIA-13/14/19 + VALSTATE-03) : la
    /// levée synchrone en cascade — RaisePropertyChangedEvent
    /// appelé pendant la mutation, souvent en cascade
    /// d'autres levées — se perd dans le cœur natif avec
    /// des auditeurs réels (burst backlog 20, stalls
    /// ~4-5 s), alors que les témoins ColorPicker/
    /// FilePicker/Badge livrent par le chemin différé.
    /// Passage unique de toutes les levées PropertyChanged
    /// de la librairie, désormais TOUJOURS différé :
    /// routage direct vers PlanifierReleveeUia (levée
    /// Background coalescée par (peer, propriété), ancien
    /// d'origine gardé, nouveau le plus récent, net nul
    /// abandonné au tick — mécanisme déjà éprouvé par
    /// l'ancien repli porte fermée). Au tick, ReleverUia
    /// assure la connexion et lève une fois par entrée
    /// (exception isolée par entrée ; connexion impossible
    /// avec auditeur présent : re-planification bornée à
    /// 3 tentatives, lot 261). Aucun sondage InvalidatePeer
    /// après levée (retiré au lot 261 : jamais vu rattraper
    /// aux journaux local/CI, il doublait la file du cœur
    /// natif et l'annonce Name/ItemStatus). Aucune levée
    /// synchrone ne subsiste sur ce chemin ;
    /// PlanifierReleveeManuelleUia et
    /// RechaufferAppariementUia sont conservés sans
    /// appelant (adjuvants porte 3 retirés du chemin,
    /// pas supprimés). Peer absent (aucun client n'a
    /// navigué jusqu'ici) : rien — le premier client lira
    /// l'état courant. Jamais de levée vers le
    /// consommateur.
    /// </summary>
    internal static void LeverProprieteConnecteeUia(
        AutomationPeer? peer, AutomationProperty propriete, object? ancien, object? nouveau)
    {
        if (peer == null) return;
        try
        {
            PlanifierReleveeUia(peer, propriete, ancien, nouveau);
        }
        catch
        {
            // Notification au mieux : l'état reste lisible
            // par les lectures Core à la prochaine demande.
        }
    }

    /// <summary>
    /// Même passage pour les événements (ElementSelected,
    /// LiveRegionChanged...) : connexion assurée, levée
    /// unique, re-levée différée si la porte était fermée.
    /// differerSiPorteFermee=false (TextPattern, UIA-08 :
    /// TextChanged exactement 1, coalescence Background
    /// déjà en place côté RichTextBox) : connexion tentée
    /// puis levée directe — le repli ValidateConnected du
    /// cadre peut encore connecter, aucun report ne
    /// déplace l'événement dans une autre fenêtre de
    /// comptage.
    /// </summary>
    internal static void LeverEvenementConnecteUia(
        AutomationPeer? peer, AutomationEvents evenement, bool differerSiPorteFermee = true)
    {
        if (peer == null) return;
        try
        {
            if (AutomationPeer.ListenerExists(evenement) && AssurerConnexionUia(peer))
            {
                peer.RaiseAutomationEvent(evenement);
                return;
            }
            if (differerSiPorteFermee)
                PlanifierReleveeEvenementUia(peer, evenement);
            else
                peer.RaiseAutomationEvent(evenement);
        }
        catch
        {
            // Notification au mieux.
        }
    }

    /// <summary>
    /// Même passage pour les notifications (Toast) :
    /// connexion assurée, levée unique, re-levée différée
    /// coalescée par peer si la porte était fermée.
    /// </summary>
    internal static void LeverNotificationConnecteeUia(
        AutomationPeer? peer, GenreNotificationUia genre,
        TraitementNotificationUia traitement, string texte, string activite)
    {
#if NETFRAMEWORK || NETCOREAPP3_1
        // RaiseNotificationEvent absent en Framework/Core 3.1 : dégradation
        // assumée, le repli LiveRegionChanged de l'appelant couvre
        // l'annonce. Aucune re-levée planifiée pour rien.
        return;
#else
        if (peer == null) return;
        try
        {
            if (!Compat.NotificationEcoutee()
                || !AssurerConnexionUia(peer))
            {
                PlanifierReleveeNotificationUia(peer, genre, traitement, texte, activite);
                return;
            }
            Compat.LeverNotification(peer, genre, traitement, texte, activite);
        }
        catch
        {
            // Notification au mieux.
        }
#endif
    }

    private static readonly System.Reflection.MethodInfo? MethodeProviderFromPeerUia =
        typeof(AutomationPeer).GetMethod("ProviderFromPeer",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    // Test exact de la porte 2 : ProviderFromPeer rend le
    // fournisseur si ValidateConnected passe (son repli
    // marche des racines peut connecter au passage — c'est
    // le chemin du cadre, pas un contournement).
    // Identité de proxy stabilisée (adjuvant porte 3,
    // sources WPF : ElementProxy en cache faible côté
    // cadre) : le peer tient une référence forte à son
    // fournisseur dès la première obtention — identité
    // prouvablement stable, effet livraison à prouver au
    // journal. Éphéméron : aucune racine ajoutée au-delà
    // de la vie du peer.
    private static readonly ConditionalWeakTable<AutomationPeer, object> FournisseursStabilisesUia = new();

    private static bool FournisseurPresentUia(AutomationPeer peer)
    {
        try
        {
            object? fournisseur = MethodeProviderFromPeerUia?.Invoke(peer, new object[] { peer });
            if (fournisseur == null) return false;
            if (!FournisseursStabilisesUia.TryGetValue(peer, out _))
            {
                try { FournisseursStabilisesUia.Add(peer, fournisseur); }
                catch { /* Déjà stabilisé par un autre chemin. */ }
            }
            return true;
        }
        catch { return false; }
    }

    // Connexion d'un peer avant levée. Peer d'élément :
    // chaîne visuelle de l'ancêtre racine vers l'élément —
    // peers créés par niveau (CreatePeerForElement, le
    // client existe : ListenerExists vient d'être vrai),
    // HWND racine posé par réflexion gardée (même
    // établissement que ConnecterChaineRacine : sans
    // WM_GETOBJECT, le _hwnd racine n'existe nulle part),
    // GetChildren de haut en bas (EnsureChildren pose
    // _parent/_hwnd par niveau). Peer d'item/virtuel :
    // parent par GetParent, même escalade que
    // FournisseurConnecte. Chaque étape gardée ; faux =
    // hors arbre ou racine sans HWND (contrôle détaché) :
    // l'appelant diffère, jamais d'exception.
    private static bool AssurerConnexionUia(AutomationPeer peer)
    {
        try
        {
            if (FournisseurPresentUia(peer)) return true;
            if (peer is FrameworkElementAutomationPeer peerElement
                && peerElement.Owner is UIElement element)
            {
                var chaine = new List<UIElement>();
                DependencyObject? courant = element;
                while (courant is UIElement ui && chaine.Count < 64)
                {
                    chaine.Add(ui);
                    courant = VisualTreeHelper.GetParent(ui);
                }
                var peers = new List<AutomationPeer>();
                for (int i = chaine.Count - 1; i >= 0; i--)
                {
                    AutomationPeer? niveau = UIElementAutomationPeer.CreatePeerForElement(chaine[i]);
                    if (niveau != null) peers.Add(niveau);
                }
                if (peers.Count > 0
                    && peers[0] is FrameworkElementAutomationPeer peerRacine
                    && peerRacine.Owner is Visual visuelRacine)
                {
                    System.Windows.Interop.HwndSource? source =
                        PresentationSource.FromVisual(visuelRacine)
                            as System.Windows.Interop.HwndSource;
                    if (source != null && source.Handle != IntPtr.Zero)
                    {
                        try { ProprieteHwndPeer?.SetValue(peers[0], source.Handle); }
                        catch { /* HWND au mieux : la marche des racines reste. */ }
                    }
                }
                foreach (AutomationPeer niveau in peers)
                {
                    try { niveau.GetChildren(); }
                    catch { /* Niveau au mieux. */ }
                }
                return FournisseurPresentUia(peer);
            }
            AutomationPeer? parent = null;
            try { parent = peer.GetParent(); }
            catch { /* Parent au mieux. */ }
            if (parent != null)
            {
                ConnecterChaineRacine(parent);
                ConnecterPeer(peer, parent);
            }
            return FournisseurPresentUia(peer);
        }
        catch { return false; }
    }

    // Re-levées différées : une entrée par peer
    // (ConditionalWeakTable — un peer collecté emporte son
    // entrée, aucune racine ajoutée), coalescées par
    // propriété (ancien d'origine, nouveau le plus
    // récent), un seul tick Background par peer.
    private sealed class ReleveesEnAttenteUia
    {
        internal readonly Dictionary<AutomationProperty, (object? Ancien, object? Nouveau)> Proprietes = new();
        internal readonly Dictionary<AutomationProperty, (object? Ancien, object? Nouveau)> ReleveesManuelles = new();
        internal readonly HashSet<AutomationEvents> Evenements = new();
        internal (GenreNotificationUia Genre, TraitementNotificationUia Traitement, string Texte, string Activite)? Notification;
        internal bool Planifie;
        // Re-planifications consécutives pour connexion
        // impossible avec auditeur présent (lot 261) :
        // borné à 3 par ReplanifierEchecsConnexionUia,
        // remis à 0 après une levée réussie ou après
        // abandon au plafond (l'épisode suivant repart
        // avec son budget entier).
        internal int TentativesConnexion;
    }

    private static readonly ConditionalWeakTable<AutomationPeer, ReleveesEnAttenteUia> ReleveesUia = new();

    private static void PlanifierReleveeUia(
        AutomationPeer peer, AutomationProperty propriete, object? ancien, object? nouveau)
    {
        ReleveesEnAttenteUia attente = ReleveesUia.GetOrCreateValue(peer);
        lock (attente)
        {
            if (attente.Proprietes.TryGetValue(propriete, out (object? Ancien, object? Nouveau) existante))
                attente.Proprietes[propriete] = (existante.Ancien, nouveau);
            else
                attente.Proprietes[propriete] = (ancien, nouveau);
            PlanifierTickReleveeUia(peer, attente);
        }
    }

    // Re-levée manuelle explicite (propriétés sondées
    // seulement) : ancien/nouveau portés, jamais consommée
    // par le cache d'UpdateSubtree — une tentative de plus
    // par la porte 3, les assertions Name/ItemStatus
    // étant en >= 1. Net nul abandonné au tick.
    private static void PlanifierReleveeManuelleUia(
        AutomationPeer peer, AutomationProperty propriete, object? ancien, object? nouveau)
    {
        if (propriete != AutomationElementIdentifiers.NameProperty
            && propriete != AutomationElementIdentifiers.ItemStatusProperty) return;
        ReleveesEnAttenteUia attente = ReleveesUia.GetOrCreateValue(peer);
        lock (attente)
        {
            if (attente.ReleveesManuelles.TryGetValue(propriete, out (object? Ancien, object? Nouveau) existante))
                attente.ReleveesManuelles[propriete] = (existante.Ancien, nouveau);
            else
                attente.ReleveesManuelles[propriete] = (ancien, nouveau);
            PlanifierTickReleveeUia(peer, attente);
        }
    }

    // Réchauffement d'appariement (adjuvant porte 3,
    // probabiliste — aucune API fournisseur ne garantit
    // l'appariement, sources WPF 8.0.33) : signal
    // structurel direct au parent, gardé par
    // ListenerExists(StructureChanged), coalescé par
    // parent et par tick. Sondées seulement : jamais sur
    // les chemins chauds Value/Selection (famille
    // 50 000). Invite le client à re-marcher le
    // sous-arbre, donc à créer les proxies avant les
    // tentatives suivantes.
    private static readonly ConditionalWeakTable<AutomationPeer, object> RechauffesUia = new();

    private static void RechaufferAppariementUia(AutomationPeer peer, AutomationProperty propriete)
    {
        if (propriete != AutomationElementIdentifiers.NameProperty
            && propriete != AutomationElementIdentifiers.ItemStatusProperty) return;
        try
        {
            if (!AutomationPeer.ListenerExists(AutomationEvents.StructureChanged)) return;
            AutomationPeer? parent = null;
            try { parent = peer.GetParent(); }
            catch { /* Parent au mieux. */ }
            if (parent == null) return;
            if (RechauffesUia.TryGetValue(parent, out _)) return;
            RechauffesUia.Add(parent, new object());
            try
            {
                parent.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                    new Action(() => RechauffesUia.Remove(parent)));
            }
            catch { RechauffesUia.Remove(parent); }
            if (MethodeProviderFromPeerUia?.Invoke(parent, new object[] { parent })
                is System.Windows.Automation.Provider.IRawElementProviderSimple fournisseur)
            {
                // GetRuntimeId est interne au cadre : réflexion
                // gardée, comme ProviderFromPeer.
                int[]? runtimeId = typeof(AutomationPeer)
                    .GetMethod("GetRuntimeId",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.Invoke(parent, null) as int[];
                System.Windows.Automation.Provider.AutomationInteropProvider.RaiseStructureChangedEvent(
                    fournisseur,
                    new System.Windows.Automation.StructureChangedEventArgs(
                        System.Windows.Automation.StructureChangeType.ChildrenInvalidated,
                        runtimeId ?? Array.Empty<int>()));
            }
        }
        catch
        {
            // Réchauffement au mieux : la levée suit quand même.
        }
    }

    private static void PlanifierReleveeEvenementUia(AutomationPeer peer, AutomationEvents evenement)
    {
        ReleveesEnAttenteUia attente = ReleveesUia.GetOrCreateValue(peer);
        lock (attente)
        {
            attente.Evenements.Add(evenement);
            PlanifierTickReleveeUia(peer, attente);
        }
    }

    private static void PlanifierReleveeNotificationUia(
        AutomationPeer peer, GenreNotificationUia genre,
        TraitementNotificationUia traitement, string texte, string activite)
    {
        ReleveesEnAttenteUia attente = ReleveesUia.GetOrCreateValue(peer);
        lock (attente)
        {
            attente.Notification = (genre, traitement, texte, activite);
            PlanifierTickReleveeUia(peer, attente);
        }
    }

    private static void PlanifierTickReleveeUia(AutomationPeer peer, ReleveesEnAttenteUia attente)
    {
        if (attente.Planifie) return;
        attente.Planifie = true;
        try
        {
            peer.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                new Action(() => ReleverUia(peer)));
        }
        catch { attente.Planifie = false; /* Dispatcher en arrêt : re-levée abandonnée. */ }
    }

    // Tick de re-levée. Trois échecs transitoires sont
    // re-planifiés, bornés à 3 tentatives par peer :
    // connexion impossible au tick (reparentage
    // transitoire, lot 261), ListenerExists faux au tick
    // (dernier auditeur parti entre mutation et tick, un
    // client qui s'abonne juste après doit recevoir
    // l'événement) et exception à la levée (peer
    // déconnecté entre Connecte() et la levée, valeur
    // hostile) — lot 262, rapport anomalies UIA §4 : ces
    // deux derniers abandons silencieux subsistaient.
    // Sans auditeur durable, la re-planification
    // s'épuise en 3 ticks Background puis abandonne (le
    // client lira l'état courant à sa première lecture) :
    // au plus 3 ticks par épisode, aucune racine ajoutée.
    // Exception isolée par entrée : une valeur hostile
    // (Equals ou levée qui jette) ne tue plus les entrées
    // suivantes du même tick. Tick toujours Background,
    // aucun événement ajouté quand tout va bien : retry
    // seulement sur échec, jamais de double levée après
    // succès, comptes exacts inchangés en régime sain.
    private static void ReleverUia(AutomationPeer peer)
    {
        if (!ReleveesUia.TryGetValue(peer, out ReleveesEnAttenteUia? attente) || attente == null) return;
        List<KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)>> proprietes;
        List<KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)>> releveesManuelles;
        List<AutomationEvents> evenements;
        (GenreNotificationUia Genre, TraitementNotificationUia Traitement, string Texte, string Activite)? notification;
        lock (attente)
        {
            proprietes = new List<KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)>>(attente.Proprietes);
            attente.Proprietes.Clear();
            releveesManuelles = new List<KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)>>(attente.ReleveesManuelles);
            attente.ReleveesManuelles.Clear();
            evenements = new List<AutomationEvents>(attente.Evenements);
            attente.Evenements.Clear();
            notification = attente.Notification;
            attente.Notification = null;
            attente.Planifie = false;
        }
        var proprietesEchecConnexion =
            new List<KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)>>();
        var manuellesEchecConnexion =
            new List<KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)>>();
        var evenementsEchecConnexion = new List<AutomationEvents>();
        (GenreNotificationUia Genre, TraitementNotificationUia Traitement, string Texte, string Activite)? notificationEchecConnexion = null;
        bool leveeReussie = false;
        try
        {
            bool connecte = false;
            bool connexionTentee = false;
            bool Connecte()
            {
                if (!connexionTentee) { connecte = AssurerConnexionUia(peer); connexionTentee = true; }
                return connecte;
            }
            foreach (KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)> entree in proprietes)
            {
                try
                {
                    if (Equals(entree.Value.Ancien, entree.Value.Nouveau)) continue;
                    if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged))
                    { proprietesEchecConnexion.Add(entree); continue; }
                    if (!Connecte()) { proprietesEchecConnexion.Add(entree); continue; }
                    peer.RaisePropertyChangedEvent(entree.Key, entree.Value.Ancien, entree.Value.Nouveau);
                    leveeReussie = true;
                }
                catch { proprietesEchecConnexion.Add(entree); /* Retry borné, comme la connexion ; les suivantes partent quand même. */ }
            }
            foreach (KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)> entree in releveesManuelles)
            {
                try
                {
                    if (Equals(entree.Value.Ancien, entree.Value.Nouveau)) continue;
                    if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged))
                    { manuellesEchecConnexion.Add(entree); continue; }
                    if (!Connecte()) { manuellesEchecConnexion.Add(entree); continue; }
                    peer.RaisePropertyChangedEvent(entree.Key, entree.Value.Ancien, entree.Value.Nouveau);
                    leveeReussie = true;
                }
                catch { manuellesEchecConnexion.Add(entree); /* Retry borné, comme la connexion ; les suivantes partent quand même. */ }
            }
            foreach (AutomationEvents evenement in evenements)
            {
                try
                {
                    if (!AutomationPeer.ListenerExists(evenement))
                    { evenementsEchecConnexion.Add(evenement); continue; }
                    if (!Connecte()) { evenementsEchecConnexion.Add(evenement); continue; }
                    peer.RaiseAutomationEvent(evenement);
                    leveeReussie = true;
                }
                catch { evenementsEchecConnexion.Add(evenement); /* Retry borné, comme la connexion ; les suivantes partent quand même. */ }
            }
            if (notification != null)
            {
                try
                {
                    if (!Compat.NotificationEcoutee())
                    {
                        notificationEchecConnexion = notification;
                    }
                    else if (!Connecte())
                    {
                        notificationEchecConnexion = notification;
                    }
                    else
                    {
                        Compat.LeverNotification(peer, notification.Value.Genre,
                            notification.Value.Traitement, notification.Value.Texte, notification.Value.Activite);
                        leveeReussie = true;
                    }
                }
                catch { notificationEchecConnexion = notification; /* Retry borné, comme la connexion. */ }
            }
        }
        catch
        {
            // Re-levée au mieux : aucune exception vers le
            // Dispatcher pour une notification.
        }
        ReplanifierEchecsConnexionUia(peer, attente,
            proprietesEchecConnexion, manuellesEchecConnexion,
            evenementsEchecConnexion, notificationEchecConnexion,
            leveeReussie);
    }

    // Re-planification bornée des entrées dont la levée a
    // échoué au tick : connexion impossible (lot 261),
    // ListenerExists faux ou exception à la levée
    // (lot 262, mêmes listes, même borne). Fusion comme PlanifierReleveeUia
    // (ancien d'origine, nouveau le plus récent) : une
    // entrée plus récente arrivée pendant le tick garde
    // son Nouveau, l'ancien d'origine de l'entrée en échec
    // est conservé ; une notification plus récente en
    // attente n'est jamais écrasée par l'ancienne. Au
    // plafond (3), abandon et compteur remis à 0 : un peer
    // jamais connectable n'entretient pas le Dispatcher
    // (au plus 3 ticks Background supplémentaires par
    // épisode, aucune racine ajoutée — l'entrée vit dans
    // la ConditionalWeakTable existante). Levée réussie :
    // compteur remis à 0, l'épisode suivant repart entier.
    private static void ReplanifierEchecsConnexionUia(
        AutomationPeer peer, ReleveesEnAttenteUia attente,
        List<KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)>> proprietes,
        List<KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)>> releveesManuelles,
        List<AutomationEvents> evenements,
        (GenreNotificationUia Genre, TraitementNotificationUia Traitement, string Texte, string Activite)? notification,
        bool leveeReussie)
    {
        try
        {
            lock (attente)
            {
                if (leveeReussie) attente.TentativesConnexion = 0;
                if (proprietes.Count == 0 && releveesManuelles.Count == 0
                    && evenements.Count == 0 && notification == null)
                {
                    // Tick sans échec (levée réussie, net
                    // nul) :
                    // épisode clos, budget entier pour le
                    // suivant.
                    attente.TentativesConnexion = 0;
                    return;
                }
                if (attente.TentativesConnexion >= 3)
                {
                    attente.TentativesConnexion = 0;
                    return;
                }
                attente.TentativesConnexion++;
                foreach (KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)> entree in proprietes)
                {
                    if (attente.Proprietes.TryGetValue(entree.Key, out (object? Ancien, object? Nouveau) existante))
                        attente.Proprietes[entree.Key] = (entree.Value.Ancien, existante.Nouveau);
                    else
                        attente.Proprietes[entree.Key] = entree.Value;
                }
                foreach (KeyValuePair<AutomationProperty, (object? Ancien, object? Nouveau)> entree in releveesManuelles)
                {
                    if (attente.ReleveesManuelles.TryGetValue(entree.Key, out (object? Ancien, object? Nouveau) existante))
                        attente.ReleveesManuelles[entree.Key] = (entree.Value.Ancien, existante.Nouveau);
                    else
                        attente.ReleveesManuelles[entree.Key] = entree.Value;
                }
                foreach (AutomationEvents evenement in evenements)
                    attente.Evenements.Add(evenement);
                if (notification != null && attente.Notification == null)
                    attente.Notification = notification;
                PlanifierTickReleveeUia(peer, attente);
            }
        }
        catch
        {
            // Re-planification au mieux : aucune exception
            // vers le Dispatcher pour une notification.
        }
    }

    /// <summary>
    /// IsRequiredForForm de repli d'un item : celui posé
    /// sur son conteneur réalisé, sinon faux (même racine
    /// GetWrapper que StatutConteneurGarde).
    /// </summary>
    internal static bool RequisFormulaireConteneurGarde(ItemsControl controle, object? item)
    {
        try
        {
            if (ConteneurParBalayage(controle, item) is UIElement conteneur)
                return AutomationProperties.GetIsRequiredForForm(conteneur);
        }
        catch
        {
            // Repli faux ci-dessous.
        }
        return false;
    }

    /// <summary>
    /// IsContentElement de repli d'un item : celui posé
    /// sur son conteneur réalisé, sinon vrai — le repli
    /// de la base quand il n'y a pas de wrapper
    /// (ItemAutomationPeer.IsContentElementCore rend vrai
    /// sans wrapper ; même racine GetWrapper).
    /// </summary>
    internal static bool ContenuConteneurGarde(ItemsControl controle, object? item)
    {
        // Pas d'AutomationProperties.IsContentElement en
        // WPF : la valeur vit dans le peer du conteneur
        // (le wrapper de la base) — peer créé et lu sous
        // garde, repli vrai sans conteneur lisible.
        try
        {
            if (ConteneurParBalayage(controle, item) is UIElement conteneur
                && UIElementAutomationPeer.CreatePeerForElement(conteneur) is AutomationPeer peer)
                return peer.IsContentElement();
        }
        catch
        {
            // Repli vrai ci-dessous.
        }
        return true;
    }

    /// <summary>
    /// IsControlElement de repli d'un item : celui posé
    /// sur son conteneur réalisé, sinon vrai (même repli
    /// sans wrapper que ContenuConteneurGarde).
    /// </summary>
    internal static bool ControleConteneurGarde(ItemsControl controle, object? item)
    {
        // Même lecture par le peer du conteneur que
        // ContenuConteneurGarde (pas d'AP IsControlElement).
        try
        {
            if (ConteneurParBalayage(controle, item) is UIElement conteneur
                && UIElementAutomationPeer.CreatePeerForElement(conteneur) is AutomationPeer peer)
                return peer.IsControlElement();
        }
        catch
        {
            // Repli vrai ci-dessous.
        }
        return true;
    }

    // Lectures « hostile d'abord » : après neutralisation du
    // wrapper (NeutraliserWrapperHostile), les cores de base
    // d'ItemAutomationPeer répondent depuis un parent inerte
    // (rectangle vide, SizeOfSet 0, enfants vides) SANS lever —
    // le repli « seulement si la base lève » ne se déclenche
    // plus. Ces lectures par conteneur réalisé servent les cores
    // des peers d'items quand ItemEqualsHostile est vrai.
    private static AutomationPeer? PeerConteneurGarde(ItemsControl controle, object? item)
    {
        try
        {
            if (ConteneurParBalayage(controle, item) is UIElement conteneur)
                return UIElementAutomationPeer.CreatePeerForElement(conteneur);
        }
        catch { /* Repli null ci-dessous. */ }
        return null;
    }

    /// <summary>BoundingRectangle de repli d'un item hostile : celui de son conteneur réalisé, sinon vide.</summary>
    internal static Rect RectangleConteneurGarde(ItemsControl controle, object? item)
    {
        try { return PeerConteneurGarde(controle, item)?.GetBoundingRectangle() ?? Rect.Empty; }
        catch { return Rect.Empty; }
    }

    /// <summary>ClickablePoint de repli d'un item hostile : celui de son conteneur réalisé, sinon NaN.</summary>
    internal static Point PointCliquableConteneurGarde(ItemsControl controle, object? item)
    {
        try { return PeerConteneurGarde(controle, item)?.GetClickablePoint() ?? new Point(double.NaN, double.NaN); }
        catch { return new Point(double.NaN, double.NaN); }
    }

    /// <summary>IsOffscreen de repli d'un item hostile : celui de son conteneur réalisé, sinon vrai.</summary>
    internal static bool HorsEcranConteneurGarde(ItemsControl controle, object? item)
    {
        try { return PeerConteneurGarde(controle, item)?.IsOffscreen() ?? true; }
        catch { return true; }
    }

    /// <summary>HasKeyboardFocus de repli d'un item hostile : le focus clavier de son conteneur réalisé.</summary>
    internal static bool FocusClavierConteneurGarde(ItemsControl controle, object? item)
    {
        try
        {
            return ConteneurParBalayage(controle, item) is UIElement conteneur
                && conteneur.IsKeyboardFocused;
        }
        catch { return false; }
    }

    /// <summary>IsKeyboardFocusable de repli d'un item hostile : celui de son conteneur réalisé, sinon faux.</summary>
    internal static bool FocusableClavierConteneurGarde(ItemsControl controle, object? item)
    {
        try { return PeerConteneurGarde(controle, item)?.IsKeyboardFocusable() ?? false; }
        catch { return false; }
    }

    /// <summary>IsEnabled de repli d'un item hostile : celui de son conteneur réalisé, sinon celui du contrôle.</summary>
    internal static bool ActiveConteneurGarde(ItemsControl controle, object? item)
    {
        try
        {
            AutomationPeer? peer = PeerConteneurGarde(controle, item);
            if (peer != null) return peer.IsEnabled();
            return controle.IsEnabled;
        }
        catch { return false; }
    }

    /// <summary>Orientation de repli d'un item hostile : celle de son conteneur réalisé, sinon None.</summary>
    internal static AutomationOrientation OrientationConteneurGarde(ItemsControl controle, object? item)
    {
        try { return PeerConteneurGarde(controle, item)?.GetOrientation() ?? AutomationOrientation.None; }
        catch { return AutomationOrientation.None; }
    }

    /// <summary>AcceleratorKey de repli d'un item hostile : celui posé sur son conteneur réalisé, sinon vide.</summary>
    internal static string AccelerateurConteneurGarde(ItemsControl controle, object? item)
    {
        try
        {
            if (ConteneurParBalayage(controle, item) is UIElement conteneur)
                return AutomationProperties.GetAcceleratorKey(conteneur) ?? string.Empty;
        }
        catch { /* Repli vide ci-dessous. */ }
        return string.Empty;
    }

    /// <summary>AccessKey de repli d'un item hostile : celui posé sur son conteneur réalisé, sinon la touche du premier AccessText du conteneur (parité sonde AccessKeyPressed de la base), sinon vide.</summary>
    internal static string CleAccesConteneurGarde(ItemsControl controle, object? item)
    {
        try
        {
            if (ConteneurParBalayage(controle, item) is UIElement conteneur)
            {
                string? pose = AutomationProperties.GetAccessKey(conteneur);
                if (!string.IsNullOrEmpty(pose)) return pose;
                return CleAccesTexteVisuel(conteneur, 0, new int[1]) ?? string.Empty;
            }
        }
        catch { /* Repli vide ci-dessous. */ }
        return string.Empty;
    }

    private static string? CleAccesTexteVisuel(DependencyObject noeud, int profondeur, int[] budget)
    {
        if (profondeur > 12 || ++budget[0] > 512) return null;
        if (noeud is AccessText acces)
        {
            try { return CleMnemoniqueAcces(acces.Text); }
            catch { return null; }
        }
        int enfants = 0;
        try { enfants = VisualTreeHelper.GetChildrenCount(noeud); }
        catch { return null; }
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject? enfant = null;
            try { enfant = VisualTreeHelper.GetChild(noeud, i); }
            catch { /* Enfant illisible : on continue. */ }
            if (enfant == null) continue;
            string? cle = CleAccesTexteVisuel(enfant, profondeur + 1, budget);
            if (cle != null) return cle;
        }
        return null;
    }

    /// <summary>Motif de repli d'un item hostile : celui de son conteneur réalisé, sinon null.</summary>
    internal static object? MotifConteneurGarde(ItemsControl controle, object? item, PatternInterface motif)
    {
        try { return PeerConteneurGarde(controle, item)?.GetPattern(motif); }
        catch { return null; }
    }

    /// <summary>
    /// IsSelected de repli complet : conteneur réalisé, index
    /// sélectionné du Selector, puis balayage de référence de
    /// SelectedItems (l'énumération du stockage natif ne
    /// compare pas les items). Couvre l'item sélectionné mais
    /// virtualisé, que le seul conteneur manquait.
    /// </summary>
    internal static bool EstSelectionneGarde(ItemsControl controle, object? item)
    {
        try
        {
            if (EstSelectionneConteneur(controle, item)) return true;
            if (controle is Selector selecteur)
            {
                int index = IndexReferenceItem(controle, item);
                if (index >= 0 && IndexSelectionneGarde(selecteur) == index) return true;
                // SelectedItems public : ListBox (la sélection
                // multiple vit là ; les autres Selector sont
                // mono-sélection, l'index ci-dessus suffit).
                if (controle is ListBox liste)
                {
                    try
                    {
                        foreach (object? candidat in liste.SelectedItems)
                            if (ReferenceEquals(candidat, item)) return true;
                    }
                    catch { /* Énumération hostile : le repli index ci-dessus tient. */ }
                }
            }
            return false;
        }
        catch { return false; }
    }

    private static int IndexSelectionneGarde(Selector selecteur)
    {
        try { return selecteur.SelectedIndex; }
        catch { return -1; }
    }

    /// <summary>
    /// Sélection UIA par index d'un item Equals-hostile
    /// (VAL-63/UIA-11) : le Select de base passe par
    /// ItemInfoFromItem → ContainerFromItem (Equals) et par
    /// SelectionChange.End (Object.Equals sur SelectedValue) —
    /// la sonde refusait l'item hostile (ElementNotAvailable)
    /// alors que la sélection par index est possible sans
    /// aucun appel consommateur : SelectedIndex (chemin
    /// ItemInfoFromIndex du Selector natif) pour Select, pose
    /// IsSelected du conteneur réalisé pour Add/Remove.
    /// mode : 0 = Select, 1 = AddToSelection,
    /// 2 = RemoveFromSelection. Vrai si l'état demandé est
    /// atteint (vérifié par EstSelectionneGarde, jamais par
    /// le stockage natif de sélection).
    /// </summary>
    internal static bool SelectionnerItemParIndex(ItemsControl controle, object? item, int mode)
    {
        try
        {
            int index = IndexReferenceItem(controle, item);
            if (index < 0) return false;
            // FUZZ-03 : la pose SelectedIndex/SetIsSelected
            // ci-dessous déclenche le End natif (Equals
            // hostile). Sur nos Selector gardés, le
            // contournement par index remplace le natif.
            if (controle is ListBoxCustom or TabControlCustom
                && controle is Selector selecteurGarde
                && SelectionSelectorGarde.EstImplique(selecteurGarde, item, item))
            {
                if (mode == 0)
                    SelectionSelectorGarde.AppliquerSelection(
                        selecteurGarde, new List<object?> { item }, propager: false);
                else if (mode == 1)
                    SelectionSelectorGarde.AjouterSelection(selecteurGarde, item);
                else
                    SelectionSelectorGarde.RetirerSelection(selecteurGarde, item);
                return EstSelectionneGarde(controle, item) == (mode != 2);
            }
            if (mode == 0)
            {
                if (controle is not Selector selecteur) return false;
                try { selecteur.SelectedIndex = index; }
                catch { /* End natif hostile : état vérifié ci-dessous. */ }
                return EstSelectionneGarde(controle, item);
            }
            if (!RealiserItemParIndex(controle, item)) return false;
            if (ConteneurParBalayage(controle, item) is not DependencyObject conteneur) return false;
            try { Selector.SetIsSelected(conteneur, mode == 1); }
            catch { /* État vérifié ci-dessous. */ }
            return EstSelectionneGarde(controle, item) == (mode == 1);
        }
        catch { return false; }
    }

    /// <summary>
    /// IsSelected de repli : le DP IsSelected du conteneur
    /// réalisé (Selector.GetIsSelected), sans passer par le
    /// stockage de sélection qui compare les items. Faux si
    /// le conteneur n'est pas réalisé.
    /// </summary>
    internal static bool EstSelectionneConteneur(ItemsControl controle, object? item)
    {
        try
        {
            DependencyObject? conteneur = ConteneurParBalayage(controle, item);
            return conteneur != null && Selector.GetIsSelected(conteneur);
        }
        catch { return false; }
    }

    /// <summary>
    /// Enfants UIA de repli d'un item : marche visuelle
    /// gardée de son conteneur réalisé ; liste vide si le
    /// conteneur n'est pas réalisé.
    /// </summary>
    internal static List<AutomationPeer> EnfantsConteneurGardes(ItemsControl controle, object? item)
    {
        try
        {
            if (ConteneurParBalayage(controle, item) is DependencyObject conteneur)
                return CollecterPeersVisuels(conteneur);
        }
        catch
        {
            // Repli vide ci-dessous.
        }
        return new List<AutomationPeer>();
    }

    /// <summary>
    /// Focus d'ouverture de Popup différé (renfort round 5,
    /// PERSO-09 / HORM-09 / UIA-07) : le ComboBox natif
    /// diffère le focus de l'item après l'ouverture
    /// (BeginInvoke Send, garde IsItemsHostVisible) — un
    /// Focus() synchrone dans Popup.Opened part avant que
    /// la fenêtre Popup soit active et échoue en silence
    /// quand la fenêtre hôte n'est pas au premier plan
    /// (KeyboardDevice.TryChangeFocus annule le changement
    /// si AcquireFocus échoue : le focus retombe à null et
    /// Échap ne ferme plus rien). Même patron ici, avec un
    /// réessai unique à priorité Background si le premier
    /// Focus() rend faux et que la Popup est toujours
    /// ouverte (fenêtre d'établissement, comme TXT-14).
    /// </summary>
    internal static void FocaliserPopupDiffere(
        Dispatcher dispatcher, Func<UIElement?> cible, Func<bool> popupOuverte)
    {
        dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() =>
        {
            UIElement? element = null;
            try { element = cible(); } catch { }
            if (element == null || !popupOuverte()) return;
            bool ok = false;
            try { ok = element.Focus(); } catch { }
            if (!ok && popupOuverte())
            {
                dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                {
                    try
                    {
                        if (popupOuverte()) cible()?.Focus();
                    }
                    catch { }
                }));
            }
        }));
    }

    /// <summary>
    /// Enfants d'items construits par index (renfort round 5,
    /// UIA-11/15 + TPL-05) : le GetChildrenCore de base rend
    /// une liste NON null mais incomplète quand un item
    /// hostile casse son chemin (stockage haché, wrapper,
    /// layout avorté) — l'ancien repli « seulement si la base
    /// lève ou rend null » ne se déclenchait jamais et
    /// l'item sain réalisé disparaissait des enfants UIA.
    /// Construction déterministe : items réalisés (conteneur
    /// par index, aucune comparaison d'items) + peers déjà
    /// créés par référence (un peer virtuel déjà remis à un
    /// client UIA reste dans l'arbre) ; sans virtualisation,
    /// tous les items. Le groupement garde le chemin de
    /// base (rend null ici, l'appelant retombe dessus).
    /// </summary>
    // Enfants d'un ItemsControl virtualisé (UIA-11/15,
    // run 87032df) : parité native — seuls les items dont
    // le conteneur est réalisé entrent dans les enfants
    // (ItemsControlAutomationPeer.GetChildrenCore itère
    // itemHost.Children, sources WPF). L'ancienne
    // inclusion des peers virtualisés déjà créés
    // (FindItemByProperty) divergeait deux fois : le cache
    // d'enfants calculé avant la création du peer le
    // rendait absent (UIA-15) et IsItemInAutomationTree
    // faux faisait lever ElementNotAvailable sur les
    // lectures wrapper (UIA-11) ; et UpdateSubtree
    // marchait sur le peer hostile virtualisé —
    // AncestorsInvalid=false -> GetWrapperPeer ->
    // ContainerFromItem -> Equals consommateur (exception
    // Dispatcher, FUZZ-03). Un item virtualisé reste
    // atteignable par ItemContainer.FindItemByProperty et
    // VirtualizedItem.Realize (réalisation gardée par
    // index, RealiserItemParIndex) ; réalisé, son peer
    // rejoint les enfants au prochain GetChildrenCore,
    // comme le natif.
    internal static List<AutomationPeer>? EnfantsItemsGardes(
        ItemsControl controle,
        Func<object, AutomationPeer?> trouverPeer)
    {
        try
        {
            // GroupDescriptions null = aucun groupement
            // (VueSure, it.8) : sans garde, le catch
            // rendait null et les enfants UIA retombaient
            // sur le chemin natif non gardé.
            if ((controle.Items.GroupDescriptions?.Count ?? 0) > 0) return null;
        }
        catch { return null; }
        var enfants = new List<AutomationPeer>();
        var vus = new HashSet<AutomationPeer>();
        int compte;
        try { compte = controle.Items.Count; }
        catch { return enfants; }
        bool virtualise = VirtualizingPanel.GetIsVirtualizing(controle);
        for (int i = 0; i < compte; i++)
        {
            object? item;
            try { item = controle.Items[i]; }
            catch { continue; }
            if (item == null) continue;
            try
            {
                if (virtualise
                    && controle.ItemContainerGenerator.ContainerFromIndex(i) == null)
                    continue;
                AutomationPeer? peer = trouverPeer(item);
                if (peer != null && vus.Add(peer)) enfants.Add(peer);
            }
            catch
            {
                // Item hostile écarté sans casser la liste.
            }
        }
        return enfants;
    }

    /// <summary>
    /// FindItemByProperty gardé (miroir de
    /// ItemsControlAutomationPeer.FindItemByProperty des
    /// sources WPF, boucle refaite par index) : mêmes
    /// propriétés prises en charge (Name, AutomationId,
    /// ControlType, IsSelected via le motif SelectionItem),
    /// mêmes sémantiques (propertyId 0 = premier item après
    /// startAfter, doublons égaux sautés comme la base),
    /// mais chaque lecture est gardée item par item — la
    /// base appelle FindOrCreateItemAutomationPeer et
    /// items.IndexOf hors garde, et retombe sur la valeur
    /// périmée de l'item précédent quand
    /// GetSupportedPropertyValue lève autre chose que
    /// ElementNotAvailable.
    /// </summary>
    // Connexion d'un peer d'item créé hors stockage natif,
    // comme la base : FindOrCreateItemAutomationPeer appelle
    // peer.TrySetParentInfo(this), qui pose _hwnd et _parent
    // (AutomationPeer.TrySetParentInfo, sources WPF).
    // Sans elle, ProviderFromPeer -> ElementProxy.StaticWrap
    // -> ValidateConnected rend null tant que le cache
    // d'enfants ne contient pas le peer — FindItemByProperty
    // ne trouvait jamais l'item hostile non réalisé
    // (UIA-11/15). TrySetParentInfo est interne à
    // PresentationFramework : réflexion gardée, repli silencieux
    // (le ResetChildrenCache de ChercherItemGarde connecte
    // alors par l'arbre, comme ValidateConnected le prévoit).
    private static readonly System.Reflection.MethodInfo? MethodeTrySetParentInfo =
        typeof(AutomationPeer).GetMethod("TrySetParentInfo",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    internal static void ConnecterPeerItem(ItemAutomationPeer peer, AutomationPeer parent)
    {
        try { MethodeTrySetParentInfo?.Invoke(peer, new object[] { parent }); }
        catch { /* Connexion au mieux : l'arbre connectera via GetChildren. */ }
    }

    // Connexion d'un peer quelconque (segment, item virtuel
    // ComboBox) : même TrySetParentInfo que ConnecterPeerItem
    // (UIA-06 : ProviderFromPeer rend null tant que _parent/
    // _hwnd ne sont pas posés — ValidateConnected, sources
    // WPF). Sans effet si le parent n'a pas encore de HWND
    // (TrySetParentInfo rend faux, sources WPF).
    internal static void ConnecterPeer(AutomationPeer peer, AutomationPeer parent)
    {
        if (ReferenceEquals(peer, parent)) return;
        try { MethodeTrySetParentInfo?.Invoke(peer, new object[] { parent }); }
        catch { /* Connexion au mieux : l'arbre connectera via GetChildren. */ }
    }

    /// <summary>
    /// Fournisseur connecté (UIA-06/11/15) : ProviderFromPeer
    /// rend null tant que le peer n'est pas connecté à l'arbre
    /// d'automatisation (ElementProxy.StaticWrap ->
    /// ValidateConnected : _parent/_hwnd posés, ou peer trouvé
    /// par la marche des racines via GetChildren). Un client
    /// qui lit GetSelection ou FindItemByProperty avant toute
    /// navigation d'arbre recevait [null] (Segmented, crash
    /// UIA-06), une sélection vide (UIA-11) ou « introuvable »
    /// (UIA-15, item virtualisé hors cache d'enfants).
    /// Connexion en escalade, chaque étape gardée :
    /// fournisseur direct, TrySetParentInfo, connexion du
    /// parent (la marche des racines de ValidateConnected
    /// pose _parent/_hwnd sur toute la chaîne), réinitialisation
    /// des enfants du parent (ResetChildrenCache/GetChildren :
    /// EnsureChildren pose _parent/_hwnd et peuple le cache
    /// que la marche lit), dernier TrySetParentInfo. Null
    /// seulement si le peer reste hors arbre (contrôle
    /// détaché) : l'appelant rend alors une sélection vide
    /// ou ElementNotAvailable, jamais [null].
    /// </summary>
    internal static IRawElementProviderSimple? FournisseurConnecte(
        AutomationPeer peer,
        AutomationPeer parent,
        Func<AutomationPeer, IRawElementProviderSimple> fournisseur,
        Action? reinitialiserEnfants = null)
    {
        // Connecter AVANT de garder (L4B-04) : le premier
        // FournisseurGarde sur un peer non connecté
        // déclenchait la marche des racines de
        // ValidateConnected (GetChildrenCore re-matérialise
        // les n peers d'items) à chaque pose de sélection
        // sous auditeurs. TrySetParentInfo réussit dès que
        // le parent est connecté ; l'escalade ci-dessous ne
        // sert plus que si la connexion directe échoue.
        ConnecterPeer(peer, parent);
        IRawElementProviderSimple? resultat = FournisseurGarde(peer, fournisseur);
        if (resultat != null) return resultat;
        // Parent pas encore connecté (HWND absent) : son
        // propre fournisseur force la marche des racines,
        // qui connecte la chaîne d'ancêtres.
        _ = FournisseurGarde(parent, fournisseur);
        ConnecterPeer(peer, parent);
        resultat = FournisseurGarde(peer, fournisseur);
        if (resultat != null) return resultat;
        if (reinitialiserEnfants != null)
        {
            try { reinitialiserEnfants(); }
            catch { /* Réinitialisation au mieux. */ }
            ConnecterPeer(peer, parent);
            resultat = FournisseurGarde(peer, fournisseur);
            if (resultat != null) return resultat;
        }
        // Racine HWND : en processus, aucun client UIA n'a interrogé
        // le HWND (pas de WM_GETOBJECT, donc pas de
        // GenericRootAutomationPeer) et la liste des racines de
        // ValidateConnected (AutomationEvents) est vide au repos —
        // fireAutomationEvents la vide à chaque passe de layout
        // (LayoutManager, sources WPF). Le _hwnd racine n'existe
        // alors nulle part : TrySetParentInfo rend faux sur toute la
        // chaîne et ProviderFromPeer rend null. Un vrai client
        // connecte la racine par GenericRootAutomationPeer (Hwnd =
        // handle de la PresentationSource, enfants connectés par
        // EnsureChildren) : même établissement ici, par réflexion
        // gardée sur le setter interne Hwnd, puis GetChildren de
        // haut en bas (EnsureChildren pose _parent/_hwnd/_index sur
        // chaque niveau).
        ConnecterChaineRacine(parent);
        ConnecterPeer(peer, parent);
        resultat = FournisseurGarde(peer, fournisseur);
        return resultat;
    }

    private static readonly System.Reflection.PropertyInfo? ProprieteHwndPeer =
        typeof(AutomationPeer).GetProperty("Hwnd",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    // Établit le HWND racine et connecte la chaîne d'ancêtres
    // du parent (voir FournisseurConnecte). Gardé de bout en
    // bout : un échec laisse le comportement précédent
    // (fournisseur null, sélection vide ou
    // ElementNotAvailable chez l'appelant).
    private static void ConnecterChaineRacine(AutomationPeer parent)
    {
        try
        {
            var chaine = new List<AutomationPeer> { parent };
            AutomationPeer? courant = parent;
            while (courant != null && chaine.Count < 64)
            {
                AutomationPeer? dessus;
                try { dessus = courant.GetParent(); }
                catch { break; }
                if (dessus == null || chaine.Contains(dessus)) break;
                chaine.Add(dessus);
                courant = dessus;
            }
            AutomationPeer racine = chaine[chaine.Count - 1];
            if (racine is FrameworkElementAutomationPeer peerRacine
                && peerRacine.Owner is System.Windows.Media.Visual visuel)
            {
                System.Windows.Interop.HwndSource? source =
                    System.Windows.PresentationSource.FromVisual(visuel)
                        as System.Windows.Interop.HwndSource;
                if (source != null && source.Handle != IntPtr.Zero)
                {
                    try { ProprieteHwndPeer?.SetValue(racine, source.Handle); }
                    catch { /* HWND au mieux : la marche des racines reste. */ }
                }
            }
            for (int i = chaine.Count - 1; i >= 0; i--)
            {
                try { chaine[i].GetChildren(); }
                catch { /* Niveau au mieux : TrySetParentInfo suit. */ }
            }
        }
        catch { /* Connexion au mieux. */ }
    }

    // Neutralisation des stockages natifs de peers d'items
    // (UIA-11/15 round 2, run 0f2d321) : ItemPeersStorage
    // (ItemsControlAutomationPeer, sources WPF) hache les
    // items dès le premier item stocké (WeakObjectHashtable
    // -> obj.GetHashCode(), EqualityWeakReference appelle
    // o.GetHashCode() à la construction). Le correctif de
    // connexion (TrySetParentInfo + ResetChildrenCache) a
    // fait avancer le chemin client jusqu'à
    // ElementProxy.StaticWrap -> AddToParentProxyWeakRefCache
    // -> AddProxyToWeakRefStorage -> WeakRefElementProxyStorage
    // [item] : un GetHashCode hostile levait
    // InvalidOperationException vers le client UIA
    // (crash UIA-11/15), y compris depuis les appels
    // internes de la base (UpdateChildrenInternal ->
    // ProviderFromPeerNoDelegation). Aucun chemin UIA ne
    // doit exécuter du code consommateur : les stockages
    // natifs de nos peers passent en identité de référence
    // (comparateur remplacé par réflexion gardée — les
    // types sont internes à PresentationFramework), et le
    // proxy d'un item hostile est pré-inséré par identité
    // pour que l'ajout natif ne repasse jamais par
    // SetWeak (dont le wrapper hache l'item). Déviation
    // assumée : deux items égaux mais distincts ont des
    // peers distincts (notre cache par référence le fait
    // déjà) au lieu du peer partagé natif.
    private sealed class ComparateurIdentiteFaible : System.Collections.IEqualityComparer
    {
        public new bool Equals(object? x, object? y)
            => ReferenceEquals(Deballer(x), Deballer(y));

        public int GetHashCode(object obj)
        {
            object? cible = Deballer(obj);
            return RuntimeHelpers.GetHashCode(cible ?? obj);
        }

        private static object? Deballer(object? o)
        {
            if (o == null) return null;
            Type type = o.GetType();
            if (type.Name != "EqualityWeakReference") return o;
            try
            {
                System.Reflection.PropertyInfo? cible = type.GetProperty("Target",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                return cible?.GetValue(o) ?? o;
            }
            catch { return o; }
        }
    }

    private static readonly ComparateurIdentiteFaible ComparateurIdentite = new();

    // Cache des FieldInfo résolus (Lent 146, P3) : les
    // chemins stockages UIA appelaient GetField à chaque
    // accès (~600 lookups/lot cache-churn). Même résolution
    // (DeclaredOnly en remontant la hiérarchie), résultat
    // mémoïsé par (type, nom) — les types du cadre ne
    // changent pas pendant le processus.
    private static readonly System.Collections.Generic.Dictionary<(Type, string), System.Reflection.FieldInfo?> CacheChampsPrives = new();
    private static readonly object VerrouCacheChampsPrives = new();

    private static System.Reflection.FieldInfo? ChampPrive(Type type, string nom)
    {
        lock (VerrouCacheChampsPrives)
        {
            if (CacheChampsPrives.TryGetValue((type, nom), out System.Reflection.FieldInfo? enCache))
                return enCache;
            System.Reflection.FieldInfo? trouve = null;
            for (Type? t = type; t != null; t = t.BaseType)
            {
                trouve = t.GetField(nom,
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.DeclaredOnly);
                if (trouve != null) break;
            }
            CacheChampsPrives[(type, nom)] = trouve;
            return trouve;
        }
    }

    // Champ IEqualityComparer de la Hashtable (nom variable
    // selon le runtime) : résolu une fois par type de table
    // (Lent 146, P3) au lieu d'un balayage GetFields par appel.
    private static System.Reflection.FieldInfo? ChampComparateurTable(Type typeTable)
    {
        lock (VerrouCacheChampsPrives)
        {
            if (CacheChampsPrives.TryGetValue((typeTable, "\0comparateur"), out System.Reflection.FieldInfo? enCache))
                return enCache;
            System.Reflection.FieldInfo? trouve = null;
            for (Type? t = typeTable; t != null && trouve == null; t = t.BaseType)
            {
                foreach (System.Reflection.FieldInfo champ in t.GetFields(
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (champ.FieldType == typeof(System.Collections.IEqualityComparer))
                    {
                        trouve = champ;
                        break;
                    }
                }
            }
            CacheChampsPrives[(typeTable, "\0comparateur")] = trouve;
            return trouve;
        }
    }

    private static System.Collections.Hashtable? TableStockage(object stockage)
    {
        // ItemPeersStorage._hashtable (WeakDictionary) puis
        // WeakDictionary._hashTable (Hashtable).
        object? dictionnaire = ChampPrive(stockage.GetType(), "_hashtable")?.GetValue(stockage);
        if (dictionnaire == null) return null;
        return ChampPrive(dictionnaire.GetType(), "_hashTable")?.GetValue(dictionnaire)
            as System.Collections.Hashtable;
    }

    private static System.Collections.IEqualityComparer? ComparateurTable(System.Collections.Hashtable table)
        => ChampComparateurTable(table.GetType())?.GetValue(table)
            as System.Collections.IEqualityComparer;

    private static void PoserComparateurIdentite(System.Collections.Hashtable table)
        => ChampComparateurTable(table.GetType())?.SetValue(table, ComparateurIdentite);

    // Compteurs diag journal-seul (piège Lent 146, 2026-12-09) :
    // incréments seulement, aucun comportement changé. Lus par
    // réflexion par les scénarios UIA-11/UIA-13 (patron
    // DiagChoixTotal du présentateur gardé) pour attribuer le
    // coût des balayages de stockages avant tout patch.
    internal static long DiagInerteBalayages;
    internal static long DiagInerteEntreesBalayees;
    internal static long DiagInerteReconstructions;
    internal static long DiagRetirerEntreesBalayees;
    internal static long DiagNeutralisations;
    internal static long DiagSondesEqualsHostile;

    // Propriété Target du wrapper résolue une fois par type
    // (Lent 146, P1) : GetProperty par entrée balayée
    // dominait les balayages de stockages.
    private static Type? _typeWrapperDeballe;
    private static System.Reflection.PropertyInfo? _propCibleWrapper;

    private static object? DeballerCle(object? cle)
    {
        if (cle == null) return null;
        Type typeCle = cle.GetType();
        if (typeCle.Name != "EqualityWeakReference") return cle;
        try
        {
            if (!ReferenceEquals(typeCle, _typeWrapperDeballe))
            {
                _propCibleWrapper = typeCle.GetProperty("Target",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                _typeWrapperDeballe = typeCle;
            }
            return _propCibleWrapper?.GetValue(cle);
        }
        catch { return null; }
    }

    // Type wrapper + champs résolus une fois par type de
    // table (Lent 146, P1).
    private static Type? _typeTableWrapper;
    private static Type? _typeWrapperIdentite;
    private static System.Reflection.FieldInfo? _champHashWrapper;
    private static System.Reflection.FieldInfo? _champWeakRefWrapper;

    private static object? CreerWrapperIdentite(System.Collections.Hashtable table, object item)
    {
        // Wrapper EqualityWeakReference construit sans son
        // constructeur (qui hache l'item) : hash d'identité
        // + WeakReference posés par réflexion.
        Type typeTable = table.GetType();
        if (!ReferenceEquals(typeTable, _typeTableWrapper))
        {
            _typeWrapperIdentite = typeTable.GetNestedType("EqualityWeakReference",
                System.Reflection.BindingFlags.NonPublic);
            _champHashWrapper = _typeWrapperIdentite == null ? null : ChampPrive(_typeWrapperIdentite, "_hashCode");
            _champWeakRefWrapper = _typeWrapperIdentite == null ? null : ChampPrive(_typeWrapperIdentite, "_weakRef");
            _typeTableWrapper = typeTable;
        }
        if (_typeWrapperIdentite == null) return null;
        object wrapper = Compat.ObjetNonInitialise(_typeWrapperIdentite);
        _champHashWrapper?.SetValue(wrapper, RuntimeHelpers.GetHashCode(item));
        _champWeakRefWrapper?.SetValue(wrapper, new WeakReference(item));
        return wrapper;
    }

    private static void NeutraliserStockage(object? stockage)
    {
        if (stockage == null) return;
        DiagNeutralisations++;
        try
        {
            Type typeStockage = stockage.GetType();
            System.Reflection.FieldInfo? champTable = ChampPrive(typeStockage, "_hashtable");
            if (champTable == null) return;
            object? dictionnaire = champTable.GetValue(stockage);
            if (dictionnaire == null)
            {
                System.Reflection.ConstructorInfo? ctor = champTable.FieldType.GetConstructor(
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance,
                    null, Type.EmptyTypes, null);
                dictionnaire = ctor?.Invoke(null);
                if (dictionnaire == null) return;
                champTable.SetValue(stockage, dictionnaire);
            }
            System.Reflection.FieldInfo? champUses = ChampPrive(typeStockage, "_usesHashCode");
            System.Reflection.FieldInfo? champListe = ChampPrive(typeStockage, "_list");
            System.Reflection.FieldInfo? champCompte = ChampPrive(typeStockage, "_count");
            System.Collections.IList? liste = champListe?.GetValue(stockage) as System.Collections.IList;
            System.Collections.Hashtable? table = TableStockage(stockage);
            if (table == null) return;

            bool comparateurIdentite = ComparateurTable(table) is ComparateurIdentiteFaible;
            bool listeNonVide = liste != null && liste.Count > 0;
            bool usesHash = champUses?.GetValue(stockage) is true;
            int compte = champCompte?.GetValue(stockage) is int c ? c : 0;
            if (comparateurIdentite && !listeNonVide && (usesHash || compte == 0))
            {
                // Déjà neutralisé et cohérent : les insertions
                // natives suivantes tombent dans les bons
                // buckets (le comparateur identité calcule le
                // bucket, pas le hash stocké du wrapper).
                champUses?.SetValue(stockage, true);
                return;
            }

            // Reconstruction (UIA-11/15, run 97c6278) :
            // remplacer le comparateur après des insertions
            // laisse les entrées dans les buckets de l'ancien
            // hash (lectures manquées), et basculer
            // _usesHashCode à vrai orpheline les entrées du
            // mode liste (premier item sans hash fiable :
            // string, ImageSource... — HashHelper). On
            // récolte les entrées vivantes des deux modes
            // (énumération directe des buckets, aucun hash
            // d'item), on vide, on pose le comparateur
            // identité, puis on réinsère par wrappers
            // d'identité. _count recalculé sur les entrées
            // réinsérées (les mortes sont purgées, comme
            // PurgeWeakRefCollection).
            var entrees = new List<KeyValuePair<object, object?>>();
            var vus = new HashSet<object>(Compat.ComparateurReference);
            foreach (System.Collections.DictionaryEntry entree in table)
            {
                object? cible = DeballerCle(entree.Key);
                if (cible != null && entree.Value != null && vus.Add(cible))
                    entrees.Add(new KeyValuePair<object, object?>(cible, entree.Value));
            }
            if (liste != null)
            {
                foreach (object? element in liste)
                {
                    if (element == null) continue;
                    Type typePaire = element.GetType();
                    object? cle = typePaire.GetProperty("Key")?.GetValue(element);
                    object? valeur = typePaire.GetProperty("Value")?.GetValue(element);
                    if (cle != null && valeur != null && vus.Add(cle))
                        entrees.Add(new KeyValuePair<object, object?>(cle, valeur));
                }
            }
            table.Clear();
            PoserComparateurIdentite(table);
            int inseres = 0;
            foreach (KeyValuePair<object, object?> entree in entrees)
            {
                object? wrapper = CreerWrapperIdentite(table, entree.Key);
                if (wrapper == null) continue;
                table[wrapper] = entree.Value;
                inseres++;
            }
            champUses?.SetValue(stockage, true);
            champCompte?.SetValue(stockage, inseres);
            try { liste?.Clear(); } catch { /* Liste au mieux. */ }
        }
        catch
        {
            // Neutralisation au mieux : les gardes d'appel
            // (FournisseurGarde, try de FindOrCreate) restent.
        }
    }

    /// <summary>
    /// Passe les stockages natifs de peers d'items du peer
    /// donné en identité de référence (voir le commentaire
    /// de ComparateurIdentiteFaible). Idempotent, gardé.
    /// </summary>
    internal static void NeutraliserStockages(ItemsControlAutomationPeer peer)
    {
        try
        {
            NeutraliserStockage(ChampPrive(typeof(ItemsControlAutomationPeer), "_dataChildren")?.GetValue(peer));
            NeutraliserStockage(ChampPrive(typeof(ItemsControlAutomationPeer), "_WeakRefElementProxyStorage")?.GetValue(peer));
            NeutraliserStockage(ChampPrive(typeof(ItemsControlAutomationPeer), "_reusablePeers")?.GetValue(peer));
        }
        catch
        {
            // Au mieux, comme NeutraliserStockage.
        }
    }

    // Éviction d'un item des stockages natifs neutralisés
    // (UIA-11, réserve 2026-12-09) : après purge de notre
    // cache par référence, _dataChildren et _reusablePeers
    // retenaient encore le peer de l'item retiré (valeur
    // forte du stockage, ItemAutomationPeer._item fort),
    // donc l'item restait incollectable. Retrait par
    // identité (clé déballée comparée par ReferenceEquals,
    // aucun hachage d'item), _count maintenu comme le
    // setter natif. Le stockage de proxys du peer inerte
    // partagé est évincé aussi (il porte les proxys des
    // items Equals-hostiles de tous les contrôles).
    // Éviction par lot (Lent 146, P2) : une passe par
    // stockage au lieu d'un balayage linéaire par item
    // retiré (O(retraits × table) → O(table + retraits)).
    // Mêmes retraits (clé déballée comparée par identité),
    // même _count final.
    internal static void RetirerItemsStockagesNatifs(
        ItemsControlAutomationPeer peerControle,
        System.Collections.Generic.IReadOnlyCollection<object> items)
    {
        if (items.Count == 0) return;
        try
        {
            var cibles = new System.Collections.Generic.HashSet<object>(
                items, Compat.ComparateurReference);
            RetirerItemsStockage(peerControle, "_dataChildren", cibles);
            RetirerItemsStockage(peerControle, "_reusablePeers", cibles);
            RetirerItemsStockage(peerControle, "_WeakRefElementProxyStorage", cibles);
            RetirerItemsStockage(PeerInerte(), "_WeakRefElementProxyStorage", cibles);
        }
        catch { /* Au mieux : les références faibles bornent la rétention. */ }
    }

    private static void RetirerItemsStockage(
        ItemsControlAutomationPeer proprietaire, string nomChamp,
        System.Collections.Generic.HashSet<object> cibles)
    {
        object? stockage = ChampPrive(typeof(ItemsControlAutomationPeer), nomChamp)?.GetValue(proprietaire);
        if (stockage == null) return;
        System.Collections.Hashtable? table = TableStockage(stockage);
        if (table == null) return;
        var clesARetirer = new System.Collections.Generic.List<object>();
        foreach (System.Collections.DictionaryEntry entree in table)
        {
            DiagRetirerEntreesBalayees++;
            object? cible = DeballerCle(entree.Key);
            if (cible != null && cibles.Contains(cible)) clesARetirer.Add(entree.Key);
        }
        if (clesARetirer.Count == 0) return;
        foreach (object cle in clesARetirer) table.Remove(cle);
        System.Reflection.FieldInfo? champCompte = ChampPrive(stockage.GetType(), "_count");
        if (champCompte?.GetValue(stockage) is int compte && compte > 0)
            champCompte.SetValue(stockage, Math.Max(0, compte - clesARetirer.Count));
    }

    private static readonly System.Reflection.PropertyInfo? ProprieteProxyFaible =
        typeof(AutomationPeer).GetProperty("ElementProxyWeakReference",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    /// <summary>
    /// Fournisseur gardé : ProviderFromPeer peut lever sur
    /// l'ajout du proxy au stockage natif (hachage d'item
    /// hostile) APRÈS avoir créé le proxy et posé
    /// ElementProxyWeakReference — le proxy récupéré est
    /// un fournisseur valide pour le client.
    /// </summary>
    internal static IRawElementProviderSimple? FournisseurGarde(
        AutomationPeer peer,
        Func<AutomationPeer, IRawElementProviderSimple> fournisseur)
    {
        try { return fournisseur(peer); }
        catch
        {
            try
            {
                return (ProprieteProxyFaible?.GetValue(peer) as WeakReference)?.Target
                    as IRawElementProviderSimple;
            }
            catch { return null; }
        }
    }

    /// <summary>
    /// Pré-insertion du proxy d'un item hostile dans les
    /// WeakRefElementProxyStorage du peer de contrôle et du
    /// peer inerte (double stockage UIA-15), par identité :
    /// sans
    /// elle, AddProxyToWeakRefStorage (appelé par
    /// ElementProxy.StaticWrap, y compris depuis les
    /// appels internes de la base) repasse par SetWeak,
    /// dont le wrapper hache l'item. Après pré-insertion,
    /// GetPeerFromWeakRefStorage rend le peer et l'ajout
    /// natif est sauté. Gardé, au mieux.
    /// </summary>
    internal static void PreinsererProxy(
        ItemsControlAutomationPeer peerControle,
        ItemAutomationPeer peerItem,
        Func<AutomationPeer, IRawElementProviderSimple> fournisseur)
    {
        try
        {
            object? item = peerItem.Item;
            if (item == null) return;
            // Déclenche la création du proxy (lève à l'ajout
            // au stockage tant que la pré-insertion n'a pas
            // eu lieu ; le proxy survit dans
            // ElementProxyWeakReference).
            IRawElementProviderSimple? proxy = FournisseurGarde(peerItem, fournisseur);
            if (proxy == null) return;
            WeakReference? refProxy = ProprieteProxyFaible?.GetValue(peerItem) as WeakReference;
            if (refProxy == null) return;
            InsererProxyDansStockage(peerControle, item, refProxy);
            // Double stockage (UIA-15) : après neutralisation
            // du wrapper, AddToParentProxyWeakRefCache
            // (ItemAutomationPeer, sources WPF) consulte
            // ItemsControlAutomationPeer — le peer INERTE,
            // pas le peer réel. Pré-insérer seulement dans le
            // stockage réel laissait le setter natif du
            // stockage inerte hacher l'item hostile
            // (EqualityWeakReference appelle GetHashCode à la
            // construction) depuis les StaticWrap internes de
            // la base. Les deux stockages portent le proxy.
            if (ItemEqualsHostile(item))
            {
                InsererProxyDansStockage(PeerInerte(), item, refProxy);
                PurgerStockageInerteSiSeuil();
            }
        }
        catch
        {
            // Au mieux : FournisseurGarde récupère le proxy
            // sur nos chemins ; les appels internes de la
            // base restent couverts par le comparateur
            // identité pour les lectures.
        }
    }

    // Insertion directe d'un proxy déjà créé dans un
    // stockage WeakRefElementProxyStorage, par identité de
    // référence (aucun hachage d'item) ; _count maintenu
    // comme le setter natif.
    private static void InsererProxyDansStockage(
        ItemsControlAutomationPeer proprietaire, object item, WeakReference refProxy)
    {
        object? stockage = ChampPrive(typeof(ItemsControlAutomationPeer),
            "_WeakRefElementProxyStorage")?.GetValue(proprietaire);
        if (stockage == null) return;
        NeutraliserStockage(stockage);
        System.Collections.Hashtable? table = TableStockage(stockage);
        if (table == null) return;
        object? wrapper = CreerWrapperIdentite(table, item);
        if (wrapper == null) return;
        if (!table.ContainsKey(wrapper))
        {
            table[wrapper] = refProxy;
            System.Reflection.FieldInfo? champCompte = ChampPrive(stockage.GetType(), "_count");
            if (champCompte?.GetValue(stockage) is int compte)
                champCompte.SetValue(stockage, compte + 1);
        }
    }

    // Purge du stockage inerte (UIA-15) : le peer inerte
    // partagé accumule une entrée par item Equals-hostile
    // vu par tous les contrôles, et son PurgeWeakRefCollection
    // natif (UpdateChildrenInternal) ne tourne jamais. Passé
    // 32 entrées, les entrées mortes (item ou proxy collecté)
    // sont retirées par reconstruction de la table — les
    // vivantes sont réinsérées par identité, aucun hachage
    // d'item, _count recalculé.
    private static void PurgerStockageInerteSiSeuil()
    {
        try
        {
            object? stockage = ChampPrive(typeof(ItemsControlAutomationPeer),
                "_WeakRefElementProxyStorage")?.GetValue(PeerInerte());
            if (stockage == null) return;
            System.Reflection.FieldInfo? champCompte = ChampPrive(stockage.GetType(), "_count");
            if (champCompte?.GetValue(stockage) is not int compte || compte <= 32) return;
            // Hystérésis (Lent 146, P1) : le balayage complet
            // partait à chaque pré-insertion de proxy
            // (O(hostiles × taille globale du stockage inerte
            // partagé)). Les entrées sont faibles des deux
            // côtés (clé EqualityWeakReference, valeur
            // WeakReference proxy) : différer la compaction
            // ne retient ni item ni proxy. Borne : les
            // entrées mortes résiduelles sont bornées par
            // les items encore présents (entrées légitimes)
            // + 32 insertions nettes depuis le dernier
            // balayage ; l'éviction explicite par item purgé
            // (RetirerItemsStockagesNatifs) retire de toute
            // façon l'entrée des items retirés.
            if (compte < _dernierCompteInerteApresBalayage + 32) return;
            System.Collections.Hashtable? table = TableStockage(stockage);
            if (table == null) return;
            DiagInerteBalayages++;
            DiagInerteEntreesBalayees += table.Count;
            var vivantes = new List<KeyValuePair<object, WeakReference>>();
            foreach (System.Collections.DictionaryEntry entree in table)
            {
                object? cible = DeballerCle(entree.Key);
                if (cible != null && entree.Value is WeakReference reference && reference.IsAlive)
                    vivantes.Add(new KeyValuePair<object, WeakReference>(cible, reference));
            }
            if (vivantes.Count == compte)
            {
                _dernierCompteInerteApresBalayage = compte;
                return;
            }
            DiagInerteReconstructions++;
            table.Clear();
            foreach (KeyValuePair<object, WeakReference> vivante in vivantes)
            {
                object? wrapper = CreerWrapperIdentite(table, vivante.Key);
                if (wrapper != null) table[wrapper] = vivante.Value;
            }
            champCompte.SetValue(stockage, vivantes.Count);
            _dernierCompteInerteApresBalayage = vivantes.Count;
        }
        catch
        {
            // Purge au mieux : les références faibles bornent
            // déjà la rétention des items et des proxys.
        }
    }

    // Compte du stockage inerte après le dernier balayage
    // (hystérésis P1 ci-dessus).
    private static int _dernierCompteInerteApresBalayage;

    // Sonde GetHashCode hostile (UIA-11/15, run 97c6278) :
    // base.FindOrCreateItemAutomationPeer RÉUSSIT pour un
    // item dont GetHashCode lève (les lectures du stockage
    // natif ne hachent pas quand _count == 0, et
    // ContainerFromItem compare par Object.Equals, qui
    // court-circuite par référence) — le catch qui
    // pré-insérait le proxy ne partait donc jamais, et le
    // StaticWrap interne de UpdateChildrenInternal
    // (ResetChildrenCache de notre propre
    // FindItemByProperty) hachait l'item dans SetWeak,
    // hors de toute garde. Verdict caché par identité
    // (ConditionalWeakTable : ni GetHashCode ni Equals de
    // l'item), sondé une fois par item.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, object> VerdictsHashHostile = new();
    private static readonly object VerdictHostile = new();
    private static readonly object VerdictSain = new();

    internal static bool HashHostile(object? item)
    {
        if (item == null) return false;
        if (VerdictsHashHostile.TryGetValue(item, out object? verdict))
            return ReferenceEquals(verdict, VerdictHostile);
        bool hostile;
        try
        {
            _ = item.GetHashCode();
            hostile = false;
        }
        catch
        {
            hostile = true;
        }
        try { VerdictsHashHostile.Add(item, hostile ? VerdictHostile : VerdictSain); }
        catch { /* Course de sonde : le verdict local suffit. */ }
        return hostile;
    }

    /// <summary>
    /// Pré-insertion du proxy AVANT tout ResetChildrenCache
    /// ou StaticWrap natif, dès la création du peer (chemin
    /// succès de la base inclus) : sans elle, le premier
    /// StaticWrap — y compris celui, interne et sans garde,
    /// d'UpdateChildrenInternal — hache l'item hostile dans
    /// SetWeak et lève vers le client (UIA-11/15).
    /// </summary>
    internal static void PreinsererProxySiHashHostile(
        ItemsControlAutomationPeer peerControle,
        ItemAutomationPeer? peerItem,
        Func<AutomationPeer, IRawElementProviderSimple> fournisseur)
    {
        if (peerItem == null) return;
        try
        {
            if (HashHostile(peerItem.Item))
                PreinsererProxy(peerControle, peerItem, fournisseur);
        }
        catch
        {
            // Au mieux, comme PreinsererProxy.
        }
    }

    // Sonde Equals hostile : ItemAutomationPeer.AncestorsInvalid
    // (setter internal override, sources WPF) appelle
    // GetWrapperPeer() quand UpdateSubtree le pose à faux
    // pendant fireAutomationEvents (UpdateLayout) — GetWrapper()
    // -> ItemContainerGenerator.ContainerFromItem(item) ->
    // DoLinearSearch compare EqualsEx(itemCherché,
    // ItemAt(offset)) : un item cherché dont Equals lève fait
    // partir l'exception consommateur vers le Dispatcher, hors
    // de tout garde possible (le setter est interne, non
    // remplaçable depuis notre assembly ; le walk natif atteint
    // tout peer d'item présent dans l'arbre d'automatisation).
    // Sonde gardée : Equals(soi) + Equals(sentinelle) —
    // l'EqualsEx natif appelle item.Equals(autre) dès la
    // première comparaison non-référence, la sonde exerce
    // exactement cet appel.
    private static readonly object SentinelleSondeEquals = new();

    /// <summary>Vrai si l'Equals de l'item lève (sonde gardée, aucun verdict caché : un hostile à état est re-sondé à chaque lecture).</summary>
    internal static bool ItemEqualsHostile(object? item)
    {
        if (item == null) return false;
        DiagSondesEqualsHostile++;
        try
        {
            _ = item.Equals(item);
            _ = item.Equals(SentinelleSondeEquals);
            return false;
        }
        catch
        {
            return true;
        }
    }

    // Neutralisation du wrapper d'un peer d'item Equals-hostile :
    // le champ _itemsControlAutomationPeer (ItemAutomationPeer,
    // sources WPF) est remplacé par un peer inerte partagé
    // (ListBoxAutomationPeer sur ListBox détaché vide) : le
    // GetWrapper natif y cherche le conteneur dans un générateur
    // sans aucun bloc réalisé (DoLinearSearch rend null avant
    // toute comparaison) — AncestorsInvalid, GetWrapperPeer et
    // tous les cores de base deviennent inoffensifs, y compris
    // pendant le walk UpdateSubtree du layout. Les lectures du
    // peer hostile passent alors par les replis par index
    // (cores « hostile d'abord » des peers, GetParentCore sur le
    // parent réel conservé par le peer, sélection par index).
    // Idempotent, gardé ; appelé à chaque retour de
    // FindOrCreateItemAutomationPeer (un hostile à état peut
    // devenir hostile après la création du peer).
    private static ItemsControlAutomationPeer? _peerInerte;

    private static ItemsControlAutomationPeer PeerInerte()
    {
        if (_peerInerte == null)
        {
            _peerInerte = new ListBoxAutomationPeer(new ListBox());
            // Stockages du peer inerte en identité dès sa
            // création (UIA-15) : AddToParentProxyWeakRefCache
            // (ItemAutomationPeer, sources WPF) consulte
            // ItemsControlAutomationPeer — donc le peer inerte
            // après neutralisation du wrapper — et
            // AddProxyToWeakRefStorage y hachait l'item hostile
            // (EqualityWeakReference appelle GetHashCode à la
            // construction), y compris depuis les StaticWrap
            // internes de la base, hors de toute garde.
            NeutraliserStockages(_peerInerte);
        }
        return _peerInerte;
    }

    /// <summary>Neutralise le wrapper natif du peer si son item est Equals-hostile (voir ItemEqualsHostile).</summary>
    // Re-neutralisation des enfants avant retour de
    // GetChildrenCore (journal 51) : le walk UpdateSubtree
    // du layout pose AncestorsInvalid=false sur chaque
    // enfant, ce qui appelle GetWrapperPeer ->
    // ContainerFromItem (Equals consommateur) — un peer
    // d'item Equals-hostile dont la neutralisation a été
    // défaite entre sa création et le walk (réutilisation
    // native ReuseForItem, peer créé par un chemin de base)
    // levait vers le Dispatcher (FUZZ-03/UIA-15, filet 8/1).
    // GetChildrenCore tourne toujours avant la récursion du
    // walk dans les enfants (EnsureChildren) : re-sonder
    // ici ferme la fenêtre. Idempotent, gardé.
    internal static List<AutomationPeer> ReneutraliserEnfants(
        List<AutomationPeer> enfants,
        ItemsControlAutomationPeer parentReel,
        Func<AutomationPeer, IRawElementProviderSimple> fournisseur)
    {
        bool contientHostile = false;
        foreach (AutomationPeer enfant in enfants)
        {
            if (enfant is ItemAutomationPeer peerItem
                && ItemEqualsHostile(peerItem.Item))
            {
                contientHostile = true;
                break;
            }
        }
        foreach (AutomationPeer enfant in enfants)
        {
            if (enfant is ItemAutomationPeer peerItem)
            {
                if (contientHostile)
                    NeutraliserWrapperForce(peerItem, parentReel, fournisseur);
                else
                    NeutraliserWrapperHostile(peerItem, parentReel, fournisseur);
            }
        }
        return enfants;
    }

    // Le contrôle contient-il un item Equals-hostile ? La
    // recherche de wrapper d'un peer SAIN (ContainerFromItem)
    // itère les conteneurs réalisés et compare chaque item de
    // conteneur par EqualsEx : un item hostile réalisé fait
    // lever la recherche d'un item sain situé après lui —
    // neutraliser le seul peer hostile ne suffit pas. Mémoïsé
    // par peer de contrôle (compte + source + premier/dernier
    // item) : le balayage sonde Equals de chaque item, trop
    // coûteux à répéter par lecture sur les grandes listes.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ItemsControlAutomationPeer, object[]> CacheContientHostile = new();

    internal static bool ContientItemEqualsHostile(
        ItemsControlAutomationPeer peerControle, ItemsControl controle)
    {
        try
        {
            int compte = controle.Items.Count;
            object? source = controle.ItemsSource;
            // Empreinte d'identité (aucun code consommateur :
            // hachage d'identité RuntimeHelpers) : la clé de
            // mémoïsation couvre les mutations au milieu de
            // la liste, pas seulement premier/dernier.
            int empreinte = EmpreinteItems(controle, compte);
            if (CacheContientHostile.TryGetValue(peerControle, out object[]? cache)
                && (int)cache[0] == compte
                && ReferenceEquals(cache[1], source)
                && (int)cache[2] == empreinte)
                return (bool)cache[3];
            bool contient = SonderItemsHostiles(controle, compte);
            CacheContientHostile.AddOrUpdate(peerControle,
                new object[] { compte, source!, empreinte, contient });
            return contient;
        }
        catch { return false; }
    }

    private static int EmpreinteItems(ItemsControl controle, int compte)
    {
        unchecked
        {
            int empreinte = compte;
            int borne = Math.Min(compte, 4096);
            for (int i = 0; i < borne; i++)
            {
                object? item;
                try { item = controle.Items[i]; }
                catch { continue; }
                empreinte = empreinte * 31
                    + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(item);
            }
            if (compte > borne)
            {
                try
                {
                    empreinte = empreinte * 31
                        + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(controle.Items[compte - 1]);
                }
                catch { /* Dernier illisible : empreinte partielle. */ }
            }
            return empreinte;
        }
    }

    // Sonde d'hostilité Equals sur les items du contrôle : la
    // sonde par item (soi + sentinelle) manquait l'Equals
    // asymétrique sélectif, qui ne lève que contre un autre item
    // précis de la même liste (R-02 : lève contre la chaîne « C
    // »). La recherche native du wrapper compare
    // conteneurItem.Equals(item cherché) : la sonde doit couvrir
    // les paires d'items du contrôle, dans les deux directions.
    // Paires complètes jusqu'à 128 items ; au-delà, chaque item
    // est sondé contre le premier, le dernier et son voisin
    // (borne documentée, mémoïsée par empreinte).
    private static bool SonderItemsHostiles(ItemsControl controle, int compte)
    {
        var items = new List<object?>(Math.Min(compte, 512));
        for (int i = 0; i < compte && items.Count < 512; i++)
        {
            try { items.Add(controle.Items[i]); }
            catch { /* Item illisible : ignoré par la sonde. */ }
        }
        for (int i = 0; i < items.Count; i++)
            if (ItemEqualsHostile(items[i])) return true;
        if (items.Count <= 128)
        {
            for (int i = 0; i < items.Count; i++)
                for (int j = 0; j < items.Count; j++)
                    if (i != j && EqualsLeve(items[i], items[j])) return true;
        }
        else
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (EqualsLeve(items[i], items[0])) return true;
                if (EqualsLeve(items[i], items[items.Count - 1])) return true;
                if (i + 1 < items.Count && EqualsLeve(items[i], items[i + 1])) return true;
                if (i + 1 < items.Count && EqualsLeve(items[i + 1], items[i])) return true;
            }
        }
        return false;
    }

    private static bool EqualsLeve(object? a, object? b)
    {
        if (a == null) return false;
        try { _ = a.Equals(b); return false; }
        catch { return true; }
    }

    // Conteneur réalisé pour cet item (par index, aucune
    // comparaison d'item) : distingue ElementNotAvailable
    // légitime (item virtualisé) du repli dû quand le
    // wrapper est inerte alors que le conteneur existe.
    internal static bool ConteneurRealiseParIndex(ItemsControl controle, object? item)
    {
        try
        {
            int index = IndexReferenceItem(controle, item);
            return index >= 0
                && controle.ItemContainerGenerator.ContainerFromIndex(index) != null;
        }
        catch { return false; }
    }

    // Neutralisation forcée : swap du champ
    // _itemsControlAutomationPeer vers le peer inerte sans sonde
    // d'hostilité propre — pour les peers sains d'un contrôle
    // contenant un item hostile (leur recherche de wrapper
    // lèverait sur le conteneur hostile).
    internal static void NeutraliserWrapperForce(
        ItemAutomationPeer peer,
        ItemsControlAutomationPeer parentReel,
        Func<AutomationPeer, IRawElementProviderSimple> fournisseur)
    {
        try
        {
            System.Reflection.FieldInfo? champ =
                ChampPrive(typeof(ItemAutomationPeer), "_itemsControlAutomationPeer");
            if (champ == null) return;
            if (ReferenceEquals(champ.GetValue(peer), PeerInerte())) return;
            NeutraliserStockages(PeerInerte());
            champ.SetValue(peer, PeerInerte());
            PreinsererProxySiHashHostile(parentReel, peer, fournisseur);
        }
        catch { /* Au mieux : les replis par index restent. */ }
    }

    internal static void NeutraliserWrapperHostile(
        ItemAutomationPeer peer,
        ItemsControlAutomationPeer parentReel,
        Func<AutomationPeer, IRawElementProviderSimple> fournisseur)
    {
        try
        {
            // Déjà neutralisé : la sonde ne peut rien changer
            // (optimisation 151) — aucun chemin ne
            // dé-neutralise un wrapper, et les deux branches
            // ci-dessous sont des no-op quand le champ vaut
            // déjà le peer inerte (la branche hostile y
            // retourne, NeutraliserWrapperForce aussi).
            // Résultat identique, une sonde Equals levée en
            // moins par retour de FindOrCreate sur peer déjà
            // neutralisé. La re-sonde de premier
            // établissement est inchangée (hostile à état).
            System.Reflection.FieldInfo? champPrealable =
                ChampPrive(typeof(ItemAutomationPeer), "_itemsControlAutomationPeer");
            if (champPrealable != null
                && ReferenceEquals(champPrealable.GetValue(peer), PeerInerte()))
                return;
            if (!ItemEqualsHostile(peer.Item))
            {
                // Peer sain d'un contrôle contenant un item hostile : sa
                // recherche de wrapper itérerait le conteneur hostile.
                if (parentReel.Owner is ItemsControl controleHote
                    && ContientItemEqualsHostile(parentReel, controleHote))
                    NeutraliserWrapperForce(peer, parentReel, fournisseur);
                return;
            }
            System.Reflection.FieldInfo? champ =
                ChampPrive(typeof(ItemAutomationPeer), "_itemsControlAutomationPeer");
            if (champ == null) return;
            if (ReferenceEquals(champ.GetValue(peer), PeerInerte())) return;
            // Stockages inertes en identité avant le swap
            // (UIA-15) : _reusablePeers peut apparaître après
            // la création du peer inerte.
            NeutraliserStockages(PeerInerte());
            champ.SetValue(peer, PeerInerte());
            // Proxy pré-inséré avant tout StaticWrap natif (un
            // item Equals-hostile peut aussi être hash-hostile).
            PreinsererProxySiHashHostile(parentReel, peer, fournisseur);
        }
        catch
        {
            // Au mieux : les cores « hostile d'abord » et les
            // gardes d'appel restent ; si la réflexion échoue, le
            // walk UpdateSubtree redevient le risque documenté.
        }
    }

    // Substitution des peers de groupe natifs (UIA-11/15,
    // run 97c6278) : le peer caché sur l'élément GroupItem
    // (UIElement.AutomationPeerField, UncommonField privé
    // des sources WPF) est remplacé par
    // GroupeItemGardeAutomationPeer, dont le GetChildrenCore
    // ne hache aucun item. CreatePeerForElement rend le
    // champ avant de créer : la substitution tient pour
    // toutes les descentes suivantes.
    private static readonly System.Reflection.FieldInfo? ChampPeerElement =
        typeof(UIElement).GetField("AutomationPeerField",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

    private static readonly System.Reflection.PropertyInfo? ProprieteAncetresInvalides =
        typeof(AutomationPeer).GetProperty("AncestorsInvalid",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    private static readonly System.Reflection.PropertyInfo? ProprieteEnfantsValides =
        typeof(AutomationPeer).GetProperty("ChildrenValid",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    internal static bool AncetresInvalides(AutomationPeer peer)
    {
        try { return ProprieteAncetresInvalides?.GetValue(peer) is true; }
        catch { return false; }
    }

    internal static void MarquerGroupeARepeupler(AutomationPeer peerGroupe)
    {
        try
        {
            ProprieteAncetresInvalides?.SetValue(peerGroupe, true);
            ProprieteEnfantsValides?.SetValue(peerGroupe, true);
        }
        catch { /* Au mieux : le cache se repeuplera au prochain passage. */ }
    }

    internal static AutomationPeer? SubstituerPeerGroupeElement(
        GroupItem groupe, Func<object, ItemAutomationPeer?> trouverPeer)
    {
        AutomationPeer? actuel = null;
        try { actuel = UIElementAutomationPeer.CreatePeerForElement(groupe); }
        catch { /* Création gardée : substitution quand même. */ }
        if (actuel is GroupeItemGardeAutomationPeer) return actuel;
        var garde = new GroupeItemGardeAutomationPeer(groupe, trouverPeer);
        try
        {
            object? champ = ChampPeerElement?.GetValue(null);
            System.Reflection.MethodInfo? poser = champ?.GetType()
                .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == "SetValue" && m.GetParameters().Length == 2);
            if (poser != null)
            {
                poser.Invoke(champ, new object[] { groupe, garde });
            }
            else
            {
                // Repli : propriété interne AutomationPeer de
                // UIElement (même stockage UncommonField).
                typeof(UIElement).GetProperty("AutomationPeer",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.SetValue(groupe, garde);
            }
        }
        catch
        {
            // Au mieux : le peer gardé est quand même rendu
            // pour cette descente ; le champ sera retenté à
            // la suivante.
        }
        return garde;
    }

    /// <summary>
    /// Substitue les peers natifs des GroupItem réalisés du
    /// contrôle et remplace leurs entrées dans la liste
    /// d'enfants rendue par la marche de base. Marche
    /// visuelle bornée, GroupItem d'un contrôle imbriqué
    /// écartés (ItemsControlFromItemContainer). Ne lève
    /// jamais.
    /// </summary>
    internal static List<AutomationPeer> SubstituerPeersGroupe(
        ItemsControl controle,
        List<AutomationPeer>? enfants,
        Func<object, ItemAutomationPeer?> trouverPeer)
    {
        var resultat = enfants ?? new List<AutomationPeer>();
        try
        {
            var groupes = new List<GroupItem>();
            var pile = new Stack<DependencyObject>();
            pile.Push(controle);
            int visites = 0;
            while (pile.Count > 0 && visites < 10000)
            {
                DependencyObject noeud = pile.Pop();
                visites++;
                if (noeud is GroupItem groupe
                    && ReferenceEquals(ItemsControl.ItemsControlFromItemContainer(groupe), controle))
                    groupes.Add(groupe);
                int nombre;
                try { nombre = VisualTreeHelper.GetChildrenCount(noeud); }
                catch { continue; }
                for (int i = nombre - 1; i >= 0; i--)
                {
                    try { pile.Push(VisualTreeHelper.GetChild(noeud, i)); }
                    catch { /* Branche écartée. */ }
                }
            }
            foreach (GroupItem groupe in groupes)
            {
                AutomationPeer? garde = SubstituerPeerGroupeElement(groupe, trouverPeer);
                if (garde == null) continue;
                for (int i = 0; i < resultat.Count; i++)
                {
                    if (resultat[i] is FrameworkElementAutomationPeer peerElement
                        && ReferenceEquals(peerElement.Owner, groupe) && !ReferenceEquals(resultat[i], garde))
                        resultat[i] = garde;
                }
            }
        }
        catch
        {
            // Au mieux : la liste de base reste rendue.
        }
        return resultat;
    }

    internal static IRawElementProviderSimple? ChercherItem(
        ItemsControl controle,
        Func<object, ItemAutomationPeer?> trouverPeer,
        Func<AutomationPeer, IRawElementProviderSimple> fournisseur,
        Func<IRawElementProviderSimple?, AutomationPeer?> peerDeFournisseur,
        AutomationPeer peerControle,
        Action reinitialiserEnfants,
        IRawElementProviderSimple? startAfter, int propertyId, object? value)
    {
        if (propertyId != 0
            && propertyId != AutomationElementIdentifiers.NameProperty.Id
            && propertyId != AutomationElementIdentifiers.AutomationIdProperty.Id
            && propertyId != AutomationElementIdentifiers.ControlTypeProperty.Id
            && propertyId != SelectionItemPatternIdentifiers.IsSelectedProperty.Id)
            throw new ArgumentException(
                "Propriété non prise en charge par FindItemByProperty.", nameof(propertyId));

        int compte;
        try { compte = controle.Items.Count; }
        catch { return null; }
        if (compte == 0) return null;

        int startIndex = 0;
        if (startAfter != null)
        {
            if (peerDeFournisseur(startAfter) is not ItemAutomationPeer startAfterItem)
                return null;
            if (startAfterItem.Item == null)
                throw new InvalidOperationException("startAfter ne désigne aucun item.");
            startIndex = IndexEgaliteItem(controle, startAfterItem.Item) + 1;
            if (startIndex == 0 || startIndex == compte) return null;
        }

        // Doublons égaux : seule la première occurrence est
        // rendue, comme la base — contrôle différé au match
        // (optimisation 151, mécanisme prouvé au journal
        // 150) : la base ne paie items.IndexOf(items[i])
        // que sur un candidat qui matche déjà
        // (ItemsControlAutomationPeer.FindItemByProperty,
        // sources WPF : court-circuit
        // value.Equals(currentValue) && IndexOf == i), donc
        // zéro comparaison d'items sur une recherche sans
        // résultat. Le pré-calcul des premières occurrences
        // payait au contraire un balayage d'égalité gardée
        // par représentant pour chaque item (1 275 EgalSur
        // levées par lot du filet cache UIA-11, recherches
        // sans résultat) : gaspillage supprimé, résultat
        // observable identique (même premier index avec
        // match et première occurrence, peer créé par
        // candidat avant le contrôle comme la base — le
        // filet cache reste alimenté). Le contrôle par
        // candidat que le pré-calcul remplaçait (famille
        // 50 000) disparaît avec lui : sur match, un
        // IndexEgaliteItem O(n), exactement le profil de
        // la base ; sans match, rien. Direction d'Equals :
        // candidat.Equals(item), comme IndexOf (un Equals
        // asymétrique sélectif garde sa sémantique).
        for (int i = startIndex; i < compte; i++)
        {
            object? item;
            try { item = controle.Items[i]; }
            catch { continue; }
            if (item == null) continue;

            ItemAutomationPeer? peer;
            try { peer = trouverPeer(item); }
            catch { continue; }
            if (peer == null) continue;

            // Propriété 0 : premier non-doublon à partir de
            // startIndex, contrôle par candidat comme la
            // base (boucle propertyId == 0 des sources).
            if (propertyId == 0)
            {
                if (IndexEgaliteItem(controle, item) == i)
                    return FournisseurConnecte(peer, peerControle, fournisseur, reinitialiserEnfants);
                continue;
            }

            object? valeurActuelle;
            try
            {
                valeurActuelle =
                    propertyId == AutomationElementIdentifiers.NameProperty.Id ? peer.GetName()
                    : propertyId == AutomationElementIdentifiers.AutomationIdProperty.Id ? peer.GetAutomationId()
                    : propertyId == AutomationElementIdentifiers.ControlTypeProperty.Id ? (int)peer.GetAutomationControlType()
                    : (peer.GetPattern(PatternInterface.SelectionItem) as ISelectionItemProvider)?.IsSelected;
            }
            catch (ElementNotAvailableException)
            {
                // Peer périmé (item retiré de l'arbre) : écarté,
                // comme la base.
                continue;
            }
            catch
            {
                // Lecture de nom/id qui lève autre chose
                // (UIA-11/15) : l'item n'a pas de nom lisible, il
                // est donc cherchable par nom vide — l'écarter
                // rendait l'item hostile introuvable alors que
                // son nom gardé est vide. Les autres propriétés
                // gardent l'écartement (valeur inconnue, jamais
                // la valeur de l'item précédent).
                if (propertyId != AutomationElementIdentifiers.NameProperty.Id
                    && propertyId != AutomationElementIdentifiers.AutomationIdProperty.Id)
                    continue;
                valeurActuelle = string.Empty;
            }

            // Un nom UIA null et un nom vide sont le même
            // « pas de nom » côté client (AutomationPeer rend
            // _name, qui peut être null quand le core rend
            // null) : normaliser avant de comparer, sinon
            // FindItemByProperty(Name, "") ne trouvait jamais
            // un item hostile sans nom (UIA-11).
            if (propertyId == AutomationElementIdentifiers.NameProperty.Id
                || propertyId == AutomationElementIdentifiers.AutomationIdProperty.Id)
            {
                // Valeur null ou non-chaîne : aucun match
                // (parité base, re-vérification 2026-12-06) —
                // chercher « » rendait l'item sans nom pour
                // une valeur que le client n'a pas demandée.
                if (value is not string cherche) continue;
                string actuel = valeurActuelle as string ?? string.Empty;
                // Match : première occurrence exigée, sinon
                // doublon sauté et balayage continué (la
                // pagination ne rend jamais deux fois le
                // même provider).
                if (string.Equals(actuel, cherche, StringComparison.Ordinal)
                    && IndexEgaliteItem(controle, item) == i)
                    return FournisseurConnecte(peer, peerControle, fournisseur, reinitialiserEnfants);
                continue;
            }

            if (value == null || valeurActuelle == null)
            {
                if (value == null && valeurActuelle == null
                    && IndexEgaliteItem(controle, item) == i)
                    return FournisseurConnecte(peer, peerControle, fournisseur, reinitialiserEnfants);
                continue;
            }

            bool egal;
            try { egal = value.Equals(valeurActuelle); }
            catch { egal = false; }
            if (egal && IndexEgaliteItem(controle, item) == i)
                return FournisseurConnecte(peer, peerControle, fournisseur, reinitialiserEnfants);
        }
        return null;
    }

    /// <summary>
    /// Premier texte visible d'un arbre visuel (marche
    /// gardée, profondeur bornée) : repli de nom pour les
    /// items dont le nom de base n'est que le ToString brut
    /// (template d'item ou Header FrameworkElement — le
    /// lecteur d'écran annonçait le nom de type de l'objet
    /// au lieu du libellé visible). Premier TextBlock non
    /// vide en ordre visuel : la pastille de badge, ajoutée
    /// en dernier dans le conteneur, ne pollue pas le nom.
    /// </summary>
    internal static string TexteVisuelGarde(DependencyObject racine)
    {
        // Présentateur de contenu préféré : la pastille de badge est
        // une surimpression sœur du présentateur — le premier
        // TextBlock non vide de l'arbre pouvait être le badge d'un
        // item au texte vide, et FindItemByProperty("") échouait.
        ContentPresenter? presentateur = PremierPresentateur(racine, 0);
        string? texte = presentateur != null
            ? PremierTexte(presentateur, 0)
            : PremierTexte(racine, 0);
        return texte ?? string.Empty;
    }

    private static ContentPresenter? PremierPresentateur(DependencyObject noeud, int profondeur)
    {
        if (profondeur > 12) return null;
        if (noeud is ContentPresenter presentateur) return presentateur;
        int nombre;
        try { nombre = VisualTreeHelper.GetChildrenCount(noeud); }
        catch { return null; }
        for (int i = 0; i < nombre; i++)
        {
            DependencyObject enfant;
            try { enfant = VisualTreeHelper.GetChild(noeud, i); }
            catch { continue; }
            ContentPresenter? trouve = PremierPresentateur(enfant, profondeur + 1);
            if (trouve != null) return trouve;
        }
        return null;
    }

    /// <summary>
    /// Nom UIA gardé d'un item (UIA-11/15, racine) : calculé
    /// SANS base.GetNameCore() d'ItemAutomationPeer — la base
    /// passe par GetWrapper (ContainerFromItem compare les
    /// items, Equals hostile), par le conteneur recyclable
    /// (PrepareItemContainer exécute sélecteur de template et
    /// convertisseurs du consommateur pendant une lecture
    /// UIA) puis par item.ToString() sans garde : le nom d'un
    /// item hostile dépendait de code hostile et de la
    /// machinerie de template au lieu d'être déterministe, et
    /// FindItemByProperty(nom vide) ne le trouvait pas.
    /// Sources gardées seulement, dans l'ordre de la base :
    /// AutomationProperties.Name du conteneur réalisé (par
    /// index), texte visible du conteneur réalisé (texte
    /// affiché : DisplayMemberPath, ItemTemplate,
    /// ItemStringFormat déjà appliqués par le template),
    /// sinon résolution d'affichage gardée (chemin +
    /// ItemStringFormat, getter/ToString hostiles → vide).
    /// Jamais null : un nom null casse la comparaison
    /// FindItemByProperty(Name, "") côté client.
    /// </summary>
    internal static string NomItemGarde(ItemsControl controle, object? item, string? cheminAffichage)
    {
        if (item == null) return string.Empty;
        UIElement? conteneur = ConteneurParBalayage(controle, item) as UIElement;
        // Nom stable avec ItemTemplate : conteneur non réalisé, le
        // repli DisplayMemberPath rendait un nom différent de celui
        // du conteneur réalisé (texte du template) — le nom
        // changeait à la réalisation. Avec un ItemTemplate ou un
        // sélecteur consommateur, on réalise le conteneur comme la
        // base (son FindItemByProperty réalise via le wrapper), sous
        // garde ; le chemin DisplayMemberPath seul garde la
        // résolution directe (même texte).
        if (conteneur == null && TemplateItemConsommateur(controle))
            conteneur = RealiserConteneurPourNom(controle, item);
        if (conteneur != null)
        {
            string? nomPose = null;
            try { nomPose = AutomationProperties.GetName(conteneur); }
            catch { /* Nom posé illisible : étiquette/texte ci-dessous. */ }
            if (!string.IsNullOrEmpty(nomPose)) return nomPose;
            // LabeledBy avant le texte visible (ordre natif
            // Name -> LabeledBy -> texte, re-vérification
            // 2026-12-06 : le texte visible rendait le nom
            // et FindItemByProperty(Name, étiquette)
            // échouait).
            string? etiquette = NomEtiquetteGardee(conteneur);
            if (!string.IsNullOrEmpty(etiquette)) return etiquette;
            string visuel = TexteVisuelGarde(conteneur);
            if (!string.IsNullOrEmpty(visuel)) return visuel;
        }
        object? valeur = ComboBoxCustom.ResoudreValeurAffiche(item, cheminAffichage);
        if (valeur == null) return string.Empty;
        string? format = null;
        try { format = controle.ItemStringFormat; }
        catch { /* Format illisible : texte brut ci-dessous. */ }
        // F01 : format amplificateur refusé avant application
        // (repli texte brut ci-dessous), sortie tronquée.
        if (!string.IsNullOrEmpty(format)
            && BornesSecurite.FormatCompositeSur(format))
        {
            try { return RetirerMarqueursAcces(BornesSecurite.TronquerSortieFormat(string.Format(CultureInfo.CurrentCulture, format, valeur) ?? string.Empty)); }
            catch { /* Format invalide/hostile : texte brut ci-dessous. */ }
        }
        try { return RetirerMarqueursAcces(valeur.ToString() ?? string.Empty); }
        catch { return string.Empty; }
    }

    private static bool TemplateItemConsommateur(ItemsControl controle)
    {
        try
        {
            if (controle.ItemTemplate != null) return true;
            DataTemplateSelector? selecteur = controle.ItemTemplateSelector;
            return selecteur != null
                && selecteur is not SelecteurTexteAfficheGarde
                && !TexteAfficheGarde.EstSelecteurNatif(selecteur);
        }
        catch { return false; }
    }

    private static UIElement? RealiserConteneurPourNom(ItemsControl controle, object item)
    {
        try
        {
            int index = IndexReferenceItem(controle, item);
            if (index < 0) return null;
            IItemContainerGenerator generateur = controle.ItemContainerGenerator;
            GeneratorPosition position = generateur.GeneratorPositionFromIndex(index);
            using (generateur.StartAt(position, GeneratorDirection.Forward, allowStartAtRealizedItem: true))
            {
                DependencyObject? conteneur = generateur.GenerateNext(out bool nouveau);
                if (conteneur == null) return null;
                if (nouveau) generateur.PrepareItemContainer(conteneur);
                return conteneur as UIElement;
            }
        }
        catch
        {
            // Génération hostile (template/convertisseur
            // consommateur qui lève) : repli résolution
            // d'affichage ci-dessous.
            return null;
        }
    }

    private static string? NomEtiquetteGardee(UIElement conteneur)
    {
        try
        {
            if (AutomationProperties.GetLabeledBy(conteneur) is not UIElement etiquette)
                return null;
            AutomationPeer? peer = EtiquetteGardee(conteneur);
            if (peer != null)
            {
                try
                {
                    string nom = peer.GetName();
                    if (!string.IsNullOrEmpty(nom)) return nom;
                }
                catch { /* Texte visible de l'étiquette ci-dessous. */ }
            }
            string visuel = TexteVisuelGarde(etiquette);
            return string.IsNullOrEmpty(visuel) ? null : visuel;
        }
        catch
        {
            return null;
        }
    }

    // Marqueurs d'accès (_X -> X, __ -> _) : le nom natif passe
    // par AccessText/GetPlainText qui les retire ; notre
    // résolution DisplayMemberPath rendait le texte brut avec
    // marqueur.
    private static int TrouverMarqueurAcces(string texte)
    {
        int debut = 0;
        while (debut < texte.Length)
        {
            int index = texte.IndexOf('_', debut);
            if (index == -1) return -1;
            if (index + 1 < texte.Length && texte[index + 1] != '_') return index;
            debut = index + 2;
        }
        return -1;
    }

    // Touche mnemonique canonique (miroir AccessText.
    // ParseAccessKey, AK-01) : le caractère suivant le
    // premier marqueur simple, en majuscule invariante ;
    // « __ » est un souligné littéral sauté ; un blanc
    // après le marqueur donne la touche espace (parité
    // native).
    internal static string? CleMnemoniqueAcces(string? texte)
    {
        if (string.IsNullOrEmpty(texte)) return null;
        int index = TrouverMarqueurAcces(texte);
        if (index < 0 || index + 1 >= texte.Length) return null;
        return char.ToUpperInvariant(texte[index + 1]).ToString();
    }

    // Forme canonique (miroir AccessText.
    // RemoveAccessKeyMarker, AK-01) : seul le PREMIER
    // marqueur simple est retiré, puis « __ » devient un
    // « _ » littéral (« a_b_c » -> « ab_c »). La version
    // précédente retirait tous les marqueurs simples.
    internal static string RetirerMarqueursAcces(string texte)
    {
        // Sans souligné, aucun marqueur ni « __ » à
        // traiter (optimisation SEC-39, 2026-12-14) : le
        // nom UIA de chaque item passe ici pendant une
        // marche client, un seul balayage au lieu de
        // deux (recherche de marqueur + Replace).
        if (texte.IndexOf('_') < 0) return texte;
        int index = TrouverMarqueurAcces(texte);
        if (index >= 0 && index < texte.Length - 1)
            texte = texte.Remove(index, 1);
        return texte.Replace("__", "_");
    }

    private static string? PremierTexte(DependencyObject noeud, int profondeur)
    {
        if (profondeur > 12) return null;
        // Décorations non interactives (badge en surimpression,
        // IsHitTestVisible=false) : jamais le nom de l'item.
        if (profondeur > 0 && noeud is UIElement element && !element.IsHitTestVisible)
            return null;
        if (noeud is AccessText acces)
        {
            try
            {
                string texte = RetirerMarqueursAcces(acces.Text ?? string.Empty);
                if (!string.IsNullOrWhiteSpace(texte)) return texte.Trim();
            }
            catch
            {
                // AccessText illisible : on continue la marche.
            }
        }
        if (noeud is TextBlock bloc)
        {
            try
            {
                string texte = bloc.Text;
                if (!string.IsNullOrWhiteSpace(texte)) return texte.Trim();
            }
            catch
            {
                // TextBlock illisible : on continue la marche.
            }
        }
        int nombre;
        try { nombre = VisualTreeHelper.GetChildrenCount(noeud); }
        catch { return null; }
        for (int i = 0; i < nombre; i++)
        {
            DependencyObject enfant;
            try { enfant = VisualTreeHelper.GetChild(noeud, i); }
            catch { continue; }
            string? texte = PremierTexte(enfant, profondeur + 1);
            if (texte != null) return texte;
        }
        return null;
    }

    /// <summary>
    /// Peer de l'élément étiquette (LabeledBy), miroir gardé
    /// de FrameworkElementAutomationPeer.GetLabeledByCore
    /// la base
    /// appelle CreatePeerForElement sans garde — un
    /// OnCreateAutomationPeer consommateur qui lève cassait
    /// la lecture directe de la propriété LabeledBy, alors
    /// que les replis de nom (NomEtiquette) étaient déjà
    /// gardés. Même résultat que la base quand rien ne
    /// lève ; étiquette hostile = aucune étiquette.
    /// </summary>
    internal static AutomationPeer? EtiquetteGardee(UIElement proprietaire)
    {
        try
        {
            UIElement? etiquette = AutomationProperties.GetLabeledBy(proprietaire);
            return etiquette != null
                ? UIElementAutomationPeer.CreatePeerForElement(etiquette)
                : null;
        }
        catch { return null; }
    }

    /// <summary>
    /// Ajoute le peer d'un élément interne à la liste des
    /// enfants UIA, gardé (balayage anomalies latentes
    /// 2026-12-05) : GetChildrenCore tourne pendant
    /// UpdateSubtree à chaque layout, sans filet
    /// d'exception — une partie de template consommateur
    /// dont OnCreateAutomationPeer lève cassait la lecture
    /// des enfants. Branche hostile écartée, les autres
    /// enfants restent exposés (même patron que
    /// CollecterPeersVisuels).
    /// </summary>
    internal static void AjouterEnfantGarde(List<AutomationPeer> enfants, UIElement? element)
    {
        if (element == null) return;
        try
        {
            if (UIElementAutomationPeer.CreatePeerForElement(element) is AutomationPeer peer)
                enfants.Add(peer);
        }
        catch
        {
            // Branche hostile écartée.
        }
    }

    /// <summary>
    /// Pose le nom UIA localisé d'un élément interne
    /// (bouton icône, pastille, curseur de canal) sans
    /// écraser un nom du consommateur (balayage anomalies
    /// latentes 2026-12-05) : le nom est posé s'il est vide
    /// ou s'il est une de nos variantes des 4 tables
    /// (changement de langue) — même patron que
    /// NommerBoutonCalendrierUIA de DatePickerCustom,
    /// partagé ici (RA5.8). <paramref name="texte"/> est
    /// le texte déjà résolu dans la langue effective par
    /// l'appelant (StringTable.Get ou TexteLangue).
    /// </summary>
    internal static void PoserNomLocaliseUia(FrameworkElement? element, string cle, string repliAnglais, string texte)
    {
        if (element == null) return;
        string actuel = AutomationProperties.GetName(element);
        if (!string.IsNullOrEmpty(actuel))
        {
            bool connu = false;
            foreach (string table in new[] { "fr", "en", "de", "es" })
                if (StringTable.Resolve(table, cle, repliAnglais) == actuel) connu = true;
            if (!connu) return;
        }
        if (actuel != texte) AutomationProperties.SetName(element, texte);
    }

    /// <summary>
    /// SetFocus d'un peer d'item Selector (balayage
    /// anomalies latentes 2026-12-05) : miroir de
    /// ItemAutomationPeer.SetFocusCore (Realize + focus du
    /// wrapper) sans comparaison d'item — le conteneur est
    /// trouvé par balayage d'index, et Realize ne passe
    /// que par le fournisseur gardé (la base passe par
    /// ContainerFromItem, Equals hostile = exception).
    /// Item introuvable après réalisation =
    /// ElementNotAvailableException, focus refusé =
    /// InvalidOperationException, comme la base.
    /// </summary>
    internal static void FocaliserItemGarde(ItemsControl controle, object? item, Action realiser)
    {
        FrameworkElement? conteneur = ConteneurParBalayage(controle, item) as FrameworkElement;
        if (conteneur == null)
        {
            realiser();
            conteneur = ConteneurParBalayage(controle, item) as FrameworkElement;
        }
        if (conteneur == null) throw new ElementNotAvailableException();
        conteneur.Focus();
        if (!conteneur.IsKeyboardFocused && !controle.IsKeyboardFocusWithin)
            throw new InvalidOperationException("SetFocus failed.");
    }

    /// <summary>
    /// Transmet le nom UIA du contrôle composite à son champ
    /// interne (Name / HelpText / LabeledBy posés par l'app
    /// sur le contrôle) : quand le champ interne reçoit le
    /// focus clavier, l'événement AutomationFocusChanged
    /// part de SON peer — sans cette transmission, le
    /// lecteur d'écran annonce un champ sans nom. Bindings
    /// sur le TemplatedParent (même patron que
    /// NumericUpDownCustom / PasswordBoxCustom) : un nom
    /// posé après coup suit.
    /// </summary>
    internal static void TransmettreNomUia(FrameworkElement? champ)
    {
        if (champ == null) return;
        var parent = new RelativeSource(RelativeSourceMode.TemplatedParent);
        champ.SetBinding(AutomationProperties.NameProperty,
            new Binding { Path = new PropertyPath("(AutomationProperties.Name)"), RelativeSource = parent });
        champ.SetBinding(AutomationProperties.HelpTextProperty,
            new Binding { Path = new PropertyPath("(AutomationProperties.HelpText)"), RelativeSource = parent });
        champ.SetBinding(AutomationProperties.LabeledByProperty,
            new Binding { Path = new PropertyPath("(AutomationProperties.LabeledBy)"), RelativeSource = parent });
    }
}

/// <summary>
/// Renvoi synchrone sur le thread d'interface (TPL-10,
/// 2026-12-06) : les points d'entrée publics mutants de la
/// librairie (TagBoxCustom.TryAddTag, DataHelper.SetDataValue,
/// RichTextBoxCustom.FindNext...) sont appelables depuis un
/// thread d'arrière-plan — avant, ils levaient
/// InvalidOperationException (VerifyAccess) dès le premier
/// accès DependencyProperty (crash TPL-10 du run 0f2d321 :
/// AddTagsFromText depuis Task.Run). Le renvoi est SYNCHRONE
/// (Dispatcher.Invoke, jamais BeginInvoke) : la valeur de
/// retour est celle du vrai travail (TryAddTag rend
/// vrai/faux, AddTagsFromText le compte) et l'effet est en
/// place quand l'appelant reprend. Sur le thread
/// d'interface, l'exécution est directe (CheckAccess) :
/// aucun coût ni changement de sémantique pour l'appel
/// ordinaire. Les exceptions du travail renvoyé traversent
/// telles quelles, comme un appel direct : capturées dans
/// le délégué et relancées avec leur type et leur pile
/// d'origine, elles ne sont jamais confondues avec un
/// échec du renvoi lui-même (arrêt du Dispatcher).
/// Priorité : le renvoi s'exécute à Normal — le travail
/// déjà différé à Render/Background par des interactions
/// antérieures (rafraîchissement de barre d'outils,
/// notifications UIA...) peut encore atterrir après le
/// retour, exactement comme après un appel direct fait au
/// même instant sur le thread d'interface ; la valeur de
/// retour et l'état synchrone (document, sélection, tags,
/// ressources) sont ceux du travail renvoyé.
/// Repli documenté : Dispatcher en arrêt (HasShutdownStarted,
/// ou arrêt pendant l'Invoke) — l'appel est abandonné, la
/// valeur de repli est rendue (faux / 0 / null / aucun effet
/// selon le point d'entrée) et un TraceWarning nomme la
/// méthode : un appel d'arrière-plan pendant la fermeture
/// de l'application ne plante pas le thread appelant.
/// SEC lot C+D (THR-01) : l'attente de DÉMARRAGE est bornée
/// à 5 s. Si le travail n'a pas commencé sur le thread
/// d'interface dans ce délai (thread UI bloqué en Wait/Result
/// sur ce même travail, file saturée), l'opération est
/// avortée avant exécution, le repli est rendu et un
/// TraceWarning nomme la méthode — plus de gel définitif du
/// processus. Une fois le travail COMMENCÉ, l'appelant
/// attend sa fin sans plafond : une modale MessageBox
/// légitime (minutes) n'est jamais coupée ni abandonnée en
/// arrière-plan. CASSE nommée : un appel d'arrière-plan dont
/// le démarrage dépasse 5 s rend maintenant le repli (faux /
/// null / aucun effet) au lieu d'attendre indéfiniment, et
/// son effet n'a pas lieu. Attendre en await reste le
/// contrat recommandé. Toast.Show fait exception (BeginInvoke,
/// décision T9 : un toast n'a pas de valeur de retour à
/// préserver). Les setters des propriétés de dépendance
/// (wrappers CLR) et Password/SecurePassword gardent
/// l'affinité de thread native de WPF : seuls les points
/// d'entrée impératifs sont renvoyés.
/// </summary>
internal static class RenvoiUI
{
    // Plafond d'attente de démarrage du renvoi (THR-01).
    internal const int DelaiDemarrageMs = 5000;

    /// <summary>Exécute l'action sur le thread du Dispatcher de la cible (directe si déjà dessus).</summary>
    internal static void Executer(DispatcherObject cible, Action action, string nomMethode)
        => Executer(cible.Dispatcher, action, nomMethode);

    /// <summary>Exécute la fonction sur le thread du Dispatcher de la cible et rend son résultat (repli si Dispatcher en arrêt).</summary>
    internal static T Executer<T>(DispatcherObject cible, Func<T> fonction, T repli, string nomMethode)
        => Executer(cible.Dispatcher, fonction, repli, nomMethode);

    /// <summary>Exécute l'action sur le thread du Dispatcher donné (directe si déjà dessus, ou si aucun Dispatcher : pas de thread d'interface à rejoindre).</summary>
    internal static void Executer(Dispatcher? dispatcher, Action action, string nomMethode)
        => Executer(dispatcher, () => { action(); return true; }, false, nomMethode);

    /// <summary>Exécute la fonction sur le thread du Dispatcher donné et rend son résultat (repli si Dispatcher en arrêt).</summary>
    internal static T Executer<T>(Dispatcher? dispatcher, Func<T> fonction, T repli, string nomMethode)
    {
        if (dispatcher == null || dispatcher.CheckAccess())
            return fonction();
        if (dispatcher.HasShutdownStarted)
        {
            Trace.TraceWarning("RenvoiUI : {0} appelé d'arrière-plan pendant l'arrêt du Dispatcher — appel abandonné, repli rendu.", nomMethode);
            return repli;
        }
        // Propagation du silence : SilentUpdate est par thread — un
        // scope ouvert par l'appelant d'arrière-plan ne rendait pas
        // le thread UI silencieux, et le travail renvoyé levait ses
        // événements (cascades de sauvegarde sur un chargement
        // silencieux en masse). Capturer IsSilent côté appelant,
        // rouvrir un scope dans le délégué UI (imbrication sûre,
        // Dispose sur le thread UI qui l'a ouvert).
        bool silencieuxAppelant = SilentUpdate.IsSilent;
        T resultat = repli;
        // THR-01 : démarrage borné (voir doc de classe).
        using var demarre = new ManualResetEventSlim(false);
        using var termine = new ManualResetEventSlim(false);
        // Exception du travail capturée DANS le délégué : sans cette
        // capture, un InvalidOperationException levé par le travail
        // lui-même (handler consommateur, pose refusée...) pendant
        // un arrêt concurrent du Dispatcher était avalé par le
        // filtre HasShutdownStarted ci-dessous et le repli rendu
        // comme si l'appel n'avait jamais eu lieu, alors que le
        // travail avait pu s'exécuter en partie. Capturée ici,
        // l'exception du travail est relancée telle quelle (type et
        // pile d'origine) et les catch ne voient plus que les échecs
        // du renvoi lui-même (arrêt avant ou pendant l'Invoke).
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? erreurTravail = null;
        try
        {
            DispatcherOperation operation = dispatcher.BeginInvoke(new Action(() =>
            {
                demarre.Set();
                try
                {
                    using IDisposable? porteeSilence = silencieuxAppelant ? SilentUpdate.Begin() : null;
                    try { resultat = fonction(); }
                    catch (Exception ex) { erreurTravail = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex); }
                }
                finally { termine.Set(); }
            }));
            if (!demarre.Wait(DelaiDemarrageMs))
            {
                // Pas commencé en 5 s : avorter AVANT exécution.
                // Abort faux = vient de démarrer : on attend
                // alors la fin (travail commencé, jamais coupé).
                bool avorte = false;
                try { avorte = operation.Abort(); } catch { /* déjà parti */ }
                if (avorte)
                {
                    Trace.TraceWarning(
                        "RenvoiUI : {0} — travail non démarré sur le thread d'interface en {1} ms, appel avorté, repli rendu.",
                        nomMethode, DelaiDemarrageMs);
                    return repli;
                }
            }
            termine.Wait();
        }
        catch (InvalidOperationException) when (dispatcher.HasShutdownStarted)
        {
            Trace.TraceWarning("RenvoiUI : {0} — le Dispatcher s'est arrêté pendant le renvoi, appel abandonné, repli rendu.", nomMethode);
            return repli;
        }
        catch (OperationCanceledException) when (dispatcher.HasShutdownStarted)
        {
            Trace.TraceWarning("RenvoiUI : {0} — le Dispatcher s'est arrêté pendant le renvoi, appel abandonné, repli rendu.", nomMethode);
            return repli;
        }
        erreurTravail?.Throw();
        return resultat;
    }
}

/// <summary>
/// Recherche de ressource par clé string sans trace
/// ResourceDictionary Warning 9 (audit rétrospectif partie B,
/// 2026-12-06 : 3 178 Warning 9 dans la sortie VS du run
/// 0f2d321, dont TagPillStyle/TagRemoveButtonTemplate x5 et
/// ScrollBarThumbTemplate/ScrollBarPageButtonStyle x2).
/// TryFindResource trace « Resource not found » à chaque
/// échec de marche complète, et une clé string d'un
/// dictionnaire de thème est invisible à TryFindResource
/// (SystemResources ne sert que les clés Type/ResourceKey,
/// cause prouvée TPL-16) : les résolutions multi-sources
/// (TagBox, ScrollViewer) traçaient donc un Warning 9 par
/// instance avant de trouver la ressource par les sondes
/// Contains du template/style. Cette marche sonde les
/// dictionnaires par Contains (aucune trace) : élément,
/// parents logiques et parents de template, puis ressources
/// d'application — même priorité consommateur que
/// TryFindResource pour les portées arbre/application.
/// Portées exotiques restantes : l'appelant garde un
/// TryFindResource final, qui ne trace alors qu'en vrai
/// échec (repli code). Ne lève jamais : une ressource
/// différée qui lève à sa réalisation rend null.
/// </summary>
internal static class RessourceTraceHelper
{
    internal static object? ChercherSansTrace(FrameworkElement depart, string cle)
        => ChercherSansTrace(depart, (object)cle);

    /// <summary>
    /// Même marche Contains sans trace, pour une clé objet
    /// (DataTemplateKey de la sonde d'implicite,
    /// TemplateImpliciteExiste — Warning 9 x2 380 du run
    /// 97c6278 : la sonde passait par TryFindResource, un
    /// Warning 9 par clé manquée). Portées sondées dans
    /// l'ordre de FindResource pour l'arbre : ressources de
    /// l'élément, ressources de son Style (et des BasedOn,
    /// bornés), parents logiques et parents de template,
    /// puis ressources d'application. Contains sur
    /// ResourceDictionary ne trace jamais ; la réalisation
    /// d'une ressource différée qui lève rend null. Ne lève
    /// jamais.
    /// </summary>
    // Contains récursif sur les dictionnaires fusionnés
    // (templates implicites posés en App.xaml via
    // MergedDictionaries) : Contains d'un ResourceDictionary
    // ne descend pas dans ses fusionnés, FindResource si.
    private static object? ChercherDansDictionnaire(ResourceDictionary dictionnaire, object cle, int profondeur)
    {
        if (dictionnaire.Contains(cle))
            return dictionnaire[cle];
        if (profondeur >= 20) return null;
        foreach (ResourceDictionary fusionne in dictionnaire.MergedDictionaries)
        {
            object? trouve = ChercherDansDictionnaire(fusionne, cle, profondeur + 1);
            if (trouve != null) return trouve;
        }
        return null;
    }

    internal static object? ChercherSansTrace(FrameworkElement depart, object cle)
    {
        try
        {
            DependencyObject? noeud = depart;
            for (int pas = 0; noeud != null && pas < 1000; pas++)
            {
                if (noeud is FrameworkElement element)
                {
                    if (ChercherDansDictionnaire(element.Resources, cle, 0) is { } trouveElement)
                        return trouveElement;
                    Style? style = element.Style;
                    for (int profondeur = 0; style != null && profondeur < 20; profondeur++)
                    {
                        if (ChercherDansDictionnaire(style.Resources, cle, 0) is { } trouveStyle)
                            return trouveStyle;
                        style = style.BasedOn;
                    }
                    // Repli parent visuel : le panneau généré par ItemsPresenter
                    // est enfant visuel sans parent logique — la marche
                    // s'arrêtait avant les ressources du ListBox et le template
                    // implicite DataType y posé était manqué. Ordre natif de
                    // FrameworkElement.GetParentCore : logique, puis
                    // TemplatedParent, puis visuel.
                    noeud = LogicalTreeHelper.GetParent(element)
                        ?? element.TemplatedParent
                        ?? VisualTreeHelper.GetParent(element);
                }
                else if (noeud is Visual visuel)
                {
                    // Noeud visuel sans ressources propres
                    // (conteneur intermédiaire) : continuer la
                    // remontée visuelle au lieu d'abandonner.
                    noeud = VisualTreeHelper.GetParent(visuel);
                }
                else if (noeud is System.Windows.Media.Media3D.Visual3D visuel3d)
                {
                    noeud = VisualTreeHelper.GetParent(visuel3d);
                }
                else if (noeud is FrameworkContentElement contenu)
                {
                    if (ChercherDansDictionnaire(contenu.Resources, cle, 0) is { } trouveContenu)
                        return trouveContenu;
                    Style? style = contenu.Style;
                    for (int profondeur = 0; style != null && profondeur < 20; profondeur++)
                    {
                        if (ChercherDansDictionnaire(style.Resources, cle, 0) is { } trouveStyle)
                            return trouveStyle;
                        style = style.BasedOn;
                    }
                    noeud = LogicalTreeHelper.GetParent(contenu);
                }
                else
                {
                    break;
                }
            }
            Application? app = Application.Current;
            if (app != null)
                return ChercherDansDictionnaire(app.Resources, cle, 0);
        }
        catch
        {
            return null;
        }
        return null;
    }
}
