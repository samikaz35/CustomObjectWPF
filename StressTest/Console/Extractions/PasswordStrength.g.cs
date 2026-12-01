// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PasswordRevealCustom.cs:34 le 2026-12-01 — adaptations : verbatim.
// Extrait de PasswordRevealCustom.cs:1198 le 2026-12-01 — adaptations : les 4 regex Unicode de types de caractères (v57, C21 : \p{Ll} \p{Lu} \p{Nd}), verbatim.
// Extrait de PasswordRevealCustom.cs:1211 le 2026-12-01 — adaptations : verbatim sauf visibilité (longueur en scalaires Unicode par EnumerateRunes, v57 C22 — d'où le using System.Text).

#nullable enable

using System;
using System.Text;
using System.Text.RegularExpressions;

namespace StressConsole.Extractions;
public enum PasswordStrength
{
    Weak,    // Faible : 1 segment (rouge)
    Fair,    // Moyen : 2 segments (orange)
    Good,    // Bon : 3 segments (jaune-vert)
    Strong   // Fort : 4 segments (vert)
}

public static class ForceMotDePasseExtrait
{
    private static readonly Regex LowerRegex = new(@"\p{Ll}", RegexOptions.Compiled);
    private static readonly Regex UpperRegex = new(@"\p{Lu}", RegexOptions.Compiled);
    private static readonly Regex DigitRegex = new(@"\p{Nd}", RegexOptions.Compiled);
    private static readonly Regex SpecialRegex = new(@"[^\p{Ll}\p{Lu}\p{Nd}]", RegexOptions.Compiled);
    public static PasswordStrength ComputeStrength(string password)
    {
        if (string.IsNullOrEmpty(password)) return PasswordStrength.Weak;
        int types = 0;
        if (LowerRegex.IsMatch(password)) types++;
        if (UpperRegex.IsMatch(password)) types++;
        if (DigitRegex.IsMatch(password)) types++;
        if (SpecialRegex.IsMatch(password)) types++;
        // Longueur en scalaires Unicode (v57, C22) : un emoji compte
        // pour 1 caractère, pas 2 (password.Length compte les unités
        // UTF-16, un emoji hors BMP en vaut 2).
        int longueur = 0;
        foreach (var _ in password.EnumerateRunes()) longueur++;
        if (longueur >= 12 && types == 4) return PasswordStrength.Strong;
        if (longueur >= 10 && types >= 3) return PasswordStrength.Good;
        if (longueur >= 8 && types >= 2) return PasswordStrength.Fair;
        return PasswordStrength.Weak;
    }
}
