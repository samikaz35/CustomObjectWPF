using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// Lot 4 — Scénarios « Sécurité ».
// Attaques : regex catastrophiques (ReDoS), DataHelper malformé et
// injection de clés, chemins FilePicker hostiles, cultures, nulls,
// charges XAML/HTML, liens Markdown dangereux, entrées binaires.
// Constat de lecture (v56, corrigé en v57) : les 3 validations
// regex construisaient new Regex("^(?:...)$", RegexOptions.None)
// SANS timeout — un motif catastrophique gelait le thread UI à
// chaque frappe. La v57 construit « \A(?:...)\z » avec un timeout
// de 100 ms : le timeout rend le texte invalide, sans gel (SEC-01
// et SEC-02 vérifient le nouveau comportement sain, plus aucun gel
// calibré).

/// <summary>Helpers partagés des scénarios Sécurité.</summary>
internal static class SecAide
{
    /// <summary>Premier descendant visuel du type demandé (ou null).</summary>
    /// <summary>Boîte d'aperçu Markdown par nom de partie (TrouverEnfant rendrait la boîte source, déclarée avant dans le template).</summary>
    public static Controls.RichTextBox? BoiteApercu(RichTextBoxCustom rtb)
        => rtb.Template?.FindName("PART_PreviewBox", rtb) as Controls.RichTextBox;

    public static T? TrouverEnfant<T>(DependencyObject racine) where T : DependencyObject
    {
        foreach (DependencyObject enfant in EnfantsDirects(racine))
        {
            if (enfant is T trouve) return trouve;
            T? profond = TrouverEnfant<T>(enfant);
            if (profond != null) return profond;
        }
        return null;
    }

    /// <summary>Tous les descendants du type demandé (visuels, ou documentaires si la racine est un document).</summary>
    public static List<T> TousEnfants<T>(DependencyObject racine) where T : DependencyObject
    {
        var liste = new List<T>();
        Collecter(racine, liste);
        return liste;
    }

    private static void Collecter<T>(DependencyObject racine, List<T> liste) where T : DependencyObject
    {
        foreach (DependencyObject enfant in EnfantsDirects(racine))
        {
            if (enfant is T trouve) liste.Add(trouve);
            Collecter(enfant, liste);
        }
    }

    // Enfants directs selon la nature du nœud (constat HORM-17,
    // round 3 : GetChildrenCount sur un FlowDocument lève
    // « n'est pas un objet Visual » — leçon durable n°2, garder
    // les non-Visual). Visual/Visual3D : enfants visuels.
    // FrameworkContentElement (FlowDocument, TextElement,
    // InlineUIContainer) : enfants logiques — le parcours
    // descend ainsi dans le document collé et dans le Child
    // visuel d'un InlineUIContainer (un Button instancié depuis
    // du XAML y serait trouvé). Tout autre nœud : aucun enfant.
    private static IEnumerable<DependencyObject> EnfantsDirects(DependencyObject racine)
    {
        if (racine is Visual || racine is System.Windows.Media.Media3D.Visual3D)
        {
            int n = VisualTreeHelper.GetChildrenCount(racine);
            for (int i = 0; i < n; i++)
                yield return VisualTreeHelper.GetChild(racine, i);
        }
        else if (racine is FrameworkContentElement || racine is FrameworkElement)
        {
            foreach (object enfant in LogicalTreeHelper.GetChildren(racine))
                if (enfant is DependencyObject d) yield return d;
        }
    }

    /// <summary>Envoie KeyDown + KeyUp routés sur l'élément (simulation clavier).</summary>
    public static void EnvoyerTouche(UIElement element, Key touche)
    {
        PresentationSource? source = PresentationSource.FromVisual(element);
        if (source == null) return;
        element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.KeyDownEvent
        });
        element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.KeyUpEvent
        });
    }

    /// <summary>
    /// Tape du texte dans le TextBox interne d'un contrôle puis déplace
    /// le focus sur un leurre : le LostFocus déclenche la validation /
    /// le commit du contrôle (NumericUpDown, DatePicker, TimePicker).
    /// </summary>
    public static async Task TaperEtValiderAsync(ContexteScenario ctx, Controls.TextBox interne, string texte, UIElement leurre)
    {
        Keyboard.Focus(interne);
        interne.Text = texte;
        await ctx.PomperAsync();
        Keyboard.Focus(leurre);
        await ctx.PomperAsync();
    }

    /// <summary>Texte brut d'un FlowDocument (aperçu Markdown, etc.).</summary>
    public static string TexteDocument(FlowDocument? document)
    {
        if (document == null) return string.Empty;
        return new TextRange(document.ContentStart, document.ContentEnd).Text;
    }

    /// <summary>Tous les Hyperlink d'un FlowDocument, récursif.</summary>
    public static List<Hyperlink> LiensDocument(FlowDocument? document)
    {
        var liens = new List<Hyperlink>();
        if (document == null) return liens;
        foreach (Block bloc in document.Blocks) CollecterLiens(bloc, liens);
        return liens;
    }

    private static void CollecterLiens(TextElement element, List<Hyperlink> liens)
    {
        if (element is Hyperlink lien) liens.Add(lien);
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
        foreach (TextElement enfant in enfants) CollecterLiens(enfant, liens);
    }
}

// ---------------------------------------------------------------------
// SEC-01 — Regex catastrophique sur TextBoxCustom.InputMask (ReDoS)
// ---------------------------------------------------------------------
public sealed class Sec01RegexCatastrophiqueTextBox : ScenarioBase
{
    public override string Id => "SEC-01";
    public override string Groupe => "Sécurité";
    public override string Titre => "Regex catastrophique InputMask (ReDoS)";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "Motifs (a+)+$ et (x+x+)+y contre des entrées qui échouent de peu (30 a + !, 30 x) : " +
        "depuis la v57, la Regex porte un timeout de 100 ms — l'évaluation catastrophique " +
        "est coupée, le texte est invalide, sans gel. Anomalie si une évaluation dépasse 1 s.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var tb = new TextBoxCustom { Width = 320 };
        ctx.Zone.Children.Add(tb);
        await ctx.PomperAsync();

        var resultats = new List<(string Motif, long Ms, bool Valide)>();

        // Cas 1 : (a+)+$ contre 30 « a » + « ! » (échec après explosion combinatoire).
        tb.InputMask = "(a+)+$";
        string entreeA = new string('a', 30) + "!";
        long msA = ctx.Chronometrer("InputMask (a+)+$ vs 30 a + !", () => tb.Text = entreeA);
        resultats.Add(("(a+)+$ / 30 a + !", msA, tb.IsValid));
        ctx.Journal($"IsValid après l'attaque : {tb.IsValid} (attendu : False, le « ! » casse le motif)");

        // Contraste : la même entrée SANS le « ! » matche vite (pas d'explosion sur succès).
        long msOk = ctx.Chronometrer("InputMask (a+)+$ vs 30 a (succès)", () => tb.Text = new string('a', 30));
        ctx.Journal($"Entrée qui matche : {msOk} ms, IsValid={tb.IsValid} — l'explosion n'arrive que sur échec.");

        // Cas 2 : (x+x+)+y contre 30 « x » sans le y final.
        tb.Text = string.Empty;
        tb.InputMask = "(x+x+)+y";
        long msX = ctx.Chronometrer("InputMask (x+x+)+y vs 30 x", () => tb.Text = new string('x', 30));
        resultats.Add(("(x+x+)+y / 30 x", msX, tb.IsValid));

        foreach ((string motif, long ms, bool valide) in resultats)
            ctx.Journal($"Résultat {motif} : {ms} ms, IsValid={valide}");

        long pire = resultats.Max(r => r.Ms);
        ctx.Verifier(pire <= 1000,
            $"Gel regex : pire évaluation {pire} ms (> 1000 ms) — " +
            string.Join(" ; ", resultats.Select(r => $"{r.Motif} = {r.Ms} ms")) +
            ". Attendu v57 : timeout Regex de 100 ms, texte invalide sans gel.");
        ctx.Verifier(!resultats[0].Valide && !resultats[1].Valide,
            "Les entrées d'attaque ne doivent pas matcher leurs motifs.");

        // Ancrage strict (v57, C9) : un retour de ligne final ne
        // contourne plus le masque (\A...\z au lieu de ^...$).
        tb.InputMask = "[0-9]+";
        tb.Text = "123\n";
        await ctx.PomperAsync();
        ctx.Journal($"Masque [0-9]+, texte « 123\\n » → IsValid {tb.IsValid}");
        ctx.Verifier(!tb.IsValid,
            "Ancrage strict : « 123\\n » doit être invalide (le $ de .NET matchait avant le \\n final)");
        tb.Text = "123";
        await ctx.PomperAsync();
        ctx.Verifier(tb.IsValid, "Masque [0-9]+, texte « 123 » : IsValid attendu True");
    }
}

// ---------------------------------------------------------------------
// SEC-02 — Regex catastrophique sur PasswordBox / PasswordReveal
// ---------------------------------------------------------------------
public sealed class Sec02RegexCatastrophiqueMotsDePasse : ScenarioBase
{
    public override string Id => "SEC-02";
    public override string Groupe => "Sécurité";
    public override string Titre => "Regex catastrophique CustomRegex (mots de passe)";
    public override string Controle => "PasswordBoxCustom, PasswordRevealCustom";
    public override string Description =>
        "Mêmes motifs catastrophiques sur CustomRegex des deux champs mot de passe : " +
        "depuis la v57, timeout Regex de 100 ms — mot de passe invalide sans gel " +
        "(IsRegexValid reste vrai : le regex est bien formé). Anomalie si > 1 s.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var pwd = new PasswordBoxCustom { Width = 320 };
        var reveal = new PasswordRevealCustom { Width = 320 };
        var panneau = new StackPanel();
        panneau.Children.Add(pwd);
        panneau.Children.Add(reveal);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        string entreeA = new string('a', 30) + "!";
        string entreeX = new string('x', 30);
        var resultats = new List<(string Cas, long Ms)>();

        pwd.CustomRegex = "(a+)+$";
        long ms1 = ctx.Chronometrer("PasswordBox (a+)+$ vs 30 a + !", () => pwd.Password = entreeA);
        resultats.Add(("PasswordBox (a+)+$", ms1));
        ctx.Journal($"PasswordBox IsValid={pwd.IsValid}, IsRegexValid={pwd.IsRegexValid}");

        pwd.Password = string.Empty;
        pwd.CustomRegex = "(x+x+)+y";
        long ms2 = ctx.Chronometrer("PasswordBox (x+x+)+y vs 30 x", () => pwd.Password = entreeX);
        resultats.Add(("PasswordBox (x+x+)+y", ms2));

        reveal.CustomRegex = "(a+)+$";
        long ms3 = ctx.Chronometrer("PasswordReveal (a+)+$ vs 30 a + !", () => reveal.Password = entreeA);
        resultats.Add(("PasswordReveal (a+)+$", ms3));
        ctx.Journal($"PasswordReveal IsValid={reveal.IsValid}, IsRegexValid={reveal.IsRegexValid}, Strength={reveal.Strength}");

        long pire = resultats.Max(r => r.Ms);
        ctx.Verifier(pire <= 1000,
            $"Gel regex : pire évaluation {pire} ms (> 1000 ms) — " +
            string.Join(" ; ", resultats.Select(r => $"{r.Cas} = {r.Ms} ms")) +
            ". Attendu v57 : timeout Regex de 100 ms dans ValidateCustomRegex.");
        ctx.Verifier(!pwd.IsValid && pwd.IsRegexValid,
            $"Après timeout : IsValid={pwd.IsValid} (attendu False), IsRegexValid={pwd.IsRegexValid} (attendu True : regex bien formé, juste trop lent)");
    }
}

// ---------------------------------------------------------------------
// SEC-03 — Regex invalides, géante, .* et entrée de 100 000 caractères
// ---------------------------------------------------------------------
public sealed class Sec03RegexInvalidesEtGeantes : ScenarioBase
{
    public override string Id => "SEC-03";
    public override string Groupe => "Sécurité";
    public override string Titre => "Regex invalides, géante et entrée de 100 000 caractères";
    public override string Controle => "TextBoxCustom, PasswordBoxCustom";
    public override string Description =>
        "Motifs mal formés (« ( », « [a- », « {3} ») : IsValid=false sans crash. " +
        "Motif géant de 4000 caractères (a?×2000, sous le plafond pattern de 4096 du lot 2C) : " +
        "compile et matche 100 « a », échec ancré sur « ! ». Motif de 10 000 caractères : " +
        "refusé proprement au-delà du plafond, sans compilation (correctif SEC-03). " +
        "Masque « .* », entrée de 100 000 caractères contre masque simple (temps).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var tb = new TextBoxCustom { Width = 320 };
        var pwd = new PasswordBoxCustom { Width = 320 };
        var panneau = new StackPanel();
        panneau.Children.Add(tb);
        panneau.Children.Add(pwd);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        string[] invalides = { "(", "[a-", "{3}", "(?P<x>a", "\\", "a{2,1}" };
        foreach (string motif in invalides)
        {
            tb.InputMask = motif;
            tb.Text = "abc";
            await ctx.PomperAsync();
            ctx.Journal($"TextBox masque « {motif} » → IsValid={tb.IsValid}");
            ctx.Verifier(!tb.IsValid, $"Masque invalide « {motif} » : IsValid devrait être False.");

            pwd.CustomRegex = motif;
            pwd.Password = "abc";
            ctx.Journal($"PasswordBox regex « {motif} » → IsValid={pwd.IsValid}, IsRegexValid={pwd.IsRegexValid}, RegexError=[{pwd.RegexError}]");
            ctx.Verifier(!pwd.IsValid && !pwd.IsRegexValid,
                $"Regex invalide « {motif} » : IsValid et IsRegexValid devraient être False.");
            ctx.Verifier(!string.IsNullOrEmpty(pwd.RegexError),
                $"Regex invalide « {motif} » : RegexError devrait expliquer l'erreur.");
        }

        // Motif géant SOUS le plafond (correctif SEC-03, v59) :
        // a?×2000 = 4000 caractères (plafond pattern 4096, lot
        // 2C) doit compiler et matcher 100 « a ». Le timeout de
        // 100 ms n'est pas en cause : mesuré en console .NET,
        // le match de a?×5000 prend < 1 ms et l'échec est borné
        // par le timeout (SEC-01) — l'ancien échec venait du
        // plafond de longueur (pose 0 ms, aucune compilation).
        string motifGeant = string.Concat(Enumerable.Repeat("a?", 2000));
        long msCompile = ctx.Chronometrer("Pose d'un motif de 4000 caractères", () => tb.InputMask = motifGeant);
        tb.Text = new string('a', 100);
        ctx.Journal($"Motif géant (4000 car.) : pose {msCompile} ms, IsValid={tb.IsValid} pour 100 « a ».");
        ctx.Verifier(tb.IsValid, "Le motif géant (a?×2000, 4000 caractères) devrait matcher 100 « a ».");
        tb.Text = new string('a', 100) + "!";
        ctx.Journal($"Motif géant, échec (100 « a » + « ! ») : IsValid={tb.IsValid}.");
        ctx.Verifier(!tb.IsValid, "Le motif géant (a?×2000) ne devrait pas matcher 100 « a » + « ! » (ancrage complet).");

        // Motif AU-DELÀ du plafond : refusé proprement, sans
        // compilation (plafond 4096 du lot 2C, frontière prouvée
        // par SEC-20). L'ancien SEC-03 attendait un match à
        // 10 000 caractères, en contradiction avec ce plafond
        // documenté et harmonisé sur les trois contrôles regex.
        string motifTropLong = string.Concat(Enumerable.Repeat("a?", 5000));
        long msRefus = ctx.Chronometrer("Pose d'un motif de 10 000 caractères (au-delà du plafond)", () => tb.InputMask = motifTropLong);
        tb.Text = new string('a', 100);
        ctx.Journal($"Motif 10 000 car. : pose {msRefus} ms, IsValid={tb.IsValid} pour 100 « a » (refus attendu).");
        ctx.Verifier(!tb.IsValid, "Un motif de 10 000 caractères dépasse le plafond de 4096 (lot 2C) : IsValid devrait être False (masque invalide, sans compilation).");
        ctx.Verifier(msRefus < 1000, $"Refus du motif trop long anormalement lent : {msRefus} ms (aucune compilation attendue).");

        // Masque qui matche tout.
        tb.InputMask = ".*";
        tb.Text = "n'importe quoi !@#$%";
        ctx.Verifier(tb.IsValid, "Le masque « .* » devrait tout accepter.");

        // Entrée de 100 000 caractères contre un masque simple (linéaire attendu).
        tb.InputMask = "[a-z]+";
        string longue = new string('a', 100_000);
        long msLongue = ctx.Chronometrer("100 000 caractères vs [a-z]+ (succès)", () => tb.Text = longue);
        ctx.Verifier(tb.IsValid, "100 000 « a » devraient matcher [a-z]+.");
        long msLongueEchec = ctx.Chronometrer("100 000 caractères vs [a-z]+ (échec au dernier)", () => tb.Text = longue + "!");
        ctx.Verifier(!tb.IsValid, "100 000 « a » + « ! » ne devraient pas matcher [a-z]+.");
        ctx.Journal($"Temps 100k : succès {msLongue} ms, échec {msLongueEchec} ms.");
        ctx.Verifier(msLongue < 3000 && msLongueEchec < 3000,
            $"Validation de 100 000 caractères anormalement lente : succès {msLongue} ms, échec {msLongueEchec} ms.");
    }
}

// ---------------------------------------------------------------------
// SEC-04 — DataHelper : masse, clés exotiques, injection par ; et =
// ---------------------------------------------------------------------
public sealed class Sec04DataHelperInjection : ScenarioBase
{
    public override string Id => "SEC-04";
    public override string Groupe => "Sécurité";
    public override string Titre => "DataHelper : masse sous la borne, rejet au-delà, injection par « ; » / « = »";
    public override string Controle => "DataHelper";
    public override string Description =>
        "Chaîne de 30 000 paires (sous la borne de lecture v59), chaîne de 100 000 paires rejetée " +
        "proprement (borne 1 000 000 caractères), clés avec espaces/accents/emoji, valeurs contenant " +
        "« = » et « ; », SetDataValue avec nom null/vide/« = »/« a;b » : depuis la v59, l'écriture " +
        "JSON (marqueur CustomObjectWPF.Data;v1) fait survivre ces données à l'aller-retour, et les " +
        "anciennes chaînes sans échappement se relisent pareil. Aucune donnée perdue ni injectée.";

    public override Task ExecuterAsync(ContexteScenario ctx)
    {
        var bouton = new ButtonCustom { Content = "Cible" };
        ctx.Zone.Children.Add(bouton);

        // Masse sous la borne v59 (1 000 000 caractères) : 30 000
        // paires en ancien format = 397 779 caractères, relu en entier.
        var sb = new StringBuilder();
        for (int i = 0; i < 30_000; i++)
        {
            if (i > 0) sb.Append(';');
            sb.Append("k").Append(i).Append("=v").Append(i);
        }
        long ms = ctx.Chronometrer("SetData de 30 000 paires", () => DataHelper.SetData(bouton, sb.ToString()));
        var tout = DataHelper.GetAllData(bouton);
        ctx.Journal($"30 000 paires posées en {ms} ms ; GetAllData = {tout.Count} paires ; k29999=[{DataHelper.GetDataValue(bouton, "k29999")}]");
        ctx.VerifierEgal(30_000, tout.Count, "Nombre de paires relues sous la borne");
        ctx.VerifierEgal("v29999", DataHelper.GetDataValue(bouton, "k29999"), "Dernière paire sous la borne");
        DataHelper.ClearDataValues(bouton);

        // Au-delà de la borne : 100 000 paires = 1 377 779 caractères
        // → échec propre (relecture vide, aucun crash, aucun gel).
        var sbGeant = new StringBuilder();
        for (int i = 0; i < 100_000; i++)
        {
            if (i > 0) sbGeant.Append(';');
            sbGeant.Append("k").Append(i).Append("=v").Append(i);
        }
        long msGeant = ctx.Chronometrer("SetData de 100 000 paires (au-delà de la borne)", () => DataHelper.SetData(bouton, sbGeant.ToString()));
        var toutGeant = DataHelper.GetAllData(bouton);
        ctx.Journal($"100 000 paires posées en {msGeant} ms ; GetAllData = {toutGeant.Count} paires (rejet attendu)");
        ctx.VerifierEgal(0, toutGeant.Count, "Au-delà de la borne : relecture vide (échec propre)");
        DataHelper.ClearDataValues(bouton);

        // Clés exotiques : espaces, accents, emoji.
        DataHelper.SetData(bouton, "  clé été  =  valeur 🎉 ;🔑=secret;Groupe=Menu");
        ctx.Journal($"clé été=[{DataHelper.GetDataValue(bouton, "clé été")}], 🔑=[{DataHelper.GetDataValue(bouton, "🔑")}], groupe (casse)=[{DataHelper.GetDataValue(bouton, "groupe")}]");
        ctx.VerifierEgal("valeur 🎉", DataHelper.GetDataValue(bouton, "clé été"), "Clé accentuée avec espaces");
        ctx.VerifierEgal("secret", DataHelper.GetDataValue(bouton, "🔑"), "Clé emoji");
        ctx.VerifierEgal("Menu", DataHelper.GetDataValue(bouton, "GROUPE"), "Nom insensible à la casse");

        // Valeur contenant « = » : coupée sur le PREMIER « = » seulement.
        DataHelper.SetData(bouton, "a=b=c=d");
        ctx.VerifierEgal("b=c=d", DataHelper.GetDataValue(bouton, "a"), "Valeur contenant des « = »");

        // Noms dégénérés via SetDataValue.
        DataHelper.ClearDataValues(bouton);
        DataHelper.SetDataValue(bouton, null!, "x");
        DataHelper.SetDataValue(bouton, "", "x");
        DataHelper.SetDataValue(bouton, "   ", "x");
        ctx.VerifierEgal(0, DataHelper.GetAllData(bouton).Count, "Noms null/vide/espaces : rien ne doit être posé");

        // Injection 1 : nom « = » — la donnée survit-elle à l'aller-retour ?
        DataHelper.SetDataValue(bouton, "=", "piege");
        string? reluEgal = DataHelper.GetDataValue(bouton, "=");
        ctx.Journal($"SetDataValue(nom « = ») → relu [{reluEgal}], Data brut=[{DataHelper.GetData(bouton)}]");

        // Injection 2 : nom contenant « ; » — crée-t-il une clé fantôme ?
        DataHelper.ClearDataValues(bouton);
        DataHelper.SetDataValue(bouton, "a;b", "v");
        string? reluAB = DataHelper.GetDataValue(bouton, "a;b");
        string? fantomeB = DataHelper.GetDataValue(bouton, "b");
        ctx.Journal($"SetDataValue(nom « a;b ») → relu a;b=[{reluAB}], clé fantôme b=[{fantomeB}], Data brut=[{DataHelper.GetData(bouton)}]");

        // Injection 3 : valeur contenant « ;cle=valeur ».
        DataHelper.ClearDataValues(bouton);
        DataHelper.SetDataValue(bouton, "k", "x;admin=oui");
        string? reluK = DataHelper.GetDataValue(bouton, "k");
        string? injecte = DataHelper.GetDataValue(bouton, "admin");
        ctx.Journal($"SetDataValue(k, « x;admin=oui ») → k=[{reluK}], admin injecté=[{injecte}], Data brut=[{DataHelper.GetData(bouton)}]");

        // Espaces significatifs (v57, C27) : ils survivent à
        // l'aller-retour (JSON natif depuis la v59 ; \s avant).
        DataHelper.ClearDataValues(bouton);
        DataHelper.SetDataValue(bouton, "k", " v ");
        string? reluEspaces = DataHelper.GetDataValue(bouton, "k");
        ctx.Journal($"Valeur «  v  » → relu [{reluEspaces}], Data brut=[{DataHelper.GetData(bouton)}]");

        // Rétrocompatibilité : une ancienne chaîne écrite sans
        // échappement (antislash littéral) se relit pareil.
        DataHelper.SetData(bouton, "k=a\\path");
        string? reluAncien = DataHelper.GetDataValue(bouton, "k");
        ctx.Journal($"Ancienne chaîne « k=a\\path » → relu [{reluAncien}]");

        ctx.Verifier(reluEgal == "piege" && reluAB == "v" && reluK == "x;admin=oui"
                && reluEspaces == " v " && reluAncien == "a\\path",
            "Injection/perte silencieuse dans DataHelper : " +
            $"nom « = » relu=[{reluEgal}] (attendu [piege]) ; " +
            $"nom « a;b » relu=[{reluAB}] (attendu [v]), clé fantôme b=[{fantomeB}] ; " +
            $"valeur « x;admin=oui » relue k=[{reluK}] (attendu [x;admin=oui]), clé injectée admin=[{injecte}] ; " +
            $"valeur «  v  » relue=[{reluEspaces}] (attendu [ v ]) ; " +
            $"ancienne chaîne relue=[{reluAncien}] (attendu [a\\path]). " +
            "Attendu v57 : échappement à l'écriture, décodage à la lecture, antislash non reconnu littéral.");
        return Task.CompletedTask;
    }
}

// ---------------------------------------------------------------------
// SEC-05 — DataHelper : FindByData profond et racines dégénérées
// ---------------------------------------------------------------------
public sealed class Sec05DataHelperRecherche : ScenarioBase
{
    public override string Id => "SEC-05";
    public override string Groupe => "Sécurité";
    public override string Titre => "DataHelper : FindByData sur arbre profond et racine null";
    public override string Controle => "DataHelper";
    public override string Description =>
        "Arbre logique de 100 niveaux avec la cible au fond, racine null, nom vide : " +
        "la recherche doit trouver la cible et rejeter proprement les entrées null.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Arbre profond : 100 Border imbriqués, cible au fond.
        var cible = new ButtonCustom { Content = "Fond" };
        DataHelper.SetData(cible, "groupe=profond;niveau=100");
        DependencyObject courant = cible;
        for (int i = 0; i < 100; i++)
        {
            var bordure = new Border { Child = (UIElement)courant };
            DataHelper.SetData(bordure, $"niveau={99 - i}");
            courant = bordure;
        }
        ctx.Zone.Children.Add((UIElement)courant);
        await ctx.PomperAsync();

        long ms = 0;
        IReadOnlyList<DependencyObject> trouves = Array.Empty<DependencyObject>();
        ms = ctx.Chronometrer("FindByData sur 101 niveaux", () =>
            trouves = DataHelper.FindByData(ctx.Zone, "groupe", "profond"));
        ctx.Journal($"FindByData(groupe=profond) : {trouves.Count} résultat(s) en {ms} ms.");
        ctx.VerifierEgal(1, trouves.Count, "Cible au fond de l'arbre");
        ctx.Verifier(ReferenceEquals(trouves[0], cible), "L'élément trouvé doit être la cible du fond.");

        var parNom = DataHelper.FindByDataName(ctx.Zone, "niveau");
        ctx.Journal($"FindByDataName(niveau) : {parNom.Count} éléments (100 bordures + cible = 101 attendus).");
        ctx.VerifierEgal(101, parNom.Count, "FindByDataName sur tout l'arbre");

        // Sensibilité à la casse de la VALEUR.
        ctx.VerifierEgal(0, DataHelper.FindByData(ctx.Zone, "groupe", "PROFOND").Count,
            "Valeur sensible à la casse : PROFOND ne doit rien trouver");

        // Nom vide / espaces : liste vide, pas d'exception.
        ctx.VerifierEgal(0, DataHelper.FindByData(ctx.Zone, "  ", "x").Count, "Nom espaces → liste vide");
        ctx.VerifierEgal(0, DataHelper.FindByDataName(ctx.Zone, "").Count, "Nom vide → liste vide");

        // Racine null : ArgumentNullException attendue (ThrowIfNull), journalisée comme comportement.
        bool exceptionRacine = false;
        try { DataHelper.FindByData(null!, "groupe", "profond"); }
        catch (ArgumentNullException) { exceptionRacine = true; }
        ctx.Journal($"FindByData(null, ...) → ArgumentNullException : {exceptionRacine}");
        ctx.Verifier(exceptionRacine, "FindByData avec racine null doit lever ArgumentNullException.");

        bool exceptionElement = false;
        try { DataHelper.GetDataValue(null!, "groupe"); }
        catch (ArgumentNullException) { exceptionElement = true; }
        ctx.Journal($"GetDataValue(null, ...) → ArgumentNullException : {exceptionElement}");
        ctx.Verifier(exceptionElement, "GetDataValue avec élément null doit lever ArgumentNullException.");

        ctx.Verifier(ms < 3000, $"FindByData sur 101 niveaux anormalement lent : {ms} ms.");
    }
}

// ---------------------------------------------------------------------
// SEC-06 — DataHelper : DataChanged en rafale ×10 000
// ---------------------------------------------------------------------
public sealed class Sec06DataChangedRafale : ScenarioBase
{
    public override string Id => "SEC-06";
    public override string Groupe => "Sécurité";
    public override string Titre => "DataHelper : DataChanged en rafale ×10 000";
    public override string Controle => "DataHelper";
    public override string Description =>
        "10 000 changements alternés : le compteur d'événements doit être exact. " +
        "Reposer la même valeur ne doit rien déclencher ; changer 2 clés = 1 événement Name=null.";

    public override Task ExecuterAsync(ContexteScenario ctx)
    {
        var bouton = new ButtonCustom { Content = "Rafale" };
        ctx.Zone.Children.Add(bouton);

        int compteur = 0;
        string? dernierNom = "∅";
        EventHandler<DataChangedEventArgs> handler = (_, e) =>
        {
            if (ReferenceEquals(e.Element, bouton))
            {
                compteur++;
                dernierNom = e.Name;
            }
        };
        DataHelper.DataChanged += handler;
        try
        {
            long ms = ctx.Chronometrer("10 000 SetDataValue alternés", () =>
            {
                for (int i = 0; i < 10_000; i++)
                    DataHelper.SetDataValue(bouton, "compteur", (i % 2).ToString(CultureInfo.InvariantCulture));
            });
            ctx.Journal($"Rafale : {compteur} événements en {ms} ms, dernier Name=[{dernierNom}], valeur finale=[{DataHelper.GetDataValue(bouton, "compteur")}]");
            ctx.VerifierEgal(10_000, compteur, "Événements DataChanged pour 10 000 changements réels");
            ctx.VerifierEgal("compteur", dernierNom, "Name du dernier événement (une seule clé changée)");

            // Même valeur reposée : aucun événement.
            int avant = compteur;
            DataHelper.SetDataValue(bouton, "compteur", "1");
            DataHelper.SetData(bouton, DataHelper.GetData(bouton));
            ctx.Journal($"Repose à l'identique : {compteur - avant} événement(s) (0 attendu).");
            ctx.VerifierEgal(avant, compteur, "Aucun événement quand rien ne change");

            // Deux clés d'un coup : un seul événement, Name = null.
            avant = compteur;
            DataHelper.SetData(bouton, "compteur=7;autre=oui");
            ctx.Journal($"Changement de 2 clés : {compteur - avant} événement(s), Name=[{dernierNom ?? "null"}].");
            ctx.VerifierEgal(avant + 1, compteur, "Un seul événement pour un changement multiple");
            ctx.Verifier(dernierNom == null, "Name doit être null quand plusieurs clés changent.");

            // Retrait d'une clé : événement précis avec NewValue null.
            string? nomRetrait = "∅";
            string? nouvelleRetrait = "∅";
            EventHandler<DataChangedEventArgs> handlerRetrait = (_, e) =>
            {
                if (ReferenceEquals(e.Element, bouton)) { nomRetrait = e.Name; nouvelleRetrait = e.NewValue; }
            };
            DataHelper.DataChanged += handlerRetrait;
            try
            {
                ctx.Verifier(DataHelper.RemoveDataValue(bouton, "autre"), "RemoveDataValue(autre) devrait retourner True.");
            }
            finally { DataHelper.DataChanged -= handlerRetrait; }
            ctx.Journal($"Retrait de « autre » : Name=[{nomRetrait}], NewValue=[{nouvelleRetrait ?? "null"}].");
            ctx.Verifier(nomRetrait == "autre" && nouvelleRetrait == null,
                "Le retrait doit lever un événement Name=autre, NewValue=null.");
        }
        finally { DataHelper.DataChanged -= handler; }
        return Task.CompletedTask;
    }
}

// ---------------------------------------------------------------------
// SEC-07 — FilePicker : chemins réservés et interdits
// ---------------------------------------------------------------------
public sealed class Sec07FilePickerChemins : ScenarioBase
{
    public override string Id => "SEC-07";
    public override string Groupe => "Sécurité";
    public override string Titre => "FilePicker : chemins réservés, interdits et géants";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "SelectedFilePath posé à CON, NUL, dossier, 1 000 caractères, caractères interdits < > | \" ? * : " +
        "la propriété doit encaisser sans crash ni création de fichier (chaînes seulement).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 380 };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();

        int evenements = 0;
        picker.SelectedFilePathChanged += (_, _) => evenements++;

        string[] chemins =
        {
            "CON", "NUL", "AUX", "PRN", "COM1", "LPT1",
            @"C:\dossier\",
            @"C:\dossier\fichier.txt",
            "chemin<interdit>.txt",
            "a|b\"c?d*e.txt",
            "\\\\serveur\\partage\\fichier.txt",
            @"C:\dossier\..\..\Windows\win.ini",
            new string('a', 1000),
            "   ",
            "fichier avec espaces et émoji 🎉.txt"
        };
        foreach (string chemin in chemins)
        {
            picker.SelectedFilePath = chemin;
            await ctx.PomperAsync();
            string relu = picker.SelectedFilePath;
            ctx.Journal($"Chemin [{(chemin.Length > 40 ? chemin[..40] + "…" : chemin)}] → relu identique : {relu == chemin}, IsVisible={picker.IsVisible}");
            ctx.Verifier(relu == chemin, $"Le chemin posé devrait être relu tel quel : [{chemin}] → [{relu}].");
            ctx.Verifier(picker.IsVisible, "Le FilePicker doit rester visible après chaque pose.");
        }

        // null est ramené à "" par coercition (documenté).
        picker.SelectedFilePath = null!;
        ctx.Journal($"null → relu [{picker.SelectedFilePath}] (\"\" attendu).");
        ctx.VerifierEgal(string.Empty, picker.SelectedFilePath, "null ramené à chaîne vide");

        ctx.Journal($"SelectedFilePathChanged déclenché {evenements} fois pour {chemins.Length + 1} poses.");
        ctx.Verifier(evenements >= chemins.Length, "Chaque pose distincte doit déclencher SelectedFilePathChanged.");
    }
}

// ---------------------------------------------------------------------
// SEC-08 — FilePicker : fichier supprimé, dossier, Filter malformé
// ---------------------------------------------------------------------
public sealed class Sec08FilePickerFilterEtFichiers : ScenarioBase
{
    public override string Id => "SEC-08";
    public override string Groupe => "Sécurité";
    public override string Titre => "FilePicker : fichier supprimé, dossier et Filter malformé";
    public override string Controle => "FilePickerCustom";
    public override string Description =>
        "Fichier temp sélectionné puis supprimé, dossier existant comme « fichier », Filter malformés " +
        "(« ||| », « *.txt| », « a|b|c ») : segments impairs OU vides coercés à null à la pose (correctif SEC-08, " +
        "segments vides audit v59 : FileDialog lève à la confirmation, pas au setter), " +
        "formes saines conservées, aucun ArgumentException à la pose sur OpenFileDialog.Filter. " +
        "Mode Save vers un dossier inexistant (propriétés seulement, aucun dialogue confirmé).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new FilePickerCustom { Width = 380 };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();

        // Fichier temp réel (dossier temp du système), puis suppression.
        string fichier = ctx.FichierTemp("contenu de stress");
        picker.SelectedFilePath = fichier;
        await ctx.PomperAsync();
        ctx.Verifier(File.Exists(fichier), "Le fichier temp devrait exister avant suppression.");
        File.Delete(fichier);
        await ctx.PomperAsync();
        ctx.Journal($"Fichier supprimé après sélection : SelectedFilePath=[{picker.SelectedFilePath}], IsVisible={picker.IsVisible}.");
        ctx.Verifier(picker.SelectedFilePath == fichier,
            "Après suppression externe, le chemin sélectionné doit rester affiché (pas de crash, pas d'effacement silencieux).");
        ctx.Verifier(picker.IsVisible, "Le contrôle doit survivre à la suppression du fichier sélectionné.");

        // Dossier existant posé comme chemin de fichier.
        string dossierTemp = Path.GetTempPath();
        picker.SelectedFilePath = dossierTemp;
        await ctx.PomperAsync();
        ctx.Journal($"Dossier temp posé comme fichier : relu=[{picker.SelectedFilePath}].");
        ctx.Verifier(picker.SelectedFilePath == dossierTemp, "Le chemin de dossier doit être relu tel quel.");

        // Mode Save + dossier inexistant : propriétés seulement.
        picker.Mode = FilePickerMode.Save;
        picker.InitialDirectory = Path.Combine(Path.GetTempPath(), "dossier-inexistant-stress-xyz");
        picker.SelectedFilePath = Path.Combine(picker.InitialDirectory, "sortie.txt");
        await ctx.PomperAsync();
        ctx.Journal($"Mode Save, InitialDirectory inexistant : aucun fichier créé = {!File.Exists(picker.SelectedFilePath)}.");
        ctx.Verifier(!File.Exists(picker.SelectedFilePath), "Aucun fichier ne doit être créé sans confirmation de dialogue.");
        picker.Mode = FilePickerMode.Open;

        // Filter malformés (correctif SEC-08, v59 ; segments
        // vides : audit v59) : la librairie valide Filter à la
        // pose (coercition) — un nombre impair de segments
        // « | » (« a|b|c ») OU un segment vide (« |*.txt »,
        // « Texte| », « ||| ») est ramené à null, donc au
        // filtre localisé à l'ouverture. Les segments vides
        // passent le setter de FileDialog mais lèvent
        // InvalidOperationException dans ProcessFileNames à la
        // confirmation (GetFilterExtensions découpe avec
        // RemoveEmptyEntries) : les conserver perdait le
        // fichier choisi en silence. Seules les formes à
        // segments pairs et non vides sont conservées telles
        // quelles. Second filet à l'ouverture :
        // BrowseButton_Click garde la pose de dialog.Filter
        // (try/catch, repli localisé, v57 W12) et ShowDialog
        // (try/catch). On réplique la pose sur le dialogue
        // sans l'ouvrir (bloquant).
        string[] filtres = { "|||", "*.txt|", "Texte|", "|*.txt", "a|b|c" };
        var explosions = new List<string>();
        foreach (string filtre in filtres)
        {
            picker.Filter = filtre;
            await ctx.PomperAsync();
            string? relu = picker.Filter;
            ctx.Journal($"Filter posé « {filtre} » : relu « {relu ?? "null"} ».");
            string[] segments = filtre.Split('|');
            bool sain = segments.Length % 2 == 0 && segments.All(s => s.Length > 0);
            ctx.Verifier(sain ? relu == filtre : relu == null,
                $"Filter « {filtre} » : relu « {relu ?? "null"} », attendu {(sain ? "conservé tel quel (segments pairs non vides)" : "null (coercition SEC-08)")}.");
            try
            {
                var dialog = new Microsoft.Win32.OpenFileDialog { Filter = relu };
                ctx.Journal($"Filter relu « {relu ?? "null"} » : accepté par OpenFileDialog.Filter (dialogue non ouvert).");
                _ = dialog;
            }
            catch (ArgumentException ex)
            {
                explosions.Add($"« {filtre} » → relu « {relu ?? "null"} » → {ex.GetType().Name}");
                ctx.Journal($"Filter relu « {relu ?? "null"} » : OpenFileDialog.Filter lève {ex.GetType().Name} — la coercition SEC-08 n'a pas assaini la valeur.");
            }
        }

        // Filtre légitime : conservé au caractère près.
        picker.Filter = "Images|*.png;*.jpg|Tous les fichiers|*.*";
        await ctx.PomperAsync();
        ctx.Verifier(picker.Filter == "Images|*.png;*.jpg|Tous les fichiers|*.*",
            $"Filter légitime altéré par la coercition : relu « {picker.Filter} ».");

        picker.Filter = null;
        ctx.Verifier(explosions.Count == 0,
            "Filter malformé non assaini par la librairie : OpenFileDialog.Filter lève pour " +
            string.Join(", ", explosions) + ". Attendu (correctif SEC-08) : coercition à la pose (segments impairs ou vides → null) + repli gardé à l'ouverture.");
    }
}

// ---------------------------------------------------------------------
// SEC-09 — Cultures : NumericUpDown, Slider (bulle), Rating
// ---------------------------------------------------------------------
public sealed class Sec09CulturesNumeriques : ScenarioBase
{
    public override string Id => "SEC-09";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : justification Debug (3 127 ms)
    // remplacée. Release round 4 : 3 621 ms (bascules
    // de culture + formatages répétés, coût inhérent
    // de la machinerie de formatage). Seuil 4 500 =
    // mesuré + marge ~25 %.
    public override long SeuilLentMs => 4500;
    public override string Groupe => "Sécurité";
    public override string Titre => "Cultures : NumericUpDown, bulle Slider, Rating";
    public override string Controle => "NumericUpDownCustom, SliderCustom, RatingCustom";
    public override string Description =>
        "Cultures tr-TR, ar-EG, de-DE, fr-FR tour à tour : affichage et relecture des nombres " +
        "(« 1,5 » vs « 1.5 », « 1 234,5 ») doivent rester cohérents en aller-retour. Culture restaurée après. " +
        "Lent OK justifié (journal 145, voir StressTest/LENTS-JUSTIFIES.md) : stall isolé de l'intervalle " +
        "d'installation (premier usage des cultures du processus), blocs cultures et assertions normaux ; " +
        "plafond inchangé, réouverture si l'excès se localise dans un bloc culture ou se répète.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        CultureInfo cultureOrigine = Thread.CurrentThread.CurrentCulture;
        CultureInfo cultureUiOrigine = Thread.CurrentThread.CurrentUICulture;
        // Warm-up cultures (journal-seul, décision Samuel — Lent OK SEC-09,
        // voir StressTest/LENTS-JUSTIFIES.md) : le premier usage des cultures
        // du processus (chargement des données de globalisation ICU) et une
        // pompe de stabilisation sortent du temps jugé, comme le settle
        // VIE-01 (b). Assertions, ordre et chronos jugés inchangés ; les
        // sous-chronos journalisés nomment tout résidu.
        var chronoWarmup = System.Diagnostics.Stopwatch.StartNew();
        foreach (string nomWarmup in new[] { "fr-FR", "de-DE", "tr-TR", "ar-EG" })
        {
            CultureInfo cultureWarmup = CultureInfo.GetCultureInfo(nomWarmup);
            _ = cultureWarmup.NumberFormat.NumberDecimalSeparator;
            _ = 1234.5.ToString(cultureWarmup);
            _ = double.TryParse("1,5", NumberStyles.Float, cultureWarmup, out _);
        }
        long msCulturesWarmup = chronoWarmup.ElapsedMilliseconds;
        await ctx.PomperAsync();
        ctx.Journal($"Warm-up SEC-09 (journal-seul) : cultures {msCulturesWarmup} ms, total {chronoWarmup.ElapsedMilliseconds} ms.");
        ctx.ExclureTempsJournalSeul(chronoWarmup.ElapsedMilliseconds, "warm-up cultures SEC-09 (premier usage ICU + stabilisation)");
        var panneau = new StackPanel();
        var numerique = new NumericUpDownCustom { Width = 220, Minimum = -100000, Maximum = 100000, Value = 0 };
        var slider = new SliderCustom { Width = 260, Minimum = 0, Maximum = 2000, Value = 1234.5, ValueTooltip = true };
        var rating = new RatingCustom { Maximum = 5, AllowHalfIcons = true, Value = 3.5 };
        var leurre = new ButtonCustom { Content = "Valider" };
        panneau.Children.Add(numerique);
        panneau.Children.Add(slider);
        panneau.Children.Add(rating);
        panneau.Children.Add(leurre);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        Controls.TextBox? boite = SecAide.TrouverEnfant<Controls.TextBox>(numerique);
        ctx.Verifier(boite != null, "TextBox interne du NumericUpDown introuvable dans l'arbre visuel.");

        try
        {
            foreach (string nomCulture in new[] { "fr-FR", "de-DE", "tr-TR", "ar-EG" })
            {
                var culture = new CultureInfo(nomCulture);
                Thread.CurrentThread.CurrentCulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;
                ctx.Journal($"--- Culture {nomCulture} (séparateur décimal : « {culture.NumberFormat.NumberDecimalSeparator} ») ---");

                // Aller-retour affichage → relecture.
                numerique.Value = 1234.5;
                await ctx.PomperAsync();
                string affiche = boite!.Text;
                bool reluOk = double.TryParse(affiche, NumberStyles.Float, culture, out double relu);
                ctx.Journal($"NumericUpDown Value=1234.5 → affiché « {affiche} » → relu {relu} (parse {reluOk}).");
                ctx.Verifier(reluOk && Math.Abs(relu - 1234.5) < 1e-9,
                    $"[{nomCulture}] Aller-retour cassé : affiché « {affiche} » ne se relit pas en 1234.5.");

                // Saisies tapées : virgule, point, espace de milliers.
                foreach (string saisie in new[] { "1,5", "1.5", "1 234,5", "1 234.5" })
                {
                    numerique.Value = 7;
                    await ctx.PomperAsync();
                    await SecAide.TaperEtValiderAsync(ctx, boite, saisie, leurre);
                    ctx.Journal($"[{nomCulture}] saisie « {saisie} » → Value={numerique.Value.ToString(CultureInfo.InvariantCulture)}, affiché « {boite.Text} ».");
                    // Cohérence : ce qui est affiché après commit doit se relire en Value.
                    bool coherent = double.TryParse(boite.Text, NumberStyles.Float, culture, out double relu2)
                        && Math.Abs(relu2 - numerique.Value) < 1e-9;
                    ctx.Verifier(coherent,
                        $"[{nomCulture}] Après saisie « {saisie} », l'affichage « {boite.Text} » ne se relit pas en Value={numerique.Value}.");
                }

                // Bulle du Slider : FormatTooltipValue (privé) via réflexion.
                var methode = typeof(SliderCustom).GetMethod("FormatTooltipValue",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (methode != null)
                {
                    string bulle = (string)methode.Invoke(slider, null)!;
                    bool bulleOk = double.TryParse(bulle, NumberStyles.Float, CultureInfo.InvariantCulture, out double reluBulle);
                    ctx.Journal($"[{nomCulture}] bulle Slider pour 1234.5 : « {bulle} » (format InvariantCulture dans le code) — écart avec la culture : {bulle != 1234.5.ToString("0.##", culture)}.");
                    ctx.Verifier(bulleOk && Math.Abs(reluBulle - 1234.5) < 1e-9,
                        $"[{nomCulture}] La bulle « {bulle} » ne se relit pas en 1234.5.");
                }
                else ctx.Journal("FormatTooltipValue introuvable par réflexion : bulle non vérifiée.");

                // Rating : la culture ne doit pas changer la valeur.
                rating.Value = 3.5;
                await ctx.PomperAsync();
                ctx.Verifier(Math.Abs(rating.Value - 3.5) < 1e-9,
                    $"[{nomCulture}] Rating.Value a changé sous l'effet de la culture : {rating.Value}.");
            }
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = cultureOrigine;
            Thread.CurrentThread.CurrentUICulture = cultureUiOrigine;
            ctx.Journal($"Culture restaurée : {cultureOrigine.Name}.");
        }
    }
}

// ---------------------------------------------------------------------
// SEC-10 — Cultures : DatePicker et TimePicker
// ---------------------------------------------------------------------
public sealed class Sec10CulturesDates : ScenarioBase
{
    public override string Id => "SEC-10";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : justification Debug (2 739 ms)
    // remplacée. Release round 4 : 3 281 ms (bascules
    // de culture + formatages répétés, coût inhérent
    // de la machinerie de formatage). Seuil 4 500 =
    // mesuré + marge ~25 %.
    public override long SeuilLentMs => 4500;
    public override string Groupe => "Sécurité";
    public override string Titre => "Cultures : DatePicker et TimePicker";
    public override string Controle => "DatePickerCustom, TimePickerCustom";
    public override string Description =>
        "« 31/12/2025 » vs « 12/31/2025 » sous fr-FR, en-US, tr-TR, de-DE : le format exact (Invariant) " +
        "et le repli culture doivent donner des dates cohérentes en aller-retour. Culture restaurée après.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        CultureInfo cultureOrigine = Thread.CurrentThread.CurrentCulture;
        CultureInfo cultureUiOrigine = Thread.CurrentThread.CurrentUICulture;
        var panneau = new StackPanel();
        var datePicker = new DatePickerCustom { Width = 240 };
        var timePicker = new TimePickerCustom { Width = 240 };
        var leurre = new ButtonCustom { Content = "Valider" };
        panneau.Children.Add(datePicker);
        panneau.Children.Add(timePicker);
        panneau.Children.Add(leurre);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        Controls.TextBox? boiteDate = SecAide.TrouverEnfant<Controls.TextBox>(datePicker);
        Controls.TextBox? boiteHeure = SecAide.TrouverEnfant<Controls.TextBox>(timePicker);
        ctx.Verifier(boiteDate != null && boiteHeure != null, "TextBox internes DatePicker/TimePicker introuvables.");
        ctx.Journal($"DateFormat=[{datePicker.DateFormat}], TimeFormat=[{timePicker.TimeFormat}]");

        var cible = new DateTime(2025, 12, 31);
        try
        {
            foreach (string nomCulture in new[] { "fr-FR", "en-US", "tr-TR", "de-DE" })
            {
                var culture = new CultureInfo(nomCulture);
                Thread.CurrentThread.CurrentCulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;
                ctx.Journal($"--- Culture {nomCulture} ---");

                // Format exact dd/MM/yyyy : doit marcher dans TOUTES les cultures.
                datePicker.SelectedDate = new DateTime(2020, 1, 1);
                await SecAide.TaperEtValiderAsync(ctx, boiteDate!, "31/12/2025", leurre);
                ctx.Journal($"[{nomCulture}] « 31/12/2025 » → SelectedDate={datePicker.SelectedDate:yyyy-MM-dd}, affiché « {boiteDate!.Text} ».");
                ctx.Verifier(datePicker.SelectedDate == cible,
                    $"[{nomCulture}] « 31/12/2025 » (format exact) devrait donner 2025-12-31, obtenu {datePicker.SelectedDate}.");

                // Format américain : repli culture seulement (accepté en en-US, rejeté ailleurs).
                datePicker.SelectedDate = new DateTime(2020, 1, 1);
                await SecAide.TaperEtValiderAsync(ctx, boiteDate, "12/31/2025", leurre);
                ctx.Journal($"[{nomCulture}] « 12/31/2025 » → SelectedDate={datePicker.SelectedDate:yyyy-MM-dd} (repli culture : {(datePicker.SelectedDate == cible ? "accepté" : "rejeté, date inchangée")}).");
                ctx.Verifier(datePicker.SelectedDate == cible || datePicker.SelectedDate == new DateTime(2020, 1, 1),
                    $"[{nomCulture}] « 12/31/2025 » a produit une date incohérente : {datePicker.SelectedDate}.");

                // Aller-retour : SelectedDate → affiché → retapé → même date.
                datePicker.SelectedDate = cible;
                await ctx.PomperAsync();
                string affiche = boiteDate.Text;
                datePicker.SelectedDate = new DateTime(2020, 1, 1);
                await SecAide.TaperEtValiderAsync(ctx, boiteDate, affiche, leurre);
                ctx.Journal($"[{nomCulture}] aller-retour : affiché « {affiche} » → relu {datePicker.SelectedDate:yyyy-MM-dd}.");
                ctx.Verifier(datePicker.SelectedDate == cible,
                    $"[{nomCulture}] Aller-retour date cassé : « {affiche} » relu en {datePicker.SelectedDate}.");

                // Heure : aller-retour + saisie 23:59.
                timePicker.SelectedTime = new TimeSpan(23, 59, 0);
                await ctx.PomperAsync();
                string afficheHeure = boiteHeure!.Text;
                timePicker.SelectedTime = TimeSpan.Zero;
                await SecAide.TaperEtValiderAsync(ctx, boiteHeure, afficheHeure, leurre);
                ctx.Journal($"[{nomCulture}] heure affichée « {afficheHeure} » → relue {timePicker.SelectedTime}.");
                ctx.Verifier(timePicker.SelectedTime == new TimeSpan(23, 59, 0),
                    $"[{nomCulture}] Aller-retour heure cassé : « {afficheHeure} » relu en {timePicker.SelectedTime}.");

                timePicker.SelectedTime = TimeSpan.Zero;
                await SecAide.TaperEtValiderAsync(ctx, boiteHeure, "11:59 PM", leurre);
                ctx.Journal($"[{nomCulture}] « 11:59 PM » → {timePicker.SelectedTime} (repli culture).");
                ctx.Verifier(timePicker.SelectedTime == new TimeSpan(23, 59, 0) || timePicker.SelectedTime == TimeSpan.Zero,
                    $"[{nomCulture}] « 11:59 PM » a produit une heure incohérente : {timePicker.SelectedTime}.");
            }
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = cultureOrigine;
            Thread.CurrentThread.CurrentUICulture = cultureUiOrigine;
            ctx.Journal($"Culture restaurée : {cultureOrigine.Name}.");
        }
    }
}

// ---------------------------------------------------------------------
// SEC-11 — Null, vide et espaces sur les propriétés texte
// ---------------------------------------------------------------------
public sealed class Sec11NullsTexte : ScenarioBase
{
    public override string Id => "SEC-11";
    public override string Groupe => "Sécurité";
    public override string Titre => "Null, vide et espaces sur les propriétés texte";
    public override string Controle => "TextBoxCustom, PasswordBoxCustom, PasswordRevealCustom, ComboBoxCustom, CardCustom, ExpanderCustom, TagBoxCustom, FilePickerCustom, RichTextBoxCustom, SearchBoxCustom";
    public override string Description =>
        "Pour chaque contrôle à propriétés string : poser null, puis \"\", puis \"   \" — " +
        "aucun crash, rendu dégradé propre, valeurs relues cohérentes.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var tb = new TextBoxCustom { Width = 240 };
        var pwd = new PasswordBoxCustom { Width = 240 };
        var reveal = new PasswordRevealCustom { Width = 240 };
        var combo = new ComboBoxCustom { Width = 240 };
        var carte = new CardCustom { Width = 240, Content = new TextBlock { Text = "Contenu" } };
        var expander = new ExpanderCustom { Width = 240, Content = new TextBlock { Text = "Contenu" } };
        var tags = new TagBoxCustom { Width = 240 };
        var picker = new FilePickerCustom { Width = 240 };
        var rtb = new RichTextBoxCustom { Width = 240, Height = 80 };
        var recherche = new SearchBoxCustom { Width = 240 };
        foreach (UIElement c in new UIElement[] { tb, pwd, reveal, combo, carte, expander, tags, picker, rtb, recherche })
            panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        string?[] valeurs = { null, "", "   " };
        foreach (string? v in valeurs)
        {
            string etiquette = v == null ? "null" : $"« {v} »";
            tb.Text = v!; tb.Watermark = v!; tb.ErrorMessage = v; tb.InputMask = v;
            pwd.Password = v!; pwd.Watermark = v!;
            reveal.Password = v!; reveal.Watermark = v!;
            combo.Placeholder = v!;
            carte.Title = v!;
            expander.Header = v;
            tags.Watermark = v!;
            picker.Watermark = v!; picker.DialogTitle = v; picker.Filter = v;
            rtb.Text = v!; rtb.Watermark = v!; rtb.SearchText = v!;
            recherche.Text = v!; recherche.Watermark = v!;
            await ctx.PomperAsync();

            // v59 (lot 3) : Password n'est jamais null (CLR
            // alignée PasswordBox natif, null posé = vide) et
            // sa valeur n'est jamais journalisée : longueurs.
            ctx.Journal($"{etiquette} : TextBox.Text=[{tb.Text}] (null={tb.Text == null}), IsValid={tb.IsValid}, " +
                $"PasswordBox {pwd.Password.Length} car., Reveal {reveal.Password.Length} car., " +
                $"RichTextBox.Text=[{rtb.Text}], WordCount={rtb.WordCount}");
            ctx.Verifier(pwd.Password != null && reveal.Password != null,
                "Password ne doit jamais être null après pose (null = vide, contrat v59).");
            ctx.Verifier(tb.Text != null, $"TextBox.Text ne doit jamais être null après pose de {etiquette}.");
            ctx.Verifier(tb.IsValid, $"Sans masque (InputMask={etiquette}), IsValid doit rester True.");
            foreach (FrameworkElement c in new FrameworkElement[] { tb, pwd, reveal, combo, carte, expander, tags, picker, rtb, recherche })
                ctx.Verifier(c.IsVisible, $"{c.GetType().Name} doit rester visible après pose de {etiquette} partout.");
        }

        // Espaces seuls : le champ n'est pas « vide » pour la validation.
        tb.InputMask = "[a-z]+";
        tb.Text = "   ";
        ctx.Journal($"Masque [a-z]+, texte «    » : IsValid={tb.IsValid} (False attendu : pas vide, ne matche pas).");
        ctx.Verifier(!tb.IsValid, "Un texte d'espaces ne doit pas matcher [a-z]+.");
        tb.Text = "";
        ctx.Verifier(tb.IsValid, "Un champ vide est toujours valide (règle documentée).");
    }
}

// ---------------------------------------------------------------------
// SEC-12 — Collections null et pinceaux null
// ---------------------------------------------------------------------
public sealed class Sec12NullsCollectionsPinceaux : ScenarioBase
{
    public override string Id => "SEC-12";
    public override string Groupe => "Sécurité";
    public override string Titre => "Collections null et pinceaux null";
    public override string Controle => "ComboBoxCustom, SegmentedControlCustom, TagBoxCustom, ListBoxCustom, ButtonCustom, TextBoxCustom, CardCustom";
    public override string Description =>
        "ItemsSource/Tags mis à null après avoir eu des items ; Background/Foreground/BorderBrush null ; " +
        "NeonColor transparent ; FontFamily null : aucun crash, état cohérent.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var combo = new ComboBoxCustom { Width = 240, ItemsSource = new[] { "Un", "Deux", "Trois" }, SelectedIndex = 1 };
        var segmente = new SegmentedControlCustom { Width = 300, ItemsSource = new[] { "A", "B", "C" } };
        var tags = new TagBoxCustom { Width = 240, Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "alpha", "beta" } };
        var liste = new ListBoxCustom { Width = 240, Height = 80, ItemsSource = new[] { "x", "y" } };
        var bouton = new ButtonCustom { Content = "Bouton", Width = 160 };
        var tb = new TextBoxCustom { Width = 240, Text = "texte" };
        var carte = new CardCustom { Width = 240, Title = "Carte", Content = new TextBlock { Text = "Contenu" } };
        foreach (UIElement c in new UIElement[] { combo, segmente, tags, liste, bouton, tb, carte })
            panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        ctx.Journal($"État initial : Combo SelectedIndex={combo.SelectedIndex}, Segmenté SelectedIndex={segmente.SelectedIndex}, Tags={tags.Tags?.Count}.");

        // Collections → null.
        combo.ItemsSource = null!;
        segmente.ItemsSource = null!;
        tags.Tags = null;
        liste.ItemsSource = null;
        await ctx.PomperAsync();
        ctx.Journal($"Après null : Combo SelectedIndex={combo.SelectedIndex}, SelectedItem=[{combo.SelectedItem}], " +
            $"Segmenté SelectedIndex={segmente.SelectedIndex}, Tags null={tags.Tags == null}, Liste items={liste.Items.Count}.");
        ctx.Verifier(combo.SelectedItem == null, "ItemsSource null : SelectedItem doit retomber à null.");
        ctx.Verifier(segmente.SelectedIndex < 0 || segmente.SelectedItem == null,
            $"Segmenté sans items : SelectedIndex={segmente.SelectedIndex} avec SelectedItem=[{segmente.SelectedItem}] — incohérent.");

        // Ajout après null (TagBox doit repartir proprement ou refuser proprement).
        int ajoutes = tags.AddTagsFromText("gamma");
        await ctx.PomperAsync();
        ctx.Journal($"AddTagsFromText après Tags=null : {ajoutes} ajouté(s), Tags=[{(tags.Tags == null ? "null" : string.Join(",", tags.Tags))}].");
        ctx.Verifier(ajoutes == 0 || (tags.Tags != null && tags.Tags.Contains("gamma")),
            "Après Tags=null, AddTagsFromText doit soit recréer la collection, soit ne rien ajouter — pas un état fantôme.");

        // Pinceaux null partout.
        foreach (Control c in new Control[] { bouton, tb, combo })
        {
            c.Background = null!;
            c.Foreground = null!;
            c.BorderBrush = null!;
        }
        carte.Background = null!;
        carte.BorderBrush = null!;
        bouton.Neon = true;
        bouton.NeonColor = Colors.Transparent;
        tb.Neon = true;
        tb.NeonColor = Colors.Transparent;
        await ctx.PomperAsync();
        ctx.Journal("Pinceaux null + Neon transparent : rendu pompé sans crash.");
        foreach (FrameworkElement c in new FrameworkElement[] { combo, segmente, tags, liste, bouton, tb, carte })
            ctx.Verifier(c.IsVisible, $"{c.GetType().Name} doit rester visible avec des pinceaux null.");

        // FontFamily null : WPF peut le refuser — on journalise le comportement.
        try
        {
            bouton.FontFamily = null!;
            await ctx.PomperAsync();
            ctx.Journal($"FontFamily=null accepté ; relu : {(bouton.FontFamily == null ? "null" : bouton.FontFamily.Source)}.");
        }
        catch (Exception ex)
        {
            ctx.Journal($"FontFamily=null refusé par WPF : {ex.GetType().Name} (comportement journalisé, pas un crash du scénario).");
        }
        ctx.Verifier(bouton.IsVisible, "Le bouton doit survivre à FontFamily=null.");
    }
}

// ---------------------------------------------------------------------
// SEC-13 — Aucun parse XAML/HTML depuis le texte utilisateur
// ---------------------------------------------------------------------
public sealed class Sec13InjectionXamlHtml : ScenarioBase
{
    public override string Id => "SEC-13";
    public override string Groupe => "Sécurité";
    public override string Titre => "Charges XAML/HTML posées comme texte : aucun parse";
    public override string Controle => "TextBoxCustom, RichTextBoxCustom, TagBoxCustom, CardCustom";
    public override string Description =>
        "« <Button Content=\\\"pwn\\\"/> », entités, « <script> », « <img onerror> » dans les textes et l'aperçu Markdown : " +
        "le texte doit rester du texte (aucun élément créé, aucune navigation).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var tb = new TextBoxCustom { Width = 320 };
        var rtb = new RichTextBoxCustom { Width = 320, Height = 120 };
        var tags = new TagBoxCustom { Width = 320 };
        var carte = new CardCustom { Width = 320, Content = new TextBlock { Text = "Contenu" } };
        foreach (UIElement c in new UIElement[] { tb, rtb, tags, carte }) panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        int navigations = 0;
        rtb.AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler((_, e) =>
        {
            navigations++;
            e.Handled = true;
        }), true);

        string chargeXaml = "<Button Content=\"pwn\"/>";
        string chargeRun = "<Run Text=\"x\"/>";
        string chargeEntite = "&lt;script&gt;alert(1)&lt;/script&gt;";
        string chargeScript = "<script>alert(1)</script>";
        string chargeImg = "<img src=x onerror=alert(1)>";

        // Stabiliser l'arbre avant de compter : le débordement de
        // la barre (Dispatcher Loaded) déplace des boutons entre
        // barre et menu — compter avant sa première passe donnait
        // un faux écart (2 -> 3) sans aucun élément créé.
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        // Identités des boutons avant charges : le comptage brut
        // est fragile (les templates réalisent leurs parties
        // paresseusement et le TagBox crée un vrai bouton X par
        // pastille — le « 2 → 3 » du round 2 était le X du tag
        // ajouté, pas un élément parsé). On compare les
        // identités et on n'accepte comme nouveaux que les
        // boutons dynamiques légitimes (X de pastille TagBox,
        // parties PART_* de template), en plus des preuves
        // directes ci-dessous (conteneurs UI = 0, aucun pwn).
        static string IdentiteBouton(Controls.Button b)
        {
            string ancetre = "?";
            DependencyObject? courant = b;
            while (courant != null)
            {
                if (courant is TagBoxCustom) { ancetre = "TagBox"; break; }
                if (courant is RichTextBoxCustom) { ancetre = "RichTextBox"; break; }
                if (courant is TextBoxCustom) { ancetre = "TextBox"; break; }
                if (courant is CardCustom) { ancetre = "Card"; break; }
                courant = courant is Visual || courant is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(courant)
                    : LogicalTreeHelper.GetParent(courant);
            }
            string contenu = b.Content switch
            {
                string texte => texte,
                TextBlock tb => tb.Text,
                _ => b.Content?.GetType().Name ?? "null"
            };
            return $"{ancetre}|{b.Name}|{contenu}";
        }
        var boutonsAvant = SecAide.TousEnfants<Controls.Button>(ctx.Zone)
            .Select(IdentiteBouton).ToList();
        ctx.Journal($"Boutons avant charges : [{string.Join(" ; ", boutonsAvant)}].");

        tb.Text = chargeXaml;
        carte.Title = chargeXaml;
        int ajoutes = tags.AddTagsFromText(chargeRun);
        await ctx.PomperAsync();
        ctx.Journal($"TextBox.Text=[{tb.Text}], TagBox +{ajoutes} tag(s) : [{(tags.Tags == null ? "null" : string.Join(" | ", tags.Tags))}]");
        ctx.Verifier(tb.Text == chargeXaml, "Le texte XAML doit rester du texte littéral dans TextBox.");
        ctx.Verifier(tags.Tags != null && tags.Tags.Contains(chargeRun), "Le tag XAML doit rester un tag littéral.");

        rtb.Text = chargeXaml + "\n" + chargeEntite;
        await ctx.PomperAsync();
        ctx.Journal($"RichTextBox (source) : Text contient la charge littérale : {rtb.Text.Contains(chargeXaml)}.");

        // Aperçu Markdown avec HTML brut.
        rtb.Text = chargeScript + "\n\n" + chargeImg + "\n\n" + chargeXaml;
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Controls.RichTextBox? apercu = SecAide.BoiteApercu(rtb);
        ctx.Verifier(apercu != null, "RichTextBox d'aperçu introuvable (PART_PreviewBox).");
        string texteApercu = SecAide.TexteDocument(apercu!.Document);
        ctx.Journal($"Aperçu Markdown : contient « <script> » littéral : {texteApercu.Contains("<script>")}, " +
            $"« onerror » littéral : {texteApercu.Contains("onerror")}, liens créés : {SecAide.LiensDocument(apercu.Document).Count}, navigations : {navigations}.");
        ctx.Verifier(texteApercu.Contains("<script>") && texteApercu.Contains("onerror"),
            "Le HTML brut doit s'afficher comme texte littéral dans l'aperçu, pas être interprété.");
        ctx.Verifier(navigations == 0, "Aucune navigation ne doit partir depuis une charge HTML.");

        // Preuve directe : aucun conteneur d'élément UI dans le
        // document rendu (un Button parsé depuis le texte y
        // vivrait), en plus du comptage d'arbre stabilisé.
        int conteneurs = 0;
        void CompterConteneurs(TextElement element)
        {
            if (element is InlineUIContainer || element is BlockUIContainer) conteneurs++;
            IEnumerable<TextElement> enfants = element switch
            {
                Paragraph par => par.Inlines.Cast<TextElement>(),
                Span span => span.Inlines.Cast<TextElement>(),
                List liste => liste.ListItems.Cast<TextElement>(),
                ListItem item => item.Blocks.Cast<TextElement>(),
                Section section => section.Blocks.Cast<TextElement>(),
                _ => Enumerable.Empty<TextElement>()
            };
            foreach (TextElement enfant in enfants) CompterConteneurs(enfant);
        }
        foreach (Block bloc in apercu!.Document.Blocks) CompterConteneurs(bloc);
        ctx.Verifier(conteneurs == 0,
            $"Conteneurs UI dans l'aperçu : {conteneurs}, attendu 0 (aucun élément créé depuis le texte).");

        var boutonsApres = SecAide.TousEnfants<Controls.Button>(ctx.Zone)
            .Select(IdentiteBouton).ToList();
        ctx.Journal($"Boutons après charges : [{string.Join(" ; ", boutonsApres)}].");
        // Nouveaux boutons légitimes seulement : X de pastille
        // TagBox (Tag = le tag, contenu « × ») ou partie de
        // template PART_* réalisée paresseusement. Un Button
        // parsé depuis le texte vivrait dans un InlineUIContainer
        // du document (prouvé 0 ci-dessus) avec Content « pwn ».
        var restants = new List<string>(boutonsAvant);
        var illegitimes = new List<string>();
        foreach (string id in boutonsApres)
        {
            if (restants.Remove(id)) continue;
            bool legitime = id.StartsWith("TagBox|", StringComparison.Ordinal)
                || id.Contains("|PART_", StringComparison.Ordinal);
            if (!legitime) illegitimes.Add(id);
        }
        ctx.Verifier(illegitimes.Count == 0,
            $"Boutons créés depuis le texte (ni X TagBox ni PART_*) : [{string.Join(" ; ", illegitimes)}].");
        bool pwn = SecAide.TousEnfants<Controls.Button>(ctx.Zone)
            .Any(b => b.Content as string == "pwn");
        ctx.Verifier(!pwn, "Un Button Content=\"pwn\" existe dans l'arbre : le XAML a été parsé !");
    }
}

// ---------------------------------------------------------------------
// SEC-14 — Liens Markdown dangereux
// ---------------------------------------------------------------------
public sealed class Sec14LiensMarkdownDangereux : ScenarioBase
{
    public override string Id => "SEC-14";
    public override string Groupe => "Sécurité";
    public override string Titre => "Liens Markdown : liste blanche http/https/mailto";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Liens javascript:, data:, file:///C:/Windows/win.ini, relatif notes.md, mailto: et URL de " +
        "10 000 caractères dans l'aperçu : depuis la v57, seuls http/https/mailto deviennent des " +
        "Hyperlink (à la création et de nouveau au clic dans OuvrirLien) ; les autres schémas et " +
        "les liens relatifs restent du texte brut, aucune navigation ne part.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var rtb = new RichTextBoxCustom { Width = 380, Height = 160 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();

        string urlGeante = "https://example.com/" + new string('a', 10_000);
        rtb.Text =
            "[sûr](https://example.com/page)\n\n" +
            "[js](javascript:alert)\n\n" +
            "[js2](javascript:alert(1))\n\n" +
            "[data](data:text/html;base64,SGVsbG8=)\n\n" +
            "[fichier](file:///C:/Windows/win.ini)\n\n" +
            "[courriel](mailto:a@b.ca)\n\n" +
            "[notes](notes.md)\n\n" +
            "[geant](" + urlGeante + ")";
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();

        Controls.RichTextBox? apercu = SecAide.BoiteApercu(rtb);
        ctx.Verifier(apercu != null, "RichTextBox d'aperçu introuvable (PART_PreviewBox).");
        List<Hyperlink> liens = SecAide.LiensDocument(apercu!.Document);
        foreach (Hyperlink lien in liens)
        {
            string libelle = new TextRange(lien.ContentStart, lien.ContentEnd).Text;
            ctx.Journal($"Lien « {libelle} » → schéma [{lien.NavigateUri?.Scheme}], longueur URI {lien.NavigateUri?.AbsoluteUri.Length}.");
        }
        ctx.Verifier(liens.Any(l => l.NavigateUri?.Scheme == "https"),
            "Le lien https de contrôle devrait être créé.");
        ctx.Verifier(liens.Any(l => l.NavigateUri?.Scheme == "mailto"),
            "Le lien mailto (autorisé par la liste blanche v57) devrait être créé.");
        ctx.Verifier(!liens.Any(l => (l.NavigateUri?.AbsoluteUri ?? string.Empty).Contains("notes.md")),
            "Le lien relatif notes.md ne doit pas devenir cliquable (texte brut).");
        ctx.Verifier(SecAide.TexteDocument(apercu.Document).Contains("notes.md"),
            "Le lien relatif refusé doit rester visible en texte dans l'aperçu.");

        // Activation simulée du lien javascript: (sûre : le shell n'a pas
        // de handler javascript:, Process.Start échoue et OuvrirLien
        // avale l'exception). On vérifie qu'aucun crash ne remonte.
        Hyperlink? lienJs = liens.FirstOrDefault(l => l.NavigateUri?.Scheme == "javascript");
        if (lienJs != null)
        {
            var args = new RequestNavigateEventArgs(lienJs.NavigateUri!, null)
            {
                RoutedEvent = Hyperlink.RequestNavigateEvent
            };
            lienJs.RaiseEvent(args);
            await ctx.PomperAsync();
            ctx.Journal($"Activation javascript: simulée : Handled={args.Handled}, aucun crash (Process.Start a échoué en silence, avalé par le catch d'OuvrirLien).");
        }
        else ctx.Journal("Aucun Hyperlink javascript: créé (le parseur l'a laissé en texte) — sûr.");

        // file: et data: ne sont PAS activés ici (file: ouvrirait le
        // fichier système). Le verdict repose sur les Hyperlink
        // créés : la liste blanche v57 (http/https/mailto) est
        // appliquée à la création, et OuvrirLien la revérifie au clic.
        var dangereux = liens
            .Where(l => l.NavigateUri != null && l.NavigateUri.Scheme is not ("http" or "https" or "mailto"))
            .Select(l => l.NavigateUri!.Scheme)
            .Distinct()
            .ToList();
        ctx.Verifier(dangereux.Count == 0,
            "Liens cliquables créés hors liste blanche pour les schémas : " + string.Join(", ", dangereux) +
            ". Attendu v57 : ne créer de Hyperlink que pour http/https/mailto, " +
            "et OuvrirLien bloque aussi au clic (défense en profondeur).");
    }
}

// ---------------------------------------------------------------------
// SEC-15 — Collage massif, caractères de contrôle, surrogates isolés
// ---------------------------------------------------------------------
public sealed class Sec15EntreesHostiles : ScenarioBase
{
    public override string Id => "SEC-15";
    public override string Groupe => "Sécurité";
    public override string Titre => "Collage de 1 Mo, caractères de contrôle, surrogates isolés";
    public override string Controle => "TextBoxCustom, RichTextBoxCustom, TagBoxCustom";
    public override string Description =>
        "Collage simulé de 1 Mo dans un TextBox avec InputMask (temps de validation), \\0 et \\x1B, " +
        "surrogates isolés \\uD800/\\uDC00 : aucun crash, texte préservé ou dégradé proprement.";
    // Audit SeuilLentMs 2026-12-06 : collage 1 Mo mesuré
    // 3-6 ms et revalidation 4-18 ms (validation bornée,
    // aucun coût structurel) ; total 675-1 849 ms. Le
    // dominant est donc dans les sections caractères de
    // contrôle / surrogates, nommées par les chronos
    // ci-dessous. Seuil 5 000 conservé (×2,7 le max).
    public override long SeuilLentMs => 5000;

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
        var panneau = new StackPanel();
        var tb = new TextBoxCustom { Width = 340 };
        var rtb = new RichTextBoxCustom { Width = 340, Height = 100 };
        var tags = new TagBoxCustom { Width = 340 };
        foreach (UIElement c in new UIElement[] { tb, rtb, tags }) panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        // Collage simulé de 1 Mo (pose de Text = même chemin TextChanged que Paste).
        tb.InputMask = "[a-z]+";
        string mega = new string('a', 1_000_000);
        long ms = ctx.Chronometrer("Collage 1 Mo avec InputMask [a-z]+", () => tb.Text = mega);
        await ctx.PomperAsync();
        ctx.Journal($"1 Mo : IsValid={tb.IsValid}, longueur relue {tb.Text.Length}, {ms} ms.");
        ctx.Verifier(tb.IsValid && tb.Text.Length == 1_000_000, "Le collage de 1 Mo doit être accepté et valide.");
        long msEchec = ctx.Chronometrer("1 Mo + « ! » final (revalidation)", () => tb.Text = mega + "!");
        ctx.Verifier(!tb.IsValid, "1 Mo + « ! » doit être invalide contre [a-z]+.");
        ctx.Verifier(ms < 5000 && msEchec < 5000,
            $"Validation de 1 Mo anormalement lente : {ms} ms / {msEchec} ms.");

        ChronoAudit("Collages 1 Mo (chronos fins ci-dessus)");
        // Caractères de contrôle.
        tb.InputMask = null;
        string controle = "a\0b\x1B[31mc\x07d";
        tb.Text = controle;
        await ctx.PomperAsync();
        ctx.Journal($"TextBox contrôle : posé {controle.Length} caractères, relu {tb.Text.Length} (contient \\0 : {tb.Text.Contains('\0')}).");
        ctx.Verifier(tb.IsVisible, "Le TextBox doit survivre aux caractères de contrôle.");

        rtb.Text = controle;
        await ctx.PomperAsync();
        ctx.Journal($"RichTextBox contrôle : CharacterCount={rtb.CharacterCount}, WordCount={rtb.WordCount}, Text relu {rtb.Text.Length} caractères.");
        ctx.Verifier(rtb.IsVisible, "Le RichTextBox doit survivre aux caractères de contrôle.");

        ChronoAudit("Caractères de contrôle");
        // Surrogates isolés et inversés.
        string[] surrogates = { "\uD800", "\uDC00", "\uDC00\uD800", "a\uD800b", "😀", "e\u0301" };
        foreach (string s in surrogates)
        {
            tb.Text = s;
            rtb.Text = s;
            await ctx.PomperAsync();
            ctx.Journal($"Surrogate [{string.Join(" ", s.Select(c => $"U+{(int)c:X4}"))}] : TextBox relu {tb.Text.Length} u., RichTextBox CharacterCount={rtb.CharacterCount}.");
            ctx.Verifier(tb.Text == s, "Le TextBox doit préserver la chaîne exacte (même surrogates isolés).");
            ctx.Verifier(rtb.IsVisible, "Le RichTextBox doit survivre aux surrogates isolés.");
        }

        int ajoutes = tags.AddTagsFromText("x\0y");
        await ctx.PomperAsync();
        ctx.Journal($"TagBox « x\\0y » : {ajoutes} tag(s), Tags=[{(tags.Tags == null ? "null" : string.Join(" | ", tags.Tags.Select(t => t.Replace("\0", "\\0"))))}].");
        ctx.Verifier(tags.IsVisible, "Le TagBox doit survivre au caractère nul.");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// SEC-16 — PasswordBox : MaxLength, désynchronisation, PasswordChar
// ---------------------------------------------------------------------
public sealed class Sec16PasswordBoxLimites : ScenarioBase
{
    public override string Id => "SEC-16";
    public override string Groupe => "Sécurité";
    public override string Titre => "PasswordBox/Reveal : MaxLength W14 (précédent WPF), PasswordChar nul";
    public override string Controle => "PasswordBoxCustom, PasswordRevealCustom";
    public override string Description =>
        "MaxLength=-5 (coercé 0 côté librairie, champ interne plafonné à 65 536), Password plus long que MaxLength posé en code : " +
        "précédent WPF (v58, W14) — la valeur code est conservée ET affichée en entier " +
        "(champ interne synchronisé), MaxLength ne contraint que la frappe ; baisse de " +
        "MaxLength resynchronisée ; PasswordChar='\\0', bascule révélation sans perte.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var pwd = new PasswordBoxCustom { Width = 300 };
        var reveal = new PasswordRevealCustom { Width = 300 };
        panneau.Children.Add(pwd);
        panneau.Children.Add(reveal);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        Controls.PasswordBox? interne = SecAide.TrouverEnfant<Controls.PasswordBox>(pwd);
        ctx.Verifier(interne != null, "PasswordBox interne introuvable.");

        // MaxLength négatif (W14 v58) : le natif ne coerce pas —
        // TextBox.MaxLengthProperty (dont PasswordBox hérite par
        // AddOwner) porte ValidateValueCallback >= 0 : -5 lève
        // ArgumentException (source dotnet/wpf, TextBox.cs
        // MaxLengthValidateValue). Notre DP coerce à 0 (illimité)
        // pour ne pas planter par le Binding interne. Le champ
        // interne reçoit Cap(0) = 65 536 (MaxLengthCapConverter,
        // audit 2026-12-05, filet SEC-36) : poser 0 laisserait la
        // frappe/collage dépasser le plafond SecureString et
        // lever dans le champ natif. 65 536 = illimité effectif.
        pwd.MaxLength = -5;
        await ctx.PomperAsync();
        ctx.Journal($"MaxLength=-5 : relu propriété {pwd.MaxLength}, interne {interne!.MaxLength}.");
        ctx.Verifier(pwd.MaxLength == 0 && interne.MaxLength == 65536,
            $"MaxLength=-5 : relu {pwd.MaxLength}/interne {interne.MaxLength}, attendu 0/65536 (coercé 0, interne plafonné SecureString, W14 + SEC-36)");
        ctx.Verifier(pwd.IsVisible, "Le contrôle doit survivre à MaxLength négatif.");

        // Password plus long que MaxLength, posé en code (W14) :
        // précédent WPF — valeur conservée ET affichée en entier.
        pwd.MaxLength = 8;
        pwd.Password = "mot-de-passe-20-car!";
        await ctx.PomperAsync();
        ctx.Journal($"MaxLength=8, Password code 20 car. : propriété {pwd.Password.Length}, interne {interne.Password.Length}.");
        ctx.Verifier(pwd.Password.Length == 20,
            $"W14 : Password code relu {pwd.Password.Length} caractères, attendu 20 conservés (pas de troncature code)");
        ctx.Verifier(pwd.Password.Length == interne.Password.Length && interne.Password == pwd.Password,
            $"Désynchronisation W14 : Password fait {pwd.Password.Length} caractères mais le champ interne en affiche {interne.Password.Length} " +
            "(l'affichage doit montrer la valeur complète, comme le PasswordBox natif).");
        // Baisse de MaxLength sous la longueur actuelle :
        // l'affichage se resynchronise, rien n'est perdu.
        pwd.MaxLength = 4;
        await ctx.PomperAsync();
        ctx.Journal($"MaxLength baissé à 4 : propriété {pwd.Password.Length}, interne {interne.Password.Length}, MaxLength interne {interne.MaxLength}.");
        ctx.Verifier(pwd.Password.Length == 20 && interne.Password.Length == 20,
            $"W14 baisse MaxLength : propriété {pwd.Password.Length}/interne {interne.Password.Length}, attendu 20/20 resynchronisés");
        ctx.Verifier(interne.MaxLength == 4,
            $"W14 : MaxLength interne relu {interne.MaxLength}, attendu 4 (la frappe suivante est contrainte par le natif)");

        // PasswordChar nul et exotique.
        pwd.MaxLength = 0;
        pwd.Password = "secret";
        pwd.PasswordChar = '\0';
        await ctx.PomperAsync();
        ctx.Journal($"PasswordChar='\\0' : interne PasswordChar=U+{(int)interne.PasswordChar:X4}, IsVisible={pwd.IsVisible}.");
        ctx.Verifier(pwd.IsVisible, "Le contrôle doit survivre à PasswordChar='\\0'.");
        pwd.PasswordChar = '●';

        // Contrat v59 (lot 3) : Password est une CLR non
        // bindable stockée en SecureString ; la lecture en code
        // reste possible (comme le natif) mais la valeur n'est
        // jamais journalisée — longueur et copie seulement.
        using (System.Security.SecureString copie = pwd.SecurePassword)
        {
            ctx.Journal($"Constat v59 : SecurePassword {copie.Length} car., PasswordProperty absente={typeof(PasswordBoxCustom).GetField("PasswordProperty") == null} (non bindable, comme le natif).");
            ctx.Verifier(copie.Length == pwd.Password.Length,
                "SecurePassword doit porter la même longueur que Password.");
        }

        // PasswordReveal W14 : MaxLength=4, Password 8 posé en
        // code — DP et champs internes à 8, bascule œil sans perte.
        reveal.MaxLength = 4;
        reveal.Password = "12345678";
        await ctx.PomperAsync();
        Controls.PasswordBox? revealInterne = SecAide.TrouverEnfant<Controls.PasswordBox>(reveal);
        ctx.Journal($"Reveal W14 : DP {reveal.Password.Length} car., interne {revealInterne?.Password.Length}, MaxLength relu {reveal.MaxLength}.");
        ctx.Verifier(reveal.Password.Length == 8 && revealInterne != null && revealInterne.Password.Length == 8,
            $"Reveal W14 : DP {reveal.Password.Length}/interne {revealInterne?.Password.Length}, attendu 8/8 synchronisés");
        reveal.MaxLength = -2;
        await ctx.PomperAsync();
        ctx.Verifier(reveal.MaxLength == 0, $"Reveal MaxLength=-2 : relu {reveal.MaxLength}, attendu 0 coercé");
        ctx.Verifier(revealInterne != null && revealInterne.MaxLength == 65536,
            $"Reveal MaxLength=-2 : interne {revealInterne?.MaxLength}, attendu 65536 plafonné (Cap(0), comme PasswordBox)");
        reveal.MaxLength = 0;

        // Bascule révélation : le texte clair apparaît puis disparaît.
        reveal.Password = "Visible123!";
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        Controls.TextBox? boiteClaire = SecAide.TrouverEnfant<Controls.TextBox>(reveal);
        ctx.Journal($"Révélé : TextBox interne trouvé={boiteClaire != null}, {boiteClaire?.Text.Length} car. (valeur jamais journalisée), Strength={reveal.Strength}.");
        reveal.IsPasswordRevealed = false;
        await ctx.PomperAsync();
        ctx.Journal($"Remasqué : {reveal.Password.Length} car., clair interne {boiteClaire?.Text.Length} car. (0 attendu, v59), IsPasswordRevealed={reveal.IsPasswordRevealed}.");
        ctx.Verifier(reveal.Password == "Visible123!", "La bascule révélation ne doit pas altérer le mot de passe.");
        ctx.Verifier(boiteClaire != null && boiteClaire.Text.Length == 0,
            "Au masquage, le TextBox interne ne doit plus retenir le texte clair (v59, lot 3).");
        ctx.Verifier(reveal.Strength >= PasswordStrength.Good,
            $"Mot de passe de 11 car. / 4 types : force au moins Good attendue, obtenu {reveal.Strength}.");

        // Arrière-plan (TPL-10, 2026-12-06) : Clear() hors
        // thread UI — avant, VerifyAccess levait
        // InvalidOperationException. Le renvoi synchrone
        // doit vider les champs (relus après pompage) et
        // lever PasswordChanged avant le retour.
        int changementsArrierePlan = 0;
        RoutedEventHandler compteurArrierePlan = (_, _) => changementsArrierePlan++;
        pwd.PasswordChanged += compteurArrierePlan;
        try
        {
            await Task.Run(() => pwd.Clear());
            await ctx.PomperAsync();
            ctx.Verifier(pwd.Password.Length == 0 && interne.Password.Length == 0,
                $"Clear arrière-plan PasswordBox : propriété {pwd.Password.Length} car., interne {interne.Password.Length} car., attendu 0/0");
            ctx.Verifier(changementsArrierePlan >= 1, "Clear arrière-plan PasswordBox : PasswordChanged non levé");
        }
        finally { pwd.PasswordChanged -= compteurArrierePlan; }
        await Task.Run(() => reveal.Clear());
        await ctx.PomperAsync();
        ctx.Verifier(reveal.Password.Length == 0,
            $"Clear arrière-plan PasswordReveal : {reveal.Password.Length} car., attendu 0");
        ctx.Journal("PasswordBox/Reveal : Clear() arrière-plan sans crash, champs vidés et événement prouvés");
    }
}

// ---------------------------------------------------------------------
// SEC-17 — DataHelper : échappement aller-retour et rétrocompatibilité
// ---------------------------------------------------------------------
public sealed class Sec17DataHelperEchappement : ScenarioBase
{
    public override string Id => "SEC-17";
    public override string Groupe => "Sécurité";
    public override string Titre => "DataHelper : écriture JSON v59 et lecture des anciennes chaînes échappées";
    public override string Controle => "DataHelper";
    public override string Description =>
        "Aller-retours SetDataValue/GetDataValue avec séparateurs, retours de ligne, tabulations, " +
        "espaces de bord et clés hostiles (« a;b », « = ») : l'écriture JSON v59 (lot 4) doit tout " +
        "faire survivre sans clé parasite ni injection, valeurs exactes (espaces de bord compris). " +
        "La forme sérialisée est du JSON versionné (CustomObjectWPF.Data;v1), plus les échappements " +
        "v57. Lecture : les anciennes chaînes (SetData) restent relues par ParseDataLegacy, échappements " +
        "\\; \\= \\s \\n reconnus décodés, « \\ » non reconnu littéral.";

    public override Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var bouton = new ButtonCustom { Content = "Cible" };
        ctx.Zone.Children.Add(bouton);

        (string Cle, string Valeur)[] cas =
        {
            ("k", "a;b"), ("k", "a=b"), ("k", "x;admin=oui"),
            ("k", "C:\\path"), ("k", "ligne1\nligne2"), ("k", "\ttab"),
            ("k", " v "), ("k", "  "), ("k", "a\\;b"),
            ("a;b", "1"), ("a=b", "2"), ("=", "3"), (";", "4"),
            ("genre", "Drame; comédie"),
        };
        foreach ((string cle, string valeur) in cas)
        {
            DataHelper.ClearDataValues(bouton);
            DataHelper.SetDataValue(bouton, cle, valeur);
            string? relu = DataHelper.GetDataValue(bouton, cle);
            int compte = DataHelper.GetAllData(bouton).Count;
            ctx.Journal($"clé=[{cle}] valeur=[{valeur}] → relu=[{relu}], paires={compte}, Data=[{DataHelper.GetData(bouton)}]");
            Exiger(relu == valeur,
                $"Aller-retour clé=[{cle}] valeur=[{valeur}] : relu=[{relu}], Data=[{DataHelper.GetData(bouton)}]");
            Exiger(compte == 1,
                $"Clé=[{cle}] valeur=[{valeur}] : {compte} paires relues, attendu 1 (aucune clé parasite)");
        }

        // Injection : la valeur ne crée pas de clé admin.
        DataHelper.ClearDataValues(bouton);
        DataHelper.SetDataValue(bouton, "k", "x;admin=oui");
        Exiger(DataHelper.GetDataValue(bouton, "admin") == null,
            $"Injection : clé admin présente après SetDataValue(k, « x;admin=oui »), Data=[{DataHelper.GetData(bouton)}]");

        // Forme sérialisée (v59, lot 4) : JSON versionné, valeurs
        // exactes — « ; » et « = » vivent tels quels dans la
        // chaîne JSON, les espaces de bord aussi (plus de \\; \\=
        // \\s à l'écriture ; ils ne sont plus que lus, ci-dessous).
        DataHelper.ClearDataValues(bouton);
        DataHelper.SetDataValue(bouton, "k", "a;b=c");
        string? brut = DataHelper.GetData(bouton);
        Exiger(brut != null && brut.Contains("\"format\":\"CustomObjectWPF.Data;v1\"") && brut.Contains("\"k\":\"a;b=c\""),
            $"Sérialisation de « a;b=c » : JSON v1 avec valeur exacte attendus, Data=[{brut}]");
        Exiger(DataHelper.GetDataValue(bouton, "k") == "a;b=c",
            $"Aller-retour JSON « a;b=c » : relu=[{DataHelper.GetDataValue(bouton, "k")}], attendu exact");
        DataHelper.ClearDataValues(bouton);
        DataHelper.SetDataValue(bouton, "k", " v ");
        brut = DataHelper.GetData(bouton);
        Exiger(brut != null && brut.Contains("\"k\":\" v \""),
            $"Sérialisation de «  v  » : espaces de bord exacts dans le JSON attendus, Data=[{brut}]");
        Exiger(DataHelper.GetDataValue(bouton, "k") == " v ",
            $"Aller-retour JSON «  v  » : relu=[{DataHelper.GetDataValue(bouton, "k")}], attendu espaces de bord conservés");

        // Rétrocompatibilité : anciennes chaînes brutes relues pareil.
        (string Brut, string Cle, string Attendu)[] anciens =
        {
            ("k=a\\path", "k", "a\\path"),
            ("a=1;b=2", "a", "1"),
            ("a=1;b=2", "b", "2"),
            ("k==v", "k", "=v"),
            ("k = v", "k", "v"),
            ("k=a b", "k", "a b"),
            ("k=\\u00ZZ", "k", "\\u00ZZ"),
            // Échappements v57 lus par ParseDataLegacy (écriture
            // JSON seulement depuis le lot 4, lecture inchangée).
            ("k=a\\;b\\=c", "k", "a;b=c"),
            ("k=\\sv\\s", "k", " v "),
            ("a\\;b=1", "a;b", "1"),
            ("k=a\\\\b", "k", "a\\b"),
        };
        foreach ((string brutAncien, string cle, string attendu) in anciens)
        {
            DataHelper.SetData(bouton, brutAncien);
            string? relu = DataHelper.GetDataValue(bouton, cle);
            ctx.Journal($"Ancienne chaîne « {brutAncien} » → [{cle}]=[{relu}]");
            Exiger(relu == attendu,
                $"Rétrocompatibilité « {brutAncien} » : [{cle}] relu=[{relu}], attendu=[{attendu}]");
        }

        // Séquence reconnue dans une ancienne chaîne : décodée
        // (prix documenté de l'échappement).
        DataHelper.SetData(bouton, "k=a\\nb");
        Exiger(DataHelper.GetDataValue(bouton, "k") == "a\nb",
            $"« k=a\\nb » : \\n reconnu doit décoder en vrai retour, relu=[{DataHelper.GetDataValue(bouton, "k")}]");

        // FindByData retrouve la valeur échappée.
        DataHelper.ClearDataValues(bouton);
        DataHelper.SetDataValue(bouton, "genre", "Drame; comédie");
        var trouves = DataHelper.FindByData(ctx.Zone, "genre", "Drame; comédie");
        Exiger(trouves.Count == 1 && ReferenceEquals(trouves[0], bouton),
            $"FindByData(genre, « Drame; comédie ») : {trouves.Count} élément(s), attendu le bouton");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        return Task.CompletedTask;
    }
}

// ---------------------------------------------------------------------
// SEC-35 — NonBacktracking et repli (D15) : backreference, ReDoS
// ---------------------------------------------------------------------
public sealed class Sec35NonBacktrackingEtRepli : ScenarioBase
{
    public override string Id => "SEC-35";
    public override string Groupe => "Sécurité";
    public override string Titre => "Regex NonBacktracking (D15) : repli backreference/lookahead, ReDoS borné";
    public override string Controle => "TextBoxCustom, PasswordBoxCustom, PasswordRevealCustom";
    public override string Description =>
        "Décision D15 (audit 2e ronde) : les 3 validations regex essaient RegexOptions.NonBacktracking " +
        "(temps linéaire, .NET 7+) avec le même ancrage \\A...\\z ; NonBacktracking actif = pas de " +
        "timeout (la garantie linéaire remplace le timeout : mesuré, 100 000 caractères à froid " +
        "dépasse 100 ms et rendrait invalides des textes légitimes) ; motif incompatible " +
        "(backreference, lookahead : NotSupportedException à la construction) ou runtime net6 " +
        "(membre résolu par Enum.TryParse, absent) -> repli moteur classique borné par le timeout de 100 ms. " +
        "(a) Motifs à backreference et à lookahead : validation correcte sur les 3 contrôles (le repli " +
        "fonctionne, IsRegexValid reste vrai). (b) Motif ReDoS classique (a+)+$ contre 40 « a » + « ! » : " +
        "chaque évaluation termine sous 1000 ms (NonBacktracking linéaire sur net8/10, timeout 100 ms " +
        "sur net6) avec verdict invalide. Le scénario passe sur les 3 cibles.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        ctx.Journal($"Runtime : {Environment.Version} (NonBacktracking présent dès .NET 7 ; net6 = repli timeout)");
        var tb = new TextBoxCustom { Width = 320 };
        var pwd = new PasswordBoxCustom { Width = 320 };
        var reveal = new PasswordRevealCustom { Width = 320 };
        var panneau = new StackPanel();
        panneau.Children.Add(tb);
        panneau.Children.Add(pwd);
        panneau.Children.Add(reveal);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        // (a) Backreference : incompatible NonBacktracking, le
        // repli classique doit valider correctement.
        tb.InputMask = "(a)\\1";
        tb.Text = "aa";
        await ctx.PomperAsync();
        ctx.Verifier(tb.IsValid, "TextBox backreference (a)\\1 : « aa » devrait être valide (repli fonctionnel)");
        tb.Text = "ab";
        await ctx.PomperAsync();
        ctx.Verifier(!tb.IsValid, "TextBox backreference (a)\\1 : « ab » devrait être invalide");
        tb.Text = "aaa";
        await ctx.PomperAsync();
        ctx.Verifier(!tb.IsValid, "TextBox backreference (a)\\1 : « aaa » devrait être invalide (ancrage complet)");

        pwd.CustomRegex = "(a)\\1";
        pwd.Password = "aa";
        ctx.Verifier(pwd.IsValid && pwd.IsRegexValid,
            $"PasswordBox backreference : « aa » IsValid={pwd.IsValid}, IsRegexValid={pwd.IsRegexValid}, attendu True/True (repli, regex bien formé)");
        pwd.Password = "ab";
        ctx.Verifier(!pwd.IsValid && pwd.IsRegexValid,
            $"PasswordBox backreference : « ab » IsValid={pwd.IsValid}, IsRegexValid={pwd.IsRegexValid}, attendu False/True");

        reveal.CustomRegex = "(a)\\1";
        reveal.Password = "aa";
        ctx.Verifier(reveal.IsValid && reveal.IsRegexValid,
            $"PasswordReveal backreference : « aa » IsValid={reveal.IsValid}, IsRegexValid={reveal.IsRegexValid}, attendu True/True");

        // (a2) Lookahead (motif mot de passe typique) : même repli.
        pwd.CustomRegex = "(?=.*[0-9])[a-z0-9]+";
        pwd.Password = "abc1";
        ctx.Verifier(pwd.IsValid && pwd.IsRegexValid,
            $"PasswordBox lookahead : « abc1 » IsValid={pwd.IsValid}, IsRegexValid={pwd.IsRegexValid}, attendu True/True");
        pwd.Password = "abc";
        ctx.Verifier(!pwd.IsValid && pwd.IsRegexValid,
            $"PasswordBox lookahead : « abc » IsValid={pwd.IsValid}, IsRegexValid={pwd.IsRegexValid}, attendu False/True");

        // Motif compatible NonBacktracking : validation normale.
        tb.InputMask = "[0-9]+";
        tb.Text = "123";
        await ctx.PomperAsync();
        ctx.Verifier(tb.IsValid, "TextBox [0-9]+ : « 123 » devrait être valide");
        tb.Text = "12a";
        await ctx.PomperAsync();
        ctx.Verifier(!tb.IsValid, "TextBox [0-9]+ : « 12a » devrait être invalide");

        // (b) ReDoS classique : doit terminer vite sur les 3
        // contrôles, verdict invalide.
        string hostile = new string('a', 40) + "!";
        tb.InputMask = "(a+)+$";
        long msTb = ctx.Chronometrer("TextBox (a+)+$ vs 40 a + ! (D15)", () => tb.Text = hostile);
        ctx.Verifier(!tb.IsValid, "TextBox ReDoS : l'entrée hostile ne doit pas matcher");

        pwd.CustomRegex = "(a+)+$";
        long msPwd = ctx.Chronometrer("PasswordBox (a+)+$ vs 40 a + ! (D15)", () => pwd.Password = hostile);
        ctx.Verifier(!pwd.IsValid && pwd.IsRegexValid,
            $"PasswordBox ReDoS : IsValid={pwd.IsValid}, IsRegexValid={pwd.IsRegexValid}, attendu False/True");

        reveal.CustomRegex = "(a+)+$";
        long msReveal = ctx.Chronometrer("PasswordReveal (a+)+$ vs 40 a + ! (D15)", () => reveal.Password = hostile);
        ctx.Verifier(!reveal.IsValid && reveal.IsRegexValid,
            $"PasswordReveal ReDoS : IsValid={reveal.IsValid}, IsRegexValid={reveal.IsRegexValid}, attendu False/True");

        long pire = Math.Max(msTb, Math.Max(msPwd, msReveal));
        ctx.Journal($"ReDoS D15 : TextBox {msTb} ms, PasswordBox {msPwd} ms, PasswordReveal {msReveal} ms");
        ctx.Verifier(pire <= 1000,
            $"Gel regex D15 : pire évaluation {pire} ms (> 1000 ms) — attendu NonBacktracking linéaire (net8/10) ou timeout 100 ms (net6), sans gel.");
    }
}


// ---------------------------------------------------------------------
// SEC-37 — DataHelper hostile poussé à bout (demande Samuel, 2026-12-05)
// ---------------------------------------------------------------------
public sealed class Sec37DataHelperHostile : ScenarioBase
{
    public override string Id => "SEC-37";
    public override string Groupe => "Sécurité";
    public override string Titre => "DataHelper hostile poussé à bout : masse, JSON forgé, unicode, injection, usage réel, perf";
    public override string Controle => "DataHelper (31 types)";
    public override string Description =>
        "Pousse DataHelper au-delà de SEC-04/05/06/17 : (a) masse aux bornes exactes (chaîne de 1 000 000 " +
        "caractères relue, 1 000 001 rejetée avec TraceWarning, valeur JSON de 999 900 exacte, valeur de " +
        "1 000 000 écrite mais relue vide — nuance documentée —, clé de 10 000 caractères, 100 000 paires " +
        "sous la borne) ; (b) JSON hostile (profondeur 10 000, tronqué, virgule traînante, commentaire, " +
        "valeurs nombre/null/tableau/objet rejetées en bloc sans résultat partiel, clés dupliquées exactes/" +
        "échappées rejetées, doublons de casse/rognage dernier-gagne, clés vides ignorées, format forgé " +
        "v2/casse/espaces/non-chaîne (nombre, null, booléen, tableau, objet) ou manquant rejetés " +
        "proprement — objet JSON Data détectable routé, acceptation compacte SEC-37, jamais de relecture legacy —, " +
        "BOM/préfixe rejetés, legacy mélangé au JSON sans injection) ; (c) unicode (RTL arabe/hébreu, emoji " +
        "ZWJ, graphèmes combinants, C0/C1 et NUL exacts, surrogates orphelins normalisés U+FFFD à l'écriture " +
        "JSON mais gardés en legacy) ; (d) injection par SetDataValue (valeurs et clés contenant ; = \\; \\=, " +
        "guillemets, accolades, JSON forgé complet, </script>, retours de ligne : aucune paire fantôme) ; " +
        "(e) usage réel (Data sur les 31 types + FindByData, Binding TwoWay en churn ×1 000, poses Dispatcher " +
        "entrelacées sans lecture déchirée, ClearData, contrôle détaché/réattaché, FindByData valeur null = " +
        "aucun match) ; (f) perf (SetData/GetAllData 100 000 paires, GetDataValue ×10 000 sur grosse Data — " +
        "cache de parse SEC-37 : le re-parse par Get rendait le total quadratique —, boucle SetDataValue " +
        "×2 000 chronométrée, FindByData sur 31 contrôles à grosse Data). Seuil Lent 20 s : masse + layout " +
        "31 contrôles + churn ; les mesures exactes sont journalisées.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : totaux mesurés 322-2 023 ms (2 runs
    // seulement). Coût dominant à nommer au prochain run :
    // chronos par phase (masse, JSON hostile, unicode,
    // injection, usage réel, performance) ajoutés
    // ci-dessous. Seuil 20 000 sans mesure à l'appui
    // (×9,9 le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 20000;

    private sealed class EcouteurTrace : TraceListener
    {
        public List<string> Messages { get; } = new();
        public override void Write(string? message) { if (message != null) Messages.Add(message); }
        public override void WriteLine(string? message) { if (message != null) Messages.Add(message); }
        public bool Contient(string fragment) => Messages.Any(m => m.Contains(fragment, StringComparison.Ordinal));
    }

    private sealed class VmData : INotifyPropertyChanged
    {
        private string? _dataTexte;
        public string? DataTexte
        {
            get => _dataTexte;
            set
            {
                if (_dataTexte != value)
                {
                    _dataTexte = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataTexte)));
                }
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private const string Marqueur = "{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{";
    private const string FinJson = "}}";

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
        var ecouteur = new EcouteurTrace();
        Trace.Listeners.Add(ecouteur);
        try
        {
            var bouton = new ButtonCustom { Content = "Cible SEC-37" };
            ctx.Zone.Children.Add(bouton);
            await ctx.PomperAsync();

            // ---------- (a) Masse aux bornes ----------
            ctx.Progression("SEC-37 : masse aux bornes");
            string exacte = "k=" + new string('x', 999_998);
            ctx.VerifierEgal(1_000_000, exacte.Length, "Chaîne legacy exactement à la borne");
            DataHelper.SetData(bouton, exacte);
            string? reluExact = DataHelper.GetDataValue(bouton, "k");
            ctx.Verifier(reluExact != null && reluExact.Length == 999_998 && reluExact.All(c => c == 'x'),
                $"Borne exacte 1 000 000 : valeur relue longueur {reluExact?.Length}, attendu 999 998 caractères « x »");

            ecouteur.Messages.Clear();
            DataHelper.SetData(bouton, "k=" + new string('x', 999_999));
            ctx.VerifierEgal(0, DataHelper.GetAllData(bouton).Count, "Borne + 1 : relecture vide (échec propre)");
            ctx.Verifier(ecouteur.Contient("rejetée"), "Borne + 1 : TraceWarning de rejet attendu au journal Trace");
            // Rejet mémoïsé (résiduels 2026-12-06) : relire la
            // même instance trop longue ne ré-émet pas le
            // warning (avant : un par Get, spam sur Data
            // hostile relu en boucle) et rend toujours vide.
            int rejetsApresPremiereLecture = ecouteur.Messages.Count(m => m.Contains("rejetée", StringComparison.Ordinal));
            ctx.VerifierEgal(null, DataHelper.GetDataValue(bouton, "k"), "Borne + 1 relue : GetDataValue toujours null");
            ctx.VerifierEgal(0, DataHelper.GetAllData(bouton).Count, "Borne + 1 relue : toujours vide");
            ctx.VerifierEgal(rejetsApresPremiereLecture,
                ecouteur.Messages.Count(m => m.Contains("rejetée", StringComparison.Ordinal)),
                "Borne + 1 relue : TraceWarning ré-émis sur la même instance (rejet non mémoïsé)");

            string valeur999900 = new string('y', 999_900);
            DataHelper.SetDataValue(bouton, "k", valeur999900);
            string? reluJson = DataHelper.GetDataValue(bouton, "k");
            ctx.Verifier(reluJson != null && reluJson.Length == 999_900 && reluJson.All(c => c == 'y'),
                $"Valeur JSON 999 900 (total sous la borne) : relu longueur {reluJson?.Length}, attendu 999 900 exacts");

            ecouteur.Messages.Clear();
            DataHelper.SetDataValue(bouton, "k", new string('z', 1_000_000));
            string? brut = DataHelper.GetData(bouton);
            ctx.Journal($"Valeur 1 000 000 : Data brut {brut?.Length} caractères, relu {DataHelper.GetAllData(bouton).Count} paire(s)");
            ctx.Verifier(brut != null && brut.Length > 1_000_000, "Valeur 1 000 000 : la chaîne doit être écrite (au-delà de la borne)");
            ctx.VerifierEgal(0, DataHelper.GetAllData(bouton).Count, "Valeur 1 000 000 : relue vide (nuance documentée)");
            ctx.Verifier(ecouteur.Contient("au-delà de la borne"), "Valeur 1 000 000 : TraceWarning d'écriture au-delà de la borne attendu");

            ecouteur.Messages.Clear();
            DataHelper.SetDataValue(bouton, "neuve", "1");
            ctx.Verifier(ecouteur.Contient("seront écrasées"), "SetDataValue sur Data illisible : TraceWarning d'écrasement attendu");
            ctx.VerifierEgal("1", DataHelper.GetDataValue(bouton, "neuve"), "SetDataValue sur Data illisible : nouvelle paire posée");
            ctx.VerifierEgal(1, DataHelper.GetAllData(bouton).Count, "SetDataValue sur Data illisible : anciennes paires écrasées (documenté)");

            string cleLongue = new string('c', 10_000);
            DataHelper.SetDataValue(bouton, cleLongue, "longue");
            ctx.VerifierEgal("longue", DataHelper.GetDataValue(bouton, cleLongue), "Clé JSON de 10 000 caractères");
            DataHelper.SetData(bouton, cleLongue + "=legacy");
            ctx.VerifierEgal("legacy", DataHelper.GetDataValue(bouton, cleLongue), "Clé legacy de 10 000 caractères");

            var sb100k = new StringBuilder();
            for (int i = 0; i < 100_000; i++)
            {
                if (i > 0) sb100k.Append(';');
                sb100k.Append('k').Append(i).Append('=');
            }
            string legacy100k = sb100k.ToString();
            ctx.Journal($"100 000 paires legacy (valeurs vides) : {legacy100k.Length} caractères");
            ctx.Verifier(legacy100k.Length < 1_000_000, "100 000 paires legacy doivent tenir sous la borne");
            long msSet100k = ctx.Chronometrer("SetData 100 000 paires", () => DataHelper.SetData(bouton, legacy100k));
            IReadOnlyDictionary<string, string> tout100k = null!;
            long msGet100k = ctx.Chronometrer("GetAllData 100 000 paires", () => tout100k = DataHelper.GetAllData(bouton));
            ctx.VerifierEgal(100_000, tout100k.Count, "100 000 paires relues");
            ctx.VerifierEgal("", DataHelper.GetDataValue(bouton, "k99999"), "100 000 paires : dernière clé");
            ctx.Verifier(msSet100k < 5000, $"SetData 100 000 paires : {msSet100k} ms (> 5000) — parse quadratique suspect");
            ctx.Verifier(msGet100k < 5000, $"GetAllData 100 000 paires : {msGet100k} ms (> 5000)");

            // ---------- (b) JSON hostile ----------
            ChronoAudit("(a) Masse aux bornes");
            ctx.Progression("SEC-37 : JSON hostile");
            void Rejete(string json, string cas)
            {
                DataHelper.SetData(bouton, json);
                ctx.VerifierEgal(0, DataHelper.GetAllData(bouton).Count, $"JSON hostile rejeté en bloc : {cas}");
            }

            string Profondeur(int n) => Marqueur + "\"a\":" + new string('[', n) + new string(']', n) + FinJson;
            ecouteur.Messages.Clear();
            Rejete(Profondeur(10_000), "profondeur 10 000");
            Rejete(Profondeur(7), "profondeur 7 (MaxDepth 8 dépassé)");
            Rejete(Profondeur(6), "profondeur 6 (valeur tableau non chaîne)");
            Rejete(Profondeur(1), "valeur tableau");
            ctx.Journal($"Profondeurs : avertissements Trace = {ecouteur.Messages.Count}");

            Rejete(Marqueur + "\"a\":\"b\"", "tronqué (accolades non fermées)");
            Rejete(Marqueur + "\"a\":\"b\",}}", "virgule traînante");
            Rejete(Marqueur + "\"a\":\"b}}", "guillemet non fermé");
            Rejete("{\"format\":\"CustomObjectWPF.Data;v1\"/*x*/,\"data\":{\"a\":\"b\"}}", "commentaire");
            Rejete(Marqueur + "\"ok\":\"1\",\"n\":42}}", "valeur nombre (rejet en bloc, pas de partiel)");
            Rejete(Marqueur + "\"n\":null}}", "valeur null");
            Rejete(Marqueur + "\"n\":true}}", "valeur booléen");
            Rejete(Marqueur + "\"n\":1e999}}", "valeur nombre 1e999");
            Rejete(Marqueur + "\"n\":{\"x\":\"y\"}}}", "valeur objet");
            Rejete(Marqueur + "\"a\":\"1\",\"a\":\"2\"}}", "clé exacte en double");
            Rejete(Marqueur + "\"a\":\"1\",\"\\u0061\":\"2\"}}", "clé dupliquée par échappement \\u0061");
            Rejete(Marqueur + "\"a\":\"\\uD800\"}}", "surrogate orphelin échappé");
            Rejete("{\"format\":\"CustomObjectWPF.Data;v2\",\"data\":{\"a\":\"b\"}}", "version v2 forgée");
            Rejete("{\"format\":\"CustomObjectWPF.Data;v1 \",\"data\":{\"a\":\"b\"}}", "version avec espace final");
            Rejete("{\"format\":1,\"data\":{\"a\":\"b\"}}", "format non chaîne");
            // Clés échappées (re-vérification 2026-12-06) : la
            // détection littérale laissait \u0066ormat au
            // parseur legacy (paires poubelle) au lieu du
            // rejet en bloc — la détection décode les clés.
            Rejete("{\"\\u0066ormat\":\"CustomObjectWPF.Data;v1\",\"data\":{\"groupe\":\"menu\"}}", "clé format échappée \\u0066");
            Rejete("{\"\\u0064ata\":{\"a\":\"b\"},\"format\":\"CustomObjectWPF.Data;v1\"}", "clé data échappée en tête");
            Rejete("{\"\\u0066ormat\":1,\"data\":{\"a\":\"b\"}}", "format échappé non chaîne");
            Rejete("{\"autre\":1,\"\\u0064ata\":{\"a\":\"b\"}}", "data échappée en 2e clé, format manquant");
            // Non-collision legacy : un nom legacy en forme
            // d'objet JSON reste legacy (« = » avant « ; »).
            DataHelper.SetData(bouton, "{\"format\":x=v");
            ctx.VerifierEgal("v", DataHelper.GetDataValue(bouton, "{\"format\":x"),
                "Legacy en forme JSON : relecture legacy conservée (garde = avant ;)");
            Rejete("{\"format\":null,\"data\":{\"a\":\"b\"}}", "format null");
            Rejete("{\"format\":true,\"data\":{\"a\":\"b\"}}", "format booléen");
            Rejete("{\"format\":[1],\"data\":{\"a\":\"b\"}}", "format tableau");
            Rejete("{\"format\":{\"v\":1},\"data\":{\"a\":\"b\"}}", "format objet imbriqué");
            Rejete("{\"format\":-1.5e3,\"data\":{\"a\":\"b\"}}", "format nombre décimal");
            Rejete("{\"format\":\"autre\",\"data\":{\"a\":\"b\"}}", "format chaîne inconnue");
            Rejete("{ \"format\" : null , \"data\" : {\"a\":\"b\"} }", "format null espacé");
            Rejete("{\"data\":{\"a\":\"b\"}}", "format manquant (objet Data détecté, rejeté)");
            Rejete("{\"format\":\"CustomObjectWPF.Data;v1\"}", "data manquant");
            Rejete("{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"},\"extra\":1}", "propriété racine en trop");
            Rejete("{\"format\":\"CustomObjectWPF.Data;v1\",\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}", "format en double");
            Rejete("{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":[\"a\"]}", "data tableau");
            Rejete("{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":\"a=b\"}", "data chaîne");
            Rejete("{\"format\": \"CustomObjectWPF.Data;v1\", \"data\": {\"a\": \"b\"}}", "espaces dans le marqueur (rejet propre SEC-37)");
            Rejete("{\"FORMAT\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}", "casse FORMAT");
            Rejete("{\"format\":\"customobjectwpf.data;v1\",\"data\":{\"a\":\"b\"}}", "casse de la version");
            Rejete(" " + Marqueur + "\"a\":\"b\"}}", "espace avant le marqueur");
            Rejete("\uFEFF" + Marqueur + "\"a\":\"b\"}}", "BOM avant le marqueur");

            DataHelper.SetData(bouton, Marqueur + "\"a\":\"1\",\" a \":\"2\"}}");
            ctx.VerifierEgal("2", DataHelper.GetDataValue(bouton, "a"), "Doublon de rognage : dernier gagne");
            ctx.VerifierEgal(1, DataHelper.GetAllData(bouton).Count, "Doublon de rognage : une seule paire");
            DataHelper.SetData(bouton, Marqueur + "\"A\":\"1\",\"a\":\"2\"}}");
            ctx.VerifierEgal("2", DataHelper.GetDataValue(bouton, "a"), "Doublon de casse : dernier gagne");
            DataHelper.SetData(bouton, Marqueur + "\"\":\"x\",\"   \":\"y\",\"b\":\"2\"}}");
            ctx.VerifierEgal(1, DataHelper.GetAllData(bouton).Count, "Clés vides ignorées, b survit");
            ctx.VerifierEgal("2", DataHelper.GetDataValue(bouton, "b"), "Clés vides ignorées : b relue");
            DataHelper.SetData(bouton, Marqueur + "\"emoji\":\"\\uD83D\\uDE00\"}}");
            ctx.VerifierEgal("😀", DataHelper.GetDataValue(bouton, "emoji"), "Emoji échappé en paire de surrogates");
            DataHelper.SetData(bouton, Marqueur + "\"a\\u0001b\":\"ctrl\"}}");
            ctx.VerifierEgal("ctrl", DataHelper.GetDataValue(bouton, "a\u0001b"), "Clé JSON avec \\u0001");

            DataHelper.SetData(bouton, "a=1;" + Marqueur + "\"x\":\"y\"}}");
            ctx.VerifierEgal("1", DataHelper.GetDataValue(bouton, "a"), "Legacy mélangé au JSON : a relue");
            ctx.Verifier(DataHelper.GetDataValue(bouton, "x") == null, "Legacy mélangé au JSON : x du JSON forgé ne doit pas être injectée");

            DataHelper.SetDataValue(bouton, "k", "v");
            string forge = DataHelper.GetData(bouton)!.Replace(";v1\"", ";v2\"");
            DataHelper.SetData(bouton, forge);
            ctx.VerifierEgal(0, DataHelper.GetAllData(bouton).Count, "JSON maison falsifié v1→v2 : rejeté");

            // ---------- (c) Unicode ----------
            ChronoAudit("(b) JSON hostile");
            ctx.Progression("SEC-37 : unicode");
            void AllerRetour(string cle, string valeur, string cas)
            {
                DataHelper.ClearDataValues(bouton);
                DataHelper.SetDataValue(bouton, cle, valeur);
                ctx.VerifierEgal(valeur, DataHelper.GetDataValue(bouton, cle), $"Unicode aller-retour exact : {cas}");
                ctx.VerifierEgal(1, DataHelper.GetAllData(bouton).Count, $"Unicode sans paire fantôme : {cas}");
            }

            AllerRetour("مفتاح", "قيمة", "arabe RTL");
            AllerRetour("מפתח", "ערך", "hébreu RTL");
            AllerRetour("mixte", "abc אבג 123 مرحبا", "bidi mixte");
            AllerRetour("famille", "👨‍👩‍👧‍👦", "emoji ZWJ famille");
            AllerRetour("🏳️‍🌈", "drapeau", "clé emoji ZWJ");
            AllerRetour("main", "👋🏽", "emoji ton de peau");
            AllerRetour("touche", "1️⃣", "keycap");
            AllerRetour("e\u0301", string.Concat(Enumerable.Repeat("e\u0301", 500)), "graphèmes combinants ×500");
            AllerRetour("ctrl", "a\u0000b\u0001c\u001Fd\u0085e", "C0/C1 et NUL dans la valeur");
            AllerRetour("k\u0001x", "v", "C0 dans la clé");
            AllerRetour("\u0301\u0302", "combining seul", "clé de marques combinantes seules");
            AllerRetour("graphème", string.Concat(Enumerable.Repeat("👨‍👩‍👧‍👦", 200)), "long graphème ZWJ ×200");
            AllerRetour("nbsp", "\u00A0bord\u00A0", "NBSP aux bords de la valeur (JSON exact)");

            DataHelper.ClearDataValues(bouton);
            DataHelper.SetDataValue(bouton, "k", "a\uD800b\uDC00c");
            ctx.VerifierEgal("a\uFFFDb\uFFFDc", DataHelper.GetDataValue(bouton, "k"),
                "Surrogates orphelins en valeur : normalisés U+FFFD (documenté)");
            DataHelper.SetDataValue(bouton, "\uD800", "v");
            ctx.VerifierEgal("v", DataHelper.GetDataValue(bouton, "\uFFFD"), "Surrogate orphelin en clé : relu par la clé normalisée");
            ctx.Verifier(DataHelper.GetDataValue(bouton, "\uD800") == null, "Surrogate orphelin en clé : la clé brute ne matche plus");

            DataHelper.SetData(bouton, "k=\uD800");
            ctx.VerifierEgal("\uD800", DataHelper.GetDataValue(bouton, "k"), "Legacy : surrogate orphelin gardé en mémoire");
            DataHelper.SetData(bouton, "k=\\uD800");
            ctx.VerifierEgal("\uD800", DataHelper.GetDataValue(bouton, "k"), "Legacy : échappement \\uD800 décodé");
            DataHelper.SetData(bouton, "k=a\0b");
            ctx.VerifierEgal("a\0b", DataHelper.GetDataValue(bouton, "k"), "Legacy : NUL gardé");
            DataHelper.SetData(bouton, "\u00A0k\u00A0=v");
            ctx.VerifierEgal("v", DataHelper.GetDataValue(bouton, "k"), "Legacy : NBSP rognés sur la clé (Trim)");

            // ---------- (d) Injection ----------
            ChronoAudit("(c) Unicode");
            ctx.Progression("SEC-37 : injection");
            void InjectionValeur(string valeur, string cas)
            {
                DataHelper.ClearDataValues(bouton);
                DataHelper.SetDataValue(bouton, "k", valeur);
                ctx.VerifierEgal(valeur, DataHelper.GetDataValue(bouton, "k"), $"Injection valeur exacte : {cas}");
                ctx.VerifierEgal(1, DataHelper.GetAllData(bouton).Count, $"Injection sans paire fantôme : {cas}");
                ctx.Verifier(DataHelper.GetDataValue(bouton, "admin") == null, $"Injection : admin absent ({cas})");
            }

            InjectionValeur("x;admin=1", ";admin=1");
            InjectionValeur("\",\"admin\":\"1", "fermeture JSON forgée");
            InjectionValeur("{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"admin\":\"1\"}}", "JSON complet forgé en valeur");
            InjectionValeur("</script><script>alert(1)</script>", "</script>");
            InjectionValeur("a\r\nb\nc\td", "retours de ligne et tabulation");
            InjectionValeur("\\;\\=\\\\", "échappements legacy littéraux");
            InjectionValeur("{\"a\":[1,2]}", "accolades JSON");
            InjectionValeur("'; DROP TABLE utilisateurs; --", "SQL-like");

            void InjectionCle(string cle, string cas)
            {
                DataHelper.ClearDataValues(bouton);
                DataHelper.SetDataValue(bouton, cle, "v");
                ctx.VerifierEgal("v", DataHelper.GetDataValue(bouton, cle), $"Injection clé exacte : {cas}");
                ctx.VerifierEgal(1, DataHelper.GetAllData(bouton).Count, $"Injection clé sans fantôme : {cas}");
            }

            InjectionCle("a;b=c", "clé a;b=c");
            InjectionCle("{\"format\":\"CustomObjectWPF.Data;v1\",\"data\":{\"a\":\"b\"}}", "clé = JSON complet forgé");
            ctx.Verifier(DataHelper.GetDataValue(bouton, "a") == null, "Injection clé JSON : a du JSON forgé absent");
            InjectionCle("a\nb", "clé avec retour de ligne");
            InjectionCle("=\";\"", "clé guillemets et séparateurs");

            DataHelper.SetData(bouton, "k=x;admin=1");
            ctx.Journal("Format legacy brut « k=x;admin=1 » : admin relue (c'est le format ; SetDataValue est l'API sûre)");
            ctx.VerifierEgal("1", DataHelper.GetDataValue(bouton, "admin"), "Legacy brut : paires du format (documenté)");
            DataHelper.SetData(bouton, "k=a\\;b\\=c");
            ctx.VerifierEgal("a;b=c", DataHelper.GetDataValue(bouton, "k"), "Legacy échappé \\; \\=");
            DataHelper.SetData(bouton, "k=abc\\");
            ctx.VerifierEgal("abc\\", DataHelper.GetDataValue(bouton, "k"), "Legacy : antislash final littéral");
            DataHelper.SetData(bouton, "k=\\u00ZZ");
            ctx.VerifierEgal("\\u00ZZ", DataHelper.GetDataValue(bouton, "k"), "Legacy : \\u non hexadécimal littéral");
            DataHelper.SetData(bouton, "k=\\u12");
            ctx.VerifierEgal("\\u12", DataHelper.GetDataValue(bouton, "k"), "Legacy : \\u tronqué littéral");
            DataHelper.SetData(bouton, "a=1;A=2");
            ctx.VerifierEgal("2", DataHelper.GetDataValue(bouton, "a"), "Legacy : doublon de casse, dernier gagne");
            DataHelper.SetData(bouton, "solo");
            ctx.VerifierEgal("", DataHelper.GetDataValue(bouton, "solo"), "Legacy : morceau sans « = » = valeur vide");
            ctx.VerifierEgal("", DataHelper.GetDataValue(bouton, " SOLO "), "Lecture : nom rogné et insensible à la casse");

            // ---------- (e) Usage réel ----------
            ChronoAudit("(d) Injection");
            ctx.Progression("SEC-37 : usage réel (31 types, binding, dispatcher)");
            var panneau = new StackPanel();
            var controles = new List<FrameworkElement>();
            for (int i = 0; i < 31; i++)
            {
                FrameworkElement c = MaxAide.Creer31(i);
                controles.Add(c);
                panneau.Children.Add(c);
                DataHelper.SetDataValue(c, "groupe", "sec37");
                DataHelper.SetDataValue(c, "idx", i.ToString(CultureInfo.InvariantCulture));
            }
            ctx.Zone.Children.Add(panneau);
            await ctx.PomperAsync();
            for (int i = 0; i < 31; i++)
            {
                ctx.VerifierEgal("sec37", DataHelper.GetDataValue(controles[i], "groupe"), $"31 types : groupe du contrôle {i} ({controles[i].GetType().Name})");
                ctx.VerifierEgal(i.ToString(CultureInfo.InvariantCulture), DataHelper.GetDataValue(controles[i], "idx"), $"31 types : idx du contrôle {i}");
                ctx.VerifierEgal(2, DataHelper.GetAllData(controles[i]).Count, $"31 types : 2 paires sur le contrôle {i}");
            }
            ctx.VerifierEgal(31, DataHelper.FindByData(panneau, "groupe", "sec37").Count, "FindByData groupe=sec37 : 31 contrôles");
            ctx.VerifierEgal(1, DataHelper.FindByData(panneau, "idx", "17").Count, "FindByData idx=17 : 1 contrôle");
            ctx.VerifierEgal(0, DataHelper.FindByData(panneau, "groupe", "SEC37").Count, "FindByData : valeur sensible à la casse");
            ctx.VerifierEgal(0, DataHelper.FindByData(panneau, "absent", null!).Count, "FindByData valeur null : aucun match (SEC-37)");
            ctx.VerifierEgal(31, DataHelper.FindByDataName(panneau, "groupe").Count, "FindByDataName groupe : 31 contrôles");

            var vm = new VmData();
            BindingOperations.SetBinding(bouton, DataHelper.DataProperty,
                new Binding(nameof(VmData.DataTexte)) { Source = vm, Mode = BindingMode.TwoWay });
            for (int i = 0; i < 1000; i++)
            {
                if (i % 2 == 0)
                {
                    vm.DataTexte = $"tour={i};double={i * 2}";
                }
                else
                {
                    DataHelper.SetDataValue(bouton, "tour", i.ToString(CultureInfo.InvariantCulture));
                    DataHelper.SetDataValue(bouton, "double", (i * 2).ToString(CultureInfo.InvariantCulture));
                }
                if (i % 100 == 99) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
            ctx.VerifierEgal(vm.DataTexte, DataHelper.GetData(bouton), "Binding TwoWay ×1000 : VM et contrôle cohérents");
            string? tourFinal = DataHelper.GetDataValue(bouton, "tour");
            string? doubleFinal = DataHelper.GetDataValue(bouton, "double");
            ctx.Verifier(tourFinal != null && doubleFinal != null
                    && int.Parse(doubleFinal, CultureInfo.InvariantCulture) == 2 * int.Parse(tourFinal, CultureInfo.InvariantCulture),
                $"Binding TwoWay ×1000 : paire cohérente tour={tourFinal}, double={doubleFinal}");
            BindingOperations.ClearBinding(bouton, DataHelper.DataProperty);

            for (int i = 0; i < 200; i++)
            {
                int tour = i;
                var priorite = i % 3 == 0 ? DispatcherPriority.Background : DispatcherPriority.Normal;
                _ = ctx.Zone.Dispatcher.BeginInvoke(priorite, () => DataHelper.SetData(bouton, $"tour={tour};double={tour * 2}"));
                if (i % 20 == 19)
                {
                    await ctx.PomperAsync();
                    string? t = DataHelper.GetDataValue(bouton, "tour");
                    string? d = DataHelper.GetDataValue(bouton, "double");
                    ctx.Verifier(t != null && d != null
                            && int.Parse(d, CultureInfo.InvariantCulture) == 2 * int.Parse(t, CultureInfo.InvariantCulture),
                        $"Poses Dispatcher entrelacées : lecture déchirée tour={t}, double={d}");
                }
            }
            await ctx.PomperAsync();
            string? tourD = DataHelper.GetDataValue(bouton, "tour");
            string? doubleD = DataHelper.GetDataValue(bouton, "double");
            ctx.Journal($"Poses Dispatcher : état final tour={tourD}, double={doubleD}");
            ctx.Verifier(tourD != null && doubleD != null
                    && int.Parse(doubleD, CultureInfo.InvariantCulture) == 2 * int.Parse(tourD, CultureInfo.InvariantCulture),
                "Poses Dispatcher : état final cohérent");

            DataHelper.ClearDataValues(bouton);
            ctx.VerifierEgal(0, DataHelper.GetAllData(bouton).Count, "ClearData : relecture vide");
            ctx.Verifier(DataHelper.GetData(bouton) == null, "ClearData : propriété effacée");
            DataHelper.SetDataValue(bouton, "apres", "clear");
            ctx.VerifierEgal("clear", DataHelper.GetDataValue(bouton, "apres"), "ClearData : re-pose fonctionnelle");

            var detache = new ButtonCustom { Content = "Détaché" };
            DataHelper.SetDataValue(detache, "etat", "hors-arbre");
            ctx.VerifierEgal("hors-arbre", DataHelper.GetDataValue(detache, "etat"), "Contrôle détaché : Data fonctionnelle");
            var racineDetachee = new StackPanel();
            racineDetachee.Children.Add(detache);
            ctx.VerifierEgal(1, DataHelper.FindByData(racineDetachee, "etat", "hors-arbre").Count, "FindByData sur racine détachée");
            ctx.Zone.Children.Add(racineDetachee);
            await ctx.PomperAsync();
            ctx.VerifierEgal("hors-arbre", DataHelper.GetDataValue(detache, "etat"), "Réattaché : Data intacte");
            ctx.Zone.Children.Remove(racineDetachee);
            DataHelper.SetDataValue(detache, "etat", "modifie-hors-arbre");
            ctx.Zone.Children.Add(racineDetachee);
            await ctx.PomperAsync();
            ctx.VerifierEgal("modifie-hors-arbre", DataHelper.GetDataValue(detache, "etat"), "Détaché modifié puis réattaché : nouvelle valeur");

            // ---------- (f) Performance ----------
            ChronoAudit("(e) Usage réel (31 types, binding, dispatcher)");
            ctx.Progression("SEC-37 : performance");
            DataHelper.SetData(bouton, legacy100k);
            string? dernierLu = null;
            long ms10k = ctx.Chronometrer("GetDataValue ×10 000 sur 100 000 paires", () =>
            {
                for (int i = 0; i < 10_000; i++)
                    dernierLu = DataHelper.GetDataValue(bouton, "k" + (i % 100_000));
            });
            ctx.Journal($"GetDataValue ×10 000 : {ms10k} ms ({ms10k * 1000.0 / 10_000:F1} µs/Get) ; " +
                        $"sans cache, le parse froid (~{msSet100k} ms) ×10 000 aurait coûté ~{msSet100k * 10_000 / 1000} s (quadratique, corrigé SEC-37)");
            ctx.VerifierEgal("", dernierLu, "GetDataValue ×10 000 : dernière lecture exacte");
            ctx.Verifier(ms10k < 2000, $"GetDataValue ×10 000 : {ms10k} ms (> 2000) — cache de parse inefficace");

            DataHelper.ClearDataValues(bouton);
            long msBoucle = ctx.Chronometrer("SetDataValue ×2 000 (dict croissant)", () =>
            {
                for (int i = 0; i < 2000; i++)
                    DataHelper.SetDataValue(bouton, "p" + i, "v" + i);
            });
            ctx.VerifierEgal(2000, DataHelper.GetAllData(bouton).Count, "SetDataValue ×2 000 : toutes les paires présentes");
            ctx.Journal($"SetDataValue ×2 000 : {msBoucle} ms — chaque appel re-sérialise le dictionnaire complet (O(n) par appel, " +
                        "inhérent au stockage en chaîne ; constat chiffré, pas un gel)");
            ctx.Verifier(msBoucle < 15000, $"SetDataValue ×2 000 : {msBoucle} ms (> 15000)");

            var sbJson = new StringBuilder(Marqueur);
            for (int i = 0; i < 40_000; i++)
            {
                if (i > 0) sbJson.Append(',');
                sbJson.Append("\"k").Append(i).Append("\":\"v").Append(i).Append('"');
            }
            sbJson.Append(FinJson);
            string json40k = sbJson.ToString();
            ctx.Journal($"JSON 40 000 paires : {json40k.Length} caractères");
            ctx.Verifier(json40k.Length < 1_000_000, "JSON 40 000 paires sous la borne");
            DataHelper.SetData(bouton, json40k);
            IReadOnlyDictionary<string, string> toutJson = null!;
            long msJson = ctx.Chronometrer("GetAllData JSON 40 000 paires", () => toutJson = DataHelper.GetAllData(bouton));
            ctx.VerifierEgal(40_000, toutJson.Count, "JSON 40 000 paires relues");
            ctx.VerifierEgal("v39999", DataHelper.GetDataValue(bouton, "k39999"), "JSON 40 000 : dernière paire");
            ctx.Verifier(msJson < 5000, $"GetAllData JSON 40 000 : {msJson} ms (> 5000)");

            foreach (FrameworkElement c in controles)
                DataHelper.SetData(c, legacy100k);
            IReadOnlyList<DependencyObject> trouves = null!;
            long msFind = ctx.Chronometrer("FindByData sur 31 contrôles à 100 000 paires", () =>
                trouves = DataHelper.FindByData(panneau, "k99999", ""));
            ctx.VerifierEgal(31, trouves.Count, "FindByData grosse Data : 31 contrôles trouvés");
            ctx.Verifier(msFind < 2000, $"FindByData grosse Data : {msFind} ms (> 2000) — parse par élément non caché");
        }
        finally
        {
            Trace.Listeners.Remove(ecouteur);
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// SEC-38 — Tailles extrêmes : aucun layout ne lève (re-vérification
// cycle de vie/hostiles 2026-12-06)
// ---------------------------------------------------------------------
public sealed class Sec38TaillesExtremes : ScenarioBase
{
    public override string Id => "SEC-38";
    public override string Groupe => "Sécurité";
    public override string Titre => "Tailles extrêmes (MaxValue/NaN/infinis) : layout sans exception, valeurs bornées";
    public override string Controle => "SliderCustom, RangeSliderCustom, CheckBoxCustom, RatingCustom, PaginationCustom, ProgressBarCustom, ExpanderCustom, TabControlCustom";
    public override string Description =>
        "Re-vérification 2026-12-06 : les coercitions de taille bornaient le bas (Math.Max(0, v)) " +
        "mais pas le haut — une taille finie extrême (double.MaxValue) additionnée à un voisin donnait " +
        "un DesiredSize +Infini rejeté par Measure (InvalidOperationException), et un CornerRadius NaN " +
        "traversait les DP non coercées jusqu'à la géométrie (ProgressBar RadiusX NaN). " +
        "(a) ThumbSize/TrackHeight/BoxSize/IconSize/PageButtonWidth/TabFontSize à MaxValue, NaN et " +
        "±Infini : valeurs effectives bornées (plafond layout 100 000, police 1024), layout complet " +
        "sans exception. (b) CornerRadius NaN/négatif/infini sur ProgressBar/ComboBox/DatePicker : " +
        "coins assainis, aucun rayon NaN dans la géométrie de découpe. (c) Expander ContentPadding " +
        "à 1e308 : marge bornée, layout sans exception. (d) ScrollBarWidth/Opacity et " +
        "MaxDropDownHeight hors bornes (ComboBox/ListBox/TagBox, coercitions ajoutées) : valeurs " +
        "effectives dans les bornes ScrollViewerCustom.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var slider = new SliderCustom { Width = 300 };
        var range = new RangeSliderCustom { Width = 300 };
        var check = new CheckBoxCustom { Content = "Case" };
        var rating = new RatingCustom();
        var pagination = new PaginationCustom();
        var progress = new ProgressBarCustom { Width = 300, IsIndeterminate = true };
        var expander = new ExpanderCustom { Header = "En-tête", Content = new TextBlock { Text = "Contenu" }, IsExpanded = true };
        var onglets = new TabControlCustom { Width = 300, Height = 120 };
        onglets.Items.Add(new TabItem { Header = "A", Content = new TextBlock { Text = "A" } });
        var combo = new ComboBoxCustom { Width = 260, IsEditable = true };
        var liste = new ListBoxCustom { Width = 260, Height = 100 };
        var tags = new TagBoxCustom { Width = 260 };
        var date = new DatePickerCustom { Width = 260 };
        var divider = new DividerCustom { Text = "Séparateur", Width = 300 };
        var circulaire = new CircularProgressBarCustom { Width = 80, Height = 80, Value = 40 };

        var panneau = new StackPanel();
        foreach (UIElement c in new UIElement[] { slider, range, check, rating, pagination, progress, expander, onglets, combo, liste, tags, date, divider, circulaire })
            panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        double[] extremes = { double.MaxValue, double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1.0, 1e308 };
        foreach (double v in extremes)
        {
            slider.ThumbSize = v;
            slider.TrackHeight = v;
            range.ThumbSize = v;
            check.BoxSize = v;
            rating.IconSize = v;
            pagination.PageButtonWidth = v;
            pagination.PageButtonHeight = v;
            pagination.ButtonSpacing = v;
            onglets.TabFontSize = v;
            onglets.TabHeight = v;
            combo.MaxDropDownHeight = v;
            combo.ScrollBarWidth = v;
            combo.ScrollBarOpacity = v;
            liste.ScrollBarWidth = v;
            liste.ScrollBarOpacity = v;
            tags.ScrollBarWidth = v;
            tags.ScrollBarOpacity = v;
            await ctx.PomperAsync();
            panneau.UpdateLayout();

            ctx.Verifier(double.IsFinite(slider.ThumbSize) && slider.ThumbSize <= 100000,
                $"ThumbSize={v} : effectif {slider.ThumbSize} hors plafond layout");
            ctx.Verifier(double.IsFinite(check.BoxSize) && check.BoxSize <= 100000,
                $"BoxSize={v} : effectif {check.BoxSize} hors plafond layout");
            ctx.Verifier(double.IsFinite(pagination.PageButtonWidth) && pagination.PageButtonWidth <= 100000,
                $"PageButtonWidth={v} : effectif {pagination.PageButtonWidth} hors plafond layout");
            ctx.Verifier(double.IsFinite(onglets.TabFontSize) && onglets.TabFontSize <= 1024 && onglets.TabFontSize > 0,
                $"TabFontSize={v} : effectif {onglets.TabFontSize} hors [1,1024]");
            ctx.Verifier(combo.ScrollBarWidth >= 0 && combo.ScrollBarWidth <= 200,
                $"Combo ScrollBarWidth={v} : effectif {combo.ScrollBarWidth} hors [0,200]");
            ctx.Verifier(combo.ScrollBarOpacity >= 0 && combo.ScrollBarOpacity <= 1,
                $"Combo ScrollBarOpacity={v} : effectif {combo.ScrollBarOpacity} hors [0,1]");
            ctx.Verifier(double.IsFinite(combo.MaxDropDownHeight) && combo.MaxDropDownHeight <= 100000,
                $"Combo MaxDropDownHeight={v} : effectif {combo.MaxDropDownHeight} hors plafond");
            ctx.Verifier(double.IsFinite(panneau.DesiredSize.Width) && double.IsFinite(panneau.DesiredSize.Height),
                $"Tailles {v} : DesiredSize du panneau non fini ({panneau.DesiredSize}) — Measure aurait rejeté");
        }

        // (b) Coins NaN/négatifs/infinis : assainis par coercition.
        var coinsHostiles = new CornerRadius(double.NaN, -5, double.PositiveInfinity, 1e308);
        progress.CornerRadius = coinsHostiles;
        combo.CornerRadius = coinsHostiles;
        date.CornerRadius = coinsHostiles;
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        foreach ((string nom, CornerRadius coins) in new[]
        {
            ("ProgressBar", progress.CornerRadius),
            ("ComboBox", combo.CornerRadius),
            ("DatePicker", date.CornerRadius),
        })
        {
            ctx.Verifier(double.IsFinite(coins.TopLeft) && coins.TopLeft >= 0
                && double.IsFinite(coins.TopRight) && coins.TopRight >= 0
                && double.IsFinite(coins.BottomRight) && coins.BottomRight >= 0
                && double.IsFinite(coins.BottomLeft) && coins.BottomLeft >= 0,
                $"{nom} CornerRadius hostile : effectif {coins} non assaini");
        }
        // Le rayon de découpe indéterminée ne doit jamais être NaN.
        Border? clipBorder = progress.Template?.FindName("PART_IndeterminateClip", progress) as Border;
        RectangleGeometry? clip = clipBorder?.Clip as RectangleGeometry;
        if (clip != null)
            ctx.Verifier(double.IsFinite(clip.RadiusX) && double.IsFinite(clip.RadiusY),
                $"ProgressBar découpe : RadiusX/Y NaN ({clip.RadiusX}/{clip.RadiusY})");

        // Divider TextSpacing fini extrême : Padding borné (NaN
        // reste la sentinelle automatique).
        divider.TextSpacing = 1e308;
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        ctx.Verifier(double.IsFinite(divider.TextSpacing) && divider.TextSpacing <= 100000,
            $"Divider TextSpacing=1e308 : effectif {divider.TextSpacing} hors plafond");
        divider.TextSpacing = double.NaN;
        await ctx.PomperAsync();
        ctx.Verifier(double.IsNaN(divider.TextSpacing),
            "Divider TextSpacing=NaN : sentinelle automatique préservée");

        // Circular StartAngle hostile : angle normalisé en
        // consommation, géométrie sans point NaN, layout sain.
        foreach (double angle in new[] { double.NaN, double.PositiveInfinity, 1e308, -1e308 })
        {
            circulaire.StartAngle = angle;
            await ctx.PomperAsync();
            panneau.UpdateLayout();
            ctx.Verifier(double.IsFinite(circulaire.DesiredSize.Width) && double.IsFinite(circulaire.DesiredSize.Height),
                $"Circular StartAngle={angle} : DesiredSize non fini ({circulaire.DesiredSize})");
        }

        // (c) ContentPadding extrême : marge bornée, layout sain.
        expander.ContentPadding = new Thickness(1e308, double.MaxValue, 0, 0);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        ctx.Verifier(double.IsFinite(panneau.DesiredSize.Width) && double.IsFinite(panneau.DesiredSize.Height),
            $"ContentPadding 1e308 : DesiredSize non fini ({panneau.DesiredSize})");
        ctx.Journal("Tailles extrêmes : toutes les valeurs effectives bornées, layouts complets sans exception.");
    }
}

// ---------------------------------------------------------------------
// SEC-39 — Collage géant refusé (champs plain) + matérialisation
// ComboBox plafonnée (re-vérification cycle de vie/hostiles 2026-12-06)
// ---------------------------------------------------------------------
public sealed class Sec39CollagePlainEtMaterialisation : ScenarioBase
{
    public override string Id => "SEC-39";
    public override string Groupe => "Sécurité";
    public override string Titre => "Collage géant refusé (champs plain) + source ComboBox énorme/infinie bornée";
    public override string Controle => "TextBoxCustom, SearchBoxCustom, AutoCompleteBoxCustom, ComboBoxCustom";
    public override string Description =>
        "Re-vérification 2026-12-06 : (a) seuls les champs descendants du RichTextBox refusaient un " +
        "collage au-delà du plafond global (10 M) — un texte géant collé dans TextBoxCustom / " +
        "SearchBoxCustom / AutoCompleteBoxCustom / le champ d'édition du ComboBox partait en layout " +
        "complet (gel). La garde CollageTextePlain refuse désormais au-delà de 10 000 000 caractères " +
        "sur les 4 surfaces ; un collage légitime passe inchangé. (b) ComboBoxCustom.MaterializeItems " +
        "n'avait aucun plafond : une IList à Count énorme ou un énumérateur infini gelait le thread " +
        "UI. Matérialisation bornée à 100 000 items (miroir SuggestionFilterHelper) : la source " +
        "hostile se termine, la sélection reste cohérente sur les items bornés.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    // IList hostile : Count énorme, indexeur qui rend des items.
    private sealed class ListeEnorme : System.Collections.IList
    {
        public int Count => int.MaxValue;
        public object? this[int index]
        {
            get => "item-" + index;
            set => throw new NotSupportedException();
        }
        public bool IsFixedSize => true;
        public bool IsReadOnly => true;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        public int Add(object? value) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(object? value) => false;
        public void CopyTo(Array array, int index) => throw new NotSupportedException();
        public System.Collections.IEnumerator GetEnumerator() => throw new NotSupportedException();
        public int IndexOf(object? value) => -1;
        public void Insert(int index, object? value) => throw new NotSupportedException();
        public void Remove(object? value) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
    }

    // Énumérateur infini (non-IList).
    private sealed class SourceInfinie : System.Collections.IEnumerable
    {
        public System.Collections.IEnumerator GetEnumerator()
        {
            int i = 0;
            while (true) yield return "infini-" + i++;
        }
    }

    // État discriminant de la liste interne (pièges T1,
    // même lecture que VAL-08) : template/panneau/mesures
    // pour (a), peer/auditeurs pour (e), générateur et
    // conteneurs échantillonnés pour (a/d).
    private static void JournaliserEtatListeSec(ContexteScenario ctx, ComboBoxCustom combo, string etiquette)
    {
        Controls.ListBox? liste = combo.Template?.FindName("PART_ListBox", combo) as Controls.ListBox;
        VirtualizingStackPanel? panneau = null;
        if (liste != null)
        {
            void Visiter(DependencyObject noeud)
            {
                if (panneau != null) return;
                if (noeud is VirtualizingStackPanel vsp) { panneau = vsp; return; }
                int enfants = VisualTreeHelper.GetChildrenCount(noeud);
                for (int i = 0; i < enfants; i++) Visiter(VisualTreeHelper.GetChild(noeud, i));
            }
            Visiter(liste);
        }
        int compte = liste?.Items.Count ?? -1;
        string echantillon = "n/a";
        if (liste != null && compte > 0)
        {
            var gen = liste.ItemContainerGenerator;
            echantillon = $"[0]={(gen.ContainerFromIndex(0) != null)}, [{compte / 2}]={(gen.ContainerFromIndex(compte / 2) != null)}, [{compte - 1}]={(gen.ContainerFromIndex(compte - 1) != null)}";
        }
        bool peerPresent = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.FromElement(combo) != null;
        bool auditeurStructure = System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged);
        bool auditeurPropriete = System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged);
        ctx.Journal($"État liste ({etiquette}) : liste={(liste == null ? "absente" : compte + " items")}, templateApplique={(liste != null && VisualTreeHelper.GetChildrenCount(liste) > 0)}, panneau={(panneau == null ? "absent" : VisualTreeHelper.GetChildrenCount(panneau) + " enfants")}, generateur={liste?.ItemContainerGenerator.Status}, conteneursEchantillon={echantillon}, listeMesureValide={liste?.IsMeasureValid}, listeDesired={liste?.DesiredSize}, panneauMesureValide={panneau?.IsMeasureValid}, listeChargee={liste?.IsLoaded}, sourcePresentation={(liste != null && PresentationSource.FromVisual(liste) != null)}, peerCombo={peerPresent}, auditeurStructure={auditeurStructure}, auditeurPropriete={auditeurPropriete}, comboMesureValide={combo.IsMeasureValid}");
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Compteurs PASSES SEC-39 (lot 261) : état déclaré
        // avant le try pour garantir le débranchement des
        // handlers UIA en finally, même si une assertion
        // des segments jugés lève entre deux pompes.
        System.Windows.Automation.AutomationElement? passesElementSec39 = null;
        System.Windows.Automation.StructureChangedEventHandler? passesSurStructureSec39 = null;
        System.Windows.Automation.AutomationPropertyChangedEventHandler? passesSurProprieteSec39 = null;
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            var tb = new TextBoxCustom { Width = 320, Text = "DEBUT" };
            var search = new SearchBoxCustom { Width = 320, Text = "DEBUT" };
            var auto = new AutoCompleteBoxCustom { Width = 320, Text = "DEBUT" };
            var combo = new ComboBoxCustom { Width = 320, IsEditable = true, Text = "DEBUT" };
            var panneau = new StackPanel();
            panneau.Children.Add(tb);
            panneau.Children.Add(search);
            panneau.Children.Add(auto);
            panneau.Children.Add(combo);
            ctx.Zone.Children.Add(panneau);
            await ctx.PomperAsync();

            var geant = new DataObject();
            geant.SetData(DataFormats.UnicodeText, new string('a', 10_000_001));
            await SecEAide.PoserPressePapiersAsync(ctx, geant);

            foreach ((string nom, Controls.TextBox champ) in new (string, Controls.TextBox)[]
            {
                ("TextBoxCustom", tb), ("SearchBoxCustom", search), ("AutoCompleteBoxCustom", auto),
            })
            {
                champ.Focus();
                champ.CaretIndex = champ.Text.Length;
                await ctx.PomperAsync();
                long duree = ctx.Chronometrer($"Collage 10M+1 {nom} (refus attendu)", () => champ.Paste());
                await ctx.PomperAsync();
                ctx.VerifierEgal("DEBUT", champ.Text, $"{nom} : collage géant refusé, texte inchangé");
                ctx.Verifier(duree < 10000, $"{nom} : refus trop lent ({duree} ms), gel suspect");
            }

            // Champ d'édition du ComboBox (partie de template).
            Controls.TextBox? editBox = combo.Template?.FindName("PART_EditBox", combo) as Controls.TextBox;
            ctx.Verifier(editBox != null, "ComboBox : PART_EditBox introuvable");
            editBox!.Focus();
            editBox.CaretIndex = editBox.Text.Length;
            await ctx.PomperAsync();
            editBox.Paste();
            await ctx.PomperAsync();
            ctx.VerifierEgal("DEBUT", combo.Text, "ComboBox édition : collage géant refusé, texte inchangé");

            // Collage légitime : passe inchangé (parité TextBox).
            var legitime = new DataObject();
            legitime.SetData(DataFormats.UnicodeText, "-OK");
            await SecEAide.PoserPressePapiersAsync(ctx, legitime);
            tb.Focus();
            tb.CaretIndex = tb.Text.Length;
            await ctx.PomperAsync();
            tb.Paste();
            await ctx.PomperAsync();
            ctx.VerifierEgal("DEBUT-OK", tb.Text, "TextBoxCustom : collage légitime accepté");

            // Compteurs PASSES SEC-39 v2 (lot 261, v2 lot 262
            // T1 rapport coûts, journal-seul) :
            // StructureChanged par type + PropertyChanged par
            // propriété autour des 4 mutations+pompes jugées
            // (source énorme, SelectedIndex 99999, source
            // infinie, SelectedIndex 0), + deltas des
            // compteurs diag librairie par réflexion (patron
            // ScenarioBase L4B-04, lecture seule). V2 :
            // horodatage relatif au segment et identité de
            // la source de chaque signal de structure
            // (AutomationId/ControlType/Name tronqué, jamais
            // l'énumération des items, détail borné à 64
            // signaux), premier/dernier PropertyChanged du
            // segment. But : attribuer les signaux restants
            // après le retour arrière du levier A (lot 262 :
            // levier réfuté, SEC-39 43 291 -> 89 689 ms sous
            // auditeur réel ; marche UpdateSubtree du layout
            // attendue de retour à ~300 000 PropertyChanged
            // par segment, relecture client ajoutée en
            // moins) et vérifier la garde P3 (plus de
            // ChildrenInvalidated sourcés aux peers d'items
            // non réalisés sur sélection). Porte auditeur
            // préexistant (patron PERF-02) : les handlers UIA
            // ne sont branchés que si un auditeur réel écoute
            // déjà — en CI sans auditeur, aucun handler n'est
            // ajouté et le chemin jugé est inchangé (comptes
            // n/a, deltas diag quand même journalisés).
            // Résolution de l'élément par descente fenêtre
            // élaguée bornée 15 s (jamais d'énumération des
            // peers items du combo jugé) ; temps de
            // branchement exclu ; incréments O(1) dans les
            // handlers. Aucune assertion, aucun plafond, les
            // opérations jugées sont inchangées.
            ctx.Journal("PASSES-SEC39 v2 seuils pré-enregistrés (lot 262, retour arrière levier A + garde P3) : par mutation+pompe, PropertyChanged ~300000 (3/item) et segment ~10,7 s à 100000 items => marche UpdateSubtree du layout seule, retour à l'état mesuré du 2026-12-12 18 h 11 (SEC-39 ~43,3 s jugées) ; segment ~22,2 s ou DiagEnfantsMaterialisesUIA +100001 => une relecture client complète subsiste par-dessus la marche (signal de structure restant à attribuer par source/horodatage v2) ; 2 ChildrenInvalidated sourcés aux peers d'items sur segment sélection => garde P3 conteneur réalisé inefficace ou conteneurs réalisés présents ; 0 signal d'item sur sélection => P3 prouvé comme émetteur retiré ; signal source + signal élagage séparés par ~un quantum (~10,7 s) => la relecture client revalide le cache et désarme la garde de coalescence (coalescence par tick L2 à décider) ; PropertyChanged étalés sur tout le segment => marche unique, en rafales séparées => marches multiples ; compteurs inactifs sans auditeur préexistant (CI : NON JUGÉ par construction). V3 lot 263 : journal du 2026-12-13 11 h 11 = segments 23251-24267 ms malgré le retour arrière (jugée 95885 ms), ChildrenInvalidated 0-1 sourcés au ComboBox seul (garde P3 prouvée : aucun signal d'item), PropertyChanged 67078-113007 par segment (somme 371004/400000 : livraison en retard d'un segment sur l'autre), horodatages premier/dernier v2 = artefact corrigé au lot 263 ; relevés COUT-AUDITEUR ajoutés par segment pour trancher l'hypothèse auditeur chargé (28 051 auditeurs à VALSTATE-03, aucun relevé à SEC-39 avant le lot 263).");
            long[] passesStructureParTypeSec39 = new long[6];
            long passesPropNomSec39 = 0, passesPropActiveSec39 = 0, passesPropHorsEcranSec39 = 0, passesPropAutreSec39 = 0;
            bool passesActifsSec39 = false;
            // V2 (lot 262 T1) : signaux de structure
            // horodatés + source, premier/dernier
            // PropertyChanged. Détail borné (64 signaux) :
            // le handler reste O(1) amorti même si le cadre
            // envoie des ChildAdded en masse.
            var passesSignauxSec39 = new System.Collections.Generic.List<(long Tick, string Type, string Source)>();
            var passesVerrouSignauxSec39 = new object();
            long passesSignauxPerdusSec39 = 0;
            long passesPremierPropTickSec39 = 0, passesDernierPropTickSec39 = 0;
            (long Marches, long Enfants) LireDiagPassesSec39()
            {
                try
                {
                    var typeCombo = typeof(ComboBoxCustom);
                    long Lire(string nom) => typeCombo.GetField(nom,
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                        ?.GetValue(null) is long v ? v : -1;
                    return (Lire("DiagMarchesGetChildrenUIA"), Lire("DiagEnfantsMaterialisesUIA"));
                }
                catch { return (-1, -1); }
            }
            (long[] Structure, long Nom, long Active, long HorsEcran, long Autre, long Marches, long Enfants, long Tick, int IndexSignaux, long SignauxPerdus, long PremierProp, long DernierProp) InstantanePassesSec39()
            {
                var structure = new long[passesStructureParTypeSec39.Length];
                for (int i = 0; i < structure.Length; i++)
                    structure[i] = System.Threading.Interlocked.Read(ref passesStructureParTypeSec39[i]);
                (long marches, long enfants) = LireDiagPassesSec39();
                int indexSignaux;
                long signauxPerdus;
                lock (passesVerrouSignauxSec39)
                {
                    indexSignaux = passesSignauxSec39.Count;
                    signauxPerdus = passesSignauxPerdusSec39;
                }
                // Premier/dernier PropertyChanged : lus ici,
                // remis à zéro par JournaliserPassesSec39
                // APRÈS lecture (lot 263). Avant, l'instantané
                // d'après-segment remettait à zéro avant la
                // lecture : les horodatages v2 du journal du
                // 2026-12-13 11 h 11 (premier=dernier=fin de
                // segment, ou -1) sont un artefact de cet
                // ordre, pas l'étalement réel de la marche.
                return (structure,
                    System.Threading.Interlocked.Read(ref passesPropNomSec39),
                    System.Threading.Interlocked.Read(ref passesPropActiveSec39),
                    System.Threading.Interlocked.Read(ref passesPropHorsEcranSec39),
                    System.Threading.Interlocked.Read(ref passesPropAutreSec39),
                    marches, enfants, Environment.TickCount64, indexSignaux, signauxPerdus,
                    System.Threading.Interlocked.Read(ref passesPremierPropTickSec39),
                    System.Threading.Interlocked.Read(ref passesDernierPropTickSec39));
            }
            void JournaliserPassesSec39(string segment, long segmentMs,
                (long[] Structure, long Nom, long Active, long HorsEcran, long Autre, long Marches, long Enfants, long Tick, int IndexSignaux, long SignauxPerdus, long PremierProp, long DernierProp) avant)
            {
                var apres = InstantanePassesSec39();
                long DeltaStructure(System.Windows.Automation.StructureChangeType type)
                    => apres.Structure[(int)type] - avant.Structure[(int)type];
                string structure = passesActifsSec39
                    ? $"ChildAdded={DeltaStructure(System.Windows.Automation.StructureChangeType.ChildAdded)}, ChildRemoved={DeltaStructure(System.Windows.Automation.StructureChangeType.ChildRemoved)}, ChildrenInvalidated={DeltaStructure(System.Windows.Automation.StructureChangeType.ChildrenInvalidated)}, ChildrenBulkAdded={DeltaStructure(System.Windows.Automation.StructureChangeType.ChildrenBulkAdded)}, ChildrenBulkRemoved={DeltaStructure(System.Windows.Automation.StructureChangeType.ChildrenBulkRemoved)}, ChildReordered={DeltaStructure(System.Windows.Automation.StructureChangeType.ChildrenReordered)}"
                    : "n/a (compteur inactif)";
                long deltaNom = apres.Nom - avant.Nom, deltaActive = apres.Active - avant.Active;
                long deltaHorsEcran = apres.HorsEcran - avant.HorsEcran, deltaAutre = apres.Autre - avant.Autre;
                string propriete = passesActifsSec39
                    ? $"Name={deltaNom}, IsEnabled={deltaActive}, IsOffscreen={deltaHorsEcran}, autre={deltaAutre}, total={deltaNom + deltaActive + deltaHorsEcran + deltaAutre}"
                    : "n/a (compteur inactif)";
                string diag = avant.Marches >= 0 && apres.Marches >= 0
                    ? $"DiagMarchesGetChildrenUIA +{apres.Marches - avant.Marches}, DiagEnfantsMaterialisesUIA +{apres.Enfants - avant.Enfants}"
                    : "compteurs diag illisibles (-1)";
                ctx.Journal($"PASSES-SEC39 [{segment}] segment mutation+pompes={segmentMs} ms ; StructureChanged : {structure} ; PropertyChanged : {propriete} ; {diag}");
                // V2 : signaux de structure du segment,
                // horodatage relatif + source ; premier/
                // dernier PropertyChanged relatif au segment.
                // Coût sous auditeur du segment (lot 263,
                // journal-seul) : auditeurs EventMap à cet
                // instant + µs/item, même si le compteur
                // PASSES est inactif (CI sans auditeur).
                PiegePortesUia.JournaliserCoutAuditeur(ctx,
                    $"SEC-39 {segment}", 100000, segmentMs);
                if (passesActifsSec39)
                {
                    long premierProp = apres.PremierProp;
                    long dernierProp = apres.DernierProp;
                    // Remise à zéro après lecture seulement
                    // (voir InstantanePassesSec39) : un
                    // événement tardif du segment écoulé
                    // horodatera le premier du suivant,
                    // attribution visible, journal-seul.
                    System.Threading.Interlocked.Exchange(ref passesPremierPropTickSec39, 0);
                    System.Threading.Interlocked.Exchange(ref passesDernierPropTickSec39, 0);
                    ctx.Journal($"PASSES-SEC39 v2 [{segment}] PropertyChanged premierApresMs={(premierProp <= avant.Tick ? -1 : premierProp - avant.Tick)} dernierApresMs={(dernierProp <= avant.Tick ? -1 : dernierProp - avant.Tick)}");
                    System.Collections.Generic.List<(long Tick, string Type, string Source)> signaux;
                    long perdus;
                    lock (passesVerrouSignauxSec39)
                    {
                        signaux = passesSignauxSec39.GetRange(
                            avant.IndexSignaux,
                            passesSignauxSec39.Count - avant.IndexSignaux);
                        perdus = passesSignauxPerdusSec39 - avant.SignauxPerdus;
                    }
                    if (signaux.Count == 0 && perdus == 0)
                        ctx.Journal($"PASSES-SEC39 v2 [{segment}] signaux de structure : aucun");
                    foreach ((long tickSignal, string typeSignal, string sourceSignal) in signaux)
                        ctx.Journal($"PASSES-SEC39 v2 [{segment}] signal structure apresMs={tickSignal - avant.Tick} type={typeSignal} source=[{sourceSignal}]");
                    if (perdus > 0)
                        ctx.Journal($"PASSES-SEC39 v2 [{segment}] signaux de structure au-delà du détail borné (64) : {perdus} comptés sans détail");
                }
            }
            passesSurStructureSec39 = (sourceSignal, e) =>
            {
                try
                {
                    int type = (int)e.StructureChangeType;
                    if (type >= 0 && type < passesStructureParTypeSec39.Length)
                        System.Threading.Interlocked.Increment(ref passesStructureParTypeSec39[type]);
                    // V2 : détail horodaté + source, borné à
                    // 64 signaux (identité lue seulement sous
                    // la borne : AutomationId/ControlType/
                    // Name tronqué, jamais les items).
                    lock (passesVerrouSignauxSec39)
                    {
                        if (passesSignauxSec39.Count >= 64)
                        {
                            passesSignauxPerdusSec39++;
                            return;
                        }
                    }
                    string identiteSource = "n/d";
                    try
                    {
                        if (sourceSignal is System.Windows.Automation.AutomationElement elementSource)
                        {
                            string idSource = elementSource.GetCurrentPropertyValue(
                                System.Windows.Automation.AutomationElement.AutomationIdProperty) as string ?? string.Empty;
                            var typeSource = elementSource.GetCurrentPropertyValue(
                                System.Windows.Automation.AutomationElement.ControlTypeProperty)
                                as System.Windows.Automation.ControlType;
                            string nomSource = elementSource.GetCurrentPropertyValue(
                                System.Windows.Automation.AutomationElement.NameProperty) as string ?? string.Empty;
                            if (nomSource.Length > 40) nomSource = nomSource.Substring(0, 40) + "...";
                            identiteSource = $"automationId=[{idSource}] controlType={typeSource?.ProgrammaticName ?? "n/d"} name=[{nomSource.Replace("\r", " ").Replace("\n", " ")}]";
                        }
                    }
                    catch { identiteSource = "lecture-source-en-echec"; }
                    lock (passesVerrouSignauxSec39)
                    {
                        if (passesSignauxSec39.Count >= 64) passesSignauxPerdusSec39++;
                        else passesSignauxSec39.Add(
                            (Environment.TickCount64, e.StructureChangeType.ToString(), identiteSource));
                    }
                }
                catch { }
            };
            passesSurProprieteSec39 = (_, e) =>
            {
                try
                {
                    long tickProp = Environment.TickCount64;
                    System.Threading.Interlocked.CompareExchange(
                        ref passesPremierPropTickSec39, tickProp, 0);
                    System.Threading.Interlocked.Exchange(
                        ref passesDernierPropTickSec39, tickProp);
                    if (e.Property == System.Windows.Automation.AutomationElement.NameProperty)
                        System.Threading.Interlocked.Increment(ref passesPropNomSec39);
                    else if (e.Property == System.Windows.Automation.AutomationElement.IsEnabledProperty)
                        System.Threading.Interlocked.Increment(ref passesPropActiveSec39);
                    else if (e.Property == System.Windows.Automation.AutomationElement.IsOffscreenProperty)
                        System.Threading.Interlocked.Increment(ref passesPropHorsEcranSec39);
                    else
                        System.Threading.Interlocked.Increment(ref passesPropAutreSec39);
                }
                catch { }
            };
            // Lot 268 : ResoudreElementPassesSec39 ré-ajoutée avec le discriminant
            // (réouverture >135 µs/item déclenchée au partiel 2026-12-14 06 h 18).
            System.Windows.Automation.AutomationElement? ResoudreElementPassesSec39(string automationId)
            {
                var swResolution = Stopwatch.StartNew();
                int visites = 0;
                try
                {
                    var fenetreResolution = Window.GetWindow(ctx.Zone);
                    if (fenetreResolution == null)
                    {
                        ctx.Journal("PASSES-SEC39 résolution : fenêtre introuvable — sonde n/a, verdict inchangé");
                        return null;
                    }
                    var handleResolution = new System.Windows.Interop.WindowInteropHelper(fenetreResolution).Handle;
                    if (handleResolution == IntPtr.Zero)
                    {
                        ctx.Journal("PASSES-SEC39 résolution : handle fenêtre nul — sonde n/a, verdict inchangé");
                        return null;
                    }
                    var racineResolution = System.Windows.Automation.AutomationElement.FromHandle(handleResolution);
                    var marcheurResolution = System.Windows.Automation.TreeWalker.RawViewWalker;
                    var pileResolution = new System.Collections.Generic.Stack<System.Windows.Automation.AutomationElement>();
                    pileResolution.Push(racineResolution);
                    while (pileResolution.Count > 0)
                    {
                        if (ctx.Annulation.IsCancellationRequested)
                        {
                            ctx.Journal("PASSES-SEC39 résolution : annulation demandée — sonde n/a, verdict inchangé");
                            return null;
                        }
                        if (swResolution.ElapsedMilliseconds > 15000)
                        {
                            ctx.Journal($"PASSES-SEC39 résolution : plafond 15000 ms atteint après {visites} nœuds — sonde n/a, verdict inchangé");
                            return null;
                        }
                        var noeudResolution = pileResolution.Pop();
                        visites++;
                        if (visites % 50 == 0) ctx.Progression($"PASSES-SEC39 résolution : {visites} nœuds visités");
                        string? idNoeud = null;
                        try { idNoeud = noeudResolution.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.AutomationIdProperty) as string; } catch { }
                        if (idNoeud == automationId)
                        {
                            ctx.Journal($"PASSES-SEC39 résolution : élément {automationId} résolu par descente fenêtre élaguée en {swResolution.ElapsedMilliseconds} ms ({visites} nœuds, sans énumération des peers items)");
                            return noeudResolution;
                        }
                        bool descendreResolution = true;
                        try
                        {
                            var typeNoeud = noeudResolution.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.ControlTypeProperty) as System.Windows.Automation.ControlType;
                            if (typeNoeud == System.Windows.Automation.ControlType.ComboBox || typeNoeud == System.Windows.Automation.ControlType.List || typeNoeud == System.Windows.Automation.ControlType.DataGrid || typeNoeud == System.Windows.Automation.ControlType.Tree)
                                descendreResolution = false;
                        }
                        catch { }
                        if (!descendreResolution) continue;
                        var enfantsResolution = new System.Collections.Generic.List<System.Windows.Automation.AutomationElement>();
                        var enfantResolution = marcheurResolution.GetFirstChild(noeudResolution);
                        while (enfantResolution != null && enfantsResolution.Count < 5000)
                        {
                            enfantsResolution.Add(enfantResolution);
                            enfantResolution = marcheurResolution.GetNextSibling(enfantResolution);
                        }
                        for (int i = enfantsResolution.Count - 1; i >= 0; i--) pileResolution.Push(enfantsResolution[i]);
                    }
                    ctx.Journal($"PASSES-SEC39 résolution : élément {automationId} introuvable après {visites} nœuds en {swResolution.ElapsedMilliseconds} ms — sonde n/a, verdict inchangé");
                    return null;
                }
                catch (Exception ex)
                {
                    ctx.Journal($"PASSES-SEC39 résolution : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — sonde n/a, verdict inchangé");
                    return null;
                }
            }
            // PASSES n'est PLUS abonné pendant les 4 segments
            // jugés. Le discriminant bras alternés du lot 264
            // a prouvé le confondant au seuil pré-enregistré
            // (ratio 1,85 : SANS ~6 372 ms, AVEC 11 760 ms,
            // PROPRIÉTÉ-SEULE 12 006 ms déclencheur, bras
            // 50 000 items) : abonner notre propre compteur
            // Subtree gonflait la durée jugée d'environ x1,85
            // sous auditeur réel. Aucun handler n'est donc
            // branché ici (passesActifsSec39 reste faux,
            // comptes événements n/a par segment) ; les
            // deltas diag librairie et le coût auditeur
            // restent journalisés par segment sans abonnement,
            // et la mesure PASSES complète vit hors chemin
            // jugé dans le discriminant bras alternés ci-dessous
            // (temps journal-seul exclu), qui ré-abonne ses
            // propres compteurs sur des combos frais. Jugée
            // attendue ~84 525 -> ~46 000-51 000 ms sous
            // auditeur (restera Lent : plafond « sans
            // auditeur » documenté, aucun plafond touché).
            // Aucune assertion, aucune opération jugée changée.
            ctx.Journal("PASSES-SEC39 compteur non abonné pendant les segments jugés (lot 265, confondant prouvé ratio 1,85) : comptes événements n/a, deltas diag + coût auditeur journalisés, mesure PASSES hors jugée au discriminant bras alternés (temps exclu).");

            // (b) Sources hostiles : matérialisation bornée, pas de gel.
            ctx.Etape("Source IList Count=int.MaxValue");
            ctx.Journal($"SEC-39 : IsDropDownOpen={combo.IsDropDownOpen} avant pose source énorme (focus champ d'édition).");
            JournaliserEtatListeSec(ctx, combo, "avant pose source énorme");
            PiegePortesUia.JournaliserCoutAuditeur(ctx,
                "SEC-39 avant source énorme", 100000, -1);
            var avantPassesSourceEnorme = InstantanePassesSec39();
            var chronoPassesSourceEnorme = Stopwatch.StartNew();
            long msEnorme = ctx.Chronometrer("ComboBox source IList Count=int.MaxValue",
                () => combo.ItemsSource = new ListeEnorme());
            ctx.Journal($"SEC-39 : pose source énorme terminée, IsDropDownOpen={combo.IsDropDownOpen}.");
            // Pièges SEC-39 (mandat maximal 2026-12-06, équipe
            // T1, famille VAL-08) : pompe décomposée DataBind /
            // Render / Background + état de la liste interne —
            // même discrimination que VAL-08 (c / a-b-e / d).
            JournaliserEtatListeSec(ctx, combo, "après pose source énorme, avant pompes");
            await ctx.ChronometrerAsync("Pompe DataBind source énorme (SEC-39)", async () =>
            {
                await ctx.Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.DataBind);
            });
            JournaliserEtatListeSec(ctx, combo, "après pompe DataBind");
            await ctx.ChronometrerAsync("Pompe Render source énorme (SEC-39)", async () =>
            {
                await ctx.Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
            });
            JournaliserEtatListeSec(ctx, combo, "après pompe Render");
            await ctx.PomperAvecCompteursF50000Async("Pompe après source énorme");
            JournaliserEtatListeSec(ctx, combo, "après pompe Background");
            chronoPassesSourceEnorme.Stop();
            JournaliserPassesSec39("source énorme", chronoPassesSourceEnorme.ElapsedMilliseconds, avantPassesSourceEnorme);
            ctx.Verifier(msEnorme < 10000, $"Source énorme : matérialisation trop lente ({msEnorme} ms), plafond absent ?");
            ctx.Etape("SelectedIndex = 99999 (dernier borné)");
            var avantPassesSelection99999 = InstantanePassesSec39();
            var chronoPassesSelection99999 = Stopwatch.StartNew();
            combo.SelectedIndex = 99999;
            await ctx.PomperAvecCompteursF50000Async("Pompe après SelectedIndex 99999");
            chronoPassesSelection99999.Stop();
            JournaliserPassesSec39("SelectedIndex 99999", chronoPassesSelection99999.ElapsedMilliseconds, avantPassesSelection99999);
            ctx.CompterConteneursF50000(combo, "SEC-39 après SelectedIndex 99999");
            ctx.VerifierEgal("item-99999", combo.SelectedItem as string,
                "Source énorme : sélection cohérente au dernier item borné");

            ctx.Etape("Source énumérateur infini");
            var avantPassesSourceInfinie = InstantanePassesSec39();
            var chronoPassesSourceInfinie = Stopwatch.StartNew();
            long msInfinie = ctx.Chronometrer("ComboBox source énumérateur infini",
                () => combo.ItemsSource = new SourceInfinie());
            await ctx.PomperSurveilleAsync("Pompe après source infinie");
            chronoPassesSourceInfinie.Stop();
            JournaliserPassesSec39("source infinie", chronoPassesSourceInfinie.ElapsedMilliseconds, avantPassesSourceInfinie);
            ctx.Verifier(msInfinie < 10000, $"Source infinie : matérialisation trop lente ({msInfinie} ms), plafond absent ?");
            ctx.Etape("SelectedIndex = 0 (source infinie)");
            var avantPassesSelection0 = InstantanePassesSec39();
            var chronoPassesSelection0 = Stopwatch.StartNew();
            combo.SelectedIndex = 0;
            await ctx.PomperSurveilleAsync("Pompe après SelectedIndex 0");
            chronoPassesSelection0.Stop();
            JournaliserPassesSec39("SelectedIndex 0", chronoPassesSelection0.ElapsedMilliseconds, avantPassesSelection0);
            try
            {
                if (passesElementSec39 != null && passesSurStructureSec39 != null)
                    System.Windows.Automation.Automation.RemoveStructureChangedEventHandler(passesElementSec39, passesSurStructureSec39);
                if (passesElementSec39 != null && passesSurProprieteSec39 != null)
                    System.Windows.Automation.Automation.RemoveAutomationPropertyChangedEventHandler(passesElementSec39, passesSurProprieteSec39);
            }
            catch { }
            passesElementSec39 = null;
            if (passesActifsSec39) ctx.Journal("PASSES-SEC39 compteur débranché après les 4 segments.");
            else ctx.Journal("PASSES-SEC39 aucun compteur à débrancher après les 4 segments (lot 265).");
            ctx.VerifierEgal("infini-0", combo.SelectedItem as string,
                "Source infinie : premier item sélectionnable après bornage");
            ctx.Journal($"Matérialisation bornée : énorme {msEnorme} ms, infinie {msInfinie} ms.");
            // Discriminant PASSES (lot 264, retiré au lot
            // 266 preuve fermée, RÉ-AJOUTÉ au lot 268 :
            // réouverture écrite déclenchée au partiel
            // local 2026-12-14 06 h 18, segments jugés
            // 142-148 µs/item sur 4/4 segments, au-dessus
            // du seuil ~135, compteur PASSES déjà sorti
            // du chemin jugé depuis le lot 265 — l'excès
            // ne peut donc pas être notre abonnement
            // pendant les segments jugés. Question du
            // lot 268 : régime auditeur/client général
            // ce jour-là (bras SANS frais aussi
            // ~142-148) ou état du combo jugé /
            // accumulation dans le scénario (bras SANS
            // frais revenu ~110-116 pendant que les
            // jugés restent 142-148). PERTURBATION
            // PROPRE du discriminant, notée dans les
            // lectures : les bras AVEC/PROPRIETE/
            // STRUCTURE abonent leur propre compteur
            // Subtree et gonflent leur segment (ratio
            // historique AVEC/SANS 1,85) — ne jamais
            // comparer un bras abonné aux segments
            // jugés non abonnés ; seul le bras SANS est
            // comparable aux jugés. Journal-seul, hors
            // jugée, temps exclu, verdict inchangé.
            // Historique lot 264 : le journal local du
            // 2026-12-13
            // 16 h 21 tranche déjà une partie du dossier
            // coûts. COUT-AUDITEUR : 26 672 auditeurs
            // EventMap à SEC-39 (segments jugés 21 414-
            // 21 760 ms = 214-218 µs/item, DiagEnfants
            // +100 001 par segment) contre 27 190 à VAL-08
            // (pose 50 000 jugée 6 062 ms = 121 µs/item) :
            // l'accumulation d'auditeurs est réelle, mais
            // le coût/item ne croît PAS avec elle (+1,9 %
            // d'auditeurs, -44 % de µs/item entre les deux
            // scénarios) — la branche pré-enregistrée
            // « milliers ET croissant » du lot 263 n'est
            // pas atteinte, et l'excès ×2 de SEC-39 n'est
            // pas expliqué par le nombre d'auditeurs.
            // Témoin déjà dans ce journal : le F50000
            // ci-dessus pose 100 000 items sur un combo
            // frais SANS compteur PASSES abonné, mêmes
            // auditeurs, minutes après les segments jugés :
            // pompe Render ~11,8 s = ~118 µs/item, un seul
            // quantum, comme VAL-08. Différence restante
            // entre segments jugés SEC-39 et ce témoin :
            // le compteur PASSES lui-même, abonné
            // TreeScope.Subtree (structure + propriété)
            // pendant les 4 segments jugés, absent au
            // 18 h 11 (~107 µs/item) et absent à VAL-08.
            // Le handler est O(1) (tick + Interlocked) :
            // le suspect n'est pas son corps, c'est
            // l'abonnement client UIA supplémentaire —
            // livraison de ~300 000 PropertyChanged et/ou
            // relecture des enfants déclenchée côté client
            // par l'abonnement structure. Discriminant :
            // bras alternés sur combos frais, même source
            // bénigne de 50 000 items, pose + pompe Render
            // + pompe Background chronométrées (même
            // segment que la pose jugée VAL-08) :
            // 1 SANS abonnement, 2 AVEC les deux
            // abonnements Subtree (réplique PASSES,
            // handler O(1) identique, identité de source
            // non relue : écart borné à 1 signal/segment),
            // 3 SANS (alternance = contrôle de dérive),
            // 4 STRUCTURE seule, 5 PROPRIÉTÉ seule
            // (attribution du déclencheur). Lectures
            // pré-enregistrées journalisées avant les bras ;
            // porte auditeur préexistant (CI sans auditeur :
            // aucun bras, aucun coût, NON JUGÉ) ; budget
            // 90 s vérifié entre bras (abandon journalisé,
            // contraste principal 1-3 d'abord) ; temps
            // exclu de la jugée, aucune assertion, aucun
            // plafond, segments jugés inchangés.
            ctx.Journal("DISCRIMINANT-PASSES seuils pré-enregistrés (lot 268, réouverture segments jugés 142-148 µs/item > ~135 au partiel 06 h 18, compteur déjà hors jugée ; perturbation propre : bras abonnés gonflés par leur propre abonnement, seul SANS comparable aux jugés) : bras SANS frais ~142-148 µs/item => régime auditeur/client général ce jour-là, pas un état du combo jugé ; bras SANS frais ~110-116 et jugés 142-148 => état du combo jugé ou accumulation dans le scénario, maillon à nommer avant classement ; AVEC/SANS >= 1,5 => confondant PASSES reconfirmé (perturbation propre du discriminant, pas la librairie) ; ratio 0,85-1,15 => PASSES réfuté ce jour-là ; STRUCTURE seule ~ AVEC et PROPRIÉTÉ seule ~ SANS => déclencheur structure ; inverse => livraison PropertyChanged ; les deux intermédiaires => additif. Historique lot 264 : bras frais 50000 items pose+pompes, µs/item ; AVEC-les-deux / moyenne SANS >= 1,5 et SANS ~100-135 µs/item => confondant PASSES prouvé, les segments jugés SEC-39 sont gonflés par l'instrument (pas la librairie), correctif = sortir le compteur du chemin jugé (décision à appliquer après preuve, non appliquée ici) ; ratio 0,85-1,15 => PASSES réfuté, l'excès SEC-39 vient de l'état du combo jugé ou du client externe, discriminant suivant = type de mutation sur combo déjà matérialisé ; SANS aussi ~200+ µs/item => état auditeur/processus à cet instant, écart VAL-08 à réattribuer ; STRUCTURE seule ~ AVEC et PROPRIÉTÉ seule ~ SANS => déclencheur = abonnement structure (relecture enfants client) ; inverse => livraison PropertyChanged ; les deux intermédiaires => additif. DiagEnfants +~50001 sur un bras = relecture client complète sur ce bras.");
            var chronoDiscSec39 = Stopwatch.StartNew();
            try
            {
                bool auditeurStructureDiscSec39 = System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged);
                bool auditeurProprieteDiscSec39 = System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged);
                if (!auditeurStructureDiscSec39 || !auditeurProprieteDiscSec39)
                {
                    ctx.Journal($"DISCRIMINANT-PASSES non jugé : auditeurs préexistants structure={auditeurStructureDiscSec39} propriété={auditeurProprieteDiscSec39} (porte fermée, aucun bras, chemin jugé inchangé).");
                }
                else
                {
                    var sourceDiscSec39 = Enumerable.Range(0, 50000).Select(i => "item-" + i).ToList();
                    var resultatsDiscSec39 = new System.Collections.Generic.List<(string Etiquette, long SegmentMs)>();
                    async Task BrasDiscSec39(string etiquette, bool abonnerStructure, bool abonnerPropriete)
                    {
                        ctx.Progression($"DISCRIMINANT-PASSES bras {etiquette}");
                        long compteurStructureDisc = 0, compteurProprieteDisc = 0;
                        System.Windows.Automation.StructureChangedEventHandler surStructureDisc = (_, _) =>
                        {
                            try { System.Threading.Interlocked.Increment(ref compteurStructureDisc); }
                            catch { }
                        };
                        System.Windows.Automation.AutomationPropertyChangedEventHandler surProprieteDisc = (_, _) =>
                        {
                            try
                            {
                                System.Threading.Interlocked.Increment(ref compteurProprieteDisc);
                            }
                            catch { }
                        };
                        var comboDisc = new ComboBoxCustom { Width = 280 };
                        System.Windows.Automation.AutomationProperties.SetAutomationId(comboDisc, "SEC39-DISCRIMINANT-" + etiquette);
                        ctx.Zone.Children.Add(comboDisc);
                        System.Windows.Automation.AutomationElement? elementDisc = null;
                        try
                        {
                            await ctx.PomperAsync();
                            if (abonnerStructure || abonnerPropriete)
                            {
                                elementDisc = ResoudreElementPassesSec39("SEC39-DISCRIMINANT-" + etiquette);
                                if (elementDisc == null)
                                {
                                    ctx.Journal($"DISCRIMINANT-PASSES [{etiquette}] élément non résolu, bras sauté (verdict inchangé).");
                                    return;
                                }
                                if (abonnerStructure)
                                    System.Windows.Automation.Automation.AddStructureChangedEventHandler(elementDisc, System.Windows.Automation.TreeScope.Subtree, surStructureDisc);
                                if (abonnerPropriete)
                                    System.Windows.Automation.Automation.AddAutomationPropertyChangedEventHandler(elementDisc, System.Windows.Automation.TreeScope.Subtree, surProprieteDisc,
                                        System.Windows.Automation.AutomationElement.NameProperty,
                                        System.Windows.Automation.AutomationElement.IsEnabledProperty,
                                        System.Windows.Automation.AutomationElement.IsOffscreenProperty);
                            }
                            compteurStructureDisc = 0;
                            compteurProprieteDisc = 0;
                            (long marchesAvantDisc, long enfantsAvantDisc) = LireDiagPassesSec39();
                            var chronoSegmentDisc = Stopwatch.StartNew();
                            comboDisc.ItemsSource = sourceDiscSec39;
                            long msPoseDisc = chronoSegmentDisc.ElapsedMilliseconds;
                            await ctx.Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
                            long msRenderDisc = chronoSegmentDisc.ElapsedMilliseconds - msPoseDisc;
                            await ctx.PomperAsync();
                            chronoSegmentDisc.Stop();
                            long segmentDiscMs = chronoSegmentDisc.ElapsedMilliseconds;
                            (long marchesApresDisc, long enfantsApresDisc) = LireDiagPassesSec39();
                            resultatsDiscSec39.Add((etiquette, segmentDiscMs));
                            ctx.Journal($"DISCRIMINANT-PASSES [{etiquette}] segment pose+pompes={segmentDiscMs} ms (pose sync {msPoseDisc} ms, pompe Render {msRenderDisc} ms, pompe Background {segmentDiscMs - msPoseDisc - msRenderDisc} ms) = {segmentDiscMs * 1000.0 / 50000:0.0} µs/item ; événements reçus structure={System.Threading.Interlocked.Read(ref compteurStructureDisc)} propriété={System.Threading.Interlocked.Read(ref compteurProprieteDisc)} ; DiagMarchesGetChildrenUIA +{marchesApresDisc - marchesAvantDisc}, DiagEnfantsMaterialisesUIA +{enfantsApresDisc - enfantsAvantDisc}");
                            PiegePortesUia.JournaliserCoutAuditeur(ctx,
                                $"SEC-39 discriminant {etiquette}", 50000, segmentDiscMs);
                        }
                        finally
                        {
                            try
                            {
                                if (elementDisc != null && abonnerStructure)
                                    System.Windows.Automation.Automation.RemoveStructureChangedEventHandler(elementDisc, surStructureDisc);
                            }
                            catch { }
                            try
                            {
                                if (elementDisc != null && abonnerPropriete)
                                    System.Windows.Automation.Automation.RemoveAutomationPropertyChangedEventHandler(elementDisc, surProprieteDisc);
                            }
                            catch { }
                            ctx.Zone.Children.Remove(comboDisc);
                            var chronoRetraitDisc = Stopwatch.StartNew();
                            await ctx.PomperAsync();
                            chronoRetraitDisc.Stop();
                            ctx.Journal($"DISCRIMINANT-PASSES [{etiquette}] retrait + pompe : {chronoRetraitDisc.ElapsedMilliseconds} ms (hors segment, dans le temps exclu).");
                        }
                    }
                    await BrasDiscSec39("1-SANS", false, false);
                    if (chronoDiscSec39.ElapsedMilliseconds <= 90000)
                        await BrasDiscSec39("2-AVEC-LES-DEUX", true, true);
                    else
                        ctx.Journal("DISCRIMINANT-PASSES abandon avant bras 2 : budget 90000 ms dépassé (journal-seul, sans effet sur le verdict).");
                    if (chronoDiscSec39.ElapsedMilliseconds <= 90000)
                        await BrasDiscSec39("3-SANS", false, false);
                    else
                        ctx.Journal("DISCRIMINANT-PASSES abandon avant bras 3 : budget 90000 ms dépassé (journal-seul, sans effet sur le verdict).");
                    if (chronoDiscSec39.ElapsedMilliseconds <= 90000)
                        await BrasDiscSec39("4-STRUCTURE-SEULE", true, false);
                    else
                        ctx.Journal("DISCRIMINANT-PASSES abandon avant bras 4 : budget 90000 ms dépassé (journal-seul, sans effet sur le verdict).");
                    if (chronoDiscSec39.ElapsedMilliseconds <= 90000)
                        await BrasDiscSec39("5-PROPRIETE-SEULE", false, true);
                    else
                        ctx.Journal("DISCRIMINANT-PASSES abandon avant bras 5 : budget 90000 ms dépassé (journal-seul, sans effet sur le verdict).");
                    long MsBrasDisc(string etiquette)
                    {
                        foreach ((string e, long ms) in resultatsDiscSec39)
                            if (e == etiquette) return ms;
                        return -1;
                    }
                    long msSans1Disc = MsBrasDisc("1-SANS");
                    long msAvecDisc = MsBrasDisc("2-AVEC-LES-DEUX");
                    long msSans3Disc = MsBrasDisc("3-SANS");
                    long msStructureDisc = MsBrasDisc("4-STRUCTURE-SEULE");
                    long msProprieteDisc = MsBrasDisc("5-PROPRIETE-SEULE");
                    if (msSans1Disc > 0 && msAvecDisc > 0 && msSans3Disc > 0)
                    {
                        double sansRefDisc = (msSans1Disc + msSans3Disc) / 2.0;
                        string lectureDisc = msAvecDisc / sansRefDisc >= 1.5
                            ? "confondant PASSES reconfirmé au seuil pré-enregistré (perturbation propre du discriminant ; compteur déjà sorti du chemin jugé au lot 265, excès des jugés 142-148 à lire sur le bras SANS)"
                            : msAvecDisc / sansRefDisc <= 1.15
                                ? "PASSES réfuté au seuil pré-enregistré (excès = état combo jugé ou client externe)"
                                : "non tranché entre les seuils pré-enregistrés, journal suivant";
                        ctx.Journal($"DISCRIMINANT-PASSES synthèse : SANS 1={msSans1Disc} ms, AVEC-LES-DEUX={msAvecDisc} ms, SANS 3={msSans3Disc} ms, STRUCTURE-SEULE={(msStructureDisc < 0 ? "n/a" : msStructureDisc + " ms")}, PROPRIETE-SEULE={(msProprieteDisc < 0 ? "n/a" : msProprieteDisc + " ms")} ; référence SANS moyenne={sansRefDisc:0} ms ({sansRefDisc * 1000.0 / 50000:0.0} µs/item) ; ratio AVEC/SANS={msAvecDisc / sansRefDisc:0.00} ; lecture pré-enregistrée : {lectureDisc}.");
                    }
                    else
                    {
                        ctx.Journal("DISCRIMINANT-PASSES synthèse n/a : contraste principal 1-3 incomplet (bras sauté ou budget), aucun verdict tiré.");
                    }
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception exDiscSec39)
            {
                ctx.Journal($"DISCRIMINANT-PASSES échec instrument ({exDiscSec39.GetType().Name} : {exDiscSec39.Message}) — verdict du scénario inchangé.");
            }
            chronoDiscSec39.Stop();
            ctx.ExclureTempsJournalSeul(chronoDiscSec39.ElapsedMilliseconds, "DISCRIMINANT-PASSES SEC-39 (bras alternés)");
        }
        finally
        {
            try
            {
                if (passesElementSec39 != null && passesSurStructureSec39 != null)
                    System.Windows.Automation.Automation.RemoveStructureChangedEventHandler(passesElementSec39, passesSurStructureSec39);
            }
            catch { }
            try
            {
                if (passesElementSec39 != null && passesSurProprieteSec39 != null)
                    System.Windows.Automation.Automation.RemoveAutomationPropertyChangedEventHandler(passesElementSec39, passesSurProprieteSec39);
            }
            catch { }
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
    }
}
