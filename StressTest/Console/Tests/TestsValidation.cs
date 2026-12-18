using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// ValidationState v61 : logique pure de ValidationHelper
/// (Common.cs), extraite verbatim dans Validation.g.cs.
/// État effectif à deux sources (verdict de l'app + règles
/// internes existantes), bornes de lignes, plafonds de texte
/// hostile, glyphe et hauteur réservée. Le rendu WPF (rangée
/// réservée, bordures, UIA) est prouvé par la famille
/// VALSTATE du harnais Windows.
/// </summary>
public static class TestsValidation
{
    public static void Test_Validation_EteintSansSource()
    {
        var (effectif, affiche, uia, espace) = ValidationExtrait.Calculer(null, null, false, false, null, true);
        Cadre.Verifier(effectif == null, $"sans source : effectif {effectif}, attendu null (éteint)");
        Cadre.Verifier(affiche == null && uia == null, "sans source : aucun message attendu");
        Cadre.Verifier(!espace, "sans source : aucun espace réservé attendu");

        // Un message seul, sans état : toujours éteint (null = éteint).
        var r = ValidationExtrait.Calculer(null, "Message sans état", false, false, null, true);
        Cadre.Verifier(r.Effectif == null && !r.EspaceArme && r.MessageAffiche == null,
            $"message seul : effectif {r.Effectif}, espace {r.EspaceArme}, attendu éteint sans espace");
    }

    public static void Test_Validation_EtatAppArmeImmediatement()
    {
        var normal = ValidationExtrait.Calculer(ValidationState.Normal, null, false, false, null, true);
        Cadre.Verifier(normal.Effectif == ValidationState.Normal && normal.EspaceArme,
            "Normal posé : espace alloué immédiatement attendu");
        Cadre.Verifier(normal.MessageAffiche == null && normal.MessageUia == null,
            "Normal sans message : aucun message attendu (rangée vide gardée)");

        var erreur = ValidationExtrait.Calculer(ValidationState.Error, "Requis", false, false, null, true);
        Cadre.Verifier(erreur.Effectif == ValidationState.Error && erreur.MessageAffiche == "Requis" && erreur.MessageUia == "Requis",
            "Error app : message affiché et UIA attendus");

        var succes = ValidationExtrait.Calculer(ValidationState.Success, null, false, false, null, true);
        Cadre.Verifier(succes.Effectif == ValidationState.Success && succes.MessageAffiche == null,
            "Success sans message : bordure seule attendue");

        // En Normal, aucun message par défaut (rapport
        // Samuel v0.1.87) : la réserve reste armée, le texte
        // est masqué. L'opt-in ShowNormalValidationMessage
        // (afficherMessageNormal) l'affiche, mais le HelpText
        // reste réservé Error/Success (VALSTATE-05).
        var normalMsg = ValidationExtrait.Calculer(ValidationState.Normal, "Visible", false, false, null, true);
        Cadre.Verifier(normalMsg.MessageAffiche == null && normalMsg.MessageUia == null && normalMsg.EspaceArme,
            "Normal + message app, défaut : aucun affichage, réserve armée attendus");
        var normalOptIn = ValidationExtrait.Calculer(ValidationState.Normal, "Visible", false, false, null, true,
            afficherMessageNormal: true);
        Cadre.Verifier(normalOptIn.MessageAffiche == "Visible" && normalOptIn.MessageUia == null,
            "Normal + opt-in : message affiché attendu, UIA vide attendu");

        // Un Normal venu de la seule règle interne n'affiche
        // pas un message d'app périmé (état app null).
        var normalInterne = ValidationExtrait.Calculer(null, "Périmé", true, false, null, true);
        Cadre.Verifier(normalInterne.Effectif == ValidationState.Normal && normalInterne.MessageAffiche == null,
            "Normal interne seul + message app : aucun affichage attendu");
    }

    public static void Test_Validation_RegleInterne()
    {
        // Règle interne active, valide : Normal armé, aucun Succès produit.
        var valide = ValidationExtrait.Calculer(null, null, true, false, null, true);
        Cadre.Verifier(valide.Effectif == ValidationState.Normal && valide.EspaceArme,
            $"règle interne valide : effectif {valide.Effectif}, attendu Normal armé (jamais Success interne)");

        // Règle interne invalide : Error + message interne.
        var invalide = ValidationExtrait.Calculer(null, null, true, true, "Format invalide", true);
        Cadre.Verifier(invalide.Effectif == ValidationState.Error && invalide.MessageAffiche == "Format invalide",
            "règle interne invalide : Error + message interne attendus");

        // Error interne gagne sur Success de l'app ; le message de l'app reste affiché.
        var conflit = ValidationExtrait.Calculer(ValidationState.Success, "Bravo", true, true, "Format invalide", true);
        Cadre.Verifier(conflit.Effectif == ValidationState.Error,
            $"conflit Success/masque : effectif {conflit.Effectif}, attendu Error (interne gagne)");
        Cadre.Verifier(conflit.MessageAffiche == "Bravo", "conflit : le message de l'app doit rester affiché");

        // Message de l'app prioritaire sur le message interne en Error.
        var priorite = ValidationExtrait.Calculer(ValidationState.Error, "Message app", true, true, "Format invalide", true);
        Cadre.Verifier(priorite.MessageAffiche == "Message app" && priorite.MessageUia == "Message app",
            "Error : message de l'app prioritaire attendu");
    }

    public static void Test_Validation_MessageInterneMasque()
    {
        // ShowErrorMessage=False (afficherMessageInterne=false) :
        // bordure Error, pas de réserve, mais HelpText servi.
        var masque = ValidationExtrait.Calculer(null, null, true, true, "Format invalide", false);
        Cadre.Verifier(masque.Effectif == ValidationState.Error, "message masqué : effectif Error attendu (bordure)");
        Cadre.Verifier(!masque.EspaceArme && masque.MessageAffiche == null,
            "message masqué : aucun espace, aucun affichage attendus");
        Cadre.Verifier(masque.MessageUia == "Format invalide",
            "message masqué : HelpText historique toujours servi attendu");

        // Un état d'app réarme l'affichage de son message.
        var rearme = ValidationExtrait.Calculer(ValidationState.Error, "Message app", true, true, "Format invalide", false);
        Cadre.Verifier(rearme.EspaceArme && rearme.MessageAffiche == "Message app",
            "état d'app + message interne masqué : espace et message app attendus");
    }

    public static void Test_Validation_BornerLignes()
    {
        Cadre.VerifierEgal(1, ValidationExtrait.BornerLignes(0), "0 -> 1");
        Cadre.VerifierEgal(1, ValidationExtrait.BornerLignes(1), "1 -> 1");
        Cadre.VerifierEgal(3, ValidationExtrait.BornerLignes(3), "3 -> 3");
        Cadre.VerifierEgal(5, ValidationExtrait.BornerLignes(5), "5 -> 5");
        Cadre.VerifierEgal(5, ValidationExtrait.BornerLignes(99), "99 -> 5");
        Cadre.VerifierEgal(1, ValidationExtrait.BornerLignes(-1), "-1 -> 1");
        Cadre.VerifierEgal(1, ValidationExtrait.BornerLignes(int.MinValue), "int.MinValue -> 1");
        Cadre.VerifierEgal(5, ValidationExtrait.BornerLignes(int.MaxValue), "int.MaxValue -> 5");
    }

    public static void Test_Validation_PlafondsTexte()
    {
        Cadre.VerifierEgal("court", ValidationExtrait.TexteAfficheValidation("court"), "texte court inchangé");
        string exactement = new string('a', 1000);
        Cadre.VerifierEgal(exactement, ValidationExtrait.TexteAfficheValidation(exactement), "1 000 caractères : inchangé");
        string trop = ValidationExtrait.TexteAfficheValidation(new string('a', 1001));
        Cadre.Verifier(trop.Length == 1001 && trop.EndsWith("…", StringComparison.Ordinal),
            $"1 001 caractères : affiché {trop.Length} avec « … » attendu");

        string geant = ValidationExtrait.TexteAfficheValidation(new string('a', 100000));
        Cadre.Verifier(geant.Length == 1001, $"100 000 caractères : affiché {geant.Length}, attendu 1 001");

        // Paire de substitution à la frontière : jamais coupée en deux.
        string paire = new string('a', 999) + "\U0001F600" + new string('b', 50);
        string borne = ValidationExtrait.TexteAfficheValidation(paire);
        Cadre.Verifier(borne.Length == 1000 && borne.EndsWith("…", StringComparison.Ordinal),
            $"paire à la frontière : longueur {borne.Length}, attendu 999 + « … » (paire non coupée)");

        string uia = ValidationExtrait.TexteUiaValidation(new string('a', 100000));
        Cadre.Verifier(uia.Length == 4001, $"HelpText géant : {uia.Length}, attendu 4 001");
        Cadre.VerifierEgal("court", ValidationExtrait.TexteUiaValidation("court"), "HelpText court inchangé");
    }

    public static void Test_Validation_Glyphe()
    {
        Cadre.VerifierEgal("⚠", ValidationExtrait.GlypheValidation(ValidationState.Error, true), "Error + icône");
        Cadre.VerifierEgal("✓", ValidationExtrait.GlypheValidation(ValidationState.Success, true), "Success + icône");
        Cadre.VerifierEgal(string.Empty, ValidationExtrait.GlypheValidation(ValidationState.Normal, true), "Normal : aucun glyphe");
        Cadre.VerifierEgal(string.Empty, ValidationExtrait.GlypheValidation(ValidationState.Error, false), "icône désactivée");
    }

    public static void Test_Validation_HauteurReserve()
    {
        Cadre.VerifierPresque(20, ValidationExtrait.HauteurReservePure(20, 1), 0.001, "1 ligne de 20");
        Cadre.VerifierPresque(60, ValidationExtrait.HauteurReservePure(20, 3), 0.001, "3 lignes de 20");
        Cadre.VerifierPresque(100, ValidationExtrait.HauteurReservePure(20, 99), 0.001, "lignes bornées à 5");
        // Arrondi au supérieur : la réserve couvre toujours le texte.
        Cadre.VerifierPresque(21, ValidationExtrait.HauteurReservePure(20.2, 1), 0.001, "20.2 -> 21 (plafond entier)");
        Cadre.VerifierPresque(41, ValidationExtrait.HauteurReservePure(20.2, 2), 0.001, "2 × 20.2 -> 41");
        // Hauteurs hostiles : repli 16 px par ligne.
        Cadre.VerifierPresque(16, ValidationExtrait.HauteurReservePure(double.NaN, 1), 0.001, "NaN -> repli 16");
        Cadre.VerifierPresque(32, ValidationExtrait.HauteurReservePure(double.PositiveInfinity, 2), 0.001, "infini -> repli 16/ligne");
        Cadre.VerifierPresque(16, ValidationExtrait.HauteurReservePure(-5, 1), 0.001, "négatif -> repli 16");
        Cadre.VerifierPresque(16, ValidationExtrait.HauteurReservePure(0, 1), 0.001, "zéro -> repli 16");
    }

    public static void Test_Validation_MatriceEtats()
    {
        // Matrice complète app × interne : invariants du contrat.
        ValidationState?[] apps = { null, ValidationState.Normal, ValidationState.Error, ValidationState.Success };
        foreach (ValidationState? app in apps)
        foreach (bool active in new[] { false, true })
        foreach (bool invalide in new[] { false, true })
        {
            if (!active && invalide) continue; // invalide sans règle active : impossible
            var r = ValidationExtrait.Calculer(app, "M", active, invalide, "Interne", true);
            string cas = $"app={app}, active={active}, invalide={invalide}";
            if (app == null && !active)
            {
                Cadre.Verifier(r.Effectif == null && !r.EspaceArme, cas + " : éteint attendu");
                continue;
            }
            Cadre.Verifier(r.Effectif != null && r.EspaceArme, cas + " : armé attendu");
            if (invalide || app == ValidationState.Error)
                Cadre.Verifier(r.Effectif == ValidationState.Error, cas + " : Error attendu");
            else if (app == ValidationState.Success)
                Cadre.Verifier(r.Effectif == ValidationState.Success, cas + " : Success attendu");
            else
                Cadre.Verifier(r.Effectif == ValidationState.Normal, cas + " : Normal attendu (aucun Success interne)");
            if (r.Effectif == ValidationState.Normal)
                Cadre.Verifier(r.MessageAffiche == null,
                    cas + " : Normal sans message par défaut (opt-in requis)");
            if (r.Effectif == ValidationState.Normal)
                Cadre.Verifier(r.MessageUia == null, cas + " : Normal sans HelpText attendu");
        }
    }
}
