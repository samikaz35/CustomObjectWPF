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
        filA.Start();
        filB.Start();
        verificationFaite.Wait();
        filA.Join();
        filB.Join();

        Cadre.Verifier(bSilencieuxApres && !aSilencieuxApres,
            $"Dispose du scope de A sur le thread B : attendu B toujours silencieux (son propre scope est ouvert) " +
            $"et A restauré ; obtenu B silencieux={bSilencieuxApres}, A silencieux={aSilencieuxApres} " +
            "— le Dispose décrémente le compteur du thread qui dispose : il termine le scope de B " +
            "et laisse A silencieux pour toujours (le contrat documenté exige Dispose sur le même thread, " +
            "mais un await entre Begin et Dispose suffit à casser les deux threads)");
    }
}
