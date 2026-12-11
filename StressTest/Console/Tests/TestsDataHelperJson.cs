using System.Diagnostics;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// DataHelper JSON v59 (Lot 4A) : écriture JSON, lecture double
/// format, détection, bornes et échec propre. Preuves :
/// différentiel ancien parseur (ParseDataLegacy, référence) vs
/// nouveau ParseData sur les fixtures générées avec le code
/// d'avant migration (fixtures-datahelper.json, embarquées
/// ci-dessous) + fuzz ancien format seedé ; aller-retours JSON ;
/// hostiles JSON et ancien format.
/// </summary>
public static class TestsDataHelperJson
{
    private const string Marqueur = "{\"format\":\"CustomObjectWPF.Data;v1\"";

    // Compte les TraceWarning de rejet DataHelper (borne
    // dépassée) : le rejet mémoïsé ne doit émettre qu'une
    // fois par instance de chaîne.
    private sealed class EcouteurRejets : TraceListener
    {
        public int Rejets;
        public override void Write(string? message) { }
        public override void WriteLine(string? message) { }
        public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? message)
        {
            if (message != null && message.Contains("rejetée", StringComparison.Ordinal)) Rejets++;
        }
        // Trace.TraceWarning(format, args) arrive par CET
        // overload (le message formaté n'est jamais construit
        // pour l'overload message) : sans lui, les rejets
        // émis en format+args sont invisibles (prouvé
        // 2026-12-06 après régénération des extractions).
        public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? format, params object?[]? args)
        {
            if (format != null && format.Contains("rejetée", StringComparison.Ordinal)) Rejets++;
        }
    }

    private static void VerifierDicosEgaux(
        Dictionary<string, string> attendu, Dictionary<string, string> obtenu, string quoi)
    {
        Cadre.VerifierEgal(attendu.Count, obtenu.Count, quoi + " : nombre de paires");
        foreach (KeyValuePair<string, string> kv in attendu)
        {
            Cadre.Verifier(obtenu.TryGetValue(kv.Key, out string? v) && v == kv.Value,
                $"{quoi} : clé [{kv.Key}] attendue [{kv.Value}], obtenue [{(obtenu.TryGetValue(kv.Key, out string? v2) ? v2 : "<absente>")}]");
        }
        string clesAtt = string.Join("\n", attendu.Keys.OrderBy(k => k, StringComparer.Ordinal));
        string clesObt = string.Join("\n", obtenu.Keys.OrderBy(k => k, StringComparer.Ordinal));
        Cadre.VerifierEgal(clesAtt, clesObt, quoi + " : clés exactes (casse comprise)");
    }

    private static Dictionary<string, string> Dico(params (string, string)[] paires)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in paires) d[k] = v;
        return d;
    }

    // ----------------------------------------------------------------
    // Forme d'écriture
    // ----------------------------------------------------------------

    public static void Test_DataJson_FormeEcriture()
    {
        Cadre.VerifierEgal(null, DataHelperExtrait.SerializeData(Dico()), "Dictionnaire vide -> null (inchangé)");
        Cadre.VerifierEgal(
            "{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"groupe\":\"menu\",\"priorite\":\"1\"}}",
            DataHelperExtrait.SerializeData(Dico(("groupe", "menu"), ("priorite", "1"))),
            "Forme JSON exacte, ordre d'insertion gardé");
        string? ser = DataHelperExtrait.SetDataValue(null, "ville", "Québec");
        Cadre.Verifier(ser != null && ser.StartsWith(Marqueur, StringComparison.Ordinal),
            $"SetDataValue écrit le marqueur JSON en tête : [{ser}]");
        Cadre.Verifier(ser != null && ser.Contains("Québec"),
            $"Accents lisibles dans la chaîne brute (encodeur UnicodeRanges.All) : [{ser}]");
        string? serSensible = DataHelperExtrait.SetDataValue(null, "k", "<a> & \"q\"");
        Cadre.VerifierEgal("<a> & \"q\"", DataHelperExtrait.GetDataValue(serSensible, "k"),
            "Aller-retour caractères sensibles <>&\"");
        Cadre.Verifier(serSensible != null && !serSensible.Contains("<a>"),
            $"Caractères sensibles échappés dans la forme brute : [{serSensible}]");
    }

    // ----------------------------------------------------------------
    // Différentiel : fixtures (générées avec le code d'avant)
    // ----------------------------------------------------------------

    // Fixtures générées par gen-fixtures (code DataHelper actuel, avant migration JSON).
    // Ne pas modifier à la main : régénérer depuis fixtures-datahelper.json.
    private static readonly (string Id, string? Entree, (string Cle, string Valeur)[] Attendu)[] Fixtures =
    {
        ("W01-simple", "groupe=menu;priorite=1", new (string, string)[] { ("groupe", "menu"), ("priorite", "1") }),
        ("W02-pointvirgule", "k=a\\;b", new (string, string)[] { ("k", "a;b") }),
        ("W03-egal", "k=a\\=b", new (string, string)[] { ("k", "a=b") }),
        ("W04-antislash", "k=a\\\\b", new (string, string)[] { ("k", "a\\b") }),
        ("W05-retours", "k=l1\\nl2\\rl3\\tl4", new (string, string)[] { ("k", "l1\nl2\rl3\tl4") }),
        ("W06-combine", "k=a\\;b\\=c\\\\d\\ne\\rf\\tg", new (string, string)[] { ("k", "a;b=c\\d\ne\rf\tg") }),
        ("W07-espaces-valeur", "k=\\sv\\s", new (string, string)[] { ("k", " v ") }),
        ("W08-espaces-seuls", "k=\\s\\s", new (string, string)[] { ("k", "  ") }),
        ("W09-espaces-mixtes", "k=\\t\\sx\\s\\n", new (string, string)[] { ("k", "\t x \n") }),
        ("W10-espaces-cles", "\\sx=1;y\\s=2", new (string, string)[] { ("x", "1"), ("y", "2") }),
        ("W11-unicode", "ville=Québec;cle été=valeur \uD83C\uDF89", new (string, string)[] { ("ville", "Québec"), ("cle été", "valeur \uD83C\uDF89") }),
        ("W12-nbsp", "k=\\u00A0x\\u00A0", new (string, string)[] { ("k", " x ") }),
        ("W13-emoji-cle", "\uD83D\uDD11=secret", new (string, string)[] { ("\uD83D\uDD11", "secret") }),
        ("W14-valeur-vide", "k=", new (string, string)[] { ("k", "") }),
        ("W15-cle-seule", "actif=", new (string, string)[] { ("actif", "") }),
        ("W16-casse", "Groupe=admin", new (string, string)[] { ("Groupe", "admin") }),
        ("W17-chemin-path", "k=C:\\\\path", new (string, string)[] { ("k", "C:\\path") }),
        ("W18-chemin-temp", "k=C:\\\\temp", new (string, string)[] { ("k", "C:\\temp") }),
        ("W19-cles-speciales", "a\\;b=1;a\\=b=2;\\==3;\\;=4;\\\\=5", new (string, string)[] { ("a;b", "1"), ("a=b", "2"), ("=", "3"), (";", "4"), ("\\", "5") }),
        ("W20-valeurs-litterales", "k=\\\\s;k2=\\\\u00E9;k3=a\\\\\\;b", new (string, string)[] { ("k", "\\s"), ("k2", "\\u00E9"), ("k3", "a\\;b") }),
        ("W21-espace-interne", "k=a b", new (string, string)[] { ("k", "a b") }),
        ("W22-cle-retour", "a\\nb=1", new (string, string)[] { ("a\nb", "1") }),
        ("W23-injection", "k=x\\;admin\\=oui", new (string, string)[] { ("k", "x;admin=oui") }),
        ("W24-piege-accolade", "{=1", new (string, string)[] { ("{", "1") }),
        ("W25-piege-guillemet", "\"=2", new (string, string)[] { ("\"", "2") }),
        ("W26-piege-format", "{\"format\"=3", new (string, string)[] { ("{\"format\"", "3") }),
        ("W27-piege-marqueur", "{\"format\":\"CustomObjectWPF.Data\\;v1\"=4", new (string, string)[] { ("{\"format\":\"CustomObjectWPF.Data;v1\"", "4") }),
        ("W28-piege-marqueur2", "{\"format\":\"CustomObjectWPF.Data=v1\",\"data\":{}}", new (string, string)[] { ("{\"format\":\"CustomObjectWPF.Data", "v1\",\"data\":{}}") }),
        ("W29-piege-valeur-json", "k={\"format\":\"CustomObjectWPF.Data\\;v1\",\"data\":{\"a\":\"b\"}}", new (string, string)[] { ("k", "{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}") }),
        ("W30-piege-json-complet-cle", "{\"format\":\"CustomObjectWPF.Data\\;v1\",\"data\":{\"a\":\"b\"}}=9", new (string, string)[] { ("{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}", "9") }),
        ("W31-genre-mesfilms", "genre=Drame\\; comédie", new (string, string)[] { ("genre", "Drame; comédie") }),
        ("W32-nbsp-seul", "k=\\u00A0", new (string, string)[] { ("k", " ") }),
        ("W33-unicode-bords", "k=\\u2003x\\u2003", new (string, string)[] { ("k", " x ") }),
        ("W34-tres-longue", "k=ab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\nab\\;\\=\\\\é\\n", new (string, string)[] { ("k", "ab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\nab;=\\é\n") }),
        ("W35-deux-cents-paires", "cle0=val0\\;\\=\\\\;cle1=val1\\;\\=\\\\;cle2=val2\\;\\=\\\\;cle3=val3\\;\\=\\\\;cle4=val4\\;\\=\\\\;cle5=val5\\;\\=\\\\;cle6=val6\\;\\=\\\\;cle7=val7\\;\\=\\\\;cle8=val8\\;\\=\\\\;cle9=val9\\;\\=\\\\;cle10=val10\\;\\=\\\\;cle11=val11\\;\\=\\\\;cle12=val12\\;\\=\\\\;cle13=val13\\;\\=\\\\;cle14=val14\\;\\=\\\\;cle15=val15\\;\\=\\\\;cle16=val16\\;\\=\\\\;cle17=val17\\;\\=\\\\;cle18=val18\\;\\=\\\\;cle19=val19\\;\\=\\\\;cle20=val20\\;\\=\\\\;cle21=val21\\;\\=\\\\;cle22=val22\\;\\=\\\\;cle23=val23\\;\\=\\\\;cle24=val24\\;\\=\\\\;cle25=val25\\;\\=\\\\;cle26=val26\\;\\=\\\\;cle27=val27\\;\\=\\\\;cle28=val28\\;\\=\\\\;cle29=val29\\;\\=\\\\;cle30=val30\\;\\=\\\\;cle31=val31\\;\\=\\\\;cle32=val32\\;\\=\\\\;cle33=val33\\;\\=\\\\;cle34=val34\\;\\=\\\\;cle35=val35\\;\\=\\\\;cle36=val36\\;\\=\\\\;cle37=val37\\;\\=\\\\;cle38=val38\\;\\=\\\\;cle39=val39\\;\\=\\\\;cle40=val40\\;\\=\\\\;cle41=val41\\;\\=\\\\;cle42=val42\\;\\=\\\\;cle43=val43\\;\\=\\\\;cle44=val44\\;\\=\\\\;cle45=val45\\;\\=\\\\;cle46=val46\\;\\=\\\\;cle47=val47\\;\\=\\\\;cle48=val48\\;\\=\\\\;cle49=val49\\;\\=\\\\;cle50=val50\\;\\=\\\\;cle51=val51\\;\\=\\\\;cle52=val52\\;\\=\\\\;cle53=val53\\;\\=\\\\;cle54=val54\\;\\=\\\\;cle55=val55\\;\\=\\\\;cle56=val56\\;\\=\\\\;cle57=val57\\;\\=\\\\;cle58=val58\\;\\=\\\\;cle59=val59\\;\\=\\\\;cle60=val60\\;\\=\\\\;cle61=val61\\;\\=\\\\;cle62=val62\\;\\=\\\\;cle63=val63\\;\\=\\\\;cle64=val64\\;\\=\\\\;cle65=val65\\;\\=\\\\;cle66=val66\\;\\=\\\\;cle67=val67\\;\\=\\\\;cle68=val68\\;\\=\\\\;cle69=val69\\;\\=\\\\;cle70=val70\\;\\=\\\\;cle71=val71\\;\\=\\\\;cle72=val72\\;\\=\\\\;cle73=val73\\;\\=\\\\;cle74=val74\\;\\=\\\\;cle75=val75\\;\\=\\\\;cle76=val76\\;\\=\\\\;cle77=val77\\;\\=\\\\;cle78=val78\\;\\=\\\\;cle79=val79\\;\\=\\\\;cle80=val80\\;\\=\\\\;cle81=val81\\;\\=\\\\;cle82=val82\\;\\=\\\\;cle83=val83\\;\\=\\\\;cle84=val84\\;\\=\\\\;cle85=val85\\;\\=\\\\;cle86=val86\\;\\=\\\\;cle87=val87\\;\\=\\\\;cle88=val88\\;\\=\\\\;cle89=val89\\;\\=\\\\;cle90=val90\\;\\=\\\\;cle91=val91\\;\\=\\\\;cle92=val92\\;\\=\\\\;cle93=val93\\;\\=\\\\;cle94=val94\\;\\=\\\\;cle95=val95\\;\\=\\\\;cle96=val96\\;\\=\\\\;cle97=val97\\;\\=\\\\;cle98=val98\\;\\=\\\\;cle99=val99\\;\\=\\\\;cle100=val100\\;\\=\\\\;cle101=val101\\;\\=\\\\;cle102=val102\\;\\=\\\\;cle103=val103\\;\\=\\\\;cle104=val104\\;\\=\\\\;cle105=val105\\;\\=\\\\;cle106=val106\\;\\=\\\\;cle107=val107\\;\\=\\\\;cle108=val108\\;\\=\\\\;cle109=val109\\;\\=\\\\;cle110=val110\\;\\=\\\\;cle111=val111\\;\\=\\\\;cle112=val112\\;\\=\\\\;cle113=val113\\;\\=\\\\;cle114=val114\\;\\=\\\\;cle115=val115\\;\\=\\\\;cle116=val116\\;\\=\\\\;cle117=val117\\;\\=\\\\;cle118=val118\\;\\=\\\\;cle119=val119\\;\\=\\\\;cle120=val120\\;\\=\\\\;cle121=val121\\;\\=\\\\;cle122=val122\\;\\=\\\\;cle123=val123\\;\\=\\\\;cle124=val124\\;\\=\\\\;cle125=val125\\;\\=\\\\;cle126=val126\\;\\=\\\\;cle127=val127\\;\\=\\\\;cle128=val128\\;\\=\\\\;cle129=val129\\;\\=\\\\;cle130=val130\\;\\=\\\\;cle131=val131\\;\\=\\\\;cle132=val132\\;\\=\\\\;cle133=val133\\;\\=\\\\;cle134=val134\\;\\=\\\\;cle135=val135\\;\\=\\\\;cle136=val136\\;\\=\\\\;cle137=val137\\;\\=\\\\;cle138=val138\\;\\=\\\\;cle139=val139\\;\\=\\\\;cle140=val140\\;\\=\\\\;cle141=val141\\;\\=\\\\;cle142=val142\\;\\=\\\\;cle143=val143\\;\\=\\\\;cle144=val144\\;\\=\\\\;cle145=val145\\;\\=\\\\;cle146=val146\\;\\=\\\\;cle147=val147\\;\\=\\\\;cle148=val148\\;\\=\\\\;cle149=val149\\;\\=\\\\;cle150=val150\\;\\=\\\\;cle151=val151\\;\\=\\\\;cle152=val152\\;\\=\\\\;cle153=val153\\;\\=\\\\;cle154=val154\\;\\=\\\\;cle155=val155\\;\\=\\\\;cle156=val156\\;\\=\\\\;cle157=val157\\;\\=\\\\;cle158=val158\\;\\=\\\\;cle159=val159\\;\\=\\\\;cle160=val160\\;\\=\\\\;cle161=val161\\;\\=\\\\;cle162=val162\\;\\=\\\\;cle163=val163\\;\\=\\\\;cle164=val164\\;\\=\\\\;cle165=val165\\;\\=\\\\;cle166=val166\\;\\=\\\\;cle167=val167\\;\\=\\\\;cle168=val168\\;\\=\\\\;cle169=val169\\;\\=\\\\;cle170=val170\\;\\=\\\\;cle171=val171\\;\\=\\\\;cle172=val172\\;\\=\\\\;cle173=val173\\;\\=\\\\;cle174=val174\\;\\=\\\\;cle175=val175\\;\\=\\\\;cle176=val176\\;\\=\\\\;cle177=val177\\;\\=\\\\;cle178=val178\\;\\=\\\\;cle179=val179\\;\\=\\\\;cle180=val180\\;\\=\\\\;cle181=val181\\;\\=\\\\;cle182=val182\\;\\=\\\\;cle183=val183\\;\\=\\\\;cle184=val184\\;\\=\\\\;cle185=val185\\;\\=\\\\;cle186=val186\\;\\=\\\\;cle187=val187\\;\\=\\\\;cle188=val188\\;\\=\\\\;cle189=val189\\;\\=\\\\;cle190=val190\\;\\=\\\\;cle191=val191\\;\\=\\\\;cle192=val192\\;\\=\\\\;cle193=val193\\;\\=\\\\;cle194=val194\\;\\=\\\\;cle195=val195\\;\\=\\\\;cle196=val196\\;\\=\\\\;cle197=val197\\;\\=\\\\;cle198=val198\\;\\=\\\\;cle199=val199\\;\\=\\\\", new (string, string)[] { ("cle0", "val0;=\\"), ("cle1", "val1;=\\"), ("cle2", "val2;=\\"), ("cle3", "val3;=\\"), ("cle4", "val4;=\\"), ("cle5", "val5;=\\"), ("cle6", "val6;=\\"), ("cle7", "val7;=\\"), ("cle8", "val8;=\\"), ("cle9", "val9;=\\"), ("cle10", "val10;=\\"), ("cle11", "val11;=\\"), ("cle12", "val12;=\\"), ("cle13", "val13;=\\"), ("cle14", "val14;=\\"), ("cle15", "val15;=\\"), ("cle16", "val16;=\\"), ("cle17", "val17;=\\"), ("cle18", "val18;=\\"), ("cle19", "val19;=\\"), ("cle20", "val20;=\\"), ("cle21", "val21;=\\"), ("cle22", "val22;=\\"), ("cle23", "val23;=\\"), ("cle24", "val24;=\\"), ("cle25", "val25;=\\"), ("cle26", "val26;=\\"), ("cle27", "val27;=\\"), ("cle28", "val28;=\\"), ("cle29", "val29;=\\"), ("cle30", "val30;=\\"), ("cle31", "val31;=\\"), ("cle32", "val32;=\\"), ("cle33", "val33;=\\"), ("cle34", "val34;=\\"), ("cle35", "val35;=\\"), ("cle36", "val36;=\\"), ("cle37", "val37;=\\"), ("cle38", "val38;=\\"), ("cle39", "val39;=\\"), ("cle40", "val40;=\\"), ("cle41", "val41;=\\"), ("cle42", "val42;=\\"), ("cle43", "val43;=\\"), ("cle44", "val44;=\\"), ("cle45", "val45;=\\"), ("cle46", "val46;=\\"), ("cle47", "val47;=\\"), ("cle48", "val48;=\\"), ("cle49", "val49;=\\"), ("cle50", "val50;=\\"), ("cle51", "val51;=\\"), ("cle52", "val52;=\\"), ("cle53", "val53;=\\"), ("cle54", "val54;=\\"), ("cle55", "val55;=\\"), ("cle56", "val56;=\\"), ("cle57", "val57;=\\"), ("cle58", "val58;=\\"), ("cle59", "val59;=\\"), ("cle60", "val60;=\\"), ("cle61", "val61;=\\"), ("cle62", "val62;=\\"), ("cle63", "val63;=\\"), ("cle64", "val64;=\\"), ("cle65", "val65;=\\"), ("cle66", "val66;=\\"), ("cle67", "val67;=\\"), ("cle68", "val68;=\\"), ("cle69", "val69;=\\"), ("cle70", "val70;=\\"), ("cle71", "val71;=\\"), ("cle72", "val72;=\\"), ("cle73", "val73;=\\"), ("cle74", "val74;=\\"), ("cle75", "val75;=\\"), ("cle76", "val76;=\\"), ("cle77", "val77;=\\"), ("cle78", "val78;=\\"), ("cle79", "val79;=\\"), ("cle80", "val80;=\\"), ("cle81", "val81;=\\"), ("cle82", "val82;=\\"), ("cle83", "val83;=\\"), ("cle84", "val84;=\\"), ("cle85", "val85;=\\"), ("cle86", "val86;=\\"), ("cle87", "val87;=\\"), ("cle88", "val88;=\\"), ("cle89", "val89;=\\"), ("cle90", "val90;=\\"), ("cle91", "val91;=\\"), ("cle92", "val92;=\\"), ("cle93", "val93;=\\"), ("cle94", "val94;=\\"), ("cle95", "val95;=\\"), ("cle96", "val96;=\\"), ("cle97", "val97;=\\"), ("cle98", "val98;=\\"), ("cle99", "val99;=\\"), ("cle100", "val100;=\\"), ("cle101", "val101;=\\"), ("cle102", "val102;=\\"), ("cle103", "val103;=\\"), ("cle104", "val104;=\\"), ("cle105", "val105;=\\"), ("cle106", "val106;=\\"), ("cle107", "val107;=\\"), ("cle108", "val108;=\\"), ("cle109", "val109;=\\"), ("cle110", "val110;=\\"), ("cle111", "val111;=\\"), ("cle112", "val112;=\\"), ("cle113", "val113;=\\"), ("cle114", "val114;=\\"), ("cle115", "val115;=\\"), ("cle116", "val116;=\\"), ("cle117", "val117;=\\"), ("cle118", "val118;=\\"), ("cle119", "val119;=\\"), ("cle120", "val120;=\\"), ("cle121", "val121;=\\"), ("cle122", "val122;=\\"), ("cle123", "val123;=\\"), ("cle124", "val124;=\\"), ("cle125", "val125;=\\"), ("cle126", "val126;=\\"), ("cle127", "val127;=\\"), ("cle128", "val128;=\\"), ("cle129", "val129;=\\"), ("cle130", "val130;=\\"), ("cle131", "val131;=\\"), ("cle132", "val132;=\\"), ("cle133", "val133;=\\"), ("cle134", "val134;=\\"), ("cle135", "val135;=\\"), ("cle136", "val136;=\\"), ("cle137", "val137;=\\"), ("cle138", "val138;=\\"), ("cle139", "val139;=\\"), ("cle140", "val140;=\\"), ("cle141", "val141;=\\"), ("cle142", "val142;=\\"), ("cle143", "val143;=\\"), ("cle144", "val144;=\\"), ("cle145", "val145;=\\"), ("cle146", "val146;=\\"), ("cle147", "val147;=\\"), ("cle148", "val148;=\\"), ("cle149", "val149;=\\"), ("cle150", "val150;=\\"), ("cle151", "val151;=\\"), ("cle152", "val152;=\\"), ("cle153", "val153;=\\"), ("cle154", "val154;=\\"), ("cle155", "val155;=\\"), ("cle156", "val156;=\\"), ("cle157", "val157;=\\"), ("cle158", "val158;=\\"), ("cle159", "val159;=\\"), ("cle160", "val160;=\\"), ("cle161", "val161;=\\"), ("cle162", "val162;=\\"), ("cle163", "val163;=\\"), ("cle164", "val164;=\\"), ("cle165", "val165;=\\"), ("cle166", "val166;=\\"), ("cle167", "val167;=\\"), ("cle168", "val168;=\\"), ("cle169", "val169;=\\"), ("cle170", "val170;=\\"), ("cle171", "val171;=\\"), ("cle172", "val172;=\\"), ("cle173", "val173;=\\"), ("cle174", "val174;=\\"), ("cle175", "val175;=\\"), ("cle176", "val176;=\\"), ("cle177", "val177;=\\"), ("cle178", "val178;=\\"), ("cle179", "val179;=\\"), ("cle180", "val180;=\\"), ("cle181", "val181;=\\"), ("cle182", "val182;=\\"), ("cle183", "val183;=\\"), ("cle184", "val184;=\\"), ("cle185", "val185;=\\"), ("cle186", "val186;=\\"), ("cle187", "val187;=\\"), ("cle188", "val188;=\\"), ("cle189", "val189;=\\"), ("cle190", "val190;=\\"), ("cle191", "val191;=\\"), ("cle192", "val192;=\\"), ("cle193", "val193;=\\"), ("cle194", "val194;=\\"), ("cle195", "val195;=\\"), ("cle196", "val196;=\\"), ("cle197", "val197;=\\"), ("cle198", "val198;=\\"), ("cle199", "val199;=\\") }),
        ("W36-vide", null, new (string, string)[] {  }),
        ("W37-melange", "Groupe=Menu;note=a\\;b\\=c;ville=\\s\\sQuébec\\s\\s;vide=;a\\=b=x\\;y", new (string, string)[] { ("Groupe", "Menu"), ("note", "a;b=c"), ("ville", "  Québec  "), ("vide", ""), ("a=b", "x;y") }),
        ("M01-xaml", "groupe=menu;priorite=1", new (string, string)[] { ("groupe", "menu"), ("priorite", "1") }),
        ("M02-espaces-format", " groupe = menu ; priorite = 1 ", new (string, string)[] { ("groupe", "menu"), ("priorite", "1") }),
        ("M03-morceaux-vides", "a=1;;b=2;", new (string, string)[] { ("a", "1"), ("b", "2") }),
        ("M04-pointsvirgules", ";;", new (string, string)[] {  }),
        ("M05-cle-vide", "=x", new (string, string)[] {  }),
        ("M06-cle-seule", "k", new (string, string)[] { ("k", "") }),
        ("M07-double-egal", "k==v", new (string, string)[] { ("k", "=v") }),
        ("M08-valeur-vide", "k=", new (string, string)[] { ("k", "") }),
        ("M09-cle-vide-espace", "= ", new (string, string)[] {  }),
        ("M10-doublons-casse", "Groupe=1;groupe=2;GROUPE=3", new (string, string)[] { ("Groupe", "3") }),
        ("M11-chemin-path", "k=C:\\path", new (string, string)[] { ("k", "C:\\path") }),
        ("M12-chemin-temp", "k=C:\\temp\\x", new (string, string)[] { ("k", "C:\temp\\x") }),
        ("M13-retour-litteral", "k=a\\nb", new (string, string)[] { ("k", "a\nb") }),
        ("M14-unicode-litteral", "k=\\u00E9", new (string, string)[] { ("k", "é") }),
        ("M15-hex-invalide", "k=\\u00ZZ", new (string, string)[] { ("k", "\\u00ZZ") }),
        ("M16-espaces-echappes", "k=\\s v\\s", new (string, string)[] { ("k", "  v ") }),
        ("M17-cle-seule-plus-paire", "actif;groupe=menu", new (string, string)[] { ("actif", ""), ("groupe", "menu") }),
        ("M18-cle-seule-fin", "k=v; k2", new (string, string)[] { ("k", "v"), ("k2", "") }),
        ("M19-onglets", "\t k \t = \t v \t", new (string, string)[] { ("k", "v") }),
        ("M20-blanc", "   ", new (string, string)[] {  }),
        ("M21-vide", "", new (string, string)[] {  }),
        ("M22-null", null, new (string, string)[] {  }),
        ("M23-pointvirgule-seul", ";", new (string, string)[] {  }),
        ("M24-egal-seul", "=", new (string, string)[] {  }),
        ("M25-piege-accolade", "{=x", new (string, string)[] { ("{", "x") }),
        ("M26-piege-format", "{\"format\"=x", new (string, string)[] { ("{\"format\"", "x") }),
        ("M27-piege-format-data", "{\"format\":\"CustomObjectWPF.Data=x", new (string, string)[] { ("{\"format\":\"CustomObjectWPF.Data", "x") }),
        ("M28-piege-guillemet", "\"k\"=v", new (string, string)[] { ("\"k\"", "v") }),
        ("M29-echappe-mesfilms", "genre=Drame\\; comédie", new (string, string)[] { ("genre", "Drame; comédie") }),
        ("M30-valeur-egal", "a=b=c=d", new (string, string)[] { ("a", "b=c=d") }),
        ("M31-unicode-brut", "clé été=valeur \uD83C\uDF89;\uD83D\uDD11=secret", new (string, string)[] { ("clé été", "valeur \uD83C\uDF89"), ("\uD83D\uDD11", "secret") }),
        ("M32-espace-interne", "k=a b", new (string, string)[] { ("k", "a b") }),
        ("M33-antislash-final", "k=abc\\", new (string, string)[] { ("k", "abc\\") }),
        ("M34-doublon-exact", "a=1;a=2", new (string, string)[] { ("a", "2") }),
        ("M35-cle-espaces", " a b = v ", new (string, string)[] { ("a b", "v") }),
    };

    public static void Test_DataJson_DifferentielFixtures()
    {
        foreach (var (id, entree, attenduPaires) in Fixtures)
        {
            var attendu = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (cle, valeur) in attenduPaires) attendu[cle] = valeur;
            var nouveau = DataHelperExtrait.ParseData(entree);
            var ancien = DataHelperExtrait.ParseDataLegacy(entree);
            VerifierDicosEgaux(attendu, nouveau, $"Fixture {id} : nouveau ParseData vs attendu d'avant migration");
            VerifierDicosEgaux(ancien, nouveau, $"Fixture {id} : différentiel ancien/nouveau");
            if (entree != null)
                Cadre.Verifier(!DataHelperExtrait.CommenceCommeObjetJsonData(entree),
                    $"Fixture {id} : ne doit pas être détectée JSON");
        }
    }

    // ----------------------------------------------------------------
    // Différentiel : fuzz ancien format (seedé, >= 10 000 comparés)
    // ----------------------------------------------------------------

    public static void Test_DataJson_DifferentielFuzzLegacy()
    {
        string[] fragments =
        {
            "a", "B", "k", "v", "1", "=", ";", "\\", " ", "\t", "{", "}", "\"", ":", ",",
            "format", "CustomObjectWPF.Data", ";v", "é", "Groupe", "groupe",
            "\\;", "\\=", "\\n", "\\u00E9", "\\s", "C:\\path", "C:\\temp",
            "{\"format\":\"CustomObjectWPF.Data;v", "menu", "🎉"
        };
        var rnd = new Random(20261202);
        int compares = 0, sautes = 0;
        for (int i = 0; i < 15000; i++)
        {
            int nb = rnd.Next(0, 14);
            var morceaux = new string[nb];
            for (int j = 0; j < nb; j++) morceaux[j] = fragments[rnd.Next(fragments.Length)];
            string s = string.Concat(morceaux);
            if (DataHelperExtrait.CommenceCommeObjetJsonData(s)) { sautes++; continue; }
            var ancien = DataHelperExtrait.ParseDataLegacy(s);
            var nouveau = DataHelperExtrait.ParseData(s);
            VerifierDicosEgaux(ancien, nouveau, $"Fuzz legacy #{i} s=[{s}]");
            compares++;
        }
        Cadre.Verifier(compares >= 10000,
            $"Fuzz legacy : {compares} comparés (attendu >= 10000), {sautes} sautés (détectés JSON par construction)");
    }

    public static void Test_DataJson_EcrivainLegacyJamaisJson()
    {
        // Preuve par fuzz de la détection : aucune sortie de
        // l'ancien écrivain (référence figée SerializeDataLegacy)
        // n'est détectée JSON, clés piégeuses comprises.
        string[] cles =
        {
            "k", "Groupe", "groupe", "a;b", "a=b", "=", ";", "\\", "{", "\"",
            "{\"format\"", "{\"format\":\"CustomObjectWPF.Data;v1\"",
            "{\"format\":\"CustomObjectWPF.Data", "clé été", "🔑", " x", "y ",
            "format", "data", "CustomObjectWPF.Data;v1",
            "{\"format\":1,\"data\":{\"a\":\"x", "{\"format\":x",
            "{\"data\":{\"a\":\"b\"}}", "{\"format\":null"
        };
        string[] valeurs =
        {
            "v", "menu", "a;b=c", "C:\\path", "C:\\temp", "  Québec  ", "",
            "{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}",
            "{\"format\":1,\"data\":{}}",
            "x;admin=oui", "\n\t", "🎉", "Drame; comédie", "\\s", "a b"
        };
        var rnd = new Random(777);
        for (int i = 0; i < 3000; i++)
        {
            var dico = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int nb = rnd.Next(0, 5);
            for (int j = 0; j < nb; j++)
                dico[cles[rnd.Next(cles.Length)]] = valeurs[rnd.Next(valeurs.Length)];
            string? ser = DataHelperExtrait.SerializeDataLegacy(dico);
            if (ser == null)
            {
                Cadre.VerifierEgal(0, dico.Count, $"Écrivain legacy #{i} : null seulement si vide");
                continue;
            }
            Cadre.Verifier(!DataHelperExtrait.CommenceCommeObjetJsonData(ser),
                $"Écrivain legacy #{i} : sortie détectée JSON (interdit) : [{ser}]");
            VerifierDicosEgaux(
                DataHelperExtrait.ParseDataLegacy(ser), DataHelperExtrait.ParseData(ser),
                $"Écrivain legacy #{i} différentiel : [{ser}]");
        }
    }

    // ----------------------------------------------------------------
    // Aller-retours JSON
    // ----------------------------------------------------------------

    public static void Test_DataJson_AllerRetours()
    {
        (string, string)[][] batteries =
        {
            new[] { ("groupe", "menu"), ("priorite", "1") },
            new[] { ("k", " v "), ("k2", "  "), ("k3", "\t x \n") },
            new[] { ("ville", "Québec"), ("cle été", "valeur 🎉"), ("🔑", "secret") },
            new[] { ("k", "\u00A0") },
            new[] { ("k", "") },
            new[] { ("a;b", "1"), ("a=b", "2"), ("=", "3"), (";", "4"), ("\\", "5") },
            new[] { ("k", "C:\\path"), ("k2", "C:\\temp"), ("k3", "a;b=c\\d\ne\rf\tg") },
            new[] { ("Groupe", "Menu") },
            new[] { ("k", "{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{}}") },
            new[] { ("genre", "Drame; comédie") },
        };
        foreach (var paires in batteries)
        {
            var dico = Dico(paires);
            string? ser = DataHelperExtrait.SerializeData(dico);
            VerifierDicosEgaux(dico, DataHelperExtrait.ParseData(ser),
                $"Aller-retour JSON dictionnaire : [{ser}]");
        }
        // Casse des clés préservée telle qu'écrite (lecture JSON).
        var relu = DataHelperExtrait.ParseData(DataHelperExtrait.SerializeData(Dico(("Groupe", "Menu"))));
        Cadre.Verifier(relu.Keys.Contains("Groupe"), "Clé « Groupe » : casse préservée à la relecture JSON");
        // Valeurs à espaces de bord exactes via Set/Get.
        string? data = DataHelperExtrait.SetDataValue(null, "ville", "  Québec  ");
        Cadre.VerifierEgal("  Québec  ", DataHelperExtrait.GetDataValue(data, "VILLE"),
            "Set/Get JSON : espaces de bord de la valeur exacts, nom insensible à la casse");
        // Valeur très longue sous la borne.
        string longue = new string('é', 50000);
        string? serLongue = DataHelperExtrait.SetDataValue(null, "k", longue);
        Cadre.VerifierEgal(longue, DataHelperExtrait.GetDataValue(serLongue, "k"),
            "Aller-retour JSON : valeur de 50 000 caractères");
        // 200 paires.
        var deuxCents = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < 200; i++) deuxCents[$"cle{i}"] = $"val{i};=\\";
        VerifierDicosEgaux(deuxCents,
            DataHelperExtrait.ParseData(DataHelperExtrait.SerializeData(deuxCents)),
            "Aller-retour JSON : 200 paires");
        // Fuzz dictionnaires JSON (seedé).
        var rnd = new Random(4242);
        // Jetons plutôt que caractères : indexer une chaîne
        // contenant 🎉 produirait des moitiés de surrogate
        // orphelines, normalisées en U+FFFD à l'écriture (testées
        // séparément dans Test_DataJson_Surrogates).
        string[] jetons = { "a", "b", ";", "=", "\\", " ", "\n", "\t", "é", "\"", "{", "}", "🎉" };
        for (int i = 0; i < 2000; i++)
        {
            var dico = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int nb = rnd.Next(0, 6);
            for (int j = 0; j < nb; j++)
            {
                string cle = "cle" + rnd.Next(0, 30);
                int len = rnd.Next(0, 25);
                var morceaux = new string[len];
                for (int c = 0; c < len; c++) morceaux[c] = jetons[rnd.Next(jetons.Length)];
                dico[cle] = string.Concat(morceaux);
            }
            string? ser = DataHelperExtrait.SerializeData(dico);
            VerifierDicosEgaux(dico, DataHelperExtrait.ParseData(ser),
                $"Fuzz aller-retour JSON #{i} : [{ser}]");
        }
    }

    // ----------------------------------------------------------------
    // Clés JSON écrites à la main
    // ----------------------------------------------------------------

    public static void Test_DataJson_ClesJson()
    {
        var d1 = DataHelperExtrait.ParseData(Marqueur + ",\"data\":{\" k \":\" v \",\"\":\"x\",\"  \":\"y\"}}");
        Cadre.VerifierEgal(1, d1.Count, "JSON main : clés vides après Trim ignorées");
        Cadre.VerifierEgal(" v ", d1["k"], "JSON main : clé rognée, valeur exacte (espaces gardés)");
        var d2 = DataHelperExtrait.ParseData(Marqueur + ",\"data\":{\"Groupe\":\"1\",\"groupe\":\"2\"}}");
        Cadre.VerifierEgal(1, d2.Count, "JSON main : doublon de casse = une clé");
        Cadre.VerifierEgal("2", d2["GROUPE"], "JSON main : collision de casse, le dernier gagne");
        var d3 = DataHelperExtrait.ParseData(Marqueur + ",\"data\":{\" a\":\"1\",\"a\":\"2\"}}");
        Cadre.VerifierEgal("2", d3["a"], "JSON main : collision après rognage, le dernier gagne");
        Cadre.VerifierEgal(0, DataHelperExtrait.ParseData(Marqueur + ",\"data\":{}}").Count,
            "JSON main : data vide = dictionnaire vide (valide)");
        var d4 = DataHelperExtrait.ParseData(Marqueur + ",\"data\":{\"a\":\"\\u00e9\"}}");
        Cadre.VerifierEgal("é", d4["a"], "JSON main : échappement \\u décodé par le parseur JSON");
        // Marqueur avec espaces : routé vers le lecteur JSON par
        // la détection tolérante (SEC-37), puis rejeté proprement
        // (acceptation compacte stricte) — avant, il tombait dans
        // l'ancien parseur et rendait des clés fantômes.
        string espace = "{\"format\" : \"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}";
        Cadre.Verifier(DataHelperExtrait.CommenceCommeObjetJsonData(espace),
            "Marqueur espacé : routé JSON (détection tolérante SEC-37)");
        Cadre.VerifierEgal(0, DataHelperExtrait.ParseData(espace).Count,
            "Marqueur espacé : rejet propre (vide), aucune clé fantôme legacy");
        // Format non-chaîne (SEC-37, run Samuel 2026-12-05
        // 23:47) : routé JSON dès l'objet Data détectable,
        // rejeté en bloc — avant, le routage exigeait la
        // chaîne du marqueur et l'ancien parseur rendait la
        // chaîne entière comme clé (1 paire).
        string formatNombre = "{\"format\":1,\"data\":{\"a\":\"b\"}}";
        Cadre.Verifier(DataHelperExtrait.CommenceCommeObjetJsonData(formatNombre),
            "Format nombre : routé JSON (objet Data détectable)");
        Cadre.VerifierEgal(0, DataHelperExtrait.ParseData(formatNombre).Count,
            "Format nombre : rejet en bloc (vide), aucune paire legacy");
        // Garde legacy : une sortie de l'ancien écrivain dont
        // la clé commence comme un objet JSON reste legacy —
        // son premier séparateur non échappé est le « = » de
        // la paire (preuve de non-collision du routage élargi).
        string sortieLegacy = DataHelperExtrait.SerializeDataLegacy(
            Dico(("{\"format\":1,\"data\":{\"a\":\"x", "y\"}}"))) !;
        Cadre.Verifier(!DataHelperExtrait.CommenceCommeObjetJsonData(sortieLegacy),
            "Sortie ancien écrivain JSON-shaped : pas de routage JSON (garde premier séparateur)");
        VerifierDicosEgaux(DataHelperExtrait.ParseDataLegacy(sortieLegacy),
            DataHelperExtrait.ParseData(sortieLegacy),
            "Sortie ancien écrivain JSON-shaped : relecture legacy intacte");
        // Cache de parse par instance (SEC-37) : même instance de
        // chaîne = même dictionnaire mémoïsé ; SetDataValue copie
        // avant de muter, le cache de l'ancienne chaîne reste pur.
        string chaineCache = new string("a=1;b=2".ToCharArray());
        var cache1 = DataHelperExtrait.ParseData(chaineCache);
        var cache2 = DataHelperExtrait.ParseData(chaineCache);
        Cadre.Verifier(ReferenceEquals(cache1, cache2),
            "Cache de parse : même instance de chaîne = dictionnaire mémoïsé");
        string? apresSet = DataHelperExtrait.SetDataValue(chaineCache, "c", "3");
        Cadre.VerifierEgal(2, DataHelperExtrait.ParseData(chaineCache).Count,
            "Cache de parse : SetDataValue ne pollue pas le cache de l'ancienne chaîne");
        Cadre.VerifierEgal("3", DataHelperExtrait.GetDataValue(apresSet, "c"),
            "Cache de parse : nouvelle chaîne relue correctement");
        // Guillemets simples : ce n'est pas du JSON et le marqueur
        // (guillemets doubles) ne correspond pas — relu en ancien
        // format, même nuance documentée.
        string simples = "{'format':'CustomObjectWPF.Data;v1','data':{'a':'b'}}";
        Cadre.Verifier(!DataHelperExtrait.CommenceCommeObjetJsonData(simples),
            "Guillemets simples : pas de routage JSON");
        VerifierDicosEgaux(DataHelperExtrait.ParseDataLegacy(simples),
            DataHelperExtrait.ParseData(simples), "Guillemets simples : relu en ancien format");
    }

    // ----------------------------------------------------------------
    // Hostiles JSON : échec propre (vide, aucune exception)
    // ----------------------------------------------------------------

    public static void Test_DataJson_Hostiles()
    {
        string valide = Marqueur + ",\"data\":{\"a\":\"b\"}}";
        string[] hostiles =
        {
            "{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}",
            "{\"format\":\"CustomObjectWPF.Data;v1\"",
            "{\"format\":\"CustomObjectWPF.Data;v2\",\"data\":{\"a\":\"b\"}}",
            "{\"format\":\"CustomObjectWPF.Data;v99\",\"data\":{\"a\":\"b\"}}",
            "{\"format\":\"CustomObjectWPF.Data;v1x\",\"data\":{\"a\":\"b\"}}",
            "{\"format\":\"CustomObjectWPF.Data;v0\",\"data\":{\"a\":\"b\"}}",
            "{\"format\":\"CustomObjectWPF.Data;V1\",\"data\":{\"a\":\"b\"}}",
            "{\"FORMAT\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}",
            "{\"format\":\"customobjectwpf.data;v1\",\"data\":{\"a\":\"b\"}}",
            Marqueur + ",\"data\":{\"a\":[[[[[[[[[[\"x\"]]]]]]]]]]}}",
            Marqueur + ",\"data\":{\"a\":[\"x\"]}}",
            Marqueur + ",\"data\":{\"a\":1}}",
            Marqueur + ",\"data\":{\"a\":true}}",
            Marqueur + ",\"data\":{\"a\":null}}",
            Marqueur + ",\"data\":{\"a\":{}}}",
            valide + "xyz",
            valide + "{}",
            valide + ";a=1",
            Marqueur + ",\"data\":{\"a\":\"b\",}}",
            Marqueur + ",/*c*/\"data\":{\"a\":\"b\"}}",
            " " + valide,
            "\t" + valide,
            "\n" + valide,
            "\uFEFF" + valide,
            " \uFEFF" + valide,
            "\u00A0" + valide,
            "{\"format\":\"CustomObjectWPF.Data;v1\"}",
            Marqueur + ",\"data\":{\"a\":\"b\"},\"extra\":{}}",
            Marqueur + ",\"data\":[]}",
            Marqueur + ",\"data\":\"a=b\"}",
            "{\"format\":\"CustomObjectWPF.Data;v1\",\"format\":\"x\",\"data\":{}}",
            Marqueur + ",\"data\":{\"a\":\"1\",\"a\":\"2\"}}",
            Marqueur + ",\"data\":{\"a\":\"1\",\"\\u0061\":\"2\"}}",
            Marqueur + ",\"data\":{\"a\":\"b\"},\"data\":{}}",
            // SEC-37 : profondeur extrême et variantes du marqueur
            // (routées JSON par la détection tolérante, rejetées
            // proprement — jamais de clés fantômes legacy).
            Marqueur + ",\"data\":{\"a\":" + new string('[', 10_000) + new string(']', 10_000) + "}}",
            "{ \"format\"\t:\n\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}",
            "{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"ok\":\"1\",\"n\":42}}",
            // SEC-37 (run 2026-12-05 23:47) : format non-chaîne
            // ou malformé — routé JSON par la détection élargie
            // (objet Data détectable + garde legacy), rejeté en
            // bloc ; avant, {"format":1,...} retombait en
            // legacy et rendait la chaîne entière comme clé.
            "{\"format\":1,\"data\":{\"a\":\"b\"}}",
            "{\"format\":-1.5e3,\"data\":{\"a\":\"b\"}}",
            "{\"format\":null,\"data\":{\"a\":\"b\"}}",
            "{\"format\":true,\"data\":{\"a\":\"b\"}}",
            "{\"format\":false,\"data\":{\"a\":\"b\"}}",
            "{\"format\":[\"CustomObjectWPF.Data;v1\"],\"data\":{\"a\":\"b\"}}",
            "{\"format\":{\"v\":1},\"data\":{\"a\":\"b\"}}",
            "{\"format\":\"autre\",\"data\":{\"a\":\"b\"}}",
            "{\"data\":{\"a\":\"b\"}}",
            "{ \"format\" : 1 , \"data\" : {\"a\":\"b\"} }",
            "{\"FORMAT\":null,\"data\":{\"a\":\"b\"}}",
            "{\"format\":1}",
            "{\"format\":}",
        };
        foreach (string h in hostiles)
        {
            var relu = DataHelperExtrait.ParseData(h);
            Cadre.VerifierEgal(0, relu.Count,
                $"Hostile JSON rejeté proprement : [{(h.Length > 90 ? h.Substring(0, 90) + "…" : h)}]");
            Cadre.VerifierEgal(null, DataHelperExtrait.GetDataValue(h, "a"),
                $"Hostile JSON : GetDataValue null : [{(h.Length > 60 ? h.Substring(0, 60) + "…" : h)}]");
        }
        // 2M caractères : borne avant parse, rejet rapide.
        string geantJson = Marqueur + ",\"data\":{\"k\":\"" + new string('a', 2000000) + "\"}}";
        var (reluGeant, duree) = Cadre.Chronometrer(() => DataHelperExtrait.ParseData(geantJson));
        Cadre.VerifierEgal(0, reluGeant.Count, "JSON de 2M caractères : vide (borne)");
        Cadre.Verifier(duree < 2000, $"JSON 2M rejeté vite : {duree} ms");
        // Rejet mémoïsé (résiduels 2026-12-06) : la même
        // instance trop longue relue ne ré-émet pas le
        // TraceWarning et rend le même dictionnaire caché
        // (avant : warning à chaque Get, spam sur Data
        // hostile relu en boucle). Une NOUVELLE instance
        // égale repart pour un warning (clé = instance).
        var ecouteur = new EcouteurRejets();
        Trace.Listeners.Add(ecouteur);
        try
        {
            string tropLongue = new string('q', 1_000_001);
            var rejete1 = DataHelperExtrait.ParseData(tropLongue);
            var rejete2 = DataHelperExtrait.ParseData(tropLongue);
            Cadre.Verifier(ReferenceEquals(rejete1, rejete2),
                "Rejet mémoïsé : même instance trop longue = même dictionnaire vide caché");
            Cadre.VerifierEgal(0, rejete2.Count, "Rejet mémoïsé : dictionnaire vide");
            Cadre.VerifierEgal(1, ecouteur.Rejets,
                $"Rejet mémoïsé : TraceWarning émis {ecouteur.Rejets} fois pour 2 lectures de la même instance, attendu 1");
            Cadre.VerifierEgal(null, DataHelperExtrait.GetDataValue(tropLongue, "k"),
                "Rejet mémoïsé : GetDataValue null sur chaîne trop longue");
            Cadre.VerifierEgal(1, ecouteur.Rejets,
                "Rejet mémoïsé : GetDataValue ne ré-émet pas le TraceWarning");
            string tropLongue2 = new string('q', 1_000_001);
            DataHelperExtrait.ParseData(tropLongue2);
            Cadre.VerifierEgal(2, ecouteur.Rejets,
                "Rejet mémoïsé : une nouvelle instance égale émet son propre TraceWarning");
            // Blanc mémoïsé : même instance = même dictionnaire.
            string blanc = new string(' ', 999_999);
            Cadre.Verifier(ReferenceEquals(
                    DataHelperExtrait.ParseData(blanc), DataHelperExtrait.ParseData(blanc)),
                "Blanc mémoïsé : même instance de blanc = dictionnaire caché (pas de re-balayage)");
        }
        finally
        {
            Trace.Listeners.Remove(ecouteur);
        }
    }

    // ----------------------------------------------------------------
    // Clés échappées (SEC-37, re-vérification 2026-12-06) : la
    // détection littérale laissait \u0066ormat au parseur legacy
    // (paires poubelle) au lieu du rejet en bloc — la détection
    // décode maintenant les deux premières clés (borné).
    // ----------------------------------------------------------------

    public static void Test_DataJson_ClesEchappees()
    {
        string[] rejetes =
        {
            "{\"\\u0066ormat\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}",
            "{\"\\u0064ata\":{\"a\":\"b\"},\"format\":\"CustomObjectWPF.Data;v1\"}",
            "{\"\\u0066ormat\":1,\"data\":{\"a\":\"b\"}}",
            "{\"autre\":1,\"\\u0064ata\":{\"a\":\"b\"}}",
            "{\"\\u0046ormat\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}",
            "{\"for\\u006dat\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}",
        };
        foreach (string h in rejetes)
        {
            Cadre.VerifierEgal(0, DataHelperExtrait.ParseData(h).Count,
                $"Clé échappée rejetée en bloc : [{h}]");
            Cadre.VerifierEgal(null, DataHelperExtrait.GetDataValue(h, "a"),
                $"Clé échappée : GetDataValue null : [{h}]");
        }
        // Non-collision legacy : un nom legacy en forme d'objet
        // JSON reste legacy (« = » avant « ; »).
        Cadre.VerifierEgal("v", DataHelperExtrait.GetDataValue("{\"format\":x=v", "{\"format\":x"),
            "Legacy en forme JSON : relecture legacy conservée");
        // Clé malformée : pas de routage JSON (la clé ne se
        // décode pas), relecture legacy comme avant — le texte
        // entier devient une clé legacy, aucune donnée Data
        // n'en sort.
        Cadre.Verifier(!DataHelperExtrait.CommenceCommeObjetJsonData("{\"\\u00zz\":1}"),
            "Échappement invalide : aucun routage JSON");
        Cadre.VerifierEgal(null, DataHelperExtrait.GetDataValue("{\"\\u00zz\":1}", "a"),
            "Échappement invalide : aucune donnée Data");
    }

    // ----------------------------------------------------------------
    // Bornes de longueur (les deux formats)
    // ----------------------------------------------------------------

    public static void Test_DataJson_BorneLongueur()
    {
        int borne = DataHelperExtrait.LongueurMaxData;
        string legacyBorne = "k=" + new string('a', borne - 2);
        Cadre.VerifierEgal(borne, legacyBorne.Length, "Construction borne exacte (ancien format)");
        Cadre.VerifierEgal(borne - 2, DataHelperExtrait.ParseData(legacyBorne)["k"].Length,
            "Ancien format à la borne exacte : lu");
        Cadre.VerifierEgal(0, DataHelperExtrait.ParseData(legacyBorne + "a").Count,
            "Ancien format à borne+1 : vide");
        string prefixeJson = Marqueur + ",\"data\":{\"k\":\"";
        string suffixeJson = "\"}}";
        int reste = borne - prefixeJson.Length - suffixeJson.Length;
        string jsonBorne = prefixeJson + new string('a', reste) + suffixeJson;
        Cadre.VerifierEgal(borne, jsonBorne.Length, "Construction borne exacte (JSON)");
        Cadre.VerifierEgal(reste, DataHelperExtrait.ParseData(jsonBorne)["k"].Length,
            "JSON à la borne exacte : lu");
        Cadre.VerifierEgal(0, DataHelperExtrait.ParseData(jsonBorne + " ").Count,
            "JSON à borne+1 (espace final) : vide — la borne précède le parse");
    }

    // ----------------------------------------------------------------
    // ClesChangees inter-formats (réécriture sans événement)
    // ----------------------------------------------------------------

    public static void Test_DataJson_ClesChangees()
    {
        string? json = DataHelperExtrait.SerializeData(Dico(("a", "1"), ("b", "2")));
        Cadre.VerifierEgal(0, DataHelperExtrait.ClesChangees("a=1;b=2", json).Count,
            "Réécriture ancien -> JSON, mêmes paires : aucun changement (pas d'événement)");
        Cadre.VerifierEgal(0, DataHelperExtrait.ClesChangees(json, "b=2;a=1").Count,
            "Réécriture JSON -> ancien, mêmes paires : aucun changement");
        Cadre.VerifierEgal("b", string.Join(",", DataHelperExtrait.ClesChangees(json,
            DataHelperExtrait.SerializeData(Dico(("a", "1"), ("b", "3"))))),
            "JSON -> JSON, b change : une clé");
        Cadre.VerifierEgal(0, DataHelperExtrait.ClesChangees(
            "genre=Drame\\; comédie", DataHelperExtrait.SerializeData(Dico(("genre", "Drame; comédie")))).Count,
            "Ancien échappé MesFilms -> JSON : aucun changement");
        Cadre.VerifierEgal(2, DataHelperExtrait.ClesChangees(json,
            "{\"format\":\"CustomObjectWPF.Data;v99\",\"data\":{}}").Count,
            "JSON corrompu (v99) relu vide : les 2 clés disparaissent (événement global)");
    }

    // ----------------------------------------------------------------
    // Surrogates orphelins (normalisation documentée)
    // ----------------------------------------------------------------

    public static void Test_DataJson_Surrogates()
    {
        string? ser = DataHelperExtrait.SetDataValue(null, "k", "a\uD800b");
        Cadre.VerifierEgal("a\uFFFDb", DataHelperExtrait.GetDataValue(ser, "k"),
            "Surrogate orphelin écrit : normalisé U+FFFD par l'écrivain JSON, aucune exception");
        var relu = DataHelperExtrait.ParseData(Marqueur + ",\"data\":{\"a\":\"\\ud800x\"}}");
        Cadre.VerifierEgal(0, relu.Count,
            "JSON avec \\ud800 orphelin : échec propre (GetString lève, rattrapé) — notre écrivain n'en émet jamais");
        var reluCle = DataHelperExtrait.ParseData(Marqueur + ",\"data\":{\"\\ud800\":\"v\"}}");
        Cadre.VerifierEgal(0, reluCle.Count,
            "JSON avec clé \\ud800 orphelin : échec propre aussi");
        string? serCle = DataHelperExtrait.SetDataValue(null, "k\uDC00", "v");
        Cadre.VerifierEgal("v", DataHelperExtrait.GetDataValue(serCle, "k\uFFFD"),
            "Surrogate orphelin dans une clé : normalisé, relu par la clé normalisée");
    }
}
