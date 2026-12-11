using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// DatePickerCustom / TimePickerCustom : parse du texte tapé (format
/// exact invariant puis analyse libre CurrentCulture), formatage,
/// commit (vide = effacé, invalide = valeur gardée), pas des flèches.
/// </summary>
public static class TestsDatesHeures
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");

    private static string D(DateTime d) => d.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static void Test_Date_ParseExactEtLibre()
    {
        Cadre.Verifier(DateExtrait.TryParseDate("18/11/2026", "dd/MM/yyyy", Fr, out DateTime d1) && D(d1) == "2026-11-18 00:00",
            $"\"18/11/2026\" fr-FR : attendu 2026-11-18, obtenu {(d1 == default ? "refusé" : D(d1))}");
        Cadre.Verifier(DateExtrait.TryParseDate("5/3/2026", "dd/MM/yyyy", Fr, out DateTime d2) && D(d2) == "2026-03-05 00:00",
            "\"5/3/2026\" (chiffres simples) accepté par le format exact");
        Cadre.Verifier(DateExtrait.TryParseDate("18 novembre 2026", "dd/MM/yyyy", Fr, out DateTime d3) && D(d3) == "2026-11-18 00:00",
            "\"18 novembre 2026\" fr-FR : analyse libre (exemple documenté)");
        Cadre.Verifier(DateExtrait.TryParseDate("2026-11-18", "dd/MM/yyyy", Fr, out DateTime d4) && D(d4) == "2026-11-18 00:00",
            "\"2026-11-18\" ISO : analyse libre");
        Cadre.Verifier(DateExtrait.TryParseDate("11/18/2026", "dd/MM/yyyy", En, out DateTime d5) && D(d5) == "2026-11-18 00:00",
            "\"11/18/2026\" en-US : le format exact échoue (mois 18), l'analyse libre en-US lit novembre");
        Cadre.Verifier(!DateExtrait.TryParseDate("11/18/2026", "dd/MM/yyyy", Fr, out _),
            "\"11/18/2026\" fr-FR : refusé");
        Cadre.Verifier(!DateExtrait.TryParseDate("32/13/2025", "dd/MM/yyyy", Fr, out _), "\"32/13/2025\" refusé");
        Cadre.Verifier(!DateExtrait.TryParseDate("29/02/2025", "dd/MM/yyyy", Fr, out _), "\"29/02/2025\" refusé (pas bissextile)");
        Cadre.Verifier(DateExtrait.TryParseDate("29/02/2024", "dd/MM/yyyy", Fr, out _), "\"29/02/2024\" accepté (bissextile)");
        Cadre.Verifier(!DateExtrait.TryParseDate("", "dd/MM/yyyy", Fr, out _), "Vide refusé par TryParseDate (le commit efface)");
        // Plafond de saisie analysée (v59, Lot 5A) : au-delà de 256
        // caractères, refus sans analyse — même une date lisible
        // noyée dans les espaces. À 256 pile, l'analyse libre lit.
        string geante = new string(' ', 300) + "18/11/2026";
        Cadre.Verifier(!DateExtrait.TryParseDate(geante, "dd/MM/yyyy", Fr, out _),
            "Saisie de 310 caractères : refusée sans analyse (plafond 256, Lot 5A)");
        string limite = new string(' ', 246) + "18/11/2026";
        Cadre.Verifier(DateExtrait.TryParseDate(limite, "dd/MM/yyyy", Fr, out DateTime d6) && D(d6) == "2026-11-18 00:00",
            "Saisie de 256 caractères pile : encore analysée (borne inclusive)");
        Cadre.VerifierEgal(new DateTime(2026, 1, 5),
            DateExtrait.CommitDate(geante, new DateTime(2026, 1, 5), "dd/MM/yyyy", Fr),
            "Commit saisie géante : frappe jetée, date actuelle gardée");
    }

    public static void Test_Date_AllerRetourCultures()
    {
        var date = new DateTime(2026, 11, 18);
        foreach (string nom in new[] { "fr-FR", "en-US", "de-DE", "tr-TR", "ar-EG" })
        {
            var culture = CultureInfo.GetCultureInfo(nom);
            string texte = DateExtrait.FormaterDate(date, "dd/MM/yyyy");
            Cadre.VerifierEgal("18/11/2026", texte, $"FormaterDate invariant sous {nom}");
            Cadre.Verifier(DateExtrait.TryParseDate(texte, "dd/MM/yyyy", culture, out DateTime relu) && relu == date,
                $"Aller-retour format->parse sous {nom} via \"{texte}\"");
        }
        Cadre.VerifierEgal("2026-11-18", DateExtrait.FormaterDate(date, "yyyy-MM-dd"), "Format yyyy-MM-dd");
        Cadre.VerifierEgal("", DateExtrait.FormaterDate(null, "dd/MM/yyyy"), "Aucune date : champ vide");
        Cadre.VerifierEgal("18/11/2026", DateExtrait.FormaterDate(date, ""), "Format vide : défaut dd/MM/yyyy");
    }

    public static void Test_Date_FormatInvalidePlante()
    {
        string parse, format;
        try
        {
            parse = DateExtrait.TryParseDate("18/11/2026", "x", Fr, out DateTime d)
                ? D(d) : "refusé sans crash";
        }
        catch (FormatException) { parse = "FormatException"; }
        try
        {
            format = "\"" + DateExtrait.FormaterDate(new DateTime(2026, 11, 18), "x") + "\"";
        }
        catch (FormatException) { format = "FormatException"; }
        Cadre.Verifier(parse != "FormatException" && format != "FormatException",
            $"DateFormat=\"x\" : attendu refus/repli sans crash (TimePicker.TryParseTime et SyncText protègent), " +
            $"obtenu TryParseDate={parse}, FormaterDate={format} — poser DateFormat=\"x\" en XAML plante au premier affichage/commit");
    }

    public static void Test_Date_HeureDansDateAcceptee()
    {
        // Contrat visible (v57, C15) : SelectedDate reste à minuit
        // après un commit qui contient une heure. Le correctif vit
        // au commit (date.Date), pas dans TryParseDate, qui reste un
        // parseur général (l'analyse libre lit l'heure, c'est son
        // rôle). Le test assert donc le contrat au site réel du
        // correctif, via CommitDate extractible — même exigence
        // qu'avant (SelectedDate à minuit), assertée là où elle est
        // tenue.
        bool ok = DateExtrait.TryParseDate("18/11/2026 14:30", "dd/MM/yyyy", Fr, out DateTime d);
        Cadre.Verifier(ok && d.Date == new DateTime(2026, 11, 18),
            $"\"18/11/2026 14:30\" : TryParseDate doit lire la date, obtenu {(ok ? D(d) : "refusé")}");
        DateTime? commit = DateExtrait.CommitDate("18/11/2026 14:30", new DateTime(2026, 1, 5), "dd/MM/yyyy", Fr);
        Cadre.Verifier(commit == new DateTime(2026, 11, 18),
            $"Commit \"18/11/2026 14:30\" : attendu SelectedDate 2026-11-18 à minuit, obtenu {(commit == null ? "null" : D(commit.Value))}");
        DateTime? commitIso = DateExtrait.CommitDate("2026-11-18T23:59:59", null, "dd/MM/yyyy", Fr);
        Cadre.Verifier(commitIso == new DateTime(2026, 11, 18),
            $"Commit ISO avec heure : attendu minuit, obtenu {(commitIso == null ? "null" : D(commitIso.Value))}");
    }

    public static void Test_Date_Commit()
    {
        var actuelle = new DateTime(2026, 1, 5);
        Cadre.VerifierEgal(null, DateExtrait.CommitDate("", actuelle, "dd/MM/yyyy", Fr), "Champ vide : date effacée");
        Cadre.VerifierEgal(null, DateExtrait.CommitDate("   ", actuelle, "dd/MM/yyyy", Fr), "Espaces : date effacée");
        Cadre.VerifierEgal(actuelle, DateExtrait.CommitDate("abc", actuelle, "dd/MM/yyyy", Fr),
            "Frappe invalide jetée : date actuelle gardée");
        Cadre.VerifierEgal(new DateTime(2027, 1, 1), DateExtrait.CommitDate("01/01/2027", actuelle, "dd/MM/yyyy", Fr),
            "Date lisible : devient SelectedDate");
    }

    public static void Test_Heure_ParseFormats()
    {
        Cadre.Verifier(HeureExtrait.TryParseTime("14:30", "HH:mm", Fr, out TimeSpan t1) && t1 == TimeSpan.FromHours(14.5),
            "\"14:30\" -> 14:30");
        Cadre.Verifier(HeureExtrait.TryParseTime("9:05", "HH:mm", Fr, out TimeSpan t2) && t2 == new TimeSpan(9, 5, 0),
            "\"9:05\" -> 09:05");
        Cadre.Verifier(HeureExtrait.TryParseTime("14:30:45.123", "HH:mm", Fr, out TimeSpan t3) && t3 == new TimeSpan(0, 14, 30, 45, 123),
            "\"14:30:45.123\" -> millisecondes conservées");
        Cadre.Verifier(HeureExtrait.TryParseTime("2:30 PM", "HH:mm", En, out TimeSpan t4) && t4 == new TimeSpan(14, 30, 0),
            "\"2:30 PM\" en-US -> 14:30 (analyse libre)");
        Cadre.Verifier(!HeureExtrait.TryParseTime("24:00", "HH:mm", Fr, out _), "\"24:00\" refusé");
        Cadre.Verifier(!HeureExtrait.TryParseTime("14:60", "HH:mm", Fr, out _), "\"14:60\" refusé");
        Cadre.Verifier(!HeureExtrait.TryParseTime("14:30:60", "HH:mm", Fr, out _), "\"14:30:60\" refusé");
        Cadre.Verifier(!HeureExtrait.TryParseTime("", "HH:mm", Fr, out _), "Vide refusé par TryParseTime");
        Cadre.Verifier(!HeureExtrait.TryParseTime("abc", "HH:mm", Fr, out _), "\"abc\" refusé");
        Cadre.Verifier(HeureExtrait.TryParseTime("14:30", "x", Fr, out TimeSpan t5) && t5 == new TimeSpan(14, 30, 0),
            "TimeFormat=\"x\" invalide : les formats de secours lisent quand même \"14:30\" (protégé)");
        // Plafond de saisie analysée (v59, Lot 5A) : au-delà de 256
        // caractères, refus sans analyse. À 256 pile, les secours lisent.
        string geante = new string(' ', 300) + "14:30";
        Cadre.Verifier(!HeureExtrait.TryParseTime(geante, "HH:mm", Fr, out _),
            "Saisie de 305 caractères : refusée sans analyse (plafond 256, Lot 5A)");
        string limite = new string(' ', 251) + "14:30";
        Cadre.Verifier(HeureExtrait.TryParseTime(limite, "HH:mm", Fr, out TimeSpan t6) && t6 == new TimeSpan(14, 30, 0),
            "Saisie de 256 caractères pile : encore analysée (borne inclusive)");
        Cadre.VerifierEgal(new TimeSpan(9, 5, 0),
            HeureExtrait.CommitHeure(geante, new TimeSpan(9, 5, 0), "HH:mm", Fr),
            "Commit saisie géante : frappe jetée, heure actuelle gardée");
    }

    public static void Test_Heure_14h30DocumenteRefuse()
    {
        bool ok1 = HeureExtrait.TryParseTime("14h30", "HH:mm", Fr, out TimeSpan t1);
        bool ok2 = HeureExtrait.TryParseTime("14 h 30", "HH:mm", Fr, out TimeSpan t2);
        Cadre.Verifier(ok1 && t1 == new TimeSpan(14, 30, 0),
            $"\"14h30\" fr-FR : attendu 14:30 (exemple donné dans le commentaire de TryParseTime), " +
            $"obtenu {(ok1 ? t1.ToString() : "refusé")} ; \"14 h 30\" : {(ok2 ? t2.ToString() : "refusé")}");
    }

    public static void Test_Heure_HorsJourneeAcceptee()
    {
        bool okNeg = HeureExtrait.TryParseTime("-01:00", "HH:mm", Fr, out TimeSpan tNeg);
        bool okJours = HeureExtrait.TryParseTime("1.14:30", "HH:mm", Fr, out TimeSpan tJours);
        Cadre.Verifier(!okNeg && !okJours,
            $"Heure du jour attendue dans [0,24h) : \"-01:00\" obtenu {(okNeg ? tNeg.ToString() : "refusé")}, " +
            $"\"1.14:30\" obtenu {(okJours ? tJours.ToString() : "refusé")} — le secours TimeSpan.TryParse accepte négatifs et jours");
    }

    public static void Test_Heure_FormatAllerRetour()
    {
        var t = new TimeSpan(0, 14, 30, 45, 123);
        Cadre.VerifierEgal("14:30:45.123", HeureExtrait.FormaterHeure(t, "HH:mm:ss.fff"), "Format HH:mm:ss.fff");
        Cadre.Verifier(HeureExtrait.TryParseTime("14:30:45.123", "HH:mm:ss.fff", Fr, out TimeSpan relu) && relu == t,
            "Aller-retour format->parse avec millisecondes");
        Cadre.VerifierEgal("", HeureExtrait.FormaterHeure(null, "HH:mm"), "Aucune heure : champ vide");
        Cadre.VerifierEgal("14:00", HeureExtrait.FormaterHeure(TimeSpan.FromHours(14), "x"),
            "TimeFormat=\"x\" invalide : repli HH:mm (protégé, contrairement à DatePicker)");
        Cadre.VerifierEgal(null, HeureExtrait.CommitHeure("", t, "HH:mm", Fr), "Commit vide : heure effacée");
        Cadre.VerifierEgal(t, HeureExtrait.CommitHeure("abc", t, "HH:mm", Fr), "Commit invalide : heure gardée");
    }

    public static void Test_Heure_FormaterHorsBornes()
    {
        string max;
        try { max = "\"" + HeureExtrait.FormaterHeure(TimeSpan.MaxValue, "HH:mm") + "\""; }
        catch (Exception ex) { max = ex.GetType().Name; }
        string h25 = HeureExtrait.FormaterHeure(TimeSpan.FromHours(25), "HH:mm");
        string hNeg = HeureExtrait.FormaterHeure(TimeSpan.FromHours(-5), "HH:mm");
        Cadre.Verifier(max != "ArgumentOutOfRangeException",
            $"SelectedTime hors journée : FormaterHeure(TimeSpan.MaxValue) attendu sans crash, obtenu {max} " +
            $"(DateTime.Today.Add déborde, le catch ne couvre que FormatException) ; " +
            $"25h s'affiche \"{h25}\" et -5h s'affiche \"{hNeg}\" (perte silencieuse à l'affichage)");
    }

    public static void Test_Heure_PasBoucle()
    {
        Cadre.VerifierEgal(TimeSpan.Zero, HeureExtrait.StepHour(new TimeSpan(23, 0, 0), 1), "23h +1 -> 00h (boucle)");
        Cadre.VerifierEgal(new TimeSpan(23, 0, 0), HeureExtrait.StepHour(TimeSpan.Zero, -1), "00h -1 -> 23h");
        Cadre.VerifierEgal(TimeSpan.Zero, HeureExtrait.StepMinute(new TimeSpan(23, 59, 0), 1, 1), "23:59 +1min -> 00:00");
        Cadre.VerifierEgal(new TimeSpan(11, 30, 0), HeureExtrait.StepMinute(new TimeSpan(10, 0, 0), 1, 90),
            "MinuteStep=90 (rendez-vous d'1h30) : 10:00 -> 11:30");
        Cadre.VerifierEgal(new TimeSpan(10, 0, 0), HeureExtrait.StepMinute(new TimeSpan(10, 0, 0), 1, 0),
            "MinuteStep=0 : immobile (choix de l'app respecté)");
        Cadre.VerifierEgal(new TimeSpan(9, 30, 0), HeureExtrait.StepMinute(new TimeSpan(10, 0, 0), 1, -30),
            "MinuteStep=-30 : sens inversé");
        var extreme = HeureExtrait.StepMinute(new TimeSpan(10, 0, 0), 1, int.MaxValue);
        long attenduMinutes = ((600L + int.MaxValue) % 1440 + 1440) % 1440;
        Cadre.VerifierEgal(new TimeSpan(0, (int)(attenduMinutes / 60), (int)(attenduMinutes % 60), 0),
            extreme, "MinuteStep=int.MaxValue : pas de débordement (long, documenté)");
        Cadre.VerifierEgal(TimeSpan.Zero, HeureExtrait.StepSecond(new TimeSpan(23, 59, 59), 1), "23:59:59 +1s -> 00:00:00");
        Cadre.VerifierEgal(TimeSpan.Zero, HeureExtrait.StepMillisecond(new TimeSpan(0, 23, 59, 59, 999), 1, 1),
            "23:59:59.999 +1ms -> 00:00:00.000");
        Cadre.VerifierEgal(new TimeSpan(1, 0, 0), HeureExtrait.StepHour(null, 1), "Rien de choisi : pas depuis 00:00");
    }
}
