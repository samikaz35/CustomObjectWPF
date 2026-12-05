using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — Lot 2, équipe D (correctif Card).
//
// Au lot 1, le ContentPresenter de CardCustom.xaml ne liait que
// Content (parité avec l'ancien template en code) : un
// ContentTemplate, un ContentTemplateSelector ou un
// ContentStringFormat posé par le consommateur sur la carte
// restait sans effet (rapport lot 1, §8.8 et §10.3). Le lot 2
// transmet les trois propriétés au présentateur par
// TemplateBinding, comme le template par défaut d'un
// ContentControl. TPL-06 prouve la transmission (structure +
// rendu) et la parité sans template. Le bandeau à titre vide
// (quirk préservé volontairement) est revérifié tel quel.
//
// Le harnais ne s'exécute que sous Windows : ce scénario est prouvé
// ici par compilation + relecture ; le run de Samuel est la preuve
// d'exécution.
// =====================================================================

// =====================================================================
// TPL-06 — Card : ContentTemplate / Selector / StringFormat transmis
// =====================================================================
public sealed class Tpl06CardContentTemplate : ScenarioBase
{
    public override string Id => "TPL-06";
    public override string Groupe => "Templates XAML";
    public override string Titre => "Card : ContentTemplate, sélecteur et format transmis au présentateur";
    public override string Controle => "CardCustom";
    public override string Description =>
        "Correctif lot 2 v59 : le ContentPresenter du template Card transmet ContentTemplate, " +
        "ContentTemplateSelector et ContentStringFormat (TemplateBinding, contrat ContentControl). " +
        "Preuves : liaisons TemplateBinding sur le présentateur (structure), objet + ContentTemplate " +
        "rendu par le template (posé après affichage, contenu changé, template retiré), sélecteur " +
        "choisi selon le contenu (objet -> template film, texte -> template texte), " +
        "ContentStringFormat appliqué (42 -> 0042, retiré -> 42), parité sans template (texte brut, " +
        "élément direct, contenu null) et bandeau à titre vide conservé (quirk préservé).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // =============================================================
        // 1) Structure : les quatre liaisons TemplateBinding existent
        //    sur le présentateur du template par défaut.
        // =============================================================
        var carte = new CardCustom { Width = 320, Title = "Lot 2 D" };
        panneau.Children.Add(carte);
        await ctx.PomperAsync();
        carte.UpdateLayout();

        ContentPresenter? presentateur = PresentateurDe(carte);
        ctx.Verifier(presentateur != null, "Card : ContentPresenter introuvable dans le template");
        VerifierTemplateBinding(ctx, presentateur!, ContentPresenter.ContentProperty, "Content");
        VerifierTemplateBinding(ctx, presentateur!, ContentPresenter.ContentTemplateProperty, "ContentTemplate");
        VerifierTemplateBinding(ctx, presentateur!, ContentPresenter.ContentTemplateSelectorProperty, "ContentTemplateSelector");
        VerifierTemplateBinding(ctx, presentateur!, ContentPresenter.ContentStringFormatProperty, "ContentStringFormat");
        ctx.Journal("Card : 4 TemplateBinding présents sur le ContentPresenter (Content + Template + Selector + StringFormat)");

        // =============================================================
        // 2) ContentTemplate : objet rendu par le template.
        // =============================================================
        var film = new FilmLot2D { Titre = "Dune", Annee = 2021 };
        carte.Content = film;
        await ctx.PomperAsync();
        carte.UpdateLayout();

        // Sans template : rendu par défaut = ToString() de l'objet,
        // aucun marqueur de template (parité avec l'ancien rendu).
        ctx.Verifier(!Textes(carte).Contains("TEMPLATE-FILM"),
            "Card sans ContentTemplate : marqueur de template présent à tort");
        ctx.Verifier(Textes(carte).Contains(film.ToString()!),
            $"Card sans ContentTemplate : rendu par défaut attendu [{film}], textes [{string.Join(" | ", Textes(carte))}]");

        // Template posé après affichage : le rendu bascule.
        DataTemplate templateFilm = TemplateFilm();
        carte.ContentTemplate = templateFilm;
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(ReferenceEquals(templateFilm, presentateur!.ContentTemplate),
            "Card : ContentTemplate non transmis au présentateur");
        ctx.Verifier(Textes(carte).Contains("TEMPLATE-FILM"),
            "Card avec ContentTemplate : marqueur du template absent du rendu");
        ctx.Verifier(Textes(carte).Contains("Dune"),
            "Card avec ContentTemplate : titre lié absent du rendu");
        ctx.Verifier(Textes(carte).Contains("2021"),
            "Card avec ContentTemplate : année liée absente du rendu");
        ctx.Verifier(!Textes(carte).Contains(film.ToString()!),
            "Card avec ContentTemplate : rendu par défaut encore présent");
        ctx.Journal("Card ContentTemplate : rendu par le template (marqueur + liaisons Titre/Année)");

        // Contenu changé : le template re-rend avec les nouvelles données.
        carte.Content = new FilmLot2D { Titre = "Arrival", Annee = 2016 };
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(Textes(carte).Contains("Arrival") && Textes(carte).Contains("2016"),
            "Card ContentTemplate : nouveau contenu non rendu");
        ctx.Verifier(!Textes(carte).Contains("Dune"),
            "Card ContentTemplate : ancien contenu encore rendu");

        // Template retiré : retour au rendu par défaut (parité).
        carte.ContentTemplate = null;
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(!Textes(carte).Contains("TEMPLATE-FILM"),
            "Card template retiré : marqueur encore présent");
        ctx.Verifier(Textes(carte).Contains(carte.Content!.ToString()!),
            "Card template retiré : rendu par défaut non restauré");
        ctx.Journal("Card ContentTemplate retiré : retour au rendu par défaut");

        // =============================================================
        // 3) ContentTemplateSelector : choisi selon le contenu.
        // =============================================================
        presentateur = PresentateurDe(carte);
        ctx.Verifier(presentateur != null, "Card : ContentPresenter introuvable (section sélecteur)");

        var selecteur = new SelecteurLot2D
        {
            TemplateFilm = TemplateFilm(),
            TemplateTexte = TemplateTexte(),
        };
        carte.ContentTemplateSelector = selecteur;
        carte.Content = new FilmLot2D { Titre = "Sélectionné", Annee = 2000 };
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(ReferenceEquals(selecteur, presentateur!.ContentTemplateSelector),
            "Card : ContentTemplateSelector non transmis au présentateur");
        ctx.Verifier(Textes(carte).Contains("TEMPLATE-FILM") && Textes(carte).Contains("Sélectionné"),
            "Card sélecteur (objet) : template film non choisi");
        ctx.Verifier(!Textes(carte).Contains("SEL-TEXTE"),
            "Card sélecteur (objet) : template texte choisi à tort");

        carte.Content = "texte libre";
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(Textes(carte).Contains("SEL-TEXTE") && Textes(carte).Contains("texte libre"),
            "Card sélecteur (texte) : template texte non choisi");
        ctx.Verifier(!Textes(carte).Contains("TEMPLATE-FILM"),
            "Card sélecteur (texte) : template film encore rendu");
        ctx.Journal("Card ContentTemplateSelector : template choisi selon le contenu (objet -> film, texte -> texte)");

        carte.ContentTemplateSelector = null;

        // =============================================================
        // 4) ContentStringFormat : appliqué au contenu non-élément.
        // =============================================================
        presentateur = PresentateurDe(carte);
        ctx.Verifier(presentateur != null, "Card : ContentPresenter introuvable (section format)");

        carte.Content = 42;
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(Textes(carte).Contains("42"),
            "Card sans format : rendu « 42 » attendu");

        // Sémantique WPF de base (prouvée aux sources
        // ContentPresenter.cs, 2026-12-04) : ContentStringFormat
        // est lu à l'EXPANSION du contenu (DoDefaultExpansion),
        // pas en continu — OnContentStringFormatChanged ne fait
        // qu'effacer les caches de template de formatage, sans
        // ré-expansion. Poser le format après le rendu laisse
        // donc « 42 » affiché (constat round 4). Le contrat
        // prouvé ici est celui de WPF : format posé, PUIS
        // contenu (nouvelle valeur -> ré-expansion) -> formaté.
        carte.ContentStringFormat = "{0:0000}";
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.VerifierEgal("{0:0000}", presentateur!.ContentStringFormat,
            "Card : ContentStringFormat transmis au présentateur");
        carte.Content = 7;
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(Textes(carte).Contains("0007"),
            $"Card ContentStringFormat : « 0007 » attendu, textes [{string.Join(" | ", Textes(carte))}]");
        ctx.Verifier(!Textes(carte).Contains("7"),
            "Card ContentStringFormat : rendu non formaté « 7 » encore présent");
        ctx.Journal("Card ContentStringFormat : 7 rendu « 0007 » (format lu à l'expansion, sémantique WPF)");

        // Retrait du format : même sémantique — le nouveau
        // contenu (42) se ré-expand sans format.
        carte.ContentStringFormat = null;
        carte.Content = 42;
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(Textes(carte).Contains("42") && !Textes(carte).Contains("0042"),
            "Card format retiré : retour à « 42 » attendu");

        // =============================================================
        // 5) Parité sans template : texte, élément direct, null.
        // =============================================================
        carte.Content = "corps brut";
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(Textes(carte).Contains("corps brut"),
            "Card parité : texte brut non rendu");

        var direct = new TextBlock { Text = "élément direct" };
        carte.Content = direct;
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(ValAide.TrouverTous<TextBlock>(carte).Any(tb => ReferenceEquals(tb, direct)),
            "Card parité : élément direct non présent tel quel dans l'arbre");

        carte.Content = null;
        await ctx.PomperAsync();
        carte.UpdateLayout();
        ctx.Verifier(double.IsFinite(carte.DesiredSize.Width) && double.IsFinite(carte.DesiredSize.Height),
            "Card parité : contenu null, taille non finie");
        ctx.Journal("Card parité sans template : texte / élément direct / null inchangés");

        // =============================================================
        // 6) Quirk préservé : titre vide -> PART_Title masqué,
        //    bandeau conservé (inchangé par le correctif).
        // =============================================================
        carte.Title = "";
        await ctx.PomperAsync();
        TextBlock? titre = ValAide.Partie<TextBlock>(carte, "PART_Title");
        Border? bandeau = ValAide.Partie<Border>(carte, "PART_HeaderBand");
        ctx.Verifier(titre != null && bandeau != null, "Card : parties titre/bandeau introuvables");
        ctx.VerifierEgal(Visibility.Collapsed, titre!.Visibility, "Card titre vide : PART_Title masqué (parité)");
        ctx.VerifierEgal(Visibility.Visible, bandeau!.Visibility, "Card titre vide : bandeau conservé (quirk préservé)");
        ctx.Journal("Card titre vide : bandeau conservé (quirk préservé, non touché par le lot 2 D)");

        ctx.Journal("TPL-06 terminé : transmission ContentTemplate/Selector/StringFormat prouvée, parité conservée.");
    }

    // Présentateur du template de la carte (celui dont la carte est
    // le parent de template — pas un présentateur du contenu).
    private static ContentPresenter? PresentateurDe(CardCustom carte)
        => ValAide.TrouverTous<ContentPresenter>(carte)
            .FirstOrDefault(p => ReferenceEquals(p.TemplatedParent, carte));

    // Textes rendus dans l'arbre visuel de la carte.
    private static List<string> Textes(CardCustom carte)
        => ValAide.TrouverTous<TextBlock>(carte).Select(tb => tb.Text).ToList();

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

    // Template de preuve : marqueur + liaisons Titre/Année.
    private static DataTemplate TemplateFilm()
    {
        var panneau = new FrameworkElementFactory(typeof(StackPanel));

        var marqueur = new FrameworkElementFactory(typeof(TextBlock));
        marqueur.SetValue(TextBlock.TextProperty, "TEMPLATE-FILM");
        panneau.AppendChild(marqueur);

        var titre = new FrameworkElementFactory(typeof(TextBlock));
        titre.SetBinding(TextBlock.TextProperty, new Binding(nameof(FilmLot2D.Titre)));
        panneau.AppendChild(titre);

        var annee = new FrameworkElementFactory(typeof(TextBlock));
        annee.SetBinding(TextBlock.TextProperty, new Binding(nameof(FilmLot2D.Annee)));
        panneau.AppendChild(annee);

        return new DataTemplate(typeof(FilmLot2D)) { VisualTree = panneau };
    }

    // Template de preuve pour contenu texte : marqueur + contenu.
    private static DataTemplate TemplateTexte()
    {
        var panneau = new FrameworkElementFactory(typeof(StackPanel));

        var marqueur = new FrameworkElementFactory(typeof(TextBlock));
        marqueur.SetValue(TextBlock.TextProperty, "SEL-TEXTE");
        panneau.AppendChild(marqueur);

        var texte = new FrameworkElementFactory(typeof(TextBlock));
        texte.SetBinding(TextBlock.TextProperty, new Binding("."));
        panneau.AppendChild(texte);

        return new DataTemplate { VisualTree = panneau };
    }

    // Objet de contenu de preuve (données liées par le template).
    private sealed class FilmLot2D
    {
        public string Titre { get; set; } = "";
        public int Annee { get; set; }
    }

    // Sélecteur de preuve : template film pour un FilmLot2D,
    // template texte sinon.
    private sealed class SelecteurLot2D : DataTemplateSelector
    {
        public DataTemplate? TemplateFilm { get; set; }
        public DataTemplate? TemplateTexte { get; set; }

        public override DataTemplate? SelectTemplate(object item, DependencyObject container)
            => item is FilmLot2D ? TemplateFilm : TemplateTexte;
    }
}
