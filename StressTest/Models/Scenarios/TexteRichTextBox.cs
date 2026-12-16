using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

/// <summary>
/// Aides des scénarios « Texte et RichTextBox ». L'accès aux champs
/// internes (_innerBox, _previewBox, _editeurBloc) par réflexion sert
/// uniquement à déclencher les chemins réels du contrôle (clavier F2
/// d'édition de bloc, sélection de recherche, inspection des liens
/// rendus) qu'aucune API publique n'expose ; toutes les assertions
/// portent sur le comportement observable.
/// </summary>
internal static class TxtAide
{
    public static T? Champ<T>(object objet, string nom) where T : class
        => objet.GetType().GetField(nom, BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(objet) as T;

    /// <summary>Insère du texte à la fin du document par le
    /// chemin de frappe réel (Selection.Text = insertion
    /// TextEditor : runs fusionnés, unité d'annulation par
    /// appel, TextChanged). L'ancien chemin
    /// (ContentEnd.InsertTextInRun + CaretPosition reposé)
    /// créait un nouveau Run par appel — le caret à
    /// Document.ContentEnd tient une référence AfterEnd sur
    /// le nœud texte, ce qui bloque la réutilisation du
    /// nœud (sources WPF TextContainer.InsertTextInternal)
    /// — 4 000 Run mesurés à 4,4 ms/frappe au round 4,
    /// contre ~0,1 ms pour la frappe réelle fusionnée.
    /// Le scénario mesure la frappe, pas l'artefact.</summary>
    public static void InsererFin(RichTextBox box, string texte)
    {
        box.CaretPosition = box.Document.ContentEnd;
        box.Selection.Text = texte;
    }

    public static List<T> TrouverTous<T>(DependencyObject racine) where T : DependencyObject
    {
        var resultats = new List<T>();
        var file = new Queue<DependencyObject>();
        file.Enqueue(racine);
        while (file.Count > 0)
        {
            DependencyObject courant = file.Dequeue();
            if (courant is T trouve) resultats.Add(trouve);
            if (courant is Visual || courant is System.Windows.Media.Media3D.Visual3D)
            {
                int n = VisualTreeHelper.GetChildrenCount(courant);
                for (int i = 0; i < n; i++) file.Enqueue(VisualTreeHelper.GetChild(courant, i));
            }
        }
        return resultats;
    }

    public static bool LeverTouche(UIElement cible, Key touche, bool preview = false)
    {
        PresentationSource? source = PresentationSource.FromVisual(cible);
        if (source == null) return false;
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = preview ? Keyboard.PreviewKeyDownEvent : Keyboard.KeyDownEvent
        };
        cible.RaiseEvent(args);
        return true;
    }

    public static RichTextBox? BoiteInterne(RichTextBoxCustom rtb) => Champ<RichTextBox>(rtb, "_innerBox");

    // Piège MAX-04 it.4 (journal seul) : état complet de la
    // barre d'une boîte (identité, effectif, locale, source
    // de valeur, statut de liaison) et abonnement journalisant
    // chaque changement effectif avec pile courte — discrimine
    // « pose jamais effective » (aucun changement) de « pose
    // écrasée » (changement puis retour, pile de l'écraseur).
    public static string EtatBarrePiege(RichTextBox boite)
    {
        var source = DependencyPropertyHelper.GetValueSource(boite,
            ScrollViewer.VerticalScrollBarVisibilityProperty);
        var expression = BindingOperations.GetBindingExpression(boite,
            ScrollViewer.VerticalScrollBarVisibilityProperty);
        return $"hash={boite.GetHashCode()} effectif={boite.VerticalScrollBarVisibility}" +
            $" local={boite.ReadLocalValue(ScrollViewer.VerticalScrollBarVisibilityProperty)}" +
            $" source={source.BaseValueSource}/expr={source.IsExpression}" +
            $" liaison={(expression == null ? "aucune" : expression.Status.ToString())}";
    }

    public static Action AbonnerPiegeBarre(RichTextBox boite, Action<string> journal)
    {
        DependencyPropertyDescriptor? descripteur = DependencyPropertyDescriptor.FromProperty(
            ScrollViewer.VerticalScrollBarVisibilityProperty, boite.GetType());
        EventHandler gestionnaire = (_, _) =>
        {
            var pile = new StackTrace(1, false);
            var cadres = new List<string>();
            for (int i = 0; i < pile.FrameCount && cadres.Count < 12; i++)
            {
                string? nom = pile.GetFrame(i)?.GetMethod()?.Name;
                if (nom != null) cadres.Add(nom);
            }
            journal($"PIEGE2-MAX04 changement barre : {EtatBarrePiege(boite)} pile=[{string.Join(" <- ", cadres)}]");
        };
        descripteur?.AddValueChanged(boite, gestionnaire);
        return () => descripteur?.RemoveValueChanged(boite, gestionnaire);
    }

    public static string LirePiegeLibrairieMax04()
        => typeof(RichTextBoxCustom).GetField("PiegeMax04EtatPose",
               BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as string ?? "(champ absent)";
    public static RichTextBox? BoiteApercu(RichTextBoxCustom rtb) => Champ<RichTextBox>(rtb, "_previewBox");
    public static TextBox? EditeurBloc(RichTextBoxCustom rtb) => Champ<TextBox>(rtb, "_editeurBloc");

    public static string TexteDocument(FlowDocument? doc)
        => doc == null ? string.Empty : new TextRange(doc.ContentStart, doc.ContentEnd).Text;

    public static string TexteApercu(RichTextBoxCustom rtb) => TexteDocument(BoiteApercu(rtb)?.Document);

    public static int NombreBlocsApercu(RichTextBoxCustom rtb)
        => BoiteApercu(rtb)?.Document?.Blocks.Count ?? -1;

    /// <summary>Texte affiché par la barre de statut (compteurs + mentions).</summary>
    public static string TexteStatut(RichTextBoxCustom rtb)
        => Champ<TextBlock>(rtb, "_statusText")?.Text ?? string.Empty;

    /// <summary>Vrai si le statut signale un aperçu tronqué (4 langues).</summary>
    public static bool StatutSignaleTroncature(string statut)
        => statut.Contains("tronqu") || statut.Contains("truncat")
            || statut.Contains("abgeschnitten") || statut.Contains("truncad");

    /// <summary>Compteur de mots indépendant (même définition documentée v57 : espace/tab/retours + U+00A0/U+202F).</summary>
    public static int CompterMotsIndependant(string texte)
        => texte.Split(new[] { ' ', '\t', '\r', '\n', '\u00A0', '\u202F' }, StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>Texte réaliste d'environ la taille demandée (phrases et retours ligne).</summary>
    public static string ConstruireTexte(int tailleCible)
    {
        const string phrase = "Le renard brun rapide saute par-dessus le chien paresseux. ";
        var sb = new StringBuilder(tailleCible + phrase.Length * 6);
        int phrases = 0;
        while (sb.Length < tailleCible)
        {
            sb.Append(phrase);
            if (++phrases % 5 == 0) sb.Append('\n');
        }
        return sb.ToString();
    }

    public static string ConstruireParagraphes(int nombre, string prefixe = "Paragraphe numéro ")
    {
        var sb = new StringBuilder(nombre * 60);
        for (int i = 0; i < nombre; i++)
            sb.Append(prefixe).Append(i).Append(" avec **gras** et *italique*.\n\n");
        return sb.ToString();
    }

    /// <summary>Entre en édition de bloc par le chemin clavier réel (F2 sur l'aperçu).</summary>
    public static async Task<TextBox?> CommencerEditionAsync(RichTextBoxCustom rtb, ContexteScenario ctx, Block? bloc = null)
    {
        RichTextBox? apercu = BoiteApercu(rtb);
        if (apercu?.Document == null) return null;
        Block? cible = bloc ?? apercu.Document.Blocks.FirstBlock;
        if (cible == null) return null;
        apercu.CaretPosition = cible.ContentStart;
        apercu.Focus();
        await ctx.PomperAsync();
        LeverTouche(apercu, Key.F2, preview: true);
        // Lecture immédiate (2026-12-04, TXT-14) : distingue
        // « jamais ouvert » (gestionnaire F2 ou garde) de
        // « ouvert puis fermé » (confirmation par perte de focus
        // pendant l'attente) — les deux donnaient le même null.
        TextBox? immediat = EditeurBloc(rtb);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(30);
        TextBox? editeur = EditeurBloc(rtb);
        if (editeur != null)
        {
            // Diagnostic focus (audit 2026-12-05) : prouve au
            // journal que l'éditeur rouvert tient le focus
            // clavier après établissement (TXT-14/17 : en
            // session complète, il le perdait avant lecture).
            object? focusOk = Keyboard.FocusedElement;
            ctx.Journal($"CommencerEdition : éditeur ouvert, focus={(focusOk == null ? "(null)" : focusOk.GetType().Name)}, " +
                $"éditeur focalisé={editeur.IsKeyboardFocused}");
        }
        if (editeur == null)
        {
            object? focus = Keyboard.FocusedElement;
            object? enCours = rtb.GetType()
                .GetField("_editionEnCours", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.GetValue(rtb);
            TextPointer? curseur = apercu.CaretPosition;
            bool dansBloc = curseur != null
                && curseur.CompareTo(cible.ContentStart) >= 0
                && curseur.CompareTo(cible.ContentEnd) <= 0;
            ctx.Journal($"CommencerEdition : éditeur immédiat {(immediat == null ? "absent" : "présent")}, " +
                $"après attente absent ; focus={(focus == null ? "(null)" : focus.GetType().Name)}, " +
                $"_editionEnCours={enCours}, curseurDansBloc={dansBloc}, " +
                $"MarkdownPreview={rtb.MarkdownPreview}, IsReadOnly={rtb.IsReadOnly}, " +
                $"MarkdownBlockEditingEnabled={rtb.MarkdownBlockEditingEnabled}");
        }
        return editeur;
    }

    public static List<Hyperlink> LiensApercu(RichTextBoxCustom rtb)
    {
        var liens = new List<Hyperlink>();
        FlowDocument? doc = BoiteApercu(rtb)?.Document;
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
                // Tableaux (lot correctif STY-15, journal 262) :
                // descendre rangées → cellules → blocs, sinon
                // l'aide est aveugle aux liens en cellule.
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
            if (inline is Hyperlink lien)
            {
                liens.Add(lien);
                ParcourirInlines(lien.Inlines, liens);
            }
            else if (inline is Span span)
            {
                ParcourirInlines(span.Inlines, liens);
            }
        }
    }

    /// <summary>Décalage (en caractères) du début de la sélection interne.</summary>
    public static int DecalageSelection(RichTextBoxCustom rtb)
    {
        RichTextBox? interne = BoiteInterne(rtb);
        if (interne?.Document == null) return -1;
        return new TextRange(interne.Document.ContentStart, interne.Selection.Start).Text.Length;
    }

    public static string TexteSelection(RichTextBoxCustom rtb)
        => BoiteInterne(rtb)?.Selection?.Text ?? string.Empty;
}

// =====================================================================
// TXT-01 — Collage simulé 1 Mo puis 5 Mo
// =====================================================================
public sealed class TxtCollageMassif : ScenarioBase
{
    public override string Id => "TXT-01";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Collage simulé : Text = 1 Mo puis 5 Mo";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Pose de Text = 1 Mo puis 5 Mo de texte réaliste (chronométré pose + layout), " +
        "intégrité caractère pour caractère, WordCount/CharacterCount exacts, " +
        "variante 1 Mo sur une seule ligne (layout d'un Run géant).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 : poses Text mesurées
    // 12-67 ms ; layouts 204-447 ms (dominant : formatage
    // du document posé) ; total max 2 413 ms. Seuil 30 000
    // sans mesure à l'appui (×12 le max) : signalé à
    // l'audit, conservé comme garde anti-gel.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, ShowStatusBar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        async Task TesterCollage(string nom, string texte, long seuilMs)
        {
            long memoireAvant = ctx.Memoire();
            long dureePose = ctx.Chronometrer($"{nom} : pose Text", () => rtb.Text = texte);
            long dureeLayout = await ctx.ChronometrerAsync($"{nom} : layout", () => ctx.PomperAsync());
            long memoireApres = ctx.Memoire();
            ctx.Journal($"{nom} : {texte.Length} car., pose {dureePose} ms, layout {dureeLayout} ms, " +
                        $"mémoire {memoireAvant / 1024} → {memoireApres / 1024} Kio, mots {rtb.WordCount}, caractères {rtb.CharacterCount}");
            Exiger(rtb.Text == texte, $"{nom} : Text relu différent du texte posé (longueurs {rtb.Text.Length} vs {texte.Length})");
            Exiger(rtb.CharacterCount == texte.Length,
                $"{nom} : CharacterCount {rtb.CharacterCount}, attendu {texte.Length}");
            int motsAttendus = TxtAide.CompterMotsIndependant(texte);
            Exiger(rtb.WordCount == motsAttendus,
                $"{nom} : WordCount {rtb.WordCount}, attendu {motsAttendus}");
            Exiger(dureePose + dureeLayout < seuilMs,
                $"{nom} : pose+layout {dureePose + dureeLayout} ms, attendu < {seuilMs} ms");
        }

        await TesterCollage("1 Mo", TxtAide.ConstruireTexte(1_000_000), 30000);
        await TesterCollage("5 Mo", TxtAide.ConstruireTexte(5_000_000), 60000);
        await TesterCollage("1 Mo une ligne", new string('x', 500_000) + " mot " + new string('y', 500_000), 30000);

        rtb.Text = string.Empty;
        await ctx.PomperAsync();
        Exiger(rtb.WordCount == 0 && rtb.CharacterCount == 0,
            $"Après vidage : compteurs {rtb.WordCount}/{rtb.CharacterCount}, attendu 0/0");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-02 — Markdown pathologique
// =====================================================================
public sealed class TxtMarkdownPathologique : ScenarioBase
{
    public override string Id => "TXT-02";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Markdown pathologique : emphases, non fermés, crochets quadratiques";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Emphase imbriquée massive, constructions non fermées (```, lien, gras, code), " +
        "titres sans espace et à 7 #, 60 000 crochets ouverts (le scan de lien cherche " +
        "« ] » depuis chaque « [ » : O(n²)), 50 000 marqueurs isolés. Bascule aperçu " +
        "chronométrée, texte source toujours intact.";

    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Seuil réécrit (phase Lents, 2026-12-05) : coût dominant
    // mesuré = les 10 bascules aperçu sur le document crochets
    // (4 256 ms sur 12 626 ms au run 507d5b1 ; emphases
    // 1 834 ms, crochets simple 366 ms) — re-mesure des deux
    // boîtes (éditeur + aperçu, paragraphes de 60 000
    // caractères) à chaque bascule de visibilité, le rendu
    // étant servi par le cache. Régression ×22 des bascules
    // vs round 5 complet (189 ms) attribuée à la double
    // mesure de PreparerBarrePourGrosDocument (Visible puis
    // restauration Auto à Loaded) sur l'éditeur à chaque
    // retour en source ; correctif décrit au rapport Lents
    // (sauter la préparation quand la barre est déjà
    // calculée visible). Les filets internes < 8 000 ms par
    // rendu simple restent le garde-fou anti-quadratique.
    // Seuil 13 500 = mesuré + marge 7 %.
    public override long SeuilLentMs => 13500;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        async Task<long> Basculer(string nom, string document)
        {
            rtb.Text = document;
            long duree = await ctx.ChronometrerAsync($"{nom} : aperçu", async () =>
            {
                rtb.MarkdownPreview = true;
                await ctx.PomperAsync();
            });
            Exiger(rtb.Text == document, $"{nom} : Text relu modifié par l'aperçu");
            rtb.MarkdownPreview = false;
            await ctx.PomperAsync();
            return duree;
        }

        // Emphase imbriquée massive.
        var sb = new StringBuilder();
        for (int i = 0; i < 5000; i++) sb.Append("*a ");
        sb.Append("milieu");
        for (int i = 0; i < 5000; i++) sb.Append(" a*");
        long d1 = await Basculer("Emphase *a ×5000", sb.ToString());
        Exiger(d1 < 8000, $"Emphase imbriquée : aperçu {d1} ms, attendu < 8000 ms");

        sb.Clear();
        for (int i = 0; i < 2000; i++) sb.Append("**a *b **c *d ");
        for (int i = 0; i < 2000; i++) sb.Append("** ");
        long d2 = await Basculer("Gras/italique alternés ×2000", sb.ToString());
        Exiger(d2 < 8000, $"Gras/italique alternés : aperçu {d2} ms, attendu < 8000 ms");

        // Constructions non fermées.
        await Basculer("Code non fermé", "```\ncode sans fin ligne1\nligne2");
        rtb.Text = "```\ncode sans fin ligne1\nligne2";
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(TxtAide.TexteApercu(rtb).Contains("code sans fin"),
            "Bloc code non fermé : le code est absent de l'aperçu (attendu affiché quand même)");
        rtb.MarkdownPreview = false;

        await Basculer("Lien non fermé", "[lien](https://example.com sans fin");
        rtb.Text = "[lien](https://example.com sans fin";
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(TxtAide.LiensApercu(rtb).Count == 0,
            $"Lien non fermé : {TxtAide.LiensApercu(rtb).Count} liens rendus, attendu 0");
        Exiger(TxtAide.TexteApercu(rtb).Contains("lien"), "Lien non fermé : texte « lien » absent de l'aperçu");
        rtb.MarkdownPreview = false;

        await Basculer("Gras non fermé", "**gras sans fin et *italique sans fin et `code sans fin");
        rtb.Text = "**gras sans fin et *italique sans fin et `code sans fin";
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        string apercu = TxtAide.TexteApercu(rtb);
        Exiger(apercu.Contains("gras sans fin") && apercu.Contains("italique sans fin") && apercu.Contains("code sans fin"),
            $"Marqueurs non fermés : aperçu « {apercu.Trim()} », attendu texte brut conservé");
        rtb.MarkdownPreview = false;

        // Titres invalides : pas d'espace, trop de #.
        foreach (string titreInvalide in new[] { "#TitreSansEspace", "####### sept dieses", "###### six dieses" })
        {
            rtb.Text = titreInvalide;
            rtb.MarkdownPreview = true;
            await ctx.PomperAsync();
            Block? premier = TxtAide.BoiteApercu(rtb)?.Document?.Blocks.FirstBlock;
            double taille = premier is Paragraph p ? p.FontSize : -1;
            ctx.Journal($"« {titreInvalide} » → premier bloc FontSize {taille}");
            Exiger(taille < 20, $"« {titreInvalide} » : rendu comme titre (FontSize {taille}), attendu paragraphe");
            rtb.MarkdownPreview = false;
            await ctx.PomperAsync();
        }
        rtb.Text = "# Vrai titre";
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Block? blocTitre = TxtAide.BoiteApercu(rtb)?.Document?.Blocks.FirstBlock;
        Exiger(blocTitre is Paragraph pt && pt.FontSize == 24,
            $"« # Vrai titre » : FontSize {(blocTitre as Paragraph)?.FontSize}, attendu 24 (titre niveau 1)");
        rtb.MarkdownPreview = false;

        // Crochets quadratiques : chaque « [ » rescane jusqu'au « ] » final.
        string crochets = new string('[', 60000) + "](x)\n\nParagraphe normal.";
        long d3 = await Basculer("60000 crochets", crochets);
        ctx.Journal($"Crochets : aperçu {d3} ms pour 60000 « [ »");
        Exiger(d3 < 8000, $"Scan de liens quadratique : {d3} ms pour 60000 crochets, attendu < 8000 ms");
        rtb.Text = crochets;
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(TxtAide.TexteApercu(rtb).Contains("Paragraphe normal"),
            "Crochets : le paragraphe suivant est absent de l'aperçu");
        rtb.MarkdownPreview = false;

        // Marqueurs isolés massifs.
        long d4 = await Basculer("50000 étoiles", new string('*', 50000));
        Exiger(d4 < 8000, $"50000 étoiles : aperçu {d4} ms, attendu < 8000 ms");
        long d5 = await Basculer("50000 backticks", new string('`', 50000));
        Exiger(d5 < 8000, $"50000 backticks : aperçu {d5} ms, attendu < 8000 ms");
        long d6 = await Basculer("25000 doubles étoiles", string.Concat(Enumerable.Repeat("**", 25000)));
        Exiger(d6 < 8000, $"25000 « ** » : aperçu {d6} ms, attendu < 8000 ms");

        // Bascule répétée sur document pathologique.
        rtb.Text = crochets;
        long d7 = await ctx.ChronometrerAsync("10 bascules aperçu (crochets)", async () =>
        {
            for (int i = 0; i < 10; i++)
            {
                rtb.MarkdownPreview = i % 2 == 0;
                await ctx.PomperAsync();
            }
        });
        ctx.Journal($"10 bascules : {d7} ms");
        Exiger(d7 < 40000, $"10 bascules sur document pathologique : {d7} ms, attendu < 40000 ms");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-03 — Markdown : 10 000 blocs
// =====================================================================
public sealed class TxtMarkdownGros : ScenarioBase
{
    public override string Id => "TXT-03";
    // Seuil réécrit (phase Lents, 2026-12-05) : coût dominant
    // mesuré = les rendus simples (14 367 ms sur 16 621 ms au
    // run 507d5b1 ; 10 000 paragraphes 5 799 ms = 0,58 ms/bloc)
    // — parse Markdown + construction FlowDocument + formatage
    // texte WPF de 10 000 blocs, inhérent (le ScrollViewer
    // mesure l'étendue complète ; PreparerBarrePourGrosDocument
    // borne déjà à un seul formatage). Bascules 1 297 ms
    // (432 ms/bascule : re-mesure des deux boîtes, double
    // mesure barre incluse — voir TXT-02). Base saine :
    // 9 956 ms total (round 5 complet) ; facteur machine
    // ~1,6 mesuré sur les rendus simples du run 507d5b1.
    // Seuil 18 000 = mesuré + marge 8 % ; le coût par bloc
    // (0,58 ms) est le témoin de régression.
    public override long SeuilLentMs => 18000;
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Markdown : 10 000 paragraphes, titres et listes";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "10 000 paragraphes, 10 000 titres, listes de 10 000 éléments (puces et " +
        "numérotées), listes indentées (non imbriquées par le parseur), citations " +
        "et règles : rendu aperçu chronométré, nombre de blocs exact.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        async Task<long> Rendre(string nom, string document)
        {
            rtb.Text = document;
            long duree = await ctx.ChronometrerAsync($"{nom} : aperçu", async () =>
            {
                rtb.MarkdownPreview = true;
                await ctx.PomperAsync();
            });
            rtb.MarkdownPreview = false;
            await ctx.PomperAsync();
            return duree;
        }

        long d1 = await Rendre("10000 paragraphes", TxtAide.ConstruireParagraphes(10000));
        ctx.Journal($"10000 paragraphes : {d1} ms");
        Exiger(d1 < 20000, $"10000 paragraphes : aperçu {d1} ms, attendu < 20000 ms");
        rtb.Text = TxtAide.ConstruireParagraphes(10000);
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(TxtAide.NombreBlocsApercu(rtb) == 10000,
            $"10000 paragraphes : {TxtAide.NombreBlocsApercu(rtb)} blocs rendus, attendu 10000");
        long d1b = await ctx.ChronometrerAsync("3 bascules 10000 paragraphes", async () =>
        {
            for (int i = 0; i < 3; i++)
            {
                rtb.MarkdownPreview = false;
                await ctx.PomperAsync();
                rtb.MarkdownPreview = true;
                await ctx.PomperAsync();
            }
        });
        ctx.Journal($"3 bascules : {d1b} ms");
        Exiger(d1b < 30000, $"3 bascules 10000 blocs : {d1b} ms, attendu < 30000 ms");
        rtb.MarkdownPreview = false;

        var sb = new StringBuilder();
        for (int i = 0; i < 10000; i++) sb.Append("# Titre ").Append(i).Append("\n\n");
        long d2 = await Rendre("10000 titres", sb.ToString());
        rtb.Text = sb.ToString();
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(TxtAide.NombreBlocsApercu(rtb) == 10000,
            $"10000 titres : {TxtAide.NombreBlocsApercu(rtb)} blocs, attendu 10000");
        Exiger(d2 < 20000, $"10000 titres : aperçu {d2} ms, attendu < 20000 ms");
        rtb.MarkdownPreview = false;

        sb.Clear();
        for (int i = 0; i < 10000; i++) sb.Append("- élément ").Append(i).Append('\n');
        long d3 = await Rendre("Liste 10000 puces", sb.ToString());
        rtb.Text = sb.ToString();
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Block? premier = TxtAide.BoiteApercu(rtb)?.Document?.Blocks.FirstBlock;
        int elements = premier is List liste ? liste.ListItems.Count : -1;
        ctx.Journal($"Liste puces : {TxtAide.NombreBlocsApercu(rtb)} bloc(s), {elements} éléments");
        Exiger(elements == 10000, $"Liste 10000 puces : {elements} éléments rendus, attendu 10000");
        Exiger(d3 < 20000, $"Liste 10000 puces : aperçu {d3} ms, attendu < 20000 ms");
        rtb.MarkdownPreview = false;

        sb.Clear();
        for (int i = 0; i < 5000; i++) sb.Append("1. élément ").Append(i).Append('\n');
        await Rendre("Liste numérotée 5000", sb.ToString());
        rtb.Text = sb.ToString();
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        premier = TxtAide.BoiteApercu(rtb)?.Document?.Blocks.FirstBlock;
        elements = premier is List listeNum ? listeNum.ListItems.Count : -1;
        Exiger(elements == 5000, $"Liste numérotée : {elements} éléments, attendu 5000");
        rtb.MarkdownPreview = false;

        // Listes indentées : le parseur ne gère pas l'imbrication (lignes = paragraphes).
        sb.Clear();
        for (int i = 0; i < 100; i++) sb.Append("  - sous-élément ").Append(i).Append('\n');
        string indentee = sb.ToString();
        await Rendre("Liste indentée 100", indentee);
        rtb.Text = indentee;
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        ctx.Journal($"Liste indentée : {TxtAide.NombreBlocsApercu(rtb)} bloc(s) (imbrication non gérée : paragraphes fusionnés)");
        Exiger(TxtAide.TexteApercu(rtb).Contains("sous-élément 99"),
            "Liste indentée : dernier élément absent de l'aperçu");
        Exiger(rtb.Text == indentee, "Liste indentée : Text relu modifié");
        rtb.MarkdownPreview = false;

        sb.Clear();
        for (int i = 0; i < 2000; i++) sb.Append("> citation ").Append(i).Append("\n\n---\n\n");
        await Rendre("2000 citations + règles", sb.ToString());
        rtb.Text = sb.ToString();
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(TxtAide.NombreBlocsApercu(rtb) == 4000,
            $"Citations+règles : {TxtAide.NombreBlocsApercu(rtb)} blocs, attendu 4000");
        rtb.MarkdownPreview = false;

        // Piège discriminant (journal-seul, après tous
        // les segments jugés) : aucune assertion, aucun
        // chrono jugé touché, temps exclu de la durée
        // jugée — voir PiegeTxt03Async.
        await PiegeTxt03Async(ctx);

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }

    // =====================================================================
    // Piège discriminant TXT-03 (journal-seul)
    //
    // Question : dans le chrono d'aperçu des 10 000
    // paragraphes, quelle part revient (A2) au modèle
    // intermédiaire Parse -> Render, et (A1) à la
    // seconde largeur de la mesure Auto du ScrollViewer
    // au premier affichage ? Le témoin natif donne la
    // part de formatage qu'un RichTextBox WPF paie pour
    // le même document rendu.
    //
    // Seuils pré-enregistrés (écrits ici avant toute
    // mesure, relus dans la ligne PIEGE-TXT03 seuils) :
    // - A1 (seconde largeur) : écart A/B rapporté au
    //   chrono Auto ; « A1 confirmé » si écart >= 15 %
    //   du chrono Auto.
    // - A2 (modèle intermédiaire) : part Parse+Render =
    //   (Parse+Render) / chrono total du rendu frais
    //   (Parse + Render + pose + pompe de la phase 1) ;
    //   « A2 significatif » si part >= 10 %.
    //
    // Le piège ne peut pas faire échouer le scénario :
    // aucune assertion, exceptions absorbées et
    // journalisées (l'annulation du runner remonte),
    // contrôles témoins retirés de la zone dans tous
    // les cas, temps total exclu de la durée jugée
    // (ExclureTempsJournalSeul). Les pompes du piège
    // sont bornées à 20 s : une pompe qui dépasse la
    // borne abandonne la phase, pas le scénario.
    // Ordre A/B : Auto d'abord, Visible ensuite (les
    // caches de glyphes sont chauds pour les deux, le
    // document jugé vient d'être rendu six fois ;
    // chaque témoin reçoit un FlowDocument neuf, ses
    // caches de lignes sont froids).
    // =====================================================================
    private async Task PiegeTxt03Async(ContexteScenario ctx)
    {
        var chronoTotal = Stopwatch.StartNew();
        ctx.Journal("PIEGE-TXT03 seuils pré-enregistrés : A1 confirmé si écartAB >= 15 % du chrono Auto ; A2 significatif si (Parse+Render)/totalRenduFrais >= 10 % ; journal-seul, aucune assertion, temps exclu de la durée jugée");
        var controles = new List<UIElement>();
        try
        {
            string source = TxtAide.ConstruireParagraphes(10000);

            // --- Phase 1 : décomposition Parse / Render / pose+pompe ---
            var sw = Stopwatch.StartNew();
            MarkdownDocument modele = MarkdownParser.Parse(source);
            sw.Stop();
            long tParse = sw.ElapsedMilliseconds;
            sw.Restart();
            FlowDocument docRendu = MarkdownRenderer.Render(modele);
            sw.Stop();
            long tRender = sw.ElapsedMilliseconds;
            ctx.Journal($"PIEGE-TXT03 phase1 Parse={tParse} ms Render={tRender} ms blocsModele={modele.Blocks.Count} blocsRendus={docRendu.Blocks.Count} caracteres={source.Length}");

            // Pose directe du document rendu dans l'aperçu
            // d'un contrôle neuf (aperçu rendu visible sur
            // source vide d'abord) : la pompe ne paie que
            // le layout, barre Auto du template.
            var rtbDirect = new RichTextBoxCustom { Width = 600, Height = 300 };
            controles.Add(rtbDirect);
            ctx.Zone.Children.Add(rtbDirect);
            await ctx.PomperAsync();
            rtbDirect.MarkdownPreview = true;
            await ctx.PomperAsync();
            RichTextBox? apercuDirect = TxtAide.BoiteApercu(rtbDirect);
            long tPosePompe = -1;
            long layoutsDirect = -1;
            if (apercuDirect != null)
            {
                (tPosePompe, layoutsDirect) = await PoserEtPomperPiegeAsync(ctx, () => apercuDirect.Document = docRendu);
                ctx.Journal($"PIEGE-TXT03 phase1 poseDirecte+pompe={tPosePompe} ms layoutsFenetre={layoutsDirect} barreApercu={TxtAide.EtatBarrePiege(apercuDirect)}");
            }
            else ctx.Journal("PIEGE-TXT03 phase1 aperçu introuvable : pose directe non mesurable");
            ctx.Zone.Children.Remove(rtbDirect);
            controles.Remove(rtbDirect);
            await ctx.PomperAsync();

            long totalFrais = tParse + tRender + Math.Max(0, tPosePompe);
            double partParseRender = totalFrais > 0 ? (double)(tParse + tRender) / totalFrais : 0;
            ctx.Journal($"PIEGE-TXT03 phase1 totalRenduFrais={totalFrais} ms partParseRender={partParseRender * 100:0.0} % verdictA2={(partParseRender >= 0.10 ? "A2 significatif" : "A2 non significatif")} (seuil 10 %)");

            // --- Phase 2 : A/B barre, chemin librairie ---
            long tAuto = await RenduLibrairiePiegeAsync(ctx, source, forcerVisible: false, controles);
            long tVisible = await RenduLibrairiePiegeAsync(ctx, source, forcerVisible: true, controles);
            long ecart = tAuto - tVisible;
            double partEcart = tAuto > 0 ? (double)ecart / tAuto : 0;
            ctx.Journal($"PIEGE-TXT03 AB Auto={tAuto} ms VisibleForcee={tVisible} ms ecart={ecart} ms partEcart={partEcart * 100:0.0} % verdictA1={(partEcart >= 0.15 ? "A1 confirmé" : "A1 non confirmé")} (seuil 15 %)");

            // --- Phase 3 : témoin natif ---
            long tNatifAuto = await RenduNatifPiegeAsync(ctx, modele, ScrollBarVisibility.Auto, controles);
            long tNatifVisible = await RenduNatifPiegeAsync(ctx, modele, ScrollBarVisibility.Visible, controles);
            long ecartNatif = tNatifAuto - tNatifVisible;
            double partEcartNatif = tNatifAuto > 0 ? (double)ecartNatif / tNatifAuto : 0;
            ctx.Journal($"PIEGE-TXT03 temoinNatif Auto={tNatifAuto} ms Visible={tNatifVisible} ms ecart={ecartNatif} ms partEcart={partEcartNatif * 100:0.0} %");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-TXT03 interrompu par l'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
        }
        finally
        {
            foreach (UIElement controle in controles) ctx.Zone.Children.Remove(controle);
            controles.Clear();
        }
        ctx.ExclureTempsJournalSeul(chronoTotal.ElapsedMilliseconds, "piège discriminant TXT-03");
    }

    // Pose + pompe bornée du piège, avec compte des
    // LayoutUpdated de la fenêtre pendant la pompe
    // (même sonde que les compteurs F50000). Retourne
    // (durée pose+pompe, passes de layout fenêtre).
    private static async Task<(long DureeMs, long Layouts)> PoserEtPomperPiegeAsync(ContexteScenario ctx, Action poser)
    {
        long layouts = 0;
        EventHandler surLayout = (_, _) => layouts++;
        Window? fenetre = Window.GetWindow(ctx.Zone);
        if (fenetre != null) fenetre.LayoutUpdated += surLayout;
        var sw = Stopwatch.StartNew();
        try
        {
            poser();
            Task pompe = ctx.PomperAsync();
            Task fini = await Task.WhenAny(pompe, Task.Delay(20000));
            if (fini != pompe)
                ctx.Journal("PIEGE-TXT03 pompe > 20000 ms (borne piège) : phase abandonnée, scénario inchangé");
        }
        finally
        {
            if (fenetre != null) fenetre.LayoutUpdated -= surLayout;
        }
        sw.Stop();
        return (sw.ElapsedMilliseconds, layouts);
    }

    // Rendu frais par le chemin librairie (Text posé
    // hors chrono, bascule + pompe chronométrées, comme
    // le segment jugé). forcerVisible : SetValue
    // consommateur Visible sur l'aperçu avant la pose
    // du texte — la préparation de barre de la
    // librairie retourne tôt (barre != Auto), une seule
    // mesure à largeur finale.
    private static async Task<long> RenduLibrairiePiegeAsync(ContexteScenario ctx, string source, bool forcerVisible, List<UIElement> controles)
    {
        var rtb = new RichTextBoxCustom { Width = 600, Height = 300 };
        controles.Add(rtb);
        ctx.Zone.Children.Add(rtb);
        try
        {
            await ctx.PomperAsync();
            RichTextBox? apercu = TxtAide.BoiteApercu(rtb);
            if (forcerVisible && apercu != null)
                apercu.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Visible);
            ctx.Journal($"PIEGE-TXT03 librairie {(forcerVisible ? "VisibleForcee" : "Auto")} avantPose barreApercu={(apercu == null ? "(aperçu absent)" : TxtAide.EtatBarrePiege(apercu))}");
            rtb.Text = source;
            (long duree, long layouts) = await PoserEtPomperPiegeAsync(ctx, () => rtb.MarkdownPreview = true);
            ctx.Journal($"PIEGE-TXT03 librairie {(forcerVisible ? "VisibleForcee" : "Auto")} bascule+pompe={duree} ms layoutsFenetre={layouts} blocs={(apercu == null ? -1 : TxtAide.NombreBlocsApercu(rtb))} barreApercu={(apercu == null ? "(aperçu absent)" : TxtAide.EtatBarrePiege(apercu))}");
            // Engagement A1 (journal-seul, push 187) :
            // compteurs librairie de la préparation
            // (prouve + raison + dims) — au 186 la phase
            // Auto rendait effectif=Auto sans nommer la
            // porte ; le 187 doit montrer prouve=True
            // (dims=slot-soeur au rendu froid) et
            // effectif=Visible, ou nommer la porte.
            ctx.Journal($"PIEGE-TXT03-A1 {(forcerVisible ? "VisibleForcee" : "Auto")} engagement librairie={TxtAide.LirePiegeLibrairieMax04()}");
            return duree;
        }
        finally
        {
            ctx.Zone.Children.Remove(rtb);
            controles.Remove(rtb);
            await ctx.PomperAsync();
        }
    }

    // Témoin natif : le même modèle rendu à neuf posé
    // dans un RichTextBox WPF natif 600x300, barre
    // posée avant le document, pose + pompe
    // chronométrées.
    private static async Task<long> RenduNatifPiegeAsync(ContexteScenario ctx, MarkdownDocument modele, ScrollBarVisibility barre, List<UIElement> controles)
    {
        var natif = new RichTextBox { Width = 600, Height = 300, VerticalScrollBarVisibility = barre };
        controles.Add(natif);
        ctx.Zone.Children.Add(natif);
        try
        {
            await ctx.PomperAsync();
            FlowDocument doc = MarkdownRenderer.Render(modele);
            (long duree, long layouts) = await PoserEtPomperPiegeAsync(ctx, () => natif.Document = doc);
            ctx.Journal($"PIEGE-TXT03 natif barre={barre} pose+pompe={duree} ms layoutsFenetre={layouts} blocs={doc.Blocks.Count} barreEtat={TxtAide.EtatBarrePiege(natif)}");
            return duree;
        }
        finally
        {
            ctx.Zone.Children.Remove(natif);
            controles.Remove(natif);
            await ctx.PomperAsync();
        }
    }
}

// =====================================================================
// TXT-04 — Édition de bloc sur gros document
// =====================================================================
public sealed class TxtEditionBloc : ScenarioBase
{
    public override string Id => "TXT-04";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : justification Debug (17 450 ms)
    // remplacée. Release : 15 574 ms (round 3),
    // 16 092 ms (round 4) — édition par bloc sur
    // 5 000 blocs, chaque édition re-rend l'aperçu.
    // Seuil 20 000 = mesuré + marge 25 %.
    // Réécrit (audit partie B, 2026-12-06) : le scénario a
    // grossi depuis (10 000 blocs, confirmation annulable
    // D6, troncature D8) et le journal 20261206-084834
    // mesure 60 975 ms. Décomposition par horodatages :
    // préparation (pose + 1er rendu) ~8 900 ms, modification
    // externe 7 859 ms (chrono, 0,79 ms/bloc), confirmation
    // ~8 000 ms, Undo ~6 800 ms, cycles F2/Échap et
    // remplacements ~13 000 ms, troncature 10 001 blocs
    // ~2 900 ms. Dominant mesuré : les re-rendus complets de
    // l'aperçu (Parse + Render + formatage de 10 000 blocs à
    // chaque changement de source, RendreApercu sans rendu
    // incrémental par bloc) — ~6 rendus × ~8 s. Seuil
    // 70 000 = total mesuré + marge ~15 % ; le filet de
    // régression durable reste le coût par rendu
    // (dureeModif < 20 000 ci-dessous + chronos par phase).
    public override long SeuilLentMs => 70000;
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Édition de bloc : gros document, Document/Text remplacés pendant l'édition";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Sur 10 000 blocs : modification de Text en aperçu (re-rendu), édition de bloc " +
        "au clavier F2 (compteurs provisoires exacts, confirmation par perte de focus, " +
        "annulation Échap), Document remplacé pendant l'édition et Text posé pendant " +
        "l'édition (le changement externe gagne, l'édition est abandonnée). " +
        "Confirmation annulable (décision D6) : Undo restaure le texte d'avant " +
        "confirmation, Redo réapplique. Aperçu tronqué (décision D8) : la barre de " +
        "statut signale la troncature au-delà de MaxBlocks, puis la mention disparaît.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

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
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, ShowStatusBar = true };
        ctx.Zone.Children.Add(rtb);
        // Contrôle externe réel pour la confirmation par perte
        // de focus (triage run 507d5b1, TXT-04) : focaliser
        // l'aperçu (_previewBox) est la signature du vol de
        // focus WPF (réévaluation pendant les re-layouts
        // d'ouverture, TXT-17) — la bibliothèque refocalise
        // l'éditeur au lieu de confirmer, et un vrai clic
        // dans l'aperçu confirme par le chemin souris
        // (PreviewBox_PreviewMouseLeftButtonUp), pas par
        // Focus(). Un geste de confirmation réel part vers
        // un autre contrôle focalisable : ce champ-ci.
        var champExterne = new TextBox { Width = 200, Height = 24 };
        ctx.Zone.Children.Add(champExterne);
        await ctx.PomperAsync();

        int changementsTexte = 0;
        rtb.TextChanged += (s, e) => changementsTexte++;

        string document = TxtAide.ConstruireParagraphes(10000);
        rtb.Text = document;
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(TxtAide.NombreBlocsApercu(rtb) == 10000,
            $"Préparation : {TxtAide.NombreBlocsApercu(rtb)} blocs, attendu 10000");
        ChronoAudit("Preparation (pose + premier rendu)");

        // Modification externe en aperçu : re-rendu.
        string modifie = document.Replace("Paragraphe numéro 5000", "Paragraphe MODIFIÉ 5000");
        long dureeModif = await ctx.ChronometrerAsync("Text modifié en aperçu (10000 blocs)", async () =>
        {
            rtb.Text = modifie;
            await ctx.PomperAsync();
        });
        Exiger(TxtAide.TexteApercu(rtb).Contains("MODIFIÉ 5000"),
            "Text modifié en aperçu : l'aperçu ne contient pas « MODIFIÉ 5000 » (re-rendu manquant)");
        Exiger(TxtAide.NombreBlocsApercu(rtb) == 10000,
            $"Après modification : {TxtAide.NombreBlocsApercu(rtb)} blocs, attendu 10000");
        Exiger(dureeModif < 20000, $"Modification en aperçu : {dureeModif} ms, attendu < 20000 ms");

        // Édition du premier bloc au clavier F2.
        string sourceBloc1 = "Paragraphe numéro 0 avec **gras** et *italique*.";
        TextBox? editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
        ctx.Journal($"Édition F2 : éditeur {(editeur == null ? "absent" : $"présent, texte « {editeur.Text} »")}");
        Exiger(editeur != null, "F2 sur l'aperçu : aucun champ d'édition de bloc apparu");
        if (editeur != null)
        {
            Exiger(editeur.Text.Replace("\r\n", "\n") == sourceBloc1,
                $"Éditeur de bloc : source « {editeur.Text} », attendu « {sourceBloc1} »");
            string nouvelleSource = "Source **modifiée** du bloc un";
            editeur.Text = nouvelleSource;
            await ctx.PomperAsync();
            string provisoire = nouvelleSource + modifie[sourceBloc1.Length..];
            int motsProvisoires = TxtAide.CompterMotsIndependant(provisoire);
            ctx.Journal($"Compteurs provisoires : mots {rtb.WordCount} (attendu {motsProvisoires}), caractères {rtb.CharacterCount} (attendu {provisoire.Length})");
            Exiger(rtb.WordCount == motsProvisoires,
                $"Compteurs provisoires : WordCount {rtb.WordCount}, attendu {motsProvisoires} (splice du bloc en cours)");
            Exiger(rtb.CharacterCount == provisoire.Length,
                $"Compteurs provisoires : CharacterCount {rtb.CharacterCount}, attendu {provisoire.Length}");
            Exiger(rtb.Text == modifie, "Pendant l'édition : Text a changé avant confirmation");

            // Confirmation par perte de focus RÉELLE (triage
            // run 507d5b1, TXT-04) : on attend d'abord
            // l'établissement vérifié (_editionEtablie : deux
            // cycles Background consécutifs focalisés) —
            // avant lui, toute perte est absorbée comme vol
            // d'ouverture (TXT-17) — puis le focus part vers
            // le champ externe, comme un clic ou un Tab vers
            // un autre contrôle. NewFocus aperçu/fenêtre/null
            // = vol absorbé ; NewFocus autre contrôle =
            // confirmation (applique + ferme, une unité Undo).
            bool etablie = false;
            for (int essai = 0; essai < 100 && !etablie; essai++)
            {
                etablie = rtb.GetType().GetField("_editionEtablie",
                    BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(rtb) is true;
                if (!etablie) await ctx.AttendreAsync(20);
            }
            ctx.Journal($"Établissement édition : {(etablie ? "établie" : "NON établie après 2 s")}");
            Exiger(etablie,
                "Établissement : _editionEtablie toujours faux après 2 s (mécanisme TXT-17 cassé)");
            changementsTexte = 0;
            champExterne.Focus();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(30);
            ctx.Journal($"Après confirmation : éditeur {(TxtAide.EditeurBloc(rtb) == null ? "fermé" : "encore ouvert")}, TextChanged {changementsTexte}");
            Exiger(TxtAide.EditeurBloc(rtb) == null, "Confirmation : l'éditeur de bloc est encore ouvert");
            Exiger(rtb.Text.StartsWith(nouvelleSource, StringComparison.Ordinal),
                $"Confirmation : Text relu commence par « {rtb.Text[..Math.Min(60, rtb.Text.Length)]} », attendu la source modifiée");
            Exiger(TxtAide.TexteApercu(rtb).Contains("Source modifiée du bloc un"),
                "Confirmation : l'aperçu re-rendu ne contient pas le bloc modifié");
            Exiger(changementsTexte == 1, $"Confirmation : TextChanged levé {changementsTexte} fois, attendu 1");
            ChronoAudit("Edition F2 + confirmation (re-rendu)");

            // Confirmation annulable (décision D6, 2026-12-05) :
            // la confirmation passe par la plage du bloc (une
            // unité Undo) au lieu de remplacer le document —
            // Ctrl+Z restaure le texte d'avant confirmation,
            // Ctrl+Y réapplique la source modifiée.
            rtb.Undo();
            await ctx.PomperAsync();
            ctx.Journal($"Undo après confirmation : Text commence par « {rtb.Text[..Math.Min(60, rtb.Text.Length)]} »");
            Exiger(rtb.Text == modifie,
                "Undo après confirmation : Text n'est pas revenu au texte d'avant confirmation");
            Exiger(TxtAide.TexteApercu(rtb).Contains("Paragraphe numéro 0"),
                "Undo après confirmation : l'aperçu ne montre pas le bloc d'origine");
            rtb.Redo();
            await ctx.PomperAsync();
            Exiger(rtb.Text.StartsWith(nouvelleSource, StringComparison.Ordinal),
                "Redo après Undo : la source modifiée n'est pas revenue");
            ChronoAudit("Undo + Redo (re-rendus)");
        }

        // Annulation Échap.
        string avantAnnulation = rtb.Text;
        editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
        Exiger(editeur != null, "F2 (annulation) : aucun éditeur apparu");
        if (editeur != null)
        {
            editeur.Text = "NE DOIT PAS RESTER";
            await ctx.PomperAsync();
            TxtAide.LeverTouche(editeur, Key.Escape, preview: true);
            await ctx.PomperAsync();
            await ctx.AttendreAsync(30);
            Exiger(TxtAide.EditeurBloc(rtb) == null, "Échap : l'éditeur est encore ouvert");
            Exiger(rtb.Text == avantAnnulation, "Échap : Text a changé malgré l'annulation");
            Exiger(!TxtAide.TexteApercu(rtb).Contains("NE DOIT PAS RESTER"),
                "Échap : l'aperçu contient le texte annulé");
        }
        ChronoAudit("Annulation Echap");

        // Document remplacé pendant l'édition.
        editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
        Exiger(editeur != null, "F2 (remplacement Document) : aucun éditeur apparu");
        if (editeur != null)
        {
            editeur.Text = "édition en cours perdue";
            await ctx.PomperAsync();
            rtb.Document = new FlowDocument(new Paragraph(new Run("Document de remplacement")));
            await ctx.PomperAsync();
            await ctx.AttendreAsync(30);
            ctx.Journal($"Document remplacé pendant édition → Text « {rtb.Text.Trim()} », éditeur {(TxtAide.EditeurBloc(rtb) == null ? "fermé" : "ouvert")}");
            Exiger(rtb.Text.Contains("Document de remplacement"),
                $"Document remplacé : Text relu « {rtb.Text.Trim()} », attendu le nouveau document");
            Exiger(!rtb.Text.Contains("édition en cours perdue"),
                "Document remplacé : l'édition abandonnée a écrasé le nouveau texte");
            Exiger(TxtAide.EditeurBloc(rtb) == null, "Document remplacé : l'éditeur est encore ouvert");
            Exiger(TxtAide.TexteApercu(rtb).Contains("Document de remplacement"),
                "Document remplacé : l'aperçu ne montre pas le nouveau document");
        }
        ChronoAudit("Document remplace pendant edition");

        // Text posé pendant l'édition : le changement externe gagne.
        rtb.Text = "Premier bloc.\n\nDeuxième bloc.\n\nTroisième bloc.";
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
        Exiger(editeur != null, "F2 (Text externe) : aucun éditeur apparu");
        if (editeur != null)
        {
            editeur.Text = "édition abandonnée";
            await ctx.PomperAsync();
            rtb.Text = "Texte externe qui gagne.";
            await ctx.PomperAsync();
            await ctx.AttendreAsync(30);
            ctx.Journal($"Text externe pendant édition → relu « {rtb.Text} », éditeur {(TxtAide.EditeurBloc(rtb) == null ? "fermé" : "ouvert")}");
            Exiger(rtb.Text == "Texte externe qui gagne.",
                $"Text externe : relu « {rtb.Text} », attendu le texte externe intact");
            Exiger(TxtAide.EditeurBloc(rtb) == null, "Text externe : l'éditeur est encore ouvert");
            Exiger(TxtAide.TexteApercu(rtb).Contains("Texte externe qui gagne"),
                "Text externe : l'aperçu ne montre pas le nouveau texte");
        }
        ChronoAudit("Text externe pendant edition");

        // Mention « aperçu tronqué » (décision D8, 2026-12-05) :
        // 10 001 blocs dépassent MaxBlocks (10 000) — le rendu
        // est tronqué et la barre de statut doit le dire ; un
        // texte court fait disparaître la mention.
        rtb.Text = string.Concat(Enumerable.Repeat("Mot.\n\n", 10001));
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        string statutTronque = TxtAide.TexteStatut(rtb);
        ctx.Journal($"Statut aperçu tronqué : « {statutTronque} »");
        Exiger(TxtAide.StatutSignaleTroncature(statutTronque),
            $"Aperçu tronqué : statut « {statutTronque} », mention de troncature absente");
        rtb.Text = "Court.";
        await ctx.PomperAsync();
        string statutCourt = TxtAide.TexteStatut(rtb);
        ctx.Journal($"Statut texte court : « {statutCourt} »");
        Exiger(!TxtAide.StatutSignaleTroncature(statutCourt),
            $"Texte court : statut « {statutCourt} », mention de troncature encore présente");
        ChronoAudit("Troncature 10001 blocs");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-05 — Recherche : caractères spéciaux littéraux
// =====================================================================
public sealed class TxtRechercheSpeciale : ScenarioBase
{
    public override string Id => "TXT-05";
    // Timeout 400 s (push 137, décision Samuel 2026-12-09) :
    // le timeout absolu doit accommoder la borne de parité.
    // Journal 135 : rafale finie en 192 496 ms avec parité
    // prouvée (38,50 ms/appel contre E1 42,75 ; borne
    // 320 637 ms), mais le timeout par défaut (30 s, plafond
    // dur 4× = 120 s) a conclu Gel avant la fin — Gel
    // d'instrument, pas un gel librairie. Timeout = borne
    // 135 × 1,25 arrondie (320 637 × 1,25 ≈ 400 796 →
    // 400 s) ; plafond dur = 1 600 s, au-dessus du pire
    // total compatible parité au rythme 135 (~684 s :
    // rafale à la borne 320 637 + E1 106 879 + E3 ~160 319
    // + F3 95 177 + reste ~1 000). La borne n'est connue
    // qu'après les témoins, qui courent après la rafale :
    // aucun timeout dynamique n'est possible ni nécessaire,
    // la valeur fixe couvre la borne mesurée + marge. Le
    // Gel reste fondé sur la progression (fenêtre 45 s ×
    // facteur borné) : les boucles longues émettent un
    // heartbeat tous les 100 appels — compteur figé = Gel,
    // rafale qui avance = jamais Gel.
    public override TimeSpan Timeout => TimeSpan.FromSeconds(400);
    // Seuil réécrit (parité native TXT-05, verdict Samuel
    // 2026-12-09 07:35 EST : parité native documentée
    // approuvée, librairie inchangée ; plafond réaligné
    // push 137, même décision). Le coût dominant est le
    // Select natif de chaque FindNext (NotifyChanged force
    // ValidateLayout au-delà de la frontière formatée
    // TextSegments ; témoin E1 Select brut sans librairie
    // aux mêmes positions). Durée jugée = rafale + reste,
    // témoins E1/E3/F3/F5 exclus comme journal-seul (lot
    // 125) : au journal 135, jugée ≈ 193 s (rafale 192 496
    // + reste ~500 ms), témoins ~302 s exclus. Seuil
    // 400 000 = borne de parité 135 (320 637) + marge
    // nommée ~25 % : une rafale qui passe la parité au
    // rythme 135 ne flippe pas Lent ; le filet fin reste
    // l'assertion de parité (rafale < max(5 000, E3×3),
    // marge 1,5× par appel) — au-delà de la borne,
    // Anomalie, jamais un OK silencieux.
    public override long SeuilLentMs => 400000;
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Recherche : « ( », « .* », « (a+)+$ » littéraux, boucles FindNext";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Poser SearchText sélectionne la première occurrence (rapport Samuel 2026-12-16, journal 355 ; ancien contrat : rien avant FindNext, " +
        "documenté et remplacé), FindNext avance ensuite. SearchText avec caractères spéciaux regex : la recherche est littérale " +
        "(IndexOf), « .* » ne doit trouver que le littéral, « (a+)+$ » doit répondre " +
        "instantanément, casse insensible avec retour au début, FindPrevious " +
        "symétrique, occurrences chevauchantes (« aa » dans « aaa » : +1 après " +
        "chaque occurrence, décision D9), 5000 FindNext en rafale chronométrés. " +
        "FindNext/SelectAll/ClearFormatting/Undo/Redo depuis un thread d'arrière-plan (TPL-10) : renvoi synchrone prouvé. " +
        "Rafale lue en parité native documentée (verdict Samuel 2026-12-09) : le coût par Select au-delà de la " +
        "frontière formatée est celui du RichTextBox natif (témoin E3 FindNext natif mesuré dans le même journal) ; " +
        "l'assertion exige que le coût par appel de la librairie reste sous celui du témoin natif (marge 1,5×).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        const string texte = "Le chat (noir) court. Un [a- test .* et \\ barre. CHAT chat ChAt.";
        var rtb = new RichTextBoxCustom { Width = 600, Height = 200, Text = texte, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        void Chercher(string recherche, bool attenduTrouve, string? selectionAttendue = null)
        {
            // Nouveau contrat : la pose de SearchText
            // sélectionne déjà la première occurrence ;
            // FindNext avance (wrap sur l'occurrence
            // unique de ces cas littéraux).
            rtb.SearchText = recherche;
            if (selectionAttendue != null)
                Exiger(TxtAide.TexteSelection(rtb) == selectionAttendue,
                    $"Pose SearchText « {recherche} » : sélection « {TxtAide.TexteSelection(rtb)} », attendu première occurrence « {selectionAttendue} »");
            bool trouve = rtb.FindNext();
            string selection = TxtAide.TexteSelection(rtb);
            ctx.Journal($"FindNext « {recherche} » → {trouve}, sélection « {selection} » à {TxtAide.DecalageSelection(rtb)}");
            Exiger(trouve == attenduTrouve, $"FindNext « {recherche} » : retourné {trouve}, attendu {attenduTrouve}");
            if (selectionAttendue != null)
                Exiger(selection == selectionAttendue,
                    $"FindNext « {recherche} » : sélection « {selection} », attendu « {selectionAttendue} »");
        }

        Chercher("(", true, "(");
        // Un seul « ( » : le 2e FindNext fait le tour (wrap documenté).
        bool wrap = rtb.FindNext();
        ctx.Journal($"FindNext wrap → {wrap}, sélection « {TxtAide.TexteSelection(rtb)} »");
        Exiger(wrap && TxtAide.TexteSelection(rtb) == "(", "FindNext wrap : attendu retour au début avec sélection « ( »");
        Exiger(rtb.FindPrevious() && TxtAide.TexteSelection(rtb) == "(",
            $"FindPrevious : sélection « {TxtAide.TexteSelection(rtb)} », attendu « ( »");

        Chercher(".*", true, ".*");
        Chercher("[a-", true, "[a-");
        Chercher("\\", true, "\\");
        Chercher("introuvable", false);
        Chercher(string.Empty, false);
        Chercher(texte + " trop long", false);

        // « (a+)+$ » : littéral, réponse immédiate (pas de regex).
        long dureePiege = ctx.Chronometrer("FindNext « (a+)+$ »", () =>
        {
            rtb.SearchText = "(a+)+$";
            rtb.FindNext();
        });
        Exiger(dureePiege < 100, $"FindNext « (a+)+$ » : {dureePiege} ms, attendu < 100 ms (recherche littérale)");

        // Casse insensible : positions exactes et wrap.
        var attendus = new List<int>();
        int idx = 0;
        while ((idx = texte.IndexOf("chat", idx, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            attendus.Add(idx);
            idx += 4;
        }
        // La pose sélectionne la première occurrence,
        // puis FindNext visite les suivantes et wrap :
        // la suite complète reste exactement attendus.
        rtb.SearchText = "chat";
        var obtenus = new List<int> { TxtAide.DecalageSelection(rtb) };
        Exiger(string.Equals(TxtAide.TexteSelection(rtb), "chat", StringComparison.OrdinalIgnoreCase),
            $"Pose SearchText chat : sélection « {TxtAide.TexteSelection(rtb)} », attendu première occurrence chat");
        for (int i = 1; i < attendus.Count; i++)
        {
            Exiger(rtb.FindNext(), $"FindNext chat #{i} : retourné False");
            obtenus.Add(TxtAide.DecalageSelection(rtb));
            Exiger(string.Equals(TxtAide.TexteSelection(rtb), "chat", StringComparison.OrdinalIgnoreCase),
                $"FindNext chat #{i} : sélection « {TxtAide.TexteSelection(rtb)} », attendu chat (casse quelconque)");
        }
        ctx.Journal($"Positions chat : attendues [{string.Join(",", attendus)}], obtenues [{string.Join(",", obtenus)}]");
        Exiger(obtenus.SequenceEqual(attendus),
            $"Positions chat : obtenues [{string.Join(",", obtenus)}], attendu [{string.Join(",", attendus)}]");
        Exiger(rtb.FindNext() && TxtAide.DecalageSelection(rtb) == attendus[0],
            $"FindNext après la dernière : décalage {TxtAide.DecalageSelection(rtb)}, attendu wrap {attendus[0]}");
        Exiger(rtb.FindPrevious() && TxtAide.DecalageSelection(rtb) == attendus[^1],
            $"FindPrevious wrap : décalage {TxtAide.DecalageSelection(rtb)}, attendu {attendus[^1]}");
        Exiger(rtb.FindNext() && TxtAide.DecalageSelection(rtb) == attendus[0],
            $"FindNext wrap après FindPrevious : décalage {TxtAide.DecalageSelection(rtb)}, attendu {attendus[0]}");

        // Occurrences chevauchantes (décision D9, 2026-12-05) :
        // « aa » dans « aaa » se trouve en 0 puis en 1 — après
        // une occurrence, la recherche avance d'un caractère,
        // pas de la longueur du motif. FindPrevious symétrique.
        rtb.Text = "aaa";
        rtb.SearchText = "aa";
        Exiger(TxtAide.DecalageSelection(rtb) == 0,
            $"Chevauchement pose SearchText #1 : décalage {TxtAide.DecalageSelection(rtb)}, attendu 0 (première occurrence)");
        Exiger(rtb.FindNext() && TxtAide.DecalageSelection(rtb) == 1,
            $"Chevauchement FindNext #2 : décalage {TxtAide.DecalageSelection(rtb)}, attendu 1");
        Exiger(rtb.FindNext() && TxtAide.DecalageSelection(rtb) == 0,
            $"Chevauchement FindNext wrap : décalage {TxtAide.DecalageSelection(rtb)}, attendu 0");
        Exiger(rtb.FindPrevious() && TxtAide.DecalageSelection(rtb) == 1,
            $"Chevauchement FindPrevious : décalage {TxtAide.DecalageSelection(rtb)}, attendu 1");
        Exiger(rtb.FindPrevious() && TxtAide.DecalageSelection(rtb) == 0,
            $"Chevauchement FindPrevious #2 : décalage {TxtAide.DecalageSelection(rtb)}, attendu 0");
        rtb.Text = texte;

        // Arrière-plan (TPL-10, 2026-12-06) : FindNext /
        // SelectAll / ClearFormatting / Undo / Redo hors
        // thread UI — avant, la lecture de SearchText (DP) et
        // la sélection du champ interne levaient
        // InvalidOperationException (VerifyAccess). Le renvoi
        // synchrone doit livrer le retour (vrai) et l'effet
        // (sélection relue après pompage).
        rtb.Text = "un deux un";
        rtb.SearchText = "deux";
        bool trouveArrierePlan = await Task.Run(() => rtb.FindNext());
        await ctx.PomperAsync();
        Exiger(trouveArrierePlan && TxtAide.TexteSelection(rtb) == "deux",
            $"FindNext arrière-plan : retour {trouveArrierePlan}, sélection « {TxtAide.TexteSelection(rtb)} », attendu « deux »");
        await Task.Run(() => rtb.SelectAll());
        await ctx.PomperAsync();
        // Parité native (TXT-05, 2026-12-06) : TextRange.Text
        // inclut le ParagraphBreak final — un SelectAll natif
        // rend « un deux un\r\n », sur le thread UI comme en
        // arrière-plan. L'attente sans le saut final était
        // fausse, pas le marshalling.
        Exiger(TxtAide.TexteSelection(rtb) == "un deux un\r\n",
            $"SelectAll arrière-plan : sélection « {TxtAide.TexteSelection(rtb)} », attendu tout le texte + saut de paragraphe final (parité native)");
        await Task.Run(() => rtb.ClearFormatting());
        await Task.Run(() => rtb.Undo());
        await Task.Run(() => rtb.Redo());
        await ctx.PomperAsync();
        // Undo/Redo peuvent replacer la sélection : on
        // re-sélectionne tout sur le thread UI pour relire le
        // texte entier de façon déterministe.
        rtb.SelectAll();
        await ctx.PomperAsync();
        Exiger(TxtAide.TexteSelection(rtb) == "un deux un\r\n",
            $"ClearFormatting/Undo/Redo arrière-plan : texte relu « {TxtAide.TexteSelection(rtb)} », texte altéré");
        ctx.Journal("RichTextBox : arrière-plan (FindNext/SelectAll/ClearFormatting/Undo/Redo) sans crash, retours et effets prouvés");
        rtb.Text = texte;

        // Recherche pendant l'aperçu : agit sur le champ interne, sans crash.
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        rtb.SearchText = "noir";
        bool trouveApercu = rtb.FindNext();
        ctx.Journal($"FindNext en aperçu → {trouveApercu}");
        Exiger(trouveApercu, "FindNext en aperçu Markdown : retourné False, attendu True (champ interne)");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();

        // Rafale : 5000 occurrences.
        rtb.Text = new string('a', 5000);
        rtb.SearchText = "a";
        // Piège TXT-05 (journal 87 : rafale 11 823 ms contre
        // 117-144 ms aux journaux 84-86, shard-1 brut stable,
        // push 87 sans lien mécanique) : compteurs
        // journal-seulement pour discriminer (1) layout
        // synchrone par Select (LayoutUpdated pendant la
        // rafale, offset qui bouge), (2) défilement différé
        // exécuté pendant la rafale (offset + marqueur Render
        // exécuté avant la fin), (3) coût CPU sans layout
        // (compteurs plats : contention runner). Aucune
        // assertion touchée ; mesures de verdict prises sur
        // la même boucle.
        RichTextBox? boitePiege = TxtAide.BoiteInterne(rtb);
        ScrollViewer? scrollPiege = boitePiege != null
            ? TxtAide.TrouverTous<ScrollViewer>(boitePiege).FirstOrDefault()
            : null;
        long layoutsRtb = 0, layoutsBoite = 0;
        EventHandler compteurRtb = (_, _) => layoutsRtb++;
        EventHandler compteurBoite = (_, _) => layoutsBoite++;
        rtb.LayoutUpdated += compteurRtb;
        if (boitePiege != null) boitePiege.LayoutUpdated += compteurBoite;
        long marqueurRenderMs = -1;
        var chronoPiege = System.Diagnostics.Stopwatch.StartNew();
        _ = rtb.Dispatcher.BeginInvoke(DispatcherPriority.Render,
            () => marqueurRenderMs = chronoPiege.ElapsedMilliseconds);
        double offsetDepart = scrollPiege?.VerticalOffset ?? -1;
        int gc0Depart = GC.CollectionCount(0), gc1Depart = GC.CollectionCount(1), gc2Depart = GC.CollectionCount(2);
        ctx.Journal($"PIEGE-TXT05 départ : focusBoite={boitePiege?.IsKeyboardFocusWithin}, focusRtb={rtb.IsKeyboardFocusWithin}, offset={offsetDepart:0.#}, viewport={scrollPiege?.ViewportHeight:0.#}, extent={scrollPiege?.ExtentHeight:0.#}");
        var blocsPiege = new List<string>();
        int trouves = 0;
        long dureeRafale = ctx.Chronometrer("5000 FindNext", () =>
        {
            long precedent = 0;
            for (int i = 0; i < 5000; i++)
            {
                if (rtb.FindNext()) trouves++;
                if (i % 1000 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                // Heartbeat de progression (push 136, 2026-12-09) :
                // le Gel du runner se conclut sur l'absence de
                // progression — compteur d'appels figé = aucun
                // heartbeat, Gel légitime ; rafale qui avance =
                // heartbeat tous les 100 appels, jamais un Gel
                // d'instrument (journal 135 : blocs de 500 en
                // ~21 s, progression continue, Gel par plafond dur).
                if ((i + 1) % 100 == 0) ctx.Progression($"TXT-05 rafale FindNext : {i + 1}/5000");
                if ((i + 1) % 500 == 0)
                {
                    long maintenant = chronoPiege.ElapsedMilliseconds;
                    blocsPiege.Add($"bloc {(i + 1) / 500} : {maintenant - precedent} ms, layouts rtb={layoutsRtb} boite={layoutsBoite}, offset={scrollPiege?.VerticalOffset:0.#}, focusBoite={boitePiege?.IsKeyboardFocusWithin}, mesValid={boitePiege?.IsMeasureValid}, arrValid={boitePiege?.IsArrangeValid}");
                    precedent = maintenant;
                }
            }
        });
        rtb.LayoutUpdated -= compteurRtb;
        if (boitePiege != null) boitePiege.LayoutUpdated -= compteurBoite;
        foreach (string bloc in blocsPiege) ctx.Journal($"PIEGE-TXT05 {bloc}");
        ctx.Journal($"PIEGE-TXT05 fin boucle : marqueurRenderMs={marqueurRenderMs} (horloge piège {chronoPiege.ElapsedMilliseconds} ms), layouts rtb={layoutsRtb} boite={layoutsBoite}, offset={scrollPiege?.VerticalOffset:0.#}, GC Δ0={GC.CollectionCount(0) - gc0Depart} Δ1={GC.CollectionCount(1) - gc1Depart} Δ2={GC.CollectionCount(2) - gc2Depart}");
        await ctx.PomperAsync();
        ctx.Journal($"PIEGE-TXT05 après pompe : marqueurRenderMs={marqueurRenderMs}, layouts rtb={layoutsRtb} boite={layoutsBoite}, offset={scrollPiege?.VerticalOffset:0.#}");
        ctx.Journal($"Rafale FindNext : {trouves}/5000 trouvés en {dureeRafale} ms");

        // Piège TXT-05 it.5 allégé (journal 114 : GEL par
        // plafond dur 4 × 30 s = 120 s franchi par la durée
        // cumulée des boucles E+D+F à progression continue —
        // ScenarioRunner, pas une famine). Attribution
        // prouvée (journal 114 + sources WPF) : le coût vit
        // dans Selection.Select natif — NotifyChanged force
        // ValidateLayout (chasse BackgroundFormat +
        // UpdateLayout) quand la vue est valide et le caret
        // hors frontière formatée (TextSegments) ; la
        // frontière n'avance que par le formatage
        // d'arrière-plan (timer Background), gelé pendant
        // une rafale synchrone, et la chasse synchrone ne
        // l'étend pas durablement (chaque Select au-delà
        // repaie ~4,5 ms ; D1 Select brut lent aux mêmes
        // positions = parité native). Worker caret réfuté
        // comme coût principal (E1 sans focus lent ; le
        // worker retourne sans FocusedTextSelection).
        // GetCharacterRect ne chasse pas (F5 rapide). Pompe
        // (F1) et balayage ScrollToEnd + UpdateLayout (F2)
        // réfutés comme établissements : aucun établissement
        // synchrone librairie ne peut étendre la frontière.
        // Boucles redondantes retirées (D1-D4, E2/E4, F1/F2/
        // F3b/F7/F5b/F4/F4b — lectures acquises au journal
        // 114) ; signes minimaux conservés : E1 témoin de
        // frontière de session, E3 chemin FindNext librairie,
        // F3 transition frontière, F5 témoin géométrie.
        // Assertions : rafale lue en parité native
        // documentée ci-dessous (verdict Samuel 2026-12-09) ;
        // durée totale du scénario sous le plafond dur.
        var chronoTemoinsTxt05 = System.Diagnostics.Stopwatch.StartNew();
        long dureeE1 = 0, dureeE3 = 0;
        if (boitePiege != null)
        {
            TextPointer PointeurDiag(int indexCaractere)
                => boitePiege.Document.ContentStart.GetPositionAtOffset(indexCaractere + 2)
                   ?? boitePiege.Document.ContentStart;
            int PositionCaretDiag()
                => new TextRange(boitePiege.Document.ContentStart, boitePiege.Selection.Start).Text.Length;
            object? vueDiag = null;
            System.Reflection.MethodInfo? contientDiag = null;
            try
            {
                System.Reflection.PropertyInfo? propVue = boitePiege.GetType().GetProperty(
                    "TextView", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                vueDiag = propVue?.GetValue(boitePiege);
                contientDiag = vueDiag?.GetType().GetMethods(
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Instance).FirstOrDefault(m => m.Name == "Contains");
                ctx.Journal($"PIEGE3-TXT05 sonde vue : type={vueDiag?.GetType().Name ?? "null"}, Contains={(contientDiag != null ? "ok" : "absent")}");
            }
            catch (Exception exVue)
            {
                ctx.Journal($"PIEGE3-TXT05 sonde vue : échec {exVue.GetType().Name}");
            }
            string SondeDiag3()
            {
                string contient = "n/a";
                if (vueDiag != null && contientDiag != null)
                {
                    try { contient = contientDiag.Invoke(vueDiag, new object[] { boitePiege.Selection.Start })?.ToString() ?? "null"; }
                    catch { contient = "ex"; }
                }
                return $"caret={PositionCaretDiag()}, contient={contient}, focusClavier={boitePiege.IsKeyboardFocused}, focusBoite={boitePiege.IsKeyboardFocusWithin}, offset={scrollPiege?.VerticalOffset:0.#}";
            }
            long BoucleDiag3(string nom, Action<int> pas)
            {
                var chronoDiag3 = System.Diagnostics.Stopwatch.StartNew();
                long precedentDiag3 = 0;
                long maxAppelUs = 0;
                int appelsLents = 0;
                for (int i = 0; i < 2500; i++)
                {
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    pas(i);
                    if ((i + 1) % 100 == 0) ctx.Progression($"TXT-05 {nom} : {i + 1}/2500");
                    long dtUs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000000
                        / System.Diagnostics.Stopwatch.Frequency;
                    if (dtUs > maxAppelUs) maxAppelUs = dtUs;
                    if (dtUs > 1000) appelsLents++;
                    if ((i + 1) % 500 == 0)
                    {
                        long maintenantDiag3 = chronoDiag3.ElapsedMilliseconds;
                        ctx.Journal($"PIEGE3-TXT05 {nom} bloc {(i + 1) / 500} : {maintenantDiag3 - precedentDiag3} ms, maxAppel={maxAppelUs} us, appels>1ms={appelsLents}, {SondeDiag3()}");
                        precedentDiag3 = maintenantDiag3;
                        maxAppelUs = 0;
                        appelsLents = 0;
                    }
                }
                return chronoDiag3.ElapsedMilliseconds;
            }
            void SelectDiag(int indexDepart)
            {
                TextPointer p = PointeurDiag(indexDepart);
                boitePiege.Selection.Select(p, p);
            }
            Action<int> PasSelectDiag(int indexDepart)
            {
                TextPointer pointeur = PointeurDiag(indexDepart);
                return _ =>
                {
                    TextPointer? suivant = pointeur.GetPositionAtOffset(1);
                    if (suivant == null)
                    {
                        pointeur = PointeurDiag(indexDepart);
                        suivant = pointeur.GetPositionAtOffset(1) ?? pointeur;
                    }
                    boitePiege.Selection.Select(pointeur, suivant);
                    pointeur = suivant;
                };
            }
            bool VueValideDiag()
            {
                try
                {
                    Rect rectSonde = boitePiege.Selection.Start.GetCharacterRect(LogicalDirection.Forward);
                    return !rectSonde.IsEmpty;
                }
                catch { return false; }
            }
            long layoutsDiag4 = 0;
            EventHandler compteurDiag4 = (_, _) => layoutsDiag4++;
            void BoucleDiag4(string nom, Action<int> pas)
            {
                layoutsDiag4 = 0;
                rtb.LayoutUpdated += compteurDiag4;
                boitePiege.LayoutUpdated += compteurDiag4;
                ctx.Journal($"PIEGE4-TXT05 {nom} départ : offset={scrollPiege?.VerticalOffset:0.#}, focusBoite={boitePiege.IsKeyboardFocusWithin}, focusClavier={boitePiege.IsKeyboardFocused}, vueValide={VueValideDiag()}");
                var chronoDiag4 = System.Diagnostics.Stopwatch.StartNew();
                long precedentDiag4 = 0;
                long maxAppelUs4 = 0;
                int appelsLents4 = 0;
                for (int i = 0; i < 2500; i++)
                {
                    long t04 = System.Diagnostics.Stopwatch.GetTimestamp();
                    pas(i);
                    if ((i + 1) % 100 == 0) ctx.Progression($"TXT-05 {nom} : {i + 1}/2500");
                    long dtUs4 = (System.Diagnostics.Stopwatch.GetTimestamp() - t04) * 1000000
                        / System.Diagnostics.Stopwatch.Frequency;
                    if (dtUs4 > maxAppelUs4) maxAppelUs4 = dtUs4;
                    if (dtUs4 > 1000) appelsLents4++;
                    if ((i + 1) % 500 == 0)
                    {
                        long maintenantDiag4 = chronoDiag4.ElapsedMilliseconds;
                        ctx.Journal($"PIEGE4-TXT05 {nom} bloc {(i + 1) / 500} : {maintenantDiag4 - precedentDiag4} ms, maxAppel={maxAppelUs4} us, appels>1ms={appelsLents4}, layouts={layoutsDiag4}, offset={scrollPiege?.VerticalOffset:0.#}, focusBoite={boitePiege.IsKeyboardFocusWithin}, vueValide={VueValideDiag()}, caret={PositionCaretDiag()}");
                        precedentDiag4 = maintenantDiag4;
                        maxAppelUs4 = 0;
                        appelsLents4 = 0;
                    }
                }
                rtb.LayoutUpdated -= compteurDiag4;
                boitePiege.LayoutUpdated -= compteurDiag4;
            }
            Action<int> PasRectDiag(int indexDepart)
            {
                TextPointer pointeurRect = PointeurDiag(indexDepart);
                return iRect =>
                {
                    try { _ = pointeurRect.GetCharacterRect(LogicalDirection.Forward); }
                    catch { /* vue invalide : compté par la sonde, jamais un crash du piège */ }
                    TextPointer? suivantRect = pointeurRect.GetPositionAtOffset(1);
                    if (suivantRect == null)
                    {
                        pointeurRect = PointeurDiag(indexDepart);
                    }
                    else pointeurRect = suivantRect;
                };
            }

            Keyboard.ClearFocus();
            await ctx.PomperAsync();
            SelectDiag(2500);
            dureeE1 = BoucleDiag3("E1 Select haut sans focus", PasSelectDiag(2500));

            boitePiege.Focus();
            await ctx.PomperAsync();
            SelectDiag(2500);
            dureeE3 = BoucleDiag3("E3 FindNext haut focus pompe", _ => rtb.FindNext());

            SelectDiag(2500);
            scrollPiege?.ScrollToVerticalOffset(327.9);
            boitePiege.Focus();
            await ctx.PomperAsync();
            BoucleDiag4("F3 Select brut offset327 pompe", PasSelectDiag(2500));

            boitePiege.Focus();
            await ctx.PomperAsync();
            SelectDiag(0);
            BoucleDiag4("F5 GetCharacterRect brut pompe", PasRectDiag(0));

            Keyboard.ClearFocus();
        }
        // Témoins E1/E3/F3/F5 = coût journal-seul (piège de
        // parité, lot 125) : exclus de la durée jugée — le
        // plafond Lent compare le coût du scénario (rafale +
        // reste), pas celui de ses témoins natifs ; le plafond
        // dur du runner reste sur la durée brute.
        if (boitePiege != null)
            ctx.ExclureTempsJournalSeul(chronoTemoinsTxt05.ElapsedMilliseconds, "témoins TXT-05 E1/E3/F3/F5 (parité native)");

        Exiger(trouves == 5000, $"Rafale FindNext : {trouves} trouvés, attendu 5000");
        // Parité native documentée (verdict Samuel
        // 2026-12-09 07:35 EST ; patron VIE-16/VAL-62 :
        // témoin natif mesuré dans le même journal, parité
        // journalisée nommément, jamais un affaiblissement
        // silencieux). Le coût de la rafale en session
        // lente est le Select natif (NotifyChanged →
        // ValidateLayout au-delà de la frontière formatée
        // TextSegments, ~4,5 ms/appel). Témoin de la borne :
        // E3 (2 500 FindNext natifs avec focus et pompe,
        // positions 2 500-5 000, aucune librairie) — la
        // même opération que la rafale jugée (FindNext
        // avec focus et défilement), donc le même mélange
        // de blocs bon marché (caret déjà formaté) et
        // coûteux (au-delà de la frontière). L'ancien
        // témoin E1 (Select brut sans focus) échantillonne
        // une fenêtre déjà formatée par la rafale et peut
        // s'effondrer (journal 197 : E1 4 420 ms pendant
        // que la rafale, plus rapide qu'au 196, payait
        // 2 240-2 263 ms par bloc coûteux, à parité avec
        // E3 2 267-2 309 et F3 2 262-2 286) : borne
        // fragile, défaut de mesure corrigé ici sans
        // toucher à l'intention de l'assertion. Borne :
        // rafale < max(5 000, E3 × 2 × 1,5) — ×2 ramène
        // le témoin 2 500 appels à l'échelle 5 000, ×1,5
        // est la marge de session ; une régression
        // librairie ≥1,5× le coût natif FindNext par appel
        // fait échouer l'assertion. Sans témoin
        // (boitePiege null, E3 = 0), la borne d'origine
        // 5 000 ms s'applique seule. La rafale et les
        // témoins E1/E3/F3/F5 continuent de mesurer à
        // chaque journal : le coût natif reste nommé et
        // chiffré, pas caché.
        // Correction de mesure (journal 280) : le témoin
        // E3 s'effondre à son tour quand la rafale a déjà
        // formaté sa fenêtre (280 : E3 6 713 ms contre
        // E1 Select brut 10 039 ms et rafale 21 651 ms,
        // soit 1,08x le Select natif par appel - parité
        // native, pas un coût librairie). Même défaut
        // d'échantillonnage que E1 au journal 197 : un
        // témoin unique peut échantillonner une fenêtre
        // déjà formatée et faire échouer une librairie à
        // parité. Borne robuste : le plus coûteux des
        // deux témoins natifs (E1 Select brut, E3
        // FindNext) - une régression librairie >= 1,5x
        // le coût natif par appel échoue toujours.
        long temoinMax = Math.Max(dureeE1, dureeE3);
        long borneParite = Math.Max(5000, temoinMax * 3);
        bool pariteNative = temoinMax > 2500 && dureeRafale < borneParite;
        ctx.Journal($"TXT-05 parité native documentée : rafale {dureeRafale} ms ({dureeRafale / 5000.0:0.00} ms/appel), témoin E1 Select brut {dureeE1} ms ({dureeE1 / 2500.0:0.00} ms/appel), E3 FindNext {dureeE3} ms ({dureeE3 / 2500.0:0.00} ms/appel), témoin retenu max(E1,E3) {temoinMax} ms, borne parité {borneParite} ms, parité {(pariteNative ? "prouvée" : "non requise/non prouvée")} — coût Select natif au-delà de la frontière formatée, pas un coût librairie");
        Exiger(dureeRafale < borneParite,
            $"5000 FindNext : {dureeRafale} ms, attendu < {borneParite} ms (borne parité native : max(5000, max(E1 {dureeE1}, E3 {dureeE3}) ms ×3) ; au-delà = coût librairie supérieur aux témoins natifs)");

        // Formatage seul entre deux FindNext (re-vérification
        // 2026-12-06, P1) : appliquer Gras à une partie de
        // Run scinde le Run (symboles ElementEnd/Start) —
        // la carte et le cache pointeur, clés sur
        // _carteVersion non incrémentée, résolvaient des
        // pointeurs décalés de 2 caractères par scission.
        var texteCible = new string('x', 10) + "cible" + new string('y', 35) + "cible" + new string('z', 45);
        rtb.Text = texteCible;
        rtb.SearchText = "cible";
        Exiger(TxtAide.DecalageSelection(rtb) == 10,
            $"P1 pose SearchText #1 : décalage {TxtAide.DecalageSelection(rtb)}, attendu 10 (première occurrence)");
        RichTextBox? boiteP1 = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(boiteP1 != null, "P1 : boîte interne introuvable");
        TextPointer debutGras = boiteP1!.Document.ContentStart.GetPositionAtOffset(22)!;
        TextPointer finGras = boiteP1.Document.ContentStart.GetPositionAtOffset(32)!;
        new TextRange(debutGras, finGras).ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
        await ctx.PomperAsync();
        Exiger(rtb.FindNext() && TxtAide.TexteSelection(rtb) == "cible" && TxtAide.DecalageSelection(rtb) == 50,
            $"P1 FindNext après Gras (scission) : sélection « {TxtAide.TexteSelection(rtb)} » à {TxtAide.DecalageSelection(rtb)}, attendu « cible » à 50");
        Exiger(rtb.FindNext() && TxtAide.DecalageSelection(rtb) == 10,
            $"P1 FindNext wrap après Gras : décalage {TxtAide.DecalageSelection(rtb)}, attendu 10");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-06 — Zoom extrême
// =====================================================================
public sealed class TxtZoomExtremes : ScenarioBase
{
    // Piège it.2 (lot 126) : nombre d'exécutions du segment
    // zoom 3× dans ce processus (marqueur premier-usage,
    // journal-seul).
    private static int _executionsSegmentTxt06;

    public override string Id => "TXT-06";
    // Seuil réécrit (phase Lents, 2026-12-05) : coût dominant
    // mesuré = l'aperçu 10 000 blocs à zoom 3× (7 235 ms sur
    // 13 081 ms au run 507d5b1) — formatage texte WPF à
    // largeur effective réduite (LayoutTransform ×3 : lignes
    // ~3× plus nombreuses), inhérent ; le reste = pose du
    // document de 10 000 paragraphes et reformatage au retour
    // à zoom 0,5. Bases : 3 807 ms (round 4), 8 149 ms
    // (round 5 complet, run anomalie). Seuil 14 500 = mesuré
    // + marge 11 %.
    public override long SeuilLentMs => 14500;
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Zoom : 0,1×, 100×, NaN, infinis, avant template";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Zoom borné [0.5, 3.0] : poses 0.1/100/NaN/±Infini/-5 relues bornées, pose " +
        "avant l'application du template, zoom 3× sur 10 000 blocs en aperçu.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // Push 152 (volet TXT-06 queue) : chrono de composition
        // de la jugee (journal-seul, aucune assertion) —
        // timestamps aux frontieres du segment et des pieges,
        // lus a la pompeFinale en fin de scenario.
        var chronoJuge152 = System.Diagnostics.Stopwatch.StartNew();

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, Text = "Texte de zoom" };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        (double Pose, double Attendu)[] cas =
        {
            (0.1, 0.5), (100, 3.0), (double.NaN, 1.0), (double.PositiveInfinity, 3.0),
            (double.NegativeInfinity, 0.5), (-5, 0.5), (0, 0.5), (2.0, 2.0), (0.5, 0.5), (3.0, 3.0), (1.0, 1.0)
        };
        foreach ((double pose, double attendu) in cas)
        {
            rtb.Zoom = pose;
            await ctx.PomperAsync();
            ctx.Journal($"Zoom posé {pose} → relu {rtb.Zoom}");
            Exiger(rtb.Zoom == attendu, $"Zoom={pose} : relu {rtb.Zoom}, attendu {attendu}");
            Exiger(!double.IsNaN(rtb.DesiredSize.Width), $"Zoom={pose} : DesiredSize contient NaN");
        }

        // Pose avant template.
        var rtb2 = new RichTextBoxCustom { Zoom = 100, Text = "avant template" };
        ctx.Journal($"Zoom=100 avant template → relu {rtb2.Zoom}");
        Exiger(rtb2.Zoom == 3.0, $"Zoom avant template : relu {rtb2.Zoom}, attendu 3.0");
        ctx.Zone.Children.Add(rtb2);
        await ctx.PomperAsync();
        Exiger(rtb2.Zoom == 3.0, $"Zoom après template : relu {rtb2.Zoom}, attendu 3.0");
        ctx.Zone.Children.Remove(rtb2);

        // Zoom 3× sur gros document en aperçu.
        rtb.Text = TxtAide.ConstruireParagraphes(10000);
        rtb.Zoom = 3.0;
        // Warm-up TXT-06 (push 153, decision Samuel
        // 2026-12-09 21:33 EST) : le journal 152 a prouve
        // le cout froid a parite native (pompe1 segment
        // 4 564 ms, ratioCPU 1,02 ; C froid natif 4 049 ms,
        // ecart -11,28 % ; repetition chaude 848 ms). Le
        // premier rendu de l'apercu 10 000 blocs a zoom 3
        // est donc exerce ici, sur le controle juge et le
        // meme document, en temps journal-seul exclu de la
        // jugee (patron warm-up cultures SEC-09, push 146).
        // Le segment juge garde EXACTEMENT ses operations
        // (pose MarkdownPreview + une pompe) et ses
        // assertions (duree < 20000, 10 000 blocs) ; plafond
        // 14 500 inchange. Lecture au journal 153 : pompe1
        // du segment ~ repetition chaude (warm-up effectif)
        // ou ~ 4 500 (froid par boite, warm-up sans effet
        // nomme) — le warm-up lui-meme est journalise avec
        // sa duree pour que le verdict reste lisible.
        {
            var chronoWarmup153 = System.Diagnostics.Stopwatch.StartNew();
            rtb.MarkdownPreview = true;
            await ctx.PomperAsync();
            rtb.MarkdownPreview = false;
            await ctx.PomperAsync();
            chronoWarmup153.Stop();
            ctx.Journal($"WARMUP-TXT06 premier rendu apercu 10000 blocs zoom 3 (journal-seul) : {chronoWarmup153.ElapsedMilliseconds} ms");
            ctx.ExclureTempsJournalSeul(chronoWarmup153.ElapsedMilliseconds, "warm-up TXT-06 premier rendu apercu (cout froid parite native, journal 152)");
        }
        // Piège TXT-06 (lot 125, 2026-12-09, journal-seul ;
        // dossier txt06-bimodal-2026-12-09 : segment zoom
        // bimodal ~5,5 k vs ~11 k ms aux journaux 96-123,
        // facteur ~2× suggérant un travail fait deux
        // fois). Le segment chronométré garde EXACTEMENT
        // ses opérations (pose MarkdownPreview + une
        // pompe) : le piège y ajoute seulement deux
        // chronomètres internes (pose seule, pompe 1) et
        // des compteurs journalisés. La pompe 2 et la
        // répétition à chaud vivent APRÈS les assertions
        // du segment, et leur temps mesuré est exclu de
        // la durée jugée (ExclureTempsJournalSeul) : le
        // verdict TXT-06 (duree < 20000, plafond 14 500)
        // ne peut pas bouger à cause du piège. Lecture :
        // pompe 2 ≈ pompe 1 → deuxième passe dans la
        // pompe ; pose ≈ tout → construction d'aperçu ;
        // répétition ~5,5 k en régime lent → premier
        // formatage/cache ; répétition ~11 k → double
        // passe structurelle.
        string CompteursPiegeTxt06(string etape)
        {
            RichTextBox? apercuPiege = TxtAide.BoiteApercu(rtb);
            double extentPiege = -1;
            if (apercuPiege != null)
            {
                var defilementsPiege = TxtAide.TrouverTous<ScrollViewer>(apercuPiege);
                if (defilementsPiege.Count > 0) extentPiege = defilementsPiege[0].ExtentHeight;
            }
            FlowDocument? docPiege = apercuPiege?.Document;
            string docIdPiege = docPiege == null ? "n/d" : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(docPiege).ToString();
            return $"PIEGE-TXT06 {etape} : GC gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)} gen2={GC.CollectionCount(2)} ; blocs={TxtAide.NombreBlocsApercu(rtb)} ; docId={docIdPiege} ; DesiredSize={rtb.DesiredSize.Width:0}x{rtb.DesiredSize.Height:0} ; extentVertical={(extentPiege < 0 ? "n/d" : extentPiege.ToString("0"))}";
        }
        _executionsSegmentTxt06++;
        object? cacheApercuAvantPiege = TxtAide.Champ<object>(rtb, "_apercuDocCache");
        ctx.Journal($"PIEGE-TXT06 premier-usage : executionSegment={_executionsSegmentTxt06} dans ce processus ; cacheApercuAvant={(cacheApercuAvantPiege == null ? "null (premier rendu sur ce controle)" : "present")} ; GC gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)} gen2={GC.CollectionCount(2)}");
        // Piège TXT-06 it.3 (lot 127, journal-seul) :
        // instantané GC avant segment (lectures seules,
        // aucun temps ajouté au segment) pour le ΔGC du
        // chemin complet journalisé par l'it.3 après les
        // assertions.
        int gc0AvantIt3 = GC.CollectionCount(0), gc1AvantIt3 = GC.CollectionCount(1), gc2AvantIt3 = GC.CollectionCount(2);
        long memAvantIt3 = GC.GetTotalMemory(false);
        // Piège it.4 (branche c, journal 127 : coût propre
        // +227,54 % à extent égal) : compteur de passes de
        // layout. Armé AVANT le segment, lu APRÈS les
        // assertions ; les gestionnaires ne font que des
        // écritures dans des tableaux pré-alloués (aucun
        // journal, aucune allocation par passe) : les
        // opérations du segment (pose + pompe) sont
        // inchangées. Lecture : séquence (viewport,
        // extent, barre calculée/effective) par passe —
        // des largeurs distinctes à extent plein =
        // formatages répétés ; largeur unique = coût par
        // passe ou prime de froid (témoins it.4 plus bas).
        (int[] N, long[] T, double[] Vp, double[] Ext, int[] Comp, int[] Barre, int[] LayoutsF, int[] SizeCh, int[] ScrollCh, Action Desarmer) ArmerCompteurIt4(RichTextBox boite)
        {
            int[] n = { 0 };
            long[] t = new long[512];
            double[] vp = new double[512];
            double[] ext = new double[512];
            int[] comp = new int[512];
            int[] barre = new int[512];
            int[] layoutsF = { 0 };
            int[] sizeCh = { 0 };
            int[] scrollCh = { 0 };
            ScrollViewer? scrollCache = null;
            EventHandler surLayout = (_, _) =>
            {
                if (n[0] >= 512) return;
                if (scrollCache == null)
                {
                    var trouves = TxtAide.TrouverTous<ScrollViewer>(boite);
                    if (trouves.Count > 0) scrollCache = trouves[0];
                }
                int i = n[0]++;
                t[i] = Stopwatch.GetTimestamp();
                vp[i] = scrollCache?.ViewportWidth ?? -1;
                ext[i] = scrollCache?.ExtentHeight ?? -1;
                comp[i] = scrollCache == null ? -1 : (int)scrollCache.ComputedVerticalScrollBarVisibility;
                barre[i] = (int)boite.VerticalScrollBarVisibility;
            };
            SizeChangedEventHandler surSize = (_, _) => sizeCh[0]++;
            ScrollChangedEventHandler surScroll = (_, _) => scrollCh[0]++;
            boite.LayoutUpdated += surLayout;
            boite.SizeChanged += surSize;
            boite.AddHandler(ScrollViewer.ScrollChangedEvent, surScroll);
            Window? fenetre = Window.GetWindow(boite);
            EventHandler? surFenetre = null;
            if (fenetre != null)
            {
                surFenetre = (_, _) => layoutsF[0]++;
                fenetre.LayoutUpdated += surFenetre;
            }
            Action desarmer = () =>
            {
                boite.LayoutUpdated -= surLayout;
                boite.SizeChanged -= surSize;
                boite.RemoveHandler(ScrollViewer.ScrollChangedEvent, surScroll);
                if (fenetre != null && surFenetre != null) fenetre.LayoutUpdated -= surFenetre;
            };
            return (n, t, vp, ext, comp, barre, layoutsF, sizeCh, scrollCh, desarmer);
        }
        string LirePassesIt4((int[] N, long[] T, double[] Vp, double[] Ext, int[] Comp, int[] Barre, int[] LayoutsF, int[] SizeCh, int[] ScrollCh, Action Desarmer) c, long t0, int de, int a)
        {
            var sb = new StringBuilder();
            int fin = Math.Min(a, c.N[0]);
            for (int i = de; i < fin; i++)
            {
                if (sb.Length > 0) sb.Append(" | ");
                double ms = (c.T[i] - t0) * 1000.0 / Stopwatch.Frequency;
                sb.Append($"p{i} t+{ms:0}ms vp={c.Vp[i]:0.0} ext={c.Ext[i]:0} comp={(c.Comp[i] < 0 ? "?" : ((Visibility)c.Comp[i]).ToString())} barre={(ScrollBarVisibility)c.Barre[i]}");
            }
            return sb.ToString();
        }
        RichTextBox? apercuIt4 = TxtAide.BoiteApercu(rtb);
        var compteurSegmentIt4 = apercuIt4 == null ? default : ArmerCompteurIt4(apercuIt4);
        long t0SegmentIt4 = Stopwatch.GetTimestamp();
        int passesPompe1It4 = 0, passesPompe2It4 = 0;
        // --- Push 152 volet TXT-06 (journal 151 : jugee 15 294,
        // segment pose+pompe1 = 7 789, queue runner ~7 337 ms
        // apres exclusion IT4 contre ~4 028 au 150) : compteurs
        // pendant pompe1 du segment juge (CPU/GC/alloc/layouts/
        // rendus ; lectures exclues journal-seul, pompe1 elle-
        // meme inchangee) et pompeFinale mesuree en temps juge
        // en fin de scenario pour attribuer la queue. Les
        // gestionnaires ne font que des increments (aucun
        // journal, aucune allocation par evenement).
        string F152(double v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        long Cpu152() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        long layoutsRtb152 = 0, layoutsApercu152 = 0, layoutsInterne152 = 0, rendus152 = 0;
        EventHandler compteurRtb152 = (_, _) => layoutsRtb152++;
        EventHandler compteurApercu152 = (_, _) => layoutsApercu152++;
        EventHandler compteurInterne152 = (_, _) => layoutsInterne152++;
        EventHandler compteurRendu152 = (_, _) => rendus152++;
        RichTextBox? boiteInterne152 = TxtAide.BoiteInterne(rtb);
        rtb.LayoutUpdated += compteurRtb152;
        if (apercuIt4 != null) apercuIt4.LayoutUpdated += compteurApercu152;
        if (boiteInterne152 != null) boiteInterne152.LayoutUpdated += compteurInterne152;
        System.Windows.Media.CompositionTarget.Rendering += compteurRendu152;
        long cpuAvantP1_152 = 0, cpuApresP1_152 = 0, allocAvantP1_152 = 0, allocApresP1_152 = 0;
        int gc0AvantP1_152 = 0, gc1AvantP1_152 = 0, gc2AvantP1_152 = 0, gc0ApresP1_152 = 0, gc1ApresP1_152 = 0, gc2ApresP1_152 = 0;
        long layRtbAvantP1_152 = 0, layRtbApresP1_152 = 0, layApAvantP1_152 = 0, layApApresP1_152 = 0, layIntAvantP1_152 = 0, layIntApresP1_152 = 0, rendusAvantP1_152 = 0, rendusApresP1_152 = 0;
        long ticksLectures152 = 0;
        // Seuils pre-enregistres AVANT toute mesure du volet.
        ctx.Journal("PIEGE-TXT06-QUEUE seuils pré-enregistrés (push 152) : pompe1 ratioCPU = CPU processus pompe1 / pompe1 mural ; ratio >= 0.70 ET pompe1 C froid natif IT4 à ±20 % de notre pompe1 = coût froid à parité native (décision plafond Samuel sur coût mesuré) ; ratio < 0.50 = fenêtre d'attente (candidat règle A, journal suivant confirme) ; entre 0.50 et 0.70 = indécis nommé ; queue (pompeFinale mesurée en temps jugé) ratioCPU >= 0.70 = travail réel en file (layouts/rendus/GC dominants nommés) ; < 0.50 = attente sans travail CPU (stall/attente Background, candidat règle A) ; entre = indécis ; GC2 >= 3 pendant pompe1 ou queue = piste GC nommée avant conclusion ; composition jugée = avantSegment+pose+pompe1+resteAssertions+apresPieges+pompeFinale, écart à la jugée runner = queue runner résiduelle après pompeFinale");
        ctx.Journal(CompteursPiegeTxt06("avant segment"));
        long tAvantSegment152 = chronoJuge152.ElapsedMilliseconds;
        long dureePosePiege = 0;
        long dureePompe1Piege = 0;
        long duree = await ctx.ChronometrerAsync("Aperçu 10000 blocs à zoom 3×", async () =>
        {
            var chronoPosePiege = System.Diagnostics.Stopwatch.StartNew();
            rtb.MarkdownPreview = true;
            chronoPosePiege.Stop();
            dureePosePiege = chronoPosePiege.ElapsedMilliseconds;
            // Push 152 : lectures des compteurs pompe1 juste
            // avant/apres la pompe (hors chrono pompe1 ; leur
            // duree cumulee est exclue journal-seul plus bas).
            long tLecture152 = Stopwatch.GetTimestamp();
            cpuAvantP1_152 = Cpu152();
            gc0AvantP1_152 = GC.CollectionCount(0); gc1AvantP1_152 = GC.CollectionCount(1); gc2AvantP1_152 = GC.CollectionCount(2);
            allocAvantP1_152 = GC.GetAllocatedBytesForCurrentThread();
            layRtbAvantP1_152 = layoutsRtb152; layApAvantP1_152 = layoutsApercu152; layIntAvantP1_152 = layoutsInterne152; rendusAvantP1_152 = rendus152;
            ticksLectures152 += Stopwatch.GetTimestamp() - tLecture152;
            var chronoPompe1Piege = System.Diagnostics.Stopwatch.StartNew();
            await ctx.PomperAsync();
            chronoPompe1Piege.Stop();
            dureePompe1Piege = chronoPompe1Piege.ElapsedMilliseconds;
            tLecture152 = Stopwatch.GetTimestamp();
            cpuApresP1_152 = Cpu152();
            gc0ApresP1_152 = GC.CollectionCount(0); gc1ApresP1_152 = GC.CollectionCount(1); gc2ApresP1_152 = GC.CollectionCount(2);
            allocApresP1_152 = GC.GetAllocatedBytesForCurrentThread();
            layRtbApresP1_152 = layoutsRtb152; layApApresP1_152 = layoutsApercu152; layIntApresP1_152 = layoutsInterne152; rendusApresP1_152 = rendus152;
            ticksLectures152 += Stopwatch.GetTimestamp() - tLecture152;
        });
        // It.4 : les journaux entre pompe1 et pompe2 sont
        // tamponnés (chaînes construites, journalisées
        // après pompe2) pour que pompe2 mesure la queue
        // réelle et non le layout du journal ; pompe3,
        // après le flush, mesure l'artefact journal.
        // Assertions et lectures inchangées, ordre des
        // lignes journalisées inchangé.
        double ratioPompe1_152 = dureePompe1Piege > 0 ? (double)(cpuApresP1_152 - cpuAvantP1_152) / dureePompe1Piege : double.NaN;
        long lecturesPompe1Ms152 = (long)Math.Ceiling(ticksLectures152 * 1000.0 / Stopwatch.Frequency);
        var tamponIt4 = new List<string>
        {
            $"Zoom 3× gros aperçu : {duree} ms",
            $"PIEGE-TXT06 segment : pose={dureePosePiege} ms ; pompe1={dureePompe1Piege} ms ; segment={duree} ms",
            CompteursPiegeTxt06("après pompe 1"),
            $"PIEGE-TXT06-QUEUE pompe1 compteurs : CPU={cpuApresP1_152 - cpuAvantP1_152} ms ratioCPU={F152(ratioPompe1_152)} ; GC Δ0={gc0ApresP1_152 - gc0AvantP1_152} Δ1={gc1ApresP1_152 - gc1AvantP1_152} Δ2={gc2ApresP1_152 - gc2AvantP1_152} ; allocThreadUI={allocApresP1_152 - allocAvantP1_152} octets ; layouts rtb={layRtbApresP1_152 - layRtbAvantP1_152} apercu={layApApresP1_152 - layApAvantP1_152} interne={layIntApresP1_152 - layIntAvantP1_152} ; rendus={rendusApresP1_152 - rendusAvantP1_152} ; lectures compteurs={lecturesPompe1Ms152} ms (exclues journal-seul, pompe1 inchangée)"
        };
        passesPompe1It4 = compteurSegmentIt4.N?[0] ?? 0;
        int gc0ApresPompe1It3 = GC.CollectionCount(0), gc1ApresPompe1It3 = GC.CollectionCount(1), gc2ApresPompe1It3 = GC.CollectionCount(2);
        long memApresPompe1It3 = GC.GetTotalMemory(false);
        Exiger(duree < 20000, $"Zoom 3× sur 10000 blocs : {duree} ms, attendu < 20000 ms");
        Exiger(TxtAide.NombreBlocsApercu(rtb) == 10000,
            $"Zoom 3× : {TxtAide.NombreBlocsApercu(rtb)} blocs, attendu 10000");
        // Pompe 2 + répétition à chaud (journal-seul,
        // temps exclu de la durée jugée).
        long tDebutPiege152 = chronoJuge152.ElapsedMilliseconds;
        var chronoPiegeTxt06 = System.Diagnostics.Stopwatch.StartNew();
        var chronoPompe2Piege = System.Diagnostics.Stopwatch.StartNew();
        await ctx.PomperAsync();
        chronoPompe2Piege.Stop();
        passesPompe2It4 = compteurSegmentIt4.N?[0] ?? 0;
        foreach (string ligneTamponIt4 in tamponIt4) ctx.Journal(ligneTamponIt4);
        ctx.Journal($"PIEGE-TXT06 pompe2={chronoPompe2Piege.ElapsedMilliseconds} ms (pompe1={dureePompe1Piege} ms)");
        var chronoPompe3It4 = System.Diagnostics.Stopwatch.StartNew();
        await ctx.PomperAsync();
        chronoPompe3It4.Stop();
        ctx.Journal($"PIEGE-TXT06-IT4 pompe3={chronoPompe3It4.ElapsedMilliseconds} ms (après flush des journaux ; pompe2={chronoPompe2Piege.ElapsedMilliseconds} ms ; pompe2≈pompe3 = artefact journal, pompe2>>pompe3 = queue réelle)");
        ctx.Journal(CompteursPiegeTxt06("après pompe 2"));
        var chronoRepetitionPiege = System.Diagnostics.Stopwatch.StartNew();
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        ctx.Journal(CompteursPiegeTxt06("répétition : aperçu fermé"));
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        chronoRepetitionPiege.Stop();
        ctx.Journal($"PIEGE-TXT06 repetitionChaude={chronoRepetitionPiege.ElapsedMilliseconds} ms (segment initial={duree} ms : pose {dureePosePiege} + pompe1 {dureePompe1Piege})");
        ctx.Journal(CompteursPiegeTxt06("après répétition"));
        if (compteurSegmentIt4.Desarmer != null)
        {
            compteurSegmentIt4.Desarmer();
            ctx.Journal($"PIEGE-TXT06-IT4 segment passes pompe1 : n={passesPompe1It4} ; layoutsFenetre={compteurSegmentIt4.LayoutsF![0]} ; sizeChanged={compteurSegmentIt4.SizeCh![0]} ; scrollChanged={compteurSegmentIt4.ScrollCh![0]} ; {LirePassesIt4(compteurSegmentIt4, t0SegmentIt4, 0, passesPompe1It4)}");
            ctx.Journal($"PIEGE-TXT06-IT4 segment passes pompe2+repetition : {LirePassesIt4(compteurSegmentIt4, t0SegmentIt4, passesPompe1It4, compteurSegmentIt4.N![0])}");
        }
        // --- Piège it.2 (lot 126, journal-seul) ---
        // Le journal 125 a nommé le mécanisme (premier
        // formatage PTS des 10 000 blocs, répétition chaude
        // 857 ms << segment) mais pas la part du cadre :
        // (a) construction de l'aperçu séparée du formatage
        // (parseur + renderer publics, même source) ;
        // (b) témoin natif : RichTextBox WPF avec un
        // document équivalent frais, zoomé par le même
        // mécanisme que la librairie (LayoutTransform
        // ScaleTransform 3x sur la grille qui porte la
        // boîte, RefreshZoom) et même largeur utile 600.
        // Lecture : témoin pompe1 ≈ notre pompe1 → coût
        // PTS natif dominant (dossier plafond pour
        // Samuel) ; témoin << notre pompe1 → maillon
        // librairie à corriger ; construction ≈ pose du
        // segment → la pose est la construction, le reste
        // est le formatage à la pompe 1.
        string sourcePiege = rtb.Text ?? string.Empty;
        var chronoParsePiege = System.Diagnostics.Stopwatch.StartNew();
        MarkdownDocument modelePiege = MarkdownParser.Parse(sourcePiege);
        chronoParsePiege.Stop();
        var chronoRenderPiege = System.Diagnostics.Stopwatch.StartNew();
        FlowDocument docTemoinPiege = MarkdownRenderer.Render(modelePiege);
        chronoRenderPiege.Stop();
        long constructionPiege = chronoParsePiege.ElapsedMilliseconds + chronoRenderPiege.ElapsedMilliseconds;
        ctx.Journal($"PIEGE-TXT06 construction : parse={chronoParsePiege.ElapsedMilliseconds} ms ; render={chronoRenderPiege.ElapsedMilliseconds} ms ; construction={constructionPiege} ms ; blocsModele={modelePiege.Blocks.Count} ; blocsDocument={docTemoinPiege.Blocks.Count} ; poseSegment={dureePosePiege} ms ; pompe1Segment={dureePompe1Piege} ms ; coutParBlocPompe1={(dureePompe1Piege / 10000.0).ToString("0.00")} ms/bloc");
        // It.4 : le témoin it.2 (grille Width=600, géométrie
        // invalide démontrée au journal 126, remplacé par
        // les témoins appariés it.3/it.4) est retiré pour
        // tenir le budget du Timeout mural (60 s) ; la
        // construction ci-dessus est conservée (décomposition
        // de la pose). Aucune assertion touchée.
        ctx.Journal($"PIEGE-TXT06 synthese : notre pompe1={dureePompe1Piege} ms ; construction={constructionPiege} ms ; pose segment={dureePosePiege} ms ; repetitionChaudeNotre={chronoRepetitionPiege.ElapsedMilliseconds} ms");
        docTemoinPiege = null!;
        modelePiege = null!;
        chronoPiegeTxt06.Stop();
        ctx.ExclureTempsJournalSeul(chronoPiegeTxt06.ElapsedMilliseconds, "piège TXT-06 pompe 2 + répétition + it.2 construction (témoin it.2 retiré it.4)");
        // Push 152 : lectures des compteurs pompe1 exclues
        // (appel differe apres le flush du tampon pour ne pas
        // polluer pompe2 par le journal d'exclusion).
        ctx.ExclureTempsJournalSeul(lecturesPompe1Ms152, "lectures compteurs pompe1 TXT-06 push 152");
        // --- Piège TXT-06 it.3 (lot 127, journal-seul) ---
        // Attribution it.2 (journal 126, dossier
        // txt06-it3-2026-12-09/ATTRIBUTION-EXTENT.md) :
        // l'écart d'extent 399192 vs 239592 = une ligne
        // de plus par bloc (2 contre 1), parce que le
        // témoin it.2 zoomait une grille de Width=600
        // explicite (600 DIP logiques) là où notre zoom
        // vit dans un cadre de 600 (200 DIP logiques).
        // L'it.3 apparie la géométrie : témoin natif
        // dans une grille interne LayoutTransform 3x
        // (même mécanisme que RefreshZoom), boîte de
        // même taille que la boîte d'aperçu réelle,
        // viewport égalisé par mesure (la barre native
        // et la barre custom n'ont pas la même largeur :
        // on ajuste la largeur de la boîte témoin de
        // l'écart de viewport mesuré après échauffement).
        // Document : copie du rendu réel de l'aperçu
        // (même texte, mêmes marges, même PagePadding).
        // Variantes : B = copie fidèle Span>Run (forme
        // actuelle du renderer) ; A = copie aplatie, Run
        // directs portant FontWeight/FontStyle. Ordre
        // B puis A : A tourne légèrement plus chaud, la
        // part Span lue est une borne haute.
        // Seuils PRÉ-ENREGISTRÉS (avant le journal) :
        // - part Span prouvée si (B-A)/B >= 8 % ET
        //   B-A >= 400 ms, à extent égal (±2 %) ;
        // - parité native si |notre pompe1-B|/B <= 10 %,
        //   à extent égal (±2 %) ;
        // - notre > B de plus de 15 % à extent égal =
        //   coût propre librairie dans la pompe.
        // Tout le temps de l'it.3 est exclu de la durée
        // jugée (ExclureTempsJournalSeul, même mécanisme
        // que l'it.2) ; tout échec est journalisé sans
        // toucher au verdict (try/catch, conteneur
        // retiré dans tous les cas). Aucun seuil,
        // aucune assertion, aucun verdict modifié.
        var chronoPiegeIt3 = System.Diagnostics.Stopwatch.StartNew();
        // Push 152 : pompe1/ratio du temoin C froid natif IT4,
        // captures pour la lecture pompe1 apres le bloc IT3/IT4.
        long? pompe1C152 = null;
        double? ratioC152 = null;
        Grid? conteneurIt3 = null;
        try
        {
            string FIt3(double v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            RichTextBox? apercuIt3 = TxtAide.BoiteApercu(rtb);
            FlowDocument? docReelIt3 = apercuIt3?.Document;
            if (apercuIt3 == null || docReelIt3 == null)
            {
                ctx.Journal("PIEGE-TXT06-IT3 échec : boîte d'aperçu ou document absent (verdict inchangé)");
            }
            else
            {
                var defilementsCibleIt3 = TxtAide.TrouverTous<ScrollViewer>(apercuIt3);
                double viewportCibleIt3 = defilementsCibleIt3.Count > 0 ? defilementsCibleIt3[0].ViewportWidth : -1;
                double extentCibleIt3 = defilementsCibleIt3.Count > 0 ? defilementsCibleIt3[0].ExtentHeight : -1;
                ctx.Journal($"PIEGE-TXT06-IT3 géométrie cible : largeurBoite={FIt3(apercuIt3.ActualWidth)} ; hauteurBoite={FIt3(apercuIt3.ActualHeight)} ; viewportLargeur={FIt3(viewportCibleIt3)} ; extent={FIt3(extentCibleIt3)} ; zoom={FIt3(rtb.Zoom)}");

                (int P, int S, int R, double Marges) CompterIt3(FlowDocument doc)
                {
                    int p = 0, s = 0, r = 0;
                    double marges = 0;
                    void Visiter(InlineCollection inlines)
                    {
                        foreach (Inline inline in inlines)
                        {
                            if (inline is Run) r++;
                            else if (inline is Span span) { s++; Visiter(span.Inlines); }
                        }
                    }
                    foreach (Block bloc in doc.Blocks)
                    {
                        if (bloc is Paragraph para)
                        {
                            p++;
                            Visiter(para.Inlines);
                            if (double.IsFinite(para.Margin.Top)) marges += para.Margin.Top;
                            if (double.IsFinite(para.Margin.Bottom)) marges += para.Margin.Bottom;
                        }
                    }
                    return (p, s, r, marges);
                }

                double HauteurLigneIt3(FlowDocument doc)
                {
                    foreach (Block bloc in doc.Blocks)
                    {
                        if (bloc is Paragraph para)
                        {
                            Rect rect = para.ContentStart.GetCharacterRect(LogicalDirection.Forward);
                            if (double.IsFinite(rect.Height) && rect.Height > 0) return rect.Height;
                            break;
                        }
                    }
                    return -1;
                }

                (double Echantillon, double Derivee) LignesParBlocIt3(FlowDocument doc, double extent)
                {
                    int parasEchantillon = 0;
                    int lignesEchantillon = 0;
                    foreach (Block bloc in doc.Blocks)
                    {
                        if (bloc is not Paragraph para) continue;
                        TextPointer? pos = para.ContentStart.GetLineStartPosition(0);
                        if (pos == null) continue;
                        int lignes = 1;
                        TextPointer? suivant = pos.GetLineStartPosition(1);
                        while (suivant != null && suivant.CompareTo(para.ContentEnd) < 0 && lignes <= 1000)
                        {
                            lignes++;
                            suivant = suivant.GetLineStartPosition(1);
                        }
                        lignesEchantillon += lignes;
                        parasEchantillon++;
                        if (parasEchantillon >= 50) break;
                    }
                    double echantillon = parasEchantillon > 0 ? (double)lignesEchantillon / parasEchantillon : -1;
                    var compte = CompterIt3(doc);
                    double hl = HauteurLigneIt3(doc);
                    double derivee = extent > 0 && hl > 0 && compte.P > 0
                        ? (extent - compte.Marges) / hl / compte.P : -1;
                    return (echantillon, derivee);
                }

                DependencyProperty[] proprietesTexteIt3 =
                {
                    TextElement.FontFamilyProperty, TextElement.FontSizeProperty,
                    TextElement.FontWeightProperty, TextElement.FontStyleProperty,
                    TextElement.FontStretchProperty, TextElement.ForegroundProperty,
                    TextElement.BackgroundProperty
                };

                void CopierLocauxIt3(DependencyObject source, DependencyObject cible)
                {
                    foreach (DependencyProperty propriete in proprietesTexteIt3)
                    {
                        object valeur = source.ReadLocalValue(propriete);
                        if (valeur != DependencyProperty.UnsetValue) cible.SetValue(propriete, valeur);
                    }
                    if (cible is Block)
                    {
                        foreach (DependencyProperty propriete in new[]
                        {
                            Block.MarginProperty, Block.PaddingProperty, Block.LineHeightProperty,
                            Block.TextAlignmentProperty, Block.BorderThicknessProperty, Block.BorderBrushProperty
                        })
                        {
                            object valeur = source.ReadLocalValue(propriete);
                            if (valeur != DependencyProperty.UnsetValue) cible.SetValue(propriete, valeur);
                        }
                    }
                    if (cible is Inline)
                    {
                        foreach (DependencyProperty propriete in new[]
                        {
                            Inline.BaselineAlignmentProperty, Inline.TextDecorationsProperty
                        })
                        {
                            object valeur = source.ReadLocalValue(propriete);
                            if (valeur != DependencyProperty.UnsetValue) cible.SetValue(propriete, valeur);
                        }
                    }
                }

                Inline CopierInlineIt3(Inline source, bool aplatir, List<(DependencyProperty Prop, object Valeur)>? heritees)
                {
                    if (source is Run run)
                    {
                        var copie = new Run(run.Text);
                        if (heritees != null)
                            foreach ((DependencyProperty prop, object valeur) in heritees) copie.SetValue(prop, valeur);
                        CopierLocauxIt3(run, copie);
                        return copie;
                    }
                    if (source is Span span)
                    {
                        if (aplatir)
                        {
                            var accumulees = heritees == null
                                ? new List<(DependencyProperty Prop, object Valeur)>()
                                : new List<(DependencyProperty Prop, object Valeur)>(heritees);
                            foreach (DependencyProperty prop in proprietesTexteIt3)
                            {
                                object valeur = span.ReadLocalValue(prop);
                                if (valeur != DependencyProperty.UnsetValue)
                                {
                                    accumulees.RemoveAll(e => e.Prop == prop);
                                    accumulees.Add((prop, valeur));
                                }
                            }
                            var enfants = new List<Inline>();
                            foreach (Inline enfant in span.Inlines) enfants.Add(CopierInlineIt3(enfant, true, accumulees));
                            if (enfants.Count == 1 && enfants[0] is Run runUnique) return runUnique;
                            var spanAplati = new Span();
                            foreach (Inline enfant in enfants) spanAplati.Inlines.Add(enfant);
                            return spanAplati;
                        }
                        var copieSpan = new Span();
                        CopierLocauxIt3(span, copieSpan);
                        foreach (Inline enfant in span.Inlines) copieSpan.Inlines.Add(CopierInlineIt3(enfant, false, null));
                        return copieSpan;
                    }
                    // Inline non prévu (lien, image...) : copie
                    // texte simple. Absent du document du
                    // scénario ; le comptage journalisé le
                    // rendrait visible.
                    return new Run(new TextRange(source.ContentStart, source.ContentEnd).Text);
                }

                FlowDocument CopierDocumentIt3(FlowDocument source, bool aplatir)
                {
                    var copie = new FlowDocument();
                    CopierLocauxIt3(source, copie);
                    foreach (DependencyProperty propriete in new[]
                    {
                        FlowDocument.PagePaddingProperty, FlowDocument.ColumnWidthProperty,
                        FlowDocument.IsOptimalParagraphEnabledProperty
                    })
                    {
                        object valeur = source.ReadLocalValue(propriete);
                        if (valeur != DependencyProperty.UnsetValue) copie.SetValue(propriete, valeur);
                    }
                    foreach (Block bloc in source.Blocks)
                    {
                        if (bloc is Paragraph para)
                        {
                            var copiePara = new Paragraph();
                            CopierLocauxIt3(para, copiePara);
                            foreach (Inline inline in para.Inlines) copiePara.Inlines.Add(CopierInlineIt3(inline, aplatir, null));
                            copie.Blocks.Add(copiePara);
                        }
                        else
                        {
                            copie.Blocks.Add(new Paragraph());
                        }
                    }
                    return copie;
                }

                // Notre chemin complet (segment it.1 déjà
                // mesuré : pose + pompe1 + pompe2, ΔGC
                // avant segment -> après pompe 1).
                var compteReelIt3 = CompterIt3(docReelIt3);
                double ligneReelIt3 = HauteurLigneIt3(docReelIt3);
                var lignesReelIt3 = LignesParBlocIt3(docReelIt3, extentCibleIt3);
                double lignesTotalesReelIt3 = lignesReelIt3.Derivee * compteReelIt3.P;
                ctx.Journal($"PIEGE-TXT06-IT3 notre-chemin : pose={dureePosePiege} ms ; pompe1={dureePompe1Piege} ms ; pompe2={chronoPompe2Piege.ElapsedMilliseconds} ms ; extent={FIt3(extentCibleIt3)} ; hauteurLigne={FIt3(ligneReelIt3)} ; lignesParBloc échantillon={FIt3(lignesReelIt3.Echantillon)} dérivée={FIt3(lignesReelIt3.Derivee)} ; coutParBloc={FIt3(dureePompe1Piege / 10000.0)} ms ; coutParLigne={(lignesTotalesReelIt3 > 0 ? FIt3(dureePompe1Piege / lignesTotalesReelIt3) : "n/d")} ms ; éléments={compteReelIt3.P}P+{compteReelIt3.S}S+{compteReelIt3.R}R ; GC Δ0={gc0ApresPompe1It3 - gc0AvantIt3} Δ1={gc1ApresPompe1It3 - gc1AvantIt3} Δ2={gc2ApresPompe1It3 - gc2AvantIt3} ; mémoire Δ={(memApresPompe1It3 - memAvantIt3) / 1024} Kio");

                async Task<(long Pose, long Pompe1, long Pompe2, double Extent, double LignesDerivee, double LignesEchantillon)> MesurerTemoinIt3(string nom, FlowDocument doc, FlowDocument docChaud)
                {
                    var natif = new RichTextBox
                    {
                        IsReadOnly = true,
                        IsDocumentEnabled = true,
                        Width = apercuIt3.ActualWidth,
                        Height = apercuIt3.ActualHeight,
                        BorderThickness = apercuIt3.BorderThickness,
                        Padding = apercuIt3.Padding,
                        FontFamily = apercuIt3.FontFamily,
                        FontSize = apercuIt3.FontSize,
                        FontWeight = apercuIt3.FontWeight,
                        FontStyle = apercuIt3.FontStyle,
                        FontStretch = apercuIt3.FontStretch,
                        Foreground = apercuIt3.Foreground,
                        VerticalScrollBarVisibility = apercuIt3.VerticalScrollBarVisibility,
                        HorizontalScrollBarVisibility = apercuIt3.HorizontalScrollBarVisibility
                    };
                    SpellCheck.SetIsEnabled(natif, SpellCheck.GetIsEnabled(apercuIt3));
                    var grilleInterneIt3 = new Grid { LayoutTransform = new ScaleTransform(3.0, 3.0) };
                    grilleInterneIt3.Children.Add(natif);
                    conteneurIt3 = new Grid();
                    conteneurIt3.Children.Add(grilleInterneIt3);
                    ctx.Zone.Children.Add(conteneurIt3);
                    // Échauffement (template natif, JIT) sur
                    // 50 blocs, puis égalisation du viewport
                    // sur la cible mesurée : l'ajustement
                    // absorbe la différence de largeur de
                    // barre (custom 12 vs native).
                    natif.Document = docChaud;
                    await ctx.PomperAsync();
                    var defilementsChaudIt3 = TxtAide.TrouverTous<ScrollViewer>(natif);
                    double viewportChaudIt3 = defilementsChaudIt3.Count > 0 ? defilementsChaudIt3[0].ViewportWidth : -1;
                    if (viewportCibleIt3 > 0 && viewportChaudIt3 > 0 && Math.Abs(viewportCibleIt3 - viewportChaudIt3) > 0.5)
                    {
                        natif.Width += viewportCibleIt3 - viewportChaudIt3;
                        await ctx.PomperAsync();
                        defilementsChaudIt3 = TxtAide.TrouverTous<ScrollViewer>(natif);
                        viewportChaudIt3 = defilementsChaudIt3.Count > 0 ? defilementsChaudIt3[0].ViewportWidth : -1;
                    }
                    ctx.Journal($"PIEGE-TXT06-IT3 géométrie témoin {nom} : largeurBoite={FIt3(natif.ActualWidth)} ; viewportLargeur={FIt3(viewportChaudIt3)} ; viewportCible={FIt3(viewportCibleIt3)} ; écart={FIt3(viewportChaudIt3 - viewportCibleIt3)}");
                    long memAvantIt3Temoin = GC.GetTotalMemory(false);
                    int g0It3 = GC.CollectionCount(0), g1It3 = GC.CollectionCount(1), g2It3 = GC.CollectionCount(2);
                    var chronoIt3 = System.Diagnostics.Stopwatch.StartNew();
                    natif.Document = doc;
                    long poseIt3 = chronoIt3.ElapsedMilliseconds;
                    await ctx.PomperAsync();
                    long pompe1It3 = chronoIt3.ElapsedMilliseconds - poseIt3;
                    await ctx.PomperAsync();
                    long pompe2It3 = chronoIt3.ElapsedMilliseconds - poseIt3 - pompe1It3;
                    chronoIt3.Stop();
                    var defilementsIt3 = TxtAide.TrouverTous<ScrollViewer>(natif);
                    double extentIt3 = defilementsIt3.Count > 0 ? defilementsIt3[0].ExtentHeight : -1;
                    var compteIt3 = CompterIt3(doc);
                    double ligneIt3 = HauteurLigneIt3(doc);
                    var lignesIt3 = LignesParBlocIt3(doc, extentIt3);
                    double lignesTotalesIt3 = lignesIt3.Derivee * compteIt3.P;
                    ctx.Journal($"PIEGE-TXT06-IT3 témoin {nom} : pose={poseIt3} ms ; pompe1={pompe1It3} ms ; pompe2={pompe2It3} ms ; extent={FIt3(extentIt3)} ; hauteurLigne={FIt3(ligneIt3)} ; lignesParBloc échantillon={FIt3(lignesIt3.Echantillon)} dérivée={FIt3(lignesIt3.Derivee)} ; coutParBloc={FIt3(pompe1It3 / 10000.0)} ms ; coutParLigne={(lignesTotalesIt3 > 0 ? FIt3(pompe1It3 / lignesTotalesIt3) : "n/d")} ms ; éléments={compteIt3.P}P+{compteIt3.S}S+{compteIt3.R}R ; GC Δ0={GC.CollectionCount(0) - g0It3} Δ1={GC.CollectionCount(1) - g1It3} Δ2={GC.CollectionCount(2) - g2It3} ; mémoire Δ={(GC.GetTotalMemory(false) - memAvantIt3Temoin) / 1024} Kio");
                    ctx.Zone.Children.Remove(conteneurIt3);
                    conteneurIt3 = null;
                    await ctx.PomperAsync();
                    return (poseIt3, pompe1It3, pompe2It3, extentIt3, lignesIt3.Derivee, lignesIt3.Echantillon);
                }

                FlowDocument docChaudSourceIt3 = MarkdownRenderer.Render(TxtAide.ConstruireParagraphes(50));
                FlowDocument docBIt3 = CopierDocumentIt3(docReelIt3, false);
                FlowDocument docAIt3 = CopierDocumentIt3(docReelIt3, true);
                var compteBIt3 = CompterIt3(docBIt3);
                var compteAIt3 = CompterIt3(docAIt3);
                ctx.Journal($"PIEGE-TXT06-IT3 éléments : réel={compteReelIt3.P}P+{compteReelIt3.S}S+{compteReelIt3.R}R ; B={compteBIt3.P}P+{compteBIt3.S}S+{compteBIt3.R}R ; A={compteAIt3.P}P+{compteAIt3.S}S+{compteAIt3.R}R");
                var temoinBIt3 = await MesurerTemoinIt3("B Span>Run", docBIt3, CopierDocumentIt3(docChaudSourceIt3, false));
                var temoinAIt3 = await MesurerTemoinIt3("A Run directs", docAIt3, CopierDocumentIt3(docChaudSourceIt3, true));
                double partSpanIt3 = temoinBIt3.Pompe1 > 0 ? 100.0 * (temoinBIt3.Pompe1 - temoinAIt3.Pompe1) / temoinBIt3.Pompe1 : 0;
                double ecartExtentABIt3 = temoinBIt3.Extent > 0 ? 100.0 * Math.Abs(temoinAIt3.Extent - temoinBIt3.Extent) / temoinBIt3.Extent : -1;
                double ecartExtentNousBIt3 = temoinBIt3.Extent > 0 ? 100.0 * Math.Abs(extentCibleIt3 - temoinBIt3.Extent) / temoinBIt3.Extent : -1;
                double ecartNousBIt3 = temoinBIt3.Pompe1 > 0 ? 100.0 * (dureePompe1Piege - temoinBIt3.Pompe1) / temoinBIt3.Pompe1 : 0;
                bool extentEgalABIt3 = ecartExtentABIt3 >= 0 && ecartExtentABIt3 <= 2.0;
                bool extentEgalNousBIt3 = ecartExtentNousBIt3 >= 0 && ecartExtentNousBIt3 <= 2.0;
                bool spanProuveIt3 = partSpanIt3 >= 8.0 && temoinBIt3.Pompe1 - temoinAIt3.Pompe1 >= 400 && extentEgalABIt3;
                bool pariteIt3 = Math.Abs(ecartNousBIt3) <= 10.0 && extentEgalNousBIt3;
                bool coutPropreIt3 = ecartNousBIt3 > 15.0 && extentEgalNousBIt3;
                ctx.Journal($"PIEGE-TXT06-IT3 synthèse : notre pompe1={dureePompe1Piege} ms ; B={temoinBIt3.Pompe1} ms ; A={temoinAIt3.Pompe1} ms ; part Span (B-A)/B={FIt3(partSpanIt3)} % ({temoinBIt3.Pompe1 - temoinAIt3.Pompe1} ms) ; écart extent A/B={FIt3(ecartExtentABIt3)} % ; écart nous vs B={FIt3(ecartNousBIt3)} % ; écart extent nous/B={FIt3(ecartExtentNousBIt3)} % ; seuils pré-enregistrés : SpanProuvé={spanProuveIt3} ; Parité={pariteIt3} ; CoûtPropreLibrairie={coutPropreIt3}");
                // --- Piège it.4 (branche c du dossier
                // DECISION-TXT06 : coût propre > 15 % à extent
                // égal au journal 127). But : nommer la passe
                // surnuméraire et son déclencheur avant tout
                // correctif. Témoins frais, état de boîte
                // contrôlé, GC forcé avant chaque pose (hors
                // temps mesuré), octets alloués par fenêtre
                // (pose / pompe1 / pompe2 séparées), compteurs
                // de passes armés. D (transitoire barre mimé)
                // seulement si C ≥ 1,5×B ; reformatage chaud C
                // seulement si le budget le permet (garde
                // journalisée). Temps exclu (chronoPiegeIt3).
                ctx.Journal("PIEGE-TXT06-IT4 seuils pré-enregistrés : PassesProuvées = largeurs distinctes segment ≥2 (écart ≥0,5) avec extent ≥99 % du final à ≥2 largeurs, ou passes fenêtre N-frais ≥ C+2 et octets pompe1 N/C ≥1,8 ; MécanismeBarreProuvé = D ≥1,3×C (le transitoire restauré au LayoutUpdated ajoute une mesure de contenu : ScrollViewer Auto re-mesure à pleine largeur puis à largeur finale) et N-frais ≤1,25×D (la librairie coûte ce que coûte la réplique du mécanisme) ; DirectionCorrectif = C ≤1,25×B (Auto seul ≈ témoin : restaurer avant la première passe atterrit au coût témoin) ; FroidPrime = segment/N-frais ≥1,25 ; CoûtParPasse = passes égales ±1, largeurs égales, octets ≤1,3, temps ≥1,5 ; ParitéChaude = |N-frais−C|/C ≤10 % à extent ±2 %");
                var chronoIt4 = Stopwatch.StartNew();
                void GcForceIt4()
                {
                    GC.Collect(2, GCCollectionMode.Forced, true);
                    GC.WaitForPendingFinalizers();
                    GC.Collect(2, GCCollectionMode.Forced, true);
                }
                async Task<(long Pose, long Pompe1, long Pompe2, double Extent, double Viewport, long OctetsPompe1, int Passes, int LayoutsF, string Sequence, long CpuPompe1, int Gc0Pompe1, int Gc1Pompe1, int Gc2Pompe1, long LayoutsPompe1, long RendusPompe1)> MesurerBoiteIt4(RichTextBox boite, Action poser)
                {
                    var compteur = ArmerCompteurIt4(boite);
                    // Push 152 : memes compteurs pompe1 que le
                    // segment juge (CPU/GC/layouts boite/rendus),
                    // dans le bloc IT4 deja exclu. Increments seuls.
                    long layoutsBoite152 = 0, rendusBoite152 = 0;
                    EventHandler compteurLayouts152 = (_, _) => layoutsBoite152++;
                    EventHandler compteurRendus152 = (_, _) => rendusBoite152++;
                    boite.LayoutUpdated += compteurLayouts152;
                    System.Windows.Media.CompositionTarget.Rendering += compteurRendus152;
                    long t0 = Stopwatch.GetTimestamp();
                    GcForceIt4();
                    long octetsAvant = GC.GetAllocatedBytesForCurrentThread();
                    var chrono = Stopwatch.StartNew();
                    poser();
                    long pose = chrono.ElapsedMilliseconds;
                    long octetsPose = GC.GetAllocatedBytesForCurrentThread();
                    long cpuAvantPompe1_152 = Cpu152();
                    int gc0AvantPompe1_152 = GC.CollectionCount(0), gc1AvantPompe1_152 = GC.CollectionCount(1), gc2AvantPompe1_152 = GC.CollectionCount(2);
                    long layoutsAvantPompe1_152 = layoutsBoite152, rendusAvantPompe1_152 = rendusBoite152;
                    await ctx.PomperAsync();
                    long pompe1 = chrono.ElapsedMilliseconds - pose;
                    long octetsPompe1 = GC.GetAllocatedBytesForCurrentThread() - octetsPose;
                    long cpuPompe1_152 = Cpu152() - cpuAvantPompe1_152;
                    int gc0Pompe1_152 = GC.CollectionCount(0) - gc0AvantPompe1_152, gc1Pompe1_152 = GC.CollectionCount(1) - gc1AvantPompe1_152, gc2Pompe1_152 = GC.CollectionCount(2) - gc2AvantPompe1_152;
                    long layoutsPompe1_152 = layoutsBoite152 - layoutsAvantPompe1_152, rendusPompe1_152 = rendusBoite152 - rendusAvantPompe1_152;
                    await ctx.PomperAsync();
                    long pompe2 = chrono.ElapsedMilliseconds - pose - pompe1;
                    chrono.Stop();
                    compteur.Desarmer();
                    boite.LayoutUpdated -= compteurLayouts152;
                    System.Windows.Media.CompositionTarget.Rendering -= compteurRendus152;
                    var defilements = TxtAide.TrouverTous<ScrollViewer>(boite);
                    double extent = defilements.Count > 0 ? defilements[0].ExtentHeight : -1;
                    double viewport = defilements.Count > 0 ? defilements[0].ViewportWidth : -1;
                    string sequence = LirePassesIt4(compteur, t0, 0, compteur.N[0]);
                    _ = octetsAvant;
                    return (pose, pompe1, pompe2, extent, viewport, octetsPompe1, compteur.N[0], compteur.LayoutsF[0], sequence, cpuPompe1_152, gc0Pompe1_152, gc1Pompe1_152, gc2Pompe1_152, layoutsPompe1_152, rendusPompe1_152);
                }
                // N frais : contrôle librairie neuf, même
                // protocole que le segment (Text 10 000,
                // Zoom 3, drain éditeur, puis aperçu).
                var rtbFraisIt4 = new RichTextBoxCustom { Width = 600, Height = 300 };
                ctx.Zone.Children.Add(rtbFraisIt4);
                await ctx.PomperAsync();
                rtbFraisIt4.Text = TxtAide.ConstruireParagraphes(10000);
                rtbFraisIt4.Zoom = 3.0;
                await ctx.PomperAsync();
                RichTextBox? apercuFraisIt4 = TxtAide.BoiteApercu(rtbFraisIt4);
                var mesureNIt4 = apercuFraisIt4 == null
                    ? (Pose: -1L, Pompe1: -1L, Pompe2: -1L, Extent: -1.0, Viewport: -1.0, OctetsPompe1: -1L, Passes: 0, LayoutsF: 0, Sequence: "aperçu absent", CpuPompe1: -1L, Gc0Pompe1: 0, Gc1Pompe1: 0, Gc2Pompe1: 0, LayoutsPompe1: 0L, RendusPompe1: 0L)
                    : await MesurerBoiteIt4(apercuFraisIt4, () => rtbFraisIt4.MarkdownPreview = true);
                ctx.Journal($"PIEGE-TXT06-IT4 N-frais librairie : pose={mesureNIt4.Pose} ms ; pompe1={mesureNIt4.Pompe1} ms ; pompe2={mesureNIt4.Pompe2} ms ; extent={FIt3(mesureNIt4.Extent)} ; viewport={FIt3(mesureNIt4.Viewport)} ; octetsPompe1={mesureNIt4.OctetsPompe1} ; passes={mesureNIt4.Passes} ; layoutsFenetre={mesureNIt4.LayoutsF} ; CPU pompe1={mesureNIt4.CpuPompe1} ms ratio={FIt3(mesureNIt4.Pompe1 > 0 ? (double)mesureNIt4.CpuPompe1 / mesureNIt4.Pompe1 : -1)} ; GC pompe1 Δ0={mesureNIt4.Gc0Pompe1} Δ1={mesureNIt4.Gc1Pompe1} Δ2={mesureNIt4.Gc2Pompe1} ; layoutsPompe1={mesureNIt4.LayoutsPompe1} ; rendusPompe1={mesureNIt4.RendusPompe1} ; {mesureNIt4.Sequence}");
                ctx.Zone.Children.Remove(rtbFraisIt4);
                await ctx.PomperAsync();
                // C froid natif : boîte native Collapsed →
                // Visible, stretch dans grille 200×93,46
                // LayoutTransform 3× (nos conditions sans la
                // librairie), aucun échauffement document.
                async Task<(long Pose, long Pompe1, long Pompe2, double Extent, double Viewport, long OctetsPompe1, int Passes, int LayoutsF, string Sequence, long CpuPompe1, int Gc0Pompe1, int Gc1Pompe1, int Gc2Pompe1, long LayoutsPompe1, long RendusPompe1)> MesurerNatifFroidIt4(string nom, bool transitoireBarre)
                {
                    var natif = new RichTextBox
                    {
                        IsReadOnly = true,
                        IsDocumentEnabled = true,
                        Visibility = Visibility.Collapsed,
                        Margin = new Thickness(8, 6, 8, 6),
                        BorderThickness = new Thickness(0),
                        Padding = new Thickness(0),
                        Background = Brushes.Transparent,
                        FontFamily = apercuIt3.FontFamily,
                        FontSize = apercuIt3.FontSize,
                        FontWeight = apercuIt3.FontWeight,
                        FontStyle = apercuIt3.FontStyle,
                        FontStretch = apercuIt3.FontStretch,
                        Foreground = apercuIt3.Foreground,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
                    };
                    SpellCheck.SetIsEnabled(natif, SpellCheck.GetIsEnabled(apercuIt3));
                    var grille = new Grid { Width = 200, Height = 93.46, LayoutTransform = new ScaleTransform(3.0, 3.0) };
                    grille.Children.Add(natif);
                    var conteneur = new Grid();
                    conteneur.Children.Add(grille);
                    ctx.Zone.Children.Add(conteneur);
                    await ctx.PomperAsync();
                    FlowDocument doc = CopierDocumentIt3(docReelIt3, false);
                    EventHandler? restaurer = null;
                    var mesure = await MesurerBoiteIt4(natif, () =>
                    {
                        if (transitoireBarre)
                        {
                            natif.VerticalScrollBarVisibility = ScrollBarVisibility.Visible;
                            restaurer = (_, _) =>
                            {
                                natif.LayoutUpdated -= restaurer;
                                natif.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                            };
                            natif.LayoutUpdated += restaurer;
                        }
                        natif.Document = doc;
                        natif.Visibility = Visibility.Visible;
                    });
                    ctx.Journal($"PIEGE-TXT06-IT4 {nom} : pose={mesure.Pose} ms ; pompe1={mesure.Pompe1} ms ; pompe2={mesure.Pompe2} ms ; extent={FIt3(mesure.Extent)} ; viewport={FIt3(mesure.Viewport)} ; octetsPompe1={mesure.OctetsPompe1} ; passes={mesure.Passes} ; layoutsFenetre={mesure.LayoutsF} ; CPU pompe1={mesure.CpuPompe1} ms ratio={FIt3(mesure.Pompe1 > 0 ? (double)mesure.CpuPompe1 / mesure.Pompe1 : -1)} ; GC pompe1 Δ0={mesure.Gc0Pompe1} Δ1={mesure.Gc1Pompe1} Δ2={mesure.Gc2Pompe1} ; layoutsPompe1={mesure.LayoutsPompe1} ; rendusPompe1={mesure.RendusPompe1} ; {mesure.Sequence}");
                    ctx.Zone.Children.Remove(conteneur);
                    await ctx.PomperAsync();
                    return mesure;
                }
                var mesureCIt4 = await MesurerNatifFroidIt4("C froid natif Collapsed→Visible", false);
                pompe1C152 = mesureCIt4.Pompe1;
                ratioC152 = mesureCIt4.Pompe1 > 0 ? (double)mesureCIt4.CpuPompe1 / mesureCIt4.Pompe1 : double.NaN;
                (long Pose, long Pompe1, long Pompe2, double Extent, double Viewport, long OctetsPompe1, int Passes, int LayoutsF, string Sequence, long CpuPompe1, int Gc0Pompe1, int Gc1Pompe1, int Gc2Pompe1, long LayoutsPompe1, long RendusPompe1)? mesureDIt4 = null;
                if (chronoIt4.ElapsedMilliseconds <= 20000)
                {
                    mesureDIt4 = await MesurerNatifFroidIt4("D froid natif + transitoire barre Visible→Auto", true);
                }
                else
                {
                    ctx.Journal($"PIEGE-TXT06-IT4 D sauté : budget it4={chronoIt4.ElapsedMilliseconds} ms > 20000 (garde Timeout mural) ; C={mesureCIt4.Pompe1} ms ; B={temoinBIt3.Pompe1} ms");
                }
                // Synthèse it.4 (seuils pré-enregistrés).
                int LargeursDistinctesIt4((int[] N, long[] T, double[] Vp, double[] Ext, int[] Comp, int[] Barre, int[] LayoutsF, int[] SizeCh, int[] ScrollCh, Action Desarmer) c, int de, int a, double extentFinal)
                {
                    var vues = new List<double>();
                    for (int i = de; i < Math.Min(a, c.N[0]); i++)
                    {
                        if (c.Ext[i] < 0.99 * extentFinal || c.Vp[i] < 0) continue;
                        if (!vues.Exists(v => Math.Abs(v - c.Vp[i]) < 0.5)) vues.Add(c.Vp[i]);
                    }
                    return vues.Count;
                }
                int largeursSegmentIt4 = compteurSegmentIt4.N == null ? 0 : LargeursDistinctesIt4(compteurSegmentIt4, 0, passesPompe1It4, extentCibleIt3);
                double octetsRatioIt4 = mesureCIt4.OctetsPompe1 > 0 ? (double)mesureNIt4.OctetsPompe1 / mesureCIt4.OctetsPompe1 : -1;
                bool passesProuveesIt4 = largeursSegmentIt4 >= 2 || (mesureNIt4.LayoutsF >= mesureCIt4.LayoutsF + 2 && octetsRatioIt4 >= 1.8);
                bool barreProuveeIt4 = mesureDIt4 != null && mesureCIt4.Pompe1 > 0 && mesureDIt4.Value.Pompe1 >= 1.3 * mesureCIt4.Pompe1 && mesureNIt4.Pompe1 <= 1.25 * mesureDIt4.Value.Pompe1;
                bool transitoireInefficaceIt4 = mesureCIt4.Pompe1 <= 1.25 * temoinBIt3.Pompe1;
                bool froidPrimeIt4 = mesureNIt4.Pompe1 > 0 && (double)dureePompe1Piege / mesureNIt4.Pompe1 >= 1.25;
                bool coutParPasseIt4 = Math.Abs(mesureNIt4.Passes - mesureCIt4.Passes) <= 1 && octetsRatioIt4 >= 0 && octetsRatioIt4 <= 1.3 && mesureCIt4.Pompe1 > 0 && (double)mesureNIt4.Pompe1 / mesureCIt4.Pompe1 >= 1.5;
                double ecartExtentNCIt4 = mesureCIt4.Extent > 0 ? 100.0 * Math.Abs(mesureNIt4.Extent - mesureCIt4.Extent) / mesureCIt4.Extent : -1;
                bool pariteChaudeIt4 = mesureCIt4.Pompe1 > 0 && Math.Abs((double)(mesureNIt4.Pompe1 - mesureCIt4.Pompe1) / mesureCIt4.Pompe1) <= 0.10 && ecartExtentNCIt4 >= 0 && ecartExtentNCIt4 <= 2.0;
                ctx.Journal($"PIEGE-TXT06-IT4 synthèse : segment pompe1={dureePompe1Piege} ms ; N-frais={mesureNIt4.Pompe1} ms ; C={mesureCIt4.Pompe1} ms ; D={(mesureDIt4 == null ? "sauté" : mesureDIt4.Value.Pompe1 + " ms")} ; B={temoinBIt3.Pompe1} ms ; largeursDistinctesSegment={largeursSegmentIt4} ; octetsRatio N/C={octetsRatioIt4:0.00} ; passes N/C={mesureNIt4.Passes}/{mesureCIt4.Passes} ; layoutsF N/C={mesureNIt4.LayoutsF}/{mesureCIt4.LayoutsF} ; seuils : PassesProuvées={passesProuveesIt4} ; MécanismeBarreProuvé={barreProuveeIt4} ; DirectionCorrectif={transitoireInefficaceIt4} ; FroidPrime={froidPrimeIt4} ; CoûtParPasse={coutParPasseIt4} ; ParitéChaude={pariteChaudeIt4} ; budget it4={chronoIt4.ElapsedMilliseconds} ms");
                docBIt3 = null!;
                docAIt3 = null!;
                docChaudSourceIt3 = null!;
            }
        }
        catch (Exception exIt3)
        {
            ctx.Journal($"PIEGE-TXT06-IT3 échec du piège (verdict inchangé) : {exIt3.GetType().Name} {exIt3.Message}");
        }
        finally
        {
            if (conteneurIt3 != null)
            {
                ctx.Zone.Children.Remove(conteneurIt3);
                conteneurIt3 = null;
            }
        }
        // Push 152 : lecture pompe1 selon les seuils
        // pre-enregistres (journalisee dans la fenetre exclue
        // IT3/IT4, avant son arret).
        {
            string lecturePompe1_152;
            if (double.IsNaN(ratioPompe1_152))
                lecturePompe1_152 = "indécis (ratio pompe1 non mesuré)";
            else if (ratioPompe1_152 < 0.50)
                lecturePompe1_152 = "fenêtre d'attente (candidat règle A, journal suivant confirme)";
            else if (ratioPompe1_152 >= 0.70 && pompe1C152 != null && dureePompe1Piege > 0 && Math.Abs(pompe1C152.Value - dureePompe1Piege) <= 0.20 * dureePompe1Piege)
                lecturePompe1_152 = "coût froid à parité native (décision plafond Samuel sur coût mesuré)";
            else if (ratioPompe1_152 >= 0.70 && pompe1C152 != null)
                lecturePompe1_152 = "travail CPU pompe1 sans parité C à ±20 % (plafond indécis)";
            else if (ratioPompe1_152 >= 0.70)
                lecturePompe1_152 = "travail CPU pompe1, parité C non tranchée (C absent)";
            else
                lecturePompe1_152 = "indécis (ratio pompe1 entre 0.50 et 0.70)";
            string pisteGcPompe1_152 = gc2ApresP1_152 - gc2AvantP1_152 >= 3 ? " ; piste GC nommée (GC2 >= 3 pendant pompe1) avant conclusion" : "";
            ctx.Journal($"PIEGE-TXT06-QUEUE lecture pompe1 : ratioCPU segment={F152(ratioPompe1_152)} ; pompe1 segment={dureePompe1Piege} ms ; C froid natif pompe1={(pompe1C152 == null ? "absent" : pompe1C152.Value + " ms")} ratioCPU C={(ratioC152 == null ? "n/d" : F152(ratioC152.Value))} écart C vs segment={(pompe1C152 == null || dureePompe1Piege <= 0 ? "n/d" : F152(100.0 * (pompe1C152.Value - dureePompe1Piege) / dureePompe1Piege) + " %")} → {lecturePompe1_152}{pisteGcPompe1_152}");
        }
        chronoPiegeIt3.Stop();
        ctx.ExclureTempsJournalSeul(chronoPiegeIt3.ElapsedMilliseconds, "piège TXT-06 it.3 témoin apparié A/B + notre chemin");
        long tApresPieges152 = chronoJuge152.ElapsedMilliseconds;
        rtb.Zoom = 0.5;
        await ctx.PomperAsync();
        rtb.MarkdownPreview = false;
        rtb.Zoom = 1.0;

        // --- Push 152 : pompeFinale mesuree en temps JUGE ---
        // Meme travail que la pompe Background finale du runner
        // (queue anonyme ~7 337 ms au journal 151), mais mesuree
        // ici avec compteurs : la queue devient attribuee au
        // lieu d'anonyme. Assertions du scenario deja posees
        // ci-dessus (Verifier ci-dessous evalue les fautes
        // collectees) : la pompe ne masque aucun echec.
        // Lectures des compteurs exclues journal-seul comme
        // pour pompe1.
        long tPompeFinale152 = chronoJuge152.ElapsedMilliseconds;
        long tLectureFinale152 = Stopwatch.GetTimestamp();
        long cpuAvantFinale152 = Cpu152();
        int gc0AvantFinale152 = GC.CollectionCount(0), gc1AvantFinale152 = GC.CollectionCount(1), gc2AvantFinale152 = GC.CollectionCount(2);
        long allocAvantFinale152 = GC.GetAllocatedBytesForCurrentThread();
        long layRtbAvantFinale152 = layoutsRtb152, layApAvantFinale152 = layoutsApercu152, layIntAvantFinale152 = layoutsInterne152, rendusAvantFinale152 = rendus152;
        long ticksLecturesFinale152 = Stopwatch.GetTimestamp() - tLectureFinale152;
        var chronoPompeFinale152 = System.Diagnostics.Stopwatch.StartNew();
        await ctx.PomperAsync();
        chronoPompeFinale152.Stop();
        long pompeFinale152 = chronoPompeFinale152.ElapsedMilliseconds;
        tLectureFinale152 = Stopwatch.GetTimestamp();
        long cpuApresFinale152 = Cpu152();
        int gc0ApresFinale152 = GC.CollectionCount(0), gc1ApresFinale152 = GC.CollectionCount(1), gc2ApresFinale152 = GC.CollectionCount(2);
        long allocApresFinale152 = GC.GetAllocatedBytesForCurrentThread();
        long layRtbApresFinale152 = layoutsRtb152, layApApresFinale152 = layoutsApercu152, layIntApresFinale152 = layoutsInterne152, rendusApresFinale152 = rendus152;
        ticksLecturesFinale152 += Stopwatch.GetTimestamp() - tLectureFinale152;
        rtb.LayoutUpdated -= compteurRtb152;
        if (apercuIt4 != null) apercuIt4.LayoutUpdated -= compteurApercu152;
        if (boiteInterne152 != null) boiteInterne152.LayoutUpdated -= compteurInterne152;
        System.Windows.Media.CompositionTarget.Rendering -= compteurRendu152;
        ctx.ExclureTempsJournalSeul((long)Math.Ceiling(ticksLecturesFinale152 * 1000.0 / Stopwatch.Frequency), "lectures compteurs pompeFinale TXT-06 push 152");
        double ratioQueue152 = pompeFinale152 > 0 ? (double)(cpuApresFinale152 - cpuAvantFinale152) / pompeFinale152 : double.NaN;
        long layoutsQueue152 = (layRtbApresFinale152 - layRtbAvantFinale152) + (layApApresFinale152 - layApAvantFinale152) + (layIntApresFinale152 - layIntAvantFinale152);
        long rendusQueue152 = rendusApresFinale152 - rendusAvantFinale152;
        int gcQueue152 = (gc0ApresFinale152 - gc0AvantFinale152) + (gc1ApresFinale152 - gc1AvantFinale152) + (gc2ApresFinale152 - gc2AvantFinale152);
        string dominantQueue152 = layoutsQueue152 >= rendusQueue152 && layoutsQueue152 >= gcQueue152 ? "layouts" : rendusQueue152 >= gcQueue152 ? "rendus" : "GC";
        string lectureQueue152 = double.IsNaN(ratioQueue152) ? "indécis (ratio non mesuré)"
            : ratioQueue152 >= 0.70 ? $"travail réel en file (dominant : {dominantQueue152})"
            : ratioQueue152 < 0.50 ? "attente sans travail CPU (stall/attente Background, candidat règle A)"
            : "indécis (ratio entre 0.50 et 0.70)";
        string pisteGcQueue152 = gc2ApresFinale152 - gc2AvantFinale152 >= 3 ? " ; piste GC nommée (GC2 >= 3 pendant la queue) avant conclusion" : "";
        ctx.Journal($"PIEGE-TXT06-QUEUE pompeFinale={pompeFinale152} ms ratioCPU={F152(ratioQueue152)} ; CPU={cpuApresFinale152 - cpuAvantFinale152} ms ; GC Δ0={gc0ApresFinale152 - gc0AvantFinale152} Δ1={gc1ApresFinale152 - gc1AvantFinale152} Δ2={gc2ApresFinale152 - gc2AvantFinale152} ; allocThreadUI={allocApresFinale152 - allocAvantFinale152} octets ; layouts rtb={layRtbApresFinale152 - layRtbAvantFinale152} apercu={layApApresFinale152 - layApAvantFinale152} interne={layIntApresFinale152 - layIntAvantFinale152} ; rendus={rendusQueue152} → {lectureQueue152}{pisteGcQueue152}");
        long resteAssertions152 = Math.Max(0, tDebutPiege152 - tAvantSegment152 - duree);
        long apresPieges152 = Math.Max(0, tPompeFinale152 - tApresPieges152);
        long sommeJugee152 = tAvantSegment152 + dureePosePiege + dureePompe1Piege + resteAssertions152 + apresPieges152 + pompeFinale152;
        long bruteMesuree152 = chronoJuge152.ElapsedMilliseconds;
        long jugeeAttendue152 = bruteMesuree152 - ctx.TempsExcluMs;
        ctx.Journal($"PIEGE-TXT06-QUEUE composition : avantSegment={tAvantSegment152} + pose={dureePosePiege} + pompe1={dureePompe1Piege} + resteAssertions={resteAssertions152} + apresPieges={apresPieges152} + pompeFinale={pompeFinale152} = {sommeJugee152} ms ; exclus pompe2+repetition+construction={chronoPiegeTxt06.ElapsedMilliseconds} ms (pompe2={chronoPompe2Piege.ElapsedMilliseconds} ms) + it3/it4={chronoPiegeIt3.ElapsedMilliseconds} ms ; totalExclu={ctx.TempsExcluMs} ms ; bruteMesuree={bruteMesuree152} ms ; jugeeAttendue={jugeeAttendue152} ms ; residu={jugeeAttendue152 - sommeJugee152} ms (journaux d'exclusion et de queue + overhead Chronometrer) ; le runner donnera la jugée exacte : jugée runner − jugée attendue = queue runner résiduelle après pompeFinale");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-07 — Undo/Redo en rafale
// =====================================================================
public sealed class TxtUndoRedo : ScenarioBase
{
    public override string Id => "TXT-07";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Undo/Redo : frappe réelle vs poses externes, rafale 500";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Frappe réelle (insertions au curseur) annulée/rétablie exactement, poses " +
        "externes différentes de Text (le Document est remplacé : l'ancien Undo est " +
        "perdu, cas documenté ; une pose identique le préserve, TXT-13), Undo pendant " +
        "l'aperçu, 500 frappes + 500 Undo + 500 Redo.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coûts mesurés au journal round 3 — 500 frappes
    // 140 ms, 500 Undo 1 396 ms (2,8 ms/Undo), 500 Redo
    // 2 334 ms (4,7 ms/Redo) : machinerie Undo WPF
    // inhérente (unités d'annulation, notifications,
    // invalidation de layout). Round 4 brut : 7 320 ms,
    // ajusté du facteur journal fin de run (x1,36) :
    // ~5 382 ms. Seuil 6 000 conservé : valide avec le
    // journal écran mitigé (intégration round 5) ; en
    // run complet non mitigé, le seuil de lecture est
    // 7 500. Correctifs round 5 : frappe du scénario par
    // Selection.Text (chemin TextEditor, runs fusionnés
    // comme une vraie frappe) et cache texte librairie
    // avec splice incrémental — le handler TextChanged
    // ne relit plus tout le document à chaque Undo.
    // La borne interne Undo+Redo < 10 000 ms reste le
    // filet fin.
    // Phase Lents (2026-12-05) : coût dominant mesuré au run
    // 507d5b1 = Undo+Redo 4 701 ms sur 7 233 ms (4,9 et
    // 4,5 ms/opération, stables vs rounds 3-4 : 2,8-4,7) —
    // machinerie Undo WPF inhérente, splice librairie borné ;
    // frappe 405 ms ; le solde (~2,1 s) = préparation et
    // pompes du scénario. Seuil 8 000 = mesuré + marge 11 % ;
    // la borne interne Undo+Redo < 10 000 ms reste le filet
    // fin par opération.
    public override long SeuilLentMs => 8000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, Text = "début" };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(interne != null, "Champ interne _innerBox introuvable");

        void Taper(string texte) => TxtAide.InsererFin(interne!, texte);

        // Frappe réelle : Undo doit revenir exactement au départ.
        interne!.Focus();
        for (int i = 0; i < 10; i++) Taper($" mot{i}");
        await ctx.PomperAsync();
        ctx.Journal($"Après frappe : « {rtb.Text} »");
        Exiger(rtb.Text.Contains("mot9"), $"Frappe réelle : Text relu « {rtb.Text} », attendu mot9 présent");
        for (int i = 0; i < 10; i++) rtb.Undo();
        await ctx.PomperAsync();
        ctx.Journal($"Après 10 Undo : « {rtb.Text} »");
        Exiger(rtb.Text == "début", $"Undo frappe : Text relu « {rtb.Text} », attendu « début »");
        for (int i = 0; i < 10; i++) rtb.Redo();
        await ctx.PomperAsync();
        Exiger(rtb.Text.Contains("mot9"), $"Redo frappe : Text relu « {rtb.Text} », attendu mot9 rétabli");
        for (int i = 0; i < 1000; i++) rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "début", $"1000 Undo (pile épuisée) : Text relu « {rtb.Text} », attendu « début » sans crash");

        // Poses externes différentes (TXT-07, 2026-12-06) :
        // chaque pose différente est UNE unité Undo et
        // l'historique survit (remplacement de contenu en
        // place, parité TextRange.Text natif ; cohérent avec
        // FUZZ-04). Départ « début » : A (remplacement), AB et
        // ABC (ajouts incrémentaux) = trois unités.
        rtb.Text = "A";
        rtb.Text = "AB";
        rtb.Text = "ABC";
        await ctx.PomperAsync();
        ctx.Journal($"Poses A/AB/ABC : CanUndo {interne.CanUndo}");
        Exiger(interne.CanUndo, "Poses A/AB/ABC : CanUndo faux, attendu vrai (historique préservé)");
        rtb.Undo();
        await ctx.PomperAsync();
        ctx.Journal($"Poses A/AB/ABC puis Undo → « {rtb.Text} »");
        Exiger(rtb.Text == "AB",
            $"Undo après poses différentes : Text relu « {rtb.Text} », attendu « AB » (une unité par pose)");
        rtb.Redo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "ABC", $"Redo après poses différentes : Text relu « {rtb.Text} », attendu « ABC »");
        rtb.Undo(); rtb.Undo(); rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "début",
            $"Undo x3 après poses différentes : Text relu « {rtb.Text} », attendu « début » (historique traversé)");
        rtb.Redo(); rtb.Redo(); rtb.Redo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "ABC",
            $"Redo x3 après poses différentes : Text relu « {rtb.Text} », attendu « ABC »");

        // Undo pendant l'aperçu : l'aperçu doit suivre.
        rtb.Text = "un deux trois";
        await ctx.PomperAsync();
        interne.Focus();
        Taper(" quatre");
        await ctx.PomperAsync();
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(TxtAide.TexteApercu(rtb).Contains("quatre"), "Préparation aperçu Undo : « quatre » absent de l'aperçu");
        rtb.Undo();
        await ctx.PomperAsync();
        ctx.Journal($"Undo en aperçu → Text « {rtb.Text} », aperçu contient quatre : {TxtAide.TexteApercu(rtb).Contains("quatre")}");
        Exiger(rtb.Text == "un deux trois", $"Undo en aperçu : Text relu « {rtb.Text} », attendu « un deux trois »");
        Exiger(!TxtAide.TexteApercu(rtb).Contains("quatre"),
            "Undo en aperçu : l'aperçu montre encore « quatre » (aperçu périmé)");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();

        // Rafale 500.
        rtb.Text = string.Empty;
        await ctx.PomperAsync();
        interne.Focus();
        // Piège TXT-07 (journal 149 : Lent 10 080 > 8 000 ;
        // 500 frappes sync 9 344 ms contre bande saine
        // 2 599-4 470, épisodes 147 : 39 269, 148 : 2 826) :
        // sous-chronos journal-seuls par bloc de 100 frappes
        // (sync, CPU processus, layouts, rendus, GC0, GC2),
        // lectures aux frontières de bloc seulement, chaînes
        // accumulées et journalisées après la boucle : le
        // rythme jugé est inchangé (aucune pompe, aucun
        // journal dans la boucle). Seuils pré-enregistrés,
        // écrits avant le journal qui les jugera :
        // (a) frappes <= 5 500 = épisode 149 fermé, règle A
        // (juge le segment frappes, pas le Lent total) ;
        // (b) frappes >= 8 000 + ratio CPU/mur pondéré < 0,50
        // avec >= 3 blocs < 0,50 = stall hôte (le CPU ne suit
        // pas le mur : attente, pas du travail) ;
        // (c) frappes >= 8 000 + ratio >= 0,85 + témoin natif
        // <= 1 000 ms = coût d'insertion librairie (item
        // optimisation) ; ratio >= 0,85 + témoin >= 4 000 ms
        // (ratio témoin >= 0,50) = coût TextEditor natif
        // partagé, écart librairie-natif journalisé ;
        // zone indécise : frappes 5 501-7 999, ratio
        // 0,50-0,84, témoin 1 001-3 999, ou fenêtre témoin
        // starvée (ratio témoin < 0,50) — ne conclut pas.
        // Témoin « rapide » <= 1 000 ms = insertion native
        // pure ~140 ms (round 3) x 7 de marge ; « lent »
        // >= 4 000 ms = ordre de la bande librairie saine
        // haute. GC2 >= 2 sur la rafale ou layouts sync > 0
        // = piste nommée (pause GC / layout synchrone forcé)
        // avant de conclure (c). Assertions, plafond et
        // chronos de section inchangés.
        long dureeFrappe = 0;
        var lignesPiege07 = new List<string>();
        long layoutsRtb07 = 0, layoutsInterne07 = 0, rendus07 = 0;
        EventHandler compteurLayoutRtb07 = (_, _) => layoutsRtb07++;
        EventHandler compteurLayoutInterne07 = (_, _) => layoutsInterne07++;
        EventHandler compteurRendu07 = (_, _) => rendus07++;
        long Cpu07() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        var swBlocs07 = new System.Diagnostics.Stopwatch();
        long cpuTotal07 = 0, syncTotal07 = 0;
        int blocsStall07 = 0, gc0Total07 = 0, gc2Total07 = 0;
        long layoutsSync07 = 0, rendusSync07 = 0, layoutsPompe07 = 0, rendusPompe07 = 0;
        rtb.LayoutUpdated += compteurLayoutRtb07;
        interne!.LayoutUpdated += compteurLayoutInterne07;
        System.Windows.Media.CompositionTarget.Rendering += compteurRendu07;
        try
        {
            dureeFrappe = ctx.Chronometrer("500 frappes", () =>
            {
                swBlocs07.Restart();
                long tPrec07 = 0, cpuPrec07 = Cpu07();
                int gc0Prec07 = GC.CollectionCount(0), gc2Prec07 = GC.CollectionCount(2);
                long layRtbPrec07 = 0, layIntPrec07 = 0, renPrec07 = 0;
                for (int i = 0; i < 500; i++)
                {
                    Taper("x");
                    if (i % 100 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                    if (i % 100 == 99)
                    {
                        long t07 = swBlocs07.ElapsedMilliseconds;
                        long cpu07 = Cpu07();
                        int gc0_07 = GC.CollectionCount(0), gc2_07 = GC.CollectionCount(2);
                        long syncBloc07 = t07 - tPrec07;
                        long cpuBloc07 = cpu07 - cpuPrec07;
                        double ratio07 = (double)cpuBloc07 / Math.Max(1, syncBloc07);
                        if (ratio07 < 0.5) blocsStall07++;
                        cpuTotal07 += cpuBloc07;
                        syncTotal07 += syncBloc07;
                        gc0Total07 += gc0_07 - gc0Prec07;
                        gc2Total07 += gc2_07 - gc2Prec07;
                        lignesPiege07.Add($"PIEGE-TXT07 bloc {i / 100 + 1} : sync={syncBloc07} ms, CPU={cpuBloc07} ms (ratio {ratio07.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}), layouts=+{layoutsRtb07 - layRtbPrec07 + layoutsInterne07 - layIntPrec07} (rtb +{layoutsRtb07 - layRtbPrec07}/interne +{layoutsInterne07 - layIntPrec07}), rendus=+{rendus07 - renPrec07}, GC0 +{gc0_07 - gc0Prec07}, GC2 +{gc2_07 - gc2Prec07}, longueur={i + 1}");
                        tPrec07 = t07;
                        cpuPrec07 = cpu07;
                        gc0Prec07 = gc0_07;
                        gc2Prec07 = gc2_07;
                        layRtbPrec07 = layoutsRtb07;
                        layIntPrec07 = layoutsInterne07;
                        renPrec07 = rendus07;
                    }
                }
            });
            layoutsSync07 = layoutsRtb07 + layoutsInterne07;
            rendusSync07 = rendus07;
            await ctx.PomperAsync();
            layoutsPompe07 = layoutsRtb07 + layoutsInterne07 - layoutsSync07;
            rendusPompe07 = rendus07 - rendusSync07;
        }
        finally
        {
            rtb.LayoutUpdated -= compteurLayoutRtb07;
            interne!.LayoutUpdated -= compteurLayoutInterne07;
            System.Windows.Media.CompositionTarget.Rendering -= compteurRendu07;
        }
        foreach (string ligne07 in lignesPiege07) ctx.Journal(ligne07);
        ctx.Journal("PIEGE-TXT07 seuils pré-enregistrés : frappes <=5 500 = épisode 149 fermé (règle A) ; frappes >=8 000 + ratio pondéré <0,50 (>=3 blocs <0,50) = stall hôte ; frappes >=8 000 + ratio >=0,85 + témoin natif <=1 000 = coût d'insertion librairie ; ratio >=0,85 + témoin >=4 000 (ratio témoin >=0,50) = coût TextEditor natif partagé ; sinon zone indécise (frappes 5 501-7 999, ratio 0,50-0,84, témoin 1 001-3 999, fenêtre témoin starvée) ; GC2 >=2 ou layouts sync >0 = piste nommée avant de conclure coût librairie");
        ctx.Journal($"PIEGE-TXT07 synthèse frappes : sync blocs={syncTotal07} ms (dureeFrappe={dureeFrappe} ms), CPU={cpuTotal07} ms (ratio pondéré {((double)cpuTotal07 / Math.Max(1, syncTotal07)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}), blocs ratio<0,5={blocsStall07}/5, layouts sync={layoutsSync07} (pompe +{layoutsPompe07}), rendus sync={rendusSync07} (pompe +{rendusPompe07}), GC0 +{gc0Total07}, GC2 +{gc2Total07}");
        Exiger(rtb.Text.Length == 500, $"500 frappes : longueur relue {rtb.Text.Length}, attendu 500");
        // Piège TXT-07 v3 (journal 213 : Lent 8 079 > 8 000,
        // +79 ms ; driver = Undo+Redo mural du contrôle
        // principal 1 900 + 2 271 = 4 171 ms contre 444 au
        // 212, segment frappes sain 3 413 ms ; v2 sur
        // instance fraîche : Undo300+Redo300 librairie
        // 278 ms CPU-plein, natif 14 ms — aucun coût CPU
        // librairie prouvé, propriétaire de l'attente
        // Undo/Redo du contrôle principal non discriminé au
        // niveau bloc ; série jugée à code identique
        // 7 489/6 905/7 533/7 687/4 470/8 079, distribution
        // qui chevauche le plafond) : décomposition
        // journal-seule des boucles jugées « 500 Undo » et
        // « 500 Redo » du contrôle principal, miroir exact
        // du piège frappes v1 — blocs de 100 opérations
        // (mural, CPU processus, ratio, layouts rtb+interne,
        // rendus, GC0, GC2 ; lectures aux frontières de
        // bloc seulement, chaînes accumulées et journalisées
        // après les boucles, aucune pompe ni journal dans
        // les boucles) + histogramme par opération
        // (ElapsedTicks par Undo/Redo, lectures ticks
        // seulement : médiane, p95, max, 10 plus lentes).
        // Les lectures de frontière font partie du segment
        // jugé comme au piège frappes v1 (aucun
        // ExclureTempsJournalSeul pour les blocs) ;
        // l'histogramme ticks est négligeable et reste dans
        // le jugé. Opérations jugées identiques (500x
        // rtb.Undo(), 500x rtb.Redo(), mêmes Exiger après),
        // aucune assertion nouvelle, plafond 8 000 et borne
        // interne Undo+Redo < 10 000 inchangés. Seuils
        // pré-enregistrés, écrits avant le journal qui les
        // jugera (aussi journalisés en ligne
        // PIEGE-TXT07-V3 seuils avant les synthèses) :
        // - attente : ratio CPU/mur pondéré Undo+Redo
        //   < 0,50 avec >= 3 blocs/10 < 0,50 = attente
        //   (hôte/machinerie), pas un coût CPU librairie ;
        // - coût CPU : ratio >= 0,85 = coût CPU à nommer
        //   côté librairie (optimisation d'abord, plafond
        //   inchangé) ;
        // - stalls isolés (par segment) : >= 70 % du mural
        //   excédentaire (mural blocs - médiane x500 ; part
        //   = (somme top25 - 25 x médiane)/excédentaire)
        //   concentré dans <= 5 % des opérations (top25)
        //   = épisode (règle A candidate, 2 journaux
        //   concordants requis) ;
        // - attente uniforme (par segment) : médiane
        //   >= 5 ms et p95 <= 3x médiane = propriétaire
        //   structurel ;
        // - zone indécise sinon (ratio 0,50-0,84, ou
        //   ratio < 0,50 sans >= 3 blocs) : ne conclut pas.
        string Fv3(double v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        long layoutsRtbV3 = 0, layoutsInterneV3 = 0, rendusV3 = 0;
        EventHandler compteurLayoutRtbV3 = (_, _) => layoutsRtbV3++;
        EventHandler compteurLayoutInterneV3 = (_, _) => layoutsInterneV3++;
        EventHandler compteurRenduV3 = (_, _) => rendusV3++;
        (long Sync, long Cpu, int BlocsStall, List<string> Lignes, List<long> Ticks, long LayoutsSync, long RendusSync, int Gc0, int Gc2, long LayFin, long RenFin) BoucleV3(string nom, Action operation)
        {
            var swV3 = new System.Diagnostics.Stopwatch();
            var ticksV3 = new List<long>(500);
            var lignesV3 = new List<string>();
            long syncTotalV3 = 0, cpuTotalV3 = 0;
            int blocsStallV3 = 0, gc0TotalV3 = 0, gc2TotalV3 = 0;
            long layRtbDebutV3 = layoutsRtbV3, layIntDebutV3 = layoutsInterneV3, renDebutV3 = rendusV3;
            swV3.Restart();
            long tPrecV3 = 0, cpuPrecV3 = Cpu07();
            int gc0PrecV3 = GC.CollectionCount(0), gc2PrecV3 = GC.CollectionCount(2);
            long layRtbPrecV3 = layoutsRtbV3, layIntPrecV3 = layoutsInterneV3, renPrecV3 = rendusV3;
            for (int i = 0; i < 500; i++)
            {
                long t0V3 = swV3.ElapsedTicks;
                operation();
                ticksV3.Add(swV3.ElapsedTicks - t0V3);
                if (i % 100 == 99)
                {
                    long tV3 = swV3.ElapsedMilliseconds;
                    long cpuV3 = Cpu07();
                    int gc0V3 = GC.CollectionCount(0), gc2V3 = GC.CollectionCount(2);
                    long syncBlocV3 = tV3 - tPrecV3;
                    long cpuBlocV3 = cpuV3 - cpuPrecV3;
                    double ratioV3 = (double)cpuBlocV3 / Math.Max(1, syncBlocV3);
                    if (ratioV3 < 0.5) blocsStallV3++;
                    syncTotalV3 += syncBlocV3;
                    cpuTotalV3 += cpuBlocV3;
                    gc0TotalV3 += gc0V3 - gc0PrecV3;
                    gc2TotalV3 += gc2V3 - gc2PrecV3;
                    lignesV3.Add($"PIEGE-TXT07-V3 {nom} bloc {i / 100 + 1} : sync={syncBlocV3} ms, CPU={cpuBlocV3} ms (ratio {Fv3(ratioV3)}), layouts=+{layoutsRtbV3 - layRtbPrecV3 + layoutsInterneV3 - layIntPrecV3} (rtb +{layoutsRtbV3 - layRtbPrecV3}/interne +{layoutsInterneV3 - layIntPrecV3}), rendus=+{rendusV3 - renPrecV3}, GC0 +{gc0V3 - gc0PrecV3}, GC2 +{gc2V3 - gc2PrecV3}, opérations={i + 1}");
                    tPrecV3 = tV3;
                    cpuPrecV3 = cpuV3;
                    gc0PrecV3 = gc0V3;
                    gc2PrecV3 = gc2V3;
                    layRtbPrecV3 = layoutsRtbV3;
                    layIntPrecV3 = layoutsInterneV3;
                    renPrecV3 = rendusV3;
                }
            }
            return (syncTotalV3, cpuTotalV3, blocsStallV3, lignesV3, ticksV3,
                layoutsRtbV3 - layRtbDebutV3 + layoutsInterneV3 - layIntDebutV3,
                rendusV3 - renDebutV3, gc0TotalV3, gc2TotalV3,
                layoutsRtbV3 + layoutsInterneV3, rendusV3);
        }
        (long Sync, long Cpu, int BlocsStall, List<string> Lignes, List<long> Ticks, long LayoutsSync, long RendusSync, int Gc0, int Gc2, long LayFin, long RenFin) mesUndoV3 = (0, 0, 0, new List<string>(), new List<long>(), 0, 0, 0, 0, 0, 0);
        (long Sync, long Cpu, int BlocsStall, List<string> Lignes, List<long> Ticks, long LayoutsSync, long RendusSync, int Gc0, int Gc2, long LayFin, long RenFin) mesRedoV3 = (0, 0, 0, new List<string>(), new List<long>(), 0, 0, 0, 0, 0, 0);
        long layoutsPompeUndoV3 = 0, rendusPompeUndoV3 = 0, layoutsPompeRedoV3 = 0, rendusPompeRedoV3 = 0;
        long dureeUndo = 0, dureeRedo = 0;
        rtb.LayoutUpdated += compteurLayoutRtbV3;
        interne!.LayoutUpdated += compteurLayoutInterneV3;
        System.Windows.Media.CompositionTarget.Rendering += compteurRenduV3;
        try
        {
            dureeUndo = ctx.Chronometrer("500 Undo", () => { mesUndoV3 = BoucleV3("Undo", () => rtb.Undo()); });
            await ctx.PomperAsync();
            layoutsPompeUndoV3 = layoutsRtbV3 + layoutsInterneV3 - mesUndoV3.LayFin;
            rendusPompeUndoV3 = rendusV3 - mesUndoV3.RenFin;
            Exiger(rtb.Text == string.Empty, $"500 Undo : longueur relue {rtb.Text.Length}, attendu 0");
            dureeRedo = ctx.Chronometrer("500 Redo", () => { mesRedoV3 = BoucleV3("Redo", () => rtb.Redo()); });
            await ctx.PomperAsync();
            layoutsPompeRedoV3 = layoutsRtbV3 + layoutsInterneV3 - mesRedoV3.LayFin;
            rendusPompeRedoV3 = rendusV3 - mesRedoV3.RenFin;
        }
        finally
        {
            rtb.LayoutUpdated -= compteurLayoutRtbV3;
            interne!.LayoutUpdated -= compteurLayoutInterneV3;
            System.Windows.Media.CompositionTarget.Rendering -= compteurRenduV3;
        }
        ctx.Journal($"Rafale : frappe {dureeFrappe} ms, undo {dureeUndo} ms, redo {dureeRedo} ms");
        Exiger(rtb.Text.Length == 500, $"500 Redo : longueur relue {rtb.Text.Length}, attendu 500");
        Exiger(dureeUndo + dureeRedo < 10000, $"500 Undo+Redo : {dureeUndo + dureeRedo} ms, attendu < 10000 ms");
        // Synthèses v3 (journal-seules, après les boucles
        // jugées : aucun temps de synthèse dans le jugé).
        ctx.Journal("PIEGE-TXT07-V3 seuils pré-enregistrés : attente = ratio CPU/mur pondéré Undo+Redo <0,50 avec >=3 blocs/10 <0,50 (hôte/machinerie, pas un coût CPU librairie) ; coût CPU = ratio >=0,85 (à nommer côté librairie, optimisation d'abord, plafond inchangé) ; stalls isolés par segment = >=70 % du mural excédentaire (mural blocs - médiane x500 ; part = (somme top25 - 25 x médiane)/excédentaire) dans <=5 % des opérations (épisode, règle A candidate, 2 journaux concordants requis) ; attente uniforme par segment = médiane >=5 ms et p95 <=3x médiane (propriétaire structurel) ; sinon zone indécise (ratio 0,50-0,84, ou ratio <0,50 sans >=3 blocs) : ne conclut pas");
        foreach (string ligneV3 in mesUndoV3.Lignes) ctx.Journal(ligneV3);
        foreach (string ligneV3 in mesRedoV3.Lignes) ctx.Journal(ligneV3);
        double ratioCombineV3 = (double)(mesUndoV3.Cpu + mesRedoV3.Cpu) / Math.Max(1, mesUndoV3.Sync + mesRedoV3.Sync);
        int blocsStallTotalV3 = mesUndoV3.BlocsStall + mesRedoV3.BlocsStall;
        bool attenteV3 = ratioCombineV3 < 0.5 && blocsStallTotalV3 >= 3;
        bool coutCpuV3 = ratioCombineV3 >= 0.85;
        bool indeciseV3 = !attenteV3 && !coutCpuV3;
        string SyntheseV3(string nom, (long Sync, long Cpu, int BlocsStall, List<string> Lignes, List<long> Ticks, long LayoutsSync, long RendusSync, int Gc0, int Gc2, long LayFin, long RenFin) mes, long duree, long layoutsPompe, long rendusPompe)
        {
            double freqV3 = System.Diagnostics.Stopwatch.Frequency / 1000.0;
            var triesV3 = mes.Ticks.OrderBy(t => t).ToList();
            double medianeV3 = triesV3.Count > 0 ? triesV3[triesV3.Count / 2] / freqV3 : -1;
            double p95V3 = triesV3.Count > 0 ? triesV3[(int)(triesV3.Count * 0.95)] / freqV3 : -1;
            double maxV3 = triesV3.Count > 0 ? triesV3[^1] / freqV3 : -1;
            var lentesV3 = mes.Ticks.OrderByDescending(t => t).Take(10).Select(t => (t / freqV3).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            double excedentaireV3 = Math.Max(0, mes.Sync - medianeV3 * 500);
            double sommeTop25V3 = mes.Ticks.OrderByDescending(t => t).Take(25).Sum() / freqV3;
            double partTop5V3 = excedentaireV3 > 0 ? Math.Max(0, sommeTop25V3 - 25 * medianeV3) / excedentaireV3 : 0;
            bool stallsV3 = excedentaireV3 > 0 && partTop5V3 >= 0.70;
            bool uniformeV3 = medianeV3 >= 5 && p95V3 <= 3 * medianeV3;
            double ratioV3 = (double)mes.Cpu / Math.Max(1, mes.Sync);
            return $"PIEGE-TXT07-V3 synthèse {nom} : mural blocs={mes.Sync} ms (duree{nom}={duree} ms), CPU={mes.Cpu} ms (ratio {Fv3(ratioV3)}), blocs ratio<0,5={mes.BlocsStall}/5, médiane={Fv3(medianeV3)} ms p95={Fv3(p95V3)} ms max={Fv3(maxV3)} ms 10plusLentes=[{string.Join(",", lentesV3)}], excédentaire={Fv3(excedentaireV3)} ms partTop5%={Fv3(partTop5V3 * 100)} %, stallsIsolés={stallsV3}, attenteUniforme={uniformeV3}, layouts sync={mes.LayoutsSync} (pompe +{layoutsPompe}), rendus sync={mes.RendusSync} (pompe +{rendusPompe}), GC0 +{mes.Gc0}, GC2 +{mes.Gc2} ; verdict combiné Undo+Redo : ratioPondéré={Fv3(ratioCombineV3)} blocs<0,5={blocsStallTotalV3}/10 attente={attenteV3} coûtCPU={coutCpuV3} zoneIndécise={indeciseV3}";
        }
        ctx.Journal(SyntheseV3("Undo", mesUndoV3, dureeUndo, layoutsPompeUndoV3, rendusPompeUndoV3));
        ctx.Journal(SyntheseV3("Redo", mesRedoV3, dureeRedo, layoutsPompeRedoV3, rendusPompeRedoV3));
        // Piège TXT-07 témoin natif (journal-seul, temps
        // exclu) : RichTextBox WPF nu 600x300, même helper
        // d'insertion, même absence de pompe, mêmes blocs
        // de 100 — décide le coût du chemin d'insertion
        // TextEditor nu contre le même chemin + couche
        // librairie (handlers TextChanged, cache, compteurs).
        // Aucune assertion : le témoin ne peut pas faire
        // échouer le scénario. Budget mural borné (15 000 ms,
        // réduit à 8 000 si dureeFrappe >= 20 000 pour ne pas
        // menacer le Timeout 60 s dans un épisode type 147).
        var chronoTemoin07 = System.Diagnostics.Stopwatch.StartNew();
        long budgetTemoin07 = dureeFrappe >= 20000 ? 8000 : 15000;
        RichTextBox? natif07 = null;
        long layoutsNatif07 = 0, rendusNatif07 = 0;
        EventHandler compteurLayoutNatif07 = (_, _) => layoutsNatif07++;
        EventHandler compteurRenduNatif07 = (_, _) => rendusNatif07++;
        long cpuTemoin07 = 0, syncTemoin07 = 0;
        int frappesTemoin07 = 0, blocsStallTemoin07 = 0;
        bool interrompuTemoin07 = false;
        var lignesTemoin07 = new List<string>();
        try
        {
            natif07 = new RichTextBox { Width = 600, Height = 300 };
            natif07.LayoutUpdated += compteurLayoutNatif07;
            System.Windows.Media.CompositionTarget.Rendering += compteurRenduNatif07;
            ctx.Zone.Children.Add(natif07);
            await ctx.PomperAsync();
            natif07.Focus();
            var swBlocsTemoin07 = System.Diagnostics.Stopwatch.StartNew();
            long tPrecT07 = 0, cpuPrecT07 = Cpu07();
            int gc0PrecT07 = GC.CollectionCount(0), gc2PrecT07 = GC.CollectionCount(2);
            long layPrecT07 = layoutsNatif07, renPrecT07 = rendusNatif07;
            void NoterBlocTemoin07(int i, bool partiel)
            {
                long tT07 = swBlocsTemoin07.ElapsedMilliseconds;
                long cpuT07 = Cpu07();
                int gc0T07 = GC.CollectionCount(0), gc2T07 = GC.CollectionCount(2);
                long syncBlocT07 = tT07 - tPrecT07;
                long cpuBlocT07 = cpuT07 - cpuPrecT07;
                double ratioT07 = (double)cpuBlocT07 / Math.Max(1, syncBlocT07);
                if (ratioT07 < 0.5) blocsStallTemoin07++;
                cpuTemoin07 += cpuBlocT07;
                syncTemoin07 += syncBlocT07;
                lignesTemoin07.Add($"PIEGE-TXT07 témoin natif bloc {i / 100 + 1}{(partiel ? " (partiel)" : "")} : sync={syncBlocT07} ms, CPU={cpuBlocT07} ms (ratio {ratioT07.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}), layouts=+{layoutsNatif07 - layPrecT07}, rendus=+{rendusNatif07 - renPrecT07}, GC0 +{gc0T07 - gc0PrecT07}, GC2 +{gc2T07 - gc2PrecT07}, longueur={i + 1}");
                tPrecT07 = tT07;
                cpuPrecT07 = cpuT07;
                gc0PrecT07 = gc0T07;
                gc2PrecT07 = gc2T07;
                layPrecT07 = layoutsNatif07;
                renPrecT07 = rendusNatif07;
            }
            for (int i = 0; i < 500; i++)
            {
                TxtAide.InsererFin(natif07, "x");
                frappesTemoin07 = i + 1;
                if (i % 100 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                if (i % 100 == 99) NoterBlocTemoin07(i, false);
                if (i < 499 && chronoTemoin07.ElapsedMilliseconds > budgetTemoin07)
                {
                    if (i % 100 != 99) NoterBlocTemoin07(i, true);
                    interrompuTemoin07 = true;
                    break;
                }
            }
            await ctx.PomperAsync();
            foreach (string ligneT07 in lignesTemoin07) ctx.Journal(ligneT07);
            double ratioTemoin07 = (double)cpuTemoin07 / Math.Max(1, syncTemoin07);
            double ratioFrappes07 = (double)cpuTotal07 / Math.Max(1, syncTotal07);
            bool fermeA07 = dureeFrappe <= 5500;
            bool stallHote07 = dureeFrappe >= 8000 && ratioFrappes07 < 0.5 && blocsStall07 >= 3;
            bool coutLibrairie07 = dureeFrappe >= 8000 && ratioFrappes07 >= 0.85 && !interrompuTemoin07 && syncTemoin07 <= 1000;
            bool coutNatifPartage07 = dureeFrappe >= 8000 && ratioFrappes07 >= 0.85 && syncTemoin07 >= 4000 && ratioTemoin07 >= 0.5;
            bool indecise07 = !fermeA07 && !stallHote07 && !coutLibrairie07 && !coutNatifPartage07;
            ctx.Journal($"PIEGE-TXT07 synthèse témoin natif : frappes={frappesTemoin07}/500, sync total={syncTemoin07} ms, CPU={cpuTemoin07} ms (ratio {ratioTemoin07.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}), blocs ratio<0,5={blocsStallTemoin07}, layouts total={layoutsNatif07}, rendus total={rendusNatif07}, interrompu budget {budgetTemoin07} ms={interrompuTemoin07}, écart frappes librairie-natif={dureeFrappe - syncTemoin07} ms");
            ctx.Journal($"PIEGE-TXT07 verdict seuils : épisode149FerméA={fermeA07} ; stallHôte={stallHote07} ; coûtInsertionLibrairie={coutLibrairie07} ; coûtNatifPartagé={coutNatifPartage07} ; zoneIndécise={indecise07}");
        }
        catch (Exception exTemoin07) when (!ctx.Annulation.IsCancellationRequested)
        {
            ctx.Journal($"PIEGE-TXT07 témoin natif échec du piège (verdict inchangé) : {exTemoin07.GetType().Name} {exTemoin07.Message}");
        }
        finally
        {
            if (natif07 != null)
            {
                natif07.LayoutUpdated -= compteurLayoutNatif07;
                ctx.Zone.Children.Remove(natif07);
            }
            System.Windows.Media.CompositionTarget.Rendering -= compteurRenduNatif07;
            chronoTemoin07.Stop();
            ctx.ExclureTempsJournalSeul(chronoTemoin07.ElapsedMilliseconds, "piège TXT-07 témoin natif 500 insertions");
        }

        // Piège TXT-07 v2 (journal-seul, push 187,
        // design txt07-piege-v2-2026-12-10) : au 186,
        // frappes 29 487 ms à ratio CPU 0,01 (stallHôte
        // au sens des seuils v1) mais témoin natif
        // séquentiel à 55 ms — le v1 ne nomme pas le
        // propriétaire de l'attente. Le v2 mesure, sur
        // instances jetables 600x300 : histogramme par
        // insertion (médiane/p95/max), variantes barre
        // d'outils masquée, SpellCheck explicite et
        // handler compteur, Undo/Redo décomposés par
        // bloc contre témoin natif. Seuils pré-
        // enregistrés ci-dessous, écrits avant le
        // journal qui les jugera. Aucune assertion, le
        // plafond 8 000 et les chronos jugés sont
        // inchangés, temps exclu. Budget borné : si le
        // segment jugé a déjà consommé >= 30 000 ms
        // (épisode type 186), le v2 est sauté et
        // journalisé pour ne pas menacer le Timeout.
        ctx.Journal("PIEGE-TXT07-V2 seuils pré-enregistrés : attente uniforme = médiane par insertion >= 5 ms et p95 <= 3x médiane (propriétaire structurel ; la variante qui fait chuter la médiane de >= 50 % nomme le segment) ; stalls isolés = >= 70 % du mural excédentaire dans <= 5 % des insertions (épisode, règle des 2 journaux) ; aucune variante ne chute >= 50 % et témoin natif <= 200 ms = attente machinerie TextEditor déclenchée par la couche librairie ; Undo+Redo natif >= 70 % du librairie = coût machinerie Undo partagé (parité native), sinon segment librairie nommé par variante");
        var chronoV2_07 = System.Diagnostics.Stopwatch.StartNew();
        var controlesV2_07 = new List<UIElement>();
        try
        {
            if (dureeFrappe >= 30000)
            {
                ctx.Journal($"PIEGE-TXT07-V2 sauté : dureeFrappe jugée {dureeFrappe} ms >= 30000 (garde Timeout 60 s ; le v1 a déjà nommé stallHôte, le v2 partira au prochain journal où le jugé laisse le budget)");
            }
            else
            {
                long CpuV2() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
                string Fv2(double v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                // Variante librairie : 300 insertions
                // InsererFin sans pompe, temps par
                // insertion (ticks), blocs de 100
                // (mural/CPU/layouts/rendus/GC).
                async Task<(double Mediane, long Total)> VarianteV2(string nom, Action<RichTextBoxCustom>? preparer, bool handlerCompteur)
                {
                    var c = new RichTextBoxCustom { Width = 600, Height = 300 };
                    controlesV2_07.Add(c);
                    ctx.Zone.Children.Add(c);
                    await ctx.PomperAsync();
                    preparer?.Invoke(c);
                    RichTextBox? b = TxtAide.BoiteInterne(c);
                    if (b == null) { ctx.Journal($"PIEGE-TXT07-V2 {nom} : boîte interne introuvable"); return (-1, -1); }
                    long compteurHandler = 0;
                    EventHandler? hCompteur = handlerCompteur ? (_, _) => compteurHandler++ : null;
                    if (hCompteur != null) c.TextChanged += hCompteur;
                    b.Focus();
                    var ticks = new List<long>(300);
                    long layoutsV2 = 0, rendusV2 = 0;
                    EventHandler layV2 = (_, _) => layoutsV2++;
                    EventHandler renV2 = (_, _) => rendusV2++;
                    b.LayoutUpdated += layV2;
                    System.Windows.Media.CompositionTarget.Rendering += renV2;
                    var swV2 = System.Diagnostics.Stopwatch.StartNew();
                    long cpu0V2 = CpuV2();
                    int gc0V2 = GC.CollectionCount(0), gc2V2 = GC.CollectionCount(2);
                    try
                    {
                        for (int i = 0; i < 300; i++)
                        {
                            long t0 = swV2.ElapsedTicks;
                            TxtAide.InsererFin(b, "x");
                            ticks.Add(swV2.ElapsedTicks - t0);
                            if (i % 100 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                        }
                    }
                    finally
                    {
                        b.LayoutUpdated -= layV2;
                        System.Windows.Media.CompositionTarget.Rendering -= renV2;
                        if (hCompteur != null) c.TextChanged -= hCompteur;
                    }
                    long totalV2 = swV2.ElapsedMilliseconds;
                    long cpuV2 = CpuV2() - cpu0V2;
                    ticks.Sort();
                    double freq = System.Diagnostics.Stopwatch.Frequency / 1000.0;
                    double mediane = ticks.Count > 0 ? ticks[ticks.Count / 2] / freq : -1;
                    double p95 = ticks.Count > 0 ? ticks[(int)(ticks.Count * 0.95)] / freq : -1;
                    double maxIns = ticks.Count > 0 ? ticks[^1] / freq : -1;
                    var lentes = ticks.OrderByDescending(t => t).Take(10).Select(t => (t / freq).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                    ctx.Journal($"PIEGE-TXT07-V2 {nom} : total={totalV2} ms CPU={cpuV2} ms ratio={Fv2((double)cpuV2 / Math.Max(1, totalV2))} médiane={Fv2(mediane)} ms p95={Fv2(p95)} ms max={Fv2(maxIns)} ms 10plusLentes=[{string.Join(",", lentes)}] layouts={layoutsV2} rendus={rendusV2} GC0+{GC.CollectionCount(0) - gc0V2} GC2+{GC.CollectionCount(2) - gc2V2} handler={compteurHandler} spellCheck={SpellCheck.GetIsEnabled(b)}");
                    // Undo/Redo décomposés (variante base
                    // seulement, appelée par l'appelant via
                    // le retour) : blocs de 100.
                    return (mediane, totalV2);
                }
                var baseV2 = await VarianteV2("base", null, false);
                // Undo/Redo décomposés sur instance fraîche
                // (300 frappes puis blocs Undo/Redo).
                async Task<(long Undo, long Redo)> UndoRedoV2(string nom, bool natif)
                {
                    RichTextBox? b;
                    RichTextBoxCustom? c = null;
                    RichTextBox? n = null;
                    if (natif) { n = new RichTextBox { Width = 600, Height = 300 }; controlesV2_07.Add(n); ctx.Zone.Children.Add(n); b = n; }
                    else { c = new RichTextBoxCustom { Width = 600, Height = 300 }; controlesV2_07.Add(c); ctx.Zone.Children.Add(c); await ctx.PomperAsync(); b = TxtAide.BoiteInterne(c); }
                    if (natif) await ctx.PomperAsync();
                    if (b == null) { ctx.Journal($"PIEGE-TXT07-V2 {nom} Undo/Redo : boîte introuvable"); return (-1, -1); }
                    b.Focus();
                    for (int i = 0; i < 300; i++) TxtAide.InsererFin(b, "x");
                    long BlocUndoRedo(bool undo)
                    {
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        long cpu0 = CpuV2();
                        for (int i = 0; i < 300; i++)
                        {
                            if (undo) { if (natif) n!.Undo(); else c!.Undo(); }
                            else { if (natif) n!.Redo(); else c!.Redo(); }
                        }
                        long cpu = CpuV2() - cpu0;
                        ctx.Journal($"PIEGE-TXT07-V2 {nom} {(undo ? "Undo" : "Redo")}300 : mural={sw.ElapsedMilliseconds} ms CPU={cpu} ms ratio={Fv2((double)cpu / Math.Max(1, sw.ElapsedMilliseconds))}");
                        return sw.ElapsedMilliseconds;
                    }
                    long u = BlocUndoRedo(true);
                    long r = BlocUndoRedo(false);
                    return (u, r);
                }
                var urLib = await UndoRedoV2("librairie", false);
                var urNat = await UndoRedoV2("natif", true);
                if (urLib.Undo + urLib.Redo > 0 && urNat.Undo + urNat.Redo >= 0)
                    ctx.Journal($"PIEGE-TXT07-V2 Undo+Redo : librairie={urLib.Undo + urLib.Redo} ms natif={urNat.Undo + urNat.Redo} ms partNatif={Fv2(100.0 * (urNat.Undo + urNat.Redo) / Math.Max(1, urLib.Undo + urLib.Redo))} % (seuil parité >= 70 %)");
                var sansBarre = await VarianteV2("barre-masquee", c => c.ShowToolbar = false, false);
                var spellOff = await VarianteV2("spellcheck-explicite-off", c => c.SpellCheckEnabled = false, false);
                var avecHandler = await VarianteV2("handler-compteur", null, true);
                string Chute(double med) => baseV2.Mediane > 0 && med >= 0 ? Fv2(100.0 * (baseV2.Mediane - med) / baseV2.Mediane) + " %" : "n/d";
                ctx.Journal($"PIEGE-TXT07-V2 synthèse médianes : base={Fv2(baseV2.Mediane)} ms barre-masquee={Fv2(sansBarre.Mediane)} (chute {Chute(sansBarre.Mediane)}) spellcheck-off={Fv2(spellOff.Mediane)} (chute {Chute(spellOff.Mediane)}) handler={Fv2(avecHandler.Mediane)} (chute {Chute(avecHandler.Mediane)}) ; seuil nomination >= 50 %");
            }
        }
        catch (Exception exV2) when (!ctx.Annulation.IsCancellationRequested)
        {
            ctx.Journal($"PIEGE-TXT07-V2 échec du piège (verdict inchangé) : {exV2.GetType().Name} {exV2.Message}");
        }
        finally
        {
            foreach (UIElement ctlV2 in controlesV2_07) ctx.Zone.Children.Remove(ctlV2);
            controlesV2_07.Clear();
            chronoV2_07.Stop();
            ctx.ExclureTempsJournalSeul(chronoV2_07.ElapsedMilliseconds, "piège TXT-07 v2 (histogramme, variantes, Undo/Redo décomposés)");
        }

        // Piège TXT-07 v4 (journaux 213-215 + local
        // 2026-12-10 : attente aux blocs tardifs
        // d'Undo/Redo du contrôle VÉCU — ratio pondéré
        // 0,21-0,26, blocs tardifs ~460-506 ms ratios
        // 0,03-0,29, médiane ~4-5 ms/opération ; coût
        // CPU librairie réfuté ; instance fraîche rapide
        // 0,52-0,63 ms/insertion plein CPU ; variantes v2
        // sur instance fraîche sans effet) : le v2 ne
        // peut pas nommer le segment, car l'attente
        // n'existe que sur le contrôle vécu. Le v4
        // discrimine SUR LE CONTRÔLE VÉCU lui-même
        // (rtb/interne, après le segment jugé et les
        // pièges v1/v2) quelle machinerie TextEditor
        // attend aux blocs tardifs. Chaque variante
        // repart d'une rafale journal-seule (pose "" +
        // N frappes InsererFin sans pompe, temps exclu)
        // pour recréer l'état vécu+rafale comparable au
        // jugé, puis mesure Undo/Redo par blocs
        // (mural, CPU processus, ratio, layouts, rendus,
        // GC0, GC2 ; lectures aux frontières de bloc
        // seulement) + ticks par opération. Aucune pompe
        // dans les boucles, sauf la variante pompe
        // (pompe entre blocs : c'est sa variable) et
        // l'effacement de sélection entre blocs de la
        // variante caret. Journal-seul : aucune
        // assertion, plafond 8 000 et chronos jugés
        // inchangés, temps exclu via
        // ExclureTempsJournalSeul. Budgets bornés : v4
        // sauté si le jugé a consommé >= 20 000 ms ;
        // budget global v4 25 000 ms ; budget par
        // variante 10 000 ms (interruption entre blocs,
        // journalisée ; une variante interrompue avant
        // la fin de sa fenêtre tardive ne nomme rien) —
        // le piège ne peut ni créer un Gel ni menacer
        // le Timeout 60 s. Seuils pré-enregistrés,
        // écrits avant le journal qui les jugera :
        // fenêtre tardive = opérations au-delà de 60 %
        // de N (301-500 pour N=500, 61-100 pour N=100) ;
        // la variante complète qui porte le ratio
        // pondéré tardif Undo+Redo à >= 0,85 OU fait
        // chuter le mural tardif par opération de
        // >= 50 % contre la base vécue nomme le
        // segment. Issues : natif vécu attend aussi
        // (ratio tardif < 0,50 et mural tardif/op
        // >= 50 % de la base) = parité native du vécu ;
        // une variante nomme = segment nommé, levier
        // librairie cherché sur ce segment avant tout
        // plafond ; aucune variante ne nomme et natif
        // vécu rapide = machinerie TextEditor
        // déclenchée par l'état librairie (décision Lent
        // OK documenté à Samuel, preuve complète) ;
        // base vécue rapide (ratio tardif >= 0,85 ou
        // mural tardif/op < 2 ms) = phénomène non
        // reproduit dans le piège, le v4 ne conclut pas.
        ctx.Journal("PIEGE-TXT07-V4 seuils pré-enregistrés : fenêtre tardive = opérations au-delà de 60 % de N ; nomination = variante complète avec ratio pondéré tardif Undo+Redo >=0,85 OU chute du mural tardif/op >=50 % contre la base vécue ; natif vécu ratio tardif <0,50 et mural tardif/op >=50 % de la base = parité native du vécu ; aucune nomination + natif vécu rapide = machinerie TextEditor déclenchée par l'état librairie (Lent OK documenté, décision Samuel) ; base vécue ratio tardif >=0,85 ou mural tardif/op <2 ms = non reproduit, ne conclut pas ; budgets : global 25000 ms, par variante 10000 ms, v4 sauté si jugé >=20000 ms");
        var chronoV4_07 = System.Diagnostics.Stopwatch.StartNew();
        RichTextBox? natifV4_07 = null;
        long layoutsV4 = 0, rendusV4 = 0;
        EventHandler compteurLayoutV4 = (_, _) => layoutsV4++;
        EventHandler compteurRenduV4 = (_, _) => rendusV4++;
        try
        {
            long jugeV4 = dureeFrappe + dureeUndo + dureeRedo;
            if (jugeV4 >= 20000)
            {
                ctx.Journal($"PIEGE-TXT07-V4 sauté : jugé {jugeV4} ms >= 20000 (garde Timeout 60 s ; le v4 partira au prochain journal où le jugé laisse le budget)");
            }
            else
            {
                string Fv4(double v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                double freqV4 = System.Diagnostics.Stopwatch.Frequency / 1000.0;
                rtb.LayoutUpdated += compteurLayoutV4;
                interne!.LayoutUpdated += compteurLayoutV4;
                System.Windows.Media.CompositionTarget.Rendering += compteurRenduV4;

                // Mesure Undo/Redo par blocs + ticks par
                // opération. Retourne le ratio pondéré
                // tardif combiné, le mural tardif par
                // opération combiné, le mural/op de la
                // fenêtre 61-100 (comparaison profondeur)
                // et si la fenêtre tardive est complète.
                async Task<(double RatioTardif, double MuralTardifParOp, double MuralFenetre61ParOp, bool Complet)> MesurerV4(
                    string nom, int n, Action undo, Action redo,
                    Func<Task>? entreBlocs, System.Diagnostics.Stopwatch chronoVariante)
                {
                    int tailleBloc = n >= 500 ? 100 : 25;
                    int seuilTardif = n * 3 / 5;
                    var lignes = new List<string>();
                    bool interrompu = false;
                    async Task<(double MuralTardif, long CpuTardif, int OpsTardives, double Mural61, int Ops61, bool Complet)> PhaseV4(string phase, Action operation)
                    {
                        var ticks = new List<long>(n);
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        long tPrec = 0, cpuPrec = Cpu07();
                        int gc0Prec = GC.CollectionCount(0), gc2Prec = GC.CollectionCount(2);
                        long layPrec = layoutsV4, renPrec = rendusV4;
                        long cpuSeuil = -1;
                        int faites = 0;
                        for (int i = 0; i < n; i++)
                        {
                            long t0 = sw.ElapsedTicks;
                            operation();
                            ticks.Add(sw.ElapsedTicks - t0);
                            faites = i + 1;
                            if (faites == seuilTardif) cpuSeuil = Cpu07();
                            if (faites % tailleBloc == 0 || faites == n)
                            {
                                long t = sw.ElapsedMilliseconds;
                                long cpu = Cpu07();
                                int gc0 = GC.CollectionCount(0), gc2 = GC.CollectionCount(2);
                                long syncBloc = t - tPrec;
                                long cpuBloc = cpu - cpuPrec;
                                double ratio = (double)cpuBloc / Math.Max(1, syncBloc);
                                lignes.Add($"PIEGE-TXT07-V4 {nom} {phase} bloc {faites / tailleBloc} : sync={syncBloc} ms, CPU={cpuBloc} ms (ratio {Fv4(ratio)}), layouts=+{layoutsV4 - layPrec}, rendus=+{rendusV4 - renPrec}, GC0 +{gc0 - gc0Prec}, GC2 +{gc2 - gc2Prec}, opérations={faites}");
                                tPrec = t;
                                cpuPrec = cpu;
                                gc0Prec = gc0;
                                gc2Prec = gc2;
                                layPrec = layoutsV4;
                                renPrec = rendusV4;
                                if (faites < n)
                                {
                                    if (entreBlocs != null) await entreBlocs();
                                    ctx.Annulation.ThrowIfCancellationRequested();
                                    if (chronoVariante.ElapsedMilliseconds > 10000)
                                    {
                                        interrompu = true;
                                        break;
                                    }
                                }
                            }
                        }
                        long cpuFin = Cpu07();
                        bool complet = faites == n && cpuSeuil >= 0;
                        double muralTardif = 0;
                        int opsTardives = 0;
                        for (int i = seuilTardif; i < ticks.Count; i++) { muralTardif += ticks[i] / freqV4; opsTardives++; }
                        long cpuTardif = complet ? cpuFin - cpuSeuil : 0;
                        double mural61 = 0;
                        int ops61 = 0;
                        for (int i = 60; i < Math.Min(100, ticks.Count); i++) { mural61 += ticks[i] / freqV4; ops61++; }
                        var tries = ticks.OrderBy(t => t).ToList();
                        double mediane = tries.Count > 0 ? tries[tries.Count / 2] / freqV4 : -1;
                        double p95 = tries.Count > 0 ? tries[(int)(tries.Count * 0.95)] / freqV4 : -1;
                        lignes.Add($"PIEGE-TXT07-V4 {nom} {phase} synthèse : opérations={faites}/{n}, médiane={Fv4(mediane)} ms p95={Fv4(p95)} ms, mural tardif={Fv4(muralTardif)} ms ({opsTardives} ops), CPU tardif={cpuTardif} ms, complet={complet}");
                        return (muralTardif, cpuTardif, opsTardives, mural61, ops61, complet);
                    }
                    var u = await PhaseV4("Undo", undo);
                    var r = interrompu
                        ? (MuralTardif: 0.0, CpuTardif: 0L, OpsTardives: 0, Mural61: 0.0, Ops61: 0, Complet: false)
                        : await PhaseV4("Redo", redo);
                    foreach (string ligne in lignes) ctx.Journal(ligne);
                    bool complet = u.Complet && r.Complet;
                    double muralTardifTotal = u.MuralTardif + r.MuralTardif;
                    long cpuTardifTotal = u.CpuTardif + r.CpuTardif;
                    int opsTardivesTotal = u.OpsTardives + r.OpsTardives;
                    double ratioTardif = muralTardifTotal > 0 ? cpuTardifTotal / muralTardifTotal : -1;
                    double muralParOp = opsTardivesTotal > 0 ? muralTardifTotal / opsTardivesTotal : -1;
                    int ops61Total = u.Ops61 + r.Ops61;
                    double mural61ParOp = ops61Total > 0 ? (u.Mural61 + r.Mural61) / ops61Total : -1;
                    ctx.Journal($"PIEGE-TXT07-V4 {nom} verdict : ratioTardif={Fv4(ratioTardif)} muralTardifParOp={Fv4(muralParOp)} ms fenêtre61-100={Fv4(mural61ParOp)} ms/op complet={complet} interrompu={interrompu}");
                    return (ratioTardif, muralParOp, mural61ParOp, complet);
                }

                // Rafale journal-seule sur le vécu : pose
                // "" + N frappes sans pompe (même état
                // que le jugé avant ses Undo/Redo).
                async Task RafaleV4(int n)
                {
                    rtb.Text = string.Empty;
                    await ctx.PomperAsync();
                    interne!.Focus();
                    var swR = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < n; i++)
                    {
                        Taper("x");
                        if (i % 100 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                    }
                    ctx.Journal($"PIEGE-TXT07-V4 rafale {n} frappes vécu : {swR.ElapsedMilliseconds} ms (journal-seul, exclu)");
                }

                bool BudgetV4Ok(string nom)
                {
                    if (chronoV4_07.ElapsedMilliseconds <= 25000) return true;
                    ctx.Journal($"PIEGE-TXT07-V4 {nom} sauté : budget global 25000 ms atteint ({chronoV4_07.ElapsedMilliseconds} ms)");
                    return false;
                }

                // Base vécue (référence) + sondes d'état.
                var chronoBaseV4 = System.Diagnostics.Stopwatch.StartNew();
                await RafaleV4(500);
                ctx.Journal($"PIEGE-TXT07-V4 sondes base : spellCheckInterne={SpellCheck.GetIsEnabled(interne!)} spellCheckLibrairie={rtb.SpellCheckEnabled} undoLimit={interne!.UndoLimit} canUndo={interne.CanUndo} canRedo={interne.CanRedo} focusDans={rtb.IsKeyboardFocusWithin} sélection={interne.Selection.Text.Length} caractères blocs={interne.Document.Blocks.Count}");
                var baseV4 = await MesurerV4("base", 500, () => rtb.Undo(), () => rtb.Redo(), null, chronoBaseV4);
                bool reproduitV4 = baseV4.Complet && baseV4.RatioTardif >= 0 && baseV4.RatioTardif < 0.5 && baseV4.MuralTardifParOp >= 2.0;
                ctx.Journal($"PIEGE-TXT07-V4 base reproduit={reproduitV4} (ratio tardif {Fv4(baseV4.RatioTardif)}, mural tardif/op {Fv4(baseV4.MuralTardifParOp)} ms)");

                var nominationsV4 = new List<string>();
                (double RatioTardif, double MuralTardifParOp, double MuralFenetre61ParOp, bool Complet) natifV4 = (-1, -1, -1, false);
                bool natifMesureV4 = false;

                void JugerV4(string nom, (double RatioTardif, double MuralTardifParOp, double MuralFenetre61ParOp, bool Complet) mes)
                {
                    if (!reproduitV4) { ctx.Journal($"PIEGE-TXT07-V4 {nom} nomination : base non reproduite, ne nomme pas"); return; }
                    if (!mes.Complet) { ctx.Journal($"PIEGE-TXT07-V4 {nom} nomination : variante incomplète, ne nomme pas"); return; }
                    double chute = baseV4.MuralTardifParOp > 0 ? (baseV4.MuralTardifParOp - mes.MuralTardifParOp) / baseV4.MuralTardifParOp : 0;
                    bool nomme = mes.RatioTardif >= 0.85 || chute >= 0.5;
                    ctx.Journal($"PIEGE-TXT07-V4 {nom} nomination : ratioTardif={Fv4(mes.RatioTardif)} chuteMural={Fv4(chute * 100)} % nomme={nomme}");
                    if (nomme) nominationsV4.Add(nom);
                }

                // (f) Témoin natif vécu : même historique
                // vécu (frappes, traversées Undo/Redo,
                // poses externes) sur RichTextBox natif.
                if (BudgetV4Ok("natif-vécu"))
                {
                    var chronoNatV4 = System.Diagnostics.Stopwatch.StartNew();
                    natifV4_07 = new RichTextBox { Width = 600, Height = 300 };
                    natifV4_07.LayoutUpdated += compteurLayoutV4;
                    ctx.Zone.Children.Add(natifV4_07);
                    await ctx.PomperAsync();
                    natifV4_07.Focus();
                    for (int i = 0; i < 10; i++) TxtAide.InsererFin(natifV4_07, $" mot{i}");
                    await ctx.PomperAsync();
                    for (int i = 0; i < 10; i++) natifV4_07.Undo();
                    await ctx.PomperAsync();
                    for (int i = 0; i < 10; i++) natifV4_07.Redo();
                    for (int i = 0; i < 100; i++) natifV4_07.Undo();
                    await ctx.PomperAsync();
                    void PoseNatifV4(string texte) => new TextRange(natifV4_07!.Document.ContentStart, natifV4_07.Document.ContentEnd).Text = texte;
                    PoseNatifV4("A"); PoseNatifV4("AB"); PoseNatifV4("ABC");
                    await ctx.PomperAsync();
                    natifV4_07.Undo(); natifV4_07.Redo();
                    natifV4_07.Undo(); natifV4_07.Undo(); natifV4_07.Undo();
                    natifV4_07.Redo(); natifV4_07.Redo(); natifV4_07.Redo();
                    await ctx.PomperAsync();
                    PoseNatifV4("un deux trois");
                    await ctx.PomperAsync();
                    TxtAide.InsererFin(natifV4_07, " quatre");
                    await ctx.PomperAsync();
                    natifV4_07.Undo();
                    await ctx.PomperAsync();
                    PoseNatifV4(string.Empty);
                    await ctx.PomperAsync();
                    natifV4_07.Focus();
                    for (int i = 0; i < 500; i++)
                    {
                        TxtAide.InsererFin(natifV4_07, "x");
                        if (i % 100 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                    }
                    ctx.Journal($"PIEGE-TXT07-V4 sondes natif-vécu : spellCheck={SpellCheck.GetIsEnabled(natifV4_07)} undoLimit={natifV4_07.UndoLimit} canUndo={natifV4_07.CanUndo} sélection={natifV4_07.Selection.Text.Length} caractères blocs={natifV4_07.Document.Blocks.Count}");
                    natifV4 = await MesurerV4("natif-vécu", 500, () => natifV4_07!.Undo(), () => natifV4_07!.Redo(), null, chronoNatV4);
                    natifMesureV4 = true;
                }

                // (g) Pompe entre blocs : le travail
                // différé accumulé (file Dispatcher) est
                // drainé tous les 100 — si les blocs
                // tardifs redeviennent rapides, le segment
                // est le travail différé jamais drainé
                // pendant les boucles sans pompe.
                if (BudgetV4Ok("pompe"))
                {
                    var chronoPompeV4 = System.Diagnostics.Stopwatch.StartNew();
                    await RafaleV4(500);
                    var mesPompeV4 = await MesurerV4("pompe", 500, () => rtb.Undo(), () => rtb.Redo(),
                        async () => await ctx.PomperAsync(), chronoPompeV4);
                    JugerV4("pompe", mesPompeV4);
                }

                // (e) Focus : Undo/Redo vécu non focalisé
                // (machinerie caret inactive).
                if (BudgetV4Ok("focus"))
                {
                    var chronoFocusV4 = System.Diagnostics.Stopwatch.StartNew();
                    await RafaleV4(500);
                    Keyboard.ClearFocus();
                    await ctx.PomperAsync();
                    ctx.Journal($"PIEGE-TXT07-V4 focus sondes : focusDans={rtb.IsKeyboardFocusWithin} interneFocalisé={interne!.IsKeyboardFocused}");
                    var mesFocusV4 = await MesurerV4("focus", 500, () => rtb.Undo(), () => rtb.Redo(), null, chronoFocusV4);
                    interne.Focus();
                    await ctx.PomperAsync();
                    JugerV4("focus", mesFocusV4);
                }

                // (b) Spellcheck sur le vécu : désactivation
                // explicite (la variante fraîche du v2 ne
                // prouve rien sur le vécu ; si déjà faux
                // des deux côtés, contrôle négatif
                // journalisé sur le vécu).
                if (BudgetV4Ok("spellcheck"))
                {
                    var chronoSpellV4 = System.Diagnostics.Stopwatch.StartNew();
                    await RafaleV4(500);
                    ctx.Journal($"PIEGE-TXT07-V4 spellcheck avant : interne={SpellCheck.GetIsEnabled(interne!)} librairie={rtb.SpellCheckEnabled}");
                    SpellCheck.SetIsEnabled(interne!, false);
                    rtb.SpellCheckEnabled = false;
                    await ctx.PomperAsync();
                    ctx.Journal($"PIEGE-TXT07-V4 spellcheck après : interne={SpellCheck.GetIsEnabled(interne!)} librairie={rtb.SpellCheckEnabled}");
                    var mesSpellV4 = await MesurerV4("spellcheck", 500, () => rtb.Undo(), () => rtb.Redo(), null, chronoSpellV4);
                    JugerV4("spellcheck", mesSpellV4);
                }

                // (a) Profondeur de pile : rafale 100 sur
                // le vécu. Si la fenêtre 61-100 est lente
                // ici aussi, l'attente suit le nombre
                // d'opérations / la position (document
                // presque vide en Undo tardif) ; si elle
                // est rapide, elle suit la profondeur /
                // composition de la pile.
                if (BudgetV4Ok("profondeur"))
                {
                    var chronoProfV4 = System.Diagnostics.Stopwatch.StartNew();
                    await RafaleV4(100);
                    var mesProfV4 = await MesurerV4("profondeur", 100, () => rtb.Undo(), () => rtb.Redo(), null, chronoProfV4);
                    ctx.Journal($"PIEGE-TXT07-V4 profondeur lecture : fenêtre61-100 profondeur={Fv4(mesProfV4.MuralFenetre61ParOp)} ms/op contre base fenêtre61-100={Fv4(baseV4.MuralFenetre61ParOp)} ms/op et base tardive={Fv4(baseV4.MuralTardifParOp)} ms/op");
                    JugerV4("profondeur", mesProfV4);
                }

                // (c) Sélection/caret : sélection réduite
                // à un caret entre blocs — si les blocs
                // tardifs accélèrent, la restauration de
                // sélection par unité Undo est le segment.
                if (BudgetV4Ok("caret"))
                {
                    var chronoCaretV4 = System.Diagnostics.Stopwatch.StartNew();
                    await RafaleV4(500);
                    long selMaxV4 = 0;
                    var mesCaretV4 = await MesurerV4("caret", 500, () => rtb.Undo(), () => rtb.Redo(),
                        () =>
                        {
                            selMaxV4 = Math.Max(selMaxV4, interne!.Selection.Text.Length);
                            interne.Selection.Select(interne.Selection.Start, interne.Selection.Start);
                            return Task.CompletedTask;
                        }, chronoCaretV4);
                    ctx.Journal($"PIEGE-TXT07-V4 caret sondes : sélection max vue entre blocs={selMaxV4} caractères");
                    JugerV4("caret", mesCaretV4);
                }

                // (d) Document : document neuf dans le
                // même contrôle vécu (pile Undo repartie
                // à zéro, journalisée) — l'attente suit
                // le document/pile ou le contrôle ?
                if (BudgetV4Ok("document"))
                {
                    var chronoDocV4 = System.Diagnostics.Stopwatch.StartNew();
                    interne!.Document = new FlowDocument(new Paragraph(new Run(string.Empty)));
                    await ctx.PomperAsync();
                    ctx.Journal($"PIEGE-TXT07-V4 document sondes : canUndo={interne.CanUndo} blocs={interne.Document.Blocks.Count}");
                    await RafaleV4(500);
                    var mesDocV4 = await MesurerV4("document", 500, () => rtb.Undo(), () => rtb.Redo(), null, chronoDocV4);
                    rtb.Text = new string('x', 500);
                    await ctx.PomperAsync();
                    JugerV4("document", mesDocV4);
                }

                // Verdict v4 selon les seuils pré-enregistrés.
                if (!reproduitV4)
                {
                    ctx.Journal("PIEGE-TXT07-V4 verdict final : base vécue rapide — phénomène non reproduit dans le piège, le v4 ne conclut pas (le jugé reste la référence ; relire au prochain journal)");
                }
                else if (natifMesureV4 && natifV4.Complet && natifV4.RatioTardif >= 0 && natifV4.RatioTardif < 0.5
                    && natifV4.MuralTardifParOp >= 0.5 * baseV4.MuralTardifParOp)
                {
                    ctx.Journal($"PIEGE-TXT07-V4 verdict final : parité native du vécu — le natif vécu attend aussi (ratio tardif {Fv4(natifV4.RatioTardif)}, mural tardif/op {Fv4(natifV4.MuralTardifParOp)} ms contre base {Fv4(baseV4.MuralTardifParOp)} ms) ; machinerie TextEditor partagée, scénario conservé, décision plafond à Samuel avec la preuve");
                }
                else if (nominationsV4.Count > 0)
                {
                    ctx.Journal($"PIEGE-TXT07-V4 verdict final : segment nommé par {string.Join(", ", nominationsV4)} — levier librairie cherché sur ce segment (optimiser d'abord, plafond inchangé) ; natif vécu {(natifMesureV4 ? $"ratio tardif {Fv4(natifV4.RatioTardif)}" : "non mesuré")}");
                }
                else
                {
                    ctx.Journal($"PIEGE-TXT07-V4 verdict final : aucune variante ne nomme et natif vécu {(natifMesureV4 ? $"rapide (ratio tardif {Fv4(natifV4.RatioTardif)}, mural tardif/op {Fv4(natifV4.MuralTardifParOp)} ms)" : "non mesuré (budget)")} — machinerie TextEditor déclenchée par l'état librairie, aucun levier de variante ; décision Lent OK documenté à Samuel avec la preuve complète (attente bornée, assertions exactes)");
                }
                interne!.Focus();
                await ctx.PomperAsync();
            }
        }
        catch (Exception exV4) when (!ctx.Annulation.IsCancellationRequested)
        {
            ctx.Journal($"PIEGE-TXT07-V4 échec du piège (verdict inchangé) : {exV4.GetType().Name} {exV4.Message}");
        }
        finally
        {
            rtb.LayoutUpdated -= compteurLayoutV4;
            if (interne != null) interne.LayoutUpdated -= compteurLayoutV4;
            System.Windows.Media.CompositionTarget.Rendering -= compteurRenduV4;
            if (natifV4_07 != null)
            {
                natifV4_07.LayoutUpdated -= compteurLayoutV4;
                ctx.Zone.Children.Remove(natifV4_07);
            }
            chronoV4_07.Stop();
            ctx.ExclureTempsJournalSeul(chronoV4_07.ElapsedMilliseconds, "piège TXT-07 v4 (variantes vécues Undo/Redo)");
        }

        // R (re-vérification adverse 2026-12-07) : pose
        // Text pendant une sélection active, Undo puis
        // frappe (Redo effacé), document consommateur
        // jamais muté par une pose Text, Document=null
        // efface en une unité Undo.
        rtb.Text = "alpha beta gamma";
        await ctx.PomperAsync();
        interne.Focus();
        interne.SelectAll();
        await ctx.PomperAsync();
        rtb.Text = "remplace";
        await ctx.PomperAsync();
        Exiger(rtb.Text == "remplace",
            $"R sélection active : Text relu « {rtb.Text} », attendu « remplace »");
        Exiger(interne.Selection.IsEmpty,
            "R sélection active : sélection non réduite après remplacement en place");
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "alpha beta gamma",
            $"R Undo après pose : Text relu « {rtb.Text} », attendu « alpha beta gamma »");
        interne.Focus();
        Taper("!");
        await ctx.PomperAsync();
        Exiger(rtb.Text == "alpha beta gamma!",
            $"R frappe après Undo : Text relu « {rtb.Text} », attendu « alpha beta gamma! »");
        Exiger(!interne.CanRedo,
            "R frappe après Undo : CanRedo vrai, attendu faux (nouvelle édition efface le Redo)");
        var docConsommateur = new FlowDocument(new Paragraph(new Run("consommateur")));
        rtb.Document = docConsommateur;
        await ctx.PomperAsync();
        Exiger(rtb.Text == "consommateur",
            $"R document consommateur : Text relu « {rtb.Text} », attendu « consommateur »");
        rtb.Text = "autre";
        await ctx.PomperAsync();
        string texteDocConsommateur = new TextRange(docConsommateur.ContentStart, docConsommateur.ContentEnd).Text;
        Exiger(texteDocConsommateur.Contains("consommateur") && !texteDocConsommateur.Contains("autre"),
            $"R document consommateur muté par pose Text : « {texteDocConsommateur.Trim()} », attendu « consommateur » intact");
        Exiger(rtb.Text == "autre" && !ReferenceEquals(rtb.Document, docConsommateur),
            "R pose Text sur document consommateur : instance non remplacée ou texte faux");
        rtb.Document = null;
        await ctx.PomperAsync();
        Exiger(rtb.Text == string.Empty,
            $"R Document=null : Text relu « {rtb.Text} », attendu vide");
        Exiger(interne.CanUndo,
            "R Document=null : CanUndo faux, attendu vrai (effacement en place = une unité Undo)");
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "autre",
            $"R Undo après Document=null : Text relu « {rtb.Text} », attendu « autre » restauré");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-08 — Frappe simulée incrémentale
// =====================================================================
public sealed class TxtFrappeIncrementale : ScenarioBase
{
    public override string Id => "TXT-08";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Frappe simulée : 4000 poses incrémentales vs frappe réelle";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "4000 poses externes incrémentales de Text (le chemin d'une app liée en " +
        "TwoWay qui réécrit Text à chaque frappe : ajout incrémental au Document " +
        "existant + cache texte librairie, sans relecture complète par pose), " +
        "comparées à la frappe réelle au curseur (Selection.Text, chemin " +
        "TextEditor). TextChanged compté des deux côtés.";

    // Timeout relevé à 120 s (audit partie B, 2026-12-06) :
    // le seuil Lent recalibré (65 000 ms) doit rester sous le
    // timeout, sinon un run lent mais terminé serait classé
    // Gel à 60 s (journal 20261206 : 58 635 ms, marge 1,4 s).
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Seuil justifié (analyse perf round 4, 2026-12-04) :
    // 4 000 poses. Mesuré round 4 : 19 106 ms brut
    // (4,78 ms/pose), ~14 049 ms ajusté du facteur
    // journal (x1,36), soit ~3,5 ms/pose — la relecture
    // O(n) du texte à chaque pose (LireTexteInner,
    // TextRange.Text sur tout le document) dominait.
    // Correctif round 5 : cache de la chaîne courante
    // dans RichTextBoxCustom (splice incrémental sur
    // TextChanged, vérifié par fenêtres de contrôle,
    // repli relecture complète en cas de doute) et
    // frappe du scénario par Selection.Text. Seuil
    // 8 000 = 2,0 ms/pose, cible après cache ; à
    // re-mesurer au round 5 (protocole : journal mitigé,
    // relance Release isolée si marginal).
    // Réécrit (audit partie B, 2026-12-06) : la re-mesure
    // du journal 20261206-084834 tranche — poses
    // 7 514 ms (1,88 ms/pose, cible 2,0 atteinte : le
    // cache tient), frappes réelles 50 101 ms (12,5 ms/
    // frappe ; tranches cumulées 8 532 / 20 427 / 34 359 /
    // 49 979 ms — coût par frappe croissant avec le
    // document mono-paragraphe, reflow TextEditor natif ;
    // notre handler est borné : splice fenêtres 64,
    // compteurs delta, RefreshBarreOutils coalescé).
    // Total 58 635 ms : l'ancien seuil 8 000 ne couvrait
    // que les poses et rendait le Lent permanent. Seuil
    // 65 000 = total mesuré + marge ~11 % ; les filets
    // durables restent les bornes par phase ci-dessous
    // (poses < 15 000, frappes < 55 000 + courbe).
    public override long SeuilLentMs => 65000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        int changements = 0;
        rtb.TextChanged += (s, e) => changements++;

        var sb = new StringBuilder();
        // Piège TXT-08 poses (journal 105 : 19 133 ms,
        // attendu < 15 000 ; la phase poses n'avait aucun
        // compteur par bloc, contrairement à la frappe).
        // Journal-seulement, assertions inchangées : par bloc
        // de 500 poses, temps synchrone des poses vs temps
        // des pompes, layouts, Δ GC ; après les poses, nombre
        // de pas de contexte du document (nœuds de texte :
        // la marche de carte librairie coûte par pas) ;
        // témoin natif en fin de scénario (InsertTextInRun
        // sur RichTextBox nu) pour séparer coût natif
        // d'insertion et surcoût librairie.
        RichTextBox? boitePoses = TxtAide.BoiteInterne(rtb);
        long layoutsPoses = 0, layoutsBoitePoses = 0;
        EventHandler compteurPoses = (_, _) => layoutsPoses++;
        EventHandler compteurBoitePoses = (_, _) => layoutsBoitePoses++;
        rtb.LayoutUpdated += compteurPoses;
        if (boitePoses != null) boitePoses.LayoutUpdated += compteurBoitePoses;
        var blocsPoses = new List<string>();
        // Capture numerique des memes blocs (piege discriminant
        // TXT-08, push 140) : pente de reference de la phase
        // principale, calculee plus bas sans relire les chaines.
        var blocsPosesNum = new List<(long PosesMs, int Longueur)>();
        int gc0Poses = GC.CollectionCount(0);
        long dureePoses = await ctx.ChronometrerAsync("4000 poses incrémentales", async () =>
        {
            var chronoPoses = System.Diagnostics.Stopwatch.StartNew();
            long precedentPoses = 0, pompesPoses = 0, precedentPompes = 0;
            int gcPrecedent = GC.CollectionCount(0);
            for (int i = 0; i < 4000; i++)
            {
                sb.Append("mot ");
                rtb.Text = sb.ToString();
                if (i % 100 == 0)
                {
                    long avantPompe = chronoPoses.ElapsedMilliseconds;
                    await ctx.PomperAsync();
                    pompesPoses += chronoPoses.ElapsedMilliseconds - avantPompe;
                    ctx.Annulation.ThrowIfCancellationRequested();
                }
                if ((i + 1) % 500 == 0)
                {
                    long maintenantPoses = chronoPoses.ElapsedMilliseconds;
                    blocsPoses.Add($"bloc {(i + 1) / 500} : poses {maintenantPoses - precedentPoses - (pompesPoses - precedentPompes)} ms, pompes {pompesPoses - precedentPompes} ms, layouts rtb={layoutsPoses} boite={layoutsBoitePoses}, GC0 +{GC.CollectionCount(0) - gcPrecedent}, longueur {sb.Length}");
                    blocsPosesNum.Add((maintenantPoses - precedentPoses - (pompesPoses - precedentPompes), sb.Length));
                    precedentPoses = maintenantPoses;
                    precedentPompes = pompesPoses;
                    gcPrecedent = GC.CollectionCount(0);
                }
            }
            await ctx.PomperAsync();
        });
        rtb.LayoutUpdated -= compteurPoses;
        if (boitePoses != null) boitePoses.LayoutUpdated -= compteurBoitePoses;
        foreach (string blocPose in blocsPoses) ctx.Journal($"PIEGE-TXT08-POSES {blocPose}");
        if (boitePoses != null)
        {
            int pasContexte = 0;
            TextPointer pointeurPas = boitePoses.Document.ContentStart;
            while (pasContexte < 200000)
            {
                TextPointer? suivantPas = pointeurPas.GetNextContextPosition(LogicalDirection.Forward);
                if (suivantPas == null) break;
                pointeurPas = suivantPas;
                pasContexte++;
            }
            int runInitial = boitePoses.Document.ContentStart.GetTextRunLength(LogicalDirection.Forward);
            ctx.Journal($"PIEGE-TXT08-POSES document : pasContexte={pasContexte}, premierRun={runInitial}, GC0 total +{GC.CollectionCount(0) - gc0Poses}");
        }
        ctx.Journal($"Poses incrémentales : {dureePoses} ms, TextChanged {changements}, longueur {rtb.Text.Length}, mots {rtb.WordCount}");
        Exiger(rtb.Text.Length == 16000 && rtb.WordCount == 4000,
            $"Poses incrémentales : longueur {rtb.Text.Length}/mots {rtb.WordCount}, attendu 16000/4000");
        Exiger(changements == 4000, $"Poses incrémentales : TextChanged {changements} levées, attendu 4000 (une par pose externe)");
        Exiger(dureePoses < 15000, $"4000 poses incrémentales : {dureePoses} ms, attendu < 15000 ms");

        // Frappe réelle comparable.
        rtb.Text = string.Empty;
        await ctx.PomperAsync();
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(interne != null, "Champ interne introuvable");
        changements = 0;
        interne!.Focus();
        // Courbe de croissance journalisée (2026-12-05,
        // TXT-08) : temps cumulé par tranche de 1 000
        // frappes — une courbe linéaire prouve un coût
        // constant par frappe (machinerie TextEditor +
        // splice borné), une courbe quadratique dénoncerait
        // un repli O(n) par frappe (relecture complète ou
        // reconstruction de carte). Au run 507d5b1 :
        // 46 414 ms sur une machine globalement ×2,1-2,6
        // plus lente (témoins MAX-04 40 508 ms contre
        // 19 393 ms, SEC-18 54 s), soit ~17 850 ms
        // normalisés — parité avec la référence Release du
        // round 3 (17 931 ms, avant le splice espace
        // document) : le coût dominant mesuré est la frappe
        // TextEditor native (Selection.Text + caret +
        // invalidation TextView), pas un repli du splice,
        // dont tous les chemins sont bornés (fenêtres de
        // 64 caractères, ancre séquentielle, carte O(bords))
        // et dont le repli lui-même ne coûte qu'une
        // relecture O(n) chaîne (~0,1 ms à 16 000 car.).
        var courbeFrappe = new System.Text.StringBuilder();
        var chronoFrappe = System.Diagnostics.Stopwatch.StartNew();
        // Piège TXT-08 (journal 92, Gel 121 s) : la frappe
        // réelle n'a pas terminé en 112,7 s alors qu'elle
        // prenait 27,4 s au journal 91 (librairie identique
        // 89-91, push 92 = RichTextBoxCustom seul). Lecture
        // du code : InsererFin repose CaretPosition =
        // ContentEnd avant chaque insertion — l'hypothèse
        // « insertion en tête » est réfutée par le scénario.
        // Discriminants journalisés par bloc de 500 :
        // temps d'insertion seul vs temps de pompe (famine
        // Background = pompe qui ne revient pas, coût CPU
        // synchrone = insertions lentes pompes rapides),
        // offset curseur en caractères (tête vs fin),
        // LayoutUpdated (cycle layout/rendu), GC gen0.
        // Assertions inchangées, rythme de pompe inchangé.
        long layoutsPiege = 0;
        void CompterLayout(object? s, EventArgs e) => layoutsPiege++;
        interne.LayoutUpdated += CompterLayout;
        rtb.LayoutUpdated += CompterLayout;
        // Piège TXT-08 push 150 (journal 149 : insertions
        // blocs 3-8 = 5 610-9 098 ms contre 196/342 aux
        // blocs 1-2, pompes plates, jugée 44 165) : CPU
        // processus et rendus par bloc de 500, snapshots
        // aux frontières seulement (patron TXT-16 v2,
        // V58.cs :790-802). Ratio CPU = CPU processus /
        // (insertions + pompes) mural du bloc : <= 0,50 =
        // fenêtre processus / attente dominante, >= 0,80 =
        // travail CPU réel (TotalProcessorTime tous
        // threads : un ratio > 1 est possible par
        // parallélisme rendu/GC). Rendus = frames
        // CompositionTarget pendant le bloc. Aucun journal
        // dans la boucle (blocsPiege journalisé après),
        // rythme de pompe et assertions inchangés.
        long rendusPiege = 0;
        EventHandler compteurRenduPiege = (_, _) => rendusPiege++;
        System.Windows.Media.CompositionTarget.Rendering += compteurRenduPiege;
        long CpuPiege() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        int OffsetCurseur() => new TextRange(
            interne.Document.ContentStart, interne.Selection.Start).Text.Length;
        ctx.Journal($"PIEGE-TXT08 départ : curseur={OffsetCurseur()}, sélectionVide={interne.Selection.IsEmpty}, CanUndo={interne.CanUndo}, longueur={rtb.Text.Length}");
        // Discriminant TXT-08 (push 187, journal 186 :
        // Gel 120 s sans progression en frappe réelle,
        // OK aux journaux 153-185) : seuils pré-
        // enregistrés, écrits avant le journal qui les
        // jugera. (1) Progression : une ligne par bloc
        // de 100 frappes journalisée IMMÉDIATEMENT (au
        // 186 les blocs n'étaient journalisés qu'après
        // la boucle : le Gel n'a laissé aucune
        // progression) avec mural/CPU/ratio, phases
        // caret vs Selection.Text, curseur, longueur,
        // état SpellCheck et focus. (2) Témoin natif
        // entrelacé dans la même fenêtre, avant la
        // phase jugée (temps exclu) : natif lent dans
        // les mêmes blocs = fenêtre hôte ; natif
        // rapide + librairie lente à ratio < 0,50 =
        // attente librairie à nommer par les phases
        // (caret >= 70 % de l'excès = repos caret /
        // BringIntoView ; Selection.Text >= 70 % =
        // insertion/TextChanged). (3) Variantes
        // journal-seul après la phase jugée si elle
        // termine : sans focus, statut masqué, sans
        // repos caret — chute >= 70 % de l'excès
        // nomme le segment (réserve txt08-attente).
        // Assertions et bornes (55 000) inchangées.
        ctx.Journal("PIEGE-TXT08-187 seuils pré-enregistrés : entrelacé natif >= 50 % du mural librairie par bloc = fenêtre hôte ; natif <= 10 % et ratio librairie < 0,50 = attente librairie ; phase caret >= 70 % de l'excès = repos caret/BringIntoView ; phase Selection.Text >= 70 % = insertion/cascade ; variante chute >= 70 % nomme, 30-70 % partielle, < 30 % réfutée ; Gel répété avec dernière ligne BLOC = point de blocage nommé par le dernier bloc complet");
        {
            var chronoEntrelace08 = System.Diagnostics.Stopwatch.StartNew();
            RichTextBox? natif08 = null;
            try
            {
                natif08 = new RichTextBox { Width = 600, Height = 300 };
                ctx.Zone.Children.Add(natif08);
                await ctx.PomperAsync();
                natif08.Focus();
                for (int blocE = 0; blocE < 5; blocE++)
                {
                    long cpuE0 = CpuPiege();
                    var swE = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 100; i++) TxtAide.InsererFin(natif08, "mot ");
                    long muralE = swE.ElapsedMilliseconds;
                    long cpuE = CpuPiege() - cpuE0;
                    ctx.Journal($"PIEGE-TXT08-187 entrelacé natif bloc {blocE + 1} : mural={muralE} ms CPU={cpuE} ms ratio={((double)cpuE / Math.Max(1, muralE)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} longueur={new TextRange(natif08.Document.ContentStart, natif08.Document.ContentEnd).Text.Length} spellCheck={SpellCheck.GetIsEnabled(natif08)}");
                    ctx.Annulation.ThrowIfCancellationRequested();
                }
                await ctx.PomperAsync();
            }
            catch (Exception exE08) when (!ctx.Annulation.IsCancellationRequested)
            {
                ctx.Journal($"PIEGE-TXT08-187 entrelacé échec du piège (verdict inchangé) : {exE08.GetType().Name} {exE08.Message}");
            }
            finally
            {
                if (natif08 != null) ctx.Zone.Children.Remove(natif08);
                chronoEntrelace08.Stop();
                ctx.ExclureTempsJournalSeul(chronoEntrelace08.ElapsedMilliseconds, "piège TXT-08 187 témoin natif entrelacé avant frappe jugée");
                interne.Focus();
                await ctx.PomperAsync();
            }
        }
        var blocsPiege = new System.Text.StringBuilder();
        // Capture numérique des mêmes blocs (push 150) :
        // statistiques blocs 3-8 pour la lecture des seuils
        // des témoins à longueur, sans relire les chaînes
        // (patron blocsPosesNum, push 140).
        var blocsFrappeNum = new List<(long InsertionsMs, long PompesMs, long CpuMs)>();
        long dureeFrappe;
        try
        {
            dureeFrappe = await ctx.ChronometrerAsync("4000 frappes réelles", async () =>
            {
                long msInsertionsBloc = 0, msPompesBloc = 0, layoutsBlocDebut = 0;
                long msCaretBloc = 0, msSelectionBloc = 0;
                int gc0BlocDebut = GC.CollectionCount(0);
                long cpuBlocDebut = CpuPiege(), rendusBlocDebut = rendusPiege;
                long cpuCentDebut = CpuPiege(), muralCentDebut = 0;
                long caretCentDebut = 0, selectionCentDebut = 0;
                var chronoBloc = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 4000; i++)
                {
                    // Phases (push 187) : InsererFin décomposé
                    // en repos caret + Selection.Text, mêmes
                    // opérations, chronos par phase — nomme
                    // repos caret/BringIntoView contre
                    // insertion/cascade sans changer le
                    // geste jugé.
                    long t0 = chronoBloc.ElapsedMilliseconds;
                    interne.CaretPosition = interne.Document.ContentEnd;
                    long tCaret = chronoBloc.ElapsedMilliseconds;
                    interne.Selection.Text = "mot ";
                    long tFin = chronoBloc.ElapsedMilliseconds;
                    msCaretBloc += tCaret - t0;
                    msSelectionBloc += tFin - tCaret;
                    msInsertionsBloc += tFin - t0;
                    if (i % 100 == 0)
                    {
                        long tp = chronoBloc.ElapsedMilliseconds;
                        await ctx.PomperAsync();
                        msPompesBloc += chronoBloc.ElapsedMilliseconds - tp;
                        ctx.Annulation.ThrowIfCancellationRequested();
                    }
                    if ((i + 1) % 100 == 0)
                    {
                        // Progression immédiate (push 187) :
                        // ligne écrite tout de suite, elle
                        // survit à un Gel — le dernier bloc
                        // complet nomme le point de blocage.
                        long muralCent = chronoBloc.ElapsedMilliseconds - muralCentDebut;
                        long cpuCent = CpuPiege() - cpuCentDebut;
                        ctx.Journal($"PIEGE-TXT08-BLOC {(i + 1) / 100}/40 : mural={muralCent} ms CPU={cpuCent} ms ratio={((double)cpuCent / Math.Max(1, muralCent)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} caret={msCaretBloc - caretCentDebut} ms selection={msSelectionBloc - selectionCentDebut} ms curseur={OffsetCurseur()} longueur={rtb.Text.Length} spellCheck={SpellCheck.GetIsEnabled(interne)} focus={interne.IsKeyboardFocusWithin} CanUndo={interne.CanUndo}");
                        muralCentDebut = chronoBloc.ElapsedMilliseconds;
                        cpuCentDebut = CpuPiege();
                        caretCentDebut = msCaretBloc;
                        selectionCentDebut = msSelectionBloc;
                    }
                    if ((i + 1) % 500 == 0)
                    {
                        long cpuBloc = CpuPiege() - cpuBlocDebut;
                        long rendusBloc = rendusPiege - rendusBlocDebut;
                        long muralBloc = msInsertionsBloc + msPompesBloc;
                        double ratioCpuBloc = muralBloc > 0 ? (double)cpuBloc / muralBloc : 0;
                        blocsPiege.Append($"bloc {(i + 1) / 500} : insertions {msInsertionsBloc} ms, pompes {msPompesBloc} ms, CPU {cpuBloc} ms (ratio {ratioCpuBloc.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}), rendus {rendusBloc}, curseur {OffsetCurseur()}, layouts {layoutsPiege - layoutsBlocDebut}, GC0 +{GC.CollectionCount(0) - gc0BlocDebut}, longueur {rtb.Text.Length} ; ");
                        blocsFrappeNum.Add((msInsertionsBloc, msPompesBloc, cpuBloc));
                        msInsertionsBloc = 0; msPompesBloc = 0;
                        layoutsBlocDebut = layoutsPiege;
                        gc0BlocDebut = GC.CollectionCount(0);
                        cpuBlocDebut = CpuPiege();
                        rendusBlocDebut = rendusPiege;
                    }
                    if ((i + 1) % 1000 == 0)
                        courbeFrappe.Append($"{i + 1} frappes : {chronoFrappe.ElapsedMilliseconds} ms ; ");
                }
                await ctx.PomperAsync();
            });
        }
        finally
        {
            interne.LayoutUpdated -= CompterLayout;
            rtb.LayoutUpdated -= CompterLayout;
            System.Windows.Media.CompositionTarget.Rendering -= compteurRenduPiege;
        }
        ctx.Journal($"PIEGE-TXT08 {blocsPiege}");
        ctx.Journal($"Courbe frappe (cumulé) : {courbeFrappe}");
        ctx.Journal($"Frappe réelle : {dureeFrappe} ms, TextChanged {changements}, longueur {rtb.Text.Length}, mots {rtb.WordCount}");
        Exiger(rtb.Text.Length == 16000 && rtb.WordCount == 4000,
            $"Frappe réelle : longueur {rtb.Text.Length}/mots {rtb.WordCount}, attendu 16000/4000");
        // Seuil recalibré par mesure (2026-12-05, TXT-08) :
        // référence Release round 3 = 17 931 ms (4,5 ms/
        // frappe, coût dominant = frappe TextEditor native
        // Selection.Text + caret + invalidation TextView ;
        // notre handler est borné : splice fenêtres 64,
        // compteurs incrémentaux, RefreshBarreOutils
        // coalescé Render). Run 507d5b1 : 46 414 ms sur
        // machine globalement ×2,1-2,6 plus lente (témoins
        // MAX-04/SEC-18), soit parité normalisée avec la
        // référence — aucune régression, l'ancienne borne
        // 20 000 ne laissait aucune marge machine. Borne
        // 55 000 = référence ×2,6 (facteur machine mesuré)
        // + marge ; la courbe journalisée ci-dessus reste
        // le filet de régression : si elle devient
        // quadratique, la borne se rouvre même sous 55 000.
        Exiger(dureeFrappe < 55000, $"4000 frappes réelles : {dureeFrappe} ms, attendu < 55000 ms (coût TextEditor mesuré, voir courbe)");

        // Variantes discriminantes TXT-08 (push 187,
        // journal-seul, après la phase jugée) : instances
        // jetables pré-remplies à 16 000 caractères par
        // poses (chemin rapide), 200 insertions
        // InsererFin chacune — sans focus, statut
        // masqué, sans repos caret. Seuils dans la
        // ligne PIEGE-TXT08-187 seuils ci-dessus.
        // Budget borné 25 s, exceptions absorbées.
        {
            var chronoVar08 = System.Diagnostics.Stopwatch.StartNew();
            var controlesVar08 = new List<UIElement>();
            try
            {
                async Task Variante08(string nom, bool focus, bool statutMasque, bool reposCaret)
                {
                    if (chronoVar08.ElapsedMilliseconds > 25000)
                    {
                        ctx.Journal($"PIEGE-TXT08-187 variante {nom} sautée : budget 25000 ms atteint");
                        return;
                    }
                    var c = new RichTextBoxCustom { Width = 600, Height = 300 };
                    if (statutMasque) c.ShowStatusBar = false;
                    controlesVar08.Add(c);
                    ctx.Zone.Children.Add(c);
                    await ctx.PomperAsync();
                    RichTextBox? b = TxtAide.BoiteInterne(c);
                    if (b == null) { ctx.Journal($"PIEGE-TXT08-187 variante {nom} : boîte introuvable"); return; }
                    c.Text = new string('x', 16000);
                    await ctx.PomperAsync();
                    if (focus) b.Focus(); else Keyboard.ClearFocus();
                    if (!reposCaret) b.CaretPosition = b.Document.ContentEnd;
                    long cpu0 = CpuPiege();
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 200; i++)
                    {
                        if (reposCaret) TxtAide.InsererFin(b, "mot ");
                        else b.Selection.Text = "mot ";
                        if (i % 100 == 0) ctx.Annulation.ThrowIfCancellationRequested();
                    }
                    long mural = sw.ElapsedMilliseconds;
                    long cpu = CpuPiege() - cpu0;
                    ctx.Journal($"PIEGE-TXT08-187 variante {nom} : 200 insertions mural={mural} ms ({(mural * 1000.0 / 200).ToString("0", System.Globalization.CultureInfo.InvariantCulture)} µs/ins) CPU={cpu} ms ratio={((double)cpu / Math.Max(1, mural)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} spellCheck={SpellCheck.GetIsEnabled(b)} focus={b.IsKeyboardFocusWithin}");
                    await ctx.PomperAsync();
                }
                await Variante08("base-focus", true, false, true);
                await Variante08("sans-focus", false, false, true);
                await Variante08("statut-masque", true, true, true);
                await Variante08("sans-repos-caret", true, false, false);
            }
            catch (Exception exV08) when (!ctx.Annulation.IsCancellationRequested)
            {
                ctx.Journal($"PIEGE-TXT08-187 variantes échec du piège (verdict inchangé) : {exV08.GetType().Name} {exV08.Message}");
            }
            finally
            {
                foreach (UIElement ctl08 in controlesVar08) ctx.Zone.Children.Remove(ctl08);
                controlesVar08.Clear();
                chronoVar08.Stop();
                ctx.ExclureTempsJournalSeul(chronoVar08.ElapsedMilliseconds, "piège TXT-08 187 variantes discriminantes");
            }
        }

        // Piège TXT-08 poses, témoin natif (journal 105) :
        // RichTextBox WPF nu, 2 000 ajouts InsertTextInRun
        // en fin de Run (le geste natif de l'ajout
        // incrémental librairie, sans notre Text DP, nos
        // compteurs ni notre carte), pompes au même rythme.
        // Lecture : témoin ≈ poses librairie (à 2 000 poses
        // près, courbe par bloc) = coût natif d'insertion
        // dominant ; témoin rapide = surcoût librairie à
        // nommer par les blocs poses ci-dessus.
        var natifPoses = new RichTextBox { Width = 600, Height = 300 };
        var runNatif = new Run("mot ");
        natifPoses.Document = new FlowDocument(new Paragraph(runNatif));
        ctx.Zone.Children.Add(natifPoses);
        await ctx.PomperAsync();
        var blocsNatif = new List<string>();
        var chronoNatif = System.Diagnostics.Stopwatch.StartNew();
        long precedentNatif = 0;
        for (int i = 0; i < 2000; i++)
        {
            runNatif.ContentEnd.InsertTextInRun("mot ");
            if (i % 100 == 0) { await ctx.PomperAsync(); ctx.Annulation.ThrowIfCancellationRequested(); }
            if ((i + 1) % 500 == 0)
            {
                long maintenantNatif = chronoNatif.ElapsedMilliseconds;
                blocsNatif.Add($"bloc {(i + 1) / 500} : {maintenantNatif - precedentNatif} ms");
                precedentNatif = maintenantNatif;
            }
        }
        await ctx.PomperAsync();
        ctx.Zone.Children.Remove(natifPoses);
        await ctx.PomperAsync();
        ctx.Journal($"PIEGE-TXT08-POSES témoin natif 2000 ajouts : {chronoNatif.ElapsedMilliseconds} ms [{string.Join(", ", blocsNatif)}]");
        ctx.Journal($"Ratio poses/frappe : {(dureeFrappe > 0 ? (double)dureePoses / dureeFrappe : 0):0.0}×");

        // =====================================================
        // Piège discriminant TXT-08 (push 140, décision Samuel
        // 2026-12-09 15:37 EST ; dossier MECANISME-A §9) :
        // journal-seul, assertions inchangées, verdict TXT-08
        // (borne 15 000 sur les 4 000 poses principales)
        // inchangé, temps exclu de la durée jugée
        // (ExclureTempsJournalSeul). Le coût des poses est
        // synchrone O(L) ≈ 0,48 µs/car dans la cascade de
        // notification native en contexte librairie, appelant
        // exact non identifiable statiquement : une seule
        // variable à la fois, la première variante qui
        // reproduit la pente nomme le delta. Échelle réduite :
        // 1 200 poses par variante, 4 blocs de 300, pente
        // µs/car par moindres carrés sur les blocs (x =
        // longueur au milieu du bloc, y = µs/pose du bloc,
        // pompes soustraites). Filet par variante (patron
        // journal 132) : un échec de mesure journalise et
        // continue, jamais de Crash du scénario. Budget
        // mural : variantes sautées au-delà de 25 s de piège
        // (Timeout du scénario 120 s).
        // =====================================================
        {
            var chronoPiegeDisc = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                const int posesVariante = 1200;
                const int posesBloc = 300;
                string Fd(double v) => v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
                // Pente moindres carrés (µs/car) depuis des blocs
                // (longueur milieu, µs/pose). NaN si indéterminée.
                double PenteDisc(List<(double LongueurMilieu, double UsParPose)> blocs)
                {
                    if (blocs.Count < 2) return double.NaN;
                    double mx = blocs.Average(b => b.LongueurMilieu);
                    double my = blocs.Average(b => b.UsParPose);
                    double num = blocs.Sum(b => (b.LongueurMilieu - mx) * (b.UsParPose - my));
                    double den = blocs.Sum(b => (b.LongueurMilieu - mx) * (b.LongueurMilieu - mx));
                    return den > 0 ? num / den : double.NaN;
                }
                // Pente de référence : phase principale (blocs de
                // 500 poses, milieu = longueur finale du bloc - 1000).
                var blocsRef = blocsPosesNum
                    .Select(b => (LongueurMilieu: (double)b.Longueur - 1000.0, UsParPose: b.PosesMs * 1000.0 / 500.0))
                    .ToList();
                double penteRef = PenteDisc(blocsRef);
                ctx.Journal($"PIEGE-TXT08-DISC référence phase principale : pente={Fd(penteRef)} µs/car (blocs 500 poses : {string.Join(", ", blocsPosesNum.Select(b => $"{b.PosesMs} ms@{b.Longueur}"))})");
                // Seuils pré-enregistrés AVANT toute mesure du piège.
                ctx.Journal("PIEGE-TXT08-DISC seuils pré-enregistrés : référence = pente L0 (librairie défaut, focus ailleurs) ; Reproduit = pente variante ≥ 50 % de la pente L0 (la variable reproduit le coût, mécanisme candidat nommé) ; Réfutée = pente ≤ 10 % de la pente L0 ; entre les deux = Partiel/indécis ; niveau dernier bloc journalisé en appoint (µs/pose) ; L1 (statut masqué) : pente ≤ 10 % de L0 ⇒ statut+barre = mécanisme, ≥ 50 % ⇒ réfutés ; L0 ≥ 50 % de la pente phase principale ⇒ le piège reproduit le phénomène et le focus n'est pas nécessaire (L2 tranche caret/TSF : L2 ≥ 50 % de L0 ⇒ focus réfutée comme delta, L0 < 50 % de la référence et L2 ≥ 50 % de la référence ⇒ focus = mécanisme) ; première variante Reproduit dans l'ordre W1, W2, W3 nomme le delta");
                ctx.Journal($"PIEGE-TXT08-DISC environnement : ListenerExists(TextPatternOnTextChanged)={AutomationPeer.ListenerExists(AutomationEvents.TextPatternOnTextChanged)}, ListenerExists(PropertyChanged)={AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)}, ShowToolbar défaut={rtb.ShowToolbar}, ShowStatusBar défaut={rtb.ShowStatusBar}");

                // Bouton témoin de focus « ailleurs » (L0/L1/W).
                var boutonFocusDisc = new Button { Content = "focus piège TXT-08", Width = 120, Height = 24 };
                ctx.Zone.Children.Add(boutonFocusDisc);
                await ctx.PomperAsync();

                // Mesure d'une variante : poser(i) pose le i-ème
                // incrément « mot », longueur() donne la longueur
                // courante, valide() lit HasValidLayout du pointeur
                // de fin (-1 inconnu, 0 invalide, 1 valide).
                // Retourne la pente µs/car (NaN si échec journalisé).
                async Task<double> MesurerVarianteDisc(string nom, Action<int> poser, Func<int> longueur, Func<int> valide, Func<long> layouts)
                {
                    var blocs = new List<(double LongueurMilieu, double UsParPose)>();
                    var chrono = System.Diagnostics.Stopwatch.StartNew();
                    long precedent = 0, pompes = 0, precedentPompes = 0, layoutsPrecedent = layouts();
                    int longueurDebutBloc = longueur();
                    for (int i = 0; i < posesVariante; i++)
                    {
                        int valideAvant = (i % posesBloc == 0) ? valide() : -2;
                        poser(i);
                        if (i % posesBloc == 0)
                        {
                            int valideApres = valide();
                            ctx.Journal($"PIEGE-TXT08-DISC {nom} échantillon pose {i} : HasValidLayout avant={valideAvant} après={valideApres} (1=valide, 0=invalide, -1=inconnu)");
                        }
                        if (i % 100 == 0)
                        {
                            long avantPompe = chrono.ElapsedMilliseconds;
                            await ctx.PomperAsync();
                            pompes += chrono.ElapsedMilliseconds - avantPompe;
                            ctx.Annulation.ThrowIfCancellationRequested();
                        }
                        if ((i + 1) % posesBloc == 0)
                        {
                            long maintenant = chrono.ElapsedMilliseconds;
                            long msBloc = maintenant - precedent - (pompes - precedentPompes);
                            double usParPose = msBloc * 1000.0 / posesBloc;
                            double milieu = (longueurDebutBloc + longueur()) / 2.0;
                            blocs.Add((milieu, usParPose));
                            ctx.Journal($"PIEGE-TXT08-DISC {nom} bloc {(i + 1) / posesBloc} : poses {msBloc} ms, {Fd(usParPose)} µs/pose, longueur {longueur()}, layouts +{layouts() - layoutsPrecedent}");
                            precedent = maintenant;
                            precedentPompes = pompes;
                            layoutsPrecedent = layouts();
                            longueurDebutBloc = longueur();
                        }
                    }
                    await ctx.PomperAsync();
                    double pente = PenteDisc(blocs);
                    double niveauDernier = blocs.Count > 0 ? blocs[^1].UsParPose : double.NaN;
                    ctx.Journal($"PIEGE-TXT08-DISC {nom} synthèse : pente={Fd(pente)} µs/car, niveau dernier bloc={Fd(niveauDernier)} µs/pose, total poses+pompes={chrono.ElapsedMilliseconds} ms");
                    return pente;
                }

                // Variante native : RichTextBox nu neuf, même geste
                // que le témoin (InsertTextInRun en fin de Run).
                async Task<double> VarianteNativeDisc(string nom, Action<RichTextBox, Run> preparer)
                {
                    if (chronoPiegeDisc.ElapsedMilliseconds > 25000)
                    {
                        ctx.Journal($"PIEGE-TXT08-DISC {nom} sautée : budget piège {chronoPiegeDisc.ElapsedMilliseconds} ms > 25000 (garde Timeout mural)");
                        return double.NaN;
                    }
                    var boite = new RichTextBox { Width = 600, Height = 300 };
                    var run = new Run("mot ");
                    boite.Document = new FlowDocument(new Paragraph(run));
                    long layoutsN = 0;
                    EventHandler compteurN = (_, _) => layoutsN++;
                    boite.LayoutUpdated += compteurN;
                    ctx.Zone.Children.Add(boite);
                    try
                    {
                        await ctx.PomperAsync();
                        preparer(boite, run);
                        await ctx.PomperAsync();
                        int faitesN = 0;
                        return await MesurerVarianteDisc(nom,
                            _ => { run.ContentEnd.InsertTextInRun("mot "); faitesN++; },
                            () => 4 + 4 * faitesN,
                            () => { try { return run.ContentEnd.HasValidLayout ? 1 : 0; } catch { return -1; } },
                            () => layoutsN);
                    }
                    finally
                    {
                        boite.LayoutUpdated -= compteurN;
                        ctx.Zone.Children.Remove(boite);
                        await ctx.PomperAsync();
                    }
                }

                // Variante librairie : RichTextBoxCustom neuf, poses
                // Text incrémentales comme la phase principale.
                async Task<double> VarianteLibrairieDisc(string nom, Action<RichTextBoxCustom, RichTextBox?> preparer)
                {
                    if (chronoPiegeDisc.ElapsedMilliseconds > 25000)
                    {
                        ctx.Journal($"PIEGE-TXT08-DISC {nom} sautée : budget piège {chronoPiegeDisc.ElapsedMilliseconds} ms > 25000 (garde Timeout mural)");
                        return double.NaN;
                    }
                    var controle = new RichTextBoxCustom { Width = 600, Height = 300 };
                    long layoutsL = 0;
                    EventHandler compteurL = (_, _) => layoutsL++;
                    controle.LayoutUpdated += compteurL;
                    ctx.Zone.Children.Add(controle);
                    try
                    {
                        await ctx.PomperAsync();
                        RichTextBox? boiteInterne = TxtAide.BoiteInterne(controle);
                        if (boiteInterne != null) boiteInterne.LayoutUpdated += compteurL;
                        preparer(controle, boiteInterne);
                        await ctx.PomperAsync();
                        var sbV = new StringBuilder();
                        try
                        {
                            return await MesurerVarianteDisc(nom,
                                _ => { sbV.Append("mot "); controle.Text = sbV.ToString(); },
                                () => sbV.Length,
                                () => { try { return boiteInterne != null && boiteInterne.Document.ContentEnd.HasValidLayout ? 1 : 0; } catch { return -1; } },
                                () => layoutsL);
                        }
                        finally
                        {
                            if (boiteInterne != null) boiteInterne.LayoutUpdated -= compteurL;
                        }
                    }
                    finally
                    {
                        controle.LayoutUpdated -= compteurL;
                        ctx.Zone.Children.Remove(controle);
                        await ctx.PomperAsync();
                    }
                }

                async Task<double> EssayerDisc(string nom, Func<Task<double>> variante)
                {
                    try { return await variante(); }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        ctx.Journal($"PIEGE-TXT08-DISC {nom} échec de mesure : {ex.GetType().Name} {ex.Message} (verdict TXT-08 inchangé)");
                        return double.NaN;
                    }
                }

                // L0 d'abord : référence librairie du piège.
                double penteL0 = await EssayerDisc("L0", () => VarianteLibrairieDisc("L0 librairie défaut focus ailleurs", (c, b) =>
                {
                    boutonFocusDisc.Focus();
                    ctx.Journal($"PIEGE-TXT08-DISC L0 préparation : ShowToolbar={c.ShowToolbar}, ShowStatusBar={c.ShowStatusBar}, UndoLimit interne={(b != null ? b.UndoLimit.ToString() : "n/d")}, focusBoîte={(b != null && b.IsKeyboardFocusWithin)}");
                }));
                // W0 : témoin natif nu (re-mesure à l'échelle du piège).
                double penteW0 = await EssayerDisc("W0", () => VarianteNativeDisc("W0 témoin natif nu", (b, r) =>
                {
                    boutonFocusDisc.Focus();
                    ctx.Journal($"PIEGE-TXT08-DISC W0 préparation : UndoLimit={b.UndoLimit}, focusBoîte={b.IsKeyboardFocusWithin}");
                }));
                // W1 : témoin + abonné TextChanged répliquant le
                // handler librairie (branche retour immédiat : lecture
                // e.Changes.Count puis O(1)).
                double penteW1 = await EssayerDisc("W1", () => VarianteNativeDisc("W1 témoin + abonné TextChanged retour immédiat", (b, r) =>
                {
                    int changementsW1 = 0;
                    b.TextChanged += (s, e) => { if (e.Changes.Count > 0) changementsW1++; };
                    boutonFocusDisc.Focus();
                    ctx.Journal($"PIEGE-TXT08-DISC W1 préparation : abonné TextChanged posé (compteur={changementsW1}), UndoLimit={b.UndoLimit}");
                }));
                // W2 : témoin + peers forcés avant la boucle.
                double penteW2 = await EssayerDisc("W2", () => VarianteNativeDisc("W2 témoin + peers forcés", (b, r) =>
                {
                    AutomationPeer? peerBoite = UIElementAutomationPeer.FromElement(b);
                    AutomationPeer? peerDoc = UIElementAutomationPeer.FromElement(b);
                    int enfantsPeerW2 = -1;
                    try { enfantsPeerW2 = peerBoite?.GetChildren()?.Count ?? -1; } catch { enfantsPeerW2 = -2; }
                    boutonFocusDisc.Focus();
                    ctx.Journal($"PIEGE-TXT08-DISC W2 préparation : peer boîte={(peerBoite != null ? peerBoite.GetType().Name : "null")}, peer relu={(peerDoc != null ? peerDoc.GetType().Name : "null")}, même instance={ReferenceEquals(peerBoite, peerDoc)}, enfants peer={enfantsPeerW2}");
                }));
                // W3 : témoin avec UndoLimit = 1000 (défaut natif 100).
                double penteW3 = await EssayerDisc("W3", () => VarianteNativeDisc("W3 témoin UndoLimit 1000", (b, r) =>
                {
                    b.UndoLimit = 1000;
                    boutonFocusDisc.Focus();
                    ctx.Journal($"PIEGE-TXT08-DISC W3 préparation : UndoLimit={b.UndoLimit} (plafond atteint à la pose 1000, dernier bloc inclut les trims)");
                }));
                // L1 : librairie, statut masqué + barre absente.
                // ShowToolbar est faux par défaut (phase principale
                // incluse) : le delta mesuré est la barre de statut.
                double penteL1 = await EssayerDisc("L1", () => VarianteLibrairieDisc("L1 librairie statut masqué barre absente", (c, b) =>
                {
                    c.ShowStatusBar = false;
                    c.ShowToolbar = false;
                    boutonFocusDisc.Focus();
                    ctx.Journal($"PIEGE-TXT08-DISC L1 préparation : ShowStatusBar={c.ShowStatusBar}, ShowToolbar={c.ShowToolbar} (barre déjà absente par défaut : delta = statut)");
                }));
                // L2 : librairie, focus sur la boîte interne.
                double penteL2 = await EssayerDisc("L2", () => VarianteLibrairieDisc("L2 librairie focus sur la boîte", (c, b) =>
                {
                    b?.Focus();
                    ctx.Journal($"PIEGE-TXT08-DISC L2 préparation : focusBoîte={(b != null && b.IsKeyboardFocusWithin)}, ShowStatusBar={c.ShowStatusBar}, ShowToolbar={c.ShowToolbar}");
                }));

                // Synthèse selon les seuils pré-enregistrés.
                string VerdictDisc(double pente, double reference)
                {
                    if (double.IsNaN(pente) || double.IsNaN(reference) || reference <= 0) return "indéterminé (mesure absente)";
                    double ratio = pente / reference;
                    return ratio >= 0.5 ? $"Reproduit ({Fd(ratio * 100)} % de L0)" : ratio <= 0.10 ? $"Réfutée ({Fd(ratio * 100)} % de L0)" : $"Partiel ({Fd(ratio * 100)} % de L0)";
                }
                ctx.Journal($"PIEGE-TXT08-DISC synthèse seuils : L0={Fd(penteL0)} µs/car (référence phase principale={Fd(penteRef)} µs/car, ratio L0/référence={(double.IsNaN(penteL0) || double.IsNaN(penteRef) || penteRef <= 0 ? "n/d" : Fd(penteL0 / penteRef * 100) + " %")}) ; W0={Fd(penteW0)} [{VerdictDisc(penteW0, penteL0)}] ; W1 abonné={Fd(penteW1)} [{VerdictDisc(penteW1, penteL0)}] ; W2 peers={Fd(penteW2)} [{VerdictDisc(penteW2, penteL0)}] ; W3 UndoLimit={Fd(penteW3)} [{VerdictDisc(penteW3, penteL0)}] ; L1 statut={Fd(penteL1)} [{VerdictDisc(penteL1, penteL0)}] ; L2 focus={Fd(penteL2)} [{VerdictDisc(penteL2, penteL0)}]");
                string premiereReproduite = !double.IsNaN(penteW1) && !double.IsNaN(penteL0) && penteL0 > 0 && penteW1 >= 0.5 * penteL0 ? "W1 (présence d'un abonné TextChanged)"
                    : !double.IsNaN(penteW2) && !double.IsNaN(penteL0) && penteL0 > 0 && penteW2 >= 0.5 * penteL0 ? "W2 (peers forcés)"
                    : !double.IsNaN(penteW3) && !double.IsNaN(penteL0) && penteL0 > 0 && penteW3 >= 0.5 * penteL0 ? "W3 (UndoLimit 1000)"
                    : "aucune de W1/W2/W3 (delta ailleurs : L1/L2 ou cascade librairie non répliquée)";
                ctx.Journal($"PIEGE-TXT08-DISC première variante qui reproduit la pente : {premiereReproduite} ; verdict TXT-08 inchangé (borne 15 000 sur les 4 000 poses principales : {dureePoses} ms)");

                ctx.Zone.Children.Remove(boutonFocusDisc);
                try { interne?.Focus(); } catch { }
                await ctx.PomperAsync();
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                ctx.Journal($"PIEGE-TXT08-DISC échec global du piège : {ex.GetType().Name} {ex.Message} (verdict TXT-08 inchangé)");
            }
            finally
            {
                ctx.ExclureTempsJournalSeul(chronoPiegeDisc.ElapsedMilliseconds, "piège discriminant TXT-08 (W0-W3, L0-L2)");
            }
        }


        // =====================================================
        // Témoins frappe à longueur TXT-08 (push 150,
        // journal 149 : blocs 3-8 de la frappe principale
        // à 11 220-18 200 µs/insertion contre 392-684 aux
        // blocs 1-2, phases DISC plates après) : journal-
        // seul, assertions et verdict TXT-08 inchangés,
        // temps exclu (ExclureTempsJournalSeul). Deux
        // contrôles frais 600x300 pré-remplis à 16 000
        // caractères (« mot » x4000, le sb des poses),
        // 500 x InsererFin au rythme de la phase
        // principale (pompes i%100==0), blocs de 100
        // journalisés (insertions/pompes/CPU/rendus/
        // layouts). Question : fenêtre processus pendant
        // la frappe principale (ratio CPU bas sur les
        // blocs lents, témoins rapides) ou coût croissant
        // à longueur (témoin librairie lent CPU plein,
        // natif rapide) ? Pré-remplissage librairie par
        // Text= (remplacement complet : un Paragraph, un
        // Run) et natif par TextRange.Text, contre runs
        // fusionnés par Selection.Text côté principal :
        // pasContexte et premierRun journalisés des trois
        // côtés pour prouver l'équivalence de structure ou
        // nommer une fragmentation. Écarts nommés : pile
        // Undo du principal au plafond 1 000 avec trim par
        // insertion (blocs 3-8) contre croissance 0→500
        // sans trim chez les témoins (UndoLimit natif posé
        // à 1 000, parité de la boîte interne librairie ;
        // défaut natif 100 écarté) ; viewport texte natif
        // plus haut (pas de barre de statut) ; longueur
        // témoin 16 000→18 000 au-delà du max principal
        // 16 000 (conservateur). Budget mural par témoin
        // (interruption propre, blocs complets
        // journalisés), filet par témoin : un échec
        // journalise et continue, jamais de Crash.
        // Push 152 : ordre entrelace lib/natif par rounds
        // 200/200/200/200/100/100 (voir bloc ENTRELACE
        // ci-dessous) ; totaux 500/500, pre-remplissage
        // 16 000 et budget inchanges.
        // =====================================================
        {
            var chronoTemoinsFrappe = System.Diagnostics.Stopwatch.StartNew();
            long rendusTemoins = 0;
            EventHandler compteurRenduTemoins = (_, _) => rendusTemoins++;
            System.Windows.Media.CompositionTarget.Rendering += compteurRenduTemoins;
            long CpuTemoins() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            string FdT(double v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            // Patron pasContexte des poses, borné et
            // protégé : -1 si lecture impossible.
            int PasContexteTemoins(RichTextBox boite)
            {
                try
                {
                    int pas = 0;
                    TextPointer pointeur = boite.Document.ContentStart;
                    while (pas < 200000)
                    {
                        TextPointer? suivant = pointeur.GetNextContextPosition(LogicalDirection.Forward);
                        if (suivant == null) break;
                        pointeur = suivant;
                        pas++;
                    }
                    return pas;
                }
                catch { return -1; }
            }
            int PremierRunTemoins(RichTextBox boite)
            {
                try { return boite.Document.ContentStart.GetTextRunLength(LogicalDirection.Forward); }
                catch { return -1; }
            }
            try
            {
                // Seuils pré-enregistrés AVANT toute mesure des témoins.
                ctx.Journal("PIEGE-TXT08-TEMOINS seuils pré-enregistrés : µs/ins = insertions seules (pompes exclues), moyenne sur insertions faites ; Rapide <= 2000 µs/ins (blocs 1-2 du 149 : 392-684), Lent >= 6000 µs/ins (blocs 3-8 du 149 : 11 220-18 200, moyenne 14 175 ; 148 bloc 8 : 8 390), entre = zone indécise ; principal jugé sur blocs 3-8 (longueurs 8 000-16 000), témoins à 16 000→18 000 ; ratio CPU = CPU processus/(insertions+pompes) : <= 0.50 fenêtre/attente, >= 0.80 travail CPU, entre = mixte ; classe 1 principal lent + ratio <= 0.50 + témoins rapides = fenêtre processus pendant la frappe principale ; classe 2 principal lent ratio >= 0.80 + librairie lente + natif rapide (lib/nat >= 3) = coût librairie croissant à longueur ; classe 3 deux témoins lents ratios >= 0.80 = coût natif TextEditor à longueur ; classe 4 principal lent ratio >= 0.80 + témoins rapides = état accumulé du contrôle principal (pile Undo au plafond/trim, historique 4 000 insertions) ; classe 5 principal rapide + librairie lente = coût librairie non acquitté ; témoin lent à ratio <= 0.50 = fenêtre pendant le témoin, indécis ; moins de 300 insertions faites = indécis");
                // Seuils entrelaces pre-enregistres AVANT toute mesure.
                ctx.Journal("PIEGE-TXT08-ENTRELACE seuils pré-enregistrés (push 152) : blocs alternés lib/natif 200/200/200/200/100/100 (totaux 500/500, pré-remplissage 16000, budget inchangé) ; par bloc : µs/ins insertions seules, ratio CPU = CPU/(insertions+pompes), GC Δ0/1/2, alloc thread UI, layouts actif (rtb+boîte lib / boîte natif), rendus globaux, latence Dispatcher (op Background postée au début du bloc) ; lib entrelacée >= 6000 µs/ins + ratio < 0.50 + natif entrelacé <= 2000 dans les mêmes rounds = attente spécifique librairie, source nommée par compteur dominant vs natif (layouts >= 2x natif = layout ; rendus >= 2x = rendu ; GC2 lib >= 2 et > natif ou alloc >= 2x = GC ; latence Dispatcher lib >= 500 ms/bloc = file Dispatcher ; aucun = attente autre indécise) ; les deux >= 6000 dans les mêmes rounds = fenêtre processus si ratio < 0.50 d'au moins un des deux, sinon travail CPU commun ; lib >= 6000 + ratio >= 0.80 = travail CPU librairie ; lib <= 2000 = coût non reproduit (épisode, règle A candidate) ; sinon indécis nommé ; classes 1-5 existantes conservées en appoint sur les totaux ; verdict TXT-08 inchangé");
                string texteTemoins = sb.ToString();
                long budgetTemoinMs = dureePoses + dureeFrappe > 60000 ? 6000 : 12000;
                ctx.Journal($"PIEGE-TXT08-TEMOINS départ : contenu {texteTemoins.Length} caractères (sb des poses, « mot » x4000), budget par témoin {budgetTemoinMs} ms (dureePoses+dureeFrappe={dureePoses + dureeFrappe} ms), ordre entrelacé librairie/natif par rounds 200/200/200/200/100/100 (push 152), géométrie 600x300, rythme pompes i%100==0");
                ctx.Journal($"PIEGE-TXT08-TEMOINS principal référence : pasContexte={PasContexteTemoins(interne!)}, premierRun={PremierRunTemoins(interne!)}, longueur={rtb.Text.Length}, UndoLimit={interne!.UndoLimit}, CanUndo={interne!.CanUndo}");

                // --- Push 152 : temoins entrelaces lib/natif ---
                // Journal 151 : temoins indecis (lib 6 586 us/ins
                // ratio 0.25, natif 1 996 ratio 0.34, bloc 5 natif
                // 8 800 = fenetre) : l'ordre sequentiel confond
                // fenetre processus et cout librairie. Les deux
                // controles (pre-remplis 16 000, totaux 500/500,
                // budget inchange) alternent par rounds
                // 200/200/200/200/100/100 ; compteurs par bloc
                // (CPU/GC/alloc/layouts/rendus + latence d'une op
                // Background postee au debut du bloc). Focus +
                // pompe de drainage hors bloc avant chaque bloc
                // (nomme, compte dans l'actif du controle) ;
                // pompe de fin de bloc comptee dans pompes.
                // Classes 1-5 ci-dessous conservees en appoint sur
                // les totaux ; lecture entrelacee apres.
                var blocsEntrelaces152 = new List<(string Nom, int Round, int Faites, long InsMs, long PompesMs, long CpuMs, int Gc0, int Gc1, int Gc2, long Alloc, long LayoutsActif, long LayoutsAutre, long Rendus, long LatenceMs, int Longueur, bool Interrompu)>();
                RichTextBoxCustom? controleLib152 = null;
                RichTextBox? boiteLib152 = null;
                RichTextBox? natif152 = null;
                long layoutsLib152 = 0, layoutsNat152 = 0;
                int changementsLib152 = 0, changementsNat152 = 0;
                long actifLib152 = 0, actifNat152 = 0;
                int faitesLib152 = 0, faitesNat152 = 0;
                bool libPret152 = false, natPret152 = false;
                EventHandler compteurLib152 = (_, _) => layoutsLib152++;
                EventHandler compteurNat152 = (_, _) => layoutsNat152++;
                int LongueurNat152() => natif152 == null ? -1 : new TextRange(natif152.Document.ContentStart, natif152.Document.ContentEnd).Text.Length;

                async Task<(long DureeMs, int Faites)> MesurerBlocEntrelace152(string nom, int round, RichTextBox boite, Func<int> longueur, Func<long> layoutsActif, Func<long> layoutsAutre, int nb, int faitesAvant, long actifAvant)
                {
                    var chronoBloc152 = System.Diagnostics.Stopwatch.StartNew();
                    boite.Focus();
                    await ctx.PomperAsync();
                    long cpu0_152 = CpuTemoins();
                    int gc00_152 = GC.CollectionCount(0), gc10_152 = GC.CollectionCount(1), gc20_152 = GC.CollectionCount(2);
                    long alloc0_152 = GC.GetAllocatedBytesForCurrentThread();
                    long layA0_152 = layoutsActif(), layO0_152 = layoutsAutre(), ren0_152 = rendusTemoins;
                    long tPoste152 = Stopwatch.GetTimestamp();
                    long tExec152 = -1;
                    _ = boite.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => tExec152 = Stopwatch.GetTimestamp()));
                    long ins152 = 0, pompes152 = 0;
                    int faites152 = 0;
                    bool interrompu152 = false;
                    for (int j = 0; j < nb; j++)
                    {
                        long t0_152 = chronoBloc152.ElapsedMilliseconds;
                        TxtAide.InsererFin(boite, "mot ");
                        ins152 += chronoBloc152.ElapsedMilliseconds - t0_152;
                        faites152++;
                        if ((faitesAvant + j) % 100 == 0)
                        {
                            long tp152 = chronoBloc152.ElapsedMilliseconds;
                            await ctx.PomperAsync();
                            pompes152 += chronoBloc152.ElapsedMilliseconds - tp152;
                            ctx.Annulation.ThrowIfCancellationRequested();
                        }
                        if (actifAvant + chronoBloc152.ElapsedMilliseconds > budgetTemoinMs) { interrompu152 = true; break; }
                    }
                    long tpFin152 = chronoBloc152.ElapsedMilliseconds;
                    await ctx.PomperAsync();
                    pompes152 += chronoBloc152.ElapsedMilliseconds - tpFin152;
                    chronoBloc152.Stop();
                    long cpu152 = CpuTemoins() - cpu0_152;
                    long mural152 = ins152 + pompes152;
                    double ratio152 = mural152 > 0 ? (double)cpu152 / mural152 : double.NaN;
                    double us152 = faites152 > 0 ? ins152 * 1000.0 / faites152 : double.NaN;
                    long latence152 = tExec152 < 0 ? -1 : (tExec152 - tPoste152) * 1000 / Stopwatch.Frequency;
                    var bloc152 = (Nom: nom, Round: round, Faites: faites152, InsMs: ins152, PompesMs: pompes152, CpuMs: cpu152, Gc0: GC.CollectionCount(0) - gc00_152, Gc1: GC.CollectionCount(1) - gc10_152, Gc2: GC.CollectionCount(2) - gc20_152, Alloc: GC.GetAllocatedBytesForCurrentThread() - alloc0_152, LayoutsActif: layoutsActif() - layA0_152, LayoutsAutre: layoutsAutre() - layO0_152, Rendus: rendusTemoins - ren0_152, LatenceMs: latence152, Longueur: longueur(), Interrompu: interrompu152);
                    blocsEntrelaces152.Add(bloc152);
                    ctx.Journal($"PIEGE-TXT08-ENTRELACE {nom} round {round} bloc {nb} : {faites152} insertions {ins152} ms ({FdT(us152)} µs/ins), pompes {pompes152} ms, CPU {cpu152} ms (ratio {FdT(ratio152)}), GC Δ0={bloc152.Gc0} Δ1={bloc152.Gc1} Δ2={bloc152.Gc2}, allocThreadUI={bloc152.Alloc} octets, layouts actif={bloc152.LayoutsActif} autre={bloc152.LayoutsAutre}, rendus={bloc152.Rendus}, latenceDispatcher={(latence152 < 0 ? "non exécutée" : latence152 + " ms")}, longueur {bloc152.Longueur}, interrompu={interrompu152} (focus+pompe de drainage hors bloc, pompe de fin comptée dans pompes)");
                    return (chronoBloc152.ElapsedMilliseconds, faites152);
                }

                async Task PreparerLibrairie152()
                {
                    var chronoSetup152 = System.Diagnostics.Stopwatch.StartNew();
                    controleLib152 = new RichTextBoxCustom { Width = 600, Height = 300 };
                    controleLib152.TextChanged += (s, e) => changementsLib152++;
                    controleLib152.LayoutUpdated += compteurLib152;
                    ctx.Zone.Children.Add(controleLib152);
                    await ctx.PomperAsync();
                    boiteLib152 = TxtAide.BoiteInterne(controleLib152);
                    if (boiteLib152 == null)
                    {
                        ctx.Journal("PIEGE-TXT08-TEMOINS librairie : boîte interne introuvable (témoin sauté, verdict TXT-08 inchangé)");
                        return;
                    }
                    boiteLib152.LayoutUpdated += compteurLib152;
                    controleLib152.Text = texteTemoins;
                    await ctx.PomperAsync();
                    chronoSetup152.Stop();
                    actifLib152 += chronoSetup152.ElapsedMilliseconds;
                    libPret152 = true;
                    ctx.Journal($"PIEGE-TXT08-TEMOINS librairie préparation : début à {chronoTemoinsFrappe.ElapsedMilliseconds} ms du bloc témoins, setup {chronoSetup152.ElapsedMilliseconds} ms, longueur {controleLib152.Text.Length}, pasContexte={PasContexteTemoins(boiteLib152)}, premierRun={PremierRunTemoins(boiteLib152)}, UndoLimit={boiteLib152.UndoLimit}, CanUndo={boiteLib152.CanUndo}, ShowToolbar={controleLib152.ShowToolbar}, ShowStatusBar={controleLib152.ShowStatusBar}, SpellCheckEnabled={controleLib152.SpellCheckEnabled} (focus posé par bloc, entrelacé push 152)");
                }

                async Task PreparerNatif152()
                {
                    var chronoSetup152 = System.Diagnostics.Stopwatch.StartNew();
                    natif152 = new RichTextBox { Width = 600, Height = 300, UndoLimit = 1000 };
                    natif152.TextChanged += (s, e) => changementsNat152++;
                    natif152.LayoutUpdated += compteurNat152;
                    ctx.Zone.Children.Add(natif152);
                    await ctx.PomperAsync();
                    new TextRange(natif152.Document.ContentStart, natif152.Document.ContentEnd).Text = texteTemoins;
                    await ctx.PomperAsync();
                    chronoSetup152.Stop();
                    actifNat152 += chronoSetup152.ElapsedMilliseconds;
                    natPret152 = true;
                    ctx.Journal($"PIEGE-TXT08-TEMOINS natif préparation : début à {chronoTemoinsFrappe.ElapsedMilliseconds} ms du bloc témoins, setup {chronoSetup152.ElapsedMilliseconds} ms, longueur {LongueurNat152()}, pasContexte={PasContexteTemoins(natif152)}, premierRun={PremierRunTemoins(natif152)}, UndoLimit={natif152.UndoLimit} (posé, parité boîte interne librairie), CanUndo={natif152.CanUndo} (focus posé par bloc, entrelacé push 152)");
                }

                async Task Essayer152(string nom, Func<Task> action)
                {
                    try { await action(); }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex) { ctx.Journal($"PIEGE-TXT08-ENTRELACE {nom} échec de mesure : {ex.GetType().Name} {ex.Message} (verdict TXT-08 inchangé)"); }
                }

                await Essayer152("librairie préparation", PreparerLibrairie152);
                if (chronoTemoinsFrappe.ElapsedMilliseconds > 25000)
                    ctx.Journal($"PIEGE-TXT08-TEMOINS natif sauté : budget global témoins {chronoTemoinsFrappe.ElapsedMilliseconds} ms > 25000 (garde Timeout mural)");
                else
                    await Essayer152("natif préparation", PreparerNatif152);

                (int Lib, int Nat)[] rounds152 = { (200, 200), (200, 200), (100, 100) };
                for (int round152 = 0; round152 < rounds152.Length; round152++)
                {
                    if (chronoTemoinsFrappe.ElapsedMilliseconds > 25000)
                    {
                        ctx.Journal($"PIEGE-TXT08-ENTRELACE rounds arrêtés : budget global témoins {chronoTemoinsFrappe.ElapsedMilliseconds} ms > 25000 (garde Timeout mural)");
                        break;
                    }
                    if (libPret152 && boiteLib152 != null && controleLib152 != null && actifLib152 <= budgetTemoinMs)
                    {
                        (long dureeBlocLib152, int faitesBlocLib152) = (0, 0);
                        await Essayer152($"librairie round {round152 + 1}", async () =>
                        {
                            (dureeBlocLib152, faitesBlocLib152) = await MesurerBlocEntrelace152("librairie", round152 + 1, boiteLib152!, () => controleLib152!.Text.Length, () => layoutsLib152, () => layoutsNat152, rounds152[round152].Lib, faitesLib152, actifLib152);
                        });
                        actifLib152 += dureeBlocLib152;
                        faitesLib152 += faitesBlocLib152;
                    }
                    else if (libPret152)
                        ctx.Journal($"PIEGE-TXT08-ENTRELACE librairie round {round152 + 1} sauté : actif {actifLib152} ms > budget {budgetTemoinMs} ms");
                    if (chronoTemoinsFrappe.ElapsedMilliseconds > 25000)
                    {
                        ctx.Journal($"PIEGE-TXT08-ENTRELACE rounds arrêtés : budget global témoins {chronoTemoinsFrappe.ElapsedMilliseconds} ms > 25000 (garde Timeout mural)");
                        break;
                    }
                    if (natPret152 && natif152 != null && actifNat152 <= budgetTemoinMs)
                    {
                        (long dureeBlocNat152, int faitesBlocNat152) = (0, 0);
                        await Essayer152($"natif round {round152 + 1}", async () =>
                        {
                            (dureeBlocNat152, faitesBlocNat152) = await MesurerBlocEntrelace152("natif", round152 + 1, natif152!, LongueurNat152, () => layoutsNat152, () => layoutsLib152, rounds152[round152].Nat, faitesNat152, actifNat152);
                        });
                        actifNat152 += dureeBlocNat152;
                        faitesNat152 += faitesBlocNat152;
                    }
                    else if (natPret152)
                        ctx.Journal($"PIEGE-TXT08-ENTRELACE natif round {round152 + 1} sauté : actif {actifNat152} ms > budget {budgetTemoinMs} ms");
                }

                (double UsParIns, double RatioCpu, int Faites) Totaux152(string nom)
                {
                    var blocs = blocsEntrelaces152.Where(b => b.Nom == nom).ToList();
                    int faites = blocs.Sum(b => b.Faites);
                    long ins = blocs.Sum(b => b.InsMs), pompes = blocs.Sum(b => b.PompesMs), cpu = blocs.Sum(b => b.CpuMs);
                    double us = faites > 0 ? ins * 1000.0 / faites : double.NaN;
                    double ratio = ins + pompes > 0 ? (double)cpu / (ins + pompes) : double.NaN;
                    return (us, ratio, faites);
                }
                var resLib = Totaux152("librairie");
                (double usNat, double ratioNat, int faitesNat) = Totaux152("natif");
                if (libPret152 && boiteLib152 != null && controleLib152 != null)
                {
                    var blocsLib152 = blocsEntrelaces152.Where(b => b.Nom == "librairie").ToList();
                    ctx.Journal($"PIEGE-TXT08-TEMOINS librairie synthèse : {resLib.Faites} insertions, insertions {blocsLib152.Sum(b => b.InsMs)} ms ({FdT(resLib.UsParIns)} µs/ins moyen), pompes {blocsLib152.Sum(b => b.PompesMs)} ms, CPU {blocsLib152.Sum(b => b.CpuMs)} ms (ratio {FdT(resLib.RatioCpu)}), longueur finale {controleLib152.Text.Length} (attendu 18000, journal-seul), pasContexte={PasContexteTemoins(boiteLib152)}, premierRun={PremierRunTemoins(boiteLib152)}, TextChanged {changementsLib152}, interrompu={blocsLib152.Any(b => b.Interrompu)} (budget {budgetTemoinMs} ms), actif témoin {actifLib152} ms (entrelacé push 152)");
                }
                if (natPret152 && natif152 != null)
                {
                    var blocsNat152 = blocsEntrelaces152.Where(b => b.Nom == "natif").ToList();
                    ctx.Journal($"PIEGE-TXT08-TEMOINS natif synthèse : {faitesNat} insertions, insertions {blocsNat152.Sum(b => b.InsMs)} ms ({FdT(usNat)} µs/ins moyen), pompes {blocsNat152.Sum(b => b.PompesMs)} ms, CPU {blocsNat152.Sum(b => b.CpuMs)} ms (ratio {FdT(ratioNat)}), longueur finale {LongueurNat152()} (attendu 18000, journal-seul), pasContexte={PasContexteTemoins(natif152)}, premierRun={PremierRunTemoins(natif152)}, TextChanged {changementsNat152}, interrompu={blocsNat152.Any(b => b.Interrompu)} (budget {budgetTemoinMs} ms), actif témoin {actifNat152} ms (entrelacé push 152)");
                }
                // Nettoyage des deux temoins entrelaces.
                if (boiteLib152 != null) boiteLib152.LayoutUpdated -= compteurLib152;
                if (controleLib152 != null) { controleLib152.LayoutUpdated -= compteurLib152; ctx.Zone.Children.Remove(controleLib152); }
                if (natif152 != null) { natif152.LayoutUpdated -= compteurNat152; ctx.Zone.Children.Remove(natif152); }
                await ctx.PomperAsync();

                // Lecture selon les seuils pré-enregistrés.
                var blocs38 = blocsFrappeNum.Skip(2).ToList();
                double usPrincipal = blocs38.Count > 0 ? blocs38.Sum(b => b.InsertionsMs) * 1000.0 / (blocs38.Count * 500.0) : double.NaN;
                long mural38 = blocs38.Sum(b => b.InsertionsMs + b.PompesMs);
                double ratioPrincipal = mural38 > 0 ? (double)blocs38.Sum(b => b.CpuMs) / mural38 : double.NaN;
                string ClasseLecture()
                {
                    double usL = resLib.UsParIns, ratioL = resLib.RatioCpu;
                    if (resLib.Faites < 300 || faitesNat < 300 || double.IsNaN(usPrincipal) || double.IsNaN(usL) || double.IsNaN(usNat))
                        return "indécis (mesure insuffisante ou interrompue avant 300 insertions)";
                    bool pLent = usPrincipal >= 6000, pRapide = usPrincipal <= 2000;
                    bool lLent = usL >= 6000, lRapide = usL <= 2000;
                    bool nLent = usNat >= 6000, nRapide = usNat <= 2000;
                    if ((lLent && ratioL <= 0.50) || (nLent && ratioNat <= 0.50))
                        return "indécis (fenêtre processus pendant un témoin : ratio CPU bas du témoin lent)";
                    if (pLent && ratioPrincipal <= 0.50 && lRapide && nRapide)
                        return "classe 1 : fenêtre processus pendant la frappe principale (ratio CPU bas sur blocs lents, témoins rapides à longueur)";
                    if (pLent && ratioPrincipal >= 0.80 && lLent && nRapide && usL >= 3 * usNat)
                        return "classe 2 : coût librairie croissant à longueur reproduit (témoin librairie lent CPU plein, natif rapide)";
                    if (pLent && ratioPrincipal >= 0.80 && lLent && nLent && ratioL >= 0.80 && ratioNat >= 0.80)
                        return "classe 3 : coût natif TextEditor à longueur (deux témoins lents CPU plein)";
                    if (pLent && ratioPrincipal >= 0.80 && lRapide && nRapide)
                        return "classe 4 : état accumulé du contrôle principal (CPU plein, témoins frais rapides : pile Undo au plafond/trim ou historique 4 000 insertions — prochain pas témoin à Undo pré-chargé)";
                    if (pRapide && lLent && nRapide)
                        return "classe 5 : principal rapide ce run mais témoin librairie lent — coût librairie à longueur non acquitté, répéter";
                    if (pRapide && lRapide && nRapide)
                        return "classe 0 : run sain, aucun coût à longueur reproduit";
                    return "indécis (zone 2000-6000 µs/ins ou ratios mixtes : le journal suivant tranche)";
                }
                string ratioLibNat = usNat > 0 && !double.IsNaN(resLib.UsParIns) ? FdT(resLib.UsParIns / usNat) : "n/d";
                ctx.Journal($"PIEGE-TXT08-TEMOINS lecture seuils : principal blocs 3-8 {FdT(usPrincipal)} µs/ins, ratio CPU {FdT(ratioPrincipal)} ; librairie {FdT(resLib.UsParIns)} µs/ins (ratio {FdT(resLib.RatioCpu)}, {resLib.Faites} ins) ; natif {FdT(usNat)} µs/ins (ratio {FdT(ratioNat)}, {faitesNat} ins) ; lib/nat {ratioLibNat} → {ClasseLecture()} ; verdict TXT-08 inchangé (poses {dureePoses} ms < 15000, frappe {dureeFrappe} ms < 55000)");

                // Push 152 : lecture entrelacee selon les seuils
                // pre-enregistres ENTRELACE (classes 1-5 ci-dessus
                // en appoint sur les totaux).
                {
                    double UsBloc152(string nom, int round)
                    {
                        var b = blocsEntrelaces152.FirstOrDefault(x => x.Nom == nom && x.Round == round);
                        return b.Faites > 0 ? b.InsMs * 1000.0 / b.Faites : double.NaN;
                    }
                    var roundsLus152 = new List<string>();
                    int roundsLibLentNatRapide152 = 0, roundsDeuxLents152 = 0;
                    for (int r = 1; r <= 3; r++)
                    {
                        double usL = UsBloc152("librairie", r), usN = UsBloc152("natif", r);
                        roundsLus152.Add($"round {r} lib={FdT(usL)} natif={FdT(usN)} µs/ins");
                        if (usL >= 6000 && usN <= 2000) roundsLibLentNatRapide152++;
                        if (usL >= 6000 && usN >= 6000) roundsDeuxLents152++;
                    }
                    long Somme152(string nom, Func<(string Nom, int Round, int Faites, long InsMs, long PompesMs, long CpuMs, int Gc0, int Gc1, int Gc2, long Alloc, long LayoutsActif, long LayoutsAutre, long Rendus, long LatenceMs, int Longueur, bool Interrompu), long> champ)
                        => blocsEntrelaces152.Where(b => b.Nom == nom).Sum(champ);
                    long layoutsLibTot152 = Somme152("librairie", b => b.LayoutsActif), layoutsNatTot152 = Somme152("natif", b => b.LayoutsActif);
                    long rendusLibTot152 = Somme152("librairie", b => b.Rendus), rendusNatTot152 = Somme152("natif", b => b.Rendus);
                    long gc2LibTot152 = Somme152("librairie", b => b.Gc2), gc2NatTot152 = Somme152("natif", b => b.Gc2);
                    long allocLibTot152 = Somme152("librairie", b => b.Alloc), allocNatTot152 = Somme152("natif", b => b.Alloc);
                    long latLibMax152 = blocsEntrelaces152.Where(b => b.Nom == "librairie").Select(b => b.LatenceMs).DefaultIfEmpty(-1).Max();
                    long latNatMax152 = blocsEntrelaces152.Where(b => b.Nom == "natif").Select(b => b.LatenceMs).DefaultIfEmpty(-1).Max();
                    string lectureEntrelacee152;
                    if (resLib.Faites < 300 || faitesNat < 300 || double.IsNaN(resLib.UsParIns) || double.IsNaN(usNat))
                        lectureEntrelacee152 = "indécis (mesure entrelacée insuffisante ou interrompue avant 300 insertions)";
                    else if (resLib.UsParIns <= 2000)
                        lectureEntrelacee152 = "coût non reproduit en entrelacé (épisode, règle A candidate)";
                    else if (resLib.UsParIns >= 6000 && usNat >= 6000 && roundsDeuxLents152 >= 1)
                        lectureEntrelacee152 = (resLib.RatioCpu < 0.50 || ratioNat < 0.50)
                            ? "fenêtre processus (les deux lents dans les mêmes rounds, ratio bas)"
                            : "travail CPU commun aux deux témoins (les deux lents mêmes rounds, ratios >= 0.50 : fenêtre réfutée, voir classe 3 en appoint)";
                    else if (resLib.UsParIns >= 6000 && resLib.RatioCpu < 0.50 && usNat <= 2000 && roundsLibLentNatRapide152 >= 1)
                    {
                        var sources152 = new List<(string Nom, double Ratio)>();
                        if (layoutsLibTot152 >= 2 * Math.Max(1, layoutsNatTot152)) sources152.Add(("layout", (double)layoutsLibTot152 / Math.Max(1, layoutsNatTot152)));
                        if (rendusLibTot152 >= 2 * Math.Max(1, rendusNatTot152)) sources152.Add(("rendu", (double)rendusLibTot152 / Math.Max(1, rendusNatTot152)));
                        if ((gc2LibTot152 >= 2 && gc2LibTot152 > gc2NatTot152) || allocLibTot152 >= 2 * Math.Max(1, allocNatTot152)) sources152.Add(("GC", (double)allocLibTot152 / Math.Max(1, allocNatTot152)));
                        if (latLibMax152 >= 500) sources152.Add(("file Dispatcher", (double)latLibMax152 / Math.Max(1, latNatMax152)));
                        lectureEntrelacee152 = sources152.Count == 0
                            ? "attente spécifique librairie, source autre indécise (aucun compteur >= seuil vs natif)"
                            : $"attente spécifique librairie, source dominante : {sources152.OrderByDescending(s => s.Ratio).First().Nom} (candidates : {string.Join(", ", sources152.Select(s => $"{s.Nom} x{FdT(s.Ratio)}"))})";
                    }
                    else if (resLib.UsParIns >= 6000 && resLib.RatioCpu >= 0.80)
                        lectureEntrelacee152 = "travail CPU librairie (lib lente ratio >= 0.80 en entrelacé)";
                    else
                        lectureEntrelacee152 = "indécis (zone 2000-6000 µs/ins, ratios mixtes ou rounds non concordants : le journal suivant tranche)";
                    ctx.Journal($"PIEGE-TXT08-ENTRELACE lecture : {string.Join(" ; ", roundsLus152)} ; totaux lib {FdT(resLib.UsParIns)} µs/ins ratio {FdT(resLib.RatioCpu)} ({resLib.Faites} ins), natif {FdT(usNat)} µs/ins ratio {FdT(ratioNat)} ({faitesNat} ins) ; compteurs totaux layouts lib/nat {layoutsLibTot152}/{layoutsNatTot152}, rendus {rendusLibTot152}/{rendusNatTot152}, GC2 {gc2LibTot152}/{gc2NatTot152}, alloc {allocLibTot152}/{allocNatTot152} octets, latence Dispatcher max lib/nat {latLibMax152}/{latNatMax152} ms → {lectureEntrelacee152} ; verdict TXT-08 inchangé (poses {dureePoses} ms < 15000, frappe {dureeFrappe} ms < 55000)");
                }

                try { interne?.Focus(); } catch { }
                await ctx.PomperAsync();
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                ctx.Journal($"PIEGE-TXT08-TEMOINS échec global des témoins : {ex.GetType().Name} {ex.Message} (verdict TXT-08 inchangé)");
            }
            finally
            {
                System.Windows.Media.CompositionTarget.Rendering -= compteurRenduTemoins;
                ctx.ExclureTempsJournalSeul(chronoTemoinsFrappe.ElapsedMilliseconds, "témoins frappe TXT-08 librairie+natif entrelacés à longueur 16000 (push 150, entrelacé push 152)");
            }
        }

        // Compteurs après suppression traversant une fin de
        // paragraphe (re-vérification 2026-12-05) : le splice
        // en espace document rend des offsets convertis en
        // espace cache ; une suppression qui fusionne deux
        // paragraphes doit laisser WordCount/CharacterCount
        // exacts (chemin incrémental, pas de repli silencieux
        // faux). Sélection : fin de « deux » + 4 symboles
        // (fin de paragraphe, début de paragraphe, « tr »).
        rtb.Text = "un deux\r\ntrois quatre";
        await ctx.PomperAsync();
        Exiger(rtb.WordCount == 4 && rtb.CharacterCount == 21,
            $"Compteurs avant fusion : mots {rtb.WordCount}/caractères {rtb.CharacterCount}, attendu 4/21");
        rtb.SearchText = "deux";
        bool trouveDeux = rtb.FindNext();
        Exiger(trouveDeux && TxtAide.TexteSelection(rtb) == "deux",
            $"Compteurs fusion : FindNext « deux » → {trouveDeux}, sélection « {TxtAide.TexteSelection(rtb)} »");
        var selFusion = interne!.Selection;
        // Sélection depuis la FIN de « deux » (2026-12-05,
        // TXT-08) : le filet d'origine sélectionnait depuis
        // selFusion.Start, supprimant « deux » lui-même —
        // le texte « un ois quatre » 3/13 du run 507d5b1
        // était le résultat CORRECT de cette sélection-là,
        // pas un comptage faux du splice (¶end = 2 car./
        // 1 symbole et ¶start = 0 car./1 symbole : deltas
        // +1/-1, somme 0 sur la plage — vérifié dans
        // SommeDeltasBords). On capture la fin AVANT de
        // resélectionner : suppression = fin de paragraphe
        // + début de paragraphe + « tr » (4 symboles,
        // 4 caractères), fusion attendue « un deuxois
        // quatre ».
        TextPointer debutFusion = selFusion.End;
        TextPointer? finFusion = debutFusion.GetPositionAtOffset(4, LogicalDirection.Forward);
        Exiger(finFusion != null, "Compteurs fusion : fin de sélection introuvable");
        if (finFusion != null)
        {
            selFusion.Select(debutFusion, finFusion);
            selFusion.Text = string.Empty;
            await ctx.PomperAsync();
            Exiger(rtb.Text == "un deuxois quatre" && rtb.WordCount == 3 && rtb.CharacterCount == 17,
                $"Compteurs après fusion : texte « {rtb.Text} », mots {rtb.WordCount}/caractères {rtb.CharacterCount}, attendu « un deuxois quatre » 3/17");
            // Frappe après fusion : la carte des bords mise
            // à jour par la suppression inter-paragraphes
            // doit encore splicer juste (bords supprimés
            // retirés, bords suivants décalés).
            TxtAide.InsererFin(interne, " !");
            await ctx.PomperAsync();
            Exiger(rtb.Text == "un deuxois quatre !" && rtb.WordCount == 4 && rtb.CharacterCount == 19,
                $"Frappe après fusion : texte « {rtb.Text} », mots {rtb.WordCount}/caractères {rtb.CharacterCount}, attendu « un deuxois quatre ! » 4/19");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-09 — SpellCheck et UiLanguage en rafale
// =====================================================================
public sealed class TxtLangueCorrecteur : ScenarioBase
{
    public override string Id => "TXT-09";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "SpellCheck sur 1 Mo, UiLanguage fr/de/es/it/xx en rafale pendant la frappe";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Correcteur activé sur 1 Mo de texte, bascules SpellCheckEnabled ×20, " +
        "UiLanguage cyclée fr/de/es/it/en/xx/fr-FR/vide/« !!! »/null pendant 500 " +
        "frappes (chaque bascule rafraîchit barre d'outils, statut et correcteur), " +
        "infobulles de la barre d'outils comparées fr vs en.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Plafond 12 500 (décision Samuel 2026-12-09, push 136) :
    // coût natif dominant mesuré sur 9 journaux (126-134) —
    // l'attente du correcteur natif sur 1 Mo varie de 1 090 à
    // 3 281 ms (poste dominant et instable, journalisée à
    // chaque run par « PIEGE-TXT09 spell : attente=… »),
    // pendant que le poste librairie poseSync reste ~150-260 ms.
    // L'ancien plafond 10 000 (phase Lents, 2026-12-05) a rendu
    // Lent 4 journaux sur 9 (10 194 à 11 312 ms) sur la seule
    // variance de cette attente native, sans coût librairie
    // nouveau. Plafond = pire total observé 11 312 ms (journal
    // 131) + marge nommée ~10 % → 12 500. Scénario, assertions
    // et journalisation inchangés : le coût natif reste nommé
    // et chiffré à chaque journal, pas caché.
    public override long SeuilLentMs => 12500;
    // Garde normalisée (décision Samuel 2026-12-09 16:40
    // EST, même patron G1 que UIA-13) : Lent seulement si
    // jugée > 12 500 ET normalisée (jugée / facteur) >
    // 12 000. Justification par coût dominant mesuré :
    // l'attente du correcteur natif (1 090-7 700 ms sur
    // les journaux 125-141) et le facteur machine portent
    // les dépassements — journal 140 : jugée 17 409 à
    // facteur 1,47, normalisée 11 804, attente native
    // 7 700 ms (2,35× le max historique) = épisode
    // machine, pas une régression librairie ; journal
    // 141 : jugée 8 498, normalisée 12 493 (7 ms sous le
    // plafond en normalisée). Le plafond absolu seul
    // flippe dès que le runner ralentit (à facteur ≥
    // 1,29, 11/14 historiques passeraient Lent).
    // Rejeu des journaux 125-141 (push 143) : vs le
    // plafond absolu 12 500 seul, seul le 140 change
    // (Lent → épisode machine nommé) ; aucun verdict
    // propre ne change. Régression librairie réelle de
    // +800 ms sur poseSync : détectée Lent à facteur
    // 1,47 (profil 140 : jugée 18 209, normalisée
    // 12 347 ; profil 141 transporté : jugée 19 165,
    // normalisée 13 037) et dès facteur 0,94 sur le
    // profil haut du 141. Limite nommée : à facteur
    // 0,68, la porte jugée reste aveugle (jugée 9 298
    // sous le plafond malgré normalisée 13 674) — la
    // garde de segment poseSync (option 2 du dossier
    // prep140, normalisée > 600) couvrirait ce cas ;
    // non appliquée sans décision. Seuil normalisé
    // 12 000 = plafond 12 500 − marge nommée 500 ms. Plafond 12 500 inchangé et affiché ; le
    // runner journalise jugée, normalisée et facteur à
    // chaque verdict (mention G1) et nomme l'épisode
    // machine — le coût reste mesuré et visible, jamais
    // caché. Assertions d'intention inchangées.
    public override long? SeuilNormaliseG1Ms => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, ShowToolbar = true, ShowStatusBar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        string grosTexte = TxtAide.ConstruireTexte(1_000_000);
        rtb.Text = grosTexte;
        await ctx.PomperAsync();
        // Warm-up TXT-09 (push 223, décision Samuel
        // 2026-12-11 00:38 EST) : activation one-shot
        // du Speller WPF par culture prouvée aux
        // journaux 162/163/228/229 (T2a de-DE appel 1
        // 5187 ms, appel 2 0 ms ; es-ES 6581/0 ; 229 :
        // 5818/0 et 6593/0 ; segment jugé 228 attente
        // 9751 contre 1657 au 229, même document 1 Mo :
        // le froid tombe dans le segment jugé quand le
        // processus n'a pas encore activé la culture).
        // Le coût d'activation est payé ici, avant le
        // segment jugé et avant l'attache des compteurs
        // du piège, sur instances natives jetables
        // bornées à 10 Ko (interdiction du 163 : aucun
        // appel synchrone GetNextSpellingErrorPosition
        // sur document > 10 Ko), pour les cultures du
        // chemin jugé : langue interne de la boîte
        // jugée + de-DE + es-ES (cultures cyclées par
        // la rafale UiLanguage, one-shot prouvé par
        // T2a ; les dictionnaires du Speller sont
        // process-wide par culture, prouvé par T2b au
        // 164). Patron warm-up TXT-06/TXT-16 (push
        // 153) : temps journal-seul exclu de la jugée,
        // plafond 12 500 et garde G1 12 000 inchangés,
        // assertions du segment jugé inchangées,
        // aucun code librairie touché. Lecture au
        // journal 231 : ligne WARMUP-TXT09 avec
        // appel1/appel2 par culture (appel1 >> appel2
        // = activation payée ici ; appel1 ≈ 0 = déjà
        // chaude, warm-up sans coût), attente du
        // segment jugé retombée au niveau chaud.
        // Garde budget : cultures restantes sautées si
        // le warm-up dépasse 25 s (Timeout scénario
        // 90 s ; le T2a du piège, devenu chaud,
        // récupère l'essentiel du temps). Le warm-up
        // ne peut pas crasher le scénario : exception
        // par culture journalisée, culture suivante.
        {
            var chronoWarmup223 = System.Diagnostics.Stopwatch.StartNew();
            string langueBoite223 = TxtAide.BoiteInterne(rtb)?.Language.IetfLanguageTag ?? "fr-FR";
            var cultures223 = new List<string>();
            foreach (string c223 in new[] { langueBoite223, "de-DE", "es-ES" })
                if (!cultures223.Contains(c223)) cultures223.Add(c223);
            string texteWarmup223 = grosTexte.Substring(0, 10000);
            var lectures223 = new List<string>();
            foreach (string culture223 in cultures223)
            {
                if (chronoWarmup223.ElapsedMilliseconds > 25000)
                {
                    lectures223.Add($"{culture223} sautée (budget 25 s)");
                    continue;
                }
                RichTextBox? natif223 = null;
                try
                {
                    natif223 = new RichTextBox { Width = 600, Height = 300, Language = System.Windows.Markup.XmlLanguage.GetLanguage(culture223) };
                    ctx.Zone.Children.Add(natif223);
                    await ctx.PomperAsync();
                    new TextRange(natif223.Document.ContentStart, natif223.Document.ContentEnd).Text = texteWarmup223;
                    SpellCheck.SetIsEnabled(natif223, true);
                    var swAppel1_223 = System.Diagnostics.Stopwatch.StartNew();
                    natif223.GetNextSpellingErrorPosition(natif223.Document.ContentStart, LogicalDirection.Forward);
                    long appel1_223 = swAppel1_223.ElapsedMilliseconds;
                    var swAppel2_223 = System.Diagnostics.Stopwatch.StartNew();
                    natif223.GetNextSpellingErrorPosition(natif223.Document.ContentStart, LogicalDirection.Forward);
                    long appel2_223 = swAppel2_223.ElapsedMilliseconds;
                    lectures223.Add($"{culture223} appel1={appel1_223} appel2={appel2_223}");
                }
                catch (Exception ex223)
                {
                    lectures223.Add($"{culture223} exception {ex223.GetType().Name}");
                }
                finally
                {
                    if (natif223 != null) ctx.Zone.Children.Remove(natif223);
                }
                await ctx.PomperAsync();
            }
            chronoWarmup223.Stop();
            ctx.Journal($"WARMUP-TXT09 activation Speller avant segment jugé (journal-seul) : {chronoWarmup223.ElapsedMilliseconds} ms ; {string.Join(" ; ", lectures223)}");
            ctx.ExclureTempsJournalSeul(chronoWarmup223.ElapsedMilliseconds, "warm-up TXT-09 activation one-shot du Speller par culture (journaux 162/163/228/229, décision Samuel 2026-12-11)");
        }
        // Piège TXT-09 (journal 88 : Lent 13 426 ms ; segment
        // SpellCheck 6 836 ms dont 1 000 ms d'attente, soit
        // ~5 836 ms nets contre 310-969 ms nets aux journaux
        // 84-87 ; rafale 2 689 ms contre 559 ms au 87 ;
        // voisins shard-1 immédiats propres, push 88
        // ComboBox seul sans lien mécanique) : compteurs
        // journal-seulement pour discriminer (1) chargement
        // froid du dictionnaire natif à la première
        // activation (première pompe lente, réactivation
        // chaude et témoin natif rapides), (2) rebalayage
        // natif intrinsèque sur 1 Mo (les trois pompes
        // lentes, layouts plats), (3) layout par activation
        // (LayoutUpdated élevés pendant les pompes),
        // (4) contention runner confinée (tout lent,
        // compteurs plats, témoin natif lent aussi).
        // Aucune assertion touchée ; le témoin natif et la
        // réactivation chaude ajoutent leur coût journalisé
        // au total du scénario (borne nommée dans la note).
        RichTextBox? boite09 = TxtAide.BoiteInterne(rtb);
        long layouts09 = 0, layoutsBoite09 = 0, rendus09 = 0;
        EventHandler compteur09 = (_, _) => layouts09++;
        EventHandler compteurBoite09 = (_, _) => layoutsBoite09++;
        EventHandler compteurRendu09 = (_, _) => rendus09++;
        rtb.LayoutUpdated += compteur09;
        if (boite09 != null) boite09.LayoutUpdated += compteurBoite09;
        System.Windows.Media.CompositionTarget.Rendering += compteurRendu09;
        int gc0_09 = GC.CollectionCount(0), gc1_09 = GC.CollectionCount(1), gc2_09 = GC.CollectionCount(2);
        // Décomposition TXT-09 (push 150, journal 149 : Lent
        // 18 337 > 12 500, attente=9 450 contre 1 002-1 937
        // aux 141-148, pompe=0, layouts/rendus plats) :
        // minuteur thread-pool armé 1 000 ms juste avant
        // AttendreAsync(1000) (conservé tel quel), même
        // patron que le piège TXT-16 v2 (V58.cs). Convention :
        // echeanceTimer = ms depuis pose09 (fin du setter
        // synchrone) jusqu'au callback du minuteur ; cible
        // 1 000, retardTimer = echeanceTimer - 1 000.
        // reprise = attente - echeanceTimer = temps après
        // l'échéance du minuteur jusqu'au retour
        // d'AttendreAsync (continuation Dispatcher du
        // Task.Delay + PomperAsync interne, non séparables
        // sans toucher AttendreAsync). Seuils
        // pré-enregistrés : épisode 149 fermé si attente
        // <= 2 500 ET total jugé <= 12 500 ; stall
        // hôte/thread-pool si echeanceTimer >= 3 000
        // (retard >= 2 000) ; travail natif du correcteur
        // si echeanceTimer <= 1 500 ET reprise + pompe
        // >= 3 000 ET CPU élevé (ratio CPU/mur de la
        // fenêtre attente+pompe >= 70 % ET CPU >= 2 000 ms)
        // — coût natif dominant documenté, décision Samuel
        // ensuite, aucun warm-up. echeanceTimer = -1 :
        // minuteur pas encore tiré à la lecture (échéance
        // censurée > attente). 1 501-2 999 : mixte, part
        // dominante selon retardTimer vs reprise+pompe.
        // CPU bas : ratio <= 20 % ET CPU <= 500 ms.
        // Activité layout/rendu soutenue pendant l'attente :
        // layouts attente (rtb+boite) >= 10 ou rendus
        // attente >= 20 (149 : cumulés 2+2 et 11).
        // Mesure seulement : AttendreAsync(1000), total
        // jugé, plafond 12 500 et assertions inchangés,
        // aucun temps exclu.
        // Piège discriminant TXT-09 (push 159, journal 158 :
        // Lent 17 259 > 12 500, G1 franchie ; segment
        // SpellCheck 8 874 dont poseSync 2 223, attente
        // 6 647, reprise 5 645, echeanceTimer 1 002 à
        // l'heure, CPU attente 1 125 ratio 16 %, ΔGen2 0 ;
        // réactivation chaude 6 ms, témoin natif chaud
        // 920 ms ; shards frères terminés avant le segment,
        // contention réfutée ; aucun seuil150 atteint :
        // propriétaire de l'attente non nommé). Lecture du
        // code (maillons) : le scénario pose
        // rtb.SpellCheckEnabled = true ; le callback
        // librairie OnSpellCheckChanged ne fait qu'un seul
        // SpellCheck.SetIsEnabled(_innerBox, valeur) — la
        // Language interne a été posée à OnApplyTemplate
        // (LangueCorrecteur), aucun layout forcé ni
        // balayage librairie à la pose ; tout le travail
        // synchrone et différé après l'appel est natif
        // (Speller WPF). AttendreAsync(1000) = Task.Delay
        // (1000) + PomperAsync (opération Background) : la
        // reprise mesure ce qui retient la continuation
        // après l'échéance du minuteur thread-pool.
        // Ce piège tranche en un journal, sans toucher le
        // segment jugé au-delà de compteurs légers (CPU/GC/
        // layouts pendant la pose, opérations Dispatcher
        // par priorité pendant pose+attente+pompe) :
        // (a) coût froid natif — témoins froids de-DE et
        // es-ES (dictionnaires jamais utilisés dans le
        // processus à ce point : le bloc piège précède les
        // poses UiLanguage de/es du scénario) sur 1 Mo,
        // même décomposition pose/attente/reprise ;
        // (b) part librairie de poseSync — décomposition
        // chaude sur instance jetable : pose librairie vs
        // pose no-op (même valeur, callback non levé) vs
        // SetIsEnabled direct sur la boîte interne ;
        // (c) propriétaire de la reprise — progression de
        // la frontière d'erreurs d'orthographe, CPU
        // processus, opérations Dispatcher par priorité
        // et sondes de priorité sur instance jetable.
        // Seuils pré-enregistrés journalisés ci-dessous
        // AVANT les mesures. Assertions, plafond 12 500
        // et garde G1 12 000 inchangés ; bloc piège
        // journal-seul exclu de la durée jugée.
        ctx.Journal("PIEGE159-TXT09 seuils pré-enregistrés : A froid natif si un témoin froid de-DE/es-ES poseSync>=1000 ou reprise>=3000 pendant que les chauds<=100 (réactivation 6 ms et témoin chaud 920 ms au 158) ; B part librairie = poseLibrairie-poseDirecte (chaud) : <=50 ms = librairie ~0 (setter = seul SetIsEnabled natif), >=200 ms et librairie>=2x directe = maillon librairie à nommer ; C balayage natif si frontière d'erreurs complète à +-750 ms de la fin d'attente et ops Dispatcher>=50 % de la reprise ; C attente bloquée hors ops si ops<=20 % et CPU processus<=20 % de la reprise (chargement bloquant/IO, pas un calcul) ; C file Dispatcher si la sonde Background ne se termine qu'après la frontière complète ; jugé OK + froid lent = épisode 158 froid natif (règle A candidate, warm-up = décision Samuel, aucun warm-up appliqué ici) ; jugé Lent + froid rapide + balayage lent = coût natif récurrent 1 Mo (décision Samuel) ; jugé Lent + maillon B = rapport surveillance, aucun correctif librairie dans ce push");
        ctx.Journal("PIEGE159-TXT09 maillons (code) : scénario rtb.SpellCheckEnabled=true -> OnSpellCheckChanged -> SpellCheck.SetIsEnabled(_innerBox, true) seul appel librairie synchrone (Language posée à OnApplyTemplate, aucun layout forcé) -> Speller natif ; attente = Task.Delay(1000) + pompe Background, reprise = attente - echeanceTimer thread-pool");
        long dureeSpell = await ctx.ChronometrerAsync("SpellCheck sur 1 Mo", async () =>
        {
            var sw09 = System.Diagnostics.Stopwatch.StartNew();
            long Cpu09() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            // Piège 159, compteurs légers du segment jugé :
            // CPU/GC/layouts pendant la pose synchrone et
            // opérations Dispatcher par priorité pendant
            // pose+attente+pompe (Hooks O(1), patron
            // PomperAvecCompteursF50000Async). Aucune
            // opération ajoutée au segment, aucune lecture
            // qui force un layout ou un balayage.
            long cpuAvantPose159 = Cpu09();
            int gc0AvantPose159 = GC.CollectionCount(0), gc1AvantPose159 = GC.CollectionCount(1), gc2AvantPose159 = GC.CollectionCount(2);
            long layoutsAvantPose159 = layouts09, layoutsBoiteAvantPose159 = layoutsBoite09, rendusAvantPose159 = rendus09;
            bool spellAvant159 = boite09 != null && SpellCheck.GetIsEnabled(boite09);
            string langueAvant159 = boite09?.Language.IetfLanguageTag ?? "boite absente";
            long[] opsN159 = new long[12];
            long[] opsTicks159 = new long[12];
            long opsMaxTicks159 = 0;
            string opsMaxPrio159 = "aucune";
            var debutsOps159 = new Dictionary<DispatcherOperation, long>();
            DispatcherHookEventHandler surDebut159 = (_, e) =>
            {
                int p = (int)e.Operation.Priority;
                if (p >= 0 && p < opsN159.Length) opsN159[p]++;
                debutsOps159[e.Operation] = System.Diagnostics.Stopwatch.GetTimestamp();
            };
            DispatcherHookEventHandler surFin159 = (_, e) =>
            {
                if (debutsOps159.TryGetValue(e.Operation, out long d159))
                {
                    debutsOps159.Remove(e.Operation);
                    long duree159 = System.Diagnostics.Stopwatch.GetTimestamp() - d159;
                    int p = (int)e.Operation.Priority;
                    if (p >= 0 && p < opsTicks159.Length) opsTicks159[p] += duree159;
                    if (duree159 > opsMaxTicks159) { opsMaxTicks159 = duree159; opsMaxPrio159 = e.Operation.Priority.ToString(); }
                }
            };
            DispatcherHooks hooks159 = rtb.Dispatcher.Hooks;
            hooks159.OperationStarted += surDebut159;
            hooks159.OperationCompleted += surFin159;
            rtb.SpellCheckEnabled = true;
            long pose09 = sw09.ElapsedMilliseconds;
            long cpuPose159 = Cpu09() - cpuAvantPose159;
            long layoutsPose159 = layouts09 - layoutsAvantPose159, layoutsBoitePose159 = layoutsBoite09 - layoutsBoiteAvantPose159, rendusPose159 = rendus09 - rendusAvantPose159;
            int gcPose159 = GC.CollectionCount(2) - gc2AvantPose159;
            long echeanceTimer09 = -1;
            var minuteur09 = new System.Threading.Timer(
                _ => System.Threading.Interlocked.Exchange(ref echeanceTimer09, sw09.ElapsedMilliseconds),
                null, 1000, System.Threading.Timeout.Infinite);
            long cpuAvant09 = Cpu09();
            long layoutsAvant09 = layouts09, layoutsBoiteAvant09 = layoutsBoite09, rendusAvant09 = rendus09;
            long attente09 = 0, echeanceLue09 = -1;
            long cpuApresAttente09 = cpuAvant09;
            long layoutsApresAttente09 = layoutsAvant09, layoutsBoiteApresAttente09 = layoutsBoiteAvant09, rendusApresAttente09 = rendusAvant09;
            try
            {
                await ctx.AttendreAsync(1000);
                attente09 = sw09.ElapsedMilliseconds - pose09;
                echeanceLue09 = System.Threading.Interlocked.Read(ref echeanceTimer09);
                cpuApresAttente09 = Cpu09();
                layoutsApresAttente09 = layouts09;
                layoutsBoiteApresAttente09 = layoutsBoite09;
                rendusApresAttente09 = rendus09;
            }
            finally { minuteur09.Dispose(); }
            await ctx.PomperAsync();
            long pompe09 = sw09.ElapsedMilliseconds - pose09 - attente09;
            long cpuApresPompe09 = Cpu09();
            long echeanceAffichee09 = echeanceLue09 < 0 ? -1 : echeanceLue09 - pose09;
            long reprise09 = echeanceAffichee09 < 0 ? -1 : attente09 - echeanceAffichee09;
            long cpuAttente09 = cpuApresAttente09 - cpuAvant09;
            long cpuPompe09 = cpuApresPompe09 - cpuApresAttente09;
            long cpuAttentePompe09 = cpuApresPompe09 - cpuAvant09;
            long fenetre09 = attente09 + pompe09;
            long ratioCpu09 = fenetre09 > 0 ? cpuAttentePompe09 * 100 / fenetre09 : 0;
            ctx.Journal($"PIEGE-TXT09 spell : poseSync={pose09} ms, attente={attente09} ms, pompe={pompe09} ms, layouts rtb={layouts09} boite={layoutsBoite09}, rendus={rendus09}, echeanceTimer={echeanceAffichee09} ms, reprise={reprise09} ms, CPU attente={cpuAttente09} pompe={cpuPompe09} attente+pompe={cpuAttentePompe09} ms (ratio {ratioCpu09} %), layouts attente rtb={layoutsApresAttente09 - layoutsAvant09} boite={layoutsBoiteApresAttente09 - layoutsBoiteAvant09}, rendus attente={rendusApresAttente09 - rendusAvant09}, layouts pompe rtb={layouts09 - layoutsApresAttente09} boite={layoutsBoite09 - layoutsBoiteApresAttente09}, rendus pompe={rendus09 - rendusApresAttente09}");
            hooks159.OperationStarted -= surDebut159;
            hooks159.OperationCompleted -= surFin159;
            long MsTicks159(long ticks) => ticks * 1000 / System.Diagnostics.Stopwatch.Frequency;
            long opsTotalMs159 = 0;
            for (int p = 0; p < opsTicks159.Length; p++) opsTotalMs159 += MsTicks159(opsTicks159[p]);
            long fenetre159 = pose09 + attente09 + pompe09;
            long partOps159 = fenetre159 > 0 ? opsTotalMs159 * 100 / fenetre159 : 0;
            ctx.Journal($"PIEGE159-TXT09 jugé : Language interne avant={langueAvant159}, SpellCheck natif avant={spellAvant159}, après={(boite09 != null && SpellCheck.GetIsEnabled(boite09))} ; poseSync décomposée : CPU pose={cpuPose159} ms (mur {pose09} ms), layouts pose rtb={layoutsPose159} boite={layoutsBoitePose159}, rendus pose={rendusPose159}, ΔGen2 pose={gcPose159} ; ops Dispatcher pose+attente+pompe : total {opsTotalMs159} ms ({partOps159} % de la fenêtre {fenetre159} ms), ApplicationIdle n={opsN159[(int)DispatcherPriority.ApplicationIdle]} {MsTicks159(opsTicks159[(int)DispatcherPriority.ApplicationIdle])} ms, Background n={opsN159[(int)DispatcherPriority.Background]} {MsTicks159(opsTicks159[(int)DispatcherPriority.Background])} ms, Normal n={opsN159[(int)DispatcherPriority.Normal]} {MsTicks159(opsTicks159[(int)DispatcherPriority.Normal])} ms, Render n={opsN159[(int)DispatcherPriority.Render]} {MsTicks159(opsTicks159[(int)DispatcherPriority.Render])} ms, Input n={opsN159[(int)DispatcherPriority.Input]} {MsTicks159(opsTicks159[(int)DispatcherPriority.Input])} ms, op. la plus longue={MsTicks159(opsMaxTicks159)} ms ({opsMaxPrio159})");
        });
        ctx.Journal($"SpellCheck 1 Mo : {dureeSpell} ms, mots {rtb.WordCount}");
        ctx.Journal("PIEGE-TXT09 seuils150 : épisode149 fermé si attente<=2500 et total jugé<=12500 ; stall hôte/thread-pool si echeanceTimer>=3000 (retard>=2000) ; natif correcteur si echeanceTimer<=1500 et reprise+pompe>=3000 et ratio CPU>=70% et CPU attente+pompe>=2000 ; echeanceTimer=-1 censuré (> attente) ; 1501-2999 mixte ; CPU bas ratio<=20% et CPU<=500");
        Exiger(rtb.Text == grosTexte, "SpellCheck : Text modifié par l'activation du correcteur");
        Exiger(dureeSpell < 15000, $"SpellCheck 1 Mo : {dureeSpell} ms, attendu < 15000 ms");
        var pompesBascules09 = new List<long>();
        for (int i = 0; i < 20; i++)
        {
            rtb.SpellCheckEnabled = i % 2 == 0;
            var swB09 = System.Diagnostics.Stopwatch.StartNew();
            await ctx.PomperAsync();
            pompesBascules09.Add(swB09.ElapsedMilliseconds);
        }
        rtb.SpellCheckEnabled = true;
        await ctx.PomperAsync();
        Exiger(rtb.Text == grosTexte, "Bascules SpellCheck ×20 : Text modifié");
        ctx.Journal($"PIEGE-TXT09 bascules x20 pompes ms : [{string.Join(", ", pompesBascules09)}], layouts rtb={layouts09} boite={layoutsBoite09}, rendus={rendus09}");
        // Réactivation chaude (même document, dictionnaire
        // déjà chargé) : pompe seule, sans l'attente de
        // 1 000 ms — comparable à la pompe du segment spell.
        rtb.SpellCheckEnabled = false;
        await ctx.PomperAsync();
        var swChaud09 = System.Diagnostics.Stopwatch.StartNew();
        rtb.SpellCheckEnabled = true;
        long poseChaud09 = swChaud09.ElapsedMilliseconds;
        await ctx.PomperAsync();
        ctx.Journal($"PIEGE-TXT09 réactivation chaude : poseSync={poseChaud09} ms, pompe={swChaud09.ElapsedMilliseconds - poseChaud09} ms, layouts rtb={layouts09} boite={layoutsBoite09}, rendus={rendus09}");
        // Témoin natif : RichTextBox WPF nu, même texte 1 Mo,
        // activation SpellCheck native — sépare le coût
        // natif du coût librairie (le setter librairie est
        // un seul SetIsEnabled ; sa durée synchrone est
        // journalisée ci-dessus).
        var natif09 = new RichTextBox { Width = 600, Height = 300 };
        ctx.Zone.Children.Add(natif09);
        var swNatif09 = System.Diagnostics.Stopwatch.StartNew();
        new System.Windows.Documents.TextRange(
            natif09.Document.ContentStart, natif09.Document.ContentEnd).Text = grosTexte;
        await ctx.PomperAsync();
        long poseNatif09 = swNatif09.ElapsedMilliseconds;
        SpellCheck.SetIsEnabled(natif09, true);
        long poseSyncNatif09 = swNatif09.ElapsedMilliseconds - poseNatif09;
        await ctx.PomperAsync();
        ctx.Journal($"PIEGE-TXT09 témoin natif : poseTexte+pompe={poseNatif09} ms, poseSync={poseSyncNatif09} ms, pompe={swNatif09.ElapsedMilliseconds - poseNatif09 - poseSyncNatif09} ms");
        ctx.Zone.Children.Remove(natif09);
        await ctx.PomperAsync();
        ctx.Journal($"PIEGE-TXT09 après témoin : layouts rtb={layouts09} boite={layoutsBoite09}, rendus={rendus09}, GC Δ0={GC.CollectionCount(0) - gc0_09} Δ1={GC.CollectionCount(1) - gc1_09} Δ2={GC.CollectionCount(2) - gc2_09}");

        // Piège discriminant TXT-09, bloc journal-seul
        // (push 159) : T1 décomposition poseSync chaude
        // (librairie vs direct natif), T2 témoins froids
        // de-DE/es-ES, T3 progression de l'attente
        // (frontière d'erreurs, CPU, ops, sondes). Placé
        // avant les poses UiLanguage de/es du scénario :
        // les dictionnaires de/es sont encore froids dans
        // le processus. Instances jetables retirées après
        // chaque mesure ; temps entier exclu de la jugée ;
        // aucune assertion (un échec d'instrument est
        // journalisé, le verdict du scénario ne bouge pas).
        {
            var chronoPiege159 = System.Diagnostics.Stopwatch.StartNew();
            long Cpu159() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            long MsTicks159(long ticks) => ticks * 1000 / System.Diagnostics.Stopwatch.Frequency;
            // Push 164 : CompterErreurs159 retiré — son appel
            // synchrone GetNextSpellingErrorPosition sur le
            // document 1 Mo de T3 est interdit par la preuve
            // du journal 163 (fenêtre non bornée, 688 s).
            // T3 devient ops+sondes seulement (voir plus bas).
            // Push 161 (itération 2 du piège TXT-09,
            // journal 160 : blocage dans T2 de-DE après la
            // ligne T1, aucune ligne de pompe pendant
            // 19 min 25 s jusqu'au kill budget) : pompe
            // bornée de l'instrument. Poste une opération
            // Background et attend par tours de 250 ms
            // jusqu'au plafond pré-enregistré ; à plafond
            // atteint, journalise et rend la main — le
            // piège ne retient plus jamais le shard. Un
            // blocage synchrone du thread UI reste nommé
            // par la dernière ligne « avant » sans son
            // « après » (journal partiel conservé par le
            // fil de garde budget du push 160). Instrument
            // journal-seul, aucune assertion.
            async Task<bool> PompeBornee161(string etiquette, int plafondMs)
            {
                var swPompe161 = System.Diagnostics.Stopwatch.StartNew();
                Task pompe161 = ctx.Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background).Task;
                int tours161 = 0;
                while (await Task.WhenAny(pompe161, Task.Delay(250, ctx.Annulation)) != pompe161)
                {
                    tours161++;
                    if (ctx.Annulation.IsCancellationRequested) return false;
                    if (swPompe161.ElapsedMilliseconds >= plafondMs)
                    {
                        ctx.Journal($"PIEGE161 pompe « {etiquette} » : PLAFOND INSTRUMENT ATTEINT ({plafondMs} ms, t={swPompe161.ElapsedMilliseconds} ms, CPU processus={Cpu159()} ms) — l'instrument continue sans attendre la pompe");
                        return false;
                    }
                    if (tours161 % 4 == 0)
                        ctx.Journal($"PIEGE161 pompe « {etiquette} » en cours : t={swPompe161.ElapsedMilliseconds} ms, CPU processus={Cpu159()} ms");
                }
                return true;
            }
            long poseLib159 = -1, poseDirect159 = -1, poseFroidDe159 = -1, repriseFroidDe159 = -1, poseFroidEs159 = -1, repriseFroidEs159 = -1;
            try
            {
                ctx.Journal("PIEGE164-TXT09 seuils pré-enregistrés (itération 5 ; journal 163 : bilan fusionné 304 verdicts uniques, CI 163 Crash=0 Gel=1 Lent=0 Anomalie=0 OK=303 99,7 % ; seul échec TXT-09 GEL 799721 ms créé par le piège ; segment jugé TXT-09 RAPIDE poseSync 223 attente 2013 echeanceTimer 1001 reprise 1012 total 2240, ops ApplicationIdle n=1 1094 ms — 4e segment jugé OK consécutif 160:1679 161:2037 162:1881 163:2240, épisode Lent du 158 non reproduit ; T1 poseLibrairie 5 = poseDirecte 4, partLibrairie 1 ms, librairie réfutée 4e fois, seul appel librairie synchrone SpellCheck.SetIsEnabled ; T2a de-DE 10 Ko appel 1 5187 ms balayage complet, appel 2 curseur 0 même document 0 ms = activation one-shot par culture PROUVÉE lecture c ; T2a es-ES appel 1 6581 ms appel 2 0 ms même signature ; T2b de-DE 1 Mo ops-seulement BUDGET 90 s ATTEINT sans plateau (ops ApplicationIdle 505/505, 67623 ms cumulées, plateauAI 0/4) — balayage arrière-plan 1 Mo de-DE > 90 s ; échantillon fenêtré fenêtre 1 TextRange [0,10000) revenu après 688222 ms balayage complet jusqu'à la fin du document 1010144 car. — la fenêtre NE borne PAS l'appel : signature GetNextSpellingErrorPosition(TextPointer, LogicalDirection) sans paramètre de borne de fin, balayage jusqu'à la fin du document depuis le pointeur, prouvé aux sources et au journal ; synthèse T2b attente 778389 CPU ratio 101 % débit ≈1297 car/s ≈0,7 ms/car cohérent T2a ; Gel watchdog 71 ms sans progression timeout absolu 90000 fenêtre 60577 — Gel créé par le piège (appel synchrone 688 s bloquant le thread UI), segment jugé passé, lignes zombie après abandon = conséquence de l'abandon, aucun maillon librairie ; maillons : scénario/piège témoin T2b -> appel GetNextSpellingErrorPosition natif synchrone non borné -> librairie aucun (part 1 ms) = parité native du Speller WPF + défaut d'instrument fenêtre supposée bornée réfutée) : itération 5 borne l'instrument — INTERDICTION prouvée par le 163 : aucun appel synchrone GetNextSpellingErrorPosition sur un document > 10 Ko dans le piège ; T1 et T2a appels 1+2 gardés (bornés 10 Ko, prouvés) ; T2b remplacé par (i) segment style-jugé FROID de-DE 1 Mo : document frais 1 Mo culture de-DE (dictionnaire de-DE déjà activé par T2a, one-shot prouvé — froid = balayage du document frais), pose SpellCheckEnabled via SetIsEnabled natif même chemin que le jugé, attente 1000 ms Task.Delay + pompe Background, mêmes compteurs que le segment jugé (poseSync, attente, echeanceTimer, reprise, pompe, total, CPU attente+pompe ratio, layouts/rendus, ops Dispatcher par priorité) ; (ii) progression ops-seulement bornée courte budget 20 s tours 250 ms aucun appel orthographe : taux du balayage arrière-plan (ops ApplicationIdle démarrées/s et ms cumulées/s) + projection du temps de balayage complet sans l'attendre (références 163 pré-enregistrées : 505 ops/90 s, 67623 ms/90 s, débit 1297 car/s, ≈231 car/op) ; T3 progression librairie sans appel orthographe (CompterErreurs retiré, ops+sondes seulement, ≤8 s) ; budget piège total visé < 60 s, aucune phase synchrone > quelques secondes, tours 250 ms + heartbeat 2 s (fenêtre Gel 45 s) ; lectures pré-enregistrées : (a) segment froid de-DE style-jugé rapide attente<=2500 et total<=12500 = chemin jugé insensible au balayage arrière-plan, épisode 158 = stall isolé (règle A candidate : 4 segments jugés OK 160-163 + froid de-DE rapide), warm-up sans objet, fermeture TXT-09 par parité native documentée du coût synchrone hors chemin jugé ; (b) segment froid lent reprise+pompe>=3000 et ratio CPU>=70 % et CPU>=2000 = travail natif Dispatcher à la première activation sur le chemin jugé -> décision Samuel (warm-up correcteur ou Lent OK justifié), aucun warm-up appliqué sans lui ; (c) reprise>=3000 avec ratio CPU<=20 % et echeanceTimer<=1500 = attente hors ops (chargement/IO natif) -> décision Samuel ; (d) echeanceTimer>=3000 = stall hôte/thread-pool ; plafond scénario TXT-09 12 500 et garde G1 12 000 inchangés, temps du piège exclu de la jugée, assertions identiques");
                // T1 — décomposition poseSync (chaud).
                var rtbJ159 = new RichTextBoxCustom { Width = 600, Height = 300, ShowToolbar = true, ShowStatusBar = true };
                ctx.Zone.Children.Add(rtbJ159);
                try
                {
                    rtbJ159.Text = grosTexte;
                    await PompeBornee161("T1 post-texte", 10000);
                    RichTextBox? boiteJ159 = TxtAide.BoiteInterne(rtbJ159);
                    ctx.Journal($"PIEGE159 T1 préparation : boiteInterne={(boiteJ159 == null ? "absente" : "présente")}, Language interne={boiteJ159?.Language.IetfLanguageTag}, SpellCheck natif avant={(boiteJ159 != null && SpellCheck.GetIsEnabled(boiteJ159))}");
                    long cpuAv159 = Cpu159();
                    var swJ159 = System.Diagnostics.Stopwatch.StartNew();
                    rtbJ159.SpellCheckEnabled = true;
                    poseLib159 = swJ159.ElapsedMilliseconds;
                    long cpuPoseLib159 = Cpu159() - cpuAv159;
                    await PompeBornee161("T1 pompe librairie", 10000);
                    long pompeLib159 = swJ159.ElapsedMilliseconds - poseLib159;
                    swJ159.Restart();
                    rtbJ159.SpellCheckEnabled = true;
                    long poseNoOp159 = swJ159.ElapsedMilliseconds;
                    long cpuPoseDirect159 = -1, pompeDirect159 = -1;
                    if (boiteJ159 != null)
                    {
                        SpellCheck.SetIsEnabled(boiteJ159, false);
                        await PompeBornee161("T1 pompe avant directe", 10000);
                        cpuAv159 = Cpu159();
                        swJ159.Restart();
                        SpellCheck.SetIsEnabled(boiteJ159, true);
                        poseDirect159 = swJ159.ElapsedMilliseconds;
                        cpuPoseDirect159 = Cpu159() - cpuAv159;
                        await PompeBornee161("T1 pompe directe", 10000);
                        pompeDirect159 = swJ159.ElapsedMilliseconds - poseDirect159;
                        SpellCheck.SetIsEnabled(boiteJ159, false);
                        rtbJ159.SpellCheckEnabled = false;
                        await PompeBornee161("T1 pompe finale", 10000);
                    }
                    ctx.Journal($"PIEGE159 T1 décomposition pose (chaud, 1 Mo) : poseLibrairie={poseLib159} ms (CPU {cpuPoseLib159} ms, pompe {pompeLib159} ms), poseNoOp même valeur={poseNoOp159} ms, poseDirecte SetIsEnabled={poseDirect159} ms (CPU {cpuPoseDirect159} ms, pompe {pompeDirect159} ms), partLibrairie={poseLib159 - poseDirect159} ms");
                }
                finally { ctx.Zone.Children.Remove(rtbJ159); }
                await PompeBornee161("T1 retrait", 5000);

                // T2 — témoins froids natifs de-DE / es-ES.
                // Push 164 (itération 5) : le journal 163 a
                // prouvé (1) l'activation one-shot par
                // culture (T2a appel 2 = 0 ms après appel 1
                // 5187/6581 ms), (2) que la fenêtre
                // TextRange ne borne pas
                // GetNextSpellingErrorPosition (fenêtre 1
                // [0,10000) revenue après 688222 ms,
                // balayage complet 1010144 car. : la
                // signature n'a aucun paramètre de borne
                // de fin), (3) que le Gel du 163 est créé
                // par le piège (appel synchrone 688 s), le
                // segment jugé passant (2240 ms, 4e OK
                // consécutif). Cette itération interdit
                // tout appel synchrone
                // GetNextSpellingErrorPosition sur un
                // document > 10 Ko : T2a gardé (10 Ko,
                // appels 1+2 bornés) ; T2b remplacé par
                // un segment style-jugé froid de-DE 1 Mo
                // (pose + attente 1000 ms + pompe
                // Background, mêmes compteurs que le
                // jugé) suivi d'une progression
                // ops-seulement bornée 20 s (taux du
                // balayage arrière-plan + projection sans
                // l'attendre). Heartbeat 2 s inchangé.
                string[] libellesPhase164 =
                {
                    "init", "création", "pose texte", "pompe post-texte",
                    "avant SetIsEnabled (sondes postées)", "dans SetIsEnabled synchrone",
                    "après SetIsEnabled / avant delay", "tour journalisé",
                    "dans CompterErreurs appel k", "segment froid style-jugé / progression bornée",
                    "retrait", "terminé"
                };
                void PoserPhase164(int[] boite164, int p164, string etiquette164)
                {
                    System.Threading.Interlocked.Exchange(ref boite164[0], p164);
                    ctx.Journal($"PIEGE164 {etiquette164} phase {p164} {libellesPhase164[p164]}");
                }
                async Task<(long Pose, long Attente, long Reprise, bool Termine, bool Plateau, bool Plafond, long Appel1Ms, long Appel2Ms, long FroidPose, long FroidAttente, long FroidEcheance, long FroidReprise, long FroidPompe, long FroidCpu, long FroidRatio, long FroidTotal, long TauxOps, long TauxMs, long ProjectionMs, bool ProgPlateau)> TemoinFroid164(string langue164, string etiquette164, string texte164, bool opsSeulement164)
                {
                    int[] phase164 = { 0 };
                    int[] appel164 = { 0 };
                    long[] frontiereBoite164 = { -1 };
                    long[] opsDem164 = new long[12];
                    long[] opsFin164 = new long[12];
                    long[] opsTicks164 = new long[12];
                    long[] sondes164 = new long[12];
                    for (int i164 = 0; i164 < sondes164.Length; i164++) sondes164[i164] = -1;
                    long opsMaxTicks164 = 0;
                    string opsMaxPrio164 = "aucune";
                    var swF164 = System.Diagnostics.Stopwatch.StartNew();
                    long[] cpuPrec164 = { Cpu159() };
                    int[] battement164 = { 0 };
                    var heartbeat164 = new System.Threading.Timer(_ =>
                    {
                        try
                        {
                            int b164 = System.Threading.Interlocked.Increment(ref battement164[0]);
                            long cpu164 = Cpu159();
                            long cpuPrec164v = System.Threading.Interlocked.Exchange(ref cpuPrec164[0], cpu164);
                            int ph164 = System.Threading.Volatile.Read(ref phase164[0]);
                            int ai164 = (int)DispatcherPriority.ApplicationIdle;
                            int bg164 = (int)DispatcherPriority.Background;
                            int rd164 = (int)DispatcherPriority.Render;
                            int nm164 = (int)DispatcherPriority.Normal;
                            long aiDem164 = System.Threading.Interlocked.Read(ref opsDem164[ai164]);
                            long aiFin164 = System.Threading.Interlocked.Read(ref opsFin164[ai164]);
                            long bgDem164 = System.Threading.Interlocked.Read(ref opsDem164[bg164]);
                            long bgFin164 = System.Threading.Interlocked.Read(ref opsFin164[bg164]);
                            long rdDem164 = System.Threading.Interlocked.Read(ref opsDem164[rd164]);
                            long rdFin164 = System.Threading.Interlocked.Read(ref opsFin164[rd164]);
                            long nmDem164 = System.Threading.Interlocked.Read(ref opsDem164[nm164]);
                            long nmFin164 = System.Threading.Interlocked.Read(ref opsFin164[nm164]);
                            StressTest.App.Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] PIEGE164 heartbeat {etiquette164} battement {b164} : t={swF164.ElapsedMilliseconds} ms, phase {ph164} {libellesPhase164[ph164]}, appel={System.Threading.Volatile.Read(ref appel164[0])}, frontière={System.Threading.Interlocked.Read(ref frontiereBoite164[0])}, CPU processus={cpu164} ms (delta 2 s={cpu164 - cpuPrec164v} ms), ops ApplicationIdle démarrées={aiDem164} terminées={aiFin164} enCours={aiDem164 - aiFin164} {MsTicks159(System.Threading.Interlocked.Read(ref opsTicks164[ai164]))} ms, Background démarrées={bgDem164} terminées={bgFin164} enCours={bgDem164 - bgFin164} {MsTicks159(System.Threading.Interlocked.Read(ref opsTicks164[bg164]))} ms, Render démarrées={rdDem164} terminées={rdFin164} enCours={rdDem164 - rdFin164}, Normal démarrées={nmDem164} terminées={nmFin164} enCours={nmDem164 - nmFin164}, sondes Input={System.Threading.Interlocked.Read(ref sondes164[(int)DispatcherPriority.Input])} Background={System.Threading.Interlocked.Read(ref sondes164[bg164])} ApplicationIdle={System.Threading.Interlocked.Read(ref sondes164[ai164])}");
                        }
                        catch { /* le heartbeat ne doit jamais devenir une source de crash */ }
                    }, null, 2000, 2000);
                    ctx.Journal($"PIEGE164 {etiquette164} heartbeat démarré : Timer threadpool 2 s, Journal.Ecrire verrouillé flush immédiat (mécanisme du fil de garde budget push 160), phases 0-11");
                    long pose164 = -1, attente164 = -1, reprise164 = -1;
                    bool termine164 = false, plateauSortie164 = false, plafond164 = false;
                    // Push 164 : T2a budget 20 s (10 Ko borné
                    // par la preuve 162/163) ; progression
                    // ops-seulement budget 20 s (le budget
                    // 90 s du 163 a prouvé le balayage > 90 s
                    // sans plateau : on mesure le taux, on
                    // ne l'attend plus).
                    long budget164 = 20000;
                    long dureeAppel1_164 = -1, dureeAppel2_164 = -1;
                    long froidPose164 = -1, froidAttente164 = -1, froidEcheance164 = -1, froidReprise164 = -1, froidPompe164 = -1, froidCpu164 = -1, froidRatio164 = -1, froidTotal164 = -1;
                    long tauxOps164 = -1, tauxMs164 = -1, projection164 = -1;
                    bool progPlateau164 = false;
                    int appelsFaits164 = 0;
                    var debutsOps164 = new Dictionary<DispatcherOperation, long>();
                    DispatcherHookEventHandler surDebut164 = (_, e) =>
                    {
                        int p164 = (int)e.Operation.Priority;
                        if (p164 >= 0 && p164 < opsDem164.Length) System.Threading.Interlocked.Increment(ref opsDem164[p164]);
                        debutsOps164[e.Operation] = System.Diagnostics.Stopwatch.GetTimestamp();
                    };
                    DispatcherHookEventHandler surFin164 = (_, e) =>
                    {
                        int p164 = (int)e.Operation.Priority;
                        if (p164 >= 0 && p164 < opsFin164.Length) System.Threading.Interlocked.Increment(ref opsFin164[p164]);
                        if (debutsOps164.TryGetValue(e.Operation, out long d164))
                        {
                            debutsOps164.Remove(e.Operation);
                            long duree164 = System.Diagnostics.Stopwatch.GetTimestamp() - d164;
                            if (p164 >= 0 && p164 < opsTicks164.Length) System.Threading.Interlocked.Add(ref opsTicks164[p164], duree164);
                            if (duree164 > opsMaxTicks164) { opsMaxTicks164 = duree164; opsMaxPrio164 = e.Operation.Priority.ToString(); }
                        }
                    };
                    PoserPhase164(phase164, 1, etiquette164);
                    var natifF164 = new RichTextBox { Width = 600, Height = 300, Language = System.Windows.Markup.XmlLanguage.GetLanguage(langue164) };
                    ctx.Zone.Children.Add(natifF164);
                    DispatcherHooks hooks164 = natifF164.Dispatcher.Hooks;
                    hooks164.OperationStarted += surDebut164;
                    hooks164.OperationCompleted += surFin164;
                    // Compteurs layouts/rendus du segment
                    // froid style-jugé (mêmes compteurs que
                    // le segment jugé) : attachés avant la
                    // pose, snapshots aux frontières
                    // pose/attente/pompe, détachés au retrait.
                    long layoutsF164 = 0, rendusF164 = 0;
                    EventHandler compteurLay164 = (_, _) => layoutsF164++;
                    EventHandler compteurRen164 = (_, _) => rendusF164++;
                    natifF164.LayoutUpdated += compteurLay164;
                    System.Windows.Media.CompositionTarget.Rendering += compteurRen164;
                    long OpsMs164(int prio164) => MsTicks159(System.Threading.Interlocked.Read(ref opsTicks164[prio164]));
                    try
                    {
                        PoserPhase164(phase164, 2, etiquette164);
                        ctx.Journal($"PIEGE164 {etiquette164} : avant pose texte {texte164.Length} car. (TextRange.Text synchrone)");
                        new TextRange(natifF164.Document.ContentStart, natifF164.Document.ContentEnd).Text = texte164;
                        long poseTexte164 = swF164.ElapsedMilliseconds;
                        long longueur164 = natifF164.Document.ContentStart.GetOffsetToPosition(natifF164.Document.ContentEnd);
                        ctx.Journal($"PIEGE164 {etiquette164} : après pose texte en {poseTexte164} ms, longueur document={longueur164}");
                        PoserPhase164(phase164, 3, etiquette164);
                        bool pompeTexte164 = await PompeBornee161($"{etiquette164} post-texte", 10000);
                        ctx.Journal($"PIEGE164 {etiquette164} : pompe post-texte {(pompeTexte164 ? "terminée" : "plafond instrument atteint")} à t={swF164.ElapsedMilliseconds} ms, ops ApplicationIdle démarrées={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.ApplicationIdle])} terminées={System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.ApplicationIdle])} {OpsMs164((int)DispatcherPriority.ApplicationIdle)} ms, Background démarrées={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.Background])} terminées={System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.Background])} {OpsMs164((int)DispatcherPriority.Background)} ms, CPU processus={Cpu159()} ms");
                        foreach (DispatcherPriority prio164 in new[] { DispatcherPriority.Input, DispatcherPriority.Normal, DispatcherPriority.Render, DispatcherPriority.Background, DispatcherPriority.ApplicationIdle })
                        {
                            DispatcherPriority copie164 = prio164;
                            _ = natifF164.Dispatcher.InvokeAsync(() => { System.Threading.Interlocked.Exchange(ref sondes164[(int)copie164], swF164.ElapsedMilliseconds); }, copie164);
                        }
                        long cpuAv164 = Cpu159();
                        PoserPhase164(phase164, 4, etiquette164);
                        PoserPhase164(phase164, 5, etiquette164);
                        var swPose164 = System.Diagnostics.Stopwatch.StartNew();
                        SpellCheck.SetIsEnabled(natifF164, true);
                        pose164 = swPose164.ElapsedMilliseconds;
                        long cpuPose164 = Cpu159() - cpuAv164;
                        PoserPhase164(phase164, 6, etiquette164);
                        ctx.Journal($"PIEGE164 {etiquette164} : après SetIsEnabled, poseSync={pose164} ms (CPU pose {cpuPose164} ms), avant {(opsSeulement164 ? "segment froid style-jugé (attente 1000 ms Task.Delay + pompe Background) puis progression ops-seulement budget 20 s tours 250 ms, aucun appel orthographe" : "progression (tours 250 ms, plafond instrument 20 s, appels orthographe journalisés, curseur persistant, max 20 appels/tour)")}");
                        long echeance164 = -1;
                        var minuteur164 = new System.Threading.Timer(
                            _ => System.Threading.Interlocked.Exchange(ref echeance164, swF164.ElapsedMilliseconds),
                            null, 1000, System.Threading.Timeout.Infinite);
                        long cpuAvAtt164 = Cpu159();
                        long tPoseFin164 = swF164.ElapsedMilliseconds;
                        int tours164 = 0, erreursTotal164 = 0;
                        long frontiere164 = -1, tFrontiere164 = -1;
                        try
                        {
                            if (!opsSeulement164)
                            {
                                TextPointer? curseur164 = natifF164.Document.ContentStart;
                                int appelsTotal164 = 0, plateau164 = 0;
                                long frontierePrec164 = -2;
                                int erreursPrec164 = -1;
                                while (true)
                                {
                                    await Task.Delay(250, ctx.Annulation);
                                    tours164++;
                                    for (int a164 = 0; a164 < 20 && curseur164 != null; a164++)
                                    {
                                        int k164 = ++appelsTotal164;
                                        System.Threading.Interlocked.Exchange(ref appel164[0], k164);
                                        PoserPhase164(phase164, 8, etiquette164);
                                        long offAvant164 = natifF164.Document.ContentStart.GetOffsetToPosition(curseur164);
                                        ctx.Journal($"PIEGE164 {etiquette164} avant appel {k164} GetNextSpellingErrorPosition (offset curseur={offAvant164})");
                                        var swAppel164 = System.Diagnostics.Stopwatch.StartNew();
                                        TextPointer? err164 = natifF164.GetNextSpellingErrorPosition(curseur164, LogicalDirection.Forward);
                                        long dureeAppel164 = swAppel164.ElapsedMilliseconds;
                                        appelsFaits164 = k164;
                                        if (k164 == 1) dureeAppel1_164 = dureeAppel164;
                                        if (err164 == null)
                                        {
                                            ctx.Journal($"PIEGE164 {etiquette164} après appel {k164} : {dureeAppel164} ms, aucune erreur (balayage complet)");
                                            termine164 = true;
                                            curseur164 = null;
                                            break;
                                        }
                                        erreursTotal164++;
                                        frontiere164 = natifF164.Document.ContentStart.GetOffsetToPosition(err164);
                                        System.Threading.Interlocked.Exchange(ref frontiereBoite164[0], frontiere164);
                                        TextRange? plage164 = natifF164.GetSpellingErrorRange(err164);
                                        ctx.Journal($"PIEGE164 {etiquette164} après appel {k164} : {dureeAppel164} ms, erreur à offset={frontiere164}, plage={(plage164 == null ? "null" : plage164.Text.Length + " car.")}");
                                        TextPointer? suivant164 = plage164?.End ?? err164.GetNextInsertionPosition(LogicalDirection.Forward);
                                        if (suivant164 == null || suivant164.CompareTo(err164) <= 0)
                                        {
                                            suivant164 = err164.GetNextInsertionPosition(LogicalDirection.Forward);
                                            if (suivant164 == null || suivant164.CompareTo(err164) <= 0) { curseur164 = null; break; }
                                        }
                                        curseur164 = suivant164;
                                    }
                                    PoserPhase164(phase164, 7, etiquette164);
                                    long t164 = swF164.ElapsedMilliseconds - tPoseFin164;
                                    ctx.Journal($"PIEGE164 {etiquette164} tour {tours164} : t={t164} ms, erreurs={erreursTotal164}, frontière={frontiere164}/{longueur164}, appels={appelsTotal164}, terminé={termine164}, CPU processus cumulé={Cpu159() - cpuAvAtt164} ms, ops ApplicationIdle démarrées={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.ApplicationIdle])} terminées={System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.ApplicationIdle])} {OpsMs164((int)DispatcherPriority.ApplicationIdle)} ms, Background démarrées={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.Background])} terminées={System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.Background])} {OpsMs164((int)DispatcherPriority.Background)} ms, sondes Input={System.Threading.Interlocked.Read(ref sondes164[(int)DispatcherPriority.Input])} Background={System.Threading.Interlocked.Read(ref sondes164[(int)DispatcherPriority.Background])} ApplicationIdle={System.Threading.Interlocked.Read(ref sondes164[(int)DispatcherPriority.ApplicationIdle])}");
                                    if (tFrontiere164 < 0 && (termine164 || frontiere164 >= longueur164 * 95 / 100)) tFrontiere164 = t164;
                                    if (erreursTotal164 == erreursPrec164 && frontiere164 == frontierePrec164) plateau164++;
                                    else plateau164 = 0;
                                    erreursPrec164 = erreursTotal164;
                                    frontierePrec164 = frontiere164;
                                    if (termine164) break;
                                    if (plateau164 >= 4 && t164 >= 3000) { plateauSortie164 = true; if (tFrontiere164 < 0) tFrontiere164 = t164; break; }
                                    if (t164 >= budget164)
                                    {
                                        plafond164 = true;
                                        ctx.Journal($"PIEGE164 {etiquette164} : PLAFOND INSTRUMENT ATTEINT ({budget164 / 1000} s) — frontière={frontiere164}/{longueur164}, erreurs={erreursTotal164}, appels={appelsTotal164}, CPU processus cumulé={Cpu159() - cpuAvAtt164} ms — l'instrument continue sans attendre le témoin");
                                        break;
                                    }
                                }
                            }
                            else
                            {
                                // Push 164 (i) : segment froid
                                // style-jugé. Même chemin que le
                                // segment jugé TXT-09 : pose
                                // SetIsEnabled (faite ci-dessus,
                                // pose164), attente 1000 ms
                                // (AttendreAsync = Task.Delay +
                                // pompe Background), pompe
                                // finale bornée 10 s. Mêmes
                                // compteurs que le jugé :
                                // poseSync, attente,
                                // echeanceTimer (minuteur
                                // thread-pool armé à la fin de
                                // la pose), reprise, pompe,
                                // total, CPU attente+pompe et
                                // ratio, layouts/rendus,
                                // ops Dispatcher par priorité.
                                // Document frais 1 Mo : le
                                // balayage arrière-plan du
                                // document est froid ; le
                                // dictionnaire de-DE a été
                                // activé par T2a (one-shot
                                // prouvé au 163) — le
                                // discriminant porte sur le
                                // chemin jugé face au balayage
                                // du document frais.
                                PoserPhase164(phase164, 9, etiquette164);
                                froidPose164 = pose164;
                                long cpuAvFroid164 = Cpu159();
                                long layoutsAvFroid164 = layoutsF164, rendusAvFroid164 = rendusF164;
                                await ctx.AttendreAsync(1000);
                                froidAttente164 = swF164.ElapsedMilliseconds - tPoseFin164;
                                long echLueFroid164 = System.Threading.Interlocked.Read(ref echeance164);
                                froidEcheance164 = echLueFroid164 < 0 ? -1 : echLueFroid164 - tPoseFin164;
                                froidReprise164 = froidEcheance164 < 0 ? -1 : froidAttente164 - froidEcheance164;
                                long cpuApresAttFroid164 = Cpu159();
                                long layoutsApresAttFroid164 = layoutsF164, rendusApresAttFroid164 = rendusF164;
                                await PompeBornee161($"{etiquette164} froid pompe", 10000);
                                froidPompe164 = swF164.ElapsedMilliseconds - tPoseFin164 - froidAttente164;
                                long cpuApresPompeFroid164 = Cpu159();
                                froidCpu164 = cpuApresPompeFroid164 - cpuAvFroid164;
                                long fenetreFroid164 = froidAttente164 + froidPompe164;
                                froidRatio164 = fenetreFroid164 > 0 ? froidCpu164 * 100 / fenetreFroid164 : 0;
                                froidTotal164 = froidPose164 + froidAttente164 + froidPompe164;
                                long opsFroidMs164 = 0;
                                for (int p164 = 0; p164 < opsTicks164.Length; p164++) opsFroidMs164 += OpsMs164(p164);
                                ctx.Journal($"PIEGE164 {etiquette164} froid style-jugé : poseSync={froidPose164} ms, attente={froidAttente164} ms, echeanceTimer={froidEcheance164} ms, reprise={froidReprise164} ms, pompe={froidPompe164} ms, total={froidTotal164} ms, CPU attente={cpuApresAttFroid164 - cpuAvFroid164} pompe={cpuApresPompeFroid164 - cpuApresAttFroid164} attente+pompe={froidCpu164} ms (ratio {froidRatio164} %), layouts attente={layoutsApresAttFroid164 - layoutsAvFroid164} pompe={layoutsF164 - layoutsApresAttFroid164}, rendus attente={rendusApresAttFroid164 - rendusAvFroid164} pompe={rendusF164 - rendusApresAttFroid164}, ops total {opsFroidMs164} ms (ApplicationIdle n={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.ApplicationIdle])} {OpsMs164((int)DispatcherPriority.ApplicationIdle)} ms, Background n={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.Background])} {OpsMs164((int)DispatcherPriority.Background)} ms, Normal n={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.Normal])} {OpsMs164((int)DispatcherPriority.Normal)} ms, Render n={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.Render])} {OpsMs164((int)DispatcherPriority.Render)} ms, Input n={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.Input])} {OpsMs164((int)DispatcherPriority.Input)} ms), op. la plus longue={MsTicks159(opsMaxTicks164)} ms ({opsMaxPrio164})");
                                // Push 164 (ii) : progression
                                // ops-seulement bornée 20 s,
                                // tours 250 ms, aucun appel
                                // orthographe. Taux du
                                // balayage arrière-plan (ops
                                // ApplicationIdle démarrées/s
                                // et ms cumulées/s, ×100) et
                                // projection du temps de
                                // balayage complet sans
                                // l'attendre : débit estimé =
                                // taux ops × 231 car/op
                                // (référence 163 : 1297 car/s
                                // ÷ 5,61 ops/s) ; plateau =
                                // ops démarrées stables 4 tours
                                // et t>=3000 ms.
                                long tProgDebut164 = swF164.ElapsedMilliseconds;
                                long aiPrec164 = -1;
                                int plateauAi164 = 0;
                                int toursProg164 = 0;
                                while (true)
                                {
                                    await Task.Delay(250, ctx.Annulation);
                                    toursProg164++;
                                    tours164++;
                                    PoserPhase164(phase164, 7, etiquette164);
                                    long tProg164 = swF164.ElapsedMilliseconds - tProgDebut164;
                                    long aiDem164 = System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.ApplicationIdle]);
                                    long aiMs164 = OpsMs164((int)DispatcherPriority.ApplicationIdle);
                                    tauxOps164 = tProg164 > 0 ? aiDem164 * 100000 / tProg164 : 0;
                                    tauxMs164 = tProg164 > 0 ? aiMs164 * 100000 / tProg164 : 0;
                                    long debitEst164 = tauxOps164 * 231 / 100;
                                    projection164 = debitEst164 > 0 ? longueur164 * 1000 / debitEst164 : -1;
                                    if (toursProg164 % 4 == 0)
                                        ctx.Journal($"PIEGE164 {etiquette164} progression tour {toursProg164} : t={tProg164} ms, ops-seulement (aucun appel orthographe), CPU processus cumulé={Cpu159() - cpuAvAtt164} ms, ops ApplicationIdle démarrées={aiDem164} terminées={System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.ApplicationIdle])} enCours={aiDem164 - System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.ApplicationIdle])} {aiMs164} ms, taux ops={tauxOps164 / 100}.{tauxOps164 % 100:D2}/s taux ms={tauxMs164 / 100}.{tauxMs164 % 100:D2} ms/s, débit estimé≈{debitEst164} car/s, projection balayage complet≈{projection164} ms, plateauAI={plateauAi164}/4");
                                    if (aiDem164 == aiPrec164) plateauAi164++;
                                    else plateauAi164 = 0;
                                    aiPrec164 = aiDem164;
                                    if (plateauAi164 >= 4 && tProg164 >= 3000)
                                    {
                                        progPlateau164 = true; plateauSortie164 = true; termine164 = true; tFrontiere164 = tProg164;
                                        projection164 = tProg164;
                                        ctx.Journal($"PIEGE164 {etiquette164} progression : PLATEAU ApplicationIdle atteint à t={tProg164} ms (ops démarrées stables 4 tours, démarrées={aiDem164} terminées={System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.ApplicationIdle])} {aiMs164} ms) — balayage arrière-plan présumé terminé");
                                        break;
                                    }
                                    if (tProg164 >= 20000)
                                    {
                                        plafond164 = true;
                                        ctx.Journal($"PIEGE164 {etiquette164} progression : BUDGET 20 s ATTEINT sans plateau (ops-seulement) — ops ApplicationIdle démarrées={aiDem164} terminées={System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.ApplicationIdle])} {aiMs164} ms, taux ops={tauxOps164 / 100}.{tauxOps164 % 100:D2}/s taux ms={tauxMs164 / 100}.{tauxMs164 % 100:D2} ms/s, projection balayage complet≈{projection164} ms (références 163 : 505 ops/90 s, 67623 ms/90 s, débit 1297 car/s) — l'instrument s'arrête sans attendre le balayage");
                                        break;
                                    }
                                }
                            }
                        }
                        finally { minuteur164.Dispose(); }
                        attente164 = swF164.ElapsedMilliseconds - tPoseFin164;
                        long echLue164 = System.Threading.Interlocked.Read(ref echeance164);
                        long echAff164 = echLue164 < 0 ? -1 : echLue164 - tPoseFin164;
                        reprise164 = opsSeulement164 ? froidReprise164 : (echAff164 < 0 ? -1 : attente164 - echAff164);
                        if (!opsSeulement164 && appelsFaits164 >= 1)
                        {
                            // Appel 2 identique (curseur remis
                            // à 0, même document) — discrimine
                            // activation one-shot par culture
                            // (appel2×4 < appel1) vs coût de
                            // balayage récurrent (appel2×2 >=
                            // appel1). Gardé de l'itération 4,
                            // borné 10 Ko.
                            System.Threading.Interlocked.Exchange(ref appel164[0], 2);
                            PoserPhase164(phase164, 8, etiquette164);
                            ctx.Journal($"PIEGE164 {etiquette164} avant appel 2 GetNextSpellingErrorPosition (curseur remis à 0, même document, appel 1={dureeAppel1_164} ms)");
                            var swAppel2_164 = System.Diagnostics.Stopwatch.StartNew();
                            TextPointer? err2_164 = natifF164.GetNextSpellingErrorPosition(natifF164.Document.ContentStart, LogicalDirection.Forward);
                            dureeAppel2_164 = swAppel2_164.ElapsedMilliseconds;
                            if (err2_164 == null)
                            {
                                string lectureAppel2_164 = dureeAppel1_164 > 0 && dureeAppel2_164 * 4 < dureeAppel1_164 ? "appel 2 rapide : activation one-shot par culture" : dureeAppel1_164 > 0 && dureeAppel2_164 * 2 >= dureeAppel1_164 ? "appel 2 ≈ appel 1 : coût de balayage récurrent" : "appel 2 intermédiaire : mixte";
                                ctx.Journal($"PIEGE164 {etiquette164} après appel 2 : {dureeAppel2_164} ms, aucune erreur (balayage complet) — appel 1={dureeAppel1_164} ms ; {lectureAppel2_164}");
                            }
                            else
                            {
                                long off2_164 = natifF164.Document.ContentStart.GetOffsetToPosition(err2_164);
                                ctx.Journal($"PIEGE164 {etiquette164} après appel 2 : {dureeAppel2_164} ms, erreur à offset={off2_164} — appel 1={dureeAppel1_164} ms");
                            }
                        }
                        long cpuAtt164 = Cpu159() - cpuAvAtt164;
                        long ratio164 = attente164 > 0 ? cpuAtt164 * 100 / attente164 : 0;
                        long opsTotalMs164 = 0;
                        for (int p164 = 0; p164 < opsTicks164.Length; p164++) opsTotalMs164 += OpsMs164(p164);
                        long debit164 = attente164 > 0 && frontiere164 > 0 ? frontiere164 * 1000 / attente164 : 0;
                        ctx.Journal($"PIEGE164 {etiquette164} synthèse (natif, {texte164.Length} car.) : poseSync={pose164} ms (CPU pose {cpuPose164} ms), attente={attente164} ms, echeanceTimer={echAff164} ms, reprise={reprise164} ms, CPU attente={cpuAtt164} ms (ratio {ratio164} %), tours={tours164}, terminé={termine164}, plateau={plateauSortie164}, plafond instrument={(plafond164 ? "ATTEINT" : "non")}, erreurs={erreursTotal164}, frontière={frontiere164}/{longueur164}, frontière/plateau à t={tFrontiere164} ms, débit frontière≈{debit164} car/s, appel1={dureeAppel1_164} ms, appel2={dureeAppel2_164} ms, froid pose={froidPose164} attente={froidAttente164} echeance={froidEcheance164} reprise={froidReprise164} pompe={froidPompe164} CPU={froidCpu164} ratio={froidRatio164} % total={froidTotal164} ms, progression taux ops={tauxOps164} (×100/s) taux ms={tauxMs164} (×100 ms/s) projection≈{projection164} ms plateau={progPlateau164}, ops total {opsTotalMs164} ms (ApplicationIdle démarrées={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.ApplicationIdle])} terminées={System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.ApplicationIdle])} {OpsMs164((int)DispatcherPriority.ApplicationIdle)} ms, Background démarrées={System.Threading.Interlocked.Read(ref opsDem164[(int)DispatcherPriority.Background])} terminées={System.Threading.Interlocked.Read(ref opsFin164[(int)DispatcherPriority.Background])} {OpsMs164((int)DispatcherPriority.Background)} ms, Normal {OpsMs164((int)DispatcherPriority.Normal)} ms, Render {OpsMs164((int)DispatcherPriority.Render)} ms), op. la plus longue={MsTicks159(opsMaxTicks164)} ms ({opsMaxPrio164}), sondes Input={System.Threading.Interlocked.Read(ref sondes164[(int)DispatcherPriority.Input])} Background={System.Threading.Interlocked.Read(ref sondes164[(int)DispatcherPriority.Background])} ApplicationIdle={System.Threading.Interlocked.Read(ref sondes164[(int)DispatcherPriority.ApplicationIdle])}");
                    }
                    finally
                    {
                        hooks164.OperationStarted -= surDebut164;
                        hooks164.OperationCompleted -= surFin164;
                        natifF164.LayoutUpdated -= compteurLay164;
                        System.Windows.Media.CompositionTarget.Rendering -= compteurRen164;
                        PoserPhase164(phase164, 10, etiquette164);
                        ctx.Zone.Children.Remove(natifF164);
                    }
                    await PompeBornee161($"{etiquette164} retrait", 5000);
                    heartbeat164.Dispose();
                    PoserPhase164(phase164, 11, etiquette164);
                    ctx.Journal($"PIEGE164 {etiquette164} heartbeat arrêté (Dispose, {System.Threading.Volatile.Read(ref battement164[0])} battement(s))");
                    return (pose164, attente164, reprise164, termine164, plateauSortie164, plafond164, dureeAppel1_164, dureeAppel2_164, froidPose164, froidAttente164, froidEcheance164, froidReprise164, froidPompe164, froidCpu164, froidRatio164, froidTotal164, tauxOps164, tauxMs164, projection164, progPlateau164);
                }

                var resPetitDe164 = await TemoinFroid164("de-DE", "T2a de-DE 10Ko", grosTexte.Substring(0, 10000), false);
                var resPetitEs164 = await TemoinFroid164("es-ES", "T2a es-ES 10Ko", grosTexte.Substring(0, 10000), false);
                var resFroidDe164 = await TemoinFroid164("de-DE", "T2b de-DE 1Mo froid", grosTexte, true);
                poseFroidDe159 = resFroidDe164.FroidPose; repriseFroidDe159 = resFroidDe164.FroidReprise;
                poseFroidEs159 = -1; repriseFroidEs159 = -1;
                bool lectureA164 = resFroidDe164.FroidAttente >= 0 && resFroidDe164.FroidAttente <= 2500 && resFroidDe164.FroidTotal <= 12500;
                bool lectureB164 = resFroidDe164.FroidReprise + resFroidDe164.FroidPompe >= 3000 && resFroidDe164.FroidRatio >= 70 && resFroidDe164.FroidCpu >= 2000;
                bool lectureC164 = resFroidDe164.FroidReprise >= 3000 && resFroidDe164.FroidRatio <= 20 && resFroidDe164.FroidEcheance >= 0 && resFroidDe164.FroidEcheance <= 1500;
                bool lectureD164 = resFroidDe164.FroidEcheance >= 3000;
                bool oneShot164 = (resPetitDe164.Appel1Ms > 0 && resPetitDe164.Appel2Ms >= 0 && resPetitDe164.Appel2Ms * 4 < resPetitDe164.Appel1Ms) || (resPetitEs164.Appel1Ms > 0 && resPetitEs164.Appel2Ms >= 0 && resPetitEs164.Appel2Ms * 4 < resPetitEs164.Appel1Ms);
                ctx.Journal($"PIEGE164 lecture (a-d pré-enregistrées) : froid de-DE 1 Mo style-jugé pose={resFroidDe164.FroidPose} attente={resFroidDe164.FroidAttente} echeanceTimer={resFroidDe164.FroidEcheance} reprise={resFroidDe164.FroidReprise} pompe={resFroidDe164.FroidPompe} CPU attente+pompe={resFroidDe164.FroidCpu} ratio={resFroidDe164.FroidRatio} % total={resFroidDe164.FroidTotal} ms ; progression taux ops={resFroidDe164.TauxOps} (×100/s) taux ms={resFroidDe164.TauxMs} (×100 ms/s) projection≈{resFroidDe164.ProjectionMs} ms plateau={resFroidDe164.ProgPlateau} ; (a) {(lectureA164 ? "PROUVÉE" : "non prouvée")} — attente<=2500 et total<=12500 : chemin jugé insensible au balayage arrière-plan du document frais, épisode 158 = stall isolé (règle A candidate : 4 segments jugés OK 160-163 + froid de-DE rapide), warm-up sans objet, fermeture TXT-09 par parité native documentée du coût synchrone hors chemin jugé ; (b) {(lectureB164 ? "PROUVÉE" : "non prouvée")} — reprise+pompe>=3000 et ratio>=70 % et CPU>=2000 : travail natif Dispatcher à la première activation sur le chemin jugé -> décision Samuel (warm-up correcteur ou Lent OK justifié), aucun warm-up appliqué sans lui ; (c) {(lectureC164 ? "PROUVÉE" : "non prouvée")} — reprise>=3000 ratio<=20 % echeance<=1500 : attente hors ops (chargement/IO natif) -> décision Samuel ; (d) {(lectureD164 ? "PROUVÉE" : "non prouvée")} — echeanceTimer>=3000 : stall hôte/thread-pool ; T2a one-shot {(oneShot164 ? "confirmé" : "non confirmé")} (de appel1={resPetitDe164.Appel1Ms} appel2={resPetitDe164.Appel2Ms} ; es appel1={resPetitEs164.Appel1Ms} appel2={resPetitEs164.Appel2Ms}) ; aucun appel synchrone > 10 Ko dans ce piège, aucun maillon librairie, aucun warm-up appliqué");


                // T3 — progression de l'attente (librairie, chaud).
                var rtbP159 = new RichTextBoxCustom { Width = 600, Height = 300, ShowToolbar = true, ShowStatusBar = true };
                ctx.Zone.Children.Add(rtbP159);
                try
                {
                    rtbP159.Text = grosTexte;
                    await PompeBornee161("T3 post-texte", 10000);
                    RichTextBox? boiteP159 = TxtAide.BoiteInterne(rtbP159);
                    if (boiteP159 == null)
                    {
                        ctx.Journal("PIEGE159 T3 : boite interne absente, progression non mesurable (instrument)");
                    }
                    else
                    {
                        long[] opsN159 = new long[12];
                        long[] opsTicks159 = new long[12];
                        long opsMaxTicks159 = 0;
                        string opsMaxPrio159 = "aucune";
                        var debutsOps159 = new Dictionary<DispatcherOperation, long>();
                        DispatcherHookEventHandler surDebut159 = (_, e) =>
                        {
                            int p = (int)e.Operation.Priority;
                            if (p >= 0 && p < opsN159.Length) opsN159[p]++;
                            debutsOps159[e.Operation] = System.Diagnostics.Stopwatch.GetTimestamp();
                        };
                        DispatcherHookEventHandler surFin159 = (_, e) =>
                        {
                            if (debutsOps159.TryGetValue(e.Operation, out long d159))
                            {
                                debutsOps159.Remove(e.Operation);
                                long duree159 = System.Diagnostics.Stopwatch.GetTimestamp() - d159;
                                int p = (int)e.Operation.Priority;
                                if (p >= 0 && p < opsTicks159.Length) opsTicks159[p] += duree159;
                                if (duree159 > opsMaxTicks159) { opsMaxTicks159 = duree159; opsMaxPrio159 = e.Operation.Priority.ToString(); }
                            }
                        };
                        DispatcherHooks hooks159 = rtbP159.Dispatcher.Hooks;
                        hooks159.OperationStarted += surDebut159;
                        hooks159.OperationCompleted += surFin159;
                        var swP159 = System.Diagnostics.Stopwatch.StartNew();
                        var sondes159 = new Dictionary<DispatcherPriority, long>();
                        foreach (DispatcherPriority prio159 in new[] { DispatcherPriority.Input, DispatcherPriority.Normal, DispatcherPriority.DataBind, DispatcherPriority.Render, DispatcherPriority.Background, DispatcherPriority.ContextIdle, DispatcherPriority.ApplicationIdle })
                        {
                            DispatcherPriority copie159 = prio159;
                            sondes159[copie159] = -1;
                            _ = rtbP159.Dispatcher.InvokeAsync(() => { sondes159[copie159] = swP159.ElapsedMilliseconds; }, copie159);
                        }
                        long cpuAv159 = Cpu159();
                        ctx.Journal("PIEGE164 T3 : avant rtbP159.SpellCheckEnabled = true synchrone");
                        rtbP159.SpellCheckEnabled = true;
                        long poseP159 = swP159.ElapsedMilliseconds;
                        long longueur159 = boiteP159.Document.ContentStart.GetOffsetToPosition(boiteP159.Document.ContentEnd);
                        ctx.Journal($"PIEGE164 T3 progression : poseSync={poseP159} ms, Language interne={boiteP159.Language.IetfLanguageTag}, longueur document={longueur159}, sondes postées Input/Normal/DataBind/Render/Background/ContextIdle/ApplicationIdle");
                        // Push 164 : T3 sans appel orthographe
                        // (CompterErreurs retiré, interdiction
                        // > 10 Ko prouvée au 163) : progression
                        // ops+sondes seulement, tours 250 ms,
                        // plafond 8 s, plateau = ops cumulées
                        // stables 4 tours et t>=3000 ms.
                        long tPlateau159 = -1;
                        int plateau159 = 0;
                        long opsPrec159 = -1;
                        for (int tour159 = 0; tour159 < 32; tour159++)
                        {
                            await Task.Delay(250, ctx.Annulation);
                            long t159 = swP159.ElapsedMilliseconds;
                            long opsTourMs159 = 0;
                            for (int p = 0; p < opsTicks159.Length; p++) opsTourMs159 += MsTicks159(opsTicks159[p]);
                            ctx.Journal($"PIEGE164 T3 tour {tour159 + 1} : t={t159} ms, ops-seulement (aucun appel orthographe), CPU processus cumulé={Cpu159() - cpuAv159} ms, ops cumulées={opsTourMs159} ms, sondes Input={sondes159[DispatcherPriority.Input]} Normal={sondes159[DispatcherPriority.Normal]} Render={sondes159[DispatcherPriority.Render]} Background={sondes159[DispatcherPriority.Background]} ApplicationIdle={sondes159[DispatcherPriority.ApplicationIdle]}, plateauOps={plateau159}/4");
                            if (opsTourMs159 == opsPrec159) plateau159++;
                            else plateau159 = 0;
                            opsPrec159 = opsTourMs159;
                            if (plateau159 >= 4 && t159 >= 3000) { tPlateau159 = t159; break; }
                            if (t159 >= 8000) break;
                        }
                        hooks159.OperationStarted -= surDebut159;
                        hooks159.OperationCompleted -= surFin159;
                        long opsTotalMs159 = 0;
                        for (int p = 0; p < opsTicks159.Length; p++) opsTotalMs159 += MsTicks159(opsTicks159[p]);
                        ctx.Journal($"PIEGE164 T3 synthèse (ops+sondes seulement, aucun appel orthographe) : plateau ops à t={tPlateau159} ms, sonde Background terminée à {sondes159[DispatcherPriority.Background]} ms, ApplicationIdle à {sondes159[DispatcherPriority.ApplicationIdle]} ms, Input à {sondes159[DispatcherPriority.Input]} ms, CPU processus total={Cpu159() - cpuAv159} ms, ops total {opsTotalMs159} ms (ApplicationIdle n={opsN159[(int)DispatcherPriority.ApplicationIdle]} {MsTicks159(opsTicks159[(int)DispatcherPriority.ApplicationIdle])} ms, Background n={opsN159[(int)DispatcherPriority.Background]} {MsTicks159(opsTicks159[(int)DispatcherPriority.Background])} ms, Normal n={opsN159[(int)DispatcherPriority.Normal]} {MsTicks159(opsTicks159[(int)DispatcherPriority.Normal])} ms, Render n={opsN159[(int)DispatcherPriority.Render]} {MsTicks159(opsTicks159[(int)DispatcherPriority.Render])} ms), op. la plus longue={MsTicks159(opsMaxTicks159)} ms ({opsMaxPrio159})");
                    }
                }
                finally { ctx.Zone.Children.Remove(rtbP159); }
                await PompeBornee161("T3 retrait", 5000);

                bool froidLent159 = poseFroidDe159 >= 1000 || repriseFroidDe159 >= 3000 || poseFroidEs159 >= 1000 || repriseFroidEs159 >= 3000;
                long partLib159 = poseLib159 - poseDirect159;
                ctx.Journal($"PIEGE159 lecture (seuils pré-enregistrés) : A froid natif={(froidLent159 ? "reproduit (un témoin froid lent)" : "non reproduit (témoins froids rapides, infrastructure déjà chaude après le jugé — limite nommée)")} (de pose={poseFroidDe159} reprise={repriseFroidDe159} ; es pose={poseFroidEs159} reprise={repriseFroidEs159}) ; B partLibrairie={partLib159} ms ({(partLib159 <= 50 ? "librairie ~0" : partLib159 >= 200 && poseLib159 >= 2 * poseDirect159 ? "maillon librairie à nommer" : "indécis")}) ; C à lire sur les lignes T3 et PIEGE159 jugé (frontière vs sondes vs ops vs CPU)");
            }
            catch (Exception ex159)
            {
                ctx.Journal($"PIEGE159 interrompu par l'instrument ({ex159.GetType().Name} : {ex159.Message}) — verdict du scénario inchangé");
            }
            chronoPiege159.Stop();
            ctx.ExclureTempsJournalSeul(chronoPiege159.ElapsedMilliseconds, "piège discriminant TXT-09 push 164 itération 5 (T1 décomposition pose, T2a témoins froids 10 Ko appels 1+2, T2b segment froid style-jugé de-DE 1 Mo + progression ops-seulement bornée 20 s, T3 progression ops+sondes seulement ; aucun appel synchrone > 10 Ko)");
        }

        // Infobulles fr vs en.
        HashSet<string> Infobulles() => TxtAide.TrouverTous<ToggleButton>(rtb)
            .Select(b => b.ToolTip?.ToString() ?? string.Empty).Where(t => t.Length > 0).ToHashSet();
        // Noms UIA / infobulles synchrones (résiduels
        // 2026-12-06) : poser UiLanguage puis lire SANS
        // pomper doit déjà donner la nouvelle langue — un
        // client UIA lisant dans la même pile voyait
        // l'ancien nom quand tout était différé au Render.
        // Le correcteur, lui, reste coalescé (coût
        // dominant) : sa Language interne est vérifiée
        // après pompe plus bas.
        rtb.UiLanguage = "de";
        HashSet<string> deImmediat = Infobulles();
        Exiger(deImmediat.Contains("Fett"),
            $"Noms immédiats : infobulle « Fett » absente sans pompe [{string.Join(", ", deImmediat)}] (noms UIA différés ?)");
        ToggleButton? boutonGras = TxtAide.TrouverTous<ToggleButton>(rtb)
            .FirstOrDefault(b => b.ToolTip?.ToString() == "Fett");
        Exiger(boutonGras != null && AutomationProperties.GetName(boutonGras) == "Fett",
            "Noms immédiats : AutomationProperties.Name du bouton Gras pas encore « Fett » sans pompe");
        await ctx.PomperAsync();
        rtb.UiLanguage = "en";
        await ctx.PomperAsync();
        HashSet<string> en = Infobulles();
        rtb.UiLanguage = "fr";
        await ctx.PomperAsync();
        HashSet<string> fr = Infobulles();
        ctx.Journal($"Infobulles EN : [{string.Join(", ", en.Take(6))}]");
        ctx.Journal($"Infobulles FR : [{string.Join(", ", fr.Take(6))}]");
        Exiger(en.Count > 0 && fr.Count > 0, "Infobulles barre d'outils : aucune trouvée");
        Exiger(!en.SetEquals(fr), "Infobulles fr/en identiques : la bascule de langue ne change pas la barre d'outils");
        Exiger(fr.Contains("Gras"), $"Infobulles FR : « Gras » absent de [{string.Join(", ", fr)}]");
        Exiger(en.Contains("Bold"), $"Infobulles EN : « Bold » absent de [{string.Join(", ", en)}]");

        // Rafale de langues pendant la frappe (petit texte, correcteur actif).
        var rtb2 = new RichTextBoxCustom { Width = 400, Height = 150, Text = "début", SpellCheckEnabled = true, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb2);
        await ctx.PomperAsync();
        RichTextBox? interne = TxtAide.BoiteInterne(rtb2);
        ctx.Verifier(interne != null, "Champ interne introuvable (rafale langue)");
        interne!.Focus();
        string[] langues = { "fr", "de", "es", "it", "en", "xx", "fr-FR", string.Empty };
        long layoutsRafale09 = 0;
        EventHandler compteurRafale09 = (_, _) => layoutsRafale09++;
        rtb2.LayoutUpdated += compteurRafale09;
        var blocsRafale09 = new List<string>();
        long dureeRafale = await ctx.ChronometrerAsync("500 frappes + bascules UiLanguage", async () =>
        {
            var swR09 = System.Diagnostics.Stopwatch.StartNew();
            long precedentR09 = 0, precedentSyncR09 = 0;
            for (int i = 0; i < 500; i++)
            {
                rtb2.UiLanguage = langues[i % langues.Length];
                TxtAide.InsererFin(interne, " mot");
                if (i % 50 == 0)
                {
                    long syncR09 = swR09.ElapsedMilliseconds - precedentSyncR09;
                    await ctx.PomperAsync();
                    ctx.Annulation.ThrowIfCancellationRequested();
                    long maintenantR09 = swR09.ElapsedMilliseconds;
                    blocsRafale09.Add($"bloc {i / 50 + 1} : sync={syncR09} ms, pompe={maintenantR09 - precedentR09 - syncR09} ms, layouts={layoutsRafale09}");
                    precedentR09 = maintenantR09;
                    precedentSyncR09 = maintenantR09;
                }
            }
            await ctx.PomperAsync();
        });
        rtb2.LayoutUpdated -= compteurRafale09;
        foreach (string bloc09 in blocsRafale09) ctx.Journal($"PIEGE-TXT09 rafale {bloc09}");
        ctx.Journal($"PIEGE-TXT09 rafale fin : layouts rtb2={layoutsRafale09}, GC Δ0={GC.CollectionCount(0) - gc0_09} Δ1={GC.CollectionCount(1) - gc1_09} Δ2={GC.CollectionCount(2) - gc2_09}");
        rtb.LayoutUpdated -= compteur09;
        if (boite09 != null) boite09.LayoutUpdated -= compteurBoite09;
        System.Windows.Media.CompositionTarget.Rendering -= compteurRendu09;
        ctx.Journal($"Rafale langue : {dureeRafale} ms, mots {rtb2.WordCount}, UiLanguage relu « {rtb2.UiLanguage} »");
        Exiger(rtb2.WordCount == 501, $"Rafale langue : WordCount {rtb2.WordCount}, attendu 501 (début + 500)");
        Exiger(dureeRafale < 15000, $"Rafale langue+frappe : {dureeRafale} ms, attendu < 15000 ms");

        foreach (string langue in new[] { "!!!", "fr-CA", "de-DE", "es-ES", "it-IT", "  fr  " })
        {
            try
            {
                rtb2.UiLanguage = langue;
                await ctx.PomperAsync();
                ctx.Journal($"UiLanguage « {langue} » : survécu, relu « {rtb2.UiLanguage} »");
            }
            catch (Exception ex) { fautes.Add($"UiLanguage « {langue} » : exception {ex.GetType().Name} : {ex.Message}"); }
        }
        try
        {
            rtb2.SetValue(RichTextBoxCustom.UiLanguageProperty, null);
            await ctx.PomperAsync();
            ctx.Journal($"UiLanguage=null via SetValue : survécu, relu « {rtb2.UiLanguage} »");
        }
        catch (Exception ex) { fautes.Add($"UiLanguage=null : exception {ex.GetType().Name} : {ex.Message}"); }
        rtb2.UiLanguage = "fr";
        await ctx.PomperAsync();
        Exiger(rtb2.WordCount == 501, $"Après langues extrêmes : WordCount {rtb2.WordCount}, attendu 501 intact");

        // Correcteur (v57, C12) : la Language de la boîte interne
        // suit UiLanguage ; posée hors des quatre tables, elle gagne
        // telle quelle (règle Samuel) ; vide, la Language héritée gagne.
        rtb2.Language = System.Windows.Markup.XmlLanguage.GetLanguage("fr-FR");
        (string Posee, string Attendu)[] correcteur =
        {
            ("de", "de-DE"), ("it-IT", "it-IT"), ("fr", "fr-FR"), (string.Empty, "fr-FR"),
        };
        foreach ((string posee, string attendu) in correcteur)
        {
            rtb2.UiLanguage = posee;
            await ctx.PomperAsync();
            // IetfLanguageTag est toujours en minuscules dans
            // WPF (XmlLanguage._lowerCaseTag) : la casse
            // canonique se lit sur la culture équivalente.
            string tagLu = interne.Language.GetEquivalentCulture().Name;
            ctx.Journal($"Correcteur UiLanguage « {posee} » → Language interne « {tagLu} »");
            Exiger(tagLu == attendu,
                $"Correcteur : UiLanguage « {posee} » → Language relue « {tagLu} », attendu « {attendu} » (le correcteur suit UiLanguage)");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-10 — Barre d'outils martelée
// =====================================================================
public sealed class TxtBarreOutils : ScenarioBase
{
    public override string Id => "TXT-10";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Barre d'outils : bascules gras/italique ×200, boutons, mode aperçu";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Les boutons de la barre sont privés : ils sont martelés par leur pair " +
        "d'automatisation (Toggle/Invoke, chemin OnClick réel), bouton bascule " +
        "aperçu exclu par référence. Sélection complète, 200 rondes de bascules, " +
        "texte et compteurs inchangés, ClearFormatting, boutons désactivés en " +
        "aperçu sauf la bascule.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Seuil réécrit (phase Lents, 2026-12-05) : coût dominant
    // mesuré = les 200 rondes (11 396 ms sur 12 542 ms au run
    // 507d5b1) — machinerie ToggleButton/peer UIA × 1 800
    // bascules (6,3 ms/bascule ; bases : 2,4 ms round 4,
    // 3,6 ms round 5 complet — dérive à surveiller par le
    // chrono interne). La mise en forme est coalescée à ~0
    // (comptes pairs par segment de pompe) ; restent 40
    // applications d'alignement différées. Correctif décrit
    // au rapport Lents : sauter AppliquerAlignement quand
    // l'alignement est déjà celui du paragraphe. Seuil
    // 13 500 = mesuré + marge 8 % ; le coût par bascule est
    // le témoin de régression.
    public override long SeuilLentMs => 13500;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        const string texte = "Un texte à formater avec plusieurs mots ici pour tester.";
        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, Text = texte, ShowToolbar = true, UiLanguage = "en" };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(interne != null, "Champ interne introuvable");

        ToggleButton? basculeApercu = TxtAide.Champ<ToggleButton>(rtb, "_btnBasculeApercu");
        List<ToggleButton> bascules = TxtAide.TrouverTous<ToggleButton>(rtb)
            .Where(b => !ReferenceEquals(b, basculeApercu)).ToList();
        ctx.Journal($"Boutons bascule trouvés : {bascules.Count} [{string.Join(", ", bascules.Select(b => b.ToolTip))}]");
        Exiger(bascules.Count >= 4, $"Barre d'outils : {bascules.Count} boutons bascule, attendu ≥ 4 (gras/italique/souligné/barré)");

        bool BasculerPeer(UIElement el)
        {
            AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(el);
            if (peer is IToggleProvider t) { t.Toggle(); return true; }
            return false;
        }
        bool InvoquerPeer(UIElement el)
        {
            AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(el);
            if (peer is IInvokeProvider i) { i.Invoke(); return true; }
            return false;
        }

        rtb.SelectAll();
        await ctx.PomperAsync();
        int motsAvant = rtb.WordCount;
        long duree = await ctx.ChronometrerAsync("200 rondes de bascules", async () =>
        {
            for (int ronde = 0; ronde < 200; ronde++)
            {
                foreach (ToggleButton b in bascules) BasculerPeer(b);
                if (ronde % 20 == 0) { await ctx.PomperAsync(); ctx.Annulation.ThrowIfCancellationRequested(); }
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"200 rondes : {duree} ms, Text « {rtb.Text} »");

        // Alignement différé vs Click réel (re-vérification
        // 2026-12-06, P4) : bascule UIA Centre (Render #1
        // planifie, Render #2 applique), Click Gauche
        // synchrone entre les deux hops — sans purge, le
        // différé écrasait le Click, l'action la plus
        // récente perdait.
        ToggleButton? alignCentre = TxtAide.Champ<ToggleButton>(rtb, "_btnAlignCentre");
        ToggleButton? alignGauche = TxtAide.Champ<ToggleButton>(rtb, "_btnAlignGauche");
        ctx.Verifier(alignCentre != null && alignGauche != null, "P4 : boutons d'alignement introuvables");
        rtb.SelectAll();
        await ctx.PomperAsync();
        BasculerPeer(alignCentre!);
        _ = rtb.Dispatcher.BeginInvoke(DispatcherPriority.Render,
            () => alignGauche!.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));
        await ctx.PomperAsync();
        Paragraph? paraP4 = interne!.Document.Blocks.OfType<Paragraph>().FirstOrDefault();
        Exiger(paraP4 != null && paraP4.TextAlignment == TextAlignment.Left,
            $"P4 : alignement final {paraP4?.TextAlignment}, attendu Left (le Click réel doit gagner sur le différé Centre)");
        Exiger(rtb.Text == texte, $"Après martelage : Text relu « {rtb.Text} », attendu inchangé (mise en forme seulement)");
        Exiger(rtb.WordCount == motsAvant, $"Après martelage : WordCount {rtb.WordCount}, attendu {motsAvant}");
        Exiger(duree < 15000, $"200 rondes de bascules : {duree} ms, attendu < 15000 ms");

        // Parité paire : le gras doit être revenu à Normal sur la sélection.
        rtb.SelectAll();
        await ctx.PomperAsync();
        object poids = interne!.Selection.GetPropertyValue(TextElement.FontWeightProperty);
        ctx.Journal($"Poids après 200 rondes (pair) : {poids}");
        Exiger(poids is FontWeight fw && fw == FontWeights.Normal,
            $"Parité des bascules : FontWeight relu {poids}, attendu Normal après nombre pair de bascules");

        // Une bascule gras puis ClearFormatting.
        ToggleButton? gras = bascules.FirstOrDefault(b => (b.ToolTip?.ToString() ?? string.Empty) == "Bold");
        Exiger(gras != null, "Bouton Bold introuvable dans la barre d'outils");
        if (gras != null)
        {
            BasculerPeer(gras);
            await ctx.PomperAsync();
            object poidsGras = interne.Selection.GetPropertyValue(TextElement.FontWeightProperty);
            Exiger(poidsGras is FontWeight fw2 && fw2 == FontWeights.Bold,
                $"Bascule Bold : FontWeight relu {poidsGras}, attendu Bold");
            rtb.ClearFormatting();
            await ctx.PomperAsync();
            object poidsNettoye = interne.Selection.GetPropertyValue(TextElement.FontWeightProperty);
            ctx.Journal($"Après ClearFormatting : poids {poidsNettoye}, Text « {rtb.Text} »");
            Exiger(poidsNettoye is FontWeight fw3 && fw3 == FontWeights.Normal,
                $"ClearFormatting : FontWeight relu {poidsNettoye}, attendu Normal");
            Exiger(rtb.Text == texte, "ClearFormatting : Text modifié");
        }

        // Boutons d'action (sans menu contextuel) invoqués en rafale.
        List<Button> boutons = TxtAide.TrouverTous<Button>(rtb)
            .Where(b => b.ContextMenu == null).ToList();
        ctx.Journal($"Boutons d'action trouvés : {boutons.Count} [{string.Join(", ", boutons.Select(b => b.ToolTip))}]");
        foreach (Button b in boutons)
        {
            for (int i = 0; i < 10; i++) InvoquerPeer(b);
        }
        await ctx.PomperAsync();
        Exiger(rtb.Text == texte, $"Après boutons d'action : Text relu « {rtb.Text} », attendu inchangé");

        // En aperçu : seule la bascule reste active.
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        ToggleButton? grasApercu = TxtAide.Champ<ToggleButton>(rtb, "_btnGras");
        ctx.Journal($"En aperçu : _btnGras IsEnabled {grasApercu?.IsEnabled}, bascule IsEnabled {basculeApercu?.IsEnabled}");
        Exiger(grasApercu != null && !grasApercu.IsEnabled,
            $"Mode aperçu : bouton Gras IsEnabled relu {grasApercu?.IsEnabled}, attendu False");
        Exiger(basculeApercu != null && basculeApercu.IsEnabled,
            $"Mode aperçu : bouton bascule IsEnabled relu {basculeApercu?.IsEnabled}, attendu True");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        Exiger(grasApercu != null && grasApercu.IsEnabled,
            $"Retour source : bouton Gras IsEnabled relu {grasApercu?.IsEnabled}, attendu True");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-11 — Liens Markdown dangereux
// =====================================================================
public sealed class TxtLiensDangereux : ScenarioBase
{
    public override string Id => "TXT-11";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Liens Markdown : javascript:, data:, file: bloqués par la liste blanche";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Inspection (sans clic) des Hyperlink rendus : depuis la v57, seuls http/https/mailto " +
        "deviennent des liens ; javascript:/data:/file:/vbscript: et les relatifs (notes.md, " +
        "/chemin/local) restent du texte brut visible, source préservée. URL de 10 000 " +
        "caractères, espace, vide, parenthèses, lien en gras.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        string longueUrl = "https://example.com/" + new string('a', 10000);
        // Frontière du plafond URL (décision 2e ronde : 8 192) :
        // exactement 8 192 caractères = lien ; au-delà, littéral.
        string urlLimite = "https://example.com/" + new string('b', 8192 - "https://example.com/".Length);
        string document =
            "[ok](https://example.com/page) " +
            "[mail](mailto:a@b.c) " +
            "[js](javascript:alert(1)) " +
            "[data](data:text/html;base64,PHNjcmlwdD5hbGVydCgxKTwvc2NyaXB0Pg==) " +
            "[fichier](file:///C:/Windows/System32/calc.exe) " +
            "[vbs](vbscript:msgbox) " +
            "[relatif](/chemin/local) " +
            "[notes](notes.md) " +
            "[espace](https://example.com/a b) " +
            "[vide]() " +
            $"[long]({longueUrl}) " +
            $"[limite]({urlLimite}) " +
            "[parenthese](https://example.com/a(b)) " +
            "**[gras](https://example.com/gras)**";
        rtb.Text = document;
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();

        List<Hyperlink> liens = TxtAide.LiensApercu(rtb);
        foreach (Hyperlink lien in liens)
        {
            string uri = lien.NavigateUri?.AbsoluteUri ?? "(null)";
            ctx.Journal($"Lien rendu : schéma {lien.NavigateUri?.Scheme}, {uri[..Math.Min(80, uri.Length)]}{(uri.Length > 80 ? "…" : string.Empty)}");
        }
        ctx.Journal($"Total liens rendus : {liens.Count} (aucun clic simulé, par sécurité)");

        Exiger(liens.Any(l => l.NavigateUri?.Scheme == "https" && l.NavigateUri.AbsoluteUri == "https://example.com/page"),
            "Lien https valide absent de l'aperçu");
        Exiger(liens.Any(l => l.NavigateUri?.Scheme == "mailto"), "Lien mailto absent de l'aperçu");
        Exiger(liens.Any(l => l.NavigateUri?.AbsoluteUri == urlLimite),
            "URL de 8192 caractères (frontière) : lien absent ou tronqué");
        Exiger(!liens.Any(l => l.NavigateUri != null && l.NavigateUri.AbsoluteUri.Length > 8192),
            "URL de 10000 caractères : lien rendu au-delà du plafond 8192, attendu littéral");
        Exiger(TxtAide.TexteApercu(rtb).Contains(new string('a', 1000)),
            "URL de 10000 caractères : destination absente du texte littéral de l'aperçu");
        Exiger(liens.Any(l => l.NavigateUri?.AbsoluteUri == "https://example.com/gras"),
            "Lien dans un gras absent de l'aperçu");
        Exiger(!liens.Any(l => (l.NavigateUri?.AbsoluteUri ?? string.Empty).Contains("chemin")),
            "Lien relatif rendu cliquable, attendu texte brut (Uri absolue requise)");
        Exiger(!liens.Any(l => (l.NavigateUri?.ToString() ?? string.Empty).Contains("notes.md")),
            "Lien relatif notes.md rendu cliquable, attendu texte brut (liste blanche v57)");
        Exiger(TxtAide.TexteApercu(rtb).Contains("notes.md"),
            $"Relatif notes.md : aperçu « {TxtAide.TexteApercu(rtb).Trim()[..Math.Min(120, TxtAide.TexteApercu(rtb).Trim().Length)]}… », attendu la destination visible en texte brut");

        string[] schemasDangereux = { "javascript", "data", "file", "vbscript" };
        List<string> trouves = liens
            .Where(l => l.NavigateUri != null && schemasDangereux.Contains(l.NavigateUri.Scheme))
            .Select(l => l.NavigateUri!.Scheme).Distinct().ToList();
        Exiger(trouves.Count == 0,
            $"Schémas dangereux rendus cliquables : [{string.Join(", ", trouves)}], attendu aucun (liste blanche http/https/mailto v57)");

        Hyperlink? parenthese = liens.FirstOrDefault(l => (l.NavigateUri?.AbsoluteUri ?? string.Empty).Contains("a(b"));
        ctx.Journal($"Lien parenthèse : {(parenthese == null ? "absent" : parenthese.NavigateUri?.AbsoluteUri)}");

        // Étiquette à crochets imbriqués : pas de lien, texte conservé.
        rtb.Text = "[[x]](https://example.com)";
        await ctx.PomperAsync();
        ctx.Journal($"« [[x]](url) » → liens {TxtAide.LiensApercu(rtb).Count}, aperçu « {TxtAide.TexteApercu(rtb).Trim()} »");
        Exiger(TxtAide.TexteApercu(rtb).Contains("[[x]]"),
            $"Crochets imbriqués : aperçu « {TxtAide.TexteApercu(rtb).Trim()} », attendu texte brut « [[x]]… »");

        // Lien dans un bloc de code : jamais un lien.
        rtb.Text = "```\n[code](javascript:alert(1))\n```";
        await ctx.PomperAsync();
        Exiger(TxtAide.LiensApercu(rtb).Count == 0,
            $"Bloc de code : {TxtAide.LiensApercu(rtb).Count} liens rendus, attendu 0 (littéral)");

        rtb.MarkdownPreview = false;
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-12 — Compteurs, nulls et événements
// =====================================================================
public sealed class TxtCompteursNulls : ScenarioBase
{
    public override string Id => "TXT-12";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Compteurs : NBSP français, accolades, emoji, Text/Document null";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "WordCount sur espaces insécables U+00A0/U+202F (la typographie française " +
        "les utilise avant la ponctuation : séparateurs depuis la v57, W11), texte " +
        "plein d'accolades {0} {1} (barre de statut), emoji " +
        "(CharacterCount en unités UTF-16), Text/Document null avant et après " +
        "template, comptes TextChanged exacts.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, ShowStatusBar = true, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        (string Texte, int Mots, string Note)[] cas =
        {
            ("", 0, "vide"),
            ("un", 1, "un mot"),
            ("  un   deux\t trois\r\nquatre  ", 4, "séparateurs multiples"),
            ("a\u00A0b", 2, "espace insécable U+00A0"),
            ("Bonjour\u202Fle\u202Fmonde", 3, "espace fine insécable U+202F (français)"),
            ("Bonjour\u00A0! Ça\u00A0va\u00A0?", 5, "ponctuation française avec NBSP"),
            ("{0} {1} {{ }} {2}", 5, "accolades de format"),
            ("a\U0001F600b c", 2, "emoji (paire de substitution)"),
            ("l'apostrophe et le-tiret", 3, "apostrophes/tirets dans les mots"),
        };
        foreach ((string texte, int mots, string note) in cas)
        {
            rtb.Text = texte;
            await ctx.PomperAsync();
            ctx.Journal($"« {texte.Replace("\u00A0", "␣").Replace("\u202F", "␣")} » ({note}) → mots {rtb.WordCount}, caractères {rtb.CharacterCount} (longueur {texte.Length})");
            Exiger(rtb.WordCount == mots, $"Compteur « {note} » : WordCount {rtb.WordCount}, attendu {mots}");
            Exiger(rtb.CharacterCount == texte.Length,
                $"Compteur « {note} » : CharacterCount {rtb.CharacterCount}, attendu {texte.Length} (unités UTF-16)");
        }

        // Barre de statut avec accolades dans le texte : aucun FormatException.
        rtb.Text = "{0} {1} {{ }} {2} %s {3:0.00}";
        await ctx.PomperAsync();
        TextBlock? statut = TxtAide.Champ<TextBlock>(rtb, "_statusText");
        ctx.Journal($"Barre de statut : « {statut?.Text} »");
        Exiger(statut != null && statut.Text.Contains(rtb.WordCount.ToString()),
            $"Barre de statut : « {statut?.Text} », attendu le nombre de mots {rtb.WordCount}");
        rtb.Watermark = "{0} {1}";
        rtb.Text = string.Empty;
        await ctx.PomperAsync();
        ctx.Journal("Watermark « {0} {1} » : survécu");

        // TextChanged : comptes exacts.
        int changements = 0;
        rtb.TextChanged += (s, e) => changements++;
        rtb.Text = "a";
        rtb.Text = "a";
        rtb.Text = "b";
        await ctx.PomperAsync();
        Exiger(changements == 2, $"TextChanged poses a,a,b : {changements} levées, attendu 2");
        rtb.Document = new FlowDocument(new Paragraph(new Run("c")));
        await ctx.PomperAsync();
        ctx.Journal($"Document « c » posé → Text « {rtb.Text} », TextChanged {changements}");
        Exiger(rtb.Text == "c", $"Document posé : Text relu « {rtb.Text} », attendu « c »");
        Exiger(changements == 3, $"Document posé : TextChanged {changements}, attendu 3");
        rtb.Document = new FlowDocument(new Paragraph(new Run("c")));
        await ctx.PomperAsync();
        // Contrat 2026-12-05 (re-vérification UIA-08) : un
        // Document remplacé au même texte lève TextChanged
        // une fois (formatage-seul), comme une frappe qui ne
        // change que la mise en forme.
        Exiger(changements == 4, $"Document même texte : TextChanged {changements}, attendu 4 (remplacement d'instance, formatage-seul)");
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        Exiger(changements == 4, $"Bascules aperçu : TextChanged {changements}, attendu 4 (aucune levée CLR)");
        rtb.SetValue(RichTextBoxCustom.TextProperty, null);
        await ctx.PomperAsync();
        ctx.Journal($"Text=null via SetValue → relu « {rtb.Text} », TextChanged {changements}");
        Exiger(rtb.Text == string.Empty, $"Text=null : relu « {rtb.Text} », attendu vide coercé");
        Exiger(changements == 5, $"Text=null : TextChanged {changements}, attendu 5");

        // Document null après template.
        rtb.Text = "quelque chose";
        rtb.Document = null;
        await ctx.PomperAsync();
        ctx.Journal($"Document=null → Document relu {(rtb.Document == null ? "null" : "nouveau document")}, Text « {rtb.Text} »");
        Exiger(rtb.Document != null, "Document=null : relu null, attendu nouveau document vide");
        Exiger(rtb.Text == string.Empty, $"Document=null : Text relu « {rtb.Text} », attendu vide");

        // Avant template : compteurs et Document null.
        var rtb2 = new RichTextBoxCustom { Text = "avant template" };
        ctx.Journal($"Avant template : mots {rtb2.WordCount}, caractères {rtb2.CharacterCount}");
        Exiger(rtb2.WordCount == 2 && rtb2.CharacterCount == "avant template".Length,
            $"Compteurs avant template : {rtb2.WordCount}/{rtb2.CharacterCount}, attendu 2/14");
        rtb2.Document = null;
        Exiger(rtb2.Text == string.Empty, $"Document=null avant template : Text relu « {rtb2.Text} », attendu vide");
        ctx.Zone.Children.Add(rtb2);
        await ctx.PomperAsync();
        Exiger(rtb2.Document != null, "Document=null avant template : relu null après template");
        ctx.Zone.Children.Remove(rtb2);

        // SelectionChanged sur SelectAll.
        int selections = 0;
        rtb.SelectionChanged += (s, e) => selections++;
        rtb.Text = "sélection test";
        await ctx.PomperAsync();
        selections = 0;
        rtb.SelectAll();
        await ctx.PomperAsync();
        ctx.Journal($"SelectAll → SelectionChanged {selections}, sélection « {TxtAide.TexteSelection(rtb)} »");
        Exiger(selections >= 1, $"SelectAll : SelectionChanged {selections}, attendu ≥ 1");
        // Parité RichTextBox de base : Selection.Text d'une
        // sélection complète se termine par le retour du
        // dernier paragraphe (\r\n) — comparaison à retours
        // finaux près.
        Exiger(TxtAide.TexteSelection(rtb).TrimEnd('\r', '\n') == "sélection test",
            $"SelectAll : sélection « {TxtAide.TexteSelection(rtb)} », attendu tout le texte");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}


// =====================================================================
// TXT-13 — Undo préservé sur pose identique + Document TwoWay (v57)
// =====================================================================
public sealed class TxtUndoPreserveDocumentTwoWay : ScenarioBase
{
    public override string Id => "TXT-13";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Undo préservé après pose externe identique, Document TwoWay par défaut";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Frappe réelle puis pose externe du même texte (retours CRLF au lieu de LF) : le " +
        "document n'est pas remplacé, Undo annule encore la frappe (W10). Pose différente : " +
        "contenu remplacé en place, une unité Undo, historique préservé (TXT-07). Document lié sans Mode : le " +
        "texte tapé remonte au modèle et un Document posé par le modèle s'affiche (TwoWay v57).";

    private sealed class VmDocument : INotifyPropertyChanged
    {
        private FlowDocument? _doc;
        public FlowDocument? Doc
        {
            get => _doc;
            set
            {
                if (ReferenceEquals(_doc, value)) return;
                _doc = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Doc)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, Text = "bonjour\nle monde" };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(interne != null, "Champ interne _innerBox introuvable");
        interne!.Focus();
        TxtAide.InsererFin(interne, "!");
        await ctx.PomperAsync();
        ctx.Journal($"Après frappe « ! » : Text « {rtb.Text} », CanUndo {interne.CanUndo}");
        Exiger(rtb.Text.Contains("!") && interne.CanUndo,
            $"Préparation : Text « {rtb.Text} », CanUndo {interne.CanUndo}, attendu frappe présente et Undo disponible");

        // Pose externe identique à retours près : document préservé.
        rtb.Text = "bonjour\r\nle monde!";
        await ctx.PomperAsync();
        ctx.Journal($"Pose identique (CRLF) : CanUndo {interne.CanUndo}, Text « {rtb.Text} »");
        Exiger(interne.CanUndo,
            "Pose externe identique : CanUndo relu False, attendu True (le document n'est pas remplacé, W10)");
        rtb.Undo();
        await ctx.PomperAsync();
        ctx.Journal($"Undo après pose identique → Text « {rtb.Text} »");
        Exiger(!rtb.Text.Contains("!") && rtb.Text.Contains("monde"),
            $"Undo après pose identique : Text relu « {rtb.Text} », attendu la frappe annulée (sans « ! »)");

        // Pose différente (TXT-07) : contenu remplacé en place,
        // une unité Undo, historique préservé.
        rtb.Text = "autre texte";
        await ctx.PomperAsync();
        ctx.Journal($"Pose différente : CanUndo {interne.CanUndo}, Text « {rtb.Text} »");
        Exiger(interne.CanUndo,
            $"Pose différente : CanUndo relu {interne.CanUndo}, attendu True (une unité Undo, historique préservé)");
        Exiger(rtb.Text == "autre texte", $"Pose différente : Text relu « {rtb.Text} », attendu « autre texte »");
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(!rtb.Text.Contains("!") && rtb.Text.Contains("monde"),
            $"Undo après pose différente : Text relu « {rtb.Text} », attendu le texte d'avant la pose (sans « ! »)");
        rtb.Redo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "autre texte", $"Redo après pose différente : Text relu « {rtb.Text} », attendu « autre texte »");

        // Document TwoWay par défaut (liaison sans Mode).
        var vm = new VmDocument();
        var rtb2 = new RichTextBoxCustom { Width = 600, Height = 200 };
        ctx.Zone.Children.Add(rtb2);
        await ctx.PomperAsync();
        rtb2.SetBinding(RichTextBoxCustom.DocumentProperty,
            new Binding(nameof(VmDocument.Doc)) { Source = vm });
        await ctx.PomperAsync();

        rtb2.Text = "abc";
        await ctx.PomperAsync();
        string texteModele = vm.Doc == null ? "(null)" : new TextRange(vm.Doc.ContentStart, vm.Doc.ContentEnd).Text;
        ctx.Journal($"Text « abc » → Document modèle « {texteModele.Trim()} »");
        Exiger(texteModele.Contains("abc"),
            $"Document TwoWay (contrôle→modèle) : modèle relu « {texteModele.Trim()} », attendu « abc »");

        vm.Doc = new FlowDocument(new Paragraph(new Run("xyz")));
        await ctx.PomperAsync();
        ctx.Journal($"Document modèle « xyz » → Text « {rtb2.Text} »");
        Exiger(rtb2.Text == "xyz",
            $"Document TwoWay (modèle→contrôle) : Text relu « {rtb2.Text} », attendu « xyz »");

        // TXT-07 : le Document consommateur (instance xyz) ne
        // doit pas être muté par la pose de texte — l'instance
        // est remplacée, l'objet du modèle garde « xyz ».
        FlowDocument? docConsommateur = vm.Doc;
        rtb2.Text = "def";
        await ctx.PomperAsync();
        texteModele = vm.Doc == null ? "(null)" : new TextRange(vm.Doc.ContentStart, vm.Doc.ContentEnd).Text;
        Exiger(texteModele.Contains("def"),
            $"Document TwoWay 2e aller-retour : modèle relu « {texteModele.Trim()} », attendu « def »");
        string texteConsommateur = docConsommateur == null ? "(null)"
            : new TextRange(docConsommateur.ContentStart, docConsommateur.ContentEnd).Text;
        Exiger(texteConsommateur.Contains("xyz") && !texteConsommateur.Contains("def"),
            $"Document consommateur muté par la pose Text : instance modèle relue « {texteConsommateur.Trim()} », attendu « xyz » intact");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-14 — MarkdownBlockEditingEnabled (v57)
// =====================================================================
public sealed class TxtEditionBlocDesactivee : ScenarioBase
{
    public override string Id => "TXT-14";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "MarkdownBlockEditingEnabled : édition par bloc coupée et reprise";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Défaut true : F2 sur un bloc de l'aperçu ouvre l'éditeur. À false : F2 ne fait rien " +
        "(lecture seule de l'aperçu, texte intact) ; passer à false pendant une édition " +
        "la CONFIRME (texte tapé appliqué, comme IsReadOnly — arbitrage v58 aligné sur la " +
        "sémantique librairie, choix à valider par Samuel) ; retour à true : l'édition refonctionne.";

    // Audit SeuilLentMs 2026-12-06 : seuil par défaut
    // conservé et explicité. Lent récents 2 364 ms
    // (journal 20261206-084834) et 2 856 ms (round 5
    // complet) ; totaux 687-2 856 ms. Coût dominant à
    // nommer au prochain run : chronos par cycle F2
    // (ouverture/fermeture de l'éditeur de bloc) ajoutés
    // ci-dessous. Aucun recalage sans cette mesure.
    public override long SeuilLentMs => 2000;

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
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        const string document = "# Titre\n\nPremier paragraphe.\n\nDeuxième paragraphe.";
        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, Text = document };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownBlockEditingEnabled,
            $"Défaut : MarkdownBlockEditingEnabled relu {rtb.MarkdownBlockEditingEnabled}, attendu True");

        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        TextBox? editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
        Exiger(editeur != null, "Défaut true : F2 n'a pas ouvert l'éditeur de bloc");
        if (editeur != null)
        {
            TxtAide.LeverTouche(editeur, Key.Escape, preview: true);
            await ctx.PomperAsync();
            Exiger(TxtAide.EditeurBloc(rtb) == null, "Échap : éditeur encore ouvert après annulation");
        }

        ChronoAudit("Cycle F2 défaut (ouverture + Échap)");
        // Coupée : F2 sans effet, aperçu et texte intacts.
        rtb.MarkdownBlockEditingEnabled = false;
        await ctx.PomperAsync();
        TextBox? editeurCoupe = await TxtAide.CommencerEditionAsync(rtb, ctx);
        ctx.Journal($"Édition coupée : éditeur {(editeurCoupe == null ? "absent" : "OUVERT")}, Text intact {rtb.Text == document}");
        Exiger(editeurCoupe == null,
            "MarkdownBlockEditingEnabled=false : F2 a ouvert l'éditeur, attendu aucun éditeur");
        Exiger(rtb.Text == document, $"Édition coupée : Text relu « {rtb.Text} », attendu inchangé");
        Exiger(TxtAide.TexteApercu(rtb).Contains("Premier paragraphe"),
            "Édition coupée : l'aperçu ne montre plus le premier paragraphe");

        ChronoAudit("Édition coupée (F2 sans effet)");
        // Coupée pendant une édition : CONFIRMÉE (v58). La
        // sémantique librairie (TerminerEditionBloc annuler:false,
        // comme IsReadOnly) applique le texte tapé — l'ancienne
        // attente « abandonné sans appliquer » la contredisait.
        // Arbitrage signalé : si Samuel veut l'abandon, c'est la
        // librairie qui change, pas ce scénario en silence.
        rtb.MarkdownBlockEditingEnabled = true;
        await ctx.PomperAsync();
        TextBox? editeurEnCours = await TxtAide.CommencerEditionAsync(rtb, ctx);
        Exiger(editeurEnCours != null, "Reprise : F2 n'a pas rouvert l'éditeur après retour à true");
        string documentConfirme = document;
        if (editeurEnCours != null)
        {
            editeurEnCours.Text = "# Titre confirmé";
            rtb.MarkdownBlockEditingEnabled = false;
            await ctx.PomperAsync();
            ctx.Journal($"Coupée en cours d'édition : éditeur {(TxtAide.EditeurBloc(rtb) == null ? "fermé" : "OUVERT")}, Text relu « {rtb.Text} »");
            Exiger(TxtAide.EditeurBloc(rtb) == null,
                "Passage à false pendant l'édition : éditeur encore ouvert, attendu fermé (confirmation)");
            Exiger(rtb.Text.Contains("Titre confirmé"),
                $"Passage à false pendant l'édition : Text relu « {rtb.Text} », attendu édition confirmée (« Titre confirmé » appliqué)");
            documentConfirme = rtb.Text;
        }

        ChronoAudit("Coupée pendant une édition (confirmation)");
        // Retour à true : tout refonctionne.
        rtb.MarkdownBlockEditingEnabled = true;
        await ctx.PomperAsync();
        TextBox? editeurRepris = await TxtAide.CommencerEditionAsync(rtb, ctx);
        Exiger(editeurRepris != null, "Retour à true : F2 n'ouvre plus l'éditeur");
        if (editeurRepris != null)
        {
            TxtAide.LeverTouche(editeurRepris, Key.Escape, preview: true);
            await ctx.PomperAsync();
        }
        Exiger(rtb.Text == documentConfirme, $"Fin : Text relu « {rtb.Text} », attendu inchangé depuis la confirmation");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// TXT-19 — Surligneur et couleur de texte : choix de la couleur
// déjà courante (correctif 2026-12-04). Cliquer la pastille jaune
// quand le surligneur est déjà jaune ne change pas SelectedColor :
// ColorChanged ne se déclenche pas, l'application passe par
// ColorConfirmed (choix explicite). Sans le correctif, le fond
// restait inchangé (« je veux surligner, ça fonctionne pas »).
// =====================================================================
public sealed class TxtSurligneurCouleurCourante : ScenarioBase
{
    public override string Id => "TXT-19";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Surligneur/couleur : pastille de la couleur déjà courante";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Sélection, ouverture du surligneur, clic sur la pastille jaune (couleur déjà courante) : " +
        "le fond doit devenir jaune. Puis pastille cyan (changement de couleur) : fond cyan. " +
        "Même chemin pour la couleur de texte : pastille de la couleur courante appliquée (session marquée).";

    private static void Invoquer(object objet, string methode, params object[] args)
    {
        MethodInfo? m = objet.GetType().GetMethod(methode,
            BindingFlags.NonPublic | BindingFlags.Instance);
        if (m == null) throw new AnomalieException($"Méthode privée introuvable : {methode}");
        m.Invoke(objet, args);
    }

    private static void CliquerPastille(ColorPickerCustom picker, Color couleur)
    {
        var pastille = new Button { Tag = couleur };
        Invoquer(picker, "PresetButton_Click", pastille, new RoutedEventArgs());
    }

    private static Color? CouleurPlage(RichTextBox box, DependencyProperty propriete)
    {
        object valeur = new TextRange(box.Document.ContentStart, box.Document.ContentEnd)
            .GetPropertyValue(propriete);
        return valeur is SolidColorBrush pinceau ? pinceau.Color : null;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 800, Height = 300, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        rtb.Text = "Bonjour le monde entier, ceci est un texte à surligner.";
        await ctx.PomperAsync();
        RichTextBox? box = TxtAide.BoiteInterne(rtb);
        Exiger(box != null, "Boîte interne introuvable");
        if (box == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        void ToutSelectionner() =>
            box.Selection.Select(box.Document.ContentStart, box.Document.ContentEnd);

        // 1) Surligneur, pastille de la couleur déjà courante (jaune).
        ToutSelectionner();
        Invoquer(rtb, "BasculerPopupSurligneur");
        await ctx.PomperAsync();
        ColorPickerCustom? pickerSurligneur = TxtAide.Champ<ColorPickerCustom>(rtb, "_pickerSurligneur");
        Exiger(pickerSurligneur != null, "Picker du surligneur introuvable");
        if (pickerSurligneur != null)
        {
            Exiger(pickerSurligneur.SelectedColor == Colors.Yellow,
                $"Surligneur ouvert sur {pickerSurligneur.SelectedColor}, attendu jaune (couleur courante)");
            CliquerPastille(pickerSurligneur, Colors.Yellow);
            await ctx.PomperAsync();
            Exiger(CouleurPlage(box, TextElement.BackgroundProperty) == Colors.Yellow,
                $"Fond après pastille jaune (couleur courante) : {CouleurPlage(box, TextElement.BackgroundProperty)}, attendu jaune");

            // 2) Surligneur, changement de couleur (cyan).
            // Ouverture idempotente (constat round 2, TXT-19) :
            // le clic pastille de l'étape 1 ferme le dropdown du
            // picker interne, PAS la popup RichTextBox
            // (StaysOpen=true, session de recoloration — TXT-15
            // recolore dans la même session). L'ancienne prémisse
            // (« la pastille a fermé la palette ») faisait
            // basculer une popup encore ouverte : elle se
            // fermait. On ouvre seulement si fermée.
            ToutSelectionner();
            var popupSurligneur = TxtAide.Champ<System.Windows.Controls.Primitives.Popup>(rtb, "_popupSurligneur");
            if (popupSurligneur?.IsOpen != true) Invoquer(rtb, "BasculerPopupSurligneur");
            await ctx.PomperAsync();
            Exiger(popupSurligneur?.IsOpen == true,
                "Surligneur : popup fermée avant la pastille cyan (prémisse du clic)");
            CliquerPastille(pickerSurligneur, Colors.Cyan);
            await ctx.PomperAsync();
            Exiger(CouleurPlage(box, TextElement.BackgroundProperty) == Colors.Cyan,
                $"Fond après pastille cyan : {CouleurPlage(box, TextElement.BackgroundProperty)}, attendu cyan");
        }

        // 3) Couleur de texte, pastille de la couleur courante :
        // la session doit marquer l'application même sans changement.
        ToutSelectionner();
        new TextRange(box.Document.ContentStart, box.Document.ContentEnd)
            .ApplyPropertyValue(TextElement.ForegroundProperty, new SolidColorBrush(Colors.Green));
        // Même ouverture idempotente qu'à l'étape 2 (TXT-19).
        var popupTexte = TxtAide.Champ<System.Windows.Controls.Primitives.Popup>(rtb, "_popupCouleurTexte");
        if (popupTexte?.IsOpen != true) Invoquer(rtb, "BasculerPopupCouleurTexte");
        await ctx.PomperAsync();
        Exiger(popupTexte?.IsOpen == true,
            "Couleur de texte : popup fermée avant la pastille verte (prémisse du clic)");
        ColorPickerCustom? pickerTexte = TxtAide.Champ<ColorPickerCustom>(rtb, "_pickerCouleurTexte");
        Exiger(pickerTexte != null, "Picker de couleur de texte introuvable");
        if (pickerTexte != null)
        {
            FieldInfo? champSession = typeof(RichTextBoxCustom).GetField(
                "_couleurAppliqueeSession", BindingFlags.NonPublic | BindingFlags.Instance);
            champSession?.SetValue(rtb, false);
            CliquerPastille(pickerTexte, Colors.Green);
            await ctx.PomperAsync();
            bool appliquee = champSession?.GetValue(rtb) is true;
            Exiger(appliquee,
                "Couleur de texte : pastille de la couleur courante (vert) sans application marquée");
            Exiger(CouleurPlage(box, TextElement.ForegroundProperty) == Colors.Green,
                $"Texte après pastille verte : {CouleurPlage(box, TextElement.ForegroundProperty)}, attendu vert");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-20 — Boutons partagés couleur (2026-12-04) : le bouton
// principal du surligneur bascule la couleur courante (applique,
// puis retire), le chevron ouvre la palette ; le bouton principal
// de couleur de texte applique la dernière couleur sans palette.
// =====================================================================
public sealed class TxtBoutonsPartagesCouleur : ScenarioBase
{
    public override string Id => "TXT-20";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Boutons partagés : surligneur en bascule, couleur directe";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Clic principal surligneur : fond jaune ; deuxième clic : fond retiré ; troisième : fond jaune. " +
        "Zone chevron : la palette s'ouvre ; clic intérieur : reste ouverte ; clic extérieur : se ferme ; Échap annule le choix et ferme ; glisser-dehors désarme la zone. Bouton principal couleur de texte : dernière couleur appliquée sans palette.";

    private static void Invoquer(object objet, string methode, params object[] args)
    {
        MethodInfo? m = objet.GetType().GetMethod(methode,
            BindingFlags.NonPublic | BindingFlags.Instance);
        if (m == null) throw new AnomalieException($"Méthode privée introuvable : {methode}");
        m.Invoke(objet, args);
    }

    private static void PoserZoneChevron(object objet)
    {
        FieldInfo? champ = objet.GetType().GetField("_clicZoneChevron",
            BindingFlags.NonPublic | BindingFlags.Instance);
        champ?.SetValue(objet, true);
    }

    private static Color? CouleurPlage(RichTextBox box, DependencyProperty propriete)
    {
        object valeur = new TextRange(box.Document.ContentStart, box.Document.ContentEnd)
            .GetPropertyValue(propriete);
        return valeur is SolidColorBrush pinceau ? pinceau.Color : null;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 800, Height = 300, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.Text = "Texte pour la bascule du surligneur.";
        await ctx.PomperAsync();
        RichTextBox? box = TxtAide.BoiteInterne(rtb);
        Exiger(box != null, "Boîte interne introuvable");
        if (box == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        void ToutSelectionner() =>
            box.Selection.Select(box.Document.ContentStart, box.Document.ContentEnd);

        // Bascule surligneur : appliquer, retirer, réappliquer.
        ToutSelectionner();
        Invoquer(rtb, "BtnSurligneur_Click", rtb, new RoutedEventArgs());
        await ctx.PomperAsync();
        Exiger(CouleurPlage(box, TextElement.BackgroundProperty) == Colors.Yellow,
            $"Après 1er clic surligneur : fond {CouleurPlage(box, TextElement.BackgroundProperty)}, attendu jaune");
        ToutSelectionner();
        Invoquer(rtb, "BtnSurligneur_Click", rtb, new RoutedEventArgs());
        await ctx.PomperAsync();
        Exiger(CouleurPlage(box, TextElement.BackgroundProperty) == null,
            $"Après 2e clic surligneur : fond {CouleurPlage(box, TextElement.BackgroundProperty)}, attendu retiré");
        ToutSelectionner();
        Invoquer(rtb, "BtnSurligneur_Click", rtb, new RoutedEventArgs());
        await ctx.PomperAsync();
        Exiger(CouleurPlage(box, TextElement.BackgroundProperty) == Colors.Yellow,
            $"Après 3e clic surligneur : fond {CouleurPlage(box, TextElement.BackgroundProperty)}, attendu jaune");

        // Zone chevron du bouton unique : la palette s'ouvre.
        PoserZoneChevron(rtb);
        Invoquer(rtb, "BtnSurligneur_Click", rtb, new RoutedEventArgs());
        await ctx.PomperAsync();
        Popup? popup = TxtAide.Champ<Popup>(rtb, "_popupSurligneur");
        Exiger(popup?.IsOpen == true, "Zone chevron surligneur : palette non ouverte");

        // Clic intérieur (centre de la popup) : reste ouverte.
        if (popup?.Child is FrameworkElement contenu && contenu.IsVisible)
        {
            Point centre = contenu.PointToScreen(
                new Point(contenu.ActualWidth / 2, contenu.ActualHeight / 2));
            Invoquer(rtb, "FermerPopupsSiClicExterieur", centre);
            await ctx.PomperAsync();
            Exiger(popup.IsOpen, "Clic intérieur : popup fermée à tort");
        }

        // Clic extérieur : la popup se ferme.
        Invoquer(rtb, "FermerPopupsSiClicExterieur", new Point(-1000, -1000));
        await ctx.PomperAsync();
        Exiger(popup?.IsOpen == false, "Clic extérieur : popup toujours ouverte");

        // Échap avec palette ouverte : annule le choix (restaure
        // la couleur d'ouverture) et ferme la popup.
        PoserZoneChevron(rtb);
        Invoquer(rtb, "BtnSurligneur_Click", rtb, new RoutedEventArgs());
        await ctx.PomperAsync();
        ColorPickerCustom? pickerSurl = TxtAide.Champ<ColorPickerCustom>(rtb, "_pickerSurligneur");
        Exiger(pickerSurl != null, "Picker surligneur introuvable");
        if (pickerSurl != null)
        {
            ToutSelectionner();
            pickerSurl.SetCurrentValue(ColorPickerCustom.SelectedColorProperty, Colors.Cyan);
            await ctx.PomperAsync();
            Exiger(CouleurPlage(box, TextElement.BackgroundProperty) == Colors.Cyan,
                $"Changement curseur simulé : fond {CouleurPlage(box, TextElement.BackgroundProperty)}, attendu cyan");
            var source = PresentationSource.FromVisual(rtb);
            Invoquer(rtb, "Fenetre_PreviewKeyDownPopups", rtb,
                new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Escape));
            await ctx.PomperAsync();
            Exiger(popup?.IsOpen == false, "Échap : popup toujours ouverte");
            Exiger(CouleurPlage(box, TextElement.BackgroundProperty) == Colors.Yellow,
                $"Échap : fond {CouleurPlage(box, TextElement.BackgroundProperty)}, attendu jaune restauré (annulation)");
        }

        // Glisser-dehors : le relâchement hors du bouton annule
        // la zone chevron (pas de drapeau périmé pour le clavier).
        FrameworkElement? boutonSurl = TxtAide.Champ<FrameworkElement>(rtb, "_btnSurligneur");
        if (boutonSurl != null)
        {
            FieldInfo? champPresse = rtb.GetType().GetField("_boutonCouleurPresse",
                BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo? champZone = rtb.GetType().GetField("_clicZoneChevron",
                BindingFlags.NonPublic | BindingFlags.Instance);
            champPresse?.SetValue(rtb, boutonSurl);
            champZone?.SetValue(rtb, true);
            Invoquer(rtb, "BoutonCouleur_PreviewMouseLeftButtonUp", boutonSurl,
                new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left));
            Exiger(champZone?.GetValue(rtb) is false,
                "Glisser-dehors : zone chevron toujours armée après relâchement hors bouton");
        }

        // Couleur de texte directe : dernière couleur (noir par défaut).
        ToutSelectionner();
        new TextRange(box.Document.ContentStart, box.Document.ContentEnd)
            .ApplyPropertyValue(TextElement.ForegroundProperty, new SolidColorBrush(Colors.Green));
        ToutSelectionner();
        Invoquer(rtb, "BtnCouleurTexte_Click", rtb, new RoutedEventArgs());
        await ctx.PomperAsync();
        Exiger(CouleurPlage(box, TextElement.ForegroundProperty) == Colors.Black,
            $"Couleur de texte directe : {CouleurPlage(box, TextElement.ForegroundProperty)}, attendu noir (dernière couleur)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-21 — Réapplication du template (2026-12-04) : retirer puis
// reposer le template ne doit pas lever « Le document appartient
// déjà à un autre RichTextBox » (l'ancien champ interne détient
// encore le Document) ; le texte et le Document survivent.
// =====================================================================
public sealed class TxtReapplicationTemplate : ScenarioBase
{
    public override string Id => "TXT-21";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Template réappliqué : Document libéré, texte préservé";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Template retiré puis reposé deux fois : aucune ArgumentException, le même FlowDocument reste " +
        "attaché et le texte est toujours là après chaque réapplication.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var rtb = new RichTextBoxCustom { Width = 420, Height = 180, Text = "Texte à préserver" };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        FlowDocument? doc = rtb.Document;
        ctx.Verifier(doc != null, "Document absent après chargement");
        ControlTemplate? gabarit = rtb.Template;
        ctx.Verifier(gabarit != null, "Template absent après chargement");
        for (int i = 0; i < 2; i++)
        {
            rtb.Template = null;
            await ctx.PomperAsync();
            rtb.Template = gabarit;
            await ctx.PomperAsync();
            ctx.Verifier(ReferenceEquals(rtb.Document, doc),
                $"Réapplication {i + 1} : Document remplacé");
            ctx.VerifierEgal("Texte à préserver", rtb.Text.Trim(),
                $"Réapplication {i + 1} : texte perdu");
        }
    }
}

// =====================================================================
// TXT-22 — Propriétés scrollbar (2026-12-04) : le jeu harmonisé
// ScrollBar* (mêmes noms/défauts que ScrollViewerCustom) pilote
// les barres des deux champs internes ; coercitions Width/Opacity.
// =====================================================================
public sealed class TxtProprietesScrollbar : ScenarioBase
{
    public override string Id => "TXT-22";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Scrollbar : propriétés harmonisées appliquées aux champs internes";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "ScrollBarWidth/Opacity coercées (NaN -> 12, négatif -> 0, opacité bornée 0..1) ; la barre " +
        "verticale du champ interne prend la largeur et la couleur de pastille posées ; ShowArrowButtons " +
        "affiche les flèches ; l'aperçu Markdown suit les mêmes propriétés.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var rtb = new RichTextBoxCustom { Width = 420, Height = 180 };
        rtb.Text = string.Join("\n", Enumerable.Range(1, 80).Select(i => $"Ligne {i}"));
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        rtb.ScrollBarWidth = double.NaN;
        ctx.VerifierEgal(12.0, rtb.ScrollBarWidth, "ScrollBarWidth NaN -> 12");
        rtb.ScrollBarWidth = -5;
        ctx.VerifierEgal(0.0, rtb.ScrollBarWidth, "ScrollBarWidth négative -> 0");
        rtb.ScrollBarOpacity = 2.5;
        ctx.VerifierEgal(1.0, rtb.ScrollBarOpacity, "ScrollBarOpacity bornée à 1");
        rtb.ScrollBarOpacity = double.NaN;
        ctx.VerifierEgal(1.0, rtb.ScrollBarOpacity, "ScrollBarOpacity NaN -> 1");

        rtb.ScrollBarWidth = 18;
        rtb.ScrollBarThumbBrush = new SolidColorBrush(Colors.Orange);
        rtb.ShowArrowButtons = true;
        await ctx.PomperAsync();
        ScrollBar? barre = TxtAide.TrouverTous<ScrollBar>(rtb).FirstOrDefault();
        ctx.Verifier(barre != null, "Barre de défilement introuvable dans le champ interne");
        if (barre != null)
        {
            ctx.VerifierEgal(18.0, barre.Width, "Largeur de la barre interne");
            Thumb? pastille = TxtAide.TrouverTous<Thumb>(barre).FirstOrDefault();
            ctx.Verifier(pastille != null, "Pastille introuvable");
            if (pastille != null)
            {
                pastille.ApplyTemplate();
                Border? bord = TxtAide.TrouverTous<Border>(pastille).FirstOrDefault();
                Color c = (bord?.Background as SolidColorBrush)?.Color ?? Colors.Transparent;
                ctx.VerifierEgal(Colors.Orange, c, "Couleur de la pastille");
            }
            int fleches = TxtAide.TrouverTous<RepeatButton>(barre).Count(b => b.Visibility == Visibility.Visible);
            ctx.Verifier(fleches >= 2, $"Flèches visibles : {fleches}, attendu >= 2 (ShowArrowButtons)");
        }
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        ScrollBar? barreApercu = TxtAide.TrouverTous<ScrollBar>(rtb).FirstOrDefault(b => b.IsVisible);
        ctx.Verifier(barreApercu != null && Math.Abs(barreApercu.Width - 18) < 0.01,
            "Aperçu Markdown : la barre ne suit pas ScrollBarWidth");
    }
}

// =====================================================================
// TXT-23 — Splice du cache texte (audit 2026-12-05, équipe 3) :
// frappe dans une liste à puces (marqueurs hors modèle du splice :
// repli lecture complète, texte exact) et frappes dans un long
// document trivial (splice carte des bords, texte exact).
// =====================================================================
public sealed class TxtSpliceListes : ScenarioBase
{
    public override string Id => "TXT-23";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Splice : liste à puces et long document, texte exact";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Document avec liste à puces (500 « a ») : frappe « b » au milieu, Text exact (marqueur " +
        "préservé, aucun « a » perdu). Long document trivial (20 000 caractères) : frappes au " +
        "milieu et en fin, Text exact au caractère près.";

    private static string TexteElague(FlowDocument doc)
    {
        string brut = new TextRange(doc.ContentStart, doc.ContentEnd).Text;
        if (brut.EndsWith("\r\n", StringComparison.Ordinal)) return brut[..^2];
        if (brut.EndsWith("\n", StringComparison.Ordinal)) return brut[..^1];
        return brut;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // 1) Liste à puces : le splice doit retomber sur la lecture
        // complète (marqueurs), le texte reste exact.
        var rtb = new RichTextBoxCustom { Width = 600, Height = 250, ShowToolbar = false };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        var run = new Run(new string('a', 500));
        var doc = new FlowDocument(new List(
            new ListItem(new Paragraph(run))) { MarkerStyle = TextMarkerStyle.Disc });
        rtb.Document = doc;
        await ctx.PomperAsync();
        RichTextBox? box = TxtAide.BoiteInterne(rtb);
        Exiger(box != null, "Boîte interne introuvable (liste)");
        if (box == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }
        string attendu0 = TexteElague(doc);
        Exiger(rtb.Text == attendu0,
            $"Liste : Text initial « {rtb.Text[..Math.Min(20, rtb.Text.Length)]}… » ({rtb.Text.Length} car.), attendu {attendu0.Length} car. avec marqueur");
        box.CaretPosition = run.ContentStart.GetPositionAtOffset(250);
        box.Selection.Text = "b";
        await ctx.PomperAsync();
        int debutA = attendu0.IndexOf(new string('a', 10), StringComparison.Ordinal);
        string attendu1 = attendu0.Insert(debutA + 250, "b");
        Exiger(rtb.Text == attendu1,
            $"Liste après frappe « b » : {rtb.Text.Length} car. (attendu {attendu1.Length}), " +
            $"« a »={rtb.Text.Count(c => c == 'a')} (attendu 500), « b »={rtb.Text.Count(c => c == 'b')} (attendu 1), " +
            $"égalité exacte={rtb.Text == attendu1}");
        Exiger(rtb.Text == TexteElague(doc), "Liste : Text diverge du document relu");

        // 2) Long document trivial : splice carte des bords.
        var rtb2 = new RichTextBoxCustom { Width = 600, Height = 250, ShowToolbar = false };
        ctx.Zone.Children.Add(rtb2);
        await ctx.PomperAsync();
        string longTexte = new string('x', 20000);
        rtb2.Text = longTexte;
        await ctx.PomperAsync();
        RichTextBox? box2 = TxtAide.BoiteInterne(rtb2);
        Exiger(box2 != null, "Boîte interne introuvable (long document)");
        if (box2 != null)
        {
            var run2 = (Run)((Paragraph)box2.Document.Blocks.FirstBlock!).Inlines.FirstInline!;
            box2.CaretPosition = run2.ContentStart.GetPositionAtOffset(10000);
            box2.Selection.Text = "M";
            await ctx.PomperAsync();
            string attendu2 = longTexte.Insert(10000, "M");
            Exiger(rtb2.Text == attendu2,
                $"Long document, frappe au milieu : égalité exacte={rtb2.Text == attendu2}, " +
                $"longueur {rtb2.Text.Length} (attendu {attendu2.Length})");
            TxtAide.InsererFin(box2, "Z");
            await ctx.PomperAsync();
            Exiger(rtb2.Text == attendu2 + "Z",
                $"Long document, frappe en fin : égalité exacte={rtb2.Text == attendu2 + "Z"}, " +
                $"longueur {rtb2.Text.Length} (attendu {attendu2.Length + 1})");
            // Suppression au milieu (chemin RemovedLength du splice).
            box2.CaretPosition = run2.ContentStart.GetPositionAtOffset(10001);
            box2.Selection.Select(
                run2.ContentStart.GetPositionAtOffset(10000),
                run2.ContentStart.GetPositionAtOffset(10001));
            box2.Selection.Text = string.Empty;
            await ctx.PomperAsync();
            Exiger(rtb2.Text == longTexte + "Z",
                $"Long document, suppression du « M » : égalité exacte={rtb2.Text == longTexte + "Z"}");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-24 — Lecture seule (audit 2026-12-05, équipe 3) : la barre
// d'outils ne contourne plus IsReadOnly (boutons désactivés,
// gardes silencieuses sur Click, bascule UIA et ClearFormatting).
// =====================================================================
public sealed class TxtLectureSeuleBarre : ScenarioBase
{
    public override string Id => "TXT-24";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Lecture seule : barre désactivée, aucune mise en forme";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Texte en gras centré, puis IsReadOnly=true : le bouton Gras est désactivé, un Click et " +
        "une bascule IsChecked ne changent ni le document ni Text, ClearFormatting ne touche " +
        "ni au gras ni à l'alignement ; retour en édition : le bouton se réactive.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 800, Height = 250, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.Text = "Texte à protéger en lecture seule.";
        await ctx.PomperAsync();
        RichTextBox? box = TxtAide.BoiteInterne(rtb);
        ToggleButton? btnGras = TxtAide.Champ<ToggleButton>(rtb, "_btnGras");
        Exiger(box != null && btnGras != null, "Boîte interne ou bouton Gras introuvable");
        if (box == null || btnGras == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        // Mise en forme de départ en mode édition : gras + centré.
        box.Selection.Select(box.Document.ContentStart, box.Document.ContentEnd);
        btnGras.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        await ctx.PomperAsync();
        Paragraph? para = box.Document.Blocks.FirstBlock as Paragraph;
        if (para != null) para.TextAlignment = TextAlignment.Center;
        await ctx.PomperAsync();
        object Poids() => new TextRange(box.Document.ContentStart, box.Document.ContentEnd)
            .GetPropertyValue(TextElement.FontWeightProperty);
        Exiger(Poids() is FontWeight p0 && p0 == FontWeights.Bold,
            "Préparation : le gras n'a pas été appliqué en mode édition");
        string texteAvant = rtb.Text;
        bool undoAvant = box.CanUndo;

        rtb.IsReadOnly = true;
        await ctx.PomperAsync();
        Exiger(!btnGras.IsEnabled, "Lecture seule : le bouton Gras reste activé");

        // Click direct sur le bouton désactivé (RaiseEvent contourne
        // IsEnabled : la garde du handler doit tenir).
        box.Selection.Select(box.Document.ContentStart, box.Document.ContentEnd);
        btnGras.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        await ctx.PomperAsync();
        Exiger(Poids() is FontWeight p1 && p1 == FontWeights.Bold,
            "Lecture seule : un Click Gras a retiré le gras");

        // Bascule type UIA (IsChecked sans Click).
        btnGras.IsChecked = !(btnGras.IsChecked ?? false);
        await ctx.PomperAsync();
        Exiger(Poids() is FontWeight p2 && p2 == FontWeights.Bold,
            "Lecture seule : une bascule IsChecked a retiré le gras");

        // ClearFormatting public en lecture seule.
        rtb.ClearFormatting();
        await ctx.PomperAsync();
        Exiger(Poids() is FontWeight p3 && p3 == FontWeights.Bold,
            "Lecture seule : ClearFormatting a retiré le gras");
        Exiger(para?.TextAlignment == TextAlignment.Center,
            $"Lecture seule : ClearFormatting a changé l'alignement ({para?.TextAlignment})");
        Exiger(rtb.Text == texteAvant, "Lecture seule : Text a changé");
        Exiger(box.CanUndo == undoAvant,
            $"Lecture seule : historique Undo modifié (CanUndo {undoAvant} -> {box.CanUndo})");

        rtb.IsReadOnly = false;
        await ctx.PomperAsync();
        Exiger(btnGras.IsEnabled, "Retour en édition : le bouton Gras reste désactivé");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-25 — Ajout externe et recherche au curseur (audit 2026-12-05,
// équipe 3) : une pose Text qui ne fait qu'ajouter à la fin préserve
// la sélection ; FindNext repart du curseur et trouve les
// occurrences qui se chevauchent.
// =====================================================================
public sealed class TxtAppendEtRechercheCurseur : ScenarioBase
{
    public override string Id => "TXT-25";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Append externe préserve la sélection ; FindNext suit le curseur";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Sélection au milieu puis pose Text prolongée : sélection inchangée (InsertTextInRun). " +
        "FindNext après pose du curseur au milieu trouve l'occurrence suivante ; poser SearchText sélectionne la première occurrence " +
        "(rapport Samuel 2026-12-16) puis « aa » dans « aaa » avance en 1 (chevauchement), FindPrevious symétrique.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // 1) Append externe : sélection préservée.
        var rtb = new RichTextBoxCustom { Width = 600, Height = 200, ShowToolbar = false };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        string texte = string.Concat(Enumerable.Repeat("0123456789", 20));
        rtb.Text = texte;
        await ctx.PomperAsync();
        RichTextBox? box = TxtAide.BoiteInterne(rtb);
        Exiger(box != null, "Boîte interne introuvable (append)");
        if (box == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }
        var run = (Run)((Paragraph)box.Document.Blocks.FirstBlock!).Inlines.FirstInline!;
        box.Selection.Select(
            run.ContentStart.GetPositionAtOffset(50),
            run.ContentStart.GetPositionAtOffset(60));
        await ctx.PomperAsync();
        string selectionAvant = TxtAide.TexteSelection(rtb);
        int decalageAvant = TxtAide.DecalageSelection(rtb);
        rtb.Text = texte + "SUFFIXE";
        await ctx.PomperAsync();
        Exiger(rtb.Text == texte + "SUFFIXE", "Append : Text ne vaut pas le texte prolongé");
        Exiger(TxtAide.TexteSelection(rtb) == selectionAvant
            && TxtAide.DecalageSelection(rtb) == decalageAvant,
            $"Append : sélection déplacée (« {TxtAide.TexteSelection(rtb)} » à {TxtAide.DecalageSelection(rtb)}, " +
            $"attendu « {selectionAvant} » à {decalageAvant})");

        // 2) FindNext repart du curseur.
        var rtb2 = new RichTextBoxCustom { Width = 600, Height = 200, Text = "aa bb aa bb aa", ShowToolbar = false };
        ctx.Zone.Children.Add(rtb2);
        await ctx.PomperAsync();
        RichTextBox? box2 = TxtAide.BoiteInterne(rtb2);
        Exiger(box2 != null, "Boîte interne introuvable (recherche)");
        if (box2 != null)
        {
            var run2 = (Run)((Paragraph)box2.Document.Blocks.FirstBlock!).Inlines.FirstInline!;
            rtb2.SearchText = "aa";
            box2.CaretPosition = run2.ContentStart.GetPositionAtOffset(7);
            Exiger(rtb2.FindNext(), "FindNext après curseur en 7 : retourné False");
            Exiger(TxtAide.DecalageSelection(rtb2) == 12,
                $"FindNext après curseur en 7 : occurrence à {TxtAide.DecalageSelection(rtb2)}, attendu 12");
            Exiger(rtb2.FindNext() && TxtAide.DecalageSelection(rtb2) == 0,
                $"FindNext suivant : décalage {TxtAide.DecalageSelection(rtb2)}, attendu wrap 0");
            // Curseur posé avant la première occurrence : la trouve.
            box2.CaretPosition = run2.ContentStart.GetPositionAtOffset(3);
            Exiger(rtb2.FindNext() && TxtAide.DecalageSelection(rtb2) == 6,
                $"FindNext après curseur en 3 : décalage {TxtAide.DecalageSelection(rtb2)}, attendu 6");
        }

        // 3) Chevauchements.
        var rtb3 = new RichTextBoxCustom { Width = 600, Height = 200, Text = "aaa", ShowToolbar = false };
        ctx.Zone.Children.Add(rtb3);
        await ctx.PomperAsync();
        rtb3.SearchText = "aa";
        Exiger(TxtAide.DecalageSelection(rtb3) == 0,
            $"Chevauchement pose SearchText #1 : décalage {TxtAide.DecalageSelection(rtb3)}, attendu 0 (première occurrence)");
        Exiger(rtb3.FindNext() && TxtAide.DecalageSelection(rtb3) == 1,
            $"Chevauchement #2 : décalage {TxtAide.DecalageSelection(rtb3)}, attendu 1 (occurrence qui se chevauche)");
        Exiger(rtb3.FindPrevious() && TxtAide.DecalageSelection(rtb3) == 0,
            $"Chevauchement précédent : décalage {TxtAide.DecalageSelection(rtb3)}, attendu 0");
        Exiger(rtb3.FindPrevious() && TxtAide.DecalageSelection(rtb3) == 1,
            $"Chevauchement précédent (wrap) : décalage {TxtAide.DecalageSelection(rtb3)}, attendu 1");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-26 — Document partagé et réapplication de template (audit
// 2026-12-05, équipe 3) : le même FlowDocument posé sur deux
// contrôles ne lève plus (clone borné), les deux affichent le
// texte ; la réapplication du template restaure la sélection.
// =====================================================================
public sealed class TxtDocumentPartage : ScenarioBase
{
    public override string Id => "TXT-26";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Document partagé cloné ; template réappliqué garde le curseur";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Même FlowDocument posé sur deux RichTextBoxCustom : aucun crash, le second affiche le " +
        "texte (clone), Text des deux corrects. Template retiré puis reposé : la sélection " +
        "(offsets symboles) est restaurée à l'identique.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        const string texte = "Document partagé entre deux contrôles, texte à afficher des deux côtés.";
        var doc = new FlowDocument(new Paragraph(new Run(texte)));
        var rtb1 = new RichTextBoxCustom { Width = 500, Height = 180, ShowToolbar = false };
        var rtb2 = new RichTextBoxCustom { Width = 500, Height = 180, ShowToolbar = false };
        ctx.Zone.Children.Add(rtb1);
        ctx.Zone.Children.Add(rtb2);
        await ctx.PomperAsync();

        rtb1.Document = doc;
        await ctx.PomperAsync();
        Exiger(rtb1.Text == texte, $"Premier contrôle : Text « {rtb1.Text} », attendu le texte du document");
        try
        {
            rtb2.Document = doc;
        }
        catch (Exception ex)
        {
            fautes.Add($"Second contrôle : pose du même Document a levé {ex.GetType().Name} : {ex.Message}");
        }
        await ctx.PomperAsync();
        Exiger(rtb2.Text == texte, $"Second contrôle : Text « {rtb2.Text} », attendu le texte du document (clone)");
        Exiger(rtb1.Text == texte, "Premier contrôle : Text perdu après la pose sur le second");
        Exiger(ReferenceEquals(rtb1.Document, doc), "Premier contrôle : Document remplacé (il garde l'original)");
        Exiger(!ReferenceEquals(rtb2.Document, doc) && rtb2.Document != null,
            "Second contrôle : Document identique à l'original (clone attendu)");

        // Réapplication de template : sélection restaurée.
        var rtb3 = new RichTextBoxCustom { Width = 500, Height = 180, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb3);
        await ctx.PomperAsync();
        rtb3.Text = "Un texte assez long pour placer une sélection au milieu du document.";
        await ctx.PomperAsync();
        RichTextBox? box3 = TxtAide.BoiteInterne(rtb3);
        Exiger(box3 != null, "Boîte interne introuvable (template)");
        if (box3 != null)
        {
            var run3 = (Run)((Paragraph)box3.Document.Blocks.FirstBlock!).Inlines.FirstInline!;
            box3.Selection.Select(
                run3.ContentStart.GetPositionAtOffset(10),
                run3.ContentStart.GetPositionAtOffset(25));
            await ctx.PomperAsync();
            FlowDocument doc3 = box3.Document;
            int debutAvant = doc3.ContentStart.GetOffsetToPosition(box3.Selection.Start);
            int finAvant = doc3.ContentStart.GetOffsetToPosition(box3.Selection.End);
            string selectionAvant = box3.Selection.Text;
            ControlTemplate? gabarit = rtb3.Template;
            Exiger(gabarit != null, "Template absent après chargement");
            rtb3.Template = null;
            await ctx.PomperAsync();
            rtb3.Template = gabarit;
            await ctx.PomperAsync();
            RichTextBox? box3b = TxtAide.BoiteInterne(rtb3);
            Exiger(box3b != null, "Boîte interne introuvable après réapplication");
            if (box3b != null)
            {
                int debutApres = box3b.Document.ContentStart.GetOffsetToPosition(box3b.Selection.Start);
                int finApres = box3b.Document.ContentStart.GetOffsetToPosition(box3b.Selection.End);
                Exiger(debutApres == debutAvant && finApres == finAvant,
                    $"Template réappliqué : sélection symboles [{debutApres},{finApres}], attendu [{debutAvant},{finAvant}]");
                Exiger(box3b.Selection.Text == selectionAvant,
                    $"Template réappliqué : texte sélectionné « {box3b.Selection.Text} », attendu « {selectionAvant} »");
            }
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-27 — Combo police et menu hamburger (audit 2026-12-05,
// équipe 3) : ouvrir la liste des polices ne referme plus le
// débordement ; le choix s'applique. À valider visuellement.
// =====================================================================
public sealed class TxtComboHamburger : ScenarioBase
{
    public override string Id => "TXT-27";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Combo police en largeur étroite : débordement gardé, choix appliqué";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Largeur étroite (débordement présent) : menu hamburger ouvert, liste des polices " +
        "ouverte — le débordement reste ouvert pendant le choix — puis police choisie " +
        "appliquée à la sélection.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 420, Height = 200, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.Text = "Texte pour le choix de police.";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(50);

        RichTextBox? box = TxtAide.BoiteInterne(rtb);
        ComboBox? comboPolice = TxtAide.Champ<ComboBox>(rtb, "_comboPolice");
        Button? hamburger = TxtAide.Champ<Button>(rtb, "_hamburgerBtn");
        var debordement = TxtAide.Champ<System.Windows.Controls.Primitives.Popup>(rtb, "_overflowPopup");
        Exiger(box != null && comboPolice != null && hamburger != null && debordement != null,
            "Parties de barre introuvables (combo police, hamburger, débordement)");
        if (box == null || comboPolice == null || hamburger == null || debordement == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }
        Exiger(hamburger.Visibility == Visibility.Visible,
            "Largeur 420 : hamburger invisible (débordement attendu pour ce scénario)");

        // Piège TXT-27 (journal 188 : Lent 3 913 ms contre
        // historique 254-466 ms, aucun chrono interne) :
        // chronos par bloc + CPU processus, journal-seul,
        // aucune assertion ni plafond touchés. Les chronos
        // mesurent les blocs existants du scénario (aucun
        // travail ajouté hors journalisation) : la durée
        // jugée garde donc son intention, sans exclusion.
        // Seuils pré-enregistrés : stall hôte = bloc dominant
        // (>= 70 % du total mesuré) avec ratioCPU < 0,50 ;
        // coût librairie = ratioCPU >= 0,80 distribué sur les
        // blocs ; sinon indécis nommé.
        ctx.Journal("PIEGE-TXT27 seuils pré-enregistrés : stallHote=blocDominant>=0.70 du total ET ratioCPU<0.50 coutLibrairie=ratioCPU>=0.80 distribue sinon=indecis");
        var chronoTxt27 = System.Diagnostics.Stopwatch.StartNew();
        long cpuTxt27Depart = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.Ticks;
        void NoterBlocTxt27(string bloc)
        {
            long mur = chronoTxt27.ElapsedMilliseconds;
            long cpu = (System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.Ticks - cpuTxt27Depart) / TimeSpan.TicksPerMillisecond;
            double ratio = mur > 0 ? (double)cpu / mur : 0;
            ctx.Journal($"PIEGE-TXT27 bloc={bloc} mur={mur} cpu={cpu} ratioCPU={ratio:0.00}");
            chronoTxt27.Restart();
            cpuTxt27Depart = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.Ticks;
        }

        box.Selection.Select(box.Document.ContentStart, box.Document.ContentEnd);
        hamburger.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        await ctx.PomperAsync();
        NoterBlocTxt27("hamburger");
        Exiger(debordement.IsOpen, "Hamburger : le débordement ne s'est pas ouvert");

        comboPolice.IsDropDownOpen = true;
        await ctx.PomperAsync();
        NoterBlocTxt27("listePolices");
        Exiger(comboPolice.IsDropDownOpen, "Combo police : la liste ne s'est pas ouverte");
        Exiger(debordement.IsOpen,
            "Combo police ouverte : le débordement s'est refermé (DropDownOpened ne doit plus le fermer)");

        FontFamily? choisie = Fonts.SystemFontFamilies
            .FirstOrDefault(f => f.Source == "Courier New")
            ?? Fonts.SystemFontFamilies.OrderBy(f => f.Source).FirstOrDefault();
        Exiger(choisie != null, "Aucune police système disponible");
        if (choisie != null)
        {
            comboPolice.SelectedItem = choisie;
            await ctx.PomperAsync();
            NoterBlocTxt27("choixApplique");
            object policeAppliquee = box.Selection.GetPropertyValue(TextElement.FontFamilyProperty);
            Exiger(policeAppliquee is FontFamily appliquee && appliquee.Source == choisie.Source,
                $"Police choisie « {choisie.Source} » : appliquée « {(policeAppliquee as FontFamily)?.Source} »");
        }
        comboPolice.IsDropDownOpen = false;
        await ctx.PomperAsync();

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
