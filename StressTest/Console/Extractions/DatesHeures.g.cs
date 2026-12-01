// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de DatePickerCustom.cs:733 le 2026-12-01 — adaptations : DP DateFormat et CurrentCulture -> paramètres. Aucun try/catch ajouté (l'original n'en a pas autour de TryParseExact).
// Extrait de DatePickerCustom.cs:663 le 2026-12-01 — adaptations : corps de SyncText : affectation du champ -> retour ; RefreshWatermark (affichage) retiré. Aucun try/catch ajouté (l'original n'en a pas).
// Extrait de DatePickerCustom.cs:895 le 2026-12-01 — adaptations : corps de CommitText : SetCurrentValue(SelectedDate) -> retour de la nouvelle valeur ; SyncText() final (reformatage) -> retour de la date actuelle (frappe invalide jetée).
// Extrait de TimePickerCustom.cs:815 le 2026-12-01 — adaptations : DP TimeFormat et CurrentCulture -> paramètres ; le try/catch FormatException de l'original est conservé.
// Extrait de TimePickerCustom.cs:744 le 2026-12-01 — adaptations : corps de SyncText : affectations -> retours ; le catch (FormatException) de l'original est conservé tel quel (il ne couvre que ToString, pas DateTime.Today.Add).
// Extrait de TimePickerCustom.cs:1140 le 2026-12-01 — adaptations : corps de CommitText : SetCurrentValue(SelectedTime) -> retour ; SyncText() final -> retour de l'heure actuelle.
// Extrait de TimePickerCustom.cs:870 le 2026-12-01 — adaptations : corps de StepHour : SetCurrentValue -> retour ; arithmétique inchangée.
// Extrait de TimePickerCustom.cs:884 le 2026-12-01 — adaptations : corps de StepMinute : DP MinuteStep -> paramètre ; SetCurrentValue -> retour.
// Extrait de TimePickerCustom.cs:901 le 2026-12-01 — adaptations : corps de StepSecond : SetCurrentValue -> retour ; arithmétique inchangée.
// Extrait de TimePickerCustom.cs:913 le 2026-12-01 — adaptations : corps de StepMillisecond : DP MillisecondStep -> paramètre ; SetCurrentValue -> retour.

#nullable enable

using System;
using System.Globalization;

namespace StressConsole.Extractions;

public static class DateExtrait
{
    public static bool TryParseDate(string text, string? dateFormat, CultureInfo cultureActuelle, out DateTime date)
    {
        string format = string.IsNullOrEmpty(dateFormat) ? "dd/MM/yyyy" : dateFormat;
        if (DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            return true;
        }
        return DateTime.TryParse(text, cultureActuelle, DateTimeStyles.None, out date);
    }
    public static string FormaterDate(DateTime? selectedDate, string? dateFormat)
    {
                string format = string.IsNullOrEmpty(dateFormat) ? "dd/MM/yyyy" : dateFormat;
        return selectedDate.HasValue
            ? selectedDate.Value.ToString(format, CultureInfo.InvariantCulture)
            : string.Empty;
                }
    public static DateTime? CommitDate(string? texte, DateTime? actuelle, string? dateFormat, CultureInfo cultureActuelle)
    {
                // DisplayDate suit via OnSelectedDateChanged (v56, suivi
        // centralisé) : taper une date d'un autre mois déplace le
        // mois affiché ; un simple passage dans le champ sans
        // changement ne déclenche aucun callback (valeur identique)
        // et ne touche donc pas à un DisplayDate posé exprès.
        // Effacer le champ (SelectedDate = null) ne déplace pas
        // DisplayDate non plus.
        if (string.IsNullOrWhiteSpace(texte))
        {
            return null;
        }
        else if (TryParseDate(texte ?? string.Empty, dateFormat, cultureActuelle, out DateTime date))
        {
            return date;
        }
        return actuelle;
        }
}

public static class HeureExtrait
{
    public static bool TryParseTime(string text, string? timeFormat, CultureInfo cultureActuelle, out TimeSpan time)
    {
        string format = string.IsNullOrEmpty(timeFormat) ? "HH:mm" : timeFormat;
        string[] formats = { format, "HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss", "HH:mm:ss.fff", "H:mm:ss.fff" };
        foreach (string f in formats)
        {
            try
            {
                if (DateTime.TryParseExact(text, f, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                {
                    time = dt.TimeOfDay;
                    return true;
                }
            }
            catch (FormatException)
            {
                // Format invalide : on essaie le suivant, sans planter.
            }
        }
        if (TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out time))
        {
            return true;
        }
        if (DateTime.TryParse(text, cultureActuelle, DateTimeStyles.None, out DateTime libre))
        {
            time = libre.TimeOfDay;
            return true;
        }
        time = TimeSpan.Zero;
        return false;
    }
    public static string FormaterHeure(TimeSpan? selectedTime, string? timeFormat)
    {
                string format = string.IsNullOrEmpty(timeFormat) ? "HH:mm" : timeFormat;
        if (selectedTime.HasValue)
        {
            try
            {
                return DateTime.Today.Add(selectedTime.Value)
                    .ToString(format, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                return DateTime.Today.Add(selectedTime.Value)
                    .ToString("HH:mm", CultureInfo.InvariantCulture);
            }
        }
        else
        {
            return string.Empty;
        }
                }
    public static TimeSpan? CommitHeure(string? texte, TimeSpan? actuelle, string? timeFormat, CultureInfo cultureActuelle)
    {
                if (string.IsNullOrWhiteSpace(texte))
        {
            return null;
        }
        else if (TryParseTime(texte ?? string.Empty, timeFormat, cultureActuelle, out TimeSpan time))
        {
            return time;
        }
        return actuelle;
        }
    public static TimeSpan StepHour(TimeSpan? selectedTime, int delta)
    {
        TimeSpan current = selectedTime ?? TimeSpan.Zero;
        int hours = ((current.Hours + delta) % 24 + 24) % 24;
        // SetCurrentValue : le pas met à jour la source du Binding
        // TwoWay au lieu de le détruire (RA2.5).
        return new TimeSpan(0, hours, current.Minutes, current.Seconds, current.Milliseconds);
        }
    public static TimeSpan StepMinute(TimeSpan? selectedTime, int delta, int minuteStep)
    {
        TimeSpan current = selectedTime ?? TimeSpan.Zero;
        // long : un pas extrême (int.MaxValue) ne déborde pas.
        long total = current.Hours * 60L + current.Minutes + (long)delta * minuteStep;
        total = ((total % 1440) + 1440) % 1440;
        return new TimeSpan(0, (int)(total / 60), (int)(total % 60), current.Seconds, current.Milliseconds);
        }
    public static TimeSpan StepSecond(TimeSpan? selectedTime, int delta)
    {
        TimeSpan current = selectedTime ?? TimeSpan.Zero;
        int totalSeconds = (int)current.TotalSeconds + delta;
        totalSeconds = ((totalSeconds % 86400) + 86400) % 86400;
        return new TimeSpan(0, totalSeconds / 3600, (totalSeconds / 60) % 60, totalSeconds % 60, current.Milliseconds);
        }
    public static TimeSpan StepMillisecond(TimeSpan? selectedTime, int delta, int millisecondStep)
    {
        TimeSpan current = selectedTime ?? TimeSpan.Zero;
        long totalMs = current.Ticks / TimeSpan.TicksPerMillisecond + (long)delta * millisecondStep;
        totalMs = ((totalMs % 86400000) + 86400000) % 86400000;
        return TimeSpan.FromTicks(totalMs * TimeSpan.TicksPerMillisecond);
        }
}
