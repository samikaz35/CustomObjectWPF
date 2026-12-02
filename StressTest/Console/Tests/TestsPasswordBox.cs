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
}
