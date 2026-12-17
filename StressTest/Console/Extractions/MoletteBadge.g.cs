// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Common.cs:2315 le 2026-12-08 — adaptations : verbatim (enum pur, aucun type WPF) : les 4 coins du badge.
// Extrait de Common.cs:193 le 2026-12-08 — adaptations : verbatim sauf visibilité (cran=120, haute résolution=1 cran min, réglage -1 -> -1 page (C8), autre <=0 -> 3 lignes, garde int.MinValue v57 W1).
// Extrait de Common.cs:216 le 2026-12-08 — adaptations : verbatim sauf visibilité (test de direction du relais).
// Extrait de Common.cs:438 le 2026-12-08 — adaptations : verbatim sauf visibilité (modèle pur de la boucle LineUp/LineDown : cible bornée, pas de ligne paramétré ; page sans viewport -> bout).
// Extrait de Common.cs:245 le 2026-12-08 — adaptations : verbatim sauf visibilité (arbitrage Shift+molette, inversion RTL, C5).
// Extrait de Common.cs:401 le 2026-12-08 — adaptations : verbatim sauf visibilité (accumulateur haute résolution par cran de 120, C9).
// Extrait de Common.cs:465 le 2026-12-08 — adaptations : verbatim sauf visibilité (modèle page : crans x viewport borné, C8).
// Extrait de Common.cs:2619 le 2026-12-08 — adaptations : verbatim sauf visibilité (côtés + marges des 4 coins, dépassement 10 px + extraOffset).
// Extrait de Common.cs:2646 le 2026-12-08 — adaptations : verbatim sauf visibilité (coin haut-gauche de la pastille dans sa cellule : cellule pleine = correctif v58, rangée 0 = ancien bug).
// Extrait de ScrollViewerCustom.cs:802 le 2026-12-08 — adaptations : verbatim sauf visibilité (bornage des rayons du détourage).
// Extrait de ScrollViewerCustom.cs:832 le 2026-12-08 — adaptations : verbatim sauf visibilité (spécifique ScrollBar* posé gagne, sinon CornerRadius du viewer).
// Extrait de ComboBoxCustom.cs:4914 le 2026-12-08 — adaptations : verbatim sauf visibilité (molette fermé + focusé, décision 17 : bas = suivant (sans sélection : premier), haut = précédent (sans sélection : rien), borné, Delta 0 = rien).
// Extrait de ComboBoxCustom.cs:4928 le 2026-12-08 — adaptations : verbatim sauf visibilité (saut des non-sélectionnables, parité SelectItemHelper : marche bornée jusqu'au premier sélectionnable, re-vérification adverse 2026-12-06).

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
        if (lignesParCran == -1) return -1; // une page par cran (C8)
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
        long lignes = LignesPourDelta(delta, lignesParCran);
        if (lignes < 0) return delta < 0 ? max : 0; // page sans viewport : bout (voir résumé)
        double pas = double.IsFinite(pasLigne) && pasLigne > 0 ? pasLigne : 1;
        double deplacement = lignes * pas;
        double cible = delta < 0 ? depart + deplacement : depart - deplacement;
        return Math.Clamp(cible, 0, max);
    }
    public static bool HoteTexteSansExtentSens(bool estHoteTexte, double scrollableHeight, double scrollableWidth, bool shift)
    {
        if (!estHoteTexte) return false;
        double extent = shift ? scrollableWidth : scrollableHeight;
        return double.IsFinite(extent) && extent <= 0;
    }
    public static bool PeutDefilerHorizontal(double offset, double scrollableWidth, int delta, bool droiteVersGauche)
    {
        if (delta == 0) return false;
        if (!double.IsFinite(offset) || !double.IsFinite(scrollableWidth)) return false;
        bool versFin = (delta < 0) != droiteVersGauche;
        return versFin ? offset < scrollableWidth : offset > 0;
    }
    public static long AccumulerDelta(long reste, int delta, out long resteApres)
    {
        if (delta == 0) { resteApres = reste; return 0; }
        long total = reste != 0 && Math.Sign(reste) != Math.Sign(delta)
            ? delta
            : reste + delta;
        long effectif = total / 120 * 120;
        resteApres = total - effectif;
        return effectif;
    }
    public static double OffsetCiblePage(double offset, double scrollableHeight, int delta, double viewport, long crans)
    {
        double max = double.IsFinite(scrollableHeight) ? Math.Max(0, scrollableHeight) : 0;
        double depart = double.IsFinite(offset) ? Math.Clamp(offset, 0, max) : 0;
        if (!PeutDefiler(offset, scrollableHeight, delta)) return depart;
        double page = double.IsFinite(viewport) && viewport > 0 ? viewport : 0;
        if (page == 0 || crans <= 0) return depart;
        double cible = delta < 0 ? depart + crans * page : depart - crans * page;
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
    public static int IndexCibleMolette(int indexActuel, int nombre, int delta)
    {
        if (nombre <= 0 || delta == 0) return -1;
        if (delta < 0) return indexActuel < nombre - 1 ? indexActuel + 1 : -1;
        return indexActuel > 0 ? indexActuel - 1 : -1;
    }
    public static int IndexCibleMoletteSelectable(
        int indexActuel, int nombre, int delta, Func<int, bool> selectable)
    {
        if (nombre <= 0 || delta == 0 || selectable == null) return -1;
        if (delta < 0)
        {
            for (int i = indexActuel + 1; i < nombre; i++)
                if (selectable(i)) return i;
            return -1;
        }
        for (int i = indexActuel - 1; i >= 0; i--)
            if (selectable(i)) return i;
        return -1;
    }
    public static bool ItemsExposesUIA(bool exposeWhenClosed, bool isDropDownOpen)
        => isDropDownOpen || exposeWhenClosed;
}
