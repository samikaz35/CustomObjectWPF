using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;
using StressTest.Models;

namespace StressTest.Models.Scenarios;

// v0.2.9 — patch suite au rapport v0.2.8 de Samuel (2026-12-29,
// 40 lignes couleur OK, 2 commentaires hors couleur).

public sealed class Dsg02PaginationNaturelle : ScenarioBase
{
    public override string Id => "DSG-02";
    public override string Groupe => "Designer";
    public override string Titre => "Pagination (v0.2.9) : largeur naturelle, curseur main boutons seulement";
    public override string Controle => "PaginationCustom";
    public override string Description =>
        "Sans Width ni alignement pose, dans une cellule large, le controle prend la largeur de ses boutons " +
        "(pas toute la carte) ; HorizontalAlignment=Stretch explicite et Width explicite gagnent toujours ; " +
        "curseur Hand sur les boutons actifs seulement, Arrow sur desactive/ellipsis/fond.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var hote = new Grid { Width = 800, Height = 120 };
        var pagination = new PaginationCustom { CurrentPage = 5, TotalPages = 12, MaxVisiblePages = 5 };
        hote.Children.Add(pagination);
        ctx.Zone.Children.Add(hote);
        await ctx.PomperAsync();
        hote.UpdateLayout();
        await ctx.PomperAsync();
        ctx.Journal($"DSG-02 : naturel ActualWidth={pagination.ActualWidth:F1} hote=800 align={pagination.HorizontalAlignment}");
        ctx.Verifier(pagination.ActualWidth > 0 && pagination.ActualWidth < 700,
            $"DSG-02 : largeur naturelle {pagination.ActualWidth:F1} prend la cellule (stretch survivant)");

        var boutons = new List<Button>();
        void Ramasser(DependencyObject racine)
        {
            int n = VisualTreeHelper.GetChildrenCount(racine);
            for (int i = 0; i < n; i++)
            {
                DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
                if (enfant is Button b) boutons.Add(b);
                Ramasser(enfant);
            }
        }
        Ramasser(pagination);
        ctx.Verifier(boutons.Count >= 5, $"DSG-02 : boutons introuvables ({boutons.Count})");
        foreach (Button b in boutons)
        {
            bool interagissable = b.IsEnabled && (b.Content?.ToString() != "…");
            ctx.Verifier(interagissable ? b.Cursor == Cursors.Hand : b.Cursor != Cursors.Hand,
                $"DSG-02 : curseur {b.Cursor} sur bouton '{b.Content}' IsEnabled={b.IsEnabled}");
        }
        ctx.Verifier(pagination.Cursor != Cursors.Hand, "DSG-02 : curseur main sur le fond du controle");

        pagination.HorizontalAlignment = HorizontalAlignment.Stretch;
        await ctx.PomperAsync();
        hote.UpdateLayout();
        ctx.Verifier(pagination.ActualWidth > 700,
            $"DSG-02 : Stretch explicite ignore, ActualWidth={pagination.ActualWidth:F1}");
        pagination.HorizontalAlignment = HorizontalAlignment.Left;
        pagination.Width = 600;
        pagination.Height = 80;
        await ctx.PomperAsync();
        hote.UpdateLayout();
        ctx.Verifier(Math.Abs(pagination.ActualWidth - 600) < 1 && Math.Abs(pagination.ActualHeight - 80) < 1,
            $"DSG-02 : taille explicite ignoree {pagination.ActualWidth:F1}x{pagination.ActualHeight:F1}");
        ctx.Journal("DSG-02 : naturel < cellule, Stretch/Width explicites gagnent, curseur boutons seulement");
    }
}

public sealed class Vie18DropdownPageCachee : ScenarioBase
{
    public override string Id => "VIE-18";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Dropdown (v0.2.9) : page cachee ferme la liste, molette page rendue";
    public override string Controle => "SearchBoxCustom, AutoCompleteBoxCustom";
    public override string Description =>
        "Liste de suggestions ouverte PAR CODE SANS FOCUS (limite nommee v0.2.10 : ce scenario ne prouve pas " +
        "la restauration de focus, couverte par VIE-19/VIE-20) puis conteneur passe Collapsed (changement de " +
        "page vitrine, pas Unloaded) : IsDropDownOpen retombe a faux pour SearchBox et AutoComplete et le " +
        "reaffichage ne rouvre pas sans geste.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var page = new StackPanel();
        var recherche = new SearchBoxCustom
        {
            Width = 320, Height = 42,
            ItemsSource = new[] { "Alpha", "Alpine", "Beta" },
        };
        var auto = new AutoCompleteBoxCustom
        {
            Width = 320, Height = 42,
            ItemsSource = new[] { "Alpha", "Alpine", "Beta" },
        };
        page.Children.Add(recherche);
        page.Children.Add(auto);
        ctx.Zone.Children.Add(page);
        await ctx.PomperAsync();
        page.UpdateLayout();

        recherche.IsDropDownOpen = true;
        auto.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Journal($"VIE-18 : ouvert search={recherche.IsDropDownOpen} auto={auto.IsDropDownOpen}");

        page.Visibility = Visibility.Collapsed;
        await ctx.PomperAsync();
        ctx.Verifier(!recherche.IsDropDownOpen,
            "VIE-18 : SearchBox liste survivante page cachee (capture molette)");
        ctx.Verifier(!auto.IsDropDownOpen,
            "VIE-18 : AutoComplete liste survivante page cachee (capture molette)");

        page.Visibility = Visibility.Visible;
        await ctx.PomperAsync();
        page.UpdateLayout();
        await ctx.PomperAsync();
        ctx.Verifier(!recherche.IsDropDownOpen && !auto.IsDropDownOpen,
            "VIE-18 : liste rouverte au reaffichage sans geste");
        ctx.Journal("VIE-18 : Collapsed ferme les listes, reaffichage sans reouverture");
    }
}
