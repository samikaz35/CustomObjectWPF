using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Lot 2E v59 : politique pure de collage/dépôt du
/// RichTextBoxCustom (PastePolicy, extraction PastePolicy.g.cs
/// depuis RichTextBoxCustom.cs). Matrices formats x tailles x
/// AllowXamlPaste : le XAML est refusé par défaut (instanciation
/// de types arbitraires, CVE-2026-50646), le texte/RTF/image
/// survivent bornés, AllowXamlPaste restaure la base sans lever
/// les plafonds. Les chemins WPF réels (Pasting, dépôt) sont
/// couverts par les scénarios SEC-22 à SEC-26 du harnais.
/// </summary>
public static class TestsPastePolicy
{
    // Sentinelle -2 = format absent ; -1 = présent, taille inconnue.
    private static PasteInput Entree(
        long unicode = -2, long texte = -2, long rtf = -2, long image = -2,
        long xaml = -2, long paquet = -2, bool autres = false)
        => new PasteInput(
            unicode != -2, unicode == -2 ? 0 : unicode,
            texte != -2, texte == -2 ? 0 : texte,
            rtf != -2, rtf == -2 ? 0 : rtf,
            image != -2, image == -2 ? 0 : image,
            xaml != -2, xaml == -2 ? 0 : xaml,
            paquet != -2, paquet == -2 ? 0 : paquet,
            autres);

    private static PasteDecision Decider(PasteInput entree, bool autorise = false)
        => PastePolicy.Decide(entree, autorise);

    public static void Test_XamlSeulRefuseParDefaut()
    {
        PasteDecision d = Decider(Entree(xaml: 120));
        Cadre.VerifierEgal(PasteAction.Reject, d.Action, "XAML seul : refusé");
        Cadre.Verifier(d.XamlRefused, "XAML seul : XamlRefused");
        Cadre.Verifier(!d.KeepXaml, "XAML seul : non retenu");

        PasteDecision p = Decider(Entree(paquet: 4096));
        Cadre.VerifierEgal(PasteAction.Reject, p.Action, "XamlPackage seul : refusé");
        Cadre.Verifier(p.XamlRefused && !p.KeepXamlPackage,
            "XamlPackage seul : refusé, non retenu");
    }

    public static void Test_XamlEtTexte_TexteRetenu()
    {
        PasteDecision d = Decider(Entree(xaml: 120, unicode: 5));
        Cadre.VerifierEgal(PasteAction.PasteSanitized, d.Action,
            "XAML + texte : collage assaini");
        Cadre.Verifier(d.KeepUnicodeText && !d.KeepXaml,
            "XAML + texte : texte retenu, XAML écarté");
        Cadre.VerifierEgal("UnicodeText", PastePolicy.PreferredFormat(d),
            "XAML + texte : format appliqué = texte Unicode");

        // XAML + RTF + texte (copie depuis une app WPF) : le RTF
        // survit, la mise en forme est préservée sans XAML.
        PasteDecision r = Decider(Entree(xaml: 120, rtf: 300, unicode: 5));
        Cadre.VerifierEgal(PasteAction.PasteSanitized, r.Action,
            "XAML + RTF + texte : assaini");
        Cadre.Verifier(r.KeepRtf && r.KeepUnicodeText && !r.KeepXaml,
            "XAML + RTF + texte : RTF et texte retenus");
        Cadre.VerifierEgal("Rich Text Format", PastePolicy.PreferredFormat(r),
            "XAML + RTF : format appliqué = RTF (mise en forme préservée)");
    }

    public static void Test_TexteSeulTelQuel()
    {
        PasteDecision d = Decider(Entree(unicode: 42));
        Cadre.VerifierEgal(PasteAction.PasteAsIs, d.Action,
            "Texte seul : comportement de base inchangé");
        Cadre.Verifier(d.KeepUnicodeText, "Texte seul : retenu");

        PasteDecision t = Decider(Entree(texte: 42));
        Cadre.VerifierEgal(PasteAction.PasteAsIs, t.Action, "Text seul : tel quel");
        Cadre.Verifier(t.KeepText && !t.KeepUnicodeText, "Text seul : retenu");
        Cadre.VerifierEgal("Text", PastePolicy.PreferredFormat(t),
            "Text seul : format appliqué = Text");
    }

    public static void Test_TexteEtFormatInconnu_Assaini()
    {
        // Copie navigateur : texte + HTML. Le HTML (inconnu du
        // TextEditor) force la reconstruction : l'objet d'origine
        // ne passe jamais avec un format non examiné.
        PasteDecision d = Decider(Entree(unicode: 10, autres: true));
        Cadre.VerifierEgal(PasteAction.PasteSanitized, d.Action,
            "Texte + format inconnu : assaini");
        Cadre.Verifier(d.KeepUnicodeText, "Texte + inconnu : texte retenu");

        // Format inconnu seul (FileDrop...) : rien de sûr.
        PasteDecision f = Decider(Entree(autres: true));
        Cadre.VerifierEgal(PasteAction.Reject, f.Action,
            "Format inconnu seul : refusé");
    }

    public static void Test_RtfEtTexteTelQuel()
    {
        PasteDecision d = Decider(Entree(rtf: 500, unicode: 20));
        Cadre.VerifierEgal(PasteAction.PasteAsIs, d.Action,
            "RTF + texte sans XAML : comportement de base");
        Cadre.Verifier(d.KeepRtf && d.KeepUnicodeText, "RTF + texte : retenus");
        Cadre.VerifierEgal("Rich Text Format", PastePolicy.PreferredFormat(d),
            "RTF + texte : le RTF prime (comme le TextEditor)");
    }

    public static void Test_RtfGeantRepliTexte()
    {
        PasteDecision d = Decider(Entree(
            rtf: PastePolicy.MaxRtfChars + 1L, unicode: 5));
        Cadre.VerifierEgal(PasteAction.PasteSanitized, d.Action,
            "RTF géant + texte : repli texte brut");
        Cadre.Verifier(!d.KeepRtf && d.KeepUnicodeText && d.RtfRefusedTooLarge,
            "RTF géant : RTF écarté, texte retenu");
        Cadre.VerifierEgal("UnicodeText", PastePolicy.PreferredFormat(d),
            "RTF géant : format appliqué = texte");

        PasteDecision seul = Decider(Entree(rtf: PastePolicy.MaxRtfChars + 1L));
        Cadre.VerifierEgal(PasteAction.Reject, seul.Action,
            "RTF géant seul : refusé (aucun repli)");

        PasteDecision inconnu = Decider(Entree(rtf: -1, unicode: 5));
        Cadre.Verifier(!inconnu.KeepRtf && inconnu.KeepUnicodeText,
            "RTF taille inconnue : échec fermé, repli texte");
    }

    public static void Test_TexteGeantRefuse()
    {
        PasteDecision d = Decider(Entree(unicode: PastePolicy.MaxTextChars + 1L));
        Cadre.VerifierEgal(PasteAction.Reject, d.Action,
            "Texte géant seul : refusé sans gel");
        Cadre.Verifier(d.TextRefusedTooLarge && !d.KeepUnicodeText,
            "Texte géant : raison = plafond");

        // Texte géant mais RTF borné : le RTF (source bornée à
        // 20M) survit seul.
        PasteDecision r = Decider(Entree(
            unicode: PastePolicy.MaxTextChars + 1L, rtf: 1000));
        Cadre.VerifierEgal(PasteAction.PasteSanitized, r.Action,
            "Texte géant + RTF borné : assaini");
        Cadre.Verifier(r.KeepRtf && !r.KeepUnicodeText,
            "Texte géant + RTF : RTF seul retenu");
    }

    public static void Test_ImageGeanteRefuseeTexteConserve()
    {
        PasteDecision d = Decider(Entree(
            image: PastePolicy.MaxImagePixels + 1, unicode: 5));
        Cadre.VerifierEgal(PasteAction.PasteSanitized, d.Action,
            "Image géante + texte : assaini");
        Cadre.Verifier(!d.KeepBitmap && d.KeepUnicodeText && d.BitmapRefused,
            "Image géante : image écartée, texte conservé");

        PasteDecision seule = Decider(Entree(image: PastePolicy.MaxImagePixels + 1));
        Cadre.VerifierEgal(PasteAction.Reject, seule.Action,
            "Image géante seule : refusée");

        PasteDecision inconnue = Decider(Entree(image: -1, unicode: 5));
        Cadre.Verifier(!inconnue.KeepBitmap && inconnue.KeepUnicodeText,
            "Image taille inconnue : échec fermé, texte conservé");

        PasteDecision ok = Decider(Entree(image: 800 * 600));
        Cadre.VerifierEgal(PasteAction.PasteAsIs, ok.Action,
            "Image normale seule : comportement de base");
        Cadre.Verifier(ok.KeepBitmap, "Image normale : retenue");
        Cadre.VerifierEgal("Bitmap", PastePolicy.PreferredFormat(ok),
            "Image seule : format appliqué = Bitmap");

        PasteDecision zero = Decider(Entree(image: 0));
        Cadre.Verifier(zero.KeepBitmap, "Image 0 pixel : retenue (borne basse)");
    }

    public static void Test_AllowXamlPaste_RestaureBase()
    {
        PasteDecision d = Decider(Entree(xaml: 120, unicode: 5), autorise: true);
        Cadre.VerifierEgal(PasteAction.PasteAsIs, d.Action,
            "AllowXamlPaste : objet d'origine tel quel");
        Cadre.Verifier(d.KeepXaml && !d.XamlRefused,
            "AllowXamlPaste : XAML retenu");
        Cadre.VerifierEgal("Xaml", PastePolicy.PreferredFormat(d),
            "AllowXamlPaste : format appliqué = Xaml");

        PasteDecision p = Decider(Entree(paquet: 4096), autorise: true);
        Cadre.VerifierEgal(PasteAction.PasteAsIs, p.Action,
            "AllowXamlPaste : XamlPackage seul tel quel");
        Cadre.VerifierEgal("XamlPackage", PastePolicy.PreferredFormat(p),
            "AllowXamlPaste : format appliqué = XamlPackage");

        PasteDecision a = Decider(Entree(unicode: 5, autres: true), autorise: true);
        Cadre.VerifierEgal(PasteAction.PasteAsIs, a.Action,
            "AllowXamlPaste : formats inconnus tolérés (base restaurée)");
    }

    public static void Test_AllowXamlPaste_PlafondsRestent()
    {
        PasteDecision d = Decider(Entree(
            xaml: PastePolicy.MaxXamlChars + 1L, unicode: 5), autorise: true);
        Cadre.VerifierEgal(PasteAction.PasteSanitized, d.Action,
            "AllowXamlPaste + XAML géant : plafond appliqué");
        Cadre.Verifier(!d.KeepXaml && d.KeepUnicodeText && d.XamlRefused,
            "XAML géant : écarté malgré AllowXamlPaste, texte retenu");

        PasteDecision t = Decider(Entree(
            xaml: 120, unicode: PastePolicy.MaxTextChars + 1L), autorise: true);
        Cadre.VerifierEgal(PasteAction.PasteSanitized, t.Action,
            "AllowXamlPaste + texte géant : assaini");
        Cadre.Verifier(t.KeepXaml && !t.KeepUnicodeText,
            "Texte géant : écarté, XAML borné retenu");
        Cadre.VerifierEgal("Xaml", PastePolicy.PreferredFormat(t),
            "Texte géant + XAML : format appliqué = Xaml");

        PasteDecision p = Decider(Entree(
            paquet: PastePolicy.MaxXamlChars + 1L, xaml: 120), autorise: true);
        Cadre.Verifier(!p.KeepXamlPackage && p.KeepXaml,
            "Paquet géant : écarté, XAML borné retenu");
        Cadre.VerifierEgal("Xaml", PastePolicy.PreferredFormat(p),
            "Paquet géant : repli sur Xaml");
    }

    public static void Test_BornesExactes()
    {
        Cadre.VerifierEgal(10_000_000, PastePolicy.MaxTextChars, "Plafond texte");
        Cadre.VerifierEgal(20_000_000, PastePolicy.MaxRtfChars, "Plafond RTF");
        Cadre.VerifierEgal(16_000_000L, PastePolicy.MaxImagePixels, "Plafond image");
        Cadre.VerifierEgal(20_000_000, PastePolicy.MaxXamlChars, "Plafond XAML");

        Cadre.Verifier(Decider(Entree(unicode: PastePolicy.MaxTextChars)).KeepUnicodeText,
            "Texte = plafond : retenu");
        Cadre.Verifier(!Decider(Entree(unicode: PastePolicy.MaxTextChars + 1L)).KeepUnicodeText,
            "Texte = plafond + 1 : refusé");
        Cadre.Verifier(Decider(Entree(rtf: PastePolicy.MaxRtfChars)).KeepRtf,
            "RTF = plafond : retenu");
        Cadre.Verifier(!Decider(Entree(rtf: PastePolicy.MaxRtfChars + 1L)).KeepRtf,
            "RTF = plafond + 1 : refusé");
        Cadre.Verifier(Decider(Entree(image: PastePolicy.MaxImagePixels)).KeepBitmap,
            "Image = plafond : retenue");
        Cadre.Verifier(!Decider(Entree(image: PastePolicy.MaxImagePixels + 1)).KeepBitmap,
            "Image = plafond + 1 : refusée");
        Cadre.Verifier(Decider(Entree(xaml: PastePolicy.MaxXamlChars), true).KeepXaml,
            "XAML = plafond (autorisé) : retenu");
        Cadre.Verifier(!Decider(Entree(xaml: PastePolicy.MaxXamlChars + 1L), true).KeepXaml,
            "XAML = plafond + 1 (autorisé) : refusé");
        Cadre.Verifier(Decider(Entree(paquet: PastePolicy.MaxXamlChars), true).KeepXamlPackage,
            "Paquet = plafond (autorisé) : retenu");
        Cadre.Verifier(!Decider(Entree(paquet: PastePolicy.MaxXamlChars + 1L), true).KeepXamlPackage,
            "Paquet = plafond + 1 (autorisé) : refusé");
        // Texte vide présent : retenu (coller du vide remplace la
        // sélection, comme le collage texte ordinaire).
        Cadre.Verifier(Decider(Entree(unicode: 0)).KeepUnicodeText,
            "Texte vide : retenu");
    }

    public static void Test_AucunFormatRefuse()
    {
        PasteDecision d = Decider(Entree());
        Cadre.VerifierEgal(PasteAction.Reject, d.Action,
            "Aucun format : refusé (comme la base, aucun format applicable)");
        Cadre.Verifier(!d.XamlRefused && !d.TextRefusedTooLarge
            && !d.RtfRefusedTooLarge && !d.BitmapRefused,
            "Aucun format : aucune raison de plafond");

        PasteDecision defaut = PastePolicy.Decide(default, false);
        Cadre.VerifierEgal(PasteAction.Reject, defaut.Action,
            "PasteInput par défaut : refusé (échec fermé du dépôt)");
    }

    public static void Test_PrioriteFormats()
    {
        // Ordre du TextEditor : XamlPackage > Xaml > RTF > image
        // > texte Unicode > texte.
        Cadre.VerifierEgal("XamlPackage", PastePolicy.PreferredFormat(
            Decider(Entree(paquet: 10, xaml: 10, rtf: 10, image: 10, unicode: 10, texte: 10), true)),
            "Priorité : paquet d'abord");
        Cadre.VerifierEgal("Xaml", PastePolicy.PreferredFormat(
            Decider(Entree(xaml: 10, rtf: 10, image: 10, unicode: 10), true)),
            "Priorité : Xaml avant RTF");
        Cadre.VerifierEgal("Rich Text Format", PastePolicy.PreferredFormat(
            Decider(Entree(rtf: 10, image: 10, unicode: 10))),
            "Priorité : RTF avant image");
        Cadre.VerifierEgal("Bitmap", PastePolicy.PreferredFormat(
            Decider(Entree(image: 10, unicode: 10))),
            "Priorité : image avant texte (copie d'image navigateur)");
        Cadre.VerifierEgal("UnicodeText", PastePolicy.PreferredFormat(
            Decider(Entree(unicode: 10, texte: 10))),
            "Priorité : Unicode avant Text");
        Cadre.VerifierEgal("Text", PastePolicy.PreferredFormat(
            Decider(Entree(texte: 10))),
            "Priorité : Text en dernier");
    }

    public static void Test_TailleInconnueEchecFerme()
    {
        // Unicode présent mais illisible (-1), Text lisible : la
        // taille effective (Unicode prime) est inconnue, le texte
        // entier est refusé plutôt qu'accepté à l'aveugle.
        PasteDecision d = Decider(Entree(unicode: -1, texte: 5));
        Cadre.VerifierEgal(PasteAction.Reject, d.Action,
            "Unicode illisible : texte refusé (échec fermé)");
        Cadre.Verifier(d.TextRefusedTooLarge, "Unicode illisible : raison plafond/inconnu");

        PasteDecision x = Decider(Entree(xaml: -1, unicode: 5), autorise: true);
        Cadre.Verifier(!x.KeepXaml && x.KeepUnicodeText,
            "XAML illisible (autorisé) : écarté, texte retenu");
    }
}
