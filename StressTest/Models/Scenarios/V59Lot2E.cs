using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;
using StressTest.Services;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 Lot 2E — sécurité du collage/dépôt RichTextBox
// (AllowXamlPaste faux par défaut, politique PastePolicy).
//
// Correspondance avec le plan du lot : SEC-22 = collage XAML
// refusé, SEC-23 = texte/RTF/image acceptés, SEC-24 =
// AllowXamlPaste=true, SEC-25 = plafonds de taille, SEC-26 =
// dépôt. Les Id SEC-01..SEC-21 existent déjà (Securite.cs,
// V59Lot2A.cs) : la numérotation continue à SEC-22.
//
// Presse-papiers réel du processus harnais (Clipboard.SetDataObject
// + RichTextBox.Paste, le chemin TextEditor complet), restauré
// après chaque scénario. Le dépôt est simulé par événements
// routés DragDrop réels (PreviewDragOver/PreviewDrop/Drop) : le
// Drop levé à la main traverse le class handler du TextEditor,
// qui appelle _DoPaste(isDragDrop: true) puis DataObject.Pasting,
// exactement comme un dépôt OLE. Seul le geste souris OLE
// lui-même n'est pas simulé (à confirmer au run Windows manuel).
// =====================================================================

/// <summary>Aides des scénarios Lot 2E (presse-papiers, fragments, dépôt simulé).</summary>
internal static class SecEAide
{
    // Fragment XAML hostile : un élément d'interface (Button)
    // instancié si le lecteur XAML le charge, plus un Run marqueur.
    // Si le collage n'était pas bloqué, le document contiendrait
    // « XAML-SECRET » et un Button Content="pwn".
    public const string XamlHostile =
        "<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
        "<Paragraph><Run Text=\"XAML-SECRET\"/>" +
        "<InlineUIContainer><Button Content=\"pwn\"/></InlineUIContainer>" +
        "</Paragraph></Section>";

    // Fragment XAML bénin : un Run gras (preuve d'acceptation
    // quand AllowXamlPaste est vrai).
    public const string XamlGras =
        "<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
        "<Paragraph><Run FontWeight=\"Bold\" Text=\"GRAS-XAML\"/></Paragraph></Section>";

    /// <summary>Copie le presse-papiers actuel (formats natifs) pour restauration.</summary>
    public static (bool Vide, DataObject? Copie) SauvegarderPressePapiers()
    {
        try
        {
            IDataObject? actuel = Clipboard.GetDataObject();
            if (actuel == null) return (true, null);
            string[] formats = actuel.GetFormats(false);
            if (formats.Length == 0) return (true, null);
            var copie = new DataObject();
            foreach (string format in formats)
            {
                try
                {
                    object? donnee = actuel.GetData(format, false);
                    if (donnee != null) copie.SetData(format, donnee);
                }
                catch { /* format non copiable : restauration partielle */ }
            }
            return (false, copie);
        }
        catch
        {
            return (true, null);
        }
    }

    public static void RestaurerPressePapiers((bool Vide, DataObject? Copie) sauvegarde)
    {
        try
        {
            if (sauvegarde.Vide || sauvegarde.Copie == null) Clipboard.Clear();
            else Clipboard.SetDataObject(sauvegarde.Copie);
        }
        catch { /* restauration best effort : ne masque pas le verdict */ }
    }

    // Piège PIEGE-SEC25/27 (2026-12-09, étendu 2026-12-10) :
    // le presse-papiers est RÉEL — un autre processus
    // (historique Windows, gestionnaire de presse-papiers)
    // peut le tenir ouvert ou écrire entre la pose du
    // scénario et le collage. Le numéro de séquence système
    // change à chaque écriture : un écart nomme une
    // écriture externe. Lectures journal-seul : aucune
    // pose, aucun Focus, aucun seuil touché.
    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();

    public static uint SequencePressePapiers()
    {
        try { return GetClipboardSequenceNumber(); }
        catch { return 0; }
    }

    /// <summary>Relit le presse-papiers (format donné) sans lever : (lisible, longueur, extrait, type d'exception).</summary>
    public static (bool Lisible, int Longueur, string Extrait, string Erreur) RelirePressePapiers(string format)
    {
        try
        {
            IDataObject? actuel = Clipboard.GetDataObject();
            if (actuel == null || !actuel.GetDataPresent(format))
                return (false, -1, string.Empty, "format absent");
            string? texte = actuel.GetData(format) as string;
            if (texte == null) return (false, -1, string.Empty, "donnée non texte");
            return (true, texte.Length,
                texte[..Math.Min(24, texte.Length)], string.Empty);
        }
        catch (Exception ex)
        {
            return (false, -1, string.Empty, ex.GetType().Name);
        }
    }

    /// <summary>Pose un objet au presse-papiers (quelques essais si occupé).</summary>
    public static async Task PoserPressePapiersAsync(ContexteScenario ctx, DataObject donnees)
    {
        for (int essai = 0; essai < 5; essai++)
        {
            try
            {
                Clipboard.SetDataObject(donnees);
                return;
            }
            catch (ExternalException)
            {
                await ctx.AttendreAsync(50);
            }
        }
        Clipboard.SetDataObject(donnees);
    }

    /// <summary>Crée un RichTextBoxCustom chargé, texte posé, curseur à la fin.</summary>
    public static async Task<(RichTextBoxCustom Rtb, Controls.RichTextBox Interne)> CreerAsync(
        ContexteScenario ctx, string texte)
    {
        var rtb = new RichTextBoxCustom { Width = 460, Height = 180 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.Text = texte;
        await ctx.PomperAsync();
        Controls.RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(interne != null, "RichTextBox interne introuvable (template non appliqué).");
        interne!.Focus();
        interne.CaretPosition = interne.Document.ContentEnd;
        await ctx.PomperAsync();
        return (rtb, interne);
    }

    /// <summary>Texte du document interne, retours normalisés, sans blancs de bord.</summary>
    public static string TexteNormalise(RichTextBoxCustom rtb)
        => TxtAide.TexteDocument(TxtAide.BoiteInterne(rtb)?.Document)
            .Replace("\r\n", "\n").Trim();

    /// <summary>Vrai si un Button Content="pwn" (fragment hostile instancié) vit dans la zone.</summary>
    public static bool ContientBoutonPwn(ContexteScenario ctx)
        => SecAide.TousEnfants<Controls.Button>(ctx.Zone)
            .Any(b => b.Content as string == "pwn");

    /// <summary>Textes des Run gras du document (preuve de mise en forme conservée).</summary>
    public static List<string> RunsGras(FlowDocument? document)
    {
        var textes = new List<string>();
        if (document == null) return textes;
        foreach (Block bloc in document.Blocks) CollecterRuns(bloc, textes);
        return textes;
    }

    private static void CollecterRuns(TextElement element, List<string> textes)
    {
        if (element is Run run && run.FontWeight == FontWeights.Bold)
            textes.Add(run.Text);
        IEnumerable<TextElement> enfants = element switch
        {
            Paragraph p => p.Inlines.Cast<TextElement>(),
            Span s => s.Inlines.Cast<TextElement>(),
            List l => l.ListItems.Cast<TextElement>(),
            ListItem li => li.Blocks.Cast<TextElement>(),
            Section sec => sec.Blocks.Cast<TextElement>(),
            Table t => t.RowGroups.Cast<TextElement>(),
            TableRowGroup g => g.Rows.Cast<TextElement>(),
            TableRow r => r.Cells.Cast<TextElement>(),
            TableCell c => c.Blocks.Cast<TextElement>(),
            _ => Enumerable.Empty<TextElement>()
        };
        foreach (TextElement enfant in enfants) CollecterRuns(enfant, textes);
    }

    /// <summary>Vrai si le document contient une image collée (InlineUIContainer/Image).</summary>
    public static bool ContientImage(FlowDocument? document)
    {
        if (document == null) return false;
        foreach (Block bloc in document.Blocks)
            if (ChercherImage(bloc)) return true;
        return false;
    }

    private static bool ChercherImage(TextElement element)
    {
        if (element is InlineUIContainer conteneur && conteneur.Child is Controls.Image)
            return true;
        IEnumerable<TextElement> enfants = element switch
        {
            Paragraph p => p.Inlines.Cast<TextElement>(),
            Span s => s.Inlines.Cast<TextElement>(),
            List l => l.ListItems.Cast<TextElement>(),
            ListItem li => li.Blocks.Cast<TextElement>(),
            Section sec => sec.Blocks.Cast<TextElement>(),
            _ => Enumerable.Empty<TextElement>()
        };
        return enfants.Any(ChercherImage);
    }

    /// <summary>RTF réel produit par WPF depuis un document (Run gras « gras-rtf »).</summary>
    public static string RtfGras(string texte)
    {
        var doc = new FlowDocument(new Paragraph(
            new Run(texte) { FontWeight = FontWeights.Bold }));
        var plage = new TextRange(doc.ContentStart, doc.ContentEnd);
        using var flux = new MemoryStream();
        plage.Save(flux, DataFormats.Rtf);
        return Encoding.Latin1.GetString(flux.ToArray());
    }

    /// <summary>XamlPackage réel produit par WPF depuis un document (Run gras).</summary>
    public static MemoryStream PaquetGras(string texte)
    {
        var doc = new FlowDocument(new Paragraph(
            new Run(texte) { FontWeight = FontWeights.Bold }));
        var plage = new TextRange(doc.ContentStart, doc.ContentEnd);
        var flux = new MemoryStream();
        plage.Save(flux, DataFormats.XamlPackage);
        flux.Position = 0;
        return flux;
    }

    /// <summary>
    /// DragEventArgs par le constructeur interne de WPF (le même
    /// que le système OLE utilise) : point relatif à la cible.
    /// </summary>
    public static DragEventArgs CreerDragEventArgs(
        IDataObject donnees, DependencyObject cible, Point point, DragDropEffects effets)
    {
        ConstructorInfo? ctor = typeof(DragEventArgs).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance, null,
            new[]
            {
                typeof(IDataObject), typeof(DragDropKeyStates),
                typeof(DragDropEffects), typeof(DependencyObject), typeof(Point)
            }, null);
        if (ctor == null)
            throw new AnomalieException(
                "Constructeur interne DragEventArgs introuvable : dépôt non simulable sur ce runtime.");
        return (DragEventArgs)ctor.Invoke(new object[]
        {
            donnees, DragDropKeyStates.LeftMouseButton, effets, cible, point
        });
    }

    /// <summary>Lève un événement de dépôt routé sur l'éditeur interne.</summary>
    public static DragEventArgs LeverDepot(
        Controls.RichTextBox interne, RoutedEvent evenement,
        IDataObject donnees, Point point,
        DragDropEffects effets = DragDropEffects.Copy | DragDropEffects.Move)
    {
        DragEventArgs args = CreerDragEventArgs(donnees, interne, point, effets);
        args.RoutedEvent = evenement;
        interne.RaiseEvent(args);
        return args;
    }
}

// =====================================================================
// SEC-22 — Collage XAML refusé par défaut (+ aperçu et bloc bornés)
// =====================================================================
public sealed class Sec22CollageXamlRefuse : ScenarioBase
{
    public override string Id => "SEC-22";
    public override string Groupe => "Sécurité";
    public override string Titre => "Collage XAML refusé par défaut (AllowXamlPaste=false)";
    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 2 007 ms). Dominant : création du RichTextBox complet +
    // 6 cycles collage/pompe + aperçu Markdown + éditeur de
    // bloc, sur machine lente. Les refus eux-mêmes sont
    // bornés par les plafonds PastePolicy (aucun parse XAML).
    // Audit partie B 2026-12-06 : Lent au journal
    // 20261206-084834 = 4 510 ms ; décomposition par
    // horodatages : création + 1er collage ~1 460 ms,
    // collages/Undo/Redo ~570 ms, aperçu + ouverture de
    // l'éditeur de bloc ~1 380 ms, collage mixte éditeur
    // ~640 ms, géant refusé + Échap ~660 ms. Chronos par
    // phase ci-dessous ; seuil 4 000 conservé comme porte
    // (le total mesuré le dépasse de 13 % sur machine lente,
    // les refus restent bornés par PastePolicy).
    public override long SeuilLentMs => 4000;
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Presse-papiers réel : fragment XAML avec Button (instanciation si parsé) seul -> document inchangé ; " +
        "XAML + texte sûr -> seul le texte colle ; XamlPackage réel seul -> refusé ; Annuler/Rétablir ne " +
        "ramènent aucun XAML. Aperçu Markdown : collage refusé ; éditeur de bloc : texte seul, géant refusé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 (partie B) : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            (RichTextBoxCustom rtb, Controls.RichTextBox interne) =
                await SecEAide.CreerAsync(ctx, "DEBUT");
            ctx.Verifier(!rtb.AllowXamlPaste, "AllowXamlPaste doit valoir faux par défaut.");
            string avant = SecEAide.TexteNormalise(rtb);

            // 1. XAML seul : refus complet, document inchangé.
            var xamlSeul = new DataObject();
            xamlSeul.SetData(DataFormats.Xaml, SecEAide.XamlHostile);
            await SecEAide.PoserPressePapiersAsync(ctx, xamlSeul);
            interne.Paste();
            await ctx.PomperAsync();
            ctx.Journal($"XAML seul : texte [{SecEAide.TexteNormalise(rtb)}], bouton pwn : {SecEAide.ContientBoutonPwn(ctx)}");
            ctx.VerifierEgal(avant, SecEAide.TexteNormalise(rtb), "XAML seul : document inchangé");
            ctx.Verifier(!SecEAide.ContientBoutonPwn(ctx),
                "XAML seul : un Button pwn a été instancié (XAML parsé !)");
            ChronoAudit("Creation + XAML seul refuse");

            // 2. XAML + texte sûr : seul le texte colle.
            var mixte = new DataObject();
            mixte.SetData(DataFormats.Xaml, SecEAide.XamlHostile);
            mixte.SetData(DataFormats.UnicodeText, "texte-sûr");
            await SecEAide.PoserPressePapiersAsync(ctx, mixte);
            interne.Paste();
            await ctx.PomperAsync();
            string apresMixte = SecEAide.TexteNormalise(rtb);
            ctx.Journal($"XAML + texte : texte [{apresMixte}]");
            ctx.Verifier(apresMixte.Contains("texte-sûr"),
                "XAML + texte : le texte sûr doit coller.");
            ctx.Verifier(!apresMixte.Contains("XAML-SECRET") && !SecEAide.ContientBoutonPwn(ctx),
                "XAML + texte : le XAML ne doit pas entrer (ni Run, ni Button).");

            // 3. XamlPackage réel seul : refusé (aucun repli texte).
            var paquet = new DataObject();
            paquet.SetData(DataFormats.XamlPackage, SecEAide.PaquetGras("PAQUET-SECRET"));
            await SecEAide.PoserPressePapiersAsync(ctx, paquet);
            interne.Paste();
            await ctx.PomperAsync();
            ctx.VerifierEgal(apresMixte, SecEAide.TexteNormalise(rtb),
                "XamlPackage seul : document inchangé");
            ctx.Verifier(!SecEAide.TexteNormalise(rtb).Contains("PAQUET-SECRET"),
                "XamlPackage seul : le contenu du paquet ne doit pas entrer.");

            // 4. Annuler/Rétablir : le cycle ne contient que du texte.
            interne.Undo();
            await ctx.PomperAsync();
            ctx.VerifierEgal(avant, SecEAide.TexteNormalise(rtb),
                "Annuler : retour au texte d'avant le collage assaini");
            interne.Redo();
            await ctx.PomperAsync();
            string apresRedo = SecEAide.TexteNormalise(rtb);
            ctx.Verifier(apresRedo.Contains("texte-sûr") && !SecEAide.ContientBoutonPwn(ctx)
                && !apresRedo.Contains("XAML-SECRET"),
                "Rétablir : seul le texte revient, aucun XAML re-désérialisé.");
            ChronoAudit("XAML+texte, paquet, Undo/Redo");

            // 5. Aperçu Markdown : aucun collage possible.
            rtb.Text = "Paragraphe source";
            rtb.MarkdownPreview = true;
            await ctx.PomperAsync();
            Controls.RichTextBox? apercu = TxtAide.BoiteApercu(rtb);
            ctx.Verifier(apercu != null && apercu.IsReadOnly,
                "Aperçu : RichTextBox d'aperçu absent ou non lecture seule.");
            string apercuAvant = TxtAide.TexteDocument(apercu!.Document);
            await SecEAide.PoserPressePapiersAsync(ctx, mixte);
            apercu.Focus();
            apercu.Paste();
            await ctx.PomperAsync();
            ctx.VerifierEgal(apercuAvant, TxtAide.TexteDocument(apercu.Document),
                "Aperçu : le collage ne doit rien changer");
            ctx.Verifier(!SecEAide.ContientBoutonPwn(ctx), "Aperçu : Button pwn instancié !");
            ChronoAudit("Apercu Markdown refuse");

            // 6. Éditeur de bloc : XAML+texte -> texte seul ; géant refusé.
            Controls.TextBox? editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
            ctx.Verifier(editeur != null, "Éditeur de bloc non ouvert (F2).");
            editeur!.SelectAll();
            await SecEAide.PoserPressePapiersAsync(ctx, mixte);
            editeur.Paste();
            await ctx.PomperAsync();
            ctx.Journal($"Éditeur de bloc après collage mixte : [{editeur.Text}]");
            ctx.Verifier(editeur.Text.Contains("texte-sûr")
                && !editeur.Text.Contains("XAML-SECRET"),
                "Éditeur de bloc : seul le texte brut doit coller.");
            string blocAvant = editeur.Text;
            var geant = new DataObject();
            geant.SetData(DataFormats.UnicodeText, new string('g', 10_000_001));
            await SecEAide.PoserPressePapiersAsync(ctx, geant);
            editeur.SelectAll();
            editeur.Paste();
            await ctx.PomperAsync();
            ctx.VerifierEgal(blocAvant, editeur.Text,
                "Éditeur de bloc : collage géant (> 10M) refusé, texte inchangé");
            TxtAide.LeverTouche(editeur, Key.Escape, preview: true);
            await ctx.PomperAsync();
            ChronoAudit("Editeur de bloc (mixte + geant refuse)");
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
    }
}

// =====================================================================
// SEC-23 — Texte, RTF et image collent toujours (fonctionnalité)
// =====================================================================
public sealed class Sec23CollageLegitime : ScenarioBase
{
    public override string Id => "SEC-23";
    public override string Groupe => "Sécurité";
    public override string Titre => "Collage légitime : texte, RTF gras et image acceptés";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Contrepartie fonctionnelle de SEC-22 : texte Unicode collé tel quel, RTF réel (Run gras) collé " +
        "avec sa mise en forme, image 8x8 collée en InlineUIContainer. La sécurité ne casse pas le collage normal.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Piège discriminant SEC-23 (push 179, journal-seul) :
        // Lent aux journaux 177 (2 791 ms) et 178 (2 205 ms,
        // plafond 2 000) contre 198-265 ms aux journaux
        // 169-176. Le bloc lent est entre le journal « Runs
        // gras après collage RTF » et « Presse-papiers
        // image » (178 : 1 223 ms ; 177 : 2 172 ms) : il
        // couvre les 2 Verifier RTF, la création du
        // WriteableBitmap 8x8, la boucle Clipboard.SetImage
        // (5 essais, AttendreAsync(50) sur
        // ExternalException), ContainsImage et
        // GetDataObject().GetFormats. Mécanisme inconnu :
        // presse-papiers natif OLE vs Paste() image
        // librairie vs stall hôte. Maillons nommés du chemin
        // jugé : interne.Paste() -> TextEditor natif ->
        // DataObject.Pasting (InnerBox_Pasting) ->
        // AppliquerPolitiqueCollage -> LireCollage
        // (LireDonnee Bitmap / DeviceIndependentBitmap /
        // System.Drawing.Bitmap, ConvertirEnBitmapSource :
        // Bitmap GDI -> Save PNG mémoire -> BitmapImage
        // OnLoad gelée) -> PastePolicy.Decide -> image seule
        // retenue : e.CancelCommand() + InsererImageCollee
        // (InlineUIContainer/Image, ClamperImage) ; sinon
        // ConstruireAssaini + insertion TextEditor native.
        // Le piège chronomètre les sous-blocs jugés (a)-(e)
        // sans changer appels, ordre ni assertions (lectures
        // d'horloge et de compteurs seulement, incluses dans
        // la durée jugée, aucun warm-up), puis rejoue
        // (c)-(e) en journal-seul après l'assertion finale :
        // témoin RichTextBox natif, répétition chaude
        // RichTextBoxCustom neuf, presse-papiers seul chaud.
        // Temps du témoin exclu de la jugée ; le témoin ne
        // pose aucune assertion et ne peut pas faire échouer
        // le scénario. Le presse-papiers reste restauré par
        // le finally existant. Budget piège visé < 15 s,
        // retries presse-papiers bornés à 5 essais comme le
        // jugé, aucun appel synchrone bloquant nouveau.
        var chronoJuge179 = System.Diagnostics.Stopwatch.StartNew();
        ctx.Journal("PIEGE179-SEC23 seuils : excès = jugée - 230 ms (base 169-176 : 198-265 ms ; Lent 177 : 2791 ms, 178 : 2205 ms, plafond 2000 ms) ; bloc (c)/(d) >= 50 % de l'excès ET témoin natif même bloc >= 50 % du bloc librairie -> propriétaire presse-papiers natif OLE = parité native (décision Samuel ensuite : Lent OK coût dominant ou warm-up presse-papiers harnais ; aucun warm-up dans ce push) ; bloc (e) librairie >= 2x bloc (e) natif ET >= 500 ms -> maillon librairie nommé (correctif librairie au push suivant) ; répétition chaude <= 100 ms/bloc -> one-shot première pose image (candidat warm-up, décision Samuel) ; tous blocs chauds et natif rapides avec jugé Lent -> stall hôte (règle des 2 journaux au 180) ; plafond scénario inchangé, assertions inchangées, temps du témoin exclu de la jugée");
        long Cpu179() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        (long Mur, long Cpu, int G0, int G1, int G2, long Mem) Capture179(System.Diagnostics.Stopwatch chrono)
            => (chrono.ElapsedMilliseconds, Cpu179(), GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), GC.GetTotalMemory(false));
        string Delta179(string bloc, (long Mur, long Cpu, int G0, int G1, int G2, long Mem) debut, (long Mur, long Cpu, int G0, int G1, int G2, long Mem) fin, out long mur)
        {
            mur = fin.Mur - debut.Mur;
            long cpu = fin.Cpu - debut.Cpu;
            string ratio = mur > 0 ? ((double)cpu / mur).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "n/d";
            return $"PIEGE179-SEC23 {bloc} : mur={mur} ms ; CPU Δ={cpu} ms ratioCPU={ratio} ; GC Δ gen0={fin.G0 - debut.G0} gen1={fin.G1 - debut.G1} gen2={fin.G2 - debut.G2} ; mémoire Δ={(fin.Mem - debut.Mem) / 1024} Kio";
        }
        WriteableBitmap CreerBitmap179()
        {
            var imageTemoin = new WriteableBitmap(8, 8, 96, 96, PixelFormats.Bgra32, null);
            var pixelsTemoin = new byte[8 * 8 * 4];
            for (int i = 0; i < pixelsTemoin.Length; i += 4)
            {
                pixelsTemoin[i] = 0; pixelsTemoin[i + 1] = 0; pixelsTemoin[i + 2] = 255; pixelsTemoin[i + 3] = 255;
            }
            imageTemoin.WritePixels(new Int32Rect(0, 0, 8, 8), pixelsTemoin, 8 * 4, 0);
            imageTemoin.Freeze();
            return imageTemoin;
        }
        async Task<string> PoserImage179Async(WriteableBitmap imageTemoin)
        {
            var detail = new StringBuilder();
            int externes = 0;
            for (int essai = 0; essai < 5; essai++)
            {
                var chronoEssai = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    Clipboard.SetImage(imageTemoin);
                    chronoEssai.Stop();
                    detail.Append($"essai{essai + 1}={chronoEssai.ElapsedMilliseconds}ms(ok) ");
                    break;
                }
                catch (ExternalException)
                {
                    chronoEssai.Stop();
                    externes++;
                    detail.Append($"essai{essai + 1}={chronoEssai.ElapsedMilliseconds}ms(ExternalException) ");
                    await ctx.AttendreAsync(50);
                }
            }
            return $"essais=[{detail}] ExternalException={externes}";
        }
        string LirePressePapiers179()
        {
            bool contient = Clipboard.ContainsImage();
            string formats = string.Join(", ", Clipboard.GetDataObject()?.GetFormats(false) ?? Array.Empty<string>());
            object? brutTemoin = Clipboard.GetDataObject()?.GetData(DataFormats.Bitmap);
            BitmapSource? viaGetImageTemoin = Clipboard.GetImage();
            return $"ContainsImage={contient} formats=[{formats}] GetData(Bitmap)={brutTemoin?.GetType().FullName ?? "null"} GetImage={viaGetImageTemoin?.PixelWidth}x{viaGetImageTemoin?.PixelHeight}";
        }
        async Task<(long C, long D, long E)> SequenceImage179Async(string etiquette, Action coller)
        {
            var chronoSeq = System.Diagnostics.Stopwatch.StartNew();
            var debutC = Capture179(chronoSeq);
            string detailC = await PoserImage179Async(CreerBitmap179());
            ctx.Journal(Delta179($"{etiquette} (c) création bitmap + SetImage", debutC, Capture179(chronoSeq), out long murC) + $" ; {detailC}");
            var debutD = Capture179(chronoSeq);
            string lectureD = LirePressePapiers179();
            ctx.Journal(Delta179($"{etiquette} (d) ContainsImage/GetFormats/GetData/GetImage", debutD, Capture179(chronoSeq), out long murD) + $" ; {lectureD}");
            var debutE = Capture179(chronoSeq);
            coller();
            await ctx.PomperAsync();
            ctx.Journal(Delta179($"{etiquette} (e) Paste image + pompe", debutE, Capture179(chronoSeq), out long murE));
            return (murC, murD, murE);
        }
        long murA179 = -1, murB179 = -1, murC179 = -1, murD179 = -1, murE179 = -1;
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            (RichTextBoxCustom rtb, Controls.RichTextBox interne) =
                await SecEAide.CreerAsync(ctx, "DEBUT");

            var texte = new DataObject();
            texte.SetData(DataFormats.UnicodeText, "bonjour-texte");
            var debutA179 = Capture179(chronoJuge179);
            await SecEAide.PoserPressePapiersAsync(ctx, texte);
            interne.Paste();
            await ctx.PomperAsync();
            ctx.Journal(Delta179("jugé (a) pose texte + Paste texte + pompe", debutA179, Capture179(chronoJuge179), out murA179));
            ctx.Verifier(SecEAide.TexteNormalise(rtb).Contains("bonjour-texte"),
                "Texte Unicode : doit coller.");

            var rtf = new DataObject();
            rtf.SetData(DataFormats.Rtf, SecEAide.RtfGras("gras-rtf"));
            rtf.SetData(DataFormats.UnicodeText, "gras-rtf");
            var debutB179 = Capture179(chronoJuge179);
            await SecEAide.PoserPressePapiersAsync(ctx, rtf);
            interne.Paste();
            await ctx.PomperAsync();
            List<string> gras = SecEAide.RunsGras(interne.Document);
            ctx.Journal($"Runs gras après collage RTF : [{string.Join(", ", gras)}]");
            ctx.Journal(Delta179("jugé (b) pose RTF + Paste RTF + pompe + RunsGras", debutB179, Capture179(chronoJuge179), out murB179));
            ctx.Verifier(SecEAide.TexteNormalise(rtb).Contains("gras-rtf"),
                "RTF : le texte doit coller.");
            ctx.Verifier(gras.Any(g => g.Contains("gras-rtf")),
                "RTF : la mise en forme (gras) doit être conservée.");

            var debutC179 = Capture179(chronoJuge179);
            var image = new WriteableBitmap(8, 8, 96, 96, PixelFormats.Bgra32, null);
            var pixels = new byte[8 * 8 * 4];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = 0; pixels[i + 1] = 0; pixels[i + 2] = 255; pixels[i + 3] = 255;
            }
            image.WritePixels(new Int32Rect(0, 0, 8, 8), pixels, 8 * 4, 0);
            image.Freeze();
            // SetImage : le chemin canonique WPF (Bitmap + DIB).
            // Piège 179 : mêmes 5 essais et même attente de
            // 50 ms sur ExternalException que le scénario
            // d'origine ; seuls des chronos par essai et un
            // compteur d'ExternalException sont ajoutés.
            var detailEssais179 = new StringBuilder();
            int externes179 = 0;
            for (int essai = 0; essai < 5; essai++)
            {
                var chronoEssai179 = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    Clipboard.SetImage(image);
                    chronoEssai179.Stop();
                    detailEssais179.Append($"essai{essai + 1}={chronoEssai179.ElapsedMilliseconds}ms(ok) ");
                    break;
                }
                catch (ExternalException)
                {
                    chronoEssai179.Stop();
                    externes179++;
                    detailEssais179.Append($"essai{essai + 1}={chronoEssai179.ElapsedMilliseconds}ms(ExternalException) ");
                    await ctx.AttendreAsync(50);
                }
            }
            ctx.Journal(Delta179("jugé (c) création bitmap + SetImage", debutC179, Capture179(chronoJuge179), out murC179)
                + $" ; essais=[{detailEssais179}] ExternalException={externes179}");
            var debutD179 = Capture179(chronoJuge179);
            ctx.Journal($"Presse-papiers image : ContainsImage={Clipboard.ContainsImage()}, formats=[{string.Join(", ", Clipboard.GetDataObject()?.GetFormats(false) ?? Array.Empty<string>())}]");
            // Diagnostic round 2 : le presse-papiers natif livre
            // [Bitmap, System.Drawing.Bitmap] et GetData("Bitmap")
            // non générique rend un Bitmap GDI (pas un
            // BitmapSource) — la librairie convertit ce chemin.
            object? brut = Clipboard.GetDataObject()?.GetData(DataFormats.Bitmap);
            BitmapSource? viaGetImage = Clipboard.GetImage();
            ctx.Journal(Delta179("jugé (d) ContainsImage/GetFormats/GetData/GetImage", debutD179, Capture179(chronoJuge179), out murD179));
            ctx.Journal($"Image brute : GetData(Bitmap)={brut?.GetType().FullName ?? "null"}, " +
                $"GetImage={viaGetImage?.PixelWidth}x{viaGetImage?.PixelHeight}");
            var debutE179 = Capture179(chronoJuge179);
            interne.Paste();
            await ctx.PomperAsync();
            ctx.Journal(Delta179("jugé (e) Paste image + pompe", debutE179, Capture179(chronoJuge179), out murE179));
            ctx.Verifier(SecEAide.ContientImage(interne.Document),
                "Image 8x8 : doit coller en InlineUIContainer/Image.");
            long juge179 = chronoJuge179.ElapsedMilliseconds;

            // Témoin journal-seul (push 179) : après
            // l'assertion finale, avant la restauration du
            // presse-papiers par le finally existant. Aucune
            // assertion (Journal seulement) ; une exception
            // du témoin est journalisée et ne change pas le
            // verdict ; le temps du témoin est exclu de la
            // durée jugée. (i) RichTextBox natif jetable :
            // même séquence (c)-(e) sans la librairie.
            // (ii) RichTextBoxCustom neuf : répétition chaude
            // (c)-(e) par la librairie (construction
            // équivalente à SecEAide.CreerAsync mais sans
            // ctx.Verifier, interdit au témoin). (iii)
            // Presse-papiers seul chaud : (c)+(d) sans Paste.
            long murCNatif179 = -1, murDNatif179 = -1, murENatif179 = -1;
            long murCChaud179 = -1, murDChaud179 = -1, murEChaud179 = -1;
            long murCSeul179 = -1, murDSeul179 = -1;
            var chronoTemoin179 = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var natif179 = new Controls.RichTextBox { Width = 460, Height = 180 };
                ctx.Zone.Children.Add(natif179);
                try
                {
                    await ctx.PomperAsync();
                    natif179.Focus();
                    natif179.CaretPosition = natif179.Document.ContentEnd;
                    await ctx.PomperAsync();
                    (murCNatif179, murDNatif179, murENatif179) =
                        await SequenceImage179Async("témoin natif", () => natif179.Paste());
                    ctx.Journal($"PIEGE179-SEC23 témoin natif : image présente après Paste natif={SecEAide.ContientImage(natif179.Document)} (journal-seul, aucune assertion)");
                }
                finally { ctx.Zone.Children.Remove(natif179); }

                if (chronoTemoin179.ElapsedMilliseconds > 15000)
                {
                    ctx.Journal($"PIEGE179-SEC23 budget piège atteint ({chronoTemoin179.ElapsedMilliseconds} ms > 15000) : répétitions chaudes sautées");
                }
                else
                {
                    var rtbChaud179 = new RichTextBoxCustom { Width = 460, Height = 180 };
                    ctx.Zone.Children.Add(rtbChaud179);
                    try
                    {
                        await ctx.PomperAsync();
                        rtbChaud179.Text = "DEBUT";
                        await ctx.PomperAsync();
                        Controls.RichTextBox? interneChaud179 = TxtAide.BoiteInterne(rtbChaud179);
                        if (interneChaud179 == null)
                        {
                            ctx.Journal("PIEGE179-SEC23 répétition chaude librairie : RichTextBox interne introuvable, séquence sautée (journal-seul)");
                        }
                        else
                        {
                            Controls.RichTextBox interneChaudOk179 = interneChaud179;
                            interneChaudOk179.Focus();
                            interneChaudOk179.CaretPosition = interneChaudOk179.Document.ContentEnd;
                            await ctx.PomperAsync();
                            (murCChaud179, murDChaud179, murEChaud179) =
                                await SequenceImage179Async("répétition chaude librairie", () => interneChaudOk179.Paste());
                            ctx.Journal($"PIEGE179-SEC23 répétition chaude librairie : image présente après Paste={SecEAide.ContientImage(interneChaudOk179.Document)} (journal-seul, aucune assertion)");
                        }
                    }
                    finally { ctx.Zone.Children.Remove(rtbChaud179); }

                    if (chronoTemoin179.ElapsedMilliseconds > 15000)
                    {
                        ctx.Journal($"PIEGE179-SEC23 budget piège atteint ({chronoTemoin179.ElapsedMilliseconds} ms > 15000) : presse-papiers seul chaud sauté");
                    }
                    else
                    {
                        var chronoSeul179 = System.Diagnostics.Stopwatch.StartNew();
                        var debutCSeul179 = Capture179(chronoSeul179);
                        string detailCSeul179 = await PoserImage179Async(CreerBitmap179());
                        ctx.Journal(Delta179("presse-papiers seul chaud (c) création bitmap + SetImage", debutCSeul179, Capture179(chronoSeul179), out murCSeul179) + $" ; {detailCSeul179}");
                        var debutDSeul179 = Capture179(chronoSeul179);
                        string lectureDSeul179 = LirePressePapiers179();
                        ctx.Journal(Delta179("presse-papiers seul chaud (d) ContainsImage/GetFormats/GetData/GetImage", debutDSeul179, Capture179(chronoSeul179), out murDSeul179) + $" ; {lectureDSeul179}");
                    }
                }

                // Lecture : application des seuils
                // pré-enregistrés aux mesures de ce journal.
                // jugée(piège) = chrono du début de
                // ExecuterAsync à l'assertion finale (le
                // runner juge la même fenêtre, hors temps
                // exclu du témoin).
                long exces179 = juge179 - 230;
                double Part179(long valeur) => exces179 > 0 ? valeur * 100.0 / exces179 : double.NaN;
                string P179(double valeur) => double.IsNaN(valeur) ? "n/d" : valeur.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                bool lent179 = juge179 > 2000;
                long cdJuge179 = murC179 + murD179;
                long cdNatif179 = murCNatif179 + murDNatif179;
                bool proprioPp179 = lent179 && exces179 > 0
                    && cdJuge179 * 100 >= 50 * exces179
                    && murCNatif179 >= 0 && cdNatif179 * 100 >= 50 * cdJuge179;
                bool maillonLib179 = lent179 && murE179 >= 500
                    && murENatif179 >= 0 && murE179 >= 2 * Math.Max(1, murENatif179);
                bool chaudesRapides179 = murCChaud179 >= 0 && murCChaud179 <= 100
                    && murDChaud179 <= 100 && murEChaud179 <= 100;
                bool natifRapide179 = murCNatif179 >= 0 && murCNatif179 <= 100
                    && murDNatif179 <= 100 && murENatif179 <= 100;
                string verdict179;
                if (!lent179)
                    verdict179 = "scénario jugé non Lent : lecture informative, aucun propriétaire à nommer";
                else if (proprioPp179)
                    verdict179 = "propriétaire presse-papiers natif OLE = parité native (décision Samuel : Lent OK coût dominant ou warm-up presse-papiers harnais ; aucun warm-up dans ce push)";
                else if (maillonLib179)
                    verdict179 = "maillon librairie nommé sur (e) Paste image (correctif librairie au push suivant : LireCollage / ConvertirEnBitmapSource / InsererImageCollee à décomposer)";
                else if (chaudesRapides179 && exces179 > 0 && cdJuge179 * 100 >= 50 * exces179)
                    verdict179 = "one-shot première pose image (répétition chaude rapide, excès concentré en (c)/(d) jugés ; candidat warm-up, décision Samuel)";
                else if (chaudesRapides179 && natifRapide179)
                    verdict179 = "stall hôte (jugé Lent, témoins chauds et natif rapides ; règle des 2 journaux au 180)";
                else
                    verdict179 = "indécis nommé : aucun seuil franchi, voir les parts ci-dessus (2e journal requis avant tout correctif)";
                ctx.Journal($"PIEGE179-SEC23 lecture : jugée(piège)={juge179} ms Lent={lent179} (plafond 2000) excès={exces179} ms ; blocs jugés (a)={murA179} (b)={murB179} (c)={murC179} (d)={murD179} (e)={murE179} ms ; (c)+(d) jugés={cdJuge179} ms = {P179(Part179(cdJuge179))} % de l'excès ; (e) jugé = {P179(Part179(murE179))} % de l'excès ; témoin natif (c)={murCNatif179} (d)={murDNatif179} (e)={murENatif179} ms, (c)+(d) natif={cdNatif179} ms = {(cdJuge179 > 0 && murCNatif179 >= 0 ? P179(cdNatif179 * 100.0 / cdJuge179) : "n/d")} % du (c)+(d) librairie, ratio (e) librairie/natif={(murENatif179 > 0 ? P179((double)murE179 / murENatif179) : "n/d")} ; répétition chaude librairie (c)={murCChaud179} (d)={murDChaud179} (e)={murEChaud179} ms ; presse-papiers seul chaud (c)={murCSeul179} (d)={murDSeul179} ms ; verdict seuils : {verdict179}");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex179)
            {
                ctx.Journal($"PIEGE179-SEC23 témoin interrompu ({ex179.GetType().Name} : {ex179.Message}) — verdict du scénario inchangé");
            }
            finally
            {
                chronoTemoin179.Stop();
                ctx.ExclureTempsJournalSeul(chronoTemoin179.ElapsedMilliseconds, "piège SEC-23 témoin natif + répétitions chaudes (push 179)");
            }
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
    }
}

// =====================================================================
// SEC-24 — AllowXamlPaste=true restaure le collage XAML
// =====================================================================
public sealed class Sec24AllowXamlPaste : ScenarioBase
{
    public override string Id => "SEC-24";
    public override string Groupe => "Sécurité";
    public override string Titre => "AllowXamlPaste=true : le XAML colle (base restaurée)";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "AllowXamlPaste=true : fragment XAML gras collé avec sa mise en forme, XamlPackage réel collé ; " +
        "retour à faux : le même fragment est de nouveau refusé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            (RichTextBoxCustom rtb, Controls.RichTextBox interne) =
                await SecEAide.CreerAsync(ctx, "DEBUT");
            rtb.AllowXamlPaste = true;

            var xaml = new DataObject();
            xaml.SetData(DataFormats.Xaml, SecEAide.XamlGras);
            await SecEAide.PoserPressePapiersAsync(ctx, xaml);
            interne.Paste();
            await ctx.PomperAsync();
            List<string> gras = SecEAide.RunsGras(interne.Document);
            ctx.Journal($"Runs gras après collage XAML autorisé : [{string.Join(", ", gras)}]");
            ctx.Verifier(SecEAide.TexteNormalise(rtb).Contains("GRAS-XAML"),
                "AllowXamlPaste : le texte XAML doit coller.");
            ctx.Verifier(gras.Any(g => g.Contains("GRAS-XAML")),
                "AllowXamlPaste : le Run gras XAML doit être présent.");

            var paquet = new DataObject();
            paquet.SetData(DataFormats.XamlPackage, SecEAide.PaquetGras("PAQUET-GRAS"));
            await SecEAide.PoserPressePapiersAsync(ctx, paquet);
            interne.Paste();
            await ctx.PomperAsync();
            ctx.Verifier(SecEAide.TexteNormalise(rtb).Contains("PAQUET-GRAS"),
                "AllowXamlPaste : le XamlPackage doit coller.");

            rtb.AllowXamlPaste = false;
            string avant = SecEAide.TexteNormalise(rtb);
            await SecEAide.PoserPressePapiersAsync(ctx, xaml);
            interne.Paste();
            await ctx.PomperAsync();
            ctx.VerifierEgal(avant, SecEAide.TexteNormalise(rtb),
                "Retour à AllowXamlPaste=false : le XAML est de nouveau refusé");
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
    }
}

// =====================================================================
// SEC-25 — Plafonds de taille : géants refusés, 1M accepté
// =====================================================================
// Écouteur Trace du filet SEC-25 : compte les
// TraceWarning de refus plain (observabilité).
internal sealed class EcouteurTraceSec25 : System.Diagnostics.TraceListener
{
    public int Avertissements;
    public override void Write(string? message) { }
    public override void WriteLine(string? message) { }
    public override void TraceEvent(System.Diagnostics.TraceEventCache? eventCache, string source,
        System.Diagnostics.TraceEventType eventType, int id, string? format, params object?[]? args)
    {
        if (eventType == System.Diagnostics.TraceEventType.Warning) Avertissements++;
    }
}

public sealed class Sec25PlafondsCollage : ScenarioBase
{
    public override string Id => "SEC-25";
    public override string Groupe => "Sécurité";
    public override string Titre => "Plafonds de collage : texte/RTF géants refusés sans gel";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Texte de 10 000 001 caractères (plafond + 1) : refusé vite, document borné. RTF de 20 000 001 " +
        "caractères + texte : repli texte brut. Texte de 1 000 000 caractères : accepté (borne exacte " +
        "prouvée en console, TestsPastePolicy). Événement PasteRefused (nouveau v59) : levé exactement " +
        "une fois par refus entier (raison et tailles vérifiées), jamais sur un collage accepté, un " +
        "repli assaini ou la troncature native d'un champ plain.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Audit SeuilLentMs 2026-12-06 : refus du texte
    // 10M+1 mesuré 0-21 ms (plafond avant parse) ; collage
    // accepté de 1M mesuré 1 181-2 084 ms (dominant :
    // insertion + layout de 1M de caractères) ; total max
    // 4 103 ms. Le solde (RTF géant, surfaces secondaires)
    // est nommé par les chronos ci-dessous. Seuil 60 000
    // sans mesure à l'appui (×15 le max) : signalé,
    // conservé comme garde.
    public override long SeuilLentMs => 60000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            (RichTextBoxCustom rtb, Controls.RichTextBox interne) =
                await SecEAide.CreerAsync(ctx, "DEBUT");
            string avant = SecEAide.TexteNormalise(rtb);

            // PasteRefused (nouveau v59) : exactement un
            // événement par refus entier, aucun sur un
            // collage accepté ou un repli assaini.
            var refusEvenements = new List<PasteRefusedEventArgs>();
            rtb.PasteRefused += (s, e) => refusEvenements.Add(e);

            var geant = new DataObject();
            geant.SetData(DataFormats.UnicodeText, new string('a', 10_000_001));
            await SecEAide.PoserPressePapiersAsync(ctx, geant);
            long duree = ctx.Chronometrer("Collage texte 10M+1 (refus attendu)",
                () => interne.Paste());
            await ctx.PomperAsync();
            ctx.Journal($"Texte géant : refus en {duree} ms, longueur document {SecEAide.TexteNormalise(rtb).Length}");
            ctx.VerifierEgal(avant, SecEAide.TexteNormalise(rtb),
                "Texte géant : document borné, rien collé");
            ctx.Verifier(duree < 10000,
                $"Texte géant : refus trop lent ({duree} ms), gel suspect.");
            ctx.VerifierEgal(1, refusEvenements.Count,
                "Texte géant : PasteRefused attendu exactement une fois");
            ctx.Verifier(refusEvenements[0].Reason == PasteRefusedReason.GlobalLimit
                && refusEvenements[0].AttemptedLength == 10_000_001
                && refusEvenements[0].Capacity == 10_000_000
                && !refusEvenements[0].IsDragDrop,
                $"Texte géant : détail PasteRefused inattendu ({refusEvenements[0].Reason}, {refusEvenements[0].AttemptedLength}, {refusEvenements[0].Capacity})");

            var rtfGeant = new DataObject();
            rtfGeant.SetData(DataFormats.Rtf,
                "{\\rtf1\\ansi " + new string('b', 20_000_001) + "}");
            rtfGeant.SetData(DataFormats.UnicodeText, "repli-texte");
            await SecEAide.PoserPressePapiersAsync(ctx, rtfGeant);
            interne.Paste();
            await ctx.PomperAsync();
            string apresRtf = SecEAide.TexteNormalise(rtb);
            ChronoAudit("Refus texte 10M+1 (chrono fin ci-dessus)");
            ctx.Journal($"RTF géant : longueur document {apresRtf.Length}, repli présent : {apresRtf.Contains("repli-texte")}");
            ctx.Verifier(apresRtf.Contains("repli-texte"),
                "RTF géant : repli sur le texte brut attendu.");
            ctx.Verifier(!apresRtf.Contains("bbbb"),
                "RTF géant : le contenu RTF ne doit pas entrer.");
            ctx.Verifier(apresRtf.Length < avant.Length + 100,
                "RTF géant : document borné.");
            ctx.VerifierEgal(1, refusEvenements.Count,
                "RTF géant : le repli assaini ne doit pas lever PasteRefused");

            int longueurAvant = rtb.Text.Length;
            var mega = new DataObject();
            mega.SetData(DataFormats.UnicodeText, new string('c', 1_000_000));
            await SecEAide.PoserPressePapiersAsync(ctx, mega);
            long dureeMega = await ctx.ChronometrerAsync("Collage texte 1M (accepté)",
                async () =>
                {
                    interne.Paste();
                    await ctx.PomperAsync();
                });
            ctx.Journal($"1M accepté : Text {rtb.Text.Length} caractères (+{rtb.Text.Length - longueurAvant}), {dureeMega} ms");
            ctx.VerifierEgal(longueurAvant + 1_000_000, rtb.Text.Length,
                "Texte 1M : doit coller intégralement");
            ctx.VerifierEgal(1, refusEvenements.Count,
                "Texte 1M accepté : aucun PasteRefused attendu");

            // XAML seul (AllowXamlPaste=false) : refus entier
            // FormatRefused, document inchangé.
            string texteAvantXaml = SecEAide.TexteNormalise(rtb);
            var xamlSeul = new DataObject();
            xamlSeul.SetData(DataFormats.Xaml, SecEAide.XamlHostile);
            await SecEAide.PoserPressePapiersAsync(ctx, xamlSeul);
            interne.Paste();
            await ctx.PomperAsync();
            ctx.VerifierEgal(texteAvantXaml, SecEAide.TexteNormalise(rtb),
                "XAML seul : document modifié malgré le refus");
            ctx.VerifierEgal(2, refusEvenements.Count,
                "XAML seul : PasteRefused attendu exactement une fois");
            ctx.Verifier(refusEvenements[1].Reason == PasteRefusedReason.FormatRefused,
                $"XAML seul : raison {refusEvenements[1].Reason}, attendu FormatRefused");

            ChronoAudit("RTF géant + collage 1M accepté (chrono fin ci-dessus)");
            // Surfaces plain secondaires (2026-12-05, famille
            // TPL-10) : le Pasting de la partie éditable de la
            // combo taille bouillonne jusqu'au RichTextBoxCustom,
            // où AdjustEventSource a remplacé Source par le
            // contrôle — le plafond lu sur e.Source ne
            // s'appliquait jamais. Collage > plafond refusé.
            Controls.ComboBox? comboTaille = rtb.Template.FindName("PART_ComboTaille", rtb) as Controls.ComboBox;
            ctx.Verifier(comboTaille != null, "Combo taille introuvable");
            comboTaille!.ApplyTemplate();
            var champTaille = comboTaille.Template.FindName("PART_EditableTextBox", comboTaille) as Controls.TextBox;
            ctx.Verifier(champTaille != null, "Partie éditable de la combo taille introuvable");
            string tailleAvant = champTaille!.Text;
            // Piège PIEGE-SEC25 (2026-12-09, étendu 2026-12-10
            // après récurrence locale au collage de 11 :
            // tronqué f×10 au lieu du refus entier, garde
            // arithmétiquement incapable d'accepter — résultat
            // = 10 + 11 − sélection ≤ 10 vaut toujours > 10).
            // Lectures journal-seul avant/après chaque collage
            // combo, seuils pré-enregistrés :
            // H-A partie détachée : memePartie=False ou
            //   arbreConnecte=False au collage fautif (le
            //   Pasting ne bouillonne plus jusqu'au
            //   RichTextBoxCustom) ;
            // H-B Pasting jamais levé sur la partie :
            //   pastingPartie inchangé pendant que le texte
            //   change (Paste() contourne le chemin TextEditor,
            //   route focus à nommer) ;
            // H-C Pasting levé sur la partie mais garde non
            //   atteinte : pastingPartie +1, refus inchangé,
            //   memePartie=True, arbreConnecte=True (bouillonnement
            //   rompu = défaut librairie candidat) ;
            // H-D garde atteinte mais calcul acceptant :
            //   pastingPartie +1, refus inchangé, et les
            //   lectures (maxLen, sélection, longueur presse-
            //   papiers) donnent un résultat ≤ maxLen ;
            // H-E presse-papiers substitué/contenu : seq
            //   changée entre pose et collage, ou relecture
            //   non conforme (longueur/extrait) ;
            // H-F frappe réelle : textChanged delta >= 2 sur
            //   le collage fautif (un collage = 1 bloc de
            //   changement ; une frappe tronquée = 1 par
            //   caractère accepté) ;
            // H-G focus perdu : champFocalise=False au
            //   collage fautif (à croiser avec H-B/H-C).
            // Aucun Focus reposé, aucune pose changée :
            // durcir avant de nommer la route masquerait la
            // preuve. Assertions et plafonds inchangés.
            int changementsTexte = 0;
            int pastingPartie = 0;
            champTaille.TextChanged += (_, _) => changementsTexte++;
            DataObject.AddPastingHandler(champTaille, (_, _) => pastingPartie++);
            void PiegeSec25(string etape)
            {
                var frais = comboTaille!.Template.FindName("PART_EditableTextBox", comboTaille) as Controls.TextBox;
                var comboFrais = rtb.Template.FindName("PART_ComboTaille", rtb) as Controls.ComboBox;
                bool arbreConnecte = false;
                DependencyObject? ancetre = champTaille;
                while (ancetre != null)
                {
                    if (ReferenceEquals(ancetre, rtb)) { arbreConnecte = true; break; }
                    ancetre = ancetre is Visual || ancetre is System.Windows.Media.Media3D.Visual3D
                        ? VisualTreeHelper.GetParent(ancetre)
                        : LogicalTreeHelper.GetParent(ancetre);
                }
                var (lisible, longueur, extrait, erreur) = SecEAide.RelirePressePapiers(DataFormats.UnicodeText);
                ctx.Journal($"PIEGE-SEC25 {etape} : focus=[{Keyboard.FocusedElement?.GetType().Name}] champFocalise={champTaille.IsKeyboardFocused} champCharge={champTaille.IsLoaded} sel={champTaille.SelectionStart}+{champTaille.SelectionLength} texteLen={champTaille.Text.Length} maxLen={champTaille.MaxLength} memePartie={ReferenceEquals(frais, champTaille)} memeCombo={ReferenceEquals(comboFrais, comboTaille)} arbreConnecte={arbreConnecte} refus={refusEvenements.Count} textChanged={changementsTexte} pastingPartie={pastingPartie} pressePapiers(lisible={lisible} longueur={longueur} extrait=[{extrait}] erreur=[{erreur}] seq={SecEAide.SequencePressePapiers()})");
            }
            var trop = new DataObject();
            trop.SetData(DataFormats.UnicodeText, new string('d', 1_000_001));
            await SecEAide.PoserPressePapiersAsync(ctx, trop);
            champTaille.Focus();
            PiegeSec25("avant collage trop");
            champTaille.Paste();
            await ctx.PomperAsync();
            PiegeSec25("apres collage trop");
            ctx.VerifierEgal(tailleAvant, champTaille.Text,
                "Combo taille : collage > plafond refusé (plafond surfaces plain)");
            ctx.VerifierEgal(3, refusEvenements.Count,
                "Combo taille : PasteRefused attendu sur le refus de capacité");
            ctx.Verifier(refusEvenements[2].Reason == PasteRefusedReason.FieldCapacity
                && refusEvenements[2].Capacity == 10,
                $"Combo taille : détail inattendu ({refusEvenements[2].Reason}, capacité {refusEvenements[2].Capacity})");

            // Capacité exacte + sélection partielle + refus
            // observable (re-vérification 2026-12-06) : la
            // combo taille a MaxLength=10. Collage de 10 =
            // accepté ; 11 = refusé en entier (pas tronqué) ;
            // sélection de 4 remplacée par 4 = accepté
            // (résultat 10), par 5 = refusé. Chaque refus
            // laisse un TraceWarning (observabilité : sans
            // lui, refus et presse-papiers vide sont
            // indiscernables pour le consommateur).
            var ecouteur = new EcouteurTraceSec25();
            System.Diagnostics.Trace.Listeners.Add(ecouteur);
            try
            {
                champTaille.Text = string.Empty;
                var dix = new DataObject();
                dix.SetData(DataFormats.UnicodeText, new string('e', 10));
                await SecEAide.PoserPressePapiersAsync(ctx, dix);
                champTaille.Focus();
                PiegeSec25("avant collage 10e");
                champTaille.Paste();
                await ctx.PomperAsync();
                PiegeSec25("apres collage 10e");
                ctx.VerifierEgal(new string('e', 10), champTaille.Text,
                    "Combo taille : collage de 10 (capacité exacte) accepté");
                ctx.VerifierEgal(3, refusEvenements.Count,
                    "Combo taille : le collage accepté ne lève pas PasteRefused");
                var onze = new DataObject();
                onze.SetData(DataFormats.UnicodeText, new string('f', 11));
                await SecEAide.PoserPressePapiersAsync(ctx, onze);
                champTaille.SelectAll();
                PiegeSec25("avant collage 11f");
                champTaille.Paste();
                await ctx.PomperAsync();
                PiegeSec25("apres collage 11f");
                ctx.VerifierEgal(new string('e', 10), champTaille.Text,
                    "Combo taille : collage de 11 sur sélection totale refusé en entier (résultat 11 > 10)");
                ctx.VerifierEgal(4, refusEvenements.Count,
                    "Combo taille : PasteRefused attendu sur le collage de 11");
                ctx.Verifier(refusEvenements[3].Reason == PasteRefusedReason.FieldCapacity
                    && refusEvenements[3].AttemptedLength == 11
                    && refusEvenements[3].Capacity == 10,
                    $"Combo taille : détail 11 inattendu ({refusEvenements[3].Reason}, {refusEvenements[3].AttemptedLength}, {refusEvenements[3].Capacity})");
                champTaille.Select(2, 4);
                var quatre = new DataObject();
                quatre.SetData(DataFormats.UnicodeText, "GGGG");
                await SecEAide.PoserPressePapiersAsync(ctx, quatre);
                PiegeSec25("avant collage GGGG");
                champTaille.Paste();
                await ctx.PomperAsync();
                PiegeSec25("apres collage GGGG");
                ctx.VerifierEgal("eeGGGGeeee", champTaille.Text,
                    "Combo taille : sélection de 4 remplacée par 4 acceptée (résultat 10)");
                champTaille.Select(2, 4);
                var cinq = new DataObject();
                cinq.SetData(DataFormats.UnicodeText, "HHHHH");
                await SecEAide.PoserPressePapiersAsync(ctx, cinq);
                PiegeSec25("avant collage HHHHH");
                champTaille.Paste();
                await ctx.PomperAsync();
                PiegeSec25("apres collage HHHHH");
                ctx.Verifier(champTaille.Text.Contains("GGGG") && !champTaille.Text.Contains("HHHHH"),
                    $"Combo taille : sélection de 4 remplacée par 5 refusée (résultat 11), texte [{champTaille.Text}]");
                ctx.VerifierEgal(5, refusEvenements.Count,
                    "Combo taille : PasteRefused attendu sur le remplacement par 5 (et aucun sur le 4 accepté)");
                ctx.Verifier(refusEvenements[4].Reason == PasteRefusedReason.FieldCapacity
                    && refusEvenements[4].AttemptedLength == 11
                    && refusEvenements[4].Capacity == 10,
                    $"Combo taille : détail 5 inattendu ({refusEvenements[4].Reason}, {refusEvenements[4].AttemptedLength}, {refusEvenements[4].Capacity})");
                ctx.Verifier(ecouteur.Avertissements >= 2,
                    $"Refus plain observables : {ecouteur.Avertissements} TraceWarning(s), attendu >= 2 (collages de 11 et de 5)");

                // Retours de ligne mono-ligne (re-vérification
                // 2026-12-06) : la mesure brute refusait
                // « ab\r\ncd » (6) sur un champ de 6/10 alors
                // que le natif retire les retours avant
                // MaxLength (efficace 4, résultat 10). Le filet
                // prouve l'absence de sur-refus et journalise
                // le filtrage natif réel.
                champTaille.Text = "123456";
                champTaille.CaretIndex = 6;
                var retours = new DataObject();
                retours.SetData(DataFormats.UnicodeText, "ab\r\ncd");
                await SecEAide.PoserPressePapiersAsync(ctx, retours);
                champTaille.Focus();
                PiegeSec25("avant collage retours");
                champTaille.Paste();
                await ctx.PomperAsync();
                PiegeSec25("apres collage retours");
                ctx.Journal($"Collage retours mono-ligne : texte [{champTaille.Text}] longueur {champTaille.Text.Length}");
                // Parité native prouvée au run 87032df : le
                // TextEditor mono-ligne insère la première
                // ligne seulement (« ab »), tronqué au retour
                // — « cd » n'entre pas. L'attente du filet
                // est donc le texte natif exact, sans refus
                // de notre garde (mesure efficace 4, résultat
                // 10 : accepté).
                ctx.VerifierEgal("123456ab", champTaille.Text,
                    "Combo taille : collage avec retours — première ligne insérée (parité native), pas de refus");
                ctx.VerifierEgal(5, refusEvenements.Count,
                    "Combo taille : le collage avec retours accepté ne lève pas PasteRefused");

                // Déplacement interne (re-vérification
                // 2026-12-06) : glisser la sélection dans le
                // même champ déduit la sélection source —
                // PreviewDrop synthétique Move avec le texte
                // de la sélection accepté, dépôt externe de
                // même longueur refusé.
                champTaille.Text = "0123456789";
                champTaille.Select(0, 5);
                var donneesMove = new DataObject();
                donneesMove.SetData(DataFormats.UnicodeText, "01234");
                // DragEventArgs n'a pas de constructeur public :
                // helper SecEAide (constructeur interne WPF).
                var argsMove = SecEAide.CreerDragEventArgs(donneesMove, champTaille,
                    new Point(1, 1), DragDropEffects.Move | DragDropEffects.Copy);
                argsMove.RoutedEvent = UIElement.PreviewDropEvent;
                argsMove.Effects = DragDropEffects.Move;
                champTaille.RaiseEvent(argsMove);
                await ctx.PomperAsync();
                ctx.Verifier(argsMove.Effects != DragDropEffects.None,
                    "Combo taille : déplacement interne refusé à tort (sélection source non déduite)");
                var donneesExterne = new DataObject();
                donneesExterne.SetData(DataFormats.UnicodeText, "ZZZZZ");
                var argsExterne = SecEAide.CreerDragEventArgs(donneesExterne, champTaille,
                    new Point(1, 1), DragDropEffects.Copy);
                argsExterne.RoutedEvent = UIElement.PreviewDropEvent;
                argsExterne.Effects = DragDropEffects.Copy;
                champTaille.RaiseEvent(argsExterne);
                await ctx.PomperAsync();
                ctx.Verifier(argsExterne.Effects == DragDropEffects.None,
                    "Combo taille : dépôt externe dépassant la capacité accepté (10 + 5 > 10)");
                ctx.VerifierEgal(6, refusEvenements.Count,
                    "Combo taille : PasteRefused attendu sur le dépôt externe (et aucun sur le déplacement interne)");
                ctx.Verifier(refusEvenements[5].IsDragDrop
                    && refusEvenements[5].Reason == PasteRefusedReason.FieldCapacity,
                    $"Combo taille : détail dépôt inattendu ({refusEvenements[5].Reason}, dépôt {refusEvenements[5].IsDragDrop})");
            }
            finally
            {
                System.Diagnostics.Trace.Listeners.Remove(ecouteur);
            }

            // Champ plain autonome (PasteRefused, nouveau
            // v59) : le refus du plafond global lève
            // l'événement sur le contrôle (GlobalLimit, une
            // fois) ; un collage accepté et la troncature
            // native à MaxLength (parité TextBox) ne lèvent
            // rien.
            var champPlain = new TextBoxCustom { Width = 260, MaxLength = 10 };
            var refusPlain = new List<PasteRefusedEventArgs>();
            champPlain.PasteRefused += (s, e) => refusPlain.Add(e);
            ctx.Zone.Children.Add(champPlain);
            await ctx.PomperAsync();
            champPlain.Focus();
            await SecEAide.PoserPressePapiersAsync(ctx, geant);
            champPlain.Paste();
            await ctx.PomperAsync();
            ctx.VerifierEgal(1, refusPlain.Count,
                "TextBox plain : refus global sans PasteRefused (ou levé plus d'une fois)");
            ctx.Verifier(refusPlain[0].Reason == PasteRefusedReason.GlobalLimit
                && refusPlain[0].AttemptedLength == 10_000_001
                && refusPlain[0].Capacity == 10_000_000
                && !refusPlain[0].IsDragDrop,
                $"TextBox plain : détail inattendu ({refusPlain[0].Reason}, {refusPlain[0].AttemptedLength}, {refusPlain[0].Capacity})");
            ctx.VerifierEgal(string.Empty, champPlain.Text,
                "TextBox plain : texte géant collé malgré le refus");
            var vingt = new DataObject();
            vingt.SetData(DataFormats.UnicodeText, new string('g', 20));
            await SecEAide.PoserPressePapiersAsync(ctx, vingt);
            champPlain.Paste();
            await ctx.PomperAsync();
            ctx.VerifierEgal(10, champPlain.Text.Length,
                "TextBox plain : troncature native à MaxLength attendue (parité TextBox)");
            ctx.VerifierEgal(1, refusPlain.Count,
                "TextBox plain : la troncature native ne doit pas lever PasteRefused");
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// SEC-26 — Dépôt : XAML refusé/réduit, RTF de base, sélection protégée
// =====================================================================
public sealed class Sec26DepotXaml : ScenarioBase
{
    public override string Id => "SEC-26";
    public override string Groupe => "Sécurité";
    public override string Titre => "Dépôt : XAML refusé ou réduit au sûr, RTF de base";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Événements DragDrop routés réels : XAML seul refusé dès PreviewDragOver (Effects=None) ; " +
        "XAML + texte déposé au point de dépôt en texte pur (aucun Button) ; RTF sans XAML déposé " +
        "avec son gras (base) ; dépôt géant refusé en PreviewDrop sans perdre la sélection source.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        (RichTextBoxCustom rtb, Controls.RichTextBox interne) =
            await SecEAide.CreerAsync(ctx, "DEBUT-FIN");
        string avant = SecEAide.TexteNormalise(rtb);
        var pointDebut = new Point(4, 4);

        // A. XAML seul : refusé dès le survol.
        var xamlSeul = new DataObject();
        xamlSeul.SetData(DataFormats.Xaml, SecEAide.XamlHostile);
        DragEventArgs survol = SecEAide.LeverDepot(
            interne, DragDrop.PreviewDragOverEvent, xamlSeul, pointDebut);
        ctx.Journal($"XAML seul PreviewDragOver : Handled={survol.Handled}, Effects={survol.Effects}");
        ctx.Verifier(survol.Handled && survol.Effects == DragDropEffects.None,
            "Dépôt XAML seul : PreviewDragOver doit refuser (Effects=None).");
        DragEventArgs depotRefuse = SecEAide.LeverDepot(
            interne, DragDrop.PreviewDropEvent, xamlSeul, pointDebut);
        ctx.Verifier(depotRefuse.Handled && depotRefuse.Effects == DragDropEffects.None,
            "Dépôt XAML seul : PreviewDrop doit refuser.");
        await ctx.PomperAsync();
        ctx.VerifierEgal(avant, SecEAide.TexteNormalise(rtb),
            "Dépôt XAML seul : document inchangé");
        ctx.Verifier(!SecEAide.ContientBoutonPwn(ctx),
            "Dépôt XAML seul : Button pwn instancié !");

        // B. XAML + texte : déposé en texte pur au point de dépôt.
        var mixte = new DataObject();
        mixte.SetData(DataFormats.Xaml, SecEAide.XamlHostile);
        mixte.SetData(DataFormats.UnicodeText, "déposé-sûr");
        DragEventArgs survolMixte = SecEAide.LeverDepot(
            interne, DragDrop.PreviewDragOverEvent, mixte, pointDebut);
        ctx.Verifier(!survolMixte.Handled,
            "Dépôt mixte : la garde Preview laisse le TextEditor décider (assainissement au Pasting).");
        DragEventArgs avantDepot = SecEAide.LeverDepot(
            interne, DragDrop.PreviewDropEvent, mixte, pointDebut);
        ctx.Verifier(!avantDepot.Handled, "Dépôt mixte : PreviewDrop laisse passer.");
        SecEAide.LeverDepot(interne, DragDrop.DropEvent, mixte, pointDebut);
        await ctx.PomperAsync();
        string apresMixte = SecEAide.TexteNormalise(rtb);
        ctx.Journal($"Dépôt mixte : texte [{apresMixte}]");
        ctx.Verifier(apresMixte.Contains("déposé-sûr"),
            "Dépôt mixte : le texte sûr doit être déposé.");
        ctx.Verifier(apresMixte.IndexOf("déposé-sûr", StringComparison.Ordinal)
            < apresMixte.IndexOf("DEBUT", StringComparison.Ordinal),
            "Dépôt mixte : insertion au point de dépôt (début du document).");
        ctx.Verifier(!apresMixte.Contains("XAML-SECRET") && !SecEAide.ContientBoutonPwn(ctx),
            "Dépôt mixte : aucun XAML ne doit entrer.");

        // C. RTF sans XAML : comportement de base (gras conservé).
        var rtf = new DataObject();
        rtf.SetData(DataFormats.Rtf, SecEAide.RtfGras("déposé-gras"));
        rtf.SetData(DataFormats.UnicodeText, "déposé-gras");
        SecEAide.LeverDepot(interne, DragDrop.DropEvent, rtf, pointDebut);
        await ctx.PomperAsync();
        List<string> gras = SecEAide.RunsGras(interne.Document);
        ctx.Journal($"Dépôt RTF : Runs gras [{string.Join(", ", gras)}]");
        ctx.Verifier(SecEAide.TexteNormalise(rtb).Contains("déposé-gras"),
            "Dépôt RTF : le texte doit être déposé.");
        ctx.Verifier(gras.Any(g => g.Contains("déposé-gras")),
            "Dépôt RTF sans XAML : mise en forme de base conservée.");

        // D. Dépôt géant refusé : la sélection source survit
        // (le TextEditor efface la source avant _DoPaste ; la
        // garde PreviewDrop empêche cette perte).
        string avantGeant = SecEAide.TexteNormalise(rtb);
        interne.Selection.Select(
            interne.Document.ContentStart, interne.Document.ContentEnd);
        var geant = new DataObject();
        geant.SetData(DataFormats.UnicodeText, new string('g', 10_000_001));
        DragEventArgs depotGeant = SecEAide.LeverDepot(
            interne, DragDrop.PreviewDropEvent, geant, pointDebut,
            DragDropEffects.Move);
        ctx.Verifier(depotGeant.Handled && depotGeant.Effects == DragDropEffects.None,
            "Dépôt géant : PreviewDrop doit refuser.");
        await ctx.PomperAsync();
        ctx.VerifierEgal(avantGeant, SecEAide.TexteNormalise(rtb),
            "Dépôt géant refusé : sélection source intacte (aucune perte)");
    }
}

// =====================================================================
// SEC-27 — Repli natif, RTF hostile, RichTextBox imbriqué (audit B)
// =====================================================================
public sealed class Sec27RepliEtRtfHostile : ScenarioBase
{
    public override string Id => "SEC-27";
    public override string Groupe => "Sécurité";
    public override string Titre => "Repli natif contenu, RTF hostile refusé, imbriqué assaini";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Audit B (2026-12-05). A : AllowXamlPaste=true, XamlPackage invalide + Xaml géant refusé " +
        "par plafond + texte — le repli natif de PasteContentData reviendrait à l'objet source et " +
        "collerait le Xaml géant ; l'insertion manuelle assainie doit coller le texte seul. " +
        "B : RTF INCLUDEPICTURE (image distante téléchargée au collage par WPF) refusé, repli texte, " +
        "aucune image. C : RTF PNG 50000x50000 (en-tête seul) refusé, repli texte. " +
        "D : collage XAML hostile dans un RichTextBox imbriqué d'un Document externe — politique " +
        "complète, texte seul, aucun Button. " +
        "E : RTF \\wmetafile placeable sous le plafond pixels (décision D2) — accepté, texte RTF " +
        "et image collés. F : RTF \\object — refusé, repli texte.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 17-2 184 ms (sections A-F : repli natif,
    // INCLUDEPICTURE, PNG bombe, imbriqué, metafile,
    // object). Dominant à nommer au prochain run : chronos
    // par section ajoutés ci-dessous. Seuil 60 000 sans
    // mesure à l'appui (×27 le max) : signalé à l'audit,
    // conservé comme garde (les refus sont bornés par les
    // plafonds avant tout décodage).
    public override long SeuilLentMs => 60000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            (RichTextBoxCustom rtb, Controls.RichTextBox interne) =
                await SecEAide.CreerAsync(ctx, "DEBUT");

            // A. Repli natif : paquet invalide retenu (borné),
            // Xaml géant refusé, texte borné. Sans le correctif,
            // l'échec du paquet ressuscitait le Xaml géant.
            rtb.AllowXamlPaste = true;
            string xamlGeant = SecEAide.XamlHostile.Replace(
                "</Section>", "<!--" + new string('x', 20_000_001) + "--></Section>");
            var repli = new DataObject();
            repli.SetData(DataFormats.XamlPackage,
                new MemoryStream(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
            repli.SetData(DataFormats.Xaml, xamlGeant);
            repli.SetData(DataFormats.UnicodeText, "repli-sûr");
            await SecEAide.PoserPressePapiersAsync(ctx, repli);
            interne.Paste();
            await ctx.PomperAsync();
            string apresRepli = SecEAide.TexteNormalise(rtb);
            ctx.Journal($"Repli natif : texte [{apresRepli[..Math.Min(80, apresRepli.Length)]}...], longueur {apresRepli.Length}");
            ctx.Verifier(apresRepli.Contains("repli-sûr"),
                "Repli natif : le texte borné doit coller (insertion assainie).");
            ctx.Verifier(!apresRepli.Contains("XAML-SECRET") && !SecEAide.ContientBoutonPwn(ctx),
                "Repli natif : le Xaml géant refusé ne doit pas ressusciter.");
            ctx.Verifier(apresRepli.Length < 1000,
                "Repli natif : document borné.");
            rtb.AllowXamlPaste = false;

            ChronoAudit("A. Repli natif (paquet invalide + Xaml géant)");
            // B. INCLUDEPICTURE : le RTF est refusé, repli texte,
            // aucune image (donc aucun téléchargement).
            var include = new DataObject();
            include.SetData(DataFormats.Rtf,
                "{\\rtf1\\ansi {\\field{\\*\\fldinst INCLUDEPICTURE \"http://127.0.0.1:9/x.png\"}" +
                "{\\fldrslt {\\pict\\pngblip 89504E470D0A1A0A0000000D494844520000000100000001}}}} visible}");
            include.SetData(DataFormats.UnicodeText, "repli-include");
            await SecEAide.PoserPressePapiersAsync(ctx, include);
            interne.Paste();
            await ctx.PomperAsync();
            string apresInclude = SecEAide.TexteNormalise(rtb);
            ctx.Verifier(apresInclude.Contains("repli-include"),
                "INCLUDEPICTURE : repli texte attendu.");
            ctx.Verifier(!SecEAide.ContientImage(interne.Document),
                "INCLUDEPICTURE : aucune image ne doit entrer (aucun téléchargement).");

            ChronoAudit("B. INCLUDEPICTURE refusé");
            // C. PNG bombe : en-tête 50000x50000, données tronquées.
            var bombe = new DataObject();
            bombe.SetData(DataFormats.Rtf,
                "{\\rtf1\\ansi {\\pict\\pngblip 89504E470D0A1A0A0000000D494844520000C3500000C350}}");
            bombe.SetData(DataFormats.UnicodeText, "repli-bombe");
            await SecEAide.PoserPressePapiersAsync(ctx, bombe);
            interne.Paste();
            await ctx.PomperAsync();
            string apresBombe = SecEAide.TexteNormalise(rtb);
            ctx.Verifier(apresBombe.Contains("repli-bombe"),
                "PNG bombe : repli texte attendu.");
            ctx.Verifier(!SecEAide.ContientImage(interne.Document),
                "PNG bombe : aucune image ne doit entrer.");

            ChronoAudit("C. PNG bombe refusé");
            // D. RichTextBox imbriqué dans un Document externe :
            // même politique complète que l'éditeur principal.
            var imbrique = new Controls.RichTextBox { Width = 200, Height = 60 };
            rtb.Document = new FlowDocument(new Paragraph(
                new InlineUIContainer(imbrique)));
            await ctx.PomperAsync();
            var hostile = new DataObject();
            hostile.SetData(DataFormats.Xaml, SecEAide.XamlHostile);
            hostile.SetData(DataFormats.UnicodeText, "imbriqué-sûr");
            await SecEAide.PoserPressePapiersAsync(ctx, hostile);
            imbrique.Paste();
            await ctx.PomperAsync();
            string texteImbrique = TxtAide.TexteDocument(imbrique.Document);
            ctx.Journal($"Imbriqué : texte [{texteImbrique.Trim()}]");
            ctx.Verifier(texteImbrique.Contains("imbriqué-sûr"),
                "Imbriqué : le texte sûr doit coller.");
            ctx.Verifier(!texteImbrique.Contains("XAML-SECRET")
                && !SecEAide.ContientBoutonPwn(ctx),
                "Imbriqué : aucun XAML ne doit entrer dans le RichTextBox imbriqué.");

            ChronoAudit("D. RichTextBox imbriqué");
            // E. \\wmetafile sous le plafond (décision D2,
            // 2026-12-05) : en-tête placeable 1440x1440 à
            // 1440/inch = 96x96 DIP, rectangle WMF minimal.
            // Avant D2, la garde refusait tout \\wmetafile
            // hors AllowXamlPaste et la copie d'image Word/WPF
            // via RTF retombait en texte.
            var metafile = new DataObject();
            metafile.SetData(DataFormats.Rtf,
                "{\\rtf1\\ansi avant {\\pict\\wmetafile8\\picwgoal1440\\pichgoal1440 " +
                "D7CDC69A000000000000A005A005A00500000000B152" +
                "010009000003130000000000070000000000" +
                "070000001B046400640000000000030000000000} metafile-ok}");
            metafile.SetData(DataFormats.UnicodeText, "repli-metafile");
            // Piège PIEGE-SEC27 (2026-12-09, journal-seul) :
            // séquence presse-papiers et relecture RTF avant
            // collage — un écart de seq ou une relecture sans
            // wmetafile nomme la contention/écriture externe
            // (mécanisme du local 146) ; seq stable + relecture
            // conforme + repli quand même = rouvrirait la
            // lecture librairie. Aucun Focus reposé.
            ctx.Journal($"PIEGE-SEC27 avant pose : seq={SecEAide.SequencePressePapiers()} focus=[{Keyboard.FocusedElement?.GetType().Name}] interneFocalise={interne.IsKeyboardFocused}");
            await SecEAide.PoserPressePapiersAsync(ctx, metafile);
            var (rtfLisible, rtfLongueur, rtfExtrait, rtfErreur) = SecEAide.RelirePressePapiers(DataFormats.Rtf);
            ctx.Journal($"PIEGE-SEC27 avant collage : seq={SecEAide.SequencePressePapiers()} interneFocalise={interne.IsKeyboardFocused} rtf(lisible={rtfLisible} longueur={rtfLongueur} extrait=[{rtfExtrait}] erreur=[{rtfErreur}])");
            interne.Paste();
            await ctx.PomperAsync();
            string apresMetafile = SecEAide.TexteNormalise(rtb);
            ctx.Journal($"Metafile : texte [{apresMetafile[..Math.Min(80, apresMetafile.Length)]}...], image {SecEAide.ContientImage(interne.Document)}");
            ctx.Verifier(apresMetafile.Contains("metafile-ok"),
                "\\wmetafile sous plafond : le texte RTF doit coller (pas le repli).");
            ctx.Verifier(!apresMetafile.Contains("repli-metafile"),
                "\\wmetafile sous plafond : le repli texte ne doit pas gagner.");
            ctx.Verifier(SecEAide.ContientImage(interne.Document),
                "\\wmetafile sous plafond : l'image doit entrer.");

            ChronoAudit("E. wmetafile sous plafond");
            // F. \\object : toujours refusé (objet OLE), repli
            // texte, le texte du RTF ne colle pas.
            var objet = new DataObject();
            objet.SetData(DataFormats.Rtf,
                "{\\rtf1\\ansi {\\object\\objemb\\objclass Excel.Sheet.12 " +
                "{\\*\\objdata 0105000002000000}} objet-interdit}");
            objet.SetData(DataFormats.UnicodeText, "repli-objet");
            await SecEAide.PoserPressePapiersAsync(ctx, objet);
            interne.Paste();
            await ctx.PomperAsync();
            string apresObjet = SecEAide.TexteNormalise(rtb);
            ctx.Verifier(apresObjet.Contains("repli-objet"),
                "\\object : repli texte attendu.");
            ctx.Verifier(!apresObjet.Contains("objet-interdit"),
                "\\object : le texte du RTF refusé ne doit pas coller.");
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// SEC-40 — PasteRefused : mesure différée désarmée par édition
// intercalée, handler consommateur qui lève (re-vérification
// adverse 2026-12-06)
// =====================================================================
public sealed class Sec40PasteRefusedRobuste : ScenarioBase
{
    public override string Id => "SEC-40";
    public override string Groupe => "Sécurité";
    public override string Titre => "PasteRefused : édition intercalée survit, handler qui lève ne casse rien";
    public override string Controle => "RichTextBoxCustom, TextBoxCustom";
    public override string Description =>
        "Re-vérification adverse 2026-12-06 + pré-refus borne inférieure + phases A2/B redimensionnées " +
        "(SEC-40, évidences terrain Samuel : gel après InnerBox_SelectionChanged sur 11M, puis journal " +
        "arrêté au démarrage de A2 — l'insertion de 10,5M de caractères / 500 000 paragraphes gelait " +
        "l'application : fusion quadratique de notre carte des bords dans TextChanged, puis formatage " +
        "PTS natif du curseur). A1 : RTF de 11 000 000 de 'a' (borne 11M > plafond 10M) pré-refusé avant " +
        "insertion — un PasteRefused GlobalLimit, le X intercalé survit, compteurs bornés, durée bornée. " +
        "A2/B à plafond réduit (MaxPasteTextChars = 100 000) : RTF \\par-lourd de 4 762 paragraphes " +
        "(borne 100 000 = plafond, réel inséré 100 002 : la fenêtre borne <= plafond < réel ne vaut plus " +
        "que 2 caractères après le resserrement \\par = 2k-2, la mesure détachée laisse passer et la " +
        "mesure différée tranche). A2 + édition intercalée : mesure désarmée, collage conservé, aucun " +
        "refus. B sans intercalation : Undo + exactement un PasteRefused GlobalLimit. A3 : RTF " +
        "\\tab-lourd (borne 0, réel 110 000 tabulations) refusé par la mesure détachée avant insertion " +
        "— aucun formatage payé. A4 : 33 000 paragraphes sous le plafond conservés, fusion de carte " +
        "linéaire (chrono borné). C : handler PasteRefused qui lève InvalidOperationException " +
        "(TextBoxCustom sur-capacité, RichTextBox RTF \\object seul) : aucune exception ne sort de " +
        "Paste(), contenu inchangé, handler appelé.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(300);
    // Coût dominant : formatage PTS natif des phases à
    // plafond réduit (~100 000 caractères, ~1,5-3 s machine
    // en forme à l'échelle MAX-04) + parse RTF de A1 (scan
    // de borne seulement, 232 ms mesurés). Seuils par phase
    // absolus de 30 000 ms (audit plafonds 2026-12-07 :
    // base du 2026-12-06 inchangée, × facteur retiré).
    public override long SeuilLentMs => 90000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            string rtf11M = "{\\rtf1\\ansi\\deff0 " + new string('a', 11_000_000) + "}";
            // RTF \par-lourd à plafond réduit (A2/B, plafond
            // d'instance 100 000) : 4 762 \par, 90 478
            // littéraux. Borne resserrée = 90 478 + 2x4762-2
            // = 100 000 = plafond (passe le pré-refus) ;
            // réel inséré = 90 478 + 2x4762 = 100 002 (la
            // fenêtre borne <= plafond < réel vaut 2
            // caractères, le -2 des fusions de paragraphes).
            // Le plafond d'estimation (100 002) déclenche la
            // mesure détachée, qui laisse passer (insertion
            // minimale estimée 100 000 <= plafond) ; la
            // mesure différée tranche. Segment final "c" non
            // vide : le compte ne dépend pas du sort du
            // segment vide final du convertisseur.
            string rtfParReduit = "{\\rtf1\\ansi\\deff0 "
                + string.Concat(Enumerable.Repeat(
                    new string('a', 19) + "\\par ", 4761))
                + new string('a', 18) + "\\par c}";
            // RTF \tab-lourd (A3) : borne 0 (\tab compté au
            // plafond d'estimation seulement), réel 110 000
            // tabulations : la mesure détachée refuse avant
            // insertion.
            string rtfTab = "{\\rtf1\\ansi\\deff0 "
                + string.Concat(Enumerable.Repeat("\\tab ", 110_000)) + "}";
            // RTF carte (A4) : 33 000 paragraphes d'un 'a',
            // réel inséré 99 000 <= plafond : conservé,
            // ~132 000 bords de carte fusionnés en linéaire.
            string rtfCarte = "{\\rtf1\\ansi\\deff0 "
                + string.Concat(Enumerable.Repeat("a\\par ", 33_000)) + "}";
            long seuilPhase = 30000;

            // ---- A1. Pré-refus : borne 11M > plafond, refusé
            // avant insertion (aucun formatage natif payé).
            var (rtbA1, interneA1) = await SecEAide.CreerAsync(ctx, "");
            int refusA1 = 0;
            PasteRefusedReason raisonA1 = default;
            int selectionsA1 = 0, textesA1 = 0;
            rtbA1.PasteRefused += (_, e) => { refusA1++; raisonA1 = e.Reason; };
            interneA1.SelectionChanged += (_, _) => selectionsA1++;
            interneA1.TextChanged += (_, _) => textesA1++;
            var donneesA1 = new DataObject();
            donneesA1.SetData(DataFormats.Rtf, rtf11M);
            await SecEAide.PoserPressePapiersAsync(ctx, donneesA1);
            ctx.Etape("SEC-40 A1 : collage RTF 11M pré-refusé + édition intercalée");
            long debutA1 = chronoAudit.ElapsedMilliseconds;
            interneA1.Paste();
            // Édition intercalée synchrone : elle survit dans le
            // document vide (le collage n'a jamais été inséré).
            TxtAide.InsererFin(interneA1, "X");
            await ctx.PomperSurveilleAsync("SEC-40 A1 : pompe");
            await ctx.PomperAsync();
            long dureeA1 = chronoAudit.ElapsedMilliseconds - debutA1;
            string texteA1 = new TextRange(interneA1.Document.ContentStart, interneA1.Document.ContentEnd).Text;
            ctx.Journal($"SEC-40 A1 : refus {refusA1} ({raisonA1}), SelectionChanged {selectionsA1}, TextChanged {textesA1}, durée {dureeA1} ms");
            Exiger(refusA1 == 1 && raisonA1 == PasteRefusedReason.GlobalLimit,
                $"A1 : refus {refusA1} raison {raisonA1}, attendu 1 GlobalLimit (pré-refus borne inférieure)");
            Exiger(texteA1.TrimEnd('\r', '\n').EndsWith("X", StringComparison.Ordinal),
                "A1 : le X intercalé a disparu");
            Exiger(texteA1.Length < 1000,
                $"A1 : longueur {texteA1.Length}, attendu document vide (rien inséré)");
            Exiger(selectionsA1 <= 20 && textesA1 <= 20,
                $"A1 : compteurs SelectionChanged {selectionsA1} / TextChanged {textesA1}, attendus bornés (<= 20, pas proportionnels au collage)");
            Exiger(dureeA1 < 120_000,
                $"A1 : durée {dureeA1} ms, attendu < 120 s (pré-refus sans formatage natif)");
            ctx.Zone.Children.Remove(rtbA1);
            ChronoAudit("A1 pré-refus borne inférieure");

            // ---- A2. Désarmement à plafond réduit : borne
            // = plafond, réel au-dessus de 2, mesure
            // détachée laisse passer, édition intercalée ->
            // mesure différée désarmée, collage conservé,
            // aucun refus.
            var (rtbA, interneA) = await SecEAide.CreerAsync(ctx, "");
            rtbA.MaxPasteTextChars = 100_000;
            int refusA = 0;
            int selectionsA = 0, textesA = 0;
            rtbA.PasteRefused += (_, _) => refusA++;
            interneA.SelectionChanged += (_, _) => selectionsA++;
            interneA.TextChanged += (_, _) => textesA++;
            var donneesA = new DataObject();
            donneesA.SetData(DataFormats.Rtf, rtfParReduit);
            await SecEAide.PoserPressePapiersAsync(ctx, donneesA);
            ctx.Etape("SEC-40 A2 : avant collage (plafond 100 000, RTF 4 762 paragraphes)");
            long debutA2 = chronoAudit.ElapsedMilliseconds;
            interneA.Paste();
            ctx.Journal($"SEC-40 A2 : après collage {chronoAudit.ElapsedMilliseconds - debutA2} ms (parse + insertion + formatage curseur)");
            ctx.Etape("SEC-40 A2 : édition intercalée");
            // Édition intercalée synchrone, avant le rappel
            // de la mesure différée.
            TxtAide.InsererFin(interneA, "X");
            ctx.Journal($"SEC-40 A2 : après édition {chronoAudit.ElapsedMilliseconds - debutA2} ms");
            // Replié avant les pompes : SEC-40 prouve la
            // mesure, pas le formatage de layout complet
            // (le formatage curseur du Paste est déjà payé
            // et journalisé ci-dessus ; à 100 000 caractères
            // il vaut ~1,5-3 s machine en forme).
            rtbA.Visibility = Visibility.Collapsed;
            ctx.Etape("SEC-40 A2 : mesure différée (pompes)");
            await ctx.PomperSurveilleAsync("SEC-40 A2 : pompe mesure");
            await ctx.PomperAsync();
            long dureeA2 = chronoAudit.ElapsedMilliseconds - debutA2;
            string texteA = new TextRange(interneA.Document.ContentStart, interneA.Document.ContentEnd).Text;
            ctx.Journal($"SEC-40 A2 : refus {refusA}, SelectionChanged {selectionsA}, TextChanged {textesA}, durée {dureeA2} ms");
            Exiger(texteA.TrimEnd('\r', '\n').EndsWith("X", StringComparison.Ordinal),
                "A2 : le X intercalé a disparu (la mesure différée a Undo() l'édition de l'utilisateur)");
            Exiger(texteA.Length >= 100_000,
                $"A2 : longueur {texteA.Length}, attendu >= 100 000 (collage conservé, réel 100 002 au-dessus du plafond)");
            Exiger(refusA == 0,
                $"A2 : {refusA} PasteRefused, attendu 0 (mesure désarmée par l'édition intercalée)");
            Exiger(selectionsA <= 20 && textesA <= 20,
                $"A2 : compteurs SelectionChanged {selectionsA} / TextChanged {textesA}, attendus bornés (<= 20, pas proportionnels aux 4 762 paragraphes)");
            Exiger(dureeA2 < seuilPhase,
                $"A2 : durée {dureeA2} ms, attendu < {seuilPhase} (plafond absolu 30000 ms ; coût dominant : formatage PTS de 100 000 caractères)");
            ctx.Zone.Children.Remove(rtbA);
            ChronoAudit("A2 édition intercalée");

            // ---- B. Contrôle : sans intercalation, Undo + 1 refus.
            var (rtbB, interneB) = await SecEAide.CreerAsync(ctx, "");
            rtbB.MaxPasteTextChars = 100_000;
            int refusB = 0;
            PasteRefusedReason raisonB = default;
            int selectionsB = 0, textesB = 0;
            rtbB.PasteRefused += (_, e) => { refusB++; raisonB = e.Reason; };
            interneB.SelectionChanged += (_, _) => selectionsB++;
            interneB.TextChanged += (_, _) => textesB++;
            var donneesB = new DataObject();
            donneesB.SetData(DataFormats.Rtf, rtfParReduit);
            await SecEAide.PoserPressePapiersAsync(ctx, donneesB);
            ctx.Etape("SEC-40 B : avant collage (plafond 100 000, sans intercalation)");
            long debutB = chronoAudit.ElapsedMilliseconds;
            interneB.Paste();
            ctx.Journal($"SEC-40 B : après collage {chronoAudit.ElapsedMilliseconds - debutB} ms");
            rtbB.Visibility = Visibility.Collapsed;
            ctx.Etape("SEC-40 B : mesure différée (pompes)");
            await ctx.PomperSurveilleAsync("SEC-40 B : pompe mesure");
            await ctx.PomperAsync();
            long dureeB = chronoAudit.ElapsedMilliseconds - debutB;
            string texteB = new TextRange(interneB.Document.ContentStart, interneB.Document.ContentEnd).Text;
            ctx.Journal($"SEC-40 B : refus {refusB} ({raisonB}), SelectionChanged {selectionsB}, TextChanged {textesB}, durée {dureeB} ms");
            Exiger(refusB == 1 && raisonB == PasteRefusedReason.GlobalLimit,
                $"B : refus {refusB} raison {raisonB}, attendu 1 GlobalLimit (le mécanisme tient)");
            Exiger(texteB.Length < 1000,
                $"B : longueur {texteB.Length}, attendu document vidé par Undo");
            Exiger(selectionsB <= 20 && textesB <= 20,
                $"B : compteurs SelectionChanged {selectionsB} / TextChanged {textesB}, attendus bornés (<= 20)");
            Exiger(dureeB < seuilPhase,
                $"B : durée {dureeB} ms, attendu < {seuilPhase} (plafond absolu 30000 ms ; mesure Normal avant formatage de layout)");
            ctx.Zone.Children.Remove(rtbB);
            ChronoAudit("B contrôle mesure différée");

            // ---- A3. Mesure détachée : borne 0 mais réel
            // 110 000 tabulations — refusé avant insertion,
            // aucun formatage payé (le Paste ne formate pas
            // 110 000 caractères : durée bornée par le parse
            // détaché).
            var (rtbA3, interneA3) = await SecEAide.CreerAsync(ctx, "");
            rtbA3.MaxPasteTextChars = 100_000;
            int refusA3 = 0;
            PasteRefusedReason raisonA3 = default;
            int selectionsA3 = 0, textesA3 = 0;
            rtbA3.PasteRefused += (_, e) => { refusA3++; raisonA3 = e.Reason; };
            interneA3.SelectionChanged += (_, _) => selectionsA3++;
            interneA3.TextChanged += (_, _) => textesA3++;
            var donneesA3 = new DataObject();
            donneesA3.SetData(DataFormats.Rtf, rtfTab);
            await SecEAide.PoserPressePapiersAsync(ctx, donneesA3);
            ctx.Etape("SEC-40 A3 : avant collage (RTF tab-lourd, mesure détachée attendue)");
            long debutA3 = chronoAudit.ElapsedMilliseconds;
            interneA3.Paste();
            ctx.Journal($"SEC-40 A3 : après collage {chronoAudit.ElapsedMilliseconds - debutA3} ms (refus détaché : parse sans formatage)");
            await ctx.PomperSurveilleAsync("SEC-40 A3 : pompe");
            await ctx.PomperAsync();
            long dureeA3 = chronoAudit.ElapsedMilliseconds - debutA3;
            string texteA3 = new TextRange(interneA3.Document.ContentStart, interneA3.Document.ContentEnd).Text;
            ctx.Journal($"SEC-40 A3 : refus {refusA3} ({raisonA3}), SelectionChanged {selectionsA3}, TextChanged {textesA3}, longueur {texteA3.Length}, durée {dureeA3} ms");
            Exiger(refusA3 == 1 && raisonA3 == PasteRefusedReason.GlobalLimit,
                $"A3 : refus {refusA3} raison {raisonA3}, attendu 1 GlobalLimit (mesure détachée : \\tab -> tabulation, réel 110 000 > plafond)");
            Exiger(texteA3.Length < 1000,
                $"A3 : longueur {texteA3.Length}, attendu document vide (rien inséré)");
            Exiger(selectionsA3 <= 20 && textesA3 <= 20,
                $"A3 : compteurs SelectionChanged {selectionsA3} / TextChanged {textesA3}, attendus bornés (<= 20)");
            Exiger(dureeA3 < seuilPhase,
                $"A3 : durée {dureeA3} ms, attendu < {seuilPhase} (plafond absolu 30000 ms ; parse détaché seul, aucun formatage)");
            ctx.Zone.Children.Remove(rtbA3);
            ChronoAudit("A3 mesure détachée");

            // ---- A4. Carte linéaire : 33 000 paragraphes
            // sous le plafond, conservés ; la fusion des
            // ~132 000 bords du splice est linéaire (filet
            // principal en console à 2 000 000 de bords).
            var (rtbA4, interneA4) = await SecEAide.CreerAsync(ctx, "");
            rtbA4.MaxPasteTextChars = 100_000;
            int refusA4 = 0;
            int selectionsA4 = 0, textesA4 = 0;
            rtbA4.PasteRefused += (_, _) => refusA4++;
            interneA4.SelectionChanged += (_, _) => selectionsA4++;
            interneA4.TextChanged += (_, _) => textesA4++;
            var donneesA4 = new DataObject();
            donneesA4.SetData(DataFormats.Rtf, rtfCarte);
            await SecEAide.PoserPressePapiersAsync(ctx, donneesA4);
            ctx.Etape("SEC-40 A4 : avant collage (33 000 paragraphes sous le plafond)");
            long debutA4 = chronoAudit.ElapsedMilliseconds;
            interneA4.Paste();
            ctx.Journal($"SEC-40 A4 : après collage {chronoAudit.ElapsedMilliseconds - debutA4} ms (insertion + splice + formatage curseur)");
            rtbA4.Visibility = Visibility.Collapsed;
            ctx.Etape("SEC-40 A4 : pompes");
            await ctx.PomperSurveilleAsync("SEC-40 A4 : pompe");
            await ctx.PomperAsync();
            long dureeA4 = chronoAudit.ElapsedMilliseconds - debutA4;
            string texteA4 = new TextRange(interneA4.Document.ContentStart, interneA4.Document.ContentEnd).Text;
            ctx.Journal($"SEC-40 A4 : refus {refusA4}, SelectionChanged {selectionsA4}, TextChanged {textesA4}, longueur {texteA4.Length}, durée {dureeA4} ms");
            Exiger(refusA4 == 0,
                $"A4 : {refusA4} PasteRefused, attendu 0 (réel 99 000 <= plafond)");
            Exiger(texteA4.Length >= 99_000,
                $"A4 : longueur {texteA4.Length}, attendu >= 99 000 (collage conservé)");
            Exiger(selectionsA4 <= 20 && textesA4 <= 20,
                $"A4 : compteurs SelectionChanged {selectionsA4} / TextChanged {textesA4}, attendus bornés (<= 20)");
            Exiger(dureeA4 < seuilPhase,
                $"A4 : durée {dureeA4} ms, attendu < {seuilPhase} (plafond absolu 30000 ms ; coût dominant : formatage PTS de 99 000 caractères ; fusion de carte linéaire prouvée en console)");
            ctx.Zone.Children.Remove(rtbA4);
            ChronoAudit("A4 carte linéaire");

            // ---- C. Handler qui lève : Paste() ne propage rien.
            var champ = new TextBoxCustom { Width = 260, MaxLength = 5, Text = "abc" };
            ctx.Zone.Children.Add(champ);
            await ctx.PomperAsync();
            int appelsChamp = 0;
            champ.PasteRefused += (_, _) =>
            {
                appelsChamp++;
                throw new InvalidOperationException("handler consommateur hostile");
            };
            // Véhicule GlobalLimit (verdict Samuel 2026-12-08
            // 19:03 : les champs plain tronquent à MaxLength,
            // le refus sur-capacité FieldCapacity n'existe plus
            // sur ce chemin ; le refus qui reste sur un champ
            // plain est le plafond global). Même intention :
            // handler qui lève, Paste() propre, texte inchangé.
            var donneesC = new DataObject();
            donneesC.SetData(DataFormats.UnicodeText, new string('z', 10_000_001));
            await SecEAide.PoserPressePapiersAsync(ctx, donneesC);
            champ.Focus();
            champ.CaretIndex = champ.Text.Length;
            Exception? exceptionChamp = null;
            try { champ.Paste(); }
            catch (Exception ex) { exceptionChamp = ex; }
            await ctx.PomperAsync();
            Exiger(exceptionChamp == null,
                $"C TextBox : exception sortie de Paste() ({exceptionChamp?.GetType().Name}) — un handler PasteRefused qui lève ne doit pas casser le geste");
            Exiger(appelsChamp == 1,
                $"C TextBox : handler appelé {appelsChamp} fois, attendu 1 (refus plafond global)");
            Exiger(champ.Text == "abc",
                $"C TextBox : texte « {champ.Text} », attendu « abc » inchangé");
            ctx.Zone.Children.Remove(champ);

            var (rtbC, interneC) = await SecEAide.CreerAsync(ctx, "initial");
            int appelsRtb = 0;
            rtbC.PasteRefused += (_, _) =>
            {
                appelsRtb++;
                throw new InvalidOperationException("handler consommateur hostile");
            };
            var donneesObjet = new DataObject();
            donneesObjet.SetData(DataFormats.Rtf,
                "{\\rtf1\\ansi {\\object\\objemb\\objclass Excel.Sheet.12 " +
                "{\\*\\objdata 0105000002000000}} objet-interdit}");
            await SecEAide.PoserPressePapiersAsync(ctx, donneesObjet);
            Exception? exceptionRtb = null;
            try { interneC.Paste(); }
            catch (Exception ex) { exceptionRtb = ex; }
            await ctx.PomperAsync();
            Exiger(exceptionRtb == null,
                $"C RichTextBox : exception sortie de Paste() ({exceptionRtb?.GetType().Name}) — un handler PasteRefused qui lève ne doit pas casser le geste");
            Exiger(appelsRtb >= 1,
                $"C RichTextBox : handler appelé {appelsRtb} fois, attendu >= 1 (RTF \\object refusé)");
            Exiger(SecEAide.TexteNormalise(rtbC) == "initial",
                $"C RichTextBox : texte « {SecEAide.TexteNormalise(rtbC)} », attendu « initial » inchangé");
            ctx.Zone.Children.Remove(rtbC);
            ChronoAudit("C handler qui lève");

            // ---- D. Arbitre borne (R-10, re-vérification
            // adverse 2026-12-07) : la borne RTF surcompte
            // le texte \pntextb sans item de numérotation
            // (réel 0) et les paires \'xx DBCS (2 octets =
            // 1 caractère) — le refus sur la seule borne
            // serait à tort ; la mesure détachée tranche.
            var (rtbD, interneD) = await SecEAide.CreerAsync(ctx, "");
            rtbD.MaxPasteTextChars = 3;
            int refusD = 0;
            rtbD.PasteRefused += (_, _) => refusD++;
            var donneesD = new DataObject();
            donneesD.SetData(DataFormats.Rtf,
                "{\\rtf1\\ansi\\deff0 {\\pntextb (}abc}");
            await SecEAide.PoserPressePapiersAsync(ctx, donneesD);
            interneD.Paste();
            await ctx.PomperSurveilleAsync("SEC-40 D : pompe pntextb");
            await ctx.PomperAsync();
            string texteD = new TextRange(interneD.Document.ContentStart, interneD.Document.ContentEnd).Text;
            Exiger(refusD == 0 && texteD.Contains("abc"),
                $"D pntextb : refus {refusD}, texte « {texteD.Trim()} », attendu accepté « abc » (borne 4 > plafond 3, réel 3)");
            // DBCS : 2 caractères japonais en \'xx (borne 4,
            // réel 2) sous plafond 2 — accepté, ou refus
            // propre sans texte partiel si le convertisseur
            // ne décode pas la paire DBCS.
            rtbD.MaxPasteTextChars = 2;
            var donneesD2 = new DataObject();
            donneesD2.SetData(DataFormats.Rtf,
                "{\\rtf1\\ansi\\ansicpg932\\deff0 \\'82\\'a0\\'82\\'a2}");
            await SecEAide.PoserPressePapiersAsync(ctx, donneesD2);
            interneD.SelectAll();
            interneD.Paste();
            await ctx.PomperSurveilleAsync("SEC-40 D : pompe DBCS");
            await ctx.PomperAsync();
            string texteD2 = new TextRange(interneD.Document.ContentStart, interneD.Document.ContentEnd).Text;
            string netD2 = texteD2.TrimEnd('\r', '\n');
            Exiger(netD2.Length <= 2 || (refusD >= 1 && netD2 == "abc"),
                $"D DBCS : texte « {netD2} » (longueur {netD2.Length}), refus {refusD} — attendu <= 2 caractères insérés ou refus propre avec « abc » intact");
            // Plafond 0 : un RTF de pure mise en forme
            // (0 caractère de texte) passe ; 1 caractère est
            // refusé.
            rtbD.MaxPasteTextChars = 0;
            int refusAvantD3 = refusD;
            var donneesD3 = new DataObject();
            donneesD3.SetData(DataFormats.Rtf, "{\\rtf1\\ansi\\deff0\\b }");
            await SecEAide.PoserPressePapiersAsync(ctx, donneesD3);
            interneD.SelectAll();
            interneD.Paste();
            await ctx.PomperAsync();
            Exiger(refusD == refusAvantD3,
                $"D plafond 0 : RTF sans texte refusé ({refusD - refusAvantD3} refus), attendu accepté");
            var donneesD4 = new DataObject();
            donneesD4.SetData(DataFormats.Rtf, "{\\rtf1\\ansi\\deff0 x}");
            await SecEAide.PoserPressePapiersAsync(ctx, donneesD4);
            interneD.Paste();
            await ctx.PomperAsync();
            Exiger(refusD == refusAvantD3 + 1,
                $"D plafond 0 : 1 caractère accepté (refus {refusD - refusAvantD3}), attendu 1 refus");
            ctx.Zone.Children.Remove(rtbD);
            ChronoAudit("D arbitre borne");
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" ; ", fautes));
    }
}
