// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ListBoxCustom.cs:1229 le 2026-12-06 — adaptations : verbatim sauf visibilité (résolution de chemin sur l'item : pointés, indexeurs, getters gardés, v58).
// Extrait de ListBoxCustom.cs:1279 le 2026-12-06 — adaptations : verbatim sauf visibilité.
// Extrait de ListBoxCustom.cs:1331 le 2026-12-06 — adaptations : verbatim sauf visibilité (recherche PropertyInfo, repli masquage new -> plus dérivée, audit 2026-12-05).
// Extrait de ListBoxCustom.cs:1297 le 2026-12-06 — adaptations : verbatim sauf visibilité (propriété publique cachée par (type, nom), repli dictionnaire, getter qui lève -> refusé).
// Extrait de ListBoxCustom.cs:1359 le 2026-12-06 — adaptations : verbatim sauf visibilité (IList, IDictionary, indexeur Item).
// Extrait de ListBoxCustom.cs:1403 le 2026-12-06 — adaptations : verbatim sauf visibilité.
// Extrait de ListBoxCustom.cs:1448 le 2026-12-06 — adaptations : verbatim sauf visibilité (valeur -> texte, ToString gardé).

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
        if (!BornesExtrait.CheminValide(p)) return false;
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
                // '.' final ou doublé (audit exhaustif
                // 2026-12-05) : le Binding WPF refuse ces chemins
                // — la résolution directe ne doit pas réussir là
                // où le Binding échoue, sinon la pastille
                // s'affiche par le filet mais ne suit jamais
                // INPC. Après un '.', il faut un nom ou '['.
                if (i + 1 >= p.Length || p[i + 1] == '.') return false;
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
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(System.Type Type, string Nom), System.Reflection.PropertyInfo?> _cacheProprietesBadge = new();
    public static PropertyInfo? ChercherProprieteBadge(Type type, string nom)
    {
        try
        {
            PropertyInfo? prop = type.GetProperty(nom, BindingFlags.Public | BindingFlags.Instance);
            return prop != null && prop.CanRead && prop.GetIndexParameters().Length == 0 ? prop : null;
        }
        catch (AmbiguousMatchException)
        {
            // Masquage (new) : GetProperty lève. Repli (audit
            // exhaustif 2026-12-05, parité ComboBoxCustom) : la
            // propriété lisible non-indexeur du type le plus
            // dérivé, au lieu de refuser la résolution.
            PropertyInfo? meilleure = null;
            foreach (PropertyInfo candidate in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (candidate.Name != nom || !candidate.CanRead || candidate.GetIndexParameters().Length != 0) continue;
                if (meilleure == null
                    || (candidate.DeclaringType != null && meilleure.DeclaringType != null
                        && meilleure.DeclaringType.IsAssignableFrom(candidate.DeclaringType)))
                {
                    meilleure = candidate;
                }
            }
            return meilleure;
        }
    }
    public static object? ResoudreProprieteBadge(object courant, string nom, out bool ok)
    {
        ok = false;
        try
        {
            Type type = courant.GetType();
            if (!_cacheProprietesBadge.TryGetValue((type, nom), out PropertyInfo? prop))
            {
                prop = ChercherProprieteBadge(type, nom);
                BornesExtrait.PurgerSiPlein(_cacheProprietesBadge, BornesExtrait.SeuilPurgeCacheChemin);
                _cacheProprietesBadge[(type, nom)] = prop;
            }
            if (prop != null)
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
            // Getter qui lève : résolution refusée, pastille
            // cachée, pas de crash.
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
