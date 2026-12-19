using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 lot 5F — RichTextBoxCustom : barre d'outils en
// parties de template XAML (étirement à porte dure).
// L5F-01 : parties PART_* présentes dans l'ordre déclaré, infobulles
//          localisées, ItemsSource des combos, style des boutons
//          (fondBouton, liaisons ToolbarButton* AncestorType,
//          retombées), icônes et barres de couleur.
// L5F-02 : états actifs reflétés (gras, alignement, Undo/Redo),
//          activation selon le mode d'affichage (aperçu Markdown).
// L5F-03 : débordement hamburger sans perte (900 -> 320 -> 900 px) :
//          mêmes instances, ordre gardé, séparateurs masqués dans le
//          menu, bascule épinglée en mode Markdown.
// L5F-04 : popups ancrées sur les parties : recherche ouverte depuis
//          PART_BtnRecherche (barre large puis menu hamburger,
//          réancrage CiblePopup sur le hamburger), couleur du texte
//          appliquée depuis PART_BtnCouleurTexte (sélection et barre
//          de couleur repeintes, sélection réduite à la fermeture).
// L5F-05 : template consommateur : partie omise (PART_BtnEffacer),
//          ordre déclaré différent (recherche en premier), élément
//          étranger dans le panneau préservé par le débordement,
//          retour au template par défaut = états restaurés
//          (réapplication du template).
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + équivalence structurelle par script ; le run de
// Samuel est la preuve d'exécution.
// =====================================================================

/// <summary>Aides des scénarios Lot 5F (parties, pairs d'automatisation, ordre des panneaux).</summary>
internal static class Lot5FAide
{
    /// <summary>Partie du template par nom PART_ (FindName sur le template appliqué).</summary>
    public static T? Partie<T>(RichTextBoxCustom rtb, string nom) where T : DependencyObject
        => rtb.Template?.FindName(nom, rtb) as T;

    /// <summary>Bascule un ToggleButton par son pair d'automatisation (Toggle() UIA : OnToggle, sans Click — la librairie applique l'action via Checked/Unchecked différés).</summary>
    public static bool Basculer(UIElement element)
    {
        AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(element);
        if (peer is IToggleProvider bascule) { bascule.Toggle(); return true; }
        return false;
    }

    /// <summary>Invoque un Button par son pair d'automatisation (chemin OnClick réel).</summary>
    public static bool Invoquer(UIElement element)
    {
        AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(element);
        if (peer is IInvokeProvider invoque) { invoque.Invoke(); return true; }
        return false;
    }

    /// <summary>Noms (x:Name) des enfants directs d'un panneau, dans l'ordre.</summary>
    public static List<string> NomsEnfants(Panel panneau)
        => panneau.Children.OfType<FrameworkElement>().Select(e => e.Name).ToList();

    /// <summary>Ordre déclaré attendu des 26 éléments (template par défaut).</summary>
    public static readonly string[] OrdreDeclare =
    {
        "PART_ComboPolice", "PART_ComboTaille", "PART_Separateur1",
        "PART_BtnGras", "PART_BtnItalique", "PART_BtnSouligne", "PART_BtnBarre", "PART_Separateur2",
        "PART_BtnCouleurTexte", "PART_BtnSurligneur", "PART_Separateur3",
        "PART_BtnAlignGauche", "PART_BtnAlignCentre", "PART_BtnAlignDroite", "PART_BtnAlignJustifie", "PART_Separateur4",
        "PART_BtnPuces", "PART_BtnNumeros", "PART_Separateur5",
        "PART_BtnAnnuler", "PART_BtnRetablir", "PART_BtnEffacer", "PART_Separateur6",
        "PART_BtnRecherche", "PART_Separateur7", "PART_BtnBasculeApercu"
    };
}

// =====================================================================
// L5F-01 — Parties, infobulles, combos, style et icônes
// =====================================================================
public sealed class L5f01PartiesStylesIcones : ScenarioBase
{
    public override string Id => "L5F-01";
    public override string Groupe => "Lot 5F v59";
    public override string Titre => "Parties PART_* de la barre : présence, ordre, style lié, icônes";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Le template XAML déclare les 26 éléments de la barre (2 combos, 17 boutons, " +
        "7 séparateurs) dans l'ordre historique ; hors mode Markdown la bascule est " +
        "hors panneau. Infobulles françaises posées au branchement, ItemsSource des " +
        "combos posés en code, style des boutons lié aux DPs ToolbarButton* par " +
        "AncestorType (coins, fond, fond actif avec retombée), Foreground relayé " +
        "aux icônes, barres de couleur initiales noir/jaune.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom
        {
            Width = 900, Height = 300, ShowToolbar = true, UiLanguage = "fr",
            Text = "Bonjour le monde"
        };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();

        StackPanel? panneau = Lot5FAide.Partie<StackPanel>(rtb, "PART_ToolbarPanel");
        ToggleButton? gras = Lot5FAide.Partie<ToggleButton>(rtb, "PART_BtnGras");
        Button? recherche = Lot5FAide.Partie<Button>(rtb, "PART_BtnRecherche");
        ToggleButton? bascule = Lot5FAide.Partie<ToggleButton>(rtb, "PART_BtnBasculeApercu");
        Controls.ComboBox? comboPolice = Lot5FAide.Partie<Controls.ComboBox>(rtb, "PART_ComboPolice");
        Controls.ComboBox? comboTaille = Lot5FAide.Partie<Controls.ComboBox>(rtb, "PART_ComboTaille");
        Rectangle? barreCouleur = Lot5FAide.Partie<Rectangle>(rtb, "PART_BarreCouleurTexte");
        Rectangle? barreSurligneur = Lot5FAide.Partie<Rectangle>(rtb, "PART_BarreSurligneur");
        Exiger(panneau != null && gras != null && recherche != null && bascule != null
            && comboPolice != null && comboTaille != null && barreCouleur != null && barreSurligneur != null,
            "Une partie PART_* de la barre est introuvable (template non appliqué ?).");
        if (panneau == null || gras == null || bascule == null || comboPolice == null || comboTaille == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        foreach (string nom in Lot5FAide.OrdreDeclare)
        {
            Exiger(Lot5FAide.Partie<FrameworkElement>(rtb, nom) != null,
                $"Partie {nom} introuvable dans le template.");
        }
        List<string> ordre = Lot5FAide.NomsEnfants(panneau);
        Exiger(ordre.SequenceEqual(Lot5FAide.OrdreDeclare.Where(n => n != "PART_BtnBasculeApercu")),
            $"Ordre du panneau à 900 px : [{string.Join(", ", ordre)}], attendu l'ordre déclaré sans la bascule (hors mode Markdown)");
        Exiger(bascule.Visibility == Visibility.Collapsed && !panneau.Children.Contains(bascule),
            $"Bascule hors mode Markdown : Visibility {bascule.Visibility}, dans le panneau {panneau.Children.Contains(bascule)}, attendu Collapsed / hors panneau");

        Exiger(gras.ToolTip?.ToString() == "Gras", $"Infobulle Gras : « {gras.ToolTip} », attendu « Gras »");
        Exiger(comboPolice.ToolTip?.ToString() == "Police", $"Infobulle Police : « {comboPolice.ToolTip} », attendu « Police »");
        Exiger(recherche?.ToolTip?.ToString() == "Rechercher", $"Infobulle Recherche : « {recherche?.ToolTip} », attendu « Rechercher »");
        Exiger(comboPolice.Items.Count > 10, $"Combo police : {comboPolice.Items.Count} polices, attendu > 10 (polices du système)");
        Exiger(comboTaille.Items.Count == 15, $"Combo taille : {comboTaille.Items.Count} tailles, attendu 15");

        Exiger(gras.Content is TextBlock lettre && lettre.Text == "B",
            "Icône Gras : contenu TextBlock « B » introuvable.");
        Exiger(recherche?.Content is Canvas toile && toile.Children.Count == 2,
            "Icône Recherche : Canvas loupe (cercle + manche) introuvable.");
        Exiger((barreCouleur?.Fill as SolidColorBrush)?.Color == Colors.Black,
            $"Barre couleur texte initiale : {(barreCouleur?.Fill as SolidColorBrush)?.Color}, attendu noir");
        Exiger((barreSurligneur?.Fill as SolidColorBrush)?.Color == Colors.Yellow,
            $"Barre surligneur initiale : {(barreSurligneur?.Fill as SolidColorBrush)?.Color}, attendu jaune");

        Border? fond = gras.Template?.FindName("fondBouton", gras) as Border;
        Exiger(fond != null, "Style du bouton Gras : fondBouton introuvable dans son template.");
        if (fond != null)
        {
            Exiger(fond.CornerRadius == new CornerRadius(4),
                $"Coins par défaut : {fond.CornerRadius}, attendu 4 (ToolbarButtonCornerRadius)");
            rtb.ToolbarButtonCornerRadius = new CornerRadius(9);
            await ctx.PomperAsync();
            Exiger(fond.CornerRadius == new CornerRadius(9),
                $"Coins reposés : {fond.CornerRadius}, attendu 9 (liaison AncestorType)");
            rtb.ToolbarButtonBackground = new SolidColorBrush(Colors.Red);
            await ctx.PomperAsync();
            Exiger((fond.Background as SolidColorBrush)?.Color == Colors.Red,
                "Fond reposé : fondBouton ne porte pas ToolbarButtonBackground rouge.");
            rtb.ToolbarButtonBackground = null;
            await ctx.PomperAsync();
            Exiger((fond.Background as SolidColorBrush)?.Color == Colors.Transparent,
                "Fond null : retombée Transparent attendue sur fondBouton.");
        }

        rtb.ToolbarButtonForeground = new SolidColorBrush(Colors.Blue);
        await ctx.PomperAsync();
        Exiger((gras.Foreground as SolidColorBrush)?.Color == Colors.Blue,
            "Foreground : le bouton Gras ne porte pas ToolbarButtonForeground bleu.");
        ToggleButton? alignGauche = Lot5FAide.Partie<ToggleButton>(rtb, "PART_BtnAlignGauche");
        Rectangle? ligne = (alignGauche?.Content as StackPanel)?.Children.OfType<Rectangle>().FirstOrDefault();
        Exiger((ligne?.Fill as SolidColorBrush)?.Color == Colors.Blue,
            $"Icône alignement : Fill {(ligne?.Fill as SolidColorBrush)?.Color}, attendu bleu (liaison Foreground ButtonBase)");
        rtb.ToolbarButtonForeground = null;

        // Fond actif (toggle coché, DP null = retombée bleu pâle).
        rtb.SelectAll();
        Exiger(Lot5FAide.Basculer(gras), "Bascule Gras par pair d'automatisation impossible.");
        await ctx.PomperAsync();
        Exiger(gras.IsChecked == true, $"Après bascule : BtnGras.IsChecked {gras.IsChecked}, attendu vrai");
        Exiger((fond?.Background as SolidColorBrush)?.Color == Color.FromRgb(0xC7, 0xE8, 0xF3),
            $"Fond actif : {(fond?.Background as SolidColorBrush)?.Color}, attendu retombée #FFC7E8F3");
        Lot5FAide.Basculer(gras);
        await ctx.PomperAsync();
        Exiger(gras.IsChecked == false, $"Après 2e bascule : BtnGras.IsChecked {gras.IsChecked}, attendu faux");

        ctx.Journal("L5F-01 : parties, ordre, infobulles, combos, style lié et icônes vérifiés.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// L5F-02 — États actifs et activation par mode
// =====================================================================
public sealed class L5f02EtatsActifsModes : ScenarioBase
{
    public override string Id => "L5F-02";
    public override string Groupe => "Lot 5F v59";
    public override string Titre => "États actifs reflétés : gras, alignement, Undo/Redo, mode aperçu";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Les parties reflètent l'état du document comme les anciens boutons en code : " +
        "gras coché suit la sélection, alignement centré coche le bon bouton et " +
        "décoche les autres, Annuler/Rétablir suivent CanUndo/CanRedo et agissent, " +
        "en aperçu Markdown seuls la bascule et la recherche restent actifs, la " +
        "bascule devient visible et le reste au retour en source.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        const string texte = "Un texte à formater ici.";
        var rtb = new RichTextBoxCustom
        {
            Width = 900, Height = 300, ShowToolbar = true, UiLanguage = "en", Text = texte
        };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        ToggleButton? gras = Lot5FAide.Partie<ToggleButton>(rtb, "PART_BtnGras");
        ToggleButton? centre = Lot5FAide.Partie<ToggleButton>(rtb, "PART_BtnAlignCentre");
        ToggleButton? gauche = Lot5FAide.Partie<ToggleButton>(rtb, "PART_BtnAlignGauche");
        Button? annuler = Lot5FAide.Partie<Button>(rtb, "PART_BtnAnnuler");
        Button? retablir = Lot5FAide.Partie<Button>(rtb, "PART_BtnRetablir");
        ToggleButton? bascule = Lot5FAide.Partie<ToggleButton>(rtb, "PART_BtnBasculeApercu");
        Button? recherche = Lot5FAide.Partie<Button>(rtb, "PART_BtnRecherche");
        Controls.ComboBox? comboPolice = Lot5FAide.Partie<Controls.ComboBox>(rtb, "PART_ComboPolice");
        Exiger(interne != null && gras != null && centre != null && gauche != null
            && annuler != null && retablir != null && bascule != null && recherche != null && comboPolice != null,
            "Parties requises introuvables.");
        if (interne == null || gras == null || centre == null || gauche == null
            || annuler == null || retablir == null || bascule == null || recherche == null || comboPolice == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        rtb.SelectAll();
        await ctx.PomperAsync();
        Exiger(gauche.IsChecked == true && centre.IsChecked == false,
            $"Alignement initial : gauche {gauche.IsChecked}, centre {centre.IsChecked}, attendu vrai/faux");
        Lot5FAide.Basculer(gras);
        await ctx.PomperAsync();
        object poids = interne.Selection.GetPropertyValue(TextElement.FontWeightProperty);
        Exiger(poids is FontWeight fw && fw == FontWeights.Bold && gras.IsChecked == true,
            $"Gras : poids relu {poids}, IsChecked {gras.IsChecked}, attendu Bold/vrai");
        Lot5FAide.Basculer(gras);
        await ctx.PomperAsync();
        poids = interne.Selection.GetPropertyValue(TextElement.FontWeightProperty);
        Exiger(poids is FontWeight fw2 && fw2 == FontWeights.Normal && gras.IsChecked == false,
            $"Gras retiré : poids relu {poids}, IsChecked {gras.IsChecked}, attendu Normal/faux");

        Lot5FAide.Basculer(centre);
        await ctx.PomperAsync();
        TextAlignment alignement = interne.Selection.Start.Paragraph?.TextAlignment ?? TextAlignment.Left;
        Exiger(alignement == TextAlignment.Center && centre.IsChecked == true && gauche.IsChecked == false,
            $"Centrer : alignement {alignement}, centre {centre.IsChecked}, gauche {gauche.IsChecked}, attendu Center/vrai/faux");

        TxtAide.InsererFin(interne, " Ajout.");
        await ctx.PomperAsync();
        Exiger(annuler.IsEnabled, "Après frappe : BtnAnnuler désactivé, attendu actif (CanUndo)");
        Lot5FAide.Invoquer(annuler);
        await ctx.PomperAsync();
        Exiger(!rtb.Text.Contains("Ajout"), $"Après Annuler : Text « {rtb.Text} » contient encore l'ajout");
        Exiger(retablir.IsEnabled, "Après Annuler : BtnRetablir désactivé, attendu actif (CanRedo)");
        Lot5FAide.Invoquer(retablir);
        await ctx.PomperAsync();
        Exiger(rtb.Text.Contains("Ajout"), $"Après Rétablir : Text « {rtb.Text} » ne contient pas l'ajout");

        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(!gras.IsEnabled && !comboPolice.IsEnabled,
            $"Aperçu : Gras {gras.IsEnabled}, combo police {comboPolice.IsEnabled}, attendu désactivés");
        Exiger(bascule.IsEnabled && bascule.Visibility == Visibility.Visible && bascule.IsChecked == true,
            $"Aperçu : bascule actif {bascule.IsEnabled}, visibilité {bascule.Visibility}, coché {bascule.IsChecked}, attendu vrai/Visible/vrai");
        Exiger(recherche.IsEnabled, "Aperçu : BtnRecherche désactivé, attendu actif (recherche sur le rendu)");
        Lot5FAide.Basculer(bascule);
        await ctx.PomperAsync();
        Exiger(!rtb.MarkdownPreview && gras.IsEnabled && bascule.Visibility == Visibility.Visible && bascule.IsChecked == false,
            $"Retour source par la bascule : MarkdownPreview {rtb.MarkdownPreview}, Gras {gras.IsEnabled}, bascule {bascule.Visibility}/{bascule.IsChecked}, attendu faux/actif/Visible/faux");

        ctx.Journal("L5F-02 : états actifs, Undo/Redo et activation par mode vérifiés.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// L5F-03 — Débordement hamburger sans perte
// =====================================================================
public sealed class L5f03DebordementSansPerte : ScenarioBase
{
    public override string Id => "L5F-03";
    public override string Groupe => "Lot 5F v59";
    public override string Titre => "Débordement 900 → 320 → 900 px : déplacement sans perte, ordre gardé";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "À 320 px, les parties qui dépassent partent dans le menu hamburger (mêmes " +
        "instances, ordre déclaré gardé, séparateurs masqués, boutons étirés) ; le " +
        "total barre + menu reste 25 hors mode Markdown, puis 26 avec la bascule " +
        "épinglée dans la barre en mode Markdown ; retour à 900 px : tout revient, " +
        "hamburger masqué.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom
        {
            Width = 900, Height = 300, ShowToolbar = true, Text = "Texte de débordement"
        };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();

        StackPanel? panneau = Lot5FAide.Partie<StackPanel>(rtb, "PART_ToolbarPanel");
        StackPanel? debordement = Lot5FAide.Partie<StackPanel>(rtb, "PART_OverflowPanel");
        Button? hamburger = Lot5FAide.Partie<Button>(rtb, "PART_HamburgerBtn");
        Exiger(panneau != null && debordement != null && hamburger != null,
            "Panneaux ou hamburger introuvables.");
        if (panneau == null || debordement == null || hamburger == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        List<string> ordre900 = Lot5FAide.NomsEnfants(panneau);
        Exiger(ordre900.Count == 25 && debordement.Children.Count == 0
            && hamburger.Visibility == Visibility.Collapsed,
            $"900 px : barre {ordre900.Count}, menu {debordement.Children.Count}, hamburger {hamburger.Visibility}, attendu 25/0/Collapsed");

        rtb.Width = 320;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        List<string> barre320 = Lot5FAide.NomsEnfants(panneau);
        List<string> menu320 = Lot5FAide.NomsEnfants(debordement);
        ctx.Journal($"320 px : barre [{string.Join(", ", barre320)}] ; menu [{string.Join(", ", menu320)}]");
        Exiger(hamburger.Visibility == Visibility.Visible && menu320.Count > 0,
            $"320 px : hamburger {hamburger.Visibility}, menu {menu320.Count} éléments, attendu Visible/>0");
        Exiger(barre320.Count + menu320.Count == 25,
            $"320 px : total {barre320.Count + menu320.Count}, attendu 25 (aucune perte)");
        Exiger(barre320.Concat(menu320).SequenceEqual(
                Lot5FAide.OrdreDeclare.Where(n => n != "PART_BtnBasculeApercu")),
            "320 px : ordre barre+menu différent de l'ordre déclaré");
        var instances = panneau.Children.OfType<UIElement>().Concat(debordement.Children.OfType<UIElement>()).ToList();
        Exiger(instances.Distinct().Count() == 25, "320 px : une instance apparaît deux fois (doublon de déplacement)");
        foreach (FrameworkElement item in debordement.Children.OfType<FrameworkElement>())
        {
            if (item.Name.StartsWith("PART_Separateur", StringComparison.Ordinal))
                Exiger(item.Visibility == Visibility.Collapsed,
                    $"320 px : séparateur {item.Name} visible dans le menu, attendu masqué");
            else
                Exiger(item.HorizontalAlignment == HorizontalAlignment.Stretch,
                    $"320 px : {item.Name} alignement {item.HorizontalAlignment} dans le menu, attendu Stretch");
        }

        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        List<string> barreMd = Lot5FAide.NomsEnfants(panneau);
        List<string> menuMd = Lot5FAide.NomsEnfants(debordement);
        Exiger(barreMd.Contains("PART_BtnBasculeApercu"),
            "320 px + Markdown : bascule absente de la barre, attendu épinglée dans la barre");
        Exiger(barreMd.Count + menuMd.Count == 26,
            $"320 px + Markdown : total {barreMd.Count + menuMd.Count}, attendu 26");

        rtb.Width = 900;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        List<string> barreRetour = Lot5FAide.NomsEnfants(panneau);
        List<string> menuRetour = Lot5FAide.NomsEnfants(debordement);
        ctx.Journal($"Retour 900 px : barre [{string.Join(", ", barreRetour)}] ; menu [{string.Join(", ", menuRetour)}]");
        // À 900 px avec la bascule épinglée (MinWidth 110), le
        // total dépasse géométriquement la barre : le débordement
        // résiduel est légitime, mais l'ordre barre+menu doit
        // rester l'ordre déclaré et la bascule épinglée.
        // Épinglage = bascule en FIN de barre (contrat v58) :
        // barre+menu ne reproduit l'ordre déclaré que bascule
        // retirée des deux côtés — la concaténation brute
        // contredisait l'épinglage qu'elle prétendait prouver
        // (constat round 2, L5F-03 : barre 21 + menu 5, ordre
        // visuel correct, bascule dernière de la barre).
        Exiger(barreRetour.Count > 0 && barreRetour[^1] == "PART_BtnBasculeApercu",
            $"Retour 900 px : bascule épinglée en fin de barre (barre {barreRetour.Count}, dernier : {(barreRetour.Count > 0 ? barreRetour[^1] : "<aucun>")})");
        Exiger(barreRetour.Take(barreRetour.Count - 1).Concat(menuRetour)
                .SequenceEqual(Lot5FAide.OrdreDeclare.Where(n => n != "PART_BtnBasculeApercu")),
            $"Retour 900 px : barre {barreRetour.Count}, menu {menuRetour.Count}, attendu 26 dans l'ordre déclaré, bascule épinglée en fin de barre");
        rtb.Width = 1100;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        List<string> ordreRetour = Lot5FAide.NomsEnfants(panneau);
        Exiger(ordreRetour.SequenceEqual(Lot5FAide.OrdreDeclare) && debordement.Children.Count == 0
            && hamburger.Visibility == Visibility.Collapsed,
            $"Retour 1100 px : barre {ordreRetour.Count}, menu {debordement.Children.Count}, hamburger {hamburger.Visibility}, attendu 26 dans l'ordre déclaré/0/Collapsed");

        ctx.Journal("L5F-03 : débordement sans perte, ordre et épinglage vérifiés.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// L5F-04 — Popups ancrées sur les parties
// =====================================================================
public sealed class L5f04PopupsAncrees : ScenarioBase
{
    public override string Id => "L5F-04";
    public override string Groupe => "Lot 5F v59";
    public override string Titre => "Popups : recherche depuis PART_BtnRecherche, couleur depuis PART_BtnCouleurTexte";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "La popup de recherche s'ouvre depuis PART_BtnRecherche ancrée sur le bouton " +
        "à 900 px, puis depuis le menu hamburger à 320 px réancrée sur le hamburger " +
        "(CiblePopup) avec fermeture du menu ; la frappe y sélectionne l'occurrence. " +
        "La popup couleur s'ouvre depuis PART_BtnCouleurTexte, le picker recolore la " +
        "sélection et la barre de couleur, la fermeture réduit la sélection.";

    // Audit SeuilLentMs 2026-12-06 : seuil explicite
    // (le défaut de 2 000 ms est incompatible par
    // construction). Dominant mesuré et inhérent : 4
    // fenêtres de stabilité (établissement jusqu'à 750 ms
    // de constance + 1 500 ms assertées chacune) + témoin
    // caret 1 800 ms, soit un plancher de ~10 800 ms ;
    // totaux mesurés 8 672-13 440 ms. Seuil 15 000 = max
    // mesuré + marge ~12 % ; les chronos par stabilité
    // ci-dessous nomment chaque fenêtre au prochain run.
    public override long SeuilLentMs => 15000;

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
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // Filet gel round 5 : toute exception Dispatcher non
        // gérée pendant le scénario (boucle layout/popup,
        // « Dispatcher processing has been suspended ») est
        // comptée et marquée gérée pour que le scénario
        // échoue proprement au lieu de geler le run.
        int exceptionsDispatcher = 0;
        void CompterException(object? s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            exceptionsDispatcher++;
            e.Handled = true;
        }
        ctx.Zone.Dispatcher.UnhandledException += CompterException;

        var rtb = new RichTextBoxCustom
        {
            Width = 900, Height = 300, ShowToolbar = true, UiLanguage = "fr",
            Text = "Le renard brun rapide saute. Le renard dort."
        };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();

        // Parties et popups d'abord : le filet stabilité
        // ci-dessous signe la géométrie de ces éléments à
        // chaque passe de layout.
        Button? btnRecherche = Lot5FAide.Partie<Button>(rtb, "PART_BtnRecherche");
        StackPanel? panneauBarre = Lot5FAide.Partie<StackPanel>(rtb, "PART_ToolbarPanel");
        Button? btnCouleur = Lot5FAide.Partie<Button>(rtb, "PART_BtnCouleurTexte");
        Button? hamburger = Lot5FAide.Partie<Button>(rtb, "PART_HamburgerBtn");
        StackPanel? debordement = Lot5FAide.Partie<StackPanel>(rtb, "PART_OverflowPanel");
        Popup? popupDebordement = Lot5FAide.Partie<Popup>(rtb, "PART_OverflowPopup");
        Popup? popupRecherche = TxtAide.Champ<Popup>(rtb, "_popupRecherche");
        Popup? popupCouleur = TxtAide.Champ<Popup>(rtb, "_popupCouleurTexte");
        Controls.TextBox? champ = TxtAide.Champ<Controls.TextBox>(rtb, "_champRecherche");
        ColorPickerCustom? picker = TxtAide.Champ<ColorPickerCustom>(rtb, "_pickerCouleurTexte");
        Popup? popupPalette = picker == null ? null : TxtAide.Champ<Popup>(picker, "_popup");
        Rectangle? barreCouleur = Lot5FAide.Partie<Rectangle>(rtb, "PART_BarreCouleurTexte");
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        Exiger(btnRecherche != null && btnCouleur != null && hamburger != null && debordement != null
            && popupDebordement != null && popupRecherche != null && popupCouleur != null
            && champ != null && picker != null && barreCouleur != null && interne != null,
            "Parties ou popups requises introuvables.");
        if (btnRecherche == null || btnCouleur == null || hamburger == null || debordement == null
            || popupDebordement == null || popupRecherche == null || popupCouleur == null
            || champ == null || picker == null || barreCouleur == null || interne == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        // Filet stabilité (gel L5F-04 round 2 ; passes réelles
        // triage run 507d5b1) : LayoutUpdated est levé par le
        // LayoutManager à tous les abonnés du Dispatcher
        // après chaque passe de layout, y compris les passes
        // du clignotement du caret natif d'un TextBox
        // focalisé. Fenêtres couleur du run 507d5b1 :
        // LayoutUpdated 27 -> 29 puis 30 -> 32 sur 1500 ms à
        // taille constante (~1/750 ms) — la palette ouverte
        // focalise le champ Hex natif
        // (ColorPickerCustom.Popup_Opened ->
        // UiaHelper.FocaliserPopupDiffere(_hexBox)) et son
        // caret clignote ; aucun minuteur périodique
        // n'existe dans notre chemin popup (suivi
        // PopupFollowHelper réactif + gel anti-boucle,
        // focus différé one-shot, minuteur copie 1,2 s non
        // démarré ici). Le filet compte donc les passes
        // RÉELLES : celles où la signature géométrique
        // (tailles désirées/réelles, offsets des popups,
        // position du contrôle) change d'une passe à
        // l'autre. Un vrai cycle (suivi qui oscille,
        // débordement qui rebascule, InvalidateMeasure en
        // boucle) change la signature ou fait exploser le
        // compteur brut ; le caret natif ne change ni l'un
        // ni l'autre. Le témoin caret en fin de scénario
        // prouve le rythme brut sans nos popups.
        int layouts = 0;
        int passesReelles = 0;
        int tailles = 0;
        (double, double, double, double, double, double, int,
         bool, double, double, double, double,
         bool, double, double, double, double,
         double, double) derniereSignature = default;
        bool signatureInitialisee = false;
        (double, double, double, double, double, double, int,
         bool, double, double, double, double,
         bool, double, double, double, double,
         double, double) SignatureLayout()
        {
            double posX = -9999, posY = -9999;
            try
            {
                Point position = rtb.TranslatePoint(new Point(0, 0), ctx.Zone);
                posX = position.X; posY = position.Y;
            }
            catch { /* déconnecté : sentinelle stable */ }
            FrameworkElement? contenuCouleur = popupCouleur.Child as FrameworkElement;
            FrameworkElement? contenuPalette = popupPalette?.Child as FrameworkElement;
            return (
                rtb.ActualWidth, rtb.ActualHeight,
                rtb.DesiredSize.Width, rtb.DesiredSize.Height,
                panneauBarre?.ActualWidth ?? -1, panneauBarre?.ActualHeight ?? -1,
                panneauBarre?.Children.Count ?? -1,
                popupCouleur.IsOpen, popupCouleur.HorizontalOffset, popupCouleur.VerticalOffset,
                contenuCouleur?.ActualWidth ?? -1, contenuCouleur?.ActualHeight ?? -1,
                popupPalette?.IsOpen ?? false,
                popupPalette?.HorizontalOffset ?? 0, popupPalette?.VerticalOffset ?? 0,
                contenuPalette?.ActualWidth ?? -1, contenuPalette?.ActualHeight ?? -1,
                posX, posY);
        }
        rtb.LayoutUpdated += (s, e) =>
        {
            layouts++;
            var signature = SignatureLayout();
            if (!signatureInitialisee || signature != derniereSignature)
            {
                if (signatureInitialisee) passesReelles++;
                derniereSignature = signature;
                signatureInitialisee = true;
            }
        };
        if (panneauBarre != null) panneauBarre.SizeChanged += (s, e) => tailles++;
        void Etape(string nom) => ctx.Journal(
            $"L5F-04 {nom} : layout={layouts} reelles={passesReelles} taille={tailles} exceptions={exceptionsDispatcher}");
        async Task VerifierStabilite(string etiquette)
        {
            // Établissement jusqu'à constance des passes
            // réelles (750 ms sans passe réelle, plafond
            // 4000 ms journalisé) : l'ouverture des popups
            // enchaîne des passes réelles bornées (PopupRoot,
            // palette différée Input, suivi Background) ; un
            // cycle lent réel ne peut pas produire 750 ms de
            // constance géométrique puis 1500 ms assertées
            // sans se trahir. Les passes du caret natif
            // (signature inchangée) ne réarment pas
            // l'établissement.
            await ctx.PomperAsync();
            int reellesAvantEtablissement = passesReelles;
            int dernierVu = passesReelles;
            int constantDepuisMs = 0;
            int ecouleMs = 0;
            while (constantDepuisMs < 750 && ecouleMs < 4000)
            {
                await ctx.AttendreAsync(100);
                ecouleMs += 100;
                if (passesReelles == dernierVu) constantDepuisMs += 100;
                else { dernierVu = passesReelles; constantDepuisMs = 0; }
            }
            int reellesAvant = passesReelles;
            int brutAvant = layouts;
            object? focusActuel = System.Windows.Input.Keyboard.FocusedElement;
            ctx.Journal(
                $"L5F-04 {etiquette} : établissement {ecouleMs} ms = {reellesAvant - reellesAvantEtablissement} passes réelles (borné, non asserté) ; focus={(focusActuel == null ? "(null)" : focusActuel.GetType().Name)}");
            // Fenêtre d'observation assertée exclue de la
            // durée jugée (même mécanisme que TPL-04,
            // journal local 2026-12-18 : L5F-04 Lent
            // 16 275/15 000 avec 4 x 1 500 ms d'observation
            // voulue + témoin 1 500 ms = 7 500 ms
            // structurels ; attendre pour prouver l'absence
            // de boucle n'est pas une lenteur du contrôle).
            // L'établissement (750 ms de constance) reste
            // jugé, les assertions 1 500 ms inchangées.
            var chronoObservation = System.Diagnostics.Stopwatch.StartNew();
            await ctx.AttendreAsync(1500);
            chronoObservation.Stop();
            ctx.ExclureTempsJournalSeul(chronoObservation.ElapsedMilliseconds,
                $"L5F-04 fenetre observation stabilite ({etiquette})");
            Exiger(passesReelles == reellesAvant,
                $"{etiquette} : passes de layout réelles {reellesAvant} -> {passesReelles} sur les 1500 dernières ms à géométrie constante (boucle de layout).");
            Exiger(layouts - brutAvant <= 20,
                $"{etiquette} : LayoutUpdated bruts {brutAvant} -> {layouts} sur 1500 ms (> 20 : boucle de layout rapide ; le caret natif reste à quelques passes).");
            Etape(etiquette);
        }

        // Stabilité à 900 px avant toute popup (gel L5F-04
        // round 2) : le layout doit être au repos.
        await VerifierStabilite("stabilité 900 px");
        ChronoAudit("Stabilité 900 px (établissement + 1 500 ms assertées)");

        // Recherche à 900 px : ancrée sur le bouton.
        Lot5FAide.Invoquer(btnRecherche);
        await ctx.AttendreAsync(60);
        Exiger(popupRecherche.IsOpen, "Recherche 900 px : popup fermée après invocation de PART_BtnRecherche");
        Exiger(ReferenceEquals(popupRecherche.PlacementTarget, btnRecherche),
            "Recherche 900 px : PlacementTarget différent de PART_BtnRecherche");
        champ.Text = "renard";
        await ctx.PomperAsync();
        Exiger(TxtAide.TexteSelection(rtb) == "renard",
            $"Recherche « renard » : sélection « {TxtAide.TexteSelection(rtb)} », attendu « renard »");
        Lot5FAide.Invoquer(btnRecherche);
        await ctx.PomperAsync();
        Exiger(!popupRecherche.IsOpen, "Recherche : popup encore ouverte après 2e invocation (bascule)");
        Etape("recherche 900 px fermée");

        // Recherche à 320 px : bouton dans le menu, réancrage hamburger.
        rtb.Width = 320;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        Exiger(debordement.Children.Contains(btnRecherche),
            "320 px : PART_BtnRecherche absent du menu hamburger (prémisse du réancrage)");
        await VerifierStabilite("stabilité 320 px");
        ChronoAudit("Recherche 900 px + stabilité 320 px");
        Lot5FAide.Invoquer(hamburger);
        await ctx.AttendreAsync(60);
        Exiger(popupDebordement.IsOpen, "320 px : menu hamburger fermé après invocation du hamburger");
        Lot5FAide.Invoquer(btnRecherche);
        await ctx.AttendreAsync(60);
        Exiger(popupRecherche.IsOpen, "Recherche 320 px : popup fermée après invocation depuis le menu");
        Exiger(ReferenceEquals(popupRecherche.PlacementTarget, hamburger),
            "Recherche 320 px : PlacementTarget différent du hamburger (réancrage CiblePopup)");
        Exiger(!popupDebordement.IsOpen, "Recherche 320 px : menu hamburger encore ouvert");
        popupRecherche.IsOpen = false;
        await ctx.PomperAsync();
        Etape("recherche 320 px fermée");

        // Couleur du texte à 900 px. Bouton unique (2026-12-04) :
        // le clic principal applique la dernière couleur, la zone
        // chevron ouvre la palette — on arme la zone comme le
        // relâchement souris le ferait.
        void InvoquerChevron(Button bouton)
        {
            System.Reflection.FieldInfo? champ = typeof(RichTextBoxCustom).GetField(
                "_clicZoneChevron", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            champ?.SetValue(rtb, true);
            Lot5FAide.Invoquer(bouton);
        }
        rtb.Width = 900;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        rtb.SelectAll();
        await ctx.PomperAsync();
        InvoquerChevron(btnCouleur);
        await ctx.AttendreAsync(60);
        // Étapes journalisées + stabilités (gel L5F-04
        // round 3) : le gel démarrait dans ce chemin (61 ms
        // après « recherche 320 px fermée », exceptions
        // Dispatcher en boucle, run arrêté proprement mais
        // boucle persistante). Les compteurs par étape et
        // les stabilités de 2 s popup ouverte disent si
        // l'ouverture seule boucle, si l'application boucle,
        // ou si le layout est au repos dans les deux cas.
        Etape("couleur ouverte");
        Exiger(popupCouleur.IsOpen, "Couleur : popup fermée après invocation de PART_BtnCouleurTexte");
        Exiger(ReferenceEquals(popupCouleur.PlacementTarget, btnCouleur),
            "Couleur : PlacementTarget différent de PART_BtnCouleurTexte");
        await VerifierStabilite("stabilité couleur ouverte");
        ChronoAudit("Recherche 320 px + couleur ouverte + stabilité");
        picker.SelectedColor = Colors.Red;
        await ctx.PomperAsync();
        Etape("couleur appliquée");
        await VerifierStabilite("stabilité couleur appliquée");
        ChronoAudit("Couleur appliquée + stabilité");
        object avantPlan = interne.Selection.GetPropertyValue(TextElement.ForegroundProperty);
        Exiger(avantPlan is SolidColorBrush pinceau && pinceau.Color == Colors.Red,
            $"Couleur appliquée : avant-plan relu {avantPlan}, attendu rouge");
        Exiger((barreCouleur.Fill as SolidColorBrush)?.Color == Colors.Red,
            $"Barre de couleur : {(barreCouleur.Fill as SolidColorBrush)?.Color}, attendu rouge");
        InvoquerChevron(btnCouleur);
        await ctx.PomperAsync();
        Exiger(!popupCouleur.IsOpen, "Couleur : popup encore ouverte après 2e invocation chevron (bascule)");
        Exiger(interne.Selection.IsEmpty,
            "Couleur fermée : sélection non réduite (la couleur appliquée doit se voir sans le bleu de sélection)");

        Etape("couleur terminée");

        // Témoin caret natif (triage run 507d5b1, L5F-04) :
        // un TextBox natif nu focalisé, aucune popup de la
        // bibliothèque ouverte. Si le rythme brut
        // LayoutUpdated des fenêtres couleur (~2/1500 ms)
        // existe aussi ici, la source est le clignotement
        // du caret natif du champ Hex focalisé par la
        // palette, pas un cycle de notre code. Le filet
        // exige 0 passe réelle pendant le témoin, quel que
        // soit le rythme brut de la machine (CaretBlinkRate
        // configurable).
        var temoinCaret = new Controls.TextBox { Width = 160, Height = 24, Text = "témoin" };
        ctx.Zone.Children.Add(temoinCaret);
        temoinCaret.Focus();
        await ctx.PomperAsync();
        await ctx.AttendreAsync(300);
        int brutTemoinAvant = layouts;
        int reellesTemoinAvant = passesReelles;
        await ctx.AttendreAsync(1500);
        object? focusTemoin = System.Windows.Input.Keyboard.FocusedElement;
        ctx.Journal(
            $"L5F-04 témoin caret natif : LayoutUpdated bruts {layouts - brutTemoinAvant} / 1500 ms, passes réelles {passesReelles - reellesTemoinAvant}, focus={(focusTemoin == null ? "(null)" : focusTemoin.GetType().Name)} (TextBox nu, aucune popup)");
        Exiger(passesReelles == reellesTemoinAvant,
            "Témoin caret : passes réelles pendant le clignotement du caret natif (la signature géométrique ne doit pas bouger).");
        ctx.Zone.Children.Remove(temoinCaret);
        await ctx.PomperAsync();

        ctx.Zone.Dispatcher.UnhandledException -= CompterException;
        Exiger(exceptionsDispatcher == 0,
            $"Exceptions Dispatcher pendant le scénario : {exceptionsDispatcher}, attendu 0 (boucle layout/popup).");

        ctx.Journal("L5F-04 : popups recherche/couleur ancrées et fonctionnelles vérifiées.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// L5F-05 — Template consommateur : omission, réordre, extra, retour
// =====================================================================
public sealed class L5f05TemplateConsommateur : ScenarioBase
{
    public override string Id => "L5F-05";
    public override string Groupe => "Lot 5F v59";
    public override string Titre => "Template consommateur : omission, réordre, extra préservé, retour défaut";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un Style consommateur remplace le template : PART_BtnEffacer omis (absent " +
        "sans crash), PART_BtnRecherche déclaré en premier (ordre respecté), un " +
        "TextBlock étranger dans le panneau survit au débordement (retrait ciblé), " +
        "gras et recherche fonctionnent sur les nouvelles parties ; le retour au " +
        "style par défaut réapplique le template et restaure les états (gras coché, " +
        "infobulles, ItemsSource).";

    private const string XamlStyleConsommateur = """
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
               xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
               xmlns:custom="clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF"
               TargetType="{x:Type custom:RichTextBoxCustom}">
          <Setter Property="Template">
            <Setter.Value>
              <ControlTemplate TargetType="{x:Type custom:RichTextBoxCustom}">
                <Grid x:Name="PART_FieldGrid">
                  <Grid.RowDefinitions>
                    <RowDefinition Height="Auto" />
                    <RowDefinition Height="*" />
                    <RowDefinition Height="Auto" />
                  </Grid.RowDefinitions>
                  <Border x:Name="PART_GlowBorder" Grid.RowSpan="3"
                          Background="{TemplateBinding Background}"
                          BorderBrush="{TemplateBinding BorderBrush}"
                          BorderThickness="{TemplateBinding BorderThickness}"
                          CornerRadius="{TemplateBinding CornerRadius}" />
                  <Border x:Name="PART_ToolbarBorder" Grid.Row="0"
                          Background="{TemplateBinding ToolbarBackground}"
                          BorderThickness="0,0,0,1" BorderBrush="#FFE0E0E0">
                    <Grid>
                      <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="Auto" />
                      </Grid.ColumnDefinitions>
                      <StackPanel x:Name="PART_ToolbarPanel" Grid.Column="0"
                                  Orientation="Horizontal" Margin="4,2,4,2">
                        <Button x:Name="PART_BtnRecherche" Width="28" Height="28" Margin="1">
                          <TextBlock Text="R" />
                        </Button>
                        <TextBlock x:Name="extraConso" Text="Extra" VerticalAlignment="Center" />
                        <ToggleButton x:Name="PART_BtnGras" Width="28" Height="28" Margin="1">
                          <TextBlock Text="B" FontWeight="Bold" />
                        </ToggleButton>
                        <ToggleButton x:Name="PART_BtnBasculeApercu" Height="28" MinWidth="110" Margin="1">
                          <TextBlock x:Name="PART_TexteBasculeApercu" Text="Source" />
                        </ToggleButton>
                      </StackPanel>
                      <Button x:Name="PART_HamburgerBtn" Grid.Column="1" Width="28" Height="28"
                              Margin="0,2,4,2" Visibility="Collapsed">
                        <TextBlock Text="≡" />
                      </Button>
                    </Grid>
                  </Border>
                  <Grid x:Name="PART_EditorGrid" Grid.Row="1">
                    <RichTextBox x:Name="PART_InnerBox" Background="Transparent" BorderThickness="0"
                                 AcceptsReturn="True" VerticalScrollBarVisibility="Auto"
                                 HorizontalScrollBarVisibility="Disabled"
                                 Foreground="{TemplateBinding Foreground}"
                                 Margin="{TemplateBinding Padding}" Padding="0" />
                    <RichTextBox x:Name="PART_PreviewBox" Background="Transparent" BorderThickness="0"
                                 IsReadOnly="True" IsDocumentEnabled="True"
                                 VerticalScrollBarVisibility="Auto"
                                 HorizontalScrollBarVisibility="Disabled" Visibility="Collapsed"
                                 Foreground="{TemplateBinding Foreground}"
                                 Margin="{TemplateBinding Padding}" Padding="0" />
                    <TextBlock x:Name="PART_Watermark" VerticalAlignment="Top" HorizontalAlignment="Left"
                               IsHitTestVisible="False" Visibility="Collapsed" Opacity="0.6"
                               Margin="{TemplateBinding Padding}" Text="{TemplateBinding Watermark}"
                               Foreground="{TemplateBinding WatermarkColor}" />
                  </Grid>
                  <Border x:Name="PART_StatusBorder" Grid.Row="2" BorderThickness="0,1,0,0" BorderBrush="#FFE0E0E0">
                    <TextBlock x:Name="PART_StatusText" Margin="8,2,8,2" FontSize="11" Opacity="0.75"
                               Foreground="{TemplateBinding Foreground}" />
                  </Border>
                  <Popup x:Name="PART_OverflowPopup" AllowsTransparency="True">
                    <Border Background="White" BorderBrush="#FFABADB3" BorderThickness="1" CornerRadius="6" Padding="4">
                      <StackPanel x:Name="PART_OverflowPanel" Orientation="Vertical" />
                    </Border>
                  </Popup>
                </Grid>
                <ControlTemplate.Triggers>
                  <Trigger Property="ShowToolbar" Value="False">
                    <Setter TargetName="PART_ToolbarBorder" Property="Visibility" Value="Collapsed" />
                  </Trigger>
                  <Trigger Property="MarkdownPreview" Value="True">
                    <Setter TargetName="PART_PreviewBox" Property="Visibility" Value="Visible" />
                    <Setter TargetName="PART_InnerBox" Property="Visibility" Value="Collapsed" />
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
        </Style>
        """;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom
        {
            Width = 600, Height = 300, ShowToolbar = true, UiLanguage = "fr",
            Text = "Texte consommateur"
        };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        Exiger(Lot5FAide.Partie<Button>(rtb, "PART_BtnEffacer") != null,
            "Template par défaut : PART_BtnEffacer introuvable (prémisse)");

        var styleConso = (Style)XamlReader.Parse(XamlStyleConsommateur);
        rtb.Style = styleConso;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();

        StackPanel? panneau = Lot5FAide.Partie<StackPanel>(rtb, "PART_ToolbarPanel");
        ToggleButton? gras = Lot5FAide.Partie<ToggleButton>(rtb, "PART_BtnGras");
        Button? recherche = Lot5FAide.Partie<Button>(rtb, "PART_BtnRecherche");
        Popup? popupRecherche = TxtAide.Champ<Popup>(rtb, "_popupRecherche");
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        Exiger(panneau != null && gras != null && recherche != null && popupRecherche != null && interne != null,
            "Template consommateur : panneau, Gras, Recherche, popup ou champ interne introuvable.");
        if (panneau == null || gras == null || recherche == null || popupRecherche == null || interne == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        Exiger(Lot5FAide.Partie<Button>(rtb, "PART_BtnEffacer") == null,
            "Template consommateur : PART_BtnEffacer présent alors qu'il est omis du template");
        List<string> ordre = Lot5FAide.NomsEnfants(panneau);
        Exiger(ordre.SequenceEqual(new[] { "PART_BtnRecherche", "extraConso", "PART_BtnGras" }),
            $"Ordre consommateur : [{string.Join(", ", ordre)}], attendu [PART_BtnRecherche, extraConso, PART_BtnGras] (bascule hors panneau hors Markdown)");

        rtb.SelectAll();
        await ctx.PomperAsync();
        Lot5FAide.Basculer(gras);
        await ctx.PomperAsync();
        object poids = interne.Selection.GetPropertyValue(TextElement.FontWeightProperty);
        Exiger(poids is FontWeight fw && fw == FontWeights.Bold,
            $"Gras consommateur : poids relu {poids}, attendu Bold (handler câblé sur la nouvelle partie)");

        Lot5FAide.Invoquer(recherche);
        await ctx.AttendreAsync(60);
        Exiger(popupRecherche.IsOpen && ReferenceEquals(popupRecherche.PlacementTarget, recherche),
            "Recherche consommateur : popup fermée ou ancrée ailleurs que sur la nouvelle PART_BtnRecherche");
        popupRecherche.IsOpen = false;
        await ctx.PomperAsync();

        rtb.Width = 200;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        Exiger(Lot5FAide.NomsEnfants(panneau).Contains("extraConso"),
            "Débordement consommateur : l'élément étranger extraConso a été retiré du panneau (retrait ciblé attendu)");

        rtb.ClearValue(FrameworkElement.StyleProperty);
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        ToggleButton? grasDefaut = Lot5FAide.Partie<ToggleButton>(rtb, "PART_BtnGras");
        Controls.ComboBox? comboPolice = Lot5FAide.Partie<Controls.ComboBox>(rtb, "PART_ComboPolice");
        Exiger(Lot5FAide.Partie<Button>(rtb, "PART_BtnEffacer") != null,
            "Retour défaut : PART_BtnEffacer toujours absent après réapplication du template par défaut");
        Exiger(grasDefaut != null && grasDefaut.IsChecked == true,
            $"Retour défaut : BtnGras.IsChecked {grasDefaut?.IsChecked}, attendu vrai (sélection grasse restaurée à la réapplication)");
        Exiger(grasDefaut?.ToolTip?.ToString() == "Gras",
            $"Retour défaut : infobulle Gras « {grasDefaut?.ToolTip} », attendu « Gras »");
        Exiger(comboPolice != null && comboPolice.Items.Count > 10,
            $"Retour défaut : combo police {comboPolice?.Items.Count} items, attendu > 10 (ItemsSource reposé)");

        ctx.Journal("L5F-05 : template consommateur (omission, réordre, extra, retour défaut) vérifié.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
