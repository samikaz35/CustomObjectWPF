using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// PasswordRevealCustom.ComputeStrength : longueur + variété
/// (4 regex ASCII [a-z] [A-Z] [0-9] [^a-zA-Z0-9]).
/// Fort : >=12 et 4 types ; Bon : >=10 et >=3 ; Moyen : >=8 et >=2.
/// </summary>
public static class TestsPassword
{
    private static PasswordStrength F(string s) => ForceMotDePasseExtrait.ComputeStrength(s);

    public static void Test_Force_Frontieres()
    {
        Cadre.VerifierEgal(PasswordStrength.Weak, F(""), "Vide -> Weak");
        Cadre.VerifierEgal(PasswordStrength.Weak, F(null!), "null -> Weak");
        Cadre.VerifierEgal(PasswordStrength.Weak, F("aA1!"), "4 caractères 4 types -> Weak (trop court)");
        Cadre.VerifierEgal(PasswordStrength.Weak, F("aA1!aaa"), "7 caractères 4 types -> Weak");
        Cadre.VerifierEgal(PasswordStrength.Fair, F("aaaaaaa1"), "8 caractères 2 types -> Fair (frontière exacte)");
        Cadre.VerifierEgal(PasswordStrength.Weak, F("aaaaaaaa"), "8 caractères 1 type -> Weak");
        Cadre.VerifierEgal(PasswordStrength.Fair, F("aA1!aaaaa"), "9 caractères 4 types -> Fair");
        Cadre.VerifierEgal(PasswordStrength.Good, F("aA1!aaaaaa"), "10 caractères 4 types -> Good (frontière exacte)");
        Cadre.VerifierEgal(PasswordStrength.Good, F("aA1!aaaaaaa"), "11 caractères 4 types -> Good (pas encore Strong)");
        Cadre.VerifierEgal(PasswordStrength.Strong, F("aA1!aaaaaaaa"), "12 caractères 4 types -> Strong (frontière exacte)");
        Cadre.VerifierEgal(PasswordStrength.Good, F("aA1aaaaaaaaa"), "12 caractères 3 types -> Good");
        Cadre.VerifierEgal(PasswordStrength.Good, F("a1aaaaaaaaaa"), "12 caractères 2 types -> Good (round 2 VAL-22 : la longueur compense la variété)");
        Cadre.VerifierEgal(PasswordStrength.Fair, F("a1aaaaaaaaa"), "11 caractères 2 types -> Fair (frontière exacte du Bon à 12)");
        // Accents (v57 C21, prouvés round 2 VAL-22) : É compte
        // majuscule (\p{Lu}) et é minuscule (\p{Ll}), pas
        // « spécial ». Cas discriminant : 10 caractères Lu+Nd+
        // spécial = 3 types -> Good ; si É tombait en spécial
        // (anciennes classes ASCII), il ne resterait que 2 types
        // à 10 caractères -> Fair.
        Cadre.VerifierEgal(PasswordStrength.Good, F("ÉÉÉÉÉÉÉÉ1!"), "10 caractères É(maj)+chiffre+spécial -> Good (É = majuscule, pas spécial)");
        Cadre.VerifierEgal(PasswordStrength.Good, F("ÉÉÉÉÉÉÉÉÉÉÉ1"), "12 caractères É(maj)+chiffre -> Good (VAL-22)");
        Cadre.VerifierEgal(PasswordStrength.Good, F("motdepasseé1"), "12 caractères minuscules+é+chiffre -> Good (VAL-22)");
        Cadre.VerifierEgal(PasswordStrength.Good, F("ÉÉÉÉÉÉÉÉé1"), "10 caractères É(maj)+é(min)+chiffre -> Good (é = minuscule)");
        Cadre.VerifierEgal(PasswordStrength.Weak, F("aaaaaaaaaaaa"), "12 caractères 1 type -> Weak");
    }

    public static void Test_Force_MonotoneAjout()
    {
        var rnd = new Random(59);
        string alphabet = "aA1!éÉ ";
        for (int i = 0; i < 2000; i++)
        {
            string s = string.Concat(Enumerable.Range(0, rnd.Next(0, 16))
                .Select(_ => alphabet[rnd.Next(alphabet.Length)]));
            char ajout = alphabet[rnd.Next(alphabet.Length)];
            Cadre.Verifier(F(s + ajout) >= F(s),
                $"Monotonie (itération {i}, longueur {s.Length}) : F={F(s)} puis F={F(s + ajout)} après ajout (valeur jamais journalisée)");
        }
    }

    public static void Test_Force_AccentsComptesSpeciaux()
    {
        string mdp = "ÉÉÉÉÉÉÉÉÉé1!";
        Cadre.VerifierEgal(PasswordStrength.Strong, F(mdp),
            $"12 caractères accentués (majuscules É, minuscule é, chiffre, spécial) : " +
            $"attendu Strong (4 types), obtenu {F(mdp)} — les classes Unicode comptent É/é comme lettres (valeur jamais journalisée)");
    }

    public static void Test_Force_EmojiComptentDouble()
    {
        string mdp = "aA1!🔒🔒🔒🔒";
        Cadre.VerifierEgal(PasswordStrength.Fair, F(mdp),
            $"8 caractères visibles, 4 types : attendu Fair, obtenu {F(mdp)} " +
            $"— longueur comptée en scalaires Unicode (v57), pas en unités UTF-16 (Length={mdp.Length})");
    }

    public static void Test_Force_EmojiSeuls()
    {
        Cadre.VerifierEgal(PasswordStrength.Weak, F("🔒🔒🔒🔒🔒🔒"),
            "6 emoji (Length=12, 1 seul type) -> Weak");
        Cadre.VerifierEgal(PasswordStrength.Strong, F("Motdepasseé1!"),
            "\"Motdepasseé1!\" (14 caractères, lettres ASCII présentes) -> Strong");
    }
}
