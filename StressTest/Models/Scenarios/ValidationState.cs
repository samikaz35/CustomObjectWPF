using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Famille VALSTATE — ValidationState partagée (v61, fiche 02 +
// contrat Samuel 2026-12-11)
// =====================================================================
//
// Contrat prouvé ici : ValidationState nullable (null = éteint,
// aucun espace ; état non null = espace du message alloué
// immédiatement, hauteur constante entre Normal/Error/Success,
// aucun saut mesuré au pixel) ; position Below/Above ; pinceaux
// exposés sans câblage automatique au thème (défauts classiques
// gelés) ; rangée réservée de ValidationMessageLines lignes
// (borné [1,5], troncature « … », jamais de croissance) ; état
// effectif = verdict de l'app + règle interne TextBox
// (InputMask — Error interne gagne sur Success de l'app,
// Succès jamais produit par une règle interne seule) ; sur
// les Password, IsValid / CustomRegex sont découplés de
// ValidationState (verdict seul, aucun message, rapport
// v0.1.87) ;
// UIA par le HelpText du champ (aide de l'app prioritaire,
// événement sur changement effectif seulement, TextBlock du
// message Raw-only, ItemStatus reste au badge) ; glyphe ⚠/✓
// dessiné hors texte (Text lu = exactement le message borné,
// journal 292) ; Normal = aucun message par défaut
// (réserve Hidden, rapport v0.1.87), opt-in
// ShowNormalValidationMessage = message visible sans
// glyphe, HelpText réservé Error/Success ; aucun vol de
// focus.
//
// VALSTATE-02/03/14 manipulent des entrées hostiles : ensemble
// hostile du runner (filet Dispatcher 0 exigé). Plafonds Lent
// absolus avec marge sur le coût dominant nommé ; resserrage
// seulement après mesure au journal (leçon TXT-05/TXT-07).

/// <summary>Accès uniforme aux 11 contrôles couverts par ValidationState.
/// Mesures de hauteur : VerticalAlignment=Top partout où un contrôle
/// est ajouté directement à la Zone (une Grid) — sans cela le
/// contrôle est étiré à la hauteur de la cellule (339 px au journal
/// 291) et ActualHeight ne bouge jamais, réserve ou non : la
/// réserve existait, la mesure était contrainte par le parent
/// (VALSTATE-01/06/11). Le formulaire en StackPanel mesurait déjà
/// la hauteur naturelle et passait.</summary>
internal static class ValStateAide
{
    internal static readonly (string Nom, Func<Control> Fabrique)[] Controles =
    {
        ("TextBoxCustom", () => new TextBoxCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("PasswordBoxCustom", () => new PasswordBoxCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("PasswordRevealCustom", () => new PasswordRevealCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("NumericUpDownCustom", () => new NumericUpDownCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("ComboBoxCustom", () => new ComboBoxCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("DatePickerCustom", () => new DatePickerCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("TimePickerCustom", () => new TimePickerCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("AutoCompleteBoxCustom", () => new AutoCompleteBoxCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("SearchBoxCustom", () => new SearchBoxCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("FilePickerCustom", () => new FilePickerCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
        ("TagBoxCustom", () => new TagBoxCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top }),
    };

    internal static void Poser(Control c, ValidationState? etat, string? message)
    {
        switch (c)
        {
            case TextBoxCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case PasswordBoxCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case PasswordRevealCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case NumericUpDownCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case ComboBoxCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case DatePickerCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case TimePickerCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case AutoCompleteBoxCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case SearchBoxCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case FilePickerCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            case TagBoxCustom x: x.ValidationState = etat; x.ValidationMessage = message; break;
            default: throw new InvalidOperationException("Contrôle non couvert : " + c.GetType().Name);
        }
    }

    internal static ValidationState? Effectif(Control c) => c switch
    {
        TextBoxCustom x => x.EffectiveValidationState,
        PasswordBoxCustom x => x.EffectiveValidationState,
        PasswordRevealCustom x => x.EffectiveValidationState,
        NumericUpDownCustom x => x.EffectiveValidationState,
        ComboBoxCustom x => x.EffectiveValidationState,
        DatePickerCustom x => x.EffectiveValidationState,
        TimePickerCustom x => x.EffectiveValidationState,
        AutoCompleteBoxCustom x => x.EffectiveValidationState,
        SearchBoxCustom x => x.EffectiveValidationState,
        FilePickerCustom x => x.EffectiveValidationState,
        TagBoxCustom x => x.EffectiveValidationState,
        _ => throw new InvalidOperationException("Contrôle non couvert : " + c.GetType().Name)
    };

    internal static TextBlock? Bloc(Control c)
        => ValAide.Partie<TextBlock>(c, c is TextBoxCustom ? "PART_ErrorText" : "PART_ValidationText");

    internal static Border? Bordure(Control c) => ValAide.Partie<Border>(c, "PART_GlowBorder");

    internal static string HelpText(Control c)
    {
        AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(c);
        return peer?.GetHelpText() ?? string.Empty;
    }

    internal static async Task<double> HauteurAsync(ContexteScenario ctx, FrameworkElement e)
    {
        await ctx.PomperAsync();
        e.UpdateLayout();
        return e.ActualHeight;
    }

    internal static async Task<(double Hauteur, double Y)> MesurerAsync(ContexteScenario ctx, FrameworkElement e)
    {
        await ctx.PomperAsync();
        e.UpdateLayout();
        Point p = e.TranslatePoint(new Point(0, 0), ctx.Zone);
        return (e.ActualHeight, p.Y);
    }

    internal static void ExigerEgalPixel(double attendu, double obtenu, string quoi)
    {
        if (Math.Abs(attendu - obtenu) > 0.01)
            throw new AnomalieException($"{quoi} : attendu {attendu:F2} px, obtenu {obtenu:F2} px (saut de layout)");
    }
}

// =====================================================================
// VALSTATE-01 — Aucun saut, mesuré au pixel
// =====================================================================

public sealed class ValStateAucunSaut : ScenarioBase
{
    public override string Id => "VALSTATE-01";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : aucun saut de layout, mesuré au pixel (3 champs empilés + 11 contrôles)";
    public override string Controle => "TextBoxCustom + 10 champs";
    public override string Description =>
        "Contrainte dure Samuel : passer Normal → Error → Success → Normal ne change ni la hauteur du champ ni la position des voisins, au pixel. " +
        "Mesuré sur un formulaire de 3 TextBoxCustom empilés (positions Y et hauteurs relevées à chaque état), puis sur chacun des 11 contrôles couverts. " +
        "null → Normal alloue l'espace une fois (hauteur strictement plus grande), ensuite constante. " +
        "Logique Expander à Height fixe (Samuel 2026-12-18) : Height = taille du champ, jamais écrasée, " +
        "l'espace s'alloue en dessous (total = Height + réserve) ; même logique ShowPasswordStrength true = +12 px.";

    // Plafond : 11 contrôles × 5 états mesurés + formulaire ;
    // coût dominant = layout WPF complet à chaque mesure.
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        ctx.Etape("formulaire 3 champs");
        var panneau = new StackPanel { Width = 340 };
        var champs = new List<TextBoxCustom>();
        for (int i = 0; i < 3; i++)
        {
            var champ = new TextBoxCustom { Width = 320, ValidationState = ValidationState.Normal, ValidationMessage = "Message du champ " + i };
            champs.Add(champ);
            panneau.Children.Add(champ);
        }
        var temoin = new TextBlock { Text = "Témoin sous le formulaire" };
        panneau.Children.Add(temoin);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();

        var mesures = new List<(double Hauteur, double Y)>();
        foreach (var champ in champs) mesures.Add(await ValStateAide.MesurerAsync(ctx, champ));
        var mesureTemoin = await ValStateAide.MesurerAsync(ctx, temoin);
        ctx.Journal($"VALSTATE-01 Normal : hauteurs {string.Join("/", mesures.Select(m => m.Hauteur.ToString("F1")))}, témoin Y={mesureTemoin.Y:F1}");

        foreach (ValidationState etat in new[] { ValidationState.Error, ValidationState.Success, ValidationState.Normal })
        {
            champs[1].ValidationState = etat;
            await ctx.PomperAsync();
            panneau.UpdateLayout();
            for (int i = 0; i < 3; i++)
            {
                var m = await ValStateAide.MesurerAsync(ctx, champs[i]);
                ValStateAide.ExigerEgalPixel(mesures[i].Hauteur, m.Hauteur, $"champ {i} hauteur en {etat}");
                ValStateAide.ExigerEgalPixel(mesures[i].Y, m.Y, $"champ {i} position Y en {etat}");
            }
            var mt = await ValStateAide.MesurerAsync(ctx, temoin);
            ValStateAide.ExigerEgalPixel(mesureTemoin.Y, mt.Y, $"témoin position Y en {etat}");
            ctx.Journal($"VALSTATE-01 {etat} : aucun saut (hauteurs et Y identiques)");
        }
        ctx.Zone.Children.Remove(panneau);

        ctx.Etape("11 contrôles");
        foreach ((string nom, Func<Control> fabrique) in ValStateAide.Controles)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            Control controle = fabrique();
            ctx.Zone.Children.Add(controle);
            double hNull = await ValStateAide.HauteurAsync(ctx, controle);
            ValStateAide.Poser(controle, ValidationState.Normal, "Message de validation");
            double hNormal = await ValStateAide.HauteurAsync(ctx, controle);
            ctx.Verifier(hNormal > hNull, $"{nom} : Normal doit allouer l'espace immédiatement (null={hNull:F1}, Normal={hNormal:F1})");
            ValStateAide.Poser(controle, ValidationState.Error, "Message de validation");
            double hErreur = await ValStateAide.HauteurAsync(ctx, controle);
            ValStateAide.Poser(controle, ValidationState.Success, "Message de validation");
            double hSucces = await ValStateAide.HauteurAsync(ctx, controle);
            ValStateAide.Poser(controle, ValidationState.Normal, null);
            double hRetour = await ValStateAide.HauteurAsync(ctx, controle);
            ValStateAide.ExigerEgalPixel(hNormal, hErreur, nom + " hauteur Error");
            ValStateAide.ExigerEgalPixel(hNormal, hSucces, nom + " hauteur Success");
            ValStateAide.ExigerEgalPixel(hNormal, hRetour, nom + " hauteur retour Normal");
            ctx.Journal($"VALSTATE-01 {nom} : null={hNull:F1} → réserve {hNormal:F1} constante");
            ctx.Zone.Children.Remove(controle);
        }

        // Logique Expander à Height fixe (Samuel
        // 2026-12-18) : Height posé = taille du CHAMP.
        // null : total = Height, champ = Height. Normal
        // sans message : espace alloué en dessous, total
        // plus grand, champ identique au pixel. Error avec
        // message : même total, champ identique (aucun
        // saut). Retour null : espace retiré. Avant ce
        // contrat, Height fixe écrasait la rangée du champ
        // (total figé, champ réduit de la réserve).
        ctx.Etape("Expander Height fixe, 11 contrôles");
        foreach ((string nom, Func<Control> fabrique) in ValStateAide.Controles)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            Control controle = fabrique();
            controle.Height = 42;
            ctx.Zone.Children.Add(controle);
            double totalNull = await ValStateAide.HauteurAsync(ctx, controle);
            Border? bordure = ValStateAide.Bordure(controle);
            ctx.Verifier(bordure != null, nom + " Expander : PART_GlowBorder introuvable");
            double champNull = bordure!.ActualHeight;
            ValStateAide.ExigerEgalPixel(42, totalNull, nom + " Expander null total");
            ValStateAide.ExigerEgalPixel(42, champNull, nom + " Expander null champ");
            ValStateAide.Poser(controle, ValidationState.Normal, null);
            double totalNormal = await ValStateAide.HauteurAsync(ctx, controle);
            ctx.Verifier(totalNormal > 42, $"{nom} Expander Normal : espace non alloué (total {totalNormal:F1})");
            ValStateAide.ExigerEgalPixel(42, bordure.ActualHeight, nom + " Expander Normal champ inchangé");
            ValStateAide.Poser(controle, ValidationState.Error, "Message de validation");
            double totalErreur = await ValStateAide.HauteurAsync(ctx, controle);
            ValStateAide.ExigerEgalPixel(totalNormal, totalErreur, nom + " Expander Error total constant");
            ValStateAide.ExigerEgalPixel(42, bordure.ActualHeight, nom + " Expander Error champ inchangé");
            ValStateAide.Poser(controle, null, null);
            double totalRetour = await ValStateAide.HauteurAsync(ctx, controle);
            ValStateAide.ExigerEgalPixel(42, totalRetour, nom + " Expander retour null total");
            ValStateAide.ExigerEgalPixel(42, bordure.ActualHeight, nom + " Expander retour null champ");
            ctx.Journal($"VALSTATE-01 {nom} Expander : champ 42 constant, total null 42 → armé {totalNormal:F1} → null 42");
            ctx.Zone.Children.Remove(controle);
        }

        // ShowPasswordStrength, même logique Expander
        // (Samuel 2026-12-18) : false = fermé, aucun
        // espace ; true = ouvert, +12 px en dessous,
        // champ identique ; cumulé avec ValidationState.
        ctx.Etape("Expander ShowPasswordStrength");
        var reveal = new PasswordRevealCustom { Width = 300, Height = 42, VerticalAlignment = VerticalAlignment.Top };
        ctx.Zone.Children.Add(reveal);
        double totalFerme = await ValStateAide.HauteurAsync(ctx, reveal);
        Border? bordureReveal = ValStateAide.Bordure(reveal);
        ValStateAide.ExigerEgalPixel(42, totalFerme, "Force false total");
        reveal.ShowPasswordStrength = true;
        double totalForce = await ValStateAide.HauteurAsync(ctx, reveal);
        ValStateAide.ExigerEgalPixel(54, totalForce, "Force true total = champ 42 + 12");
        ValStateAide.ExigerEgalPixel(42, bordureReveal!.ActualHeight, "Force true champ inchangé");
        reveal.ValidationState = ValidationState.Normal;
        double totalForceValidation = await ValStateAide.HauteurAsync(ctx, reveal);
        ctx.Verifier(totalForceValidation > 54, $"Force + validation : espace validation non alloué (total {totalForceValidation:F1})");
        ValStateAide.ExigerEgalPixel(42, bordureReveal.ActualHeight, "Force + validation champ inchangé");
        reveal.ShowPasswordStrength = false;
        reveal.ValidationState = null;
        double totalReferme = await ValStateAide.HauteurAsync(ctx, reveal);
        ValStateAide.ExigerEgalPixel(42, totalReferme, "Force false + null total refermé");
        ctx.Journal($"VALSTATE-01 Force Expander : champ 42 constant, total 42 → 54 → {totalForceValidation:F1} → 42");
        ctx.Zone.Children.Remove(reveal);

        // TagBox avec pastilles (rapport v0.1.84 : hauteur qui
        // gagne, ValidationMessageForeground Ko, champ pas
        // éditable) : sans Height imposé, la réserve est la
        // seule hauteur ajoutée, constante entre états ; le
        // pinceau du message posé gagne sur le pinceau d'état ;
        // le champ de saisie reste éditable et focalisable.
        ctx.Etape("TagBox pastilles + foreground message");
        var tagBox = new TagBoxCustom { Width = 420, VerticalAlignment = VerticalAlignment.Top };
        foreach (string tag in new[] { "C#", "WPF", "XAML", "Data" }) tagBox.TryAddTag(tag);
        ctx.Zone.Children.Add(tagBox);
        double hTagNull = await ValStateAide.HauteurAsync(ctx, tagBox);
        tagBox.ValidationState = ValidationState.Error;
        tagBox.ValidationMessage = "Erreur orange, texte violet.";
        tagBox.ValidationErrorBrush = Brushes.DarkOrange;
        tagBox.ValidationMessageForeground = Brushes.Purple;
        tagBox.ValidationMessageLines = 2;
        double hTagErreur = await ValStateAide.HauteurAsync(ctx, tagBox);
        TextBlock? blocTag = ValStateAide.Bloc(tagBox);
        ctx.Verifier(blocTag != null && blocTag.Text == "Erreur orange, texte violet.",
            $"TagBox validation : message <{blocTag?.Text}>");
        ctx.Verifier((blocTag?.Foreground as SolidColorBrush)?.Color == Colors.Purple,
            $"TagBox ValidationMessageForeground : {(blocTag?.Foreground as SolidColorBrush)?.Color}, attendu Purple (pas DarkOrange)");
        tagBox.ValidationState = ValidationState.Success;
        double hTagSucces = await ValStateAide.HauteurAsync(ctx, tagBox);
        ValStateAide.ExigerEgalPixel(hTagErreur, hTagSucces, "TagBox hauteur Error→Success");
        ctx.Verifier(hTagErreur > hTagNull && hTagErreur - hTagNull < 60,
            $"TagBox réserve : null={hTagNull:F1}, erreur={hTagErreur:F1} (réserve seule, pas de hauteur imposée)");
        TextBox? saisieTag = ValAide.Partie<TextBox>(tagBox, "PART_InputBox");
        ctx.Verifier(saisieTag != null && saisieTag.IsEnabled && !saisieTag.IsReadOnly,
            "TagBox : champ de saisie désactivé ou en lecture seule");
        saisieTag?.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(saisieTag?.IsKeyboardFocused == true,
            "TagBox : champ de saisie non focalisable (pas éditable)");
        ctx.Zone.Children.Remove(tagBox);
    }
}

// =====================================================================
// VALSTATE-02 — Message hostile long
// =====================================================================

public sealed class ValStateMessageHostile : ScenarioBase
{
    public override string Id => "VALSTATE-02";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : message hostile de 100 000 caractères borné à l'affichage";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "ValidationMessage de 100 000 caractères + retours à la ligne + caractères de contrôle : affichage borné exactement " +
        "1 000 + « … » = 1 001 caractères lus (glyphe dessiné hors texte, hors compte), HelpText borné exactement 4 001, " +
        "hauteur réservée inchangée, propriété de l'app intacte, aucun gel.";

    // Plafond : pose + layout d'un message borné ; coût
    // dominant = layout du TextBlock tronqué.
    public override long SeuilLentMs => 5000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 320, VerticalAlignment = VerticalAlignment.Top, ValidationState = ValidationState.Error, ValidationMessage = "Court" };
        ctx.Zone.Children.Add(champ);
        double hCourt = await ValStateAide.HauteurAsync(ctx, champ);

        string hostile = string.Concat(Enumerable.Repeat("mot\n\u0001\u0007 abc", 10000)); // 10 car. x 10 000 = 100 000 caractères (journal 291 : 7 x 12 500 = 87 500)
        ctx.Verifier(hostile.Length == 100000, "préparation : message hostile de 100 000 caractères");
        long duree = ctx.Chronometrer("Pose message hostile", () => champ.ValidationMessage = hostile);
        double hHostile = await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(hCourt, hHostile, "hauteur avec message hostile");
        ctx.Verifier(duree < 2000, $"pose du message hostile : {duree} ms, attendu < 2000 ms");

        TextBlock? bloc = ValStateAide.Bloc(champ);
        ctx.Verifier(bloc != null, "PART_ErrorText introuvable");
        // Plafond exact (journal 292) : 1 000 caractères du
        // message + « … » = 1 001 lus ; le glyphe ⚠ est
        // dessiné hors texte et ne compte pas (l'ancien
        // conteneur inline ajoutait un placeholder : 1 002).
        ctx.Verifier(bloc!.Text.Length == 1001, $"texte affiché : {bloc.Text.Length} caractères, plafond exact 1 000 + « … » = 1 001 attendu");
        ctx.Verifier(bloc.Text.EndsWith("…", StringComparison.Ordinal), "texte affiché tronqué sans « … »");
        ctx.Verifier(champ.ValidationMessage == hostile, "la propriété ValidationMessage de l'app a été modifiée par la librairie");
        string aide = ValStateAide.HelpText(champ);
        ctx.Verifier(aide.Length == 4001, $"HelpText : {aide.Length} caractères, plafond exact 4 000 + « … » = 4 001 attendu");
        ctx.Journal($"VALSTATE-02 : affiché {bloc.Text.Length} car., HelpText {aide.Length} car., hauteur {hHostile:F1} inchangée");
    }
}

// =====================================================================
// VALSTATE-03 — Boucle d'états + événements UIA sans doublon
// =====================================================================

// Discriminant de position (lot 264, journal-seul) :
// la même phase HelpText ci-dessous est rejouée tôt,
// avant tout scénario, par PiegePortesUia
// .PhaseHelpTextTotAsync (PIEGE-POSITION-UIA, non
// jugée, lectures pré-enregistrées là-bas).
// Attente bornée HelpText ajoutée au lot 266 : le
// retard tard est maintenant prouvé au journal local
// 2026-12-13 20 h 27 (partiel À regarder) — tôt reçu
// à 0 ms (10 auditeurs), jugé perdu dans la fenêtre
// fixe à 281 auditeurs, puis bras D du piège contexte
// delta=2 : l'événement jugé et la levée directe
// arrivent ensemble à 3 922 ms après la levée D
// (~4,2 s après la mutation jugée, fenêtre jugée
// ~281 ms), témoin natif reçu à 515 ms, abonnement
// âgé reçu en fenêtre (0/297 ms). L'événement n'est
// pas perdu, il est livré en retard par la file du
// cœur : même patron que UIA-13/14/19 (lot 263),
// fenêtre fixe inchangée, puis attente du compteur
// bornée 15 000 ms depuis la mutation, budget
// d'extension partagé par le scénario, latence
// journalisée (ATTENTE-UIA), temps d'extension exclu
// de la jugée, stabilisation exacte 250 ms (compte
// == 1, doublon toujours attrapé), assertions et
// valeurs attendues inchangées : expiration = même
// anomalie qu'avant, seulement plus tardive. Le
// piège contexte ne tourne ses bras que si le compte
// reste déficient après l'attente (discriminant
// conservé). Aucun discriminant supplémentaire
// requis avant ce patch : la condition posée au
// lot 264 (« retard tard non prouvé ») est levée par
// le delta=2 du bras D.
public sealed class ValStateBoucleEtats : ScenarioBase
{
    public override string Id => "VALSTATE-03";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : 1 000 bascules, aucun saut, événements UIA seulement sur changement";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "1 000 bascules Error/Normal/Success avec messages alternés : hauteur constante échantillonnée, événement HelpText levé " +
        "seulement quand le HelpText effectif change (reposer le même verdict ne notifie pas), filet Dispatcher 0.";

    // Plafond : 1 000 poses DP + layouts échantillonnés ;
    // coût dominant = machinerie DP + layout par bascule.
    public override long SeuilLentMs => 10000;

    // Timeout : pire cas mural = abonnement client
    // (~4 s de quantum cœur local mesuré) + fenêtre
    // jugée + attente bornée 15 s depuis la mutation
    // + piège contexte si expiration (bras D/N/S
    // ~13 s bornés) + boucle 1 000 bascules + attente
    // boucle (budget partagé, déjà consommé si la
    // première a expiré) + retrait (~4 s) ≈ 40 s : le
    // Timeout défaut de 30 s transformerait une vraie
    // perte HelpText en Gel au lieu d'Anomalie (même
    // raison que UIA-14, lot 263). 60 s = pire cas +
    // marge nommée ; aucun seuil Lent touché.
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Budget d'attente bornée sur compteur partagé
        // par les phases événements HelpText (lot 266,
        // même patron que UIA-13/14/19 lot 263).
        var budgetAttenteValState03 = new PiegePortesUia.BudgetAttenteUia();
        var champ = new TextBoxCustom { Width = 320, VerticalAlignment = VerticalAlignment.Top, ValidationState = ValidationState.Normal, ValidationMessage = "A" };
        ctx.Zone.Children.Add(champ);
        double hRef = await ValStateAide.HauteurAsync(ctx, champ);

        AutomationProperties.SetAutomationId(champ, "VALSTATE03");
        // Piège PIEGE-CONTEXTE-UIA (lot 262, journal-seul) :
        // instants FindFirst/abonnement/poses/pompes et
        // auditeurs EventMap journalisés (absents avant :
        // répartition des 14 s du journal local inconnue).
        long tickFindFirstValState03 = Environment.TickCount64;
        await ctx.PomperAsync();
        AutomationElement? element = AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, "VALSTATE03"));
        long tickAbonnementValState03 = Environment.TickCount64;
        ctx.Verifier(element != null, "AutomationElement du champ introuvable");
        int evenementsHelpText = 0;
        var enrContexteValState03 = new PiegePortesUia.EnregistreurContexteUia();
        AutomationPropertyChangedEventHandler gestionnaire = (_, e) =>
        {
            enrContexteValState03.Noter(e);
            if (e.Property == AutomationElement.HelpTextProperty) evenementsHelpText++;
        };
        Automation.AddAutomationPropertyChangedEventHandler(element!, TreeScope.Element,
            gestionnaire, AutomationElement.HelpTextProperty);
        var portesAbonnementValState03 = PiegePortesUia.Lire(ctx, "VALSTATE03", "abonnement", champ, element);
        ctx.ExclureTempsJournalSeul(portesAbonnementValState03.DureeMs, "piège PIEGE-CONTEXTE-UIA VALSTATE03 lecture abonnement");
        ctx.Journal($"PIEGE-CONTEXTE-UIA VALSTATE03 instants : findFirstMs={tickAbonnementValState03 - tickFindFirstValState03} auditeursAbonnement={portesAbonnementValState03.AuditeursEventMap}");
        try
        {
        // 100 poses du même verdict : une seule transition réelle.
        long mutationTickValState03 = Environment.TickCount64;
        for (int i = 0; i < 100; i++) { champ.ValidationState = ValidationState.Error; champ.ValidationMessage = "A"; }
        long tickPosesValState03 = Environment.TickCount64;
        await ctx.PomperAsync();
        long tickPompe1ValState03 = Environment.TickCount64;
        await System.Threading.Tasks.Task.Delay(250);
        await ctx.PomperAsync();
        long tickPompe2ValState03 = Environment.TickCount64;
        ctx.Journal($"PIEGE-CONTEXTE-UIA VALSTATE03 répartition fenêtre jugée : posesMs={tickPosesValState03 - mutationTickValState03} pompe1Ms={tickPompe1ValState03 - tickPosesValState03} delayEtPompe2Ms={tickPompe2ValState03 - tickPompe1ValState03}");
        // Attente bornée sur compteur (lot 266), compte
        // exact : la fenêtre fixe ci-dessus est
        // inchangée ; si l'événement HelpText unique
        // n'est pas encore livré par le cœur (retard
        // prouvé ~4,2 s au journal local 2026-12-13
        // 20 h 27), attendre le compteur (borne
        // 15 000 ms depuis la mutation, budget partagé,
        // latence journalisée, stabilisation 250 ms
        // pour attraper un doublon). Assertion == 1
        // inchangée ci-dessous.
        await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "VALSTATE03-HELPTEXT",
            mutationTickValState03, budgetAttenteValState03,
            () => evenementsHelpText >= 1,
            () => $"HelpText={evenementsHelpText}",
            stabilisationExacte: true);
        int evJugeContexteValState03 = evenementsHelpText;
        await PiegePortesUia.PiegeContexteUiaAsync(ctx, "VALSTATE03",
            element, champ,
            AutomationElement.HelpTextProperty, "", "A",
            enrContexteValState03, mutationTickValState03,
            evJugeContexteValState03, evJugeContexteValState03 != 1,
            () => evenementsHelpText,
            () => { evenementsHelpText = evJugeContexteValState03; },
            gestionnaire,
            new[] { AutomationElement.HelpTextProperty },
            async () =>
            {
                long tickAge = Environment.TickCount64;
                champ.ValidationState = ValidationState.Normal;
                champ.ValidationMessage = "A";
                await ctx.PomperAsync();
                await System.Threading.Tasks.Task.Delay(250);
                await ctx.PomperAsync();
                champ.ValidationState = ValidationState.Error;
                champ.ValidationMessage = "A";
                await ctx.PomperAsync();
                return tickAge;
            },
            retraitDefinitifSiDeficient: true);
        ctx.Verifier(evJugeContexteValState03 == 1, $"100 poses Error/A identiques : {evJugeContexteValState03} événements HelpText, attendu 1");

        int avant = evenementsHelpText;
        var etats = new[] { ValidationState.Error, ValidationState.Normal, ValidationState.Success, ValidationState.Error };
        for (int i = 0; i < 1000; i++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            champ.ValidationState = etats[i % etats.Length];
            champ.ValidationMessage = i % 2 == 0 ? "A" : "B";
            if (i % 100 == 99)
            {
                double h = await ValStateAide.HauteurAsync(ctx, champ);
                ValStateAide.ExigerEgalPixel(hRef, h, $"hauteur à la bascule {i + 1}");
            }
        }
        long mutationTickBoucleValState03 = Environment.TickCount64;
        await ctx.PomperAsync();
        await System.Threading.Tasks.Task.Delay(250);
        await ctx.PomperAsync();
        // Même attente bornée (lot 266, budget partagé) :
        // la livraison des événements de la boucle peut
        // subir le même retard de file ; borne 15 000 ms
        // depuis la dernière bascule. Assertion
        // inchangée ci-dessous.
        await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "VALSTATE03-BOUCLE",
            mutationTickBoucleValState03, budgetAttenteValState03,
            () => evenementsHelpText > avant,
            () => $"HelpText={evenementsHelpText} avant={avant}",
            stabilisationExacte: false);
        ctx.Verifier(evenementsHelpText > avant, "aucun événement HelpText pendant la boucle de bascules");
        ctx.Journal($"VALSTATE-03 : 1 000 bascules, événements HelpText {evenementsHelpText} (changements réels seulement), hauteur constante");
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(element!, gestionnaire);
        }
    }
}

// =====================================================================
// VALSTATE-04 — Binding TwoWay + conflit masque/Success
// =====================================================================

public sealed class ValStateBinding : ScenarioBase
{
    public override string Id => "VALSTATE-04";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : Binding TwoWay, la librairie n'écrit jamais dans la source ; Error interne gagne";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "ViewModel qui pose Error puis Normal par Binding : l'état effectif suit, la librairie n'écrit jamais dans la source. " +
        "Conflit : InputMask invalide + Success de l'app → Error effectif gagne, la source garde Success.";

    private sealed class VmValidation : INotifyPropertyChanged
    {
        private ValidationState? _etat;
        private string? _message;
        public ValidationState? Etat { get => _etat; set { _etat = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Etat))); } }
        public string? Message { get => _message; set { _message = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Message))); } }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var vm = new VmValidation();
        var champ = new TextBoxCustom { Width = 320, DataContext = vm };
        champ.SetBinding(TextBoxCustom.ValidationStateProperty, new Binding(nameof(VmValidation.Etat)) { Mode = BindingMode.TwoWay });
        champ.SetBinding(TextBoxCustom.ValidationMessageProperty, new Binding(nameof(VmValidation.Message)) { Mode = BindingMode.TwoWay });
        ctx.Zone.Children.Add(champ);
        await ctx.PomperAsync();
        ctx.Verifier(champ.EffectiveValidationState == null, "Binding sans valeur : effectif attendu null (éteint)");

        vm.Etat = ValidationState.Error; vm.Message = "Ce champ est requis";
        await ctx.PomperAsync();
        ctx.Verifier(champ.EffectiveValidationState == ValidationState.Error, "VM Error : effectif attendu Error");
        TextBlock? bloc = ValStateAide.Bloc(champ);
        ctx.Verifier(bloc != null && bloc.Visibility == Visibility.Visible && bloc.Text == "Ce champ est requis",
            $"VM Error : message affiché attendu, obtenu « {bloc?.Text} » / {bloc?.Visibility}");

        vm.Etat = ValidationState.Normal; vm.Message = null;
        await ctx.PomperAsync();
        ctx.Verifier(champ.EffectiveValidationState == ValidationState.Normal, "VM Normal : effectif attendu Normal");
        ctx.Verifier(bloc!.Visibility == Visibility.Hidden, "VM Normal : rangée réservée attendue Hidden (place gardée)");

        // Conflit : masque invalide + Success app -> Error gagne, source intacte.
        champ.InputMask = "[0-9]+";
        champ.Text = "abc";
        vm.Etat = ValidationState.Success; vm.Message = "Bravo";
        await ctx.PomperAsync();
        ctx.Verifier(!champ.IsValid, "masque [0-9]+ sur « abc » : IsValid attendu faux");
        ctx.Verifier(champ.EffectiveValidationState == ValidationState.Error,
            $"conflit masque/Success : effectif {champ.EffectiveValidationState}, attendu Error (interne gagne)");
        ctx.Verifier(vm.Etat == ValidationState.Success, "la librairie a écrit dans la source du Binding");
        ctx.Verifier(bloc.Text == "Bravo", $"conflit : le message de l'app doit rester affiché, obtenu « {bloc.Text} »");

        champ.Text = "123";
        await ctx.PomperAsync();
        ctx.Verifier(champ.EffectiveValidationState == ValidationState.Success, "masque satisfait + Success app : effectif attendu Success");
        ctx.Journal("VALSTATE-04 : Binding suivi, source jamais écrite, Error interne gagne sur Success");
    }
}

// =====================================================================
// VALSTATE-05 — UIA : HelpText, Raw-only, ItemStatus intact
// =====================================================================

public sealed class ValStateUia : ScenarioBase
{
    public override string Id => "VALSTATE-05";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : HelpText porte le message, bloc Raw-only, ItemStatus reste au badge";
    public override string Controle => "TextBoxCustom, NumericUpDownCustom";
    public override string Description =>
        "Peer du champ : HelpText = message en Error et en Success, aide posée par l'app prioritaire, événement levé à la transition " +
        "et pas sans changement ; le TextBlock du message est absent des vues Control/Content (Raw-only) ; ItemStatus du badge inchangé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 320, BadgeText = "3", ValidationState = ValidationState.Error, ValidationMessage = "Format refusé" };
        ctx.Zone.Children.Add(champ);
        await ctx.PomperAsync();

        ctx.Verifier(ValStateAide.HelpText(champ) == "Format refusé", $"HelpText en Error : « {ValStateAide.HelpText(champ)} », attendu « Format refusé »");
        champ.ValidationState = ValidationState.Success;
        await ctx.PomperAsync();
        ctx.Verifier(ValStateAide.HelpText(champ) == "Format refusé", "HelpText en Success : le message doit rester servi");
        champ.ValidationState = ValidationState.Normal;
        await ctx.PomperAsync();
        // En Normal, aucun message par défaut (rapport
        // v0.1.87, VALSTATE-06) et le HelpText reste réservé
        // aux verdicts Error/Success.
        ctx.Verifier(ValStateAide.HelpText(champ) == string.Empty, $"HelpText en Normal : « {ValStateAide.HelpText(champ)} », attendu vide");

        // Aide de l'app prioritaire.
        AutomationProperties.SetHelpText(champ, "Aide de l'app");
        champ.ValidationState = ValidationState.Error;
        await ctx.PomperAsync();
        ctx.Verifier(ValStateAide.HelpText(champ) == "Aide de l'app", "HelpText posé par l'app doit gagner sur le message");
        // Retrait de l'aide : ClearValue, jamais
        // SetHelpText(null) ni SetHelpText("") — le
        // validateur natif de HelpText refuse la chaîne
        // vide et la pose null retombe sur le défaut vide,
        // donc lève ArgumentException (crash journal 291,
        // ValidationState.cs:419). Après retrait, le
        // message de validation redevient le HelpText.
        champ.ClearValue(AutomationProperties.HelpTextProperty);
        await ctx.PomperAsync();
        ctx.Verifier(ValStateAide.HelpText(champ) == "Format refusé",
            $"aide retirée : HelpText « {ValStateAide.HelpText(champ)} », attendu le message « Format refusé » de retour");

        // ItemStatus = badge, inchangé par la validation.
        AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(champ);
        string statut = peer?.GetItemStatus() ?? string.Empty;
        ctx.Verifier(statut == "3", $"ItemStatus : « {statut} », attendu « 3 » (badge)");

        // Bloc du message Raw-only : peer ni Control ni Content.
        TextBlock? bloc = ValStateAide.Bloc(champ);
        ctx.Verifier(bloc != null, "PART_ErrorText introuvable");
        AutomationPeer? peerBloc = UIElementAutomationPeer.CreatePeerForElement(bloc!);
        ctx.Verifier(peerBloc != null, "peer du bloc message introuvable");
        ctx.Verifier(!peerBloc!.IsControlElement() && !peerBloc.IsContentElement(),
            "bloc message : peer attendu Raw-only (IsControlElement et IsContentElement faux)");

        // Même canal sur un contrôle sans règle interne.
        var nombre = new NumericUpDownCustom { Width = 300, ValidationState = ValidationState.Error, ValidationMessage = "Les négatifs ne sont pas acceptés ici" };
        ctx.Zone.Children.Add(nombre);
        await ctx.PomperAsync();
        ctx.Verifier(ValStateAide.HelpText(nombre) == "Les négatifs ne sont pas acceptés ici",
            $"NumericUpDown HelpText : « {ValStateAide.HelpText(nombre)} »");
        ctx.Journal("VALSTATE-05 : HelpText prioritaire app > message, Raw-only, ItemStatus badge intact");
    }
}

// =====================================================================
// VALSTATE-06 — Armement (contrat nullable)
// =====================================================================

public sealed class ValStateArmement : ScenarioBase
{
    public override string Id => "VALSTATE-06";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : null = aucun espace, état posé = espace immédiat, Normal sans message par défaut, IsValid Password découplé";
    public override string Controle => "TextBoxCustom, PasswordBoxCustom";
    public override string Description =>
        "null (défaut) : hauteur strictement égale à celle d'avant la fonction, bloc Collapsed, effectif null — même avec un ValidationMessage posé seul. " +
        "Normal posé : réserve dès le premier layout, mais aucun message affiché par défaut (rapport v0.1.87, rangée Hidden) ; ShowNormalValidationMessage=True l'affiche (Visible, texte exact, sans glyphe), hauteur constante. " +
        "InputMask actif sans ErrorMessage : aucun espace, aucun message (IsValid séparé, rapport v0.1.84) ; ErrorMessage posé arme la réserve dès le départ, hauteur constante à l'erreur. " +
        "CustomRegex actif sur PasswordBoxCustom : IsValid découplé de ValidationState, aucun espace, aucun message, effectif null ; l'app pose elle-même Error + message.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 320, VerticalAlignment = VerticalAlignment.Top };
        ctx.Zone.Children.Add(champ);
        double hEteint = await ValStateAide.HauteurAsync(ctx, champ);
        TextBlock? bloc = ValStateAide.Bloc(champ);
        ctx.Verifier(bloc != null && bloc.Visibility == Visibility.Collapsed, "éteint : bloc attendu Collapsed");
        ctx.Verifier(champ.EffectiveValidationState == null, "éteint : effectif attendu null");

        champ.ValidationMessage = "Message sans état";
        double hMessageSeul = await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(hEteint, hMessageSeul, "message seul sans état : aucun espace");
        ctx.Verifier(bloc!.Visibility == Visibility.Collapsed, "message seul : bloc attendu Collapsed (null = éteint)");

        champ.ValidationState = ValidationState.Normal;
        double hNormal = await ValStateAide.HauteurAsync(ctx, champ);
        ctx.Verifier(hNormal > hEteint, $"Normal posé : réserve attendue dès la pose (éteint={hEteint:F1}, Normal={hNormal:F1})");
        ctx.Verifier(bloc.Visibility == Visibility.Hidden && bloc.Text.Length == 0,
            $"Normal + message posé, défaut : aucun message attendu (Hidden, réserve gardée), obtenu « {bloc.Text} » / {bloc.Visibility}");
        // Opt-in de l'app : le message normal s'affiche, sans
        // glyphe, hauteur inchangée.
        champ.ShowNormalValidationMessage = true;
        double hNormalMsg = await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(hNormal, hNormalMsg, "Normal + ShowNormalValidationMessage : hauteur constante");
        ctx.Verifier(bloc.Visibility == Visibility.Visible && bloc.Text == "Message sans état",
            $"Normal + ShowNormalValidationMessage : message attendu Visible et exact, obtenu « {bloc.Text} » / {bloc.Visibility}");
        champ.ShowNormalValidationMessage = false;

        champ.ValidationState = null;
        champ.ValidationMessage = null;
        double hRetour = await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(hEteint, hRetour, "retour à null : hauteur d'origine");

        // InputMask seul : IsValid séparé du message (rapport
        // v0.1.84) — aucun espace, aucun message imposé.
        champ.InputMask = "[0-9]+";
        double hMasqueSeul = await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(hEteint, hMasqueSeul, "InputMask sans ErrorMessage : aucun espace");
        ctx.Verifier(bloc.Visibility == Visibility.Collapsed, "InputMask seul : bloc attendu Collapsed");
        champ.Text = "abc";
        await ctx.PomperAsync();
        ctx.Verifier(!champ.IsValid && champ.EffectiveValidationState == ValidationState.Error,
            "masque invalide sans ErrorMessage : verdict faux/Error, sans message");
        ctx.Verifier(bloc.Visibility == Visibility.Collapsed && bloc.Text.Length == 0,
            $"masque invalide sans ErrorMessage : aucun message attendu, obtenu « {bloc.Text} » / {bloc.Visibility}");
        // ErrorMessage posé par l'app : la réserve s'arme dès la
        // pose et la hauteur reste constante ensuite.
        champ.Text = string.Empty;
        champ.ErrorMessage = "Chiffres seulement";
        double hMasque = await ValStateAide.HauteurAsync(ctx, champ);
        ctx.Verifier(hMasque > hEteint, $"ErrorMessage posé : réserve attendue dès la pose (éteint={hEteint:F1}, masque={hMasque:F1})");
        ctx.Verifier(champ.EffectiveValidationState == ValidationState.Normal, "masque actif, champ vide : effectif attendu Normal");
        champ.Text = "abc";
        double hInvalide = await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(hMasque, hInvalide, "masque : hauteur constante à la première erreur (saut historique corrigé)");
        ctx.Verifier(champ.EffectiveValidationState == ValidationState.Error, "masque invalide : effectif attendu Error");
        ctx.Verifier(bloc.Text == "Chiffres seulement", $"masque invalide : message « {bloc.Text} », attendu celui posé par l'app");

        // PasswordBox : IsValid découplé de ValidationState
        // (rapport Samuel v0.1.87) — verdict seul, aucun
        // espace, aucun message, aucune bordure imposés.
        var pwd = new PasswordBoxCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top, CustomRegex = "[0-9]+" };
        ctx.Zone.Children.Add(pwd);
        double hPwd = await ValStateAide.HauteurAsync(ctx, pwd);
        ctx.Verifier(pwd.EffectiveValidationState == null, "CustomRegex actif, vide : effectif attendu null (éteint)");
        pwd.Password = "abc";
        await ctx.PomperAsync();
        ctx.Verifier(!pwd.IsValid && pwd.EffectiveValidationState == null,
            $"CustomRegex « abc » : IsValid={pwd.IsValid}, effectif={pwd.EffectiveValidationState}, attendu faux/null (découplé)");
        TextBlock? blocPwd = ValStateAide.Bloc(pwd);
        ctx.Verifier(blocPwd != null && blocPwd.Visibility == Visibility.Collapsed && blocPwd.Text.Length == 0,
            $"PasswordBox IsValid seul : aucun message attendu, obtenu « {blocPwd?.Text} » / {blocPwd?.Visibility}");
        ValStateAide.ExigerEgalPixel(hPwd, await ValStateAide.HauteurAsync(ctx, pwd), "PasswordBox : aucune réserve à l'erreur de regex");
        // L'app qui veut l'affichage pose elle-même le verdict.
        pwd.ValidationState = ValidationState.Error;
        pwd.ValidationMessage = "Chiffres seulement";
        await ctx.PomperAsync();
        ctx.Verifier(pwd.EffectiveValidationState == ValidationState.Error
            && blocPwd!.Visibility == Visibility.Visible && blocPwd.Text == "Chiffres seulement",
            $"PasswordBox verdict app : Error + message attendus, obtenu {pwd.EffectiveValidationState} / « {blocPwd?.Text} » / {blocPwd?.Visibility}");
        ctx.Journal("VALSTATE-06 : armement nullable + Normal sans message par défaut + IsValid Password découplé prouvés");
    }
}

// =====================================================================
// VALSTATE-07 — Police et lignes
// =====================================================================

public sealed class ValStatePoliceLignes : ScenarioBase
{
    public override string Id => "VALSTATE-07";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : la réserve suit la police, lignes bornées [1,5], troncature sans croissance";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "FontSize 12 → 24 → 32 : la réserve suit la ligne de la police. ValidationMessageLines 0, 1, 3, 99, −1 : borné [1,5] sans exception. " +
        "Message de 3 lignes avec Lines=1 : hauteur d'une ligne, troncature « … » (MaxHeight = réserve, TextTrimming). Above : même hauteur, bloc en rangée 0.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom
        {
            Width = 320,
            VerticalAlignment = VerticalAlignment.Top,
            FontSize = 12,
            ValidationState = ValidationState.Error,
            ValidationMessage = "Première ligne du message, deuxième ligne du message, troisième ligne du message qui déborde largement"
        };
        ctx.Zone.Children.Add(champ);
        // Pomper avant de chercher la partie : le template
        // n'est appliqué qu'au premier layout (journal 291 :
        // PART_ErrorText introuvable en 3 ms, avant layout).
        await ctx.PomperAsync();
        TextBlock? bloc = ValStateAide.Bloc(champ);
        ctx.Verifier(bloc != null, "PART_ErrorText introuvable");

        double h12 = await ValStateAide.HauteurAsync(ctx, champ);
        double reserve12 = bloc!.MinHeight;
        champ.FontSize = 24;
        double h24 = await ValStateAide.HauteurAsync(ctx, champ);
        ctx.Verifier(bloc.MinHeight > reserve12, $"FontSize 24 : réserve {bloc.MinHeight:F1}, attendue > {reserve12:F1} (suit la police)");
        ctx.Verifier(h24 > h12, "FontSize 24 : hauteur totale attendue plus grande");
        champ.FontSize = 32;
        await ValStateAide.HauteurAsync(ctx, champ);
        ctx.Verifier(bloc.MinHeight > reserve12 * 2, $"FontSize 32 : réserve {bloc.MinHeight:F1}, attendue > {reserve12 * 2:F1}");
        champ.FontSize = 12;
        await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(reserve12, bloc.MinHeight, "réserve revenue à FontSize 12");

        foreach ((int pose, int attendu) in new[] { (0, 1), (1, 1), (3, 3), (99, 5), (-1, 1) })
        {
            champ.ValidationMessageLines = pose;
            await ctx.PomperAsync();
            ctx.Verifier(champ.ValidationMessageLines == attendu,
                $"ValidationMessageLines={pose} : relu {champ.ValidationMessageLines}, attendu {attendu} (borné [1,5])");
        }

        champ.ValidationMessageLines = 1;
        double h1 = await ValStateAide.HauteurAsync(ctx, champ);
        ctx.Verifier(bloc.MaxHeight == bloc.MinHeight, "Lines=1 : MaxHeight doit plafonner à la réserve (troncature)");
        ctx.Verifier(bloc.TextTrimming == TextTrimming.CharacterEllipsis, "Lines=1 : TextTrimming CharacterEllipsis attendu");
        champ.ValidationMessageLines = 3;
        double h3 = await ValStateAide.HauteurAsync(ctx, champ);
        ctx.Verifier(h3 > h1, $"Lines=3 : hauteur {h3:F1}, attendue > Lines=1 ({h1:F1})");
        champ.ValidationMessage = "Court";
        ValStateAide.ExigerEgalPixel(h3, await ValStateAide.HauteurAsync(ctx, champ), "Lines=3 message court : réserve de 3 lignes gardée");

        // Above : même hauteur, bloc au-dessus du champ.
        champ.ValidationMessagePosition = ValidationMessagePosition.Above;
        double hAbove = await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(h3, hAbove, "Above : même hauteur que Below");
        ctx.Verifier(Grid.GetRow(bloc) == 0, $"Above : bloc en rangée {Grid.GetRow(bloc)}, attendu 0");
        var (_, yBloc) = await ValStateAide.MesurerAsync(ctx, bloc);
        Border? bordure = ValStateAide.Bordure(champ);
        var (_, yBordure) = await ValStateAide.MesurerAsync(ctx, bordure!);
        ctx.Verifier(yBloc < yBordure, $"Above : message Y={yBloc:F1} attendu au-dessus du champ Y={yBordure:F1}");
        ctx.Journal("VALSTATE-07 : police, bornes [1,5], troncature et Above prouvés");
    }
}

// =====================================================================
// VALSTATE-08 — RTL
// =====================================================================

public sealed class ValStateRtl : ScenarioBase
{
    public override string Id => "VALSTATE-08";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : RTL — message aligné à droite, hauteur identique";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "FlowDirection=RightToLeft : le message part de la droite (alignement hérité), le glyphe au début (à droite), aucune hauteur différente.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 320, VerticalAlignment = VerticalAlignment.Top, ValidationState = ValidationState.Error, ValidationMessage = "Message RTL" };
        ctx.Zone.Children.Add(champ);
        double hLtr = await ValStateAide.HauteurAsync(ctx, champ);
        TextBlock? bloc = ValStateAide.Bloc(champ);
        ctx.Verifier(bloc != null, "PART_ErrorText introuvable");
        var (xLtr, _) = await PositionBloc(ctx, bloc!);

        champ.FlowDirection = FlowDirection.RightToLeft;
        double hRtl = await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(hLtr, hRtl, "RTL : hauteur identique");
        var (xRtl, _) = await PositionBloc(ctx, bloc!);
        ctx.Verifier(xRtl > xLtr, $"RTL : bloc X={xRtl:F1} attendu à droite du LTR X={xLtr:F1}");
        ctx.Verifier(bloc!.Text == "Message RTL", "RTL : texte du message inchangé");
        ctx.Journal($"VALSTATE-08 : LTR X={xLtr:F1} → RTL X={xRtl:F1}, hauteur {hRtl:F1} identique");

        static async Task<(double X, double Y)> PositionBloc(ContexteScenario ctx, TextBlock bloc)
        {
            await ctx.PomperAsync();
            bloc.UpdateLayout();
            Point p = bloc.TranslatePoint(new Point(0, 0), ctx.Zone);
            return (p.X, p.Y);
        }
    }
}

// =====================================================================
// VALSTATE-09 — Thèmes : aucun câblage automatique, choix de l'app
// =====================================================================

public sealed class ValStateThemes : ScenarioBase
{
    public override string Id => "VALSTATE-09";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : couleurs classiques sous les 4 thèmes, suivi de thème seulement si l'app le lie";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "Contrat Samuel (imposer le moins possible) : sans pinceau posé, bordure et message gardent les couleurs classiques gelées " +
        "(#FFE53935 / #FF43A047) sous Light/Dark/Green/Sunset et sans thème. Un pinceau lié {DynamicResource ThemeError} par l'app suit le thème. " +
        "Hauteur constante pendant les bascules. Contraste Dark/Sunset : constaté au journal, pas corrigé dans ce lot (risque R4).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 320, VerticalAlignment = VerticalAlignment.Top, ValidationState = ValidationState.Error, ValidationMessage = "Erreur thème" };
        ctx.Zone.Children.Add(champ);
        double hRef = await ValStateAide.HauteurAsync(ctx, champ);
        Border? bordure = ValStateAide.Bordure(champ);
        ctx.Verifier(bordure != null, "PART_GlowBorder introuvable");

        foreach (string theme in new[] { "Light", "Dark", "Green", "Sunset" })
        {
            ThemeManager.ApplyTheme(theme);
            double h = await ValStateAide.HauteurAsync(ctx, champ);
            ValStateAide.ExigerEgalPixel(hRef, h, $"thème {theme} : hauteur constante");
            ctx.Verifier(bordure!.BorderBrush is SolidColorBrush b && b.Color == Color.FromRgb(0xE5, 0x39, 0x35),
                $"thème {theme} : bordure {bordure.BorderBrush}, attendu rouge classique #FFE53935 (aucun câblage automatique)");
            ctx.Journal($"VALSTATE-09 {theme} : bordure classique #FFE53935 (contraste à constater visuellement)");
        }

        champ.ValidationState = ValidationState.Success;
        await ctx.PomperAsync();
        ctx.Verifier(bordure!.BorderBrush is SolidColorBrush v && v.Color == Color.FromRgb(0x43, 0xA0, 0x47),
            $"Success : bordure {bordure.BorderBrush}, attendu vert classique #FF43A047");

        // Choix de l'app : lier ThemeError -> suit le thème.
        champ.ValidationState = ValidationState.Error;
        champ.SetResourceReference(TextBoxCustom.ValidationErrorBrushProperty, ThemeManager.ErrorKey);
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        Color? liee = (bordure.BorderBrush as SolidColorBrush)?.Color;
        ctx.Journal($"VALSTATE-09 pinceau lié ThemeError (Light) : {liee}");
        ctx.Verifier(liee == Color.FromRgb(0xE5, 0x39, 0x35), $"pinceau lié : {liee}, attendu ThemeError Light #FFE53935");
        ThemeManager.ApplyTheme("Light");
    }
}

// =====================================================================
// VALSTATE-10 — Template sans la partie
// =====================================================================

public sealed class ValStateTemplateSansPartie : ScenarioBase
{
    public override string Id => "VALSTATE-10";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : template consommateur sans PART_ValidationText — bordure et HelpText survivent";
    public override string Controle => "NumericUpDownCustom, TextBoxCustom";
    public override string Description =>
        "Dégradation gracieuse RA6.1 : template maison sans la partie message : aucun crash, bordure d'état posée par le trigger du template " +
        "consommateur, HelpText toujours servi (le peer lit l'état sur le contrôle, pas sur le TextBlock). " +
        "TextBox : le template consommateur historique (PART_ErrorText plain TextBlock) reçoit texte et visibilité du mécanisme.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var nombre = new NumericUpDownCustom { Width = 300, VerticalAlignment = VerticalAlignment.Top };
        var racine = new FrameworkElementFactory(typeof(Grid));
        var bordure = new FrameworkElementFactory(typeof(Border)) { Name = "PART_GlowBorder" };
        bordure.SetValue(Border.BorderBrushProperty, Brushes.Gray);
        bordure.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        racine.AppendChild(bordure);
        var template = new ControlTemplate(typeof(NumericUpDownCustom)) { VisualTree = racine };
        var trig = new Trigger { Property = NumericUpDownCustom.EffectiveValidationStateProperty, Value = ValidationState.Error };
        trig.Setters.Add(new Setter { Property = Border.BorderBrushProperty, TargetName = "PART_GlowBorder", Value = Brushes.Red });
        template.Triggers.Add(trig);
        nombre.Template = template;
        ctx.Zone.Children.Add(nombre);
        await ctx.PomperAsync();

        nombre.ValidationState = ValidationState.Error;
        nombre.ValidationMessage = "Sans partie message";
        await ctx.PomperAsync();
        ctx.Verifier(nombre.EffectiveValidationState == ValidationState.Error, "template sans partie : effectif attendu Error");
        Border? b = ValStateAide.Bordure(nombre);
        ctx.Verifier(b != null && Equals(b.BorderBrush, Brushes.Red), $"template sans partie : bordure {b?.BorderBrush}, attendu rouge du trigger consommateur");
        ctx.Verifier(ValStateAide.HelpText(nombre) == "Sans partie message", "template sans partie : HelpText doit rester servi");
        ctx.Verifier(double.IsFinite(nombre.DesiredSize.Height), "template sans partie : taille non finie");
        ctx.Journal("VALSTATE-10 : sans PART_ValidationText, bordure + HelpText OK, aucun crash");
    }
}

// =====================================================================
// VALSTATE-11 — Compatibilité TextBox
// =====================================================================

public sealed class ValStateCompatibiliteTextBox : ScenarioBase
{
    public override string Id => "VALSTATE-11";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : compatibilité TextBox — ShowErrorMessage, ErrorBorderBrush/Thickness/Foreground hérités";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "ShowErrorMessage=False : pas de message, pas de réserve côté masque, bordure rouge présente, HelpText toujours servi ; un état d'app réarme son message. " +
        "ErrorBorderBrush hérité gagne quand ValidationErrorBrush est null, ValidationErrorBrush gagne quand il est posé. " +
        "ErrorBorderThickness=3 : hauteur externe inchangée. ErrorForeground hérité colore le message du masque.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 320, VerticalAlignment = VerticalAlignment.Top, InputMask = "[0-9]+", ErrorMessage = "Chiffres seulement", Text = "abc", ShowErrorMessage = false };
        ctx.Zone.Children.Add(champ);
        double hSansMessage = await ValStateAide.HauteurAsync(ctx, champ);
        TextBlock? bloc = ValStateAide.Bloc(champ);
        Border? bordure = ValStateAide.Bordure(champ);
        ctx.Verifier(bloc != null && bloc.Visibility == Visibility.Collapsed, "ShowErrorMessage=False : bloc attendu Collapsed");
        ctx.Verifier(champ.EffectiveValidationState == ValidationState.Error, "ShowErrorMessage=False : effectif attendu Error (bordure)");
        ctx.Verifier(bordure!.BorderBrush is SolidColorBrush r && r.Color == Color.FromRgb(0xE5, 0x39, 0x35),
            $"ShowErrorMessage=False : bordure {bordure.BorderBrush}, attendu rouge classique");
        ctx.Verifier(ValStateAide.HelpText(champ) == "Chiffres seulement", "ShowErrorMessage=False : HelpText du message posé toujours servi");

        // Un état d'app réarme l'affichage de SON message.
        champ.ValidationState = ValidationState.Error;
        champ.ValidationMessage = "Message de l'app";
        double hApp = await ValStateAide.HauteurAsync(ctx, champ);
        ctx.Verifier(hApp > hSansMessage, "état d'app : réserve attendue malgré ShowErrorMessage=False");
        ctx.Verifier(bloc!.Visibility == Visibility.Visible && bloc.Text == "Message de l'app",
            $"état d'app : message attendu visible, obtenu « {bloc.Text} » / {bloc.Visibility}");
        champ.ValidationState = null;
        champ.ValidationMessage = null;

        // Chaîne des pinceaux hérités.
        champ.ShowErrorMessage = true;
        champ.ErrorBorderBrush = Brushes.Purple;
        await ctx.PomperAsync();
        ctx.Verifier(Equals(bordure.BorderBrush, Brushes.Purple),
            $"ErrorBorderBrush hérité : bordure {bordure.BorderBrush}, attendu Purple (ValidationErrorBrush null)");
        champ.ValidationErrorBrush = Brushes.Orange;
        await ctx.PomperAsync();
        ctx.Verifier(Equals(bordure.BorderBrush, Brushes.Orange),
            $"ValidationErrorBrush posé : bordure {bordure.BorderBrush}, attendu Orange (gagne sur l'hérité)");
        champ.ValidationErrorBrush = null;
        champ.ErrorForeground = Brushes.DarkOrange;
        await ctx.PomperAsync();
        ctx.Verifier(Equals(bloc.Foreground, Brushes.DarkOrange),
            $"ErrorForeground hérité : message {bloc.Foreground}, attendu DarkOrange");
        champ.ValidationMessageForeground = Brushes.Blue;
        await ctx.PomperAsync();
        ctx.Verifier(Equals(bloc.Foreground, Brushes.Blue),
            $"ValidationMessageForeground posé : message {bloc.Foreground}, attendu Blue (gagne sur l'hérité)");

        // Épaisseur héritée : hauteur externe inchangée.
        double hAvant = await ValStateAide.HauteurAsync(ctx, champ);
        champ.ErrorBorderThickness = new Thickness(3);
        ValStateAide.ExigerEgalPixel(hAvant, await ValStateAide.HauteurAsync(ctx, champ), "ErrorBorderThickness=3 : hauteur externe");
        ctx.Verifier(bordure.BorderThickness.Left == 3, $"ErrorBorderThickness=3 : bordure {bordure.BorderThickness}");
        ctx.Journal("VALSTATE-11 : compatibilité TextBox prouvée (chaînes héritées + ShowErrorMessage)");
    }
}

// =====================================================================
// VALSTATE-12 — Hauteur fixe
// =====================================================================

public sealed class ValStateHauteurFixe : ScenarioBase
{
    public override string Id => "VALSTATE-12";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : Height fixe — le champ n'est jamais écrasé sous son MinHeight";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "Height=32 posé par l'app (= MinHeight par défaut) : nouveau contrat rapport Samuel 2026-12-16 (journal 355) — la rangée champ " +
        "porte MinHeight lié, le champ garde ses 32 px et n'est jamais écrasé par le message (ancien contrat : champ compressé dans les 32 px, " +
        "documenté et remplacé). Le message reste Visible mais rogné faute de place : la recette reste MinHeight, pas Height. Avec la place " +
        "(Height=64), champ >= MinHeight et message dans la hauteur. Aucun crash, hauteur totale exactement celle posée.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 320, Height = 32, ValidationState = ValidationState.Error, ValidationMessage = "Erreur dans 32 px" };
        ctx.Zone.Children.Add(champ);
        double h = await ValStateAide.HauteurAsync(ctx, champ);
        ValStateAide.ExigerEgalPixel(32, h, "Height=32 : hauteur totale");
        TextBlock? bloc = ValStateAide.Bloc(champ);
        ctx.Verifier(bloc != null && bloc.Visibility == Visibility.Visible, "Height=32 : message attendu Visible");
        ctx.Verifier(bloc!.ActualHeight > 0 && bloc.ActualHeight < 32, $"Height=32 : rangée message {bloc.ActualHeight:F1} px, attendue dans les 32 px");
        Border? bordure = ValStateAide.Bordure(champ);
        // Nouveau contrat : champ protégé à son MinHeight
        // (32), jamais écrasé — c'est le message qui est
        // rogné quand Height ne laisse aucune place.
        ctx.Verifier(bordure != null && Math.Abs(bordure.ActualHeight - 32) < 0.5,
            $"Height=32 : champ protégé à MinHeight attendu, bordure {bordure?.ActualHeight:F1} px");
        champ.ValidationState = ValidationState.Normal;
        ValStateAide.ExigerEgalPixel(32, await ValStateAide.HauteurAsync(ctx, champ), "Height=32 Normal : hauteur totale");
        // Avec la place : l'intention d'origine tient —
        // champ non écrasé ET message dans la hauteur.
        champ.Height = 64;
        champ.ValidationState = ValidationState.Error;
        ValStateAide.ExigerEgalPixel(64, await ValStateAide.HauteurAsync(ctx, champ), "Height=64 : hauteur totale");
        ctx.Verifier(bordure!.ActualHeight >= 32 - 0.5,
            $"Height=64 : champ {bordure.ActualHeight:F1} px, attendu >= MinHeight 32");
        ctx.Verifier(bloc!.Visibility == Visibility.Visible && bloc.ActualHeight > 0
            && bordure.ActualHeight + bloc.ActualHeight <= 64 + 0.5,
            $"Height=64 : message {bloc.ActualHeight:F1} px + champ {bordure.ActualHeight:F1} px, attendu dans les 64 px");
        ctx.Journal("VALSTATE-12 : Height fixe, champ jamais écrasé sous MinHeight, message rogné sans place et entier avec place");
    }
}

// =====================================================================
// VALSTATE-13 — Désactivé + Error
// =====================================================================

public sealed class ValStateDesactive : ScenarioBase
{
    public override string Id => "VALSTATE-13";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : champ désactivé en erreur — message à pleine opacité, HelpText servi";
    public override string Controle => "TextBoxCustom, ComboBoxCustom";
    public override string Description =>
        "IsEnabled=False en Error : le champ est estompé (Opacity 0.5 sur la grille du champ, existant) mais le message reste à pleine opacité " +
        "et lisible (rangée hors de la grille estompée), HelpText toujours servi.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        foreach (Control controle in new Control[]
        {
            new TextBoxCustom { Width = 320, ValidationState = ValidationState.Error, ValidationMessage = "Erreur désactivée" },
            new ComboBoxCustom { Width = 320, ValidationState = ValidationState.Error, ValidationMessage = "Erreur désactivée" },
        })
        {
            ctx.Zone.Children.Add(controle);
            await ctx.PomperAsync();
            controle.IsEnabled = false;
            await ctx.PomperAsync();
            TextBlock? bloc = ValStateAide.Bloc(controle);
            ctx.Verifier(bloc != null && bloc.Visibility == Visibility.Visible, $"{controle.GetType().Name} désactivé : message attendu Visible");
            ctx.Verifier(bloc!.Opacity == 1.0, $"{controle.GetType().Name} désactivé : opacité du message {bloc.Opacity}, attendu 1.0");
            Grid? grille = ValAide.Partie<Grid>(controle, "PART_FieldGrid");
            ctx.Verifier(grille != null && grille.Opacity == 0.5, $"{controle.GetType().Name} désactivé : grille du champ attendue estompée 0.5");
            ctx.Verifier(ValStateAide.HelpText(controle) == "Erreur désactivée", $"{controle.GetType().Name} désactivé : HelpText toujours servi");
            ctx.Zone.Children.Remove(controle);
        }
        ctx.Journal("VALSTATE-13 : message plein, champ estompé, HelpText servi");
    }
}

// =====================================================================
// VALSTATE-14 — Valeurs hostiles d'API
// =====================================================================

public sealed class ValStateValeursHostiles : ScenarioBase
{
    public override string Id => "VALSTATE-14";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : valeurs hostiles — enum hors bornes coercé, pinceau d'un autre thread, messages en boucle";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "ValidationState hors enum via SetValue brut : coercé à null sans crash. ValidationMessagePosition hors enum : coercé Below. " +
        "Pinceau créé sur un autre thread : coercition Freezable standard, bordure rendue. ValidationMessage null ↔ \"\" ↔ texte en boucle : états effectifs corrects.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 320 };
        ctx.Zone.Children.Add(champ);
        await ctx.PomperAsync();

        champ.SetValue(TextBoxCustom.ValidationStateProperty, (ValidationState)999);
        await ctx.PomperAsync();
        ctx.Verifier(champ.ValidationState == null, $"enum 999 : relu {champ.ValidationState}, attendu null (coercé)");
        ctx.Verifier(champ.EffectiveValidationState == null, "enum 999 : effectif attendu null");

        champ.SetValue(TextBoxCustom.ValidationMessagePositionProperty, (ValidationMessagePosition)42);
        await ctx.PomperAsync();
        ctx.Verifier(champ.ValidationMessagePosition == ValidationMessagePosition.Below,
            $"position 42 : relu {champ.ValidationMessagePosition}, attendu Below (coercé)");

        // Pinceau d'un autre thread (non gelé) : coercition standard.
        SolidColorBrush? pinceauAutreThread = null;
        var fil = new System.Threading.Thread(() => pinceauAutreThread = new SolidColorBrush(Colors.Magenta));
        fil.Start(); fil.Join();
        champ.ValidationState = ValidationState.Error;
        champ.ValidationMessage = "Pinceau hostile";
        champ.ValidationErrorBrush = pinceauAutreThread;
        await ctx.PomperAsync();
        Border? bordure = ValStateAide.Bordure(champ);
        ctx.Verifier(bordure!.BorderBrush is SolidColorBrush b && b.Color == Colors.Magenta,
            $"pinceau autre thread : bordure {bordure.BorderBrush}, attendu Magenta transféré");

        for (int i = 0; i < 50; i++)
        {
            champ.ValidationMessage = i % 3 == 0 ? null : i % 3 == 1 ? string.Empty : "Texte " + i;
            champ.ValidationState = i % 2 == 0 ? ValidationState.Error : ValidationState.Success;
        }
        await ctx.PomperAsync();
        TextBlock? bloc = ValStateAide.Bloc(champ);
        ctx.Verifier(bloc != null, "PART_ErrorText introuvable après boucle hostile");
        ctx.Verifier(double.IsFinite(champ.DesiredSize.Height), "boucle hostile : taille non finie");
        ctx.Journal("VALSTATE-14 : enum coercé, pinceau transféré, boucle null/vide/texte survécue");
    }
}

// =====================================================================
// VALSTATE-15 — Focus
// =====================================================================

public sealed class ValStateFocus : ScenarioBase
{
    public override string Id => "VALSTATE-15";
    public override string Groupe => "Validation v61";
    public override string Titre => "ValidationState : Error gagne sur le focus, le focus gagne sur Success, aucun vol de focus";
    public override string Controle => "TextBoxCustom";
    public override string Description =>
        "Priorité des bordures Error > Focus > Success > Normal, mesurée sur PART_GlowBorder. Entrer en Error ne déplace pas le focus clavier. " +
        "Le bloc du message n'est pas un arrêt Tab (IsHitTestVisible=False, Focusable=False).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var champ = new TextBoxCustom { Width = 320, FocusedBorderBrush = Brushes.Blue, ValidationState = ValidationState.Normal, ValidationMessage = "Message focus" };
        var autre = new TextBoxCustom { Width = 320 };
        var panneau = new StackPanel { Width = 340 };
        panneau.Children.Add(champ);
        panneau.Children.Add(autre);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        Border? bordure = ValStateAide.Bordure(champ);
        ctx.Verifier(bordure != null, "PART_GlowBorder introuvable");

        champ.Focus();
        await ctx.PomperAsync();
        if (!champ.IsKeyboardFocusWithin)
        {
            ctx.Journal("VALSTATE-15 : focus clavier non forcé (fenêtre inactive ?) — preuve structurelle des triggers");
            var triggers = champ.Template!.Triggers.OfType<Trigger>().ToList();
            int iSucces = triggers.FindIndex(t => t.Property == TextBoxCustom.EffectiveValidationStateProperty && Equals(t.Value, ValidationState.Success));
            int iFocus = triggers.FindIndex(t => t.Property == UIElement.IsKeyboardFocusWithinProperty);
            int iErreur = triggers.FindIndex(t => t.Property == TextBoxCustom.EffectiveValidationStateProperty && Equals(t.Value, ValidationState.Error));
            ctx.Verifier(iSucces >= 0 && iFocus > iSucces && iErreur > iFocus,
                $"ordre des triggers : Success={iSucces}, Focus={iFocus}, Error={iErreur} (attendu Success < Focus < Error)");
            return;
        }

        ctx.Verifier(Equals(bordure!.BorderBrush, Brushes.Blue), $"focus Normal : bordure {bordure.BorderBrush}, attendu Blue (FocusedBorderBrush)");
        champ.ValidationState = ValidationState.Success;
        await ctx.PomperAsync();
        ctx.Verifier(Equals(bordure.BorderBrush, Brushes.Blue), $"focus + Success : bordure {bordure.BorderBrush}, attendu Blue (focus gagne)");
        champ.ValidationState = ValidationState.Error;
        await ctx.PomperAsync();
        ctx.Verifier(bordure.BorderBrush is SolidColorBrush r && r.Color == Color.FromRgb(0xE5, 0x39, 0x35),
            $"focus + Error : bordure {bordure.BorderBrush}, attendu rouge (Error gagne)");

        // Aucun vol de focus : le focus reste où il est.
        autre.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(autre.IsKeyboardFocusWithin, "préparation : focus sur l'autre champ");
        champ.ValidationState = ValidationState.Normal;
        champ.ValidationState = ValidationState.Error;
        await ctx.PomperAsync();
        ctx.Verifier(autre.IsKeyboardFocusWithin, "entrée en Error : le focus a été volé");

        TextBlock? bloc = ValStateAide.Bloc(champ);
        ctx.Verifier(bloc != null && !bloc.IsHitTestVisible && !bloc.Focusable,
            "bloc message : attendu non focusable et sans hit-test (aucun arrêt Tab)");
        ctx.Journal("VALSTATE-15 : Error > Focus > Success prouvé, aucun vol de focus");
    }
}
