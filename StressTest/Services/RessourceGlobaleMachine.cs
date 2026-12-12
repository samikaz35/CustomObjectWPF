using System.Diagnostics;

namespace StressTest.Services;

/// <summary>
/// Sérialisation inter-processus des scénarios qui touchent
/// une ressource globale à la machine (journal 284) : le
/// presse-papiers Windows (global, les 4 shards sont des
/// processus parallèles sur la même session), le premier
/// plan / SendInput, et les dépôts simulés dont le handler
/// natif dépend du focus de la fenêtre.
///
/// Mécanisme nommé au journal 284 : MSG-08 (shard-2) a relu
/// au presse-papiers « #008080 » — la copie hex d'un
/// ColorPicker d'un autre shard — entre son Ctrl+C réel et
/// sa relecture ; SEC-23 (shard-1, Lent) et les dépôts
/// SEC-26/DRP-06 (shard-1, texte sûr non déposé / 0
/// caractère) sont la même famille de course, nouvelle
/// depuis que les boîtes MSG s'affichent pour de vrai et
/// volent le premier plan aux autres shards. Aucune
/// assertion n'est affaiblie et aucun retry ne masque :
/// un mutex nommé inter-processus tient le scénario
/// entier, l'attente est journalisée et hors durée jugée
/// (acquisition avant le chrono du runner).
///
/// Couverture : familles SEC-*/DRP-*/MSG-* entières
/// (collage/dépôt/presse-papiers, dépôt simulé, modal +
/// premier plan + Ctrl+C) plus les scénarios nommés
/// ci-dessous qui touchent le presse-papiers, un Paste/
/// Copy, SendInput ou le bouton Copier hex du ColorPicker
/// hors de ces familles (inventaire journal 284 par
/// recherche Clipboard/Paste/Copy/SendInput/Drop/
/// PART_CopyHexButton dans les scénarios).
/// </summary>
internal static class RessourceGlobaleMachine
{
    private static readonly HashSet<string> ScenariosNommees = new()
    {
        // Presse-papiers / Paste / Copy hors familles SEC/DRP/MSG.
        "HORM-17", "MAX-09", "STY-25", "VAL-36", "TPL-10",
        // SendInput réel (premier plan global).
        "HORM-03", "HORM-04", "VAL-64",
        // Dépôt simulé hors famille DRP.
        "DRG-01",
        // Bouton Copier hex du ColorPicker (écrit au presse-papiers).
        "VIE-17", "TPL-13", "VAL-30",
    };

    /// <summary>Vrai si le scénario doit tenir la ressource globale.</summary>
    public static bool Concerne(string id)
        => id.StartsWith("SEC-", StringComparison.Ordinal)
        || id.StartsWith("DRP-", StringComparison.Ordinal)
        || id.StartsWith("MSG-", StringComparison.Ordinal)
        || ScenariosNommees.Contains(id);

    /// <summary>
    /// Acquiert le mutex nommé (attente bornée, sondage
    /// asynchrone pour ne pas geler le Dispatcher).
    /// Rend un détenteur à libérer sur le même thread
    /// (thread d'interface), ou null si la borne est
    /// dépassée — le scénario tourne alors sans
    /// sérialisation, journalisé nommément, plutôt que
    /// de geler le shard. Un mutex abandonné par un
    /// processus mort est repris (AbandonedMutexException
    /// = acquisition réussie).
    /// </summary>
    public static async Task<IDisposable?> AcquerirAsync(string id, Action<string> journal)
    {
        var mutex = new Mutex(false, "CustomObjectWPF-StressTest-RessourceGlobale");
        var chrono = Stopwatch.StartNew();
        const int borneMs = 180_000;
        while (true)
        {
            bool acquis;
            try { acquis = mutex.WaitOne(0); }
            catch (AbandonedMutexException)
            {
                acquis = true;
                journal($"    Ressource globale {id} : mutex abandonné par un autre processus — repris.");
            }
            if (acquis)
            {
                if (chrono.ElapsedMilliseconds > 1000)
                    journal($"    Ressource globale {id} : attente inter-processus {chrono.ElapsedMilliseconds} ms (hors durée jugée).");
                return new Detenteur(mutex);
            }
            if (chrono.ElapsedMilliseconds > borneMs)
            {
                journal($"    Ressource globale {id} : mutex non obtenu après {borneMs} ms — scénario lancé SANS sérialisation (course possible, nommée).");
                mutex.Dispose();
                return null;
            }
            await Task.Delay(50);
        }
    }

    private sealed class Detenteur : IDisposable
    {
        private Mutex? _mutex;
        public Detenteur(Mutex mutex) => _mutex = mutex;
        public void Dispose()
        {
            Mutex? mutex = _mutex;
            _mutex = null;
            if (mutex == null) return;
            try { mutex.ReleaseMutex(); }
            catch (ApplicationException) { /* déjà libéré / autre thread : ne masque pas le verdict */ }
            mutex.Dispose();
        }
    }
}
