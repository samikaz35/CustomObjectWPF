using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 lot 5C — TabControlCustom, ScrollViewerCustom,
// ToastCustom : conversion XAML.
// TPL-15 : TabControl — parties natives (PART_SelectedContentHost,
//          TabPanel IsItemsHost), sélection affichée, style
//          d'onglet XAML (couleurs, chevauchement 1 px), précédence
//          ItemContainerStyle consommateur, placement 4 positions,
//          Néon sur PART_ContentBorder, fonds relayés.
// TPL-16 : ScrollViewer — parties natives (presenter + 2 barres),
//          Track déclaratif (pastille + zones de page), liaisons
//          des barres (largeur, opacité, Value, flèches, rayons),
//          cadre CornerRadius + détourage, relais molette logique
//          (propriétaire unique, relais au bout), filet
//          ConfigureScrollBarTrack sur template consommateur.
// TPL-17 : Toast — parties PART_, textes masqués si vides,
//          fermeture X (sans Click) et clic (Click + Closed),
//          progression (visibilité, ScaleX, couleurs), Type vs
//          pinceaux consommateurs, Néon, badge, empilement Show.
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution. Les scénarios établis qui couvrent déjà ces
// contrôles par leur comportement public (VAL-18 onglets,
// VAL-34 molette, VIE-12 empilement) ne référencent aucun ancien
// nom de partie : inchangés, ils restent le filet anti-régression.
// =====================================================================

/// <summary>Aides des scénarios Lot 5C (parties PART_, couleurs).</summary>
internal static class Lot5CAide
{
    /// <summary>Partie de template par nom PART_ (FindName sur le template appliqué).</summary>
    public static T? Partie<T>(Control controle, string nom) where T : DependencyObject
        => controle.Template?.FindName(nom, controle) as T;

    /// <summary>Vrai si le pinceau est un SolidColorBrush de la couleur donnée.</summary>
    public static bool Couleur(Brush? pinceau, Color couleur)
        => pinceau is SolidColorBrush uni && uni.Color == couleur;

    /// <summary>Conteneur TabItem à l'index donné (null si non réalisé).</summary>
    public static TabItem? Onglet(TabControlCustom onglets, int index)
        => onglets.ItemContainerGenerator.ContainerFromIndex(index) as TabItem;

    /// <summary>Border tabBorder du template d'un onglet.</summary>
    public static Border? BordOnglet(TabItem onglet)
        => onglet.Template?.FindName("tabBorder", onglet) as Border;
}

// =====================================================================
// TPL-15 — TabControlCustom : template XAML, parties natives, placement
// =====================================================================
public sealed class Tpl15TabControlTemplate : ScenarioBase
{
    public override string Id => "TPL-15";
    public override string Groupe => "Lot 5C v59";
    public override string Titre => "Template XAML : parties natives, sélection, placement 4 positions, précédence ItemContainerStyle";
    public override string Controle => "TabControlCustom";
    public override string Description =>
        "Le template XAML (BasedOn TabControl) expose PART_RootGrid, PART_TabPanel (TabPanel, " +
        "IsItemsHost), PART_ContentBorder et PART_SelectedContentHost (ContentSource SelectedContent) ; " +
        "la sélection s'affiche dans le host, les couleurs d'onglet et le chevauchement de 1 px suivent " +
        "les propriétés, un ItemContainerStyle consommateur (valeur locale ou Style) n'est jamais écrasé, " +
        "TabPosition re-docke la barre aux 4 positions (TabStripPlacement synchronisée, onglets contre " +
        "le contenu), le Néon est sur PART_ContentBorder sans toucher au presenter.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var contenus = new[] { "Contenu 0", "Contenu 1", "Contenu 2" }
            .Select(t => new TextBlock { Text = t }).ToArray();
        var onglets = new TabControlCustom { Width = 520, Height = 320 };
        for (int i = 0; i < 3; i++)
            onglets.Items.Add(new TabItem { Header = $"Onglet {i}", Content = contenus[i] });
        ctx.Zone.Children.Add(onglets);
        await ctx.PomperAsync();
        onglets.UpdateLayout();
        await ctx.PomperAsync();

        Grid? racine = Lot5CAide.Partie<Grid>(onglets, "PART_RootGrid");
        TabPanel? panneau = Lot5CAide.Partie<TabPanel>(onglets, "PART_TabPanel");
        Border? bordContenu = Lot5CAide.Partie<Border>(onglets, "PART_ContentBorder");
        ContentPresenter? host = Lot5CAide.Partie<ContentPresenter>(onglets, "PART_SelectedContentHost");
        Exiger(racine != null && panneau != null && bordContenu != null && host != null,
            "Une partie PART_ du template XAML est introuvable (template non appliqué ?).");
        if (racine == null || panneau == null || bordContenu == null || host == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        // Contrat natif : host nommé + ContentSource, TabPanel hôte d'items.
        Exiger(host.ContentSource == "SelectedContent",
            $"PART_SelectedContentHost.ContentSource = « {host.ContentSource} », attendu SelectedContent");
        Exiger((bool)panneau.GetValue(Panel.IsItemsHostProperty), "PART_TabPanel : IsItemsHost faux (les onglets ne s'afficheraient pas)");
        Exiger(Panel.GetZIndex(panneau) == 1, $"PART_TabPanel ZIndex = {Panel.GetZIndex(panneau)}, attendu 1 (chevauchement)");

        // Sélection affichée dans le host.
        onglets.SelectedIndex = 1;
        await ctx.PomperAsync();
        Exiger(ReferenceEquals(host.Content, contenus[1]),
            $"Sélection 1 : host.Content = {host.Content}, attendu le contenu de l'onglet 1");
        onglets.SelectedIndex = 2;
        await ctx.PomperAsync();
        Exiger(ReferenceEquals(host.Content, contenus[2]),
            $"Sélection 2 : host.Content = {host.Content}, attendu le contenu de l'onglet 2");

        // Style d'onglet par défaut : posé par le style (source Style).
        Exiger(onglets.ItemContainerStyle != null, "ItemContainerStyle par défaut absent (setter du style XAML ?)");
        // Correctif 2026-12-04 : le style par défaut est le style de
        // THÈME (DefaultStyleKey -> Generic.xaml) : sa source de
        // valeur est DefaultStyle, pas Style (réservé aux styles
        // explicites/implicites de ressources). On accepte les deux :
        // ce qui compte est que le setter s'applique sans valeur locale.
        BaseValueSource sourceIcs = DependencyPropertyHelper.GetValueSource(onglets, ItemsControl.ItemContainerStyleProperty).BaseValueSource;
        Exiger(sourceIcs == BaseValueSource.DefaultStyle || sourceIcs == BaseValueSource.Style,
            $"ItemContainerStyle par défaut : source {sourceIcs}, attendu DefaultStyle/Style (le setter du style par défaut ne s'applique pas)");

        // Couleurs d'onglet + chevauchement (position Top).
        onglets.SelectedIndex = 0;
        onglets.SelectedTabBackground = Brushes.LimeGreen;
        onglets.UnselectedTabBackground = Brushes.Orange;
        await ctx.PomperAsync();
        onglets.UpdateLayout();
        TabItem? onglet0 = Lot5CAide.Onglet(onglets, 0);
        TabItem? onglet1 = Lot5CAide.Onglet(onglets, 1);
        Border? bord0 = onglet0 != null ? Lot5CAide.BordOnglet(onglet0) : null;
        Border? bord1 = onglet1 != null ? Lot5CAide.BordOnglet(onglet1) : null;
        Exiger(bord0 != null && bord1 != null, "tabBorder introuvable dans le template d'onglet");
        if (bord0 != null && bord1 != null && onglet0 != null)
        {
            Exiger(Lot5CAide.Couleur(bord0.Background, Colors.LimeGreen),
                $"Onglet sélectionné : fond {bord0.Background}, attendu LimeGreen (SelectedTabBackground)");
            Exiger(Lot5CAide.Couleur(bord1.Background, Colors.Orange),
                $"Onglet non sélectionné : fond {bord1.Background}, attendu Orange (UnselectedTabBackground)");
            Exiger(onglet0.Margin.Bottom == -1,
                $"Onglet sélectionné (Top) : Margin.Bottom = {onglet0.Margin.Bottom}, attendu -1 (chevauchement)");
            Exiger(bord0.BorderThickness.Bottom == 0,
                $"Onglet sélectionné (Top) : bordure bas = {bord0.BorderThickness.Bottom}, attendu 0 (incrusté)");
        }

        // Fonds relayés : contenu (ContentBackground sinon Background), barre (TabBackground).
        // Piège TPL-15 (nuit 2026-12-08, journaux 84-89 : repli
        // Background mort, ContentBackground direct vivant) :
        // journalise l'état du MultiBinding de PART_ContentBorder
        // aux deux poses — statut de chaque binding enfant,
        // sources de valeur, valeurs lues. Assertions inchangées.
        void PiegeTpl15(string moment)
        {
            var multi = BindingOperations.GetMultiBindingExpression(bordContenu, Border.BackgroundProperty);
            string enfants = multi == null ? "aucune expression MultiBinding"
                : string.Join(" ; ", multi.BindingExpressions.Select((e, i) =>
                    $"enfant {i} statut {e.Status} chemin {(e.ParentBindingBase as Binding)?.Path?.Path ?? "?"}"));
            ValueSource srcBord = DependencyPropertyHelper.GetValueSource(bordContenu, Border.BackgroundProperty);
            ValueSource srcFond = DependencyPropertyHelper.GetValueSource(onglets, Control.BackgroundProperty);
            ctx.Journal($"PIEGE-TPL15 {moment} : Background contrôle [{onglets.Background}] (source {srcFond.BaseValueSource}, expression {srcFond.IsExpression}) ; " +
                $"ContentBackground [{onglets.ContentBackground}] ; fond bord [{bordContenu.Background}] (source {srcBord.BaseValueSource}, expression {srcBord.IsExpression}) ; " +
                $"MultiBinding statut {multi?.Status.ToString() ?? "null"} ; {enfants}");
        }
        onglets.Background = Brushes.Yellow;
        await ctx.PomperAsync();
        PiegeTpl15("après Background=Yellow");
        Exiger(Lot5CAide.Couleur(bordContenu.Background, Colors.Yellow),
            $"Contenu sans ContentBackground : fond {bordContenu.Background}, attendu Yellow (repli Background)");
        onglets.ContentBackground = Brushes.Blue;
        onglets.TabBackground = Brushes.LightBlue;
        await ctx.PomperAsync();
        PiegeTpl15("après ContentBackground=Blue");
        Exiger(Lot5CAide.Couleur(bordContenu.Background, Colors.Blue),
            $"Contenu avec ContentBackground : fond {bordContenu.Background}, attendu Blue");
        Exiger(Lot5CAide.Couleur(panneau.Background, Colors.LightBlue),
            $"Barre d'onglets : fond {panneau.Background}, attendu LightBlue (TabBackground)");

        // Néon sur PART_ContentBorder, presenter frère net.
        onglets.Neon = true;
        await ctx.PomperAsync();
        Exiger(bordContenu.Effect != null, "Neon : effet absent sur PART_ContentBorder");
        Exiger(host.Effect == null, "Neon : le presenter porte un effet (il doit rester net, frère du Border)");
        onglets.Neon = false;
        await ctx.PomperAsync();
        Exiger(bordContenu.Effect == null, "Neon éteint : effet encore présent sur PART_ContentBorder");

        // Filet triggers hérités (re-vérification 2026-12-06) : sous
        // Fluent, le style TabControl natif (hérité via BasedOn)
        // échange le Template selon TabStripPlacement Bottom/Left/
        // Right et pose une BorderThickness asymétrique. Notre style
        // repose template + cadre 1 par triggers correctifs : le
        // template doit rester LA MÊME instance aux 4 positions et
        // le cadre rester 1 (sous Aero2, aucun échange natif : mêmes
        // valeurs, le filet reste discriminant sous Fluent).
        ControlTemplate templateOnglets = onglets.Template;
        Exiger(onglets.Padding == new Thickness(2),
            $"Padding par défaut = {onglets.Padding}, attendu 2 (normalisé, indépendant du thème)");

        // Placement : 4 positions (dock + TabStripPlacement + géométrie contre le contenu).
        (TabPosition Position, Dock DockAttendu)[] placements =
        {
            (TabPosition.Top, Dock.Top), (TabPosition.Bottom, Dock.Bottom),
            (TabPosition.Left, Dock.Left), (TabPosition.Right, Dock.Right)
        };
        foreach ((TabPosition position, Dock dockAttendu) in placements)
        {
            onglets.TabPosition = position;
            await ctx.PomperAsync();
            onglets.UpdateLayout();
            await ctx.PomperAsync();
            Exiger(onglets.TabStripPlacement == dockAttendu,
                $"{position} : TabStripPlacement = {onglets.TabStripPlacement}, attendu {dockAttendu}");
            Exiger(ReferenceEquals(templateOnglets, onglets.Template),
                $"{position} : template échangé (trigger TabStripPlacement du thème non battu)");
            Exiger(onglets.BorderThickness == new Thickness(1),
                $"{position} : BorderThickness = {onglets.BorderThickness}, attendu 1 (cadre normalisé)");
            Exiger(DockPanel.GetDock(panneau) == dockAttendu,
                $"{position} : Dock de PART_TabPanel = {DockPanel.GetDock(panneau)}, attendu {dockAttendu}");
            Exiger(panneau.Margin == new Thickness(0),
                $"{position} : marge de la barre = {panneau.Margin}, attendu 0 (onglets contre le contenu)");
            Rect boiteBarre = V58Aide.BoiteDans(panneau, onglets);
            Rect boiteContenu = V58Aide.BoiteDans(bordContenu, onglets);
            ctx.Journal($"{position} : barre {boiteBarre}, contenu {boiteContenu}");
            bool contre = position switch
            {
                TabPosition.Top => boiteBarre.Bottom <= boiteContenu.Top + 2 && boiteBarre.Top < boiteContenu.Top,
                TabPosition.Bottom => boiteBarre.Top >= boiteContenu.Bottom - 2 && boiteBarre.Bottom > boiteContenu.Bottom,
                TabPosition.Left => boiteBarre.Right <= boiteContenu.Left + 2 && boiteBarre.Left < boiteContenu.Left,
                _ => boiteBarre.Left >= boiteContenu.Right - 2 && boiteBarre.Right > boiteContenu.Right
            };
            Exiger(contre, $"{position} : barre {boiteBarre} pas contre le contenu {boiteContenu}");
        }
        // Chevauchement en Left : marge droite -1 de l'onglet sélectionné.
        onglets.TabPosition = TabPosition.Left;
        onglets.SelectedIndex = 0;
        await ctx.PomperAsync();
        onglets.UpdateLayout();
        TabItem? ongletGauche = Lot5CAide.Onglet(onglets, 0);
        Exiger(ongletGauche != null && ongletGauche.Margin.Right == -1,
            $"Onglet sélectionné (Left) : Margin.Right = {ongletGauche?.Margin.Right}, attendu -1");
        onglets.TabPosition = TabPosition.Top;

        // Précédence : ItemContainerStyle consommateur en valeur locale (attribut XAML).
        var styleOngletConso = new Style(typeof(TabItem));
        styleOngletConso.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Red));
        var ongletsConso = new TabControlCustom { Width = 400, Height = 220, ItemContainerStyle = styleOngletConso };
        ongletsConso.Items.Add(new TabItem { Header = "Conso", Content = new TextBlock { Text = "X" } });
        ctx.Zone.Children.Add(ongletsConso);
        await ctx.PomperAsync();
        ongletsConso.UpdateLayout();
        Exiger(ReferenceEquals(ongletsConso.ItemContainerStyle, styleOngletConso),
            "ItemContainerStyle consommateur (valeur locale) écrasé par le style par défaut");
        TabItem? ongletConso = Lot5CAide.Onglet(ongletsConso, 0);
        Exiger(ongletConso != null && Lot5CAide.Couleur(ongletConso.Background, Colors.Red),
            $"Onglet consommateur : fond {ongletConso?.Background}, attendu Red (style consommateur appliqué)");

        // Précédence : setter de Style consommateur (BasedOn le style par défaut).
        if (onglets.TryFindResource(typeof(TabControlCustom)) is Style styleDefaut)
        {
            var styleConso = new Style(typeof(TabControlCustom)) { BasedOn = styleDefaut };
            styleConso.Setters.Add(new Setter(ItemsControl.ItemContainerStyleProperty, styleOngletConso));
            var ongletsStyle = new TabControlCustom { Width = 400, Height = 220, Style = styleConso };
            ongletsStyle.Items.Add(new TabItem { Header = "Style", Content = new TextBlock { Text = "Y" } });
            ctx.Zone.Children.Add(ongletsStyle);
            await ctx.PomperAsync();
            ongletsStyle.UpdateLayout();
            Exiger(ReferenceEquals(ongletsStyle.ItemContainerStyle, styleOngletConso),
                "ItemContainerStyle d'un Style consommateur écrasé par le style par défaut");
            Exiger(Lot5CAide.Partie<ContentPresenter>(ongletsStyle, "PART_SelectedContentHost") != null,
                "Style BasedOn : PART_SelectedContentHost absent (template par défaut perdu)");
        }
        else
        {
            ctx.Journal("⚠ Style par défaut introuvable via TryFindResource : précédence Style consommateur non prouvée ici (valeur locale prouvée ci-dessus).");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TPL-16 — ScrollViewerCustom : parties natives, Track XAML, molette
// =====================================================================
public sealed class Tpl16ScrollViewerTemplate : ScenarioBase
{
    public override string Id => "TPL-16";
    public override string Groupe => "Lot 5C v59";
    public override string Titre => "Template XAML : parties natives, Track déclaratif, relais molette, filet template consommateur";
    public override string Controle => "ScrollViewerCustom";
    public override string Description =>
        "Le template XAML (BasedOn ScrollViewer) expose PART_RootBorder, PART_RootGrid, PART_Corner, " +
        "PART_ScrollContentPresenter, PART_VerticalScrollBar et PART_HorizontalScrollBar (contrat natif) ; " +
        "chaque barre porte son PART_Track déclaratif (pastille Min 20 + zones de page), les liaisons " +
        "ScrollBar* (largeur, opacité, couleurs, flèches, rayons avec repli CornerRadius) suivent, " +
        "Value suit les offsets, le cadre CornerRadius détoure le contenu, la molette garde son arbitrage " +
        "(propriétaire unique, relais au bout), et un template consommateur sans pastille est complété " +
        "par le filet ConfigureScrollBarTrack.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 215-734 ms ; attente délibérée 150 ms. Dominant à
    // nommer au prochain run : phases template (track,
    // liaisons, rayons, molette, template consommateur) —
    // chronos de section ajoutés ci-dessous. Seuil 10 000
    // sans mesure à l'appui (×14 le max) : signalé,
    // conservé comme garde.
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
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var contenu = new Border { Width = 2000, Height = 2000, Background = Brushes.LightSteelBlue };
        var viewer = new ScrollViewerCustom
        {
            Width = 400, Height = 300, Content = contenu,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        ctx.Zone.Children.Add(viewer);
        await ctx.PomperAsync();
        viewer.UpdateLayout();
        await ctx.PomperAsync();

        Border? racine = Lot5CAide.Partie<Border>(viewer, "PART_RootBorder");
        Grid? grille = Lot5CAide.Partie<Grid>(viewer, "PART_RootGrid");
        Rectangle? coin = Lot5CAide.Partie<Rectangle>(viewer, "PART_Corner");
        ScrollContentPresenter? presentateur = Lot5CAide.Partie<ScrollContentPresenter>(viewer, "PART_ScrollContentPresenter");
        ScrollBar? barreV = Lot5CAide.Partie<ScrollBar>(viewer, "PART_VerticalScrollBar");
        ScrollBar? barreH = Lot5CAide.Partie<ScrollBar>(viewer, "PART_HorizontalScrollBar");
        Exiger(racine != null && grille != null && coin != null && presentateur != null && barreV != null && barreH != null,
            "Une partie PART_ du template XAML est introuvable (template non appliqué ?).");
        if (racine == null || presentateur == null || barreV == null || barreH == null || coin == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        Exiger(ReferenceEquals(presentateur.Content, contenu), "PART_ScrollContentPresenter : Content ≠ contenu posé");
        Exiger(barreV.Orientation == Orientation.Vertical && barreH.Orientation == Orientation.Horizontal,
            $"Orientations : V={barreV.Orientation}, H={barreH.Orientation}, attendu Vertical/Horizontal");
        Exiger(barreV.Visibility == Visibility.Visible && barreH.Visibility == Visibility.Visible,
            $"Barres : V={barreV.Visibility}, H={barreH.Visibility}, attendu Visible (contenu 2000x2000)");

        ChronoAudit("Création + premier layout du ScrollViewer");
        // Track déclaratif des deux barres.
        Track? trackV = barreV.Template?.FindName("PART_Track", barreV) as Track;
        Track? trackH = barreH.Template?.FindName("PART_Track", barreH) as Track;
        Exiger(trackV != null && trackH != null, "PART_Track introuvable dans un template de barre");
        if (trackV != null && trackH != null)
        {
            Exiger(trackV.Thumb != null && trackV.DecreaseRepeatButton != null && trackV.IncreaseRepeatButton != null,
                "Track vertical : pastille ou zones de page absentes (Track déclaratif incomplet)");
            Exiger(trackH.Thumb != null && trackH.DecreaseRepeatButton != null && trackH.IncreaseRepeatButton != null,
                "Track horizontal : pastille ou zones de page absentes");
            Exiger(trackV.IsDirectionReversed && !trackH.IsDirectionReversed,
                $"IsDirectionReversed : V={trackV.IsDirectionReversed}, H={trackH.IsDirectionReversed}, attendu True/False");
            Exiger(trackV.Thumb!.MinHeight == 20 && trackH.Thumb!.MinWidth == 20,
                $"Pastilles : MinHeight V={trackV.Thumb!.MinHeight}, MinWidth H={trackH.Thumb!.MinWidth}, attendu 20/20");
            Exiger(trackV.DecreaseRepeatButton!.Command == ScrollBar.PageUpCommand
                && trackV.IncreaseRepeatButton!.Command == ScrollBar.PageDownCommand,
                "Zones de page verticales : commandes ≠ PageUp/PageDown");
        }

        // Liaisons des barres : largeur, opacité, couleurs, coin.
        viewer.ScrollBarWidth = 20;
        viewer.ScrollBarOpacity = 0.5;
        viewer.ScrollBarThumbBrush = Brushes.Lime;
        viewer.ScrollBarTrackBrush = Brushes.Pink;
        await ctx.PomperAsync();
        viewer.UpdateLayout();
        Exiger(barreV.Width == 20 && barreH.Height == 20,
            $"ScrollBarWidth=20 : V.Width={barreV.Width}, H.Height={barreH.Height}, attendu 20/20");
        Exiger(Math.Abs(barreV.Opacity - 0.5) < 0.001 && Math.Abs(barreH.Opacity - 0.5) < 0.001,
            $"ScrollBarOpacity=0.5 : V={barreV.Opacity}, H={barreH.Opacity}");
        Exiger(Lot5CAide.Couleur(coin.Fill, Colors.Pink),
            $"PART_Corner : fond {coin.Fill}, attendu Pink (ScrollBarTrackBrush)");
        Border? bordPastille = trackV?.Thumb?.Template?.FindName("thumbBorder", trackV.Thumb) as Border;
        Exiger(bordPastille != null && Lot5CAide.Couleur(bordPastille.Background, Colors.Lime),
            $"Pastille : fond {bordPastille?.Background}, attendu Lime (ScrollBarThumbBrush)");

        // Rayons : CornerRadius du viewer pilote tant que la spécifique n'est pas posée.
        viewer.CornerRadius = new CornerRadius(9);
        await ctx.PomperAsync();
        viewer.UpdateLayout();
        Exiger(racine.CornerRadius == new CornerRadius(9), $"PART_RootBorder CornerRadius = {racine.CornerRadius}, attendu 9");
        Exiger(racine.Clip != null, "CornerRadius=9 : détourage (Clip) absent sur PART_RootBorder");
        Exiger(bordPastille != null && bordPastille.CornerRadius == new CornerRadius(9),
            $"Pastille sans ScrollBarCornerRadius posé : coins {bordPastille?.CornerRadius}, attendu 9 (repli cadre)");
        viewer.ScrollBarCornerRadius = new CornerRadius(3);
        await ctx.PomperAsync();
        Exiger(bordPastille != null && bordPastille.CornerRadius == new CornerRadius(3),
            $"Pastille avec ScrollBarCornerRadius=3 : coins {bordPastille?.CornerRadius}, attendu 3 (spécifique gagne)");
        viewer.CornerRadius = new CornerRadius(0);
        await ctx.PomperAsync();
        Exiger(racine.Clip == null, "CornerRadius=0 : Clip encore présent (attendu null)");

        ChronoAudit("Track + liaisons + rayons");
        // Value suit l'offset (OneWay), Maximum = ScrollableHeight.
        viewer.ScrollToVerticalOffset(500);
        await ctx.PomperAsync();
        Exiger(Math.Abs(barreV.Value - 500) < 0.5, $"Barre verticale Value = {barreV.Value}, attendu 500 après ScrollToVerticalOffset");
        Exiger(Math.Abs(barreV.Maximum - viewer.ScrollableHeight) < 0.5,
            $"Barre verticale Maximum = {barreV.Maximum}, attendu ScrollableHeight {viewer.ScrollableHeight}");
        viewer.ScrollToVerticalOffset(0);

        // Flèches : masquées par défaut, visibles sur demande.
        RepeatButton? flecheHaut = ValAide.TrouverTous<RepeatButton>(barreV).FirstOrDefault(b => b.Command == ScrollBar.LineUpCommand);
        Exiger(flecheHaut != null, "Flèche LineUp introuvable dans la barre verticale");
        if (flecheHaut != null)
        {
            Exiger(flecheHaut.Visibility == Visibility.Collapsed,
                $"ShowArrowButtons=false : flèche {flecheHaut.Visibility}, attendu Collapsed");
            viewer.ShowArrowButtons = true;
            await ctx.PomperAsync();
            Exiger(flecheHaut.Visibility == Visibility.Visible,
                $"ShowArrowButtons=true : flèche {flecheHaut.Visibility}, attendu Visible");
            viewer.ShowArrowButtons = false;
        }

        // Relais molette (logique inchangée) : imbriqué d'abord, relais au bout.
        var page = new ScrollViewerCustom { Height = 300, Width = 500 };
        var contenuPage = new StackPanel();
        page.Content = contenuPage;
        var imbrique = new ScrollViewerCustom
        {
            Height = 200, Width = 300,
            Content = new Border { Height = 1500, Background = Brushes.LightBlue }
        };
        contenuPage.Children.Add(imbrique);
        contenuPage.Children.Add(new Border { Height = 3000, Background = Brushes.LightGray });
        ctx.Zone.Children.Add(page);
        await ctx.PomperAsync();
        page.UpdateLayout();
        await ctx.PomperAsync();
        V58Aide.LeverMolettePreview((UIElement)imbrique.Content, -120);
        await ctx.PomperAsync();
        Exiger(imbrique.VerticalOffset > 0 && page.VerticalOffset == 0,
            $"Molette imbriqué : offsets imbriqué {imbrique.VerticalOffset}/page {page.VerticalOffset}, attendu imbriqué seul");
        imbrique.ScrollToVerticalOffset(imbrique.ScrollableHeight);
        await ctx.PomperAsync();
        V58Aide.LeverMolettePreview((UIElement)imbrique.Content, -120);
        await ctx.PomperAsync();
        Exiger(page.VerticalOffset > 0,
            $"Molette imbriqué au bout : offset page {page.VerticalOffset}, attendu > 0 (relais)");
        ctx.Zone.Children.Remove(page);

        ChronoAudit("Valeur/Maximum + flèches + relais molette");
        // Filet : template consommateur avec PART_Track sans pastille.
        var viewerConso = new ScrollViewerCustom
        {
            Width = 320, Height = 240,
            Content = new Border { Height = 1200, Background = Brushes.LightYellow },
            Template = ConstruireTemplateConsommateur()
        };
        ctx.Zone.Children.Add(viewerConso);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(150);
        viewerConso.UpdateLayout();
        ScrollBar? barreConso = Lot5CAide.Partie<ScrollBar>(viewerConso, "PART_VerticalScrollBar");
        Track? trackConso = barreConso?.Template?.FindName("PART_Track", barreConso) as Track;
        Exiger(trackConso != null, "Template consommateur : PART_Track introuvable");
        if (trackConso != null)
        {
            Exiger(trackConso.Thumb != null && trackConso.DecreaseRepeatButton != null && trackConso.IncreaseRepeatButton != null,
                "Template consommateur : le filet n'a pas branché pastille/zones de page");
            Exiger(trackConso.Thumb!.Template != null,
                "Template consommateur : pastille du filet sans template (ressource ScrollBarThumbTemplate introuvable ?)");
            Exiger(trackConso.Thumb.MinHeight == 20,
                $"Template consommateur : MinHeight pastille = {trackConso.Thumb.MinHeight}, attendu 20");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }

    /// <summary>
    /// Template consommateur minimal : presenter natif + barre
    /// verticale dont le Track n'a aucune partie (le filet doit
    /// les brancher). Construit en code comme le ferait un
    /// template XAML d'application sans pastille déclarée.
    /// </summary>
    private static ControlTemplate ConstruireTemplateConsommateur()
    {
        var tp = new RelativeSource(RelativeSourceMode.TemplatedParent);

        var track = new FrameworkElementFactory(typeof(Track));
        track.Name = "PART_Track";
        track.SetValue(Track.OrientationProperty, Orientation.Vertical);
        track.SetValue(Track.IsDirectionReversedProperty, true);
        track.SetBinding(Track.MinimumProperty, new Binding("Minimum") { RelativeSource = tp });
        track.SetBinding(Track.MaximumProperty, new Binding("Maximum") { RelativeSource = tp });
        track.SetBinding(Track.ValueProperty, new Binding("Value") { RelativeSource = tp, Mode = BindingMode.TwoWay });
        track.SetBinding(Track.ViewportSizeProperty, new Binding("ViewportSize") { RelativeSource = tp });
        var templateBarre = new ControlTemplate(typeof(ScrollBar)) { VisualTree = track };

        var barre = new FrameworkElementFactory(typeof(ScrollBar));
        barre.Name = "PART_VerticalScrollBar";
        barre.SetValue(Grid.ColumnProperty, 1);
        barre.SetValue(ScrollBar.OrientationProperty, Orientation.Vertical);
        barre.SetValue(Control.TemplateProperty, templateBarre);
        barre.SetBinding(ScrollBar.ValueProperty, new Binding("VerticalOffset") { RelativeSource = tp, Mode = BindingMode.OneWay });
        barre.SetBinding(ScrollBar.MaximumProperty, new Binding("ScrollableHeight") { RelativeSource = tp });
        barre.SetBinding(ScrollBar.ViewportSizeProperty, new Binding("ViewportHeight") { RelativeSource = tp });
        barre.SetBinding(UIElement.VisibilityProperty, new Binding("ComputedVerticalScrollBarVisibility") { RelativeSource = tp });

        var presentateur = new FrameworkElementFactory(typeof(ScrollContentPresenter));
        presentateur.Name = "PART_ScrollContentPresenter";
        presentateur.SetBinding(ContentPresenter.ContentProperty, new Binding("Content") { RelativeSource = tp });
        presentateur.SetBinding(ScrollContentPresenter.CanContentScrollProperty, new Binding("CanContentScroll") { RelativeSource = tp });

        var grille = new FrameworkElementFactory(typeof(Grid));
        var colContenu = new FrameworkElementFactory(typeof(ColumnDefinition));
        colContenu.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        var colBarre = new FrameworkElementFactory(typeof(ColumnDefinition));
        colBarre.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        grille.AppendChild(colContenu);
        grille.AppendChild(colBarre);
        grille.AppendChild(presentateur);
        grille.AppendChild(barre);

        return new ControlTemplate(typeof(ScrollViewerCustom)) { VisualTree = grille };
    }
}

// =====================================================================
// TPL-17 — ToastCustom : parties, progression, fermeture, empilement
// =====================================================================
public sealed class Tpl17ToastTemplate : ScenarioBase
{
    public override string Id => "TPL-17";
    public override string Groupe => "Lot 5C v59";
    public override string Titre => "Template XAML : parties PART_, progression ScaleX, X vs clic, Type, badge, empilement Show";
    public override string Controle => "ToastCustom";
    public override string Description =>
        "Le template XAML expose PART_RootGrid, PART_GlowBorder, PART_TitleText, PART_MessageText, " +
        "PART_CloseButton, PART_ProgressTrack et PART_ProgressFill ; les lignes vides sont masquées, " +
        "le X ferme sans lever Click, le clic lève Click puis ferme, IsOpen pilote la visibilité par " +
        "trigger, la progression suit Duration (ScaleX décroissant, couleurs, hauteur, coins), Type " +
        "colore sans écraser un pinceau consommateur, le Néon est sur PART_GlowBorder, la pastille " +
        "Badge est ajoutée à PART_RootGrid, et l'empilement Show (écart 8 px) tient après conversion.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 772-1 230 ms ; attentes délibérées 700 ms (400 ms de
    // progression + 150 + 150 ms d'empilement). Dominant :
    // ces attentes ; le solde (phases template) est nommé
    // par les chronos ci-dessous. Seuil 10 000 sans mesure
    // à l'appui (×8 le max) : signalé, conservé.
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
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var toast = new ToastCustom { Title = "Titre", Message = "Message du toast", Duration = 10, IsOpen = true };
        ctx.Zone.Children.Add(toast);
        await ctx.PomperAsync();
        toast.UpdateLayout();
        await ctx.PomperAsync();

        Grid? racine = Lot5CAide.Partie<Grid>(toast, "PART_RootGrid");
        Border? fond = Lot5CAide.Partie<Border>(toast, "PART_GlowBorder");
        TextBlock? titre = Lot5CAide.Partie<TextBlock>(toast, "PART_TitleText");
        TextBlock? message = Lot5CAide.Partie<TextBlock>(toast, "PART_MessageText");
        Button? boutonX = Lot5CAide.Partie<Button>(toast, "PART_CloseButton");
        Border? piste = Lot5CAide.Partie<Border>(toast, "PART_ProgressTrack");
        Border? remplissage = Lot5CAide.Partie<Border>(toast, "PART_ProgressFill");
        Exiger(racine != null && fond != null && titre != null && message != null && boutonX != null && piste != null && remplissage != null,
            "Une partie PART_ du template XAML est introuvable (template non appliqué ?).");
        if (racine == null || fond == null || titre == null || message == null || boutonX == null || piste == null || remplissage == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        // Textes + visibilités pilotées en code.
        Exiger(titre.Text == "Titre" && titre.Visibility == Visibility.Visible,
            $"Titre : « {titre.Text} »/{titre.Visibility}, attendu Titre/Visible");
        Exiger(message.Text == "Message du toast" && message.Visibility == Visibility.Visible,
            $"Message : « {message.Text} »/{message.Visibility}, attendu texte/Visible");
        toast.Message = "";
        await ctx.PomperAsync();
        Exiger(message.Visibility == Visibility.Collapsed, $"Message vide : {message.Visibility}, attendu Collapsed");
        toast.Message = "Message du toast";
        toast.Title = "";
        await ctx.PomperAsync();
        Exiger(titre.Visibility == Visibility.Collapsed, $"Titre vide : {titre.Visibility}, attendu Collapsed");
        toast.Title = "Titre";
        await ctx.PomperAsync();

        ChronoAudit("Textes + visibilités pilotées");
        // Progression : visible (Duration 10, ouvert), ScaleX décroissant, liaisons.
        Exiger(piste.Visibility == Visibility.Visible, $"Progression : piste {piste.Visibility}, attendu Visible (Duration=10)");
        var echelle = remplissage.RenderTransform as ScaleTransform;
        Exiger(echelle != null, "Progression : RenderTransform du remplissage n'est pas un ScaleTransform (créé en code ?)");
        if (echelle != null)
        {
            double debut = echelle.ScaleX;
            Exiger(debut > 0.85 && debut <= 1.0, $"Progression : ScaleX initial {debut:0.00}, attendu ~1");
            await ctx.AttendreAsync(400);
            Exiger(echelle.ScaleX < debut, $"Progression : ScaleX {echelle.ScaleX:0.00} après 400 ms, attendu < {debut:0.00} (se vide)");
        }
        toast.ProgressBarBrush = Brushes.Red;
        toast.ProgressTrackBrush = Brushes.Blue;
        toast.ProgressBarHeight = 8;
        toast.ProgressBarCornerRadius = new CornerRadius(4);
        await ctx.PomperAsync();
        Exiger(Lot5CAide.Couleur(remplissage.Background, Colors.Red),
            $"Remplissage : fond {remplissage.Background}, attendu Red (ProgressBarBrush)");
        Exiger(Lot5CAide.Couleur(piste.Background, Colors.Blue),
            $"Piste : fond {piste.Background}, attendu Blue (ProgressTrackBrush, posé en code)");
        Exiger(piste.Height == 8 && piste.CornerRadius == new CornerRadius(4),
            $"Piste : Height={piste.Height}, coins={piste.CornerRadius}, attendu 8/4");
        toast.ProgressTrackBrush = null;
        await ctx.PomperAsync();
        Exiger(Lot5CAide.Couleur(piste.Background, Color.FromRgb(0xE5, 0xE5, 0xE5)),
            $"Piste sans ProgressTrackBrush : fond {piste.Background}, attendu #FFE5E5E5");
        toast.ShowProgressBar = false;
        await ctx.PomperAsync();
        Exiger(piste.Visibility == Visibility.Collapsed, $"ShowProgressBar=false : piste {piste.Visibility}, attendu Collapsed");
        toast.ShowProgressBar = true;
        toast.Duration = 0;
        await ctx.PomperAsync();
        Exiger(piste.Visibility == Visibility.Collapsed, $"Duration=0 : piste {piste.Visibility}, attendu Collapsed (rien à vider)");

        ChronoAudit("Progression (attente 400 ms incluse)");
        // Type colore, pinceau consommateur gagne.
        toast.Type = ToastType.Success;
        await ctx.PomperAsync();
        Exiger(Lot5CAide.Couleur(fond.Background, Color.FromRgb(0x2E, 0x7D, 0x32)),
            $"Type Success : fond {fond.Background}, attendu #FF2E7D32");
        toast.Background = Brushes.Purple;
        toast.Type = ToastType.Error;
        await ctx.PomperAsync();
        Exiger(Lot5CAide.Couleur(fond.Background, Colors.Purple),
            $"Background consommateur + Type Error : fond {fond.Background}, attendu Purple (consommateur gagne)");

        // Néon sur le fond, texte net.
        toast.Neon = true;
        await ctx.PomperAsync();
        Exiger(fond.Effect != null, "Neon : effet absent sur PART_GlowBorder");
        Exiger(titre.Effect == null && message.Effect == null, "Neon : un texte porte un effet (doit rester net)");
        toast.Neon = false;
        await ctx.PomperAsync();
        Exiger(fond.Effect == null, "Neon éteint : effet encore présent");

        // Badge ajouté en code à la grille racine.
        toast.BadgeText = "3";
        await ctx.PomperAsync();
        Border? pastille = racine.Children.OfType<Border>().LastOrDefault(b => !ReferenceEquals(b, fond));
        Exiger(pastille != null && pastille.Visibility == Visibility.Visible,
            "Badge : pastille absente ou masquée dans PART_RootGrid avec BadgeText=3");
        toast.BadgeText = null;
        await ctx.PomperAsync();
        Exiger(pastille != null && pastille.Visibility == Visibility.Collapsed,
            $"Badge null : pastille {pastille?.Visibility}, attendu Collapsed");

        // X masqué sur demande, désactivé estompé.
        toast.ShowCloseButton = false;
        await ctx.PomperAsync();
        Exiger(boutonX.Visibility == Visibility.Collapsed, $"ShowCloseButton=false : X {boutonX.Visibility}, attendu Collapsed");
        toast.ShowCloseButton = true;
        toast.IsEnabled = false;
        await ctx.PomperAsync();
        Exiger(Math.Abs(racine.Opacity - 0.5) < 0.001, $"Désactivé : opacité racine {racine.Opacity}, attendu 0.5");
        toast.IsEnabled = true;
        await ctx.PomperAsync();

        ChronoAudit("Type, néon, badge, X masqué/désactivé");
        // Fermeture par le X : Closed sans Click, grille masquée par trigger.
        int clics = 0, fermetures = 0;
        toast.Click += (_, _) => clics++;
        toast.Closed += (_, _) => fermetures++;
        boutonX.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ctx.PomperAsync();
        Exiger(!toast.IsOpen && fermetures == 1 && clics == 0,
            $"X : IsOpen={toast.IsOpen}, Closed={fermetures}, Click={clics}, attendu fermé/1/0");
        Exiger(racine.Visibility == Visibility.Collapsed, $"Fermé : grille {racine.Visibility}, attendu Collapsed (trigger IsOpen)");

        // Clic sur le toast : Click puis fermeture.
        toast.IsOpen = true;
        await ctx.PomperAsync();
        Exiger(racine.Visibility == Visibility.Visible, $"Rouvert : grille {racine.Visibility}, attendu Visible");
        racine.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.MouseLeftButtonDownEvent
        });
        await ctx.PomperAsync();
        Exiger(!toast.IsOpen && clics == 1 && fermetures == 2,
            $"Clic toast : IsOpen={toast.IsOpen}, Click={clics}, Closed={fermetures}, attendu fermé/1/2");

        ChronoAudit("Fermeture par le X + clic sur le toast");
        // Empilement Show après conversion (écart compact, fermeture du milieu).
        var hote = new Grid { Width = 500, Height = 400 };
        ctx.Zone.Children.Add(hote);
        await ctx.PomperAsync();
        ToastCustom.Show(hote, "Un", "Premier toast", ToastType.Info, 0);
        ToastCustom.Show(hote, "Deux", "Deuxième toast", ToastType.Success, 0);
        ToastCustom.Show(hote, "Trois", "Troisième toast", ToastType.Warning, 0);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(150);
        hote.UpdateLayout();
        List<ToastCustom> toasts = ValAide.TrouverTous<ToastCustom>(hote).Where(t => t.IsOpen).ToList();
        Exiger(toasts.Count == 3, $"Empilement : {toasts.Count} toasts ouverts, attendu 3");
        if (toasts.Count == 3)
        {
            Exiger(Lot5CAide.Partie<Button>(toasts[0], "PART_CloseButton") != null,
                "Toast Show : PART_CloseButton absent (template XAML non appliqué aux Show)");
            List<Rect> boites = toasts.Select(t => V58Aide.BoiteDans(t, hote)).OrderBy(r => r.Top).ToList();
            for (int i = 1; i < boites.Count; i++)
            {
                double ecart = boites[i].Top - boites[i - 1].Bottom;
                Exiger(ecart >= -1 && ecart <= 40,
                    $"Empilement rang {i} : écart {ecart:0.0} px, attendu compact (cible 8, aucun recouvrement)");
            }
            ToastCustom milieu = toasts.OrderBy(t => V58Aide.BoiteDans(t, hote).Top).ElementAt(1);
            milieu.IsOpen = false;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(150);
            List<ToastCustom> ouverts = toasts.Where(t => t.IsOpen).ToList();
            Exiger(ouverts.Count == 2, $"Fermeture milieu : {ouverts.Count} toasts ouverts, attendu 2");
            if (ouverts.Count == 2)
            {
                List<Rect> b2 = ouverts.Select(t => V58Aide.BoiteDans(t, hote)).OrderBy(r => r.Top).ToList();
                double ecart2 = b2[1].Top - b2[0].Bottom;
                Exiger(ecart2 >= -1 && ecart2 <= 40,
                    $"Pile après fermeture : écart {ecart2:0.0} px, attendu compact (redescente propre)");
            }
        }
        foreach (ToastCustom t in toasts) t.IsOpen = false;
        await ctx.PomperAsync();

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}
