using System.Windows;
using System.Windows.Controls;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// DSG-01 — Designer : aucun contrôle à taille zéro au dépôt
// (2026-12-04, demande de Samuel : un contrôle glissé-déposé de la
// boîte à outils Visual Studio ne doit arriver ni vide ni à
// taille zéro, comme les contrôles WPF natifs).
//
// Chaque contrôle est instancié tel quel (aucune taille posée),
// ajouté à la zone, puis mesuré à 800x600 : DesiredSize doit
// être strictement positive dans les deux dimensions. Les
// minimums viennent des setters MinWidth/MinHeight des styles
// par défaut et des SetCurrentValue des constructeurs (RA5.7) ;
// l'assembly design-time pose en plus Width/Height explicites
// au dépôt (hors harnais : c'est Visual Studio qui l'appelle).
// =====================================================================
public sealed class DsgTaillesDepot : ScenarioBase
{
    public override string Id => "DSG-01";
    public override string Groupe => "Designer";
    public override string Titre => "Tailles au dépôt : aucun contrôle à taille zéro";
    public override string Controle => "Tous (31 contrôles)";
    public override string Description =>
        "Chaque contrôle instancié sans taille posée mesure une DesiredSize strictement positive (800x600) ; " +
        "Button/CheckBox/RadioButton/Card portent leur contenu par défaut.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        (string Nom, Func<FrameworkElement> Fabriquer)[] controles =
        {
            ("AutoCompleteBoxCustom", () => new AutoCompleteBoxCustom()),
            ("ButtonCustom", () => new ButtonCustom()),
            ("CardCustom", () => new CardCustom()),
            ("CheckBoxCustom", () => new CheckBoxCustom()),
            ("CircularProgressBarCustom", () => new CircularProgressBarCustom()),
            ("ColorPickerCustom", () => new ColorPickerCustom()),
            ("ComboBoxCustom", () => new ComboBoxCustom()),
            ("DatePickerCustom", () => new DatePickerCustom()),
            ("DividerCustom", () => new DividerCustom()),
            ("ExpanderCustom", () => new ExpanderCustom()),
            ("FilePickerCustom", () => new FilePickerCustom()),
            ("ListBoxCustom", () => new ListBoxCustom()),
            ("NumericUpDownCustom", () => new NumericUpDownCustom()),
            ("PaginationCustom", () => new PaginationCustom()),
            ("PasswordBoxCustom", () => new PasswordBoxCustom()),
            ("PasswordRevealCustom", () => new PasswordRevealCustom()),
            ("ProgressBarCustom", () => new ProgressBarCustom()),
            ("RadioButtonCustom", () => new RadioButtonCustom()),
            ("RangeSliderCustom", () => new RangeSliderCustom()),
            ("RatingCustom", () => new RatingCustom()),
            ("RichTextBoxCustom", () => new RichTextBoxCustom()),
            ("ScrollViewerCustom", () => new ScrollViewerCustom()),
            ("SearchBoxCustom", () => new SearchBoxCustom()),
            ("SegmentedControlCustom", () => new SegmentedControlCustom()),
            ("SliderCustom", () => new SliderCustom()),
            ("TabControlCustom", () => new TabControlCustom()),
            ("TagBoxCustom", () => new TagBoxCustom()),
            ("TextBoxCustom", () => new TextBoxCustom()),
            ("TimePickerCustom", () => new TimePickerCustom()),
            ("ToastCustom", () => new ToastCustom()),
            ("ToggleSwitchCustom", () => new ToggleSwitchCustom()),
        };

        var fautes = new List<string>();
        foreach ((string nom, Func<FrameworkElement> fabriquer) in controles)
        {
            FrameworkElement controle = fabriquer();
            ctx.Zone.Children.Add(controle);
            await ctx.PomperAsync();
            controle.Measure(new Size(800, 600));
            Size desiree = controle.DesiredSize;
            ctx.Journal($"{nom} : DesiredSize {desiree.Width:0}x{desiree.Height:0}");
            if (desiree.Width <= 0 || desiree.Height <= 0)
                fautes.Add($"{nom} mesure {desiree.Width:0}x{desiree.Height:0} (zéro interdit au dépôt)");
            ctx.Zone.Children.Remove(controle);
        }

        // Contenus par défaut (setters de style, écrasables par le
        // consommateur qui pose son propre Content). Correctif
        // 2026-12-04 : le style de thème ne s'applique qu'une fois
        // l'élément connecté à l'arbre (comme au dépôt dans le
        // designer VS) — lire Content sur une instance jamais
        // ajoutée rend null à tort. On connecte, on pompe, on lit.
        async Task<object?> ContenuConnecte(FrameworkElement controle)
        {
            ctx.Zone.Children.Add(controle);
            await ctx.PomperAsync();
            object? contenu = (controle as ContentControl)?.Content;
            ctx.Zone.Children.Remove(controle);
            return contenu;
        }
        ctx.VerifierEgal<object?>("Button", await ContenuConnecte(new ButtonCustom()), "ButtonCustom Content par défaut");
        ctx.VerifierEgal<object?>("CheckBox", await ContenuConnecte(new CheckBoxCustom()), "CheckBoxCustom Content par défaut");
        ctx.VerifierEgal<object?>("RadioButton", await ContenuConnecte(new RadioButtonCustom()), "RadioButtonCustom Content par défaut");
        ctx.VerifierEgal<object?>("Card", await ContenuConnecte(new CardCustom()), "CardCustom Content par défaut");

        // Le consommateur écrase le défaut en posant son contenu.
        var bouton = new ButtonCustom { Content = "Personnalisé" };
        ctx.VerifierEgal<object?>("Personnalisé", bouton.Content, "ButtonCustom Content consommateur");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
