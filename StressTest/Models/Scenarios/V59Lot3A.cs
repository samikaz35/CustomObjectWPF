using System.Reflection;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 lot 3A — alignement mot de passe (plan point 6).
// SEC-34 : PasswordChanged (code, frappe interne, même valeur,
//          null, SilentUpdate).
// SEC-28 : SecurePassword aller-retour + copie défensive, Clear.
// SEC-29 : tentative de Binding sans effet (pas de PasswordProperty,
//          chargement XAML d'un Binding refusé sans crash harnais).
// SEC-30 : révélation -> masquage sans clair résiduel (texte et
//          annulation du TextBox interne effacés), Clear révélé.
// SEC-31 : pose code + MaxLength (précédent W14 préservé).
// SEC-32 : parties PART_ du template XAML + watermark piloté en
//          code (vide/non vide), PasswordChar relayé.
// Règle du lot : aucune valeur de mot de passe n'est journalisée,
// y compris dans les messages d'échec — longueurs et booléens
// seulement. Les valeurs utilisées sont fictives.
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution. La logique pure SecureString est prouvée en
// console (TestsMotDePasseSecurise).
// =====================================================================

/// <summary>Aides des scénarios Lot 3A (comparaisons sans journaliser les valeurs).</summary>
internal static class Sec3Aide
{
    /// <summary>Égalité SecureString/chaîne par booléen seulement (la valeur ne sort jamais des journaux).</summary>
    public static bool SecureEgal(SecureString securise, string attendu)
    {
        if (securise.Length != attendu.Length) return false;
        IntPtr tampon = System.Runtime.InteropServices.Marshal.SecureStringToBSTR(securise);
        try
        {
            return System.Runtime.InteropServices.Marshal.PtrToStringBSTR(tampon) == attendu;
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.ZeroFreeBSTR(tampon);
        }
    }

    /// <summary>Partie de template par nom PART_ (FindName sur le template appliqué).</summary>
    public static T? Partie<T>(Control controle, string nom) where T : DependencyObject
        => controle.Template?.FindName(nom, controle) as T;
}

// =====================================================================
// SEC-34 — PasswordChanged : chaque changement pertinent, rien d'autre
// =====================================================================
public sealed class Sec34PasswordChanged : ScenarioBase
{
    public override string Id => "SEC-34";
    public override string Groupe => "Sécurité";
    public override string Titre => "PasswordChanged : code, frappe, même valeur, null, SilentUpdate";
    public override string Controle => "PasswordBoxCustom + PasswordRevealCustom";
    public override string Description =>
        "Pose code différente = 1 événement ; même valeur = 0 ; null après non-vide = 1 " +
        "et champ vide ; frappe simulée par le champ interne = 1 par changement ; " +
        "SilentUpdate supprime l'événement mais pas la synchronisation. Aucune valeur " +
        "journalisée : compteurs et longueurs seulement.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var pwd = new PasswordBoxCustom { Width = 260 };
        ctx.Zone.Children.Add(pwd);
        await ctx.PomperAsync();
        int evenements = 0;
        pwd.PasswordChanged += (s, e) => evenements++;

        pwd.Password = "Alpha123!";
        await ctx.PomperAsync();
        Exiger(evenements == 1, $"Pose code : {evenements} événements, attendu 1");
        Exiger(pwd.Password.Length == 9, $"Pose code : {pwd.Password.Length} car., attendu 9");

        pwd.Password = "Alpha123!";
        await ctx.PomperAsync();
        Exiger(evenements == 1, $"Même valeur reposée : {evenements} événements, attendu toujours 1");

        pwd.Password = null!;
        await ctx.PomperAsync();
        Exiger(evenements == 2, $"Pose null : {evenements} événements, attendu 2");
        Exiger(pwd.Password.Length == 0, $"Pose null : {pwd.Password.Length} car., attendu 0 (null = vide)");

        Controls.PasswordBox? interne = Sec3Aide.Partie<Controls.PasswordBox>(pwd, "PART_InnerPwd");
        Exiger(interne != null, "PART_InnerPwd introuvable (template XAML non appliqué ?)");
        if (interne != null)
        {
            interne.Password = "Frappe42";
            await ctx.PomperAsync();
            Exiger(evenements == 3, $"Frappe interne : {evenements} événements, attendu 3");
            Exiger(pwd.Password.Length == 8, $"Frappe interne adoptée : {pwd.Password.Length} car., attendu 8");
        }

        using (SilentUpdate.Begin())
        {
            pwd.Password = "Silencieux7";
        }
        await ctx.PomperAsync();
        Exiger(evenements == 3, $"SilentUpdate : {evenements} événements, attendu toujours 3");
        Exiger(pwd.Password.Length == 11 && interne != null && interne.Password.Length == 11,
            $"SilentUpdate synchronise quand même : propriété {pwd.Password.Length} car., interne {interne?.Password.Length}, attendu 11/11");

        var reveal = new PasswordRevealCustom { Width = 260 };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        int evenementsReveal = 0;
        reveal.PasswordChanged += (s, e) => evenementsReveal++;
        reveal.Password = "Reveal99!";
        await ctx.PomperAsync();
        Controls.TextBox? clair = Sec3Aide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        if (clair != null)
        {
            clair.Text = "Reveal100!";
            await ctx.PomperAsync();
        }
        Exiger(evenementsReveal == 2, $"Reveal code + frappe claire : {evenementsReveal} événements, attendu 2");
        Exiger(reveal.Password.Length == 10, $"Reveal frappe claire adoptée : {reveal.Password.Length} car., attendu 10");
        ctx.Journal($"SEC-34 : Box {evenements} événements, Reveal {evenementsReveal} (valeurs jamais journalisées).");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// SEC-28 — SecurePassword : aller-retour, copie défensive, Clear
// =====================================================================
public sealed class Sec28SecurePasswordClear : ScenarioBase
{
    public override string Id => "SEC-28";
    public override string Groupe => "Sécurité";
    public override string Titre => "SecurePassword : aller-retour, copie défensive, Clear vide tout";
    public override string Controle => "PasswordBoxCustom + PasswordRevealCustom";
    public override string Description =>
        "SecurePassword retourne le mot de passe (égalité booléenne, jamais journalisée) ; " +
        "modifier ou disposer la copie ne touche pas le contrôle ; deux lectures donnent " +
        "deux instances ; Clear vide propriété, SecurePassword et champs internes, avec " +
        "un seul PasswordChanged, et Clear sur vide ne lève rien.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var pwd = new PasswordBoxCustom { Width = 260 };
        ctx.Zone.Children.Add(pwd);
        await ctx.PomperAsync();
        int evenements = 0;
        pwd.PasswordChanged += (s, e) => evenements++;

        pwd.Password = "Defensif8!";
        await ctx.PomperAsync();
        SecureString copie1 = pwd.SecurePassword;
        SecureString copie2 = pwd.SecurePassword;
        Exiger(!ReferenceEquals(copie1, copie2), "Deux lectures SecurePassword doivent donner deux instances distinctes.");
        Exiger(Sec3Aide.SecureEgal(copie1, "Defensif8!"), "Aller-retour SecurePassword : égalité fausse (valeur non journalisée).");
        copie1.AppendChar('X');
        Exiger(pwd.Password.Length == 10, $"Copie modifiée : contrôle à {pwd.Password.Length} car., attendu 10 inchangés");
        copie1.Dispose();
        Exiger(pwd.Password.Length == 10, $"Copie disposée : contrôle à {pwd.Password.Length} car., attendu 10 inchangés");
        copie2.Dispose();

        pwd.Clear();
        await ctx.PomperAsync();
        Controls.PasswordBox? interne = Sec3Aide.Partie<Controls.PasswordBox>(pwd, "PART_InnerPwd");
        using SecureString apresClear = pwd.SecurePassword;
        Exiger(pwd.Password.Length == 0 && apresClear.Length == 0 && interne != null && interne.Password.Length == 0,
            $"Clear : propriété {pwd.Password.Length}, SecurePassword {apresClear.Length}, interne {interne?.Password.Length}, attendu 0/0/0");
        Exiger(evenements == 2, $"Clear : {evenements} événements, attendu 2 (pose + Clear)");
        pwd.Clear();
        await ctx.PomperAsync();
        Exiger(evenements == 2, $"Clear sur vide : {evenements} événements, attendu toujours 2");

        var reveal = new PasswordRevealCustom { Width = 260 };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        reveal.Password = "RevealClear1!";
        await ctx.PomperAsync();
        using SecureString copieReveal = reveal.SecurePassword;
        Exiger(Sec3Aide.SecureEgal(copieReveal, "RevealClear1!"), "Reveal aller-retour SecurePassword : égalité fausse.");
        reveal.Clear();
        await ctx.PomperAsync();
        Exiger(reveal.Password.Length == 0, $"Reveal Clear : {reveal.Password.Length} car., attendu 0");
        ctx.Journal("SEC-28 : copies défensives et Clear vérifiés (longueurs seulement).");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// SEC-29 — Tentative de Binding : sans effet, sans crash
// =====================================================================
public sealed class Sec29BindingSansEffet : ScenarioBase
{
    public override string Id => "SEC-29";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : l'ancienne justification (15 815 ms
    // Debug) mesurait le premier XamlReader.Parse (JIT +
    // BAML), coût ponctuel payé une fois par processus.
    // En run complet Release, un scénario précédent l'a
    // déjà payé : mesuré 149 ms (round 3), 161 ms
    // (round 4). Le seuil ne mesure donc plus que
    // l'anti-gel en run complet ; le coût ponctuel du
    // premier Parse se mesure en run isolé. Seuil 2 000.
    public override long SeuilLentMs => 2000;
    // Timeout relevé (round 2, 2026-12-04) : le GEL round 2 est
    // un artefact F5 — journal : début 20:04:55.928, verdict GEL
    // 20:05:43.294, ligne « Binding Password refusé » journalisée
    // 20:05:44.095 (0,8 s après l'abandon) : la tâche a fini son
    // travail utile dès la reprise du débogueur, qui avait mis
    // l'exécution sur pause à la XamlParseException de première
    // chance (le refus attendu). 120 s absorbe les pauses
    // débogueur d'un run F5 ; le coût réel du parse est
    // chronométré et journalisé ci-dessous, et le SeuilLentMs
    // (20 s) continue de signaler un vrai ralentissement en
    // Ctrl+F5. Aucun coût librairie répété : un seul Parse.
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    public override string Groupe => "Sécurité";
    public override string Titre => "Binding sur Password : aucun effet, aucun crash";
    public override string Controle => "PasswordBoxCustom + PasswordRevealCustom";
    public override string Description =>
        "Password n'est plus une DependencyProperty (réflexion : aucun champ PasswordProperty) : " +
        "un XAML qui tente Password=\"{Binding ...}\" est refusé au chargement comme sur le " +
        "PasswordBox natif, sans crash du harnais et sans effet sur un contrôle existant ; " +
        "un Binding posé sur une vraie DP (Watermark) continue de fonctionner.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        Exiger(typeof(PasswordBoxCustom).GetField("PasswordProperty", BindingFlags.Public | BindingFlags.Static) == null,
            "PasswordBoxCustom.PasswordProperty existe encore : la DP bindable devait disparaître.");
        Exiger(typeof(PasswordRevealCustom).GetField("PasswordProperty", BindingFlags.Public | BindingFlags.Static) == null,
            "PasswordRevealCustom.PasswordProperty existe encore : la DP bindable devait disparaître.");
        PropertyInfo? prop = typeof(PasswordBoxCustom).GetProperty("Password");
        Exiger(prop != null && prop.CanRead && prop.CanWrite, "Password CLR lisible/écrivable introuvable.");

        var pwd = new PasswordBoxCustom { Width = 260 };
        ctx.Zone.Children.Add(pwd);
        await ctx.PomperAsync();
        pwd.Password = "Intact123";
        await ctx.PomperAsync();

        // Tentative XAML : le chargeur refuse un Binding sur une
        // propriété CLR (comportement WPF natif). On exige un
        // refus propre, pas un effet silencieux.
        bool refuse = false;
        var chronoParse = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            object? charge = XamlReader.Parse(
                "<custom:PasswordBoxCustom xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
                "xmlns:custom=\"clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF\" " +
                "Password=\"{Binding MotDePasse}\"/>");
            refuse = charge is PasswordBoxCustom chargePwd && chargePwd.Password.Length == 0;
        }
        catch (Exception ex) when (ex is XamlParseException || ex is InvalidOperationException)
        {
            refuse = true;
        }
        chronoParse.Stop();
        ctx.Journal($"SEC-29 : XamlReader.Parse (refus Password) en {chronoParse.ElapsedMilliseconds} ms " +
            "(pauses débogueur F5 incluses si F5 ; coût ponctuel JIT/BAML).");
        Exiger(refuse, "XAML Password=\"{Binding ...}\" : ni refus propre ni absence d'effet constatés.");
        Exiger(pwd.Password.Length == 9, $"Contrôle existant après tentative : {pwd.Password.Length} car., attendu 9 intacts");

        // Une vraie DP reste bindable (le refus vise Password seul).
        var binding = new Binding { Source = "aide" };
        BindingOperations.SetBinding(pwd, PasswordBoxCustom.WatermarkProperty, binding);
        await ctx.PomperAsync();
        Exiger(pwd.Watermark == "aide", $"Binding Watermark (vraie DP) : relu {pwd.Watermark?.Length} car., attendu l'aide liée");
        BindingOperations.ClearBinding(pwd, PasswordBoxCustom.WatermarkProperty);
        ctx.Journal("SEC-29 : Binding Password refusé sans effet ; Binding Watermark fonctionnel.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// SEC-30 — Révélation -> masquage : aucun clair résiduel
// =====================================================================
public sealed class Sec30RevelationMasquage : ScenarioBase
{
    public override string Id => "SEC-30";
    public override string Groupe => "Sécurité";
    public override string Titre => "Révélation puis masquage : TextBox interne vidé, annulation purgée";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "Révélé : le TextBox interne porte le clair (longueur et égalité booléenne). " +
        "Remasqué : son texte est vide et CanUndo est faux (historique purgé), le mot " +
        "de passe est intact. Clear pendant la révélation vide les deux champs. " +
        "RevealOnHover suit le même chemin (masquage = purge).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var reveal = new PasswordRevealCustom { Width = 280 };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        Controls.TextBox? clair = Sec3Aide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
        Controls.PasswordBox? masque = Sec3Aide.Partie<Controls.PasswordBox>(reveal, "PART_PwdBox");
        Exiger(clair != null && masque != null, "PART_TxtBox ou PART_PwdBox introuvable.");
        if (clair == null || masque == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        reveal.Password = "Visible123!";
        await ctx.PomperAsync();
        Exiger(clair.Text.Length == 0, $"Masqué dès la pose : champ clair {clair.Text.Length} car., attendu 0 (aucun clair retenu)");

        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        Exiger(clair.Text.Length == 11 && clair.Text == "Visible123!",
            $"Révélé : champ clair {clair.Text.Length} car., égalité={clair.Text == "Visible123!"} (valeur non journalisée)");
        clair.Focus();
        clair.SelectAll();
        clair.SelectedText = "Visible124!";
        await ctx.PomperAsync();
        Exiger(!clair.CanUndo, "Après frappe révélée : CanUndo vrai, attendu faux (annulation coupée en permanence, lot A SEC-44)");

        reveal.IsPasswordRevealed = false;
        await ctx.PomperAsync();
        Exiger(clair.Text.Length == 0, $"Remasqué : champ clair {clair.Text.Length} car., attendu 0");
        Exiger(!clair.CanUndo, "Remasqué : CanUndo vrai, attendu faux (historique d'annulation purgé)");
        Exiger(reveal.Password.Length == 11 && masque.Password.Length == 11,
            $"Remasqué : propriété {reveal.Password.Length} car., interne {masque.Password.Length}, attendu 11/11 intacts");

        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        reveal.Clear();
        await ctx.PomperAsync();
        Exiger(clair.Text.Length == 0 && masque.Password.Length == 0 && reveal.Password.Length == 0,
            $"Clear révélé : clair {clair.Text.Length}, masqué {masque.Password.Length}, propriété {reveal.Password.Length}, attendu 0/0/0");
        Exiger(!clair.CanUndo, "Clear révélé : CanUndo vrai, attendu faux");
        ctx.Journal("SEC-30 : masquage et Clear purgent le clair interne (longueurs seulement).");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// SEC-31 — Pose code + MaxLength (W14 préservé)
// =====================================================================
public sealed class Sec31PoseCodeMaxLength : ScenarioBase
{
    public override string Id => "SEC-31";
    public override string Groupe => "Sécurité";
    public override string Titre => "Pose code plus longue que MaxLength : conservée, resynchronisée";
    public override string Controle => "PasswordBoxCustom + PasswordRevealCustom";
    public override string Description =>
        "Précédent WPF (W14) préservé par le nouveau contrat : poser en code plus long " +
        "que MaxLength conserve la valeur entière dans la propriété et le champ interne ; " +
        "baisser MaxLength resynchronise l'affichage (PasswordBoxCustom) ; MaxLength " +
        "négatif est coercé à 0 ; SecurePassword suit la même longueur.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var pwd = new PasswordBoxCustom { Width = 260, MaxLength = 4 };
        ctx.Zone.Children.Add(pwd);
        await ctx.PomperAsync();
        Controls.PasswordBox? interne = Sec3Aide.Partie<Controls.PasswordBox>(pwd, "PART_InnerPwd");
        pwd.Password = "mot-de-passe-20-car!";
        await ctx.PomperAsync();
        using SecureString copie = pwd.SecurePassword;
        Exiger(pwd.Password.Length == 20 && interne != null && interne.Password.Length == 20 && copie.Length == 20,
            $"Pose code 20/MaxLength 4 : propriété {pwd.Password.Length}, interne {interne?.Password.Length}, SecurePassword {copie.Length}, attendu 20/20/20");
        Exiger(interne != null && interne.MaxLength == 4,
            $"MaxLength interne relu {interne?.MaxLength}, attendu 4 (limite remise après la pose)");
        pwd.MaxLength = 8;
        await ctx.PomperAsync();
        Exiger(pwd.Password.Length == 20 && interne != null && interne.Password.Length == 20,
            $"MaxLength relevé à 8 : propriété {pwd.Password.Length}, interne {interne?.Password.Length}, attendu 20/20 resynchronisés");
        pwd.MaxLength = -3;
        Exiger(pwd.MaxLength == 0, $"MaxLength=-3 : relu {pwd.MaxLength}, attendu 0 coercé");

        var reveal = new PasswordRevealCustom { Width = 260, MaxLength = 4 };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        reveal.Password = "12345678";
        await ctx.PomperAsync();
        Controls.PasswordBox? interneReveal = Sec3Aide.Partie<Controls.PasswordBox>(reveal, "PART_PwdBox");
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        Controls.TextBox? clair = Sec3Aide.Partie<Controls.TextBox>(reveal, "PART_TxtBox");
        Exiger(reveal.Password.Length == 8 && interneReveal != null && interneReveal.Password.Length == 0 && clair != null && clair.Text.Length == 8,
            $"Reveal pose code 8/MaxLength 4 révélé : propriété {reveal.Password.Length}, masqué {interneReveal?.Password.Length}, clair {clair?.Text.Length}, attendu 8/0/8 (un seul champ porteur, lot A SEC-48)");
        // Pose AVANT l'application du template (tampon
        // SecureString pré-template) : la valeur posée en
        // initialiseur, plus longue que MaxLength, doit être
        // appliquée à l'attache sans troncature (W14).
        var preTemplate = new PasswordBoxCustom { Width = 260, MaxLength = 4, Password = "PreTemplate8" };
        ctx.Zone.Children.Add(preTemplate);
        await ctx.PomperAsync();
        Controls.PasswordBox? internePre = Sec3Aide.Partie<Controls.PasswordBox>(preTemplate, "PART_InnerPwd");
        Exiger(preTemplate.Password.Length == 12 && internePre != null && internePre.Password.Length == 12,
            $"Pose pré-template 12/MaxLength 4 : propriété {preTemplate.Password.Length}, interne {internePre?.Password.Length}, attendu 12/12 appliqués à l'attache");
        ctx.Journal("SEC-31 : W14 préservé sur les deux contrôles, pose pré-template comprise (longueurs seulement).");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// SEC-32 — Template XAML : parties PART_ et watermark en code
// =====================================================================
public sealed class Sec32TemplateWatermark : ScenarioBase
{
    public override string Id => "SEC-32";
    public override string Groupe => "Sécurité";
    public override string Titre => "Template XAML : parties PART_ présentes, watermark suit le vide";
    public override string Controle => "PasswordBoxCustom + PasswordRevealCustom";
    public override string Description =>
        "Les parties PART_ du nouveau template XAML existent ; le watermark (piloté en " +
        "code depuis la longueur du SecureString, l'ancien trigger lisait la DP " +
        "disparue) est visible champ vide et masqué dès le premier caractère, dans les " +
        "deux contrôles et les deux modes ; PasswordChar est relayé au champ interne.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var pwd = new PasswordBoxCustom { Width = 260, Watermark = "Mot de passe" };
        ctx.Zone.Children.Add(pwd);
        await ctx.PomperAsync();
        Controls.TextBlock? aide = Sec3Aide.Partie<Controls.TextBlock>(pwd, "PART_Watermark");
        Controls.PasswordBox? interne = Sec3Aide.Partie<Controls.PasswordBox>(pwd, "PART_InnerPwd");
        Exiger(aide != null && interne != null
            && Sec3Aide.Partie<Border>(pwd, "PART_GlowBorder") != null
            && Sec3Aide.Partie<Grid>(pwd, "PART_FieldGrid") != null,
            "PasswordBox : une partie PART_ est introuvable.");
        Exiger(aide != null && aide.Visibility == Visibility.Visible,
            $"Watermark champ vide : {aide?.Visibility}, attendu Visible");
        pwd.Password = "x";
        await ctx.PomperAsync();
        Exiger(aide != null && aide.Visibility == Visibility.Collapsed,
            $"Watermark après 1 caractère : {aide?.Visibility}, attendu Collapsed");
        pwd.Clear();
        await ctx.PomperAsync();
        Exiger(aide != null && aide.Visibility == Visibility.Visible,
            $"Watermark après Clear : {aide?.Visibility}, attendu Visible");
        pwd.PasswordChar = '*';
        await ctx.PomperAsync();
        Exiger(interne != null && interne.PasswordChar == '*',
            $"PasswordChar relayé : interne U+{(interne == null ? 0 : (int)interne.PasswordChar):X4}, attendu U+002A");

        var reveal = new PasswordRevealCustom { Width = 260, Watermark = "Mot de passe" };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        Controls.TextBlock? aideReveal = Sec3Aide.Partie<Controls.TextBlock>(reveal, "PART_Watermark");
        Exiger(aideReveal != null
            && Sec3Aide.Partie<Controls.PasswordBox>(reveal, "PART_PwdBox") != null
            && Sec3Aide.Partie<Controls.TextBox>(reveal, "PART_TxtBox") != null
            && Sec3Aide.Partie<Controls.Primitives.ToggleButton>(reveal, "PART_RevealButton") != null
            && Sec3Aide.Partie<Image>(reveal, "PART_EyeImage") != null
            && Sec3Aide.Partie<Grid>(reveal, "PART_StrengthBar") != null
            && Sec3Aide.Partie<Border>(reveal, "PART_Segment3") != null,
            "Reveal : une partie PART_ est introuvable.");
        Exiger(aideReveal != null && aideReveal.Visibility == Visibility.Visible,
            $"Reveal watermark vide : {aideReveal?.Visibility}, attendu Visible");
        reveal.Password = "y";
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        Exiger(aideReveal != null && aideReveal.Visibility == Visibility.Collapsed,
            $"Reveal watermark révélé non vide : {aideReveal?.Visibility}, attendu Collapsed");
        reveal.Clear();
        await ctx.PomperAsync();
        Exiger(aideReveal != null && aideReveal.Visibility == Visibility.Visible,
            $"Reveal watermark après Clear révélé : {aideReveal?.Visibility}, attendu Visible");
        ctx.Journal("SEC-32 : parties PART_ et watermark en code vérifiés.");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
