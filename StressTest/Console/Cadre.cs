using System.Diagnostics;

namespace StressConsole;

/// <summary>Échec de test : le message porte l'entrée exacte qui a cassé.</summary>
public sealed class TestEchecException : Exception
{
    public TestEchecException(string message) : base(message) { }
}

/// <summary>
/// Cadre minimal des tests console : vérifications, égalités,
/// exécution avec timeout (détection des gels sans pendre la suite),
/// fuzzing seedé. Un test = une méthode statique publique nommée
/// Test_* dans une classe statique du namespace StressConsole.Tests.
/// </summary>
public static class Cadre
{
    /// <summary>Échoue si la condition est fausse.</summary>
    public static void Verifier(bool condition, string message)
    {
        if (!condition) throw new TestEchecException(message);
    }

    /// <summary>Échoue si attendu != obtenu (message avec les deux valeurs).</summary>
    public static void VerifierEgal<T>(T attendu, T obtenu, string quoi)
    {
        if (!EqualityComparer<T>.Default.Equals(attendu, obtenu))
            throw new TestEchecException($"{quoi} : attendu [{attendu}], obtenu [{obtenu}]");
    }

    /// <summary>Échoue si |attendu - obtenu| dépasse la tolérance (NaN échoue sauf si attendu est NaN).</summary>
    public static void VerifierPresque(double attendu, double obtenu, double tolerance, string quoi)
    {
        bool ok = double.IsNaN(attendu)
            ? double.IsNaN(obtenu)
            : !double.IsNaN(obtenu) && Math.Abs(attendu - obtenu) <= tolerance;
        if (!ok)
            throw new TestEchecException($"{quoi} : attendu [{attendu}] ±{tolerance}, obtenu [{obtenu}]");
    }

    /// <summary>Résultat d'une exécution bornée dans le temps.</summary>
    public sealed record ResultatTimeout(bool Termine, object? Valeur, long DureeMs, Exception? Erreur);

    /// <summary>
    /// Exécute f sur un thread du pool et attend au plus timeoutMs.
    /// Sert à prouver un gel (regex catastrophique, boucle) sans
    /// pendre la suite : Termine=false est le constat.
    /// </summary>
    public static ResultatTimeout ExecuterAvecTimeout(Func<object?> f, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        object? valeur = null;
        Exception? erreur = null;
        var tache = Task.Run(() =>
        {
            try { valeur = f(); }
            catch (Exception ex) { erreur = ex; }
        });
        bool termine = tache.Wait(timeoutMs);
        sw.Stop();
        return new ResultatTimeout(termine, valeur, sw.ElapsedMilliseconds, erreur);
    }

    /// <summary>Chronomètre f et retourne (valeur, durée ms).</summary>
    public static (T Valeur, long DureeMs) Chronometrer<T>(Func<T> f)
    {
        var sw = Stopwatch.StartNew();
        T v = f();
        sw.Stop();
        return (v, sw.ElapsedMilliseconds);
    }

    /// <summary>
    /// Fuzzing : génère n chaînes aléatoires seedées à partir d'un
    /// alphabet (reproductible : même graine = mêmes entrées).
    /// </summary>
    public static IEnumerable<string> FuzzChaines(int graine, int nombre, int longueurMax, string alphabet)
    {
        var rnd = new Random(graine);
        for (int i = 0; i < nombre; i++)
        {
            int len = rnd.Next(0, longueurMax + 1);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rnd.Next(alphabet.Length)];
            yield return new string(chars);
        }
    }

    /// <summary>Fuzzing numérique : doubles seedés incluant NaN, infinis et extrêmes.</summary>
    public static IEnumerable<double> FuzzDoubles(int graine, int nombre)
    {
        var rnd = new Random(graine);
        double[] specials =
        {
            double.NaN, double.PositiveInfinity, double.NegativeInfinity,
            0.0, -0.0, double.MaxValue, double.MinValue, double.Epsilon,
            -1.0, 1.0, 0.5, -0.5
        };
        for (int i = 0; i < nombre; i++)
        {
            yield return rnd.Next(4) switch
            {
                0 => specials[rnd.Next(specials.Length)],
                1 => (rnd.NextDouble() - 0.5) * 2e6,
                2 => (rnd.NextDouble() - 0.5) * 2,
                _ => rnd.Next(-100000, 100001)
            };
        }
    }
}
