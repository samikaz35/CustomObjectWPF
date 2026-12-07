// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de SearchBoxCustom.cs:2367 le 2026-12-06 — adaptations : verbatim sauf visibilité et nom (largeur fixe SearchBox, v58).
// Extrait de PasswordBoxCustom.cs:1325 le 2026-12-06 — adaptations : verbatim sauf visibilité et nom (largeur fixe PasswordBox, v58).
// Extrait de AutoCompleteBoxCustom.cs:2507 le 2026-12-06 — adaptations : verbatim sauf visibilité et nom (largeur fixe AutoComplete, v58).
// Extrait de NumericUpDownCustom.cs:1511 le 2026-12-06 — adaptations : verbatim sauf visibilité et nom (largeur fixe NumericUpDown, v58).
// Extrait de ComboBoxCustom.cs:5613 le 2026-12-06 — adaptations : verbatim sauf visibilité et nom (largeur fixe ComboBox, v58).
// Extrait de TextBoxCustom.cs:1058 le 2026-12-06 — adaptations : verbatim sauf visibilité et nom (largeur fixe TextBox, v58).
// Extrait de ToggleSwitchCustom.cs:660 le 2026-12-06 — adaptations : verbatim sauf visibilité (marge droite de la pastille, bordure de piste comprise, v58).

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class LargeurFixeExtrait
{
    public static double SearchBoxLargeurDesireeFixe(double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0) return 200.0;
        return minWidth;
    }
    public static double PasswordBoxLargeurDesireeFixe(double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0) return 200.0;
        return minWidth;
    }
    public static double AutoCompleteLargeurDesireeFixe(double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0) return 200.0;
        return minWidth;
    }
    public static double NumericLargeurDesireeFixe(double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0) return 200.0;
        return minWidth;
    }
    public static double ComboBoxLargeurDesireeFixe(double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0) return 200.0;
        return minWidth;
    }
    public static double TextBoxLargeurDesireeFixe(double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0) return 200.0;
        return minWidth;
    }
}

public static class ToggleMargeExtrait
{
    public static double MargeDroitePastille(double epaisseurGauche, double epaisseurDroite)
    {
        double bords = epaisseurGauche + epaisseurDroite;
        return double.IsFinite(bords) ? Math.Clamp(23 - bords, 0, 23) : 23;
    }
}
