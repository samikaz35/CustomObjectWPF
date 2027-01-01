// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de DatePickerCustom.cs:1515 le 2027-01-01 — adaptations : DP DateFormat et culture d'analyse (FormatAnalyse, audit équipe 1 : Language héritée, grégorien forcé) -> paramètres ; le try/catch FormatException v57 (C4, format invalide -> analyse libre) est dans le corps verbatim.
// Extrait de DatePickerCustom.cs:1405 le 2027-01-01 — adaptations : corps de SyncText : affectations du champ -> retours ; RefreshWatermark (affichage) retiré ; le try/catch FormatException v57 (C4, repli dd/MM/yyyy) est conservé tel quel.
// Extrait de DatePickerCustom.cs:2617 le 2027-01-01 — adaptations : corps de CommitText : SetCurrentValue(SelectedDate, date.Date) -> retour de date.Date (v57 C15 : l'heure tapée est abandonnée, SelectedDate reste à minuit) ; SyncText() final (reformatage) -> retour de la date actuelle (frappe invalide jetée).
// Extrait de TimePickerCustom.cs:1409 le 2027-01-01 — adaptations : verbatim sauf visibilité (modulo 24 h de l'affichage et des pas, v57 C14).
// Extrait de TimePickerCustom.cs:1420 le 2027-01-01 — adaptations : verbatim sauf visibilité (heure du jour [00:00, 24:00), v57 C10).
// Extrait de TimePickerCustom.cs:1553 le 2027-01-01 — adaptations : verbatim sauf visibilité (saisies « 14h30 », « 9h05 », « 14h », « 14h30s05 », v57 C11b).
// Extrait de TimePickerCustom.cs:1483 le 2027-01-01 — adaptations : DP TimeFormat et culture d'analyse (FormatAnalyse, audit équipe 1) -> paramètres ; la chaîne v57 (formats exacts protégés, heure française, TimeSpan.TryParse rejeté hors journée sans secours libre, analyse libre) est dans le corps verbatim, helpers extraits ci-dessus.
// Extrait de TimePickerCustom.cs:1368 le 2027-01-01 — adaptations : corps de SyncText : affectations -> retours ; l'affichage modulo DansJournee et le catch élargi v57 (FormatException ou ArgumentOutOfRangeException, C14) sont conservés tels quels.
// Extrait de TimePickerCustom.cs:2776 le 2027-01-01 — adaptations : corps de CommitText : SetCurrentValue(SelectedTime) -> retour ; SyncText() final -> retour de l'heure actuelle.
// Extrait de TimePickerCustom.cs:1643 le 2027-01-01 — adaptations : corps de StepHour : SetCurrentValue -> retour ; le départ DansJournee v57 (C14) est conservé.
// Extrait de TimePickerCustom.cs:1662 le 2027-01-01 — adaptations : corps de StepMinute : DP MinuteStep -> paramètre ; SetCurrentValue -> retour ; départ DansJournee v57 conservé.
// Extrait de TimePickerCustom.cs:1681 le 2027-01-01 — adaptations : corps de StepSecond : SetCurrentValue -> retour ; départ DansJournee v57 conservé.
// Extrait de TimePickerCustom.cs:1697 le 2027-01-01 — adaptations : corps de StepMillisecond : DP MillisecondStep -> paramètre ; SetCurrentValue -> retour ; départ DansJournee v57 conservé.

using System;
using System.Globalization;

namespace StressConsole.Extractions;

public static class DateExtrait
{
    public static bool TryParseDate(string text, string? dateFormat, CultureInfo cultureActuelle, out DateTime date)
    {
        // Plafond de saisie analysée (v59, Lot 5A) : au-delà de
        // 256 caractères, refus sans analyse (le commit traite
        // la frappe comme invalide et réaffiche la date
        // actuelle). Le plafond de frappe du champ (64) borne
        // déjà la saisie et le collage ; cette garde ferme le
        // chemin d'un texte géant posé en code, qui lançait
        // une analyse libre coûteuse. Toute date légitime est
        // très loin sous la borne.
        if (text == null || text.Length > 256)
        {
            date = default;
            return false;
        }
        // Chiffres natifs (équipe 3, 2026-12-06) : une date
        // tapée en chiffres arabo-indiens (ar-EG) ou persans
        // (fa-IR) était rejetée par tous les parseurs .NET.
        text = BornesExtrait.NormaliserChiffresNatifs(text, cultureActuelle);
        string format = string.IsNullOrEmpty(dateFormat) ? "dd/MM/yyyy" : dateFormat;
        try
        {
            if (DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return true;
            }
        }
        catch (FormatException)
        {
            // Format invalide : on essaie l'analyse libre, sans planter.
        }
        return DateTime.TryParse(text, cultureActuelle, DateTimeStyles.None, out date);
    }
    public static string FormaterDate(DateTime? selectedDate, string? dateFormat)
    {
                string format = string.IsNullOrEmpty(dateFormat) ? "dd/MM/yyyy" : dateFormat;
                    if (!selectedDate.HasValue)
            {
                return string.Empty;
            }
            else
            {
                try
                {
                    return selectedDate.Value.ToString(format, CultureInfo.InvariantCulture);
                }
                catch (FormatException)
                {
                    return selectedDate.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                }
            }
                                }
    public static DateTime? CommitDate(string? texte, DateTime? actuelle, string? dateFormat, CultureInfo cultureActuelle)
    {
                // Texte non modifié : aucun commit (v59 round 4, VAL-11).
        // Ouvrir le calendrier déplace le focus dans le calendrier
        // (PERSO-09) ; le LostFocus du champ commitait alors le
        // texte affiché, relu à minuit (.Date) : un SelectedDate
        // posé avec une heure (DateTime.MaxValue) perdait son
        // heure sans aucun choix de l'utilisateur, avec un
        // SelectedDateChanged parasite. Un texte intact se
        // reformate, il ne se commite pas ; le contrat C15 (.Date)
        // ne s'applique qu'à une frappe réelle.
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
            return date.Date;
        }
        return actuelle;
        }
}

public static class HeureExtrait
{
    public static TimeSpan DansJournee(TimeSpan valeur)
    {
        long ticks = valeur.Ticks % TimeSpan.TicksPerDay;
        if (ticks < 0) ticks += TimeSpan.TicksPerDay;
        return TimeSpan.FromTicks(ticks);
    }
    public static bool EstDansJournee(TimeSpan valeur)
        => valeur >= TimeSpan.Zero && valeur < TimeSpan.FromHours(24);
    public static bool TryParseHeureFrancaise(string text, out TimeSpan time)
    {
        time = TimeSpan.Zero;
        string t = text.Trim();
        int hPos = t.IndexOfAny(new[] { 'h', 'H' });
        if (hPos <= 0) return false;
        if (t.IndexOfAny(new[] { 'h', 'H' }, hPos + 1) >= 0) return false;
        if (!int.TryParse(t.Substring(0, hPos).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int heures))
            return false;
        string reste = t.Substring(hPos + 1).Trim();
        int minutes = 0;
        int secondes = 0;
        if (reste.Length > 0)
        {
            int sPos = reste.IndexOfAny(new[] { 's', 'S' });
            string minPart = sPos >= 0 ? reste.Substring(0, sPos).Trim() : reste;
            if (!int.TryParse(minPart, NumberStyles.None, CultureInfo.InvariantCulture, out minutes))
                return false;
            if (sPos >= 0)
            {
                string secPart = reste.Substring(sPos + 1).Trim();
                if (secPart.Length > 0
                    && !int.TryParse(secPart, NumberStyles.None, CultureInfo.InvariantCulture, out secondes))
                    return false;
            }
        }
        if (heures > 23 || minutes > 59 || secondes > 59) return false;
        time = new TimeSpan(heures, minutes, secondes);
        return true;
    }
    public static bool TryParseTime(string text, string? timeFormat, CultureInfo cultureActuelle, out TimeSpan time)
    {
        // Plafond de saisie analysée (v59, Lot 5A) : au-delà de
        // 256 caractères, refus sans analyse (le commit traite
        // la frappe comme invalide et réaffiche l'heure
        // actuelle). Le plafond de frappe du champ (64) borne
        // déjà la saisie et le collage ; cette garde ferme le
        // chemin d'un texte géant posé en code, qui lançait
        // les analyses de secours sur une chaîne énorme. Toute
        // heure légitime est très loin sous la borne.
        if (text == null || text.Length > 256)
        {
            time = TimeSpan.Zero;
            return false;
        }
        // Chiffres natifs (équipe 3, 2026-12-06) : une heure
        // tapée en chiffres arabo-indiens (ar-EG) ou persans
        // (fa-IR) était rejetée par tous les parseurs .NET.
        text = BornesExtrait.NormaliserChiffresNatifs(text, cultureActuelle);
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
        if (TryParseHeureFrancaise(text, out time))
        {
            return true;
        }
        if (TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out time))
        {
            // Durée lue, mais hors journée (« -01:00 », « 25:00 »,
            // « 1.14:30 ») : rejetée, pas de secours libre ensuite.
            if (!EstDansJournee(time))
            {
                time = TimeSpan.Zero;
                return false;
            }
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
                DateTime affichage = DateTime.Today.Add(DansJournee(selectedTime.Value));
                try
                {
                    return affichage.ToString(format, CultureInfo.InvariantCulture);
                }
                catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
                {
                    return affichage.ToString("HH:mm", CultureInfo.InvariantCulture);
                }
            }
            else
            {
                return string.Empty;
            }
                                }
    public static TimeSpan? CommitHeure(string? texte, TimeSpan? actuelle, string? timeFormat, CultureInfo cultureActuelle)
    {
                // Texte non modifié : aucun commit (v59 round 4, RA5.8
        // avec DatePickerCustom VAL-11) — le texte intact se
        // reformate, il ne réécrit pas SelectedTime.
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
        // DansJournee (v57) : un pas depuis une valeur hors
        // journée part de son heure du jour, comme l'affichage.
        TimeSpan current = DansJournee(selectedTime ?? TimeSpan.Zero);
        // long : un pas extrême (int.MaxValue) ne déborde pas.
        long hours = ((current.Hours + (long)delta) % 24 + 24) % 24;
        // SetCurrentValue : le pas met à jour la source du Binding
        // TwoWay au lieu de le détruire (RA2.5). Pas de 0 (ou
        // multiple de 24) : la valeur reposée est identique, le
        // DP ne change pas et aucun TimeChanged parasite ne part.
        return new TimeSpan(0, (int)hours, current.Minutes, current.Seconds, current.Milliseconds);
        }
    public static TimeSpan StepMinute(TimeSpan? selectedTime, int delta, int minuteStep)
    {
        TimeSpan current = DansJournee(selectedTime ?? TimeSpan.Zero);
        // long : un pas extrême (int.MaxValue) ne déborde pas.
        long total = current.Hours * 60L + current.Minutes + (long)delta * minuteStep;
        total = ((total % 1440) + 1440) % 1440;
        return new TimeSpan(0, (int)(total / 60), (int)(total % 60), current.Seconds, current.Milliseconds);
        }
    public static TimeSpan StepSecond(TimeSpan? selectedTime, int delta)
    {
        TimeSpan current = DansJournee(selectedTime ?? TimeSpan.Zero);
        // long : un pas extrême (int.MaxValue) ne déborde pas.
        // Composantes entières plutôt que TotalSeconds (double) :
        // aucun arrondi flottant sur les secondes.
        long totalSeconds = current.Hours * 3600L + current.Minutes * 60L + current.Seconds
            + (long)delta;
        totalSeconds = ((totalSeconds % 86400) + 86400) % 86400;
        return new TimeSpan(0, (int)(totalSeconds / 3600), (int)((totalSeconds / 60) % 60), (int)(totalSeconds % 60), current.Milliseconds);
        }
    public static TimeSpan StepMillisecond(TimeSpan? selectedTime, int delta, int millisecondStep)
    {
        TimeSpan current = DansJournee(selectedTime ?? TimeSpan.Zero);
        long totalMs = current.Ticks / TimeSpan.TicksPerMillisecond + (long)delta * millisecondStep;
        totalMs = ((totalMs % 86400000) + 86400000) % 86400000;
        return TimeSpan.FromTicks(totalMs * TimeSpan.TicksPerMillisecond);
        }
}
