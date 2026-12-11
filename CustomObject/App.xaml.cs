using System.Windows;

namespace Vitrine;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    // v59 : la vitrine est française seulement (décision de Samuel) —
    // les textes sont en dur dans le XAML et le code-behind, plus de
    // table de langue à appliquer au démarrage. La Language fr-FR de
    // la fenêtre est posée dans MainWindow.xaml.
}
