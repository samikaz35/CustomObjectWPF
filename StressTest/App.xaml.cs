using System.Windows;
using CustomObjectWPF.Model;

namespace StressTest;

/// <summary>
/// Harnais de stress CustomObjectWPF : pousse les contrôles à bout
/// (valeurs extrêmes, sécurité, performance, personnalisation,
/// cycle de vie) et journalise ce qui casse. Aucun correctif ici :
/// les constats vont dans RAPPORT-STRESS.md.
///
/// Mode automatique (CI Windows, porte pré-push) : --auto lance tous
/// les scénarios sans confirmation, écrit le journal dans le fichier
/// demandé (--journal=chemin, défaut : stress-journal-auto.txt à côté
/// de l'exécutable) et se ferme avec un code de sortie 0 si aucun
/// constat (Crash/Gel/Anomalie), 1 sinon. --dangereux inclut les
/// scénarios dangereux sans confirmation. Sans --auto, le harnais se
/// comporte exactement comme avant (interactif).
/// </summary>
public partial class App : Application
{
    public static bool ModeAuto { get; private set; }
    public static bool InclureDangereux { get; private set; }
    public static string? CheminJournal { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        foreach (string arg in e.Args)
        {
            if (arg.Equals("--auto", StringComparison.OrdinalIgnoreCase))
                ModeAuto = true;
            else if (arg.Equals("--dangereux", StringComparison.OrdinalIgnoreCase))
                InclureDangereux = true;
            else if (arg.StartsWith("--journal=", StringComparison.OrdinalIgnoreCase))
                CheminJournal = arg["--journal=".Length..];
        }

        ThemeManager.ApplyTheme("Light");
    }
}
