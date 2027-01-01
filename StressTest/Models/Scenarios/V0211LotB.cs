using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

namespace StressTest.Models.Scenarios;

// =====================================================================
// v0.2.11 lot B — DoS par entrées hostiles (audit sécurité
// 2027-01-01, rapports 03-entrees-hostiles + 05-fichiers-clipboard).
// SEC-51 format numérique/composite amplificateur (F01),
// SEC-52 pile de groupes RTF (F02), SEC-53 DragOver présence
// seule (F03), SEC-54 Markdown quadratique (F04),
// SEC-55 StyledText fusion + police URI (F05/F06),
// SEC-56 MinWidth extrême (F07), SEC-57 bulles Slider/Range +
// ApplyFontFamily URI (F01/F06).
// =====================================================================

public sealed class Sec41FormatAmplificateur : ScenarioBase
{
    public override string Id => "SEC-51";
    public override string Groupe => "Sécurité";
    public override string Titre => "Format amplificateur : précision/alignement géants refusés, repli brut borné";
    public override string Controle => "NumericUpDownCustom, ListBoxCustom, ExpanderCustom, CardCustom, ScrollViewerCustom";
    public override string Description =>
        "« F100000000 » (10 caractères) produisait 100 M de caractères par synchronisation ; " +
        "« {0,-100000000} » en ItemStringFormat autant par item, dès Measure. Précision et " +
        "alignement sont bornés (1000), la sortie affichée tronquée (4096), les formats " +
        "composites amplificateurs deviennent null en valeur effective (texte brut). " +
        "Formats légitimes inchangés.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var numerique = new NumericUpDownCustom { Width = 220, Value = 1.5, Format = "F100000000" };
        var liste = new ListBoxCustom
        {
            Width = 300, Height = 160,
            ItemsSource = Enumerable.Range(0, 100).Select(i => (double)i).ToList(),
            ItemStringFormat = "{0,-100000000}",
        };
        var expander = new ExpanderCustom { Header = 1.5, HeaderStringFormat = "{0:F100000000}" };
        var carte = new CardCustom { Content = 1.5, ContentStringFormat = "{0,-100000000}" };
        var defilement = new ScrollViewerCustom { Content = 1.5, ContentStringFormat = "{0:F100000000}", Height = 80 };
        panneau.Children.Add(numerique);
        panneau.Children.Add(liste);
        panneau.Children.Add(expander);
        panneau.Children.Add(carte);
        panneau.Children.Add(defilement);
        ctx.Zone.Children.Add(panneau);
        var chrono = Stopwatch.StartNew();
        await ctx.PomperAsync();
        panneau.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        await ctx.PomperAsync();
        chrono.Stop();
        ctx.Journal($"SEC-51 : pose + mesure {chrono.ElapsedMilliseconds} ms, " +
            $"ItemStringFormat effectif={(liste.ItemStringFormat == null ? "null" : liste.ItemStringFormat)}, " +
            $"HeaderStringFormat={(expander.HeaderStringFormat == null ? "null" : expander.HeaderStringFormat)}, " +
            $"ContentStringFormat carte={(carte.ContentStringFormat == null ? "null" : carte.ContentStringFormat)}, " +
            $"scroll={(defilement.ContentStringFormat == null ? "null" : defilement.ContentStringFormat)}");
        ctx.Verifier(chrono.ElapsedMilliseconds < 10000,
            $"SEC-51 : {chrono.ElapsedMilliseconds} ms, attendu borné (aucune amplification)");
        ctx.Verifier(liste.ItemStringFormat == null,
            "SEC-51 : ItemStringFormat amplificateur non neutralisé en valeur effective");
        ctx.Verifier(expander.HeaderStringFormat == null,
            "SEC-51 : HeaderStringFormat amplificateur non neutralisé");
        ctx.Verifier(carte.ContentStringFormat == null && defilement.ContentStringFormat == null,
            "SEC-51 : ContentStringFormat amplificateur non neutralisé");
        Controls.TextBox? boite = SecAide.TrouverEnfant<Controls.TextBox>(numerique);
        ctx.Verifier(boite != null, "SEC-51 : TextBox interne du NumericUpDown introuvable");
        ctx.Journal($"SEC-51 : Numeric affiché « {boite!.Text} » ({boite.Text.Length} caractères)");
        ctx.Verifier(boite.Text.Length < 100,
            $"SEC-51 : affichage Numeric de {boite.Text.Length} caractères, attendu repli nombre brut");

        // Formats légitimes inchangés.
        numerique.Format = "0.00";
        numerique.Value = 9.99;
        liste.ItemStringFormat = "{0,-10}";
        await ctx.PomperAsync();
        ctx.Verifier(boite.Text.Contains("9") && boite.Text.Length <= 6,
            $"SEC-51 : format légitime 0.00 cassé, affiché « {boite.Text} »");
        ctx.Verifier(liste.ItemStringFormat == "{0,-10}",
            "SEC-51 : ItemStringFormat légitime modifié");
    }
}

public sealed class Sec42RtfPileProfonde : ScenarioBase
{
    public override string Id => "SEC-52";
    public override string Groupe => "Sécurité";
    public override string Titre => "RTF à groupes profondément imbriqués : refusé, repli texte, RTF légitime accepté";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Un RTF de 1 000 000 d'accolades ouvrantes empilait 1 000 000 d'objets groupe au " +
        "collage par défaut. Profondeur bornée à 512 : RTF refusé, repli sur le texte " +
        "Unicode du même presse-papiers. Un RTF réel (gras) colle toujours.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            var (rtb, interne) = await SecEAide.CreerAsync(ctx, "");
            string rtfProfond = "{\\rtf1\\ansi " + new string('{', 1_000_000) + "}";
            var donnees = new DataObject();
            donnees.SetData(DataFormats.Rtf, rtfProfond);
            donnees.SetData(DataFormats.UnicodeText, "repli-texte");
            await SecEAide.PoserPressePapiersAsync(ctx, donnees);
            var chrono = Stopwatch.StartNew();
            interne.Paste();
            await ctx.PomperAsync();
            chrono.Stop();
            string texte = SecEAide.TexteNormalise(rtb);
            ctx.Journal($"SEC-52 : collage RTF profond {chrono.ElapsedMilliseconds} ms, texte « {texte} »");
            ctx.Verifier(chrono.ElapsedMilliseconds < 10000,
                $"SEC-52 : {chrono.ElapsedMilliseconds} ms, attendu refus rapide");
            ctx.Verifier(texte.Contains("repli-texte"),
                "SEC-52 : repli texte absent après refus du RTF profond");
            ctx.Verifier(!texte.Contains("{{"),
                "SEC-52 : accolades du RTF profond insérées");

            // RTF légitime toujours accepté.
            var donneesGras = new DataObject();
            donneesGras.SetData(DataFormats.Rtf, SecEAide.RtfGras("gras-rtf"));
            await SecEAide.PoserPressePapiersAsync(ctx, donneesGras);
            interne.CaretPosition = interne.Document.ContentEnd;
            interne.Paste();
            await ctx.PomperAsync();
            ctx.Verifier(SecEAide.TexteNormalise(rtb).Contains("gras-rtf"),
                "SEC-52 : RTF légitime refusé après le plafond de profondeur");
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
    }
}

public sealed class Sec43DragOverPresenceSeule : ScenarioBase
{
    public override string Id => "SEC-53";
    public override string Groupe => "Sécurité";
    public override string Titre => "DragOver : présence des formats seulement, aucun GetData au survol";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "La sonde de survol matérialisait texte/RTF/bitmap/XAML et relançait trois " +
        "balayages RTF complets à chaque mouvement de souris. 100 PreviewDragOver sur " +
        "un IDataObject factice comptant les lectures : 0 GetData, curseur provisoire " +
        "déposable ; XAML seul (sans opt-in) toujours refusé au survol.";

    // IDataObject factice : compte les matérialisations.
    private sealed class ObjetCompteur : IDataObject
    {
        internal int Lectures;
        private readonly string[] _formats;
        internal ObjetCompteur(params string[] formats) => _formats = formats;
        public object? GetData(string format) { Lectures++; return new string('x', 1000); }
        public object? GetData(Type format) { Lectures++; return null; }
        public object? GetData(string format, bool autoConvert) { Lectures++; return new string('x', 1000); }
        public bool GetDataPresent(string format) => _formats.Contains(format);
        public bool GetDataPresent(Type format) => false;
        public bool GetDataPresent(string format, bool autoConvert) => _formats.Contains(format);
        public string[] GetFormats() => _formats;
        public string[] GetFormats(bool autoConvert) => _formats;
        public void SetData(object data) { }
        public void SetData(string format, object data) { }
        public void SetData(Type format, object data) { }
        public void SetData(string format, object data, bool autoConvert) { }
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var (_, interne) = await SecEAide.CreerAsync(ctx, "texte");
        var objet = new ObjetCompteur(DataFormats.Rtf, DataFormats.UnicodeText);
        var chrono = Stopwatch.StartNew();
        DragEventArgs? dernier = null;
        for (int i = 0; i < 100; i++)
        {
            dernier = SecEAide.LeverDepot(interne, DragDrop.PreviewDragOverEvent,
                objet, new Point(10, 10));
        }
        chrono.Stop();
        ctx.Journal($"SEC-53 : 100 DragOver en {chrono.ElapsedMilliseconds} ms, " +
            $"GetData={objet.Lectures}, Effects={dernier!.Effects}");
        ctx.Verifier(objet.Lectures == 0,
            $"SEC-53 : {objet.Lectures} GetData au survol, attendu 0 (présence seule)");
        ctx.Verifier(dernier.Effects != DragDropEffects.None,
            "SEC-53 : curseur refusé au survol pour RTF+texte présents (provisoire déposable attendu)");

        var objetXaml = new ObjetCompteur(DataFormats.Xaml);
        DragEventArgs survolXaml = SecEAide.LeverDepot(interne,
            DragDrop.PreviewDragOverEvent, objetXaml, new Point(10, 10));
        ctx.Verifier(survolXaml.Effects == DragDropEffects.None && survolXaml.Handled,
            "SEC-53 : XAML seul non refusé au survol sans AllowXamlPaste");
        ctx.Verifier(objetXaml.Lectures == 0,
            $"SEC-53 : {objetXaml.Lectures} GetData sur XAML au survol, attendu 0");
    }
}

public sealed class Sec44MarkdownQuadratique : ScenarioBase
{
    public override string Id => "SEC-54";
    public override string Groupe => "Sécurité";
    public override string Titre => "Markdown : recherches de fermeture linéaires sur entrées hostiles";
    public override string Controle => "MarkdownParser, RichTextBoxCustom";
    public override string Description =>
        "Trois recherches quadratiques : suites d'accents graves de longueurs toutes " +
        "distinctes, « * » suivi de « [a » répété sans ']', « ![a](x » répété sans ')'. " +
        "Caches (suites précalculées, prochain ')', échec de saut de lien) : chaque " +
        "entrée hostile parse en temps borné, le Markdown légitime est inchangé.";

    public override Task ExecuterAsync(ContexteScenario ctx)
    {
        var accents = new StringBuilder();
        for (int n = 1; n <= 700; n++)
            accents.Append(new string('`', n)).Append('a');
        (string Nom, string Entree)[] hostiles =
        {
            ("accents distincts", accents.ToString()),
            ("emphase + crochets", "*" + string.Concat(Enumerable.Repeat("[a", 100_000))),
            ("images sans )", string.Concat(Enumerable.Repeat("![a](x", 50_000))),
            ("liens sans ]", "*" + string.Concat(Enumerable.Repeat("[a](https://exemple.com", 20_000))),
        };
        foreach ((string nom, string entree) in hostiles)
        {
            var chrono = Stopwatch.StartNew();
            MarkdownDocument doc = MarkdownParser.Parse(entree);
            chrono.Stop();
            ctx.Journal($"SEC-54 {nom} : {entree.Length} caractères parsés en " +
                $"{chrono.ElapsedMilliseconds} ms, {doc.Blocks.Count} bloc(s)");
            ctx.Verifier(chrono.ElapsedMilliseconds < 5000,
                $"SEC-54 {nom} : {chrono.ElapsedMilliseconds} ms, attendu linéaire borné");
            ctx.Verifier(doc.Blocks.Count > 0, $"SEC-54 {nom} : aucun bloc produit");
        }

        MarkdownDocument legitime = MarkdownParser.Parse(
            "`code` [lien](https://exemple.com) *ital* ![alt](https://exemple.com/i.png) **gras `x` y**");
        string texte = string.Concat(legitime.Blocks.OfType<ParagraphBlock>()
            .SelectMany(b => b.Inlines).Select(TexteInline));
        ctx.Journal($"SEC-54 légitime : « {texte} »");
        ctx.Verifier(texte.Contains("code") && texte.Contains("lien")
            && texte.Contains("ital") && texte.Contains("alt") && texte.Contains("gras"),
            "SEC-54 : Markdown légitime altéré par les caches");
        return Task.CompletedTask;
    }

    private static string TexteInline(MarkdownInline inline) => inline switch
    {
        TextInline t => t.Text,
        CodeInline c => c.Text,
        LinkInline l => l.Text,
        BoldInline b => string.Concat(b.Inlines.Select(TexteInline)),
        ItalicInline i => string.Concat(i.Inlines.Select(TexteInline)),
        _ => string.Empty,
    };
}

public sealed class Sec45StyledTextFusionPolice : ScenarioBase
{
    public override string Id => "SEC-55";
    public override string Groupe => "Sécurité";
    public override string Titre => "StyledText : fusion de runs linéaire, [font=URI] refusé";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "« [font=Consolas]a[/font] » répété 20 000 fois fusionnait par concaténations " +
        "quadratiques ; accumulation StringBuilder, forme canonique identique. " +
        "« [font=http://…/police.ttf#X] » est refusé (balise littérale, aucune police " +
        "chargée par URI) ; « [font=Consolas] » légitime appliqué.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var (rtb, interne) = await SecEAide.CreerAsync(ctx, "");
        string hostile = string.Concat(Enumerable.Repeat("[font=Consolas]a[/font]", 20_000));
        var chrono = Stopwatch.StartNew();
        rtb.StyledText = hostile;
        await ctx.PomperAsync();
        chrono.Stop();
        string texte = SecEAide.TexteNormalise(rtb);
        ctx.Journal($"SEC-55 : pose StyledText 20 000 runs en {chrono.ElapsedMilliseconds} ms, " +
            $"texte {texte.Length} caractères");
        ctx.Verifier(chrono.ElapsedMilliseconds < 10000,
            $"SEC-55 : {chrono.ElapsedMilliseconds} ms, attendu fusion linéaire bornée");
        ctx.Verifier(texte.Length == 20_000 && texte.All(c => c == 'a'),
            $"SEC-55 : texte fusionné de {texte.Length} caractères, attendu 20 000 'a'");

        rtb.StyledText = "[font=http://127.0.0.1:9/police.ttf#X]texte[/font]";
        await ctx.PomperAsync();
        List<Run> runs = Runs(interne.Document);
        ctx.Journal("SEC-55 : polices des runs après [font=http://…] : " +
            string.Join(", ", runs.Select(r => r.FontFamily.Source)));
        ctx.Verifier(runs.All(r => !r.FontFamily.Source.Contains("http")),
            "SEC-55 : une police URI a été appliquée au rendu");
        ctx.Verifier(SecEAide.TexteNormalise(rtb).Contains("texte"),
            "SEC-55 : texte perdu après refus de la balise font URI");

        rtb.StyledText = "[font=Consolas]code[/font]";
        await ctx.PomperAsync();
        runs = Runs(interne.Document);
        ctx.Verifier(runs.Any(r => r.FontFamily.Source == "Consolas"),
            "SEC-55 : [font=Consolas] légitime non appliqué");
    }

    private static List<Run> Runs(FlowDocument document)
    {
        var runs = new List<Run>();
        void Visiter(TextElement element)
        {
            if (element is Run run) runs.Add(run);
            IEnumerable<TextElement> enfants = element switch
            {
                Paragraph p => p.Inlines.Cast<TextElement>(),
                Span s => s.Inlines.Cast<TextElement>(),
                Section sec => sec.Blocks.Cast<TextElement>(),
                _ => Enumerable.Empty<TextElement>(),
            };
            foreach (TextElement enfant in enfants) Visiter(enfant);
        }
        foreach (Block bloc in document.Blocks) Visiter(bloc);
        return runs;
    }
}

public sealed class Sec46MinWidthExtreme : ScenarioBase
{
    public override string Id => "SEC-56";
    public override string Groupe => "Sécurité";
    public override string Titre => "MinWidth extrême : DesiredSize fini plafonné, aucun crash de layout";
    public override string Controle => "TextBoxCustom, ComboBoxCustom, NumericUpDownCustom, SearchBoxCustom, AutoCompleteBoxCustom, PasswordBoxCustom, PasswordRevealCustom, ColorPickerCustom, DatePickerCustom, TimePickerCustom, RichTextBoxCustom";
    public override string Description =>
        "MinWidth=1e308 (Binding hostile), Width Auto : le DesiredSize énorme " +
        "additionné par le parent devenait +Infini (crash Measure). Valeur effective " +
        "plafonnée à 100 000 DIP, DesiredSize fini pour les 11 champs ; MinWidth " +
        "légitime (2000) inchangé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        FrameworkElement[] champs =
        {
            new TextBoxCustom(), new ComboBoxCustom(), new NumericUpDownCustom(),
            new SearchBoxCustom(), new AutoCompleteBoxCustom(), new PasswordBoxCustom(),
            new PasswordRevealCustom(), new ColorPickerCustom(), new DatePickerCustom(),
            new TimePickerCustom(), new RichTextBoxCustom(),
        };
        var panneau = new StackPanel();
        foreach (FrameworkElement champ in champs)
        {
            champ.MinWidth = 1e308;
            champ.Width = double.NaN;
            panneau.Children.Add(champ);
        }
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        await ctx.PomperAsync();
        foreach (FrameworkElement champ in champs)
        {
            ctx.Journal($"SEC-56 {champ.GetType().Name} : MinWidth effectif {champ.MinWidth}, " +
                $"DesiredSize {champ.DesiredSize.Width}x{champ.DesiredSize.Height}");
            ctx.Verifier(champ.MinWidth <= 100_000,
                $"SEC-56 {champ.GetType().Name} : MinWidth effectif {champ.MinWidth} non plafonné");
            ctx.Verifier(double.IsFinite(champ.DesiredSize.Width)
                && champ.DesiredSize.Width <= 100_100,
                $"SEC-56 {champ.GetType().Name} : DesiredSize.Width {champ.DesiredSize.Width} non borné");
        }
        ctx.Verifier(double.IsFinite(panneau.DesiredSize.Width),
            $"SEC-56 : DesiredSize du parent {panneau.DesiredSize.Width} non fini");

        var legitime = new TextBoxCustom { MinWidth = 2000 };
        ctx.Verifier(legitime.MinWidth == 2000,
            $"SEC-56 : MinWidth légitime 2000 modifié en {legitime.MinWidth}");
    }
}

public sealed class Sec47BullesEtPoliceUri : ScenarioBase
{
    public override string Id => "SEC-57";
    public override string Groupe => "Sécurité";
    public override string Titre => "Bulles Slider/Range format amplificateur + ApplyFontFamily URI refusé";
    public override string Controle => "SliderCustom, RangeSliderCustom, RichTextBoxCustom";
    public override string Description =>
        "ValueTooltipFormat « F100000000 » sans coercition produisait 100 M de " +
        "caractères à chaque drag ; précision bornée, repli valeur brute, propriété " +
        "de l'hôte intacte. ApplyFontFamily refuse les URI/chemins, accepte les " +
        "noms de famille.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var slider = new SliderCustom { Width = 260, Minimum = 0, Maximum = 10, Value = 1.5, ValueTooltip = true, ValueTooltipFormat = "F100000000" };
        var range = new RangeSliderCustom { Width = 260, Minimum = 0, Maximum = 10, ValueTooltip = true, ValueTooltipFormat = "F100000000" };
        var panneau = new StackPanel();
        panneau.Children.Add(slider);
        panneau.Children.Add(range);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        MethodInfo? bulleSlider = typeof(SliderCustom).GetMethod("FormatTooltipValue",
            BindingFlags.NonPublic | BindingFlags.Instance);
        MethodInfo? bulleRange = typeof(RangeSliderCustom).GetMethod("FormatTooltipValue",
            BindingFlags.NonPublic | BindingFlags.Instance);
        ctx.Verifier(bulleSlider != null && bulleRange != null,
            "SEC-57 : FormatTooltipValue introuvable par réflexion");
        var chrono = Stopwatch.StartNew();
        string texteSlider = (string)bulleSlider!.Invoke(slider, null)!;
        string texteRange = (string)bulleRange!.Invoke(range, new object[] { 1.5 })!;
        chrono.Stop();
        ctx.Journal($"SEC-57 : bulles « {texteSlider} » / « {texteRange} » en {chrono.ElapsedMilliseconds} ms");
        ctx.Verifier(texteSlider.Length < 100 && texteRange.Length < 100,
            "SEC-57 : bulle amplifiée non bornée");
        ctx.Verifier(slider.ValueTooltipFormat == "F100000000",
            "SEC-57 : propriété de l'hôte modifiée (design law : affichage seul borné)");

        slider.ValueTooltipFormat = "0.00";
        string legitime = (string)bulleSlider.Invoke(slider, null)!;
        ctx.Verifier(legitime == "1.50",
            $"SEC-57 : format légitime 0.00 cassé, bulle « {legitime} »");

        var (rtb, interne) = await SecEAide.CreerAsync(ctx, "texte");
        interne.SelectAll();
        ctx.Verifier(!rtb.ApplyFontFamily("http://127.0.0.1:9/police.ttf#X"),
            "SEC-57 : ApplyFontFamily a accepté une URI http");
        ctx.Verifier(!rtb.ApplyFontFamily("pack://application:,,,/polices.ttf#X"),
            "SEC-57 : ApplyFontFamily a accepté une URI pack");
        ctx.Verifier(!rtb.ApplyFontFamily(@"C:\polices\pirate.ttf"),
            "SEC-57 : ApplyFontFamily a accepté un chemin local");
        ctx.Verifier(rtb.ApplyFontFamily("Consolas"),
            "SEC-57 : ApplyFontFamily a refusé Consolas légitime");
    }
}
