using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 lot 5A — DatePickerCustom + TimePickerCustom :
// conversion en templates XAML.
// TPL-11 : DatePicker — parties PART_ du template XAML, styles de
//          cellules du calendrier résolus transparents (correctif
//          v58 des lignes blanches, VAL-43, désormais en ressources
//          XAML), sélection via le Calendar (fermeture + focus),
//          popup (PlacementTarget, largeur minimale, fonds de
//          repli), watermark, saisie validée, badge, Néon, désactivé.
// TPL-12 : TimePicker — parties PART_, sections secondes /
//          millisecondes par DataTrigger sur TimeFormat (plus de
//          reconstruction du template : mêmes éléments avant/après
//          un changement de format), steppers ▲ / ▼ (pas, boucles),
//          clavier haut/bas, saisie française, template des
//          boutons gardé en code (coins ButtonCornerRadius),
//          PopupForeground / PopupBackground, badge, Néon.
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution. La logique pure (parse, pas, bornes 256) est
// prouvée en console (TestsDatesHeures).
// =====================================================================

/// <summary>Aides des scénarios Lot 5A (parties PART_ du template XAML).</summary>
internal static class L5AAide
{
    /// <summary>Partie de template par nom PART_ (FindName sur le template appliqué).</summary>
    public static T? Partie<T>(Control controle, string nom) where T : DependencyObject
        => controle.Template?.FindName(nom, controle) as T;

    /// <summary>Pose un StackPanel vertical dans la zone et le retourne.</summary>
    public static StackPanel Panneau(ContexteScenario ctx)
    {
        var panneau = new StackPanel { Orientation = Orientation.Vertical };
        ctx.Zone.Children.Add(panneau);
        return panneau;
    }

    /// <summary>Vrai si le pinceau est un SolidColorBrush entièrement transparent.</summary>
    public static bool EstTransparent(Brush? b) => b is SolidColorBrush s && s.Color.A == 0;

    /// <summary>Vrai si le pinceau est un SolidColorBrush de la couleur donnée.</summary>
    public static bool EstCouleur(Brush? b, Color couleur) => b is SolidColorBrush s && s.Color == couleur;
}

// =====================================================================
// TPL-11 — DatePicker : template XAML, styles calendrier, popup
// =====================================================================
public sealed class Tpl11DatePickerTemplate : ScenarioBase
{
    public override string Id => "TPL-11";
    public override string Groupe => "Lot 5A v59";
    public override string Titre => "DatePicker XAML : parties PART_, cellules transparentes, sélection, popup";
    public override string Controle => "DatePickerCustom";
    public override string Description =>
        "Le template XAML est appliqué (style par défaut Generic) : les 9 parties PART_ " +
        "existent avec leurs types, le sous-template du bouton porte PART_CalendarButtonBorder, " +
        "les styles de cellules du calendrier (ressources XAML du correctif v58) se résolvent " +
        "transparents sans bordure en vue mois et en vue année, la sélection dans le Calendar " +
        "ferme le popup et pose SelectedDate, le cadre suit la largeur du champ et les fonds " +
        "CalendarBackground / repli blanc, le watermark suit le vide, la saisie tapée se valide.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        StackPanel panneau = L5AAide.Panneau(ctx);
        var dp = new DatePickerCustom { Width = 280, Watermark = "Choisir une date" };
        panneau.Children.Add(dp);
        await ctx.PomperAsync();

        // --- Parties du contrat ---
        Exiger(dp.Template != null, "Template null : le style par défaut XAML (Generic) n'est pas appliqué.");
        Grid? fieldGrid = L5AAide.Partie<Grid>(dp, "PART_FieldGrid");
        Border? glowBorder = L5AAide.Partie<Border>(dp, "PART_GlowBorder");
        TextBlock? watermark = L5AAide.Partie<TextBlock>(dp, "PART_Watermark");
        Controls.TextBox? boite = L5AAide.Partie<Controls.TextBox>(dp, "PART_DateTextBox");
        Controls.Button? bouton = L5AAide.Partie<Controls.Button>(dp, "PART_CalendarButton");
        Popup? popup = L5AAide.Partie<Popup>(dp, "PART_CalendarPopup");
        Border? dropBorder = L5AAide.Partie<Border>(dp, "PART_DropBorder");
        Controls.Calendar? calendrier = L5AAide.Partie<Controls.Calendar>(dp, "PART_Calendar");
        Exiger(fieldGrid != null, "PART_FieldGrid (Grid) introuvable.");
        Exiger(glowBorder != null, "PART_GlowBorder (Border) introuvable.");
        Exiger(watermark != null, "PART_Watermark (TextBlock) introuvable.");
        Exiger(boite != null, "PART_DateTextBox (TextBox) introuvable.");
        Exiger(bouton != null, "PART_CalendarButton (Button) introuvable.");
        Exiger(popup != null, "PART_CalendarPopup (Popup) introuvable.");
        Exiger(dropBorder != null, "PART_DropBorder (Border) introuvable.");
        Exiger(calendrier != null, "PART_Calendar (Calendar) introuvable.");
        if (fieldGrid == null || glowBorder == null || watermark == null || boite == null
            || bouton == null || popup == null || dropBorder == null || calendrier == null)
        { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        bouton.ApplyTemplate();
        Exiger(bouton.Template?.FindName("PART_CalendarButtonBorder", bouton) is Border,
            "PART_CalendarButtonBorder introuvable dans le sous-template du bouton (ressource XAML).");
        Exiger(boite.MaxLength == 64, $"PART_DateTextBox MaxLength {boite.MaxLength}, attendu 64 (plafond Lot 2A)");

        // --- Watermark piloté en code ---
        Exiger(watermark.Visibility == Visibility.Visible,
            $"Watermark champ vide : {watermark.Visibility}, attendu Visible");
        Exiger(watermark.Text == "Choisir une date", $"Watermark texte « {watermark.Text} », attendu « Choisir une date »");
        dp.SelectedDate = new DateTime(2026, 11, 18);
        await ctx.PomperAsync();
        Exiger(watermark.Visibility == Visibility.Collapsed,
            $"Watermark avec date : {watermark.Visibility}, attendu Collapsed");
        Exiger(boite.Text == "18/11/2026", $"Champ après pose : « {boite.Text} », attendu « 18/11/2026 »");

        // --- Saisie tapée : le commit reste câblé après conversion ---
        ValAide.ValiderTexte(boite, "05/01/2027");
        await ctx.PomperAsync();
        Exiger(dp.SelectedDate == new DateTime(2027, 1, 5),
            $"Saisie « 05/01/2027 » : SelectedDate {dp.SelectedDate}, attendu 2027-01-05");
        dp.SelectedDate = new DateTime(2026, 11, 18);
        await ctx.PomperAsync();

        // --- Popup : ouverture par le bouton, cible, largeur, fonds ---
        Exiger(ValAide.InvoquerPeer(bouton), "Bouton calendrier : peer d'invocation indisponible");
        await ctx.PomperAsync();
        await ctx.AttendreAsync(100);
        Exiger(dp.IsDropDownOpen && popup.IsOpen,
            $"Ouverture bouton : IsDropDownOpen {dp.IsDropDownOpen}/popup {popup.IsOpen}, attendu ouvert/ouvert");
        Exiger(ReferenceEquals(popup.PlacementTarget, dp), "PART_CalendarPopup PlacementTarget != le DatePicker");
        calendrier.UpdateLayout();
        dropBorder.UpdateLayout();
        Exiger(Math.Abs(dropBorder.MinWidth - dp.ActualWidth) < 0.5,
            $"Cadre MinWidth {dropBorder.MinWidth}, attendu largeur du champ {dp.ActualWidth} (P2 v53)");
        Exiger(L5AAide.EstCouleur(dropBorder.Background, Colors.White),
            $"CalendarBackground null : fond du cadre {dropBorder.Background}, attendu blanc (repli)");
        Exiger(L5AAide.EstTransparent(calendrier.Background),
            $"CalendarBackground null : fond du Calendar {calendrier.Background}, attendu transparent (repli)");
        Exiger(dropBorder.Clip != null, "Clip arrondi absent sur PART_DropBorder (v58, item 2)");

        // --- Styles de cellules résolus transparents (v58, VAL-43) ---
        Exiger(calendrier.CalendarDayButtonStyle != null, "CalendarDayButtonStyle absent (le thème repeint les cellules)");
        Exiger(calendrier.CalendarButtonStyle != null, "CalendarButtonStyle absent");
        Exiger(calendrier.CalendarItemStyle != null, "CalendarItemStyle absent");
        CalendarDayButton? jour = ValAide.Trouver<CalendarDayButton>(calendrier);
        Exiger(jour != null, "Aucune cellule de jour trouvée dans le calendrier ouvert");
        if (jour != null)
        {
            Exiger(L5AAide.EstTransparent(jour.Background),
                $"Cellule jour : Background {jour.Background}, attendu transparent (lignes blanches possibles)");
            Exiger(L5AAide.EstTransparent(jour.BorderBrush),
                $"Cellule jour : BorderBrush {jour.BorderBrush}, attendu transparent");
            Exiger(jour.BorderThickness == new Thickness(0),
                $"Cellule jour : BorderThickness {jour.BorderThickness}, attendu 0");
        }
        CalendarItem? item = ValAide.Trouver<CalendarItem>(calendrier);
        Exiger(item != null && L5AAide.EstTransparent(item.Background),
            $"CalendarItem : Background {item?.Background}, attendu transparent");
        calendrier.DisplayMode = CalendarMode.Year;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        calendrier.UpdateLayout();
        CalendarButton? mois = ValAide.Trouver<CalendarButton>(calendrier);
        Exiger(mois != null, "Aucun bouton mois trouvé en vue année");
        if (mois != null)
        {
            Exiger(L5AAide.EstTransparent(mois.Background),
                $"Bouton mois : Background {mois.Background}, attendu transparent");
            Exiger(mois.BorderThickness == new Thickness(0),
                $"Bouton mois : BorderThickness {mois.BorderThickness}, attendu 0");
        }
        calendrier.DisplayMode = CalendarMode.Month;
        await ctx.PomperAsync();

        // --- Fond coloré : cadre et Calendar suivent ---
        dp.CalendarBackground = Brushes.Orange;
        await ctx.PomperAsync();
        Exiger(L5AAide.EstCouleur(dropBorder.Background, Colors.Orange),
            $"CalendarBackground Orange : fond du cadre {dropBorder.Background}, attendu Orange");
        Exiger(L5AAide.EstCouleur(calendrier.Background, Colors.Orange),
            $"CalendarBackground Orange : fond du Calendar {calendrier.Background}, attendu Orange");
        dp.CalendarBackground = null!; // null assumé : retour au fond par défaut
        await ctx.PomperAsync();

        // --- Sélection dans le Calendar : pose + fermeture ---
        DateTime cible = new(2026, 12, 15);
        calendrier.SelectedDate = cible;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        Exiger(dp.SelectedDate == cible,
            $"Sélection calendrier : SelectedDate {dp.SelectedDate}, attendu {cible:yyyy-MM-dd}");
        Exiger(!dp.IsDropDownOpen && !popup.IsOpen,
            $"Sélection calendrier : IsDropDownOpen {dp.IsDropDownOpen}/popup {popup.IsOpen}, attendu fermé/fermé");
        dp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        calendrier.UpdateLayout();
        bool celluleChoisie = ValAide.TrouverTous<CalendarDayButton>(calendrier).Any(b => b.IsSelected);
        Exiger(celluleChoisie, "Réouverture : aucune cellule IsSelected (surlignage cassé ?)");
        dp.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // --- Focus, désactivé, Néon, badge ---
        dp.FocusedBorderBrush = Brushes.Blue;
        boite.Focus();
        await ctx.PomperAsync();
        if (dp.IsKeyboardFocusWithin)
        {
            Exiger(Equals(glowBorder.BorderBrush, Brushes.Blue),
                $"Focus : bordure {glowBorder.BorderBrush}, attendu FocusedBorderBrush (Blue)");
            ctx.Journal("TPL-11 : bordure de focus prouvée en réel.");
        }
        else
        {
            ctx.Journal("TPL-11 : focus non accordé par la fenêtre — bordure de focus prouvée par la structure du trigger seulement.");
        }

        dp.IsEnabled = false;
        await ctx.PomperAsync();
        Exiger(fieldGrid.Opacity == 0.5, $"Désactivé : opacité PART_FieldGrid {fieldGrid.Opacity}, attendu 0,5");
        dp.IsEnabled = true;
        await ctx.PomperAsync();
        Exiger(fieldGrid.Opacity == 1.0, $"Réactivé : opacité {fieldGrid.Opacity}, attendu 1");

        dp.Neon = true;
        await ctx.PomperAsync();
        Exiger(glowBorder.Effect != null, "Neon : effet absent sur PART_GlowBorder");
        Exiger(dp.Effect == null, "Neon : effet sur le contrôle (double lueur)");
        dp.Neon = false;
        await ctx.PomperAsync();
        Exiger(glowBorder.Effect == null, "Neon éteint : effet retiré");

        dp.BadgeText = "3";
        await ctx.PomperAsync();
        Border? badge = fieldGrid.Children.OfType<Border>().FirstOrDefault(b => !ReferenceEquals(b, glowBorder));
        Exiger(badge != null && badge.Visibility == Visibility.Visible,
            "Badge : pastille visible introuvable sur PART_FieldGrid");
        Exiger(badge?.Child is TextBlock texteBadge && texteBadge.Text == "3",
            $"Badge : texte « {(badge?.Child as TextBlock)?.Text} », attendu « 3 »");
        dp.BadgeText = null;
        await ctx.PomperAsync();
        Exiger(badge != null && badge.Visibility == Visibility.Collapsed,
            "Badge retiré : pastille masquée attendue");

        ctx.Journal("TPL-11 : parties PART_, cellules transparentes, sélection, popup et saisie vérifiés.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TPL-12 — TimePicker : sections par triggers, steppers, boutons code
// =====================================================================
public sealed class Tpl12TimePickerTemplate : ScenarioBase
{
    public override string Id => "TPL-12";
    public override string Groupe => "Lot 5A v59";
    public override string Titre => "TimePicker XAML : sections secondes/ms par triggers, steppers, sans reconstruction";
    public override string Controle => "TimePickerCustom";
    public override string Description =>
        "Le template XAML unique est appliqué : les parties PART_ existent (sections secondes " +
        "et millisecondes comprises, masquées par défaut), TimeFormat montre les sections par " +
        "DataTrigger (ss -> secondes, fff -> millisecondes, indépendantes) SANS reconstruire " +
        "le template (mêmes éléments avant/après), les steppers ▲ / ▼ posent les pas et " +
        "bouclent sur la journée, le clavier haut/bas suit MinuteStep, le template des " +
        "boutons gardé en code applique ButtonCornerRadius, PopupForeground colore le sélecteur.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        StackPanel panneau = L5AAide.Panneau(ctx);
        var tp = new TimePickerCustom { Width = 240, Watermark = "Choisir une heure" };
        panneau.Children.Add(tp);
        await ctx.PomperAsync();

        // --- Parties du contrat ---
        Exiger(tp.Template != null, "Template null : le style par défaut XAML (Generic) n'est pas appliqué.");
        Grid? fieldGrid = L5AAide.Partie<Grid>(tp, "PART_FieldGrid");
        Border? glowBorder = L5AAide.Partie<Border>(tp, "PART_GlowBorder");
        TextBlock? watermark = L5AAide.Partie<TextBlock>(tp, "PART_Watermark");
        Controls.TextBox? boite = L5AAide.Partie<Controls.TextBox>(tp, "PART_TimeTextBox");
        Controls.Button? boutonHorloge = L5AAide.Partie<Controls.Button>(tp, "PART_ClockButton");
        Popup? popup = L5AAide.Partie<Popup>(tp, "PART_TimePopup");
        TextBlock? heureTexte = L5AAide.Partie<TextBlock>(tp, "PART_HourText");
        TextBlock? minuteTexte = L5AAide.Partie<TextBlock>(tp, "PART_MinuteText");
        TextBlock? secondeTexte = L5AAide.Partie<TextBlock>(tp, "PART_SecondText");
        TextBlock? millisecondeTexte = L5AAide.Partie<TextBlock>(tp, "PART_MillisecondText");
        TextBlock? separateurSecondes = L5AAide.Partie<TextBlock>(tp, "PART_SecondSeparator");
        StackPanel? colonneSecondes = L5AAide.Partie<StackPanel>(tp, "PART_SecondColumn");
        TextBlock? separateurMs = L5AAide.Partie<TextBlock>(tp, "PART_MillisecondSeparator");
        StackPanel? colonneMs = L5AAide.Partie<StackPanel>(tp, "PART_MillisecondColumn");
        Controls.Button? heureHaut = L5AAide.Partie<Controls.Button>(tp, "PART_HourUpButton");
        Controls.Button? heureBas = L5AAide.Partie<Controls.Button>(tp, "PART_HourDownButton");
        Controls.Button? minuteHaut = L5AAide.Partie<Controls.Button>(tp, "PART_MinuteUpButton");
        Controls.Button? secondeHaut = L5AAide.Partie<Controls.Button>(tp, "PART_SecondUpButton");
        Controls.Button? millisecondeHaut = L5AAide.Partie<Controls.Button>(tp, "PART_MillisecondUpButton");
        Exiger(fieldGrid != null && glowBorder != null && watermark != null, "PART_FieldGrid/PART_GlowBorder/PART_Watermark introuvable.");
        Exiger(boite != null && boutonHorloge != null && popup != null, "PART_TimeTextBox/PART_ClockButton/PART_TimePopup introuvable.");
        Exiger(heureTexte != null && minuteTexte != null && secondeTexte != null && millisecondeTexte != null,
            "Textes du sélecteur (PART_HourText...) introuvables.");
        Exiger(separateurSecondes != null && colonneSecondes != null && separateurMs != null && colonneMs != null,
            "Sections secondes/millisecondes (séparateurs/colonnes) introuvables.");
        Exiger(heureHaut != null && heureBas != null && minuteHaut != null && secondeHaut != null && millisecondeHaut != null,
            "Flèches du sélecteur introuvables.");
        if (fieldGrid == null || glowBorder == null || watermark == null || boite == null
            || boutonHorloge == null || popup == null || heureTexte == null || minuteTexte == null
            || secondeTexte == null || millisecondeTexte == null || separateurSecondes == null
            || colonneSecondes == null || separateurMs == null || colonneMs == null
            || heureHaut == null || heureBas == null || minuteHaut == null
            || secondeHaut == null || millisecondeHaut == null)
        { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        Exiger(boite.MaxLength == 64, $"PART_TimeTextBox MaxLength {boite.MaxLength}, attendu 64 (plafond Lot 2A)");
        Exiger(watermark.Visibility == Visibility.Visible,
            $"Watermark champ vide : {watermark.Visibility}, attendu Visible");

        // --- Template des boutons gardé en code : coins + bordure PART_ ---
        tp.ButtonCornerRadius = new CornerRadius(12);
        await ctx.PomperAsync();
        boutonHorloge.ApplyTemplate();
        Border? bordureHorloge = boutonHorloge.Template?.FindName("PART_IconButtonBorder", boutonHorloge) as Border;
        Exiger(bordureHorloge != null, "PART_IconButtonBorder introuvable dans le template code du bouton horloge.");
        Exiger(bordureHorloge != null && bordureHorloge.CornerRadius == new CornerRadius(12),
            $"Bouton horloge : coins {bordureHorloge?.CornerRadius}, attendu 12 (ButtonCornerRadius via template code)");
        heureHaut.ApplyTemplate();
        Exiger(heureHaut.Template?.FindName("PART_IconButtonBorder", heureHaut) is Border,
            "PART_IconButtonBorder introuvable dans le template code d'une flèche (Popup).");

        // --- Sections par triggers (défaut HH:mm : tout masqué) ---
        Exiger(colonneSecondes.Visibility == Visibility.Collapsed && separateurSecondes.Visibility == Visibility.Collapsed,
            $"HH:mm : section secondes {colonneSecondes.Visibility}/{separateurSecondes.Visibility}, attendu Collapsed/Collapsed");
        Exiger(colonneMs.Visibility == Visibility.Collapsed && separateurMs.Visibility == Visibility.Collapsed,
            $"HH:mm : section millisecondes {colonneMs.Visibility}/{separateurMs.Visibility}, attendu Collapsed/Collapsed");
        Exiger(heureTexte.Text == "00" && minuteTexte.Text == "00",
            $"Sélecteur sans heure : « {heureTexte.Text}:{minuteTexte.Text} », attendu « 00:00 »");

        // Références avant changements de format : la preuve « sans reconstruction ».
        Controls.TextBox boiteAvant = boite;
        TextBlock heureAvant = heureTexte;

        tp.TimeFormat = "HH:mm:ss";
        await ctx.PomperAsync();
        Exiger(colonneSecondes.Visibility == Visibility.Visible && separateurSecondes.Visibility == Visibility.Visible,
            $"HH:mm:ss : section secondes {colonneSecondes.Visibility}, attendu Visible");
        Exiger(colonneMs.Visibility == Visibility.Collapsed,
            $"HH:mm:ss : section millisecondes {colonneMs.Visibility}, attendu Collapsed");

        tp.TimeFormat = "HH:mm:ss.fff";
        await ctx.PomperAsync();
        Exiger(colonneSecondes.Visibility == Visibility.Visible && colonneMs.Visibility == Visibility.Visible,
            $"HH:mm:ss.fff : sections {colonneSecondes.Visibility}/{colonneMs.Visibility}, attendu Visible/Visible");

        tp.TimeFormat = "HH:mm.fff";
        await ctx.PomperAsync();
        Exiger(colonneSecondes.Visibility == Visibility.Collapsed && colonneMs.Visibility == Visibility.Visible,
            $"HH:mm.fff : sections {colonneSecondes.Visibility}/{colonneMs.Visibility}, attendu Collapsed/Visible (indépendantes, parité ancien code)");

        tp.TimeFormat = "HH:mm:ss.fff";
        await ctx.PomperAsync();
        Exiger(ReferenceEquals(boiteAvant, L5AAide.Partie<Controls.TextBox>(tp, "PART_TimeTextBox")),
            "Changement de format : PART_TimeTextBox reconstruit (template réappliqué ?)");
        Exiger(ReferenceEquals(heureAvant, L5AAide.Partie<TextBlock>(tp, "PART_HourText")),
            "Changement de format : PART_HourText reconstruit (template réappliqué ?)");

        // --- Textes du sélecteur + PopupForeground ---
        tp.SelectedTime = new TimeSpan(0, 14, 30, 45, 123);
        await ctx.PomperAsync();
        Exiger(heureTexte.Text == "14" && minuteTexte.Text == "30"
            && secondeTexte.Text == "45" && millisecondeTexte.Text == "123",
            $"Sélecteur 14:30:45.123 : « {heureTexte.Text}:{minuteTexte.Text}:{secondeTexte.Text}.{millisecondeTexte.Text} », attendu « 14:30:45.123 »");
        Exiger(boite.Text == "14:30:45.123", $"Champ : « {boite.Text} », attendu « 14:30:45.123 »");
        Exiger(watermark.Visibility == Visibility.Collapsed,
            $"Watermark avec heure : {watermark.Visibility}, attendu Collapsed");
        tp.PopupForeground = Brushes.Red;
        await ctx.PomperAsync();
        Exiger(L5AAide.EstCouleur(heureTexte.Foreground, Colors.Red),
            $"PopupForeground Red : texte heures {heureTexte.Foreground}, attendu Red");
        tp.PopupForeground = null!; // null assumé : retour à la couleur par défaut
        await ctx.PomperAsync();

        // --- Popup : ouverture, cible, largeur selon sections ---
        Exiger(ValAide.InvoquerPeer(boutonHorloge), "Bouton horloge : peer d'invocation indisponible");
        await ctx.PomperAsync();
        await ctx.AttendreAsync(100);
        Exiger(tp.IsDropDownOpen && popup.IsOpen,
            $"Ouverture bouton : IsDropDownOpen {tp.IsDropDownOpen}/popup {popup.IsOpen}, attendu ouvert/ouvert");
        Exiger(ReferenceEquals(popup.PlacementTarget, tp), "PART_TimePopup PlacementTarget != le TimePicker");
        Border? cadre = popup.Child as Border;
        Exiger(cadre != null, "Cadre du sélecteur (enfant du Popup) introuvable");
        cadre!.UpdateLayout();
        double largeurFff = cadre.ActualWidth;
        Exiger(L5AAide.EstCouleur(cadre.Background, Colors.White),
            $"PopupBackground null : fond du cadre {cadre.Background}, attendu blanc (repli)");
        tp.TimeFormat = "HH:mm";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        cadre.UpdateLayout();
        double largeurHhmm = cadre.ActualWidth;
        ctx.Journal($"TPL-12 : largeur sélecteur HH:mm:ss.fff {largeurFff:0} px, HH:mm {largeurHhmm:0} px.");
        Exiger(largeurHhmm > 0 && largeurFff > largeurHhmm,
            $"Largeur sélecteur : fff {largeurFff:0} / HH:mm {largeurHhmm:0}, attendu fff plus large");
        tp.TimeFormat = "HH:mm:ss.fff";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);

        // --- Steppers : pas et boucles ---
        tp.SelectedTime = null;
        await ctx.PomperAsync();
        Exiger(ValAide.InvoquerPeer(heureHaut), "Flèche heures ▲ : peer indisponible");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(1, 0, 0),
            $"Heures ▲ depuis rien : {tp.SelectedTime}, attendu 01:00");
        Exiger(ValAide.InvoquerPeer(heureBas), "Flèche heures ▼ : peer indisponible");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == TimeSpan.Zero, $"Heures ▼ : {tp.SelectedTime}, attendu 00:00");
        tp.MinuteStep = 15;
        Exiger(ValAide.InvoquerPeer(minuteHaut), "Flèche minutes ▲ : peer indisponible");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(0, 15, 0),
            $"Minutes ▲ pas 15 : {tp.SelectedTime}, attendu 00:15");
        Exiger(ValAide.InvoquerPeer(secondeHaut), "Flèche secondes ▲ : peer indisponible");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(0, 0, 15, 1, 0),
            $"Secondes ▲ : {tp.SelectedTime}, attendu 00:15:01");
        Exiger(ValAide.InvoquerPeer(millisecondeHaut), "Flèche millisecondes ▲ : peer indisponible");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(0, 0, 15, 1, 100),
            $"Millisecondes ▲ pas 100 : {tp.SelectedTime}, attendu 00:15:01.100");
        tp.SelectedTime = new TimeSpan(23, 30, 0);
        await ctx.PomperAsync();
        Exiger(ValAide.InvoquerPeer(heureHaut), "Flèche heures ▲ (boucle) : peer indisponible");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(0, 30, 0),
            $"Heures ▲ boucle 23->00 : {tp.SelectedTime}, attendu 00:30");
        tp.IsDropDownOpen = false;
        await ctx.PomperAsync();
        Exiger(!popup.IsOpen, $"Fermeture : popup {popup.IsOpen}, attendu fermé");

        // --- Clavier haut/bas + saisie française (repli gardé) ---
        tp.MinuteStep = 1;
        tp.SelectedTime = new TimeSpan(10, 0, 0);
        await ctx.PomperAsync();
        Exiger(ValAide.LeverTouche(boite, Key.Up, preview: true), "Touche Haut non levée sur le champ");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(10, 1, 0),
            $"Clavier Haut : {tp.SelectedTime}, attendu 10:01 (pas de minutes)");
        Exiger(ValAide.LeverTouche(boite, Key.Down), "Touche Bas non levée sur le champ");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(10, 0, 0),
            $"Clavier Bas : {tp.SelectedTime}, attendu 10:00");
        ValAide.ValiderTexte(boite, "9h05");
        await ctx.PomperAsync();
        Exiger(tp.SelectedTime == new TimeSpan(9, 5, 0),
            $"Saisie « 9h05 » : {tp.SelectedTime}, attendu 09:05 (forme française)");

        // --- Focus, désactivé, Néon, badge ---
        tp.FocusedBorderBrush = Brushes.Blue;
        boite.Focus();
        await ctx.PomperAsync();
        if (tp.IsKeyboardFocusWithin)
        {
            Exiger(Equals(glowBorder.BorderBrush, Brushes.Blue),
                $"Focus : bordure {glowBorder.BorderBrush}, attendu FocusedBorderBrush (Blue)");
            ctx.Journal("TPL-12 : bordure de focus prouvée en réel.");
        }
        else
        {
            ctx.Journal("TPL-12 : focus non accordé par la fenêtre — bordure de focus prouvée par la structure du trigger seulement.");
        }

        tp.IsEnabled = false;
        await ctx.PomperAsync();
        Exiger(fieldGrid.Opacity == 0.5, $"Désactivé : opacité PART_FieldGrid {fieldGrid.Opacity}, attendu 0,5");
        tp.IsEnabled = true;
        await ctx.PomperAsync();
        Exiger(fieldGrid.Opacity == 1.0, $"Réactivé : opacité {fieldGrid.Opacity}, attendu 1");

        tp.Neon = true;
        await ctx.PomperAsync();
        Exiger(glowBorder.Effect != null, "Neon : effet absent sur PART_GlowBorder");
        Exiger(tp.Effect == null, "Neon : effet sur le contrôle (double lueur)");
        tp.Neon = false;
        await ctx.PomperAsync();
        Exiger(glowBorder.Effect == null, "Neon éteint : effet retiré");

        tp.BadgeText = "3";
        await ctx.PomperAsync();
        Border? badge = fieldGrid.Children.OfType<Border>().FirstOrDefault(b => !ReferenceEquals(b, glowBorder));
        Exiger(badge != null && badge.Visibility == Visibility.Visible,
            "Badge : pastille visible introuvable sur PART_FieldGrid");
        tp.BadgeText = null;
        await ctx.PomperAsync();
        Exiger(badge != null && badge.Visibility == Visibility.Collapsed,
            "Badge retiré : pastille masquée attendue");

        ctx.Journal("TPL-12 : sections par triggers sans reconstruction, steppers, clavier et saisie vérifiés.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
