using System.Diagnostics;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// SilentUpdate (Common.cs) : compteur [ThreadStatic] de suppression
/// d'événements. Scopes imbriqués, Dispose idempotent, isolation
/// entre threads.
/// </summary>
public static class TestsSilentUpdate
{
    public static void Test_Silent_Imbrication()
    {
        Cadre.Verifier(!SilentUpdate.IsSilent, "Au repos : pas silencieux");
        using (SilentUpdate.Begin())
        {
            Cadre.Verifier(SilentUpdate.IsSilent, "Scope ouvert : silencieux");
            var interne = SilentUpdate.Begin();
            Cadre.Verifier(SilentUpdate.IsSilent, "Scope imbriqué : silencieux");
            interne.Dispose();
            Cadre.Verifier(SilentUpdate.IsSilent, "Dispose interne : toujours silencieux (scope externe ouvert)");
            interne.Dispose();
            Cadre.Verifier(SilentUpdate.IsSilent, "Double Dispose interne : sans effet (idempotent)");
        }
        Cadre.Verifier(!SilentUpdate.IsSilent, "Tous les scopes fermés : événements repartent");
    }

    public static void Test_Silent_ExceptionRestaure()
    {
        try
        {
            using (SilentUpdate.Begin())
            {
                Cadre.Verifier(SilentUpdate.IsSilent, "Silencieux avant l'exception");
                throw new InvalidOperationException("boom");
            }
        }
        catch (InvalidOperationException)
        {
        }
        Cadre.Verifier(!SilentUpdate.IsSilent,
            "Après exception dans le scope : compteur restauré par le Dispose du using");
    }

    public static void Test_Silent_ThreadsIndependants()
    {
        using var pret = new ManualResetEventSlim();
        using var fini = new ManualResetEventSlim();
        bool autreSilencieuxPendant = true;
        bool autreSilencieuxApresBegin = false;
        var fil = new Thread(() =>
        {
            autreSilencieuxPendant = SilentUpdate.IsSilent;
            using (SilentUpdate.Begin())
            {
                autreSilencieuxApresBegin = SilentUpdate.IsSilent;
                pret.Set();
                fini.Wait();
            }
        });
        using (SilentUpdate.Begin())
        {
            fil.Start();
            pret.Wait();
            Cadre.Verifier(SilentUpdate.IsSilent, "Thread principal silencieux pendant que l'autre roule");
            Cadre.Verifier(!autreSilencieuxPendant,
                "L'autre thread n'hérite pas du silence du principal (compteur par thread)");
            Cadre.Verifier(autreSilencieuxApresBegin, "L'autre thread devient silencieux avec son propre Begin");
            fini.Set();
            fil.Join();
        }
    }

    // Écouteur qui enregistre les Debug.Assert au lieu de terminer
    // le processus (le DefaultTraceListener appelle FailFast en
    // Debug) : le Dispose hors contrat de la v57 ferme le compteur
    // du thread créateur PUIS signale l'usage par un Debug.Assert —
    // le test vérifie les deux, sans mourir sur l'assert.
    private sealed class EcouteurAssert : TraceListener
    {
        public readonly List<string> Messages = new();
        public override void Write(string? message) { }
        public override void WriteLine(string? message) { }
        public override void Fail(string? message)
        {
            lock (Messages) Messages.Add(message ?? "");
        }
        public override void Fail(string? message, string? detailMessage)
        {
            lock (Messages) Messages.Add((message ?? "") + " " + (detailMessage ?? ""));
        }
    }

    public static void Test_Silent_DisposeAutreThread()
    {
        using var scopePret = new ManualResetEventSlim();
        using var disposeFait = new ManualResetEventSlim();
        using var verificationFaite = new ManualResetEventSlim();
        bool bSilencieuxApres = false;
        bool aSilencieuxApres = false;
        IDisposable? scopeA = null;

        var filA = new Thread(() =>
        {
            scopeA = SilentUpdate.Begin();
            scopePret.Set();
            disposeFait.Wait();
            aSilencieuxApres = SilentUpdate.IsSilent;
            verificationFaite.Set();
        });
        var filB = new Thread(() =>
        {
            scopePret.Wait();
            using (SilentUpdate.Begin())
            {
                scopeA!.Dispose();
                bSilencieuxApres = SilentUpdate.IsSilent;
            }
            disposeFait.Set();
        });

        var ecouteur = new EcouteurAssert();
        var anciens = new TraceListener[Trace.Listeners.Count];
        Trace.Listeners.CopyTo(anciens, 0);
        Trace.Listeners.Clear();
        Trace.Listeners.Add(ecouteur);
        try
        {
            filA.Start();
            filB.Start();
            verificationFaite.Wait();
            filA.Join();
            filB.Join();
        }
        finally
        {
            Trace.Listeners.Clear();
            Trace.Listeners.AddRange(anciens);
        }

        Cadre.Verifier(bSilencieuxApres && !aSilencieuxApres,
            $"Dispose du scope de A sur le thread B : attendu B toujours silencieux (son propre scope est ouvert) " +
            $"et A restauré ; obtenu B silencieux={bSilencieuxApres}, A silencieux={aSilencieuxApres} " +
            "— v57 (C20) : Dispose ferme le compteur du thread CRÉATEUR (capturé au Begin), " +
            "pas celui du thread qui dispose");
#if DEBUG
        Cadre.Verifier(ecouteur.Messages.Any(m => m.Contains("SilentUpdate.Dispose")),
            "Dispose hors contrat : le Debug.Assert de diagnostic doit signaler l'usage " +
            $"(messages captés : {ecouteur.Messages.Count})");
#endif
    }
}
