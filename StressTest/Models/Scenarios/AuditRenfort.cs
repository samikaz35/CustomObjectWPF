using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — renfort d'audit exhaustif (2026-12-05) : couverture
// des correctifs appliqués par les équipes d'audit (DisplayMemberPath
// gardé ListBox/TabControl, Slider Ticks/IsDirectionReversed/bornes
// extrêmes, focus Pagination, groupe logique RadioButton, Equals
// hostile Segmented, Count hostile et UIA ComboBox, badge NaN,
// budget Markdown, plafond mot de passe 65 536, clavier calendrier).
//
// Le harnais ne s'exécute que sous Windows : ces scénarios sont
// prouvés ici par compilation + relecture ; le run de Samuel est
// la preuve d'exécution. Assertions déterministes : mécanismes
// internes invoqués par réflexion ou par événements levés, jamais
// de dépendance au curseur réel.
// =====================================================================

/// <summary>
/// IDictionary hostile : énumération, Contains, indexeur, Keys et
/// Values lèvent. Le mécanisme natif DisplayMemberPath énumère les
/// items dictionnaires sans garde (L2A-02) ; la résolution gardée
/// doit rendre un texte vide sans lever.
/// </summary>
// IFormattable hostile (balayage démarrage 2026-12-06) :
// ToString(format) lève autre chose qu'une FormatException —
// le convertisseur gardé doit retomber sur le texte brut.
internal sealed class FormattableHostileAudit : IFormattable
{
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        throw new InvalidOperationException("format hostile");
    public override string ToString() => "formattable-hostile";
}

internal sealed class DicoHostileAudit : IDictionary
{
    public object? this[object key]
    {
        get => throw new InvalidOperationException("indexeur hostile");
        set => throw new InvalidOperationException("indexeur hostile");
    }
    public bool Contains(object key) => throw new InvalidOperationException("Contains hostile");
    public ICollection Keys => throw new InvalidOperationException("Keys hostile");
    public ICollection Values => throw new InvalidOperationException("Values hostile");
    public bool IsReadOnly => true;
    public bool IsFixedSize => true;
    public int Count => 1;
    public object SyncRoot => this;
    public bool IsSynchronized => false;
    public void Add(object key, object? value) => throw new InvalidOperationException("Add hostile");
    public void Clear() => throw new InvalidOperationException("Clear hostile");
    public void Remove(object key) => throw new InvalidOperationException("Remove hostile");
    public IDictionaryEnumerator GetEnumerator() => throw new InvalidOperationException("énumérateur hostile");
    IEnumerator IEnumerable.GetEnumerator() => throw new InvalidOperationException("énumérateur hostile");
    public void CopyTo(Array array, int index) => throw new InvalidOperationException("CopyTo hostile");
    public override string ToString() => "DicoHostile";
}

/// <summary>Sélecteur de template consommateur minimal (combinaisons interdites).</summary>
internal sealed class SelecteurVideAudit : DataTemplateSelector
{
    public override DataTemplate? SelectTemplate(object item, DependencyObject container) => null;
}

/// <summary>Sélecteur consommateur qui rend un template texte préfixé (Binding vivant).</summary>
internal sealed class SelecteurPrefixeAudit : DataTemplateSelector
{
    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        var texte = new FrameworkElementFactory(typeof(TextBlock));
        texte.SetBinding(TextBlock.TextProperty,
            new System.Windows.Data.Binding("Nom") { StringFormat = "SEL:{0}" });
        var template = new DataTemplate { VisualTree = texte };
        template.Seal();
        return template;
    }
}

/// <summary>Source Binding pour ItemTemplateSelector (null au départ).</summary>
internal sealed class SourceSelecteurAudit : INotifyPropertyChanged
{
    private DataTemplateSelector? _sel;
    public DataTemplateSelector? Sel
    {
        get => _sel;
        set
        {
            if (!ReferenceEquals(_sel, value))
            {
                _sel = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Sel)));
            }
        }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
}

// =====================================================================
// VAL-60 — ListBoxCustom : DisplayMemberPath gardé (L2A-02)
// =====================================================================
public sealed class ValListBoxDisplayMemberPathGarde : ScenarioBase
{
    public override string Id => "VAL-60";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ListBox : dictionnaire hostile + DisplayMemberPath sans crash, ItemStringFormat, combinaisons interdites";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Un item IDictionary dont l'énumérateur lève, avec DisplayMemberPath : le mécanisme natif " +
        "crashait le Measure (L2A-02) ; la résolution gardée affiche les items normaux et un texte " +
        "vide pour l'hostile. ItemStringFormat formate la valeur brute. Re-poses de " +
        "DisplayMemberPath/ItemStringFormat et effacement/re-pose sans lever. DisplayMemberPath + " +
        "ItemTemplate (local) et DisplayMemberPath + ItemTemplateSelector (deux directions, null " +
        "compris) lèvent InvalidOperationException comme le natif ; ItemTemplate + " +
        "ItemTemplateSelector et ItemTemplate de Style + DisplayMemberPath sont tolérés comme le " +
        "natif (le template gagne). Après chaque refus synchrone attrapé, le layout et une " +
        "réapplication de template ne relancent aucune exception (le natif ne lève jamais " +
        "pendant ApplyTemplate/Measure — filet VAL-60 différé). ItemStringFormat + sélecteur " +
        "consommateur : l'ordre sélecteur-puis-format lève comme le natif, l'ordre inverse est " +
        "toléré (le sélecteur gagne). Items string/object sans DisplayMemberPath ni ItemTemplate : " +
        "mesure et conteneurs sans lever (DataTemplateKey(object) interdit — filet démarrage 2026-12-06).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var liste = new ListBoxCustom
        {
            Width = 300,
            Height = 200,
            DisplayMemberPath = "Nom",
            ItemsSource = new List<object>
            {
                new DicoHostileAudit(),
                new ValCategorie { Id = 1, Nom = "Alpha" },
                new ValCategorie { Id = 2, Nom = "Beta" },
            },
        };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        // Measure/Arrange forcés : c'est là que le mécanisme natif
        // énumérait le dictionnaire hostile et crashait.
        liste.Measure(new Size(300, 200));
        liste.Arrange(new Rect(0, 0, 300, 200));
        await ctx.PomperAsync();

        ctx.Verifier(liste.ItemContainerGenerator.ContainerFromIndex(0) != null,
            "ListBox : conteneur de l'item hostile non généré (layout incomplet)");
        List<string> textes = ValAide.TrouverTous<TextBlock>(liste).Select(t => t.Text).ToList();
        ctx.Journal($"Textes affichés : [{string.Join(" | ", textes)}]");
        ctx.Verifier(textes.Contains("Alpha"), "ListBox : « Alpha » absent des textes affichés");
        ctx.Verifier(textes.Contains("Beta"), "ListBox : « Beta » absent des textes affichés");

        // ItemStringFormat appliqué à la valeur brute résolue.
        var listeFormat = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            DisplayMemberPath = "Id",
            ItemStringFormat = "N° {0}",
            ItemsSource = new List<object> { new ValCategorie { Id = 7, Nom = "Sept" } },
        };
        ctx.Zone.Children.Add(listeFormat);
        await ctx.PomperAsync();
        listeFormat.Measure(new Size(300, 100));
        listeFormat.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesFormat = ValAide.TrouverTous<TextBlock>(listeFormat).Select(t => t.Text).ToList();
        ctx.Verifier(textesFormat.Contains("N° 7"),
            $"ListBox ItemStringFormat : « N° 7 » absent, textes [{string.Join(" | ", textesFormat)}]");

        // Re-poses (filet crash VAL-60, 2026-12-05) : notre
        // sélecteur gardé occupe ItemTemplateSelector en
        // valeur locale ; le callback natif levait sur lui
        // dès la 2e pose (ItemStringFormat après
        // DisplayMemberPath dans l'initialiseur ci-dessus,
        // re-pose de l'un ou l'autre). Aucune re-pose
        // permise par le natif ne doit lever, et les textes
        // suivent la nouvelle valeur.
        listeFormat.DisplayMemberPath = "Nom";
        await ctx.PomperAsync();
        listeFormat.Measure(new Size(300, 100));
        listeFormat.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesRepose = ValAide.TrouverTous<TextBlock>(listeFormat).Select(t => t.Text).ToList();
        ctx.Verifier(textesRepose.Contains("N° Sept"),
            $"ListBox re-pose DisplayMemberPath : « N° Sept » absent, textes [{string.Join(" | ", textesRepose)}]");
        listeFormat.ItemStringFormat = "{0} !";
        await ctx.PomperAsync();
        listeFormat.Measure(new Size(300, 100));
        listeFormat.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        textesRepose = ValAide.TrouverTous<TextBlock>(listeFormat).Select(t => t.Text).ToList();
        ctx.Verifier(textesRepose.Contains("Sept !"),
            $"ListBox re-pose ItemStringFormat : « Sept ! » absent, textes [{string.Join(" | ", textesRepose)}]");
        listeFormat.DisplayMemberPath = null;
        listeFormat.ItemStringFormat = null;
        await ctx.PomperAsync();
        listeFormat.DisplayMemberPath = "Nom";
        await ctx.PomperAsync();
        listeFormat.Measure(new Size(300, 100));
        listeFormat.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        textesRepose = ValAide.TrouverTous<TextBlock>(listeFormat).Select(t => t.Text).ToList();
        ctx.Verifier(textesRepose.Contains("Sept"),
            $"ListBox effacement/re-pose DisplayMemberPath : « Sept » absent, textes [{string.Join(" | ", textesRepose)}]");

        // Combinaisons interdites (parité CheckTemplateSource natif).
        var listeA = new ListBoxCustom { DisplayMemberPath = "Nom" };
        ctx.Zone.Children.Add(listeA);
        UiaAide.ExigerLeve<InvalidOperationException>(
            () => listeA.ItemTemplate = new DataTemplate(),
            "ListBox DisplayMemberPath + ItemTemplate");

        var listeB = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            ItemTemplateSelector = new SelecteurVideAudit(),
            ItemsSource = new List<object> { new ValCategorie { Id = 8, Nom = "Hotel" } },
        };
        ctx.Zone.Children.Add(listeB);
        UiaAide.ExigerLeve<InvalidOperationException>(
            () => listeB.DisplayMemberPath = "Nom",
            "ListBox ItemTemplateSelector + DisplayMemberPath");
        // Chemin fautif VAL-60 (journal 2026-12-05 23:33) :
        // le refus synchrone ci-dessus laisse DisplayMemberPath
        // stocké (le throw DP ne rollback pas) ; le layout
        // suivant lançait OnApplyTemplate -> MettreAJourSelecteur
        // qui relançait l'exception en non gérée pendant
        // Measure. Le natif ne lève jamais pendant
        // ApplyTemplate : layout + réapplication de template
        // forcée doivent rendre sans lever, le sélecteur
        // consommateur en place gagnant (état final natif).
        await ctx.PomperAsync();
        listeB.Measure(new Size(300, 100));
        listeB.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        ctx.Verifier(listeB.ItemContainerGenerator.ContainerFromIndex(0) != null,
            "ListBox après refus DisplayMemberPath : conteneur non généré (layout cassé par l'exception différée)");
        List<string> textesB = ValAide.TrouverTous<TextBlock>(listeB).Select(x => x.Text).ToList();
        ctx.Verifier(textesB.Contains("Hotel"),
            $"ListBox après refus DisplayMemberPath : « Hotel » absent (sélecteur consommateur doit gagner), textes [{string.Join(" | ", textesB)}]");
        listeB.Style = new Style(typeof(ListBoxCustom))
        {
            BasedOn = (Style)liste.FindResource(typeof(ListBoxCustom)),
        };
        await ctx.PomperAsync();
        listeB.Measure(new Size(300, 100));
        listeB.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        textesB = ValAide.TrouverTous<TextBlock>(listeB).Select(x => x.Text).ToList();
        ctx.Verifier(textesB.Contains("Hotel"),
            $"ListBox re-template après refus : « Hotel » absent, textes [{string.Join(" | ", textesB)}]");

        // ItemTemplate + ItemTemplateSelector : le natif ne
        // lève PAS (CheckTemplateAndTemplateSelector trace
        // seulement, bug 1434271) — le template gagne sur le
        // sélecteur (ContentPresenter). Notre vérificateur
        // levait à tort (parité corrigée, triage VAL-60).
        var modeleC = new DataTemplate();
        var texteC = new FrameworkElementFactory(typeof(TextBlock));
        texteC.SetValue(TextBlock.TextProperty, "ModèleC");
        modeleC.VisualTree = texteC;
        modeleC.Seal();
        var listeC = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            ItemTemplate = modeleC,
            ItemsSource = new List<object> { new ValCategorie { Id = 4, Nom = "Delta" } },
        };
        ctx.Zone.Children.Add(listeC);
        listeC.ItemTemplateSelector = new SelecteurVideAudit(); // ne doit pas lever
        await ctx.PomperAsync();
        listeC.Measure(new Size(300, 100));
        listeC.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesC = ValAide.TrouverTous<TextBlock>(listeC).Select(t => t.Text).ToList();
        ctx.Verifier(textesC.Contains("ModèleC"),
            $"ListBox ItemTemplate + ItemTemplateSelector : le template doit gagner, textes [{string.Join(" | ", textesC)}]");

        // Direction inverse de DMP + ITS : sélecteur
        // consommateur posé APRÈS DisplayMemberPath.
        var listeE = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            DisplayMemberPath = "Nom",
            ItemsSource = new List<object> { new ValCategorie { Id = 9, Nom = "India" } },
        };
        ctx.Zone.Children.Add(listeE);
        UiaAide.ExigerLeve<InvalidOperationException>(
            () => listeE.ItemTemplateSelector = new SelecteurVideAudit(),
            "ListBox DisplayMemberPath puis ItemTemplateSelector");
        // Même filet différé, direction inverse : le
        // sélecteur consommateur refusé reste stocké ; le
        // layout rend avec lui, sans exception relancée.
        await ctx.PomperAsync();
        listeE.Measure(new Size(300, 100));
        listeE.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesE = ValAide.TrouverTous<TextBlock>(listeE).Select(x => x.Text).ToList();
        ctx.Verifier(textesE.Contains("India"),
            $"ListBox après refus ItemTemplateSelector : « India » absent, textes [{string.Join(" | ", textesE)}]");

        // ItemTemplateSelector=null sous DisplayMemberPath :
        // le natif lève (CheckTemplateSource exige le
        // sélecteur DisplayMember) — il faut d'abord
        // effacer DisplayMemberPath.
        var listeF = new ListBoxCustom { DisplayMemberPath = "Nom" };
        ctx.Zone.Children.Add(listeF);
        UiaAide.ExigerLeve<InvalidOperationException>(
            () => listeF.ItemTemplateSelector = null,
            "ListBox DisplayMemberPath + ItemTemplateSelector=null");

        // ItemTemplate venu d'un Style + DisplayMemberPath
        // local : toléré par le natif (IsTemplateDefined ne
        // compte que le local) — le template de Style gagne
        // sur le sélecteur gardé.
        var modeleH = new DataTemplate();
        var texteH = new FrameworkElementFactory(typeof(TextBlock));
        texteH.SetValue(TextBlock.TextProperty, "ModèleH");
        modeleH.VisualTree = texteH;
        modeleH.Seal();
        var listeH = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            Style = new Style(typeof(ListBoxCustom))
            {
                BasedOn = (Style)liste.FindResource(typeof(ListBoxCustom)),
                Setters = { new Setter(ItemsControl.ItemTemplateProperty, modeleH) },
            },
            ItemsSource = new List<object> { new ValCategorie { Id = 6, Nom = "Foxtrot" } },
        };
        ctx.Zone.Children.Add(listeH);
        await ctx.PomperAsync();
        listeH.DisplayMemberPath = "Nom"; // ne doit pas lever
        await ctx.PomperAsync();
        listeH.Measure(new Size(300, 100));
        listeH.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesH = ValAide.TrouverTous<TextBlock>(listeH).Select(t => t.Text).ToList();
        ctx.Verifier(textesH.Contains("ModèleH"),
            $"ListBox Style-ItemTemplate + DisplayMemberPath : le template doit gagner, textes [{string.Join(" | ", textesH)}]");

        // Sélecteur venu d'un Style + DisplayMemberPath local :
        // permis par le natif (UpdateDisplayMemberTemplateSelector
        // remplace le sélecteur de style par le sien) — filet
        // round 5 (UIA-11/L4D-02 : notre vérificateur levait
        // sur le sélecteur natif posé par le callback de base).
        var listeD = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            Style = new Style(typeof(ListBoxCustom))
            {
                BasedOn = (Style)liste.FindResource(typeof(ListBoxCustom)),
                Setters = { new Setter(ItemsControl.ItemTemplateSelectorProperty, new SelecteurVideAudit()) },
            },
            ItemsSource = new List<object> { new ValCategorie { Id = 3, Nom = "Gamma" } },
        };
        ctx.Zone.Children.Add(listeD);
        await ctx.PomperAsync();
        listeD.DisplayMemberPath = "Nom"; // ne doit pas lever
        await ctx.PomperAsync();
        listeD.Measure(new Size(300, 100));
        listeD.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesD = ValAide.TrouverTous<TextBlock>(listeD).Select(t => t.Text).ToList();
        ctx.Verifier(textesD.Contains("Gamma"),
            $"ListBox Style-sélecteur + DisplayMemberPath local : « Gamma » absent, textes [{string.Join(" | ", textesD)}]");
        // Re-pose avec sélecteur de Style sous le gardé :
        // effacer le gardé ferait ressurgir le sélecteur de
        // Style et lever à tort ; l'échange gardé -> natif
        // doit garder la re-pose permise.
        listeD.DisplayMemberPath = "Id";
        await ctx.PomperAsync();
        listeD.Measure(new Size(300, 100));
        listeD.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesD2 = ValAide.TrouverTous<TextBlock>(listeD).Select(t => t.Text).ToList();
        ctx.Verifier(textesD2.Contains("3"),
            $"ListBox Style-sélecteur re-pose DisplayMemberPath : « 3 » absent, textes [{string.Join(" | ", textesD2)}]");

        // ItemStringFormat + sélecteur consommateur, deux
        // ordres (parité native asymétrique) : sélecteur
        // d'abord -> UpdateDisplayMemberTemplateSelector lève
        // à la pose du format ; format d'abord -> poser le
        // sélecteur ne lève pas (CheckTemplateSource ne
        // regarde que DisplayMemberPath), le sélecteur gagne.
        var listeI = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            ItemStringFormat = "{0} !",
            ItemsSource = new List<object> { new ValCategorie { Id = 10, Nom = "Juliett" } },
        };
        ctx.Zone.Children.Add(listeI);
        listeI.ItemTemplateSelector = new SelecteurVideAudit(); // ne doit pas lever
        await ctx.PomperAsync();
        listeI.Measure(new Size(300, 100));
        listeI.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesI = ValAide.TrouverTous<TextBlock>(listeI).Select(x => x.Text).ToList();
        ctx.Verifier(textesI.Contains("Juliett"),
            $"ListBox ItemStringFormat puis sélecteur : « Juliett » absent (sélecteur doit gagner), textes [{string.Join(" | ", textesI)}]");

        var listeJ = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            ItemTemplateSelector = new SelecteurVideAudit(),
            ItemsSource = new List<object> { new ValCategorie { Id = 11, Nom = "Kilo" } },
        };
        ctx.Zone.Children.Add(listeJ);
        UiaAide.ExigerLeve<InvalidOperationException>(
            () => listeJ.ItemStringFormat = "{0} !",
            "ListBox ItemTemplateSelector + ItemStringFormat");
        await ctx.PomperAsync();
        listeJ.Measure(new Size(300, 100));
        listeJ.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesJ = ValAide.TrouverTous<TextBlock>(listeJ).Select(x => x.Text).ToList();
        ctx.Verifier(textesJ.Contains("Kilo"),
            $"ListBox après refus ItemStringFormat : « Kilo » absent, textes [{string.Join(" | ", textesJ)}]");

        // ItemTemplate local PUIS DisplayMemberPath : le
        // natif lève synchroniquement (CheckTemplateSource
        // sur l'affectation du sélecteur DisplayMember) ;
        // l'état laissé (sélecteur natif + template local)
        // ne doit pas relancer l'exception à la
        // réapplication du template — le template gagne.
        var modeleK = new DataTemplate();
        var texteK = new FrameworkElementFactory(typeof(TextBlock));
        texteK.SetValue(TextBlock.TextProperty, "ModèleK");
        modeleK.VisualTree = texteK;
        modeleK.Seal();
        var listeK = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            ItemTemplate = modeleK,
            ItemsSource = new List<object> { new ValCategorie { Id = 12, Nom = "Lima" } },
        };
        ctx.Zone.Children.Add(listeK);
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<InvalidOperationException>(
            () => listeK.DisplayMemberPath = "Nom",
            "ListBox ItemTemplate puis DisplayMemberPath");
        listeK.Style = new Style(typeof(ListBoxCustom))
        {
            BasedOn = (Style)liste.FindResource(typeof(ListBoxCustom)),
        };
        await ctx.PomperAsync();
        listeK.Measure(new Size(300, 100));
        listeK.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesK = ValAide.TrouverTous<TextBlock>(listeK).Select(x => x.Text).ToList();
        ctx.Verifier(textesK.Contains("ModèleK"),
            $"ListBox ItemTemplate puis DisplayMemberPath refusé, re-template : « ModèleK » absent, textes [{string.Join(" | ", textesK)}]");
        await ctx.PomperAsync();

        // Template implicite DataType (re-vérification
        // 2026-12-06) : le sélecteur gardé toujours posé
        // bloquait le lookup implicite de ContentPresenter
        // (qui n'a lieu que si le sélecteur rend null) —
        // l'item affichait ToString au lieu du template.
        var modeleImplicite = new DataTemplate(typeof(ValCategorie));
        var texteImplicite = new FrameworkElementFactory(typeof(TextBlock));
        texteImplicite.SetBinding(TextBlock.TextProperty,
            new System.Windows.Data.Binding("Nom") { StringFormat = "Film:{0}" });
        modeleImplicite.VisualTree = texteImplicite;
        modeleImplicite.Seal();
        var listeImplicite = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            ItemsSource = new List<object> { new ValCategorie { Id = 21, Nom = "Implicite" } },
        };
        listeImplicite.Resources[new DataTemplateKey(typeof(ValCategorie))] = modeleImplicite;
        ctx.Zone.Children.Add(listeImplicite);
        await ctx.PomperAsync();
        listeImplicite.Measure(new Size(300, 100));
        listeImplicite.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesImplicite = ValAide.TrouverTous<TextBlock>(listeImplicite).Select(x => x.Text).ToList();
        ctx.Verifier(textesImplicite.Contains("Film:Implicite"),
            $"ListBox template implicite DataType : « Film:Implicite » absent, textes [{string.Join(" | ", textesImplicite)}]");

        // Portées du template implicite (VAL-60, 2026-12-06) :
        // la sonde silencieuse doit suivre la portée native
        // (élément → ancêtres → fenêtre → Application) — le
        // panneau généré par ItemsPresenter n'a pas de parent
        // logique, la remontée visuelle fait le pont.
        async Task VerifierPorteeImplicite(string portee, ListBoxCustom listePortee, string nom)
        {
            await ctx.PomperAsync();
            listePortee.Measure(new Size(300, 100));
            listePortee.Arrange(new Rect(0, 0, 300, 100));
            await ctx.PomperAsync();
            List<string> textes = ValAide.TrouverTous<TextBlock>(listePortee).Select(x => x.Text).ToList();
            ctx.Verifier(textes.Contains($"Film:{nom}"),
                $"ListBox template implicite portée {portee} : « Film:{nom} » absent, textes [{string.Join(" | ", textes)}]");
        }
        var panneauImplicite = new StackPanel();
        panneauImplicite.Resources[new DataTemplateKey(typeof(ValCategorie))] = modeleImplicite;
        var listeAncetre = new ListBoxCustom
        {
            Width = 300, Height = 100,
            ItemsSource = new List<object> { new ValCategorie { Id = 31, Nom = "Ancetre" } },
        };
        panneauImplicite.Children.Add(listeAncetre);
        ctx.Zone.Children.Add(panneauImplicite);
        await VerifierPorteeImplicite("ancêtre", listeAncetre, "Ancetre");
        Window? fenetreImplicite = Window.GetWindow(ctx.Zone);
        fenetreImplicite!.Resources[new DataTemplateKey(typeof(ValCategorie))] = modeleImplicite;
        var listeFenetre = new ListBoxCustom
        {
            Width = 300, Height = 100,
            ItemsSource = new List<object> { new ValCategorie { Id = 32, Nom = "Fenetre" } },
        };
        ctx.Zone.Children.Add(listeFenetre);
        await VerifierPorteeImplicite("fenêtre", listeFenetre, "Fenetre");
        fenetreImplicite.Resources.Remove(new DataTemplateKey(typeof(ValCategorie)));
        Application.Current.Resources[new DataTemplateKey(typeof(ValCategorie))] = modeleImplicite;
        var listeApplication = new ListBoxCustom
        {
            Width = 300, Height = 100,
            ItemsSource = new List<object> { new ValCategorie { Id = 33, Nom = "Application" } },
        };
        ctx.Zone.Children.Add(listeApplication);
        await VerifierPorteeImplicite("Application", listeApplication, "Application");
        Application.Current.Resources.Remove(new DataTemplateKey(typeof(ValCategorie)));

        // Binding sur ItemTemplateSelector (re-vérification
        // 2026-12-06) : poser le gardé par le wrapper CLR
        // détruisait le Binding (Sel=null au départ) — le
        // sélecteur posé ensuite par le VM restait sans
        // effet. SetCurrentValue garde le Binding vivant.
        var sourceSel = new SourceSelecteurAudit();
        var listeSel = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            ItemsSource = new List<object> { new ValCategorie { Id = 22, Nom = "Lie" } },
        };
        listeSel.SetBinding(ItemsControl.ItemTemplateSelectorProperty,
            new System.Windows.Data.Binding(nameof(SourceSelecteurAudit.Sel)) { Source = sourceSel });
        ctx.Zone.Children.Add(listeSel);
        await ctx.PomperAsync();
        sourceSel.Sel = new SelecteurPrefixeAudit();
        await ctx.PomperAsync();
        listeSel.Measure(new Size(300, 100));
        listeSel.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        List<string> textesSel = ValAide.TrouverTous<TextBlock>(listeSel).Select(x => x.Text).ToList();
        ctx.Verifier(textesSel.Contains("SEL:Lie"),
            $"ListBox Binding ItemTemplateSelector : « SEL:Lie » absent (Binding détruit ?), textes [{string.Join(" | ", textesSel)}]");

        // Démarrage sans template implicite (correctif
        // 2026-12-06, démarrage StressTest 106f240) :
        // TemplateImpliciteExiste remontait les types de
        // base jusqu'à object et new DataTemplateKey(object)
        // levait ArgumentException pendant Measure — le
        // ListBox principal du harnais (items sans
        // DisplayMemberPath ni ItemTemplate) mourait à la
        // première mesure. Items string (BaseType = object)
        // et object nus (type = object) : mesure +
        // conteneurs + textes sans lever, ListBox et
        // TabControl (sélecteur gardé partagé).
        var listeNue = new ListBoxCustom
        {
            Width = 300,
            Height = 100,
            // Balayage démarrage (2026-12-06) : item null
            // (SelectTemplate appelé avec content null par
            // ContentPresenter — item.GetType() levait),
            // types valeur (int, enum, DateTime) et object nu.
            ItemsSource = new List<object?> { "alpha", null, 42, DayOfWeek.Friday, new DateTime(2026, 12, 6), new object(), "beta" },
        };
        ctx.Zone.Children.Add(listeNue);
        await ctx.PomperAsync();
        listeNue.Measure(new Size(300, 100));
        listeNue.Arrange(new Rect(0, 0, 300, 100));
        await ctx.PomperAsync();
        // Réalisation par index (VAL-60, journal 67) :
        // Height=100 et items de 30 px = viewport de 3
        // items + cache de virtualisation 1,1 — seuls
        // les index 5 (object) et 6 (string) restaient
        // non générés, parité de virtualisation native
        // (le ListBox natif réalise aussi visible+cache,
        // DIAG-VAL60 : viewportH=3, enfantsPanneau=5).
        // L'intention du filet est « chaque item nu se
        // génère, se mesure et s'affiche sans lever » :
        // réaliser chaque index (ScrollIntoView + pompe)
        // et compter cumulativement prouve les 7
        // générations sans affaiblir l'assertion (le
        // recyclage peut reprendre un conteneur déjà
        // compté, d'où le cumul par index).
        var generesNus = new bool[7];
        var textesCumules = new List<string>();
        for (int i = 0; i < 7; i++)
        {
            if (listeNue.ItemContainerGenerator.ContainerFromIndex(i) == null
                && listeNue.Items[i] != null)
            {
                listeNue.ScrollIntoView(listeNue.Items[i]);
                await ctx.PomperAsync();
                listeNue.UpdateLayout();
                await ctx.PomperAsync();
            }
            DependencyObject? conteneurRealise = listeNue.ItemContainerGenerator.ContainerFromIndex(i);
            generesNus[i] = conteneurRealise != null;
            if (conteneurRealise != null)
                textesCumules.AddRange(
                    ValAide.TrouverTous<TextBlock>(conteneurRealise).Select(x => x.Text));
        }
        int conteneursNus = generesNus.Count(g => g);
        // Piège journal-seulement (push 57) : quels index
        // manquent, hauteurs et statut générateur.
        try
        {
            var morceaux = new List<string>();
            for (int i = 0; i < 7; i++)
            {
                DependencyObject? conteneur = listeNue.ItemContainerGenerator.ContainerFromIndex(i);
                object? item = listeNue.Items[i];
                string typeItem = item?.GetType().Name ?? "null";
                string hauteur = conteneur is FrameworkElement fe ? fe.ActualHeight.ToString("0.0") : "-";
                morceaux.Add($"[{i}:{typeItem}={(conteneur == null ? "absent" : "h=" + hauteur)}]");
            }
            var defilement60 = ValAide.TrouverTous<ScrollViewer>(listeNue).FirstOrDefault();
            var panneau60 = ValAide.TrouverTous<VirtualizingStackPanel>(listeNue).FirstOrDefault();
            ctx.Journal($"DIAG-VAL60 : statut={listeNue.ItemContainerGenerator.Status} "
                + $"items={listeNue.Items.Count} viewportH={defilement60?.ViewportHeight} extentH={defilement60?.ExtentHeight} "
                + $"cache={VirtualizingStackPanel.GetCacheLength(listeNue)} unite={VirtualizingStackPanel.GetCacheLengthUnit(listeNue)} "
                + $"enfantsPanneau={panneau60?.Children.Count} {string.Join(" ", morceaux)}");
            await ctx.PomperAsync();
            listeNue.UpdateLayout();
            await ctx.PomperAsync();
            int generes60b = 0;
            for (int i = 0; i < listeNue.Items.Count; i++)
                if (listeNue.ItemContainerGenerator.ContainerFromIndex(i) != null) generes60b++;
            ctx.Journal($"DIAG-VAL60 recomptage après 2 pompes + UpdateLayout : {generes60b}/{listeNue.Items.Count} enfantsPanneau={panneau60?.Children.Count}");
        }
        catch (Exception ex) { ctx.Journal($"DIAG-VAL60 illisible: {ex.GetType().Name}"); }
        ctx.Verifier(conteneursNus == 7,
            $"ListBox items string/null/valeur/object sans template : {conteneursNus}/7 conteneur(s) généré(s)");
        // Textes cumulés par conteneur réalisé (le
        // recyclage a pu reprendre le conteneur alpha
        // quand beta a été réalisé).
        List<string> textesNus = textesCumules;
        ctx.Verifier(textesNus.Contains("alpha") && textesNus.Contains("beta"),
            $"ListBox items string/object sans template : textes [{string.Join(" | ", textesNus)}]");

        var ongletsNus = new TabControlCustom
        {
            Width = 300,
            Height = 120,
            ItemsSource = new List<object> { "onglet-a", new object() },
        };
        ctx.Zone.Children.Add(ongletsNus);
        await ctx.PomperAsync();
        ongletsNus.Measure(new Size(300, 120));
        ongletsNus.Arrange(new Rect(0, 0, 300, 120));
        await ctx.PomperAsync();
        int conteneursOnglets = 0;
        for (int i = 0; i < 2; i++)
            if (ongletsNus.ItemContainerGenerator.ContainerFromIndex(i) != null) conteneursOnglets++;
        ctx.Verifier(conteneursOnglets == 2,
            $"TabControl items string/object sans template : {conteneursOnglets}/2 conteneur(s) généré(s)");

        // Contenus null des présentateurs contenu (même trou
        // SelectTemplate) : Button/Card/CheckBox sans Content
        // et TabItem explicite Header=null mesurent sans lever.
        var boutonVide = new ButtonCustom { Width = 120, Height = 32 };
        var carteVide = new CardCustom { Width = 160, Height = 80 };
        var caseVide = new CheckBoxCustom { Width = 120, Height = 24 };
        ctx.Zone.Children.Add(boutonVide);
        ctx.Zone.Children.Add(carteVide);
        ctx.Zone.Children.Add(caseVide);
        await ctx.PomperAsync();
        boutonVide.Measure(new Size(120, 32));
        boutonVide.Arrange(new Rect(0, 0, 120, 32));
        carteVide.Measure(new Size(160, 80));
        carteVide.Arrange(new Rect(0, 0, 160, 80));
        caseVide.Measure(new Size(120, 24));
        caseVide.Arrange(new Rect(0, 0, 120, 24));
        await ctx.PomperAsync();
        ctx.Verifier(boutonVide.IsMeasureValid && carteVide.IsMeasureValid && caseVide.IsMeasureValid,
            "Button/Card/CheckBox Content=null : mesure invalide après Arrange");

        var ongletsExplicites = new TabControlCustom { Width = 300, Height = 120 };
        ongletsExplicites.Items.Add(new TabItem { Header = null, Content = "contenu" });
        ongletsExplicites.Items.Add(new TabItem { Header = "onglet-b", Content = "contenu" });
        ctx.Zone.Children.Add(ongletsExplicites);
        await ctx.PomperAsync();
        ongletsExplicites.Measure(new Size(300, 120));
        ongletsExplicites.Arrange(new Rect(0, 0, 300, 120));
        await ctx.PomperAsync();
        ctx.Verifier(ongletsExplicites.IsMeasureValid,
            "TabItem Header=null : mesure invalide après Arrange");

        // IFormattable hostile + ItemStringFormat : le
        // convertisseur gardé retombe sur le texte brut au
        // lieu de laisser remonter l'exception du format.
        var listeFormatHostile = new ListBoxCustom
        {
            Width = 300,
            Height = 80,
            ItemStringFormat = "{0:xyz}",
            ItemsSource = new List<object> { new FormattableHostileAudit() },
        };
        ctx.Zone.Children.Add(listeFormatHostile);
        await ctx.PomperAsync();
        listeFormatHostile.Measure(new Size(300, 80));
        listeFormatHostile.Arrange(new Rect(0, 0, 300, 80));
        await ctx.PomperAsync();
        List<string> textesFormatHostile = ValAide.TrouverTous<TextBlock>(listeFormatHostile).Select(x => x.Text).ToList();
        ctx.Verifier(textesFormatHostile.Contains("formattable-hostile"),
            $"IFormattable hostile + ItemStringFormat : textes [{string.Join(" | ", textesFormatHostile)}]");

        // ComboBox : item null dans la source, liste ouverte
        // (ListeSuggestions, même sélecteur gardé).
        var comboNull = new ComboBoxCustom
        {
            Width = 200,
            ItemsSource = new List<object?> { "un", null, "deux" },
        };
        ctx.Zone.Children.Add(comboNull);
        await ctx.PomperAsync();
        comboNull.Measure(new Size(200, 40));
        comboNull.Arrange(new Rect(0, 0, 200, 40));
        comboNull.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Verifier(comboNull.IsDropDownOpen,
            "ComboBox item null : liste non ouverte après pose");
        comboNull.IsDropDownOpen = false;
        await ctx.PomperAsync();
    }
}

// =====================================================================
// VAL-61 — TabControlCustom : DisplayMemberPath gardé (L2A-02)
// =====================================================================
public sealed class ValTabControlDisplayMemberPathGarde : ScenarioBase
{
    public override string Id => "VAL-61";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "TabControl : dictionnaire hostile en en-tête sans crash, combinaison interdite";
    public override string Controle => "TabControlCustom";
    public override string Description =>
        "Le sélecteur natif couvre aussi les en-têtes d'onglets (HeaderTemplateSelector copié du " +
        "ItemTemplateSelector) : un item IDictionary hostile + DisplayMemberPath crashait le Measure " +
        "des onglets. La résolution gardée affiche l'en-tête normal et un en-tête vide pour l'hostile. " +
        "DisplayMemberPath + ItemTemplate lève InvalidOperationException comme le natif.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var onglets = new TabControlCustom
        {
            Width = 400,
            Height = 200,
            DisplayMemberPath = "Nom",
            ItemsSource = new List<object>
            {
                new DicoHostileAudit(),
                new ValCategorie { Id = 1, Nom = "OngletA" },
            },
        };
        ctx.Zone.Children.Add(onglets);
        await ctx.PomperAsync();
        onglets.Measure(new Size(400, 200));
        onglets.Arrange(new Rect(0, 0, 400, 200));
        await ctx.PomperAsync();

        List<string> textes = ValAide.TrouverTous<TextBlock>(onglets).Select(t => t.Text).ToList();
        ctx.Journal($"Textes TabControl : [{string.Join(" | ", textes)}]");
        ctx.Verifier(textes.Contains("OngletA"), "TabControl : en-tête « OngletA » absent");

        onglets.SelectedIndex = 1;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, onglets.SelectedIndex, "TabControl SelectedIndex après pose");
        ctx.Verifier(onglets.SelectedItem is ValCategorie, "TabControl : SelectedItem n'est pas la catégorie");

        // Re-poses (même filet que VAL-60) : ItemStringFormat
        // après DisplayMemberPath, puis re-pose de
        // DisplayMemberPath, sans lever sur le sélecteur gardé.
        onglets.ItemStringFormat = "{0}";
        await ctx.PomperAsync();
        onglets.DisplayMemberPath = "Id";
        await ctx.PomperAsync();
        onglets.Measure(new Size(400, 200));
        onglets.Arrange(new Rect(0, 0, 400, 200));
        await ctx.PomperAsync();
        List<string> textesId = ValAide.TrouverTous<TextBlock>(onglets).Select(t => t.Text).ToList();
        ctx.Verifier(textesId.Contains("1"),
            $"TabControl re-pose DisplayMemberPath : en-tête « 1 » absent, textes [{string.Join(" | ", textesId)}]");
        onglets.DisplayMemberPath = "Nom";
        onglets.ItemStringFormat = null;
        await ctx.PomperAsync();

        UiaAide.ExigerLeve<InvalidOperationException>(
            () => onglets.ItemTemplate = new DataTemplate(),
            "TabControl DisplayMemberPath + ItemTemplate");

        // Chemin différé VAL-60, famille TabControl : refus
        // synchrone attrapé, puis layout — aucune exception
        // relancée pendant ApplyTemplate/Measure, l'en-tête
        // rend avec le sélecteur consommateur en place.
        var ongletsB = new TabControlCustom
        {
            Width = 400,
            Height = 200,
            ItemTemplateSelector = new SelecteurVideAudit(),
            ItemsSource = new List<object> { new ValCategorie { Id = 2, Nom = "OngletB" } },
        };
        ctx.Zone.Children.Add(ongletsB);
        UiaAide.ExigerLeve<InvalidOperationException>(
            () => ongletsB.DisplayMemberPath = "Nom",
            "TabControl ItemTemplateSelector + DisplayMemberPath");
        await ctx.PomperAsync();
        ongletsB.Measure(new Size(400, 200));
        ongletsB.Arrange(new Rect(0, 0, 400, 200));
        await ctx.PomperAsync();
        List<string> textesB = ValAide.TrouverTous<TextBlock>(ongletsB).Select(x => x.Text).ToList();
        ctx.Verifier(textesB.Contains("OngletB"),
            $"TabControl après refus DisplayMemberPath : en-tête « OngletB » absent, textes [{string.Join(" | ", textesB)}]");

        // TabItem explicite + DisplayMemberPath
        // (re-vérification 2026-12-06) : le natif ignore
        // DMP pour les en-têtes d'items TabItem — le gardé
        // appliquait « Length » à « abc » et affichait « 3 ».
        var ongletsC = new TabControlCustom
        {
            Width = 400,
            Height = 200,
            DisplayMemberPath = "Length",
        };
        ongletsC.Items.Add(new TabItem { Header = "abc", Content = new TextBlock { Text = "PageC" } });
        ctx.Zone.Children.Add(ongletsC);
        await ctx.PomperAsync();
        ongletsC.Measure(new Size(400, 200));
        ongletsC.Arrange(new Rect(0, 0, 400, 200));
        await ctx.PomperAsync();
        List<string> textesC = ValAide.TrouverTous<TextBlock>(ongletsC).Select(x => x.Text).ToList();
        ctx.Verifier(textesC.Contains("abc") && !textesC.Contains("3"),
            $"TabControl TabItem explicite : en-tête attendu « abc » (pas « 3 »), textes [{string.Join(" | ", textesC)}]");

        // ItemTemplate changé à l'exécution (re-vérification
        // 2026-12-06) : sans l'appel base,
        // SelectedContentTemplate gardait l'ancien template
        // jusqu'au prochain changement de sélection.
        DataTemplate ModeleContenu(string prefixe)
        {
            var texte = new FrameworkElementFactory(typeof(TextBlock));
            texte.SetBinding(TextBlock.TextProperty,
                new System.Windows.Data.Binding("Nom") { StringFormat = prefixe + ":{0}" });
            var modele = new DataTemplate { VisualTree = texte };
            modele.Seal();
            return modele;
        }
        var ongletsD = new TabControlCustom
        {
            Width = 400,
            Height = 200,
            ItemTemplate = ModeleContenu("A"),
            ItemsSource = new List<object> { new ValCategorie { Id = 31, Nom = "Contenu" } },
            SelectedIndex = 0,
        };
        ctx.Zone.Children.Add(ongletsD);
        await ctx.PomperAsync();
        List<string> textesD1 = ValAide.TrouverTous<TextBlock>(ongletsD).Select(x => x.Text).ToList();
        ctx.Verifier(textesD1.Contains("A:Contenu"),
            $"TabControl contenu initial : « A:Contenu » absent, textes [{string.Join(" | ", textesD1)}]");
        ongletsD.ItemTemplate = ModeleContenu("B");
        await ctx.PomperAsync();
        List<string> textesD2 = ValAide.TrouverTous<TextBlock>(ongletsD).Select(x => x.Text).ToList();
        ctx.Verifier(textesD2.Contains("B:Contenu") && !textesD2.Contains("A:Contenu"),
            $"TabControl ItemTemplate changé : contenu attendu « B:Contenu », textes [{string.Join(" | ", textesD2)}]");
    }
}

// =====================================================================
// VAL-62 — Traces Data WPF : aucun Error 5/25/26 ni Warning 40
// =====================================================================
// Écouteur sur PresentationTraceSources.DataBindingSource : la
// librairie ne doit pas inonder la sortie VS du consommateur
// (sortie de Samuel 2026-12-06 : Error 25 x469, Error 26 x548,
// Warning 40 en rafale, Error 5 x1). Chaque bloc vérifie zéro
// trace nouvelle 5/25/26/40.
public sealed class ValTracesDataPropres : ScenarioBase
{
    public override string Id => "VAL-62";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Traces Data : zéro Error 4/5/25/26 et Warning 40 sur les chemins gardés";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Écouteur Trace sur la source DataBinding : ListBox avec ItemTemplate consommateur, " +
        "ListBox DisplayMemberPath hostile, TabControl TabItems explicites, TabControl données, " +
        "Button/Expander ContentTemplate dynamique, TextBox Padding négatif — aucune trace " +
        "Error 5/25/26 ni Warning 40 ne doit être émise par les chemins de la librairie. " +
        "Blocs re-vérification 2026-12-06 : ListBox ItemTemplate dynamique (pose/retrait/repose " +
        "DisplayMemberPath, sélecteur gardé reposé prouvé par type), sélecteur consommateur " +
        "jamais retiré (template gagne, sélecteur réutilisé au retrait), TabControl données + " +
        "ItemTemplate avec changements de sélection (zéro trace), sélecteur consommateur " +
        "dynamique honoré par le contenu sélectionné sans changement de sélection, TabControl " +
        "ItemsSource de TabItems (zéro Error 26), Expander HeaderTemplate/ContentTemplate " +
        "dynamiques (zéro trace), TabItem explicite HeaderTemplate dynamique pose/retrait " +
        "(zéro trace, gardé retiré avant le template puis reposé). " +
        "Bloc 16 (audit partie B, 2026-12-06) : Warning 9 ResourceDictionary — zéro " +
        "TagPillStyle/TagRemoveButtonTemplate (pastilles TagBox) et zéro " +
        "ScrollBarThumbTemplate/ScrollBarPageButtonStyle (filet barre ScrollViewer, " +
        "template consommateur sans pastille) ; DataTemplateKey : zéro Warning 9 " +
        "(sonde Contains sans trace, périmètre natif type + types de base, ListBox " +
        "natif témoin à zéro aussi) et parité de rendu sur template implicite " +
        "d'interface (le natif ne sonde pas les interfaces). " +
        "Bloc 17 (triage run 97c6278) : zéro Data Error 4 — conteneur préparé " +
        "hors arbre (RecyclableWrapper natif via AutomationId d'un item non " +
        "réalisé, recyclage par défilement) : le binding ItemCornerRadius en " +
        "Source directe évalue sans ancêtre sans tracer.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    private sealed class EcouteurTraceAudit : System.Diagnostics.TraceListener
    {
        public List<string> Erreurs { get; } = new();

        public override void TraceEvent(
            System.Diagnostics.TraceEventCache? eventCache, string source,
            System.Diagnostics.TraceEventType eventType, int id, string? message)
        {
            if (id is 4 or 5 or 25 or 26 or 40)
                Erreurs.Add($"{id}:{message}");
        }

        public override void Write(string? message) { }
        public override void WriteLine(string? message) { }
    }

    // Écouteur ResourceDictionary (audit partie B, 2026-12-06) :
    // Warning 9 « Resource not found » — la sortie VS du run
    // 0f2d321 en comptait 3 178 (DataTemplateKey x3 164,
    // TagPillStyle/TagRemoveButtonTemplate x5,
    // ScrollBarThumbTemplate/ScrollBarPageButtonStyle x2),
    // famille sans filet : VAL-62 n'écoutait que DataBinding.
    private sealed class EcouteurRessourcesAudit : System.Diagnostics.TraceListener
    {
        public List<string> Messages { get; } = new();

        public override void TraceEvent(
            System.Diagnostics.TraceEventCache? eventCache, string source,
            System.Diagnostics.TraceEventType eventType, int id, string? message)
        {
            if (id == 9 && message != null)
                Messages.Add(message);
        }

        public override void Write(string? message) { }
        public override void WriteLine(string? message) { }
    }

    // Item porteur d'interface pour le template implicite
    // d'interface du bloc 16 (la marche d'interfaces du
    // sélecteur gardé doit continuer de le trouver).
    private interface IMarqueAudit { string Nom { get; } }

    private sealed class MarqueAudit : IMarqueAudit
    {
        public string Nom { get; init; } = "";
    }

    // Item du bloc 17 (pastilles d'item + recyclage).
    private sealed class ConversationBadgeAudit
    {
        public ConversationBadgeAudit(string nom, string? badge) { Nom = nom; Badge = badge; }
        public string Nom { get; }
        public string? Badge { get; }
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var ecouteur = new EcouteurTraceAudit();
        var source = System.Diagnostics.PresentationTraceSources.DataBindingSource;
        System.Diagnostics.SourceLevels niveauAvant = source.Switch.Level;
        source.Listeners.Add(ecouteur);
        source.Switch.Level = System.Diagnostics.SourceLevels.All;
        var ecouteurRessources = new EcouteurRessourcesAudit();
        var sourceRessources = System.Diagnostics.PresentationTraceSources.ResourceDictionarySource;
        System.Diagnostics.SourceLevels niveauRessourcesAvant = sourceRessources.Switch.Level;
        sourceRessources.Listeners.Add(ecouteurRessources);
        sourceRessources.Switch.Level = System.Diagnostics.SourceLevels.All;
        int repere = 0;
        // Piège VAL-62 (lot 263, journal-seul) : chrono par
        // bloc entre vérifications de traces. Le Lent local
        // du 2026-12-13 (2 397 ms, plafond 2 000, auditeurs
        // réels) n'avait aucun découpage par bloc : impossible
        // de nommer où part le temps (~105 PomperAsync sur
        // ~17 blocs, contrôles accumulés dans la zone). Une
        // ligne PIEGE-VAL62 par bloc au prochain journal
        // nomme le bloc dominant ; aucune assertion touchée.
        var chronoBlocVal62 = System.Diagnostics.Stopwatch.StartNew();
        void VerifierSansTrace(string bloc)
        {
            ctx.Journal($"PIEGE-VAL62 bloc « {bloc} » : {chronoBlocVal62.ElapsedMilliseconds} ms depuis la vérification précédente");
            chronoBlocVal62.Restart();
            List<string> nouvelles = ecouteur.Erreurs.Skip(repere).ToList();
            repere = ecouteur.Erreurs.Count;
            ctx.Verifier(nouvelles.Count == 0,
                $"Traces Data ({bloc}) : [{string.Join(" | ", nouvelles.Take(3))}]");
        }
        int repereRessources = 0;
        void VerifierSansWarning9(string bloc, params string[] cles)
        {
            ctx.Journal($"PIEGE-VAL62 bloc « {bloc} » (Warning 9) : {chronoBlocVal62.ElapsedMilliseconds} ms depuis la vérification précédente");
            chronoBlocVal62.Restart();
            List<string> fautives = ecouteurRessources.Messages
                .Skip(repereRessources)
                .Where(m => cles.Any(c => m.Contains(c)))
                .ToList();
            repereRessources = ecouteurRessources.Messages.Count;
            ctx.Verifier(fautives.Count == 0,
                $"Warning 9 ({bloc}) : [{string.Join(" | ", fautives.Take(2))}]");
        }

        try
        {
            // 1) ListBox + ItemTemplate consommateur : le
            // template gagne, le sélecteur gardé est retiré
            // (sinon PrepareContentControl copie les deux
            // sur chaque conteneur -> Error 25 par item).
            var texteModele = new FrameworkElementFactory(typeof(TextBlock));
            texteModele.SetBinding(TextBlock.TextProperty,
                new System.Windows.Data.Binding("Nom") { StringFormat = "M:{0}" });
            var modele = new DataTemplate { VisualTree = texteModele };
            modele.Seal();
            var listeModele = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                ItemTemplate = modele,
                ItemsSource = new List<object>
                {
                    new ValCategorie { Id = 1, Nom = "un" },
                    new ValCategorie { Id = 2, Nom = "deux" },
                },
            };
            ctx.Zone.Children.Add(listeModele);
            await ctx.PomperAsync();
            listeModele.Measure(new Size(300, 120));
            listeModele.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            List<string> textesModele = ValAide.TrouverTous<TextBlock>(listeModele).Select(x => x.Text).ToList();
            ctx.Verifier(textesModele.Contains("M:un") && textesModele.Contains("M:deux"),
                $"ListBox ItemTemplate : textes [{string.Join(" | ", textesModele)}]");
            VerifierSansTrace("ListBox ItemTemplate");

            // 2) ListBox DisplayMemberPath + item hostile :
            // résolution gardée, aucune trace.
            var listeDmp = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                DisplayMemberPath = "Nom",
                ItemsSource = new List<object>
                {
                    new DicoHostileAudit(),
                    new ValCategorie { Id = 3, Nom = "trois" },
                },
            };
            ctx.Zone.Children.Add(listeDmp);
            await ctx.PomperAsync();
            listeDmp.Measure(new Size(300, 120));
            listeDmp.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            List<string> textesDmp = ValAide.TrouverTous<TextBlock>(listeDmp).Select(x => x.Text).ToList();
            ctx.Verifier(textesDmp.Contains("trois"),
                $"ListBox DMP hostile : textes [{string.Join(" | ", textesDmp)}]");
            VerifierSansTrace("ListBox DMP hostile");

            // 3) TabControl TabItems explicites seuls : pas
            // de sélecteur imposé, aucun Error 26 ; en-têtes
            // gardés par onglet.
            var ongletsExplicites = new TabControlCustom { Width = 300, Height = 140 };
            ongletsExplicites.Items.Add(new TabItem { Header = "Un", Content = "page un" });
            ongletsExplicites.Items.Add(new TabItem { Header = new object(), Content = "page deux" });
            ctx.Zone.Children.Add(ongletsExplicites);
            await ctx.PomperAsync();
            ongletsExplicites.Measure(new Size(300, 140));
            ongletsExplicites.Arrange(new Rect(0, 0, 300, 140));
            await ctx.PomperAsync();
            List<string> textesOnglets = ValAide.TrouverTous<TextBlock>(ongletsExplicites).Select(x => x.Text).ToList();
            ctx.Verifier(textesOnglets.Contains("Un"),
                $"TabControl explicite : en-tête « Un » absent, textes [{string.Join(" | ", textesOnglets)}]");
            VerifierSansTrace("TabControl explicite");

            // 4) Item de données ajouté aux explicites : le
            // sélecteur est reposé (conteneur généré gardé).
            // Error 26 sur les explicites = parité native
            // dès qu'un sélecteur coexiste avec des
            // conteneurs explicites — on vérifie la
            // génération, pas l'absence de trace ici.
            ongletsExplicites.Items.Add(new ValCategorie { Id = 4, Nom = "quatre" });
            await ctx.PomperAsync();
            ongletsExplicites.Measure(new Size(300, 140));
            ongletsExplicites.Arrange(new Rect(0, 0, 300, 140));
            await ctx.PomperAsync();
            ctx.Verifier(ongletsExplicites.ItemContainerGenerator.ContainerFromIndex(2) != null,
                "TabControl mixte : conteneur de l'item de données non généré");
            repere = ecouteur.Erreurs.Count;

            // 5) Button ContentTemplate dynamique : posé
            // après le template, le sélecteur gardé se
            // retire (aucun Error 25), le template gagne ;
            // retiré, le texte gardé revient.
            var bouton = new ButtonCustom { Width = 160, Height = 36, Content = "texte" };
            ctx.Zone.Children.Add(bouton);
            await ctx.PomperAsync();
            var texteBouton = new FrameworkElementFactory(typeof(TextBlock));
            texteBouton.SetValue(TextBlock.TextProperty, "modele");
            var modeleBouton = new DataTemplate { VisualTree = texteBouton };
            modeleBouton.Seal();
            bouton.ContentTemplate = modeleBouton;
            await ctx.PomperAsync();
            List<string> textesBouton = ValAide.TrouverTous<TextBlock>(bouton).Select(x => x.Text).ToList();
            ctx.Verifier(textesBouton.Contains("modele"),
                $"Button ContentTemplate dynamique : textes [{string.Join(" | ", textesBouton)}]");
            VerifierSansTrace("Button ContentTemplate dynamique");
            bouton.ContentTemplate = null;
            await ctx.PomperAsync();
            // Piège journal-seulement (push 57) : état du
            // présentateur et de son enfant après retrait
            // du template (texte gardé attendu « texte »).
            try
            {
                ContentPresenter? presentateur = ValAide.TrouverTous<ContentPresenter>(bouton).FirstOrDefault();
                DependencyObject? enfant = presentateur != null && VisualTreeHelper.GetChildrenCount(presentateur) > 0
                    ? VisualTreeHelper.GetChild(presentateur, 0) : null;
                AccessText? acces = ValAide.TrouverTous<AccessText>(bouton).FirstOrDefault();
                ctx.Journal($"DIAG-VAL62 : presentateur={(presentateur == null ? "null" : presentateur.GetType().Name)} "
                    + $"template={presentateur?.ContentTemplate?.GetType().Name ?? "null"} "
                    + $"selecteur={presentateur?.ContentTemplateSelector?.GetType().Name ?? "null"} "
                    + $"content={presentateur?.Content} dcPresentateur={presentateur?.DataContext} "
                    + $"enfant={enfant?.GetType().Name ?? "null"} dcEnfant={(enfant as FrameworkElement)?.DataContext} "
                    + $"accesTexte=[{acces?.Text}] recognizes={presentateur?.RecognizesAccessKey}");
                var detailsTb62 = ValAide.TrouverTous<TextBlock>(bouton).Select(tb =>
                    $"tb[Text={tb.Text} inlines={tb.Inlines.Count} plage={new System.Windows.Documents.TextRange(tb.ContentStart, tb.ContentEnd).Text}]");
                ctx.Journal($"DIAG-VAL62 textblocks : {string.Join(" ", detailsTb62)}");
            }
            catch (Exception ex) { ctx.Journal($"DIAG-VAL62 illisible: {ex.GetType().Name}"); }
            List<string> textesBouton2 = ValAide.TrouverTous<TextBlock>(bouton).Select(x => x.Text).ToList();
            ctx.Verifier(textesBouton2.Contains("texte"),
                $"Button ContentTemplate retiré : textes [{string.Join(" | ", textesBouton2)}]");
            VerifierSansTrace("Button ContentTemplate retiré");

            // 6) TextBox Padding négatif : le watermark
            // borne son Padding à >= 0 (aucun Error 5).
            var champ = new TextBoxCustom
            {
                Width = 200,
                Height = 32,
                Watermark = "aide",
                Padding = new Thickness(-5, 0, 0, 0),
            };
            ctx.Zone.Children.Add(champ);
            await ctx.PomperAsync();
            champ.Measure(new Size(200, 32));
            champ.Arrange(new Rect(0, 0, 200, 32));
            await ctx.PomperAsync();
            var filigrane = champ.Template?.FindName("PART_Watermark", champ) as TextBlock;
            ctx.Verifier(filigrane != null && filigrane.Padding.Left >= 0,
                $"TextBox Padding négatif : Padding watermark = {filigrane?.Padding}");
            VerifierSansTrace("TextBox Padding négatif");

            // 7) ListBox ItemTemplate dynamique : pose
            // après chargement (zéro trace), retrait
            // (sélecteur gardé reposé), repose
            // DisplayMemberPath (le gardé décide).
            var listeDyn = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                DisplayMemberPath = "Nom",
                ItemsSource = new List<object>
                {
                    new DicoHostileAudit(),
                    new ValCategorie { Id = 5, Nom = "cinq" },
                },
            };
            ctx.Zone.Children.Add(listeDyn);
            await ctx.PomperAsync();
            listeDyn.Measure(new Size(300, 120));
            listeDyn.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(listeDyn).Select(x => x.Text).Contains("cinq"),
                "ListBox dynamique : texte DMP initial absent");
            VerifierSansTrace("ListBox dynamique DMP initial");
            listeDyn.DisplayMemberPath = null;
            await ctx.PomperAsync();
            listeDyn.ItemTemplate = modele;
            await ctx.PomperAsync();
            listeDyn.Measure(new Size(300, 120));
            listeDyn.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(listeDyn).Select(x => x.Text).Contains("M:cinq"),
                "ListBox dynamique : template dynamique non appliqué");
            VerifierSansTrace("ListBox ItemTemplate dynamique");
            listeDyn.ItemTemplate = null;
            await ctx.PomperAsync();
            listeDyn.Measure(new Size(300, 120));
            listeDyn.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            ctx.Verifier(listeDyn.ItemTemplateSelector?.GetType().Name == "SelecteurTexteAfficheGarde",
                $"ListBox dynamique : sélecteur gardé non reposé après retrait du template (relu {listeDyn.ItemTemplateSelector?.GetType().Name ?? "null"})");
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(listeDyn).Select(x => x.Text).Contains("cinq"),
                "ListBox dynamique : texte gardé absent après retrait du template");
            VerifierSansTrace("ListBox ItemTemplate retiré");
            listeDyn.DisplayMemberPath = "Nom";
            await ctx.PomperAsync();
            listeDyn.Measure(new Size(300, 120));
            listeDyn.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(listeDyn).Select(x => x.Text).Contains("cinq"),
                "ListBox dynamique : DMP reposé non décidé par le gardé");
            VerifierSansTrace("ListBox DMP reposé");

            // 8) Sélecteur consommateur jamais retiré :
            // il rend SEL:, le template gagne quand il
            // arrive (combo consommateur : trace de
            // parité native, repère réinitialisé), le
            // sélecteur est réutilisé au retrait.
            var listeSel = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                ItemsSource = new List<object> { new ValCategorie { Id = 6, Nom = "six" } },
            };
            var selecteurConsommateur = new SelecteurPrefixeAudit();
            listeSel.ItemTemplateSelector = selecteurConsommateur;
            ctx.Zone.Children.Add(listeSel);
            await ctx.PomperAsync();
            listeSel.Measure(new Size(300, 120));
            listeSel.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(listeSel).Select(x => x.Text).Contains("SEL:six"),
                "ListBox sélecteur consommateur : texte SEL: absent");
            VerifierSansTrace("ListBox sélecteur consommateur");
            listeSel.ItemTemplate = modele;
            await ctx.PomperAsync();
            listeSel.Measure(new Size(300, 120));
            listeSel.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(listeSel).Select(x => x.Text).Contains("M:six"),
                "ListBox sélecteur consommateur : le template ne gagne pas");
            ctx.Verifier(ReferenceEquals(listeSel.ItemTemplateSelector, selecteurConsommateur),
                "ListBox sélecteur consommateur : sélecteur retiré/écrasé par le template");
            repere = ecouteur.Erreurs.Count;
            listeSel.ItemTemplate = null;
            await ctx.PomperAsync();
            listeSel.Measure(new Size(300, 120));
            listeSel.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(listeSel).Select(x => x.Text).Contains("SEL:six"),
                "ListBox sélecteur consommateur : sélecteur non réutilisé après retrait du template");
            VerifierSansTrace("ListBox sélecteur consommateur réutilisé");

            // 9) TabControl données + ItemTemplate :
            // changements de sélection sans trace.
            var texteOnglet = new FrameworkElementFactory(typeof(TextBlock));
            texteOnglet.SetBinding(TextBlock.TextProperty,
                new System.Windows.Data.Binding("Nom") { StringFormat = "T:{0}" });
            var modeleOnglet = new DataTemplate { VisualTree = texteOnglet };
            modeleOnglet.Seal();
            var ongletsDonnees = new TabControlCustom
            {
                Width = 300,
                Height = 140,
                ItemTemplate = modeleOnglet,
                ItemsSource = new List<object>
                {
                    new ValCategorie { Id = 7, Nom = "sept" },
                    new ValCategorie { Id = 8, Nom = "huit" },
                },
            };
            ctx.Zone.Children.Add(ongletsDonnees);
            await ctx.PomperAsync();
            ongletsDonnees.Measure(new Size(300, 140));
            ongletsDonnees.Arrange(new Rect(0, 0, 300, 140));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(ongletsDonnees).Select(x => x.Text).Contains("T:sept"),
                "TabControl données : contenu T:sept absent");
            VerifierSansTrace("TabControl données ItemTemplate");
            ongletsDonnees.SelectedIndex = 1;
            await ctx.PomperAsync();
            ongletsDonnees.Measure(new Size(300, 140));
            ongletsDonnees.Arrange(new Rect(0, 0, 300, 140));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(ongletsDonnees).Select(x => x.Text).Contains("T:huit"),
                "TabControl données : contenu T:huit absent après sélection");
            VerifierSansTrace("TabControl données sélection 1");
            ongletsDonnees.SelectedIndex = 0;
            await ctx.PomperAsync();
            VerifierSansTrace("TabControl données sélection 0");

            // 10) TabControl : sélecteur consommateur
            // dynamique honoré par le contenu sélectionné
            // sans changement de sélection.
            ongletsDonnees.ItemTemplate = null;
            await ctx.PomperAsync();
            var selecteurOnglet = new SelecteurPrefixeAudit();
            ongletsDonnees.ItemTemplateSelector = selecteurOnglet;
            await ctx.PomperAsync();
            ctx.Verifier(ReferenceEquals(ongletsDonnees.SelectedContentTemplateSelector, selecteurOnglet),
                "TabControl sélecteur dynamique : SelectedContentTemplateSelector non mis à jour sans changement de sélection");
            ongletsDonnees.Measure(new Size(300, 140));
            ongletsDonnees.Arrange(new Rect(0, 0, 300, 140));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(ongletsDonnees).Select(x => x.Text).Contains("SEL:sept"),
                "TabControl sélecteur dynamique : contenu SEL:sept absent sans changement de sélection");
            VerifierSansTrace("TabControl sélecteur dynamique");

            // 11) TabControl ItemsSource de TabItems :
            // aucun sélecteur imposé, zéro Error 26.
            var ongletsSource = new TabControlCustom
            {
                Width = 300,
                Height = 140,
                ItemsSource = new List<TabItem>
                {
                    new TabItem { Header = "SourceUn", Content = "page source un" },
                    new TabItem { Header = "SourceDeux", Content = "page source deux" },
                },
            };
            ctx.Zone.Children.Add(ongletsSource);
            await ctx.PomperAsync();
            ongletsSource.Measure(new Size(300, 140));
            ongletsSource.Arrange(new Rect(0, 0, 300, 140));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(ongletsSource).Select(x => x.Text).Contains("SourceUn"),
                "TabControl ItemsSource TabItems : en-tête absent");
            VerifierSansTrace("TabControl ItemsSource TabItems");

            // 12) Expander HeaderTemplate/ContentTemplate
            // dynamiques : zéro trace, templates gagnent,
            // retrait propre.
            var expander = new ExpanderCustom { Width = 260, Header = "titre", Content = "texte", IsExpanded = true };
            ctx.Zone.Children.Add(expander);
            await ctx.PomperAsync();
            var texteEntete = new FrameworkElementFactory(typeof(TextBlock));
            texteEntete.SetValue(TextBlock.TextProperty, "modele-entete");
            var modeleEntete = new DataTemplate { VisualTree = texteEntete };
            modeleEntete.Seal();
            var texteContenu = new FrameworkElementFactory(typeof(TextBlock));
            texteContenu.SetValue(TextBlock.TextProperty, "modele-contenu");
            var modeleContenu = new DataTemplate { VisualTree = texteContenu };
            modeleContenu.Seal();
            expander.HeaderTemplate = modeleEntete;
            expander.ContentTemplate = modeleContenu;
            await ctx.PomperAsync();
            expander.Measure(new Size(260, 200));
            expander.Arrange(new Rect(0, 0, 260, 200));
            await ctx.PomperAsync();
            List<string> textesExpander = ValAide.TrouverTous<TextBlock>(expander).Select(x => x.Text).ToList();
            ctx.Verifier(textesExpander.Contains("modele-entete") && textesExpander.Contains("modele-contenu"),
                $"Expander templates dynamiques : textes [{string.Join(" | ", textesExpander)}]");
            VerifierSansTrace("Expander templates dynamiques");
            expander.HeaderTemplate = null;
            expander.ContentTemplate = null;
            await ctx.PomperAsync();
            expander.Measure(new Size(260, 200));
            expander.Arrange(new Rect(0, 0, 260, 200));
            await ctx.PomperAsync();
            List<string> textesExpander2 = ValAide.TrouverTous<TextBlock>(expander).Select(x => x.Text).ToList();
            ctx.Verifier(textesExpander2.Contains("titre") && textesExpander2.Contains("texte"),
                $"Expander templates retirés : textes [{string.Join(" | ", textesExpander2)}]");
            VerifierSansTrace("Expander templates retirés");

            // 13) TabItem explicite : HeaderTemplate
            // dynamique (résiduels 2026-12-06). Avant : le
            // descripteur retirait le gardé après la
            // propagation de liaison — une trace Error 25
            // par pose. La coercition pré-commit retire le
            // gardé avant le commit : zéro trace, le
            // template gagne ; retiré, le gardé est reposé
            // et l'en-tête gardé revient, zéro trace.
            var ongletsDyn = new TabControlCustom { Width = 300, Height = 140 };
            var ongletDyn = new TabItem { Header = "dyn", Content = "page dyn" };
            ongletsDyn.Items.Add(ongletDyn);
            ongletsDyn.Items.Add(new TabItem { Header = "fixe", Content = "page fixe" });
            ctx.Zone.Children.Add(ongletsDyn);
            await ctx.PomperAsync();
            ongletsDyn.Measure(new Size(300, 140));
            ongletsDyn.Arrange(new Rect(0, 0, 300, 140));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(ongletsDyn).Select(x => x.Text).Contains("dyn"),
                "TabItem dynamique : en-tête gardé initial absent");
            VerifierSansTrace("TabItem dynamique initial");
            var texteEnteteOnglet = new FrameworkElementFactory(typeof(TextBlock));
            texteEnteteOnglet.SetValue(TextBlock.TextProperty, "modele-onglet");
            var modeleEnteteOnglet = new DataTemplate { VisualTree = texteEnteteOnglet };
            modeleEnteteOnglet.Seal();
            ongletDyn.HeaderTemplate = modeleEnteteOnglet;
            await ctx.PomperAsync();
            ongletsDyn.Measure(new Size(300, 140));
            ongletsDyn.Arrange(new Rect(0, 0, 300, 140));
            await ctx.PomperAsync();
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(ongletsDyn).Select(x => x.Text).Contains("modele-onglet"),
                "TabItem dynamique : HeaderTemplate dynamique non appliqué");
            ctx.Verifier(ongletDyn.HeaderTemplateSelector == null,
                $"TabItem dynamique : sélecteur gardé non retiré avant le template (relu {ongletDyn.HeaderTemplateSelector?.GetType().Name ?? "null"})");
            VerifierSansTrace("TabItem HeaderTemplate dynamique");
            ongletDyn.HeaderTemplate = null;
            await ctx.PomperAsync();
            ongletsDyn.Measure(new Size(300, 140));
            ongletsDyn.Arrange(new Rect(0, 0, 300, 140));
            await ctx.PomperAsync();
            ctx.Verifier(ongletDyn.HeaderTemplateSelector?.GetType().Name == "SelecteurTexteAfficheGarde",
                $"TabItem dynamique : sélecteur gardé non reposé après retrait du template (relu {ongletDyn.HeaderTemplateSelector?.GetType().Name ?? "null"})");
            ctx.Verifier(ValAide.TrouverTous<TextBlock>(ongletsDyn).Select(x => x.Text).Contains("dyn"),
                "TabItem dynamique : en-tête gardé absent après retrait du template");
            VerifierSansTrace("TabItem HeaderTemplate retiré");

            // 13) Repose du gardé après exception consommateur
            // (re-vérification 2026-12-06) : SansSelecteurGarde
            // reposait le gardé après action() dans le try —
            // un handler SelectionChanged qui lève pendant la
            // mise à jour native laissait le sélecteur retiré
            // et les en-têtes générés sans garde hostile.
            var ongletsEx = new TabControlCustom
            {
                Width = 300,
                Height = 160,
                ItemTemplate = modele,
                ItemsSource = new List<object>
                {
                    new ValCategorie { Id = 1, Nom = "un" },
                    new ValCategorie { Id = 2, Nom = "deux" },
                },
            };
            ctx.Zone.Children.Add(ongletsEx);
            await ctx.PomperAsync();
            bool leve = false;
            void HandlerLevant(object? s2, SelectionChangedEventArgs e2)
            {
                if (!leve) { leve = true; throw new InvalidOperationException("handler consommateur (filet S1)"); }
            }
            ongletsEx.SelectionChanged += HandlerLevant;
            try { ongletsEx.SelectedIndex = 1; }
            catch (InvalidOperationException) { /* attendu : le handler lève */ }
            ongletsEx.SelectionChanged -= HandlerLevant;
            await ctx.PomperAsync();
            ctx.Verifier(leve, "TabControl exception handler : le handler n'a pas levé (filet inopérant)");
            ctx.Verifier(ongletsEx.ItemTemplateSelector != null,
                "TabControl exception handler : sélecteur gardé non reposé après l'exception (en-têtes sans garde)");
            ongletsEx.SelectedIndex = 0;
            await ctx.PomperAsync();
            VerifierSansTrace("TabControl exception handler");

            // 14) DMP hostile + ItemTemplate consommateur
            // (verdict Samuel 2026-12-08 : parité native) —
            // poser ItemTemplate sous DisplayMemberPath lève
            // InvalidOperationException à la pose, comme le
            // CheckTemplateSource natif ; l'affichage DMP
            // gardé reste en place (item hostile rendu sans
            // crash, item normal rendu par le chemin DMP),
            // durée de mesure bornée (pas de boucle de
            // layout type L2A-02), filet Dispatcher 0.
            var listeHostileModele = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                DisplayMemberPath = "Nom",
                ItemsSource = new List<object>
                {
                    new DicoHostileAudit(),
                    new ValCategorie { Id = 3, Nom = "trois" },
                },
            };
            bool leveModele = false;
            try { listeHostileModele.ItemTemplate = modele; }
            catch (InvalidOperationException) { leveModele = true; }
            ctx.Verifier(leveModele,
                "DMP hostile + ItemTemplate : InvalidOperationException attendue à la pose (parité native), aucune exception levée");
            ctx.Zone.Children.Add(listeHostileModele);
            await ctx.PomperAsync();
            long mesureHostile = ctx.Chronometrer("Mesure DMP hostile + ItemTemplate", () =>
            {
                listeHostileModele.Measure(new Size(300, 120));
                listeHostileModele.Arrange(new Rect(0, 0, 300, 120));
            });
            await ctx.PomperAsync();
            List<string> textesHostile = ValAide.TrouverTous<TextBlock>(listeHostileModele).Select(x => x.Text).ToList();
            ctx.Journal($"DMP hostile + ItemTemplate : mesure {mesureHostile} ms, traces binding {ecouteur.Erreurs.Count - repere}, textes [{string.Join(" | ", textesHostile)}]");
            // Parité native après le throw attrapé : la
            // valeur ItemTemplate reste commise (le throw
            // part du callback, après commit DP — natif
            // compris) et le template gagne au rendu ; l'item
            // hostile rend vide via le binding du template,
            // sans crash (filet Dispatcher 0).
            ctx.Verifier(textesHostile.Contains("M:trois"),
                $"DMP hostile + ItemTemplate : item normal non rendu par le template (parité native), textes [{string.Join(" | ", textesHostile)}]");
            ctx.Verifier(mesureHostile < 5000,
                $"DMP hostile + ItemTemplate : mesure {mesureHostile} ms, attendu < 5000 (boucle de layout ?)");
            repere = ecouteur.Erreurs.Count;

            // 15) Sélecteur de Style appliqué après le
            // premier OnApplyTemplate (re-vérification
            // 2026-12-06) : le gardé posé par
            // SetCurrentValue masquait un
            // ItemTemplateSelector venu d'un Style posé
            // ensuite (swap de Style) — aucun callback ne
            // le révélait et le rendu restait le texte
            // gardé. La sonde doit laisser le sélecteur de
            // style gagner.
            var selecteurStyle = new SelecteurPrefixeAudit();
            var listeStyle = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                ItemsSource = new List<object>
                {
                    new ValCategorie { Id = 1, Nom = "un" },
                    new ValCategorie { Id = 2, Nom = "deux" },
                },
            };
            ctx.Zone.Children.Add(listeStyle);
            await ctx.PomperAsync();
            listeStyle.Measure(new Size(300, 120));
            listeStyle.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            var styleSelecteur = new Style(typeof(ListBoxCustom));
            styleSelecteur.Setters.Add(new Setter(
                ItemsControl.ItemTemplateSelectorProperty, selecteurStyle));
            listeStyle.Style = styleSelecteur;
            await ctx.PomperAsync();
            listeStyle.Measure(new Size(300, 120));
            listeStyle.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            List<string> textesStyle = ValAide.TrouverTous<TextBlock>(listeStyle).Select(x => x.Text).ToList();
            ctx.Verifier(textesStyle.Contains("SEL:un") && textesStyle.Contains("SEL:deux"),
                $"ListBox sélecteur de Style après chargement : rendu gardé au lieu du style, textes [{string.Join(" | ", textesStyle)}]");
            VerifierSansTrace("ListBox sélecteur de Style");

            // 16) Warning 9 ResourceDictionary (audit partie B,
            // 2026-12-06) : les résolutions multi-sources par
            // clé string (TagBox, ScrollViewer) sondaient
            // TryFindResource avant leurs sondes Contains —
            // un Warning 9 par instance, clé de thème
            // invisible à TryFindResource. Marche Contains
            // sans trace (RessourceTraceHelper) : zéro
            // Warning 9 sur les chemins librairie. Les
            // DataTemplateKey, eux, sont la parité native
            // (le présentateur natif fait la même marche
            // implicite) : bornés par comparaison au ListBox
            // natif témoin, pas à zéro.
            repereRessources = ecouteurRessources.Messages.Count;

            // 16a) TagBox : pastilles -> TagPillStyle +
            // TagRemoveButtonTemplate résolus sans trace.
            var tagsAudit = new TagBoxCustom { Width = 300 };
            ctx.Zone.Children.Add(tagsAudit);
            await ctx.PomperAsync();
            ctx.Verifier(tagsAudit.TryAddTag("un") && tagsAudit.TryAddTag("deux"),
                "TagBox bloc 16 : TryAddTag refusé");
            await ctx.PomperAsync();
            tagsAudit.UpdateLayout();
            await ctx.PomperAsync();
            ctx.Verifier(tagsAudit.Tags!.Count == 2,
                $"TagBox bloc 16 : {tagsAudit.Tags.Count} pastille(s), attendu 2");
            VerifierSansWarning9("TagBox pastilles", "TagPillStyle", "TagRemoveButtonTemplate");
            VerifierSansTrace("TagBox pastilles");

            // 16b) ScrollViewer, template consommateur avec
            // PART_Track sans pastille : le filet pose Thumb
            // + boutons de page depuis les ressources XAML
            // partagées, sans Warning 9.
            var pisteVide = new FrameworkElementFactory(typeof(Track));
            pisteVide.Name = "PART_Track";
            var grilleBarre = new FrameworkElementFactory(typeof(Grid));
            grilleBarre.AppendChild(pisteVide);
            var modeleBarre = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grilleBarre };
            var presentateurContenu = new FrameworkElementFactory(typeof(ScrollContentPresenter));
            presentateurContenu.Name = "PART_ScrollContentPresenter";
            var barreAudit = new FrameworkElementFactory(typeof(ScrollBar));
            barreAudit.Name = "PART_VerticalScrollBar";
            barreAudit.SetValue(Control.TemplateProperty, modeleBarre);
            barreAudit.SetValue(ScrollBar.OrientationProperty, Orientation.Vertical);
            var grilleViewer = new FrameworkElementFactory(typeof(Grid));
            grilleViewer.AppendChild(presentateurContenu);
            grilleViewer.AppendChild(barreAudit);
            var modeleViewer = new ControlTemplate(typeof(ScrollViewerCustom)) { VisualTree = grilleViewer };
            var viewerAudit = new ScrollViewerCustom
            {
                Width = 300,
                Height = 120,
                Content = new Border { Height = 1000, Background = Brushes.LightGray },
            };
            var styleViewer = new Style(typeof(ScrollViewerCustom), viewerAudit.Style);
            styleViewer.Setters.Add(new Setter(Control.TemplateProperty, modeleViewer));
            viewerAudit.Style = styleViewer;
            ctx.Zone.Children.Add(viewerAudit);
            await ctx.PomperAsync();
            viewerAudit.UpdateLayout();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(50);
            await ctx.PomperAsync();
            ScrollBar? barreTrouvee = ValAide.Partie<ScrollBar>(viewerAudit, "PART_VerticalScrollBar");
            Track? pisteTrouvee = barreTrouvee?.Template?.FindName("PART_Track", barreTrouvee) as Track;
            ctx.Verifier(pisteTrouvee?.Thumb?.Template != null,
                "ScrollViewer bloc 16 : pastille du filet sans template (résolution ScrollBarThumbTemplate échouée)");
            ctx.Verifier(pisteTrouvee?.DecreaseRepeatButton?.Style != null
                && pisteTrouvee?.IncreaseRepeatButton?.Style != null,
                "ScrollViewer bloc 16 : boutons de page du filet sans style (résolution ScrollBarPageButtonStyle échouée)");
            VerifierSansWarning9("ScrollViewer filet barre", "ScrollBarThumbTemplate", "ScrollBarPageButtonStyle");
            VerifierSansTrace("ScrollViewer filet barre");

            // 16c) DataTemplateKey : zéro Warning 9
            // (triage run 97c6278). La sonde d'implicite du
            // sélecteur gardé remontait types de base ET
            // interfaces par TryFindResource : un Warning 9
            // par clé manquée (x2 380 sur items string dans
            // la sortie VS du run). Le natif
            // (ContentPresenter.DefaultSelector ->
            // FindTemplateResourceInternal, sources WPF)
            // sonde le type concret puis ses types de base
            // (arrêt avant object), par indexeur de
            // dictionnaire, en silence — et ne sonde jamais
            // les interfaces. Sonde alignée : Contains sans
            // trace, même périmètre. Témoin natif à zéro
            // aussi (preuve du périmètre silencieux natif).
            int CompterW9Cles() => ecouteurRessources.Messages.Count(m => m.Contains("DataTemplateKey"));
            int w9AvantNatif = CompterW9Cles();
            var listeNative = new ListBox
            {
                Width = 300,
                Height = 120,
                ItemsSource = Enumerable.Range(0, 20).Select(i => $"natif {i}").ToList(),
            };
            ctx.Zone.Children.Add(listeNative);
            await ctx.PomperAsync();
            listeNative.Measure(new Size(300, 120));
            listeNative.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            int w9Natif = CompterW9Cles() - w9AvantNatif;
            int w9AvantGarde = CompterW9Cles();
            var listeGardee = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                ItemsSource = Enumerable.Range(0, 20).Select(i => $"garde {i}").ToList(),
            };
            ctx.Zone.Children.Add(listeGardee);
            await ctx.PomperAsync();
            listeGardee.Measure(new Size(300, 120));
            listeGardee.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            int w9Garde = CompterW9Cles() - w9AvantGarde;
            int conteneursGardes = ValAide.TrouverTous<ListBoxItem>(listeGardee).Count;
            ctx.Journal($"DataTemplateKey Warning 9 : natif {w9Natif}, gardé {w9Garde} pour {conteneursGardes} conteneur(s) réalisé(s)");
            ctx.Verifier(conteneursGardes > 0, "DataTemplateKey bloc 16 : aucun conteneur gardé réalisé");
            ctx.VerifierEgal(0, w9Natif,
                "DataTemplateKey : le ListBox natif témoin trace des Warning 9 (périmètre natif à re-prouver)");
            ctx.VerifierEgal(0, w9Garde,
                "DataTemplateKey : la sonde gardée trace encore des Warning 9 (TryFindResource résiduel ?)");
            // Items à interfaces multiples (string en a 9) :
            // zéro trace aussi sur un type consommateur à
            // interfaces, et rendu du texte gardé intact.
            var listeInterfaces = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                ItemsSource = new List<object> { new MarqueAudit { Nom = "iface" } },
            };
            ctx.Zone.Children.Add(listeInterfaces);
            await ctx.PomperAsync();
            listeInterfaces.Measure(new Size(300, 120));
            listeInterfaces.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            ctx.VerifierEgal(0, CompterW9Cles() - w9AvantGarde - w9Garde,
                "DataTemplateKey : Warning 9 sur item à interfaces (marche d'interfaces résiduelle ?)");
            VerifierSansTrace("DataTemplateKey zéro Warning 9");

            // Template implicite d'interface : parité native
            // (le présentateur natif ne sonde pas les
            // interfaces — FindTemplateResourceInternal ne
            // construit que les clés type + types de base).
            // Même ressource posée, même item : le rendu
            // gardé doit égaler le rendu natif, quel qu'il
            // soit (template honoré des deux côtés ou texte
            // par défaut des deux côtés).
            var texteMarque = new FrameworkElementFactory(typeof(TextBlock));
            texteMarque.SetBinding(TextBlock.TextProperty,
                new System.Windows.Data.Binding("Nom") { StringFormat = "I:{0}" });
            var modeleMarque = new DataTemplate(typeof(IMarqueAudit)) { VisualTree = texteMarque };
            modeleMarque.Seal();
            ctx.Zone.Resources[new DataTemplateKey(typeof(IMarqueAudit))] = modeleMarque;
            var listeMarqueNative = new ListBox
            {
                Width = 300,
                Height = 120,
                ItemsSource = new List<object> { new MarqueAudit { Nom = "iface" } },
            };
            ctx.Zone.Children.Add(listeMarqueNative);
            await ctx.PomperAsync();
            listeMarqueNative.Measure(new Size(300, 120));
            listeMarqueNative.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            List<string> textesMarqueNative = ValAide.TrouverTous<TextBlock>(listeMarqueNative).Select(x => x.Text).ToList();
            var listeMarque = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                ItemsSource = new List<object> { new MarqueAudit { Nom = "iface" } },
            };
            ctx.Zone.Children.Add(listeMarque);
            await ctx.PomperAsync();
            listeMarque.Measure(new Size(300, 120));
            listeMarque.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            List<string> textesMarque = ValAide.TrouverTous<TextBlock>(listeMarque).Select(x => x.Text).ToList();
            ctx.Journal($"Template implicite d'interface : natif [{string.Join(" | ", textesMarqueNative)}], gardé [{string.Join(" | ", textesMarque)}]");
            ctx.Verifier(textesMarqueNative.Count > 0 && textesMarque.SequenceEqual(textesMarqueNative),
                $"Template implicite d'interface : parité native rompue, natif [{string.Join(" | ", textesMarqueNative)}], gardé [{string.Join(" | ", textesMarque)}]");
            VerifierSansTrace("Template implicite interface");
            VerifierSansWarning9("Template implicite interface", "DataTemplateKey");

            // 17) Data Error 4 (triage run 97c6278) : le
            // binding ItemCornerRadius du template de ligne
            // en FindAncestor ListBoxCustom traçait
            // « Cannot find source » quand un conteneur était
            // préparé hors arbre. Deux chemins prouvés :
            // (a) le RecyclableWrapper natif (lecture
            // AutomationId d'un item non réalisé ->
            // GetAutomationIdCore de base -> conteneur créé
            // détaché -> PrepareContainerForItem -> notre
            // ApplyTemplate de pastille instanciait le
            // template de ligne hors arbre) ; (b) le
            // recyclage par défilement (conteneurs préparés
            // avant insertion au panneau). Correctif :
            // binding en Source directe + pas d'ApplyTemplate
            // sur conteneur détaché. Zéro Error 4 (le
            // écouteur capture maintenant l'id 4) et
            // pastilles d'item toujours rendues.
            var listeRecyclage = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                DisplayMemberPath = "Nom",
                ItemBadgeTextPath = "Badge",
                ItemCornerRadius = new CornerRadius(6),
            };
            var itemsRecyclage = new System.Collections.ObjectModel.ObservableCollection<ConversationBadgeAudit>();
            for (int i = 0; i < 60; i++) itemsRecyclage.Add(new ConversationBadgeAudit($"item-{i}", i % 3 == 0 ? "1" : null));
            listeRecyclage.ItemsSource = itemsRecyclage;
            ctx.Zone.Children.Add(listeRecyclage);
            await ctx.PomperAsync();
            listeRecyclage.Measure(new Size(300, 120));
            listeRecyclage.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            // (a) AutomationId d'un item non réalisé par le
            // chemin client réel (FindItemByProperty par nom
            // vide -> provider -> GetPropertyValue).
            AutomationPeer peerRecyclage = UiaAide.PeerDe(listeRecyclage);
            var conteneurItems = peerRecyclage.GetPattern(PatternInterface.ItemContainer) as IItemContainerProvider
                ?? throw new AnomalieException("Bloc 17 : ItemContainer absent sur ListBoxCustom");
            IRawElementProviderSimple? fournisseurLointain = conteneurItems.FindItemByProperty(null,
                System.Windows.Automation.AutomationElementIdentifiers.NameProperty.Id, "item-55");
            ctx.Verifier(fournisseurLointain != null, "Bloc 17 : item-55 introuvable par FindItemByProperty");
            _ = fournisseurLointain!.GetPropertyValue(
                System.Windows.Automation.AutomationElementIdentifiers.AutomationIdProperty.Id);
            await ctx.PomperAsync();
            // (b) Recyclage : saut de sélection + défilement
            // (conteneurs recyclés, préparés hors arbre).
            listeRecyclage.SelectedIndex = 55;
            await ctx.PomperAsync();
            listeRecyclage.ScrollIntoView(itemsRecyclage[55]);
            await ctx.PomperAsync();
            listeRecyclage.SelectedIndex = 2;
            await ctx.PomperAsync();
            listeRecyclage.ScrollIntoView(itemsRecyclage[2]);
            await ctx.PomperAsync();
            // Pastilles d'item rendues après recyclage (le
            // garde détaché ne doit pas les perdre : filet
            // Loaded de PrepareContainerForItemOverride).
            listeRecyclage.SelectedIndex = 0;
            await ctx.PomperAsync();
            listeRecyclage.ScrollIntoView(itemsRecyclage[0]);
            await ctx.PomperAsync();
            List<string> textesPastilles = ValAide.TrouverTous<TextBlock>(listeRecyclage).Select(x => x.Text).ToList();
            ctx.Verifier(textesPastilles.Contains("1"),
                $"Bloc 17 : pastille d'item absente après recyclage, textes [{string.Join(" | ", textesPastilles.Take(8))}]");
            VerifierSansTrace("Bloc 17 recyclage + RecyclableWrapper");
            VerifierSansWarning9("Bloc 17", "DataTemplateKey");

            // 18) Repli par contenu (R-07, re-vérification
            // adverse 2026-12-07) : un conteneur passé en
            // repli texte gardé (item énumérable hostile,
            // Binding Nom absent → énumération hostile)
            // doit retrouver le template consommateur
            // quand son contenu redevient sain (recyclage
            // par remplacement dans la source), et
            // re-replier sans crash au retour hostile.
            var sourceRepli = new System.Collections.ObjectModel.ObservableCollection<object>
            {
                new DicoHostileAudit(),
                new ValCategorie { Id = 18, Nom = "sain" },
            };
            var listeRepli = new ListBoxCustom
            {
                Width = 300,
                Height = 120,
                ItemTemplate = modele,
                ItemsSource = sourceRepli,
            };
            ctx.Zone.Children.Add(listeRepli);
            await ctx.PomperAsync();
            listeRepli.Measure(new Size(300, 120));
            listeRepli.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            List<string> textesRepli1 = ValAide.TrouverTous<TextBlock>(listeRepli).Select(x => x.Text).ToList();
            ctx.Verifier(textesRepli1.Contains("M:sain"),
                $"Bloc 18 : template consommateur absent sur item sain, textes [{string.Join(" | ", textesRepli1)}]");
            sourceRepli[0] = new ValCategorie { Id = 19, Nom = "remplace" };
            await ctx.PomperAsync();
            listeRepli.Measure(new Size(300, 120));
            listeRepli.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            List<string> textesRepli2 = ValAide.TrouverTous<TextBlock>(listeRepli).Select(x => x.Text).ToList();
            ctx.Verifier(textesRepli2.Contains("M:remplace"),
                $"Bloc 18 : repli collant — template non restauré après recyclage hostile→bénin, textes [{string.Join(" | ", textesRepli2)}]");
            sourceRepli[0] = new DicoHostileAudit();
            await ctx.PomperAsync();
            listeRepli.Measure(new Size(300, 120));
            listeRepli.Arrange(new Rect(0, 0, 300, 120));
            await ctx.PomperAsync();
            List<string> textesRepli3 = ValAide.TrouverTous<TextBlock>(listeRepli).Select(x => x.Text).ToList();
            ctx.Verifier(!textesRepli3.Contains("M:remplace") && textesRepli3.Contains("M:sain"),
                $"Bloc 18 : retour hostile — textes [{string.Join(" | ", textesRepli3)}]");
            VerifierSansTrace("Bloc 18 repli par contenu");
        }
        finally
        {
            source.Listeners.Remove(ecouteur);
            source.Switch.Level = niveauAvant;
            sourceRessources.Listeners.Remove(ecouteurRessources);
            sourceRessources.Switch.Level = niveauRessourcesAvant;
        }
    }
}

// =====================================================================
// VAL-53 — SliderCustom : Ticks, IsDirectionReversed, bornes ±1e308
// =====================================================================
public sealed class ValSliderTicksInverseBornes : ScenarioBase
{
    public override string Id => "VAL-53";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Slider : snap sur Ticks explicites, IsDirectionReversed (rendu + drag), bornes ±1e308 sans crash";
    public override string Controle => "SliderCustom";
    public override string Description =>
        "Ticks {0,25,50,75,100} + IsSnapToTickEnabled : le snap suit les ticks explicites et ignore " +
        "TickFrequency (parité Slider.SnapToTick), au drag comme au mécanisme ApplySnap. " +
        "IsDirectionReversed inverse la position de la pastille et le sens du drag. " +
        "Minimum=-1e308 / Maximum=1e308 : étendue +Infini, ratio NaN — le rendu ne lève plus " +
        "(Thickness(NaN) crashait le layout).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Value = 0, Width = 300 };
        ctx.Zone.Children.Add(slider);
        await ctx.PomperAsync();

        // --- Snap sur Ticks explicites (mécanisme, déterministe) ---
        slider.Ticks = new DoubleCollection { 0, 25, 50, 75, 100 };
        slider.TickFrequency = 10; // doit être ignoré quand Ticks est non vide
        slider.IsSnapToTickEnabled = true;
        MethodInfo applySnap = typeof(SliderCustom).GetMethod("ApplySnap",
            BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new AnomalieException("ApplySnap introuvable par réflexion");
        double Snap(double v) => (double)applySnap.Invoke(slider, new object[] { v })!;
        ctx.VerifierEgal(25.0, Snap(30), "ApplySnap(30) sur Ticks");
        ctx.VerifierEgal(50.0, Snap(37.5), "ApplySnap(37.5) égalité -> tick suivant");
        ctx.VerifierEgal(50.0, Snap(62), "ApplySnap(62) sur Ticks");
        ctx.VerifierEgal(75.0, Snap(63), "ApplySnap(63) sur Ticks");
        ctx.VerifierEgal(100.0, Snap(100), "ApplySnap(100) sur Ticks");
        ctx.VerifierEgal(0.0, Snap(-5), "ApplySnap(-5) borné au premier tick");

        // --- Snap au drag réel (événement DragDelta levé) ---
        Thumb? pastille = ValAide.Partie<Thumb>(slider, "PART_Thumb");
        Border? piste = ValAide.Partie<Border>(slider, "PART_Track");
        ctx.Verifier(pastille != null && piste != null, "Slider : PART_Thumb/PART_Track introuvables");
        double travel = Math.Max(0, piste!.ActualWidth - slider.ThumbSize);
        ctx.Verifier(travel > 0, $"Slider : travel nul (piste {piste.ActualWidth}, ThumbSize {slider.ThumbSize})");
        slider.Value = 0;
        await ctx.PomperAsync();
        pastille!.RaiseEvent(new DragDeltaEventArgs(0.30 * travel, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        await ctx.PomperAsync();
        ctx.VerifierEgal(25.0, slider.Value, "Drag 30 % avec Ticks : Value snappée à 25 (pas 30)");

        // --- IsDirectionReversed : rendu miroir ---
        slider.IsSnapToTickEnabled = false;
        slider.Ticks = null;
        slider.Value = 25;
        await ctx.PomperAsync();
        double margeNormale = pastille.Margin.Left;
        slider.IsDirectionReversed = true;
        await ctx.PomperAsync();
        double margeInversee = pastille.Margin.Left;
        ctx.Journal($"Pastille Value=25 : marge normale {margeNormale:F1}, inversée {margeInversee:F1}, travel {travel:F1}");
        ctx.Verifier(margeInversee > margeNormale,
            $"IsDirectionReversed : marge {margeInversee:F1} devrait dépasser la normale {margeNormale:F1}");
        ctx.Verifier(Math.Abs(margeNormale + margeInversee - travel) < 1.5,
            $"IsDirectionReversed : marges {margeNormale:F1}+{margeInversee:F1} != travel {travel:F1}");

        // --- IsDirectionReversed : drag inversé ---
        slider.Value = 50;
        await ctx.PomperAsync();
        pastille.RaiseEvent(new DragDeltaEventArgs(0.10 * travel, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        await ctx.PomperAsync();
        ctx.Verifier(ValAide.PresqueEgal(slider.Value, 40),
            $"Drag inversé +10 % : Value {slider.Value}, attendu 40 (sens inversé)");
        slider.IsDirectionReversed = false;
        slider.Value = 50;
        await ctx.PomperAsync();
        pastille.RaiseEvent(new DragDeltaEventArgs(0.10 * travel, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        await ctx.PomperAsync();
        ctx.Verifier(ValAide.PresqueEgal(slider.Value, 60),
            $"Drag normal +10 % : Value {slider.Value}, attendu 60");

        // --- Bornes ±1e308 : ratio NaN gardé, aucun crash layout ---
        slider.Minimum = -1e308;
        slider.Maximum = 1e308;
        foreach (double v in new[] { 1e308, 0.0, -1e308 })
        {
            slider.Value = v;
            await ctx.PomperAsync();
            slider.Measure(new Size(300, 40));
            slider.Arrange(new Rect(0, 0, 300, 40));
            await ctx.PomperAsync();
            ctx.Verifier(double.IsFinite(pastille.Margin.Left),
                $"Bornes ±1e308, Value={v} : marge pastille {pastille.Margin.Left} non finie");
            ctx.Verifier(double.IsFinite(slider.DesiredSize.Width) && double.IsFinite(slider.DesiredSize.Height),
                $"Bornes ±1e308, Value={v} : DesiredSize non fini");
        }
        ctx.VerifierEgal(0.0, pastille.Margin.Left, "Value=-1e308 : pastille au départ");
    }
}

// =====================================================================
// VAL-54 — PaginationCustom : restauration du focus
// =====================================================================
public sealed class ValPaginationFocusRestaure : ScenarioBase
{
    public override string Id => "VAL-54";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Pagination : le focus clavier survit à la reconstruction des boutons";
    public override string Controle => "PaginationCustom";
    public override string Description =>
        "RebuildButtons détruit et recrée les boutons à chaque changement de page : le focus clavier " +
        "devenait orphelin (famille VAL-25). Le Tag du bouton focalisé est restauré après " +
        "reconstruction ; si le bouton a disparu (TotalPages réduit), le focus retombe sur le bouton " +
        "de la page courante, jamais à null.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    private static Button? BoutonParTag(PaginationCustom pag, int tag)
        => ValAide.TrouverTous<Button>(pag).FirstOrDefault(b => b.Tag is int t && t == tag && b.IsEnabled);

    private static int? TagFocalise()
        => Keyboard.FocusedElement is Button b && b.Tag is int t ? t : null;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var pag = new PaginationCustom { TotalPages = 10, CurrentPage = 5, MaxVisiblePages = 5, Width = 500 };
        ctx.Zone.Children.Add(pag);
        await ctx.PomperAsync();

        // Fenêtre réelle (ComputeVisiblePages, total 10, max 5,
        // page 5) : 1, …, 4, 5, 6, …, 10 — le bouton 7 n'existe
        // pas à cette page (scénario réaligné round 5).
        Button? bouton6 = BoutonParTag(pag, 6);
        ctx.Verifier(bouton6 != null, "Pagination : bouton page 6 introuvable");
        bouton6!.Focus();
        await ctx.PomperAsync();
        ctx.VerifierEgal<int?>(6, TagFocalise(), "Focus initial sur le bouton 6");

        // Changement de page : reconstruction complète des boutons
        // (fenêtre page 6 : 1, …, 5, 6, 7, …, 10 — le bouton 6
        // existe encore, son focus doit être restauré).
        pag.CurrentPage = 6;
        await ctx.PomperAsync();
        ctx.Verifier(Keyboard.FocusedElement != null, "Pagination : focus orphelin après changement de page");
        ctx.VerifierEgal<int?>(6, TagFocalise(), "Focus restauré sur le Tag 6 après reconstruction");

        // Le bouton focalisé disparaît (TotalPages réduit) : repli
        // sur le bouton de la page courante.
        pag.TotalPages = 3;
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, pag.CurrentPage, "CurrentPage bornée à TotalPages=3");
        ctx.Verifier(Keyboard.FocusedElement != null, "Pagination : focus orphelin après réduction de TotalPages");
        ctx.VerifierEgal<int?>(3, TagFocalise(), "Focus replié sur le bouton de la page courante (3)");
    }
}

// =====================================================================
// VAL-55 — RadioButtonCustom : groupe logique + arbre profond
// =====================================================================
public sealed class ValRadioGroupeLogique : ScenarioBase
{
    public override string Id => "VAL-55";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "RadioButton : groupe sans nom scopé au parent logique ; flèches sur arbre profond sans débordement";
    public override string Controle => "RadioButtonCustom";
    public override string Description =>
        "Sans GroupName, le groupe natif est scopé au parent LOGIQUE : deux radios dans des panneaux " +
        "visuels différents mais sous le même parent logique se décochent mutuellement et la flèche " +
        "déplace sélection + focus de l'un à l'autre (SetCurrentValue, bindings préservés). La marche " +
        "du groupe est itérative (pile explicite) : 400 panneaux imbriqués ne débordent pas la pile. " +
        "Profondeur bornée par WPF lui-même : l'attache, le layout et le rendu récursionnent par niveau " +
        "visuel sans garde (OnIsVisibleChanged -> InvalidateForceInheritPropertyOnChildren -> " +
        "UpdateIsVisibleCache, sources dotnet/wpf) ; débordement observé vers 940 niveaux en Release " +
        "(2026-12-05), RadioButton natif identique — les frames du cycle sont Border/UIElement, notre " +
        "template n'ajoute aucun niveau au-dessus du radio. 400 niveaux = marge > 2x sous la limite WPF.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    /// <summary>
    /// Hôte logique pur : parent logique commun des deux radios
    /// (AddLogicalChild est protégé sur FrameworkElement), sans
    /// aucun enfant visuel. LogicalChildren énumère les radios
    /// pour que le groupe natif les retrouve aussi.
    /// </summary>
    private sealed class HoteLogique : FrameworkElement
    {
        private readonly List<object> _logiques = new();
        public void AjouterLogique(object enfant)
        {
            _logiques.Add(enfant);
            AddLogicalChild(enfant);
        }
        protected override IEnumerator LogicalChildren => _logiques.GetEnumerator();
    }

    /// <summary>Hôte visuel pur : enfants visuels sans parenté logique.</summary>
    private sealed class HoteVisuel : FrameworkElement
    {
        private readonly VisualCollection _visuels;
        public HoteVisuel() => _visuels = new VisualCollection(this);
        public void Ajouter(Visual v) => _visuels.Add(v);
        protected override int VisualChildrenCount => _visuels.Count;
        protected override Visual GetVisualChild(int index) => _visuels[index];
        protected override Size MeasureOverride(Size availableSize)
        {
            Size desire = new Size(0, 0);
            foreach (Visual v in _visuels)
                if (v is UIElement e)
                {
                    e.Measure(availableSize);
                    desire = new Size(Math.Max(desire.Width, e.DesiredSize.Width),
                                      Math.Max(desire.Height, e.DesiredSize.Height));
                }
            return desire;
        }
        protected override Size ArrangeOverride(Size finalSize)
        {
            foreach (Visual v in _visuels)
                if (v is UIElement e) e.Arrange(new Rect(finalSize));
            return finalSize;
        }
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- Même parent logique, panneaux visuels différents ---
        var grille = new Grid();
        grille.RowDefinitions.Add(new RowDefinition());
        grille.RowDefinitions.Add(new RowDefinition());
        var hote1 = new HoteVisuel();
        var hote2 = new HoteVisuel();
        Grid.SetRow(hote1, 0);
        Grid.SetRow(hote2, 1);
        grille.Children.Add(hote1);
        grille.Children.Add(hote2);
        var radioA = new RadioButtonCustom { Content = "A" };
        var radioB = new RadioButtonCustom { Content = "B" };
        hote1.Ajouter(radioA);
        hote2.Ajouter(radioB);
        var hoteLogique = new HoteLogique();
        grille.Children.Add(hoteLogique);
        hoteLogique.AjouterLogique(radioA);
        hoteLogique.AjouterLogique(radioB);
        ctx.Zone.Children.Add(grille);
        await ctx.PomperAsync();

        ctx.Verifier(ReferenceEquals(LogicalTreeHelper.GetParent(radioA), hoteLogique)
                     && ReferenceEquals(LogicalTreeHelper.GetParent(radioB), hoteLogique),
            "Montage : parent logique commun absent");
        ctx.Verifier(!ReferenceEquals(VisualTreeHelper.GetParent(radioA), VisualTreeHelper.GetParent(radioB)),
            "Montage : parents visuels identiques (le test ne prouverait rien)");

        radioA.IsChecked = true;
        await ctx.PomperAsync();
        radioB.IsChecked = true;
        await ctx.PomperAsync();
        ctx.Verifier(radioA.IsChecked == false && radioB.IsChecked == true,
            $"Groupe logique : cocher B doit décocher A (A={radioA.IsChecked}, B={radioB.IsChecked})");

        radioA.IsChecked = true;
        radioA.Focus();
        await ctx.PomperAsync();
        ValAide.LeverTouche(radioA, Key.Right);
        await ctx.PomperAsync();
        ctx.Verifier(radioB.IsChecked == true && radioA.IsChecked == false,
            $"Flèche droite : B coché/A décoché attendu (A={radioA.IsChecked}, B={radioB.IsChecked})");
        ctx.Verifier(ReferenceEquals(Keyboard.FocusedElement, radioB),
            "Flèche droite : le focus doit suivre sur B");

        // --- Arbre profond : marche itérative, pas de StackOverflow ---
        // Profondeur 400, pas 1200 : à 1200 Border imbriqués, WPF
        // déborde SA pile dès l'attache (cascade IsVisible récursive
        // par niveau, ~940 répétitions du cycle observées en Release
        // le 2026-12-05 ; layout et rendu récursionnent aussi). Le
        // RadioButton natif déborde à l'identique : le cycle ne
        // contient que des frames Border/UIElement. Notre marche de
        // groupe est itérative par construction (pile explicite,
        // RadioButtonCustom.RadiosDuGroupe) ; 400 niveaux prouvent
        // les flèches sur arbre profond sans tester la limite WPF.
        // Marge Debug = marge Release (vérifié 2026-12-05) : les
        // frames du cycle récursif sont toutes WPF (runtime
        // partagé optimisé, identique en F5 Debug) et notre code
        // n'est pas dans le cycle (marche itérative) — 400 niveaux
        // survivent donc dans les deux modes.
        var pile = new StackPanel();
        var profond1 = new RadioButtonCustom { Content = "P1" };
        var profond2 = new RadioButtonCustom { Content = "P2" };
        pile.Children.Add(profond1);
        pile.Children.Add(profond2);
        FrameworkElement courant = pile;
        for (int i = 0; i < 400; i++) courant = new Border { Child = courant };
        ctx.Zone.Children.Add(courant);
        await ctx.PomperAsync();

        profond1.IsChecked = true;
        profond1.Focus();
        await ctx.PomperAsync();
        ValAide.LeverTouche(profond1, Key.Right);
        await ctx.PomperAsync();
        ctx.Verifier(profond2.IsChecked == true && profond1.IsChecked == false,
            $"Arbre profond (400) : flèche doit cocher P2 (P1={profond1.IsChecked}, P2={profond2.IsChecked})");
    }
}

// =====================================================================
// VAL-56 — SegmentedControlCustom : Equals hostile
// =====================================================================
public sealed class ValSegmentedEqualsHostile : ScenarioBase
{
    public override string Id => "VAL-56";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Segmented : item dont Equals lève — sélection sans crash";
    public override string Controle => "SegmentedControlCustom";
    public override string Description =>
        "IndexOfItem et SetSelection comparaient par object.Equals non gardé : un item dont Equals " +
        "lève plantait la sélection (famille TPL-05). BornesSecurite.EgalSur absorbe l'exception : " +
        "la même instance se sélectionne (référence), une autre instance hostile ne lève pas et la " +
        "sélection reste cohérente, les flèches continuent de fonctionner.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    private sealed class ItemEqualsHostile
    {
        public override bool Equals(object? obj) => throw new InvalidOperationException("Equals hostile");
        public override int GetHashCode() => 7;
        public override string ToString() => "Hostile";
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var hostile = new ItemEqualsHostile();
        var seg = new SegmentedControlCustom
        {
            Width = 400,
            ItemsSource = new List<object> { "Un", hostile, "Trois" },
        };
        int changements = 0;
        seg.SelectionChanged += (s, e) => changements++;
        ctx.Zone.Children.Add(seg);
        await ctx.PomperAsync();

        seg.SelectedIndex = 1;
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(seg.SelectedItem, hostile),
            "Segmented : SelectedIndex=1 doit sélectionner l'instance hostile");

        seg.SelectedItem = hostile; // même instance : référence, Equals jamais atteint
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, seg.SelectedIndex, "Segmented : SelectedItem=même instance -> index 1");

        seg.SelectedItem = new ItemEqualsHostile(); // Equals lève : absorbé, pas de crash
        await ctx.PomperAsync();
        ctx.Verifier(seg.SelectedIndex >= 0 && seg.SelectedIndex <= 2,
            $"Segmented : index {seg.SelectedIndex} incohérent après pose hostile étrangère");
        ctx.Verifier(seg.SelectedItem != null, "Segmented : SelectedItem null après pose hostile étrangère");

        seg.SelectedIndex = 2;
        await ctx.PomperAsync();
        ctx.VerifierEgal<object?>("Trois", seg.SelectedItem, "Segmented : SelectedIndex=2 -> « Trois »");

        seg.Focus();
        await ctx.PomperAsync();
        ValAide.LeverTouche(seg, Key.Left);
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, seg.SelectedIndex, "Segmented : flèche gauche depuis 2 -> 1 (hostile, sans crash)");
        ctx.Journal($"SelectionChanged levés : {changements}");
        ctx.Verifier(changements > 0, "Segmented : aucun SelectionChanged levé");
    }
}

// =====================================================================
// VAL-57 — ComboBoxCustom : Count hostile + UIA SetValue / Binding
// =====================================================================
public sealed class ValComboCountHostileUia : ScenarioBase
{
    public override string Id => "VAL-57";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ComboBox : Count croissant sans gel ; SetValue UIA préserve le Binding TwoWay";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "MaterializeItems relisait list.Count à chaque tour : un Count hostile qui grandit à chaque " +
        "lecture bouclait indéfiniment (gel UI). Count est lu une fois : l'ouverture matérialise les " +
        "3 items du premier compte. La sélection UIA par texte posait SelectedItem par le wrapper " +
        "CLR (SetValue détruit le Binding TwoWay) : SetCurrentValue garde la liaison vivante dans " +
        "les deux sens.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Plafond absolu (audit plafonds 2026-12-07) :
    // segments mesurés au journal 28 — Count hostile/UIA
    // ≈ 1 940 ms, TagBox 6 000 tags 1 620 ms, 2 000
    // ajouts 307 ms, overhead du reste. Plafond 4 500 =
    // somme des segments + marge ; l'ancienne base par
    // défaut 2 000 était impossible par construction
    // (run 28 : 4 246 ms). Garde de segment : la pose
    // TagBox 6 000 tags est le coût librairie réel à
    // surveiller — au-delà de 2 500 ms le scénario est
    // Lent nommé par segment même sous le plafond total.
    // Lent OK documenté (décision Samuel 2026-12-13,
    // « tout ça » ; registre StressTest/LENTS-JUSTIFIES.md) :
    // en local avec auditeurs réels, le segment TagBox
    // 6 000 tags vaut 12 441 ms (garde 2 500) mais le
    // témoin-forme (même forme d'arbre, 5 000 pastilles
    // sans librairie) vaut 12 726 ms, ratio 1,05 — seuil
    // pré-enregistré ≥ 90 % atteint : excès = forme
    // d'arbre (drain Render 11 592 ms, layout 1 passe),
    // pas un maillon librairie. Plafond 4 500 et garde de
    // segment 2 500 inchangés ; un flip local à cette
    // signature est le Lent OK documenté, une signature
    // différente rouvre l'item.
    public override long SeuilLentMs => 4500;

    public override IReadOnlyList<(string Etape, long PlafondMs)> GardesSegments =>
        new (string, long)[] { ("TagBox pose 6000 tags", 2500) };

    /// <summary>IList dont Count grandit à chaque lecture (3, 4, 5...).</summary>
    private sealed class ListeCountCroissant : IList
    {
        private int _lectures;
        public int Lectures => _lectures;
        public int Count => 3 + _lectures++;
        public object? this[int index]
        {
            get => index switch { 0 => "Alpha", 1 => "Beta", 2 => "Gamma", _ => "Extra" + index };
            set => throw new NotSupportedException();
        }
        public bool IsReadOnly => true;
        public bool IsFixedSize => true;
        public object SyncRoot => this;
        public bool IsSynchronized => false;
        public int Add(object? value) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(object? value) => IndexOf(value) >= 0;
        public int IndexOf(object? value)
        {
            for (int i = 0; i < 3; i++) if (Equals(this[i], value)) return i;
            return -1;
        }
        public void Insert(int index, object? value) => throw new NotSupportedException();
        public void Remove(object? value) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
        public void CopyTo(Array array, int index)
        {
            for (int i = 0; i < 3; i++) array.SetValue(this[i], index + i);
        }
        public IEnumerator GetEnumerator()
        {
            yield return "Alpha";
            yield return "Beta";
            yield return "Gamma";
        }
    }

    private sealed class SourceCombo : INotifyPropertyChanged
    {
        private string? _choix;
        public string? Choix
        {
            get => _choix;
            set
            {
                if (_choix == value) return;
                _choix = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Choix)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- Count hostile : matérialisation bornée, ouverture sans gel ---
        var listeHostile = new ListeCountCroissant();
        var combo = new ComboBoxCustom { Width = 300, ItemsSource = listeHostile };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);
        ctx.Verifier(combo.IsDropDownOpen, "ComboBox Count hostile : Popup non ouverte");
        ListBox? liste = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        ctx.Verifier(liste != null, "ComboBox : PART_ListBox introuvable");
        ctx.Journal($"Count hostile : lectures={listeHostile.Lectures}, items matérialisés={liste!.Items.Count}");
        ctx.VerifierEgal(3, liste.Items.Count, "ComboBox Count hostile : items matérialisés (premier Count)");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // Famille VAL-57 (T5) : la même source hostile sur
        // Segmented et SearchBox — une seule lecture de Count
        // borne la matérialisation (avant : Segmented suivait
        // le Count croissant par l'indexeur, SearchBox
        // énumérait sans borne de Count).
        var segHostile = new SegmentedControlCustom { Width = 300, ItemsSource = new ListeCountCroissant() };
        ctx.Zone.Children.Add(segHostile);
        await ctx.PomperAsync();
        var enfantsSeg = UIElementAutomationPeer.CreatePeerForElement(segHostile)?.GetChildren();
        ctx.VerifierEgal(3, enfantsSeg?.Count ?? -1,
            "Segmented Count hostile : segments matérialisés (premier Count)");
        segHostile.SelectedIndex = 2;
        await ctx.PomperAsync();
        ctx.Verifier(Equals(segHostile.SelectedItem, "Gamma"),
            $"Segmented Count hostile : SelectedItem [{segHostile.SelectedItem}], attendu Gamma");
        var rechHostile = new SearchBoxCustom { Width = 300, ItemsSource = new ListeCountCroissant(), Text = "Extra" };
        ctx.Zone.Children.Add(rechHostile);
        await ctx.PomperAsync();
        rechHostile.IsDropDownOpen = true;
        await ctx.PomperAsync();
        var suggHostile = rechHostile.Template?.FindName("PART_SuggestionListBox", rechHostile) as ListBox;
        ctx.Verifier(suggHostile != null && suggHostile.Items.Count == 0,
            $"SearchBox Count hostile : {suggHostile?.Items.Count} suggestions pour « Extra », attendu 0 (aucun item inventé au-delà du premier Count)");
        rechHostile.IsDropDownOpen = false;

        // Grosses collections hors ComboBox (balayage T5,
        // 2026-12-06) : pose 50 000 + pompe bornée sur
        // Segmented, SearchBox, AutoComplete et TagBox —
        // matérialisation et rendu bornés, sélection
        // fonctionnelle après.
        var grosse = Enumerable.Range(0, 50000).Select(i => $"Item {i}").ToList();
        var segGros = new SegmentedControlCustom { Width = 300, ItemsSource = grosse };
        ctx.Zone.Children.Add(segGros);
        long dureeSeg = ctx.Chronometrer("Segmented pose 50k", () => segGros.UpdateLayout());
        await ctx.PomperAsync();
        segGros.SelectedIndex = 2;
        await ctx.PomperAsync();
        ctx.Verifier(Equals(segGros.SelectedItem, "Item 2"),
            $"Segmented 50k : SelectedItem [{segGros.SelectedItem}], attendu Item 2 (pose {dureeSeg} ms)");
        var rechGrosse = new SearchBoxCustom { Width = 300, ItemsSource = grosse, Text = "Item 49999" };
        ctx.Zone.Children.Add(rechGrosse);
        await ctx.PomperAsync();
        rechGrosse.IsDropDownOpen = true;
        await ctx.PomperAsync();
        var suggGrosse = rechGrosse.Template?.FindName("PART_SuggestionListBox", rechGrosse) as ListBox;
        ctx.Verifier(suggGrosse != null && suggGrosse.Items.Count >= 1,
            $"SearchBox 50k : {suggGrosse?.Items.Count} suggestions pour « Item 49999 », attendu >= 1");
        rechGrosse.IsDropDownOpen = false;
        var autoGrosse = new AutoCompleteBoxCustom { Width = 300, ItemsSource = grosse, Text = "Item 49999" };
        ctx.Zone.Children.Add(autoGrosse);
        await ctx.PomperAsync();
        autoGrosse.IsDropDownOpen = true;
        await ctx.PomperAsync();
        var suggAutoGrosse = autoGrosse.Template?.FindName("PART_SuggestionListBox", autoGrosse) as ListBox;
        ctx.Verifier(suggAutoGrosse != null && suggAutoGrosse.Items.Count >= 1,
            $"AutoComplete 50k : {suggAutoGrosse?.Items.Count} suggestions pour « Item 49999 », attendu >= 1");
        autoGrosse.IsDropDownOpen = false;
        var tagsGros = new TagBoxCustom
        {
            Width = 300,
            Tags = new System.Collections.ObjectModel.ObservableCollection<string>(grosse.Take(6000)),
        };
        // Segment gardé (audit plafonds 2026-12-07) : la
        // mesure couvre pose + pompe + layout — le coût
        // complet du segment, pas le seul UpdateLayout
        // synchrone ; plafond de segment 2 500 ms (voir
        // GardesSegments).
        // Piège VAL-57 (lot 126, journal-seul) : le segment
        // garde EXACTEMENT ses opérations (Add + pompe +
        // UpdateLayout) et son nom gardé ; le piège y ajoute
        // seulement trois chronomètres internes (pose,
        // pompe, layout) et des compteurs journalisés
        // (pastilles par phase, GC, type de panneau). La
        // répétition à chaud vit après les assertions des
        // ajouts directs, sur un contrôle séparé, et son
        // temps est exclu de la durée jugée
        // (ExclureTempsJournalSeul) : la garde continue de
        // juger le segment original seulement. Aucun témoin
        // ListBox natif : la pastille TagBox (Border +
        // texte + bouton de fermeture, WrapPanel non
        // virtualisant plafonné à 5 000 par la librairie)
        // n'est pas comparable au ListBoxItem par défaut
        // (virtualisation native active, template minimal).
        int CompterPastillesPiegeVal57()
        {
            WrapPanel? panneauPiege = ValAide.Partie<WrapPanel>(tagsGros, "PART_TagsPanel");
            return panneauPiege?.Children.OfType<Border>().Count() ?? -1;
        }
        long posePiegeVal57 = 0, pompePiegeVal57 = 0, layoutPiegeVal57 = 0;
        int pastillesPosePiegeVal57 = -1, pastillesPompePiegeVal57 = -1, pastillesLayoutPiegeVal57 = -1;
        int gc0AvantPiegeVal57 = GC.CollectionCount(0), gc1AvantPiegeVal57 = GC.CollectionCount(1), gc2AvantPiegeVal57 = GC.CollectionCount(2);
        long dureeTags = await ctx.ChronometrerAsync("TagBox pose 6000 tags", async () =>
        {
            var chronoPosePiege = System.Diagnostics.Stopwatch.StartNew();
            ctx.Zone.Children.Add(tagsGros);
            chronoPosePiege.Stop();
            posePiegeVal57 = chronoPosePiege.ElapsedMilliseconds;
            pastillesPosePiegeVal57 = CompterPastillesPiegeVal57();
            var chronoPompePiege = System.Diagnostics.Stopwatch.StartNew();
            await ctx.PomperAsync();
            chronoPompePiege.Stop();
            pompePiegeVal57 = chronoPompePiege.ElapsedMilliseconds;
            pastillesPompePiegeVal57 = CompterPastillesPiegeVal57();
            var chronoLayoutPiege = System.Diagnostics.Stopwatch.StartNew();
            tagsGros.UpdateLayout();
            chronoLayoutPiege.Stop();
            layoutPiegeVal57 = chronoLayoutPiege.ElapsedMilliseconds;
            pastillesLayoutPiegeVal57 = CompterPastillesPiegeVal57();
        });
        WrapPanel? panneauPiegeVal57 = ValAide.Partie<WrapPanel>(tagsGros, "PART_TagsPanel");
        ctx.Journal($"PIEGE-VAL57 segment : pose={posePiegeVal57} ms ; pompe={pompePiegeVal57} ms ; layout={layoutPiegeVal57} ms ; segment={dureeTags} ms ; pastilles pose/pompe/layout={pastillesPosePiegeVal57}/{pastillesPompePiegeVal57}/{pastillesLayoutPiegeVal57} ; panneau={(panneauPiegeVal57 == null ? "n/d" : panneauPiegeVal57.GetType().Name)} virtualisant={((Panel?)panneauPiegeVal57 is VirtualizingPanel)} enfants={(panneauPiegeVal57?.Children.Count ?? -1)} tags={tagsGros.Tags!.Count} ; GC avant gen0={gc0AvantPiegeVal57} gen1={gc1AvantPiegeVal57} gen2={gc2AvantPiegeVal57} ; GC apres gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)} gen2={GC.CollectionCount(2)}");
        WrapPanel? panneauGros = ValAide.Partie<WrapPanel>(tagsGros, "PART_TagsPanel");
        int pastilles = panneauGros?.Children.OfType<Border>().Count() ?? -1;
        ctx.Verifier(pastilles >= 1 && pastilles <= 5000,
            $"TagBox 6000 tags : {pastilles} pastilles rendues, attendu borné <= 5000 (pose {dureeTags} ms)");
        ctx.Journal($"Grosses collections : Segmented 50k {dureeSeg} ms, TagBox 6000 {dureeTags} ms, pastilles {pastilles}.");
        // Ajouts directs au-delà du plafond de rendu (T5) :
        // chaque Add ne reconstruit plus les 5 000 pastilles
        // (avant : O(n × plafond), gel sur pose directe).
        long dureeAjouts = ctx.Chronometrer("TagBox 2000 ajouts directs au-delà du plafond", () =>
        {
            for (int i = 0; i < 2000; i++) tagsGros.Tags!.Add($"Direct {i}");
        });
        await ctx.PomperAsync();
        int pastillesApres = panneauGros?.Children.OfType<Border>().Count() ?? -1;
        ctx.Verifier(pastillesApres == 5000 && tagsGros.Tags!.Count == 8000,
            $"TagBox ajouts directs : {pastillesApres} pastilles / {tagsGros.Tags!.Count} tags, attendu 5000 / 8000 (ajouts {dureeAjouts} ms)");
        ctx.Journal($"TagBox ajouts directs au-delà du plafond : {dureeAjouts} ms pour 2000 ajouts.");
        // Répétition à chaud du piège VAL-57 (lot 126,
        // journal-seul, contrôle séparé : tagsGros et ses
        // assertions sont intacts). Lecture : chaude ≈
        // segment → coût stable ; chaude << segment →
        // premier-usage (JIT, templates, caches).
        var chronoPiegeVal57 = System.Diagnostics.Stopwatch.StartNew();
        var tagsChaudPiege = new TagBoxCustom
        {
            Width = 300,
            Tags = new System.Collections.ObjectModel.ObservableCollection<string>(grosse.Take(6000)),
        };
        int gc0ChaudPiege = GC.CollectionCount(0), gc1ChaudPiege = GC.CollectionCount(1), gc2ChaudPiege = GC.CollectionCount(2);
        var chronoPoseChaudPiege = System.Diagnostics.Stopwatch.StartNew();
        ctx.Zone.Children.Add(tagsChaudPiege);
        chronoPoseChaudPiege.Stop();
        var chronoPompeChaudPiege = System.Diagnostics.Stopwatch.StartNew();
        await ctx.PomperAsync();
        chronoPompeChaudPiege.Stop();
        var chronoLayoutChaudPiege = System.Diagnostics.Stopwatch.StartNew();
        tagsChaudPiege.UpdateLayout();
        chronoLayoutChaudPiege.Stop();
        WrapPanel? panneauChaudPiege = ValAide.Partie<WrapPanel>(tagsChaudPiege, "PART_TagsPanel");
        int pastillesChaudPiege = panneauChaudPiege?.Children.OfType<Border>().Count() ?? -1;
        long totalChaudPiege = chronoPoseChaudPiege.ElapsedMilliseconds + chronoPompeChaudPiege.ElapsedMilliseconds + chronoLayoutChaudPiege.ElapsedMilliseconds;
        ctx.Journal($"PIEGE-VAL57 repetitionChaude : pose={chronoPoseChaudPiege.ElapsedMilliseconds} ms ; pompe={chronoPompeChaudPiege.ElapsedMilliseconds} ms ; layout={chronoLayoutChaudPiege.ElapsedMilliseconds} ms ; total={totalChaudPiege} ms ; pastilles={pastillesChaudPiege} ; segment initial={dureeTags} ms (pose {posePiegeVal57} + pompe {pompePiegeVal57} + layout {layoutPiegeVal57}) ; GC avant gen0={gc0ChaudPiege} gen1={gc1ChaudPiege} gen2={gc2ChaudPiege} ; GC apres gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)} gen2={GC.CollectionCount(2)}");
        ctx.Zone.Children.Remove(tagsChaudPiege);
        tagsChaudPiege = null!;
        panneauChaudPiege = null;
        chronoPiegeVal57.Stop();
        ctx.ExclureTempsJournalSeul(chronoPiegeVal57.ElapsedMilliseconds, "piège VAL-57 répétition chaude");
        // =====================================================
        // Piège VAL-57 segmenté (réserve 146, journal-seul) :
        // décompose la pompe du segment « TagBox pose 6000
        // tags » (local 3 831 ms, plafond de segment 2 500,
        // pose 0, pompe 3 829, CI OK) en génération des
        // pastilles / mesure WrapPanel / pompe Background
        // résiduelle, compte les peers et les LayoutUpdated,
        // et oppose un témoin WrapPanel natif de 5 000
        // boutons de même géométrie (Width 300, mêmes
        // libellés « Item i »). Le segment jugé et ses
        // assertions sont intacts : tout ce bloc vit sur des
        // contrôles séparés, après les assertions, et son
        // temps est exclu (ExclureTempsJournalSeul). Aucune
        // assertion, aucun plafond, aucun verdict touché :
        // tout échec du piège est journalisé sans effet.
        // Seuils pré-enregistrés (voir RAPPORT.md réserve
        // 146) : témoin natif total >= 3 000 ms et à
        // +/-25 % du total TagBox segmenté => parité
        // génération/layout ; témoin <= 1 500 ms (< 40 %
        // TagBox) + pompe résiduelle >= 50 % de la pompe
        // TagBox + peers récursifs >= 5 000 => marche
        // client ; mesure forcée >= 50 % => mesure
        // WrapPanel dominante ; drain de génération
        // >= 50 % des deux côtés => parité génération.
        // =====================================================
        var chronoSegVal57 = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            int CompterPastillesSeg(TagBoxCustom t)
            {
                try { return ValAide.Partie<WrapPanel>(t, "PART_TagsPanel")?.Children.OfType<Border>().Count() ?? -1; }
                catch (Exception ex) { ctx.Journal($"PIEGE-VAL57-SEG comptage pastilles en échec (journal-seul, sans effet) : {ex.GetType().Name}"); return -1; }
            }
            async Task<long> DrainSegAsync(System.Windows.Threading.DispatcherPriority priorite, string etiquette)
            {
                var c = System.Diagnostics.Stopwatch.StartNew();
                try { await ctx.Zone.Dispatcher.InvokeAsync(() => { }, priorite).Task; }
                catch (Exception ex) { ctx.Journal($"PIEGE-VAL57-SEG drain {etiquette} en échec (journal-seul, sans effet) : {ex.GetType().Name}"); }
                c.Stop();
                ctx.Progression($"PIEGE-VAL57-SEG drain {etiquette} {c.ElapsedMilliseconds} ms");
                return c.ElapsedMilliseconds;
            }
            int CompterPeersRecursifSeg(AutomationPeer? racine, string etiquette)
            {
                int total = 0;
                try
                {
                    var pile = new Stack<AutomationPeer>();
                    if (racine != null) pile.Push(racine);
                    while (pile.Count > 0)
                    {
                        AutomationPeer courant = pile.Pop();
                        total++;
                        if (total % 500 == 0) ctx.Progression($"PIEGE-VAL57-SEG peers {etiquette} : {total} comptés");
                        List<AutomationPeer>? enfants = null;
                        try { enfants = courant.GetChildren(); } catch { enfants = null; }
                        if (enfants != null) foreach (AutomationPeer e in enfants) pile.Push(e);
                    }
                }
                catch (Exception ex) { ctx.Journal($"PIEGE-VAL57-SEG comptage peers {etiquette} interrompu à {total} (journal-seul, sans effet) : {ex.GetType().Name}"); }
                return total;
            }
            long MesureForceeSeg(FrameworkElement element, string etiquette)
            {
                var c = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    element.InvalidateMeasure();
                    element.Measure(new Size(300, double.PositiveInfinity));
                }
                catch (Exception ex) { ctx.Journal($"PIEGE-VAL57-SEG mesure forcée {etiquette} en échec (journal-seul, sans effet) : {ex.GetType().Name}"); }
                c.Stop();
                ctx.Progression($"PIEGE-VAL57-SEG mesure forcée {etiquette} {c.ElapsedMilliseconds} ms");
                return c.ElapsedMilliseconds;
            }

            // --- TagBox segmenté ---
            long layoutsTagSeg = 0;
            var tagsSeg = new TagBoxCustom
            {
                Width = 300,
                Tags = new System.Collections.ObjectModel.ObservableCollection<string>(grosse.Take(6000)),
            };
            EventHandler layoutsTagHandlerSeg = (_, _) => layoutsTagSeg++;
            try { tagsSeg.LayoutUpdated += layoutsTagHandlerSeg; } catch { }
            int gc2TagAvantSeg = GC.CollectionCount(2);
            var chronoPoseTagSeg = System.Diagnostics.Stopwatch.StartNew();
            ctx.Zone.Children.Add(tagsSeg);
            chronoPoseTagSeg.Stop();
            long layoutsApresPoseTagSeg = layoutsTagSeg;
            int pastillesPoseTagSeg = CompterPastillesSeg(tagsSeg);
            ctx.Progression("PIEGE-VAL57-SEG TagBox posé, drains par priorité");
            long drainNormalTagSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Normal, "TagBox Normal");
            int pastillesNormalTagSeg = CompterPastillesSeg(tagsSeg);
            long layoutsNormalTagSeg = layoutsTagSeg;
            long drainDataBindTagSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.DataBind, "TagBox DataBind");
            int pastillesDataBindTagSeg = CompterPastillesSeg(tagsSeg);
            long layoutsDataBindTagSeg = layoutsTagSeg;
            long drainRenderTagSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Render, "TagBox Render");
            int pastillesRenderTagSeg = CompterPastillesSeg(tagsSeg);
            long layoutsRenderTagSeg = layoutsTagSeg;
            WrapPanel? panneauTagSeg = null;
            try { panneauTagSeg = ValAide.Partie<WrapPanel>(tagsSeg, "PART_TagsPanel"); } catch { panneauTagSeg = null; }
            long mesureTagSeg = panneauTagSeg != null ? MesureForceeSeg(panneauTagSeg, "TagBox panneau") : -1;
            var chronoLayoutTagSeg = System.Diagnostics.Stopwatch.StartNew();
            try { tagsSeg.UpdateLayout(); } catch (Exception ex) { ctx.Journal($"PIEGE-VAL57-SEG UpdateLayout TagBox en échec (journal-seul, sans effet) : {ex.GetType().Name}"); }
            chronoLayoutTagSeg.Stop();
            long layoutsLayoutTagSeg = layoutsTagSeg;
            long pompeResiduelleTagSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Background, "TagBox Background résiduelle");
            long pompeResiduelle2TagSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Background, "TagBox Background résiduelle 2");
            long layoutsFinTagSeg = layoutsTagSeg;
            int pastillesFinTagSeg = CompterPastillesSeg(tagsSeg);
            var chronoPeersTagSeg = System.Diagnostics.Stopwatch.StartNew();
            AutomationPeer? peerTagSeg = null;
            try { peerTagSeg = UIElementAutomationPeer.CreatePeerForElement(tagsSeg); } catch { peerTagSeg = null; }
            int enfantsDirectsTagSeg = -1;
            try { enfantsDirectsTagSeg = peerTagSeg?.GetChildren()?.Count ?? -1; } catch { enfantsDirectsTagSeg = -1; }
            int peersTagSeg = CompterPeersRecursifSeg(peerTagSeg, "TagBox");
            chronoPeersTagSeg.Stop();
            bool auditeurStructureSeg = false, auditeurProprieteSeg = false;
            try { auditeurStructureSeg = AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged); } catch { }
            try { auditeurProprieteSeg = AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged); } catch { }
            long totalTagSeg = chronoPoseTagSeg.ElapsedMilliseconds + drainNormalTagSeg + drainDataBindTagSeg + drainRenderTagSeg + mesureTagSeg + chronoLayoutTagSeg.ElapsedMilliseconds + pompeResiduelleTagSeg;
            ctx.Journal($"PIEGE-VAL57-SEG TagBox : pose={chronoPoseTagSeg.ElapsedMilliseconds} ms (pastilles {pastillesPoseTagSeg}, layouts {layoutsApresPoseTagSeg}) ; drain Normal={drainNormalTagSeg} ms (pastilles {pastillesNormalTagSeg}, layouts +{layoutsNormalTagSeg - layoutsApresPoseTagSeg}) ; drain DataBind={drainDataBindTagSeg} ms (pastilles {pastillesDataBindTagSeg}, layouts +{layoutsDataBindTagSeg - layoutsNormalTagSeg}) ; drain Render={drainRenderTagSeg} ms (pastilles {pastillesRenderTagSeg}, layouts +{layoutsRenderTagSeg - layoutsDataBindTagSeg}) ; mesure forcée panneau={mesureTagSeg} ms ; UpdateLayout={chronoLayoutTagSeg.ElapsedMilliseconds} ms (layouts +{layoutsLayoutTagSeg - layoutsRenderTagSeg}) ; pompe Background résiduelle={pompeResiduelleTagSeg} ms puis {pompeResiduelle2TagSeg} ms (layouts +{layoutsFinTagSeg - layoutsLayoutTagSeg}) ; pastilles fin={pastillesFinTagSeg} ; peers directs={enfantsDirectsTagSeg} récursifs={peersTagSeg} en {chronoPeersTagSeg.ElapsedMilliseconds} ms ; auditeurStructure={auditeurStructureSeg} auditeurPropriete={auditeurProprieteSeg} ; ΔGen2={GC.CollectionCount(2) - gc2TagAvantSeg} ; total segmenté={totalTagSeg} ms ; segment jugé={dureeTags} ms");
            try { tagsSeg.LayoutUpdated -= layoutsTagHandlerSeg; } catch { }
            ctx.Zone.Children.Remove(tagsSeg);

            // --- Témoin WrapPanel natif, 5 000 boutons, même géométrie ---
            ctx.Progression("PIEGE-VAL57-SEG témoin natif : génération des 5 000 boutons");
            long layoutsNatifSeg = 0;
            var panneauNatifSeg = new WrapPanel { Width = 300, Orientation = Orientation.Horizontal };
            EventHandler layoutsNatifHandlerSeg = (_, _) => layoutsNatifSeg++;
            try { panneauNatifSeg.LayoutUpdated += layoutsNatifHandlerSeg; } catch { }
            int gc2NatifAvantSeg = GC.CollectionCount(2);
            var chronoGenerationNatifSeg = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                for (int i = 0; i < 5000; i++)
                {
                    panneauNatifSeg.Children.Add(new Button { Content = $"Item {i}" });
                    if ((i + 1) % 500 == 0) ctx.Progression($"PIEGE-VAL57-SEG témoin natif : {i + 1}/5000 boutons générés");
                }
            }
            catch (Exception ex) { ctx.Journal($"PIEGE-VAL57-SEG génération témoin natif interrompue (journal-seul, sans effet) : {ex.GetType().Name}"); }
            chronoGenerationNatifSeg.Stop();
            var chronoPoseNatifSeg = System.Diagnostics.Stopwatch.StartNew();
            ctx.Zone.Children.Add(panneauNatifSeg);
            chronoPoseNatifSeg.Stop();
            long drainNormalNatifSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Normal, "natif Normal");
            long drainDataBindNatifSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.DataBind, "natif DataBind");
            long drainRenderNatifSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Render, "natif Render");
            long layoutsRenderNatifSeg = layoutsNatifSeg;
            long mesureNatifSeg = MesureForceeSeg(panneauNatifSeg, "natif panneau");
            var chronoLayoutNatifSeg = System.Diagnostics.Stopwatch.StartNew();
            try { panneauNatifSeg.UpdateLayout(); } catch (Exception ex) { ctx.Journal($"PIEGE-VAL57-SEG UpdateLayout natif en échec (journal-seul, sans effet) : {ex.GetType().Name}"); }
            chronoLayoutNatifSeg.Stop();
            long pompeResiduelleNatifSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Background, "natif Background résiduelle");
            long pompeResiduelle2NatifSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Background, "natif Background résiduelle 2");
            var chronoPeersNatifSeg = System.Diagnostics.Stopwatch.StartNew();
            AutomationPeer? peerNatifSeg = null;
            try { peerNatifSeg = UIElementAutomationPeer.CreatePeerForElement(panneauNatifSeg); } catch { peerNatifSeg = null; }
            int enfantsDirectsNatifSeg = -1;
            try { enfantsDirectsNatifSeg = peerNatifSeg?.GetChildren()?.Count ?? -1; } catch { enfantsDirectsNatifSeg = -1; }
            int peersNatifSeg = CompterPeersRecursifSeg(peerNatifSeg, "natif");
            chronoPeersNatifSeg.Stop();
            long totalNatifSeg = chronoGenerationNatifSeg.ElapsedMilliseconds + chronoPoseNatifSeg.ElapsedMilliseconds + drainNormalNatifSeg + drainDataBindNatifSeg + drainRenderNatifSeg + mesureNatifSeg + chronoLayoutNatifSeg.ElapsedMilliseconds + pompeResiduelleNatifSeg;
            ctx.Journal($"PIEGE-VAL57-SEG témoin natif WrapPanel 5000 boutons : génération={chronoGenerationNatifSeg.ElapsedMilliseconds} ms ; pose={chronoPoseNatifSeg.ElapsedMilliseconds} ms ; drain Normal={drainNormalNatifSeg} ms ; drain DataBind={drainDataBindNatifSeg} ms ; drain Render={drainRenderNatifSeg} ms (layouts {layoutsRenderNatifSeg}) ; mesure forcée={mesureNatifSeg} ms ; UpdateLayout={chronoLayoutNatifSeg.ElapsedMilliseconds} ms ; pompe Background résiduelle={pompeResiduelleNatifSeg} ms puis {pompeResiduelle2NatifSeg} ms ; layouts total={layoutsNatifSeg} ; enfants={panneauNatifSeg.Children.Count} ; peers directs={enfantsDirectsNatifSeg} récursifs={peersNatifSeg} en {chronoPeersNatifSeg.ElapsedMilliseconds} ms ; ΔGen2={GC.CollectionCount(2) - gc2NatifAvantSeg} ; total témoin={totalNatifSeg} ms ; total TagBox segmenté={totalTagSeg} ms ; ratio témoin/TagBox={(totalTagSeg > 0 ? (double)totalNatifSeg / totalTagSeg : -1):0.00}");
            try { panneauNatifSeg.LayoutUpdated -= layoutsNatifHandlerSeg; } catch { }
            ctx.Zone.Children.Remove(panneauNatifSeg);
            // --- Témoin « forme pastille » natif (lot 261,
            // journal seul, rapport famille50k §(a)3) :
            // 5 000 pastilles Border > StackPanel >
            // TextBlock + Button (Content = TextBlock « × »)
            // construites en harnais, géométrie/propriétés
            // mirées sur BuildTagPill (Padding 8,2,4,2,
            // Margin 0,2,6,2, CornerRadius 6, pastille
            // Focusable + IsTabStop faux, libellé MaxWidth
            // 320/ellipse/ToolTip, X 18×18 non focalisable
            // avec ToolTip et nom UIA, nom UIA de la
            // pastille), aucun code librairie (ni style ni
            // template librairie ; fond plein plain, texte
            // du X approché). Sépare « forme d'arbre »
            // (5 éléments, ~10 000 peers) de
            // « peer/invalidation librairie » dans l'excès
            // de ~26 % du TagBox sur le témoin boutons.
            // Mêmes drains segmentés, peers comptés, temps
            // exclu par le chrono du bloc. Borne : abandon
            // journalisé si le bloc segmenté a déjà dépassé
            // 120 s ou sur annulation (une pompe en cours ne
            // s'interrompt pas ; heartbeat Progression aux
            // drains et tous les 500 pastilles).
            ctx.Journal("PIEGE-VAL57-FORME seuils pré-enregistrés : témoin-forme >= 90 % du TagBox segmenté => excès = forme d'arbre, dossier segment ; <= 75 % => maillon librairie restant (invalidation peer, tab-stops, tooltips) à nommer avant tout classement ; entre les deux => non tranché, journal suivant.");
            if (chronoSegVal57.ElapsedMilliseconds > 120_000 || ctx.Annulation.IsCancellationRequested)
            {
                ctx.Journal($"PIEGE-VAL57-FORME abandon avant génération : bloc segmenté déjà à {chronoSegVal57.ElapsedMilliseconds} ms{(ctx.Annulation.IsCancellationRequested ? ", annulation demandée" : "")} (journal-seul, sans effet sur le verdict)");
            }
            else
            {
                ctx.Progression("PIEGE-VAL57-FORME génération des 5 000 pastilles forme");
                long layoutsFormeSeg = 0;
                var panneauFormeSeg = new WrapPanel { Width = 300, Orientation = Orientation.Horizontal };
                EventHandler layoutsFormeHandlerSeg = (_, _) => layoutsFormeSeg++;
                try { panneauFormeSeg.LayoutUpdated += layoutsFormeHandlerSeg; } catch { }
                int gc2FormeAvantSeg = GC.CollectionCount(2);
                var chronoGenerationFormeSeg = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    for (int i = 0; i < 5000; i++)
                    {
                        string libelleForme = $"Item {i}";
                        var texteForme = new TextBlock
                        {
                            Text = libelleForme,
                            VerticalAlignment = VerticalAlignment.Center,
                            MaxWidth = 320,
                            TextTrimming = TextTrimming.CharacterEllipsis,
                            ToolTip = libelleForme,
                        };
                        var croixForme = new TextBlock
                        {
                            Text = "×",
                            FontSize = 13,
                            FontWeight = FontWeights.Bold,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                        };
                        var boutonForme = new Button
                        {
                            Width = 18,
                            Height = 18,
                            Margin = new Thickness(4, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            Focusable = false,
                            Cursor = Cursors.Hand,
                            Tag = libelleForme,
                            ToolTip = $"Retirer {libelleForme}",
                            Content = croixForme,
                        };
                        System.Windows.Automation.AutomationProperties.SetName(boutonForme, $"Retirer {libelleForme}");
                        var ligneForme = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                        ligneForme.Children.Add(texteForme);
                        ligneForme.Children.Add(boutonForme);
                        var pastilleForme = new Border
                        {
                            Background = Brushes.LightGray,
                            CornerRadius = new CornerRadius(6),
                            Padding = new Thickness(8, 2, 4, 2),
                            Margin = new Thickness(0, 2, 6, 2),
                            VerticalAlignment = VerticalAlignment.Center,
                            Focusable = true,
                            Child = ligneForme,
                        };
                        KeyboardNavigation.SetIsTabStop(pastilleForme, false);
                        System.Windows.Automation.AutomationProperties.SetName(pastilleForme, libelleForme);
                        panneauFormeSeg.Children.Add(pastilleForme);
                        if ((i + 1) % 500 == 0) ctx.Progression($"PIEGE-VAL57-FORME : {i + 1}/5000 pastilles générées");
                    }
                }
                catch (Exception ex) { ctx.Journal($"PIEGE-VAL57-FORME génération interrompue (journal-seul, sans effet) : {ex.GetType().Name}"); }
                chronoGenerationFormeSeg.Stop();
                var chronoPoseFormeSeg = System.Diagnostics.Stopwatch.StartNew();
                ctx.Zone.Children.Add(panneauFormeSeg);
                chronoPoseFormeSeg.Stop();
                long drainNormalFormeSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Normal, "forme Normal");
                long drainDataBindFormeSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.DataBind, "forme DataBind");
                long drainRenderFormeSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Render, "forme Render");
                long layoutsRenderFormeSeg = layoutsFormeSeg;
                long mesureFormeSeg = MesureForceeSeg(panneauFormeSeg, "forme panneau");
                var chronoLayoutFormeSeg = System.Diagnostics.Stopwatch.StartNew();
                try { panneauFormeSeg.UpdateLayout(); } catch (Exception ex) { ctx.Journal($"PIEGE-VAL57-FORME UpdateLayout en échec (journal-seul, sans effet) : {ex.GetType().Name}"); }
                chronoLayoutFormeSeg.Stop();
                long pompeResiduelleFormeSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Background, "forme Background résiduelle");
                long pompeResiduelle2FormeSeg = await DrainSegAsync(System.Windows.Threading.DispatcherPriority.Background, "forme Background résiduelle 2");
                var chronoPeersFormeSeg = System.Diagnostics.Stopwatch.StartNew();
                AutomationPeer? peerFormeSeg = null;
                try { peerFormeSeg = UIElementAutomationPeer.CreatePeerForElement(panneauFormeSeg); } catch { peerFormeSeg = null; }
                int enfantsDirectsFormeSeg = -1;
                try { enfantsDirectsFormeSeg = peerFormeSeg?.GetChildren()?.Count ?? -1; } catch { enfantsDirectsFormeSeg = -1; }
                int peersFormeSeg = CompterPeersRecursifSeg(peerFormeSeg, "forme");
                chronoPeersFormeSeg.Stop();
                long totalFormeSeg = chronoGenerationFormeSeg.ElapsedMilliseconds + chronoPoseFormeSeg.ElapsedMilliseconds + drainNormalFormeSeg + drainDataBindFormeSeg + drainRenderFormeSeg + mesureFormeSeg + chronoLayoutFormeSeg.ElapsedMilliseconds + pompeResiduelleFormeSeg;
                double ratioFormeTagSeg = totalTagSeg > 0 ? (double)totalFormeSeg / totalTagSeg : -1;
                ctx.Journal($"PIEGE-VAL57-FORME témoin forme pastille 5000 : génération={chronoGenerationFormeSeg.ElapsedMilliseconds} ms ; pose={chronoPoseFormeSeg.ElapsedMilliseconds} ms ; drain Normal={drainNormalFormeSeg} ms ; drain DataBind={drainDataBindFormeSeg} ms ; drain Render={drainRenderFormeSeg} ms (layouts {layoutsRenderFormeSeg}) ; mesure forcée={mesureFormeSeg} ms ; UpdateLayout={chronoLayoutFormeSeg.ElapsedMilliseconds} ms ; pompe Background résiduelle={pompeResiduelleFormeSeg} ms puis {pompeResiduelle2FormeSeg} ms ; layouts total={layoutsFormeSeg} ; enfants={panneauFormeSeg.Children.Count} ; peers directs={enfantsDirectsFormeSeg} récursifs={peersFormeSeg} en {chronoPeersFormeSeg.ElapsedMilliseconds} ms ; ΔGen2={GC.CollectionCount(2) - gc2FormeAvantSeg} ; total forme={totalFormeSeg} ms ; total TagBox segmenté={totalTagSeg} ms ; ratio forme/TagBox={ratioFormeTagSeg:0.00} ; ratio forme/témoin boutons={(totalNatifSeg > 0 ? (double)totalFormeSeg / totalNatifSeg : -1):0.00}");
                string lectureFormeSeg = ratioFormeTagSeg >= 0.90
                    ? ">= 90 % => excès = forme d'arbre, dossier segment"
                    : ratioFormeTagSeg >= 0 && ratioFormeTagSeg <= 0.75
                        ? "<= 75 % => maillon librairie restant à nommer avant tout classement"
                        : "entre 75 % et 90 % (ou ratio n/a) => non tranché, journal suivant";
                ctx.Journal($"PIEGE-VAL57-FORME lecture : ratio forme/TagBox = {ratioFormeTagSeg:0.00} ; {lectureFormeSeg}");
                try { panneauFormeSeg.LayoutUpdated -= layoutsFormeHandlerSeg; } catch { }
                ctx.Zone.Children.Remove(panneauFormeSeg);
            }
            ctx.Journal("PIEGE-VAL57-SEG lecture pré-enregistrée : témoin >= 3000 ms et ratio 0,75-1,25 => parité génération/layout (dossier de segment pour Samuel) ; témoin <= 1500 ms et pompe résiduelle TagBox >= 50 % de sa pompe et peers TagBox >= 5000 => marche client (exposition des pastilles = décision Samuel, ou coalescence d'invalidation) ; mesure forcée >= 50 % d'un total => mesure WrapPanel dominante ; drain de génération >= 50 % des deux côtés => parité génération ; zone intermédiaire => non tranché, journal suivant.");
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-VAL57-SEG échec global (journal-seul, sans effet sur le verdict) : {ex.GetType().Name} : {ex.Message}");
        }
        chronoSegVal57.Stop();
        ctx.ExclureTempsJournalSeul(chronoSegVal57.ElapsedMilliseconds, "piège VAL-57 segmenté + témoins WrapPanel natif et forme pastille");

        // --- UIA SetValue : le Binding TwoWay survit ---
        var source = new SourceCombo();
        var comboLie = new ComboBoxCustom
        {
            Width = 300,
            ItemsSource = new List<string> { "Rouge", "Vert", "Bleu" },
        };
        comboLie.SetBinding(ComboBoxCustom.SelectedItemProperty,
            new Binding(nameof(SourceCombo.Choix)) { Source = source, Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(comboLie);
        await ctx.PomperAsync();

        AutomationPeer peer = UiaAide.PeerDe(comboLie);
        var valeur = UiaAide.MotifClient<IValueProvider>(peer, PatternInterface.Value, "ComboBox");
        valeur.SetValue("Vert");
        await ctx.PomperAsync();
        ctx.VerifierEgal<object?>("Vert", comboLie.SelectedItem, "ComboBox UIA SetValue : SelectedItem");
        ctx.VerifierEgal<string?>("Vert", source.Choix, "ComboBox UIA SetValue : source TwoWay mise à jour");
        ctx.Verifier(BindingOperations.GetBinding(comboLie, ComboBoxCustom.SelectedItemProperty) != null,
            "ComboBox UIA SetValue : Binding détruit (SetValue au lieu de SetCurrentValue)");

        source.Choix = "Bleu";
        await ctx.PomperAsync();
        ctx.VerifierEgal<object?>("Bleu", comboLie.SelectedItem,
            "ComboBox : la source pilote encore le contrôle après SetValue UIA (Binding vivant)");
    }
}

// =====================================================================
// VAL-58 — Badge : épaisseur NaN / 1e308
// =====================================================================
public sealed class ValBadgeNaN : ScenarioBase
{
    public override string Id => "VAL-58";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Badge : BadgeBorderThickness NaN et 1e308 sans crash, côtés bornés";
    public override string Controle => "TextBoxCustom, ListBoxCustom";
    public override string Description =>
        "Math.Max(0, NaN) rend NaN : un BadgeBorderThickness=NaN (binding défaillant) posait une " +
        "Thickness NaN sur la pastille et Border.IsThicknessValid levait ArgumentException dans le " +
        "callback ; 1e308 donnait +Infini au layout (UIElement.Measure lève). Chaque côté est borné " +
        "(non fini -> 0, [0, 10000]) et la pastille se rend sans lever.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    private static Border? Pastille(DependencyObject racine, string texte)
        => ValAide.TrouverTous<Border>(racine)
            .FirstOrDefault(b => b.Child is TextBlock t && t.Text == texte);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 220, Text = "x", BadgeText = "3" };
        ctx.Zone.Children.Add(champ);
        await ctx.PomperAsync();
        Border? pastille = Pastille(champ, "3");
        ctx.Verifier(pastille != null, "Badge : pastille « 3 » introuvable");

        champ.BadgeBorderThickness = new Thickness(double.NaN);
        await ctx.PomperAsync();
        champ.Measure(new Size(220, 60));
        champ.Arrange(new Rect(0, 0, 220, 60));
        await ctx.PomperAsync();
        ctx.Verifier(double.IsFinite(champ.BadgeBorderThickness.Left),
            $"Badge NaN : BadgeBorderThickness relu {champ.BadgeBorderThickness.Left} non fini");
        ctx.Verifier(double.IsFinite(pastille!.BorderThickness.Left) && pastille.BorderThickness.Left == 0,
            $"Badge NaN : bordure pastille {pastille.BorderThickness.Left}, attendu 0 fini");

        champ.BadgeBorderThickness = new Thickness(1e308);
        await ctx.PomperAsync();
        champ.Measure(new Size(220, 60));
        champ.Arrange(new Rect(0, 0, 220, 60));
        await ctx.PomperAsync();
        ctx.VerifierEgal(10000.0, pastille.BorderThickness.Left, "Badge 1e308 : bordure pastille bornée à 10000");
        ctx.Verifier(double.IsFinite(champ.DesiredSize.Width) && double.IsFinite(champ.DesiredSize.Height),
            "Badge 1e308 : DesiredSize non fini (+Infini au layout)");

        // ListBox : la coercition borne la valeur relisible elle-même.
        var liste = new ListBoxCustom { Width = 200, Height = 80, BadgeText = "9" };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.BadgeBorderThickness = new Thickness(double.NaN);
        await ctx.PomperAsync();
        ctx.Verifier(double.IsFinite(liste.BadgeBorderThickness.Left),
            $"ListBox Badge NaN : relu {liste.BadgeBorderThickness.Left} non fini");
        liste.BadgeBorderThickness = new Thickness(1e308);
        await ctx.PomperAsync();
        ctx.VerifierEgal(10000.0, liste.BadgeBorderThickness.Left, "ListBox Badge 1e308 : relu borné à 10000");
    }
}

// =====================================================================
// MD-06 — Markdown : budget MaxInlines, titre hostile, URL, mailto
// =====================================================================
public sealed class MdBudgetEtLiens : ScenarioBase
{
    public override string Id => "MD-06";
    public override string Groupe => "Markdown public";
    public override string Titre => "Markdown : MaxInlines tronque, Heading1FontSize=1e9 rendu, URL > 8192 et mailto attach= littéraux";
    public override string Controle => "MarkdownParser, MarkdownRenderer";
    public override string Description =>
        "MaxBlocks ne bornait pas le contenu d'un bloc (*a* ×100 000 = 300 000 inlines, gel de " +
        "layout) : le budget MaxInlines (100 000) tronque avec Truncated=true et le reste en texte " +
        "brut. Heading1FontSize=1e9 levait au rendu (IsValidFontSize) : borné à 100 000. Une URL de " +
        "plus de 8 192 caractères et un mailto avec attach= restent du texte littéral (aucun " +
        "LinkInline) ; les formes légitimes restent des liens.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    private static int CompterInlines(IEnumerable<MarkdownInline> inlines)
    {
        int n = 0;
        foreach (MarkdownInline inline in inlines)
        {
            n++;
            if (inline is BoldInline gras) n += CompterInlines(gras.Inlines);
            else if (inline is ItalicInline ital) n += CompterInlines(ital.Inlines);
        }
        return n;
    }

    private static int CompterLiens(IEnumerable<MarkdownInline> inlines)
    {
        int n = 0;
        foreach (MarkdownInline inline in inlines)
        {
            if (inline is LinkInline) n++;
            else if (inline is BoldInline gras) n += CompterLiens(gras.Inlines);
            else if (inline is ItalicInline ital) n += CompterLiens(ital.Inlines);
        }
        return n;
    }

    private static (int inlines, int liens) CompterDoc(MarkdownDocument doc)
    {
        int inlines = 0, liens = 0;
        foreach (MarkdownBlock bloc in doc.Blocks)
        {
            IEnumerable<MarkdownInline>? contenu = bloc switch
            {
                ParagraphBlock p => p.Inlines,
                HeadingBlock h => h.Inlines,
                QuoteBlock q => q.Inlines,
                _ => null,
            };
            if (contenu != null)
            {
                inlines += CompterInlines(contenu);
                liens += CompterLiens(contenu);
            }
            if (bloc is ListBlock liste)
                foreach (IReadOnlyList<MarkdownInline> item in liste.Items)
                {
                    inlines += CompterInlines(item);
                    liens += CompterLiens(item);
                }
        }
        return (inlines, liens);
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        await Task.Yield();

        // --- Budget MaxInlines (défaut 100 000) ---
        string hostile = string.Concat(Enumerable.Repeat("*a* ", 100_000));
        MarkdownDocument doc = MarkdownParser.Parse(hostile);
        (int inlines, _) = CompterDoc(doc);
        ctx.Journal($"MaxInlines défaut : Truncated={doc.Truncated}, inlines={inlines}");
        ctx.Verifier(doc.Truncated, "Markdown *a* ×100 000 : Truncated devrait être vrai");
        ctx.Verifier(inlines <= 100_005, $"Markdown : {inlines} inlines dépasse le budget 100 000");

        // Budget réduit : le reste part en texte brut, le rendu survit.
        var optionsReduites = new MarkdownOptions { MaxInlines = 10 };
        MarkdownDocument docReduit = MarkdownParser.Parse(string.Concat(Enumerable.Repeat("*a* ", 100)), optionsReduites);
        ctx.Verifier(docReduit.Truncated, "Markdown MaxInlines=10 : Truncated devrait être vrai");
        FlowDocument renduReduit = MarkdownRenderer.Render(docReduit, optionsReduites);
        ctx.Verifier(MdAide.TexteBloc(renduReduit.Blocks.FirstBlock!).Contains("a"),
            "Markdown MaxInlines=10 : texte brut absent du rendu");

        // --- Heading1FontSize hostile : rendu sans lever, borné ---
        var optionsTitre = new MarkdownOptions { Heading1FontSize = 1e9 };
        FlowDocument renduTitre = MarkdownRenderer.Render("# Titre", optionsTitre);
        var paragraphe = renduTitre.Blocks.FirstBlock as Paragraph;
        ctx.Verifier(paragraphe != null, "Markdown titre 1e9 : paragraphe absent");
        ctx.VerifierEgal(100000.0, paragraphe!.FontSize, "Heading1FontSize=1e9 borné à 100 000");
        FlowDocument renduNaN = MarkdownRenderer.Render("# Titre", new MarkdownOptions { Heading1FontSize = double.NaN });
        ctx.Verifier(double.IsFinite((renduNaN.Blocks.FirstBlock as Paragraph)!.FontSize),
            "Heading1FontSize=NaN : FontSize non fini");

        // --- URL > 8192 : littéral ; URL courte : lien ---
        string urlLongue = "[x](http://exemple.ca/" + new string('a', 9000) + ")";
        MarkdownDocument docUrl = MarkdownParser.Parse(urlLongue);
        ctx.VerifierEgal(0, CompterDoc(docUrl).liens, "URL > 8192 : aucun LinkInline attendu");
        MarkdownDocument docUrlOk = MarkdownParser.Parse("[x](http://exemple.ca/court)");
        ctx.VerifierEgal(1, CompterDoc(docUrlOk).liens, "URL courte : 1 LinkInline attendu");

        // --- mailto attach= : littéral ; mailto subject : lien ---
        MarkdownDocument docAttach = MarkdownParser.Parse("[x](mailto:a@b.ca?attach=C:\\secret.txt)");
        ctx.VerifierEgal(0, CompterDoc(docAttach).liens, "mailto attach= : aucun LinkInline attendu");
        MarkdownDocument docSubject = MarkdownParser.Parse("[x](mailto:a@b.ca?subject=Salut)");
        ctx.VerifierEgal(1, CompterDoc(docSubject).liens, "mailto subject= : 1 LinkInline attendu");
    }
}

// =====================================================================
// SEC-36 — Mots de passe : plafond 65 536 (pose, collage, verdict)
// =====================================================================
public sealed class SecMotDePassePlafond : ScenarioBase
{
    public override string Id => "SEC-36";
    public override string Groupe => "Sécurité";
    public override string Titre => "Mot de passe : pose et collage > 65 536 tronqués sans exception, verdict invalide";
    public override string Controle => "PasswordBoxCustom, PasswordRevealCustom";
    public override string Description =>
        "PasswordTextContainer.InsertText boucle SecureString.InsertAt, qui lève au-delà de 65 536 " +
        "caractères : avec MaxLength=0 (illimité), coller 100 000 caractères levait dans Paste. Le " +
        "champ interne est plafonné à 65 536 (MaxLengthCapConverter) : pose et collage tronquent " +
        "sans exception. Une pose tronquée rend IsValid faux sans lancer le regex sur le préfixe " +
        "(le préfixe de « a »×200 000 matcherait ^a+$ : faux prouve la garde).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 19 838 ms). Dominant : les 3 poses géantes (200 000 x2,
    // collage 100 000) stockent 65 536 caractères dans un
    // SecureString — le PasswordBox natif boucle
    // SecureString.InsertAt (PasswordTextContainer), qui
    // re-chiffre le tampon DPAPI entier par caractère sous
    // Windows (O(n²), parité native). Notre
    // CreerSecureString passe en une passe depuis ce mandat ;
    // il reste la pose interne native, inévitable (l'API
    // PasswordBox n'a pas de poseur SecureString).
    public override long SeuilLentMs => 25000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var pwd = new PasswordBoxCustom { Width = 300, CustomRegex = "^a+$" };
        ctx.Zone.Children.Add(pwd);
        await ctx.PomperAsync();

        // Pose programmatique géante : tronquée, aucun lever.
        await ctx.ChronometrerAsync("Pose PasswordBox 200000", async () =>
        {
            pwd.Password = new string('a', 200_000);
            await ctx.PomperAsync();
        });
        ctx.VerifierEgal(65536, pwd.Password.Length, "Pose 200 000 : longueur stockée tronquée à 65 536");
        ctx.Verifier(!pwd.IsValid, "Pose tronquée : IsValid devrait être faux (regex non lancé sur le préfixe)");
        ctx.Verifier(pwd.IsRegexValid, "Pose tronquée : le regex reste valide (IsRegexValid vrai)");

        // Le champ interne porte le plafond effectif.
        PasswordBox? interne = ValAide.Partie<PasswordBox>(pwd, "PART_InnerPwd");
        ctx.Verifier(interne != null, "PasswordBox : PART_InnerPwd introuvable");
        ctx.VerifierEgal(65536, interne!.MaxLength, "Champ interne : MaxLength effectif plafonné à 65 536");

        // Collage géant par le vrai chemin Paste : tronqué, aucun lever.
        string? ancienPressePapiers = null;
        try { if (Clipboard.ContainsText()) ancienPressePapiers = Clipboard.GetText(); } catch { /* occupé : on écrase quand même */ }
        try
        {
            Clipboard.SetText(new string('b', 100_000));
            interne.Focus();
            await ctx.PomperAsync();
            await ctx.ChronometrerAsync("Collage PasswordBox 100000", async () =>
            {
                ApplicationCommands.Paste.Execute(null, interne);
                await ctx.PomperAsync();
            });
            ctx.VerifierEgal(65536, interne.Password.Length, "Collage 100 000 : tronqué à 65 536 sans exception");
            // Lectures SecurePassword après frappe
            // (re-vérification 2026-12-06) : la copie du
            // champ natif est lecture seule — la copie
            // retombait sur AppendChar O(n²) à chaque
            // lecture. Copie en une passe : 20 lectures
            // bornées, copies indépendantes.
            long msLectures = ctx.Chronometrer("20 lectures SecurePassword 65536", () =>
            {
                for (int i = 0; i < 20; i++)
                {
                    using System.Security.SecureString copie = pwd.SecurePassword;
                    if (copie.Length != 65536) throw new AnomalieException("SecurePassword : longueur inattendue");
                }
            });
            ctx.Verifier(msLectures < 2000, $"20 lectures SecurePassword : {msLectures} ms, attendu < 2000 (copie une passe)");
        }
        finally
        {
            try
            {
                if (ancienPressePapiers != null) Clipboard.SetText(ancienPressePapiers);
                else Clipboard.Clear();
            }
            catch { /* restauration best effort */ }
        }

        // Reprise normale après les poses géantes.
        pwd.Password = "aaa";
        await ctx.PomperAsync();
        ctx.Verifier(pwd.IsValid, "Reprise : « aaa » devrait redevenir valide");

        // PasswordReveal : même plafond, même verdict.
        var reveal = new PasswordRevealCustom { Width = 300, CustomRegex = "^a+$" };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        await ctx.ChronometrerAsync("Pose PasswordReveal 200000", async () =>
        {
            reveal.Password = new string('a', 200_000);
            await ctx.PomperAsync();
        });
        ctx.VerifierEgal(65536, reveal.Password.Length, "Reveal pose 200 000 : tronquée à 65 536");
        ctx.Verifier(!reveal.IsValid, "Reveal pose tronquée : IsValid devrait être faux");

        // Template sans plafond Cap simulé (re-vérification
        // 2026-12-06) : le plafond du champ révélé ne vit
        // que dans le binding du template livré — sans lui,
        // un collage > 65 536 stockait tronqué avec la
        // brute perdue (validation jugée sur le préfixe,
        // faux-valide). La longueur brute du champ est
        // retenue : IsValid doit rester faux.
        reveal.Password = "aaa";
        await ctx.PomperAsync();
        ctx.Verifier(reveal.IsValid, "Reveal sans Cap : « aaa » devrait être valide avant simulation");
        TextBox? champReveal = ValAide.TrouverTous<TextBox>(reveal).FirstOrDefault();
        ctx.Verifier(champReveal != null, "Reveal : champ texte interne introuvable");
        champReveal!.MaxLength = 0;
        champReveal.Text = new string('a', 100_000);
        await ctx.PomperAsync();
        ctx.VerifierEgal(65536, reveal.Password.Length, "Reveal sans Cap : stockage tronqué à 65 536");
        ctx.Verifier(!reveal.IsValid, "Reveal sans Cap : IsValid devrait être faux (brute 100 000 retenue, pas le préfixe)");
    }
}

// =====================================================================
// VAL-59 — DatePickerCustom : navigation clavier du calendrier
// =====================================================================
public sealed class ValDatePickerClavierCalendrier : ScenarioBase
{
    public override string Id => "VAL-59";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "DatePicker : flèches sans fermeture, Entrée/clic ferme, Échap restaure la date d'ouverture";
    public override string Controle => "DatePickerCustom";
    public override string Description =>
        "En SingleDate, les flèches du Calendar changent SelectedDates en direct : fermer dans " +
        "SelectedDatesChanged fermait la Popup à la première flèche (navigation clavier impossible). " +
        "La sélection se synchronise sans fermer ; le Click d'un jour (souris, Entrée, Espace) ferme ; " +
        "Échap ferme en restaurant la date d'ouverture (parité DatePicker de base).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var dp = new DatePickerCustom { Width = 300, SelectedDate = new DateTime(2026, 12, 5) };
        ctx.Zone.Children.Add(dp);
        await ctx.PomperAsync();

        dp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);
        var calendrier = ValAide.Partie<System.Windows.Controls.Calendar>(dp, "PART_Calendar");
        var popup = ValAide.Partie<Popup>(dp, "PART_CalendarPopup");
        ctx.Verifier(calendrier != null && popup != null, "DatePicker : PART_Calendar/PART_CalendarPopup introuvables");
        ctx.Verifier(dp.IsDropDownOpen && popup!.IsOpen, "DatePicker : calendrier non ouvert");

        // Flèche réelle sur le jour sélectionné : la Popup doit
        // rester ouverte (avant le correctif, la première flèche
        // fermait tout).
        CalendarDayButton? jour = ValAide.TrouverTous<CalendarDayButton>(calendrier!)
            .FirstOrDefault(b => b.IsSelected);
        if (jour != null)
        {
            jour.Focus();
            await ctx.PomperAsync();
            ValAide.LeverTouche(jour, Key.Right);
            await ctx.PomperAsync();
            ctx.Journal($"Après flèche droite : SelectedDate={dp.SelectedDate}, ouvert={dp.IsDropDownOpen}");
            ctx.Verifier(dp.IsDropDownOpen, "Flèche droite : la Popup s'est fermée (navigation clavier cassée)");
        }
        else
        {
            ctx.Journal("Jour sélectionné introuvable : preuve par pose de sélection seulement.");
        }

        // Ce que ProcessSelection fait sur flèche : la sélection
        // change, la synchronisation suit, sans fermer.
        calendrier!.SelectedDate = new DateTime(2026, 12, 8);
        await ctx.PomperAsync();
        ctx.Verifier(dp.IsDropDownOpen, "Sélection calendrier : Popup fermée à tort");
        ctx.VerifierEgal<DateTime?>(new DateTime(2026, 12, 8), dp.SelectedDate,
            "Sélection calendrier synchronisée sans fermeture");

        // Click d'un jour (Entrée/Espace produisent le même Click) : ferme.
        CalendarDayButton? jourChoisi = ValAide.TrouverTous<CalendarDayButton>(calendrier)
            .FirstOrDefault(b => b.IsSelected)
            ?? ValAide.TrouverTous<CalendarDayButton>(calendrier).FirstOrDefault();
        ctx.Verifier(jourChoisi != null, "DatePicker : aucun CalendarDayButton trouvé");
        jourChoisi!.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, jourChoisi));
        await ctx.PomperAsync();
        ctx.Verifier(!dp.IsDropDownOpen, "Click jour : Popup toujours ouverte");
        ctx.VerifierEgal<DateTime?>(new DateTime(2026, 12, 8), dp.SelectedDate, "Click jour : date confirmée");

        // Échap : ferme et restaure la date d'ouverture.
        dp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);
        DateTime? photo = dp.SelectedDate;
        calendrier.SelectedDate = new DateTime(2026, 12, 13);
        await ctx.PomperAsync();
        ctx.VerifierEgal<DateTime?>(new DateTime(2026, 12, 13), dp.SelectedDate,
            "Avant Échap : sélection déplacée synchronisée");
        ValAide.LeverTouche(calendrier, Key.Escape);
        await ctx.PomperAsync();
        ctx.Verifier(!dp.IsDropDownOpen, "Échap : Popup toujours ouverte");
        ctx.VerifierEgal(photo, dp.SelectedDate, "Échap : date d'ouverture restaurée");
    }
}
