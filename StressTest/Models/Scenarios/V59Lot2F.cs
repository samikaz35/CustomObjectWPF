using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — Lot 2, intégration (harmonisation ContentTemplate).
//
// Le correctif Card (TPL-06) a fermé le trou « ContentTemplate non
// transmis » sur CardCustom. L'intégration du lot 2 harmonise le
// même contrat (RA5.8) sur les présentateurs convertis qui liaient
// Content explicitement : CheckBoxCustom, RadioButtonCustom et le
// présentateur de contenu d'ExpanderCustom transmettent maintenant
// ContentTemplate, ContentTemplateSelector et ContentStringFormat
// par TemplateBinding. ButtonCustom passe par le mécanisme
// ContentSource automatique du ContentPresenter (aucune liaison
// explicite) : TPL-07 prouve que son ContentTemplate s'applique
// aussi. Le présentateur d'en-tête d'Expander reste sur Header
// seul : ExpanderCustom n'a pas de HeaderTemplate (décision
// séparée, aucun ajout d'API dans ce lot).
//
// TPL-07 prouve aussi les coercitions BoxSize/BoxSpacing de
// RadioButtonCustom alignées sur CheckBoxCustom (sécurité §2.8).
//
// Le harnais ne s'exécute que sous Windows : ce scénario est prouvé
// ici par compilation + relecture ; le run de Samuel est la preuve
// d'exécution.
// =====================================================================

// =====================================================================
// TPL-07 — ContentTemplate harmonisé + coercitions Radio
// =====================================================================
public sealed class Tpl07ContentTemplateHarmonise : ScenarioBase
{
    public override string Id => "TPL-07";
    public override string Groupe => "Templates XAML";
    public override string Titre => "ContentTemplate transmis (CheckBox/Radio/Expander/Button/ToggleSwitch) + coercitions Radio";
    public override string Controle => "CheckBoxCustom, RadioButtonCustom, ExpanderCustom, ButtonCustom, ToggleSwitchCustom";
    public override string Description =>
        "Harmonisation lot 2 v59 : les présentateurs de CheckBox, Radio et du contenu d'Expander " +
        "transmettent ContentTemplate/Selector/StringFormat (TemplateBinding, comme Card TPL-06) ; " +
        "Button applique son ContentTemplate via ContentSource automatique. Preuves : liaisons " +
        "TemplateBinding (structure), objet + template rendu par le template sur chaque contrôle, " +
        "StringFormat appliqué, parité sans template. Radio : BoxSize/BoxSpacing NaN/Infini -> " +
        "défauts (16/5), négatifs -> 0.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        DataTemplate templateFilm = TemplateFilm();

        // =============================================================
        // 1) CheckBox : structure + rendu par template + parité.
        // =============================================================
        var check = new CheckBoxCustom { Content = new FilmLot2F { Titre = "Dune", Annee = 2021 } };
        panneau.Children.Add(check);
        await ctx.PomperAsync();
        check.UpdateLayout();

        ContentPresenter? presCheck = PresentateurDe(check);
        ctx.Verifier(presCheck != null, "CheckBox : ContentPresenter introuvable");
        VerifierTemplateBinding(ctx, presCheck!, ContentPresenter.ContentTemplateProperty, "CheckBox ContentTemplate");
        VerifierTemplateBinding(ctx, presCheck!, ContentPresenter.ContentTemplateSelectorProperty, "CheckBox ContentTemplateSelector");
        VerifierTemplateBinding(ctx, presCheck!, ContentPresenter.ContentStringFormatProperty, "CheckBox ContentStringFormat");
        ctx.Verifier(!Textes(check).Contains("TEMPLATE-FILM"), "CheckBox sans template : marqueur présent à tort");

        check.ContentTemplate = templateFilm;
        await ctx.PomperAsync();
        check.UpdateLayout();
        ctx.Verifier(ReferenceEquals(templateFilm, presCheck!.ContentTemplate), "CheckBox : ContentTemplate non transmis");
        ctx.Verifier(Textes(check).Contains("TEMPLATE-FILM") && Textes(check).Contains("Dune"),
            "CheckBox avec ContentTemplate : rendu par le template absent");
        ctx.Journal("CheckBox : ContentTemplate transmis et appliqué");

        // BorderHover (audit round 5) : le setter du trigger
        // IsMouseOver lie BorderHover en AncestorType — le
        // Binding simple en TemplatedParent dans un Setter de
        // trigger est le motif qui a échoué sur Slider (TPL-02,
        // rounds 3-4) ; IsMouseOver n'est pas forçable sans
        // souris réelle, preuve structurelle de la liaison.
        VerifierLiaisonBorderHover(ctx, check, "CheckBox");

        // =============================================================
        // 2) Radio : structure + StringFormat + coercitions.
        // =============================================================
        var radio = new RadioButtonCustom { Content = 42, ContentStringFormat = "{0:0000}" };
        panneau.Children.Add(radio);
        await ctx.PomperAsync();
        radio.UpdateLayout();

        ContentPresenter? presRadio = PresentateurDe(radio);
        ctx.Verifier(presRadio != null, "Radio : ContentPresenter introuvable");
        VerifierTemplateBinding(ctx, presRadio!, ContentPresenter.ContentTemplateProperty, "Radio ContentTemplate");
        VerifierTemplateBinding(ctx, presRadio!, ContentPresenter.ContentStringFormatProperty, "Radio ContentStringFormat");
        // La preuve sentinelle pose un ContentTemplate vide :
        // OnContentTemplateChanged du présentateur pose alors
        // Template = null (source WPF ContentPresenter.cs),
        // l'arbre visuel est effacé et reconstruit à la mesure
        // suivante seulement. Sans passe de layout, la lecture
        // fonctionnelle voit un présentateur vide (textes [],
        // constat round 4) alors que le TemplateBinding
        // transmet (BAML identique à CheckBox, prouvé). On
        // laisse donc le présentateur re-choisir son template
        // par défaut avant de lire les textes.
        await ctx.PomperAsync();
        radio.UpdateLayout();
        ctx.Journal($"Radio : présentateur Content={presRadio!.Content}, enfants visuels={System.Windows.Media.VisualTreeHelper.GetChildrenCount(presRadio)}");
        ctx.Verifier(Textes(radio).Contains("0042"),
            $"Radio : StringFormat non appliqué, textes [{string.Join(" | ", Textes(radio))}]");
        ctx.Journal("Radio : ContentStringFormat transmis et appliqué (42 -> 0042)");
        VerifierLiaisonBorderHover(ctx, radio, "Radio");

        radio.BoxSize = double.NaN;
        ctx.VerifierEgal(16.0, radio.BoxSize, "Radio BoxSize NaN -> défaut");
        radio.BoxSize = double.PositiveInfinity;
        ctx.VerifierEgal(16.0, radio.BoxSize, "Radio BoxSize +Infini -> défaut");
        radio.BoxSize = -4;
        ctx.VerifierEgal(0.0, radio.BoxSize, "Radio BoxSize négatif -> 0");
        radio.BoxSpacing = double.NaN;
        ctx.VerifierEgal(5.0, radio.BoxSpacing, "Radio BoxSpacing NaN -> défaut");
        radio.BoxSpacing = -2;
        ctx.VerifierEgal(0.0, radio.BoxSpacing, "Radio BoxSpacing négatif -> 0");
        radio.BoxSize = 20;
        ctx.VerifierEgal(20.0, radio.BoxSize, "Radio BoxSize légitime inchangé");
        ctx.Journal("Radio : coercitions BoxSize/BoxSpacing alignées sur CheckBox");

        // =============================================================
        // 3) Expander : contenu déplié rendu par template.
        // =============================================================
        var expander = new ExpanderCustom
        {
            Header = "Détails",
            IsExpanded = true,
            Content = new FilmLot2F { Titre = "Arrival", Annee = 2016 },
            ContentTemplate = templateFilm,
        };
        panneau.Children.Add(expander);
        await ctx.PomperAsync();
        expander.UpdateLayout();

        ContentPresenter? presExp = PresentateurDe(expander);
        ctx.Verifier(presExp != null, "Expander : ContentPresenter de contenu introuvable");
        VerifierTemplateBinding(ctx, presExp!, ContentPresenter.ContentTemplateProperty, "Expander ContentTemplate");
        VerifierTemplateBinding(ctx, presExp!, ContentPresenter.ContentTemplateSelectorProperty, "Expander ContentTemplateSelector");
        // Même piège que Radio (audit round 5) : la sentinelle
        // ContentTemplate pose Template=null sur le présentateur ;
        // sans passe de layout, l'arbre visuel est encore effacé
        // et la lecture fonctionnelle verrait un présentateur vide.
        await ctx.PomperAsync();
        expander.UpdateLayout();
        ctx.Verifier(Textes(expander).Contains("TEMPLATE-FILM") && Textes(expander).Contains("Arrival"),
            "Expander avec ContentTemplate : rendu par le template absent");
        ctx.Journal("Expander : ContentTemplate du contenu transmis et appliqué");

        // =============================================================
        // 4) Button : ContentSource automatique (aucune liaison
        //    explicite) — le ContentTemplate doit s'appliquer.
        // =============================================================
        var bouton = new ButtonCustom
        {
            Content = new FilmLot2F { Titre = "Sicario", Annee = 2015 },
            ContentTemplate = templateFilm,
        };
        panneau.Children.Add(bouton);
        await ctx.PomperAsync();
        bouton.UpdateLayout();
        ctx.Verifier(Textes(bouton).Contains("TEMPLATE-FILM") && Textes(bouton).Contains("Sicario"),
            "Button : ContentTemplate non appliqué (ContentSource automatique)");
        ctx.Journal("Button : ContentTemplate appliqué via ContentSource automatique");

        // =============================================================
        // 5) ToggleSwitch : présentateur piloté en code (On/OffContent)
        //    — ContentTemplate/StringFormat transmis par TemplateBinding
        //    (audit round 5 : le présentateur ne liait rien, un
        //    ContentTemplate consommateur restait sans effet).
        // =============================================================
        var bascule = new ToggleSwitchCustom
        {
            Content = new FilmLot2F { Titre = "Tenet", Annee = 2020 },
            ContentTemplate = templateFilm,
        };
        panneau.Children.Add(bascule);
        await ctx.PomperAsync();
        bascule.UpdateLayout();
        ctx.Verifier(Textes(bascule).Contains("TEMPLATE-FILM") && Textes(bascule).Contains("Tenet"),
            "ToggleSwitch : ContentTemplate non appliqué au présentateur piloté en code");
        bascule.ContentTemplate = null;
        bascule.Content = 42;
        bascule.ContentStringFormat = "{0:0000}";
        await ctx.PomperAsync();
        bascule.UpdateLayout();
        ctx.Verifier(Textes(bascule).Contains("0042"),
            $"ToggleSwitch : StringFormat non appliqué, textes [{string.Join(" | ", Textes(bascule))}]");
        ctx.Journal("ToggleSwitch : ContentTemplate et StringFormat transmis au présentateur");
    }

    // Présentateur de contenu du contrôle (TemplatedParent = le contrôle).
    private static ContentPresenter? PresentateurDe(FrameworkElement controle)
        => ValAide.TrouverTous<ContentPresenter>(controle)
            .FirstOrDefault(p => ReferenceEquals(p.TemplatedParent, controle)
                                 && p.Name == "PART_ContentPresenter");

    private static List<string> Textes(FrameworkElement controle)
        => ValAide.TrouverTous<TextBlock>(controle).Select(tb => tb.Text).ToList();

    // Preuve qu'une propriété du présentateur est liée au parent de
    // template. ReadLocalValue ne suffit pas : sur un ContentPresenter
    // de template compilé (BAML), la liaison n'apparaît pas comme
    // valeur locale (constaté au journal 2026-12-04 : UnsetValue
    // alors que le XAML pose bien {TemplateBinding ...}). On accepte
    // donc, par ordre : une expression de liaison retrouvée
    // (BindingExpressionBase — forme BAML du TemplateBinding — ou
    // TemplateBindingExpression), sinon la transmission effective
    // prouvée par une valeur sentinelle posée sur le parent.
    private static void VerifierTemplateBinding(ContexteScenario ctx, ContentPresenter presentateur, DependencyProperty propriete, string nom)
    {
        object? valeurLocale = presentateur.ReadLocalValue(propriete);
        bool expression = valeurLocale is TemplateBindingExpression
            || BindingOperations.GetBindingExpressionBase(presentateur, propriete) != null;
        if (!expression && presentateur.TemplatedParent is ContentControl parent)
        {
            // Correspondance des DP (constat round 2, TPL-06/07) :
            // Content/ContentTemplate/ContentTemplateSelector du
            // présentateur sont des AddOwner des DP ContentControl —
            // poser la DP du présentateur sur le parent pose la
            // même DP. ContentStringFormat, lui, est un Register
            // SÉPARÉ sur ContentPresenter (source WPF
            // ContentPresenter.cs) : poser
            // ContentPresenter.ContentStringFormatProperty sur le
            // parent pose une autre DP, que le TemplateBinding
            // (lié à ContentControl.ContentStringFormatProperty)
            // ne transmet jamais — la sentinelle échouait alors
            // que le TemplateBinding XAML transmet (preuve
            // fonctionnelle 42 -> 0042 du scénario). On pose donc
            // la DP du parent portant le même nom quand elle
            // existe.
            // Résolution par DependencyProperty.FromName (round 3,
            // TPL-06/07) : FromName parcourt la hiérarchie du type
            // comme le fait TemplateBinding lui-même. Le GetField
            // du round 2 rendait null pour ContentStringFormat :
            // sans BindingFlags.FlattenHierarchy, GetField ne voit
            // pas les champs statiques publics hérités (prouvé par
            // test de réflexion) — la sentinelle était posée sur
            // la DP du présentateur, que le TemplateBinding
            // (source ContentControl, prouvé au BAML : attr
            // propriétaire ContentControl) n'écoute pas.
            // Résolution de la DP parente par réflexion avec
            // FlattenHierarchy (DependencyProperty.FromName
            // n'existe pas en public) : le champ statique
            // hérité ContentStringFormatProperty de
            // ContentControl est trouvé depuis le type dérivé.
            var champParent = parent.GetType().GetField(propriete.Name + "Property",
                System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Static
                | System.Reflection.BindingFlags.FlattenHierarchy);
            DependencyProperty proprieteParent =
                champParent?.GetValue(null) as DependencyProperty ?? propriete;
            object? ancien = parent.GetValue(proprieteParent);
            object sentinelle = propriete.Name switch
            {
                "Content" => "__sentinelle_tpl__",
                "ContentTemplate" => new DataTemplate(),
                "ContentTemplateSelector" => new DataTemplateSelector(),
                "ContentStringFormat" => "{0:__tpl__}",
                _ => ancien!,
            };
            if (!ReferenceEquals(sentinelle, ancien))
            {
                parent.SetValue(proprieteParent, sentinelle);
                expression = Equals(presentateur.GetValue(propriete), sentinelle);
                parent.SetValue(proprieteParent, ancien);
            }
        }
        ctx.Verifier(expression,
            $"{nom} du présentateur n'est pas lié au parent de template (ni expression, ni transmission sentinelle)");
    }

    // Setter BorderBrush du trigger IsMouseOver : Binding
    // BorderHover en AncestorType (audit round 5).
    private static void VerifierLiaisonBorderHover(ContexteScenario ctx, FrameworkElement controle, string nom)
    {
        bool ok = false;
        if (controle is Control c && c.Template != null)
        {
            foreach (Trigger tr in c.Template.Triggers.OfType<Trigger>())
            {
                if (tr.Property != UIElement.IsMouseOverProperty) continue;
                foreach (Setter s in tr.Setters.OfType<Setter>())
                {
                    if (s.Property == Control.BorderBrushProperty
                        && s.Value is Binding b
                        && b.Path?.Path == "BorderHover"
                        && b.RelativeSource?.AncestorType == controle.GetType())
                        ok = true;
                }
            }
        }
        ctx.Verifier(ok, $"{nom} : liaison BorderHover (AncestorType) absente du trigger IsMouseOver");
    }

    private static DataTemplate TemplateFilm()
    {
        var panneau = new FrameworkElementFactory(typeof(StackPanel));

        var marqueur = new FrameworkElementFactory(typeof(TextBlock));
        marqueur.SetValue(TextBlock.TextProperty, "TEMPLATE-FILM");
        panneau.AppendChild(marqueur);

        var titre = new FrameworkElementFactory(typeof(TextBlock));
        titre.SetBinding(TextBlock.TextProperty, new Binding(nameof(FilmLot2F.Titre)));
        panneau.AppendChild(titre);

        var annee = new FrameworkElementFactory(typeof(TextBlock));
        annee.SetBinding(TextBlock.TextProperty, new Binding(nameof(FilmLot2F.Annee)));
        panneau.AppendChild(annee);

        return new DataTemplate(typeof(FilmLot2F)) { VisualTree = panneau };
    }

    private sealed class FilmLot2F
    {
        public string Titre { get; set; } = "";
        public int Annee { get; set; }
    }
}
