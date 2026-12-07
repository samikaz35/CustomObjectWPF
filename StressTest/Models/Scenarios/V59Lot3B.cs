using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — Lot 3B (conversions XAML champs : NumericUpDown,
// TagBox).
//
// NumericUpDownCustom et TagBoxCustom passent de BuildTemplate() en
// code à des templates XAML (Model/NumericUpDownCustom.xaml,
// Model/TagBoxCustom.xaml, DefaultStyleKey, parties PART_...). Le
// champ de saisie de TagBox devient la partie PART_InputBox du
// template (avant : créé en code dans OnApplyTemplate). Le
// sous-template des boutons +/− de Numeric devient la ressource
// XAML NumericStepButtonTemplate ; le template du bouton X des
// pastilles TagBox reste en code (pastilles générées, patron
// Pagination) mais est partagé entre toutes les pastilles.
//
// Durcissements du lot prouvés ici : Numeric MaxLength=256 sur le
// champ interne + garde de CommitText (saisie > 256 refusée sans
// parse, restauration), CornerRadius assaini (NaN/infini/négatif
// -> 0, miroir TagBox RA5.8), Prefix/Suffix plafonnés à 256 ;
// TagBox MaxLength=8192 sur le champ de saisie, Watermark plafonné
// à 256, collage borné avant allocation (candidat virtuel :
// sémantique du lot 2C inchangée — 1000 ajouts / 10000 morceaux /
// 1024 caractères / refusés bornés — prouvée en console par
// équivalence, re-prouvée ici au runtime sur les cas géants).
//
// Les comportements déjà couverts ailleurs (bornes, cultures,
// molette : VAL-03/VAL-27/SEC-09 ; collages massifs, plafonds :
// VAL-13/VAL-14/SEC-18) ne sont pas dupliqués : ces scénarios
// prouvent le template, les parties, les états et les
// durcissements nouveaux, avec des preuves de câblage minimales.
//
// VAL-52 (décisions audit 2e ronde, D18) : navigation
// clavier des pastilles TagBox (roving tabindex).
//
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution.
// =====================================================================

// =====================================================================
// TPL-09 — NumericUpDownCustom : template XAML, états, durcissements
// =====================================================================
public sealed class Tpl09NumericTemplate : ScenarioBase
{
    public override string Id => "TPL-09";
    public override string Groupe => "Templates XAML";
    public override string Titre => "NumericUpDown : template XAML, parties, saisie bornée 256, restylage";
    public override string Controle => "NumericUpDownCustom";
    public override string Description =>
        "Conversion XAML lot 3B : parties PART_ (racine, bordure, champ, préfixe/suffixe, boutons +/− et " +
        "symboles), TemplateBinding fond/bordure/coins, synchronisation Value <-> texte (Format), commit " +
        "valide/invalide, clics +/−, visibilité des boutons, symboles Triangles/PlusMinus/Chevrons/Arrows, " +
        "sous-template XAML des boutons (survol), focus (bordure FocusedBorderBrush), désactivé 0,5, Néon " +
        "sur la bordure, badge. Durcissements : MaxLength=256, saisie programmatique > 256 refusée sans " +
        "parse (restauration), CornerRadius assaini, Prefix/Suffix plafonnés à 256. Restylage sans " +
        "BasedOn : le code pilote le nouveau template ; sans parties : aucun crash, Néon en repli.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        var n = new NumericUpDownCustom
        {
            Width = 260,
            Minimum = -1000,
            Maximum = 1000,
            Increment = 2,
            Value = 40,
            Background = Brushes.LightBlue,
            BorderBrush = Brushes.Gray,
            FocusedBorderBrush = Brushes.Blue,
        };
        panneau.Children.Add(n);
        await ctx.PomperAsync();
        n.UpdateLayout();

        // =============================================================
        // 1) Template appliqué + parties.
        // =============================================================
        // NOTE (correctif 2026-12-04) : en WPF, le style de thème (DefaultStyleKey -> Generic.xaml)
        // ne remplit PAS la propriété Style (null sans style explicite) : on prouve le contrat réel —
        // le style de thème se résout par TryFindResource(type) et le template est appliqué.
        ctx.Verifier(n.TryFindResource(n.GetType()) is Style && n.Template != null, "Numeric : style/template par défaut absent");
        Grid? racine = ValAide.Partie<Grid>(n, "PART_RootGrid");
        Border? bordure = ValAide.Partie<Border>(n, "PART_GlowBorder");
        TextBox? boite = ValAide.Partie<TextBox>(n, "PART_ValueBox");
        TextBlock? prefixe = ValAide.Partie<TextBlock>(n, "PART_PrefixText");
        TextBlock? suffixe = ValAide.Partie<TextBlock>(n, "PART_SuffixText");
        RepeatButton? haut = ValAide.Partie<RepeatButton>(n, "PART_UpButton");
        RepeatButton? bas = ValAide.Partie<RepeatButton>(n, "PART_DownButton");
        Path? symHaut = ValAide.Partie<Path>(n, "PART_UpSymbol");
        Path? symBas = ValAide.Partie<Path>(n, "PART_DownSymbol");
        ctx.Verifier(racine != null && bordure != null && boite != null && prefixe != null && suffixe != null
            && haut != null && bas != null && symHaut != null && symBas != null,
            "Numeric : une partie PART_ est introuvable");
        ctx.Journal("Numeric : 9 parties PART_ trouvées");

        // =============================================================
        // 2) TemplateBinding : fond/bordure/coins/texte.
        // =============================================================
        ctx.VerifierEgal(Brushes.LightBlue, bordure!.Background, "Numeric : Background -> PART_GlowBorder");
        ctx.VerifierEgal(Brushes.Gray, bordure.BorderBrush, "Numeric : BorderBrush -> PART_GlowBorder");
        n.CornerRadius = new CornerRadius(6);
        n.BorderThickness = new Thickness(2);
        await ctx.PomperAsync();
        ctx.VerifierEgal(new CornerRadius(6), bordure.CornerRadius, "Numeric : CornerRadius -> PART_GlowBorder");
        ctx.VerifierEgal(new Thickness(2), bordure.BorderThickness, "Numeric : BorderThickness -> PART_GlowBorder");
        n.Foreground = Brushes.DarkGreen;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.DarkGreen, boite!.Foreground, "Numeric : Foreground -> PART_ValueBox");
        ctx.VerifierEgal(Brushes.DarkGreen, symHaut!.Fill, "Numeric : Foreground -> PART_UpSymbol.Fill");

        // =============================================================
        // 3) Synchronisation valeur <-> texte + commits.
        // =============================================================
        ctx.VerifierEgal((40.0).ToString(CultureInfo.CurrentCulture), boite.Text, "Numeric : Value 40 affichée");
        n.Format = "0.00";
        n.Value = 42.5;
        await ctx.PomperAsync();
        ctx.VerifierEgal((42.5).ToString("0.00", CultureInfo.CurrentCulture), boite.Text, "Numeric : Format 0.00 appliqué");
        n.Format = null;

        int changements = 0;
        n.ValueChanged += (_, _) => changements++;
        ValAide.ValiderTexte(boite, "12");
        await ctx.PomperAsync();
        ctx.VerifierEgal(12.0, n.Value, "Numeric : commit « 12 »");
        ValAide.ValiderTexte(boite, "abc");
        await ctx.PomperAsync();
        ctx.VerifierEgal(12.0, n.Value, "Numeric : commit invalide refusé");
        ctx.VerifierEgal((12.0).ToString(CultureInfo.CurrentCulture), boite.Text, "Numeric : texte restauré après refus");
        ctx.Journal("Numeric : synchronisation et commits OK");

        // =============================================================
        // 4) Boutons +/−, visibilité, symboles, sous-template XAML.
        // =============================================================
        n.Value = 40;
        haut!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.VerifierEgal(42.0, n.Value, "Numeric : clic + (Increment 2)");
        bas!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.VerifierEgal(40.0, n.Value, "Numeric : clic − (Increment 2)");
        ctx.Verifier(changements >= 2, "Numeric : événements ValueChanged des clics");

        // Sous-template XAML des boutons : bordure nommée + voile survol.
        ctx.Verifier(haut.Template != null, "Numeric : sous-template du bouton + absent");
        Border? bordureBouton = haut.Template!.FindName("PART_StepButtonBorder", haut) as Border;
        ctx.Verifier(bordureBouton != null, "Numeric : PART_StepButtonBorder introuvable dans le sous-template");
        bool voileSurvol = haut.Template.Triggers.OfType<Trigger>()
            .Any(t => t.Property == UIElement.IsMouseOverProperty);
        ctx.Verifier(voileSurvol, "Numeric : trigger de survol absent du sous-template XAML");

        n.ShowUpDownButtons = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, haut.Visibility, "Numeric : boutons cachés (ShowUpDownButtons=false)");
        n.ShowUpDownButtons = true;
        n.ShowButtonsOnHover = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, haut.Visibility, "Numeric : boutons visibles");
        n.ShowButtonsOnHover = true;
        await ctx.PomperAsync();
        // Contrat D12 : visibles au survol OU au focus
        // clavier, masqués en Hidden sinon (place gardée).
        // Les étapes précédentes ont focalisé le champ :
        // on défocalise avant de lire l'état hors survol,
        // sinon le focus clavier garde les boutons visibles
        // à raison.
        Keyboard.ClearFocus();
        await ctx.PomperAsync();
        if (!n.IsMouseOver && !n.IsKeyboardFocusWithin)
        {
            ctx.VerifierEgal(Visibility.Hidden, haut.Visibility, "Numeric : boutons au survol seulement, hors survol et hors focus (Hidden, D12)");
            // Focus clavier : les boutons reviennent.
            n.Focus();
            await ctx.PomperAsync();
            if (n.IsKeyboardFocusWithin)
                ctx.VerifierEgal(Visibility.Visible, haut.Visibility, "Numeric : boutons visibles au focus clavier");
            else
                ctx.Journal("Numeric : focus clavier non forcé (système), retour au focus non prouvé");
        }
        else
            ctx.Journal("Numeric : survol/focus système actif, visibilité au survol non forcée");
        n.ShowButtonsOnHover = false;

        string geoTriangles = symHaut.Data?.ToString() ?? "";
        ctx.Verifier(geoTriangles.Length > 0, "Numeric : symbole Triangles absent");
        n.Symbols = StepSymbols.PlusMinus;
        await ctx.PomperAsync();
        string geoPlus = symHaut.Data?.ToString() ?? "";
        ctx.Verifier(geoPlus.Length > 0 && geoPlus != geoTriangles, "Numeric : symbole PlusMinus non appliqué");
        n.Symbols = StepSymbols.Chevrons;
        await ctx.PomperAsync();
        string geoChevrons = symHaut.Data?.ToString() ?? "";
        ctx.Verifier(geoChevrons.Length > 0 && geoChevrons != geoPlus, "Numeric : symbole Chevrons non appliqué");
        n.Symbols = StepSymbols.Arrows;
        await ctx.PomperAsync();
        ctx.Verifier(symHaut.Data != null && symBas!.Data != null, "Numeric : symboles Arrows absents");
        n.Symbols = StepSymbols.Triangles;
        ctx.Journal("Numeric : boutons, visibilité, symboles et sous-template XAML OK");

        // =============================================================
        // 5) Préfixe/suffixe + plafonds 256 (lot 3B).
        // =============================================================
        ctx.VerifierEgal(Visibility.Collapsed, prefixe!.Visibility, "Numeric : préfixe vide caché");
        n.Prefix = "$ ";
        n.Suffix = " kg";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, prefixe.Visibility, "Numeric : préfixe visible");
        ctx.VerifierEgal("$ ", prefixe.Text, "Numeric : texte du préfixe");
        ctx.VerifierEgal(" kg", suffixe!.Text, "Numeric : texte du suffixe");

        n.Prefix = new string('p', 300);
        await ctx.PomperAsync();
        ctx.VerifierEgal(256, n.Prefix!.Length, "Numeric : Prefix plafonné à 256 (lot 3B)");
        ctx.VerifierEgal(256, prefixe.Text.Length, "Numeric : préfixe affiché plafonné à 256");
        n.Suffix = new string('s', 300);
        await ctx.PomperAsync();
        ctx.VerifierEgal(256, n.Suffix!.Length, "Numeric : Suffix plafonné à 256 (lot 3B)");
        n.Prefix = null;
        n.Suffix = null;

        // =============================================================
        // 6) Saisie bornée : MaxLength 256 + garde CommitText.
        // =============================================================
        ctx.VerifierEgal(256, boite.MaxLength, "Numeric : MaxLength du champ interne (lot 3B, aligné Format)");

        n.Value = 40;
        // Pose programmatique (MaxLength ne la borne pas) : 300
        // caractères valides -> refusés par le garde, sans parse.
        ValAide.ValiderTexte(boite, new string('0', 299) + "7");
        await ctx.PomperAsync();
        ctx.VerifierEgal(40.0, n.Value, "Numeric : saisie de 300 caractères refusée sans parse (lot 3B)");
        ctx.VerifierEgal((40.0).ToString(CultureInfo.CurrentCulture), boite.Text,
            "Numeric : saisie géante restaurée, jamais tronquée puis parsée");
        // Frontière incluse : 256 caractères valides -> parsés.
        ValAide.ValiderTexte(boite, new string('0', 255) + "7");
        await ctx.PomperAsync();
        ctx.VerifierEgal(7.0, n.Value, "Numeric : saisie de 256 caractères acceptée (frontière)");
        n.Value = 40;
        ctx.Journal("Numeric : saisie bornée à 256 prouvée (MaxLength + garde CommitText)");

        // =============================================================
        // 7) CornerRadius assaini (lot 3B, miroir TagBox RA5.8).
        // =============================================================
        CornerRadius hostile;
        try
        {
            hostile = new CornerRadius(double.NaN, 5, -1, double.PositiveInfinity);
        }
        catch (ArgumentOutOfRangeException)
        {
            // Le struct WPF refuse NaN/négatif à la construction :
            // seul +Infini peut atteindre la coercition par l'API.
            ctx.Journal("Numeric : CornerRadius NaN/négatif refusé par le struct WPF, repli sur +Infini");
            hostile = new CornerRadius(double.PositiveInfinity, 5, 0, double.PositiveInfinity);
        }
        n.CornerRadius = hostile;
        await ctx.PomperAsync();
        ctx.VerifierEgal(new CornerRadius(0, 5, 0, 0), n.CornerRadius,
            "Numeric : CornerRadius assaini (non fini -> 0, lot 3B)");
        ctx.VerifierEgal(new CornerRadius(0, 5, 0, 0), bordure.CornerRadius,
            "Numeric : coins assainis transmis à la bordure");
        n.CornerRadius = new CornerRadius(6);

        // =============================================================
        // 8) Focus, désactivé, Néon, badge.
        // =============================================================
        bool triggerFocus = n.Template!.Triggers.OfType<Trigger>()
            .Any(t => t.Property == UIElement.IsKeyboardFocusWithinProperty
                && t.Setters.OfType<Setter>().Any(s => s.TargetName == "PART_GlowBorder"));
        ctx.Verifier(triggerFocus, "Numeric : trigger focus absent du template XAML");
        boite.Focus();
        await ctx.PomperAsync();
        if (n.IsKeyboardFocusWithin)
            ctx.VerifierEgal(Brushes.Blue, bordure.BorderBrush, "Numeric focus : bordure FocusedBorderBrush");
        else
            ctx.Journal("Numeric : focus système non forcé, preuve structurelle ci-dessus");

        n.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.5, racine!.Opacity, "Numeric désactivé : opacité 0,5 sur PART_RootGrid");
        n.IsEnabled = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, racine.Opacity, "Numeric réactivé : opacité 1");

        n.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(bordure.Effect != null && n.Effect == null, "Numeric Néon : effet sur PART_GlowBorder seulement");
        n.Neon = false;
        await ctx.PomperAsync();
        ctx.Verifier(bordure.Effect == null, "Numeric Néon éteint : effet retiré");

        // La pastille est attachée dès OnApplyTemplate (contrat
        // BadgeHelper : null = Collapsed) : elle compte déjà
        // dans les enfants avant pose du texte (constat round 2,
        // TPL-09/10). On prouve présence + transitions de
        // visibilité, pas un +1 d'enfants.
        Border? badge = racine.Children.OfType<Border>()
            .FirstOrDefault(b => !b.IsHitTestVisible && b.Child is TextBlock);
        ctx.Verifier(badge != null && badge.Visibility != Visibility.Visible,
            "Numeric badge sans texte : pastille présente et masquée");
        n.BadgeText = "3";
        await ctx.PomperAsync();
        ctx.Verifier(badge!.Visibility == Visibility.Visible,
            "Numeric badge : pastille visible avec BadgeText");
        n.BadgeText = null;
        await ctx.PomperAsync();
        ctx.Verifier(badge!.Visibility != Visibility.Visible, "Numeric badge retiré : masqué");
        ctx.Journal("Numeric : focus, désactivé, Néon, badge OK");

        // =============================================================
        // 9) Restylage SANS BasedOn : le code pilote le nouveau template.
        // =============================================================
        var n2 = new NumericUpDownCustom { Minimum = -100, Maximum = 100, Increment = 3, Value = 10, Width = 240 };
        var styleSansBase = new Style(typeof(NumericUpDownCustom));
        styleSansBase.Setters.Add(new Setter(Control.TemplateProperty, TemplateNumericPerso()));
        n2.Style = styleSansBase;
        panneau.Children.Add(n2);
        await ctx.PomperAsync();
        n2.UpdateLayout();

        Grid? racine2 = ValAide.Partie<Grid>(n2, "PART_RootGrid");
        TextBox? boite2 = ValAide.Partie<TextBox>(n2, "PART_ValueBox");
        RepeatButton? haut2 = ValAide.Partie<RepeatButton>(n2, "PART_UpButton");
        Border? bordure2 = ValAide.Partie<Border>(n2, "PART_GlowBorder");
        ctx.Verifier(racine2 != null && boite2 != null && haut2 != null && bordure2 != null,
            "Numeric restylé sans BasedOn : parties introuvables");
        ctx.Verifier(racine2!.Background is SolidColorBrush fond2 && fond2.Color == Colors.LightYellow,
            "Numeric restylé sans BasedOn : le template consommateur n'a pas remplacé le défaut");
        ctx.VerifierEgal((10.0).ToString(CultureInfo.CurrentCulture), boite2!.Text,
            "Numeric restylé : valeur synchronisée dans le nouveau champ");
        haut2!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.VerifierEgal(13.0, n2.Value, "Numeric restylé : clic + piloté (Increment 3)");
        n2.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(bordure2!.Effect != null, "Numeric restylé : Néon sur la nouvelle bordure");
        // Badge sur la nouvelle racine (round 4) : la pastille est
        // attachée dès OnApplyTemplate (AttachBadge), masquée tant
        // que BadgeText est null — le compte d'enfants ne grandit
        // donc pas à la pose du texte (l'ancienne assertion
        // enfants+1 contredisait ce contrat). On prouve présence,
        // masquage initial, puis affichage avec le texte, sans
        // doublon.
        Border? badge2 = racine2.Children.OfType<Border>()
            .FirstOrDefault(b => b.Child is TextBlock && !ReferenceEquals(b, bordure2));
        ctx.Verifier(badge2 != null, "Numeric restylé : badge absent de la nouvelle racine");
        ctx.VerifierEgal(Visibility.Collapsed, badge2!.Visibility, "Numeric restylé : badge visible avant BadgeText");
        int enfants2 = racine2.Children.Count;
        n2.BadgeText = "9";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, badge2.Visibility, "Numeric restylé : badge attaché à la nouvelle racine");
        ctx.VerifierEgal("9", (badge2.Child as TextBlock)?.Text ?? "", "Numeric restylé : texte du badge");
        ctx.VerifierEgal(enfants2, racine2.Children.Count, "Numeric restylé : badge en double sur la racine");
        ctx.Journal("Numeric restylé sans BasedOn : défaut remplacé, code pilote le nouveau template (standard WPF)");

        // =============================================================
        // 10) Sans parties : aucun crash, Néon en repli sur le contrôle.
        // =============================================================
        var n3 = new NumericUpDownCustom { Value = 5 };
        var styleVide = new Style(typeof(NumericUpDownCustom));
        styleVide.Setters.Add(new Setter(Control.TemplateProperty,
            new ControlTemplate(typeof(NumericUpDownCustom)) { VisualTree = new FrameworkElementFactory(typeof(Grid)) }));
        n3.Style = styleVide;
        panneau.Children.Add(n3);
        await ctx.PomperAsync();
        n3.UpdateLayout();
        n3.Value = 42;
        n3.Symbols = StepSymbols.Arrows;
        n3.Neon = true;
        n3.BadgeText = "x";
        await ctx.PomperAsync();
        ctx.VerifierEgal(42.0, n3.Value, "Numeric sans parties : Value posée sans crash");
        ctx.Verifier(n3.Effect != null, "Numeric sans parties : Néon en repli sur le contrôle");
        ctx.Verifier(double.IsFinite(n3.DesiredSize.Width), "Numeric sans parties : taille non finie");
        ctx.Journal("TPL-09 terminé : parité template Numeric + durcissements lot 3B prouvés.");
    }

    // Template consommateur Numeric : mêmes parties PART_, fond
    // jaune sur la racine (preuve visuelle du remplacement).
    private static ControlTemplate TemplateNumericPerso()
    {
        var racine = new FrameworkElementFactory(typeof(Grid));
        racine.Name = "PART_RootGrid";
        racine.SetValue(Panel.BackgroundProperty, Brushes.LightYellow);

        var bordure = new FrameworkElementFactory(typeof(Border));
        bordure.Name = "PART_GlowBorder";
        racine.AppendChild(bordure);

        var prefixe = new FrameworkElementFactory(typeof(TextBlock));
        prefixe.Name = "PART_PrefixText";
        racine.AppendChild(prefixe);

        var boite = new FrameworkElementFactory(typeof(TextBox));
        boite.Name = "PART_ValueBox";
        racine.AppendChild(boite);

        var suffixe = new FrameworkElementFactory(typeof(TextBlock));
        suffixe.Name = "PART_SuffixText";
        racine.AppendChild(suffixe);

        var haut = new FrameworkElementFactory(typeof(RepeatButton));
        haut.Name = "PART_UpButton";
        var symHaut = new FrameworkElementFactory(typeof(Path));
        symHaut.Name = "PART_UpSymbol";
        haut.AppendChild(symHaut);
        racine.AppendChild(haut);

        var bas = new FrameworkElementFactory(typeof(RepeatButton));
        bas.Name = "PART_DownButton";
        var symBas = new FrameworkElementFactory(typeof(Path));
        symBas.Name = "PART_DownSymbol";
        bas.AppendChild(symBas);
        racine.AppendChild(bas);

        return new ControlTemplate(typeof(NumericUpDownCustom)) { VisualTree = racine };
    }
}

// =====================================================================
// TPL-10 — TagBoxCustom : template XAML, PART_InputBox, collage borné
// =====================================================================
public sealed class Tpl10TagBoxTemplate : ScenarioBase
{
    public override string Id => "TPL-10";
    public override string Groupe => "Templates XAML";
    public override string Titre => "TagBox : template XAML, PART_InputBox, collage borné avant split, restylage";
    public override string Controle => "TagBoxCustom";
    public override string Description =>
        "Conversion XAML lot 3B : parties PART_ (racine, bordure, watermark, défilement, panneau, champ " +
        "PART_InputBox devenu partie de template), watermark visible/masqué, pastilles rendues (libellé, X, " +
        "espacement, coins), clavier Entrée/virgule/Backspace sur PART_InputBox, collage Excel converti, " +
        "bindings scrollbar, focus, désactivé 0,5, Néon, badge. Durcissements : MaxLength=8192 (collage " +
        "sans séparateur tronqué dans le champ), Watermark plafonné à 256, template du bouton X partagé, " +
        "collage borné avant allocation (morceau de 200 000 caractères : casse sans matérialiser, sémantique " +
        "lot 2C). Restylage sans BasedOn : pastilles dans le nouveau panneau ; sans parties : données " +
        "intactes, aucun crash.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        var tb = new TagBoxCustom
        {
            Width = 340,
            Watermark = "Ajoute un tag",
            FocusedBorderBrush = Brushes.Blue,
            TagSpacing = 9,
            TagCornerRadius = new CornerRadius(3),
        };
        panneau.Children.Add(tb);
        await ctx.PomperAsync();
        tb.UpdateLayout();

        // =============================================================
        // 1) Template appliqué + parties.
        // =============================================================
        ctx.Verifier(tb.TryFindResource(tb.GetType()) is Style && tb.Template != null, "TagBox : style/template par défaut absent");
        Grid? racine = ValAide.Partie<Grid>(tb, "PART_RootGrid");
        Border? bordure = ValAide.Partie<Border>(tb, "PART_GlowBorder");
        TextBlock? aide = ValAide.Partie<TextBlock>(tb, "PART_Watermark");
        ScrollViewerCustom? defilement = ValAide.Partie<ScrollViewerCustom>(tb, "PART_TagsScroll");
        WrapPanel? panneauTags = ValAide.Partie<WrapPanel>(tb, "PART_TagsPanel");
        TextBox? saisie = ValAide.Partie<TextBox>(tb, "PART_InputBox");
        ctx.Verifier(racine != null && bordure != null && aide != null && defilement != null
            && panneauTags != null && saisie != null,
            "TagBox : une partie PART_ est introuvable");
        ctx.VerifierEgal(1, panneauTags!.Children.Count, "TagBox vide : le champ est l'enfant initial du panneau");
        ctx.Verifier(ReferenceEquals(saisie, panneauTags.Children[0]), "TagBox : PART_InputBox est dans PART_TagsPanel");
        ctx.Journal("TagBox : 6 parties PART_ trouvées, PART_InputBox dans le panneau");

        // =============================================================
        // 2) Watermark + plafond 256 (lot 3B).
        // =============================================================
        ctx.VerifierEgal(Visibility.Visible, aide!.Visibility, "TagBox vide : watermark visible");
        ctx.VerifierEgal("Ajoute un tag", aide.Text, "TagBox : texte du watermark");
        tb.Watermark = new string('w', 300);
        await ctx.PomperAsync();
        ctx.VerifierEgal(256, tb.Watermark!.Length, "TagBox : Watermark plafonné à 256 (lot 3B)");
        ctx.VerifierEgal(256, aide.Text.Length, "TagBox : watermark affiché plafonné à 256");
        tb.Watermark = "Ajoute un tag";

        // =============================================================
        // 3) Pastilles : rendu, libellé, X, espacement, coins, template partagé.
        // =============================================================
        int ajouts = 0, retraits = 0;
        tb.TagAdded += (_, _) => ajouts++;
        tb.TagRemoved += (_, _) => retraits++;
        ctx.Verifier(tb.TryAddTag("WPF"), "TagBox : TryAddTag WPF refusé");
        await ctx.PomperAsync();
        tb.UpdateLayout();
        ctx.VerifierEgal(2, panneauTags.Children.Count, "TagBox : pastille + champ dans le panneau");
        ctx.Verifier(ReferenceEquals(saisie, panneauTags.Children[1]), "TagBox : le champ suit la pastille");
        ctx.VerifierEgal(Visibility.Collapsed, aide.Visibility, "TagBox avec tag : watermark masqué");
        ctx.VerifierEgal(1, ajouts, "TagBox : événement TagAdded");

        Border pastille = panneauTags.Children.OfType<Border>().First();
        ctx.VerifierEgal(9.0, pastille.Margin.Right, "TagBox : TagSpacing -> marge de pastille");
        ctx.VerifierEgal(new CornerRadius(3), pastille.CornerRadius, "TagBox : TagCornerRadius -> pastille");
        TextBlock? libelle = TrouverDescendant<TextBlock>(pastille, t => t.Text == "WPF");
        ctx.Verifier(libelle != null, "TagBox : libellé de pastille introuvable");
        Button? boutonX = TrouverDescendant<Button>(pastille, _ => true);
        ctx.Verifier(boutonX != null, "TagBox : bouton X de pastille introuvable");

        ctx.Verifier(tb.TryAddTag("XAML"), "TagBox : TryAddTag XAML refusé");
        await ctx.PomperAsync();
        Border pastille2 = panneauTags.Children.OfType<Border>().ElementAt(1);
        Button? boutonX2 = TrouverDescendant<Button>(pastille2, _ => true);
        ctx.Verifier(boutonX2 != null && ReferenceEquals(boutonX!.Template, boutonX2.Template),
            "TagBox : template du bouton X partagé entre pastilles (lot 3B)");

        boutonX!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, tb.Tags!.Count, "TagBox : clic X retire le tag");
        ctx.VerifierEgal("XAML", tb.Tags[0], "TagBox : le bon tag est retiré");
        ctx.VerifierEgal(1, retraits, "TagBox : événement TagRemoved");
        ctx.Verifier(tb.RemoveTag("XAML"), "TagBox : RemoveTag XAML");
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, panneauTags.Children.Count, "TagBox vide : panneau revenu au champ seul");
        ctx.VerifierEgal(Visibility.Visible, aide.Visibility, "TagBox vide : watermark revenu");
        ctx.Journal("TagBox : pastilles, X, watermark OK");

        // =============================================================
        // 3b) Filet ressources (re-vérification 2026-12-06) : les
        // ressources pastille XAML doivent être résolues, pas le
        // repli code. Le harnais ne fusionne pas Generic.xaml
        // dans Application : une clé string du dictionnaire de
        // thème y est invisible à TryFindResource (TPL-13/16) —
        // seule la voie style de thème (clé Type ->
        // ControlTemplate.Resources) les atteint. Contrôle
        // hébergé ET détaché (hors arbre logique).
        // =============================================================
        Style? styleTheme = tb.TryFindResource(typeof(TagBoxCustom)) as Style;
        Style? pillXaml = null;
        ControlTemplate? xXaml = null;
        for (Style? s = styleTheme; s != null && (pillXaml == null || xXaml == null); s = s.BasedOn)
        {
            foreach (SetterBase sb in s.Setters)
            {
                if (sb is Setter st && st.Property == Control.TemplateProperty
                    && st.Value is ControlTemplate tpl)
                {
                    if (tpl.Resources.Contains("TagPillStyle"))
                        pillXaml = tpl.Resources["TagPillStyle"] as Style;
                    if (tpl.Resources.Contains("TagRemoveButtonTemplate"))
                        xXaml = tpl.Resources["TagRemoveButtonTemplate"] as ControlTemplate;
                }
            }
        }
        ctx.Verifier(pillXaml != null && xXaml != null,
            "TagBox : TagPillStyle/TagRemoveButtonTemplate absents des ControlTemplate.Resources du style de thème");
        ctx.Verifier(tb.TryAddTag("Ressources"), "TagBox : TryAddTag Ressources refusé");
        await ctx.PomperAsync();
        Border pastilleRes = panneauTags.Children.OfType<Border>().First();
        Button? boutonXRes = TrouverDescendant<Button>(pastilleRes, _ => true);
        ctx.Verifier(ReferenceEquals(pastilleRes.Style, pillXaml),
            "TagBox : pastille sans le TagPillStyle XAML (repli code pris — résolution multi-source cassée ?)");
        ctx.Verifier(boutonXRes != null && ReferenceEquals(boutonXRes.Template, xXaml),
            "TagBox : bouton X sans le TagRemoveButtonTemplate XAML (repli code pris)");
        ctx.Verifier(tb.RemoveTag("Ressources"), "TagBox : RemoveTag Ressources");
        await ctx.PomperAsync();

        var tbDetache = new TagBoxCustom();
        tbDetache.ApplyTemplate();
        if (tbDetache.Template == null)
        {
            tbDetache.Style = tbDetache.TryFindResource(typeof(TagBoxCustom)) as Style;
            tbDetache.ApplyTemplate();
        }
        ctx.Verifier(tbDetache.TryAddTag("Détaché"), "TagBox détaché : TryAddTag refusé");
        WrapPanel? panneauDetache = ValAide.Partie<WrapPanel>(tbDetache, "PART_TagsPanel");
        Border? pastilleDetachee = panneauDetache?.Children.OfType<Border>().FirstOrDefault();
        Button? boutonXDetache = pastilleDetachee != null ? TrouverDescendant<Button>(pastilleDetachee, _ => true) : null;
        ctx.Verifier(pastilleDetachee != null && ReferenceEquals(pastilleDetachee.Style, pillXaml),
            "TagBox détaché : pastille sans le TagPillStyle XAML (clé string invisible hors arbre ?)");
        ctx.Verifier(boutonXDetache != null && ReferenceEquals(boutonXDetache.Template, xXaml),
            "TagBox détaché : bouton X sans le TagRemoveButtonTemplate XAML");
        // Mutations directes détachées (TPL-10, 2026-12-06) :
        // la cause racine n'était pas la clé string mais
        // l'abonnement gardé par IsLoaded — un TagBox jamais
        // chargé ne reconstruisait aucune pastille. L'ajout
        // direct à Tags et le retrait doivent rendre tout de
        // suite, template appliqué détaché.
        tbDetache.Tags!.Add("Direct");
        Border? pastilleDirecte = panneauDetache?.Children.OfType<Border>().ElementAtOrDefault(1);
        ctx.Verifier(pastilleDirecte != null && ReferenceEquals(pastilleDirecte.Style, pillXaml),
            "TagBox détaché : Tags.Add direct sans pastille XAML (abonnement dès la pose ?)");
        tbDetache.Tags.Remove("Direct");
        ctx.Verifier(panneauDetache?.Children.OfType<Border>().Count() == 1,
            $"TagBox détaché : Tags.Remove direct laisse {panneauDetache?.Children.OfType<Border>().Count()} pastilles, attendu 1");
        ctx.Journal("TagBox : ressources pastille XAML résolues (hébergé + détaché)");

        // =============================================================
        // 4) Clavier sur PART_InputBox : Entrée, virgule, Backspace.
        // =============================================================
        saisie!.Text = "C#";
        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Return, preview: true), "TagBox : touche Entrée non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, tb.Tags!.Count, "TagBox : Entrée ajoute le tag");
        ctx.VerifierEgal("", saisie.Text, "TagBox : champ vidé après Entrée");

        saisie.Text = "MVVM";
        // La virgule est gérée sur le caractère tapé
        // (PreviewTextInput), pas sur la touche physique
        // OemComma (AZERTY / Maj+virgule, v59) : on lève
        // le texte « , » comme une frappe réelle.
        ctx.Verifier(Val52TagBoxRoving.LeverTexte(saisie, ","), "TagBox : virgule non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, tb.Tags.Count, "TagBox : virgule ajoute le tag");
        // TPL-10 (2026-12-05) : la garde du handler tunnel
        // lisait e.Source, remplacé par le TagBox au
        // franchissement du template (AdjustEventSource) —
        // la virgule ne validait plus rien. Elle ne doit
        // pas non plus entrer dans le champ, et le
        // point-virgule suit le même chemin.
        ctx.VerifierEgal("", saisie.Text, "TagBox : virgule non insérée dans le champ");
        saisie.Text = "WPF";
        ctx.Verifier(Val52TagBoxRoving.LeverTexte(saisie, ";"), "TagBox : point-virgule non levé");
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, tb.Tags.Count, "TagBox : point-virgule ajoute le tag");
        tb.RemoveTag("WPF");
        await ctx.PomperAsync();

        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Back, preview: true), "TagBox : touche Backspace non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, tb.Tags.Count, "TagBox : Backspace sur champ vide retire le dernier tag");
        ctx.VerifierEgal("C#", tb.Tags[0], "TagBox : le dernier tag est retiré");
        tb.RemoveTag("C#");
        await ctx.PomperAsync();
        ctx.Journal("TagBox : clavier Entrée/virgule/Backspace sur PART_InputBox OK");

        // Composition multi-caractères + pose directe
        // (re-vérification 2026-12-06, TPL-10) : un IME qui
        // valide « alpha,beta » en une composition, ou un
        // SetValue UIA sur le champ interne, ne lève ni le
        // « , » unique ni Pasting — les séparateurs doivent
        // quand même découper (segments validés, reste dans
        // le champ), comme le collage.
        saisie.Focus();
        ctx.Verifier(Val52TagBoxRoving.LeverTexte(saisie, "alpha,beta"), "TagBox : composition multi non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, tb.Tags.Count, "TagBox : composition « alpha,beta » ne crée pas le tag alpha");
        ctx.VerifierEgal("alpha", tb.Tags[0], "TagBox : tag de la composition multi");
        ctx.VerifierEgal("beta", saisie.Text, "TagBox : reste de la composition multi dans le champ");
        ctx.Verifier(Val52TagBoxRoving.LeverTexte(saisie, ",gamma,"), "TagBox : composition « ,gamma, » non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, tb.Tags.Count, "TagBox : composition « beta,gamma, » ne crée pas beta+gamma");
        ctx.VerifierEgal("", saisie.Text, "TagBox : champ non vidé après composition terminée par séparateur");
        // Veto ancêtre (résiduels 2026-12-06) : un ancêtre
        // qui marque PreviewTextInput comme traité bloque
        // la validation virgule — parité native (le même
        // veto empêche le caractère d'entrer dans un
        // TextBox natif : TextInput n'est pas levé). Le
        // handler du TagBox n'est pas en handledEventsToo,
        // délibérément : aucun tag, texte intact ; veto
        // retiré, la virgule valide à nouveau.
        saisie.Text = "veto";
        await ctx.PomperAsync();
        int tagsAvantVeto = tb.Tags.Count;
        TextCompositionEventHandler vetoVirgule = (_, e) =>
        {
            if (e.Text == ",") e.Handled = true;
        };
        panneau.AddHandler(TextCompositionManager.PreviewTextInputEvent, vetoVirgule);
        ctx.Verifier(Val52TagBoxRoving.LeverTexte(saisie, ","), "TagBox veto : virgule non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(tagsAvantVeto, tb.Tags.Count, "TagBox veto ancêtre : un tag a été créé malgré le veto (divergence du natif)");
        ctx.VerifierEgal("veto", saisie.Text, "TagBox veto ancêtre : texte du champ modifié malgré le veto");
        panneau.RemoveHandler(TextCompositionManager.PreviewTextInputEvent, vetoVirgule);
        ctx.Verifier(Val52TagBoxRoving.LeverTexte(saisie, ","), "TagBox veto retiré : virgule non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(tagsAvantVeto + 1, tb.Tags.Count, "TagBox veto retiré : la virgule ne valide plus");
        ctx.VerifierEgal("veto", tb.Tags[tb.Tags.Count - 1], "TagBox veto retiré : tag « veto » absent");
        tb.RemoveTag("veto");
        await ctx.PomperAsync();
        saisie.Text = "delta,epsilon";
        await ctx.PomperAsync();
        ctx.VerifierEgal(4, tb.Tags.Count, "TagBox : pose directe « delta,epsilon » ne crée pas le tag delta");
        ctx.VerifierEgal("epsilon", saisie.Text, "TagBox : reste de la pose directe dans le champ");
        while (tb.Tags.Count > 0) tb.RemoveTag(tb.Tags[0]);
        saisie.Text = string.Empty;
        await ctx.PomperAsync();
        ctx.Journal("TagBox : composition multi-caractères + pose directe découpées OK");

        // Lot depuis un thread d'arrière-plan (TPL-10,
        // 2026-12-06) : AddTagsFromText / TryAddTag /
        // RemoveTag hors thread UI — avant, le premier accès
        // DependencyProperty levait InvalidOperationException
        // (VerifyAccess, crash du run 0f2d321). Le renvoi
        // synchrone doit livrer l'effet ET la valeur de
        // retour du vrai travail : compte du lot, vrai/faux
        // de l'ajout (doublon refusé) et du retrait (absent
        // refusé), pastilles relues après pompage.
        int ajoutesArrierePlan = await Task.Run(() => tb.AddTagsFromText("arriere,plan"));
        ctx.VerifierEgal(2, ajoutesArrierePlan, "TagBox arrière-plan : AddTagsFromText rend le compte du lot");
        bool ajouteArrierePlan = await Task.Run(() => tb.TryAddTag("thread"));
        bool doublonArrierePlan = await Task.Run(() => tb.TryAddTag("thread"));
        ctx.Verifier(ajouteArrierePlan && !doublonArrierePlan,
            "TagBox arrière-plan : TryAddTag rend vrai (ajout) puis faux (doublon)");
        await ctx.PomperAsync();
        ctx.Verifier(tb.Tags.SequenceEqual(new[] { "arriere", "plan", "thread" }),
            $"TagBox arrière-plan : tags [{string.Join(", ", tb.Tags)}], attendu [arriere, plan, thread]");
        ctx.VerifierEgal(tb.Tags.Count + 1, panneauTags.Children.Count,
            "TagBox arrière-plan : pastilles + champ dans le panneau");
        bool retireArrierePlan = await Task.Run(() => tb.RemoveTag("thread"));
        bool absentArrierePlan = await Task.Run(() => tb.RemoveTag("thread"));
        ctx.Verifier(retireArrierePlan && !absentArrierePlan,
            "TagBox arrière-plan : RemoveTag rend vrai (présent) puis faux (absent)");
        await ctx.PomperAsync();
        ctx.Verifier(tb.Tags.SequenceEqual(new[] { "arriere", "plan" }),
            $"TagBox arrière-plan après retrait : tags [{string.Join(", ", tb.Tags)}], attendu [arriere, plan]");
        ctx.VerifierEgal(tb.Tags.Count + 1, panneauTags.Children.Count,
            "TagBox arrière-plan après retrait : pastilles + champ dans le panneau");
        ctx.Journal("TagBox : arrière-plan (AddTagsFromText/TryAddTag/RemoveTag) sans crash, retours et effets prouvés");
        while (tb.Tags.Count > 0) tb.RemoveTag(tb.Tags[0]);
        saisie.Text = string.Empty;
        await ctx.PomperAsync();
        // Réentrance TagAdded (re-vérification intégration
        // 2026-12-06) : un handler consommateur qui retire un
        // tag antérieur pendant l'ajout rendait les indices
        // du delta de pastilles périmés (pastille insérée
        // après le champ, compte final pourtant juste). Le
        // compteur de génération abandonne le delta et
        // reconstruit : l'ordre des pastilles doit rester
        // celui de Tags, champ en dernier.
        tb.TryAddTag("un");
        tb.TryAddTag("deux");
        TagEventHandler retireUn = (_, e) =>
        {
            if (e.Tag == "trois") tb.RemoveTag("un");
        };
        tb.TagAdded += retireUn;
        try
        {
            bool ajouteTrois = await Task.Run(() => tb.TryAddTag("trois"));
            ctx.Verifier(ajouteTrois, "TagBox réentrance : TryAddTag(« trois ») arrière-plan refusé");
        }
        finally { tb.TagAdded -= retireUn; }
        await ctx.PomperAsync();
        ctx.Verifier(tb.Tags.SequenceEqual(new[] { "deux", "trois" }),
            $"TagBox réentrance : tags [{string.Join(", ", tb.Tags)}], attendu [deux, trois]");
        var textesPastilles = new List<string>();
        for (int i = 0; i < panneauTags.Children.Count - 1; i++)
        {
            TextBlock? blocTexte = ValAide.TrouverTous<TextBlock>(panneauTags.Children[i]).FirstOrDefault();
            textesPastilles.Add(blocTexte?.Text ?? "?");
        }
        ctx.Verifier(textesPastilles.SequenceEqual(new[] { "deux", "trois" }),
            $"TagBox réentrance : pastilles [{string.Join(", ", textesPastilles)}], attendu [deux, trois] (champ en dernier)");
        ctx.Verifier(ReferenceEquals(panneauTags.Children[panneauTags.Children.Count - 1], saisie),
            "TagBox réentrance : le champ de saisie n'est plus le dernier enfant du panneau");
        ctx.Journal("TagBox : réentrance TagAdded (retrait pendant ajout arrière-plan) — pastilles dans l'ordre, champ en dernier");
        while (tb.Tags.Count > 0) tb.RemoveTag(tb.Tags[0]);
        saisie.Text = string.Empty;
        await ctx.PomperAsync();

        // Silence propagé à travers le renvoi
        // (re-vérification 2026-12-06) : SilentUpdate est
        // par thread — un scope ouvert en arrière-plan ne
        // rendait pas le thread UI silencieux et le travail
        // renvoyé levait TagAdded (cascades de sauvegarde
        // sur un chargement silencieux en masse). Le renvoi
        // capture IsSilent côté appelant et rouvre un
        // scope dans le délégué UI.
        int ajoutsSilencieux = 0;
        void SurAjoutSilencieux(object? s2, TagEventArgs e2) => ajoutsSilencieux++;
        tb.TagAdded += SurAjoutSilencieux;
        bool ajouteSilencieux = await Task.Run(() =>
        {
            using (SilentUpdate.Begin())
                return tb.TryAddTag("silencieux");
        });
        await ctx.PomperAsync();
        ctx.Verifier(ajouteSilencieux && tb.Tags.Contains("silencieux"),
            "TagBox silence arrière-plan : ajout silencieux non appliqué");
        ctx.VerifierEgal(0, ajoutsSilencieux,
            "TagBox silence arrière-plan : TagAdded levé malgré le scope silencieux de l'appelant");
        ctx.Verifier(!SilentUpdate.IsSilent,
            "TagBox silence arrière-plan : scope silencieux resté ouvert sur le thread UI après le renvoi");
        tb.TagAdded -= SurAjoutSilencieux;
        while (tb.Tags.Count > 0) tb.RemoveTag(tb.Tags[0]);
        saisie.Text = string.Empty;
        await ctx.PomperAsync();
        ctx.Journal("TagBox : silence de l'appelant propagé à travers le renvoi (aucun TagAdded).");

        // =============================================================
        // 5) Collage Excel + bornage avant split (lot 3B).
        // =============================================================
        ctx.VerifierEgal(8192, saisie.MaxLength, "TagBox : MaxLength du champ de saisie (lot 3B)");

        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            await CollerAsync(ctx, saisie, "a\tb\r\nc");
            ctx.VerifierEgal(3, tb.Tags!.Count, "TagBox : collage Excel converti en 3 tags");
            ctx.VerifierEgal("", saisie.Text, "TagBox : champ vidé après collage Excel");
            tb.Tags.Clear();
            await ctx.PomperAsync();

            // Morceau géant : le plafond des refusés casse avant
            // « ok », sans matérialiser le morceau (sémantique lot 2C).
            await CollerAsync(ctx, saisie, new string('x', 200000) + ",ok");
            ctx.VerifierEgal(0, tb.Tags.Count, "TagBox : morceau de 200 000 casse le lot avant « ok »");
            ctx.VerifierEgal("", saisie.Text, "TagBox : morceau géant non remis dans le champ");

            // Morceau de 5 000 : refusé (> 1024) mais gardé dans le
            // champ, « ok » ajouté.
            await CollerAsync(ctx, saisie, new string('y', 5000) + ",ok");
            ctx.VerifierEgal(1, tb.Tags.Count, "TagBox : « ok » ajouté après morceau refusé");
            ctx.VerifierEgal(5000, saisie.Text.Length, "TagBox : morceau refusé de 5 000 gardé dans le champ");
            saisie.Text = "";
            tb.Tags.Clear();
            await ctx.PomperAsync();

            // Sans séparateur : collage ordinaire borné par MaxLength.
            await CollerAsync(ctx, saisie, new string('z', 50000));
            ctx.VerifierEgal(8192, saisie.Text.Length, "TagBox : collage sans séparateur borné à 8192 (MaxLength)");
            ctx.VerifierEgal(0, tb.Tags.Count, "TagBox : aucun tag créé sans séparateur");
            saisie.Text = "";
            await ctx.PomperAsync();
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
        ctx.Journal("TagBox : collage Excel + bornage avant split prouvés au runtime");

        // =============================================================
        // 6) Bindings scrollbar, focus, désactivé, Néon, badge.
        // =============================================================
        tb.ScrollBarThumbBrush = Brushes.Red;
        tb.ScrollBarWidth = 20;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.Red, defilement!.ScrollBarThumbBrush, "TagBox : ScrollBarThumbBrush -> PART_TagsScroll");
        ctx.VerifierEgal(20.0, defilement.ScrollBarWidth, "TagBox : ScrollBarWidth -> PART_TagsScroll");

        bool triggerFocus = tb.Template!.Triggers.OfType<Trigger>()
            .Any(t => t.Property == UIElement.IsKeyboardFocusWithinProperty
                && t.Setters.OfType<Setter>().Any(s => s.TargetName == "PART_GlowBorder"));
        ctx.Verifier(triggerFocus, "TagBox : trigger focus absent du template XAML");
        saisie.Focus();
        await ctx.PomperAsync();
        if (tb.IsKeyboardFocusWithin)
            ctx.VerifierEgal(Brushes.Blue, bordure!.BorderBrush, "TagBox focus : bordure FocusedBorderBrush");
        else
            ctx.Journal("TagBox : focus système non forcé, preuve structurelle ci-dessus");

        tb.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.5, racine!.Opacity, "TagBox désactivé : opacité 0,5 sur PART_RootGrid");
        tb.IsEnabled = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, racine.Opacity, "TagBox réactivé : opacité 1");

        tb.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(bordure!.Effect != null && tb.Effect == null, "TagBox Néon : effet sur PART_GlowBorder seulement");
        tb.Neon = false;

        // Même contrat BadgeHelper que TPL-09 : pastille attachée
        // dès OnApplyTemplate, présence + visibilité prouvées.
        Border? badge = racine.Children.OfType<Border>()
            .FirstOrDefault(b => !b.IsHitTestVisible && b.Child is TextBlock);
        ctx.Verifier(badge != null && badge.Visibility != Visibility.Visible,
            "TagBox badge sans texte : pastille présente et masquée");
        tb.BadgeText = "2";
        await ctx.PomperAsync();
        ctx.Verifier(badge!.Visibility == Visibility.Visible,
            "TagBox badge : pastille visible avec BadgeText");
        tb.BadgeText = null;
        await ctx.PomperAsync();
        ctx.Verifier(badge!.Visibility != Visibility.Visible, "TagBox badge retiré : masqué");
        ctx.Journal("TagBox : scrollbar, focus, désactivé, Néon, badge OK");

        // =============================================================
        // 7) Restylage SANS BasedOn : pastilles dans le nouveau panneau.
        // =============================================================
        var tb2 = new TagBoxCustom { Width = 320, Watermark = "Tags ici" };
        var styleSansBase = new Style(typeof(TagBoxCustom));
        styleSansBase.Setters.Add(new Setter(Control.TemplateProperty, TemplateTagBoxPerso()));
        tb2.Style = styleSansBase;
        panneau.Children.Add(tb2);
        await ctx.PomperAsync();
        tb2.UpdateLayout();

        Grid? racine2 = ValAide.Partie<Grid>(tb2, "PART_RootGrid");
        WrapPanel? panneau2 = ValAide.Partie<WrapPanel>(tb2, "PART_TagsPanel");
        TextBox? saisie2 = ValAide.Partie<TextBox>(tb2, "PART_InputBox");
        TextBlock? aide2 = ValAide.Partie<TextBlock>(tb2, "PART_Watermark");
        ctx.Verifier(racine2 != null && panneau2 != null && saisie2 != null && aide2 != null,
            "TagBox restylé sans BasedOn : parties introuvables");
        ctx.Verifier(racine2!.Background is SolidColorBrush fond2 && fond2.Color == Colors.LightYellow,
            "TagBox restylé sans BasedOn : le template consommateur n'a pas remplacé le défaut");
        ctx.Verifier(tb2.TryAddTag("restylé"), "TagBox restylé : TryAddTag refusé");
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, panneau2!.Children.Count, "TagBox restylé : pastille rendue dans le nouveau panneau");
        ctx.VerifierEgal(Visibility.Collapsed, aide2!.Visibility, "TagBox restylé : watermark masqué après ajout");
        saisie2!.Text = "clavier";
        ctx.Verifier(ValAide.LeverTouche(saisie2, Key.Return, preview: true), "TagBox restylé : Entrée non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, tb2.Tags!.Count, "TagBox restylé : clavier piloté par le nouveau PART_InputBox");
        // Badge sur la nouvelle racine (round 4) : même contrat
        // que Numeric (attaché dès OnApplyTemplate, masqué sans
        // texte) — présence + affichage prouvés, pas un compte
        // d'enfants qui grandit.
        Border? badge2 = racine2.Children.OfType<Border>()
            .FirstOrDefault(b => b.Child is TextBlock);
        ctx.Verifier(badge2 != null, "TagBox restylé : badge absent de la nouvelle racine");
        ctx.VerifierEgal(Visibility.Collapsed, badge2!.Visibility, "TagBox restylé : badge visible avant BadgeText");
        int enfants2 = racine2.Children.Count;
        tb2.BadgeText = "5";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, badge2.Visibility, "TagBox restylé : badge attaché à la nouvelle racine");
        ctx.VerifierEgal("5", (badge2.Child as TextBlock)?.Text ?? "", "TagBox restylé : texte du badge");
        ctx.VerifierEgal(enfants2, racine2.Children.Count, "TagBox restylé : badge en double sur la racine");
        ctx.Journal("TagBox restylé sans BasedOn : défaut remplacé, code pilote le nouveau template (standard WPF)");

        // =============================================================
        // 8) Sans parties : données intactes, aucun crash.
        // =============================================================
        var tb3 = new TagBoxCustom();
        var styleVide = new Style(typeof(TagBoxCustom));
        styleVide.Setters.Add(new Setter(Control.TemplateProperty,
            new ControlTemplate(typeof(TagBoxCustom)) { VisualTree = new FrameworkElementFactory(typeof(Grid)) }));
        tb3.Style = styleVide;
        panneau.Children.Add(tb3);
        await ctx.PomperAsync();
        tb3.UpdateLayout();
        ctx.Verifier(tb3.TryAddTag("solo"), "TagBox sans parties : TryAddTag refusé à tort");
        ctx.VerifierEgal(2, tb3.AddTagsFromText("a,b"), "TagBox sans parties : AddTagsFromText");
        ctx.VerifierEgal(3, tb3.Tags!.Count, "TagBox sans parties : données présentes sans rendu");
        tb3.Neon = true;
        tb3.BadgeText = "x";
        await ctx.PomperAsync();
        ctx.Verifier(tb3.Effect != null, "TagBox sans parties : Néon en repli sur le contrôle");
        ctx.Verifier(double.IsFinite(tb3.DesiredSize.Width), "TagBox sans parties : taille non finie");
        ctx.Journal("TPL-10 terminé : parité template TagBox + collage borné lot 3B prouvés.");
    }

    // Colle un texte dans le champ via le presse-papiers réel
    // (chemin TextEditor complet : DataObject.Pasting -> handler).
    private static async Task CollerAsync(ContexteScenario ctx, TextBox saisie, string texte)
    {
        var donnees = new DataObject();
        donnees.SetText(texte);
        await SecEAide.PoserPressePapiersAsync(ctx, donnees);
        saisie.Focus();
        saisie.CaretIndex = saisie.Text.Length;
        await ctx.PomperAsync();
        saisie.Paste();
        await ctx.PomperAsync();
    }

    private static T? TrouverDescendant<T>(DependencyObject racine, Func<T, bool> predicat) where T : DependencyObject
    {
        int n = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < n; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is T candidat && predicat(candidat)) return candidat;
            T? trouve = TrouverDescendant(enfant, predicat);
            if (trouve != null) return trouve;
        }
        return null;
    }

    // Template consommateur TagBox : mêmes parties PART_, fond
    // jaune sur la racine, champ dans le panneau (contrat).
    private static ControlTemplate TemplateTagBoxPerso()
    {
        var racine = new FrameworkElementFactory(typeof(Grid));
        racine.Name = "PART_RootGrid";
        racine.SetValue(Panel.BackgroundProperty, Brushes.LightYellow);

        var bordure = new FrameworkElementFactory(typeof(Border));
        bordure.Name = "PART_GlowBorder";
        racine.AppendChild(bordure);

        var aide = new FrameworkElementFactory(typeof(TextBlock));
        aide.Name = "PART_Watermark";
        racine.AppendChild(aide);

        var defilement = new FrameworkElementFactory(typeof(ScrollViewerCustom));
        defilement.Name = "PART_TagsScroll";
        var panneauTags = new FrameworkElementFactory(typeof(WrapPanel));
        panneauTags.Name = "PART_TagsPanel";
        var saisie = new FrameworkElementFactory(typeof(TextBox));
        saisie.Name = "PART_InputBox";
        panneauTags.AppendChild(saisie);
        defilement.AppendChild(panneauTags);
        racine.AppendChild(defilement);

        return new ControlTemplate(typeof(TagBoxCustom)) { VisualTree = racine };
    }
}

// =====================================================================
// VAL-52 — TagBoxCustom : navigation clavier des pastilles (roving)
// =====================================================================
public sealed class Val52TagBoxRoving : ScenarioBase
{
    public override string Id => "VAL-52";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "TagBox : roving tabindex des pastilles (flèches, Suppr, frappe, RTL)";
    public override string Controle => "TagBoxCustom";
    public override string Description =>
        "D18 : pastilles focalisables avec une seule IsTabStop vraie (la dernière focalisée, sinon la " +
        "première) et bordure de focus par trigger IsKeyboardFocused (TagPillStyle). Champ -> flèche " +
        "gauche (curseur en début) -> dernière pastille -> flèche gauche -> précédente -> Suppr retire " +
        "le tag et focalise la voisine ; flèche droite depuis la dernière revient au champ (curseur " +
        "0) ; Backspace retire aussi ; frappe imprimable et virgule reviennent au champ en tapant ; " +
        "F2/Entrée reviennent au champ ; RTL inverse gauche/droite ; le X souris et l'ajout Entrée " +
        "restent intacts ; Suppr retire la pastille focalisée même en doublon (RemoveAt).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        var tb = new TagBoxCustom
        {
            Width = 340,
            Watermark = "Ajoute un tag",
            FocusedBorderBrush = Brushes.Blue,
            BorderBrush = Brushes.Gray,
        };
        panneau.Children.Add(tb);
        await ctx.PomperAsync();
        tb.UpdateLayout();

        WrapPanel? panneauTags = ValAide.Partie<WrapPanel>(tb, "PART_TagsPanel");
        TextBox? saisie = ValAide.Partie<TextBox>(tb, "PART_InputBox");
        ctx.Verifier(panneauTags != null && saisie != null, "TagBox roving : parties PART_ introuvables");

        List<Border> Pastilles() => panneauTags!.Children.OfType<Border>().ToList();
        int IndexTabStop() => Pastilles().FindIndex(p => KeyboardNavigation.GetIsTabStop(p));
        void VerifierTabstopUnique(int indexAttendu, string quoi)
        {
            List<Border> pastilles = Pastilles();
            int nombre = pastilles.Count(p => KeyboardNavigation.GetIsTabStop(p));
            ctx.VerifierEgal(pastilles.Count == 0 ? 0 : 1, nombre, $"{quoi} : nombre de pastilles IsTabStop");
            if (pastilles.Count > 0)
                ctx.VerifierEgal(indexAttendu, IndexTabStop(), $"{quoi} : index de la pastille IsTabStop");
        }

        ctx.Verifier(tb.TryAddTag("un"), "TagBox roving : TryAddTag un refusé");
        ctx.Verifier(tb.TryAddTag("deux"), "TagBox roving : TryAddTag deux refusé");
        ctx.Verifier(tb.TryAddTag("trois"), "TagBox roving : TryAddTag trois refusé");
        await ctx.PomperAsync();
        tb.UpdateLayout();

        // --- Structure : focalisables, tabstop unique, style de focus ---
        List<Border> pastilles = Pastilles();
        ctx.VerifierEgal(3, pastilles.Count, "TagBox roving : 3 pastilles rendues");
        ctx.Verifier(pastilles.All(p => p.Focusable), "TagBox roving : pastille non focalisable");
        VerifierTabstopUnique(0, "TagBox roving initial");
        bool triggerFocus = pastilles[0].Style?.Triggers.OfType<Trigger>()
            .Any(tr => tr.Property == UIElement.IsKeyboardFocusedProperty) == true;
        ctx.Verifier(triggerFocus, "TagBox roving : trigger IsKeyboardFocused absent du style des pastilles (TagPillStyle)");
        ctx.VerifierEgal(new Thickness(1), pastilles[0].BorderThickness, "TagBox roving : bordure de focus non réservée (1 px)");
        ctx.Journal("TagBox roving : structure (Focusable, tabstop unique, trigger focus) OK");

        // --- Focus réel si la fenêtre l'accorde ; sinon preuves tabstop ---
        saisie!.Focus();
        await ctx.PomperAsync();
        bool focusReel = saisie.IsKeyboardFocused;
        ctx.Journal(focusReel
            ? "TagBox roving : focus clavier réel accordé, assertions de focus actives"
            : "TagBox roving : focus système non forcé, assertions limitées au tabstop et à la structure");
        void ExigerFocus(bool condition, string quoi) { if (focusReel) ctx.Verifier(condition, quoi); }

        // --- Champ -> flèche gauche -> dernière pastille ---
        saisie.Text = "";
        saisie.CaretIndex = 0;
        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Left, preview: true), "TagBox roving : flèche gauche non levée sur le champ");
        await ctx.PomperAsync();
        pastilles = Pastilles();
        VerifierTabstopUnique(2, "TagBox roving champ->gauche");
        ExigerFocus(pastilles[2].IsKeyboardFocused, "TagBox roving : pastille 3 non focalisée après flèche gauche");
        if (focusReel)
        {
            ctx.VerifierEgal(Brushes.Blue, pastilles[2].BorderBrush, "TagBox roving : bordure de focus (FocusedBorderBrush) absente sur pastille focalisée");
            ctx.Verifier(pastilles[0].BorderBrush is SolidColorBrush repos && repos.Color.A == 0,
                "TagBox roving : bordure d'une pastille au repos non transparente");
        }

        // --- Flèche gauche -> pastille 2, flèche droite -> retour pastille 3 ---
        ctx.Verifier(ValAide.LeverTouche(pastilles[2], Key.Left, preview: true), "TagBox roving : flèche gauche non levée sur pastille 3");
        await ctx.PomperAsync();
        VerifierTabstopUnique(1, "TagBox roving pastille3->gauche");
        ExigerFocus(Pastilles()[1].IsKeyboardFocused, "TagBox roving : pastille 2 non focalisée");
        ctx.Verifier(ValAide.LeverTouche(Pastilles()[1], Key.Right, preview: true), "TagBox roving : flèche droite non levée sur pastille 2");
        await ctx.PomperAsync();
        VerifierTabstopUnique(2, "TagBox roving pastille2->droite");
        ExigerFocus(Pastilles()[2].IsKeyboardFocused, "TagBox roving : pastille 3 non refocalisée");
        ctx.Verifier(ValAide.LeverTouche(Pastilles()[2], Key.Left, preview: true), "TagBox roving : flèche gauche (retour) non levée");
        await ctx.PomperAsync();
        VerifierTabstopUnique(1, "TagBox roving retour pastille 2");

        // --- Suppr sur pastille 2 : tag retiré, focus voisine (trois) ---
        ctx.Verifier(ValAide.LeverTouche(Pastilles()[1], Key.Delete, preview: true), "TagBox roving : Suppr non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, tb.Tags!.Count, "TagBox roving : Suppr n'a pas retiré le tag");
        ctx.VerifierEgal("un", tb.Tags[0], "TagBox roving : premier tag après Suppr");
        ctx.VerifierEgal("trois", tb.Tags[1], "TagBox roving : tag restant après Suppr");
        VerifierTabstopUnique(1, "TagBox roving après Suppr");
        ExigerFocus(Pastilles()[1].IsKeyboardFocused, "TagBox roving : voisine (trois) non focalisée après Suppr");

        // --- Flèche droite depuis la dernière : retour au champ, curseur 0 ---
        ctx.Verifier(ValAide.LeverTouche(Pastilles()[1], Key.Right, preview: true), "TagBox roving : flèche droite (dernière) non levée");
        await ctx.PomperAsync();
        ExigerFocus(saisie.IsKeyboardFocused, "TagBox roving : champ non refocalisé depuis la dernière pastille");
        ctx.VerifierEgal(0, saisie.CaretIndex, "TagBox roving : curseur non ramené en début de champ");

        // --- Backspace sur pastille : retire, focus précédente ---
        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Left, preview: true), "TagBox roving : flèche gauche (Backspace) non levée");
        await ctx.PomperAsync();
        VerifierTabstopUnique(1, "TagBox roving avant Backspace");
        ctx.Verifier(ValAide.LeverTouche(Pastilles()[1], Key.Back, preview: true), "TagBox roving : Backspace non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, tb.Tags.Count, "TagBox roving : Backspace n'a pas retiré le tag");
        ctx.VerifierEgal("un", tb.Tags[0], "TagBox roving : tag restant après Backspace");
        VerifierTabstopUnique(0, "TagBox roving après Backspace");
        ExigerFocus(Pastilles()[0].IsKeyboardFocused, "TagBox roving : précédente (un) non focalisée après Backspace");

        // --- Frappe imprimable sur pastille : retour champ + caractère tapé ---
        ctx.Verifier(LeverTexte(Pastilles()[0], "x"), "TagBox roving : frappe x non levée");
        await ctx.PomperAsync();
        ExigerFocus(saisie.IsKeyboardFocused, "TagBox roving : champ non focalisé après frappe sur pastille");
        ctx.VerifierEgal("x", saisie.Text, "TagBox roving : caractère x non tapé dans le champ");
        saisie.Text = "";

        // --- F2 puis Entrée sur pastille : retour au champ ---
        saisie.CaretIndex = 0;
        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Left, preview: true), "TagBox roving : flèche gauche (F2) non levée");
        await ctx.PomperAsync();
        ctx.Verifier(ValAide.LeverTouche(Pastilles()[0], Key.F2, preview: true), "TagBox roving : F2 non levée");
        await ctx.PomperAsync();
        ExigerFocus(saisie.IsKeyboardFocused, "TagBox roving : champ non focalisé après F2");
        saisie.CaretIndex = 0;
        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Left, preview: true), "TagBox roving : flèche gauche (Entrée) non levée");
        await ctx.PomperAsync();
        ctx.Verifier(ValAide.LeverTouche(Pastilles()[0], Key.Return, preview: true), "TagBox roving : Entrée non levée sur pastille");
        await ctx.PomperAsync();
        ExigerFocus(saisie.IsKeyboardFocused, "TagBox roving : champ non focalisé après Entrée sur pastille");

        // --- Virgule sur pastille : valide le texte du champ ---
        saisie.Text = "abc";
        saisie.CaretIndex = 0;
        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Left, preview: true), "TagBox roving : flèche gauche (virgule) non levée");
        await ctx.PomperAsync();
        ctx.Verifier(LeverTexte(Pastilles()[0], ","), "TagBox roving : virgule non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, tb.Tags.Count, "TagBox roving : virgule sur pastille n'a pas validé le tag");
        ctx.VerifierEgal("abc", tb.Tags[1], "TagBox roving : tag validé par virgule sur pastille");
        ctx.VerifierEgal("", saisie.Text, "TagBox roving : champ non vidé après virgule sur pastille");
        VerifierTabstopUnique(0, "TagBox roving après virgule");

        // --- RTL : gauche/droite inversées ---
        tb.FlowDirection = FlowDirection.RightToLeft;
        saisie.Focus();
        await ctx.PomperAsync();
        saisie.CaretIndex = 0;
        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Right, preview: true), "TagBox roving RTL : flèche droite non levée");
        await ctx.PomperAsync();
        VerifierTabstopUnique(1, "TagBox roving RTL champ->droite");
        ExigerFocus(Pastilles()[1].IsKeyboardFocused, "TagBox roving RTL : dernière pastille non focalisée");
        ctx.Verifier(ValAide.LeverTouche(Pastilles()[1], Key.Left, preview: true), "TagBox roving RTL : flèche gauche non levée");
        await ctx.PomperAsync();
        ExigerFocus(saisie.IsKeyboardFocused, "TagBox roving RTL : champ non refocalisé");
        tb.FlowDirection = FlowDirection.LeftToRight;
        await ctx.PomperAsync();

        // --- X souris intact : retire et refocalise le champ ---
        Button? boutonX = TrouverBouton(Pastilles()[0]);
        ctx.Verifier(boutonX != null, "TagBox roving : bouton X introuvable");
        boutonX!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, tb.Tags.Count, "TagBox roving : clic X n'a pas retiré le tag");
        ctx.VerifierEgal("abc", tb.Tags[0], "TagBox roving : tag restant après clic X");
        ExigerFocus(saisie.IsKeyboardFocused, "TagBox roving : champ non refocalisé après clic X");
        VerifierTabstopUnique(0, "TagBox roving après clic X");

        // --- Ajout Entrée intact ---
        saisie.Text = "nouveau";
        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Return, preview: true), "TagBox roving : Entrée champ non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, tb.Tags.Count, "TagBox roving : Entrée n'ajoute plus le tag");
        ctx.VerifierEgal("nouveau", tb.Tags[1], "TagBox roving : tag ajouté par Entrée");
        VerifierTabstopUnique(0, "TagBox roving après ajout Entrée");

        // --- Doublon : Suppr retire la pastille focalisée, pas la 1re occurrence ---
        tb.AllowDuplicates = true;
        ctx.Verifier(tb.TryAddTag("abc"), "TagBox roving : doublon abc refusé");
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, tb.Tags.Count, "TagBox roving : doublon non ajouté");
        saisie.CaretIndex = 0;
        ctx.Verifier(ValAide.LeverTouche(saisie, Key.Left, preview: true), "TagBox roving : flèche gauche (doublon) non levée");
        await ctx.PomperAsync();
        VerifierTabstopUnique(2, "TagBox roving doublon focalisé");
        ctx.Verifier(ValAide.LeverTouche(Pastilles()[2], Key.Delete, preview: true), "TagBox roving : Suppr doublon non levée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, tb.Tags.Count, "TagBox roving : Suppr doublon n'a pas retiré");
        ctx.VerifierEgal("abc", tb.Tags[0], "TagBox roving : première occurrence retirée à tort (RemoveTag par valeur ?)");
        ctx.VerifierEgal("nouveau", tb.Tags[1], "TagBox roving : ordre après Suppr doublon");
        VerifierTabstopUnique(1, "TagBox roving après Suppr doublon");

        ctx.Journal("VAL-52 : roving (flèches, Suppr/Backspace, frappe, F2/Entrée, virgule, RTL, X, doublon) vérifié.");
    }

    // Lève un PreviewTextInput avec le texte donné (frappe simulée).
    internal static bool LeverTexte(UIElement cible, string texte)
    {
        PresentationSource? source = PresentationSource.FromVisual(cible);
        if (source == null) return false;
        var composition = new TextComposition(InputManager.Current, cible, texte);
        var args = new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
        {
            RoutedEvent = TextCompositionManager.PreviewTextInputEvent
        };
        cible.RaiseEvent(args);
        return true;
    }

    private static Button? TrouverBouton(DependencyObject racine)
    {
        int n = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < n; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is Button bouton) return bouton;
            Button? trouve = TrouverBouton(enfant);
            if (trouve != null) return trouve;
        }
        return null;
    }
}
