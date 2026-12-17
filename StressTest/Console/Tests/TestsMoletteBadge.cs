using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Lot B1 v58 : arbitrage molette (WheelScrollHelper), placement
/// du badge (BadgeHelper) et rayons du ScrollViewerCustom.
/// Les fonctions testées sont les extractions verbatim des
/// fonctions pures de Common.cs / ScrollViewerCustom.cs
/// (MoletteBadge.g.cs). Le modèle « ancien » ci-dessous rejoue
/// le calcul d'avant le correctif pour prouver le bug, pas
/// seulement le correctif.
/// </summary>
public static class TestsMoletteBadge
{
    // Ancien pas de ScrollViewerCustom (avant v58) :
    // ScrollToVerticalOffset(VerticalOffset - e.Delta), borné
    // par WPF à [0, ScrollableHeight]. En défilement logique,
    // les unités sont des items : Delta=120 vaut 120 items.
    private static double AncienOffsetDeltaBrut(double offset, double scrollableHeight, int delta)
        => Math.Clamp(offset - delta, 0, Math.Max(0, scrollableHeight));

    // Arbitrage nouveau (v58) sur une chaîne intérieur -> page :
    // l'intérieur défile s'il peut défiler dans le sens voulu,
    // sinon la page défile (relais). Un seul des deux bouge.
    private static (double Interieur, double Page) SimulerCran(
        double offsetInterieur, double scrollableInterieur, double pasInterieur,
        double offsetPage, double scrollablePage, double pasPage, int delta)
    {
        if (MoletteBadgeExtrait.PeutDefiler(offsetInterieur, scrollableInterieur, delta))
            return (MoletteBadgeExtrait.OffsetCible(offsetInterieur, scrollableInterieur, delta, 3, pasInterieur), offsetPage);
        return (offsetInterieur, MoletteBadgeExtrait.OffsetCible(offsetPage, scrollablePage, delta, 3, pasPage));
    }

    public static void Test_Molette_LignesPourDelta()
    {
        Cadre.VerifierEgal(3L, MoletteBadgeExtrait.LignesPourDelta(120, 3), "1 cran haut -> 3 lignes");
        Cadre.VerifierEgal(3L, MoletteBadgeExtrait.LignesPourDelta(-120, 3), "1 cran bas -> 3 lignes");
        Cadre.VerifierEgal(6L, MoletteBadgeExtrait.LignesPourDelta(-240, 3), "2 crans -> 6 lignes");
        Cadre.VerifierEgal(3L, MoletteBadgeExtrait.LignesPourDelta(-60, 3), "haute résolution (60) -> 1 cran minimum");
        Cadre.VerifierEgal(3L, MoletteBadgeExtrait.LignesPourDelta(-1, 3), "Delta minuscule -> 1 cran minimum");
        Cadre.VerifierEgal(0L, MoletteBadgeExtrait.LignesPourDelta(0, 3), "Delta 0 -> 0 ligne");
        Cadre.VerifierEgal(10L, MoletteBadgeExtrait.LignesPourDelta(-240, 5), "réglage 5 lignes/cran -> 10");
        Cadre.VerifierEgal(-1L, MoletteBadgeExtrait.LignesPourDelta(-120, -1), "réglage page (-1) -> sentinelle page -1 (C8)");
        Cadre.VerifierEgal(3L, MoletteBadgeExtrait.LignesPourDelta(-120, 0), "réglage 0 -> retombée 3 lignes");
        long extreme = MoletteBadgeExtrait.LignesPourDelta(int.MinValue, 3);
        Cadre.Verifier(extreme > 0, $"Delta=int.MinValue sans débordement (obtenu {extreme})");
        Cadre.VerifierEgal(53687091L, extreme, "int.MinValue -> 17895697 crans x 3 (garde W1)");
        long enorme = MoletteBadgeExtrait.LignesPourDelta(int.MinValue, int.MaxValue);
        Cadre.Verifier(enorme > 0, $"Delta et réglage extrêmes sans débordement (obtenu {enorme})");
    }

    public static void Test_Molette_PeutDefilerBornes()
    {
        Cadre.Verifier(MoletteBadgeExtrait.PeutDefiler(0, 100, -120), "en haut, molette bas : peut défiler");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefiler(0, 100, 120), "en haut, molette haut : ne peut pas");
        Cadre.Verifier(MoletteBadgeExtrait.PeutDefiler(50, 100, 120), "au milieu, molette haut : peut défiler");
        Cadre.Verifier(MoletteBadgeExtrait.PeutDefiler(50, 100, -120), "au milieu, molette bas : peut défiler");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefiler(100, 100, -120), "en bas, molette bas : relais");
        Cadre.Verifier(MoletteBadgeExtrait.PeutDefiler(100, 100, 120), "en bas, molette haut : peut défiler");
        Cadre.Verifier(MoletteBadgeExtrait.PeutDefiler(99.5, 100, -120), "offset fractionnaire 99.5 < 100 : peut défiler");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefiler(0, 0, -120), "rien à défiler (0) : relais");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefiler(50, 100, 0), "Delta 0 : jamais");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefiler(double.NaN, 100, -120), "offset NaN : relais, pas de défilement");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefiler(50, double.NaN, -120), "hauteur NaN : relais");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefiler(50, double.PositiveInfinity, -120), "hauteur infinie : relais");
    }

    public static void Test_Molette_PeutDefilerHorizontal()
    {
        // LTR : bas = droite (offset croissant), haut = gauche.
        Cadre.Verifier(MoletteBadgeExtrait.PeutDefilerHorizontal(0, 100, -120, false), "LTR à gauche, molette bas : peut aller à droite");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefilerHorizontal(0, 100, 120, false), "LTR à gauche, molette haut : relais");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefilerHorizontal(100, 100, -120, false), "LTR à droite, molette bas : relais");
        Cadre.Verifier(MoletteBadgeExtrait.PeutDefilerHorizontal(100, 100, 120, false), "LTR à droite, molette haut : peut revenir");
        // RTL : inversion — bas = gauche (offset décroissant).
        Cadre.Verifier(MoletteBadgeExtrait.PeutDefilerHorizontal(100, 100, -120, true), "RTL au bout, molette bas : peut aller à gauche");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefilerHorizontal(100, 100, 120, true), "RTL au bout, molette haut : relais");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefilerHorizontal(0, 100, -120, true), "RTL à 0, molette bas : relais");
        Cadre.Verifier(MoletteBadgeExtrait.PeutDefilerHorizontal(0, 100, 120, true), "RTL à 0, molette haut : peut avancer");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefilerHorizontal(50, 100, 0, false), "Delta 0 : jamais");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefilerHorizontal(double.NaN, 100, -120, false), "offset NaN : relais");
        Cadre.Verifier(!MoletteBadgeExtrait.PeutDefilerHorizontal(50, double.PositiveInfinity, -120, true), "largeur infinie : relais");
    }

    public static void Test_Molette_HoteTexteSansExtent()
    {
        // Rapport v0.1.84 : l'hôte de texte interne mono-ligne
        // (PART_ContentHost) avalait la molette en tunnel avant
        // le relais du champ — bloquée sur PasswordBox/Reveal,
        // SearchBox, AutoComplete fermée ; NumericUpDown
        // seulement sur les boutons. Sans étendue dans l'axe :
        // ne pas avaler (relais / pas / sélection).
        Cadre.Verifier(MoletteBadgeExtrait.HoteTexteSansExtentSens(true, 0, 0, false),
            "hôte mono-ligne, aucune étendue : relais");
        Cadre.Verifier(MoletteBadgeExtrait.HoteTexteSansExtentSens(true, 0, 500, false),
            "texte long horizontal, molette verticale : relais (pas d'étendue verticale)");
        Cadre.Verifier(!MoletteBadgeExtrait.HoteTexteSansExtentSens(true, 0, 500, true),
            "texte long horizontal, Shift+molette : arbitrage horizontal ordinaire");
        Cadre.Verifier(MoletteBadgeExtrait.HoteTexteSansExtentSens(true, 500, 0, true),
            "multiligne sans débordement horizontal, Shift+molette : relais");
        Cadre.Verifier(!MoletteBadgeExtrait.HoteTexteSansExtentSens(true, 500, 0, false),
            "multiligne avec étendue verticale : avaler au bout (VAL-65)");
        Cadre.Verifier(!MoletteBadgeExtrait.HoteTexteSansExtentSens(false, 0, 0, false),
            "viewer plain consommateur : jamais un hôte de texte");
        Cadre.Verifier(!MoletteBadgeExtrait.HoteTexteSansExtentSens(true, double.NaN, 0, false),
            "étendue NaN : pas de relais inventé");
        Cadre.Verifier(!MoletteBadgeExtrait.HoteTexteSansExtentSens(true, double.PositiveInfinity, 0, false),
            "étendue infinie : pas de relais inventé");
    }

    public static void Test_Molette_AccumulerDelta()
    {
        long reste = 0;
        Cadre.VerifierEgal(0L, MoletteBadgeExtrait.AccumulerDelta(reste, -40, out reste), "Delta fin -40 : pas encore de cran");
        Cadre.VerifierEgal(-40L, reste, "reste -40 accumulé");
        Cadre.VerifierEgal(0L, MoletteBadgeExtrait.AccumulerDelta(reste, -40, out reste), "Delta fin -40 : toujours pas de cran");
        Cadre.VerifierEgal(-120L, MoletteBadgeExtrait.AccumulerDelta(reste, -40, out reste), "3e Delta fin : cran complet -120");
        Cadre.VerifierEgal(0L, reste, "reste vidé après cran");
        Cadre.VerifierEgal(-240L, MoletteBadgeExtrait.AccumulerDelta(reste, -250, out reste), "Delta -250 : 2 crans effectifs");
        Cadre.VerifierEgal(-10L, reste, "reste -10 après -250");
        Cadre.VerifierEgal(120L, MoletteBadgeExtrait.AccumulerDelta(reste, 130, out reste), "changement de sens : reste jeté, +130 -> +120");
        Cadre.VerifierEgal(10L, reste, "reste +10 après changement de sens");
        Cadre.VerifierEgal(0L, MoletteBadgeExtrait.AccumulerDelta(reste, 0, out reste), "Delta 0 : rien");
        Cadre.VerifierEgal(10L, reste, "reste inchangé par Delta 0");
        long effectif = MoletteBadgeExtrait.AccumulerDelta(0, int.MinValue, out reste);
        Cadre.Verifier(effectif < 0 && effectif % 120 == 0, $"int.MinValue : effectif multiple de 120 sans débordement (obtenu {effectif})");
    }

    public static void Test_Molette_OffsetCiblePage()
    {
        Cadre.VerifierPresque(200, MoletteBadgeExtrait.OffsetCiblePage(0, 1000, -120, 200, 1), 1e-9, "page : 0 -> 200 (1 page)");
        Cadre.VerifierPresque(600, MoletteBadgeExtrait.OffsetCiblePage(0, 1000, -240, 200, 3), 1e-9, "page : 3 crans -> 600");
        Cadre.VerifierPresque(1000, MoletteBadgeExtrait.OffsetCiblePage(900, 1000, -120, 200, 1), 1e-9, "page : borné au bout");
        Cadre.VerifierPresque(0, MoletteBadgeExtrait.OffsetCiblePage(100, 1000, 120, 200, 1), 1e-9, "page haut : borné à 0");
        Cadre.VerifierPresque(1000, MoletteBadgeExtrait.OffsetCiblePage(1000, 1000, -120, 200, 1), 1e-9, "page au bout : inchangé (relais)");
        Cadre.VerifierPresque(42, MoletteBadgeExtrait.OffsetCiblePage(42, 1000, -120, double.NaN, 1), 1e-9, "viewport NaN : aucun déplacement modèle");
        Cadre.VerifierPresque(1000, MoletteBadgeExtrait.OffsetCible(0, 1000, -120, -1, 16), 1e-9, "OffsetCible mode page sans viewport : bout");
    }

    public static void Test_Molette_OffsetCibleLogique()
    {
        // Liste logique (CanContentScroll) : 25 items défilables,
        // pas d'une ligne = 1 item. Un cran = 3 items, pas la fin.
        Cadre.VerifierPresque(3, MoletteBadgeExtrait.OffsetCible(0, 25, -120, 3, 1), 1e-9, "logique : 0 -> 3 items");
        Cadre.VerifierPresque(13, MoletteBadgeExtrait.OffsetCible(10, 25, -120, 3, 1), 1e-9, "logique : 10 -> 13");
        Cadre.VerifierPresque(7, MoletteBadgeExtrait.OffsetCible(10, 25, 120, 3, 1), 1e-9, "logique haut : 10 -> 7");
        Cadre.VerifierPresque(25, MoletteBadgeExtrait.OffsetCible(24, 25, -120, 3, 1), 1e-9, "logique : 24 -> 25 (borné, pas au-delà)");
        Cadre.VerifierPresque(25, MoletteBadgeExtrait.OffsetCible(25, 25, -120, 3, 1), 1e-9, "logique en bas : inchangé");
        Cadre.VerifierPresque(0, MoletteBadgeExtrait.OffsetCible(2, 25, 120, 3, 1), 1e-9, "logique : 2 -> 0 (borné)");
        Cadre.VerifierPresque(6, MoletteBadgeExtrait.OffsetCible(0, 25, -240, 3, 1), 1e-9, "logique 2 crans : 0 -> 6");
    }

    public static void Test_Molette_OffsetCiblePhysiqueEtExtremes()
    {
        // Physique : pas de ligne paramétré (16 à titre de modèle ;
        // la production roule LineDown, WPF définit le pas réel).
        Cadre.VerifierPresque(48, MoletteBadgeExtrait.OffsetCible(0, 500, -120, 3, 16), 1e-9, "physique : 0 -> 48 (3 lignes)");
        Cadre.VerifierPresque(500, MoletteBadgeExtrait.OffsetCible(480, 500, -120, 3, 16), 1e-9, "physique : 480 -> 500 (borné)");
        Cadre.VerifierPresque(0, MoletteBadgeExtrait.OffsetCible(30, 500, 120, 3, 16), 1e-9, "physique haut : 30 -> 0 (borné)");
        Cadre.VerifierPresque(500, MoletteBadgeExtrait.OffsetCible(0, 500, int.MinValue, 3, 16), 1e-9, "Delta=int.MinValue : borné à la fin, sans débordement");
        Cadre.VerifierPresque(0, MoletteBadgeExtrait.OffsetCible(500, 500, int.MaxValue, 3, 16), 1e-9, "Delta=int.MaxValue haut : borné au début");
        Cadre.VerifierPresque(42, MoletteBadgeExtrait.OffsetCible(42, 500, 0, 3, 16), 1e-9, "Delta 0 : offset inchangé");
        Cadre.VerifierPresque(0, MoletteBadgeExtrait.OffsetCible(double.NaN, 500, -120, 3, 16), 1e-9, "offset NaN : retombée 0 puis borné (0, pas de saut)");
        Cadre.VerifierPresque(3, MoletteBadgeExtrait.OffsetCible(0, 500, -120, 3, double.NaN), 1e-9, "pas NaN : retombée pas=1 (3 lignes x 1 = 3)");
    }

    public static void Test_Molette_OffsetCibleFuzzBornes()
    {
        double[] offsets = Cadre.FuzzDoubles(5801, 400).ToArray();
        double[] hauteurs = Cadre.FuzzDoubles(5802, 400).ToArray();
        int[] deltas = { -120, 120, -240, 60, 0, int.MinValue, int.MaxValue, -1, 1 };
        for (int i = 0; i < offsets.Length; i++)
        {
            double hauteur = hauteurs[i];
            double max = double.IsFinite(hauteur) ? Math.Max(0, hauteur) : 0;
            foreach (int delta in deltas)
            {
                double cible = MoletteBadgeExtrait.OffsetCible(offsets[i], hauteur, delta, 3, 16);
                Cadre.Verifier(double.IsFinite(cible) && cible >= 0 && cible <= max,
                    $"fuzz cible bornée : offset={offsets[i]}, hauteur={hauteur}, delta={delta} -> {cible} hors [0,{max}]");
            }
        }
    }

    public static void Test_Molette_AncienSautALaFin()
    {
        // Preuve du bug v57 (rapport : « la scrollbar vas
        // directement à la fin »). Liste logique de choix
        // (playgrounds/générateur, Height=180, ~25 items
        // défilables), un seul cran vers le bas depuis le haut.
        // Ancien enchaînement : le handler de la liste défile
        // 3 lignes (OffsetCible pas=1), puis le handler du
        // ScrollViewerCustom interne (handledEventsToo, Handled
        // ignoré) applique le Delta brut : +120 items -> fin.
        double apresLignes = MoletteBadgeExtrait.OffsetCible(0, 25, -120, 3, 1);
        double ancien = AncienOffsetDeltaBrut(apresLignes, 25, -120);
        Cadre.VerifierPresque(3, apresLignes, 1e-9, "ancien, étape 1 : la liste défile 3 lignes");
        Cadre.VerifierPresque(25, ancien, 1e-9, "ancien, étape 2 : Delta brut logique -> directement à la fin (bug v57)");

        // Même sans le handler de liste, le Delta brut seul sur
        // un viewer logique saute à la fin en un cran.
        Cadre.VerifierPresque(25, AncienOffsetDeltaBrut(0, 25, -120), 1e-9,
            "ancien Delta brut seul (logique) : 0 -> fin en un cran");

        // Nouveau : propriétaire unique + pas en lignes. Un cran
        // depuis le haut donne 3 items, pas la fin ; il faut
        // 9 crans pour atteindre le bas (25 items).
        double nouveau = MoletteBadgeExtrait.OffsetCible(0, 25, -120, 3, 1);
        Cadre.VerifierPresque(3, nouveau, 1e-9, "nouveau : un cran -> 3 items");
        double offset = 0;
        int crans = 0;
        while (offset < 25 && crans < 100)
        {
            offset = MoletteBadgeExtrait.OffsetCible(offset, 25, -120, 3, 1);
            crans++;
        }
        Cadre.VerifierEgal(9, crans, "nouveau : 9 crans pour 25 items (3 par cran, dernier borné)");

        // Physique : l'ancien pas valait 120 px d'un coup ; le
        // nouveau vaut 3 lignes (48 au pas modèle de 16).
        Cadre.VerifierPresque(120, AncienOffsetDeltaBrut(0, 500, -120), 1e-9, "ancien physique : +120 px par cran");
        Cadre.VerifierPresque(48, MoletteBadgeExtrait.OffsetCible(0, 500, -120, 3, 16), 1e-9, "nouveau physique : +3 lignes par cran");
    }

    public static void Test_Molette_RelaisArbitrage()
    {
        // Intérieur logique (pas 1) dans une page physique
        // (pas modèle 16). L'intérieur défile tant qu'il peut ;
        // au bout, la page prend le relais — jamais les deux.
        var (i1, p1) = SimulerCran(0, 25, 1, 0, 500, 16, -120);
        Cadre.VerifierPresque(3, i1, 1e-9, "relais : intérieur défile (0->3)");
        Cadre.VerifierPresque(0, p1, 1e-9, "relais : page immobile pendant que l'intérieur défile");

        var (i2, p2) = SimulerCran(25, 25, 1, 100, 500, 16, -120);
        Cadre.VerifierPresque(25, i2, 1e-9, "relais au bout : intérieur immobile");
        Cadre.VerifierPresque(148, p2, 1e-9, "relais au bout : page défile de 3 lignes (100->148)");

        // Partiel : il reste 1 item à l'intérieur. Le cran le
        // consomme (borné à la fin), la page attend le cran
        // suivant — aucun double défilement.
        var (i3, p3) = SimulerCran(24, 25, 1, 100, 500, 16, -120);
        Cadre.VerifierPresque(25, i3, 1e-9, "partiel : intérieur finit sa course (24->25)");
        Cadre.VerifierPresque(100, p3, 1e-9, "partiel : page immobile sur ce cran");
        var (i4, p4) = SimulerCran(i3, 25, 1, p3, 500, 16, -120);
        Cadre.VerifierPresque(25, i4, 1e-9, "cran suivant : intérieur toujours au bout");
        Cadre.VerifierPresque(148, p4, 1e-9, "cran suivant : la page prend le relais");

        // Liste de navigation dimensionnée au contenu
        // (ScrollableHeight=0, sidebar) : la page défile tout de
        // suite, la liste ne piège pas la molette.
        var (i5, p5) = SimulerCran(0, 0, 1, 0, 900, 16, -120);
        Cadre.VerifierPresque(0, i5, 1e-9, "navigation sans défilement propre : intérieur immobile");
        Cadre.VerifierPresque(48, p5, 1e-9, "navigation : la sidebar défile (0->48)");

        // Sens haut symétrique : intérieur en haut -> relais haut.
        var (i6, p6) = SimulerCran(0, 25, 1, 200, 500, 16, 120);
        Cadre.VerifierPresque(0, i6, 1e-9, "relais haut : intérieur en haut, immobile");
        Cadre.VerifierPresque(152, p6, 1e-9, "relais haut : page remonte de 3 lignes (200->152)");
    }

    public static void Test_Badge_PlacementQuatreCoins()
    {
        var tr = MoletteBadgeExtrait.PlacementCoin(BadgePosition.TopRight, 0);
        Cadre.Verifier(tr.ADroite && !tr.EnBas, "TopRight : droite + haut");
        Cadre.VerifierPresque(0, tr.MargeGauche, 1e-9, "TopRight marge gauche 0");
        Cadre.VerifierPresque(-10, tr.MargeHaut, 1e-9, "TopRight marge haut -10");
        Cadre.VerifierPresque(-10, tr.MargeDroite, 1e-9, "TopRight marge droite -10");
        Cadre.VerifierPresque(0, tr.MargeBas, 1e-9, "TopRight marge bas 0");

        var tl = MoletteBadgeExtrait.PlacementCoin(BadgePosition.TopLeft, 0);
        Cadre.Verifier(!tl.ADroite && !tl.EnBas, "TopLeft : gauche + haut");
        Cadre.VerifierPresque(-10, tl.MargeGauche, 1e-9, "TopLeft marge gauche -10");
        Cadre.VerifierPresque(-10, tl.MargeHaut, 1e-9, "TopLeft marge haut -10");

        var br = MoletteBadgeExtrait.PlacementCoin(BadgePosition.BottomRight, 0);
        Cadre.Verifier(br.ADroite && br.EnBas, "BottomRight : droite + bas");
        Cadre.VerifierPresque(-10, br.MargeDroite, 1e-9, "BottomRight marge droite -10");
        Cadre.VerifierPresque(-10, br.MargeBas, 1e-9, "BottomRight marge bas -10");
        Cadre.VerifierPresque(0, br.MargeHaut, 1e-9, "BottomRight marge haut 0");

        var bl = MoletteBadgeExtrait.PlacementCoin(BadgePosition.BottomLeft, 0);
        Cadre.Verifier(!bl.ADroite && bl.EnBas, "BottomLeft : gauche + bas");
        Cadre.VerifierPresque(-10, bl.MargeGauche, 1e-9, "BottomLeft marge gauche -10");
        Cadre.VerifierPresque(-10, bl.MargeBas, 1e-9, "BottomLeft marge bas -10");

        var rating = MoletteBadgeExtrait.PlacementCoin(BadgePosition.BottomRight, 4);
        Cadre.VerifierPresque(-14, rating.MargeDroite, 1e-9, "extraOffset 4 (Rating) : dépassement 14");
        Cadre.VerifierPresque(-14, rating.MargeBas, 1e-9, "extraOffset 4 : marge bas -14");

        var nan = MoletteBadgeExtrait.PlacementCoin(BadgePosition.TopRight, double.NaN);
        Cadre.VerifierPresque(-10, nan.MargeHaut, 1e-9, "extraOffset NaN : retombée 0 (marge -10, pas NaN)");

        var inconnu = MoletteBadgeExtrait.PlacementCoin((BadgePosition)99, 0);
        Cadre.Verifier(inconnu.ADroite && !inconnu.EnBas, "position hors enum : retombée TopRight (comme avant)");
    }

    public static void Test_Badge_PositionCoinHote()
    {
        // Hôte 200x100, pastille texte 20x20 : le centre de la
        // pastille tombe exactement sur le coin choisi.
        var (xTr, yTr) = MoletteBadgeExtrait.PositionCoin(200, 100, 20, 20, BadgePosition.TopRight, 0);
        Cadre.VerifierPresque(190, xTr, 1e-9, "TopRight x=190 (centre 200)");
        Cadre.VerifierPresque(-10, yTr, 1e-9, "TopRight y=-10 (centre 0)");

        var (xBr, yBr) = MoletteBadgeExtrait.PositionCoin(200, 100, 20, 20, BadgePosition.BottomRight, 0);
        Cadre.VerifierPresque(190, xBr, 1e-9, "BottomRight x=190 (centre 200)");
        Cadre.VerifierPresque(90, yBr, 1e-9, "BottomRight y=90 (centre 100, le vrai bas)");

        var (xBl, yBl) = MoletteBadgeExtrait.PositionCoin(200, 100, 20, 20, BadgePosition.BottomLeft, 0);
        Cadre.VerifierPresque(-10, xBl, 1e-9, "BottomLeft x=-10");
        Cadre.VerifierPresque(90, yBl, 1e-9, "BottomLeft y=90");

        var (xTl, yTl) = MoletteBadgeExtrait.PositionCoin(200, 100, 20, 20, BadgePosition.TopLeft, 0);
        Cadre.VerifierPresque(-10, xTl, 1e-9, "TopLeft x=-10");
        Cadre.VerifierPresque(-10, yTl, 1e-9, "TopLeft y=-10");

        // Mode point 12x12 : la pastille chevauche le coin.
        var (xDot, yDot) = MoletteBadgeExtrait.PositionCoin(200, 100, 12, 12, BadgePosition.BottomRight, 0);
        Cadre.Verifier(xDot < 200 && xDot + 12 > 200, $"point BottomRight chevauche le coin droit (x={xDot})");
        Cadre.Verifier(yDot < 100 && yDot + 12 > 100, $"point BottomRight chevauche le bas (y={yDot})");

        // extraOffset 4 (Rating) : 4 px plus loin du coin.
        var (xR, yR) = MoletteBadgeExtrait.PositionCoin(200, 100, 20, 20, BadgePosition.BottomRight, 4);
        Cadre.VerifierPresque(194, xR, 1e-9, "Rating BottomRight x=194");
        Cadre.VerifierPresque(94, yR, 1e-9, "Rating BottomRight y=94");
    }

    public static void Test_Badge_AncienneCelluleRangee0()
    {
        // Preuve du bug v57 (figure : BottomRight rendu en haut).
        // Hôte multi-rangées type RichTextBoxCustom (barre
        // d'outils ~36 px, éditeur, statut ; hauteur totale 300).
        // Ancien : sans span, la cellule de la pastille = la
        // rangée 0 (36 px) -> BottomRight tombe à y=26, bas de
        // pastille à 46 : en haut du contrôle.
        var (xAncien, yAncien) = MoletteBadgeExtrait.PositionCoin(200, 36, 20, 20, BadgePosition.BottomRight, 0);
        Cadre.VerifierPresque(26, yAncien, 1e-9, "ancien (cellule rangée 0) : BottomRight y=26");
        Cadre.Verifier(yAncien + 20 < 300 / 5.0, $"ancien : bas de pastille {yAncien + 20} dans le cinquième haut de l'hôte 300 (bug v57)");
        Cadre.VerifierPresque(190, xAncien, 1e-9, "ancien : x déjà correct (le bug est vertical)");

        // Nouveau : PositionBadge pose le span complet, la
        // cellule = tout l'hôte (300) -> le vrai bas.
        var (xNouveau, yNouveau) = MoletteBadgeExtrait.PositionCoin(200, 300, 20, 20, BadgePosition.BottomRight, 0);
        Cadre.VerifierPresque(290, yNouveau, 1e-9, "nouveau (cellule pleine) : BottomRight y=290");
        Cadre.Verifier(yNouveau < 300 && yNouveau + 20 > 300, "nouveau : la pastille chevauche le bas de l'hôte");
        Cadre.VerifierPresque(190, xNouveau, 1e-9, "nouveau : x inchangé");

        // TopRight n'a jamais bougé : rangée 0 ou pleine, même y.
        var (_, yTopAncien) = MoletteBadgeExtrait.PositionCoin(200, 36, 20, 20, BadgePosition.TopRight, 0);
        var (_, yTopNouveau) = MoletteBadgeExtrait.PositionCoin(200, 300, 20, 20, BadgePosition.TopRight, 0);
        Cadre.VerifierPresque(yTopAncien, yTopNouveau, 1e-9, "TopRight : aucun changement de rendu");
    }

    public static void Test_Badge_FuzzCoins()
    {
        var rnd = new Random(5803);
        BadgePosition[] coins = { BadgePosition.TopRight, BadgePosition.TopLeft, BadgePosition.BottomRight, BadgePosition.BottomLeft };
        for (int i = 0; i < 500; i++)
        {
            double hoteL = 20 + rnd.NextDouble() * 600;
            double hoteH = 20 + rnd.NextDouble() * 600;
            double badgeL = 12 + rnd.NextDouble() * 60;
            double badgeH = 12 + rnd.NextDouble() * 30;
            BadgePosition coin = coins[rnd.Next(coins.Length)];
            var (x, y) = MoletteBadgeExtrait.PositionCoin(hoteL, hoteH, badgeL, badgeH, coin, 0);
            bool aDroite = coin is BadgePosition.TopRight or BadgePosition.BottomRight;
            bool enBas = coin is BadgePosition.BottomRight or BadgePosition.BottomLeft;
            double coinX = aDroite ? hoteL : 0;
            double coinY = enBas ? hoteH : 0;
            Cadre.Verifier(x < coinX + badgeL && x + badgeL > coinX - badgeL && Math.Abs(x + badgeL / 2 - coinX) <= badgeL / 2 + 10,
                $"fuzz badge près du coin X : hôte {hoteL}x{hoteH}, badge {badgeL}x{badgeH}, {coin} -> x={x}");
            Cadre.Verifier(Math.Abs(y + badgeH / 2 - coinY) <= badgeH / 2 + 10,
                $"fuzz badge près du coin Y : hôte {hoteL}x{hoteH}, badge {badgeL}x{badgeH}, {coin} -> y={y}");
            // Le centre reste à au plus 10 px du coin sur chaque
            // axe (dépassement fixe 10, pastille centrée au plus
            // à badge/2 - 10 du coin) : jamais à l'autre bout.
            Cadre.Verifier(Math.Abs(x + badgeL / 2 - coinX) <= Math.Abs(badgeL / 2 - 10) + 1e-9,
                $"fuzz centre X borné : {coin} -> centre {x + badgeL / 2}, coin {coinX}");
            Cadre.Verifier(Math.Abs(y + badgeH / 2 - coinY) <= Math.Abs(badgeH / 2 - 10) + 1e-9,
                $"fuzz centre Y borné : {coin} -> centre {y + badgeH / 2}, coin {coinY}");
        }
    }

    public static void Test_CoinScrollViewer_RayonsBornes()
    {
        var r1 = MoletteBadgeExtrait.RayonsBornes(10, 10, 10, 10, 200, 100);
        Cadre.VerifierPresque(10, r1.HautGauche, 1e-9, "rayons 10 sur 200x100 : inchangés");
        Cadre.VerifierPresque(10, r1.BasDroite, 1e-9, "rayons 10 : bas-droite inchangé");

        var r2 = MoletteBadgeExtrait.RayonsBornes(100, 100, 100, 100, 100, 50);
        Cadre.VerifierPresque(25, r2.HautGauche, 1e-9, "rayons 100 sur 100x50 : facteur 0.25 -> 25");
        Cadre.VerifierPresque(25, r2.BasGauche, 1e-9, "rayons 100 : bas-gauche 25");

        var r3 = MoletteBadgeExtrait.RayonsBornes(20, 0, 20, 0, 100, 100);
        Cadre.VerifierPresque(20, r3.HautGauche, 1e-9, "asymétrique 20/0/20/0 sur 100x100 : inchangé");
        Cadre.VerifierPresque(0, r3.HautDroite, 1e-9, "asymétrique : coin vif reste 0");

        var r4 = MoletteBadgeExtrait.RayonsBornes(80, 80, 0, 0, 100, 100);
        Cadre.VerifierPresque(50, r4.HautGauche, 1e-9, "haut 80+80 > largeur 100 : facteur 0.625 -> 50");
        Cadre.VerifierPresque(0, r4.BasDroite, 1e-9, "bas 0 : inchangé par le facteur");

        var r5 = MoletteBadgeExtrait.RayonsBornes(double.NaN, -5, 10, double.PositiveInfinity, 100, 100);
        Cadre.VerifierPresque(0, r5.HautGauche, 1e-9, "NaN -> 0");
        Cadre.VerifierPresque(0, r5.HautDroite, 1e-9, "négatif -> 0");
        Cadre.VerifierPresque(0, r5.BasGauche, 1e-9, "infini -> 0");
        Cadre.VerifierPresque(10, r5.BasDroite, 1e-9, "rayon sain conservé");

        var r6 = MoletteBadgeExtrait.RayonsBornes(10, 10, 10, 10, 0, 0);
        Cadre.VerifierPresque(0, r6.HautGauche, 1e-9, "taille 0 : rayons 0 (aucun détourage)");

        var r7 = MoletteBadgeExtrait.RayonsBornes(0, 0, 0, 0, 100, 100);
        Cadre.VerifierPresque(0, r7.HautGauche, 1e-9, "rayons 0 : 0 (coins vifs, rendu historique)");
    }

    public static void Test_CoinScrollViewer_RayonBarreEffectif()
    {
        var defaut = (6.0, 6.0, 6.0, 6.0);
        var cadre = (12.0, 12.0, 12.0, 12.0);
        var carre = (0.0, 0.0, 0.0, 0.0);
        var specifique = (2.0, 2.0, 2.0, 2.0);

        var r1 = MoletteBadgeExtrait.RayonBarreEffectif(false, defaut, false, carre);
        Cadre.VerifierPresque(6, r1.HautGauche, 1e-9, "rien posé : défaut scrollbar 6 (look historique)");

        var r2 = MoletteBadgeExtrait.RayonBarreEffectif(false, defaut, true, cadre);
        Cadre.VerifierPresque(12, r2.HautGauche, 1e-9, "cadre posé, scrollbar non posée : la barre suit le cadre (12)");

        var r3 = MoletteBadgeExtrait.RayonBarreEffectif(true, specifique, true, cadre);
        Cadre.VerifierPresque(2, r3.HautGauche, 1e-9, "scrollbar posée (2) + cadre posé (12) : le spécifique gagne");

        var r4 = MoletteBadgeExtrait.RayonBarreEffectif(true, carre, true, cadre);
        Cadre.VerifierPresque(0, r4.HautGauche, 1e-9, "scrollbar posée à 0 + cadre 12 : pastille carrée explicite respectée");

        var r5 = MoletteBadgeExtrait.RayonBarreEffectif(false, defaut, true, carre);
        Cadre.VerifierPresque(0, r5.HautGauche, 1e-9, "cadre posé à 0 explicite : la barre devient carrée comme le cadre");

        var r6 = MoletteBadgeExtrait.RayonBarreEffectif(true, specifique, false, carre);
        Cadre.VerifierPresque(2, r6.HautGauche, 1e-9, "scrollbar posée seule : elle s'applique");
    }
    // Décision 17 (v59) : index cible d'un cran de molette
    // fermé + focusé, parité SelectNext/SelectPrev du ComboBox
    // WPF (sources dotnet/wpf) : Delta < 0 = suivant, Delta > 0
    // = précédent, borné sans rebouclage ; sans sélection, bas =
    // premier, haut = rien (asymétrie native). Déviation
    // documentée : Delta = 0 -> rien (le natif choisit le
    // précédent via sa branche « sinon » ; VAL-34 : Delta 0 ne
    // change rien).
    public static void Test_Molette_IndexCibleCombo()
    {
        Cadre.VerifierEgal(6, MoletteBadgeExtrait.IndexCibleMolette(5, 30, -120), "bas depuis 5 -> 6 (suivant)");
        Cadre.VerifierEgal(4, MoletteBadgeExtrait.IndexCibleMolette(5, 30, 120), "haut depuis 5 -> 4 (précédent)");
        Cadre.VerifierEgal(6, MoletteBadgeExtrait.IndexCibleMolette(5, 30, -1), "Delta fin -1 -> suivant (1 cran minimum)");
        Cadre.VerifierEgal(4, MoletteBadgeExtrait.IndexCibleMolette(5, 30, 1), "Delta fin +1 -> précédent");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMolette(0, 30, 120), "borne haute : 0 + haut -> rien");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMolette(29, 30, -120), "borne basse : 29 + bas -> rien (pas de rebouclage)");
        Cadre.VerifierEgal(0, MoletteBadgeExtrait.IndexCibleMolette(-1, 30, -120), "sans sélection + bas -> premier (0)");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMolette(-1, 30, 120), "sans sélection + haut -> rien (asymétrie native)");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMolette(5, 30, 0), "Delta 0 -> rien (déviation documentée)");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMolette(-1, 0, -120), "source vide -> rien");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMolette(0, 1, -120), "un seul élément, bas -> rien");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMolette(0, 1, 120), "un seul élément, haut -> rien");
        Cadre.VerifierEgal(1, MoletteBadgeExtrait.IndexCibleMolette(0, 2, int.MinValue), "Delta int.MinValue -> suivant, sans débordement");
        Cadre.VerifierEgal(0, MoletteBadgeExtrait.IndexCibleMolette(1, 2, int.MaxValue), "Delta int.MaxValue -> précédent");
    }

    // Saut des non-sélectionnables (re-vérification adverse
    // 2026-12-06) : parité SelectItemHelper du ComboBox WPF —
    // la molette saute les lignes désactivées comme le clic ne
    // peut pas les choisir. Ancien modèle : IndexCibleMolette
    // choisissait la ligne désactivée.
    public static void Test_Molette_IndexCibleSelectable()
    {
        static bool Tous(int i) => true;
        static bool Sauf6(int i) => i != 6;
        static bool Aucun(int i) => false;

        Cadre.VerifierEgal(6, MoletteBadgeExtrait.IndexCibleMoletteSelectable(5, 30, -120, Tous),
            "tous sélectionnables : bas 5 -> 6 (comme IndexCibleMolette)");
        Cadre.VerifierEgal(7, MoletteBadgeExtrait.IndexCibleMoletteSelectable(5, 30, -120, Sauf6),
            "6 désactivé : bas 5 -> 7 (saut)");
        Cadre.VerifierEgal(5, MoletteBadgeExtrait.IndexCibleMoletteSelectable(7, 30, 120, Sauf6),
            "6 désactivé : haut 7 -> 5 (saut)");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMoletteSelectable(5, 30, -120, Aucun),
            "aucun sélectionnable : bas -> rien");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMoletteSelectable(5, 30, 120, Aucun),
            "aucun sélectionnable : haut -> rien");
        Cadre.VerifierEgal(1, MoletteBadgeExtrait.IndexCibleMoletteSelectable(-1, 30, -120, i => i != 0),
            "sans sélection, 0 désactivé : bas -> 1 (premier sélectionnable)");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMoletteSelectable(-1, 30, 120, Tous),
            "sans sélection : haut -> rien (asymétrie native conservée)");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMoletteSelectable(28, 30, -120, i => i != 29),
            "dernier désactivé : bas 28 -> rien (pas de rebouclage)");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMoletteSelectable(1, 30, 120, i => i != 0),
            "premier désactivé : haut 1 -> rien");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMoletteSelectable(5, 30, 0, Tous),
            "Delta 0 -> rien");
        Cadre.VerifierEgal(-1, MoletteBadgeExtrait.IndexCibleMoletteSelectable(5, 0, -120, Tous),
            "source vide -> rien");
        Cadre.VerifierEgal(6, MoletteBadgeExtrait.IndexCibleMolette(5, 30, -120),
            "ancien modèle : bas 5 -> 6 même si 6 désactivé (le saut change le comportement)");
        // Équivalence totale quand tout est sélectionnable.
        var rnd = new Random(131);
        for (int k = 0; k < 500; k++)
        {
            int idx = rnd.Next(-1, 40);
            int delta = rnd.Next(-240, 241);
            Cadre.VerifierEgal(
                MoletteBadgeExtrait.IndexCibleMolette(idx, 30, delta),
                MoletteBadgeExtrait.IndexCibleMoletteSelectable(idx, 30, delta, Tous),
                $"équivalence tout-sélectionnable #{k} (index {idx}, delta {delta})");
        }
    }

    // Exposition UIA des items ComboBox (lot 274, décision
    // Samuel 2026-12-14) : table de vérité complète —
    // défaut (exposeWhenClosed vrai) = exposés fermé comme
    // ouvert (contrat actuel VAL-65 B, SEC-39 inchangé) ;
    // opt-in (faux) = aucun item fermé, exposition complète
    // dès l'ouverture (navigation lecteur d'écran préservée
    // là où elle sert).
    public static void Test_Combo_ItemsExposesUIA()
    {
        Cadre.VerifierEgal(true, MoletteBadgeExtrait.ItemsExposesUIA(true, false),
            "défaut + fermé -> exposés (comportement actuel)");
        Cadre.VerifierEgal(true, MoletteBadgeExtrait.ItemsExposesUIA(true, true),
            "défaut + ouvert -> exposés");
        Cadre.VerifierEgal(false, MoletteBadgeExtrait.ItemsExposesUIA(false, false),
            "opt-in + fermé -> aucun item exposé");
        Cadre.VerifierEgal(true, MoletteBadgeExtrait.ItemsExposesUIA(false, true),
            "opt-in + ouvert -> exposés (navigation à l'ouverture)");
    }

    // Modèle « ancien » décision 17 : avant le correctif, la
    // molette fermé + focusé ne changeait jamais la sélection
    // (aucun handler sur la face) et la page défilait — le modèle
    // rejoue ce comportement pour prouver l'écart au natif.
    public static void Test_Molette_IndexCibleComboAncienModele()
    {
        static int AncienIndex(int indexActuel, int nombre, int delta) => -1;
        Cadre.VerifierEgal(-1, AncienIndex(5, 30, -120), "ancien : bas ne changeait rien (page défilait)");
        Cadre.Verifier(AncienIndex(5, 30, -120) != MoletteBadgeExtrait.IndexCibleMolette(5, 30, -120),
            "ancien != nouveau sur bas depuis 5 (le correctif change le comportement)");
        Cadre.VerifierEgal(AncienIndex(0, 30, 120), MoletteBadgeExtrait.IndexCibleMolette(0, 30, 120),
            "ancien == nouveau à la borne haute (rien dans les deux cas)");
    }

}
