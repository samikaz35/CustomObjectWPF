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
//
// Ce que ça ne fait PAS : Visual Studio n'ajoute aucune
// déclaration xmlns de librairie quand on crée une nouvelle
// Window — le gabarit ne pose que les xmlns WPF standard
// (présentation, x, d, mc, local). C'est normal et suffisant :
// sans préfixe, <ButtonCustom /> se résout par le mapping
// présentation ci-dessous, mais seulement si le projet
// référence la librairie (référence de projet buildée ou
// package NuGet installé) ; sans référence, ni la forme sans
// préfixe ni co: ne se résolvent. Pour co:, la déclaration
// xmlns:co="urn:customobjectwpf" s'écrit à la main (ou est
// posée par un dépôt depuis la boîte à outils).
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
