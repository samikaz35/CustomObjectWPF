// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de DataHelper.cs:220 le 2026-12-01 — adaptations : verbatim (visibilité public).
// Extrait de DataHelper.cs:245 le 2026-12-01 — adaptations : verbatim (visibilité public).
// Extrait de DataHelper.cs:116 le 2026-12-01 — adaptations : corps de GetDataValue : la chaîne attachée (GetData(element)) devient le paramètre data ; le garde élément null est retiré (pas d'élément ici).
// Extrait de DataHelper.cs:127 le 2026-12-01 — adaptations : corps de SetDataValue : SetData(element, ...) -> retour de la nouvelle chaîne ; nom vide -> retourne data inchangée (l'original ne touche à rien).
// Extrait de DataHelper.cs:139 le 2026-12-01 — adaptations : corps de RemoveDataValue : SetData(element, ...) -> paramètre out nouveauData (inchangé quand le retour est faux, comme l'original).
// Extrait de DataHelper.cs:157 le 2026-12-01 — adaptations : corps de HasDataValue : GetData(element) -> paramètre data.
// Extrait de DataHelper.cs:84 le 2026-12-01 — adaptations : corps de OnDataChanged tronqué après le calcul de 'changees' : le déclenchement de l'événement DataChanged (qui suit dans l'original) est remplacé par le retour de la liste des clés changées (0 = pas d'événement, 1 = événement précis, >1 = événement global).

#nullable enable

using System;
using System.Collections.Generic;

namespace StressConsole.Extractions;

public static class DataHelperExtrait
{
    public static Dictionary<string, string> ParseData(string? data)
    {
        Dictionary<string, string> paires = new(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(data)) return paires;
        foreach (string morceau in data.Split(';'))
        {
            if (string.IsNullOrWhiteSpace(morceau)) continue;
            int egal = morceau.IndexOf('=');
            if (egal < 0)
            {
                string cle = morceau.Trim();
                if (cle.Length > 0) paires[cle] = string.Empty;
            }
            else
            {
                string cle = morceau.Substring(0, egal).Trim();
                string valeur = morceau.Substring(egal + 1).Trim();
                if (cle.Length > 0) paires[cle] = valeur;
            }
        }
        return paires;
    }
    public static string? SerializeData(Dictionary<string, string> paires)
    {
        if (paires.Count == 0) return null;
        List<string> morceaux = new();
        foreach (KeyValuePair<string, string> paire in paires)
            morceaux.Add(paire.Key + "=" + paire.Value);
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
