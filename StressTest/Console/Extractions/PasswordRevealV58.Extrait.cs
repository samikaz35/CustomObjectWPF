// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PasswordRevealCustom.cs:967 le 2027-01-01 — adaptations : verbatim sauf visibilité (W14 : négatif -> 0 illimité).
// Extrait de PasswordRevealCustom.cs:3547 le 2027-01-01 — adaptations : verbatim sauf visibilité (largeur fixe : MinWidth quand Width est Auto, v58).

using System;

namespace StressConsole.Extractions;

public static class PasswordRevealExtrait
{
    public static int CoerceMaxLengthValue(int valeur)
    {
        return valeur < 0 ? 0 : valeur;
    }
    public static double LargeurDesireeFixe(double width, double minWidth, double largeurBase)
        => BornesExtrait.LargeurDesireeFixe(width, minWidth, largeurBase);
}
