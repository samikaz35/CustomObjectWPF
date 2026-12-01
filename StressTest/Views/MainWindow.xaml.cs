using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using StressTest.Services;
using StressTest.ViewModels;

namespace StressTest.Views;

/// <summary>
/// Fenêtre principale du harnais (vue MVVM) : le code-behind ne garde
/// que ce qui est propre à l'affichage — création du ViewModel,
/// remise de la zone de test au runner, défilement de la liste et du
/// journal, et lancement du mode automatique au chargement. Toute la
/// logique vit dans MainViewModel et les services.
/// </summary>
public partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; }

    public MainWindow()
    {
        InitializeComponent();

        ViewModel = new MainViewModel(App.Journal, new DialogueService());
        ViewModel.AttacherZone(zoneTest);
        DataContext = ViewModel;

        ViewModel.DemandeDefilementScenario += s => listeScenarios.ScrollIntoView(s);
        ViewModel.PropertyChanged += SurProprieteChangee;

        Loaded += async (_, _) => await ViewModel.LancerModeAutoSiDemandeAsync();
    }

    private void SurProprieteChangee(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.JournalTexte))
            DefilerJournal();
    }

    private void DefilerJournal()
    {
        var scroll = TrouverScrollViewer(journal);
        scroll?.ScrollToEnd();
    }

    private static ScrollViewer? TrouverScrollViewer(DependencyObject racine)
    {
        if (racine is ScrollViewer sv) return sv;
        int n = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < n; i++)
        {
            var trouve = TrouverScrollViewer(VisualTreeHelper.GetChild(racine, i));
            if (trouve != null) return trouve;
        }
        return null;
    }
}
