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
            "RTF \\par unique : contribution 0 (2k-2, k=1 ; le réel compte \\r\\n)");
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

        // Le cas \par-lourd de SEC-40 A2 (resserrement
        // 2026-12-06) : \par comptés 2k-2 -> borne
        // 9 500 000 + 999 998 = 10 499 998, au-delà du
        // plafond : pré-refusé avant insertion (avant le
        // resserrement, borne 9,5M et gel de l'insertion
        // native de 10,5M de caractères).
        string rtfPar = "{\\rtf1\\ansi\\deff0 "
            + string.Concat(System.Linq.Enumerable.Repeat(
                new string('a', 19) + "\\par ", 500_000)) + "}";
        Cadre.VerifierEgal(10_499_998L,
            PastePolicy.EstimerTexteRtfBornes(rtfPar, long.MaxValue).Borne,
            "RTF \\par-lourd : borne resserrée exacte 10 499 998");
        Cadre.Verifier(
            PastePolicy.EstimerTexteRtfBorneInferieure(
                rtfPar, PastePolicy.MaxTextChars) > PastePolicy.MaxTextChars,
            "RTF \\par-lourd : borne > plafond (pré-refus, sortie anticipée)");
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
        Cadre.VerifierEgal(7L,
            PastePolicy.EstimerTexteXamlBorneInferieure(
                $"<Section {ns}><Paragraph> <Run Text=\"ab\"/> <Run>cd</Run> </Paragraph><Paragraph><Run Text=\"e\"/></Paragraph></Section>",
                PastePolicy.MaxTextChars),
            "XAML : Run 5 + paragraphes 2k-2 (k=2) ; blancs inter-éléments non comptés");
        Cadre.VerifierEgal(0L,
            PastePolicy.EstimerTexteXamlBorneInferieure(
                "<Section><Paragraph>", PastePolicy.MaxTextChars),
            "XAML illisible : borne 0 (pas de pré-refus)");
        Cadre.VerifierEgal(2L,
            PastePolicy.EstimerTexteXamlBorneInferieure(
                $"<Section {ns}><Paragraph><LineBreak/></Paragraph></Section>",
                PastePolicy.MaxTextChars),
            "XAML sans Run : LineBreak compté 2, paragraphe unique 0");
    }

    // -----------------------------------------------------------------
    // Bornes resserrées SEC-40 A2/B (2026-12-06) : \par = 2k-2,
    // \line/LineBreak = 2, plafond d'estimation pour les
    // producteurs non comptés (déclenche la mesure détachée).
    // -----------------------------------------------------------------

    public static void Test_EstimationRtf_ParEtLine()
    {
        long B(string rtf) => PastePolicy.EstimerTexteRtfBorneInferieure(
            rtf, PastePolicy.MaxTextChars);
        Cadre.VerifierEgal(1L, B("{\\rtf1 a\\par}"),
            "\\par final unique : littéral seul (k=1, contribution 0)");
        Cadre.VerifierEgal(3L, B("{\\rtf1 a\\par\\par}"),
            "\\par final doublé : 1 + 2 (k=2)");
        Cadre.VerifierEgal(6L, B("{\\rtf1 a\\par\\par\\par b}"),
            "Paragraphes vides consécutifs : 2 littéraux + 4 (k=3)");
        Cadre.VerifierEgal(5L, B("{\\rtf1 a\\par b\\par c}"),
            "Deux \\par : 3 littéraux + 2 (k=2)");
        Cadre.VerifierEgal(2L, B("{\\rtf1\\pard a\\pard b}"),
            "\\pard ne compte pas (réinitialisation, pas de saut)");
        Cadre.VerifierEgal(2L, B("{\\rtf1{\\fonttbl\\par\\par}ab}"),
            "\\par en destination fonttbl : exclus");
        Cadre.VerifierEgal(2L, B("{\\rtf1{\\*\\bkmkstart \\par\\par}ab}"),
            "\\par en destination \\* : exclus");
        Cadre.VerifierEgal(2L, B("{\\rtf1{\\pict\\pngblip 8950\\par}ab}"),
            "\\par en destination pict : exclus");
        Cadre.VerifierEgal(6L, B("{\\rtf1{\\b a\\par b}c\\par d}"),
            "\\par en groupes imbriqués de formatage : comptés (4 + 2)");
        Cadre.VerifierEgal(4L, B("{\\rtf1 a\\line b}"),
            "\\line : 2 littéraux + 2");
        Cadre.VerifierEgal(6L, B("{\\rtf1\\line\\line ab}"),
            "\\line doublé : 2 littéraux + 4");
        Cadre.VerifierEgal(2L, B("{\\rtf1{\\fonttbl\\line}ab}"),
            "\\line en destination : exclu");
        Cadre.VerifierEgal(3L, B("{\\rtf1{\\listtext\\pard 1.\\tab}abc}"),
            "\\listtext : marqueur hors borne (abc seul)");
        Cadre.VerifierEgal(3L, B("{\\rtf1{\\listtext\\par\\par\\par}abc}"),
            "\\par en \\listtext : aucun paragraphe créé");
    }

    public static void Test_EstimationRtf_Plafonds()
    {
        (long Borne, long Plafond) Bp(string rtf)
            => PastePolicy.EstimerTexteRtfBornes(rtf, PastePolicy.MaxTextChars);
        Cadre.VerifierEgal((2L, 4L), Bp("{\\rtf1 a\\par b}"),
            "Plafond : borne + 2 (le -2 des \\par)");
        Cadre.VerifierEgal((2L, 3L), Bp("{\\rtf1 a\\tab b}"),
            "Plafond : \\tab compte 1 au plafond, 0 à la borne");
        Cadre.VerifierEgal((2L, 3L), Bp("{\\rtf1 a\\-b}"),
            "Plafond : \\- compte 1 au plafond, 0 à la borne");
        Cadre.VerifierEgal((2L, 4L), Bp("{\\rtf1 a\\cell b}"),
            "Plafond : \\cell compte 2 au plafond");
        Cadre.VerifierEgal((2L, 4L), Bp("{\\rtf1 a\\sect b}"),
            "Plafond : \\sect compte 2 au plafond");
        Cadre.VerifierEgal((4L, 4L), Bp("{\\rtf1 a\\line b}"),
            "Plafond : \\line déjà compté à la borne, aucun résidu");
        // Marqueurs de liste : 3 items \ls -> 16x3 + 9/2000 = 48.
        Cadre.VerifierEgal((5L, 55L),
            Bp("{\\rtf1\\ls1 a\\par\\ls1 b\\par\\ls1 c}"),
            "Plafond : marqueurs de liste 16 par item + 2 (\\par)");
        // \pntextb répété : texte 2 caractères x 2 items = 4,
        // compté une fois à la borne (2) + items (2 littéraux).
        Cadre.VerifierEgal((4L, 40L),
            Bp("{\\rtf1{\\pntextb 1.}\\ls1 a\\ls1 b}"),
            "Plafond : \\pntextb répété par item (2x2) + marqueurs (16x2)");
        // Sortie anticipée : plafond d'estimation = borne.
        (long bDep, long uDep) = PastePolicy.EstimerTexteRtfBornes(
            "{\\rtf1 aaaaaaaaaa}", 5);
        Cadre.Verifier(bDep > 5 && uDep == bDep,
            "Plafond : sortie anticipée, plafond = borne au-delà");
        // Compte réel pur (SEC-40 A3/D, 2026-12-08) :
        // arbitre quand la mesure détachée par Load échoue.
        long Reel(string rtf, long plafond, out string? extrait)
            => PastePolicy.EstimerTexteRtfReel(rtf, plafond, out extrait);
        Cadre.VerifierEgal(110000L,
            Reel("{\\rtf1\\ansi\\deff0 "
                + string.Concat(Enumerable.Repeat("\\tab ", 110_000)) + "}",
                100_000, out string? extraitTab),
            "Réel A3 : \\tab = 1 tabulation, réel 110 000 > plafond 100 000");
        Cadre.Verifier(extraitTab == null,
            "Réel A3 : extraction abandonnée au-delà du plafond (refus, pas de secours)");
        Cadre.VerifierEgal(3L,
            Reel("{\\rtf1\\ansi\\deff0 {\\pntextb (}abc}", 3,
                out string? extraitPn),
            "Réel D : \\pntextb sans item = 0, réel 3 = plafond 3 (borne 4 surcompte)");
        Cadre.VerifierEgal("abc", extraitPn,
            "Réel D : texte de secours extrait « abc »");
        Cadre.VerifierEgal(2L,
            Reel("{\\rtf1\\ansi\\ansicpg932\\deff0 \\'82\\'a0\\'82\\'a2}", 2,
                out string? extraitDbcs),
            "Réel D DBCS : 2 paires \\'xx = 2 caractères (borne 4 surcompte)");
        Cadre.Verifier(extraitDbcs != null && extraitDbcs.Length <= 4,
            "Réel D DBCS : extraction bornée (décodée ou repli Latin1)");
        Cadre.VerifierEgal(100000L,
            Reel("{\\rtf1\\ansi\\deff0 "
                + string.Concat(Enumerable.Repeat(
                    new string('a', 19) + "\\par ", 4761))
                + new string('a', 18) + "\\par c}", 100_000,
                out string? extraitPar),
            "Réel B : 90 478 littéraux + 2x4762-2 = 100 000 (la mesure différée tranche le +2)");
        Cadre.Verifier(extraitPar != null && extraitPar.Length == 100002,
            "Réel B : extraction = 90 478 + 4762x2 (\\r\\n par \\par)");
        Cadre.VerifierEgal(5L,
            Reel("{\\rtf1 a\\tab b\\-c}", 100, out string? extraitMixte),
            "Réel mixte : \\tab et \\- comptent 1 chacun");
        Cadre.VerifierEgal("a\tb\u00ADc", extraitMixte,
            "Réel mixte : extraction tabulation + trait d'union optionnel");
        Cadre.VerifierEgal(0L,
            Reel("{\\rtf1\\ansi\\deff0\\b }", 0, out string? extraitVide),
            "Réel plafond 0 : RTF sans texte = 0");
        Cadre.VerifierEgal("", extraitVide,
            "Réel plafond 0 : extraction vide");
        // Arbitrage mesure/réel (SEC-40 D it.2, journal
        // 85) : le Load matérialise \pntextb (mesure 4),
        // réel pur 3, plafond 3 -> secours borné, pas le
        // Load natif (la mesure différée annulerait).
        Cadre.VerifierEgal(PastePolicy.ArbitrageRtf.Secours,
            PastePolicy.ArbitrerMesureRtf(4, 3, 3, 3),
            "Arbitrage D : mesure 4 > plafond 3, réel 3, extrait 3 -> secours");
        Cadre.VerifierEgal(PastePolicy.ArbitrageRtf.Secours,
            PastePolicy.ArbitrerMesureRtf(13, 3, 3, 3),
            "Arbitrage D long : \\pntextb 10 caractères matérialisés -> secours");
        Cadre.VerifierEgal(PastePolicy.ArbitrageRtf.Refuser,
            PastePolicy.ArbitrerMesureRtf(5, 110000, -1, 100000),
            "Arbitrage A3 : Load sous-compte les \\tab, réel 110 000 plancherise -> refus");
        Cadre.VerifierEgal(PastePolicy.ArbitrageRtf.Natif,
            PastePolicy.ArbitrerMesureRtf(100002, 100000, 100002, 100000),
            "Arbitrage B : extrait 100 002 > plafond bloque le secours, différée tranche");
        Cadre.VerifierEgal(PastePolicy.ArbitrageRtf.Natif,
            PastePolicy.ArbitrerMesureRtf(1, 1, 1, 0),
            "Arbitrage D plafond 0 : 1 caractère, marge -2 -> natif puis refus différé");
        Cadre.VerifierEgal(PastePolicy.ArbitrageRtf.Natif,
            PastePolicy.ArbitrerMesureRtf(2, 2, 4, 2),
            "Arbitrage D DBCS décodé : mesure 2 = plafond -> natif");
        Cadre.VerifierEgal(PastePolicy.ArbitrageRtf.Natif,
            PastePolicy.ArbitrerMesureRtf(4, 2, 4, 2),
            "Arbitrage D DBCS repli : extrait 4 > plafond, marge -2 -> natif, refus différé propre");
        Cadre.VerifierEgal(PastePolicy.ArbitrageRtf.Refuser,
            PastePolicy.ArbitrerMesureRtf(3, 10, 10, 5),
            "Arbitrage sous-compte : réel 10 > plafond 5 -> refus malgré mesure 3");
        Cadre.VerifierEgal(PastePolicy.ArbitrageRtf.Natif,
            PastePolicy.ArbitrerMesureRtf(5, 3, 5, 3),
            "Arbitrage \\par : extrait 5 > plafond 3 bloque le secours, différée tranche");
    }

    public static void Test_EstimationXaml_ParagraphesEtPlafonds()
    {
        const string ns = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"";
        (long Borne, long Plafond) Bp(string xaml)
            => PastePolicy.EstimerTexteXamlBornes(xaml, PastePolicy.MaxTextChars);
        Cadre.VerifierEgal((3L, 5L),
            Bp($"<Section {ns}><Paragraph><Run Text=\"abc\"/></Paragraph></Section>"),
            "XAML plafond : borne + 2 (le -2 des paragraphes)");
        Cadre.VerifierEgal((0L, 18L),
            Bp($"<Section {ns}><List><ListItem><Paragraph/></ListItem></List></Section>"),
            "XAML plafond : marqueur ListItem 16 + 2 (paragraphe), borne 0");
        Cadre.VerifierEgal((1L, 5L),
            Bp($"<Section {ns}><Table><TableRowGroup><TableRow><TableCell><Paragraph><Run Text=\"x\"/></Paragraph></TableCell></TableRow></TableRowGroup></Table></Section>"),
            "XAML plafond : cellule compte 2 au plafond");
        Cadre.VerifierEgal((0L, 2L),
            Bp($"<Section {ns}><BlockUIContainer/></Section>"),
            "XAML plafond : BlockUIContainer compte 2 au plafond");
        string xamlEmbarque = $"<Section {ns}><Paragraph><Run Text=\"abc\"/>"
            + "<InlineUIContainer><TextBlock><Run Text=\"" + new string('x', 100)
            + "\"/></TextBlock></InlineUIContainer></Paragraph></Section>";
        Cadre.VerifierEgal((3L, 106L), Bp(xamlEmbarque),
            "XAML embarqué : Run du TextBlock hors borne, au plafond (100 + espace + 2)");
        (long bIll, long uIll) = Bp("<Section><Paragraph>");
        Cadre.Verifier(bIll == 0 && uIll == long.MaxValue,
            "XAML illisible : borne 0, plafond infini (mesure détachée déclenchée)");
        // Paragraphes nombreux : borne 2k-2 au-delà du plafond réduit.
        string xamlParas = $"<Section {ns}>" + string.Concat(
            System.Linq.Enumerable.Repeat(
                "<Paragraph><Run Text=\"aaaaaaaaaaaaaaaaaaa\"/></Paragraph>", 100))
            + "</Section>";
        Cadre.VerifierEgal(100L * 21 - 2,
            PastePolicy.EstimerTexteXamlBorneInferieure(xamlParas, PastePolicy.MaxTextChars),
            "XAML paragraphes : borne = Run + 2k-2");
    }

    public static void Test_PlafondTexteBorne()
    {
        Cadre.VerifierEgal(10_000_000, PastePolicy.PlafondTexteBorne(10_000_000),
            "Plafond borne : défaut inchangé");
        Cadre.VerifierEgal(10_000_000, PastePolicy.PlafondTexteBorne(50_000_000),
            "Plafond borne : jamais relevé au-delà de 10M");
        Cadre.VerifierEgal(0, PastePolicy.PlafondTexteBorne(-5),
            "Plafond borne : négatif coercé à 0");
        Cadre.VerifierEgal(100_000, PastePolicy.PlafondTexteBorne(100_000),
            "Plafond borne : resserrement conservé");
    }

    // Parseur de référence indépendant (SEC-40 A2/B) : compte
    // segments et producteurs par une marche réécrite ici, puis
    // exige borne == réel minimal (modèle sélection couvrant
    // une fin de paragraphe : littéraux + 2x\\line + 2k-2) et
    // plafond == réel maximal (2k, résidus et marqueurs à leur
    // maximum). Toute divergence de tokenisation (destinations,
    // \\uN, \\bin, groupes) fait échouer le test.
    private static (long Lit, long Par, long Line, long Residus, long Ls, long Pn)
        ReferenceRtf(string rtf)
    {
        long lit = 0, par = 0, line = 0, residus = 0, ls = 0, pn = 0;
        var pile = new System.Collections.Generic.List<(bool Ignore, int Uc, bool Vu, bool Pn, bool Lt)>
            { (false, 1, false, false, false) };
        string[] destinations =
        {
            "fonttbl", "colortbl", "stylesheet", "info", "pict", "object",
            "objdata", "objclass", "header", "headerl", "headerr", "headerf",
            "footer", "footerl", "footerr", "footerf", "footnote",
            "annotation", "atnauthor", "themedata", "colorschememapping",
            "latentstyles", "listtable", "listoverridetable", "rsidtbl",
            "generator", "filetbl", "revtbl", "datastore", "xmlnstbl",
            "fldinst", "datafield", "formfield", "shpinst", "shptxt",
            "shppict", "nonshppict", "do", "background", "mmathPr",
            "pgptbl", "protusertbl", "wgrffmtfilter", "blipuid", "picprop",
            "bkmkstart", "bkmkend", "xe", "tc", "rx", "keywords", "subject",
            "title", "author", "operator", "company", "category", "comment",
            "doccomm", "hlinkbase"
        };
        bool EstHexRef(char ch) => ch is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F';
        int i = 0;
        while (i < rtf.Length)
        {
            var (ignore, uc, vu, pnGroupe, ltGroupe) = pile[pile.Count - 1];
            char c = rtf[i];
            if (c == '{') { pile.Add((ignore, uc, false, pnGroupe, ltGroupe)); i++; continue; }
            if (c == '}')
            {
                if (pile.Count > 1) pile.RemoveAt(pile.Count - 1);
                i++; continue;
            }
            if (c != '\\')
            {
                pile[pile.Count - 1] = (ignore, uc, true, pnGroupe, ltGroupe);
                if (!ignore && c != '\r' && c != '\n')
                {
                    if (ltGroupe) residus++;
                    else { lit++; if (pnGroupe) pn++; }
                }
                i++; continue;
            }
            if (i + 3 < rtf.Length && rtf[i + 1] == '\''
                && EstHexRef(rtf[i + 2]) && EstHexRef(rtf[i + 3]))
            {
                pile[pile.Count - 1] = (ignore, uc, true, pnGroupe, ltGroupe);
                if (!ignore)
                {
                    if (ltGroupe) residus++;
                    else { lit++; if (pnGroupe) pn++; }
                }
                i += 4; continue;
            }
            if (i + 1 >= rtf.Length) break;
            char suiv = rtf[i + 1];
            if (!char.IsLetter(suiv))
            {
                if (!vu && suiv == '*') ignore = true;
                else if (!ignore && suiv is '~' or '_' or '\\' or '{' or '}')
                {
                    if (ltGroupe) residus++;
                    else { lit++; if (pnGroupe) pn++; }
                }
                else if (!ignore && suiv == '-') residus++;
                pile[pile.Count - 1] = (ignore, uc, true, pnGroupe, ltGroupe);
                i += 2; continue;
            }
            int j = i + 1;
            while (j < rtf.Length && char.IsLetter(rtf[j])) j++;
            string mot = rtf.Substring(i + 1, j - i - 1);
            int k = j;
            bool negatif = k < rtf.Length && rtf[k] == '-';
            if (negatif) k++;
            long param = 0;
            bool aParam = false;
            while (k < rtf.Length && char.IsDigit(rtf[k]))
            {
                param = param * 10 + (rtf[k] - '0');
                aParam = true;
                k++;
            }
            if (negatif) param = -param;
            if (k < rtf.Length && rtf[k] == ' ') k++;
            i = k;
            if (!vu)
            {
                vu = true;
                if (System.Array.IndexOf(destinations, mot) >= 0) ignore = true;
                else if (mot is "pntextb" or "pntexta") pnGroupe = true;
                else if (mot == "listtext") ltGroupe = true;
            }
            pile[pile.Count - 1] = (ignore, uc, vu, pnGroupe, ltGroupe);
            if (mot == "bin" && aParam)
            {
                long reste = param;
                while (reste > 0 && i < rtf.Length) { i++; reste--; }
                continue;
            }
            if (ignore) continue;
            if (ltGroupe)
            {
                if (mot == "tab") residus++;
                if (mot != "u" && mot != "uc") continue;
            }
            switch (mot)
            {
                case "par": par++; break;
                case "line": line++; break;
                case "tab": residus += 1; break;
                case "cell": case "row": case "sect":
                case "page": case "column": residus += 2; break;
                case "ls": ls++; break;
                case "uc" when aParam:
                    pile[pile.Count - 1] = (ignore,
                        (int)System.Math.Min(System.Math.Max(param, 0), 10), vu, pnGroupe, ltGroupe);
                    break;
                case "u" when aParam:
                    if (ltGroupe) residus++;
                    else { lit++; if (pnGroupe) pn++; }
                    int sauts = pile[pile.Count - 1].Uc;
                    while (sauts > 0 && i < rtf.Length)
                    {
                        if (rtf[i] == '\\' && i + 3 < rtf.Length && rtf[i + 1] == '\''
                            && EstHexRef(rtf[i + 2]) && EstHexRef(rtf[i + 3]))
                        { i += 4; sauts--; }
                        else if (rtf[i] != '\\' && rtf[i] != '{' && rtf[i] != '}')
                        { i++; sauts--; }
                        else break;
                    }
                    break;
            }
        }
        return (lit, par, line, residus, ls, pn);
    }

    public static void Test_EstimationBornes_ParseurReference()
    {
        string[] fragments =
        {
            "abc", "\\par ", "\\line ", "\\'e9", "\\u233?", "{\\b gras}",
            "{\\fonttbl{\\f0 Arial;}}", "{\\*\\bkmkstart x}",
            "{\\pict\\pngblip 89504e47}", "\\tab ", "\\- ",
            "{\\field{\\*\\fldinst HYPERLINK \"x\"}{\\fldrslt lien}}",
            "\\ls1 ", "{\\pntextb 1.}", "\\pard ", "\\cell ",
            "{\\listtext\\pard 1.\\tab}", "{\\listtext\\par\\par x}",
            "{\\b\\i a\\par b}", "\\~", "\\u8364?", "{\\pict\\bin4 ab}cd}",
            "\\sect ", "\\row ", "x", "\\par\\par", "{\\*\\generator Test;}"
        };
        var rnd = new System.Random(20261206);
        for (int cas = 0; cas < 300; cas++)
        {
            var sb = new System.Text.StringBuilder("{\\rtf1\\ansi\\deff0 ");
            int nb = rnd.Next(1, 25);
            for (int f = 0; f < nb; f++)
                sb.Append(fragments[rnd.Next(fragments.Length)]);
            sb.Append('}');
            string rtf = sb.ToString();
            (long lit, long par, long line, long residus, long ls, long pn)
                = ReferenceRtf(rtf);
            long reelMin = lit + 2 * line + (par <= 1 ? 0 : 2 * par - 2);
            long reelMax = lit + 2 * line + 2 * par + residus
                + ls * ls / 2000 + 16 * ls + pn * ls;
            (long borne, long plafondU) = PastePolicy.EstimerTexteRtfBornes(
                rtf, PastePolicy.MaxTextChars);
            Cadre.VerifierEgal(reelMin, borne,
                $"Référence cas {cas} : borne == réel minimal [{rtf}]");
            Cadre.VerifierEgal(reelMax, plafondU,
                $"Référence cas {cas} : plafond == réel maximal [{rtf}]");
            Cadre.Verifier(borne <= reelMin && reelMax <= plafondU,
                $"Référence cas {cas} : bornes encadrent le réel");
        }
    }
}
