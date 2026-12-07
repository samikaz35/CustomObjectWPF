// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PasswordBoxCustom.cs:183 le 2026-12-06 — adaptations : coercition MaxLength (v58, W14) : callback DP -> fonction pure ; corps inchangé (négatif -> 0 = illimité).
// Extrait de PasswordBoxCustom.cs:199 le 2026-12-06 — adaptations : dépassement MaxLength (v58, W14) : visibilité public ; corps inchangé.
// Extrait de PasswordBoxCustom.cs:206 le 2026-12-06 — adaptations : dépassement MaxLength par longueur (v59, lot 3) : le chemin SecureString décide sans matérialiser la chaîne ; visibilité public, corps inchangé.

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class PasswordBoxExtrait
{
    public static int CoerceMaxLength(int baseValue)
    {
        return Math.Max(0, baseValue);
    }
    public static bool DepasseMaxLength(string? password, int maxLength) =>
        maxLength > 0 && (password?.Length ?? 0) > maxLength;
    public static bool DepasseMaxLengthLongueur(int longueur, int maxLength) =>
        maxLength > 0 && longueur > maxLength;
}
