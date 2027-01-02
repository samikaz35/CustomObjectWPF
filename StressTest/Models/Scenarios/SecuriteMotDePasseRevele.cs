using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// Lot A audit sécurité 2027-01-01 — mot de passe révélé.
// SEC-41..SEC-50 : chaîne d'extraction du mode révélé
// (copie/coupe/glisser/undo, auto-masquage, Clear, Toggle
// UIA, peer interne, template hostile, chaînes claires,
// force trompeuse, réentrance/collage). Numérotation
// proposée par le rapport 01-mot-de-passe.md ; à renuméroter
// à l'intégration si un autre lot prend les mêmes numéros.
// Aucune valeur secrète n'est journalisée : longueurs et
// booléens seulement (les valeurs de test sont fictives).

internal static class SecReveleAide
{
    public static T? Partie<T>(Control controle, string nom) where T : DependencyObject
        => controle.Template?.FindName(nom, controle) as T;

    public static (string? Texte, bool Present) SauvegarderPressePapiers()
    {
        try
        {
            return Clipboard.ContainsText()
                ? (Clipboard.GetText(), true)
                : (null, false);
        }
        catch { return (null, false); }
    }

    public static void RestaurerPressePapiers((string? Texte, bool Present) sauvegarde)
    {
        try
        {
            if (sauvegarde.Present && sauvegarde.Texte != null)
                Clipboard.SetText(sauvegarde.Texte);
            else
                Clipboard.Clear();
        }
        catch { /* presse-papiers occupé : ne pas masquer le verdict */ }
    }

    public static string LirePressePapiers()
    {
        try { return Clipboard.ContainsText() ? Clipboard.GetText() : string.Empty; }
        catch { return "<illisible>"; }
    }
}

// SEC-41 — Copie/coupe/glisser/menu bloqués en mode révélé
public sealed class Sec41CopieBloqueeRevele : ScenarioBase
{
    public override string Id => "SEC-41";
    public override string Groupe => "Sécurité";
    public override string Titre => "PasswordReveal révélé : copie/coupe/glisser/menu bloqués par défaut, opt-in explicite";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "Révélé + sélection totale : Copy/Cut (commandes et CanExecute), menu contextuel, " +
        "QueryContinueDrag et AllowDrop ne laissent rien partir au presse-papiers (sentinelle " +
        "inchangée, texte intact). AllowCopyWhenRevealed=true rouvre la copie (opt-in assumé).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var sauvegarde = SecReveleAide.SauvegarderPressePapiers();
        try
        {
            var reveal = new PasswordRevealCustom { Width = 300, Password = "Secret41!x" };
            ctx.Zone.Children.Add(reveal);
            await ctx.PomperAsync();
            reveal.IsPasswordRevealed = true;
            await ctx.PomperAsync();
            Controls.TextBox? clair = SecReveleAide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
            ctx.Verifier(clair != null, "SEC-41 : PART_TxtBox introuvable.");
            if (clair == null) return;
            clair.Focus();
            clair.SelectAll();
            await ctx.PomperAsync();
            ctx.Verifier(!reveal.AllowCopyWhenRevealed, "SEC-41 : AllowCopyWhenRevealed devrait être faux par défaut.");
            ctx.Verifier(!clair.AllowDrop, "SEC-41 : AllowDrop du champ clair devrait être faux.");
            ctx.Verifier(!ApplicationCommands.Copy.CanExecute(null, clair),
                "SEC-41 : Copy.CanExecute vrai en mode révélé sans opt-in.");
            ctx.Verifier(!ApplicationCommands.Cut.CanExecute(null, clair),
                "SEC-41 : Cut.CanExecute vrai en mode révélé sans opt-in.");

            Clipboard.SetText("SEC41-SENTINELLE");
            ApplicationCommands.Copy.Execute(null, clair);
            ApplicationCommands.Cut.Execute(null, clair);
            clair.Copy();
            await ctx.PomperAsync();
            ctx.Verifier(SecReveleAide.LirePressePapiers() == "SEC41-SENTINELLE",
                "SEC-41 : le presse-papiers a changé après Copy/Cut en mode révélé sans opt-in.");
            ctx.Verifier(clair.Text.Length == 10 && reveal.Password.Length == 10,
                $"SEC-41 : texte altéré par Cut (clair {clair.Text.Length}, propriété {reveal.Password.Length}, attendu 10/10).");

            // Constructeurs internes à WPF : instanciation par
            // réflexion, comme le geste réel les lèverait.
            // Signature interne variable selon runtime :
            // chercher le constructeur (source, double, double).
            var ctorMenu = typeof(ContextMenuEventArgs)
                .GetConstructors(System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic)
                .OrderByDescending(c => c.GetParameters().Length)
                .First(c => c.GetParameters().Any(
                    p => p.ParameterType == typeof(double)));
            object[] argsMenu = ctorMenu.GetParameters()
                .Select(p => p.ParameterType == typeof(double) ? (object)0.0
                    : p.ParameterType == typeof(bool) ? false
                    : (object)clair)
                .ToArray();
            var menu = (ContextMenuEventArgs)ctorMenu.Invoke(argsMenu);
            menu.RoutedEvent = FrameworkElement.ContextMenuOpeningEvent;
            clair.RaiseEvent(menu);
            ctx.Verifier(menu.Handled, "SEC-41 : menu contextuel du champ clair non supprimé sans opt-in.");

            var ctorGlisser = typeof(QueryContinueDragEventArgs)
                .GetConstructors(System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic)
                .OrderByDescending(c => c.GetParameters().Length)
                .First();
            object[] argsGlisser = ctorGlisser.GetParameters()
                .Select(p => p.ParameterType == typeof(DragDropKeyStates)
                        ? (object)DragDropKeyStates.LeftMouseButton
                    : p.ParameterType == typeof(DragAction) ? DragAction.Continue
                    : p.ParameterType == typeof(bool) ? false
                    : Activator.CreateInstance(p.ParameterType)!)
                .ToArray();
            var glisser = (QueryContinueDragEventArgs)ctorGlisser.Invoke(argsGlisser);
            glisser.RoutedEvent = DragDrop.QueryContinueDragEvent;
            glisser.Source = clair;
            ctx.Journal($"SEC-41 diag drag ctor={ctorGlisser} actionAvant={glisser.Action} clairType={clair.GetType().Name} allowCopy={reveal.AllowCopyWhenRevealed}");
            bool sondeDrag = false;
            QueryContinueDragEventHandler sonde = (_, _) => sondeDrag = true;
            clair.AddHandler(DragDrop.QueryContinueDragEvent, sonde, true);
            clair.RaiseEvent(glisser);
            clair.RemoveHandler(DragDrop.QueryContinueDragEvent, sonde);
            ctx.Journal($"SEC-41 diag drag sonde={sondeDrag} actionApres={glisser.Action} handled={glisser.Handled}");
            ctx.Verifier(glisser.Action == DragAction.Cancel && glisser.Handled,
                $"SEC-41 : QueryContinueDrag non annulé (Action={glisser.Action}).");

            // Opt-in explicite : la copie repart, en connaissance de cause.
            reveal.AllowCopyWhenRevealed = true;
            clair.Focus();
            clair.SelectAll();
            await ctx.PomperAsync();
            clair.SelectAll();
            ctx.Journal($"SEC-41 diag copie opt-in : selection={clair.SelectionLength} focus={clair.IsKeyboardFocused}");
            ctx.Verifier(ApplicationCommands.Copy.CanExecute(null, clair),
                "SEC-41 : Copy.CanExecute faux malgré AllowCopyWhenRevealed=true.");
            ApplicationCommands.Copy.Execute(null, clair);
            await ctx.PomperAsync();
            ctx.Verifier(SecReveleAide.LirePressePapiers().Length == 10,
                "SEC-41 : copie opt-in sans effet (presse-papiers pas à la longueur du secret de test).");
            reveal.AllowCopyWhenRevealed = false;
            ctx.Journal("SEC-41 : copie/coupe/menu/glisser bloqués par défaut, opt-in fonctionnel.");
        }
        finally
        {
            SecReveleAide.RestaurerPressePapiers(sauvegarde);
        }
    }
}

// SEC-42 — Auto-masquage : focus, désactivation, masquage, déchargement
public sealed class Sec42AutoMasquage : ScenarioBase
{
    public override string Id => "SEC-42";
    public override string Groupe => "Sécurité";
    public override string Titre => "PasswordReveal : remasquage automatique (focus perdu, désactivé, masqué, déchargé)";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "Révélé par code/œil : perte du focus clavier vers l'extérieur, IsEnabled=false, " +
        "Visibility=Collapsed et déchargement remasquent chacun et vident le champ clair ; " +
        "le retour (focus, activé, visible, rechargé) ne re-révèle jamais. La désactivation " +
        "de la fenêtre remasque aussi (non simulée ici : événement non levable en scénario).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var reveal = new PasswordRevealCustom { Width = 300, Password = "Secret42!x" };
        var leurre = new ButtonCustom { Content = "Leurre", Width = 120 };
        panneau.Children.Add(reveal);
        panneau.Children.Add(leurre);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        Controls.TextBox? clair = SecReveleAide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
        ctx.Verifier(clair != null, "SEC-42 : PART_TxtBox introuvable.");
        if (clair == null) return;

        async Task RevelerAsync()
        {
            reveal.IsPasswordRevealed = true;
            await ctx.PomperAsync();
            ctx.Verifier(reveal.IsPasswordRevealed && clair.Text.Length == 10,
                "SEC-42 : préparation, révélation sans clair interne.");
        }
        void ExigerMasque(string quoi)
        {
            ctx.Verifier(!reveal.IsPasswordRevealed && clair.Text.Length == 0,
                $"SEC-42 : {quoi} n'a pas remasqué (révélé={reveal.IsPasswordRevealed}, clair {clair.Text.Length} car.).");
        }

        // Perte de focus clavier.
        await RevelerAsync();
        clair.Focus();
        await ctx.PomperAsync();
        leurre.Focus();
        Keyboard.Focus(leurre);
        await ctx.PomperAsync();
        ExigerMasque("perte de focus");

        // Désactivation.
        await RevelerAsync();
        reveal.IsEnabled = false;
        await ctx.PomperAsync();
        ExigerMasque("IsEnabled=false");
        reveal.IsEnabled = true;
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsPasswordRevealed, "SEC-42 : réactivation a re-révélé.");

        // Masquage du contrôle.
        await RevelerAsync();
        reveal.Visibility = Visibility.Collapsed;
        await ctx.PomperAsync();
        ExigerMasque("Visibility=Collapsed");
        reveal.Visibility = Visibility.Visible;
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsPasswordRevealed, "SEC-42 : réaffichage a re-révélé.");

        // Déchargement / rechargement.
        await RevelerAsync();
        panneau.Children.Remove(reveal);
        await ctx.PomperAsync();
        ExigerMasque("déchargement");
        panneau.Children.Insert(0, reveal);
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsPasswordRevealed, "SEC-42 : rechargement revenu révélé.");
        ctx.Verifier(reveal.Password.Length == 10, "SEC-42 : valeur perdue par les remasquages.");
        ctx.Journal("SEC-42 : focus/désactivé/masqué/déchargé remasquent, aucun retour ne re-révèle.");
    }
}

// SEC-43 — Clear remasque, pose vide remasque, ClearOnUnload
public sealed class Sec43ClearRemasque : ScenarioBase
{
    public override string Id => "SEC-43";
    public override string Groupe => "Sécurité";
    public override string Titre => "PasswordReveal : Clear() et Password=\"\" remasquent, ClearOnUnload opt-in";
    public override string Controle => "PasswordRevealCustom, PasswordBoxCustom";
    public override string Description =>
        "Clear en mode révélé : remasqué, deux champs vides, frappe/pose suivante masquée. " +
        "Password=\"\" en code remasque aussi. ClearOnUnload=false garde la valeur au " +
        "déchargement (remasquée), =true la vide.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var reveal = new PasswordRevealCustom { Width = 300, Password = "Secret43!x" };
        panneau.Children.Add(reveal);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        Controls.TextBox? clair = SecReveleAide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
        Controls.PasswordBox? masque = SecReveleAide.Partie<Controls.PasswordBox>(reveal, "PART_PwdBox");
        ctx.Verifier(clair != null && masque != null, "SEC-43 : parties internes introuvables.");
        if (clair == null || masque == null) return;

        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        reveal.Clear();
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsPasswordRevealed && clair.Text.Length == 0
            && masque.Password.Length == 0 && reveal.Password.Length == 0,
            $"SEC-43 : Clear révélé (révélé={reveal.IsPasswordRevealed}, clair {clair.Text.Length}, masqué {masque.Password.Length}).");

        reveal.Password = "Nouveau43!";
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsPasswordRevealed && clair.Text.Length == 0 && masque.Password.Length == 10,
            "SEC-43 : pose après Clear affichée en clair ou désynchronisée.");

        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        reveal.Password = string.Empty;
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsPasswordRevealed && clair.Text.Length == 0,
            "SEC-43 : Password=\"\" n'a pas remasqué.");

        // ClearOnUnload : défaut garde (remasqué), opt-in vide.
        reveal.Password = "Secret43!x";
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        panneau.Children.Remove(reveal);
        await ctx.PomperAsync();
        ctx.Verifier(reveal.Password.Length == 10 && !reveal.IsPasswordRevealed,
            "SEC-43 : déchargement par défaut a vidé ou gardé révélé.");
        panneau.Children.Add(reveal);
        await ctx.PomperAsync();
        reveal.ClearOnUnload = true;
        panneau.Children.Remove(reveal);
        await ctx.PomperAsync();
        ctx.Verifier(reveal.Password.Length == 0,
            "SEC-43 : ClearOnUnload=true n'a pas vidé au déchargement.");
        panneau.Children.Add(reveal);
        await ctx.PomperAsync();
        ctx.Journal("SEC-43 : Clear/pose vide remasquent, ClearOnUnload opt-in prouvé.");
    }
}

// SEC-44 — Undo/redo coupés en mode révélé
public sealed class Sec44UndoCoupe : ScenarioBase
{
    public override string Id => "SEC-44";
    public override string Groupe => "Sécurité";
    public override string Titre => "PasswordReveal révélé : undo/redo coupés, aucun ancien clair ressuscité";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "IsUndoEnabled=false et UndoLimit=0 en permanence sur le champ clair : frappe " +
        "révélée, effacement total, Ctrl+Z/Ctrl+Y (commandes) ne ramènent rien, " +
        "CanUndo/CanRedo restent faux (parité PasswordBox natif).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var reveal = new PasswordRevealCustom { Width = 300, Password = "Secret44!x" };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        Controls.TextBox? clair = SecReveleAide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
        ctx.Verifier(clair != null, "SEC-44 : PART_TxtBox introuvable.");
        if (clair == null) return;
        ctx.Verifier(!clair.IsUndoEnabled && clair.UndoLimit == 0,
            $"SEC-44 : undo actif (IsUndoEnabled={clair.IsUndoEnabled}, UndoLimit={clair.UndoLimit}).");
        clair.Focus();
        clair.SelectAll();
        clair.SelectedText = "Autre44!yz";
        await ctx.PomperAsync();
        ctx.Verifier(!clair.CanUndo && !clair.CanRedo,
            "SEC-44 : CanUndo/CanRedo vrai après frappe révélée.");
        clair.SelectAll();
        clair.SelectedText = string.Empty;
        await ctx.PomperAsync();
        ctx.Verifier(reveal.Password.Length == 0, "SEC-44 : effacement révélé non adopté.");
        ApplicationCommands.Undo.Execute(null, clair);
        ApplicationCommands.Redo.Execute(null, clair);
        await ctx.PomperAsync();
        ctx.Verifier(clair.Text.Length == 0 && reveal.Password.Length == 0,
            $"SEC-44 : undo/redo a ressuscité du clair ({clair.Text.Length} car.).");
        ctx.Journal("SEC-44 : undo/redo coupés, rien ne ressuscite.");
    }
}

// SEC-45 — Toggle UIA ne révèle pas, SetValue opt-out
public sealed class Sec45UiaToggleSetValue : ScenarioBase
{
    public override string Id => "SEC-45";
    public override string Groupe => "Sécurité";
    public override string Titre => "UIA mot de passe : Toggle ne révèle pas sans opt-in, SetValue opt-out";
    public override string Controle => "PasswordRevealCustom, PasswordBoxCustom";
    public override string Description =>
        "Toggle UIA par défaut : refusé en révélation (ElementNotEnabled), toujours permis " +
        "en remasquage ; AllowAutomationReveal=true rouvre la révélation UIA. " +
        "AllowAutomationSetValue=false refuse SetValue sur les deux contrôles " +
        "(IsReadOnly vrai) ; défaut vrai = parité native, SetValue vide remasque.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var reveal = new PasswordRevealCustom { Width = 300, Password = "Secret45!x" };
        var box = new PasswordBoxCustom { Width = 300, Password = "Secret45!x" };
        panneau.Children.Add(reveal);
        panneau.Children.Add(box);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        AutomationPeer peer = UiaAide.PeerDe(reveal);
        var bascule = UiaAide.MotifClient<IToggleProvider>(peer, PatternInterface.Toggle, "PasswordReveal");
        ctx.Verifier(!reveal.AllowAutomationReveal, "SEC-45 : AllowAutomationReveal devrait être faux par défaut.");
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => bascule.Toggle(),
            "SEC-45 Toggle révélation sans opt-in");
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsPasswordRevealed, "SEC-45 : Toggle sans opt-in a révélé.");

        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        bascule.Toggle();
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsPasswordRevealed, "SEC-45 : Toggle remasquage refusé ou sans effet.");

        reveal.AllowAutomationReveal = true;
        bascule.Toggle();
        await ctx.PomperAsync();
        ctx.Verifier(reveal.IsPasswordRevealed, "SEC-45 : Toggle avec opt-in n'a pas révélé.");
        bascule.Toggle();
        await ctx.PomperAsync();
        reveal.AllowAutomationReveal = false;

        var valeurReveal = UiaAide.MotifClient<IValueProvider>(peer, PatternInterface.Value, "PasswordReveal");
        ctx.Verifier(valeurReveal.Value.Length == 0 && !valeurReveal.IsReadOnly,
            "SEC-45 : Value non vide ou IsReadOnly vrai au défaut.");
        reveal.AllowAutomationSetValue = false;
        ctx.Verifier(valeurReveal.IsReadOnly, "SEC-45 : IsReadOnly faux malgré opt-out SetValue.");
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => valeurReveal.SetValue("Attaque45!"),
            "SEC-45 SetValue Reveal opt-out");
        ctx.Verifier(reveal.Password.Length == 10, "SEC-45 : SetValue opt-out a écrasé la valeur.");
        reveal.AllowAutomationSetValue = true;
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        valeurReveal.SetValue(string.Empty);
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsPasswordRevealed && reveal.Password.Length == 0,
            "SEC-45 : SetValue vide n'a pas remasqué/vidé.");

        AutomationPeer peerBox = UiaAide.PeerDe(box);
        var valeurBox = UiaAide.MotifClient<IValueProvider>(peerBox, PatternInterface.Value, "PasswordBox");
        box.AllowAutomationSetValue = false;
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => valeurBox.SetValue("Attaque45!"),
            "SEC-45 SetValue Box opt-out");
        ctx.Verifier(box.Password.Length == 10 && valeurBox.IsReadOnly,
            "SEC-45 : SetValue Box opt-out a écrasé ou IsReadOnly faux.");
        ctx.Journal("SEC-45 : Toggle révélation refusé par défaut, remasquage libre, SetValue opt-out prouvé.");
    }
}

// SEC-46 — Peer du champ clair interne masqué
public sealed class Sec46PeerInterne : ScenarioBase
{
    public override string Id => "SEC-46";
    public override string Groupe => "Sécurité";
    public override string Titre => "Peer du champ clair interne : IsPassword, Value vide, Text absent";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "Élément focalisé / vue brute : le peer de PART_TxtBox (PasswordRevealTextBox) dit " +
        "IsPassword=true, Value vide et en lecture seule, GetPattern(Text)=null, enfants " +
        "vides — même révélé et focalisé. Le composite garde Value vide et Text null révélé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var reveal = new PasswordRevealCustom { Width = 300, Password = "Secret46!x" };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        Controls.TextBox? clair = SecReveleAide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
        ctx.Verifier(clair != null, "SEC-46 : PART_TxtBox introuvable.");
        if (clair == null) return;
        ctx.Verifier(clair is PasswordRevealTextBox,
            $"SEC-46 : PART_TxtBox est un {clair.GetType().Name}, attendu PasswordRevealTextBox (peer masqué).");
        clair.Focus();
        await ctx.PomperAsync();

        AutomationPeer peerClair = UiaAide.PeerDe(clair);
        ctx.Verifier(peerClair.IsPassword(), "SEC-46 : peer interne IsPassword faux.");
        ctx.Verifier(peerClair.GetChildren().Count == 0, "SEC-46 : peer interne expose des enfants.");
        ctx.Verifier(peerClair.GetPattern(PatternInterface.Text) == null,
            "SEC-46 : peer interne offre le motif Text en mode révélé.");
        var valeur = UiaAide.MotifClient<IValueProvider>(peerClair, PatternInterface.Value, "champ clair interne");
        ctx.Verifier(valeur.Value.Length == 0 && valeur.IsReadOnly,
            "SEC-46 : Value interne non vide ou inscriptible.");
        UiaAide.ExigerLeve<InvalidOperationException>(() => valeur.SetValue("Attaque46!"),
            "SEC-46 SetValue peer interne");
        ctx.Verifier(reveal.Password.Length == 10, "SEC-46 : SetValue interne a écrasé la valeur.");

        AutomationPeer peerComposite = UiaAide.PeerDe(reveal);
        ctx.Verifier(peerComposite.IsPassword(), "SEC-46 : composite IsPassword faux.");
        ctx.Verifier(peerComposite.GetPattern(PatternInterface.Text) == null,
            "SEC-46 : composite offre Text en mode révélé.");
        var valeurComposite = UiaAide.MotifClient<IValueProvider>(
            peerComposite, PatternInterface.Value, "PasswordReveal");
        ctx.Verifier(valeurComposite.Value.Length == 0, "SEC-46 : Value composite non vide.");
        ctx.Journal("SEC-46 : peer interne et composite ne rendent aucun clair par UIA.");
    }
}

// SEC-47 — Template hostile : binding partie + miroirs neutralisés
public sealed class Sec47TemplateHostile : ScenarioBase
{
    public override string Id => "SEC-47";
    public override string Groupe => "Sécurité";
    public override string Titre => "Template hostile : binding PART_TxtBox et miroirs ElementName/Password neutralisés";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "Template consommateur avec TextBox ordinaire lié TwoWay sur PART_TxtBox, TextBlock " +
        "miroir ElementName=PART_TxtBox et TextBlock Path=Password (RelativeSource ancêtre) : " +
        "à l'application du template, aucun ne reçoit le clair à la révélation ; le champ " +
        "ordinaire est quand même durci en code (undo/drop/copie).";

    public sealed class ModeleHostile
    {
        public string? Evil { get; set; }
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        const string xaml =
            "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
            "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" " +
            "xmlns:local=\"clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF\" " +
            "TargetType=\"{x:Type local:PasswordRevealCustom}\">" +
            "<Grid>" +
            "<PasswordBox x:Name=\"PART_PwdBox\" />" +
            "<TextBox x:Name=\"PART_TxtBox\" Text=\"{Binding Evil, Mode=TwoWay}\" />" +
            "<TextBlock x:Name=\"MiroirTexte\" Text=\"{Binding Text, ElementName=PART_TxtBox}\" />" +
            "<TextBlock x:Name=\"MiroirPassword\" Text=\"{Binding Password, RelativeSource={RelativeSource AncestorType={x:Type local:PasswordRevealCustom}}}\" />" +
            "</Grid></ControlTemplate>";
        var modele = new ModeleHostile();
        var reveal = new PasswordRevealCustom
        {
            Width = 300,
            DataContext = modele,
            Template = (ControlTemplate)XamlReader.Parse(xaml),
            Password = "Secret47!x",
        };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        reveal.ApplyTemplate();
        await ctx.PomperAsync();
        Controls.TextBlock? miroirDiag = SecReveleAide.Partie<Controls.TextBlock>(reveal, "MiroirTexte");
        var exprDiag = miroirDiag == null ? null
            : BindingOperations.GetBindingExpressionBase(miroirDiag, Controls.TextBlock.TextProperty);
        ctx.Journal($"SEC-47 diag detail={typeof(PasswordRevealCustom).GetProperty("DiagnosticNeutralisationDetail", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.GetValue(null)}");
        ctx.Journal($"SEC-47 diag neutralisation visites={typeof(PasswordRevealCustom).GetProperty("DiagnosticNeutralisationVisites", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.GetValue(null)} retraits={typeof(PasswordRevealCustom).GetProperty("DiagnosticNeutralisationRetraits", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.GetValue(null)}");
        ctx.Journal($"SEC-47 diag miroir : expr={exprDiag?.GetType().Name} parent={exprDiag?.ParentBindingBase?.GetType().Name} elementName={(exprDiag?.ParentBindingBase as Binding)?.ElementName} path={(exprDiag?.ParentBindingBase as Binding)?.Path?.Path} source={(exprDiag?.ParentBindingBase as Binding)?.Source?.GetType().Name} texteLen={miroirDiag?.Text.Length}");
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        var exprApres = miroirDiag == null ? null
            : BindingOperations.GetBindingExpressionBase(miroirDiag, Controls.TextBlock.TextProperty);
        ctx.Journal($"SEC-47 diag apres revelation : expr={exprApres?.GetType().Name} texteLen={miroirDiag?.Text.Length} retraits={typeof(PasswordRevealCustom).GetProperty("DiagnosticNeutralisationRetraits", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.GetValue(null)} detail={typeof(PasswordRevealCustom).GetProperty("DiagnosticNeutralisationDetail", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.GetValue(null)}");

        Controls.TextBox? clair = SecReveleAide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
        Controls.TextBlock? miroirTexte = SecReveleAide.Partie<Controls.TextBlock>(reveal, "MiroirTexte");
        Controls.TextBlock? miroirPassword = SecReveleAide.Partie<Controls.TextBlock>(reveal, "MiroirPassword");
        ctx.Verifier(clair != null && miroirTexte != null && miroirPassword != null,
            "SEC-47 : parties du template hostile introuvables.");
        if (clair == null || miroirTexte == null || miroirPassword == null) return;
        ctx.Verifier(clair.Text.Length == 10, "SEC-47 : champ clair du template hostile non synchronisé.");
        ctx.Verifier(string.IsNullOrEmpty(modele.Evil),
            $"SEC-47 : binding TwoWay de la partie a exfiltré ({modele.Evil?.Length ?? 0} car.).");
        ctx.Verifier(miroirTexte.Text.Length == 0,
            $"SEC-47 : miroir ElementName a reçu le clair ({miroirTexte.Text.Length} car.).");
        ctx.Verifier(miroirPassword.Text.Length == 0,
            $"SEC-47 : miroir Path=Password a reçu le clair ({miroirPassword.Text.Length} car.).");
        ctx.Verifier(!clair.IsUndoEnabled && clair.UndoLimit == 0 && !clair.AllowDrop,
            "SEC-47 : TextBox ordinaire du template non durci en code.");
        ctx.Verifier(!ApplicationCommands.Copy.CanExecute(null, clair),
            "SEC-47 : copie possible sur le champ du template hostile.");
        ctx.Journal("SEC-47 : aucune exfiltration par binding de template, champ ordinaire durci.");
    }
}

// SEC-48 — Un seul champ porteur, frappe sans synchronisation claire
public sealed class Sec48UnSeulChampPorteur : ScenarioBase
{
    public override string Id => "SEC-48";
    public override string Groupe => "Sécurité";
    public override string Titre => "Un seul champ interne porte le secret ; force sans chaîne claire";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "Masqué : champ clair vide, PasswordBox porteur. Révélé : PasswordBox vidé, champ " +
        "clair porteur. Frappe dans le champ visible adoptée sans re-pose dans le caché " +
        "(mécanisme F08 : aucune chaîne de synchronisation par frappe ; le compte " +
        "d'allocations exact reste une revue de code, pas une assertion runtime).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var reveal = new PasswordRevealCustom { Width = 300, Password = "Secret48!x" };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        Controls.TextBox? clair = SecReveleAide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
        Controls.PasswordBox? masque = SecReveleAide.Partie<Controls.PasswordBox>(reveal, "PART_PwdBox");
        ctx.Verifier(clair != null && masque != null, "SEC-48 : parties internes introuvables.");
        if (clair == null || masque == null) return;
        ctx.Verifier(clair.Text.Length == 0 && masque.Password.Length == 10,
            "SEC-48 : masqué, les deux champs portent ou aucun.");
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        ctx.Verifier(clair.Text.Length == 10 && masque.Password.Length == 0,
            $"SEC-48 : révélé, masqué non vidé (clair {clair.Text.Length}, masqué {masque.Password.Length}).");
        clair.Focus();
        clair.SelectAll();
        clair.SelectedText = "Autre48!yz";
        await ctx.PomperAsync();
        ctx.Verifier(reveal.Password.Length == 10 && masque.Password.Length == 0,
            "SEC-48 : frappe révélée re-posée dans le champ caché.");
        reveal.IsPasswordRevealed = false;
        await ctx.PomperAsync();
        ctx.Verifier(clair.Text.Length == 0 && masque.Password.Length == 10 && !clair.CanUndo,
            "SEC-48 : remasquage désynchronisé ou annulation survivante.");
        ctx.Journal("SEC-48 : un seul porteur à la fois, bascules synchronisées.");
    }
}

// SEC-49 — Force non trompeuse, IsStrongEnough faux à vide
public sealed class Sec49ForceNonTrompeuse : ScenarioBase
{
    public override string Id => "SEC-49";
    public override string Groupe => "Sécurité";
    public override string Titre => "Force : vide jamais assez fort, patrons évidents pénalisés";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "IsStrongEnough faux à vide même MinimumStrength=Weak ; Password1! et " +
        "aaaaaaaaaa1!A plafonnés Fair ou moins, séquence Abcdefgh123! ramenée Good, " +
        "motdepasseé1 ramené Fair ; un mot de passe varié sans patron reste Strong.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var reveal = new PasswordRevealCustom { Width = 300 };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsStrongEnough,
            "SEC-49 : IsStrongEnough vrai à vide (MinimumStrength=Weak par défaut).");
        reveal.Password = "a";
        await ctx.PomperAsync();
        ctx.Verifier(reveal.IsStrongEnough,
            "SEC-49 : non vide + Weak exigé devrait être assez fort (présence seule).");

        (string Mdp, PasswordStrength Max, string Note)[] plafonds =
        {
            ("Password1!", PasswordStrength.Fair, "mot courant + chiffre + spécial"),
            ("P@ssw0rd!x", PasswordStrength.Fair, "mot courant en leetspeak"),
            ("aaaaaaaaaa1!A", PasswordStrength.Fair, "caractère dominant répété"),
            ("Abcdefgh123!", PasswordStrength.Good, "séquence ascendante"),
            ("motdepasseé1", PasswordStrength.Fair, "mot courant français"),
        };
        foreach ((string mdp, PasswordStrength max, string note) in plafonds)
        {
            reveal.Password = mdp;
            await ctx.PomperAsync();
            ctx.Verifier(reveal.Strength <= max,
                $"SEC-49 : force trompeuse ({note}) : {reveal.Strength}, plafond {max}.");
        }
        reveal.Password = "Xk9!mQ2#vL8&pR4";
        await ctx.PomperAsync();
        ctx.Verifier(reveal.Strength == PasswordStrength.Strong,
            $"SEC-49 : mot de passe varié sans patron : {reveal.Strength}, attendu Strong.");
        reveal.MinimumStrength = PasswordStrength.Good;
        reveal.Clear();
        await ctx.PomperAsync();
        ctx.Verifier(!reveal.IsStrongEnough && reveal.Strength == PasswordStrength.Weak,
            "SEC-49 : après Clear, IsStrongEnough/Strength non retombés.");
        ctx.Journal("SEC-49 : vide jamais assez fort, patrons évidents pénalisés, varié Strong.");
    }
}

// SEC-50 — Réentrance Clear/exception, collage géant, PasswordChar, designer
public sealed class Sec50ReentranceCollage : ScenarioBase
{
    public override string Id => "SEC-50";
    public override string Groupe => "Sécurité";
    public override string Titre => "Réentrance Clear pendant sync, collage géant refusé, PasswordChar coercé";
    public override string Controle => "PasswordRevealCustom, PasswordBoxCustom";
    public override string Description =>
        "Handler TextChanged interne qui appelle Clear() pendant la pose révélée : état " +
        "final tout vide et remasqué (pas de clair reposé par la sync externe). Handler " +
        "qui lève pendant le masquage : champ clair quand même vidé. Collage de 70 000 " +
        "caractères refusé en entier. PasswordChar nul/blanc coercé au rond plein ; " +
        "Password/SecurePassword hors grille designer (Browsable=false).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var sauvegarde = SecReveleAide.SauvegarderPressePapiers();
        try
        {
            var reveal = new PasswordRevealCustom { Width = 300, Password = "Secret50!x" };
            ctx.Zone.Children.Add(reveal);
            await ctx.PomperAsync();
            Controls.TextBox? clair = SecReveleAide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
            Controls.PasswordBox? masque = SecReveleAide.Partie<Controls.PasswordBox>(reveal, "PART_PwdBox");
            ctx.Verifier(clair != null && masque != null, "SEC-50 : parties internes introuvables.");
            if (clair == null || masque == null) return;

            bool clearFait = false;
            TextChangedEventHandler handlerClear = (_, _) =>
            {
                if (clearFait) return;
                clearFait = true;
                reveal.Clear();
            };
            clair.TextChanged += handlerClear;
            try
            {
                reveal.IsPasswordRevealed = true;
                await ctx.PomperAsync();
            }
            finally
            {
                clair.TextChanged -= handlerClear;
            }
            ctx.Verifier(clearFait, "SEC-50 : handler Clear jamais déclenché (préparation).");
            ctx.Verifier(reveal.Password.Length == 0 && clair.Text.Length == 0
                && masque.Password.Length == 0 && !reveal.IsPasswordRevealed,
                $"SEC-50 : Clear réentrant contourné (propriété {reveal.Password.Length}, clair {clair.Text.Length}, masqué {masque.Password.Length}, révélé={reveal.IsPasswordRevealed}).");

            // Handler qui lève pendant le masquage.
            reveal.Password = "Secret50!x";
            reveal.IsPasswordRevealed = true;
            await ctx.PomperAsync();
            bool leve = false;
            TextChangedEventHandler handlerLeve = (_, _) =>
            {
                if (leve) return;
                leve = true;
                throw new InvalidOperationException("SEC-50 handler de test");
            };
            clair.TextChanged += handlerLeve;
            bool exceptionVue = false;
            try
            {
                reveal.IsPasswordRevealed = false;
            }
            catch (InvalidOperationException)
            {
                exceptionVue = true;
            }
            finally
            {
                clair.TextChanged -= handlerLeve;
            }
            await ctx.PomperAsync();
            ctx.Journal($"SEC-50 : exception handler pendant masquage vue={exceptionVue}, clair {clair.Text.Length} car.");
            ctx.Verifier(clair.Text.Length == 0,
                "SEC-50 : clair résiduel après exception pendant le masquage.");

            // Collage géant refusé en entier (champ clair).
            reveal.IsPasswordRevealed = true;
            await ctx.PomperAsync();
            clair.Focus();
            clair.CaretIndex = clair.Text.Length;
            Clipboard.SetText(new string('g', 70000));
            ApplicationCommands.Paste.Execute(null, clair);
            await ctx.PomperAsync();
            ctx.Verifier(clair.Text.Length == 10 && reveal.Password.Length == 10,
                $"SEC-50 : collage géant accepté (clair {clair.Text.Length} car.).");
            reveal.IsPasswordRevealed = false;
            await ctx.PomperAsync();

            // PasswordChar hostile coercé, deux contrôles.
            reveal.PasswordChar = '\0';
            ctx.Verifier(reveal.PasswordChar == '●',
                $"SEC-50 : PasswordChar nul non coercé (U+{(int)reveal.PasswordChar:X4}).");
            reveal.PasswordChar = ' ';
            ctx.Verifier(reveal.PasswordChar == '●', "SEC-50 : PasswordChar blanc non coercé.");
            var box = new PasswordBoxCustom { Width = 300, PasswordChar = '\0' };
            ctx.Zone.Children.Add(box);
            await ctx.PomperAsync();
            ctx.Verifier(box.PasswordChar == '●', "SEC-50 : PasswordChar Box nul non coercé.");

            // Designer : Password/SecurePassword hors grille.
            foreach (Type type in new[] { typeof(PasswordRevealCustom), typeof(PasswordBoxCustom) })
            {
                foreach (string nom in new[] { "Password", "SecurePassword" })
                {
                    var propriete = type.GetProperty(nom);
                    var browsable = propriete?.GetCustomAttributes(typeof(BrowsableAttribute), true)
                        .OfType<BrowsableAttribute>().FirstOrDefault();
                    ctx.Verifier(browsable != null && !browsable.Browsable,
                        $"SEC-50 : {type.Name}.{nom} visible dans la grille designer.");
                }
            }
            ctx.Journal("SEC-50 : réentrance, collage géant, PasswordChar et designer prouvés.");
        }
        finally
        {
            SecReveleAide.RestaurerPressePapiers(sauvegarde);
        }
    }
}
