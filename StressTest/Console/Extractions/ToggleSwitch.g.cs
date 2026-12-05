// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ToggleSwitchCustom.cs:585 le 2026-12-05 — adaptations : verbatim sauf visibilité (ON = coché, null = OFF).
// Extrait de ToggleSwitchCustom.cs:592 le 2026-12-05 — adaptations : verbatim sauf visibilité (rotation 180 : le bord ON change de côté, v58).

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class ToggleSwitchExtrait
{
    public static bool EstOnDepuis(bool? isChecked)
    {
        return isChecked == true;
    }
    public static bool PastilleAGauche(bool estOn, bool invertOnOff)
    {
        return estOn == invertOnOff;
    }
}
