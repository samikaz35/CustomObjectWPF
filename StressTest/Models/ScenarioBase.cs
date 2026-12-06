using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace StressTest.Models;

/// <summary>Statut d'exécution d'un scénario de stress.</summary>
public enum StatutScenario
{
    NonExecute,
    EnCours,
    OK,
    /// <summary>Exception non prévue levée pendant le scénario.</summary>
    Crash,
    /// <summary>Le scénario n'a pas terminé dans son Timeout (gel probable).</summary>
    Gel,
    /// <summary>Terminé, mais plus lent que SeuilLentMs.</summary>
    Lent,
    /// <summary>Une vérification du scénario a échoué (résultat faux).</summary>
    Anomalie,
    Ignore
}

/// <summary>Levée par ContexteScenario.Verifier quand une attente échoue.</summary>
public sealed class AnomalieException(string message) : Exception(message);

/// <summary>
/// Contexte passé à chaque scénario : zone de test, journal,
/// vérifications, mesures, pompage du Dispatcher, fichiers temporaires.
/// </summary>
public sealed class ContexteScenario
{
    private readonly Action<string> _journal;
    private readonly Action<string>? _progression;
    private readonly List<string> _fichiersTemp = new();

    internal ContexteScenario(Grid zone, Action<string> journal, CancellationToken annulation,
        Action<string>? progression = null)
    {
        Zone = zone;
        _journal = journal;
        Annulation = annulation;
        _progression = progression;
    }

    /// <summary>Zone visuelle du scénario : y ajouter les contrôles à tester.</summary>
    public Grid Zone { get; }

    /// <summary>Annulation (bouton Arrêter ou timeout du runner).</summary>
    public CancellationToken Annulation { get; }

    /// <summary>Écrit une ligne dans le journal horodaté du harnais.</summary>
    public void Journal(string message) => _journal(message);

    /// <summary>
    /// Signale une progression visible (titre de la fenêtre et ligne
    /// de statut du harnais) sans écrire au journal. Les scénarios
    /// longs l'appellent à chaque bloc pour que la fenêtre montre
    /// qu'elle travaille (demande de Samuel, 2026-12-04 : un
    /// scénario de plusieurs minutes ne doit pas avoir l'air gelé).
    /// Sans effet si le harnais n'a pas branché de récepteur.
    /// </summary>
    public void Progression(string message) => _progression?.Invoke(message);

    /// <summary>Vérifie une attente ; échec = statut Anomalie avec le message.</summary>
    public void Verifier(bool condition, string message)
    {
        if (!condition) throw new AnomalieException(message);
    }

    /// <summary>Vérifie une égalité ; échec = Anomalie « attendu [x], obtenu [y] ».</summary>
    public void VerifierEgal<T>(T attendu, T obtenu, string quoi)
    {
        if (!EqualityComparer<T>.Default.Equals(attendu, obtenu))
            throw new AnomalieException($"{quoi} : attendu [{attendu}], obtenu [{obtenu}]");
    }

    /// <summary>Pompe le Dispatcher (layout, rendu, événements en attente).</summary>
    public async Task PomperAsync()
    {
        await Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
        await Task.Yield();
    }

    /// <summary>Attend puis pompe le Dispatcher.</summary>
    public async Task AttendreAsync(int millisecondes)
    {
        await Task.Delay(millisecondes, Annulation);
        await PomperAsync();
    }

    /// <summary>Chronomètre une action synchrone et journalise la durée.</summary>
    public long Chronometrer(string nom, Action action)
    {
        var sw = Stopwatch.StartNew();
        action();
        sw.Stop();
        Journal($"⏱ {nom} : {sw.ElapsedMilliseconds} ms");
        return sw.ElapsedMilliseconds;
    }

    /// <summary>Chronomètre une action asynchrone et journalise la durée.</summary>
    public async Task<long> ChronometrerAsync(string nom, Func<Task> action)
    {
        var sw = Stopwatch.StartNew();
        await action();
        sw.Stop();
        Journal($"⏱ {nom} : {sw.ElapsedMilliseconds} ms");
        return sw.ElapsedMilliseconds;
    }

    /// <summary>Mémoire GC actuelle (octets), sans forcer de collecte.</summary>
    public long Memoire() => GC.GetTotalMemory(false);

    /// <summary>Mémoire GC après collecte forcée (mesure de fuite).</summary>
    public long MemoireApresCollecte()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        return GC.GetTotalMemory(true);
    }

    /// <summary>
    /// Force les cycles de nettoyage du cadre de liaison WPF
    /// jusqu'à expiration complète, avant un comptage de fuite
    /// (VIE-01/MAX-07, 2026-12-05).
    ///
    /// Chaîne prouvée par les sources WPF (ViewManager.cs,
    /// CleanupHelper.cs, DataBindEngine.cs) : pour une
    /// collection qui n'implémente pas INotifyCollectionChanged
    /// (nos List&lt;string&gt;), ViewManager garde la ViewTable
    /// en référence FORTE dans _inactiveViewTables avec une
    /// expiration de InactivityThreshold = 2 cycles de purge ;
    /// chaque purge (DataBindEngine.DoCleanup → ViewManager.
    /// Purge) décrémente l'expiration, et toute activité sur la
    /// vue la réarme à 2. La purge ne part que sur un tick
    /// DispatcherTimer à priorité ContextIdle (intervalle
    /// 400 ms) ET après un GC (GCDetector : _waitingForGC) ;
    /// ScheduleCleanup n'est réarmé que par une nouvelle
    /// activité de collection. Compter juste après
    /// MemoireApresCollecte — sans pompe ContextIdle ni
    /// réarmement — mesure donc cette rétention bornée du
    /// cadre (dernière(s) page(s) ItemsControl, expiration
    /// bloquée à 1) comme si c'était une fuite : exactement
    /// le signe VIE-01 (33 = page 49 aux deux collectes,
    /// bissection ItemsControl retentrice) et MAX-07
    /// (1 fenêtre). Toute la famille de rétentions du chemin
    /// ItemsControl expire sur ces mêmes cycles (ViewManager,
    /// tâches AttachToContext en Retry du DataBindEngine,
    /// purge WeakEventTable) : forcer les cycles jusqu'à
    /// expiration complète tranche rétention bornée vs vraie
    /// fuite, et la bissection VIE-01 (variante INCC exemptée
    /// de la rétention ViewManager par construction, Combo et
    /// List scindés) nomme le détenteur exact au prochain run
    /// si quelque chose survit. Ce n'est pas une fuite de la
    /// librairie :
    /// audit complet des += de ComboBoxCustom/ListBoxCustom
    /// (abonnements internes au graphe, ThemeChanged
    /// équilibré Loaded/Unloaded, suivi popup fermé hors
    /// ouverture, caches de peers à valeurs faibles) — aucun
    /// abonnement fort vers un objet vivant.
    ///
    /// Chaque ronde : (1) enregistre une collection factice
    /// neuve (ListBox + List neuve affichée puis retirée) pour
    /// réarmer ScheduleCleanup, (2) force un GC (déclenche le
    /// GCDetector), (3) pompe à ContextIdle + attend 450 ms
    /// pour laisser le tick de nettoyage partir (purge :
    /// expiration −1). Trois rondes font passer l'expiration
    /// 2 → 0 : ce qui survit ensuite est une vraie fuite.
    /// </summary>
    public async Task ForcerNettoyageCadreAsync()
    {
        for (int ronde = 0; ronde < 3; ronde++)
        {
            var factice = new ListBox { ItemsSource = new List<string> { "nettoyage" } };
            Zone.Children.Add(factice);
            await PomperAsync();
            Zone.Children.Remove(factice);
            factice = null!;
            await PomperAsync();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            await AttendreAsync(450);
        }
    }

    /// <summary>
    /// Crée un fichier dans le dossier temporaire du système (jamais
    /// ailleurs) ; le runner le supprime après le scénario.
    /// </summary>
    public string FichierTemp(string contenu, string extension = ".txt")
    {
        string chemin = Path.Combine(Path.GetTempPath(), $"stress-{Guid.NewGuid():N}{extension}");
        File.WriteAllText(chemin, contenu);
        _fichiersTemp.Add(chemin);
        return chemin;
    }

    internal void Nettoyer()
    {
        foreach (string f in _fichiersTemp)
        {
            try { File.Delete(f); } catch { /* temp : best effort */ }
        }
        _fichiersTemp.Clear();
    }
}

/// <summary>
/// Base de tous les scénarios de stress. Un scénario = une classe
/// dérivée avec un Id unique (VAL-01, SEC-03...). Le registre les
/// découvre par réflexion : ajouter une classe suffit.
/// </summary>
public abstract class ScenarioBase
{
    /// <summary>Identifiant unique, préfixé par groupe (VAL-, TXT-, PERF-, VIE-, SEC-, PERSO-).</summary>
    public abstract string Id { get; }

    /// <summary>Groupe d'affichage (« Valeurs extrêmes », « Sécurité »...).</summary>
    public abstract string Groupe { get; }

    /// <summary>Titre court du scénario.</summary>
    public abstract string Titre { get; }

    /// <summary>Contrôle(s) visé(s) (ex. « SliderCustom »).</summary>
    public abstract string Controle { get; }

    /// <summary>Ce que le scénario cherche à casser (une ou deux phrases).</summary>
    public virtual string Description => "";

    /// <summary>
    /// Scénario qui peut geler l'interface quelques secondes
    /// (ex. regex catastrophique) : avertissement avant exécution.
    /// </summary>
    public virtual bool Dangereux => false;

    /// <summary>Durée maximale avant statut Gel.</summary>
    public virtual TimeSpan Timeout => TimeSpan.FromSeconds(30);

    /// <summary>Au-delà de cette durée (mais terminé) : statut Lent.</summary>
    public virtual long SeuilLentMs => 2000;

    /// <summary>Corps du scénario. Lever AnomalieException via ctx.Verifier pour un résultat faux.</summary>
    public abstract Task ExecuterAsync(ContexteScenario ctx);

    // ----- État d'exécution (rempli par le runner) -----

    public StatutScenario Statut { get; internal set; } = StatutScenario.NonExecute;
    public long DureeMs { get; internal set; }
    public string Detail { get; internal set; } = "";

    /// <summary>Levé quand Statut/DureeMs/Detail changent (rafraîchit la liste).</summary>
    public event Action? EtatChange;

    internal void Notifier() => EtatChange?.Invoke();

    public string StatutTexte => Statut switch
    {
        StatutScenario.NonExecute => "—",
        StatutScenario.EnCours => "▶ en cours",
        StatutScenario.OK => "✓ OK",
        StatutScenario.Crash => "✗ CRASH",
        StatutScenario.Gel => "✗ GEL",
        StatutScenario.Lent => "⚠ LENT",
        StatutScenario.Anomalie => "✗ ANOMALIE",
        StatutScenario.Ignore => "ignoré",
        _ => "?"
    };

    public string LigneListe => $"{Id}  {Titre}  [{Controle}]";

    public override string ToString() => LigneListe;
}
