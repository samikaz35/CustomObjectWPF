// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ListBoxCustom.cs:980 le 2026-12-05 — adaptations : verbatim sauf visibilité (résolution de chemin sur l'item : pointés, indexeurs, getters gardés, v58).
// Extrait de ListBoxCustom.cs:1022 le 2026-12-05 — adaptations : verbatim sauf visibilité.
// Extrait de ListBoxCustom.cs:1033 le 2026-12-05 — adaptations : verbatim sauf visibilité (propriété publique, repli dictionnaire, getter qui lève -> refusé).
// Extrait de ListBoxCustom.cs:1061 le 2026-12-05 — adaptations : verbatim sauf visibilité (IList, IDictionary, indexeur Item).
// Extrait de ListBoxCustom.cs:1105 le 2026-12-05 — adaptations : verbatim sauf visibilité.
// Extrait de ListBoxCustom.cs:1150 le 2026-12-05 — adaptations : verbatim sauf visibilité (valeur -> texte, ToString gardé).

#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace StressConsole.Extractions;

public static class ListBoxBadgeExtrait
{
    public static bool EssayerResoudreValeurBadge(object? source, string? chemin, out object? valeur)
    {
        valeur = null;
        if (source == null) return false;
        if (string.IsNullOrWhiteSpace(chemin)) return false;
        string p = chemin.Trim();
        if (p == ".")
        {
            valeur = source;
            return true;
        }
        object? courant = source;
        int i = 0;
        while (i < p.Length)
        {
            if (courant == null) return false;
            if (p[i] == '.')
            {
                i++;
                continue;
            }
            if (p[i] == '[')
            {
                int j = p.IndexOf(']', i);
                if (j < 0) return false;
                object cle = AnalyserCleBadge(p.Substring(i + 1, j - i - 1));
                courant = ResoudreIndexBadge(courant, cle, out bool okIndex);
                if (!okIndex) return false;
                i = j + 1;
                continue;
            }
            int debut = i;
            while (i < p.Length && p[i] != '.' && p[i] != '[') i++;
            string nom = p.Substring(debut, i - debut).Trim();
            if (nom.Length == 0) return false;
            courant = ResoudreProprieteBadge(courant, nom, out bool okProp);
            if (!okProp) return false;
        }
        valeur = courant;
        return true;
    }
    public static object AnalyserCleBadge(string brut)
    {
        string cle = brut.Trim();
        if (cle.Length >= 2
            && ((cle[0] == '\'' && cle[cle.Length - 1] == '\'')
                || (cle[0] == '"' && cle[cle.Length - 1] == '"')))
            return cle.Substring(1, cle.Length - 2);
        if (int.TryParse(cle, out int nombre)) return nombre;
        return cle;
    }
    public static object? ResoudreProprieteBadge(object courant, string nom, out bool ok)
    {
        ok = false;
        try
        {
            PropertyInfo? prop = courant.GetType().GetProperty(nom, BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanRead && prop.GetIndexParameters().Length == 0)
            {
                ok = true;
                return prop.GetValue(courant);
            }
            // Repli dictionnaire : "Nom" sur un IDictionary lit la clé.
            if (courant is IDictionary dictionnaire && dictionnaire.Contains(nom))
            {
                ok = true;
                return dictionnaire[nom];
            }
            return null;
        }
        catch
        {
            // Getter qui lève, propriété ambiguë (masquage)... :
            // résolution refusée, pastille cachée, pas de crash.
            ok = false;
            return null;
        }
    }
    public static object? ResoudreIndexBadge(object courant, object cle, out bool ok)
    {
        ok = false;
        try
        {
            if (courant is IList liste && cle is int index)
            {
                if (index < 0 || index >= liste.Count) return null;
                ok = true;
                return liste[index];
            }
            if (courant is IDictionary dictionnaire)
            {
                if (!dictionnaire.Contains(cle)) return null;
                ok = true;
                return dictionnaire[cle];
            }
            foreach (PropertyInfo prop in courant.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                ParameterInfo[] parametres = prop.GetIndexParameters();
                if (parametres.Length != 1 || !prop.CanRead) continue;
                object? argument = ConvertirCleBadge(cle, parametres[0].ParameterType, out bool convertible);
                if (!convertible) continue;
                try
                {
                    object? resultat = prop.GetValue(courant, new[] { argument });
                    ok = true;
                    return resultat;
                }
                catch
                {
                    // Indexeur qui lève (hors bornes, clé absente) :
                    // on essaie le suivant, sinon résolution refusée.
                }
            }
            return null;
        }
        catch
        {
            ok = false;
            return null;
        }
    }
    public static object? ConvertirCleBadge(object cle, Type typeCible, out bool convertible)
    {
        convertible = false;
        if (typeCible == typeof(object) || typeCible.IsInstanceOfType(cle))
        {
            convertible = true;
            return cle;
        }
        if (typeCible == typeof(string))
        {
            // Garde locale (audit 2026-12-05) : l'appelant
            // (ResoudreIndexBadge) enveloppe déjà tout son corps
            // dans un try/catch et la clé vient d'AnalyserCleBadge
            // (chaîne ou int boxé, ToString sûrs) — la garde rend
            // la fonction sûre par elle-même, sans dépendre de
            // l'appelant.
            try
            {
                string? texteCle = cle.ToString();
                convertible = texteCle != null;
                return texteCle;
            }
            catch
            {
                convertible = false;
                return null;
            }
        }
        if (typeCible == typeof(int) && cle is string texte && int.TryParse(texte, out int nombre))
        {
            convertible = true;
            return nombre;
        }
        if (typeCible == typeof(long) && cle is int petit)
        {
            convertible = true;
            return (long)petit;
        }
        return null;
    }
    public static string? ConvertirValeurBadge(object? valeur)
    {
        try
        {
            return valeur switch
            {
                null => null,
                string s => s,
                _ => valeur.ToString()
            };
        }
        catch
        {
            return null;
        }
    }
}
