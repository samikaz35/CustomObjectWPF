using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — Lot 3, intégration (coordonnateur).
//
// SEC-33 prouve les deux plafonds partagés posés dans Common.cs au
// Lot 3 (suggestion équipe B, RA5.8 — un seul endroit pour les 31
// contrôles) : NeonHelper borne le rayon de flou à 256 (un rayon
// fini énorme ne coûte plus un tampon démesuré) et BadgeHelper
// borne le texte AFFICHÉ du badge à 256 caractères (la valeur de
// BadgeText de l'hôte n'est jamais touchée).
// =====================================================================

public sealed class Sec33PlafondsPartages : ScenarioBase
{
    public override string Id => "SEC-33";
    public override string Groupe => "Sécurité";
    public override string Titre => "Lot 3 : plafonds partagés Néon (256) et BadgeText affiché (256)";
    public override string Controle => "Tous (NeonHelper, BadgeHelper)";
    public override string Description =>
        "NeonRadius énorme (1e9) : BlurRadius effectif borné à 256 ; rayon normal (20) inchangé ; " +
        "NaN retombe sur 20. BadgeText de 10 000 caractères : texte affiché borné à 256, valeur de la " +
        "propriété intacte ; badge court inchangé ; coupe sans casser une paire de substitution.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        var champ = new TextBoxCustom { Width = 320, Neon = true };
        panneau.Children.Add(champ);
        await ctx.PomperAsync();
        champ.UpdateLayout();

        // --- Néon : rayon énorme borné, rayon normal intact, NaN -> 20.
        champ.NeonRadius = 1e9;
        await ctx.PomperAsync();
        DropShadowEffect? effet = TrouverEffet(champ);
        ctx.Verifier(effet != null && effet.BlurRadius == 256.0,
            $"SEC-33 Néon : BlurRadius {effet?.BlurRadius} pour NeonRadius=1e9, attendu 256");

        champ.NeonRadius = 20.0;
        await ctx.PomperAsync();
        effet = TrouverEffet(champ);
        ctx.Verifier(effet != null && effet.BlurRadius == 20.0,
            $"SEC-33 Néon : BlurRadius {effet?.BlurRadius} pour NeonRadius=20, attendu 20");

        champ.NeonRadius = double.NaN;
        await ctx.PomperAsync();
        effet = TrouverEffet(champ);
        ctx.Verifier(effet != null && effet.BlurRadius == 20.0,
            $"SEC-33 Néon : BlurRadius {effet?.BlurRadius} pour NeonRadius=NaN, attendu 20 (défaut)");

        // --- Badge : affichage borné, propriété intacte.
        string geant = new string('x', 10000);
        champ.BadgeText = geant;
        await ctx.PomperAsync();
        champ.UpdateLayout();
        TextBlock? texteBadge = TrouverTexteBadge(champ);
        ctx.Verifier(texteBadge != null && texteBadge.Text.Length == 256,
            $"SEC-33 Badge : texte affiché {texteBadge?.Text.Length} caractères, attendu 256");
        ctx.Verifier(champ.BadgeText != null && champ.BadgeText.Length == 10000,
            $"SEC-33 Badge : BadgeText relu {champ.BadgeText?.Length} caractères, attendu 10000 (propriété intacte)");

        champ.BadgeText = "3";
        await ctx.PomperAsync();
        texteBadge = TrouverTexteBadge(champ);
        ctx.Verifier(texteBadge != null && texteBadge.Text == "3",
            "SEC-33 Badge : badge court altéré");

        // Paire de substitution à la frontière : coupe à 255, jamais un demi-caractère.
        champ.BadgeText = new string('y', 255) + "\U0001F511" + new string('z', 100);
        await ctx.PomperAsync();
        texteBadge = TrouverTexteBadge(champ);
        ctx.Verifier(texteBadge != null && texteBadge.Text.Length == 255,
            $"SEC-33 Badge : coupe substitution {texteBadge?.Text.Length} caractères, attendu 255");

        ctx.Journal("SEC-33 : plafonds partagés Néon/Badge prouvés (longueurs seulement).");
    }

    private static DropShadowEffect? TrouverEffet(DependencyObject racine)
    {
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is UIElement ui && ui.Effect is DropShadowEffect effet)
                return effet;
            DropShadowEffect? trouve = TrouverEffet(enfant);
            if (trouve != null) return trouve;
        }
        return null;
    }

    private static TextBlock? TrouverTexteBadge(DependencyObject racine)
    {
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is Border bordure && bordure.Child is TextBlock tb && tb.FontSize == 11.0 && tb.FontWeight == FontWeights.Bold)
                return tb;
            TextBlock? trouve = TrouverTexteBadge(enfant);
            if (trouve != null) return trouve;
        }
        return null;
    }
}
