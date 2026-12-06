// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PasswordRevealCustom.cs:39 le 2026-12-06 — adaptations : verbatim.
// Extrait de PasswordRevealCustom.cs:1492 le 2026-12-06 — adaptations : les 4 regex Unicode de types de caractères (v57, C21 : \p{Ll} \p{Lu} \p{Nd}), verbatim.
// Extrait de PasswordRevealCustom.cs:1786 le 2026-12-06 — adaptations : plafond du balayage de force (v59, lot 2C : 100000 caractères), verbatim.
// Extrait de PasswordRevealCustom.cs:1792 le 2026-12-06 — adaptations : verbatim sauf visibilité (plafond du balayage de force, découplé SEC-15).
// Extrait de PasswordRevealCustom.cs:1510 le 2026-12-06 — adaptations : verbatim sauf visibilité (longueur en scalaires Unicode par EnumerateRunes, v57 C22 — d'où le using System.Text ; balayage borné v59 lot 2C : types cherchés dans les 100000 premiers caractères, longueur comptée jusqu'à 12).

#nullable enable

using System;
using System.Text;
using System.Text.RegularExpressions;

namespace StressConsole.Extractions;
public enum PasswordStrength
{
    /// <summary>Weak.</summary>
    Weak,    // Faible : 1 segment (rouge)
    /// <summary>Fair.</summary>
    Fair,    // Moyen : 2 segments (orange)
    /// <summary>Good.</summary>
    Good,    // Bon : 3 segments (jaune-vert)
    /// <summary>Strong.</summary>
    Strong   // Fort : 4 segments (vert)
}

public static class ForceMotDePasseExtrait
{
    private static readonly Regex LowerRegex = new(@"\p{Ll}", RegexOptions.Compiled);
    private static readonly Regex UpperRegex = new(@"\p{Lu}", RegexOptions.Compiled);
    private static readonly Regex DigitRegex = new(@"\p{Nd}", RegexOptions.Compiled);
    private static readonly Regex SpecialRegex = new(@"[^\p{Ll}\p{Lu}\p{Nd}]", RegexOptions.Compiled);
    internal const int LongueurMaxTexteRegex = 1000000;
    public const int LongueurMaxBalayageForce = 100000;
    public static PasswordStrength ComputeStrength(string password)
    {
        if (string.IsNullOrEmpty(password)) return PasswordStrength.Weak;
        // Balayage borné (v59, lot 2C) : les 4 regex de types sont
        // linéaires et sortent au premier match, mais sur un mot de
        // passe géant collé (MaxLength 0 par défaut) chaque frappe
        // coûtait 4 scans complets plus un comptage complet des
        // scalaires. Les types sont cherchés dans les
        // LongueurMaxBalayageForce premiers caractères (plafond
        // documenté : un type présent seulement au-delà ne compte
        // pas) et la longueur n'est comptée que jusqu'à 12, le plus
        // haut seuil (au-delà, le verdict ne change plus : les
        // comparaisons >= 8 / >= 10 / >= 12 sont inchangées).
        string balaye = password.Length > LongueurMaxBalayageForce
            ? password.Substring(0, LongueurMaxBalayageForce)
            : password;
        int types = 0;
        if (LowerRegex.IsMatch(balaye)) types++;
        if (UpperRegex.IsMatch(balaye)) types++;
        if (DigitRegex.IsMatch(balaye)) types++;
        if (SpecialRegex.IsMatch(balaye)) types++;
        // Longueur en scalaires Unicode (v57, C22) : un emoji compte
        // pour 1 caractère, pas 2 (password.Length compte les unités
        // UTF-16, un emoji hors BMP en vaut 2).
        int longueur = 0;
        foreach (var _ in password.EnumerateRunes())
        {
            longueur++;
            if (longueur >= 12) break;
        }
        if (longueur >= 12 && types == 4) return PasswordStrength.Strong;
        if ((longueur >= 10 && types >= 3) || (longueur >= 12 && types >= 2)) return PasswordStrength.Good;
        if (longueur >= 8 && types >= 2) return PasswordStrength.Fair;
        return PasswordStrength.Weak;
    }
}
