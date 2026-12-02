using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// PasswordBoxCustom (v58, W14) : coercition MaxLength et
/// dépassement (précédent WPF : le code laisse passer, la frappe
/// est contrainte). La synchronisation d'affichage elle-même
/// (champ interne) est couverte par le scénario Windows StressTest.
/// </summary>
public static class TestsPasswordBox
{
    public static void Test_PasswordBox_CoerceMaxLength()
    {
        Cadre.VerifierEgal(0, PasswordBoxExtrait.CoerceMaxLength(-3), "MaxLength -3 -> 0 (illimité, pas d'exception native)");
        Cadre.VerifierEgal(0, PasswordBoxExtrait.CoerceMaxLength(0), "MaxLength 0 = illimité");
        Cadre.VerifierEgal(8, PasswordBoxExtrait.CoerceMaxLength(8), "MaxLength 8 respecté");
        Cadre.VerifierEgal(int.MaxValue, PasswordBoxExtrait.CoerceMaxLength(int.MaxValue), "MaxLength MaxValue respecté");
    }

    public static void Test_PasswordBox_DepasseMaxLength()
    {
        Cadre.Verifier(PasswordBoxExtrait.DepasseMaxLength("abc", 2), "3 caractères, MaxLength 2 -> dépasse (pose code conservée, limite levée temporairement)");
        Cadre.Verifier(!PasswordBoxExtrait.DepasseMaxLength("ab", 2), "2 caractères, MaxLength 2 -> ne dépasse pas");
        Cadre.Verifier(!PasswordBoxExtrait.DepasseMaxLength("abc", 0), "MaxLength 0 = illimité -> ne dépasse jamais");
        Cadre.Verifier(!PasswordBoxExtrait.DepasseMaxLength(null, 2), "Password null -> ne dépasse pas");
        Cadre.Verifier(!PasswordBoxExtrait.DepasseMaxLength("", 2), "Password vide -> ne dépasse pas");
        Cadre.Verifier(PasswordBoxExtrait.DepasseMaxLength(new string('x', 20), 8), "20 caractères, MaxLength 8 -> dépasse (cas W14)");
        Cadre.Verifier(!PasswordBoxExtrait.DepasseMaxLength("abc", -5),
            "MaxLength négatif brut (avant coercition) -> traité comme illimité par la garde > 0");
    }

    public static void Test_PasswordBox_DepasseMaxLengthLongueur()
    {
        // v59 (lot 3) : même verdict à partir de la seule
        // longueur (chemin SecureString, aucune chaîne créée).
        Cadre.Verifier(PasswordBoxExtrait.DepasseMaxLengthLongueur(3, 2), "Longueur 3, MaxLength 2 -> dépasse");
        Cadre.Verifier(!PasswordBoxExtrait.DepasseMaxLengthLongueur(2, 2), "Longueur 2, MaxLength 2 -> ne dépasse pas");
        Cadre.Verifier(!PasswordBoxExtrait.DepasseMaxLengthLongueur(100, 0), "MaxLength 0 = illimité -> ne dépasse jamais");
        Cadre.Verifier(!PasswordBoxExtrait.DepasseMaxLengthLongueur(0, 2), "Longueur 0 -> ne dépasse pas");
        Cadre.Verifier(!PasswordBoxExtrait.DepasseMaxLengthLongueur(3, -5), "MaxLength négatif brut -> illimité (garde > 0)");

        // Équivalence avec la version chaîne sur un balayage.
        for (int longueur = 0; longueur <= 24; longueur++)
        {
            foreach (int max in new[] { -1, 0, 1, 4, 8, 24, 100 })
            {
                bool parChaine = PasswordBoxExtrait.DepasseMaxLength(new string('x', longueur), max);
                bool parLongueur = PasswordBoxExtrait.DepasseMaxLengthLongueur(longueur, max);
                Cadre.Verifier(parChaine == parLongueur,
                    $"Équivalence longueur {longueur}/MaxLength {max} : chaîne={parChaine}, longueur={parLongueur}");
            }
        }
    }
}
