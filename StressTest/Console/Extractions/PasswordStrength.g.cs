// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PasswordRevealCustom.cs:34 le 2026-12-01 — adaptations : verbatim.
// Extrait de PasswordRevealCustom.cs:1191 le 2026-12-01 — adaptations : les 4 regex de types de caractères, verbatim.
// Extrait de PasswordRevealCustom.cs:1204 le 2026-12-01 — adaptations : verbatim sauf visibilité.

#nullable enable

using System;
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
    private static readonly Regex LowerRegex = new("[a-z]", RegexOptions.Compiled);
    private static readonly Regex UpperRegex = new("[A-Z]", RegexOptions.Compiled);
    private static readonly Regex DigitRegex = new("[0-9]", RegexOptions.Compiled);
    private static readonly Regex SpecialRegex = new("[^a-zA-Z0-9]", RegexOptions.Compiled);
    public static PasswordStrength ComputeStrength(string password)
    {
        if (string.IsNullOrEmpty(password)) return PasswordStrength.Weak;
        int types = 0;
        if (LowerRegex.IsMatch(password)) types++;
        if (UpperRegex.IsMatch(password)) types++;
        if (DigitRegex.IsMatch(password)) types++;
        if (SpecialRegex.IsMatch(password)) types++;
        int longueur = password.Length;
        if (longueur >= 12 && types == 4) return PasswordStrength.Strong;
        if (longueur >= 10 && types >= 3) return PasswordStrength.Good;
        if (longueur >= 8 && types >= 2) return PasswordStrength.Fair;
        return PasswordStrength.Weak;
    }
}
