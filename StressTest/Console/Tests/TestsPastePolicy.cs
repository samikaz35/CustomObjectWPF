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
        // Audit B (2026-12-05) : chaque format texte est jugé
        // sur sa propre taille. Unicode illisible (-1) mais
        // Text lisible et borné : le Text survit seul (le
        // TextEditor retombe sur Text quand Unicode rend null).
        PasteDecision d = Decider(Entree(unicode: -1, texte: 5));
        Cadre.VerifierEgal(PasteAction.PasteSanitized, d.Action,
            "Unicode illisible + Text borné : assaini sur Text");
        Cadre.Verifier(!d.KeepUnicodeText && d.KeepText && d.TextRefusedTooLarge,
            "Unicode illisible : Unicode écarté, Text retenu, raison plafond/inconnu");
        Cadre.VerifierEgal("Text", PastePolicy.PreferredFormat(d),
            "Unicode illisible : format appliqué = Text");

        PasteDecision seul = Decider(Entree(unicode: -1));
        Cadre.VerifierEgal(PasteAction.Reject, seul.Action,
            "Unicode illisible seul : refusé (échec fermé)");

        PasteDecision x = Decider(Entree(xaml: -1, unicode: 5), autorise: true);
        Cadre.Verifier(!x.KeepXaml && x.KeepUnicodeText,
            "XAML illisible (autorisé) : écarté, texte retenu");
    }

    public static void Test_TextesDivergents()
    {
        // Audit B : Unicode petit + Text géant divergents — le
        // Text géant ne doit pas être retenu derrière Unicode.
        PasteDecision d = Decider(Entree(
            unicode: 5, texte: PastePolicy.MaxTextChars + 1L));
        Cadre.Verifier(d.KeepUnicodeText && !d.KeepText && d.TextRefusedTooLarge,
            "Unicode petit + Text géant : Text écarté");
        Cadre.VerifierEgal(PasteAction.PasteSanitized, d.Action,
            "Textes divergents : assaini");
        Cadre.VerifierEgal("UnicodeText", PastePolicy.PreferredFormat(d),
            "Textes divergents : Unicode appliqué");

        // Inverse : Unicode géant + Text petit — le Text petit
        // survit (avant l'audit B, tout le texte était refusé).
        PasteDecision r = Decider(Entree(
            unicode: PastePolicy.MaxTextChars + 1L, texte: 5));
        Cadre.Verifier(!r.KeepUnicodeText && r.KeepText,
            "Unicode géant + Text petit : Text retenu");
        Cadre.VerifierEgal("Text", PastePolicy.PreferredFormat(r),
            "Unicode géant : repli Text");
    }

    public static void Test_RepliRisque()
    {
        // PasteContentData revient à l'objet source quand le
        // format appliqué échoue : un format refusé après le
        // format préféré dans la chaîne XamlPackage > Xaml >
        // RTF > Unicode > Text peut ressusciter.
        PasteInput rtfEtTexteGeant = Entree(
            rtf: 1000, unicode: PastePolicy.MaxTextChars + 1L);
        Cadre.Verifier(
            PastePolicy.RepliRisque(rtfEtTexteGeant, Decider(rtfEtTexteGeant)),
            "RTF retenu + texte géant refusé : repli risqué");

        PasteInput rtfEtTexte = Entree(rtf: 1000, unicode: 5);
        Cadre.Verifier(
            !PastePolicy.RepliRisque(rtfEtTexte, Decider(rtfEtTexte)),
            "RTF + texte bornés : repli sûr (formats retenus)");

        PasteInput xamlEtRtfGeant = Entree(
            xaml: 120, rtf: PastePolicy.MaxRtfChars + 1L, unicode: 5);
        Cadre.Verifier(
            PastePolicy.RepliRisque(xamlEtRtfGeant, Decider(xamlEtRtfGeant, true)),
            "Xaml retenu + RTF géant refusé (autorisé) : repli risqué");

        PasteInput paquetEtXamlGeant = Entree(
            paquet: 4096, xaml: PastePolicy.MaxXamlChars + 1L, unicode: 5);
        Cadre.Verifier(
            PastePolicy.RepliRisque(paquetEtXamlGeant, Decider(paquetEtXamlGeant, true)),
            "Paquet retenu + Xaml géant refusé (autorisé) : repli risqué");

        PasteInput texteSeul = Entree(unicode: 5, xaml: 120);
        Cadre.Verifier(
            !PastePolicy.RepliRisque(texteSeul, Decider(texteSeul)),
            "Texte appliqué : aucun repli au-delà de Text");

        PasteInput rtfGeantTexte = Entree(
            rtf: PastePolicy.MaxRtfChars + 1L, unicode: 5);
        Cadre.Verifier(
            !PastePolicy.RepliRisque(rtfGeantTexte, Decider(rtfGeantTexte)),
            "RTF géant écarté, texte appliqué : repli sûr");
    }

    public static void Test_RtfIncludePicture()
    {
        Cadre.Verifier(PastePolicy.RtfContientIncludePicture(
            @"{\rtf1 {\field{\*\fldinst INCLUDEPICTURE ""http://exemple.invalid/x.png""}{\fldrslt {\pict\pngblip 89504E47}}}}"),
            "INCLUDEPICTURE clair : détecté");
        Cadre.Verifier(PastePolicy.RtfContientIncludePicture(
            @"{\rtf1 {\field{\*\fldinst \'49NCLUDEPICTURE ""http://exemple.invalid/x.png""}}}"),
            "INCLUDEPICTURE avec \'49 : détecté après décodage");
        Cadre.Verifier(PastePolicy.RtfContientIncludePicture(
            @"{\rtf1 {\field{\*\fldinst \uc0\u73NCLUDEPICTURE ""http://exemple.invalid/x.png""}}}"),
            "INCLUDEPICTURE avec \\uc0\\u73 : détecté après décodage");
        Cadre.Verifier(PastePolicy.RtfContientIncludePicture(
            @"{\rtf1 {\field{\*\fldinst INCL{\b UDE}PICTURE ""http://exemple.invalid/x.png""}}}"),
            "INCLUDEPICTURE coupé par un groupe : détecté après normalisation");
        Cadre.Verifier(!PastePolicy.RtfContientIncludePicture(
            @"{\rtf1 {\field{\*\fldinst HYPERLINK ""http://exemple.invalid/""}{\fldrslt lien}}}"),
            "HYPERLINK seul : non détecté");
        Cadre.Verifier(!PastePolicy.RtfContientIncludePicture(
            @"{\rtf1 texte ordinaire}"),
            "RTF ordinaire : non détecté");
    }

    private static string RtfPict(string format, string hex)
        => @"{\rtf1 {\pict\" + format + " " + hex + "}}";

    private static string HexPng(int largeur, int hauteur)
    {
        var octets = new System.Collections.Generic.List<byte>
        {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R'
        };
        foreach (int v in new[] { largeur, hauteur })
        {
            octets.Add((byte)(v >> 24));
            octets.Add((byte)(v >> 16));
            octets.Add((byte)(v >> 8));
            octets.Add((byte)v);
        }
        return Convert.ToHexString(octets.ToArray());
    }

    public static void Test_RtfImagesPlafond()
    {
        Cadre.Verifier(PastePolicy.RtfImagesDansPlafond(RtfPict("pngblip", HexPng(100, 100))),
            "PNG 100x100 : dans le plafond");
        Cadre.Verifier(!PastePolicy.RtfImagesDansPlafond(RtfPict("pngblip", HexPng(50000, 50000))),
            "PNG 50000x50000 (bombe) : refusé");
        Cadre.Verifier(!PastePolicy.RtfImagesDansPlafond(RtfPict("pngblip", "00112233")),
            "PNG en-tête illisible : refusé (échec fermé)");

        // JPEG minimal : SOI + SOF0 4000x4000 = plafond exact.
        string jpeg = "FFD8FFC00011080FA00FA003012200021101031101";
        Cadre.Verifier(PastePolicy.RtfImagesDansPlafond(RtfPict("jpegblip", jpeg)),
            "JPEG 4000x4000 : dans le plafond");
        string jpegGeant = "FFD8FFC00011081388138803012200021101031101";
        Cadre.Verifier(!PastePolicy.RtfImagesDansPlafond(RtfPict("jpegblip", jpegGeant)),
            "JPEG 5000x5000 : refusé");

        // WMF placeable 100x100 twips à 1440/inch ≈ 7x7 DIP.
        string wmf = "D7CDC69A00000000000064006400A0050000000000000000";
        Cadre.Verifier(PastePolicy.RtfImagesDansPlafond(RtfPict("wmetafile8", wmf)),
            "WMF placeable petit : dans le plafond");
        Cadre.Verifier(!PastePolicy.RtfImagesDansPlafond(RtfPict("wmetafile8", "0100090000030000")),
            "WMF non placeable : refusé (échec fermé)");

        // Cumul : deux PNG 4000x4000 dépassent le plafond.
        string deux = @"{\rtf1 {\pict\pngblip " + HexPng(4000, 4000)
            + @"}{\pict\pngblip " + HexPng(4000, 4000) + "}}";
        Cadre.Verifier(!PastePolicy.RtfImagesDansPlafond(deux),
            "Deux PNG au plafond : cumul refusé");

        // shppict (redondant Word) filtré par le convertisseur :
        // son image géante ne compte pas, le nonshppict petit oui.
        string word = @"{\rtf1 {\*\shppict{\pict\pngblip " + HexPng(50000, 50000)
            + @"}}{\nonshppict{\pict\pngblip " + HexPng(10, 10) + "}}}";
        Cadre.Verifier(PastePolicy.RtfImagesDansPlafond(word),
            "shppict géant filtré + nonshppict petit : accepté");

        // DIB (décision D2, 2026-12-05) : BITMAPINFOHEADER
        // 100x100 accepté, 5000x5000 refusé.
        string dib = "2800000064000000640000000100";
        Cadre.Verifier(PastePolicy.RtfImagesDansPlafond(RtfPict("dibitmap0", dib)),
            "DIB 100x100 : dans le plafond");
        string dibGeant = "2800000088130000881300000100";
        Cadre.Verifier(!PastePolicy.RtfImagesDansPlafond(RtfPict("dibitmap0", dibGeant)),
            "DIB 5000x5000 : refusé");

        // EMF : rclFrame 10000x10000 (0,01 mm) = 100 mm
        // ≈ 378 DIP de côté, accepté ; cadre géant refusé.
        string emf = "010000005800000000000000000000006400000064000000"
            + "00000000000000001027000010270000";
        Cadre.Verifier(PastePolicy.RtfImagesDansPlafond(RtfPict("emfblip", emf)),
            "EMF 100 mm : dans le plafond");
        string emfGeant = "010000005800000000000000000000006400000064000000"
            + "000000000000000040420F0040420F00";
        Cadre.Verifier(!PastePolicy.RtfImagesDansPlafond(RtfPict("emfblip", emfGeant)),
            "EMF géant : refusé");

        // \pict sans format explicite : métafichier par
        // défaut RTF — placeable petit accepté, non
        // placeable refusé (échec fermé, aucun contournement).
        Cadre.Verifier(PastePolicy.RtfImagesDansPlafond(RtfPict("", wmf)),
            "pict sans format, WMF placeable : dans le plafond");
        Cadre.Verifier(!PastePolicy.RtfImagesDansPlafond(RtfPict("", "0100090000030000")),
            "pict sans format, non placeable : refusé (échec fermé)");

        Cadre.Verifier(PastePolicy.RtfImagesDansPlafond(@"{\rtf1 sans image}"),
            "RTF sans image : accepté");
    }

    public static void Test_RtfClampDimensions()
    {
        string clamp = PastePolicy.ClamperDimensionsRtf(
            @"{\rtf1 {\pict\pngblip\picwgoal999999\pichgoal1200\picscalex500\picscaley100 89504E47}}");
        Cadre.Verifier(clamp.Contains(@"\picwgoal60000"), "picwgoal borné à 60000 twips");
        Cadre.Verifier(clamp.Contains(@"\pichgoal1200"), "pichgoal borné laissé tel quel");
        Cadre.Verifier(clamp.Contains(@"\picscalex100"), "picscalex borné à 100");
        Cadre.Verifier(clamp.Contains("89504E47"), "Données image intactes");

        // \bin : les octets binaires ne sont jamais réécrits.
        string bin = PastePolicy.ClamperDimensionsRtf(
            "{\\rtf1 {\\pict\\pngblip\\bin4 \\picwgoal999999}}");
        Cadre.Verifier(bin.Contains("\\picwgoal999999"),
            "Octets \\bin recopiés tels quels");
    }

    // PasteRefused (nouveau v59) : raison publique d'un Reject.
    public static void Test_RaisonRefus()
    {
        PasteInput entree = Entree(unicode: 10_000_001);
        PasteRefusedReason raison = PastePolicy.RaisonRefus(
            entree, Decider(entree), false, out long tente, out long capacite);
        Cadre.VerifierEgal(PasteRefusedReason.GlobalLimit, raison,
            "Texte géant : GlobalLimit");
        Cadre.VerifierEgal(10_000_001L, tente, "Texte géant : taille tentée");
        Cadre.VerifierEgal((long)PastePolicy.MaxTextChars, capacite,
            "Texte géant : plafond texte");

        entree = Entree(unicode: -1);
        raison = PastePolicy.RaisonRefus(
            entree, Decider(entree), false, out tente, out capacite);
        Cadre.VerifierEgal(PasteRefusedReason.FormatRefused, raison,
            "Texte illisible : FormatRefused");
        Cadre.VerifierEgal(-1L, tente, "Texte illisible : taille inconnue");

        entree = Entree(rtf: 20_000_001);
        raison = PastePolicy.RaisonRefus(
            entree, Decider(entree), false, out tente, out capacite);
        Cadre.VerifierEgal(PasteRefusedReason.GlobalLimit, raison,
            "RTF géant : GlobalLimit");
        Cadre.VerifierEgal((long)PastePolicy.MaxRtfChars, capacite,
            "RTF géant : plafond RTF");

        entree = Entree(rtf: -1);
        raison = PastePolicy.RaisonRefus(
            entree, Decider(entree), false, out tente, out capacite);
        Cadre.VerifierEgal(PasteRefusedReason.FormatRefused, raison,
            "RTF dangereux/illisible : FormatRefused");

        entree = Entree(image: 16_000_001);
        raison = PastePolicy.RaisonRefus(
            entree, Decider(entree), false, out tente, out capacite);
        Cadre.VerifierEgal(PasteRefusedReason.GlobalLimit, raison,
            "Image géante : GlobalLimit (pixels)");
        Cadre.VerifierEgal(PastePolicy.MaxImagePixels, capacite,
            "Image géante : plafond pixels");

        entree = Entree(xaml: 120);
        raison = PastePolicy.RaisonRefus(
            entree, Decider(entree), false, out tente, out capacite);
        Cadre.VerifierEgal(PasteRefusedReason.FormatRefused, raison,
            "XAML bloqué par politique : FormatRefused");
        Cadre.VerifierEgal(120L, tente, "XAML bloqué : taille tentée");
        Cadre.VerifierEgal(-1L, capacite, "XAML bloqué : aucun plafond chiffré");

        entree = Entree(xaml: 20_000_001);
        raison = PastePolicy.RaisonRefus(
            entree, Decider(entree, autorise: true), true, out tente, out capacite);
        Cadre.VerifierEgal(PasteRefusedReason.GlobalLimit, raison,
            "XAML géant autorisé : GlobalLimit");
        Cadre.VerifierEgal((long)PastePolicy.MaxXamlChars, capacite,
            "XAML géant : plafond XAML");

        entree = Entree();
        raison = PastePolicy.RaisonRefus(
            entree, Decider(entree), false, out tente, out capacite);
        Cadre.VerifierEgal(PasteRefusedReason.FormatRefused, raison,
            "Aucun format : FormatRefused");
        Cadre.VerifierEgal(-1L, tente, "Aucun format : taille inconnue");
        Cadre.VerifierEgal(-1L, capacite, "Aucun format : capacité inconnue");

        // Priorité : le texte géant explique le rejet avant le XAML.
        entree = Entree(unicode: 10_000_001, xaml: 120);
        raison = PastePolicy.RaisonRefus(
            entree, Decider(entree), false, out tente, out capacite);
        Cadre.VerifierEgal(PasteRefusedReason.GlobalLimit, raison,
            "Texte géant + XAML : le texte explique le refus");
    }
    // -----------------------------------------------------------------
    // Estimateurs borne inférieure (SEC-40, 2026-12-06) : le texte
    // réel inséré est toujours >= la borne ; un collage riche dont
    // la borne dépasse MaxTextChars est refusé avant insertion
    // (sinon le formatage natif du document géant gèle
    // l'application avant la mesure différée).
    // -----------------------------------------------------------------

    public static void Test_EstimationRtf_TexteSimple()
    {
        Cadre.VerifierEgal(3L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1\\ansi abc}", PastePolicy.MaxTextChars),
            "RTF simple : 3 caractères");
        Cadre.VerifierEgal(4L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1\\ansi\\deff0 aaaa}", PastePolicy.MaxTextChars),
            "RTF en-tête + texte : 4 caractères");
        Cadre.VerifierEgal(8L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1 {\\b gras} fin}", PastePolicy.MaxTextChars),
            "RTF groupe de formatage : texte compté (gras + fin)");
    }

    public static void Test_EstimationRtf_DestinationsIgnorees()
    {
        Cadre.VerifierEgal(3L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1{\\fonttbl{\\f0 Arial;}}abc}", PastePolicy.MaxTextChars),
            "RTF fonttbl : contenu non compté");
        Cadre.VerifierEgal(3L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1{\\*\\bkmkstart xyz}abc}", PastePolicy.MaxTextChars),
            "RTF destination \\* : contenu non compté");
        Cadre.VerifierEgal(2L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1{\\pict\\pngblip 89504e47}ab}", PastePolicy.MaxTextChars),
            "RTF pict : hexadécimal non compté");
        Cadre.VerifierEgal(2L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1{\\colortbl;\\red255\\green0\\blue0;}ab}",
                PastePolicy.MaxTextChars),
            "RTF colortbl : contenu non compté");
        Cadre.VerifierEgal(5L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1{\\field{\\*\\fldinst HYPERLINK \"x\"}{\\fldrslt lien}}z}",
                PastePolicy.MaxTextChars),
            "RTF champ : instruction ignorée, résultat compté (lien + z)");
    }

    public static void Test_EstimationRtf_EchappementsEtSauts()
    {
        Cadre.VerifierEgal(3L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1 a\\'e9b}", PastePolicy.MaxTextChars),
            "RTF \\'xx : un caractère");
        Cadre.VerifierEgal(3L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1\\uc1 a\\u233?b}", PastePolicy.MaxTextChars),
            "RTF \\uN : repli \\uc sauté");
        Cadre.VerifierEgal(2L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1\\uc2 \\u233??x}", PastePolicy.MaxTextChars),
            "RTF \\uN \\uc2 : deux replis sautés (é + x)");
        Cadre.VerifierEgal(2L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1 a\\par b}", PastePolicy.MaxTextChars),
            "RTF \\par : borne 0 (le réel compte \\r\\n)");
        Cadre.VerifierEgal(4L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1 a\\~b\\-c}", PastePolicy.MaxTextChars),
            "RTF \\~ compte 1, \\- compte 0 (a + nbsp + b + c)");
        Cadre.VerifierEgal(6L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1 a\\\\b\\{c\\}}", PastePolicy.MaxTextChars),
            "RTF symboles échappés : un caractère chacun");
        Cadre.VerifierEgal(2L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                "{\\rtf1{\\pict\\bin4 ab}cd}xy}", PastePolicy.MaxTextChars),
            "RTF \\bin : octets sautés, accolade binaire ignorée");
    }

    public static void Test_EstimationRtf_PlafondEtBorne()
    {
        // Sortie anticipée : plafond 5, texte de 10 -> borne > 5.
        long borne = PastePolicy.EstimerTexteRtfBorneInferieure(
            "{\\rtf1 aaaaaaaaaa}", 5);
        Cadre.Verifier(borne > 5, "RTF plafond : sortie anticipée au-delà");

        // Le cas SEC-40 : 11M de 'a' -> borne 11M > MaxTextChars.
        string rtf11M = "{\\rtf1\\ansi\\deff0 " + new string('a', 11_000_000) + "}";
        Cadre.Verifier(
            PastePolicy.EstimerTexteRtfBorneInferieure(
                rtf11M, PastePolicy.MaxTextChars) > PastePolicy.MaxTextChars,
            "RTF SEC-40 : borne 11M au-delà du plafond (pré-refus)");

        // Le cas désarmement : \par comptés 0 -> borne sous le
        // plafond alors que le réel (\\r\\n par paragraphe) le
        // dépasse ; la mesure différée tranche.
        string rtfPar = "{\\rtf1\\ansi\\deff0 "
            + string.Concat(System.Linq.Enumerable.Repeat(
                new string('a', 19) + "\\par ", 500_000)) + "}";
        Cadre.VerifierEgal(9_500_000L,
            PastePolicy.EstimerTexteRtfBorneInferieure(
                rtfPar, PastePolicy.MaxTextChars),
            "RTF \\par-lourd : borne = seuls les 'a' (9,5M <= plafond)");
    }

    public static void Test_EstimationXaml_Runs()
    {
        const string ns = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"";
        Cadre.VerifierEgal(3L,
            PastePolicy.EstimerTexteXamlBorneInferieure(
                $"<Section {ns}><Paragraph><Run Text=\"abc\"/></Paragraph></Section>",
                PastePolicy.MaxTextChars),
            "XAML Run Text : longueur comptée");
        Cadre.VerifierEgal(4L,
            PastePolicy.EstimerTexteXamlBorneInferieure(
                $"<Section {ns}><Paragraph><Run>abcd</Run></Paragraph></Section>",
                PastePolicy.MaxTextChars),
            "XAML Run contenu : longueur comptée");
        Cadre.VerifierEgal(5L,
            PastePolicy.EstimerTexteXamlBorneInferieure(
                $"<Section {ns}><Paragraph> <Run Text=\"ab\"/> <Run>cd</Run> </Paragraph><Paragraph><Run Text=\"e\"/></Paragraph></Section>",
                PastePolicy.MaxTextChars),
            "XAML : blancs inter-éléments et sauts de paragraphe non comptés");
        Cadre.VerifierEgal(0L,
            PastePolicy.EstimerTexteXamlBorneInferieure(
                "<Section><Paragraph>", PastePolicy.MaxTextChars),
            "XAML illisible : borne 0 (pas de pré-refus)");
        Cadre.VerifierEgal(0L,
            PastePolicy.EstimerTexteXamlBorneInferieure(
                $"<Section {ns}><Paragraph><LineBreak/></Paragraph></Section>",
                PastePolicy.MaxTextChars),
            "XAML sans Run : borne 0");
    }
}
