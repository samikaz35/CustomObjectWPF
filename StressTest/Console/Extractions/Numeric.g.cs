// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de NumericUpDownCustom.cs:609 le 2026-12-01 — adaptations : DP Minimum/Maximum -> paramètres ; corps inchangé.
// Extrait de NumericUpDownCustom.cs:644 le 2026-12-01 — adaptations : corps de CommitText (v57, C17 : AllowThousands ajouté) : _valueBox.Text -> paramètre texte ; CurrentCulture -> paramètre culture (valeur au moment de l'appel) ; SetCurrentValue(ValueProperty, parsed) -> retour de parsed (l'appelant applique Clamp, comme CoerceValue le faisait) ; SyncTextFromValue() final (reformatage d'affichage) -> return false (texte invalide = valeur inchangée).
// Extrait de NumericUpDownCustom.cs:619 le 2026-12-01 — adaptations : corps de SyncTextFromValue : affectations _valueBox.Text -> retours ; DP Value/Format et CurrentCulture -> paramètres ; le try/catch FormatException v57 (C5, repli nombre brut) est conservé tel quel.
// Extrait de NumericUpDownCustom.cs:821 le 2026-12-01 — adaptations : pose du bouton + / flèche haut (SetCurrentValue(Value + Increment), suivie dans l'original de la coercition Clamp) -> retour de Clamp(valeur + increment). Le pas négatif (Value - Increment) est le même appel avec un increment négatif.

#nullable enable

using System;
using System.Globalization;

namespace StressConsole.Extractions;

public static class NumericExtrait
{
    public static double Clamp(double value, double minimum, double maximum)
    {
        // NaN (Binding erroné, Increment NaN...) : Math.Clamp(NaN)
        // vaut NaN, la valeur resterait NaN et le champ afficherait
        // « NaN ». On ramène à 0 borné (0, ou la borne la plus
        // proche si 0 est hors de [minimum, maximum]).
        if (double.IsNaN(value)) value = 0.0;
        return (minimum <= maximum) ? Math.Clamp(value, minimum, maximum) : value;
    }
    public static bool EssayerCommit(string? texte, CultureInfo culture, out double valeur)
    {
        valeur = 0;
        if (double.TryParse(texte, NumberStyles.Float | NumberStyles.AllowThousands, culture, out double parsed)
            && double.IsFinite(parsed))
        {
            // SetCurrentValue : la saisie met à jour la source d'un
            // Binding TwoWay au lieu de le détruire (SetValue le
            // remplacerait par une valeur locale). Le bornage est
            // fait par CoerceValue.
            valeur = parsed;
            return true;
        }
        return false;
        }
    public static string Formater(double valeur, string? format, CultureInfo culture)
    {
                // Format invalide (ex. : Format="x" en XAML) : repli sur le
        // nombre brut au lieu de planter au premier affichage
        // (v57, C5 — même garde que TimePickerCustom, RA5.8).
        try
        {
            return format != null
                ? valeur.ToString(format, culture)
                : valeur.ToString(culture);
        }
        catch (FormatException)
        {
            return valeur.ToString(culture);
        }
        }
    public static double Incrementer(double valeur, double increment, double minimum, double maximum)
    {
        return Clamp(valeur + increment, minimum, maximum);
    }
}
