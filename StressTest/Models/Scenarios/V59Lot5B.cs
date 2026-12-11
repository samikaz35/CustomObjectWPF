using System.Collections.ObjectModel;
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
// Scénarios v59 lot 5B — ColorPickerCustom et RangeSliderCustom :
// templates XAML.
// TPL-13 : ColorPicker — parties PART_ et types, sous-templates
//          (bouton du champ, pastille partagée résolue en
//          ressource XAML), coins/survol des pastilles par le
//          pont DynamicResource, presets plafonnés à 512,
//          tailles non finies sans crash, hex invalide propre
//          (restauré, sans confirmation), hex alpha, curseurs
//          RGB (alpha préservé), état vide, Popup, Néon,
//          désactivé.
// TPL-14 : RangeSlider — parties PART_ et types, sous-template
//          des pastilles partagé, orientation par triggers
//          (aller-retour, dimensions de la plage reposées),
//          pastilles fidèles aux valeurs, croisement bloqué,
//          NaN/infinis bornés (dont Minimum +infini, C6),
//          glissement à delta NaN ignoré (plage infinie),
//          coins non finis coercés, clavier, label, Néon,
//          désactivé.
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution. La logique pure (hex borné, canal RGB sûr,
// delta de glissement, rayon sûr) est prouvée en console
// (TestsLot5B).
// =====================================================================

/// <summary>Aides des scénarios Lot 5B (parties PART_ du template XAML).</summary>
internal static class L5BAide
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
}

// =====================================================================
// TPL-13 — ColorPicker : template XAML, presets, hex, Popup
// =====================================================================
public sealed class Tpl13ColorPickerTemplate : ScenarioBase
{
    public override string Id => "TPL-13";
    public override string Groupe => "Lot 5B v59";
    public override string Titre => "Template XAML : parties PART_, pastilles partagées, hex propre, Popup";
    public override string Controle => "ColorPickerCustom";
    public override string Description =>
        "Le template XAML est appliqué (style par défaut Generic) : les parties PART_ " +
        "existent avec leurs types, les sous-templates portent PART_FieldButtonBorder " +
        "et PART_PresetBorder, les pastilles partagent la ressource XAML (coins et " +
        "survol de l'instance via DynamicResource), 600 presets donnent 512 pastilles, " +
        "les tailles non finies ne plantent pas, un hex invalide restaure la couleur " +
        "sans confirmer, un hex alpha est confirmé, les curseurs RGB préservent " +
        "l'alpha, l'état vide montre le damier, la Popup suit IsDropDownOpen.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        StackPanel panneau = L5BAide.Panneau(ctx);
        var picker = new ColorPickerCustom { Width = 320, AllowEmpty = true };
        panneau.Children.Add(picker);
        await ctx.PomperAsync();

        Exiger(picker.Template != null, "Template null : le style par défaut XAML (Generic) n'est pas appliqué.");
        Grid? fieldGrid = L5BAide.Partie<Grid>(picker, "PART_FieldGrid");
        Border? glowBorder = L5BAide.Partie<Border>(picker, "PART_GlowBorder");
        Controls.Button? fieldButton = L5BAide.Partie<Controls.Button>(picker, "PART_FieldButton");
        Exiger(fieldGrid != null, "PART_FieldGrid (Grid) introuvable.");
        Exiger(glowBorder != null, "PART_GlowBorder (Border) introuvable.");
        Exiger(fieldButton != null, "PART_FieldButton (Button) introuvable.");
        Exiger(L5BAide.Partie<Border>(picker, "PART_SwatchBorder") != null, "PART_SwatchBorder (Border) introuvable.");
        Border? swatchEmpty = L5BAide.Partie<Border>(picker, "PART_SwatchEmptyBorder");
        Exiger(swatchEmpty != null, "PART_SwatchEmptyBorder (Border) introuvable.");
        TextBlock? hexText = L5BAide.Partie<TextBlock>(picker, "PART_HexText");
        Exiger(hexText != null, "PART_HexText (TextBlock) introuvable.");
        TextBlock? emptyText = L5BAide.Partie<TextBlock>(picker, "PART_EmptyText");
        Exiger(emptyText != null, "PART_EmptyText (TextBlock) introuvable.");
        Popup? popup = L5BAide.Partie<Popup>(picker, "PART_Popup");
        Exiger(popup != null, "PART_Popup (Popup) introuvable.");
        UniformGrid? presetGrid = L5BAide.Partie<UniformGrid>(picker, "PART_PresetGrid");
        Exiger(presetGrid != null, "PART_PresetGrid (UniformGrid) introuvable.");
        Exiger(L5BAide.Partie<Controls.Button>(picker, "PART_ClearColorButton") != null, "PART_ClearColorButton (Button) introuvable.");
        Exiger(L5BAide.Partie<TextBlock>(picker, "PART_ClearColorText") != null, "PART_ClearColorText (TextBlock) introuvable.");
        TextBlock? labelV = L5BAide.Partie<TextBlock>(picker, "PART_LabelV");
        Exiger(labelV != null && L5BAide.Partie<TextBlock>(picker, "PART_LabelR") != null
            && L5BAide.Partie<TextBlock>(picker, "PART_LabelB") != null,
            "PART_LabelR/V/B (TextBlock) introuvable.");
        Controls.Slider? sliderR = L5BAide.Partie<Controls.Slider>(picker, "PART_SliderR");
        Exiger(sliderR != null && L5BAide.Partie<Controls.Slider>(picker, "PART_SliderV") != null
            && L5BAide.Partie<Controls.Slider>(picker, "PART_SliderB") != null,
            "PART_SliderR/V/B (Slider) introuvable.");
        TextBlock? valueR = L5BAide.Partie<TextBlock>(picker, "PART_ValueR");
        Exiger(valueR != null && L5BAide.Partie<TextBlock>(picker, "PART_ValueV") != null
            && L5BAide.Partie<TextBlock>(picker, "PART_ValueB") != null,
            "PART_ValueR/V/B (TextBlock) introuvable.");
        Exiger(L5BAide.Partie<TextBlock>(picker, "PART_HexWatermark") != null, "PART_HexWatermark (TextBlock) introuvable.");
        Controls.TextBox? hexBox = L5BAide.Partie<Controls.TextBox>(picker, "PART_HexBox");
        Exiger(hexBox != null, "PART_HexBox (TextBox) introuvable.");
        Exiger(L5BAide.Partie<Controls.Button>(picker, "PART_CopyHexButton") != null, "PART_CopyHexButton (Button) introuvable.");
        if (fieldGrid == null || glowBorder == null || fieldButton == null || popup == null
            || presetGrid == null || hexBox == null || sliderR == null || valueR == null
            || swatchEmpty == null || hexText == null || emptyText == null || labelV == null)
        { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        fieldButton.ApplyTemplate();
        Exiger(fieldButton.Template?.FindName("PART_FieldButtonBorder", fieldButton) is Border,
            "PART_FieldButtonBorder introuvable dans le sous-template du bouton (ressource XAML).");
        Exiger(ReferenceEquals(popup.PlacementTarget, picker),
            "PART_Popup : PlacementTarget différent du contrôle (posé en code).");
        Exiger(hexBox.MaxLength == 9, $"PART_HexBox : MaxLength {hexBox.MaxLength}, attendu 9 (#AARRGGBB)");

        // Palette par défaut : 16 pastilles, template partagé = ressource XAML.
        List<Controls.Button> pastilles = presetGrid.Children.OfType<Controls.Button>()
            .Where(b => b.Tag is Color).ToList();
        Exiger(pastilles.Count == 16, $"Palette par défaut : {pastilles.Count} pastilles, attendu 16");
        if (pastilles.Count >= 2)
        {
            Exiger(ReferenceEquals(pastilles[0].Template, pastilles[1].Template),
                "Pastilles : templates différents, attendu un seul template partagé (lot 2A).");
            // La clé string vit dans ControlTemplate.Resources du
            // style de thème : TryFindResource ne sert pas les clés
            // string de thème (SystemResources, round 2 TPL-13).
            // Résolution par le style de thème (clé Type).
            object? ressource = null;
            if (picker.TryFindResource(typeof(ColorPickerCustom)) is Style styleTheme)
            {
                foreach (SetterBase sb in styleTheme.Setters)
                {
                    if (sb is Setter setter
                        && setter.Property == Control.TemplateProperty
                        && setter.Value is ControlTemplate tpl
                        && tpl.Resources.Contains("ColorPickerPresetButtonTemplate"))
                    {
                        ressource = tpl.Resources["ColorPickerPresetButtonTemplate"];
                    }
                }
            }
            Exiger(ReferenceEquals(pastilles[0].Template, ressource),
                "Pastilles : template différent de la ressource XAML ColorPickerPresetButtonTemplate.");
            pastilles[0].ApplyTemplate();
            Border? presetBorder = pastilles[0].Template?.FindName("PART_PresetBorder", pastilles[0]) as Border;
            Exiger(presetBorder != null, "PART_PresetBorder introuvable dans le sous-template de pastille.");
            if (presetBorder != null)
            {
                Exiger(presetBorder.CornerRadius == new CornerRadius(4),
                    $"Pastille coins par défaut : {presetBorder.CornerRadius}, attendu 4");
                picker.PresetSwatchCornerRadius = new CornerRadius(12);
                picker.PresetSwatchHoverBorderBrush = Brushes.Blue;
                await ctx.PomperAsync();
                List<Controls.Button> pastilles2 = presetGrid.Children.OfType<Controls.Button>()
                    .Where(b => b.Tag is Color).ToList();
                pastilles2[0].ApplyTemplate();
                Border? presetBorder2 = pastilles2[0].Template?.FindName("PART_PresetBorder", pastilles2[0]) as Border;
                Exiger(presetBorder2 != null && presetBorder2.CornerRadius == new CornerRadius(12),
                    $"Pastille coins 12 (pont DynamicResource) : {presetBorder2?.CornerRadius}, attendu 12");
                Exiger(presetGrid.Resources["ColorPickerPresetHoverBrush"] is Brush survol && survol == Brushes.Blue,
                    "Ressource de survol des pastilles : attendu le pinceau bleu de l'instance.");
                picker.PresetSwatchCornerRadius = new CornerRadius(4);
                picker.PresetSwatchHoverBorderBrush = null;
                await ctx.PomperAsync();
            }
        }

        // Plafond 512 + tailles non finies (régression lot 2A, chemin XAML).
        var presets = new ObservableCollection<Color>();
        for (int i = 0; i < 600; i++)
            presets.Add(Color.FromRgb((byte)(i % 256), (byte)((i / 256) % 256), 128));
        picker.PresetColors = presets;
        await ctx.PomperAsync();
        Exiger(presetGrid.Children.Count == 512,
            $"600 presets : {presetGrid.Children.Count} pastilles affichées, attendu 512 (plafond)");
        picker.PresetSwatchSize = double.PositiveInfinity;
        picker.PresetSwatchSpacing = double.NaN;
        await ctx.PomperAsync();
        Controls.Button? premiere = presetGrid.Children.OfType<Controls.Button>().FirstOrDefault();
        Exiger(premiere != null && double.IsFinite(premiere.Width) && premiere.Width == 24.0,
            $"Taille +Infini : Width {premiere?.Width}, attendu 24 fini (défaut borné)");
        picker.PresetSwatchSize = 24.0;
        picker.PresetSwatchSpacing = 2.0;
        picker.PresetColors = ColorPickerCustom.DefaultPresetColors();
        await ctx.PomperAsync();

        // Popup + hex invalide propre, puis hex alpha confirmé.
        int confirmes = 0;
        picker.ColorConfirmed += (_, _) => confirmes++;
        picker.SelectedColor = Colors.Red;
        await ctx.PomperAsync();
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        Exiger(popup.IsOpen && picker.IsDropDownOpen,
            $"Ouverture : popup {popup.IsOpen}/picker {picker.IsDropDownOpen}, attendu ouvert/ouvert");
        hexBox.Text = "#GGGGGG";
        ValAide.LeverTouche(hexBox, Key.Enter);
        await ctx.PomperAsync();
        Exiger(picker.SelectedColor == Colors.Red,
            $"Hex invalide : SelectedColor {picker.SelectedColor}, attendu Red inchangé");
        Exiger(hexBox.Text == ColorPickerCustom.ToHex(Colors.Red),
            $"Hex invalide : champ relu « {hexBox.Text} », attendu restauré « {ColorPickerCustom.ToHex(Colors.Red)} »");
        Exiger(confirmes == 0, $"Hex invalide : ColorConfirmed levé {confirmes} fois, attendu 0");
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        hexBox.Text = "#80FF0000";
        ValAide.LeverTouche(hexBox, Key.Enter);
        await ctx.PomperAsync();
        Exiger(picker.SelectedColor == Color.FromArgb(0x80, 0xFF, 0x00, 0x00),
            $"Hex alpha : SelectedColor {picker.SelectedColor}, attendu #80FF0000");
        Exiger(confirmes == 1, $"Hex alpha + Entrée : ColorConfirmed levé {confirmes} fois, attendu 1");

        // Curseur RGB : valeur fidèle, alpha préservé, texte de valeur suit.
        picker.SelectedColor = Color.FromArgb(128, 100, 0, 0);
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        sliderR.Value = 50;
        await ctx.PomperAsync();
        Exiger(picker.SelectedColor.R == 50 && picker.SelectedColor.A == 128,
            $"Curseur R=50 : relu R={picker.SelectedColor.R} A={picker.SelectedColor.A}, attendu 50/128 (alpha préservé)");
        Exiger(valueR.Text == "50", $"Valeur R affichée : « {valueR.Text} », attendu « 50 »");
        picker.IsDropDownOpen = false;
        await ctx.PomperAsync();
        Exiger(!popup.IsOpen, $"Fermeture : popup {popup.IsOpen}, attendu fermé");

        // État vide : damier visible, hex masqué, texte localisé en code.
        picker.UiLanguage = "fr";
        picker.IsEmpty = true;
        await ctx.PomperAsync();
        Exiger(swatchEmpty.Visibility == Visibility.Visible && hexText.Visibility == Visibility.Collapsed
            && emptyText.Visibility == Visibility.Visible,
            $"État vide : damier {swatchEmpty.Visibility}/hex {hexText.Visibility}/texte {emptyText.Visibility}, attendu Visible/Collapsed/Visible");
        Exiger(emptyText.Text == "Aucune couleur" && labelV.Text == "V",
            $"Textes fr : vide « {emptyText.Text} », lettre verte « {labelV.Text} », attendu « Aucune couleur »/« V »");
        picker.IsEmpty = false;
        await ctx.PomperAsync();

        // Néon sur la bordure, désactivé estompé.
        picker.Neon = true;
        await ctx.PomperAsync();
        Exiger(glowBorder.Effect != null && picker.Effect == null, "Néon : effet absent sur PART_GlowBorder ou doublé sur le contrôle.");
        picker.Neon = false;
        picker.IsEnabled = false;
        await ctx.PomperAsync();
        Exiger(fieldGrid.Opacity == 0.5, $"Désactivé : opacité {fieldGrid.Opacity}, attendu 0,5 sur PART_FieldGrid");
        picker.IsEnabled = true;
        await ctx.PomperAsync();
        Exiger(fieldGrid.Opacity == 1.0, $"Réactivé : opacité {fieldGrid.Opacity}, attendu 1");

        ctx.Journal("TPL-13 : parties PART_ présentes, pastilles partagées (ressource XAML, pont DynamicResource), plafond 512, hex propre, Popup suivie.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TPL-14 — RangeSlider : template XAML, orientation, croisement
// =====================================================================
public sealed class Tpl14RangeSliderTemplate : ScenarioBase
{
    public override string Id => "TPL-14";
    public override string Groupe => "Lot 5B v59";
    public override string Titre => "Template XAML : parties PART_, orientation par triggers, croisement bloqué";
    public override string Controle => "RangeSliderCustom";
    public override string Description =>
        "Le template XAML est appliqué : les 7 parties PART_ existent, les pastilles " +
        "partagent la ressource XAML avec taille explicite, l'orientation bascule par " +
        "trigger (aller-retour : alignements et dimensions de la plage reposées, " +
        "pastilles fidèles aux valeurs dans les deux sens), le croisement est bloqué " +
        "à l'autre pastille, NaN/infinis sont bornés (Minimum +infini -> Maximum, C6), " +
        "un glissement à delta NaN (plage infinie) est ignoré, les coins non finis " +
        "sont coercés, le clavier et le label suivent.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        StackPanel panneau = L5BAide.Panneau(ctx);
        var slider = new RangeSliderCustom
        {
            Width = 280,
            Height = 280,
            Minimum = 0,
            Maximum = 100,
            LowerValue = 20,
            UpperValue = 80,
        };
        panneau.Children.Add(slider);
        await ctx.PomperAsync();
        slider.UpdateLayout();

        Exiger(slider.Template != null, "Template null : le style par défaut XAML (Generic) n'est pas appliqué.");
        Grid? grid = L5BAide.Partie<Grid>(slider, "PART_RangeGrid");
        Border? track = L5BAide.Partie<Border>(slider, "PART_TrackBorder");
        Border? fill = L5BAide.Partie<Border>(slider, "PART_FillBorder");
        Exiger(grid != null, "PART_RangeGrid (Grid) introuvable.");
        Exiger(track != null, "PART_TrackBorder (Border) introuvable.");
        Exiger(fill != null, "PART_FillBorder (Border) introuvable.");
        Exiger(L5BAide.Partie<Border>(slider, "PART_FrameBorder") != null, "PART_FrameBorder (Border) introuvable.");
        Thumb? lower = L5BAide.Partie<Thumb>(slider, "PART_LowerThumb");
        Thumb? upper = L5BAide.Partie<Thumb>(slider, "PART_UpperThumb");
        Exiger(lower != null, "PART_LowerThumb (Thumb) introuvable.");
        Exiger(upper != null, "PART_UpperThumb (Thumb) introuvable.");
        TextBlock? label = L5BAide.Partie<TextBlock>(slider, "PART_ValuesLabel");
        Exiger(label != null, "PART_ValuesLabel (TextBlock) introuvable.");
        if (grid == null || track == null || fill == null || lower == null || upper == null || label == null)
        { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        Exiger(ReferenceEquals(lower.Template, upper.Template),
            "Pastilles : templates différents, attendu la ressource XAML partagée.");
        Exiger(lower.Width == slider.ThumbSize && lower.Height == slider.ThumbSize,
            $"Pastille basse taille explicite : {lower.Width}×{lower.Height}, attendu {slider.ThumbSize}×{slider.ThumbSize}");
        lower.ApplyTemplate();
        // La première bordure du sous-template est le halo de
        // focus (FocusHalo, fond non posé) depuis la
        // restructuration clavier (round 5, TPL-14) : la
        // bordure principale est celle dont le fond est lié à
        // ThumbBrush.
        Border? bordurePastille = ValAide.TrouverTous<Border>(lower)
            .FirstOrDefault(b => b.Background == slider.ThumbBrush);
        Exiger(bordurePastille != null && bordurePastille.CornerRadius == slider.CornerRadius
            && bordurePastille.Background == slider.ThumbBrush,
            "Pastille basse : bordure du sous-template absente ou coins/fond non liés au contrôle.");

        // Horizontal : pastilles et plage fidèles aux valeurs.
        double course = track.ActualWidth - slider.ThumbSize;
        Exiger(course > 0, $"Piste horizontale : ActualWidth {track.ActualWidth}, attendu > ThumbSize");
        Exiger(Math.Abs(lower.Margin.Left - 0.2 * course) < 2,
            $"Lower=20 horizontal : marge {lower.Margin.Left:0.0}, attendu ≈ {0.2 * course:0.0}");
        Exiger(Math.Abs(upper.Margin.Left - 0.8 * course) < 2,
            $"Upper=80 horizontal : marge {upper.Margin.Left:0.0}, attendu ≈ {0.8 * course:0.0}");
        Exiger(Math.Abs(fill.Width - 0.6 * course) < 2 && fill.Height == 6,
            $"Plage horizontale : {fill.Width:0.0}×{fill.Height:0.0}, attendu ≈ {0.6 * course:0.0}×6");
        Exiger(Math.Abs(fill.Margin.Left - (0.2 * course + slider.ThumbSize / 2)) < 2,
            $"Plage horizontale marge : {fill.Margin.Left:0.0}, attendu ≈ {0.2 * course + slider.ThumbSize / 2:0.0} (centre basse)");
        Exiger(track.Height == 6 && lower.HorizontalAlignment == HorizontalAlignment.Left
            && lower.VerticalAlignment == VerticalAlignment.Center,
            "Horizontal : piste/pastille alignements inattendus (trigger vertical actif à tort ?).");

        // Clavier : flèche droite = +SmallChange sur la pastille basse (active par défaut).
        slider.Focus();
        await ctx.PomperAsync();
        ValAide.LeverTouche(slider, Key.Right);
        await ctx.PomperAsync();
        Exiger(slider.LowerValue == 21, $"Clavier flèche droite : Lower {slider.LowerValue}, attendu 21");
        slider.LowerValue = 20;
        await ctx.PomperAsync();

        // Vertical par trigger : piste en colonne, pastilles du bas, plage reposée.
        slider.Orientation = Orientation.Vertical;
        await ctx.PomperAsync();
        slider.UpdateLayout();
        await ctx.PomperAsync();
        Exiger(track.Width == 6 && lower.HorizontalAlignment == HorizontalAlignment.Center
            && lower.VerticalAlignment == VerticalAlignment.Bottom,
            "Vertical : piste/pastille alignements inattendus (trigger Orientation absent ?).");
        double courseV = track.ActualHeight - slider.ThumbSize;
        Exiger(courseV > 0, $"Piste verticale : ActualHeight {track.ActualHeight}, attendu > ThumbSize");
        Exiger(Math.Abs(lower.Margin.Bottom - 0.2 * courseV) < 2,
            $"Lower=20 vertical : marge basse {lower.Margin.Bottom:0.0}, attendu ≈ {0.2 * courseV:0.0}");
        Exiger(Math.Abs(upper.Margin.Bottom - 0.8 * courseV) < 2,
            $"Upper=80 vertical : marge basse {upper.Margin.Bottom:0.0}, attendu ≈ {0.8 * courseV:0.0}");
        Exiger(fill.Width == 6 && Math.Abs(fill.Height - 0.6 * courseV) < 2,
            $"Plage verticale : {fill.Width:0.0}×{fill.Height:0.0}, attendu 6×≈{0.6 * courseV:0.0} (largeur horizontale périmée ?)");
        Exiger(Math.Abs(fill.Margin.Bottom - (0.2 * courseV + slider.ThumbSize / 2)) < 2,
            $"Plage verticale marge : {fill.Margin.Bottom:0.0}, attendu ≈ {0.2 * courseV + slider.ThumbSize / 2:0.0} (centre basse)");

        // Retour horizontal : le trigger se désactive, dimensions reposées.
        slider.Orientation = Orientation.Horizontal;
        await ctx.PomperAsync();
        slider.UpdateLayout();
        await ctx.PomperAsync();
        Exiger(track.Height == 6 && fill.Height == 6 && Math.Abs(fill.Width - 0.6 * course) < 2,
            $"Retour horizontal : piste h={track.Height}, plage {fill.Width:0.0}×{fill.Height:0.0}, attendu 6 et ≈{0.6 * course:0.0}×6");
        Exiger(Math.Abs(lower.Margin.Left - 0.2 * course) < 2,
            $"Retour horizontal : marge basse {lower.Margin.Left:0.0}, attendu ≈ {0.2 * course:0.0}");

        // Croisement bloqué à l'autre pastille (jamais d'échange).
        slider.LowerValue = 95;
        await ctx.PomperAsync();
        Exiger(slider.LowerValue == 80 && slider.UpperValue == 80,
            $"Lower=95 : relu {slider.LowerValue}/{slider.UpperValue}, attendu 80/80 (bloquée)");
        slider.UpperValue = 5;
        await ctx.PomperAsync();
        Exiger(slider.LowerValue == 80 && slider.UpperValue == 80,
            $"Upper=5 : relu {slider.LowerValue}/{slider.UpperValue}, attendu 80/80 (bloquée)");
        slider.LowerValue = 20;
        await ctx.PomperAsync();

        // NaN / infinis bornés, invariant Lower <= Upper.
        slider.LowerValue = double.NaN;
        await ctx.PomperAsync();
        Exiger(slider.LowerValue == 0, $"Lower=NaN : relu {slider.LowerValue}, attendu Minimum 0");
        slider.UpperValue = double.NaN;
        await ctx.PomperAsync();
        Exiger(slider.UpperValue == 100, $"Upper=NaN : relu {slider.UpperValue}, attendu Maximum 100");
        slider.LowerValue = 20;
        slider.UpperValue = 80;
        slider.LowerValue = double.PositiveInfinity;
        await ctx.PomperAsync();
        Exiger(slider.LowerValue == 80, $"Lower=+Infini : relu {slider.LowerValue}, attendu Upper 80");
        slider.LowerValue = 20;
        slider.Minimum = double.PositiveInfinity;
        await ctx.PomperAsync();
        Exiger(slider.Minimum == 100 && slider.LowerValue <= slider.UpperValue,
            $"Minimum=+Infini (C6) : relu Min={slider.Minimum} Lower={slider.LowerValue} Upper={slider.UpperValue}, attendu Min=100 et Lower<=Upper");
        slider.Minimum = 0;
        slider.LowerValue = 20;
        slider.UpperValue = 80;
        await ctx.PomperAsync();

        // Bornes toujours finies (round 2, VAL-02) : Maximum=
        // +Infini est coercé à 100, donc le glissement produit un
        // delta fini (avant : plage infinie, delta NaN ignoré à
        // dx=0 et saut à +Infini à dx=10).
        slider.Maximum = double.PositiveInfinity;
        await ctx.PomperAsync();
        Exiger(slider.Maximum == 100,
            $"Maximum=+Infini : relu {slider.Maximum}, attendu 100 (bornes finies VAL-02)");
        upper.RaiseEvent(new DragDeltaEventArgs(0, 5) { RoutedEvent = Thumb.DragDeltaEvent });
        await ctx.PomperAsync();
        Exiger(slider.UpperValue == 80,
            $"Drag dx=0 (Maximum coercé 100) : Upper {slider.UpperValue}, attendu 80 inchangé");
        upper.RaiseEvent(new DragDeltaEventArgs(10, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        await ctx.PomperAsync();
        double attenduDrag = 80 + 10.0 / course * 100;
        Exiger(double.IsFinite(slider.UpperValue) && Math.Abs(slider.UpperValue - attenduDrag) < 2,
            $"Drag dx=10 bornes finies : Upper {slider.UpperValue}, attendu ≈{attenduDrag:0.0} fini (80 + 10/course×100)");
        slider.Maximum = 100;
        slider.UpperValue = 80;
        await ctx.PomperAsync();
        Exiger(slider.UpperValue == 80 && slider.LowerValue == 20,
            $"Restauration : relu {slider.LowerValue}/{slider.UpperValue}, attendu 20/80");

        // Coins non finis coercés (garde SliderCustom W8), finis inchangés.
        slider.CornerRadius = new CornerRadius(double.PositiveInfinity);
        await ctx.PomperAsync();
        Exiger(slider.CornerRadius.TopLeft == 0,
            $"CornerRadius=+Infini : relu {slider.CornerRadius.TopLeft}, attendu 0 (coercé)");
        slider.CornerRadius = new CornerRadius(12);
        await ctx.PomperAsync();
        Exiger(slider.CornerRadius == new CornerRadius(12) && track.CornerRadius == new CornerRadius(12),
            $"CornerRadius=12 : contrôle {slider.CornerRadius}, piste {track.CornerRadius}, attendu 12/12");
        slider.CornerRadius = new CornerRadius(1000);
        await ctx.PomperAsync();

        // Label des valeurs + Néon + désactivé.
        slider.ShowValuesLabel = true;
        await ctx.PomperAsync();
        Exiger(label.Visibility == Visibility.Visible && label.Text == "20 – 80",
            $"Label : {label.Visibility} « {label.Text} », attendu Visible « 20 – 80 »");
        slider.ShowValuesLabel = false;
        slider.Neon = true;
        await ctx.PomperAsync();
        Exiger(track.Effect != null && slider.Effect == null, "Néon : effet absent sur PART_TrackBorder ou doublé sur le contrôle.");
        slider.Neon = false;
        slider.IsEnabled = false;
        await ctx.PomperAsync();
        Exiger(grid.Opacity == 0.5, $"Désactivé : opacité {grid.Opacity}, attendu 0,5 sur PART_RangeGrid");
        slider.IsEnabled = true;
        await ctx.PomperAsync();

        ctx.Journal("TPL-14 : parties PART_ présentes, orientation par triggers aller-retour fidèle, croisement bloqué, infinis bornés, delta NaN ignoré.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
