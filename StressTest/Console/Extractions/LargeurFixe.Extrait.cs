// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Securite.cs:696 le 2027-01-01 — adaptations : verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; SearchBox délègue).
// Extrait de Securite.cs:696 le 2027-01-01 — adaptations : verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; PasswordBox délègue).
// Extrait de Securite.cs:696 le 2027-01-01 — adaptations : verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; AutoComplete délègue).
// Extrait de Securite.cs:696 le 2027-01-01 — adaptations : verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; NumericUpDown délègue).
// Extrait de Securite.cs:696 le 2027-01-01 — adaptations : verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; ComboBox délègue).
// Extrait de Securite.cs:696 le 2027-01-01 — adaptations : verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; TextBox délègue).
// Extrait de ToggleSwitchCustom.cs:663 le 2027-01-01 — adaptations : verbatim sauf visibilité (marge droite de la pastille, bordure de piste comprise, v58).

using System;

namespace StressConsole.Extractions;

public static class LargeurFixeExtrait
{
    public static double SearchBoxLargeurDesireeFixe(
        double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0)
            return 200.0;
        return Math.Min(minWidth, BornesExtrait.TailleLayoutMax);
    }
    public static double PasswordBoxLargeurDesireeFixe(
        double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0)
            return 200.0;
        return Math.Min(minWidth, BornesExtrait.TailleLayoutMax);
    }
    public static double AutoCompleteLargeurDesireeFixe(
        double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0)
            return 200.0;
        return Math.Min(minWidth, BornesExtrait.TailleLayoutMax);
    }
    public static double NumericLargeurDesireeFixe(
        double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0)
            return 200.0;
        return Math.Min(minWidth, BornesExtrait.TailleLayoutMax);
    }
    public static double ComboBoxLargeurDesireeFixe(
        double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0)
            return 200.0;
        return Math.Min(minWidth, BornesExtrait.TailleLayoutMax);
    }
    public static double TextBoxLargeurDesireeFixe(
        double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0)
            return 200.0;
        return Math.Min(minWidth, BornesExtrait.TailleLayoutMax);
    }
}

public static class ToggleMargeExtrait
{
    public static double MargeDroitePastille(double epaisseurGauche, double epaisseurDroite)
    {
        double bords = epaisseurGauche + epaisseurDroite;
        return Compat.EstFini(bords) ? Compat.Borner(23 - bords, 0, 23) : 23;
    }
}
