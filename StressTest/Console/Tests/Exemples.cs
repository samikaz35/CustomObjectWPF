namespace StressConsole.Tests;

/// <summary>
/// Tests d'exemple : ils valident le cadre lui-même (vérifications,
/// timeout, fuzzing seedé). Les vrais tests vivent dans les autres
/// fichiers de Tests/ et martèlent la logique extraite de la librairie.
/// </summary>
public static class Exemples
{
    public static void Test_Cadre_VerifierEgal()
    {
        Cadre.VerifierEgal(4, 2 + 2, "2+2");
        Cadre.VerifierPresque(0.3, 0.1 + 0.2, 1e-9, "0.1+0.2");
    }

    public static void Test_Cadre_TimeoutDetecteUnGel()
    {
        // Une boucle qui ne finit jamais doit être détectée comme gel,
        // sans pendre la suite.
        var r = Cadre.ExecuterAvecTimeout(() =>
        {
            long x = 0;
            while (true) { x++; if (x == long.MinValue) break; }
            return x;
        }, timeoutMs: 300);
        Cadre.Verifier(!r.Termine, "La boucle infinie aurait dû être détectée comme gel (Termine=false)");
    }

    public static void Test_Cadre_FuzzReproductible()
    {
        var a = Cadre.FuzzChaines(graine: 42, nombre: 50, longueurMax: 20, alphabet: "abc=").ToList();
        var b = Cadre.FuzzChaines(graine: 42, nombre: 50, longueurMax: 20, alphabet: "abc=").ToList();
        Cadre.VerifierEgal(a.Count, b.Count, "Nombre de chaînes fuzz");
        for (int i = 0; i < a.Count; i++)
            Cadre.VerifierEgal(a[i], b[i], $"Chaîne fuzz #{i} (même graine = même entrée)");
    }
}
