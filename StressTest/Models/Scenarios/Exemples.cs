using System.Windows;
using System.Windows.Controls;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

/// <summary>
/// Scénarios d'exemple : ils montrent le patron à suivre pour tous
/// les scénarios (zone, journal, vérifications, mesures). Ils font
/// aussi partie du catalogue (VAL-00, SEC-00, PERF-00).
/// </summary>
public sealed class ExempleSliderNan : ScenarioBase
{
    public override string Id => "VAL-00";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Exemple : Slider Value = NaN";
    public override string Controle => "SliderCustom";
    public override string Description =>
        "Pose Value = NaN, +Infini, -Infini : NaN est rejeté proprement par RangeBase (parité Slider de base), ±Infini coercé ; la valeur reste dans [Minimum, Maximum].";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Value = 50, Width = 300 };
        ctx.Zone.Children.Add(slider);
        await ctx.PomperAsync();

        foreach (double v in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            // Parité WPF de base : RangeBase rejette NaN pour Value
            // (ArgumentException du ValidateValueCallback, comme le
            // Slider de Microsoft). Un refus propre est le
            // comportement sûr attendu ; ±Infini est coercé aux bornes.
            try
            {
                slider.Value = v;
            }
            catch (ArgumentException ex)
            {
                ctx.Journal($"Value posé à {v} → rejeté par RangeBase ({ex.GetType().Name}), valeur inchangée");
            }
            await ctx.PomperAsync();
            ctx.Journal($"Value posé à {v} → relu {slider.Value}");
            ctx.Verifier(!double.IsNaN(slider.Value), $"Value est restée NaN après pose de {v}");
            ctx.Verifier(slider.Value >= slider.Minimum && slider.Value <= slider.Maximum,
                $"Value {slider.Value} hors [{slider.Minimum}, {slider.Maximum}] après pose de {v}");
        }
    }
}

public sealed class ExempleDataMalforme : ScenarioBase
{
    public override string Id => "SEC-00";
    public override string Groupe => "Sécurité";
    public override string Titre => "Exemple : DataHelper données malformées";
    public override string Controle => "DataHelper";
    public override string Description =>
        "Chaînes Data malformées (« =x », « k », « k==v », doublons) : aucun crash, lectures cohérentes.";

    public override Task ExecuterAsync(ContexteScenario ctx)
    {
        var bouton = new ButtonCustom { Content = "Cible" };
        ctx.Zone.Children.Add(bouton);

        string[] cas = { "=x", "k", "k==v", "a=1;a=2", "", ";;", "a=1;;b=2", "  a = 1 " };
        foreach (string c in cas)
        {
            DataHelper.SetData(bouton, c);
            string? a = DataHelper.GetDataValue(bouton, "a");
            var tout = DataHelper.GetAllData(bouton);
            ctx.Journal($"Data « {c} » → a=[{a}], {tout.Count} paire(s)");
            ctx.Verifier(tout != null, $"GetAllData null pour « {c} »");
        }

        DataHelper.SetData(bouton, "a=1;a=2");
        ctx.VerifierEgal("2", DataHelper.GetDataValue(bouton, "a"),
            "Doublon a=1;a=2 : la dernière valeur doit gagner (ou documenter l'inverse)");
        return Task.CompletedTask;
    }
}

public sealed class ExempleCreationControles : ScenarioBase
{
    public override string Id => "PERF-00";
    // Seuil justifié (phase Lents, 2026-12-05) : coût dominant
    // mesuré = « Layout + rendu » (5 524 ms sur 6 148 ms au run
    // 507d5b1 ; création 14 ms) — instanciation des templates
    // BAML + mesure du texte de 200 contrôles, machinerie WPF
    // inhérente (~5 ms/contrôle machine saine : 971 ms au
    // round 5 complet). Le run 507d5b1 a démarré sous forte
    // charge machine (témoins PERF-10 : cycles 23,2→17,0→
    // 13,0 s décroissants), d'où les 27,6 ms/contrôle mesurés.
    // Seuil 3 000 = budget 15 ms/contrôle en layout : une
    // régression structurelle par contrôle (×3 du coût sain)
    // le dépasserait ; la charge machine transitoire du run
    // 507d5b1 (×5,7) reste signalée Lent, à relire avec les
    // témoins du run.
    public override long SeuilLentMs => 3000;
    public override string Groupe => "Performance";
    public override string Titre => "Exemple : création de 200 contrôles";
    public override string Controle => "ButtonCustom, TextBoxCustom";
    public override string Description =>
        "Crée 200 contrôles mixtes, mesure création + layout, puis les retire.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        long avant = ctx.Memoire();
        ctx.Chronometrer("Création de 200 contrôles", () =>
        {
            for (int i = 0; i < 100; i++)
            {
                panneau.Children.Add(new ButtonCustom { Content = $"Bouton {i}" });
                panneau.Children.Add(new TextBoxCustom { Text = $"Texte {i}" });
            }
        });
        await ctx.ChronometrerAsync("Layout + rendu", () => ctx.PomperAsync());
        long apres = ctx.Memoire();
        ctx.Journal($"Mémoire GC : {avant / 1024} Kio → {apres / 1024} Kio");

        panneau.Children.Clear();
        await ctx.PomperAsync();
        long nettoye = ctx.MemoireApresCollecte();
        ctx.Journal($"Après retrait + GC : {nettoye / 1024} Kio");
    }
}
