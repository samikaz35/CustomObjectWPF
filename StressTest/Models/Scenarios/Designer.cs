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
// être strictement positive dans les deux dimensions. Depuis
// le round 5 (VIE-15), les styles ne posent plus de
// MinWidth/MinHeight (ils écrasaient un Width/Height
// explicite du consommateur) : la taille intrinsèque vient
// du template et des SetCurrentValue des constructeurs
// (RA5.7) ; l'assembly design-time pose en plus Width/Height
// explicites au dépôt (hors harnais : c'est Visual Studio
// qui l'appelle).
// =====================================================================
public sealed class DsgTaillesDepot : ScenarioBase
{
    public override string Id => "DSG-01";
    public override string Groupe => "Designer";
    public override string Titre => "Tailles au dépôt : aucun contrôle à taille zéro";
    public override string Controle => "Tous (31 contrôles)";
    public override string Description =>
        "Chaque contrôle instancié sans taille posée mesure une DesiredSize strictement positive (800x600) ; " +
        "CheckBox/RadioButton portent leur contenu par défaut de style ; Button et Card arrivent vides au runtime " +
        "(parité natif / C6 — le contenu d'exemple est posé par l'initializer design-time au dépôt VS).";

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
            // ScrollViewer et Toast : taille intrinsèque 0
            // légitime à vide (viewer sans contenu ; toast
            // fermé = aucune place, contrat VIE-14). Au dépôt
            // VS, l'assembly Design pose les tailles explicites
            // DefaultSize (MetadataStore : ScrollViewer 300x200,
            // Toast 320x80) — on simule le dépôt en posant ces
            // tailles, puis on exige que la mesure les honore
            // (jamais un dépôt 0x0 invisible). Les 29 autres
            // contrôles doivent mesurer > 0 intrinsèquement.
            if (nom == "ScrollViewerCustom") { controle.Width = 300; controle.Height = 200; }
            if (nom == "ToastCustom") { controle.Width = 320; controle.Height = 80; }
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
        // Button : contrat round 5 (DSG-01) — le setter de
        // style Content="Button" a été retiré (audit équipe 3 :
        // c'est le designer qui pose le contenu). Au runtime,
        // un ButtonCustom neuf a un Content vide, comme le
        // Button natif ; au dépôt VS, l'initializer design-time
        // pose le contenu d'exemple + Width/Height explicites
        // (non testable ici : Visual Studio appelle
        // l'initializer, pas le harnais).
        object? contenuBouton = await ContenuConnecte(new ButtonCustom());
        ctx.Verifier(contenuBouton == null || contenuBouton is string { Length: 0 },
            $"ButtonCustom Content par défaut : attendu vide (contrat design-time), obtenu [{contenuBouton}]");
        ctx.VerifierEgal<object?>("CheckBox", await ContenuConnecte(new CheckBoxCustom()), "CheckBoxCustom Content par défaut");
        ctx.VerifierEgal<object?>("RadioButton", await ContenuConnecte(new RadioButtonCustom()), "RadioButtonCustom Content par défaut");
        // Card : même contrat que Button (C6, audit 2026-12-05) —
        // le Setter Content du style a été retiré (CardCustom.xaml) :
        // vide au runtime ; au dépôt VS, CustomObjectInitializer
        // pose Title="Titre" et Content="Contenu de la carte"
        // (non testable ici, Visual Studio appelle l'initializer).
        object? contenuCarte = await ContenuConnecte(new CardCustom());
        ctx.Verifier(contenuCarte == null || contenuCarte is string { Length: 0 },
            $"CardCustom Content par défaut : attendu vide (contrat design-time C6), obtenu [{contenuCarte}]");
        var carte = new CardCustom { Content = "Personnalisé" };
        ctx.VerifierEgal<object?>("Personnalisé", carte.Content, "CardCustom Content consommateur");

        // Le consommateur écrase le défaut en posant son contenu.
        var bouton = new ButtonCustom { Content = "Personnalisé" };
        ctx.VerifierEgal<object?>("Personnalisé", bouton.Content, "ButtonCustom Content consommateur");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
