// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Common.cs:1022 le 2026-12-06 — adaptations : verbatim, classe entière (v57 C20 : compteur objet capturé au Begin, Dispose idempotent par Interlocked qui ferme le compteur du thread créateur avant le Debug.Assert de thread) : aucun type WPF, testable tel quel.

#nullable enable

using System;
using System.Diagnostics;
using System.Threading;

namespace StressConsole.Extractions;
public static class SilentUpdate
{
    // Compteur par thread : les scopes s'imbriquent (un Begin dans
    // un Begin reste silencieux jusqu'au Dispose le plus externe)
    // et un scope ouvert sur un thread d'arrière-plan ne rend pas
    // le thread UI silencieux. Le thread UI est le cas normal :
    // toutes les poses de valeurs WPF y roulent.
    // Le compteur est un objet (pas un int [ThreadStatic]) pour
    // que Dispose puisse fermer le compteur du thread CRÉATEUR
    // même s'il roule sur un autre thread (v57, C20) : Portee
    // capture la référence du compteur au Begin, et le décrémente
    // à la fermeture, là où le scope s'est ouvert.
    [ThreadStatic]
    private static Compteur? _compteur;

    private sealed class Compteur
    {
        public int Profondeur;
    }

    /// <summary>
    /// Vrai pendant un scope ouvert par <see cref="Begin"/> sur ce
    /// thread. Les callbacks de la librairie testent cette
    /// propriété avant de lever leur événement CLR :
    /// <c>if (!SilentUpdate.IsSilent) MonEvenement?.Invoke(...);</c>
    /// </summary>
    public static bool IsSilent => _compteur != null && Volatile.Read(ref _compteur.Profondeur) > 0;

    /// <summary>
    /// Ouvre un scope silencieux. À utiliser avec using : Dispose
    /// roule même si le bloc lance une exception, donc le compteur
    /// ne reste jamais coincé à silencieux. Les scopes s'imbriquent
    /// sans danger (compteur), et un Dispose double est sans effet.
    /// Dispose ferme le compteur du thread de Begin même s'il
    /// roule sur un autre thread (v57, C20) ; en débogage, un
    /// Debug.Assert signale ce Dispose hors contrat — le scope
    /// doit rester synchrone, sans await entre Begin et Dispose.
    /// </summary>
    public static IDisposable Begin()
    {
        Compteur compteur = _compteur ??= new Compteur();
        Interlocked.Increment(ref compteur.Profondeur);
        return new Portee(compteur, Environment.CurrentManagedThreadId);
    }

    private sealed class Portee : IDisposable
    {
        private readonly Compteur _compteurCreateur;
        private readonly int _threadCreateur;
        private int _terminee;

        public Portee(Compteur compteurCreateur, int threadCreateur)
        {
            _compteurCreateur = compteurCreateur;
            _threadCreateur = threadCreateur;
        }

        public void Dispose()
        {
            // Idempotent, même entre threads : un second Dispose
            // (ex. : Dispose manuel plus celui du using) ne
            // décrémente pas le scope d'un autre Begin.
            if (Interlocked.Exchange(ref _terminee, 1) != 0) return;
            // Ferme là où le scope s'est ouvert : le compteur du
            // thread créateur, pas celui du thread courant. Fermé
            // AVANT l'assert : la correction ne dépend pas du
            // diagnostic.
            Interlocked.Decrement(ref _compteurCreateur.Profondeur);
            // Garde Debug (v57, C20) : le contrat reste « Dispose
            // sur le thread de Begin » ; hors contrat, le compteur
            // est déjà fermé (ci-dessus), mais on signale l'usage
            // en débogage.
            Debug.Assert(
                Environment.CurrentManagedThreadId == _threadCreateur,
                "SilentUpdate.Dispose roule sur un autre thread que Begin : le scope doit rester synchrone (pas d'await entre Begin et Dispose). Le compteur du thread créateur est fermé quand même.");
        }
    }
}

