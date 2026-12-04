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
using System.Windows.Markup;

// Espaces de noms XAML (2026-12-04, demande de Samuel) : les
// contrôles sont utilisables sans aucune déclaration xmlns
// supplémentaire — le namespace CLR est mappé sur l'espace de
// noms de présentation par défaut (déjà déclaré dans chaque
// fichier XAML) : <ButtonCustom /> fonctionne tel quel. Le
// mapping urn:customobjectwpf (préfixe co) reste disponible
// pour qui préfère un préfixe explicite. Aucun nom de type de
// la librairie ne collisionne avec les types WPF de base
// (suffixe Custom partout).
[assembly: XmlnsDefinition(
    "http://schemas.microsoft.com/winfx/2006/xaml/presentation",
    "CustomObjectWPF.Model")]
[assembly: XmlnsDefinition(
    "urn:customobjectwpf",
    "CustomObjectWPF.Model")]
[assembly: XmlnsPrefix("urn:customobjectwpf", "co")]

[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly
)]
