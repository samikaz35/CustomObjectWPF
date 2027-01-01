using StressTest.Services;

namespace StressConsole.Tests;

/// <summary>
/// Tests de la logique pure « À regarder » (ARegarder + ZonesTouchees,
/// liés dans StressConsole.csproj) : historique tolérant, grammaire
/// des zones, union dédoublonnée avec raisons, fusion des verdicts,
/// verdict essentiels. Aucun WPF, aucune assertion de scénario.
/// </summary>
public static class TestsARegarder
{
    private static ARegarder.InfoScenario Info(
        string id, string groupe = "Sécurité", string controle = "ComboBoxCustom",
        bool dangereux = false, long seuil = 2000) =>
        new(id, groupe, controle, dangereux, seuil);

    private static HashSet<string> Ids(params string[] ids) => new(ids);

    public static void Test_ARegarder_HistoriqueAbsentEtVide()
    {
        var absent = ARegarder.ParserHistorique(Array.Empty<string>(), Ids("SEC-01"));
        Cadre.VerifierEgal(0, absent.Entrees.Count, "historique absent = vide");
        Cadre.VerifierEgal(0, absent.LignesIgnorees, "historique absent : rien ignoré");
        var vide = ARegarder.ParserHistorique(
            new[] { "", "   ", "# commentaire", "# push=264 date=x mode=partiel registre=440" },
            Ids("SEC-01"));
        Cadre.VerifierEgal(0, vide.Entrees.Count, "historique vide/commentaires = vide");
        Cadre.Verifier(vide.EnTete.Contains("push=264"), "en-tête push capturée");
    }

    public static void Test_ARegarder_HistoriqueCorrompuTolere()
    {
        var parse = ARegarder.ParserHistorique(new[]
        {
            "SEC-01\tLent\t3000\t264\t2026-12-13",
            "ligne sans tabulations",
            "SEC-02\tStatutInventé\t10\t264\t2026-12-13",
            "ZZZ-99\tCrash\t10\t264\t2026-12-13",
            "SEC-03\tOK\tdurée-illisible\t264\t2026-12-13",
            "SEC-01\tOK\t100\t265\t2026-12-14",
            "\tOK\t10\t264\t2026-12-13",
        }, Ids("SEC-01", "SEC-02", "SEC-03"));
        Cadre.VerifierEgal(1, parse.Entrees.Count, "une seule entrée survit");
        Cadre.VerifierEgal(ARegarder.Verdict.OK, parse.Entrees["SEC-01"].Statut,
            "doublon : le dernier gagne");
        Cadre.VerifierEgal(1, parse.Doublons, "doublon compté");
        Cadre.VerifierEgal(1, parse.IdsInconnus, "ID inconnu compté");
        Cadre.VerifierEgal(1, parse.StatutsInconnus, "statut inconnu compté");
        Cadre.Verifier(parse.LignesIgnorees >= 3, "lignes corrompues comptées");
    }

    public static void Test_ARegarder_FamilleValNeCapturePasValstate()
    {
        var (zones, invalides) = ARegarder.ParserZones(
            new[] { "famille:VAL", "famille:valstate", "nimporte-quoi", "famille:" });
        Cadre.VerifierEgal(2, zones.Count, "deux zones valides");
        Cadre.VerifierEgal(2, invalides.Count, "deux déclarations invalides comptées");
        Cadre.Verifier(ARegarder.Correspond(zones[0], Info("VAL-57")), "VAL-57 dans famille:VAL");
        Cadre.Verifier(!ARegarder.Correspond(zones[0], Info("VALSTATE-03")),
            "VALSTATE-03 hors famille:VAL (préfixe exact)");
        Cadre.Verifier(ARegarder.Correspond(zones[1], Info("VALSTATE-03")),
            "famille insensible à la casse");
    }

    public static void Test_ARegarder_ControleTokensEtTous()
    {
        var (zones, _) = ARegarder.ParserZones(new[] { "controle:ComboBoxCustom" });
        Cadre.Verifier(ARegarder.Correspond(zones[0],
            Info("SEC-01", controle: "TextBoxCustom, ComboBoxCustom")), "token virgule exact");
        Cadre.Verifier(ARegarder.Correspond(zones[0],
            Info("SEC-02", controle: "comboboxcustom")), "token insensible à la casse");
        Cadre.Verifier(!ARegarder.Correspond(zones[0],
            Info("SEC-03", controle: "ComboBoxCustomExtra")), "pas de match partiel");
        Cadre.Verifier(ARegarder.Correspond(zones[0],
            Info("SEC-04", controle: "Tous (31 types)")), "« Tous (…) » matche tout contrôle");
        Cadre.Verifier(ARegarder.Correspond(zones[0],
            Info("SEC-05", controle: "Tous (31 types) + ThemeManager")), "« Tous » en multi-token");
    }

    public static void Test_ARegarder_GroupeEtId()
    {
        var (zones, _) = ARegarder.ParserZones(
            new[] { "groupe:Accessibilité", "id:VAL-57" });
        Cadre.Verifier(ARegarder.Correspond(zones[0],
            Info("UIA-01", groupe: "Accessibilité")), "groupe exact");
        Cadre.Verifier(!ARegarder.Correspond(zones[0],
            Info("UIA-02", groupe: "Accessibilite")), "groupe : accents exigés");
        Cadre.Verifier(ARegarder.Correspond(zones[1], Info("VAL-57")), "id exact");
        Cadre.Verifier(!ARegarder.Correspond(zones[1], Info("VAL-58")), "id voisin exclu");
    }

    public static void Test_ARegarder_UnionDedupRaisonsOrdreRegistre()
    {
        var registre = new[] { Info("SEC-39"), Info("VAL-57"), Info("UIA-13"), Info("TXT-01") };
        var historique = new Dictionary<string, ARegarder.EntreeHistorique>
        {
            ["SEC-39"] = new("SEC-39", ARegarder.Verdict.Lent, 9000, 264, "2026-12-13"),
            ["VAL-57"] = new("VAL-57", ARegarder.Verdict.Lent, 5000, 264, "2026-12-13"),
            ["TXT-01"] = new("TXT-01", ARegarder.Verdict.OK, 1900, 264, "2026-12-13"),
            ["UIA-13"] = new("UIA-13", ARegarder.Verdict.OK, 100, 264, "2026-12-13"),
        };
        var (zones, _) = ARegarder.ParserZones(
            new[] { "famille:SEC", "id:SEC-39", "id:VAL-57" });
        var entrees = ARegarder.Composer(registre, historique, zones);
        Cadre.VerifierEgal("SEC-39,VAL-57,TXT-01",
            string.Join(",", entrees.Select(e => e.Info.Id)),
            "union dédoublonnée, ordre du registre, UIA-13 OK sans signe exclu");
        Cadre.Verifier(entrees[0].PasOk && entrees[0].Zone, "SEC-39 pas-OK + zone");
        Cadre.VerifierEgal(3, entrees[0].Raisons.Count,
            "SEC-39 : pas-OK + famille + id, raisons dédoublonnées");
        Cadre.Verifier(entrees[1].Raisons.Any(r => r.Contains("Lent OK documenté")),
            "VAL-57 Lent OK gardé, raison affichée");
        Cadre.Verifier(entrees[2].Signe && !entrees[2].PasOk,
            "TXT-01 OK à 95 % du plafond = signe");
        string enTete = ARegarder.LigneEnTete(entrees, 440);
        Cadre.Verifier(enTete.StartsWith("À regarder : 3/440 (pas-OK : 2 ["),
            "en-tête explicite : " + enTete);
    }

    public static void Test_ARegarder_FusionIgnoreNecrasePas()
    {
        var ancien = new Dictionary<string, ARegarder.EntreeHistorique>
        {
            ["SEC-01"] = new("SEC-01", ARegarder.Verdict.Crash, 10, 263, "2026-12-12"),
            ["SEC-02"] = new("SEC-02", ARegarder.Verdict.OK, 10, 263, "2026-12-12"),
        };
        var fusion = ARegarder.Fusionner(ancien, new[]
        {
            new ARegarder.EntreeHistorique("SEC-01", ARegarder.Verdict.Ignore, 0, 264, "2026-12-13"),
            new ARegarder.EntreeHistorique("SEC-03", ARegarder.Verdict.Lent, 5, 264, "2026-12-13"),
            new ARegarder.EntreeHistorique("SEC-04", ARegarder.Verdict.NonExecute, 0, 264, "2026-12-13"),
        });
        Cadre.VerifierEgal(ARegarder.Verdict.Crash, fusion["SEC-01"].Statut,
            "Ignore n'écrase jamais un verdict jugé");
        Cadre.VerifierEgal(ARegarder.Verdict.OK, fusion["SEC-02"].Statut,
            "non-exécuté : ancien verdict conservé");
        Cadre.VerifierEgal(ARegarder.Verdict.Lent, fusion["SEC-03"].Statut,
            "jugé exécuté : mis à jour");
        Cadre.Verifier(!fusion.ContainsKey("SEC-04"), "NonExecute non stocké");
    }

    public static void Test_ARegarder_VerdictEssentielsOk()
    {
        var v = ARegarder.JugerEssentiels(new[]
        {
            (Info("SEC-01"), ARegarder.Verdict.OK),
            (Info("UIA-13"), ARegarder.Verdict.OK),
        });
        Cadre.VerifierEgal(ARegarder.EtatEssentiels.Ok, v.Etat, "tous OK = essentiels OK");
        Cadre.Verifier(v.Message.Contains("Essentiels OK (2/2) → lancer le run complet"),
            "libellé OK : " + v.Message);
        Cadre.Verifier(v.Message.Contains("ne ferme aucun item positionnel"),
            "partiel positionnel nommé");
    }

    public static void Test_ARegarder_VerdictEssentielsLentPasPret()
    {
        var v = ARegarder.JugerEssentiels(new[]
        {
            (Info("SEC-01"), ARegarder.Verdict.OK),
            (Info("VAL-57"), ARegarder.Verdict.Lent),
        });
        Cadre.VerifierEgal(ARegarder.EtatEssentiels.PasPret, v.Etat, "Lent = pas prêt");
        Cadre.Verifier(v.Message.Contains("VAL-57 (Lent)"), "échec listé : " + v.Message);
    }

    public static void Test_ARegarder_VerdictEssentielsIncompletDangereux()
    {
        var v = ARegarder.JugerEssentiels(new[]
        {
            (Info("SEC-01"), ARegarder.Verdict.OK),
            (Info("SEC-39", dangereux: true), ARegarder.Verdict.Ignore),
        });
        Cadre.VerifierEgal(ARegarder.EtatEssentiels.Incomplet, v.Etat,
            "dangereux ignoré = incomplet, jamais OK");
        Cadre.Verifier(v.Message.Contains("dangereux non inclus : SEC-39"),
            "dangereux nommé : " + v.Message);
        var vide = ARegarder.JugerEssentiels(
            Array.Empty<(ARegarder.InfoScenario, ARegarder.Verdict)>());
        Cadre.VerifierEgal(ARegarder.EtatEssentiels.Incomplet, vide.Etat,
            "liste vide = incomplet, jamais OK");
    }

    public static void Test_ARegarder_ZonesDuLotEtPeremption()
    {
        var (zones, invalides) = ARegarder.ParserZones(ZonesTouchees.Declarations);
        Cadre.VerifierEgal(0, invalides.Count, "déclarations du lot toutes valides");
        Cadre.VerifierEgal(74, zones.Count, "74 déclarations 2027-01-01 v0.2.11 méga audit (SEC-41..65) sur 49 déclarations 2026-12-30 v0.2.10 (VIE-19 + VIE-20) sur 47 déclarations 2026-12-29 v0.2.9 (DSG-02 + VIE-18) sur 45 déclarations 2026-12-23 v0.2.8 equipes A+B (ANIM-01..78 + id:ANIM-72..78 nouveaux v0.2.8, sur la base v0.2.7 ANIM-01..71 + id:ANIM-55..71 + VALSTATE + TPL-04/PERF-12/THM-01 + pas-OK PERF-09/MAX-09/DAT-05/STY-02 + journal local SEC-39/UIA-19/DLY-06/SEC-25/VAL-08/VALSTATE-03/VIE-15/L5F-04/PERF-02 + connus MAX-04/VAL-57/STY-15)");
        Cadre.Verifier(!ZonesTouchees.EstPerimee(ZonesTouchees.PushVise),
            "push visé = push courant : pas périmé");
        Cadre.Verifier(ZonesTouchees.EstPerimee(ZonesTouchees.PushVise + 1),
            "push courant différent : périmé");
    }

    public static void Test_ARegarder_SerialisationAllerRetour()
    {
        var entrees = new Dictionary<string, ARegarder.EntreeHistorique>
        {
            ["SEC-01"] = new("SEC-01", ARegarder.Verdict.Lent, 3000, 264, "2026-12-13T16:21:00"),
        };
        string texte = ARegarder.SerialiserHistorique(
            entrees, new[] { "SEC-01" }, 264, "2026-12-13T19:37:00", "partiel", 440);
        Cadre.Verifier(texte.Contains("# push=264"), "en-tête push");
        Cadre.Verifier(texte.Contains("mode=partiel"), "en-tête mode");
        var relu = ARegarder.ParserHistorique(
            texte.Split('\n'), Ids("SEC-01"));
        Cadre.VerifierEgal(ARegarder.Verdict.Lent, relu.Entrees["SEC-01"].Statut,
            "aller-retour statut");
        Cadre.VerifierEgal(3000L, relu.Entrees["SEC-01"].DureeMs, "aller-retour durée");
    }
}
