using System.Windows;
using CustomObjectWPF.Model;

namespace StressTest;

/// <summary>
/// Harnais de stress CustomObjectWPF : pousse les contrôles à bout
/// (valeurs extrêmes, sécurité, performance, personnalisation,
/// cycle de vie) et journalise ce qui casse. Aucun correctif ici :
/// les constats vont dans RAPPORT-STRESS.md.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.ApplyTheme("Light");
    }
}
