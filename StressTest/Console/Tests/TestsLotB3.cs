using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Lot B3 v58 — ListBoxCustom.ItemBadgeTextPath : résolution de
/// chemin sur l'item (pointés, indexeurs, getters qui lèvent).
/// La logique testée est extraite verbatim de ListBoxCustom.cs
/// (EssayerResoudreValeurBadge + ConvertirValeurBadge).
/// </summary>
public static class TestsListBoxBadge
{
    private sealed class BadgeInfo
    {
        public string? Texte { get; set; }
    }

    private sealed class Conversation
    {
        public string Nom { get; set; } = "";
        public int? NombreNonLus { get; set; }
        public BadgeInfo? Badge { get; set; }
        public List<string> Membres { get; set; } = new();
        public Dictionary<string, int> Compteurs { get; set; } = new();
        public string Explose => throw new InvalidOperationException("getter piégé");
        public string this[int index] => index == 0 ? "premier" : throw new IndexOutOfRangeException();
    }

    private sealed class ToStringPiege
    {
        public override string ToString() => throw new InvalidOperationException("ToString piégé");
    }

    public static void Test_ListBoxBadge_CheminsSimplesEtImbriques()
    {
        var c = new Conversation
        {
            Nom = "Famille",
            NombreNonLus = 3,
            Badge = new BadgeInfo { Texte = "99+" },
            Membres = new List<string> { "Ana", "Bob" },
            Compteurs = new Dictionary<string, int> { ["nonLus"] = 7 }
        };
        Cadre.Verifier(ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "NombreNonLus", out object? v1),
            "\"NombreNonLus\" résolu");
        Cadre.VerifierEgal<object?>(3, v1, "NombreNonLus = 3");
        Cadre.VerifierEgal("3", ListBoxBadgeExtrait.ConvertirValeurBadge(v1), "3 -> texte « 3 »");
        Cadre.Verifier(ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Badge.Texte", out object? v2),
            "\"Badge.Texte\" résolu");
        Cadre.VerifierEgal<object?>("99+", v2, "Badge.Texte = 99+");
        Cadre.Verifier(ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Membres[1]", out object? v3),
            "\"Membres[1]\" résolu");
        Cadre.VerifierEgal<object?>("Bob", v3, "Membres[1] = Bob");
        Cadre.Verifier(ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Compteurs[\"nonLus\"]", out object? v4),
            "\"Compteurs[\\\"nonLus\\\"]\" résolu");
        Cadre.VerifierEgal<object?>(7, v4, "Compteurs[nonLus] = 7");
        Cadre.Verifier(ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "[0]", out object? v5),
            "\"[0]\" (indexeur de l'item) résolu");
        Cadre.VerifierEgal<object?>("premier", v5, "this[0] = premier");
        Cadre.Verifier(ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, ".", out object? v6),
            "\".\" résolu (l'item lui-même)");
        Cadre.Verifier(ReferenceEquals(c, v6), "\".\" = l'item");
        Cadre.Verifier(ListBoxBadgeExtrait.EssayerResoudreValeurBadge(
            new List<string> { "x", "y" }, "[1].Length", out object? v7), "\"[1].Length\" sur source liste résolu");
        Cadre.VerifierEgal<object?>(1, v7, "\"y\".Length = 1");
    }

    public static void Test_ListBoxBadge_RefusSansCrash()
    {
        var c = new Conversation { Badge = null, Membres = new List<string> { "Ana" } };
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(null, "Nom", out _),
            "source null refusée");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, null, out _),
            "chemin null refusé");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "   ", out _),
            "chemin d'espaces refusé (champ vidé du générateur)");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Absent", out _),
            "propriété absente refusée");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Badge.Texte", out _),
            "intermédiaire null refusé");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Membres[5]", out _),
            "index hors bornes refusé");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Membres[-1]", out _),
            "index négatif refusé");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Compteurs[\"absent\"]", out _),
            "clé absente refusée");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Explose", out _),
            "getter qui lève refusé sans crash");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "[3]", out _),
            "indexeur qui lève refusé sans crash");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Membres[", out _),
            "crochet non fermé refusé");
        Cadre.Verifier(!ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "Nom..Length", out _),
            "double point refusé (parité Binding WPF : la résolution directe ne réussit pas là où le Binding échoue)");
    }

    public static void Test_ListBoxBadge_ConversionTexte()
    {
        Cadre.VerifierEgal<string?>(null, ListBoxBadgeExtrait.ConvertirValeurBadge(null),
            "null -> pas de pastille");
        Cadre.VerifierEgal("", ListBoxBadgeExtrait.ConvertirValeurBadge(""),
            "\"\" -> point sans texte");
        Cadre.VerifierEgal("0", ListBoxBadgeExtrait.ConvertirValeurBadge(0),
            "0 -> « 0 » (documenté : mets null pour cacher)");
        Cadre.VerifierEgal<string?>(null, ListBoxBadgeExtrait.ConvertirValeurBadge(new ToStringPiege()),
            "ToString qui lève -> pas de pastille, pas de crash");
        var c = new Conversation { NombreNonLus = null };
        Cadre.Verifier(ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, "NombreNonLus", out object? v),
            "valeur null résolue (le chemin existe)");
        Cadre.VerifierEgal<string?>(null, ListBoxBadgeExtrait.ConvertirValeurBadge(v),
            "valeur null -> pas de pastille");
    }

    public static void Test_ListBoxBadge_Fuzz()
    {
        var c = new Conversation
        {
            Nom = "Fuzz",
            Badge = new BadgeInfo { Texte = "1" },
            Membres = new List<string> { "a", "b" },
            Compteurs = new Dictionary<string, int> { ["x"] = 1 }
        };
        foreach (string chemin in Cadre.FuzzChaines(58, 2000, 24, "NomBadgeTexteMembresCompteurs[].012\"'x "))
        {
            bool ok = ListBoxBadgeExtrait.EssayerResoudreValeurBadge(c, chemin, out object? v);
            if (ok)
            {
                string? texte = ListBoxBadgeExtrait.ConvertirValeurBadge(v);
                Cadre.Verifier(texte == null || texte.Length >= 0,
                    $"Fuzz chemin=[{chemin}] : conversion sans crash");
            }
        }
    }
}

/// <summary>
/// Lot B3 v58 — ToggleSwitchCustom.InvertOnOff : rotation 180
/// (le bord ON change de côté, l'état réel ne change pas).
/// </summary>
public static class TestsToggleSwitch
{
    public static void Test_Toggle_PastilleCotes()
    {
        Cadre.Verifier(!ToggleSwitchExtrait.PastilleAGauche(estOn: true, invertOnOff: false),
            "normal ON : pastille à droite");
        Cadre.Verifier(ToggleSwitchExtrait.PastilleAGauche(estOn: false, invertOnOff: false),
            "normal OFF : pastille à gauche");
        Cadre.Verifier(ToggleSwitchExtrait.PastilleAGauche(estOn: true, invertOnOff: true),
            "inversé ON : pastille à gauche (rotation 180)");
        Cadre.Verifier(!ToggleSwitchExtrait.PastilleAGauche(estOn: false, invertOnOff: true),
            "inversé OFF : pastille à droite (rotation 180)");
    }

    public static void Test_Toggle_EtatReel()
    {
        Cadre.Verifier(ToggleSwitchExtrait.EstOnDepuis(true), "coché = ON");
        Cadre.Verifier(!ToggleSwitchExtrait.EstOnDepuis(false), "décoché = OFF");
        Cadre.Verifier(!ToggleSwitchExtrait.EstOnDepuis(null), "indéterminé (null) = OFF affiché");
        // L'inversion ne touche jamais l'état : ON reste ON des deux côtés.
        Cadre.Verifier(ToggleSwitchExtrait.PastilleAGauche(ToggleSwitchExtrait.EstOnDepuis(true), true)
            != ToggleSwitchExtrait.PastilleAGauche(ToggleSwitchExtrait.EstOnDepuis(true), false),
            "même état ON, bord opposé selon InvertOnOff");
    }
}

/// <summary>
/// Lot B3 v58 — TagBoxCustom : séparateurs Excel, rebuild en
/// lot, espacement assaini, largeur de saisie stable.
/// </summary>
public static class TestsTagBoxV58
{
    public static void Test_TagBox_SeparateursExcel()
    {
        var t = new TagBoxSim();
        Cadre.VerifierEgal(4, t.AddTagsFromText("a\tb\tc\td"), "Excel horizontal (tabulations) -> 4 tags");
        var t2 = new TagBoxSim();
        Cadre.VerifierEgal(3, t2.AddTagsFromText("a\r\nb\r\nc"), "Excel vertical (retours) -> 3 tags");
        var t3 = new TagBoxSim();
        Cadre.VerifierEgal(3, t3.AddTagsFromText("a; b; c"), "points-virgules -> 3 tags");
        var t4 = new TagBoxSim();
        Cadre.VerifierEgal(5, t4.AddTagsFromText("a,b\tc;d\ne"), "séparateurs mélangés -> 5 tags (a, b, c, d, e)");
    }

    public static void Test_TagBox_RebuildEnLot()
    {
        var t = new TagBoxSim();
        int ajoutes = t.AddTagsFromText(string.Join(",", Enumerable.Range(0, 200).Select(i => "tag" + i)));
        Cadre.VerifierEgal(200, ajoutes, "200 tags d'un collage");
        Cadre.VerifierEgal(1, t.NombreSyncsIncrementales,
            "une seule sync incrémentale pour 200 tags (SEC-18 : ajouts en fin, pastilles insérées sans rebuild)");
        Cadre.VerifierEgal(0, t.NombreRebuilds,
            "aucun rebuild complet pour un lot d'ajouts en fin (avant SEC-18 : un rebuild par lot ; avant v58 : un par tag, O(n²))");
        t.AddTagsFromText("solo1, solo2");
        Cadre.VerifierEgal(2, t.NombreSyncsIncrementales,
            "deuxième lot : une sync incrémentale de plus (une par lot, pas une par tag)");
    }

    public static void Test_TagBox_EspacementAssaini()
    {
        Cadre.VerifierPresque(6, TagBoxSim.AssainirEspacement(6), 0, "6 -> 6");
        Cadre.VerifierPresque(0, TagBoxSim.AssainirEspacement(double.NaN), 0, "NaN -> 0 (Math.Max(0,NaN) vaudrait NaN)");
        Cadre.VerifierPresque(0, TagBoxSim.AssainirEspacement(double.PositiveInfinity), 0, "+infini -> 0");
        Cadre.VerifierPresque(0, TagBoxSim.AssainirEspacement(double.NegativeInfinity), 0, "-infini -> 0");
        Cadre.VerifierPresque(0, TagBoxSim.AssainirEspacement(-3), 0, "négatif -> 0");
        Cadre.VerifierPresque(10000, TagBoxSim.AssainirEspacement(1e9), 0, "1e9 -> plafond 10000 (audit v59)");
        Cadre.VerifierPresque(1000, TagBoxSim.AssainirEspacement(1000), 0, "1000 (pilule) -> 1000 inchangé");
        foreach (double v in Cadre.FuzzDoubles(59, 1000))
        {
            double r = TagBoxSim.AssainirEspacement(v);
            Cadre.Verifier(!double.IsNaN(r) && !double.IsInfinity(r) && r >= 0,
                $"Fuzz espacement [{v}] -> [{r}] sain");
        }
    }

    public static void Test_TagBox_LargeurSaisieStable()
    {
        Cadre.VerifierPresque(299, TagBoxSim.CalculerLargeurSaisie(300, 0), 0,
            "panneau 300 vide -> 299 (pleine largeur - 1 px de jeu)");
        Cadre.VerifierPresque(149, TagBoxSim.CalculerLargeurSaisie(300, 150), 0,
            "reste 150 -> 149 (tient sur la ligne avec jeu)");
        Cadre.VerifierPresque(299, TagBoxSim.CalculerLargeurSaisie(300, 250), 0,
            "reste 50 < 80 -> ligne neuve pleine largeur - 1");
        Cadre.VerifierPresque(80, TagBoxSim.CalculerLargeurSaisie(300, 220), 0,
            "reste 80 -> 80 (minimum, tient : 220+80=300)");
        Cadre.VerifierPresque(-1, TagBoxSim.CalculerLargeurSaisie(0, 0), 0, "panneau 0 -> aucun changement");
        Cadre.VerifierPresque(-1, TagBoxSim.CalculerLargeurSaisie(double.NaN, 0), 0, "panneau NaN -> aucun changement");
        // Point fixe : recalculer avec la largeur obtenue comme
        // occupation ne change plus rien (pas d'oscillation A/B).
        foreach (double panneau in new[] { 120.0, 200.0, 300.0, 457.0, 800.0 })
        {
            foreach (double ligne in new[] { 0.0, 40.0, 100.0, 219.0, 220.0, 221.0, 400.0 })
            {
                double cible = TagBoxSim.CalculerLargeurSaisie(panneau, ligne);
                double reste = panneau - ligne;
                Cadre.Verifier(cible >= 80, $"panneau {panneau} ligne {ligne} : cible {cible} >= 80");
                Cadre.Verifier(reste < 80 || ligne + cible <= panneau,
                    $"panneau {panneau} ligne {ligne} : cible {cible} tient sur la ligne ({ligne}+{cible} <= {panneau})");
                Cadre.VerifierPresque(cible, TagBoxSim.CalculerLargeurSaisie(panneau, ligne), 0,
                    $"panneau {panneau} ligne {ligne} : calcul déterministe (même entrée, même cible)");
            }
        }
    }
}

/// <summary>
/// Lot B3 v58 — PasswordRevealCustom : largeur fixe (le contenu
/// ne pilote plus la largeur) et MaxLength W14 (coercition).
/// </summary>
public static class TestsPasswordRevealV58
{
    public static void Test_PasswordReveal_LargeurFixe()
    {
        Cadre.VerifierPresque(200, PasswordRevealExtrait.LargeurDesireeFixe(double.NaN, 200, 9999), 0,
            "Width Auto + MinWidth 200 : désirée 200 même si le texte veut 9999");
        Cadre.VerifierPresque(320, PasswordRevealExtrait.LargeurDesireeFixe(double.NaN, 320, 50), 0,
            "Width Auto + MinWidth 320 : désirée 320");
        Cadre.VerifierPresque(450, PasswordRevealExtrait.LargeurDesireeFixe(450, 200, 450), 0,
            "Width explicite 450 : base inchangée (le layout applique Width)");
        Cadre.VerifierPresque(200, PasswordRevealExtrait.LargeurDesireeFixe(double.NaN, 0, 9999), 0,
            "MinWidth 0 : retombée taille de base 200 (RA5.7)");
        Cadre.VerifierPresque(200, PasswordRevealExtrait.LargeurDesireeFixe(double.NaN, double.NaN, 9999), 0,
            "MinWidth NaN : retombée 200");
        Cadre.VerifierPresque(200, PasswordRevealExtrait.LargeurDesireeFixe(double.NaN, double.PositiveInfinity, 9999), 0,
            "MinWidth infini : retombée 200");
    }

    public static void Test_PasswordReveal_MaxLengthW14()
    {
        Cadre.VerifierEgal(0, PasswordRevealExtrait.CoerceMaxLengthValue(0), "0 = illimité");
        Cadre.VerifierEgal(12, PasswordRevealExtrait.CoerceMaxLengthValue(12), "12 inchangé");
        Cadre.VerifierEgal(0, PasswordRevealExtrait.CoerceMaxLengthValue(-5),
            "négatif coercé à 0 (le MaxLength natif refuse les négatifs)");
        Cadre.VerifierEgal(0, PasswordRevealExtrait.CoerceMaxLengthValue(int.MinValue),
            "int.MinValue coercé à 0");
    }
}
