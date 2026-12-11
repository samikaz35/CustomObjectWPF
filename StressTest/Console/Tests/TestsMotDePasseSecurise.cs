using System.Security;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Helpers SecureString (v59, lot 3) : création, égalité sans
/// chaîne, copie défensive, préfixe borné. Helper unique
/// partagé (Common.cs) consommé par les deux contrôles.
/// Aucune valeur n'apparaît dans les messages
/// d'échec : longueurs et booléens seulement.
/// </summary>
public static class TestsMotDePasseSecurise
{
    private delegate SecureString Creer(string? valeur);
    private delegate bool Egaux(SecureString a, SecureString b);
    private delegate SecureString Copier(SecureString source);
    private delegate string Prefixe(SecureString source, int maxCaracteres);

    private static void VerifierContrat(string nom, Creer creer, Egaux egaux, Copier copier, Prefixe prefixe)
    {
        using SecureString vide = creer(null);
        Cadre.Verifier(vide.Length == 0, $"{nom} : null -> longueur {vide.Length}, attendu 0");
        using SecureString vide2 = creer(string.Empty);
        Cadre.Verifier(egaux(vide, vide2), $"{nom} : deux vides doivent être égaux");

        using SecureString a = creer("Alpha123!");
        using SecureString b = creer("Alpha123!");
        using SecureString c = creer("Alpha124!");
        using SecureString d = creer("Alpha123");
        Cadre.Verifier(egaux(a, b), $"{nom} : valeurs identiques déclarées différentes");
        Cadre.Verifier(!egaux(a, c), $"{nom} : dernier caractère différent déclaré égal");
        Cadre.Verifier(!egaux(a, d), $"{nom} : longueurs différentes déclarées égales");
        Cadre.Verifier(!egaux(a, vide), $"{nom} : non-vide déclaré égal au vide");

        // Copie défensive : instances distinctes, mutation sans effet.
        SecureString copie = copier(a);
        Cadre.Verifier(!ReferenceEquals(copie, a), $"{nom} : la copie est la même instance que la source");
        Cadre.Verifier(egaux(copie, a), $"{nom} : la copie ne porte pas la même valeur (égalité booléenne)");
        copie.AppendChar('X');
        Cadre.Verifier(a.Length == 9, $"{nom} : copie modifiée, source à {a.Length} car., attendu 9");
        Cadre.Verifier(!egaux(copie, a), $"{nom} : copie modifiée encore déclarée égale");
        copie.Dispose();
        Cadre.Verifier(a.Length == 9, $"{nom} : copie disposée, source à {a.Length} car., attendu 9");

        // Préfixe borné.
        Cadre.Verifier(prefixe(a, 0).Length == 0, $"{nom} : préfixe 0 non vide");
        Cadre.Verifier(prefixe(a, -5).Length == 0, $"{nom} : préfixe négatif non vide");
        Cadre.Verifier(prefixe(a, 4).Length == 4, $"{nom} : préfixe 4 de longueur {prefixe(a, 4).Length}");
        Cadre.Verifier(prefixe(a, 4) == "Alph", $"{nom} : préfixe 4 incorrect (égalité booléenne)");
        Cadre.Verifier(prefixe(a, 1000).Length == 9, $"{nom} : préfixe au-delà de la longueur tronqué");
        Cadre.Verifier(prefixe(vide, 10).Length == 0, $"{nom} : préfixe du vide non vide");

        // Aller-retour Unicode (surrogates compris).
        using SecureString uni = creer("päss\U0001F511wörd");
        Cadre.Verifier(uni.Length == 10, $"{nom} : longueur Unicode {uni.Length}, attendu 10 unités UTF-16 (emoji = 2)");
        Cadre.Verifier(prefixe(uni, int.MaxValue) == "päss\U0001F511wörd",
            $"{nom} : aller-retour Unicode incorrect (égalité booléenne)");
    }

    public static void Test_SecureString_Contrat()
    {
        // Helper unique partagé (Common.cs) : un seul contrat,
        // consommé par PasswordBoxCustom et PasswordRevealCustom.
        VerifierContrat("SecurePasswordHelper",
            MotDePasseSecuriseExtrait.CreerSecureString,
            MotDePasseSecuriseExtrait.SecureStringsEgaux,
            MotDePasseSecuriseExtrait.CopierSecureString,
            MotDePasseSecuriseExtrait.ExtrairePrefixe);
    }

    public static void Test_SecureString_Plafond65536()
    {
        // SEC-20 : au-delà de 65536 caractères, AppendChar lève
        // ArgumentOutOfRangeException — CreerSecureString tronque
        // au plafond au lieu de planter.
        using SecureString geant = MotDePasseSecuriseExtrait.CreerSecureString(new string('a', 100001));
        Cadre.Verifier(geant.Length == 65536,
            $"Plafond SecureString : longueur {geant.Length}, attendu 65536 (tronqué, sans exception)");
        using SecureString limite = MotDePasseSecuriseExtrait.CreerSecureString(new string('b', 65536));
        Cadre.Verifier(limite.Length == 65536,
            $"Frontière exacte : longueur {limite.Length}, attendu 65536");
    }

    public static void Test_SecureString_PasseUnique()
    {
        // Mandat lents 2026-12-05 : CreerSecureString construit
        // en une passe (constructeur bulk) au lieu de la boucle
        // AppendChar (O(n²) DPAPI sous Windows). Équivalence
        // prouvée contre une référence construite par boucle :
        // même longueur, même contenu, troncature pareille.
        // (Le gain Windows n'est pas mesurable ici : sous
        // Linux, SecureString n'utilise pas DPAPI.)
        foreach (string source in new[] { "", "a", "MotDePasse!é\U0001F511", new string('x', 65536), new string('y', 100001) })
        {
            using SecureString reference = new();
            int limite = Math.Min(source.Length, 65536);
            for (int i = 0; i < limite; i++) reference.AppendChar(source[i]);
            using SecureString bulk = MotDePasseSecuriseExtrait.CreerSecureString(source);
            Cadre.Verifier(bulk.Length == limite,
                $"Passe unique : longueur {bulk.Length}, attendu {limite} (source {source.Length})");
            Cadre.Verifier(MotDePasseSecuriseExtrait.SecureStringsEgaux(reference, bulk),
                $"Passe unique : contenu différent de la référence boucle (source {source.Length})");
        }
        // Copie en une passe : modifiable et indépendante.
        using SecureString original = MotDePasseSecuriseExtrait.CreerSecureString("secret");
        using SecureString copie = MotDePasseSecuriseExtrait.CopierSecureString(original);
        copie.AppendChar('!');
        Cadre.Verifier(copie.Length == 7 && original.Length == 6,
            $"Copie passe unique : copie {copie.Length}/original {original.Length}, attendu 7/6 (copie modifiable, indépendante)");
        // Source en lecture seule : la copie reste modifiable
        // (repli boucle, sémantique d'avant préservée).
        using SecureString gele = MotDePasseSecuriseExtrait.CreerSecureString("gele");
        gele.MakeReadOnly();
        using SecureString copieGelee = MotDePasseSecuriseExtrait.CopierSecureString(gele);
        copieGelee.AppendChar('!');
        Cadre.Verifier(copieGelee.Length == 5,
            $"Copie d'une source lecture seule : longueur {copieGelee.Length}, attendu 5 (modifiable)");
    }

    public static void Test_SecureString_EgaliteFuzz()
    {
        // Fuzz seedé : égalité SecureString == égalité de chaînes.
        var rnd = new Random(59);
        string alphabet = "aA1!éÉ \U0001F511";
        for (int i = 0; i < 500; i++)
        {
            string s1 = string.Concat(Enumerable.Range(0, rnd.Next(0, 14))
                .Select(_ => alphabet[rnd.Next(alphabet.Length)]));
            string s2 = rnd.Next(3) == 0 ? s1 : string.Concat(Enumerable.Range(0, rnd.Next(0, 14))
                .Select(_ => alphabet[rnd.Next(alphabet.Length)]));
            using SecureString a = MotDePasseSecuriseExtrait.CreerSecureString(s1);
            using SecureString b = MotDePasseSecuriseExtrait.CreerSecureString(s2);
            bool attendu = s1 == s2;
            bool obtenu = MotDePasseSecuriseExtrait.SecureStringsEgaux(a, b);
            Cadre.Verifier(obtenu == attendu,
                $"Fuzz égalité (itération {i}, longueurs {s1.Length}/{s2.Length}) : attendu {attendu}, obtenu {obtenu} (valeurs jamais journalisées)");
        }
    }
}
