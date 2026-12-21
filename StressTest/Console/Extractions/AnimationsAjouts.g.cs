// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de AnimationsAjouts.cs:724 le 2026-12-21 — adaptations : verbatim sauf visibilité (paires de substitution et marques combinantes groupées).
// Extrait de AnimationsAjouts.cs:752 le 2026-12-21 — adaptations : verbatim sauf visibilité (résolution gauche -> droite, caractère de même famille).
// Extrait de AnimationsAjouts.cs:810 le 2026-12-21 — adaptations : verbatim sauf visibilité (décimales de la valeur, plafond 4 ; Compat.EstFini lié tel quel dans la console).
// Extrait de AnimationsAjouts.cs:799 le 2026-12-21 — adaptations : culture de l'élément -> paramètre CultureInfo ; corps inchangé (décimales de la référence, pas de -0).
// Extrait de AnimationsAjouts.cs:1131 le 2026-12-21 — adaptations : cible magnétique : position/taille/distance -> paramètres primitifs, etat.CibleX/Y -> retour tuple ; calcul inchangé (direction normalisée, magnitude = distance).
// Extrait de AnimationsAjouts.cs:1870 le 2026-12-21 — adaptations : lecture DP -> paramètre ; bornes inchangées (défaut 220 si non fini, plafond 2000).
// Extrait de AnimationsAjouts.cs:1876 le 2026-12-21 — adaptations : lecture DP -> paramètre ; bornes inchangées (défaut 0,18 si non fini, plafond 1).
// Extrait de AnimationsAjouts.cs:2448 le 2026-12-21 — adaptations : Point/Rect WPF -> paramètres primitifs ; calcul inchangé (0 sur le périmètre, croissante dedans comme dehors).
// Extrait de AnimationsAjouts.cs:425 le 2026-12-21 — adaptations : lecture DP + niveau global -> paramètres ; bornes inchangées (défaut 450 si non fini, plafond 5000).
// Extrait de AnimationsAjouts.cs:827 le 2026-12-21 — adaptations : lectures DP + niveau global -> paramètres ; bornes inchangées (posée absolue 0..64, NaN/infini = auto base x intensité plafonné 44).
// Extrait de AnimationsAjouts.cs:1361 le 2026-12-21 — adaptations : lecture DP -> paramètre ; bornes inchangées (défaut 56 si non fini, 0..400, 0 = survol seul).
// Extrait de Animations.cs:1369 le 2026-12-21 — adaptations : CornerRadius WPF -> 4 paramètres + retour tuple ; calcul inchangé (delta halo/anneau, jamais négatif, jamais plus que la moitié du petit côté, non fini = 0).

#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;

namespace StressConsole.Extractions;

public static class AnimationsAjoutsExtrait
{
    public static List<string> DecouperUnites(string texte)
    {
        var unites = new List<string>();
        for (int i = 0; i < texte.Length;)
        {
            int debut = i;
            i += char.IsHighSurrogate(texte[i])
                && i + 1 < texte.Length && char.IsLowSurrogate(texte[i + 1]) ? 2 : 1;
            while (i < texte.Length)
            {
                UnicodeCategory categorie = CharUnicodeInfo.GetUnicodeCategory(texte, i);
                if (categorie is not (UnicodeCategory.NonSpacingMark
                    or UnicodeCategory.SpacingCombiningMark
                    or UnicodeCategory.EnclosingMark))
                    break;
                i += char.IsHighSurrogate(texte[i])
                    && i + 1 < texte.Length && char.IsLowSurrogate(texte[i + 1]) ? 2 : 1;
            }
            unites.Add(texte.Substring(debut, i - debut));
        }
        return unites;
    }
    public static string MelangerUnites(
        List<string> unites, double progres, int generation, int image)
    {
        int resolues = (int)Math.Floor(progres * unites.Count);
        var morceaux = new string[unites.Count];
        for (int i = 0; i < unites.Count; i++)
        {
            string unite = unites[i];
            if (i < resolues || unite.Length != 1)
            {
                morceaux[i] = unite;
                continue;
            }
            char c = unite[0];
            int graine = unchecked(generation * 7919 + image * 104729 + i * 1299709);
            int alea = (graine ^ (graine >> 13)) & int.MaxValue;
            if (char.IsDigit(c))
                morceaux[i] = ((char)('0' + alea % 10)).ToString();
            else if (c is >= 'A' and <= 'Z')
                morceaux[i] = ((char)('A' + alea % 26)).ToString();
            else if (c is >= 'a' and <= 'z')
                morceaux[i] = ((char)('a' + alea % 26)).ToString();
            else if (char.IsLetter(c) && c <= 'ÿ')
            {
                const string accents = "àâäéèêëîïôöùûüçÿæœ";
                char remplace = accents[alea % accents.Length];
                morceaux[i] = (char.IsUpper(c)
                    ? char.ToUpperInvariant(remplace) : remplace).ToString();
            }
            else
                morceaux[i] = unite;
        }
        return string.Concat(morceaux);
    }
    public static int Decimales(double valeur)
    {
        if (!Compat.EstFini(valeur)) return 0;
        double absolu = Math.Abs(valeur);
        if (absolu >= 1e15 || absolu == Math.Floor(absolu)) return 0;
        for (int d = 1; d <= 4; d++)
        {
            double multiplie = absolu * Math.Pow(10, d);
            if (Math.Abs(multiplie - Math.Round(multiplie)) < 1e-9)
                return d;
        }
        return 4;
    }
    public static string FormaterNombre(
        CultureInfo culture, double valeur, double reference, double? autre = null)
    {
        if (!Compat.EstFini(valeur))
            return valeur.ToString(culture);
        int decimales = Math.Max(Decimales(reference),
            autre.HasValue ? Decimales(autre.Value) : 0);
        double affiche = valeur == 0 ? 0 : valeur; // pas de -0
        return affiche.ToString("F" + decimales, culture);
    }
    public static (double X, double Y) MagnetiqueCible(
        double positionX, double positionY,
        double largeur, double hauteur, double distance)
    {
        double w = Math.Max(1, largeur);
        double h = Math.Max(1, hauteur);
        // Hors boite (approche, v0.2.5) nx/ny depassent 1 : la
        // normalisation ci-dessous borne le deplacement a la
        // distance maximale, direction vers le curseur.
        double nx = Compat.Borner((positionX - w / 2) / (w / 2), -2, 2);
        double ny = Compat.Borner((positionY - h / 2) / (h / 2), -2, 2);
        double norme = Math.Sqrt(nx * nx + ny * ny);
        
        if (norme < 0.001 || distance <= 0)
        {
            return (0, 0);
        }
        double facteur = Math.Min(1, norme) / norme * distance;
        return (nx * facteur, ny * facteur);
        }
    public static double RayonSpotlight(double brut)
    {
        
        return Compat.EstFini(brut) ? Compat.Borner(brut, 0, 2000) : 220;
        }
    public static double OpaciteSpotlight(double brut)
    {
        
        return Compat.EstFini(brut) ? Compat.Borner(brut, 0, 1) : 0.18;
        }
    public static double DistancePerimetre(
        double pointX, double pointY,
        double gauche, double haut, double droite, double bas)
    {
        double dxDehors = Math.Max(Math.Max(gauche - pointX, 0),
            pointX - droite);
        double dyDehors = Math.Max(Math.Max(haut - pointY, 0),
            pointY - bas);
        if (dxDehors > 0 || dyDehors > 0)
            return Math.Sqrt(dxDehors * dxDehors + dyDehors * dyDehors);
        return Math.Min(
            Math.Min(pointX - gauche, droite - pointX),
            Math.Min(pointY - haut, bas - pointY));
        }
    public static double DureeTexteMs(double brut, double facteurNiveau)
    {
        
        if (!Compat.EstFini(brut)) brut = 450;
        double facteur = facteurNiveau;
        return Compat.Borner(brut * facteur, 0, 5000);
        }
    public static double DistanceMagnetique(
        double posee, double baseDistance, double brut)
    {
        // Amplitude choisie par l'utilisateur (v0.2.5) :
        // absolue, bornee, le niveau ne la module plus.
        
        if (Compat.EstFini(posee))
            return Compat.Borner(posee, 0, 64);
        
        
        if (!Compat.EstFini(brut)) brut = 1;
        // Intensite 1 = distances annoncees 8 / 14 / 22 ;
        // plafond 44 pour garder la zone fixe credible.
        return Compat.Borner(baseDistance * Compat.Borner(brut, 0, 4), 0, 44);
        }
    public static double ProximiteMagnetique(double brut)
    {
        
        return Compat.EstFini(brut) ? Compat.Borner(brut, 0, 400) : 56;
        }
    public static (double TL, double TR, double BR, double BL) CoinsBornes(
        double tl, double tr, double br, double bl,
        double largeur, double hauteur, double delta = 0)
    {
        double max = Math.Max(0, Math.Min(largeur, hauteur) / 2);
        double BornerCoin(double v) =>
            Compat.Borner((Compat.EstFini(v) ? v : 0) + delta, 0, max);
        return (BornerCoin(tl), BornerCoin(tr),
            BornerCoin(br), BornerCoin(bl));
        }
}
