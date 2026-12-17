using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Validation par regex : TextBoxCustom.InputMask (CompileMask /
/// ValidateText) et CustomRegex des deux champs mot de passe.
/// Pattern entouré de ^(?:...)$ , RegexOptions.None, aucun timeout.
/// </summary>
public static class TestsRegex
{
    private static MasqueTexteSim Masque(string? mask, string texte)
    {
        var m = new MasqueTexteSim { InputMask = mask, Text = texte };
        m.CompileMask();
        m.ValidateText();
        return m;
    }

    public static void Test_Regex_MasqueMatchComplet()
    {
        Cadre.Verifier(Masque("[0-9]{3}", "123").IsValid, "\"123\" matche [0-9]{3}");
        Cadre.Verifier(!Masque("[0-9]{3}", "12").IsValid, "\"12\" rejeté (trop court)");
        Cadre.Verifier(!Masque("[0-9]{3}", "1234").IsValid, "\"1234\" rejeté (match complet, pas partiel)");
        Cadre.Verifier(!Masque("[0-9]{3}", "a123").IsValid, "\"a123\" rejeté");
        Cadre.Verifier(Masque("[0-9]{3}", "").IsValid, "Champ vide toujours valide (documenté)");
        Cadre.Verifier(Masque(null, "n'importe quoi").IsValid, "Pas de masque : valide");
        Cadre.Verifier(Masque("a|ab", "ab").IsValid, "Alternation \"a|ab\" : \"ab\" valide (groupe non capturant)");
        Cadre.VerifierEgal("", Masque("[0-9]{3}", "12").MessageErreur,
            "IsValid séparé du message (v0.1.84) : aucun message imposé quand ErrorMessage est null");
        var m = new MasqueTexteSim { InputMask = "[0-9]+", Text = "x", ErrorMessage = "Chiffres seulement" };
        m.CompileMask();
        m.ValidateText();
        Cadre.VerifierEgal("Chiffres seulement", m.MessageErreur, "ErrorMessage personnalisé");
    }

    public static void Test_Regex_MasqueInvalide()
    {
        var m = Masque("[0-9", "123");
        Cadre.Verifier(!m.IsValid, "Masque \"[0-9\" mal formé : IsValid faux");
        Cadre.VerifierEgal("", m.MessageErreur, "Masque mal formé : aucun message imposé sans ErrorMessage");
        Cadre.Verifier(!Masque("a{2,1}", "aa").IsValid, "Masque \"a{2,1}\" mal formé : invalide sans crash");
        Cadre.Verifier(!Masque("(", "x").IsValid, "Masque \"(\" mal formé : invalide sans crash");

        var p = new RegexMotDePasseSim { CustomRegex = "[a-", Password = "abc" };
        p.CompileCustomRegex();
        p.ValidateCustomRegex();
        Cadre.Verifier(!p.IsValid && !p.IsRegexValid && p.RegexError != null,
            $"CustomRegex \"[a-\" mal formé : attendu IsValid=false IsRegexValid=false RegexError non null, " +
            $"obtenu IsValid={p.IsValid} IsRegexValid={p.IsRegexValid} RegexError={p.RegexError}");
        var p2 = new RegexMotDePasseSim { CustomRegex = "[a-z]+", Password = "" };
        p2.CompileCustomRegex();
        p2.ValidateCustomRegex();
        Cadre.Verifier(p2.IsValid, "Mot de passe vide toujours valide (documenté)");
    }

    public static void Test_Regex_NewlineFinalContourneMasque()
    {
        var m = Masque("[0-9]+", "123\n");
        Cadre.Verifier(!m.IsValid,
            "Masque [0-9]+, texte \"123\\n\" : attendu invalide (match complet), obtenu valide " +
            "— le $ de ^(?:...)$ matche aussi avant le \\n final en .NET");
    }

    public static void Test_Regex_NewlineFinalContourneMotDePasse()
    {
        var p = new RegexMotDePasseSim { CustomRegex = "[a-z]+", Password = "abc\n" };
        p.CompileCustomRegex();
        p.ValidateCustomRegex();
        Cadre.Verifier(!p.IsValid,
            "CustomRegex [a-z]+, mot de passe \"abc\\n\" : attendu invalide (match complet), obtenu valide " +
            "— même contournement par le \\n final");
    }

    public static void Test_Regex_NewlineFinalContourneReveal()
    {
        var p = new RegexMotDePasseRevealSim { CustomRegex = "[a-z]+", Password = "abc\n" };
        p.CompileCustomRegex();
        p.ValidateCustomRegex();
        Cadre.Verifier(!p.IsValid,
            "PasswordRevealCustom CustomRegex [a-z]+, mot de passe \"abc\\n\" : attendu invalide, obtenu valide " +
            "— le code de validation est dupliqué, même contournement");
    }

    public static void Test_Regex_GelCatastrophiqueMasque()
    {
        var m = new MasqueTexteSim { InputMask = "(a+)+$", Text = new string('a', 26) + "b" };
        m.CompileMask();
        var r = Cadre.ExecuterAvecTimeout(() => { m.ValidateText(); return m.IsValid; }, timeoutMs: 3000);
        Cadre.Verifier(r.Termine,
            $"Gel confirmé : InputMask \"(a+)+$\", texte 26×'a'+\"b\" (27 caractères) : " +
            $"validation non terminée après {r.DureeMs} ms (Regex sans timeout, ValidateText roule à chaque frappe sur le thread UI)");
    }

    public static void Test_Regex_GelCatastrophiqueMotDePasse()
    {
        var p = new RegexMotDePasseSim { CustomRegex = "(x+x+)+y", Password = new string('x', 38) };
        p.CompileCustomRegex();
        var r = Cadre.ExecuterAvecTimeout(() => { p.ValidateCustomRegex(); return p.IsValid; }, timeoutMs: 3000);
        Cadre.Verifier(r.Termine,
            $"Gel confirmé : CustomRegex \"(x+x+)+y\", mot de passe 38×'x' (32×'x' ≈ 900 ms, 35×'x' ≈ 3 s : exponentiel) : " +
            $"validation non terminée après {r.DureeMs} ms (Regex sans timeout)");
    }

    public static void Test_Regex_EntreeGeante()
    {
        string geant = new string('a', 100000);
        var (valide, duree1) = Cadre.Chronometrer(() => Masque("[a-z]+", geant).IsValid);
        Cadre.Verifier(valide, "100000 'a' matchent [a-z]+");
        Cadre.Verifier(duree1 < 2000, $"Match de 100000 caractères : attendu < 2000 ms, obtenu {duree1} ms");
        var (invalide, duree2) = Cadre.Chronometrer(() => Masque("[a-z]+", geant + "1").IsValid);
        Cadre.Verifier(!invalide, "100000 'a' + \"1\" : invalide");
        Cadre.Verifier(duree2 < 2000, $"Non-match de 100001 caractères : attendu < 2000 ms, obtenu {duree2} ms");
    }

    public static void Test_Regex_PatternGeant()
    {
        string pattern = string.Concat(Enumerable.Repeat("[a-z]", 20000));
        var (m, duree) = Cadre.Chronometrer(() => Masque(pattern, "abc"));
        Cadre.Verifier(!m.IsValid, "Pattern de 100000 caractères (20000×[a-z]) : \"abc\" invalide (il faut 20000 lettres)");
        Cadre.Verifier(duree < 5000, $"Compilation+match pattern géant : attendu < 5000 ms, obtenu {duree} ms");
        var (m2, _) = Cadre.Chronometrer(() => Masque("a{100000}", new string('a', 100000)));
        Cadre.Verifier(m2.IsValid, "\"a{100000}\" matche 100000 'a'");
    }
}
