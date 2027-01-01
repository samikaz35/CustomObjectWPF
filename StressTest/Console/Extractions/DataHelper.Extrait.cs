// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de DataHelper.cs:236 le 2027-01-01 — adaptations : borne de lecture v59 (1 000 000 caractères, les deux formats), verbatim sauf visibilité.
// Extrait de DataHelper.cs:242 le 2027-01-01 — adaptations : préfixe de routage JSON v59, verbatim sauf visibilité.
// Extrait de DataHelper.cs:245 le 2027-01-01 — adaptations : version de format JSON v59, verbatim sauf visibilité.
// Extrait de DataHelper.cs:256 le 2027-01-01 — adaptations : encodeur JSON paresseux réessayable v0.2.3 (UnicodeRanges.All), verbatim sauf visibilité.
// Extrait de DataHelper.cs:272 le 2027-01-01 — adaptations : cache de parse par instance de chaîne (SEC-37), verbatim sauf visibilité.
// Extrait de DataHelper.cs:586 le 2027-01-01 — adaptations : dispatch v59 : borne de longueur, routage JSON/ancien format, résultat mémoïsé par instance (SEC-37) ; verbatim sauf visibilité.
// Extrait de DataHelper.cs:634 le 2027-01-01 — adaptations : routage JSON v59 (objet JSON Data détectable + garde legacy premier séparateur, SEC-37 run 23:47), verbatim sauf visibilité.
// Extrait de DataHelper.cs:685 le 2027-01-01 — adaptations : verbatim sauf visibilité (clés format/data, casse ignorée, SEC-37 re-vérification 2026-12-06).
// Extrait de DataHelper.cs:689 le 2027-01-01 — adaptations : verbatim sauf visibilité.
// Extrait de DataHelper.cs:701 le 2027-01-01 — adaptations : verbatim sauf visibilité (décodage borné des clés JSON, échappements unicode compris, SEC-37 re-vérification 2026-12-06).
// Extrait de DataHelper.cs:746 le 2027-01-01 — adaptations : verbatim sauf visibilité (lecture hexadécimale bornée des échappements unicode).
// Extrait de DataHelper.cs:771 le 2027-01-01 — adaptations : verbatim sauf visibilité (saut borné 8 192 vers la 2e clé).
// Extrait de DataHelper.cs:810 le 2027-01-01 — adaptations : verbatim sauf visibilité (espaces Unicode + BOM U+FEFF).
// Extrait de DataHelper.cs:821 le 2027-01-01 — adaptations : échec propre v59 (vide + TraceWarning), verbatim sauf visibilité.
// Extrait de DataHelper.cs:832 le 2027-01-01 — adaptations : lecteur JSON strict v59 (System.Text.Json, MaxDepth 8), verbatim sauf visibilité.
// Extrait de DataHelper.cs:928 le 2027-01-01 — adaptations : ancien parseur v46-v58 renommé ParseDataLegacy en v59 : corps bit-à-bit identique à l'ancien ParseData ; SplitUnescaped/IndexOfUnescaped/UnescapeData sont extraits ci-dessous (v57).
// Extrait de DataHelper.cs:960 le 2027-01-01 — adaptations : verbatim sauf visibilité (échappement v57, C7/C16).
// Extrait de DataHelper.cs:985 le 2027-01-01 — adaptations : verbatim sauf visibilité (échappement v57).
// Extrait de DataHelper.cs:1006 le 2027-01-01 — adaptations : verbatim sauf visibilité (séquences reconnues \ \; \= \n \r \t \s \uXXXX).
// Extrait de DataHelper.cs:1028 le 2027-01-01 — adaptations : verbatim sauf visibilité.
// Extrait de DataHelper.cs:1036 le 2027-01-01 — adaptations : verbatim sauf visibilité (décodage v57 : un antislash non reconnu reste littéral, rétrocompatibilité).
// Extrait de DataHelper.cs:1077 le 2027-01-01 — adaptations : écrivain JSON v59 (Utf8JsonWriter manuel), verbatim sauf visibilité.
// Extrait de DataHelper.cs:321 le 2027-01-01 — adaptations : corps de GetDataValue : la chaîne attachée (GetData(element)) devient le paramètre data ; le garde élément null est retiré (pas d'élément ici).
// Extrait de DataHelper.cs:343 le 2027-01-01 — adaptations : corps de SetDataValue : SetData(element, ...) -> retour de la nouvelle chaîne ; nom vide -> retourne data inchangée (l'original ne touche à rien).
// Extrait de DataHelper.cs:367 le 2027-01-01 — adaptations : corps de RemoveDataValue : SetData(element, ...) -> paramètre out nouveauData (inchangé quand le retour est faux, comme l'original).
// Extrait de DataHelper.cs:408 le 2027-01-01 — adaptations : corps de HasDataValue : GetData(element) -> paramètre data.
// Extrait de DataHelper.cs:278 le 2027-01-01 — adaptations : corps de OnDataChanged tronqué après le calcul de 'changees' : le déclenchement de l'événement DataChanged (qui suit dans l'original) est remplacé par le retour de la liste des clés changées (0 = pas d'événement, 1 = événement précis, >1 = événement global).

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace StressConsole.Extractions;

public static class DataHelperExtrait
{
    public const int LongueurMaxData = 1000000;
    public const string PrefixeDetectionJson = "{\"format\":\"CustomObjectWPF.Data;v";
    public const string FormatJsonV1 = "CustomObjectWPF.Data;v1";
    public static volatile JavaScriptEncoder? _encodeurJson;
    public static JavaScriptEncoder EncodeurJson =>
        _encodeurJson ??= JavaScriptEncoder.Create(UnicodeRanges.All);
    public static readonly ConditionalWeakTable<string, Dictionary<string, string>> CacheParse = new();
    public static Dictionary<string, string> ParseData(string? data)
    {
        if (data == null) return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        return CacheParse.GetValue(data, static d =>
        {
            if (d.Length > LongueurMaxData)
            {
                Trace.TraceWarning("DataHelper : chaîne Data de {0} caractères rejetée (borne {1}) — dictionnaire vide.", d.Length, LongueurMaxData);
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
            if (string.IsNullOrWhiteSpace(d)) return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            return CommenceCommeObjetJsonData(d) ? ParseDataJson(d) : ParseDataLegacy(d);
        });
    }
    public static bool CommenceCommeObjetJsonData(string data)
    {
        int i = DebutApresPrefixes(data);
        if (i >= data.Length || data[i] != '{') return false;
        i++;
        SauterEspacesJson(data, ref i);
        // Clés DÉCODÉES (re-vérification 2026-12-06, SEC-37) :
        // la lecture littérale « "format" » laissait passer
        // une clé échappée ({"\u0066ormat":...}) vers le
        // parseur legacy, qui fabriquait des paires poubelle
        // au lieu du rejet en bloc. Les deux premières clés
        // sont décodées (échappements JSON, borné) : l'ancien
        // écrivain double les antislashs, donc un \u0066
        // simple ne peut pas venir de lui (décodé, il donne
        // un antislash littéral, jamais « format »), et la
        // garde legacy ci-dessous protège toujours les
        // collisions de noms écrits à la main.
        string? cle = LireCleJson(data, ref i);
        if (cle == null) return false;
        if (!EstCleDataJson(cle))
        {
            SauterEspacesJson(data, ref i);
            if (i >= data.Length || data[i] != ':') return false;
            i++;
            if (!SauterValeurJson(data, ref i)) return false;
            SauterEspacesJson(data, ref i);
            if (i >= data.Length || data[i] != ',') return false;
            i++;
            SauterEspacesJson(data, ref i);
            cle = LireCleJson(data, ref i);
            if (cle == null || !EstCleDataJson(cle)) return false;
        }
        SauterEspacesJson(data, ref i);
        if (i >= data.Length || data[i] != ':') return false;
        // Garde legacy : premier séparateur non échappé.
        // « = » d'abord = sortie legacy possible, on ne route
        // pas ; « ; » d'abord ou aucun « = » = l'ancien
        // écrivain ne peut pas avoir produit ce texte.
        for (int j = 0; j < data.Length; j++)
        {
            if (data[j] == '\\' && TryEscapeLength(data, j, out int longueur))
            {
                j += longueur - 1;
                continue;
            }
            if (data[j] == '=') return false;
            if (data[j] == ';') return true;
        }
        return true;
    }
    public static bool EstCleDataJson(string cle)
        => string.Equals(cle, "format", StringComparison.OrdinalIgnoreCase)
            || string.Equals(cle, "data", StringComparison.OrdinalIgnoreCase);
    public static void SauterEspacesJson(string data, ref int i)
    {
        while (i < data.Length && (data[i] == ' ' || data[i] == '\t' || data[i] == '\n' || data[i] == '\r')) i++;
    }
    public static string? LireCleJson(string data, ref int i)
    {
        if (i >= data.Length || data[i] != '"') return null;
        i++;
        int debut = i;
        var sb = new System.Text.StringBuilder();
        while (i < data.Length)
        {
            if (i - debut > 512 || sb.Length > 64) return null;
            char c = data[i];
            if (c == '"') { i++; return sb.ToString(); }
            if (c < 0x20) return null;
            if (c != '\\') { sb.Append(c); i++; continue; }
            i++;
            if (i >= data.Length) return null;
            switch (data[i])
            {
                case '"': sb.Append('"'); i++; break;
                case '\\': sb.Append('\\'); i++; break;
                case '/': sb.Append('/'); i++; break;
                case 'b': sb.Append('\b'); i++; break;
                case 'f': sb.Append('\f'); i++; break;
                case 'n': sb.Append('\n'); i++; break;
                case 'r': sb.Append('\r'); i++; break;
                case 't': sb.Append('\t'); i++; break;
                case 'u':
                    if (!LireHex4(data, i + 1, out int code)) return null;
                    i += 5;
                    if (code >= 0xD800 && code <= 0xDBFF
                        && i + 1 < data.Length && data[i] == '\\' && data[i + 1] == 'u'
                        && LireHex4(data, i + 2, out int bas)
                        && bas >= 0xDC00 && bas <= 0xDFFF)
                    {
                        sb.Append((char)code);
                        sb.Append((char)bas);
                        i += 6;
                    }
                    else sb.Append((char)code);
                    break;
                default: return null;
            }
        }
        return null;
    }
    public static bool LireHex4(string data, int debut, out int code)
    {
        code = 0;
        if (debut + 4 > data.Length) return false;
        for (int k = 0; k < 4; k++)
        {
            char c = data[debut + k];
            int v = c switch
            {
                >= '0' and <= '9' => c - '0',
                >= 'a' and <= 'f' => c - 'a' + 10,
                >= 'A' and <= 'F' => c - 'A' + 10,
                _ => -1
            };
            if (v < 0) return false;
            code = (code << 4) | v;
        }
        return true;
    }
    public static bool SauterValeurJson(string data, ref int i)
    {
        SauterEspacesJson(data, ref i);
        int debut = i;
        int profondeur = 0;
        while (i < data.Length)
        {
            if (i - debut > 8192) return false;
            char c = data[i];
            if (c == '"')
            {
                i++;
                while (i < data.Length && data[i] != '"')
                {
                    if (data[i] == '\\') i++;
                    i++;
                }
                if (i >= data.Length) return false;
                i++;
                if (profondeur == 0) return true;
                continue;
            }
            if (c == '{' || c == '[') { profondeur++; i++; continue; }
            if (c == '}' || c == ']')
            {
                if (profondeur == 0) return true;
                profondeur--;
                i++;
                if (profondeur == 0) return true;
                continue;
            }
            if (c == ',' && profondeur == 0) return true;
            i++;
        }
        return profondeur == 0;
    }
    public static int DebutApresPrefixes(string data)
    {
        int i = 0;
        while (i < data.Length && (char.IsWhiteSpace(data[i]) || data[i] == '\uFEFF')) i++;
        return i;
    }
    public static Dictionary<string, string> EchecJson(string raison)
    {
        Trace.TraceWarning("DataHelper : Data JSON rejetée ({0}) — dictionnaire vide.", raison);
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }
    public static Dictionary<string, string> ParseDataJson(string data)
    {
        if (DebutApresPrefixes(data) != 0) return EchecJson("préfixe avant le marqueur JSON");
        // Acceptation stricte (SEC-37) : le routage reconnaît
        // toute forme d'objet JSON Data pour REJETER proprement
        // les variantes ; seul le marqueur compact exact de
        // notre écrivain est accepté. Une variante (espace
        // après le « : », casse, autre version, format
        // non-chaîne ou manquant) échoue ici, jamais relue de
        // travers.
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
            return EchecJson("JSON invalide (ligne " + ex.LineNumber + ", position " + ex.BytePositionInLine + ")");
        }
        catch (Exception ex) when (ex is System.IO.FileLoadException
            or System.IO.FileNotFoundException or BadImageFormatException)
        {
            // Assembly JSON absente chez l'hôte net472 (audit F3) :
            // lecture fermée sans exception, contrat de la classe.
            return EchecJson("assembly JSON absente");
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
    public static Dictionary<string, string> ParseDataLegacy(string? data)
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
    public static List<string> SplitUnescaped(string texte, char separateur)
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
    public static int IndexOfUnescaped(string texte, char cherche)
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
    public static bool TryEscapeLength(string texte, int i, out int longueur)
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
    public static bool IsHex(char c)
    {
        return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
    }
    public static string UnescapeData(string texte)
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
    // Référence ancien écrivain (v57), copie FIGÉE : la librairie
    // ne contient plus cet écrivain depuis v59 (SerializeData écrit
    // du JSON) ; ces deux méthodes servent aux tests différentiels
    // (générer des sorties de l'ancien écrivain et prouver qu'elles
    // ne sont jamais détectées JSON). Corps verbatim v57, seul le
    // nom SerializeDataLegacy distingue la référence.
    public static string EscapeData(string texte)
    {
        int debut = 0;
        while (debut < texte.Length && char.IsWhiteSpace(texte[debut])) debut++;
        int fin = texte.Length - 1;
        while (fin >= debut && char.IsWhiteSpace(texte[fin])) fin--;
        StringBuilder sb = new(texte.Length);
        for (int i = 0; i < texte.Length; i++)
        {
            char c = texte[i];
            bool bord = i < debut || i > fin;
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case ';': sb.Append("\\;"); break;
                case '=': sb.Append("\\="); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case ' ' when bord: sb.Append("\\s"); break;
                default:
                    if (bord && char.IsWhiteSpace(c))
                        sb.Append("\\u").Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
                    else
                        sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }
    public static string? SerializeDataLegacy(Dictionary<string, string> paires)
    {
        if (paires.Count == 0) return null;
        List<string> morceaux = new();
        foreach (KeyValuePair<string, string> paire in paires)
            morceaux.Add(EscapeData(paire.Key) + "=" + EscapeData(paire.Value));
        return string.Join(";", morceaux);
    }
    public static string? SerializeData(Dictionary<string, string> paires)
    {
        if (paires.Count == 0) return null;
        using MemoryStream tampon = new();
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
        string resultat = Encoding.UTF8.GetString(tampon.ToArray());
        if (resultat.Length > LongueurMaxData)
            Trace.TraceWarning("DataHelper : Data JSON de {0} caractères écrite au-delà de la borne de lecture ({1}) — elle sera relue vide.", resultat.Length, LongueurMaxData);
        return resultat;
    }
    public static string? GetDataValue(string? data, string name)
    {
                if (string.IsNullOrWhiteSpace(name)) return null;
        return ParseData(data).TryGetValue(name.Trim(), out string? valeur) ? valeur : null;
        }
    public static string? SetDataValue(string? data, string name, string? value)
    {
                if (string.IsNullOrWhiteSpace(name)) return data;
                Dictionary<string, string> paires = new(ParseData(data), StringComparer.OrdinalIgnoreCase);
        paires[name.Trim()] = value ?? string.Empty;
        return SerializeData(paires);
        }
    public static bool RemoveDataValue(string? data, string name, out string? nouveauData)
    {
        nouveauData = data;
        if (string.IsNullOrWhiteSpace(name)) return false;
                Dictionary<string, string> paires = new(ParseData(data), StringComparer.OrdinalIgnoreCase);
        if (!paires.Remove(name.Trim())) return false;
        nouveauData = SerializeData(paires);
        return true;
        }
    public static bool HasDataValue(string? data, string name)
    {
                if (string.IsNullOrWhiteSpace(name)) return false;
        return ParseData(data).ContainsKey(name.Trim());
        }
    public static List<string> ClesChangees(string? ancienData, string? nouveauData)
    {
        Dictionary<string, string> ancien = ParseData(ancienData);
        Dictionary<string, string> nouveau = ParseData(nouveauData);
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
        return changees;
        }
}
