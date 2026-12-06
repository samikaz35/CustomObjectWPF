// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ToastCustom.cs:1316 le 2026-12-06 — adaptations : verbatim sauf visibilité (écart entre toasts empilés, v57).
// Extrait de ToastCustom.cs:1425 le 2026-12-06 — adaptations : corps de Reempiler : la file (Panel, coin) verrouillée devient la liste de (hauteur, ouvert) en paramètre, _decalageEmpilement devient le tableau retourné, ApplyPosition/MettreAJourPositionHote (application visuelle) sont retirés, HauteurToast(toast) devient la hauteur fournie. Le cumul est inchangé : chaque toast reçoit la somme des hauteurs des toasts ouverts précédents + EcartEmpilement chacun (v57).

#nullable enable

using System;
using System.Collections.Generic;

namespace StressConsole.Extractions;

public static class ToastExtrait
{
    public const double EcartEmpilement = 8.0;
    public static double[] CalculerDecalages(IReadOnlyList<(double Hauteur, bool Ouvert)> toasts)
    {
        double[] decalages = new double[toasts.Count];
        int index = 0;
        double cumul = 0;
        foreach ((double Hauteur, bool Ouvert) toast in toasts)
        {
            decalages[index++] = cumul;
                        if (toast.Ouvert) cumul += toast.Hauteur + EcartEmpilement;
        }
        return decalages;
        }
}
