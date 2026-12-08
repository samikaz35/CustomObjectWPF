using System.Collections.ObjectModel;
using System.Reflection;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using CustomObjectWPF.Model;
using StressTest.Services;
using StressTest.ViewModels;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios « Démarrage » (DEM-01, DEM-02) — filet du crash de
// démarrage du 2026-12-06 (journal 17:55:32 : XamlParseException sur
// le constructeur de MainWindow pendant LoadBaml, cause interne
// absente du journal). DEM-01 rejoue le chemin de démarrage exact
// (chargement XAML d'une fenêtre jumelle de MainWindow, activation
// des bindings sur un DataContext groupé, Show + première mesure) :
// un mécanisme qui casse le démarrage casse ici, en scénario classé,
// au lieu de tuer le harnais avant son premier journal. DEM-02
// prouve que le journal contient la cause interne d'une exception
// enveloppée (le trou du filet durci 353bed6).
// =====================================================================

/// <summary>Élément factice de la vue groupée de DEM-01.</summary>
public sealed class ElementDemarrage
{
    public ElementDemarrage(string libelle, string groupe)
    {
        Libelle = libelle;
        Groupe = groupe;
    }

    public string Libelle { get; }
    public string Groupe { get; }
}

/// <summary>
/// ViewModel factice de DEM-01 : mêmes formes de bindings que
/// MainViewModel (vue groupée + filtrée, Groupes, sélection,
/// journal, progression, commande).
/// </summary>
public sealed class VmDemarrage : INotifyPropertyChanged
{
    private readonly CollectionViewSource _vue = new();
    private string _groupeSelectionne = "Tous les groupes";
    private bool _inclureDangereux;

    public VmDemarrage()
    {
        var elements = new ObservableCollection<ElementDemarrage>();
        foreach (string groupe in new[] { "Valeurs", "Texte", "Dangereux" })
            for (int i = 1; i <= 20; i++)
                elements.Add(new ElementDemarrage($"{groupe} #{i}", groupe));
        _vue.Source = elements;
        _vue.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ElementDemarrage.Groupe)));
        _vue.Filter += (_, e) =>
        {
            var element = (ElementDemarrage)e.Item;
            e.Accepted = InclureDangereux || element.Groupe != "Dangereux";
        };
        Groupes = new List<string> { "Tous les groupes", "Valeurs", "Texte", "Dangereux" };
        LancerCommand = new RelayCommand(() => { });
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string TitreFenetre => "DEM-01 — réplique de démarrage";
    public ICollectionView VueElements => _vue.View;
    public IReadOnlyList<string> Groupes { get; }
    public RelayCommand LancerCommand { get; }
    public ElementDemarrage? ElementSelectionne { get; set; }
    public string TexteRecherche { get; set; } = "";
    public string JournalTexte => "Ligne un\nLigne deux\nLigne trois";
    public double ProgressionMaximum => 100;
    public double ProgressionValeur => 0;

    public string GroupeSelectionne
    {
        get => _groupeSelectionne;
        set => Poser(ref _groupeSelectionne, value);
    }

    public bool InclureDangereux
    {
        get => _inclureDangereux;
        set => Poser(ref _inclureDangereux, value);
    }

    private void Poser<T>(ref T champ, T valeur, [CallerMemberName] string? nom = null)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur)) return;
        champ = valeur;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
    }
}

// ---------------------------------------------------------------------
// DEM-01 — Réplique du démarrage : XAML + bindings + Show
// ---------------------------------------------------------------------
public sealed class DemarrageFenetreReplica : ScenarioBase
{
    public override string Id => "DEM-01";
    public override string Groupe => "Démarrage";
    public override string Titre => "Réplique du démarrage : fenêtre jumelle de MainWindow (XAML, bindings groupés, Show)";
    public override string Controle => "ButtonCustom, CheckBoxCustom, ComboBoxCustom, SearchBoxCustom, RichTextBoxCustom, ProgressBarCustom, ListBox (natif)";
    public override string Description =>
        "Rejoue le chemin de démarrage exact du harnais : ApplyTheme(\"Light\"), chargement XAML d'une fenêtre " +
        "jumelle de MainWindow (6 contrôles librairie + ListBox natif groupé), DataContext avec vue groupée/filtrée, " +
        "Show + première mesure. Toute exception (chargement, activation de binding, application de style/template) " +
        "est journalisée avec sa chaîne complète puis classée Anomalie. Filet du crash de démarrage du 2026-12-06.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Seuil Lent généreux : coût dominant = chargement XAML +
    // applications de templates + création de la vue groupée
    // (premier passage complet du chemin de démarrage en scénario).
    public override long SeuilLentMs => 30000;

    private const string XamlReplica = """
        <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                xmlns:custom="clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF"
                Title="{Binding TitreFenetre}" Width="900" Height="600"
                Background="{DynamicResource ThemeBackground}">
          <Grid Margin="10">
            <Grid.RowDefinitions>
              <RowDefinition Height="Auto"/><RowDefinition Height="*"/><RowDefinition Height="Auto"/>
            </Grid.RowDefinitions>
            <StackPanel Grid.Row="0" Orientation="Horizontal">
              <custom:ButtonCustom x:Name="boutonLancer" Content="Lancer" Command="{Binding LancerCommand}"/>
              <custom:CheckBoxCustom x:Name="caseDangereux" Content="Dangereux" Margin="16,0,0,0"
                                     IsChecked="{Binding InclureDangereux, Mode=TwoWay}"/>
              <custom:ComboBoxCustom x:Name="comboGroupes" Width="210" Margin="16,0,0,0"
                                     ItemsSource="{Binding Groupes}"
                                     SelectedItem="{Binding GroupeSelectionne, Mode=TwoWay}"/>
              <custom:SearchBoxCustom x:Name="recherche" Width="220" Margin="8,0,0,0" Watermark="Filtrer"
                                      Text="{Binding TexteRecherche, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}"/>
            </StackPanel>
            <Grid Grid.Row="1">
              <Grid.ColumnDefinitions><ColumnDefinition Width="400"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
              <ListBox x:Name="liste" Grid.Column="0"
                       ItemsSource="{Binding VueElements}"
                       SelectedItem="{Binding ElementSelectionne, Mode=TwoWay}">
                <ListBox.GroupStyle>
                  <GroupStyle>
                    <GroupStyle.HeaderTemplate>
                      <DataTemplate><TextBlock Text="{Binding Name}" FontWeight="Bold"/></DataTemplate>
                    </GroupStyle.HeaderTemplate>
                  </GroupStyle>
                </ListBox.GroupStyle>
                <ListBox.ItemTemplate>
                  <DataTemplate><TextBlock Text="{Binding Libelle}"/></DataTemplate>
                </ListBox.ItemTemplate>
              </ListBox>
              <custom:RichTextBoxCustom x:Name="journal" Grid.Column="1" IsReadOnly="True" ShowToolbar="False"
                                        Text="{Binding JournalTexte, Mode=OneWay}"/>
            </Grid>
            <custom:ProgressBarCustom x:Name="progression" Grid.Row="2" Minimum="0"
                                      Maximum="{Binding ProgressionMaximum, Mode=OneWay}"
                                      Value="{Binding ProgressionValeur, Mode=OneWay}"/>
          </Grid>
        </Window>
        """;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Même première étape que App.OnStartup : le thème Light
        // installé avant le chargement de la fenêtre.
        ThemeManager.ApplyTheme("Light");

        Window? fenetre = null;
        try
        {
            fenetre = (Window)XamlReader.Parse(XamlReplica);
            fenetre.ShowActivated = false;
            fenetre.DataContext = new VmDemarrage();
            fenetre.Show();
            await ctx.PomperAsync();
            await ctx.PomperAsync();
        }
        catch (Exception ex)
        {
            ctx.Journal("DEM-01 : le chemin de démarrage a levé — chaîne complète :");
            ctx.Journal(JournalService.FormaterChaineException(ex));
            fenetre?.Close();
            ctx.Verifier(false,
                $"Démarrage réplique cassé : {JournalService.ExceptionLaPlusInterne(ex).GetType().FullName} — {JournalService.ExceptionLaPlusInterne(ex).Message}");
            return;
        }

        ctx.Verifier(fenetre!.IsVisible, "La fenêtre réplique n'est pas visible après Show()");
        ctx.Verifier(fenetre.IsLoaded, "La fenêtre réplique n'a pas reçu Loaded");

        var bouton = (ButtonCustom)fenetre.FindName("boutonLancer");
        var caseDangereux = (CheckBoxCustom)fenetre.FindName("caseDangereux");
        var combo = (ComboBoxCustom)fenetre.FindName("comboGroupes");
        var recherche = (SearchBoxCustom)fenetre.FindName("recherche");
        var liste = (ListBox)fenetre.FindName("liste");
        var journal = (RichTextBoxCustom)fenetre.FindName("journal");
        var progression = (ProgressBarCustom)fenetre.FindName("progression");

        foreach (FrameworkElement controle in new FrameworkElement[]
                 { bouton, caseDangereux, combo, recherche, journal, progression })
        {
            ctx.Verifier(VisualTreeHelper.GetChildrenCount(controle) > 0,
                $"{controle.GetType().Name} : template non appliqué après Show (0 enfant visuel)");
        }

        ctx.VerifierEgal<object?>("Tous les groupes", combo.SelectedItem, "ComboBox SelectedItem au démarrage");
        ctx.VerifierEgal(0, combo.SelectedIndex, "ComboBox SelectedIndex au démarrage");
        ctx.Verifier(caseDangereux.IsChecked == false, "CheckBox IsChecked doit valoir False au démarrage");
        ctx.Verifier(string.IsNullOrEmpty(recherche.Text), "SearchBox Text doit être vide au démarrage");
        ctx.Verifier(journal.Text.Contains("Ligne deux"), "RichTextBox Text ne contient pas le journal lié");
        ctx.VerifierEgal(100.0, progression.Maximum, "ProgressBar Maximum lié");
        ctx.VerifierEgal(0.0, progression.Value, "ProgressBar Value liée");
        ctx.VerifierEgal(40, liste.Items.Count, "ListBox éléments après filtre (dangereux exclus)");
        ctx.Verifier(liste.Items.Groups is { Count: 2 },
            $"ListBox groupes attendus 2, obtenu {liste.Items.Groups?.Count.ToString() ?? "(aucun)"}");

        ctx.Journal("DEM-01 : démarrage réplique complet (XAML + bindings + Show + templates) sans exception.");

        fenetre.Close();
        await ctx.PomperAsync();
        ctx.Verifier(!fenetre.IsVisible, "La fenêtre réplique est encore visible après Close()");

        // Locaux forts nullés avant la dernière pompe (machine à
        // états async : ne pas retenir la fenêtre fermée).
        fenetre = null;
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// DEM-02 — Chaîne d'exceptions complète au journal
// ---------------------------------------------------------------------
public sealed class DemarrageChaineExceptions : ScenarioBase
{
    public override string Id => "DEM-02";
    public override string Groupe => "Démarrage";
    public override string Titre => "Chaîne d'exceptions : la cause interne d'une XamlParseException enveloppée est journalisée";
    public override string Controle => "JournalService (harnais)";
    public override string Description =>
        "Lève une XamlParseException enveloppée (ligne 12, position 7) sur une InvalidOperationException sur une " +
        "ArgumentException, formate la chaîne via JournalService.FormaterChaineException et exige les trois types, " +
        "les deux messages internes et les informations XAML dans le texte ; ExceptionLaPlusInterne doit rendre la " +
        "racine. Filet du trou du filet durci 353bed6 (pile externe seule au journal du crash du 2026-12-06).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(30);
    // Plafond absolu documenté (audit plafonds
    // 2026-12-07) : coût dominant mesuré = formatage de
    // la chaîne d'exceptions (texte seul, aucun layout) ;
    // durées 1-2 ms sur 14 runs (18-31). Plafond 5 000 =
    // filet de démarrage (le scénario prouve le journal,
    // pas une performance).
    public override long SeuilLentMs => 5000;

    public override Task ExecuterAsync(ContexteScenario ctx)
    {
        var racine = new ArgumentException("racine DEM-02");
        var milieu = new InvalidOperationException("cause interne DEM-02", racine);
        var enveloppe = new XamlParseException("enveloppe DEM-02", 12, 7, milieu);

        string chaine = JournalService.FormaterChaineException(enveloppe);
        ctx.Journal("DEM-02 : chaîne formatée :");
        ctx.Journal(chaine);

        foreach (string attendu in new[]
                 {
                     "XamlParseException", "InvalidOperationException", "cause interne DEM-02",
                     "ArgumentException", "racine DEM-02", "ligne 12", "position 7"
                 })
        {
            ctx.Verifier(chaine.Contains(attendu), $"La chaîne formatée ne contient pas « {attendu} »");
        }

        ctx.Verifier(ReferenceEquals(racine, JournalService.ExceptionLaPlusInterne(enveloppe)),
            "ExceptionLaPlusInterne ne rend pas la racine ArgumentException");

        var agregat = new AggregateException(new InvalidOperationException("agg DEM-02"));
        ctx.Verifier(JournalService.ExceptionLaPlusInterne(agregat) is InvalidOperationException,
            "ExceptionLaPlusInterne sur AggregateException ne rend pas l'exception interne");
        ctx.Verifier(JournalService.FormaterChaineException(agregat).Contains("agg DEM-02"),
            "La chaîne d'un AggregateException ne contient pas son exception interne");

        return Task.CompletedTask;
    }
}

// ---------------------------------------------------------------------
// DEM-03 — Registre : un type cassé ne tue plus le démarrage
// ---------------------------------------------------------------------
public sealed class DemarrageRegistreResilient : ScenarioBase
{
    public override string Id => "DEM-03";
    public override string Groupe => "Démarrage";
    public override string Titre => "Registre résilient : type refusé par le chargeur, constructeur et clé de tri cassés absorbés";
    public override string Controle => "RegistreScenarios (harnais)";
    public override string Description =>
        "Simule le crash de démarrage du 2026-12-06 (ReflectionTypeLoadException dans " +
        "Assembly.GetTypes() sur un type refusé par le chargeur CLR) : ExtraireTypes rend les " +
        "types chargeables et les LoaderExceptions ; ChargerDepuisTypes charge les scénarios " +
        "valides, rejette le type illisible, le constructeur qui lève et la clé de tri qui " +
        "lève en scénarios REG-xx classés Anomalie (throw synchrone capturé par le runner), " +
        "et saute ScenarioTypeCasse lui-même. Le registre réel écarte les types imbriqués " +
        "(fixtures) et doit afficher zéro rejet.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(30);
    // Plafond absolu documenté (audit plafonds
    // 2026-12-07) : coût dominant mesuré = réflexion et
    // chargement des types du registre ; durées 8-19 ms
    // sur 14 runs (18-31). Plafond 5 000 = filet de
    // démarrage, comme DEM-02.
    public override long SeuilLentMs => 5000;

    // Types cassés imbriqués : sur .NET moderne,
    // Assembly.GetTypes() rend AUSSI les types imbriqués
    // (prouvé en console, triage run 97c6278) — le registre
    // réel écarte donc les types imbriqués dans Charger()
    // (contrat : un scénario est de premier niveau) et ne
    // découvre jamais ces fixtures ; seul DEM-03 les passe
    // explicitement à ChargerDepuisTypes. Id via champ : le
    // compteur de scénarios du vérificateur (regex sur l'Id
    // littéral) ne doit pas les compter.
    private sealed class ScenarioConstructeurCasse : ScenarioBase
    {
        private const string IdInterne = "DEM-CASSE-CTOR";
        public ScenarioConstructeurCasse() => throw new InvalidOperationException("boom stress : constructeur cassé DEM-03");
        public override string Id => IdInterne;
        public override string Groupe => "Démarrage";
        public override string Titre => "Constructeur cassé (simulation DEM-03)";
        public override string Controle => "RegistreScenarios (harnais)";
        public override Task ExecuterAsync(ContexteScenario ctx) => Task.CompletedTask;
    }

    private sealed class ScenarioCleTriCasse : ScenarioBase
    {
        private const string IdInterne = "DEM-CASSE-TRI";
        public override string Id => IdInterne;
        public override string Groupe => throw new InvalidOperationException("boom stress : clé de tri cassée DEM-03");
        public override string Titre => "Clé de tri cassée (simulation DEM-03)";
        public override string Controle => "RegistreScenarios (harnais)";
        public override Task ExecuterAsync(ContexteScenario ctx) => Task.CompletedTask;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // 1. Extraction d'une ReflectionTypeLoadException simulée
        //    (même forme que celle du journal du 2026-12-06).
        var simulee = new ReflectionTypeLoadException(
            new Type?[] { typeof(DemarrageChaineExceptions), null, typeof(string) },
            new Exception?[] { new TypeLoadException("type refusé simulé DEM-03") });
        (Type?[] typesExtraits, List<string> erreurs) = RegistreScenarios.ExtraireTypes(simulee);
        ctx.VerifierEgal(3, typesExtraits.Length, "ExtraireTypes : nombre de types rendus");
        ctx.Verifier(typesExtraits[1] == null, "ExtraireTypes : l'entrée illisible doit rester null");
        ctx.Verifier(erreurs.Any(e => e.Contains("type refusé simulé DEM-03")),
            "ExtraireTypes : la LoaderException simulée est absente des erreurs");

        // 2. Chargement résilient : valides + cassés mélangés.
        var types = new List<Type?>(typesExtraits)
        {
            typeof(ScenarioConstructeurCasse),
            typeof(ScenarioCleTriCasse),
            typeof(ScenarioTypeCasse),
            typeof(DemarrageFenetreReplica),
        };
        var rejets = new List<string>();
        IReadOnlyList<ScenarioBase> charges = RegistreScenarios.ChargerDepuisTypes(types, erreurs, rejets);

        ctx.Verifier(charges.Any(s => s.Id == "DEM-02"), "DEM-02 (valide) absent du chargement résilient");
        ctx.Verifier(charges.Any(s => s.Id == "DEM-01"), "DEM-01 (valide) absent du chargement résilient");
        ctx.Verifier(!charges.Any(s => s.Id == "DEM-CASSE-CTOR"), "Le constructeur cassé a été chargé comme scénario");
        ctx.Verifier(!charges.Any(s => s.Id == "DEM-CASSE-TRI"), "La clé de tri cassée a été chargée comme scénario");

        var casses = charges.Where(s => s is ScenarioTypeCasse).ToList();
        ctx.VerifierEgal(3, casses.Count, "Scénarios REG-xx matérialisés (illisible + constructeur + clé de tri)");
        ctx.VerifierEgal(3, rejets.Count, "Rejets consignés");
        ctx.Verifier(rejets.Any(r => r.Contains("type refusé simulé DEM-03")),
            "Le rejet du type illisible ne cite pas la LoaderException");
        ctx.Verifier(rejets.Any(r => r.Contains("constructeur cassé DEM-03")),
            "Le rejet du constructeur ne cite pas sa cause");
        ctx.Verifier(rejets.Any(r => r.Contains("clé de tri cassée DEM-03")),
            "Le rejet de la clé de tri ne cite pas sa cause");
        ctx.Verifier(casses.All(s => s.Id.StartsWith("REG-", StringComparison.Ordinal)),
            "Un scénario cassé n'a pas un Id REG-xx");

        // Tri Groupe puis Id respecté malgré les rejets.
        var cles = charges.Select(s => (s.Groupe, s.Id)).ToList();
        var triees = cles.OrderBy(c => c.Groupe, StringComparer.Ordinal)
                         .ThenBy(c => c.Id, StringComparer.Ordinal).ToList();
        ctx.Verifier(cles.SequenceEqual(triees), "Le chargement résilient n'est pas trié Groupe/Id");

        // 3. Un scénario cassé se classe Anomalie (pas Crash) :
        // ExecuterAsync lève SYNCHRONEMENT (méthode non async) ;
        // la capture du runner (CapturerTache, le vrai helper
        // d'ExecuterUnAsync) doit la rendre en Task fautée pour
        // que la classification Anomalie s'applique — avant le
        // correctif du run 97c6278, le throw synchrone
        // échappait au runner et devenait « CRASH (hors
        // scénario) ». Le await ci-dessous rejoue exactement
        // la branche de classification du runner.
        bool anomalieLevee = false;
        try { await ScenarioRunner.CapturerTache(() => casses[0].ExecuterAsync(ctx)); }
        catch (AnomalieException) { anomalieLevee = true; }
        ctx.Verifier(anomalieLevee,
            "Le scénario REG-xx (throw synchrone capturé par le runner) n'a pas levé AnomalieException");

        // 4. Le registre réel de ce démarrage : zéro rejet.
        ctx.VerifierEgal(0, RegistreScenarios.RejetsChargement.Count,
            "Rejets du registre réel (un type cassé rôde encore dans l'assembly)");
        ctx.Verifier(RegistreScenarios.Tous.Any(s => s.Id == "DEM-03"),
            "DEM-03 absent du registre réel");

        ctx.Journal("DEM-03 : registre résilient prouvé (3 rejets absorbés, valides chargés, REG-xx en Anomalie).");
    }
}
