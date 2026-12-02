// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ToggleSwitchCustom.cs:506 le 2026-12-02 — adaptations : verbatim sauf visibilité (ON = coché, null = OFF).
// Extrait de ToggleSwitchCustom.cs:513 le 2026-12-02 — adaptations : verbatim sauf visibilité (rotation 180 : le bord ON change de côté, v58).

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
