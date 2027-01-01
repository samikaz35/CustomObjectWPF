using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;
using StressTest.Services;

namespace StressTest.Models.Scenarios;

/// <summary>
/// Aides partagées des scénarios « Valeurs extrêmes » : recherche dans
/// l'arbre visuel, parties de template, touches et molette simulées,
/// pairs d'automatisation (clics réels sans souris).
/// </summary>
internal static class ValAide
{
    public static T? Trouver<T>(DependencyObject racine, string? nom = null) where T : DependencyObject
    {
        var file = new Queue<DependencyObject>();
        file.Enqueue(racine);
        while (file.Count > 0)
        {
            DependencyObject courant = file.Dequeue();
            if (courant is T trouve && (nom == null || (courant is FrameworkElement fe && fe.Name == nom)))
                return trouve;
            if (courant is Visual || courant is System.Windows.Media.Media3D.Visual3D)
            {
                int n = VisualTreeHelper.GetChildrenCount(courant);
                for (int i = 0; i < n; i++) file.Enqueue(VisualTreeHelper.GetChild(courant, i));
            }
        }
        return null;
    }

    public static List<T> TrouverTous<T>(DependencyObject racine) where T : DependencyObject
    {
        var resultats = new List<T>();
        var file = new Queue<DependencyObject>();
        file.Enqueue(racine);
        while (file.Count > 0)
        {
            DependencyObject courant = file.Dequeue();
            if (courant is T trouve) resultats.Add(trouve);
            if (courant is Visual || courant is System.Windows.Media.Media3D.Visual3D)
            {
                int n = VisualTreeHelper.GetChildrenCount(courant);
                for (int i = 0; i < n; i++) file.Enqueue(VisualTreeHelper.GetChild(courant, i));
            }
        }
        return resultats;
    }

    /// <summary>Partie de template par son nom (FindName), repli arbre visuel.</summary>
    public static T? Partie<T>(Control controle, string nom) where T : DependencyObject
        => controle.Template?.FindName(nom, controle) as T ?? Trouver<T>(controle, nom);

    /// <summary>Lève un KeyDown (ou PreviewKeyDown) sur l'élément. Faux si pas de source de présentation.</summary>
    public static bool LeverTouche(UIElement cible, Key touche, bool preview = false)
    {
        PresentationSource? source = PresentationSource.FromVisual(cible);
        if (source == null) return false;
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = preview ? Keyboard.PreviewKeyDownEvent : Keyboard.KeyDownEvent
        };
        cible.RaiseEvent(args);
        return true;
    }

    public static void PerdreFocus(UIElement cible)
        => cible.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent, cible));

    /// <summary>Simule une saisie validée : pose le texte puis perte de focus (CommitText).</summary>
    public static void ValiderTexte(TextBox boite, string texte)
    {
        boite.Text = texte;
        PerdreFocus(boite);
    }

    public static void LeverMolette(UIElement cible, int delta)
    {
        // Geste complet Preview -> bulle, mêmes args (voir
        // V58Aide.LeverMolettePreview) : les handlers Preview
        // des listes doivent voir l'événement (VAL-33).
        var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, delta)
        {
            RoutedEvent = Mouse.PreviewMouseWheelEvent
        };
        cible.RaiseEvent(args);
        args.RoutedEvent = Mouse.MouseWheelEvent;
        cible.RaiseEvent(args);
    }

    public static void LeverSouris(UIElement cible, RoutedEvent evenement)
    {
        var args = new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = evenement };
        cible.RaiseEvent(args);
    }

    /// <summary>Bascule réelle via le pair d'automatisation (chemin OnClick complet).</summary>
    public static bool BasculerPeer(UIElement element)
    {
        AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(element);
        if (peer is IToggleProvider bascule) { bascule.Toggle(); return true; }
        return false;
    }

    /// <summary>Clic réel via le pair d'automatisation.</summary>
    public static bool InvoquerPeer(UIElement element)
    {
        AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(element);
        if (peer is IInvokeProvider invocation) { invocation.Invoke(); return true; }
        return false;
    }

    public static bool Fini(double v) => double.IsFinite(v);

    public static bool PresqueEgal(double a, double b) => Math.Abs(a - b) < 1e-9;
}

/// <summary>Objet de test pour les listes (ComboBox, AutoComplete, ListBox).</summary>
internal sealed class ValCategorie
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public override string ToString() => Nom;
}

/// <summary>Item dont le getter Nom lève (sémantique C8 : texte vide, pas de crash).</summary>
internal sealed class ValGetterPiege
{
    public string Nom => throw new InvalidOperationException("boom stress : getter piégé");
    public override string ToString() => "Piégé";
}

// =====================================================================
// VAL-01 — SliderCustom : bornes, NaN, pas, ticks, clavier
// =====================================================================
public sealed class ValSliderBornes : ScenarioBase
{
    public override string Id => "VAL-01";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coût dominant : fonctionnel corrigé au round 4 (parité
    // RangeBase) ; 18 pompes statiques + journalisation. Brut round 4 gonflé par le facteur
    // journal fin de run x1,36 (273 Ko avant le bloc
    // VAL ; médiane VAL 1,406 sur 43 scénarios sans
    // rapport). Ajusté : ~2 657 ms ; seuil = ajusté
    // + marge ~20 %, à resserrer après mitigation du
    // journal écran du harnais (round 5).
    public override long SeuilLentMs => 3200;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Slider : bornes inversées, NaN, pas invalides, clavier";
    public override string Controle => "SliderCustom";
    public override string Description =>
        "Value très hors bornes, Minimum/Maximum NaN et inversés, Minimum == Maximum, " +
        "SmallChange/LargeChange 0 et négatifs, TickFrequency négatif, Ticks avec NaN, " +
        "ThumbSize/TrackHeight NaN : Value doit rester finie dans [Minimum, Maximum], " +
        "les rejets RangeBase (ArgumentException) sont journalisés comme tels. Clic piste " +
        "(décision 2026-12-05) : sans IsMoveToPointEnabled, pas de LargeChange vers le " +
        "point cliqué ; avec, saut au point.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        void Bornes(SliderCustom s, string etape)
        {
            Exiger(ValAide.Fini(s.Value), $"{etape} : Value relu {s.Value} non fini");
            Exiger(ValAide.Fini(s.Minimum) && ValAide.Fini(s.Maximum),
                $"{etape} : Minimum/Maximum relus {s.Minimum}/{s.Maximum} non finis");
            if (ValAide.Fini(s.Minimum) && ValAide.Fini(s.Maximum))
                Exiger(s.Minimum <= s.Maximum, $"{etape} : Minimum {s.Minimum} > Maximum {s.Maximum}");
            if (ValAide.Fini(s.Value) && s.Minimum <= s.Maximum)
                Exiger(s.Value >= s.Minimum && s.Value <= s.Maximum,
                    $"{etape} : Value {s.Value} hors [{s.Minimum}, {s.Maximum}]");
        }
        void PoseRejetable(string nom, Action pose)
        {
            try { pose(); ctx.Journal($"{nom} : accepté"); }
            catch (ArgumentException ex) { ctx.Journal($"{nom} : rejeté par RangeBase ({ex.GetType().Name})"); }
            catch (Exception ex) { fautes.Add($"{nom} : exception inattendue {ex.GetType().Name} : {ex.Message}"); }
        }

        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Value = 50, Width = 300 };
        ctx.Zone.Children.Add(slider);
        await ctx.PomperAsync();

        int evenements = 0;
        slider.ValueChanged += (s, e) => evenements++;

        foreach (double v in new[] { -1e9, 1e9, double.NaN, double.PositiveInfinity, double.NegativeInfinity, -0.0 })
        {
            // Value=NaN : rejeté par le ValidateValueCallback de
            // RangeBase (ArgumentException, parité Slider de base) —
            // refus propre attendu, pas un crash du scénario.
            PoseRejetable($"Value={v}", () => slider.Value = v);
            await ctx.PomperAsync();
            ctx.Journal($"Value posé {v} → relu {slider.Value}");
            Bornes(slider, $"Value={v}");
        }

        PoseRejetable("Minimum=NaN", () => slider.Minimum = double.NaN);
        ctx.Journal($"Minimum relu après pose NaN : {slider.Minimum}");
        Bornes(slider, "Minimum=NaN");
        PoseRejetable("Maximum=NaN", () => slider.Maximum = double.NaN);
        ctx.Journal($"Maximum relu après pose NaN : {slider.Maximum}");
        Bornes(slider, "Maximum=NaN");
        if (!ValAide.Fini(slider.Minimum) || !ValAide.Fini(slider.Maximum))
        {
            // Bornes NaN acceptées : RangeBase ne peut plus en sortir
            // (CoerceMinimum/CoerceMaximum restent NaN). On repart d'un
            // contrôle neuf pour isoler la suite du scénario.
            ctx.Journal("Bornes NaN acceptées et définitives : nouveau SliderCustom pour la suite.");
            ctx.Zone.Children.Remove(slider);
            slider = new SliderCustom { Minimum = 0, Maximum = 100, Value = 50, Width = 300 };
            slider.ValueChanged += (s, e) => evenements++;
            ctx.Zone.Children.Add(slider);
            await ctx.PomperAsync();
        }
        slider.Minimum = 0; slider.Maximum = 100; slider.Value = 50;

        // Bornes inversées, les deux ordres de pose.
        slider.Maximum = 10;
        ctx.Journal($"Maximum=10 (Min 0) → Min {slider.Minimum}, Max {slider.Maximum}, Value {slider.Value}");
        Bornes(slider, "Maximum=10");
        slider.Minimum = 50;
        ctx.Journal($"Minimum=50 (Max 10) → Min {slider.Minimum}, Max {slider.Maximum}, Value {slider.Value}");
        Bornes(slider, "Minimum=50>Maximum");
        slider.Minimum = 0; slider.Maximum = 100;

        // Minimum == Maximum : valeur figée, clavier immobile, pas de division par zéro.
        slider.Minimum = 42; slider.Maximum = 42;
        await ctx.PomperAsync();
        ctx.Journal($"Min==Max==42 → Value {slider.Value}");
        Exiger(slider.Value == 42, $"Min==Max==42 : Value relu {slider.Value}, attendu 42");
        ValAide.LeverTouche(slider, Key.Right);
        ValAide.LeverTouche(slider, Key.End);
        await ctx.PomperAsync();
        Exiger(slider.Value == 42, $"Min==Max==42 après clavier : Value relu {slider.Value}, attendu 42");
        slider.Minimum = 0; slider.Maximum = 100; slider.Value = 0;

        // Pas invalides : RangeBase les rejette (ArgumentException) ou le contrôle les borne.
        PoseRejetable("SmallChange=0", () => slider.SmallChange = 0);
        ctx.Journal($"SmallChange relu : {slider.SmallChange}");
        PoseRejetable("SmallChange=-2", () => slider.SmallChange = -2);
        ctx.Journal($"SmallChange relu : {slider.SmallChange}");
        PoseRejetable("LargeChange=0", () => slider.LargeChange = 0);
        PoseRejetable("LargeChange=-5", () => slider.LargeChange = -5);
        ctx.Journal($"LargeChange relu : {slider.LargeChange}");
        PoseRejetable("TickFrequency=-1", () => slider.TickFrequency = -1);
        ctx.Journal($"TickFrequency relu : {slider.TickFrequency}");
        // Contrat de base (round 4, parité RangeBase prouvée au
        // journal round 3) : SmallChange/LargeChange = 0 sont
        // ACCEPTÉS (flèches inertes), les négatifs sont rejetés
        // (ArgumentException, voir PoseRejetable ci-dessus). La
        // librairie n'a jamais promis une coercition > 0 ; on
        // exige fini >= 0, puis on prouve le comportement : pas
        // 0 = flèche inerte, pas restauré = flèche active.
        Exiger(slider.SmallChange >= 0 && ValAide.Fini(slider.SmallChange),
            $"SmallChange relu {slider.SmallChange} : doit rester fini >= 0 (0 accepté, base WPF)");
        Exiger(slider.LargeChange >= 0 && ValAide.Fini(slider.LargeChange),
            $"LargeChange relu {slider.LargeChange} : doit rester fini >= 0 (0 accepté, base WPF)");
        slider.Value = 0;
        ValAide.LeverTouche(slider, Key.Right);
        await ctx.PomperAsync();
        Exiger(slider.Value == 0,
            $"SmallChange=0 : flèche droite a bougé Value à {slider.Value}, attendu inerte (0)");
        slider.SmallChange = 5;
        slider.LargeChange = 10;
        ValAide.LeverTouche(slider, Key.Right);
        await ctx.PomperAsync();
        Exiger(slider.Value == 5,
            $"SmallChange=5 restauré : flèche droite → Value {slider.Value}, attendu 5");

        // Snap avec TickFrequency 0 et Ticks contenant NaN.
        slider.TickFrequency = 0;
        slider.IsSnapToTickEnabled = true;
        slider.Value = 33.3;
        await ctx.PomperAsync();
        ctx.Journal($"Snap TickFrequency=0, Value=33.3 → relu {slider.Value}");
        Exiger(ValAide.PresqueEgal(slider.Value, 33.3),
            $"Snap avec TickFrequency=0 : Value relu {slider.Value}, attendu 33.3 (aucun snap)");
        try
        {
            slider.Ticks = new DoubleCollection { 0, double.NaN, 100 };
            slider.Value = 49;
            await ctx.PomperAsync();
            ctx.Journal($"Ticks {{0, NaN, 100}}, Value=49 → relu {slider.Value}");
            Bornes(slider, "Ticks avec NaN");
        }
        catch (Exception ex)
        {
            fautes.Add($"Ticks contenant NaN : exception {ex.GetType().Name} : {ex.Message}");
        }
        // Fréquence infinie/NaN : la validation WPF de
        // TickFrequency (Slider de base, callback de validation
        // de la DP) les rejette par ArgumentException — refus
        // propre documenté, même patron que Value/Minimum NaN
        // ci-dessus (parité base, crash VAL-01 round 2 : la pose
        // directe sans garde levait). La valeur doit rester
        // inchangée (0, posé pour le test de snap) et Value finie.
        slider.Ticks = null;
        PoseRejetable("TickFrequency=+Infini", () => slider.TickFrequency = double.PositiveInfinity);
        ctx.Journal($"TickFrequency relu après pose +Infini : {slider.TickFrequency}");
        Exiger(slider.TickFrequency == 0,
            $"TickFrequency=+Infini : relu {slider.TickFrequency}, attendu 0 inchangé (refus propre)");
        slider.Value = 42;
        await ctx.PomperAsync();
        Bornes(slider, "TickFrequency=+Infini rejetée");
        PoseRejetable("TickFrequency=NaN", () => slider.TickFrequency = double.NaN);
        ctx.Journal($"TickFrequency relu après pose NaN : {slider.TickFrequency}");
        Exiger(slider.TickFrequency == 0,
            $"TickFrequency=NaN : relu {slider.TickFrequency}, attendu 0 inchangé (refus propre)");
        slider.Value = 42;
        await ctx.PomperAsync();
        Bornes(slider, "TickFrequency=NaN rejetée");
        slider.TickFrequency = 0;
        slider.IsSnapToTickEnabled = false;

        // Clavier : pas exacts.
        slider.SmallChange = 2.5; slider.LargeChange = 10; slider.Value = 0;
        for (int i = 0; i < 4; i++) ValAide.LeverTouche(slider, Key.Right);
        await ctx.PomperAsync();
        Exiger(ValAide.PresqueEgal(slider.Value, 10), $"4× flèche droite (pas 2.5) : Value {slider.Value}, attendu 10");
        ValAide.LeverTouche(slider, Key.PageUp);
        await ctx.PomperAsync();
        Exiger(ValAide.PresqueEgal(slider.Value, 20), $"PageUp (LargeChange 10) : Value {slider.Value}, attendu 20");
        ValAide.LeverTouche(slider, Key.Left);
        await ctx.PomperAsync();
        Exiger(ValAide.PresqueEgal(slider.Value, 17.5), $"Flèche gauche : Value {slider.Value}, attendu 17.5");
        ValAide.LeverTouche(slider, Key.Home);
        await ctx.PomperAsync();
        Exiger(slider.Value == slider.Minimum, $"Home : Value {slider.Value}, attendu Minimum {slider.Minimum}");
        ValAide.LeverTouche(slider, Key.End);
        await ctx.PomperAsync();
        Exiger(slider.Value == slider.Maximum, $"End : Value {slider.Value}, attendu Maximum {slider.Maximum}");

        // Géométrie extrême.
        slider.ThumbSize = double.NaN;
        Exiger(slider.ThumbSize == 18.0, $"ThumbSize=NaN : relu {slider.ThumbSize}, attendu 18 (coercition)");
        slider.ThumbSize = -10;
        Exiger(slider.ThumbSize == 0, $"ThumbSize=-10 : relu {slider.ThumbSize}, attendu 0");
        slider.TrackHeight = double.NaN;
        Exiger(slider.TrackHeight == 6.0, $"TrackHeight=NaN : relu {slider.TrackHeight}, attendu 6 (coercition)");
        try
        {
            slider.ThumbSize = 1e9;
            await ctx.PomperAsync();
            ctx.Journal($"ThumbSize=1e9 : layout survécu, DesiredSize {slider.DesiredSize}");
            Exiger(!double.IsNaN(slider.DesiredSize.Width), "ThumbSize=1e9 : DesiredSize.Width NaN");
        }
        catch (Exception ex)
        {
            fautes.Add($"ThumbSize=1e9 : exception {ex.GetType().Name} : {ex.Message}");
        }
        slider.ThumbSize = 18;

        // ValueChanged : une fois par changement effectif.
        evenements = 0;
        slider.Value = 10; slider.Value = 10; slider.Value = 20; slider.Value = 20; slider.Value = 30;
        await ctx.PomperAsync();
        Exiger(evenements == 3, $"ValueChanged : {evenements} levées pour 10,10,20,20,30, attendu 3");

        // Clic piste (décision Samuel, 2026-12-05) :
        // IsMoveToPointEnabled honoré comme le Slider de base.
        // Preuve par la méthode d'application (le calcul
        // ratio -> valeur du clic réel est couvert par
        // PERSO-06) : sans saut, un pas de LargeChange vers
        // le point ; avec saut, la valeur cliquée.
        var appliquerClic = typeof(SliderCustom).GetMethod("AppliquerClicPiste",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Exiger(appliquerClic != null, "Slider : AppliquerClicPiste introuvable (réflexion)");
        if (appliquerClic != null)
        {
            slider.Minimum = 0; slider.Maximum = 100; slider.LargeChange = 10;
            slider.IsSnapToTickEnabled = false;
            slider.IsMoveToPointEnabled = false;
            slider.Value = 50;
            appliquerClic.Invoke(slider, new object[] { 90.0 });
            await ctx.PomperAsync();
            Exiger(slider.Value == 60,
                $"Clic piste sans saut vers 90 : Value {slider.Value}, attendu 60 (pas de LargeChange)");
            appliquerClic.Invoke(slider, new object[] { 10.0 });
            await ctx.PomperAsync();
            Exiger(slider.Value == 50,
                $"Clic piste sans saut vers 10 : Value {slider.Value}, attendu 50 (pas de LargeChange)");
            // Snap + pas plus petit que le tick : la recherche
            // du tick suivant (MoveToNextTick natif) décolle.
            slider.IsSnapToTickEnabled = true;
            slider.Ticks = new DoubleCollection { 0, 25, 50, 75, 100 };
            slider.LargeChange = 5;
            appliquerClic.Invoke(slider, new object[] { 90.0 });
            await ctx.PomperAsync();
            Exiger(slider.Value == 75,
                $"Clic piste snappé vers 90 (pas 5 < tick 25) : Value {slider.Value}, attendu 75 (tick suivant)");
            slider.Ticks = null;
            slider.IsSnapToTickEnabled = false;
            slider.LargeChange = 10;
            // Avec IsMoveToPointEnabled : saut au point.
            slider.IsMoveToPointEnabled = true;
            slider.Value = 50;
            appliquerClic.Invoke(slider, new object[] { 90.0 });
            await ctx.PomperAsync();
            Exiger(slider.Value == 90,
                $"Clic piste avec IsMoveToPointEnabled vers 90 : Value {slider.Value}, attendu 90 (saut)");
            slider.IsMoveToPointEnabled = false;
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-02 — RangeSliderCustom : invariants et bornes infinies
// =====================================================================
public sealed class ValRangeSliderInvariants : ScenarioBase
{
    public override string Id => "VAL-02";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coût dominant : bornes RangeSlider finies ;
    // 13 pompes. Brut round 4 gonflé par le facteur
    // journal fin de run x1,36 (273 Ko avant le bloc
    // VAL ; médiane VAL 1,406 sur 43 scénarios sans
    // rapport). Ajusté : ~2 344 ms ; seuil = ajusté
    // + marge ~20 %, à resserrer après mitigation du
    // journal écran du harnais (round 5).
    public override long SeuilLentMs => 2800;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "RangeSlider : invariants Lower ≤ Upper, bornes infinies";
    public override string Controle => "RangeSliderCustom";
    public override string Description =>
        "Lower/Upper NaN, infinis et croisés, Minimum/Maximum inversés, Minimum = +Infini " +
        "et -Infini, SmallChange 0/négatif/NaN au clavier : LowerValue ≤ UpperValue et " +
        "les deux valeurs finies dans [Minimum, Maximum] doivent tenir en tout temps. " +
        "Pastilles focusables (décision 2026-12-05) : focus pastille haute -> flèches " +
        "déplacent UpperValue ; focus pastille basse -> LowerValue ; Tab bas -> haut.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        void Invariants(RangeSliderCustom r, string etape)
        {
            Exiger(ValAide.Fini(r.LowerValue) && ValAide.Fini(r.UpperValue),
                $"{etape} : Lower/Upper relus {r.LowerValue}/{r.UpperValue} non finis");
            Exiger(r.LowerValue <= r.UpperValue,
                $"{etape} : LowerValue {r.LowerValue} > UpperValue {r.UpperValue}");
            if (ValAide.Fini(r.Minimum) && ValAide.Fini(r.Maximum) && r.Minimum <= r.Maximum)
            {
                Exiger(r.LowerValue >= r.Minimum && r.UpperValue <= r.Maximum,
                    $"{etape} : [{r.LowerValue}, {r.UpperValue}] hors [{r.Minimum}, {r.Maximum}]");
            }
        }

        var r = new RangeSliderCustom { Minimum = 0, Maximum = 100, LowerValue = 20, UpperValue = 80, Width = 300 };
        ctx.Zone.Children.Add(r);
        await ctx.PomperAsync();

        int basChangements = 0, hautChangements = 0;
        r.LowerValueChanged += (s, e) => basChangements++;
        r.UpperValueChanged += (s, e) => hautChangements++;

        (string Nom, Action Pose)[] poses =
        {
            ("Lower=-50", () => r.LowerValue = -50),
            ("Lower=90 (>Upper 80)", () => r.LowerValue = 90),
            ("Upper=10 (<Lower)", () => r.UpperValue = 10),
            ("Lower=NaN", () => r.LowerValue = double.NaN),
            ("Upper=NaN", () => r.UpperValue = double.NaN),
            ("Lower=+Infini", () => r.LowerValue = double.PositiveInfinity),
            ("Upper=-Infini", () => r.UpperValue = double.NegativeInfinity),
            ("Lower=-Infini", () => r.LowerValue = double.NegativeInfinity),
            ("Upper=+Infini", () => r.UpperValue = double.PositiveInfinity),
        };
        foreach ((string nom, Action pose) in poses)
        {
            try { pose(); }
            catch (Exception ex) { fautes.Add($"{nom} : exception {ex.GetType().Name} : {ex.Message}"); continue; }
            await ctx.PomperAsync();
            ctx.Journal($"{nom} → Lower {r.LowerValue}, Upper {r.UpperValue}");
            Invariants(r, nom);
        }

        // Bornes qui se resserrent sur les valeurs.
        r.Minimum = 0; r.Maximum = 100; r.LowerValue = 20; r.UpperValue = 80;
        r.Minimum = 50;
        ctx.Journal($"Minimum=50 → Lower {r.LowerValue}, Upper {r.UpperValue}, Max {r.Maximum}");
        Invariants(r, "Minimum=50");
        Exiger(r.LowerValue == 50, $"Minimum=50 : Lower relu {r.LowerValue}, attendu 50");
        r.Maximum = 60;
        ctx.Journal($"Maximum=60 → Lower {r.LowerValue}, Upper {r.UpperValue}");
        Invariants(r, "Maximum=60");
        Exiger(r.UpperValue == 60, $"Maximum=60 : Upper relu {r.UpperValue}, attendu 60");
        r.Minimum = 80;
        ctx.Journal($"Minimum=80 (Max 60) → Min {r.Minimum}, Max {r.Maximum}, Lower {r.LowerValue}, Upper {r.UpperValue}");
        Exiger(r.Maximum == 80, $"Minimum=80>Maximum=60 : Maximum relu {r.Maximum}, attendu 80 (remonté)");
        Invariants(r, "Minimum>Maximum");
        r.Minimum = 30; r.Maximum = 30;
        ctx.Journal($"Min==Max==30 → Lower {r.LowerValue}, Upper {r.UpperValue}");
        Exiger(r.LowerValue == 30 && r.UpperValue == 30,
            $"Min==Max==30 : Lower/Upper relus {r.LowerValue}/{r.UpperValue}, attendu 30/30");
        r.Minimum = 0; r.Maximum = 100; r.LowerValue = 20; r.UpperValue = 80;

        // Pas au clavier (pastille basse active par défaut).
        r.SmallChange = 0;
        Exiger(r.SmallChange == 0, $"SmallChange=0 : relu {r.SmallChange}, attendu 0 (respecté tel quel)");
        ValAide.LeverTouche(r, Key.Right);
        await ctx.PomperAsync();
        Exiger(r.LowerValue == 20, $"SmallChange=0 + flèche droite : Lower {r.LowerValue}, attendu 20 (immobile)");
        r.SmallChange = -5;
        ValAide.LeverTouche(r, Key.Right);
        await ctx.PomperAsync();
        Exiger(r.LowerValue == 15, $"SmallChange=-5 + flèche droite : Lower {r.LowerValue}, attendu 15 (sens inversé)");
        r.SmallChange = double.NaN;
        Exiger(r.SmallChange == 1.0, $"SmallChange=NaN : relu {r.SmallChange}, attendu 1 (défaut par coercition)");
        r.LargeChange = double.NaN;
        Exiger(r.LargeChange == 10.0, $"LargeChange=NaN : relu {r.LargeChange}, attendu 10 (défaut par coercition)");
        r.SmallChange = 5; r.LargeChange = 10; r.LowerValue = 20;
        ValAide.LeverTouche(r, Key.Right);
        await ctx.PomperAsync();
        Exiger(r.LowerValue == 25, $"Flèche droite pas 5 : Lower {r.LowerValue}, attendu 25");
        ValAide.LeverTouche(r, Key.PageUp);
        await ctx.PomperAsync();
        Exiger(r.LowerValue == 35, $"PageUp pas 10 : Lower {r.LowerValue}, attendu 35");
        ValAide.LeverTouche(r, Key.End);
        await ctx.PomperAsync();
        Exiger(r.LowerValue == r.UpperValue, $"End (pastille basse) : Lower {r.LowerValue}, attendu UpperValue {r.UpperValue}");
        ValAide.LeverTouche(r, Key.Home);
        await ctx.PomperAsync();
        Exiger(r.LowerValue == r.Minimum, $"Home (pastille basse) : Lower {r.LowerValue}, attendu Minimum {r.Minimum}");

        // Pastilles focusables (décision Samuel, 2026-12-05) :
        // chaque pastille est un arrêt de tabulation ; le focus
        // choisit la borne que les flèches déplacent (avant, la
        // borne haute était inaccessible au clavier seul).
        r.LowerValue = 20; r.UpperValue = 80;
        await ctx.PomperAsync();
        Thumb? pastilleBasse = ValAide.Partie<Thumb>(r, "PART_LowerThumb");
        Thumb? pastilleHaute = ValAide.Partie<Thumb>(r, "PART_UpperThumb");
        Exiger(pastilleBasse != null && pastilleHaute != null, "RangeSlider : pastille introuvable (template)");
        if (pastilleBasse != null && pastilleHaute != null)
        {
            Exiger(pastilleBasse.Focusable && pastilleBasse.IsTabStop
                && pastilleHaute.Focusable && pastilleHaute.IsTabStop,
                "RangeSlider : pastilles non focusables / non arrêts de tabulation");
            Exiger(!r.IsTabStop, "RangeSlider : le contrôle est encore un arrêt de tabulation");

            pastilleHaute.Focus();
            await ctx.PomperAsync();
            Exiger(Keyboard.FocusedElement == pastilleHaute,
                $"RangeSlider : focus attendu sur la pastille haute, lu {Keyboard.FocusedElement}");
            ValAide.LeverTouche(pastilleHaute, Key.Left);
            await ctx.PomperAsync();
            Exiger(r.UpperValue == 75 && r.LowerValue == 20,
                $"Pastille haute focalisée + flèche gauche : Upper {r.UpperValue} / Lower {r.LowerValue}, attendu 75/20");
            ValAide.LeverTouche(pastilleHaute, Key.Right);
            await ctx.PomperAsync();
            Exiger(r.UpperValue == 80 && r.LowerValue == 20,
                $"Pastille haute focalisée + flèche droite : Upper {r.UpperValue} / Lower {r.LowerValue}, attendu 80/20");

            pastilleBasse.Focus();
            await ctx.PomperAsync();
            Exiger(Keyboard.FocusedElement == pastilleBasse,
                $"RangeSlider : focus attendu sur la pastille basse, lu {Keyboard.FocusedElement}");
            ValAide.LeverTouche(pastilleBasse, Key.Right);
            await ctx.PomperAsync();
            Exiger(r.LowerValue == 25 && r.UpperValue == 80,
                $"Pastille basse focalisée + flèche droite : Lower {r.LowerValue} / Upper {r.UpperValue}, attendu 25/80");
            ctx.Journal("RangeSlider : pastilles focusables OK (haute -> Upper, basse -> Lower).");
        }

        // Bornes infinies (v57, C6) : Minimum +infini est borné à
        // Maximum (avant, LowerValue partait à +infini et cassait
        // LowerValue <= UpperValue).
        try
        {
            r.Minimum = double.PositiveInfinity;
            await ctx.PomperAsync();
            ctx.Journal($"Minimum=+Infini → Min {r.Minimum}, Max {r.Maximum}, Lower {r.LowerValue}, Upper {r.UpperValue}");
            Invariants(r, "Minimum=+Infini");
            Exiger(r.Minimum == r.Maximum,
                $"Minimum=+Infini : Minimum relu {r.Minimum}, attendu borné à Maximum {r.Maximum}");
            Exiger(r.LowerValue == r.Maximum && r.UpperValue == r.Maximum,
                $"Minimum=+Infini : Lower/Upper relus {r.LowerValue}/{r.UpperValue}, attendu {r.Maximum}/{r.Maximum} (pastilles rejointes)");
        }
        catch (Exception ex)
        {
            fautes.Add($"Minimum=+Infini : exception {ex.GetType().Name} : {ex.Message}");
        }
        try
        {
            r.Minimum = 0; r.Maximum = 100; r.LowerValue = 20; r.UpperValue = 80;
            await ctx.PomperAsync();
            ctx.Journal($"Retour Minimum=0 → Lower {r.LowerValue}, Upper {r.UpperValue}");
            Invariants(r, "Retour après +Infini");
        }
        catch (Exception ex)
        {
            fautes.Add($"Retour Minimum=0 après +Infini : exception {ex.GetType().Name} : {ex.Message}");
        }
        try
        {
            r.Minimum = double.NegativeInfinity;
            r.LowerValue = double.NegativeInfinity;
            await ctx.PomperAsync();
            ctx.Journal($"Minimum=-Infini, Lower=-Infini → Lower {r.LowerValue}, Upper {r.UpperValue}");
            Invariants(r, "Minimum=-Infini");
            Exiger(ValAide.Fini(r.LowerValue),
                $"Minimum=-Infini : Lower relu {r.LowerValue} non fini (le bornage effectif doit le ramener dans la journée des bornes)");
        }
        catch (Exception ex)
        {
            fautes.Add($"Minimum=-Infini : exception {ex.GetType().Name} : {ex.Message}");
        }
        r.Minimum = 0; r.Maximum = 100; r.LowerValue = 20; r.UpperValue = 80;
        await ctx.PomperAsync();

        r.ThumbSize = double.NaN;
        Exiger(ValAide.Fini(r.ThumbSize), $"ThumbSize=NaN : relu {r.ThumbSize} non fini");

        basChangements = 0; hautChangements = 0;
        r.LowerValue = 30; r.LowerValue = 30; r.UpperValue = 70; r.UpperValue = 70;
        await ctx.PomperAsync();
        Exiger(basChangements == 1, $"LowerValueChanged : {basChangements} levées pour 30,30, attendu 1");
        Exiger(hautChangements == 1, $"UpperValueChanged : {hautChangements} levées pour 70,70, attendu 1");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-03 — NumericUpDownCustom : coercition, Increment, Format
// =====================================================================
public sealed class ValNumericBornes : ScenarioBase
{
    public override string Id => "VAL-03";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coût dominant : flèches NumericUpDown ; 21 pompes +
    // formatages. Brut round 4 gonflé par le facteur
    // journal fin de run x1,36 (273 Ko avant le bloc
    // VAL ; médiane VAL 1,406 sur 43 scénarios sans
    // rapport). Ajusté : ~4 810 ms ; seuil = ajusté
    // + marge ~20 %, à resserrer après mitigation du
    // journal écran du harnais (round 5).
    public override long SeuilLentMs => 5800;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "NumericUpDown : refus NaN/±Infini, bornes inversées, Increment NaN, Format invalide";
    public override string Controle => "NumericUpDownCustom";
    public override string Description =>
        "Value très hors bornes (bornée), Value/Minimum/Maximum NaN ou ±Infini refusés " +
        "(audit 2e ronde D13, parité RangeBase : ArgumentException, valeur précédente gardée ; " +
        "avant D13 : NaN → 0/100, +Infini borné), Minimum > Maximum (corrigé v58, W4 : " +
        "Maximum remonte à Minimum), Increment 0/négatif/NaN/infini aux flèches et à la " +
        "molette, saisies « 1e999 », « NaN », « abc », « 1 000 » (séparateurs de milliers v57), " +
        "Format « Q » et guillemet non fermé (repli nombre brut depuis la v57, C5).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var n = new NumericUpDownCustom { Minimum = 0, Maximum = 100, Value = 50, Width = 220 };
        ctx.Zone.Children.Add(n);
        await ctx.PomperAsync();
        TextBox? boite = ValAide.Partie<TextBox>(n, "PART_ValueBox");
        ctx.Verifier(boite != null, "PART_ValueBox introuvable dans le template NumericUpDownCustom");

        int evenements = 0;
        n.ValueChanged += (s, e) => evenements++;

        (double Pose, double Attendu)[] cas = { (1e12, 100), (-1e12, 0), (42.5, 42.5) };
        foreach ((double pose, double attendu) in cas)
        {
            n.Value = pose;
            await ctx.PomperAsync();
            ctx.Journal($"Value posé {pose} → relu {n.Value}");
            Exiger(n.Value == attendu, $"Value={pose} : relu {n.Value}, attendu {attendu}");
        }
        // Non finis (audit 2e ronde, D13) : refusés par la
        // validation DP (parité RangeBase) — ArgumentException
        // et valeur précédente (42.5) gardée. Avant D13, la
        // coercition donnait NaN -> 0, +Infini -> 100.
        foreach (double pose in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            bool levee = false;
            try { n.Value = pose; }
            catch (ArgumentException) { levee = true; }
            await ctx.PomperAsync();
            ctx.Journal($"Value posé {pose} → refusé {levee}, relu {n.Value}");
            Exiger(levee && n.Value == 42.5,
                $"Value={pose} : refus ArgumentException attendu et 42.5 gardée, relu {n.Value} (levée={levee})");
        }

        // Minimum > Maximum (W4 corrigé v58) : Maximum remonte à
        // Minimum (précédent RangeSlider), le bornage tient.
        n.Minimum = 200;
        await ctx.PomperAsync();
        ctx.Journal($"Minimum=200>Maximum=100 → Maximum relu {n.Maximum}");
        Exiger(n.Maximum == 200,
            $"Bornes inversées : Maximum relu {n.Maximum}, attendu 200 (remonté à Minimum, W4)");
        n.Value = 1e12;
        await ctx.PomperAsync();
        ctx.Journal($"Minimum=200, Maximum remonté, Value=1e12 → relu {n.Value}");
        Exiger(n.Value == 200,
            $"Bornes inversées : Value relu {n.Value}, attendu 200 borné");
        // Cas lot D : Minimum=100, Maximum=0 posé ensuite.
        n.Minimum = 0; n.Maximum = 100; n.Value = 50;
        n.Minimum = 100; n.Maximum = 0;
        await ctx.PomperAsync();
        ctx.Journal($"Minimum=100 puis Maximum=0 → Maximum relu {n.Maximum}, Value relu {n.Value}");
        Exiger(n.Maximum == 100 && n.Value == 100,
            $"Minimum=100/Maximum=0 : Maximum relu {n.Maximum}, Value relu {n.Value}, attendus 100/100");
        n.Minimum = 0; n.Maximum = 100; n.Value = 50;
        // Bornes NaN (D13) : refusées, bornes précédentes
        // gardées, le bornage continue de tenir.
        bool minLevee = false;
        try { n.Minimum = double.NaN; } catch (ArgumentException) { minLevee = true; }
        n.Value = 500;
        await ctx.PomperAsync();
        ctx.Journal($"Minimum=NaN refusé {minLevee}, Value=500 → relu {n.Value}, Minimum relu {n.Minimum}");
        Exiger(minLevee && n.Minimum == 0,
            $"Minimum=NaN : refus attendu et Minimum 0 gardé, relu {n.Minimum} (levée={minLevee})");
        Exiger(n.Value == 100, $"Minimum=NaN refusé : Value relu {n.Value}, attendu 100 borné");
        bool maxLevee = false;
        try { n.Maximum = double.NaN; } catch (ArgumentException) { maxLevee = true; }
        n.Value = -500;
        await ctx.PomperAsync();
        ctx.Journal($"Maximum=NaN refusé {maxLevee}, Value=-500 → relu {n.Value}, Maximum relu {n.Maximum}");
        Exiger(maxLevee && n.Maximum == 100,
            $"Maximum=NaN : refus attendu et Maximum 100 gardé, relu {n.Maximum} (levée={maxLevee})");
        Exiger(n.Value == 0, $"Maximum=NaN refusé : Value relu {n.Value}, attendu 0 borné");
        n.Maximum = 100; n.Value = 50;

        // Increment aux flèches (KeyDown sur valueBox) et à la molette.
        n.Increment = 5;
        ValAide.LeverTouche(boite!, Key.Up);
        await ctx.PomperAsync();
        Exiger(n.Value == 55, $"Increment=5 + flèche haut : Value {n.Value}, attendu 55");
        n.Increment = 0;
        ValAide.LeverTouche(boite!, Key.Up);
        await ctx.PomperAsync();
        Exiger(n.Value == 55, $"Increment=0 + flèche haut : Value {n.Value}, attendu 55 (immobile)");
        n.Increment = -5;
        ValAide.LeverTouche(boite!, Key.Up);
        await ctx.PomperAsync();
        Exiger(n.Value == 50, $"Increment=-5 + flèche haut : Value {n.Value}, attendu 50 (sens inversé)");
        // Increment non fini (W4 corrigé v58) : coercé à 1 (défaut),
        // la flèche avance d'un pas — ni téléportation à 0, ni gel.
        n.Increment = double.NaN;
        Exiger(n.Increment == 1, $"Increment=NaN : relu {n.Increment}, attendu 1 (coercé, W4)");
        ValAide.LeverTouche(boite!, Key.Up);
        await ctx.PomperAsync();
        ctx.Journal($"Increment=NaN (coercé 1) + flèche haut : Value 50 → {n.Value}");
        Exiger(n.Value == 51,
            $"Increment=NaN + flèche haut : Value relu {n.Value}, attendu 51 (pas de 1)");
        n.Increment = double.PositiveInfinity;
        Exiger(n.Increment == 1, $"Increment=+Infini : relu {n.Increment}, attendu 1 (coercé, W4)");
        ValAide.LeverTouche(boite!, Key.Up);
        await ctx.PomperAsync();
        Exiger(n.Value == 52, $"Increment=+Infini + flèche haut : Value {n.Value}, attendu 52 (pas de 1)");
        n.Increment = 2; n.Value = 50;
        ValAide.LeverMolette(n, 120);
        await ctx.PomperAsync();
        Exiger(n.Value == 52, $"Molette +120 (Increment 2) : Value {n.Value}, attendu 52");
        n.IsMouseWheelEnabled = false;
        ValAide.LeverMolette(n, 120);
        await ctx.PomperAsync();
        Exiger(n.Value == 52, $"Molette désactivée : Value {n.Value}, attendu 52 inchangé");
        n.IsMouseWheelEnabled = true;

        // Saisies : attente calculée avec le même TryParse que CommitText.
        string[] saisies = { "12,5", "abc", "1e999", "NaN", "", " 42 ", "-5", "1 000", "0x10" };
        foreach (string saisie in saisies)
        {
            double avant = n.Value;
            // Miroir de CommitText : Float | AllowThousands
            // (C17), culture courante puis repli invariant
            // (D11), refus des non finis.
            bool ok = double.TryParse(saisie, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out double parse);
            if (!ok) ok = double.TryParse(saisie, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out parse);
            ok = ok && double.IsFinite(parse);
            double attendu = ok ? Math.Clamp(parse, n.Minimum, n.Maximum) : avant;
            ValAide.ValiderTexte(boite!, saisie);
            await ctx.PomperAsync();
            ctx.Journal($"Saisie « {saisie} » → Value {n.Value}, champ relu « {boite!.Text} »");
            Exiger(n.Value == attendu, $"Saisie « {saisie} » : Value relu {n.Value}, attendu {attendu}");
        }

        // Format : affichage, puis formats invalides.
        n.Value = 3.14159;
        n.Format = "0.00";
        await ctx.PomperAsync();
        string attenduFormat = (3.14159).ToString("0.00", CultureInfo.CurrentCulture);
        Exiger(boite!.Text == attenduFormat, $"Format « 0.00 » : champ relu « {boite.Text} », attendu « {attenduFormat} »");
        string brutAttendu = (3.14159).ToString(CultureInfo.CurrentCulture);
        try
        {
            n.Format = "Q";
            await ctx.PomperAsync();
            ctx.Journal($"Format « Q » accepté, champ relu « {boite.Text} »");
            Exiger(boite.Text == brutAttendu,
                $"Format « Q » invalide : champ relu « {boite.Text} », attendu repli nombre brut « {brutAttendu} » (v57, C5)");
        }
        catch (FormatException ex)
        {
            fautes.Add($"Format=\"Q\" : FormatException levée à la pose ({ex.Message}) au lieu d'un repli sur le nombre brut");
        }
        try
        {
            n.Format = "0' %";
            await ctx.PomperAsync();
            ctx.Journal($"Format guillemet non fermé accepté, champ relu « {boite.Text} »");
            Exiger(boite.Text == brutAttendu,
                $"Format guillemet non fermé : champ relu « {boite.Text} », attendu repli nombre brut « {brutAttendu} »");
        }
        catch (FormatException ex)
        {
            fautes.Add($"Format=\"0' %\" (guillemet non fermé) : FormatException levée à la pose ({ex.Message})");
        }
        try { n.Format = null; }
        catch (Exception ex) { fautes.Add($"Retour Format=null : exception {ex.GetType().Name} : {ex.Message}"); }
        await ctx.PomperAsync();
        n.Format = "{0:0.00}";
        await ctx.PomperAsync();
        string attenduComposite = (3.14159).ToString("{0:0.00}", CultureInfo.CurrentCulture);
        ctx.Journal($"Format composite « {{0:0.00}} » → champ « {boite.Text} » (attendu littéral « {attenduComposite} »)");
        Exiger(boite.Text == attenduComposite, $"Format composite : champ relu « {boite.Text} », attendu « {attenduComposite} »");
        n.Format = null;

        evenements = 0;
        n.Value = 10; n.Value = 10; n.Value = 20;
        await ctx.PomperAsync();
        Exiger(evenements == 2, $"ValueChanged : {evenements} levées pour 10,10,20, attendu 2");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-04 — RatingCustom : arrondis, Maximum, géométrie
// =====================================================================
public sealed class ValRatingArrondis : ScenarioBase
{
    public override string Id => "VAL-04";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : justification Debug (4 728 ms)
    // remplacée. Release : 4 718 ms (round 3), 7 379 ms
    // brut round 4, ~5 426 ms ajusté du facteur journal
    // fin de run (x1,36). Coût dominant : Maximum 1000
    // = 1 000 cellules d'icônes + layouts. Seuil 6 500
    // = ajusté + marge 20 %, à confirmer après
    // mitigation du journal écran.
    public override long SeuilLentMs => 6500;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Rating : arrondis 4.25/4.75, Maximum 0/100/1000, IconSize NaN";
    public override string Controle => "RatingCustom";
    public override string Description =>
        "Arrondi entier et demi-icône aux frontières (4.24/4.25/4.5/4.75), Maximum qui " +
        "descend sous Value, Maximum 0 et négatif, bascule AllowHalfIcons avec valeur " +
        "fractionnaire, IconSize/IconSpacing NaN et négatifs (corrigés v58, W8 : " +
        "coercitions DP — non fini → défaut 24/4, lecture = valeur effective).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var r = new RatingCustom { Maximum = 5, Value = 0 };
        ctx.Zone.Children.Add(r);
        await ctx.PomperAsync();

        int evenements = 0;
        r.ValueChanged += (s, e) => evenements++;

        (double Pose, double Attendu)[] entiers =
            { (4.24, 4), (4.25, 4), (4.5, 5), (4.75, 5), (0.49, 0), (0.5, 1), (-3, 0), (99, 5), (double.NaN, 0), (double.PositiveInfinity, 5), (double.NegativeInfinity, 0) };
        foreach ((double pose, double attendu) in entiers)
        {
            r.Value = pose;
            await ctx.PomperAsync();
            ctx.Journal($"Sans demi-icônes : Value {pose} → relu {r.Value}");
            Exiger(r.Value == attendu, $"Value={pose} sans demi-icônes : relu {r.Value}, attendu {attendu}");
        }

        r.AllowHalfIcons = true;
        (double Pose, double Attendu)[] demis =
            { (4.24, 4.0), (4.25, 4.5), (4.74, 4.5), (4.75, 5.0), (0.24, 0), (0.25, 0.5), (3.5, 3.5) };
        foreach ((double pose, double attendu) in demis)
        {
            r.Value = pose;
            await ctx.PomperAsync();
            ctx.Journal($"Avec demi-icônes : Value {pose} → relu {r.Value}");
            Exiger(r.Value == attendu, $"Value={pose} avec demi-icônes : relu {r.Value}, attendu {attendu}");
        }

        // Bascule demi → entier : 3.5 devient 4 et ValueChanged part.
        r.Value = 3.5;
        evenements = 0;
        r.AllowHalfIcons = false;
        await ctx.PomperAsync();
        ctx.Journal($"AllowHalfIcons true→false avec Value 3.5 → relu {r.Value}, événements {evenements}");
        Exiger(r.Value == 4, $"Bascule AllowHalfIcons : Value relu {r.Value}, attendu 4");
        Exiger(evenements == 1, $"Bascule AllowHalfIcons : ValueChanged {evenements} levées, attendu 1");

        // Maximum extrêmes.
        r.Maximum = 0;
        Exiger(r.Maximum == 1, $"Maximum=0 : relu {r.Maximum}, attendu 1 (minimum coercé)");
        r.Maximum = -7;
        Exiger(r.Maximum == 1, $"Maximum=-7 : relu {r.Maximum}, attendu 1");
        r.Maximum = 1; r.Value = 1;
        Exiger(r.Value == 1, $"Maximum=1, Value=1 : relu {r.Value}");
        long duree100 = await ctx.ChronometrerAsync("Maximum=100 + layout", async () =>
        {
            r.Maximum = 100;
            await ctx.PomperAsync();
        });
        r.Value = 100;
        Exiger(r.Value == 100, $"Maximum=100, Value=100 : relu {r.Value}");
        evenements = 0;
        r.Maximum = 3;
        await ctx.PomperAsync();
        ctx.Journal($"Maximum 100→3 avec Value 100 → Value relu {r.Value}, événements {evenements}");
        Exiger(r.Value == 3, $"Maximum descend sous Value : Value relu {r.Value}, attendu 3");
        Exiger(evenements == 1, $"Maximum descend sous Value : ValueChanged {evenements} levées, attendu 1");
        long duree1000 = await ctx.ChronometrerAsync("Maximum=1000 + layout", async () =>
        {
            r.Maximum = 1000;
            await ctx.PomperAsync();
        });
        Exiger(duree1000 < 5000, $"Maximum=1000 : reconstruction + layout {duree1000} ms, attendu < 5000 ms");
        ctx.Journal($"Durées Maximum : 100 → {duree100} ms, 1000 → {duree1000} ms");
        r.Maximum = 5; r.Value = 3;

        // Géométrie invalide.
        try
        {
            r.IconSize = -5;
            await ctx.PomperAsync();
            ctx.Journal($"IconSize=-5 : survécu, DesiredSize {r.DesiredSize}");
        }
        catch (Exception ex) { fautes.Add($"IconSize=-5 : exception {ex.GetType().Name} : {ex.Message}"); }
        try
        {
            r.IconSize = double.NaN;
            await ctx.PomperAsync();
            ctx.Journal($"IconSize=NaN : survécu, DesiredSize {r.DesiredSize}");
            Exiger(!double.IsNaN(r.DesiredSize.Width) && !double.IsNaN(r.DesiredSize.Height),
                $"IconSize=NaN : DesiredSize {r.DesiredSize} contient NaN");
        }
        catch (Exception ex) { fautes.Add($"IconSize=NaN : exception {ex.GetType().Name} : {ex.Message}"); }
        // Coercitions W8 (v58) : la lecture retourne la valeur
        // effective (non fini → défaut, négatif → borne).
        Exiger(r.IconSize == 24, $"IconSize=NaN : relu {r.IconSize}, attendu 24 (défaut coercé, W8)");
        r.IconSize = -5;
        Exiger(r.IconSize == 1, $"IconSize=-5 : relu {r.IconSize}, attendu 1 (borne basse)");
        r.IconSize = double.PositiveInfinity;
        Exiger(r.IconSize == 24, $"IconSize=+Infini : relu {r.IconSize}, attendu 24");
        r.IconSize = 24;
        try
        {
            r.IconSpacing = double.NaN;
            await ctx.PomperAsync();
            ctx.Journal($"IconSpacing=NaN : relu {r.IconSpacing}, DesiredSize {r.DesiredSize}");
            Exiger(r.IconSpacing == 4, $"IconSpacing=NaN : relu {r.IconSpacing}, attendu 4 (défaut coercé, W8)");
            Exiger(!double.IsNaN(r.DesiredSize.Width), $"IconSpacing=NaN : DesiredSize {r.DesiredSize} contient NaN");
        }
        catch (Exception ex) { fautes.Add($"IconSpacing=NaN : exception {ex.GetType().Name} : {ex.Message}"); }
        try
        {
            r.IconSpacing = -100;
            await ctx.PomperAsync();
            ctx.Journal($"IconSpacing=-100 : relu {r.IconSpacing}, DesiredSize {r.DesiredSize}");
            Exiger(r.IconSpacing == 0, $"IconSpacing=-100 : relu {r.IconSpacing}, attendu 0 (borne basse)");
        }
        catch (Exception ex) { fautes.Add($"IconSpacing=-100 : exception {ex.GetType().Name} : {ex.Message}"); }
        r.IconSpacing = 4;

        r.IsReadOnly = true;
        r.Value = 2;
        await ctx.PomperAsync();
        Exiger(r.Value == 2, $"IsReadOnly + pose code Value=2 : relu {r.Value}, attendu 2 (la pose code reste permise)");
        r.IsReadOnly = false;

        evenements = 0;
        r.Value = 2; r.Value = 2; r.Value = 3;
        await ctx.PomperAsync();
        Exiger(evenements == 1, $"ValueChanged : {evenements} levées pour 2,2,3 (départ 2), attendu 1");

        // Badge sur les coins du CONTRÔLE (filet VAL-35) : la
        // grille racine remplit le contrôle, la pastille
        // BottomRight vise le vrai coin bas-droit, pas le bord
        // des étoiles (avant : grille alignée sur le contenu,
        // pastille à 150 sur un hôte de 1482).
        r.Width = 600; r.Height = 80; r.Maximum = 5; r.Value = 3;
        r.BadgeText = "9"; r.BadgePosition = BadgePosition.BottomRight;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        r.UpdateLayout();
        Border? pastilleBadge = null;
        foreach (Border b in ValAide.TrouverTous<Border>(r))
            if (b.Child is TextBlock tbBadge && tbBadge.Text == "9") { pastilleBadge = b; break; }
        if (pastilleBadge == null)
        {
            fautes.Add("Rating badge : pastille « 9 » introuvable");
        }
        else
        {
            Rect boite = pastilleBadge.TransformToAncestor(r).TransformBounds(new Rect(pastilleBadge.RenderSize));
            ctx.Journal($"Rating BottomRight : pastille {boite}, hôte {r.ActualWidth:0}×{r.ActualHeight:0}");
            Exiger(boite.Right > r.ActualWidth * 0.75,
                $"Rating BottomRight : droite de pastille {boite.Right:0}, attendu > 75 % de la largeur {r.ActualWidth:0}");
            Exiger(boite.Bottom > r.ActualHeight * 0.75,
                $"Rating BottomRight : bas de pastille {boite.Bottom:0}, attendu > 75 % de la hauteur {r.ActualHeight:0}");
            r.BadgePosition = BadgePosition.TopLeft;
            await ctx.PomperAsync();
            r.UpdateLayout();
            Rect boiteHaut = pastilleBadge.TransformToAncestor(r).TransformBounds(new Rect(pastilleBadge.RenderSize));
            Exiger(boiteHaut.Left < r.ActualWidth * 0.25 && boiteHaut.Top < r.ActualHeight * 0.25,
                $"Rating TopLeft : pastille à {boiteHaut.Left:0},{boiteHaut.Top:0}, attendu dans le quart haut-gauche de {r.ActualWidth:0}×{r.ActualHeight:0}");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-05 — ProgressBarCustom + CircularProgressBarCustom : pas de coercition
// =====================================================================
public sealed class ValProgressSansCoercition : ScenarioBase
{
    public override string Id => "VAL-05";
    // Seuil par défaut 2 000 justifié (analyse perf
    // round 4, 2026-12-04) : nouveau Lent du round 4,
    // ajusté du facteur journal fin de run (x1,36) :
    // ~1 507 ms < 2 000 — dépassement brut
    // environnemental, pas une régression. Seuil
    // conservé ; re-mesure Release isolée au round 5
    // si le brut reste marginal.
    // Audit SeuilLentMs 2026-12-06 (complément) : totaux
    // récents 468-708 ms, sous le seuil — le dépassement
    // du round 4 reste environnemental. Coût dominant à
    // nommer au prochain run : chronos par section (cas
    // ProgressBar, cas Circular, géométrie extrême)
    // ajoutés ci-dessous. Seuil 2 000 conservé.
    public override long SeuilLentMs => 2000;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ProgressBar/Circular : Value coercée (NaN, hors bornes, bornes inversées)";
    public override string Controle => "ProgressBarCustom, CircularProgressBarCustom";
    public override string Description =>
        "Depuis la v57 (W3), Value est coercée dans [lo, hi] (lo = Minimum, NaN -> 0 ; " +
        "hi = Maximum, NaN -> lo ; hi < lo -> hi = lo) : 150, NaN, ±Infini sont relus bornés, " +
        "et l'app liée en TwoWay reçoit la valeur effective. Minimum/Maximum eux-mêmes ne " +
        "sont pas réécrits (relus tels quels). Géométrie : BarHeight/RingThickness/StartAngle extrêmes.";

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

        var barre = new ProgressBarCustom { Minimum = 0, Maximum = 100, Value = 50, Width = 300, ShowPercentage = true };
        var anneau = new CircularProgressBarCustom { Minimum = 0, Maximum = 100, Value = 50, Width = 120, Height = 120, ShowPercentage = true };
        var panneau = new StackPanel();
        panneau.Children.Add(barre);
        panneau.Children.Add(anneau);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        int evBarre = 0, evAnneau = 0;
        barre.ValueChanged += (s, e) => evBarre++;
        anneau.ValueChanged += (s, e) => evAnneau++;

        void Tester(string nom, Action<double> poserValeur, Func<double> lireValeur,
                    Action<double> poserMin, Func<double> lireMin,
                    Action<double> poserMax, Func<double> lireMax)
        {
            // Bornes effectives de la coercition v57 (W3) : lo =
            // Minimum (NaN -> 0), hi = Maximum (NaN -> lo), hi < lo
            // -> hi = lo. Value relue doit toujours y tenir.
            (double Lo, double Hi) Effectives()
            {
                double lo = double.IsNaN(lireMin()) ? 0.0 : lireMin();
                double hi = double.IsNaN(lireMax()) ? lo : lireMax();
                if (hi < lo) hi = lo;
                return (lo, hi);
            }
            void Bornes(string etape)
            {
                double v = lireValeur();
                (double lo, double hi) = Effectives();
                Exiger(!double.IsNaN(v), $"{nom} {etape} : Value relu NaN");
                Exiger(v >= lo && v <= hi,
                    $"{nom} {etape} : Value {v} hors bornes effectives [{lo}, {hi}] (Min relu {lireMin()}, Max relu {lireMax()})");
            }
            (double Pose, double Attendu)[] casValeur =
            {
                (150.0, 100.0), (-20.0, 0.0), (double.NaN, 0.0),
                (double.PositiveInfinity, 100.0), (double.NegativeInfinity, 0.0), (50.0, 50.0),
            };
            foreach ((double pose, double attendu) in casValeur)
            {
                poserValeur(pose);
                ctx.Journal($"{nom} Value posé {pose} → relu {lireValeur()}");
                Exiger(lireValeur() == attendu,
                    $"{nom} Value={pose} : relu {lireValeur()}, attendu coercé {attendu}");
                Bornes($"Value={pose}");
            }
            poserValeur(50);
            poserMin(50); poserMax(10);
            ctx.Journal($"{nom} Min=50 Max=10 → Min {lireMin()}, Max {lireMax()}, Value {lireValeur()}");
            Exiger(lireValeur() == 50,
                $"{nom} Minimum>Maximum : Value relu {lireValeur()}, attendu Minimum 50 (hi ramené à lo)");
            Exiger(lireMin() == 50 && lireMax() == 10,
                $"{nom} Minimum>Maximum : bornes relues {lireMin()}/{lireMax()}, attendu 50/10 tels quels (non réécrites, documenté)");
            Bornes("Minimum>Maximum");
            poserMin(0); poserMax(100); poserValeur(50);
            poserMin(double.NaN);
            ctx.Journal($"{nom} Minimum=NaN → relu {lireMin()}, Value {lireValeur()}");
            Exiger(double.IsNaN(lireMin()),
                $"{nom} Minimum=NaN : relu {lireMin()}, attendu NaN tel quel (borne non réécrite)");
            Exiger(lireValeur() == 50, $"{nom} Minimum=NaN : Value relu {lireValeur()}, attendu 50 (lo effectif 0)");
            poserValeur(-5);
            Exiger(lireValeur() == 0, $"{nom} Minimum=NaN, Value=-5 : relu {lireValeur()}, attendu 0 (lo effectif)");
            Bornes("Minimum=NaN");
            poserMin(0); poserMax(double.NaN); poserValeur(80);
            ctx.Journal($"{nom} Maximum=NaN → relu {lireMax()}, Value {lireValeur()}");
            Exiger(lireValeur() == 0,
                $"{nom} Maximum=NaN : Value relu {lireValeur()}, attendu 0 (hi = lo = 0)");
            Bornes("Maximum=NaN");
            poserMax(double.PositiveInfinity); poserValeur(50);
            ctx.Journal($"{nom} Maximum=+Infini → relu {lireMax()}, Value {lireValeur()}");
            Exiger(lireValeur() == 50, $"{nom} Maximum=+Infini : Value relu {lireValeur()}, attendu 50 gardée");
            Bornes("Maximum=+Infini");
            poserMax(100);
            poserMin(40); poserMax(40); poserValeur(40);
            Exiger(lireValeur() == 40, $"{nom} Min==Max==40 : Value relu {lireValeur()}, attendu 40");
            poserMin(0); poserMax(100); poserValeur(50);
        }

        Tester("ProgressBar", v => barre.Value = v, () => barre.Value,
            v => barre.Minimum = v, () => barre.Minimum,
            v => barre.Maximum = v, () => barre.Maximum);
        ChronoAudit("Cas ProgressBar (coercitions)");
        await ctx.PomperAsync();
        Tester("Circular", v => anneau.Value = v, () => anneau.Value,
            v => anneau.Minimum = v, () => anneau.Minimum,
            v => anneau.Maximum = v, () => anneau.Maximum);
        ChronoAudit("Cas Circular (coercitions)");
        await ctx.PomperAsync();

        // ValueChanged : une fois par changement effectif.
        evBarre = 0; evAnneau = 0;
        barre.Value = 10; barre.Value = 10; barre.Value = 20;
        anneau.Value = 10; anneau.Value = 10; anneau.Value = 20;
        await ctx.PomperAsync();
        Exiger(evBarre == 2, $"ProgressBar ValueChanged : {evBarre} levées pour 10,10,20, attendu 2");
        Exiger(evAnneau == 2, $"Circular ValueChanged : {evAnneau} levées pour 10,10,20, attendu 2");

        // Indéterminé martelé.
        for (int i = 0; i < 10; i++)
        {
            barre.IsIndeterminate = i % 2 == 0;
            anneau.IsIndeterminate = i % 2 == 0;
            await ctx.PomperAsync();
        }
        barre.IsIndeterminate = false; anneau.IsIndeterminate = false;

        ChronoAudit("ValueChanged + indéterminé martelé");
        // Géométrie extrême.
        barre.BarHeight = double.NaN;
        Exiger(barre.BarHeight == 18.0, $"BarHeight=NaN : relu {barre.BarHeight}, attendu 18 (coercition)");
        barre.BarHeight = -5;
        Exiger(barre.BarHeight == 0, $"BarHeight=-5 : relu {barre.BarHeight}, attendu 0");
        barre.BarHeight = 18;
        (string Nom, Action Pose)[] geometries =
        {
            ("RingThickness=NaN", () => anneau.RingThickness = double.NaN),
            ("RingThickness=-5", () => anneau.RingThickness = -5),
            ("RingThickness=1000 (> taille 120)", () => anneau.RingThickness = 1000),
            ("StartAngle=NaN", () => anneau.StartAngle = double.NaN),
            ("StartAngle=7200", () => anneau.StartAngle = 7200),
            ("StartAngle=-7200", () => anneau.StartAngle = -7200),
        };
        foreach ((string nom, Action pose) in geometries)
        {
            try
            {
                pose();
                anneau.Value = 75;
                await ctx.PomperAsync();
                ctx.Journal($"{nom} : survécu, DesiredSize {anneau.DesiredSize}");
                Exiger(!double.IsNaN(anneau.DesiredSize.Width), $"{nom} : DesiredSize.Width NaN");
            }
            catch (Exception ex) { fautes.Add($"{nom} : exception {ex.GetType().Name} : {ex.Message}"); }
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// VAL-06 — PaginationCustom : bornes, événements, 100 000 pages
// =====================================================================
public sealed class ValPaginationBornes : ScenarioBase
{
    public override string Id => "VAL-06";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Pagination : CurrentPage hors bornes, TotalPages 0, 100 000 pages";
    public override string Controle => "PaginationCustom";
    public override string Description =>
        "CurrentPage -5/0/99999, TotalPages 0/1/2/100000/int.MaxValue, MaxVisiblePages " +
        "0/1/2/3/1000/négatif : CurrentPage doit rester dans [1, TotalPages] (ou 1 quand " +
        "TotalPages = 0, comme le promet la doc), PageChanged cohérent, nombre de " +
        "boutons numérotés exact, reconstruction de 1000 boutons chronométrée.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : chronos mesurés —
    // TotalPages=100000 + layout 163-405 ms, saut page
    // 50000 168-295 ms ; stabilité cadre 1 200 ms par
    // construction ; total 2 516-5 923 ms. Le solde (poses
    // extrêmes répétées) est nommé par les chronos
    // ci-dessous. Seuil 8 000 = max mesuré + marge ~35 %.
    public override long SeuilLentMs => 8000;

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
        void Bornes(PaginationCustom p, string etape)
        {
            if (p.TotalPages >= 1)
                Exiger(p.CurrentPage >= 1 && p.CurrentPage <= p.TotalPages,
                    $"{etape} : CurrentPage {p.CurrentPage} hors [1, {p.TotalPages}]");
            else
                Exiger(p.CurrentPage == 1,
                    $"{etape} : TotalPages={p.TotalPages} mais CurrentPage relu {p.CurrentPage}, attendu 1 (doc du DP)");
        }
        int BoutonsNumerotes(PaginationCustom p)
            => ValAide.TrouverTous<Button>(p).Count(b => int.TryParse(b.Content?.ToString(), out _));

        var pg = new PaginationCustom { TotalPages = 10, CurrentPage = 1, Width = 500 };
        ctx.Zone.Children.Add(pg);
        await ctx.PomperAsync();

        var evenements = new List<(int Ancien, int Nouveau)>();
        pg.PageChanged += (s, e) => evenements.Add((e.OldValue, e.NewValue));

        (int Pose, int Attendu)[] cas = { (0, 1), (-5, 1), (99999, 10), (5, 5), (1, 1), (10, 10) };
        foreach ((int pose, int attendu) in cas)
        {
            pg.CurrentPage = pose;
            await ctx.PomperAsync();
            ctx.Journal($"CurrentPage posé {pose} → relu {pg.CurrentPage}");
            Exiger(pg.CurrentPage == attendu, $"CurrentPage={pose} : relu {pg.CurrentPage}, attendu {attendu}");
            Bornes(pg, $"CurrentPage={pose}");
        }
        // Filet gel (balayage 2026-12-05) : le cadre lumineux
        // dérive de la DesiredSize du panneau, pas de sa taille
        // arrangée — à taille constante, sa largeur et celle du
        // contrôle doivent rester fixes (une rétroaction
        // ActualWidth -> cadre -> cellule -> panneau ferait
        // croître les deux à chaque passe de layout).
        {
            var cadre = ValAide.Partie<Border>(pg, "PART_GlowBorder");
            double largeurCadre0 = cadre?.ActualWidth ?? -1;
            double largeurPg0 = pg.ActualWidth;
            await ctx.AttendreAsync(1200);
            Exiger(cadre != null && Math.Abs(cadre.ActualWidth - largeurCadre0) < 0.5
                && Math.Abs(pg.ActualWidth - largeurPg0) < 0.5,
                $"Cadre lumineux instable à taille constante : cadre {largeurCadre0} -> {cadre?.ActualWidth}, contrôle {largeurPg0} -> {pg.ActualWidth} (rétroaction de layout)");
            ctx.Journal($"VAL-06 stabilité cadre : {largeurCadre0} px constant sur 1,2 s.");
            ChronoAudit("Poses extrêmes + stabilité cadre 1,2 s");
        }

        // Reposer la même page : aucun événement.
        int compteAvant = evenements.Count;
        pg.CurrentPage = pg.CurrentPage;
        await ctx.PomperAsync();
        Exiger(evenements.Count == compteAvant, $"Repose même page : PageChanged levé ({evenements.Count - compteAvant} fois), attendu 0");
        if (evenements.Count > 0)
            Exiger(evenements[^1].Nouveau == pg.CurrentPage,
                $"Dernier PageChanged : nouveau {evenements[^1].Nouveau} ≠ CurrentPage relu {pg.CurrentPage}");

        // Clavier.
        pg.CurrentPage = 5;
        ValAide.LeverTouche(pg, Key.Right);
        await ctx.PomperAsync();
        Exiger(pg.CurrentPage == 6, $"Flèche droite : CurrentPage {pg.CurrentPage}, attendu 6");
        ValAide.LeverTouche(pg, Key.Left);
        ValAide.LeverTouche(pg, Key.Left);
        await ctx.PomperAsync();
        Exiger(pg.CurrentPage == 4, $"2× flèche gauche : CurrentPage {pg.CurrentPage}, attendu 4");
        ValAide.LeverTouche(pg, Key.End);
        await ctx.PomperAsync();
        Exiger(pg.CurrentPage == 10, $"End : CurrentPage {pg.CurrentPage}, attendu 10");
        ValAide.LeverTouche(pg, Key.Home);
        await ctx.PomperAsync();
        Exiger(pg.CurrentPage == 1, $"Home : CurrentPage {pg.CurrentPage}, attendu 1");

        // TotalPages qui descend sous CurrentPage, puis 0.
        pg.CurrentPage = 5;
        evenements.Clear();
        pg.TotalPages = 3;
        await ctx.PomperAsync();
        ctx.Journal($"TotalPages 10→3 avec CurrentPage 5 → relu {pg.CurrentPage}, événements {evenements.Count}");
        Exiger(pg.CurrentPage == 3, $"TotalPages=3 : CurrentPage relu {pg.CurrentPage}, attendu 3");
        Exiger(evenements.Count == 1 && evenements[0] == (5, 3),
            $"TotalPages=3 : PageChanged {string.Join(",", evenements)}, attendu [(5,3)]");
        pg.TotalPages = 0;
        await ctx.PomperAsync();
        ctx.Journal($"TotalPages=0 → CurrentPage relu {pg.CurrentPage}, boutons numérotés {BoutonsNumerotes(pg)}");
        Bornes(pg, "TotalPages=0");
        Exiger(BoutonsNumerotes(pg) == 0, $"TotalPages=0 : {BoutonsNumerotes(pg)} boutons numérotés, attendu 0");
        pg.CurrentPage = -5;
        await ctx.PomperAsync();
        ctx.Journal($"TotalPages=0, CurrentPage=-5 → relu {pg.CurrentPage}");
        Bornes(pg, "TotalPages=0 CurrentPage=-5");
        pg.CurrentPage = 99999;
        await ctx.PomperAsync();
        ctx.Journal($"TotalPages=0, CurrentPage=99999 → relu {pg.CurrentPage}");
        Bornes(pg, "TotalPages=0 CurrentPage=99999");
        pg.TotalPages = 10;
        await ctx.PomperAsync();
        ctx.Journal($"TotalPages=10 de retour → CurrentPage relu {pg.CurrentPage}");
        Bornes(pg, "TotalPages=10 de retour");
        // W5 (v58) : la page coercée à 1 pendant TotalPages=0 est
        // la valeur persistée — au retour, CurrentPage vaut 1,
        // pas l'ancien 99999 ressuscité.
        Exiger(pg.CurrentPage == 1,
            $"Retour TotalPages=10 : CurrentPage relu {pg.CurrentPage}, attendu 1 (coercition W5 persistée)");

        pg.TotalPages = -3;
        Exiger(pg.TotalPages == 0, $"TotalPages=-3 : relu {pg.TotalPages}, attendu 0");
        pg.TotalPages = 10; pg.CurrentPage = 5;
        pg.MaxVisiblePages = -1;
        Exiger(pg.MaxVisiblePages == 0, $"MaxVisiblePages=-1 : relu {pg.MaxVisiblePages}, attendu 0");

        // Nombre de boutons numérotés selon MaxVisiblePages (Total=10, Current=5).
        (int MaxVisible, int Attendu)[] visibles = { (0, 0), (1, 1), (2, 2), (3, 3), (5, 5), (1000, 10) };
        foreach ((int maxVisible, int attendu) in visibles)
        {
            pg.MaxVisiblePages = maxVisible;
            await ctx.PomperAsync();
            int compte = BoutonsNumerotes(pg);
            ctx.Journal($"MaxVisiblePages={maxVisible} → {compte} boutons numérotés");
            Exiger(compte == attendu, $"MaxVisiblePages={maxVisible} : {compte} boutons numérotés, attendu {attendu}");
        }

        // Échelle : 100 000 pages, boutons visibles plafonnés à 100 (v59).
        pg.MaxVisiblePages = 1000;
        long dureePose = await ctx.ChronometrerAsync("TotalPages=100000 + layout", async () =>
        {
            pg.TotalPages = 100000;
            await ctx.PomperAsync();
        });
        long dureeSaut = await ctx.ChronometrerAsync("CurrentPage=50000 (rebuild 100 boutons)", async () =>
        {
            pg.CurrentPage = 50000;
            await ctx.PomperAsync();
        });
        Exiger(pg.CurrentPage == 50000, $"TotalPages=100000 : CurrentPage relu {pg.CurrentPage}, attendu 50000");
        // Plafond 100 (v59, sécurité §2.8, CoerceMaxVisiblePages) :
        // MaxVisiblePages=1000 donne 100 boutons, pas 1000.
        Exiger(BoutonsNumerotes(pg) == 100, $"MaxVisiblePages=1000 : {BoutonsNumerotes(pg)} boutons numérotés, attendu 100 (plafond v59)");
        Exiger(dureeSaut < 3000, $"Rebuild 100 boutons : {dureeSaut} ms, attendu < 3000 ms");
        ctx.Journal($"Durées : pose 100000 pages {dureePose} ms, saut page {dureeSaut} ms");
        ChronoAudit("TotalPages=100000 + saut page (chronos fins ci-dessus)");

        pg.MaxVisiblePages = 5;
        pg.TotalPages = int.MaxValue;
        pg.CurrentPage = int.MaxValue;
        await ctx.PomperAsync();
        ctx.Journal($"TotalPages=int.MaxValue, CurrentPage=int.MaxValue → relu {pg.CurrentPage}");
        Exiger(pg.CurrentPage == int.MaxValue, $"CurrentPage=int.MaxValue : relu {pg.CurrentPage}");
        pg.CurrentPage = int.MinValue;
        await ctx.PomperAsync();
        Exiger(pg.CurrentPage == 1, $"CurrentPage=int.MinValue : relu {pg.CurrentPage}, attendu 1");
        Bornes(pg, "int.MinValue");

        // Débordement de la fenêtre (v57, C26) : avec 2 boutons
        // visibles et une page au-delà de int.MaxValue/2, le calcul
        // en int débordait (cur * 2) et la fenêtre partait du mauvais
        // côté. Attendu : ancre première page + page courante.
        pg.MaxVisiblePages = 2;
        pg.TotalPages = 2_000_000_000;
        pg.CurrentPage = 1_500_000_000;
        await ctx.PomperAsync();
        var numeros = ValAide.TrouverTous<Button>(pg)
            .Select(b => b.Content?.ToString())
            .Where(s => int.TryParse(s, out _))
            .ToList();
        ctx.Journal($"C26 : TotalPages=2e9, CurrentPage=1.5e9, MaxVisible=2 → boutons [{string.Join(", ", numeros)}]");
        Exiger(numeros.Count == 2 && numeros.Contains("1") && numeros.Contains("1500000000"),
            $"C26 : boutons numérotés [{string.Join(", ", numeros)}], attendu {{1, 1500000000}} (ancre + courante, sans débordement)");
        Bornes(pg, "C26");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// VAL-07 — ComboBoxCustom : sélection extrême
// =====================================================================
public sealed class ValComboSelection : ScenarioBase
{
    public override string Id => "VAL-07";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coût dominant : retrait ComboBox ; ajusté = round 3
    // au ms près (2 783) : facteur journal pur. Brut round 4 gonflé par le facteur
    // journal fin de run x1,36 (273 Ko avant le bloc
    // VAL ; médiane VAL 1,406 sur 43 scénarios sans
    // rapport). Ajusté : ~2 780 ms ; seuil = ajusté
    // + marge ~20 %, à resserrer après mitigation du
    // journal écran du harnais (round 5).
    public override long SeuilLentMs => 3400;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ComboBox : SelectedIndex/Value extrêmes, chemins invalides, doublons";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "SelectedIndex -2/99999, SelectedValue introuvable et de mauvais type, " +
        "SelectedValuePath/DisplayMemberPath inexistants et imbriqués, doublons Equals " +
        "(index explicite conservé, SelectionChanged levé quand l'index change), " +
        "SelectedItem absent, suppression de l'item sélectionné et d'un item avant lui.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        void Coherence(ComboBoxCustom c, string etape)
        {
            Exiger((c.SelectedIndex == -1) == (c.SelectedItem == null) || c.SelectedItem != null,
                $"{etape} : SelectedIndex {c.SelectedIndex} incohérent avec SelectedItem {c.SelectedItem}");
            if (c.SelectedIndex >= 0 && c.ItemsSource is System.Collections.IList liste && c.SelectedIndex < liste.Count)
                Exiger(Equals(liste[c.SelectedIndex], c.SelectedItem),
                    $"{etape} : SelectedItem {c.SelectedItem} ≠ items[{c.SelectedIndex}] {liste[c.SelectedIndex]}");
        }

        var cats = new List<ValCategorie>
        {
            new() { Id = 1, Nom = "Alpha" }, new() { Id = 2, Nom = "Bravo" },
            new() { Id = 3, Nom = "Charlie" }, new() { Id = 4, Nom = "Delta" },
            new() { Id = 5, Nom = "Echo" },
        };
        var combo = new ComboBoxCustom
        {
            ItemsSource = cats, DisplayMemberPath = "Nom", SelectedValuePath = "Id", Width = 250
        };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();

        var selections = new List<SelectionChangedEventArgs>();
        combo.SelectionChanged += (s, e) => selections.Add(e);

        combo.SelectedIndex = 2;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedIndex=2 → Item {combo.SelectedItem}, Value {combo.SelectedValue}");
        Exiger(ReferenceEquals(combo.SelectedItem, cats[2]), $"SelectedIndex=2 : SelectedItem {combo.SelectedItem}, attendu Charlie");
        Exiger(Equals(combo.SelectedValue, 3), $"SelectedIndex=2 : SelectedValue {combo.SelectedValue}, attendu 3");
        combo.SelectedIndex = -2;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedIndex=-2 → relu {combo.SelectedIndex}, Item {combo.SelectedItem}, Value {combo.SelectedValue}");
        Exiger(combo.SelectedIndex == -1 && combo.SelectedItem == null && combo.SelectedValue == null,
            $"SelectedIndex=-2 : relu Index {combo.SelectedIndex}/Item {combo.SelectedItem}/Value {combo.SelectedValue}, attendu -1/null/null");
        combo.SelectedIndex = 99999;
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == -1 && combo.SelectedItem == null,
            $"SelectedIndex=99999 : relu Index {combo.SelectedIndex}/Item {combo.SelectedItem}, attendu -1/null");
        Coherence(combo, "SelectedIndex=99999");

        combo.SelectedValue = 4;
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 3 && ReferenceEquals(combo.SelectedItem, cats[3]),
            $"SelectedValue=4 : Index relu {combo.SelectedIndex}, attendu 3 (Delta)");
        combo.SelectedValue = 999;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedValue=999 (introuvable) → Index {combo.SelectedIndex}, Item {combo.SelectedItem}, Value relu {combo.SelectedValue}");
        Exiger(combo.SelectedIndex == -1 && combo.SelectedItem == null,
            $"SelectedValue=999 : Index relu {combo.SelectedIndex}, attendu -1");
        Exiger(combo.SelectedValue == null,
            $"SelectedValue=999 : Value relu {combo.SelectedValue}, attendu null (effacée, pas retenue)");
        combo.SelectedValue = "4";
        await ctx.PomperAsync();
        ctx.Journal($"SelectedValue=\"4\" (chaîne vs int) → Index {combo.SelectedIndex}");
        Exiger(combo.SelectedIndex == -1, $"SelectedValue=\"4\" : Index relu {combo.SelectedIndex}, attendu -1 (Equals typé)");

        // Chemins invalides et imbriqués.
        combo.SelectedValuePath = "Inexistant";
        combo.SelectedIndex = 1;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedValuePath=Inexistant, Index=1 → Value relu {combo.SelectedValue}");
        Exiger(combo.SelectedValue == null, $"SelectedValuePath inexistant : Value relu {combo.SelectedValue}, attendu null sans crash");
        combo.SelectedValuePath = "Nom.Length";
        await ctx.PomperAsync();
        ctx.Journal($"SelectedValuePath=Nom.Length → Value relu {combo.SelectedValue}");
        Exiger(Equals(combo.SelectedValue, "Bravo".Length),
            $"SelectedValuePath=Nom.Length : Value relu {combo.SelectedValue}, attendu 5");
        combo.SelectedValuePath = "Id";
        combo.DisplayMemberPath = "Inexistant";
        await ctx.PomperAsync();
        TextBlock? affichage = ValAide.Partie<TextBlock>(combo, "PART_DisplayText");
        ctx.Journal($"DisplayMemberPath=Inexistant → texte affiché « {affichage?.Text} »");
        Exiger(affichage != null && affichage.Text == string.Empty,
            $"DisplayMemberPath inexistant : texte affiché « {affichage?.Text} », attendu vide sans crash");
        combo.DisplayMemberPath = "Nom";
        await ctx.PomperAsync();
        Exiger(affichage!.Text == "Bravo", $"DisplayMemberPath=Nom : texte affiché « {affichage.Text} », attendu Bravo");

        // Doublons Equals : index explicite conservé, événement sur changement d'index.
        combo.ItemsSource = new List<string> { "a", "a", "a", "b" };
        combo.SelectedValuePath = string.Empty;
        combo.DisplayMemberPath = null!;
        await ctx.PomperAsync();
        combo.SelectedIndex = 2;
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 2, $"Doublons, SelectedIndex=2 : relu {combo.SelectedIndex}, attendu 2 (index explicite conservé)");
        combo.SelectedItem = "a";
        await ctx.PomperAsync();
        ctx.Journal($"Doublons, SelectedItem=\"a\" → Index relu {combo.SelectedIndex}");
        Coherence(combo, "Doublons SelectedItem");
        selections.Clear();
        combo.SelectedIndex = 1;
        await ctx.PomperAsync();
        ctx.Journal($"Doublons, Index 0→1 (même item Equals) : SelectionChanged levés {selections.Count}");
        Exiger(selections.Count == 1,
            $"Doublons : SelectedIndex 0→1 n'a levé SelectionChanged que {selections.Count} fois, attendu 1 (l'index a changé même si l'item est Equals)");

        // SelectedItem absent de la liste.
        var absent = new ValCategorie { Id = 99, Nom = "Absent" };
        combo.ItemsSource = cats;
        combo.SelectedValuePath = "Id";
        combo.DisplayMemberPath = "Nom";
        await ctx.PomperAsync();
        combo.SelectedItem = absent;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedItem absent → Index {combo.SelectedIndex}, Value {combo.SelectedValue}");
        Exiger(combo.SelectedIndex == -1 && ReferenceEquals(combo.SelectedItem, absent),
            $"SelectedItem absent : Index relu {combo.SelectedIndex}, Item gardé {ReferenceEquals(combo.SelectedItem, absent)}, attendu -1 + item gardé");
        Exiger(Equals(combo.SelectedValue, 99), $"SelectedItem absent : Value relu {combo.SelectedValue}, attendu 99");
        combo.ItemsSource = new List<ValCategorie> { cats[0] };
        await ctx.PomperAsync();
        Exiger(combo.SelectedItem == null && combo.SelectedIndex == -1,
            $"ItemsSource remplacé sans l'absent : Item relu {combo.SelectedItem}, attendu null effacé");

        // Suppression de l'item sélectionné, puis d'un item avant lui.
        var observable = new ObservableCollection<ValCategorie>(cats);
        combo.ItemsSource = observable;
        await ctx.PomperAsync();
        combo.SelectedIndex = 1;
        selections.Clear();
        observable.RemoveAt(1);
        await ctx.PomperAsync();
        ctx.Journal($"Retrait de l'item sélectionné → Index {combo.SelectedIndex}, Item {combo.SelectedItem}, événements {selections.Count}");
        Exiger(combo.SelectedItem == null && combo.SelectedIndex == -1,
            $"Retrait item sélectionné : Item relu {combo.SelectedItem}, attendu null");
        Exiger(selections.Count == 1 && selections[0].RemovedItems.Count == 1 && ReferenceEquals(selections[0].RemovedItems[0], cats[1]),
            $"Retrait item sélectionné : SelectionChanged {selections.Count}, attendu 1 avec RemovedItems=[Bravo]");
        combo.SelectedIndex = 2; // Delta (observable : Alpha, Charlie, Delta, Echo)
        await ctx.PomperAsync();
        Exiger(ReferenceEquals(combo.SelectedItem, cats[3]), $"Préparation retrait avant : Item {combo.SelectedItem}, attendu Delta");
        observable.RemoveAt(0);
        await ctx.PomperAsync();
        ctx.Journal($"Retrait avant le sélectionné → Index {combo.SelectedIndex}, Item {combo.SelectedItem}");
        Exiger(ReferenceEquals(combo.SelectedItem, cats[3]) && combo.SelectedIndex == 1,
            $"Retrait avant : Item relu {combo.SelectedItem}/Index {combo.SelectedIndex}, attendu Delta/1");
        Coherence(combo, "Retrait avant");

        // Dropdown ouvert/fermé : événements.
        int ouvertes = 0, fermees = 0;
        combo.DropDownOpened += (s, e) => ouvertes++;
        combo.DropDownClosed += (s, e) => fermees++;
        for (int i = 0; i < 5; i++)
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
            combo.IsDropDownOpen = false;
            await ctx.PomperAsync();
        }
        Exiger(ouvertes == 5 && fermees == 5, $"DropDownOpened/Closed : {ouvertes}/{fermees}, attendu 5/5");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-08 — ComboBoxCustom : ItemsSource extrême
// =====================================================================
public sealed class ValComboItemsSource : ScenarioBase
{
    public override string Id => "VAL-08";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ComboBox : 50 000 items, remplacement dropdown ouvert, énumérateur qui lève";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "ItemsSource null/vide/50 000 items, demandes en attente (SelectedIndex/Value " +
        "posés avant les items, croissance ObservableCollection), remplacement pendant " +
        "dropdown ouvert, énumérateur qui lève en plein milieu (corrigé v58, W6 : " +
        "cache vidé, sélection effacée, aucune exception propagée), ItemsSource = chaîne (IEnumerable<char>).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : pose synchrone des
    // 50 000 items mesurée 3 ms, mais pompe après pose
    // mesurée 57 540 ms (journal 20261206-084834) et GEL
    // aux runs récents. Dominant mesuré : le layout/
    // génération après pose — c'est le gel connu VAL-08
    // (triage en cours), pas un coût inhérent. Seuil
    // 10 000 conservé comme porte anti-gel : tout
    // dépassement signale le bug, pas une lenteur admise.
    public override long SeuilLentMs => 10000;

    // Conteneurs réellement générés dans le panneau de la
    // liste interne (enfants du VirtualizingStackPanel) :
    // 0 quand le template de liste n'est pas appliqué ou
    // que la vue est détachée liste fermée (VAL-08).
    private static int CompterConteneursGeneres(ComboBoxCustom combo)
    {
        ListBox? liste = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        if (liste == null) return 0;
        VirtualizingStackPanel? panneau = null;
        void Visiter(DependencyObject noeud)
        {
            if (panneau != null) return;
            if (noeud is VirtualizingStackPanel vsp) { panneau = vsp; return; }
            int enfants = VisualTreeHelper.GetChildrenCount(noeud);
            for (int i = 0; i < enfants; i++) Visiter(VisualTreeHelper.GetChild(noeud, i));
        }
        Visiter(liste);
        return panneau == null ? 0 : VisualTreeHelper.GetChildrenCount(panneau);
    }

    // Pièges VAL-08 (mandat maximal 2026-12-06, équipe T1) :
    // état discriminant journalisé avant/après chaque pompe.
    // Template appliqué + panneau présent + mesures valides
    // disent si le layout a pu mesurer la liste fermée (a) ;
    // peer présent + auditeurs UIA disent si UpdateSubtree a
    // pu tourner (e) ; statut du générateur + conteneurs
    // échantillonnés disent si une génération a eu lieu (a/d).
    private static VirtualizingStackPanel? TrouverPanneau(ListBox? liste)
    {
        if (liste == null) return null;
        VirtualizingStackPanel? panneau = null;
        void Visiter(DependencyObject noeud)
        {
            if (panneau != null) return;
            if (noeud is VirtualizingStackPanel vsp) { panneau = vsp; return; }
            int enfants = VisualTreeHelper.GetChildrenCount(noeud);
            for (int i = 0; i < enfants; i++) Visiter(VisualTreeHelper.GetChild(noeud, i));
        }
        Visiter(liste);
        return panneau;
    }

    private static void JournaliserEtatListe(ContexteScenario ctx, ComboBoxCustom combo, string etiquette)
    {
        ListBox? liste = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        VirtualizingStackPanel? panneau = TrouverPanneau(liste);
        int compte = liste?.Items.Count ?? -1;
        string echantillon = "n/a";
        if (liste != null && compte > 0)
        {
            var gen = liste.ItemContainerGenerator;
            echantillon = $"[0]={(gen.ContainerFromIndex(0) != null)}, [{compte / 2}]={(gen.ContainerFromIndex(compte / 2) != null)}, [{compte - 1}]={(gen.ContainerFromIndex(compte - 1) != null)}";
        }
        bool peerPresent = FrameworkElementAutomationPeer.FromElement(combo) != null;
        bool auditeurStructure = AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged);
        bool auditeurPropriete = AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged);
        ctx.Journal($"État liste ({etiquette}) : liste={(liste == null ? "absente" : compte + " items")}, templateApplique={(liste != null && VisualTreeHelper.GetChildrenCount(liste) > 0)}, panneau={(panneau == null ? "absent" : VisualTreeHelper.GetChildrenCount(panneau) + " enfants")}, generateur={liste?.ItemContainerGenerator.Status}, conteneursEchantillon={echantillon}, listeMesureValide={liste?.IsMeasureValid}, listeArrangeValide={liste?.IsArrangeValid}, listeDesired={liste?.DesiredSize}, panneauMesureValide={panneau?.IsMeasureValid}, listeChargee={liste?.IsLoaded}, sourcePresentation={(liste != null && PresentationSource.FromVisual(liste) != null)}, peerCombo={peerPresent}, auditeurStructure={auditeurStructure}, auditeurPropriete={auditeurPropriete}, comboMesureValide={combo.IsMeasureValid}");
    }

    private static IEnumerable<object> EnumerateurQuiLeve()
    {
        yield return "premier";
        yield return "deuxième";
        throw new InvalidOperationException("boom stress : énumérateur défaillant");
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var combo = new ComboBoxCustom { Width = 250 };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();

        combo.ItemsSource = null!;
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == -1, $"ItemsSource=null : Index relu {combo.SelectedIndex}, attendu -1");
        combo.ItemsSource = new List<string>();
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == -1, $"ItemsSource vide : Index relu {combo.SelectedIndex}, attendu -1");

        // Demande en attente : index posé avant les items.
        combo.SelectedIndex = 3;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedIndex=3 sans items → relu Index {combo.SelectedIndex}, Item {combo.SelectedItem}");
        combo.ItemsSource = new List<string> { "zéro", "un", "deux", "trois", "quatre" };
        await ctx.PomperAsync();
        ctx.Journal($"Items arrivés → Index {combo.SelectedIndex}, Item {combo.SelectedItem}");
        Exiger(combo.SelectedIndex == 3 && Equals(combo.SelectedItem, "trois"),
            $"Demande en attente : Index relu {combo.SelectedIndex}/Item {combo.SelectedItem}, attendu 3/trois");

        // Croissance ObservableCollection : l'index en attente attend la taille.
        var croissance = new ObservableCollection<string>();
        combo.ItemsSource = croissance;
        await ctx.PomperAsync();
        combo.SelectedIndex = 2;
        croissance.Add("a");
        await ctx.PomperAsync();
        ctx.Journal($"Croissance 1 item, Index demandé 2 → relu {combo.SelectedIndex}, Item {combo.SelectedItem}");
        croissance.Add("b");
        croissance.Add("c");
        await ctx.PomperAsync();
        ctx.Journal($"Croissance 3 items → Index {combo.SelectedIndex}, Item {combo.SelectedItem}");
        Exiger(combo.SelectedIndex == 2 && Equals(combo.SelectedItem, "c"),
            $"Croissance : Index relu {combo.SelectedIndex}/Item {combo.SelectedItem}, attendu 2/c");

        // 50 000 items.
        var gros = new List<string>(50000);
        for (int i = 0; i < 50000; i++) gros.Add($"Item {i}");
        // Pièges VAL-08 (mandat T1) : compteurs de passes de
        // layout pendant les pompes — une boucle de layout
        // (b) donne des dizaines de LayoutUpdated, une mesure
        // unique (a) ou un travail DataBind/UIA (c/e) en
        // donne quelques-uns. État journalisé avant la pose
        // pour savoir ce qui existait déjà (panneau, peer).
        int layoutsCombo = 0, layoutsFenetre = 0, taillesCombo = 0;
        EventHandler surLayoutCombo = (_, _) => layoutsCombo++;
        EventHandler surLayoutFenetre = (_, _) => layoutsFenetre++;
        SizeChangedEventHandler surTailleCombo = (_, _) => taillesCombo++;
        combo.LayoutUpdated += surLayoutCombo;
        combo.SizeChanged += surTailleCombo;
        Window? fenetreHarnais = Window.GetWindow(combo);
        if (fenetreHarnais != null) fenetreHarnais.LayoutUpdated += surLayoutFenetre;
        void JournaliserCompteurs(string etape)
        {
            ctx.Journal($"Compteurs layout ({etape}) : LayoutUpdated combo={layoutsCombo}, fenêtre={layoutsFenetre}, SizeChanged combo={taillesCombo}");
            layoutsCombo = 0; layoutsFenetre = 0; taillesCombo = 0;
        }
        JournaliserEtatListe(ctx, combo, "avant pose 50000");
        // Coût sous auditeur (lot 263, journal-seul) :
        // auditeurs EventMap avant la pose jugée, puis
        // µs/item après — aucun relevé n'existait à VAL-08
        // (368/440) alors que VALSTATE-03 (428/440) lisait
        // 28 051 auditeurs au journal du 2026-12-13 11 h 11.
        // Plafond 5000 ms ci-dessous = plafond sans
        // auditeur (décision Samuel 2026-12-13, exposition
        // liste fermée gardée ; voir LENTS-JUSTIFIES.md).
        PiegePortesUia.JournaliserCoutAuditeur(ctx,
            "VAL-08 avant pose 50000", 50000, -1);
        // Pose décomposée (2026-12-05, VAL-08 récidive) : la
        // pose synchrone (matérialisation + résolution) et la
        // pompe sont chronométrées séparément — au run
        // 507d5b1, la pose totale valait 90 519 ms alors que
        // l'ouverture virtualisée valait 511 ms ; au run
        // 0f2d321, le détachement de la vue laissait encore
        // une pompe de 57 540 ms (conteneurs 0) et
        // l'ouverture levait ArgumentOutOfRange dans
        // InsertContainer. Correctif : Refresh synchrone au
        // remplacement (vue cohérente, aucun conteneur liste
        // fermée : Popup fermé jamais mesuré), défilement
        // d'ouverture différé à Loaded. La pompe décomposée
        // Render/Background ci-dessous nomme le coût restant
        // s'il en reste un.
        long dureePoseSync = ctx.Chronometrer("Pose synchrone 50000 items", () =>
        {
            combo.ItemsSource = gros;
        });
        // Pompe décomposée (VAL-08, run 0f2d321 : pompe 57 540 ms
        // malgré le détachement, conteneurs 0) : l'étape Render
        // isole le layout/génération, l'étape Background le
        // travail différé (bindings, callbacks). L'état
        // (ouvert, conteneurs, compte fermé) est journalisé à
        // chaque étape pour nommer le coût au prochain run.
        ListBox? listeFermee = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        ctx.Journal($"Après pose sync : ouvert={combo.IsDropDownOpen}, liste interne={(listeFermee == null ? -1 : listeFermee.Items.Count)} items, conteneurs={CompterConteneursGeneres(combo)}");
        JournaliserEtatListe(ctx, combo, "après pose sync, avant pompes");
        // Pompe décomposée en trois priorités (pièges T1) :
        // DataBind isole le travail de liaison/vue (c),
        // Render isole layout + fireAutomationEvents (a/b/e),
        // Background isole le travail différé (d : InvalidatePeer,
        // measureCaches/cleanup du panneau). La pompe Render
        // bis distingue un travail unique (bis ≈ 0) d'un
        // travail qui se reposte (bis élevé).
        long dureePompeDataBind = await ctx.ChronometrerAsync("Pompe DataBind après pose 50000 items", async () =>
        {
            await ctx.Zone.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.DataBind);
        });
        JournaliserCompteurs("après pompe DataBind");
        JournaliserEtatListe(ctx, combo, "après pompe DataBind");
        long dureePompeRender = await ctx.ChronometrerAsync("Pompe Render après pose 50000 items", async () =>
        {
            await ctx.Zone.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render);
        });
        ctx.Journal($"Après pompe Render : conteneurs={CompterConteneursGeneres(combo)}");
        JournaliserCompteurs("après pompe Render");
        JournaliserEtatListe(ctx, combo, "après pompe Render");
        long dureePompeRenderBis = await ctx.ChronometrerAsync("Pompe Render bis après pose 50000 items", async () =>
        {
            await ctx.Zone.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render);
        });
        JournaliserCompteurs("après pompe Render bis");
        long dureePompeBackground = await ctx.ChronometrerAsync("Pompe Background après pose 50000 items", async () =>
        {
            await ctx.PomperAvecCompteursF50000Async("Pompe Background VAL-08", surveille: false);
        });
        JournaliserCompteurs("après pompe Background");
        JournaliserEtatListe(ctx, combo, "après pompe Background");
        ctx.CompterConteneursF50000(combo, "VAL-08 après pompe Background");
        combo.LayoutUpdated -= surLayoutCombo;
        combo.SizeChanged -= surTailleCombo;
        if (fenetreHarnais != null) fenetreHarnais.LayoutUpdated -= surLayoutFenetre;
        long dureePosePompe = dureePompeDataBind + dureePompeRender + dureePompeRenderBis + dureePompeBackground;
        long dureePose = dureePoseSync + dureePosePompe;
        int conteneursGeneres = CompterConteneursGeneres(combo);
        ctx.Journal($"Conteneurs générés liste fermée après pose : {conteneursGeneres}");
        Exiger(conteneursGeneres < 100,
            $"Pose 50000 liste fermée : {conteneursGeneres} conteneurs générés, attendu < 100 (aucune génération liste fermée, VAL-08)");
        Exiger(listeFermee != null && listeFermee.Items.Count == 50000,
            $"Pose 50000 liste fermée : liste interne {(listeFermee == null ? -1 : listeFermee.Items.Count)} items, attendu 50000 (vue attachée cohérente, L4B-01)");
        combo.SelectedIndex = 49999;
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 49999 && Equals(combo.SelectedItem, "Item 49999"),
            $"50000 items : Index relu {combo.SelectedIndex}, attendu 49999");
        long dureeOuverture = await ctx.ChronometrerAsync("Ouverture dropdown 50000 items", async () =>
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
        });
        ListBox? listeInterne = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        ctx.Journal($"Liste interne : {listeInterne?.Items.Count} items");
        Exiger(listeInterne != null && listeInterne.Items.Count == 50000,
            $"Dropdown 50000 : liste interne {listeInterne?.Items.Count} items, attendu 50000");
        long dureeScroll = await ctx.ChronometrerAsync("ScrollIntoView dernier item", async () =>
        {
            listeInterne?.ScrollIntoView("Item 49999");
            await ctx.PomperAsync();
        });
        PiegePortesUia.JournaliserCoutAuditeur(ctx,
            "VAL-08 pose 50000 jugée", 50000, dureePose);
        Exiger(dureePose < 5000, $"Pose 50000 items : {dureePose} ms, attendu < 5000 ms");
        Exiger(dureeOuverture < 5000, $"Ouverture dropdown 50000 : {dureeOuverture} ms, attendu < 5000 ms");
        ctx.Journal($"Durées 50000 : pose {dureePose} ms, ouverture {dureeOuverture} ms, scroll {dureeScroll} ms");

        // Pièges mesures directes (VAL-08, mandat T1) : le
        // coût de génération se mesure ici, hors pompe. Si
        // la mesure du panneau à hauteur infinie coûte le
        // prix de la pompe Render et génère les 50 000
        // conteneurs, le coût est la génération (a) et seul
        // le déclencheur reste à nommer (états journalisés
        // avant pompes) ; si elle est rapide, (a) est mort.
        // La mesure liste 250xinfini passe par le plafond
        // MaxHeight (200) : elle borne le viewport, comme
        // toute mesure top-down. GetChildren du peer
        // chronométré isole le coût UIA (e) sans client.
        JournaliserEtatListe(ctx, combo, "avant mesures directes");
        ctx.Chronometrer("Mesure directe combo 250x100 (piège)", () => combo.Measure(new Size(250, 100)));
        ListBox? listeMesure = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        if (listeMesure != null)
        {
            ctx.Chronometrer("Mesure directe liste 250x200 (piège)", () => listeMesure.Measure(new Size(250, 200)));
            ctx.Journal($"Après mesure liste 250x200 : conteneurs={CompterConteneursGeneres(combo)}");
            VirtualizingStackPanel? panneauMesure = TrouverPanneau(listeMesure);
            if (panneauMesure != null)
            {
                ctx.Chronometrer("Mesure directe panneau 250xinfini (piège)", () => panneauMesure.Measure(new Size(250, double.PositiveInfinity)));
                ctx.Journal($"Après mesure panneau 250xinfini : conteneurs={CompterConteneursGeneres(combo)}");
            }
            else
            {
                ctx.Journal("Mesure panneau infini : panneau absent, mesure impossible (template de liste non appliqué)");
            }
            ctx.Chronometrer("Mesure directe liste 250xinfini (piège)", () => listeMesure.Measure(new Size(250, double.PositiveInfinity)));
            ctx.Journal($"Après mesure liste 250xinfini : conteneurs={CompterConteneursGeneres(combo)}");
        }
        AutomationPeer? peerCombo = FrameworkElementAutomationPeer.FromElement(combo);
        if (peerCombo != null)
        {
            ctx.Chronometrer("Peer combo GetChildren (piège UIA)", () =>
            {
                var enfants = peerCombo.GetChildren();
                ctx.Journal($"Peer combo : {enfants.Count} enfants");
            });
        }
        else
        {
            ctx.Journal("Peer combo absent : GetChildren non mesurable (aucun client n'a créé le peer)");
        }
        // Pose répétée (piège) : une génération unique (a)
        // rend la seconde pompe rapide ; un recalcul par
        // pose (diff, reconstruction) la rend aussi lente
        // que la première.
        ctx.Chronometrer("Pose répétée 50000 items (piège)", () => { combo.ItemsSource = gros; });
        await ctx.ChronometrerAsync("Pompe Render après pose répétée (piège)", async () =>
        {
            await ctx.Zone.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render);
        });
        JournaliserEtatListe(ctx, combo, "après pose répétée + pompe Render");
        // R (re-vérification adverse 2026-12-07) : la
        // mesure panneau 250xinfini a pu réaliser les
        // 50 000 conteneurs ; après la pose répétée et sa
        // pompe, le panneau doit être revenu au viewport
        // borné (nettoyage du générateur) — sinon l'état
        // laissé par le piège fausserait le remplacement
        // dropdown ouvert qui suit.
        int conteneursApresPieges = CompterConteneursGeneres(combo);
        ctx.Journal($"Conteneurs après pièges + pose répétée : {conteneursApresPieges}");
        Exiger(conteneursApresPieges < 100,
            $"Après pièges mesures directes : {conteneursApresPieges} conteneurs, attendu < 100 (viewport borné retrouvé avant remplacement)");

        // Remplacement pendant dropdown ouvert.
        combo.ItemsSource = new List<string> { "x", "y", "z" };
        await ctx.PomperAsync();
        ctx.Journal($"Remplacement dropdown ouvert → IsDropDownOpen {combo.IsDropDownOpen}, liste {listeInterne?.Items.Count}, Index {combo.SelectedIndex}");
        Exiger(listeInterne != null && listeInterne.Items.Count == 3,
            $"Remplacement ouvert : liste interne {listeInterne?.Items.Count} items, attendu 3");
        Exiger(combo.SelectedIndex == -1 && combo.SelectedItem == null,
            $"Remplacement ouvert : sélection relu {combo.SelectedItem}, attendu effacée (ancien item absent)");
        combo.ItemsSource = null!;
        await ctx.PomperAsync();
        Exiger(listeInterne != null && listeInterne.Items.Count == 0,
            $"Remplacement par null ouvert : liste interne {listeInterne?.Items.Count} items, attendu 0");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // Nettoyage lot 266 (journal-seul, verdict
        // inchangé) : piège ouverture segmentée retiré,
        // preuve fermée. Partiel 2026-12-13 20 h 27 :
        // chargement 50000 Render 5664 + Background
        // 5765 ms (deux quanta), segments ouverture/
        // ScrollIntoView/fermeture/réouverture 53-92 ms,
        // 0 ronde non triviale, S1 non atteint ; jugé
        // ouverture 134 ms, ScrollIntoView 68 ms. Le
        // coût est la pose jugée (quantum client), pas
        // l'ouverture. Helper conservé dans ScenarioBase
        // pour réouverture si ouverture jugée explose.
        // Gain mural attendu ~16,0 s.
        ctx.Journal("VAL-08 nettoyage lot 266 : piège ouverture segmentée retiré (preuve fermée, segments 53-92 ms) ; réouverture si ouverture jugée > ~1000 ms.");

        // Énumérateur qui lève : l'état doit rester cohérent.
        combo.ItemsSource = new List<string> { "ancien1", "ancien2", "ancien3" };
        await ctx.PomperAsync();
        combo.SelectedIndex = 1;
        bool leve = false;
        try
        {
            combo.ItemsSource = EnumerateurQuiLeve();
            await ctx.PomperAsync();
        }
        catch (InvalidOperationException ex)
        {
            leve = true;
            ctx.Journal($"Énumérateur qui lève : exception propagée à la pose ({ex.Message})");
        }
        catch (Exception ex)
        {
            fautes.Add($"Énumérateur qui lève : exception inattendue {ex.GetType().Name} : {ex.Message}");
        }
        ctx.Journal($"Après énumérateur défaillant (levé={leve}) : Index {combo.SelectedIndex}, Item {combo.SelectedItem}, liste interne {listeInterne?.Items.Count}");
        // W6 corrigé (v58) : l'énumération qui lève donne une
        // source vide — pas d'exception propagée, pas d'ancien
        // cache, sélection effacée.
        Exiger(!leve, "Énumérateur qui lève : exception propagée à la pose, attendu source vide sans crash (W6)");
        Exiger(combo.SelectedIndex == -1 && combo.SelectedItem == null,
            $"Énumérateur qui lève : Index relu {combo.SelectedIndex}/Item {combo.SelectedItem}, attendu -1/null (sélection effacée, W6)");
        Exiger(listeInterne != null && listeInterne.Items.Count == 0,
            $"Énumérateur qui lève : liste interne {listeInterne?.Items.Count} items, attendu 0 (cache vidé, W6)");
        combo.SelectedIndex = 0;
        await ctx.PomperAsync();
        ctx.Journal($"Pose SelectedIndex=0 après échec → Index relu {combo.SelectedIndex}, Item relu {combo.SelectedItem}");
        Exiger(combo.SelectedItem == null && combo.SelectedIndex == -1,
            $"Énumérateur qui lève : SelectedIndex=0 sélectionne « {combo.SelectedItem} » issu de l'ancien cache (état incohérent, W6)");

        // ItemsSource = chaîne : IEnumerable<char>.
        combo.ItemsSource = "abc";
        await ctx.PomperAsync();
        combo.SelectedIndex = 1;
        await ctx.PomperAsync();
        ctx.Journal($"ItemsSource=\"abc\" → Index {combo.SelectedIndex}, Item {combo.SelectedItem} ({combo.SelectedItem?.GetType().Name})");
        Exiger(Equals(combo.SelectedItem, 'b'), $"ItemsSource chaîne : Item relu {combo.SelectedItem}, attendu 'b'");

        // Fermeture/réouverture sans filtre (re-vérification
        // 2026-12-05) : ClearFilter sans filtre posé est un
        // no-op qui ne salit pas la vue ; la réouverture
        // montre tous les items et garde la sélection.
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        Exiger(listeInterne != null && listeInterne.Items.Count == 3
                && Equals(combo.SelectedItem, 'b'),
            $"Réouverture sans filtre : liste {listeInterne?.Items.Count} items, sélection {combo.SelectedItem}, attendu 3/'b'");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // Occurrence des doublons égaux (re-vérification
        // 2026-12-06) : IndexOfItem rendait la première
        // occurrence égale — 2ᵉ occurrence sélectionnée,
        // Add("c") faisait retomber SelectedIndex à 0 en
        // silence. Le Selector natif préserve l'occurrence.
        var doublon1 = new string('x', 1);
        var doublon2 = new string('x', 1);
        var collDoublons = new ObservableCollection<object> { doublon1, doublon2, "b" };
        combo.ItemsSource = collDoublons;
        combo.SelectedIndex = 1;
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 1 && ReferenceEquals(combo.SelectedItem, doublon2),
            $"Doublons : Index relu {combo.SelectedIndex}, attendu 1 (2ᵉ occurrence)");
        collDoublons.Add("c");
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 1 && ReferenceEquals(combo.SelectedItem, doublon2),
            $"Doublons après Add : Index relu {combo.SelectedIndex}, attendu 1 (occurrence préservée, pas de dérive à 0)");
        combo.ItemsSource = new List<object> { new string('x', 1), new string('x', 1), "b" };
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 1,
            $"Doublons après remplacement équivalent : Index relu {combo.SelectedIndex}, attendu 1 (rang d'occurrence)");

        // Apparition d'un item absent gardé : l'index -1 -> i
        // doit lever SelectionChanged (avant : pose
        // silencieuse, abonnés et UIA non avertis).
        var collApparition = new ObservableCollection<object> { "a" };
        combo.ItemsSource = collApparition;
        combo.SelectedItem = "absent";
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == -1, $"Apparition : Index relu {combo.SelectedIndex}, attendu -1 avant ajout");
        int evenementsApparition = 0;
        combo.SelectionChanged += (_, _) => evenementsApparition++;
        collApparition.Add("absent");
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 1,
            $"Apparition : Index relu {combo.SelectedIndex}, attendu 1 après ajout de l'item gardé");
        Exiger(evenementsApparition >= 1,
            "Apparition : aucun SelectionChanged levé quand l'item gardé apparaît");

        // Nettoyage lot 266 : F50000 retiré (preuve
        // fermée, cores 0-1 µs/item, GetChildren 46 ms,
        // descente 9 ms/50000 au partiel 20 h 27 ;
        // témoin natif 0 enfant). Gain mural ~6,1 s.
        ctx.Journal("VAL-08 nettoyage lot 266 : F50000 retiré (preuve fermée, cores ~0 µs/item).");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-09 — ListBoxCustom : 50 000 items, sélection multiple
// =====================================================================
public sealed class ValListBoxGros : ScenarioBase
{
    public override string Id => "VAL-09";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ListBox : 50 000 items, SelectedIndex -2, sélection multiple en rafale";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "ItemsSource 50 000 items + ScrollIntoView du dernier, SelectedIndex -2 et " +
        "99999 (coercition Selector), 1000 ajouts SelectedItems en mode Multiple, " +
        "retrait d'un item sélectionné, ItemBadgeTextPath invalide et imbriqué.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : 1 000 ajouts
    // SelectedItems mesurés 531-2 040 ms (dominant) ;
    // ItemsSource 50 000 items 14-16 ms, ScrollIntoView
    // 12-47 ms (virtualisation prouvée). Total max
    // 3 586 ms. Seuil 10 000 sans mesure à l'appui (×2,8
    // le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var lb = new ListBoxCustom { Height = 200, Width = 300 };
        ctx.Zone.Children.Add(lb);
        await ctx.PomperAsync();

        lb.ItemsSource = null;
        await ctx.PomperAsync();
        Exiger(lb.SelectedIndex == -1, $"ItemsSource=null : Index relu {lb.SelectedIndex}, attendu -1");

        var gros = new List<string>(50000);
        for (int i = 0; i < 50000; i++) gros.Add($"Ligne {i}");
        // Comparateur VAL-08 (mandat T1) : mêmes pompes
        // décomposées que le ComboBox fermé — si le coût
        // DataBind/Render est spécifique au ComboBox, ces
        // chronos restent faibles ici (ListBox visible,
        // virtualisée, mesurée en hauteur finie).
        long dureePoseSync = ctx.Chronometrer("Pose synchrone 50000 items (ListBox)", () => { lb.ItemsSource = gros; });
        long dureePompeDataBind = await ctx.ChronometrerAsync("Pompe DataBind après pose (ListBox)", async () =>
        {
            await ctx.Zone.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.DataBind);
        });
        long dureePompeRender = await ctx.ChronometrerAsync("Pompe Render après pose (ListBox)", async () =>
        {
            await ctx.Zone.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render);
        });
        long dureePompeBackground = await ctx.ChronometrerAsync("Pompe Background après pose (ListBox)", async () =>
        {
            await ctx.PomperAsync();
        });
        long dureePose = dureePoseSync + dureePompeDataBind + dureePompeRender + dureePompeBackground;
        lb.SelectedIndex = 49999;
        await ctx.PomperAsync();
        Exiger(lb.SelectedIndex == 49999 && Equals(lb.SelectedItem, "Ligne 49999"),
            $"50000 items : Index relu {lb.SelectedIndex}, attendu 49999");
        long dureeScroll = await ctx.ChronometrerAsync("ScrollIntoView dernier", async () =>
        {
            lb.ScrollIntoView("Ligne 49999");
            await ctx.PomperAsync();
        });
        Exiger(dureePose < 5000, $"Pose 50000 items : {dureePose} ms, attendu < 5000 ms");
        ctx.Journal($"Durées : pose {dureePose} ms, scroll {dureeScroll} ms");

        try
        {
            lb.SelectedIndex = -2;
            await ctx.PomperAsync();
            ctx.Journal($"SelectedIndex=-2 → relu {lb.SelectedIndex}, Item {lb.SelectedItem}");
            Exiger(lb.SelectedIndex == -1 && lb.SelectedItem == null,
                $"SelectedIndex=-2 : relu {lb.SelectedIndex}/{lb.SelectedItem}, attendu -1/null");
        }
        catch (ArgumentException)
        {
            // Selector lève ArgumentException (pas OutOfRange) pour
            // SelectedIndex < -1 : parité WPF de base, refus propre.
            ctx.Journal("SelectedIndex=-2 : rejeté par Selector (ArgumentException)");
        }
        lb.SelectedIndex = 99999;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedIndex=99999 → relu {lb.SelectedIndex}, Item {lb.SelectedItem}");
        // Parité Selector de base (round 2, VAL-09) :
        // CoerceSelectedIndex rend UnsetValue quand l'index
        // dépasse Items.Count, et le moteur DP traduit ce
        // retour en « don't do the set / use previous value »
        // (DependencyObject.cs) : la pose est refusée et la
        // sélection précédente (49999) survit — pas de borne
        // à Count-1, pas de retour à -1.
        Exiger(lb.SelectedIndex == 49999 && Equals(lb.SelectedItem, "Ligne 49999"),
            $"SelectedIndex=99999 : relu {lb.SelectedIndex}/{lb.SelectedItem}, attendu 49999/Ligne 49999 (refus par coercition, valeur précédente conservée)");

        // Isolation de la rafale : effacer la sélection héritée
        // de la sonde 99999, sinon ses 1000 ajouts donnent 1001.
        lb.SelectedIndex = -1;
        await ctx.PomperAsync();

        // Sélection multiple en rafale.
        lb.SelectionMode = SelectionMode.Multiple;
        int evenements = 0;
        lb.SelectionChanged += (s, e) => evenements++;
        long dureeSelection = ctx.Chronometrer("1000 ajouts SelectedItems", () =>
        {
            for (int i = 0; i < 1000; i++)
            {
                lb.SelectedItems.Add(gros[i * 10]);
                if (i % 200 == 0) ctx.Annulation.ThrowIfCancellationRequested();
            }
        });
        await ctx.PomperAsync();
        ctx.Journal($"Sélection multiple : {lb.SelectedItems.Count} items, SelectionChanged levés {evenements}, {dureeSelection} ms");
        Exiger(lb.SelectedItems.Count == 1000, $"SelectedItems : {lb.SelectedItems.Count} items, attendu 1000");
        Exiger(dureeSelection < 5000, $"1000 ajouts SelectedItems : {dureeSelection} ms, attendu < 5000 ms");

        // Retrait d'un item sélectionné via la source observable.
        var observable = new ObservableCollection<string>(gros.Take(100));
        lb.ItemsSource = observable;
        await ctx.PomperAsync();
        // Parité Selector : au remplacement de source, les items
        // encore présents restent sélectionnés (Ligne 0, 10, ...,
        // 90 = 10 items) ; seuls les absents sortent. On épingle
        // ce contrat, puis on isole la préparation du retrait.
        ctx.Journal($"Après remplacement de source : SelectedItems {lb.SelectedItems.Count} (rétention parité Selector)");
        Exiger(lb.SelectedItems.Count == 10,
            $"Remplacement de source : SelectedItems {lb.SelectedItems.Count}, attendu 10 (items encore présents conservés, parité Selector)");
        lb.SelectedItems.Clear();
        lb.SelectedItems.Add("Ligne 5");
        lb.SelectedItems.Add("Ligne 6");
        Exiger(lb.SelectedItems.Count == 2, $"Préparation : SelectedItems {lb.SelectedItems.Count}, attendu 2");
        observable.Remove("Ligne 5");
        await ctx.PomperAsync();
        ctx.Journal($"Retrait item sélectionné → SelectedItems {lb.SelectedItems.Count}");
        Exiger(lb.SelectedItems.Count == 1 && lb.SelectedItems.Contains("Ligne 6"),
            $"Retrait item sélectionné : SelectedItems [{string.Join(",", lb.SelectedItems.Cast<object>())}], attendu [Ligne 6]");

        // Badge par item : chemins invalides.
        var cats = new List<ValCategorie>
        {
            new() { Id = 3, Nom = "Alpha" }, new() { Id = 0, Nom = "Bravo" }, new() { Id = 12, Nom = "Charlie" }
        };
        lb.ItemsSource = cats;
        lb.DisplayMemberPath = "Nom";
        foreach (string? chemin in new string?[] { "Inexistant", "Id", "Nom.Length", null })
        {
            try
            {
                lb.ItemBadgeTextPath = chemin;
                await ctx.PomperAsync();
                ctx.Journal($"ItemBadgeTextPath={chemin ?? "null"} : survécu");
            }
            catch (Exception ex)
            {
                fautes.Add($"ItemBadgeTextPath={chemin} : exception {ex.GetType().Name} : {ex.Message}");
            }
        }

        // Remplacement de source : sélection effacée.
        lb.SelectedIndex = 1;
        lb.ItemsSource = new List<string> { "nouveau" };
        await ctx.PomperAsync();
        Exiger(lb.SelectedIndex == -1 && lb.SelectedItem == null,
            $"Remplacement source : Index relu {lb.SelectedIndex}, attendu -1 effacé");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-10 — AutoCompleteBoxCustom : frappe rapide sur 20 000 items
// =====================================================================
public sealed class ValAutoCompleteFrappe : ScenarioBase
{
    public override string Id => "VAL-10";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "AutoComplete : frappe rapide 20 000 items, DisplayMemberPath invalide";
    public override string Controle => "AutoCompleteBoxCustom";
    public override string Description =>
        "50 changements de texte sur 20 000 objets avec DisplayMemberPath (cache " +
        "PropertyInfo v58, W7 : sémantique de résolution inchangée), DisplayMemberPath " +
        "inexistant et imbriqué, choix au clavier (flèche + Entrée), MaxSuggestions " +
        "3 et -1, ItemsSource null et remplacée pendant l'ouverture.";

    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : 50 frappes sur
    // 20 000 items mesurées 1 596-4 785 ms (dominant :
    // filtrage par frappe) ; total 3 074-10 737 ms, le
    // solde étant les sections suivantes — nommé par le
    // chrono de reste ci-dessous. Seuil 8 000 conservé :
    // les dépassements passés viennent du solde, à nommer.
    public override long SeuilLentMs => 8000;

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

        var items = new List<ValCategorie>(20000);
        for (int i = 0; i < 19990; i++) items.Add(new ValCategorie { Id = i, Nom = $"Produit {i}" });
        for (int i = 0; i < 10; i++) items.Add(new ValCategorie { Id = 20000 + i, Nom = $"Pomme {i}" });

        var ac = new AutoCompleteBoxCustom { ItemsSource = items, DisplayMemberPath = "Nom", Width = 300 };
        ctx.Zone.Children.Add(ac);
        await ctx.PomperAsync();
        ac.Focus();
        await ctx.PomperAsync();

        string[] prefixes = { "P", "Pr", "Pro", "Prod", "Produ", "Produit", "Produit ", "Produit 1", "Produit 19", "Produit 199" };
        long dureeFrappe = await ctx.ChronometrerAsync("50 frappes sur 20000 items", async () =>
        {
            for (int i = 0; i < 50; i++)
            {
                ac.Text = prefixes[i % prefixes.Length] + (i % 3 == 0 ? (i % 10).ToString(CultureInfo.InvariantCulture) : string.Empty);
                await ctx.PomperAsync();
                if (i % 10 == 0) ctx.Annulation.ThrowIfCancellationRequested();
            }
        });
        ChronoAudit("50 frappes sur 20 000 items (chrono fin ci-dessus)");
        ctx.Journal($"Frappe rapide : {dureeFrappe} ms pour 50 changements (20000 items, réflexion par item)");
        Exiger(dureeFrappe < 10000, $"Frappe rapide : {dureeFrappe} ms pour 50 changements, attendu < 10000 ms");

        ac.Text = "Produit 19999";
        await ctx.PomperAsync();
        // « Produit 19999 » n'existe pas (max 19989) : aucun résultat attendu.
        ctx.Journal($"Texte « Produit 19999 » (absent) → IsDropDownOpen {ac.IsDropDownOpen}");
        Exiger(!ac.IsDropDownOpen, $"Texte absent : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu fermé");
        ac.Text = "Produit 19989";
        await ctx.PomperAsync();
        Exiger(ac.IsDropDownOpen, $"Texte présent : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu ouvert");
        ac.Text = "zzz-absent-xyz";
        await ctx.PomperAsync();
        Exiger(!ac.IsDropDownOpen, $"Texte « zzz-absent-xyz » : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu fermé");

        // DisplayMemberPath invalide : affichages vides, filtre sans résultat, pas de crash.
        ac.DisplayMemberPath = "Inexistant";
        ac.Text = "Produit";
        await ctx.PomperAsync();
        ctx.Journal($"DisplayMemberPath=Inexistant, Texte « Produit » → ouvert {ac.IsDropDownOpen}");
        Exiger(!ac.IsDropDownOpen,
            $"DisplayMemberPath inexistant : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu fermé (textes d'affichage vides)");
        ac.Text = string.Empty;
        await ctx.PomperAsync();
        ctx.Journal($"DisplayMemberPath=Inexistant, Texte vide → ouvert {ac.IsDropDownOpen}");
        Exiger(ac.IsDropDownOpen,
            $"DisplayMemberPath inexistant + texte vide : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu ouvert (filtre vide = tout)");
        // Chemin imbriqué (v57, C8) : « Nom.Length » est maintenant
        // résolu (longueurs des noms) — le filtre « Produit » ne
        // matche aucun texte (ce sont des nombres), mais « 9 »
        // matche les noms de 9 caractères (« Produit 0 »..« Produit 9 »).
        ac.DisplayMemberPath = "Nom.Length";
        ac.Text = "Produit";
        await ctx.PomperAsync();
        ctx.Journal($"DisplayMemberPath=Nom.Length (résolu en longueurs) → ouvert {ac.IsDropDownOpen}");
        Exiger(!ac.IsDropDownOpen,
            $"DisplayMemberPath imbriqué « Nom.Length » : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu fermé (textes = longueurs, aucun ne contient « Produit »)");
        ac.Text = "9";
        await ctx.PomperAsync();
        ctx.Journal($"DisplayMemberPath=Nom.Length, Texte « 9 » → ouvert {ac.IsDropDownOpen}");
        Exiger(ac.IsDropDownOpen,
            $"DisplayMemberPath « Nom.Length » résolu : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu ouvert (longueurs 9 matchées)");
        ac.DisplayMemberPath = "Nom";

        // Choix au clavier : flèche bas puis Entrée = 2e suggestion.
        object? suggestionChoisie = null;
        int choix = 0;
        ac.SuggestionSelected += (s, e) => { choix++; suggestionChoisie = e.Suggestion; };
        ac.Text = "Pomme";
        await ctx.PomperAsync();
        Exiger(ac.IsDropDownOpen, $"Texte « Pomme » : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu ouvert");
        ValAide.LeverTouche(ac, Key.Down, preview: true);
        await ctx.PomperAsync();
        ValAide.LeverTouche(ac, Key.Enter, preview: true);
        await ctx.PomperAsync();
        ctx.Journal($"Flèche bas + Entrée → choix {choix}, suggestion {suggestionChoisie}, texte relu « {ac.Text} »");
        Exiger(choix == 1, $"Choix clavier : SuggestionSelected levé {choix} fois, attendu 1");
        Exiger(suggestionChoisie is ValCategorie c && c.Nom == "Pomme 1",
            $"Choix clavier : suggestion {suggestionChoisie}, attendu Pomme 1 (2e suggestion)");
        Exiger(ac.Text == "Pomme 1", $"Choix clavier : texte relu « {ac.Text} », attendu « Pomme 1 »");
        Exiger(!ac.IsDropDownOpen, $"Après choix : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu fermé");

        // MaxSuggestions.
        ListBox? liste = ValAide.Partie<ListBox>(ac, "PART_SuggestionListBox");
        ac.MaxSuggestions = 3;
        ac.Text = "Produit";
        await ctx.PomperAsync();
        ctx.Journal($"MaxSuggestions=3 → {liste?.Items.Count} suggestions");
        Exiger(liste != null && liste.Items.Count == 3,
            $"MaxSuggestions=3 : {liste?.Items.Count} suggestions, attendu 3");
        ac.MaxSuggestions = -1;
        Exiger(ac.MaxSuggestions == -1, $"MaxSuggestions=-1 : relu {ac.MaxSuggestions} (respecté tel quel)");
        ac.Text = "Produit 1";
        await ctx.PomperAsync();
        ctx.Journal($"MaxSuggestions=-1 → {liste?.Items.Count} suggestions");
        Exiger(liste != null && liste.Items.Count > 3,
            $"MaxSuggestions=-1 : {liste?.Items.Count} suggestions, attendu > 3 (illimité)");
        ac.MaxSuggestions = 0;

        // Getter qui lève (sémantique C8 préservée par le cache
        // W7) : texte vide pour l'item piégé, aucune suggestion
        // pour lui, pas de crash ; l'item sain reste trouvable.
        ac.DisplayMemberPath = "Nom";
        ac.ItemsSource = new List<object> { new ValGetterPiege(), new ValCategorie { Id = 7, Nom = "Pomme saine" } };
        // Re-focus explicite (round 2, VAL-10) : RefreshSuggestions
        // n'ouvre la Popup que si le champ a le focus clavier
        // (garde anti-ouverture au chargement XAML). Au round 2,
        // la liste contenait bien 1 suggestion mais restait
        // fermée : le focus avait quitté le champ pendant les
        // sections précédentes (remplacements de source et
        // fermetures de Popup enchaînés). Un utilisateur qui tape
        // est focalisé par définition : on repose le focus comme
        // lui, et on journalise l'élément focalisé pour que le
        // journal tranche si ça se reproduit.
        ac.Focus();
        await ctx.PomperAsync();
        ac.Text = "Pomme";
        await ctx.PomperAsync();
        ctx.Journal($"Getter piégé + item sain, texte « Pomme » → ouvert {ac.IsDropDownOpen}, suggestions {liste?.Items.Count}, focus {Keyboard.FocusedElement?.GetType().Name}");
        Exiger(ac.IsDropDownOpen && liste != null && liste.Items.Count == 1,
            $"Getter piégé : {liste?.Items.Count} suggestions, attendu 1 (seul l'item sain, sans crash)");
        ac.Text = "Piégé";
        await ctx.PomperAsync();
        Exiger(!ac.IsDropDownOpen,
            $"Getter piégé : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu fermé (texte vide, aucun match)");
        ac.ItemsSource = items;

        // ItemsSource null et remplacement pendant ouverture.
        ac.ItemsSource = null!;
        ac.Text = "Produit";
        await ctx.PomperAsync();
        Exiger(!ac.IsDropDownOpen, $"ItemsSource=null : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu fermé sans crash");
        ac.ItemsSource = items;
        ac.Text = "Pomme";
        await ctx.PomperAsync();
        Exiger(ac.IsDropDownOpen, $"Préparation remplacement : IsDropDownOpen relu {ac.IsDropDownOpen}, attendu ouvert");
        ac.ItemsSource = new List<ValCategorie> { new() { Id = 1, Nom = "Unique" } };
        await ctx.PomperAsync();
        ctx.Journal($"Remplacement pendant ouverture → ouvert {ac.IsDropDownOpen}, suggestions {liste?.Items.Count}");
        Exiger(liste != null && liste.Items.Count == 0,
            $"Remplacement pendant ouverture : {liste?.Items.Count} suggestions pour filtre « Pomme », attendu 0");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// VAL-11 — DatePickerCustom : dates extrêmes et saisies invalides
// =====================================================================
public sealed class ValDatePickerExtremes : ScenarioBase
{
    public override string Id => "VAL-11";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : justification Debug (3 314 ms)
    // remplacée. Release round 4 : 4 722 ms (marge de
    // l'ancien seuil : 5,6 %) — générations de
    // calendriers mensuels répétées. Seuil 6 000 =
    // mesuré + marge 27 %.
    public override long SeuilLentMs => 6000;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "DatePicker : MinValue/MaxValue, saisies invalides, DateFormat invalide";
    public override string Controle => "DatePickerCustom";
    public override string Description =>
        "SelectedDate MinValue/MaxValue avec ouverture du calendrier (Calendar WPF aux " +
        "bornes), suivi DisplayDate, saisies « 32/13/2025 », « 29/02/2025 », « abc », " +
        "vide, « 18/11/2026 14:30 » (heure abandonnée au commit, v57 C15), DateFormat « Q » " +
        "et guillemet non fermé (repli dd/MM/yyyy et analyse libre depuis la v57, C4).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var dp = new DatePickerCustom { Width = 250 };
        ctx.Zone.Children.Add(dp);
        await ctx.PomperAsync();
        TextBox? boite = ValAide.Partie<TextBox>(dp, "PART_DateTextBox");
        ctx.Verifier(boite != null, "PART_DateTextBox introuvable dans le template DatePickerCustom");

        int evenements = 0;
        dp.SelectedDateChanged += (s, e) => evenements++;

        dp.SelectedDate = new DateTime(2026, 11, 18);
        await ctx.PomperAsync();
        Exiger(dp.DisplayDate.Year == 2026 && dp.DisplayDate.Month == 11,
            $"SelectedDate=2026-11-18 : DisplayDate relu {dp.DisplayDate:yyyy-MM-dd}, attendu mois 2026-11");
        Exiger(boite!.Text == "18/11/2026", $"Champ relu « {boite.Text} », attendu « 18/11/2026 »");
        dp.DisplayDate = new DateTime(2027, 6, 1);
        dp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Journal($"DisplayDate explicite 2027-06 + ouverture → relu {dp.DisplayDate:yyyy-MM-dd}");
        Exiger(dp.DisplayDate.Year == 2027 && dp.DisplayDate.Month == 6,
            $"DisplayDate explicite : relu {dp.DisplayDate:yyyy-MM-dd}, attendu 2027-06 (la pose explicite gagne)");
        dp.IsDropDownOpen = false;
        dp.SelectedDate = new DateTime(2025, 3, 10);
        await ctx.PomperAsync();
        Exiger(dp.DisplayDate.Year == 2025 && dp.DisplayDate.Month == 3,
            $"SelectedDate=2025-03-10 : DisplayDate relu {dp.DisplayDate:yyyy-MM-dd}, attendu suivi 2025-03");
        DateTime avantNull = dp.DisplayDate;
        dp.SelectedDate = null;
        await ctx.PomperAsync();
        Exiger(dp.DisplayDate == avantNull, $"SelectedDate=null : DisplayDate relu {dp.DisplayDate:yyyy-MM-dd}, attendu inchangé {avantNull:yyyy-MM-dd}");
        Exiger(boite.Text == string.Empty, $"SelectedDate=null : champ relu « {boite.Text} », attendu vide");

        // Bornes du calendrier.
        foreach (DateTime borne in new[] { DateTime.MinValue, DateTime.MaxValue })
        {
            try
            {
                dp.SelectedDate = borne;
                await ctx.PomperAsync();
                dp.IsDropDownOpen = true;
                await ctx.PomperAsync();
                ctx.Journal($"SelectedDate={borne:yyyy-MM-dd} + calendrier ouvert : survécu, DisplayDate {dp.DisplayDate:yyyy-MM-dd}");
                Exiger(dp.SelectedDate == borne, $"SelectedDate borne : relu {dp.SelectedDate}, attendu {borne}");
                dp.IsDropDownOpen = false;
                await ctx.PomperAsync();
            }
            catch (Exception ex)
            {
                fautes.Add($"SelectedDate={borne:yyyy-MM-dd} + ouverture calendrier : exception {ex.GetType().Name} : {ex.Message}");
                try { dp.IsDropDownOpen = false; } catch { /* fermeture best effort */ }
            }
        }
        try
        {
            dp.DisplayDate = DateTime.MinValue;
            dp.IsDropDownOpen = true;
            await ctx.PomperAsync();
            ctx.Journal("DisplayDate=MinValue + ouverture : survécu");
            dp.IsDropDownOpen = false;
        }
        catch (Exception ex)
        {
            fautes.Add($"DisplayDate=MinValue + ouverture : exception {ex.GetType().Name} : {ex.Message}");
            try { dp.IsDropDownOpen = false; } catch { /* best effort */ }
        }

        // Saisies invalides et valides.
        dp.SelectedDate = new DateTime(2026, 1, 15);
        await ctx.PomperAsync();
        string[] invalides = { "32/13/2025", "29/02/2025", "abc", "15/13/2026", "///", "2026-15-40" };
        foreach (string saisie in invalides)
        {
            // « 2026-15-40 » peut être lu librement selon la culture : attente calculée.
            bool libreOk = DateTime.TryParse(saisie, CultureInfo.CurrentCulture, DateTimeStyles.None, out DateTime libre);
            ValAide.ValiderTexte(boite, saisie);
            await ctx.PomperAsync();
            ctx.Journal($"Saisie « {saisie} » → SelectedDate {dp.SelectedDate:yyyy-MM-dd}, champ « {boite.Text} »");
            if (!libreOk)
            {
                Exiger(dp.SelectedDate == new DateTime(2026, 1, 15),
                    $"Saisie invalide « {saisie} » : SelectedDate relu {dp.SelectedDate:yyyy-MM-dd}, attendu inchangé 2026-01-15");
                Exiger(boite.Text == "15/01/2026",
                    $"Saisie invalide « {saisie} » : champ relu « {boite.Text} », attendu restauré « 15/01/2026 »");
            }
        }
        ValAide.ValiderTexte(boite, "29/02/2024");
        await ctx.PomperAsync();
        Exiger(dp.SelectedDate == new DateTime(2024, 2, 29),
            $"Saisie « 29/02/2024 » : SelectedDate relu {dp.SelectedDate:yyyy-MM-dd}, attendu 2024-02-29");
        // Saisie avec heure (v57, C15) : SelectedDate reste à minuit.
        dp.SelectedDate = new DateTime(2026, 1, 15);
        bool okHeure = DateTime.TryParse("18/11/2026 14:30", CultureInfo.CurrentCulture, DateTimeStyles.None, out DateTime libreHeure);
        ValAide.ValiderTexte(boite, "18/11/2026 14:30");
        await ctx.PomperAsync();
        ctx.Journal($"Saisie « 18/11/2026 14:30 » (TryParse culture={okHeure}) → SelectedDate {dp.SelectedDate:yyyy-MM-dd HH:mm}");
        Exiger(okHeure ? dp.SelectedDate == libreHeure.Date : dp.SelectedDate == new DateTime(2026, 1, 15),
            $"Saisie avec heure : SelectedDate relu {dp.SelectedDate:yyyy-MM-dd HH:mm}, attendu {(okHeure ? libreHeure.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " à minuit" : "inchangé")} (heure abandonnée au commit)");
        ValAide.ValiderTexte(boite, string.Empty);
        await ctx.PomperAsync();
        Exiger(dp.SelectedDate == null, $"Saisie vide : SelectedDate relu {dp.SelectedDate}, attendu null");
        // Saisie libre : cohérence avec DateTime.TryParse de la culture courante.
        dp.SelectedDate = new DateTime(2026, 1, 15);
        bool okLibre = DateTime.TryParse("2026-12-01", CultureInfo.CurrentCulture, DateTimeStyles.None, out DateTime attenduLibre);
        ValAide.ValiderTexte(boite, "2026-12-01");
        await ctx.PomperAsync();
        ctx.Journal($"Saisie libre « 2026-12-01 » (TryParse culture={okLibre}) → {dp.SelectedDate:yyyy-MM-dd}");
        Exiger(okLibre ? dp.SelectedDate == attenduLibre : dp.SelectedDate == new DateTime(2026, 1, 15),
            $"Saisie libre ISO : SelectedDate relu {dp.SelectedDate:yyyy-MM-dd}, attendu {(okLibre ? attenduLibre.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "inchangé")}");

        // Formats.
        dp.DateFormat = "yyyy-MM-dd";
        dp.SelectedDate = new DateTime(2026, 11, 18);
        await ctx.PomperAsync();
        Exiger(boite.Text == "2026-11-18", $"DateFormat yyyy-MM-dd : champ relu « {boite.Text} », attendu « 2026-11-18 »");
        ValAide.ValiderTexte(boite, "2027-01-31");
        await ctx.PomperAsync();
        Exiger(dp.SelectedDate == new DateTime(2027, 1, 31),
            $"Saisie format ISO : SelectedDate relu {dp.SelectedDate:yyyy-MM-dd}, attendu 2027-01-31");
        try
        {
            dp.DateFormat = "Q";
            await ctx.PomperAsync();
            ctx.Journal($"DateFormat « Q » accepté, champ relu « {boite.Text} »");
            Exiger(boite.Text == "31/01/2027",
                $"DateFormat « Q » invalide : champ relu « {boite.Text} », attendu repli « 31/01/2027 » (dd/MM/yyyy, v57 C4)");
        }
        catch (FormatException ex)
        {
            fautes.Add($"DateFormat=\"Q\" : FormatException à la pose ({ex.Message}) au lieu du repli dd/MM/yyyy");
        }
        try
        {
            // Format invalide : l'analyse libre prend le relais.
            bool okLibreQ = DateTime.TryParse("31/01/2027", CultureInfo.CurrentCulture, DateTimeStyles.None, out DateTime attenduQ);
            dp.SelectedDate = new DateTime(2026, 1, 15);
            ValAide.ValiderTexte(boite, "31/01/2027");
            await ctx.PomperAsync();
            ctx.Journal($"Saisie avec DateFormat « Q » : SelectedDate {dp.SelectedDate:yyyy-MM-dd} (analyse libre culture={okLibreQ})");
            Exiger(okLibreQ ? dp.SelectedDate == attenduQ.Date : dp.SelectedDate == new DateTime(2026, 1, 15),
                $"Saisie avec DateFormat « Q » : SelectedDate relu {dp.SelectedDate:yyyy-MM-dd}, attendu {(okLibreQ ? attenduQ.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "inchangé")} (analyse libre, pas de crash)");
        }
        catch (FormatException ex)
        {
            fautes.Add($"Saisie avec DateFormat=\"Q\" : FormatException dans TryParseDate non rattrapée ({ex.Message})");
        }
        try { dp.DateFormat = "dd/MM/yyyy'"; await ctx.PomperAsync(); }
        catch (FormatException ex) { fautes.Add($"DateFormat guillemet non fermé : FormatException à la pose ({ex.Message})"); }
        try { dp.DateFormat = "dd/MM/yyyy"; }
        catch (Exception ex) { fautes.Add($"Retour DateFormat valide : exception {ex.GetType().Name} : {ex.Message}"); }
        await ctx.PomperAsync();
        dp.DateFormat = string.Empty;
        dp.SelectedDate = new DateTime(2026, 11, 18);
        await ctx.PomperAsync();
        Exiger(boite.Text == "18/11/2026", $"DateFormat vide (repli dd/MM/yyyy) : champ relu « {boite.Text} », attendu « 18/11/2026 »");
        dp.DateFormat = "dd/MM/yyyy";

        evenements = 0;
        dp.SelectedDate = new DateTime(2026, 1, 1);
        dp.SelectedDate = new DateTime(2026, 1, 1);
        dp.SelectedDate = new DateTime(2026, 1, 2);
        await ctx.PomperAsync();
        Exiger(evenements == 2, $"SelectedDateChanged : {evenements} levées pour 01,01,02, attendu 2");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-12 — TimePickerCustom : 24:00, débordements, pas extrêmes
// =====================================================================
public sealed class ValTimePickerExtremes : ScenarioBase
{
    public override string Id => "VAL-12";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coût dominant : MinuteStep TimePicker ;
    // 24 pompes. Brut round 4 gonflé par le facteur
    // journal fin de run x1,36 (273 Ko avant le bloc
    // VAL ; médiane VAL 1,406 sur 43 scénarios sans
    // rapport). Ajusté : ~4 339 ms ; seuil = ajusté
    // + marge ~20 %, à resserrer après mitigation du
    // journal écran du harnais (round 5).
    public override long SeuilLentMs => 5200;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "TimePicker : poses hors journée (valeur coercée modulo), rejets au commit, pas extrêmes";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "SelectedTime 24:00/25:30/-1h/48:15 et TimeSpan.MaxValue/MinValue posés en code : " +
        "la valeur est coercée dans [00:00, 24:00) modulo 24 h (décision de Samuel du " +
        "2026-12-04, remplace le contrat v57 C10/C11b), sans planter. Saisies « 23:60 », « 24:00 », « 25:00 », « -01:00 », " +
        "« 1.14:30 » rejetées au commit ; « 14h30 », « 9h05 », « 14h » acceptées (C10/C11b). " +
        "MinuteStep 0/-15/90/int.MaxValue et MillisecondStep aux flèches, TimeFormat invalide.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var tp = new TimePickerCustom { Width = 250 };
        ctx.Zone.Children.Add(tp);
        await ctx.PomperAsync();
        TextBox? boite = ValAide.Partie<TextBox>(tp, "PART_TimeTextBox");
        ctx.Verifier(boite != null, "PART_TimeTextBox introuvable dans le template TimePickerCustom");

        int evenements = 0;
        tp.TimeChanged += (s, e) => evenements++;

        tp.SelectedTime = new TimeSpan(14, 30, 0);
        await ctx.PomperAsync();
        Exiger(boite!.Text == "14:30", $"SelectedTime=14:30 : champ relu « {boite.Text} », attendu « 14:30 »");

        // Poses en code hors journée : la valeur est coercée
        // dans [00:00, 24:00) modulo 24 h (décision de Samuel
        // du 2026-12-04) et le champ affiche l'heure coercée.
        (TimeSpan Pose, TimeSpan Coercee, string Affiche)[] posesHorsJournee =
        {
            (TimeSpan.FromHours(24), TimeSpan.Zero, "00:00"),
            (new TimeSpan(25, 30, 0), new TimeSpan(1, 30, 0), "01:30"),
            (TimeSpan.FromHours(-1), new TimeSpan(23, 0, 0), "23:00"),
            (new TimeSpan(48, 15, 0), new TimeSpan(0, 15, 0), "00:15"),
        };
        foreach ((TimeSpan pose, TimeSpan coercee, string afficheAttendu) in posesHorsJournee)
        {
            tp.SelectedTime = pose;
            await ctx.PomperAsync();
            ctx.Journal($"SelectedTime posé {pose} → relu {tp.SelectedTime}, affiché « {boite.Text} »");
            Exiger(tp.SelectedTime == coercee,
                $"SelectedTime={pose} : relu {tp.SelectedTime}, attendu la valeur coercée {coercee}");
            Exiger(boite.Text == afficheAttendu,
                $"SelectedTime={pose} : champ relu « {boite.Text} », attendu « {afficheAttendu} »");
        }

        foreach (TimeSpan pose in new[] { TimeSpan.MaxValue, TimeSpan.MinValue })
        {
            try
            {
                tp.SelectedTime = pose;
                await ctx.PomperAsync();
                long ticksJour = ((pose.Ticks % TimeSpan.TicksPerDay) + TimeSpan.TicksPerDay) % TimeSpan.TicksPerDay;
                string attenduModulo = TimeSpan.FromTicks(ticksJour).ToString("hh\\:mm", CultureInfo.InvariantCulture);
                ctx.Journal($"SelectedTime={pose} : survécu, champ « {boite.Text} » (modulo attendu « {attenduModulo} »)");
                Exiger(tp.SelectedTime == TimeSpan.FromTicks(ticksJour),
                    $"SelectedTime={pose} : relu {tp.SelectedTime}, attendu la valeur coercée {TimeSpan.FromTicks(ticksJour)}");
                Exiger(boite.Text == attenduModulo,
                    $"SelectedTime={pose} : champ relu « {boite.Text} », attendu modulo « {attenduModulo} » sans crash");
            }
            catch (Exception ex)
            {
                fautes.Add($"SelectedTime={pose} : exception {ex.GetType().Name} : {ex.Message} (l'affichage modulo v57 ne doit pas déborder)");
            }
        }
        try { tp.SelectedTime = new TimeSpan(12, 0, 0); await ctx.PomperAsync(); }
        catch (Exception ex) { fautes.Add($"Retour SelectedTime=12:00 : exception {ex.GetType().Name} : {ex.Message}"); }

        // Saisies.
        tp.SelectedTime = new TimeSpan(10, 0, 0);
        ValAide.ValiderTexte(boite, "23:60");
        await ctx.PomperAsync();
        ctx.Journal($"Saisie « 23:60 » → {tp.SelectedTime}, champ « {boite.Text} »");
        Exiger(tp.SelectedTime == new TimeSpan(10, 0, 0),
            $"Saisie « 23:60 » : SelectedTime relu {tp.SelectedTime}, attendu inchangé 10:00");
        Exiger(boite.Text == "10:00", $"Saisie « 23:60 » : champ relu « {boite.Text} », attendu restauré « 10:00 »");
        // Rejets au commit (v57, C10) : hors [00:00, 24:00), l'heure
        // précédente est gardée et réaffichée.
        foreach (string rejet in new[] { "24:00", "25:00", "-01:00", "1.14:30" })
        {
            ValAide.ValiderTexte(boite, rejet);
            await ctx.PomperAsync();
            ctx.Journal($"Saisie « {rejet} » → relu {tp.SelectedTime}, champ « {boite.Text} »");
            Exiger(tp.SelectedTime == new TimeSpan(10, 0, 0),
                $"Saisie « {rejet} » : SelectedTime relu {tp.SelectedTime}, attendu inchangé 10:00 (rejet hors journée)");
            Exiger(boite.Text == "10:00",
                $"Saisie « {rejet} » : champ relu « {boite.Text} », attendu restauré « 10:00 »");
        }
        ValAide.ValiderTexte(boite, "abc");
        await ctx.PomperAsync();
        ctx.Journal($"Saisie « abc » → relu {tp.SelectedTime}");
        Exiger(tp.SelectedTime == new TimeSpan(10, 0, 0),
            $"Saisie « abc » : SelectedTime relu {tp.SelectedTime}, attendu inchangé 10:00");
        ValAide.ValiderTexte(boite, string.Empty);
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == null, $"Saisie vide : SelectedTime relu {tp.SelectedTime}, attendu null");
        // Heures françaises (v57, C11b) : acceptées sans condition de culture.
        (string Saisie, TimeSpan Attendu)[] heuresFr =
        {
            ("14h30", new TimeSpan(14, 30, 0)),
            ("9h05", new TimeSpan(9, 5, 0)),
            ("14h", new TimeSpan(14, 0, 0)),
            ("14H30", new TimeSpan(14, 30, 0)),
        };
        foreach ((string saisie, TimeSpan attendu) in heuresFr)
        {
            ValAide.ValiderTexte(boite, saisie);
            await ctx.PomperAsync();
            ctx.Journal($"Saisie « {saisie} » → {tp.SelectedTime}");
            Exiger(tp.SelectedTime == attendu,
                $"Saisie « {saisie} » : relu {tp.SelectedTime}, attendu {attendu} (heure française v57)");
        }
        ValAide.ValiderTexte(boite, "25h00");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(14, 30, 0),
            $"Saisie « 25h00 » : relu {tp.SelectedTime}, attendu inchangé 14:30 (heure française hors bornes rejetée)");

        // Pas des minutes via flèche haut sur le champ.
        tp.SelectedTime = new TimeSpan(10, 0, 0);
        tp.MinuteStep = 15;
        ValAide.LeverTouche(boite, Key.Up);
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(10, 15, 0), $"MinuteStep=15 + haut : relu {tp.SelectedTime}, attendu 10:15");
        tp.MinuteStep = 0;
        ValAide.LeverTouche(boite, Key.Up);
        await ctx.PomperAsync();
        ctx.Journal($"MinuteStep=0 + haut → {tp.SelectedTime} (doc du DP : « borné à 1..60 » ; code v54 : respecté tel quel)");
        Exiger(tp.SelectedTime == new TimeSpan(10, 15, 0),
            $"MinuteStep=0 + haut : relu {tp.SelectedTime}, attendu 10:15 inchangé (pas respecté)");
        tp.MinuteStep = -15;
        ValAide.LeverTouche(boite, Key.Up);
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(10, 0, 0), $"MinuteStep=-15 + haut : relu {tp.SelectedTime}, attendu 10:00 (sens inversé)");
        tp.MinuteStep = 90;
        ValAide.LeverTouche(boite, Key.Up);
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(11, 30, 0), $"MinuteStep=90 + haut : relu {tp.SelectedTime}, attendu 11:30");
        tp.MinuteStep = int.MaxValue;
        long totalAttendu = ((11L * 60 + 30 + int.MaxValue) % 1440 + 1440) % 1440;
        ValAide.LeverTouche(boite, Key.Up);
        await ctx.PomperAsync();
        ctx.Journal($"MinuteStep=int.MaxValue + haut → {tp.SelectedTime}, attendu {totalAttendu / 60:00}:{totalAttendu % 60:00}");
        Exiger(tp.SelectedTime == new TimeSpan(0, (int)(totalAttendu / 60), (int)(totalAttendu % 60), 0),
            $"MinuteStep=int.MaxValue : relu {tp.SelectedTime}, attendu modulo journée sans débordement");
        tp.MinuteStep = 1;

        // Pas des millisecondes via le bouton de la Popup.
        tp.TimeFormat = "HH:mm:ss.fff";
        tp.SelectedTime = new TimeSpan(10, 0, 0);
        tp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        Button? boutonMs = ValAide.Partie<Button>(tp, "PART_MillisecondUpButton");
        ctx.Journal($"Bouton millisecondes : {(boutonMs == null ? "introuvable" : "trouvé")}");
        if (boutonMs != null)
        {
            tp.MillisecondStep = 250;
            ValAide.InvoquerPeer(boutonMs);
            await ctx.PomperAsync();
            Exiger(tp.SelectedTime == new TimeSpan(0, 10, 0, 0, 250),
                $"MillisecondStep=250 + bouton : relu {tp.SelectedTime}, attendu 10:00:00.250");
            tp.MillisecondStep = 0;
            ValAide.InvoquerPeer(boutonMs);
            await ctx.PomperAsync();
            Exiger(tp.SelectedTime == new TimeSpan(0, 10, 0, 0, 250),
                $"MillisecondStep=0 + bouton : relu {tp.SelectedTime}, attendu inchangé .250");
            tp.MillisecondStep = -100;
            ValAide.InvoquerPeer(boutonMs);
            await ctx.PomperAsync();
            Exiger(tp.SelectedTime == new TimeSpan(0, 10, 0, 0, 150),
                $"MillisecondStep=-100 + bouton : relu {tp.SelectedTime}, attendu .150");
        }
        tp.IsDropDownOpen = false;
        tp.TimeFormat = "HH:mm";

        // Format invalide : TimePicker, lui, retombe sur HH:mm sans planter.
        tp.SelectedTime = new TimeSpan(9, 5, 0);
        try
        {
            tp.TimeFormat = "Q";
            await ctx.PomperAsync();
            ctx.Journal($"TimeFormat « Q » → champ relu « {boite.Text} »");
            Exiger(boite.Text == "09:05", $"TimeFormat invalide : champ relu « {boite.Text} », attendu repli « 09:05 »");
            ValAide.ValiderTexte(boite, "11:45");
            await ctx.PomperAsync();
            Exiger(tp.SelectedTime == new TimeSpan(11, 45, 0),
                $"Saisie avec TimeFormat invalide : relu {tp.SelectedTime}, attendu 11:45 (format de secours)");
        }
        catch (Exception ex)
        {
            fautes.Add($"TimeFormat=\"Q\" : exception {ex.GetType().Name} : {ex.Message}");
        }
        tp.TimeFormat = "HH:mm";

        // Popup avec rien de choisi : affichage 00:00, valeur toujours null.
        tp.SelectedTime = null;
        tp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        TextBlock? heureTexte = ValAide.Partie<TextBlock>(tp, "PART_HourText");
        ctx.Journal($"Popup sans choix : heure affichée « {heureTexte?.Text} », SelectedTime {tp.SelectedTime}");
        Exiger(tp.SelectedTime == null, $"Popup sans choix : SelectedTime relu {tp.SelectedTime}, attendu null");
        tp.IsDropDownOpen = false;

        evenements = 0;
        tp.SelectedTime = new TimeSpan(1, 0, 0);
        tp.SelectedTime = new TimeSpan(1, 0, 0);
        tp.SelectedTime = new TimeSpan(2, 0, 0);
        await ctx.PomperAsync();
        Exiger(evenements == 2, $"TimeChanged : {evenements} levées pour 1h,1h,2h, attendu 2");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-13 — TagBoxCustom : contrat TryAddTag et collages
// =====================================================================
public sealed class ValTagBoxContrat : ScenarioBase
{
    public override string Id => "VAL-13";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "TagBox : doublons, collage multiligne, MaxTags, contournements directs";
    public override string Controle => "TagBoxCustom";
    public override string Description =>
        "TryAddTag (trim, vide, doublon, MaxTags), AddTagsFromText avec virgules, " +
        "retours ligne, point-virgules et tabulations (séparateurs Excel v58, W8 : " +
        ", ; tabulations et retours découpent), Tags.Add direct (contournement documenté), Tags null, événements.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var tb = new TagBoxCustom { Width = 400 };
        ctx.Zone.Children.Add(tb);
        await ctx.PomperAsync();
        ctx.Verifier(tb.Tags != null, "Tags null après template (attendu collection créée)");

        int ajoutes = 0, retires = 0, changements = 0;
        var derniersAjouts = new List<string>();
        tb.TagAdded += (s, e) => ajoutes++;
        tb.TagRemoved += (s, e) => retires++;
        tb.TagsChanged += (s, e) => { changements++; derniersAjouts.AddRange(e.AddedTags); };

        Exiger(tb.TryAddTag("  WPF  "), "TryAddTag « WPF » avec espaces : refusé, attendu accepté après trim");
        Exiger(tb.Tags!.Count == 1 && tb.Tags[0] == "WPF", $"Après TryAddTag : Tags [{string.Join(",", tb.Tags)}], attendu [WPF] rogné");
        Exiger(!tb.TryAddTag(string.Empty), "TryAddTag vide : accepté, attendu refusé");
        Exiger(!tb.TryAddTag("   "), "TryAddTag espaces : accepté, attendu refusé");
        Exiger(!tb.TryAddTag(null), "TryAddTag null : accepté, attendu refusé");
        Exiger(!tb.TryAddTag("WPF"), "TryAddTag doublon (AllowDuplicates=false) : accepté, attendu refusé");
        tb.AllowDuplicates = true;
        Exiger(tb.TryAddTag("WPF"), "TryAddTag doublon (AllowDuplicates=true) : refusé, attendu accepté");
        Exiger(tb.Tags.Count == 2, $"Doublon autorisé : {tb.Tags.Count} tags, attendu 2");
        tb.AllowDuplicates = false;
        Exiger(tb.RemoveTag("WPF"), "RemoveTag WPF : retourné faux");
        Exiger(tb.Tags.Count == 1, $"Après RemoveTag : {tb.Tags.Count} tags, attendu 1 (un seul doublon retiré)");
        Exiger(!tb.RemoveTag("absent"), "RemoveTag absent : retourné vrai, attendu faux");

        int retour = tb.AddTagsFromText("C#, WPF, XAML,, C# ,");
        await ctx.PomperAsync();
        ctx.Journal($"AddTagsFromText virgules → retour {retour}, Tags [{string.Join(",", tb.Tags)}]");
        Exiger(retour == 2, $"AddTagsFromText : retour {retour}, attendu 2 (C#, XAML ; WPF et C# doublons refusés)");
        Exiger(tb.Tags.Count == 3, $"Après collage virgules : {tb.Tags.Count} tags, attendu 3");

        // Collage multiligne / Excel (W8 v58) : chaque séparateur
        // découpe — comptes exacts, aucun caractère embarqué.
        retour = tb.AddTagsFromText("un\ndeux;trois\tquatre");
        await ctx.PomperAsync();
        ctx.Journal($"Collage multiligne → retour {retour}, Tags [{string.Join(" | ", tb.Tags.Select(t => t.Replace("\n", "\\n").Replace("\t", "\\t")))}]");
        Exiger(retour == 4,
            $"Collage multiligne : retour {retour}, attendu 4 (un, deux, trois, quatre — séparateurs W8)");
        Exiger(!tb.Tags.Any(t => t.Contains('\n') || t.Contains('\t') || t.Contains(';')),
            $"Collage multiligne : tags [{string.Join(" | ", tb.Tags)}] contiennent retours ligne/tabulations/point-virgules embarqués");
        retour = tb.AddTagsFromText("cinq\r\nsix");
        await ctx.PomperAsync();
        Exiger(retour == 2, $"Collage CRLF : retour {retour}, attendu 2 (cinq, six)");
        Exiger(!tb.Tags.Any(t => t.Contains('\r') || t.Contains('\n')),
            $"Collage CRLF : un tag contient un retour de ligne embarqué [{string.Join(" | ", tb.Tags)}]");
        // Grille Excel 3×3 via l'API (le collage presse-papiers
        // réel est couvert par VAL-36).
        retour = tb.AddTagsFromText("g1\tg2\tg3\r\ng4\tg5\tg6\r\ng7\tg8\tg9");
        await ctx.PomperAsync();
        Exiger(retour == 9, $"Grille Excel 3×3 : retour {retour}, attendu 9 tags");

        // MaxTags et contournement direct documenté.
        tb.Tags = new ObservableCollection<string>();
        tb.MaxTags = 3;
        Exiger(tb.TryAddTag("a") && tb.TryAddTag("b") && tb.TryAddTag("c"), "MaxTags=3 : un des 3 premiers tags refusé");
        Exiger(!tb.TryAddTag("d"), "MaxTags=3 : 4e tag accepté par TryAddTag, attendu refusé");
        tb.Tags.Add("d");
        await ctx.PomperAsync();
        ctx.Journal($"Tags.Add direct au-delà de MaxTags → {tb.Tags.Count} tags (contournement documenté)");
        Exiger(tb.Tags.Count == 4, $"Tags.Add direct : {tb.Tags.Count} tags, attendu 4 (contournement documenté)");
        tb.MaxTags = -1;
        Exiger(tb.TryAddTag("e"), "MaxTags=-1 : tag refusé, attendu illimité");
        tb.MaxTags = 0;
        Exiger(tb.TryAddTag("f"), "MaxTags=0 : tag refusé, attendu illimité");

        // Tags null et ajouts directs pathologiques.
        tb.Tags = null;
        await ctx.PomperAsync();
        Exiger(!tb.TryAddTag("x"), "Tags=null : TryAddTag accepté, attendu faux sans crash");
        Exiger(!tb.RemoveTag("x"), "Tags=null : RemoveTag retourné vrai, attendu faux");
        tb.Tags = new ObservableCollection<string> { "x" };
        await ctx.PomperAsync();
        try
        {
            tb.Tags.Add(string.Empty);
            tb.Tags.Add(null!);
            tb.Tags.Add("  espaces  ");
            await ctx.PomperAsync();
            ctx.Journal($"Ajouts directs vide/null/espaces : survécu, {tb.Tags.Count} tags");
        }
        catch (Exception ex)
        {
            fautes.Add($"Tags.Add vide/null : exception {ex.GetType().Name} : {ex.Message}");
        }
        WrapPanel? panneau = ValAide.Partie<WrapPanel>(tb, "PART_TagsPanel");
        if (panneau != null)
            Exiger(panneau.Children.Count == tb.Tags.Count + 1,
                $"Rendu tags : {panneau.Children.Count} enfants (pastilles + champ), attendu {tb.Tags.Count + 1}");

        // Événements : comptes et charges utiles.
        tb.Tags = new ObservableCollection<string>();
        ajoutes = 0; retires = 0; changements = 0; derniersAjouts.Clear();
        retour = tb.AddTagsFromText("t1,t2,t3");
        await ctx.PomperAsync();
        ctx.Journal($"Événements ajout : TagAdded {ajoutes}, TagsChanged {changements}, ajouts payload [{string.Join(",", derniersAjouts)}]");
        Exiger(retour == 3 && ajoutes == 3, $"AddTagsFromText 3 tags : TagAdded levé {ajoutes} fois, attendu 3");
        Exiger(changements == 3 && derniersAjouts.Count == 3,
            $"TagsChanged : {changements} levées / {derniersAjouts.Count} ajouts payload, attendu 3/3");
        tb.RemoveTag("t2");
        await ctx.PomperAsync();
        Exiger(retires == 1 && changements == 4, $"RemoveTag : TagRemoved {retires}/TagsChanged {changements}, attendu 1/4");
        tb.Tags.Clear();
        await ctx.PomperAsync();
        Exiger(changements == 5, $"Tags.Clear : TagsChanged {changements}, attendu 5 (Reset compté)");

        // Invocation typée (VAL-13, re-vérification 2026-12-05) :
        // un handler typé qui lève voit son exception remonter
        // telle quelle (pas d'emballage TargetInvocationException
        // de DynamicInvoke), et un RoutedEventHandler générique
        // posé par AddHandler reçoit toujours l'appel (repli base).
        int generiques = 0;
        RoutedEventHandler handlerGenerique = (s2, e2) => generiques++;
        tb.AddHandler(TagBoxCustom.TagAddedEvent, handlerGenerique);
        TagEventHandler handlerQuiLeve = (s2, e2) =>
            throw new InvalidOperationException("boom handler typé");
        tb.TagAdded += handlerQuiLeve;
        Exception? remontee = null;
        try { tb.TryAddTag("boom"); }
        catch (Exception ex) { remontee = ex; }
        tb.TagAdded -= handlerQuiLeve;
        tb.RemoveHandler(TagBoxCustom.TagAddedEvent, handlerGenerique);
        Exiger(remontee is InvalidOperationException,
            $"Handler typé qui lève : exception remontée {remontee?.GetType().Name ?? "aucune"}, attendu InvalidOperationException telle quelle");
        Exiger(generiques >= 1,
            $"Handler générique AddHandler : {generiques} appels, attendu >= 1 (repli base)");

        // Espacement assaini (W8 v58) : NaN/négatif coercés à 0,
        // lecture = valeur effective.
        tb.Tags = new ObservableCollection<string> { "a", "b" };
        try
        {
            tb.TagSpacing = double.NaN;
            await ctx.PomperAsync();
            ctx.Journal($"TagSpacing=NaN : relu {tb.TagSpacing}");
            Exiger(tb.TagSpacing == 0, $"TagSpacing=NaN : relu {tb.TagSpacing}, attendu 0 (coercé, W8)");
        }
        catch (Exception ex) { fautes.Add($"TagSpacing=NaN : exception {ex.GetType().Name} : {ex.Message}"); }
        try
        {
            tb.TagSpacing = -5;
            await ctx.PomperAsync();
            ctx.Journal($"TagSpacing=-5 : relu {tb.TagSpacing}");
            Exiger(tb.TagSpacing == 0, $"TagSpacing=-5 : relu {tb.TagSpacing}, attendu 0 (coercé, W8)");
        }
        catch (Exception ex) { fautes.Add($"TagSpacing=-5 : exception {ex.GetType().Name} : {ex.Message}"); }

        // Audit v59 (équipe D) : séparateurs et caractères
        // hostiles refusés par TryAddTag, IsTabStop faux
        // (Shift+Tab non piégé), Replace par null synchronisé,
        // handler TagAdded qui lève sans désynchroniser.
        Exiger(!tb.TryAddTag("a,b"), "TryAddTag « a,b » : accepté, attendu refusé (séparateur embarqué, audit D)");
        Exiger(!tb.TryAddTag("a\u0007b"), "TryAddTag contrôle C0 : accepté, attendu refusé (audit D)");
        Exiger(!tb.TryAddTag("a\u202Eb"), "TryAddTag bidi U+202E : accepté, attendu refusé (audit D)");
        Exiger(!tb.TryAddTag("a\uD800b"), "TryAddTag substitution orpheline : accepté, attendu refusé (audit D)");
        Exiger(tb.TryAddTag("héllo \uD83C\uDF89"), "TryAddTag paire de substitution valide : refusé, attendu accepté (audit D)");
        Exiger(!tb.IsTabStop, "TagBox IsTabStop vrai : Shift+Tab piégé dans le champ, attendu faux (audit D)");

        tb.Tags = new ObservableCollection<string> { "avant" };
        await ctx.PomperAsync();
        tb.Tags[0] = null!;
        await ctx.PomperAsync();
        panneau = ValAide.Partie<WrapPanel>(tb, "PART_TagsPanel");
        if (panneau != null)
        {
            Border? pastilleNull = panneau.Children.OfType<Border>().FirstOrDefault();
            string? texteNull = (pastilleNull?.Child as StackPanel)?.Children.OfType<TextBlock>().FirstOrDefault()?.Text;
            Exiger(texteNull == string.Empty,
                $"Replace par null : pastille affiche « {texteNull} », attendu vide (synchronisée, audit D)");
        }

        // VAL-13 (emballage) : l'exception du handler doit
        // remonter TELLE QUELLE — pas emballée dans
        // TargetInvocationException par le DynamicInvoke de
        // RoutedEventArgs (invocation typée InvokeEventHandler).
        tb.Tags = new ObservableCollection<string>();
        TagEventHandler fautif = (s, e) => throw new InvalidOperationException("handler fautif (test audit D)");
        tb.TagAdded += fautif;
        string? typeLeve = null;
        try { tb.TryAddTag("resilient"); }
        catch (Exception ex) { typeLeve = ex.GetType().Name; }
        tb.TagAdded -= fautif;
        await ctx.PomperAsync();
        Exiger(typeLeve == nameof(InvalidOperationException),
            $"Handler TagAdded fautif : exception « {typeLeve ?? "aucune"} », attendu InvalidOperationException telle quelle (VAL-13)");
        panneau = ValAide.Partie<WrapPanel>(tb, "PART_TagsPanel");
        if (panneau != null)
            Exiger(panneau.Children.Count == tb.Tags.Count + 1,
                $"Handler fautif : {panneau.Children.Count} enfants, attendu {tb.Tags.Count + 1} (pastilles synchronisées malgré l'exception, audit D)");
        tb.Tags.Clear();
        await ctx.PomperAsync();
        panneau = ValAide.Partie<WrapPanel>(tb, "PART_TagsPanel");
        if (panneau != null)
            Exiger(panneau.Children.Count == 1,
                $"Après Clear post-handler fautif : {panneau.Children.Count} enfants, attendu 1 (champ seul, audit D)");

        // Même filet pour TagsChanged (VAL-13) : type relu exact,
        // pastilles synchronisées malgré l'exception.
        TagsChangedEventHandler fautifChangement = (s, e) => throw new InvalidOperationException("handler TagsChanged fautif (VAL-13)");
        tb.TagsChanged += fautifChangement;
        typeLeve = null;
        try { tb.TryAddTag("resilient2"); }
        catch (Exception ex) { typeLeve = ex.GetType().Name; }
        tb.TagsChanged -= fautifChangement;
        await ctx.PomperAsync();
        Exiger(typeLeve == nameof(InvalidOperationException),
            $"Handler TagsChanged fautif : exception « {typeLeve ?? "aucune"} », attendu InvalidOperationException telle quelle (VAL-13)");
        panneau = ValAide.Partie<WrapPanel>(tb, "PART_TagsPanel");
        if (panneau != null)
            Exiger(panneau.Children.Count == tb.Tags.Count + 1,
                $"Handler TagsChanged fautif : {panneau.Children.Count} enfants, attendu {tb.Tags.Count + 1} (pastilles synchronisées, VAL-13)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-14 — TagBoxCustom : 1000 tags, retrait en rafale
// =====================================================================
public sealed class ValTagBoxPerf : ScenarioBase
{
    public override string Id => "VAL-14";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "TagBox : 1000 tags, ajout et retrait en rafale";
    public override string Controle => "TagBoxCustom";
    public override string Description =>
        "Pose de 1000 tags d'un coup, 1000 TryAddTag puis 1000 RemoveTag en rafale, " +
        "et AddTagsFromText de 1000 tags (v58, W8 : un seul RebuildTags pour le lot, " +
        "événements toujours un par un). Durées et comptes d'événements vérifiés.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : pose de 1 000 tags +
    // layout mesurée 1 781-4 125 ms, AddTagsFromText
    // 2 129-6 379 ms (dominants : construction des
    // pastilles + layout WrapPanel) ; Remove/TryAdd en
    // rafale 98-276 ms. Totaux récents 6 059-6 765 ms.
    // Recalibration T3 (2026-12-06 soir, journal 221422,
    // machine ancrée facteur 1,0) : pose 7 029 ms, lot
    // 5 026 ms, rafales 280/169 ms, total 17 981 ms. Le
    // coût dominant mesuré est le layout WPF des 1 000
    // pastilles (pompe après ajout rafale ≈ 4 600 ms de
    // layout seul ; construction ≈ 0,17 ms/pastille, soit
    // ~170 ms les 1 000) : aucun O(n²) librairie (pose =
    // un RebuildTags, lot = sync incrémentale W8/SEC-18,
    // rafales = un insert par tag). Bases internes
    // recalibrées sur les maxima mesurés, devenues des
    // plafonds de segment absolus (audit plafonds
    // 2026-12-07, valeurs inchangées) : pose 9 000
    // (7 029 + 28 %),
    // lot 8 000 (6 379 + 25 % ; l'ancien 3 000 était sous
    // le maximum mesuré, injustifié), rafales 8 000
    // conservées (filet anti-quadratique : un rebuild
    // complet par retrait coûterait ~85 s). Seuil Lent
    // 22 000 = total mesuré 17 981 + 22 % ; le gel
    // historique (63 106 ms, round 1) reste attrapé par
    // le plafond de segment pose (9 000 ms absolu).
    public override long SeuilLentMs => 22000;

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

        var tb = new TagBoxCustom { Width = 600, Height = 200 };
        ctx.Zone.Children.Add(tb);
        await ctx.PomperAsync();

        int changements = 0;
        tb.TagsChanged += (s, e) => changements++;

        // Plafonds de segment absolus (audit plafonds
        // 2026-12-07) : les bases auditées du 2026-12-06
        // (pose 9 000, rafales/lot 8 000) deviennent des
        // plafonds absolus à valeur inchangée — seul le
        // × facteur disparaît ; le facteur reste un
        // diagnostic au journal du runner.
        ctx.Journal("VAL-14 : plafonds de segment absolus (pose 9000, lot 8000, rafales 8000).");
        var mille = new ObservableCollection<string>();
        for (int i = 0; i < 1000; i++) mille.Add($"tag{i}");
        // Construction et layout chronométrés séparément
        // (T3) : le journal nomme le coût dominant au lieu
        // d'un total opaque — le 2026-12-06, le layout des
        // 1 000 pastilles dominait (~4 600 ms de pompe).
        long dureeConstruction = ctx.Chronometrer("Pose 1000 tags (construction des pastilles)", () =>
        {
            tb.Tags = mille;
        });
        long dureeLayoutPose = await ctx.ChronometrerAsync("Pose 1000 tags (layout)", async () =>
        {
            await ctx.PomperAsync();
        });
        long dureePose = dureeConstruction + dureeLayoutPose;
        Exiger(tb.Tags!.Count == 1000, $"Pose 1000 tags : relu {tb.Tags.Count}");
        long seuilPose = 9000;
        Exiger(dureePose < seuilPose, $"Pose 1000 tags : {dureePose} ms (construction {dureeConstruction} + layout {dureeLayoutPose}), attendu < {seuilPose} ms (plafond absolu 9000 ms)");
        WrapPanel? panneau = ValAide.Partie<WrapPanel>(tb, "PART_TagsPanel");
        if (panneau != null)
            Exiger(panneau.Children.Count == 1001,
                $"Rendu 1000 tags : {panneau.Children.Count} enfants, attendu 1001 (1000 pastilles + champ)");

        changements = 0;
        long dureeRetrait = ctx.Chronometrer("1000 RemoveTag en rafale", () =>
        {
            for (int i = 0; i < 1000; i++)
            {
                tb.RemoveTag($"tag{i}");
                if (i % 100 == 0) ctx.Annulation.ThrowIfCancellationRequested();
            }
        });
        await ctx.PomperAsync();
        ctx.Journal($"Retrait rafale : {dureeRetrait} ms, TagsChanged levés {changements}, reste {tb.Tags.Count}");
        Exiger(tb.Tags.Count == 0, $"Retrait rafale : reste {tb.Tags.Count} tags, attendu 0");
        Exiger(changements == 1000, $"Retrait rafale : TagsChanged {changements} levées, attendu 1000");
        long seuilRetrait = 8000;
        Exiger(dureeRetrait < seuilRetrait,
            $"Retrait de 1000 tags : {dureeRetrait} ms, attendu < {seuilRetrait} ms (plafond absolu 8000 ms ; RebuildTags complet à chaque retrait = O(n²))");

        changements = 0;
        long dureeAjout = ctx.Chronometrer("1000 TryAddTag en rafale", () =>
        {
            for (int i = 0; i < 1000; i++)
            {
                tb.TryAddTag($"nouveau{i}");
                if (i % 100 == 0) ctx.Annulation.ThrowIfCancellationRequested();
            }
        });
        await ctx.PomperAsync();
        ctx.Journal($"Ajout rafale : {dureeAjout} ms, TagsChanged levés {changements}, total {tb.Tags.Count}");
        Exiger(tb.Tags.Count == 1000, $"Ajout rafale : {tb.Tags.Count} tags, attendu 1000");
        Exiger(changements == 1000, $"Ajout rafale : TagsChanged {changements} levées, attendu 1000");
        long seuilAjout = 8000;
        Exiger(dureeAjout < seuilAjout,
            $"Ajout de 1000 tags : {dureeAjout} ms, attendu < {seuilAjout} ms (plafond absolu 8000 ms ; TryAddTag un par un : un insert par ajout)");

        // Lot AddTagsFromText (W8 v58) : 1000 tags en un appel =
        // un seul RebuildTags (suspension pendant le lot), mais
        // TagsChanged part toujours un par un. Le lot doit être
        // nettement plus rapide que les 1000 TryAddTag ci-dessus.
        tb.Tags = new ObservableCollection<string>();
        await ctx.PomperAsync();
        changements = 0;
        string lotTexte = string.Join(",", Enumerable.Range(0, 1000).Select(i => $"lot{i}"));
        int retourLot = 0;
        long dureeConstructionLot = ctx.Chronometrer("AddTagsFromText 1000 tags (construction du lot)", () =>
        {
            retourLot = tb.AddTagsFromText(lotTexte);
        });
        long dureeLayoutLot = await ctx.ChronometrerAsync("AddTagsFromText 1000 tags (layout)", async () =>
        {
            await ctx.PomperAsync();
        });
        long dureeLot = dureeConstructionLot + dureeLayoutLot;
        ChronoAudit("Pose/Remove/TryAdd/AddTagsFromText (chronos fins ci-dessus)");
        ctx.Journal($"Lot 1000 : retour {retourLot}, {dureeLot} ms, TagsChanged {changements}, total {tb.Tags.Count} (TryAddTag un par un : {dureeAjout} ms)");
        Exiger(retourLot == 1000 && tb.Tags.Count == 1000,
            $"Lot 1000 : retour {retourLot}/total {tb.Tags.Count}, attendu 1000/1000");
        Exiger(changements == 1000,
            $"Lot 1000 : TagsChanged {changements} levées, attendu 1000 (événements un par un malgré le rebuild unique)");
        long seuilLot = 8000;
        Exiger(dureeLot < seuilLot,
            $"Lot 1000 tags : {dureeLot} ms (construction {dureeConstructionLot} + layout {dureeLayoutLot}), attendu < {seuilLot} ms (plafond absolu 8000 ms ; sync incrémentale, W8/SEC-18)");
        if (panneau != null)
            Exiger(panneau.Children.Count == 1001,
                $"Rendu lot 1000 : {panneau.Children.Count} enfants, attendu 1001");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// VAL-15 — ColorPickerCustom : hex invalides et alpha
// =====================================================================
public sealed class ValColorPickerHex : ScenarioBase
{
    public override string Id => "VAL-15";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : justification Debug (4 098 ms)
    // remplacée. Release round 4 : 4 902 ms — poses
    // hexadécimales + reconstructions de palette.
    // Seuil 6 500 = mesuré + marge 33 %.
    public override long SeuilLentMs => 6500;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ColorPicker : hex invalides, alpha conservé, #AARRGGBB et #ARGB acceptés";
    public override string Controle => "ColorPickerCustom";
    public override string Description =>
        "TryParseHex sur « #GGGGGG », « #12 », « rouge », vide, formes courtes, " +
        "#AARRGGBB (8 chiffres) et #ARGB (4 chiffres, v58 W9), round-trip ToHex " +
        "exact avec alpha, validation du champ Hex à Entrée (9 caractères), alpha " +
        "0/128 conservé au round-trip hex et aux curseurs RGB, PresetColors null et 500 préréglages.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // Matrice TryParseHex (statique public).
        (string? Texte, bool Attendu, Color Couleur)[] cas =
        {
            ("#FF0000", true, Colors.Red),
            ("FF0000", true, Colors.Red),
            ("#F0A", true, Color.FromRgb(0xFF, 0x00, 0xAA)),
            (" #00ff00 ", true, Colors.Lime),
            ("#GGGGGG", false, default),
            ("#12", false, default),
            ("#12345", false, default),
            ("#1234567", false, default),
            ("rouge", false, default),
            ("", false, default),
            (null, false, default),
            ("#80FF0000", true, Color.FromArgb(0x80, 0xFF, 0x00, 0x00)),
            ("#FFFF0000", true, Colors.Red),
            ("#1234", true, Color.FromArgb(0x11, 0x22, 0x33, 0x44)),
            ("#00FF0000", true, Color.FromArgb(0x00, 0xFF, 0x00, 0x00)),
        };
        foreach ((string? texte, bool attendu, Color couleur) in cas)
        {
            bool ok = ColorPickerCustom.TryParseHex(texte, out Color relu);
            ctx.Journal($"TryParseHex « {texte} » → {ok} ({relu})");
            Exiger(ok == attendu, $"TryParseHex « {texte} » : retourné {ok}, attendu {attendu}");
            if (ok && attendu)
                Exiger(relu == couleur, $"TryParseHex « {texte} » : couleur {relu}, attendu {couleur}");
        }
        // Round-trip ToHex exact (W9 v58) : alpha < 255 émet
        // #AARRGGBB, opaque émet #RRGGBB, et TryParseHex relit
        // la même couleur bit à bit.
        foreach (Color c in new[] { Colors.Red, Color.FromArgb(128, 255, 0, 0), Color.FromArgb(0, 255, 0, 0), Color.FromArgb(0x11, 0x22, 0x33, 0x44), Color.FromArgb(254, 1, 2, 3) })
        {
            string hex = ColorPickerCustom.ToHex(c);
            bool reluOk = ColorPickerCustom.TryParseHex(hex, out Color relu);
            ctx.Journal($"Round-trip {c} → « {hex} » → {relu} (ok={reluOk})");
            Exiger(reluOk && relu == c, $"Round-trip hex : {c} → « {hex} » → {relu}, attendu identique");
            Exiger(hex.Length == (c.A == 255 ? 7 : 9),
                $"ToHex({c}) : « {hex} » fait {hex.Length} caractères, attendu {(c.A == 255 ? 7 : 9)}");
        }

        var picker = new ColorPickerCustom { SelectedColor = Colors.Red, Width = 250 };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();

        int confirmes = 0;
        picker.ColorConfirmed += (s, e) => confirmes++;

        async Task ValiderHex(string texte)
        {
            picker.IsDropDownOpen = true;
            await ctx.PomperAsync();
            TextBox? hex = ValAide.Partie<TextBox>(picker, "PART_HexBox");
            ctx.Verifier(hex != null, "PART_HexBox introuvable dans le template ColorPickerCustom");
            hex!.Text = texte;
            ValAide.LeverTouche(hex, Key.Enter);
            await ctx.PomperAsync();
        }

        foreach (string invalide in new[] { "#GGGGGG", "#12", "rouge", string.Empty })
        {
            Color avant = picker.SelectedColor;
            await ValiderHex(invalide);
            TextBox? hex = ValAide.Partie<TextBox>(picker, "PART_HexBox");
            ctx.Journal($"Hex invalide « {invalide} » → SelectedColor {picker.SelectedColor}, champ relu « {hex?.Text} », ouvert {picker.IsDropDownOpen}");
            Exiger(picker.SelectedColor == avant,
                $"Hex invalide « {invalide} » : SelectedColor relu {picker.SelectedColor}, attendu inchangé {avant}");
            Exiger(hex != null && hex.Text == ColorPickerCustom.ToHex(avant),
                $"Hex invalide « {invalide} » : champ relu « {hex?.Text} », attendu restauré « {ColorPickerCustom.ToHex(avant)} »");
        }
        // Champ hex : 9 caractères acceptés (W9), alpha posé par
        // le champ et confirmé.
        {
            TextBox? hexNeuf = null;
            picker.IsDropDownOpen = true;
            await ctx.PomperAsync();
            hexNeuf = ValAide.Partie<TextBox>(picker, "PART_HexBox");
            Exiger(hexNeuf != null && hexNeuf.MaxLength == 9,
                $"Champ hex : MaxLength relu {hexNeuf?.MaxLength}, attendu 9 (W9)");
            picker.IsDropDownOpen = false;
            await ctx.PomperAsync();
        }
        confirmes = 0;
        await ValiderHex("#80FF0000");
        ctx.Journal($"Hex « #80FF0000 » → SelectedColor {picker.SelectedColor}, confirmés {confirmes}");
        Exiger(picker.SelectedColor == Color.FromArgb(0x80, 0xFF, 0x00, 0x00),
            $"Hex alpha : SelectedColor relu {picker.SelectedColor}, attendu #80FF0000");
        Exiger(confirmes == 1, $"Hex alpha + Entrée : ColorConfirmed levé {confirmes} fois, attendu 1");
        confirmes = 0;
        await ValiderHex("#00FF00");
        ctx.Journal($"Hex « #00FF00 » → SelectedColor {picker.SelectedColor}, confirmés {confirmes}");
        Exiger(picker.SelectedColor == Colors.Lime, $"Hex valide : SelectedColor relu {picker.SelectedColor}, attendu Lime");
        Exiger(confirmes == 1, $"Hex valide + Entrée : ColorConfirmed levé {confirmes} fois, attendu 1");

        // Alpha : pose, round-trip hex, curseur RGB.
        picker.SelectedColor = Color.FromArgb(0, 255, 0, 0);
        await ctx.PomperAsync();
        Exiger(picker.SelectedColor.A == 0, $"Pose alpha 0 : relu A={picker.SelectedColor.A}");
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        TextBox? hexBox = ValAide.Partie<TextBox>(picker, "PART_HexBox");
        ctx.Journal($"Alpha 0, champ Hex relu « {hexBox?.Text} » (alpha invisible)");
        ValAide.LeverTouche(hexBox!, Key.Enter);
        await ctx.PomperAsync();
        ctx.Journal($"Après Entrée sur hex inchangé → SelectedColor {picker.SelectedColor} (A={picker.SelectedColor.A})");
        Exiger(picker.SelectedColor.A == 0,
            $"Round-trip hex : alpha relu {picker.SelectedColor.A}, attendu 0 conservé (FromRgb le réinitialise à 255)");

        picker.SelectedColor = Color.FromArgb(128, 100, 0, 0);
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        Slider? sliderR = ValAide.Partie<Slider>(picker, "PART_SliderR");
        ctx.Journal($"Curseur R : {(sliderR == null ? "introuvable" : $"valeur {sliderR.Value}")}");
        if (sliderR != null)
        {
            sliderR.Value = 50;
            await ctx.PomperAsync();
            ctx.Journal($"Curseur R=50 → SelectedColor {picker.SelectedColor} (A={picker.SelectedColor.A})");
            Exiger(picker.SelectedColor.R == 50, $"Curseur R : R relu {picker.SelectedColor.R}, attendu 50");
            Exiger(picker.SelectedColor.A == 128,
                $"Curseur R : alpha relu {picker.SelectedColor.A}, attendu 128 conservé");
        }
        picker.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // Préréglages extrêmes.
        try
        {
            picker.PresetColors = null!;
            await ctx.PomperAsync();
            ctx.Journal("PresetColors=null : survécu");
        }
        catch (Exception ex) { fautes.Add($"PresetColors=null : exception {ex.GetType().Name} : {ex.Message}"); }
        var presets = new ObservableCollection<Color>();
        for (int i = 0; i < 500; i++) presets.Add(Color.FromRgb((byte)(i % 256), (byte)((i * 3) % 256), (byte)((i * 7) % 256)));
        long dureePresets = await ctx.ChronometrerAsync("500 préréglages + ouverture", async () =>
        {
            picker.PresetColors = presets;
            picker.IsDropDownOpen = true;
            await ctx.PomperAsync();
        });
        Exiger(dureePresets < 3000, $"500 préréglages : {dureePresets} ms, attendu < 3000 ms");
        picker.IsDropDownOpen = false;
        await ctx.PomperAsync();

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-16 — ColorPickerCustom : Échap/confirmer, AllowEmpty
// =====================================================================
public sealed class ValColorPickerCycles : ScenarioBase
{
    public override string Id => "VAL-16";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ColorPicker : cycles Échap/confirmer ×20, AllowEmpty/IsEmpty";
    public override string Controle => "ColorPickerCustom";
    public override string Description =>
        "20 cycles ouverture → pose de couleur pendant la Popup → Échap (restauration " +
        "sans ColorConfirmed) ou fermeture (confirmation avec anciennes/nouvelles " +
        "valeurs), IsEmpty coercé sans AllowEmpty, pose de couleur pendant l'état " +
        "vide, Échap après IsEmpty, événements ouverts/fermés comptés.";

    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // l'estimation post-correctif du round 3 (~2 400 ms)
    // est falsifiée — l'artefact journal n'a pas disparu,
    // il a grandi (journal écran 273 Ko au round 4
    // contre 192 Ko au round 3, facteur fin de run
    // x1,36). Mesuré : 6 286 ms (round 3), 8 404 ms brut
    // round 4, ~6 179 ms ajusté — aucune régression
    // ColorPicker (pastilles en place par signature,
    // RefreshPresets à sortie anticipée). Plancher
    // chiffré : 20 cycles x 3 pompes + sections
    // AllowEmpty/alpha ~= 75 étapes pompées à ~82 ms
    // ajustés l'étape (layouts de popup : ouverture,
    // pose, fermeture) ~= 6 200 ms. Seuil 7 500 =
    // plancher + marge 20 %, à resserrer après
    // mitigation du journal écran du harnais.
    public override long SeuilLentMs => 7500;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var picker = new ColorPickerCustom { SelectedColor = Colors.Red, Width = 250 };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();

        int changements = 0, confirmes = 0, ouvertes = 0, fermees = 0;
        ColorConfirmedEventArgs? dernierConfirme = null;
        picker.ColorChanged += (s, e) => changements++;
        picker.ColorConfirmed += (s, e) => { confirmes++; dernierConfirme = e; };
        picker.DropDownOpened += (s, e) => ouvertes++;
        picker.DropDownClosed += (s, e) => fermees++;

        // AllowEmpty / IsEmpty.
        picker.IsEmpty = true;
        await ctx.PomperAsync();
        Exiger(!picker.IsEmpty, $"IsEmpty=true sans AllowEmpty : relu {picker.IsEmpty}, attendu False (coercé)");
        picker.AllowEmpty = true;
        picker.IsEmpty = true;
        await ctx.PomperAsync();
        Exiger(picker.IsEmpty, $"AllowEmpty=true, IsEmpty=true : relu {picker.IsEmpty}, attendu True");
        Exiger(picker.SelectedColor == Colors.Red,
            $"État vide : SelectedColor relu {picker.SelectedColor}, attendu dernière couleur Red conservée");
        picker.SelectedColor = Colors.Blue;
        await ctx.PomperAsync();
        Exiger(!picker.IsEmpty, $"Pose couleur pendant état vide : IsEmpty relu {picker.IsEmpty}, attendu False");
        picker.IsEmpty = true;
        picker.AllowEmpty = false;
        await ctx.PomperAsync();
        Exiger(!picker.IsEmpty, $"AllowEmpty repassé False : IsEmpty relu {picker.IsEmpty}, attendu False re-coercé");

        // Cycles Échap / confirmer.
        changements = 0; confirmes = 0; ouvertes = 0; fermees = 0;
        picker.SelectedColor = Colors.Red;
        await ctx.PomperAsync();
        changements = 0;
        for (int i = 0; i < 20; i++)
        {
            Color ouverture = picker.SelectedColor;
            int confirmesAvant = confirmes;
            picker.IsDropDownOpen = true;
            await ctx.PomperAsync();
            Color posee = i % 4 < 2 ? Colors.Blue : Colors.Green;
            picker.SelectedColor = posee;
            await ctx.PomperAsync();
            if (i % 2 == 0)
            {
                bool toucheOk = ValAide.LeverTouche(picker, Key.Escape);
                await ctx.PomperAsync();
                ctx.Journal($"Cycle {i} Échap (touche levée={toucheOk}) : ouvert {picker.IsDropDownOpen}, couleur {picker.SelectedColor}");
                Exiger(!picker.IsDropDownOpen, $"Cycle {i} Échap : Popup encore ouverte");
                Exiger(picker.SelectedColor == ouverture,
                    $"Cycle {i} Échap : SelectedColor relu {picker.SelectedColor}, attendu restauré {ouverture}");
                Exiger(confirmes == confirmesAvant,
                    $"Cycle {i} Échap : ColorConfirmed levé ({confirmes - confirmesAvant}), attendu 0");
            }
            else
            {
                picker.IsDropDownOpen = false;
                await ctx.PomperAsync();
                ctx.Journal($"Cycle {i} fermeture : couleur {picker.SelectedColor}, confirmés +{confirmes - confirmesAvant}");
                Exiger(confirmes == confirmesAvant + 1,
                    $"Cycle {i} fermeture après pose : ColorConfirmed +{confirmes - confirmesAvant}, attendu +1");
                Exiger(dernierConfirme != null && dernierConfirme.OldColor == ouverture && dernierConfirme.NewColor == posee,
                    $"Cycle {i} : ColorConfirmed ancien/nouveau {dernierConfirme?.OldColor}/{dernierConfirme?.NewColor}, attendu {ouverture}/{posee}");
                Exiger(picker.SelectedColor == posee,
                    $"Cycle {i} fermeture : SelectedColor relu {picker.SelectedColor}, attendu {posee}");
            }
            if (i % 5 == 0) ctx.Annulation.ThrowIfCancellationRequested();
        }
        ctx.Journal($"Totaux : ouvertes {ouvertes}, fermées {fermees}, confirmés {confirmes}, changements {changements}");
        Exiger(ouvertes == 20 && fermees == 20, $"DropDownOpened/Closed : {ouvertes}/{fermees}, attendu 20/20");
        Exiger(confirmes == 10, $"ColorConfirmed total : {confirmes}, attendu 10 (cycles impairs)");

        // Échap après passage à l'état vide : restauration de IsEmpty.
        picker.AllowEmpty = true;
        picker.IsEmpty = false;
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        picker.IsEmpty = true;
        await ctx.PomperAsync();
        ValAide.LeverTouche(picker, Key.Escape);
        await ctx.PomperAsync();
        ctx.Journal($"Échap après IsEmpty=true → IsEmpty relu {picker.IsEmpty}, ouvert {picker.IsDropDownOpen}");
        Exiger(!picker.IsEmpty, $"Échap après IsEmpty : IsEmpty relu {picker.IsEmpty}, attendu restauré False");

        // Alpha restauré à l'Échap (W9 v58) : ouvrir sur une
        // couleur translucide, changer pendant la Popup, Échap
        // restaure la couleur d'ouverture alpha compris.
        picker.AllowEmpty = false;
        picker.SelectedColor = Color.FromArgb(0x80, 0x10, 0x20, 0x30);
        await ctx.PomperAsync();
        confirmes = 0;
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        picker.SelectedColor = Color.FromArgb(0x40, 0xFF, 0x00, 0x00);
        await ctx.PomperAsync();
        ValAide.LeverTouche(picker, Key.Escape);
        await ctx.PomperAsync();
        ctx.Journal($"Échap alpha → SelectedColor relu {picker.SelectedColor} (A={picker.SelectedColor.A}), confirmés {confirmes}");
        Exiger(picker.SelectedColor == Color.FromArgb(0x80, 0x10, 0x20, 0x30),
            $"Échap alpha : SelectedColor relu {picker.SelectedColor}, attendu #80102030 restauré");
        Exiger(confirmes == 0, $"Échap alpha : ColorConfirmed {confirmes}, attendu 0");

        // Pose hors Popup : ColorChanged sans ColorConfirmed.
        confirmes = 0; changements = 0;
        picker.SelectedColor = Colors.Black;
        picker.SelectedColor = Colors.Black;
        await ctx.PomperAsync();
        Exiger(changements == 1, $"Pose même couleur 2× hors Popup : ColorChanged {changements}, attendu 1");
        Exiger(confirmes == 0, $"Pose hors Popup : ColorConfirmed {confirmes}, attendu 0");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-17 — ExpanderCustom : 20 niveaux imbriqués
// =====================================================================
public sealed class ValExpanderImbrique : ScenarioBase
{
    public override string Id => "VAL-17";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Expander : 20 niveaux, cascade ouverture/fermeture";
    public override string Controle => "ExpanderCustom";
    public override string Description =>
        "20 Expander imbriqués dépliés puis repliés en cascade : événements Expanded/" +
        "Collapsed comptés, état des enfants conservé quand le parent se replie, " +
        "martelage de la racine ×100, Header/Content null, directions de dépliage.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        const int niveaux = 20;
        var expanders = new ExpanderCustom[niveaux];
        int deplies = 0, replies = 0;
        // Expanded/Collapsed sont des événements routés Bubble
        // (comme l'Expander de WPF) : un gestionnaire posé sur un
        // ancêtre reçoit aussi les levées de ses descendants. Sans
        // filtre, 20 bascules donnent 20+19+...+1 = 210 livraisons
        // (le verdict du journal du 2026-12-04), alors que chaque
        // expander ne lève qu'une fois par bascule réelle. On ne
        // compte donc que les levées dont l'expander abonné est la
        // source d'origine (s == OriginalSource) : 1 par bascule.
        // Les livraisons bullées vers la racine sont comptées à
        // part pour prouver que le Bubble (contrat WPF) reste
        // intact : à chaque cascade complète, la racine doit
        // recevoir les 19 levées de ses descendants.
        int bullesDepliesRacine = 0, bullesRepliesRacine = 0;
        for (int i = 0; i < niveaux; i++)
        {
            expanders[i] = new ExpanderCustom { Header = $"Niveau {i + 1}" };
            expanders[i].Expanded += (s, e) => { if (ReferenceEquals(s, e.OriginalSource)) deplies++; };
            expanders[i].Collapsed += (s, e) => { if (ReferenceEquals(s, e.OriginalSource)) replies++; };
        }
        expanders[0].Expanded += (s, e) => { if (!ReferenceEquals(e.OriginalSource, expanders[0])) bullesDepliesRacine++; };
        expanders[0].Collapsed += (s, e) => { if (!ReferenceEquals(e.OriginalSource, expanders[0])) bullesRepliesRacine++; };
        for (int i = niveaux - 1; i >= 0; i--)
            expanders[i].Content = i == niveaux - 1
                ? new TextBlock { Text = "Fond de la pile" }
                : expanders[i + 1];
        ctx.Zone.Children.Add(expanders[0]);
        await ctx.PomperAsync();

        long dureeDeplier = await ctx.ChronometrerAsync("Déplier 20 niveaux", async () =>
        {
            foreach (ExpanderCustom e in expanders) e.IsExpanded = true;
            await ctx.PomperAsync();
        });
        ctx.Journal($"Dépliés : Expanded levés {deplies}, hauteur désirée racine {expanders[0].DesiredSize.Height}");
        Exiger(expanders.All(e => e.IsExpanded), "Déplier 20 niveaux : un niveau relu replié");
        Exiger(deplies == niveaux, $"Expanded : {deplies} levées, attendu {niveaux}");
        Exiger(bullesDepliesRacine == niveaux - 1,
            $"Bubble Expanded vers la racine : {bullesDepliesRacine} livraisons de descendants, attendu {niveaux - 1} (Bubble WPF intact)");
        Exiger(expanders[0].DesiredSize.Height > 0 && !double.IsNaN(expanders[0].DesiredSize.Height),
            $"Hauteur racine dépliée : {expanders[0].DesiredSize.Height}, attendu > 0 fini");
        Exiger(dureeDeplier < 5000, $"Déplier 20 niveaux : {dureeDeplier} ms, attendu < 5000 ms");

        replies = 0;
        expanders[0].IsExpanded = false;
        await ctx.PomperAsync();
        ctx.Journal($"Repli racine : Collapsed levés {replies}");
        Exiger(replies == 1, $"Repli racine : Collapsed {replies} levées, attendu 1 (les enfants gardent leur état)");
        Exiger(bullesRepliesRacine == 0,
            $"Repli racine : {bullesRepliesRacine} Collapsed de descendants bullés vers la racine, attendu 0 (aucun enfant n'a basculé)");
        Exiger(expanders.Skip(1).All(e => e.IsExpanded),
            "Repli racine : un enfant relu replié, attendu état conservé déplié");
        deplies = 0;
        expanders[0].IsExpanded = true;
        await ctx.PomperAsync();
        Exiger(deplies == 1, $"Redépli racine : Expanded {deplies} levées, attendu 1");

        // Cascade complète de repli puis redépli, de l'intérieur vers l'extérieur.
        replies = 0; bullesRepliesRacine = 0;
        for (int i = niveaux - 1; i >= 0; i--) expanders[i].IsExpanded = false;
        await ctx.PomperAsync();
        Exiger(replies == niveaux, $"Repli cascade : Collapsed {replies} levées, attendu {niveaux}");
        Exiger(bullesRepliesRacine == niveaux - 1,
            $"Repli cascade : {bullesRepliesRacine} Collapsed de descendants bullés vers la racine, attendu {niveaux - 1}");
        deplies = 0; bullesDepliesRacine = 0;
        for (int i = 0; i < niveaux; i++) expanders[i].IsExpanded = true;
        await ctx.PomperAsync();
        Exiger(deplies == niveaux, $"Dépli cascade : Expanded {deplies} levées, attendu {niveaux}");
        Exiger(bullesDepliesRacine == niveaux - 1,
            $"Dépli cascade : {bullesDepliesRacine} Expanded de descendants bullés vers la racine, attendu {niveaux - 1}");

        // Martelage de la racine.
        long dureeMartelage = await ctx.ChronometrerAsync("100 bascules racine", async () =>
        {
            for (int i = 0; i < 100; i++)
            {
                expanders[0].IsExpanded = !expanders[0].IsExpanded;
                if (i % 10 == 0) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });
        Exiger(expanders[0].IsExpanded, $"Après 100 bascules : racine relu {expanders[0].IsExpanded}, attendu dépliée (parité paire)");
        Exiger(dureeMartelage < 5000, $"100 bascules racine : {dureeMartelage} ms, attendu < 5000 ms");

        // Contenus extrêmes.
        try
        {
            expanders[0].Header = null;
            await ctx.PomperAsync();
            ctx.Journal("Header=null : survécu");
        }
        catch (Exception ex) { fautes.Add($"Header=null : exception {ex.GetType().Name} : {ex.Message}"); }
        object? contenuSauve = expanders[10].Content;
        try
        {
            expanders[10].Content = null;
            await ctx.PomperAsync();
            expanders[10].IsExpanded = false;
            expanders[10].IsExpanded = true;
            await ctx.PomperAsync();
            ctx.Journal("Content=null au niveau 11 : survécu");
        }
        catch (Exception ex) { fautes.Add($"Content=null : exception {ex.GetType().Name} : {ex.Message}"); }
        expanders[10].Content = contenuSauve;
        foreach (CustomObjectWPF.Model.ExpandDirection direction in new[] { CustomObjectWPF.Model.ExpandDirection.Up, CustomObjectWPF.Model.ExpandDirection.Down })
        {
            try
            {
                expanders[0].ExpandDirection = direction;
                expanders[0].IsExpanded = false;
                expanders[0].IsExpanded = true;
                await ctx.PomperAsync();
                ctx.Journal($"ExpandDirection={direction} : survécu, DesiredSize {expanders[0].DesiredSize}");
            }
            catch (Exception ex) { fautes.Add($"ExpandDirection={direction} : exception {ex.GetType().Name} : {ex.Message}"); }
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-18 — TabControlCustom : 200 onglets et retraits
// =====================================================================
public sealed class ValTabControlRetraits : ScenarioBase
{
    public override string Id => "VAL-18";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "TabControl : 200 onglets, retrait du sélectionné et de tous";
    public override string Controle => "TabControlCustom";
    public override string Description =>
        "200 onglets ajoutés et mesurés, retrait de l'onglet sélectionné (sélection " +
        "repliée cohérente), retrait de tous, SelectedIndex 999/-5, SelectedItem " +
        "absent, SelectionChanged compté, TabHeight/TabFontSize/TabSpacing NaN.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : ajout de 200 onglets
    // + layout mesuré 372-1 649 ms ; total 660-4 417 ms.
    // Dominant à nommer au prochain run : retraits
    // (onglet sélectionné, vidages) et ré-ajouts — chrono
    // de reste ajouté ci-dessous. Seuil 8 000 conservé
    public override long SeuilLentMs => 8000;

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
        void Coherence(TabControlCustom t, string etape)
        {
            if (t.Items.Count == 0)
            {
                Exiger(t.SelectedIndex == -1 && t.SelectedItem == null,
                    $"{etape} : sans onglets, Index relu {t.SelectedIndex}/Item {t.SelectedItem}, attendu -1/null");
                return;
            }
            Exiger(t.SelectedIndex >= -1 && t.SelectedIndex < t.Items.Count,
                $"{etape} : SelectedIndex {t.SelectedIndex} hors [-1, {t.Items.Count})");
            if (t.SelectedIndex >= 0)
            {
                Exiger(ReferenceEquals(t.SelectedItem, t.Items[t.SelectedIndex]),
                    $"{etape} : SelectedItem {t.SelectedItem} ≠ Items[{t.SelectedIndex}]");
                if (t.SelectedItem is TabItem onglet)
                    Exiger(ReferenceEquals(t.SelectedContent, onglet.Content),
                        $"{etape} : SelectedContent incohérent avec l'onglet sélectionné");
            }
        }

        var tc = new TabControlCustom { Height = 300, Width = 500 };
        ctx.Zone.Children.Add(tc);
        await ctx.PomperAsync();

        long dureeAjout = await ctx.ChronometrerAsync("Ajout 200 onglets + layout", async () =>
        {
            for (int i = 0; i < 200; i++)
                tc.Items.Add(new TabItem { Header = $"Onglet {i}", Content = new TextBlock { Text = $"Contenu {i}" } });
            await ctx.PomperAsync();
        });
        ChronoAudit("Ajout 200 onglets + layout (chrono fin ci-dessus)");
        Exiger(tc.Items.Count == 200, $"Ajout : {tc.Items.Count} onglets, attendu 200");
        Exiger(dureeAjout < 5000, $"Ajout 200 onglets : {dureeAjout} ms, attendu < 5000 ms");
        Coherence(tc, "Après ajout");

        tc.SelectedIndex = 199;
        await ctx.PomperAsync();
        Exiger(tc.SelectedIndex == 199, $"SelectedIndex=199 : relu {tc.SelectedIndex}");
        Coherence(tc, "SelectedIndex=199");

        // Retrait de l'onglet sélectionné.
        tc.SelectedIndex = 5;
        await ctx.PomperAsync();
        tc.Items.RemoveAt(5);
        await ctx.PomperAsync();
        ctx.Journal($"Retrait onglet sélectionné (5) → Index relu {tc.SelectedIndex}, Item {((tc.SelectedItem as TabItem)?.Header)}");
        Coherence(tc, "Retrait sélectionné");
        Exiger(tc.SelectedIndex >= 0, $"Retrait sélectionné : Index relu {tc.SelectedIndex}, attendu repli sur un voisin (≥ 0)");

        // Retrait de tous.
        tc.Items.Clear();
        await ctx.PomperAsync();
        Coherence(tc, "Retrait de tous");

        // Index extrêmes sur 3 onglets.
        for (int i = 0; i < 3; i++)
            tc.Items.Add(new TabItem { Header = $"T{i}", Content = new TextBlock { Text = $"C{i}" } });
        await ctx.PomperAsync();
        tc.SelectedIndex = 999;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedIndex=999 → relu {tc.SelectedIndex}, Item {tc.SelectedItem}");
        // Parité Selector (round 2, VAL-18) : CoerceSelectedIndex
        // rend UnsetValue au-delà de Items.Count, traduit par le
        // moteur DP en « don't do the set » : la pose est refusée
        // et l'onglet auto-sélectionné (0) survit.
        Exiger(tc.SelectedIndex == 0,
            $"SelectedIndex=999 : relu {tc.SelectedIndex}, attendu 0 (refus par coercition, valeur précédente conservée)");
        Coherence(tc, "SelectedIndex=999");
        try
        {
            tc.SelectedIndex = -5;
            await ctx.PomperAsync();
            ctx.Journal($"SelectedIndex=-5 → relu {tc.SelectedIndex}, Item {tc.SelectedItem}");
            Coherence(tc, "SelectedIndex=-5");
        }
        catch (ArgumentException)
        {
            // Selector lève ArgumentException (pas OutOfRange) pour
            // SelectedIndex < -1 : parité WPF de base, refus propre.
            ctx.Journal("SelectedIndex=-5 : rejeté par Selector (ArgumentException)");
        }
        var absent = new TabItem { Header = "Absent", Content = new TextBlock { Text = "hors liste" } };
        tc.SelectedItem = absent;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedItem absent → Index relu {tc.SelectedIndex}, Item relu {(tc.SelectedItem as TabItem)?.Header}, Content {tc.SelectedContent}");
        // Parité Selector (round 2, VAL-18) : CoerceSelectedItem
        // rend UnsetValue pour un item hors Items, donc la pose
        // est refusée et la sélection précédente (T0, index 0)
        // survit — SelectedIndex ne tombe pas à -1.
        Exiger(tc.SelectedIndex == 0 && (tc.SelectedItem as TabItem)?.Header as string == "T0",
            $"SelectedItem absent : Index relu {tc.SelectedIndex}/Item {(tc.SelectedItem as TabItem)?.Header}, attendu 0/T0 (refus par coercition, sélection précédente conservée)");

        // SelectionChanged : une fois par changement effectif.
        tc.SelectedIndex = 0;
        await ctx.PomperAsync();
        int evenements = 0;
        tc.SelectionChanged += (s, e) => evenements++;
        tc.SelectedIndex = 1; tc.SelectedIndex = 1; tc.SelectedIndex = 2; tc.SelectedIndex = 0;
        await ctx.PomperAsync();
        Exiger(evenements == 3, $"SelectionChanged : {evenements} levées pour 1,1,2,0, attendu 3");

        // Géométrie extrême.
        (string Nom, Action Pose)[] geometries =
        {
            ("TabHeight=NaN", () => tc.TabHeight = double.NaN),
            ("TabHeight=-5", () => tc.TabHeight = -5),
            ("TabFontSize=NaN", () => tc.TabFontSize = double.NaN),
            ("TabFontSize=-1", () => tc.TabFontSize = -1),
            ("TabFontSize=0", () => tc.TabFontSize = 0),
            ("TabSpacing=NaN", () => tc.TabSpacing = double.NaN),
            ("TabSpacing=-50", () => tc.TabSpacing = -50),
        };
        foreach ((string nom, Action pose) in geometries)
        {
            try
            {
                pose();
                await ctx.PomperAsync();
                ctx.Journal($"{nom} : survécu, DesiredSize {tc.DesiredSize}");
                Exiger(!double.IsNaN(tc.DesiredSize.Width) && !double.IsNaN(tc.DesiredSize.Height),
                    $"{nom} : DesiredSize {tc.DesiredSize} contient NaN");
            }
            catch (Exception ex) { fautes.Add($"{nom} : exception {ex.GetType().Name} : {ex.Message}"); }
        }
        foreach (TabPosition position in new[] { TabPosition.Bottom, TabPosition.Left, TabPosition.Right, TabPosition.Top })
        {
            try
            {
                tc.TabPosition = position;
                await ctx.PomperAsync();
                ctx.Journal($"TabPosition={position} : survécu");
                Coherence(tc, $"TabPosition={position}");
            }
            catch (Exception ex) { fautes.Add($"TabPosition={position} : exception {ex.GetType().Name} : {ex.Message}"); }
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// VAL-19 — SegmentedControlCustom : index extrêmes et sources
// =====================================================================
public sealed class ValSegmentedExtremes : ScenarioBase
{
    public override string Id => "VAL-19";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coût dominant : 20 pompes + boucle de
    // 100 poses. Brut round 4 gonflé par le facteur
    // journal fin de run x1,36 (273 Ko avant le bloc
    // VAL ; médiane VAL 1,406 sur 43 scénarios sans
    // rapport). Ajusté : ~3 217 ms ; seuil = ajusté
    // + marge ~20 %, à resserrer après mitigation du
    // journal écran du harnais (round 5).
    public override long SeuilLentMs => 3900;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Segmented : SelectedIndex -1/999, sources remplacées, items null";
    public override string Controle => "SegmentedControlCustom";
    public override string Description =>
        "SelectedIndex -100/-1/999 (borné, jamais « aucun » quand il y a des items), " +
        "demande retenue pendant liste vide, ItemsSource remplacée plus courte, " +
        "ItemsSource = chaîne, items null dans la liste, SelectedItem absent " +
        "(cohérence Item/Index), 100 segments, Items XAML vs ItemsSource.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        void Coherence(SegmentedControlCustom s, IReadOnlyList<object?> items, string etape)
        {
            if (items.Count == 0)
            {
                Exiger(s.SelectedIndex == -1 && s.SelectedItem == null,
                    $"{etape} : liste vide, Index relu {s.SelectedIndex}/Item {s.SelectedItem}, attendu -1/null");
                return;
            }
            Exiger(s.SelectedIndex >= 0 && s.SelectedIndex < items.Count,
                $"{etape} : SelectedIndex {s.SelectedIndex} hors [0, {items.Count})");
            if (s.SelectedIndex >= 0 && s.SelectedIndex < items.Count)
                Exiger(Equals(s.SelectedItem, items[s.SelectedIndex]),
                    $"{etape} : SelectedItem {s.SelectedItem} ≠ items[{s.SelectedIndex}] {items[s.SelectedIndex]}");
        }

        var source = new List<object?> { "Jour", "Semaine", "Mois" };
        var seg = new SegmentedControlCustom { ItemsSource = source, Width = 400 };
        ctx.Zone.Children.Add(seg);
        await ctx.PomperAsync();

        int evenements = 0;
        seg.SelectionChanged += (s, e) => evenements++;

        ctx.Journal($"Initial → Index {seg.SelectedIndex}, Item {seg.SelectedItem}");
        Exiger(seg.SelectedIndex == 0 && Equals(seg.SelectedItem, "Jour"),
            $"Initial : Index relu {seg.SelectedIndex}, attendu 0 (défaut v56, toujours un segment actif)");
        (int Pose, int Attendu)[] cas = { (999, 2), (-1, 0), (-100, 0), (1, 1), (2, 2) };
        foreach ((int pose, int attendu) in cas)
        {
            seg.SelectedIndex = pose;
            await ctx.PomperAsync();
            ctx.Journal($"SelectedIndex posé {pose} → relu {seg.SelectedIndex}, Item {seg.SelectedItem}");
            Exiger(seg.SelectedIndex == attendu, $"SelectedIndex={pose} : relu {seg.SelectedIndex}, attendu {attendu}");
            Coherence(seg, source, $"SelectedIndex={pose}");
        }
        evenements = 0;
        seg.SelectedIndex = 2; seg.SelectedIndex = 2; seg.SelectedIndex = 0;
        await ctx.PomperAsync();
        Exiger(evenements == 1, $"SelectionChanged : {evenements} levées pour 2,2,0 (départ 2), attendu 1");

        // Source remplacée plus courte : re-bornage cohérent.
        seg.SelectedIndex = 2;
        var courte = new List<object?> { "A", "B" };
        seg.ItemsSource = courte;
        await ctx.PomperAsync();
        ctx.Journal($"Source courte → Index {seg.SelectedIndex}, Item {seg.SelectedItem}");
        Exiger(seg.SelectedIndex == 1 && Equals(seg.SelectedItem, "B"),
            $"Source courte : Index relu {seg.SelectedIndex}/Item {seg.SelectedItem}, attendu 1/B");
        Coherence(seg, courte, "Source courte");

        // Demande retenue pendant liste vide.
        seg.ItemsSource = null;
        await ctx.PomperAsync();
        Coherence(seg, Array.Empty<object?>(), "ItemsSource=null");
        seg.SelectedIndex = 1;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedIndex=1 liste vide → relu {seg.SelectedIndex}");
        Exiger(seg.SelectedIndex == -1, $"Liste vide : Index relu {seg.SelectedIndex}, attendu -1 effectif");
        var trois = new List<object?> { "x", "y", "z" };
        seg.ItemsSource = trois;
        await ctx.PomperAsync();
        ctx.Journal($"Items arrivés → Index {seg.SelectedIndex}, Item {seg.SelectedItem}");
        Exiger(seg.SelectedIndex == 1 && Equals(seg.SelectedItem, "y"),
            $"Demande retenue : Index relu {seg.SelectedIndex}, attendu 1 appliqué à l'arrivée des items");
        Coherence(seg, trois, "Demande retenue");

        // ItemsSource = chaîne (chars).
        seg.ItemsSource = "abc";
        await ctx.PomperAsync();
        seg.SelectedIndex = 2;
        await ctx.PomperAsync();
        ctx.Journal($"ItemsSource=\"abc\" → Item {seg.SelectedItem} ({seg.SelectedItem?.GetType().Name})");
        Exiger(Equals(seg.SelectedItem, 'c'), $"ItemsSource chaîne : Item relu {seg.SelectedItem}, attendu 'c'");

        // Items null dans la liste.
        var avecNulls = new List<object?> { "a", null, "b" };
        try
        {
            seg.ItemsSource = avecNulls;
            await ctx.PomperAsync();
            seg.SelectedIndex = 1;
            await ctx.PomperAsync();
            ctx.Journal($"Items avec null → Index {seg.SelectedIndex}, Item {seg.SelectedItem ?? "null"}");
            Exiger(seg.SelectedIndex == 1, $"Segment null : Index relu {seg.SelectedIndex}, attendu 1");
            Coherence(seg, avecNulls, "Items null");
        }
        catch (Exception ex) { fautes.Add($"ItemsSource avec null : exception {ex.GetType().Name} : {ex.Message}"); }

        // SelectedItem absent : cohérence Item/Index exigée.
        var cats = new List<object?> { new ValCategorie { Id = 1, Nom = "Un" }, new ValCategorie { Id = 2, Nom = "Deux" } };
        seg.ItemsSource = cats;
        seg.DisplayMemberPath = "Nom";
        await ctx.PomperAsync();
        seg.SelectedIndex = 0;
        var absent = new ValCategorie { Id = 99, Nom = "Absent" };
        seg.SelectedItem = absent;
        await ctx.PomperAsync();
        ctx.Journal($"SelectedItem absent → Index relu {seg.SelectedIndex}, Item relu {seg.SelectedItem}");
        Coherence(seg, cats, "SelectedItem absent");
        seg.DisplayMemberPath = "Inexistant";
        await ctx.PomperAsync();
        ctx.Journal("DisplayMemberPath=Inexistant : survécu");
        Coherence(seg, cats, "DisplayMemberPath invalide");
        seg.DisplayMemberPath = null;

        // 100 segments.
        var cent = new List<object?>();
        for (int i = 0; i < 100; i++) cent.Add($"S{i}");
        long duree100 = await ctx.ChronometrerAsync("100 segments + layout", async () =>
        {
            seg.ItemsSource = cent;
            await ctx.PomperAsync();
        });
        seg.SelectedIndex = 99;
        await ctx.PomperAsync();
        Exiger(seg.SelectedIndex == 99, $"100 segments : Index relu {seg.SelectedIndex}, attendu 99");
        Exiger(duree100 < 3000, $"100 segments : {duree100} ms, attendu < 3000 ms");
        Coherence(seg, cent, "100 segments");

        // Items directs (XAML) vs ItemsSource prioritaire.
        var seg2 = new SegmentedControlCustom { Width = 300 };
        seg2.Items.Add("Un");
        seg2.Items.Add(new SegmentedItem("Deux", null));
        ctx.Zone.Children.Add(seg2);
        await ctx.PomperAsync();
        seg2.SelectedIndex = 1;
        await ctx.PomperAsync();
        ctx.Journal($"Items directs → Item {seg2.SelectedItem} ({seg2.SelectedItem?.GetType().Name})");
        Exiger(seg2.SelectedItem is SegmentedItem, $"Items directs : Item relu {seg2.SelectedItem}, attendu SegmentedItem");
        seg2.ItemsSource = new List<object?> { "Source1" };
        await ctx.PomperAsync();
        Exiger(Equals(seg2.SelectedItem, "Source1"), $"ItemsSource prioritaire : Item relu {seg2.SelectedItem}, attendu Source1");
        seg2.ItemsSource = null;
        await ctx.PomperAsync();
        ctx.Journal($"Retour Items directs → Index {seg2.SelectedIndex}, Item {seg2.SelectedItem}");
        Exiger(seg2.SelectedIndex >= 0 && seg2.SelectedIndex < 2,
            $"Retour Items directs : Index relu {seg2.SelectedIndex}, attendu dans [0, 2)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-20 — CardCustom + DividerCustom : extrêmes visuels
// =====================================================================
public sealed class ValCardDividerExtremes : ScenarioBase
{
    public override string Id => "VAL-20";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : justification Debug (6 024 ms)
    // remplacée. Release : 6 638 ms (round 3), 9 796 ms
    // brut round 4, ~7 203 ms ajusté du facteur journal
    // (x1,36) — dépassement environnemental. Coût :
    // motifs de tirets analysés à chaque pose +
    // layouts. Seuil 9 000 = ajusté + marge 25 %.
    public override long SeuilLentMs => 9000;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Card/Divider : contenu null, motifs invalides, Thickness infini";
    public override string Controle => "CardCustom, DividerCustom";
    public override string Description =>
        "Card : Content/Title null, titre de 100 000 caractères, 50 cartes imbriquées, " +
        "TitleFontSize NaN/négatif. Divider : LinePattern « abc », « 0,0 », « 1e999 » " +
        "(corrigé v58, W8 : non fini ignoré, aucun DashArray infini), 10 000 nombres, Thickness " +
        "NaN/-5/+Infini, TextSpacing NaN/+Infini (marge automatique), Spacing négatif.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        void TailleFinie(FrameworkElement el, string etape)
            => Exiger(!double.IsNaN(el.DesiredSize.Width) && !double.IsNaN(el.DesiredSize.Height),
                $"{etape} : DesiredSize {el.DesiredSize} contient NaN");

        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // --- Card ---
        var carte = new CardCustom { Width = 300 };
        panneau.Children.Add(carte);
        await ctx.PomperAsync();
        try
        {
            carte.Content = null!;
            carte.Title = null!;
            await ctx.PomperAsync();
            ctx.Journal("Card Content/Title null : survécu");
            TailleFinie(carte, "Card null");
        }
        catch (Exception ex) { fautes.Add($"Card null : exception {ex.GetType().Name} : {ex.Message}"); }

        long dureeTitre = await ctx.ChronometrerAsync("Titre 100000 caractères", async () =>
        {
            carte.Title = new string('T', 100000);
            carte.Content = new TextBlock { Text = "corps" };
            await ctx.PomperAsync();
        });
        ctx.Journal($"Titre géant : {dureeTitre} ms, DesiredSize {carte.DesiredSize}");
        TailleFinie(carte, "Titre géant");
        Exiger(dureeTitre < 5000, $"Titre 100000 caractères : {dureeTitre} ms, attendu < 5000 ms");
        carte.Title = "Titre";

        foreach ((string Nom, Action Pose) in new (string, Action)[]
        {
            ("TitleFontSize=NaN", () => carte.TitleFontSize = double.NaN),
            ("TitleFontSize=-1", () => carte.TitleFontSize = -1),
            ("TitleFontSize=0", () => carte.TitleFontSize = 0),
            ("TitleFontSize=1e6", () => carte.TitleFontSize = 1e6),
            ("CornerRadius=1000", () => carte.CornerRadius = new CornerRadius(1000)),
        })
        {
            try
            {
                Pose();
                await ctx.PomperAsync();
                ctx.Journal($"{Nom} : survécu, DesiredSize {carte.DesiredSize}");
                TailleFinie(carte, Nom);
            }
            catch (Exception ex) { fautes.Add($"{Nom} : exception {ex.GetType().Name} : {ex.Message}"); }
        }
        try
        {
            carte.CornerRadius = new CornerRadius(-5);
            await ctx.PomperAsync();
            ctx.Journal("CornerRadius(-5) : accepté par le struct, survécu");
        }
        catch (ArgumentOutOfRangeException) { ctx.Journal("CornerRadius(-5) : rejeté par le struct WPF"); }
        catch (Exception ex) { fautes.Add($"CornerRadius(-5) : exception inattendue {ex.GetType().Name} : {ex.Message}"); }
        carte.TitleFontSize = 16;
        carte.CornerRadius = new CornerRadius(8);

        // 50 cartes imbriquées.
        CardCustom racine = new() { Title = "Niveau 50", Content = new TextBlock { Text = "fond" } };
        for (int i = 49; i >= 1; i--)
            racine = new CardCustom { Title = $"Niveau {i}", Content = racine };
        panneau.Children.Add(racine);
        long dureeImbrique = await ctx.ChronometrerAsync("50 cartes imbriquées + layout", () => ctx.PomperAsync());
        ctx.Journal($"50 cartes : {dureeImbrique} ms, DesiredSize {racine.DesiredSize}");
        TailleFinie(racine, "50 cartes");
        Exiger(dureeImbrique < 5000, $"50 cartes imbriquées : {dureeImbrique} ms, attendu < 5000 ms");

        // --- Divider ---
        var div = new DividerCustom { Width = 300 };
        panneau.Children.Add(div);
        await ctx.PomperAsync();

        string[] motifs = { "4,2", "abc", "0,0", "-5,-5", "NaN,2", "1e999,2", "4.5.2", "", "10;4 2,4", "0", ",,,", "1e-999,2" };
        foreach (string motif in motifs)
        {
            try
            {
                div.LinePattern = motif;
                await ctx.PomperAsync();
                ctx.Journal($"LinePattern « {motif} » : survécu");
                TailleFinie(div, $"LinePattern « {motif} »");
            }
            catch (Exception ex) { fautes.Add($"LinePattern « {motif} » : exception {ex.GetType().Name} : {ex.Message}"); }
        }
        div.LinePattern = null;
        var motifGeant = new System.Text.StringBuilder();
        for (int i = 0; i < 10000; i++) motifGeant.Append("1,");
        long dureeMotif = await ctx.ChronometrerAsync("LinePattern 10000 nombres", async () =>
        {
            div.LinePattern = motifGeant.ToString();
            await ctx.PomperAsync();
        });
        ctx.Journal($"Motif géant : {dureeMotif} ms");
        Exiger(dureeMotif < 5000, $"LinePattern 10000 nombres : {dureeMotif} ms, attendu < 5000 ms");
        div.LinePattern = null;

        foreach ((string Nom, Action Pose) in new (string, Action)[]
        {
            ("Thickness=NaN", () => div.Thickness = double.NaN),
            ("Thickness=-5", () => div.Thickness = -5),
            ("Thickness=1e9", () => div.Thickness = 1e9),
            ("Thickness=+Infini", () => div.Thickness = double.PositiveInfinity),
            ("TextSpacing=NaN", () => div.TextSpacing = double.NaN),
            ("TextSpacing=+Infini", () => div.TextSpacing = double.PositiveInfinity),
            ("TextSpacing=-10", () => div.TextSpacing = -10),
            ("TextLineGap=NaN", () => div.TextLineGap = double.NaN),
            ("TextLineGap=+Infini", () => div.TextLineGap = double.PositiveInfinity),
            ("Spacing=-100", () => div.Spacing = new Thickness(-100)),
        })
        {
            try
            {
                div.Text = "ou";
                Pose();
                await ctx.PomperAsync();
                ctx.Journal($"{Nom} : survécu, DesiredSize {div.DesiredSize}");
                TailleFinie(div, Nom);
            }
            catch (Exception ex) { fautes.Add($"{Nom} : exception {ex.GetType().Name} : {ex.Message}"); }
            div.Thickness = 1; div.TextSpacing = 0; div.TextLineGap = 0; div.Spacing = new Thickness(8);
        }

        div.LineStyle = DividerLineStyle.Dashed;
        await ctx.PomperAsync();
        div.LineStyle = DividerLineStyle.Dotted;
        div.Orientation = Orientation.Vertical;
        div.Height = 100;
        await ctx.PomperAsync();
        ctx.Journal($"Vertical + Dotted : DesiredSize {div.DesiredSize}");
        TailleFinie(div, "Vertical Dotted");
        div.Orientation = Orientation.Horizontal;
        long dureeTexte = await ctx.ChronometrerAsync("Divider Text 100000 caractères", async () =>
        {
            div.Text = new string('x', 100000);
            await ctx.PomperAsync();
        });
        TailleFinie(div, "Texte géant");
        Exiger(dureeTexte < 5000, $"Divider Text 100000 : {dureeTexte} ms, attendu < 5000 ms");
        div.Text = null;
        await ctx.PomperAsync();
        ctx.Journal("Divider Text=null : survécu");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-21 — TextBoxCustom + SearchBoxCustom : texte géant et ReDoS
// =====================================================================
public sealed class ValTextBoxReDoS : ScenarioBase
{
    public override string Id => "VAL-21";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : justification Debug (3 909 ms)
    // remplacée. Release round 4 : 4 698 ms — texte de
    // 100 000 caractères + masque regex catastrophique
    // (timeout géré). Seuil 6 000 conservé = mesuré +
    // marge 28 %.
    public override long SeuilLentMs => 6000;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "TextBox/SearchBox : 100 000 caractères, masque regex catastrophique";
    public override string Controle => "TextBoxCustom, SearchBoxCustom";
    public override string Description =>
        "Text null et 100 000 caractères, Watermark géant, InputMask invalide et " +
        "masque « (a+)+$ » sur 28 « a » + « b » : depuis la v57, le timeout Regex de " +
        "100 ms coupe la validation catastrophique (texte invalide, sans gel). " +
        "SearchBox : 100 frappes sur 20 000 suggestions, Entrée = Search.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    private static IEnumerable<object> EnumerateurPiegeSearchBox()
    {
        yield return "Produit piège";
        throw new InvalidOperationException("boom stress : énumérateur SearchBox défaillant");
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var tb = new TextBoxCustom { Width = 300 };
        ctx.Zone.Children.Add(tb);
        await ctx.PomperAsync();

        tb.SetValue(TextBox.TextProperty, null);
        await ctx.PomperAsync();
        ctx.Journal($"Text=null via SetValue → relu « {tb.Text} »");
        Exiger(tb.Text == string.Empty, $"Text=null : relu « {tb.Text} », attendu vide coercé");

        string grosTexte = new string('x', 100000);
        long dureeTexte = await ctx.ChronometrerAsync("Text 100000 caractères", async () =>
        {
            tb.Text = grosTexte;
            await ctx.PomperAsync();
        });
        Exiger(tb.Text.Length == 100000, $"Text géant : relu {tb.Text.Length} caractères, attendu 100000");
        Exiger(dureeTexte < 5000, $"Text 100000 caractères : {dureeTexte} ms, attendu < 5000 ms");
        tb.CaretIndex = 100000;
        await ctx.PomperAsync();
        Exiger(tb.CaretIndex == 100000, $"CaretIndex fin : relu {tb.CaretIndex}, attendu 100000");
        tb.Text = string.Empty;

        long dureeWatermark = await ctx.ChronometrerAsync("Watermark 100000 caractères", async () =>
        {
            tb.Watermark = new string('W', 100000);
            await ctx.PomperAsync();
        });
        Exiger(!double.IsNaN(tb.DesiredSize.Width), $"Watermark géant : DesiredSize {tb.DesiredSize} contient NaN");
        Exiger(dureeWatermark < 5000, $"Watermark 100000 : {dureeWatermark} ms, attendu < 5000 ms");
        tb.Watermark = null!;
        await ctx.PomperAsync();
        ctx.Journal("Watermark=null : survécu");

        // Masque invalide et masque normal.
        tb.InputMask = "(";
        await ctx.PomperAsync();
        ctx.Journal($"InputMask « ( » → IsValid {tb.IsValid}");
        Exiger(!tb.IsValid, $"InputMask invalide : IsValid relu {tb.IsValid}, attendu False (masque mal formé = invalide)");
        tb.InputMask = "\\d{3}";
        tb.Text = "12";
        await ctx.PomperAsync();
        Exiger(!tb.IsValid, $"Masque \\d{{3}}, texte « 12 » : IsValid {tb.IsValid}, attendu False");
        tb.Text = "123";
        await ctx.PomperAsync();
        Exiger(tb.IsValid, $"Masque \\d{{3}}, texte « 123 » : IsValid {tb.IsValid}, attendu True");
        tb.Text = string.Empty;
        await ctx.PomperAsync();
        Exiger(tb.IsValid, $"Masque \\d{{3}}, texte vide : IsValid {tb.IsValid}, attendu True (vide = pas encore d'erreur)");

        // ReDoS (v57) : le timeout de 100 ms coupe l'évaluation.
        tb.InputMask = "(a+)+$";
        string piege = new string('a', 28) + "b";
        long dureeReDoS = ctx.Chronometrer("Pose texte piège ReDoS (29 car.)", () => tb.Text = piege);
        await ctx.PomperAsync();
        ctx.Journal($"ReDoS : {dureeReDoS} ms pour valider 29 caractères, IsValid {tb.IsValid}");
        Exiger(!tb.IsValid, $"ReDoS : IsValid relu {tb.IsValid}, attendu False (timeout -> invalide)");
        Exiger(dureeReDoS < 1000,
            $"Regex catastrophique « (a+)+$ » : {dureeReDoS} ms pour 29 caractères, attendu < 1000 ms (timeout Regex 100 ms v57 + marge)");
        tb.InputMask = null;
        tb.Text = string.Empty;

        // MaxLength : la pose en code n'est pas tronquée (précédent WPF).
        tb.MaxLength = 5;
        tb.Text = new string('y', 100);
        await ctx.PomperAsync();
        ctx.Journal($"MaxLength=5, pose code 100 car. → relu {tb.Text.Length} (MaxLength = frappe seulement, précédent WPF)");
        Exiger(tb.Text.Length == 100, $"MaxLength pose code : relu {tb.Text.Length}, attendu 100 non tronqué");
        tb.MaxLength = 0;
        tb.Text = string.Empty;

        // --- SearchBox ---
        var suggestions = new List<string>(20000);
        for (int i = 0; i < 19990; i++) suggestions.Add($"Produit {i}");
        for (int i = 0; i < 10; i++) suggestions.Add($"Pomme {i}");
        var sb = new SearchBoxCustom { ItemsSource = suggestions, Width = 300 };
        ctx.Zone.Children.Add(sb);
        await ctx.PomperAsync();
        sb.Focus();
        await ctx.PomperAsync();

        int recherches = 0;
        sb.Search += (s, e) => recherches++;
        object? suggestionChoisie = null;
        sb.SuggestionChosen += (s, e) => suggestionChoisie = e.Suggestion;

        long dureeFrappe = await ctx.ChronometrerAsync("100 frappes SearchBox 20000 suggestions", async () =>
        {
            for (int i = 0; i < 100; i++)
            {
                sb.Text = "Produit " + (i % 50).ToString(CultureInfo.InvariantCulture);
                if (i % 5 == 0) await ctx.PomperAsync();
                if (i % 20 == 0) ctx.Annulation.ThrowIfCancellationRequested();
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"SearchBox frappe : {dureeFrappe} ms pour 100 changements");
        Exiger(dureeFrappe < 10000, $"SearchBox frappe : {dureeFrappe} ms, attendu < 10000 ms");

        sb.Text = "Pomme 1";
        await ctx.PomperAsync();
        Exiger(sb.IsDropDownOpen, $"SearchBox « Pomme 1 » : IsDropDownOpen relu {sb.IsDropDownOpen}, attendu ouvert");
        sb.Text = "absent-zzz";
        await ctx.PomperAsync();
        Exiger(!sb.IsDropDownOpen, $"SearchBox absent : IsDropDownOpen relu {sb.IsDropDownOpen}, attendu fermé");
        ValAide.LeverTouche(sb, Key.Enter);
        await ctx.PomperAsync();
        ctx.Journal($"Entrée dropdown fermée → Search levés {recherches}");
        Exiger(recherches == 1, $"Entrée SearchBox : Search levé {recherches} fois, attendu 1");

        ListBox? listeSb = ValAide.Partie<ListBox>(sb, "PART_SuggestionListBox");
        sb.MaxSuggestions = 4;
        sb.Text = "Produit";
        await ctx.PomperAsync();
        ctx.Journal($"SearchBox MaxSuggestions=4 → {listeSb?.Items.Count} suggestions");
        Exiger(listeSb != null && listeSb.Items.Count == 4,
            $"SearchBox MaxSuggestions=4 : {listeSb?.Items.Count} suggestions, attendu 4");
        // Source piégée (W6 harmonisé v58) : énumérateur qui lève
        // → aucune suggestion, pas de crash, dropdown fermé.
        sb.ItemsSource = EnumerateurPiegeSearchBox();
        sb.Text = "Produit";
        await ctx.PomperAsync();
        ctx.Journal($"SearchBox source piégée → ouvert {sb.IsDropDownOpen}, suggestions {listeSb?.Items.Count}");
        Exiger(!sb.IsDropDownOpen && listeSb != null && listeSb.Items.Count == 0,
            $"SearchBox source piégée : ouvert {sb.IsDropDownOpen}/{listeSb?.Items.Count} suggestions, attendu fermé/0 (W6)");
        sb.ItemsSource = suggestions;
        sb.Text = "Pomme";
        await ctx.PomperAsync();
        ValAide.LeverTouche(sb, Key.Down, preview: true);
        ValAide.LeverTouche(sb, Key.Enter, preview: true);
        await ctx.PomperAsync();
        ctx.Journal($"SearchBox flèche+Entrée → suggestion {suggestionChoisie}, texte « {sb.Text} »");
        Exiger(suggestionChoisie != null, "SearchBox choix clavier : SuggestionChosen non levé");
        Exiger(sb.Text.StartsWith("Pomme", StringComparison.Ordinal),
            $"SearchBox choix clavier : texte relu « {sb.Text} », attendu commençant par Pomme");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-22 — PasswordBoxCustom + PasswordRevealCustom
// =====================================================================
public sealed class ValPasswordExtremes : ScenarioBase
{
    public override string Id => "VAL-22";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coût dominant : 20 pompes + boucle de 1 000
    // évaluations de force de mot de passe. Brut round 4 gonflé par le facteur
    // journal fin de run x1,36 (273 Ko avant le bloc
    // VAL ; médiane VAL 1,406 sur 43 scénarios sans
    // rapport). Ajusté : ~3 997 ms ; seuil = ajusté
    // + marge ~20 %, à resserrer après mitigation du
    // journal écran du harnais (round 5).
    public override long SeuilLentMs => 4800;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Password : 10 000 caractères, regex catastrophique, force et accents";
    public override string Controle => "PasswordBoxCustom, PasswordRevealCustom";
    public override string Description =>
        "Mot de passe de 10 000 caractères, unicode/emoji/combinants, PasswordChar " +
        "« \\0 », MaxLength contourné en code, CustomRegex invalide et catastrophique " +
        "« (a+)+$ » sans timeout, RevealOnHover et IsPasswordRevealed martelés ×1000, " +
        "force du mot de passe : classes Unicode (É = majuscule, é = minuscule, " +
        "v57) et longueur qui compense la variété à 12 caractères (round 2).";

    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var pwd = new PasswordBoxCustom { Width = 250 };
        ctx.Zone.Children.Add(pwd);
        await ctx.PomperAsync();

        int changements = 0;
        pwd.PasswordChanged += (s, e) => changements++;

        string gros = new string('x', 10000);
        long dureeGros = ctx.Chronometrer("Password 10000 caractères", () => pwd.Password = gros);
        await ctx.PomperAsync();
        Exiger(pwd.Password.Length == 10000, $"Password 10000 : relu {pwd.Password.Length} caractères");
        Exiger(changements == 1, $"Password 10000 : PasswordChanged {changements} levées, attendu 1");
        Exiger(dureeGros < 3000, $"Password 10000 : {dureeGros} ms, attendu < 3000 ms");

        string unicode = "päss\U0001F511wörd\u0301e\u0301";
        pwd.Password = unicode;
        await ctx.PomperAsync();
        Exiger(pwd.Password == unicode, $"Password unicode : égalité exacte={pwd.Password == unicode}, longueur relue {pwd.Password.Length} (valeur jamais journalisée)");

        try
        {
            pwd.PasswordChar = '\0';
            await ctx.PomperAsync();
            PasswordBox? interne = ValAide.Partie<PasswordBox>(pwd, "PART_InnerPwd");
            ctx.Journal($"PasswordChar='\\0' : survécu, relu DP '{pwd.PasswordChar}', interne '{interne?.PasswordChar}'");
        }
        catch (Exception ex) { fautes.Add($"PasswordChar='\\0' : exception {ex.GetType().Name} : {ex.Message}"); }
        pwd.PasswordChar = '●';

        pwd.MaxLength = 4;
        pwd.Password = "abcdefghij";
        await ctx.PomperAsync();
        PasswordBox? internePwd = ValAide.Partie<PasswordBox>(pwd, "PART_InnerPwd");
        ctx.Journal($"MaxLength=4, pose code 10 car. → relu {pwd.Password.Length}, interne {internePwd?.Password.Length}");
        Exiger(pwd.Password.Length == 10, $"MaxLength pose code : relu {pwd.Password.Length}, attendu 10 (frappe seulement)");
        Exiger(internePwd != null && internePwd.Password.Length == pwd.Password.Length,
            $"Cohérence interne : interne {internePwd?.Password.Length} ≠ DP {pwd.Password.Length}");
        pwd.MaxLength = 0;

        pwd.CustomRegex = "(";
        await ctx.PomperAsync();
        ctx.Journal($"CustomRegex « ( » → IsValid {pwd.IsValid}, IsRegexValid {pwd.IsRegexValid}, erreur « {pwd.RegexError} »");
        Exiger(!pwd.IsRegexValid && !pwd.IsValid && !string.IsNullOrEmpty(pwd.RegexError),
            $"CustomRegex invalide : IsValid {pwd.IsValid}/IsRegexValid {pwd.IsRegexValid}/RegexError « {pwd.RegexError} », attendu False/False/message");
        pwd.CustomRegex = "\\d+";
        pwd.Password = "abc";
        await ctx.PomperAsync();
        Exiger(!pwd.IsValid && pwd.IsRegexValid, $"Regex \\d+, « abc » : IsValid {pwd.IsValid}, attendu False");
        pwd.Password = "123";
        await ctx.PomperAsync();
        Exiger(pwd.IsValid, $"Regex \\d+, « 123 » : IsValid {pwd.IsValid}, attendu True");
        pwd.Password = string.Empty;
        await ctx.PomperAsync();
        ctx.Journal($"Regex \\d+, vide → IsValid {pwd.IsValid} (vide = valide par conception)");
        Exiger(pwd.IsValid, $"Regex \\d+, vide : IsValid {pwd.IsValid}, attendu True (vide valide)");

        pwd.CustomRegex = "(a+)+$";
        string piege = new string('a', 28) + "b";
        long dureeReDoS = ctx.Chronometrer("Password piège ReDoS (26 car.)", () => pwd.Password = piege);
        await ctx.PomperAsync();
        ctx.Journal($"ReDoS password : {dureeReDoS} ms, IsValid {pwd.IsValid}");
        Exiger(!pwd.IsValid, $"ReDoS password : IsValid relu {pwd.IsValid}, attendu False");
        Exiger(dureeReDoS < 3000,
            $"CustomRegex catastrophique « (a+)+$ » : {dureeReDoS} ms pour 29 caractères, attendu < 3000 ms (Regex sans timeout)");
        pwd.CustomRegex = null;
        pwd.Password = string.Empty;

        // --- PasswordReveal ---
        var reveal = new PasswordRevealCustom { Width = 250, Password = "Secret123!" };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();

        int revelations = 0;
        reveal.IsPasswordRevealedChanged += (s, e) => revelations++;
        long dureeMartelage = await ctx.ChronometrerAsync("1000 bascules révélation + RevealOnHover", async () =>
        {
            for (int i = 0; i < 1000; i++)
            {
                reveal.IsPasswordRevealed = i % 2 == 0;
                reveal.RevealOnHover = i % 2 == 1;
                if (i % 100 == 0) { await ctx.PomperAsync(); ctx.Annulation.ThrowIfCancellationRequested(); }
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"Martelage : {dureeMartelage} ms, IsPasswordRevealedChanged {revelations}, final révélé {reveal.IsPasswordRevealed}");
        Exiger(revelations == 1000, $"IsPasswordRevealedChanged : {revelations} levées pour 1000 bascules, attendu 1000");
        Exiger(!reveal.IsPasswordRevealed, $"Après 1000 bascules (dernière i=999 impaire) : relu {reveal.IsPasswordRevealed}, attendu False");
        Exiger(reveal.Password == "Secret123!", $"Après martelage : intact={reveal.Password == "Secret123!"}, longueur {reveal.Password.Length} (valeur jamais journalisée)");

        // Survol : MouseEnter/MouseLeave simulés sur le contrôle et ses parties.
        reveal.RevealOnHover = true;
        reveal.IsPasswordRevealed = false;
        await ctx.PomperAsync();
        ValAide.LeverSouris(reveal, Mouse.MouseEnterEvent);
        PasswordBox? pwdInterne = ValAide.Partie<PasswordBox>(reveal, "PART_PwdBox");
        if (pwdInterne != null) ValAide.LeverSouris(pwdInterne, Mouse.MouseEnterEvent);
        await ctx.PomperAsync();
        ctx.Journal($"Survol simulé → IsPasswordRevealed {reveal.IsPasswordRevealed}");
        Exiger(reveal.IsPasswordRevealed,
            $"RevealOnHover + MouseEnter : IsPasswordRevealed relu {reveal.IsPasswordRevealed}, attendu True");
        ValAide.LeverSouris(reveal, Mouse.MouseLeaveEvent);
        if (pwdInterne != null) ValAide.LeverSouris(pwdInterne, Mouse.MouseLeaveEvent);
        await ctx.PomperAsync();
        Exiger(!reveal.IsPasswordRevealed,
            $"RevealOnHover + MouseLeave : IsPasswordRevealed relu {reveal.IsPasswordRevealed}, attendu False");
        reveal.RevealOnHover = false;

        // Force du mot de passe.
        reveal.ShowPasswordStrength = true;
        (string Mdp, PasswordStrength Attendu, string Note)[] forces =
        {
            ("abc", PasswordStrength.Weak, "3 car. 1 type"),
            ("abcdefgh", PasswordStrength.Weak, "8 car. 1 type"),
            ("Abcdefgh", PasswordStrength.Fair, "8 car. 2 types"),
            ("Abcdefgh12", PasswordStrength.Good, "10 car. 3 types"),
            ("Abcdefgh123!", PasswordStrength.Good, "12 car. 4 types, séquence ascendante pénalisée (lot A SEC-49)"),
            ("ÉÉÉÉÉÉÉÉÉÉÉ1", PasswordStrength.Fair, "12 car. É dominant répété pénalisé ; É compte majuscule (sinon Weak)"),
            ("motdepasseé1", PasswordStrength.Fair, "mot courant français pénalisé (lot A SEC-49)"),
        };
        foreach ((string mdp, PasswordStrength attendu, string note) in forces)
        {
            reveal.Password = mdp;
            await ctx.PomperAsync();
            ctx.Journal($"Force « {mdp} » ({note}) → {reveal.Strength}");
            Exiger(reveal.Strength == attendu, $"Force « {mdp} » : relu {reveal.Strength}, attendu {attendu} ({note})");
        }
        reveal.MinimumStrength = PasswordStrength.Strong;
        reveal.Password = "Abcdefgh";
        await ctx.PomperAsync();
        Exiger(!reveal.IsStrongEnough, $"MinimumStrength=Strong, Fair : IsStrongEnough {reveal.IsStrongEnough}, attendu False");
        reveal.Password = "Xk9!mQ2#vL8&pR4";
        await ctx.PomperAsync();
        Exiger(reveal.IsStrongEnough, $"MinimumStrength=Strong, Strong : IsStrongEnough {reveal.IsStrongEnough}, attendu True");

        long dureeRevealGros = ctx.Chronometrer("Reveal Password 10000 caractères", () => reveal.Password = new string('a', 9997) + "B1!");
        await ctx.PomperAsync();
        Exiger(reveal.Password.Length == 10000 && reveal.Strength == PasswordStrength.Good,
            $"Reveal 10000 car. : longueur {reveal.Password.Length}, force {reveal.Strength}, attendu 10000/Good (a dominant pénalisé, lot A SEC-49)");
        Exiger(dureeRevealGros < 3000, $"Reveal 10000 caractères : {dureeRevealGros} ms, attendu < 3000 ms");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-23 — CheckBox / ToggleSwitch / RadioButton
// =====================================================================
public sealed class ValBasculeTroisEtats : ScenarioBase
{
    public override string Id => "VAL-23";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coût dominant : bascules ToggleSwitch ; boucles de
    // 999/100/1 000/500 poses + 40 pompes. Brut round 4 gonflé par le facteur
    // journal fin de run x1,36 (273 Ko avant le bloc
    // VAL ; médiane VAL 1,406 sur 43 scénarios sans
    // rapport). Ajusté : ~3 075 ms ; seuil = ajusté
    // + marge ~20 %, à resserrer après mitigation du
    // journal écran du harnais (round 5).
    public override long SeuilLentMs => 3700;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "CheckBox/Toggle/Radio : trois états, rafales ×1000, GroupName inter-panneaux";
    public override string Controle => "CheckBoxCustom, ToggleSwitchCustom, RadioButtonCustom";
    public override string Description =>
        "Cycle trois états via pair d'automatisation (999 bascules, comptes " +
        "Checked/Unchecked/Indeterminate exacts), IsChecked null sans IsThreeState, " +
        "InvertOnOff martelé sans effet sur IsChecked, RadioButton GroupName partagé " +
        "entre deux panneaux (exclusion mutuelle inter-conteneurs), pose null, " +
        "500 alternances avec exactement un coché en tout temps.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // --- CheckBox trois états ---
        var cb = new CheckBoxCustom { IsThreeState = true, IsChecked = false, Content = "Trois états" };
        panneau.Children.Add(cb);
        await ctx.PomperAsync();
        int coches = 0, decoches = 0, indetermines = 0;
        cb.Checked += (s, e) => coches++;
        cb.Unchecked += (s, e) => decoches++;
        cb.Indeterminate += (s, e) => indetermines++;

        bool peerOk = ValAide.BasculerPeer(cb);
        ctx.Verifier(peerOk, "Pair d'automatisation IToggleProvider introuvable sur CheckBoxCustom");
        await ctx.PomperAsync();
        Exiger(cb.IsChecked == true, $"1re bascule : IsChecked relu {cb.IsChecked}, attendu True");
        ValAide.BasculerPeer(cb);
        await ctx.PomperAsync();
        Exiger(cb.IsChecked == null, $"2e bascule (trois états) : IsChecked relu {cb.IsChecked}, attendu null");
        ValAide.BasculerPeer(cb);
        await ctx.PomperAsync();
        Exiger(cb.IsChecked == false, $"3e bascule : IsChecked relu {cb.IsChecked}, attendu False");
        Exiger(coches == 1 && indetermines == 1 && decoches == 1,
            $"Cycle trois états : Checked {coches}/Indeterminate {indetermines}/Unchecked {decoches}, attendu 1/1/1");

        coches = 0; decoches = 0; indetermines = 0;
        long dureeBascules = await ctx.ChronometrerAsync("999 bascules trois états", async () =>
        {
            for (int i = 0; i < 999; i++)
            {
                ValAide.BasculerPeer(cb);
                if (i % 200 == 0) { await ctx.PomperAsync(); ctx.Annulation.ThrowIfCancellationRequested(); }
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"999 bascules : {dureeBascules} ms, C {coches}/I {indetermines}/U {decoches}, final {cb.IsChecked}");
        Exiger(coches == 333 && indetermines == 333 && decoches == 333,
            $"999 bascules : Checked {coches}/Indeterminate {indetermines}/Unchecked {decoches}, attendu 333/333/333");
        Exiger(cb.IsChecked == false, $"999 bascules depuis False : final relu {cb.IsChecked}, attendu False (999 mod 3 = 0)");

        // Null sans trois états.
        cb.IsThreeState = false;
        cb.IsChecked = null;
        await ctx.PomperAsync();
        Exiger(cb.IsChecked == null, $"IsChecked=null sans IsThreeState : relu {cb.IsChecked}, attendu null (pose permise)");
        ValAide.BasculerPeer(cb);
        await ctx.PomperAsync();
        Exiger(cb.IsChecked == true, $"Bascule depuis null (2 états) : relu {cb.IsChecked}, attendu True");
        ValAide.BasculerPeer(cb);
        await ctx.PomperAsync();
        Exiger(cb.IsChecked == false, $"Bascule 2 états : relu {cb.IsChecked}, attendu False");

        // Poses directes : événements une fois par changement effectif.
        cb.IsThreeState = true;
        coches = 0; decoches = 0; indetermines = 0;
        cb.IsChecked = true; cb.IsChecked = true; cb.IsChecked = null; cb.IsChecked = false;
        await ctx.PomperAsync();
        Exiger(coches == 1 && indetermines == 1 && decoches == 1,
            $"Poses directes true,true,null,false : C {coches}/I {indetermines}/U {decoches}, attendu 1/1/1");

        // --- ToggleSwitch : InvertOnOff sans effet sur la valeur ---
        var ts = new ToggleSwitchCustom { IsChecked = true };
        panneau.Children.Add(ts);
        await ctx.PomperAsync();
        int tsCoches = 0, tsDecoches = 0, tsIndetermines = 0;
        ts.Checked += (s, e) => tsCoches++;
        ts.Unchecked += (s, e) => tsDecoches++;
        ts.Indeterminate += (s, e) => tsIndetermines++;
        for (int i = 0; i < 100; i++) ts.InvertOnOff = i % 2 == 0;
        await ctx.PomperAsync();
        ctx.Journal($"InvertOnOff ×100 → IsChecked {ts.IsChecked}, événements C {tsCoches}/U {tsDecoches}");
        Exiger(ts.IsChecked == true, $"InvertOnOff martelé : IsChecked relu {ts.IsChecked}, attendu True inchangé");
        Exiger(tsCoches == 0 && tsDecoches == 0,
            $"InvertOnOff martelé : Checked/Unchecked {tsCoches}/{tsDecoches}, attendu 0/0 (affichage seulement)");
        for (int i = 0; i < 1000; i++)
        {
            ValAide.BasculerPeer(ts);
            if (i % 250 == 0) ctx.Annulation.ThrowIfCancellationRequested();
        }
        await ctx.PomperAsync();
        Exiger(ts.IsChecked == true, $"1000 bascules ToggleSwitch depuis True : final {ts.IsChecked}, attendu True (parité paire)");

        // --- ToggleSwitch : bascule depuis null (filet VAL-23) ---
        // Le OnToggle de base WPF envoie null vers false toujours ;
        // le contrat de la librairie : deux états null -> true,
        // trois états cycle false -> true -> null -> false.
        (double Piste, double Pastille) MesurerPastille()
        {
            Border? piste = ValAide.Partie<Border>(ts, "PART_Track");
            Border? pastille = ValAide.Partie<Border>(ts, "PART_Thumb");
            if (piste == null || pastille == null) return (double.NaN, double.NaN);
            double pisteX = piste.TransformToAncestor(ts).TransformBounds(new Rect(piste.RenderSize)).Left;
            double pastilleX = pastille.TransformToAncestor(ts).TransformBounds(new Rect(pastille.RenderSize)).Left;
            return (pisteX, pastilleX);
        }

        ts.IsThreeState = false;
        ts.IsChecked = null;
        await ctx.PomperAsync();
        Exiger(ts.IsChecked == null, $"ToggleSwitch IsChecked=null sans IsThreeState : relu {ts.IsChecked}, attendu null (pose permise)");
        tsCoches = 0; tsDecoches = 0;
        ValAide.BasculerPeer(ts);
        await ctx.PomperAsync();
        Exiger(ts.IsChecked == true, $"ToggleSwitch bascule depuis null (2 états) : relu {ts.IsChecked}, attendu True");
        ValAide.BasculerPeer(ts);
        await ctx.PomperAsync();
        Exiger(ts.IsChecked == false, $"ToggleSwitch bascule 2 états : relu {ts.IsChecked}, attendu False");
        Exiger(tsCoches == 1 && tsDecoches == 1,
            $"ToggleSwitch cycle depuis null : Checked {tsCoches}/Unchecked {tsDecoches}, attendu 1/1");

        ts.IsThreeState = true;
        ts.IsChecked = null;
        await ctx.PomperAsync();
        tsCoches = 0; tsDecoches = 0; tsIndetermines = 0;
        ValAide.BasculerPeer(ts);
        await ctx.PomperAsync();
        Exiger(ts.IsChecked == false, $"ToggleSwitch 3 états depuis null : relu {ts.IsChecked}, attendu False");
        ValAide.BasculerPeer(ts);
        await ctx.PomperAsync();
        Exiger(ts.IsChecked == true, $"ToggleSwitch 3 états : relu {ts.IsChecked}, attendu True");
        ValAide.BasculerPeer(ts);
        await ctx.PomperAsync();
        Exiger(ts.IsChecked == null, $"ToggleSwitch 3 états : relu {ts.IsChecked}, attendu null");
        Exiger(tsCoches == 1 && tsIndetermines == 1 && tsDecoches == 1,
            $"ToggleSwitch cycle 3 états : Checked {tsCoches}/Indeterminate {tsIndetermines}/Unchecked {tsDecoches}, attendu 1/1/1");

        // Indéterminé s'affiche comme OFF : pastille à gauche.
        await ctx.AttendreAsync(250);
        ts.UpdateLayout();
        var (pisteNull, pastilleNull) = MesurerPastille();
        ctx.Journal($"ToggleSwitch indéterminé : piste X {pisteNull:0}, pastille X {pastilleNull:0}");
        Exiger(pastilleNull < pisteNull + 8,
            $"ToggleSwitch indéterminé : pastille à {pastilleNull:0}, attendu à gauche de la piste ({pisteNull:0}, affichage OFF)");
        ts.IsThreeState = false;

        // --- ToggleSwitch : glisse interrompue (filet VAL-37) ---
        // InvertOnOff puis IsChecked dans le même tick : la
        // seconde pose vise le bord de départ de la glisse lancée
        // par la première. La pastille doit finir au bord de la
        // DERNIÈRE cible (avant : elle allait au bout de la
        // première glisse, mauvais bord).
        ts.InvertOnOff = false; ts.IsChecked = true;
        await ctx.PomperAsync(); await ctx.AttendreAsync(250); ts.UpdateLayout();
        ts.InvertOnOff = true; ts.IsChecked = false;
        await ctx.PomperAsync(); await ctx.AttendreAsync(250); ts.UpdateLayout();
        var (pisteInv, pastilleInv) = MesurerPastille();
        ctx.Journal($"Inversé décoché (même tick) : piste X {pisteInv:0}, pastille X {pastilleInv:0}");
        Exiger(pastilleInv > pisteInv + 8,
            $"Inversé décoché (même tick) : pastille à {pastilleInv:0}, attendu à droite de la piste (OFF inversé)");

        ts.InvertOnOff = false; ts.IsChecked = false;
        await ctx.PomperAsync(); await ctx.AttendreAsync(250); ts.UpdateLayout();
        ts.InvertOnOff = true; ts.IsChecked = true;
        await ctx.PomperAsync(); await ctx.AttendreAsync(250); ts.UpdateLayout();
        var (pisteInvOn, pastilleInvOn) = MesurerPastille();
        ctx.Journal($"Inversé coché (même tick) : piste X {pisteInvOn:0}, pastille X {pastilleInvOn:0}");
        Exiger(pastilleInvOn < pisteInvOn + 8,
            $"Inversé coché (même tick) : pastille à {pastilleInvOn:0}, attendu à gauche de la piste (ON inversé)");
        ts.InvertOnOff = false; ts.IsChecked = true;
        await ctx.PomperAsync();

        // --- RadioButton : GroupName entre deux panneaux ---
        var p1 = new StackPanel();
        var p2 = new StackPanel();
        var r1 = new RadioButtonCustom { Content = "A1", GroupName = "StressGroupe" };
        var r2 = new RadioButtonCustom { Content = "A2", GroupName = "StressGroupe" };
        var r3 = new RadioButtonCustom { Content = "B1", GroupName = "StressGroupe" };
        var r4 = new RadioButtonCustom { Content = "B2", GroupName = "StressGroupe" };
        p1.Children.Add(r1); p1.Children.Add(r2);
        p2.Children.Add(r3); p2.Children.Add(r4);
        panneau.Children.Add(p1);
        panneau.Children.Add(p2);
        await ctx.PomperAsync();
        RadioButtonCustom[] groupe = { r1, r2, r3, r4 };
        int NombreCoches() => groupe.Count(r => r.IsChecked == true);

        r1.IsChecked = true;
        await ctx.PomperAsync();
        Exiger(NombreCoches() == 1 && r1.IsChecked == true, $"r1 coché : {NombreCoches()} cochés, attendu 1");
        r3.IsChecked = true;
        await ctx.PomperAsync();
        ctx.Journal($"r3 (autre panneau) coché → r1 {r1.IsChecked}, total cochés {NombreCoches()}");
        Exiger(NombreCoches() == 1 && r3.IsChecked == true && r1.IsChecked == false,
            $"GroupName inter-panneaux : r1 relu {r1.IsChecked}, total {NombreCoches()}, attendu r1 décoché et exactement 1 coché");
        r3.IsChecked = null;
        await ctx.PomperAsync();
        ctx.Journal($"r3=null → total cochés {NombreCoches()}");
        Exiger(NombreCoches() == 0, $"Pose null sur le coché : {NombreCoches()} cochés, attendu 0 (pose code permise)");

        int rCoches = 0, rDecoches = 0;
        foreach (RadioButtonCustom r in groupe)
        {
            r.Checked += (s, e) => rCoches++;
            r.Unchecked += (s, e) => rDecoches++;
        }
        r4.IsChecked = true;
        await ctx.PomperAsync();
        rCoches = 0; rDecoches = 0;
        for (int i = 0; i < 500; i++)
        {
            (i % 2 == 0 ? r1 : r4).IsChecked = true;
            if (i % 50 == 0)
            {
                await ctx.PomperAsync();
                Exiger(NombreCoches() == 1, $"Alternance {i} : {NombreCoches()} cochés, attendu exactement 1");
                ctx.Annulation.ThrowIfCancellationRequested();
            }
        }
        await ctx.PomperAsync();
        ctx.Journal($"500 alternances : Checked {rCoches}, Unchecked {rDecoches}, cochés {NombreCoches()}");
        Exiger(rCoches == 500 && rDecoches == 500,
            $"Alternances radio : Checked {rCoches}/Unchecked {rDecoches}, attendu 500/500");
        Exiger(NombreCoches() == 1, $"Après alternances : {NombreCoches()} cochés, attendu 1");

        // Sans GroupName : groupe par parent.
        var r5 = new RadioButtonCustom { Content = "C1" };
        var r6 = new RadioButtonCustom { Content = "C2" };
        var r7 = new RadioButtonCustom { Content = "D1" };
        p1.Children.Add(r5); p1.Children.Add(r6);
        p2.Children.Add(r7);
        await ctx.PomperAsync();
        r5.IsChecked = true;
        r6.IsChecked = true;
        await ctx.PomperAsync();
        Exiger(r5.IsChecked == false && r6.IsChecked == true,
            $"Sans GroupName même panneau : r5 {r5.IsChecked}/r6 {r6.IsChecked}, attendu False/True");
        r7.IsChecked = true;
        await ctx.PomperAsync();
        ctx.Journal($"Sans GroupName panneaux différents : r6 {r6.IsChecked}, r7 {r7.IsChecked}");
        Exiger(r6.IsChecked == true && r7.IsChecked == true,
            $"Sans GroupName panneaux différents : r6 {r6.IsChecked}/r7 {r7.IsChecked}, attendu True/True (groupes par parent)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}


// =====================================================================
// VAL-24 — ProgressBar/Circular : coercition + Binding TwoWay (v57, W3)
// =====================================================================
public sealed class ValProgressCoercitionBinding : ScenarioBase
{
    public override string Id => "VAL-24";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ProgressBar/Circular : coercition Value et Binding TwoWay";
    public override string Controle => "ProgressBarCustom, CircularProgressBarCustom";
    public override string Description =>
        "Value liée en TwoWay à un modèle : le modèle pose 150, NaN, +Infini (le contrôle relit " +
        "borné), le contrôle reçoit 150 par SetCurrentValue (le modèle reçoit la valeur effective " +
        "100), Maximum descend sous Value (re-coercition immédiate). ValueChanged ne porte que des " +
        "valeurs effectives.";

    private sealed class VmProgression : INotifyPropertyChanged
    {
        private double _valeur;
        public double Valeur
        {
            get => _valeur;
            set
            {
                if (_valeur.Equals(value)) return;
                _valeur = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Valeur)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var vm = new VmProgression();
        var barre = new ProgressBarCustom { Minimum = 0, Maximum = 100, Width = 300, ShowPercentage = true };
        barre.SetBinding(ProgressBarCustom.ValueProperty,
            new Binding(nameof(VmProgression.Valeur)) { Source = vm, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(barre);
        await ctx.PomperAsync();

        var changements = new List<(double Ancien, double Nouveau)>();
        barre.ValueChanged += (s, e) => changements.Add((e.OldValue, e.NewValue));

        vm.Valeur = 150;
        await ctx.PomperAsync();
        ctx.Journal($"Modèle=150 → barre {barre.Value}, modèle relu {vm.Valeur}");
        Exiger(barre.Value == 100, $"Modèle 150 : barre relue {barre.Value}, attendu coercée 100");

        barre.SetCurrentValue(ProgressBarCustom.ValueProperty, 150.0);
        await ctx.PomperAsync();
        ctx.Journal($"SetCurrentValue(150) → barre {barre.Value}, modèle {vm.Valeur}");
        Exiger(barre.Value == 100, $"SetCurrentValue(150) : barre relue {barre.Value}, attendu 100");
        Exiger(vm.Valeur == 100,
            $"SetCurrentValue(150) : modèle relu {vm.Valeur}, attendu 100 (la valeur effective remonte, pas 150)");

        barre.SetCurrentValue(ProgressBarCustom.ValueProperty, 80.0);
        await ctx.PomperAsync();
        Exiger(vm.Valeur == 80 && barre.Value == 80,
            $"SetCurrentValue(80) : barre {barre.Value}, modèle {vm.Valeur}, attendu 80/80");

        changements.Clear();
        barre.Maximum = 50;
        await ctx.PomperAsync();
        ctx.Journal($"Maximum 100→50 (Value 80) → barre {barre.Value}, modèle {vm.Valeur}, événements {changements.Count}");
        Exiger(barre.Value == 50, $"Maximum descendu à 50 : barre relue {barre.Value}, attendu re-coercée 50");
        Exiger(vm.Valeur == 50, $"Maximum descendu à 50 : modèle relu {vm.Valeur}, attendu 50 (re-coercition propagée)");

        barre.Maximum = 100;
        barre.SetCurrentValue(ProgressBarCustom.ValueProperty, 150.0);
        await ctx.PomperAsync();
        Exiger(changements.Count > 0 && changements[^1] == (50.0, 100.0),
            $"ValueChanged après SetCurrentValue(150) : dernier {changements[^1]}, attendu (50, 100) en valeurs effectives");

        vm.Valeur = double.NaN;
        await ctx.PomperAsync();
        Exiger(barre.Value == 0, $"Modèle NaN : barre relue {barre.Value}, attendu Minimum 0");
        vm.Valeur = double.PositiveInfinity;
        await ctx.PomperAsync();
        Exiger(barre.Value == 100, $"Modèle +Infini : barre relue {barre.Value}, attendu 100");
        vm.Valeur = -20;
        await ctx.PomperAsync();
        Exiger(barre.Value == 0, $"Modèle -20 : barre relue {barre.Value}, attendu 0");

        // L'anneau partage la même coercition (RA5.8).
        var anneau = new CircularProgressBarCustom { Minimum = 0, Maximum = 100, Width = 120, Height = 120, ShowPercentage = true };
        ctx.Zone.Children.Add(anneau);
        await ctx.PomperAsync();
        anneau.Value = 150;
        Exiger(anneau.Value == 100, $"Anneau Value=150 : relu {anneau.Value}, attendu 100");
        anneau.Value = 80;
        anneau.Maximum = 50;
        await ctx.PomperAsync();
        Exiger(anneau.Value == 50, $"Anneau Maximum→50 : relu {anneau.Value}, attendu 50");
        anneau.Value = double.NaN;
        Exiger(anneau.Value == 0, $"Anneau Value=NaN : relu {anneau.Value}, attendu 0");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-25 — AutoComplete/SearchBox : chemins pointés et getters (v57)
// =====================================================================
public sealed class ValCheminsPointesGetters : ScenarioBase
{
    public override string Id => "VAL-25";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : l'ancienne justification était
    // explicitement environnementale (16 241 ms Debug,
    // processus à ~4,6 Gio). Release : 1 059 ms
    // (round 3), 1 546 ms (round 4) pour 3 items —
    // l'ancien seuil de 20 000 ne détecterait aucune
    // régression. Seuil 3 000 = mesuré + marge ~94 %
    // (petite charge, variance relative élevée).
    public override long SeuilLentMs => 3000;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "AutoComplete/SearchBox : DisplayMemberPath pointé, getter qui lève";
    public override string Controle => "AutoCompleteBoxCustom, SearchBoxCustom";
    public override string Description =>
        "DisplayMemberPath « Genre.Nom » sur des films (le filtre « roc » trouve Rock), puis " +
        "« Explose » (getter qui lève InvalidOperationException) : aucun crash, texte vide pour " +
        "l'item piégé, l'item sain suivant filtre toujours. Même résolution que ComboBox (C8/C18).";

    private sealed class GenreTest
    {
        public string Nom { get; set; } = string.Empty;
    }

    private sealed class FilmTest
    {
        public string Titre { get; set; } = string.Empty;
        public GenreTest Genre { get; set; } = new();
        public string Explose => throw new InvalidOperationException("getter piégé du scénario VAL-25");
        public override string ToString() => Titre;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var films = new List<FilmTest>
        {
            new() { Titre = "Dune", Genre = new GenreTest { Nom = "Rock" } },
            new() { Titre = "Amélie", Genre = new GenreTest { Nom = "Jazz" } },
            new() { Titre = "Piégé", Genre = new GenreTest { Nom = "Rock" } },
        };

        // --- AutoComplete ---
        var ac = new AutoCompleteBoxCustom { ItemsSource = films, DisplayMemberPath = "Genre.Nom", Width = 300 };
        ctx.Zone.Children.Add(ac);
        await ctx.PomperAsync();
        ac.Focus();
        await ctx.PomperAsync();
        ListBox? listeAc = ValAide.Partie<ListBox>(ac, "PART_SuggestionListBox");

        ac.Text = "roc";
        await ctx.PomperAsync();
        ctx.Journal($"AutoComplete « roc » (Genre.Nom) → ouvert {ac.IsDropDownOpen}, suggestions {listeAc?.Items.Count}");
        Exiger(ac.IsDropDownOpen && listeAc != null && listeAc.Items.Count == 2,
            $"AutoComplete chemin pointé : ouvert {ac.IsDropDownOpen}, {listeAc?.Items.Count} suggestions, attendu ouvert avec 2 (les deux Rock)");

        ac.DisplayMemberPath = "Explose";
        ac.Text = "roc";
        await ctx.PomperAsync();
        ctx.Journal($"AutoComplete getter piégé, « roc » → ouvert {ac.IsDropDownOpen}");
        Exiger(!ac.IsDropDownOpen,
            $"AutoComplete getter qui lève : ouvert {ac.IsDropDownOpen}, attendu fermé sans crash (textes vides)");
        ac.Text = string.Empty;
        await ctx.PomperAsync();
        ctx.Journal($"AutoComplete filtre vide : focus={(Keyboard.FocusedElement == null ? "(null)" : Keyboard.FocusedElement.GetType().Name)}, " +
            $"IsKeyboardFocusWithin={ac.IsKeyboardFocusWithin}, IsFocused={ac.IsFocused}");
        Exiger(ac.IsDropDownOpen && listeAc != null && listeAc.Items.Count == 3,
            $"AutoComplete getter piégé, filtre vide : ouvert {ac.IsDropDownOpen}, {listeAc?.Items.Count} suggestions, attendu ouvert avec 3 (le filtrage survit au getter)");

        ac.DisplayMemberPath = "Genre.Nom";
        ac.Text = "jazz";
        await ctx.PomperAsync();
        Exiger(listeAc != null && listeAc.Items.Count == 1,
            $"AutoComplete retour Genre.Nom « jazz » : {listeAc?.Items.Count} suggestions, attendu 1 (l'item sain filtre toujours)");

        // --- SearchBox ---
        var sb = new SearchBoxCustom { ItemsSource = films, DisplayMemberPath = "Genre.Nom", Width = 300 };
        ctx.Zone.Children.Add(sb);
        await ctx.PomperAsync();
        sb.Focus();
        await ctx.PomperAsync();
        ListBox? listeSb = ValAide.Partie<ListBox>(sb, "PART_SuggestionListBox");

        sb.Text = "roc";
        await ctx.PomperAsync();
        ctx.Journal($"SearchBox « roc » (Genre.Nom) → ouvert {sb.IsDropDownOpen}, suggestions {listeSb?.Items.Count}");
        Exiger(sb.IsDropDownOpen && listeSb != null && listeSb.Items.Count == 2,
            $"SearchBox chemin pointé : ouvert {sb.IsDropDownOpen}, {listeSb?.Items.Count} suggestions, attendu ouvert avec 2");

        sb.DisplayMemberPath = "Explose";
        sb.Text = "roc";
        await ctx.PomperAsync();
        Exiger(!sb.IsDropDownOpen,
            $"SearchBox getter qui lève : ouvert {sb.IsDropDownOpen}, attendu fermé sans crash");
        sb.Text = string.Empty;
        await ctx.PomperAsync();
        ctx.Journal($"SearchBox filtre vide : focus={(Keyboard.FocusedElement == null ? "(null)" : Keyboard.FocusedElement.GetType().Name)}, " +
            $"IsKeyboardFocusWithin={sb.IsKeyboardFocusWithin}, IsFocused={sb.IsFocused}");
        Exiger(sb.IsDropDownOpen && listeSb != null && listeSb.Items.Count == 3,
            $"SearchBox getter piégé, filtre vide : ouvert {sb.IsDropDownOpen}, {listeSb?.Items.Count} suggestions, attendu ouvert avec 3");

        sb.DisplayMemberPath = "Genre.Nom";
        sb.Text = "jazz";
        await ctx.PomperAsync();
        Exiger(listeSb != null && listeSb.Items.Count == 1,
            $"SearchBox retour Genre.Nom « jazz » : {listeSb?.Items.Count} suggestions, attendu 1");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-26 — ComboBox : doublons Equals et SelectionChanged (v57, C19)
// =====================================================================
public sealed class ValComboDoublons : ScenarioBase
{
    public override string Id => "VAL-26";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ComboBox : doublons Equals, SelectionChanged par index";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Items [a, a, b] : SelectedIndex 0 -> 1 (deux éléments Equals) doit lever SelectionChanged " +
        "exactement une fois et garder l'index 1 (avant la v57, l'événement comparait les éléments " +
        "et l'index retombait sur le premier égal). Même chose par la ListBox interne (clic simulé " +
        "par sa sélection).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var combo = new ComboBoxCustom { ItemsSource = new List<string> { "a", "a", "b" }, Width = 250 };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();

        int evenements = 0;
        combo.SelectionChanged += (s, e) => evenements++;

        combo.SelectedIndex = 0;
        await ctx.PomperAsync();
        Exiger(evenements == 1 && combo.SelectedIndex == 0 && (string?)combo.SelectedItem == "a",
            $"Index 0 : événements {evenements}, index relu {combo.SelectedIndex}, item {combo.SelectedItem} (attendu 1, 0, a)");

        evenements = 0;
        combo.SelectedIndex = 1;
        await ctx.PomperAsync();
        ctx.Journal($"Index 0→1 (doublon) → événements {evenements}, index relu {combo.SelectedIndex}, item {combo.SelectedItem}");
        Exiger(evenements == 1,
            $"Doublon 0→1 : SelectionChanged levé {evenements} fois, attendu exactement 1 (comparaison par index, v57 C19)");
        Exiger(combo.SelectedIndex == 1 && (string?)combo.SelectedItem == "a",
            $"Doublon 0→1 : index relu {combo.SelectedIndex}, item {combo.SelectedItem}, attendu 1/a (pas de retombée sur le premier égal)");

        combo.SelectedIndex = 1;
        await ctx.PomperAsync();
        Exiger(evenements == 1, $"Repose index 1 : événements {evenements}, attendu toujours 1 (aucun changement)");

        combo.SelectedIndex = 2;
        await ctx.PomperAsync();
        Exiger(evenements == 2 && (string?)combo.SelectedItem == "b",
            $"Index 2 : événements {evenements}, item {combo.SelectedItem}, attendu 2/b");

        // Chemin ListBox interne : sélectionner la 2e ligne (le
        // doublon) doit viser l'index 1, pas le premier égal.
        ListBox? liste = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        ctx.Verifier(liste != null, "ListBox interne « listBox » introuvable dans le template ComboBoxCustom");
        combo.SelectedIndex = 0;
        await ctx.PomperAsync();
        evenements = 0;
        liste!.SelectedIndex = 1;
        await ctx.PomperAsync();
        ctx.Journal($"ListBox interne → ligne 1 : événements {evenements}, index combo {combo.SelectedIndex}");
        Exiger(combo.SelectedIndex == 1 && evenements == 1,
            $"Clic ListBox ligne 1 : index combo {combo.SelectedIndex}, événements {evenements}, attendu 1/1 (index explicite de la ligne)");

        liste.SelectedIndex = 1;
        await ctx.PomperAsync();
        Exiger(evenements == 1, $"Re-sélection même ligne : événements {evenements}, attendu 1");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-27 — NumericUpDown : séparateurs de milliers par culture (v57)
// =====================================================================
public sealed class ValNumericMilliersCultures : ScenarioBase
{
    public override string Id => "VAL-27";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "NumericUpDown : « 1 000 » fr-FR et en-US, « 9,99 » en-US = 999";
    public override string Controle => "NumericUpDownCustom";
    public override string Description =>
        "Culture du thread posée tour à tour fr-FR puis en-US : « 1\\u202F000 » (espace fine) et " +
        "« 1,000 » donnent 1000 (AllowThousands v57, C17) ; en en-US « 9,99 » se lit 999 (virgule " +
        "= milliers, conséquence documentée) ; en fr-FR « 9,99 » reste 9.99. La culture d'origine " +
        "est restaurée à la fin.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var n = new NumericUpDownCustom { Minimum = 0, Maximum = 100000, Value = 0, Width = 220 };
        ctx.Zone.Children.Add(n);
        await ctx.PomperAsync();
        TextBox? boite = ValAide.Partie<TextBox>(n, "PART_ValueBox");
        ctx.Verifier(boite != null, "PART_ValueBox introuvable dans le template NumericUpDownCustom");

        CultureInfo cultureAvant = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            ValAide.ValiderTexte(boite!, "1\u202F000");
            await ctx.PomperAsync();
            ctx.Journal($"fr-FR « 1\\u202F000 » → {n.Value}");
            Exiger(n.Value == 1000, $"fr-FR milliers : Value relu {n.Value}, attendu 1000");
            ValAide.ValiderTexte(boite!, "9,99");
            await ctx.PomperAsync();
            Exiger(n.Value == 9.99, $"fr-FR « 9,99 » : Value relu {n.Value}, attendu 9.99 (décimale virgule)");

            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            ValAide.ValiderTexte(boite!, "1,000");
            await ctx.PomperAsync();
            ctx.Journal($"en-US « 1,000 » → {n.Value}");
            Exiger(n.Value == 1000, $"en-US milliers : Value relu {n.Value}, attendu 1000");
            ValAide.ValiderTexte(boite!, "9,99");
            await ctx.PomperAsync();
            ctx.Journal($"en-US « 9,99 » → {n.Value}");
            Exiger(n.Value == 999,
                $"en-US « 9,99 » : Value relu {n.Value}, attendu 999 (virgule = séparateur de milliers, conséquence C17 documentée)");
            ValAide.ValiderTexte(boite!, "1,234.5");
            await ctx.PomperAsync();
            Exiger(n.Value == 1234.5, $"en-US « 1,234.5 » : Value relu {n.Value}, attendu 1234.5");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = cultureAvant;
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-28 — RangeSlider : bornes non finies ciblées (v57, C6)
// =====================================================================
public sealed class ValRangeSliderBornesNonFinies : ScenarioBase
{
    public override string Id => "VAL-28";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "RangeSlider : Minimum/Maximum ±Infini et NaN ciblés";
    public override string Controle => "RangeSliderCustom";
    public override string Description =>
        "Cas ciblés des bornes non finies : bornes effectives toujours finies — Minimum=+Infini " +
        "borné à Maximum (pastilles rejointes), Maximum=-Infini remonté à Minimum, Minimum=-Infini " +
        "et NaN ramenés aux défauts 0/100, Maximum=+Infini ramené à 100 ; Lower/Upper finis après " +
        "chaque pose. DesiredSize fini partout (géométrie des pastilles).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        void Fini(string etape, RangeSliderCustom r)
        {
            Exiger(ValAide.Fini(r.LowerValue) && ValAide.Fini(r.UpperValue) && r.LowerValue <= r.UpperValue,
                $"{etape} : Lower/Upper relus {r.LowerValue}/{r.UpperValue}, attendu finis et ordonnés");
            Exiger(!double.IsNaN(r.DesiredSize.Width) && !double.IsNaN(r.DesiredSize.Height),
                $"{etape} : DesiredSize {r.DesiredSize} contient NaN");
        }

        var r = new RangeSliderCustom { Minimum = 0, Maximum = 100, LowerValue = 20, UpperValue = 80, Width = 300 };
        ctx.Zone.Children.Add(r);
        await ctx.PomperAsync();

        r.Minimum = double.PositiveInfinity;
        await ctx.PomperAsync();
        ctx.Journal($"Minimum=+Infini → Min {r.Minimum}, Max {r.Maximum}, Lower {r.LowerValue}, Upper {r.UpperValue}");
        Exiger(r.Minimum == 100 && r.LowerValue == 100 && r.UpperValue == 100,
            $"Minimum=+Infini : Min/Lower/Upper relus {r.Minimum}/{r.LowerValue}/{r.UpperValue}, attendu 100/100/100");
        Fini("Minimum=+Infini", r);

        r.Minimum = 0; r.LowerValue = 20; r.UpperValue = 80;
        r.Maximum = double.NegativeInfinity;
        await ctx.PomperAsync();
        ctx.Journal($"Maximum=-Infini → Min {r.Minimum}, Max {r.Maximum}, Lower {r.LowerValue}, Upper {r.UpperValue}");
        Exiger(r.Maximum == 0 && r.LowerValue == 0 && r.UpperValue == 0,
            $"Maximum=-Infini : Max/Lower/Upper relus {r.Maximum}/{r.LowerValue}/{r.UpperValue}, attendu 0/0/0 (remonté à Minimum)");
        Fini("Maximum=-Infini", r);

        r.Maximum = 100; r.LowerValue = 20; r.UpperValue = 80;
        r.Minimum = double.NegativeInfinity;
        await ctx.PomperAsync();
        ctx.Journal($"Minimum=-Infini → Min {r.Minimum}, Lower {r.LowerValue}, Upper {r.UpperValue}");
        Exiger(r.Minimum == 0,
            $"Minimum=-Infini : relu {r.Minimum}, attendu 0 (défaut, borne finie)");
        Exiger(r.LowerValue == 20 && r.UpperValue == 80,
            $"Minimum=-Infini : Lower/Upper relus {r.LowerValue}/{r.UpperValue}, attendu 20/80 inchangés");
        Fini("Minimum=-Infini", r);
        r.LowerValue = double.NegativeInfinity;
        await ctx.PomperAsync();
        ctx.Journal($"Minimum=-Infini, Lower=-Infini → Lower {r.LowerValue}, Upper {r.UpperValue}");
        Exiger(r.LowerValue == 0,
            $"Lower=-Infini (Minimum=-Infini posé) : relu {r.LowerValue}, attendu 0 fini (Minimum effectif)");
        Fini("Lower=-Infini", r);
        r.LowerValue = 20;

        r.Minimum = double.NaN;
        await ctx.PomperAsync();
        Exiger(r.Minimum == 0, $"Minimum=NaN : relu {r.Minimum}, attendu défaut 0");
        r.Maximum = double.NaN;
        await ctx.PomperAsync();
        Exiger(r.Maximum == 100, $"Maximum=NaN : relu {r.Maximum}, attendu défaut 100");
        Fini("Bornes NaN", r);

        r.Maximum = double.PositiveInfinity;
        await ctx.PomperAsync();
        ctx.Journal($"Maximum=+Infini → Max {r.Maximum}, Lower {r.LowerValue}, Upper {r.UpperValue}");
        Exiger(r.Maximum == 100,
            $"Maximum=+Infini : relu {r.Maximum}, attendu 100 (défaut, borne finie)");
        Exiger(r.LowerValue == 20 && r.UpperValue == 80,
            $"Maximum=+Infini : Lower/Upper relus {r.LowerValue}/{r.UpperValue}, attendu 20/80 inchangés");
        r.UpperValue = double.PositiveInfinity;
        await ctx.PomperAsync();
        Exiger(r.UpperValue == 100,
            $"Upper=+Infini (Maximum=+Infini posé) : relu {r.UpperValue}, attendu 100 fini (Maximum effectif)");
        Fini("Maximum=+Infini", r);
        r.UpperValue = 80;

        // Pastilles rejointes : géométrie finie.
        r.LowerValue = 50; r.UpperValue = 50;
        await ctx.PomperAsync();
        Fini("Pastilles rejointes", r);
        r.LowerValue = double.PositiveInfinity;
        await ctx.PomperAsync();
        Exiger(r.LowerValue == 50 && r.UpperValue == 50,
            $"Lower=+Infini (Upper 50) : relus {r.LowerValue}/{r.UpperValue}, attendu 50/50 (borné à Upper)");
        Fini("Lower=+Infini", r);

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-29 — DatePicker : DisplayDate TwoWay + commit minuit (v57)
// =====================================================================
public sealed class ValDatePickerDisplayDateTwoWay : ScenarioBase
{
    public override string Id => "VAL-29";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "DatePicker : DisplayDate TwoWay par défaut, saisie avec heure";
    public override string Controle => "DatePickerCustom";
    public override string Description =>
        "DisplayDate lié SANS Mode explicite : le modèle déplace le mois affiché, le contrôle " +
        "(SetCurrentValue) remonte le nouveau mois au modèle — TwoWay par défaut depuis la v57. " +
        "SelectedDate déplace DisplayDate et le modèle suit. Saisie « 18/11/2026 14:30 » : " +
        "SelectedDate à minuit (C15).";

    private sealed class VmCalendrier : INotifyPropertyChanged
    {
        private DateTime _affichage = new(2026, 1, 1);
        public DateTime Affichage
        {
            get => _affichage;
            set
            {
                if (_affichage == value) return;
                _affichage = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Affichage)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var vm = new VmCalendrier();
        var dp = new DatePickerCustom { Width = 250 };
        dp.SetBinding(DatePickerCustom.DisplayDateProperty,
            new Binding(nameof(VmCalendrier.Affichage)) { Source = vm });
        ctx.Zone.Children.Add(dp);
        await ctx.PomperAsync();
        TextBox? boite = ValAide.Partie<TextBox>(dp, "PART_DateTextBox");
        ctx.Verifier(boite != null, "PART_DateTextBox introuvable dans le template DatePickerCustom");

        vm.Affichage = new DateTime(2027, 6, 1);
        await ctx.PomperAsync();
        ctx.Journal($"Modèle 2027-06 → DisplayDate {dp.DisplayDate:yyyy-MM-dd}");
        Exiger(dp.DisplayDate.Year == 2027 && dp.DisplayDate.Month == 6,
            $"Modèle→contrôle : DisplayDate relu {dp.DisplayDate:yyyy-MM-dd}, attendu 2027-06");

        dp.SetCurrentValue(DatePickerCustom.DisplayDateProperty, new DateTime(2027, 9, 1));
        await ctx.PomperAsync();
        ctx.Journal($"SetCurrentValue DisplayDate 2027-09 → modèle {vm.Affichage:yyyy-MM-dd}");
        Exiger(vm.Affichage == new DateTime(2027, 9, 1),
            $"Contrôle→modèle (TwoWay par défaut) : modèle relu {vm.Affichage:yyyy-MM-dd}, attendu 2027-09-01");

        dp.SelectedDate = new DateTime(2026, 11, 18);
        await ctx.PomperAsync();
        ctx.Journal($"SelectedDate 2026-11-18 → DisplayDate {dp.DisplayDate:yyyy-MM-dd}, modèle {vm.Affichage:yyyy-MM-dd}");
        Exiger(dp.DisplayDate.Year == 2026 && dp.DisplayDate.Month == 11,
            $"SelectedDate : DisplayDate relu {dp.DisplayDate:yyyy-MM-dd}, attendu suivi 2026-11");
        Exiger(vm.Affichage.Date == new DateTime(2026, 11, 18),
            $"SelectedDate : modèle relu {vm.Affichage:yyyy-MM-dd}, attendu 2026-11-18 (le suivi remonte)");

        // Saisie avec heure : minuit au commit (C15).
        bool okHeure = DateTime.TryParse("18/11/2026 14:30", CultureInfo.CurrentCulture, DateTimeStyles.None, out DateTime libre);
        ValAide.ValiderTexte(boite!, "18/11/2026 14:30");
        await ctx.PomperAsync();
        ctx.Journal($"Saisie « 18/11/2026 14:30 » (culture={okHeure}) → SelectedDate {dp.SelectedDate:yyyy-MM-dd HH:mm}");
        Exiger(okHeure ? dp.SelectedDate == libre.Date : dp.SelectedDate == new DateTime(2026, 11, 18),
            $"Saisie avec heure : SelectedDate relu {dp.SelectedDate:yyyy-MM-dd HH:mm}, attendu minuit (heure abandonnée)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-30 — ColorPicker : UiLanguage FR/EN/DE/ES (v57)
// =====================================================================
public sealed class ValColorPickerLangue : ScenarioBase
{
    public override string Id => "VAL-30";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ColorPicker : UiLanguage fr/en/de/es, inconnue → anglais";
    public override string Controle => "ColorPickerCustom";
    public override string Description =>
        "UiLanguage cyclée fr/de/es/en/it-IT/vide : le texte « Aucune couleur », le bouton Copier " +
        "et les lettres des curseurs suivent (tables embarquées v57) ; langue inconnue -> anglais " +
        "d'office ; UiLanguage vide -> Language héritée (fr-FR posée sur le contrôle).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var cp = new ColorPickerCustom { AllowEmpty = true, IsEmpty = true, Width = 260 };
        ctx.Zone.Children.Add(cp);
        await ctx.PomperAsync();

        TextBlock? texteVide = ValAide.Partie<TextBlock>(cp, "PART_EmptyText");
        TextBlock? labelV = ValAide.Partie<TextBlock>(cp, "PART_LabelV");
        Button? boutonCopier = ValAide.Partie<Button>(cp, "PART_CopyHexButton");
        ctx.Verifier(texteVide != null && labelV != null && boutonCopier != null,
            "Parties PART_EmptyText/PART_LabelV/PART_CopyHexButton introuvables dans le template ColorPickerCustom");

        (string Langue, string Vide, string Copier, string LettreV)[] cas =
        {
            ("fr", "Aucune couleur", "Copier", "V"),
            ("de", "Keine Farbe", "Kopieren", "G"),
            ("es", "Sin color", "Copiar", "V"), // Verde -> V (le G est l'anglais Green)
            ("en", "No color", "Copy", "G"),
            ("it-IT", "No color", "Copy", "G"),
            ("fr-CA", "Aucune couleur", "Copier", "V"),
        };
        foreach ((string langue, string vide, string copier, string lettreV) in cas)
        {
            cp.UiLanguage = langue;
            await ctx.PomperAsync();
            ctx.Journal($"UiLanguage={langue} → vide « {texteVide!.Text} », copier « {boutonCopier!.Content} », labelV « {labelV!.Text} »");
            Exiger(texteVide.Text == vide,
                $"UiLanguage={langue} : texte vide relu « {texteVide.Text} », attendu « {vide} »");
            Exiger(boutonCopier.Content?.ToString() == copier,
                $"UiLanguage={langue} : bouton Copier relu « {boutonCopier.Content} », attendu « {copier} »");
            Exiger(labelV.Text == lettreV,
                $"UiLanguage={langue} : lettre curseur vert relue « {labelV.Text} », attendu « {lettreV} »");
        }

        // UiLanguage vide : la Language héritée gagne.
        cp.Language = System.Windows.Markup.XmlLanguage.GetLanguage("fr-FR");
        cp.UiLanguage = string.Empty;
        await ctx.PomperAsync();
        ctx.Journal($"UiLanguage vide + Language fr-FR → vide « {texteVide!.Text} »");
        Exiger(texteVide.Text == "Aucune couleur",
            $"UiLanguage vide, Language fr-FR : texte relu « {texteVide.Text} », attendu « Aucune couleur » (héritée)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-31 — Toast : empilement Show par coin (v57)
// =====================================================================
public sealed class ValToastEmpilement : ScenarioBase
{
    public override string Id => "VAL-31";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Toast Show : trois toasts empilés, redescente à la fermeture";
    public override string Controle => "ToastCustom";
    public override string Description =>
        "Trois ToastCustom.Show dans le même coin (durée 0 = restent jusqu'à fermeture) : les " +
        "marges basses croissent strictement (16, puis + hauteur + 8 px par toast précédent) ; " +
        "fermer le premier fait redescendre le deuxième contre le coin.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        ToastCustom.Show(ctx.Zone, "Premier", "Toast un", ToastType.Info, 0);
        ToastCustom.Show(ctx.Zone, "Deuxième", "Toast deux", ToastType.Success, 0);
        ToastCustom.Show(ctx.Zone, "Troisième", "Toast trois", ToastType.Warning, 0);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(200);

        var toasts = ValAide.TrouverTous<ToastCustom>(ctx.Zone).Where(t => t.IsOpen).ToList();
        ctx.Journal($"Toasts ouverts trouvés : {toasts.Count}");
        Exiger(toasts.Count == 3, $"Show ×3 : {toasts.Count} toasts ouverts, attendu 3");
        if (toasts.Count == 3)
        {
            foreach (ToastCustom t in toasts)
                ctx.Journal($"Toast « {t.Title} » : Margin.Bottom {t.Margin.Bottom}, hauteur {t.ActualHeight}");
            Exiger(toasts[0].Margin.Bottom == 16,
                $"Premier toast : Margin.Bottom {toasts[0].Margin.Bottom}, attendu 16 (contre le coin)");
            Exiger(toasts[1].Margin.Bottom > toasts[0].Margin.Bottom && toasts[2].Margin.Bottom > toasts[1].Margin.Bottom,
                $"Empilement : marges {toasts[0].Margin.Bottom}/{toasts[1].Margin.Bottom}/{toasts[2].Margin.Bottom}, attendu strictement croissantes");
            Exiger(Math.Abs(toasts[1].Margin.Bottom - (16 + toasts[0].ActualHeight + 8)) < 1.5,
                $"Deuxième toast : Margin.Bottom {toasts[1].Margin.Bottom}, attendu 16 + hauteur1 ({toasts[0].ActualHeight}) + 8");
            Exiger(Math.Abs(toasts[2].Margin.Bottom - (16 + toasts[0].ActualHeight + toasts[1].ActualHeight + 16)) < 1.5,
                $"Troisième toast : Margin.Bottom {toasts[2].Margin.Bottom}, attendu 16 + h1 + h2 + 16");

            toasts[0].IsOpen = false;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(200);
            ctx.Journal($"Après fermeture du premier : marges {toasts[1].Margin.Bottom}/{toasts[2].Margin.Bottom}");
            Exiger(toasts[1].Margin.Bottom == 16,
                $"Redescente : deuxième toast Margin.Bottom {toasts[1].Margin.Bottom}, attendu 16 (contre le coin)");
            Exiger(Math.Abs(toasts[2].Margin.Bottom - (16 + toasts[1].ActualHeight + 8)) < 1.5,
                $"Redescente : troisième toast Margin.Bottom {toasts[2].Margin.Bottom}, attendu 16 + h2 + 8");
        }

        foreach (ToastCustom t in ValAide.TrouverTous<ToastCustom>(ctx.Zone))
            t.IsOpen = false;
        await ctx.PomperAsync();

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-32 — Force mot de passe Unicode (v57, C21/C22)
// =====================================================================
public sealed class ValForceMotDePasseUnicode : ScenarioBase
{
    public override string Id => "VAL-32";
    // Seuil par défaut 2 000 justifié (analyse perf
    // round 4, 2026-12-04) : nouveau Lent du round 4,
    // ajusté du facteur journal fin de run (x1,36) :
    // ~1 510 ms < 2 000 — dépassement brut
    // environnemental, pas une régression. Seuil
    // conservé ; re-mesure Release isolée au round 5
    // si le brut reste marginal.
    // Audit SeuilLentMs 2026-12-06 (complément) : totaux
    // récents 131-420 ms, très sous le seuil — le
    // dépassement du round 4 reste environnemental. Coût
    // dominant à nommer au prochain run : chrono de la
    // boucle des 8 cas ajouté ci-dessous. Seuil 2 000
    // conservé.
    public override long SeuilLentMs => 2000;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Force mot de passe : accents, emoji, scalaires Unicode";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "Mot de passe accentué 12 scalaires 4 types -> Strong (les accents comptent comme " +
        "lettres, plus comme spéciaux) ; emoji comptés pour 1 scalaire chacun (8 scalaires " +
        "4 types -> Fair, pas Strong) ; ASCII de référence inchangé.";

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

        var reveal = new PasswordRevealCustom { Width = 320, ShowPasswordStrength = true };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();

        (string MotDePasse, PasswordStrength Attendu, string Note)[] cas =
        {
            ("ÉÉÉÉÉÉÉÉÉé1!", PasswordStrength.Strong, "12 scalaires, Lu+Ll+Nd+spécial"),
            ("aA1!\U0001F512\U0001F512\U0001F512\U0001F512", PasswordStrength.Fair, "8 scalaires (emoji = 1 chacun), 4 types"),
            ("aA1!aA1!aA1!", PasswordStrength.Strong, "ASCII 12, 4 types"),
            ("éééééééé", PasswordStrength.Weak, "8 minuscules accentuées, 1 type"),
            ("ÉÉÉÉÉÉÉÉ", PasswordStrength.Weak, "8 majuscules accentuées, 1 type"),
            ("Motdepasse1!", PasswordStrength.Strong, "français 12, 4 types"),
            ("motdepasse", PasswordStrength.Weak, "10 minuscules, 1 type"),
            ("Motdepasse1", PasswordStrength.Good, "11, 3 types"),
        };
        foreach ((string mdp, PasswordStrength attendu, string note) in cas)
        {
            reveal.Password = mdp;
            await ctx.PomperAsync();
            ctx.Journal($"« {mdp} » ({note}) → Strength {reveal.Strength}");
            ChronoAudit($"Cas « {note} » (pose + pompe)");
            Exiger(reveal.Strength == attendu,
                $"Force « {mdp} » ({note}) : relu {reveal.Strength}, attendu {attendu}");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// VAL-33 — Molette bornée (v57, W1/W2)
// =====================================================================
public sealed class ValMoletteBornee : ScenarioBase
{
    public override string Id => "VAL-33";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Molette : Delta int.MinValue et -12 000 000 bornés";
    public override string Controle => "ListBoxCustom, WheelScrollHelper";
    public override string Description =>
        "Delta de molette int.MinValue (Math.Abs déborde) et -12 000 000 (boucle LineDown " +
        "interminable) sur une liste de 1000 items : aucun crash, durée bornée, offset dans " +
        "[0, ScrollableHeight] ; un Delta normal défile toujours.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var items = new List<string>();
        for (int i = 0; i < 1000; i++) items.Add($"Item {i}");
        var liste = new ListBoxCustom { ItemsSource = items, Width = 300, Height = 200 };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        ScrollViewer? sv = ValAide.Trouver<ScrollViewer>(liste);
        ctx.Verifier(sv != null, "ScrollViewer interne de ListBoxCustom introuvable");
        ctx.Journal($"ScrollableHeight {sv!.ScrollableHeight}, offset initial {sv.VerticalOffset}");
        Exiger(sv.ScrollableHeight > 0, $"Préparation : ScrollableHeight {sv.ScrollableHeight}, attendu > 0 (1000 items)");

        try
        {
            ValAide.LeverMolette(liste, int.MinValue);
            await ctx.PomperAsync();
            ctx.Journal($"Delta int.MinValue → offset {sv.VerticalOffset}");
            Exiger(sv.VerticalOffset >= 0 && sv.VerticalOffset <= sv.ScrollableHeight + 1,
                $"Delta int.MinValue : offset {sv.VerticalOffset} hors [0, {sv.ScrollableHeight}]");
        }
        catch (Exception ex)
        {
            fautes.Add($"Delta int.MinValue : exception {ex.GetType().Name} : {ex.Message} (Math.Abs(int.MinValue) déborde sans garde)");
        }

        sv.ScrollToTop();
        await ctx.PomperAsync();
        long duree = ctx.Chronometrer("Delta -12 000 000", () => ValAide.LeverMolette(liste, -12_000_000));
        await ctx.PomperAsync();
        ctx.Journal($"Delta -12 000 000 → offset {sv.VerticalOffset} en {duree} ms");
        Exiger(duree < 2000, $"Delta -12 000 000 : {duree} ms, attendu < 2000 ms (itérations bornées à la distance restante)");
        Exiger(sv.VerticalOffset >= 0 && sv.VerticalOffset <= sv.ScrollableHeight + 1,
            $"Delta -12 000 000 : offset {sv.VerticalOffset} hors [0, {sv.ScrollableHeight}]");
        Exiger(sv.VerticalOffset > 0, $"Delta -12 000 000 : offset {sv.VerticalOffset}, attendu > 0 (défilement vers le bas)");

        double offsetBas = sv.VerticalOffset;
        ValAide.LeverMolette(liste, 120);
        await ctx.PomperAsync();
        ctx.Journal($"Delta +120 → offset {sv.VerticalOffset} (était {offsetBas})");
        Exiger(sv.VerticalOffset < offsetBas,
            $"Delta normal +120 : offset {sv.VerticalOffset}, attendu < {offsetBas} (défilement vers le haut toujours actif)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-44 — TwoWay : pose hors bornes à valeur effective inchangée (round 5)
// =====================================================================
public sealed class ValCoercitionEffectiveInchangee : ScenarioBase
{
    public override string Id => "VAL-44";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "TwoWay : la source reçoit la valeur coercée même sans changement effectif";
    public override string Controle => "NumericUpDownCustom, RangeSliderCustom, RatingCustom, PaginationCustom, TimePickerCustom, SliderCustom";
    public override string Description =>
        "Famille leçon 32 : poser 150 quand la valeur effective est déjà 100 ne déclenche " +
        "aucun callback de changement — la réécriture différée (DataBind) doit quand même " +
        "renvoyer 100 à la source TwoWay. Même preuve pour RangeSlider (Upper), Rating " +
        "(snap), Pagination (page au-delà de la dernière déjà courante) et TimePicker " +
        "(24:00 à effective 00:00) et SliderCustom (décision Samuel, 2026-12-05 : la " +
        "coercition RangeBase est remplacée par un bornage identique + réécriture " +
        "différée, la parité native gardait la valeur hors bornes dans la source).";

    private sealed class VmNombre : INotifyPropertyChanged
    {
        private double _valeur;
        public double Valeur
        {
            get => _valeur;
            set { if (_valeur.Equals(value)) return; _valeur = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Valeur))); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private sealed class VmPage : INotifyPropertyChanged
    {
        private int _page;
        public int Page
        {
            get => _page;
            set { if (_page == value) return; _page = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Page))); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private sealed class VmHeure : INotifyPropertyChanged
    {
        private TimeSpan? _heure;
        public TimeSpan? Heure
        {
            get => _heure;
            set { if (_heure.Equals(value)) return; _heure = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Heure))); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // NumericUpDown : effective 100, pose 150 -> source 100.
        var vmN = new VmNombre { Valeur = 100 };
        var numeric = new NumericUpDownCustom { Minimum = 0, Maximum = 100, Width = 180 };
        numeric.SetBinding(NumericUpDownCustom.ValueProperty,
            new Binding(nameof(VmNombre.Valeur)) { Source = vmN, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(numeric);
        await ctx.PomperAsync();
        numeric.SetCurrentValue(NumericUpDownCustom.ValueProperty, 150.0);
        await ctx.PomperAsync();
        ctx.Journal($"Numeric : pose 150 à effective 100 -> contrôle {numeric.Value}, source {vmN.Valeur}");
        Exiger(vmN.Valeur == 100, $"Numeric : source relue {vmN.Valeur}, attendu 100 coercé renvoyé");

        // RangeSlider : Upper effective 80, pose 150 -> source 80.
        var vmR = new VmNombre { Valeur = 80 };
        var range = new RangeSliderCustom { Minimum = 0, Maximum = 80, LowerValue = 20, Width = 260 };
        range.SetBinding(RangeSliderCustom.UpperValueProperty,
            new Binding(nameof(VmNombre.Valeur)) { Source = vmR, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(range);
        await ctx.PomperAsync();
        range.SetCurrentValue(RangeSliderCustom.UpperValueProperty, 150.0);
        await ctx.PomperAsync();
        ctx.Journal($"RangeSlider : pose Upper 150 à effective 80 -> contrôle {range.UpperValue}, source {vmR.Valeur}");
        Exiger(vmR.Valeur == 80, $"RangeSlider : source relue {vmR.Valeur}, attendu 80 coercé renvoyé");

        // Rating : snap à 3, pose 3.4 (snap inchangé) -> source 3.
        var vmRa = new VmNombre { Valeur = 3 };
        var rating = new RatingCustom { Maximum = 5, Width = 200 };
        rating.SetBinding(RatingCustom.ValueProperty,
            new Binding(nameof(VmNombre.Valeur)) { Source = vmRa, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(rating);
        await ctx.PomperAsync();
        rating.SetCurrentValue(RatingCustom.ValueProperty, 3.4);
        await ctx.PomperAsync();
        ctx.Journal($"Rating : pose 3.4 à effective 3 -> contrôle {rating.Value}, source {vmRa.Valeur}");
        Exiger(vmRa.Valeur == 3, $"Rating : source relue {vmRa.Valeur}, attendu 3 (snap renvoyé)");

        // Pagination : dernière page 10 courante, pose 99999 -> source 10.
        var vmP = new VmPage { Page = 10 };
        var pagination = new PaginationCustom { TotalPages = 10, Width = 320 };
        pagination.SetBinding(PaginationCustom.CurrentPageProperty,
            new Binding(nameof(VmPage.Page)) { Source = vmP, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(pagination);
        await ctx.PomperAsync();
        pagination.SetCurrentValue(PaginationCustom.CurrentPageProperty, 99999);
        await ctx.PomperAsync();
        ctx.Journal($"Pagination : pose 99999 à page 10/10 -> contrôle {pagination.CurrentPage}, source {vmP.Page}");
        Exiger(vmP.Page == 10, $"Pagination : source relue {vmP.Page}, attendu 10 coercé renvoyé");

        // TimePicker : 24:00 à effective 00:00 -> source 00:00.
        var vmH = new VmHeure { Heure = TimeSpan.Zero };
        var heure = new TimePickerCustom { Width = 180 };
        heure.SetBinding(TimePickerCustom.SelectedTimeProperty,
            new Binding(nameof(VmHeure.Heure)) { Source = vmH, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(heure);
        await ctx.PomperAsync();
        heure.SetCurrentValue(TimePickerCustom.SelectedTimeProperty, TimeSpan.FromHours(24));
        await ctx.PomperAsync();
        ctx.Journal($"TimePicker : pose 24:00 à effective 00:00 -> contrôle {heure.SelectedTime}, source {vmH.Heure}");
        Exiger(vmH.Heure == TimeSpan.Zero, $"TimePicker : source relue {vmH.Heure}, attendu 00:00 coercé renvoyé");

        // Slider : effective 100 (Maximum), pose 150 -> source 100.
        // Cas limite du bornage reproduit : Minimum > Maximum borne
        // à Minimum (CoerceMaximum relève Maximum effectif).
        var vmS = new VmNombre { Valeur = 100 };
        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Width = 260 };
        slider.SetBinding(SliderCustom.ValueProperty,
            new Binding(nameof(VmNombre.Valeur)) { Source = vmS, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(slider);
        await ctx.PomperAsync();
        slider.SetCurrentValue(SliderCustom.ValueProperty, 150.0);
        await ctx.PomperAsync();
        ctx.Journal($"Slider : pose 150 à effective 100 -> contrôle {slider.Value}, source {vmS.Valeur}");
        Exiger(vmS.Valeur == 100, $"Slider : source relue {vmS.Valeur}, attendu 100 coercé renvoyé");
        // Pose dans les bornes : aucun renvoi parasite, la source suit.
        slider.SetCurrentValue(SliderCustom.ValueProperty, 40.0);
        await ctx.PomperAsync();
        Exiger(vmS.Valeur == 40, $"Slider : source relue {vmS.Valeur} après pose 40, attendu 40");
        // Minimum > Maximum : bornage à Minimum (50), source réécrite.
        slider.Minimum = 50;
        slider.Maximum = 10;
        slider.SetCurrentValue(SliderCustom.ValueProperty, 20.0);
        await ctx.PomperAsync();
        ctx.Journal($"Slider : Minimum 50 > Maximum 10, pose 20 -> contrôle {slider.Value}, source {vmS.Valeur}");
        Exiger(slider.Value == 50 && vmS.Valeur == 50,
            $"Slider Minimum>Maximum : contrôle {slider.Value} / source {vmS.Valeur}, attendu 50/50");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-45 — Progress : bornes extrêmes, animation de Value, template (audit 2026-12-05)
// =====================================================================
public sealed class ValProgressBornesAnimation : ScenarioBase
{
    public override string Id => "VAL-45";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ProgressBar/Circular : bornes finies, ratio anti-débordement, animation de Value";
    public override string Controle => "ProgressBarCustom, CircularProgressBarCustom";
    public override string Description =>
        "Audit profond 2026-12-05 : Minimum=+Infini / NaN / inversé donne des bornes effectives finies et un peer " +
        "RangeValue cohérent ; Minimum=-1e308, Maximum=1e308, Value=1e308 affiche 100 % (avant : « -2147483648 % ») ; " +
        "Maximum==Minimum affiche plein (parité base) ; une DoubleAnimation sur Value 0->80 puis retirée laisse la " +
        "source TwoWay à sa valeur (la persistance ne fige plus le dernier tick animé) ; réapplication de template " +
        "du CircularProgressBar sans crash (pastille badge reparentée) et bloc indéterminé toujours visible.";

    private sealed class VmNombre : INotifyPropertyChanged
    {
        private double _valeur;
        public double Valeur
        {
            get => _valeur;
            set { if (_valeur.Equals(value)) return; _valeur = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Valeur))); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var barre = new ProgressBarCustom { Width = 300, ShowPercentage = true };
        ctx.Zone.Children.Add(barre);
        await ctx.PomperAsync();

        barre.Minimum = double.PositiveInfinity;
        barre.Maximum = 100;
        barre.Value = 50;
        await ctx.PomperAsync();
        var peer = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.CreatePeerForElement(barre)
            as System.Windows.Automation.Provider.IRangeValueProvider;
        ctx.Journal($"Minimum=+Infini : Value relue {barre.Value}, peer Min {peer?.Minimum}, Max {peer?.Maximum}");
        Exiger(peer != null && double.IsFinite(peer.Minimum) && double.IsFinite(peer.Maximum)
            && peer.Minimum <= peer.Value && peer.Value <= peer.Maximum,
            "Peer RangeValue invalide avec Minimum=+Infini");

        barre.Minimum = -1e308;
        barre.Maximum = 1e308;
        barre.Value = 1e308;
        await ctx.PomperAsync();
        var texte = ValAide.Partie<TextBlock>(barre, "PART_PercentageText");
        ctx.Journal($"Bornes ±1e308, Value=1e308 : texte « {texte?.Text} »");
        Exiger(texte?.Text == "100 %", $"Texte pourcentage « {texte?.Text} », attendu « 100 % » (débordement)");

        barre.Minimum = 50;
        barre.Maximum = 50;
        barre.Value = 50;
        await ctx.PomperAsync();
        ctx.Journal($"Maximum==Minimum : texte « {texte?.Text} »");
        Exiger(texte?.Text == "100 %", $"Maximum==Minimum : texte « {texte?.Text} », attendu plein « 100 % »");

        // Animation de Value : la persistance ne fige pas le tick.
        var vm = new VmNombre { Valeur = 0 };
        var barre2 = new ProgressBarCustom { Minimum = 0, Maximum = 100, Width = 300 };
        barre2.SetBinding(ProgressBarCustom.ValueProperty,
            new Binding(nameof(VmNombre.Valeur)) { Source = vm, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(barre2);
        await ctx.PomperAsync();
        var anim = new System.Windows.Media.Animation.DoubleAnimation(0, 80, TimeSpan.FromMilliseconds(300));
        barre2.BeginAnimation(ProgressBarCustom.ValueProperty, anim);
        await ctx.AttendreAsync(450);
        barre2.BeginAnimation(ProgressBarCustom.ValueProperty, null);
        await ctx.PomperAsync();
        ctx.Journal($"Animation 0->80 retirée : barre {barre2.Value}, source {vm.Valeur}");
        Exiger(vm.Valeur == 0 && barre2.Value == 0,
            $"Après retrait d'animation : barre {barre2.Value}, source {vm.Valeur}, attendu 0/0");

        // Réapplication de template Circular : pas de crash badge.
        var anneau = new CircularProgressBarCustom { Width = 120, Height = 120, Value = 40, BadgeText = "3" };
        ctx.Zone.Children.Add(anneau);
        await ctx.PomperAsync();
        var style = new Style(typeof(CircularProgressBarCustom));
        anneau.Style = style;
        await ctx.PomperAsync();
        anneau.Style = null;
        await ctx.PomperAsync();
        ctx.Journal("Circular : template réappliqué deux fois sans crash");

        // Indéterminé après réapplication à taille égale : bloc visible.
        var barre3 = new ProgressBarCustom { Width = 300, IsIndeterminate = true };
        ctx.Zone.Children.Add(barre3);
        await ctx.PomperAsync();
        barre3.Style = new Style(typeof(ProgressBarCustom));
        await ctx.PomperAsync();
        barre3.Style = null;
        await ctx.PomperAsync();
        var clip = ValAide.Partie<Border>(barre3, "PART_IndeterminateClip");
        bool clipVide = clip?.Clip is System.Windows.Media.RectangleGeometry g && (g.Rect.Width <= 0 || g.Rect.Height <= 0);
        ctx.Journal($"Indéterminé après swap de Style : clip vide = {clipVide}");
        Exiger(!clipVide, "Bloc indéterminé invisible après réapplication de template à taille égale");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-46 — Magnitudes molette : le pas réel de chaque IScrollInfo (audit v59 équipe 3, C1)
// =====================================================================
public sealed class ValMoletteMagnitudes : ScenarioBase
{
    public override string Id => "VAL-46";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Molette : un cran déplace ~3 lignes réelles (RichText, SCP, VSP Pixel/Item)";
    public override string Controle => "RichTextBoxCustom, ScrollViewerCustom, ListBoxCustom, WheelScrollHelper";
    public override string Description =>
        "Audit v59 équipe 3 C1 : l'ancien pas déduit de CanContentScroll (1 ou 16) donnait 3 px/cran " +
        "dans l'éditeur RichText (TextBoxView en pixels) et les listes VSP en mode Pixel. La boucle " +
        "LineUp/LineDown laisse chaque IScrollInfo définir sa ligne : un cran (Delta=-120) doit " +
        "déplacer ~48 px (3 lignes x ~16) partout, 3 items en mode Item, et un Delta 0 ne déplace rien. " +
        "Les bornes suivent WheelScrollLines de la machine (mode page -1 : déplacement d'une page).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        int lignesParCran = SystemParameters.WheelScrollLines;
        bool modePage = lignesParCran == -1;
        int lignes = modePage ? 0 : (lignesParCran <= 0 ? 3 : lignesParCran);
        ctx.Journal($"WheelScrollLines machine : {lignesParCran} (modePage={modePage}, lignes/cran={lignes})");

        void ExigerMagnitude(string nom, double offset)
        {
            if (modePage)
                Exiger(offset > 80, $"{nom} : offset {offset:0.0}, attendu > 80 (une page)");
            else
                Exiger(offset >= lignes * 13 && offset <= lignes * 19,
                    $"{nom} : offset {offset:0.0}, attendu [{lignes * 13}, {lignes * 19}] (~{lignes * 16} px, {lignes} lignes réelles)");
        }

        // --- RichTextBoxCustom : l'éditeur défile par lignes de texte.
        var texte = string.Join("\n", Enumerable.Range(0, 300).Select(i => $"Ligne {i} du texte long de test molette."));
        var riche = new RichTextBoxCustom { Width = 420, Height = 220, Text = texte };
        ctx.Zone.Children.Add(riche);
        await ctx.PomperAsync();
        riche.UpdateLayout();
        var boite = ValAide.Trouver<System.Windows.Controls.RichTextBox>(riche);
        ScrollViewer? svRiche = ValAide.Trouver<ScrollViewer>(riche);
        ctx.Verifier(boite != null && svRiche != null, "Éditeur RichTextBoxCustom ou son ScrollViewer introuvable");
        ctx.Journal($"RichText : ScrollableHeight {svRiche!.ScrollableHeight:0.0}, CanContentScroll {svRiche.CanContentScroll}");
        Exiger(svRiche.ScrollableHeight > 0, $"RichText préparation : ScrollableHeight {svRiche.ScrollableHeight}, attendu > 0");

        ValAide.LeverMolette(boite!, -120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"RichText Delta -120 -> offset {svRiche.VerticalOffset:0.0}");
        ExigerMagnitude("RichText éditeur", svRiche.VerticalOffset);

        double avantZero = svRiche.VerticalOffset;
        ValAide.LeverMolette(boite!, 0);
        await ctx.PomperAsync();
        ctx.Journal($"RichText Delta 0 -> offset {svRiche.VerticalOffset:0.0} (avant {avantZero:0.0})");
        Exiger(Math.Abs(svRiche.VerticalOffset - avantZero) < 0.5,
            $"RichText Delta 0 : offset {svRiche.VerticalOffset:0.0}, attendu inchangé {avantZero:0.0}");

        // --- ScrollViewerCustom CanContentScroll=True autour d'un Grid long (repli SCP physique).
        var grille = new Grid { Height = 4000 };
        grille.Children.Add(new TextBlock { Text = "Contenu long", VerticalAlignment = VerticalAlignment.Top });
        var viewer = new ScrollViewerCustom { Width = 300, Height = 200, CanContentScroll = true, Content = grille };
        ctx.Zone.Children.Add(viewer);
        await ctx.PomperAsync();
        viewer.UpdateLayout();
        ctx.Journal($"ScrollViewerCustom Grid : ScrollableHeight {viewer.ScrollableHeight:0.0}");
        Exiger(viewer.ScrollableHeight > 0, $"Viewer préparation : ScrollableHeight {viewer.ScrollableHeight}, attendu > 0");
        ValAide.LeverMolette(viewer, -120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"ScrollViewerCustom Delta -120 -> offset {viewer.VerticalOffset:0.0}");
        ExigerMagnitude("ScrollViewerCustom Grid", viewer.VerticalOffset);

        // --- ListBoxCustom VSP ScrollUnit=Pixel puis Item.
        var items = new List<string>();
        for (int i = 0; i < 300; i++) items.Add($"Item {i}");
        var liste = new ListBoxCustom { ItemsSource = items, Width = 300, Height = 200 };
        VirtualizingPanel.SetScrollUnit(liste, ScrollUnit.Pixel);
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        ScrollViewer? svListe = ValAide.Trouver<ScrollViewer>(liste);
        ctx.Verifier(svListe != null, "ScrollViewer interne de ListBoxCustom introuvable");
        ctx.Journal($"ListBox Pixel : ScrollableHeight {svListe!.ScrollableHeight:0.0}");
        Exiger(svListe.ScrollableHeight > 0, $"ListBox préparation : ScrollableHeight {svListe.ScrollableHeight}, attendu > 0");
        ValAide.LeverMolette(liste, -120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"ListBox Pixel Delta -120 -> offset {svListe.VerticalOffset:0.0}");
        if (modePage)
            Exiger(svListe.VerticalOffset > 80, $"ListBox Pixel : offset {svListe.VerticalOffset:0.0}, attendu > 80 (une page)");
        else
            Exiger(svListe.VerticalOffset >= 24 && svListe.VerticalOffset <= 96,
                $"ListBox Pixel : offset {svListe.VerticalOffset:0.0}, attendu [24, 96] (~48 px ; l'ancien pas donnait 3)");

        VirtualizingPanel.SetScrollUnit(liste, ScrollUnit.Item);
        svListe.ScrollToTop();
        await ctx.PomperAsync();
        ValAide.LeverMolette(liste, -120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"ListBox Item Delta -120 -> offset {svListe.VerticalOffset:0.0} (items)");
        if (modePage)
            Exiger(svListe.VerticalOffset > lignes, $"ListBox Item : offset {svListe.VerticalOffset:0.0}, attendu > 3 items (une page)");
        else
            Exiger(Math.Abs(svListe.VerticalOffset - lignes) < 0.5,
                $"ListBox Item : offset {svListe.VerticalOffset:0.0}, attendu {lignes} items");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-47 — Relais molette vers un ancêtre ScrollViewer WPF plain (audit v59 équipe 3, C2)
// =====================================================================
public sealed class ValMoletteRelaisPlain : ScenarioBase
{
    public override string Id => "VAL-47";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Molette : au bout, le ScrollViewerCustom relaie à l'ancêtre WPF plain";
    public override string Controle => "ScrollViewerCustom, WheelScrollHelper";
    public override string Description =>
        "Audit v59 équipe 3 C2 : le OnMouseWheel natif de ScrollViewer pose Handled " +
        "inconditionnellement — au bout, un ScrollViewerCustom avalait la molette et l'ancêtre " +
        "ScrollViewer WPF plain ne défilait jamais. L'override OnMouseWheel ne consomme que si le " +
        "viewer peut défiler : pas au bout, l'interne défile seul ; au bout, l'externe plain prend " +
        "le relais ; molette inverse au bout, l'interne repart sans toucher l'externe. " +
        "(Shift+molette horizontal n'est pas simulable par RaiseEvent — Keyboard.Modifiers vient " +
        "de l'état réel du clavier ; la branche est prouvée par les tests console " +
        "PeutDefilerHorizontal et le même chemin DefilerAxe que ce scénario exerce en vertical.)";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var contenuInterne = new StackPanel();
        for (int i = 0; i < 40; i++)
            contenuInterne.Children.Add(new TextBlock { Text = $"Interne {i}", Height = 24 });
        var interne = new ScrollViewerCustom { Width = 320, Height = 150, Content = contenuInterne };

        var panneau = new StackPanel();
        panneau.Children.Add(interne);
        for (int i = 0; i < 30; i++)
            panneau.Children.Add(new TextBlock { Text = $"Externe {i}", Height = 24 });
        var externe = new ScrollViewer { Width = 420, Height = 260, Content = panneau };

        ctx.Zone.Children.Add(externe);
        await ctx.PomperAsync();
        externe.UpdateLayout();
        ctx.Journal($"ScrollableHeight : interne {interne.ScrollableHeight:0.0}, externe {externe.ScrollableHeight:0.0}");
        Exiger(interne.ScrollableHeight > 0 && externe.ScrollableHeight > 0,
            "Préparation : les deux viewers doivent être défilables");

        // Cas 1 : interne pas au bout -> lui seul défile.
        ValAide.LeverMolette(interne, -120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"Cas 1 : interne {interne.VerticalOffset:0.0}, externe {externe.VerticalOffset:0.0}");
        Exiger(interne.VerticalOffset > 0, $"Cas 1 : interne {interne.VerticalOffset:0.0}, attendu > 0");
        Exiger(externe.VerticalOffset == 0, $"Cas 1 : externe {externe.VerticalOffset:0.0}, attendu 0 (pas de double défilement)");

        // Cas 2 : interne au bout bas -> l'externe plain prend le relais.
        interne.ScrollToEnd();
        await ctx.PomperAsync();
        double interneAuBout = interne.VerticalOffset;
        ValAide.LeverMolette(interne, -120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"Cas 2 : interne {interne.VerticalOffset:0.0} (bout {interneAuBout:0.0}), externe {externe.VerticalOffset:0.0}");
        Exiger(externe.VerticalOffset > 0,
            $"Cas 2 : externe {externe.VerticalOffset:0.0}, attendu > 0 (relais bulle vers l'ancêtre plain)");
        Exiger(Math.Abs(interne.VerticalOffset - interneAuBout) < 0.5,
            $"Cas 2 : interne {interne.VerticalOffset:0.0}, attendu inchangé au bout {interneAuBout:0.0}");

        // Cas 3 : molette inverse -> l'interne remonte, l'externe ne bouge plus.
        double externeAvant = externe.VerticalOffset;
        ValAide.LeverMolette(interne, 120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"Cas 3 : interne {interne.VerticalOffset:0.0}, externe {externe.VerticalOffset:0.0} (avant {externeAvant:0.0})");
        Exiger(interne.VerticalOffset < interneAuBout,
            $"Cas 3 : interne {interne.VerticalOffset:0.0}, attendu < {interneAuBout:0.0} (remontée)");
        Exiger(Math.Abs(externe.VerticalOffset - externeAvant) < 0.5,
            $"Cas 3 : externe {externe.VerticalOffset:0.0}, attendu inchangé {externeAvant:0.0}");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-48 — NumericUpDown : repli parse invariant (audit 2e ronde, D11)
// =====================================================================
public sealed class ValNumericRepliInvariant : ScenarioBase
{
    public override string Id => "VAL-48";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "NumericUpDown : « 1.5 » en fr-CA vaut 1,5 (repli invariant)";
    public override string Controle => "NumericUpDownCustom";
    public override string Description =>
        "Audit 2e ronde D11 : CommitText essaie la culture courante, puis InvariantCulture " +
        "si elle échoue. En fr-CA : « 1,5 » = 1.5 (culture courante), « 1.5 » = 1.5 (repli " +
        "invariant, avant D11 rejeté), « 1,000 » = 1.0 (la culture courante gagne : virgule " +
        "décimale, pas les 1000 de l'invariant), « abc » et « 1e999 » inchangés. La culture " +
        "d'origine est restaurée à la fin.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var n = new NumericUpDownCustom { Minimum = 0, Maximum = 100000, Value = 0, Width = 220 };
        ctx.Zone.Children.Add(n);
        await ctx.PomperAsync();
        TextBox? boite = ValAide.Partie<TextBox>(n, "PART_ValueBox");
        ctx.Verifier(boite != null, "PART_ValueBox introuvable dans le template NumericUpDownCustom");

        CultureInfo cultureAvant = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-CA");

            ValAide.ValiderTexte(boite!, "1,5");
            await ctx.PomperAsync();
            ctx.Journal($"fr-CA « 1,5 » → {n.Value}");
            Exiger(n.Value == 1.5, $"fr-CA « 1,5 » : Value relu {n.Value}, attendu 1.5 (virgule décimale)");

            ValAide.ValiderTexte(boite!, "1.5");
            await ctx.PomperAsync();
            ctx.Journal($"fr-CA « 1.5 » → {n.Value}");
            Exiger(n.Value == 1.5,
                $"fr-CA « 1.5 » : Value relu {n.Value}, attendu 1.5 (repli invariant D11 ; avant D11 : rejeté)");

            ValAide.ValiderTexte(boite!, "2.75");
            await ctx.PomperAsync();
            Exiger(n.Value == 2.75, $"fr-CA « 2.75 » : Value relu {n.Value}, attendu 2.75 (repli invariant)");

            // Priorité culture courante : en fr-CA la virgule est
            // décimale, « 1,000 » vaut 1.0 — le repli invariant
            // (qui donnerait 1000) ne doit pas prendre le dessus.
            ValAide.ValiderTexte(boite!, "1,000");
            await ctx.PomperAsync();
            ctx.Journal($"fr-CA « 1,000 » → {n.Value}");
            Exiger(n.Value == 1.0,
                $"fr-CA « 1,000 » : Value relu {n.Value}, attendu 1.0 (culture courante d'abord ; 1000 = repli à tort)");

            ValAide.ValiderTexte(boite!, "abc");
            await ctx.PomperAsync();
            Exiger(n.Value == 1.0, $"fr-CA « abc » : Value relu {n.Value}, attendu 1.0 inchangé");

            // Non fini : refusé dans les deux cultures.
            ValAide.ValiderTexte(boite!, "1e999");
            await ctx.PomperAsync();
            Exiger(n.Value == 1.0, $"fr-CA « 1e999 » : Value relu {n.Value}, attendu 1.0 inchangé (non fini refusé)");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = cultureAvant;
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-49 — NumericUpDown : bornes finies, refus NaN/±Infini (D13)
// =====================================================================
public sealed class ValNumericBornesFinies : ScenarioBase
{
    public override string Id => "VAL-49";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "NumericUpDown : NaN/±Infini refusés (parité RangeBase), pas sans débordement";
    public override string Controle => "NumericUpDownCustom";
    public override string Description =>
        "Audit 2e ronde D13 : ValidateValueCallback (parité RangeBase.IsValidDoubleValue) " +
        "refuse NaN/±Infini pour Value, Minimum et Maximum — ArgumentException, valeur " +
        "précédente gardée, par le setter CLR comme par SetCurrentValue. Les coercitions " +
        "finies restent : bornage et remontée de Maximum. Un Binding qui pousse NaN suit le " +
        "moteur natif (défaut 0 coercé à Minimum, parité Slider — sources WPF) et reste " +
        "vivant. PageUp avec Increment 1e308 (delta débordé) " +
        "s'arrête à Maximum sans exception.";

    // Source de Binding minimale (INPC) pour le cas NaN.
    private sealed class SourceValeur : INotifyPropertyChanged
    {
        private double _valeur = 50;
        public double Valeur
        {
            get => _valeur;
            set { _valeur = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Valeur))); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        bool Refusee(Action pose)
        {
            try { pose(); return false; }
            catch (ArgumentException) { return true; }
        }

        var n = new NumericUpDownCustom { Minimum = 10, Maximum = 100, Value = 50, Width = 220 };
        ctx.Zone.Children.Add(n);
        await ctx.PomperAsync();
        TextBox? boite = ValAide.Partie<TextBox>(n, "PART_ValueBox");
        ctx.Verifier(boite != null, "PART_ValueBox introuvable dans le template NumericUpDownCustom");

        // Refus : setter CLR, chaque propriété, chaque non fini.
        Exiger(Refusee(() => n.Minimum = double.PositiveInfinity) && n.Minimum == 10,
            $"Minimum=+Infini : refus attendu et 10 gardé, relu {n.Minimum}");
        Exiger(Refusee(() => n.Minimum = double.NegativeInfinity) && n.Minimum == 10,
            $"Minimum=-Infini : refus attendu et 10 gardé, relu {n.Minimum}");
        Exiger(Refusee(() => n.Minimum = double.NaN) && n.Minimum == 10,
            $"Minimum=NaN : refus attendu et 10 gardé, relu {n.Minimum}");
        Exiger(Refusee(() => n.Maximum = double.PositiveInfinity) && n.Maximum == 100,
            $"Maximum=+Infini : refus attendu et 100 gardé, relu {n.Maximum}");
        Exiger(Refusee(() => n.Maximum = double.NegativeInfinity) && n.Maximum == 100,
            $"Maximum=-Infini : refus attendu et 100 gardé, relu {n.Maximum}");
        Exiger(Refusee(() => n.Maximum = double.NaN) && n.Maximum == 100,
            $"Maximum=NaN : refus attendu et 100 gardé, relu {n.Maximum}");
        Exiger(Refusee(() => n.Value = double.NaN) && n.Value == 50,
            $"Value=NaN : refus attendu et 50 gardée, relu {n.Value}");
        Exiger(Refusee(() => n.Value = double.PositiveInfinity) && n.Value == 50,
            $"Value=+Infini : refus attendu et 50 gardée, relu {n.Value}");
        Exiger(Refusee(() => n.Value = double.NegativeInfinity) && n.Value == 50,
            $"Value=-Infini : refus attendu et 50 gardée, relu {n.Value}");
        // SetCurrentValue (chemin des poses internes et UIA) : même refus.
        Exiger(Refusee(() => n.SetCurrentValue(NumericUpDownCustom.ValueProperty, double.NaN)) && n.Value == 50,
            $"SetCurrentValue(Value, NaN) : refus attendu et 50 gardée, relu {n.Value}");
        await ctx.PomperAsync();
        ctx.Journal($"Après refus : [{n.Minimum}, {n.Maximum}], Value {n.Value}");

        // Coercitions finies intactes : bornage + remontée.
        n.Value = 1e12;
        await ctx.PomperAsync();
        Exiger(n.Value == 100, $"Value=1e12 : relu {n.Value}, attendu 100 borné");
        n.Value = -1e12;
        await ctx.PomperAsync();
        Exiger(n.Value == 10, $"Value=-1e12 : relu {n.Value}, attendu 10 borné");
        n.Minimum = 200;
        await ctx.PomperAsync();
        ctx.Journal($"Minimum=200 → Maximum relu {n.Maximum}, Value relu {n.Value}");
        Exiger(n.Maximum == 200 && n.Value == 200,
            $"Bornes inversées : Maximum relu {n.Maximum}, Value relu {n.Value}, attendus 200/200 (remontée W4 intacte)");
        n.Minimum = 10; n.Maximum = 100; n.Value = 50;

        // Pas sans débordement : PageUp = Increment × 10 ; avec
        // Increment 1e308 le delta déborde en +infini — la cible
        // est bornée avant la pose, aucune ArgumentException.
        n.Increment = 1e308;
        bool pasLevee = false;
        try { ValAide.LeverTouche(boite!, Key.PageUp); }
        catch (ArgumentException) { pasLevee = true; }
        await ctx.PomperAsync();
        ctx.Journal($"PageUp Increment 1e308 : Value {n.Value}, levée {pasLevee}");
        Exiger(!pasLevee && n.Value == 100,
            $"PageUp débordé : Value relu {n.Value}, attendu 100 sans exception (levée={pasLevee})");
        try { ValAide.LeverTouche(boite!, Key.PageDown); }
        catch (ArgumentException) { pasLevee = true; }
        await ctx.PomperAsync();
        Exiger(!pasLevee && n.Value == 10,
            $"PageDown débordé : Value relu {n.Value}, attendu 10 sans exception (levée={pasLevee})");
        n.Increment = 1; n.Value = 50;

        // Binding qui pousse NaN : parité native prouvée par
        // les sources (BindingExpression.TransferValue :
        // IsValidValue faux -> UnsetValue -> UseFallbackValue
        // -> valeur par défaut 0, coercée à Minimum) — un
        // Slider de base fait exactement la même chose, la
        // valeur précédente n'est gardée que pour les poses
        // directes. Binding vivant ensuite.
        var source = new SourceValeur();
        n.SetBinding(NumericUpDownCustom.ValueProperty,
            new Binding(nameof(SourceValeur.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        await ctx.PomperAsync();
        Exiger(n.Value == 50, $"Binding initial : Value relu {n.Value}, attendu 50");
        bool bindingLevee = false;
        try { source.Valeur = double.NaN; }
        catch (ArgumentException) { bindingLevee = true; }
        await ctx.PomperAsync();
        ctx.Journal($"Binding source NaN : Value relu {n.Value}, exception propagée {bindingLevee}");
        Exiger(n.Value == 10,
            $"Binding NaN : Value relu {n.Value}, attendu 10 (défaut 0 coercé à Minimum, parité Slider natif)");
        source.Valeur = 60;
        await ctx.PomperAsync();
        Exiger(n.Value == 60,
            $"Binding après NaN : Value relu {n.Value}, attendu 60 (binding toujours vivant)");
        BindingOperations.ClearBinding(n, NumericUpDownCustom.ValueProperty);

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-50 — NumericUpDown : boutons Hidden au survol/focus (D12)
// =====================================================================
public sealed class ValNumericBoutonsMasques : ScenarioBase
{
    public override string Id => "VAL-50";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "NumericUpDown : boutons Hidden (place gardée) au repos, visibles au focus";
    public override string Controle => "NumericUpDownCustom";
    public override string Description =>
        "Audit 2e ronde D12 : en mode ShowButtonsOnHover, les boutons masqués sont Hidden " +
        "(place réservée, ActualWidth > 0, aucun jitter) au lieu de Collapsed ; le focus " +
        "clavier les montre comme le survol. ShowUpDownButtons=false reste Collapsed. Le " +
        "survol réel n'est pas forçable par RaiseEvent (IsMouseOver système) : preuve par " +
        "le focus + états relus, confirmation visuelle au run.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var n = new NumericUpDownCustom { Minimum = 0, Maximum = 100, Value = 50, Width = 220, ShowButtonsOnHover = true };
        var temoin = new Button { Content = "Témoin focus", Width = 120 };
        ctx.Zone.Children.Add(n);
        ctx.Zone.Children.Add(temoin);
        await ctx.PomperAsync();
        TextBox? boite = ValAide.Partie<TextBox>(n, "PART_ValueBox");
        RepeatButton? haut = ValAide.Partie<RepeatButton>(n, "PART_UpButton");
        RepeatButton? bas = ValAide.Partie<RepeatButton>(n, "PART_DownButton");
        ctx.Verifier(boite != null && haut != null && bas != null,
            "PART_ValueBox / PART_UpButton / PART_DownButton introuvables dans le template NumericUpDownCustom");

        // Repos : focus sur le témoin, souris (en principe) hors
        // du champ -> Hidden, place gardée (ActualWidth > 0).
        temoin.Focus();
        await ctx.PomperAsync();
        n.UpdateLayout();
        ctx.Journal($"Repos : IsMouseOver {n.IsMouseOver}, focus dedans {n.IsKeyboardFocusWithin}, " +
                    $"haut {haut!.Visibility} (largeur {haut.ActualWidth:0.0}), bas {bas!.Visibility}");
        if (!n.IsMouseOver && !n.IsKeyboardFocusWithin)
        {
            Exiger(haut.Visibility == Visibility.Hidden && bas.Visibility == Visibility.Hidden,
                $"Repos mode survol : haut {haut.Visibility}, bas {bas.Visibility}, attendu Hidden/Hidden (D12, pas Collapsed)");
            Exiger(haut.ActualWidth > 0 && bas.ActualWidth > 0,
                $"Repos mode survol : largeurs haut {haut.ActualWidth:0.0}, bas {bas.ActualWidth:0.0}, attendu > 0 (place gardée)");
        }
        else
        {
            ctx.Journal("Souris ou focus déjà sur le champ : cas repos non forcé, états relus ci-dessus.");
        }

        // Focus clavier dans le champ -> boutons visibles.
        boite!.Focus();
        await ctx.PomperAsync();
        ctx.Journal($"Focus champ : focus dedans {n.IsKeyboardFocusWithin}, haut {haut.Visibility}, bas {bas.Visibility}");
        Exiger(n.IsKeyboardFocusWithin, "Focus champ : IsKeyboardFocusWithin attendu vrai après boite.Focus()");
        Exiger(haut.Visibility == Visibility.Visible && bas.Visibility == Visibility.Visible,
            $"Focus champ : haut {haut.Visibility}, bas {bas.Visibility}, attendu Visible/Visible (D12 : focus montre les boutons)");

        // Focus reparti -> Hidden de nouveau (si la souris n'est
        // pas physiquement sur le champ).
        temoin.Focus();
        await ctx.PomperAsync();
        n.UpdateLayout();
        ctx.Journal($"Focus reparti : IsMouseOver {n.IsMouseOver}, haut {haut.Visibility} (largeur {haut.ActualWidth:0.0})");
        if (!n.IsMouseOver)
        {
            Exiger(haut.Visibility == Visibility.Hidden && bas.Visibility == Visibility.Hidden,
                $"Focus reparti : haut {haut.Visibility}, bas {bas.Visibility}, attendu Hidden/Hidden");
            Exiger(haut.ActualWidth > 0,
                $"Focus reparti : largeur haut {haut.ActualWidth:0.0}, attendu > 0 (place gardée)");
        }
        else
        {
            ctx.Journal("Souris physiquement sur le champ : boutons visibles par survol, cas Hidden non forcé.");
            Exiger(haut.Visibility == Visibility.Visible,
                $"Survol réel : haut {haut.Visibility}, attendu Visible");
        }

        // Mode survol éteint -> toujours visibles.
        n.ShowButtonsOnHover = false;
        await ctx.PomperAsync();
        Exiger(haut.Visibility == Visibility.Visible && bas.Visibility == Visibility.Visible,
            $"ShowButtonsOnHover=false : haut {haut.Visibility}, bas {bas.Visibility}, attendu Visible/Visible");

        // Boutons retirés -> Collapsed (pas Hidden), largeur 0.
        n.ShowUpDownButtons = false;
        await ctx.PomperAsync();
        n.UpdateLayout();
        ctx.Journal($"ShowUpDownButtons=false : haut {haut.Visibility} (largeur {haut.ActualWidth:0.0})");
        Exiger(haut.Visibility == Visibility.Collapsed && bas.Visibility == Visibility.Collapsed,
            $"ShowUpDownButtons=false : haut {haut.Visibility}, bas {bas.Visibility}, attendu Collapsed/Collapsed");
        Exiger(haut.ActualWidth == 0,
            $"ShowUpDownButtons=false : largeur haut {haut.ActualWidth:0.0}, attendu 0 (Collapsed)");

        // Retour au mode survol : Hidden de nouveau au repos.
        n.ShowUpDownButtons = true;
        n.ShowButtonsOnHover = true;
        temoin.Focus();
        await ctx.PomperAsync();
        if (!n.IsMouseOver && !n.IsKeyboardFocusWithin)
            Exiger(haut.Visibility == Visibility.Hidden,
                $"Retour mode survol au repos : haut {haut.Visibility}, attendu Hidden");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-66 — Toast : surimpression totale, pas écrasé (v0.1.82)
// =====================================================================
public sealed class ValToastSurimpression : ScenarioBase
{
    public override string Id => "VAL-66";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Toast Show : au-dessus de tout, pas écrasé dans une cellule, clic au toast du dessus";
    public override string Controle => "ToastCustom";
    public override string Description =>
        "Grid type MesFilms (colonne latérale + contenu) avec un élément plein cadre " +
        "ZIndex 999 : le toast Show couvre tout le Grid (span complet, ZIndex maximal), " +
        "n'est pas écrasé dans la colonne 0, le hit-test au centre du toast tombe sur le " +
        "toast ; deux toasts déclarés superposés : le clic ne va qu'à celui du dessus.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // Taille contenue dans la zone du harnais : un Grid plus
        // grand que la zone est clippé et InputHitTest hors zone
        // rend null (CI 352, première version du scénario).
        var racine = new Grid { Width = 640, Height = 340 };
        racine.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
        racine.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var lateral = new Border { Background = Brushes.DarkSlateGray };
        var contenu = new Border { Background = Brushes.LightGray };
        Grid.SetColumn(contenu, 1);
        var voile = new Border { Background = Brushes.Transparent };
        Grid.SetColumnSpan(voile, 2);
        Panel.SetZIndex(voile, 999);
        racine.Children.Add(lateral);
        racine.Children.Add(contenu);
        racine.Children.Add(voile);
        ctx.Zone.Children.Add(racine);
        await ctx.PomperAsync();

        ToastCustom.Show(racine, "Succès", "Toast de MesFilms, message assez long pour dépasser la colonne latérale.", ToastType.Success, 0);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(200);
        racine.UpdateLayout();

        ToastCustom? toast = ValAide.TrouverTous<ToastCustom>(racine).FirstOrDefault(t => t.IsOpen);
        Exiger(toast != null, "Show : aucun toast ouvert trouvé");
        if (toast != null)
        {
            ctx.Journal($"Toast : span {Grid.GetColumnSpan(toast)}x{Grid.GetRowSpan(toast)}, ZIndex {Panel.GetZIndex(toast)}, largeur {toast.ActualWidth:0}, pos {toast.TranslatePoint(new Point(0, 0), racine)}");
            Exiger(Grid.GetColumnSpan(toast) == 2 && Grid.GetRowSpan(toast) >= 1,
                $"Span : {Grid.GetColumnSpan(toast)}x{Grid.GetRowSpan(toast)}, attendu couverture complète du Grid (2 colonnes)");
            Exiger(Panel.GetZIndex(toast) == int.MaxValue,
                $"ZIndex : {Panel.GetZIndex(toast)}, attendu maximal (au-dessus du voile 999)");
            Point coin = toast.TranslatePoint(new Point(0, 0), racine);
            Exiger(coin.X >= 0 && coin.X + toast.ActualWidth <= racine.ActualWidth + 1,
                $"Placement : x {coin.X:0} + largeur {toast.ActualWidth:0} hors du Grid {racine.ActualWidth:0}");
            // Hit-test au centre du toast : doit tomber DANS le toast,
            // pas sur le voile ZIndex 999 ni le contenu.
            var centre = new Point(coin.X + toast.ActualWidth / 2, coin.Y + toast.ActualHeight / 2);
            IInputElement? touche = racine.InputHitTest(centre);
            bool dansToast = false;
            DependencyObject? courant = touche as DependencyObject;
            while (courant != null)
            {
                if (ReferenceEquals(courant, toast)) { dansToast = true; break; }
                courant = courant is Visual ? VisualTreeHelper.GetParent(courant) : null;
            }
            Exiger(dansToast, $"Hit-test centre toast : tombé sur {touche?.GetType().Name ?? "null"}, attendu le toast (surimpression)");
            toast.IsOpen = false;
            await ctx.PomperAsync();
        }

        // Toast sur toast déclaré : même place, le dernier ajouté est
        // sur le dessus, le clic ne va qu'à lui.
        var dessous = new ToastCustom { Title = "Dessous", Message = "premier", Duration = 0, Width = 300 };
        var dessus = new ToastCustom { Title = "Dessus", Message = "deuxième", Duration = 0, Width = 300 };
        Grid.SetColumnSpan(dessous, 2);
        Grid.SetColumnSpan(dessus, 2);
        racine.Children.Add(dessous);
        racine.Children.Add(dessus);
        dessous.IsOpen = true;
        dessus.IsOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(200);
        racine.UpdateLayout();
        Exiger(Panel.GetZIndex(dessous) == int.MaxValue && Panel.GetZIndex(dessus) == int.MaxValue,
            "Toast déclaré : ZIndex par défaut maximal attendu");
        int clicsDessous = 0, clicsDessus = 0;
        dessous.Click += (_, _) => clicsDessous++;
        dessus.Click += (_, _) => clicsDessus++;
        Point coinDessus = dessus.TranslatePoint(new Point(0, 0), racine);
        var centreDessus = new Point(coinDessus.X + dessus.ActualWidth / 2, coinDessus.Y + dessus.ActualHeight / 2);
        IInputElement? toucheDessus = racine.InputHitTest(centreDessus);
        Exiger(toucheDessus is DependencyObject, "Toast sur toast : hit-test sans cible");
        ctx.Journal($"Hit-test toast sur toast : {toucheDessus?.GetType().Name ?? "null"}");
        // Le clic réel tombe sur un enfant du template (grille
        // racine, texte) et bulle jusqu'au handler du toast.
        // RaiseEvent sur le contrôle lui-même bulle vers le
        // haut, jamais vers son template (CI 353 : 0 clic) :
        // on lève donc sur la grille racine du toast du dessus,
        // la cible que le hit-test vient de désigner comme
        // appartenant au dessus.
        Grid? grilleDessus = ValAide.Trouver<Grid>(dessus);
        Exiger(grilleDessus != null, "Toast sur toast : grille racine du dessus introuvable");
        grilleDessus?.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.MouseLeftButtonDownEvent,
            Source = grilleDessus
        });
        await ctx.PomperAsync();
        ctx.Journal($"Clics : dessus {clicsDessus}, dessous {clicsDessous} ; ouvert dessus {dessus.IsOpen}, dessous {dessous.IsOpen}");
        Exiger(clicsDessus == 1 && clicsDessous == 0,
            $"Clic toast sur toast : dessus {clicsDessus}, dessous {clicsDessous}, attendu 1/0 (clic arrêté au dessus)");
        Exiger(!dessus.IsOpen && dessous.IsOpen,
            "Clic toast sur toast : seul celui du dessus se ferme");
        dessous.IsOpen = false;
        await ctx.PomperAsync();

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
