using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// Lot C+D audit sécurité 2027-01-01 : thèmes mutables/pinceaux
// non validés (XAML-01/02), veto RegisterTheme (XAML-06),
// plafond vague (XAML-07), Invoke synchrone borné (THR-01),
// StopAll groupé (THR-03), coercitions bloquantes (THR-05),
// handlers INCC/INPC cross-thread (THR-06), badge ListBox
// (F-01), Animations Unloaded (F-02), Expand UIA lecture
// seule (UIA-05), FindItemByProperty opt-out (UIA-06).

public sealed class Sec41ThemesScellesPinceaux : ScenarioBase
{
    public override string Id => "SEC-58";
    public override string Groupe => "Sécurité";
    public override string Titre => "Thèmes scellés, pinceaux liste blanche (Image/Visual/Drawing refusés)";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Muter un thème intégré/actif lève ; muter le Theme ou le pinceau fourni après " +
        "Register/Apply ne change rien ; ImageBrush URI réseau, VisualBrush, DrawingBrush, " +
        "dégradé géant, Foreground/Error transparents ou illisibles = repli lisible, " +
        "aucune ressource hostile installée.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomOrigine = ThemeManager.CurrentName;
        try
        {
            // Intégré scellé.
            bool leve = false;
            try { ThemeManager.Dark.Foreground = Brushes.Transparent; }
            catch (InvalidOperationException) { leve = true; }
            ctx.Verifier(leve, "SEC-58 : ThemeManager.Dark.Foreground mutable en place");
            ctx.Verifier(ThemeManager.Dark.Foreground is SolidColorBrush { Color.A: 255 },
                "SEC-58 : Dark.Foreground altéré malgré le scellement");

            // Pinceaux hostiles.
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri("http://127.0.0.1:9/attaquant.png");
            image.CreateOptions = BitmapCreateOptions.DelayCreation;
            image.CacheOption = BitmapCacheOption.None;
            image.EndInit();
            var degradeGeant = new LinearGradientBrush();
            for (int i = 0; i < 5000; i++)
                degradeGeant.GradientStops.Add(new GradientStop(Colors.Red, i / 5000.0));
            var hostile = new Theme
            {
                Name = "Sec41Hostile",
                Background = new ImageBrush(image),
                Surface = new VisualBrush(new TextBlock { Text = "secret" }),
                Foreground = Brushes.Transparent,
                Accent = new DrawingBrush(),
                Error = Brushes.Transparent,
                Success = degradeGeant,
                Warning = null!,
            };
            ThemeManager.RegisterTheme("Sec41Hostile", hostile);
            ctx.Verifier(ThemeManager.ApplyTheme("Sec41Hostile"), "SEC-58 : ApplyTheme hostile refusé");
            await ctx.PomperAsync();
            object? fond = Application.Current?.Resources[ThemeManager.BackgroundKey];
            object? surface = Application.Current?.Resources[ThemeManager.SurfaceKey];
            object? texte = Application.Current?.Resources[ThemeManager.ForegroundKey];
            object? accent = Application.Current?.Resources[ThemeManager.AccentKey];
            object? erreur = Application.Current?.Resources[ThemeManager.ErrorKey];
            ctx.Verifier(fond is SolidColorBrush, $"SEC-58 : fond ImageBrush installé ({fond?.GetType().Name})");
            ctx.Verifier(surface is SolidColorBrush, $"SEC-58 : surface VisualBrush installée ({surface?.GetType().Name})");
            ctx.Verifier(accent is SolidColorBrush, $"SEC-58 : accent DrawingBrush installé ({accent?.GetType().Name})");
            ctx.Verifier(texte is SolidColorBrush { Color.A: 255 },
                "SEC-58 : Foreground transparent installé");
            ctx.Verifier(erreur is SolidColorBrush { Color.A: 255 },
                "SEC-58 : Error transparent installé");
            ctx.Verifier(ThemeManager.Current != null
                && !ReferenceEquals(ThemeManager.Current, hostile),
                "SEC-58 : Current est l'instance fournie, pas la copie scellée");

            // Mutation après coup : aucun effet.
            var pinceauFourni = new SolidColorBrush(Colors.Magenta);
            var perso = new Theme { Name = "Sec41Perso", Accent = pinceauFourni };
            ThemeManager.RegisterTheme("Sec41Perso", perso);
            ThemeManager.ApplyTheme("Sec41Perso");
            await ctx.PomperAsync();
            perso.Accent = Brushes.Lime;
            pinceauFourni.Color = Colors.Lime;
            await ctx.PomperAsync();
            var accentInstalle = Application.Current?.Resources[ThemeManager.AccentKey] as SolidColorBrush;
            ctx.Verifier(accentInstalle?.Color == Colors.Magenta,
                $"SEC-58 : mutation après Register reflétée (accent {accentInstalle?.Color})");
            ctx.Journal("SEC-58 : scellement + liste blanche + replis lisibles prouvés.");
        }
        finally
        {
            ThemeManager.ApplyTheme(nomOrigine ?? "Light");
            ThemeManager.UnregisterTheme("Sec41Hostile");
            ThemeManager.UnregisterTheme("Sec41Perso");
            await ctx.PomperAsync();
        }
    }
}

public sealed class Sec42VetoRegisterEtPlafondVague : ScenarioBase
{
    public override string Id => "SEC-59";
    public override string Groupe => "Sécurité";
    public override string Titre => "RegisterTheme actif vetoable, vague plafonnée à 2 s";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Veto permanent : RegisterTheme sur le nom actif et UnregisterTheme de l'actif " +
        "refusés sans rien changer. ThemeWaveDuration énorme : la vague finit au plafond " +
        "2 s et la capture ne survit pas.";
    // Coût dominant : vague plafonnée 2 s mesurée en réel.
    public override long SeuilLentMs => 6000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomOrigine = ThemeManager.CurrentName;
        ThemeTransitionMode modeOrigine = ThemeManager.TransitionMode;
        double vagueOrigine = ThemeManager.ThemeWaveDuration;
        EventHandler<ThemeChangingEventArgs> veto = (_, e) => e.Cancel = true;
        try
        {
            ThemeManager.RegisterTheme("Sec42A",
                new Theme { Name = "Sec42A", Accent = Brushes.Purple });
            ThemeManager.ApplyTheme("Sec42A");
            ThemeManager.ThemeChanging += veto;
            ThemeManager.RegisterTheme("Sec42A",
                new Theme { Name = "Sec42A", Accent = Brushes.Lime });
            var accent = Application.Current?.Resources[ThemeManager.AccentKey] as SolidColorBrush;
            ctx.Verifier(accent?.Color == Colors.Purple,
                $"SEC-59 : RegisterTheme actif a contourné le veto (accent {accent?.Color})");
            ctx.Verifier(!ThemeManager.UnregisterTheme("Sec42A"),
                "SEC-59 : UnregisterTheme actif a contourné le veto");
            ctx.VerifierEgal("Sec42A", ThemeManager.CurrentName, "SEC-59 actif après vetos");
            ThemeManager.ThemeChanging -= veto;

            // Plafond vague.
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveDuration = 1e9;
            ThemeManager.ApplyTheme("Dark");
            var chrono = Stopwatch.StartNew();
            while (ThemeManager.IsThemeWaveInProgress && chrono.ElapsedMilliseconds < 4000)
                await ctx.AttendreAsync(50);
            ctx.Verifier(!ThemeManager.IsThemeWaveInProgress,
                $"SEC-59 : vague 1e9 ms toujours en cours après {chrono.ElapsedMilliseconds} ms");
            ctx.Journal($"SEC-59 : veto Register/Unregister + vague finie en {chrono.ElapsedMilliseconds} ms.");
        }
        finally
        {
            ThemeManager.ThemeChanging -= veto;
            ThemeManager.StopThemeTransition();
            ThemeManager.TransitionMode = modeOrigine;
            ThemeManager.ThemeWaveDuration = vagueOrigine;
            ThemeManager.ApplyTheme(nomOrigine ?? "Light");
            ThemeManager.UnregisterTheme("Sec42A");
            await ctx.PomperAsync();
        }
    }
}

public sealed class Sec43RenvoiUiTimeoutDemarrage : ScenarioBase
{
    public override string Id => "SEC-60";
    public override string Groupe => "Sécurité";
    public override string Titre => "RenvoiUI : démarrage borné 5 s, pas de gel définitif";
    public override string Controle => "ThemeManager (RenvoiUI)";
    public override string Description =>
        "Thread UI bloqué 6,5 s pendant qu'un thread d'arrière-plan appelle ApplyTheme : " +
        "l'appel est avorté avant exécution après 5 s, rend faux, le thème ne change pas " +
        "et le processus ne gèle pas indéfiniment.";
    // Coût dominant : blocage UI volontaire 6,5 s + plafond 5 s.
    public override long SeuilLentMs => 12000;
    public override bool Dangereux => true;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        Task<bool> tache = Task.Run(() => ThemeManager.ApplyTheme("Dark"));
        // Blocage synchrone volontaire du thread UI (le piège
        // Wait/Result de THR-01) : le renvoi ne peut pas démarrer.
        Thread.Sleep(6500);
        bool resultat = await tache;
        await ctx.PomperAsync();
        ctx.Verifier(!resultat, "SEC-60 : ApplyTheme d'arrière-plan non avorté après 5 s");
        ctx.VerifierEgal("Light", ThemeManager.CurrentName,
            "SEC-60 : le travail avorté a quand même changé le thème");
        ctx.Journal("SEC-60 : démarrage borné, repli rendu, aucun effet tardif.");
    }
}

public sealed class Sec44CoercitionsQuarantaine : ScenarioBase
{
    public override string Id => "SEC-61";
    public override string Groupe => "Sécurité";
    public override string Titre => "Coercitions : Dispatcher étranger en quarantaine, timeout non repayé";
    public override string Controle => "ButtonCustom (FreezableHelper)";
    public override string Description =>
        "20 pinceaux distincts créés sur un STA qui ne pompe pas, posés sur 20 boutons : " +
        "au plus un timeout de marshal (250 ms), les poses suivantes ne repaient pas " +
        "l'attente (quarantaine 30 s par Dispatcher).";
    public override long SeuilLentMs => 4000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var pinceaux = new List<Brush>();
        using var pret = new ManualResetEventSlim(false);
        var fil = new Thread(() =>
        {
            for (int i = 0; i < 20; i++)
                pinceaux.Add(new SolidColorBrush(Color.FromRgb((byte)(10 + i), 40, 90)));
            pret.Set();
            Thread.Sleep(8000); // STA qui ne pompe jamais
        });
        fil.SetApartmentState(ApartmentState.STA);
        fil.IsBackground = true;
        fil.Start();
        pret.Wait();

        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);
        var chrono = Stopwatch.StartNew();
        foreach (Brush pinceau in pinceaux)
        {
            var bouton = new ButtonCustom { Content = "x", Width = 80, Height = 30 };
            panneau.Children.Add(bouton);
            bouton.Background = pinceau;
        }
        chrono.Stop();
        await ctx.PomperAsync();
        ctx.Journal($"SEC-61 : 20 poses étrangères en {chrono.ElapsedMilliseconds} ms.");
        ctx.Verifier(chrono.ElapsedMilliseconds < 1500,
            $"SEC-61 : timeout repayé par pose ({chrono.ElapsedMilliseconds} ms pour 20 poses)");
        ctx.Zone.Children.Remove(panneau);
        await ctx.PomperAsync();
    }
}

public sealed class Sec45CrossThreadInccInpc : ScenarioBase
{
    public override string Id => "SEC-62";
    public override string Groupe => "Sécurité";
    public override string Titre => "INCC/INPC cross-thread : Segmented Items, badge ListBox, SelectedItems";
    public override string Controle => "SegmentedControlCustom, ListBoxCustom";
    public override string Description =>
        "Mutations depuis Task.Run : Items.Add (Segmented), PropertyChanged d'item " +
        "(pastille badge), SelectedItems.Add (ListBox). Aucun crash, état final correct " +
        "après pompe.";

    private sealed class ItemBadge : INotifyPropertyChanged
    {
        private int _nombre;
        public string Nom { get; set; } = "";
        public int Nombre
        {
            get => _nombre;
            set { _nombre = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Nombre))); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
        public override string ToString() => Nom;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var segmente = new SegmentedControlCustom { Width = 320 };
        segmente.Items.Add(new SegmentedItem { Text = "Un" });
        var items = new ObservableCollection<ItemBadge>
        {
            new() { Nom = "Alpha", Nombre = 1 },
            new() { Nom = "Beta", Nombre = 2 },
        };
        var liste = new ListBoxCustom
        {
            Width = 320, Height = 140,
            ItemsSource = items,
            ItemBadgeTextPath = "Nombre",
            SelectionMode = Controls.SelectionMode.Multiple,
        };
        var panneau = new StackPanel();
        panneau.Children.Add(segmente);
        panneau.Children.Add(liste);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        await ctx.PomperAsync();

        // Le getter SelectedItems natif VerifyAccess (parité
        // native, CI 444) : la référence est capturée sur le
        // thread UI, l'Add part en arrière-plan.
        System.Collections.IList selection = liste.SelectedItems;
        await Task.Run(() =>
        {
            segmente.Items.Add(new SegmentedItem { Text = "Deux" });
            items[0].Nombre = 42;
            selection.Add(items[1]);
        });
        await ctx.PomperAsync();
        await ctx.AttendreAsync(100);
        await ctx.PomperAsync();

        ctx.Verifier(segmente.Items.Count == 2,
            $"SEC-62 : Segmented Items={segmente.Items.Count}, attendu 2");
        ctx.Verifier(liste.SelectedItems.Contains(items[1]),
            "SEC-62 : SelectedItems.Add d'arrière-plan perdu");
        string texteBadge = "";
        foreach (TextBlock bloc in SecAide.TousEnfants<TextBlock>(liste))
            if (bloc.Text == "42") texteBadge = bloc.Text;
        ctx.VerifierEgal("42", texteBadge, "SEC-62 pastille badge après INPC d'arrière-plan");
        ctx.Journal("SEC-62 : trois mutations cross-thread absorbées, état correct.");
        ctx.Zone.Children.Remove(panneau);
        await ctx.PomperAsync();
    }
}

public sealed class Sec46BadgeFuiteAnimationsUnloaded : ScenarioBase
{
    public override string Id => "SEC-63";
    public override string Groupe => "Sécurité";
    public override string Titre => "Badge ListBox sans fuite, adorners Animations retirés au Unloaded";
    public override string Controle => "ListBoxCustom, ButtonCustom";
    public override string Description =>
        "Items INPC longue vie gardés par le scénario, ListBox créé/retiré/abandonné : " +
        "la WeakReference meurt (abonnement faible + désabonnement Unloaded). Bouton " +
        "Glow survolé puis retiré sans MouseLeave : aucun adorner survivant.";

    private sealed class ItemBadge : INotifyPropertyChanged
    {
        public string Nom { get; set; } = "";
        public int Nombre { get; set; }
        public event PropertyChangedEventHandler? PropertyChanged;
        public override string ToString() => Nom;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var items = new ObservableCollection<ItemBadge>
        {
            new() { Nom = "Alpha", Nombre = 3 },
            new() { Nom = "Beta", Nombre = 4 },
        };
        ListBoxCustom? liste = new ListBoxCustom
        {
            Width = 300, Height = 120,
            ItemsSource = items,
            ItemBadgeTextPath = "Nombre",
        };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        await ctx.PomperAsync();
        var faible = new WeakReference(liste);
        ctx.Zone.Children.Remove(liste);
        liste = null;
        await ctx.PomperAsync();
        for (int i = 0; i < 3 && faible.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await ctx.PomperAsync();
        }
        ctx.Verifier(!faible.IsAlive,
            "SEC-63 : ListBox retenu par les items INPC longue vie (fuite badge)");

        var bouton = new ButtonCustom { Content = "Glow", Width = 140, Height = 40 };
        Animations.SetHoverAnimation(bouton, "Glow");
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        bouton.RaiseEvent(new System.Windows.Input.MouseEventArgs(
            System.Windows.Input.Mouse.PrimaryDevice, 0)
        { RoutedEvent = System.Windows.Input.Mouse.MouseEnterEvent });
        await ctx.PomperAsync();
        AdornerLayer? couche = AdornerLayer.GetAdornerLayer(bouton);
        int avant = couche?.GetAdorners(bouton)?.Length ?? 0;
        ctx.Journal($"SEC-63 : adorners au survol = {avant}.");
        ctx.Zone.Children.Remove(bouton);
        await ctx.PomperAsync();
        int apres = couche?.GetAdorners(bouton)?.Length ?? 0;
        ctx.Verifier(apres == 0,
            $"SEC-63 : {apres} adorner(s) survivant(s) après retrait sans MouseLeave");
        ctx.Journal("SEC-63 : badge faible + Unloaded animations prouvés.");
    }
}

public sealed class Sec47ExpandLectureSeuleFindItem : ScenarioBase
{
    public override string Id => "SEC-64";
    public override string Groupe => "Sécurité";
    public override string Titre => "UIA : Expand refusé en lecture seule, FindItemByProperty respecte l'opt-out";
    public override string Controle => "SearchBoxCustom, AutoCompleteBoxCustom, ComboBoxCustom";
    public override string Description =>
        "Search/AutoComplete IsReadOnly : Expand UIA lève et n'expose aucune suggestion. " +
        "ComboBox fermé + ExposeItemsToAutomationWhenClosed=false : FindItemByProperty " +
        "rend null, ouvert il trouve.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var recherche = new SearchBoxCustom
        {
            Width = 280, IsReadOnly = true,
            ItemsSource = new List<string> { "Alpha", "Beta" },
        };
        var completion = new AutoCompleteBoxCustom { Width = 280, IsReadOnly = true };
        var combo = new ComboBoxCustom
        {
            Width = 280,
            ItemsSource = new List<string> { "item-0", "item-1", "item-2" },
            ExposeItemsToAutomationWhenClosed = false,
        };
        var panneau = new StackPanel();
        panneau.Children.Add(recherche);
        panneau.Children.Add(completion);
        panneau.Children.Add(combo);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        foreach ((UIElement champ, string nom) in new (UIElement, string)[]
                 { (recherche, "SearchBox"), (completion, "AutoCompleteBox") })
        {
            var expansion = UiaAide.MotifClient<IExpandCollapseProvider>(
                UiaAide.PeerDe(champ), PatternInterface.ExpandCollapse, nom);
            bool leve = false;
            try { expansion.Expand(); }
            catch (InvalidOperationException) { leve = true; }
            await ctx.PomperAsync();
            ctx.Verifier(leve, $"SEC-64 : {nom} Expand UIA accepté en lecture seule");
            ctx.VerifierEgal(ExpandCollapseState.Collapsed, expansion.ExpandCollapseState,
                $"SEC-64 {nom} état après Expand refusé");
        }

        var conteneur = UiaAide.MotifClient<IItemContainerProvider>(
            UiaAide.PeerDe(combo), PatternInterface.ItemContainer, "ComboBox");
        ctx.Verifier(conteneur.FindItemByProperty(null,
                AutomationElementIdentifiers.NameProperty.Id, "item-1") == null,
            "SEC-64 : FindItemByProperty fermé+opt-out trouve un item non affiché");
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Verifier(conteneur.FindItemByProperty(null,
                AutomationElementIdentifiers.NameProperty.Id, "item-1") != null,
            "SEC-64 : FindItemByProperty ouvert ne trouve plus item-1");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Journal("SEC-64 : Expand lecture seule refusé, FindItem gardé.");
        ctx.Zone.Children.Remove(panneau);
        await ctx.PomperAsync();
    }
}

public sealed class Sec48StopAllArrierePlan : ScenarioBase
{
    public override string Id => "SEC-65";
    public override string Groupe => "Sécurité";
    public override string Titre => "Animations.StopAll groupé : EnableDefaults=false d'arrière-plan ne bloque pas";
    public override string Controle => "AnimationManager, ButtonCustom";
    public override string Description =>
        "50 boutons marqués, EnableDefaults=false depuis Task.Run pendant que le thread " +
        "UI pompe : l'appel rend vite (un BeginInvoke groupé, pas 50 Invoke synchrones) " +
        "et l'état est restauré après pompe.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        bool origine = AnimationManager.EnableDefaults;
        var panneau = new WrapPanel();
        var boutons = new List<ButtonCustom>();
        for (int i = 0; i < 50; i++)
        {
            var bouton = new ButtonCustom { Content = "B" + i, Width = 70, Height = 32 };
            Animations.SetHoverAnimation(bouton, "Glow");
            boutons.Add(bouton);
            panneau.Children.Add(bouton);
        }
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        try
        {
            AnimationManager.EnableDefaults = true;
            var chrono = Stopwatch.StartNew();
            await Task.Run(() => AnimationManager.EnableDefaults = false);
            chrono.Stop();
            ctx.Verifier(chrono.ElapsedMilliseconds < 2000,
                $"SEC-65 : EnableDefaults=false d'arrière-plan a bloqué {chrono.ElapsedMilliseconds} ms");
            await ctx.PomperAsync();
            ctx.Verifier(boutons.All(b => !AnimationManager.IsAnimating(b)),
                "SEC-65 : animations encore actives après StopAll groupé");
            ctx.Journal($"SEC-65 : StopAll groupé rendu en {chrono.ElapsedMilliseconds} ms.");
        }
        finally
        {
            AnimationManager.EnableDefaults = origine;
            ctx.Zone.Children.Remove(panneau);
            await ctx.PomperAsync();
        }
    }
}
