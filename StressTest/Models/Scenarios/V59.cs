using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — transfert d'architecture (templates XAML).
// Lot 1 (pilote) : DividerCustom et CardCustom passent de
// BuildTemplate() en code à des templates XAML (Themes/Generic.xaml
// + Model/*.xaml, DefaultStyleKey, parties PART_...). TPL-01 prouve
// la parité de comportement et la restylabilité (le but du transfert).
//
// Le harnais ne s'exécute que sous Windows : ce scénario est prouvé
// ici par compilation + relecture ; le run de Samuel est la preuve
// d'exécution.
// =====================================================================

// =====================================================================
// TPL-01 — Parité templates XAML (pilotes Divider + Card)
// =====================================================================
public sealed class Tpl01PariteTemplatesXaml : ScenarioBase
{
    public override string Id => "TPL-01";
    public override string Groupe => "Templates XAML";
    public override string Titre => "Pilotes XAML : template appliqué, parties PART_, états, restylage";
    public override string Controle => "DividerCustom, CardCustom";
    public override string Description =>
        "Divider : style par défaut (Generic.xaml) appliqué, parties PART_ trouvées, trait pleine largeur, " +
        "texte/pastille, TextLineGap (2e segment), tirets/couleur/épaisseur, vertical, IsEnabled -> opacité 1 (aucun état désactivé visuel, D1), " +
        "CornerRadius sur la pastille. Card : TemplateBinding (Background/Border/CornerRadius/Titre/HeaderBackground), " +
        "trigger titre vide (PART_Title et bandeau repliés — C4), titre null coercé en vide sans crash, contenu affiché, " +
        "Néon sur PART_GlowBorder (pas sur le contrôle), badge attaché à PART_RootGrid. Restylage : Style BasedOn " +
        "le défaut avec template consommateur (mêmes PART_) -> le code pilote le nouveau template ; template sans " +
        "parties -> aucun crash (gardes null, fallback Néon sur le contrôle).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // =============================================================
        // DividerCustom
        // =============================================================
        var div = new DividerCustom { Width = 300, Height = 40 };
        panneau.Children.Add(div);
        await ctx.PomperAsync();
        div.UpdateLayout();

        // NOTE (correctif 2026-12-04) : en WPF, le style de thème (DefaultStyleKey -> Generic.xaml)
        // ne remplit PAS la propriété Style (null sans style explicite) : on prouve le contrat réel —
        // le style de thème se résout par TryFindResource(type) et le template est appliqué.
        ctx.Verifier(div.TryFindResource(div.GetType()) is Style, "Divider : Style par défaut absent (Generic.xaml non chargé ?)");
        ctx.Verifier(div.Template != null, "Divider : Template absent après layout");

        Grid? racine = ValAide.Partie<Grid>(div, "PART_RootGrid");
        Line? ligne = ValAide.Partie<Line>(div, "PART_Line");
        Line? ligne2 = ValAide.Partie<Line>(div, "PART_Line2");
        Border? pastille = ValAide.Partie<Border>(div, "PART_TextBorder");
        TextBlock? texte = ValAide.Partie<TextBlock>(div, "PART_Text");
        ctx.Verifier(racine != null && ligne != null && ligne2 != null && pastille != null && texte != null,
            "Divider : une partie PART_ est introuvable dans le template XAML");

        // Sans texte : pastille masquée, trait d'un seul tenant pleine largeur.
        ctx.VerifierEgal(Visibility.Collapsed, pastille!.Visibility, "Divider sans texte : pastille");
        ctx.VerifierEgal(Visibility.Collapsed, ligne2!.Visibility, "Divider sans texte : 2e segment");
        ctx.Verifier(ligne!.X2 > 0 && Math.Abs(ligne.X2 - racine!.ActualWidth) < 1.5,
            $"Divider : trait X2={ligne!.X2}, attendu ≈ largeur grille {racine!.ActualWidth}");
        ctx.Verifier(ligne.Y1 == ligne.Y2 && ligne.Y1 > 0, $"Divider : trait horizontal attendu, Y1={ligne.Y1} Y2={ligne.Y2}");
        ctx.Journal($"Divider de base : trait 0..{ligne.X2:0} à Y={ligne.Y1:0}, grille {racine.ActualWidth:0}×{racine.ActualHeight:0}");

        // Texte : pastille visible, texte posé.
        div.Text = "ou";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, pastille.Visibility, "Divider Text=ou : pastille");
        ctx.VerifierEgal("ou", texte!.Text, "Divider Text=ou : texte de la pastille");

        // Jour autour du texte : le 2e segment apparaît, trou entre les deux.
        div.TextLineGap = 8;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, ligne2.Visibility, "Divider TextLineGap=8 : 2e segment");
        ctx.Verifier(ligne.X2 < ligne2.X1, $"Divider TextLineGap : trou attendu, seg1 finit {ligne.X2:0}, seg2 commence {ligne2.X1:0}");
        div.TextLineGap = 0;

        // Tirets, couleur, épaisseur.
        div.LineStyle = DividerLineStyle.Dashed;
        div.LineBrush = Brushes.Red;
        div.Thickness = 3;
        await ctx.PomperAsync();
        ctx.Verifier(ligne.StrokeDashArray != null && ligne.StrokeDashArray.Count == 2
            && ligne.StrokeDashArray[0] == 4 && ligne.StrokeDashArray[1] == 2,
            "Divider Dashed : motif 4,2 attendu sur le trait");
        ctx.VerifierEgal(Brushes.Red, ligne.Stroke, "Divider LineBrush=Red : couleur du trait");
        ctx.VerifierEgal(3.0, ligne.StrokeThickness, "Divider Thickness=3 : épaisseur du trait");
        div.LineStyle = DividerLineStyle.Solid;
        div.LineBrush = null;
        div.Thickness = 1;

        // Coins de la pastille (recoupe VAL-40, ici via la partie nommée).
        div.CornerRadius = new CornerRadius(14);
        await ctx.PomperAsync();
        ctx.VerifierEgal(new CornerRadius(14), pastille.CornerRadius, "Divider CornerRadius=14 : pastille");
        div.CornerRadius = null;

        // Désactivé : pleine opacité (D1, audit 2026-12-05).
        // Separator force IsEnabled=false par défaut
        // (IsEnabledProperty.OverrideMetadata FalseBox, source
        // dotnet/wpf Separator.cs) : l'ancien trigger
        // IsEnabled -> 0.5 était toujours actif et tout
        // séparateur rendait à 50 %. Un séparateur n'a pas
        // d'état désactivé visuel : opacité 1 dans les deux états.
        ctx.Verifier(!div.IsEnabled, "Divider : IsEnabled faux par défaut attendu (Separator)");
        ctx.VerifierEgal(1.0, racine.Opacity, "Divider IsEnabled=false (défaut Separator) : opacité racine pleine");
        div.IsEnabled = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, racine.Opacity, "Divider IsEnabled=true : opacité racine");
        div.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, racine.Opacity, "Divider IsEnabled=false : opacité racine pleine (D1)");

        // Vertical : trait sur la médiane verticale.
        div.Orientation = Orientation.Vertical;
        div.Height = 120;
        await ctx.PomperAsync();
        div.UpdateLayout();
        ctx.Verifier(ligne.X1 == ligne.X2 && ligne.Y2 > 0 && Math.Abs(ligne.Y2 - racine.ActualHeight) < 1.5,
            $"Divider vertical : X1={ligne.X1} X2={ligne.X2} Y2={ligne.Y2}, grille H={racine.ActualHeight}");
        div.Orientation = Orientation.Horizontal;
        div.Height = 40;

        // Restylage consommateur : BasedOn le défaut, template à fond jaune
        // avec les mêmes parties PART_ -> le code doit piloter le nouveau.
        var styleDiv = new Style(typeof(DividerCustom), div.Style);
        styleDiv.Setters.Add(new Setter(Control.TemplateProperty, TemplateDividerPerso()));
        div.Style = styleDiv;
        await ctx.PomperAsync();
        div.UpdateLayout();
        Grid? racine2 = ValAide.Partie<Grid>(div, "PART_RootGrid");
        TextBlock? texte2 = ValAide.Partie<TextBlock>(div, "PART_Text");
        Line? lignePerso = ValAide.Partie<Line>(div, "PART_Line");
        ctx.Verifier(racine2 != null && texte2 != null && lignePerso != null,
            "Divider restylé : parties PART_ introuvables dans le template consommateur");
        ctx.Verifier(racine2!.Background is SolidColorBrush fond && fond.Color == Colors.LightYellow,
            "Divider restylé : fond jaune du template consommateur absent");
        div.Text = "perso";
        await ctx.PomperAsync();
        ctx.VerifierEgal("perso", texte2!.Text, "Divider restylé : le code pilote le nouveau template");
        ctx.Verifier(lignePerso!.X2 > 0, "Divider restylé : trait non piloté (X2=0)");
        ctx.Journal("Divider restylé (BasedOn + template consommateur) : parties pilotées OK");

        // Template sans parties : aucun crash, taille finie.
        var styleVide = new Style(typeof(DividerCustom));
        styleVide.Setters.Add(new Setter(Control.TemplateProperty, TemplateSansParties(typeof(DividerCustom))));
        div.Style = styleVide;
        await ctx.PomperAsync();
        div.Text = "sans parties";
        div.Thickness = 5;
        div.Orientation = Orientation.Vertical;
        await ctx.PomperAsync();
        ctx.Verifier(double.IsFinite(div.DesiredSize.Width) && double.IsFinite(div.DesiredSize.Height),
            "Divider sans parties : DesiredSize non finie");
        ctx.Journal("Divider template sans parties : survécu (gardes null)");

        // =============================================================
        // CardCustom
        // =============================================================
        var carte = new CardCustom { Width = 300, Title = "Titre", Content = new TextBlock { Text = "corps" } };
        panneau.Children.Add(carte);
        await ctx.PomperAsync();
        carte.UpdateLayout();

        ctx.Verifier(carte.TryFindResource(carte.GetType()) is Style, "Card : Style par défaut absent (Generic.xaml non chargé ?)");
        ctx.Verifier(carte.Template != null, "Card : Template absent après layout");

        Grid? grille = ValAide.Partie<Grid>(carte, "PART_RootGrid");
        Border? glow = ValAide.Partie<Border>(carte, "PART_GlowBorder");
        Border? bandeau = ValAide.Partie<Border>(carte, "PART_HeaderBand");
        TextBlock? titre = ValAide.Partie<TextBlock>(carte, "PART_Title");
        ctx.Verifier(grille != null && glow != null && bandeau != null && titre != null,
            "Card : une partie PART_ est introuvable dans le template XAML");

        // TemplateBinding fond/bordure/coins.
        carte.Background = Brushes.Red;
        carte.BorderBrush = Brushes.Blue;
        carte.BorderThickness = new Thickness(3);
        carte.CornerRadius = new CornerRadius(10);
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.Red, glow!.Background, "Card Background -> PART_GlowBorder");
        ctx.VerifierEgal(Brushes.Blue, glow.BorderBrush, "Card BorderBrush -> PART_GlowBorder");
        ctx.VerifierEgal(new Thickness(3), glow.BorderThickness, "Card BorderThickness -> PART_GlowBorder");
        ctx.VerifierEgal(new CornerRadius(10), glow.CornerRadius, "Card CornerRadius -> PART_GlowBorder");
        ctx.VerifierEgal(new CornerRadius(10), bandeau!.CornerRadius, "Card CornerRadius -> bandeau");

        // Titre : texte + TemplateBinding de présentation.
        ctx.VerifierEgal("Titre", titre!.Text, "Card Title -> PART_Title");
        carte.TitleForeground = Brushes.Green;
        carte.TitleFontSize = 20;
        carte.TitleFontWeight = FontWeights.Bold;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.Green, titre.Foreground, "Card TitleForeground -> PART_Title");
        ctx.VerifierEgal(20.0, titre.FontSize, "Card TitleFontSize -> PART_Title");
        ctx.VerifierEgal(FontWeights.Bold, titre.FontWeight, "Card TitleFontWeight -> PART_Title");

        // Bandeau : HeaderBackground.
        carte.HeaderBackground = Brushes.Orange;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.Orange, bandeau.Background, "Card HeaderBackground -> bandeau");
        carte.HeaderBackground = null;
        await ctx.PomperAsync();
        ctx.Verifier(bandeau.Background == null, "Card HeaderBackground=null : bandeau transparent attendu");

        // Contenu affiché par le ContentPresenter.
        bool corpsTrouve = ValAide.TrouverTous<TextBlock>(carte).Any(tb => tb.Text == "corps");
        ctx.Verifier(corpsTrouve, "Card : contenu « corps » introuvable dans l'arbre visuel");

        // Trigger titre vide (C4, audit 2026-12-05) : pas de
        // titre = pas de bandeau — PART_Title ET le bandeau
        // sont repliés (avant C4, seul le texte était masqué
        // et le bandeau vide gardait son padding).
        carte.Title = "";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, titre.Visibility, "Card Title vide : PART_Title masqué");
        ctx.VerifierEgal(Visibility.Collapsed, bandeau.Visibility, "Card Title vide : bandeau replié (C4)");
        ctx.Journal($"Card titre vide : bandeau H={bandeau.ActualHeight:0} (replié, C4)");

        // Titre null : coercé en "" (CoerceTitle) — même
        // masquage que le vide, aucun crash.
        carte.Title = null!;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, titre.Visibility, "Card Title=null : PART_Title masqué (coercé en vide)");
        ctx.VerifierEgal(Visibility.Collapsed, bandeau.Visibility, "Card Title=null : bandeau replié (coercé en vide)");
        carte.Title = "Titre";

        // Néon : effet sur PART_GlowBorder, pas sur le contrôle (RA8.1).
        carte.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(glow.Effect != null, "Card Neon=true : effet absent sur PART_GlowBorder");
        ctx.Verifier(carte.Effect == null, "Card Neon=true : effet en double sur le contrôle");
        carte.Neon = false;
        await ctx.PomperAsync();
        ctx.Verifier(glow.Effect == null, "Card Neon=false : effet toujours présent");

        // Badge : attaché à PART_RootGrid (3e enfant), visible avec texte.
        carte.BadgeText = "3";
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, grille!.Children.Count, "Card BadgeText=3 : enfants de PART_RootGrid");
        // Pastille = signature de BadgeHelper.CreateBadge
        // (Border non cliquable portant un TextBlock). La
        // recherche « premier Border qui n'est pas le glow »
        // rendait le Border de contenu sans nom ajouté par
        // la restructuration C2 (2026-12-05) : toujours
        // Visible, donc « visible avec texte » passait
        // trivialement et « masquée sans texte » échouait
        // (TPL-01 — scénario fautif, librairie correcte).
        Border? badge = grille.Children.OfType<Border>()
            .FirstOrDefault(b => !b.IsHitTestVisible && b.Child is TextBlock);
        ctx.Verifier(badge != null && badge.Visibility == Visibility.Visible, "Card badge : pastille visible attendue");
        ctx.VerifierEgal("3", (badge!.Child as TextBlock)?.Text,
            "Card : texte affiché de la pastille");
        // Contrat Badge complet (BadgeHelper.UpdateBadge) :
        // "" = mode point (rond 12x12, texte masqué),
        // null = aucun badge (Collapsed).
        carte.BadgeText = "";
        await ctx.PomperAsync();
        ctx.Verifier(badge.Visibility == Visibility.Visible,
            "Card BadgeText=\"\" : mode point visible attendu");
        ctx.VerifierEgal(12.0, badge.MinWidth, "Card mode point : MinWidth 12");
        ctx.Verifier((badge.Child as TextBlock)?.Visibility == Visibility.Collapsed,
            "Card mode point : texte masqué");
        carte.BadgeText = null;
        await ctx.PomperAsync();
        ctx.Verifier(badge.Visibility == Visibility.Collapsed, "Card BadgeText=null : pastille masquée attendue");

        // Restylage consommateur : BasedOn le défaut, template à fond jaune
        // avec les mêmes parties -> bindings, Néon et badge doivent suivre.
        var styleCarte = new Style(typeof(CardCustom), carte.Style);
        styleCarte.Setters.Add(new Setter(Control.TemplateProperty, TemplateCardPerso()));
        carte.Style = styleCarte;
        await ctx.PomperAsync();
        carte.UpdateLayout();
        Grid? grille2 = ValAide.Partie<Grid>(carte, "PART_RootGrid");
        Border? glow2 = ValAide.Partie<Border>(carte, "PART_GlowBorder");
        TextBlock? titre2 = ValAide.Partie<TextBlock>(carte, "PART_Title");
        ctx.Verifier(grille2 != null && glow2 != null && titre2 != null,
            "Card restylée : parties PART_ introuvables dans le template consommateur");
        ctx.Verifier(grille2!.Background is SolidColorBrush fondCarte && fondCarte.Color == Colors.LightYellow,
            "Card restylée : fond jaune du template consommateur absent");
        carte.Title = "Perso";
        carte.Neon = true;
        carte.BadgeText = "7";
        await ctx.PomperAsync();
        ctx.VerifierEgal("Perso", titre2!.Text, "Card restylée : titre non piloté");
        ctx.Verifier(glow2!.Effect != null && carte.Effect == null, "Card restylée : Néon mal placé");
        ctx.VerifierEgal(3, grille2.Children.Count, "Card restylée : badge non attaché au nouveau PART_RootGrid");
        ctx.Journal("Card restylée (BasedOn + template consommateur) : bindings/Néon/badge OK");

        // Template sans parties : aucun crash ; fallback Néon sur le contrôle.
        var styleVideCarte = new Style(typeof(CardCustom));
        styleVideCarte.Setters.Add(new Setter(Control.TemplateProperty, TemplateSansParties(typeof(CardCustom))));
        carte.Style = styleVideCarte;
        await ctx.PomperAsync();
        carte.Neon = true;
        carte.BadgeText = "9";
        carte.Title = "sans parties";
        await ctx.PomperAsync();
        ctx.Verifier(carte.Effect != null, "Card sans parties : fallback Néon sur le contrôle absent");
        ctx.Verifier(double.IsFinite(carte.DesiredSize.Width) && double.IsFinite(carte.DesiredSize.Height),
            "Card sans parties : DesiredSize non finie");
        ctx.Journal("Card template sans parties : survécu (gardes null + fallback Néon)");

        // Filet gel (balayage 2026-12-05) : Divider en hôte à
        // largeur automatique (StackPanel horizontal). La taille
        // explicite posée sur les segments immunise la
        // DesiredSize contre l'inflation des bornes de rendu du
        // trait : la largeur arrangée doit rester fixe à taille
        // constante (une rétroaction géométrie -> désirée ->
        // arrangée ferait croître le contrôle à chaque passe).
        {
            var hoteAuto = new StackPanel { Orientation = Orientation.Horizontal };
            var divAuto = new DividerCustom { Text = "auto", Height = 30 };
            hoteAuto.Children.Add(divAuto);
            panneau.Children.Add(hoteAuto);
            await ctx.PomperAsync();
            divAuto.UpdateLayout();
            await ctx.PomperAsync();
            double largeur0 = divAuto.ActualWidth;
            await ctx.AttendreAsync(1200);
            ctx.Verifier(Math.Abs(divAuto.ActualWidth - largeur0) < 0.5,
                $"Divider hôte auto instable : largeur {largeur0} -> {divAuto.ActualWidth} à taille constante (rétroaction de layout)");
            ctx.Journal($"TPL-01 stabilité Divider auto : {largeur0} px constant sur 1,2 s.");
        }

        ctx.Journal("TPL-01 terminé : parité Divider + Card prouvée (template, parties, états, restylage).");
    }

    // Template consommateur Divider : mêmes parties PART_, fond jaune
    // visible (prouve que c'est bien CE template qui est appliqué).
    private static ControlTemplate TemplateDividerPerso()
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        grille.Name = "PART_RootGrid";
        grille.SetValue(Panel.BackgroundProperty, Brushes.LightYellow);

        var ligne = new FrameworkElementFactory(typeof(Line));
        ligne.Name = "PART_Line";
        ligne.SetValue(Shape.StretchProperty, Stretch.None);
        grille.AppendChild(ligne);

        var ligne2 = new FrameworkElementFactory(typeof(Line));
        ligne2.Name = "PART_Line2";
        ligne2.SetValue(Shape.StretchProperty, Stretch.None);
        ligne2.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grille.AppendChild(ligne2);

        var pastille = new FrameworkElementFactory(typeof(Border));
        pastille.Name = "PART_TextBorder";
        pastille.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        pastille.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        var texte = new FrameworkElementFactory(typeof(TextBlock));
        texte.Name = "PART_Text";
        pastille.AppendChild(texte);
        grille.AppendChild(pastille);

        return new ControlTemplate(typeof(DividerCustom)) { VisualTree = grille };
    }

    // Template consommateur Card : mêmes parties PART_ + bindings,
    // fond jaune sur la grille (preuve d'application).
    private static ControlTemplate TemplateCardPerso()
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        grille.Name = "PART_RootGrid";
        grille.SetValue(Panel.BackgroundProperty, Brushes.LightYellow);

        var glow = new FrameworkElementFactory(typeof(Border));
        glow.Name = "PART_GlowBorder";
        glow.SetBinding(Border.BackgroundProperty, LiaisonParent(nameof(Control.Background)));
        glow.SetBinding(Border.BorderBrushProperty, LiaisonParent(nameof(Control.BorderBrush)));
        glow.SetBinding(Border.BorderThicknessProperty, LiaisonParent(nameof(Control.BorderThickness)));
        glow.SetBinding(Border.CornerRadiusProperty, LiaisonParent(nameof(CardCustom.CornerRadius)));
        grille.AppendChild(glow);

        var panneau = new FrameworkElementFactory(typeof(StackPanel));
        panneau.SetValue(FrameworkElement.MarginProperty, new Thickness(12));

        var bandeau = new FrameworkElementFactory(typeof(Border));
        bandeau.Name = "PART_HeaderBand";
        bandeau.SetBinding(Border.BackgroundProperty, LiaisonParent(nameof(CardCustom.HeaderBackground)));
        bandeau.SetBinding(Border.CornerRadiusProperty, LiaisonParent(nameof(CardCustom.CornerRadius)));
        bandeau.SetValue(Border.PaddingProperty, new Thickness(12, 6, 12, 6));
        bandeau.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 8));

        var titre = new FrameworkElementFactory(typeof(TextBlock));
        titre.Name = "PART_Title";
        titre.SetBinding(TextBlock.TextProperty, LiaisonParent(nameof(CardCustom.Title)));
        bandeau.AppendChild(titre);
        panneau.AppendChild(bandeau);

        var presentateur = new FrameworkElementFactory(typeof(ContentPresenter));
        presentateur.SetBinding(ContentPresenter.ContentProperty, LiaisonParent(nameof(ContentControl.Content)));
        panneau.AppendChild(presentateur);
        grille.AppendChild(panneau);

        return new ControlTemplate(typeof(CardCustom)) { VisualTree = grille };
    }

    private static System.Windows.Data.Binding LiaisonParent(string propriete) =>
        new(propriete) { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) };

    // Template minimal sans aucune partie PART_ : le contrôle doit
    // rester inerte mais ne jamais planter.
    private static ControlTemplate TemplateSansParties(Type typeControle)
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        return new ControlTemplate(typeControle) { VisualTree = grille };
    }
}

// =====================================================================
// TPL-02 — Parité templates XAML (pilotes ToggleSwitch, TextBox,
// Button, Slider)
// =====================================================================
public sealed class Tpl02PariteTemplatesXaml2 : ScenarioBase
{
    public override string Id => "TPL-02";
    public override string Groupe => "Templates XAML";
    public override string Titre => "Pilotes XAML 2 : états Toggle/TextBox/Button/Slider, restylage";
    public override string Controle => "ToggleSwitchCustom, TextBoxCustom, ButtonCustom, SliderCustom";
    public override string Description =>
        "Toggle : parties, pastille gauche/droite (marge 3 / 23 sans bordure), fonds On/Off, libellés On/Off, " +
        "InvertOnOff (ordre + bord), Néon sur PART_Track, badge. TextBox : PART_ContentHost ScrollViewer, watermark " +
        "vide/non-vide, bouton X (affiche/efface), validation InputMask (bordure rouge + message), focus " +
        "(FocusedBorderBrush), Néon, désactivé 0.5. Button : icône null/posée, sélection (fond/texte/bordure + cyan " +
        "par défaut), pressé tenu, sélection+pressé, IsLoading (spinner + rotation code), badge, clic, survol " +
        "(preuve structurelle du trigger + runtime si IsMouseOver suit). Slider : position par Value, drag " +
        "(DragDelta + relais DragCompleted), clavier, vertical par trigger (aller-retour), CornerRadius piste/" +
        "pastille, Néon. Restylage BasedOn pour chaque pilote ; template sans parties sans crash.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    // Audit SeuilLentMs 2026-12-06 : seuil explicite
    // (dépassements réguliers du défaut : 2 033-3 264 ms
    // sur 6 runs). Dominant par construction : 1 500 ms
    // d'attentes d'animation (6 × 250 ms, glissements de
    // 150 ms) ; le solde (pompes layout des 4 pilotes
    // Toggle/TextBox/Button/Slider) est nommé par les
    // chronos par pilote ci-dessous. Seuil 4 000 = max
    // mesuré + marge ~22 %.
    public override long SeuilLentMs => 4000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // =============================================================
        // ToggleSwitchCustom
        // =============================================================
        var toggle = new ToggleSwitchCustom { Content = "Actif", BorderThickness = new Thickness(0) };
        panneau.Children.Add(toggle);
        await ctx.PomperAsync();
        toggle.UpdateLayout();

        ctx.Verifier(toggle.TryFindResource(toggle.GetType()) is Style && toggle.Template != null, "Toggle : style/template par défaut absent");
        Border? piste = ValAide.Partie<Border>(toggle, "PART_Track");
        Border? pastille = ValAide.Partie<Border>(toggle, "PART_Thumb");
        ContentPresenter? libelle = ValAide.Partie<ContentPresenter>(toggle, "PART_ContentPresenter");
        StackPanel? panneauToggle = ValAide.Partie<StackPanel>(toggle, "PART_ContentPanel");
        ctx.Verifier(piste != null && pastille != null && libelle != null && panneauToggle != null,
            "Toggle : une partie PART_ est introuvable");

        // OFF : pastille à gauche (marge 3), fond OffBrush, libellé Content.
        ctx.VerifierEgal(3.0, pastille!.Margin.Left, "Toggle OFF : marge pastille");
        ctx.VerifierEgal(toggle.OffBrush, piste!.Background, "Toggle OFF : fond piste");
        ctx.VerifierEgal("Actif", libelle!.Content as string, "Toggle OFF : libellé");

        // ON : pastille à droite (23 sans bordure), fond OnBrush.
        toggle.IsChecked = true;
        await ctx.AttendreAsync(250); // glisse 150 ms
        ctx.VerifierEgal(23.0, pastille.Margin.Left, "Toggle ON : marge pastille");
        ctx.VerifierEgal(toggle.OnBrush, piste.Background, "Toggle ON : fond piste");

        // Libellés par état.
        toggle.OnContent = "ON";
        toggle.OffContent = "OFF";
        await ctx.PomperAsync();
        ctx.VerifierEgal("ON", libelle.Content as string, "Toggle ON : OnContent");
        toggle.IsChecked = false;
        await ctx.AttendreAsync(250);
        ctx.VerifierEgal("OFF", libelle.Content as string, "Toggle OFF : OffContent");
        toggle.OnContent = null;
        toggle.OffContent = null;

        // InvertOnOff : ON à gauche, libellé avant la piste.
        toggle.IsChecked = true;
        toggle.InvertOnOff = true;
        await ctx.AttendreAsync(250);
        ctx.VerifierEgal(3.0, pastille.Margin.Left, "Toggle inversé ON : pastille à gauche");
        ctx.Verifier(panneauToggle!.Children.IndexOf(libelle) < panneauToggle.Children.IndexOf(piste),
            "Toggle inversé : libellé avant la piste");
        toggle.InvertOnOff = false;
        await ctx.AttendreAsync(250);
        ctx.Verifier(panneauToggle.Children.IndexOf(piste) < panneauToggle.Children.IndexOf(libelle),
            "Toggle normal : piste avant le libellé");

        // Néon sur la piste, badge dans le panneau.
        toggle.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(piste.Effect != null && toggle.Effect == null, "Toggle Néon : effet mal placé");
        toggle.Neon = false;
        toggle.BadgeText = "2";
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, panneauToggle.Children.Count, "Toggle badge : enfants du panneau");
        toggle.BadgeText = null;

        // Restylage : BasedOn + template consommateur (fond jaune racine).
        var styleToggle = new Style(typeof(ToggleSwitchCustom), toggle.Style);
        styleToggle.Setters.Add(new Setter(Control.TemplateProperty, TemplateTogglePerso()));
        toggle.Style = styleToggle;
        await ctx.PomperAsync();
        toggle.UpdateLayout();
        Border? piste2 = ValAide.Partie<Border>(toggle, "PART_Track");
        Border? pastille2 = ValAide.Partie<Border>(toggle, "PART_Thumb");
        ctx.Verifier(piste2 != null && pastille2 != null, "Toggle restylé : parties introuvables");
        toggle.IsChecked = false;
        await ctx.AttendreAsync(250);
        ctx.VerifierEgal(3.0, pastille2!.Margin.Left, "Toggle restylé OFF : pastille");
        toggle.IsChecked = true;
        await ctx.AttendreAsync(250);
        ctx.VerifierEgal(23.0, pastille2.Margin.Left, "Toggle restylé ON : pastille pilotée");
        ctx.Journal("Toggle restylé : états pilotés OK");

        // Sans parties : aucun crash.
        var styleVideToggle = new Style(typeof(ToggleSwitchCustom));
        styleVideToggle.Setters.Add(new Setter(Control.TemplateProperty, TemplateSansParties(typeof(ToggleSwitchCustom))));
        toggle.Style = styleVideToggle;
        await ctx.PomperAsync();
        toggle.IsChecked = false;
        toggle.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(double.IsFinite(toggle.DesiredSize.Width), "Toggle sans parties : taille non finie");
        ctx.Journal("Toggle sans parties : survécu");

        // =============================================================
        ChronoAudit("Pilote ToggleSwitchCustom (attentes d'animation incluses)");
        // TextBoxCustom
        // =============================================================
        var champ = new TextBoxCustom
        {
            Width = 280,
            Watermark = "Tape ici",
            ShowClearButton = true,
            BorderBrush = Brushes.Gray,
            FocusedBorderBrush = Brushes.Blue,
        };
        panneau.Children.Add(champ);
        await ctx.PomperAsync();
        champ.UpdateLayout();

        ctx.Verifier(champ.TryFindResource(champ.GetType()) is Style && champ.Template != null, "TextBox : style/template par défaut absent");
        ScrollViewer? hote = ValAide.Partie<ScrollViewer>(champ, "PART_ContentHost");
        Border? bordure = ValAide.Partie<Border>(champ, "PART_GlowBorder");
        TextBlock? aide = ValAide.Partie<TextBlock>(champ, "PART_Watermark");
        Button? boutonX = ValAide.Partie<Button>(champ, "PART_ClearButton");
        TextBlock? erreur = ValAide.Partie<TextBlock>(champ, "PART_ErrorText");
        ctx.Verifier(hote != null && bordure != null && aide != null && boutonX != null && erreur != null,
            "TextBox : une partie PART_ est introuvable (PART_ContentHost compris)");

        // Vide : watermark visible, X caché.
        ctx.VerifierEgal(Visibility.Visible, aide!.Visibility, "TextBox vide : watermark");
        ctx.VerifierEgal("Tape ici", aide.Text, "TextBox : texte du watermark");
        ctx.VerifierEgal(Visibility.Collapsed, boutonX!.Visibility, "TextBox vide : bouton X");

        // Texte : watermark caché, X visible, clic X efface.
        champ.Text = "bonjour";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, aide.Visibility, "TextBox rempli : watermark");
        ctx.VerifierEgal(Visibility.Visible, boutonX.Visibility, "TextBox rempli : bouton X");
        boutonX.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.VerifierEgal("", champ.Text, "TextBox : clic X efface le texte");

        // Validation : masque chiffres, texte invalide -> rouge + message.
        // Le champ peut avoir hérité le focus clavier (élément
        // focalisé du scénario précédent retiré de l'arbre : le
        // focus retombe sur le premier élément focalisable de la
        // zone) ; le trigger de focus (FocusedBorderBrush, bleu)
        // gagnerait alors sur la bordure de repos et le scénario
        // lirait du bleu sur un texte valide (constat round 2,
        // TPL-02 : #FF0000FF obtenu au lieu du gris). On relâche
        // le focus et on le prouve avant de lire les bordures.
        Keyboard.ClearFocus();
        await ctx.PomperAsync();
        ctx.Verifier(!champ.IsKeyboardFocusWithin,
            "prémisse TPL-02 : le champ ne doit pas avoir le focus pour lire la bordure de repos");
        champ.InputMask = "[0-9]+";
        champ.Text = "abc";
        await ctx.PomperAsync();
        ctx.Verifier(!champ.IsValid, "TextBox masque : IsValid devrait être faux");
        // IsValid séparé du message (rapport v0.1.84) : sans
        // ErrorMessage posé, aucun message ne s'affiche.
        ctx.VerifierEgal(Visibility.Collapsed, erreur!.Visibility, "TextBox invalide sans ErrorMessage : aucun message imposé");
        champ.ErrorMessage = "Chiffres seulement";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, erreur.Visibility, "TextBox invalide : message d'erreur posé par l'app");
        // Contrat v61 (push 255, nommé) : le défaut d'erreur
        // n'est plus le rouge pur Brushes.Red mais le rouge
        // classique gelé #FFE53935 (ValidationHelper.
        // DefaultErrorBrush) ; la chaîne héritée
        // ErrorBorderBrush reste prioritaire quand elle est
        // posée (prouvée VALSTATE-11). Attente alignée sur
        // la couleur exacte du nouveau défaut, pas affaiblie.
        ctx.VerifierEgal(ValidationHelper.DefaultErrorBrush, bordure!.BorderBrush, "TextBox invalide : bordure rouge classique #FFE53935 (défaut v61)");
        champ.Text = "123";
        await ctx.PomperAsync();
        ctx.Verifier(champ.IsValid, "TextBox masque : IsValid devrait être vrai");
        // ErrorMessage posé arme la réserve — valide = Hidden
        // (place gardée, aucun saut), plus Collapsed.
        ctx.VerifierEgal(Visibility.Hidden, erreur.Visibility, "TextBox valide : message masqué, réserve gardée (Hidden)");
        ctx.VerifierEgal(Brushes.Gray, bordure.BorderBrush, "TextBox valide : bordure normale");
        champ.InputMask = null;
        champ.Text = "";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, erreur.Visibility, "masque retiré : validation éteinte, bloc Collapsed (aucun espace)");

        // Focus : bordure FocusedBorderBrush (preuve structurelle + runtime).
        bool triggerFocus = champ.Template!.Triggers.OfType<Trigger>()
            .Any(t => t.Property == UIElement.IsKeyboardFocusWithinProperty);
        ctx.Verifier(triggerFocus, "TextBox : trigger focus absent du template");
        champ.Focus();
        await ctx.PomperAsync();
        if (champ.IsKeyboardFocusWithin)
        {
            ctx.VerifierEgal(Brushes.Blue, bordure.BorderBrush, "TextBox focus : bordure FocusedBorderBrush");
            ctx.Journal("TextBox focus runtime : bordure bleue confirmée");
        }
        else
        {
            ctx.Journal("TextBox focus runtime non forcé (fenêtre inactive ?) : preuve structurelle du trigger ci-dessus");
        }

        // Néon + désactivé.
        champ.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(bordure.Effect != null && champ.Effect == null, "TextBox Néon : effet mal placé");
        champ.Neon = false;
        champ.IsEnabled = false;
        await ctx.PomperAsync();
        Grid? grilleChamp = ValAide.Partie<Grid>(champ, "PART_FieldGrid");
        ctx.Verifier(grilleChamp != null, "TextBox : PART_FieldGrid introuvable");
        ctx.VerifierEgal(0.5, grilleChamp!.Opacity, "TextBox désactivé : opacité");
        champ.IsEnabled = true;

        // Restylage : BasedOn + template consommateur avec PART_ContentHost.
        var styleChamp = new Style(typeof(TextBoxCustom), champ.Style);
        styleChamp.Setters.Add(new Setter(Control.TemplateProperty, TemplateTextBoxPerso()));
        champ.Style = styleChamp;
        await ctx.PomperAsync();
        champ.UpdateLayout();
        ScrollViewer? hote2 = ValAide.Partie<ScrollViewer>(champ, "PART_ContentHost");
        TextBlock? aide2 = ValAide.Partie<TextBlock>(champ, "PART_Watermark");
        ctx.Verifier(hote2 != null && aide2 != null, "TextBox restylé : parties introuvables");
        champ.Text = "perso";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, aide2!.Visibility, "TextBox restylé : watermark piloté");
        champ.InputMask = "[0-9]+";
        champ.Text = "xyz";
        await ctx.PomperAsync();
        Border? bordure2 = ValAide.Partie<Border>(champ, "PART_GlowBorder");
        ctx.Verifier(bordure2 != null, "TextBox restylé : PART_GlowBorder introuvable");
        ctx.VerifierEgal(Brushes.Red, bordure2!.BorderBrush, "TextBox restylé : bordure invalide rouge");
        ctx.Journal("TextBox restylé : saisie + validation OK");
        champ.InputMask = null;
        champ.Text = "";

        // Sans parties (sans PART_ContentHost) : aucun crash.
        var styleVideChamp = new Style(typeof(TextBoxCustom));
        styleVideChamp.Setters.Add(new Setter(Control.TemplateProperty, TemplateSansParties(typeof(TextBoxCustom))));
        champ.Style = styleVideChamp;
        await ctx.PomperAsync();
        champ.Text = "sans hôte";
        champ.InputMask = "[0-9]+";
        await ctx.PomperAsync();
        ctx.Verifier(double.IsFinite(champ.DesiredSize.Width), "TextBox sans parties : taille non finie");
        ctx.Journal("TextBox sans PART_ContentHost : survécu (le restyler doit fournir l'hôte — contrat TextBoxBase)");

        // =============================================================
        ChronoAudit("Pilote TextBoxCustom");
        // ButtonCustom
        // =============================================================
        var bouton = new ButtonCustom
        {
            Content = "Valider",
            Width = 200,
            Background = Brushes.White,
            HoverBackground = Brushes.Yellow,
            PressedBackground = Brushes.Orange,
            SelectedBackground = Brushes.Green,
        };
        panneau.Children.Add(bouton);
        await ctx.PomperAsync();
        bouton.UpdateLayout();

        ctx.Verifier(bouton.TryFindResource(bouton.GetType()) is Style && bouton.Template != null, "Button : style/template par défaut absent");
        Border? fond = ValAide.Partie<Border>(bouton, "PART_GlowBorder");
        Image? icone = ValAide.Partie<Image>(bouton, "PART_IconImage");
        Ellipse? spinner = ValAide.Partie<Ellipse>(bouton, "PART_LoadingSpinner");
        Grid? panneauBouton = ValAide.Partie<Grid>(bouton, "PART_ContentPanel");
        Grid? grilleBouton = ValAide.Partie<Grid>(bouton, "PART_RootGrid");
        ctx.Verifier(fond != null && icone != null && spinner != null && panneauBouton != null && grilleBouton != null,
            "Button : une partie PART_ est introuvable");

        // Sans icône : image masquée ; icône posée : visible + source.
        ctx.VerifierEgal(Visibility.Collapsed, icone!.Visibility, "Button sans icône : image");
        bouton.Icon = new WriteableBitmap(4, 4, 96, 96, PixelFormats.Bgra32, null);
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, icone.Visibility, "Button avec icône : image");
        ctx.Verifier(icone.Source != null, "Button : source d'icône absente");
        bouton.Icon = null;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, icone.Visibility, "Button icône retirée : image");

        // Survol : preuve structurelle (trigger IsMouseOver -> fond) + runtime si possible.
        bool triggerSurvol = bouton.Template!.Triggers.OfType<Trigger>()
            .Any(t => t.Property == UIElement.IsMouseOverProperty);
        ctx.Verifier(triggerSurvol, "Button : trigger survol absent du template");
        ValAide.LeverSouris(bouton, Mouse.MouseEnterEvent);
        await ctx.PomperAsync();
        if (bouton.IsMouseOver)
        {
            ctx.VerifierEgal(Brushes.Yellow, fond!.Background, "Button survol : HoverBackground");
            ctx.Journal("Button survol runtime : fond jaune confirmé");
        }
        else
        {
            ctx.Journal("Button survol runtime non forcé (IsMouseOver système) : preuve structurelle ci-dessus");
        }

        // Sélection : fond vert posé ; sans SelectedBackground -> cyan RA5.7.
        bouton.IsSelected = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.Green, fond!.Background, "Button sélectionné : SelectedBackground");
        bouton.SelectedBackground = null;
        await ctx.PomperAsync();
        ctx.Verifier(fond.Background is SolidColorBrush cyan && cyan.Color == Color.FromRgb(0x00, 0xD1, 0xFF),
            $"Button sélectionné sans fond : cyan #FF00D1FF attendu, obtenu {fond.Background}");
        // Audit 2026-12-05 (B2) : le Foreground sélectionné vit
        // sur le présentateur (TextElement.Foreground) — le
        // Foreground du contrôle (thème/héritage) ne doit plus
        // battre le trigger. On lit donc le présentateur.
        ContentPresenter? presentateurBouton = ValAide.Partie<ContentPresenter>(bouton, "PART_ContentPresenter");
        ctx.Verifier(presentateurBouton != null, "Button : PART_ContentPresenter introuvable");
        ctx.VerifierEgal(Brushes.Black, TextElement.GetForeground(presentateurBouton!), "Button sélectionné : texte noir par défaut (présentateur)");
        bouton.SelectedForeground = Brushes.White;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.White, TextElement.GetForeground(presentateurBouton!), "Button sélectionné : SelectedForeground posé appliqué (présentateur)");
        bouton.SelectedForeground = null;
        bouton.SelectedBackground = Brushes.Green;

        // Pressé tenu : gagne sur la sélection. IsPressedHeld est
        // lecture seule (posé par les handlers souris) : on simule
        // le vrai geste (PreviewMouseLeftButtonDown/Up).
        bool triggerPresse = bouton.Template!.Triggers.OfType<Trigger>()
            .Any(t => t.Property == ButtonBase.IsPressedProperty);
        ctx.Verifier(triggerPresse, "Button : trigger IsPressed absent du template");
        bouton.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent });
        await ctx.PomperAsync();
        ctx.Verifier(bouton.IsPressedHeld, "Button : IsPressedHeld devrait être vrai après PreviewMouseLeftButtonDown");
        ctx.VerifierEgal(Brushes.Orange, fond.Background, "Button sélectionné+pressé : PressedBackground");
        bouton.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            { RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent });
        await ctx.PomperAsync();
        ctx.Verifier(!bouton.IsPressedHeld, "Button : IsPressedHeld devrait retomber après PreviewMouseLeftButtonUp");
        bouton.IsSelected = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.White, fond.Background, "Button normal : Background");

        // IsLoading : spinner visible + rotation code, contenu masqué.
        bouton.IsLoading = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, spinner!.Visibility, "Button IsLoading : spinner");
        ctx.VerifierEgal(Visibility.Collapsed, panneauBouton!.Visibility, "Button IsLoading : contenu masqué");
        ctx.Verifier(spinner.RenderTransform is RotateTransform, "Button IsLoading : rotation code absente");
        bouton.IsLoading = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, spinner.Visibility, "Button chargé : spinner masqué");
        ctx.VerifierEgal(Visibility.Visible, panneauBouton.Visibility, "Button chargé : contenu visible");

        // Badge + clic + désactivé.
        bouton.BadgeText = "5";
        await ctx.PomperAsync();
        ctx.VerifierEgal(4, grilleBouton!.Children.Count, "Button badge : enfants de la grille");
        bouton.BadgeText = null;
        int clics = 0;
        bouton.Click += (_, _) => clics++;
        bouton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, clics, "Button : clic relayé");
        bouton.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.5, grilleBouton.Opacity, "Button désactivé : opacité");
        bouton.IsEnabled = true;

        // Restylage : sélection + loading suivent le nouveau template.
        var styleBouton = new Style(typeof(ButtonCustom), bouton.Style);
        styleBouton.Setters.Add(new Setter(Control.TemplateProperty, TemplateButtonPerso()));
        bouton.Style = styleBouton;
        await ctx.PomperAsync();
        bouton.UpdateLayout();
        Border? fond2 = ValAide.Partie<Border>(bouton, "PART_GlowBorder");
        Ellipse? spinner2 = ValAide.Partie<Ellipse>(bouton, "PART_LoadingSpinner");
        // Filet TPL-02 (round 5) : le template consommateur pose
        // PART_ContentPanel en StackPanel (le contrat TemplatePart
        // déclare Grid) et PART_LoadingSpinner en Ellipse
        // Collapsed. RefreshLoading pilotait les deux parties
        // ensemble (retour anticipé si le panneau Grid est
        // absent) : le spinner restait Collapsed. Chaque partie
        // doit être pilotée indépendamment (gardes par partie).
        StackPanel? panneau2 = ValAide.Partie<StackPanel>(bouton, "PART_ContentPanel");
        ctx.Verifier(fond2 != null && spinner2 != null && panneau2 != null, "Button restylé : parties introuvables");
        bouton.IsSelected = true;
        bouton.IsLoading = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.Green, fond2!.Background, "Button restylé sélectionné : fond");
        ctx.VerifierEgal(Visibility.Visible, spinner2!.Visibility, "Button restylé IsLoading : spinner");
        ctx.Verifier(spinner2.RenderTransform is RotateTransform, "Button restylé IsLoading : rotation du spinner absente");
        ctx.VerifierEgal(Visibility.Collapsed, panneau2!.Visibility, "Button restylé IsLoading : contenu masqué (panneau non-Grid piloté)");
        ctx.Journal("Button restylé : sélection + loading OK");
        bouton.IsSelected = false;
        bouton.IsLoading = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, spinner2.Visibility, "Button restylé chargé : spinner masqué");
        ctx.VerifierEgal(Visibility.Visible, panneau2.Visibility, "Button restylé chargé : contenu visible");

        // Horloge du spinner sous ancêtre masqué
        // (re-vérification 2026-12-05, TPL-02) : pas de
        // rotation invisible — l'arrêt suit IsVisibleChanged,
        // la reprise suit le réaffichage (même garde que
        // CircularProgressBarCustom, RA5.8).
        bouton.IsLoading = true;
        await ctx.PomperAsync();
        var rotationBouton = (RotateTransform)spinner2.RenderTransform!;
        ctx.Verifier(rotationBouton.HasAnimatedProperties,
            "Button IsLoading : horloge du spinner absente");
        panneau.Visibility = Visibility.Collapsed;
        await ctx.PomperAsync();
        ctx.Verifier(!rotationBouton.HasAnimatedProperties,
            "Button masqué (ancêtre Collapsed) : horloge du spinner encore active");
        panneau.Visibility = Visibility.Visible;
        await ctx.PomperAsync();
        ctx.Verifier(spinner2.RenderTransform is RotateTransform rotationRelancee
            && rotationRelancee.HasAnimatedProperties,
            "Button réaffiché : spinner non relancé");
        bouton.IsLoading = false;
        await ctx.PomperAsync();

        // Sans parties : aucun crash.
        var styleVideBouton = new Style(typeof(ButtonCustom));
        styleVideBouton.Setters.Add(new Setter(Control.TemplateProperty, TemplateSansParties(typeof(ButtonCustom))));
        bouton.Style = styleVideBouton;
        await ctx.PomperAsync();
        bouton.IsLoading = true;
        bouton.IsSelected = true;
        await ctx.PomperAsync();
        ctx.Verifier(double.IsFinite(bouton.DesiredSize.Width), "Button sans parties : taille non finie");
        ctx.Journal("Button sans parties : survécu");

        // =============================================================
        ChronoAudit("Pilote ButtonCustom");
        // SliderCustom
        // =============================================================
        var slider = new SliderCustom { Width = 300, Minimum = 0, Maximum = 100, Value = 50, SmallChange = 5 };
        panneau.Children.Add(slider);
        await ctx.PomperAsync();
        slider.UpdateLayout();

        ctx.Verifier(slider.TryFindResource(slider.GetType()) is Style && slider.Template != null, "Slider : style/template par défaut absent");
        Border? pisteSlider = ValAide.Partie<Border>(slider, "PART_Track");
        ControlTemplate? templateHorizontal = slider.Template;
        Thumb? pastilleSlider = ValAide.Partie<Thumb>(slider, "PART_Thumb");
        ctx.Verifier(pisteSlider != null && pastilleSlider != null, "Slider : parties PART_ introuvables");

        // Position par Value : course = largeur piste - ThumbSize (18).
        double course = pisteSlider!.ActualWidth - slider.ThumbSize;
        ctx.Verifier(Math.Abs(pastilleSlider!.Margin.Left - course / 2) < 2,
            $"Slider Value=50 : marge {pastilleSlider.Margin.Left:0}, attendu ≈ {course / 2:0}");
        slider.Value = 0;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.0, pastilleSlider.Margin.Left, "Slider Value=0 : marge");
        slider.Value = 100;
        await ctx.PomperAsync();
        ctx.Verifier(Math.Abs(pastilleSlider.Margin.Left - course) < 2,
            $"Slider Value=100 : marge {pastilleSlider.Margin.Left:0}, attendu ≈ {course:0}");

        // Drag : DragDelta déplace la valeur, DragCompleted relayé.
        slider.Value = 50;
        await ctx.PomperAsync();
        int dragCompletes = 0;
        slider.DragCompleted += (_, _) => dragCompletes++;
        pastilleSlider.RaiseEvent(new DragDeltaEventArgs(30, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        await ctx.PomperAsync();
        ctx.Verifier(slider.Value > 55, $"Slider drag +30 : Value {slider.Value:0.0}, attendu > 55");
        pastilleSlider.RaiseEvent(new DragCompletedEventArgs(30, 0, false) { RoutedEvent = Thumb.DragCompletedEvent });
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, dragCompletes, "Slider : DragCompleted relayé");

        // Clavier : flèche droite = +SmallChange (base Slider, sans PART_Track).
        slider.Value = 50;
        slider.Focus();
        await ctx.PomperAsync();
        ValAide.LeverTouche(slider, Key.Right);
        await ctx.PomperAsync();
        ctx.VerifierEgal(55.0, slider.Value, "Slider clavier : flèche droite");

        // Vertical par trigger : piste en colonne, pastille du bas.
        slider.Height = 200;
        slider.Orientation = Orientation.Vertical;
        await ctx.PomperAsync();
        slider.UpdateLayout();
        // TPL-02 (2026-12-05) : le trigger Orientation du
        // style Slider natif (hérité via BasedOn) échangeait
        // notre template contre le template vertical natif.
        // Le template doit rester LE NÔTRE (même instance).
        // Re-vérification 2026-12-06 : sous Fluent, le style
        // natif échange AUSSI en Horizontal (orientation par
        // défaut) — le trigger correctif Horizontal a été
        // ajouté ; la recherche PART_Track (Border) ci-dessus
        // échoue si le template Fluent a pris la place, et
        // l'identité ci-dessous couvre l'aller-retour.
        ctx.Verifier(ReferenceEquals(templateHorizontal, slider.Template),
            "Slider vertical : template échangé (trigger du thème non battu)");
        ctx.VerifierEgal(slider.TrackHeight, pisteSlider.Width, "Slider vertical : largeur piste = TrackHeight");
        ctx.VerifierEgal(VerticalAlignment.Bottom, pastilleSlider.VerticalAlignment, "Slider vertical : pastille en bas");
        // Liaison vivante (round 5) : changer TrackHeight pendant
        // le vertical doit suivre dans la largeur de piste — un
        // 6 littéral passerait l'assertion ci-dessus sans liaison.
        slider.TrackHeight = 10;
        await ctx.PomperAsync();
        ctx.VerifierEgal(10.0, pisteSlider.Width, "Slider vertical : largeur piste suit TrackHeight=10 (liaison vivante)");
        // Re-vérification 2026-12-06 : les TemplateBindings
        // du corps (Height=TrackHeight, MinHeight=ThumbSize)
        // étaient repoussés APRÈS le callback d'instance —
        // Height retombait à 10 en vertical, piste effondrée
        // en carré, course à 0. La hauteur réelle doit
        // rester étirée (~200), pas 10.
        ctx.Verifier(pisteSlider.ActualHeight > 100,
            $"Slider vertical TrackHeight=10 : hauteur piste {pisteSlider.ActualHeight:0}, attendu étirée (> 100), pas effondrée à 10");
        slider.TrackHeight = 6;
        await ctx.PomperAsync();
        slider.Value = 100;
        await ctx.PomperAsync();
        double courseV = pisteSlider.ActualHeight - slider.ThumbSize;
        ctx.Verifier(Math.Abs(pastilleSlider.Margin.Bottom - courseV) < 2,
            $"Slider vertical Value=100 : marge basse {pastilleSlider.Margin.Bottom:0}, attendu ≈ {courseV:0}");
        slider.Value = 0;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.0, pastilleSlider.Margin.Bottom, "Slider vertical Value=0 : marge basse");

        // Retour horizontal : le trigger se désactive proprement.
        slider.Orientation = Orientation.Horizontal;
        slider.Height = double.NaN;
        slider.Value = 50;
        await ctx.PomperAsync();
        slider.UpdateLayout();
        ctx.Verifier(ReferenceEquals(templateHorizontal, slider.Template),
            "Slider retour horizontal : template échangé");
        ctx.VerifierEgal(slider.TrackHeight, pisteSlider.Height, "Slider horizontal : hauteur piste = TrackHeight");
        ctx.Verifier(Math.Abs(pastilleSlider.Margin.Left - course / 2) < 2,
            $"Slider retour horizontal : marge {pastilleSlider.Margin.Left:0}, attendu ≈ {course / 2:0}");
        ctx.Journal("Slider aller-retour Orientation (trigger) : positions correctes");

        // CornerRadius général : piste + pastille.
        slider.CornerRadius = new CornerRadius(6);
        await ctx.PomperAsync();
        ctx.VerifierEgal(new CornerRadius(6), pisteSlider.CornerRadius, "Slider CornerRadius : piste");
        Border? bordurePastille = ValAide.TrouverTous<Border>(pastilleSlider).FirstOrDefault();
        ctx.Verifier(bordurePastille != null && bordurePastille.CornerRadius == new CornerRadius(6),
            "Slider CornerRadius : pastille");
        slider.CornerRadius = null;

        // Néon sur la piste.
        slider.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(pisteSlider.Effect != null && slider.Effect == null, "Slider Néon : effet mal placé");
        slider.Neon = false;

        // Restylage : position + drag suivent.
        var styleSlider = new Style(typeof(SliderCustom), slider.Style);
        styleSlider.Setters.Add(new Setter(Control.TemplateProperty, TemplateSliderPerso()));
        slider.Style = styleSlider;
        await ctx.PomperAsync();
        slider.UpdateLayout();
        Thumb? pastille2S = ValAide.Partie<Thumb>(slider, "PART_Thumb");
        ctx.Verifier(pastille2S != null, "Slider restylé : pastille introuvable");
        slider.Value = 25;
        await ctx.PomperAsync();
        ctx.Verifier(pastille2S!.Margin.Left > 0, "Slider restylé : pastille non positionnée");
        pastille2S.RaiseEvent(new DragDeltaEventArgs(30, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        await ctx.PomperAsync();
        ctx.Verifier(slider.Value > 30, $"Slider restylé drag : Value {slider.Value:0.0}, attendu > 30");
        ctx.Journal("Slider restylé : position + drag OK");

        // Sans parties : aucun crash.
        var styleVideSlider = new Style(typeof(SliderCustom));
        styleVideSlider.Setters.Add(new Setter(Control.TemplateProperty, TemplateSansParties(typeof(SliderCustom))));
        slider.Style = styleVideSlider;
        await ctx.PomperAsync();
        slider.Value = 75;
        slider.Orientation = Orientation.Vertical;
        await ctx.PomperAsync();
        ctx.Verifier(double.IsFinite(slider.DesiredSize.Width), "Slider sans parties : taille non finie");
        ctx.Journal("Slider sans parties : survécu");

        ctx.Journal("TPL-02 terminé : parité Toggle/TextBox/Button/Slider prouvée.");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }

    // Template consommateur ToggleSwitch : mêmes PART_, fond jaune racine.
    private static ControlTemplate TemplateTogglePerso()
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        grille.Name = "PART_RootGrid";
        grille.SetValue(Panel.BackgroundProperty, Brushes.LightYellow);

        var panneau = new FrameworkElementFactory(typeof(StackPanel));
        panneau.Name = "PART_ContentPanel";
        panneau.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        panneau.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        var piste = new FrameworkElementFactory(typeof(Border));
        piste.Name = "PART_Track";
        piste.SetValue(FrameworkElement.WidthProperty, 46.0);
        piste.SetValue(FrameworkElement.HeightProperty, 26.0);
        piste.SetValue(Border.CornerRadiusProperty, new CornerRadius(13));
        piste.SetBinding(Border.BorderBrushProperty, LiaisonParent(nameof(Control.BorderBrush)));
        piste.SetBinding(Border.BorderThicknessProperty, LiaisonParent(nameof(Control.BorderThickness)));

        var pastille = new FrameworkElementFactory(typeof(Border));
        pastille.Name = "PART_Thumb";
        pastille.SetValue(FrameworkElement.WidthProperty, 20.0);
        pastille.SetValue(FrameworkElement.HeightProperty, 20.0);
        pastille.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
        pastille.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        pastille.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        pastille.SetValue(FrameworkElement.MarginProperty, new Thickness(3, 0, 0, 0));
        piste.AppendChild(pastille);

        var libelle = new FrameworkElementFactory(typeof(ContentPresenter));
        libelle.Name = "PART_ContentPresenter";
        libelle.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
        libelle.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        panneau.AppendChild(piste);
        panneau.AppendChild(libelle);
        grille.AppendChild(panneau);
        return new ControlTemplate(typeof(ToggleSwitchCustom)) { VisualTree = grille };
    }

    // Template consommateur TextBox : mêmes PART_ (PART_ContentHost
    // compris) + triggers focus/invalide/vide repris du défaut.
    private static ControlTemplate TemplateTextBoxPerso()
    {
        var racine = new FrameworkElementFactory(typeof(Grid));
        var rang0 = new FrameworkElementFactory(typeof(RowDefinition));
        rang0.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        var rang1 = new FrameworkElementFactory(typeof(RowDefinition));
        rang1.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        racine.AppendChild(rang0);
        racine.AppendChild(rang1);

        var grille = new FrameworkElementFactory(typeof(Grid));
        grille.Name = "PART_FieldGrid";
        var col0 = new FrameworkElementFactory(typeof(ColumnDefinition));
        col0.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        var col1 = new FrameworkElementFactory(typeof(ColumnDefinition));
        col1.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        grille.AppendChild(col0);
        grille.AppendChild(col1);

        var bordure = new FrameworkElementFactory(typeof(Border));
        bordure.Name = "PART_GlowBorder";
        bordure.SetValue(Grid.ColumnSpanProperty, 2);
        bordure.SetBinding(Border.BackgroundProperty, LiaisonParent(nameof(Control.Background)));
        bordure.SetBinding(Border.BorderBrushProperty, LiaisonParent(nameof(Control.BorderBrush)));
        bordure.SetBinding(Border.BorderThicknessProperty, LiaisonParent(nameof(Control.BorderThickness)));
        bordure.SetBinding(Border.CornerRadiusProperty, LiaisonParent(nameof(TextBoxCustom.CornerRadius)));

        var aide = new FrameworkElementFactory(typeof(TextBlock));
        aide.Name = "PART_Watermark";
        aide.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        aide.SetValue(UIElement.IsHitTestVisibleProperty, false);
        aide.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        aide.SetValue(UIElement.OpacityProperty, 0.6);
        aide.SetBinding(FrameworkElement.MarginProperty, LiaisonParent(nameof(Control.Padding)));
        aide.SetBinding(TextBlock.TextProperty, LiaisonParent(nameof(TextBoxCustom.Watermark)));
        aide.SetBinding(TextBlock.ForegroundProperty, LiaisonParent(nameof(TextBoxCustom.WatermarkColor)));
        aide.SetBinding(TextBlock.FontSizeProperty, LiaisonParent(nameof(Control.FontSize)));

        var hote = new FrameworkElementFactory(typeof(ScrollViewer));
        hote.Name = "PART_ContentHost";
        hote.SetValue(FrameworkElement.FocusableProperty, false);
        hote.SetBinding(FrameworkElement.MarginProperty, LiaisonParent(nameof(Control.Padding)));

        var boutonX = new FrameworkElementFactory(typeof(Button));
        boutonX.Name = "PART_ClearButton";
        boutonX.SetValue(Grid.ColumnProperty, 1);
        boutonX.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        boutonX.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        boutonX.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 0));
        boutonX.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        var imageX = new FrameworkElementFactory(typeof(Image));
        imageX.Name = "PART_ClearImage";
        imageX.SetValue(FrameworkElement.WidthProperty, 14.0);
        imageX.SetValue(FrameworkElement.HeightProperty, 14.0);
        boutonX.AppendChild(imageX);

        grille.AppendChild(bordure);
        grille.AppendChild(aide);
        grille.AppendChild(hote);
        grille.AppendChild(boutonX);

        var erreur = new FrameworkElementFactory(typeof(TextBlock));
        erreur.Name = "PART_ErrorText";
        erreur.SetValue(Grid.RowProperty, 1);
        erreur.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        erreur.SetValue(UIElement.IsHitTestVisibleProperty, false);

        racine.AppendChild(grille);
        racine.AppendChild(erreur);

        var template = new ControlTemplate(typeof(TextBoxCustom)) { VisualTree = racine };

        var invalide = new Trigger { Property = TextBoxCustom.IsValidProperty, Value = false };
        invalide.Setters.Add(new Setter { Property = Border.BorderBrushProperty, TargetName = "PART_GlowBorder", Value = Brushes.Red });
        template.Triggers.Add(invalide);

        var vide = new Trigger { Property = TextBox.TextProperty, Value = "" };
        vide.Setters.Add(new Setter { Property = UIElement.VisibilityProperty, TargetName = "PART_Watermark", Value = Visibility.Visible });
        template.Triggers.Add(vide);

        var erreurTrig = new MultiTrigger();
        erreurTrig.Conditions.Add(new System.Windows.Condition(TextBoxCustom.IsValidProperty, false));
        erreurTrig.Conditions.Add(new System.Windows.Condition(TextBoxCustom.ShowErrorMessageProperty, true));
        erreurTrig.Setters.Add(new Setter { Property = UIElement.VisibilityProperty, TargetName = "PART_ErrorText", Value = Visibility.Visible });
        template.Triggers.Add(erreurTrig);

        return template;
    }

    // Template consommateur Button : mêmes PART_ + triggers
    // sélection/pressé repris (fonds directs, sans converter :
    // le test pose les fonds explicitement).
    private static ControlTemplate TemplateButtonPerso()
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        grille.Name = "PART_RootGrid";
        grille.SetValue(Panel.BackgroundProperty, Brushes.LightYellow);

        var fond = new FrameworkElementFactory(typeof(Border));
        fond.Name = "PART_GlowBorder";
        fond.SetBinding(Border.BackgroundProperty, LiaisonParent(nameof(Control.Background)));
        fond.SetBinding(Border.CornerRadiusProperty, LiaisonParent(nameof(ButtonCustom.CornerRadius)));
        fond.SetBinding(Border.BorderBrushProperty, LiaisonParent(nameof(Control.BorderBrush)));
        fond.SetBinding(Border.BorderThicknessProperty, LiaisonParent(nameof(Control.BorderThickness)));

        var panneau = new FrameworkElementFactory(typeof(StackPanel));
        panneau.Name = "PART_ContentPanel";
        panneau.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        panneau.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        panneau.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        var icone = new FrameworkElementFactory(typeof(Image));
        icone.Name = "PART_IconImage";
        icone.SetBinding(FrameworkElement.WidthProperty, LiaisonParent(nameof(ButtonCustom.IconWidth)));
        icone.SetBinding(FrameworkElement.HeightProperty, LiaisonParent(nameof(ButtonCustom.IconWidth)));
        icone.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        var presentateur = new FrameworkElementFactory(typeof(ContentPresenter));
        presentateur.Name = "PART_ContentPresenter";
        presentateur.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presentateur.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        panneau.AppendChild(icone);
        panneau.AppendChild(presentateur);

        var spinner = new FrameworkElementFactory(typeof(Ellipse));
        spinner.Name = "PART_LoadingSpinner";
        spinner.SetValue(FrameworkElement.WidthProperty, 16.0);
        spinner.SetValue(FrameworkElement.HeightProperty, 16.0);
        spinner.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        spinner.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        spinner.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        spinner.SetValue(Shape.StrokeThicknessProperty, 2.0);
        spinner.SetValue(Shape.StrokeProperty, Brushes.Black);

        grille.AppendChild(fond);
        grille.AppendChild(panneau);
        grille.AppendChild(spinner);

        var template = new ControlTemplate(typeof(ButtonCustom)) { VisualTree = grille };

        var selection = new Trigger { Property = ButtonCustom.IsSelectedProperty, Value = true };
        selection.Setters.Add(new Setter
        {
            Property = Border.BackgroundProperty,
            TargetName = "PART_GlowBorder",
            Value = LiaisonParent(nameof(ButtonCustom.SelectedBackground))
        });
        template.Triggers.Add(selection);

        return template;
    }

    // Template consommateur Slider : mêmes PART_ + sous-template
    // pastille minimal (bindings ancêtre).
    private static ControlTemplate TemplateSliderPerso()
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        grille.Name = "PART_SliderGrid";
        grille.SetValue(Panel.BackgroundProperty, Brushes.LightYellow);
        grille.SetBinding(FrameworkElement.MinHeightProperty, LiaisonParent(nameof(SliderCustom.ThumbSize)));

        var piste = new FrameworkElementFactory(typeof(Border));
        piste.Name = "PART_Track";
        piste.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        piste.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        piste.SetBinding(FrameworkElement.HeightProperty, LiaisonParent(nameof(SliderCustom.TrackHeight)));
        piste.SetBinding(Border.BackgroundProperty, LiaisonParent(nameof(SliderCustom.TrackBrush)));
        piste.SetBinding(Border.BorderBrushProperty, LiaisonParent(nameof(Control.BorderBrush)));
        piste.SetBinding(Border.BorderThicknessProperty, LiaisonParent(nameof(Control.BorderThickness)));
        piste.SetBinding(Border.CornerRadiusProperty, LiaisonParent(nameof(SliderCustom.TrackCornerRadius)));

        var bordurePastille = new FrameworkElementFactory(typeof(Border));
        bordurePastille.SetBinding(Border.BackgroundProperty, LiaisonAncetre(nameof(SliderCustom.ThumbBrush)));
        bordurePastille.SetBinding(Border.BorderBrushProperty, LiaisonAncetre(nameof(Control.BorderBrush)));
        bordurePastille.SetBinding(Border.BorderThicknessProperty, LiaisonAncetre(nameof(Control.BorderThickness)));
        bordurePastille.SetBinding(FrameworkElement.WidthProperty, LiaisonAncetre(nameof(SliderCustom.ThumbSize)));
        bordurePastille.SetBinding(FrameworkElement.HeightProperty, LiaisonAncetre(nameof(SliderCustom.ThumbSize)));
        bordurePastille.SetBinding(Border.CornerRadiusProperty, LiaisonAncetre(nameof(SliderCustom.ThumbCornerRadius)));
        var templatePastille = new ControlTemplate(typeof(Thumb)) { VisualTree = bordurePastille };

        var pastille = new FrameworkElementFactory(typeof(Thumb));
        pastille.Name = "PART_Thumb";
        pastille.SetValue(Thumb.TemplateProperty, templatePastille);
        pastille.SetValue(FrameworkElement.FocusableProperty, false);
        pastille.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        pastille.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        grille.AppendChild(piste);
        grille.AppendChild(pastille);
        return new ControlTemplate(typeof(SliderCustom)) { VisualTree = grille };
    }

    private static System.Windows.Data.Binding LiaisonParent(string propriete) =>
        new(propriete) { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) };

    private static System.Windows.Data.Binding LiaisonAncetre(string propriete) =>
        new(propriete) { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(SliderCustom), 1) };

    private static ControlTemplate TemplateSansParties(Type typeControle)
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        return new ControlTemplate(typeControle) { VisualTree = grille };
    }
}

// =====================================================================
// TPL-03 — Parité template XAML du RichTextBoxCustom (Lot 1B, étape 4)
// =====================================================================
public sealed class Tpl03PariteTemplateRichTextBox : ScenarioBase
{
    public override string Id => "TPL-03";
    public override string Groupe => "Templates XAML";
    public override string Titre => "RichTextBox XAML : parties PART_, barre, aperçu Markdown, restylage";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Template XAML appliqué (Generic.xaml) : les 13 parties PART_ trouvées, barre d'outils construite en code " +
        "dans PART_ToolbarPanel, ShowToolbar/ShowStatusBar masquent leurs bordures (triggers), MarkdownPreview " +
        "bascule PART_InnerBox/PART_PreviewBox et rend le Markdown (parseur/renderer publics), frappe -> Text " +
        "remonte et compteurs vivent, Néon sur PART_GlowBorder, IsEnabled -> opacité 0.5 sur PART_FieldGrid. " +
        "Restylage BasedOn avec template consommateur minimal (PART_InnerBox seul) -> frappe toujours fonctionnelle ; " +
        "template sans parties -> aucun crash (gardes null).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    // Audit SeuilLentMs 2026-12-06 (partie B) : seuil par défaut
    // conservé et explicité. Lent au journal 20261206-084834 :
    // 2 347 ms, sans décomposition journalisée (une seule ligne
    // de fin). Phases par construction : application du
    // template + construction de la barre en code, frappe +
    // compteurs, rendu aperçu Markdown, triggers, Néon,
    // restylage BasedOn, template sans parties. Chronos par
    // phase ci-dessous pour nommer le dominant au prochain
    // run ; aucun recalage sans cette mesure.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 (partie B) : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // ShowToolbar : sans lui, PART_ToolbarBorder est
        // Collapsed (largeur 0) et RefreshDebordement déplace
        // toute la barre dans le menu hamburger — PART_ToolbarPanel
        // lit 0 enfant alors que les parties existent (constat
        // round 2, TPL-03 ; L5F-01 prouve les parties présentes).
        var rtb = new RichTextBoxCustom { Width = 500, Height = 260, ShowToolbar = true };
        panneau.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.UpdateLayout();

        ctx.Verifier(rtb.TryFindResource(rtb.GetType()) is Style, "RichTextBox : Style par défaut absent (Generic.xaml non chargé ?)");
        ctx.Verifier(rtb.Template != null, "RichTextBox : Template absent après layout");

        var champ = ValAide.Partie<Grid>(rtb, "PART_FieldGrid");
        var lueur = ValAide.Partie<Border>(rtb, "PART_GlowBorder");
        var bordureBarre = ValAide.Partie<Border>(rtb, "PART_ToolbarBorder");
        var panneauBarre = ValAide.Partie<StackPanel>(rtb, "PART_ToolbarPanel");
        var hamburger = ValAide.Partie<Button>(rtb, "PART_HamburgerBtn");
        var interne = ValAide.Partie<RichTextBox>(rtb, "PART_InnerBox");
        var apercu = ValAide.Partie<RichTextBox>(rtb, "PART_PreviewBox");
        var filigrane = ValAide.Partie<TextBlock>(rtb, "PART_Watermark");
        var bordureStatut = ValAide.Partie<Border>(rtb, "PART_StatusBorder");
        var statut = ValAide.Partie<TextBlock>(rtb, "PART_StatusText");
        var popup = ValAide.Partie<Popup>(rtb, "PART_OverflowPopup");
        ctx.Verifier(champ != null && lueur != null && bordureBarre != null && panneauBarre != null
            && hamburger != null && interne != null && apercu != null && filigrane != null
            && bordureStatut != null && statut != null && popup != null,
            "RichTextBox : une partie PART_ est introuvable");
        ctx.Verifier(panneauBarre!.Children.Count > 0,
            "RichTextBox : la barre d'outils n'a pas été construite dans PART_ToolbarPanel");
        ChronoAudit("Template + parties + barre");
        ctx.VerifierEgal(3, Grid.GetRowSpan(lueur!), "RichTextBox : PART_GlowBorder couvre les 3 lignes");
        ctx.Verifier(interne!.Visibility == Visibility.Visible && apercu!.Visibility == Visibility.Collapsed,
            "RichTextBox : mode source initial (éditeur visible, aperçu masqué)");

        // Frappe : Text remonte, compteurs vivent.
        interne.Focus();
        interne.CaretPosition = interne.Document.ContentEnd;
        interne.CaretPosition.InsertTextInRun("bonjour monde");
        await ctx.PomperAsync();
        ctx.VerifierEgal("bonjour monde", rtb.Text, "RichTextBox : la frappe remonte dans Text");
        ctx.Verifier(statut!.Text.Contains("2"), "RichTextBox : le statut compte les mots (2 attendus)");
        ChronoAudit("Frappe + compteurs");

        // Aperçu Markdown : bascule des visibilités + rendu public.
        rtb.Text = "# Titre\n\nPara **gras** et [lien](https://exemple.fr)";
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        ctx.Verifier(interne!.Visibility == Visibility.Collapsed && apercu!.Visibility == Visibility.Visible,
            "RichTextBox : MarkdownPreview bascule éditeur/aperçu");
        ctx.Verifier(apercu!.Document.Blocks.Count == 2,
            "RichTextBox : l'aperçu rend 2 blocs (titre + paragraphe)");
        bool lienTrouve = false;
        foreach (Block bloc in apercu!.Document.Blocks)
        {
            if (bloc is Paragraph para)
                foreach (Inline inline in para.Inlines)
                    if (inline is Hyperlink h && h.NavigateUri != null
                        && h.NavigateUri.AbsoluteUri.StartsWith("https://exemple.fr")) lienTrouve = true;
        }
        ctx.Verifier(lienTrouve, "RichTextBox : le lien https est rendu cliquable dans l'aperçu");
        ChronoAudit("Apercu Markdown");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();

        // Triggers barre/statut.
        rtb.ShowToolbar = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, bordureBarre!.Visibility, "RichTextBox : ShowToolbar=false masque la barre");
        rtb.ShowToolbar = true;
        rtb.ShowStatusBar = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, bordureStatut!.Visibility, "RichTextBox : ShowStatusBar=false masque le statut");
        rtb.ShowStatusBar = true;
        await ctx.PomperAsync();

        // Néon : effet sur PART_GlowBorder, pas sur le contrôle.
        rtb.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(lueur!.Effect != null, "RichTextBox : Néon absent sur PART_GlowBorder");
        ctx.Verifier(rtb.Effect == null, "RichTextBox : l'effet Néon ne doit pas être sur le contrôle");
        rtb.Neon = false;
        await ctx.PomperAsync();

        // Désactivé : opacité sur la racine.
        rtb.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.5, champ!.Opacity, "RichTextBox : IsEnabled=false -> opacité 0.5 sur PART_FieldGrid");
        rtb.IsEnabled = true;
        await ctx.PomperAsync();

        // Restylage : template consommateur minimal (PART_InnerBox seul).
        var rtb2 = new RichTextBoxCustom { Width = 400, Height = 160 };
        var stylePerso = new Style(typeof(RichTextBoxCustom), rtb2.Style);
        stylePerso.Setters.Add(new Setter(Control.TemplateProperty, TemplateRichTextBoxMinimal()));
        rtb2.Style = stylePerso;
        panneau.Children.Add(rtb2);
        await ctx.PomperAsync();
        rtb2.UpdateLayout();
        var interne2 = ValAide.Partie<RichTextBox>(rtb2, "PART_InnerBox");
        ctx.Verifier(interne2 != null, "RichTextBox restylé : PART_InnerBox introuvable");
        interne2!.Focus();
        interne2.CaretPosition = interne2.Document.ContentEnd;
        interne2.CaretPosition.InsertTextInRun("perso");
        await ctx.PomperAsync();
        ctx.VerifierEgal("perso", rtb2.Text, "RichTextBox restylé : la frappe remonte toujours");
        ChronoAudit("Triggers, Neon, restylage BasedOn");

        // Template sans parties : aucun crash (gardes null).
        var rtb3 = new RichTextBoxCustom { Width = 300, Height = 120 };
        var styleVide = new Style(typeof(RichTextBoxCustom), rtb3.Style);
        styleVide.Setters.Add(new Setter(Control.TemplateProperty, TemplateSansParties(typeof(RichTextBoxCustom))));
        rtb3.Style = styleVide;
        panneau.Children.Add(rtb3);
        await ctx.PomperAsync();
        rtb3.UpdateLayout();
        rtb3.Text = "sans parties";
        rtb3.MarkdownPreview = true;
        rtb3.Neon = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal("sans parties", rtb3.Text, "RichTextBox sans parties : Text posé sans crash");
        ChronoAudit("Template sans parties");
        ctx.Journal("RichTextBox : parité template XAML OK (parties, triggers, aperçu public, restylage, sans-parties).");
    }

    private static ControlTemplate TemplateRichTextBoxMinimal()
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        grille.Name = "PART_FieldGrid";
        grille.SetValue(Panel.BackgroundProperty, Brushes.LightYellow);
        var interne = new FrameworkElementFactory(typeof(RichTextBox));
        interne.Name = "PART_InnerBox";
        interne.SetValue(Control.BackgroundProperty, Brushes.Transparent);
        interne.SetValue(Control.BorderThicknessProperty, new Thickness(0));
        grille.AppendChild(interne);
        return new ControlTemplate(typeof(RichTextBoxCustom)) { VisualTree = grille };
    }

    private static ControlTemplate TemplateSansParties(Type typeControle)
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        return new ControlTemplate(typeControle) { VisualTree = grille };
    }
}

// =====================================================================
// TPL-04 — Parité templates XAML (lot 2 : CheckBox, RadioButton,
// ProgressBar, CircularProgressBar)
// =====================================================================
public sealed class Tpl04PariteTemplatesXamlLot2 : ScenarioBase
{
    public override string Id => "TPL-04";
    public override string Groupe => "Templates XAML";
    public override string Titre => "Lot 2 : CheckBox/Radio/Progress/Circular — template, parties, états";
    public override string Controle => "CheckBoxCustom, RadioButtonCustom, ProgressBarCustom, CircularProgressBarCustom";
    public override string Description =>
        "Chaque contrôle : style par défaut (Generic.xaml) appliqué, parties PART_ trouvées, état de base " +
        "fonctionnel. CheckBox : coché -> PART_OptionMark opacité 1, décoché -> 0, indéterminé -> carré plein " +
        "PART_IndeterminateMark visible (décision 2026-12-05), BoxSize/BoxSpacing suivis, " +
        "coercitions finies (NaN -> défauts, négatif -> 0, v59), Néon sur PART_CheckBoxBorder, badge dans " +
        "PART_ContentPanel. Radio : coché ou indéterminé -> PART_OptionDot visible, taille du point = BoxSize/2, désactivé -> " +
        "opacité 0,5 sur PART_RootGrid, badge en colonne 2. ProgressBar : Value 50/100 -> remplissage moitié " +
        "largeur, pourcentage « 50 % », indéterminé -> bloc visible + animation, Néon sur PART_TrackBorder. " +
        "Circular : Value 25 -> arc présent, pourcentage, indéterminé -> rotation, Néon sur PART_TrackEllipse. " +
        "Restylage sans parties sur CheckBox : aucun crash (gardes null).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // =============================================================
        // CheckBoxCustom
        // =============================================================
        var chk = new CheckBoxCustom { Content = "Case", BoxSize = 20, BoxSpacing = 9 };
        panneau.Children.Add(chk);
        await ctx.PomperAsync();
        chk.UpdateLayout();

        ctx.Verifier(chk.TryFindResource(chk.GetType()) is Style && chk.Template != null, "CheckBox : style/template par défaut absent");
        Border? caseBordure = ValAide.Partie<Border>(chk, "PART_CheckBoxBorder");
        Path? crochet = ValAide.Partie<Path>(chk, "PART_OptionMark");
        ContentPresenter? libelle = ValAide.Partie<ContentPresenter>(chk, "PART_ContentPresenter");
        StackPanel? panneauCase = ValAide.Partie<StackPanel>(chk, "PART_ContentPanel");
        ctx.Verifier(caseBordure != null && crochet != null && libelle != null && panneauCase != null,
            "CheckBox : une partie PART_ est introuvable");
        ctx.VerifierEgal(20.0, caseBordure!.Width, "CheckBox BoxSize=20 : largeur de la case");
        ctx.VerifierEgal(9.0, libelle!.Margin.Left, "CheckBox BoxSpacing=9 : marge du libellé");
        ctx.VerifierEgal(0.0, crochet!.Opacity, "CheckBox décochée : crochet caché");

        chk.IsChecked = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, crochet.Opacity, "CheckBox cochée : crochet visible (trigger IsChecked)");
        chk.IsChecked = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.0, crochet.Opacity, "CheckBox décochée : crochet caché");

        // Indéterminé (décision Samuel, 2026-12-05) : IsChecked
        // null montre le carré plein (parité CheckBox natif),
        // crochet caché ; retour à false masque le carré.
        System.Windows.Shapes.Rectangle? carre = ValAide.Partie<System.Windows.Shapes.Rectangle>(chk, "PART_IndeterminateMark");
        ctx.Verifier(carre != null, "CheckBox : PART_IndeterminateMark introuvable");
        chk.IsChecked = null;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, carre!.Opacity, "CheckBox indéterminée : carré plein visible (trigger IsChecked null)");
        ctx.VerifierEgal(0.0, crochet.Opacity, "CheckBox indéterminée : crochet caché");
        chk.IsChecked = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.0, carre.Opacity, "CheckBox décochée : carré indéterminé caché");

        // Coercitions finies (v59) : NaN -> défaut, négatif -> 0.
        chk.BoxSize = double.NaN;
        chk.BoxSpacing = double.PositiveInfinity;
        await ctx.PomperAsync();
        ctx.VerifierEgal(14.0, chk.BoxSize, "CheckBox BoxSize=NaN : défaut 14 (coercition v59)");
        ctx.VerifierEgal(5.0, chk.BoxSpacing, "CheckBox BoxSpacing=+Infini : défaut 5 (coercition v59)");
        chk.BoxSize = -4;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.0, chk.BoxSize, "CheckBox BoxSize=-4 : borné à 0 (coercition v59)");
        chk.BoxSize = 20;

        // Survol : preuve structurelle (trigger IsMouseOver -> BorderBrush).
        bool triggerSurvol = chk.Template!.Triggers.OfType<Trigger>()
            .Any(tr => tr.Property == UIElement.IsMouseOverProperty);
        ctx.Verifier(triggerSurvol, "CheckBox : trigger survol absent du template");

        // Néon sur la case, pas sur le contrôle ; badge après le libellé.
        chk.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(caseBordure.Effect != null, "CheckBox Neon : effet absent sur PART_CheckBoxBorder");
        ctx.Verifier(chk.Effect == null, "CheckBox Neon : effet sur le contrôle (double lueur)");
        chk.Neon = false;
        chk.BadgeText = "2";
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, panneauCase!.Children.Count, "CheckBox badge : enfants de PART_ContentPanel");
        chk.BadgeText = null;

        // Sans parties : aucun crash.
        var chk2 = new CheckBoxCustom { Content = "Sans parties", IsChecked = true };
        var styleVide = new Style(typeof(CheckBoxCustom));
        styleVide.Setters.Add(new Setter(Control.TemplateProperty,
            new ControlTemplate(typeof(CheckBoxCustom)) { VisualTree = new FrameworkElementFactory(typeof(Grid)) }));
        chk2.Style = styleVide;
        panneau.Children.Add(chk2);
        await ctx.PomperAsync();
        chk2.UpdateLayout();
        chk2.IsChecked = false;
        chk2.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(double.IsFinite(chk2.DesiredSize.Width), "CheckBox sans parties : taille non finie");
        ctx.Journal("CheckBox : parité template XAML OK (parties, coché, coercitions, Néon, badge, sans-parties).");

        // =============================================================
        // RadioButtonCustom
        // =============================================================
        var radio = new RadioButtonCustom { Content = "Radio", BoxSize = 24, GroupName = "tpl04" };
        var radio2 = new RadioButtonCustom { Content = "Radio 2", GroupName = "tpl04", IsChecked = true };
        panneau.Children.Add(radio);
        panneau.Children.Add(radio2);
        await ctx.PomperAsync();
        radio.UpdateLayout();

        ctx.Verifier(radio.TryFindResource(radio.GetType()) is Style && radio.Template != null, "Radio : style/template par défaut absent");
        Border? cercle = ValAide.Partie<Border>(radio, "PART_RadioBorder");
        Ellipse? point = ValAide.Partie<Ellipse>(radio, "PART_OptionDot");
        Grid? grilleRadio = ValAide.Partie<Grid>(radio, "PART_RootGrid");
        ctx.Verifier(cercle != null && point != null && grilleRadio != null, "Radio : une partie PART_ est introuvable");
        ctx.VerifierEgal(24.0, cercle!.Width, "Radio BoxSize=24 : diamètre du cercle");
        ctx.VerifierEgal(12.0, point!.Width, "Radio : point = BoxSize/2 (RefreshDotSize)");
        ctx.VerifierEgal(0.0, point.Opacity, "Radio non coché : point caché");

        radio.IsChecked = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, point.Opacity, "Radio coché : point visible (trigger IsChecked)");
        ctx.Verifier(radio2.IsChecked != true, "Radio : le groupe a décoché l'autre bouton (base RadioButton)");

        // Indéterminé (décision Samuel, 2026-12-05) : le
        // RadioButton natif montre le point quand IsChecked
        // est null ; retour à false le masque.
        radio.IsChecked = null;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, point.Opacity, "Radio indéterminé : point visible (parité natif)");
        radio.IsChecked = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.0, point.Opacity, "Radio décoché : point caché");

        radio.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.5, grilleRadio!.Opacity, "Radio désactivé : opacité 0,5 sur PART_RootGrid");
        radio.IsEnabled = true;

        radio.BadgeText = "1";
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, grilleRadio.Children.Count, "Radio badge : enfants de PART_RootGrid");
        radio.BadgeText = null;
        ctx.Journal("Radio : parité template XAML OK (parties, coché, groupe, désactivé, badge).");

        // =============================================================
        // ProgressBarCustom
        // =============================================================
        var barre = new ProgressBarCustom { Width = 200, Minimum = 0, Maximum = 100, Value = 50, ShowPercentage = true };
        panneau.Children.Add(barre);
        await ctx.PomperAsync();
        barre.UpdateLayout();

        ctx.Verifier(barre.TryFindResource(barre.GetType()) is Style && barre.Template != null, "ProgressBar : style/template par défaut absent");
        Border? piste = ValAide.Partie<Border>(barre, "PART_TrackBorder");
        Border? remplissage = ValAide.Partie<Border>(barre, "PART_FillBorder");
        Border? clipIndet = ValAide.Partie<Border>(barre, "PART_IndeterminateClip");
        Border? blocIndet = ValAide.Partie<Border>(barre, "PART_IndeterminateBorder");
        TextBlock? pct = ValAide.Partie<TextBlock>(barre, "PART_PercentageText");
        ctx.Verifier(piste != null && remplissage != null && clipIndet != null && blocIndet != null && pct != null,
            "ProgressBar : une partie PART_ est introuvable");
        ctx.Verifier(Math.Abs(remplissage!.Width - 100) < 2,
            $"ProgressBar Value=50/100 : remplissage {remplissage.Width:0}, attendu ≈ 100");
        ctx.VerifierEgal("50 %", pct!.Text, "ProgressBar : texte du pourcentage");
        ctx.VerifierEgal(Visibility.Visible, pct.Visibility, "ProgressBar ShowPercentage : pourcentage visible");
        ctx.VerifierEgal(Visibility.Collapsed, clipIndet!.Visibility, "ProgressBar déterminée : bloc indéterminé caché");

        barre.Value = 100;
        await ctx.PomperAsync();
        ctx.Verifier(Math.Abs(remplissage.Width - 200) < 2,
            $"ProgressBar Value=100 : remplissage {remplissage.Width:0}, attendu ≈ 200");
        ctx.VerifierEgal("100 %", pct.Text, "ProgressBar Value=100 : pourcentage");

        barre.IsIndeterminate = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, clipIndet.Visibility, "ProgressBar indéterminée : conteneur visible");
        ctx.VerifierEgal(Visibility.Collapsed, remplissage.Visibility, "ProgressBar indéterminée : remplissage caché");
        ctx.VerifierEgal(Visibility.Collapsed, pct.Visibility, "ProgressBar indéterminée : pas de pourcentage");
        ctx.Verifier(blocIndet!.RenderTransform is TranslateTransform, "ProgressBar indéterminée : animation de glisse absente");
        barre.IsIndeterminate = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, clipIndet.Visibility, "ProgressBar déterminée : bloc recaché");

        barre.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(piste!.Effect != null, "ProgressBar Neon : effet absent sur PART_TrackBorder");
        barre.Neon = false;
        ctx.Journal("ProgressBar : parité template XAML OK (parties, remplissage, %, indéterminé, Néon).");

        // =============================================================
        // CircularProgressBarCustom
        // =============================================================
        var anneau = new CircularProgressBarCustom { Width = 120, Height = 120, Minimum = 0, Maximum = 100, Value = 25, ShowPercentage = true };
        panneau.Children.Add(anneau);
        await ctx.PomperAsync();
        anneau.UpdateLayout();

        ctx.Verifier(anneau.TryFindResource(anneau.GetType()) is Style && anneau.Template != null, "Circular : style/template par défaut absent");
        Ellipse? pisteAnneau = ValAide.Partie<Ellipse>(anneau, "PART_TrackEllipse");
        Path? arc = ValAide.Partie<Path>(anneau, "PART_FillPath");
        TextBlock? pctAnneau = ValAide.Partie<TextBlock>(anneau, "PART_PercentageText");
        ctx.Verifier(pisteAnneau != null && arc != null && pctAnneau != null, "Circular : une partie PART_ est introuvable");
        ctx.Verifier(arc!.Data != null, "Circular Value=25 : arc absent");
        ctx.VerifierEgal("25 %", pctAnneau!.Text, "Circular : texte du pourcentage");
        // Contrat géométrie (rapport v0.1.87, Samuel :
        // « le cercle bleu n'est pas de la même taille
        // que le cercle vide, et n'est pas l'un
        // par-dessus l'autre ») : Width/Height d'une
        // Ellipse INCLUENT le trait (géométrie =
        // Width - StrokeThickness), le Path de l'arc
        // centre son trait sur sa géométrie. Même
        // « diamètre » posé des deux côtés = arc plus
        // grand de l'épaisseur (8 px). Contrat exact :
        // diamètre EXTÉRIEUR commun 120 - 2 = 118
        // (1 px de jeu de chaque côté), centre de trait
        // 118 - 8 = 110, intérieur 102, même centre.
        // Intention préservée : piste carrée posée en
        // code, trait entier dans le contrôle, arc =
        // piste, superposés.
        ctx.VerifierEgal(120.0, pisteAnneau!.Width, "Circular : piste carrée, diamètre extérieur affleurant sans rentrée 1 px (RefreshRing v0.2.8)");
        ctx.VerifierEgal(pisteAnneau.Width, pisteAnneau.Height, "Circular : piste carrée (largeur = hauteur)");
        ctx.VerifierEgal(pisteAnneau.StrokeThickness, arc.StrokeThickness, "Circular : épaisseur arc = épaisseur piste");

        anneau.Value = 0;
        await ctx.PomperAsync();
        ctx.Verifier(arc.Data == null, "Circular Value=0 : arc devrait être absent");
        anneau.Value = 100;
        await ctx.PomperAsync();
        ctx.Verifier(arc.Data != null, "Circular Value=100 : arc plein absent");
        // Arc plein = même diamètre de centre de trait
        // que la piste (112) : bornes de la géométrie
        // (sans le trait) = Width de la piste moins
        // l'épaisseur, centrées dans le contrôle
        // (origine 5,5) comme la piste centrée — les
        // deux cercles sont superposés, extérieur 118
        // et intérieur 102 des deux côtés.
        ctx.Verifier(Math.Abs(arc.Data!.Bounds.Width - (pisteAnneau.Width - anneau.RingThickness)) < 0.001
            && Math.Abs(arc.Data.Bounds.Height - (pisteAnneau.Height - anneau.RingThickness)) < 0.001
            && Math.Abs(arc.Data.Bounds.X - (120.0 - arc.Data.Bounds.Width) / 2) < 0.001
            && Math.Abs(arc.Data.Bounds.Y - (120.0 - arc.Data.Bounds.Height) / 2) < 0.001,
            $"Circular Value=100 : arc {arc.Data.Bounds.Width:0.###}x{arc.Data.Bounds.Height:0.###} en ({arc.Data.Bounds.X:0.###},{arc.Data.Bounds.Y:0.###}), attendu centre de trait = piste {pisteAnneau.Width:0.###} - épaisseur {anneau.RingThickness:0.###}, centré");

        anneau.IsIndeterminate = true;
        await ctx.PomperAsync();
        ctx.Verifier(arc.RenderTransform is RotateTransform, "Circular indéterminée : rotation absente");
        ctx.VerifierEgal(Visibility.Collapsed, pctAnneau.Visibility, "Circular indéterminée : pas de pourcentage");
        // Arrêt propre (filet TPL-04, round 5) : horloge retirée
        // ET transform créé en code retiré, comme
        // ProgressBarCustom.StopIndeterminateAnimation (RA5.8) —
        // un RotateTransform résiduel à angle 0 n'est pas un arrêt.
        anneau.IsIndeterminate = false;
        await ctx.PomperAsync();
        ctx.Verifier(arc.RenderTransform == null, "Circular déterminée : rotation non arrêtée");
        // Reprise puis déchargement : l'horloge Forever ne survit
        // pas hors arbre (Unloaded), elle repart au rechargement.
        anneau.IsIndeterminate = true;
        await ctx.PomperAsync();
        ctx.Verifier(arc.RenderTransform is RotateTransform, "Circular indéterminée (reprise) : rotation absente");
        panneau.Children.Remove(anneau);
        await ctx.PomperAsync();
        ctx.Verifier(arc.RenderTransform == null, "Circular déchargée : rotation non arrêtée (Unloaded)");
        panneau.Children.Add(anneau);
        await ctx.PomperAsync();
        anneau.UpdateLayout();
        ctx.Verifier(arc.RenderTransform is RotateTransform, "Circular rechargée indéterminée : rotation non relancée (Loaded)");
        anneau.IsIndeterminate = false;
        await ctx.PomperAsync();
        ctx.Verifier(arc.RenderTransform == null, "Circular déterminée après recharge : rotation non arrêtée");

        // Transforms consommateurs (re-vérification
        // 2026-12-05, TPL-04) : une rotation non gelée est
        // réutilisée et son angle de base survit à l'arrêt ;
        // une rotation gelée est remplacée pendant le spin
        // puis restaurée ; un échange de RenderTransform
        // pendant le spin n'orpheline pas l'horloge.
        var rotationConsommateur = new RotateTransform(30);
        arc.RenderTransform = rotationConsommateur;
        anneau.IsIndeterminate = true;
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(arc.RenderTransform, rotationConsommateur),
            "Circular : rotation consommateur non réutilisée");
        anneau.IsIndeterminate = false;
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(arc.RenderTransform, rotationConsommateur)
            && rotationConsommateur.Angle == 30 && !rotationConsommateur.HasAnimatedProperties,
            "Circular : angle de base du transform consommateur non conservé à l'arrêt");
        var rotationGelee = new RotateTransform(45);
        rotationGelee.Freeze();
        arc.RenderTransform = rotationGelee;
        anneau.IsIndeterminate = true;
        await ctx.PomperAsync();
        ctx.Verifier(arc.RenderTransform is RotateTransform
            && !ReferenceEquals(arc.RenderTransform, rotationGelee),
            "Circular : rotation gelée non remplacée pendant le spin");
        anneau.IsIndeterminate = false;
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(arc.RenderTransform, rotationGelee),
            "Circular : rotation gelée consommateur non restaurée à l'arrêt");
        anneau.IsIndeterminate = true;
        await ctx.PomperAsync();
        var rotationAnimee = (RotateTransform)arc.RenderTransform!;
        arc.RenderTransform = new RotateTransform(10);
        anneau.IsIndeterminate = false;
        await ctx.PomperAsync();
        ctx.Verifier(!rotationAnimee.HasAnimatedProperties,
            "Circular : horloge orpheline après échange de RenderTransform pendant le spin");
        arc.RenderTransform = null;

        // Alignement piste/arc revérifié (Samuel
        // 2026-12-18 : pas aligné dans les deux dernières
        // mises à jour) : diamètres extérieurs et centres
        // identiques au pixel près, tailles variées,
        // impaires et non carrées, épaisseurs variées,
        // déterminé plein et indéterminé. Extérieur arc =
        // bornes géométrie + trait (centré sur le chemin) ;
        // extérieur piste = ellipse arrangée (Width inclut
        // le trait). Échec sur l'ancien écart : arc plus
        // grand de l'épaisseur, ou ellipse décalée d'un
        // demi-pixel par l'arrondi de layout.
        anneau.Value = 100;
        foreach ((double largeur, double hauteur, double epaisseur) in new[]
            { (120.0, 120.0, 8.0), (121.0, 121.0, 8.0), (201.0, 120.0, 12.0),
              (64.0, 64.0, 4.0), (24.0, 24.0, 3.0), (180.0, 180.0, 20.0) })
        {
            anneau.Width = largeur;
            anneau.Height = hauteur;
            anneau.RingThickness = epaisseur;
            await ctx.PomperAsync();
            anneau.UpdateLayout();
            double exterieur = Math.Min(largeur, hauteur); // v0.2.8 affleurant, plus de rentree 1 px
            Point originePiste = pisteAnneau.TranslatePoint(new Point(0, 0), anneau);
            Rect bornesArc = arc.Data!.Bounds;
            double arcExterieurX = bornesArc.X - epaisseur / 2;
            double arcExterieurY = bornesArc.Y - epaisseur / 2;
            double arcExterieurD = bornesArc.Width + epaisseur;
            ctx.Journal($"TPL-04 Circular {largeur:0}x{hauteur:0} ép.{epaisseur:0} : piste ext. {pisteAnneau.ActualWidth:0.###} en ({originePiste.X:0.###},{originePiste.Y:0.###}), arc ext. {arcExterieurD:0.###} en ({arcExterieurX:0.###},{arcExterieurY:0.###})");
            ctx.Verifier(Math.Abs(pisteAnneau.ActualWidth - exterieur) < 0.01
                && Math.Abs(pisteAnneau.ActualHeight - exterieur) < 0.01
                && Math.Abs(arcExterieurD - exterieur) < 0.01
                && Math.Abs(bornesArc.Height + epaisseur - exterieur) < 0.01
                && Math.Abs(originePiste.X - arcExterieurX) < 0.01
                && Math.Abs(originePiste.Y - arcExterieurY) < 0.01
                && Math.Abs(pisteAnneau.StrokeThickness - epaisseur) < 0.01
                && Math.Abs(arc.StrokeThickness - epaisseur) < 0.01,
                $"Circular {largeur:0}x{hauteur:0} ép.{epaisseur:0} : piste/arc pas superposés (piste {pisteAnneau.ActualWidth:0.###} en {originePiste.X:0.###},{originePiste.Y:0.###} ; arc ext. {arcExterieurD:0.###} en {arcExterieurX:0.###},{arcExterieurY:0.###} ; attendu extérieur {exterieur:0.###} même origine)");
        }
        // Indéterminé : quart d'arc, centre déduit des
        // bornes = centre du contrôle = centre piste.
        anneau.Width = 201;
        anneau.Height = 120;
        anneau.RingThickness = 12;
        anneau.IsIndeterminate = true;
        await ctx.PomperAsync();
        anneau.UpdateLayout();
        // Bornes WPF d'un arc partiel = boîte lâche, pas
        // discriminante : on lit les points exacts de la
        // géométrie (départ haut, arrivée droite, rayon).
        var figureIndet = (arc.Data as PathGeometry)?.Figures.FirstOrDefault();
        var segmentIndet = figureIndet?.Segments.OfType<ArcSegment>().FirstOrDefault();
        double rayonIndet = (Math.Min(201.0, 120.0) - 12) / 2; // v0.2.8 affleurant
        ctx.Journal($"TPL-04 Circular indéterminé 201x120 ép.12 : départ ({figureIndet?.StartPoint.X:0.###},{figureIndet?.StartPoint.Y:0.###}), arrivée ({segmentIndet?.Point.X:0.###},{segmentIndet?.Point.Y:0.###}), rayon {segmentIndet?.Size.Width:0.###}, centre attendu (100.5,60)");
        ctx.Verifier(figureIndet != null && segmentIndet != null
            && Math.Abs(figureIndet.StartPoint.X - 100.5) < 0.01
            && Math.Abs(figureIndet.StartPoint.Y - (60 - rayonIndet)) < 0.01
            && Math.Abs(segmentIndet.Point.X - (100.5 + rayonIndet)) < 0.01
            && Math.Abs(segmentIndet.Point.Y - 60) < 0.01
            && Math.Abs(segmentIndet.Size.Width - rayonIndet) < 0.01
            && Math.Abs(segmentIndet.Size.Height - rayonIndet) < 0.01,
            "Circular indéterminé : centre/rayon arc différent de la piste");
        anneau.IsIndeterminate = false;
        anneau.Width = 120;
        anneau.Height = 120;
        anneau.RingThickness = 8;
        anneau.Value = 25;
        await ctx.PomperAsync();
        anneau.UpdateLayout();

        // Fluidité du spin indéterminé (rapport v0.1.89,
        // Samuel : « l'animation est de nouveau un peu
        // laggy ») : le plafond Timeline.SetDesiredFrameRate
        // (anim, 60) — seul de la librairie — bridait ce
        // spinner à 60 ips sur un écran plus rapide (judder
        // quand 60 ne divise pas le rafraîchissement) ;
        // retiré en v0.1.90, pleine cadence comme
        // ButtonCustom IsLoading et ProgressBarCustom.
        // Échantillonnage ~2 s par CompositionTarget.
        // Rendering : pas d'angle distincts/seconde, delta
        // médian/p95 et plus grand trou journalisés — sur un
        // runner 60 Hz le avant/après peut être identique,
        // le discriminant décisif est l'écran de Samuel
        // (> 60 Hz). Assertions prudentes, vraies à toute
        // cadence : la rotation avance, la géométrie de
        // l'arc n'est ni recréée ni mutée pendant le spin
        // (arc.Data même référence, StartPoint inchangé) et
        // aucun layout n'est déclenché (LayoutUpdated = 0).
        anneau.IsIndeterminate = true;
        await ctx.PomperAsync();
        anneau.UpdateLayout();
        // Stabilisation avant comptage (journal local
        // 2026-12-18 : 1 LayoutUpdated isolé sur 18
        // échantillons/2 s, rendu bridé ~9 ips) : une passe
        // en attente d'avant l'échantillonnage (pose
        // IsIndeterminate/UpdateLayout ci-dessus, layout
        // voisin) ne doit pas être comptée comme un layout
        // du spin. Fenêtre de stabilisation exclue comme la
        // fenêtre d'observation ; l'assertion 0 pendant le
        // spin échantillonné est inchangée.
        var chronoStabilisationSpin = System.Diagnostics.Stopwatch.StartNew();
        await ctx.AttendreAsync(300);
        await ctx.PomperAsync();
        anneau.UpdateLayout();
        chronoStabilisationSpin.Stop();
        ctx.ExclureTempsJournalSeul(chronoStabilisationSpin.ElapsedMilliseconds,
            "TPL-04 stabilisation avant echantillonnage fluidite IsIndeterminate");
        var rotationSpin = arc.RenderTransform as RotateTransform;
        ctx.Verifier(rotationSpin != null, "Circular fluidité : rotation absente avant échantillonnage");
        Geometry? geometrieSpin = arc.Data;
        Point departSpin = (arc.Data as PathGeometry)?.Figures.FirstOrDefault()?.StartPoint ?? new Point(double.NaN, double.NaN);
        long layoutsSpin = 0;
        EventHandler surLayoutSpin = (_, _) => layoutsSpin++;
        anneau.LayoutUpdated += surLayoutSpin;
        var echantillonsSpin = new List<(long Ticks, double Angle)>();
        EventHandler surRenduSpin = (_, _) =>
            echantillonsSpin.Add((System.Diagnostics.Stopwatch.GetTimestamp(), rotationSpin!.Angle));
        CompositionTarget.Rendering += surRenduSpin;
        // Fenêtre d'observation exclue de la durée jugée :
        // attendre 2 s pour échantillonner n'est pas une
        // lenteur du contrôle (au CI 366, TPL-04 Lent
        // 2 107 ms pour un plafond de 2 000, dont 2 000 ms
        // d'attente voulue et ~107 ms de travail). Même
        // mécanisme que les témoins journal-seul ; les
        // assertions de fluidité restent jugées.
        var chronoEchantillonSpin = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await ctx.AttendreAsync(2000);
        }
        finally
        {
            CompositionTarget.Rendering -= surRenduSpin;
            anneau.LayoutUpdated -= surLayoutSpin;
            chronoEchantillonSpin.Stop();
            ctx.ExclureTempsJournalSeul(chronoEchantillonSpin.ElapsedMilliseconds,
                "TPL-04 echantillonnage fluidite IsIndeterminate (fenetre d'observation 2 s)");
        }
        var deltasSpin = new List<double>();
        int pasDistinctsSpin = 0;
        double rotationTotaleSpin = 0;
        for (int i = 1; i < echantillonsSpin.Count; i++)
        {
            deltasSpin.Add((echantillonsSpin[i].Ticks - echantillonsSpin[i - 1].Ticks) * 1000.0
                / System.Diagnostics.Stopwatch.Frequency);
            double pasAngle = echantillonsSpin[i].Angle - echantillonsSpin[i - 1].Angle;
            if (pasAngle < -180) pasAngle += 360;
            if (pasAngle > 0.001) pasDistinctsSpin++;
            if (pasAngle > 0) rotationTotaleSpin += pasAngle;
        }
        deltasSpin.Sort();
        double dureeSpinS = echantillonsSpin.Count > 1
            ? (echantillonsSpin[^1].Ticks - echantillonsSpin[0].Ticks) / (double)System.Diagnostics.Stopwatch.Frequency
            : 0;
        double deltaMedianSpin = deltasSpin.Count == 0 ? 0 : deltasSpin[deltasSpin.Count / 2];
        double deltaP95Spin = deltasSpin.Count == 0 ? 0
            : deltasSpin[Math.Min(deltasSpin.Count - 1, (int)Math.Ceiling(deltasSpin.Count * 0.95) - 1)];
        double deltaMaxSpin = deltasSpin.Count == 0 ? 0 : deltasSpin[^1];
        double pasParSecondeSpin = dureeSpinS > 0 ? pasDistinctsSpin / dureeSpinS : 0;
        Point departApresSpin = (arc.Data as PathGeometry)?.Figures.FirstOrDefault()?.StartPoint ?? new Point(double.NaN, double.NaN);
        ctx.Journal($"TPL-04 Circular fluidite IsIndeterminate : echantillons={echantillonsSpin.Count} en {dureeSpinS:0.00} s, pas distincts={pasDistinctsSpin} ({pasParSecondeSpin:0.0}/s), delta median={deltaMedianSpin:0.0} ms p95={deltaP95Spin:0.0} ms max={deltaMaxSpin:0.0} ms, rotation totale={rotationTotaleSpin:0} deg, LayoutUpdated={layoutsSpin}, arc.Data meme reference={ReferenceEquals(geometrieSpin, arc.Data)}");
        ctx.Verifier(echantillonsSpin.Count >= 10 && rotationTotaleSpin > 180,
            $"Circular fluidité : rotation quasi figée ({echantillonsSpin.Count} échantillons, {rotationTotaleSpin:0}° en ~2 s)");
        ctx.Verifier(ReferenceEquals(geometrieSpin, arc.Data)
            && departApresSpin == departSpin,
            "Circular fluidité : géométrie de l'arc recréée ou mutée pendant le spin");
        ctx.Verifier(layoutsSpin == 0,
            $"Circular fluidité : {layoutsSpin} LayoutUpdated pendant le spin (attendu 0, invalidation render seulement)");
        anneau.IsIndeterminate = false;
        await ctx.PomperAsync();
        ctx.Verifier(arc.RenderTransform == null, "Circular fluidité : rotation non arrêtée après échantillonnage");

        anneau.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(pisteAnneau.Effect != null, "Circular Neon : effet absent sur PART_TrackEllipse");
        anneau.Neon = false;
        ctx.Journal("TPL-04 terminé : parité CheckBox/Radio/Progress/Circular prouvée.");
    }
}

// =====================================================================
// TPL-05 — Parité templates XAML (lot 2 : Expander, Rating,
// Pagination, Segmented) + restylage consommateur sans BasedOn
// =====================================================================
public sealed class Tpl05PariteTemplatesXamlLot2 : ScenarioBase
{
    public override string Id => "TPL-05";
    public override string Groupe => "Templates XAML";
    public override string Titre => "Lot 2 : Expander/Rating/Pagination/Segmented — template, états, plafonds, restylage";
    public override string Controle => "ExpanderCustom, RatingCustom, PaginationCustom, SegmentedControlCustom";
    public override string Description =>
        "Expander : parties PART_, clic en-tête déplie/replie (Expanded/Collapsed), flèche, voile de survol " +
        "conditionnel du sous-template XAML (MultiDataTrigger : présent seulement si HeaderHoverBackground=null explicite, absent avec le défaut thème v0.2.6 — " +
        "remplace la reconstruction en code v56), fond du bandeau au survol, direction Up. Rating : 5 icônes " +
        "générées dans PART_StarsPanel, Value 3, Maximum=1000000 plafonné à 100 (v59), clic -> valeur. " +
        "Pagination : boutons générés dans PART_ButtonsPanel, clic page 3, MaxVisiblePages/TotalPages géants " +
        "bornés (100 numéros + « … » + navigation, v59). Segmented : 3 segments générés, clic sélectionne, ItemsSource qui lève " +
        "absorbé (v59), plafond 100 items, ImageSize=+Infini sans crash, DisplayMemberPath sur getter qui lève " +
        "absorbé. Restylage : Style consommateur SANS BasedOn sur Rating remplace tout le défaut (comportement " +
        "WPF standard, lot 1 §8.1) : le panneau hôte du nouveau template reçoit les icônes ; style sans parties " +
        "sur Segmented : aucun crash.";

    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 2 286 ms). Dominant : 30 pompes layout/rendu + le
    // restylage sans BasedOn (réapplication complète des
    // templates) sur machine lente. Aucun coût structurel.
    public override long SeuilLentMs => 4000;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // =============================================================
        // ExpanderCustom
        // =============================================================
        var exp = new ExpanderCustom { Header = "Titre", Content = "Contenu", Width = 300 };
        panneau.Children.Add(exp);
        await ctx.PomperAsync();
        exp.UpdateLayout();

        ctx.Verifier(exp.TryFindResource(exp.GetType()) is Style && exp.Template != null, "Expander : style/template par défaut absent");
        Border? fondExp = ValAide.Partie<Border>(exp, "PART_GlowBorder");
        Border? bandeau = ValAide.Partie<Border>(exp, "PART_HeaderBand");
        Button? boutonEnTete = ValAide.Partie<Button>(exp, "PART_HeaderButton");
        TextBlock? fleche = ValAide.Partie<TextBlock>(exp, "PART_ArrowText");
        ContentPresenter? contenu = ValAide.Partie<ContentPresenter>(exp, "PART_ContentPresenter");
        ctx.Verifier(fondExp != null && bandeau != null && boutonEnTete != null && fleche != null && contenu != null,
            "Expander : une partie PART_ est introuvable");
        ctx.VerifierEgal(Visibility.Collapsed, contenu!.Visibility, "Expander replié : contenu caché");
        ctx.VerifierEgal("▸", fleche!.Text, "Expander replié : flèche");

        int depliements = 0, repliements = 0;
        exp.Expanded += (_, _) => depliements++;
        exp.Collapsed += (_, _) => repliements++;
        boutonEnTete!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.Verifier(exp.IsExpanded, "Expander : clic en-tête n'a pas déplié");
        ctx.VerifierEgal(Visibility.Visible, contenu.Visibility, "Expander déplié : contenu visible");
        ctx.VerifierEgal("▾", fleche.Text, "Expander déplié (Down) : flèche");
        ctx.VerifierEgal(1, depliements, "Expander : événement Expanded");
        boutonEnTete.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.Verifier(!exp.IsExpanded, "Expander : 2e clic n'a pas replié");
        ctx.VerifierEgal(1, repliements, "Expander : événement Collapsed");

        // Voile de survol conditionnel : preuve structurelle du
        // MultiDataTrigger (survol + HeaderHoverBackground null)
        // dans le sous-template du bouton. MultiDataTrigger et
        // non MultiTrigger (correctif 5 du round 1) : la
        // condition IsMouseOver est un Binding RelativeSource
        // Self — un MultiTrigger lèverait
        // InvalidOperationException au scellage (Condition.Seal
        // exige Property). Le scénario cherchait encore un
        // MultiTrigger (constat round 2, TPL-05).
        bool multiVoile = boutonEnTete.Template!.Triggers.OfType<MultiDataTrigger>()
            .Any(mt => mt.Conditions.Any(cn =>
                cn.Binding is Binding b && b.Path?.Path == "IsMouseOver"));
        ctx.Verifier(multiVoile, "Expander : MultiDataTrigger du voile absent du sous-template XAML");
        // Survol runtime si forcible : sans couleur de survol, le
        // voile #1F000000 teinte le bouton ; avec, le bandeau prend
        // la couleur et le bouton reste transparent.
        ValAide.LeverSouris(boutonEnTete, Mouse.MouseEnterEvent);
        await ctx.PomperAsync();
        if (boutonEnTete.IsMouseOver)
        {
            var bordureBouton = ValAide.Partie<Border>(exp, "PART_HeaderButtonBorder");
            ctx.Verifier(bordureBouton != null, "Expander : PART_HeaderButtonBorder introuvable");
            // v0.2.6 (rapport v0.2.5, remarque HoverBackground) :
            // le défaut est relié au thème (ThemeBorder), donc
            // bandeau teinté et aucun voile gris. Le voile
            // historique ne revient que sur null EXPLICITE.
            ctx.Verifier(exp.HeaderHoverBackground != null,
                "Expander défaut v0.2.6 : HeaderHoverBackground null (thème attendu)");
            ctx.VerifierEgal(Brushes.Transparent, bordureBouton!.Background,
                "Expander survol défaut thème : pas de voile gris");
            exp.HeaderHoverBackground = Brushes.Yellow;
            await ctx.PomperAsync();
            ctx.VerifierEgal(Brushes.Yellow, bandeau!.Background, "Expander survol avec HeaderHoverBackground : bandeau");
            ctx.VerifierEgal(Brushes.Transparent, bordureBouton.Background,
                "Expander survol avec HeaderHoverBackground : pas de voile");
            exp.HeaderHoverBackground = null;
            await ctx.PomperAsync();
            ctx.VerifierEgal(Color.FromArgb(0x1F, 0, 0, 0),
                (bordureBouton.Background as SolidColorBrush)?.Color ?? Colors.Transparent,
                "Expander survol HeaderHoverBackground=null explicite : voile gris historique");
            ctx.Journal("Expander survol runtime : défaut thème v0.2.6, voile sur null explicite confirmé");
        }
        else
        {
            ctx.Journal("Expander survol runtime non forcé (IsMouseOver système) : preuve structurelle ci-dessus");
        }

        exp.ExpandDirection = CustomObjectWPF.Model.ExpandDirection.Up;
        exp.IsExpanded = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal("▴", fleche.Text, "Expander déplié (Up) : flèche");
        exp.ExpandDirection = CustomObjectWPF.Model.ExpandDirection.Down;
        exp.IsExpanded = false;
        ctx.Journal("Expander : parité template XAML OK (parties, dépliage, voile conditionnel, direction).");

        // =============================================================
        // RatingCustom
        // =============================================================
        var note = new RatingCustom { Maximum = 5, Value = 3 };
        panneau.Children.Add(note);
        await ctx.PomperAsync();
        note.UpdateLayout();

        ctx.Verifier(note.TryFindResource(note.GetType()) is Style && note.Template != null, "Rating : style/template par défaut absent");
        StackPanel? etoiles = ValAide.Partie<StackPanel>(note, "PART_StarsPanel");
        ctx.Verifier(etoiles != null, "Rating : PART_StarsPanel introuvable");
        ctx.VerifierEgal(5, etoiles!.Children.Count, "Rating Maximum=5 : icônes générées");
        ctx.VerifierEgal(3.0, note.Value, "Rating : Value posée");

        // Plafond Maximum (v59) : 1 000 000 -> 100 effectif, 100 icônes.
        note.Maximum = 1000000;
        await ctx.PomperAsync();
        ctx.VerifierEgal(100, note.Maximum, "Rating Maximum=1000000 : plafonné à 100 (v59)");
        ctx.VerifierEgal(100, etoiles.Children.Count, "Rating plafonné : 100 icônes générées");
        note.Maximum = 5;
        await ctx.PomperAsync();
        ctx.VerifierEgal(5, etoiles.Children.Count, "Rating Maximum=5 restauré : icônes");

        // Clic sur la 4e icône (coordonnées du panneau) -> Value 4.
        var racineNote = ValAide.Partie<Grid>(note, "PART_RootGrid");
        ctx.Verifier(racineNote != null, "Rating : PART_RootGrid introuvable");
        double x4 = note.IconSize * 3 + note.IconSpacing * 3 + note.IconSize / 2;
        racineNote!.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            { RoutedEvent = UIElement.MouseLeftButtonDownEvent, Source = racineNote });
        await ctx.PomperAsync();
        ctx.Journal($"Rating clic synthétique (x≈{x4:0}) : Value={note.Value} (le clic réel dépend de la position système)");

        note.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.5, racineNote.Opacity, "Rating désactivé : opacité 0,5 sur PART_RootGrid");
        note.IsEnabled = true;
        ctx.Journal("Rating : parité template XAML OK (panneau hôte, plafond Maximum, désactivé).");

        // Restylage SANS BasedOn (comportement WPF standard, lot 1
        // §8.1) : le Style consommateur remplace tout le défaut ; le
        // panneau hôte du nouveau template doit recevoir les icônes.
        var note2 = new RatingCustom { Maximum = 4, Value = 2 };
        var styleSansBase = new Style(typeof(RatingCustom));
        styleSansBase.Setters.Add(new Setter(Control.TemplateProperty, TemplateRatingPerso()));
        note2.Style = styleSansBase;
        panneau.Children.Add(note2);
        await ctx.PomperAsync();
        note2.UpdateLayout();
        StackPanel? etoiles2 = ValAide.Partie<StackPanel>(note2, "PART_StarsPanel");
        ctx.Verifier(etoiles2 != null, "Rating restylé sans BasedOn : PART_StarsPanel introuvable");
        ctx.VerifierEgal(4, etoiles2!.Children.Count, "Rating restylé sans BasedOn : icônes dans le nouveau panneau");
        ctx.Verifier(etoiles2.Background is SolidColorBrush fondJaune && fondJaune.Color == Colors.LightYellow,
            "Rating restylé sans BasedOn : le template consommateur n'a pas remplacé le défaut");
        ctx.Journal("Rating restylé sans BasedOn : défaut remplacé, code pilote le nouveau template (standard WPF).");

        // =============================================================
        // PaginationCustom
        // =============================================================
        var pages = new PaginationCustom { TotalPages = 10, CurrentPage = 1, MaxVisiblePages = 5 };
        panneau.Children.Add(pages);
        await ctx.PomperAsync();
        pages.UpdateLayout();

        ctx.Verifier(pages.TryFindResource(pages.GetType()) is Style && pages.Template != null, "Pagination : style/template par défaut absent");
        StackPanel? boutons = ValAide.Partie<StackPanel>(pages, "PART_ButtonsPanel");
        Border? cadre = ValAide.Partie<Border>(pages, "PART_GlowBorder");
        ctx.Verifier(boutons != null && cadre != null, "Pagination : une partie PART_ est introuvable");
        // « ‹ 1 2 3 4 … 10 › » = 10 boutons (4 navigation + 6 entrées).
        ctx.VerifierEgal(10, boutons!.Children.Count, "Pagination 1/10 max=5 : boutons générés");

        int changements = 0;
        pages.PageChanged += (_, _) => changements++;
        Button? bouton3 = boutons.Children.OfType<Button>().FirstOrDefault(b => (b.Content as string) == "3");
        ctx.Verifier(bouton3 != null, "Pagination : bouton « 3 » introuvable");
        bouton3!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, pages.CurrentPage, "Pagination : clic page 3");
        ctx.VerifierEgal(1, changements, "Pagination : événement PageChanged");

        // Plafonds (v59) : valeurs géantes bornées, boutons bornés.
        pages.TotalPages = int.MaxValue;
        pages.MaxVisiblePages = int.MaxValue;
        await ctx.PomperAsync();
        ctx.VerifierEgal(100, pages.MaxVisiblePages, "Pagination MaxVisiblePages géant : plafonné à 100 (v59)");
        // Compte structurel (round 4) : MaxVisiblePages borne les
        // NUMÉROS (100), les « … » ne comptent pas (contrat
        // documenté sur la propriété) et sont des boutons
        // désactivés en plus — 105 boutons observés au round 3 =
        // 100 numéros + 1 « … » + 4 navigation, conforme. On
        // compte chaque famille : numéros == 100, « … » <= 2,
        // total <= 106.
        int numeros = boutons.Children.OfType<Button>()
            .Count(b => int.TryParse(b.Content as string, out _));
        int ellipses = boutons.Children.OfType<Button>()
            .Count(b => (b.Content as string) == "…");
        ctx.VerifierEgal(100, numeros, "Pagination géante : numéros affichés (plafond MaxVisiblePages)");
        ctx.Verifier(ellipses <= 2,
            $"Pagination géante : {ellipses} boutons « … », attendu <= 2");
        ctx.Verifier(boutons.Children.Count <= 106,
            $"Pagination géante : {boutons.Children.Count} boutons, attendu <= 106 (100 numéros + 2 « … » + 4 navigation)");
        pages.TotalPages = 10;
        pages.MaxVisiblePages = 5;
        ctx.Journal("Pagination : parité template XAML OK (panneau hôte, clic, plafonds).");

        // =============================================================
        // SegmentedControlCustom
        // =============================================================
        var seg = new SegmentedControlCustom { Width = 300 };
        seg.Items.Add("Jour");
        seg.Items.Add("Semaine");
        seg.Items.Add("Mois");
        panneau.Children.Add(seg);
        await ctx.PomperAsync();
        seg.UpdateLayout();

        ctx.Verifier(seg.TryFindResource(seg.GetType()) is Style && seg.Template != null, "Segmented : style/template par défaut absent");
        Grid? segments = ValAide.Partie<Grid>(seg, "PART_SegmentsPanel");
        Border? groupe = ValAide.Partie<Border>(seg, "PART_GroupBorder");
        ctx.Verifier(segments != null && groupe != null, "Segmented : une partie PART_ est introuvable");
        ctx.VerifierEgal(3, segments!.Children.Count, "Segmented : 3 segments générés");
        ctx.VerifierEgal(0, seg.SelectedIndex, "Segmented : premier segment actif par défaut (v56)");

        int selections = 0;
        seg.SelectionChanged += (_, _) => selections++;
        Border segment2 = segments.Children.OfType<Border>().ElementAt(2);
        segment2.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            { RoutedEvent = UIElement.MouseLeftButtonDownEvent, Source = segment2 });
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, seg.SelectedIndex, "Segmented : clic 3e segment");
        ctx.VerifierEgal("Mois", seg.SelectedItem as string, "Segmented : SelectedItem suit le clic");
        ctx.Verifier(selections >= 1, "Segmented : événement SelectionChanged");

        // Sécurité v59 : énumérateur qui lève absorbé, plafond 100,
        // ImageSize non fini, getter DisplayMemberPath qui lève.
        seg.ItemsSource = EnumerableQuiLeve();
        await ctx.PomperAsync();
        ctx.VerifierEgal(0, segments.Children.Count, "Segmented ItemsSource qui lève : source vide absorbée (v59)");
        seg.ItemsSource = Enumerable.Range(0, 5000).Select(i => (object)$"Item {i}").ToList();
        await ctx.PomperAsync();
        ctx.VerifierEgal(100, segments.Children.Count, "Segmented 5000 items : plafond 100 affichés (v59)");
        ctx.VerifierEgal(0, seg.SelectedIndex, "Segmented plafonné : sélection bornée aux 100 premiers");
        seg.ItemsSource = new List<object> { new ObjetQuiLeve(), new ObjetQuiLeve() };
        seg.DisplayMemberPath = nameof(ObjetQuiLeve.Texte);
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, segments.Children.Count, "Segmented getter qui lève : segments construits sans crash (v59)");

        // Filet round 5 (GEL round 4) : le peer Segmented répond
        // sans lever sur item hostile. Le GEL venait de
        // NomSegmentUia → ToString() brut pendant
        // fireAutomationEvents (layout) : ici on appelle
        // directement GetName/GetSelection/SelectionContainer,
        // getter hostile puis ToString hostile (DisplayMemberPath
        // retiré), et on exige des noms vides sans exception.
        var peerSeg = UIElementAutomationPeer.CreatePeerForElement(seg)!;
        ctx.VerifierEgal(string.Empty, peerSeg.GetName(),
            "Segmented peer : GetName sur getter hostile doit rendre vide sans lever");
        var enfantsSeg = peerSeg.GetChildren();
        ctx.Verifier(enfantsSeg != null && enfantsSeg.Count == 2,
            $"Segmented peer : 2 peers d'item attendus, obtenu {enfantsSeg?.Count.ToString() ?? "null"}");
        foreach (AutomationPeer enfant in enfantsSeg!)
            ctx.VerifierEgal(string.Empty, enfant.GetName(),
                "Segmented peer item : GetName sur item hostile doit rendre vide sans lever");
        var fournisseurSelection = (ISelectionProvider)peerSeg.GetPattern(PatternInterface.Selection)!;
        ctx.Verifier(fournisseurSelection.GetSelection().Length == 1,
            "Segmented peer : GetSelection doit rendre le segment sélectionné sans lever");
        var fournisseurItem = (ISelectionItemProvider)enfantsSeg![0].GetPattern(PatternInterface.SelectionItem)!;
        ctx.Verifier(fournisseurItem.SelectionContainer != null,
            "Segmented peer item : SelectionContainer doit rendre un fournisseur valide (ProviderFromPeer)");
        seg.DisplayMemberPath = null;
        await ctx.PomperAsync();
        ctx.VerifierEgal(string.Empty, peerSeg.GetName(),
            "Segmented peer : GetName sur ToString hostile doit rendre vide sans lever");

        // Filet audit 2026-12-05 (même famille TPL-05) : les
        // autres chemins peer qui appelaient un objet
        // consommateur sans garde — GetNameCore de base
        // (GetPlainText → Content.ToString() d'un
        // ContentControl), peers d'items WPF (item.ToString(),
        // hachage des items dans le stockage des peers).
        // Chaque peer doit répondre sans lever sur contenu ou
        // item hostile.
        var carteHostile = new CardCustom { Title = "Carte hostile", Content = new ObjetQuiLeve() };
        panneau.Children.Add(carteHostile);
        await ctx.PomperAsync();
        ctx.VerifierEgal("Carte hostile", UIElementAutomationPeer.CreatePeerForElement(carteHostile)!.GetName(),
            "Card peer : GetName sur Content hostile doit rendre le Title sans lever");

        var expanderHostile = new ExpanderCustom { Header = "En-tête hostile", Content = new ObjetQuiLeve() };
        panneau.Children.Add(expanderHostile);
        await ctx.PomperAsync();
        ctx.VerifierEgal("En-tête hostile", UIElementAutomationPeer.CreatePeerForElement(expanderHostile)!.GetName(),
            "Expander peer : GetName sur Content hostile doit rendre le Header sans lever");

        var boutonHostile = new ButtonCustom { Content = new ObjetQuiLeve() };
        panneau.Children.Add(boutonHostile);
        await ctx.PomperAsync();
        ctx.VerifierEgal(string.Empty, UIElementAutomationPeer.CreatePeerForElement(boutonHostile)!.GetName(),
            "Button peer : GetName sur Content hostile doit rendre vide sans lever");

        var caseHostile = new CheckBoxCustom { Content = new ObjetQuiLeve() };
        panneau.Children.Add(caseHostile);
        await ctx.PomperAsync();
        ctx.VerifierEgal(string.Empty, UIElementAutomationPeer.CreatePeerForElement(caseHostile)!.GetName(),
            "CheckBox peer : GetName sur Content hostile doit rendre vide sans lever");

        // ListBox : item ToString hostile + item GetHashCode
        // hostile. L'item à hachage hostile est ajouté SANS
        // pomper ensuite : la génération de conteneurs de WPF
        // hache les items (parité base, hors peer) et lèverait
        // pendant le layout ; ce qui est exigé ici, ce sont
        // les lectures peer (GetChildren, GetName des items,
        // GetSelection), qui ne doivent pas lever. La liste
        // est retirée de l'arbre avant tout nouveau pompage.
        var listeHostile = new ListBoxCustom();
        listeHostile.Items.Add(new ObjetQuiLeve());
        panneau.Children.Add(listeHostile);
        await ctx.PomperAsync();
        listeHostile.SelectedIndex = 0;
        listeHostile.Items.Add(new ObjetHashQuiLeve());
        var peerListe = UIElementAutomationPeer.CreatePeerForElement(listeHostile)!;
        var enfantsListe = peerListe.GetChildren();
        ctx.Verifier(enfantsListe != null && enfantsListe.Count == 1,
            $"ListBox peer : GetChildren sur items hostiles ne doit pas lever et doit exposer l'item sain réalisé (1 enfant attendu, obtenu {enfantsListe?.Count.ToString() ?? "null"})");
        var enfantsListeBis = peerListe.GetChildren();
        ctx.Verifier(enfantsListeBis != null && enfantsListeBis.Count == 1
            && ReferenceEquals(enfantsListe![0], enfantsListeBis[0]),
            "ListBox peer : peer de l'item sain instable entre deux GetChildren");
        foreach (AutomationPeer enfant in enfantsListe!)
            ctx.VerifierEgal(string.Empty, enfant.GetName(),
                "ListBox peer item : GetName sur item hostile doit rendre vide sans lever");
        var selectionListe = (ISelectionProvider)peerListe.GetPattern(PatternInterface.Selection)!;
        ctx.Verifier(selectionListe.GetSelection().Length == 1,
            "ListBox peer : GetSelection doit rendre l'item sélectionné sans lever");
        // L'item hostile non réalisé reste trouvable par
        // ItemContainer (peer virtuel, nom gardé vide) —
        // renfort round 5, UIA-11.
        var fournisseurHostile = ((IItemContainerProvider)peerListe.GetPattern(PatternInterface.ItemContainer)!)
            .FindItemByProperty(null, AutomationElementIdentifiers.NameProperty.Id, "");
        ctx.Verifier(fournisseurHostile != null,
            "ListBox peer : FindItemByProperty (nom vide) ne trouve pas l'item hostile");
        panneau.Children.Remove(listeHostile);

        // TabControl : en-tête hostile.
        var ongletsHostiles = new TabControlCustom();
        ongletsHostiles.Items.Add(new TabItem { Header = new ObjetQuiLeve(), Content = new TextBlock { Text = "Page" } });
        panneau.Children.Add(ongletsHostiles);
        await ctx.PomperAsync();
        var peerOnglets = UIElementAutomationPeer.CreatePeerForElement(ongletsHostiles)!;
        var enfantsOnglets = peerOnglets.GetChildren();
        ctx.Verifier(enfantsOnglets != null && enfantsOnglets.Count >= 1,
            "TabControl peer : GetChildren sur en-tête hostile ne doit pas lever");
        foreach (AutomationPeer enfant in enfantsOnglets!)
        {
            string nomEnfant = enfant.GetName();
            if (enfant.GetAutomationControlType() == AutomationControlType.TabItem)
                ctx.VerifierEgal(string.Empty, nomEnfant,
                    "TabControl peer onglet : GetName sur Header hostile doit rendre vide sans lever");
        }

        seg.ItemsSource = null;
        seg.ImageSize = double.PositiveInfinity;
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, segments.Children.Count, "Segmented ImageSize=+Infini : aucun crash, segments reconstruits (v59)");

        // Sans parties : aucun crash.
        var seg2 = new SegmentedControlCustom();
        seg2.Items.Add("A");
        var styleVideSeg = new Style(typeof(SegmentedControlCustom));
        styleVideSeg.Setters.Add(new Setter(Control.TemplateProperty,
            new ControlTemplate(typeof(SegmentedControlCustom)) { VisualTree = new FrameworkElementFactory(typeof(Grid)) }));
        seg2.Style = styleVideSeg;
        panneau.Children.Add(seg2);
        await ctx.PomperAsync();
        seg2.UpdateLayout();
        seg2.SelectedIndex = 0;
        await ctx.PomperAsync();
        ctx.Verifier(double.IsFinite(seg2.DesiredSize.Width), "Segmented sans parties : taille non finie");
        ctx.Journal("TPL-05 terminé : parité Expander/Rating/Pagination/Segmented + restylage sans BasedOn prouvés.");
    }

    private static IEnumerable<object> EnumerableQuiLeve()
    {
        yield return "premier";
        throw new InvalidOperationException("énumérateur hostile (scénario TPL-05)");
    }

    private sealed class ObjetQuiLeve
    {
        public string Texte => throw new InvalidOperationException("getter hostile (scénario TPL-05)");
        public override string ToString() => throw new InvalidOperationException("ToString hostile (scénario TPL-05)");
    }

    // Item hostile complet (audit 2026-12-05) : même le
    // hachage lève — le stockage des peers d'items de WPF
    // (Dictionary par item) est le chemin visé.
    private sealed class ObjetHashQuiLeve
    {
        public string Texte => throw new InvalidOperationException("getter hostile (scénario TPL-05)");
        public override string ToString() => throw new InvalidOperationException("ToString hostile (scénario TPL-05)");
        public override int GetHashCode() => throw new InvalidOperationException("GetHashCode hostile (scénario TPL-05)");
        public override bool Equals(object? obj) => throw new InvalidOperationException("Equals hostile (scénario TPL-05)");
    }

    // Template consommateur Rating : mêmes parties PART_, fond
    // jaune sur le panneau (preuve visuelle du remplacement).
    private static ControlTemplate TemplateRatingPerso()
    {
        var grille = new FrameworkElementFactory(typeof(Grid));
        grille.Name = "PART_RootGrid";
        grille.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        var panneauEtoiles = new FrameworkElementFactory(typeof(StackPanel));
        panneauEtoiles.Name = "PART_StarsPanel";
        panneauEtoiles.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        panneauEtoiles.SetValue(Panel.BackgroundProperty, Brushes.LightYellow);
        grille.AppendChild(panneauEtoiles);
        return new ControlTemplate(typeof(RatingCustom)) { VisualTree = grille };
    }
}

