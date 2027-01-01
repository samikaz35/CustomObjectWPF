using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// PasswordRevealCustom.ComputeStrength (audit 2027-01-01) :
/// longueur + variété Unicode, pénalité d'un niveau si patron
/// évident (mot courant, caractère dominant, séquence monotone).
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
        Cadre.VerifierEgal(PasswordStrength.Fair, F("xkqvzbw1"), "8 caractères 2 types -> Fair (frontière exacte)");
        Cadre.VerifierEgal(PasswordStrength.Weak, F("aaaaaaaa"), "8 caractères 1 type -> Weak");
        Cadre.VerifierEgal(PasswordStrength.Fair, F("aA1!xkqvz"), "9 caractères 4 types -> Fair");
        Cadre.VerifierEgal(PasswordStrength.Good, F("aA1!xkqvzb"), "10 caractères 4 types -> Good (frontière exacte)");
        Cadre.VerifierEgal(PasswordStrength.Good, F("aA1!xkqvzbw"), "11 caractères 4 types -> Good (pas encore Strong)");
        Cadre.VerifierEgal(PasswordStrength.Strong, F("aA1!xkqvzbwm"), "12 caractères 4 types -> Strong (frontière exacte)");
        Cadre.VerifierEgal(PasswordStrength.Good, F("aA1xkqvzbwmp"), "12 caractères 3 types -> Good");
        Cadre.VerifierEgal(PasswordStrength.Good, F("a1xkqvzbwmpj"), "12 caractères 2 types -> Good (round 2 VAL-22 : la longueur compense la variété)");
        Cadre.VerifierEgal(PasswordStrength.Fair, F("a1xkqvzbwmp"), "11 caractères 2 types -> Fair (frontière exacte du Bon à 12)");
        // Accents (v57 C21, prouvés round 2 VAL-22) : É compte
        // majuscule (\p{Lu}) et é minuscule (\p{Ll}), pas
        // « spécial ». Cas discriminant : 10 caractères Lu+Nd+
        // spécial = 3 types -> Good ; si É tombait en spécial
        // (anciennes classes ASCII), il ne resterait que 2 types
        // à 10 caractères -> Fair.
        Cadre.VerifierEgal(PasswordStrength.Fair, F("ÉÉÉÉÉÉÉÉ1!"), "10 caractères É dominant+chiffre+spécial -> Good pénalisé Fair (É = majuscule)");
        Cadre.VerifierEgal(PasswordStrength.Fair, F("ÉÉÉÉÉÉÉÉÉÉÉ1"), "12 caractères É dominant+chiffre -> Good pénalisé Fair (audit F09)");
        Cadre.VerifierEgal(PasswordStrength.Good, F("xkqvzbwmpé1j"), "12 caractères minuscules+é+chiffre -> Good (VAL-22)");
        Cadre.VerifierEgal(PasswordStrength.Fair, F("ÉÉÉÉÉÉÉÉé1"), "10 caractères É dominant+é(min)+chiffre -> Good pénalisé Fair");
        Cadre.VerifierEgal(PasswordStrength.Weak, F("aaaaaaaaaaaa"), "12 caractères 1 type -> Weak");
    }

    public static void Test_Force_MonotoneAjout()
    {
        // La pénalité patron évident (audit F09) rend la force
        // non monotone à la marge (ajouter peut créer un patron) :
        // on prouve le bornage et l'absence de crash, plus les
        // pénalités nommées.
        var rnd = new Random(59);
        string alphabet = "aA1!éÉ ";
        for (int i = 0; i < 2000; i++)
        {
            string s = string.Concat(Enumerable.Range(0, rnd.Next(0, 16))
                .Select(_ => alphabet[rnd.Next(alphabet.Length)]));
            PasswordStrength f = F(s);
            Cadre.Verifier(f >= PasswordStrength.Weak && f <= PasswordStrength.Strong,
                $"Force bornée (itération {i})");
        }
        Cadre.VerifierEgal(PasswordStrength.Good, F("Password1!xk"), "Mot courant pénalisé");
        Cadre.VerifierEgal(PasswordStrength.Fair, F("aaaaaaaaaaaa1!"), "Dominant pénalisé (Good -> Fair)");
        Cadre.Verifier(F("abcdefgh1234!A") < PasswordStrength.Strong, "Séquence monotone pénalisée");
    }

    public static void Test_Force_AccentsComptesSpeciaux()
    {
        string mdp = "ÉÉÉÉÉÉÉÉÉé1!";
        Cadre.VerifierEgal(PasswordStrength.Fair, F(mdp),
            $"12 caractères accentués (majuscules É, minuscule é, chiffre, spécial) : " +
            $"attendu Fair (4 types, É dominant plafonné CI 442), obtenu {F(mdp)} — les classes Unicode comptent É/é comme lettres (valeur jamais journalisée)");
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
        Cadre.VerifierEgal(PasswordStrength.Good, F("Motdepasseé1!"),
            "\"Motdepasseé1!\" mot courant -> Strong pénalisé Good (audit F09)");
    }
}
