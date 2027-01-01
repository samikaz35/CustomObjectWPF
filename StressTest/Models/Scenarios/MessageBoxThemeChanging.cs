using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Familles MSG + THC — MessageBoxCustom et ThemeChanging (nouveau v61)
// =====================================================================
//
// MessageBoxCustom.Show est modal : il bloque l'appelant pendant
// que ShowDialog pompe le Dispatcher. Le harnais répond donc par
// programme : un répondeur différé (BeginInvoke Background) attend
// la boîte, agit (Invoke UIA, touches routées, SendInput pour
// Ctrl+C) et ferme. Chaque attente est bornée : un minuteur
// chien de garde ferme toutes les boîtes après 10 s sans réponse
// (un scénario modal qui bloque = Gel), et le finally du
// répondeur ferme aussi. Aucune attente humaine.
//
// Correctif journal 282 (erreur de mesure, intention préservée) :
// le répondeur ne pompe plus avec ctx.PomperAsync — son
// échantillonneur arme des références fortes sur tout l'arbre
// et, quand sa pompe Background reste en attente après la
// fermeture modale, son watchdog ré-arme pendant le scénario
// suivant et retient ses contrôles (PERF-10 : 67 vivantes,
// PERF-12 : 75/75 — rétention du harnais, pas fuite librairie).
// Pompe légère à la place, Invoke UIA drainé (priorité Input)
// avant toute fermeture forcée, et répondeur attendu (borné)
// avant de rendre le résultat : aucun async void ne survit
// au scénario.
//
// Correctif journal 283 (mécanisme nommé) : la boîte ne
// s'affichait JAMAIS — le template posait des MultiBinding
// dont un Binding avait Source="{DynamicResource Theme*}",
// illégal (cible non-DependencyProperty) : instanciation du
// template en échec avant Loaded, catch de Show rendant le
// résultat d'Échap en ~30 ms. Le répondeur attendait une
// boîte IsLoaded qui n'existait pas (100 × 50 ms), ses
// assertions ne tournaient pas, et l'attente bornée de 3 s
// rendait le résultat quand même : MSG-03/05/08/09/10/11/12
// « OK » vacuums, MSG-01/02/04/06 en anomalie, MSG-07
// profondeur 1 (Loaded jamais levé), chaque affichage
// gonflé de 3 s (MSG-03/09/12 Lent). Correctif librairie
// (pinceaux posés en code) + harnais durci sans affaiblir
// d'assertion : le répondeur doit avoir VU la boîte et
// RÉPONDU, sinon anomalie nommée ; son attente s'annule dès
// que l'affichage rend (plus de boucle orpheline ni de
// FermerToutes dans le scénario suivant) ; un piège
// journal-seul applique le template une fois par processus
// et nomme l'exception/parties si l'instanciation échoue.

/// <summary>Helpers partagés des scénarios MSG.</summary>
internal static class MsgAide
{
    /// <summary>
    /// Pompe légère du répondeur modal : draine Background puis
    /// Input (l'Invoke UIA du peer bouton est asynchrone, en file
    /// à priorité Input — journal 282 : FermerToutes fermait la
    /// boîte avant le clic en file, résultat d'Échap au lieu du
    /// bouton invoqué). Aucun échantillonneur, aucune rétention.
    /// </summary>
    public static async Task PomperLegerAsync(ContexteScenario ctx)
    {
        await ctx.Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
        await ctx.Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Input);
    }

    /// <summary>
    /// Attend la boîte modale ouverte (borné : 100 × 50 ms).
    /// <paramref name="annule"/> vrai = l'affichage a déjà
    /// rendu sans boîte chargée (journal 283 : template en
    /// échec avant Loaded) : retour null immédiat au lieu
    /// d'une boucle orpheline de 5 s qui fermait les boîtes
    /// du scénario suivant.
    /// </summary>
    public static async Task<MessageBoxCustom?> AttendreBoiteAsync(ContexteScenario ctx,
        Func<bool>? annule = null)
    {
        for (int i = 0; i < 100; i++)
        {
            MessageBoxCustom? boite = Application.Current?.Windows
                .OfType<MessageBoxCustom>()
                .LastOrDefault(b => b.IsLoaded);
            if (boite != null) return boite;
            if (annule?.Invoke() == true) return null;
            await Task.Delay(50);
            await PomperLegerAsync(ctx);
        }
        return null;
    }

    private static bool _templateSonde;

    /// <summary>
    /// Piège journal 283 (journal-seul, une fois par
    /// processus) : instancie le template hors affichage et
    /// nomme l'exception ou les parties absentes. C'est
    /// l'instanciation qui levait (DynamicResource en
    /// Binding.Source) pendant que Show rendait le résultat
    /// d'Échap en silence. Aucune assertion : le verdict
    /// reste aux scénarios, le piège nomme le mécanisme.
    /// </summary>
    public static void SonderTemplate(ContexteScenario ctx)
    {
        if (_templateSonde) return;
        _templateSonde = true;
        MessageBoxCustom? sonde = null;
        try
        {
            sonde = new MessageBoxCustom();
            bool applique = sonde.ApplyTemplate();
            string parties = string.Join(",",
                new[] { "PART_Border", "PART_Root", "PART_IconHost", "PART_Scroll", "PART_MessageText", "PART_Button1", "PART_Button2", "PART_Button3" }
                .Select(nom => $"{nom}={(sonde.Template?.FindName(nom, sonde) == null ? "absent" : "présent")}"));
            ctx.Journal($"MSG piège template : ApplyTemplate={applique}, {parties}.");
        }
        catch (Exception ex)
        {
            Exception cause = ex;
            while (cause.InnerException != null) cause = cause.InnerException;
            ctx.Journal($"MSG piège template : instanciation en échec {ex.GetType().Name} : {ex.Message} (cause racine {cause.GetType().Name} : {cause.Message}).");
        }
        finally
        {
            try { sonde?.Close(); } catch { /* sonde jamais montrée */ }
        }
    }

    /// <summary>Ferme toutes les boîtes MessageBoxCustom ouvertes (filet anti-Gel).</summary>
    public static void FermerToutes()
    {
        if (Application.Current == null) return;
        foreach (MessageBoxCustom boite in Application.Current.Windows.OfType<MessageBoxCustom>().ToList())
        {
            try { boite.Close(); } catch { /* déjà fermée */ }
        }
    }

    /// <summary>
    /// Affiche une boîte via <paramref name="afficher"/> (appel
    /// bloquant) pendant que <paramref name="repondre"/> agit sur
    /// la boîte ouverte. Chien de garde : fermeture forcée après
    /// 10 s. Une anomalie du répondeur devient l'anomalie du
    /// scénario.
    /// </summary>
    public static async Task<MessageBoxResult> AfficherAsync(ContexteScenario ctx,
        Func<MessageBoxResult> afficher, Func<MessageBoxCustom, Task> repondre)
    {
        SonderTemplate(ctx);
        Exception? erreurReponse = null;
        bool boiteVue = false;
        bool reponseFaite = false;
        bool affichageRendu = false;
        Task repondeur = ctx.Zone.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                MessageBoxCustom? boite = await AttendreBoiteAsync(ctx, () => affichageRendu);
                if (boite == null)
                {
                    erreurReponse = new AnomalieException(
                        "La boîte MessageBoxCustom n'est jamais apparue chargée (Loaded) — affichage rendu sans réponse programmée (journal 283).");
                    return;
                }
                boiteVue = true;
                await repondre(boite);
                reponseFaite = true;
            }
            catch (Exception ex) { erreurReponse = ex; }
            finally
            {
                // Drainer l'Invoke UIA en file (Input) avant la
                // fermeture forcée : le clic doit poser le
                // résultat, pas le filet (journal 282).
                try { await PomperLegerAsync(ctx); } catch { /* fermeture au mieux */ }
                FermerToutes();
            }
        }, DispatcherPriority.Background).Task.Unwrap();

        var chien = new DispatcherTimer(DispatcherPriority.Background, ctx.Zone.Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(250),
        };
        int ticks = 0;
        chien.Tick += (_, _) =>
        {
            if (++ticks >= 40)
            {
                chien.Stop();
                ctx.Journal("Chien de garde MSG : fermeture forcée après 10 s sans réponse.");
                FermerToutes();
            }
        };
        chien.Start();
        MessageBoxResult resultat;
        try { resultat = afficher(); }
        finally { affichageRendu = true; chien.Stop(); FermerToutes(); }
        // Attendre le répondeur (borné) : aucun travail modal ne
        // survit au scénario (journal 282, rétention PERF).
        // Journal 283 : un répondeur non terminé, une boîte
        // jamais vue ou une réponse jamais faite = anomalie
        // nommée, jamais un OK vacuum (les assertions du
        // répondeur doivent avoir tourné).
        Task fini = await Task.WhenAny(repondeur, Task.Delay(3000));
        if (!ReferenceEquals(fini, repondeur))
            throw new AnomalieException(
                $"Répondeur MSG non terminé 3 s après l'affichage (boiteVue={boiteVue}, reponseFaite={reponseFaite}).");
        await PomperLegerAsync(ctx);
        if (erreurReponse != null)
        {
            if (erreurReponse is AnomalieException anomalie) throw anomalie;
            throw new AnomalieException($"Répondeur MSG : {erreurReponse.GetType().Name} : {erreurReponse.Message}");
        }
        ctx.Verifier(boiteVue && reponseFaite,
            $"Réponse programmée non prouvée (boiteVue={boiteVue}, reponseFaite={reponseFaite}).");
        return resultat;
    }

    /// <summary>Bouton de la boîte portant ce résultat (ou null).</summary>
    public static ButtonCustom? BoutonPour(MessageBoxCustom boite, MessageBoxResult resultat)
    {
        foreach (ButtonCustom bouton in Descendants<ButtonCustom>(boite))
        {
            if (bouton.Tag is MessageBoxResult r && r == resultat) return bouton;
        }
        return null;
    }

    /// <summary>Clique un bouton par son peer UIA (IInvokeProvider).</summary>
    public static void InvoquerBouton(ContexteScenario ctx, MessageBoxCustom boite, MessageBoxResult resultat)
    {
        ButtonCustom? bouton = BoutonPour(boite, resultat);
        ctx.Verifier(bouton != null, $"Bouton {resultat} introuvable dans la boîte.");
        AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(bouton!);
        ctx.Verifier(peer is IInvokeProvider, $"Le peer du bouton {resultat} n'expose pas IInvokeProvider.");
        ((IInvokeProvider)peer!).Invoke();
    }

    /// <summary>Envoie une touche routée (PreviewKeyDown + KeyDown + KeyUp) sur la cible.</summary>
    public static void EnvoyerTouche(UIElement cible, Key touche)
    {
        PresentationSource? source = PresentationSource.FromVisual(cible);
        if (source == null) return;
        cible.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        });
        cible.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.KeyDownEvent,
        });
        cible.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.KeyUpEvent,
        });
    }

    /// <summary>Tous les descendants visuels du type demandé.</summary>
    public static IEnumerable<T> Descendants<T>(DependencyObject racine) where T : DependencyObject
    {
        int n = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < n; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is T trouve) yield return trouve;
            foreach (T profond in Descendants<T>(enfant)) yield return profond;
        }
    }

    /// <summary>Partie de template nommée (ou null).</summary>
    public static T? Partie<T>(MessageBoxCustom boite, string nom) where T : class
        => boite.Template?.FindName(nom, boite) as T;
}

/// <summary>Helpers partagés des scénarios THC.</summary>
internal static class ThcAide
{
    public static Theme ThemeTest(string nom, string hexAccent) => new()
    {
        Name = nom,
        Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexAccent)),
    };

    /// <summary>Restaure le thème initial et retire les thèmes de test (après désabonnement des handlers).</summary>
    public static void Nettoyer(string? nomInitial, params string[] nomsTest)
    {
        try { ThemeManager.ApplyTheme(nomInitial ?? "Light"); } catch { /* restauration au mieux */ }
        foreach (string nom in nomsTest)
        {
            try { ThemeManager.UnregisterTheme(nom); } catch { /* idem */ }
        }
        try { ThemeManager.ApplyTheme(nomInitial ?? "Light"); } catch { /* idem */ }
    }
}

// ---------------------------------------------------------------------
// MSG-01 — Matrice boutons × résultats (Invoke UIA), libellés FR
// ---------------------------------------------------------------------
public sealed class Msg01MatriceBoutons : ScenarioBase
{
    public override string Id => "MSG-01";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Matrice boutons × résultats (Invoke UIA, libellés FR)";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "Chaque combinaison MessageBoxButton × chaque bouton : affichage modal, clic par peer UIA " +
        "(IInvokeProvider), résultat exact attendu ; libellés français vérifiés (UiLanguage fr-FR).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Coût dominant : 17 affichages modaux complets (création fenêtre + template + pompe) — plafond relevé en conséquence.
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        (MessageBoxButton Boutons, MessageBoxResult[] Attendus, string[] Libelles)[] matrice =
        {
            (MessageBoxButton.OK, new[] { MessageBoxResult.OK }, new[] { "OK" }),
            (MessageBoxButton.OKCancel, new[] { MessageBoxResult.OK, MessageBoxResult.Cancel }, new[] { "OK", "Annuler" }),
            (MessageBoxButton.YesNo, new[] { MessageBoxResult.Yes, MessageBoxResult.No }, new[] { "Oui", "Non" }),
            (MessageBoxButton.YesNoCancel, new[] { MessageBoxResult.Yes, MessageBoxResult.No, MessageBoxResult.Cancel }, new[] { "Oui", "Non", "Annuler" }),
            (MessageBoxCustom.RetryCancel, new[] { MessageBoxCustom.Retry, MessageBoxResult.Cancel }, new[] { "Réessayer", "Annuler" }),
            (MessageBoxCustom.AbortRetryIgnore, new[] { MessageBoxCustom.Abort, MessageBoxCustom.Retry, MessageBoxCustom.Ignore }, new[] { "Abandonner", "Réessayer", "Ignorer" }),
            (MessageBoxCustom.CancelTryContinue, new[] { MessageBoxResult.Cancel, MessageBoxCustom.TryAgain, MessageBoxCustom.Continue }, new[] { "Annuler", "Réessayer", "Continuer" }),
        };
        foreach (var (boutons, attendus, libelles) in matrice)
        {
            for (int i = 0; i < attendus.Length; i++)
            {
                MessageBoxResult cible = attendus[i];
                string libelleAttendu = libelles[i];
                ctx.Etape($"MSG-01 : {boutons} → {cible}");
                MessageBoxResult resultat = await MsgAide.AfficherAsync(ctx,
                    () => MessageBoxCustom.Show(null, "Texte MSG-01", "Titre MSG-01", boutons,
                        MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None,
                        b => b.UiLanguage = "fr-FR"),
                    async boite =>
                    {
                        await MsgAide.PomperLegerAsync(ctx);
                        ButtonCustom? bouton = MsgAide.BoutonPour(boite, cible);
                        if (bouton == null)
                            ctx.Journal($"MSG-01 piège : {boutons} boutons présents = [{string.Join(", ", MsgAide.Descendants<ButtonCustom>(boite).Select(b => $"{b.Content}/Tag={b.Tag}/{(int)boutons}"))}].");
                        ctx.Verifier(bouton != null, $"{boutons} : bouton {cible} absent.");
                        ctx.VerifierEgal(libelleAttendu, bouton!.Content as string, $"{boutons}/{cible} libellé FR");
                        MsgAide.InvoquerBouton(ctx, boite, cible);
                    });
                ctx.VerifierEgal(cible, resultat, $"{boutons} : résultat après Invoke {cible}");
            }
        }
    }
}

// ---------------------------------------------------------------------
// MSG-02 — Entrée / Échap par combinaison + bouton par défaut
// ---------------------------------------------------------------------
public sealed class Msg02EntreeEchap : ScenarioBase
{
    public override string Id => "MSG-02";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Entrée/Échap par combinaison, bouton par défaut, focus initial";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "Entrée active le bouton par défaut (et le bouton focalisé s'il diffère) ; Échap = Cancel, " +
        "ou No sans Cancel, ou None (OK seul, AbortRetryIgnore) ; focus initial sur le bouton par défaut.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Coût dominant : 12 affichages modaux + envois de touches — plafond relevé en conséquence.
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        (MessageBoxButton Boutons, MessageBoxResult Defaut, MessageBoxResult Echap)[] cas =
        {
            (MessageBoxButton.OK, MessageBoxResult.OK, MessageBoxResult.None),
            (MessageBoxButton.OKCancel, MessageBoxResult.OK, MessageBoxResult.Cancel),
            (MessageBoxButton.YesNo, MessageBoxResult.Yes, MessageBoxResult.No),
            (MessageBoxButton.YesNoCancel, MessageBoxResult.Yes, MessageBoxResult.Cancel),
            (MessageBoxCustom.RetryCancel, MessageBoxCustom.Retry, MessageBoxResult.Cancel),
            (MessageBoxCustom.AbortRetryIgnore, MessageBoxCustom.Abort, MessageBoxResult.None),
            (MessageBoxCustom.CancelTryContinue, MessageBoxResult.Cancel, MessageBoxResult.Cancel),
        };
        foreach (var (boutons, defaut, echap) in cas)
        {
            ctx.Etape($"MSG-02 : Entrée {boutons}");
            MessageBoxResult rEntree = await MsgAide.AfficherAsync(ctx,
                () => MessageBoxCustom.Show($"Entrée {boutons}", "MSG-02", boutons),
                async boite =>
                {
                    boite.Activate();
                    await MsgAide.PomperLegerAsync(ctx);
                    ButtonCustom? boutonDefaut = MsgAide.BoutonPour(boite, defaut);
                    ctx.Verifier(boutonDefaut != null && boutonDefaut.IsKeyboardFocused,
                        $"{boutons} : le focus initial n'est pas sur le bouton par défaut {defaut} (focus={Keyboard.FocusedElement?.GetType().Name}).");
                    MsgAide.EnvoyerTouche(boutonDefaut!, Key.Enter);
                });
            ctx.VerifierEgal(defaut, rEntree, $"{boutons} : Entrée");

            ctx.Etape($"MSG-02 : Échap {boutons}");
            MessageBoxResult rEchap = await MsgAide.AfficherAsync(ctx,
                () => MessageBoxCustom.Show($"Échap {boutons}", "MSG-02", boutons),
                async boite =>
                {
                    await MsgAide.PomperLegerAsync(ctx);
                    MsgAide.EnvoyerTouche(boite, Key.Escape);
                });
            ctx.VerifierEgal(echap, rEchap, $"{boutons} : Échap");
        }

        ctx.Etape("MSG-02 : bouton par défaut explicite + Entrée sur bouton focalisé");
        MessageBoxResult rDefaut = await MsgAide.AfficherAsync(ctx,
            () => MessageBoxCustom.Show("Défaut No", "MSG-02", MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question, MessageBoxResult.No),
            async boite =>
            {
                boite.Activate();
                await MsgAide.PomperLegerAsync(ctx);
                ButtonCustom? boutonNo = MsgAide.BoutonPour(boite, MessageBoxResult.No);
                ctx.Verifier(boutonNo != null && boutonNo.IsKeyboardFocused,
                    "Le focus initial n'est pas sur le bouton par défaut explicite (No).");
                // Focaliser Yes puis Entrée : le bouton focalisé gagne.
                ButtonCustom? boutonYes = MsgAide.BoutonPour(boite, MessageBoxResult.Yes);
                boutonYes!.Focus();
                Keyboard.Focus(boutonYes);
                await MsgAide.PomperLegerAsync(ctx);
                MsgAide.EnvoyerTouche(boutonYes, Key.Enter);
            });
        ctx.VerifierEgal(MessageBoxResult.Yes, rDefaut, "Entrée sur bouton focalisé Yes");
    }
}

// ---------------------------------------------------------------------
// MSG-03 — Propriétaire : défaut, explicite, fermé pendant affichage
// ---------------------------------------------------------------------
public sealed class Msg03Proprietaire : ScenarioBase
{
    public override string Id => "MSG-03";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Propriétaire par défaut, explicite et fermé pendant l'affichage";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "Sans propriétaire : résolution par défaut (fenêtre active du harnais, centré dessus). " +
        "Propriétaire explicite honoré. Propriétaire fermé pendant l'affichage : la boîte se ferme " +
        "sans crash avec le résultat d'Échap.";
    // Coût dominant : 3 affichages modaux + fenêtres témoins — plafond relevé en conséquence.
    public override long SeuilLentMs => 6000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Window? fenetreHarnais = Window.GetWindow(ctx.Zone);
        ctx.Etape("MSG-03 : propriétaire par défaut");
        await MsgAide.AfficherAsync(ctx,
            () => MessageBoxCustom.Show("Propriétaire par défaut", "MSG-03"),
            async boite =>
            {
                await MsgAide.PomperLegerAsync(ctx);
                ctx.Verifier(boite.Owner != null, "Propriétaire par défaut absent alors que le harnais a une fenêtre.");
                ctx.Verifier(ReferenceEquals(boite.Owner, fenetreHarnais),
                    $"Propriétaire par défaut = {boite.Owner?.Title}, fenêtre du harnais attendue.");
                ctx.Verifier(boite.WindowStartupLocation == WindowStartupLocation.CenterOwner,
                    "La boîte n'est pas centrée sur le propriétaire.");
                MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
            });

        var proprietaire = new Window { Title = "MSG-03 propriétaire", Width = 300, Height = 200, Left = 80, Top = 80 };
        proprietaire.Show();
        try
        {
            ctx.Etape("MSG-03 : propriétaire explicite");
            await MsgAide.AfficherAsync(ctx,
                () => MessageBoxCustom.Show(proprietaire, "Propriétaire explicite", "MSG-03"),
                async boite =>
                {
                    await MsgAide.PomperLegerAsync(ctx);
                    ctx.Verifier(ReferenceEquals(boite.Owner, proprietaire), "Propriétaire explicite non honoré.");
                    MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
                });

            ctx.Etape("MSG-03 : propriétaire fermé pendant l'affichage");
            MessageBoxResult r = await MsgAide.AfficherAsync(ctx,
                () => MessageBoxCustom.Show(proprietaire, "Fermeture du propriétaire", "MSG-03", MessageBoxButton.OKCancel),
                async boite =>
                {
                    await MsgAide.PomperLegerAsync(ctx);
                    // Piege journal 286 (journal seul) : nomme
                    // l'etat avant/apres la fermeture du
                    // proprietaire — si le Gel revient, on saura
                    // si la boite etait chargee/possedee et si
                    // elle l'est encore apres.
                    ctx.Journal($"MSG-03 piege : avant Close proprietaire charge={proprietaire.IsLoaded}, boite chargee={boite.IsLoaded}, Owner=proprietaire={ReferenceEquals(boite.Owner, proprietaire)}, proprietaire active={proprietaire.IsEnabled}.");
                    proprietaire.Close();
                    await MsgAide.PomperLegerAsync(ctx);
                    ctx.Journal($"MSG-03 piege : apres Close proprietaire charge={proprietaire.IsLoaded}, boite chargee={boite.IsLoaded}.");
                });
            ctx.VerifierEgal(MessageBoxResult.Cancel, r, "Résultat après fermeture du propriétaire (= Échap)");
        }
        finally
        {
            try { proprietaire.Close(); } catch { /* déjà fermée */ }
        }
    }
}

// ---------------------------------------------------------------------
// MSG-04 — Texte géant/hostile : bornes, défilement, PLAIN
// ---------------------------------------------------------------------
public sealed class Msg04TexteGeant : ScenarioBase
{
    public override string Id => "MSG-04";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Texte géant/hostile borné, défilement, texte PLAIN";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "2 000 000 de caractères : affichage borné à 50 000 + marqueur, défilement actif, fenêtre " +
        "dans la zone de travail, aucun gel. XAML/Markdown affichés littéralement (PLAIN). Titre géant tronqué.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Coût dominant : mesure/rendu d'un TextBlock de 50 000 caractères + défilement — plafond relevé en conséquence.
    public override long SeuilLentMs => 8000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string geant = new string('x', 2_000_000);
        ctx.Etape("MSG-04 : texte de 2 000 000 de caractères");
        MessageBoxResult r = await MsgAide.AfficherAsync(ctx,
            () => MessageBoxCustom.Show(geant, new string('T', 5000), MessageBoxButton.OKCancel),
            async boite =>
            {
                await MsgAide.PomperLegerAsync(ctx);
                TextBlock? texte = MsgAide.Partie<TextBlock>(boite, "PART_MessageText");
                ctx.Verifier(texte != null, "PART_MessageText absent.");
                ctx.Verifier(texte!.Text.Length <= 50_100,
                    $"Affichage non borné : {texte.Text.Length} caractères rendus.");
                ctx.Verifier(texte.Text.Contains("[text truncated for display]") || texte.Text.Contains("tronqué"),
                    "Marqueur de troncature absent.");
                ScrollViewer? defilement = MsgAide.Partie<ScrollViewer>(boite, "PART_Scroll");
                ctx.Verifier(defilement != null && defilement.ScrollableHeight > 0,
                    $"Défilement inactif (ScrollableHeight={defilement?.ScrollableHeight}).");
                Rect zone = SystemParameters.WorkArea;
                ctx.Verifier(boite.ActualHeight <= zone.Height && boite.ActualWidth <= zone.Width,
                    $"Fenêtre hors zone de travail : {boite.ActualWidth}×{boite.ActualHeight}.");
                ctx.Verifier((boite.Title?.Length ?? 0) <= 513,
                    $"Titre non tronqué : {boite.Title?.Length} caractères.");
                MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
            });
        ctx.VerifierEgal(MessageBoxResult.OK, r, "Texte géant : résultat");

        ctx.Etape("MSG-04 : texte PLAIN (XAML/Markdown littéraux)");
        const string hostile = "<Button Content=\"piege\"/> **gras** [lien](http://exemple) ‮inversé‬ \u0000fin";
        await MsgAide.AfficherAsync(ctx,
            () => MessageBoxCustom.Show(hostile, "MSG-04 PLAIN"),
            async boite =>
            {
                await MsgAide.PomperLegerAsync(ctx);
                TextBlock? texte = MsgAide.Partie<TextBlock>(boite, "PART_MessageText");
                ctx.Verifier(texte != null && texte.Text.Contains("<Button"),
                    "Le XAML du texte n'est pas affiché littéralement (interprétation ?).");
                ctx.Verifier(texte!.Text.Contains("**gras**"),
                    "Le Markdown du texte n'est pas affiché littéralement (interprétation ?).");
                ctx.Verifier(!MsgAide.Descendants<Controls.Button>(boite).Any(b => b is not ButtonCustom),
                    "Un bouton natif a été créé depuis le texte (interprétation XAML).");
                MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
            });
    }
}

// ---------------------------------------------------------------------
// MSG-05 — Bascule de thème boîte ouverte
// ---------------------------------------------------------------------
public sealed class Msg05ThemeEnDirect : ScenarioBase
{
    public override string Id => "MSG-05";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Bascule de thème pendant que la boîte est ouverte";
    public override string Controle => "MessageBoxCustom, ThemeManager";
    public override string Description =>
        "La boîte suit le thème actif en direct : ApplyTheme(Dark) boîte ouverte change le fond " +
        "rendu (DynamicResource ThemeBackground), puis retour au thème initial.";
    // Coût dominant : 2 bascules de thème complètes (invalidation des ressources) pendant l'affichage — plafond relevé en conséquence.
    public override long SeuilLentMs => 6000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        try
        {
            ThemeManager.ApplyTheme("Light");
            ctx.Etape("MSG-05 : Light → Dark boîte ouverte");
            await MsgAide.AfficherAsync(ctx,
                () => MessageBoxCustom.Show("Le fond doit suivre le thème", "MSG-05"),
                async boite =>
                {
                    await MsgAide.PomperLegerAsync(ctx);
                    Border? fond = MsgAide.Descendants<Border>(boite).FirstOrDefault();
                    ctx.Verifier(fond?.Background is SolidColorBrush, "Fond de la boîte illisible.");
                    Color avant = ((SolidColorBrush)fond!.Background).Color;
                    ctx.VerifierEgal(Colors.White, avant, "Fond sous Light");
                    ThemeManager.ApplyTheme("Dark");
                    await MsgAide.PomperLegerAsync(ctx);
                    Color apres = ((SolidColorBrush)fond.Background).Color;
                    Color attendu = ((SolidColorBrush)ThemeManager.Dark.Background).Color;
                    ctx.VerifierEgal(attendu, apres, "Fond après bascule Dark boîte ouverte");
                    MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
                });
        }
        finally { ThcAide.Nettoyer(nomInitial); }
    }
}

// ---------------------------------------------------------------------
// MSG-06 — Appel depuis un thread d'arrière-plan
// ---------------------------------------------------------------------
public sealed class Msg06ThreadArrierePlan : ScenarioBase
{
    public override string Id => "MSG-06";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Show depuis un thread d'arrière-plan (renvoi UI)";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "Task.Run appelle Show : la boîte s'affiche sur le thread d'interface (RenvoiUI), le " +
        "répondeur UIA clique Yes, le résultat revient au thread d'arrière-plan.";
    // Coût dominant : renvoi inter-thread + affichage modal — plafond relevé en conséquence.
    public override long SeuilLentMs => 6000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        ctx.Etape("MSG-06 : Show en Task.Run");
        MsgAide.SonderTemplate(ctx);
        Exception? erreurReponse = null;
        bool boiteVue = false;
        bool reponseFaite = false;
        bool affichageRendu = false;
        Task repondeur = ctx.Zone.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                MessageBoxCustom? boite = await MsgAide.AttendreBoiteAsync(ctx, () => affichageRendu);
                if (boite == null) { erreurReponse = new AnomalieException("Boîte d'arrière-plan jamais apparue chargée (Loaded)."); return; }
                boiteVue = true;
                await MsgAide.PomperLegerAsync(ctx);
                MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.Yes);
                reponseFaite = true;
            }
            catch (Exception ex) { erreurReponse = ex; }
            finally
            {
                try { await MsgAide.PomperLegerAsync(ctx); } catch { /* au mieux */ }
                MsgAide.FermerToutes();
            }
        }, DispatcherPriority.Background).Task.Unwrap();

        Task<MessageBoxResult> tache = Task.Run(() =>
            MessageBoxCustom.Show("Depuis l'arrière-plan", "MSG-06", MessageBoxButton.YesNo));
        Task terminee = await Task.WhenAny(tache, Task.Delay(15000));
        affichageRendu = true;
        if (!ReferenceEquals(terminee, tache)) MsgAide.FermerToutes();
        Task repondeurFini = await Task.WhenAny(repondeur, Task.Delay(3000));
        ctx.Verifier(ReferenceEquals(repondeurFini, repondeur),
            $"Répondeur MSG-06 non terminé 3 s après l'affichage (boiteVue={boiteVue}, reponseFaite={reponseFaite}).");
        ctx.Verifier(ReferenceEquals(terminee, tache), "Show d'arrière-plan sans retour après 15 s.");
        ctx.Verifier(boiteVue && reponseFaite,
            $"Réponse programmée MSG-06 non prouvée (boiteVue={boiteVue}, reponseFaite={reponseFaite}).");
        if (erreurReponse != null)
            throw erreurReponse is AnomalieException a ? a : new AnomalieException($"Répondeur MSG-06 : {erreurReponse.Message}");
        ctx.VerifierEgal(MessageBoxResult.Yes, await tache, "Résultat du Show d'arrière-plan");
    }
}

// ---------------------------------------------------------------------
// MSG-07 — Réentrance bornée
// ---------------------------------------------------------------------
public sealed class Msg07Reentrance : ScenarioBase
{
    public override string Id => "MSG-07";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Réentrance : Show depuis un handler, borne de profondeur";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "Show appelé depuis le Loaded de la boîte précédente s'imbrique proprement ; la récursion " +
        "sans fin est bornée à 16 boîtes (les appels au-delà rendent None), aucun gel.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Coût dominant : 16 affichages modaux imbriqués + fermetures en cascade — plafond relevé en conséquence.
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        int ouvertes = 0;
        void Configurer(MessageBoxCustom boite)
        {
            ouvertes++;
            int numero = ouvertes;
            boite.Loaded += (_, _) =>
            {
                // Récursion hostile : chaque boîte en ouvre une autre.
                // Piège journal 282 (journal seul) : nomme si le
                // Loaded part et ce que le Show imbriqué rend.
                ctx.Journal($"MSG-07 piège : Loaded boîte {numero}, Show imbriqué…");
                MessageBoxResult imbrique = MessageBoxCustom.Show(null, "imbriquée", "MSG-07", MessageBoxButton.OK,
                    MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None, Configurer);
                ctx.Journal($"MSG-07 piège : Show imbriqué boîte {numero} rendu {imbrique}, ouvertes={ouvertes}.");
            };
        }

        ctx.Etape("MSG-07 : récursion de Show bornée à 16");
        MsgAide.SonderTemplate(ctx);
        // Journal 284 : profondeur obtenue 15/16 — le Gel
        // MSG-03 juste avant (même shard) avait abandonné
        // sa boîte modale ouverte, qui consommait un niveau
        // de ProfondeurMax. Le correctif librairie MSG-03
        // (fermeture du propriétaire) supprime la cause ;
        // par isolation du harnais, on nomme et on ferme
        // ici toute boîte résiduelle avant de mesurer la
        // borne — l'assertion (16) est inchangée.
        int residuelles = Application.Current?.Windows.OfType<MessageBoxCustom>().Count(b => b.IsLoaded) ?? 0;
        if (residuelles > 0)
        {
            ctx.Journal($"MSG-07 piège : {residuelles} boîte(s) résiduelle(s) d'un scénario précédent — fermeture avant mesure de la borne.");
            MsgAide.FermerToutes();
            for (int i = 0; i < 40 && (Application.Current?.Windows.OfType<MessageBoxCustom>().Any(b => b.IsLoaded) ?? false); i++)
            {
                await Task.Delay(50);
                await MsgAide.PomperLegerAsync(ctx);
            }
        }
        Exception? erreurReponse = null;
        bool affichageRendu = false;
        Task repondeur = ctx.Zone.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                // Journal 282 : laisser la chaîne Loaded → Show
                // imbriqué atteindre la borne avant de fermer la
                // première boîte (fermer l'externe d'abord coupait
                // la récursion à 1). Borné : 40 × 50 ms, puis on
                // ferme ce qui est là et l'assertion juge.
                for (int i = 0; i < 40 && ouvertes < 16 && !affichageRendu; i++)
                {
                    await Task.Delay(50);
                    await MsgAide.PomperLegerAsync(ctx);
                }
                ctx.Journal($"MSG-07 piège : répondeur commence les fermetures, ouvertes={ouvertes}.");
                for (int i = 0; i < 40; i++)
                {
                    MessageBoxCustom? boite = await MsgAide.AttendreBoiteAsync(ctx, () => affichageRendu);
                    if (boite == null) break;
                    await MsgAide.PomperLegerAsync(ctx);
                    MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
                    await Task.Delay(50); await MsgAide.PomperLegerAsync(ctx);
                }
            }
            catch (Exception ex) { erreurReponse = ex; }
            finally
            {
                try { await MsgAide.PomperLegerAsync(ctx); } catch { /* au mieux */ }
                MsgAide.FermerToutes();
            }
        }, DispatcherPriority.Background).Task.Unwrap();

        MessageBoxResult r = MessageBoxCustom.Show(null, "externe", "MSG-07", MessageBoxButton.OK,
            MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None, Configurer);
        affichageRendu = true;
        Task repondeurFini = await Task.WhenAny(repondeur, Task.Delay(5000));
        ctx.Verifier(ReferenceEquals(repondeurFini, repondeur),
            $"Répondeur MSG-07 non terminé 5 s après l'affichage (ouvertes={ouvertes}).");
        await MsgAide.PomperLegerAsync(ctx);
        if (erreurReponse != null)
            throw erreurReponse is AnomalieException a ? a : new AnomalieException($"Répondeur MSG-07 : {erreurReponse.Message}");
        ctx.Journal($"MSG-07 : boîtes créées = {ouvertes} (borne 16 attendue).");
        ctx.VerifierEgal(16, ouvertes, "Profondeur de réentrance bornée");
        ctx.VerifierEgal(MessageBoxResult.OK, r, "Résultat de la boîte externe");
    }
}

// ---------------------------------------------------------------------
// MSG-08 — Ctrl+C : copie au format natif (SendInput réel)
// ---------------------------------------------------------------------
public sealed class Msg08CtrlC : ScenarioBase
{
    public override string Id => "MSG-08";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Ctrl+C copie titre + texte + boutons (format natif)";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "Ctrl+C réel (SendInput, fenêtre au premier plan) copie au presse-papiers le format natif : " +
        "tirets, titre, tirets, texte complet, tirets, libellés, tirets. Presse-papiers restauré.";
    // Coût dominant : SendInput + aller-retour presse-papiers système — plafond relevé en conséquence.
    public override long SeuilLentMs => 6000;

    [StructLayout(LayoutKind.Sequential)]
    private struct KeybdInput { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

    // Journal 286 (MSG-08) : l'union DOIT contenir MouseInput,
    // le plus grand membre de l'union INPUT native — sans lui,
    // Marshal.SizeOf<Input>() vaut 32 octets en x64 au lieu des
    // 40 natifs, SendInput rejette tout (retour 0) et aucun
    // Ctrl+C n'a jamais ete envoye (le presse-papiers relu,
    // « #008080 », etait le residu de VIE-17, meme shard :
    // Colors.Teal copie par le ColorPicker). HORM-04/VAL-64,
    // qui incluent MouseInput, fonctionnent. Erreur de mesure
    // du harnais, assertions inchangees et renforcees
    // (retour SendInput + sentinelle + premier plan prouves).
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeybdInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public uint type; public InputUnion union; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    private static Input Touche(ushort vk, bool relache) => new()
    {
        type = 1,
        union = new InputUnion { Keyboard = new KeybdInput { wVk = vk, dwFlags = relache ? 0x0002u : 0u } },
    };

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? ancienPressePapiers = null;
        try { if (Clipboard.ContainsText()) ancienPressePapiers = Clipboard.GetText(); } catch { /* occupé */ }
        try
        {
            // Sentinelle : distingue une copie absente (residu
            // d'un scenario precedent) d'une copie fausse.
            try { Clipboard.SetText("MSG-08-SENTINELLE"); } catch { /* occupe : la copie jugera */ }
            ctx.Etape("MSG-08 : Ctrl+C réel");
            await MsgAide.AfficherAsync(ctx,
                () => MessageBoxCustom.Show("Texte à copier MSG-08", "Titre MSG-08", MessageBoxButton.OKCancel),
                async boite =>
                {
                    boite.Activate();
                    await MsgAide.PomperLegerAsync(ctx);
                    ctx.Verifier(boite.IsActive, "La boîte n'est pas au premier plan (SendInput irait ailleurs).");
                    // Precondition SendInput prouvee, pas supposee :
                    // la fenetre de premier plan OS doit etre la
                    // boite (IsActive est intra-processus). Attente
                    // bornee en reactivant, puis assertion nommee.
                    IntPtr hwnd = new WindowInteropHelper(boite).Handle;
                    for (int i = 0; i < 40 && GetForegroundWindow() != hwnd; i++)
                    {
                        await Task.Delay(50);
                        boite.Activate();
                        await MsgAide.PomperLegerAsync(ctx);
                    }
                    ctx.Journal($"MSG-08 piege : premier plan OS = boite : {GetForegroundWindow() == hwnd}, taille INPUT={Marshal.SizeOf<Input>()}.");
                    ctx.Verifier(GetForegroundWindow() == hwnd,
                        "Premier plan OS different de la boite (SendInput irait ailleurs).");
                    uint envoyees = SendInput(4, new[] { Touche(0x11, false), Touche(0x43, false), Touche(0x43, true), Touche(0x11, true) },
                        Marshal.SizeOf<Input>());
                    ctx.Journal($"MSG-08 piege : SendInput a envoye {envoyees}/4 entrees.");
                    ctx.Verifier(envoyees == 4, $"SendInput a envoye {envoyees}/4 entrees (struct INPUT ou premier plan).");
                    await Task.Delay(300); await MsgAide.PomperLegerAsync(ctx);
                    string copie = "";
                    try { copie = Clipboard.GetText(); } catch { /* relu ci-dessous */ }
                    ctx.Journal($"MSG-08 : presse-papiers = [{copie.Replace("\r", "\\r").Replace("\n", "\\n")}]");
                    ctx.Verifier(copie.Contains("Titre MSG-08"), "Ctrl+C : titre absent de la copie.");
                    ctx.Verifier(copie.Contains("Texte à copier MSG-08"), "Ctrl+C : texte absent de la copie.");
                    ctx.Verifier(copie.Contains("---------------------------"), "Ctrl+C : tirets du format natif absents.");
                    ctx.Verifier(copie.Contains("OK"), "Ctrl+C : libellés de boutons absents.");
                    MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
                });
        }
        finally
        {
            try
            {
                if (ancienPressePapiers != null) Clipboard.SetText(ancienPressePapiers);
                else Clipboard.Clear();
            }
            catch { /* presse-papiers occupé : restauration au mieux */ }
        }
    }
}

// ---------------------------------------------------------------------
// MSG-09 — RightAlign / RtlReading
// ---------------------------------------------------------------------
public sealed class Msg09Rtl : ScenarioBase
{
    public override string Id => "MSG-09";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Options RightAlign et RtlReading";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "RightAlign aligne le texte à droite (LTR) ; RtlReading passe le contenu en droite-à-gauche " +
        "avec alignement à droite.";
    // Coût dominant : 2 affichages modaux — plafond relevé en conséquence.
    public override long SeuilLentMs => 5000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        ctx.Etape("MSG-09 : RightAlign");
        await MsgAide.AfficherAsync(ctx,
            () => MessageBoxCustom.Show("Aligné à droite", "MSG-09", MessageBoxButton.OK,
                MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.RightAlign),
            async boite =>
            {
                await MsgAide.PomperLegerAsync(ctx);
                TextBlock? texte = MsgAide.Partie<TextBlock>(boite, "PART_MessageText");
                Grid? racine = MsgAide.Partie<Grid>(boite, "PART_Root");
                ctx.Verifier(texte != null && texte.TextAlignment == TextAlignment.Right,
                    $"RightAlign : TextAlignment={texte?.TextAlignment}.");
                ctx.Verifier(racine != null && racine.FlowDirection == FlowDirection.LeftToRight,
                    $"RightAlign : FlowDirection={racine?.FlowDirection} (LTR attendu).");
                MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
            });

        ctx.Etape("MSG-09 : RtlReading");
        await MsgAide.AfficherAsync(ctx,
            () => MessageBoxCustom.Show("Lecture RTL", "MSG-09", MessageBoxButton.OK,
                MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.RtlReading),
            async boite =>
            {
                await MsgAide.PomperLegerAsync(ctx);
                TextBlock? texte = MsgAide.Partie<TextBlock>(boite, "PART_MessageText");
                Grid? racine = MsgAide.Partie<Grid>(boite, "PART_Root");
                ctx.Verifier(racine != null && racine.FlowDirection == FlowDirection.RightToLeft,
                    $"RtlReading : FlowDirection={racine?.FlowDirection}.");
                ctx.Verifier(texte != null && texte.TextAlignment == TextAlignment.Right,
                    $"RtlReading : TextAlignment={texte?.TextAlignment}.");
                MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
            });
    }
}

// ---------------------------------------------------------------------
// MSG-10 — UIA : rôle dialogue, nom, boutons invocables
// ---------------------------------------------------------------------
public sealed class Msg10Uia : ScenarioBase
{
    public override string Id => "MSG-10";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "UIA : fenêtre modale nommée, boutons invocables, texte lisible";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "Peer de la boîte : ControlType Window, classe MessageBoxCustom, nom = titre, pattern Window ; " +
        "peers des boutons nommés par libellé et invocables ; peer du texte lisible.";
    // Coût dominant : création des peers UIA de la fenêtre et des boutons — plafond relevé en conséquence.
    public override long SeuilLentMs => 5000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        ctx.Etape("MSG-10 : peers UIA");
        await MsgAide.AfficherAsync(ctx,
            () => MessageBoxCustom.Show(null, "Texte UIA MSG-10", "Titre UIA", MessageBoxButton.YesNo,
                MessageBoxImage.Question, MessageBoxResult.None, MessageBoxOptions.None, b => b.UiLanguage = "fr-FR"),
            async boite =>
            {
                await MsgAide.PomperLegerAsync(ctx);
                AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(boite);
                ctx.Verifier(peer != null, "Peer de la boîte absent.");
                ctx.VerifierEgal("Titre UIA", peer!.GetName(), "Nom UIA de la boîte (= titre)");
                ctx.VerifierEgal("MessageBoxCustom", peer.GetClassName(), "Classe UIA de la boîte");
                ctx.Verifier(peer.GetAutomationControlType() == AutomationControlType.Window,
                    $"ControlType UIA = {peer.GetAutomationControlType()} (Window attendu).");
                object? patternFenetre = peer.GetPattern(PatternInterface.Window);
                ctx.Journal($"MSG-10 piege : peer={peer.GetType().Name}, pattern Window={(patternFenetre?.GetType().Name ?? "null")}.");
                ctx.Verifier(patternFenetre is IWindowProvider, "Pattern Window absent (IWindowProvider attendu).");
                var fenetreUia = (IWindowProvider)patternFenetre!;
                ctx.Verifier(fenetreUia.IsModal, "Pattern Window : IsModal faux sur une boîte modale.");
                ctx.Verifier(!fenetreUia.Maximizable && !fenetreUia.Minimizable,
                    $"Pattern Window : Maximizable={fenetreUia.Maximizable}, Minimizable={fenetreUia.Minimizable} (faux attendus).");
                ctx.Verifier(!peer.IsOffscreen(), "La boîte est signalée hors écran.");

                ButtonCustom? oui = MsgAide.BoutonPour(boite, MessageBoxResult.Yes);
                AutomationPeer? peerOui = UIElementAutomationPeer.CreatePeerForElement(oui!);
                ctx.Verifier(peerOui is IInvokeProvider, "Peer du bouton Oui sans IInvokeProvider.");
                ctx.VerifierEgal("Oui", peerOui!.GetName(), "Nom UIA du bouton Oui");

                TextBlock? texte = MsgAide.Partie<TextBlock>(boite, "PART_MessageText");
                AutomationPeer? peerTexte = UIElementAutomationPeer.CreatePeerForElement(texte!);
                ctx.Verifier(peerTexte != null && peerTexte.GetName().Contains("Texte UIA MSG-10"),
                    "Le texte du message n'est pas lisible par UIA.");

                MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.No);
            });
    }
}

// ---------------------------------------------------------------------
// MSG-11 — Arguments invalides + rappel hostile (filet 0)
// ---------------------------------------------------------------------
public sealed class Msg11ArgumentsHostiles : ScenarioBase
{
    public override string Id => "MSG-11";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Arguments invalides (parité native) et rappel de personnalisation hostile";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "Texte/propriétaire null = ArgumentNullException ; énumérations invalides et bouton par défaut " +
        "hors ensemble = InvalidEnumArgumentException ; ServiceNotification+DefaultDesktopOnly = " +
        "ArgumentException. Un rappel configure qui lève n'empêche pas l'affichage. Filet Dispatcher : 0.";
    // Coût dominant : 1 affichage modal (cas configure hostile) — plafond relevé en conséquence.
    public override long SeuilLentMs => 5000;

    private static void AttendreException<T>(ContexteScenario ctx, Action action, string quoi) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        catch (Exception ex)
        {
            throw new AnomalieException($"{quoi} : {typeof(T).Name} attendue, {ex.GetType().Name} reçue ({ex.Message}).");
        }
        throw new AnomalieException($"{quoi} : aucune exception levée.");
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        ctx.Etape("MSG-11 : exceptions d'arguments");
        AttendreException<ArgumentNullException>(ctx, () => MessageBoxCustom.Show(null!), "texte null");
        AttendreException<ArgumentNullException>(ctx, () => MessageBoxCustom.Show((Window)null!, "texte"), "propriétaire null");
        AttendreException<InvalidEnumArgumentException>(ctx,
            () => MessageBoxCustom.Show("t", "c", (MessageBoxButton)99), "boutons invalides");
        AttendreException<InvalidEnumArgumentException>(ctx,
            () => MessageBoxCustom.Show("t", "c", MessageBoxButton.OK, (MessageBoxImage)7), "icône invalide");
        AttendreException<InvalidEnumArgumentException>(ctx,
            () => MessageBoxCustom.Show("t", "c", MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.Yes),
            "bouton par défaut hors ensemble");
        AttendreException<InvalidEnumArgumentException>(ctx,
            () => MessageBoxCustom.Show("t", "c", MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, (MessageBoxOptions)0x1),
            "options invalides");
        AttendreException<ArgumentException>(ctx,
            () => MessageBoxCustom.Show("t", "c", MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None,
                MessageBoxOptions.ServiceNotification | MessageBoxOptions.DefaultDesktopOnly),
            "ServiceNotification + DefaultDesktopOnly");

        ctx.Etape("MSG-11 : configure qui lève");
        MessageBoxResult r = await MsgAide.AfficherAsync(ctx,
            () => MessageBoxCustom.Show(null, "configure hostile", "MSG-11", MessageBoxButton.OKCancel,
                MessageBoxImage.Warning, MessageBoxResult.None, MessageBoxOptions.None,
                _ => throw new InvalidOperationException("rappel hostile MSG-11")),
            async boite =>
            {
                await MsgAide.PomperLegerAsync(ctx);
                ctx.Verifier(boite.IsLoaded, "La boîte ne s'est pas affichée malgré le rappel hostile.");
                MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.Cancel);
            });
        ctx.VerifierEgal(MessageBoxResult.Cancel, r, "Résultat après configure hostile");
    }
}

// ---------------------------------------------------------------------
// MSG-12 — Icônes + surcharge des pinceaux
// ---------------------------------------------------------------------
public sealed class Msg12IconesPinceaux : ScenarioBase
{
    public override string Id => "MSG-12";
    public override string Groupe => "MessageBoxCustom";
    public override string Titre => "Icônes (4 + None) et surcharge des pinceaux";
    public override string Controle => "MessageBoxCustom";
    public override string Description =>
        "Chaque icône affiche son glyphe vectoriel (None = hôte replié) ; les pinceaux posés par " +
        "configure (fond, boutons) gagnent sur le thème.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Coût dominant : 6 affichages modaux (5 icônes + surcharge) — plafond relevé en conséquence.
    public override long SeuilLentMs => 8000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        foreach (MessageBoxImage icone in new[]
        {
            MessageBoxImage.Asterisk, MessageBoxImage.Question, MessageBoxImage.Exclamation,
            MessageBoxImage.Hand, MessageBoxImage.None,
        })
        {
            ctx.Etape($"MSG-12 : icône {icone}");
            await MsgAide.AfficherAsync(ctx,
                () => MessageBoxCustom.Show($"Icône {icone}", "MSG-12", MessageBoxButton.OK, icone),
                async boite =>
                {
                    await MsgAide.PomperLegerAsync(ctx);
                    Grid? hote = MsgAide.Partie<Grid>(boite, "PART_IconHost");
                    ctx.Verifier(hote != null, "PART_IconHost absent.");
                    if (icone == MessageBoxImage.None)
                    {
                        ctx.Verifier(hote!.Visibility == Visibility.Collapsed && hote.Children.Count == 0,
                            "Icône None : hôte visible ou non vide.");
                    }
                    else
                    {
                        ctx.Verifier(hote!.Visibility == Visibility.Visible && hote.Children.Count == 2,
                            $"Icône {icone} : hôte {hote.Visibility}, {hote.Children.Count} enfants (2 attendus).");
                    }
                    MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
                });
        }

        ctx.Etape("MSG-12 : surcharge des pinceaux");
        await MsgAide.AfficherAsync(ctx,
            () => MessageBoxCustom.Show(null, "Pinceaux surchargés", "MSG-12", MessageBoxButton.OK,
                MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None,
                b =>
                {
                    b.MessageBackground = Brushes.Red;
                    b.ButtonBackground = Brushes.Blue;
                }),
            async boite =>
            {
                await MsgAide.PomperLegerAsync(ctx);
                Border? fond = MsgAide.Descendants<Border>(boite).FirstOrDefault();
                ctx.Verifier(fond?.Background is SolidColorBrush fb && fb.Color == Colors.Red,
                    $"Fond surchargé non appliqué : {fond?.Background}.");
                ButtonCustom? bouton = MsgAide.BoutonPour(boite, MessageBoxResult.OK);
                ctx.Verifier(bouton?.Background is SolidColorBrush bb && bb.Color == Colors.Blue,
                    $"Fond de bouton surchargé non appliqué : {bouton?.Background}.");
                MsgAide.InvoquerBouton(ctx, boite, MessageBoxResult.OK);
            });
    }
}

// ---------------------------------------------------------------------
// THC-01 — Ordre : Changing (ancien encore actif) → install → Changed
// ---------------------------------------------------------------------
public sealed class Thc01Ordre : ScenarioBase
{
    public override string Id => "THC-01";
    public override string Groupe => "Personnalisation";
    public override string Titre => "ThemeChanging avant installation, ThemeChanged après";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Ordre prouvé : ThemeChanging (OldTheme/NewTheme/Name corrects, Current vaut encore l'ancien " +
        "thème, ressources pas encore installées) → installation → ThemeChanged (Current = nouveau).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        ThemeManager.RegisterTheme("THC-A", ThcAide.ThemeTest("THC-A", "#FF111111"));
        var journal = new List<string>();
        EventHandler<ThemeChangingEventArgs> surChanging = (_, e) =>
        {
            journal.Add("changing");
            ctx.Journal($"THC-01 changing : {e.OldTheme?.Name} → {e.NewTheme.Name} (Name={e.Name}), Current={ThemeManager.Current?.Name}");
            if (!ReferenceEquals(ThemeManager.Current, e.OldTheme))
                journal.Add("changing-current-faux");
            object? accent = Application.Current?.Resources[ThemeManager.AccentKey];
            if (accent is SolidColorBrush b && b.Color == Color.FromRgb(0x11, 0x11, 0x11))
                journal.Add("changing-ressources-deja-installees");
        };
        EventHandler<ThemeChangedEventArgs> surChanged = (_, e) =>
        {
            journal.Add("changed");
            if (!ReferenceEquals(ThemeManager.Current, e.NewTheme))
                journal.Add("changed-current-faux");
        };
        ThemeManager.ThemeChanging += surChanging;
        ThemeManager.ThemeChanged += surChanged;
        try
        {
            ThemeManager.ApplyTheme("Light");
            journal.Clear();
            ctx.Etape("THC-01 : ApplyTheme(THC-A)");
            bool ok = ThemeManager.ApplyTheme("THC-A");
            ctx.Verifier(ok, "ApplyTheme(THC-A) a retourné faux sans veto.");
            ctx.VerifierEgal("changing,changed", string.Join(",", journal), "Ordre des événements");
            ctx.VerifierEgal("THC-A", ThemeManager.CurrentName, "CurrentName après bascule");
        }
        finally
        {
            ThemeManager.ThemeChanging -= surChanging;
            ThemeManager.ThemeChanged -= surChanged;
            ThcAide.Nettoyer(nomInitial, "THC-A");
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// THC-02 — Veto
// ---------------------------------------------------------------------
public sealed class Thc02Veto : ScenarioBase
{
    public override string Id => "THC-02";
    public override string Groupe => "Personnalisation";
    public override string Titre => "Veto ThemeChanging : état intact, retour faux, pas de ThemeChanged";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Cancel = true : ressources, Current et CurrentName inchangés, ThemeChanged jamais levé, " +
        "ApplyTheme(string) retourne false ; les handlers suivants sont quand même appelés.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        ThemeManager.RegisterTheme("THC-A", ThcAide.ThemeTest("THC-A", "#FF222222"));
        int changed = 0;
        bool secondAppele = false;
        EventHandler<ThemeChangingEventArgs> veto = (_, e) => { if (e.Name == "THC-A") e.Cancel = true; };
        EventHandler<ThemeChangingEventArgs> second = (_, _) => secondAppele = true;
        EventHandler<ThemeChangedEventArgs> surChanged = (_, _) => changed++;
        ThemeManager.ThemeChanging += veto;
        ThemeManager.ThemeChanging += second;
        ThemeManager.ThemeChanged += surChanged;
        try
        {
            ThemeManager.ApplyTheme("Light");
            changed = 0; secondAppele = false;
            Theme? avant = ThemeManager.Current;
            object? accentAvant = Application.Current?.Resources[ThemeManager.AccentKey];
            ctx.Etape("THC-02 : ApplyTheme(THC-A) vetoé");
            bool ok = ThemeManager.ApplyTheme("THC-A");
            ctx.Verifier(!ok, "ApplyTheme vetoé n'a pas retourné faux.");
            ctx.Verifier(ReferenceEquals(ThemeManager.Current, avant), "Current a bougé malgré le veto.");
            ctx.VerifierEgal("Light", ThemeManager.CurrentName, "CurrentName après veto");
            ctx.VerifierEgal(0, changed, "ThemeChanged levés malgré le veto");
            ctx.Verifier(secondAppele, "Le handler suivant le veto n'a pas été appelé (émission isolée).");
            ctx.Verifier(ReferenceEquals(Application.Current?.Resources[ThemeManager.AccentKey], accentAvant),
                "Les ressources ont bougé malgré le veto.");
        }
        finally
        {
            ThemeManager.ThemeChanging -= veto;
            ThemeManager.ThemeChanging -= second;
            ThemeManager.ThemeChanged -= surChanged;
            ThcAide.Nettoyer(nomInitial, "THC-A");
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// THC-03 — Handler qui lève : échec fermé
// ---------------------------------------------------------------------
public sealed class Thc03HandlerLeve : ScenarioBase
{
    public override string Id => "THC-03";
    public override string Groupe => "Personnalisation";
    public override string Titre => "Handler ThemeChanging qui lève : bascule annulée, exception relancée";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Échec fermé : la bascule est annulée, les handlers suivants sont quand même appelés, la " +
        "première exception remonte à l'appelant, l'état reste inchangé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        ThemeManager.RegisterTheme("THC-A", ThcAide.ThemeTest("THC-A", "#FF333333"));
        bool secondAppele = false;
        int changed = 0;
        EventHandler<ThemeChangingEventArgs> fautif = (_, e) =>
        {
            if (e.Name == "THC-A") throw new InvalidOperationException("THC-03 fautif");
        };
        EventHandler<ThemeChangingEventArgs> second = (_, _) => secondAppele = true;
        EventHandler<ThemeChangedEventArgs> surChanged = (_, _) => changed++;
        ThemeManager.ThemeChanging += fautif;
        ThemeManager.ThemeChanging += second;
        ThemeManager.ThemeChanged += surChanged;
        try
        {
            ThemeManager.ApplyTheme("Light");
            secondAppele = false; changed = 0;
            Theme? avant = ThemeManager.Current;
            ctx.Etape("THC-03 : ApplyTheme(THC-A) avec handler fautif");
            InvalidOperationException? recue = null;
            try { ThemeManager.ApplyTheme("THC-A"); }
            catch (InvalidOperationException ex) { recue = ex; }
            ctx.Verifier(recue != null && recue.Message.Contains("THC-03"),
                $"Exception du handler non relancée (reçue : {recue?.GetType().Name}).");
            ctx.Verifier(secondAppele, "Le handler suivant le fautif n'a pas été appelé.");
            ctx.Verifier(ReferenceEquals(ThemeManager.Current, avant), "Current a bougé malgré l'échec fermé.");
            ctx.VerifierEgal(0, changed, "ThemeChanged levés malgré l'échec fermé");
        }
        finally
        {
            ThemeManager.ThemeChanging -= fautif;
            ThemeManager.ThemeChanging -= second;
            ThemeManager.ThemeChanged -= surChanged;
            ThcAide.Nettoyer(nomInitial, "THC-A");
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// THC-04 — Réentrance : file partagée, borne 100
// ---------------------------------------------------------------------
public sealed class Thc04Reentrance : ScenarioBase
{
    public override string Id => "THC-04";
    public override string Groupe => "Personnalisation";
    public override string Titre => "Réentrance ThemeChanging : file respectée, ping-pong borné à 100";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "ApplyTheme depuis un handler ThemeChanging entre dans la même file que depuis ThemeChanged : " +
        "un ping-pong A↔B est coupé à 100 bascules (trace), chaque bascule en file reçoit son " +
        "ThemeChanging, aucun gel.";
    // Coût dominant : 100 bascules complètes (installation de ressources + événements) — plafond relevé en conséquence.
    public override long SeuilLentMs => 6000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        ThemeManager.RegisterTheme("THC-A", ThcAide.ThemeTest("THC-A", "#FF444444"));
        ThemeManager.RegisterTheme("THC-B", ThcAide.ThemeTest("THC-B", "#FF555555"));
        int changings = 0;
        EventHandler<ThemeChangingEventArgs> pingPong = (_, e) =>
        {
            changings++;
            ThemeManager.ApplyTheme(e.Name == "THC-A" ? "THC-B" : "THC-A");
        };
        ThemeManager.ThemeChanging += pingPong;
        try
        {
            ctx.Etape("THC-04 : ping-pong A↔B");
            ThemeManager.ApplyTheme("THC-A");
            ctx.Journal($"THC-04 : ThemeChanging levés = {changings}, Current={ThemeManager.CurrentName}.");
            ctx.Verifier(changings >= 99 && changings <= 100,
                $"Borne de réentrance : {changings} ThemeChanging (100 attendus).");
            ctx.Verifier(ThemeManager.CurrentName is "THC-A" or "THC-B",
                $"État final incohérent : {ThemeManager.CurrentName}.");
        }
        finally
        {
            ThemeManager.ThemeChanging -= pingPong;
            ThcAide.Nettoyer(nomInitial, "THC-A", "THC-B");
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// THC-05 — UnregisterTheme de l'actif : vetoable (SEC XAML-06)
// ---------------------------------------------------------------------
public sealed class Thc05InterneUnregister : ScenarioBase
{
    public override string Id => "THC-05";
    public override string Groupe => "Personnalisation";
    public override string Titre => "UnregisterTheme de l'actif : veto = retrait refusé, sans veto retour à Light";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "SEC XAML-06 : la retombée Light lève ThemeChanging ; veto = retrait refusé (faux), " +
        "thème toujours enregistré et actif ; sans veto, Light appliqué, aucun orphelin.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        ThemeManager.RegisterTheme("THC-A", ThcAide.ThemeTest("THC-A", "#FF666666"));
        int changings = 0, changed = 0;
        EventHandler<ThemeChangingEventArgs> vetoPermanent = (_, e) => { changings++; e.Cancel = true; };
        EventHandler<ThemeChangedEventArgs> surChanged = (_, _) => changed++;
        try
        {
            ThemeManager.ApplyTheme("THC-A");
            ThemeManager.ThemeChanging += vetoPermanent;
            ThemeManager.ThemeChanged += surChanged;
            ctx.Etape("THC-05 : UnregisterTheme(THC-A) actif, veto permanent armé");
            bool retireVeto = ThemeManager.UnregisterTheme("THC-A");
            ctx.Verifier(!retireVeto, "UnregisterTheme vetoé doit retourner faux.");
            ctx.VerifierEgal("THC-A", ThemeManager.CurrentName, "Thème actif après veto");
            ctx.VerifierEgal(1, changings, "ThemeChanging levés sur la retombée");
            ctx.VerifierEgal(0, changed, "ThemeChanged malgré le veto");
            ctx.Verifier(ThemeManager.Themes.ContainsKey("THC-A"), "THC-A retiré malgré le veto.");
            ThemeManager.ThemeChanging -= vetoPermanent;
            bool retire = ThemeManager.UnregisterTheme("THC-A");
            ctx.Verifier(retire, "UnregisterTheme(THC-A) sans veto a retourné faux.");
            ctx.VerifierEgal("Light", ThemeManager.CurrentName, "Thème après retrait de l'actif");
            ctx.VerifierEgal(1, changed, "ThemeChanged de la retombée");
            ctx.Verifier(!ThemeManager.Themes.ContainsKey("THC-A"), "THC-A toujours au registre.");
        }
        finally
        {
            ThemeManager.ThemeChanging -= vetoPermanent;
            ThemeManager.ThemeChanged -= surChanged;
            ThcAide.Nettoyer(nomInitial, "THC-A");
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// THC-06 — RegisterTheme remplaçant l'actif : vetoable (SEC XAML-06)
// ---------------------------------------------------------------------
public sealed class Thc06InterneRegister : ScenarioBase
{
    public override string Id => "THC-06";
    public override string Groupe => "Personnalisation";
    public override string Titre => "RegisterTheme remplaçant l'actif : veto = refusé, sans veto appliqué";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "SEC XAML-06 : le remplacement de l'actif lève ThemeChanging ; veto = enregistrement " +
        "refusé en entier (registre et actif intacts) ; sans veto, appliqué tout de suite.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        Theme premier = ThcAide.ThemeTest("THC-A", "#FF777777");
        ThemeManager.RegisterTheme("THC-A", premier);
        int changings = 0, changed = 0;
        EventHandler<ThemeChangingEventArgs> vetoPermanent = (_, e) => { changings++; e.Cancel = true; };
        EventHandler<ThemeChangedEventArgs> surChanged = (_, _) => changed++;
        try
        {
            ThemeManager.ApplyTheme("THC-A");
            ThemeManager.ThemeChanging += vetoPermanent;
            ThemeManager.ThemeChanged += surChanged;
            ctx.Etape("THC-06 : RegisterTheme(THC-A, remplaçant) avec veto permanent");
            Theme remplacant = ThcAide.ThemeTest("THC-A", "#FF888888");
            ThemeManager.RegisterTheme("THC-A", remplacant);
            ctx.VerifierEgal(1, changings, "ThemeChanging levés sur le remplacement");
            ctx.VerifierEgal(0, changed, "ThemeChanged malgré le veto");
            ctx.Verifier(!ReferenceEquals(ThemeManager.Current, remplacant)
                && !ReferenceEquals(ThemeManager.Themes["THC-A"], remplacant),
                "Le remplacement vetoé a quand même pris effet.");
            ThemeManager.ThemeChanging -= vetoPermanent;
            ThemeManager.RegisterTheme("THC-A", remplacant);
            ctx.Verifier(ThemeManager.Current != null
                && !ReferenceEquals(ThemeManager.Current, remplacant),
                "Current doit être la copie scellée, pas l'instance fournie (XAML-01).");
            ctx.VerifierEgal(1, changed, "ThemeChanged du remplacement accepté");
        }
        finally
        {
            ThemeManager.ThemeChanging -= vetoPermanent;
            ThemeManager.ThemeChanged -= surChanged;
            ThcAide.Nettoyer(nomInitial, "THC-A");
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// THC-07 — Repose du même thème
// ---------------------------------------------------------------------
public sealed class Thc07Repose : ScenarioBase
{
    public override string Id => "THC-07";
    public override string Groupe => "Personnalisation";
    public override string Titre => "Repose du même thème : ThemeChanging levé et vetoable";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Parité ThemeChanged : la repose lève ThemeChanging (OldTheme = NewTheme) ; vetoée, elle " +
        "ne lève pas ThemeChanged et retourne faux.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        int changings = 0, changed = 0;
        bool veto = false;
        EventHandler<ThemeChangingEventArgs> surChanging = (_, e) =>
        {
            changings++;
            if (!ReferenceEquals(e.OldTheme, e.NewTheme)) changings += 1000; // marqueur d'anomalie
            if (veto) e.Cancel = true;
        };
        EventHandler<ThemeChangedEventArgs> surChanged = (_, _) => changed++;
        ThemeManager.ThemeChanging += surChanging;
        ThemeManager.ThemeChanged += surChanged;
        try
        {
            ThemeManager.ApplyTheme("Light");
            changings = 0; changed = 0;
            ctx.Etape("THC-07 : repose Light sans veto");
            bool ok = ThemeManager.ApplyTheme("Light");
            ctx.Verifier(ok && changings == 1 && changed == 1,
                $"Repose : ok={ok}, changings={changings}, changed={changed} (1/1 attendus).");
            veto = true;
            ctx.Etape("THC-07 : repose Light vetoée");
            bool okVeto = ThemeManager.ApplyTheme("Light");
            ctx.Verifier(!okVeto && changings == 2 && changed == 1,
                $"Repose vetoée : ok={okVeto}, changings={changings}, changed={changed} (faux/2/1 attendus).");
        }
        finally
        {
            ThemeManager.ThemeChanging -= surChanging;
            ThemeManager.ThemeChanged -= surChanged;
            ThcAide.Nettoyer(nomInitial);
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// THC-08 — Thread d'arrière-plan
// ---------------------------------------------------------------------
public sealed class Thc08ThreadArrierePlan : ScenarioBase
{
    public override string Id => "THC-08";
    public override string Groupe => "Personnalisation";
    public override string Titre => "ApplyTheme d'arrière-plan : événements sur le thread UI, veto synchrone";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "ApplyTheme depuis Task.Run : ThemeChanging et ThemeChanged roulent sur le thread " +
        "d'interface (RenvoiUI) et le retour faux du veto revient au thread appelant.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        ThemeManager.RegisterTheme("THC-A", ThcAide.ThemeTest("THC-A", "#FF999999"));
        int threadUi = ctx.Zone.Dispatcher.Thread.ManagedThreadId;
        int threadChanging = -1, threadChanged = -1;
        EventHandler<ThemeChangingEventArgs> veto = (_, e) =>
        {
            threadChanging = Environment.CurrentManagedThreadId;
            if (e.Name == "THC-A") e.Cancel = true;
        };
        EventHandler<ThemeChangedEventArgs> surChanged = (_, _) => threadChanged = Environment.CurrentManagedThreadId;
        ThemeManager.ThemeChanging += veto;
        ThemeManager.ThemeChanged += surChanged;
        try
        {
            ctx.Etape("THC-08 : ApplyTheme(THC-A) en Task.Run (veto)");
            bool ok = await Task.Run(() => ThemeManager.ApplyTheme("THC-A"));
            ctx.Verifier(!ok, "Le veto n'a pas rendu faux au thread d'arrière-plan.");
            ctx.VerifierEgal(threadUi, threadChanging, "Thread de ThemeChanging");
            ctx.Etape("THC-08 : ApplyTheme(Light) en Task.Run");
            bool okLight = await Task.Run(() => ThemeManager.ApplyTheme("Light"));
            ctx.Verifier(okLight, "ApplyTheme(Light) d'arrière-plan a retourné faux.");
            ctx.VerifierEgal(threadUi, threadChanged, "Thread de ThemeChanged");
        }
        finally
        {
            ThemeManager.ThemeChanging -= veto;
            ThemeManager.ThemeChanged -= surChanged;
            ThcAide.Nettoyer(nomInitial, "THC-A");
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// THC-09 — Abonnement/désabonnement pendant l'émission
// ---------------------------------------------------------------------
public sealed class Thc09AbonnementPendant : ScenarioBase
{
    public override string Id => "THC-09";
    public override string Groupe => "Personnalisation";
    public override string Titre => "Désabonnement/abonnement pendant ThemeChanging : liste figée";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "La liste d'invocation est figée à l'émission : un handler désabonné pendant l'émission est " +
        "quand même appelé cette fois (et plus la suivante) ; un handler abonné pendant l'émission " +
        "attend la suivante. Aucun handler sauté ni doublé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        int appelsDesabonne = 0, appelsNouveau = 0;
        EventHandler<ThemeChangingEventArgs> desabonne = (_, _) => appelsDesabonne++;
        EventHandler<ThemeChangingEventArgs> nouveau = (_, _) => appelsNouveau++;
        bool pivotFait = false;
        EventHandler<ThemeChangingEventArgs> pivot = (_, _) =>
        {
            if (pivotFait) return;
            pivotFait = true;
            ThemeManager.ThemeChanging -= desabonne;
            ThemeManager.ThemeChanging += nouveau;
        };
        ThemeManager.ThemeChanging += pivot;
        ThemeManager.ThemeChanging += desabonne;
        try
        {
            ctx.Etape("THC-09 : première émission (pivot désabonne/abonne)");
            ThemeManager.ApplyTheme("Light");
            ctx.VerifierEgal(1, appelsDesabonne, "Handler désabonné pendant l'émission (appelé cette fois)");
            ctx.VerifierEgal(0, appelsNouveau, "Handler abonné pendant l'émission (pas encore appelé)");
            ctx.Etape("THC-09 : deuxième émission");
            ThemeManager.ApplyTheme("Dark");
            ctx.VerifierEgal(1, appelsDesabonne, "Handler désabonné (plus appelé)");
            ctx.VerifierEgal(1, appelsNouveau, "Handler abonné pendant l'émission précédente (appelé)");
        }
        finally
        {
            ThemeManager.ThemeChanging -= pivot;
            ThemeManager.ThemeChanging -= desabonne;
            ThemeManager.ThemeChanging -= nouveau;
            ThcAide.Nettoyer(nomInitial);
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// THC-10 — Un seul ThemeChanging par ApplyTheme (pas de doublon)
// ---------------------------------------------------------------------
public sealed class Thc10UnSeulEvenement : ScenarioBase
{
    public override string Id => "THC-10";
    public override string Groupe => "Personnalisation";
    public override string Titre => "Un seul ThemeChanging par ApplyTheme (aucun doublon d'installation)";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Chaque ApplyTheme lève exactement un ThemeChanging puis un ThemeChanged, y compris quand " +
        "les ressources sont déjà installées (repose) : le réessai d'installation ne relance aucun " +
        "événement. Le cas « avant création de l'Application » n'est pas reproductible dans le " +
        "harnais (Application déjà créée) ; il est couvert par construction : le réessai passe par " +
        "InstallerDictionnaireTheme sans passer par Apply, donc sans second événement.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomInitial = ThemeManager.CurrentName;
        int changings = 0, changed = 0;
        EventHandler<ThemeChangingEventArgs> surChanging = (_, _) => changings++;
        EventHandler<ThemeChangedEventArgs> surChanged = (_, _) => changed++;
        ThemeManager.ThemeChanging += surChanging;
        ThemeManager.ThemeChanged += surChanged;
        try
        {
            ctx.Etape("THC-10 : trois ApplyTheme, trois paires d'événements");
            ThemeManager.ApplyTheme("Dark");
            ThemeManager.ApplyTheme("Dark");
            ThemeManager.ApplyTheme("Light");
            await ctx.PomperAsync();
            ctx.VerifierEgal(3, changings, "ThemeChanging levés");
            ctx.VerifierEgal(3, changed, "ThemeChanged levés");
        }
        finally
        {
            ThemeManager.ThemeChanging -= surChanging;
            ThemeManager.ThemeChanged -= surChanged;
            ThcAide.Nettoyer(nomInitial);
        }
        await ctx.PomperAsync();
    }
}
