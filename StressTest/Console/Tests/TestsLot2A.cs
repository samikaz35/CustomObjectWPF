using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Lot 2A v59 : StringTable partagée (tables fusionnées
/// RichTextBox/ColorPicker/FilePicker, replis) et BornesSecurite
/// (gardes pures des surfaces durcies). Les extractions sont
/// verbatim depuis Common.cs (voir extraire.py, section 12).
/// </summary>
public static class TestsLot2A
{
    // -----------------------------------------------------------------
    // StringTable : résolution et replis
    // -----------------------------------------------------------------

    public static void Test_StringTable_LanguesEtRepliAnglais()
    {
        Cadre.VerifierEgal("Aucune couleur",
            StringTableExtrait.Get("ColorPicker_NoColor", "No color", "fr-FR", null),
            "fr-FR : texte français");
        Cadre.VerifierEgal("Keine Farbe",
            StringTableExtrait.Get("ColorPicker_NoColor", "No color", "de-DE", null),
            "de-DE : texte allemand");
        Cadre.VerifierEgal("Sin color",
            StringTableExtrait.Get("ColorPicker_NoColor", "No color", "es-ES", null),
            "es-ES : texte espagnol");
        Cadre.VerifierEgal("No color",
            StringTableExtrait.Get("ColorPicker_NoColor", "No color", "en-US", null),
            "en-US : texte anglais de la table");
        // Hors des 4 langues : repli anglais d'office (Samuel,
        // 2026-12-01) — la table anglaise, pas le repli du site
        // d'appel quand la clé existe.
        Cadre.VerifierEgal("No color",
            StringTableExtrait.Get("ColorPicker_NoColor", "REPLI-SITE", "it-IT", null),
            "it-IT : table anglaise (pas le repli du site d'appel)");
        // UiLanguage vide : la Language héritée décide.
        Cadre.VerifierEgal("Parcourir…",
            StringTableExtrait.Get("FilePicker_Button_Browse", "Browse…", "", "fr-CA"),
            "UiLanguage vide, héritée fr-CA : français");
        // UiLanguage posée gagne sur l'héritée.
        Cadre.VerifierEgal("Durchsuchen…",
            StringTableExtrait.Get("FilePicker_Button_Browse", "Browse…", "de", "fr-CA"),
            "UiLanguage de sur héritée fr : allemand");
        // Rien de posé : anglais.
        Cadre.VerifierEgal("Browse…",
            StringTableExtrait.Get("FilePicker_Button_Browse", "Browse…", null, null),
            "Aucune langue : anglais");
    }

    public static void Test_StringTable_CleAbsenteRepliSiteAppel()
    {
        // Clé absente de la table choisie : le repli anglais du
        // site d'appel gagne — la table anglaise n'est PAS
        // consultée en second (sémantique d'avant la fusion).
        Cadre.VerifierEgal("REPLI",
            StringTableExtrait.Resolve("fr", "Cle_Inexistante", "REPLI"),
            "Clé absente (fr) : repli du site d'appel");
        Cadre.VerifierEgal("REPLI",
            StringTableExtrait.Resolve("en", "Cle_Inexistante", "REPLI"),
            "Clé absente (en) : repli du site d'appel");
        Cadre.VerifierEgal("REPLI",
            StringTableExtrait.Resolve("xx", "Cle_Inexistante", "REPLI"),
            "Table inconnue + clé absente : repli du site d'appel");
        // Table inconnue, clé présente : table anglaise.
        Cadre.VerifierEgal("Bold",
            StringTableExtrait.Resolve("xx", "RichTextBox_Toolbar_Bold", "REPLI"),
            "Table inconnue : anglais");
        Cadre.VerifierEgal("Gras",
            StringTableExtrait.Resolve("fr", "RichTextBox_Toolbar_Bold", "REPLI"),
            "Table fr : Gras");
    }

    public static void Test_StringTable_PariteDesTables()
    {
        // Les 4 tables fusionnées portent exactement les mêmes
        // clés (82 depuis la resynchronisation d'extraction du
        // 2027-01-01 (lot B audit sécurité : tables courantes) ;
        // 72 depuis la décision 19 (Badge_Dot, 2026-12-06) ; 71 depuis le balayage anomalies latentes
        // 2026-12-05 : +8 noms UIA NumericUpDown ±, curseurs RVB
        // et bouton ColorPicker, pastilles RangeSlider ; 63
        // depuis la mention aperçu tronqué D8 2026-12-05),
        // aucun texte vide.
        var fr = StringTableExtrait.Table("fr");
        var en = StringTableExtrait.Table("en");
        var de = StringTableExtrait.Table("de");
        var es = StringTableExtrait.Table("es");
        Cadre.VerifierEgal(82, fr.Count, "Table FR : 82 clés");
        Cadre.VerifierEgal(82, en.Count, "Table EN : 82 clés");
        Cadre.VerifierEgal(82, de.Count, "Table DE : 82 clés");
        Cadre.VerifierEgal(82, es.Count, "Table ES : 82 clés");
        foreach (string cle in fr.Keys)
        {
            Cadre.Verifier(en.ContainsKey(cle) && de.ContainsKey(cle) && es.ContainsKey(cle),
                $"Clé {cle} présente dans les 4 tables");
            Cadre.Verifier(fr[cle].Length > 0 && en[cle].Length > 0
                && de[cle].Length > 0 && es[cle].Length > 0,
                $"Clé {cle} : aucun texte vide");
        }
        // Échantillons caractère pour caractère (fusion v59 :
        // mêmes textes que les tables v58 des trois contrôles).
        Cadre.VerifierEgal("Police", fr["RichTextBox_Toolbar_Font"], "FR Font");
        Cadre.VerifierEgal("Schriftart", de["RichTextBox_Toolbar_Font"], "DE Font");
        Cadre.VerifierEgal("¡Copiado!", es["ColorPicker_Copied"], "ES Copied");
        Cadre.VerifierEgal("Ningún archivo seleccionado", es["FilePicker_Watermark_NoFile"], "ES Watermark");
        Cadre.VerifierEgal("{0} mots · {1} caractères", fr["RichTextBox_StatusBar"], "FR StatusBar");
    }

    // -----------------------------------------------------------------
    // BornesSecurite : gardes pures
    // -----------------------------------------------------------------

    public static void Test_Bornes_Pastilles()
    {
        Cadre.VerifierPresque(24.0, BornesExtrait.TaillePastille(24.0), 0, "Taille 24 inchangée");
        Cadre.VerifierPresque(8.0, BornesExtrait.TaillePastille(2.0), 0, "Taille trop petite -> 8");
        Cadre.VerifierPresque(8.0, BornesExtrait.TaillePastille(-5.0), 0, "Taille négative -> 8");
        Cadre.VerifierPresque(256.0, BornesExtrait.TaillePastille(10000.0), 0, "Taille énorme -> 256");
        Cadre.VerifierPresque(24.0, BornesExtrait.TaillePastille(double.NaN), 0, "NaN -> défaut 24");
        Cadre.VerifierPresque(24.0, BornesExtrait.TaillePastille(double.PositiveInfinity), 0,
            "+Infini -> défaut 24 (avant : Width=+Infini levait)");
        Cadre.VerifierPresque(24.0, BornesExtrait.TaillePastille(double.NegativeInfinity), 0, "-Infini -> défaut 24");
        Cadre.VerifierPresque(2.0, BornesExtrait.EspacementPastille(2.0), 0, "Espacement 2 inchangé");
        Cadre.VerifierPresque(0.0, BornesExtrait.EspacementPastille(-1.0), 0, "Espacement négatif -> 0");
        Cadre.VerifierPresque(64.0, BornesExtrait.EspacementPastille(500.0), 0, "Espacement énorme -> 64");
        Cadre.VerifierPresque(2.0, BornesExtrait.EspacementPastille(double.PositiveInfinity), 0, "+Infini -> défaut 2");
        Cadre.VerifierPresque(2.0, BornesExtrait.EspacementPastille(double.NaN), 0, "NaN -> défaut 2");
    }

    public static void Test_Bornes_Chemins()
    {
        Cadre.Verifier(BornesExtrait.CheminValide(null), "Chemin null valide (élément lui-même)");
        Cadre.Verifier(BornesExtrait.CheminValide(""), "Chemin vide valide");
        Cadre.Verifier(BornesExtrait.CheminValide("Id"), "Chemin simple valide");
        Cadre.Verifier(BornesExtrait.CheminValide("Genre.Nom"), "Chemin pointé valide");
        Cadre.Verifier(BornesExtrait.CheminValide("Extra[note]"), "Chemin indexeur valide");
        Cadre.Verifier(BornesExtrait.CheminValide(new string('a', 512)), "512 caractères : valide");
        Cadre.Verifier(!BornesExtrait.CheminValide(new string('a', 513)), "513 caractères : invalide");
        Cadre.Verifier(!BornesExtrait.CheminValide(new string('a', 100000)), "100 000 caractères : invalide");
        string segments32 = string.Join(".", Enumerable.Repeat("a", 32));
        string segments33 = string.Join(".", Enumerable.Repeat("a", 33));
        Cadre.Verifier(BornesExtrait.CheminValide(segments32), "32 segments : valide");
        Cadre.Verifier(!BornesExtrait.CheminValide(segments33), "33 segments : invalide");
        string segments1000 = string.Join(".", Enumerable.Repeat("a", 1000));
        Cadre.Verifier(!BornesExtrait.CheminValide(segments1000), "1000 segments : invalide");
    }

    public static void Test_Bornes_Formats()
    {
        Cadre.VerifierEgal("dd/MM/yyyy", BornesExtrait.FormatBorne("dd/MM/yyyy", "DEFAUT"), "Format légitime inchangé");
        Cadre.VerifierEgal("", BornesExtrait.FormatBorne("", "DEFAUT"), "Format vide inchangé (repli au site d'usage)");
        Cadre.VerifierEgal(null, BornesExtrait.FormatBorne(null, "DEFAUT"), "Format null inchangé");
        Cadre.VerifierEgal(new string('d', 256), BornesExtrait.FormatBorne(new string('d', 256), "DEFAUT"), "256 caractères : inchangé");
        Cadre.VerifierEgal("DEFAUT", BornesExtrait.FormatBorne(new string('d', 257), "DEFAUT"), "257 caractères : défaut");
        Cadre.VerifierEgal("DEFAUT", BornesExtrait.FormatBorne(new string('d', 1000000), "DEFAUT"), "Format d'1 Mo : défaut");
    }

    public static void Test_Bornes_CheminsReseau()
    {
        Cadre.Verifier(BornesExtrait.EstCheminReseau(@"\\serveur\partage\fichier.txt"), "UNC \\serveur : réseau");
        Cadre.Verifier(BornesExtrait.EstCheminReseau("//serveur/partage"), "//serveur : réseau");
        Cadre.Verifier(BornesExtrait.EstCheminReseau(@"\\?\UNC\serveur\partage"), @"\\?\UNC : réseau");
        Cadre.Verifier(BornesExtrait.EstCheminReseau(@"  \\serveur\partage"), "Espaces de tête tolérés");
        Cadre.Verifier(!BornesExtrait.EstCheminReseau(@"C:\Users\sam\Documents"), "Chemin local : pas réseau");
        Cadre.Verifier(!BornesExtrait.EstCheminReseau("Documents/rapport.txt"), "Chemin relatif : pas réseau");
        Cadre.Verifier(!BornesExtrait.EstCheminReseau(null), "Null : pas réseau");
        Cadre.Verifier(!BornesExtrait.EstCheminReseau(""), "Vide : pas réseau");
        Cadre.Verifier(!BornesExtrait.EstCheminReseau(@"\"), "Un seul antislash : pas réseau");
        // Audit profond 2026-12-05 : séparateurs mixtes = UNC aussi (Win32 normalise).
        Cadre.Verifier(BornesExtrait.EstCheminReseau(@"/\serveur\partage"), "UNC mixte slash-antislash : réseau");
        Cadre.Verifier(BornesExtrait.EstCheminReseau(@"\/serveur/partage"), "UNC mixte antislash-slash : réseau");
        Cadre.Verifier(!BornesExtrait.EstCheminReseau("/"), "Un seul slash : pas réseau");
    }

    public static void Test_Bornes_PileToastEtMarges()
    {
        Cadre.VerifierEgal(0, BornesExtrait.NombreAExpulser(3, 10), "3 toasts, plafond 10 : 0 expulsion");
        Cadre.VerifierEgal(0, BornesExtrait.NombreAExpulser(10, 10), "10 toasts : 0 expulsion");
        Cadre.VerifierEgal(1, BornesExtrait.NombreAExpulser(11, 10), "11 toasts : 1 expulsion (le plus ancien)");
        Cadre.VerifierEgal(90, BornesExtrait.NombreAExpulser(100, 10), "100 toasts : 90 expulsions");
        Cadre.VerifierEgal(0, BornesExtrait.NombreAExpulser(100, -1), "Plafond négatif : aucun plafond");
        Cadre.VerifierPresque(12.0, BornesExtrait.MargeFinie(12.0), 0, "Marge finie inchangée");
        // Audit profond 2026-12-05 : borne ±1 000 000 (1e308 + taille enfant = +Infini au layout).
        Cadre.VerifierPresque(1000000.0, BornesExtrait.MargeFinie(1e308), 0, "Marge extrême bornée à 1e6");
        Cadre.VerifierPresque(-1000000.0, BornesExtrait.MargeFinie(-1e308), 0, "Marge extrême négative bornée à -1e6");
        Cadre.VerifierPresque(-4.0, BornesExtrait.MargeFinie(-4.0), 0, "Marge négative légitime inchangée");
        Cadre.VerifierPresque(0.0, BornesExtrait.MargeFinie(double.NaN), 0, "NaN -> 0 (Thickness(NaN) levait)");
        Cadre.VerifierPresque(0.0, BornesExtrait.MargeFinie(double.PositiveInfinity), 0, "+Infini -> 0");
        Cadre.VerifierPresque(0.0, BornesExtrait.MargeFinie(double.NegativeInfinity), 0, "-Infini -> 0");
    }

    // Re-vérification cycle de vie/hostiles 2026-12-06 : les
    // coercitions de taille bornaient le bas mais pas le haut
    // (double.MaxValue + voisin = +Infini au layout, Measure
    // rejette). TailleLayout plafonne à 100 000, non fini ->
    // défaut du contrôle.
    public static void Test_Bornes_TailleLayout()
    {
        Cadre.VerifierPresque(100000.0, BornesExtrait.TailleLayoutMax, 0, "Plafond layout 100 000");
        Cadre.VerifierPresque(18.0, BornesExtrait.TailleLayout(18.0, 18.0), 0, "Taille légitime inchangée");
        Cadre.VerifierPresque(0.0, BornesExtrait.TailleLayout(0.0, 18.0), 0, "Zéro inchangé");
        Cadre.VerifierPresque(0.0, BornesExtrait.TailleLayout(-5.0, 18.0), 0, "Négatif -> 0");
        Cadre.VerifierPresque(100000.0, BornesExtrait.TailleLayout(1e308, 18.0), 0, "Extrême fini -> plafond");
        Cadre.VerifierPresque(100000.0, BornesExtrait.TailleLayout(double.MaxValue, 18.0), 0, "MaxValue -> plafond");
        Cadre.VerifierPresque(18.0, BornesExtrait.TailleLayout(double.NaN, 18.0), 0, "NaN -> défaut");
        Cadre.VerifierPresque(200.0, BornesExtrait.TailleLayout(double.PositiveInfinity, 200.0), 0, "+Infini -> défaut");
        Cadre.VerifierPresque(200.0, BornesExtrait.TailleLayout(double.NegativeInfinity, 200.0), 0, "-Infini -> défaut");
        // Somme de tailles plafonnées : reste finie (le défaut
        // d'origine : MaxValue + voisin = +Infini).
        double somme = BornesExtrait.TailleLayout(double.MaxValue, 0)
            + BornesExtrait.TailleLayout(double.MaxValue, 0);
        Cadre.Verifier(Compat.EstFini(somme), "Somme de deux tailles plafonnées finie");
        Cadre.VerifierEgal(10_000_000, BornesExtrait.MaxCaracteresCollage,
            "Plafond de collage plain = 10 M (miroir PastePolicy)");
    }

    private sealed class EgaliteExplosive
    {
        public override bool Equals(object? obj) => throw new InvalidOperationException("Equals hostile");
        public override int GetHashCode() => 0;
    }

    public static void Test_Bornes_EgalSurEtPurge()
    {
        Cadre.Verifier(BornesExtrait.EgalSur("a", "a"), "Égalité normale");
        Cadre.Verifier(!BornesExtrait.EgalSur("a", "b"), "Inégalité normale");
        Cadre.Verifier(BornesExtrait.EgalSur(null, null), "Null = null");
        Cadre.Verifier(!BornesExtrait.EgalSur(null, "a"), "Null != a");
        var hostile = new EgaliteExplosive();
        Cadre.Verifier(!BornesExtrait.EgalSur(hostile, "a"),
            "Equals qui lève : pas égal, pas de crash");
        Cadre.Verifier(!BornesExtrait.EgalSur("a", hostile),
            "Equals qui lève (sens inverse) : pas égal, pas de crash");

        var cache = new System.Collections.Concurrent.ConcurrentDictionary<string, int>();
        for (int i = 0; i < 10; i++) cache["k" + i] = i;
        BornesExtrait.PurgerSiPlein(cache, 1024);
        Cadre.VerifierEgal(10, cache.Count, "Sous le seuil : cache intact");
        BornesExtrait.PurgerSiPlein(cache, 10);
        Cadre.VerifierEgal(0, cache.Count, "Au seuil : cache purgé");
    }

    public static void Test_Popup_ConvergenceEtCorrection()
    {
        Cadre.Verifier(BornesExtrait.ConvergencePopup(0.0, 0.0), "Erreur nulle : convergé");
        Cadre.Verifier(BornesExtrait.ConvergencePopup(0.49, -0.49), "Sous 0,5 px : convergé");
        Cadre.Verifier(!BornesExtrait.ConvergencePopup(0.5, 0.0), "0,5 px pile : pas convergé");
        Cadre.Verifier(!BornesExtrait.ConvergencePopup(43.34, 0.0), "Résidu DPI-01 : pas convergé");
        Cadre.Verifier(!BornesExtrait.ConvergencePopup(double.NaN, 0.0), "NaN : pas convergé");
        Cadre.Verifier(!BornesExtrait.ConvergencePopup(0.0, double.PositiveInfinity), "Infini : pas convergé");

        Cadre.VerifierEgal(43.34, BornesExtrait.CorrectionPopupDip(43.34, 1.0), "Correction échelle 1");
        Cadre.VerifierEgal(21.67, BornesExtrait.CorrectionPopupDip(43.34, 2.0), "Correction échelle 2");
        Cadre.VerifierEgal(43.34, BornesExtrait.CorrectionPopupDip(43.34, 0.0), "Échelle 0 : repli 1");
        Cadre.VerifierEgal(43.34, BornesExtrait.CorrectionPopupDip(43.34, double.NaN), "Échelle NaN : repli 1");
        Cadre.VerifierEgal(0.0, BornesExtrait.CorrectionPopupDip(double.NaN, 1.0), "Erreur NaN : aucune écriture");
        Cadre.VerifierEgal(100000.0, BornesExtrait.CorrectionPopupDip(1e9, 1.0), "Correction bornée +100 000");
        Cadre.VerifierEgal(-100000.0, BornesExtrait.CorrectionPopupDip(-1e9, 1.0), "Correction bornée -100 000");
    }

    public static void Test_Acces_RetraitEtToucheCanoniques()
    {
        Cadre.VerifierEgal("Fichier", BornesExtrait.RetirerMarqueursAcces("_Fichier"), "Premier marqueur retiré");
        Cadre.VerifierEgal("_Fichier", BornesExtrait.RetirerMarqueursAcces("__Fichier"), "Double souligné littéral");
        Cadre.VerifierEgal("ab_c", BornesExtrait.RetirerMarqueursAcces("a_b_c"), "Seul le premier marqueur simple part");
        Cadre.VerifierEgal("Fichier_", BornesExtrait.RetirerMarqueursAcces("Fichier_"), "Souligné final conservé");
        Cadre.VerifierEgal("_Fichier", BornesExtrait.RetirerMarqueursAcces("___Fichier"), "Triple souligné : littéral + marqueur");
        Cadre.VerifierEgal("a_bc", BornesExtrait.RetirerMarqueursAcces("a__b_c"), "Littéral puis marqueur simple");
        Cadre.VerifierEgal("Fichier", BornesExtrait.RetirerMarqueursAcces("Fichier"), "Sans marqueur : inchangé");

        Cadre.VerifierEgal("F", BornesExtrait.CleMnemoniqueAcces("_Fichier"), "Touche F");
        Cadre.VerifierEgal("U", BornesExtrait.CleMnemoniqueAcces("__x_U"), "Littéral sauté, touche U");
        Cadre.VerifierEgal(" ", BornesExtrait.CleMnemoniqueAcces("_ texte"), "Blanc après marqueur : touche espace (parité native)");
        Cadre.Verifier(BornesExtrait.CleMnemoniqueAcces("Fichier_") == null, "Souligné final : aucune touche");
        Cadre.Verifier(BornesExtrait.CleMnemoniqueAcces("Fichier") == null, "Sans marqueur : aucune touche");
        Cadre.Verifier(BornesExtrait.CleMnemoniqueAcces(null) == null, "Null : aucune touche");
    }
}
