using System.Linq;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// RichTextBoxCustom v58 (lot B2) : compteurs incrémentaux par delta
/// de fenêtre (frappe et édition de bloc), normalisation des retours
/// du champ d'édition, coût par frappe ancien vs nouveau chemin pur.
/// Oracles : CompterMots complet (MarkdownExtrait) et le splice
/// brute-force TexteAvecEditionBloc.
/// </summary>
public static class TestsCompteursIncrementaux
{
    private static int Mots(string texte) => MarkdownExtrait.CompterMots(texte);

    private static void VerifierIncremental(string ancien, int offset, int supprimes,
        string insertion, string quoi)
    {
        string nouveau = ancien.Remove(offset, supprimes).Insert(offset, insertion);
        int obtenu = CompteursExtrait.CompterMotsIncremental(
            ancien, nouveau, Mots(ancien), offset, supprimes, insertion.Length);
        Cadre.VerifierEgal(Mots(nouveau), obtenu,
            $"{quoi} : ancien=[{Echapper(ancien)}] offset={offset} suppr={supprimes} ins=[{Echapper(insertion)}]");
    }

    private static string Echapper(string s) => s
        .Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t")
        .Replace("\u00A0", "<NBSP>").Replace("\u202F", "<NNBSP>");

    public static void Test_Compteurs_IncrementalCasLimites()
    {
        VerifierIncremental("bonjour monde", 3, 0, "x", "Lettre dans un mot");
        VerifierIncremental("bonjour monde", 3, 0, " ", "Espace qui coupe un mot");
        VerifierIncremental("bonjour monde", 7, 1, "", "Espace supprimé : fusion");
        VerifierIncremental("bonjour monde", 13, 0, " ici", "Mot ajouté en fin");
        VerifierIncremental("bonjour monde", 0, 0, "oh ", "Mot ajouté en tête");
        VerifierIncremental("bonjour monde", 8, 5, "", "Mot supprimé");
        VerifierIncremental("bonjour monde", 0, 7, "salut", "Mot remplacé");
        VerifierIncremental("", 0, 0, "mot", "Vide vers mot");
        VerifierIncremental("mot", 0, 3, "", "Mot vers vide");
        VerifierIncremental("a\u00A0b", 1, 1, "", "NBSP supprimé : fusion");
        VerifierIncremental("ab", 1, 0, "\u00A0", "NBSP inséré : coupe");
        VerifierIncremental("ab", 1, 0, "\u202F", "U+202F inséré : coupe");
        VerifierIncremental("un\r\ndeux", 2, 2, "", "Retour CRLF supprimé : fusion");
        VerifierIncremental("undeux", 2, 0, "\r\n", "Retour CRLF inséré : coupe");
        VerifierIncremental("un\ndeux", 2, 1, "", "Retour LF supprimé");
        VerifierIncremental("mot", 3, 0, "\r\n", "Entrée en fin : paragraphe vide");
        VerifierIncremental("a b c", 2, 1, "xy", "Lettre remplacée");
        VerifierIncremental("  espaces  ", 0, 2, "", "Blancs de tête supprimés");
        VerifierIncremental("mot\tmot", 3, 1, " ", "Tabulation vers espace");
        VerifierIncremental("abc", 1, 1, " ", "Lettre vers espace : coupe");
        VerifierIncremental("a b", 1, 1, "x", "Espace vers lettre : fusion");
        VerifierIncremental("debut fin", 6, 0, "un deux trois ", "Collage multi-mots");
        VerifierIncremental("premier\r\nsecond\r\ntroisieme", 9, 6, "2e",
            "Remplacement dans le paragraphe du milieu");
        VerifierIncremental("un deux trois", 3, 4, "2", "Mot du milieu remplacé par un chiffre");
    }

    public static void Test_Compteurs_IncrementalRejets()
    {
        // -1 = repli sur le comptage complet (le contrat de la librairie).
        Cadre.VerifierEgal(-1, CompteursExtrait.CompterMotsIncremental(
            "abc", "abc", 1, -1, 0, 0), "Offset négatif");
        Cadre.VerifierEgal(-1, CompteursExtrait.CompterMotsIncremental(
            "abc", "abc", 1, 0, -1, 0), "Supprimés négatifs");
        Cadre.VerifierEgal(-1, CompteursExtrait.CompterMotsIncremental(
            "abc", "abc", 1, 0, 0, -1), "Ajoutés négatifs");
        Cadre.VerifierEgal(-1, CompteursExtrait.CompterMotsIncremental(
            "abc", "abc", 1, 2, 2, 0), "Offset+supprimés hors de l'ancien");
        Cadre.VerifierEgal(-1, CompteursExtrait.CompterMotsIncremental(
            "abc", "abcd", 1, 3, 0, 2), "Longueurs incohérentes");
        Cadre.VerifierEgal(-1, CompteursExtrait.CompterMotsIncremental(
            "abc def", "xbc def", 2, 4, 0, 0), "Préfixe différent : offsets mensongers");
        Cadre.VerifierEgal(-1, CompteursExtrait.CompterMotsIncremental(
            "abc def", "abc dex", 2, 0, 0, 0), "Suffixe différent : offsets mensongers");
        Cadre.VerifierEgal(-1, CompteursExtrait.CompterMotsIncremental(
            "mot", "", 0, 0, 3, 0), "AnciensMots incohérent menant sous zéro");
        // Édition bien formée mais anciensMots juste : jamais -1.
        Cadre.VerifierEgal(1, CompteursExtrait.CompterMotsIncremental(
            "mot", "mots", 1, 3, 0, 1), "Édition bien formée");
    }

    public static void Test_Compteurs_IncrementalFuzz()
    {
        var rnd = new Random(58);
        const string alphabet = "ab \t\r\n\u00A0\u202Fcd";
        for (int i = 0; i < 4000; i++)
        {
            int len = rnd.Next(0, 61);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rnd.Next(alphabet.Length)];
            string ancien = new string(chars);
            int offset = rnd.Next(0, len + 1);
            int suppr = rnd.Next(0, Math.Min(10, len - offset) + 1);
            int insLen = rnd.Next(0, 13);
            var ins = new char[insLen];
            for (int j = 0; j < insLen; j++) ins[j] = alphabet[rnd.Next(alphabet.Length)];
            string insertion = new string(ins);
            string nouveau = ancien.Remove(offset, suppr).Insert(offset, insertion);
            int obtenu = CompteursExtrait.CompterMotsIncremental(
                ancien, nouveau, Mots(ancien), offset, suppr, insLen);
            Cadre.VerifierEgal(Mots(nouveau), obtenu,
                $"Fuzz #{i} : ancien=[{Echapper(ancien)}] offset={offset} suppr={suppr} ins=[{Echapper(insertion)}]");
        }
    }

    public static void Test_Compteurs_IncrementalFuzzParagraphes()
    {
        var rnd = new Random(5802);
        string[] jetons = { "mot", " ", "\r\n", "a", "\u00A0", "deux mots", "\t", "\n", "", "fin." };
        for (int i = 0; i < 2000; i++)
        {
            int n = rnd.Next(1, 13);
            string ancien = string.Concat(Enumerable.Range(0, n).Select(_ => jetons[rnd.Next(jetons.Length)]));
            int offset = rnd.Next(0, ancien.Length + 1);
            int suppr = rnd.Next(0, Math.Min(12, ancien.Length - offset) + 1);
            string insertion = string.Concat(Enumerable.Range(0, rnd.Next(0, 4))
                .Select(_ => jetons[rnd.Next(jetons.Length)]));
            string nouveau = ancien.Remove(offset, suppr).Insert(offset, insertion);
            int obtenu = CompteursExtrait.CompterMotsIncremental(
                ancien, nouveau, Mots(ancien), offset, suppr, insertion.Length);
            Cadre.VerifierEgal(Mots(nouveau), obtenu,
                $"Fuzz paragraphes #{i} : ancien=[{Echapper(ancien)}] offset={offset} suppr={suppr} ins=[{Echapper(insertion)}]");
        }
    }

    private static void VerifierBloc(string texte, int debut, int longueur,
        string prefixe, string edite, string quoi)
    {
        string oracle = CompteursExtrait.TexteAvecEditionBloc(texte, debut, longueur, prefixe, edite);
        var obtenu = CompteursExtrait.CompteursEditionBloc(
            texte, Mots(texte), texte.Length, debut, longueur, prefixe, edite);
        Cadre.VerifierEgal(Mots(oracle), obtenu.Mots,
            $"{quoi} (mots) : texte=[{Echapper(texte)}] debut={debut} longueur={longueur} prefixe=[{Echapper(prefixe)}] edite=[{Echapper(edite)}]");
        Cadre.VerifierEgal(oracle.Length, obtenu.Caracteres,
            $"{quoi} (caractères) : texte=[{Echapper(texte)}] debut={debut} longueur={longueur}");
    }

    public static void Test_Compteurs_EditionBlocCasLimites()
    {
        string doc = "# Titre\n\nPara un deux\n\n- a\n- b";
        VerifierBloc(doc, 9, 12, "", "Para modifié ici", "Bloc remplacé");
        VerifierBloc(doc, 9, 12, "", "", "Bloc vidé");
        VerifierBloc(doc, 9, 12, "", "ligne1\nligne2 trois", "Bloc multi-lignes");
        VerifierBloc("Para", 4, 0, "\n\n", "Nouveau bloc", "Nouveau bloc en fin");
        VerifierBloc("Para", 4, 0, "\n\n", "   ", "Nouveau bloc blanc : compteurs de base");
        VerifierBloc("Para", 0, 0, "", "Intro\n\n", "Nouveau bloc en tête");
        VerifierBloc("abc", 3, 0, "", "def", "Édition collée au mot de gauche : fusion");
        VerifierBloc("abc def", 4, 3, "", "ghi", "Dernier mot remplacé");
        VerifierBloc("un\r\n\r\ndeux trois", 6, 10, "", "deux", "Document CRLF");
        VerifierBloc("abc", -1, 2, "", "x", "Début négatif : base");
        VerifierBloc("abc", 2, 5, "", "x", "Hors bornes : base");
        VerifierBloc("abc", 0, -2, "", "x", "Longueur négative : base");
        VerifierBloc("", 0, 0, "", "Premier bloc", "Document vide");
        VerifierBloc("mot", 0, 3, "", "mot", "Édition identique");
    }

    public static void Test_Compteurs_EditionBlocFuzz()
    {
        var rnd = new Random(5803);
        string[] jetons = { "mot", " ", "\r\n", "\n\n", "a", "\u00A0", "deux mots", "# Titre", "" };
        string[] prefixes = { "", "\n\n", "\r\n\r\n" };
        for (int i = 0; i < 3000; i++)
        {
            string texte = string.Concat(Enumerable.Range(0, rnd.Next(0, 10))
                .Select(_ => jetons[rnd.Next(jetons.Length)]));
            int debut = rnd.Next(-1, texte.Length + 3);
            int longueur = rnd.Next(-1, 13);
            string prefixe = prefixes[rnd.Next(prefixes.Length)];
            string edite = string.Concat(Enumerable.Range(0, rnd.Next(0, 5))
                .Select(_ => jetons[rnd.Next(jetons.Length)]));
            VerifierBloc(texte, debut, longueur, prefixe, edite, $"Fuzz bloc #{i}");
        }
    }

    public static void Test_Compteurs_NormaliserRetours()
    {
        Cadre.VerifierEgal("l1\nl2",
            CompteursExtrait.NormaliserRetoursEdition("l1\r\nl2", "a\nb"),
            "Source LF : le champ CRLF est ramené en LF");
        Cadre.VerifierEgal("l1\r\nl2",
            CompteursExtrait.NormaliserRetoursEdition("l1\r\nl2", "a\r\nb"),
            "Source CRLF : inchangé");
        Cadre.VerifierEgal("l1\nl2",
            CompteursExtrait.NormaliserRetoursEdition("l1\nl2", "a\nb"),
            "Déjà LF : inchangé");
        Cadre.VerifierEgal("l1\nl2",
            CompteursExtrait.NormaliserRetoursEdition("l1\r\nl2", "abc"),
            "Référence sans retour : style LF");
        Cadre.VerifierEgal("l1\nl2",
            CompteursExtrait.NormaliserRetoursEdition("l1\rl2", "a\nb"),
            "CR seul ramené en LF");
        Cadre.VerifierEgal("",
            CompteursExtrait.NormaliserRetoursEdition("", "a\nb"), "Vide");
        // Le correctif v58 : un bloc confirmé sans changement ne
        // paraît plus modifié (avant, \r\n du champ != \n source).
        string source = "para\nsuite";
        Cadre.VerifierEgal(source,
            CompteursExtrait.NormaliserRetoursEdition("para\r\nsuite", source),
            "Bloc inchangé : égalité retrouvée");
    }

    public static void Test_Compteurs_CoutParFrappe()
    {
        // Document ~100 000 caractères. Ancien chemin pur par frappe :
        // 2 comptages complets + normalisations par Replace (borne
        // inférieure : l'extraction TextRange.Text et les invalidations
        // WPF de l'ancien chemin ne sont pas mesurables en console).
        // Nouveau : validation ordinale (memcmp) + fenêtre locale.
        string doc = string.Concat(Enumerable.Repeat(
            "Le renard brun rapide saute par-dessus le chien paresseux. ", 1700));
        int motsDoc = Mots(doc);
        int offset = doc.Length / 2;
        string nouveau = doc.Insert(offset, "x");
        Cadre.VerifierEgal(Mots(nouveau),
            CompteursExtrait.CompterMotsIncremental(doc, nouveau, motsDoc, offset, 0, 1),
            "Résultat incrémental sur le gros document");

        const int iterations = 100;
        long somme = 0;
        // Échauffement JIT.
        somme += Mots(doc) + CompteursExtrait.CompterMotsIncremental(doc, nouveau, motsDoc, offset, 0, 1);

        var ancien = Cadre.Chronometrer(() =>
        {
            long s = 0;
            for (int i = 0; i < iterations; i++)
            {
                s += Mots(doc);
                s += Mots(doc);
                s += doc.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n").Length;
            }
            return s;
        });
        var nouveauChemin = Cadre.Chronometrer(() =>
        {
            long s = 0;
            for (int i = 0; i < iterations; i++)
                s += CompteursExtrait.CompterMotsIncremental(doc, nouveau, motsDoc, offset, 0, 1);
            return s;
        });
        somme += ancien.Valeur + nouveauChemin.Valeur;
        Cadre.Verifier(nouveauChemin.DureeMs < ancien.DureeMs,
            $"Frappe sur {doc.Length} caractères, {iterations} itérations : " +
            $"ancien chemin pur {ancien.DureeMs} ms, nouveau {nouveauChemin.DureeMs} ms " +
            $"(somme de contrôle {somme})");

        // Édition de bloc : splice complet + comptage complet (ancien)
        // contre delta de fenêtre (nouveau).
        int debutBloc = doc.Length / 3;
        string edite = "bloc modifié avec quelques mots";
        var ancienBloc = Cadre.Chronometrer(() =>
        {
            long s = 0;
            for (int i = 0; i < iterations; i++)
            {
                string splice = CompteursExtrait.TexteAvecEditionBloc(doc, debutBloc, 20, "", edite);
                s += Mots(splice) + splice.Length;
            }
            return s;
        });
        var nouveauBloc = Cadre.Chronometrer(() =>
        {
            long s = 0;
            for (int i = 0; i < iterations; i++)
            {
                var c = CompteursExtrait.CompteursEditionBloc(
                    doc, motsDoc, doc.Length, debutBloc, 20, "", edite);
                s += c.Mots + c.Caracteres;
            }
            return s;
        });
        Cadre.Verifier(nouveauBloc.DureeMs < ancienBloc.DureeMs,
            $"Édition de bloc sur {doc.Length} caractères, {iterations} itérations : " +
            $"ancien {ancienBloc.DureeMs} ms, nouveau {nouveauBloc.DureeMs} ms");
    }
}
