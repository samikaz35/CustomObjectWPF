using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios « Stress hormones » (HORM-01 à HORM-19) — demande de
// Samuel (2026-12-04) : cas de stress classiques manquants (endurance,
// fenêtres multiples, DPI, entrée réelle SendInput, UIA réel, cultures
// et dates extrêmes) + cas « dopés aux hormones » (×5 à ×10 des MAX,
// bornés partout : aucun scénario ne peut geler la machine sans fin).
//
// Conventions (mêmes que MAX) : seuils généreux et justifiés en
// commentaire, calibrés pour Ctrl+F5 (sans débogueur) ; le but est de
// détecter les ordres de grandeur cassés (gel, fuite, boucle,
// événement perdu), pas de noter la machine. Mesures journalisées.
// Tout scénario touchant au presse-papiers le sauvegarde et le
// restaure (SecEAide). Les dopés portent Dangereux = true.
// =====================================================================

/// <summary>Aides des scénarios Stress hormones.</summary>
internal static class HormAide
{
    /// <summary>Premier contrôle du type demandé dans une liste (fenêtres 31).</summary>
    public static T Trouver<T>(List<FrameworkElement> controles) where T : FrameworkElement =>
        controles.OfType<T>().First();

    /// <summary>Texte d'affichage d'un champ interne (premier TextBox descendant).</summary>
    public static string TexteChamp(DependencyObject racine) =>
        FabriqueStress.TrouverDescendant<Controls.TextBox>(racine)?.Text ?? "";

    /// <summary>Compteur d'événements thread-safe pour les tempêtes.</summary>
    public sealed class Compteur
    {
        private int _valeur;
        public void Incrementer() => Interlocked.Increment(ref _valeur);
        public int Valeur => Volatile.Read(ref _valeur);
    }
}

// ---------------------------------------------------------------------
// HORM-01 — Endurance bornée 60 s (classique manquant)
// ---------------------------------------------------------------------
public sealed class HormEndurance60s : ScenarioBase
{
    public override string Id => "HORM-01";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Endurance 60 s : boucle mixte, mémoire stable, aucune fuite";
    public override string Controle => "Tous (31 types, boucle mixte)";
    public override string Description =>
        "Boucle mixte de 60 s sur une page de 31 contrôles : poses de valeurs, ouvertures/fermetures de popups, " +
        "bascules de thème, navigations (retrait/ré-ajout de contrôles éphémères suivis par WeakReference). " +
        "Échantillons mémoire toutes les 10 s : la croissance doit rester bornée (dernier échantillon ≤ premier " +
        "+ 16 Mio après collecte) et non monotone croissante — une fuite d'abonnement ou de cache se voit ici " +
        "alors qu'un test de 5 s la manque. Seuil Lent 75 s : le scénario dure 60 s par construction, la marge " +
        "couvre les pompages ; au-delà, une opération de la boucle est devenue anormalement lente.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(150);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : boucle de 60 s par construction,
    // totaux mesurés 60 329-61 313 ms sur tous les runs.
    // Dominant : la durée délibérée elle-même (le solde
    // ~1 s = pompes de la boucle mixte). Seuil 75 000 =
    // construction + marge 25 %, justifié.
    public override long SeuilLentMs => 75000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? themeInitial = FabriqueStress.ThemeInitial();
        var panneau = new StackPanel();
        var controles = new List<FrameworkElement>(31);
        for (int i = 0; i < 31; i++)
        {
            var c = MaxAide.Creer31(i);
            controles.Add(c);
            panneau.Children.Add(c);
        }
        ctx.Zone.Children.Add(new ScrollViewerCustom { Height = 430, Content = panneau });
        await ctx.PomperAsync();

        var slider = HormAide.Trouver<SliderCustom>(controles);
        var combo = HormAide.Trouver<ComboBoxCustom>(controles);
        var date = HormAide.Trouver<DatePickerCustom>(controles);
        var texte = HormAide.Trouver<TextBoxCustom>(controles);
        string[] themes = ["Light", "Dark", "Green", "Sunset"];

        var ephemeres = new List<WeakReference<FrameworkElement>>();
        var echantillons = new List<long>();
        var chrono = Stopwatch.StartNew();
        long prochainEchantillon = 0;
        int cycles = 0;
        try
        {
            echantillons.Add(ctx.MemoireApresCollecte());
            while (chrono.ElapsedMilliseconds < 60000)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                slider.Value = cycles % 101;
                texte.Text = $"cycle {cycles}";
                combo.IsDropDownOpen = cycles % 2 == 0;
                date.IsDropDownOpen = cycles % 2 == 1;
                if (cycles % 20 == 0) ThemeManager.ApplyTheme(themes[(cycles / 20) % 4]);
                // Contrôle éphémère : créé, affiché, retiré — suivi par WeakReference.
                var ephemere = MaxAide.Creer31(cycles);
                ephemeres.Add(new WeakReference<FrameworkElement>(ephemere));
                panneau.Children.Add(ephemere);
                await ctx.PomperAsync();
                panneau.Children.Remove(ephemere);
                ephemere = null!; // variable de boucle async : ne pas retenir le dernier éphémère (audit round 5)
                cycles++;
                if (chrono.ElapsedMilliseconds >= prochainEchantillon)
                {
                    long m = ctx.MemoireApresCollecte();
                    echantillons.Add(m);
                    ctx.Journal($"t={chrono.ElapsedMilliseconds / 1000} s, cycles={cycles}, mémoire {FabriqueStress.Kio(m)}");
                    ctx.Progression($"t={chrono.ElapsedMilliseconds / 1000} s/60, cycles {cycles}");
                    prochainEchantillon += 10000;
                }
            }
            combo.IsDropDownOpen = false;
            date.IsDropDownOpen = false;
            await ctx.PomperAsync();

            long premier = echantillons[0];
            long dernier = echantillons[^1];
            ctx.Journal($"Échantillons : {string.Join(", ", echantillons.Select(FabriqueStress.Kio))} ; cycles={cycles}");
            ctx.Verifier(cycles >= 60, $"Seulement {cycles} cycles en 60 s (une opération de la boucle gèle)");
            ctx.Verifier(dernier <= premier + 16L * 1024 * 1024,
                $"Croissance mémoire non bornée : {FabriqueStress.Kio(premier)} → {FabriqueStress.Kio(dernier)} (borne +16 Mio)");
            int vivants = FabriqueStress.CompterVivantes(ephemeres);
            ctx.Journal($"Éphémères encore vivants : {vivants} / {ephemeres.Count}");
            // Filet diagnostic (préparation fuites 2026-12-08) :
            // le compte seul ne nomme pas le détenteur. Le détail
            // par type tranche : un type à ~cycles/31 = fuite
            // d'abonnement de ce type (journal 76 : 27 vivants
            // = les 26 TabControl de la rotation + 1 transitoire,
            // descripteur d'en-tête apparié Prepare/Clear) ;
            // des types épars en petit nombre = rétention bornée
            // du cadre. La stabilisation (libération souris/focus
            // + nettoyage cadre jusqu'à stabilité, même protocole
            // que MAX-07/VIE-01) est journalisée en diagnostic :
            // le verdict ci-dessous reste porté par le compte
            // historique, le compte stabilisé nomme le mécanisme
            // (0 = rétention bornée, plateau = fuite).
            var parType = new Dictionary<string, int>();
            foreach (var reference in ephemeres)
                if (reference.TryGetTarget(out FrameworkElement? ephemereVivant))
                    parType[ephemereVivant.GetType().Name] = parType.TryGetValue(ephemereVivant.GetType().Name, out int n) ? n + 1 : 1;
            if (parType.Count > 0)
                ctx.Journal($"Éphémères vivants par type : {string.Join(", ", parType.OrderByDescending(pa => pa.Value).Select(pa => $"{pa.Key}×{pa.Value}"))}");
            if (vivants > 2)
            {
                await ctx.LibererSourisFocusAsync();
                int vivantsStabilises = await ctx.ForcerNettoyageJusquaStableAsync(
                    () => FabriqueStress.CompterVivantes(ephemeres));
                ctx.Journal($"Éphémères vivants après stabilisation cadre : {vivantsStabilises} / {ephemeres.Count} (diagnostic : 0 = rétention bornée du cadre, plateau = fuite d'abonnement)");
            }
            ctx.Verifier(vivants <= 2,
                $"{vivants} contrôles éphémères encore vivants après retrait + GC (fuite d'abonnement probable)");
        }
        finally
        {
            FabriqueStress.RestaurerTheme(themeInitial);
        }
    }
}

// ---------------------------------------------------------------------
// HORM-02 — Fenêtres multiples, popups croisés (classique manquant)
// ---------------------------------------------------------------------
public sealed class HormFenetresPopupsCroises : ScenarioBase
{
    public override string Id => "HORM-02";
    public override string Groupe => "Stress hormones";
    public override string Titre => "3 fenêtres : popups simultanés, fermeture et retrait croisés";
    public override string Controle => "ComboBoxCustom, DatePickerCustom, ColorPickerCustom";
    public override string Description =>
        "Trois fenêtres affichées en même temps, chacune avec un popup ouvert simultanément (ComboBox, " +
        "DatePicker, ColorPicker). Fermeture croisée (fermer le popup de la fenêtre B pendant que A et C " +
        "restent ouverts), puis retrait du parent du contrôle de B pendant que son popup est ouvert : " +
        "IsDropDownOpen doit retomber, aucun Popup orphelin ne doit survivre dans l'arbre de la fenêtre, et " +
        "les deux autres fenêtres doivent rester fonctionnelles. MAX-03 stresse une seule fenêtre ; les " +
        "interactions entre fenêtres (capture souris, activation) sont le trou couvert ici.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 1 412-7 472 ms. Dominant à nommer au prochain run :
    // ouverture simultanée de 3 fenêtres de 31 contrôles,
    // popups croisés et retrait pendant popup ouvert —
    // chronos de section ajoutés ci-dessous. Seuil 20 000
    // sans mesure à l'appui (×2,7 le max) : signalé,
    // conservé.
    public override long SeuilLentMs => 20000;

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
        var (fenA, ctrlA) = MaxAide.Fenetre31("HORM-02 A");
        var (fenB, ctrlB) = MaxAide.Fenetre31("HORM-02 B");
        var (fenC, ctrlC) = MaxAide.Fenetre31("HORM-02 C");
        fenA.Left = 20; fenB.Left = 300; fenC.Left = 580;
        try
        {
            fenA.Show(); fenB.Show(); fenC.Show();
            ChronoAudit("Ouverture des 3 fenêtres (31 contrôles chacune)");
            await ctx.PomperAsync();

            var comboA = HormAide.Trouver<ComboBoxCustom>(ctrlA);
            var dateB = HormAide.Trouver<DatePickerCustom>(ctrlB);
            var couleurC = HormAide.Trouver<ColorPickerCustom>(ctrlC);

            comboA.IsDropDownOpen = true;
            dateB.IsDropDownOpen = true;
            couleurC.IsDropDownOpen = true;
            await ctx.PomperAsync();
            // État nommé par popup (run 87032df : l'échec
            // ne disait pas lequel s'était fermé — capture
            // globale au thread + exemption même-fenêtre).
            ctx.Journal($"Simultané 3 fenêtres : ComboBoxA={comboA.IsDropDownOpen}, DatePickerB={dateB.IsDropDownOpen}, ColorPickerC={couleurC.IsDropDownOpen}, Mouse.Captured={Mouse.Captured?.GetType().Name ?? "null"}");
            ctx.Verifier(comboA.IsDropDownOpen && dateB.IsDropDownOpen && couleurC.IsDropDownOpen,
                "Les trois popups ne sont pas ouverts simultanément dans leurs fenêtres");

            ChronoAudit("Ouverture simultanée des 3 popups");
            // Fermeture croisée : B se ferme, A et C doivent rester ouverts.
            dateB.IsDropDownOpen = false;
            await ctx.PomperAsync();
            ctx.Verifier(comboA.IsDropDownOpen && couleurC.IsDropDownOpen,
                "La fermeture du popup de la fenêtre B a fermé un popup d'une autre fenêtre");

            ChronoAudit("Fermeture croisée (B fermé, A et C ouverts)");
            // Retrait du parent pendant popup ouvert (fenêtre B, ré-ouvert).
            dateB.IsDropDownOpen = true;
            await ctx.PomperAsync();
            var panneauB = (StackPanel)((ScrollViewerCustom)fenB.Content).Content;
            panneauB.Children.Remove(dateB);
            await ctx.PomperAsync();
            ctx.Verifier(!dateB.IsDropDownOpen,
                "DatePicker retiré de son parent : IsDropDownOpen toujours vrai (popup orphelin)");
            ctx.Verifier(MaxAide.PopupOuvert(fenB) == null,
                "Un Popup ouvert survit dans la fenêtre B après retrait du contrôle");
            ctx.Verifier(comboA.IsDropDownOpen && couleurC.IsDropDownOpen,
                "Le retrait dans la fenêtre B a fermé un popup d'une autre fenêtre");

            ChronoAudit("Retrait du parent pendant popup ouvert");
            // Ré-ajout : le contrôle doit refonctionner.
            panneauB.Children.Add(dateB);
            await ctx.PomperAsync();
            dateB.IsDropDownOpen = true;
            await ctx.PomperAsync();
            ctx.Verifier(dateB.IsDropDownOpen, "DatePicker ré-ajouté : le popup ne se rouvre pas");
            dateB.IsDropDownOpen = false;
            comboA.IsDropDownOpen = false;
            couleurC.IsDropDownOpen = false;
            await ctx.PomperAsync();
            ctx.Verifier(MaxAide.PopupOuvert(fenA) == null && MaxAide.PopupOuvert(fenC) == null,
                "Popup orphelin restant après fermeture de tous les dropdowns");
        }
        finally
        {
            fenA.Close(); fenB.Close(); fenC.Close();
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-03 — Échelles DPI simulées par LayoutTransform (classique)
// ---------------------------------------------------------------------
public sealed class HormEchellesDpi : ScenarioBase
{
    public override string Id => "HORM-03";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Échelles 0,5 / 1,5 / 2,0 / 3,0 : mesures cohérentes, popups bornés";
    public override string Controle => "Tous (31 types)";
    public override string Description =>
        "Applique un LayoutTransform ScaleTransform (0,5, 1,5, 2,0, 3,0) à une page de 31 contrôles : à " +
        "chaque échelle, toutes les tailles mesurées doivent rester finies et ≥ 0 (aucun NaN ni négatif), le " +
        "layout doit aboutir, et un popup ouvert à l'échelle 2,0 doit avoir un contenu de taille finie > 0. " +
        "Simule les DPI Windows 150 %/200 %/300 % sans changer les réglages système. Seuil Lent 15 s : quatre " +
        "layouts complets de 31 templates, quelques secondes suffisent ; au-delà, une mesure boucle.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : totaux mesurés 407-1 958 ms. Coût
    // dominant à nommer au prochain run : re-layout des 31
    // contrôles à chaque échelle (0,5/1,5/2,0/3,0) — chrono
    // par échelle ajouté ci-dessous. Seuil 15 000 sans
    // mesure à l'appui (×7,7 le max) : signalé, conservé.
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
        var panneau = new StackPanel();
        var controles = new List<FrameworkElement>(31);
        for (int i = 0; i < 31; i++)
        {
            var c = MaxAide.Creer31(i);
            controles.Add(c);
            panneau.Children.Add(c);
        }
        var zone = new Grid { Children = { panneau } };
        ctx.Zone.Children.Add(zone);
        await ctx.PomperAsync();

        foreach (double echelle in new[] { 0.5, 1.5, 2.0, 3.0 })
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            panneau.LayoutTransform = new ScaleTransform(echelle, echelle);
            await ctx.PomperAsync();
            panneau.UpdateLayout();
            ChronoAudit($"Échelle {echelle} (transform + layout 31 contrôles)");
            foreach (FrameworkElement c in controles)
            {
                ctx.Verifier(double.IsFinite(c.ActualWidth) && c.ActualWidth >= 0
                    && double.IsFinite(c.ActualHeight) && c.ActualHeight >= 0,
                    $"Échelle {echelle} : {c.GetType().Name} taille invalide {c.ActualWidth}×{c.ActualHeight}");
                ctx.Verifier(double.IsFinite(c.DesiredSize.Width) && double.IsFinite(c.DesiredSize.Height),
                    $"Échelle {echelle} : {c.GetType().Name} DesiredSize non finie {c.DesiredSize}");
            }
            ctx.Journal($"Échelle {echelle} : panneau {panneau.ActualWidth:0}×{panneau.ActualHeight:0}, 31 tailles finies");

            if (echelle == 2.0)
            {
                var combo = HormAide.Trouver<ComboBoxCustom>(controles);
                combo.IsDropDownOpen = true;
                await ctx.PomperAsync();
                Popup? popup = MaxAide.PopupOuvert(combo);
                ctx.Verifier(popup?.Child is FrameworkElement { ActualWidth: > 0 } enfant
                    && double.IsFinite(enfant.ActualWidth) && double.IsFinite(enfant.ActualHeight),
                    "Échelle 2,0 : popup ComboBox absent ou de taille invalide");
                combo.IsDropDownOpen = false;
                await ctx.PomperAsync();
            }
        }
        panneau.LayoutTransform = Transform.Identity;
        await ctx.PomperAsync();
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-04 — Entrées réelles SendInput (classique manquant)
// ---------------------------------------------------------------------
public sealed class HormEntreeReelleSendInput : ScenarioBase
{
    public override string Id => "HORM-04";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Entrée réelle SendInput : clic, frappe, molette sur fenêtre active";
    public override string Controle => "ButtonCustom, TextBoxCustom, ScrollViewerCustom";
    public override string Description =>
        "Entrées synthétiques au niveau OS (user32 SendInput) sur une fenêtre du harnais amenée au premier " +
        "plan : clic réel sur un ButtonCustom (Click doit partir), frappe réelle « abc » dans un TextBoxCustom " +
        "focalisé (le texte doit arriver par le chemin clavier réel, pas par pose), molette réelle sur un " +
        "ScrollViewerCustom (l'offset doit bouger). Les scénarios existants simulent par événements levés en " +
        "code ; ici c'est le vrai pipeline d'entrée Windows (hit-test, focus, capture) qui est prouvé. Le " +
        "curseur est restauré à sa position initiale. Dangereux : déplace le vrai curseur et prend le focus.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 1 209-2 122 ms. Dominant par construction : 1 030 ms
    // d'attentes délibérées (premier plan 300 ms, clic,
    // frappe, molette SendInput) ; le solde est nommé par
    // les chronos ci-dessous. Seuil 15 000 sans mesure à
    // l'appui (×7 le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 15000;

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeybdInput
    {
        public ushort wVk, wScan;
        public uint dwFlags, time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeybdInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint type;
        public InputUnion union;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PointEcran { public int X, Y; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointEcran point);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    private const uint InputMouse = 0, InputKeyboard = 1;
    private const uint MouseMove = 0x0001, MouseAbsolute = 0x8000;
    private const uint MouseLeftDown = 0x0002, MouseLeftUp = 0x0004, MouseWheel = 0x0800;
    private const uint KeyUp = 0x0002;

    private static void Envoyer(params Input[] entrees) =>
        SendInput((uint)entrees.Length, entrees, Marshal.SizeOf<Input>());

    private static Input Souris(uint flags, int x = 0, int y = 0, uint data = 0) => new()
    {
        type = InputMouse,
        union = new InputUnion { Mouse = new MouseInput { dx = x, dy = y, mouseData = data, dwFlags = flags } }
    };

    private static Input Touche(ushort vk, bool relache) => new()
    {
        type = InputKeyboard,
        union = new InputUnion { Keyboard = new KeybdInput { wVk = vk, dwFlags = relache ? KeyUp : 0 } }
    };

    private static (int X, int Y) CentreEcran(FrameworkElement element)
    {
        Point p = element.PointToScreen(new Point(element.ActualWidth / 2, element.ActualHeight / 2));
        return ((int)p.X, (int)p.Y);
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
        GetCursorPos(out PointEcran curseurInitial);
        var bouton = new ButtonCustom { Content = "Cible", Width = 160, Height = 40 };
        var champ = new TextBoxCustom { Width = 240 };
        var contenu = new StackPanel();
        for (int i = 0; i < 40; i++) contenu.Children.Add(new TextBlock { Text = $"Ligne {i}", Height = 24 });
        var defilement = new ScrollViewerCustom { Height = 160, Width = 300, Content = contenu };
        var panneau = new StackPanel();
        panneau.Children.Add(bouton);
        panneau.Children.Add(champ);
        panneau.Children.Add(defilement);
        var fenetre = new Window
        {
            Title = "HORM-04 SendInput", Width = 420, Height = 360, Left = 60, Top = 60,
            ShowActivated = true, Content = panneau
        };
        int clics = 0;
        bouton.Click += (_, _) => clics++;
        try
        {
            fenetre.Show();
            fenetre.Activate();
            var handle = new System.Windows.Interop.WindowInteropHelper(fenetre).Handle;
            SetForegroundWindow(handle);
            await ctx.AttendreAsync(300);
            ctx.Verifier(fenetre.IsActive, "La fenêtre HORM-04 n'est pas au premier plan (SendInput irait ailleurs)");

            // Clic réel sur le bouton.
            var (bx, by) = CentreEcran(bouton);
            SetCursorPos(bx, by);
            await ctx.AttendreAsync(80);
            Envoyer(Souris(MouseLeftDown), Souris(MouseLeftUp));
            await ctx.AttendreAsync(150);
            ctx.VerifierEgal(1, clics, "Click du ButtonCustom après clic SendInput réel");

            ChronoAudit("Ouverture + clic réel SendInput");
            // Frappe réelle dans le champ focalisé.
            champ.Focus();
            await ctx.AttendreAsync(100);
            foreach (ushort vk in new ushort[] { 0x41, 0x42, 0x43 }) // A B C
            {
                Envoyer(Touche(vk, false), Touche(vk, true));
                await ctx.AttendreAsync(40);
            }
            await ctx.PomperAsync();
            ctx.Verifier(champ.Text.Length >= 3,
                $"Frappe réelle : TextBox contient « {champ.Text} », attendu 3 caractères tapés (casse selon clavier)");
            ctx.Journal($"Texte après frappe réelle : « {champ.Text} »");

            ChronoAudit("Frappe réelle SendInput");
            // Molette réelle sur le ScrollViewer.
            double offsetAvant = defilement.VerticalOffset;
            var (sx, sy) = CentreEcran(defilement);
            SetCursorPos(sx, sy);
            await ctx.AttendreAsync(80);
            Envoyer(Souris(MouseWheel, data: unchecked((uint)-120))); // un cran vers le bas
            await ctx.AttendreAsync(200);
            ctx.Verifier(defilement.VerticalOffset > offsetAvant,
                $"Molette réelle : offset {offsetAvant} → {defilement.VerticalOffset}, attendu une descente");
        }
        finally
        {
            SetCursorPos(curseurInitial.X, curseurInitial.Y);
            fenetre.Close();
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-05 — Parcours UIA complet (classique manquant)
// ---------------------------------------------------------------------
public sealed class HormParcoursUia : ScenarioBase
{
    public override string Id => "HORM-05";
    public override string Groupe => "Stress hormones";
    public override string Titre => "UIA : parcours complet de l'arbre, patterns et SetValue réels";
    public override string Controle => "Tous (31 types)";
    public override string Description =>
        "Parcours récursif borné (profondeur 8, plafond 5 000 peers) de l'arbre d'automatisation d'une page " +
        "de 31 contrôles : chaque contrôle doit exposer un peer, l'arbre doit se parcourir sans exception ni " +
        "boucle, et les patterns réels doivent fonctionner — RangeValue.SetValue déplace un Slider, " +
        "Value.SetValue pose un NumericUpDown, Toggle bascule un ToggleSwitch, Invoke clique un Button. " +
        "UIA-01..08 testent les peers un par un ; ici c'est la traversée complète façon Narrator qui est " +
        "prouvée, avec les patterns exercés pour vrai.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 176-1 187 ms. Dominant à nommer au prochain run :
    // parcours UIA récursif borné (profondeur 8, plafond
    // 5 000 peers) et patterns exercés — chronos de section
    // ajoutés ci-dessous. Seuil 20 000 sans mesure à
    // l'appui (×17 le max) : signalé, conservé comme garde.
    public override long SeuilLentMs => 20000;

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
        var panneau = new StackPanel();
        var controles = new List<FrameworkElement>(31);
        for (int i = 0; i < 31; i++)
        {
            var c = MaxAide.Creer31(i);
            controles.Add(c);
            panneau.Children.Add(c);
        }
        var defileurHorm = new ScrollViewerCustom { Height = 430, Content = panneau };
        ctx.Zone.Children.Add(defileurHorm);
        await ctx.PomperAsync();

        // Chaque contrôle expose un peer.
        foreach (FrameworkElement c in controles)
        {
            AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(c);
            ctx.Verifier(peer != null, $"{c.GetType().Name} : aucun AutomationPeer");
        }

        ChronoAudit("Peers des 31 contrôles");
        // Parcours complet borné.
        int peersVisites = 0;
        var pile = new Stack<(AutomationPeer Peer, int Profondeur)>();
        // Racine = peer du ScrollViewerCustom : un StackPanel n'a
        // aucun AutomationPeer (CreatePeerForElement rend null,
        // NRE au premier GetChildren — crash HORM-05 round 5).
        AutomationPeer? peerRacine = UIElementAutomationPeer.CreatePeerForElement(defileurHorm);
        ctx.Verifier(peerRacine != null, "ScrollViewerCustom : aucun AutomationPeer (racine du parcours)");
        pile.Push((peerRacine!, 0));
        while (pile.Count > 0)
        {
            var (peer, profondeur) = pile.Pop();
            peersVisites++;
            ctx.Verifier(peersVisites <= 5000, "Parcours UIA : plus de 5 000 peers (boucle ou arbre explosé)");
            if (profondeur >= 8) continue;
            List<AutomationPeer>? enfants = peer.GetChildren();
            if (enfants == null) continue;
            foreach (AutomationPeer enfant in enfants) pile.Push((enfant, profondeur + 1));
        }
        ctx.Journal($"Peers visités dans le parcours complet : {peersVisites}");
        ctx.Verifier(peersVisites >= 31, $"Parcours UIA trop court : {peersVisites} peers pour 31 contrôles");

        ChronoAudit("Parcours UIA complet borné");
        // Patterns exercés pour vrai.
        var slider = HormAide.Trouver<SliderCustom>(controles);
        var peerSlider = UIElementAutomationPeer.CreatePeerForElement(slider)!;
        ctx.Verifier(peerSlider.GetPattern(PatternInterface.RangeValue) is IRangeValueProvider plage,
            "Slider : pattern RangeValue absent");
        ((IRangeValueProvider)peerSlider.GetPattern(PatternInterface.RangeValue)!).SetValue(42);
        ctx.VerifierEgal(42.0, slider.Value, "Slider.Value après RangeValue.SetValue(42)");

        var numeric = HormAide.Trouver<NumericUpDownCustom>(controles);
        var peerNumeric = UIElementAutomationPeer.CreatePeerForElement(numeric)!;
        ctx.Verifier(peerNumeric.GetPattern(PatternInterface.Value) is IValueProvider,
            "NumericUpDown : pattern Value absent");
        ((IValueProvider)peerNumeric.GetPattern(PatternInterface.Value)!).SetValue("17");
        ctx.VerifierEgal(17.0, numeric.Value, "NumericUpDown.Value après Value.SetValue(\"17\")");

        var bascule = HormAide.Trouver<ToggleSwitchCustom>(controles);
        var peerBascule = UIElementAutomationPeer.CreatePeerForElement(bascule)!;
        ctx.Verifier(peerBascule.GetPattern(PatternInterface.Toggle) is IToggleProvider,
            "ToggleSwitch : pattern Toggle absent");
        bool? avant = bascule.IsChecked;
        ((IToggleProvider)peerBascule.GetPattern(PatternInterface.Toggle)!).Toggle();
        ctx.Verifier(bascule.IsChecked != avant, "ToggleSwitch : Toggle() UIA n'a pas basculé IsChecked");

        var bouton = HormAide.Trouver<ButtonCustom>(controles);
        int clics = 0;
        bouton.Click += (_, _) => clics++;
        var peerBouton = UIElementAutomationPeer.CreatePeerForElement(bouton)!;
        ctx.Verifier(peerBouton.GetPattern(PatternInterface.Invoke) is IInvokeProvider,
            "Button : pattern Invoke absent");
        ((IInvokeProvider)peerBouton.GetPattern(PatternInterface.Invoke)!).Invoke();
        // Invoke de base est asynchrone (Dispatcher.BeginInvoke
        // Input) : sans pompage, le Click n'est pas encore
        // livré au moment du VerifierEgal (audit UIA, équipe B).
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, clics, "Click après Invoke() UIA");

        ChronoAudit("Patterns RangeValue/Value/Toggle/Invoke");
        // Toast (round 5 + audit) : peer StatusBar, Name = Title,
        // Value = Message (lecture seule), bouton X exposé en
        // enfant Invoke qui ferme.
        var toast = HormAide.Trouver<ToastCustom>(controles);
        toast.Title = "Titre toast";
        toast.Message = "Message toast";
        toast.IsOpen = true;
        await ctx.PomperAsync();
        var peerToast = UIElementAutomationPeer.CreatePeerForElement(toast)!;
        ctx.Verifier(peerToast.GetAutomationControlType() == AutomationControlType.StatusBar,
            "Toast : type de contrôle UIA != StatusBar");
        ctx.VerifierEgal("Titre toast", peerToast.GetName(), "Toast : Name UIA != Title");
        ctx.Verifier(peerToast.GetPattern(PatternInterface.Value) is IValueProvider valeurToast
            && valeurToast.IsReadOnly && valeurToast.Value == "Message toast",
            "Toast : Value UIA != Message en lecture seule");
        // Piège discriminant HORM-05 (lot correctif 263,
        // journaux 262+263 : X absent deux fois) — journal
        // seul, aucune assertion touchée. Trois questions :
        // le X existe-t-il dans l'arbre visuel à cet instant
        // (template appliqué, RootGrid visible), le peer le
        // sert-il (enfants UIA), et une deuxième pompe le
        // fait-il apparaître (course template/layout) ?
        {
            Button? boutonX = null;
            Visibility visRacine = Visibility.Visible;
            var fileVisuelle = new Queue<DependencyObject>();
            fileVisuelle.Enqueue(toast);
            while (fileVisuelle.Count > 0)
            {
                DependencyObject courant = fileVisuelle.Dequeue();
                if (courant is Button b && b.Name == "PART_CloseButton") boutonX = b;
                if (courant is Grid g && g.Name == "PART_RootGrid") visRacine = g.Visibility;
                if (courant is Visual || courant is System.Windows.Media.Media3D.Visual3D)
                {
                    int n = VisualTreeHelper.GetChildrenCount(courant);
                    for (int i = 0; i < n; i++) fileVisuelle.Enqueue(VisualTreeHelper.GetChild(courant, i));
                }
            }
            List<AutomationPeer>? enfants1 = peerToast.GetChildren();
            string descEnfants = enfants1 == null ? "null"
                : string.Join(",", enfants1.Select(e => $"{e.GetAutomationControlType()}:{e.GetName()}"));
            ctx.Journal($"PIEGE-HORM05 toast IsOpen={toast.IsOpen} IsLoaded={toast.IsLoaded} " +
                $"Visibility={toast.Visibility} taille={toast.ActualWidth}x{toast.ActualHeight} " +
                $"RootGrid={visRacine} XVisuel={(boutonX == null ? "absent" : $"present vis={boutonX.Visibility} IsVisible={boutonX.IsVisible}")} " +
                $"enfantsUIA1=[{descEnfants}]");
            await ctx.PomperAsync();
            List<AutomationPeer>? enfants2 = peerToast.GetChildren();
            ctx.Journal($"PIEGE-HORM05 apres2ePompe enfantsUIA2={(enfants2 == null ? "null" : enfants2.Count.ToString())} " +
                $"XInvoke={(enfants2?.Any(e => e.GetPattern(PatternInterface.Invoke) is IInvokeProvider) == true)}");
        }
        List<AutomationPeer>? enfantsToast = peerToast.GetChildren();
        AutomationPeer? peerX = enfantsToast?.FirstOrDefault(e => e.GetPattern(PatternInterface.Invoke) is IInvokeProvider);
        ctx.Verifier(peerX != null, "Toast : bouton X absent des enfants UIA");
        ((IInvokeProvider)peerX!.GetPattern(PatternInterface.Invoke)!).Invoke();
        await ctx.PomperAsync();
        ctx.Verifier(!toast.IsOpen, "Toast : Invoke du X UIA n'a pas fermé le toast");
        ctx.Journal("Toast : peer StatusBar, Name/Value, X Invoke ferme");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-06 — Cultures extrêmes (classique manquant)
// ---------------------------------------------------------------------
public sealed class HormCulturesExtremes : ScenarioBase
{
    public override string Id => "HORM-06";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Cultures ar-EG / th-TH / tr-TR / fa-IR : formats cohérents (W13)";
    public override string Controle => "DatePickerCustom, TimePickerCustom, NumericUpDownCustom";
    public override string Description =>
        "Cultures que MAX-08 ne couvre pas : ar-EG (RTL, chiffres arabes-indiens), th-TH (calendrier " +
        "bouddhiste, année +543), tr-TR (i sans point, séparateurs différents), fa-IR (calendrier persan). " +
        "Contrat W13 : la date affichée reste au format invariant dd/MM/yyyy (29/02/2024, jamais 2567 ni " +
        "chiffres arabes), l'heure reste HH:mm, le nombre suit CurrentCulture et son texte doit se relire " +
        "(parse aller-retour dans la même culture). Les valeurs posées doivent survivre intactes à chaque " +
        "bascule de culture. Culture restaurée à la fin, même en cas d'échec.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 22-369 ms (4 cultures extrêmes). Coût dominant à
    // nommer au prochain run : reformatage par bascule de
    // culture — chrono par culture ajouté ci-dessous.
    // Seuil 10 000 sans mesure à l'appui (×27 le max) :
    // signalé à l'audit, conservé comme garde.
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
        var date = new DatePickerCustom { Width = 260, SelectedDate = new DateTime(2024, 2, 29) };
        var heure = new TimePickerCustom { Width = 260, SelectedTime = new TimeSpan(23, 59, 0) };
        var nombre = new NumericUpDownCustom { Width = 220, Minimum = 0, Maximum = 100000, Value = 1234.5 };
        var panneau = new StackPanel();
        panneau.Children.Add(date);
        panneau.Children.Add(heure);
        panneau.Children.Add(nombre);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        try
        {
            foreach (string nom in new[] { "ar-EG", "th-TH", "tr-TR", "fa-IR" })
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                var culture = new CultureInfo(nom);
                Thread.CurrentThread.CurrentCulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;
                // Bascule de culture façon application WPF (round 4) :
                // Thread.CurrentCulture seul ne notifie aucun
                // contrôle ; Language est le signal observable qui
                // déclenche le reformatage (NumericUpDown reformate
                // son nombre, contrat W13). Sans Language, le texte
                // restait dans la culture précédente.
                var langue = XmlLanguage.GetLanguage(nom);
                date.Language = langue;
                heure.Language = langue;
                nombre.Language = langue;
                await ctx.PomperAsync();

                ctx.VerifierEgal(new DateTime(2024, 2, 29), date.SelectedDate ?? DateTime.MinValue,
                    $"{nom} : SelectedDate altérée par la bascule de culture");
                string texteDate = HormAide.TexteChamp(date);
                ctx.Verifier(texteDate.Contains("29/02/2024"),
                    $"{nom} : date affichée « {texteDate} », attendu le format invariant 29/02/2024 (W13)");
                string texteHeure = HormAide.TexteChamp(heure);
                ctx.Verifier(texteHeure.Contains("23:59"),
                    $"{nom} : heure affichée « {texteHeure} », attendu 23:59 (format invariant)");
                string texteNombre = HormAide.TexteChamp(nombre);
                ctx.Verifier(double.TryParse(texteNombre, NumberStyles.Any, culture, out double relu)
                    && Math.Abs(relu - 1234.5) < 0.001,
                    $"{nom} : nombre affiché « {texteNombre} » non relisible dans la culture (attendu 1234.5)");
                ctx.Journal($"{nom} : date « {texteDate} », heure « {texteHeure} », nombre « {texteNombre} »");
                ChronoAudit($"Culture {nom} (reformatage)");
            }
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = cultureInitiale;
            Thread.CurrentThread.CurrentUICulture = uiInitiale;
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-07 — Dates et heures extrêmes (classique manquant)
// ---------------------------------------------------------------------
public sealed class HormDatesExtremes : ScenarioBase
{
    public override string Id => "HORM-07";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Dates Min/Max, 29 février limites, heure 23:59:59 + pas";
    public override string Controle => "DatePickerCustom, TimePickerCustom";
    public override string Description =>
        "Bornes du calendrier : DateTime.MinValue (0001-01-01) et MaxValue (9999-12-31) posés et relus, " +
        "29 février des années bissextiles limites (2000 oui, 1900 non, 2024 oui), 31 décembre + 1 jour par " +
        "le pas, TimePicker à 23:59:59 puis pas qui traverse minuit, poses hors bornes (TimeSpan négatif, " +
        "24:00) : décision de Samuel du 2026-12-04 — la valeur est coercée dans [00:00, 24:00) " +
        "(modulo 24 h : 24:00 → 00:00, -1 h → 23:00, 25:30 → 01:30), sans crash. " +
        "Aucune pose ne doit lever ni produire une date incohérente.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 295-950 ms. Dominant à nommer au prochain run :
    // poses de dates extrêmes, ouverture du sélecteur
    // d'heure et poses hors bornes coercées — chronos de
    // section ajoutés ci-dessous. Seuil 10 000 sans mesure
    // à l'appui (×10,5 le max) : signalé, conservé.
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
        var date = new DatePickerCustom { Width = 280 };
        var heure = new TimePickerCustom { Width = 280, MinuteStep = 1 };
        var panneau = new StackPanel();
        panneau.Children.Add(date);
        panneau.Children.Add(heure);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        foreach (DateTime d in new[]
        {
            DateTime.MinValue, DateTime.MaxValue,
            new DateTime(2000, 2, 29), new DateTime(2024, 2, 29),
            new DateTime(1900, 2, 28), new DateTime(2026, 12, 31)
        })
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            date.SelectedDate = d;
            await ctx.PomperAsync();
            ctx.Journal($"Date posée {d:yyyy-MM-dd} → relue {date.SelectedDate:yyyy-MM-dd}");
            ctx.Verifier(date.SelectedDate != null, $"Date {d:yyyy-MM-dd} : SelectedDate retombée à null");
            ctx.VerifierEgal(d.Date, (date.SelectedDate ?? DateTime.MinValue).Date,
                $"Date {d:yyyy-MM-dd} relue");
        }

        ChronoAudit("Poses de dates extrêmes");
        heure.SelectedTime = new TimeSpan(23, 59, 59);
        await ctx.PomperAsync();
        ctx.Journal($"Heure 23:59:59 → relue {heure.SelectedTime}");
        ctx.Verifier(heure.SelectedTime != null, "Heure 23:59:59 : SelectedTime retombée à null");
        ctx.Verifier((heure.SelectedTime ?? TimeSpan.Zero).TotalSeconds >= 23 * 3600 + 59 * 60,
            $"Heure 23:59:59 relue {heure.SelectedTime} (perte de la dernière minute)");

        // Ouverture/fermeture sans choix (round 4, garde
        // anti-commit fantôme) : le texte affiché « 23:59 » ne
        // doit pas réécrire SelectedTime en 23:59:00 quand le
        // focus quitte le champ pour le sélecteur.
        heure.IsDropDownOpen = true;
        await ctx.PomperAsync();
        heure.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(new TimeSpan(23, 59, 59), heure.SelectedTime ?? TimeSpan.Zero,
            $"Heure après ouverture/fermeture sans choix : {heure.SelectedTime}, attendu 23:59:59 intact");

        ChronoAudit("Heure 23:59:59 + ouverture/fermeture sans choix");
        // Poses hors bornes : décision de Samuel du
        // 2026-12-04 — SelectedTime est coercé dans
        // [00:00, 24:00) modulo 24 h (remplace le contrat
        // v57 C10/C11b « valeur jamais réécrite »). On
        // prouve la valeur coercée ET l'affichage, sans
        // crash.
        foreach ((TimeSpan t, TimeSpan attendu, string affichage) in new[]
        {
            (TimeSpan.FromHours(24), TimeSpan.Zero, "00:00"),
            (TimeSpan.FromHours(-1), new TimeSpan(23, 0, 0), "23:00"),
            (TimeSpan.FromDays(3), TimeSpan.Zero, "00:00"),
            (TimeSpan.FromHours(25) + TimeSpan.FromMinutes(30), new TimeSpan(1, 30, 0), "01:30"),
        })
        {
            heure.SelectedTime = t;
            await ctx.PomperAsync();
            string texte = HormAide.TexteChamp(heure);
            ctx.Journal($"Heure hors bornes {t} → relue {heure.SelectedTime}, affichée « {texte} »");
            ctx.VerifierEgal(attendu, heure.SelectedTime ?? TimeSpan.Zero,
                $"Heure {t} : valeur relue {heure.SelectedTime}, attendu coercée {attendu}");
            ctx.Verifier(texte.Contains(affichage),
                $"Heure {t} : affichage « {texte} », attendu « {affichage} »");
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-08 — 5 000 contrôles (dopé : MAX-01 ×5)
// ---------------------------------------------------------------------
public sealed class Horm5000Controles : ScenarioBase
{
    public override string Id => "HORM-08";
    public override string Groupe => "Stress hormones";
    public override string Titre => "5 000 contrôles (31 types) : création, layout, thème";
    public override string Controle => "Tous (31 types en rotation)";
    public override string Description =>
        "MAX-01 poussé ×5 : 5 000 contrôles couvrant les 31 types, création + layout + bascule de thème " +
        "chronométrés séparément, mémoire journalisée à chaque phase. Phase 2 (dictionnaire fusionné) : " +
        "4 bascules répétées chronométrées avec ratio thème/layout vérifié (< 3,0), entrées consommateur " +
        "(clé étrangère racine préservée, pose directe Theme* écrasée à la bascule, dictionnaire fusionné " +
        "du consommateur préservé avec priorité du thème, clé étrangère dans le dictionnaire de thème " +
        "recopiée), et aucun contrôle sans ressource après bascule. Seuil Lent provisoire 300 s (Ctrl+F5), " +
        "à recalibrer après le premier run du dictionnaire fusionné : le premier layout de 5 000 templates " +
        "XAML et une vague d'invalidation par bascule sont les coûts dominants ; un dépassement franc " +
        "signalerait un coût quadratique (mesures en boucle, templates reconstruits, vagues multiples). " +
        "Chaque type doit apparaître ≥ 161 fois (5 000 / 31). Timeout 600 s : borne dure anti-gel, le " +
        "scénario reste annulable entre phases.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(600);
    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 157 503 ms). Dominant nommé par les chronos : bascule
    // de thème 134 381 ms contre layout initial 22 633 ms et
    // création 304 ms. ApplyTheme est O(10) poses de
    // pinceaux ; le coût est l'invalidation des références
    // de ressources des 5 000 templates + re-layout du
    // StackPanel non virtualisé (5 000 enfants mesurés) +
    // re-rendu — linéaire en éléments, inhérent à WPF à
    // cette échelle. Les chronos séparés ci-dessous nomment
    // la part synchrone vs layout/rendu au prochain run ;
    // une dérive quadratique se verrait dans le ratio
    // thème/layout (ici ~5,9).
    // Dictionnaire fusionné (HORM-08, variante A) : les 10
    // poses deviennent un remplacement en bloc (1 vague au
    // lieu de 10). Attendu sur machine lente : phase thème
    // ~20-32 s (ratio ~1,0-1,4), total avec phase 2 ~180 s.
    // Seuil provisoire 300 s = attendu × ~1,7, à recalibrer
    // au premier run (mesuré × 1,07, comme HORM-09). Le filet
    // durable est le ratio thème/layout < 3,0 vérifié en
    // phase 2 (avant patch : 4,36 au run 0f2d321).
    public override long SeuilLentMs => 300000;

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
            long creation = ctx.Chronometrer("Création de 5 000 contrôles", () =>
            {
                for (int i = 0; i < 5000; i++)
                {
                    if (i % 500 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                    panneau.Children.Add(MaxAide.Creer31(i));
                }
            });
            long layout = await ctx.ChronometrerAsync("Layout + rendu (5 000 contrôles)", async () =>
            {
                await ctx.PomperAsync();
                defilement.UpdateLayout();
            });
            ctx.Journal($"Création {creation} ms + layout {layout} ms ; mémoire {FabriqueStress.Kio(avant)} → {FabriqueStress.Kio(ctx.Memoire())}");
            ctx.VerifierEgal(5000, panneau.Children.Count, "Nombre de contrôles créés");
            var parType = panneau.Children.Cast<FrameworkElement>()
                .GroupBy(c => c.GetType().Name).ToDictionary(g => g.Key, g => g.Count());
            ctx.VerifierEgal(31, parType.Count, "Types distincts");
            ctx.Verifier(parType.Values.Min() >= 161,
                $"Rotation incomplète : un type n'apparaît que {parType.Values.Min()} fois");

            ctx.Chronometrer("ApplyTheme synchrone (10 pinceaux + événement)", () =>
                ThemeManager.ApplyTheme("Dark"));
            await ctx.ChronometrerAsync("Thème : pompe + layout/rendu (5 000 contrôles)", async () =>
            {
                await ctx.PomperAsync();
                defilement.UpdateLayout();
            });
            ctx.Journal($"Mémoire après thème : {FabriqueStress.Kio(ctx.Memoire())}");

            // ---- Phase 2 : dictionnaire fusionné (HORM-08) ----
            // Bascules répétées chronométrées, entrées
            // consommateur, aucun contrôle sans ressource.
            // Nettoyage en finally local : Verifier lève
            // AnomalieException, le harnais ne doit garder ni
            // sonde ni entrées de test.
            var ressources = Application.Current.Resources;
            int fusionnesAvant = ressources.MergedDictionaries.Count;
            var sonde = new Border { Width = 4, Height = 4 };
            sonde.SetResourceReference(Border.BackgroundProperty, ThemeManager.AccentKey);
            panneau.Children.Insert(0, sonde);
            ResourceDictionary? dictConsommateur = null;
            int themeChangedPhase2 = 0;
            EventHandler<ThemeChangedEventArgs> compteur = (_, _) => themeChangedPhase2++;
            try
            {
                // Bascules répétées : 4 thèmes, chronos + ratio.
                // Le ratio thème/layout est le filet durable du
                // remplacement en bloc (avant patch : 4,36 au run
                // 0f2d321 ; attendu ~1,0-1,4 ; seuil 3,0 =
                // régression franche, vagues multiples).
                ThemeManager.ThemeChanged += compteur;
                foreach (string nom in new[] { "Light", "Green", "Sunset", "Dark" })
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    ctx.Chronometrer($"ApplyTheme synchrone ({nom})", () => ThemeManager.ApplyTheme(nom));
                    long pompe = await ctx.ChronometrerAsync($"Thème {nom} : pompe + layout/rendu", async () =>
                    {
                        await ctx.PomperAsync();
                        defilement.UpdateLayout();
                    });
                    double ratio = layout > 0 ? (double)pompe / layout : 0;
                    ctx.Journal($"Ratio thème/layout ({nom}) : {ratio.ToString("0.00", CultureInfo.InvariantCulture)}");
                    ctx.Verifier(ratio < 3.0,
                        $"Ratio thème/layout {nom} = {ratio.ToString("0.00", CultureInfo.InvariantCulture)} ≥ 3,0 : remplacement en bloc inefficace (vagues multiples ?)");
                    ctx.VerifierEgal(nom, ThemeManager.CurrentName, $"CurrentName après {nom}");
                    Theme themeAttendu = ThemeManager.Themes[nom];
                    var fond = Application.Current.TryFindResource(ThemeManager.BackgroundKey) as SolidColorBrush;
                    ctx.Verifier(fond != null && fond.Color == ((SolidColorBrush)themeAttendu.Background).Color,
                        $"ThemeBackground après {nom} : attendu {((SolidColorBrush)themeAttendu.Background).Color}, obtenu {fond?.Color}");
                    var accentSonde = sonde.Background as SolidColorBrush;
                    ctx.Verifier(accentSonde != null && accentSonde.Color == ((SolidColorBrush)themeAttendu.Accent).Color,
                        $"Sonde ThemeAccent après {nom} : attendu {((SolidColorBrush)themeAttendu.Accent).Color}, obtenu {accentSonde?.Color}");
                }
                ThemeManager.ThemeChanged -= compteur;
                ctx.VerifierEgal(4, themeChangedPhase2, "ThemeChanged pendant les 4 bascules");
                ctx.VerifierEgal(fusionnesAvant, ressources.MergedDictionaries.Count,
                    "Nombre de dictionnaires fusionnés après 4 bascules (slot de thème unique)");

                // Entrées consommateur — lectures synchrones
                // (la ré-évaluation DynamicResource a lieu pendant
                // la vague ; pas de pompe pleine taille ici).
                // (1) Clé étrangère dans la racine : préservée.
                ressources["Horm08CleConsommateur"] = Brushes.Magenta;
                ThemeManager.ApplyTheme("Light");
                ctx.Verifier(ReferenceEquals(Brushes.Magenta, Application.Current.TryFindResource("Horm08CleConsommateur")),
                    "Clé étrangère racine perdue à la bascule");

                // (2) Pose directe Theme* : effet immédiat,
                // écrasée à la bascule (variante A).
                ressources[ThemeManager.AccentKey] = Brushes.Magenta;
                ctx.Verifier((sonde.Background as SolidColorBrush)?.Color == Colors.Magenta,
                    "Pose directe ThemeAccent sans effet immédiat");
                ThemeManager.ApplyTheme("Green");
                ctx.Verifier((sonde.Background as SolidColorBrush)?.Color == ((SolidColorBrush)ThemeManager.Green.Accent).Color,
                    "Pose directe ThemeAccent non écrasée par ApplyTheme (variante A)");
                ctx.Journal($"Keys racine contient ThemeAccent après migration : {ressources.Keys.Cast<object>().Contains(ThemeManager.AccentKey)} (info sémantique Keys)");

                // (3) Dictionnaire fusionné du consommateur :
                // préservé, clé étrangère résolue, thème
                // prioritaire sur les clés Theme*.
                dictConsommateur = new ResourceDictionary
                {
                    { "Horm08Fusion", Brushes.Cyan },
                    { ThemeManager.SurfaceKey, Brushes.Magenta },
                };
                ressources.MergedDictionaries.Add(dictConsommateur);
                ThemeManager.ApplyTheme("Sunset");
                ctx.Verifier(ressources.MergedDictionaries.Contains(dictConsommateur),
                    "Dictionnaire fusionné du consommateur retiré par ApplyTheme");
                ctx.Verifier(ReferenceEquals(Brushes.Cyan, Application.Current.TryFindResource("Horm08Fusion")),
                    "Clé étrangère du dictionnaire consommateur perdue");
                var surface = Application.Current.TryFindResource(ThemeManager.SurfaceKey) as SolidColorBrush;
                ctx.Verifier(surface != null && surface.Color == ((SolidColorBrush)ThemeManager.Sunset.Surface).Color,
                    "ThemeSurface du dictionnaire consommateur bat le thème (priorité cassée)");
                ressources.MergedDictionaries.Remove(dictConsommateur);
                dictConsommateur = null;

                // (4) Clé étrangère dans le dictionnaire de
                // thème : recopiée à la bascule.
                ResourceDictionary? dictTheme = ressources.MergedDictionaries
                    .FirstOrDefault(d => d.Contains(ThemeManager.BackgroundKey) && d.Contains(ThemeManager.WarningKey));
                ctx.Verifier(dictTheme != null, "Dictionnaire de thème introuvable dans MergedDictionaries");
                dictTheme!["Horm08Etrangere"] = Brushes.Lime;
                ThemeManager.ApplyTheme("Light");
                ctx.Verifier(ReferenceEquals(Brushes.Lime, Application.Current.TryFindResource("Horm08Etrangere")),
                    "Clé étrangère du dictionnaire de thème non recopiée");

                // Aucun contrôle sans ressource (thème final :
                // Light), après une pompe + layout complets.
                await ctx.PomperAsync();
                defilement.UpdateLayout();
                int sansRessource = 0;
                int foregroundFaux = 0;
                foreach (FrameworkElement element in panneau.Children.Cast<FrameworkElement>())
                {
                    if (element.TryFindResource(ThemeManager.BackgroundKey) is not Brush) sansRessource++;
                    if (element is Control controle)
                    {
                        ValueSource source = DependencyPropertyHelper.GetValueSource(controle, Control.ForegroundProperty);
                        bool fgOk = controle.Foreground is SolidColorBrush fg
                            && fg.Color == ((SolidColorBrush)ThemeManager.Light.Foreground).Color;
                        if (source.IsExpression && !fgOk) foregroundFaux++;
                    }
                }
                ctx.VerifierEgal(0, sansRessource, "Contrôles sans ThemeBackground résoluble");
                ctx.VerifierEgal(0, foregroundFaux, "Foreground par référence ≠ thème Light");
                ctx.Journal($"Mémoire après phase 2 : {FabriqueStress.Kio(ctx.Memoire())}");
            }
            finally
            {
                ThemeManager.ThemeChanged -= compteur;
                panneau.Children.Remove(sonde);
                ressources.Remove("Horm08CleConsommateur");
                if (dictConsommateur != null) ressources.MergedDictionaries.Remove(dictConsommateur);
                ResourceDictionary? dictThemeFinal = ressources.MergedDictionaries
                    .FirstOrDefault(d => d.Contains(ThemeManager.BackgroundKey) && d.Contains(ThemeManager.WarningKey));
                dictThemeFinal?.Remove("Horm08Etrangere");
            }
        }
        finally
        {
            FabriqueStress.RestaurerTheme(themeInitial);
        }
    }
}

// ---------------------------------------------------------------------
// HORM-09 — 1 000 popups en rafale (dopé : MAX-03 ×5)
// ---------------------------------------------------------------------
public sealed class Horm1000Popups : ScenarioBase
{
    public override string Id => "HORM-09";
    public override string Groupe => "Stress hormones";
    public override string Titre => "1 000 ouvertures de popups en rafale : aucun orphelin";
    public override string Controle => "ComboBoxCustom, DatePickerCustom, TimePickerCustom, ColorPickerCustom, AutoCompleteBoxCustom, SearchBoxCustom";
    public override string Description =>
        "200 rondes × 5 contrôles à popup = 1 000 ouvertures/fermetures en rafale, chacune vérifiée " +
        "(IsDropDownOpen vrai après ouverture, faux après fermeture), plus une phase de 5 popups ouverts " +
        "simultanément (SearchBox inclus, balayage famille 2026-12-06 : même exemption Popup frère), " +
        "un filet réarmement (frères fermés par code + focus au contenu principal : les listes exemptées " +
        "doivent se fermer, re-vérification 2026-12-06), " +
        "puis un départ clavier de l'AutoComplete et du SearchBox vers le contenu principal (leurs listes " +
        "doivent se fermer ; les focalisations différées des Popups frères, elles, ne doivent pas les " +
        "fermer — parité ComboBox natif, triage HORM-09). À la fin : aucun IsDropDownOpen vrai, aucun " +
        "Popup orphelin dans l'arbre. Round 4 : mesuré 85 754 ms, blocs de 100 cycles stables " +
        "(6 720 à 10 732 ms, sans dérive = pas de fuite) : chaque ronde paie 10 pompes " +
        "(ouverture/fermeture × 5 contrôles), chacune avec création HWND du Popup et layout de son " +
        "contenu (calendrier, palette, listes) — coût WPF inhérent. Run 0f2d321 (machine lente, " +
        "triage 2026-12-06) : blocs de 100 cycles de 23 329 à 28 709 ms (moyenne ~27,1 s, soit " +
        "~1,35 s/ronde et ~271 s extrapolées pour les 200 rondes, phase simultanée en sus) — " +
        "facteur ~3,2× vs round 4, blocs stables sans coût croissant (plateau 27–29 s après le " +
        "bloc 5, moyenne 3 derniers / 3 premiers ≈ 1,11 = pas de fuite, le GEL à 240 s était un " +
        "dépassement de coût, pas une attente circulaire). Timeout 480 s = coût mesuré machine " +
        "lente (~280 s phase simultanée incluse) × ~1,7 : un vrai gel reste attrapé, le coût " +
        "légitime ne l'est plus. Seuil Lent 300 s = mesuré × ~1,07. Filets fuite : le Seuil Lent " +
        "et la dérive par bloc, maintenant vérifiée (moyenne des 3 derniers blocs < moyenne des " +
        "3 premiers × 1,6), pas seulement journalisée.";
    public override bool Dangereux => true;
    // Recalibrage run 0f2d321 (voir Description) : coût
    // mesuré ~271 s sur machine lente (blocs stables
    // 23–29 s, pas de dérive) ; timeout 480 s ≈ mesuré
    // phase simultanée incluse × ~1,7, seuil Lent 300 s
    // ≈ mesuré × ~1,07.
    public override TimeSpan Timeout => TimeSpan.FromSeconds(480);
    public override long SeuilLentMs => 300000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var combo = new ComboBoxCustom { Width = 260, ItemsSource = new[] { "Un", "Deux", "Trois" } };
        var date = new DatePickerCustom { Width = 260 };
        var heure = new TimePickerCustom { Width = 260 };
        var couleur = new ColorPickerCustom { Width = 260 };
        var auto = new AutoCompleteBoxCustom { Width = 260, ItemsSource = new[] { "Élément 1", "Élément 2" } };
        var recherche = new SearchBoxCustom { Width = 260, ItemsSource = new[] { "Élément 1", "Élément 2" } };
        var panneau = new StackPanel();
        panneau.Children.Add(combo);
        panneau.Children.Add(date);
        panneau.Children.Add(heure);
        panneau.Children.Add(couleur);
        panneau.Children.Add(auto);
        panneau.Children.Add(recherche);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        // Fenêtre active requise : un Popup StaysOpen=false
        // se ferme proprement quand la fenêtre se désactive
        // (parité native) et la liaison TwoWay recopie
        // IsDropDownOpen=false ; les popups à capture tenue
        // par le contrôle (ComboBox, ColorPicker et
        // TimePicker depuis le triage run 0f2d321) ferment
        // de même sur capture perdue hors fenêtre — sans
        // activation, un clic ailleurs pendant le run fait
        // échouer une ronde au hasard (round 5 :
        // DatePicker ronde 26).
        Window.GetWindow(ctx.Zone)?.Activate();
        await ctx.PomperAsync();
        ctx.Journal($"Fenêtre du harnais active : {Window.GetWindow(ctx.Zone)?.IsActive}");

        var cibles = new (string Nom, Func<bool> Ouvert, Action<bool> Poser)[]
        {
            ("ComboBox", () => combo.IsDropDownOpen, v => combo.IsDropDownOpen = v),
            ("DatePicker", () => date.IsDropDownOpen, v => date.IsDropDownOpen = v),
            ("TimePicker", () => heure.IsDropDownOpen, v => heure.IsDropDownOpen = v),
            ("ColorPicker", () => couleur.IsDropDownOpen, v => couleur.IsDropDownOpen = v),
            ("AutoComplete", () => auto.IsDropDownOpen, v =>
            {
                // Ouverture façon utilisateur (round 4) : la liste
                // ne s'ouvre que champ focalisé (garde
                // anti-ouverture au chargement, RefreshSuggestions)
                // — poser Text sans focus ne doit pas ouvrir, comme
                // un ComboBox éditable de base. On focalise, puis
                // on retape (Text "" puis "Élément" : reposer la
                // même valeur ne relancerait pas TextChanged).
                if (v) { auto.Focus(); auto.Text = string.Empty; auto.Text = "Élément"; }
                else auto.IsDropDownOpen = false;
            }),
        };

        var chronoBloc = Stopwatch.StartNew();
        var blocsMs = new List<long>();
        for (int ronde = 0; ronde < 200; ronde++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            foreach (var (nom, ouvert, poser) in cibles)
            {
                poser(true);
                await ctx.PomperAsync();
                if (!ouvert())
                {
                    // Vol de focus possible pendant la pompe
                    // (ronde 148 du run 87032df) : réactivation
                    // + un réessai avant de conclure.
                    ctx.Journal($"{nom} : fermé après pompe à la ronde {ronde} (fenêtre active={Window.GetWindow(ctx.Zone)?.IsActive}) — réactivation et réessai");
                    await ctx.ReactiverFenetreAsync();
                    poser(true);
                    await ctx.PomperAsync();
                }
                ctx.Verifier(ouvert(), $"{nom} : popup non ouvert à la ronde {ronde} (fenêtre active={Window.GetWindow(ctx.Zone)?.IsActive})");
                poser(false);
                await ctx.PomperAsync();
                ctx.Verifier(!ouvert(), $"{nom} : popup toujours ouvert après fermeture (ronde {ronde})");
            }
            if (ronde % 20 == 19)
            {
                blocsMs.Add(chronoBloc.ElapsedMilliseconds);
                ctx.Journal($"Rondes {ronde - 19}–{ronde} : {chronoBloc.ElapsedMilliseconds} ms pour 100 cycles");
                ctx.Progression($"ronde {ronde}/1000");
                chronoBloc.Restart();
            }
        }
        // Dérive par bloc vérifiée (triage run 0f2d321) :
        // un coût croissant par cycle (fuite HWND, cache
        // qui grossit) fait monter les blocs ; le coût
        // WPF inhérent reste stable (run 0f2d321 : blocs
        // 23–29 s, moyenne 3 derniers / 3 premiers
        // ≈ 1,11). Borne 1,6 : très au-dessus du bruit
        // machine mesuré, très au-dessous d'une dérive
        // de fuite sur 1 000 cycles.
        double moyennePremiers = blocsMs.Take(3).Average();
        double moyenneDerniers = blocsMs.Skip(blocsMs.Count - 3).Average();
        ctx.Journal($"Dérive par bloc : 3 premiers {moyennePremiers:F0} ms, 3 derniers {moyenneDerniers:F0} ms (ratio {moyenneDerniers / moyennePremiers:F2})");
        ctx.Verifier(moyenneDerniers < moyennePremiers * 1.6,
            $"Dérive par bloc : 3 derniers blocs {moyenneDerniers:F0} ms vs 3 premiers {moyennePremiers:F0} ms (ratio {moyenneDerniers / moyennePremiers:F2}, borne 1,6 — coût croissant par cycle, fuite probable)");

        // Phase simultanée : les 5 ouverts ensemble, puis tout fermer.
        // Poses DP directes (round 4) : ouvrir le DatePicker
        // déplace le focus dans le calendrier ; repasser par
        // Focus() sur l'AutoComplete ensuite serait un geste
        // utilisateur contradictoire. Les suggestions de
        // l'AutoComplete sont déjà calculées (rondes ci-dessus) :
        // IsDropDownOpen=true ouvre sa Popup sans refiltrer.
        // Mécanisme (triage HORM-09, run 507d5b1) : à
        // l'ouverture, ComboBox/Date/Time/Color focalisent leur
        // Popup en différé (FocaliserPopupDiffere, priorité
        // Send, parité ComboBox natif BeginInvoke Send →
        // NavigateToItem). L'AutoComplete garde le focus des
        // rondes séquentielles ; pendant la pompe, ces
        // focalisations différées le lui volent. Le ComboBox
        // natif n'a aucun OnLostKeyboardFocus (fermeture par
        // capture souris, sources WPF) : l'AutoComplete exempte
        // donc le focus accueilli par un Popup frère de la même
        // fenêtre, et les 5 restent ouverts ensemble. La
        // Les captures SubTree coexistantes tolèrent cette
        // ouverture programmatique simultanée (pile de
        // capture WPF ; run 507d5b1 : Combo + 3 Popups
        // StaysOpen=false ouverts ensemble à la
        // vérification ; depuis le triage run 0f2d321,
        // ColorPicker et TimePicker tiennent leur capture
        // comme le ComboBox, DatePicker/AutoComplete/
        // SearchBox restent en capture PopupRoot).
        combo.IsDropDownOpen = true;
        date.IsDropDownOpen = true;
        heure.IsDropDownOpen = true;
        couleur.IsDropDownOpen = true;
        auto.IsDropDownOpen = true;
        recherche.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Journal($"Phase simultanée : focus clavier = {Keyboard.FocusedElement?.GetType().Name ?? "null"}");
        foreach (var (nom, ouvert, _) in cibles)
            ctx.Verifier(ouvert(), $"{nom} : non ouvert en phase simultanée");
        ctx.Verifier(recherche.IsDropDownOpen, "SearchBox : non ouvert en phase simultanée");
        // Filet réarmement (re-vérification 2026-12-06) :
        // l'exemption Popup frère ne faisait que ne pas
        // fermer au départ du focus — quand les frères se
        // ferment ensuite et que le focus revient au
        // contenu principal, aucun OnLostKeyboardFocus ne
        // repart chez l'AutoComplete/SearchBox : leurs
        // listes restaient ouvertes indéfiniment. Fermer
        // tous les frères par code, puis focaliser le
        // contenu principal : la surveillance armée à
        // l'exemption doit fermer les deux listes.
        combo.IsDropDownOpen = false;
        date.IsDropDownOpen = false;
        heure.IsDropDownOpen = false;
        couleur.IsDropDownOpen = false;
        combo.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(!auto.IsDropDownOpen,
            "AutoComplete : liste périmée ouverte après fermeture des Popups frères (réarmement)");
        ctx.Verifier(!recherche.IsDropDownOpen,
            "SearchBox : liste périmée ouverte après fermeture des Popups frères (réarmement)");
        // Réouvrir pour les filets départ clavier ci-dessous.
        auto.Focus();
        auto.Text = string.Empty;
        auto.Text = "Élément";
        recherche.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Verifier(auto.IsDropDownOpen, "AutoComplete : non rouvert après le filet réarmement");
        ctx.Verifier(recherche.IsDropDownOpen, "SearchBox : non rouvert après le filet réarmement");
        // Filet départ clavier (triage HORM-09) : refocaliser
        // l'AutoComplete (sa liste reste ouverte), puis partir
        // vers le contenu principal (le ComboBox lui-même, hors
        // de tout Popup) : la liste doit se fermer — l'exemption
        // Popup frère ne doit pas neutraliser la fermeture sur
        // départ clavier de l'équipe A.
        auto.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(auto.IsDropDownOpen, "AutoComplete : fermé après refocalisation en phase simultanée");
        combo.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(!auto.IsDropDownOpen, "AutoComplete : toujours ouvert après départ clavier vers le contenu principal");
        // Même filet départ clavier pour SearchBox (balayage
        // famille 2026-12-06) : refocaliser (liste ouverte),
        // puis partir vers le contenu principal : fermeture.
        recherche.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(recherche.IsDropDownOpen, "SearchBox : fermé après refocalisation en phase simultanée");
        combo.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(!recherche.IsDropDownOpen, "SearchBox : toujours ouvert après départ clavier vers le contenu principal");
        recherche.IsDropDownOpen = false;
        foreach (var (_, _, poser) in cibles) poser(false);
        await ctx.PomperAsync();
        ctx.Verifier(MaxAide.PopupOuvert(ctx.Zone) == null,
            "Popup orphelin dans la zone après 1 000 cycles + phase simultanée");
    }
}

// ---------------------------------------------------------------------
// HORM-19 — Filet capture ColorPicker/TimePicker (triage run 0f2d321)
// ---------------------------------------------------------------------
public sealed class HormCaptureColorTime : ScenarioBase
{
    public override string Id => "HORM-19";
    public override string Groupe => "Stress hormones";
    public override string Titre => "ColorPicker/TimePicker/ComboBox : 200 ouvertures en rafale, capture tenue";
    public override string Controle => "ColorPickerCustom, TimePickerCustom, ComboBoxCustom";
    public override string Description =>
        "Filet du triage run 0f2d321 (MAX-03 ronde 29, HORM-09 ronde 177 : ColorPicker refermé tout " +
        "seul pendant la pompe — capture PopupRoot StaysOpen=false perdue sans recapture, liaison " +
        "TwoWay recopiant IsDropDownOpen=false ; même correctif que ComboBoxCustom UIA-07 : " +
        "StaysOpen=true, capture SubTree tenue par le contrôle, recapture si elle tombe à null, " +
        "fermeture si elle part hors sous-arbre, crochet de recapture après drag dans le contenu, " +
        "filet de resynchronisation DP/Popup). 200 rondes × 2 contrôles : pose IsDropDownOpen, " +
        "vérification immédiate (DP vrai), pompe, vérification après pompes (DP vrai, Popup.IsOpen " +
        "vrai et connecté, capture tenue par le contrôle ou son sous-arbre), fermeture vérifiée " +
        "(DP faux, Popup fermé, capture relâchée). À chaque échec, l'état complet est journalisé " +
        "avant l'anomalie (DP, Popup.IsOpen, connexion, Mouse.Captured, focus clavier, fenêtre " +
        "active, DirectlyOver) pour trancher le mécanisme au prochain run si ça retombe. Phases " +
        "capture : capture Element posée sur le contenu (champ Hex / flèche heure) puis relâchée " +
        "(le popup doit rester ouvert et la capture revenir au contrôle — crochet après drag) ; " +
        "capture posée hors sous-arbre (bouton témoin du contenu principal) : le popup doit se " +
        "fermer ; MouseDown capturé synthétique sur le contrôle (OriginalSource == contrôle) : " +
        "fermeture, comme un clic extérieur. Phases re-vérification 2026-12-06 : Échap réel " +
        "(événement routé PreviewKeyDown sur le contenu du Popup focalisé, puis sur le champ " +
        "principal — bouton du champ ColorPicker, champ texte et bouton horloge TimePicker ; " +
        "ColorPicker doit restaurer la couleur d'ouverture sans ColorConfirmed), fermeture " +
        "programmatique pendant une capture du contenu (la capture doit être relâchée, pas " +
        "laissée au contenu d'une Popup fermée), retrait du contrôle de l'arbre Popup ouverte " +
        "(fermeture propre, aucun orphelin, réouverture après réinsertion), deux frères " +
        "simultanés (ouverture du second pendant que le premier tient la capture, puis pendant " +
        "un drag simulé du premier : les deux restent ouverts, la fermeture du second rend la " +
        "capture au premier par réarmement, une capture hors Popup ferme ensuite). Phases ComboBox " +
        "(re-vérification INCC faible : adoption du patron capture ColorPicker/TimePicker, RA5.8 — " +
        "l'ancien OnLostMouseCapture fermait sur tout vol de capture frère et n'avait aucun crochet " +
        "contenu : la relâche d'un drag de scrollbar laissait la Popup sans capture, le clic " +
        "extérieur ne fermait plus, et la phase simultanée HORM-09 échouait) : ComboBox dans la " +
        "rafale et toutes les phases capture/Échap/retrait ci-dessus, drag de scrollbar réel " +
        "(capture au Thumb de la liste, relâche : popup ouvert, capture revenue au contrôle), " +
        "frères ComboBox + ColorPicker simultanés (les deux restent ouverts, la fermeture du frère " +
        "rend la capture au ComboBox par réarmement, vol pendant un drag de scrollbar). Coût : taux " +
        "HORM-09 run 0f2d321 ~271 ms/cycle machine lente × 600 cycles ≈ 163 s + phases ; seuil Lent " +
        "200 s, timeout 300 s.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(300);
    // Audit SeuilLentMs 2026-12-06 : aucune mesure
    // n'existe encore (scénario nouveau, jamais exécuté
    // dans les journaux disponibles). Coût dominant à
    // nommer au premier run : chronos par bloc de 50
    // rondes et par phase (capture, Échap, frères) ajoutés
    // ci-dessous. Seuil 200 000 sans aucune mesure à
    // l'appui : signalé à l'audit, conservé comme garde
    // anti-gel en attendant la première mesure.
    public override long SeuilLentMs => 200000;

    private static Popup? PopupDe(FrameworkElement controle)
    {
        if (controle is Popup p) return p;
        int enfants = VisualTreeHelper.GetChildrenCount(controle);
        for (int i = 0; i < enfants; i++)
        {
            if (VisualTreeHelper.GetChild(controle, i) is FrameworkElement enfant)
            {
                Popup? trouve = PopupDe(enfant);
                if (trouve != null) return trouve;
            }
        }
        return null;
    }

    private static bool CaptureTenue(FrameworkElement controle, Popup? popup)
    {
        if (Mouse.Captured is not DependencyObject capture) return false;
        if (popup?.Child is Visual contenu && capture is Visual visuel
            && (ReferenceEquals(visuel, contenu) || contenu.IsAncestorOf(visuel)))
            return true;
        DependencyObject? noeud = capture;
        while (noeud != null)
        {
            if (ReferenceEquals(noeud, controle)) return true;
            noeud = VisualTreeHelper.GetParent(noeud)
                ?? LogicalTreeHelper.GetParent(noeud);
        }
        return false;
    }

    private static string NomElement(object? element)
    {
        if (element == null) return "null";
        string nom = element is FrameworkElement fe && !string.IsNullOrEmpty(fe.Name)
            ? $" Name={fe.Name}" : "";
        return $"{element.GetType().Name}{nom}";
    }

    private static string Etat(string nom, FrameworkElement controle, Func<bool> ouvert, Popup? popup)
    {
        bool connecte = popup?.Child != null
            && PresentationSource.FromVisual(popup.Child) != null;
        return $"{nom} : IsDropDownOpen={ouvert()}, Popup.IsOpen={popup?.IsOpen}, connecté={connecte}, " +
            $"Mouse.Captured={NomElement(Mouse.Captured)}, focus={NomElement(Keyboard.FocusedElement)}, " +
            $"fenêtre active={Window.GetWindow(controle)?.IsActive}, " +
            $"DirectlyOver={NomElement(Mouse.PrimaryDevice.DirectlyOver)}";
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
        var couleur = new ColorPickerCustom { Width = 260, SelectedColor = Colors.SteelBlue };
        var heure = new TimePickerCustom { Width = 260, SelectedTime = new TimeSpan(14, 30, 0) };
        // 50 items : la liste défile, le Thumb de scrollbar
        // existe pour la phase drag.
        var combo = new ComboBoxCustom
        {
            Width = 260,
            ItemsSource = Enumerable.Range(0, 50).Select(i => "Item " + i).ToList(),
            SelectedIndex = 0
        };
        var temoin = new Button { Content = "Témoin capture", Width = 160 };
        var panneau = new StackPanel();
        panneau.Children.Add(couleur);
        panneau.Children.Add(heure);
        panneau.Children.Add(combo);
        panneau.Children.Add(temoin);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        // Fenêtre active requise (même raison que HORM-09 :
        // capture perdue hors fenêtre = fermeture légitime).
        Window.GetWindow(ctx.Zone)?.Activate();
        await ctx.PomperAsync();
        ctx.Journal($"Fenêtre du harnais active : {Window.GetWindow(ctx.Zone)?.IsActive}");

        var cibles = new (string Nom, FrameworkElement Controle, Func<bool> Ouvert, Action<bool> Poser)[]
        {
            ("ColorPicker", couleur, () => couleur.IsDropDownOpen, v => couleur.IsDropDownOpen = v),
            ("TimePicker", heure, () => heure.IsDropDownOpen, v => heure.IsDropDownOpen = v),
            ("ComboBox", combo, () => combo.IsDropDownOpen, v => combo.IsDropDownOpen = v),
        };

        ctx.Etape("HORM-19 : rafale 200 rondes × 3 contrôles");
        // Rafale : 200 rondes, vérification immédiate puis après pompes.
        for (int ronde = 0; ronde < 200; ronde++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            foreach (var (nom, controle, ouvert, poser) in cibles)
            {
                Popup? popup = PopupDe(controle);
                poser(true);
                if (!ouvert())
                {
                    ctx.Journal("ÉCHEC immédiat — " + Etat(nom, controle, ouvert, popup));
                    ctx.Verifier(false, $"{nom} : IsDropDownOpen faux immédiatement après pose (ronde {ronde})");
                }
                await ctx.PomperAsync();
                if (!ouvert() || popup?.IsOpen != true || !CaptureTenue(controle, popup))
                {
                    // Fenêtre désactivée pendant la pompe
                    // (ronde 4 du run 87032df : fenêtre
                    // active=False, capture null, focus null
                    // — vol de focus, fermeture légitime) :
                    // réactivation + un réessai avant de
                    // conclure à un défaut de capture.
                    ctx.Journal("ÉCHEC après pompes (1er essai) — " + Etat(nom, controle, ouvert, popup) + " — réactivation et réessai");
                    await ctx.ReactiverFenetreAsync();
                    poser(true);
                    await ctx.PomperAsync();
                }
                if (!ouvert() || popup?.IsOpen != true || !CaptureTenue(controle, popup))
                {
                    ctx.Journal("ÉCHEC après pompes — " + Etat(nom, controle, ouvert, popup));
                    ctx.Verifier(false,
                        $"{nom} : popup non tenu après pompes (ronde {ronde}) — état journalisé ci-dessus");
                }
                poser(false);
                await ctx.PomperAsync();
                if (ouvert() || popup?.IsOpen == true || ReferenceEquals(Mouse.Captured, controle))
                {
                    ctx.Journal("ÉCHEC fermeture — " + Etat(nom, controle, ouvert, popup));
                    ctx.Verifier(false,
                        $"{nom} : fermeture incomplète (ronde {ronde}) — état journalisé ci-dessus");
                }
            }
            if (ronde % 50 == 49)
            {
                ctx.Journal($"Rafale : ronde {ronde} OK (200 ouvertures vérifiées par contrôle à la fin)");
                if ((ronde + 1) % 50 == 0) ChronoAudit($"Rafale rondes {ronde - 49}-{ronde} (200 ouvertures vérifiées)");
                ctx.Progression($"ronde {ronde}/200");
            }
        }
        ctx.Journal("Rafale terminée : 200 ouvertures/fermetures par contrôle, capture tenue à chaque vérification après pompes.");

        ChronoAudit("Rafale 200 rondes × 2 contrôles");
        // Phase capture volée par le contenu puis relâchée
        // (drag de curseur / appui tenu) : le popup reste
        // ouvert, la capture revient au contrôle.
        foreach (var (nom, controle, ouvert, poser) in cibles)
        {
            Popup? popup = PopupDe(controle);
            poser(true);
            await ctx.PomperAsync();
            ctx.Verifier(ouvert() && popup?.IsOpen == true, $"{nom} : non ouvert avant phase capture contenu");
            UIElement? contenu = nom switch
            {
                "ColorPicker" => couleur.Template?.FindName("PART_HexBox", couleur) as UIElement,
                "ComboBox" => combo.Template?.FindName("PART_ListBox", combo) as UIElement,
                _ => heure.Template?.FindName("PART_HourUpButton", heure) as UIElement
            };
            ctx.Verifier(contenu != null, $"{nom} : contenu du Popup introuvable pour la phase capture");
            Mouse.Capture(contenu, CaptureMode.Element);
            await ctx.PomperAsync();
            if (!ouvert())
            {
                ctx.Journal("ÉCHEC capture contenu — " + Etat(nom, controle, ouvert, popup));
                ctx.Verifier(false, $"{nom} : fermé par une capture du contenu (drag) — état journalisé ci-dessus");
            }
            Mouse.Capture(null);
            await ctx.PomperAsync();
            if (!ouvert() || !ReferenceEquals(Mouse.Captured, controle))
            {
                ctx.Journal("ÉCHEC recapture après drag — " + Etat(nom, controle, ouvert, popup));
                ctx.Verifier(false,
                    $"{nom} : capture non revenue au contrôle après relâche du contenu — état journalisé ci-dessus");
            }
            ctx.Journal($"{nom} : capture contenu tolérée, recapture au contrôle après relâche OK.");

            // Capture posée hors sous-arbre : fermeture
            // (équivalent capture d'un clic extérieur).
            Mouse.Capture(temoin, CaptureMode.Element);
            await ctx.PomperAsync();
            if (ouvert())
            {
                ctx.Journal("ÉCHEC capture extérieure — " + Etat(nom, controle, ouvert, popup));
                ctx.Verifier(false, $"{nom} : toujours ouvert après capture hors sous-arbre — état journalisé ci-dessus");
            }
            Mouse.Capture(null);
            await ctx.PomperAsync();
            ctx.Journal($"{nom} : capture hors sous-arbre -> fermeture OK.");

            // MouseDown capturé synthétique (OriginalSource
            // == contrôle) : fermeture, comme un clic
            // extérieur redirigé par la capture.
            poser(true);
            await ctx.PomperAsync();
            ctx.Verifier(ouvert() && ReferenceEquals(Mouse.Captured, controle),
                $"{nom} : non ouvert/capturé avant MouseDown synthétique");
            var clic = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = Mouse.MouseDownEvent,
                Source = controle
            };
            controle.RaiseEvent(clic);
            await ctx.PomperAsync();
            if (ouvert())
            {
                ctx.Journal("ÉCHEC MouseDown capturé — " + Etat(nom, controle, ouvert, popup));
                ctx.Verifier(false, $"{nom} : MouseDown capturé (OriginalSource=contrôle) n'a pas fermé — état journalisé ci-dessus");
            }
            ctx.Journal($"{nom} : MouseDown capturé synthétique -> fermeture OK.");
        }

        ChronoAudit("Phases capture (contenu, hors sous-arbre, MouseDown)");
        // Phases re-vérification 2026-12-06 : Échap réel,
        // fermeture pendant capture contenu, retrait de
        // l'arbre, deux frères simultanés.
        static void LeverEchap(UIElement cible)
        {
            var apercu = new KeyEventArgs(Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(cible), 0, Key.Escape)
            {
                RoutedEvent = Keyboard.PreviewKeyDownEvent,
                Source = cible
            };
            cible.RaiseEvent(apercu);
            if (!apercu.Handled)
            {
                var touche = new KeyEventArgs(Keyboard.PrimaryDevice,
                    PresentationSource.FromVisual(cible), 0, Key.Escape)
                {
                    RoutedEvent = Keyboard.KeyDownEvent,
                    Source = cible
                };
                cible.RaiseEvent(touche);
            }
        }

        int confirmations = 0;
        couleur.ColorConfirmed += (_, _) => confirmations++;

        foreach (var (nom, controle, ouvert, poser) in cibles)
        {
            Popup? popup = PopupDe(controle);
            // Échap dans le Popup (contenu focalisé) :
            // fermeture ; ColorPicker restaure la couleur
            // d'ouverture sans ColorConfirmed.
            poser(true);
            await ctx.PomperAsync();
            ctx.Verifier(ouvert() && popup?.IsOpen == true,
                $"{nom} : non ouvert avant Échap Popup");
            UIElement? contenuEchap = nom switch
            {
                "ColorPicker" => couleur.Template?.FindName("PART_HexBox", couleur) as UIElement,
                "ComboBox" => combo.Template?.FindName("PART_ListBox", combo) as UIElement,
                _ => heure.Template?.FindName("PART_HourUpButton", heure) as UIElement
            };
            ctx.Verifier(contenuEchap != null, $"{nom} : contenu Popup introuvable pour Échap");
            contenuEchap!.Focus();
            await ctx.PomperAsync();
            int confirmationsAvant = confirmations;
            if (nom == "ColorPicker") couleur.SelectedColor = Colors.Red;
            LeverEchap(contenuEchap);
            await ctx.PomperAsync();
            if (ouvert() || ReferenceEquals(Mouse.Captured, controle))
            {
                ctx.Journal("ÉCHEC Échap Popup — " + Etat(nom, controle, ouvert, popup));
                ctx.Verifier(false, $"{nom} : Échap Popup n'a pas fermé — état journalisé ci-dessus");
            }
            if (nom == "ColorPicker")
            {
                ctx.Verifier(couleur.SelectedColor == Colors.SteelBlue,
                    $"ColorPicker : Échap n'a pas restauré la couleur d'ouverture (relu {couleur.SelectedColor})");
                ctx.Verifier(confirmations == confirmationsAvant,
                    "ColorPicker : ColorConfirmed levé malgré Échap (annulation)");
            }
            ctx.Journal($"{nom} : Échap Popup -> fermeture OK.");

            // Échap depuis le champ principal (focus revenu
            // au champ pendant l'ouverture).
            poser(true);
            await ctx.PomperAsync();
            ctx.Verifier(ouvert(), $"{nom} : non ouvert avant Échap champ");
            UIElement? champ = nom switch
            {
                "ColorPicker" => couleur.Template?.FindName("PART_FieldButton", couleur) as UIElement,
                "ComboBox" => combo.Template?.FindName("PART_FieldButton", combo) as UIElement,
                _ => heure.Template?.FindName("PART_TimeTextBox", heure) as UIElement
            };
            ctx.Verifier(champ != null, $"{nom} : champ principal introuvable pour Échap");
            champ!.Focus();
            await ctx.PomperAsync();
            if (nom == "ColorPicker") couleur.SelectedColor = Colors.Red;
            LeverEchap(champ);
            await ctx.PomperAsync();
            if (ouvert())
            {
                ctx.Journal("ÉCHEC Échap champ — " + Etat(nom, controle, ouvert, popup));
                ctx.Verifier(false, $"{nom} : Échap champ principal n'a pas fermé — état journalisé ci-dessus");
            }
            if (nom == "ColorPicker")
                ctx.Verifier(couleur.SelectedColor == Colors.SteelBlue,
                    $"ColorPicker : Échap champ n'a pas restauré la couleur (relu {couleur.SelectedColor})");
            ctx.Journal($"{nom} : Échap champ principal -> fermeture OK.");

            // Fermeture programmatique pendant une capture
            // du contenu (drag en cours) : la capture doit
            // être relâchée, pas laissée au contenu.
            poser(true);
            await ctx.PomperAsync();
            UIElement? contenuDrag = nom switch
            {
                "ColorPicker" => couleur.Template?.FindName("PART_HexBox", couleur) as UIElement,
                "ComboBox" => combo.Template?.FindName("PART_ListBox", combo) as UIElement,
                _ => heure.Template?.FindName("PART_HourUpButton", heure) as UIElement
            };
            ctx.Verifier(contenuDrag != null, $"{nom} : contenu introuvable pour fermeture pendant drag");
            Mouse.Capture(contenuDrag, CaptureMode.Element);
            await ctx.PomperAsync();
            ctx.Verifier(ouvert(), $"{nom} : fermé par la capture contenu avant fermeture programmatique");
            poser(false);
            await ctx.PomperAsync();
            if (ouvert() || Mouse.Captured != null)
            {
                ctx.Journal("ÉCHEC fermeture pendant drag — " + Etat(nom, controle, ouvert, popup));
                ctx.Verifier(false, $"{nom} : capture non relâchée après fermeture pendant drag — état journalisé ci-dessus");
            }
            ctx.Journal($"{nom} : fermeture pendant capture contenu -> capture relâchée OK.");

            // Retrait de l'arbre Popup ouverte : fermeture
            // propre, aucun orphelin, réouverture après
            // réinsertion.
            poser(true);
            await ctx.PomperAsync();
            ctx.Verifier(ouvert() && popup?.IsOpen == true,
                $"{nom} : non ouvert avant retrait de l'arbre");
            panneau.Children.Remove(controle);
            await ctx.PomperAsync();
            if (ouvert() || popup?.IsOpen == true || CaptureTenue(controle, popup))
            {
                ctx.Journal("ÉCHEC retrait arbre — " + Etat(nom, controle, ouvert, popup));
                ctx.Verifier(false, $"{nom} : retrait de l'arbre Popup ouverte non propre — état journalisé ci-dessus");
            }
            ctx.Verifier(MaxAide.PopupOuvert(ctx.Zone) == null,
                $"{nom} : Popup orphelin après retrait de l'arbre");
            panneau.Children.Add(controle);
            await ctx.PomperAsync();
            poser(true);
            await ctx.PomperAsync();
            ctx.Verifier(ouvert() && popup?.IsOpen == true,
                $"{nom} : réouverture après réinsertion échouée");
            poser(false);
            await ctx.PomperAsync();
            ctx.Journal($"{nom} : retrait/réinsertion arbre -> fermeture propre et réouverture OK.");
        }

        // Deux frères simultanés : le second prend la
        // capture, les deux restent ouverts ; fermer le
        // second rend la capture au premier (réarmement).
        couleur.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Verifier(couleur.IsDropDownOpen && ReferenceEquals(Mouse.Captured, couleur),
            "Frères : ColorPicker non ouvert/capturé avant ouverture du frère");
        heure.IsDropDownOpen = true;
        await ctx.PomperAsync();
        if (!couleur.IsDropDownOpen || !heure.IsDropDownOpen)
        {
            ctx.Journal("ÉCHEC frères simultanés — " + Etat("ColorPicker", couleur, () => couleur.IsDropDownOpen, PopupDe(couleur))
                + " ; " + Etat("TimePicker", heure, () => heure.IsDropDownOpen, PopupDe(heure)));
            ctx.Verifier(false, "Frères : ouverture simultanée fermée à tort — état journalisé ci-dessus");
        }
        ctx.Verifier(ReferenceEquals(Mouse.Captured, heure),
            "Frères : capture non tenue par le dernier ouvert (TimePicker)");
        heure.IsDropDownOpen = false;
        await ctx.PomperAsync();
        if (!couleur.IsDropDownOpen || !ReferenceEquals(Mouse.Captured, couleur))
        {
            ctx.Journal("ÉCHEC réarmement frères — " + Etat("ColorPicker", couleur, () => couleur.IsDropDownOpen, PopupDe(couleur)));
            ctx.Verifier(false, "Frères : capture non rendue au premier après fermeture du second — état journalisé ci-dessus");
        }
        Mouse.Capture(temoin, CaptureMode.Element);
        await ctx.PomperAsync();
        ctx.Verifier(!couleur.IsDropDownOpen,
            "Frères : capture hors Popup après réarmement n'a pas fermé");
        Mouse.Capture(null);
        await ctx.PomperAsync();
        ctx.Journal("Frères : simultané + réarmement capture OK.");

        // Vol de capture pendant un drag du premier :
        // le second s'ouvre, les deux restent ouverts ;
        // fermer le second rend la capture au premier.
        heure.IsDropDownOpen = true;
        await ctx.PomperAsync();
        var flecheDrag = heure.Template?.FindName("PART_HourUpButton", heure) as UIElement;
        ctx.Verifier(flecheDrag != null, "Frères drag : flèche heure introuvable");
        Mouse.Capture(flecheDrag, CaptureMode.Element);
        await ctx.PomperAsync();
        couleur.IsDropDownOpen = true;
        await ctx.PomperAsync();
        if (!heure.IsDropDownOpen || !couleur.IsDropDownOpen)
        {
            ctx.Journal("ÉCHEC vol pendant drag — " + Etat("TimePicker", heure, () => heure.IsDropDownOpen, PopupDe(heure))
                + " ; " + Etat("ColorPicker", couleur, () => couleur.IsDropDownOpen, PopupDe(couleur)));
            ctx.Verifier(false, "Frères drag : vol de capture pendant drag a fermé/orpheliné — état journalisé ci-dessus");
        }
        couleur.IsDropDownOpen = false;
        await ctx.PomperAsync();
        if (!heure.IsDropDownOpen || !ReferenceEquals(Mouse.Captured, heure))
        {
            ctx.Journal("ÉCHEC réarmement après drag — " + Etat("TimePicker", heure, () => heure.IsDropDownOpen, PopupDe(heure)));
            ctx.Verifier(false, "Frères drag : capture non rendue après fermeture du voleur — état journalisé ci-dessus");
        }
        heure.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Journal("Frères : vol pendant drag + réarmement OK.");

        // ComboBox : drag de scrollbar réel (capture au
        // Thumb de la liste) — la relâche doit recapturer
        // au contrôle via le crochet contenu, pas laisser
        // la Popup sans capture (ancien patron : le clic
        // extérieur suivant ne fermait plus).
        static System.Windows.Controls.Primitives.Thumb? ChercherThumbScrollbar(DependencyObject racine)
        {
            var pile = new Stack<DependencyObject>();
            pile.Push(racine);
            int visites = 0;
            while (pile.Count > 0 && visites < 4096)
            {
                DependencyObject courant = pile.Pop();
                visites++;
                if (courant is System.Windows.Controls.Primitives.ScrollBar barre
                    && barre.Template?.FindName("PART_Track", barre) is System.Windows.Controls.Primitives.Track piste
                    && piste.Thumb != null)
                    return piste.Thumb;
                int enfants = VisualTreeHelper.GetChildrenCount(courant);
                for (int i = 0; i < enfants; i++)
                    pile.Push(VisualTreeHelper.GetChild(courant, i));
            }
            return null;
        }

        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        var listeCombo = combo.Template?.FindName("PART_ListBox", combo) as Controls.ListBox;
        ctx.Verifier(listeCombo != null, "ComboBox scrollbar : PART_ListBox introuvable");
        listeCombo!.UpdateLayout();
        var thumb = ChercherThumbScrollbar(listeCombo);
        ctx.Verifier(thumb != null, "ComboBox scrollbar : Thumb de scrollbar introuvable (50 items, la liste doit défiler)");
        Mouse.Capture(thumb, CaptureMode.Element);
        await ctx.PomperAsync();
        if (!combo.IsDropDownOpen)
        {
            ctx.Journal("ÉCHEC drag scrollbar — " + Etat("ComboBox", combo, () => combo.IsDropDownOpen, PopupDe(combo)));
            ctx.Verifier(false, "ComboBox : fermé par la capture du Thumb (drag scrollbar) — état journalisé ci-dessus");
        }
        Mouse.Capture(null);
        await ctx.PomperAsync();
        if (!combo.IsDropDownOpen || !ReferenceEquals(Mouse.Captured, combo))
        {
            ctx.Journal("ÉCHEC recapture après drag scrollbar — " + Etat("ComboBox", combo, () => combo.IsDropDownOpen, PopupDe(combo)));
            ctx.Verifier(false, "ComboBox : capture non revenue au contrôle après relâche du Thumb — état journalisé ci-dessus");
        }
        ctx.Journal("ComboBox : drag scrollbar toléré, recapture au contrôle après relâche OK.");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // Frères ComboBox + ColorPicker simultanés : le
        // ColorPicker prend la capture, les deux restent
        // ouverts ; sa fermeture rend la capture au
        // ComboBox (réarmement) ; une capture hors Popup
        // ferme ensuite.
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Verifier(combo.IsDropDownOpen && ReferenceEquals(Mouse.Captured, combo),
            "Frères Combo : ComboBox non ouvert/capturé avant ouverture du ColorPicker");
        couleur.IsDropDownOpen = true;
        await ctx.PomperAsync();
        if (!combo.IsDropDownOpen || !couleur.IsDropDownOpen)
        {
            ctx.Journal("ÉCHEC frères Combo simultanés — " + Etat("ComboBox", combo, () => combo.IsDropDownOpen, PopupDe(combo))
                + " ; " + Etat("ColorPicker", couleur, () => couleur.IsDropDownOpen, PopupDe(couleur)));
            ctx.Verifier(false, "Frères Combo : ouverture simultanée fermée à tort — état journalisé ci-dessus");
        }
        ctx.Verifier(ReferenceEquals(Mouse.Captured, couleur),
            "Frères Combo : capture non tenue par le dernier ouvert (ColorPicker)");
        couleur.IsDropDownOpen = false;
        await ctx.PomperAsync();
        if (!combo.IsDropDownOpen || !ReferenceEquals(Mouse.Captured, combo))
        {
            ctx.Journal("ÉCHEC réarmement Combo — " + Etat("ComboBox", combo, () => combo.IsDropDownOpen, PopupDe(combo)));
            ctx.Verifier(false, "Frères Combo : capture non rendue au ComboBox après fermeture du ColorPicker — état journalisé ci-dessus");
        }
        Mouse.Capture(temoin, CaptureMode.Element);
        await ctx.PomperAsync();
        ctx.Verifier(!combo.IsDropDownOpen,
            "Frères Combo : capture hors Popup après réarmement n'a pas fermé");
        Mouse.Capture(null);
        await ctx.PomperAsync();
        ctx.Journal("Frères Combo : simultané + réarmement capture OK.");

        // Vol de capture pendant un drag de scrollbar du
        // ComboBox : le ColorPicker s'ouvre, les deux
        // restent ouverts ; sa fermeture rend la capture
        // au ComboBox.
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        listeCombo.UpdateLayout();
        var thumbDrag = ChercherThumbScrollbar(listeCombo);
        ctx.Verifier(thumbDrag != null, "Frères Combo drag : Thumb introuvable");
        Mouse.Capture(thumbDrag, CaptureMode.Element);
        await ctx.PomperAsync();
        couleur.IsDropDownOpen = true;
        await ctx.PomperAsync();
        if (!combo.IsDropDownOpen || !couleur.IsDropDownOpen)
        {
            ctx.Journal("ÉCHEC vol pendant drag scrollbar — " + Etat("ComboBox", combo, () => combo.IsDropDownOpen, PopupDe(combo))
                + " ; " + Etat("ColorPicker", couleur, () => couleur.IsDropDownOpen, PopupDe(couleur)));
            ctx.Verifier(false, "Frères Combo drag : vol de capture pendant drag a fermé/orpheliné — état journalisé ci-dessus");
        }
        couleur.IsDropDownOpen = false;
        await ctx.PomperAsync();
        if (!combo.IsDropDownOpen || !ReferenceEquals(Mouse.Captured, combo))
        {
            ctx.Journal("ÉCHEC réarmement après drag scrollbar — " + Etat("ComboBox", combo, () => combo.IsDropDownOpen, PopupDe(combo)));
            ctx.Verifier(false, "Frères Combo drag : capture non rendue après fermeture du voleur — état journalisé ci-dessus");
        }
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Journal("Frères Combo : vol pendant drag scrollbar + réarmement OK.");

        // Phases re-vérification 2026-12-06 (captures) :
        // Combo éditable Échap depuis la liste (C1 : la
        // restauration de focus rouvrait la liste fermée),
        // créé ouvert ajouté à l'arbre (C4), ancêtre
        // Collapsed (C5), resync sans événement parasite
        // (C2).
        var comboEditable = new ComboBoxCustom
        {
            Width = 240,
            IsEditable = true,
            ItemsSource = new List<string> { "Pomme", "Poire", "Prune" },
        };
        ctx.Zone.Children.Add(comboEditable);
        await ctx.PomperAsync();
        comboEditable.IsDropDownOpen = true;
        await ctx.PomperAsync();
        var listeEditable = PopupDe(comboEditable)?.Child as FrameworkElement;
        var listeInterne = listeEditable == null ? null
            : ValAide.TrouverTous<Controls.ListBox>(listeEditable).FirstOrDefault();
        ctx.Verifier(listeInterne != null, "Combo éditable : liste interne introuvable");
        listeInterne!.Focus();
        await ctx.PomperAsync();
        var echap = new KeyEventArgs(Keyboard.PrimaryDevice,
            PresentationSource.FromVisual(listeInterne), 0, Key.Escape)
        { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        listeInterne.RaiseEvent(echap);
        await ctx.PomperAsync();
        ctx.Verifier(!comboEditable.IsDropDownOpen,
            "Combo éditable : Échap depuis la liste n'a pas fermé (ou réouverture immédiate par GotFocus)");
        // Fermeture programmatique focus-en-liste : même filet.
        comboEditable.IsDropDownOpen = true;
        await ctx.PomperAsync();
        listeInterne.Focus();
        await ctx.PomperAsync();
        comboEditable.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Verifier(!comboEditable.IsDropDownOpen,
            "Combo éditable : fermeture programmatique focus-en-liste rouverte par la restauration de focus");
        ctx.Zone.Children.Remove(comboEditable);
        await ctx.PomperAsync();
        ctx.Journal("Combo éditable : Échap + fermeture programmatique restent fermés (C1).");

        var couleurPreouverte = new ColorPickerCustom { Width = 240, IsDropDownOpen = true };
        ctx.Zone.Children.Add(couleurPreouverte);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(60);
        await ctx.PomperAsync();
        ctx.Verifier(couleurPreouverte.IsDropDownOpen
            && PopupDe(couleurPreouverte)?.IsOpen == true
            && CaptureTenue(couleurPreouverte, PopupDe(couleurPreouverte)),
            "Créé ouvert : Popup sans capture après ajout à l'arbre (clic extérieur inopérant)");
        couleurPreouverte.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Zone.Children.Remove(couleurPreouverte);
        await ctx.PomperAsync();
        ctx.Journal("Créé ouvert : capture tenue après ajout à l'arbre (C4).");

        var panneauCollapse = new Border();
        var comboCollapse = new ComboBoxCustom
        {
            Width = 240,
            ItemsSource = new List<string> { "a", "b" },
        };
        panneauCollapse.Child = comboCollapse;
        ctx.Zone.Children.Add(panneauCollapse);
        await ctx.PomperAsync();
        comboCollapse.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Verifier(comboCollapse.IsDropDownOpen, "Collapse : ComboBox non ouvert avant collapse");
        panneauCollapse.Visibility = Visibility.Collapsed;
        await ctx.PomperAsync();
        ctx.Verifier(!comboCollapse.IsDropDownOpen,
            "Collapse : Popup restée ouverte sous un ancêtre Collapsed");
        panneauCollapse.Visibility = Visibility.Visible;
        await ctx.PomperAsync();
        ctx.Zone.Children.Remove(panneauCollapse);
        await ctx.PomperAsync();
        ctx.Journal("Collapse : fermeture sur ancêtre Collapsed (C5).");

        int confirmationsResync = 0;
        int fermetures = 0;
        void SurConfirme(object? s2, EventArgs e2) => confirmationsResync++;
        void SurFermeture(object? s2, EventArgs e2) => fermetures++;
        couleur.ColorConfirmed += SurConfirme;
        couleur.DropDownClosed += SurFermeture;
        Color couleurDepart = couleur.SelectedColor;
        couleur.IsDropDownOpen = true;
        await ctx.PomperAsync();
        couleur.SelectedColor = Colors.Red;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(60);
        await ctx.PomperAsync();
        ctx.Verifier(confirmationsResync == 0 && fermetures == 0,
            $"Resync : événements parasites pendant l'ouverture (ColorConfirmed {confirmationsResync}, DropDownClosed {fermetures})");
        var contenuCouleur = PopupDe(couleur)?.Child as FrameworkElement;
        ctx.Verifier(contenuCouleur != null, "Resync : contenu ColorPicker introuvable");
        var echapCouleur = new KeyEventArgs(Keyboard.PrimaryDevice,
            PresentationSource.FromVisual(contenuCouleur!), 0, Key.Escape)
        { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        contenuCouleur!.RaiseEvent(echapCouleur);
        await ctx.PomperAsync();
        ctx.Verifier(couleur.SelectedColor == couleurDepart,
            $"Resync : Échap n'a pas restauré la couleur d'ouverture (obtenu {couleur.SelectedColor}, attendu {couleurDepart})");
        couleur.ColorConfirmed -= SurConfirme;
        couleur.DropDownClosed -= SurFermeture;
        ctx.Journal("Resync : aucun événement parasite, restauration Échap intacte (C2).");

        await ctx.PomperAsync();
        foreach (var (nom, controle, ouvert, _) in cibles)
            ctx.Verifier(!ouvert() && PopupDe(controle)?.IsOpen != true,
                $"{nom} : popup encore ouvert en fin de filet");
        ctx.Verifier(MaxAide.PopupOuvert(ctx.Zone) == null,
            "Popup orphelin dans la zone après le filet capture");
        ctx.Journal("Filet capture terminé : aucun popup orphelin, captures relâchées.");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-10 — Texte de 5 M caractères (dopé)
// ---------------------------------------------------------------------
public sealed class HormTexte5M : ScenarioBase
{
    public override string Id => "HORM-10";
    public override string Groupe => "Stress hormones";
    public override string Titre => "RichTextBox : texte de 5 M caractères + recherche bornée";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Pose un texte de 5 000 000 de caractères dans le RichTextBox complet : la pose doit aboutir sans " +
        "gel (borne 30 s par phase, journalisée), le texte relu doit contenir le marqueur de fin, puis 100 " +
        "FindNext sur un mot présent doivent réussir en moins de 20 s au total. Si la librairie plafonne la " +
        "pose (troncature documentée), la longueur relue est journalisée et doit rester ≥ 1 M — un refus " +
        "silencieux à 0 ou un gel sont les échecs visés. MAX-04 couvre le Markdown de ~1 M ; ici c'est le " +
        "texte brut ×5 et la recherche dans le document géant.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(300);
    // Audit SeuilLentMs 2026-12-06 : pose de 5 M caractères
    // mesurée 58-125 ms ; 100 FindNext mesurés
    // 4 370-12 034 ms (dominant : recherche dans le
    // document géant, ~44-120 ms par FindNext). Total max
    // 13 046 ms. Seuil 90 000 sans mesure à l'appui (×6,9
    // le max) : signalé, conservé comme garde (les bornes
    // internes 30 s/phase et 20 s/100 FindNext restent les
    // filets fins).
    public override long SeuilLentMs => 90000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var rtb = new RichTextBoxCustom { Width = 700, Height = 300 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        var sb = new StringBuilder(5_000_100);
        const string phrase = "le renard brun rapide saute par dessus le chien paresseux. ";
        while (sb.Length < 5_000_000) sb.Append(phrase);
        sb.Append("MARQUEUR-FIN-5M");
        string texte = sb.ToString();
        ctx.Journal($"Texte construit : {texte.Length} caractères");
        ctx.Progression("pose du texte 5 M…");

        long pose = ctx.Chronometrer("Pose de 5 M caractères", () => rtb.Text = texte);
        await ctx.PomperAsync();
        ctx.Verifier(pose < 30000, $"Pose de 5 M caractères : {pose} ms (borne 30 s — gel probable)");
        string relu = rtb.Text;
        ctx.Journal($"Texte relu : {relu.Length} caractères");
        ctx.Progression("100 FindNext…");
        ctx.Verifier(relu.Length >= 1_000_000,
            $"Texte relu de {relu.Length} caractères : refus ou troncature massive non documentée");
        ctx.Verifier(relu.Contains("MARQUEUR-FIN-5M"),
            "Marqueur de fin absent du texte relu (troncature silencieuse avant 5 M)");

        rtb.SearchText = "renard";
        int trouves = 0;
        long recherche = ctx.Chronometrer("100 × FindNext dans 5 M caractères", () =>
        {
            for (int i = 0; i < 100; i++)
            {
                if (i % 20 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                if (rtb.FindNext()) trouves++;
            }
        });
        ctx.VerifierEgal(100, trouves, "FindNext réussis dans le texte de 5 M");
        ctx.Verifier(recherche < 20000, $"100 FindNext : {recherche} ms (borne 20 s)");
    }
}

// ---------------------------------------------------------------------
// HORM-11 — 100 000 bindings entrelacés (dopé : MAX-06 ×10)
// ---------------------------------------------------------------------
public sealed class Horm100000Bindings : ScenarioBase
{
    public override string Id => "HORM-11";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Bindings bidirectionnels entrelacés ×100 000";
    public override string Controle => "SliderCustom, RatingCustom, NumericUpDownCustom, TextBoxCustom";
    public override string Description =>
        "MAX-06 poussé ×10 : 100 000 cycles où source et Slider écrivent en alternance sur la même source " +
        "TwoWay (Rating et NumericUpDown suivent, texte en PropertyChanged). Le compteur de notifications " +
        "source doit égaler 100 000 exactement — à cette échelle, un événement perdu ou doublé par boucle " +
        "de coercition devient statistiquement visible. Cohérence vérifiée tous les 10 000 cycles. " +
        "Recalibrage round 3 (mesuré Release Ctrl+F5 : 87 120 ms par bloc de 10 000 cycles avant " +
        "optimisation, soit ~870 s pour 100 000 — le seuil initial de 240 s reposait sur une " +
        "estimation fausse de MAX-06). L'optimisation Rating du round 3 (poses DP par icône : " +
        "7 -> 1 quand seule la fraction change, ~230 -> ~34 poses/cycle) vise ~55-60 s/bloc ; " +
        "seuil Lent 600 s = 60 s/bloc, timeout 1 200 s. Le nombre de cycles (100 000) est inchangé : " +
        "c'est le contrat du scénario. Round 4 : mesuré 644 241 ms (blocs de 57 à 74 s, stables, " +
        "sans dérive) — le gain Rating est banké (87 -> ~64 s/bloc) mais le plancher machinerie " +
        "bindings/DP (~45 poses DP/cycle, voir MAX-06) tient le bloc à ~64 s ; seuil 675 s = " +
        "10 blocs × 64,4 s mesurés × 1,05 (analyse perf round 4), timeout inchangé.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(1200);
    // Audit SeuilLentMs 2026-12-06 : justification déjà
    // dans la Description — 10 blocs × 64,4 s mesurés
    // (analyse perf round 4 : blocs de 56,7-73,6 s) × 1,05.
    // Dominant : les 100 000 cycles de bindings entrelacés
    // (~6,4 ms par cycle). Seuil 675 000 justifié.
    public override long SeuilLentMs => 675000;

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

        double precedente = 50;
        var chrono = Stopwatch.StartNew();
        for (int i = 0; i < 100000; i++)
        {
            if (i % 1000 == 0) ctx.Annulation.ThrowIfCancellationRequested();
            double valeur = (i * 37 + 11) % 101;
            if (valeur == precedente) valeur = (valeur + 1) % 101;
            if (i % 2 == 0) source.Valeur = valeur;
            else slider.Value = valeur;
            precedente = valeur;
            source.Texte = $"v{i}";
            // Pompe + progression tous les 1 000 cycles : la fenêtre
            // reste vivante et le titre montre l'avancement (un bloc
            // de 10 000 sans pompe ressemblait à un gel). La ligne
            // de progression part aussi au journal AVANT la pompe
            // (run 257 : sur hôte contendu, un bloc de 10 000 cycles
            // a pris 305 s ; la seule ligne journalisée aux 10 000
            // cycles laissait la fenêtre gel de 57,8 s conclure un
            // faux GEL et le shard a perdu 6 verdicts en fusion).
            // Journal-seul : aucune assertion, aucun plafond,
            // aucun timeout ni fenêtre gel touchés — un vrai gel
            // ne produit toujours aucune ligne.
            if (i % 1000 == 999)
            {
                ctx.Journal($"Cycle {i + 1} : progression ({chrono.ElapsedMilliseconds} ms écoulées)");
                await ctx.PomperAsync();
                ctx.Progression($"cycle {i + 1}/100000");
            }
            if (i % 10000 == 9999)
            {
                ctx.Verifier(slider.Value == source.Valeur && rating.Value == source.Valeur && numeric.Value == source.Valeur,
                    $"Incohérence au cycle {i + 1} : source={source.Valeur}, Slider={slider.Value}, Rating={rating.Value}, Numeric={numeric.Value}");
                ctx.Journal($"Cycle {i + 1} : {chrono.ElapsedMilliseconds} ms écoulées");
            }
        }
        await ctx.PomperAsync();
        int notifications = source.NotificationsValeur - notificationsBase;
        ctx.Journal($"Notifications source : {notifications} / 100000 en {chrono.ElapsedMilliseconds} ms");
        ctx.VerifierEgal(100000, notifications,
            "Notifications source (un cycle = une notification, aucun doublon ni perte à 100 000 cycles)");
        ctx.VerifierEgal("v99999", texte.Text, "Texte final du TextBox");
    }
}

// ---------------------------------------------------------------------
// HORM-12 — Bascules de thème ×1 000 (dopé : MAX-02 ×10)
// ---------------------------------------------------------------------
public sealed class HormThemes1000 : ScenarioBase
{
    public override string Id => "HORM-12";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Bascules de thème ×1 000 sur page pleine : mémoire stable";
    public override string Controle => "Tous (31 types) + ThemeManager";
    public override string Description =>
        "MAX-02 poussé ×10 : 1 000 bascules de thème (4 thèmes fournis en rotation) sur une fenêtre de 31 " +
        "contrôles, avec échantillons mémoire tous les 200 cycles. La mémoire après collecte ne doit pas " +
        "croître de plus de 8 Mio entre le premier et le dernier échantillon (dictionnaires de ressources " +
        "qui s'accumulent = fuite), et le thème final doit être exactement celui demandé (CurrentName + " +
        "couleur de fond relue). Seuil Lent 120 s (Ctrl+F5) : 1 000 re-résolutions de ressources sur 31 " +
        "templates ; la durée par bloc de 200 est journalisée pour voir une dérive quadratique.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(300);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : blocs de 200 bascules journalisés —
    // 1 000 bascules en 8 901 ms (round 5 complet) à
    // 15 456 ms (journal 20261206), incréments stables par
    // bloc (aucune dérive quadratique). Dominant :
    // re-résolution des ressources des 31 templates par
    // bascule. Seuil 120 000 sans mesure à l'appui (×6,8
    // le max 17 669 ms) : signalé, conservé comme garde de
    // dérive (le filet fin est la stabilité des blocs).
    public override long SeuilLentMs => 120000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? themeInitial = FabriqueStress.ThemeInitial();
        var (fenetre, _) = MaxAide.Fenetre31("HORM-12 thèmes");
        string[] themes = ["Light", "Dark", "Green", "Sunset"];
        try
        {
            fenetre.Show();
            await ctx.PomperAsync();
            long premier = ctx.MemoireApresCollecte();
            var chrono = Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++)
            {
                if (i % 100 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                ThemeManager.ApplyTheme(themes[i % 4]);
                if (i % 10 == 9) await ctx.PomperAsync();
                if (i % 200 == 199)
                    ctx.Journal($"Cycle {i + 1} : {chrono.ElapsedMilliseconds} ms, mémoire {FabriqueStress.Kio(ctx.Memoire())}");
                    ctx.Progression($"bascule {i + 1}/1000");
            }
            await ctx.PomperAsync();
            long dernier = ctx.MemoireApresCollecte();
            ctx.Journal($"Mémoire : {FabriqueStress.Kio(premier)} → {FabriqueStress.Kio(dernier)} après 1 000 bascules");
            ctx.Verifier(dernier <= premier + 8L * 1024 * 1024,
                $"Croissance mémoire sur 1 000 thèmes : {FabriqueStress.Kio(premier)} → {FabriqueStress.Kio(dernier)} (borne +8 Mio)");
            ctx.VerifierEgal(themes[999 % 4], ThemeManager.CurrentName ?? "", "Thème final après 1 000 bascules");
        }
        finally
        {
            fenetre.Close();
            FabriqueStress.RestaurerTheme(themeInitial);
        }
    }
}

// ---------------------------------------------------------------------
// HORM-13 — Poses depuis 100 threads non-UI (dopé)
// ---------------------------------------------------------------------
public sealed class HormThreadsDispatcher : ScenarioBase
{
    public override string Id => "HORM-13";
    public override string Groupe => "Stress hormones";
    public override string Titre => "100 threads × 100 poses via Dispatcher : aucune exception de thread";
    public override string Controle => "SliderCustom, NumericUpDownCustom, TextBoxCustom";
    public override string Description =>
        "100 tâches d'arrière-plan posent chacune 100 valeurs via Dispatcher.InvokeAsync sur Slider, " +
        "NumericUpDown et TextBox partagés (10 000 poses marshalisées). Aucune exception de thread " +
        "(InvalidOperationException d'affinité) ne doit survenir, aucune pose ne doit être perdue (le " +
        "compteur de poses exécutées égale 10 000), et les valeurs finales doivent rester dans les bornes. " +
        "Le patron « service en arrière-plan qui met à jour l'UI » est le cas réel visé ; un contrôle qui " +
        "toucherait un élément hors Dispatcher dans un callback planterait ici.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 785-6 922 ms. Dominant à nommer au prochain run : le
    // marshaling de 10 000 poses Dispatcher (100 tâches ×
    // 100 InvokeAsync) — chrono de la phase WhenAll ajouté
    // ci-dessous. Seuil 60 000 sans mesure à l'appui (×8,7
    // le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 60000;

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
        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Width = 320 };
        var numeric = new NumericUpDownCustom { Minimum = 0, Maximum = 1000, Width = 220 };
        var texte = new TextBoxCustom { Width = 320 };
        var panneau = new StackPanel();
        panneau.Children.Add(slider);
        panneau.Children.Add(numeric);
        panneau.Children.Add(texte);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        Dispatcher dispatcher = ctx.Zone.Dispatcher;
        var posesExecutees = new HormAide.Compteur();
        var exceptions = new ConcurrentQueue<Exception>();
        var taches = new List<Task>(100);
        for (int t = 0; t < 100; t++)
        {
            int thread = t;
            taches.Add(Task.Run(async () =>
            {
                try
                {
                    for (int i = 0; i < 100; i++)
                    {
                        int valeur = (thread * 100 + i) % 101;
                        await dispatcher.InvokeAsync(() =>
                        {
                            slider.Value = valeur;
                            numeric.Value = valeur * 10;
                            texte.Text = $"t{thread}-{i}";
                            posesExecutees.Incrementer();
                        });
                    }
                }
                catch (Exception ex)
                {
                    exceptions.Enqueue(ex);
                }
            }));
        }
        await Task.WhenAll(taches);
        ChronoAudit("10 000 poses marshalisées (100 tâches × 100 InvokeAsync)");
        await ctx.PomperAsync();

        ctx.Journal($"Poses exécutées : {posesExecutees.Valeur} / 10000 ; exceptions : {exceptions.Count}");
        ctx.Verifier(exceptions.IsEmpty,
            $"Exception(s) de thread : {(exceptions.TryPeek(out var e) ? e.GetType().Name + " — " + e.Message : "?")}");
        ctx.VerifierEgal(10000, posesExecutees.Valeur, "Poses marshalisées exécutées");
        ctx.Verifier(slider.Value is >= 0 and <= 100, $"Slider final hors bornes : {slider.Value}");
        ctx.Verifier(numeric.Value is >= 0 and <= 1000, $"Numeric final hors bornes : {numeric.Value}");
        ctx.Verifier(texte.Text.StartsWith("t"), $"Texte final incohérent : « {texte.Text} »");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-14 — Markdown pathologique (dopé)
// ---------------------------------------------------------------------
public sealed class HormMarkdownPathologique : ScenarioBase
{
    public override string Id => "HORM-14";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Markdown pathologique : emboîtements ×500, liens malformés ×10 000";
    public override string Controle => "MarkdownParser, RichTextBoxCustom";
    public override string Description =>
        "Charges conçues pour casser un parseur récursif naïf : citations emboîtées ×500, listes emboîtées " +
        "×200, emphases croisées répétées, 10 000 liens malformés ou hostiles (javascript:, parenthèses non " +
        "fermées, crochets orphelins). Chaque parse doit aboutir en moins de 10 s sans StackOverflow ni gel, " +
        "les blocs doivent rester ≤ MaxBlocks (10 000), et le rendu dans le RichTextBox (aperçu Markdown) " +
        "doit produire un document non vide sans instancier de lien javascript:. Un parseur qui récursionne " +
        "sur la profondeur d'emboîtement meurt ici — c'est exactement le test.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Audit SeuilLentMs 2026-12-06 : parses mesurés
    // 0-16 ms par charge hostile, rendu de l'aperçu
    // 246-341 ms (dominant) ; total max 1 378 ms. Le
    // parseur est linéaire sur ces charges. Seuil 60 000
    // sans mesure à l'appui (×43 le max) : signalé à
    // l'audit, conservé comme garde anti-quadratique.
    public override long SeuilLentMs => 60000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var charges = new (string Nom, string Markdown)[]
        {
            ("Citations ×500", string.Concat(Enumerable.Repeat("> ", 500)) + "fond de la citation"),
            ("Listes ×200", string.Join("\n", Enumerable.Range(0, 200).Select(i => new string(' ', i * 2) + $"- niveau {i}"))),
            ("Emphases croisées", string.Concat(Enumerable.Repeat("*a **b *c** d* ", 2000))),
            ("Liens malformés ×10 000", string.Concat(Enumerable.Repeat("[x](javascript:alert(1)) [y](http:// [z]( ", 2500))),
            ("Titres et code", string.Concat(Enumerable.Repeat("# Titre\n\n```\ncode <b>gras</b>\n```\n\n", 500))),
        };

        foreach (var (nom, markdown) in charges)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            MarkdownDocument? doc = null;
            long duree = ctx.Chronometrer($"Parse « {nom} » ({markdown.Length} car.)",
                () => doc = MarkdownParser.Parse(markdown));
            ctx.Verifier(duree < 10000, $"Parse « {nom} » : {duree} ms (borne 10 s — gel ou coût quadratique)");
            ctx.Verifier(doc != null && doc.Blocks.Count <= 10000,
                $"Parse « {nom} » : {doc?.Blocks.Count} blocs, plafond MaxBlocks 10 000 dépassé");
            ctx.Journal($"« {nom} » : {doc!.Blocks.Count} blocs en {duree} ms");
        }

        // Rendu complet dans le RichTextBox (aperçu Markdown).
        var rtb = new RichTextBoxCustom { Width = 700, Height = 300, MarkdownPreview = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        string combine = string.Join("\n\n", charges.Select(c => c.Markdown));
        long rendu = ctx.Chronometrer("Rendu aperçu Markdown pathologique", () => rtb.Text = combine);
        await ctx.PomperAsync();
        ctx.Verifier(rendu < 30000, $"Rendu aperçu : {rendu} ms (borne 30 s)");
        Controls.RichTextBox? apercu = SecAide.BoiteApercu(rtb);
        ctx.Verifier(apercu?.Document != null && apercu.Document.Blocks.Count > 0,
            "Aperçu Markdown pathologique : document vide ou absent");
        var liens = SecAide.LiensDocument(apercu!.Document);
        ctx.Verifier(!liens.Any(l => l.NavigateUri != null
                && l.NavigateUri.Scheme is "javascript" or "data" or "vbscript"),
            "Un lien javascript:/data:/vbscript: a été instancié dans l'aperçu");
        ctx.Journal($"Aperçu : {apercu.Document.Blocks.Count} blocs, {liens.Count} liens (aucun schéma dangereux)");
    }
}

// ---------------------------------------------------------------------
// HORM-15 — Undo/Redo ×10 000 (dopé)
// ---------------------------------------------------------------------
public sealed class HormUndoRedo10000 : ScenarioBase
{
    public override string Id => "HORM-15";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Undo/Redo ×10 000 sur texte de 100 k : intégrité finale";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Texte de 100 000 caractères, 100 éditions réelles (insertions en fin de document via TextRange), " +
        "puis 10 000 Undo et 10 000 Redo en rafale. L'UndoLimit (1 000) borne l'historique : les Undo au-delà " +
        "doivent être des no-op propres, jamais des exceptions. Intégrité vérifiée par longueur + marqueurs : " +
        "après les Undo le texte doit être revenu à l'original (100 insertions retirées), après les Redo les " +
        "100 insertions doivent être revenues. Seuil Lent 60 s : 20 000 opérations d'historique sur un " +
        "document de 100 k ; un coût quadratique (reconstruction du document par opération) dépasserait " +
        "largement la borne.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(240);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : 10 000 Undo mesurés 443-570 ms,
    // 10 000 Redo 378-687 ms ; total max 1 852 ms.
    // Dominant : l'historique d'annulation sur 100 000
    // caractères (~0,1 ms par opération). Seuil 60 000
    // sans mesure à l'appui (×32 le max) : signalé,
    // conservé comme garde.
    public override long SeuilLentMs => 60000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var rtb = new RichTextBoxCustom { Width = 700, Height = 300 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        string original = new string('a', 100_000);
        rtb.Text = original;
        await ctx.PomperAsync();
        ctx.VerifierEgal(100000, rtb.Text.Length, "Texte initial de 100 k");

        FlowDocument doc = rtb.Document!;
        for (int i = 0; i < 100; i++)
        {
            var fin = new TextRange(doc.ContentEnd, doc.ContentEnd);
            fin.Text = "X";
        }
        await ctx.PomperAsync();
        ctx.Journal($"Après 100 insertions : {rtb.Text.Length} caractères");
        ctx.Verifier(rtb.Text.Length >= 100100, $"Insertions perdues : {rtb.Text.Length} caractères");

        long dureeUndo = ctx.Chronometrer("10 000 × Undo", () =>
        {
            for (int i = 0; i < 10000; i++)
            {
                if (i % 1000 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                rtb.Undo();
            }
        });
        await ctx.PomperAsync();
        ctx.Journal($"Après 10 000 Undo : {rtb.Text.Length} caractères en {dureeUndo} ms");
        ctx.VerifierEgal(100000, rtb.Text.Length, "Longueur après Undo (retour à l'original)");
        ctx.Verifier(!rtb.Text.Contains('X'), "Des insertions subsistent après 10 000 Undo");

        long dureeRedo = ctx.Chronometrer("10 000 × Redo", () =>
        {
            for (int i = 0; i < 10000; i++)
            {
                if (i % 1000 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                rtb.Redo();
            }
        });
        await ctx.PomperAsync();
        ctx.Journal($"Après 10 000 Redo : {rtb.Text.Length} caractères en {dureeRedo} ms");
        ctx.Verifier(rtb.Text.Length >= 100100,
            $"Redo incomplet : {rtb.Text.Length} caractères, attendu les 100 insertions revenues");
    }
}

// ---------------------------------------------------------------------
// HORM-16 — Redimensionnement extrême (dopé : MAX-10 poussé)
// ---------------------------------------------------------------------
public sealed class HormRedimensionnementExtreme : ScenarioBase
{
    public override string Id => "HORM-16";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Fenêtre 1×1 → 4000×3000 en rafale : 31 contrôles survivent";
    public override string Controle => "Tous (31 types)";
    public override string Description =>
        "Fenêtre de 31 contrôles redimensionnée en rafale entre les extrêmes : 1×1, 50×40, 300×200, " +
        "1200×800, 4000×3000 (au-delà de l'écran : WPF borne à la zone de travail, c'est accepté et " +
        "journalisé), 3 rondes complètes. À chaque taille : layout abouti, toutes les ActualWidth/Height " +
        "finies et ≥ 0 (aucun NaN de mesure, aucune taille négative), les 31 contrôles toujours présents. " +
        "MAX-10 couvre 200×150 ↔ 1600×1000 ; ici les tailles dégénérées (1×1) et surdimensionnées sont le " +
        "trou visé — les templates à marges fixes y produisent des mesures négatives.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 1 492-3 425 ms (3 rondes × 6 tailles extrêmes).
    // Dominant à nommer au prochain run : re-layout des 31
    // contrôles par taille — chrono par ronde ajouté
    // ci-dessous. Seuil 60 000 sans mesure à l'appui (×17,5
    // le max) : signalé à l'audit, conservé comme garde.
    public override long SeuilLentMs => 60000;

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
        var (fenetre, controles) = MaxAide.Fenetre31("HORM-16 tailles extrêmes");
        try
        {
            fenetre.Show();
            await ctx.PomperAsync();
            (double L, double H)[] tailles = [(1, 1), (50, 40), (300, 200), (1200, 800), (4000, 3000), (900, 700)];
            for (int ronde = 0; ronde < 3; ronde++)
            {
                foreach (var (l, h) in tailles)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    fenetre.Width = l;
                    fenetre.Height = h;
                    await ctx.PomperAsync();
                    fenetre.UpdateLayout();
                    foreach (FrameworkElement c in controles)
                    {
                        ctx.Verifier(double.IsFinite(c.ActualWidth) && c.ActualWidth >= 0
                            && double.IsFinite(c.ActualHeight) && c.ActualHeight >= 0,
                            $"Ronde {ronde}, fenêtre {l}×{h} : {c.GetType().Name} taille invalide {c.ActualWidth}×{c.ActualHeight}");
                    }
                    ctx.Journal($"Ronde {ronde} : demandé {l}×{h}, fenêtre réelle {fenetre.ActualWidth:0}×{fenetre.ActualHeight:0}, 31 tailles valides");
                    if (l == 900) ChronoAudit($"Ronde {ronde} (6 tailles extrêmes)");
                }
            }
            ctx.VerifierEgal(31, controles.Count(c => c.Parent != null), "Contrôles toujours parentés après les rafales");
        }
        finally
        {
            fenetre.Close();
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-17 — Presse-papiers multi-formats hostile ×50 (dopé)
// ---------------------------------------------------------------------
public sealed class HormPressePapiersMultiFormats : ScenarioBase
{
    public override string Id => "HORM-17";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Collage multi-formats hostile ×50 : politique respectée à chaque fois";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un seul DataObject portant SIMULTANÉMENT XAML hostile, RTF, HTML, texte sain et image — le cas " +
        "réel d'un copier depuis un navigateur ou Word. Collé 50 fois (document réinitialisé tous les 10) : " +
        "à chaque collage, aucun élément Button ne doit être instancié depuis le XAML, le marqueur " +
        "XAML-SECRET ne doit pas apparaître comme élément, et du contenu sain (texte ou RTF) doit arriver. " +
        "SEC-22..26 et MAX-09 collent un format à la fois ; le multi-formats force le choix de format du " +
        "PastePolicy, là où un contournement se cacherait. Presse-papiers sauvegardé et restauré.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(240);
    // Audit SeuilLentMs 2026-12-06 : durée max par collage
    // mesurée 152-216 ms (50 collages multi-formats) ;
    // total 4 849-21 338 ms. Le solde au-delà des collages
    // (pompes + vérifications par collage) est nommé par
    // les chronos par bloc de 10 ajoutés ci-dessous.
    // Seuil 60 000 sans mesure à l'appui (×2,8 le max) :
    // signalé à l'audit, conservé.
    public override long SeuilLentMs => 60000;

    private static string HtmlPressePapiers(string fragment)
    {
        // En-tête CF_HTML minimal et correct (offsets en octets UTF-8).
        string debut = "<html><body><!--StartFragment-->";
        string fin = "<!--EndFragment--></body></html>";
        string corps = debut + fragment + fin;
        string entete = "Version:0.9\r\nStartHTML:{0:0000000000}\r\nEndHTML:{1:0000000000}\r\nStartFragment:{2:0000000000}\r\nEndFragment:{3:0000000000}\r\n";
        int tailleEntete = string.Format(entete, 0, 0, 0, 0).Length;
        int startHtml = tailleEntete;
        int startFragment = tailleEntete + Encoding.UTF8.GetByteCount(debut);
        int endFragment = startFragment + Encoding.UTF8.GetByteCount(fragment);
        int endHtml = tailleEntete + Encoding.UTF8.GetByteCount(corps);
        return string.Format(entete, startHtml, endHtml, startFragment, endFragment) + corps;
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
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            var (rtb, interne) = await SecEAide.CreerAsync(ctx, "base");
            ctx.Verifier(!rtb.AllowXamlPaste, "AllowXamlPaste devrait être faux par défaut");
            int boutonsBase = SecAide.TousEnfants<Button>(interne.Document).Count;

            var image = new WriteableBitmap(8, 8, 96, 96, PixelFormats.Bgra32, null);
            var donnees = new DataObject();
            donnees.SetData(DataFormats.Xaml, SecEAide.XamlHostile);
            donnees.SetData(DataFormats.Rtf, @"{\rtf1\ansi Texte RTF sain\par}");
            donnees.SetData(DataFormats.Html, HtmlPressePapiers("<b>Texte HTML sain</b>"));
            donnees.SetData(DataFormats.UnicodeText, "TEXTE-SAIN");
            donnees.SetData(DataFormats.Bitmap, image);

            long maxDuree = 0;
            for (int i = 0; i < 50; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                if (i % 10 == 0 && i > 0)
                {
                    rtb.Text = "base";
                    await ctx.PomperAsync();
                    interne.CaretPosition = interne.Document.ContentEnd;
                }
                Clipboard.SetDataObject(donnees, true);
                var sw = Stopwatch.StartNew();
                interne.Paste();
                sw.Stop();
                maxDuree = Math.Max(maxDuree, sw.ElapsedMilliseconds);
                await ctx.PomperAsync();

                int boutons = SecAide.TousEnfants<Button>(interne.Document).Count;
                ctx.VerifierEgal(boutonsBase, boutons,
                    $"Collage {i} : un Button a été instancié depuis le XAML hostile multi-formats");
                string texteDoc = SecAide.TexteDocument(interne.Document);
                ctx.Verifier(texteDoc.Contains("TEXTE-SAIN") || texteDoc.Contains("Texte RTF sain") || texteDoc.Contains("Texte HTML sain"),
                    $"Collage {i} : aucun contenu sain n'est arrivé (document : « {texteDoc[..Math.Min(80, texteDoc.Length)]} »)");
                ctx.Verifier(sw.ElapsedMilliseconds < 3000,
                    $"Collage {i} : {sw.ElapsedMilliseconds} ms (borne 3 s par collage)");
                if ((i + 1) % 10 == 0) ChronoAudit($"Collages {i - 9}-{i} (10 collages multi-formats)");
            }
            ctx.Journal($"50 collages multi-formats : durée max {maxDuree} ms, aucun Button instancié");
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// HORM-18 — Tempête d'événements 31 contrôles (dopé)
// ---------------------------------------------------------------------
public sealed class HormTempeteEvenements : ScenarioBase
{
    public override string Id => "HORM-18";
    public override string Groupe => "Stress hormones";
    public override string Titre => "Tempête d'événements : 10 000 changements, compteurs exacts";
    public override string Controle => "SliderCustom, RatingCustom, NumericUpDownCustom, TextBoxCustom, CheckBoxCustom, ComboBoxCustom, PaginationCustom, SegmentedControlCustom";
    public override string Description =>
        "10 000 changements de valeur/selection en rafale répartis sur 8 contrôles à événements (Slider, " +
        "Rating, NumericUpDown, TextBox, CheckBox, ComboBox, Pagination, SegmentedControl) : chaque pose " +
        "change réellement la valeur (alternance déterministe), donc chaque contrôle doit lever exactement " +
        "son nombre de poses — aucun événement perdu, aucun doublé, aucun événement parasite sur les " +
        "contrôles non posés. Les compteurs par contrôle sont comparés un par un. Seuil Lent 60 s : 10 000 " +
        "poses avec layout pompé par blocs ; un doublon systématique (callback levé deux fois) échoue le " +
        "compteur exact, c'est le but.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(240);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : 10 000 poses mesurées 2 989-7 021 ms
    // (journalisées par le scénario, dominant : handlers
    // d'événements des 8 contrôles, ~0,3-0,7 ms par pose) ;
    // total max 7 374 ms. Seuil 60 000 sans mesure à
    // l'appui (×8 le max) : signalé, conservé comme garde.
    public override long SeuilLentMs => 60000;

    // Piège HORM-18 (push 235) : lecture du temps CPU du
    // thread courant (kernel+user) via kernel32, réplique
    // à l'identique des helpers privés de PERF-09
    // (Performance.cs, piège v2 push 220 / v3 push 222 ;
    // même précédent de réplique locale :
    // Personnalisation.cs, TexteStyleV60.cs). Les helpers
    // PERF-09 sont privés à leur classe, aucun helper
    // partagé n'existe dans ScenarioBase : réplique locale
    // plutôt que toucher un autre fichier. GetThreadTimes
    // rend des FILETIME (intervalles de 100 ns) ; la somme
    // kernel+user convertie en ms donne le CPU réellement
    // consommé par CE thread, à opposer au temps mural
    // (wall) de la série : discriminant entre « le thread
    // travaillait » et « le thread attendait du CPU ».
    // Échec de lecture journalisé en -1, jamais
    // d'exception vers le Dispatcher.
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetThreadTimes(IntPtr thread, out long creation, out long exit, out long kernel, out long user);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    private static long LireCpuThreadMsHorm18()
    {
        return GetThreadTimes(GetCurrentThread(), out _, out _, out long kernel, out long user)
            ? (kernel + user) / 10000
            : -1;
    }

    // Pauses GC (réplique PERF-09 v3) : index et pauses du
    // dernier GC via GC.GetGCMemoryInfo(). GetGCMemoryInfo
    // ne décrit que le DERNIER GC terminé : Index inchangé
    // = aucune pause dans la série (0) ; Index +1 = mesure
    // complète ; Index > +1 = seules les pauses du dernier
    // GC sont mesurables, la somme est une borne
    // inférieure et dGcIdx nomme le nombre de GC de la
    // série. Échec ou incohérence journalisés en -1.
    private static long LireIndexGcHorm18()
    {
        try { return GC.GetGCMemoryInfo().Index; }
        catch { return -1; }
    }

    private static (double SommeMs, double MaxMs, long DGcIdx) LireDeltaPausesGcHorm18(long indexAvant)
    {
        try
        {
            var info = GC.GetGCMemoryInfo();
            if (indexAvant < 0 || info.Index < indexAvant) return (-1, -1, -1);
            long dGcIdx = info.Index - indexAvant;
            if (dGcIdx == 0) return (0, 0, 0);
            double sommeMs = 0, maxMs = 0;
            foreach (var pause in info.PauseDurations)
            {
                double ms = pause.TotalMilliseconds;
                if (ms > 0) { sommeMs += ms; if (ms > maxMs) maxMs = ms; }
            }
            return (sommeMs, maxMs, dGcIdx);
        }
        catch { return (-1, -1, -1); }
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Width = 300 };
        var rating = new RatingCustom { Maximum = 5, AllowHalfIcons = false, Width = 300 };
        var numeric = new NumericUpDownCustom { Minimum = 0, Maximum = 1000, Width = 220 };
        var texte = new TextBoxCustom { Width = 300 };
        var coche = new CheckBoxCustom { Content = "Tempête" };
        var combo = new ComboBoxCustom { Width = 260, ItemsSource = new[] { "A", "B", "C", "D" } };
        var pagination = new PaginationCustom { TotalPages = 20, Width = 340 };
        var segmente = new SegmentedControlCustom { Width = 300 };
        segmente.Items.Add(new SegmentedItem { Text = "Un" });
        segmente.Items.Add(new SegmentedItem { Text = "Deux" });
        segmente.Items.Add(new SegmentedItem { Text = "Trois" });

        var panneau = new StackPanel();
        foreach (FrameworkElement c in new FrameworkElement[] { slider, rating, numeric, texte, coche, combo, pagination, segmente })
            panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        var compteurs = new Dictionary<string, HormAide.Compteur>
        {
            ["Slider"] = new(), ["Rating"] = new(), ["Numeric"] = new(), ["Texte"] = new(),
            ["CheckBox"] = new(), ["ComboBox"] = new(), ["Pagination"] = new(), ["Segmented"] = new(),
        };
        slider.ValueChanged += (_, _) => compteurs["Slider"].Incrementer();
        rating.ValueChanged += (_, _) => compteurs["Rating"].Incrementer();
        numeric.ValueChanged += (_, _) => compteurs["Numeric"].Incrementer();
        texte.TextChanged += (_, _) => compteurs["Texte"].Incrementer();
        coche.Checked += (_, _) => compteurs["CheckBox"].Incrementer();
        coche.Unchecked += (_, _) => compteurs["CheckBox"].Incrementer();
        combo.SelectionChanged += (_, _) => compteurs["ComboBox"].Incrementer();
        pagination.PageChanged += (_, _) => compteurs["Pagination"].Incrementer();
        segmente.SelectionChanged += (_, _) => compteurs["Segmented"].Incrementer();

        // Poses initiales hors compteur (états de départ connus).
        slider.Value = 0; rating.Value = 0; numeric.Value = 0; texte.Text = "";
        coche.IsChecked = false; combo.SelectedIndex = 0; pagination.CurrentPage = 1; segmente.SelectedIndex = 0;
        await ctx.PomperAsync();
        foreach (var c in compteurs.Values) { /* compteurs remis à zéro par construction ci-dessous */ }
        var baseCompteurs = compteurs.ToDictionary(kv => kv.Key, kv => kv.Value.Valeur);

        const int posesParControle = 1250; // 8 × 1250 = 10 000
        var chrono = Stopwatch.StartNew();
        for (int i = 0; i < posesParControle; i++)
        {
            if (i % 250 == 0) ctx.Annulation.ThrowIfCancellationRequested();
            slider.Value = (i % 2 == 0) ? 25 : 75;
            rating.Value = (i % 2 == 0) ? 2 : 4;
            numeric.Value = (i % 2 == 0) ? 100 : 200;
            texte.Text = (i % 2 == 0) ? "pair" : "impair";
            coche.IsChecked = i % 2 == 0;
            combo.SelectedIndex = i % 4;
            pagination.CurrentPage = (i % 20) + 1;
            segmente.SelectedIndex = i % 3;
            if (i % 250 == 249) await ctx.PomperAsync();
        }
        await ctx.PomperAsync();
        long dureeJugeMs = chrono.ElapsedMilliseconds;
        ctx.Journal($"10 000 poses en {dureeJugeMs} ms");

        foreach (var (nom, compteur) in compteurs)
        {
            int recus = compteur.Valeur - baseCompteurs[nom];
            ctx.Journal($"{nom} : {recus} événements pour {posesParControle} poses");
            // ComboBox/Pagination/Segmented : la première pose peut égaler l'état initial
            // (index 0 / page 1) — tolérance d'au plus 1, documentée ; les autres sont exacts.
            int tolerance = nom is "ComboBox" or "Pagination" or "Segmented" ? 1 : 0;
            ctx.Verifier(recus >= posesParControle - tolerance && recus <= posesParControle,
                $"{nom} : {recus} événements pour {posesParControle} poses (perte ou doublon)");
        }

        // =====================================================================
        // Piège discriminant HORM-18 (journal-seul, push 235)
        //
        // Question (journal 269) : HORM-18 Lent à 76 918 ms
        // (plafond 60 000) contre 9 323 / 9 791 / 9 206 ms aux
        // journaux 266-268 (×8,3), compteurs exacts, aucun
        // chemin du push 234 ne touche les 8 contrôles à
        // événements, shard3 sans ralentissement global. Le
        // journal ne donne aucun split par contrôle : le
        // mécanisme est innommable depuis le journal seul.
        //
        // Structure : APRÈS toutes les assertions jugées,
        // chaque contrôle rejoue isolément ses 1 250 poses
        // (mêmes alternances/valeurs que la partie jugée,
        // réinitialisation hors chrono sur l'état initial
        // jugé, pompe tous les 250 poses + pompe finale
        // incluses dans le wall de la série), puis un témoin
        // natif (Slider WPF, 1 250 poses 25/75). Par série :
        // wall, sync (poses seules), pompe, cpuThread
        // (GetThreadTimes, réplique PERF-09 v2), cpuProc,
        // pauses GC (GetGCMemoryInfo, réplique PERF-09 v3,
        // borne inférieure si dGcIdx > 1), dGC0/1/2, alloc,
        // pose la plus lente, événements reçus. Les handlers
        // compteurs jugés restent branchés : le delta par
        // série prouve que les poses ont levé leurs
        // événements, sans toucher aux assertions fermées.
        //
        // Seuils pré-enregistrés (journalisés avant toute
        // mesure, ligne PIEGE-HORM18 seuils) : historique
        // jugé ≈ 9 300 ms ; excès jugé = durée jugée −
        // historique ; LEVIER si un contrôle isolé ≥ 50 %
        // de l'excès jugé, qualifié par son cpuThread
        // (≥ 75 % de son wall = travail CPU librairie,
        // < 25 % = attente hôte/GC, pauses GC ≥ 75 % =
        // waiter GC ; seuils R1/R6 de PERF-09) ; ÉPISODE
        // HÔTE si total piège ≥ 2× historique, aucun
        // contrôle ≥ 50 % de l'excès jugé et cpuThread
        // total < 25 % du wall piège ; NON REPRODUIT si
        // total piège ≤ 1,5× historique avec excès jugé
        // > 0 ; PARITÉ si le coût/pose du Slider natif est
        // dans ±20 % du coût/pose SliderCustom. La ligne
        // PIEGE-HORM18 LECTURE applique ces seuils.
        //
        // Limites nommées : les séries isolées ne
        // reproduisent pas une interaction de
        // l'entrelacement jugé (8 contrôles invalidés
        // ensemble, pompe tous les 2 000 poses jugées
        // contre 250 poses ici) — la lecture NON REPRODUIT
        // couvre transitoire hôte ET interaction ;
        // cpuThread ne voit pas le thread de rendu (cpuProc
        // journalisé en croisement) ; aucun split historique
        // par contrôle n'existe, la part d'excès se lit donc
        // sur le coût isolé entier du contrôle, pas sur son
        // excès propre.
        //
        // Entrelacé v2 (push 238, journal-seul) : au journal
        // 272, HORM-18 Lent récurrent (jugée 80 286 ms,
        // plafond 60 000), lecture v1 EPISODE NON REPRODUIT
        // en séries isolées (total piège 4 225 ms ≤ 1,5×
        // historique, excès jugé 70 924 ms) avec, dans le
        // piège même, un stall hôte sur Numeric isolé (sync
        // 3 787 ms, cpuThread 16 ms, pauseGc 2,4 ms,
        // dGcIdx=1) et aucun levier prouvé. La limite nommée
        // de la v1 devient le discriminant v2 : les séries
        // isolées ne reproduisent ni l'entrelacement jugé
        // (8 contrôles invalidés ensemble, pompe tous les
        // 2 000 poses jugées contre 250 poses en série
        // isolée) ni la phase d'allocation commune. La v2
        // rejoue l'entrelacement exact de la partie jugée
        // (mêmes 8 contrôles, même ordre par itération,
        // mêmes alternances/valeurs, 1 250 itérations, pompe
        // tous les 250 itérations = 2 000 poses, cadence
        // jugée), chronométré par bloc de 250 itérations :
        // wall, sync (poses), pompe, cpuThread du bloc
        // (GetThreadTimes aux bornes du bloc), cpuThread de
        // la pompe du bloc, cpuProc, pauses GC
        // (GetGCMemoryInfo, borne inférieure si dGcIdx > 1),
        // allocKo, heapKo en fin de bloc et chute de heap
        // vs bloc précédent (heap d'entrée pour le bloc 0),
        // pose la plus lente (contrôle + indice), et, par
        // contrôle et par bloc, sync et cpuThread accumulés
        // pose par pose (bracket GetThreadTimes autour de
        // chaque pose : le compteur thread avance par ticks
        // ~15,6 ms, l'attribution par pose d'un tick est
        // approchée, mais la somme par contrôle sur 1 250
        // poses borne l'erreur à quelques ticks — lecture
        // croisée avec le cpuThread exact des séries isolées
        // v1 quand un levier est nommé). Un témoin natif
        // entrelacé comparable suit si le budget le permet :
        // les 4 équivalents natifs exacts (Slider, TextBox,
        // CheckBox, ComboBox WPF, mêmes alternances, blocs
        // de 250 itérations) — Rating, NumericUpDown,
        // Pagination et SegmentedControl n'ont pas
        // d'équivalent natif direct, limite nommée au
        // journal ; le témoin se lit sur la signature de
        // bloc (stall aux chutes de heap, cpuThread < 25 %),
        // pas sur le total (4 contrôles contre 8). Seuils v2
        // pré-enregistrés journalisés avant la phase
        // entrelacée (ligne PIEGE-HORM18-ENTRELACE seuils) ;
        // la lecture v1 et ses seuils sont inchangés.
        // Bornes v2 : démarrage entrelacé ≤ 150 s (la phase
        // peut reproduire l'épisode jugé entier), abandon à
        // la frontière de bloc > 210 s, démarrage témoin
        // natif entrelacé ≤ 180 s, abandon > 210 s — sous le
        // Timeout scénario 240 s, lecture partielle nommée
        // si abandon. État restauré par le finally existant.
        //
        // Le piège ne peut pas faire échouer le scénario :
        // aucune assertion, exceptions absorbées et
        // journalisées par série (l'annulation du runner
        // remonte), bornes de démarrage 180 s / abandon
        // 210 s sous le Timeout 240 s (une série abandonnée
        // rend la lecture partielle, jamais un Gel fabriqué
        // par le piège), état post-jugé restauré et témoin
        // retiré dans tous les cas, temps total exclu de la
        // durée jugée (ExclureTempsJournalSeul, patron
        // PERF-09/TXT-03). Poses, pompes, assertions et
        // plafond 60 000 de la partie jugée inchangés.
        // =====================================================================
        async Task PiegeHorm18Async()
        {
            var chronoPiege = Stopwatch.StartNew();
            const long historiqueMs = 9300;
            ctx.Journal($"PIEGE-HORM18 seuils pre-enregistres : historique juge = {historiqueMs} ms (journaux 266-268 : 9323/9791/9206) ; exces juge = duree jugee - historique ; LEVIER si un controle isole >= 50 % de l'exces juge, qualifie par son cpuThread (>= 75 % de son wall = travail CPU librairie, < 25 % = attente hote/GC, pauses GC >= 75 % = waiter GC ; seuils R1/R6 PERF-09) ; EPISODE HOTE si total piege >= 2x historique, aucun controle >= 50 % de l'exces juge et cpuThread total < 25 % du wall piege ; NON REPRODUIT si total piege <= 1,5x historique avec exces juge > 0 ; PARITE si cout/pose du Slider natif dans +/-20 % du cout/pose SliderCustom ; series isolees de {posesParControle} poses par controle, memes alternances que la partie jugee, pompe tous les 250 poses incluse dans le wall de la serie ; bornes piege : demarrage serie <= 180 s, abandon serie > 210 s (Timeout scenario 240 s) ; journal-seul, aucune assertion, temps exclu de la duree jugee");
            ctx.Journal($"PIEGE-HORM18 debut : duree jugee={dureeJugeMs} ms, exces juge={dureeJugeMs - historiqueMs} ms (plafond juge 60000 ms inchange)");

            var sliderAvant = slider.Value;
            var ratingAvant = rating.Value;
            var numericAvant = numeric.Value;
            var texteAvant = texte.Text;
            var cocheAvant = coche.IsChecked;
            var comboAvant = combo.SelectedIndex;
            var paginationAvant = pagination.CurrentPage;
            var segmenteAvant = segmente.SelectedIndex;
            Controls.Slider? sliderNatif = null;

            var resultats = new List<(string Nom, long WallMs, long CpuThreadMs, double PauseGcMs)>();

            async Task<(long WallMs, long CpuThreadMs, double PauseGcMs)?> MesurerSerieHorm18(string nom, Action reinitialiser, Action<int> poser, Func<int> lireEvenements)
            {
                if (chrono.ElapsedMilliseconds > 180000)
                {
                    ctx.Journal($"PIEGE-HORM18 {nom} : serie sautee (scenario a {chrono.ElapsedMilliseconds} ms, borne de demarrage 180000 ms sous Timeout 240 s)");
                    return null;
                }
                try
                {
                    reinitialiser();
                    await ctx.PomperAsync();
                    int ev0 = lireEvenements();
                    long cpu0 = LireCpuThreadMsHorm18();
                    long cpuProc0 = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
                    long alloc0 = GC.GetTotalAllocatedBytes(false);
                    long gcIdx0 = LireIndexGcHorm18();
                    int gc00 = GC.CollectionCount(0), gc10 = GC.CollectionCount(1), gc20 = GC.CollectionCount(2);
                    long syncTicks = 0, pompeTicks = 0, maxTicks = 0;
                    int maxIdx = -1;
                    var sw = Stopwatch.StartNew();
                    for (int i = 0; i < posesParControle; i++)
                    {
                        if (i % 250 == 0)
                        {
                            ctx.Annulation.ThrowIfCancellationRequested();
                            if (chrono.ElapsedMilliseconds > 210000)
                            {
                                ctx.Journal($"PIEGE-HORM18 {nom} : serie abandonnee a la pose {i} (scenario a {chrono.ElapsedMilliseconds} ms, borne d'abandon 210000 ms) — lecture partielle");
                                return null;
                            }
                        }
                        long t0 = Stopwatch.GetTimestamp();
                        poser(i);
                        long dt = Stopwatch.GetTimestamp() - t0;
                        syncTicks += dt;
                        if (dt > maxTicks) { maxTicks = dt; maxIdx = i; }
                        if (i % 250 == 249)
                        {
                            long p0 = Stopwatch.GetTimestamp();
                            await ctx.PomperAsync();
                            pompeTicks += Stopwatch.GetTimestamp() - p0;
                        }
                    }
                    long pFinal = Stopwatch.GetTimestamp();
                    await ctx.PomperAsync();
                    pompeTicks += Stopwatch.GetTimestamp() - pFinal;
                    sw.Stop();
                    // Pauses GC lues en premier, avant les
                    // lectures CPU qui allouent (leçon PERF-09
                    // v3) : l'intervalle mesuré colle au plus
                    // près à la série.
                    var (pauseGcMs, pauseGcMaxMs, dGcIdx) = LireDeltaPausesGcHorm18(gcIdx0);
                    long cpuThreadMs = LireCpuThreadMsHorm18() - cpu0;
                    long cpuProcMs = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds - cpuProc0;
                    long allocKo = (GC.GetTotalAllocatedBytes(false) - alloc0) / 1024;
                    long wallMs = sw.ElapsedMilliseconds;
                    double syncMs = syncTicks * 1000.0 / Stopwatch.Frequency;
                    double pompeMs = pompeTicks * 1000.0 / Stopwatch.Frequency;
                    double maxPoseMs = maxTicks * 1000.0 / Stopwatch.Frequency;
                    double cpuPct = cpuThreadMs >= 0 && wallMs > 0 ? cpuThreadMs * 100.0 / wallMs : -1;
                    int evenements = lireEvenements() - ev0;
                    ctx.Journal($"PIEGE-HORM18 {nom} : wall={wallMs} ms, sync={syncMs:0} ms, pompe={pompeMs:0} ms, cpuThreadMs={cpuThreadMs}, cpuThreadPct={cpuPct:0.0}, cpuProcMs={cpuProcMs}, pauseGcMs={pauseGcMs:0.0}, pauseGcMaxMs={pauseGcMaxMs:0.0}, dGcIdx={dGcIdx}, dGC0={GC.CollectionCount(0) - gc00}, dGC1={GC.CollectionCount(1) - gc10}, dGC2={GC.CollectionCount(2) - gc20}, allocKo={allocKo}, maxPoseMs={maxPoseMs:0.0}, maxPoseIdx={maxIdx}, evenements={evenements}/{posesParControle} poses, coutParPoseMs={wallMs / (double)posesParControle:0.000}");
                    return (wallMs, cpuThreadMs, pauseGcMs);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-HORM18 {nom} : serie interrompue par l'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scenario inchange");
                    return null;
                }
            }

            void Ajouter(string nom, (long WallMs, long CpuThreadMs, double PauseGcMs)? resultat)
            {
                if (resultat.HasValue) resultats.Add((nom, resultat.Value.WallMs, resultat.Value.CpuThreadMs, resultat.Value.PauseGcMs));
            }

            try
            {
                Ajouter("Slider", await MesurerSerieHorm18("Slider", () => slider.Value = 0, i => slider.Value = (i % 2 == 0) ? 25 : 75, () => compteurs["Slider"].Valeur));
                Ajouter("Rating", await MesurerSerieHorm18("Rating", () => rating.Value = 0, i => rating.Value = (i % 2 == 0) ? 2 : 4, () => compteurs["Rating"].Valeur));
                Ajouter("Numeric", await MesurerSerieHorm18("Numeric", () => numeric.Value = 0, i => numeric.Value = (i % 2 == 0) ? 100 : 200, () => compteurs["Numeric"].Valeur));
                Ajouter("Texte", await MesurerSerieHorm18("Texte", () => texte.Text = "", i => texte.Text = (i % 2 == 0) ? "pair" : "impair", () => compteurs["Texte"].Valeur));
                Ajouter("CheckBox", await MesurerSerieHorm18("CheckBox", () => coche.IsChecked = false, i => coche.IsChecked = i % 2 == 0, () => compteurs["CheckBox"].Valeur));
                Ajouter("ComboBox", await MesurerSerieHorm18("ComboBox", () => combo.SelectedIndex = 0, i => combo.SelectedIndex = i % 4, () => compteurs["ComboBox"].Valeur));
                Ajouter("Pagination", await MesurerSerieHorm18("Pagination", () => pagination.CurrentPage = 1, i => pagination.CurrentPage = (i % 20) + 1, () => compteurs["Pagination"].Valeur));
                Ajouter("Segmented", await MesurerSerieHorm18("Segmented", () => segmente.SelectedIndex = 0, i => segmente.SelectedIndex = i % 3, () => compteurs["Segmented"].Valeur));

                // Témoin natif : Slider WPF, mêmes poses
                // valeur que SliderCustom (25/75), création
                // et premier layout hors chrono de série.
                long natifWallMs = -1;
                var temoin = new Controls.Slider { Minimum = 0, Maximum = 100, Width = 300 };
                sliderNatif = temoin;
                int evNatif = 0;
                temoin.ValueChanged += (_, _) => evNatif++;
                panneau.Children.Add(temoin);
                await ctx.PomperAsync();
                var rNatif = await MesurerSerieHorm18("TemoinNatifSlider", () => temoin.Value = 0, i => temoin.Value = (i % 2 == 0) ? 25 : 75, () => evNatif);
                if (rNatif.HasValue) natifWallMs = rNatif.Value.WallMs;

                long excesJuge = dureeJugeMs - historiqueMs;
                long totalPiege = resultats.Sum(r => r.WallMs);
                long excesPiege = totalPiege - historiqueMs;
                bool complet = resultats.Count == 8;
                long cpuTotalMs = resultats.All(r => r.CpuThreadMs >= 0) ? resultats.Sum(r => r.CpuThreadMs) : -1;
                double cpuPctTotal = cpuTotalMs >= 0 && totalPiege > 0 ? cpuTotalMs * 100.0 / totalPiege : -1;
                double pauseTotalMs = resultats.All(r => r.PauseGcMs >= 0) ? resultats.Sum(r => r.PauseGcMs) : -1;
                double pausePctTotal = pauseTotalMs >= 0 && totalPiege > 0 ? pauseTotalMs * 100.0 / totalPiege : -1;
                string cpuTotalTexte = cpuPctTotal < 0 ? "en echec" : cpuPctTotal.ToString("0.0") + " %";
                string pauseTotalTexte = pausePctTotal < 0 ? "en echec" : pausePctTotal.ToString("0.0") + " %";

                var trouveSlider = resultats.Find(r => r.Nom == "Slider");
                long sliderWallMs = trouveSlider.Nom == null ? -1 : trouveSlider.WallMs;
                bool parite = false;
                string pariteTexte;
                if (natifWallMs >= 0 && sliderWallMs > 0)
                {
                    double ecartPct = (natifWallMs - sliderWallMs) * 100.0 / sliderWallMs;
                    parite = Math.Abs(ecartPct) <= 20.0;
                    pariteTexte = parite ? $"PARITE (ecart {ecartPct:0.0} %, seuil +/-20 %)" : $"HORS PARITE (ecart {ecartPct:0.0} %, seuil +/-20 %)";
                    ctx.Journal($"PIEGE-HORM18 temoin-natif : SliderCustom={sliderWallMs / (double)posesParControle:0.000} ms/pose, Slider natif={natifWallMs / (double)posesParControle:0.000} ms/pose, ecart={ecartPct:0.0} % -> {pariteTexte}");
                }
                else pariteTexte = "temoin natif non mesurable (serie sautee ou SliderCustom absent)";

                string lecture;
                if (!complet)
                {
                    lecture = $"PARTIELLE : {resultats.Count}/8 controles mesures (borne piege 180 s / abandon 210 s) : aucune attribution tranchee, relire les lignes par controle mesurees";
                }
                else
                {
                    var dominant = resultats.OrderByDescending(r => r.WallMs).First();
                    double partExcesJugePct = excesJuge > 0 ? dominant.WallMs * 100.0 / excesJuge : 0;
                    double partTotalPct = totalPiege > 0 ? dominant.WallMs * 100.0 / totalPiege : 0;
                    double cpuPctDom = dominant.CpuThreadMs >= 0 && dominant.WallMs > 0 ? dominant.CpuThreadMs * 100.0 / dominant.WallMs : -1;
                    if (excesJuge <= 0)
                    {
                        lecture = $"JUGE SANS EXCES : duree jugee {dureeJugeMs} ms <= historique {historiqueMs} ms, episode 269 non reproduit ce run ; piege = premiere reference par controle, dominant {dominant.Nom} ({partTotalPct:0.0} % du total piege)";
                    }
                    else if (dominant.WallMs * 2 >= excesJuge)
                    {
                        string qual;
                        if (dominant.CpuThreadMs < 0) qual = "cpuThread en echec sur ce controle : qualification CPU impossible, lecture mixte";
                        else if (dominant.PauseGcMs >= 0 && dominant.PauseGcMs >= dominant.WallMs * 0.75) qual = $"pauses GC {dominant.PauseGcMs:0} ms >= 75 % de son wall : waiter GC sur ce controle, cout librairie non prouve";
                        else if (cpuPctDom >= 75) qual = $"cpuThread {cpuPctDom:0.0} % de son wall (>= 75 %) : travail CPU sur ce controle -> LEVIER LIBRAIRIE {dominant.Nom}";
                        else if (cpuPctDom < 25) qual = $"cpuThread {cpuPctDom:0.0} % de son wall (< 25 %) : attente hote/GC concentree sur sa fenetre, levier librairie non prouve malgre la part d'exces";
                        else qual = $"cpuThread {cpuPctDom:0.0} % de son wall (25-75 %) : lecture mixte sur ce controle";
                        lecture = $"CONTROLE >= 50 % DE L'EXCES JUGE : {dominant.Nom} wall={dominant.WallMs} ms = {partExcesJugePct:0.0} % de l'exces juge ; {qual}";
                        if (dominant.Nom == "Slider" && parite) lecture += " ; temoin natif en parite : cout Slider non specifique librairie";
                    }
                    else if (totalPiege * 2 <= historiqueMs * 3)
                    {
                        lecture = $"EPISODE NON REPRODUIT dans la fenetre piege : total piege {totalPiege} ms <= 1,5x historique alors que l'exces juge = {excesJuge} ms -> transitoire pendant la partie jugee ou interaction de l'entrelacement des 8 controles (non reproduite en series isolees) ; aucun levier par controle prouve";
                    }
                    else if (pausePctTotal >= 75)
                    {
                        lecture = $"WAITER GC : ralentissement distribue (aucun controle >= 50 % de l'exces juge), pauses GC {pausePctTotal:0.0} % du wall piege (>= 75 %) -> l'attente est la pause GC";
                    }
                    else if (cpuPctTotal >= 0 && cpuPctTotal < 25)
                    {
                        lecture = totalPiege >= historiqueMs * 2
                            ? $"EPISODE HOTE : ralentissement distribue (aucun controle >= 50 % de l'exces juge, total piege >= 2x historique), cpuThread total {cpuPctTotal:0.0} % du wall (< 25 %, quasi nul) -> thread prive de CPU, aucun maillon librairie"
                            : $"LECTURE MIXTE : ralentissement distribue modere (total piege entre 1,5x et 2x historique), cpuThread total {cpuPctTotal:0.0} % du wall (< 25 %) : attente hote possible, seuil episode hote (2x) non atteint";
                    }
                    else if (cpuPctTotal >= 75)
                    {
                        lecture = $"TRAVAIL CPU DISTRIBUE : aucun controle >= 50 % de l'exces juge, cpuThread total {cpuPctTotal:0.0} % du wall (>= 75 %) -> cout CPU reparti librairie/harnais, dominant {dominant.Nom} ({partTotalPct:0.0} % du total piege), pas de levier unique";
                    }
                    else
                    {
                        lecture = $"LECTURE MIXTE : aucun seuil tranche (cpuThread total {cpuTotalTexte} du wall, dominant {dominant.Nom} = {partExcesJugePct:0.0} % de l'exces juge) -> relire les lignes par controle";
                    }
                }
                ctx.Journal($"PIEGE-HORM18 LECTURE : {lecture} ; juge={dureeJugeMs} ms, historique={historiqueMs} ms, exces juge={excesJuge} ms, total piege 8 controles={totalPiege} ms, exces piege={excesPiege} ms, cpuThread total={cpuTotalTexte}, pauses GC totales={pauseTotalTexte}, temoin natif : {pariteTexte}");

                // ---------------------------------------------------------
                // Entrelacé v2 (push 238) : réplique fidèle de
                // l'entrelacement jugé, chronométrée par bloc.
                // Seuils pré-enregistrés journalisés AVANT la
                // phase ; lecture PIEGE-HORM18-ENTRELACE
                // LECTURE en fin de phase. Aucune assertion,
                // compteurs jugés déjà fermés (deltas journalisés
                // à titre de preuve que les poses ont levé
                // leurs événements).
                // ---------------------------------------------------------
                // Panneau restauré à la composition jugée (8
                // contrôles) avant la réplique entrelacée : le
                // témoin natif v1 sort du panneau (le finally
                // le retire aussi, retrait idempotent).
                if (sliderNatif != null) panneau.Children.Remove(sliderNatif);
                ctx.Journal("PIEGE-HORM18-ENTRELACE seuils pre-enregistres (push 238) : replique de l'entrelacement juge (8 controles, meme ordre par iteration Slider/Rating/Numeric/Texte/CheckBox/ComboBox/Pagination/Segmented, memes alternances, 1250 iterations, pompe tous les 250 iterations = 2000 poses) ; bloc = 250 iterations + sa pompe ; bloc en stall si wall >= historique/5 + 1000 ms (2860 ms) ; EPISODE HOTE NOMME si au moins un bloc en stall aux chutes de heap (dGcIdx>=1 et heapKo < bloc precedent) avec cpuThread bloc < 25 % du wall et aucun controle CPU dominant ; LEVIER LIBRAIRIE si un controle cumule cpuThread >= 75 % de son sync total entrelace et sync >= 50 % de l'exces entrelace (total entrelace - historique 9300 ms), croise avec son cpuThread de serie isolee v1 ; WAITER GC si un bloc en stall a pauseGcMs >= 75 % de son wall ; INTERACTION si la pompe cumulee >= 50 % de l'exces entrelace avec cpuPompe >= 75 % du wall pompe (travail layout/rendu partage des 8 controles) ; NON REPRODUIT si total entrelace <= 1,5x historique avec exces juge > 0 ; temoin natif entrelace (4 equivalents natifs Slider/TextBox/CheckBox/ComboBox, limite : Rating/Numeric/Pagination/Segmented sans equivalent natif direct) : stall natif si un bloc natif >= 2x la mediane des blocs natifs avec cpuThread < 25 % et chute de heap dGcIdx>=1 ; bornes : demarrage entrelace <= 150 s, abandon a la frontiere de bloc > 210 s, demarrage temoin natif <= 180 s, abandon > 210 s (Timeout scenario 240 s) ; journal-seul, aucune assertion, temps exclu");

                string[] nomsEntrelace = { "Slider", "Rating", "Numeric", "Texte", "CheckBox", "ComboBox", "Pagination", "Segmented" };
                void PoserEntrelace(int c, int i)
                {
                    switch (c)
                    {
                        case 0: slider.Value = (i % 2 == 0) ? 25 : 75; break;
                        case 1: rating.Value = (i % 2 == 0) ? 2 : 4; break;
                        case 2: numeric.Value = (i % 2 == 0) ? 100 : 200; break;
                        case 3: texte.Text = (i % 2 == 0) ? "pair" : "impair"; break;
                        case 4: coche.IsChecked = i % 2 == 0; break;
                        case 5: combo.SelectedIndex = i % 4; break;
                        case 6: pagination.CurrentPage = (i % 20) + 1; break;
                        default: segmente.SelectedIndex = i % 3; break;
                    }
                }

                var blocsEntrelace = new List<(int Bloc, long WallMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, bool ChuteHeap, long AllocKo, double PompeMs, long CpuPompeMs)>();
                long[] syncControleTotal = new long[8];
                long[] cpuControleTotal = new long[8];
                bool cpuControleEchec = false;
                long totalEntrelace = -1;
                bool entrelaceComplet = false;
                long pompeTotalEntrelace = 0, cpuPompeTotalEntrelace = 0, cpuTotalEntrelace = -1;
                if (chrono.ElapsedMilliseconds > 150000)
                {
                    ctx.Journal($"PIEGE-HORM18-ENTRELACE : phase sautee (scenario a {chrono.ElapsedMilliseconds} ms, borne de demarrage 150000 ms sous Timeout 240 s) — lecture entrelacee impossible ce run");
                }
                else
                {
                    try
                    {
                        // Réinitialisation hors chrono sur les
                        // états initiaux jugés (mêmes poses
                        // initiales que la partie jugée).
                        slider.Value = 0; rating.Value = 0; numeric.Value = 0; texte.Text = "";
                        coche.IsChecked = false; combo.SelectedIndex = 0; pagination.CurrentPage = 1; segmente.SelectedIndex = 0;
                        await ctx.PomperAsync();
                        var ev0Entrelace = compteurs.ToDictionary(kv => kv.Key, kv => kv.Value.Valeur);
                        long heapPrecedentEntrelace = GC.GetTotalMemory(false) / 1024;
                        ctx.Journal($"PIEGE-HORM18-ENTRELACE debut : heapEntree={heapPrecedentEntrelace} Ko (chute du bloc 0 lue contre ce heap), scenario a {chrono.ElapsedMilliseconds} ms");
                        var swEntrelace = Stopwatch.StartNew();
                        bool abandonEntrelace = false;
                        for (int b = 0; b < 5 && !abandonEntrelace; b++)
                        {
                            ctx.Annulation.ThrowIfCancellationRequested();
                            if (chrono.ElapsedMilliseconds > 210000)
                            {
                                ctx.Journal($"PIEGE-HORM18-ENTRELACE : phase abandonnee avant le bloc {b} (scenario a {chrono.ElapsedMilliseconds} ms, borne d'abandon 210000 ms) — lecture partielle");
                                abandonEntrelace = true;
                                break;
                            }
                            long cpu0Bloc = LireCpuThreadMsHorm18();
                            long cpuProc0Bloc = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
                            long alloc0Bloc = GC.GetTotalAllocatedBytes(false);
                            long gcIdx0Bloc = LireIndexGcHorm18();
                            long[] syncBloc = new long[8];
                            long[] cpuBloc = new long[8];
                            long maxTicksBloc = 0;
                            int maxControleBloc = -1, maxIdxBloc = -1;
                            var swBloc = Stopwatch.StartNew();
                            for (int k = 0; k < 250; k++)
                            {
                                int i = b * 250 + k;
                                for (int c = 0; c < 8; c++)
                                {
                                    long cpuAvantPose = LireCpuThreadMsHorm18();
                                    long t0Pose = Stopwatch.GetTimestamp();
                                    PoserEntrelace(c, i);
                                    long dtPose = Stopwatch.GetTimestamp() - t0Pose;
                                    long cpuApresPose = LireCpuThreadMsHorm18();
                                    syncBloc[c] += dtPose;
                                    if (cpuAvantPose >= 0 && cpuApresPose >= cpuAvantPose) cpuBloc[c] += cpuApresPose - cpuAvantPose;
                                    else cpuControleEchec = true;
                                    if (dtPose > maxTicksBloc) { maxTicksBloc = dtPose; maxControleBloc = c; maxIdxBloc = i; }
                                }
                            }
                            long cpuPompe0 = LireCpuThreadMsHorm18();
                            long p0Bloc = Stopwatch.GetTimestamp();
                            await ctx.PomperAsync();
                            long pompeTicksBloc = Stopwatch.GetTimestamp() - p0Bloc;
                            long cpuPompe1 = LireCpuThreadMsHorm18();
                            swBloc.Stop();
                            // Pauses GC lues en premier (leçon
                            // PERF-09 v3), puis CPU, alloc, heap.
                            var (pauseGcMs, pauseGcMaxMs, dGcIdx) = LireDeltaPausesGcHorm18(gcIdx0Bloc);
                            long cpuThreadBloc = LireCpuThreadMsHorm18() - cpu0Bloc;
                            long cpuProcBloc = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds - cpuProc0Bloc;
                            long allocKoBloc = (GC.GetTotalAllocatedBytes(false) - alloc0Bloc) / 1024;
                            long heapKoBloc = GC.GetTotalMemory(false) / 1024;
                            bool chuteHeap = heapKoBloc < heapPrecedentEntrelace;
                            long wallBloc = swBloc.ElapsedMilliseconds;
                            double syncMsBloc = syncBloc.Sum() * 1000.0 / Stopwatch.Frequency;
                            double pompeMsBloc = pompeTicksBloc * 1000.0 / Stopwatch.Frequency;
                            long cpuPompeBloc = cpuPompe0 >= 0 && cpuPompe1 >= cpuPompe0 ? cpuPompe1 - cpuPompe0 : -1;
                            double cpuPctBloc = cpuThreadBloc >= 0 && wallBloc > 0 ? cpuThreadBloc * 100.0 / wallBloc : -1;
                            double maxPoseMsBloc = maxTicksBloc * 1000.0 / Stopwatch.Frequency;
                            ctx.Journal($"PIEGE-HORM18-ENTRELACE bloc {b} : wall={wallBloc} ms, sync={syncMsBloc:0} ms, pompe={pompeMsBloc:0} ms, cpuThreadMs={cpuThreadBloc}, cpuThreadPct={cpuPctBloc:0.0}, cpuPompeMs={cpuPompeBloc}, cpuProcMs={cpuProcBloc}, pauseGcMs={pauseGcMs:0.0}, pauseGcMaxMs={pauseGcMaxMs:0.0}, dGcIdx={dGcIdx}, allocKo={allocKoBloc}, heapKo={heapKoBloc}, chuteHeap={chuteHeap}, maxPoseMs={maxPoseMsBloc:0.0}, maxPoseControle={(maxControleBloc >= 0 ? nomsEntrelace[maxControleBloc] : "-")}, maxPoseIdx={maxIdxBloc}");
                            var morceauxControles = new List<string>();
                            for (int c = 0; c < 8; c++)
                            {
                                double syncC = syncBloc[c] * 1000.0 / Stopwatch.Frequency;
                                morceauxControles.Add($"{nomsEntrelace[c]} sync={syncC:0} cpu={cpuBloc[c]}");
                                syncControleTotal[c] += syncBloc[c];
                                cpuControleTotal[c] += cpuBloc[c];
                            }
                            ctx.Journal($"PIEGE-HORM18-ENTRELACE bloc {b} controles (sync ms / cpuThread ms par pose bracketee) : {string.Join(" ; ", morceauxControles)}");
                            blocsEntrelace.Add((b, wallBloc, cpuThreadBloc, pauseGcMs, dGcIdx, chuteHeap, allocKoBloc, pompeMsBloc, cpuPompeBloc));
                            pompeTotalEntrelace += (long)pompeMsBloc;
                            if (cpuPompeBloc >= 0) cpuPompeTotalEntrelace += cpuPompeBloc;
                            heapPrecedentEntrelace = heapKoBloc;
                        }
                        swEntrelace.Stop();
                        totalEntrelace = swEntrelace.ElapsedMilliseconds;
                        entrelaceComplet = blocsEntrelace.Count == 5;
                        cpuTotalEntrelace = blocsEntrelace.All(x => x.CpuThreadMs >= 0) ? blocsEntrelace.Sum(x => x.CpuThreadMs) : -1;
                        var evTxtEntrelace = string.Join(", ", nomsEntrelace.Select(n => $"{n} +{compteurs[n].Valeur - ev0Entrelace[n]}"));
                        ctx.Journal($"PIEGE-HORM18-ENTRELACE total : wall={totalEntrelace} ms, blocs={blocsEntrelace.Count}/5, pompeTotale={pompeTotalEntrelace} ms, cpuPompeTotal={cpuPompeTotalEntrelace} ms, cpuThreadTotal={cpuTotalEntrelace} ms, cpuParControleEchecPartiel={cpuControleEchec}, evenements : {evTxtEntrelace}");
                        for (int c = 0; c < 8; c++)
                        {
                            double syncC = syncControleTotal[c] * 1000.0 / Stopwatch.Frequency;
                            double cpuPctC = syncC > 0 ? cpuControleTotal[c] * 100.0 / syncC : -1;
                            ctx.Journal($"PIEGE-HORM18-ENTRELACE controle {nomsEntrelace[c]} : syncTotal={syncC:0} ms, cpuThreadTotal={cpuControleTotal[c]} ms, cpuThreadPctSync={cpuPctC:0.0}");
                        }
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        ctx.Journal($"PIEGE-HORM18-ENTRELACE interrompu par l'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scenario inchange");
                    }
                }

                // Témoin natif entrelacé (4 équivalents natifs
                // exacts) : même cadence de blocs, lecture sur
                // la signature de bloc, pas sur le total.
                var blocsNatifEntrelace = new List<(int Bloc, long WallMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, bool ChuteHeap)>();
                long totalNatifEntrelace = -1;
                if (chrono.ElapsedMilliseconds > 180000)
                {
                    ctx.Journal($"PIEGE-HORM18-ENTRELACE temoin natif : saute (scenario a {chrono.ElapsedMilliseconds} ms, borne de demarrage 180000 ms)");
                }
                else
                {
                    var sliderN = new Controls.Slider { Minimum = 0, Maximum = 100, Width = 300 };
                    var texteN = new Controls.TextBox { Width = 300 };
                    var cocheN = new Controls.CheckBox { Content = "Tempête" };
                    var comboN = new Controls.ComboBox { Width = 260, ItemsSource = new[] { "A", "B", "C", "D" } };
                    try
                    {
                        panneau.Children.Add(sliderN);
                        panneau.Children.Add(texteN);
                        panneau.Children.Add(cocheN);
                        panneau.Children.Add(comboN);
                        await ctx.PomperAsync();
                        sliderN.Value = 0; texteN.Text = ""; cocheN.IsChecked = false; comboN.SelectedIndex = 0;
                        await ctx.PomperAsync();
                        long heapPrecedentNatif = GC.GetTotalMemory(false) / 1024;
                        ctx.Journal($"PIEGE-HORM18-ENTRELACE temoin natif debut : 4 controles natifs (Slider/TextBox/CheckBox/ComboBox), heapEntree={heapPrecedentNatif} Ko");
                        var swNatif = Stopwatch.StartNew();
                        for (int b = 0; b < 5; b++)
                        {
                            ctx.Annulation.ThrowIfCancellationRequested();
                            if (chrono.ElapsedMilliseconds > 210000)
                            {
                                ctx.Journal($"PIEGE-HORM18-ENTRELACE temoin natif : abandonne avant le bloc {b} (scenario a {chrono.ElapsedMilliseconds} ms, borne d'abandon 210000 ms) — lecture partielle");
                                break;
                            }
                            long cpu0N = LireCpuThreadMsHorm18();
                            long alloc0N = GC.GetTotalAllocatedBytes(false);
                            long gcIdx0N = LireIndexGcHorm18();
                            var swBlocN = Stopwatch.StartNew();
                            for (int k = 0; k < 250; k++)
                            {
                                int i = b * 250 + k;
                                sliderN.Value = (i % 2 == 0) ? 25 : 75;
                                texteN.Text = (i % 2 == 0) ? "pair" : "impair";
                                cocheN.IsChecked = i % 2 == 0;
                                comboN.SelectedIndex = i % 4;
                            }
                            long p0N = Stopwatch.GetTimestamp();
                            await ctx.PomperAsync();
                            double pompeMsN = (Stopwatch.GetTimestamp() - p0N) * 1000.0 / Stopwatch.Frequency;
                            swBlocN.Stop();
                            var (pauseGcMsN, pauseGcMaxMsN, dGcIdxN) = LireDeltaPausesGcHorm18(gcIdx0N);
                            long cpuThreadN = LireCpuThreadMsHorm18() - cpu0N;
                            long allocKoN = (GC.GetTotalAllocatedBytes(false) - alloc0N) / 1024;
                            long heapKoN = GC.GetTotalMemory(false) / 1024;
                            bool chuteN = heapKoN < heapPrecedentNatif;
                            long wallN = swBlocN.ElapsedMilliseconds;
                            double cpuPctN = cpuThreadN >= 0 && wallN > 0 ? cpuThreadN * 100.0 / wallN : -1;
                            ctx.Journal($"PIEGE-HORM18-ENTRELACE temoin natif bloc {b} : wall={wallN} ms, pompe={pompeMsN:0} ms, cpuThreadMs={cpuThreadN}, cpuThreadPct={cpuPctN:0.0}, pauseGcMs={pauseGcMsN:0.0}, pauseGcMaxMs={pauseGcMaxMsN:0.0}, dGcIdx={dGcIdxN}, allocKo={allocKoN}, heapKo={heapKoN}, chuteHeap={chuteN}");
                            blocsNatifEntrelace.Add((b, wallN, cpuThreadN, pauseGcMsN, dGcIdxN, chuteN));
                            heapPrecedentNatif = heapKoN;
                        }
                        swNatif.Stop();
                        totalNatifEntrelace = swNatif.ElapsedMilliseconds;
                        ctx.Journal($"PIEGE-HORM18-ENTRELACE temoin natif total : wall={totalNatifEntrelace} ms, blocs={blocsNatifEntrelace.Count}/5 (4 controles, total non comparable au total librairie 8 controles : lecture sur signature de bloc)");
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        ctx.Journal($"PIEGE-HORM18-ENTRELACE temoin natif interrompu par l'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scenario inchange");
                    }
                    finally
                    {
                        panneau.Children.Remove(sliderN);
                        panneau.Children.Remove(texteN);
                        panneau.Children.Remove(cocheN);
                        panneau.Children.Remove(comboN);
                    }
                }

                // Lecture entrelacée : applique les seuils v2
                // pré-enregistrés, sans ajustement après mesure.
                {
                    long excesEntrelace = totalEntrelace >= 0 ? totalEntrelace - historiqueMs : -1;
                    long seuilStallBloc = historiqueMs / 5 + 1000;
                    var stallsEntrelace = blocsEntrelace.FindAll(x => x.WallMs >= seuilStallBloc);
                    var stallsHoteEntrelace = stallsEntrelace.FindAll(x => x.CpuThreadMs >= 0 && x.CpuThreadMs * 4 < x.WallMs && x.DGcIdx >= 1 && x.ChuteHeap);
                    var stallsGcEntrelace = stallsEntrelace.FindAll(x => x.PauseGcMs >= 0 && x.PauseGcMs * 4 >= x.WallMs * 3);
                    int levierEntrelace = -1;
                    if (excesEntrelace > 0)
                    {
                        for (int c = 0; c < 8; c++)
                        {
                            double syncC = syncControleTotal[c] * 1000.0 / Stopwatch.Frequency;
                            if (syncC * 2 >= excesEntrelace && cpuControleTotal[c] * 4 >= syncC * 3) { levierEntrelace = c; break; }
                        }
                    }
                    bool interactionPompe = excesEntrelace > 0 && pompeTotalEntrelace * 2 >= excesEntrelace && cpuPompeTotalEntrelace * 4 >= pompeTotalEntrelace * 3;
                    double cpuPctTotalEntrelace = cpuTotalEntrelace >= 0 && totalEntrelace > 0 ? cpuTotalEntrelace * 100.0 / totalEntrelace : -1;
                    string lectureEntrelace;
                    if (totalEntrelace < 0 || blocsEntrelace.Count == 0)
                    {
                        lectureEntrelace = "PARTIELLE : phase entrelacee sautee ou interrompue (borne 150 s / abandon 210 s), aucune attribution entrelacee tranchee";
                    }
                    else if (!entrelaceComplet)
                    {
                        lectureEntrelace = $"PARTIELLE : {blocsEntrelace.Count}/5 blocs mesures (abandon 210 s) : relire les lignes par bloc mesurees, aucune attribution tranchee";
                    }
                    else if (excesEntrelace <= 0)
                    {
                        lectureEntrelace = $"ENTRELACE SANS EXCES : total entrelace {totalEntrelace} ms <= historique {historiqueMs} ms, episode juge non reproduit ce run (ni en series isolees ni en entrelacement) -> transitoire pendant la partie jugee";
                    }
                    else if (levierEntrelace >= 0)
                    {
                        double syncLevier = syncControleTotal[levierEntrelace] * 1000.0 / Stopwatch.Frequency;
                        double partExcesLevier = syncLevier * 100.0 / excesEntrelace;
                        double cpuPctLevier = syncLevier > 0 ? cpuControleTotal[levierEntrelace] * 100.0 / syncLevier : -1;
                        var v1Levier = resultats.Find(r => r.Nom == nomsEntrelace[levierEntrelace]);
                        string croisementV1 = v1Levier.Nom == null
                            ? "serie isolee v1 absente pour ce controle"
                            : $"croisement serie isolee v1 : wall={v1Levier.WallMs} ms, cpuThread={v1Levier.CpuThreadMs} ms";
                        lectureEntrelace = $"LEVIER LIBRAIRIE {nomsEntrelace[levierEntrelace]} : sync entrelace={syncLevier:0} ms = {partExcesLevier:0.0} % de l'exces entrelace (>= 50 %), cpuThread={cpuPctLevier:0.0} % de son sync (>= 75 %, thread qui travaille) ; {croisementV1}";
                    }
                    else if (stallsGcEntrelace.Count > 0)
                    {
                        lectureEntrelace = $"WAITER GC ENTRELACE : bloc(s) {string.Join(",", stallsGcEntrelace.ConvertAll(x => x.Bloc))} en stall avec pauseGc >= 75 % du wall -> l'attente entrelacee est la pause GC";
                    }
                    else if (stallsHoteEntrelace.Count > 0)
                    {
                        lectureEntrelace = $"EPISODE HOTE NOMME (entrelace) : bloc(s) {string.Join(",", stallsHoteEntrelace.ConvertAll(x => x.Bloc))} en stall aux chutes de heap (dGcIdx>=1, chute heap) avec cpuThread < 25 % du wall, aucun controle CPU dominant -> thread prive de CPU pendant l'entrelacement meme, aucun maillon librairie";
                    }
                    else if (interactionPompe)
                    {
                        lectureEntrelace = $"INTERACTION ENTRELACEE : pompe cumulee {pompeTotalEntrelace} ms >= 50 % de l'exces entrelace avec cpuPompe {cpuPompeTotalEntrelace} ms >= 75 % du wall pompe -> travail layout/rendu partage des 8 controles invalides ensemble, levier librairie d'interaction (invalidations croisees), pas de controle unique";
                    }
                    else if (totalEntrelace * 2 <= historiqueMs * 3)
                    {
                        lectureEntrelace = $"EPISODE NON REPRODUIT en entrelacement : total entrelace {totalEntrelace} ms <= 1,5x historique alors que l'exces juge = {excesJuge} ms -> transitoire pendant la partie jugee, l'entrelacement fidele ne reproduit pas l'episode";
                    }
                    else if (cpuPctTotalEntrelace >= 0 && cpuPctTotalEntrelace < 25)
                    {
                        lectureEntrelace = $"ATTENTE HOTE DISTRIBUEE (entrelace) : total entrelace >= 1,5x historique, cpuThread total {cpuPctTotalEntrelace:0.0} % du wall (< 25 %), aucun bloc en stall aux chutes de heap nomme -> attente hote distribuee, aucun maillon librairie prouve";
                    }
                    else if (cpuPctTotalEntrelace >= 75)
                    {
                        lectureEntrelace = $"TRAVAIL CPU DISTRIBUE (entrelace) : cpuThread total {cpuPctTotalEntrelace:0.0} % du wall (>= 75 %), aucun controle >= 50 % de l'exces entrelace -> cout CPU reparti en entrelacement, pas de levier unique";
                    }
                    else
                    {
                        lectureEntrelace = $"LECTURE MIXTE (entrelace) : aucun seuil v2 tranche (cpuThread total {(cpuPctTotalEntrelace < 0 ? "en echec" : cpuPctTotalEntrelace.ToString("0.0") + " %")}, blocs en stall={stallsEntrelace.Count}) -> relire les lignes par bloc";
                    }
                    string lectureNatif;
                    if (blocsNatifEntrelace.Count == 0)
                    {
                        lectureNatif = "temoin natif entrelace non mesure (borne 180 s ou interruption)";
                    }
                    else
                    {
                        var wallsNatif = blocsNatifEntrelace.ConvertAll(x => x.WallMs);
                        wallsNatif.Sort();
                        long medianeNatif = wallsNatif[wallsNatif.Count / 2];
                        var stallsNatif = blocsNatifEntrelace.FindAll(x => x.WallMs >= medianeNatif * 2 && x.CpuThreadMs >= 0 && x.CpuThreadMs * 4 < x.WallMs && x.DGcIdx >= 1 && x.ChuteHeap);
                        lectureNatif = stallsNatif.Count > 0
                            ? $"temoin natif entrelace : stall(s) natif(s) bloc(s) {string.Join(",", stallsNatif.ConvertAll(x => x.Bloc))} >= 2x mediane ({medianeNatif} ms) aux chutes de heap cpuThread < 25 % -> signature hote reproduite sur natif entrelace"
                            : $"temoin natif entrelace : aucun stall natif aux chutes de heap (mediane {medianeNatif} ms, total {totalNatifEntrelace} ms) -> signature hote non reproduite sur natif dans sa fenetre";
                    }
                    ctx.Journal($"PIEGE-HORM18-ENTRELACE LECTURE : {lectureEntrelace} ; juge={dureeJugeMs} ms, historique={historiqueMs} ms, exces juge={excesJuge} ms, total entrelace={totalEntrelace} ms, exces entrelace={excesEntrelace} ms, blocs en stall={stallsEntrelace.Count} (seuil bloc {seuilStallBloc} ms), stalls hote={stallsHoteEntrelace.Count}, cpuThread total entrelace={(cpuPctTotalEntrelace < 0 ? "en echec" : cpuPctTotalEntrelace.ToString("0.0") + " %")}, pompe={pompeTotalEntrelace} ms cpuPompe={cpuPompeTotalEntrelace} ms ; {lectureNatif} ; lecture v1 series isolees inchangee ci-dessus");
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                ctx.Journal($"PIEGE-HORM18 interrompu par l'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scenario inchange");
            }
            finally
            {
                try
                {
                    if (sliderNatif != null) panneau.Children.Remove(sliderNatif);
                    slider.Value = sliderAvant;
                    rating.Value = ratingAvant;
                    numeric.Value = numericAvant;
                    texte.Text = texteAvant;
                    coche.IsChecked = cocheAvant;
                    combo.SelectedIndex = comboAvant;
                    pagination.CurrentPage = paginationAvant;
                    segmente.SelectedIndex = segmenteAvant;
                    await ctx.PomperAsync();
                    ctx.Journal("PIEGE-HORM18 restauration : valeurs post-jugees restaurees, temoin natif retire");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-HORM18 restauration interrompue ({ex.GetType().Name} : {ex.Message}) — verdict du scenario inchange");
                }
            }
            ctx.ExclureTempsJournalSeul(chronoPiege.ElapsedMilliseconds, "piège discriminant HORM-18");
        }

        await PiegeHorm18Async();
    }
}
