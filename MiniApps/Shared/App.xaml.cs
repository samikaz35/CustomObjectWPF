using System.Windows;
using CustomObjectWPF.Model;

namespace MiniApp
{
    /// <summary>
    /// Démarrage des mini-apps fumée : thème Dark appliqué avant
    /// l'ouverture de la fenêtre (prouve ThemeManager sur le
    /// runtime visé), puis fenêtre créée en code (pas de
    /// StartupUri, voir App.xaml). C# 7.3 : ce fichier compile
    /// tel quel en net472, netcoreapp3.1-windows et net6/8/10.
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ThemeManager.ApplyTheme("Dark");
            MainWindow fenetre = new MainWindow();
            fenetre.Show();
        }
    }
}
