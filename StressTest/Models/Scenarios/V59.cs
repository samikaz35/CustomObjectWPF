using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
        "texte/pastille, TextLineGap (2e segment), tirets/couleur/épaisseur, vertical, IsEnabled -> opacité 0.5, " +
        "CornerRadius sur la pastille. Card : TemplateBinding (Background/Border/CornerRadius/Titre/HeaderBackground), " +
        "trigger titre vide (PART_Title masqué, bandeau conservé — parité), titre null sans crash, contenu affiché, " +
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

        ctx.Verifier(div.Style != null, "Divider : Style par défaut absent (Generic.xaml non chargé ?)");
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

        // Désactivé : opacité 0.5 sur la racine (trigger du template).
        div.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.5, racine.Opacity, "Divider IsEnabled=false : opacité racine");
        div.IsEnabled = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, racine.Opacity, "Divider IsEnabled=true : opacité racine");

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

        ctx.Verifier(carte.Style != null, "Card : Style par défaut absent (Generic.xaml non chargé ?)");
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

        // Trigger titre vide : PART_Title masqué, bandeau conservé (parité
        // avec l'ancien template en code — le bandeau garde son padding).
        carte.Title = "";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, titre.Visibility, "Card Title vide : PART_Title masqué");
        ctx.VerifierEgal(Visibility.Visible, bandeau.Visibility, "Card Title vide : bandeau conservé (parité)");
        ctx.Journal($"Card titre vide : bandeau H={bandeau.ActualHeight:0} (padding conservé, parité v58)");

        // Titre null : le trigger (Value="") ne masque pas ; aucun crash.
        carte.Title = null!;
        await ctx.PomperAsync();
        ctx.Verifier(titre.Visibility != Visibility.Collapsed, "Card Title=null : PART_Title ne doit pas être masqué (parité)");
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
        Border? badge = grille.Children.OfType<Border>().FirstOrDefault(b => !ReferenceEquals(b, glow));
        ctx.Verifier(badge != null && badge.Visibility == Visibility.Visible, "Card badge : pastille visible attendue");
        carte.BadgeText = null;
        await ctx.PomperAsync();
        ctx.Verifier(badge!.Visibility == Visibility.Collapsed, "Card BadgeText=null : pastille masquée attendue");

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

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // =============================================================
        // ToggleSwitchCustom
        // =============================================================
        var toggle = new ToggleSwitchCustom { Content = "Actif", BorderThickness = new Thickness(0) };
        panneau.Children.Add(toggle);
        await ctx.PomperAsync();
        toggle.UpdateLayout();

        ctx.Verifier(toggle.Style != null && toggle.Template != null, "Toggle : style/template par défaut absent");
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

        ctx.Verifier(champ.Style != null && champ.Template != null, "TextBox : style/template par défaut absent");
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
        champ.InputMask = "[0-9]+";
        champ.Text = "abc";
        await ctx.PomperAsync();
        ctx.Verifier(!champ.IsValid, "TextBox masque : IsValid devrait être faux");
        ctx.VerifierEgal(Visibility.Visible, erreur!.Visibility, "TextBox invalide : message d'erreur");
        ctx.VerifierEgal(Brushes.Red, bordure!.BorderBrush, "TextBox invalide : bordure rouge");
        champ.Text = "123";
        await ctx.PomperAsync();
        ctx.Verifier(champ.IsValid, "TextBox masque : IsValid devrait être vrai");
        ctx.VerifierEgal(Visibility.Collapsed, erreur.Visibility, "TextBox valide : message masqué");
        ctx.VerifierEgal(Brushes.Gray, bordure.BorderBrush, "TextBox valide : bordure normale");
        champ.InputMask = null;
        champ.Text = "";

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

        ctx.Verifier(bouton.Style != null && bouton.Template != null, "Button : style/template par défaut absent");
        Border? fond = ValAide.Partie<Border>(bouton, "PART_GlowBorder");
        Image? icone = ValAide.Partie<Image>(bouton, "PART_IconImage");
        Ellipse? spinner = ValAide.Partie<Ellipse>(bouton, "PART_LoadingSpinner");
        StackPanel? panneauBouton = ValAide.Partie<StackPanel>(bouton, "PART_ContentPanel");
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
        ctx.VerifierEgal(Brushes.Black, bouton.Foreground, "Button sélectionné : texte noir par défaut");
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
        ctx.Verifier(fond2 != null && spinner2 != null, "Button restylé : parties introuvables");
        bouton.IsSelected = true;
        bouton.IsLoading = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.Green, fond2!.Background, "Button restylé sélectionné : fond");
        ctx.VerifierEgal(Visibility.Visible, spinner2!.Visibility, "Button restylé IsLoading : spinner");
        ctx.Journal("Button restylé : sélection + loading OK");
        bouton.IsSelected = false;
        bouton.IsLoading = false;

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
        // SliderCustom
        // =============================================================
        var slider = new SliderCustom { Width = 300, Minimum = 0, Maximum = 100, Value = 50, SmallChange = 5 };
        panneau.Children.Add(slider);
        await ctx.PomperAsync();
        slider.UpdateLayout();

        ctx.Verifier(slider.Style != null && slider.Template != null, "Slider : style/template par défaut absent");
        Border? pisteSlider = ValAide.Partie<Border>(slider, "PART_Track");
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
        ctx.VerifierEgal(slider.TrackHeight, pisteSlider.Width, "Slider vertical : largeur piste = TrackHeight");
        ctx.VerifierEgal(VerticalAlignment.Bottom, pastilleSlider.VerticalAlignment, "Slider vertical : pastille en bas");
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
        erreurTrig.Conditions.Add(new Condition(TextBoxCustom.IsValidProperty, false));
        erreurTrig.Conditions.Add(new Condition(TextBoxCustom.ShowErrorMessageProperty, true));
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

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        var rtb = new RichTextBoxCustom { Width = 500, Height = 260 };
        panneau.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.UpdateLayout();

        ctx.Verifier(rtb.Style != null, "RichTextBox : Style par défaut absent (Generic.xaml non chargé ?)");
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
