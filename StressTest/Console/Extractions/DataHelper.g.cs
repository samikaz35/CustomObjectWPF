// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de DataHelper.cs:247 le 2026-12-01 — adaptations : verbatim (visibilité public) ; SplitUnescaped/IndexOfUnescaped/UnescapeData sont extraits ci-dessous (v57).
// Extrait de DataHelper.cs:279 le 2026-12-01 — adaptations : verbatim sauf visibilité (échappement v57, C7/C16).
// Extrait de DataHelper.cs:304 le 2026-12-01 — adaptations : verbatim sauf visibilité (échappement v57).
// Extrait de DataHelper.cs:325 le 2026-12-01 — adaptations : verbatim sauf visibilité (séquences reconnues \ \; \= \n \r \t \s \uXXXX).
// Extrait de DataHelper.cs:347 le 2026-12-01 — adaptations : verbatim sauf visibilité.
// Extrait de DataHelper.cs:355 le 2026-12-01 — adaptations : verbatim sauf visibilité (décodage v57 : un antislash non reconnu reste littéral, rétrocompatibilité).
// Extrait de DataHelper.cs:395 le 2026-12-01 — adaptations : verbatim sauf visibilité (encodage v57 : séparateurs et retours échappés partout, espaces de bord en \s / \uXXXX).
// Extrait de DataHelper.cs:431 le 2026-12-01 — adaptations : verbatim (visibilité public) ; EscapeData est extrait ci-dessus.
// Extrait de DataHelper.cs:139 le 2026-12-01 — adaptations : corps de GetDataValue : la chaîne attachée (GetData(element)) devient le paramètre data ; le garde élément null est retiré (pas d'élément ici).
// Extrait de DataHelper.cs:150 le 2026-12-01 — adaptations : corps de SetDataValue : SetData(element, ...) -> retour de la nouvelle chaîne ; nom vide -> retourne data inchangée (l'original ne touche à rien).
// Extrait de DataHelper.cs:162 le 2026-12-01 — adaptations : corps de RemoveDataValue : SetData(element, ...) -> paramètre out nouveauData (inchangé quand le retour est faux, comme l'original).
// Extrait de DataHelper.cs:180 le 2026-12-01 — adaptations : corps de HasDataValue : GetData(element) -> paramètre data.
// Extrait de DataHelper.cs:107 le 2026-12-01 — adaptations : corps de OnDataChanged tronqué après le calcul de 'changees' : le déclenchement de l'événement DataChanged (qui suit dans l'original) est remplacé par le retour de la liste des clés changées (0 = pas d'événement, 1 = événement précis, >1 = événement global).

#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace StressConsole.Extractions;

public static class DataHelperExtrait
{
    public static Dictionary<string, string> ParseData(string? data)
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
    public static string? SerializeData(Dictionary<string, string> paires)
    {
        if (paires.Count == 0) return null;
        List<string> morceaux = new();
        foreach (KeyValuePair<string, string> paire in paires)
            morceaux.Add(EscapeData(paire.Key) + "=" + EscapeData(paire.Value));
        return string.Join(";", morceaux);
    }
    public static string? GetDataValue(string? data, string name)
    {
                if (string.IsNullOrWhiteSpace(name)) return null;
        return ParseData(data).TryGetValue(name.Trim(), out string? valeur) ? valeur : null;
        }
    public static string? SetDataValue(string? data, string name, string? value)
    {
                if (string.IsNullOrWhiteSpace(name)) return data;
        Dictionary<string, string> paires = ParseData(data);
        paires[name.Trim()] = value ?? string.Empty;
        return SerializeData(paires);
        }
    public static bool RemoveDataValue(string? data, string name, out string? nouveauData)
    {
        nouveauData = data;
        if (string.IsNullOrWhiteSpace(name)) return false;
        Dictionary<string, string> paires = ParseData(data);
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
