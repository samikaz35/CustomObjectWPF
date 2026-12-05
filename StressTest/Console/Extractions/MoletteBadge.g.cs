// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Common.cs:290 le 2026-12-05 — adaptations : verbatim (enum pur, aucun type WPF) : les 4 coins du badge.
// Extrait de Common.cs:137 le 2026-12-05 — adaptations : verbatim sauf visibilité (cran=120, haute résolution=1 cran min, réglage <=0 -> 3 lignes, garde int.MinValue v57 W1).
// Extrait de Common.cs:159 le 2026-12-05 — adaptations : verbatim sauf visibilité (test de direction du relais).
// Extrait de Common.cs:194 le 2026-12-05 — adaptations : verbatim sauf visibilité (modèle pur de la boucle LineUp/LineDown : cible bornée, pas de ligne paramétré).
// Extrait de Common.cs:482 le 2026-12-05 — adaptations : verbatim sauf visibilité (côtés + marges des 4 coins, dépassement 10 px + extraOffset).
// Extrait de Common.cs:509 le 2026-12-05 — adaptations : verbatim sauf visibilité (coin haut-gauche de la pastille dans sa cellule : cellule pleine = correctif v58, rangée 0 = ancien bug).
// Extrait de ScrollViewerCustom.cs:667 le 2026-12-05 — adaptations : verbatim sauf visibilité (bornage des rayons du détourage).
// Extrait de ScrollViewerCustom.cs:697 le 2026-12-05 — adaptations : verbatim sauf visibilité (spécifique ScrollBar* posé gagne, sinon CornerRadius du viewer).

#nullable enable

using System;

namespace StressConsole.Extractions;
public enum BadgePosition
{
    /// <summary>TopRight.</summary>
    TopRight,    // En haut à droite (défaut)
    /// <summary>TopLeft.</summary>
    TopLeft,     // En haut à gauche
    /// <summary>BottomRight.</summary>
    BottomRight, // En bas à droite (ex. : le point « en ligne » d'un avatar)
    /// <summary>BottomLeft.</summary>
    BottomLeft   // En bas à gauche
}

public static class MoletteBadgeExtrait
{
    public static long LignesPourDelta(int delta, int lignesParCran)
    {
        if (delta == 0) return 0;
        int abs = delta == int.MinValue ? int.MaxValue : Math.Abs(delta);
        long crans = abs / 120;
        if (crans == 0) crans = 1; // molette haute résolution : un cran minimum
        long lignes = crans * lignesParCran;
        return lignes <= 0 ? 3 : lignes;
    }
    public static bool PeutDefiler(double offset, double scrollableHeight, int delta)
    {
        if (delta == 0) return false;
        if (!double.IsFinite(offset) || !double.IsFinite(scrollableHeight)) return false;
        if (delta > 0) return offset > 0;
        return offset < scrollableHeight;
    }
    public static double OffsetCible(double offset, double scrollableHeight, int delta, int lignesParCran, double pasLigne)
    {
        double max = double.IsFinite(scrollableHeight) ? Math.Max(0, scrollableHeight) : 0;
        double depart = double.IsFinite(offset) ? Math.Clamp(offset, 0, max) : 0;
        // Même garde que la boucle de production : si le
        // défilement ne peut pas avancer dans ce sens (au bout,
        // Delta 0, bornes illisibles), la cible est le départ
        // borné — aucun déplacement fantôme.
        if (!PeutDefiler(offset, scrollableHeight, delta)) return depart;
        double pas = double.IsFinite(pasLigne) && pasLigne > 0 ? pasLigne : 1;
        double deplacement = LignesPourDelta(delta, lignesParCran) * pas;
        double cible = delta < 0 ? depart + deplacement : depart - deplacement;
        return Math.Clamp(cible, 0, max);
    }
    public static (bool ADroite, bool EnBas, double MargeGauche, double MargeHaut, double MargeDroite, double MargeBas) PlacementCoin(BadgePosition position, double extraOffset)
    {
        double extra = double.IsFinite(extraOffset) ? extraOffset : 0;
        double depasse = 10 + extra;
        return position switch
        {
            BadgePosition.TopLeft => (false, false, -depasse, -depasse, 0, 0),
            BadgePosition.BottomRight => (true, true, 0, 0, -depasse, -depasse),
            BadgePosition.BottomLeft => (false, true, -depasse, 0, 0, -depasse),
            _ => (true, false, 0, -depasse, -depasse, 0),
        };
    }
    public static (double X, double Y) PositionCoin(double celluleLargeur, double celluleHauteur, double badgeLargeur, double badgeHauteur, BadgePosition position, double extraOffset)
    {
        double celluleL = double.IsFinite(celluleLargeur) ? Math.Max(0, celluleLargeur) : 0;
        double celluleH = double.IsFinite(celluleHauteur) ? Math.Max(0, celluleHauteur) : 0;
        double badgeL = double.IsFinite(badgeLargeur) ? Math.Max(0, badgeLargeur) : 0;
        double badgeH = double.IsFinite(badgeHauteur) ? Math.Max(0, badgeHauteur) : 0;
        var (aDroite, enBas, margeGauche, margeHaut, margeDroite, margeBas) = PlacementCoin(position, extraOffset);
        double x = aDroite ? celluleL - badgeL - margeDroite : margeGauche;
        double y = enBas ? celluleH - badgeH - margeBas : margeHaut;
        return (x, y);
    }
    public static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonsBornes(double hautGauche, double hautDroite, double basDroite, double basGauche, double largeur, double hauteur)
    {
        double hg = double.IsFinite(hautGauche) ? Math.Max(0, hautGauche) : 0;
        double hd = double.IsFinite(hautDroite) ? Math.Max(0, hautDroite) : 0;
        double bd = double.IsFinite(basDroite) ? Math.Max(0, basDroite) : 0;
        double bg = double.IsFinite(basGauche) ? Math.Max(0, basGauche) : 0;
        double l = double.IsFinite(largeur) ? Math.Max(0, largeur) : 0;
        double h = double.IsFinite(hauteur) ? Math.Max(0, hauteur) : 0;
        double facteur = 1;
        if (hg + hd > 0) facteur = Math.Min(facteur, l / (hg + hd));
        if (bg + bd > 0) facteur = Math.Min(facteur, l / (bg + bd));
        if (hg + bg > 0) facteur = Math.Min(facteur, h / (hg + bg));
        if (hd + bd > 0) facteur = Math.Min(facteur, h / (hd + bd));
        return (hg * facteur, hd * facteur, bd * facteur, bg * facteur);
    }
    public static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonBarreEffectif(bool specifiquePosee, (double HautGauche, double HautDroite, double BasDroite, double BasGauche) specifique, bool cadrePose, (double HautGauche, double HautDroite, double BasDroite, double BasGauche) cadre)
    {
        return specifiquePosee || !cadrePose ? specifique : cadre;
    }
}
