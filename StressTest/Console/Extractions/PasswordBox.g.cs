// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PasswordBoxCustom.cs:143 le 2026-12-02 — adaptations : coercition MaxLength (v58, W14) : callback DP -> fonction pure ; corps inchangé (négatif -> 0 = illimité).
// Extrait de PasswordBoxCustom.cs:159 le 2026-12-02 — adaptations : dépassement MaxLength (v58, W14) : visibilité public ; corps inchangé.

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
}
