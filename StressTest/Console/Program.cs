using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace StressConsole;

/// <summary>
/// Runner des tests console : découvre par réflexion les méthodes
/// statiques publiques Test_* des classes statiques de
/// StressConsole.Tests, les exécute une par une, imprime chaque
/// résultat (échec = entrée exacte dans le message) et écrit
/// resultats-console.txt. Code de sortie : 0 si tout passe, 1 sinon.
/// </summary>
public static class Program
{
    public static int Main()
    {
        var methodes = typeof(Program).Assembly.GetTypes()
            .Where(t => t.IsClass && t.IsAbstract && t.IsSealed) // classes statiques
            .Where(t => t.Namespace != null && t.Namespace.StartsWith("StressConsole.Tests"))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.Name.StartsWith("Test_") && m.GetParameters().Length == 0))
            .OrderBy(m => m.DeclaringType!.Name, StringComparer.Ordinal)
            .ThenBy(m => m.Name, StringComparer.Ordinal)
            .ToList();

        var rapport = new StringBuilder();
        void Dire(string ligne)
        {
            Console.WriteLine(ligne);
            rapport.AppendLine(ligne);
        }

        Dire($"=== StressConsole : {methodes.Count} test(s) ===");
        int ok = 0, echecs = 0;
        var swTotal = Stopwatch.StartNew();

        foreach (var m in methodes)
        {
            string nom = $"{m.DeclaringType!.Name}.{m.Name}";
            var sw = Stopwatch.StartNew();
            try
            {
                m.Invoke(null, null);
                sw.Stop();
                ok++;
                Dire($"[OK]    {nom} ({sw.ElapsedMilliseconds} ms)");
            }
            catch (TargetInvocationException tie) when (tie.InnerException is TestEchecException echec)
            {
                sw.Stop();
                echecs++;
                Dire($"[ÉCHEC] {nom} ({sw.ElapsedMilliseconds} ms) : {echec.Message}");
            }
            catch (TargetInvocationException tie)
            {
                sw.Stop();
                echecs++;
                var ex = tie.InnerException ?? tie;
                Dire($"[CRASH] {nom} ({sw.ElapsedMilliseconds} ms) : {ex.GetType().Name} — {ex.Message}");
            }
            catch (Exception ex)
            {
                sw.Stop();
                echecs++;
                Dire($"[CRASH] {nom} ({sw.ElapsedMilliseconds} ms) : {ex.GetType().Name} — {ex.Message}");
            }
        }

        swTotal.Stop();
        Dire($"=== Bilan : {ok} OK, {echecs} échec(s)/crash(s), {swTotal.ElapsedMilliseconds} ms au total ===");

        string chemin = Path.Combine(AppContext.BaseDirectory, "resultats-console.txt");
        File.WriteAllText(chemin, rapport.ToString());
        Console.WriteLine($"Résultats écrits : {chemin}");
        return echecs == 0 ? 0 : 1;
    }
}
