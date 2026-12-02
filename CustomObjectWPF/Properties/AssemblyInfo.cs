// CustomObjectWPF — attributs d'assembly
//
// Infrastructure des templates XAML (v59) : ThemeInfo dit à WPF où
// trouver les dictionnaires de ressources de la librairie.
// - Theme-specific : None (aucun dictionnaire par thème Windows
//   Aero/Luna/... — les thèmes de la librairie sont côté application,
//   voir ThemeManager).
// - Generic : SourceAssembly (le dictionnaire générique est
//   Themes/Generic.xaml, dans cette assembly — c'est lui qui porte
//   les styles par défaut des contrôles convertis en templates XAML).
// Sans cet attribut, WPF ne chargerait pas Generic.xaml et les
// contrôles convertis n'auraient aucun template.

using System.Windows;

[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly
)]
