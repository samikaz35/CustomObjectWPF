using System.Text.RegularExpressions;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Plafonds regex (v59, lot 2C, rapport sécurité §2.4) : pattern
/// 4096 caractères, texte 1000000 caractères avant match, cache de
/// compilation borné, « vide = valide » inchangé, force du mot de
/// passe bornée sans changement de verdict sous le plafond.
/// </summary>
public static class TestsRegexPlafonds
{
    private static MasqueTexteSim Masque(string? mask, string texte)
    {
        var m = new MasqueTexteSim { InputMask = mask, Text = texte };
        m.CompileMask();
        m.ValidateText();
        return m;
    }

    private static RegexMotDePasseSim Pwd(string? regex, string mdp)
    {
        var p = new RegexMotDePasseSim { CustomRegex = regex, Password = mdp };
        p.CompileCustomRegex();
        p.ValidateCustomRegex();
        return p;
    }

    public static void Test_Regex_PatternTropLong()
    {
        string pattern4096 = new string('a', 4096);
        Cadre.Verifier(Masque(pattern4096, new string('a', 4096)).IsValid,
            "Pattern de 4096 caractères : compilé, 4096 'a' valides (frontière)");
        var trop = Masque(new string('a', 4097), new string('a', 4097));
        Cadre.Verifier(!trop.IsValid, "Pattern de 4097 caractères : invalide sans compilation");
        Cadre.VerifierEgal("Masque invalide", trop.MessageErreur,
            "Pattern trop long : message « Masque invalide »");

        var p = Pwd(new string('a', 5000), "abc");
        Cadre.Verifier(!p.IsValid && !p.IsRegexValid, "CustomRegex de 5000 caractères : IsValid et IsRegexValid faux");
        Cadre.Verifier(p.RegexError != null && p.RegexError.Contains("4096"),
            $"RegexError explique le plafond : obtenu [{p.RegexError}]");

        string geant = string.Concat(Enumerable.Repeat("[a-z]", 20000));
        var (m, duree) = Cadre.Chronometrer(() => Masque(geant, "abc"));
        Cadre.Verifier(!m.IsValid, "Pattern de 100000 caractères : invalide");
        Cadre.Verifier(duree < 2000,
            $"Pattern géant refusé sans compilation : attendu < 2000 ms, obtenu {duree} ms");
    }

    public static void Test_Regex_TexteTropLong()
    {
        Cadre.Verifier(Masque("[a-z]+", new string('a', 1000000)).IsValid,
            "Texte de 1000000 caractères qui matche : valide (frontière, plafond SEC-15)");
        var trop = Masque("[a-z]+", new string('a', 1000001));
        Cadre.Verifier(!trop.IsValid,
            "Texte de 1000001 caractères qui matcherait : invalide sans lancer le regex (plafond)");
        Cadre.VerifierEgal("Format invalide", trop.MessageErreur,
            "Texte trop long : même message qu'un non-match");
        var m = new MasqueTexteSim { InputMask = "[a-z]+", Text = new string('a', 1000001), ErrorMessage = "Trop long !" };
        m.CompileMask();
        m.ValidateText();
        Cadre.VerifierEgal("Trop long !", m.MessageErreur, "ErrorMessage personnalisé conservé sur texte trop long");

        var p = Pwd("[a-z]+", new string('a', 1000001));
        Cadre.Verifier(!p.IsValid && p.IsRegexValid && p.RegexError == null,
            "Mot de passe de 1000001 caractères : IsValid faux, pattern toujours valide (comme un non-match)");
        Cadre.Verifier(Pwd("[a-z]+", new string('a', 1000000)).IsValid,
            "Mot de passe de 1000000 caractères qui matche : valide");
    }

    public static void Test_Regex_VideToujoursValide()
    {
        Cadre.Verifier(Masque("[0-9]+", "").IsValid, "Masque posé + champ vide : valide (documenté)");
        Cadre.Verifier(!Masque("[0-9", "").IsValid,
            "Masque mal formé + champ vide : invalide (le masque invalide prime sur le vide)");
        Cadre.Verifier(!Masque(new string('a', 5000), "").IsValid,
            "Pattern trop long + champ vide : invalide (pattern invalide prime)");
        Cadre.Verifier(Pwd("[a-z]+", "").IsValid, "CustomRegex posé + mot de passe vide : valide");
        Cadre.Verifier(!Pwd(new string('a', 5000), "").IsValid,
            "Pattern trop long + mot de passe vide : invalide");
    }

    public static void Test_Regex_CacheCompilation()
    {
        // 100 patterns distincts en cycle, deux tours : les verdicts
        // restent exacts après purge du cache (32 entrées).
        for (int tour = 0; tour < 2; tour++)
        {
            for (int n = 1; n <= 100; n++)
            {
                string pattern = "a{" + n + "}";
                Cadre.Verifier(Masque(pattern, new string('a', n)).IsValid,
                    $"Tour {tour}, pattern a{{{n}}} : {n} 'a' valides");
                Cadre.Verifier(!Masque(pattern, new string('a', n + 1)).IsValid,
                    $"Tour {tour}, pattern a{{{n}}} : {n + 1} 'a' invalides");
            }
        }
        // Pattern mal formé en cache : verdict stable.
        Cadre.Verifier(!Masque("[a-", "x").IsValid && !Masque("[a-", "y").IsValid,
            "Pattern mal formé relu depuis le cache : toujours invalide");
        Cadre.Verifier(Masque("[a-z]+", "abc").IsValid, "Pattern valide après purges : toujours valide");
    }

    // Ancien calcul de force (oracle d'équivalence) : 4 regex sur
    // tout le mot de passe + comptage complet des scalaires.
    private static PasswordStrength AncienneForce(string password)
    {
        if (string.IsNullOrEmpty(password)) return PasswordStrength.Weak;
        int types = 0;
        if (Regex.IsMatch(password, @"\p{Ll}")) types++;
        if (Regex.IsMatch(password, @"\p{Lu}")) types++;
        if (Regex.IsMatch(password, @"\p{Nd}")) types++;
        if (Regex.IsMatch(password, @"[^\p{Ll}\p{Lu}\p{Nd}]")) types++;
        int longueur = 0;
        foreach (var _ in password.EnumerateRunes()) longueur++;
        if (longueur >= 12 && types == 4) return PasswordStrength.Strong;
        if (longueur >= 10 && types >= 3) return PasswordStrength.Good;
        if (longueur >= 8 && types >= 2) return PasswordStrength.Fair;
        return PasswordStrength.Weak;
    }

    public static void Test_Regex_ForceBorneeEquivalence()
    {
        string[] cas =
        {
            "", "a", "aA1!", "aA1!aaa", "aaaaaaa1", "aA1!aaaaa", "aA1!aaaaaa",
            "aA1!aaaaaaaa", "ÉÉÉÉÉÉÉÉÉé1!", "aA1!🔒🔒🔒🔒", "Motdepasseé1!",
            "12345678", "abcdefgh", "ABCDEFGH", "!!!!!!!!", "aB3$éÉ🔒xY9#",
        };
        foreach (string s in cas)
        {
            Cadre.VerifierEgal(AncienneForce(s), ForceMotDePasseExtrait.ComputeStrength(s),
                $"Force de [{s}] : verdict différent de l'ancien calcul");
        }
        var rnd = new Random(83);
        string alphabet = "aA1!éÉ 🔒bB2#";
        for (int i = 0; i < 2000; i++)
        {
            string s = string.Concat(Enumerable.Range(0, rnd.Next(0, 30))
                .Select(_ => alphabet[rnd.Next(alphabet.Length)]));
            Cadre.VerifierEgal(AncienneForce(s), ForceMotDePasseExtrait.ComputeStrength(s),
                $"Fuzz #{i} [{s}] : verdict différent de l'ancien calcul");
        }
    }

    public static void Test_Regex_ForcePlafondDocumente()
    {
        string auDela = new string('a', 100000) + "A1!";
        Cadre.VerifierEgal(PasswordStrength.Strong, AncienneForce(auDela),
            "Oracle : types après 100000 caractères -> Strong (ancien comportement)");
        Cadre.VerifierEgal(PasswordStrength.Weak, ForceMotDePasseExtrait.ComputeStrength(auDela),
            "Plafond documenté : types cherchés dans les 100000 premiers caractères (que des 'a') -> Weak");
        string dansPlafond = new string('a', 99997) + "A1!";
        Cadre.VerifierEgal(PasswordStrength.Strong, ForceMotDePasseExtrait.ComputeStrength(dansPlafond),
            "Types dans les 100000 premiers caractères : Strong (inchangé)");

        string geant = new string('a', 1_000_000);
        var (force, duree) = Cadre.Chronometrer(() => ForceMotDePasseExtrait.ComputeStrength(geant));
        Cadre.VerifierEgal(PasswordStrength.Weak, force, "1M de 'a' : Weak (1 type)");
        Cadre.Verifier(duree < 2000, $"Force sur 1M de caractères : attendu < 2000 ms, obtenu {duree} ms");
    }
}
