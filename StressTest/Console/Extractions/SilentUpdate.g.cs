// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Common.cs:571 le 2026-12-01 — adaptations : verbatim, classe entière (compteur [ThreadStatic], Portee IDisposable idempotente) : aucun type WPF, testable tel quel.

#nullable enable

using System;

namespace StressConsole.Extractions;
public static class SilentUpdate
{
    // Compteur par thread : les scopes s'imbriquent (un Begin dans
    // un Begin reste silencieux jusqu'au Dispose le plus externe)
    // et un scope ouvert sur un thread d'arrière-plan ne rend pas
    // le thread UI silencieux. Le thread UI est le cas normal :
    // toutes les poses de valeurs WPF y roulent.
    [ThreadStatic]
    private static int _profondeur;

    /// <summary>
    /// Vrai pendant un scope ouvert par <see cref="Begin"/> sur ce
    /// thread. Les callbacks de la librairie testent cette
    /// propriété avant de lever leur événement CLR :
    /// <c>if (!SilentUpdate.IsSilent) MonEvenement?.Invoke(...);</c>
    /// </summary>
    public static bool IsSilent => _profondeur > 0;

    /// <summary>
    /// Ouvre un scope silencieux. À utiliser avec using : Dispose
    /// roule même si le bloc lance une exception, donc le compteur
    /// ne reste jamais coincé à silencieux. Les scopes s'imbriquent
    /// sans danger (compteur), et un Dispose double est sans effet.
    /// </summary>
    public static IDisposable Begin()
    {
        _profondeur++;
        return new Portee();
    }

    private sealed class Portee : IDisposable
    {
        private bool _terminee;

        public void Dispose()
        {
            // Idempotent : un second Dispose (ex. : Dispose manuel
            // plus celui du using) ne décrémente pas le scope
            // d'un autre Begin.
            if (_terminee) return;
            _terminee = true;
            if (_profondeur > 0) _profondeur--;
        }
    }
}

