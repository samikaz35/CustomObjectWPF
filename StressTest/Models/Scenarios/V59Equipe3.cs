using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — Équipe 3 (2026-12-06) : familles non balayées
// (glisser-déposer hostile, clavier complet, access keys, culture,
// DPI, impression). Chaque scénario échoue sur le code d'avant les
// correctifs de l'équipe 3 et passe après.
// =====================================================================

internal static class Equipe3Aides
{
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

    public static void EnvoyerTexte(UIElement element, string texte)
    {
        var composition = new TextComposition(InputManager.Current, element, texte);
        element.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
        {
            RoutedEvent = TextCompositionManager.TextInputEvent
        });
    }

    public static T? Partie<T>(Control controle, string nom) where T : class
    {
        controle.ApplyTemplate();
        return controle.Template?.FindName(nom, controle) as T;
    }

    public static IValueProvider? ValeurUIA(UIElement element)
        => UIElementAutomationPeer.CreatePeerForElement(element) as IValueProvider;

    /// <summary>IDataObject hostile : toutes les lectures lèvent.</summary>
    public sealed class DonneesHostiles : IDataObject
    {
        public object GetData(string format, bool autoConvert)
            => throw new InvalidOperationException("GetData hostile");
        public object GetData(string format)
            => throw new InvalidOperationException("GetData hostile");
        public object GetData(Type format)
            => throw new InvalidOperationException("GetData hostile");
        public bool GetDataPresent(string format, bool autoConvert)
            => throw new InvalidOperationException("GetDataPresent hostile");
        public bool GetDataPresent(string format)
            => throw new InvalidOperationException("GetDataPresent hostile");
        public bool GetDataPresent(Type format)
            => throw new InvalidOperationException("GetDataPresent hostile");
        public string[] GetFormats(bool autoConvert)
            => throw new InvalidOperationException("GetFormats hostile");
        public string[] GetFormats()
            => throw new InvalidOperationException("GetFormats hostile");
        public void SetData(string format, object data, bool autoConvert) { }
        public void SetData(string format, object data) { }
        public void SetData(Type format, object data) { }
        public void SetData(object data) { }
    }

    // DragEventArgs n'a aucun constructeur public (vérifié sur
    // le pack de référence net10 : CS1729) : le harnais passe
    // par le constructeur interne, comme les harnais WPF usuels.
    private static readonly ConstructorInfo CtorDragEventArgs =
        typeof(DragEventArgs).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance, null,
            new[]
            {
                typeof(IDataObject), typeof(DragDropKeyStates),
                typeof(DragDropEffects), typeof(DependencyObject),
                typeof(Point)
            }, null)!;

    public static DragEventArgs CreerDepot(
        IDataObject donnees, DragDropEffects effets, UIElement cible)
        => (DragEventArgs)CtorDragEventArgs.Invoke(new object[]
        {
            donnees, DragDropKeyStates.None, effets, cible, new Point(2, 2)
        });

    /// <summary>
    /// Simule un dépôt : PreviewDrop d'abord ; si la sonde ne
    /// refuse pas, le Drop natif suit (c'est lui qui plantait
    /// sur données hostiles avant l'équipe 3).
    /// </summary>
    public static DragEventArgs Deposer(UIElement cible, IDataObject donnees)
    {
        var preview = CreerDepot(donnees,
            DragDropEffects.Copy | DragDropEffects.Move, cible);
        preview.RoutedEvent = DragDrop.PreviewDropEvent;
        cible.RaiseEvent(preview);
        if (!preview.Handled)
        {
            var drop = CreerDepot(donnees,
                DragDropEffects.Copy | DragDropEffects.Move, cible);
            drop.RoutedEvent = DragDrop.DropEvent;
            cible.RaiseEvent(drop);
            return drop;
        }
        return preview;
    }
}

public sealed class Drg01DepotHostile : ScenarioBase
{
    public override string Id => "DRG-01";
    public override string Groupe => "Sécurité";
    public override string Titre => "Équipe 3 : dépôt d'un IDataObject hostile sur les champs plain (refus propre, aucun crash)";
    public override string Controle => "TextBox, SearchBox, ComboBox, NumericUpDown, DatePicker, TimePicker, TagBox, ColorPicker";
    public override string Description =>
        "Un IDataObject dont GetDataPresent/GetData lèvent est déposé sur chaque champ plain : " +
        "avant l'équipe 3, le Drop natif (GetPasteApplyFormat sans garde, sources WPF) plantait " +
        "l'hôte avant Pasting. Attendu : PreviewDrop refuse (Effects None, Handled), texte inchangé, " +
        "PasteRefused levé une fois sur les champs gardés. Un dépôt FileDrop ne change rien et ne " +
        "plante pas ; un dépôt texte légitime n'est pas refusé par la sonde.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        var texte = new TextBoxCustom { Width = 280, Text = "avant" };
        var recherche = new SearchBoxCustom { Width = 280, Text = "avant" };
        var combo = new ComboBoxCustom { Width = 280, IsEditable = true };
        combo.ItemsSource = new[] { "Pomme", "Banane" };
        var numerique = new NumericUpDownCustom { Width = 280, Value = 7 };
        var date = new DatePickerCustom { Width = 280 };
        var heure = new TimePickerCustom { Width = 280 };
        var tags = new TagBoxCustom { Width = 280 };
        var couleur = new ColorPickerCustom { Width = 280 };
        foreach (UIElement c in new UIElement[] { texte, recherche, combo, numerique, date, heure, tags, couleur })
            panneau.Children.Add(c);
        await ctx.PomperAsync();
        panneau.UpdateLayout();

        int refus = 0;
        texte.PasteRefused += (s, e) => refus++;
        recherche.PasteRefused += (s, e) => refus++;
        combo.PasteRefused += (s, e) => refus++;

        var cibles = new (string Nom, UIElement? Cible)[]
        {
            ("TextBoxCustom", texte),
            ("SearchBoxCustom", recherche),
            ("ComboBox PART_EditBox", Equipe3Aides.Partie<TextBox>(combo, "PART_EditBox")),
            ("Numeric PART_ValueBox", Equipe3Aides.Partie<TextBox>(numerique, "PART_ValueBox")),
            ("Date PART_DateTextBox", Equipe3Aides.Partie<TextBox>(date, "PART_DateTextBox")),
            ("Time PART_TimeTextBox", Equipe3Aides.Partie<TextBox>(heure, "PART_TimeTextBox")),
            ("TagBox PART_InputBox", Equipe3Aides.Partie<TextBox>(tags, "PART_InputBox")),
            ("ColorPicker PART_HexBox", Equipe3Aides.Partie<TextBox>(couleur, "PART_HexBox")),
        };

        foreach ((string nom, UIElement? cible) in cibles)
        {
            ctx.Verifier(cible != null, $"DRG-01 {nom} : partie introuvable");
            DragEventArgs resultat = Equipe3Aides.Deposer(cible!, new Equipe3Aides.DonneesHostiles());
            ctx.Verifier(resultat.Handled && resultat.Effects == DragDropEffects.None,
                $"DRG-01 {nom} : dépôt hostile non refusé (Handled={resultat.Handled}, Effects={resultat.Effects})");
            ctx.Journal($"DRG-01 {nom} : dépôt hostile refusé proprement.");
        }
        ctx.Verifier(texte.Text == "avant" && recherche.Text == "avant",
            "DRG-01 : le texte des champs a changé pendant un dépôt hostile");
        ctx.Verifier(refus == 3,
            $"DRG-01 : PasteRefused levé {refus} fois, attendu 3 (TextBox, SearchBox, ComboBox)");

        // FileDrop : aucun crash, aucun changement.
        var fichiers = new DataObject();
        fichiers.SetData(DataFormats.FileDrop, new[] { "C:\\inexistant.txt" });
        Equipe3Aides.Deposer(texte, fichiers);
        ctx.Verifier(texte.Text == "avant", "DRG-01 : FileDrop a modifié le texte");

        // Texte légitime : la sonde ne refuse pas.
        var legitime = new DataObject();
        legitime.SetData(DataFormats.UnicodeText, "bonjour");
        var preview = Equipe3Aides.CreerDepot(legitime,
            DragDropEffects.Copy, texte);
        preview.RoutedEvent = DragDrop.PreviewDropEvent;
        texte.RaiseEvent(preview);
        ctx.Verifier(!preview.Handled,
            "DRG-01 : la sonde a refusé un dépôt texte légitime");
        ctx.Journal("DRG-01 : FileDrop sans effet, dépôt légitime laissé au natif.");
    }
}

public sealed class Clv01ComboClavier : ScenarioBase
{
    public override string Id => "CLV-01";
    public override string Groupe => "Clavier";
    public override string Titre => "Équipe 3 : ComboBox — arrêt Tab unique, flèches liste fermée, F4 (parité native)";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Tab traverse le ComboBox en un seul arrêt (avant : contrôle + bouton + champ). Liste fermée : " +
        "Bas/Haut changent la sélection sans ouvrir (avant : Bas ouvrait, Haut rien), Fin/Début aux " +
        "extrémités, F4 bascule, Échap ferme. Mode éditable : Tab pose le focus dans le champ sans ouvrir.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);
        var avant = new Button { Content = "avant" };
        var combo = new ComboBoxCustom { Width = 280 };
        combo.ItemsSource = new[] { "Pomme", "Banane", "Cerise" };
        combo.SelectedIndex = 0;
        var apres = new Button { Content = "après" };
        panneau.Children.Add(avant);
        panneau.Children.Add(combo);
        panneau.Children.Add(apres);
        await ctx.PomperAsync();
        panneau.UpdateLayout();

        avant.Focus();
        await ctx.PomperAsync();
        avant.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        await ctx.PomperAsync();
        ctx.Verifier(combo.IsKeyboardFocusWithin,
            $"CLV-01 : Tab n'a pas atteint le ComboBox (focus={Keyboard.FocusedElement})");
        UIElement? focusCombo = Keyboard.FocusedElement as UIElement;
        focusCombo?.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(Keyboard.FocusedElement, apres),
            $"CLV-01 : arrêt Tab en trop dans le ComboBox (focus={Keyboard.FocusedElement}, attendu bouton après)");

        combo.Focus();
        await ctx.PomperAsync();
        Equipe3Aides.EnvoyerTouche(combo, Key.Down);
        ctx.Verifier(combo.SelectedIndex == 1 && !combo.IsDropDownOpen,
            $"CLV-01 : Bas fermé -> index {combo.SelectedIndex}, ouvert={combo.IsDropDownOpen} (attendu 1, fermé)");
        Equipe3Aides.EnvoyerTouche(combo, Key.Down);
        Equipe3Aides.EnvoyerTouche(combo, Key.Up);
        ctx.Verifier(combo.SelectedIndex == 1,
            $"CLV-01 : Bas+Bas+Haut -> index {combo.SelectedIndex}, attendu 1");
        Equipe3Aides.EnvoyerTouche(combo, Key.End);
        ctx.Verifier(combo.SelectedIndex == 2, $"CLV-01 : Fin -> {combo.SelectedIndex}, attendu 2");
        Equipe3Aides.EnvoyerTouche(combo, Key.Home);
        ctx.Verifier(combo.SelectedIndex == 0, $"CLV-01 : Début -> {combo.SelectedIndex}, attendu 0");
        Equipe3Aides.EnvoyerTouche(combo, Key.F4);
        await ctx.PomperAsync();
        ctx.Verifier(combo.IsDropDownOpen, "CLV-01 : F4 n'a pas ouvert la liste");
        Equipe3Aides.EnvoyerTouche(combo, Key.Escape);
        await ctx.PomperAsync();
        ctx.Verifier(!combo.IsDropDownOpen, "CLV-01 : Échap n'a pas fermé la liste");

        // Éditable : Tab pose le focus dans le champ, liste fermée.
        combo.IsEditable = true;
        await ctx.PomperAsync();
        avant.Focus();
        avant.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        await ctx.PomperAsync();
        TextBox? champ = Equipe3Aides.Partie<TextBox>(combo, "PART_EditBox");
        ctx.Verifier(champ != null && champ.IsKeyboardFocused,
            "CLV-01 éditable : Tab n'a pas posé le focus dans le champ de frappe");
        ctx.Verifier(!combo.IsDropDownOpen,
            "CLV-01 éditable : Tab a ouvert la liste (parité native : fermée)");
        ctx.Journal("CLV-01 : Tab unique, flèches/Début/Fin/F4/Échap conformes.");
    }
}

public sealed class Clv02TabStopsChamps : ScenarioBase
{
    public override string Id => "CLV-02";
    public override string Groupe => "Clavier";
    public override string Titre => "Équipe 3 : Date/Time/ColorPicker — arrêt Tab unique et frappe immédiate";
    public override string Controle => "DatePickerCustom, TimePickerCustom, ColorPickerCustom";
    public override string Description =>
        "Tab atteint chaque champ en un arrêt et le focus part dans le champ de frappe (avant : " +
        "contrôle + champ + bouton, frappe morte au premier arrêt). F4 bascule calendrier/sélecteur/palette ; " +
        "Échap referme le ColorPicker en annulant.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);
        var avant = new Button { Content = "avant" };
        var date = new DatePickerCustom { Width = 280 };
        var heure = new TimePickerCustom { Width = 280 };
        var couleur = new ColorPickerCustom { Width = 280 };
        var apres = new Button { Content = "après" };
        panneau.Children.Add(avant);
        panneau.Children.Add(date);
        panneau.Children.Add(heure);
        panneau.Children.Add(couleur);
        panneau.Children.Add(apres);
        await ctx.PomperAsync();
        panneau.UpdateLayout();

        avant.Focus();
        avant.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        await ctx.PomperAsync();
        TextBox? champDate = Equipe3Aides.Partie<TextBox>(date, "PART_DateTextBox");
        ctx.Verifier(champDate != null && champDate.IsKeyboardFocused,
            $"CLV-02 : Tab n'a pas posé le focus dans le champ date (focus={Keyboard.FocusedElement})");
        champDate!.Text = "15/06/2025";
        Equipe3Aides.EnvoyerTouche(champDate, Key.Enter);
        ctx.Verifier(date.SelectedDate == new DateTime(2025, 6, 15),
            $"CLV-02 : date tapée non validée ({date.SelectedDate})");
        Equipe3Aides.EnvoyerTouche(champDate, Key.F4);
        await ctx.PomperAsync();
        ctx.Verifier(date.IsDropDownOpen, "CLV-02 : F4 n'a pas ouvert le calendrier");
        Equipe3Aides.EnvoyerTouche(champDate, Key.F4);
        await ctx.PomperAsync();
        ctx.Verifier(!date.IsDropDownOpen, "CLV-02 : F4 n'a pas refermé le calendrier");

        champDate.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        await ctx.PomperAsync();
        TextBox? champHeure = Equipe3Aides.Partie<TextBox>(heure, "PART_TimeTextBox");
        ctx.Verifier(champHeure != null && champHeure.IsKeyboardFocused,
            $"CLV-02 : Tab date->heure sans arrêt en trop (focus={Keyboard.FocusedElement})");
        champHeure!.Text = "14:30";
        Equipe3Aides.EnvoyerTouche(champHeure, Key.Enter);
        ctx.Verifier(heure.SelectedTime == new TimeSpan(14, 30, 0),
            $"CLV-02 : heure tapée non validée ({heure.SelectedTime})");

        champHeure.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        await ctx.PomperAsync();
        ctx.Verifier(couleur.IsKeyboardFocused,
            $"CLV-02 : Tab heure->couleur (focus={Keyboard.FocusedElement})");
        Equipe3Aides.EnvoyerTouche(couleur, Key.F4);
        await ctx.PomperAsync();
        ctx.Verifier(couleur.IsDropDownOpen, "CLV-02 : F4 n'a pas ouvert la palette");
        Equipe3Aides.EnvoyerTouche(couleur, Key.Escape);
        await ctx.PomperAsync();
        ctx.Verifier(!couleur.IsDropDownOpen, "CLV-02 : Échap n'a pas fermé la palette");

        couleur.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(Keyboard.FocusedElement, apres),
            $"CLV-02 : arrêt Tab en trop après le ColorPicker (focus={Keyboard.FocusedElement})");
        ctx.Journal("CLV-02 : arrêts uniques, frappe immédiate, F4/Échap conformes.");
    }
}

public sealed class Clv03RechercheFrappe : ScenarioBase
{
    public override string Id => "CLV-03";
    public override string Groupe => "Clavier";
    public override string Titre => "Équipe 3 : ComboBox — recherche par frappe (TextSearch) liste fermée";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Taper « b » sélectionne Banane sans ouvrir (avant : rien), « ba » reste sur Banane, " +
        "après 1 s de pause « c » sélectionne Cerise, « b » répété cycle entre les B. " +
        "Comparaison culture (voir CUL-02 pour tr-TR).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Plafond absolu (audit plafonds 2026-12-07) : coût
    // dominant délibéré — 3 pauses de 1 100 ms (reset
    // TextSearch entre frappes) = 3 300 ms imposés par le
    // scénario + 4 frappes pompées ; durées mesurées
    // 3 341-3 641 ms (journaux 18-28), très stables. La
    // base par défaut 2 000 était impossible par
    // construction.
    public override long SeuilLentMs => 4000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);
        var combo = new ComboBoxCustom { Width = 280 };
        combo.ItemsSource = new[] { "Pomme", "Banane", "Cerise", "Blette" };
        combo.SelectedIndex = 0;
        panneau.Children.Add(combo);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        combo.Focus();
        await ctx.PomperAsync();

        Equipe3Aides.EnvoyerTexte(combo, "b");
        ctx.Verifier(combo.SelectedIndex == 1 && !combo.IsDropDownOpen,
            $"CLV-03 : « b » -> index {combo.SelectedIndex}, ouvert={combo.IsDropDownOpen} (attendu 1, fermé)");
        Equipe3Aides.EnvoyerTexte(combo, "a");
        ctx.Verifier(combo.SelectedIndex == 1,
            $"CLV-03 : « ba » -> index {combo.SelectedIndex}, attendu 1 (Banane gardée)");
        await ctx.AttendreAsync(1100);
        Equipe3Aides.EnvoyerTexte(combo, "c");
        ctx.Verifier(combo.SelectedIndex == 2,
            $"CLV-03 : « c » après pause -> index {combo.SelectedIndex}, attendu 2 (Cerise)");
        await ctx.AttendreAsync(1100);
        Equipe3Aides.EnvoyerTexte(combo, "b");
        ctx.Verifier(combo.SelectedIndex == 3,
            $"CLV-03 : « b » -> index {combo.SelectedIndex}, attendu 3 (Blette, suivant)");
        await ctx.AttendreAsync(1100);
        Equipe3Aides.EnvoyerTexte(combo, "b");
        ctx.Verifier(combo.SelectedIndex == 1,
            $"CLV-03 : « b » répété -> index {combo.SelectedIndex}, attendu 1 (cycle Banane)");
        ctx.Journal("CLV-03 : recherche par frappe conforme (préfixe, pause, cycle).");
    }
}

public sealed class Ak01AccessKeys : ScenarioBase
{
    public override string Id => "AK-01";
    public override string Groupe => "Clavier";
    public override string Titre => "Équipe 3 : mnemonics (AccessKey) sur CheckBox/RadioButton/ToggleSwitch";
    public override string Controle => "CheckBoxCustom, RadioButtonCustom, ToggleSwitchCustom, ButtonCustom, ExpanderCustom, TabControlCustom, ComboBoxCustom, SegmentedControlCustom";
    public override string Description =>
        "Content=\"_Fichier\" : le ContentPresenter RecognizesAccessKey crée un AccessText, " +
        "la touche est parsée (AccessKey) et enregistrée, l'affichage retire le souligné " +
        "(AccessText.Text garde la valeur brute — sources WPF : le retrait se fait au rendu " +
        "interne, RemoveAccessKeyMarker), Alt+touche active le contrôle, et le nom UIA reste " +
        "sans souligné. Avant l'équipe 3, le présentateur sans RecognizesAccessKey affichait " +
        "le souligné littéral et Alt+F ne faisait rien.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);
        var coche = new CheckBoxCustom { Content = "_Fichier" };
        var radio = new RadioButtonCustom { Content = "_Oui", GroupName = "ak" };
        var bascule = new ToggleSwitchCustom { Content = "_Actif" };
        int clics = 0;
        var bouton = new ButtonCustom { Content = "_Valider" };
        bouton.Click += (_, _) => clics++;
        var expanseur = new ExpanderCustom { Header = "_Réglages", Content = new TextBlock { Text = "contenu" } };
        var onglets = new TabControlCustom { Width = 400, Height = 150 };
        onglets.Items.Add(new TabItem { Header = "Premier", Content = new TextBlock { Text = "un" } });
        onglets.Items.Add(new TabItem { Header = "_Page", Content = new TextBlock { Text = "deux" } });
        // Témoin natif (AK-01, 2026-12-06) : ProcessKey avec
        // isAlt=false hors mode menu ne consomme rien, même
        // pour un CheckBox WPF — le scénario simulait Alt+touche
        // avec isAlt=false. Le témoin prouve la parité avant
        // les activations custom (isAlt=true).
        var temoinNatif = new System.Windows.Controls.CheckBox { Content = "_Test" };
        var liste = new ListBoxCustom { Width = 300, Height = 100 };
        // "_Zulu" et non "_Alpha" (verdict Samuel
        // 2026-12-08) : la touche A dupliquait celle du
        // ToggleSwitch "_Actif" — en doublon, le natif
        // cycle le focus sans activer (IsMultiple), ce
        // qui rendait l'assertion Alt+A impossible par
        // construction. Aucune assertion ne porte sur
        // la touche de cet item ; Alt+B reste la preuve
        // item de liste.
        liste.ItemsSource = new List<string> { "_Zulu", "_Beta" };
        // Champ ComboBox fermé (AK-01, T5) : le mnemonic de
        // l'élément choisi focalise le champ sans ouvrir la
        // liste ni changer la sélection (parité ComboBox
        // natif) ; le peer d'item expose la touche et un nom
        // sans marqueur.
        var combo = new ComboBoxCustom { Width = 300 };
        combo.ItemsSource = new List<string> { "_Gamma", "_Delta" };
        combo.SelectedIndex = 1;
        // Segmented (AK-01, T5) : la sonde AccessKeyPressed
        // ne doit rien activer (une lecture UIA de la touche
        // ne change pas la sélection) ; Alt+touche active.
        var segmente = new SegmentedControlCustom { Width = 300 };
        segmente.ItemsSource = new List<string> { "_Nord", "S_ud" };
        segmente.SelectedIndex = 0;
        panneau.Children.Add(temoinNatif);
        panneau.Children.Add(coche);
        panneau.Children.Add(radio);
        panneau.Children.Add(bascule);
        panneau.Children.Add(bouton);
        panneau.Children.Add(expanseur);
        panneau.Children.Add(onglets);
        panneau.Children.Add(liste);
        panneau.Children.Add(combo);
        panneau.Children.Add(segmente);
        await ctx.PomperAsync();
        panneau.UpdateLayout();

        // 1. AccessText présent, touche parsée, affichage sans
        // souligné. AccessText.Text rend la valeur brute
        // (« _Fichier », sources WPF) : l'affichage se prouve
        // par AccessKey + le retrait du marqueur (même
        // algorithme que RemoveAccessKeyMarker), pas par Text.
        // DIAG-AK01-CB (journal 64, piège journal-seulement,
        // assertions inchangées) : nomme l'état du
        // présentateur CheckBox (template, sélecteur,
        // RecognizesAccessKey, enfant) quand l'AccessText
        // est absent.
        {
            var presCb = ValAide.TrouverTous<ContentPresenter>(coche).FirstOrDefault();
            string enfantCb = presCb != null && VisualTreeHelper.GetChildrenCount(presCb) > 0
                ? VisualTreeHelper.GetChild(presCb, 0).GetType().Name : "aucun";
            ctx.Journal($"DIAG-AK01-CB : presentateur={presCb?.GetType().Name ?? "null"} template={presCb?.ContentTemplate?.GetType().Name ?? "null"} selecteur={presCb?.ContentTemplateSelector?.GetType().Name ?? "null"} recognizes={presCb?.RecognizesAccessKey} content=[{presCb?.Content}] enfant={enfantCb}");
        }
        foreach ((string nom, Control controle, char touche, string affiche) in new (string, Control, char, string)[]
        {
            ("CheckBox", coche, 'F', "Fichier"),
            ("RadioButton", radio, 'O', "Oui"),
            ("ToggleSwitch", bascule, 'A', "Actif"),
            ("Button", bouton, 'V', "Valider"),
            ("Expander", expanseur, 'R', "Réglages"),
        })
        {
            AccessText? texte = TrouverAccessText(controle);
            ctx.Verifier(texte != null,
                $"AK-01 {nom} : aucun AccessText (mnemonic non reconnu)");
            ctx.Verifier(texte!.AccessKey == touche,
                $"AK-01 {nom} : AccessKey [{texte.AccessKey}], attendu [{touche}]");
            ctx.Verifier(RetirerMarqueur(texte.Text) == affiche,
                $"AK-01 {nom} : texte affiché [{RetirerMarqueur(texte.Text)}], attendu [{affiche}] sans souligné");
            // Nom UIA sans souligné (le peer retire le marqueur).
            AutomationPeer? pair = UIElementAutomationPeer.CreatePeerForElement(controle);
            ctx.Verifier(pair != null && !pair.GetName().Contains('_'),
                $"AK-01 {nom} : nom UIA [{pair?.GetName()}] contient un souligné");
            ctx.Journal($"AK-01 {nom} : AccessText touche [{touche}], nom UIA [{pair!.GetName()}].");
        }

        // Onglet : l'en-tête vit dans le conteneur TabItem.
        var conteneurPage = onglets.ItemContainerGenerator.ContainerFromIndex(1) as TabItem;
        ctx.Verifier(conteneurPage != null, "AK-01 TabItem : conteneur introuvable");
        AccessText? texteOnglet = TrouverAccessText(conteneurPage!);
        ctx.Verifier(texteOnglet != null && texteOnglet.AccessKey == 'P',
            $"AK-01 TabItem : AccessKey [{texteOnglet?.AccessKey}], attendu [P]");
        AutomationPeer? pairOnglet = UIElementAutomationPeer.CreatePeerForElement(conteneurPage!);
        ctx.Verifier(pairOnglet != null && !pairOnglet.GetName().Contains('_'),
            $"AK-01 TabItem : nom UIA [{pairOnglet?.GetName()}] contient un souligné");

        // 2. Activation réelle : ProcessKey rejoue Alt+touche
        // dans la portée de la fenêtre (le chemin
        // d'AccessKeyManager, pas un appel direct au contrôle).
        Window? fenetre = Window.GetWindow(ctx.Zone);
        ctx.Verifier(fenetre != null, "AK-01 : fenêtre introuvable pour ProcessKey");
        // Portée corrigée (verdict Samuel 2026-12-08,
        // sources AccessKeyManager) : GetTargetsForScope
        // compare scope == elementInfo.Scope, et le
        // scope d'élément par défaut est la
        // PresentationSource, pas la Window — passer la
        // Window donnait NoMatch aux deux appels. Le 3e
        // paramètre de ProcessKey est isMultiple
        // (existsElsewhere), pas isAlt : en cible unique
        // il active et rend false (LastMatch) ; le
        // gating Alt vit dans OnKeyDown, pas ProcessKey.
        PresentationSource? source = PresentationSource.FromVisual(fenetre!);
        ctx.Verifier(source != null, "AK-01 : PresentationSource introuvable pour ProcessKey");
        ctx.Verifier(AccessKeyManager.IsKeyRegistered(source, "T"),
            "AK-01 témoin natif : touche T non enregistrée dans la portée");
        AccessKeyManager.ProcessKey(source, "T", false);
        ctx.Verifier(temoinNatif.IsChecked == true,
            $"AK-01 témoin natif : Alt+T n'a pas coché le CheckBox WPF (IsChecked={temoinNatif.IsChecked})");
        // ProcessKey rend vrai seulement en cibles multiples
        // (MoreMatches, sources AccessKeyManager) : en cible
        // unique il active puis rend faux (LastMatch) — le
        // retour n'est pas le verdict. On exige la touche
        // enregistrée dans la portée, puis l'effet.
        void Activer(string touche)
        {
            ctx.Verifier(AccessKeyManager.IsKeyRegistered(source, touche),
                $"AK-01 : touche {touche} non enregistrée dans la portée fenêtre");
            AccessKeyManager.ProcessKey(source, touche, false);
        }
        Activer("F");
        ctx.Verifier(coche.IsChecked == true,
            $"AK-01 : Alt+F n'a pas coché le CheckBox (IsChecked={coche.IsChecked})");
        Activer("O");
        ctx.Verifier(radio.IsChecked == true,
            $"AK-01 : Alt+O n'a pas coché le RadioButton (IsChecked={radio.IsChecked})");
        Activer("A");
        ctx.Verifier(bascule.IsChecked == true,
            $"AK-01 : Alt+A n'a pas basculé le ToggleSwitch (IsChecked={bascule.IsChecked})");
        Activer("V");
        ctx.Verifier(clics == 1,
            $"AK-01 : Alt+V n'a pas cliqué le Button (clics={clics})");
        Activer("R");
        ctx.Verifier(expanseur.IsExpanded,
            $"AK-01 : Alt+R n'a pas déplié l'Expander (IsExpanded={expanseur.IsExpanded})");
        // DIAG v3 (journal-seulement) : journal d'écriture SelectedIndex librairie.
        string DiagEcritureAk01(object selecteur)
        {
            try
            {
                var type = typeof(CustomObjectWPF.Model.ListBoxCustom).Assembly
                    .GetType("CustomObjectWPF.Model.SelectionSelectorGarde");
                var methode = type?.GetMethod("DiagEcritureIndex",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                return methode?.Invoke(null, new[] { selecteur }) as string ?? "ecriture[absente]";
            }
            catch { return "ecriture[illisible]"; }
        }
        Activer("P");
        ctx.Journal($"DIAG-AK01 AltP-synchrone : SelectedIndex={onglets.SelectedIndex} c0.IsSelected={(onglets.ItemContainerGenerator.ContainerFromIndex(0) as TabItem)?.IsSelected} c1.IsSelected={(onglets.ItemContainerGenerator.ContainerFromIndex(1) as TabItem)?.IsSelected} SelectedItem={(onglets.SelectedItem as TabItem)?.Header}");
        await ctx.PomperAsync();
        object? localAk = onglets.ReadLocalValue(System.Windows.Controls.Primitives.Selector.SelectedIndexProperty);
        object? interneAk = typeof(System.Windows.Controls.Primitives.Selector).GetProperty("InternalSelectedIndex",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(onglets);
        ctx.Journal($"DIAG-AK01 AltP : SelectedIndex={onglets.SelectedIndex} interne={interneAk} local={localAk?.GetType().Name}:{localAk} c0.IsSelected={(onglets.ItemContainerGenerator.ContainerFromIndex(0) as TabItem)?.IsSelected} c1.IsSelected={(onglets.ItemContainerGenerator.ContainerFromIndex(1) as TabItem)?.IsSelected} SelectedItem={(onglets.SelectedItem as TabItem)?.Header} devisePos={onglets.Items.CurrentPosition} {DiagEcritureAk01(onglets)}");
        ctx.Verifier(onglets.SelectedIndex == 1,
            $"AK-01 : Alt+P n'a pas sélectionné l'onglet (SelectedIndex={onglets.SelectedIndex})");
        // Item de liste : le mnemonic du texte d'item focalise
        // le conteneur, la sélection suit (parité ListBox natif).
        // DIAG-AK01-B (journal 62, journal-seulement) : la
        // touche B n'était pas enregistrée au journal 61 —
        // nommer le maillon (AccessText absent, texte sans
        // marqueur, cible/portée de l'événement) avant tout
        // correctif. Aucune assertion touchée.
        try
        {
            var conteneurBeta = liste.ItemContainerGenerator.ContainerFromIndex(1) as ListBoxItem;
            AccessText? texteBeta = conteneurBeta != null ? TrouverAccessText(conteneurBeta) : null;
            string detailBeta = "aucun conteneur";
            if (conteneurBeta != null)
            {
                var typesBeta = new List<string>();
                var pileBeta = new Stack<DependencyObject>();
                pileBeta.Push(conteneurBeta);
                while (pileBeta.Count > 0 && typesBeta.Count < 14)
                {
                    DependencyObject noeudBeta = pileBeta.Pop();
                    typesBeta.Add(noeudBeta.GetType().Name);
                    int enfantsBeta = VisualTreeHelper.GetChildrenCount(noeudBeta);
                    for (int iBeta = enfantsBeta - 1; iBeta >= 0; iBeta--)
                        pileBeta.Push(VisualTreeHelper.GetChild(noeudBeta, iBeta));
                }
                detailBeta = string.Join(">", typesBeta);
            }
            string cibleBeta = "aucun AccessText";
            if (texteBeta != null)
            {
                var argsBeta = new AccessKeyPressedEventArgs("B");
                texteBeta.RaiseEvent(argsBeta);
                cibleBeta = $"cible={argsBeta.Target?.GetType().Name ?? "null"} portee={argsBeta.Scope?.GetType().Name ?? "null"}";
            }
            ctx.Journal($"DIAG-AK01-B : conteneur={conteneurBeta != null} focusable={conteneurBeta?.Focusable} accessText={texteBeta != null} touche={texteBeta?.AccessKey} texte=[{texteBeta?.Text}] enregistreeB={AccessKeyManager.IsKeyRegistered(source, "B")} {cibleBeta} arbre={detailBeta}");
        }
        catch (Exception exBeta)
        {
            ctx.Journal($"DIAG-AK01-B illisible : {exBeta.GetType().Name}");
        }
        Activer("B");
        // DIAG-AK01-B2 (journal 66, journal-seulement) :
        // Alt+B enregistré, cible ListBoxItem, mais
        // SelectedIndex resté 0 — nommer focus/sélection
        // après activation (assertions inchangées).
        try
        {
            var conteneurBeta2 = liste.ItemContainerGenerator.ContainerFromIndex(1) as ListBoxItem;
            ctx.Journal($"DIAG-AK01-B2 : focusClavier={Keyboard.FocusedElement?.GetType().Name ?? "null"} betaFocus={conteneurBeta2?.IsKeyboardFocused} betaSelectionne={conteneurBeta2?.IsSelected} listeFocus={liste.IsKeyboardFocusWithin} index={liste.SelectedIndex}");
        }
        catch (Exception exB2) { ctx.Journal($"DIAG-AK01-B2 illisible : {exB2.GetType().Name}"); }
        ctx.Verifier(liste.SelectedIndex == 1,
            $"AK-01 : Alt+B n'a pas sélectionné l'item Beta (SelectedIndex={liste.SelectedIndex})");
        // Champ ComboBox fermé : Alt+D (élément choisi
        // « _Delta ») focalise le champ, liste toujours
        // fermée, sélection inchangée.
        // DIAG journal 68 (journal-seulement) : état
        // d'enregistrement de la touche D avant activation.
        try
        {
            ctx.Journal($"DIAG-AK01-D : enregistreeD={AccessKeyManager.IsKeyRegistered(source, "D")} comboCharge={combo.IsLoaded} index={combo.SelectedIndex} focus={Keyboard.FocusedElement?.GetType().Name ?? "null"}");
        }
        catch (Exception exD) { ctx.Journal($"DIAG-AK01-D illisible : {exD.GetType().Name}"); }
        Activer("D");
        ctx.Verifier(combo.IsKeyboardFocused && !combo.IsDropDownOpen && combo.SelectedIndex == 1,
            $"AK-01 ComboBox : Alt+D focus={combo.IsKeyboardFocused}, ouverte={combo.IsDropDownOpen}, index={combo.SelectedIndex} (attendu focus vrai, fermée, 1)");
        // Peer d'item : touche exposée, nom sans marqueur.
        AutomationPeer? pairCombo = UIElementAutomationPeer.CreatePeerForElement(combo);
        var enfantsCombo = pairCombo?.GetChildren();
        string toucheItem = enfantsCombo is { Count: > 0 } ? enfantsCombo[0].GetAccessKey() : "(aucun enfant)";
        string nomItem = enfantsCombo is { Count: > 0 } ? enfantsCombo[0].GetName() : "(aucun enfant)";
        ctx.Verifier(enfantsCombo != null && enfantsCombo.Count == 2
            && toucheItem == "G" && nomItem == "Gamma",
            $"AK-01 ComboBox : peer item touche [{toucheItem}], nom [{nomItem}] (attendu G / Gamma)");
        // Segmented : lire la touche du 2e segment par UIA
        // (sonde AccessKeyPressed) ne doit pas le sélectionner.
        AutomationPeer? pairSegmente = UIElementAutomationPeer.CreatePeerForElement(segmente);
        var enfantsSegmente = pairSegmente?.GetChildren();
        string toucheSegment = enfantsSegmente is { Count: > 1 } ? enfantsSegmente[1].GetAccessKey() : "(aucun enfant)";
        ctx.Verifier(enfantsSegmente != null && enfantsSegmente.Count == 2
            && toucheSegment == "U" && segmente.SelectedIndex == 0,
            $"AK-01 Segmented : touche [{toucheSegment}], index après sonde={segmente.SelectedIndex} (attendu U / 0, sonde sans effet)");
        Activer("U");
        ctx.Verifier(segmente.SelectedIndex == 1,
            $"AK-01 Segmented : Alt+U n'a pas sélectionné le 2e segment (index={segmente.SelectedIndex})");
        ctx.Journal("AK-01 : mnemonics parsés, affichés sans souligné, activés, noms UIA propres.");
    }

    // Équivalent de AccessText.RemoveAccessKeyMarker
    // (interne au cadre) : le premier « _ » simple est
    // retiré, « __ » devient « _ ».
    private static string RetirerMarqueur(string texte)
    {
        int index = -1;
        for (int i = 0; i < texte.Length - 1; i++)
        {
            if (texte[i] == '_' && texte[i + 1] != '_') { index = i; break; }
        }
        if (index >= 0) texte = texte.Remove(index, 1);
        return texte.Replace("__", "_");
    }

    private static AccessText? TrouverAccessText(DependencyObject racine)
    {
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is AccessText texte) return texte;
            AccessText? trouve = TrouverAccessText(enfant);
            if (trouve != null) return trouve;
        }
        return null;
    }
}

public sealed class Cul01ChiffresNatifs : ScenarioBase
{
    public override string Id => "CUL-01";
    public override string Groupe => "Culture";
    public override string Titre => "Équipe 3 : chiffres natifs ar-EG acceptés (Numeric, Date, Time, Hex)";
    public override string Controle => "NumericUpDownCustom, DatePickerCustom, TimePickerCustom, ColorPickerCustom";
    public override string Description =>
        "Sous culture ar-EG, les valeurs posées en chiffres arabo-indiens (١٢٣٤٫٥, ١٥/٠٦/٢٠٢٥, ١٤:٣٠, " +
        "#FF٠٠٠٠) sont acceptées via UIA SetValue / TryParseHex. Avant l'équipe 3, tous les " +
        "parseurs .NET les rejetaient et le commit restaurait l'ancienne valeur.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        CultureInfo avant = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("ar-EG");
            var panneau = new StackPanel();
            ctx.Zone.Children.Add(panneau);
            // Bornes élargies : le Maximum par défaut (100)
            // bornait 1234.5 à 100 et le scénario accusait la
            // normalisation (run 97c6278 : « nombre arabe ->
            // 100 » = coercition, pas échec de parse).
            var numerique = new NumericUpDownCustom { Width = 280, Minimum = -10000, Maximum = 10000 };
            var date = new DatePickerCustom { Width = 280 };
            var heure = new TimePickerCustom { Width = 280 };
            panneau.Children.Add(numerique);
            panneau.Children.Add(date);
            panneau.Children.Add(heure);
            await ctx.PomperAsync();
            panneau.UpdateLayout();

            IValueProvider? valeurNombre = Equipe3Aides.ValeurUIA(numerique);
            ctx.Verifier(valeurNombre != null, "CUL-01 : peer Numeric sans IValueProvider");
            valeurNombre!.SetValue("١٢٣٤٫٥");
            ctx.Verifier(numerique.Value == 1234.5,
                $"CUL-01 : nombre arabe -> {numerique.Value}, attendu 1234.5");
            // Séparateur de milliers ٬ (U+066C) : retiré par
            // la normalisation, valeur inchangée.
            valeurNombre.SetValue("١٬٢٣٤٫٥");
            ctx.Verifier(numerique.Value == 1234.5,
                $"CUL-01 : nombre arabe avec milliers -> {numerique.Value}, attendu 1234.5");
            // Moins ASCII en tête : rejeté avant le correctif
            // (NegativeSign ar-EG = « ؜- ») ; minus final
            // (ordre visuel) ramené en tête.
            valeurNombre.SetValue("-١٢٣٤٫٥");
            ctx.Verifier(numerique.Value == -1234.5,
                $"CUL-01 : nombre arabe négatif -> {numerique.Value}, attendu -1234.5");
            valeurNombre.SetValue("١٢٣٤٫٥-");
            ctx.Verifier(numerique.Value == -1234.5,
                $"CUL-01 : minus final -> {numerique.Value}, attendu -1234.5");
            // Chiffres persans étendus (U+06F0-06F9) sous
            // culture ar-EG : mappés aussi.
            valeurNombre.SetValue("۱۲۳۴٫۵");
            ctx.Verifier(numerique.Value == 1234.5,
                $"CUL-01 : nombre persan -> {numerique.Value}, attendu 1234.5");

            IValueProvider? valeurDate = Equipe3Aides.ValeurUIA(date);
            ctx.Verifier(valeurDate != null, "CUL-01 : peer Date sans IValueProvider");
            valeurDate!.SetValue("١٥/٠٦/٢٠٢٥");
            ctx.Verifier(date.SelectedDate == new DateTime(2025, 6, 15),
                $"CUL-01 : date arabe -> {date.SelectedDate}, attendu 2025-06-15");

            IValueProvider? valeurHeure = Equipe3Aides.ValeurUIA(heure);
            ctx.Verifier(valeurHeure != null, "CUL-01 : peer Time sans IValueProvider");
            valeurHeure!.SetValue("١٤:٣٠");
            ctx.Verifier(heure.SelectedTime == new TimeSpan(14, 30, 0),
                $"CUL-01 : heure arabe -> {heure.SelectedTime}, attendu 14:30");

            ctx.Verifier(ColorPickerCustom.TryParseHex("#FF٠٠٠٠", out Color couleur)
                && couleur == Color.FromRgb(0xFF, 0x00, 0x00),
                "CUL-01 : hex en chiffres arabes rejeté");
            ctx.Journal("CUL-01 : chiffres natifs acceptés partout.");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = avant;
        }
    }
}

public sealed class Cul02FiltreTurc : ScenarioBase
{
    public override string Id => "CUL-02";
    public override string Groupe => "Culture";
    public override string Titre => "Équipe 3 : filtre ComboBox sensible à la culture (tr-TR : I trouve ıspanak)";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Sous tr-TR, taper « I » dans le ComboBox éditable garde « ıspanak » visible (parité " +
        "TextSearch, CompareInfo culture). Avant l'équipe 3, OrdinalIgnoreCase l'excluait. " +
        "La recherche par frappe fermée suit la même comparaison.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        CultureInfo avant = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
            var panneau = new StackPanel();
            ctx.Zone.Children.Add(panneau);
            var combo = new ComboBoxCustom { Width = 280, IsEditable = true };
            combo.ItemsSource = new[] { "ıspanak", "pomme", "İstanbul" };
            panneau.Children.Add(combo);
            await ctx.PomperAsync();
            panneau.UpdateLayout();

            TextBox? champ = Equipe3Aides.Partie<TextBox>(combo, "PART_EditBox");
            ListBox? liste = Equipe3Aides.Partie<ListBox>(combo, "PART_ListBox");
            ctx.Verifier(champ != null && liste != null, "CUL-02 : parties introuvables");
            champ!.Focus();
            champ.Text = "I";
            await ctx.PomperAsync();
            panneau.UpdateLayout();
            var visibles = liste!.Items.Cast<object?>().Select(i => i?.ToString()).ToList();
            ctx.Verifier(visibles.Contains("ıspanak"),
                $"CUL-02 : « I » a exclu ıspanak (visibles : {string.Join(", ", visibles)})");
            ctx.Verifier(!visibles.Contains("pomme"),
                "CUL-02 : « I » a gardé pomme à tort");

            champ.Text = "i";
            await ctx.PomperAsync();
            visibles = liste.Items.Cast<object?>().Select(i => i?.ToString()).ToList();
            ctx.Verifier(visibles.Contains("İstanbul"),
                $"CUL-02 : « i » a exclu İstanbul (visibles : {string.Join(", ", visibles)})");
            ctx.Journal("CUL-02 : filtre turc conforme (I/ı, i/İ).");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = avant;
        }
    }
}

public sealed class Dpi01SuiviPopup : ScenarioBase
{
    public override string Id => "DPI-01";
    public override string Groupe => "Affichage";
    public override string Titre => "Équipe 3 : popup suit son champ après déplacement (écart DIP, régression DPI)";
    public override string Controle => "ComboBoxCustom (PopupFollowHelper)";
    public override string Description =>
        "La liste ouverte suit le champ déplacé de (+150, +80) à 2 px près. L'écart popup est " +
        "capturé en DIP depuis l'équipe 3 : après un déplacement vers un écran à DPI différent, " +
        "l'attendu se recalcule à la nouvelle échelle (l'ancien écart en pixels physiques " +
        "décalait le popup de la différence d'échelle). Le changement de DPI lui-même n'est pas " +
        "simulable dans le harnais : la mathématique est prouvée en console " +
        "(TestsEquipe3.Test_EcartPopupDpi), ce scénario prouve le suivi de bout en bout.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var toile = new Canvas();
        ctx.Zone.Children.Add(toile);
        var combo = new ComboBoxCustom { Width = 280 };
        combo.ItemsSource = new[] { "Pomme", "Banane", "Cerise" };
        Canvas.SetLeft(combo, 20);
        Canvas.SetTop(combo, 20);
        toile.Children.Add(combo);
        await ctx.PomperAsync();
        toile.UpdateLayout();

        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(150);
        var popup = Equipe3Aides.Partie<System.Windows.Controls.Primitives.Popup>(combo, "PART_Popup");
        ctx.Verifier(popup?.Child is FrameworkElement, "DPI-01 : popup sans contenu");
        var contenu = (FrameworkElement)popup!.Child!;
        Point avantPopup = contenu.PointToScreen(new Point(0, 0));
        Point avantChamp = combo.PointToScreen(new Point(0, 0));
        // DIAG-DPI01 avant/apres (journal-seulement, push
        // 221) : géométrie avant/après journalisée pour
        // rendre le verdict lisible sans reconstruction
        // (journal 226 : avant 0,34 ; résidu de bord 17
        // au pas 0, reel épinglé à 744). Seuils de
        // lecture pré-enregistrés : bord prouvé +
        // attendu atteignable -> aide « bord correction
        // directe » puis convergence, ecartApres =
        // ecartAvant à 2 px près ; attente=1 répété sans
        // ligne bord = détection de bord manquée ;
        // convergence sans ligne bord = chemin itératif
        // suffisant dans cette géométrie. Assertions
        // inchangées.
        ctx.Journal($"DIAG-DPI01 avant : champ=({avantChamp.X:0.##},{avantChamp.Y:0.##}) popup=({avantPopup.X:0.##},{avantPopup.Y:0.##}) ecart=({avantPopup.X - avantChamp.X:0.##},{avantPopup.Y - avantChamp.Y:0.##}) largeurPopup={contenu.ActualWidth:0.##} zoneTravailDroite={SystemParameters.WorkArea.Right:0.##}");

        Canvas.SetLeft(combo, 170);
        Canvas.SetTop(combo, 100);
        // DIAG-DPI01 (journal-seulement, run 58 écart
        // 43,34 intermittent) : écart et offsets à
        // chaque pompe après le déplacement — nomme si
        // la chaîne de revérification converge, attend
        // la complétion native, ou s'épuise.
        for (int pasDpi = 0; pasDpi < 8; pasDpi++)
        {
            await ctx.PomperAsync();
            Point pDpi = contenu.PointToScreen(new Point(0, 0));
            Point cDpi = combo.PointToScreen(new Point(0, 0));
            double echelleDpi = PresentationSource.FromVisual(contenu)?.CompositionTarget?.TransformToDevice.M11 ?? 0;
            string diagPopup = "absent";
            try
            {
                diagPopup = typeof(CustomObjectWPF.Model.ListBoxCustom).Assembly
                    .GetType("CustomObjectWPF.Model.PopupFollowHelper")
                    ?.GetField("DiagDernierEtat", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                    ?.GetValue(null) as string ?? "absent";
            }
            catch { diagPopup = "illisible"; }
            ctx.Journal($"DIAG-DPI01 pas {pasDpi} : ecartX={pDpi.X - cDpi.X:0.##} ecartY={pDpi.Y - cDpi.Y:0.##} offsetH={popup!.HorizontalOffset:0.##} offsetV={popup!.VerticalOffset:0.##} echelle={echelleDpi:0.##} reel=({pDpi.X:0.##},{pDpi.Y:0.##}) largeurPopup={contenu.ActualWidth:0.##} zoneTravailDroite={SystemParameters.WorkArea.Right:0.##} aide=[{diagPopup}]");
        }
        await ctx.AttendreAsync(200);
        Point apresPopup = contenu.PointToScreen(new Point(0, 0));
        Point apresChamp = combo.PointToScreen(new Point(0, 0));
        ctx.Journal($"DIAG-DPI01 apres : champ=({apresChamp.X:0.##},{apresChamp.Y:0.##}) popup=({apresPopup.X:0.##},{apresPopup.Y:0.##}) ecart=({apresPopup.X - apresChamp.X:0.##},{apresPopup.Y - apresChamp.Y:0.##}) offsetH={popup!.HorizontalOffset:0.##} offsetV={popup!.VerticalOffset:0.##}");

        double ecartAvantX = avantPopup.X - avantChamp.X;
        double ecartApresX = apresPopup.X - apresChamp.X;
        double ecartAvantY = avantPopup.Y - avantChamp.Y;
        double ecartApresY = apresPopup.Y - apresChamp.Y;
        ctx.Verifier(Math.Abs(ecartApresX - ecartAvantX) <= 2 && Math.Abs(ecartApresY - ecartAvantY) <= 2,
            $"DPI-01 : écart popup/champ dérivé (avant {ecartAvantX:0.#},{ecartAvantY:0.#} ; après {ecartApresX:0.#},{ecartApresY:0.#})");
        combo.IsDropDownOpen = false;
        ctx.Journal("DPI-01 : popup suit le champ sans dérive.");
    }
}

public sealed class Imp01RenduPopupOuverte : ScenarioBase
{
    public override string Id => "IMP-01";
    public override string Groupe => "Affichage";
    public override string Titre => "Équipe 3 : rendu/impression avec popup ouverte et gros document (aucun crash, aucun orphelin)";
    public override string Controle => "ComboBoxCustom, RichTextBoxCustom";
    public override string Description =>
        "RenderTargetBitmap (le chemin de PrintVisual) sur un ComboBox liste ouverte et sur un " +
        "RichTextBox chargé de 5 000 paragraphes : aucun crash, la popup reste fonctionnelle " +
        "après le rendu et se ferme proprement. La popup est une fenêtre séparée : elle n'entre " +
        "pas dans le rendu du propriétaire (parité native) et ne doit pas le casser.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);
        var combo = new ComboBoxCustom { Width = 280 };
        combo.ItemsSource = new[] { "Pomme", "Banane", "Cerise" };
        var editeur = new RichTextBoxCustom { Width = 400, Height = 200 };
        panneau.Children.Add(combo);
        panneau.Children.Add(editeur);
        await ctx.PomperAsync();
        panneau.UpdateLayout();

        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        var renduCombo = new RenderTargetBitmap(300, 60, 96, 96, PixelFormats.Pbgra32);
        renduCombo.Render(combo);
        ctx.Verifier(combo.IsDropDownOpen, "IMP-01 : le rendu a fermé la popup");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Verifier(!combo.IsDropDownOpen, "IMP-01 : popup orpheline après rendu");

        var texte = new System.Text.StringBuilder();
        for (int i = 0; i < 5000; i++) texte.Append("Paragraphe ").Append(i).Append(" de remplissage.\n");
        editeur.Text = texte.ToString();
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        var renduEditeur = new RenderTargetBitmap(400, 200, 96, 96, PixelFormats.Pbgra32);
        renduEditeur.Render(editeur);
        ctx.Verifier(editeur.Text != null && editeur.Text.Contains("Paragraphe 4999"),
            "IMP-01 : document altéré par le rendu");
        ctx.Journal("IMP-01 : rendus propres, popup fonctionnelle après impression simulée.");
    }
}
