using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Familles LNK (LinkClicked) et FMT (sélection / formatage externe)
// =====================================================================
//
// v61 (décision Samuel 2026-12-11) : événement LinkClicked +
// SelectedText/HasSelection + méthodes de formatage externe
// (ToggleBold/Italic/Underline/Strikethrough, ApplyColor,
// ApplyHighlight, ApplyFontFamily, ApplyFontSize,
// ApplyAlignment, ToggleBulletedList/ToggleNumberedList) +
// lectures d'état SelectionIs*. Design : fiche FICHE-01
// (entonnoir unique : validation au clic -> LinkClicked ->
// ouverture si Handled = false).
//
// Aucune navigation réelle en CI : le mode simulé de la
// librairie (OuvertureLienSimulee, posé par réflexion comme
// les pièges PiegeMax04) compte les tentatives d'ouverture au
// lieu d'appeler Process.Start. Chaque scénario LNK active la
// simulation et la restaure en fin de scénario.
//
// LNK-03, LNK-04, LNK-06, LNK-07, LNK-09, LNK-10, LNK-15 et
// LNK-18 manipulent des entrées ou handlers hostiles :
// ensemble hostile du runner (filet Dispatcher 0).

/// <summary>Aides des scénarios LNK/FMT.</summary>
internal static class LnkAide
{
    private static FieldInfo? ChampCompteur
        => typeof(RichTextBoxCustom).GetField("CompteurTentativesOuvertureLien",
            BindingFlags.NonPublic | BindingFlags.Static);

    private static FieldInfo? ChampSimulee
        => typeof(RichTextBoxCustom).GetField("OuvertureLienSimulee",
            BindingFlags.NonPublic | BindingFlags.Static);

    /// <summary>Active le comptage des ouvertures sans navigation réelle ; retourne la restauration.</summary>
    public static Action ActiverSimulation()
    {
        ChampSimulee?.SetValue(null, true);
        ChampCompteur?.SetValue(null, 0);
        return () => ChampSimulee?.SetValue(null, false);
    }

    public static int Ouvertures()
        => ChampCompteur?.GetValue(null) is int n ? n : -1;

    /// <summary>Simule le clic d'un lien : lève RequestNavigate sur le Hyperlink (même geste que le clic réel, qui passe par ce même événement routé).</summary>
    public static RequestNavigateEventArgs CliquerLien(Hyperlink lien)
    {
        var args = new RequestNavigateEventArgs(lien.NavigateUri, string.Empty)
        {
            RoutedEvent = Hyperlink.RequestNavigateEvent
        };
        lien.RaiseEvent(args);
        return args;
    }

    /// <summary>Point central du premier caractère du lien, coordonnées de la boîte hôte (pour le clic souris réel).</summary>
    public static Point PointLien(Hyperlink lien)
    {
        Rect rect = lien.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        return new Point(rect.Left + Math.Max(1, rect.Width / 2), rect.Top + rect.Height / 2);
    }

    public static List<Hyperlink> LiensDocument(FlowDocument? doc)
    {
        var liens = new List<Hyperlink>();
        if (doc != null) ParcourirBlocs(doc.Blocks, liens);
        return liens;
    }

    private static void ParcourirBlocs(BlockCollection blocs, List<Hyperlink> liens)
    {
        foreach (Block bloc in blocs)
        {
            switch (bloc)
            {
                case Paragraph p: ParcourirInlines(p.Inlines, liens); break;
                case List l:
                    foreach (ListItem item in l.ListItems) ParcourirBlocs(item.Blocks, liens);
                    break;
                case Section s: ParcourirBlocs(s.Blocks, liens); break;
                case Table t:
                    foreach (TableRowGroup groupe in t.RowGroups)
                        foreach (TableRow rangee in groupe.Rows)
                            foreach (TableCell cellule in rangee.Cells)
                                ParcourirBlocs(cellule.Blocks, liens);
                    break;
            }
        }
    }

    private static void ParcourirInlines(InlineCollection inlines, List<Hyperlink> liens)
    {
        foreach (Inline inline in inlines)
        {
            if (inline is Hyperlink lien) liens.Add(lien);
            if (inline is Span span) ParcourirInlines(span.Inlines, liens);
        }
    }

    /// <summary>Crée un RichTextBoxCustom d'aperçu Markdown dans la zone, pompé.</summary>
    public static async Task<RichTextBoxCustom> ApercuAsync(ContexteScenario ctx, string markdown)
    {
        var rtb = new RichTextBoxCustom
        {
            Width = 420,
            Height = 160,
            MarkdownPreview = true,
            Text = markdown
        };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        return rtb;
    }

    /// <summary>Crée un RichTextBoxCustom éditeur (pas d'aperçu) dans la zone, pompé.</summary>
    public static async Task<RichTextBoxCustom> EditeurAsync(ContexteScenario ctx, string texte)
    {
        var rtb = new RichTextBoxCustom { Width = 420, Height = 160, Text = texte };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        return rtb;
    }

    // Journal 288 (FMT-01/03/04/07/13) : GetPositionAtOffset
    // compte des SYMBOLES TextPointer, pas des caractères —
    // début de Paragraph (1) + début de Run (1) décalaient
    // chaque sélection de 2 caractères (« le » attendu,
    // « r » lu ; gras sur « n m » au lieu de « mot »). La
    // librairie lisait fidèlement la sélection posée :
    // erreur de mesure du scénario, prouvée par le décalage
    // constant de 2. PositionTexte compte les seuls
    // caractères de texte (les bornes d'éléments ne comptent
    // pas), ce que les commentaires des scénarios (« mot »)
    // ont toujours voulu dire.
    /// <summary>Position après <paramref name="offset"/> caractères de texte du document (bornes d'éléments exclues).</summary>
    public static TextPointer? PositionTexte(RichTextBox boite, int offset)
    {
        if (boite.Document == null) return null;
        TextPointer pointeur = boite.Document.ContentStart;
        int restant = offset;
        const int PlafondPas = 2_000_000;
        for (int pas = 0; pas < PlafondPas; pas++)
        {
            if (restant <= 0) return pointeur;
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None) return pointeur;
            if (contexte == TextPointerContext.Text)
            {
                string segment = pointeur.GetTextInRun(LogicalDirection.Forward);
                int prendre = Math.Min(restant, segment.Length);
                TextPointer? avance = pointeur.GetPositionAtOffset(
                    prendre, LogicalDirection.Forward);
                if (avance == null) return pointeur;
                pointeur = avance;
                restant -= prendre;
            }
            else
            {
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Forward);
                if (suivant == null) return pointeur;
                pointeur = suivant;
            }
        }
        return pointeur;
    }

    /// <summary>Sélectionne la plage [debut, fin) en offsets de caractères de texte dans une boîte.</summary>
    public static void SelectionnerBoite(RichTextBox boite, int debut, int fin)
    {
        TextPointer? d = PositionTexte(boite, debut);
        TextPointer? f = PositionTexte(boite, fin);
        if (d != null && f != null) boite.Selection.Select(d, f);
    }

    /// <summary>Sélectionne la plage [debut, fin) en offsets de caractères du document de l'éditeur.</summary>
    public static void Selectionner(RichTextBoxCustom rtb, int debut, int fin)
    {
        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        if (boite != null) SelectionnerBoite(boite, debut, fin);
    }

    /// <summary>Chaîne d'activation d'un lien (piège journal 288 LNK-11/12/13 : nomme le maillon désactivé).</summary>
    public static string ChaineActivation(RichTextBoxCustom rtb, RichTextBox boite, Hyperlink lien)
        => $"lien.IsEnabled={lien.IsEnabled} doc.IsEnabled={boite.Document?.IsEnabled} "
         + $"doc.Parent={boite.Document?.Parent?.GetType().Name ?? "(null)"} "
         + $"boite.IsDocumentEnabled={boite.IsDocumentEnabled} boite.IsEnabled={boite.IsEnabled} "
         + $"rtb.IsEnabled={rtb.IsEnabled}";

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeybdInput
    {
        public ushort wVk, wScan;
        public uint dwFlags, time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeybdInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint type;
        public InputUnion union;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    private static Input Souris(uint flags) => new()
    {
        type = 0,
        union = new InputUnion { Mouse = new MouseInput { dwFlags = flags } }
    };

    /// <summary>
    /// Vrai clic souris OS (SendInput) sur le lien : fenêtre au
    /// premier plan prouvée, curseur posé sur le premier
    /// caractère du lien, hit-test journalisé, Down/Up réels.
    /// Journal 288 (LNK-11/12) : l'ancien clic levait les
    /// événements routés sur la boîte d'aperçu — le Hyperlink
    /// n'était pas dans la route, son OnMouseLeftButtonDown
    /// natif ne partait jamais, et ButtonState synthétique
    /// valait Released (pas de capture, pas de
    /// IsHyperlinkPressed, pas de navigation). Seule l'entrée
    /// OS met le lien dans la route avec un vrai état bouton.
    /// </summary>
    public static async Task<bool> CliquerLienSourisAsync(
        ContexteScenario ctx, RichTextBoxCustom rtb, RichTextBox apercu, Hyperlink lien)
    {
        Window? fenetre = Window.GetWindow(apercu);
        if (fenetre == null) return false;
        fenetre.Activate();
        IntPtr handle = new System.Windows.Interop.WindowInteropHelper(fenetre).Handle;
        SetForegroundWindow(handle);
        await ctx.AttendreAsync(150);
        Point point = PointLien(lien);
        TextPointer? touche = apercu.GetPositionFromPoint(point, true);
        bool dansLien = touche != null
            && touche.CompareTo(lien.ContentStart) >= 0
            && touche.CompareTo(lien.ContentEnd) <= 0;
        ctx.Journal($"PIEGE-LNK clic SendInput : fenetreActive={fenetre.IsActive} "
            + $"premierPlanOS={GetForegroundWindow() == handle} point=({point.X:0},{point.Y:0}) "
            + $"hitTestDansLien={dansLien} {ChaineActivation(rtb, apercu, lien)}");
        Point ecran = apercu.PointToScreen(point);
        SetCursorPos((int)Math.Round(ecran.X), (int)Math.Round(ecran.Y));
        await ctx.AttendreAsync(80);
        uint down = SendInput(1, new[] { Souris(0x0002) }, Marshal.SizeOf<Input>());
        await ctx.AttendreAsync(60);
        uint up = SendInput(1, new[] { Souris(0x0004) }, Marshal.SizeOf<Input>());
        await ctx.PomperAsync();
        await ctx.AttendreAsync(60);
        ctx.Journal($"PIEGE-LNK SendInput envoyees down={down}/1 up={up}/1");
        return down == 1 && up == 1;
    }

    /// <summary>Document d'hôte : un paragraphe par (texte, uri) ; uri null = texte brut.</summary>
    public static FlowDocument DocumentHote(params (string Texte, Uri? Uri)[] lignes)
    {
        var doc = new FlowDocument();
        foreach ((string texte, Uri? uri) in lignes)
        {
            var para = new Paragraph();
            if (uri == null) para.Inlines.Add(new Run(texte));
            else para.Inlines.Add(new Hyperlink(new Run(texte)) { NavigateUri = uri });
            doc.Blocks.Add(para);
        }
        return doc;
    }
}

// =====================================================================
// LNK-01 — Lien Markdown https dans l'aperçu
// =====================================================================
public sealed class Lnk01ApercuHttps : ScenarioBase
{
    public override string Id => "LNK-01";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : lien Markdown https de l'aperçu";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un clic sur un lien https de l'aperçu Markdown lève LinkClicked exactement " +
        "une fois (Uri et Text exacts), compte une tentative d'ouverture (Handled " +
        "resté faux) et n'ouvre aucun éditeur de bloc. Prouve l'entonnoir unique : " +
        "sans lui, le handler par lien poserait Handled avant le contrôle et " +
        "l'événement ne partirait jamais en aperçu.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "Visite [le site](https://exemple.com/page) maintenant.");
            int levees = 0;
            LinkClickedEventArgs? recus = null;
            rtb.LinkClicked += (_, e) => { levees++; recus = e; };

            List<Hyperlink> liens = TxtAide.LiensApercu(rtb);
            ctx.VerifierEgal(1, liens.Count, "Liens dans l'aperçu");
            RequestNavigateEventArgs args = LnkAide.CliquerLien(liens[0]);
            await ctx.PomperAsync();

            ctx.VerifierEgal(1, levees, "LinkClicked levé exactement une fois");
            ctx.VerifierEgal("https://exemple.com/page", recus?.Uri.AbsoluteUri, "Uri reçue");
            ctx.VerifierEgal("le site", recus?.Text, "Texte du lien reçu");
            ctx.Verifier(recus is { IsTextTruncated: false }, "IsTextTruncated faux attendu");
            ctx.Verifier(args.Handled, "RequestNavigate : Handled attendu (la librairie possède la politique)");
            ctx.VerifierEgal(1, LnkAide.Ouvertures(), "Tentatives d'ouverture (Handled faux)");
            ctx.Verifier(TxtAide.EditeurBloc(rtb) == null, "Aucun éditeur de bloc ouvert");
            ctx.Journal("LNK-01 terminé : aperçu https -> 1 LinkClicked, 1 ouverture comptée.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-02 — Lien mailto + annulation par Handled
// =====================================================================
public sealed class Lnk02MailtoAnnulation : ScenarioBase
{
    public override string Id => "LNK-02";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : mailto et annulation par Handled";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un lien mailto lève LinkClicked avec le schéma mailto ; quand le handler " +
        "pose Handled = true, aucune ouverture n'est comptée (l'application prend " +
        "le relais).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "Écris à [l'équipe](mailto:equipe@exemple.com).");
            int levees = 0;
            string? schema = null;
            rtb.LinkClicked += (_, e) => { levees++; schema = e.Uri.Scheme; e.Handled = true; };

            List<Hyperlink> liens = TxtAide.LiensApercu(rtb);
            ctx.VerifierEgal(1, liens.Count, "Liens dans l'aperçu");
            LnkAide.CliquerLien(liens[0]);
            await ctx.PomperAsync();

            ctx.VerifierEgal(1, levees, "LinkClicked levé une fois");
            ctx.VerifierEgal("mailto", schema, "Schéma reçu");
            ctx.VerifierEgal(0, LnkAide.Ouvertures(), "Ouvertures avec Handled = true");
            ctx.Journal("LNK-02 terminé : mailto reçu, ouverture annulée par Handled.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-03 — Schémas hostiles en Markdown : aucun lien créé
// =====================================================================
public sealed class Lnk03SchemesHostilesMarkdown : ScenarioBase
{
    public override string Id => "LNK-03";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : schémas hostiles Markdown sans lien";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "javascript:, file:, data: et les liens relatifs en Markdown ne créent " +
        "aucun Hyperlink dans l'aperçu (texte littéral) : 0 LinkClicked, 0 " +
        "ouverture. Prolonge MD-02 au niveau contrôle. Ensemble hostile : filet " +
        "Dispatcher 0 exigé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "[js](javascript:alert(1)) [f](file:///etc/passwd) [d](data:text/html,x) [r](/page)");
            int levees = 0;
            rtb.LinkClicked += (_, _) => levees++;

            List<Hyperlink> liens = TxtAide.LiensApercu(rtb);
            ctx.VerifierEgal(0, liens.Count, "Aucun Hyperlink hostile dans l'aperçu");
            string texte = TxtAide.TexteApercu(rtb);
            ctx.Verifier(texte.Contains("[js](javascript:alert(1))"),
                "javascript: littéral dans l'aperçu : " + texte);
            await ctx.PomperAsync();
            ctx.VerifierEgal(0, levees, "LinkClicked levés");
            ctx.VerifierEgal(0, LnkAide.Ouvertures(), "Ouvertures");
            ctx.Journal("LNK-03 terminé : aucun lien hostile créé, rien levé.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-04 — Document d'hôte hostile : validation au clic refuse
// =====================================================================
public sealed class Lnk04DocumentHoteHostile : ScenarioBase
{
    public override string Id => "LNK-04";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : Document d'hôte hostile refusé au clic";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un Document posé par l'hôte avec des Hyperlink javascript:, file:, " +
        "relatif et https de 9 000 caractères : la validation au clic refuse " +
        "tout (0 LinkClicked, 0 ouverture, RequestNavigate Handled). La " +
        "librairie ne réécrit pas le document de l'hôte, elle refuse au clic. " +
        "Ensemble hostile : filet Dispatcher 0 exigé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            var rtb = new RichTextBoxCustom { Width = 420, Height = 200 };
            ctx.Zone.Children.Add(rtb);
            await ctx.PomperAsync();
            string geante = "https://exemple.com/" + new string('a', 9000);
            rtb.Document = LnkAide.DocumentHote(
                ("js", new Uri("javascript:alert(1)")),
                ("fichier", new Uri("file:///etc/passwd")),
                ("relatif", new Uri("/page", UriKind.Relative)),
                ("geant", new Uri(geante)));
            await ctx.PomperAsync();
            int levees = 0;
            rtb.LinkClicked += (_, _) => levees++;

            List<Hyperlink> liens = LnkAide.LiensDocument(rtb.Document);
            ctx.VerifierEgal(4, liens.Count, "Hyperlink d'hôte posés");
            foreach (Hyperlink lien in liens)
            {
                RequestNavigateEventArgs args = LnkAide.CliquerLien(lien);
                ctx.Verifier(args.Handled,
                    "RequestNavigate hostile : Handled attendu pour " + lien.NavigateUri);
            }
            await ctx.PomperAsync();
            ctx.VerifierEgal(0, levees, "LinkClicked levés pour des liens hostiles");
            ctx.VerifierEgal(0, LnkAide.Ouvertures(), "Ouvertures pour des liens hostiles");
            ctx.Journal("LNK-04 terminé : 4 liens d'hôte refusés au clic, rien levé ni ouvert.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-05 — Document d'hôte valide
// =====================================================================
public sealed class Lnk05DocumentHoteValide : ScenarioBase
{
    public override string Id => "LNK-05";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : Document d'hôte https valide";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un Hyperlink https d'un Document posé par l'hôte lève LinkClicked une " +
        "fois avec Uri et Text exacts (la validation au clic accepte ce que les " +
        "parseurs auraient créé).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            var rtb = new RichTextBoxCustom { Width = 420, Height = 160 };
            ctx.Zone.Children.Add(rtb);
            await ctx.PomperAsync();
            rtb.Document = LnkAide.DocumentHote(("exemple.com", new Uri("https://exemple.com")));
            await ctx.PomperAsync();
            int levees = 0;
            LinkClickedEventArgs? recus = null;
            rtb.LinkClicked += (_, e) => { levees++; recus = e; e.Handled = true; };

            List<Hyperlink> liens = LnkAide.LiensDocument(rtb.Document);
            ctx.VerifierEgal(1, liens.Count, "Hyperlink d'hôte");
            LnkAide.CliquerLien(liens[0]);
            await ctx.PomperAsync();

            ctx.VerifierEgal(1, levees, "LinkClicked levé une fois");
            ctx.VerifierEgal("https://exemple.com/", recus?.Uri.AbsoluteUri, "Uri reçue");
            ctx.VerifierEgal("exemple.com", recus?.Text, "Texte reçu");
            ctx.VerifierEgal(0, LnkAide.Ouvertures(), "Ouvertures (Handled = true)");
            ctx.Journal("LNK-05 terminé : lien d'hôte valide reçu.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-06 — Texte brut qui ressemble à un lien : jamais rien
// =====================================================================
public sealed class Lnk06TexteBrut : ScenarioBase
{
    public override string Id => "LNK-06";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : texte brut jamais auto-détecté";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Une adresse tapée en texte brut (posée via Text) ne crée aucun " +
        "Hyperlink, et un RequestNavigate levé sur le Run (source hors lien) " +
        "ne lève pas LinkClicked : jamais d'auto-détection. Ensemble hostile : " +
        "filet Dispatcher 0 exigé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx,
                "Va sur https://exemple.com pour voir.");
            int levees = 0;
            rtb.LinkClicked += (_, _) => levees++;

            ctx.VerifierEgal(0, LnkAide.LiensDocument(rtb.Document).Count,
                "Aucun Hyperlink créé depuis du texte brut");

            // RequestNavigate forcé sur le Run du texte brut : la
            // source n'est dans aucun Hyperlink, l'entonnoir refuse.
            Paragraph? para = rtb.Document?.Blocks.FirstBlock as Paragraph;
            Run? run = para?.Inlines.FirstInline as Run;
            ctx.Verifier(run != null, "Run de texte brut introuvable");
            var args = new RequestNavigateEventArgs(new Uri("https://exemple.com"), string.Empty)
            {
                RoutedEvent = Hyperlink.RequestNavigateEvent
            };
            run!.RaiseEvent(args);
            await ctx.PomperAsync();

            ctx.Verifier(args.Handled, "RequestNavigate hors lien : Handled attendu");
            ctx.VerifierEgal(0, levees, "LinkClicked levés depuis du texte brut");
            ctx.VerifierEgal(0, LnkAide.Ouvertures(), "Ouvertures depuis du texte brut");
            ctx.Journal("LNK-06 terminé : texte brut inerte, aucune auto-détection.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-07 — mailto attach et caractères de contrôle refusés
// =====================================================================
public sealed class Lnk07AttachControle : ScenarioBase
{
    public override string Id => "LNK-07";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : mailto attach et contrôles refusés";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "mailto avec paramètre attach et URL avec caractère de contrôle : aucun " +
        "lien créé en Markdown, et refus au clic en Document d'hôte (0 " +
        "LinkClicked, 0 ouverture). Ensemble hostile : filet Dispatcher 0 exigé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom apercu = await LnkAide.ApercuAsync(ctx,
                "[m](mailto:a@b.ca?attach=C:\\secret) [c](https://exemple.com/a\u0001b)");
            ctx.VerifierEgal(0, TxtAide.LiensApercu(apercu).Count,
                "Aucun lien Markdown créé (attach / contrôle)");

            var rtb = new RichTextBoxCustom { Width = 420, Height = 160 };
            ctx.Zone.Children.Add(rtb);
            await ctx.PomperAsync();
            rtb.Document = LnkAide.DocumentHote(
                ("attach", new Uri("mailto:a@b.ca?attach=C:\\secret")),
                ("controle", new Uri("https://exemple.com/a\u0001b")));
            await ctx.PomperAsync();
            int levees = 0;
            rtb.LinkClicked += (_, _) => levees++;
            foreach (Hyperlink lien in LnkAide.LiensDocument(rtb.Document))
                LnkAide.CliquerLien(lien);
            await ctx.PomperAsync();

            ctx.VerifierEgal(0, levees, "LinkClicked levés (attach / contrôle)");
            ctx.VerifierEgal(0, LnkAide.Ouvertures(), "Ouvertures (attach / contrôle)");
            ctx.Journal("LNK-07 terminé : attach et caractère de contrôle refusés des deux côtés.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-08 — Annulabilité complète (avec / sans handler)
// =====================================================================
public sealed class Lnk08Annulabilite : ScenarioBase
{
    public override string Id => "LNK-08";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : annulabilité (Handled, sans handler)";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Trois cas sur le même lien : sans aucun handler abonné, l'ouverture a " +
        "lieu (parité avec le comportement d'avant LinkClicked) ; handler sans " +
        "Handled, ouverture ; handler avec Handled = true, aucune ouverture.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "[site](https://exemple.com)");
            Hyperlink lien = TxtAide.LiensApercu(rtb)[0];

            // Sans handler : ouverture (comportement historique).
            LnkAide.CliquerLien(lien);
            ctx.VerifierEgal(1, LnkAide.Ouvertures(), "Ouvertures sans handler");

            // Handler qui observe sans annuler.
            int levees = 0;
            LinkClickedEventHandler observateur = (_, _) => levees++;
            rtb.LinkClicked += observateur;
            LnkAide.CliquerLien(lien);
            ctx.VerifierEgal(1, levees, "Levées (observateur)");
            ctx.VerifierEgal(2, LnkAide.Ouvertures(), "Ouvertures (observateur, Handled faux)");

            // Handler qui annule.
            rtb.LinkClicked -= observateur;
            rtb.LinkClicked += (_, e) => { levees++; e.Handled = true; };
            LnkAide.CliquerLien(lien);
            ctx.VerifierEgal(2, levees, "Levées (annulation)");
            ctx.VerifierEgal(2, LnkAide.Ouvertures(), "Ouvertures après annulation");
            await ctx.PomperAsync();
            ctx.Journal("LNK-08 terminé : sans handler / observé / annulé = 1 / +1 / +0 ouverture.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-09 — Handler qui lève : échec fermé, exception d'origine
// =====================================================================
public sealed class Lnk09HandlerLeve : ScenarioBase
{
    public override string Id => "LNK-09";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : handler qui lève (échec fermé)";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un handler LinkClicked qui lève InvalidOperationException : " +
        "l'exception se propage du type d'origine (pas emballée), aucune " +
        "ouverture n'a lieu (échec fermé), et le contrôle reste utilisable " +
        "après (frappe + TextChanged). Ensemble hostile : filet Dispatcher 0 " +
        "exigé hors de l'exception attendue, attrapée ici.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "[site](https://exemple.com)");
            rtb.LinkClicked += (_, _) => throw new InvalidOperationException("handler hostile");
            Hyperlink lien = TxtAide.LiensApercu(rtb)[0];

            Exception? attrapee = null;
            try { LnkAide.CliquerLien(lien); }
            catch (Exception ex) { attrapee = ex; }
            ctx.Verifier(attrapee is InvalidOperationException,
                "Exception d'origine attendue, reçu : " + (attrapee?.GetType().FullName ?? "(aucune)"));
            ctx.VerifierEgal(0, LnkAide.Ouvertures(), "Ouvertures après exception du handler");

            // Contrôle encore utilisable : pose de texte + TextChanged.
            int changements = 0;
            rtb.TextChanged += (_, _) => changements++;
            rtb.MarkdownPreview = false;
            rtb.Text = "Après l'exception, le champ répond.";
            await ctx.PomperAsync();
            ctx.Verifier(changements >= 1, "TextChanged après l'exception du handler");
            ctx.VerifierEgal("Après l'exception, le champ répond.", rtb.Text, "Text après l'exception");
            ctx.Journal("LNK-09 terminé : exception d'origine propagée, 0 ouverture, contrôle vivant.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-10 — Handler qui mute le contrôle pendant le clic
// =====================================================================
public sealed class Lnk10HandlerMute : ScenarioBase
{
    public override string Id => "LNK-10";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : handler qui mute le contrôle";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un handler qui pose Document = null et retire le contrôle de l'arbre " +
        "pendant le clic : pas de crash, LinkClicked levé une seule fois, " +
        "ouverture comptée selon Handled (faux ici, documenté), aucun pointeur " +
        "mort touché (l'entonnoir ne tient que des copies). Ensemble hostile : " +
        "filet Dispatcher 0 exigé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            var rtb = new RichTextBoxCustom { Width = 420, Height = 160 };
            ctx.Zone.Children.Add(rtb);
            await ctx.PomperAsync();
            rtb.Document = LnkAide.DocumentHote(("site", new Uri("https://exemple.com")));
            await ctx.PomperAsync();
            int levees = 0;
            rtb.LinkClicked += (_, _) =>
            {
                levees++;
                rtb.Document = null;
                ctx.Zone.Children.Remove(rtb);
            };
            Hyperlink lien = LnkAide.LiensDocument(rtb.Document)[0];
            LnkAide.CliquerLien(lien);
            await ctx.PomperAsync();

            ctx.VerifierEgal(1, levees, "LinkClicked levé une seule fois");
            ctx.VerifierEgal(1, LnkAide.Ouvertures(),
                "Ouvertures (Handled faux : le retrait ne cancelle pas, documenté)");
            ctx.Journal("LNK-10 terminé : mutation pendant le clic absorbée, 1 levée.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-11 — Clic souris réel dans l'aperçu : pas d'éditeur de bloc
// =====================================================================
public sealed class Lnk11ClicSourisApercu : ScenarioBase
{
    public override string Id => "LNK-11";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : clic souris réel sans éditeur de bloc";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un vrai clic souris (SetCursorPos + événements souris) sur un lien de " +
        "l'aperçu lève LinkClicked une fois et n'ouvre aucun éditeur de bloc " +
        "(parité EstDansLien : un lien navigue, il n'édite pas).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "Clique [ce lien](https://exemple.com) pour naviguer.");
            int levees = 0;
            rtb.LinkClicked += (_, e) => { levees++; e.Handled = true; };
            RichTextBox? apercu = TxtAide.BoiteApercu(rtb);
            ctx.Verifier(apercu != null, "Boîte d'aperçu introuvable");
            apercu!.UpdateLayout();
            Hyperlink lien = TxtAide.LiensApercu(rtb)[0];

            bool clique = await LnkAide.CliquerLienSourisAsync(ctx, rtb, apercu, lien);
            if (levees == 0 && clique)
            {
                // Un seul réessai (layout tardif), patron V58.
                ctx.Journal("Clic sans levée : réessai après re-layout.");
                apercu.UpdateLayout();
                lien = TxtAide.LiensApercu(rtb)[0];
                await LnkAide.CliquerLienSourisAsync(ctx, rtb, apercu, lien);
            }
            await ctx.PomperAsync();
            ctx.VerifierEgal(1, levees, "LinkClicked levés au clic souris réel");
            ctx.Verifier(TxtAide.EditeurBloc(rtb) == null,
                "Éditeur de bloc ouvert par un clic de lien");
            ctx.Journal("LNK-11 terminé : clic souris -> 1 LinkClicked, aucun éditeur.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-12 — Édition de bloc en cours + clic sur un lien d'un autre bloc
// =====================================================================
public sealed class Lnk12EditionAutreBloc : ScenarioBase
{
    public override string Id => "LNK-12";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : édition en cours, clic sur un autre bloc";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Édition du bloc A en cours (texte modifié), clic souris sur un lien du " +
        "bloc B : l'édition de A est confirmée (texte conservé), LinkClicked " +
        "part une fois pour B, aucun éditeur ne s'ouvre sur B.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "Alpha premier bloc.\n\nVa voir [le site](https://exemple.com) ensuite.");
            int levees = 0;
            string? texteLien = null;
            rtb.LinkClicked += (_, e) => { levees++; texteLien = e.Text; e.Handled = true; };

            TextBox? editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
            ctx.Verifier(editeur != null, "Édition du bloc A non ouverte");
            // Modification de même longueur : le point du lien du
            // bloc B ne bouge pas au re-rendu de confirmation.
            editeur!.Text = "AlphA premier bloc.";
            await ctx.PomperAsync();

            RichTextBox? apercu = TxtAide.BoiteApercu(rtb);
            apercu!.UpdateLayout();
            Hyperlink lien = TxtAide.LiensApercu(rtb)[0];
            await LnkAide.CliquerLienSourisAsync(ctx, rtb, apercu, lien);
            await ctx.PomperAsync();
            await ctx.AttendreAsync(30);
            // Piège journal-seul (journal 289, LNK-12 : 0 levée
            // malgré clic OS prouvé) : état complet avant la
            // première assertion, pour nommer le maillon si ça
            // retombe — levées, éditeur encore ouvert ou non,
            // texte confirmé, liens du rendu courant,
            // sélection d'aperçu.
            ctx.Journal($"PIEGE-LNK12 levees={levees} texteLien={texteLien ?? "(null)"} "
                + $"editeur={(TxtAide.EditeurBloc(rtb) == null ? "fermé" : "OUVERT")} "
                + $"texteContientAlphA={(rtb.Text ?? string.Empty).Contains("AlphA premier bloc.")} "
                + $"liensApercu={TxtAide.LiensApercu(rtb).Count} "
                + $"selectionVide={apercu.Selection?.IsEmpty} "
                + $"selectionTexte=«{apercu.Selection?.Text}»");

            ctx.VerifierEgal(1, levees, "LinkClicked levés pour le bloc B");
            ctx.VerifierEgal("le site", texteLien, "Texte du lien du bloc B");
            ctx.Verifier((rtb.Text ?? string.Empty).Contains("AlphA premier bloc."),
                "Édition du bloc A perdue : " + rtb.Text);
            ctx.Verifier(TxtAide.EditeurBloc(rtb) == null,
                "Éditeur de bloc ouvert sur le bloc du lien");
            ctx.Journal("LNK-12 terminé : édition A confirmée, lien B levé une fois, aucun éditeur sur B.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-13 — UIA Invoke et source imbriquée
// =====================================================================
public sealed class Lnk13UiaEtSourceImbriquee : ScenarioBase
{
    public override string Id => "LNK-13";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : UIA Invoke et source imbriquée";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "L'activation UIA (Invoke sur le peer du Hyperlink) lève LinkClicked " +
        "comme le clic, un RequestNavigate levé sur le Run imbriqué retrouve le " +
        "lien parent, et Invoke sur un lien d'hôte hostile ne lève rien " +
        "(aucun contournement de la validation par UIA).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "Lien [accessible](https://exemple.com) ici.");
            var recus = new List<string>();
            rtb.LinkClicked += (_, e) => { recus.Add(e.Text); e.Handled = true; };
            Hyperlink lien = TxtAide.LiensApercu(rtb)[0];

            // UIA Invoke sur le peer du lien. Piège journal
            // 288 : le peer direct levait
            // ElementNotEnabledException — on journalise la
            // chaîne d'activation et on cherche aussi le peer
            // par l'arbre UIA de la boîte (chemin d'un vrai
            // client), pour nommer le maillon fautif.
            RichTextBox? apercu = TxtAide.BoiteApercu(rtb);
            ctx.Journal("PIEGE-LNK13 " + (apercu != null
                ? LnkAide.ChaineActivation(rtb, apercu, lien) : "aperçu introuvable"));
            ctx.Verifier(lien.IsEnabled,
                "Lien d'aperçu désactivé : " + (apercu != null
                    ? LnkAide.ChaineActivation(rtb, apercu, lien) : "?"));
            AutomationPeer? peer = null;
            if (apercu != null)
            {
                AutomationPeer? racine = UIElementAutomationPeer.CreatePeerForElement(apercu);
                var pile = new Stack<AutomationPeer>();
                if (racine != null) pile.Push(racine);
                for (int pas = 0; pas < 500 && pile.Count > 0 && peer == null; pas++)
                {
                    AutomationPeer courant = pile.Pop();
                    if (courant is ContentElementAutomationPeer ce
                        && ReferenceEquals(ce.Owner, lien))
                    {
                        peer = courant;
                        break;
                    }
                    foreach (AutomationPeer enfant in courant.GetChildren() ?? new List<AutomationPeer>())
                        pile.Push(enfant);
                }
            }
            ctx.Journal($"PIEGE-LNK13 peer par arbre UIA : {(peer != null ? "trouvé" : "absent, peer direct")}");
            peer ??= ContentElementAutomationPeer.CreatePeerForElement(lien);
            ctx.Verifier(peer != null, "Peer UIA du Hyperlink introuvable");
            ctx.Journal($"PIEGE-LNK13 peer.IsEnabled={peer!.IsEnabled()}");
            var invoke = peer!.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
            ctx.Verifier(invoke != null, "Pattern Invoke absent sur le peer du lien");
            invoke!.Invoke();
            await ctx.PomperAsync();
            ctx.VerifierEgal(1, recus.Count, "Levées après UIA Invoke");

            // RequestNavigate levé sur le Run imbriqué du lien.
            Run? run = lien.Inlines.FirstInline as Run;
            ctx.Verifier(run != null, "Run du lien introuvable");
            var args = new RequestNavigateEventArgs(lien.NavigateUri, string.Empty)
            {
                RoutedEvent = Hyperlink.RequestNavigateEvent
            };
            run!.RaiseEvent(args);
            await ctx.PomperAsync();
            ctx.VerifierEgal(2, recus.Count, "Levées après RequestNavigate sur le Run");
            ctx.Verifier(recus.All(t => t == "accessible"),
                "Textes reçus : " + string.Join(", ", recus));

            // Invoke sur un lien d'hôte hostile : rien.
            var hote = new RichTextBoxCustom { Width = 420, Height = 120 };
            ctx.Zone.Children.Add(hote);
            await ctx.PomperAsync();
            hote.Document = LnkAide.DocumentHote(("piege", new Uri("javascript:alert(1)")));
            await ctx.PomperAsync();
            int leveesHote = 0;
            hote.LinkClicked += (_, _) => leveesHote++;
            Hyperlink lienHote = LnkAide.LiensDocument(hote.Document)[0];
            AutomationPeer? peerHote = ContentElementAutomationPeer.CreatePeerForElement(lienHote);
            (peerHote?.GetPattern(PatternInterface.Invoke) as IInvokeProvider)?.Invoke();
            await ctx.PomperAsync();
            ctx.VerifierEgal(0, leveesHote, "Levées UIA sur lien hostile");
            ctx.VerifierEgal(0, LnkAide.Ouvertures(), "Ouvertures (toutes annulées ou refusées)");
            ctx.Journal("LNK-13 terminé : UIA et source imbriquée passent l'entonnoir, hostile refusé.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-14 — IsReadOnly : les liens restent cliquables
// =====================================================================
public sealed class Lnk14LectureSeule : ScenarioBase
{
    public override string Id => "LNK-14";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : IsReadOnly garde les liens actifs";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Avec IsReadOnly = true, les liens de l'aperçu et d'un Document d'hôte " +
        "lèvent LinkClicked (lecture seule ≠ liens morts, comme un navigateur) " +
        "et l'ouverture suit Handled.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom apercu = await LnkAide.ApercuAsync(ctx,
                "[site](https://exemple.com)");
            apercu.IsReadOnly = true;
            int leveesApercu = 0;
            apercu.LinkClicked += (_, _) => leveesApercu++;
            LnkAide.CliquerLien(TxtAide.LiensApercu(apercu)[0]);
            ctx.VerifierEgal(1, leveesApercu, "Levées en aperçu lecture seule");
            ctx.VerifierEgal(1, LnkAide.Ouvertures(), "Ouvertures en aperçu lecture seule");

            var hote = new RichTextBoxCustom { Width = 420, Height = 120, IsReadOnly = true };
            ctx.Zone.Children.Add(hote);
            await ctx.PomperAsync();
            hote.Document = LnkAide.DocumentHote(("site", new Uri("https://exemple.com")));
            await ctx.PomperAsync();
            int leveesHote = 0;
            hote.LinkClicked += (_, e) => { leveesHote++; e.Handled = true; };
            LnkAide.CliquerLien(LnkAide.LiensDocument(hote.Document)[0]);
            await ctx.PomperAsync();
            ctx.VerifierEgal(1, leveesHote, "Levées en Document lecture seule");
            ctx.VerifierEgal(1, LnkAide.Ouvertures(), "Ouvertures (Handled = true côté hôte)");
            ctx.Journal("LNK-14 terminé : liens actifs en lecture seule des deux côtés.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-15 — Réentrance : handler qui re-clique le même lien
// =====================================================================
public sealed class Lnk15Reentrance : ScenarioBase
{
    public override string Id => "LNK-15";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : réentrance bornée";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un handler qui re-lève un clic sur le même lien (une fois) : compteur " +
        "borné à 2 levées cohérentes, 2 ouvertures comptées, pas de boucle " +
        "infinie ni de crash. Ensemble hostile : filet Dispatcher 0 exigé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "[site](https://exemple.com)");
            Hyperlink lien = TxtAide.LiensApercu(rtb)[0];
            int levees = 0;
            bool reclique = false;
            rtb.LinkClicked += (_, e) =>
            {
                levees++;
                ctx.VerifierEgal("site", e.Text, "Texte cohérent à chaque levée");
                if (!reclique)
                {
                    reclique = true;
                    LnkAide.CliquerLien(lien);
                }
            };
            LnkAide.CliquerLien(lien);
            await ctx.PomperAsync();

            ctx.VerifierEgal(2, levees, "Levées (clic + re-clic borné)");
            ctx.VerifierEgal(2, LnkAide.Ouvertures(), "Ouvertures (une par levée)");
            ctx.Journal("LNK-15 terminé : réentrance bornée à 2 levées.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-16 — StyledText [link=] valide et hostile
// =====================================================================
public sealed class Lnk16StyledText : ScenarioBase
{
    public override string Id => "LNK-16";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : liens StyledText";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "[link=https://…] crée un Hyperlink qui lève LinkClicked ; " +
        "[link=javascript:…] reste du texte sans lien. L'aller-retour " +
        "StyledText est stable après le clic (le clic ne touche aucun cache).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            var rtb = new RichTextBoxCustom { Width = 420, Height = 140 };
            ctx.Zone.Children.Add(rtb);
            await ctx.PomperAsync();
            rtb.StyledText = "Voir [link=https://exemple.com]le site[/link] et [link=javascript:alert(1)]rien[/link].";
            await ctx.PomperAsync();
            int levees = 0;
            LinkClickedEventArgs? recus = null;
            rtb.LinkClicked += (_, e) => { levees++; recus = e; e.Handled = true; };

            List<Hyperlink> liens = LnkAide.LiensDocument(rtb.Document);
            ctx.VerifierEgal(1, liens.Count, "Hyperlink StyledText créés (https seulement)");
            string avant = rtb.StyledText;
            LnkAide.CliquerLien(liens[0]);
            await ctx.PomperAsync();

            ctx.VerifierEgal(1, levees, "Levées StyledText");
            ctx.VerifierEgal("le site", recus?.Text, "Texte du lien StyledText");
            ctx.VerifierEgal(avant, rtb.StyledText, "StyledText stable après clic");

            // Même entonnoir pour un document posé par MarkdownText
            // (rendu interne sans handler par lien, sinon
            // LinkClicked ne partirait pas en éditeur).
            rtb.MarkdownText = "Voir [le site](https://exemple.com) en Markdown.";
            await ctx.PomperAsync();
            List<Hyperlink> liensMd = LnkAide.LiensDocument(rtb.Document);
            ctx.VerifierEgal(1, liensMd.Count, "Hyperlink MarkdownText posé en éditeur");
            LnkAide.CliquerLien(liensMd[0]);
            await ctx.PomperAsync();
            ctx.VerifierEgal(2, levees, "Levées après pose MarkdownText");
            ctx.Journal("LNK-16 terminé : [link=] et MarkdownText lèvent, hostile inerte, vue stable.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-17 — Libellé trompeur : Text vs Uri, infobulle réelle
// =====================================================================
public sealed class Lnk17LibelleTrompeur : ScenarioBase
{
    public override string Id => "LNK-17";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : libellé trompeur vs destination réelle";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "[Cliquez ici](https://autre-hote.example) : e.Text donne le libellé, " +
        "e.Uri la vraie destination (hôte autre-hote.example), et l'infobulle " +
        "du lien montre l'URL réelle — une app peut comparer et avertir.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "[Cliquez ici](https://autre-hote.example/page) pour continuer.");
            LinkClickedEventArgs? recus = null;
            rtb.LinkClicked += (_, e) => { recus = e; e.Handled = true; };
            Hyperlink lien = TxtAide.LiensApercu(rtb)[0];
            ctx.VerifierEgal("https://autre-hote.example/page", lien.ToolTip as string,
                "Infobulle = URL réelle");
            LnkAide.CliquerLien(lien);
            await ctx.PomperAsync();

            ctx.VerifierEgal("Cliquez ici", recus?.Text, "Libellé reçu");
            ctx.VerifierEgal("autre-hote.example", recus?.Uri.Host, "Hôte réel reçu");
            ctx.Journal("LNK-17 terminé : libellé et destination réelle distingués.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-18 — Lien géant : libellé borné à 8 192
// =====================================================================
public sealed class Lnk18LienGeant : ScenarioBase
{
    public override string Id => "LNK-18";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : libellé géant borné";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un Hyperlink d'hôte couvrant 20 000 caractères : e.Text est borné à " +
        "8 192 caractères, IsTextTruncated = true, durée bornée (pas " +
        "d'allocation géante au clic). Ensemble hostile : filet Dispatcher 0 " +
        "exigé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            var rtb = new RichTextBoxCustom { Width = 420, Height = 140 };
            ctx.Zone.Children.Add(rtb);
            await ctx.PomperAsync();
            rtb.Document = LnkAide.DocumentHote(
                (new string('x', 20000), new Uri("https://exemple.com")));
            await ctx.PomperAsync();
            LinkClickedEventArgs? recus = null;
            rtb.LinkClicked += (_, e) => { recus = e; e.Handled = true; };
            Hyperlink lien = LnkAide.LiensDocument(rtb.Document)[0];

            long duree = ctx.Chronometrer("LNK-18 clic lien géant", () => LnkAide.CliquerLien(lien));
            ctx.VerifierEgal(8192, recus?.Text.Length, "Longueur du libellé borné");
            ctx.Verifier(recus is { IsTextTruncated: true }, "IsTextTruncated vrai attendu");
            ctx.Journal($"LNK-18 terminé : libellé borné à 8192 en {duree} ms.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// LNK-19 — Double-clic rapide : deux levées, aucun état coincé
// =====================================================================
public sealed class Lnk19DoubleClic : ScenarioBase
{
    public override string Id => "LNK-19";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "LinkClicked : double-clic rapide";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Deux clics rapides sur le même lien : 2 levées (une par clic), 2 " +
        "ouvertures comptées, aucun état coincé après.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
                "[site](https://exemple.com)");
            int levees = 0;
            rtb.LinkClicked += (_, _) => levees++;
            Hyperlink lien = TxtAide.LiensApercu(rtb)[0];
            LnkAide.CliquerLien(lien);
            LnkAide.CliquerLien(lien);
            await ctx.PomperAsync();

            ctx.VerifierEgal(2, levees, "Levées au double-clic");
            ctx.VerifierEgal(2, LnkAide.Ouvertures(), "Ouvertures au double-clic");
            ctx.Journal("LNK-19 terminé : 2 clics = 2 levées = 2 ouvertures.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// FMT-01 — SelectedText partiel en éditeur
// =====================================================================
public sealed class Fmt01SelectionPartielle : ScenarioBase
{
    public override string Id => "FMT-01";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "SelectedText : sélection partielle en éditeur";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Une sélection partielle donne SelectedText = sous-chaîne exacte et " +
        "HasSelection = true.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "Bonjour le monde entier");
        LnkAide.Selectionner(rtb, 8, 10);
        await ctx.PomperAsync();
        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        ctx.Journal($"PIEGE-FMT01 sélection native=[{boite?.Selection.Text}] SelectedText=[{rtb.SelectedText}]");
        ctx.VerifierEgal(boite?.Selection.Text, rtb.SelectedText,
            "SelectedText = sélection native (parité)");
        ctx.VerifierEgal("le", rtb.SelectedText, "SelectedText partiel");
        ctx.Verifier(rtb.HasSelection, "HasSelection vrai attendu");
        ctx.Journal("FMT-01 terminé : sélection partielle exacte.");
    }
}

// =====================================================================
// FMT-02 — Aucune sélection / contrôle non chargé
// =====================================================================
public sealed class Fmt02SansSelection : ScenarioBase
{
    public override string Id => "FMT-02";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "SelectedText : vide et non chargé";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Sans sélection : SelectedText = \"\", HasSelection = false. Contrôle " +
        "pas encore chargé (jamais posé dans l'arbre) : mêmes valeurs, " +
        "ToggleBold = false, aucune exception.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var horsArbre = new RichTextBoxCustom();
        ctx.VerifierEgal("", horsArbre.SelectedText, "SelectedText hors arbre");
        ctx.Verifier(!horsArbre.HasSelection, "HasSelection hors arbre");
        ctx.Verifier(!horsArbre.ToggleBold(), "ToggleBold hors arbre = false");
        ctx.Verifier(horsArbre.SelectionIsBold == false, "SelectionIsBold hors arbre = false");

        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "Texte sans sélection.");
        ctx.VerifierEgal("", rtb.SelectedText, "SelectedText sans sélection");
        ctx.Verifier(!rtb.HasSelection, "HasSelection sans sélection");
        ctx.Journal("FMT-02 terminé : vide propre des deux côtés, aucune exception.");
    }
}

// =====================================================================
// FMT-03 — SelectedText en aperçu = texte rendu
// =====================================================================
public sealed class Fmt03SelectionApercu : ScenarioBase
{
    public override string Id => "FMT-03";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "SelectedText : aperçu = texte rendu";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "En aperçu Markdown, SelectedText donne le texte RENDU sélectionné (pas " +
        "la source), et pendant une édition de bloc il reflète toujours " +
        "l'aperçu (parité avec la sélection de la boîte d'aperçu), jamais le " +
        "champ d'édition.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx,
            "Un **gras** et du texte rendu.");
        RichTextBox? apercu = TxtAide.BoiteApercu(rtb);
        ctx.Verifier(apercu?.Document != null, "Aperçu introuvable");
        LnkAide.SelectionnerBoite(apercu!, 3, 7);
        await ctx.PomperAsync();
        ctx.VerifierEgal("gras", rtb.SelectedText, "SelectedText rendu (pas **gras**)");
        ctx.Verifier(rtb.HasSelection, "HasSelection en aperçu");

        // Pendant une édition de bloc : parité avec la boîte visible.
        TextBox? editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
        ctx.Verifier(editeur != null, "Édition de bloc non ouverte");
        editeur!.SelectAll();
        await ctx.PomperAsync();
        string attendu = TxtAide.BoiteApercu(rtb)?.Selection?.Text ?? string.Empty;
        ctx.VerifierEgal(attendu, rtb.SelectedText,
            "SelectedText pendant édition = sélection de l'aperçu, pas du champ d'édition");
        ctx.Journal("FMT-03 terminé : aperçu rendu lu, édition de bloc sans fuite.");
    }
}

// =====================================================================
// FMT-04 — ToggleBold : vues, TextChanged, Undo une unité
// =====================================================================
public sealed class Fmt04ToggleBoldVues : ScenarioBase
{
    public override string Id => "FMT-04";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "ToggleBold : vues fraîches et Undo en une unité";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "ToggleBold sur une sélection : retour true, SelectionIsBold = true, " +
        "Text inchangé, TextChanged levé (formatage seul), StyledText contient " +
        "[bold] et MarkdownText **, et Undo() restaure l'état d'avant en une " +
        "seule unité (re-vérification adverse TXT-07).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "Un mot important ici.");
        int changements = 0;
        rtb.TextChanged += (_, _) => changements++;
        LnkAide.Selectionner(rtb, 3, 6); // « mot »
        await ctx.PomperAsync();
        string texteAvant = rtb.Text ?? string.Empty;

        ctx.Verifier(rtb.ToggleBold(), "ToggleBold = true attendu");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == true, "SelectionIsBold après bascule");
        ctx.VerifierEgal(texteAvant, rtb.Text, "Text inchangé par le formatage");
        ctx.Verifier(changements >= 1, "TextChanged levé (formatage seul)");
        ctx.Verifier((rtb.StyledText ?? string.Empty).Contains("[bold]mot[/bold]"),
            "StyledText frais : " + rtb.StyledText);
        ctx.Verifier((rtb.MarkdownText ?? string.Empty).Contains("**mot**"),
            "MarkdownText frais : " + rtb.MarkdownText);

        rtb.Undo();
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == false, "Une unité Undo suffit à défaire le gras");
        ctx.Verifier(!(rtb.StyledText ?? string.Empty).Contains("[bold]"),
            "StyledText après Undo : " + rtb.StyledText);
        ctx.Journal("FMT-04 terminé : gras posé, vues fraîches, Undo en une unité.");
    }
}

// =====================================================================
// FMT-05 — Double bascule et deux unités Undo
// =====================================================================
public sealed class Fmt05DoubleBascule : ScenarioBase
{
    public override string Id => "FMT-05";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "ToggleBold : double bascule, deux Undo";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "ToggleBold deux fois revient à normal ; deux unités Undo distinctes " +
        "défont les deux bascules pas à pas.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "Mot à basculer.");
        LnkAide.Selectionner(rtb, 0, 3);
        await ctx.PomperAsync();
        ctx.Verifier(rtb.ToggleBold(), "Première bascule");
        ctx.Verifier(rtb.SelectionIsBold == true, "Gras après 1re bascule");
        ctx.Verifier(rtb.ToggleBold(), "Deuxième bascule");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == false, "Normal après 2e bascule");

        rtb.Undo();
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == true, "Undo 1 : retour au gras (unité distincte)");
        rtb.Undo();
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == false, "Undo 2 : retour au normal");
        ctx.Journal("FMT-05 terminé : double bascule et Undo pas à pas.");
    }
}

// =====================================================================
// FMT-06 — Sélection mixte : état null, uniformisation
// =====================================================================
public sealed class Fmt06SelectionMixte : ScenarioBase
{
    public override string Id => "FMT-06";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "ToggleBold : sélection mixte";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Sélection moitié gras : SelectionIsBold = null avant ; premier " +
        "ToggleBold uniformise en gras partout ; deuxième retire partout.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "abcdefghij");
        LnkAide.Selectionner(rtb, 0, 5);
        await ctx.PomperAsync();
        ctx.Verifier(rtb.ToggleBold(), "Gras sur la première moitié");
        LnkAide.Selectionner(rtb, 0, 10);
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == null,
            "SelectionIsBold mixte = null attendu, reçu " + rtb.SelectionIsBold);
        ctx.Verifier(rtb.ToggleBold(), "Uniformisation");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == true, "Tout gras après uniformisation");
        ctx.Verifier(rtb.ToggleBold(), "Retrait");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == false, "Rien gras après retrait");
        ctx.Journal("FMT-06 terminé : mixte lu null, uniformisé puis retiré.");
    }
}

// =====================================================================
// FMT-07 — Curseur seul : format armé pour la frappe
// =====================================================================
public sealed class Fmt07CurseurSeul : ScenarioBase
{
    public override string Id => "FMT-07";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "ToggleItalic : curseur seul, format armé";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Curseur seul : ToggleItalic arme l'italique sans lever de TextChanged " +
        "fantôme ; le texte ensuite inséré au curseur est en italique (même " +
        "comportement que la barre interne).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "ab");
        int changements = 0;
        rtb.TextChanged += (_, _) => changements++;
        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        boite!.CaretPosition = LnkAide.PositionTexte(boite, 1);
        await ctx.PomperAsync();
        int avant = changements;

        ctx.Verifier(rtb.ToggleItalic(), "ToggleItalic curseur seul = true");
        await ctx.PomperAsync();
        // Piège journal-seul (journal 289, FMT-07) : compteurs
        // et état armé avant l'assertion fantôme.
        ctx.Journal($"PIEGE-FMT07 changementsAvant={avant} changementsApres={changements} "
            + $"SelectionIsItalic={rtb.SelectionIsItalic} texte=«{rtb.Text}»");
        ctx.VerifierEgal(avant, changements, "Aucun TextChanged fantôme avant la frappe");

        boite.Selection.Text = "x";
        await ctx.PomperAsync();
        LnkAide.Selectionner(rtb, 1, 2);
        await ctx.PomperAsync();
        ctx.VerifierEgal("axb", rtb.Text, "Texte après insertion au curseur");
        ctx.Verifier(rtb.SelectionIsItalic == true,
            "Le caractère inséré porte l'italique armé, reçu " + rtb.SelectionIsItalic);
        ctx.Journal("FMT-07 terminé : format armé au curseur, frappe en italique.");
    }
}

// =====================================================================
// FMT-08 — IsReadOnly : aucun contournement
// =====================================================================
public sealed class Fmt08LectureSeule : ScenarioBase
{
    public override string Id => "FMT-08";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Formatage externe : IsReadOnly refuse tout";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "IsReadOnly = true : toutes les méthodes de formatage retournent false, " +
        "le document est inchangé et aucun TextChanged ne part (le chemin " +
        "programmatique ne contourne pas la lecture seule).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "Texte protégé.");
        LnkAide.Selectionner(rtb, 0, 5);
        await ctx.PomperAsync();
        rtb.IsReadOnly = true;
        int changements = 0;
        rtb.TextChanged += (_, _) => changements++;
        string avant = rtb.StyledText ?? string.Empty;

        ctx.Verifier(!rtb.ToggleBold(), "ToggleBold lecture seule");
        ctx.Verifier(!rtb.ToggleItalic(), "ToggleItalic lecture seule");
        ctx.Verifier(!rtb.ToggleUnderline(), "ToggleUnderline lecture seule");
        ctx.Verifier(!rtb.ToggleStrikethrough(), "ToggleStrikethrough lecture seule");
        ctx.Verifier(!rtb.ApplyColor(Colors.Red), "ApplyColor lecture seule");
        ctx.Verifier(!rtb.ApplyHighlight(), "ApplyHighlight lecture seule");
        ctx.Verifier(!rtb.ApplyFontFamily("Georgia"), "ApplyFontFamily lecture seule");
        ctx.Verifier(!rtb.ApplyFontSize(20), "ApplyFontSize lecture seule");
        ctx.Verifier(!rtb.ApplyAlignment(TextAlignment.Center), "ApplyAlignment lecture seule");
        ctx.Verifier(!rtb.ToggleBulletedList(), "ToggleBulletedList lecture seule");
        ctx.Verifier(!rtb.ToggleNumberedList(), "ToggleNumberedList lecture seule");
        await ctx.PomperAsync();
        ctx.VerifierEgal(avant, rtb.StyledText, "Document inchangé en lecture seule");
        ctx.VerifierEgal(0, changements, "TextChanged en lecture seule");
        ctx.Journal("FMT-08 terminé : 11 méthodes refusées, document intact.");
    }
}

// =====================================================================
// FMT-09 — Aperçu Markdown : formatage refusé
// =====================================================================
public sealed class Fmt09ApercuRefuse : ScenarioBase
{
    public override string Id => "FMT-09";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Formatage externe : aperçu Markdown refuse";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "En aperçu Markdown, les méthodes de formatage retournent false : ni " +
        "l'aperçu ni l'éditeur caché ne changent, la source est inchangée " +
        "(comme les boutons désactivés de la barre).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx, "Source **markdown** ici.");
        string sourceAvant = rtb.Text ?? string.Empty;
        string apercuAvant = TxtAide.TexteApercu(rtb);

        ctx.Verifier(!rtb.ToggleBold(), "ToggleBold en aperçu");
        ctx.Verifier(!rtb.ApplyColor(Colors.Red), "ApplyColor en aperçu");
        ctx.Verifier(!rtb.ToggleBulletedList(), "ToggleBulletedList en aperçu");
        await ctx.PomperAsync();
        ctx.VerifierEgal(sourceAvant, rtb.Text, "Source inchangée en aperçu");
        ctx.VerifierEgal(apercuAvant, TxtAide.TexteApercu(rtb), "Aperçu inchangé");
        ctx.Journal("FMT-09 terminé : aperçu refuse le formatage, rien ne bouge.");
    }
}

// =====================================================================
// FMT-10 — Barre externe : focus volé puis rendu à l'éditeur
// =====================================================================
public sealed class Fmt10FocusBarreExterne : ScenarioBase
{
    public override string Id => "FMT-10";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Barre externe : focus rendu à l'éditeur";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un bouton externe focalisable vole le focus, puis ToggleBold s'applique " +
        "à la sélection conservée et le focus revient à l'éditeur : la frappe " +
        "immédiate reste possible au bon endroit.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "Sélectionne ce mot-ci.");
        var bouton = new Button { Content = "Gras", Width = 90, Height = 32 };
        ctx.Zone.Children.Add(bouton);
        LnkAide.Selectionner(rtb, 14, 17); // « mot »
        await ctx.PomperAsync();
        bouton.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(Keyboard.FocusedElement == bouton, "Focus volé par le bouton externe");

        ctx.Verifier(rtb.ToggleBold(), "ToggleBold depuis la barre externe");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == true, "Gras appliqué malgré le vol de focus");
        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(boite is { IsKeyboardFocused: true },
            "Focus revenu à l'éditeur, focus actuel : " + Keyboard.FocusedElement?.GetType().Name);
        ctx.Journal("FMT-10 terminé : sélection conservée, focus rendu à l'éditeur.");
    }
}

// =====================================================================
// FMT-11 — Édition de bloc en cours : refus propre
// =====================================================================
public sealed class Fmt11EditionBloc : ScenarioBase
{
    public override string Id => "FMT-11";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Formatage externe : édition de bloc en cours";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Pendant une édition de bloc, ToggleBold retourne false, l'édition en " +
        "cours reste intacte et sa confirmation normale fonctionne ensuite.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.ApercuAsync(ctx, "Bloc en édition.");
        TextBox? editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
        ctx.Verifier(editeur != null, "Édition de bloc non ouverte");
        editeur!.Text = "Bloc modifié en cours.";
        await ctx.PomperAsync();

        ctx.Verifier(!rtb.ToggleBold(), "ToggleBold pendant édition de bloc");
        ctx.VerifierEgal("Bloc modifié en cours.", editeur.Text, "Édition intacte après refus");

        // Confirmation normale (chemin interne, par réflexion
        // comme les autres déclenchements de chemins réels).
        typeof(RichTextBoxCustom)
            .GetMethod("TerminerEditionBloc", BindingFlags.NonPublic | BindingFlags.Instance)
            ?.Invoke(rtb, new object[] { false });
        await ctx.PomperAsync();
        ctx.Verifier((rtb.Text ?? string.Empty).Contains("Bloc modifié en cours."),
            "Confirmation après refus : " + rtb.Text);
        ctx.Journal("FMT-11 terminé : refus pendant édition, confirmation normale.");
    }
}

// =====================================================================
// FMT-12 — Gros document : 100 000 caractères
// =====================================================================
public sealed class Fmt12GrosDocument : ScenarioBase
{
    public override string Id => "FMT-12";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Formatage externe : sélection de 100 000 caractères";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Sélection de 100 000 caractères : ToggleBold et lectures répétées de " +
        "SelectedText restent bornés (pas de gel), SelectedText exact.";

    // Coût dominant mesuré : formatage natif WPF d'une
    // sélection de 100 000 caractères + allocations
    // SelectedText répétées (100 000 caractères chacune) —
    // plafond relevé avec cette justification (règle plafonds
    // absolus 2026-12-07).
    public override long SeuilLentMs => 8000;

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string gros = TxtAide.ConstruireTexte(100000);
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, gros);
        rtb.SelectAll();
        await ctx.PomperAsync();

        bool ok = false;
        long duree = ctx.Chronometrer("FMT-12 ToggleBold 100k", () => ok = rtb.ToggleBold());
        ctx.Verifier(ok, "ToggleBold sur 100 000 caractères");
        ctx.Verifier(rtb.SelectionIsBold == true, "Tout gras sur 100 000 caractères");

        string lu = string.Empty;
        long dureeLecture = ctx.Chronometrer("FMT-12 SelectedText x5", () =>
        {
            for (int i = 0; i < 5; i++) lu = rtb.SelectedText;
        });
        ctx.Verifier(lu.Length >= 100000,
            "SelectedText géant exact (longueur " + lu.Length + ")");
        // Journal 288 : +2 = le « \r\n » de fin de paragraphe
        // que TextRange.Text natif ajoute quand la sélection
        // couvre la fin du paragraphe (SelectAll) — parité
        // native / Ctrl+C, pas un décalage librairie.
        // Assertion renforcée : contenu exact + suffixe exact.
        ctx.VerifierEgal(gros.Length + 2, lu.Length,
            "Longueur SelectedText = texte posé + CRLF de fin de paragraphe natif");
        ctx.Verifier(lu.EndsWith("\r\n", StringComparison.Ordinal)
            && string.Equals(lu[..^2], gros, StringComparison.Ordinal),
            "SelectedText géant = texte posé exact + suffixe CRLF natif");
        ctx.Journal($"FMT-12 terminé : bascule {duree} ms, 5 lectures {dureeLecture} ms.");
    }
}

// =====================================================================
// FMT-13 — Appels depuis un thread d'arrière-plan (TPL-10)
// =====================================================================
public sealed class Fmt13ThreadArrierePlan : ScenarioBase
{
    public override string Id => "FMT-13";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Formatage externe : thread d'arrière-plan";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "ToggleBold et SelectedText appelés depuis un thread d'arrière-plan : " +
        "renvoi synchrone TPL-10, résultat correct, aucune exception " +
        "d'affinité.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "Mot en arrière-plan.");
        LnkAide.Selectionner(rtb, 0, 3);
        await ctx.PomperAsync();

        bool ok = await Task.Run(() => rtb.ToggleBold());
        ctx.Verifier(ok, "ToggleBold depuis un thread d'arrière-plan");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == true, "Gras appliqué via TPL-10");
        string lu = await Task.Run(() => rtb.SelectedText);
        ctx.VerifierEgal("Mot", lu, "SelectedText depuis un thread d'arrière-plan");
        ctx.Journal("FMT-13 terminé : TPL-10 des deux côtés, aucune exception d'affinité.");
    }
}

// =====================================================================
// FMT-14 — Parité barre interne ↔ méthodes publiques
// =====================================================================
public sealed class Fmt14PariteBarreInterne : ScenarioBase
{
    public override string Id => "FMT-14";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Parité barre interne et méthodes publiques";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Bouton Gras interne puis ToggleBold() : deux bascules nettes (retour " +
        "normal), et l'état coché du bouton interne reste d'accord avec " +
        "SelectionIsBold après chaque geste (un seul mécanisme).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var rtb = new RichTextBoxCustom
        {
            Width = 420, Height = 160, ShowToolbar = true, Text = "Mot de parité."
        };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        LnkAide.Selectionner(rtb, 0, 3);
        await ctx.PomperAsync();

        var boutonGras = TxtAide.Champ<System.Windows.Controls.Primitives.ToggleButton>(rtb, "_btnGras");
        ctx.Verifier(boutonGras != null, "Bouton Gras interne introuvable");
        boutonGras!.RaiseEvent(new RoutedEventArgs(
            System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == true, "Gras par le bouton interne");
        ctx.Verifier(boutonGras.IsChecked == true, "Bouton interne coché après son clic");

        ctx.Verifier(rtb.ToggleBold(), "ToggleBold public");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsBold == false, "Normal après ToggleBold public");
        ctx.Verifier(boutonGras.IsChecked == false,
            "Bouton interne resynchronisé après la méthode publique");
        ctx.Journal("FMT-14 terminé : barre interne et API publique d'accord.");
    }
}

// =====================================================================
// FMT-15 — ToggleBold sur une sélection contenant un lien
// =====================================================================
public sealed class Fmt15SelectionAvecLien : ScenarioBase
{
    public override string Id => "FMT-15";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "ToggleBold : sélection contenant un lien";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "ToggleBold sur une sélection contenant un lien StyledText : le gras " +
        "s'applique, le Hyperlink survit (même NavigateUri) et le clic suivant " +
        "lève LinkClicked normalement.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        Action restaurer = LnkAide.ActiverSimulation();
        try
        {
            var rtb = new RichTextBoxCustom { Width = 420, Height = 140 };
            ctx.Zone.Children.Add(rtb);
            await ctx.PomperAsync();
            rtb.StyledText = "Voir [link=https://exemple.com]le site[/link] ici.";
            await ctx.PomperAsync();
            rtb.SelectAll();
            await ctx.PomperAsync();

            ctx.Verifier(rtb.ToggleBold(), "ToggleBold sur sélection avec lien");
            await ctx.PomperAsync();
            List<Hyperlink> liens = LnkAide.LiensDocument(rtb.Document);
            ctx.VerifierEgal(1, liens.Count, "Hyperlink survivant après gras");
            ctx.VerifierEgal("https://exemple.com/", liens[0].NavigateUri?.AbsoluteUri,
                "NavigateUri intact après gras");

            int levees = 0;
            rtb.LinkClicked += (_, e) => { levees++; e.Handled = true; };
            LnkAide.CliquerLien(liens[0]);
            await ctx.PomperAsync();
            ctx.VerifierEgal(1, levees, "LinkClicked après formatage du lien");
            ctx.Journal("FMT-15 terminé : lien formaté, vivant et cliquable.");
        }
        finally { restaurer(); }
    }
}

// =====================================================================
// FMT-16 — Couleurs : ApplyColor / ApplyHighlight et mémoire
// =====================================================================
public sealed class Fmt16Couleurs : ScenarioBase
{
    public override string Id => "FMT-16";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "ApplyColor / ApplyHighlight : poses et mémoire";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "ApplyColor(Color) pose et mémorise ; ApplyColor() réapplique la " +
        "dernière couleur sur une autre sélection ; réappliquer la même " +
        "couleur ne crée pas d'unité Undo fantôme. ApplyHighlight(Color) pose " +
        "et mémorise ; ApplyHighlight() bascule (retire si déjà la couleur " +
        "courante, comme le bouton interne).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "rouge puis bleu ici");
        RichTextBox? boite = TxtAide.BoiteInterne(rtb);

        Color CouleurSelection(DependencyProperty propriete)
            => boite!.Selection.GetPropertyValue(propriete) is SolidColorBrush p
                ? p.Color : Colors.Transparent;

        LnkAide.Selectionner(rtb, 0, 5); // « rouge »
        await ctx.PomperAsync();
        ctx.Verifier(rtb.ApplyColor(Colors.Red), "ApplyColor(Red)");
        await ctx.PomperAsync();
        ctx.VerifierEgal(Colors.Red, CouleurSelection(TextElement.ForegroundProperty),
            "Couleur posée");

        // Mémoire : ApplyColor() sur « bleu » réapplique le rouge.
        LnkAide.Selectionner(rtb, 11, 15); // « bleu »
        await ctx.PomperAsync();
        ctx.Verifier(rtb.ApplyColor(), "ApplyColor() mémoire");
        await ctx.PomperAsync();
        ctx.VerifierEgal(Colors.Red, CouleurSelection(TextElement.ForegroundProperty),
            "Dernière couleur réappliquée");

        // Même valeur : aucune unité Undo fantôme (Undo défait
        // l'application mémoire, pas un no-op).
        ctx.Verifier(rtb.ApplyColor(Colors.Red), "ApplyColor même couleur");
        rtb.Undo();
        await ctx.PomperAsync();
        ctx.Verifier(CouleurSelection(TextElement.ForegroundProperty) != Colors.Red,
            "Undo après même-valeur : l'unité réelle est défaite (pas de fantôme)");

        // Surlignage : pose puis bascule de retrait.
        LnkAide.Selectionner(rtb, 0, 5);
        await ctx.PomperAsync();
        ctx.Verifier(rtb.ApplyHighlight(Colors.Yellow), "ApplyHighlight(Yellow)");
        await ctx.PomperAsync();
        ctx.VerifierEgal(Colors.Yellow, CouleurSelection(TextElement.BackgroundProperty),
            "Surlignage posé");
        ctx.Verifier(rtb.ApplyHighlight(), "ApplyHighlight() bascule de retrait");
        await ctx.PomperAsync();
        ctx.Verifier(boite!.Selection.GetPropertyValue(TextElement.BackgroundProperty)
                is not SolidColorBrush,
            "Surlignage retiré par la bascule");
        ctx.Journal("FMT-16 terminé : couleurs posées, mémoire et bascule prouvées.");
    }
}

// =====================================================================
// FMT-17 — Police, taille, alignement, listes et gardes de valeurs
// =====================================================================
public sealed class Fmt17PoliceTailleAlignementListes : ScenarioBase
{
    public override string Id => "FMT-17";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "ApplyFontFamily/Size/Alignment et listes";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "ApplyFontFamily pose la police (nom vide refusé), ApplyFontSize borne " +
        "dans [6, 200] (NaN refusé), ApplyAlignment centre le paragraphe " +
        "(valeur hors énumération refusée), ToggleBulletedList et " +
        "ToggleNumberedList basculent les listes — chaque pose = une unité " +
        "Undo.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "Premier paragraphe.\n\nDeuxième paragraphe.");
        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        LnkAide.Selectionner(rtb, 0, 7);
        await ctx.PomperAsync();

        ctx.Verifier(rtb.ApplyFontFamily("Georgia"), "ApplyFontFamily(Georgia)");
        await ctx.PomperAsync();
        var police = boite!.Selection.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily;
        ctx.VerifierEgal("Georgia", police?.Source, "Police posée");
        ctx.Verifier(!rtb.ApplyFontFamily(""), "ApplyFontFamily vide refusé");
        ctx.Verifier(!rtb.ApplyFontFamily(new string('x', 300)), "ApplyFontFamily trop long refusé");

        ctx.Verifier(rtb.ApplyFontSize(9999), "ApplyFontSize(9999) bornée");
        await ctx.PomperAsync();
        ctx.VerifierEgal(200.0,
            boite.Selection.GetPropertyValue(TextElement.FontSizeProperty) as double?,
            "Taille bornée à 200");
        ctx.Verifier(!rtb.ApplyFontSize(double.NaN), "ApplyFontSize(NaN) refusé");

        ctx.Verifier(rtb.ApplyAlignment(TextAlignment.Center), "ApplyAlignment(Center)");
        await ctx.PomperAsync();
        ctx.VerifierEgal(TextAlignment.Center,
            boite.Selection.GetPropertyValue(Paragraph.TextAlignmentProperty) as TextAlignment?,
            "Alignement centré");
        ctx.Verifier(!rtb.ApplyAlignment((TextAlignment)99), "ApplyAlignment hors énumération refusé");

        ctx.Verifier(rtb.ToggleBulletedList(), "ToggleBulletedList");
        await ctx.PomperAsync();
        ctx.Verifier(boite.Document.Blocks.FirstBlock is List,
            "Premier bloc devenu liste à puces");
        ctx.Verifier(rtb.ToggleBulletedList(), "ToggleBulletedList retrait");
        await ctx.PomperAsync();
        ctx.Verifier(boite.Document.Blocks.FirstBlock is Paragraph,
            "Liste à puces retirée");

        ctx.Verifier(rtb.ToggleNumberedList(), "ToggleNumberedList");
        await ctx.PomperAsync();
        var liste = boite.Document.Blocks.FirstBlock as List;
        ctx.Verifier(liste is { MarkerStyle: TextMarkerStyle.Decimal },
            "Liste numérotée (Decimal) attendue");
        rtb.Undo();
        await ctx.PomperAsync();
        ctx.Verifier(boite.Document.Blocks.FirstBlock is Paragraph,
            "Undo en une unité : numérotation défaite");
        ctx.Journal("FMT-17 terminé : police, taille bornée, alignement, listes et gardes.");
    }
}

// =====================================================================
// FMT-18 — Souligné / barré et états mixtes
// =====================================================================
public sealed class Fmt18SouligneBarre : ScenarioBase
{
    public override string Id => "FMT-18";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "ToggleUnderline / ToggleStrikethrough et états";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "ToggleUnderline et ToggleStrikethrough basculent indépendamment (les " +
        "deux décorations coexistent), SelectionIsUnderline/Strikethrough " +
        "lisent true/false, et une sélection mixte lit null.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        RichTextBoxCustom rtb = await LnkAide.EditeurAsync(ctx, "abcdefghij");
        LnkAide.Selectionner(rtb, 0, 5);
        await ctx.PomperAsync();
        ctx.Verifier(rtb.ToggleUnderline(), "ToggleUnderline");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsUnderline == true, "Souligné lu");
        ctx.Verifier(rtb.ToggleStrikethrough(), "ToggleStrikethrough");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsStrikethrough == true, "Barré lu");
        ctx.Verifier(rtb.SelectionIsUnderline == true,
            "Souligné conservé après l'ajout du barré (décorations indépendantes)");

        LnkAide.Selectionner(rtb, 0, 10);
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsUnderline == null,
            "Souligné mixte = null, reçu " + rtb.SelectionIsUnderline);
        ctx.Verifier(rtb.ToggleUnderline(), "Uniformisation du souligné");
        await ctx.PomperAsync();
        // Piège journal-seul (journal 289, FMT-18) : lectures
        // des deux décorations après uniformisation — la
        // première moitié porte aussi le barré, donc des
        // collections différentes entre segments.
        ctx.Journal($"PIEGE-FMT18 apresUniformisation SelectionIsUnderline={rtb.SelectionIsUnderline} "
            + $"SelectionIsStrikethrough={rtb.SelectionIsStrikethrough} "
            + $"selection=«{rtb.SelectedText}»");
        ctx.Verifier(rtb.SelectionIsUnderline == true, "Souligné uniformisé");
        ctx.Verifier(rtb.ToggleUnderline(), "Retrait du souligné");
        await ctx.PomperAsync();
        ctx.Verifier(rtb.SelectionIsUnderline == false, "Souligné retiré partout");
        ctx.Journal("FMT-18 terminé : décorations indépendantes, mixte lu null.");
    }
}
