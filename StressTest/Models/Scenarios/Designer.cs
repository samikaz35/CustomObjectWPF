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
        "(parité natif / C6 — le contenu d'exemple est posé par l'initializer design-time au dépôt VS). " +
        "Famille taille posée (2026-12-21, bug Expander Height) : Width=320/Height=160 posés sur les 31 contrôles, " +
        "le fond/contenu du template doit suivre selon le contrat de chaque famille (plein cadre, piste pleine " +
        "largeur centrée, ou glyphe naturel centré) — ActualWidth/Height du contrôle seul ne prouve rien, WPF " +
        "le garantit même quand le fond reste figé.";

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
            // ScrollViewer : taille intrinsèque 0 légitime à
            // vide (viewer sans contenu). Au dépôt VS,
            // l'assembly Design pose la taille explicite
            // DefaultSize (MetadataStore : 300x200) — on simule
            // le dépôt en la posant, puis on exige que la
            // mesure l'honore. Toast (2026-12-21) : SANS taille
            // au dépôt, exprès — service en surimpression
            // ancré au coin, fermé = aucune place (VIE-14),
            // ouvert il se mesure sur son contenu ; poser
            // 320x80 figeait sa boîte. Son 0 fermé est donc
            // le contrat, pas un dépôt invisible. Les 29
            // autres contrôles mesurent > 0 intrinsèquement.
            if (nom == "ScrollViewerCustom") { controle.Width = 300; controle.Height = 200; }
            ctx.Zone.Children.Add(controle);
            await ctx.PomperAsync();
            controle.Measure(new Size(800, 600));
            Size desiree = controle.DesiredSize;
            ctx.Journal($"{nom} : DesiredSize {desiree.Width:0}x{desiree.Height:0}");
            if (nom != "ToastCustom" && (desiree.Width <= 0 || desiree.Height <= 0))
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

        // Hauteur explicite Expander (Samuel 2026-12-21) :
        // Height posé doit étirer le fond et la zone de
        // contenu, pas seulement le cadre de sélection du
        // designer. Avant (rangées Auto/Auto), le fond
        // restait figé à la taille naturelle en hauteur
        // pendant que la largeur suivait. Déplié, replié et
        // direction Up : fond = Height au pixel, en-tête à
        // sa taille naturelle.
        foreach ((bool deplie, CustomObjectWPF.Model.ExpandDirection direction) in new[]
                 { (true, CustomObjectWPF.Model.ExpandDirection.Down), (false, CustomObjectWPF.Model.ExpandDirection.Down),
                   (true, CustomObjectWPF.Model.ExpandDirection.Up), (false, CustomObjectWPF.Model.ExpandDirection.Up) })
        {
            var expander = new ExpanderCustom
            {
                Header = "En-tête", Content = "Contenu",
                Width = 280, Height = 240,
                IsExpanded = deplie, ExpandDirection = direction,
            };
            ctx.Zone.Children.Add(expander);
            await ctx.PomperAsync();
            Border? fond = expander.Template?.FindName("PART_GlowBorder", expander) as Border;
            Border? bandeau = expander.Template?.FindName("PART_HeaderBand", expander) as Border;
            ctx.Journal($"Expander Height=240 deplie={deplie} {direction} : " +
                        $"controle {expander.ActualHeight:0} fond {fond?.ActualHeight:0} en-tete {bandeau?.ActualHeight:0}");
            ctx.Verifier(fond != null && Math.Abs(fond.ActualHeight - 240) < 0.5,
                $"Expander Height=240 deplie={deplie} {direction} : fond {fond?.ActualHeight:0.0} attendu 240 (hauteur figée ?)");
            ctx.Verifier(bandeau != null && bandeau.ActualHeight > 0 && bandeau.ActualHeight < 120,
                $"Expander Height=240 deplie={deplie} {direction} : en-tête {bandeau?.ActualHeight:0.0} doit rester naturel");
            ctx.Zone.Children.Remove(expander);
        }

        // Hauteur/largeur explicites Pagination (2026-12-21) :
        // le fond doit suivre Width/Height au pixel, le panneau
        // de boutons rester naturel et centré verticalement.
        // Avant (racine Left/Center + taille recopiée par
        // SyncGlowSize), la barre restait figée à sa taille
        // naturelle — même défaut que l'Expander Auto/Auto.
        var pagination = new PaginationCustom
        {
            CurrentPage = 2, TotalPages = 5, Width = 600, Height = 120,
        };
        ctx.Zone.Children.Add(pagination);
        await ctx.PomperAsync();
        Border? fondPagination = pagination.Template?.FindName("PART_GlowBorder", pagination) as Border;
        ctx.Journal($"Pagination 600x120 : controle {pagination.ActualWidth:0}x{pagination.ActualHeight:0} " +
                    $"fond {fondPagination?.ActualWidth:0}x{fondPagination?.ActualHeight:0}");
        ctx.Verifier(fondPagination != null
                     && Math.Abs(fondPagination.ActualWidth - 600) < 0.5
                     && Math.Abs(fondPagination.ActualHeight - 120) < 0.5,
            $"Pagination Width=600 Height=120 : fond {fondPagination?.ActualWidth:0.0}x{fondPagination?.ActualHeight:0.0} attendu 600x120 (taille figée ?)");
        ctx.Zone.Children.Remove(pagination);

        // =====================================================
        // Famille taille posée (Samuel 2026-12-21) : le bug
        // Expander (Height posé, fond figé en hauteur, largeur
        // OK) peut exister dans n'importe quel template dont
        // les rangées/colonnes sont Auto/Auto ou dont le fond
        // est aligné Left/Top. Preuve famille dans DSG-01
        // même (aucun nouvel Id, dénominateur inchangé) :
        // Width=320/Height=160 — très au-dessus de la taille
        // naturelle de presque tous — posés sur les 31
        // contrôles, et on mesure la PARTIE du template qui
        // porte le fond/contenu, jamais le contrôle seul
        // (ActualWidth/Height = taille posée même quand le
        // fond reste figé : c'est exactement le bug).
        //
        // Trois contrats, lus dans les templates :
        //  - Plein : le fond (et la grille de contenu) =
        //    320x160 au pixel. Champs Auto/*/Auto (la rangée
        //    étoile absorbe, validation repliée = 0), Button,
        //    Card, ListBox, Pagination (corrigée 2026-12-21 :
        //    racine/fond stretch), RichTextBox (fond
        //    RowSpan=3), ScrollViewer, Segmented, Toast ouvert.
        //    Expander : prouvé juste au-dessus (240, 4 combos).
        //  - Piste : Slider/RangeSlider/ProgressBar, la piste
        //    suit la largeur (320), garde sa hauteur propre
        //    (TrackHeight/BarHeight) et reste centrée
        //    verticalement — parité natif, pas un fond figé.
        //  - Naturel centré : CheckBox/RadioButton/Toggle/
        //    Rating, le glyphe garde sa taille
        //    naturelle (racine HorizontalAlignment=Left ou
        //    panneau centré, fond transparent ou pastilles) et
        //    reste centré verticalement dans les 160 posés.
        //    Si Samuel veut un jour que leur fond s'étire,
        //    ce test le dira en Anomalie nommée au lieu de
        //    laisser le designer mentir en silence.
        // Spéciaux : TabControl (contenu = 320 x (160 moins
        // la barre d'onglets)), Circular (cadre plein, anneau
        // = min(320,160) centré), Divider (trait = largeur
        // posée, à mi-hauteur).
        // Toutes les fautes sont collectées : un seul run
        // nomme chaque contrôle figé, pas seulement le 1er.
        // =====================================================
        ctx.Etape("Famille taille posée 320x160 (31 contrôles)");
        const double largeurPosee = 320, hauteurPosee = 160;
        // (nom, fabriquer, partie fond/contenu, contrat)
        // contrat : "plein" | "piste" | "naturel"
        (string Nom, Func<FrameworkElement> Fabriquer, string Partie, string Contrat)[] famille =
        {
            ("AutoCompleteBoxCustom", () => new AutoCompleteBoxCustom(), "PART_GlowBorder", "plein"),
            ("ButtonCustom", () => new ButtonCustom { Content = "Bouton" }, "PART_GlowBorder", "plein"),
            ("CardCustom", () => new CardCustom { Title = "Titre", Content = "Contenu" }, "PART_GlowBorder", "plein"),
            ("CheckBoxCustom", () => new CheckBoxCustom { Content = "Case" }, "PART_ContentPanel", "naturel"),
            ("ColorPickerCustom", () => new ColorPickerCustom(), "PART_GlowBorder", "plein"),
            ("ComboBoxCustom", () => new ComboBoxCustom(), "PART_GlowBorder", "plein"),
            ("DatePickerCustom", () => new DatePickerCustom(), "PART_GlowBorder", "plein"),
            ("FilePickerCustom", () => new FilePickerCustom(), "PART_GlowBorder", "plein"),
            ("ListBoxCustom", () => new ListBoxCustom { ItemsSource = new[] { "Alpha", "Beta" } }, "PART_ListBorder", "plein"),
            ("NumericUpDownCustom", () => new NumericUpDownCustom(), "PART_GlowBorder", "plein"),
            ("PaginationCustom", () => new PaginationCustom { TotalPages = 5, CurrentPage = 2 }, "PART_GlowBorder", "plein"),
            ("PasswordBoxCustom", () => new PasswordBoxCustom(), "PART_GlowBorder", "plein"),
            ("PasswordRevealCustom", () => new PasswordRevealCustom(), "PART_GlowBorder", "plein"),
            ("ProgressBarCustom", () => new ProgressBarCustom { Minimum = 0, Maximum = 100, Value = 40 }, "PART_TrackBorder", "piste"),
            ("RadioButtonCustom", () => new RadioButtonCustom { Content = "Radio" }, "PART_RootGrid", "naturel"),
            ("RangeSliderCustom", () => new RangeSliderCustom(), "PART_TrackBorder", "piste"),
            ("RatingCustom", () => new RatingCustom { Maximum = 5, Value = 3 }, "PART_StarsPanel", "naturel"),
            ("RichTextBoxCustom", () => new RichTextBoxCustom(), "PART_GlowBorder", "plein"),
            ("ScrollViewerCustom", () => new ScrollViewerCustom { Content = new TextBlock { Text = "Contenu" } }, "PART_RootBorder", "plein"),
            ("SearchBoxCustom", () => new SearchBoxCustom(), "PART_GlowBorder", "plein"),
            ("SegmentedControlCustom", () => new SegmentedControlCustom { ItemsSource = new[] { "A", "B", "C" } }, "PART_GroupBorder", "plein"),
            ("SliderCustom", () => new SliderCustom { Minimum = 0, Maximum = 100, Value = 40 }, "PART_Track", "piste"),
            ("TagBoxCustom", () => new TagBoxCustom(), "PART_GlowBorder", "plein"),
            ("TextBoxCustom", () => new TextBoxCustom { Text = "Texte" }, "PART_GlowBorder", "plein"),
            ("TimePickerCustom", () => new TimePickerCustom(), "PART_GlowBorder", "plein"),
            ("ToastCustom", () => new ToastCustom { Title = "Titre", Message = "Message", Duration = 0, IsOpen = true }, "PART_GlowBorder", "plein"),
            ("ToggleSwitchCustom", () => new ToggleSwitchCustom { Content = "Interrupteur" }, "PART_Track", "naturel"),
        };
        // 27 ici + Expander (au-dessus) + TabControl,
        // CircularProgressBar et Divider (spéciaux ci-dessous)
        // = 31 contrôles, aucun oublié.
        foreach ((string nom, Func<FrameworkElement> fabriquer, string partie, string contrat) in famille)
        {
            FrameworkElement controle = fabriquer();
            controle.Width = largeurPosee;
            controle.Height = hauteurPosee;
            ctx.Zone.Children.Add(controle);
            await ctx.PomperAsync();
            controle.UpdateLayout();
            FrameworkElement? fond = (controle as Control)?.Template?.FindName(partie, controle) as FrameworkElement;
            if (fond == null)
            {
                fautes.Add($"{nom} taille posée : partie {partie} introuvable dans le template");
                ctx.Zone.Children.Remove(controle);
                continue;
            }
            Point origine = fond.TranslatePoint(new Point(0, 0), controle);
            ctx.Journal($"{nom} 320x160 [{contrat}] : controle {controle.ActualWidth:0}x{controle.ActualHeight:0}, " +
                        $"{partie} {fond.ActualWidth:0.0}x{fond.ActualHeight:0.0} en ({origine.X:0.0},{origine.Y:0.0})");
            if (Math.Abs(controle.ActualWidth - largeurPosee) >= 0.5 ||
                Math.Abs(controle.ActualHeight - hauteurPosee) >= 0.5)
                fautes.Add($"{nom} : ActualSize {controle.ActualWidth:0}x{controle.ActualHeight:0}, attendu 320x160 posés");
            switch (contrat)
            {
                case "plein":
                    if (Math.Abs(fond.ActualWidth - largeurPosee) >= 0.5 ||
                        Math.Abs(fond.ActualHeight - hauteurPosee) >= 0.5)
                        fautes.Add($"{nom} taille posée : fond {partie} {fond.ActualWidth:0.0}x{fond.ActualHeight:0.0}, " +
                                   "attendu 320x160 (fond/contenu figé, famille Expander ?)");
                    break;
                case "piste":
                    if (Math.Abs(fond.ActualWidth - largeurPosee) >= 0.5)
                        fautes.Add($"{nom} taille posée : piste {partie} largeur {fond.ActualWidth:0.0}, attendu 320 (largeur figée ?)");
                    if (fond.ActualHeight <= 0 || fond.ActualHeight >= hauteurPosee / 2)
                        fautes.Add($"{nom} taille posée : piste {partie} hauteur {fond.ActualHeight:0.0}, attendu hauteur propre < 80");
                    if (origine.Y < 20)
                        fautes.Add($"{nom} taille posée : piste {partie} collée en haut (Y={origine.Y:0.0}), attendu centrée dans 160");
                    break;
                case "naturel":
                    if (fond.ActualHeight <= 0 || fond.ActualHeight >= hauteurPosee / 2)
                        fautes.Add($"{nom} taille posée : {partie} hauteur {fond.ActualHeight:0.0}, attendu glyphe naturel < 80");
                    if (Math.Abs(origine.Y + fond.ActualHeight / 2 - hauteurPosee / 2) >= 3)
                        fautes.Add($"{nom} taille posée : {partie} centre Y={origine.Y + fond.ActualHeight / 2:0.0}, attendu 80 (centré dans 160)");
                    break;
            }
            ctx.Zone.Children.Remove(controle);
        }

        // Spéciaux famille taille posée.
        // TabControl : le contenu prend toute la largeur et
        // la hauteur moins la barre d'onglets (naturelle).
        var onglets = new TabControlCustom { Width = largeurPosee, Height = hauteurPosee };
        onglets.Items.Add(new TabItem { Header = "Onglet", Content = "Contenu" });
        ctx.Zone.Children.Add(onglets);
        await ctx.PomperAsync();
        onglets.UpdateLayout();
        FrameworkElement? contenuOnglets =
            onglets.Template?.FindName("PART_ContentBorder", onglets) as FrameworkElement;
        ctx.Journal($"TabControlCustom 320x160 [special] : PART_ContentBorder " +
                    $"{contenuOnglets?.ActualWidth:0.0}x{contenuOnglets?.ActualHeight:0.0}");
        if (contenuOnglets == null ||
            Math.Abs(contenuOnglets.ActualWidth - largeurPosee) >= 0.5 ||
            contenuOnglets.ActualHeight < hauteurPosee - 80 ||
            contenuOnglets.ActualHeight > hauteurPosee)
            fautes.Add($"TabControlCustom taille posée : contenu {contenuOnglets?.ActualWidth:0.0}x{contenuOnglets?.ActualHeight:0.0}, " +
                       "attendu 320 x (160 moins barre d'onglets)");
        ctx.Zone.Children.Remove(onglets);

        // CircularProgressBar : cadre plein cadre, anneau
        // carré = min(320,160) centré (jamais étiré en ovale,
        // jamais figé à 120x120 du constructeur).
        var anneau = new CircularProgressBarCustom
            { Width = largeurPosee, Height = hauteurPosee, Minimum = 0, Maximum = 100, Value = 40 };
        ctx.Zone.Children.Add(anneau);
        await ctx.PomperAsync();
        anneau.UpdateLayout();
        FrameworkElement? cadreAnneau =
            anneau.Template?.FindName("PART_FrameBorder", anneau) as FrameworkElement;
        FrameworkElement? pisteAnneau =
            anneau.Template?.FindName("PART_TrackEllipse", anneau) as FrameworkElement;
        ctx.Journal($"CircularProgressBarCustom 320x160 [special] : cadre " +
                    $"{cadreAnneau?.ActualWidth:0.0}x{cadreAnneau?.ActualHeight:0.0}, anneau " +
                    $"{pisteAnneau?.ActualWidth:0.0}x{pisteAnneau?.ActualHeight:0.0}");
        if (cadreAnneau == null ||
            Math.Abs(cadreAnneau.ActualWidth - largeurPosee) >= 0.5 ||
            Math.Abs(cadreAnneau.ActualHeight - hauteurPosee) >= 0.5)
            fautes.Add($"CircularProgressBarCustom taille posée : cadre {cadreAnneau?.ActualWidth:0.0}x{cadreAnneau?.ActualHeight:0.0}, attendu 320x160");
        if (pisteAnneau == null || pisteAnneau.ActualWidth <= 100 ||
            pisteAnneau.ActualWidth > hauteurPosee ||
            Math.Abs(pisteAnneau.ActualWidth - pisteAnneau.ActualHeight) >= 1)
            fautes.Add($"CircularProgressBarCustom taille posée : anneau {pisteAnneau?.ActualWidth:0.0}x{pisteAnneau?.ActualHeight:0.0}, " +
                       "attendu carré > 100 et <= 160 (suit min(largeur,hauteur), pas figé à 120)");
        ctx.Zone.Children.Remove(anneau);

        // Divider horizontal : le trait suit la largeur
        // posée et reste à mi-hauteur posée.
        var separateur = new DividerCustom { Width = largeurPosee, Height = hauteurPosee };
        ctx.Zone.Children.Add(separateur);
        await ctx.PomperAsync();
        separateur.UpdateLayout();
        var trait = separateur.Template?.FindName("PART_Line", separateur)
            as System.Windows.Shapes.Line;
        ctx.Journal($"DividerCustom 320x160 [special] : trait X2={trait?.X2:0.0} Y={trait?.Y1:0.0}");
        // Spacing par defaut Thickness(8) : le trait vit dans la
        // grille racine marginee, donc X2 = 320-16 et Y = 72
        // (CI417 : 304/72 mesures, contrat Spacing, pas un fond
        // fige). L'attente suit Spacing pose, pas la taille brute.
        double attenduX2 = largeurPosee - separateur.Spacing.Left - separateur.Spacing.Right;
        double attenduY = (hauteurPosee - separateur.Spacing.Top - separateur.Spacing.Bottom) / 2;
        if (trait == null || Math.Abs(trait.X2 - attenduX2) >= 1.5 ||
            Math.Abs(trait.Y1 - attenduY) >= 1.5)
            fautes.Add($"DividerCustom taille posée : trait X2={trait?.X2:0.0} Y={trait?.Y1:0.0}, attendu X2={attenduX2:0} à Y={attenduY:0} (320x160 moins Spacing)");
        ctx.Zone.Children.Remove(separateur);

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
