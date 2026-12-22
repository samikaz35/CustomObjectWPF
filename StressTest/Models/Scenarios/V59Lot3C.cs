using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — Lot 3, équipe C (FilePickerCustom).
//
// TPL-08 prouve la conversion XAML du FilePickerCustom (template
// Model/FilePickerCustom.xaml fusionné par Generic.xaml, parties
// PART_, sous-template du bouton en ressource) : style par défaut,
// parties, liaison TwoWay du chemin, texte d'aide, langue
// (StringTable), lecture seule / éditable, mode bouton seul
// (ShowTextBox), coins et fond du bouton, survol/focus (structure
// des triggers + focus réel si la fenêtre l'accorde), désactivé,
// Néon, badge, restylage sans parties sans crash, et poses
// hostiles des propriétés du dialogue (bornes FilePickerDialogue,
// prouvées en console par TestsFilePicker).
//
// Le dialogue natif Windows n'est JAMAIS ouvert ici (automatisé) :
// le clic « Parcourir… » réel (dossier de départ, filtre mal
// formé, annulation, FilePicked) reste à la validation Windows
// de Samuel. SEC-07/SEC-08 couvrent déjà les chemins hostiles
// posés en propriété.
// =====================================================================

// =====================================================================
// TPL-08 — FilePickerCustom : template XAML, parties, états
// =====================================================================
public sealed class Tpl08FilePickerTemplateXaml : ScenarioBase
{
    public override string Id => "TPL-08";
    public override string Groupe => "Templates XAML";
    public override string Titre => "Lot 3 : FilePicker — template, parties, états, dialogue borné";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "Style par défaut (Generic.xaml, aucun BasedOn Control, DefaultStyleKey) et parties PART_ trouvées ; " +
        "liaisons TemplateBinding (fond/bordure/coins) et Text TwoWay PropertyChanged vers SelectedFilePath ; " +
        "texte d'aide visible si chemin vide, masqué sinon et en mode bouton seul ; langue FR/EN/DE " +
        "(bouton + aide, valeurs explicites gagnantes) ; IsEditable pilote IsReadOnly et la frappe met à " +
        "jour SelectedFilePath sans lever FilePicked ; ShowTextBox faux = bouton seul (2 colonnes, coins " +
        "complets, cadre masqué) ; fond/coins/avant-plan du bouton déclaratifs (sous-template XAML : " +
        "bindings + triggers IsMouseOver/ShowTextBox, aucun accès code au template enfant) ; triggers survol/focus/" +
        "désactivé (structure + opacité 0,5) ; Néon sur PART_GlowBorder ; badge en surimpression ; " +
        "restylage sans parties sans crash ; poses hostiles des propriétés du dialogue sans crash " +
        "(dialogue natif jamais ouvert).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        int filePicked = 0;
        int cheminChange = 0;
        var picker = new FilePickerCustom { Width = 420, UiLanguage = "fr-FR" };
        picker.FilePicked += (_, _) => filePicked++;
        picker.SelectedFilePathChanged += (_, _) => cheminChange++;
        panneau.Children.Add(picker);
        await ctx.PomperAsync();
        picker.UpdateLayout();

        // =============================================================
        // 1) Style par défaut + parties + liaisons structurelles.
        // =============================================================
        // NOTE (correctif 2026-12-04) : en WPF, le style de thème (DefaultStyleKey -> Generic.xaml)
        // ne remplit PAS la propriété Style (null sans style explicite) : on prouve le contrat réel —
        // le style de thème se résout par TryFindResource(type) et le template est appliqué.
        ctx.Verifier(picker.TryFindResource(picker.GetType()) is Style && picker.Template != null, "FilePicker : style/template par défaut absent");
        // Style (propriété) reste null sans style explicite : on lit le
        // BasedOn sur le style de thème résolu, pas sur picker.Style
        // (NRE du round 2, 2026-12-04). Le style FilePicker n'a aucun
        // BasedOn : BasedOn {x:Type Control} lèverait au scellage
        // (correctif 1) — l'assertion exige donc « pas Control ».
        Style? styleTheme = picker.TryFindResource(typeof(FilePickerCustom)) as Style;
        ctx.Verifier(styleTheme != null && styleTheme.BasedOn?.TargetType != typeof(Control),
            "FilePicker : style par défaut BasedOn Control (interdit, correctif 1)");
        ctx.Verifier(styleTheme != null && styleTheme.TargetType == typeof(FilePickerCustom),
            "FilePicker : style de thème != FilePickerCustom (DefaultStyleKey)");

        Grid? fieldGrid = ValAide.Partie<Grid>(picker, "PART_FieldGrid");
        Border? glowBorder = ValAide.Partie<Border>(picker, "PART_GlowBorder");
        Grid? contentGrid = ValAide.Partie<Grid>(picker, "PART_ContentGrid");
        TextBox? pathTextBox = ValAide.Partie<TextBox>(picker, "PART_PathTextBox");
        TextBlock? watermark = ValAide.Partie<TextBlock>(picker, "PART_Watermark");
        Button? browseButton = ValAide.Partie<Button>(picker, "PART_BrowseButton");
        ctx.Verifier(fieldGrid != null && glowBorder != null && contentGrid != null
            && pathTextBox != null && watermark != null && browseButton != null,
            "FilePicker : une partie PART_ est introuvable");

        // Preuve par sentinelle (round 3, TPL-08) : sur template
        // compilé BAML, ReadLocalValue ne rend pas
        // TemplateBindingExpression (même constat que TPL-06) —
        // on prouve la transmission par la valeur : poser
        // Background/CornerRadius sur le contrôle doit se
        // refléter sur PART_GlowBorder (TemplateBinding).
        var fondSentinelle = new SolidColorBrush(Color.FromRgb(0x12, 0x34, 0x56));
        picker.Background = fondSentinelle;
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(fondSentinelle, glowBorder!.Background),
            "FilePicker : PART_GlowBorder.Background ne suit pas Background du contrôle (TemplateBinding)");
        picker.CornerRadius = new CornerRadius(13);
        await ctx.PomperAsync();
        ctx.VerifierEgal(new CornerRadius(13), glowBorder.CornerRadius,
            "FilePicker : PART_GlowBorder.CornerRadius ne suit pas CornerRadius du contrôle (TemplateBinding)");
        picker.ClearValue(Control.BackgroundProperty);
        picker.ClearValue(FilePickerCustom.CornerRadiusProperty);
        await ctx.PomperAsync();
        Binding? liaisonTexte = BindingOperations.GetBinding(pathTextBox!, TextBox.TextProperty);
        ctx.Verifier(liaisonTexte != null && liaisonTexte.Mode == BindingMode.TwoWay
            && liaisonTexte.UpdateSourceTrigger == UpdateSourceTrigger.PropertyChanged
            && liaisonTexte.Path.Path == nameof(FilePickerCustom.SelectedFilePath),
            "FilePicker : PART_PathTextBox.Text n'est pas lié TwoWay/PropertyChanged à SelectedFilePath");

        // Triggers du template : 2 survol, 1 focus, 1 multi (aide), 1 désactivé.
        var triggers = picker.Template!.Triggers;
        ctx.Verifier(triggers.OfType<Trigger>().Count(t => t.Property == UIElement.IsMouseOverProperty) == 2,
            "FilePicker : triggers survol (fond + bordure) absents");
        ctx.Verifier(triggers.OfType<Trigger>().Any(t => t.Property == UIElement.IsKeyboardFocusWithinProperty),
            "FilePicker : trigger focus absent");
        ctx.Verifier(triggers.OfType<Trigger>().Any(t => t.Property == UIElement.IsEnabledProperty),
            "FilePicker : trigger désactivé absent");
        ctx.Verifier(triggers.OfType<MultiTrigger>().Any(m => m.Conditions.Count == 2),
            "FilePicker : MultiTrigger du texte d'aide absent");
        ctx.Journal("FilePicker : style, parties, liaisons et triggers conformes au template XAML.");

        // =============================================================
        // 2) État initial FR : aide visible, bouton localisé, champ
        //    éditable par défaut (v0.2.2, décision Samuel : le
        //    verrouillage par défaut était un bug).
        // =============================================================
        ctx.VerifierEgal("", picker.SelectedFilePath, "FilePicker initial : aucun fichier");
        ctx.VerifierEgal(Visibility.Visible, watermark!.Visibility, "FilePicker vide : texte d'aide visible");
        ctx.VerifierEgal("Aucun fichier choisi", watermark.Text, "FilePicker FR : texte d'aide");
        ctx.VerifierEgal("Parcourir…", browseButton!.Content as string, "FilePicker FR : bouton");
        ctx.Verifier(picker.IsEditable && !pathTextBox!.IsReadOnly,
            "FilePicker défaut : IsEditable=true, champ éditable comme les autres champs");
        ctx.VerifierEgal("", pathTextBox!.Text, "FilePicker initial : champ vide");

        // =============================================================
        // 3) Chemin posé : champ synchronisé, aide masquée, événement.
        // =============================================================
        picker.SelectedFilePath = @"C:\dossier\fichier.txt";
        await ctx.PomperAsync();
        ctx.VerifierEgal(@"C:\dossier\fichier.txt", pathTextBox.Text, "FilePicker : champ synchronisé (binding)");
        ctx.VerifierEgal(Visibility.Collapsed, watermark.Visibility, "FilePicker avec chemin : aide masquée");
        ctx.Verifier(cheminChange >= 1, "FilePicker : SelectedFilePathChanged non levé");
        ctx.VerifierEgal(0, filePicked, "FilePicker : FilePicked levé sans dialogue");

        // =============================================================
        // 4) Langue EN/DE + valeurs explicites gagnantes.
        // =============================================================
        picker.SelectedFilePath = "";
        picker.UiLanguage = "en-US";
        await ctx.PomperAsync();
        ctx.VerifierEgal("Browse…", browseButton.Content as string, "FilePicker EN : bouton");
        ctx.VerifierEgal("No file selected", watermark.Text, "FilePicker EN : texte d'aide");
        ctx.VerifierEgal(Visibility.Visible, watermark.Visibility, "FilePicker EN vide : aide visible");

        picker.UiLanguage = "de-DE";
        await ctx.PomperAsync();
        ctx.VerifierEgal("Durchsuchen…", browseButton.Content as string, "FilePicker DE : bouton");
        ctx.VerifierEgal("Keine Datei ausgewählt", watermark.Text, "FilePicker DE : texte d'aide");

        picker.Watermark = "Choisir…";
        picker.ButtonContent = "Ouvrir";
        await ctx.PomperAsync();
        ctx.VerifierEgal("Choisir…", watermark.Text, "FilePicker : Watermark explicite gagne");
        ctx.VerifierEgal("Ouvrir", browseButton.Content as string, "FilePicker : ButtonContent explicite gagne");
        picker.Watermark = "";
        await ctx.PomperAsync();
        ctx.VerifierEgal("", watermark.Text, "FilePicker : Watermark vide = pas de texte d'aide");
        picker.Watermark = null;
        picker.ButtonContent = null!;
        picker.UiLanguage = "fr-FR";
        await ctx.PomperAsync();
        ctx.VerifierEgal("Parcourir…", browseButton.Content as string, "FilePicker : retour FR après explicites retirés");

        // =============================================================
        // 5) IsEditable : frappe -> SelectedFilePath, sans FilePicked.
        // =============================================================
        picker.IsEditable = true;
        await ctx.PomperAsync();
        ctx.Verifier(!pathTextBox.IsReadOnly, "FilePicker IsEditable=true : champ éditable");
        pathTextBox.Text = @"C:\a\b.txt";
        await ctx.PomperAsync();
        ctx.VerifierEgal(@"C:\a\b.txt", picker.SelectedFilePath, "FilePicker éditable : frappe -> SelectedFilePath");
        ctx.VerifierEgal(0, filePicked, "FilePicker éditable : FilePicked levé par la frappe (interdit)");
        picker.IsEditable = false;
        await ctx.PomperAsync();
        ctx.Verifier(pathTextBox.IsReadOnly, "FilePicker IsEditable=false : retour lecture seule");

        // =============================================================
        // 6) Bouton déclaratif : fond/avant-plan par bindings, coins
        //    par convertisseur, survol par trigger du sous-template
        //    (IsMouseOver n'est pas simulable sans souris réelle :
        //    preuve structurelle + propagation des bindings).
        // =============================================================
        picker.CornerRadius = new CornerRadius(12);
        picker.ButtonBackground = Brushes.Red;
        picker.ButtonHoverBackground = Brushes.Blue;
        picker.ButtonForeground = Brushes.White;
        await ctx.PomperAsync();
        picker.UpdateLayout();
        Border? browseBorder = browseButton.Template?.FindName("PART_BrowseButtonBorder", browseButton) as Border;
        ctx.Verifier(browseBorder != null, "FilePicker : PART_BrowseButtonBorder introuvable");
        ctx.VerifierEgal(Brushes.Red, browseBorder!.Background, "FilePicker bouton : fond ButtonBackground (binding)");
        ctx.VerifierEgal(Brushes.White, browseButton.Foreground, "FilePicker bouton : ButtonForeground (MultiBinding)");
        ctx.VerifierEgal(new CornerRadius(0, 12, 12, 0), browseBorder.CornerRadius,
            "FilePicker bouton : coins de droite seulement (convertisseur)");

        // Propagation en direct des bindings du sous-template.
        picker.ButtonBackground = Brushes.Green;
        picker.CornerRadius = new CornerRadius(6);
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.Green, browseBorder.Background, "FilePicker bouton : fond suit ButtonBackground");
        ctx.VerifierEgal(new CornerRadius(0, 6, 6, 0), browseBorder.CornerRadius, "FilePicker bouton : coins suivent CornerRadius");
        picker.ButtonBackground = Brushes.Red;
        picker.CornerRadius = new CornerRadius(12);
        await ctx.PomperAsync();

        // Avant-plan : ButtonForeground retiré -> suit Foreground du contrôle.
        picker.ButtonForeground = null;
        picker.Foreground = Brushes.DarkBlue;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Brushes.DarkBlue, browseButton.Foreground, "FilePicker bouton : avant-plan suit Foreground (repli)");
        picker.Foreground = Brushes.Black;

        // Survol + bouton seul : triggers du sous-template (structure).
        var triggersBouton = browseButton.Template!.Triggers;
        ctx.Verifier(triggersBouton.OfType<Trigger>().Any(tr => tr.Property == UIElement.IsMouseOverProperty),
            "FilePicker bouton : trigger IsMouseOver du sous-template absent");
        // ShowTextBox vit sur le FilePickerCustom parent, pas sur
        // le Button : la condition passe par un Binding
        // (AncestorType), donc un MultiDataTrigger — un
        // MultiTrigger scelle ses conditions en mode Property et
        // lèverait sur une condition Binding (source WPF
        // Condition.Seal, constat round 2). L'assertion cherche
        // le MultiDataTrigger et son chemin ShowTextBox ; la
        // preuve fonctionnelle (4 coins en bouton seul) suit en
        // section 7.
        ctx.Verifier(triggersBouton.OfType<MultiDataTrigger>().Any(m =>
                m.Conditions.OfType<Condition>().Any(c =>
                    (c.Binding as Binding)?.Path?.Path == "ShowTextBox")),
            "FilePicker bouton : trigger ShowTextBox du sous-template absent");
        ctx.Journal("FilePicker : bouton déclaratif prouvé (bindings en direct, triggers du sous-template ; survol réel = validation visuelle).");

        // =============================================================
        // 7) ShowTextBox faux : bouton seul.
        // =============================================================
        picker.SelectedFilePath = "";
        picker.ShowTextBox = false;
        await ctx.PomperAsync();
        picker.UpdateLayout();
        ctx.VerifierEgal(Visibility.Collapsed, pathTextBox.Visibility, "FilePicker bouton seul : champ masqué");
        ctx.VerifierEgal(Visibility.Collapsed, glowBorder!.Visibility, "FilePicker bouton seul : cadre masqué");
        ctx.VerifierEgal(Visibility.Collapsed, watermark.Visibility, "FilePicker bouton seul : aide masquée malgré chemin vide");
        ctx.VerifierEgal(0, Grid.GetColumn(browseButton), "FilePicker bouton seul : colonne 0");
        ctx.VerifierEgal(2, Grid.GetColumnSpan(browseButton), "FilePicker bouton seul : 2 colonnes");
        ctx.VerifierEgal(HorizontalAlignment.Stretch, browseButton.HorizontalAlignment, "FilePicker bouton seul : étiré");
        ctx.VerifierEgal(new CornerRadius(12), browseBorder.CornerRadius, "FilePicker bouton seul : 4 coins");

        picker.ShowTextBox = true;
        await ctx.PomperAsync();
        picker.UpdateLayout();
        ctx.VerifierEgal(Visibility.Visible, pathTextBox.Visibility, "FilePicker retour champ : champ visible");
        ctx.VerifierEgal(Visibility.Visible, glowBorder.Visibility, "FilePicker retour champ : cadre visible");
        ctx.VerifierEgal(1, Grid.GetColumn(browseButton), "FilePicker retour champ : bouton colonne 1");
        ctx.VerifierEgal(1, Grid.GetColumnSpan(browseButton), "FilePicker retour champ : bouton 1 colonne");
        ctx.VerifierEgal(HorizontalAlignment.Right, browseButton.HorizontalAlignment, "FilePicker retour champ : bouton à droite");
        ctx.VerifierEgal(new CornerRadius(0, 12, 12, 0), browseBorder.CornerRadius, "FilePicker retour champ : coins de droite");

        // =============================================================
        // 8) Focus (si la fenêtre l'accorde) + désactivé + Néon + badge.
        // =============================================================
        picker.FocusedBorderBrush = Brushes.Blue;
        picker.HoverBorderBrush = Brushes.Green;
        picker.HoverBackground = Brushes.Yellow;
        pathTextBox.Focus();
        await ctx.PomperAsync();
        if (picker.IsKeyboardFocusWithin)
        {
            ctx.VerifierEgal(Brushes.Blue, glowBorder.BorderBrush, "FilePicker focus : FocusedBorderBrush appliquée");
            ctx.Journal("FilePicker : bordure de focus prouvée en réel.");
        }
        else
        {
            ctx.Journal("FilePicker : focus non accordé par la fenêtre — bordure de focus prouvée par la structure du trigger seulement.");
        }

        picker.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0.5, fieldGrid!.Opacity, "FilePicker désactivé : opacité 0,5 sur PART_FieldGrid");
        picker.IsEnabled = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1.0, fieldGrid.Opacity, "FilePicker réactivé : opacité 1");

        picker.Neon = true;
        await ctx.PomperAsync();
        ctx.Verifier(glowBorder.Effect != null, "FilePicker Neon : effet absent sur PART_GlowBorder");
        ctx.Verifier(picker.Effect == null, "FilePicker Neon : effet sur le contrôle (double lueur)");
        picker.Neon = false;
        await ctx.PomperAsync();
        ctx.Verifier(glowBorder.Effect == null, "FilePicker Neon éteint : effet retiré");

        // Patron commun (Card TPL-01) : la pastille est
        // attachée dès OnApplyTemplate et masquée tant que
        // BadgeText est null — le compte d'enfants ne bouge
        // pas quand le texte arrive, seule la visibilité suit.
        int enfantsAvant = fieldGrid.Children.Count;
        var badge = fieldGrid.Children[fieldGrid.Children.Count - 1] as Border;
        ctx.Verifier(badge != null && badge.Visibility == Visibility.Collapsed,
            "FilePicker badge : pastille attachée dès le template, masquée sans texte");
        picker.BadgeText = "3";
        await ctx.PomperAsync();
        ctx.VerifierEgal(enfantsAvant, fieldGrid.Children.Count, "FilePicker badge : pastille déjà attachée (compte inchangé)");
        ctx.Verifier(badge != null && badge.Visibility == Visibility.Visible, "FilePicker badge : pastille visible");
        picker.BadgeText = null;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, badge!.Visibility, "FilePicker badge retiré : pastille masquée");

        // =============================================================
        // 9) Poses hostiles du dialogue (bornes v59) — aucun dialogue ouvert.
        // =============================================================
        picker.Mode = FilePickerMode.Save;
        picker.Filter = new string('a', 10_000);
        picker.DialogTitle = new string('t', 5_000);
        picker.DefaultExt = "j son:flux";
        picker.InitialDirectory = @"\\serveur\partage";
        picker.SelectedFilePath = @"\\serveur\partage\" + new string('n', 300) + ".txt";
        await ctx.PomperAsync();
        ctx.Verifier(picker.IsVisible, "FilePicker hostile : contrôle invisible après poses");
        ctx.VerifierEgal(@"\\serveur\partage\" + new string('n', 300) + ".txt", picker.SelectedFilePath,
            "FilePicker hostile : SelectedFilePath relu tel quel (chaîne brute)");
        ctx.VerifierEgal(0, filePicked, "FilePicker hostile : FilePicked levé sans dialogue");
        ctx.Journal("FilePicker : poses hostiles encaissées (bornes du dialogue prouvées en console, TestsFilePicker ; dialogue natif non ouvert).");
        picker.Mode = FilePickerMode.Open;
        picker.Filter = null;
        picker.DialogTitle = null;
        picker.DefaultExt = null;
        picker.InitialDirectory = null;
        picker.SelectedFilePath = "";

        // =============================================================
        // 10) Restylage sans parties : aucun crash (gardes null).
        // =============================================================
        var sansParties = new FilePickerCustom { Width = 300 };
        var styleVide = new Style(typeof(FilePickerCustom));
        styleVide.Setters.Add(new Setter(Control.TemplateProperty,
            new ControlTemplate(typeof(FilePickerCustom)) { VisualTree = new FrameworkElementFactory(typeof(Grid)) }));
        sansParties.Style = styleVide;
        panneau.Children.Add(sansParties);
        await ctx.PomperAsync();
        sansParties.UpdateLayout();
        sansParties.Neon = true;
        sansParties.BadgeText = "9";
        sansParties.IsEditable = true;
        sansParties.ShowTextBox = false;
        sansParties.UiLanguage = "de-DE";
        sansParties.SelectedFilePath = @"C:\x\y.txt";
        sansParties.CornerRadius = new CornerRadius(4);
        sansParties.ButtonBackground = Brushes.Red;
        await ctx.PomperAsync();
        sansParties.UpdateLayout();
        ctx.Verifier(double.IsFinite(sansParties.DesiredSize.Width), "FilePicker sans parties : taille non finie");
        ctx.VerifierEgal(@"C:\x\y.txt", sansParties.SelectedFilePath, "FilePicker sans parties : chemin relu");
        ctx.Journal("TPL-08 terminé : parité FilePicker prouvée (template, parties, états, langue, bouton seul, badge, Néon, sans-parties).");
    }
}
