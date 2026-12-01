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
        Cadre.VerifierEgal(PasswordStrength.Fair, F("a1aaaaaaaaaa"), "12 caractères 2 types -> Fair");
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
                $"Monotonie : F(\"{s}\")={F(s)} mais F(\"{s + ajout}\")={F(s + ajout)} (ajouter un caractère ne doit pas affaiblir)");
        }
    }

    public static void Test_Force_AccentsComptesSpeciaux()
    {
        string mdp = "ÉÉÉÉÉÉÉÉÉé1!";
        Cadre.VerifierEgal(PasswordStrength.Strong, F(mdp),
            $"\"{mdp}\" (12 caractères : majuscules É, minuscule é, chiffre, spécial !) : " +
            $"attendu Strong (4 types), obtenu {F(mdp)} — les regex [a-z]/[A-Z] sont ASCII, " +
            "É et é comptent comme « spéciaux », jamais comme lettres");
    }

    public static void Test_Force_EmojiComptentDouble()
    {
        string mdp = "aA1!🔒🔒🔒🔒";
        Cadre.VerifierEgal(PasswordStrength.Fair, F(mdp),
            $"\"{mdp}\" (8 caractères visibles, 4 types) : attendu Fair, obtenu {F(mdp)} " +
            $"— la longueur est comptée en unités UTF-16 (Length={mdp.Length}), chaque emoji compte pour 2");
    }

    public static void Test_Force_EmojiSeuls()
    {
        Cadre.VerifierEgal(PasswordStrength.Weak, F("🔒🔒🔒🔒🔒🔒"),
            "6 emoji (Length=12, 1 seul type) -> Weak");
        Cadre.VerifierEgal(PasswordStrength.Strong, F("Motdepasseé1!"),
            "\"Motdepasseé1!\" (14 caractères, lettres ASCII présentes) -> Strong");
    }
}
