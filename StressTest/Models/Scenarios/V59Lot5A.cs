using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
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
// VAL-51 (décisions audit 2e ronde, D17) : garde
// anti-réentrance SelectedDateChanged / DisplayDateChanged —
// repose pendant la levée mise en attente, dernière valeur
// gagnante, aucun événement périmé, borne de 10 levées.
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
        "ferme le popup et pose SelectedDate, le popup garde sa taille naturelle (rapport " +
        "Samuel 2026-12-16 : plus de MinWidth = largeur du champ qui étirait les cellules ; " +
        "ancien contrat P2 v53 documenté, intention préservée = calendrier lisible non " +
        "étiré), le fond CalendarBackground est peint par le seul Border arrondi (Calendar " +
        "transparent), repli blanc sans CalendarBackground, le watermark suit le vide, la " +
        "saisie tapée se valide.";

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
        // Nouveau contrat (rapport Samuel 2026-12-16,
        // journal 355) : taille naturelle, aucun MinWidth
        // imposé par la largeur du champ (280) — les
        // cellules ne sont plus étirées. L'ancien contrat
        // P2 v53 (MinWidth = champ) est remplacé, pas
        // affaibli : on exige l'absence d'étirement ET
        // une taille réelle du calendrier ouvert.
        Exiger(dropBorder.MinWidth == 0,
            $"Cadre MinWidth {dropBorder.MinWidth}, attendu 0 (taille naturelle, rapport 2026-12-16)");
        Exiger(calendrier.ActualWidth > 0 && calendrier.ActualHeight > 0,
            $"Calendrier ouvert : taille {calendrier.ActualWidth}x{calendrier.ActualHeight}, attendu > 0");
        Exiger(Math.Abs(dropBorder.ActualWidth - calendrier.ActualWidth) < 2.5,
            $"Cadre largeur {dropBorder.ActualWidth}, attendu celle du calendrier {calendrier.ActualWidth} (bordure 1 px, pas la largeur du champ {dp.ActualWidth})");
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

        // --- Fond coloré : seul le Border arrondi peint ---
        // Nouveau contrat (rapport Samuel 2026-12-16,
        // journal 355) : le Calendar carré reste
        // transparent par-dessus le Border arrondi, sinon
        // ses coins carrés dépassent. Intention préservée :
        // la couleur choisie se voit, portée par le cadre.
        dp.CalendarBackground = Brushes.Orange;
        await ctx.PomperAsync();
        Exiger(L5AAide.EstCouleur(dropBorder.Background, Colors.Orange),
            $"CalendarBackground Orange : fond du cadre {dropBorder.Background}, attendu Orange");
        Exiger(L5AAide.EstTransparent(calendrier.Background),
            $"CalendarBackground Orange : fond du Calendar {calendrier.Background}, attendu transparent (seul le Border arrondi peint)");
        dp.CalendarBackground = null!; // null assumé : retour au fond par défaut
        await ctx.PomperAsync();

        // --- Sélection dans le Calendar : pose + fermeture ---
        // Clic réel sur le jour (round 5, TPL-11) : poser
        // calendrier.SelectedDate par programme synchronise
        // SelectedDate mais ne ferme pas — parité native, la
        // fermeture suit le Click d'un CalendarDayButton (la
        // navigation clavier aux flèches ne doit pas fermer).
        DateTime cible = new(2026, 12, 15);
        calendrier.DisplayDate = cible;
        calendrier.UpdateLayout();
        CalendarDayButton? boutonJour = ValAide.TrouverTous<CalendarDayButton>(calendrier)
            .FirstOrDefault(b => b.DataContext is DateTime jour && jour.Date == cible.Date);
        Exiger(boutonJour != null, "Sélection calendrier : bouton du jour cible introuvable");
        boutonJour?.RaiseEvent(new RoutedEventArgs(
            System.Windows.Controls.Primitives.ButtonBase.ClickEvent, boutonJour));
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
        Border? badge = fieldGrid.Children.OfType<Border>()
            .FirstOrDefault(b => !b.IsHitTestVisible && b.Child is TextBlock);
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
        Border? badge = fieldGrid.Children.OfType<Border>()
            .FirstOrDefault(b => !b.IsHitTestVisible && b.Child is TextBlock);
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

// =====================================================================
// VAL-51 — DatePicker : garde anti-réentrance des événements de dates
// =====================================================================
public sealed class Val51DatePickerReentrance : ScenarioBase
{
    public override string Id => "VAL-51";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "DatePicker : repose dans SelectedDateChanged sans boucle ni événement périmé";
    public override string Controle => "DatePickerCustom";
    public override string Description =>
        "D17 : un handler qui repose SelectedDate (ou DisplayDate) pendant SelectedDateChanged / " +
        "DisplayDateChanged ne boucle pas et ne reçoit aucun ancien -> nouveau périmé : la repose est " +
        "annoncée après la levée courante (chaîne cohérente, Display avant Selected), la dernière " +
        "valeur gagne (intermédiaires jamais annoncées, aller-retour sans événement), une repose " +
        "identique ne lève rien, un handler qui incrémente à chaque événement s'arrête à la borne " +
        "de 10 levées (dernière valeur gardée), le Binding TwoWay survit à une repose via la source, " +
        "et SilentUpdate resynchronise l'ancre sans événement.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Source Binding TwoWay du pas 8.
    private sealed class SourceDate : INotifyPropertyChanged
    {
        private DateTime? _date;
        public DateTime? Date
        {
            get => _date;
            set
            {
                if (_date == value) return;
                _date = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Date)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        StackPanel panneau = L5AAide.Panneau(ctx);
        var dp = new DatePickerCustom { Width = 280 };
        panneau.Children.Add(dp);
        await ctx.PomperAsync();

        Controls.TextBox? boite = L5AAide.Partie<Controls.TextBox>(dp, "PART_DateTextBox");
        Exiger(boite != null, "PART_DateTextBox introuvable.");
        if (boite == null) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        var ordre = new List<string>();
        static string F(DateTime? d) => d?.ToString("yyyy-MM-dd") ?? "null";
        dp.SelectedDateChanged += (_, e) => ordre.Add($"S:{F(e.OldValue)}->{F(e.NewValue)}");
        dp.DisplayDateChanged += (_, e) => ordre.Add($"D:{F(e.OldValue)}->{F(e.NewValue)}");
        string Chaine() => string.Join(";", ordre);
        int NombreS() => ordre.Count(o => o.StartsWith("S:"));

        DateTime a = new(2026, 1, 10), b = new(2026, 2, 15), c = new(2026, 3, 20);
        dp.SelectedDate = a;
        await ctx.PomperAsync();
        ordre.Clear();

        // --- 1) Repose simple : B posé, handler repose C une fois ---
        bool repose = false;
        RoutedPropertyChangedEventHandler<DateTime?> handlerRepose = (_, e) =>
        {
            if (!repose && e.NewValue == b) { repose = true; dp.SelectedDate = c; }
        };
        dp.SelectedDateChanged += handlerRepose;
        dp.SelectedDate = b;
        await ctx.PomperAsync();
        Exiger(dp.SelectedDate == c, $"Repose simple : SelectedDate {F(dp.SelectedDate)}, attendu {F(c)}");
        Exiger(Chaine() == $"D:{F(a)}->{F(b)};S:{F(a)}->{F(b)};D:{F(b)}->{F(c)};S:{F(b)}->{F(c)}",
            $"Repose simple : chaîne « {Chaine()} », attendu D/S cohérents a->b puis b->c");
        Exiger(boite.Text == "20/03/2026", $"Repose simple : champ « {boite.Text} », attendu « 20/03/2026 »");
        Exiger(dp.DisplayDate == c, $"Repose simple : DisplayDate {F(dp.DisplayDate)}, attendu {F(c)} (aligné)");
        dp.SelectedDateChanged -= handlerRepose;
        ordre.Clear();

        // --- 2) Repose identique : aucun événement en double ---
        RoutedPropertyChangedEventHandler<DateTime?> handlerMeme = (_, e) => { dp.SelectedDate = e.NewValue; };
        dp.SelectedDateChanged += handlerMeme;
        DateTime d = new(2026, 4, 5);
        dp.SelectedDate = d;
        await ctx.PomperAsync();
        Exiger(NombreS() == 1, $"Repose identique : {NombreS()} événements S, attendu 1");
        Exiger(dp.SelectedDate == d, $"Repose identique : SelectedDate {F(dp.SelectedDate)}, attendu {F(d)}");
        dp.SelectedDateChanged -= handlerMeme;
        ordre.Clear();

        // --- 3) Dernière gagne : X puis Y pendant la même levée ---
        DateTime x = new(2026, 5, 1), y = new(2026, 6, 2), e0 = new(2026, 7, 3);
        bool fait = false;
        RoutedPropertyChangedEventHandler<DateTime?> handlerDouble = (_, e) =>
        {
            if (!fait && e.NewValue == e0) { fait = true; dp.SelectedDate = x; dp.SelectedDate = y; }
        };
        dp.SelectedDateChanged += handlerDouble;
        dp.SelectedDate = e0;
        await ctx.PomperAsync();
        Exiger(dp.SelectedDate == y, $"Dernière gagne : SelectedDate {F(dp.SelectedDate)}, attendu {F(y)}");
        Exiger(!ordre.Any(o => o.Contains(F(x))), $"Dernière gagne : intermédiaire {F(x)} annoncé dans « {Chaine()} »");
        Exiger(ordre.Contains($"S:{F(e0)}->{F(y)}") && ordre.Contains($"D:{F(e0)}->{F(y)}"),
            $"Dernière gagne : S/D {F(e0)}->{F(y)} absents de « {Chaine()} »");
        dp.SelectedDateChanged -= handlerDouble;
        ordre.Clear();

        // --- 4) Aller-retour : X puis retour à la valeur annoncée ---
        DateTime f0 = new(2026, 8, 4), x2 = new(2026, 9, 9);
        bool fait2 = false;
        RoutedPropertyChangedEventHandler<DateTime?> handlerRetour = (_, e) =>
        {
            if (!fait2 && e.NewValue == f0) { fait2 = true; dp.SelectedDate = x2; dp.SelectedDate = f0; }
        };
        dp.SelectedDateChanged += handlerRetour;
        dp.SelectedDate = f0;
        await ctx.PomperAsync();
        Exiger(dp.SelectedDate == f0, $"Aller-retour : SelectedDate {F(dp.SelectedDate)}, attendu {F(f0)}");
        Exiger(NombreS() == 1, $"Aller-retour : {NombreS()} événements S, attendu 1 (aucun supplémentaire)");
        Exiger(dp.DisplayDate == f0, $"Aller-retour : DisplayDate {F(dp.DisplayDate)}, attendu {F(f0)}");
        dp.SelectedDateChanged -= handlerRetour;
        ordre.Clear();

        // --- 5) Borne : handler qui incrémente de 1 jour à chaque événement ---
        // Pré-positionné en janvier 2027 : aucun alignement DisplayDate
        // pendant la boucle, la borne compte 10 levées Selected.
        dp.SelectedDate = new DateTime(2027, 1, 1);
        await ctx.PomperAsync();
        ordre.Clear();
        int repos = 0;
        RoutedPropertyChangedEventHandler<DateTime?> handlerBoucle = (_, e) =>
        {
            if (repos < 50 && e.NewValue.HasValue) { repos++; dp.SelectedDate = e.NewValue.Value.AddDays(1); }
        };
        dp.SelectedDateChanged += handlerBoucle;
        dp.SelectedDate = new DateTime(2027, 1, 2);
        await ctx.PomperAsync();
        Exiger(NombreS() == 10, $"Borne : {NombreS()} événements S, attendu 10");
        Exiger(repos == 10, $"Borne : {repos} reposes du handler, attendu 10");
        Exiger(dp.SelectedDate == new DateTime(2027, 1, 12),
            $"Borne : SelectedDate {F(dp.SelectedDate)}, attendu 2027-01-12 (dernière gardée sans événement)");
        var attendus = Enumerable.Range(1, 10)
            .Select(k => $"S:2027-01-{k:00}->2027-01-{k + 1:00}").ToList();
        Exiger(ordre.Where(o => o.StartsWith("S:")).SequenceEqual(attendus),
            $"Borne : chaîne S incohérente « {Chaine()} »");
        dp.SelectedDateChanged -= handlerBoucle;
        ordre.Clear();
        DateTime apres = new(2027, 2, 2);
        dp.SelectedDate = apres;
        await ctx.PomperAsync();
        Exiger(ordre.Contains($"S:2027-01-12->{F(apres)}"),
            $"Après borne : annonce depuis la valeur gardée absente de « {Chaine()} »");
        ordre.Clear();

        // --- 6) DisplayDate : handler qui repose DisplayDate une fois ---
        bool reposeD = false;
        DateTime d1 = new(2028, 5, 1), d2 = new(2028, 9, 1);
        RoutedPropertyChangedEventHandler<DateTime> handlerD = (_, e) =>
        {
            if (!reposeD && e.NewValue == d1) { reposeD = true; dp.DisplayDate = d2; }
        };
        dp.DisplayDateChanged += handlerD;
        DateTime dAvant = dp.DisplayDate;
        dp.DisplayDate = d1;
        await ctx.PomperAsync();
        Exiger(dp.DisplayDate == d2, $"Display repose : DisplayDate {F(dp.DisplayDate)}, attendu {F(d2)}");
        Exiger(ordre.Contains($"D:{F(dAvant)}->{F(d1)}") && ordre.Contains($"D:{F(d1)}->{F(d2)}"),
            $"Display repose : chaîne D absente de « {Chaine()} »");
        dp.DisplayDateChanged -= handlerD;
        ordre.Clear();

        // --- 7) Croisé : handler Selected pose un DisplayDate explicite ---
        DateTime explicite = new(2029, 6, 15), g = new(2029, 1, 20);
        bool fait3 = false;
        RoutedPropertyChangedEventHandler<DateTime?> handlerCroise = (_, e) =>
        {
            if (!fait3 && e.NewValue == g) { fait3 = true; dp.DisplayDate = explicite; }
        };
        dp.SelectedDateChanged += handlerCroise;
        dp.SelectedDate = g;
        await ctx.PomperAsync();
        Exiger(dp.DisplayDate == explicite, $"Croisé : DisplayDate {F(dp.DisplayDate)}, attendu explicite {F(explicite)}");
        int idxS = ordre.FindIndex(o => o == $"S:{F(apres)}->{F(g)}");
        int idxD = ordre.FindIndex(o => o.EndsWith($"->{F(explicite)}"));
        Exiger(idxS >= 0 && idxD > idxS, $"Croisé : Display explicite annoncé avant/après Selected incorrect dans « {Chaine()} »");
        dp.SelectedDateChanged -= handlerCroise;
        dp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        Exiger(dp.DisplayDate == explicite, $"Croisé ouverture : DisplayDate {F(dp.DisplayDate)}, attendu explicite {F(explicite)} (P3)");
        dp.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ordre.Clear();

        // --- 8) Binding TwoWay : repose via la source pendant la levée ---
        var source = new SourceDate { Date = new DateTime(2030, 1, 1) };
        dp.SetBinding(DatePickerCustom.SelectedDateProperty,
            new Binding(nameof(SourceDate.Date)) { Source = source, Mode = BindingMode.TwoWay });
        await ctx.PomperAsync();
        ordre.Clear();
        bool fait4 = false;
        DateTime h = new(2030, 3, 3), i2 = new(2030, 4, 4);
        RoutedPropertyChangedEventHandler<DateTime?> handlerBinding = (_, e) =>
        {
            if (!fait4 && e.NewValue == h) { fait4 = true; source.Date = i2; }
        };
        dp.SelectedDateChanged += handlerBinding;
        source.Date = h;
        await ctx.PomperAsync();
        Exiger(dp.SelectedDate == i2 && source.Date == i2,
            $"Binding : dp {F(dp.SelectedDate)} / source {F(source.Date)}, attendu {F(i2)} des deux côtés");
        Exiger(BindingOperations.GetBindingExpression(dp, DatePickerCustom.SelectedDateProperty) != null,
            "Binding : expression détruite par la repose via la source");
        Exiger(ordre.Contains($"S:{F(h)}->{F(i2)}"), $"Binding : S {F(h)}->{F(i2)} absent de « {Chaine()} »");
        dp.SelectedDateChanged -= handlerBinding;
        BindingOperations.ClearBinding(dp, DatePickerCustom.SelectedDateProperty);
        await ctx.PomperAsync();
        ordre.Clear();

        // --- 9) SilentUpdate : aucun événement, ancre resynchronisée ---
        DateTime sil = new(2031, 1, 1), apresSil = new(2031, 2, 2);
        using (SilentUpdate.Begin()) { dp.SelectedDate = sil; }
        await ctx.PomperAsync();
        Exiger(ordre.Count == 0, $"SilentUpdate : événements levés « {Chaine()} », attendu aucun");
        dp.SelectedDate = apresSil;
        await ctx.PomperAsync();
        Exiger(ordre.Contains($"S:{F(sil)}->{F(apresSil)}"),
            $"Après silence : S {F(sil)}->{F(apresSil)} absent de « {Chaine()} » (ancre non resynchronisée)");
        Exiger(boite.Text == "02/02/2031", $"Après silence : champ « {boite.Text} », attendu « 02/02/2031 »");

        ctx.Journal("VAL-51 : repose simple/identique/double/aller-retour, borne 10, Display, croisé, Binding et silence vérifiés.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
