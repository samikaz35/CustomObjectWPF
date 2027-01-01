// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de NumericUpDownCustom.cs:1168 le 2027-01-01 — adaptations : DP Minimum/Maximum -> paramètres ; corps inchangé.
// Extrait de NumericUpDownCustom.cs:1314 le 2027-01-01 — adaptations : corps de CommitText (v57, C17 : AllowThousands ajouté) : _valueBox.Text -> paramètre texte ; CurrentCulture -> paramètre culture (valeur au moment de l'appel) ; SetCurrentValue(ValueProperty, parsed) -> retour de parsed (l'appelant applique Clamp, comme CoerceValue le faisait) ; SyncTextFromValue() final (reformatage d'affichage) -> return false (texte invalide = valeur inchangée) ; plafond de saisie 512 (v59, lot 3B) : garde -> return false sans parse.
// Extrait de NumericUpDownCustom.cs:217 le 2027-01-01 — adaptations : plafond du format (v59, lot 2C : 256 caractères), verbatim sauf visibilité.
// Extrait de NumericUpDownCustom.cs:221 le 2027-01-01 — adaptations : plafonnement du format (v59, lot 2C), verbatim sauf visibilité.
// Extrait de NumericUpDownCustom.cs:1302 le 2027-01-01 — adaptations : plafond de saisie (v59, lot 3B : 512 caractères), verbatim sauf visibilité.
// Extrait de NumericUpDownCustom.cs:346 le 2027-01-01 — adaptations : verbatim sauf visibilité (coin NaN/infini/négatif -> 0, v59 lot 3B, miroir TagBox).
// Extrait de NumericUpDownCustom.cs:1186 le 2027-01-01 — adaptations : verbatim sauf visibilité (guillemets équilibrés, v59 : garde du format tronqué).
// Extrait de NumericUpDownCustom.cs:1208 le 2027-01-01 — adaptations : corps de SyncTextFromValue : affectations _valueBox.Text -> retours ; DP Value/Format et CurrentCulture -> paramètres ; le try/catch FormatException v57 (C5, repli nombre brut) est conservé tel quel ; le paramètre format est plafonné en tête (v59, lot 2C : dans le contrôle, c'est la coercition DP CoerceFormat qui plafonne la valeur effective lue par SyncTextFromValue).
// Extrait de NumericUpDownCustom.cs:1090 le 2027-01-01 — adaptations : coercition Minimum (v58, W4) : callback DP -> fonction pure, DP Maximum -> paramètre maximum ; corps inchangé (NaN -> 0, +infini -> Maximum).
// Extrait de NumericUpDownCustom.cs:1104 le 2027-01-01 — adaptations : coercition Maximum (v58, W4) : callback DP -> fonction pure, DP Minimum -> paramètre minimum ; corps inchangé (NaN -> 100, sous Minimum fini -> Minimum).
// Extrait de NumericUpDownCustom.cs:1117 le 2027-01-01 — adaptations : coercition Increment (v58, W4) : callback DP -> fonction pure ; corps inchangé (non fini -> défaut 1, négatif et 0 respectés).
// Extrait de NumericUpDownCustom.cs:1375 le 2027-01-01 — adaptations : pose du bouton + / flèche haut : cible bornée AVANT la pose (audit 2e ronde D13 : la validation DP refuse NaN/±Infini, un pas peut déborder) -> fonction pure (Value/Minimum/Maximum deviennent paramètres, SetCurrentValue devient return). Le pas négatif est le même appel avec un increment négatif.

using System;
using System.Globalization;

namespace StressConsole.Extractions;

public static class NumericExtrait
{
    public static double Clamp(double value, double minimum, double maximum)
    {
        double min = double.IsNaN(minimum) ? 0.0 : minimum;
        double max = double.IsNaN(maximum) ? 100.0 : maximum;
        if (min > max) min = max;
        // NaN (Binding erroné...) : Compat.Borner(NaN) vaut NaN, la
        // valeur resterait NaN et le champ afficherait « NaN ».
        // On ramène à 0 borné (0, ou la borne la plus proche si
        // 0 est hors de [min, max]).
        if (double.IsNaN(value)) value = 0.0;
        return Compat.Borner(value, min, max);
    }
    public static bool EssayerCommit(string? texte, CultureInfo culture, out double valeur)
    {
        valeur = 0;
        // Plafond de saisie (v59, lot 3B — rapport sécurité §3.10,
        // même famille que les champs date/heure du lot 2) : le
        // MaxLength du template borne la frappe et le collage ;
        // ce garde couvre les poses programmatiques du texte du
        // champ interne (template consommateur, FindName) : au-delà
        // du plafond, la saisie est invalide sans lancer le parse
        // (restauration de la valeur), jamais tronquée puis parsée
        // en silence.
        if (texte != null && texte.Length > LongueurMaxSaisie) return false;
        // Repli invariant (audit 2e ronde, D11) : la culture
        // courante gagne toujours en premier (ambiguïté
        // « 1,000 » : 1,0 en fr-CA, 1000 en invariant) ; si elle
        // échoue, on réessaie en InvariantCulture (en fr-CA,
        // « 1.5 » au point vaut 1,5 au lieu d'être rejeté). Un
        // parse réussi mais non fini (« 1e999 ») ne déclenche
        // pas le repli : non fini aussi en invariant, le garde
        // IsFinite le refuse.
        // Chiffres natifs (équipe 3, 2026-12-06) : un nombre
        // tapé en chiffres arabo-indiens (ar-EG) ou persans
        // (fa-IR) était rejeté par les deux parseurs.
        string texteAnalyse = BornesExtrait.NormaliserChiffresNatifs(texte, culture);
        bool analyse = double.TryParse(texteAnalyse, NumberStyles.Float | NumberStyles.AllowThousands, culture, out double parsed);
        if (!analyse)
            analyse = double.TryParse(texteAnalyse, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out parsed);
        if (analyse && Compat.EstFini(parsed))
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
    public const int LongueurMaxFormat = 256;
    public static string? PlafonnerFormat(string? format) =>
        format == null || format.Length <= LongueurMaxFormat
            ? format
            : format.Substring(0, LongueurMaxFormat);
    public const int LongueurMaxSaisie = 256;
    public static double AssainirEspacement(double valeur)
    {
        return double.IsNaN(valeur) || double.IsInfinity(valeur) || valeur < 0 ? 0.0 : Math.Min(valeur, 10000);
    }
    public static bool FormatValide(string format)
    {
        char guillemet = '\0';
        for (int i = 0; i < format.Length; i++)
        {
            char c = format[i];
            if (guillemet != '\0')
            {
                if (c == guillemet) guillemet = '\0';
            }
            else if (c == '\\') i++;
            else if (c == '\'' || c == '"') guillemet = c;
        }
        return guillemet == '\0';
    }
    public static string Formater(double valeur, string? format, CultureInfo culture)
    {
        format = PlafonnerFormat(format);
        // Frappe en cours (audit 2026-12-05) : un changement de
        // Value externe (Binding, code) pendant que l'utilisateur
        // tape un nombre non validé écrasait sa saisie et
        // repositionnait le caret. Tant que le champ a le focus
        // et que son texte diffère du dernier texte synchronisé,
        // la synchronisation est différée au commit
        // (CommitText force). Même garde que le reformatage de
        // culture (OnPropertyChanged).
        // Format invalide (ex. : Format="x" en XAML) : repli sur le
        // nombre brut au lieu de planter au premier affichage
        // (v57, C5 — même garde que TimePickerCustom, RA5.8).
                try
        {
            // F01 : la longueur du format (256) ne borne pas
            // la sortie (« F100000000 » = 100 M de caractères) :
            // précision bornée par FormatNumeriqueSur, sortie
            // tronquée au plafond d'affichage en défense en
            // profondeur. Format refusé = nombre brut, comme un
            // format invalide.
            return format != null && FormatValide(format)
                && BornesExtrait.FormatNumeriqueSur(format)
                ? BornesExtrait.TronquerSortieFormat(
                    valeur.ToString(format, culture))
                : valeur.ToString(culture);
        }
        catch (FormatException)
        {
            return valeur.ToString(culture);
        }
        // Pose seulement sur changement (optimisation
        // 2026-12-04, MAX-06) : en rafale de bindings, la même
        // valeur formatée re-posée invalidait la mise en page
        // du champ interne sans rien changer à l'écran.
        }
    public static double CoerceMinimum(double baseValue, double maximum)
    {
        double v = baseValue;
        if (double.IsNaN(v)) return 0.0;
        if (double.IsPositiveInfinity(v) && v > maximum)
            return maximum;
        return v;
    }
    public static double CoerceMaximum(double baseValue, double minimum)
    {
        double v = baseValue;
        if (double.IsNaN(v)) v = 100.0;
        return Compat.EstFini(minimum) && v < minimum ? minimum : v;
    }
    public static double CoerceIncrement(double baseValue)
    {
        double v = baseValue;
        return Compat.EstFini(v) ? v : 1.0;
    }
    public static double Incrementer(double valeur, double increment, double minimum, double maximum)
    {
        double cible = valeur + CoerceIncrement(increment);
        if (double.IsNaN(cible)) cible = valeur;
        else if (cible > maximum) cible = maximum;
        else if (cible < minimum) cible = minimum;
        return cible;
    }
}
