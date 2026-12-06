// CustomObjectWPF — DataHelper

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Arguments de l'événement DataChanged : l'objet touché, le nom de la
/// donnée qui a changé (null quand le data complet a été remplacé), et
/// l'ancienne / la nouvelle valeur (null quand la donnée n'existait pas
/// ou vient d'être retirée).
/// </summary>
public class DataChangedEventArgs : EventArgs
{
    /// <summary>DataChangedEventArgs(DependencyObject, string?, string?, string?).</summary>
    public DataChangedEventArgs(DependencyObject element, string? name, string? oldValue, string? newValue)
    {
        Element = element;
        Name = name;
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>Element.</summary>
    public DependencyObject Element { get; }
    /// <summary>Name.</summary>
    public string? Name { get; }
    /// <summary>OldValue.</summary>
    public string? OldValue { get; }
    /// <summary>NewValue.</summary>
    public string? NewValue { get; }
}

/// <summary>
/// Data-attributes, comme en HTML (nouveau v46) : on colle des paires
/// nom=valeur sur N'IMPORTE quel objet — pas juste les contrôles de la
/// librairie, aussi les Button / TextBox de base de WPF — puis on fait
/// des groupes (tous les objets avec data-groupe = "menu") ou on lit
/// l'info que le data transporte. Ex. :
///   &lt;custom:ButtonCustom local:DataHelper.Data="groupe=menu;priorite=1" /&gt;
///   DataHelper.GetDataValue(monBouton, "groupe");            // "menu"
///   DataHelper.SetDataValue(monBouton, "priorite", "2");     // changer une valeur
///   DataHelper.FindByData(maFenetre, "groupe", "menu");      // tous les objets du groupe
/// Les noms sont insensibles à la casse (Groupe = groupe), comme en
/// HTML ; les valeurs, elles, sont sensibles à la casse.
///
/// FORMAT D'ÉCRITURE (v59) : SetDataValue / RemoveDataValue écrivent
/// du JSON compact, via System.Text.Json (écrivain manuel, aucune
/// réflexion) :
///   {"format":"CustomObjectWPF.Data;v1","data":{"groupe":"menu"}}
/// Dictionnaire vide = null (propriété effacée), comme avant.
/// LECTURE DOUBLE FORMAT : l'ancien format "nom=valeur;nom=valeur"
/// (v46-v58) reste lu exactement comme avant — c'est le format
/// qu'on écrit en XAML (voir l'exemple ci-dessus). Détection :
/// après avoir sauté les espaces et BOM de tête, une chaîne qui
/// commence par le marqueur {"format":"CustomObjectWPF.Data;v
/// (casse ignorée et espaces JSON tolérés entre les jetons du
/// marqueur pour le routage — SEC-37) part dans le lecteur JSON
/// strict ; tout le reste part dans l'ancien parseur, inchangé.
/// Le routage tolérant ne peut pas avaler une sortie de
/// l'ancien écrivain : il exige un « ; » non échappé avant tout
/// « = », or l'ancien écrivain échappe les « ; » des noms et
/// valeurs (\;) — aucune ancienne sortie ne contient le
/// marqueur brut.
/// Le marqueur ne peut pas être confondu avec une sortie de
/// l'ancien écrivain : il contient un « ; » avant tout « = », or
/// l'ancien écrivain n'émet un « ; » non échappé qu'en séparateur
/// de paires, donc toujours après le « = » de la première paire,
/// et il échappe les « ; » / « = » des noms et valeurs — aucune
/// ancienne sortie ne commence par le marqueur (prouvé par les
/// tests console : différentiel + fuzz sur l'ancien écrivain).
///
/// LECTEUR JSON STRICT : marqueur au tout début (aucun préfixe
/// espace/BOM), version exactement "CustomObjectWPF.Data;v1",
/// propriétés racine exactement "format" et "data" (aucune autre,
/// aucun doublon), "data" = objet dont toutes les valeurs sont
/// des chaînes, aucun doublon exact de clé, profondeur max 8,
/// ni virgule traînante ni commentaire. Clés rognées (Trim)
/// comme l'ancien parseur, clés vides après rognage ignorées,
/// dictionnaire insensible à la casse (collision de casse ou de
/// rognage : le dernier gagne) ; valeurs exactes, jamais
/// rognées — le JSON préserve les espaces de bord. JSON écrit à
/// la main : l'acceptation exige le marqueur compact et exact
/// ({"format":"CustomObjectWPF.Data;v1",...} sans espaces) ;
/// une variante (casse, autre version, espaces dans le
/// marqueur) est routée vers le lecteur JSON par la détection
/// tolérante puis rejetée proprement (dictionnaire vide) au
/// lieu d'être relue de travers par l'ancien parseur.
///
/// BORNES ET ÉCHEC PROPRE : une chaîne Data de plus de
/// 1 000 000 caractères (les deux formats), un JSON invalide ou
/// une forme invalide donnent un dictionnaire VIDE et un
/// TraceWarning — jamais d'exception qui traverse, jamais de
/// corruption silencieuse. Null / blanc = vide, comme avant.
///
/// SÉCURITÉ : ne jamais construire Data par concaténation
/// ("nom=" + entréeUtilisateur) — l'entrée peut injecter des
/// paires dans les deux formats (x;admin=1 en ancien format,
/// JSON forgé en nouveau). Toujours SetDataValue, qui écrit du
/// JSON échappé correctement. Réécrire les mêmes paires (ancien
/// format -> JSON) ne déclenche pas DataChanged : la comparaison
/// se fait sur les dictionnaires, pas sur les chaînes.
///
/// NUANCES : les noms passent par Trim (SetDataValue rogne le
/// nom, la lecture rogne les clés dans les deux formats) — les
/// espaces de bord d'une CLÉ ne survivent donc pas ; ceux d'une
/// VALEUR survivent (JSON exact ; ancien format via \s). Un
/// surrogate Unicode orphelin dans un nom ou une valeur est
/// normalisé en U+FFFD à l'écriture JSON (System.Text.Json) ;
/// l'ancien format le gardait en mémoire. Un dictionnaire dont
/// la forme JSON dépasse 1 000 000 caractères est écrit (avec
/// TraceWarning) mais relu vide : garder Data sous la borne.
///
/// ANCIEN FORMAT (lecture seulement, inchangé) : paires séparées
/// par « ; », nom et valeur coupés sur le premier « = » non
/// échappé, morceau sans « = » = valeur vide, espaces de mise
/// en forme rognés, échappements v57 (\\ \; \= \n \r \t \s
/// \uXXXX) décodés, un « \ » non reconnu reste littéral
/// ("C:\path" garde son antislash ; exception connue : une
/// ancienne valeur contenant littéralement une séquence reconnue,
/// ex. "C:\temp" où \t devient tabulation — la réécrire une
/// fois avec SetDataValue la remet en forme JSON).
///
/// PERFORMANCE : le parse est mémoïsé par instance de chaîne
/// (ConditionalWeakTable, SEC-37) — les chaînes sont
/// immuables, donc le dictionnaire parsé d'une instance ne
/// peut pas changer ; GetDataValue / HasDataValue / FindByData
/// répétés sur le même Data ne re-parsent plus (avant : parse
/// complet à chaque Get, quadratique sur 10 000 Gets d'un
/// Data de 100 000 paires). Le dictionnaire caché est traité
/// en lecture seule : GetAllData en rend une copie,
/// SetDataValue / RemoveDataValue copient avant de muter.
///
/// La recherche parcourt l'arbre logique à partir de la racine
/// (les objets déclarés en XAML, même cachés ; les éléments
/// générés par un DataTemplate ne sont pas trouvés), en
/// pré-ordre, racine incluse.
/// </summary>
public static class DataHelper
{
    /// <summary>
    /// Les paires nom=valeur de l'objet, en une chaîne. En XAML on
    /// écrit l'ancien format ("groupe=menu;priorite=1", toujours
    /// lu) ; SetDataValue / RemoveDataValue écrivent du JSON v59.
    /// Propriété attachée : utilisable sur n'importe quel
    /// DependencyObject, en XAML comme en code.
    /// </summary>
    public static readonly DependencyProperty DataProperty =
        DependencyProperty.RegisterAttached(
            "Data",
            typeof(string),
            typeof(DataHelper),
            new PropertyMetadata(null, OnDataChanged));

    /// <summary>GetData(DependencyObject).</summary>
    public static string? GetData(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string?)element.GetValue(DataProperty);
    }

    /// <summary>SetData(DependencyObject, string?).</summary>
    public static void SetData(DependencyObject element, string? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(DataProperty, value);
    }

    /// <summary>
    /// Déclenché quand une donnée change (une clé précise quand une
    /// seule a changé, Name = null quand le data complet a été remplacé).
    /// </summary>
    public static event EventHandler<DataChangedEventArgs>? DataChanged;

    // Borne de lecture (les deux formats) : au-delà, échec propre
    // (dictionnaire vide + TraceWarning). Une chaîne Data légitime
    // fait quelques centaines de caractères ; 1 000 000 laisse une
    // marge énorme tout en bornant le coût de parse (re-parse à
    // chaque GetDataValue / FindByData).
    private const int LongueurMaxData = 1000000;

    // Préfixe de routage JSON (voir le commentaire de classe pour
    // la preuve qu'aucune sortie de l'ancien écrivain ne commence
    // par ce préfixe : « ; » avant tout « = »).
    private const string PrefixeDetectionJson = "{\"format\":\"CustomObjectWPF.Data;v";

    // Version de format écrite et seule acceptée en lecture.
    private const string FormatJsonV1 = "CustomObjectWPF.Data;v1";

    // Encodeur JSON : UnicodeRanges.All garde les accents lisibles
    // dans la chaîne brute (Québec reste Québec) tout en échappant
    // les caractères structurels et sensibles (" \ < > &,
    // contrôles) ; les surrogates orphelins sont normalisés en
    // U+FFFD par l'écrivain (jamais d'exception).
    private static readonly JavaScriptEncoder EncodeurJson = JavaScriptEncoder.Create(UnicodeRanges.All);

    // Cache de parse par instance de chaîne (SEC-37) : ParseData
    // était appelé à chaque GetDataValue / HasDataValue /
    // FindByData (par élément) — 10 000 Gets sur un Data de
    // 100 000 paires re-parsaient 10 000 fois la même chaîne
    // (quadratique en appels × taille). Les chaînes sont
    // immuables : le dictionnaire d'une instance ne peut pas
    // changer, la mémoïsation est donc exacte. Clé faible :
    // l'entrée meurt avec la chaîne (le Data d'un élément
    // détruit ne retient rien). Le dictionnaire caché est en
    // lecture seule pour tous les appelants : GetAllData en
    // rend une copie, SetDataValue / RemoveDataValue copient
    // avant de muter — jamais de mutation du cache.
    private static readonly ConditionalWeakTable<string, Dictionary<string, string>> CacheParse = new();

    // Le data a changé : on compare l'ancien et le nouveau pour dire
    // quelle clé a changé (une seule = événement précis, plusieurs =
    // Name null). Rien ne change dans le dictionnaire = pas d'événement
    // (ex. : même paires, juste réécrites autrement).
    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Dictionary<string, string> ancien = ParseData(e.OldValue as string);
        Dictionary<string, string> nouveau = ParseData(e.NewValue as string);
        List<string> changees = new();
        foreach (string cle in nouveau.Keys)
        {
            if (!ancien.TryGetValue(cle, out string? v) || v != nouveau[cle])
                changees.Add(cle);
        }
        foreach (string cle in ancien.Keys)
        {
            if (!nouveau.ContainsKey(cle)) changees.Add(cle);
        }
        if (changees.Count == 0) return;
        if (changees.Count == 1)
        {
            string cle = changees[0];
            ancien.TryGetValue(cle, out string? vAncien);
            nouveau.TryGetValue(cle, out string? vNouveau);
            if (!SilentUpdate.IsSilent) DataChanged?.Invoke(null, new DataChangedEventArgs(d, cle, vAncien, vNouveau));
        }
        else
        {
            if (!SilentUpdate.IsSilent) DataChanged?.Invoke(null, new DataChangedEventArgs(d, null, null, null));
        }
    }

    /// <summary>
    /// La valeur d'une donnée (null si l'objet n'a pas cette donnée).
    /// Insensible à la casse sur le nom.
    /// </summary>
    public static string? GetDataValue(DependencyObject element, string name)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name)) return null;
        return ParseData(GetData(element)).TryGetValue(name.Trim(), out string? valeur) ? valeur : null;
    }

    /// <summary>
    /// Pose (ou change) une donnée. Les autres paires de l'objet sont
    /// gardées. Un nom vide ne fait rien.
    /// </summary>
    public static void SetDataValue(DependencyObject element, string name, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name)) return;
        AvertirSiDataIllisible(element);
        Dictionary<string, string> paires = new(ParseData(GetData(element)), StringComparer.OrdinalIgnoreCase);
        paires[name.Trim()] = value ?? string.Empty;
        SetData(element, SerializeData(paires));
    }

    /// <summary>
    /// Retire une donnée. Vrai si elle existait (faux sinon, rien ne change).
    /// </summary>
    public static bool RemoveDataValue(DependencyObject element, string name)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name)) return false;
        AvertirSiDataIllisible(element);
        Dictionary<string, string> paires = new(ParseData(GetData(element)), StringComparer.OrdinalIgnoreCase);
        if (!paires.Remove(name.Trim())) return false;
        SetData(element, SerializeData(paires));
        return true;
    }

    /// <summary>Retire toutes les données de l'objet.</summary>
    public static void ClearDataValues(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        SetData(element, null);
    }

    /// <summary>Vrai si l'objet a cette donnée (peu importe sa valeur).</summary>
    public static bool HasDataValue(DependencyObject element, string name)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name)) return false;
        return ParseData(GetData(element)).ContainsKey(name.Trim());
    }

    /// <summary>Toutes les paires nom=valeur de l'objet (dictionnaire vide s'il n'en a pas).</summary>
    public static IReadOnlyDictionary<string, string> GetAllData(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        // Copie : ParseData rend le dictionnaire caché partagé
        // (lecture seule interne) ; l'appelant reçoit son
        // propre dictionnaire, comme avant le cache.
        return new Dictionary<string, string>(ParseData(GetData(element)), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Tous les objets sous la racine (racine incluse) dont la donnée
    /// « name » vaut « value ». La valeur est sensible à la casse.
    /// La clé doit exister : une valeur null ne matche rien (une
    /// clé absente ne « vaut » rien ; voir FindByDataName pour la
    /// présence).
    /// </summary>
    public static IReadOnlyList<DependencyObject> FindByData(DependencyObject root, string name, string value)
    {
        ArgumentNullException.ThrowIfNull(root);
        List<DependencyObject> trouves = new();
        if (string.IsNullOrWhiteSpace(name)) return trouves;
        Chercher(root, name.Trim(), value, trouves, true);
        return trouves;
    }

    /// <summary>
    /// Tous les objets sous la racine (racine incluse) qui ONT la donnée
    /// « name », peu importe sa valeur.
    /// </summary>
    public static IReadOnlyList<DependencyObject> FindByDataName(DependencyObject root, string name)
    {
        ArgumentNullException.ThrowIfNull(root);
        List<DependencyObject> trouves = new();
        if (string.IsNullOrWhiteSpace(name)) return trouves;
        Chercher(root, name.Trim(), null, trouves, false);
        return trouves;
    }

    // Parcours de l'arbre logique en pré-ordre, itératif (pile
    // explicite : un arbre hôte très profond, construit depuis des
    // données, ne doit pas faire déborder la pile d'appels). On
    // teste l'élément, puis ses enfants logiques dans l'ordre —
    // même ordre de résultats que l'ancien parcours récursif
    // (enfants empilés en ordre inverse).
    // Borne de visites du parcours (audit profond 2026-12-05) :
    // GetLogicalChildren est virtuel — un élément hôte hostile
    // (ou un arbre construit depuis des données) peut retourner
    // un cycle ou un énumérateur sans fin ; sans borne, la
    // recherche bouclait pour toujours sur le thread UI. Même
    // politique que FindInnerScrollViewer (100 000) : au-delà,
    // on rend ce qui a été trouvé. Un arbre réel est très loin
    // sous cette borne.
    private const int MaxVisitesRecherche = 1000000;

    private static void Chercher(DependencyObject element, string nom, string? valeur, List<DependencyObject> trouves, bool comparerValeur)
    {
        Stack<DependencyObject> pile = new();
        pile.Push(element);
        int visites = 0;
        while (pile.Count > 0)
        {
            if (++visites > MaxVisitesRecherche)
            {
                Trace.TraceWarning("DataHelper : recherche arrêtée après {0} visites (arbre anormalement grand ou cyclique) — résultats partiels.", MaxVisitesRecherche);
                return;
            }
            DependencyObject courant = pile.Pop();
            // Un seul parse par élément (SEC-37). Comparaison de
            // valeur : la clé doit EXISTER — avant, valeur null
            // matchait tout élément SANS la clé (GetDataValue
            // rend null pour une clé absente, Equals(null, null)
            // vrai) : FindByData(racine, nom, null) rendait tout
            // l'arbre. Une clé absente ne « vaut » rien ; la
            // présence se cherche par FindByDataName.
            Dictionary<string, string> paires = ParseData(GetData(courant));
            if (comparerValeur)
            {
                if (paires.TryGetValue(nom, out string? v) && string.Equals(v, valeur, StringComparison.Ordinal))
                    trouves.Add(courant);
            }
            else if (paires.ContainsKey(nom))
            {
                trouves.Add(courant);
            }
            List<DependencyObject> enfants = new();
            try
            {
                foreach (object enfant in LogicalTreeHelper.GetChildren(courant))
                {
                    if (enfant is DependencyObject dep) enfants.Add(dep);
                }
            }
            catch (Exception)
            {
                // GetLogicalChildren surchargé qui lève (élément
                // hôte hostile) : on saute ses enfants au lieu de
                // planter la recherche (audit profond 2026-12-05).
            }
            for (int i = enfants.Count - 1; i >= 0; i--) pile.Push(enfants[i]);
        }
    }

    // Audit profond 2026-12-05 : si le Data actuel dépasse la
    // borne de lecture, ParseData le relit vide — SetDataValue /
    // RemoveDataValue écraseraient alors toutes les paires
    // existantes sans le dire. On avertit explicitement (le
    // comportement ne change pas : la borne reste la borne).
    private static void AvertirSiDataIllisible(DependencyObject element)
    {
        string? actuel = GetData(element);
        if (actuel != null && actuel.Length > LongueurMaxData)
            Trace.TraceWarning("DataHelper : le Data actuel ({0} caractères) dépasse la borne de lecture ({1}) — ses paires sont illisibles et seront écrasées par cette écriture.", actuel.Length, LongueurMaxData);
    }

    // Chaîne Data -> dictionnaire : borne de longueur, puis
    // routage JSON / ancien format (voir le commentaire de
    // classe). Null / blanc = vide. Au-delà de la borne : échec
    // propre (vide + TraceWarning), les deux formats. Le
    // résultat est mémoïsé par instance de chaîne (CacheParse,
    // SEC-37) et traité en LECTURE SEULE par les appelants :
    // GetAllData rend une copie, SetDataValue /
    // RemoveDataValue copient avant de muter.
    private static Dictionary<string, string> ParseData(string? data)
    {
        if (data == null) return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (data.Length > LongueurMaxData)
        {
            Trace.TraceWarning("DataHelper : chaîne Data de {0} caractères rejetée (borne {1}) — dictionnaire vide.", data.Length, LongueurMaxData);
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
        if (string.IsNullOrWhiteSpace(data)) return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        return CacheParse.GetValue(data, static d => CommenceParMarqueurJson(d) ? ParseDataJson(d) : ParseDataLegacy(d));
    }

    // Routage : on saute les espaces et BOM de tête, puis on
    // reconnaît le marqueur sans tenir compte de la casse et en
    // tolérant les espaces JSON entre ses jetons (« {"format" :
    // "CustomObjectWPF.Data;v... ») — une variante doit échouer
    // proprement dans le lecteur JSON, pas être relue de
    // travers par l'ancien parseur (SEC-37 : avant, un espace
    // après le « : » contournait la détection et l'ancien
    // parseur rendait des clés fantômes). L'acceptation, elle,
    // reste stricte : marqueur compact exact exigé dans
    // ParseDataJson. Preuve qu'aucune sortie de l'ancien
    // écrivain ne passe ici : le marqueur exige un « ; » brut
    // avant tout « = », or l'ancien écrivain échappe les « ; »
    // des noms et valeurs (\;) — le « ; » du marqueur serait
    // échappé dans toute ancienne sortie.
    private static bool CommenceParMarqueurJson(string data)
    {
        int i = DebutApresPrefixes(data);
        if (i >= data.Length || data[i] != '{') return false;
        i++;
        while (i < data.Length && (data[i] == ' ' || data[i] == '\t' || data[i] == '\n' || data[i] == '\r')) i++;
        if (!data.AsSpan(i).StartsWith("\"format\"", StringComparison.OrdinalIgnoreCase)) return false;
        i += "\"format\"".Length;
        while (i < data.Length && (data[i] == ' ' || data[i] == '\t' || data[i] == '\n' || data[i] == '\r')) i++;
        if (i >= data.Length || data[i] != ':') return false;
        i++;
        while (i < data.Length && (data[i] == ' ' || data[i] == '\t' || data[i] == '\n' || data[i] == '\r')) i++;
        return data.AsSpan(i).StartsWith("\"CustomObjectWPF.Data;v", StringComparison.OrdinalIgnoreCase);
    }

    // Position du premier caractère qui n'est ni un espace Unicode
    // ni un BOM (U+FEFF, que char.IsWhiteSpace ne couvre pas).
    private static int DebutApresPrefixes(string data)
    {
        int i = 0;
        while (i < data.Length && (char.IsWhiteSpace(data[i]) || data[i] == '\uFEFF')) i++;
        return i;
    }

    // Échec propre du lecteur JSON : dictionnaire vide +
    // TraceWarning documenté. Jamais d'exception, jamais de
    // résultat partiel. La raison ne contient aucune donnée
    // hostile brute (pas d'injection dans les journaux).
    private static Dictionary<string, string> EchecJson(string raison)
    {
        Trace.TraceWarning("DataHelper : Data JSON rejetée ({0}) — dictionnaire vide.", raison);
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    // Lecteur JSON strict (voir le commentaire de classe) :
    // marqueur au tout début, version v1 exacte, racine =
    // exactement "format" + "data", valeurs toutes des chaînes,
    // aucun doublon exact, profondeur max 8. Clés rognées,
    // valeurs exactes.
    private static Dictionary<string, string> ParseDataJson(string data)
    {
        if (DebutApresPrefixes(data) != 0) return EchecJson("préfixe avant le marqueur JSON");
        // Acceptation stricte (SEC-37) : le routage tolère casse
        // et espaces pour REJETER proprement les variantes ;
        // seul le marqueur compact exact de notre écrivain est
        // accepté. Une variante (espace après le « : », casse,
        // autre version) échoue ici, jamais relue de travers.
        if (!data.StartsWith(PrefixeDetectionJson + "1\"", StringComparison.Ordinal))
            return EchecJson("marqueur JSON non compact ou version inconnue");
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(data, new JsonDocumentOptions
            {
                MaxDepth = 8,
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow
            });
        }
        catch (JsonException ex)
        {
            return EchecJson("JSON invalide (" + ex.Message + ")");
        }
        try
        {
            using (document)
            {
            JsonElement racine = document.RootElement;
            if (racine.ValueKind != JsonValueKind.Object) return EchecJson("racine non objet");
            string? format = null;
            JsonElement donnees = default;
            bool vuFormat = false;
            bool vuData = false;
            foreach (JsonProperty propriete in racine.EnumerateObject())
            {
                if (propriete.NameEquals("format"))
                {
                    if (vuFormat) return EchecJson("propriété format en double");
                    vuFormat = true;
                    if (propriete.Value.ValueKind != JsonValueKind.String) return EchecJson("format non chaîne");
                    format = propriete.Value.GetString();
                }
                else if (propriete.NameEquals("data"))
                {
                    if (vuData) return EchecJson("propriété data en double");
                    vuData = true;
                    donnees = propriete.Value;
                }
                else return EchecJson("propriété racine inattendue");
            }
            if (!vuFormat || !vuData) return EchecJson("propriété format ou data manquante");
            if (!string.Equals(format, FormatJsonV1, StringComparison.Ordinal)) return EchecJson("version de format inconnue");
            if (donnees.ValueKind != JsonValueKind.Object) return EchecJson("data non objet");
            Dictionary<string, string> paires = new(StringComparer.OrdinalIgnoreCase);
            HashSet<string> nomsVus = new(StringComparer.Ordinal);
            foreach (JsonProperty propriete in donnees.EnumerateObject())
            {
                if (!nomsVus.Add(propriete.Name)) return EchecJson("clé en double");
                if (propriete.Value.ValueKind != JsonValueKind.String) return EchecJson("valeur non chaîne");
                string cle = propriete.Name.Trim();
                if (cle.Length == 0) continue;
                paires[cle] = propriete.Value.GetString() ?? string.Empty;
            }
            return paires;
            }
        }
        catch (InvalidOperationException)
        {
            // GetString()/Name matérialisent les chaînes paresseusement :
            // un échappement \uD800 sans surrogate bas fait lever
            // InvalidOperationException à la lecture. Échec propre,
            // comme tout JSON invalide (notre écrivain normalise les
            // surrogates orphelins en U+FFFD : il n'en émet jamais).
            return EchecJson("chaîne JSON illisible (surrogate orphelin)");
        }
    }

    // Ancien parseur (v46-v58), conservé tel quel : comportement
    // bit-à-bit identique pour toute chaîne ancien format sous la
    // borne de longueur. "groupe=menu;priorite=1" -> dictionnaire.
    // On coupe sur les « ; » non échappés, puis sur le PREMIER
    // « = » non échappé (la valeur peut en contenir), on rogne les
    // espaces de mise en forme, on ignore les morceaux vides.
    // Les noms sont insensibles à la casse. Échappement v57 : voir
    // le commentaire de classe. Une ancienne chaîne sans séquence
    // reconnue se relit exactement comme avant l'échappement.
    private static Dictionary<string, string> ParseDataLegacy(string? data)
    {
        Dictionary<string, string> paires = new(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(data)) return paires;
        foreach (string morceau in SplitUnescaped(data, ';'))
        {
            if (string.IsNullOrWhiteSpace(morceau)) continue;
            int egal = IndexOfUnescaped(morceau, '=');
            if (egal < 0)
            {
                string cle = UnescapeData(morceau.Trim()).Trim();
                if (cle.Length > 0) paires[cle] = string.Empty;
            }
            else
            {
                string cle = UnescapeData(morceau.Substring(0, egal).Trim()).Trim();
                // Valeur : on rogne les espaces de mise en forme
                // du texte brut, puis on décode — les espaces
                // échappés (\s) en début / fin survivent au
                // décodage, donc les espaces significatifs d'une
                // valeur sont préservés (correctif v57, C27).
                string valeur = UnescapeData(morceau.Substring(egal + 1).Trim());
                if (cle.Length > 0) paires[cle] = valeur;
            }
        }
        return paires;
    }

    // Coupe sur les séparateurs NON échappés : un « ; » précédé
    // d'une séquence reconnue (\;, mais aussi \\ qui consomme
    // l'antislash) ne coupe pas. Un « \ » non reconnu est
    // littéral : le caractère qui le suit compte normalement.
    private static List<string> SplitUnescaped(string texte, char separateur)
    {
        List<string> morceaux = new();
        int debut = 0;
        int i = 0;
        while (i < texte.Length)
        {
            if (texte[i] == '\\' && TryEscapeLength(texte, i, out int longueur))
            {
                i += longueur;
                continue;
            }
            if (texte[i] == separateur)
            {
                morceaux.Add(texte.Substring(debut, i - debut));
                debut = i + 1;
            }
            i++;
        }
        morceaux.Add(texte.Substring(debut));
        return morceaux;
    }

    // Position du premier caractère NON échappé (-1 si absent) :
    // même règle que SplitUnescaped, pour le « = » nom / valeur.
    private static int IndexOfUnescaped(string texte, char cherche)
    {
        int i = 0;
        while (i < texte.Length)
        {
            if (texte[i] == '\\' && TryEscapeLength(texte, i, out int longueur))
            {
                i += longueur;
                continue;
            }
            if (texte[i] == cherche) return i;
            i++;
        }
        return -1;
    }

    // Longueur d'une séquence d'échappement reconnue à la
    // position i (texte[i] == '\\') : 2 pour \\ \; \= \n \r \t
    // \s, 6 pour \uXXXX (4 chiffres hexadécimaux). Faux si le
    // « \ » ne commence pas une séquence reconnue : il reste
    // alors littéral (rétrocompatibilité).
    private static bool TryEscapeLength(string texte, int i, out int longueur)
    {
        longueur = 0;
        if (i + 1 >= texte.Length) return false;
        char suivant = texte[i + 1];
        if (suivant == '\\' || suivant == ';' || suivant == '='
            || suivant == 'n' || suivant == 'r' || suivant == 't'
            || suivant == 's')
        {
            longueur = 2;
            return true;
        }
        if (suivant == 'u' && i + 5 < texte.Length
            && IsHex(texte[i + 2]) && IsHex(texte[i + 3])
            && IsHex(texte[i + 4]) && IsHex(texte[i + 5]))
        {
            longueur = 6;
            return true;
        }
        return false;
    }

    private static bool IsHex(char c)
    {
        return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
    }

    // Décode les séquences reconnues (voir TryEscapeLength). Un
    // « \ » non reconnu reste littéral, caractère suivant
    // compris : "C:\path" se décode en "C:\path".
    private static string UnescapeData(string texte)
    {
        if (texte.IndexOf('\\') < 0) return texte;
        StringBuilder sb = new(texte.Length);
        int i = 0;
        while (i < texte.Length)
        {
            if (texte[i] == '\\' && TryEscapeLength(texte, i, out int longueur))
            {
                char code = texte[i + 1];
                sb.Append(code switch
                {
                    '\\' => '\\',
                    ';' => ';',
                    '=' => '=',
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    's' => ' ',
                    'u' => (char)Convert.ToInt32(texte.Substring(i + 2, 4), 16),
                    _ => code
                });
                i += longueur;
            }
            else
            {
                sb.Append(texte[i]);
                i++;
            }
        }
        return sb.ToString();
    }

    // Dictionnaire -> JSON v59 (null si vide, ce qui efface la
    // propriété attachée). Écrivain manuel Utf8JsonWriter : aucun
    // sérialiseur par réflexion, les clés/valeurs passent par
    // l'échappement JSON standard (guillemets, antislash,
    // contrôles) — un « ; » ou un « = » dans un nom ou une valeur
    // ne corrompt plus rien, et les espaces de bord des valeurs
    // survivent tels quels. L'ancien écrivain (échappement \ \;
    // \=) est retiré : son format reste lu par ParseDataLegacy.
    private static string? SerializeData(Dictionary<string, string> paires)
    {
        if (paires.Count == 0) return null;
        ArrayBufferWriter<byte> tampon = new();
        using (Utf8JsonWriter ecrivain = new(tampon, new JsonWriterOptions { Encoder = EncodeurJson }))
        {
            ecrivain.WriteStartObject();
            ecrivain.WriteString("format", FormatJsonV1);
            ecrivain.WriteStartObject("data");
            foreach (KeyValuePair<string, string> paire in paires)
                ecrivain.WriteString(paire.Key, paire.Value);
            ecrivain.WriteEndObject();
            ecrivain.WriteEndObject();
            ecrivain.Flush();
        }
        string resultat = Encoding.UTF8.GetString(tampon.WrittenSpan);
        if (resultat.Length > LongueurMaxData)
            Trace.TraceWarning("DataHelper : Data JSON de {0} caractères écrite au-delà de la borne de lecture ({1}) — elle sera relue vide.", resultat.Length, LongueurMaxData);
        return resultat;
    }

}
