using StressTest.Services;

namespace StressTest.Models.Scenarios;

// =====================================================================
// CAL-01 — Filet de l'étalonnage machine (demande de Samuel,
// 2026-12-06).
//
// L'étalonnage lui-même vit au démarrage de l'application
// (EtalonnageMachine.MesurerAsync, une fois par session) :
// charges fixes (layout WPF sur contrôles librairie,
// allocations, collections), médiane de 3 répétitions,
// facteur = mesure / référence (machine de Samuel en
// forme, ère round 4) borné [0,5 ; 4,0]. Les seuils Lent
// et les timeouts de coût de la session sont échelonnés
// par ce facteur ; les gels se concluent sur l'absence de
// progression (heartbeat des étapes), pas sur le seul
// temps mural. CAL-01 prouve le calcul et l'application
// des seuils — il ne re-mesure pas.
// =====================================================================
public sealed class Cal01Etalonnage : ScenarioBase
{
    public override string Id => "CAL-01";
    public override string Groupe => "Harnais";
    public override string Titre => "Étalonnage machine : facteur borné, seuils échelonnés, journal complet";
    public override string Controle => "Harnais (EtalonnageMachine, ScenarioRunner)";
    public override string Description =>
        "Prouve le mécanisme d'étalonnage : facteur borné [0,5 ; 4,0] depuis la mesure de démarrage, " +
        "seuil Lent effectif = seuil de base × facteur (un témoin à coût mesuré change de verdict selon le facteur), " +
        "fenêtre sans progression échelonnée pour les gels, et journal d'étalonnage complet (bruts par charge). " +
        "La mesure vit au démarrage de l'app : les relances individuelles utilisent le facteur de session.";

    public override Task ExecuterAsync(ContexteScenario ctx)
    {
        ctx.Etape("Facteur borné");
        // Bornes : machine infiniment rapide -> 0,5 ; machine
        // infiniment lente -> 4,0 ; mesure = référence -> 1,0.
        ctx.VerifierEgal(0.5, EtalonnageMachine.FacteurDepuisMesure(1, EtalonnageMachine.ReferenceTotaleMs), "Facteur plancher");
        ctx.VerifierEgal(4.0, EtalonnageMachine.FacteurDepuisMesure(long.MaxValue / 4, EtalonnageMachine.ReferenceTotaleMs), "Facteur plafond");
        ctx.VerifierEgal(1.0, EtalonnageMachine.FacteurDepuisMesure(EtalonnageMachine.ReferenceTotaleMs, EtalonnageMachine.ReferenceTotaleMs), "Facteur à la référence");
        ctx.VerifierEgal(2.0, EtalonnageMachine.FacteurDepuisMesure(EtalonnageMachine.ReferenceTotaleMs * 2, EtalonnageMachine.ReferenceTotaleMs), "Facteur double");
        ctx.VerifierEgal(1.0, EtalonnageMachine.FacteurDepuisMesure(0, EtalonnageMachine.ReferenceTotaleMs), "Mesure nulle -> 1,0");

        ctx.Etape("Seuils échelonnés");
        // Témoin à coût dominant mesuré (patron HORM-09 :
        // 85 754 ms machine en forme, seuil base 300 000 ;
        // machine lente ×3,2 -> ~274 000 ms, toujours sous
        // le seuil échelonné 960 000, mais un coût ×4,5
        // (386 000 ms) serait Lent à facteur 1,0 et OK à
        // facteur 3,2 — c'est exactement le faux Lent que
        // l'étalonnage retire).
        ctx.VerifierEgal(300000L, EtalonnageMachine.SeuilEffectif(300000, 1.0), "Seuil effectif facteur 1");
        ctx.VerifierEgal(960000L, EtalonnageMachine.SeuilEffectif(300000, 3.2), "Seuil effectif facteur 3,2");
        ctx.Verifier(EtalonnageMachine.EstLent(386000, 300000, 1.0), "386 s à facteur 1,0 : Lent attendu");
        ctx.Verifier(!EtalonnageMachine.EstLent(386000, 300000, 3.2), "386 s à facteur 3,2 : pas Lent (machine lente)");
        ctx.Verifier(EtalonnageMachine.EstLent(970000, 300000, 3.2), "970 s à facteur 3,2 : Lent (vrai dépassement)");

        ctx.Etape("Fenêtre sans progression");
        ctx.VerifierEgal(45000L, EtalonnageMachine.FenetreSansProgressionMs(0.5), "Fenêtre plancher 45 s");
        ctx.VerifierEgal(144000L, EtalonnageMachine.FenetreSansProgressionMs(3.2), "Fenêtre échelonnée 3,2");

        ctx.Etape("État de session");
        double facteur = EtalonnageMachine.Facteur;
        ctx.Verifier(facteur >= EtalonnageMachine.FacteurMin && facteur <= EtalonnageMachine.FacteurMax,
            $"Facteur de session {facteur:0.00} hors bornes [{EtalonnageMachine.FacteurMin} ; {EtalonnageMachine.FacteurMax}]");
        if (EtalonnageMachine.MesureFaite)
        {
            var (layout, allocations, collections) = EtalonnageMachine.MesuresBrutes;
            ctx.Journal($"Mesures de session : layout {layout} ms, allocations {allocations} ms, collections {collections} ms — facteur {facteur:0.00}×.");
            ctx.Verifier(layout > 0 && allocations > 0 && collections > 0,
                "Mesures brutes nulles malgré MesureFaite");
        }
        else
        {
            ctx.Journal("Étalonnage de session absent (échec au démarrage) : facteur 1,00× par défaut, journalisé au démarrage.");
            ctx.VerifierEgal(1.0, facteur, "Facteur par défaut sans mesure");
        }
        ctx.Journal($"CAL-01 : facteur borné prouvé, seuils échelonnés appliqués, fenêtre gel échelonnée ; facteur de session {facteur:0.00}×.");
        return Task.CompletedTask;
    }
}
