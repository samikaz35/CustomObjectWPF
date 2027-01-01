// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PasswordRevealCustom.cs:49 le 2027-01-01 — adaptations : verbatim.
// Extrait de PasswordRevealCustom.cs:2053 le 2027-01-01 — adaptations : mots courants pénalisés (audit 2027-01-01 F09), verbatim.
// Extrait de PasswordRevealCustom.cs:2461 le 2027-01-01 — adaptations : verbatim sauf visibilité (plafond du balayage de force).
// Extrait de PasswordRevealCustom.cs:2076 le 2027-01-01 — adaptations : verbatim sauf visibilité (audit 2027-01-01 F08/F09 : balayage SecureString sans clair matérialisé, classes Unicode, pénalité patron évident).
// Extrait de PasswordRevealCustom.cs:2135 le 2027-01-01 — adaptations : verbatim (normalisation leetspeak/minuscules).
// Extrait de PasswordRevealCustom.cs:2152 le 2027-01-01 — adaptations : verbatim (mot courant/dominant/séquence).
// Extrait de PasswordRevealCustom.cs:2181 le 2027-01-01 — adaptations : verbatim (dominant répété, plafond Fair CI 442).

using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security;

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
    private static readonly string[] MotsCourantsForce =
    {
        "password", "motdepasse", "qwerty", "azerty", "letmein",
        "welcome", "admin", "bonjour", "soleil", "123456", "654321",
    };
    public const int LongueurMaxBalayageForce = 100000;
    public static PasswordStrength ComputeStrength(SecureString motDePasse)
    {
        int total = motDePasse.Length;
        if (total == 0) return PasswordStrength.Weak;
        int balaye = Math.Min(total, LongueurMaxBalayageForce);
        IntPtr tampon = Marshal.SecureStringToBSTR(motDePasse);
        try
        {
            bool minuscule = false, majuscule = false, chiffre = false, special = false;
            int longueur = 0;
            // Fenêtre de pénalité : caractères normalisés,
            // tableau effacé après usage (jamais une string).
            int fenetre = Math.Min(total, 256);
            char[] normalise = new char[fenetre];
            try
            {
                for (int i = 0; i < balaye; i++)
                {
                    char c = (char)Marshal.ReadInt16(tampon, i * 2);
                    if (i < fenetre) normalise[i] = NormaliserForce(c);
                    if (char.IsLowSurrogate(c)) continue;
                    if (longueur < 12) longueur++;
                    if (char.IsHighSurrogate(c)) { special = true; continue; }
                    switch (CharUnicodeInfo.GetUnicodeCategory(c))
                    {
                        case UnicodeCategory.LowercaseLetter: minuscule = true; break;
                        case UnicodeCategory.UppercaseLetter: majuscule = true; break;
                        case UnicodeCategory.DecimalDigitNumber: chiffre = true; break;
                        default: special = true; break;
                    }
                }
                int types = (minuscule ? 1 : 0) + (majuscule ? 1 : 0)
                    + (chiffre ? 1 : 0) + (special ? 1 : 0);
                PasswordStrength niveau =
                    longueur >= 12 && types == 4 ? PasswordStrength.Strong
                    : (longueur >= 10 && types >= 3) || (longueur >= 12 && types >= 2) ? PasswordStrength.Good
                    : longueur >= 8 && types >= 2 ? PasswordStrength.Fair
                    : PasswordStrength.Weak;
                // Dominant répété (>= moitié) : plafond Fair
                // direct (CI 442 SEC-49 : aaaaaaaaaa1!A
                // Strong - 1 = Good restait trompeur).
                if (DominantForce(normalise, total)
                    && niveau > PasswordStrength.Fair)
                    niveau = PasswordStrength.Fair;
                else if (niveau > PasswordStrength.Weak && PatronEvidentForce(normalise, total))
                    niveau--;
                return niveau;
            }
            finally
            {
                Array.Clear(normalise, 0, normalise.Length);
            }
        }
        finally
        {
            Marshal.ZeroFreeBSTR(tampon);
        }
    }
    private static char NormaliserForce(char c) => c switch
    {
        '@' => 'a',
        '0' => 'o',
        '1' => 'l',
        '3' => 'e',
        '$' => 's',
        '!' => 'i',
        _ => char.ToLowerInvariant(c),
    };
    private static bool PatronEvidentForce(char[] normalise, int total)
    {
        int n = normalise.Length;
        foreach (string mot in MotsCourantsForce)
        {
            if (mot.Length > n) continue;
            for (int i = 0; i + mot.Length <= n; i++)
            {
                bool egal = true;
                for (int j = 0; j < mot.Length; j++)
                    if (normalise[i + j] != mot[j]) { egal = false; break; }
                if (egal) return true;
            }
        }
        if (DominantForce(normalise, total)) return true;
        if (total >= 8)
        {
            int montee = 1, descente = 1;
            for (int i = 1; i < n; i++)
            {
                int ecart = normalise[i] - normalise[i - 1];
                montee = ecart == 1 ? montee + 1 : 1;
                descente = ecart == -1 ? descente + 1 : 1;
                if (montee >= 8 || descente >= 8) return true;
            }
        }
        return false;
    }
    private static bool DominantForce(char[] normalise, int total)
    {
        int n = normalise.Length;
        if (total < 8) return false;
        for (int i = 0; i < n; i++)
        {
            bool dejaVu = false;
            for (int j = 0; j < i; j++)
                if (normalise[j] == normalise[i]) { dejaVu = true; break; }
            if (dejaVu) continue;
            int compte = 0;
            for (int j = i; j < n; j++)
                if (normalise[j] == normalise[i]) compte++;
            if (compte * 2 >= n) return true;
        }
        return false;
    }
    // Wrapper de test seulement : les tests console passent une
    // chaîne littérale ; la librairie ne matérialise jamais le clair.
    public static PasswordStrength ComputeStrength(string? password)
    {
        if (password == null) return PasswordStrength.Weak;
        using var securise = new SecureString();
        foreach (char c in password) securise.AppendChar(c);
        return ComputeStrength(securise);
    }
}
