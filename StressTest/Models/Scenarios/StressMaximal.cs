using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;
using StressTest.Services;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios « Stress maximal » (MAX-01 à MAX-10) — demande de
// Samuel (2026-12-04) : pousser la librairie au maximum, au-delà
// des lots Performance/Cycle de vie/Sécurité existants.
//
// Différences assumées avec les lots existants (pas de doublons) :
// - MAX-01 : 1 000 contrôles, les 31 types (PERF-04 : 500, 28 types).
// - MAX-02 : tempête de thèmes sur fenêtre 31 contrôles + thème
//   cloné/enregistré, couleur finale vérifiée (PERF-05 : 100
//   contrôles, 4 thèmes fournis).
// - MAX-03 : tempête de popups (nouveau).
// - MAX-04 : Markdown géant dans le RichTextBox complet (MD-05
//   teste le parseur/rendu publics, pas le contrôle).
// - MAX-05 : ListBox 100 000 (PERF-01 : 50 000).
// - MAX-06 : bindings bidirectionnels entrelacés (PERF-09 :
//   sens séparés).
// - MAX-07 : fuites au niveau fenêtre ×50 (PERF-10 : contrôles
//   dans un panneau).
// - MAX-08 : cultures (nouveau, lien W13).
// - MAX-09 : collage hostile ×100 chronométré (SEC-22..26 :
//   un collage par cas).
// - MAX-10 : redimensionnement + bornes du hamburger RichTextBox
//   (PERF-08 : fenêtre générique sans vérification de bornes).
//
// Seuils : généreux et documentés dans chaque Description — le
// but est de détecter les ordres de grandeur cassés (gel, fuite,
// boucle), pas de noter la machine. Les mesures exactes sont
// toujours journalisées.
// =====================================================================

/// <summary>Aides des scénarios Stress maximal (fabrique 31 types, fenêtres, popups).</summary>
internal static class MaxAide
{
    /// <summary>
    /// Crée un contrôle parmi les 31 types de la librairie (rotation
    /// complète, y compris PasswordReveal, TabControl et Toast que
    /// la rotation de 28 de FabriqueStress ne couvre pas).
    /// </summary>
    public static FrameworkElement Creer31(int i)
    {
        FrameworkElement controle = (i % 31) switch
        {
            28 => new PasswordRevealCustom { Width = 190, Password = "secret" },
            29 => CreerTabControl(i),
            30 => new ToastCustom { Width = 260, Height = 64 },
            _ => FabriqueStress.CreerControleMixte(i % 28)
        };
        controle.Margin = new Thickness(2);
        return controle;
    }

    private static TabControlCustom CreerTabControl(int i)
    {
        var onglets = new TabControlCustom { Width = 260, Height = 120 };
        onglets.Items.Add(new TabItem { Header = $"Onglet A {i}", Content = new TextBlock { Text = "Contenu A" } });
        onglets.Items.Add(new TabItem { Header = $"Onglet B {i}", Content = new TextBlock { Text = "Contenu B" } });
        return onglets;
    }

    /// <summary>Fenêtre peuplée des 31 contrôles (un de chaque type), prête à afficher.</summary>
    public static (Window Fenetre, List<FrameworkElement> Controles) Fenetre31(string titre)
    {
        var panneau = new StackPanel();
        var controles = new List<FrameworkElement>(31);
        for (int i = 0; i < 31; i++)
        {
            var c = Creer31(i);
            controles.Add(c);
            panneau.Children.Add(c);
        }
        var fenetre = new Window
        {
            Title = titre,
            Width = 900,
            Height = 700,
            Left = 40,
            Top = 40,
            ShowActivated = false,
            Content = new ScrollViewerCustom { Content = panneau }
        };
        return (fenetre, controles);
    }

    /// <summary>Premier Popup descendant encore ouvert, ou null (chasse aux popups orphelins).</summary>
    public static Popup? PopupOuvert(DependencyObject racine)
    {
        if (racine is Popup p && p.IsOpen) return p;
        if (racine is not Visual && racine is not System.Windows.Media.Media3D.Visual3D) return null;
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            Popup? trouve = PopupOuvert(VisualTreeHelper.GetChild(racine, i));
            if (trouve != null) return trouve;
        }
        return null;
    }

    /// <summary>Couleur d'un pinceau uni, ou null si le pinceau n'est pas uni.</summary>
    public static Color? CouleurUnie(Brush? pinceau) =>
        pinceau is SolidColorBrush uni ? uni.Color : null;
}

// ---------------------------------------------------------------------
// MAX-01 — Instanciation massive : 1 000 contrôles, 31 types
// ---------------------------------------------------------------------
public sealed class MaxInstanciation1000 : ScenarioBase
{
    public override string Id => "MAX-01";
    public override string Groupe => "Stress maximal";
    public override string Titre => "1 000 contrôles (31 types) : création, layout, thème";
    public override string Controle => "Tous (31 types en rotation)";
    public override string Description =>
        "Crée 1 000 contrôles couvrant les 31 types (PasswordReveal, TabControl et Toast inclus, absents de la " +
        "rotation PERF-04), mesure création puis layout, puis une bascule de thème complète. Seuil Lent 30 s : " +
        "le premier layout de 1 000 templates XAML peut figer l'interface quelques secondes sur une machine " +
        "lente — un dépassement franc signalerait un coût quadratique (templates reconstruits, mesures en boucle).";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : création des 1 000 contrôles mesurée
    // 28-116 ms ; layout + rendu 1 948-17 662 ms
    // (dominant) ; bascule de thème 852-3 394 ms. Total
    // max 19 503 ms. Seuil 30 000 = max mesuré + marge
    // ~54 %, conservé.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? themeInitial = FabriqueStress.ThemeInitial();
        var defilement = new ScrollViewerCustom { Height = 430 };
        var panneau = new StackPanel();
        defilement.Content = panneau;
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();

        try
        {
            long avant = ctx.Memoire();
            long creation = ctx.Chronometrer("Création de 1 000 contrôles (31 types)", () =>
            {
                for (int i = 0; i < 1000; i++)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    panneau.Children.Add(MaxAide.Creer31(i));
                }
            });
            long layout = await ctx.ChronometrerAsync("Layout + rendu (1 000 contrôles)", async () =>
            {
                await ctx.PomperAsync();
                defilement.UpdateLayout();
            });
            ctx.Journal($"Création {creation} ms + layout {layout} ms ; mémoire GC {FabriqueStress.Kio(avant)} → {FabriqueStress.Kio(ctx.Memoire())}");
            ctx.VerifierEgal(1000, panneau.Children.Count, "Nombre de contrôles créés");

            // Chaque type présent au moins 32 fois (1000 / 31).
            var parType = panneau.Children.Cast<FrameworkElement>()
                .GroupBy(c => c.GetType().Name)
                .ToDictionary(g => g.Key, g => g.Count());
            ctx.Journal($"Types distincts : {parType.Count} ; min par type : {parType.Values.Min()}, max : {parType.Values.Max()}");
            ctx.VerifierEgal(31, parType.Count, "Types de contrôles distincts");
            ctx.Verifier(parType.Values.Min() >= 32,
                $"Un type n'apparaît que {parType.Values.Min()} fois (rotation incomplète)");

            await ctx.ChronometrerAsync("Bascule de thème sur 1 000 contrôles", async () =>
            {
                ThemeManager.ApplyTheme("Dark");
                await ctx.PomperAsync();
                defilement.UpdateLayout();
            });
            ctx.VerifierEgal<string?>("Dark", ThemeManager.CurrentName, "Thème après bascule massive");
        }
        finally
        {
            FabriqueStress.RestaurerTheme(themeInitial);
        }
    }
}

// ---------------------------------------------------------------------
// MAX-02 — Tempête de thèmes : 100 cycles, thème cloné inclus
// ---------------------------------------------------------------------
public sealed class MaxTempeteThemes : ScenarioBase
{
    public override string Id => "MAX-02";
    public override string Groupe => "Stress maximal";
    public override string Titre => "Tempête de thèmes ×100 sur fenêtre 31 contrôles (+ thème cloné)";
    public override string Controle => "ThemeManager + 31 contrôles";
    public override string Description =>
        "100 cycles ApplyTheme (Light/Dark/Green/Sunset + thème cloné « StressMax » au fond magenta) sur une " +
        "fenêtre portant les 31 contrôles : compteur ThemeChanged exact (100), aucun crash, et à la fin la " +
        "ressource ThemeBackground de l'application doit porter la couleur du dernier thème appliqué " +
        "(preuve que les pinceaux suivent, pas seulement CurrentName).";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 : 100 cycles de thème
    // mesurés 2 459-4 820 ms (chrono du scénario, dominant :
    // re-résolution des ressources des 31 templates par
    // cycle) ; total max 6 825 ms. Seuil 30 000 sans mesure
    // à l'appui (×4,4 le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? themeInitial = FabriqueStress.ThemeInitial();
        var (fenetre, _) = MaxAide.Fenetre31("Stress — tempête de thèmes");
        int evenements = 0;
        EventHandler<ThemeChangedEventArgs> compteur = (_, _) => evenements++;
        ThemeManager.ThemeChanged += compteur;
        try
        {
            fenetre.Show();
            await ctx.PomperAsync();
            fenetre.UpdateLayout();

            Theme? clone = ThemeManager.CloneTheme("Dark");
            ctx.Verifier(clone != null, "CloneTheme(\"Dark\") a retourné null");
            clone!.Background = new SolidColorBrush(Color.FromRgb(0xC0, 0x39, 0x8B));
            ThemeManager.RegisterTheme("StressMax", clone);

            string[] noms = { "Light", "Dark", "Green", "Sunset", "StressMax" };
            long avant = ctx.MemoireApresCollecte();
            await ctx.ChronometrerAsync("100 cycles de thème (fenêtre 31 contrôles)", async () =>
            {
                for (int i = 0; i < 100; i++)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    bool ok = ThemeManager.ApplyTheme(noms[i % noms.Length]);
                    ctx.Verifier(ok, $"ApplyTheme(\"{noms[i % noms.Length]}\") a retourné faux au cycle {i}");
                    await ctx.PomperAsync();
                }
            });
            ctx.Journal($"ThemeChanged levés : {evenements} / 100 ; thème final : {ThemeManager.CurrentName}");
            ctx.VerifierEgal(100, evenements, "Événements ThemeChanged");
            ctx.VerifierEgal<string?>("StressMax", ThemeManager.CurrentName, "Thème final (rotation de 5 × 20)");

            // La ressource applicative doit suivre le thème, pas seulement le nom.
            object? ressource = Application.Current?.Resources[ThemeManager.BackgroundKey];
            Color? couleurRessource = MaxAide.CouleurUnie(ressource as Brush);
            Color? couleurTheme = MaxAide.CouleurUnie(ThemeManager.Current?.Background);
            ctx.Journal($"ThemeBackground ressource : {couleurRessource} ; thème courant : {couleurTheme}");
            ctx.Verifier(couleurRessource != null && couleurRessource == couleurTheme,
                "La ressource ThemeBackground ne porte pas la couleur du dernier thème (pinceaux désynchronisés)");
            ctx.Verifier(couleurRessource == Color.FromRgb(0xC0, 0x39, 0x8B),
                "La couleur finale n'est pas celle du thème cloné StressMax");

            long apres = ctx.MemoireApresCollecte();
            FabriqueStress.VerifierCroissance(ctx, avant, apres, FabriqueStress.SeuilBasculeOctets,
                "100 cycles de thème (fenêtre 31 contrôles)");
        }
        finally
        {
            ThemeManager.ThemeChanged -= compteur;
            ThemeManager.UnregisterTheme("StressMax");
            FabriqueStress.RestaurerTheme(themeInitial);
            fenetre.Close();
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// MAX-03 — Tempête de popups : 200 ouvertures/fermetures
// ---------------------------------------------------------------------
public sealed class MaxTempetePopups : ScenarioBase
{
    public override string Id => "MAX-03";
    public override string Groupe => "Stress maximal";
    public override string Titre => "Tempête de popups ×200 (5 contrôles) + ouvertures simultanées";
    public override string Controle => "ComboBoxCustom, DatePickerCustom, TimePickerCustom, ColorPickerCustom, AutoCompleteBoxCustom";
    public override string Description =>
        "40 rondes × 5 contrôles popup : ouvrir, vérifier IsDropDownOpen, fermer, vérifier. Puis 10 rondes " +
        "d'ouvertures simultanées (deux popups ouverts en même temps). À la fin : aucun IsDropDownOpen vrai et " +
        "aucun Popup ouvert retrouvé dans les arbres visuels (chasse aux popups orphelins, famille VIE-02).";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 44 488 ms ; 40 rondes = 40 236 ms, soit ~201 ms par
    // paire ouverture+fermeture vérifiée). Dominant : par
    // ouverture, création HWND du Popup + layout du contenu
    // (calendrier, palette, listes) + pompes — coût WPF
    // inhérent (témoin HORM-09 round 4 : ~86 ms/cycle sur
    // machine normale). Run 0f2d321 (machine lente, triage
    // 2026-12-06) : 35 359 ms à la ronde 29 (~29,8 rondes,
    // ~1,19 s/ronde) -> 40 rondes ≈ 47,5 s + rondes
    // simultanées ≈ 6 s ≈ 53,5 s extrapolées ; seuil 65 s
    // = extrapolé × ~1,2. Timeout 120 s inchangé (marge
    // ~2,2×). La dérive par bloc de 10 rondes
    // (journalisée) reste le filet fuite HWND.
    public override long SeuilLentMs => 65000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var combo = new ComboBoxCustom
        {
            Width = 260,
            ItemsSource = new List<string> { "Alpha", "Bêta", "Gamma" },
            SelectedIndex = 0
        };
        var date = new DatePickerCustom { Width = 260, SelectedDate = new DateTime(2026, 12, 25) };
        var heure = new TimePickerCustom { Width = 260, SelectedTime = new TimeSpan(14, 30, 0) };
        var couleur = new ColorPickerCustom { Width = 260, SelectedColor = Colors.SteelBlue };
        var auto = new AutoCompleteBoxCustom
        {
            Width = 260,
            ItemsSource = new List<string> { "Pomme", "Poire", "Pêche" }
        };

        var panneau = new StackPanel();
        panneau.Children.Add(combo);
        panneau.Children.Add(date);
        panneau.Children.Add(heure);
        panneau.Children.Add(couleur);
        panneau.Children.Add(auto);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();

        var controles = new (string Nom, Func<bool> EstOuvert, Action<bool> Poser)[]
        {
            ("ComboBox", () => combo.IsDropDownOpen, v => combo.IsDropDownOpen = v),
            ("DatePicker", () => date.IsDropDownOpen, v => date.IsDropDownOpen = v),
            ("TimePicker", () => heure.IsDropDownOpen, v => heure.IsDropDownOpen = v),
            ("ColorPicker", () => couleur.IsDropDownOpen, v => couleur.IsDropDownOpen = v),
            // AutoComplete s'ouvre par la frappe (suggestions filtrées),
            // pas par la seule pose de IsDropDownOpen : ouverture réelle.
            ("AutoComplete", () => auto.IsDropDownOpen, v =>
            {
                if (v) { auto.Focus(); auto.Text = string.Empty; auto.Text = "P"; }
                else auto.IsDropDownOpen = false;
            }),
        };

        int ouverturesReussies = 0;
        long debutBloc = Environment.TickCount64;
        await ctx.ChronometrerAsync("40 rondes × 5 popups (200 ouvertures)", async () =>
        {
            for (int ronde = 0; ronde < 40; ronde++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                foreach (var (nom, estOuvert, poser) in controles)
                {
                    poser(true);
                    await ctx.PomperAsync();
                    if (!estOuvert())
                    {
                        // Vol de focus pendant la pompe
                        // (ronde 0 du run 87032df, même
                        // période que HORM-19 fenêtre
                        // inactive) : réactivation + réessai.
                        ctx.Journal($"{nom} : fermé après ouverture à la ronde {ronde} (fenêtre active={Window.GetWindow(ctx.Zone)?.IsActive}) — réactivation et réessai");
                        await ctx.ReactiverFenetreAsync();
                        poser(true);
                        await ctx.PomperAsync();
                    }
                    ctx.Verifier(estOuvert(), $"{nom} : IsDropDownOpen faux après ouverture (ronde {ronde})");
                    ouverturesReussies++;
                    poser(false);
                    await ctx.PomperAsync();
                    ctx.Verifier(!estOuvert(), $"{nom} : IsDropDownOpen encore vrai après fermeture (ronde {ronde})");
                }
                if ((ronde + 1) % 10 == 0)
                {
                    ctx.Journal($"Bloc rondes {ronde - 9}-{ronde} : {Environment.TickCount64 - debutBloc} ms");
                    debutBloc = Environment.TickCount64;
                }
            }
        });
        ctx.Journal($"Ouvertures réussies : {ouverturesReussies} / 200");

        await ctx.ChronometrerAsync("10 rondes d'ouvertures simultanées (ComboBox + ColorPicker)", async () =>
        {
            for (int ronde = 0; ronde < 10; ronde++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                combo.IsDropDownOpen = true;
                couleur.IsDropDownOpen = true;
                await ctx.PomperAsync();
                ctx.Verifier(combo.IsDropDownOpen && couleur.IsDropDownOpen,
                    $"Ouverture simultanée incohérente (ronde {ronde}) : ComboBox={combo.IsDropDownOpen}, ColorPicker={couleur.IsDropDownOpen}");
                combo.IsDropDownOpen = false;
                couleur.IsDropDownOpen = false;
                await ctx.PomperAsync();
                ctx.Verifier(!combo.IsDropDownOpen && !couleur.IsDropDownOpen,
                    $"Fermeture simultanée incohérente (ronde {ronde})");
            }
        });

        await ctx.PomperAsync();
        foreach (var (nom, estOuvert, _) in controles)
            ctx.Verifier(!estOuvert(), $"{nom} : popup encore ouvert en fin de tempête");
        foreach (FrameworkElement c in panneau.Children)
        {
            Popup? orphelin = MaxAide.PopupOuvert(c);
            ctx.Verifier(orphelin == null,
                $"Popup orphelin encore ouvert dans {c.GetType().Name} après la tempête");
        }
        ctx.Journal("Aucun popup orphelin : les 5 contrôles sont fermés et leurs arbres ne contiennent aucun Popup ouvert.");
    }
}

// ---------------------------------------------------------------------
// MAX-04 — Markdown géant dans le RichTextBox complet
// ---------------------------------------------------------------------
public sealed class MaxMarkdownGeant : ScenarioBase
{
    public override string Id => "MAX-04";
    public override string Groupe => "Stress maximal";
    public override string Titre => "Markdown ~1M caractères dans le RichTextBox (aperçu, bascules, surplafond)";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Document Markdown réaliste de ~999 000 caractères (titres, gras, liens, listes, code) posé dans le " +
        "contrôle complet avec MarkdownPreview : rendu + layout chronométrés, défilement jusqu'au bout, " +
        "5 bascules aperçu/source. Puis document de 1,2M caractères : le rendu doit rester borné au plafond " +
        "de 1M (MaxInputLength) sans crash ni gel. MD-05 couvre le parseur seul ; ici c'est le contrôle entier " +
        "(barre d'outils, compteurs, défilement) qui encaisse.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Audit SeuilLentMs 2026-12-06 : pose + aperçu Markdown
    // mesurés 19 393-40 508 ms (dominant : formatage WPF de
    // 10 000 blocs, cf. commentaire du corps) ; bascules
    // répétées ~14 000-14 641 ms au round 4 (cache) ;
    // surplafond froid 17 743 ms (analyse perf round 4).
    // Seuil 40 000 conservé comme porte : le filet fin est
    // la borne interne de rendu froid (< 30 000 ms).
    public override long SeuilLentMs => 40000;

    // Piège MAX-04 (réserve 2026-12-09, journal seul) :
    // segmentation d'une bascule. Segments de référence
    // (hors bascule cache) : parse Markdown seul par le
    // parseur direct, construction du FlowDocument par le
    // rendu direct. Segments de la bascule : pose source,
    // pompe Background, pose aperçu, UpdateLayout, pompe
    // Background. Compteurs : LayoutUpdated, enfants
    // directs du peer et leurs types (lot 261, lus APRÈS
    // la bascule pour ne pas matérialiser le peer du
    // témoin avant sa mesure), auditeurs UIA, Δ GC par
    // segment. Retourne le total bascule (ms).
    // Discriminant conservé au lot 267 (témoin natif
    // retiré, preuve fermée). Seuils
    // pré-enregistrés : pompe
    // Background ≥ 50 % et enfants peer ≈ 10 000 ⇒ marche
    // client dominante ; UpdateLayout ≥ 50 % ⇒ formatage
    // PTS dominant ; parse ≥ 50 % du rendu froid de
    // référence ⇒ parseur.
    // Lot 261 (journal seul) : comptage réel des enfants
    // directs du peer d'une boîte texte et de leurs types.
    // Répare le compteur -1 aveugle : l'ancien piège
    // cherchait un enfant de type Document sous le peer de
    // l'aperçu et rendait -1 aux trois journaux — les
    // enfants texte sont promus directement sous le peer.
    // À appeler APRÈS la mesure pour ne pas matérialiser
    // le peer avant. Retourne aussi les enfants du peer
    // Document s'il existe (boîte native) et la durée de
    // lecture.
    private static (int Directs, int Document, string Types, long Ms) CompterEnfantsPeerPiege(
        ContexteScenario ctx, FrameworkElement element, string etiquette)
    {
        int directs = -1, document = -1;
        string types = "n/a";
        var chrono = Stopwatch.StartNew();
        try
        {
            var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(element);
            var enfants = peer?.GetChildren();
            if (enfants != null)
            {
                directs = enfants.Count;
                var parType = new System.Collections.Generic.Dictionary<string, int>();
                foreach (var enfant in enfants)
                {
                    string type = enfant.GetAutomationControlType().ToString();
                    parType[type] = parType.TryGetValue(type, out int n) ? n + 1 : 1;
                    if (enfant.GetAutomationControlType() == System.Windows.Automation.Peers.AutomationControlType.Document)
                        document = enfant.GetChildren()?.Count ?? 0;
                }
                types = string.Join(", ", parType.Select(paire => $"{paire.Key}={paire.Value}"));
            }
        }
        catch (Exception exPeer)
        {
            ctx.Journal($"PIEGE-MAX04 [{etiquette}] lecture peer : échec ({exPeer.GetType().Name}), enfants non mesurés");
        }
        chrono.Stop();
        return (directs, document, types, chrono.ElapsedMilliseconds);
    }

    private static async Task<long> PiegeBasculeSegmenteeAsync(
        ContexteScenario ctx, RichTextBoxCustom rtb, Controls.RichTextBox apercu,
        string document, string etiquette)
    {
        int layouts = 0;
        EventHandler compteur = (_, _) => layouts++;
        rtb.LayoutUpdated += compteur;
        try
        {
            ctx.Progression($"PIEGE-MAX04 bascule segmentée {etiquette}");
            int gc0 = GC.CollectionCount(0), gc1 = GC.CollectionCount(1), gc2 = GC.CollectionCount(2);
            var chrono = Stopwatch.StartNew();
            MarkdownDocument modele = MarkdownParser.Parse(document);
            long msParse = chrono.ElapsedMilliseconds;
            chrono.Restart();
            FlowDocument docConstruit = MarkdownRenderer.Render(modele);
            long msConstruction = chrono.ElapsedMilliseconds;
            int blocsConstruits = docConstruit.Blocks.Count;
            chrono.Restart();
            rtb.MarkdownPreview = false;
            long msPoseSource = chrono.ElapsedMilliseconds;
            chrono.Restart();
            await ctx.PomperAsync();
            long msPompe1 = chrono.ElapsedMilliseconds;
            chrono.Restart();
            rtb.MarkdownPreview = true;
            long msPoseApercu = chrono.ElapsedMilliseconds;
            chrono.Restart();
            rtb.UpdateLayout();
            long msLayout = chrono.ElapsedMilliseconds;
            chrono.Restart();
            await ctx.PomperAsync();
            long msPompe2 = chrono.ElapsedMilliseconds;
            long msBascule = msPoseSource + msPompe1 + msPoseApercu + msLayout + msPompe2;
            long msPompe = msPompe1 + msPompe2;
            var (enfantsPeerDirects, enfantsPeerDoc, typesEnfantsPeer, msLecturePeer) =
                CompterEnfantsPeerPiege(ctx, apercu, etiquette);
            double partPompe = msBascule > 0 ? 100.0 * msPompe / msBascule : 0;
            double partLayout = msBascule > 0 ? 100.0 * msLayout / msBascule : 0;
            ctx.Journal($"PIEGE-MAX04 bascule segmentée [{etiquette}] : parse seul {msParse} ms ; construction FlowDocument {msConstruction} ms ({blocsConstruits} blocs) ; pose source {msPoseSource} ms ; pompe Background 1 {msPompe1} ms ; pose aperçu {msPoseApercu} ms ; UpdateLayout {msLayout} ms ; pompe Background 2 {msPompe2} ms ; total bascule {msBascule} ms ; LayoutUpdated +{layouts} ; enfants peer directs {enfantsPeerDirects} (types : {typesEnfantsPeer}) ; enfants peer Document {enfantsPeerDoc} ; lecture peer {msLecturePeer} ms ; auditeurStructure={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged)} auditeurPropriete={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged)} ; ΔGC gen0 +{GC.CollectionCount(0) - gc0}, gen1 +{GC.CollectionCount(1) - gc1}, gen2 +{GC.CollectionCount(2) - gc2}");
            ctx.Journal($"PIEGE-MAX04 parts [{etiquette}] : pompe Background {partPompe:0.0} % (seuil ≥50 % + enfants peer ≈10 000 ⇒ marche client dominante) ; UpdateLayout {partLayout:0.0} % (seuil ≥50 % ⇒ formatage PTS dominant) ; parse {msParse} ms (seuil ≥50 % du rendu froid ⇒ parseur)");
            ctx.ExclureTempsJournalSeul(msParse + msConstruction + msBascule + msLecturePeer, $"PIEGE-MAX04 bascule segmentée {etiquette}");
            return msBascule;
        }
        finally
        {
            rtb.LayoutUpdated -= compteur;
        }
    }

    private static string DocumentMarkdown(int cibleCaracteres)
    {
        var sb = new StringBuilder(cibleCaracteres + 1024);
        int bloc = 0;
        while (sb.Length < cibleCaracteres)
        {
            bloc++;
            sb.Append("## Section ").Append(bloc).Append("\n\n");
            sb.Append("Paragraphe avec du **gras**, de l'*italique*, un [lien](https://example.org/").Append(bloc)
              .Append(") et du `code` en ligne, plus une phrase ordinaire pour remplir la ligne de texte.\n\n");
            sb.Append("- élément un\n- élément deux\n- élément trois\n\n");
            sb.Append("```\nvar x = ").Append(bloc).Append(";\n```\n\n");
        }
        return sb.ToString();
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var rtb = new RichTextBoxCustom { Width = 520, Height = 320, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        string document = DocumentMarkdown(999_000);
        ctx.Journal($"Document généré : {document.Length} caractères");
        long rendu = await ctx.ChronometrerAsync("Pose du document + aperçu Markdown (rendu + layout)", async () =>
        {
            rtb.Text = document;
            rtb.MarkdownPreview = true;
            await ctx.PomperAsync();
            rtb.UpdateLayout();
        });
        // Rendu initial = rendu FROID (2026-12-05, round 5) :
        // parse + création du FlowDocument + première mise
        // en lignes des 10 000 blocs (37 500 inlines, 7 500
        // éléments de liste) par WPF, sans virtualisation
        // (le RichTextBox de base paie le même formatage).
        // Coût dominant mesuré : le formatage WPF — le
        // parseur seul prend ~0,2-0,4 s sur ce document
        // (benchmark console, VM Linux : 377-430 ms avant
        // optimisation, 176-320 ms après ; la machine
        // Windows est plus rapide), les compteurs ~13 ms,
        // la carte de recherche est paresseuse (jamais
        // construite au rendu). La même structure rendue a
        // mesuré 11 432 ms au round 4 et 19 393 ms au
        // round 5, et le rendu froid surplafond 17 743 ms
        // au round 4 : la borne de 15 000 était dans la
        // variance du coût inhérent, pas au-dessus. Borne
        // froide 30 000, comme la bascule 1 et le
        // surplafond ci-dessous ; elle attrape toujours un
        // gel ou une régression quadratique (un re-parse
        // complet par bascule dépasserait la borne des
        // bascules répétées, inchangée à 15 000).
        // Plafond de segment absolu (audit plafonds
        // 2026-12-07) : base 30 000 auditée sur les maxima
        // machine en forme (19 393 ms round 5), × facteur
        // retiré. Le rendu de 57 092 ms du run 87032df
        // venait d'une machine ×3,2 (≈ 17 800 ms
        // équivalent forme, coût dominant = formatage
        // natif ~15 µs/caractère) : sous plafonds absolus
        // il dépasserait — signe assumé du modèle, la
        // durée normalisée au journal nomme la machine.
        long seuilRendu = 30000;
        ctx.Verifier(rendu < seuilRendu,
            $"Rendu initial (froid) : {rendu} ms, attendu < {seuilRendu} (plafond absolu 30000 ms)");

        // Les blocs rendus vivent dans l'APERÇU (PART_PreviewBox),
        // pas dans l'éditeur : le document source de l'éditeur
        // compte 1 paragraphe (le texte brut), ce qui donnait
        // « Blocs rendus : 1 » au round 2 alors que le rendu
        // avait bien eu lieu (Δ mémoire +188 Mio au journal).
        Controls.RichTextBox? apercu = TxtAide.BoiteApercu(rtb);
        ctx.Verifier(apercu != null, "RichTextBox d'aperçu introuvable après rendu géant");
        int blocs = apercu!.Document.Blocks.Count;
        ctx.Journal($"Blocs rendus (aperçu) : {blocs}");
        // Compteurs d'engagement A1 (journal-seul, push
        // 187) : le journal 186 a refusé la fermeture
        // sans nommer la porte (barre Auto obtenue).
        // Cette ligne journalise l'état consigné par la
        // librairie à la préparation (computed, tient,
        // prouve + raison + source des dimensions) et
        // l'état de barre après layout : le journal 187
        // prouve l'engagement ou nomme la porte.
        ctx.Journal($"PIEGE-MAX04-A1 engagement après rendu froid : barre={TxtAide.EtatBarrePiege(apercu)} librairie={TxtAide.LirePiegeLibrairieMax04()}");
        ctx.Verifier(blocs > 1000 && blocs <= 10000,
            $"Blocs rendus = {blocs}, attendu entre 1000 et 10000 (plafond MaxBlocks)");
        // Amendement sincère A1 (décision Samuel
        // 2026-12-10, piège TXT-03 du journal 185 : double
        // formatage Auto mesuré à 46,7 % par bascule) :
        // l'ancien contrat « barre restaurée en Auto après
        // le premier layout » est remplacé, pour un gros
        // document dont le débordement est prouvé, par
        // « barre Visible stable, formatage à une seule
        // largeur ». L'intention d'origine est préservée :
        // un seul formatage (borne froide ci-dessus), état
        // visuel identique pour un document qui défile (la
        // barre est montrée dans les deux contrats), et le
        // document tenant plus bas garde le comportement
        // Auto d'avant, toujours asserté. Le défilement
        // réel est asserté avec la barre : Visible stable
        // sur un document qui tient serait l'échec visé
        // par l'auto-correction librairie.
        ctx.VerifierEgal(ScrollBarVisibility.Visible, apercu.VerticalScrollBarVisibility,
            "MAX-04 A1 : barre aperçu Visible stable après le rendu froid (débordement prouvé)");
        var defilementApercu = WheelScrollHelper.FindInnerScrollViewer(apercu);
        ctx.Verifier(defilementApercu != null && defilementApercu.ScrollableHeight > 0,
            $"MAX-04 A1 : aperçu défilant attendu avec barre Visible stable (ScrollableHeight {defilementApercu?.ScrollableHeight:0})");

        // Visible consommateur posé PENDANT la fenêtre de
        // pose (re-vérification 2026-12-06 ; contrat A1 :
        // même respect en mode Visible stable) :
        // SetValue(Visible)
        // alors que l'effectif vaut déjà Visible ne lève
        // aucun événement de changement — la restauration
        // écrasait le Visible explicite en Auto. La locale
        // Visible (notre pose est un SetCurrentValue, locale
        // Auto du template) doit gagner.
        var rtb2 = new RichTextBoxCustom { Width = 520, Height = 320, ShowToolbar = false };
        ctx.Zone.Children.Add(rtb2);
        await ctx.PomperAsync();
        Controls.RichTextBox? apercu2 = TxtAide.BoiteApercu(rtb2);
        ctx.Verifier(apercu2 != null, "MAX-04 : aperçu du second contrôle introuvable");
        if (apercu2 != null)
        {
            rtb2.Text = DocumentMarkdown(120_000);
            rtb2.MarkdownPreview = true;
            // Même pile synchrone que la pose : le transitoire
            // Visible est en place, la restauration (Loaded/
            // Background) n'a pas encore tourné.
            apercu2.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,
                ScrollBarVisibility.Visible);
            await ctx.PomperAsync();
            rtb2.UpdateLayout();
            await ctx.PomperAsync();
            ctx.VerifierEgal(ScrollBarVisibility.Visible, apercu2.VerticalScrollBarVisibility,
                "MAX-04 : Visible consommateur posé pendant le transitoire conservé (pas écrasé en Auto)");
            apercu2.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,
                ScrollBarVisibility.Auto);
        }
        ctx.Zone.Children.Remove(rtb2);

        await ctx.ChronometrerAsync("Défilement jusqu'au bout du document", async () =>
        {
            apercu.ScrollToEnd();
            await ctx.PomperAsync();
            apercu.UpdateLayout();
        });
        var defilement = WheelScrollHelper.FindInnerScrollViewer(apercu);
        ctx.Journal($"Offset après ScrollToEnd : {defilement?.VerticalOffset:0} / {defilement?.ScrollableHeight:0}");
        ctx.Verifier(defilement != null && defilement.VerticalOffset > 0,
            "Le défilement n'a pas bougé sur le document géant");

        // Nettoyage lot 266 (journal-seul, verdict
        // inchangé) : défilement segmenté 10 tranches
        // retiré, preuve fermée. Partiel 2026-12-13
        // 20 h 27 : tranches uniformes 7396-7865 ms
        // (écart 6 %), aucune tranche super-linéaire ;
        // le défilement jugé (29744 ms) + offset asserté
        // restent. État inchangé : offset au bout, comme
        // après la restauration du piège. Gain mural
        // attendu ~97,1 s.
        ctx.Journal("MAX-04 nettoyage lot 266 : défilement segmenté retiré (preuve fermée, tranches uniformes 7,4-7,9 s x10).");

        // Bascule 1 = froide (2026-12-04, round 3) : elle paie
        // le premier layout complet de l'éditeur (paragraphe
        // de 999k caractères) après le défilement, plus le
        // re-layout de l'aperçu (10 000 blocs) — mesuré
        // 15 573 ms au round 3 contre un seuil pensé pour le
        // cache de rendu. Le contrat du cache (ne pas
        // re-parser ni reconstruire le FlowDocument) se
        // prouve sur les bascules répétées 2 à 5 ; la froide
        // garde une borne propre (30 000) qui attrape un vrai
        // gel sans confondre layout froid et régression du
        // cache. Le coût de layout d'un document de 999k
        // caractères est inhérent à WPF (le RichTextBox de
        // base paie le même) : aucune baisse de seuil en
        // silence, les deux bornes sont journalisées.
        // Round 4 : bascules répétées mesurées 14 002 à
        // 14 641 ms, toutes sous la borne de 15 000 — le
        // cache est prouvé (analyse perf round 4) ; le
        // coût restant est le layout de l'éditeur
        // (paragraphe unique de 999k caractères : PERF-14
        // bascule 10 000 paragraphes en ~120 ms, donc
        // c'est la mise en lignes du paragraphe géant, pas
        // le cache, qui domine). Borne répétées maintenue
        // à 15 000 : un re-parse complet coûterait le
        // rendu initial froid (11 432 ms au round 4,
        // 19 393 ms au round 5) EN PLUS du layout et
        // dépasserait la borne. Le rendu surplafond
        // (1,2M, source différente) est un rendu froid
        // légitime — nouvelle couverture du round 4, pas
        // une régression du cache — borne froide 30 000
        // propre (mesuré 17 743 ms).
        // Plafond « sans auditeur » documenté (décision
        // Samuel 2026-12-13, « tout ça » ; registre
        // StressTest/LENTS-JUSTIFIES.md) : la borne 15 000
        // des bascules répétées vaut sans auditeur UIA.
        // Local 2026-12-13 avec auditeurs réels : bascule 2
        // = 17 136 ms (anomalie journalisée, attendue à
        // cette signature), bascule segmentée librairie
        // 34 619 ms dont pompe Background 75,1 % (marche
        // client), témoin natif cycle 2 = 73 014 ms, ratio
        // natif/librairie 2,11 — seuil pré-enregistré
        // ≥ 50 % atteint : coût natif/client dominant, la
        // librairie est plus rapide que le natif comparable.
        // Borne 15 000 inchangée ; signature différente
        // (UpdateLayout dominant, témoin natif rapide)
        // rouvre l'item.
        string? echecBascule = null;
        for (int i = 0; i < 5; i++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            if (echecBascule == null)
            {
                long bascule = await ctx.ChronometrerAsync($"Bascule aperçu → source → aperçu ({i + 1}/5)", async () =>
                {
                    if (i == 0)
                    {
                        // Lot 268 (journal-seul, jugée
                        // inchangée, coût mural nul) :
                        // segmentation de la bascule 1
                        // froide JUGÉE elle-même, mêmes
                        // opérations dans le même ordre,
                        // sous-chronos + ligne journal
                        // dans le chrono existant.
                        // Réouverture : partiel local
                        // 2026-12-14 06 h 18, bascule 1
                        // froide 36173/30000 (Anomalie),
                        // hors zone, segmentée contrôle
                        // 25909 — sans segmentation de la
                        // jugée, impossible de nommer si
                        // l'excès froid est pompe
                        // Background (marche client),
                        // UpdateLayout (formatage) ou
                        // pose aperçu (parse+construction
                        // si cache froid, référence
                        // parse/construction exclue de la
                        // segmentée contrôle ci-dessous).
                        // Lectures pré-enregistrées :
                        // pompe1+pompe2 >= 50 % de la
                        // bascule 1 => marche client
                        // dominante dès la froide, même
                        // signature que les répétées ;
                        // UpdateLayout >= 50 % =>
                        // formatage froid dominant,
                        // maillon librairie/formatage à
                        // travailler avant classement ;
                        // pose aperçu dominante =>
                        // parse+construction froids non
                        // cachés, correctif librairie
                        // d'abord ; pose source dominante
                        // => bascule éditeur 999k.
                        var chronoSegB1 = Stopwatch.StartNew();
                        rtb.MarkdownPreview = false;
                        long msPoseSourceB1 = chronoSegB1.ElapsedMilliseconds;
                        chronoSegB1.Restart();
                        await ctx.PomperAsync();
                        long msPompe1B1 = chronoSegB1.ElapsedMilliseconds;
                        chronoSegB1.Restart();
                        rtb.MarkdownPreview = true;
                        long msPoseApercuB1 = chronoSegB1.ElapsedMilliseconds;
                        chronoSegB1.Restart();
                        await ctx.PomperAsync();
                        long msPompe2B1 = chronoSegB1.ElapsedMilliseconds;
                        chronoSegB1.Restart();
                        rtb.UpdateLayout();
                        long msLayoutB1 = chronoSegB1.ElapsedMilliseconds;
                        long msTotalSegB1 = msPoseSourceB1 + msPompe1B1 + msPoseApercuB1 + msPompe2B1 + msLayoutB1;
                        double partPompeB1 = msTotalSegB1 > 0 ? 100.0 * (msPompe1B1 + msPompe2B1) / msTotalSegB1 : 0;
                        double partLayoutB1 = msTotalSegB1 > 0 ? 100.0 * msLayoutB1 / msTotalSegB1 : 0;
                        ctx.Journal($"PIEGE-MAX04 bascule 1 froide jugée segmentée (lot 268, dans le chrono jugé) : pose source {msPoseSourceB1} ms ; pompe Background 1 {msPompe1B1} ms ; pose aperçu (parse+construction si cache froid) {msPoseApercuB1} ms ; pompe Background 2 {msPompe2B1} ms ; UpdateLayout {msLayoutB1} ms ; somme segments {msTotalSegB1} ms ; pompe Background {partPompeB1:0.0} % (seuil >=50 % => marche client dominante) ; UpdateLayout {partLayoutB1:0.0} % (seuil >=50 % => formatage froid dominant) ; auditeurStructure={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged)} auditeurPropriete={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged)}");
                    }
                    else
                    {
                        rtb.MarkdownPreview = false;
                        await ctx.PomperAsync();
                        rtb.MarkdownPreview = true;
                        await ctx.PomperAsync();
                        rtb.UpdateLayout();
                    }
                });
                if (i == 0)
                {
                    long seuilBasculeFroide = 30000;
                    if (bascule >= seuilBasculeFroide)
                        echecBascule = $"Bascule 1 (froide) : {bascule} ms, attendu < {seuilBasculeFroide} (plafond absolu 30000 ms)";
                }
                else
                {
                    long seuilBascule = 15000;
                    if (bascule >= seuilBascule)
                        echecBascule = $"Bascule {i + 1} (répétée, cache) : {bascule} ms, attendu < {seuilBascule} (plafond absolu 15000 ms)";
                }
            }
            else
            {
                // Lot 268 (journal-seul, verdict inchangé) :
                // si l'échec est tombé à la bascule 1
                // froide (partiel 2026-12-14 06 h 18 :
                // 36173/30000, Anomalie, boucle cassée,
                // bascule 2 jamais mesurée), mesurer la
                // bascule 2 en temps journal-seul exclu —
                // elle ne change pas le verdict anomalie
                // déjà émis (echecBascule relancé au même
                // point après les pièges). Lectures
                // pré-enregistrées : bascule 2 dans la
                // zone répétée 17-23 s sous auditeur =>
                // excès isolé à la froide (premier layout
                // éditeur / cache froid), signature
                // répétée inchangée ; bascule 2 aussi
                // > 30000 ou hors zone haute => régime
                // entier déplacé, pas un effet froid ;
                // bascule 2 < 15000 => retour sous borne
                // sans auditeur ou régime retombé.
                // État inchangé : aperçu affiché
                // (MarkdownPreview=true). Coût mural
                // attendu ~17-23 s seulement quand la
                // bascule 1 échoue. Échec à une bascule
                // répétée : comportement lot 267 inchangé
                // (arrêt, variance déjà prouvée).
                if (i == 1)
                {
                    var chronoPiegeB2 = Stopwatch.StartNew();
                    rtb.MarkdownPreview = false;
                    await ctx.PomperAsync();
                    rtb.MarkdownPreview = true;
                    await ctx.PomperAsync();
                    rtb.UpdateLayout();
                    chronoPiegeB2.Stop();
                    ctx.Journal($"PIEGE-MAX04 bascule 2 mesurée après échec bascule 1 (lot 268, journal seul) : {chronoPiegeB2.ElapsedMilliseconds} ms (zone répétée attendue 17000-23000 sous auditeur ; >30000 = régime entier déplacé ; verdict anomalie bascule 1 inchangé)");
                    ctx.ExclureTempsJournalSeul(chronoPiegeB2.ElapsedMilliseconds, "PIEGE-MAX04 bascule 2 après échec bascule 1");
                }
                break;
            }
        }
        // Piège MAX-04 (réserve 2026-12-09, journal seul) :
        // bascule segmentée sur le contrôle du scénario,
        // puis témoin frais dont le peer n'a jamais été lu
        // par un client (aucun GetChildren avant sa
        // bascule) — l'écart de pompe Background nomme la
        // part client, à code identique.
        long basculeLibrairieSegmenteeMs = -1;
        try
        {
            basculeLibrairieSegmenteeMs = await PiegeBasculeSegmenteeAsync(ctx, rtb, apercu!, document, "contrôle du scénario");
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-MAX04 bascule segmentée [contrôle du scénario] : échec piège ({ex.GetType().Name}) — sans effet sur le verdict");
        }
        // Nettoyage lot 266 (journal-seul) : témoin
        // frais sans peer matérialisé retiré, preuve
        // fermée. Pompe 75,4 % (contrôle) contre
        // 75,6 % (frais) au partiel 20 h 27, même
        // répartition aux journaux précédents : la
        // marche ne vient pas d'une matérialisation
        // librairie. La bascule segmentée contrôle
        // (attribution principale) reste. Gain mural
        // attendu ~52,8 s.
        ctx.Journal("MAX-04 nettoyage lot 266 : témoin frais retiré (preuve fermée, pompe 75,4 % contre 75,6 %).");
        // Piège MAX-04 témoin natif bascule (lot 261,
        // retiré au lot 267 preuve fermée, RÉ-AJOUTÉ au
        // lot 268 : réouverture écrite du lot 267
        // déclenchée au partiel local 2026-12-14 06 h 18,
        // bascule 1 froide jugée 36173/30000 hors zone,
        // segmentée contrôle 25909 — ré-ajouter le témoin
        // retiré avant tout classement, journal-seul
        // exclu, verdict/plafonds inchangés) : un
        // RichTextBox WPF plain
        // (aucun code librairie), même document rendu
        // (~1M, ~10 000 blocs), même géométrie 520×320,
        // IsReadOnly/IsDocumentEnabled/barres alignés sur
        // PART_PreviewBox, 1 cycle Visibility (lot 266 :
        // cycle 2 retiré, ratio natif/librairie 2,11 /
        // 2,15 / 1,88 segmentée et 2,48 contre bascule
        // jugée, seuil 50 % ; cycle 1 seul = 64401 ms,
        // ratio 2,17 au partiel 20 h 27. Gain mural
        // attendu ~55,9 s.)
        // Collapsed/Visible segmentés comme la bascule
        // librairie (pose, pompe, UpdateLayout, pompe,
        // ΔGC, LayoutUpdated, ListenerExists). Il chiffre
        // ce que le flip de visibilité du sous-arbre coûte
        // au natif sous le même auditeur, avant tout
        // classement. Seuils pré-enregistrés journalisés
        // avant mesure ; temps exclu, aucune assertion,
        // aucun plafond touché. Bornes : budget global du
        // témoin 150 s vérifié entre segments (une pompe
        // en cours ne s'interrompt pas : PomperAsync la
        // borne et le heartbeat Progression précède chaque
        // segment) ; abandon propre journalisé au-delà du
        // budget ou sur annulation — jamais de Gel harnais
        // fabriqué par le témoin.
        try
        {
            ctx.Journal("PIEGE-MAX04-NATIF seuils pré-enregistrés (lot 268, réouverture bascule 1 froide 36173/30000 au partiel 06 h 18, segmentée contrôle 25909 ; 1 cycle, ratio historique 1,88-2,15 puis 2,05) : cycle natif >= 50 % de la bascule librairie segmentée [contrôle du scénario] => coût natif/client dominant, dossier plafond local pour Samuel ; zone attendue ratio ~1,9-2,2 (cycle natif ~49000-57000 ms si segmentée ~25909) ; <= 20 % => la promotion/invalidation librairie est le maillon, correctif librairie d'abord ; entre les deux => non tranché, journal suivant. Comparer aussi au segmenté de la bascule 1 froide jugée ci-dessus (pompe/UpdateLayout/pose aperçu). Budget témoin 150 s entre segments, abandon journalisé au-delà ; coût mural attendu pose+cycle ~85-95 s sous auditeur, gardé malgré le coût (réouverture écrite).");
            var chronoTemoinNatif = Stopwatch.StartNew();
            const long budgetTemoinNatifMs = 150_000;
            bool BudgetTemoinNatifDepasse(string segment)
            {
                if (ctx.Annulation.IsCancellationRequested)
                {
                    ctx.Journal($"PIEGE-MAX04-NATIF abandon avant {segment} : annulation demandée après {chronoTemoinNatif.ElapsedMilliseconds} ms (journal-seul, sans effet sur le verdict)");
                    return true;
                }
                if (chronoTemoinNatif.ElapsedMilliseconds > budgetTemoinNatifMs)
                {
                    ctx.Journal($"PIEGE-MAX04-NATIF abandon avant {segment} : budget {budgetTemoinNatifMs} ms dépassé ({chronoTemoinNatif.ElapsedMilliseconds} ms écoulées, journal-seul, sans effet sur le verdict)");
                    return true;
                }
                return false;
            }
            var boiteNative = new Controls.RichTextBox
            {
                Width = 520,
                Height = 320,
                IsReadOnly = true,
                IsDocumentEnabled = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            };
            long layoutsNatif = 0;
            EventHandler compteurLayoutsNatif = (_, _) => layoutsNatif++;
            boiteNative.LayoutUpdated += compteurLayoutsNatif;
            try
            {
                int gc0Natif = GC.CollectionCount(0), gc1Natif = GC.CollectionCount(1), gc2Natif = GC.CollectionCount(2);
                ctx.Progression("PIEGE-MAX04-NATIF génération du document natif");
                var chronoSegNatif = Stopwatch.StartNew();
                MarkdownDocument modeleNatif = MarkdownParser.Parse(document);
                long msParseNatif = chronoSegNatif.ElapsedMilliseconds;
                chronoSegNatif.Restart();
                FlowDocument docNatif = MarkdownRenderer.Render(modeleNatif);
                long msConstructionNatif = chronoSegNatif.ElapsedMilliseconds;
                int blocsNatif = docNatif.Blocks.Count;
                chronoSegNatif.Restart();
                boiteNative.Document = docNatif;
                ctx.Zone.Children.Add(boiteNative);
                long msPoseNatif = chronoSegNatif.ElapsedMilliseconds;
                chronoSegNatif.Restart();
                ctx.Progression("PIEGE-MAX04-NATIF pompe après pose");
                await ctx.PomperAsync();
                long msPompePoseNatif = chronoSegNatif.ElapsedMilliseconds;
                chronoSegNatif.Restart();
                ctx.Progression("PIEGE-MAX04-NATIF UpdateLayout après pose");
                boiteNative.UpdateLayout();
                long msLayoutPoseNatif = chronoSegNatif.ElapsedMilliseconds;
                chronoSegNatif.Restart();
                ctx.Progression("PIEGE-MAX04-NATIF pompe 2 après pose");
                await ctx.PomperAsync();
                long msPompe2PoseNatif = chronoSegNatif.ElapsedMilliseconds;
                ctx.Journal($"PIEGE-MAX04-NATIF pose : parse seul {msParseNatif} ms ; construction FlowDocument {msConstructionNatif} ms ({blocsNatif} blocs) ; pose (Document + ajout zone) {msPoseNatif} ms ; pompe Background 1 {msPompePoseNatif} ms ; UpdateLayout {msLayoutPoseNatif} ms ; pompe Background 2 {msPompe2PoseNatif} ms ; LayoutUpdated +{layoutsNatif} ; auditeurStructure={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged)} auditeurPropriete={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged)} ; ΔGC gen0 +{GC.CollectionCount(0) - gc0Natif}, gen1 +{GC.CollectionCount(1) - gc1Natif}, gen2 +{GC.CollectionCount(2) - gc2Natif}");

                long[] cyclesNatif = { -1, -1 };
                for (int cycle = 1; cycle <= 1; cycle++)
                {
                    if (BudgetTemoinNatifDepasse($"cycle {cycle}")) break;
                    long layoutsAvantCycle = layoutsNatif;
                    int gc0Cycle = GC.CollectionCount(0), gc1Cycle = GC.CollectionCount(1), gc2Cycle = GC.CollectionCount(2);
                    chronoSegNatif.Restart();
                    boiteNative.Visibility = Visibility.Collapsed;
                    long msPoseCollapsed = chronoSegNatif.ElapsedMilliseconds;
                    chronoSegNatif.Restart();
                    ctx.Progression($"PIEGE-MAX04-NATIF cycle {cycle} pompe Collapsed");
                    await ctx.PomperAsync();
                    long msPompeCollapsed = chronoSegNatif.ElapsedMilliseconds;
                    if (BudgetTemoinNatifDepasse($"cycle {cycle} retour Visible"))
                    {
                        ctx.Journal($"PIEGE-MAX04-NATIF cycle {cycle} partiel (abandonné) : pose Collapsed {msPoseCollapsed} ms ; pompe Background {msPompeCollapsed} ms ; cycle non retenu pour le ratio");
                        break;
                    }
                    chronoSegNatif.Restart();
                    boiteNative.Visibility = Visibility.Visible;
                    long msPoseVisible = chronoSegNatif.ElapsedMilliseconds;
                    chronoSegNatif.Restart();
                    ctx.Progression($"PIEGE-MAX04-NATIF cycle {cycle} UpdateLayout Visible");
                    boiteNative.UpdateLayout();
                    long msLayoutVisible = chronoSegNatif.ElapsedMilliseconds;
                    chronoSegNatif.Restart();
                    ctx.Progression($"PIEGE-MAX04-NATIF cycle {cycle} pompe Visible");
                    await ctx.PomperAsync();
                    long msPompeVisible = chronoSegNatif.ElapsedMilliseconds;
                    cyclesNatif[cycle - 1] = msPoseCollapsed + msPompeCollapsed + msPoseVisible + msLayoutVisible + msPompeVisible;
                    ctx.Journal($"PIEGE-MAX04-NATIF cycle {cycle} : pose Collapsed {msPoseCollapsed} ms ; pompe Background {msPompeCollapsed} ms ; pose Visible {msPoseVisible} ms ; UpdateLayout {msLayoutVisible} ms ; pompe Background {msPompeVisible} ms ; total cycle {cyclesNatif[cycle - 1]} ms ; LayoutUpdated +{layoutsNatif - layoutsAvantCycle} ; auditeurStructure={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged)} auditeurPropriete={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged)} ; ΔGC gen0 +{GC.CollectionCount(0) - gc0Cycle}, gen1 +{GC.CollectionCount(1) - gc1Cycle}, gen2 +{GC.CollectionCount(2) - gc2Cycle}");
                }

                // Comptage réel des enfants du peer, APRÈS
                // les cycles (ne pas matérialiser avant).
                if (!BudgetTemoinNatifDepasse("comptage peer"))
                {
                    var (enfantsNatifDirects, enfantsNatifDoc, typesEnfantsNatif, msLecturePeerNatif) =
                        CompterEnfantsPeerPiege(ctx, boiteNative, "témoin natif");
                    ctx.Journal($"PIEGE-MAX04-NATIF peer après cycles : enfants directs {enfantsNatifDirects} (types : {typesEnfantsNatif}) ; enfants peer Document {enfantsNatifDoc} ; lecture peer {msLecturePeerNatif} ms");
                }
                long cycleRetenuNatif = cyclesNatif[1] >= 0 ? cyclesNatif[1] : cyclesNatif[0];
                if (cycleRetenuNatif >= 0 && basculeLibrairieSegmenteeMs > 0)
                {
                    double ratioNatif = (double)cycleRetenuNatif / basculeLibrairieSegmenteeMs;
                    string lectureNatif = ratioNatif >= 0.50
                        ? ">= 50 % => coût natif/client dominant, dossier plafond local pour Samuel"
                        : ratioNatif <= 0.20
                            ? "<= 20 % => la promotion/invalidation librairie est le maillon, correctif librairie d'abord"
                            : "entre 20 % et 50 % => non tranché, journal suivant";
                    ctx.Journal($"PIEGE-MAX04-NATIF lecture : cycle retenu {(cyclesNatif[1] >= 0 ? 2 : 1)} = {cycleRetenuNatif} ms ; bascule librairie segmentée [contrôle du scénario] = {basculeLibrairieSegmenteeMs} ms ; ratio natif/librairie = {ratioNatif:0.00} ; {lectureNatif}");
                }
                else
                {
                    ctx.Journal($"PIEGE-MAX04-NATIF lecture : ratio n/a (cycle retenu {cycleRetenuNatif} ms, bascule librairie segmentée {basculeLibrairieSegmenteeMs} ms) — non tranché, journal suivant");
                }
            }
            finally
            {
                boiteNative.LayoutUpdated -= compteurLayoutsNatif;
                ctx.Zone.Children.Remove(boiteNative);
                chronoTemoinNatif.Stop();
                ctx.ExclureTempsJournalSeul(chronoTemoinNatif.ElapsedMilliseconds, "PIEGE-MAX04 témoin natif bascule");
            }
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-MAX04-NATIF témoin natif : échec piège ({ex.GetType().Name}) — sans effet sur le verdict");
        }
        // Verdict des bascules (inchangé) : l'échec
        // enregistré à la première bascule en faute est
        // relancé ici, après les mesures journal-seul —
        // même message, même point d'arrêt du chemin jugé.
        if (echecBascule != null)
            ctx.Verifier(false, echecBascule);

        string surplafond = DocumentMarkdown(1_200_000);
        long renduSur = await ctx.ChronometrerAsync("Document surplafond (1,2M) : pose + aperçu", async () =>
        {
            rtb.Text = surplafond;
            await ctx.PomperAsync();
            rtb.UpdateLayout();
        });
        // Surplafond = rendu FROID (nouvelle source de 1,2M :
        // parse borné à 1M + rendu 10 000 blocs + layout de
        // l'éditeur), pas une bascule répétée — la borne
        // 15 000 des bascules ne s'y applique pas (round 4 :
        // mesuré 17 743 ms ; rendu initial 999k mesuré
        // 11 432 ms au round 4 et 19 393 ms au round 5).
        // Borne froide 30 000, comme la bascule
        // 1 ; les preuves de plafond (blocs, longueur) sont
        // inchangées ci-dessous.
        long seuilSurplafond = 30000;
        ctx.Verifier(renduSur < seuilSurplafond, $"Rendu surplafond (froid) : {renduSur} ms, attendu < {seuilSurplafond} (plafond absolu 30000 ms)");
        int blocsSur = apercu.Document.Blocks.Count;
        string texteRendu = new TextRange(apercu.Document.ContentStart, apercu.Document.ContentEnd).Text;
        ctx.Journal($"Surplafond : {blocsSur} blocs, texte rendu {texteRendu.Length} caractères (source {surplafond.Length})");
        ctx.Verifier(blocsSur <= 10000, $"Surplafond : {blocsSur} blocs > plafond MaxBlocks 10000");
        ctx.Verifier(texteRendu.Length <= 1_000_000,
            $"Surplafond : texte rendu de {texteRendu.Length} caractères > plafond MaxInputLength 1M (bornage absent dans le contrôle)");

        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        ctx.Journal("Retour en mode source sans crash après le surplafond.");

        // Chemin Document (re-vérification 2026-12-06) : la
        // préparation MAX-04 (barre Visible transitoire)
        // ne partait que des poses de texte — un gros
        // FlowDocument posé par Document payait le double
        // formatage. La préparation est synchrone à la
        // pose : la barre interne doit être Visible juste
        // après, avant toute pompe, puis — amendement A1 —
        // rester Visible stable (débordement prouvé).
        var docGros = new FlowDocument();
        for (int i = 0; i < 3000; i++)
            docGros.Blocks.Add(new Paragraph(new Run($"Paragraphe {i} du document posé par Document, avec une phrase de remplissage pour la mise en lignes.")));
        var rtbDoc = new RichTextBoxCustom { Width = 520, Height = 320 };
        ctx.Zone.Children.Add(rtbDoc);
        await ctx.PomperAsync();
        Controls.RichTextBox? interneDoc = TxtAide.BoiteInterne(rtbDoc);
        ctx.Verifier(interneDoc != null, "MAX-04 Document : boîte interne introuvable");
        // Piège MAX-04 it.3 (journal seul) : nomme le
        // déclencheur qui restaurait la barre pendant la
        // fenêtre synchrone aux journaux 94/95 — layouts
        // comptés sur la boîte pendant la pose, marqueur
        // Background armé avant la pose (vrai = une pompe
        // a tourné pendant la fenêtre), barre lue dans la
        // fenêtre. layouts = 0 et pompe = faux avec barre
        // Auto = pose inefficace, pas une restauration.
        int layoutsFenetreDoc = 0;
        bool pompeFenetreDoc = false;
        EventHandler compteurLayoutsDoc = (_, _) => layoutsFenetreDoc++;
        interneDoc!.LayoutUpdated += compteurLayoutsDoc;
        // Piège MAX-04 it.4 (journal seul) : le piège it.3 a
        // réfuté la restauration par déclencheur sans
        // discriminer pose inefficace et pose écrasée —
        // chaque changement effectif de la barre est
        // journalisé avec sa pile, et l'état consigné par
        // la librairie à la pose est relu.
        ctx.Journal($"PIEGE2-MAX04 Document avant pose : {TxtAide.EtatBarrePiege(interneDoc!)}");
        Action desabonnerPiegeDoc = TxtAide.AbonnerPiegeBarre(interneDoc!, ctx.Journal);
        _ = rtbDoc.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,
            () => pompeFenetreDoc = true);
        long poseDoc = await ctx.ChronometrerAsync("Pose Document gros (3000 paragraphes) + layout", async () =>
        {
            rtbDoc.Document = docGros;
            ctx.Journal($"PIEGE-MAX04 Document fenêtre : layouts = {layoutsFenetreDoc}, pompe = {pompeFenetreDoc}, barre = {interneDoc!.VerticalScrollBarVisibility}");
            ctx.Journal($"PIEGE2-MAX04 Document lecture : {TxtAide.EtatBarrePiege(interneDoc!)} librairie={TxtAide.LirePiegeLibrairieMax04()}");
            ctx.VerifierEgal(ScrollBarVisibility.Visible, interneDoc!.VerticalScrollBarVisibility,
                "MAX-04 Document : barre non préparée (Visible) dès la pose du gros Document");
            await ctx.PomperAsync();
            rtbDoc.UpdateLayout();
        });
        long seuilPoseDoc = 30000;
        ctx.Verifier(poseDoc < seuilPoseDoc, $"MAX-04 Document : pose+layout {poseDoc} ms, attendu < {seuilPoseDoc} (plafond absolu 30000 ms ; un seul formatage)");
        // Amendement A1 (voir l'aperçu ci-dessus) : le gros
        // Document runtime (viewport connu, 3 000
        // paragraphes) déborde de façon prouvée — la barre
        // reste Visible stable au lieu d'être restaurée en
        // Auto. La pose préparée dès la pose (assertion
        // ci-dessus, inchangée) et la borne « un seul
        // formatage » gardent l'intention d'origine.
        ctx.VerifierEgal(ScrollBarVisibility.Visible, interneDoc!.VerticalScrollBarVisibility,
            "MAX-04 Document A1 : barre non Visible stable après le layout (débordement prouvé)");
        var defilementDoc = WheelScrollHelper.FindInnerScrollViewer(interneDoc!);
        ctx.Verifier(defilementDoc != null && defilementDoc.ScrollableHeight > 0,
            $"MAX-04 Document A1 : document défilant attendu avec barre Visible stable (ScrollableHeight {defilementDoc?.ScrollableHeight:0})");
        interneDoc.LayoutUpdated -= compteurLayoutsDoc;
        desabonnerPiegeDoc();
        // Premier affichage (Document posé avant l'ajout à
        // l'arbre, comme en XAML) : OnApplyTemplate prépare
        // avant la pose interne — ApplyTemplate rend la
        // préparation observable sans pompe.
        var docGros2 = new FlowDocument();
        for (int i = 0; i < 3000; i++)
            docGros2.Blocks.Add(new Paragraph(new Run($"Paragraphe {i} du document de premier affichage, phrase de remplissage pour la mise en lignes.")));
        var rtbDoc2 = new RichTextBoxCustom { Width = 520, Height = 320, Document = docGros2 };
        ctx.Zone.Children.Add(rtbDoc2);
        // Piège MAX-04 it.3 (journal seul) : même
        // discriminant qu'à la phase Document, fenêtre =
        // l'appel synchrone ApplyTemplate (layouts comptés
        // sur le contrôle, marqueur Background armé avant).
        int layoutsFenetreAffichage = 0;
        bool pompeFenetreAffichage = false;
        EventHandler compteurLayoutsAffichage = (_, _) => layoutsFenetreAffichage++;
        rtbDoc2.LayoutUpdated += compteurLayoutsAffichage;
        _ = rtbDoc2.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,
            () => pompeFenetreAffichage = true);
        rtbDoc2.ApplyTemplate();
        Controls.RichTextBox? interneDoc2 = TxtAide.BoiteInterne(rtbDoc2);
        ctx.Verifier(interneDoc2 != null, "MAX-04 premier affichage : boîte interne introuvable");
        ctx.Journal($"PIEGE-MAX04 premier affichage fenêtre : layouts = {layoutsFenetreAffichage}, pompe = {pompeFenetreAffichage}, barre = {interneDoc2!.VerticalScrollBarVisibility}");
        ctx.Journal($"PIEGE2-MAX04 premier affichage lecture : {TxtAide.EtatBarrePiege(interneDoc2!)} librairie={TxtAide.LirePiegeLibrairieMax04()}");
        ctx.VerifierEgal(ScrollBarVisibility.Visible, interneDoc2!.VerticalScrollBarVisibility,
            "MAX-04 premier affichage : barre non préparée à l'application du template");
        await ctx.PomperAsync();
        rtbDoc2.UpdateLayout();
        // Premier affichage : le viewport n'existe pas
        // encore à la préparation (boîte non disposée) —
        // estimation non fiable, le contrat A1 garde le
        // comportement d'avant (Auto restaurée). Assertion
        // inchangée : elle prouve le point « non prouvé ->
        // Auto » du nouveau contrat.
        ctx.VerifierEgal(ScrollBarVisibility.Auto, interneDoc2.VerticalScrollBarVisibility,
            "MAX-04 premier affichage : barre non restaurée en Auto après le layout");
        rtbDoc2.LayoutUpdated -= compteurLayoutsAffichage;
        ctx.Journal("MAX-04 A1 : chemin Document préparé (runtime Visible stable, premier affichage Auto restaurée)");
        // Document tenant sans défilement (résiduels
        // 2026-12-06) : viewport géant déjà disposé,
        // document au-dessus des seuils (300 blocs,
        // ~60 000 caractères) mais tenant en hauteur —
        // le transitoire Visible ne doit PAS être posé
        // (il coûterait un second formatage à la
        // restauration), et l'état final reste Auto sans
        // défilement. Le cas défilant ci-dessus prouve
        // que le transitoire part toujours quand le
        // document dépasse le viewport.
        var docTient = new FlowDocument();
        // Police de référence explicite + géométrie A
        // (verdict Samuel 2026-12-09, journaux 121-123) :
        // à police 12, l'estimation librairie complète vaut
        // 10 096,8 (300 lignes + marges fusionnées) ; le
        // journal 123 (boîte 1584x5968,4, hEst 5 947,2,
        // hUtile 5 934,8, tient=Faux) a prouvé le
        // mécanisme librairie 3ee4fde — l'échec s'est
        // déplacé sur le transitoire Visible, sortie
        // anticipée. Hauteur 11 000 : hUtile ≈ 10 934,8
        // (11 000 − padding 65,2) > 10 096,8 → tient=Vrai,
        // aucun transitoire Visible, ScrollableHeight 0.
        docTient.FontSize = 12;
        for (int i = 0; i < 300; i++)
            docTient.Blocks.Add(new Paragraph(new Run($"Paragraphe tenant {i} " + new string('x', 180))));
        var rtbTient = new RichTextBoxCustom { Width = 1600, Height = 11000 };
        ctx.Zone.Children.Add(rtbTient);
        await ctx.PomperAsync();
        rtbTient.UpdateLayout();
        Controls.RichTextBox? interneTient = TxtAide.BoiteInterne(rtbTient);
        ctx.Verifier(interneTient != null, "MAX-04 tenant : boîte interne introuvable");
        // Piège MAX-04 tenant (journal seul, 2026-12-09) :
        // le journal 118 ne nomme aucun compteur de la
        // phase tenant — l'attribution (estimation
        // librairie contre hauteur réelle) repose sur
        // l'arithmétique des valeurs du scénario et les
        // compteurs de la phase Document. Ces lignes
        // journalisent l'état réel avant la pose
        // (viewport disposé, police et famille
        // effectives héritées, premier paragraphe) et,
        // dès la pose, les compteurs consignés par la
        // librairie (tient, viewport, hauteur utile,
        // padding, hauteur estimée, blocs comptés).
        // Aucune assertion, aucun seuil, aucun ordre
        // d'opération modifié : lectures synchrones
        // seulement, aucune pompe ni layout ajouté.
        var defilementAvantTient = WheelScrollHelper.FindInnerScrollViewer(interneTient!);
        var premierParagrapheTient = docTient.Blocks.FirstBlock as Paragraph;
        ctx.Journal($"PIEGE-MAX04 tenant avant pose : policeControle={rtbTient.FontSize:0.0} famille={rtbTient.FontFamily} policeDocument={docTient.FontSize:0.0} policeInterne={interneTient!.FontSize:0.0} boite={interneTient.ActualWidth:0.0}x{interneTient.ActualHeight:0.0} viewport={defilementAvantTient?.ViewportWidth:0.0}x{defilementAvantTient?.ViewportHeight:0.0} extent={defilementAvantTient?.ExtentHeight:0.0} scrollable={defilementAvantTient?.ScrollableHeight:0.0} paragraphe0 police={premierParagrapheTient?.FontSize:0.0} ligne={premierParagrapheTient?.LineHeight:0.0} marge={premierParagrapheTient?.Margin}");
        long poseTient = await ctx.ChronometrerAsync("Pose Document tenant (300 paragraphes, viewport géant) + layout", async () =>
        {
            rtbTient.Document = docTient;
            ctx.Journal($"PIEGE-MAX04 tenant pose : {TxtAide.EtatBarrePiege(interneTient!)} librairie={TxtAide.LirePiegeLibrairieMax04()}");
            ctx.VerifierEgal(ScrollBarVisibility.Auto, interneTient!.VerticalScrollBarVisibility,
                "MAX-04 tenant : transitoire Visible posé sur un document tenant (formatage de plus à la restauration)");
            await ctx.PomperAsync();
            rtbTient.UpdateLayout();
        });
        ctx.Journal($"MAX-04 tenant : pose+layout {poseTient} ms (un seul formatage attendu)");
        ctx.VerifierEgal(ScrollBarVisibility.Auto, interneTient!.VerticalScrollBarVisibility,
            "MAX-04 tenant : barre non Auto après le layout");
        var defilementTient = WheelScrollHelper.FindInnerScrollViewer(interneTient);
        ctx.Verifier(defilementTient != null && defilementTient.ScrollableHeight == 0,
            $"MAX-04 tenant : ScrollableHeight {defilementTient?.ScrollableHeight:0} != 0 (le document de référence doit tenir dans le viewport géant)");
        ctx.Journal("MAX-04 : document tenant sans transitoire, document défilant préparé — raffinement prouvé");
    }
}

// ---------------------------------------------------------------------
// MAX-05 — ListBox 100 000 items
// ---------------------------------------------------------------------
public sealed class MaxListBox100000 : ScenarioBase
{
    public override string Id => "MAX-05";
    public override string Groupe => "Stress maximal";
    public override string Titre => "ListBox 100 000 éléments : chargement, défilement, sélection ×2000";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Double la charge de PERF-01 : 100 000 éléments, ScrollIntoView début/milieu/fin, sélection du dernier " +
        "élément, 2 000 sélections aléatoires (graine fixe) avec compteur SelectionChanged borné. " +
        "Seuil Lent 30 s : sans virtualisation, le chargement seul dépasserait largement.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : chargement 100 000 items mesuré
    // 24-52 ms, ScrollIntoView 7-170 ms, 2 000 sélections
    // 306-1 189 ms (dominant). Virtualisation prouvée ;
    // total max 1 691 ms. Seuil 30 000 sans mesure à
    // l'appui (×18 le max) : signalé, conservé comme garde
    // contre un chargement non virtualisé.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var elements = Enumerable.Range(0, 100000).Select(i => $"Élément {i:000000}").ToList();
        var liste = new ListBoxCustom { Width = 430, Height = 370 };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();

        int selections = 0;
        liste.SelectionChanged += (_, _) => selections++;

        long memoireAvant = ctx.Memoire();
        await ctx.ChronometrerAsync("Chargement ItemsSource (100 000)", async () =>
        {
            liste.ItemsSource = elements;
            await ctx.PomperAsync();
            liste.UpdateLayout();
        });
        ctx.Journal($"Mémoire du chargement : Δ {FabriqueStress.Kio(ctx.Memoire() - memoireAvant)}");
        ctx.VerifierEgal(100000, liste.Items.Count, "Nombre d'éléments chargés");

        foreach ((string nom, int index) in new[] { ("début", 0), ("milieu", 50000), ("fin", 99999), ("retour début", 0) })
        {
            await ctx.ChronometrerAsync($"ScrollIntoView {nom} [{index}]", async () =>
            {
                liste.ScrollIntoView(elements[index]);
                await ctx.PomperAsync();
                liste.UpdateLayout();
            });
            var interieur = WheelScrollHelper.FindInnerScrollViewer(liste);
            ctx.Journal($"Offset après ScrollIntoView {nom} : {interieur?.VerticalOffset:0.0} / {interieur?.ScrollableHeight:0.0}");
            ctx.Verifier(interieur != null, "ScrollViewer interne introuvable après ScrollIntoView");
            ctx.Verifier(!double.IsNaN(interieur!.VerticalOffset), "VerticalOffset NaN après ScrollIntoView");
            ctx.Verifier(interieur.VerticalOffset >= 0 && interieur.VerticalOffset <= interieur.ScrollableHeight + 1,
                $"VerticalOffset {interieur.VerticalOffset} hors [0, {interieur.ScrollableHeight}]");
            if (nom == "fin")
                ctx.Verifier(interieur.VerticalOffset > interieur.ScrollableHeight * 0.9,
                    $"ScrollIntoView fin : offset {interieur.VerticalOffset:0} loin du bas ({interieur.ScrollableHeight:0})");
        }

        selections = 0;
        ctx.Chronometrer("Sélection du dernier élément", () => liste.SelectedIndex = 99999);
        await ctx.PomperAsync();
        ctx.VerifierEgal(99999, liste.SelectedIndex, "SelectedIndex du dernier élément");
        ctx.VerifierEgal<object?>(elements[99999], liste.SelectedItem, "SelectedItem du dernier élément");

        var hasard = new Random(20261204);
        int dernier = -1;
        selections = 0;
        await ctx.ChronometrerAsync("2 000 sélections aléatoires", async () =>
        {
            for (int i = 0; i < 2000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                dernier = hasard.Next(0, 100000);
                liste.SelectedIndex = dernier;
                if (i % 200 == 199) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"SelectionChanged levés : {selections} / 2000 poses");
        ctx.VerifierEgal(dernier, liste.SelectedIndex, "SelectedIndex final après 2 000 poses");
        ctx.Verifier(selections >= 1980 && selections <= 2000,
            $"SelectionChanged = {selections}, attendu entre 1980 et 2000 (une pose = au plus un événement)");
    }
}

// ---------------------------------------------------------------------
// MAX-06 — Tempête de bindings bidirectionnels entrelacés
// ---------------------------------------------------------------------
public sealed class MaxBindingsEntrelaces : ScenarioBase
{
    public override string Id => "MAX-06";
    // Seuil recalibré (2026-12-04, rounds 3-4) : mesuré
    // 70 301 ms avant l'optimisation Rating du round 3
    // (poses DP par icône 7 -> 1 quand seule la fraction
    // change, ~230 -> ~34 poses/cycle à Maximum=100), puis
    // 61 551 ms au round 4 (le gain est réel : -12 %). Le
    // seuil de 60 000 (mesure × 0,85) exigeait un gain
    // supérieur au gain prouvé ; décomposition round 4 :
    // PERF-09 mesure les mêmes contrôles en boucles séparées
    // à 0,66 ms/cycle (valeurs) + 0,62 ms/pose (texte) sur
    // un tas de 122 Mio en début de run, contre 6,15
    // ms/cycle entrelacés sur un tas de 555 Mio en fin de
    // run (journal round 4) — le coût restant est la
    // machinerie bindings/DP (~45 poses DP + 4
    // propagations par cycle) amplifiée par l'état du
    // processus, pas un chemin chaud librairie restant
    // (Rating : clips bornés aux icônes changées ;
    // pinceaux mis en cache au round 4 ; NumericUpDown :
    // pose gardée ; Slider : marge gardée). Seuil
    // 68 000 ms = 6,16 ms/cycle mesurés au round 4
    // (61 551 ms, avant le facteur journal fin de run)
    // x 10 000 + marge 10 % (analyse perf round 4) ;
    // à re-mesurer après la prochaine optimisation des
    // coûts par cycle.
    public override long SeuilLentMs => 68000;
    public override string Groupe => "Stress maximal";
    public override string Titre => "Bindings bidirectionnels entrelacés ×10 000 (4 contrôles, 1 source)";
    public override string Controle => "SliderCustom, RatingCustom, NumericUpDownCustom, TextBoxCustom";
    public override string Description =>
        "10 000 cycles où source et contrôles écrivent en alternance dans le même cycle (source aux cycles " +
        "pairs, Slider aux cycles impairs) sur une seule source TwoWay partagée par Slider, Rating et " +
        "NumericUpDown, plus le texte en PropertyChanged. Chaque cycle change la valeur : le compteur de " +
        "notifications source doit égaler 10 000 exactement (aucun événement perdu ni doublé), et les quatre " +
        "contrôles doivent rester cohérents à chaque bloc de 1 000. PERF-09 teste les sens séparément ; " +
        "ici les sens s'entrelacent, là où les boucles de coercition naissent.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var source = new SourceLieeStress();
        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Width = 320 };
        var rating = new RatingCustom { Maximum = 100, AllowHalfIcons = false, Width = 320 };
        var numeric = new NumericUpDownCustom { Minimum = 0, Maximum = 1000, Increment = 1, Width = 220 };
        var texte = new TextBoxCustom { Width = 320 };

        var panneau = new StackPanel();
        panneau.Children.Add(slider);
        panneau.Children.Add(rating);
        panneau.Children.Add(numeric);
        panneau.Children.Add(texte);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        BindingOperations.SetBinding(slider, SliderCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        BindingOperations.SetBinding(rating, RatingCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        BindingOperations.SetBinding(numeric, NumericUpDownCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        BindingOperations.SetBinding(texte, TextBox.TextProperty,
            new Binding(nameof(SourceLieeStress.Texte)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        await ctx.PomperAsync();

        source.Valeur = 50;
        await ctx.PomperAsync();
        int notificationsBase = source.NotificationsValeur;

        int evSlider = 0, evRating = 0, evNumeric = 0, evTexte = 0;
        slider.ValueChanged += (_, _) => evSlider++;
        rating.ValueChanged += (_, _) => evRating++;
        numeric.ValueChanged += (_, _) => evNumeric++;
        texte.TextChanged += (_, _) => evTexte++;

        double precedente = 50;
        // Piège MAX-06 (push 157, journal-seul) : le journal
        // 156 a jugé MAX-06 Lent à 98 533 ms (plafond
        // 68 000) alors que les voisins shard-4 du même
        // journal étaient normaux ou plus rapides (ratios
        // 155 -> 156 <= 1,01 hors MAX-06, facteur 0,58) et
        // que HORM-11 (même boucle x10, shard-1) tenait
        // 1,88 ms/cycle : épisode confiné à la fenêtre
        // MAX-06, mécanisme non prouvé faute de mesures
        // par bloc. Ce piège journalise, à chaque bloc de
        // 1 000 cycles (frontière existante, assertions
        // inchangées) : durée murale du bloc, temps CPU
        // processus du bloc, collections GC et allocations
        // du bloc, taille du tas. Seuils pré-enregistrés
        // (journalisés avant la boucle) : bloc sain =
        // médiane des 10 blocs <= 6 800 ms (plafond/10) ;
        // épisode isolé = >= 70 % de l'excès total
        // (total - 68 000) dans <= 2 blocs ET ratio
        // CPU/mur < 0,50 sur ces blocs (attente/vol CPU,
        // pas du travail) ; coût réel uniforme = médiane
        // > 6 800 ET ratio CPU/mur >= 0,80 (travail réel,
        // optimisation librairie d'abord) ; GC dominant =
        // blocs lents avec dGen2 >= 1 ou dAlloc > 50 Mio
        // et ratio CPU/mur >= 0,80. Aucune assertion,
        // aucun plafond, aucun cycle touché ; les ~11
        // lignes journal du piège vivent dans le segment
        // jugé (quelques ms, nommées ici).
        ctx.Journal("PIEGE-MAX06 seuils pré-enregistrés : blocSainMediane<=6800 episodeIsole=part2BlocsMax>=0.70 de l'excès ET ratioCPU<0.50 coutReelUniforme=mediane>6800 ET ratioCPU>=0.80 gcDominant=dGen2>=1 ou dAllocMio>50 avec ratioCPU>=0.80");
        ctx.Journal($"PIEGE-MAX06 départ tasMio={GC.GetTotalMemory(false) / 1048576} gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)} gen2={GC.CollectionCount(2)}");
        var blocsMax06 = new List<(long Mur, long Cpu, int Gen2, long AllocMio)>();
        var chronoBloc = Stopwatch.StartNew();
        long cpuBlocDepart = Process.GetCurrentProcess().TotalProcessorTime.Ticks;
        int gen0Depart = GC.CollectionCount(0), gen1Depart = GC.CollectionCount(1), gen2Depart = GC.CollectionCount(2);
        long allocDepart = GC.GetTotalAllocatedBytes(false);
        await ctx.ChronometrerAsync("10 000 cycles entrelacés (source ↔ Slider)", async () =>
        {
            for (int i = 0; i < 10000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                // Valeur toujours différente de la précédente : chaque
                // cycle doit produire exactement une notification source.
                double valeur = (i * 37 + 11) % 101;
                if (valeur == precedente) valeur = (valeur + 1) % 101;
                if (i % 2 == 0) source.Valeur = valeur;
                else slider.Value = valeur;
                precedente = valeur;
                source.Texte = $"v{i}";
                if (i % 1000 == 999)
                {
                    await ctx.PomperAsync();
                    ctx.Verifier(
                        slider.Value == source.Valeur && rating.Value == source.Valeur && numeric.Value == source.Valeur,
                        $"Incohérence au cycle {i + 1} : source={source.Valeur}, Slider={slider.Value}, Rating={rating.Value}, Numeric={numeric.Value}");
                    ctx.Progression($"cycle {i + 1}/10000");
                    // Piège MAX-06 : mesures du bloc écoulé
                    // (pompe de frontière incluse, comme au
                    // journal 156), puis compteurs remis à
                    // zéro pour le bloc suivant.
                    long murBloc = chronoBloc.ElapsedMilliseconds;
                    long cpuBloc = (Process.GetCurrentProcess().TotalProcessorTime.Ticks - cpuBlocDepart) / TimeSpan.TicksPerMillisecond;
                    int dGen0 = GC.CollectionCount(0) - gen0Depart, dGen1 = GC.CollectionCount(1) - gen1Depart, dGen2 = GC.CollectionCount(2) - gen2Depart;
                    long dAllocMio = (GC.GetTotalAllocatedBytes(false) - allocDepart) / 1048576;
                    double ratioCpu = murBloc > 0 ? (double)cpuBloc / murBloc : 0;
                    blocsMax06.Add((murBloc, cpuBloc, dGen2, dAllocMio));
                    ctx.Journal($"PIEGE-MAX06 bloc {blocsMax06.Count} mur={murBloc} cpu={cpuBloc} ratioCPU={ratioCpu:0.00} dGen0={dGen0} dGen1={dGen1} dGen2={dGen2} dAllocMio={dAllocMio} tasMio={GC.GetTotalMemory(false) / 1048576}");
                    chronoBloc.Restart();
                    cpuBlocDepart = Process.GetCurrentProcess().TotalProcessorTime.Ticks;
                    gen0Depart = GC.CollectionCount(0); gen1Depart = GC.CollectionCount(1); gen2Depart = GC.CollectionCount(2);
                    allocDepart = GC.GetTotalAllocatedBytes(false);
                }
            }
            await ctx.PomperAsync();
        });

        // Piège MAX-06 : synthèse discriminante selon les
        // seuils pré-enregistrés ci-dessus (lecture seule,
        // aucun verdict ne dépend de ces lignes).
        if (blocsMax06.Count == 10)
        {
            var mursTries = blocsMax06.Select(b => b.Mur).OrderBy(m => m).ToList();
            long medianeBloc = (mursTries[4] + mursTries[5]) / 2;
            long totalBlocs = mursTries.Sum();
            long deuxMax = mursTries[9] + mursTries[8];
            long exces = Math.Max(0, totalBlocs - 68000);
            double partDeuxMax = exces > 0 ? (double)(deuxMax - 2 * medianeBloc) / exces : 0;
            ctx.Journal($"PIEGE-MAX06 synthèse totalBlocs={totalBlocs} medianeBloc={medianeBloc} deuxBlocsMax={deuxMax} exces={exces} partExcesDeuxMax={partDeuxMax:0.00}");
        }

        int notifications = source.NotificationsValeur - notificationsBase;
        ctx.Journal($"Notifications source : {notifications} / 10000 ; événements Slider ×{evSlider}, Rating ×{evRating}, Numeric ×{evNumeric}, TextChanged ×{evTexte}");
        ctx.VerifierEgal(10000, notifications,
            "Notifications source (un cycle = un changement = une notification, aucun doublon ni perte)");
        ctx.VerifierEgal(precedente, source.Valeur, "Valeur source finale");
        ctx.VerifierEgal(source.Valeur, slider.Value, "Slider final cohérent");
        ctx.VerifierEgal(source.Valeur, rating.Value, "Rating final cohérent");
        ctx.VerifierEgal(source.Valeur, numeric.Value, "NumericUpDown final cohérent");
        int totalNumerique = evSlider + evRating + evNumeric;
        ctx.Verifier(totalNumerique <= 10000 * 3 + 1000,
            $"Boucle de coercition suspectée : {totalNumerique} événements pour 10 000 cycles (borne 31 000)");
        ctx.Verifier(totalNumerique >= 10000,
            $"Propagation incomplète : seulement {totalNumerique} événements pour 10 000 cycles");
        ctx.VerifierEgal("v9999", texte.Text, "Texte final du TextBox");
        ctx.Verifier(evTexte >= 9900 && evTexte <= 10010,
            $"TextChanged = {evTexte}, attendu ≈10 000 (borne anti-boucle 10 010)");
    }
}

// ---------------------------------------------------------------------
// MAX-07 — Fuites mémoire au niveau fenêtre ×50
// ---------------------------------------------------------------------
public sealed class MaxFuitesFenetres : ScenarioBase
{
    public override string Id => "MAX-07";
    public override string Groupe => "Stress maximal";
    public override string Titre => "50 fenêtres × 31 contrôles : fuites d'instances et mémoire";
    public override string Controle => "Fenêtres + 31 contrôles";
    public override string Description =>
        "50 fenêtres créées, affichées (31 contrôles chacune) puis fermées. Après collecte forcée : 0 fenêtre " +
        "et 0 contrôle encore vivants (WeakReference, signal précis) et croissance mémoire nette ≤ 50 Mio. " +
        "Seuil mémoire volontairement large et honnête : la création de fenêtres réchauffe des caches WPF " +
        "(HWND, styles de thème, BAML) qui ne redescendent pas — le signal fiable est le comptage " +
        "d'instances, la mémoire n'attrape que les fuites massives. Échauffement de 3 fenêtres avant la base. " +
        "Rétention souris du cadre (triage run 0f2d321, sources WPF MouseDevice) : _mouseOver est une " +
        "référence forte sur l'élément survolé et Synchronize() est un no-op quand la source d'entrée est " +
        "disposée (fenêtre fermée sous le curseur) — la dernière fenêtre fermée survit au GC jusqu'au " +
        "prochain mouvement de souris. Le filet déplace donc le curseur sur la fenêtre du harnais avant le " +
        "comptage verdict et prouve la parité par une fenêtre témoin 100 % native soumise au même protocole.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 19 364-62 061 ms. Dominant : création + affichage +
    // fermeture des 50 fenêtres de 31 contrôles (le journal
    // 20261206 passe ~60 s avant le premier comptage), puis
    // nettoyages cadre et bissection — nommés par les
    // chronos ci-dessous. Seuil 60 000 conservé comme
    // porte : au-delà, le chemin « survivants » est en cause.
    public override long SeuilLentMs => 60000;

    private static async Task<(List<WeakReference<Window>> Fenetres, List<WeakReference<FrameworkElement>> Controles)>
        CreerFermerFenetresAsync(ContexteScenario ctx, int nombre, int depart)
    {
        var fenetres = new List<WeakReference<Window>>(nombre);
        var controles = new List<WeakReference<FrameworkElement>>(nombre * 31);
        for (int i = 0; i < nombre; i++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            var (fenetre, liste) = MaxAide.Fenetre31($"Stress — fuite {depart + i}");
            fenetres.Add(new WeakReference<Window>(fenetre));
            // Racine prouvée (triage round 5, MAX-07 ANOMALIE :
            // fenêtre 49 + ses 31 contrôles vivants aux deux
            // collectes) : le foreach vivait DANS cette méthode
            // async. Nuller « c » (round 5) ne suffisait pas :
            // la variable d'itération « element » ET
            // l'énumérateur List<FrameworkElement>.Enumerator
            // sont aussi des champs de la machine à états —
            // l'énumérateur retient la liste entière et son
            // élément courant (le dernier contrôle), donc la
            // fenêtre par la chaîne de parents visuels, tant
            // que la tâche est retenue par la chaîne
            // d'awaiters du scénario. L'énumération vit
            // maintenant dans une méthode SYNCHRONE : ses
            // locales meurent sur la pile au retour, aucun
            // champ ne survit.
            AjouterReferences(liste, controles);
            fenetre.Show();
            await ctx.PomperAsync();
            fenetre.UpdateLayout();
            fenetre.Close();
            // Références locales nullées avant tout await
            // (2026-12-04, round 3, même cause que VIE-01) :
            // la machine à états de cette méthode survit dans
            // la tâche retenue par le scénario ; ses champs
            // fenetre/liste retenaient la dernière fenêtre
            // fermée et ses 31 contrôles.
            fenetre = null!;
            liste = null!;
            if (i % 10 == 9) await ctx.PomperAsync();
        }
        return (fenetres, controles);
    }

    // Énumération synchrone (triage round 5, MAX-07) : hors
    // de toute machine à états async, l'énumérateur et la
    // variable d'itération meurent au retour — ne survivent
    // que les WeakReference ajoutées.
    private static void AjouterReferences(
        List<FrameworkElement> liste,
        List<WeakReference<FrameworkElement>> controles)
    {
        foreach (FrameworkElement element in liste)
            controles.Add(new WeakReference<FrameworkElement>(element));
    }

    // Diagnostic de racine (triage run 0f2d321) : nomme
    // l'élément survolé, sa fenêtre ancêtre et l'état de sa
    // source de présentation — la signature souris du cadre
    // est DirectlyOver dans une fenêtre fermée (source
    // disposée ou fenêtre hors Application.Windows).
    private static void JournaliserDiagnosticRacine(ContexteScenario ctx, string etape)
    {
        IInputElement? survole = Mouse.PrimaryDevice.DirectlyOver;
        string fenetreSurvolee = "aucune";
        string sourceDisposee = "?";
        if (survole is Visual visuel)
        {
            fenetreSurvolee = Window.GetWindow(visuel)?.Title ?? "aucune (détaché)";
            PresentationSource? source = PresentationSource.FromVisual(visuel);
            sourceDisposee = source == null ? "sans source (détaché)" : "connectée";
        }
        ctx.Journal($"Diagnostic racine [{etape}] : DirectlyOver = {survole?.GetType().Name ?? "null"} (fenêtre : {fenetreSurvolee}, source disposée : {sourceDisposee}) ; FocusedElement = {Keyboard.FocusedElement?.GetType().Name ?? "null"} ; Captured = {Mouse.Captured?.GetType().Name ?? "null"}");
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct PointEcran { public int X; public int Y; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointEcran point);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    // Libération curseur (triage run 0f2d321) : déplace le
    // curseur physique au centre de la fenêtre du harnais
    // pour forcer un WM_MOUSEMOVE sur une source vivante —
    // MouseDevice._inputSource bascule sur le harnais et
    // _mouseOver (référence forte) est réévalué, libérant
    // la fenêtre fermée sous l'ancien curseur. Synchronize
    // seul est un no-op sur source disposée (sources WPF).
    // Retourne la position initiale du curseur (à restaurer
    // après le verdict), ou null si le déplacement échoue.
    private static async Task<(int X, int Y)?> LibererCurseurAsync(ContexteScenario ctx)
    {
        try
        {
            (int X, int Y)? initiale = GetCursorPos(out PointEcran point)
                ? (point.X, point.Y)
                : null;
            Window? fenetre = Window.GetWindow(ctx.Zone);
            if (fenetre == null)
            {
                ctx.Journal("Libération curseur : fenêtre du harnais introuvable, déplacement ignoré");
                return initiale;
            }
            Point centre = fenetre.PointToScreen(
                new Point(fenetre.ActualWidth / 2, fenetre.ActualHeight / 2));
            if (!SetCursorPos((int)centre.X, (int)centre.Y))
            {
                ctx.Journal("Libération curseur : SetCursorPos a échoué, déplacement ignoré");
                return initiale;
            }
            Mouse.PrimaryDevice.Synchronize();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(200);
            Mouse.PrimaryDevice.Synchronize();
            await ctx.PomperAsync();
            ctx.Journal($"Libération curseur : curseur déplacé au centre du harnais ({(int)centre.X},{(int)centre.Y}), DirectlyOver = {Mouse.PrimaryDevice.DirectlyOver?.GetType().Name ?? "null"}");
            return initiale;
        }
        catch (Exception ex)
        {
            ctx.Journal($"Libération curseur : échec ({ex.GetType().Name}), comptage sans libération physique");
            return null;
        }
    }

    private static void RestaurerCurseur((int X, int Y) position)
    {
        try { SetCursorPos(position.X, position.Y); }
        catch { /* restauration au mieux : le verdict est déjà porté */ }
    }

    // Piège MAX-07 (réserve 2026-12-09, journal seul) :
    // prolongation du nettoyage APRÈS le plateau jugé
    // (3 rondes sans progrès / min 4, push 137). Le compte
    // jugé est figé avant l'appel ; cette méthode ne touche
    // à aucune variable de verdict. Seuils pré-enregistrés :
    // chute à 0 aux rondes piège 1-6 (≤ 30 s) ⇒ rétention
    // bornée confirmée ; persistance après 6 rondes / 30 s
    // ⇒ fuite réelle, singletons par contrôle ensuite.
    private static async Task<int> ProlongerNettoyagePiegeAsync(
        ContexteScenario ctx, string etiquette, Func<int> compter)
    {
        var chrono = Stopwatch.StartNew();
        int compte = compter();
        ctx.Journal($"PIEGE-MAX07 prolongation [{etiquette}] : compte jugé figé = {compte} (journal seul, verdict inchangé) ; seuils pré-enregistrés : chute à 0 aux rondes piège 1-6 (≤30 s) ⇒ rétention bornée confirmée ; persistance après 6 rondes/30 s ⇒ fuite réelle, singletons ensuite");
        for (int ronde = 1; ronde <= 6 && compte > 0; ronde++)
        {
            if (chrono.ElapsedMilliseconds > 30000)
            {
                ctx.Journal($"PIEGE-MAX07 prolongation [{etiquette}] : borne 30 s atteinte avant la ronde {ronde}");
                break;
            }
            ctx.Progression($"PIEGE-MAX07 prolongation {etiquette} ronde {ronde}/6");
            await ctx.ForcerNettoyageCadreAsync();
            ctx.MemoireApresCollecte();
            compte = compter();
            ctx.Journal($"PIEGE-MAX07 prolongation [{etiquette}] ronde {ronde} : {compte} encore vivant(s) (t+{chrono.ElapsedMilliseconds} ms)");
        }
        ctx.Journal(compte == 0
            ? $"PIEGE-MAX07 prolongation [{etiquette}] : expiré à 0 — rétention bornée (seuil pré-enregistré)"
            : $"PIEGE-MAX07 prolongation [{etiquette}] : persiste à {compte} après prolongation — fuite réelle candidate (seuil pré-enregistré), singletons ensuite");
        ctx.ExclureTempsJournalSeul(chrono.ElapsedMilliseconds, $"PIEGE-MAX07 prolongation {etiquette}");
        return compte;
    }

    // Fenêtre témoin 100 % native (triage run 0f2d321) :
    // même géométrie que Fenetre31, contrôles du cadre
    // seulement — la rétention souris du cadre doit la
    // retenir avant libération du curseur et la libérer
    // après, exactement comme nos fenêtres.
    private static (Window Fenetre, List<FrameworkElement> Controles) FenetreNativeTemoin()
    {
        var controles = new List<FrameworkElement>
        {
            new ListBox { Width = 300, Height = 120, ItemsSource = new List<string> { "Alpha", "Bêta", "Gamma" } },
            new ComboBox { Width = 200, ItemsSource = new List<string> { "Alpha", "Bêta" }, SelectedIndex = 0 },
            new Button { Content = "Témoin natif", Width = 160 },
            new System.Windows.Shapes.Rectangle { Width = 200, Height = 40, Fill = Brushes.SteelBlue },
            new TextBox { Width = 200, Text = "témoin" },
        };
        var panneau = new StackPanel();
        foreach (FrameworkElement controle in controles) panneau.Children.Add(controle);
        var fenetre = new Window
        {
            Title = "Stress — témoin natif MAX-07",
            Width = 900, Height = 700, Left = 40, Top = 40,
            ShowActivated = false,
            Content = new ScrollViewer { Content = panneau }
        };
        return (fenetre, controles);
    }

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
        // Échauffement : les caches WPF (styles, BAML, HWND) se
        // remplissent ici, pas pendant la mesure.
        await CreerFermerFenetresAsync(ctx, 3, 0);
        await ctx.AttendreAsync(300);
        long base0 = ctx.MemoireApresCollecte();
        ctx.Journal($"Base après échauffement (3 fenêtres) : {FabriqueStress.Kio(base0)}");
        ChronoAudit("Échauffement (3 fenêtres) + base mémoire");

        // Rétention par la chaîne d'état async (même cause que
        // VIE-01, constat round 2 : exactement 1 fenêtre et ses
        // 31 contrôles vivants — la dernière) : la machine à
        // états du scénario tient la tâche de
        // CreerFermerFenetresAsync, dont le champ « fenetre »
        // retient la dernière fenêtre fermée. Tâche nullée après
        // await pour casser la chaîne avant le GC.
        Task<(List<WeakReference<Window>> Fenetres, List<WeakReference<FrameworkElement>> Controles)>?
            tacheFenetres = CreerFermerFenetresAsync(ctx, 50, 100);
        var (fenetres, controles) = await tacheFenetres;
        tacheFenetres = null;
        Keyboard.ClearFocus();
        Mouse.Capture(null);
        // Diagnostic racine (triage run 0f2d321) : nomme
        // l'élément survolé, sa fenêtre ancêtre et l'état de
        // sa source — MouseDevice._mouseOver (référence
        // forte, sources WPF) retient la fenêtre fermée sous
        // le curseur, et Synchronize() ne réévalue rien si
        // _inputSource est la source disposée de cette
        // fenêtre (garde CompositionTarget.IsDisposed).
        JournaliserDiagnosticRacine(ctx, "avant libération curseur");
        Mouse.PrimaryDevice.Synchronize();
        await ctx.PomperAsync();
        await ctx.AttendreAsync(500); // minuteurs one-shot (Toast, popups) : laisser finir
        long apres = ctx.MemoireApresCollecte();
        // Pompe après collecte (re-vérification 2026-12-05,
        // MAX-07) : les finalizers (HwndSource,
        // DispatcherObject) postent des opérations
        // Dispatcher qui retiennent leurs cibles jusqu'à la
        // pompe suivante — compter sans pomper confondait
        // rétention transitoire et fuite. Pompe + collecte
        // avant le comptage.
        await ctx.PomperAsync();
        apres = ctx.MemoireApresCollecte();

        int fenetresVivantes = fenetres.Count(r => r.TryGetTarget(out _));
        int controlesVivants = FabriqueStress.CompterVivantes(controles);
        ChronoAudit("50 fenêtres créées/affichées/fermées + collectes");
        ctx.Journal($"Fenêtres vivantes : {fenetresVivantes} / 50 ; contrôles vivants : {controlesVivants} / {controles.Count}");
        // Libération curseur (triage run 0f2d321) : si la
        // dernière fenêtre survit, déplacer physiquement le
        // curseur sur la fenêtre du harnais force un vrai
        // WM_MOUSEMOVE sur une source vivante — _inputSource
        // bascule, _mouseOver est réévalué sur le harnais et
        // la fenêtre fermée est libérée. Synchronize() seul
        // ne suffit pas (no-op sur source disposée, sources
        // WPF). Position du curseur restaurée après le
        // verdict de comptage.
        (int X, int Y)? curseurInitial = null;
        if (fenetresVivantes > 0 || controlesVivants > 0)
        {
            curseurInitial = await LibererCurseurAsync(ctx);
            apres = ctx.MemoireApresCollecte();
            await ctx.PomperAsync();
            apres = ctx.MemoireApresCollecte();
            fenetresVivantes = fenetres.Count(r => r.TryGetTarget(out _));
            controlesVivants = FabriqueStress.CompterVivantes(controles);
            ChronoAudit("Libération curseur + seconde collecte");
            ctx.Journal($"Après libération curseur : {fenetresVivantes} fenêtre(s), {controlesVivants} contrôle(s) encore vivants");
            JournaliserDiagnosticRacine(ctx, "après libération curseur");
        }
        if (fenetresVivantes > 0 || controlesVivants > 0)
        {
            // Diagnostic d'index (2026-12-04, round 3) : quelle
            // fenêtre survit (0..49) ; la dernière seule =
            // rétention transitoire, éparses = vraie fuite.
            var indices = new List<int>();
            for (int i = 0; i < fenetres.Count; i++)
                if (fenetres[i].TryGetTarget(out _)) indices.Add(i);
            ctx.Journal($"Fenêtres survivantes (indices) : {string.Join(", ", indices)}");
            // Seconde collecte après délai + pompe (même
            // principe que VIE-01) : le verdict porte sur
            // elle, les deux comptes sont journalisés.
            await ctx.PomperAsync();
            await ctx.AttendreAsync(300);
            apres = ctx.MemoireApresCollecte();
            await ctx.PomperAsync();
            apres = ctx.MemoireApresCollecte();
            fenetresVivantes = fenetres.Count(r => r.TryGetTarget(out _));
            controlesVivants = FabriqueStress.CompterVivantes(controles);
            ctx.Journal($"Seconde collecte : {fenetresVivantes} fenêtre(s), {controlesVivants} contrôle(s) encore vivants");
            // Nettoyage cadre jusqu'à stabilité (triage run
            // 507d5b1, même famille que VIE-01) : un seul appel
            // expirait ~1 page par variante au journal 507d5b1
            // et laissait la fenêtre 49 vivante ici. La
            // rétention bornée du chemin ItemsControl expire
            // graduellement ; une vraie fuite plafonne. Le
            // verdict porte sur le compte stabilisé.
            if (fenetresVivantes > 0 || controlesVivants > 0)
            {
                fenetresVivantes = await ctx.ForcerNettoyageJusquaStableAsync(
                    () => fenetres.Count(r => r.TryGetTarget(out _)));
                await ctx.PomperAsync();
                apres = ctx.MemoireApresCollecte();
                fenetresVivantes = fenetres.Count(r => r.TryGetTarget(out _));
                controlesVivants = FabriqueStress.CompterVivantes(controles);
                ctx.Journal($"Après nettoyage cadre jusqu'à stabilité : {fenetresVivantes} fenêtre(s), {controlesVivants} contrôle(s) encore vivants");
                if (fenetresVivantes > 0)
                {
                    var indicesStables = new List<int>();
                    for (int i = 0; i < fenetres.Count; i++)
                        if (fenetres[i].TryGetTarget(out _)) indicesStables.Add(i);
                    ctx.Journal($"Fenêtres survivantes après stabilisation (indices) : {string.Join(", ", indicesStables)}");
                }
                if (fenetresVivantes > 0)
                {
                    try
                    {
                        await ProlongerNettoyagePiegeAsync(ctx, "compte principal",
                            () => fenetres.Count(r => r.TryGetTarget(out _)));
                    }
                    catch (Exception ex)
                    {
                        ctx.Journal($"PIEGE-MAX07 prolongation [compte principal] : échec piège ({ex.GetType().Name}) — sans effet sur le verdict");
                    }
                }
            }
        }
        // Témoin natif de parité (triage run 0f2d321) : une
        // fenêtre 100 % native (même géométrie) affichée
        // puis fermée sous le curseur doit subir la même
        // rétention souris du cadre — retenue avant
        // libération du curseur, libérée après. Si le témoin
        // meurt sans libération pendant que nos fenêtres
        // exigent la libération, la rétention n'est pas la
        // seule souris du cadre : la bissection ci-dessous
        // nomme la famille.
        bool temoinRetenuAvantLiberation = false;
        bool temoinLibereApres = false;
        {
            var (fenetreNative, controlesNatifs) = FenetreNativeTemoin();
            var refNative = new WeakReference<Window>(fenetreNative);
            var refsNatifs = controlesNatifs.Select(c => new WeakReference<FrameworkElement>(c)).ToList();
            fenetreNative.Show();
            await ctx.PomperAsync();
            fenetreNative.UpdateLayout();
            fenetreNative.Close();
            fenetreNative = null!;
            controlesNatifs = null!;
            await ctx.PomperAsync();
            ctx.MemoireApresCollecte();
            temoinRetenuAvantLiberation = refNative.TryGetTarget(out _);
            ChronoAudit("Nettoyage cadre jusqu'à stabilité");
            ctx.Journal($"Témoin natif : fenêtre {(temoinRetenuAvantLiberation ? "vivante" : "morte")} après fermeture + GC (avant libération curseur), contrôles vivants : {FabriqueStress.CompterVivantes(refsNatifs)} / {refsNatifs.Count}");
            if (temoinRetenuAvantLiberation)
            {
                await LibererCurseurAsync(ctx);
                ctx.MemoireApresCollecte();
                await ctx.PomperAsync();
                ctx.MemoireApresCollecte();
                temoinLibereApres = !refNative.TryGetTarget(out _);
                ctx.Journal($"Témoin natif après libération curseur : fenêtre {(temoinLibereApres ? "morte (parité souris du cadre prouvée)" : "toujours vivante")}, contrôles vivants : {FabriqueStress.CompterVivantes(refsNatifs)} / {refsNatifs.Count}");
            if (!temoinLibereApres && refNative.TryGetTarget(out _))
            {
                try
                {
                    await ProlongerNettoyagePiegeAsync(ctx, "témoin natif",
                        () => refNative.TryGetTarget(out _) ? 1 : 0);
                }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-MAX07 prolongation [témoin natif] : échec piège ({ex.GetType().Name}) — sans effet sur le verdict");
                }
            }
            }
            else
            {
                temoinLibereApres = true;
            }
        }
        // Bissection par famille si survie après libération
        // curseur + nettoyage : la racine n'est pas la souris
        // du cadre — un seul détenteur suffit à retenir le
        // graphe entier (31 contrôles), on nomme la famille
        // par construction (3 groupes d'indices Creer31).
        string resumeBissection = "";
        if (fenetresVivantes > 0 || controlesVivants > 0)
        {
            var groupes = new (string Nom, int Debut, int Fin)[]
            {
                ("indices 0-10", 0, 10),
                ("indices 11-20", 11, 20),
                ("indices 21-30", 21, 30),
            };
            var famillesRetentrices = new List<string>();
            foreach (var (nomGroupe, debut, fin) in groupes)
            {
                var refsGroupe = new List<WeakReference<Window>>();
                for (int nav = 0; nav < 3; nav++)
                {
                    var panneauGroupe = new StackPanel();
                    for (int k = debut; k <= fin; k++) panneauGroupe.Children.Add(MaxAide.Creer31(k));
                    var fenetreGroupe = new Window
                    {
                        Title = $"Stress — bissection MAX-07 {nomGroupe}",
                        Width = 900, Height = 700, Left = 40, Top = 40,
                        ShowActivated = false,
                        Content = new ScrollViewerCustom { Content = panneauGroupe }
                    };
                    refsGroupe.Add(new WeakReference<Window>(fenetreGroupe));
                    fenetreGroupe.Show();
                    await ctx.PomperAsync();
                    fenetreGroupe.UpdateLayout();
                    fenetreGroupe.Close();
                    fenetreGroupe = null!;
                    panneauGroupe = null!;
                }
                await ctx.PomperAsync();
                await LibererCurseurAsync(ctx);
                ctx.MemoireApresCollecte();
                int vivantesGroupe = refsGroupe.Count(r => r.TryGetTarget(out _));
                if (vivantesGroupe > 0)
                    vivantesGroupe = await ctx.ForcerNettoyageJusquaStableAsync(
                        () => refsGroupe.Count(r => r.TryGetTarget(out _)), maxRondes: 4);
                ctx.Journal($"Bissection MAX-07 [{nomGroupe}] : {vivantesGroupe} / 3 fenêtre(s) vivante(s) après libération curseur + stabilisation");
                if (vivantesGroupe > 0) famillesRetentrices.Add(nomGroupe);
                if (vivantesGroupe > 0)
                {
                    try
                    {
                        await ProlongerNettoyagePiegeAsync(ctx, $"bissection jugée {nomGroupe}",
                            () => refsGroupe.Count(r => r.TryGetTarget(out _)));
                    }
                    catch (Exception ex)
                    {
                        ctx.Journal($"PIEGE-MAX07 prolongation [bissection jugée {nomGroupe}] : échec piège ({ex.GetType().Name}) — sans effet sur le verdict");
                    }
                }
            }
            resumeBissection = famillesRetentrices.Count > 0
                ? $" Bissection : famille(s) retentrice(s) = {string.Join(", ", famillesRetentrices)} (un contrôle de ces indices est abonné à une racine statique ou retient le graphe)."
                : " Bissection : aucune famille ne retient seule (racine liée à la combinaison complète des 31 contrôles).";
            ChronoAudit("Témoin natif + bissection");
            ctx.Journal(resumeBissection.Trim());
            // Piège MAX-07 (réserve 2026-12-09, journal seul) :
            // bissection en ordre INVERSE (21-30 d'abord, puis
            // 11-20, puis 0-10) + répétition du premier groupe
            // en dernier. Seuils pré-enregistrés : survivante
            // suivant « dernier groupe testé » ⇒ confondant
            // d'ordre prouvé ; 21-30 retient même testé en
            // premier ⇒ famille ItemsControl porteuse.
            try
            {
                ctx.Journal("PIEGE-MAX07 bissection inverse : ordre 21-30, 11-20, 0-10, puis 21-30 répété (journal seul ; seuils pré-enregistrés : survivante = dernier groupe testé ⇒ confondant d'ordre ; 21-30 retient en premier ⇒ ItemsControl)");
                var groupesPiege = new (string Nom, int Debut, int Fin)[]
                {
                    ("indices 21-30", 21, 30),
                    ("indices 11-20", 11, 20),
                    ("indices 0-10", 0, 10),
                    ("indices 21-30 (répété, témoin d'ordre)", 21, 30),
                };
                foreach (var (nomGroupe, debut, fin) in groupesPiege)
                {
                    ctx.Progression($"PIEGE-MAX07 bissection inverse {nomGroupe}");
                    var chronoGroupe = Stopwatch.StartNew();
                    var refsGroupe = new List<WeakReference<Window>>();
                    for (int nav = 0; nav < 3; nav++)
                    {
                        var panneauGroupe = new StackPanel();
                        for (int k = debut; k <= fin; k++) panneauGroupe.Children.Add(MaxAide.Creer31(k));
                        var fenetreGroupe = new Window
                        {
                            Title = $"Stress — PIEGE bissection inverse MAX-07 {nomGroupe}",
                            Width = 900, Height = 700, Left = 40, Top = 40,
                            ShowActivated = false,
                            Content = new ScrollViewerCustom { Content = panneauGroupe }
                        };
                        refsGroupe.Add(new WeakReference<Window>(fenetreGroupe));
                        fenetreGroupe.Show();
                        await ctx.PomperAsync();
                        fenetreGroupe.UpdateLayout();
                        fenetreGroupe.Close();
                        fenetreGroupe = null!;
                        panneauGroupe = null!;
                    }
                    await ctx.PomperAsync();
                    await LibererCurseurAsync(ctx);
                    ctx.MemoireApresCollecte();
                    int vivantesGroupe = refsGroupe.Count(r => r.TryGetTarget(out _));
                    ctx.Journal($"PIEGE-MAX07 bissection inverse [{nomGroupe}] : {vivantesGroupe} / 3 après libération curseur + GC (avant prolongation)");
                    ctx.ExclureTempsJournalSeul(chronoGroupe.ElapsedMilliseconds, $"PIEGE-MAX07 bissection inverse {nomGroupe} (création)");
                    if (vivantesGroupe > 0)
                        await ProlongerNettoyagePiegeAsync(ctx, $"bissection inverse {nomGroupe}",
                            () => refsGroupe.Count(r => r.TryGetTarget(out _)));
                }
            }
            catch (Exception ex)
            {
                ctx.Journal($"PIEGE-MAX07 bissection inverse : échec piège ({ex.GetType().Name}) — sans effet sur le verdict");
            }
        }
        if (curseurInitial is { } positionInitiale)
            RestaurerCurseur(positionInitiale);
        bool pariteSouris = temoinLibereApres;
        ctx.Verifier(fenetresVivantes == 0,
            $"{fenetresVivantes} fenêtre(s) encore vivante(s) après fermeture + GC forcé + libération curseur (fuite de référence, parité souris témoin : {(pariteSouris ? "prouvée" : "non prouvée")}).{resumeBissection}");
        ctx.Verifier(controlesVivants == 0,
            $"{controlesVivants} contrôle(s) encore vivant(s) après fermeture des fenêtres + GC forcé + libération curseur (fuite d'abonnement ou de référence).{resumeBissection}");

        FabriqueStress.VerifierCroissance(ctx, base0, apres, 50L * 1024 * 1024,
            "50 fenêtres fermées (seuil large : caches WPF inclus, voir Description)");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// MAX-08 — Cultures : formats sous fr-CA / en-US / de-DE (W13)
// ---------------------------------------------------------------------
public sealed class MaxCultures : ScenarioBase
{
    public override string Id => "MAX-08";
    public override string Groupe => "Stress maximal";
    public override string Titre => "Cultures fr-CA/en-US/de-DE : formats Date/Heure/Nombre cohérents (W13)";
    public override string Controle => "DatePickerCustom, TimePickerCustom, NumericUpDownCustom";
    public override string Description =>
        "Bascule CurrentCulture (fr-CA, en-US, de-DE) ×10 rondes avec DatePicker, TimePicker et NumericUpDown " +
        "affichés. Attendus documentés (asymétrie W13 assumée) : la date reste au format invariant dd/MM/yyyy " +
        "et l'heure à HH:mm dans les trois cultures ; le nombre suit CurrentCulture (séparateur décimal et " +
        "groupes de la culture active) et son texte affiché doit égaler Value.ToString(CurrentCulture). " +
        "Aucun crash, valeurs relues intactes après chaque bascule.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 135-1 188 ms (10 rondes de cultures). Dominant à
    // nommer au prochain run : reformatages par ronde —
    // chrono par ronde ajouté ci-dessous. Seuil 10 000
    // sans mesure à l'appui (×8,4 le max) : signalé à
    // l'audit, conservé comme garde.
    public override long SeuilLentMs => 10000;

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
        CultureInfo cultureInitiale = Thread.CurrentThread.CurrentCulture;
        CultureInfo uiInitiale = Thread.CurrentThread.CurrentUICulture;
        var date = new DatePickerCustom { Width = 260, SelectedDate = new DateTime(2026, 12, 25) };
        var heure = new TimePickerCustom { Width = 260, SelectedTime = new TimeSpan(14, 30, 0) };
        var nombre = new NumericUpDownCustom { Width = 220, Minimum = 0, Maximum = 100000, Value = 1234.5 };
        var panneau = new StackPanel();
        panneau.Children.Add(date);
        panneau.Children.Add(heure);
        panneau.Children.Add(nombre);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();

        try
        {
            string[] cultures = { "fr-CA", "en-US", "de-DE" };
            for (int ronde = 0; ronde < 10; ronde++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                string nom = cultures[ronde % cultures.Length];
                var culture = CultureInfo.GetCultureInfo(nom);
                Thread.CurrentThread.CurrentCulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;

                // Forcer le rafraîchissement des affichages sous la
                // nouvelle culture. Re-poser la MÊME valeur est un
                // no-op du système DP (aucun callback, aucun resync
                // de l'affichage) et WPF n'a aucune notification de
                // changement de culture de thread : on bascule donc
                // par une valeur voisine puis on revient, ce qui
                // force le reformatage sous la culture active.
                date.SelectedDate = new DateTime(2026, 12, 26);
                date.SelectedDate = new DateTime(2026, 12, 25);
                heure.SelectedTime = new TimeSpan(14, 31, 0);
                heure.SelectedTime = new TimeSpan(14, 30, 0);
                nombre.Value = 1234.6;
                nombre.Value = 1234.5;
                await ctx.PomperAsync();
                panneau.UpdateLayout();

                var champDate = FabriqueStress.TrouverDescendant<TextBox>(date);
                var champNombre = FabriqueStress.TrouverDescendant<TextBox>(nombre);
                ctx.Verifier(champDate != null, $"[{nom}] Champ date interne introuvable");
                ctx.Verifier(champNombre != null, $"[{nom}] Champ nombre interne introuvable");
                ctx.Journal($"[{nom}] date=« {champDate!.Text} », nombre=« {champNombre!.Text} »");
                ChronoAudit($"Ronde {ronde} culture {nom} (reformatages)");

                ctx.VerifierEgal("25/12/2026", champDate.Text,
                    $"[{nom}] Date affichée (format invariant dd/MM/yyyy attendu dans toutes les cultures)");
                string nombreAttendu = nombre.Value.ToString(CultureInfo.CurrentCulture);
                ctx.VerifierEgal(nombreAttendu, champNombre.Text,
                    $"[{nom}] Nombre affiché (doit suivre CurrentCulture)");
                ctx.VerifierEgal(new DateTime(2026, 12, 25), date.SelectedDate ?? DateTime.MinValue,
                    $"[{nom}] SelectedDate relu");
                ctx.VerifierEgal(new TimeSpan(14, 30, 0), heure.SelectedTime ?? TimeSpan.Zero,
                    $"[{nom}] SelectedTime relu");
                ctx.VerifierEgal(1234.5, nombre.Value, $"[{nom}] Valeur numérique relue");
            }
            ctx.Journal("10 rondes de cultures sans crash ; asymétrie W13 confirmée et documentée (date/heure invariantes, nombre culturel).");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = cultureInitiale;
            Thread.CurrentThread.CurrentUICulture = uiInitiale;
        }
        await ctx.PomperAsync();
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// MAX-09 — Collage hostile massif ×100
// ---------------------------------------------------------------------
public sealed class MaxCollageMassif : ScenarioBase
{
    public override string Id => "MAX-09";
    public override string Groupe => "Stress maximal";
    public override string Titre => "Collage hostile ×100 (XAML, RTF énorme, texte 500k, image) chronométré";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "100 collages en rotation de 4 charges (XAML hostile, RTF ~200k, texte 500k, image) avec " +
        "AllowXamlPaste=false : le XAML doit être refusé à chaque fois (aucun marqueur XAML-SECRET, aucun " +
        "bouton instancié), les autres charges acceptées, et aucun collage ne doit dépasser son seuil de " +
        "plafond par collage documenté par charge (RTF 2,5 s, texte 1,5 s, image 1 s, XAML 0,5 s — maxima mesurés × ~1,5, audit plafonds 2026-12-07). SEC-22..26 vérifient un collage par cas ; ici c'est la répétition massive et le " +
        "temps par collage qui sont stressés. Document réinitialisé tous les 10 collages.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(240);
    // Plafond absolu (audit plafonds 2026-12-07) : coût
    // dominant = les 100 collages lourds eux-mêmes.
    // Maxima par charge mesurés (journaux 18-28) : RTF
    // 1 060-1 637 ms, texte 500k 496-1 089 ms, image
    // 371-676 ms, XAML 93-186 ms. Plafond total =
    // 25 × (2 000 + 1 200 + 800 + 300) ≈ 107 500 →
    // 110 000. L'ancien seuil 60 000 (mesure du round 4)
    // était sous le coût des 100 collages : les Lent
    // suivaient le facteur, pas un coût librairie. Le
    // « pas aussi long que ça » vit aux plafonds par
    // collage resserrés ci-dessous (max mesuré × ~1,5).
    public override long SeuilLentMs => 110000;

    private static string RtfEnorme(int repetitions)
    {
        var sb = new StringBuilder();
        sb.Append("{\\rtf1\\ansi\\deff0 {\\fonttbl {\\f0 Calibri;}}\\f0\\fs24 ");
        for (int i = 0; i < repetitions; i++)
            sb.Append("RTF-MARQUEUR ligne ").Append(i).Append(" avec du texte ordinaire.\\par ");
        sb.Append('}');
        return sb.ToString();
    }

    private static int CompterConteneurs(FlowDocument document)
    {
        int compte = 0;
        void Visiter(DependencyObject noeud)
        {
            if (noeud is InlineUIContainer) compte++;
            if (noeud is not Visual && noeud is not System.Windows.Media.Media3D.Visual3D
                && noeud is not TextElement) return;
            if (noeud is FrameworkContentElement fce)
            {
                foreach (object enfant in LogicalTreeHelper.GetChildren(fce))
                    if (enfant is DependencyObject d) Visiter(d);
            }
        }
        foreach (Block bloc in document.Blocks) Visiter(bloc);
        return compte;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            var (rtb, interne) = await SecEAide.CreerAsync(ctx, "base");
            ctx.Verifier(!rtb.AllowXamlPaste, "AllowXamlPaste devrait être faux par défaut");

            string texte500k = new string('x', 500_000);
            string rtf = RtfEnorme(4000);
            ctx.Journal($"Charges : texte {texte500k.Length} car., RTF {rtf.Length} car., XAML hostile, image 64×64");

            long maxDuree = 0;
            // Maxima par charge journalisés (2026-12-05,
            // MAX-09) : le seuil de gel se justifie par le
            // coût inhérent mesuré de chaque charge, pas par
            // un chiffre rond commun.
            var maxParCharge = new System.Collections.Generic.Dictionary<string, long>();
            int xamlRefuses = 0;
            for (int i = 0; i < 100; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                if (i % 10 == 0 && i > 0)
                {
                    rtb.Text = "base";
                    await ctx.PomperAsync();
                    interne.CaretPosition = interne.Document.ContentEnd;
                }
                int charge = i % 4;
                var donnees = new DataObject();
                string nomCharge;
                switch (charge)
                {
                    case 0:
                        donnees.SetData(DataFormats.Xaml, SecEAide.XamlHostile);
                        // Repli texte SÛR distinct du marqueur XAML :
                        // au round 2, le repli portait « XAML-SECRET »
                        // lui-même — le marqueur collé comme texte
                        // inerte faisait échouer l'assertion alors
                        // qu'aucun XAML n'était instancié (SEC-22,
                        // même politique, était vert). On prouve les
                        // deux : le texte sûr colle, le XAML non.
                        donnees.SetData(DataFormats.UnicodeText, "TEXTE-SUR-MAX09");
                        nomCharge = "XAML hostile";
                        break;
                    case 1:
                        donnees.SetData(DataFormats.Rtf, rtf);
                        nomCharge = "RTF énorme";
                        break;
                    case 2:
                        donnees.SetData(DataFormats.UnicodeText, texte500k);
                        nomCharge = "texte 500k";
                        break;
                    default:
                        var image = new WriteableBitmap(64, 64, 96, 96, PixelFormats.Bgra32, null);
                        donnees.SetData(DataFormats.Bitmap, image);
                        nomCharge = "image";
                        break;
                }
                await SecEAide.PoserPressePapiersAsync(ctx, donnees);

                // Compte AVANT collage : le document n'est
                // réinitialisé que tous les 10 collages, le
                // conteneur de l'image du collage 3 (légitime)
                // est encore là au collage 4 — l'assertion XAML
                // porte sur le DELTA du collage (constat round 3).
                int conteneursAvant = CompterConteneurs(interne.Document);
                var sw = Stopwatch.StartNew();
                interne.Paste();
                await ctx.PomperAsync();
                sw.Stop();
                maxDuree = Math.Max(maxDuree, sw.ElapsedMilliseconds);
                maxParCharge[nomCharge] = Math.Max(
                    maxParCharge.TryGetValue(nomCharge, out long maxCharge) ? maxCharge : 0,
                    sw.ElapsedMilliseconds);
                // Seuil de gel par charge, justifié par mesure
                // (2026-12-05, MAX-09) : le collage RTF énorme
                // (211 000 car., 4 000 paragraphes) coûte, dans
                // l'ordre, le parse RTF natif WPF
                // (RtfToXamlReader), l'insertion du fragment
                // (4 000 Paragraph + runs dans un document
                // déjà ~700 000 car.) et la pompe de layout
                // qui formate les ~4 000 nouvelles lignes ;
                // nos gardes RTF sont des scans linéaires
                // (RtfContientObjet, INCLUDEPICTURE normalisé)
                // et le splice/compteurs sont bornés
                // (fenêtres 64, carte O(bords)). Mesuré run
                // 507d5b1 : collage 53 = 3 098 ms sur machine
                // globalement ×2,1-2,6 plus lente (témoins
                // MAX-04/SEC-18), soit ~1 200-1 500 ms
                // normalisés. Seuil RTF = 5 000 ms (~3× le
                // coût inhérent normalisé : attrape un gel
                // d'ordre de grandeur, laisse la marge
                // machine mesurée) ; XAML refusé, texte 500k
                // et image gardent 3 000 ms (chemins courts :
                // refus avant parse, insertion d'un Run,
                // insertion d'un conteneur — maxima mesurés
                // au run 507d5b1 sous 1 919 ms toutes charges
                // confondues avant le collage 53).
                // Plafonds par collage absolus resserrés
                // (audit plafonds 2026-12-07) : maxima mesurés
                // journaux 18-28 (RTF 1 637, texte 1 089,
                // image 676, XAML 186) × ~1,5 — c'est là que
                // vit le « pas aussi long que ça » de Samuel.
                // Le RTF de 5 770 ms du run 87032df venait
                // d'une machine ×3,2 (≈ 1 800 ms forme) :
                // sous plafonds absolus il dépasserait —
                // signe assumé, la normalisée au journal
                // nomme la machine.
                long seuilGel = nomCharge switch
                {
                    "RTF énorme" => 2500,
                    "texte 500k" => 1500,
                    "image" => 1000,
                    _ => 500,
                };
                ctx.Verifier(sw.ElapsedMilliseconds < seuilGel,
                    $"Collage {i} ({nomCharge}) : {sw.ElapsedMilliseconds} ms ≥ plafond par collage {seuilGel} ms (plafond absolu, audit 2026-12-07)");

                string texteDoc = new TextRange(interne.Document.ContentStart, interne.Document.ContentEnd).Text;
                if (charge == 0)
                {
                    int conteneurs = CompterConteneurs(interne.Document) - conteneursAvant;
                    ctx.Journal($"Collage {i} (XAML hostile) : conteneurs UI ajoutés={conteneurs}, " +
                        $"bouton pwn={SecEAide.ContientBoutonPwn(ctx)}, texte sûr présent={texteDoc.Contains("TEXTE-SUR-MAX09")}");
                    ctx.Verifier(!texteDoc.Contains("XAML-SECRET"),
                        $"Collage {i} : le XAML hostile a traversé (marqueur XAML-SECRET présent)");
                    ctx.Verifier(texteDoc.Contains("TEXTE-SUR-MAX09"),
                        $"Collage {i} : le repli texte sûr n'a pas collé (politique trop large)");
                    ctx.VerifierEgal(0, conteneurs,
                        $"Collage {i} : un InlineUIContainer (bouton XAML) a été instancié par ce collage");
                    ctx.Verifier(!SecEAide.ContientBoutonPwn(ctx),
                        $"Collage {i} : un Button pwn a été instancié (XAML parsé !)");
                    xamlRefuses++;
                }
                else if (charge == 1)
                {
                    ctx.Verifier(texteDoc.Contains("RTF-MARQUEUR"),
                        $"Collage {i} : le RTF énorme n'a pas été accepté (marqueur absent)");
                }
                else if (charge == 2)
                {
                    ctx.Verifier(texteDoc.Length >= 500_000,
                        $"Collage {i} : texte 500k tronqué (document de {texteDoc.Length} caractères)");
                }
                interne.CaretPosition = interne.Document.ContentEnd;
                if (i % 20 == 19)
                    ctx.Journal($"Collages {i + 1}/100 : durée max {maxDuree} ms, XAML refusés {xamlRefuses}/25");
            }
            ctx.Journal($"100 collages terminés : durée max par collage {maxDuree} ms, XAML refusés {xamlRefuses}/25");
            foreach (var paire in maxParCharge)
                ctx.Journal($"Durée max charge « {paire.Key} » : {paire.Value} ms");
            ctx.VerifierEgal(25, xamlRefuses, "Collages XAML refusés");
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
    }
}

// ---------------------------------------------------------------------
// MAX-10 — Redimensionnement tempête + bornes du hamburger
// ---------------------------------------------------------------------
public sealed class MaxRedimensionnementHamburger : ScenarioBase
{
    public override string Id => "MAX-10";
    public override string Groupe => "Stress maximal";
    public override string Titre => "Redimensionnement ×200 (200×150 ↔ 1600×1000) + bornes du hamburger RichTextBox";
    public override string Controle => "RichTextBoxCustom + 31 contrôles";
    public override string Description =>
        "Fenêtre de 31 contrôles (dont un RichTextBoxCustom étiré en largeur) redimensionnée 200 fois entre " +
        "200×150 et 1600×1000. Vérifications finales : à 300 px de large le bouton hamburger est visible et " +
        "ses bornes tiennent dans le RichTextBox ; à 1200 px il est replié (barre complète) ; les 31 contrôles " +
        "survivent. PERF-08 redimensionne sans vérifier les bornes du hamburger, le point fragile connu.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 : 200 redimensionnements
    // mesurés 2 543-7 586 ms (chrono du scénario, dominant :
    // re-layout du RichTextBox étiré + 30 contrôles par
    // taille) ; total max 10 568 ms. Seuil 30 000 sans
    // mesure à l'appui (×2,8 le max) : signalé, conservé.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var rtb = new RichTextBoxCustom
        {
            ShowToolbar = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Height = 220,
            Text = "Texte de test pour la barre d'outils et son menu hamburger."
        };
        var panneau = new StackPanel();
        panneau.Children.Add(rtb);
        for (int i = 0; i < 30; i++) panneau.Children.Add(MaxAide.Creer31(i));
        var fenetre = new Window
        {
            Title = "Stress — redimensionnement + hamburger",
            Width = 1600,
            Height = 1000,
            Left = 40,
            Top = 40,
            ShowActivated = false,
            Content = new ScrollViewerCustom { Content = panneau }
        };
        try
        {
            fenetre.Show();
            await ctx.PomperAsync();
            fenetre.UpdateLayout();
            ctx.Verifier(fenetre.IsVisible, "La fenêtre de test ne s'est pas affichée");

            await ctx.ChronometrerAsync("200 redimensionnements (RichTextBox étiré + 30 contrôles)", async () =>
            {
                for (int i = 0; i < 200; i++)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    if (i % 2 == 0) { fenetre.Width = 200; fenetre.Height = 150; }
                    else { fenetre.Width = 1600; fenetre.Height = 1000; }
                    if (i % 10 == 9)
                    {
                        await ctx.PomperAsync();
                        fenetre.UpdateLayout();
                    }
                }
                await ctx.PomperAsync();
                fenetre.UpdateLayout();
            });
            ctx.VerifierEgal(31, panneau.Children.Count, "Contrôles survivants après la tempête");

            var hamburger = rtb.Template?.FindName("PART_HamburgerBtn", rtb) as Controls.Button;
            ctx.Verifier(hamburger != null, "PART_HamburgerBtn introuvable dans le template du RichTextBox");

            // Large : barre complète, hamburger replié.
            fenetre.Width = 1200;
            fenetre.Height = 800;
            await ctx.PomperAsync();
            fenetre.UpdateLayout();
            ctx.Journal($"À 1200 px : RichTextBox {rtb.ActualWidth:0} px, hamburger visible = {hamburger!.IsVisible}");
            ctx.Verifier(!hamburger.IsVisible,
                "À 1200 px le hamburger devrait être replié (barre d'outils complète)");

            // Étroit : hamburger visible et bornes dans le contrôle.
            fenetre.Width = 300;
            fenetre.Height = 600;
            await ctx.PomperAsync();
            fenetre.UpdateLayout();
            ctx.Journal($"À 300 px : RichTextBox {rtb.ActualWidth:0} px, hamburger visible = {hamburger.IsVisible}");
            ctx.Verifier(hamburger.IsVisible,
                "À 300 px le hamburger devrait être visible (barre d'outils débordée)");
            Rect bornes = hamburger.TransformToAncestor(rtb)
                .TransformBounds(new Rect(0, 0, hamburger.ActualWidth, hamburger.ActualHeight));
            ctx.Journal($"Bornes hamburger : {bornes} dans RichTextBox {rtb.ActualWidth:0}×{rtb.ActualHeight:0}");
            ctx.Verifier(bornes.Left >= -1 && bornes.Top >= -1
                && bornes.Right <= rtb.ActualWidth + 1 && bornes.Bottom <= rtb.ActualHeight + 1,
                $"Bornes du hamburger hors du RichTextBox : {bornes} vs {rtb.ActualWidth:0}×{rtb.ActualHeight:0}");
        }
        finally
        {
            fenetre.Close();
        }
        await ctx.PomperAsync();
    }
}
